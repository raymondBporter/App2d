using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>Where a returning player resumes: their saved position (or legacy checkpoint), health, and ghost state.</summary>
public readonly record struct SavedProgress(long SavePointId, int HitPoints, Vector2f? Position = null, bool IsGhost = false);

/// <summary>Where the player comes back after dying or falling out of the level.</summary>
public readonly record struct RespawnPoint(Vector2f Position, int HitPoints, long? CheckpointId = null);

/// <summary>Everything a world is made from: the level's terrain and what is placed in it, and how the player moves and fights.</summary>
public sealed record WorldSetup(Traversal Traversal, IChunkedTileMap2D TileMap, IReadOnlyList<LevelThing> Things)
{
    public IReadOnlyList<ObjectPlacement2D> Objects { get; init; } = [];
    public ImmutableArray<GiantTree> GiantTrees { get; init; } = [];
    public int PlayerMaximumHealth { get; init; } = 5;
    public SpellTuning Spells { get; init; } = new();
    /// <summary>Ignored when it names a checkpoint the level no longer has, or health the player cannot have.</summary>
    public SavedProgress? SavedProgress { get; init; }
    /// <summary>When true, dying leaves the player roaming as a ghost until they reach a resurrect shrine instead of auto-respawning.</summary>
    public bool GhostDeath { get; init; }

    public WorldSetup Validate()
    {
        Ensure.NotNull(Traversal);
        Ensure.NotNull(TileMap);
        Ensure.NotNull(Things);
        Ensure.NotNull(Objects);
        Ensure.ThrowIf(GiantTrees.IsDefault || GiantTrees.Any(tree => tree is null), "Trees must be initialized and non-null.", nameof(GiantTrees));
        Ensure.Positive(PlayerMaximumHealth);
        Ensure.NotNull(Spells);
        Spells.Validate();
        Traversal.ValidateScaleContract();
        return this;
    }
}

/// <summary>
/// The running level: its terrain, the player, the enemies and everything else that plays. It advances one fixed tick at a
/// time and knows nothing of input devices, drawing, sound or save files. What happened during a tick is in
/// <see cref="Events"/> until the next one.
/// </summary>
public sealed class World : IDisposable
{
    public const float TickSeconds = 1f / 60f;
    private const float DeathRestartSeconds = 1.1f;
    /// <summary>How far below the level's floor the player falls before coming back.</summary>
    private const float FallOutDepth = 260f;

    private readonly List<WorldEvent> _events = [];
    private Vector2f? _pendingTravel;
    private bool _mountHeld;
    private bool _disposed;

    public World(WorldSetup setup)
    {
        Setup = Ensure.RequireNotNull(setup).Validate();
        var traversal = setup.Traversal;
        var ids = new EntityIdAllocator2D();
        var collision = new CollisionSystem2D();
        var combatants = new Combatants();
        Physics = new PhysicsWorld2D(collision)
        {
            Gravity = new Vector2f(0f, -traversal.Gravity),
            MaxSubstepSeconds = TickSeconds,
            PositionIterations = 2,
            VelocityIterations = 2,
        };

        Level = new(traversal, setup.TileMap, Physics, ids, setup.Things, setup.GiantTrees, setup.Objects);
        var saved = setup.SavedProgress;
        var savedShrine = saved is { SavePointId: > 0 } ? Level.FindSavePoint(saved.Value.SavePointId) : null;
        var savedHealthValid = saved is { } progress &&
            (progress.IsGhost ? progress.HitPoints == 0 && setup.GhostDeath : progress.HitPoints > 0 && progress.HitPoints <= setup.PlayerMaximumHealth);
        var savedPosition = savedHealthValid && saved!.Value.Position is { } pos &&
            pos.X >= Level.TileMap.WorldBounds.Min.X && pos.X < Level.TileMap.WorldBounds.Max.X &&
            pos.Y >= Level.TileMap.WorldBounds.Min.Y && pos.Y < Level.TileMap.WorldBounds.Max.Y
            ? pos
            : (Vector2f?)null;

        Respawn = savedShrine is not null
            ? new(savedShrine.Position, savedHealthValid && savedPosition is null && !saved!.Value.IsGhost ? saved.Value.HitPoints : setup.PlayerMaximumHealth, savedShrine.ThingId)
            : new(Level.SpawnPoint, setup.PlayerMaximumHealth);

        var startPosition = savedPosition ?? (savedHealthValid && savedShrine is not null ? savedShrine.Position : Level.SpawnPoint);
        ResumedFromSave = savedPosition is not null || (savedHealthValid && savedShrine is not null);
        Level.UpdateStreaming(startPosition);

        Player = new(ids.Allocate(), collision, Physics, traversal, startPosition, Layers.Player, Layers.PlayerMask, Faction.Player, setup.PlayerMaximumHealth, tileMap: setup.TileMap);
        combatants.Register(Player);
        Combat = new(collision, combatants);
        // The player's sword timing, hit box and launch points come from its character, posed exactly as it is drawn.
        var hero = new HeroCombat(Roster.Hero, traversal.PlayerColliderSize);
        Level.SpawnEnemies(Combat, hero, setup.Spells);
        Arsenal = new Arsenal(Player.Body, collision, Layers.World, Faction.Player,
            bounds => Level.TryGetSpikeSource(bounds, out _), hero, (weapon, facing) => hero.RangedLaunchPoint(weapon, facing, Player.IsWallGripping) + SeatLift(hero), Player.Health, setup.Spells,
            Player.CapturePoseState, traversal.HardLandingSpeed);
        Player.AttachActions(Arsenal);
        Arsenal.AttachTelekinesis(Level, Player);
        Arsenal.SeatLift = () => SeatLift(hero);

        if (ResumedFromSave && saved!.Value.IsGhost)
        {
            Player.Health.Damage(Player.Health.Current);
            Player.EnterGhost();
        }
        else if (ResumedFromSave)
        {
            Player.Health.Reset(saved!.Value.HitPoints);
        }
        else
        {
            Player.Health.Reset(Respawn.HitPoints);
        }
        Arsenal.SyncPose(0, Player.Facing);
        Level.SetActiveSavePoint(Respawn.CheckpointId);
        Level.UpdateStreaming(Player.Position);
        _ = Level.UpdateSavePoints(Player.Body.Collider);

        Combat.DamageResolved += damage => _events.Add(new DamageDealt(damage));
        Player.JumpStarted += () => _events.Add(new PlayerJumped());
        Player.AirJumpStarted += () => _events.Add(new PlayerAirJumped(Player.Position));
        Player.Landed += speed => _events.Add(new PlayerLanded(speed));
        Player.Footstep += () => _events.Add(new PlayerStepped());
        Player.Damaged += () =>
        {
            Arsenal.Director.PlayHit();
            _events.Add(new PlayerDamaged());
        };
        Player.Died += () =>
        {
            Dismount(hop: false);
            if (Setup.GhostDeath)
            {
                Combat.Statuses.ClearFor(Player.Id);
                Player.EnterGhost();
                Arsenal.SyncPose(0, Player.Facing);
                _ = Level.UpdateSavePoints(Player.Body.Collider);
            }
            else
            {
                Arsenal.Director.PlayDeath();
                Arsenal.SyncPose(0, Player.Facing);
            }

            _events.Add(new PlayerDied());
        };
        Player.Blocked += position => _events.Add(new PlayerBlocked(position) { Weapon = Arsenal.GuardWeapon });
        Arsenal.WeaponOccurred += _events.Add;
    }

    public WorldSetup Setup { get; }
    public PhysicsWorld2D Physics { get; }
    public Level.Level Level { get; }
    public Player.Player Player { get; }
    public Arsenal Arsenal { get; }
    public Combat.Combat Combat { get; }
    public long Tick { get; private set; }
    /// <summary>What happened during the latest tick, in order.</summary>
    public IReadOnlyList<WorldEvent> Events => _events;
    /// <summary>Raised after combat damage resolves each live tick, before death/cast/progress handling.</summary>
    public event Action<PlayerCommand>? AfterDamage;
    /// <summary>Adds an event produced by an external simulation system to this tick's <see cref="Events"/>.</summary>
    public void Emit(WorldEvent occurrence) => _events.Add(occurrence);
    public RespawnPoint Respawn { get; private set; }
    /// <summary>Whether the player resumed from saved progress rather than starting fresh at the world's spawn.</summary>
    public bool ResumedFromSave { get; }
    /// <summary>Time left before a dead player comes back; zero while alive.</summary>
    public float RestartSeconds { get; private set; }

    /// <summary>Moves the player somewhere else in the level at the start of the next tick, as if it had respawned there. For playtesting.</summary>
    public void Travel(Vector2f destination)
    {
        Ensure.InRange(destination, Level.TileMap.WorldBounds.Min, Level.TileMap.WorldBounds.Max, bounds: RangeBounds.ClosedOpen);
        _pendingTravel = destination;
    }

    /// <summary>Pausing drops weapons, held rocks and ready blasts. Other casts in progress resume with the world.</summary>
    public void InterruptPlayer()
    {
        if (!Arsenal.IsCasting || Arsenal.CaptureCastState().ActiveSpell == SpellId.Telekinesis) Arsenal.InterruptActions();
    }

    /// <summary>Advances one tick. The command is what the player holds this tick; presses and releases are worked out from the tick before.</summary>
    public void Step(PlayerCommand command)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Ensure.ThrowIf(!(MathF.Abs(command.MoveX) <= 1f) || !(MathF.Abs(command.ClimbY) <= 1f), "Movement axes must be within -1 and 1.", nameof(command));
        Ensure.ThrowIf(!(MathF.Abs(command.Aim.X) <= 1f) || !(MathF.Abs(command.Aim.Y) <= 1f), "Aim axes must be within -1 and 1.", nameof(command));
        const float dt = TickSeconds;
        Tick++;
        _events.Clear();
        if (_pendingTravel is { } destination)
        {
            _pendingTravel = null;
            Respawn = new(destination, Player.Health.BaseMaximum);
            command = default;
            Level.SetActiveSavePoint(null);
            RespawnPlayer();
        }

        Level.UpdateStreaming(Player.Position);
        Level.UpdateWorldMotion(dt);
        Player.BeginFrame(dt);
        Level.Enemies.Update(dt, Player.Position, Combat.Statuses.Has(Player.Id, StatusEffectKind.Curse), targetAlive: !Player.IsGhost);
        var restarting = RestartSeconds > 0f;
        if (restarting)
        {
            RestartSeconds = Math.Max(0f, RestartSeconds - dt);
        }

        var mountPressed = command.MountHeld && !_mountHeld;
        _mountHeld = command.MountHeld;
        if (mountPressed && Player.IsAlive && !restarting && !Arsenal.IsCasting)
        {
            ToggleMount();
        }

        // A dead player only records the command, so a held button is not a fresh press when it comes back.
        Player.ApplyCommand(command, dt);
        Physics.Step(dt);
        Level.SyncMounts(dt);
        Player.UpdateMotionAndWeapons(dt);
        Level.Enemies.SyncAfterPhysics();

        if (restarting)
        {
            if (RestartSeconds <= 0f)
            {
                RespawnPlayer();
            }
        }
        else
        {
            ResolveDamage();
            AfterDamage?.Invoke(command);
            if (!Player.IsAlive)
            {
                if (Player.IsGhost)
                {
                    UpdateGhostProgress();
                }
                else
                {
                    RestartSeconds = DeathRestartSeconds;
                }
            }
            else
            {
                Arsenal.ResolveCast(Player.Facing, Combat);
                foreach (var mage in Level.Enemies.Casters)
                    mage.ResolveCast(Combat);
                UpdateProgress();
            }
        }

        Level.Enemies.DrainEvents(_events);
    }

    /// <summary>How far a rider is carried: within this of the mount's middle, feet near its feet.</summary>
    private const float MountReach = 70f, MountStep = 40f, DismountHopSpeed = 380f;

    /// <summary>Gets off the mount being ridden; otherwise onto the nearest riderless one within reach, from the ground.</summary>
    private void ToggleMount()
    {
        if (Player.Mount is not null)
        {
            Dismount(hop: true);
            return;
        }

        if (!Player.IsGrounded || Player.IsDashing || Player.IsClimbingLadder)
        {
            return;
        }

        Mounts.Mount? nearest = null;
        var nearestDistance = MountReach;
        foreach (var mount in Level.Mounts)
        {
            var offset = mount.Feet - Player.Feet;
            if (mount.IsEnabled && mount.Rider is null && MathF.Abs(offset.Y) <= MountStep && MathF.Abs(offset.X) <= nearestDistance)
            {
                nearest = mount;
                nearestDistance = MathF.Abs(offset.X);
            }
        }

        if (nearest is null)
        {
            return;
        }

        Arsenal.InterruptActions();
        var playerHalfHeight = Player.Position.Y - Player.Feet.Y;
        var slopeLift = Setup.Traversal.PlayerColliderSize.X * 0.5f * MathF.Abs(MathF.Tan(nearest.Pitch));
        var targetY = nearest.Pitch != 0f
            ? nearest.Feet.Y + playerHalfHeight + slopeLift
            : Player.Position.Y;
        Player.Body.Position = new(nearest.Body.Position.X, targetY);
        Player.Body.LinearVelocity = Vector2f.Zero;
        nearest.TakeRider(Player);
        Player.Ride(nearest);
        nearest.SyncAfterPhysics(0f);
        Arsenal.SyncPose(0, Player.Facing);
        _events.Add(new PlayerMounted(Player.Position));
    }

    private void Dismount(bool hop)
    {
        if (Player.Mount is not { } mount)
        {
            return;
        }

        mount.Release();
        Player.Ride(null);
        if (hop)
        {
            Player.Body.LinearVelocity = new(Player.Body.LinearVelocity.X, DismountHopSpeed);
            _events.Add(new PlayerDismounted(Player.Position));
        }
    }

    /// <summary>How far above the ground a rider's hands are than on foot, so what is shot leaves from the saddle.</summary>
    private Vector2f SeatLift(HeroCombat hero) => Player.Mount is { } mount
        ? new(0f, mount.Seat.Y - Player.Feet.Y - hero.HipHeight)
        : default;

    private void ResolveDamage()
    {
        if (Player.IsAlive)
        {
            var cutting = Arsenal.GetActiveSwordHitboxes();
            for (var i = 0; i < cutting.Count; i++)
            {
                Level.CutGrass(cutting[i].WorldBounds);
            }
        }

        // Everything is where it ends this tick: weapons swung, enemies posed, shots flown. Now who hit whom.
        Level.Enemies.AdvanceShots();
        // Settle fuses and status timers before new projectile contacts so fresh applications get their full interval.
        Arsenal.ResolveStickyBlasts(Combat, TickSeconds);
        foreach (var mage in Level.Enemies.Casters)
            mage.Magic!.ResolveStickyBlasts(Combat, TickSeconds);
        Combat.Statuses.Update(TickSeconds, Combat, _events);
        Arsenal.ResolveMeteors(Combat, TickSeconds);
        foreach (var mage in Level.Enemies.Casters)
            mage.Magic!.ResolveMeteors(Combat, TickSeconds);
        Combat.Resolve();
        Player.BounceFromDownAttack();
        if (!Player.DownAttackBouncedThisFrame && Level.TryGetSpikeSource(Player.Body.WorldBounds, out var sourceX))
        {
            Player.TryTakeDamageFromX(1, sourceX, 180f, 300f);
        }
    }

    private void UpdateProgress()
    {
        if (Level.UpdateSavePoints(Player.Body.Collider) is { } checkpoint)
        {
            Player.Health.Reset();
            Respawn = new(checkpoint.Position, Player.Health.BaseMaximum, checkpoint.ThingId);
            Level.SetActiveSavePoint(checkpoint.ThingId);
            _events.Add(new CheckpointActivated(checkpoint.ThingId, Respawn.HitPoints, Player.Position));
        }

        if (Player.Position.Y < Level.TileMap.WorldBounds.Min.Y - FallOutDepth)
        {
            RespawnPlayer();
        }
    }

    private void UpdateGhostProgress()
    {
        if (Level.UpdateSavePoints(Player.Body.Collider) is { } shrine)
        {
            ResurrectPlayer(shrine);
            return;
        }

        if (Player.Position.Y < Level.TileMap.WorldBounds.Min.Y - FallOutDepth)
        {
            Player.Body.Position = Respawn.Position;
            Player.Body.LinearVelocity = Vector2f.Zero;
            Level.UpdateStreaming(Respawn.Position);
            _ = Level.UpdateSavePoints(Player.Body.Collider);
        }
    }

    private void ResurrectPlayer(LevelThing shrine)
    {
        RestartSeconds = 0f;
        Combat.Statuses.ClearFor(Player.Id);
        Player.Resurrect();
        Respawn = new(shrine.Position, Player.Health.BaseMaximum, shrine.ThingId);
        Level.SetActiveSavePoint(shrine.ThingId);
        Arsenal.SyncPose(0, Player.Facing);
        _events.Add(new PlayerResurrected(Player.Position));
    }

    private void RespawnPlayer()
    {
        RestartSeconds = 0f;
        Dismount(hop: false);
        Combat.Statuses.ClearFor(Player.Id);
        foreach (var mage in Level.Enemies.Casters)
            mage.ResetSpells();
        Player.Reset(Respawn.Position, Respawn.HitPoints);
        Arsenal.SyncPose(0, Player.Facing);
        Level.UpdateStreaming(Respawn.Position);
        _ = Level.UpdateSavePoints(Player.Body.Collider);
        _events.Add(new PlayerRespawned(Respawn.Position));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Level.Dispose();
    }
}
