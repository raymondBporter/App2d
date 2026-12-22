using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>The world that the game opens, from the files that are committed.</summary>
public sealed class OpenedWorldTests
{
    [Fact]
    public void TheOpenedWorldLoadsHasBackWallsAndPassesTheRules()
    {
        using var level = LevelFiles.Load(LevelFiles.OpenedWorld());
        var map = Assert.Single(level.Maps).TileMap;
        Assert.All(level.Plan!.Zones, zone => Assert.Contains(Enumerable.Range(zone.Left, zone.Width), x => Enumerable.Range(0, map.Height).Any(y => map.GetBackWall(x, y) != 0)));
        // The lowest place where the player can save is in a cave.
        var cave = level.PositionThings.Where(thing => thing.TypeKey == ThingTypes.SavePoint.TypeKey).MinBy(thing => thing.Y)!;
        Assert.NotEqual(0, map.GetBackWall((int)(cave.X / WorldPlan.TileSize), (int)(cave.Y / WorldPlan.TileSize)));
        WorldRules.Check(level);
    }
}
