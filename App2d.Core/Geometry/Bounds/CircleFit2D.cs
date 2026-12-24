using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using System.Buffers;
using System.Diagnostics;

namespace App2d.Core.Geometry.Bounds;

/// <summary>
/// Minimum disk of one or more finite points. The input is never reordered.
/// A zero radius represents coincident points. Omit diagnostics for timing runs.
/// </summary>
public readonly partial record struct CircleFit2D(Vector2d Center, double RadiusSquared)
{
    private const double MachineEpsilon = 2.2204460492503131e-16;
    // Scale squared-distance tests with the disk, even for subnormal float inputs.
    private const double Tolerance = 64 * MachineEpsilon;
    private const int SmallInputCutoff = 16;

    public double Radius => Math.Sqrt(RadiusSquared);

    /// <summary>Converts a positive-radius fit to a runtime shape. Reports float storage error separately.</summary>
    public Circle2D ToCircle(ReadOnlySpan<Vector2f> points, out double radiusAdjustment)
    {
        Ensure.ThrowIfTooShort(points, 1);
        var center = Center.ToVector2f();
        var stored = center.ToVector2d();
        var maxSquared = 0d;
        var maxFloatSquared = 0f;
        foreach (var point in points)
        {
            var p = point.ToVector2d();
            // Account for rounding when the relative center was added to a large origin.
            var delta = p - Center;
            const double error = 2 * MachineEpsilon;
            var dx = Math.Max(0, Math.Abs(delta.X) - error * Math.Abs(Center.X));
            var dy = Math.Max(0, Math.Abs(delta.Y) - error * Math.Abs(Center.Y));
            if (!Inside(dx * dx + dy * dy, RadiusSquared))
                throw new ArithmeticException("The original fit does not enclose the supplied points.");

            maxSquared = Math.Max(maxSquared, (p - stored).LengthSquared());
            maxFloatSquared = Math.Max(maxFloatSquared, Vector2f.DistanceSquared(point, center));
        }

        var radius = (float)Math.Sqrt(maxSquared);
        if ((double)radius * radius < maxSquared)
            radius = MathF.BitIncrement(radius);
        // Circle2D.ContainsPoint rounds both the distance and radius squared to float.
        if (radius * radius < maxFloatSquared)
        {
            radius = MathF.Sqrt(Math.Min(float.MaxValue, maxFloatSquared));
            if (radius * radius < maxFloatSquared) radius = MathF.BitIncrement(radius);
        }
        radiusAdjustment = radius - Radius;
        return Circle2D.Create(radius, center);
    }

    /// <summary>
    /// Combined exact solver: closed-form for up to 3 points, stack Welzl for small inputs,
    /// and AVX2 directional seed + 4-quadrant active set for larger clouds.
    /// </summary>
    public static CircleFit2D MinimumEnclosingCircle(ReadOnlySpan<Vector2f> points, int seed = 0,
        CircleFitDiagnostics2D? diagnostics = null) => Fit(points, seed, Method.Combined, diagnostics);

    /// <summary>
    /// Order-independent active-set variant: seeds from 256 evenly spaced points and validates
    /// finiteness in round one, avoiding full-pass extrema stalls on ordered spirals and large CCW hulls.
    /// </summary>
    public static CircleFit2D MinimumEnclosingCircleSampled(ReadOnlySpan<Vector2f> points, int seed = 0,
        CircleFitDiagnostics2D? diagnostics = null) => Fit(points, seed, Method.Sampled, diagnostics);

    /// <summary>Conventional randomized Welzl baseline with containment-first perpendicular bisector updates.</summary>
    public static CircleFit2D MinimumEnclosingCircleWelzl(ReadOnlySpan<Vector2f> points, int seed = 0,
        CircleFitDiagnostics2D? diagnostics = null) => Fit(points, seed, Method.Welzl, diagnostics);

    // Test hook to exercise the active-set fallback and sample-gated zero-rejection path.
    internal static CircleFit2D MinimumEnclosingCircleOneRound(ReadOnlySpan<Vector2f> points, int seed,
        CircleFitDiagnostics2D? diagnostics) => Fit(points, seed, Method.OneRound, diagnostics);

    private enum Method { Combined, Sampled, Welzl, OneRound }

    private static CircleFit2D Fit(ReadOnlySpan<Vector2f> points, int seed, Method method, CircleFitDiagnostics2D? stats)
    {
        stats?.Begin();
        try
        {
            Ensure.ThrowIfTooShort(points, 1);
            Disk disk;
            if (points.Length <= 3)
            {
                foreach (var point in points) Ensure.Finite(point, nameof(points));
                disk = Direct(points, stats?.SolverWork);
            }
            else if (method == Method.Welzl || (method != Method.OneRound && points.Length <= SmallInputCutoff))
            {
                disk = SolveWork(points, seed, default, default, null, stats);
            }
            else
            {
                disk = SolveActive(points, seed, method, stats);
            }
            return new(disk.Origin + disk.Offset, disk.RadiusSquared);
        }
        catch (ArithmeticException)
        {
            if (stats != null) stats.NumericalFailures++;
            throw;
        }
        finally
        {
            stats?.End();
        }
    }

    // Keep the center relative to a boundary point until the final return. Adding a small
    // offset to a large world coordinate prematurely can change a boundary test.
    private readonly record struct Disk(Vector2d Origin, Vector2d Offset, double RadiusSquared)
    {
        public double DistanceSquared(Vector2d p) => (p - Origin - Offset).LengthSquared();
        public bool Contains(Vector2d p) => Inside(DistanceSquared(p), RadiusSquared);
    }

    private static bool Inside(double distanceSquared, double radiusSquared) =>
        distanceSquared <= radiusSquared * (1 + Tolerance);

    private static Disk Through(Vector2d a, Vector2d offset)
    {
        var squared = offset.LengthSquared();
        if (!double.IsFinite(squared))
            throw new ArithmeticException("Non-finite boundary circle.");
        return new(a, offset, squared);
    }

    private static Disk SolveWork(ReadOnlySpan<Vector2f> input, int seed, ReadOnlySpan<int> indices,
        Disk candidate, double? rejectSquared, CircleFitDiagnostics2D? stats)
    {
        var start = stats != null && rejectSquared.HasValue ? Stopwatch.GetTimestamp() : 0;
        Vector2f[]? rented = null;
        Span<Vector2f> work = input.Length <= 256
            ? stackalloc Vector2f[input.Length]
            : (rented = ArrayPool<Vector2f>.Shared.Rent(input.Length)).AsSpan(0, input.Length);
        try
        {
            if (indices.IsEmpty)
            {
                for (var i = 0; i < input.Length; i++)
                {
                    Ensure.Finite(input[i], nameof(input));
                    work[i] = input[i];
                }
            }
            else
            {
                var count = Gather(input, indices, candidate, rejectSquared, work);
                work = work[..count];
                if (stats != null && rejectSquared.HasValue)
                {
                    stats.RejectionTime = Stopwatch.GetElapsedTime(start);
                    stats.RejectionRadius = Math.Sqrt(rejectSquared.Value);
                    stats.RejectionIterations = input.Length;
                    stats.SurvivorCount = count;
                    stats.RejectedCount = input.Length - count;
                }
            }

            var prefix = indices.Length;
            var counters = stats?.SolverWork;
            if (stats != null)
            {
                stats.FullSolverInvoked = work.Length == input.Length;
                stats.PrefixCount = prefix;
                start = Stopwatch.GetTimestamp();
            }
            Shuffle(work[prefix..], seed);
            if (counters != null)
            {
                counters.ShuffleTime = Stopwatch.GetElapsedTime(start);
                start = Stopwatch.GetTimestamp();
            }
            var disk = prefix == 0 ? new Disk(work[0].ToVector2d(), default, 0) : candidate;
            disk = Incremental(work, Math.Max(1, prefix), disk, counters);
            if (counters != null) counters.SolverTime = Stopwatch.GetElapsedTime(start);
            return disk;
        }
        finally
        {
            if (rented != null) ArrayPool<Vector2f>.Shared.Return(rented);
        }
    }

    private static void Shuffle(Span<Vector2f> points, int seed)
    {
        // SplitMix64 and multiply-high range reduction with rejection of the biased tail.
        ulong state = unchecked((uint)seed);
        for (var i = points.Length - 1; i > 0; i--)
        {
            var bound = (uint)(i + 1);
            ulong product;
            do
            {
                var z = unchecked(state += 0x9E3779B97F4A7C15UL);
                z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
                z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
                product = ((z ^ (z >> 31)) >> 32) * bound;
            }
            while ((uint)product < bound && (uint)product < unchecked(0u - bound) % bound);
            var j = (int)(product >> 32);
            (points[i], points[j]) = (points[j], points[i]);
        }
    }

    private static Disk Incremental(ReadOnlySpan<Vector2f> points, int first, Disk disk, CircleSolverWork2D? work)
    {
        if (work != null) work.OuterIterations += points.Length - first;
        for (var i = first; i < points.Length; i++)
        {
            var a = points[i].ToVector2d();
            if (disk.Contains(a)) continue;
            disk = new(a, default, 0);
            if (work != null)
            {
                work.OuterRebuilds++;
                work.MiddleIterations += i;
            }

            for (var j = 0; j < i; j++)
            {
                var b = points[j].ToVector2d();
                if (disk.Contains(b)) continue;
                if (work != null)
                {
                    work.MiddleRebuilds++;
                    work.InnerIterations += j;
                }

                disk = SolveWithTwoBoundaryPoints(a, b, points[..j], work);
            }
        }
        return disk;
    }

    private static Disk SolveWithTwoBoundaryPoints(Vector2d a, Vector2d b, ReadOnlySpan<Vector2f> preceding,
        CircleSolverWork2D? work)
    {
        var d = b - a;
        var n = d.PerpCcw;
        var disk = Through(a, d * 0.5);
        if (work != null) work.DiameterConstructions++;
        var t = 0d;
        foreach (var point in preceding)
        {
            var p = point.ToVector2d();
            if (disk.Contains(p)) continue;
            var v = p - a;
            var s = 2 * v.Dot(n);
            if (s == 0 || s * t < 0)
                throw new ArithmeticException("Infeasible two-point boundary constraint.");
            t = v.Dot(p - b) / s;
            disk = Through(a, d * 0.5 + n * t);
            if (work != null) work.ParameterUpdates++;
        }
        return disk;
    }

    private static Disk SolveActive(ReadOnlySpan<Vector2f> points, int seed, Method method, CircleFitDiagnostics2D? stats)
    {
        var start = stats == null ? 0 : Stopwatch.GetTimestamp();
        Span<int> indices = stackalloc int[8];
        var validatedAll = true;
        var seedEvaluated = points.Length;
        if (method == Method.Sampled)
        {
            indices = indices[..FindEightExtremesSampled(points, indices, out validatedAll)];
            seedEvaluated = Math.Min(points.Length, 256);
        }
        else
        {
            indices = indices[..FindEightExtremes(points, indices)];
        }
        Span<Vector2f> extremes = stackalloc Vector2f[8];
        for (var i = 0; i < indices.Length; i++) extremes[i] = points[indices[i]];
        var candidate = SolveSubset(extremes[..indices.Length], stats?.SeedWork);
        if (stats != null)
        {
            stats.SeedTime = Stopwatch.GetElapsedTime(start);
            stats.DirectionalEvaluations = 4L * seedEvaluated;
            stats.SeedCount = indices.Length;
            stats.LowerRadius = Math.Sqrt(candidate.RadiusSquared);
        }

        return GrowSubset(points, seed, indices, candidate, stats,
            method == Method.OneRound ? 1 : MaxRounds, validateFirstRound: !validatedAll);
    }

    private static bool ShouldFilter(ReadOnlySpan<Vector2f> points, ReadOnlySpan<int> indices,
        Disk disk, double upperSquared, CircleFitDiagnostics2D? stats)
    {
        var start = stats == null ? 0 : Stopwatch.GetTimestamp();
        var size = Math.Min(points.Length, 256);
        var threshold = RejectionThreshold(CalculateRejectRadiusSquared(disk.RadiusSquared, upperSquared));
        var survivors = 0;
        var nextSeed = 0;
        for (var i = 0; i < size; i++)
        {
            // Midpoint of each equal-width stratum, with no repeated sample indices.
            var index = (int)((2L * i + 1) * points.Length / (2 * size));
            while (nextSeed < indices.Length && indices[nextSeed] < index) nextSeed++;
            var isSeed = nextSeed < indices.Length && indices[nextSeed] == index;
            if (isSeed || disk.DistanceSquared(points[index].ToVector2d()) >= threshold)
                survivors++;
        }

        var filter = survivors * 4 < size * 3;
        if (stats != null)
        {
            stats.SampleTime = Stopwatch.GetElapsedTime(start);
            stats.SampleCount = size;
            stats.SampleSurvivors = survivors;
            stats.FilterSkipped = !filter;
        }
        return filter;
    }

    private static double CalculateRejectRadiusSquared(double lowerSquared, double upperSquared)
    {
        if (!double.IsFinite(upperSquared) || !double.IsFinite(lowerSquared) || upperSquared < lowerSquared)
            throw new ArithmeticException("Invalid seed radius bounds.");
        if (lowerSquared == 0) return 0;
        var shift = Math.Sqrt(Math.Max(0, upperSquared - lowerSquared));
        var radius = lowerSquared / (Math.Sqrt(upperSquared) + shift);
        return radius * radius;
    }

    // The square root of U² - L² can amplify roundoff when the bounds nearly coincide.
    private static double RejectionThreshold(double rejectSquared) =>
        rejectSquared * (1 - 2 * Math.Sqrt(Tolerance));

    private static int Gather(ReadOnlySpan<Vector2f> points, ReadOnlySpan<int> indices,
        Disk disk, double? rejectSquared, Span<Vector2f> work)
    {
        // The complete subset stays in the prefix so every later rebuild sees its constraints.
        var count = indices.Length;
        var threshold = rejectSquared.HasValue ? RejectionThreshold(rejectSquared.Value) : 0;
        var start = 0;
        for (var k = 0; k <= indices.Length; k++)
        {
            var end = k < indices.Length ? indices[k] : points.Length;
            var gap = points[start..end];
            if (rejectSquared.HasValue)
            {
                foreach (var point in gap)
                    if (disk.DistanceSquared(point.ToVector2d()) >= threshold) work[count++] = point;
            }
            else
            {
                gap.CopyTo(work[count..]);
                count += gap.Length;
            }
            if (end == points.Length) break;
            work[k] = points[end];
            start = end + 1;
        }
        return count;
    }
}
