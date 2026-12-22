using App2d.Core.Tiles;
using App2d.Simulation.Player;
using App2d.WorldGeneration;
using System.Globalization;
using System.Text.RegularExpressions;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// The repair of a single floor, and what the builder does with zones that need one. The places are right for the hero, so those
/// zones are built for one that jumps a little lower. When the places change, other zones may have to be found for these tests.
/// </summary>
public sealed class ZoneRepairTests
{
    private static readonly Traversal WeakHero = LevelFiles.HeroTraversal() with { JumpSpeed = 700f };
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
        var plan = WorldPlan.Create(4);
        var zone = ZoneBuilder.Build(plan, 9, WeakHero);

        Assert.Empty(zone.Reach.LostFloors);
        Assert.InRange(Assert.Single(zone.RepairLadders), 1, ZoneRepair.LongestLadder);
        var changes = Changes(zone, Draw(plan, 9));
        Assert.Equal(zone.RepairLadders[0], changes.Count);
        Assert.All(changes, cell => Assert.True(zone.Canvas.Kind(cell.X, cell.Y).IsLadder()));
    }

    [Fact]
    public void APlaceThatLaddersCannotJoinIsBuiltAgain()
    {
        var plan = WorldPlan.Create(2);
        var zone = ZoneBuilder.Build(plan, 5, WeakHero);

        Assert.Empty(zone.Reach.LostFloors);
        Assert.All(zone.RepairLadders, length => Assert.InRange(length, 1, ZoneRepair.LongestLadder));
        Assert.Contains(Changes(zone, Draw(plan, 5)), cell => !zone.Canvas.Kind(cell.X, cell.Y).IsLadder());
        // It is the zone with one place at its second attempt, and ladders.
        Assert.Single(Enumerable.Range(0, zone.Places.Length), index => Changes(zone, Draw(plan, 5, index)).All(cell => zone.Canvas.Kind(cell.X, cell.Y).IsLadder()));
    }

    [Fact]
    public void APlaceThatStaysOutOfReachIsGivenUpAfterEightAttempts()
    {
        var plan = WorldPlan.Create(6);
        var error = Assert.Throws<WorldGenerationException>(() => ZoneBuilder.Build(plan, 4, WeakHero));

        var match = Regex.Match(error.Message, @"^World 6 cannot be made: zone 4 fails at column (\d+), row \d+\. The place '(.+)' was built 8 times");
        Assert.True(match.Success, error.Message);
        var column = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.Contains(ZoneBuilder.CreateLayout(plan, 4).Sites, site => site.Place.Id == match.Groups[2].Value && column >= site.Left && column <= site.Right);
    }

    /// <summary>The zone as it is drawn at first, or with one of its places built again.</summary>
    private static WorldCanvas Draw(WorldPlan plan, int zone, int? again = null)
    {
        var layout = ZoneBuilder.CreateLayout(plan, zone);
        var attempts = new int[layout.Sites.Length];
        if (again is { } index)
        {
            attempts[index] = 1;
        }

        return ZoneBuilder.Draw(plan, zone, layout, attempts).Canvas;
    }

    private static List<Vector2i> Changes(BuiltZone zone, WorldCanvas before) =>
        [.. Enumerable.Range(zone.Plan.Left, zone.Plan.Width).SelectMany(x => Enumerable.Range(0, WorldPlan.Height).Select(y => new Vector2i(x, y))).Where(cell => zone.Canvas.Kind(cell.X, cell.Y) != before.Kind(cell.X, cell.Y))];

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
