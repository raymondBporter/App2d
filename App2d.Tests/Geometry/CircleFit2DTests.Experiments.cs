using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using System.Diagnostics;
using System.Globalization;

namespace App2d.Tests.Geometry;

public sealed partial class CircleFit2DTests
{
    internal enum Distribution { Disk, Circumference, Rectangle, NearLine, DecoyOctagon, Clusters, Spiral }

    internal static Vector2f[] Generate(Distribution shape, int count, int seed)
    {
        var random = new Random(seed);
        var points = new Vector2f[count];
        var rotation = Math.Tau * random.NextDouble();
        var (sin, cos) = Math.SinCos(rotation);
        if (shape == Distribution.Spiral)
        {
            // A unique farthest point cannot support a minimum disk. Finish with an
            // antipodal pair between seed directions so the true center is exactly zero.
            var end = (random.Next(8) + 0.5) * Math.PI / 4 + 0.08 * (random.NextDouble() - 0.5);
            var turns = Math.Min(8, Math.Max(0.5, (count - 2) / 16d));
            var previous = 0d;
            for (var i = 0; i < count - 2; i++)
            {
                var t = (i + 1d) / (count - 1);
                points[i] = Polar(t, end + (t - 1) * turns * Math.Tau);
                var squared = points[i].ToVector2d().LengthSquared();
                Assert.True(squared > previous);
                previous = squared;
            }
            points[^2] = Polar(1, end);
            points[^1] = -points[^2];
            Assert.True(points[^2].ToVector2d().LengthSquared() > previous);
            return points;
        }

        var outliers = Math.Max(1, count / 100);
        for (var i = 0; i < count; i++)
        {
            points[i] = shape switch
            {
                Distribution.Disk => InDisk(1),
                Distribution.Circumference => Polar(1, Math.Tau * random.NextDouble()),
                Distribution.Rectangle => InBox(1d / 3),
                Distribution.NearLine => InBox(1e-5),
                Distribution.DecoyOctagon when i < 8 => Polar(1, i * Math.PI / 4),
                // The longer antipodal pair lies between directions. Its projections
                // peak at 1.04 * cos(pi/8) < 1, so neither point enters the seed.
                Distribution.DecoyOctagon when i < 10 => Polar(1.04, Math.PI / 8 + (i - 8) * Math.PI),
                Distribution.DecoyOctagon => InDisk(0.9),
                Distribution.Clusters when i < outliers =>
                    Polar(0.85 + 0.15 * random.NextDouble(), Math.Tau * random.NextDouble()),
                Distribution.Clusters => Polar(0.25, rotation + random.Next(3) * Math.Tau / 3) + InDisk(0.06),
                _ => throw new ArgumentOutOfRangeException(nameof(shape))
            };
        }
        random.Shuffle(points.AsSpan());
        return points;

        static Vector2f Polar(double radius, double angle) =>
            new((float)(radius * Math.Cos(angle)), (float)(radius * Math.Sin(angle)));

        Vector2f InDisk(double radius) =>
            Polar(radius * Math.Sqrt(random.NextDouble()), Math.Tau * random.NextDouble());

        Vector2f InBox(double halfHeight)
        {
            var x = 2 * random.NextDouble() - 1;
            var y = (2 * random.NextDouble() - 1) * halfHeight;
            return new((float)(x * cos - y * sin), (float)(x * sin + y * cos));
        }
    }

    [Fact]
    public void RawAndHullFitsAgreeWithTheOriginalCloud()
    {
        foreach (var shape in Enum.GetValues<Distribution>())
        {
            for (var n = shape == Distribution.DecoyOctagon ? 10 : 3; n <= 32; n++)
            {
                var points = Generate(shape, n, 1234 + n);
                var expected = Reference(points);
                if (shape == Distribution.Spiral)
                    Verify(points, new(default, points[^1].ToVector2d().LengthSquared()), expected);
                var hull = PolygonGeometry2D.ConvexHullOfFinitePoints(points);
                foreach (var solve in Solvers)
                {
                    Verify(points, expected, solve(points, 42, null));
                    Verify(points, expected, solve(hull, 42, null));
                }
                if (shape == Distribution.DecoyOctagon && n > 16)
                {
                    var stats = new CircleFitDiagnostics2D();
                    Verify(points, expected, CircleFit2D.MinimumEnclosingCircle(points, 42, stats));
                    Assert.Equal(8, stats.SeedCount);
                    Assert.False(stats.SeedOptimal);
                    Assert.False(stats.ActiveFallback);
                }
            }
        }
    }

    // For large clouds, independently certify A's optimum. A containing disk is minimal
    // if its center is in the convex hull of its boundary points (no empty open semicircle).
    private static CircleFit2D BenchmarkReference(Vector2f[] points)
    {
        if (points.Length <= 32) return Reference(points);
        var fit = CircleFit2D.MinimumEnclosingCircleWelzl(points, 2026);
        Verify(points, fit, fit);
        var angles = new List<double>();
        foreach (var point in points)
        {
            var v = point.ToVector2d() - fit.Center;
            if (Math.Abs(v.LengthSquared() - fit.RadiusSquared) <= 1e-12 * fit.RadiusSquared)
                angles.Add(Math.Atan2(v.Y, v.X));
        }
        Assert.True(angles.Count >= 2);
        angles.Sort();
        var gap = angles[0] + Math.Tau - angles[^1];
        for (var i = 1; i < angles.Count; i++) gap = Math.Max(gap, angles[i] - angles[i - 1]);
        Assert.True(gap <= Math.PI + 1e-10, $"Largest angle between consecutive support points was {gap}.");
        return fit;
    }

    // Set APP2D_CIRCLE_CSV to an absolute output path to opt into the timing run.
    // Without it, the normal test suite only runs the correctness checks above.
    [Fact]
    public void CompareCircleFits()
    {
        var path = Environment.GetEnvironmentVariable("APP2D_CIRCLE_CSV");
        if (string.IsNullOrEmpty(path)) return;
        using var csv = new StreamWriter(path) { AutoFlush = true };
        csv.WriteLine("Shape,SourceCount,Input,Count,DataSeed,ShuffleSeed,Version,MedianNs,Bytes,SeedOptimal," +
            "SeedCount,Verified,UpperScanned,RejectionScanned,Rejected,Survivors,SeedEvaluations," +
            "Outer,OuterRebuilds,Middle,MiddleRebuilds,Inner,Diameters,Circumcircles,Divisions," +
            "RelativeSquaredRadiusError,RelativeCenterError,MaxRelativeExcessSquared," +
            "SampleCount,SampleSurvivors,FilterSkipped,VerificationNs,SampleNs,Rounds,Probes," +
            "PrefixCount,ActiveCount,ActiveRounds,ActiveFallback,ActiveScanNs,SeedNs,ShuffleNs,UpperNs,Avx2");

        Solver[] methods =
            [CircleFit2D.MinimumEnclosingCircleWelzl,
             CircleFit2D.MinimumEnclosingCircle,
             CircleFit2D.MinimumEnclosingCircleSampled];
        int[] sizes = [3, 4, 8, 10, 16, 32, 1024, 100_000];
        var warmup = Generate(Distribution.Disk, 64, 100);
        for (var i = 0; i < 512; i++)
            foreach (var solve in methods) solve(warmup, i, null);

        foreach (var n in sizes)
        {
            foreach (var shape in Enum.GetValues<Distribution>())
            {
                if (shape == Distribution.DecoyOctagon && n < 10) continue;
                for (var sample = 0; sample < 7; sample++)
                {
                    var dataSeed = 1009 * n + sample;
                    var shuffleSeed = 311 + 7919 * sample;
                    var points = Generate(shape, n, dataSeed);
                    var hull = PolygonGeometry2D.ConvexHullOfFinitePoints(points);
                    var reference = BenchmarkReference(points);
                    if (shape == Distribution.Spiral)
                        Verify(points, new(default, points[^1].ToVector2d().LengthSquared()), reference);

                    Measure("Raw", points);
                    Measure("Hull", hull);
                    if (shape == Distribution.Spiral)
                    {
                        var control = points.ToArray();
                        new Random(dataSeed + 1).Shuffle(control.AsSpan());
                        Measure("Shuffled", control);
                    }

                    void Measure(string kind, Vector2f[] input)
                    {
                        // Large inputs get one call per batch, so use more rounds to limit timing noise.
                        var rounds = input.Length >= 16_384 ? 11 : 5;
                        var times = new double[methods.Length][];
                        var results = new CircleFit2D[methods.Length];
                        for (var i = 0; i < methods.Length; i++)
                        {
                            times[i] = new double[rounds];
                            results[i] = methods[i](input, shuffleSeed, null);
                            Verify(points, reference, results[i]);
                        }

                        // Rotate the starting version between rounds. Each batch repeats the
                        // same deterministic solve, with no counters, data generation or validation.
                        var batch = Math.Clamp(16384 / input.Length, 1, 1024);
                        for (var round = 0; round < times[0].Length; round++)
                        {
                            for (var slot = 0; slot < methods.Length; slot++)
                            {
                                var i = (slot + sample + round) % methods.Length;
                                var solve = methods[i];
                                var result = default(CircleFit2D);
                                var start = Stopwatch.GetTimestamp();
                                for (var trial = 0; trial < batch; trial++)
                                    result = solve(input, shuffleSeed, null);
                                times[i][round] = (Stopwatch.GetTimestamp() - start) * (1e9 / Stopwatch.Frequency) / batch;
                                Assert.Equal(results[i], result);
                            }
                        }

                        for (var i = 0; i < methods.Length; i++)
                        {
                            Array.Sort(times[i]);
                            var stats = new CircleFitDiagnostics2D();
                            var result = methods[i](input, shuffleSeed, stats);
                            Assert.Equal(results[i], result);
                            var work = stats.SolverWork;
                            var largest = 0d;
                            foreach (var p in points)
                                largest = Math.Max(largest, (p.ToVector2d() - result.Center).LengthSquared());
                            var rError = Math.Abs(result.RadiusSquared - reference.RadiusSquared) / reference.RadiusSquared;
                            var cError = (result.Center - reference.Center).Length() / reference.Radius;
                            var excess = Math.Max(0, largest - result.RadiusSquared) / result.RadiusSquared;
                            var name = methods[i].Method.Name["MinimumEnclosingCircle".Length..];
                            var version = name.Length == 0 ? "Combined" : name;
                            csv.WriteLine(string.Create(CultureInfo.InvariantCulture,
                                $"{shape},{n},{kind},{input.Length},{dataSeed},{shuffleSeed},{version},{times[i][rounds / 2]:F2},{stats.AllocatedBytes},{stats.SeedOptimal}," +
                                $"{stats.SeedCount},{stats.VerificationIterations},{stats.UpperBoundEvaluations},{stats.RejectionIterations},{stats.RejectedCount},{stats.SurvivorCount},{stats.SeedWork.Evaluations}," +
                                $"{work.OuterIterations},{work.OuterRebuilds},{work.MiddleIterations},{work.MiddleRebuilds},{work.InnerIterations},{work.DiameterConstructions},{work.CircumcircleConstructions},{work.LinearDivisions}," +
                                $"{rError},{cError},{excess},{stats.SampleCount},{stats.SampleSurvivors},{stats.FilterSkipped}," +
                                $"{stats.VerificationTime.TotalNanoseconds},{stats.SampleTime.TotalNanoseconds},{rounds},{stats.ProbeIterations}," +
                                $"{stats.PrefixCount},{stats.ActiveCount},{stats.ActiveRounds},{stats.ActiveFallback},{stats.ActiveScanTime.TotalNanoseconds}," +
                                $"{stats.SeedTime.TotalNanoseconds},{stats.ShuffleTime.TotalNanoseconds},{stats.UpperBoundTime.TotalNanoseconds},{System.Runtime.Intrinsics.X86.Avx2.IsSupported}"));
                        }
                    }
                }
            }
        }
    }
}
