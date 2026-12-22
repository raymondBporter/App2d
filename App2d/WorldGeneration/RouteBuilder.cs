using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.WorldGeneration.Places;

namespace App2d.WorldGeneration;

/// <summary>
/// Digs passages and builds bridges. A route joins two doorways and ends exactly at both, so no place has to aim at another. The
/// places use the same tools, which know how high a step and how low a roof may be.
/// </summary>
internal static class RouteBuilder
{
    /// <summary>The highest step, in tiles, that is comfortable in both directions.</summary>
    public const int HighestStep = 3;
    /// <summary>The lowest passage that does not feel like a crawl. The player is a little over two tiles high.</summary>
    public const int LowestRoof = 5;
    private const int ShortestRoute = 8;
    /// <summary>How many columns before a step the roof has to rise, so that a jump onto it has room.</summary>
    private const int Headway = 3;
    /// <summary>A bridge has a post in each column that this divides, so the posts stay in step where one bridge goes on into the next.</summary>
    private const int PostGap = 12;
    /// <summary>A post stands at least this many columns away from a wall.</summary>
    public const int PostClearance = 2;

    /// <summary>
    /// Joins two doorways that face each other: a stepped tunnel or a bridge, or a climb over planks where that would be too steep.
    /// </summary>
    /// <param name="canHavePost">Whether a post may stand in a column under a bridge. Without it, one may stand anywhere.</param>
    public static void Join(WorldCanvas canvas, Doorway from, Doorway to, ZoneTiles tiles, Random random, Func<int, bool>? canHavePost = null)
    {
        var (left, right) = from.Floor.X <= to.Floor.X ? (from, to) : (to, from);
        Ensure.ThrowIf(left.Level != right.Level || left.Level == RouteLevel.Ground, "Only two caves or two high places can be joined.");
        Ensure.ThrowIf(left.Direction != 1 || right.Direction != -1, $"The doorways at {left.Floor} and {right.Floor} do not face each other.");
        var (start, end) = (left.Floor, right.Floor);
        var count = end.X - start.X + 1;
        Ensure.GreaterThanOrEqual(count, ShortestRoute);
        if (left.Level == RouteLevel.High)
        {
            Bridge(canvas, start, end, tiles, random, canHavePost);
            return;
        }

        if (CanStep(end.Y - start.Y, count, HighestStep, 3))
        {
            var waves = WorldSeeds.Waves(random, count, 17f);
            var floors = Steps(random, start.Y, end.Y, count, i => float.Lerp(start.Y, end.Y, i / (count - 1f)) + (2.5f * waves[i]), HighestStep, Interval<int>.Create(3, 8));
            Dig(canvas, start.X, floors, Roofs(random, count, 5f, 7f), tiles.Back);
            return;
        }

        // Both floors go straight on to a shaft in the middle.
        var width = Math.Min(count - 4, random.Next(5, 8));
        var shaft = start.X + ((count - width) / 2);
        var (low, high) = (Math.Min(start.Y, end.Y), Math.Max(start.Y, end.Y));
        canvas.Hollow(start.X, start.Y, shaft - 1, start.Y + LowestRoof, tiles.Back);
        canvas.Hollow(shaft + width, end.Y, end.X, end.Y + LowestRoof, tiles.Back);
        canvas.Hollow(shaft, low, shaft + width - 1, high + LowestRoof, tiles.Back);
        PlankSteps(canvas, shaft, shaft + width - 1, low, high, tiles.Ground, random.Next(2) == 0);
        canvas.Planks(shaft, shaft + width - 1, high - 1, tiles.Ground);
    }

    /// <summary>Planks from one floor to another, as level as the distance allows and with some slack in the middle.</summary>
    private static void Bridge(WorldCanvas canvas, Vector2i start, Vector2i end, ZoneTiles tiles, Random random, Func<int, bool>? canHavePost)
    {
        var (count, rise) = (end.X - start.X + 1, end.Y - start.Y);
        foreach (var (step, run) in new[] { (1, Interval<int>.Create(4, 9)), (2, Interval<int>.Create(3, 7)), (HighestStep, Interval<int>.Create(3, 5)), (2, Interval<int>.Create(2, 3)) })
        {
            if (CanStep(rise, count, step, run.Min))
            {
                var slack = Math.Min(3f, count / 14f);
                Planks(canvas, start.X, Steps(random, start.Y, end.Y, count, i => float.Lerp(start.Y, end.Y, i / (count - 1f)) - (slack * MathF.Sin(MathF.PI * i / count)), step, run), tiles, canHavePost);
                return;
            }
        }

        // Too steep: both ends go straight on to a scaffold in the middle.
        var width = Math.Min(count - 4, random.Next(5, 8));
        var scaffold = start.X + ((count - width) / 2);
        var (low, high) = (Math.Min(start.Y, end.Y), Math.Max(start.Y, end.Y));
        Planks(canvas, start.X, [.. Enumerable.Repeat(start.Y, scaffold - start.X)], tiles, canHavePost);
        Planks(canvas, scaffold + width, [.. Enumerable.Repeat(end.Y, end.X - scaffold - width + 1)], tiles, canHavePost);
        PlankSteps(canvas, scaffold, scaffold + width - 1, low, high, tiles.Ground, random.Next(2) == 0);
        canvas.Planks(scaffold, scaffold + width - 1, low - 1, tiles.Ground);
        canvas.Planks(scaffold, scaffold + width - 1, high - 1, tiles.Ground);
        foreach (var x in new[] { scaffold, scaffold + width - 1 })
        {
            canvas.Rock(x, high - 1, x, high - 1, tiles.Wall);
            canvas.Post(x, high - 2, tiles.Back);
        }
    }

    /// <summary>
    /// Lays planks under a floor that is given column by column, on posts that reach down to whatever is below. What is at the ends
    /// carries them there, and a post would stand right beside its wall.
    /// </summary>
    public static void Planks(WorldCanvas canvas, int left, ReadOnlySpan<int> floors, ZoneTiles tiles, Func<int, bool>? canHavePost = null)
    {
        for (var i = 0; i < floors.Length; i++)
        {
            var (x, row) = (left + i, floors[i] - 1);
            if (canvas.Kind(x, row).IsSolid())
            {
                continue;
            }

            if (x % PostGap != 0 || i < PostClearance || i >= floors.Length - PostClearance || canHavePost?.Invoke(x) == false)
            {
                canvas.Planks(x, x, row, tiles.Ground);
                continue;
            }

            canvas.Rock(x, row, x, row, tiles.Wall);
            canvas.Post(x, row - 1, tiles.Back);
        }
    }

    /// <summary>Whether a floor can rise or fall by so much over some columns.</summary>
    public static bool CanStep(int rise, int count, int highestStep, int shortestRun) => Math.Abs(rise) <= highestStep * ((count / shortestRun) - 1);

    /// <summary>
    /// The rows of a floor, column by column, from one row to another. It follows the wanted height as well as its steps allow,
    /// and stays level for a run of columns after each of them.
    /// </summary>
    public static int[] Steps(Random random, int from, int to, int count, Func<int, float> wanted, int highestStep, Interval<int> run)
    {
        Ensure.ThrowIfNot(CanStep(to - from, count, highestStep, run.Min), $"A floor cannot get from row {from} to {to} in {count} columns.");
        var rows = new int[count];
        var (row, column) = (from, 0);
        while (true)
        {
            var next = column + random.Next(run.Min, run.Max + 1);
            // As late as this, the next step must leave enough columns for the others.
            while (next > column + run.Min && (next > count - run.Min || !CanStep(Math.Max(0, Math.Abs(to - row) - highestStep), count - next, highestStep, run.Min)))
            {
                next--;
            }

            if (next > count - run.Min)
            {
                Array.Fill(rows, row, column, count - column);
                return rows;
            }

            Array.Fill(rows, row, column, next - column);
            var slack = highestStep * (((count - next) / run.Min) - 1);
            var step = Math.Clamp((int)MathF.Round(wanted(next)) - row, -highestStep, highestStep);
            row += Math.Clamp(step, to - row - slack, to - row + slack);
            column = next;
        }
    }

    /// <summary>Roof heights above the floor that drift between two values.</summary>
    public static int[] Roofs(Random random, int count, float lowest, float highest)
    {
        var (slow, fast) = (WorldSeeds.Waves(random, count, 9f), WorldSeeds.Waves(random, count, 2.5f));
        return [.. slow.Zip(fast, (a, b) => (int)MathF.Round(float.Lerp(lowest, highest, Realf.Clamp01(0.5f + (0.6f * a) + (0.25f * b)))))];
    }

    /// <summary>Digs a passage with a floor row and a roof height for each column. Before a step up the roof rises in time.</summary>
    public static void Dig(WorldCanvas canvas, int left, ReadOnlySpan<int> floors, ReadOnlySpan<int> heights, byte? backWall)
    {
        for (var i = 0; i < floors.Length; i++)
        {
            canvas.Hollow(left + i, floors[i], left + i, RoofAt(floors, heights, i) - 1, backWall);
        }
    }

    /// <summary>The first row of rock above a passage.</summary>
    public static int RoofAt(ReadOnlySpan<int> floors, ReadOnlySpan<int> heights, int column)
    {
        var roof = floors[column] + Math.Max(LowestRoof, heights[column]);
        for (var i = Math.Max(0, column - Headway); i <= Math.Min(floors.Length - 1, column + Headway); i++)
        {
            roof = Math.Max(roof, floors[i] + LowestRoof);
        }

        return roof;
    }

    /// <summary>
    /// Puts planks between two floors of an open space that has a wall behind it, at one side and the other in turn, each at most
    /// three above the last. The upper floor itself is left to the caller.
    /// </summary>
    public static void PlankSteps(WorldCanvas canvas, int left, int right, int low, int high, byte tileset, bool startsLeft)
    {
        foreach (var (i, row) in StepRows(low, high))
        {
            var length = ShortPlanks(left, right);
            var from = (i % 2 == 0) == startsLeft ? left : right - length + 1;
            canvas.Planks(from, from + length - 1, row, tileset);
        }
    }

    /// <summary>
    /// The same under the open sky, where only the wall beside them can carry planks: all of them begin there, a short one and a
    /// long one in turn. The player jumps up through them.
    /// </summary>
    public static void WallSteps(WorldCanvas canvas, int left, int right, int low, int high, byte tileset, bool wallAtLeft)
    {
        foreach (var (i, row) in StepRows(low, high))
        {
            var length = i % 2 == 0 ? ShortPlanks(left, right) : right - left + 1;
            var from = wallAtLeft ? left : right - length + 1;
            canvas.Planks(from, from + length - 1, row, tileset);
        }
    }

    private static int ShortPlanks(int left, int right) => Math.Min(right - left + 1, ((right - left + 1) / 2) + 1);

    /// <summary>The rows of the planks between two floors, the lowest first, and the number of each.</summary>
    private static IEnumerable<(int Index, int Row)> StepRows(int low, int high)
    {
        var count = (high - low + HighestStep - 1) / HighestStep;
        return Enumerable.Range(1, Math.Max(0, count - 1)).Select(i => (i - 1, low + ((high - low) * i / count) - 1));
    }
}
