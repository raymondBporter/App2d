using App2d.Animation;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class DemonTests
{
    private static float StandingHeight => WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.Demon.Character.Movement).Size.Y) / 2;

    private static World Arena(float distance, bool lowCeiling = false)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 || lowCeiling && y == 24 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(1, ThingKind.Enemy, null, true, new(distance, StandingHeight)) { Enemy = Roster.Demon },
        ]) { PlayerMaximumHealth = 100 });
    }

    [Theory]
    [InlineData(256)]
    [InlineData(-256)]
    public void CastsFireballWalksDivesThenLandsAStandingSlash(float distance)
    {
        using var world = Arena(distance);
        var demon = Assert.Single(world.Level.Enemies.All);
        var cast = false;
        var walked = false;
        var dove = false;
        var landed = false;
        var struck = false;
        var slashed = false;
        for (var i = 0; i < 480; i++)
        {
            var health = world.Player.Health.Current;
            world.Step(default);
            cast |= demon.Spells.Fireballs.Length > 0;
            walked |= cast && demon.ActionName == CharacterAnimator.Walk;
            dove |= walked && demon.ActionName == CharacterAnimator.Pounce && demon.Position.Y > StandingHeight + 80;
            struck |= dove && demon.ActionName == CharacterAnimator.Pounce && world.Player.Health.Current < health;
            landed |= dove && MathF.Abs(demon.Position.Y - StandingHeight) < 1;
            if (landed && demon.ActionName == CharacterAnimator.CloseAttack)
            {
                Assert.InRange(MathF.Abs(demon.Position.Y - StandingHeight), 0, 1);
                slashed |= world.Player.Health.Current < health;
            }
        }
        Assert.True(cast);
        Assert.True(walked);
        Assert.True(dove);
        Assert.True(landed);
        Assert.True(struck);
        Assert.True(slashed);
    }

    [Theory]
    [InlineData(34)]
    [InlineData(-34)]
    [InlineData(68)]
    [InlineData(-68)]
    public void StaysGroundedAndSwingsWhenAlreadyInSwordRange(float distance)
    {
        using var world = Arena(distance);
        var demon = Assert.Single(world.Level.Enemies.All);
        var hits = 0;
        for (var i = 0; i < 240; i++)
        {
            var health = world.Player.Health.Current;
            world.Step(default);
            Assert.NotEqual(CharacterAnimator.Pounce, demon.ActionName);
            Assert.False(demon.Spells.IsCasting);
            if (world.Player.Health.Current < health)
            {
                Assert.Equal(CharacterAnimator.CloseAttack, demon.ActionName);
                hits++;
            }
        }
        Assert.True(hits >= 2);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(-50)]
    public void SwingsTheSwordAndStaysOnFootUnderALowCeiling(float distance)
    {
        using var world = Arena(distance, lowCeiling: true);
        var demon = Assert.Single(world.Level.Enemies.All);
        world.Step(default);
        Assert.Equal(CharacterAnimator.CloseAttack, demon.ActionName);
        for (var i = 0; i < 240; i++)
        {
            world.Step(default);
            Assert.NotEqual(CharacterAnimator.Pounce, demon.ActionName);
        }
        Assert.True(world.Player.Health.Current < 100);
    }

    [Fact]
    public void WorldOneDemonStandsOnClearGround()
    {
        using var db = LevelDatabase.OpenRead(Path.Combine(LevelFiles.Root, "world-1", "level.db"));
        var map = db.Load();
        var things = db.LoadPositionThings();
        var demon = things.First(t => t.TypeKey == Roster.Demon.Key && t.Enabled && !t.Generated);
        var row = (int)MathF.Round((demon.Y - StandingHeight) / map.TileSize);
        var col = (int)(demon.X / map.TileSize);
        Assert.Equal(row * map.TileSize, demon.Y - StandingHeight, 2);
        Assert.True(map.IsSolid(col, row - 1));
        for (var i = 0; i < 8; i++) Assert.False(map.IsSolid(col, row + i));

        var checkpoint = things.Where(t => t.TypeKey == "save-point").MinBy(t => MathF.Abs(t.X - demon.X))!;
        using var world = new World(new(LevelFiles.HeroTraversal(), map, [
            new(checkpoint.ThingId, ThingKind.PlayerSpawn, null, true, new(checkpoint.X, checkpoint.Y)),
            ThingTypes.ToRuntime(demon),
        ]));
        var enemy = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 300; i++)
        {
            world.Step(default);
            if (enemy.Position.Y > demon.Y + 80) break;
        }
        Assert.Equal(CharacterAnimator.Pounce, enemy.ActionName);
        Assert.True(enemy.Position.Y > demon.Y + 80);
    }
}
