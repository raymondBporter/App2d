using App2d.Core.Geometry.Bounds;
using System.Diagnostics;
using System.Globalization;

namespace App2d.Tests.Geometry;

public sealed partial class EllipseFit2DTests
{
    private static readonly (string Name, Solver Solve)[] ExactMethods =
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
        ("Implicit", EllipseFit2D.MinimumAreaImplicit)
    ];

    [Fact]
    public void QuadSupportWeightTransitionsThroughZero()
    {
        var random = new Random(401);
        for (var k = 2; k <= 30; k++)
        {
            var eps = Math.ScaleB(1d, -k);
            foreach (var sign in new[] { -1d, 1d })
            {
                var e = sign * eps;
                Vector2f[] points =
                [
                    new(-0.5f, 0f),
                    new(0.5f, 0f),
                    new(0f, (float)(-0.25 - e)),
                    new(0f, (float)(0.75 - e))
                ];
                var exact = EllipseFit2D.MinimumAreaExhaustive(points);
                var expectedSteiner = 2 * Math.PI / (3 * Math.Sqrt(3)) * points[3].Y;

                // Test original order and a couple of shuffles to hit every diagonal pairing.
                for (var perm = 0; perm < 3; perm++)
                {
                    if (perm > 0) random.Shuffle(points.AsSpan());
                    foreach (var (name, solve) in ExactMethods)
                    {
                        var fit = solve(points, null);
                        var proof = EllipseFitCertificate2D.Verify(points, fit);
                        Assert.True(proof.RadiusScale <= 1 + 1e-11,
                            $"{name} k={k} sign={sign}: scale={proof.RadiusScale:R}");
                        Assert.True(proof.RelativeGap <= 1e-9,
                            $"{name} k={k} sign={sign}: gap={proof.RelativeGap:R}");
                        Assert.True(Math.Abs(fit.Area / exact.Area - 1) <= 1e-9,
                            $"{name} k={k} sign={sign}: area={fit.Area:R} vs exhaustive={exact.Area:R}");
                        if (sign < 0 && -points[2].Y < 0.25 * (points[3].Y - points[2].Y))
                        {
                            Assert.True(Math.Abs(fit.Area / expectedSteiner - 1) <= 1e-9,
                                $"{name} k={k} sign={sign}: expected 3-pt Steiner {expectedSteiner:R}, got {fit.Area:R}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void FifthSupportWeightTransitionsThroughZero()
    {
        var random = new Random(402);
        var epsilons = new List<double> { 0d };
        for (var k = 1; k <= 24; k++)
        {
            var eps = Math.ScaleB(1d, -k);
            epsilons.Add(-eps);
            epsilons.Add(eps);
        }

        foreach (var e in epsilons)
        {
            Vector2f[] points =
            [
                new(5f, 0f),
                new(-5f, 0f),
                new(0f, 5f),
                new(0f, -5f),
                new(3f, (float)(4.0 + e))
            ];
            var exact = EllipseFit2D.MinimumAreaExhaustive(points);
            for (var perm = 0; perm < 3; perm++)
            {
                if (perm > 0) random.Shuffle(points.AsSpan());
                foreach (var (name, solve) in ExactMethods)
                {
                    var fit = solve(points, null);
                    var proof = EllipseFitCertificate2D.Verify(points, fit);
                    Assert.True(proof.RadiusScale <= 1 + 1e-11,
                        $"{name} e={e:E3}: scale={proof.RadiusScale:R}");
                    Assert.True(proof.RelativeGap <= 1e-9,
                        $"{name} e={e:E3}: gap={proof.RelativeGap:R}");
                    Assert.True(Math.Abs(fit.Area / exact.Area - 1) <= 1e-9,
                        $"{name} e={e:E3}: area={fit.Area:R} vs exhaustive={exact.Area:R}");
                    if (e <= 0)
                        Assert.InRange(25 * Math.PI, proof.LowerArea, proof.UpperArea);
                }
            }
        }
    }

    [Fact]
    public void PythagoreanTriplesAttackFivePointDenominator()
    {
        var random = new Random(403);
        for (var m = 2; m <= 1024; m *= 2)
        {
            float r = m * m + 1;
            float x = m * m - 1;
            float y = 2 * m;

            // Exact on-circle (w_e = 0) and perturbed outward (forces genuine 5-contact solve with tiny Y/R).
            Vector2f[][] cases =
            [
                [new(r, 0), new(-r, 0), new(0, r), new(0, -r), new(x, y)],
                [new(r, 0), new(-r, 0), new(0, r), new(0, -r), new(x, y + 1)],
                [new(r, 0), new(-r, 0), new(0, r), new(0, -r), new(x + 1, y)]
            ];

            for (var c = 0; c < cases.Length; c++)
            {
                var points = cases[c];
                var exact = EllipseFit2D.MinimumAreaExhaustive(points);
                for (var perm = 0; perm < 3; perm++)
                {
                    if (perm > 0) random.Shuffle(points.AsSpan());
                    foreach (var (name, solve) in ExactMethods)
                    {
                        var fit = solve(points, null);
                        var proof = EllipseFitCertificate2D.Verify(points, fit);
                        Assert.True(proof.RadiusScale <= 1 + 1e-10,
                            $"{name} m={m} case={c}: scale={proof.RadiusScale:R}");
                        Assert.True(proof.RelativeGap <= 1e-8,
                            $"{name} m={m} case={c}: gap={proof.RelativeGap:R}");
                        Assert.True(Math.Abs(fit.Area / exact.Area - 1) <= 1e-8,
                            $"{name} m={m} case={c}: area={fit.Area:R} vs exhaustive={exact.Area:R}");
                        if (c == 0)
                            Assert.InRange(Math.PI * r * r, proof.LowerArea, proof.UpperArea);
                    }
                }
            }
        }
    }

    [Fact]
    public void ExtremeDiagonalIntersectionsAttackRootBracketAndSignPredicate()
    {
        var random = new Random(404);
        for (var k = 1; k <= 20; k++)
        {
            var eps = Math.ScaleB(1d, -k);
            foreach (var (r, s) in new[] { (eps, eps), (eps, 1 - eps) })
            {
                Vector2f[] quad =
                [
                    new((float)-r, 0f),
                    new((float)(1 - r), 0f),
                    new(0f, (float)-s),
                    new(0f, (float)(1 - s))
                ];

                // Also add 2 extra points to force 6-point active updates through the 4-point interval test.
                Vector2f[] six =
                [
                    quad[0], quad[1], quad[2], quad[3],
                    new(0.25f, 0.25f),
                    new((float)(0.5 * (1 - r)), (float)(-0.5 * s))
                ];

                foreach (var cloud in new[] { quad, six })
                {
                    var points = cloud.ToArray();
                    var exact = EllipseFit2D.MinimumAreaExhaustive(points);
                    for (var perm = 0; perm < 2; perm++)
                    {
                        if (perm > 0) random.Shuffle(points.AsSpan());
                        foreach (var (name, solve) in ExactMethods)
                        {
                            EllipseFit2D fit;
                            try
                            {
                                fit = solve(points, null);
                            }
                            catch (Exception ex)
                            {
                                Assert.Fail($"{name} threw {ex.GetType().Name} at k={k} ({r:E2},{s:E2}) n={points.Length} perm={perm}: {ex.Message}");
                                return;
                            }
                            var proof = EllipseFitCertificate2D.Verify(points, fit);
                            Assert.True(proof.RadiusScale <= 1 + 1e-10,
                                $"{name} k={k} ({r:E2},{s:E2}) n={points.Length}: scale={proof.RadiusScale:R}");
                            Assert.True(proof.RelativeGap <= 1e-8,
                                $"{name} k={k} ({r:E2},{s:E2}) n={points.Length}: gap={proof.RelativeGap:R}");
                            Assert.True(Math.Abs(fit.Area / exact.Area - 1) <= 1e-8,
                                $"{name} k={k} ({r:E2},{s:E2}) n={points.Length}: area={fit.Area:R} vs exhaustive={exact.Area:R}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void AffineTransformedFiveSupportEllipsesHoldAcrossEccentricitiesAndShears()
    {
        // Exact integer pentagon on radius-5 circle with rational optimal weights [42, 20, 55, 55, 20] / 192.
        Vector2d[] baseContacts = [new(5, 0), new(3, 4), new(-3, 4), new(-3, -4), new(3, -4)];
        (string Label, double M00, double M01, double M10, double M11, double Tx, double Ty)[] transforms =
        [
            ("ShearDet5", 3, 1, 1, 2, 17, -8),
            ("Stretch1e3", 1000, 0, 0, 1, 0, 0),
            ("Stretch1e5", 100000, 0, 0, 1, 0, 0),
            ("RotatedStretch1e4", 8000, -0.6, 6000, 0.8, 123, -456),
            ("HeavyShear100", 1, 100, 0, 1, -50, 25),
            ("HeavyShear1e4", 1, 10000, 0, 1, 0, 0),
            ("NearSingularShear", 1000, 999, 1, 1, 0, 0),
            ("ReflectedTranslated", -2, 3, 1, 4, 100000, -100000)
        ];

        var random = new Random(405);
        foreach (var (label, m00, m01, m10, m11, tx, ty) in transforms)
        {
            foreach (var count in new[] { 5, 128 })
            {
                var points = new Vector2f[count];
                for (var i = 0; i < count; i++)
                {
                    var p = i < 5
                        ? baseContacts[i]
                        : new Vector2d((random.NextDouble() * 2 - 1) * 3.0, (random.NextDouble() * 2 - 1) * 3.0);
                    points[i] = new((float)(m00 * p.X + m01 * p.Y + tx), (float)(m10 * p.X + m11 * p.Y + ty));
                }
                random.Shuffle(points.AsSpan());

                var reference = EllipseFit2D.MinimumArea(points);
                var refProof = EllipseFitCertificate2D.Verify(points, reference);
                Assert.True(refProof.RelativeGap <= 1e-9,
                    $"Active {label} n={count}: gap={refProof.RelativeGap:R}");

                foreach (var (name, solve) in ExactMethods)
                {
                    var fit = solve(points, null);
                    var proof = EllipseFitCertificate2D.Verify(points, fit);
                    Assert.True(proof.RadiusScale <= 1 + 1e-9,
                        $"{name} {label} n={count}: scale={proof.RadiusScale:R}");
                    Assert.True(proof.RelativeGap <= 1e-8,
                        $"{name} {label} n={count}: gap={proof.RelativeGap:R}");
                    Assert.True(Math.Abs(fit.Area / reference.Area - 1) <= 1e-8,
                        $"{name} {label} n={count}: area={fit.Area:R} vs Active={reference.Area:R}");
                }
            }
        }
    }

    [Fact]
    public void AdversarialCloudDistributionsCertifyForExactSolvers()
    {
        var clouds = new (string Name, Vector2f[] Points)[]
        {
            ("PerturbedCircleShuffled", GeneratePerturbedCircle(512, 1e-4, shuffle: true, seed: 501)),
            ("PerturbedCircleOrdered", GeneratePerturbedCircle(512, 1e-5, shuffle: false, seed: 502)),
            ("SpiralOut", GenerateSpiralOut(512)),
            ("Star5", GenerateStar(512, spikes: 5, seed: 503)),
            ("Star7", GenerateStar(512, spikes: 7, seed: 504)),
            ("LineWithOutliers", GenerateLineWithOutliers(512, seed: 505)),
            ("DecoyRing", GenerateDecoyRing(512, seed: 506))
        };

        foreach (var (cloudName, points) in clouds)
        {
            var reference = EllipseFit2D.MinimumArea(points);
            foreach (var (name, solve) in ExactMethods)
            {
                var fit = solve(points, null);
                var proof = EllipseFitCertificate2D.Verify(points, fit);
                Assert.True(proof.RadiusScale <= 1 + 1e-10,
                    $"{name} on {cloudName}: scale={proof.RadiusScale:R}");
                Assert.True(proof.RelativeGap <= 1e-9,
                    $"{name} on {cloudName}: gap={proof.RelativeGap:R}");
                Assert.True(Math.Abs(fit.Area / reference.Area - 1) <= 1e-9,
                    $"{name} on {cloudName}: area={fit.Area:R} vs Active={reference.Area:R}");
                Allocations.AssertNone(() => solve(points, null));
            }
        }
    }

    [Fact]
    public void JohnWeightsRejectionRadiusNeverRejectsOptimalContacts()
    {
        var clouds = new (string Name, Vector2f[] Points)[]
        {
            ("Disk", CircleFit2DTests.Generate(CircleFit2DTests.Distribution.Disk, 1024, 901)),
            ("Rectangle", CircleFit2DTests.Generate(CircleFit2DTests.Distribution.Rectangle, 1024, 902)),
            ("Clusters", CircleFit2DTests.Generate(CircleFit2DTests.Distribution.Clusters, 1024, 903)),
            ("Circumference", CircleFit2DTests.Generate(CircleFit2DTests.Distribution.Circumference, 1024, 904)),
            ("Star5", GenerateStar(1024, spikes: 5, seed: 905)),
            ("DecoyRing", GenerateDecoyRing(1024, seed: 906)),
            ("SpiralOut", GenerateSpiralOut(1024))
        };

        foreach (var (name, points) in clouds)
        {
            // Seed from a 16-point strided sample (exact MVEE of subset S_k).
            var sample = new Vector2f[16];
            for (var i = 0; i < 16; i++) sample[i] = points[(int)((2L * i + 1) * points.Length / 32)];
            var seedFit = EllipseFit2D.MinimumArea(sample);
            var globalFit = EllipseFit2D.MinimumArea(points);

            // Compute rho = max_p r^2(p) in the seed ellipse's whitened unit disk.
            var rho = 1d;
            foreach (var p in points)
                rho = Math.Max(rho, DistanceSquared(seedFit, p));

            // Proven John-weights kill threshold in unit-disk squared radius: r_kill^2 = q_kill / 2.
            var denom = Math.Sqrt(rho * (rho + 1)) + Math.Sqrt(Math.Max(0, (rho - 1) * (rho + 2)));
            var killSquared = 2.0 / (denom * denom);

            // Every true contact of globalFit (distanceSquared >= 1 - 1e-6) must survive!
            var contacts = 0;
            foreach (var p in points)
            {
                if (DistanceSquared(globalFit, p) < 1 - 1e-6) continue;
                contacts++;
                var seedDistSq = DistanceSquared(seedFit, p);
                Assert.True(seedDistSq >= killSquared * (1 - 1e-9),
                    $"{name}: true contact rejected! seedDistSq={seedDistSq:R} < killSq={killSquared:R} (rho={rho:R})");
            }
            Assert.True(contacts >= 3, $"{name}: expected >= 3 contacts, found {contacts}");
        }
    }

    [Fact]
    public void RepeatedTriangleAtLargeCoordinatesHasZeroExtraUpdatesAndTightCertificate()
    {
        // Triangle of width 16 and height 24 at ~1e8; exact Steiner area = 4*pi/(3*sqrt(3)) * (16*24/2).
        Vector2f[] triangle =
        [
            new(100_000_000f, 100_000_000f),
            new(100_000_016f, 100_000_000f),
            new(100_000_008f, 100_000_024f)
        ];
        var points = new Vector2f[300];
        for (var i = 0; i < points.Length; i++) points[i] = triangle[i % 3];
        var exactArea = 4 * Math.PI / (3 * Math.Sqrt(3)) * (16 * 24 / 2.0);

        foreach (var (name, solve) in ExactMethods)
        {
            var stats = new EllipseFitDiagnostics2D();
            var fit = solve(points, stats);
            var proof = EllipseFitCertificate2D.Verify(points, fit);
            Assert.True(stats.Iterations == 0, $"{name}: expected 0 updates, got {stats.Iterations}");
            Assert.True(fit.LowerAreaEstimate <= exactArea * (1 + 1e-13),
                $"{name}: LowerAreaEstimate {fit.LowerAreaEstimate:R} exceeded exact {exactArea:R}");
            Assert.True(proof.RelativeGap <= 1e-11,
                $"{name}: certified gap {proof.RelativeGap:R}");
            Assert.InRange(exactArea, proof.LowerArea, proof.UpperArea);
        }
    }

    internal static Vector2f[] GeneratePerturbedCircle(int count, double amplitude, bool shuffle, int seed)
    {
        var random = new Random(seed);
        var points = new Vector2f[count];
        for (var i = 0; i < count; i++)
        {
            var angle = i * Math.Tau / count;
            var r = 1.0 + amplitude * (random.NextDouble() * 2 - 1);
            var (sin, cos) = Math.SinCos(angle);
            points[i] = new((float)(r * cos), (float)(r * sin));
        }
        if (shuffle) random.Shuffle(points.AsSpan());
        return points;
    }

    internal static Vector2f[] GenerateSpiralOut(int count)
    {
        var points = new Vector2f[count];
        for (var i = 0; i < count; i++)
        {
            var t = (i + 1.0) / count;
            var angle = 12 * Math.Tau * t;
            var (sin, cos) = Math.SinCos(angle);
            points[i] = new((float)(t * cos), (float)(t * sin));
        }
        return points;
    }

    internal static Vector2f[] GenerateStar(int count, int spikes, int seed)
    {
        var random = new Random(seed);
        var points = new Vector2f[count];
        for (var i = 0; i < count; i++)
        {
            var angle = i * Math.Tau / count;
            var wave = 0.5 + 0.5 * Math.Cos(spikes * angle);
            var r = 0.15 + 0.85 * Math.Pow(wave, 4) * (1.0 + 0.03 * Math.Sin(angle * 1.7 + 0.4));
            var (sin, cos) = Math.SinCos(angle);
            points[i] = new((float)(r * cos), (float)(r * sin));
        }
        random.Shuffle(points.AsSpan());
        return points;
    }

    internal static Vector2f[] GenerateLineWithOutliers(int count, int seed)
    {
        var random = new Random(seed);
        var points = new Vector2f[count];
        var angle = 0.61;
        var (sin, cos) = Math.SinCos(angle);
        for (var i = 0; i < count; i++)
        {
            var along = random.NextDouble() * 20 - 10;
            var perp = i switch
            {
                0 => 0.35,
                1 => -0.28,
                2 => 0.04,
                3 => -0.02,
                _ => (random.NextDouble() * 2 - 1) * 1e-4
            };
            points[i] = new((float)(along * cos - perp * sin), (float)(along * sin + perp * cos));
        }
        random.Shuffle(points.AsSpan());
        return points;
    }

    internal static Vector2f[] GenerateDecoyRing(int count, int seed)
    {
        var random = new Random(seed);
        var points = new Vector2f[count];
        // 16 decoys at radius 0.999 aligned with multiples of 22.5 deg (including all 8 cardinal/diagonal extremes).
        for (var i = 0; i < Math.Min(16, count); i++)
        {
            var (sin, cos) = Math.SinCos(i * Math.Tau / 16);
            points[i] = new((float)(0.999 * cos), (float)(0.999 * sin));
        }
        // 5 true contacts at radius 1.0 placed between the decoys.
        double[] trueAngles = [0.19, 1.37, 2.55, 3.82, 5.14];
        for (var i = 0; i < 5 && 16 + i < count; i++)
        {
            var (sin, cos) = Math.SinCos(trueAngles[i]);
            points[16 + i] = new((float)cos, (float)sin);
        }
        for (var i = 21; i < count; i++)
        {
            var r = 0.6 * Math.Sqrt(random.NextDouble());
            var (sin, cos) = Math.SinCos(random.NextDouble() * Math.Tau);
            points[i] = new((float)(r * cos), (float)(r * sin));
        }
        random.Shuffle(points.AsSpan());
        return points;
    }

    // Opt in with APP2D_ELLIPSE_ADV_CSV to benchmark all fast exact/SOTA solvers on adversarial clouds.
    [Fact]
    public void CompareAdversarialEllipseFits()
    {
        var path = Environment.GetEnvironmentVariable("APP2D_ELLIPSE_ADV_CSV");
        if (string.IsNullOrWhiteSpace(path)) return;
        using var csv = new StreamWriter(path) { AutoFlush = true };
        csv.WriteLine("Shape,Count,Solver,MedianUs,Bytes,Area,Gap,Scale,Iterations,Scans,PointEvaluations,Candidates,Cubics,AwaySteps");

        (string Name, Solver Solve)[] solvers = [.. ExactMethods, ("Uniform", (p, s) => EllipseFit2D.FromCovariance(p, diagnostics: s))];
        foreach (var (_, solve) in solvers)
            for (var i = 0; i < 8; i++) solve(Known(5, 9, i), null);

        foreach (var count in new[] { 16, 128, 1024, 10000 })
        {
            var clouds = new (string Name, Vector2f[] Points)[]
            {
                ("PerturbedCircle", GeneratePerturbedCircle(count, 1e-4, shuffle: true, seed: 700 + count)),
                ("PerturbedOrdered", GeneratePerturbedCircle(count, 1e-5, shuffle: false, seed: 800 + count)),
                ("SpiralOut", GenerateSpiralOut(count)),
                ("Star5", GenerateStar(count, spikes: 5, seed: 900 + count)),
                ("LineWithOutliers", GenerateLineWithOutliers(count, seed: 1000 + count)),
                ("DecoyRing", GenerateDecoyRing(count, seed: 1100 + count))
            };

            foreach (var (shape, points) in clouds)
            {
                const int rounds = 5;
                var times = solvers.Select(_ => new double[rounds]).ToArray();
                var ok = new bool[solvers.Length];
                var expected = new EllipseFit2D[solvers.Length];
                for (var i = 0; i < solvers.Length; i++)
                {
                    try
                    {
                        expected[i] = solvers[i].Solve(points, null);
                        ok[i] = true;
                    }
                    catch (ArithmeticException)
                    {
                        ok[i] = false;
                    }
                }
                for (var round = 0; round < rounds; round++)
                {
                    for (var slot = 0; slot < solvers.Length; slot++)
                    {
                        var i = (round + slot) % solvers.Length;
                        if (!ok[i]) continue;
                        var (_, solve) = solvers[i];
                        var batch = Math.Clamp(4096 / count, 1, 256);
                        var fit = default(EllipseFit2D);
                        var start = Stopwatch.GetTimestamp();
                        for (var j = 0; j < batch; j++) fit = solve(points, null);
                        times[i][round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / batch;
                        Assert.Equal(expected[i], fit);
                    }
                }
                for (var i = 0; i < solvers.Length; i++)
                {
                    var (name, solve) = solvers[i];
                    if (!ok[i])
                    {
                        csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
                            $"{shape},{count},{name},FAILED,0,0,0,0,0,0,0,0,0,0"));
                        continue;
                    }
                    Array.Sort(times[i]);
                    var median = times[i][rounds / 2];
                    var bytes = Allocations.Least(() => solve(points, null));
                    var stats = new EllipseFitDiagnostics2D();
                    var fit = solve(points, stats);
                    var proof = EllipseFitCertificate2D.Verify(points, fit);
                    Assert.InRange(proof.RadiusScale, 1, 1 + 1e-8);
                    csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"{shape},{count},{name},{median:F4},{bytes},{fit.Area:R},{proof.RelativeGap:R},{proof.RadiusScale:R}," +
                        $"{stats.Iterations},{stats.PointScans},{stats.PointEvaluations},{stats.Candidates},{stats.CubicSolves},{stats.AwaySteps}"));
                }
            }
        }
    }
}
