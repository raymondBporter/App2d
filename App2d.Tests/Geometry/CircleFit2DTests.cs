using App2d.Core.Geometry.Bounds;
using static App2d.Core.Geometry.Bounds.CircleFit2D;

namespace App2d.Tests.Geometry;

public sealed partial class CircleFit2DTests
{
    private delegate CircleFit2D Solver(ReadOnlySpan<Vector2f> points, int seed, CircleFitDiagnostics2D? diagnostics);
    private static readonly Solver[] Solvers =
        [MinimumEnclosingCircle, MinimumEnclosingCircleSampled, MinimumEnclosingCircleWelzl,
            MinimumEnclosingCircleOneRound];

    [Fact]
    public void AllVersionsMatchIndependentSupportSearch()
    {
        CheckAll([new(3, -4)]);
        CheckAll([new(3, -4), new(3, -4), new(3, -4)]);
        CheckAll([new(-3, -6), new(1, 2), new(4, 8), new(1, 2)]);
        CheckAll([new(-2, 0), new(2, 0), new(0, 3)]);
        CheckAll([new(-4, 0), new(4, 0), new(0, 1), new(0, 1e-20f)]);
        CheckAll([new(-3, -4), new(4, 3), new(0, 5), new(3, -4), new(-4, 3)]);
        CheckAll([new(-float.Epsilon, 0), new(float.Epsilon, 0), new(0, 2 * float.Epsilon)]);
        CheckAll([new(-float.MaxValue, 0), new(float.MaxValue, 0), new(0, float.MaxValue)]);
        CheckAll([new(100000000, 100000000), new(100000016, 100000000), new(100000008, 100000024)]);

        var random = new Random(42);
        for (var sample = 0; sample < 32; sample++)
        {
            var points = new Vector2f[9];
            for (var i = 0; i < points.Length; i++)
                points[i] = new(random.Next(-16, 17), random.Next(-16, 17));
            CheckAll(points);
        }
    }

    [Fact]
    public void ActiveSetConvergesAndFallbackHandlesFilteredAndZeroRejectionCases()
    {
        var stats = new CircleFitDiagnostics2D();
        var decoy = Generate(Distribution.DecoyOctagon, 1027, 81);
        var expectedDecoy = BenchmarkReference(decoy);
        Verify(decoy, expectedDecoy, MinimumEnclosingCircle(decoy, 1, stats));
        Assert.Equal(2, stats.ActiveRounds);
        Assert.Equal(10, stats.ActiveCount);
        Assert.False(stats.ActiveFallback);
        Assert.Equal(0, stats.SolverWork.Evaluations);
        Assert.Equal(TimeSpan.Zero, stats.ShuffleTime);
        Assert.Equal(0, stats.AllocatedBytes);

        // Forced fallback on a cloud with many interior points filters before solving.
        Verify(decoy, expectedDecoy, MinimumEnclosingCircleOneRound(decoy, 1, stats));
        Assert.True(stats.ActiveFallback);
        Assert.False(stats.FilterSkipped);
        Assert.Equal(stats.SeedCount, stats.PrefixCount);
        Assert.Equal(decoy.Length, stats.RejectionIterations);
        Assert.True(stats.RejectedCount > 0);

        // Forced fallback on cocircular points skips the wasted filter pass (zero-rejection fallback).
        var circle = Generate(Distribution.Circumference, 1024, 99);
        var expectedCircle = BenchmarkReference(circle);
        Verify(circle, expectedCircle, MinimumEnclosingCircleOneRound(circle, 1, stats));
        Assert.True(stats.ActiveFallback);
        Assert.True(stats.FilterSkipped);
        Assert.True(stats.FullSolverInvoked);
        Assert.Equal(0, stats.RejectionIterations);
        Assert.Equal(0, stats.RejectedCount);
        Assert.Equal(stats.SeedCount, stats.PrefixCount);
    }

    [Fact]
    public void AdversarialEquilateralBasisSplitAcrossQuadrantsConvergesWithoutFallback()
    {
        var stats = new CircleFitDiagnostics2D();
        var random = new Random(2026);

        // 1. Equilateral basis at 10° / 130° / 250° on the unit circle + radius-0.05 filler per octant.
        var sparse = new Vector2f[1024];
        sparse[0] = Polar(1, 10 * Math.PI / 180);
        sparse[1] = Polar(1, 130 * Math.PI / 180);
        sparse[2] = Polar(1, 250 * Math.PI / 180);
        for (var i = 3; i < sparse.Length; i++)
        {
            var octant = (i - 3) % 8;
            var angle = (octant + random.NextDouble()) * (Math.PI / 4);
            var radius = 0.05 * Math.Sqrt(random.NextDouble());
            sparse[i] = Polar(radius, angle);
        }
        random.Shuffle(sparse.AsSpan());
        var expectedSparse = BenchmarkReference(sparse);
        Assert.InRange(Math.Abs(expectedSparse.Radius - 1), 0, 1e-6);
        foreach (var solve in Solvers)
        {
            Verify(sparse, expectedSparse, solve(sparse, 7, stats));
            if (solve is var s && (s == MinimumEnclosingCircle || s == MinimumEnclosingCircleSampled))
                Assert.False(stats.ActiveFallback);
        }

        // 2. Harder decoy version: equilateral basis at 7.5° / 127.5° / 247.5° (all three in different
        // quadrants & octants, each at least 7.5° from every multiple of 45°). Conceal all three behind
        // 8 radius-0.995 cardinal/diagonal decoys (cos(7.5°) ≈ 0.9914 < 0.995), so none enter the seed.
        var decoy = new Vector2f[1024];
        for (var k = 0; k < 8; k++) decoy[k] = Polar(0.995, k * Math.PI / 4);
        decoy[8] = Polar(1, 7.5 * Math.PI / 180);
        decoy[9] = Polar(1, 127.5 * Math.PI / 180);
        decoy[10] = Polar(1, 247.5 * Math.PI / 180);
        for (var i = 11; i < decoy.Length; i++)
            decoy[i] = Polar(0.05 * Math.Sqrt(random.NextDouble()), Math.Tau * random.NextDouble());
        random.Shuffle(decoy.AsSpan());

        var expectedDecoy = BenchmarkReference(decoy);
        Assert.InRange(Math.Abs(expectedDecoy.Radius - 1), 0, 1e-6);
        Verify(decoy, expectedDecoy, MinimumEnclosingCircle(decoy, 7, stats));
        Assert.Equal(8, stats.SeedCount);
        Assert.InRange(Math.Abs(stats.LowerRadius!.Value - 0.995), 0, 1e-5);
        Assert.False(stats.ActiveFallback);
        Assert.Equal(2, stats.ActiveRounds);
        Assert.Equal(11, stats.ActiveCount);

        Verify(decoy, expectedDecoy, MinimumEnclosingCircleSampled(decoy, 7, stats));
        Assert.False(stats.ActiveFallback);
        Assert.InRange(stats.ActiveRounds, 1, 3);

        static Vector2f Polar(double radius, double angle) =>
            new((float)(radius * Math.Cos(angle)), (float)(radius * Math.Sin(angle)));
    }

    [Fact]
    public void InteriorPairLongerThanAnySupportSideDoesNotFoolSolver()
    {
        // Equilateral triangle of side 1 has circumradius 1 / sqrt(3) ≈ 0.57735 (diameter ≈ 1.1547).
        // Interior pair P, Q at (±0.55, 0) has |PQ| = 1.1 > 1.0, yet both lie strictly inside the circumcircle.
        var circumradius = 1d / Math.Sqrt(3);
        Vector2f[] core =
        [
            new((float)(circumradius * Math.Cos(Math.PI / 2)), (float)(circumradius * Math.Sin(Math.PI / 2))),
            new((float)(circumradius * Math.Cos(Math.PI / 2 + Math.Tau / 3)), (float)(circumradius * Math.Sin(Math.PI / 2 + Math.Tau / 3))),
            new((float)(circumradius * Math.Cos(Math.PI / 2 + 2 * Math.Tau / 3)), (float)(circumradius * Math.Sin(Math.PI / 2 + 2 * Math.Tau / 3))),
            new(-0.55f, 0),
            new(0.55f, 0)
        ];
        Assert.True(Vector2f.Distance(core[3], core[4]) > Vector2f.Distance(core[0], core[1]));
        Assert.True(core[3].Length() < circumradius);
        CheckAll(core);

        // Also embed inside a larger cloud so the AVX2 active-set path runs directly.
        var cloud = new Vector2f[1024];
        core.CopyTo(cloud, 0);
        var random = new Random(77);
        for (var i = core.Length; i < cloud.Length; i++)
        {
            var r = 0.25 * Math.Sqrt(random.NextDouble());
            var a = Math.Tau * random.NextDouble();
            cloud[i] = new((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a)));
        }
        random.Shuffle(cloud.AsSpan());
        var expected = Reference(core);
        var stats = new CircleFitDiagnostics2D();
        foreach (var solve in Solvers)
        {
            Verify(cloud, expected, solve(cloud, 3, stats));
            if (solve == MinimumEnclosingCircle || solve == MinimumEnclosingCircleSampled)
                Assert.False(stats.ActiveFallback);
        }
    }

    [Fact]
    public void ScansPreserveOrderAndBoundsAcrossVectorLanesAndStackCutoff()
    {
        var stats = new CircleFitDiagnostics2D();
        for (var n = 252; n <= 263; n++)
        {
            var points = Generate(Distribution.Disk, n, n);
            var original = points.ToArray();
            var reference = BenchmarkReference(points);
            foreach (var solve in Solvers)
            {
                var fit = solve(points, 27, stats);
                Verify(original, reference, fit);
                Assert.Equal(fit, solve(points, 27, null));
                Assert.Equal(original, points);
            }
            foreach (var i in new[] { 0, 1, 2, 3, 7, 8, 9, n / 2, n - 2, n - 1 })
            {
                points[i] = new(float.NaN, 0);
                Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircle(points));
                Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircleSampled(points));
                Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircleWelzl(points));
                points[i] = new(0, float.NegativeInfinity);
                Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircle(points));
                Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircleSampled(points));
                points[i] = original[i];
            }
        }

        // Also verify sampled-seed catches non-finite values at un-sampled indices above 256.
        var large = Generate(Distribution.Disk, 519, 519);
        var saved = large[3];
        large[3] = new(float.NaN, 0);
        Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircleSampled(large));
        large[3] = saved;
        saved = large[^2];
        large[^2] = new(0, float.PositiveInfinity);
        Assert.ThrowsAny<ArgumentException>(() => MinimumEnclosingCircleSampled(large));
        large[^2] = saved;
        Verify(large, BenchmarkReference(large), MinimumEnclosingCircleSampled(large));
    }

    [Fact]
    public void SuccessfulSeedSkipsMainSolver()
    {
        var points = Generate(Distribution.NearLine, 64, 123);
        var expected = BenchmarkReference(points);
        foreach (var solve in new Solver[] { MinimumEnclosingCircle, MinimumEnclosingCircleSampled })
        {
            var stats = new CircleFitDiagnostics2D();
            Verify(points, expected, solve(points, 1, stats));
            Assert.True(stats.SeedOptimal);
            Assert.False(stats.FullSolverInvoked);
            Assert.Equal(0, stats.SolverWork.Evaluations);
            Assert.Equal(0, stats.RejectionIterations);
            Assert.Equal(0, stats.AllocatedBytes);
        }
    }

    [Fact]
    public void RuntimeShapeRoundingIsSeparateAndCannotMaskAMissedPoint()
    {
        Vector2f[] points = [new(1, 0), new(MathF.BitIncrement(1), 0)];
        var fit = MinimumEnclosingCircle(points);
        Verify(points, Reference(points), fit);
        var circle = fit.ToCircle(points, out var adjustment);
        Assert.Equal(fit.Radius, adjustment);
        foreach (var point in points)
            Assert.True((circle.Center.ToVector2d() - point.ToVector2d()).LengthSquared() <= (double)circle.Radius * circle.Radius);
        Assert.Throws<ArithmeticException>(() => fit.ToCircle([new(2, 0)], out _));
    }

    [Fact]
    public void RejectsInvalidInput()
    {
        foreach (var solve in Solvers)
        {
            Assert.ThrowsAny<ArgumentException>(() => solve([], 0, null));
            Assert.ThrowsAny<ArgumentException>(() => solve([default, new(float.NaN, 0)], 0, null));
            Assert.ThrowsAny<ArgumentException>(() => solve([new(0, float.PositiveInfinity)], 0, null));
        }
    }

    private static void CheckAll(Vector2f[] points)
    {
        var original = points.ToArray();
        var expected = Reference(points);
        foreach (var solve in Solvers)
        {
            for (var seed = 0; seed < 8; seed++)
            {
                var stats = new CircleFitDiagnostics2D();
                var actual = solve(points, seed, stats);
                Verify(original, expected, actual);
                if (actual.RadiusSquared > 0)
                {
                    var circle = actual.ToCircle(original, out _);
                    foreach (var point in original)
                    {
                        Assert.True(circle.ContainsPoint(point));
                        var distanceSquared = (point.ToVector2d() - circle.Center.ToVector2d()).LengthSquared();
                        Assert.True(distanceSquared <= (double)circle.Radius * circle.Radius);
                    }
                }
                Assert.Equal(0, stats.NumericalFailures);
                Assert.Equal(0, stats.NumericalFallbacks);
                Assert.Equal(actual, solve(points, seed, null));
                Assert.Equal(original, points);
            }
        }
    }

    private static void Verify(Vector2f[] original, CircleFit2D expected, CircleFit2D actual)
    {
        Assert.True(double.IsFinite(actual.Center.X) && double.IsFinite(actual.Center.Y));
        Assert.True(double.IsFinite(actual.RadiusSquared) && actual.RadiusSquared >= 0);
        var roundoff = 2e-16 * expected.Center.Length();
        Assert.InRange(Math.Abs(actual.RadiusSquared - expected.RadiusSquared), 0, 1e-12 * expected.RadiusSquared);
        Assert.InRange((actual.Center - expected.Center).Length(), 0, 1e-12 * expected.Radius + roundoff);
        foreach (var point in original)
            Assert.True((point.ToVector2d() - actual.Center).Length() <= actual.Radius * (1 + 1e-12) + roundoff);
    }

    // Independent small-set oracle. Try every midpoint and intersection of perpendicular
    // bisectors. Score each candidate by its farthest point, with no Welzl or seed decisions.
    private static CircleFit2D Reference(Vector2f[] points)
    {
        var origin = points[0].ToVector2d();
        var best = new CircleFit2D(default, double.PositiveInfinity);
        for (var i = 0; i < points.Length; i++)
        {
            var a = points[i].ToVector2d() - origin;
            for (var j = i; j < points.Length; j++)
            {
                var b = points[j].ToVector2d() - origin;
                var midpoint = (a + b) * 0.5;
                Consider(midpoint);
                var normal = (b - a).PerpCcw;
                for (var k = j + 1; k < points.Length; k++)
                {
                    var c = points[k].ToVector2d() - origin;
                    var denominator = normal.Dot(c - a);
                    if (denominator == 0) continue;
                    var t = ((a + c) * 0.5 - midpoint).Dot(c - a) / denominator;
                    Consider(midpoint + normal * t);
                }
            }
        }
        return best;

        void Consider(Vector2d center)
        {
            var squared = 0d;
            foreach (var point in points)
                squared = Math.Max(squared, (point.ToVector2d() - origin - center).LengthSquared());
            if (squared < best.RadiusSquared) best = new(origin + center, squared);
        }
    }
}
