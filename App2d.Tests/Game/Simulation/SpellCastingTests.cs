using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class SpellCastingTests
{
    private static readonly PlayerCommand Blast = new() { BlastHeld = true };
    private static readonly PlayerCommand StickyBlast = new() { StickyBlastHeld = true };
    private static readonly PlayerCommand Heal = new() { HealHeld = true };
    private const int CastTicks = 8;

    private static World Arena(int energy = 90, int enemySide = 0, bool wall = false, bool horse = false)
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
            Spells = new() { StartingEnergy = energy, EnergyPerSecond = 0, BlastSeconds = CastTicks * World.TickSeconds, HealSeconds = CastTicks * World.TickSeconds }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        world.Arsenal.EquipWeapons(default);
        return world;
    }

    [Fact]
    public void TappedBlastLocksMovementAndAttacksUntilItFires()
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(new(WeaponId.Sword, WeaponId.Bow));
        var start = world.Player.Position;
        world.Step(Blast);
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
        Assert.Single(world.Events.OfType<EnergyBlastFired>());
        Assert.True(Assert.Single(world.Player.CaptureState().Spells.Blasts).Velocity.X > 0);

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
        world.Step(Blast);
        world.InterruptPlayer();
        world.Step(mount);
        Assert.Null(world.Player.Mount);
        Assert.True(world.Player.CaptureState().Spells.IsCastingBlast);
        for (var tick = 2; tick < CastTicks; tick++) world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBlastFired>());
        world.Step(mount);
        Assert.NotNull(world.Player.Mount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void TappingBlastWithoutAWeaponCastsThenHitsOneEnemy(int side)
    {
        using var world = Arena(enemySide: side);
        var enemy = Assert.Single(world.Level.Enemies.All);
        world.Player.Face(side);
        world.Step(Blast);
        for (var tick = 1; tick < CastTicks; tick++)
        {
            var casting = world.Player.CaptureState().Spells;
            Assert.True(casting.IsCastingBlast);
            Assert.Equal(90, casting.Energy);
            Assert.Empty(casting.Blasts);
            world.Step(default);
        }
        var fired = Assert.Single(world.Events.OfType<EnergyBlastFired>());
        var released = world.Player.CaptureState().Spells;
        var orb = Assert.Single(released.Blasts);
        Assert.Equal(fired.Position, orb.Origin);
        Assert.Equal(side, MathF.Sign(orb.Velocity.X));
        Assert.False(released.IsCastingBlast);
        Assert.Equal(90 - released.BlastCost, released.Energy);
        Assert.Empty(world.Arsenal.Shots);

        var impacts = 0;
        for (var i = 0; i < 65; i++)
        {
            world.Step(default);
            impacts += world.Events.OfType<EnergyBlastImpact>().Count();
        }
        Assert.Equal(1, impacts);
        Assert.Equal(enemy.Health.Maximum - 3, enemy.Health.Current);
        Assert.Empty(world.Player.CaptureState().Spells.Blasts);
    }

    [Fact]
    public void HeldBlastFiresOnceOnReleaseAndStopsAtTerrain()
    {
        using var world = Arena(wall: true);
        for (var i = 0; i < 60; i++)
        {
            world.Step(Blast);
            Assert.DoesNotContain(world.Events, e => e is EnergyBlastFired);
        }
        var held = world.Player.CaptureState().Spells;
        Assert.False(held.IsCastingBlast);
        Assert.Equal(1f, held.BlastProgress);
        Assert.Empty(held.Blasts);
        Assert.Equal(90, held.Energy);

        var shots = 0;
        var impacts = 0;
        for (var i = 0; i < 60; i++)
        {
            world.Step(default);
            shots += world.Events.OfType<EnergyBlastFired>().Count();
            impacts += world.Events.OfType<EnergyBlastImpact>().Count();
        }
        Assert.Equal(1, shots);
        Assert.Equal(1, impacts);
        Assert.Empty(world.Player.CaptureState().Spells.Blasts);
        Assert.Equal(60, world.Player.CaptureState().Spells.Energy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadyBlastCanBeReleasedWhileMovingAndAttacking(bool sticky)
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(WeaponLoadout.Starting);
        var button = sticky ? StickyBlast : Blast;
        var duration = sticky ? world.Setup.Spells.StickyBlastCastSeconds : world.Setup.Spells.BlastSeconds;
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
        Assert.False(moving.Spells.IsCastingBlast || moving.Spells.IsCastingStickyBlast);
        Assert.Equal(1f, sticky ? moving.Spells.StickyBlastProgress : moving.Spells.BlastProgress);
        Assert.Empty(moving.Spells.Blasts);
        Assert.Empty(moving.Spells.StickyBlasts);

        world.Step(new() { MoveX = -1, LeftWeaponHeld = true });
        var released = world.Player.CaptureState();
        Assert.True(released.Action.IsActive);
        var shot = Assert.Single(sticky ? released.Spells.StickyBlasts : released.Spells.Blasts);
        Assert.True(shot.Velocity.X < 0);
        Assert.True(shot.Origin.X < released.Position.X);
        Assert.Equal(60, released.Spells.Energy);
        Assert.Equal(0f, sticky ? released.Spells.StickyBlastProgress : released.Spells.BlastProgress);
    }

    [Fact]
    public void ReleasingAReadyBlastDoesNotCancelABowDraw()
    {
        using var world = Arena();
        world.Arsenal.EquipWeapons(new(WeaponId.Bow, WeaponId.Sword));
        for (var i = 0; i < CastTicks; i++) world.Step(Blast);
        world.Step(Blast with { LeftWeaponHeld = true });
        Assert.True(world.Arsenal.IsDrawingBow);
        world.Step(new() { LeftWeaponHeld = true });
        Assert.True(world.Arsenal.IsDrawingBow);
        Assert.Single(world.Events.OfType<EnergyBlastFired>());
    }

    [Fact]
    public void PausingDropsAReadyBlastWithoutFiringOnResume()
    {
        using var world = Arena();
        for (var i = 0; i < CastTicks; i++) world.Step(Blast);
        world.InterruptPlayer();
        world.Step(default);
        var spells = world.Player.CaptureState().Spells;
        Assert.Equal(0f, spells.BlastProgress);
        Assert.Empty(spells.Blasts);
        Assert.Equal(90, spells.Energy);
    }

    [Fact]
    public void OtherSpellsCannotStartDuringCastingOrWhileReady()
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var all = Blast with { StickyBlastHeld = true, HealHeld = true };
        world.Step(Blast);
        world.Step(all);
        Assert.True(world.Player.CaptureState().Spells.IsCastingBlast);
        Assert.DoesNotContain(world.Events, e => e is HealStarted);
        for (var i = 2; i < CastTicks; i++) world.Step(Blast);
        world.Step(all);
        var held = world.Player.CaptureState().Spells;
        Assert.Equal(1f, held.BlastProgress);
        Assert.False(held.IsCastingStickyBlast);
        Assert.False(held.IsHealing);
        world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBlastFired>());
        world.Step(StickyBlast);
        Assert.True(world.Player.CaptureState().Spells.IsCastingStickyBlast);
    }

    [Fact]
    public void DamageAfterCastingDoesNotLoseTheReadyBlast()
    {
        using var world = Arena();
        for (var i = 0; i < CastTicks; i++) world.Step(Blast);
        Assert.True(world.Player.TakeDamage(1, new(0, 300)));
        world.Step(Blast);
        Assert.False(world.Player.IsGrounded);
        Assert.Equal(1f, world.Player.CaptureState().Spells.BlastProgress);
        world.Step(default);
        Assert.Single(world.Events.OfType<EnergyBlastFired>());
    }

    [Fact]
    public void StickyBlastWaitsItsFullFuseAndDetonatesWhereTheTargetMoved()
    {
        using var world = Arena(enemySide: 1);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var startingHealth = enemy.Health.Current;
        var fired = 0;
        var spells = world.Player.CaptureState().Spells;
        for (var tick = 0; tick < 120 && spells.StickyCharges.IsEmpty; tick++)
        {
            world.Step(tick == 0 ? StickyBlast : default);
            fired += world.Events.OfType<StickyBlastFired>().Count();
            spells = world.Player.CaptureState().Spells;
        }

        Assert.Equal(1, fired);
        Assert.Equal(60, spells.Energy);
        Assert.Empty(spells.StickyBlasts);
        var charge = Assert.Single(spells.StickyCharges);
        Assert.Equal(enemy.Id, charge.TargetId);
        Assert.Equal(0f, charge.FuseProgress);
        Assert.Equal(startingHealth, enemy.Health.Current);

        var localPoint = enemy.Body.Pose.InverseTransformPoint(charge.Position);
        enemy.Body.Position += new Vector2f(300, 0);
        var fuseTicks = (int)MathF.Round(world.Setup.Spells.StickyBlastFuseSeconds / World.TickSeconds);
        for (var tick = 1; tick < fuseTicks; tick++)
        {
            world.Step(default);
            Assert.DoesNotContain(world.Events, e => e is StickyBlastDetonated);
            Assert.Equal(startingHealth, enemy.Health.Current);
        }

        var armed = Assert.Single(world.Player.CaptureState().Spells.StickyCharges);
        Assert.Equal(enemy.Body.Pose.TransformPoint(localPoint), armed.Position);
        Assert.NotEqual(charge.Position, armed.Position);

        world.Step(default);

        var burst = Assert.Single(world.Events.OfType<StickyBlastDetonated>());
        Assert.Equal(enemy.Id, burst.TargetId);
        Assert.Equal(enemy.Body.Pose.TransformPoint(localPoint), burst.Position);
        Assert.Equal(Math.Max(0, startingHealth - world.Setup.Spells.StickyBlastDamage), enemy.Health.Current);
        Assert.Equal(enemy.Id, Assert.Single(world.Events.OfType<DamageDealt>()).Damage.TargetId);
        Assert.Empty(world.Player.CaptureState().Spells.StickyCharges);

        world.Step(default);
        Assert.DoesNotContain(world.Events, e => e is StickyBlastDetonated or StickyBlastFired);
    }

    [Fact]
    public void StickyBlastFizzlesOnTerrainWithoutArming()
    {
        using var world = Arena(enemySide: 1, wall: true);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var fizzles = 0;
        const int ticks = 90;
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(tick == 0 ? StickyBlast : default);
            fizzles += world.Events.OfType<StickyBlastFizzled>().Count();
            Assert.Empty(world.Player.CaptureState().Spells.StickyCharges);
        }

        Assert.Equal(1, fizzles);
        Assert.Equal(enemy.Health.Maximum, enemy.Health.Current);
        Assert.Empty(world.Player.CaptureState().Spells.StickyBlasts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHitOnTheFinalCastingTickCancelsEitherCastWithoutSpendingEnergy(bool healing)
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var command = healing ? Heal : Blast;
        for (var i = 0; i < CastTicks - 1; i++) world.Step(command);
        var started = world.Player.CaptureState().Spells;
        Assert.True(healing ? started.IsHealing : started.IsCastingBlast);
        var map = Assert.IsType<EditableTileMap2D>(world.Setup.TileMap);
        map.SetTile(16, 20, new(TileKind2D.Spikes, 0));
        world.Step(command with { DashHeld = true });
        Assert.Contains(world.Events, e => e is PlayerDamaged);
        Assert.DoesNotContain(world.Events, e => e is EnergyBlastFired or HealCompleted);
        for (var i = 0; i < CastTicks * 2; i++) world.Step(command);
        world.Step(default);
        Assert.DoesNotContain(world.Events, e => e is EnergyBlastFired or HealCompleted);
        var stopped = world.Player.CaptureState().Spells;
        Assert.False(stopped.IsCastingBlast);
        Assert.False(stopped.IsHealing);
        Assert.Empty(stopped.Blasts);
        Assert.Equal(90, stopped.Energy);
        Assert.Equal(world.Player.Health.Maximum - 3, world.Player.Health.Current);
    }

    [Fact]
    public void HealingCommitsOnPressAndDrawsFromTheSameEnergyAsBlast()
    {
        using var world = Arena(energy: 30);
        world.Player.Health.Damage(2);
        var start = world.Player.Position;
        world.Step(Heal);
        for (var i = 1; i < CastTicks; i++) world.Step(new() { MoveX = 1, LeftWeaponHeld = true });
        Assert.Equal(start, world.Player.Position);
        Assert.False(world.Arsenal.IsMeleeAttackActive);
        Assert.Equal(1, Assert.Single(world.Events.OfType<HealCompleted>()).Amount);
        Assert.Equal(0, world.Player.CaptureState().Spells.Energy);
        world.Step(Blast);
        Assert.False(world.Player.CaptureState().Spells.IsCastingBlast);
        Assert.Empty(world.Player.CaptureState().Spells.Blasts);
    }
}
