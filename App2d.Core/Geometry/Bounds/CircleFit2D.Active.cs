using System.Diagnostics;

namespace App2d.Core.Geometry.Bounds;

public readonly partial record struct CircleFit2D
{
    private const int MaxRounds = 8;

    private static Disk Circumcircle(Vector2d a, Vector2d u, Vector2d v)
    {
        var denominator = 2 * u.Cross(v);
        if (denominator == 0 || !double.IsFinite(denominator))
            throw new ArithmeticException("Degenerate three-point boundary.");
        return Through(a, (v.LengthSquared() * u - u.LengthSquared() * v).PerpCcw / denominator);
    }

    private static Disk Direct(ReadOnlySpan<Vector2f> points, CircleSolverWork2D? work)
    {
        var a = points[0].ToVector2d();
        if (points.Length == 1) return new(a, default, 0);
        var b = points[1].ToVector2d();
        if (work != null) work.DiameterConstructions++;
        if (points.Length == 2) return Through(a, (b - a) * 0.5);
        var c = points[2].ToVector2d();
        var u = b - a;
        var v = c - a;
        var w = c - b;
        if (u.Dot(v) <= 0) return Through(b, w * 0.5);
        if (u.Dot(w) >= 0) return Through(a, v * 0.5);
        if (v.Dot(w) <= 0) return Through(a, u * 0.5);
        if (work != null)
        {
            work.DiameterConstructions--;
            work.CircumcircleConstructions++;
        }
        return Circumcircle(a, u, v);
    }

    private static Disk SolveSubset(ReadOnlySpan<Vector2f> points, CircleSolverWork2D? work)
    {
        if (work == null)
        {
            if (points.Length <= 3) return Direct(points, null);
            return Incremental(points, 3, Direct(points[..3], null), null);
        }
        var start = Stopwatch.GetTimestamp();
        var disk = points.Length <= 3
            ? Direct(points, work)
            : Incremental(points, 3, Direct(points[..3], work), work);
        work.SolverTime += Stopwatch.GetElapsedTime(start);
        return disk;
    }

    private static Disk GrowSubset(ReadOnlySpan<Vector2f> points, int seed, ReadOnlySpan<int> initial,
        Disk initialDisk, CircleFitDiagnostics2D? stats, int roundLimit, bool validateFirstRound = false)
    {
        Span<int> active = stackalloc int[8 + 4 * MaxRounds];
        Span<Vector2f> subset = stackalloc Vector2f[active.Length];
        Span<int> additions = stackalloc int[4];
        var count = initial.Length;
        initial.CopyTo(active);
        for (var i = 0; i < count; i++) subset[i] = points[active[i]];
        var disk = initialDisk;
        // Any feasible enclosing radius U >= R* certifies the rejection disk around disk's center.
        var bestUpper = double.PositiveInfinity;
        for (var round = 1; round <= roundLimit; round++)
        {
            var start = stats == null ? 0 : Stopwatch.GetTimestamp();
            var found = FindViolators(points, disk, validateFirstRound && round == 1, additions, out var upper);
            if (stats != null)
            {
                stats.ActiveScanTime += Stopwatch.GetElapsedTime(start);
                stats.VerificationTime = stats.ActiveScanTime;
                stats.ActiveRounds = round;
                stats.ActiveCount = count;
                stats.VerificationIterations += points.Length;
                stats.SeedOptimal = round == 1 && found == 0;
            }
            if (found == 0) return disk;
            bestUpper = Math.Min(bestUpper, upper);
            if (round == roundLimit) break;

            var next = count;
            for (var i = 0; i < found; i++)
            {
                var index = additions[i];
                if (active[..next].Contains(index)) break;
                active[next] = index;
                subset[next++] = points[index];
            }
            if (next != count + found)
            {
                // A repeated violation invalidates the latest support. Fall back to the
                // original certified subset and remeasure its upper bound.
                count = initial.Length;
                disk = initialDisk;
                bestUpper = MaxDistanceSquared(points, disk, 0);
                if (stats != null)
                {
                    stats.NumericalFallbacks++;
                    stats.UpperBoundEvaluations = points.Length;
                }
                break;
            }
            var solveStart = stats == null ? 0 : Stopwatch.GetTimestamp();
            disk = Incremental(subset[..next], count, disk, stats?.SeedWork);
            if (stats != null) stats.SeedWork.SolverTime += Stopwatch.GetElapsedTime(solveStart);
            count = next;
        }

        // Guard against a zero-rejection fallback (e.g. cocircular points) by sampling first.
        bestUpper = Math.Max(bestUpper, disk.RadiusSquared);
        active[..count].Sort();
        if (stats != null)
        {
            stats.ActiveFallback = true;
            stats.UpperRadius = Math.Sqrt(bestUpper);
        }
        double? reject = ShouldFilter(points, active[..count], disk, bestUpper, stats)
            ? CalculateRejectRadiusSquared(disk.RadiusSquared, bestUpper)
            : null;
        return SolveWork(points, seed, active[..count], disk, reject, stats);
    }
}
