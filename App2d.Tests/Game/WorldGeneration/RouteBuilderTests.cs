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
                Assert.Contains(to.Floor, WithStepsOfThree(check, from.Floor));
                Assert.Contains(from.Floor, WithStepsOfThree(check, to.Floor));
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
                var (width, rise) = (random.Next(8, 61), random.Next(-45, 46));
                var (x, y) = ((column * Room) + 2, Low + (row * Apart) + Math.Max(0, -rise));
                return (From: new Doorway(new(x, y), 1, RouteLevel.High), To: new Doorway(new(x + width - 1, y + rise), -1, RouteLevel.High));
            }).ToArray();
            foreach (var (from, to) in bridges)
            {
                RouteBuilder.Join(canvas, from, to, Tiles, random);
            }

            var check = new ReachCheck(LevelFiles.HeroTraversal(), canvas.ToReachGrid([]));
            Assert.All(bridges, bridge =>
            {
                Assert.Contains(bridge.To.Floor, WithStepsOfThree(check, bridge.From.Floor));
                Assert.Contains(bridge.From.Floor, WithStepsOfThree(check, bridge.To.Floor));
            });
        }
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

    /// <summary>Every place that moves of the check lead to from a start when none of them may rise more than three tiles.</summary>
    private static HashSet<Vector2i> WithStepsOfThree(ReachCheck check, Vector2i start)
    {
        var moves = check.Moves.Where(move => move.To.Y - move.From.Y <= 3).ToLookup(move => move.From, move => move.To);
        var seen = new HashSet<Vector2i> { start };
        var open = new Stack<Vector2i>(seen);
        while (open.TryPop(out var place))
        {
            foreach (var next in moves[place].Where(seen.Add))
            {
                open.Push(next);
            }
        }

        return seen;
    }
}
