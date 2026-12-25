using App2d.Core.Geometry.Bounds;

namespace App2d.Tests.Geometry;

public sealed partial class EllipseFit2DTests
{
    [Fact]
    public void TriangleUsesSteinerCircumellipseEvenWithAnExtraHullVertex()
    {
        Vector2f[] triangle = [new(-3, 0), new(3, 0), new(0, 6)];
        var fit = Check(triangle);
        Near(0, fit.Center.X);
        Near(2, fit.Center.Y);
        Near(4, fit.Radii.X);
        Near(Math.Sqrt(12), fit.Radii.Y);
        Near(1, Math.Abs(fit.Axis.Y));
        Near(fit.Area, EllipseFit2D.FromCovariance(triangle).Area);
        // Outside the triangle but inside the ellipse. Forcing four contacts would cost area.
        Near(fit.Area, Check([.. triangle, new(0, -1)]).Area);
    }

    [Fact]
    public void AsymmetricDiagonalsNeedANonzeroCubicRoot()
    {
        // The normalized cross term is 0.04997448508694635.
        Vector2f[] points = [new(3, 0), new(0, 4), new(-2, 0), new(0, -3)];
        var random = new Random(13);
        for (var i = 0; i < 24; i++)
        {
            random.Shuffle(points.AsSpan());
            var fit = Check(points);
            Near(0.483538965337023, fit.Center.X);
            Near(0.465826079659930, fit.Center.Y);
            Near(9.003138914480254 * Math.PI, fit.Area);
            foreach (var p in points) Near(1, DistanceSquared(fit, p));
        }
    }

    [Fact]
    public void FiveContactsHaveAnIndependentWeightedCertificateAfterAffineTransform()
    {
        Vector2f[] points = [new(5, 0), new(3, 4), new(-3, 4), new(-3, -4), new(3, -4)];
        for (var i = 0; i < points.Length; i++)
        {
            var p = points[i];
            points[i] = new(17 + 3 * p.X + p.Y, -8 + p.X + 2 * p.Y);
        }
        // On the original circle the mean vanishes and both variances are 25/2.
        var certificate = EllipseFit2D.FromCovariance(points, [42, 20, 55, 55, 20]);
        Near(125 * Math.PI, certificate.LowerAreaEstimate);
        Near(0, certificate.RelativeGap);
        var random = new Random(12);
        for (var i = 0; i < 32; i++)
        {
            random.Shuffle(points.AsSpan());
            var fit = Check(points);
            Near(17, fit.Center.X);
            Near(-8, fit.Center.Y);
            Near(certificate.Area, fit.Area);
            foreach (var p in points) Near(1, DistanceSquared(fit, p));
        }
    }

    [Fact]
    public void WeightedBoundsIncludeZeroWeightPointsWhenScaling()
    {
        Vector2f[] points = [new(-2, 0), new(2, 0), new(0, -1), new(0, 1), new(0, 3)];
        var fit = EllipseFit2D.FromCovariance(points, [1, 1, 1, 1, 0]);
        Near(2 * Math.PI, fit.LowerAreaEstimate);
        Near(18 * Math.PI, fit.Area);
        Near(8, fit.RelativeGap);
        Near(1, DistanceSquared(fit, points[^1]));
        Assert.InRange(Check(points).Area, fit.LowerAreaEstimate, fit.Area);
    }

    [Fact]
    public void CloudsEncloseEveryPointAndBeatUniformCovariance()
    {
        var random = new Random(231);
        for (var sample = 0; sample < 100; sample++)
        {
            var points = new Vector2f[10 + sample * 5];
            for (var i = 0; i < points.Length; i++)
            {
                var x = random.NextSingle() * 2 - 1;
                var y = random.NextSingle() * 2 - 1;
                points[i] = new(3 * x + y, x + 2 * y);
            }
            var fit = Check(points);
            var baseline = EllipseFit2D.FromCovariance(points);
            Assert.InRange(fit.Area, baseline.LowerAreaEstimate, baseline.Area);
            random.Shuffle(points.AsSpan());
            Near(fit.Area, Check(points).Area);
        }
    }

    [Fact]
    public void DenseNearlyCircularBoundaryNeedsNoHeapStorage()
    {
        var points = new Vector2f[4093];
        for (var i = 0; i < points.Length; i++)
        {
            var (sin, cos) = Math.SinCos(i * Math.Tau / points.Length);
            points[i] = new((float)cos, (float)sin);
        }
        var fit = Check(points);
        Assert.InRange(Math.Abs(fit.Area / Math.PI - 1), 0, 1e-7);
        Allocations.AssertNone(() => EllipseFit2D.MinimumArea(points));
        Allocations.AssertNone(() => EllipseFit2D.FromCovariance(points));
    }

    [Fact]
    public void ThinAndTranslatedFitsSurviveConversionToRuntimeShapes()
    {
        var thin = Check([new(-4, 0), new(4, 0), new(0, 1e-20f), new(0, -1e-20f)]);
        Near(1, thin.Area / (Math.PI * 4 * 1e-20f));
        Check([new(100000000, 100000000), new(100000016, 100000000), new(100000008, 100000024)]);
        Check([new(-3, -2), new(1, 5), new(3, 2), new(-1, -5), new(0, 0), new(3, 2)]);
    }

    [Fact]
    public void CollinearAndCoincidentPointsReturnTheLimitingSegment()
    {
        Vector2f[] points = [new(3, 4), new(0, 0), new(-3, -4), new(3, 4)];
        var fit = EllipseFit2D.MinimumArea(points);
        Assert.Equal(Vector2d.Zero, fit.Center);
        Assert.Equal(new Vector2d(5, 0), fit.Radii);
        Assert.Equal(0, fit.RelativeGap);
        Assert.ThrowsAny<ArgumentException>(() => fit.ToEllipse(points));
        var ellipse = fit.ToEllipse(points, minimumRadius: 0.01f);
        Assert.All(points, p => Assert.True(ellipse.ContainsPoint(p)));
        Assert.Equal(Vector2d.Zero, EllipseFit2D.MinimumArea([points[0], points[0]]).Radii);
    }

    [Fact]
    public void RejectsInvalidPointsAndWeights()
    {
        Vector2f[] points = [new(0, 0), new(1, 0), new(0, 1)];
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.MinimumArea([]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.MinimumArea([new(float.NaN, 1)]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(points, [1, 1]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(points, [1, -1, 1]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(points, [1, double.PositiveInfinity, 1]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(points, [1, 1, 0]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(points, [0, 0, 0]));
        Assert.ThrowsAny<ArgumentException>(() => EllipseFit2D.FromCovariance(
            [new(-1, 3), new(3, 7), new(6, 11), new(9, 15), new(0, 0)], [0, 4, 3, 2, 0]));
    }

    private static EllipseFit2D Check(Vector2f[] points)
    {
        var fit = EllipseFit2D.MinimumArea(points);
        Assert.InRange(fit.RelativeGap, 0, 1e-10);
        Near(1, fit.Axis.Length());
        var ellipse = fit.ToEllipse(points);
        ellipse.Validate();
        foreach (var point in points)
        {
            Assert.InRange(DistanceSquared(fit, point), 0, 1 + 1e-12);
            Assert.True(ellipse.ContainsPoint(point));
        }
        return fit;
    }

    private static double DistanceSquared(EllipseFit2D fit, Vector2f point)
    {
        var d = point.ToVector2d() - fit.Center;
        return (new Vector2d(d.Dot(fit.Axis), d.Dot(fit.Axis.PerpCcw)) / fit.Radii).LengthSquared();
    }

    private static void Near(double expected, double actual) =>
        Assert.InRange(Math.Abs(expected - actual), 0, 1e-10 * Math.Max(1, Math.Abs(expected)));
}
