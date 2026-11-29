using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>Collision layers shared by everything in a world.</summary>
public static class Layers
{
    public const uint World = 1u << 0;
    public const uint Player = 1u << 1;
    public const uint Enemy = 1u << 2;
}

/// <summary>Where a returning player resumes: the checkpoint and health they saved with.</summary>
public readonly record struct SavedProgress(long SavePointId, int HitPoints);

/// <summary>Where the player comes back after dying or falling out of the level.</summary>
public readonly record struct RespawnPoint(Vector2f Position, int HitPoints, long? CheckpointId = null);

/// <summary>Everything a world is made from: the level's terrain and what is placed in it, and how the player moves and fights.</summary>
public sealed record WorldSetup(TraversalMetrics2D Traversal, IChunkedTileMap2D TileMap, IReadOnlyList<WorldThingSpec2D> Things)
{
    public IReadOnlyList<ObjectPlacement2D> Objects { get; init; } = [];
    public ImmutableArray<WorldZone2D> Zones { get; init; } = [];
    public ImmutableArray<GiantTree2D> GiantTrees { get; init; } = [];
    public int PlayerMaximumHealth { get; init; } = 5;
    public SpellTuning2D Spells { get; init; } = new();
    /// <summary>The enemy that must fall before the goal opens.</summary>
    public long? GoalGuardianThingId { get; init; }
    /// <summary>Ignored when it names a checkpoint the level no longer has, or health the player cannot have.</summary>
    public SavedProgress? SavedProgress { get; init; }

    public WorldSetup Validate()
    {
        Ensure.ThrowIfNull(Traversal);
        Ensure.ThrowIfNull(TileMap);
        Ensure.ThrowIfNull(Things);
        Ensure.ThrowIfNull(Objects);
        Ensure.ThrowIf(GiantTrees.IsDefault || GiantTrees.Any(tree => tree is null), "Trees must be initialized and non-null.", nameof(GiantTrees));
        Ensure.ThrowIf(Zones.IsDefault || Zones.Any(z => z is null) || Zones.Select(z => z.Id).Distinct(StringComparer.Ordinal).Count() != Zones.Length, "Zones must be initialized and have unique IDs.", nameof(Zones));
        Ensure.Positive(PlayerMaximumHealth);
        Ensure.ThrowIfNull(Spells);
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
    public const float TickSeconds = 1f / 120f;
    private const float DeathRestartSeconds = 1.1f;
    /// <summary>How far below the level's floor the player falls before coming back.</summary>
    private const float FallOutDepth = 260f;

    private readonly List<WorldEvent> _events = [];
    private Vector2f? _pendingTravel;
    private bool _goalEligible = true;
    private bool _disposed;

    public World(WorldSetup setup)
    {
        Setup = Ensure.RequireNotNull(setup).Validate();
        var traversal = setup.Traversal;
        var ids = new EntityIdAllocator2D();
        var collision = new CollisionSystem2D();
        var combatants = new CombatantRegistry2D();
        Physics = new PhysicsWorld2D(collision)
        {
            Gravity = new Vector2f(0f, -traversal.Gravity),
            MaxSubstepSeconds = TickSeconds,
            PositionIterations = 3,
            VelocityIterations = 2,
        };

        Level = new SideScrollerLevel2D(traversal, setup.TileMap, setup.Things, setup.Zones, setup.GiantTrees, setup.Objects);
        Respawn = setup.SavedProgress is { HitPoints: > 0 } saved && saved.HitPoints <= setup.PlayerMaximumHealth && Level.FindSavePoint(saved.SavePointId) is { } savePoint
            ? new(savePoint.Position, saved.HitPoints, savePoint.ThingId)
            : new(Level.SpawnPoint, setup.PlayerMaximumHealth);
        Level.CreateSimulation(collision, Physics, ids, Layers.World, Layers.Player, Layers.Enemy);
        Level.UpdateStreaming(Respawn.Position);

        Player = new Person2D(ids.Allocate(), collision, Physics, traversal, Respawn.Position, Layers.Player, Layers.World, CombatFaction2D.Player, setup.PlayerMaximumHealth, tileMap: setup.TileMap);
        combatants.Register(Player);
        Combat = new CombatSystem2D(collision, combatants);
        Level.CreateAuthoredWorldThings(Combat, setup.GoalGuardianThingId);
        // The player's sword timing, hit box and muzzle come from its character, posed exactly as it is drawn.
        var hero = new Hero2D(GameCharacters.Hero, traversal.PlayerColliderSize);
        Arsenal = new PersonArsenal2D(ids, Player.Body, collision, Layers.World, Layers.Enemy, CombatFaction2D.Player, Combat,
            bounds => Level.TryGetSpikeSource(bounds, out _), hero, facing => hero.Muzzle(facing, Player.IsWallGripping), Player.Health, setup.Spells);
        Player.AttachActions(Arsenal);

        Player.Health.Reset(Respawn.HitPoints);
        Level.SetActiveSavePoint(Respawn.CheckpointId);
        Level.UpdateStreaming(Player.Position);
        _ = Level.UpdateSavePoints(0f, Player.WorldObject.WorldBounds);

        Combat.DamageResolved += damage => _events.Add(new DamageDealt(damage));
        Player.JumpStarted += () => _events.Add(new PlayerJumped());
        Player.AirJumpStarted += () => _events.Add(new PlayerAirJumped(Player.Position));
        Player.Landed += speed => _events.Add(new PlayerLanded(speed));
        Player.Footstep += () => _events.Add(new PlayerStepped());
        Player.Damaged += () => _events.Add(new PlayerDamaged());
        Player.Died += () => _events.Add(new PlayerDied());
        Arsenal.WeaponOccurred += _events.Add;
        Arsenal.MeleeAttackStarted += _ => _events.Add(new PlayerAttacked(PlayerAttackKind2D.Melee));
        Arsenal.DownAttackStarted += _ => _events.Add(new PlayerAttacked(PlayerAttackKind2D.Downward));
        Arsenal.ShotStarted += () => _events.Add(new PlayerAttacked(PlayerAttackKind2D.Shot));
    }

    public WorldSetup Setup { get; }
    public PhysicsWorld2D Physics { get; }
    public SideScrollerLevel2D Level { get; }
    public Person2D Player { get; }
    public PersonArsenal2D Arsenal { get; }
    public CombatSystem2D Combat { get; }
    public long Tick { get; private set; }
    /// <summary>What happened during the latest tick, in order.</summary>
    public IReadOnlyList<WorldEvent> Events => _events;
    public RespawnPoint Respawn { get; private set; }
    /// <summary>Time left before a dead player comes back; zero while alive.</summary>
    public float RestartSeconds { get; private set; }
    public bool ReachedGoal { get; private set; }

    /// <summary>Moves the player somewhere else in the level at the start of the next tick, as if it had respawned there. For playtesting.</summary>
    public void Travel(Vector2f destination)
    {
        Ensure.InRange(destination, Level.TileMap.WorldBounds.Min, Level.TileMap.WorldBounds.Max, bounds: RangeBounds.ClosedOpen);
        _pendingTravel = destination;
    }

    /// <summary>Stops whatever the player is in the middle of: a swing, a charging shot, a heal. Call when play is paused.</summary>
    public void InterruptPlayer() => Arsenal.InterruptPrimary();

    /// <summary>Advances one tick. The command is what the player holds this tick; presses and releases are worked out from the tick before.</summary>
    public void Step(PersonCommand2D command)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Ensure.ThrowIf(!(MathF.Abs(command.MoveX) <= 1f) || !(MathF.Abs(command.ClimbY) <= 1f), "Movement axes must be within -1 and 1.", nameof(command));
        const float dt = TickSeconds;
        Tick++;
        _events.Clear();
        if (_pendingTravel is { } destination)
        {
            _pendingTravel = null;
            Respawn = new(destination, Player.Health.Maximum);
            command = default;
            _goalEligible = destination.X < Level.GoalX;
            Level.SetActiveSavePoint(null);
            RespawnPlayer();
        }

        Level.UpdateStreaming(Player.Position);
        Level.UpdateWorldMotion(dt);
        Player.BeginFrame(dt);
        Level.EnemySystem.Update(dt, Player.Position);
        var restarting = RestartSeconds > 0f;
        if (restarting)
        {
            RestartSeconds = Math.Max(0f, RestartSeconds - dt);
        }

        // A dead player only records the command, so a held button is not a fresh press when it comes back.
        Player.ApplyCommand(command, dt);
        Physics.Step(dt);
        Player.UpdateAfterPhysics(dt);
        Level.EnemySystem.SyncAfterPhysics();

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
            if (!Player.IsAlive)
            {
                RestartSeconds = DeathRestartSeconds;
            }
            else
            {
                UpdateProgress(dt);
            }
        }

        Level.EnemySystem.DrainEvents(_events);
    }

    private void ResolveDamage()
    {
        if (Player.IsAlive)
        {
            foreach (var hitbox in Arsenal.GetActiveSwordHitboxes())
            {
                Level.CutGrass(hitbox.WorldBounds);
            }
        }

        Level.EnemySystem.ResolvePlayerHits(Player);
        if (!Player.DownAttackBouncedThisFrame && Level.TryGetSpikeSource(Player.WorldObject.WorldBounds, out var sourceX))
        {
            Player.TryTakeDamageFromX(1, sourceX, 180f, 300f);
        }
    }

    private void UpdateProgress(float dt)
    {
        var bounds = Player.WorldObject.WorldBounds;
        if (Level.UpdateSavePoints(dt, bounds) is { } checkpoint)
        {
            Player.Health.Reset();
            Respawn = new(checkpoint.Position, Player.Health.Current, checkpoint.ThingId);
            Level.SetActiveSavePoint(checkpoint.ThingId);
            _events.Add(new CheckpointActivated(checkpoint.ThingId, Player.Health.Current, Player.Position));
        }

        if (Player.Position.Y < Level.TileMap.WorldBounds.Min.Y - FallOutDepth)
        {
            RespawnPlayer();
        }
        else if (_goalEligible && !ReachedGoal && Level.CanReachGoal(bounds))
        {
            ReachedGoal = true;
            _events.Add(new GoalReached());
        }
    }

    private void RespawnPlayer()
    {
        RestartSeconds = 0f;
        Player.Reset(Respawn.Position, Respawn.HitPoints);
        Level.UpdateStreaming(Respawn.Position);
        _ = Level.UpdateSavePoints(0f, Player.WorldObject.WorldBounds);
        ReachedGoal = false;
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
