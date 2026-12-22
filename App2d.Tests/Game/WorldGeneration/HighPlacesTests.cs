using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>What leads above the ground: mountains, giant trees, towers and ruined buildings, and the bridges to the gates.</summary>
public sealed class HighPlacesTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    private const int LiftTravel = 10;

    [Fact]
    public void EveryGroundTileHasAWayUpWithin250() =>
        Assert.All(zones.All, zone => Assert.All(GeneratedZones.Columns(zone), x => Assert.Contains(zone.Ways, way => way.Direction == 1 && Math.Abs(way.X - x) <= 250)));

    [Fact]
    public void AWayUpLeadsToFortyTilesOfFloorTwentyAbove() =>
        Assert.All(zones.All, zone => Assert.All(zone.Ways.Where(way => way.Direction == 1), way => Assert.True(ReachedFloorTiles(zone, way.X - 120, way.X + 120, aboveGroundBy: 20) >= 40, $"{zone.Plan.Name}, {way}")));

    [Fact]
    public void EveryZoneHasTheHighPlaceThatItsRecipeFavours()
    {
        // Only the layouts, so that many worlds are quick.
        var layouts = Enumerable.Range(1, 100).Select(seed => WorldPlan.Create((ulong)seed)).SelectMany(plan => plan.Zones.Select((zone, index) => (Zone: zone, ZoneBuilder.CreateLayout(plan, index).Sites)));
        Assert.All(layouts, item =>
        {
            var favourite = Recipes.Require(item.Zone.Recipe).Places.Where(choice => Place.Require(choice.Place).Level == PlaceLevel.Up).MaxBy(choice => choice.Weight).Place;
            Assert.Contains(item.Sites, site => site.Place.Id == favourite);
        });
    }

    [Fact]
    public void AHighCrossingIsFloorOnBothSidesOfTheGate()
    {
        var crossings = 0;
        foreach (var (world, built) in zones.Worlds.Index())
        {
            foreach (var (index, gate) in GeneratedZones.Plan(world).Gates.Index())
            {
                if (gate.High is { } high)
                {
                    var (left, right) = (built[index - 1], built[index]);
                    Assert.True(left.Check.CanStand(gate.X - 1, high));
                    Assert.True(right.Check.CanStand(gate.X, high));
                    Assert.True(left.Reach.IsReached(gate.X - 1, high));
                    Assert.True(right.Reach.IsReached(gate.X, high));
                    crossings++;
                }
            }
        }

        Assert.NotEqual(0, crossings);
    }

    [Fact]
    public void TheGroundRouteGoesThroughAMountain()
    {
        var mountains = PlacesOf("mountain");
        Assert.NotEmpty(mountains);
        Assert.All(mountains, item =>
        {
            var (zone, mountain) = item;
            var mountainColumns = Enumerable.Range(mountain.Left, mountain.Width);
            Assert.All(mountainColumns, x => Assert.True(zone.Reach.IsReached(x, zone.Ground[x - zone.Plan.Left])));
            var ground = mountainColumns.Max(x => zone.Ground[x - zone.Plan.Left]);
            Assert.True(TopFloor(zone, mountain) - ground >= 35);
        });
    }

    [Fact]
    public void TowersAndBuildingsEachComeInAtLeastThreeShapes()
    {
        var shapesSeen = zones.All.SelectMany(zone => zone.Places).GroupBy(place => place.Id).ToDictionary(places => places.Key, places => places.Select(place => place.Shape).ToHashSet());
        Assert.True(shapesSeen["castle-tower"].Count >= 3);
        Assert.True(shapesSeen["ruined-building"].Count >= 3);
    }

    [Fact]
    public void EveryLiftHasClearTravelAndALadderOrPlanksBesideIt()
    {
        var lifts = zones.All.SelectMany(zone => zone.Lifts.Select(lift => (Zone: zone, Lift: lift))).ToArray();
        Assert.NotEmpty(lifts);
        Assert.All(lifts, item =>
        {
            var ((canvas, reach), lift) = ((item.Zone.Canvas, item.Zone.Reach), item.Lift);
            for (var y = lift.Y; y <= lift.Y + LiftTravel; y++)
            {
                Assert.All(Enumerable.Range(lift.X - 1, 3), x => Assert.Equal(TileKind2D.Empty, canvas.Kind(x, y)));
            }

            Assert.All(Enumerable.Range(lift.X - 1, 3), x => Assert.True(canvas.Kind(x, lift.Y - 1).IsSolid() || canvas.Kind(x, lift.Y - 1).IsOneWay()));
            Assert.True(reach.IsReached(lift.X, lift.Y));
            Assert.Contains(new[] { lift.X - 2, lift.X + 2 }, x => HasLadderOrPlanks(canvas, x, lift.Y) && reach.IsReached(x, lift.Y + LiftTravel));
        });
    }

    [Fact]
    public void TreesStandOnGroundInsideTheirZoneWithTheWholeCrown()
    {
        var trees = zones.All.SelectMany(zone => zone.Trees.Select(root => (Zone: zone, Root: root))).ToArray();
        Assert.NotEmpty(trees);
        Assert.All(trees, item =>
        {
            var (zone, root) = item;
            var tree = ZoneBuilder.TreeAt(root);
            Assert.True(tree.Bounds.Left >= zone.Plan.Left * WorldPlan.TileSize);
            Assert.True(tree.Bounds.Right <= (zone.Plan.Left + zone.Plan.Width) * WorldPlan.TileSize);
            for (var x = (int)(tree.TrunkBounds.Left / WorldPlan.TileSize); x <= (int)(tree.TrunkBounds.Right / WorldPlan.TileSize); x++)
            {
                Assert.Equal(root.Y, zone.Ground[x - zone.Plan.Left]);
                Assert.True(zone.Canvas.Kind(x, root.Y - 1).IsSolid());
            }
        });
    }

    [Fact]
    public void InsideATowerThereIsABackWall()
    {
        var towers = PlacesOf("castle-tower");
        Assert.NotEmpty(towers);
        Assert.All(towers, item =>
        {
            var (canvas, tower, inside) = (item.Zone.Canvas, item.Place, 0);
            for (var x = tower.Left; x < tower.Left + tower.Width; x++)
            {
                for (var y = item.Zone.Ground[x - item.Zone.Plan.Left]; y < WorldPlan.Height; y++)
                {
                    // Between two walls and under a roof. A battlement is no wall.
                    if (!canvas.Kind(x, y).IsSolid() && IsBetweenRock(x, y) && IsBetweenRock(x, y + 1) && HasRock(x, x, y + 1, WorldPlan.Height - 1))
                    {
                        Assert.True(canvas.BackWall(x, y) is not null, $"No back wall at {x}, {y}.");
                        inside++;
                    }
                }
            }

            Assert.InRange(inside, 30, int.MaxValue);

            bool IsBetweenRock(int x, int y) => HasRock(tower.Left, x - 1, y, y) && HasRock(x + 1, tower.Left + tower.Width - 1, y, y);

            bool HasRock(int left, int right, int bottom, int top)
            {
                for (var x = left; x <= right; x++)
                {
                    for (var y = bottom; y <= top; y++)
                    {
                        if (canvas.Kind(x, y).IsSolid())
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        });
    }

    private (BuiltZone Zone, BuiltPlace Place)[] PlacesOf(string id) => [.. zones.All.SelectMany(zone => zone.Places.Where(place => place.Id == id).Select(place => (zone, place)))];

    /// <summary>Whether a column has a ladder from bottom to top, or planks never more than four apart.</summary>
    private static bool HasLadderOrPlanks(WorldCanvas canvas, int x, int bottom)
    {
        var last = bottom;
        for (var y = bottom; y < bottom + LiftTravel; y++)
        {
            last = canvas.Kind(x, y).IsOneWay() || canvas.Kind(x, y).IsLadder() ? y + 1 : last;
            if (y + 1 - last >= 4)
            {
                return false;
            }
        }

        return true;
    }

    private static int TopFloor(BuiltZone zone, BuiltPlace place) =>
        Enumerable.Range(place.Left, place.Width).Max(x => Enumerable.Range(0, WorldPlan.Height).Last(y => zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)));

    private static int ReachedFloorTiles(BuiltZone zone, int left, int right, int aboveGroundBy) =>
        GeneratedZones.Columns(zone).Where(x => x >= left && x <= right).Sum(x => Enumerable.Range(zone.Ground[x - zone.Plan.Left] + aboveGroundBy, WorldPlan.Height - zone.Ground[x - zone.Plan.Left] - aboveGroundBy).Count(y => zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)));
}
