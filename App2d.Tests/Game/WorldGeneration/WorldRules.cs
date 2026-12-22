using App2d.Core;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// What every generated world must keep to, whichever seed it comes from. What can be reached and where there is room is asked
/// of the finished map. Where the ground is, where a way up or down begins and how long the repair ladders are is what the
/// zones say, because a map does not tell.
/// </summary>
internal static class WorldRules
{
    private const float Tile = WorldPlan.TileSize;
    /// <summary>How far a way up or down may be, how far from it its floors may be, how far those are from the ground, and how many there are.</summary>
    private const int WayWithin = 250, FloorsWithin = 120, Away = 20, LeastFloor = 40;

    private static readonly Traversal Hero = LevelFiles.HeroTraversal();

    public static void Check(GeneratedWorld world)
    {
        Assert.Equal((world.Plan.Width, WorldPlan.Height), (world.Map.Width, world.Map.Height));
        var (check, reach) = CheckMap($"World {world.Plan.Seed}", world.Map, [.. world.Things.SelectMany(zone => zone)]);
        Assert.All(world.Zones, zone => Assert.All(zone.RepairLadders, length => Assert.InRange(length, 1, 12)));
        Assert.All(world.Zones, zone => AssertWays(zone, check, reach));
        AssertGroups(world);
    }

    /// <summary>A world from its files. They do not hold what the zones say, so only the map and the things in it are checked.</summary>
    public static void Check(LevelData level) =>
        CheckMap(level.Info.Name, Assert.Single(level.Maps).TileMap, [.. level.PositionThings.Where(thing => thing.Enabled).Select(thing => new GeneratedThing(thing.TypeKey, new(thing.X, thing.Y), thing.Asset))]);

    private static (ReachCheck Check, ReachResult Reach) CheckMap(string name, EditableTileMap2D map, GeneratedThing[] things)
    {
        var check = new ReachCheck(Hero, ReachGrid.From(map, things.Where(thing => thing.TypeKey == ThingTypes.GiantTreeKey).Select(tree => GiantTree.At(tree.Position))));
        var spawn = Assert.Single(things, thing => thing.TypeKey == ThingTypes.PlayerSpawn.TypeKey);
        var reach = check.From(FloorUnder(spawn));
        Assert.True(reach.LostFloors.IsEmpty, $"{name} has floors out of reach: {string.Join(", ", reach.LostFloors)}");
        Assert.All(things, thing => AssertStands(thing, map, check, reach));
        return (check, reach);
    }

    /// <summary>Enemies stand alone or in groups of up to three, also where two zones meet. Who is nearer than 12 tiles to another belongs to its group.</summary>
    public static void AssertGroups(GeneratedWorld world)
    {
        const int GroupsApart = 12, LargestGroup = 3;
        var alone = world.Things.SelectMany(zone => zone).Where(thing => ThingTypes.Require(thing.TypeKey).Enemy is not null).Select(enemy => enemy.Position).ToList();
        while (alone.Count > 0)
        {
            List<Vector2f> group = [alone[0]];
            alone.RemoveAt(0);
            for (var i = 0; i < group.Count; i++)
            {
                group.AddRange(alone.Where(IsNear));
                alone.RemoveAll(IsNear);

                bool IsNear(Vector2f other) => (group[i] - other).Length() < GroupsApart * Tile;
            }

            Assert.True(group.Count <= LargestGroup, $"World {world.Plan.Seed} has {group.Count} enemies in one group: {string.Join(", ", group.Select(enemy => enemy / Tile))}");
        }
    }

    /// <summary>Whether a body has reached floor under its whole width and nothing in its way, or why not.</summary>
    public static string? WhyNoRoom(GeneratedThing enemy, ReachCheck check, ReachResult reach)
    {
        var type = ThingTypes.Require(enemy.TypeKey).Enemy!;
        var size = ShapeBounds2D.Calculate(type.Character.Movement).Size * WorldUnits.WorldUnitsPerAuthoredUnit;
        var (min, max) = (enemy.Position - (size / 2f), enemy.Position + (size / 2f));
        var (left, right) = ((int)MathF.Floor(min.X / Tile), (int)MathF.Ceiling(max.X / Tile) - 1);
        var (bottom, top) = ((int)MathF.Round(min.Y / Tile), (int)MathF.Ceiling(max.Y / Tile) - 1);
        // One that flies hovers above its floor.
        var floor = type.Control.Flight is null ? bottom : bottom - 2;
        for (var x = left; x <= right; x++)
        {
            if ((check.Grid[x, floor - 1] & (ReachCell.Solid | ReachCell.Plank)) == 0 || !reach.IsReached(x, floor))
            {
                return $"{enemy.TypeKey} at {enemy.Position} has no floor that is reached at column {x}, row {floor}.";
            }

            for (var y = floor; y <= top; y++)
            {
                if (check.Grid[x, y] != ReachCell.Open)
                {
                    return $"{enemy.TypeKey} at {enemy.Position} is not in the open at column {x}, row {y}.";
                }
            }
        }

        return null;
    }

    /// <summary>Every column of the ground has a way up and a way down nearby in its own zone, and each leads to enough floor.</summary>
    private static void AssertWays(BuiltZone zone, ReachCheck check, ReachResult reach)
    {
        foreach (var direction in new[] { -1, 1 })
        {
            var ways = zone.Ways.Where(way => way.Direction == direction).ToArray();
            Assert.All(Enumerable.Range(zone.Plan.Left, zone.Plan.Width), x => Assert.Contains(ways, way => Math.Abs(way.X - x) <= WayWithin));
            Assert.All(ways, way => Assert.True(FloorTiles(way) >= LeastFloor, $"{way} in zone {zone.Plan.Index} leads to {FloorTiles(way)} tiles of floor."));
        }

        int FloorTiles(Way way)
        {
            var count = 0;
            for (var x = Math.Max(zone.Plan.Left, way.X - FloorsWithin); x <= Math.Min(zone.Plan.Left + zone.Plan.Width - 1, way.X + FloorsWithin); x++)
            {
                var ground = zone.Ground[x - zone.Plan.Left];
                var (bottom, end) = way.Direction > 0 ? (ground + Away, WorldPlan.Height) : (0, ground - Away + 1);
                for (var y = bottom; y < end; y++)
                {
                    count += check.CanStand(x, y) && reach.IsReached(x, y) ? 1 : 0;
                }
            }

            return count;
        }
    }

    private static void AssertStands(GeneratedThing thing, EditableTileMap2D map, ReachCheck check, ReachResult reach)
    {
        if (ThingTypes.Require(thing.TypeKey).Enemy is not null)
        {
            Assert.Null(WhyNoRoom(thing, check, reach));
        }
        else if (thing.TypeKey == ThingTypes.PlayerSpawn.TypeKey || thing.TypeKey == ThingTypes.SavePoint.TypeKey)
        {
            var floor = FloorUnder(thing);
            Assert.True(check.CanStand(floor.X, floor.Y) && reach.IsReached(floor.X, floor.Y), $"{thing} stands on no floor that is reached.");
        }
        else if (thing.Asset is not null)
        {
            // The platform is 3 wide. At the bottom it rests in the floor, and from there up its shaft is empty.
            var (x, bottom) = ((int)MathF.Floor(thing.Position.X / Tile), (int)MathF.Round((thing.Position.Y + 8f) / Tile));
            Assert.All(Enumerable.Range(bottom, PlaceSite.LiftTravel), y => Assert.All(Enumerable.Range(x - 1, 3), column => Assert.Equal(TileKind2D.Empty, map.GetTileKind(column, y))));
        }
    }

    /// <summary>The tile in which a player who is put here has its feet.</summary>
    private static Vector2i FloorUnder(GeneratedThing thing) =>
        new((int)MathF.Floor(thing.Position.X / Tile), (int)MathF.Round((thing.Position.Y - (Hero.PlayerColliderSize.Y / 2f) - Hero.GroundProbeDistance) / Tile));
}
