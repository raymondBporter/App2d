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
    public void EveryBridgeCanBeWalkedFromEndToEnd()
    {
        // Planks give way to rock without a word.
        var bridges = 0;
        foreach (var (world, built) in zones.Worlds.Index())
        {
            var plan = GeneratedZones.Plan(world);
            foreach (var (index, zone) in built.Index())
            {
                var layout = ZoneBuilder.CreateLayout(plan, index);
                var sites = ZoneBuilder.Draw(plan, index, layout, new int[layout.Sites.Length]).Sites;
                foreach (var bridge in layout.Bridges)
                {
                    var from = bridge.From is { } left ? EndOf(sites[left], 1) : new(zone.Plan.Left, plan.Gates[index].High!.Value);
                    var to = bridge.To is { } right ? EndOf(sites[right], -1) : new(zone.Plan.Left + zone.Plan.Width - 1, plan.Gates[index + 1].High!.Value);
                    RouteBuilderTests.AssertCanBeWalked(zone.Check, from, to);
                    bridges++;
                }
            }
        }

        Assert.NotEqual(0, bridges);

        static Vector2i EndOf(PlaceSite site, int direction) => site.Doorways.Single(doorway => doorway.Level == RouteLevel.High && doorway.Direction == direction).Floor;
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
    public void MountainsComeInAtLeastFourShapes() =>
        Assert.True(PlacesOf("mountain").Select(mountain => mountain.Place.Shape).Distinct().Count() >= 4);

    [Fact]
    public void NeighbouringMountainsDiffer()
    {
        // Only the layouts, so that many worlds are quick.
        var layouts = Enumerable.Range(1, 100).Select(seed => WorldPlan.Create((ulong)seed)).SelectMany(plan => plan.Zones.Select((_, index) => ZoneBuilder.CreateLayout(plan, index)));
        var pairs = layouts.Select(layout => layout.Sites.Where(site => site.Place.Id == "mountain").OrderBy(site => site.Left).ToArray()).SelectMany(mountains => mountains.Zip(mountains.Skip(1))).ToArray();
        Assert.NotEmpty(pairs);
        Assert.All(pairs, pair => Assert.NotEqual(pair.First.Shape, pair.Second.Shape));
    }

    [Fact]
    public void AMountainFitsOnAnyGround()
    {
        // The ground rises or falls far more than in a zone, and the bridges are as low and as high as they can be. Only the building, so that many mountains are quick.
        const int Level = 12, Steep = 26, Start = 120;
        var mountain = Place.Require("mountain");
        var cases = (from shape in Enumerable.Range(0, mountain.Shapes)
                     from width in new[] { mountain.Width.Min, 117, mountain.Width.Max }
                     from line in new[] { (Steep, 0), (-Steep, 0), (0, Steep), (0, -Steep), (Steep, Steep), (-Steep, -Steep) }
                     from bridges in new[] { (false, false), (true, false), (false, true), (true, true) }
                     from rise in new[] { mountain.DeckRise(width).Min, mountain.DeckRise(width).Max }
                     select (shape, width, line, bridges, rise)).ToArray();
        Assert.All(cases.Index(), item =>
        {
            var (index, (shape, width, (middle, end), (atLeft, atRight), rise)) = item;
            int[] ground = [.. Enumerable.Range(0, width).Select(x =>
            {
                var share = Math.Clamp((x - Level) / (width - 1f - (2 * Level)), 0f, 1f);
                return Start + (int)MathF.Round(share < 0.5f ? middle * 2f * share : float.Lerp(middle, end, (2f * share) - 1f));
            })];
            var site = BuildAlone("mountain", ground, shape, new(ground.Max() + rise, atLeft, atRight), index);
            var canvas = site.Canvas;
            Assert.All(ground.Index(), column => Assert.True(canvas.Kind(column.Index, column.Item - 1).IsSolid() && !canvas.Kind(column.Index, column.Item).IsSolid()));
            var top = Enumerable.Range(0, width).Max(x => Enumerable.Range(0, WorldPlan.Height).Last(y => canvas.Kind(x, y).IsSolid())) + 1;
            Assert.InRange(top - ground.Max(), 36, 58);
            Assert.All(site.Lifts, lift => AssertIsClear(canvas, lift));
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AMountainCanBeClimbedFromBothSides(int shape)
    {
        // A floor that one can only drop onto counts as reached, so in a zone the climb on one side may lead nowhere unseen.
        const int Ground = 120, Tunnel = 7;
        for (var index = 0; index < 4; index++)
        {
            var width = 100 + (20 * index);
            var site = BuildAlone("mountain", [.. Enumerable.Repeat(Ground, width)], shape, new(Ground + 24, AtLeft: index % 2 == 1, AtRight: index == 3), seed: index);
            foreach (var x in new[] { Tunnel, width - 1 - Tunnel })
            {
                site.Canvas.Rock(x, Ground, x, Enumerable.Range(Ground, WorldPlan.Height - Ground).First(y => site.Canvas.Kind(x, y).IsSolid()), 1);
            }

            var check = new ReachCheck(LevelFiles.HeroTraversal(), site.Canvas.ToReachGrid([]));
            Assert.All(new[] { 1, width - 2 }, foot =>
            {
                var reach = check.From(new(foot, Ground));
                var tiles = Enumerable.Range(0, width).Sum(x => Enumerable.Range(Ground + 20, WorldPlan.Height - Ground - 20).Count(y => check.CanStand(x, y) && reach.IsReached(x, y)));
                Assert.True(tiles >= 40, $"From column {foot} of {width} the climb leads to {tiles} tiles of floor.");
            });
        }
    }

    [Fact]
    public void TowersAndBuildingsEachComeInAtLeastThreeShapes()
    {
        var shapesSeen = zones.All.SelectMany(zone => zone.Places).GroupBy(place => place.Id).ToDictionary(places => places.Key, places => places.Select(place => place.Shape).ToHashSet());
        Assert.True(shapesSeen["castle-tower"].Count >= 3);
        Assert.True(shapesSeen["ruined-building"].Count >= 3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void NoWallAndNoBraceOfARuinedBuildingHangsInTheAir(int shape) => Assert.All(Enumerable.Range(0, 100), seed =>
    {
        const int Ground = 100, Width = 34;
        var canvas = BuildAlone("ruined-building", [.. Enumerable.Repeat(Ground, Width)], shape, new(Ground + 30, seed % 2 == 0, seed % 3 == 0), seed).Canvas;

        // Everything that is not sky is joined to the ground, cell by cell.
        var joined = new HashSet<Vector2i> { new(0, 0) };
        var open = new Queue<Vector2i>(joined);
        while (open.TryDequeue(out var cell))
        {
            foreach (var next in new Vector2i[] { new(cell.X - 1, cell.Y), new(cell.X + 1, cell.Y), new(cell.X, cell.Y - 1), new(cell.X, cell.Y + 1) })
            {
                if (IsBuilt(next) && joined.Add(next))
                {
                    open.Enqueue(next);
                }
            }
        }

        Assert.All(from x in Enumerable.Range(0, Width) from y in Enumerable.Range(0, WorldPlan.Height) select new Vector2i(x, y), cell => Assert.True(!IsBuilt(cell) || joined.Contains(cell)));

        bool IsBuilt(Vector2i cell) => cell.X is >= 0 and < Width && cell.Y is >= 0 and < WorldPlan.Height && canvas.IsWall(cell.X, cell.Y);
    });

    [Fact]
    public void EveryLiftHasClearTravelAndALadderOrPlanksBesideIt()
    {
        var lifts = zones.All.SelectMany(zone => zone.Lifts.Select(lift => (Zone: zone, Lift: lift))).ToArray();
        Assert.NotEmpty(lifts);
        Assert.All(lifts, item =>
        {
            var ((canvas, reach), lift) = ((item.Zone.Canvas, item.Zone.Reach), item.Lift);
            AssertIsClear(canvas, lift);
            Assert.True(reach.IsReached(lift.X, lift.Y));
            Assert.Contains(new[] { lift.X - 3, lift.X - 2, lift.X + 2, lift.X + 3 }, x => HasLadderOrPlanks(canvas, x, lift.Y) && reach.IsReached(x, lift.Y + LiftTravel));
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

    /// <summary>A place alone on some ground, which is given column by column.</summary>
    private static PlaceSite BuildAlone(string id, int[] ground, int shape, Deck deck, int seed)
    {
        var canvas = new WorldCanvas(0, ground.Length);
        foreach (var (x, row) in ground.Index())
        {
            canvas.Rock(x, 0, x, row - 1, 1);
        }

        var site = new PlaceSite(canvas, new(0, 1, 2), new Random(seed), new(0, [.. ground], ground), 0, ground.Length, shape, deck);
        Place.Require(id).Build(site);
        return site;
    }

    private (BuiltZone Zone, BuiltPlace Place)[] PlacesOf(string id) => [.. zones.All.SelectMany(zone => zone.Places.Where(place => place.Id == id).Select(place => (zone, place)))];

    /// <summary>A lift is 3 columns wide. It rests on a floor and meets nothing on its way.</summary>
    private static void AssertIsClear(WorldCanvas canvas, Vector2i lift) =>
        Assert.All(Enumerable.Range(lift.X - 1, 3), x =>
        {
            Assert.True(canvas.Kind(x, lift.Y - 1).IsCollidable());
            Assert.All(Enumerable.Range(lift.Y, LiftTravel + 1), y => Assert.Equal(TileKind2D.Empty, canvas.Kind(x, y)));
        });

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
