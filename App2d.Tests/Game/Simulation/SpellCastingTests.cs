using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class SpellCastingTests
{
    private static readonly PlayerCommand Blast = new() { BlastHeld = true };
    private static readonly PlayerCommand Heal = new() { HealHeld = true };
    private const int CastTicks = 8;

    private static World Arena(int energy = 90, int enemySide = 0, bool wall = false)
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 || (wall && x == 18 && y is 20 or 21) ? TileKind2D.Solid : TileKind2D.Empty);
        List<LevelThing> things = [new(1, ThingKind.PlayerSpawn, "Caster", true, new(0, 28))];
        if (enemySide != 0)
            things.Add(new(2, ThingKind.Enemy, "Target", true, new(enemySide * 200, 36)) { Enemy = Roster.ClubCaveman });
        var world = new World(new(TestLevels.Body(), map, things)
        {
            Spells = new() { StartingEnergy = energy, EnergyPerSecond = 0, BlastSeconds = CastTicks * World.TickSeconds, HealSeconds = CastTicks * World.TickSeconds }
        });
        for (var i = 0; i < 8; i++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        world.Arsenal.EquipWeapons(default);
        return world;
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
        Assert.Empty(world.Arsenal.CaptureWeaponState().Projectiles);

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
    public void HeldBlastFiresOnceAndStopsAtTerrain()
    {
        using var world = Arena(wall: true);
        var shots = 0;
        var impacts = 0;
        for (var i = 0; i < 60; i++)
        {
            world.Step(Blast);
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
    public void AHitOnTheReleaseTickCancelsEitherCastWithoutSpendingEnergy(bool healing)
    {
        using var world = Arena();
        world.Player.Health.Damage(2);
        var command = healing ? Heal : Blast;
        for (var i = 0; i < CastTicks - 1; i++) world.Step(command);
        var started = world.Player.CaptureState().Spells;
        Assert.True(healing ? started.IsHealing : started.IsCastingBlast);
        var map = Assert.IsType<EditableTileMap2D>(world.Setup.TileMap);
        map.SetTile(16, 20, new(TileKind2D.Spikes, 0));
        world.Step(command);
        Assert.Contains(world.Events, e => e is PlayerDamaged);
        Assert.DoesNotContain(world.Events, e => e is EnergyBlastFired or HealCompleted);
        for (var i = 0; i < CastTicks * 2; i++) world.Step(command);
        var stopped = world.Player.CaptureState().Spells;
        Assert.False(stopped.IsCastingBlast);
        Assert.False(stopped.IsHealing);
        Assert.Empty(stopped.Blasts);
        Assert.Equal(90, stopped.Energy);
        Assert.Equal(world.Player.Health.Maximum - 3, world.Player.Health.Current);
    }

    [Fact]
    public void HealingAndBlastDrawFromTheSameEnergyAndMovementInterrupts()
    {
        using var world = Arena(energy: 30);
        world.Step(Blast);
        world.Step(new() { MoveX = 1 });
        Assert.False(world.Player.CaptureState().Spells.IsCastingBlast);
        for (var i = 0; i < 60; i++) world.Step(default);
        world.Player.Health.Damage(2);
        for (var i = 0; i < CastTicks; i++) world.Step(Heal);
        Assert.Equal(1, Assert.Single(world.Events.OfType<HealCompleted>()).Amount);
        Assert.Equal(0, world.Player.CaptureState().Spells.Energy);
        world.Step(Blast);
        Assert.False(world.Player.CaptureState().Spells.IsCastingBlast);
        Assert.Empty(world.Player.CaptureState().Spells.Blasts);
    }
}
