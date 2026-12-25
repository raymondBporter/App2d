using App2d.Core.Geometry.Bounds;
using System.Diagnostics;
using System.Globalization;
using Distribution = App2d.Tests.Geometry.CircleFit2DTests.Distribution;

namespace App2d.Tests.Geometry;

public sealed partial class EllipseFit2DTests
{
    private delegate EllipseFit2D Solver(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? stats);
    private static readonly (string Name, Solver Solve)[] Methods =
    [
        ("Active", EllipseFit2D.MinimumArea),
        ("Algebraic", EllipseFit2D.MinimumAreaAlgebraic),
        ("Sector", EllipseFit2D.MinimumAreaSector),
        ("SectorW8", EllipseFit2D.MinimumAreaSectorWhitened),
        ("SectorW16", EllipseFit2D.MinimumAreaSector16),
        ("Pruned", EllipseFit2D.MinimumAreaPruned),
        ("Sampled", EllipseFit2D.MinimumAreaSampled),
        ("Mtf", EllipseFit2D.MinimumAreaMtf),
        ("DualDrn", (p, s) => EllipseFit2D.MinimumAreaDualNewton(p, diagnostics: s)),
        ("Implicit", EllipseFit2D.MinimumAreaImplicit),
        ("Exhaustive", EllipseFit2D.MinimumAreaExhaustive),
        ("Dual", (p, s) => EllipseFit2D.MinimumAreaDual(p, diagnostics: s)),
        ("Circle", (p, s) => EllipseFit2D.MinimumAreaCircle(p, diagnostics: s)),
        ("Barrier", (p, s) => EllipseFit2D.MinimumAreaBarrier(p, diagnostics: s)),
        ("Uniform", (p, s) => EllipseFit2D.FromCovariance(p, diagnostics: s))
    ];

    private static Vector2f[] Known(int contacts, int count, int seed)
    {
        // All points are in the radius-five disk. The known boundary weights
        // have zero mean and covariance 12.5 I. This shear has determinant five.
        Vector2f[] boundary = contacts == 4
            ? [new(5, 0), new(-5, 0), new(0, 5), new(0, -5)]
            : [new(5, 0), new(3, 4), new(-3, 4), new(-3, -4), new(3, -4)];
        var random = new Random(seed);
        var points = new Vector2f[count];
        for (var i = 0; i < points.Length; i++)
        {
            var p = i < contacts ? boundary[i] : new Vector2f(random.Next(-3, 4), random.Next(-3, 4));
            points[i] = new(17 + 3 * p.X + p.Y, -8 + p.X + 2 * p.Y);
        }
        random.Shuffle(points.AsSpan());
        return points;
    }

    [Fact]
    public void IndependentBoundsBracketKnownAreasForEverySolver()
    {
        Vector2f[] triangle = [new(-3, 0), new(3, 0), new(0, 6), new(0, 2), new(-1, 1)];
        foreach (var (points, area) in new[] { (triangle, 8 * Math.Sqrt(3) * Math.PI),
            (Known(4, 12, 128), 125 * Math.PI), (Known(5, 12, 336), 125 * Math.PI) })
        {
            foreach (var (name, solve) in Methods)
            {
                var stats = new EllipseFitDiagnostics2D();
                var fit = solve(points, stats);
                var proof = EllipseFitCertificate2D.Verify(points, fit);
                Assert.InRange(area, proof.LowerArea, proof.UpperArea);
                Assert.InRange(proof.RadiusScale, 1, 1 + 1e-12);
                Assert.Equal(proof.LowerArea, EllipseFitCertificate2D.Verify(points, fit, proof.Weights.Span).LowerArea);
                if (name == "Implicit") Assert.InRange(stats.CubicSolves, 0, 1);
                if (name == "Circle") Assert.True(stats.CircleCalls > 0);
                if (name == "Uniform") continue;
                var tolerance = name switch { "Circle" => 2e-5, "Dual" => 2e-6, "Barrier" => 1e-7, "DualDrn" => 1e-9, _ => 2e-11 };
                Assert.True(proof.RelativeGap <= tolerance, $"{name} gap {proof.RelativeGap:R}, area {fit.Area:R}, expected {area:R}");
            }
        }
    }

    [Fact]
    public void ConservativeCheckDetectsUndersizingAndUsesTheSuppliedWeights()
    {
        Vector2f[] points = [new(5, 0), new(3, 4), new(-3, 4), new(-3, -4), new(3, -4), new(0, 0)];
        var fit = new EllipseFit2D(default, new(4, 4), Vector2d.UnitX, 1000);
        var proof = EllipseFitCertificate2D.Verify(points, fit, [42, 20, 55, 55, 20, 0]);
        Assert.InRange(proof.RadiusScale, 1.25, 1.25 + 1e-13);
        Assert.InRange(25 * Math.PI, proof.LowerArea, proof.UpperArea);
        Assert.InRange(proof.RelativeGap, 0, 1e-13);
        Assert.ThrowsAny<ArgumentException>(() => EllipseFitCertificate2D.Verify(points, fit, [1, 1, 1, 1, -1, 0]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFitCertificate2D.Verify(points, default));
    }

    [Fact]
    public void WitnessArithmeticCoversTheFloatExponentRange()
    {
        foreach (var r in new[] { float.Epsilon, 1e-20f, 1e20f, float.MaxValue })
        {
            Vector2f[] points = [new(r, 0), new(-r, 0), new(0, r), new(0, -r)];
            var fit = EllipseFit2D.MinimumArea(points);
            var proof = EllipseFitCertificate2D.Verify(points, fit, [double.MaxValue, double.MaxValue, double.MaxValue, double.MaxValue]);
            Assert.InRange(Math.PI * r * r, proof.LowerArea, proof.UpperArea);
            Assert.InRange(proof.RelativeGap, 0, 1e-13);
        }
    }

    [Fact]
    public void ExactSearchesMatchFullEnumeration()
    {
        foreach (var distribution in Enum.GetValues<Distribution>())
        {
            for (var seed = 0; seed < 12; seed++)
            {
                var points = CircleFit2DTests.Generate(distribution, 10, 821 + seed);
                var stats = new EllipseFitDiagnostics2D();
                var exact = EllipseFit2D.MinimumAreaExhaustive(points, stats);
                Assert.Equal(120 + 210 + 252, stats.Candidates);
                var implicitFit = EllipseFit2D.MinimumAreaImplicit(points, stats);
                Assert.InRange(stats.CubicSolves, 0, 1);
                var active = EllipseFit2D.MinimumArea(points);
                var algebraic = EllipseFit2D.MinimumAreaAlgebraic(points);
                var sector = EllipseFit2D.MinimumAreaSector(points);
                var sampled = EllipseFit2D.MinimumAreaSampled(points);
                var mtf = EllipseFit2D.MinimumAreaMtf(points);
                var dualDrn = EllipseFit2D.MinimumAreaDualNewton(points);
                Assert.InRange(Math.Abs(implicitFit.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(active.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(algebraic.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(sector.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(sampled.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(mtf.Area / exact.Area - 1), 0, 1e-9);
                Assert.InRange(Math.Abs(dualDrn.Area / exact.Area - 1), 0, 1e-9);
                var proof = EllipseFitCertificate2D.Verify(points, exact);
                Assert.InRange(proof.RelativeGap, 0, 1e-8);
            }
        }
    }

    [Fact]
    public void SparseExtremesAmongDenseClusters()
    {
        var points = CircleFit2DTests.Generate(Distribution.Clusters, 10000, 10090007);
        var barrier = EllipseFit2D.MinimumAreaBarrier(points);
        var dual = EllipseFit2D.MinimumAreaDual(points);
        var known = EllipseFit2D.MinimumAreaDual(Known(5, 10000, 10090007));
        Assert.InRange(EllipseFitCertificate2D.Verify(points, barrier).RelativeGap, 0, 1e-7);
        Assert.InRange(dual.RelativeGap, 0, 1e-3);
        Assert.InRange(known.RelativeGap, 0, 1e-7);
    }

    [Fact]
    public void IterativeSearchesPreserveInputsAndEncloseOnShortBudgets()
    {
        var points = CircleFit2DTests.Generate(Distribution.Clusters, 128, 55);
        var original = points.ToArray();
        var reference = EllipseFit2D.MinimumArea(points);
        foreach (var fit in new[] { EllipseFit2D.MinimumAreaDual(points, maxIterations: 1),
            EllipseFit2D.MinimumAreaCircle(points, refinements: 2), EllipseFit2D.MinimumAreaBarrier(points, 0.1) })
        {
            var proof = EllipseFitCertificate2D.Verify(points, fit);
            Assert.InRange(reference.Area, proof.LowerArea * (1 - 1e-12), proof.UpperArea * (1 + 1e-12));
            Assert.All(points, p => Assert.InRange(DistanceSquared(fit, p), 0, 1 + 1e-12));
        }
        Assert.Equal(original, points);
        foreach (var (_, solve) in Methods)
        {
            Vector2f[] segment = [new(2, 3), new(4, 6), new(0, 0)];
            Assert.Equal(0, EllipseFitCertificate2D.Verify(segment, solve(segment, null)).UpperArea);
            Assert.ThrowsAny<ArgumentException>(() => solve([], null));
            Assert.ThrowsAny<ArgumentException>(() => solve([new(float.NaN, 0)], null));
        }
    }

    // Opt in with APP2D_ELLIPSE_CSV. Reuse the circle distributions and rotate
    // the order across rounds. No verification, counters or data generation in timings.
    [Fact]
    public void CompareEllipseFits()
    {
        var path = Environment.GetEnvironmentVariable("APP2D_ELLIPSE_CSV");
        if (string.IsNullOrWhiteSpace(path)) return;
        using var csv = new StreamWriter(path) { AutoFlush = true };
        csv.WriteLine("Shape,Count,Seed,Solver,MedianUs,Bytes,Area,Lower,Upper,Gap,Scale,CertificateUs,Iterations,Scans,PointEvaluations,Candidates,Cubics,CircleCalls,AwaySteps,Avx2");
        foreach (var (_, solve) in Methods)
            for (var i = 0; i < 8; i++) solve(Known(5, 9, i), null);

        foreach (var count in new[] { 5, 10, 16, 128, 1024, 10000 })
        {
            foreach (var shape in new[] { "Known5", "Disk", "Rectangle", "Circumference", "NearLine", "Clusters" })
            {
                var seed = 1009 * count + 7;
                var points = shape == "Known5" ? Known(5, count, seed)
                    : CircleFit2DTests.Generate(Enum.Parse<Distribution>(shape), count, seed);
                var methods = Methods.Where(m => m.Name != "Exhaustive" || count <= 16).ToArray();
                const int rounds = 5;
                var times = methods.Select(_ => new double[rounds]).ToArray();
                var expected = methods.Select(m => m.Solve(points, null)).ToArray();
                for (var round = 0; round < rounds; round++)
                {
                    for (var slot = 0; slot < methods.Length; slot++)
                    {
                        var i = (round + slot) % methods.Length;
                        var (name, solve) = methods[i];
                        var batch = name switch
                        {
                            "Circle" or "Barrier" => 1,
                            "Exhaustive" => count == 5 ? 128 : 1,
                            "Dual" => Math.Clamp(100 / count, 1, 10),
                            _ => Math.Clamp(4096 / count, 1, 256)
                        };
                        var fit = default(EllipseFit2D);
                        var start = Stopwatch.GetTimestamp();
                        for (var j = 0; j < batch; j++) fit = solve(points, null);
                        times[i][round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / batch;
                        Assert.Equal(expected[i], fit);
                    }
                }
                for (var i = 0; i < methods.Length; i++)
                {
                    var (name, solve) = methods[i];
                    Array.Sort(times[i]);
                    var median = times[i][rounds / 2];
                    var bytes = Allocations.Least(() => solve(points, null));
                    var stats = new EllipseFitDiagnostics2D();
                    var fit = solve(points, stats);
                    Assert.Equal(expected[i], fit);
                    var start = Stopwatch.GetTimestamp();
                    var proof = EllipseFitCertificate2D.Verify(points, fit);
                    var certificateUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                    if (shape == "Known5") Assert.InRange(125 * Math.PI, proof.LowerArea, proof.UpperArea);
                    Assert.InRange(proof.RadiusScale, 1, 1 + 1e-8);
                    csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"{shape},{count},{seed},{name},{median:F4},{bytes},{fit.Area:R},{proof.LowerArea:R},{proof.UpperArea:R},{proof.RelativeGap:R},{proof.RadiusScale:R},{certificateUs:F3}," +
                        $"{stats.Iterations},{stats.PointScans},{stats.PointEvaluations},{stats.Candidates},{stats.CubicSolves},{stats.CircleCalls},{stats.AwaySteps},{System.Runtime.Intrinsics.X86.Avx2.IsSupported}"));
                }
            }
        }
    }
}
