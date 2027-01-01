using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class SpellCastingTests
{
    private static readonly PlayerCommand Spell1 = new() { Spell1Held = true }; // EnergyBolt by default
    private static readonly PlayerCommand Spell2 = new() { Spell2Held = true }; // Explode by default
    private static readonly PlayerCommand Spell3 = new() { Spell3Held = true }; // GreaterHeal by default
    private static readonly PlayerCommand Spell4 = new() { Spell4Held = true }; // Lightning in the shared arena
    private const int CastTicks = 8;
    private static readonly SpellLoadout WithRocks = SpellLoadout.Starting.With(3, SpellId.Telekinesis);

    [Theory]
    [InlineData(SpellId.Curse, 20, 27)]
    [InlineData(SpellId.MagicDart, 5, 9)]
    public void SpiritSpellsFireFromTheSpellbookAndStopAtWalls(SpellId spell, int cost, int ticks)
    {
        foreach (var wall in new[] { false, true })
        {
            using var world = Arena(enemySide: 1, wall: wall);
            world.Arsenal.EquipSpells(SpellLoadout.Starting.With(0, spell));
            var enemy = Assert.Single(world.Level.Enemies.All);
            var hp = enemy.Health;
            world.Step(Spell1);
            for (var i = 1; i < ticks; i++) world.Step(default);
            var spells = world.Player.CaptureState().Spells;
            Assert.Equal(90 - cost, spells.Energy);
            Assert.Single(spell == SpellId.Curse ? spells.Curses : spells.MagicDarts);
            for (var i = 0; i < 30; i++) world.Step(default);
            Assert.Equal(!wall && spell == SpellId.Curse, world.Combat.Statuses.Has(enemy.Id, StatusEffectKind.Curse));
            Assert.Equal(!wall && spell == SpellId.MagicDart ? 1 : 0, hp.Maximum - hp.Current);
        }
    }

    [Fact]
    public void TelekinesisGuideAndFlightStopAtTheSameWall()
    {
        using var world = Arena(enemySide: 1, wall: true);
        world.Arsenal.EquipSpells(WithRocks);
        for (var i = 0; i < 18; i++) world.Step(Spell4);
        var held = Assert.IsType<HeldRockState>(world.Player.CaptureState().Spells.HeldRock);
        Assert.True(held.Position.X + 11 < 64);
        Assert.Equal(0, held.ClearTicks);
        world.Step(default);
        world.Step(default);
        Assert.Single(world.Events.OfType<RockShattered>());
        Assert.Empty(world.Player.CaptureState().Spells.ThrownRocks);
        var enemy = Assert.Single(world.Level.Enemies.All);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);
    }

    [Fact]
    public void TelekinesisSteersBehindThePlayerAndHitsOnceOnRelease()
    {
        using var world = Arena(enemySide: -1);
        world.Arsenal.EquipSpells(WithRocks);
        var enemy = Assert.Single(world.Level.Enemies.All);
        world.Player.Face(1);
        for (var i = 0; i < 18; i++) world.Step(Spell4 with { Aim = Vector2f.UnitY });
        var held = world.Player.CaptureState().Spells;
        Assert.True(held.HeldRock?.Position.Y > world.Player.Position.Y + 60);
        Assert.Equal(90, held.Energy);
        for (var i = 0; i < 15; i++) world.Step(Spell4 with { Aim = -Vector2f.UnitX });
        Assert.True(world.Player.CaptureState().Spells.HeldRock?.Position.X < -60);
        Assert.Equal(1f, world.Player.Facing);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);

        world.Step(default);
        Assert.Single(world.Events.OfType<RockThrown>());
        var released = world.Player.CaptureState().Spells;
        Assert.Null(released.HeldRock);
        Assert.Equal(90 - world.Setup.Spells.TelekinesisCost, released.Energy);
        Assert.True(Assert.Single(released.ThrownRocks).Velocity.X < 0);
        var impacts = 0;
        for (var i = 0; i < 30; i++)
        {
            world.Step(default);
            impacts += world.Events.OfType<RockShattered>().Count();
        }
        Assert.Equal(1, impacts);
        Assert.Equal(enemy.Health.Maximum - world.Setup.Spells.TelekinesisDamage, enemy.Health.Current);
        Assert.Empty(world.Player.CaptureState().Spells.ThrownRocks);
    }

    [Fact]
    public void TelekinesisTapThrowsForwardAndRocksReturnAfterTravelAndCooldown()
    {
        using var world = Arena();
        world.Arsenal.EquipSpells(WithRocks);
        world.Step(default);
        var initial = world.Player.CaptureState().Spells.LooseRocks;
        Assert.True(initial.Length >= 6);
        world.Step(Spell4);
        Assert.DoesNotContain(world.Events, e => e is RockGrabMissed);
        for (var i = 0; i < 12; i++) world.Step(default);
        var state = world.Player.CaptureState().Spells;
        Assert.True(Assert.Single(state.ThrownRocks).Velocity.X > 0);
        Assert.Equal(initial.Length - 1, state.LooseRocks.Length);
        for (var i = 0; i < 310; i++) world.Step(default);
        Assert.Equal(initial.ToArray(), world.Player.CaptureState().Spells.LooseRocks.ToArray());
        world.Travel(new(7600, 28));
        world.Step(default);
        Assert.Contains(world.Player.CaptureState().Spells.LooseRocks, p => MathF.Abs(p.X - 7600) < 250);
        Assert.DoesNotContain(world.Player.CaptureState().Spells.LooseRocks, p => initial.Contains(p));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void TelekinesisPauseRestoresTheStoneWithoutFiring(int ticks)
    {
        using var world = Arena();
        world.Arsenal.EquipSpells(WithRocks);
        for (var i = 0; i < ticks; i++) world.Step(Spell4);
        var before = world.Player.CaptureState().Spells;
        Assert.NotNull(before.HeldRock);
        world.InterruptPlayer();
        for (var i = 0; i < 20; i++) world.Step(default);
        var after = world.Player.CaptureState().Spells;
        Assert.Null(after.HeldRock);
        Assert.Equal(before.LooseRocks.Length + 1, after.LooseRocks.Length);
        Assert.Equal(before.Energy, after.Energy);
        Assert.Empty(after.ThrownRocks);
    }

    [Fact]
    public void TelekinesisCannotPullThroughWallsOrSpendEnergyOnAMiss()
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 || (x is 15 or 17 && y is >= 20 and < 26) ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map, [new(1, ThingKind.PlayerSpawn, "Caster", true, new(16, 28))]));
        world.Arsenal.EquipSpells(WithRocks);
        for (var i = 0; i < 8; i++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        Assert.Contains(world.Player.CaptureState().Spells.LooseRocks, p => MathF.Abs(p.X) < 300);
        world.Step(Spell4);
        Assert.Single(world.Events.OfType<RockGrabMissed>());
        Assert.Equal(SpellId.None, world.Player.CaptureState().Spells.ActiveSpell);
        world.Step(Spell4);
        Assert.DoesNotContain(world.Events, e => e is RockGrabMissed);
        world.Step(default);
        world.Step(Spell4);
        Assert.Single(world.Events.OfType<RockGrabMissed>());
        for (var i = 0; i < 20; i++) world.Step(default);
        Assert.Equal(90, world.Player.CaptureState().Spells.Energy);
    }

    [Fact]
    public void InsufficientEnergyDoesNotSignalAMissedRockGrab()
    {
        using var world = Arena(energy: 0);
        world.Arsenal.EquipSpells(WithRocks);
        world.Step(Spell4);
        Assert.DoesNotContain(world.Events, e => e is RockGrabMissed);
        Assert.Null(world.Player.CaptureState().Spells.HeldRock);
    }

    private static World Arena(int energy = 90, int enemySide = 0, bool wall = false, bool horse = false, SpellTuning? tuning = null)
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 || (wall && x == 18 && y is 20 or 21) ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things = [new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28))];
        if (enemySide != 0)
            things.Add(new(2, ThingKind.Enemy, "Target", true, new(enemySide * 200, 36)) { Enemy = Roster.ClubCaveman });
        if (horse)
            things.Add(new(3, ThingKind.Mount, "Horse", true, new(40, 36)) { Mount = Roster.Horse });
        var world = new World(new(TestLevels.Body(), map, things)
        {
            Spells = tuning ?? new()
            {
                StartingEnergy = energy,
                EnergyPerSecond = 0,
                EnergyBoltSeconds = CastTicks * World.TickSeconds,
                GreaterHealSeconds = CastTicks * World.TickSeconds
            }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        world.Arsenal.EquipWeapons(default);
        return world;
    }

    [Fact]
    public void PoseCaptureIncludesCastProgressWithoutCopyingFlyingShots()
    {
        using var world = Arena();
        world.Step(Spell1);
        for (var i = 1; i < CastTicks; i++) world.Step(default);
        world.Step(Spell2);

        var full = world.Player.CaptureState().Spells;
        var pose = world.Player.CapturePoseState().Spells;
        Assert.Single(full.EnergyBolts);
        Assert.Empty(pose.EnergyBolts);
        Assert.True(pose.IsCastingOffensive);
        Assert.Equal(SpellId.Explode, pose.ActiveSpell);
        Assert.Equal(full.CastProgress, pose.CastProgress);
        Assert.Equal(full.Energy, pose.Energy);

        world.Arsenal.EquipSpells(default);
        Assert.False(world.Player.CaptureState().Spells.IsCasting);
        Assert.Single(world.Player.CaptureState().Spells.EnergyBolts);
        world.Arsenal.Reset();
        Assert.Empty(world.Player.CaptureState().Spells.EnergyBolts);
        Assert.Single(full.EnergyBolts);
    }

    [Fact]
    public void TappedEnergyBoltLocksMovementAndAttacksUntilItFires()
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(new(WeaponId.Sword, WeaponId.Bow));
        var start = world.Player.Position;
        world.Step(Spell1);
        var escape = new PlayerCommand { MoveX = -1, DashHeld = true, JumpHeld = true, LeftWeaponHeld = true };
        for (var tick = 1; tick < CastTicks; tick++)
        {
            world.Step(tick == 1 ? new() { RightWeaponHeld = true } : escape);
            var player = world.Player.CaptureState();
            Assert.Equal(start, player.Position);
            Assert.Equal(1f, player.Facing);
            Assert.True(player.IsGrounded);
            Assert.False(player.IsDashing || player.IsDrawingBow || player.Action.IsActive);
        }
        Assert.Single(world.Events.OfType<EnergyBoltFired>());
        Assert.True(Assert.Single(world.Player.CaptureState().Spells.EnergyBolts).Velocity.X > 0);

        // Held movement resumes. Presses made during the cast aren't queued.
        world.Step(escape);
        var moving = world.Player.CaptureState();
        Assert.True(moving.Position.X < start.X);
        Assert.True(moving.IsGrounded);
        Assert.False(moving.IsDashing || moving.Action.IsActive);
    }

    [Fact]
    public void PausingAndTryingToMountCannotCancelACast()
    {
        using var world = Arena(horse: true);
        var mount = new PlayerCommand { MountHeld = true };
        world.Step(Spell1);
        world.InterruptPlayer();
        world.Step(mount);
        Assert.Null(world.Player.Mount);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        for (var tick = 2; tick < CastTicks; tick++) world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBoltFired>());
        world.Step(mount);
        Assert.NotNull(world.Player.Mount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void TappingEnergyBoltWithoutAWeaponCastsThenHitsOneEnemy(int side)
    {
        using var world = Arena(enemySide: side);
        var enemy = Assert.Single(world.Level.Enemies.All);
        world.Player.Face(side);
        world.Step(Spell1);
        for (var tick = 1; tick < CastTicks; tick++)
        {
            var casting = world.Player.CaptureState().Spells;
            Assert.True(casting.IsCastingOffensive);
            Assert.Equal(SpellId.EnergyBolt, casting.ActiveSpell);
            Assert.Equal(90, casting.Energy);
            Assert.Empty(casting.EnergyBolts);
            world.Step(default);
        }
        var fired = Assert.Single(world.Events.OfType<EnergyBoltFired>());
        var released = world.Player.CaptureState().Spells;
        var orb = Assert.Single(released.EnergyBolts);
        Assert.Equal(fired.Position, orb.Origin);
        Assert.Equal(side, MathF.Sign(orb.Velocity.X));
        Assert.False(released.IsCastingOffensive);
        Assert.Equal(90 - world.Setup.Spells.EnergyBoltCost, released.Energy);
        Assert.Empty(world.Arsenal.Shots);

        var impacts = 0;
        for (var i = 0; i < 65; i++)
        {
            world.Step(default);
            impacts += world.Events.OfType<EnergyBoltImpact>().Count();
        }
        Assert.Equal(1, impacts);
        Assert.Equal(enemy.Health.Maximum - world.Setup.Spells.EnergyBoltDamage, enemy.Health.Current);
        Assert.Empty(world.Player.CaptureState().Spells.EnergyBolts);
    }

    [Fact]
    public void HeldEnergyBoltFiresOnceOnReleaseAndStopsAtTerrain()
    {
        using var world = Arena(wall: true);
        for (var i = 0; i < 60; i++)
        {
            world.Step(Spell1);
            Assert.DoesNotContain(world.Events, e => e is EnergyBoltFired);
        }
        var held = world.Player.CaptureState().Spells;
        Assert.False(held.IsCastingOffensive);
        Assert.True(held.IsSpellReady);
        Assert.Equal(1f, held.CastProgress);
        Assert.Empty(held.EnergyBolts);
        Assert.Equal(90, held.Energy);

        var shots = 0;
        var impacts = 0;
        for (var i = 0; i < 60; i++)
        {
            world.Step(default);
            shots += world.Events.OfType<EnergyBoltFired>().Count();
            impacts += world.Events.OfType<EnergyBoltImpact>().Count();
        }
        Assert.Equal(1, shots);
        Assert.Equal(1, impacts);
        Assert.Empty(world.Player.CaptureState().Spells.EnergyBolts);
        Assert.Equal(60, world.Player.CaptureState().Spells.Energy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadyProjectileCanBeReleasedWhileMovingAndAttacking(bool explode)
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(WeaponLoadout.Starting);
        var button = explode ? Spell2 : Spell1;
        var duration = explode ? world.Setup.Spells.ExplodeSeconds : world.Setup.Spells.EnergyBoltSeconds;
        var ticks = (int)MathF.Round(duration / World.TickSeconds);
        var start = world.Player.Position;
        world.Step(button);
        for (var i = 1; i < ticks; i++) world.Step(button with { MoveX = -1, RightWeaponHeld = true });
        Assert.Equal(start, world.Player.Position);
        Assert.False(world.Arsenal.IsHoldingShield);
        Assert.False(world.Arsenal.IsMeleeAttackActive);

        world.Step(button with { MoveX = -1, LeftWeaponHeld = true });
        var moving = world.Player.CaptureState();
        Assert.True(moving.Position.X < start.X);
        Assert.Equal(WeaponId.Sword, moving.Action.Weapon);
        Assert.False(moving.Spells.IsCastingOffensive);
        Assert.True(moving.Spells.IsSpellReady);
        Assert.Equal(1f, moving.Spells.CastProgress);
        Assert.Empty(moving.Spells.EnergyBolts);
        Assert.Empty(moving.Spells.ExplodeShots);

        world.Step(new() { MoveX = -1, LeftWeaponHeld = true });
        var released = world.Player.CaptureState();
        Assert.True(released.Action.IsActive);
        var shot = Assert.Single(explode ? released.Spells.ExplodeShots : released.Spells.EnergyBolts);
        Assert.True(shot.Velocity.X < 0);
        Assert.True(shot.Origin.X < released.Position.X);
        Assert.Equal(60, released.Spells.Energy);
        Assert.Equal(0f, released.Spells.CastProgress);
    }

    [Fact]
    public void ReleasingAReadyBoltDoesNotCancelABowDraw()
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(new(WeaponId.Bow, WeaponId.Sword));
        for (var i = 0; i < CastTicks; i++) world.Step(Spell1);
        world.Step(Spell1 with { LeftWeaponHeld = true });
        Assert.True(world.Arsenal.IsDrawingBow);
        world.Step(new() { LeftWeaponHeld = true });
        Assert.True(world.Arsenal.IsDrawingBow);
        Assert.Single(world.Events.OfType<EnergyBoltFired>());
    }

    [Fact]
    public void PausingDropsAReadySpellWithoutFiringOnResume()
    {
        using var world = Arena();
        for (var i = 0; i < CastTicks; i++) world.Step(Spell1);
        world.InterruptPlayer();
        world.Step(default);
        var spells = world.Player.CaptureState().Spells;
        Assert.Equal(0f, spells.CastProgress);
        Assert.Empty(spells.EnergyBolts);
        Assert.Equal(90, spells.Energy);
    }

    [Fact]
    public void OtherSpellsCannotStartDuringCastingOrWhileReady()
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var all = Spell1 with { Spell2Held = true, Spell3Held = true, Spell4Held = true };
        world.Step(Spell1);
        world.Step(all);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        Assert.Equal(SpellId.EnergyBolt, world.Player.CaptureState().Spells.ActiveSpell);
        Assert.DoesNotContain(world.Events, e => e is HealStarted);
        for (var i = 2; i < CastTicks; i++) world.Step(Spell1);
        world.Step(all);
        var held = world.Player.CaptureState().Spells;
        Assert.Equal(1f, held.CastProgress);
        Assert.Equal(SpellId.EnergyBolt, held.ActiveSpell);
        Assert.False(held.IsHealing);
        world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBoltFired>());
        world.Step(Spell2);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        Assert.Equal(SpellId.Explode, world.Player.CaptureState().Spells.ActiveSpell);
    }

    [Fact]
    public void DamageAfterCastingDoesNotLoseTheReadySpell()
    {
        using var world = Arena();
        for (var i = 0; i < CastTicks; i++) world.Step(Spell1);
        Assert.True(world.Player.TakeDamage(1, new(0, 300)));
        world.Step(Spell1);
        Assert.False(world.Player.IsGrounded);
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);
        Assert.Equal(1f, world.Player.CaptureState().Spells.CastProgress);
        world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBoltFired>());
    }

    [Fact]
    public void ExplodeWaitsItsFullFuseAndDetonatesWhereTheTargetMoved()
    {
        using var world = Arena(enemySide: 1);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var startingHealth = enemy.Health.Current;
        var fired = 0;
        var spells = world.Player.CaptureState().Spells;
        for (var tick = 0; tick < 120 && spells.ExplodeCharges.IsEmpty; tick++)
        {
            world.Step(tick == 0 ? Spell2 : default);
            fired += world.Events.OfType<ExplodeFired>().Count();
            spells = world.Player.CaptureState().Spells;
        }

        Assert.Equal(1, fired);
        Assert.Equal(60, spells.Energy);
        Assert.Empty(spells.ExplodeShots);
        var charge = Assert.Single(spells.ExplodeCharges);
        Assert.Equal(enemy.Id, charge.TargetId);
        Assert.Equal(0f, charge.FuseProgress);
        Assert.Equal(startingHealth, enemy.Health.Current);

        var localPoint = enemy.Body.Pose.InverseTransformPoint(charge.Position);
        enemy.Body.Position += new Vector2f(300, 0);
        var fuseTicks = (int)MathF.Round(world.Setup.Spells.ExplodeFuseSeconds / World.TickSeconds);
        for (var tick = 1; tick < fuseTicks; tick++)
        {
            world.Step(default);
            Assert.DoesNotContain(world.Events, e => e is ExplodeDetonated);
            Assert.Equal(startingHealth, enemy.Health.Current);
        }

        var armed = Assert.Single(world.Player.CaptureState().Spells.ExplodeCharges);
        Assert.Equal(enemy.Body.Pose.TransformPoint(localPoint), armed.Position);
        Assert.NotEqual(charge.Position, armed.Position);

        world.Step(default);

        var burst = Assert.Single(world.Events.OfType<ExplodeDetonated>());
        Assert.Equal(enemy.Id, burst.TargetId);
        Assert.Equal(enemy.Body.Pose.TransformPoint(localPoint), burst.Position);
        Assert.Equal(Math.Max(0, startingHealth - world.Setup.Spells.ExplodeDamage), enemy.Health.Current);
        Assert.Equal(enemy.Id, Assert.Single(world.Events.OfType<DamageDealt>()).Damage.TargetId);
        Assert.Empty(world.Player.CaptureState().Spells.ExplodeCharges);

        world.Step(default);
        Assert.DoesNotContain(world.Events, e => e is ExplodeDetonated or ExplodeFired);
    }

    [Fact]
    public void ExplodeFizzlesOnTerrainWithoutArming()
    {
        using var world = Arena(enemySide: 1, wall: true);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var fizzles = 0;
        const int ticks = 90;
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(tick == 0 ? Spell2 : default);
            fizzles += world.Events.OfType<ExplodeFizzled>().Count();
            Assert.Empty(world.Player.CaptureState().Spells.ExplodeCharges);
        }

        Assert.Equal(1, fizzles);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);
        Assert.Empty(world.Player.CaptureState().Spells.ExplodeShots);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHitOnTheFinalCastingTickCancelsEitherCastWithoutSpendingEnergy(bool healing)
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var command = healing ? Spell3 : Spell1;
        for (var i = 0; i < CastTicks - 1; i++) world.Step(command);
        var started = world.Player.CaptureState().Spells;
        Assert.True(healing ? started.IsHealing : started.IsCastingOffensive);
        var map = Assert.IsType<EditableTileMap2D>(world.Setup.TileMap);
        map.SetTile(16, 20, new(TileKind2D.Spikes, 0));
        world.Step(command with { DashHeld = true });
        Assert.Contains(world.Events, e => e is PlayerDamaged);
        Assert.DoesNotContain(world.Events, e => e is EnergyBoltFired or HealCompleted);
        for (var i = 0; i < CastTicks * 2; i++) world.Step(command);
        world.Step(default);
        Assert.DoesNotContain(world.Events, e => e is EnergyBoltFired or HealCompleted);
        var stopped = world.Player.CaptureState().Spells;
        Assert.False(stopped.IsCastingOffensive);
        Assert.False(stopped.IsHealing);
        Assert.Empty(stopped.EnergyBolts);
        Assert.Equal(90, stopped.Energy);
        Assert.Equal(world.Player.Health.Maximum - 3, world.Player.Health.Current);
    }

    [Fact]
    public void HealingCommitsOnPressAndDrawsFromTheSameEnergyAsEnergyBolt()
    {
        using var world = Arena(energy: 30);
        world.Player.Health.Damage(2);
        var start = world.Player.Position;
        world.Step(Spell3);
        for (var i = 1; i < CastTicks; i++) world.Step(new() { MoveX = 1, LeftWeaponHeld = true });
        Assert.Equal(start, world.Player.Position);
        Assert.False(world.Arsenal.IsMeleeAttackActive);
        var healed = Assert.Single(world.Events.OfType<HealCompleted>());
        Assert.Equal(SpellId.GreaterHeal, healed.Spell);
        Assert.Equal(1, healed.Amount);
        Assert.Equal(0, world.Player.CaptureState().Spells.Energy);
        world.Step(Spell1);
        Assert.False(world.Player.CaptureState().Spells.IsCastingOffensive);
        Assert.Empty(world.Player.CaptureState().Spells.EnergyBolts);
    }

    [Fact]
    public void HealIsFasterCheaperSmallerAndCannotBeHeld()
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        var world = new World(new(TestLevels.Body(), map, [new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28))])
        {
            PlayerMaximumHealth = 20,
            Spells = new() { StartingEnergy = 90, EnergyPerSecond = 0 }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Arsenal.EquipSpells(new(SpellId.Heal, SpellId.GreaterHeal, SpellId.None, SpellId.None));
        world.Player.Health.Damage(10);

        var healTicks = (int)MathF.Ceiling(world.Setup.Spells.HealSeconds / World.TickSeconds);
        // Holding the button must still complete immediately (self-cast cannot be held).
        var healEvents = new List<HealCompleted>();
        for (var i = 0; i < healTicks; i++)
        {
            world.Step(Spell1);
            healEvents.AddRange(world.Events.OfType<HealCompleted>());
        }
        var small = Assert.Single(healEvents);
        Assert.Equal(SpellId.Heal, small.Spell);
        Assert.Equal(2, small.Amount);
        Assert.Equal(90 - world.Setup.Spells.HealCost, world.Player.CaptureState().Spells.Energy);

        var greaterTicks = (int)MathF.Ceiling(world.Setup.Spells.GreaterHealSeconds / World.TickSeconds);
        Assert.True(greaterTicks > healTicks);
        var greaterEvents = new List<HealCompleted>();
        for (var i = 0; i < greaterTicks; i++)
        {
            world.Step(Spell2);
            greaterEvents.AddRange(world.Events.OfType<HealCompleted>());
        }
        var medium = Assert.Single(greaterEvents);
        Assert.Equal(SpellId.GreaterHeal, medium.Spell);
        Assert.Equal(4, medium.Amount);
        Assert.True(medium.Amount > small.Amount);
        Assert.Equal(90 - world.Setup.Spells.HealCost - world.Setup.Spells.GreaterHealCost, world.Player.CaptureState().Spells.Energy);
    }

    [Fact]
    public void FireballIsFasterThanEnergyBoltDealsLessDamageAndStopsOnTerrain()
    {
        using var world = Arena(enemySide: 1, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        world.Arsenal.EquipSpells(new(SpellId.Fireball, SpellId.None, SpellId.None, SpellId.None));
        Assert.True(world.Setup.Spells.FireballSeconds < world.Setup.Spells.EnergyBoltSeconds);
        Assert.True(world.Setup.Spells.FireballDamage < world.Setup.Spells.EnergyBoltDamage);

        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.FireballSeconds / World.TickSeconds);
        // Hold past cast duration to confirm Fireball is holdable.
        for (var i = 0; i < castTicks + 5; i++)
        {
            world.Step(Spell1);
            Assert.DoesNotContain(world.Events, e => e is FireballFired);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);

        // Release to fire.
        world.Step(default);
        Assert.Single(world.Events.OfType<FireballFired>());
        Assert.Equal(90 - world.Setup.Spells.FireballCost, world.Player.CaptureState().Spells.Energy);

        var impacts = 0;
        for (var i = 0; i < 65; i++)
        {
            world.Step(default);
            impacts += world.Events.OfType<FireballImpact>().Count();
        }
        Assert.Equal(1, impacts);
        Assert.Equal(enemy.Health.Maximum - world.Setup.Spells.FireballDamage, enemy.Health.Current);

        using var walled = Arena(enemySide: 1, wall: true, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        walled.Arsenal.EquipSpells(new(SpellId.Fireball, SpellId.None, SpellId.None, SpellId.None));
        var wallEnemy = Assert.Single(walled.Level.Enemies.All);
        var wallImpacts = 0;
        for (var i = 0; i < 80; i++)
        {
            walled.Step(i == 0 ? Spell1 : default);
            wallImpacts += walled.Events.OfType<FireballImpact>().Count();
        }
        Assert.Equal(1, wallImpacts);
        Assert.Equal(wallEnemy.Health.Maximum, wallEnemy.Health.Current);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void LightningHitsInstantlyRespectsFacingAndIsHoldable(int side)
    {
        using var world = Arena(enemySide: side, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        var enemy = Assert.Single(world.Level.Enemies.All);
        world.Player.Face(side);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.LightningSeconds / World.TickSeconds);

        for (var i = 0; i < castTicks + 4; i++)
        {
            world.Step(Spell4);
            Assert.DoesNotContain(world.Events, e => e is LightningStruck);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);

        // Release triggers instant hit on the very same tick.
        world.Step(default);
        var strike = Assert.Single(world.Events.OfType<LightningStruck>());
        Assert.Equal(enemy.Id, strike.TargetId);
        Assert.Equal(enemy.Health.Maximum - world.Setup.Spells.LightningDamage, enemy.Health.Current);
        Assert.Equal(90 - world.Setup.Spells.LightningCost, world.Player.CaptureState().Spells.Energy);
    }

    [Fact]
    public void LightningIsBlockedByTerrainWall()
    {
        using var world = Arena(enemySide: 1, wall: true, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.LightningSeconds / World.TickSeconds);
        LightningStruck? strike = null;
        for (var i = 0; i < castTicks + 2; i++)
        {
            world.Step(i == 0 ? Spell4 : default);
            strike ??= world.Events.OfType<LightningStruck>().SingleOrDefault();
        }
        Assert.NotNull(strike);
        Assert.False(strike.TargetId.IsValid);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);
    }

    [Fact]
    public void FlamestrikeIsSlowestHitsInstantlyReportsGroundAndBlocksOnWall()
    {
        using var world = Arena(enemySide: 1, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        var tuning = world.Setup.Spells;
        Assert.True(tuning.FlamestrikeSeconds > tuning.EnergyBoltSeconds);
        Assert.True(tuning.FlamestrikeDamage > tuning.LightningDamage);
        world.Arsenal.EquipSpells(new(SpellId.Flamestrike, SpellId.None, SpellId.None, SpellId.None));

        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(tuning.FlamestrikeSeconds / World.TickSeconds);
        for (var i = 0; i < castTicks + 4; i++)
        {
            world.Step(Spell1);
            Assert.DoesNotContain(world.Events, e => e is FlamestrikeHit);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);

        // Release hits instantly and reports ground below the target.
        world.Step(default);
        var hit = Assert.Single(world.Events.OfType<FlamestrikeHit>());
        Assert.Equal(enemy.Id, hit.TargetId);
        Assert.True(hit.GroundPosition.Y <= enemy.Position.Y);
        Assert.Equal(Math.Max(0, enemy.Health.Maximum - tuning.FlamestrikeDamage), enemy.Health.Current);
        Assert.Equal(90 - tuning.FlamestrikeCost, world.Player.CaptureState().Spells.Energy);

        using var walled = Arena(enemySide: 1, wall: true, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        walled.Arsenal.EquipSpells(new(SpellId.Flamestrike, SpellId.None, SpellId.None, SpellId.None));
        var wallEnemy = Assert.Single(walled.Level.Enemies.All);
        FlamestrikeHit? blocked = null;
        for (var i = 0; i < castTicks + 2; i++)
        {
            walled.Step(i == 0 ? Spell1 : default);
            blocked ??= walled.Events.OfType<FlamestrikeHit>().SingleOrDefault();
        }
        Assert.NotNull(blocked);
        Assert.False(blocked.TargetId.IsValid);
        Assert.Equal(wallEnemy.Health.Maximum, wallEnemy.Health.Current);
    }

    [Fact]
    public void EquipSpellsChangesActiveSlotsAndEmptySlotCastsNothing()
    {
        using var world = Arena(enemySide: 1, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        world.Arsenal.EquipSpells(new(SpellId.None, SpellId.Lightning, SpellId.None, SpellId.None));

        // Slot 1 is empty -> does nothing.
        for (var i = 0; i < 45; i++) world.Step(i == 0 ? Spell1 : default);
        Assert.Equal(90, world.Player.CaptureState().Spells.Energy);
        Assert.Empty(world.Events);

        // Slot 2 now casts Lightning.
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.LightningSeconds / World.TickSeconds);
        LightningStruck? strike = null;
        for (var i = 0; i < castTicks + 2; i++)
        {
            world.Step(i == 0 ? Spell2 : default);
            strike ??= world.Events.OfType<LightningStruck>().SingleOrDefault();
        }
        Assert.NotNull(strike);
        Assert.True(strike.TargetId.IsValid);
    }

    [Theory]
    [InlineData(64f, true)]
    [InlineData(180f, false)]
    public void LightningSlabcastHitsWithinVerticalRangeAndMissesOutside(float offsetY, bool expectHit)
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things =
        [
            new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Flyer", true, new(200, 28 + offsetY)) { Enemy = Roster.Hawk }
        ];
        using var world = new World(new(TestLevels.Body(), map, things)
        {
            Spells = new() { StartingEnergy = 90, EnergyPerSecond = 0 }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.LightningSeconds / World.TickSeconds);

        for (var i = 0; i < castTicks + 2; i++)
        {
            world.Step(Spell4);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);
        enemy.Body.Position = new(200, world.Player.Position.Y + offsetY);

        world.Step(default);
        var strike = Assert.Single(world.Events.OfType<LightningStruck>());
        Assert.Equal(expectHit, strike.TargetId.IsValid);
        if (expectHit)
        {
            Assert.Equal(enemy.Id, strike.TargetId);
            Assert.Equal(enemy.Health.Maximum - world.Setup.Spells.LightningDamage, enemy.Health.Current);
        }
        else
        {
            Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);
        }
    }

    [Fact]
    public void PoisonIsFastTierHoldableBlockedByWallAndAppliesAfterFullIntervalForAllTicks()
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things =
        [
            new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Tank", true, new(500, 36)) { Enemy = Roster.Centaur }
        ];
        using var world = new World(new(TestLevels.Body(), map, things)
        {
            PlayerMaximumHealth = 100,
            Spells = new()
            {
                StartingEnergy = 90,
                EnergyPerSecond = 0,
                PoisonTickDamage = 1,
                PoisonTickIntervalSeconds = 0.5f,
                PoisonTickCount = 8
            }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Arsenal.EquipSpells(new(SpellId.Poison, SpellId.None, SpellId.None, SpellId.None));
        var tuning = world.Setup.Spells;
        Assert.Equal(tuning.FireballSeconds, tuning.PoisonSeconds);
        Assert.Equal(tuning.FireballCost, tuning.PoisonCost);

        var enemy = Assert.Single(world.Level.Enemies.All);
        var startHp = enemy.Health.Current;
        var castTicks = (int)MathF.Ceiling(tuning.PoisonSeconds / World.TickSeconds);
        for (var i = 0; i < castTicks + 4; i++)
        {
            world.Step(Spell1);
            Assert.DoesNotContain(world.Events, e => e is PoisonCast);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);

        // Release attaches poison immediately with zero direct damage.
        world.Step(default);
        var cast = Assert.Single(world.Events.OfType<PoisonCast>());
        Assert.Equal(enemy.Id, cast.TargetId);
        Assert.Equal(startHp, enemy.Health.Current);
        Assert.Equal(90 - tuning.PoisonCost, world.Player.CaptureState().Spells.Energy);
        Assert.True(world.Combat.Statuses.Has(enemy.Id, StatusEffectKind.Poison));

        var intervalTicks = (int)MathF.Round(tuning.PoisonTickIntervalSeconds / World.TickSeconds);
        var tickedCount = 0;
        var expiredCount = 0;
        for (var t = 1; t < intervalTicks; t++)
        {
            world.Step(default);
            Assert.Equal(startHp, enemy.Health.Current);
            Assert.DoesNotContain(world.Events, e => e is StatusEffectTicked);
        }

        // Remaining ticks through 8 full intervals plus extra ticks to confirm no 9th tick.
        for (var t = intervalTicks; t <= intervalTicks * (tuning.PoisonTickCount + 2); t++)
        {
            world.Step(default);
            tickedCount += world.Events.OfType<StatusEffectTicked>().Count();
            expiredCount += world.Events.OfType<StatusEffectExpired>().Count();
        }

        Assert.Equal(tuning.PoisonTickCount, tickedCount);
        Assert.Equal(1, expiredCount);
        Assert.False(world.Combat.Statuses.Has(enemy.Id, StatusEffectKind.Poison));
        Assert.Equal(startHp - tuning.PoisonTickCount * tuning.PoisonTickDamage, enemy.Health.Current);

        using var walled = Arena(enemySide: 1, wall: true, tuning: new() { StartingEnergy = 90, EnergyPerSecond = 0 });
        walled.Arsenal.EquipSpells(new(SpellId.Poison, SpellId.None, SpellId.None, SpellId.None));
        var wallEnemy = Assert.Single(walled.Level.Enemies.All);
        PoisonCast? blocked = null;
        for (var i = 0; i < castTicks + 2; i++)
        {
            walled.Step(i == 0 ? Spell1 : default);
            blocked ??= walled.Events.OfType<PoisonCast>().SingleOrDefault();
        }
        Assert.NotNull(blocked);
        Assert.False(blocked.TargetId.IsValid);
        Assert.False(walled.Combat.Statuses.Has(wallEnemy.Id, StatusEffectKind.Poison));
    }

    [Fact]
    public void PoisonCanKillEnemyAndRefreshesInsteadOfStacking()
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things =
        [
            new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Target", true, new(200, 36)) { Enemy = Roster.SpearGuard with { Health = 2 } }
        ];
        using var world = new World(new(TestLevels.Body(), map, things)
        {
            Spells = new()
            {
                StartingEnergy = 90,
                EnergyPerSecond = 0,
                PoisonTickDamage = 1,
                PoisonTickIntervalSeconds = 0.25f,
                PoisonTickCount = 8
            }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Arsenal.EquipSpells(new(SpellId.Poison, SpellId.None, SpellId.None, SpellId.None));
        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.PoisonSeconds / World.TickSeconds);

        // First cast applies poison.
        for (var i = 0; i < castTicks + 1; i++) world.Step(i == 0 ? Spell1 : default);
        Assert.Single(world.Combat.Statuses.Active);

        // Wait a few ticks (< interval), then re-cast Poison -> still a single refreshed effect.
        for (var i = 0; i < 5; i++) world.Step(default);
        for (var i = 0; i < castTicks + 1; i++) world.Step(i == 0 ? Spell1 : default);
        var status = Assert.IsType<PoisonStatusEffect>(Assert.Single(world.Combat.Statuses.Active));
        Assert.Equal(8, status.RemainingTicks);

        // Advance until the target dies from poison ticks.
        var expired = 0;
        for (var i = 0; i < 60; i++)
        {
            world.Step(default);
            expired += world.Events.OfType<StatusEffectExpired>().Count();
        }
        Assert.False(enemy.IsAlive);
        Assert.Equal(1, world.Combat.DefeatedEnemies);
        Assert.Empty(world.Combat.Statuses.Active);
        Assert.Equal(1, expired);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void MeteorSwarmIsHoldableLaunchesFiveMeteorsAndHitsSpreadArea(int side)
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things =
        [
            new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Near", true, new(side * 260, 36)) { Enemy = Roster.SpearGuard },
            new(3, ThingKind.Enemy, "Center", true, new(side * 340, 36)) { Enemy = Roster.SpearGuard },
            new(4, ThingKind.Enemy, "Far", true, new(side * 420, 36)) { Enemy = Roster.SpearGuard },
        ];
        using var world = new World(new(TestLevels.Body(), map, things)
        {
            PlayerMaximumHealth = 100,
            Spells = new() { StartingEnergy = 90, EnergyPerSecond = 0 }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Arsenal.EquipSpells(new(SpellId.MeteorSwarm, SpellId.None, SpellId.None, SpellId.None));
        world.Player.Face(side);

        var tuning = world.Setup.Spells;
        var castTicks = (int)MathF.Ceiling(tuning.MeteorSwarmSeconds / World.TickSeconds);
        for (var i = 0; i < castTicks + 4; i++)
        {
            world.Step(Spell1);
            Assert.DoesNotContain(world.Events, e => e is MeteorSwarmCast);
        }
        Assert.True(world.Player.CaptureState().Spells.IsSpellReady);

        // Place targets across the landing fan right before releasing so the test checks AoE spread, not walk AI during the hold.
        var enemies = world.Level.Enemies.All;
        enemies[0].Body.Position = new(world.Player.Position.X + side * (tuning.MeteorSwarmRange - tuning.MeteorSwarmSpread + 20f), enemies[0].Position.Y);
        enemies[1].Body.Position = new(world.Player.Position.X + side * tuning.MeteorSwarmRange, enemies[1].Position.Y);
        enemies[2].Body.Position = new(world.Player.Position.X + side * (tuning.MeteorSwarmRange + tuning.MeteorSwarmSpread - 20f), enemies[2].Position.Y);

        // Release triggers MeteorSwarmCast and deducts energy.
        world.Step(default);
        Assert.Single(world.Events.OfType<MeteorSwarmCast>());
        Assert.Equal(90 - tuning.MeteorSwarmCost, world.Player.CaptureState().Spells.Energy);

        var impacts = new List<MeteorImpact>();
        for (var i = 0; i < 120; i++)
        {
            world.Step(default);
            impacts.AddRange(world.Events.OfType<MeteorImpact>());
        }

        Assert.Equal(tuning.MeteorSwarmCount, impacts.Count);
        Assert.Empty(world.Player.CaptureState().Spells.Meteors);
        var minX = impacts.Min(i => i.Position.X);
        var maxX = impacts.Max(i => i.Position.X);
        Assert.True(maxX - minX >= tuning.MeteorSwarmSpread);
        foreach (var impact in impacts)
        {
            Assert.Equal(side, MathF.Sign(impact.Position.X - world.Player.Position.X));
        }

        foreach (var enemy in world.Level.Enemies.All)
        {
            Assert.True(enemy.Health.Current < enemy.Health.Maximum, $"Expected enemy {enemy.Id} to take meteor damage.");
        }
    }

    [Fact]
    public void MeteorSwarmPassesThroughCeilingAboveSpawnToHitFloorEnemies()
    {
        var map = TestLevels.Map();
        // Floor at y=19, solid ceiling spanning y=30..38 (covering sky spawn height above player).
        map.Fill((x, y) => y == 19 || y is >= 30 and <= 38 ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things =
        [
            new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Target", true, new(340, 36)) { Enemy = Roster.Centaur }
        ];
        using var world = new World(new(TestLevels.Body(), map, things)
        {
            PlayerMaximumHealth = 100,
            Spells = new() { StartingEnergy = 90, EnergyPerSecond = 0 }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Arsenal.EquipSpells(new(SpellId.MeteorSwarm, SpellId.None, SpellId.None, SpellId.None));

        var enemy = Assert.Single(world.Level.Enemies.All);
        var castTicks = (int)MathF.Ceiling(world.Setup.Spells.MeteorSwarmSeconds / World.TickSeconds);
        var impacts = new List<MeteorImpact>();
        for (var i = 0; i < castTicks + 120; i++)
        {
            world.Step(i == 0 ? Spell1 : default);
            impacts.AddRange(world.Events.OfType<MeteorImpact>());
        }

        Assert.Equal(world.Setup.Spells.MeteorSwarmCount, impacts.Count);
        Assert.All(impacts, impact => Assert.True(impact.Position.Y < 160f));
        Assert.True(enemy.Health.Current < enemy.Health.Maximum);
    }

    [Fact]
    public void CastingWhileRunningStopsInPlaceUntilCastCompletesThenResumes()
    {
        using var world = Arena();
        var run = new PlayerCommand { MoveX = 1 };
        for (var i = 0; i < 15; i++) world.Step(run);
        Assert.True(world.Player.Body.LinearVelocity.X > 100f);

        var castPos = world.Player.Position;
        var runWithTilt = new PlayerCommand { MoveX = 1, ClimbY = 0.25f };
        for (var tick = 0; tick < CastTicks; tick++)
        {
            world.Step(tick == 0 ? Spell1 with { MoveX = 1, ClimbY = 0.25f } : runWithTilt);
            var player = world.Player.CaptureState();
            Assert.Equal(castPos, player.Position);
            Assert.Equal(0f, player.LinearVelocity.X);
            if (tick < CastTicks - 1)
            {
                Assert.True(player.Spells.IsCastingOffensive);
            }
            else
            {
                Assert.False(player.Spells.IsCastingOffensive);
            }
        }

        Assert.Single(world.Events.OfType<EnergyBoltFired>());
        Assert.True(Assert.Single(world.Player.CaptureState().Spells.EnergyBolts).Velocity.X > 0f);

        world.Step(run);
        Assert.True(world.Player.Position.X > castPos.X);
    }

    [Fact]
    public void HealingWhileRunningStopsInPlaceAndCompletes()
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var run = new PlayerCommand { MoveX = 1 };
        for (var i = 0; i < 15; i++) world.Step(run);
        Assert.True(world.Player.Body.LinearVelocity.X > 100f);

        var castPos = world.Player.Position;
        var healWhileRunning = Spell3 with { MoveX = 1 };
        for (var tick = 0; tick < CastTicks; tick++)
        {
            world.Step(healWhileRunning);
            var player = world.Player.CaptureState();
            Assert.Equal(castPos, player.Position);
            Assert.Equal(0f, player.LinearVelocity.X);
            if (tick < CastTicks - 1)
            {
                Assert.True(player.Spells.IsHealing);
            }
        }

        Assert.Single(world.Events.OfType<HealCompleted>());
    }

    [Fact]
    public void FailedCastWhileRunningDoesNotInterruptMovement()
    {
        using var world = Arena(energy: 0);
        var run = new PlayerCommand { MoveX = 1 };
        for (var i = 0; i < 15; i++) world.Step(run);
        Assert.True(world.Player.Body.LinearVelocity.X > 100f);

        var before = world.Player.Position;
        world.Step(Spell1 with { MoveX = 1 });
        var player = world.Player.CaptureState();
        Assert.False(player.Spells.IsCastingOffensive);
        Assert.True(player.Position.X > before.X);
        Assert.True(player.LinearVelocity.X > 0f);
    }

    [Fact]
    public void RunningAndPressingOppositeDirectionWithCastTurnsAndStopsInPlace()
    {
        using var world = Arena();
        var run = new PlayerCommand { MoveX = 1 };
        for (var i = 0; i < 15; i++) world.Step(run);
        Assert.True(world.Player.Body.LinearVelocity.X > 100f);

        var castPos = world.Player.Position;
        world.Step(Spell1 with { MoveX = -1 });
        var player = world.Player.CaptureState();
        Assert.Equal(-1f, player.Facing);
        Assert.True(player.Spells.IsCastingOffensive);
        Assert.Equal(castPos, player.Position);
        Assert.Equal(0f, player.LinearVelocity.X);
    }
}
