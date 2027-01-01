using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class DefensiveAnimalTests
{
    private static World Arena(EnemyType type, int distance)
    {
        var map = TestLevels.Map();
        var height = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(type.Character.Movement).Size.Y);
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(35, ThingKind.Enemy, null, true, new(distance, height / 2)) { Enemy = type },
        ]) { PlayerMaximumHealth = Roster.HeroHealth });
    }

    [Theory]
    [InlineData("bird")]
    [InlineData("rabbit")]
    [InlineData("cat")]
    [InlineData("dog")]
    [InlineData("sheep")]
    [InlineData("goat")]
    [InlineData("mountain-goat")]
    [InlineData("cow")]
    [InlineData("llama")]
    [InlineData("pig")]
    [InlineData("chicken")]
    [InlineData("boar")]
    [InlineData("walrus")]
    [InlineData("deer")]
    [InlineData("stag")]
    public void AnimalsStayPeacefulUntilDamaged(string key)
    {
        var type = ThingTypes.Require(key).Enemy!;
        Assert.Equal(Disposition.Defensive, type.Control.Disposition);
        Assert.InRange(type.Health, 1, 4);
        using var world = Arena(type, 25);
        var animal = Assert.Single(world.Level.Enemies.All);
        var moved = false;
        for (int i = 0; i < 320; i++)
        {
            world.Step(default);
            Assert.False(animal.IsAttacking);
            moved |= MathF.Abs(animal.Position.X - 25) > 8;
        }
        Assert.True(moved);
        Assert.Equal(Roster.HeroHealth, world.Player.Health.Current);
        Assert.True(animal.TakeDamage(1, default));
        if (type.Health == 1)
        {
            Assert.False(animal.IsAlive);
            return;
        }
        for (int i = 0; i < 320 && world.Player.Health.Current == Roster.HeroHealth; i++) world.Step(default);
        var damage = Roster.HeroHealth - world.Player.Health.Current;
        Assert.InRange(damage, 1, 2);
        if (key == "pig") Assert.Equal(1, damage);
        if (key == "boar") Assert.Equal(2, damage);
        if (key == "cow")
        {
            Assert.Equal(2, damage);
            Assert.Equal(0f, type.Control.ChargeSpeed);
            Assert.Same(Roster.Bull.Character.Skeleton, type.Character.Skeleton);
            Assert.Equal(Roster.Bull.Character.Body.Select(p => p.Name).Where(n => !n.Contains("horn", StringComparison.Ordinal)),
                type.Character.Body.Select(p => p.Name));
            Assert.DoesNotContain(type.Character.Body, part => part.Name.Contains("horn", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("bird")]
    [InlineData("rabbit")]
    public void SmallAnimalsRestRiseAndLandAgain(string key)
    {
        using var world = Arena(ThingTypes.Require(key).Enemy!, 30);
        var animal = Assert.Single(world.Level.Enemies.All);
        var floor = animal.Position.Y;
        var flights = 0;
        var up = false;
        for (int tick = 0; tick < 400; tick++)
        {
            world.Step(default);
            var rise = animal.Position.Y - floor;
            if (tick < 40) Assert.InRange(rise, -1, 1);
            if (rise > 28) up = true;
            if (up && rise < 1)
            {
                flights++;
                up = false;
            }
        }
        Assert.True(flights >= 2);
    }

    [Theory]
    [InlineData("bird", 20)]
    [InlineData("rabbit", 35)]
    public void TimedSwordSwingHitsWhileAirborne(string key, int distance)
    {
        using var world = Arena(ThingTypes.Require(key).Enemy!, distance);
        var animal = Assert.Single(world.Level.Enemies.All);
        var floor = animal.Position.Y;
        for (int tick = 0; tick < 150 && animal.Position.Y < floor + 2; tick++) world.Step(default);
        world.Step(new() { LeftWeaponHeld = true });
        for (int tick = 0; tick < 30 && animal.IsAlive; tick++) world.Step(default);
        Assert.False(animal.IsAlive);
        Assert.True(animal.Position.Y > floor + 5);
    }

    [Theory]
    [InlineData("snow-panther", 42)]
    [InlineData("snow-panther", -160)]
    [InlineData("cougar", 42)]
    [InlineData("panther", -42)]
    [InlineData("cougar", -160)]
    [InlineData("panther", 160)]
    public void BigCatsHuntOnSight(string key, int distance)
    {
        var type = ThingTypes.Require(key).Enemy!;
        Assert.Equal(Disposition.Offensive, type.Control.Disposition);
        using var world = Arena(type, distance);
        for (int i = 0; i < 240 && world.Player.Health.Current == Roster.HeroHealth; i++) world.Step(default);
        Assert.True(world.Player.Health.Current < Roster.HeroHealth);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(45)]
    [InlineData(-120)]
    public void GorillaOnlyRearsAndSlamsAfterBeingHurt(int distance)
    {
        var type = ThingTypes.Require("gorilla").Enemy!;
        Assert.Equal(Disposition.Defensive, type.Control.Disposition);
        using var world = Arena(type, distance);
        var ape = Assert.Single(world.Level.Enemies.All);
        for (int i = 0; i < 300; i++)
        {
            world.Step(default);
            Assert.False(ape.IsAttacking);
        }
        Assert.Equal(Roster.HeroHealth, world.Player.Health.Current);
        Assert.True(ape.TakeDamage(2, default));
        Assert.True(ape.Health.Current >= 10);
        var head = (int)type.Character.Skeleton.IndexOf("head");
        var stood = false;
        for (int i = 0; i < 420 && world.Player.Health.Current == Roster.HeroHealth; i++)
        {
            world.Step(default);
            stood |= ape.IsAttacking && ape.Pose.World[head].Translation.Y > 2;
        }
        Assert.True(stood);
        Assert.Equal(Roster.HeroHealth - 6, world.Player.Health.Current);
    }

    [Fact]
    public void ChickenWalksMoreThanItHops()
    {
        using var world = Arena(ThingTypes.Require("chicken").Enemy!, 90);
        var hen = Assert.Single(world.Level.Enemies.All);
        var floor = hen.Position.Y;
        int walking = 0, hopping = 0;
        for (int i = 0; i < 620; i++)
        {
            world.Step(default);
            if (hen.Position.Y > floor + 5) hopping++;
            else if (MathF.Abs(hen.Body.LinearVelocity.X) > 1) walking++;
        }
        Assert.True(hopping > 0 && walking > hopping * 3);
    }

    [Fact]
    public void BullStillAttacksOnSight()
    {
        Assert.Equal(Disposition.Offensive, Roster.Bull.Control.Disposition);
        using var world = Arena(Roster.Bull, 130);
        var bull = Assert.Single(world.Level.Enemies.All);
        for (int tick = 0; tick < 120 && !bull.IsAttacking; tick++) world.Step(default);
        Assert.True(bull.IsAttacking);
    }
}
