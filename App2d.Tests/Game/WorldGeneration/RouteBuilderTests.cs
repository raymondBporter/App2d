using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class RouteBuilderTests
{
    private const int BandWidth = 96, BandHeight = 60, Across = 5, Down = 5;
    private static readonly ZoneTiles Tiles = new(0, 1, 2);

    [Fact]
    public void ARouteEndsExactlyAtBothDoorways()
    {
        // 25 routes at a time, each in its own part of one block of rock, because the check takes as long for one as for all.
        var random = new Random(4);
        for (var round = 0; round < 4; round++)
        {
            var canvas = new WorldCanvas(0, BandWidth * Across);
            canvas.Rock(0, 0, (BandWidth * Across) - 1, WorldPlan.Height - 1, 1);
            var routes = Enumerable.Range(0, Across * Down).Select(band => CreateDoorways(random, band)).ToArray();
            foreach (var (from, to) in routes)
            {
                RouteBuilder.Join(canvas, from, to, Tiles, random);
            }

            var check = new ReachCheck(LevelFiles.HeroTraversal(), canvas.ToReachGrid([]));
            Assert.All(routes, route =>
            {
                var (from, to) = route;
                Assert.All(new[] { from, to }, doorway =>
                {
                    Assert.True(check.CanStand(doorway.Floor.X, doorway.Floor.Y));
                    // Above and below lie the routes of other bands.
                    Assert.All(Enumerable.Range(doorway.Floor.Y / BandHeight * BandHeight, BandHeight), y => Assert.Equal(TileKind2D.Solid, canvas.Kind(doorway.Floor.X - doorway.Direction, y)));
                });
                Assert.Contains(to.Floor, WithStepsOfThree(check.Moves, from.Floor));
                Assert.Contains(from.Floor, WithStepsOfThree(check.Moves, to.Floor));
            });
        }
    }

    [Fact]
    public void ABridgeIsRightHoweverSteepItIs()
    {
        // As above, but in the open air, where nothing ever checks a route again.
        const int Room = 70, Low = 20, Apart = 95;
        var random = new Random(5);
        for (var round = 0; round < 3; round++)
        {
            var canvas = new WorldCanvas(0, Room * 12);
            canvas.Rock(0, 0, (Room * 12) - 1, 0, 1);
            var bridges = Enumerable.Range(0, 12 * 3).Select(index =>
            {
                var (row, column) = Math.DivRem(index, 12);
                // The first ones are as short as they come, and just too steep for steps.
                var (width, rise) = index < 8 ? (8, index < 4 ? index + 3 : 1 - index) : (random.Next(8, 61), random.Next(-45, 46));
                var (x, y) = ((column * Room) + 2, Low + (row * Apart) + Math.Max(0, -rise));
                return (From: new Doorway(new(x, y), 1, RouteLevel.High), To: new Doorway(new(x + width - 1, y + rise), -1, RouteLevel.High));
            }).ToArray();
            foreach (var (from, to) in bridges)
            {
                RouteBuilder.Join(canvas, from, to, Tiles, random);
            }

            var check = new ReachCheck(LevelFiles.HeroTraversal(), canvas.ToReachGrid([]));
            Assert.All(bridges, bridge => AssertCanBeWalked(check, bridge.From.Floor, bridge.To.Floor));
        }
    }

    [Fact]
    public void ABridgeHasNoPostRightBesideItsEnds()
    {
        // Posts stand in every twelfth column, and here two of those would touch the towers at the ends.
        const int Row = 40;
        var canvas = new WorldCanvas(0, 72);

        RouteBuilder.Join(canvas, new(new(12, Row), 1, RouteLevel.High), new(new(60, Row), -1, RouteLevel.High), Tiles, new Random(1));

        Assert.Equal([24, 36, 48], canvas.Posts.Select(post => post.X));
        Assert.True(canvas.Kind(12, Row - 1).IsOneWay() && canvas.Kind(60, Row - 1).IsOneWay());
    }

    /// <summary>A bridge from one floor to another on its right can be walked both ways, without a way round beside it or below it.</summary>
    internal static void AssertCanBeWalked(ReachCheck check, Vector2i left, Vector2i right)
    {
        const int Slack = 3;
        ReachMove[] moves = [.. check.Moves.Where(move => IsOnBridge(move.From) && IsOnBridge(move.To))];
        foreach (var (from, to) in new[] { (left, right), (right, left) })
        {
            Assert.True(WithStepsOfThree(moves, from).Contains(to), $"The bridge from {from} does not lead to {to}.");
        }

        bool IsOnBridge(Vector2i place) => place.X >= left.X && place.X <= right.X && place.Y >= Math.Min(left.Y, right.Y) - Slack;
    }

    /// <summary>Two doorways that face each other, somewhere in one part of the block, the left or the right one first.</summary>
    private static (Doorway From, Doorway To) CreateDoorways(Random random, int band)
    {
        var (row, column) = Math.DivRem(band, Across);
        var (width, rise) = (random.Next(8, 81), random.Next(-30, 31));
        var x = (column * BandWidth) + random.Next(2, BandWidth - width - 1);
        var y = (row * BandHeight) + 10 + Math.Max(0, -rise) + random.Next(0, 31 - Math.Abs(rise));
        var (left, right) = (new Doorway(new(x, y), 1, RouteLevel.Cave), new Doorway(new(x + width - 1, y + rise), -1, RouteLevel.Cave));
        return random.Next(2) == 0 ? (left, right) : (right, left);
    }

    /// <summary>Every place that some moves lead to from a start when none of them may rise more than three tiles.</summary>
    private static HashSet<Vector2i> WithStepsOfThree(IEnumerable<ReachMove> moves, Vector2i start)
    {
        var steps = moves.Where(move => move.To.Y - move.From.Y <= 3).ToLookup(move => move.From, move => move.To);
        var seen = new HashSet<Vector2i> { start };
        var open = new Stack<Vector2i>(seen);
        while (open.TryPop(out var place))
        {
            foreach (var next in steps[place].Where(seen.Add))
            {
                open.Push(next);
            }
        }

        return seen;
    }
}
