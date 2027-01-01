using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// The world that the game opens, from the files that are committed. Its owner may edit it as they like, so a zone has to be as
/// it was generated, and the world has to keep to the rules, only while they are not marked as changed by hand.
/// </summary>
public sealed class OpenedWorldTests
{
    [Fact]
    public void TheOpenedWorldLoadsHasBackWallsAndPassesTheRules()
    {
        using var level = LevelFiles.Load(LevelFiles.OpenedWorld(LevelFiles.Root));
        var map = Assert.Single(level.Maps).TileMap;
        using var database = LevelDatabase.OpenRead(level.Maps[0].DatabasePath);
        var zones = database.LoadGeneratedZones();
        Assert.All(zones.Where(zone => !zone.ChangedByHand), zone =>
        {
            var area = level.Plan?.Zones[zone.Index];
            var expectsWalls = area?.Plateau == null ||
                area.Recipe is "town" or "plains" or "graveyard" or "brute-camp" ||
                AreaTerrain.HasTunnel(area);
            var columns = Enumerable.Range(zone.FirstColumn, zone.LastColumn - zone.FirstColumn + 1);
            Assert.Equal(expectsWalls, columns.Any(x => Enumerable.Range(0, map.Height).Any(y => map.GetBackWall(x, y) != 0)));
        });
        if (zones.All(zone => !zone.ChangedByHand))
        {
            WorldRules.Check(level);
        }
    }
}
