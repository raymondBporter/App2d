using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// Wherever the player looks, rock, planks and posts have something that carries them. It is asked of zones that are only drawn,
/// so that many are quick.
/// </summary>
public sealed class NothingFloatsTests
{
    private const int Worlds = 20;
    /// <summary>Passages may go right round a piece of rock, or cut the top of a mountain off. Then it is as wide as this, or as large.</summary>
    private const int LeastWidth = 12, LeastTiles = 50;

    /// <summary>In the deep halls the player crosses islands of rock in the air. Everywhere else a piece of rock meets the next one with a whole side of a tile, and not only at a corner.</summary>
    [Fact]
    public void RockInCavesJoinsOtherRock() => AssertNone(static drawn =>
    {
        // Cells column by column in one array, because a zone has more than a hundred thousand.
        const int Height = WorldPlan.Height;
        var found = new List<string>();
        var left = drawn.Zone.Left;
        bool[] isLeft = [.. drawn.Cells().Select(drawn.IsRock)];
        // The head of a post stands on the post.
        foreach (var post in drawn.Draft.Canvas.Posts)
        {
            isLeft[((post.X - left) * Height) + post.Y + 1] = false;
        }

        for (var start = 0; start < isLeft.Length; start++)
        {
            if (!isLeft[start])
            {
                continue;
            }

            var goesOn = false;
            var piece = new List<int>();
            Take(start);
            for (var i = 0; i < piece.Count; i++)
            {
                // What reaches an edge of the zone goes on there.
                var y = piece[i] % Height;
                goesOn |= y == 0 || y == Height - 1 || piece[i] < Height || piece[i] >= isLeft.Length - Height;
                foreach (var next in new[] { piece[i] - 1, piece[i] + 1, piece[i] - Height, piece[i] + Height })
                {
                    if (next >= 0 && next < isLeft.Length && (next / Height == piece[i] / Height || next % Height == y) && isLeft[next])
                    {
                        Take(next);
                    }
                }
            }

            var width = piece.Max(cell => cell / Height) - piece.Min(cell => cell / Height) + 1;
            if (goesOn || piece.Count >= LeastTiles || width >= LeastWidth)
            {
                continue;
            }

            var isInCave = piece.TrueForAll(cell => (cell % Height) < drawn.GroundAt(left + (cell / Height)) - 3 || drawn.PlaceAt(left + (cell / Height), isOnGround: true) is { Id: "mountain" });
            var at = new Vector2i(left + (start / Height), start % Height);
            if (isInCave && !drawn.IsDeepHall(at))
            {
                found.Add($"{piece.Count} tiles of rock at {at} touch no other rock.");
            }

            void Take(int cell)
            {
                isLeft[cell] = false;
                piece.Add(cell);
            }
        }

        return found;
    });

    /// <summary>
    /// Planks with the sky behind them begin or end at a wall, at rock, at a branch or at a post, or where the next planks of the
    /// same bridge do. Behind those in caves, towers and shafts is a wall. Planks from tree to tree hang from the branches.
    /// </summary>
    [Fact]
    public void PlanksInTheOpenAreCarried() => AssertNone(static drawn =>
    {
        const int Step = 3;
        var runs = new List<(int Left, int Right, int Row, bool IsCarried)>();
        foreach (var cell in drawn.Cells().Where(cell => drawn.IsPlank(cell) && !drawn.IsPlank(cell - new Vector2i(1, 0))))
        {
            var right = cell.X;
            while (drawn.IsPlank(new(right + 1, cell.Y)))
            {
                right++;
            }

            var isCarried = Enumerable.Range(cell.X - 1, right - cell.X + 3).Any(x => drawn.IsWall(new(x, cell.Y))) || Enumerable.Range(cell.X, right - cell.X + 1).Any(x => drawn.IsRock(new(x, cell.Y - 1)));
            runs.Add((cell.X, right, cell.Y, isCarried || drawn.PlaceAt(cell.X, isOnGround: true) is { Id: "giant-tree" } || drawn.PlaceAt(right, isOnGround: true) is { Id: "giant-tree" }));
        }

        var carried = new Stack<(int Left, int Right, int Row, bool IsCarried)>(runs.Where(run => run.IsCarried));
        var loose = runs.Where(run => !run.IsCarried).ToHashSet();
        while (carried.TryPop(out var run))
        {
            foreach (var next in loose.Where(next => (next.Left == run.Right + 1 || next.Right == run.Left - 1) && Math.Abs(next.Row - run.Row) <= Step).ToArray())
            {
                loose.Remove(next);
                carried.Push(next);
            }
        }

        return loose.Select(run => $"Nothing carries the planks from column {run.Left} to {run.Right} in row {run.Row}.");
    });

    /// <summary>A post stands free under its bridge. Where a wall is, the planks need none.</summary>
    [Fact]
    public void NoPostStandsRightBesideAWall() => AssertNone(static drawn =>
    {
        const int Near = 2, Long = 8;
        return drawn.Draft.Canvas.Posts.Where(post => Enumerable.Range(1, Near).Any(distance => IsWallBeside(post, distance) || IsWallBeside(post, -distance))).Select(post => $"The post at {post} stands right beside a wall.");

        bool IsWallBeside(Vector2i post, int side)
        {
            var count = 0;
            for (var y = post.Y; y >= 0 && !drawn.IsRock(new(post.X, y)); y--)
            {
                count += drawn.Contains(new(post.X + side, y)) && drawn.IsWall(new(post.X + side, y)) && !drawn.IsWall(new(post.X - Math.Sign(side), y)) ? 1 : 0;
            }

            return count >= Long;
        }
    });

    private static void AssertNone(Func<Drawn, IEnumerable<string>> find)
    {
        string[] found = [.. Enumerable.Range(0, Worlds * WorldPlan.DefaultZoneCount).AsParallel().AsOrdered().SelectMany(index =>
        {
            var plan = WorldPlan.Create((ulong)(index / WorldPlan.DefaultZoneCount) + 1);
            var zone = index % WorldPlan.DefaultZoneCount;
            var layout = ZoneBuilder.CreateLayout(plan, zone);
            var drawn = new Drawn(plan.Zones[zone], layout, ZoneBuilder.Draw(plan, zone, layout, new int[layout.Sites.Length]));
            return find(drawn).Select(what => $"World {plan.Seed}, zone {zone}, {drawn.Zone.Recipe}: {what}").ToArray();
        })];
        Assert.True(found.Length == 0, $"{found.Length} finds in {Worlds} worlds.{Environment.NewLine}{string.Join(Environment.NewLine, found.Take(10))}");
    }

    /// <summary>A drawn zone, and what is in a cell of it. Beyond its sides is nothing, except that bridges go on there.</summary>
    private sealed record Drawn(ZonePlan Zone, ZoneLayout Layout, ZoneDraft Draft)
    {
        public bool Contains(Vector2i cell) => cell.X >= Zone.Left && cell.X < Zone.Left + Zone.Width && cell.Y is >= 0 and < WorldPlan.Height;

        public IEnumerable<Vector2i> Cells() => from x in Enumerable.Range(Zone.Left, Zone.Width) from y in Enumerable.Range(0, WorldPlan.Height) select new Vector2i(x, y);

        public bool IsRock(Vector2i cell) => Contains(cell) && Draft.Canvas.Kind(cell.X, cell.Y).IsSolid();

        /// <summary>Rock, or a wall or a post behind the player.</summary>
        public bool IsWall(Vector2i cell) => !Contains(cell) || Draft.Canvas.IsWall(cell.X, cell.Y);

        public bool IsPlank(Vector2i cell) => Contains(cell) && Draft.Canvas.Kind(cell.X, cell.Y).IsOneWay();

        public int GroundAt(int x) => Draft.Lines.Ground[x - Zone.Left];

        public Place? PlaceAt(int x, bool isOnGround) => Layout.Sites.Where(site => site.Place.IsOnGround == isOnGround && x >= site.Left && x <= site.Right).Select(site => site.Place).FirstOrDefault();

        /// <summary>Whether a cell is in a hall that is crossed over islands.</summary>
        public bool IsDeepHall(Vector2i cell) => Layout.Sites.Any(site => site.Place is DeepLoop && site.Shape == 2 && cell.X >= site.Left && cell.X <= site.Right && cell.Y < GroundAt(cell.X));
    }
}
