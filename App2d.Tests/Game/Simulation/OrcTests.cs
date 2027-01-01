using App2d.Animation;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class OrcTests
{
    private static float HalfHeight(EnemyType type) =>
        WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(type.Character.Movement).Size.Y) / 2;

    private static World Arena(EnemyType type, int distance)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(1, ThingKind.Enemy, null, true, new(distance, HalfHeight(type))) { Enemy = type },
        ]) { PlayerMaximumHealth = 50 });
    }

    [Fact]
    public void FightersWearTheirArmorAndLandTheirWeaponAttacks()
    {
        Assert.Contains(Roster.Orc.Character.Body, p => p.Name.StartsWith("armor/leather-", StringComparison.Ordinal));
        Assert.Contains(Roster.OrcKnight.Character.Body, p => p.Name.StartsWith("armor/plate-", StringComparison.Ordinal));
        Assert.Contains(Roster.OrcKnight.Character.Body, p => p.Name.StartsWith("armor/chainmail-", StringComparison.Ordinal));
        foreach (var type in new[] { Roster.Orc, Roster.OrcKnight })
        {
            using var world = Arena(type, 180);
            for (var tick = 0; tick < 300 && world.Player.Health.Current == 50; tick++) world.Step(default);
            Assert.True(world.Player.Health.Current < 50, type.Name);
        }
    }

    [Theory]
    [InlineData(32)]
    [InlineData(-40)]
    [InlineData(58)]
    public void MagiWhacksWithTheStaffInsteadOfCastingAtCloseRange(int distance)
    {
        using var world = Arena(Roster.OrcMagi, distance);
        var magi = Assert.Single(world.Level.Enemies.All);
        world.Step(default);
        Assert.Equal(CharacterAnimator.CloseAttack, magi.ActionName);
        for (var tick = 0; tick < 75; tick++)
        {
            Assert.False(magi.Spells.IsCasting);
            world.Step(default);
        }
        Assert.Equal(48, world.Player.Health.Current);
    }

    [Fact]
    public void WorldOneGeneratesAllThreeOnTheGroundInOrcCity()
    {
        using var db = LevelDatabase.OpenRead(Path.Combine(LevelFiles.Root, "world-1", "level.db"));
        var map = db.Load();
        var placed = db.LoadPositionThings();
        foreach (var type in new[] { Roster.Orc, Roster.OrcKnight, Roster.OrcMagi })
        {
            var orc = placed.First(p => p.TypeKey == type.Key && p.Enabled && p.Generated);
            var floor = orc.Y - HalfHeight(type);
            var row = (int)MathF.Round(floor / map.TileSize);
            var col = (int)(orc.X / map.TileSize);
            Assert.Equal(row * map.TileSize, floor, 2);
            Assert.Equal("area-orc-city", map.TilesetIds[map.GetTilesetIndex(col, row - 1)]);
            Assert.True(map.IsSolid(col, row - 1));
            Assert.False(map.IsSolid(col, row));
        }
    }
}
