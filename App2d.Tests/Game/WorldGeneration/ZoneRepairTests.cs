using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// The repair of a single floor, and what the builder does with zones that need one. The real places should never need it, so
/// those zones have places of their own.
/// </summary>
public sealed class ZoneRepairTests
{
    private const int Floor = 10;
    private static readonly ZoneTiles Tiles = new(0, 1, 2);

    [Fact]
    public void AFloorTwelveAboveGetsALadderOfTwelve()
    {
        var canvas = RoomWithLedge(12);
        var (check, reach) = Check(canvas);

        Assert.Equal(12, ZoneRepair.TryJoin(canvas, check, reach, Assert.Single(reach.LostFloors), Tiles));

        Assert.Equal(12, Rungs(canvas));
        Assert.Empty(Check(canvas).Reach.LostFloors);
    }

    [Fact]
    public void AFloorThirteenAboveIsTooFarForALadder()
    {
        var canvas = RoomWithLedge(13);
        var (check, reach) = Check(canvas);

        Assert.Null(ZoneRepair.TryJoin(canvas, check, reach, Assert.Single(reach.LostFloors), Tiles));

        Assert.Equal(0, Rungs(canvas));
    }

    [Fact]
    public void AZoneWithALostFloorGetsALadder()
    {
        var shelf = new Shelf(8);

        var zone = Build(shelf);

        Assert.Empty(zone.Reach.LostFloors);
        Assert.Equal(8, Assert.Single(zone.RepairLadders));
        Assert.Equal(8, GeneratedZones.Columns(zone).Sum(x => Enumerable.Range(0, WorldPlan.Height).Count(y => zone.Canvas.Kind(x, y).IsLadder())));
        Assert.Single(shelf.Numbers);
    }

    [Fact]
    public void APlaceThatLaddersCannotJoinIsBuiltAgain()
    {
        var (tooHigh, other) = (new Shelf(20, 2), new Shelf(2));

        var zone = Build(tooHigh, other);

        Assert.Empty(zone.Reach.LostFloors);
        Assert.Empty(zone.RepairLadders);
        // The whole zone is drawn twice, but only the place that failed gets other random numbers.
        Assert.Equal(2, tooHigh.Numbers.Count);
        Assert.NotEqual(tooHigh.Numbers[0], tooHigh.Numbers[1]);
        Assert.Equal(2, other.Numbers.Count);
        Assert.Equal(other.Numbers[0], other.Numbers[1]);
    }

    [Fact]
    public void APlaceThatStaysOutOfReachIsGivenUpAfterEightAttempts()
    {
        var shelf = new Shelf(20);

        var error = Assert.Throws<WorldGenerationException>(() => Build(shelf));

        Assert.Equal(8, shelf.Numbers.Distinct().Count());
        Assert.Matches(@"^World 1 cannot be made: zone 2 fails at column \d+, row \d+\. The place 'shelf' was built 8 times", error.Message);
    }

    /// <summary>Whether the places fit depends on the seed, so it is something to tell the user and no mistake in the game.</summary>
    [Fact]
    public void AZoneWithoutRoomForItsWaysSaysWhichWorldItIsIn()
    {
        var plan = WorldPlan.Create(1);
        var zone = plan.Zones[1] with { Width = 96 };

        var error = Assert.Throws<WorldGenerationException>(() => ZoneLayout.Create(1, zone, plan.Gates[1], plan.Gates[2], new Random(1)));

        Assert.Matches(@"^World 1 cannot be made: zone 2 fails at column \d+, row \d+\. The recipe '[a-z-]+' has no ways up and down that fit into 96 columns", error.Message);
    }

    /// <summary>A zone with nothing on its ground but these places.</summary>
    private static BuiltZone Build(params Shelf[] shelves)
    {
        const int First = 100, Apart = 60;
        var plan = WorldPlan.Create(1);
        var sites = shelves.Index().Select(shelf => new Site(shelf.Item, 0, plan.Zones[1].Left + First + (shelf.Index * Apart), shelf.Item.Width.Min));
        return ZoneBuilder.Build(plan, 1, new([.. sites], [], []), LevelFiles.HeroTraversal());
    }

    /// <summary>Planks over the ground with a height for each attempt, the last one for all that follow. It notes the first random number of each.</summary>
    private sealed class Shelf(params int[] heights) : Place
    {
        public List<int> Numbers { get; } = [];

        public override string Id => "shelf";
        public override PlaceLevel Level => PlaceLevel.Ground;
        public override Interval<int> Width => Interval<int>.Singleton(20);

        public override void Build(PlaceSite site)
        {
            var (ground, height) = (site.GroundAt(site.Left), heights[Math.Min(Numbers.Count, heights.Length - 1)]);
            site.Canvas.Planks(site.Left + 5, site.Right - 5, ground + height - 1, site.Tiles.Ground);
            Numbers.Add(site.Random.Next());
        }
    }

    /// <summary>A room in rock, with a block at its right side that is too high to jump onto.</summary>
    private static WorldCanvas RoomWithLedge(int height)
    {
        var canvas = new WorldCanvas(0, 64);
        canvas.Rock(0, 0, 63, 60, 1);
        canvas.Hollow(5, Floor, 50, 40, 2);
        canvas.Rock(30, Floor, 50, Floor + height - 1, 1);
        return canvas;
    }

    private static (ReachCheck Check, ReachResult Reach) Check(WorldCanvas canvas)
    {
        // Above the rock is a floor too, but nobody looks for it here: rock up to the top of the map keeps it out.
        canvas.Rock(0, 61, 63, WorldPlan.Height - 1, 1);
        var check = new ReachCheck(LevelFiles.HeroTraversal(), canvas.ToReachGrid([]));
        return (check, check.From(new(8, Floor)));
    }

    private static int Rungs(WorldCanvas canvas) => Enumerable.Range(0, 64).Sum(x => Enumerable.Range(0, 60).Count(y => canvas.Kind(x, y).IsLadder()));
}
