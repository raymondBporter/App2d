using App2d.Core.Tiles;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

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
