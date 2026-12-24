using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;

namespace App2d.Tests.Geometry;

public sealed class CurveBounds2DTests
{
    private static readonly Dictionary<string, ICurve2D> Cases = new()
    {
        ["Line segment"] = LineSegmentCurve2D.Create(new(-2, 5), new(4, -1)),
        ["Polyline"] = PolylineCurve2D.Create([new(0, 0), new(5, 8), new(9, -3), new(12, 2)]),
        ["Rounded polyline"] = RoundedPolylineCurve2D.Create([new(0, 0), new(0, 10), new(10, 10), new(10, 0)], 0.8f),
        ["Positive arc sweep"] = Arc2D.Create(new(2, -3), 5f, 0.4f, 2.2f),
        ["Negative arc sweep"] = Arc2D.Create(new(2, -3), 5f, 0.2f, -4.1f),
        ["Quadratic Bezier"] = QuadraticBezier2D.Create(new(0, 0), new(4, 10), new(8, 0)),
        ["Cubic Bezier"] = CubicBezier2D.Create(new(0, 0), new(-6, 12), new(14, -10), new(8, 2)),
        ["B-spline"] = BSpline2D.Create([new(0, 0), new(2, 9), new(6, -7), new(10, 5), new(12, 0)], 3),
        ["Normal offset"] = NormalOffsetCurve2D.Create(Arc2D.Create(Vector2f.Zero, 4f, 0f, MathF.PI), ProgressMapf.Constant(1.5f)),
    };

    public static TheoryData<string> AllCurves => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(AllCurves))]
    public void EveryCurveBoundingRectAndCircleEnclosesDenseSamplesTightly(string caseName)
    {
        var curve = Cases[caseName];
        var rect = curve.GetBoundingRect();
        var (center, radius) = curve.GetBoundingCircle();
        Assert.True(rect.IsFinite);
        Assert.True(float.IsFinite(radius) && radius >= 0f);

        var sampledMin = new Vector2f(float.PositiveInfinity);
        var sampledMax = new Vector2f(float.NegativeInfinity);
        for (var i = 0; i <= 2000; i++)
        {
            var point = curve.Evaluate(i / 2000f);
            Assert.True(rect.Contains(point), $"Rect {rect} missed {point}");
            Assert.True(Vector2f.Distance(center, point) <= radius + 1e-4f, $"Circle ({center}, {radius}) missed {point}");
            sampledMin = Vector2f.Min(sampledMin, point);
            sampledMax = Vector2f.Max(sampledMax, point);
        }

        Assert.InRange(Vector2f.Distance(sampledMin, rect.Min), 0f, 0.02f);
        Assert.InRange(Vector2f.Distance(sampledMax, rect.Max), 0f, 0.02f);
    }

    [Fact]
    public void QuadraticAndRoundedPolylineBoundsHitExactAnalyticalExtrema()
    {
        // Peak of B(t) with P0=(0,0), P1=(4,10), P2=(8,0) is at t=0.5 -> Y = 5.
        var quad = QuadraticBezier2D.Create(new(0, 0), new(4, 10), new(8, 0));
        Assert.Equal(Rect2f.Create(new(0, 0), new(8, 5)), quad.GetBoundingRect());

        // Rounded corner trims below the sharp apex (0, 10), so Max.Y is strictly below 10.
        var sharp = RoundedPolylineCurve2D.Create([new(-4, 0), new(0, 10), new(4, 0)], softness: 0f);
        var rounded = RoundedPolylineCurve2D.Create([new(-4, 0), new(0, 10), new(4, 0)], softness: 1f);
        Assert.Equal(10f, sharp.GetBoundingRect().Max.Y);
        Assert.True(rounded.GetBoundingRect().Max.Y < 9f);
    }

    [Fact]
    public void LinesRaysMeshesAndShapesExposeConsistentBoundsMethods()
    {
        Assert.Equal(
            Rect2f.CreateUnbounded(new(float.NegativeInfinity, 3f), new(float.PositiveInfinity, 3f)),
            Line2D.Horizontal(3f).GetBoundingRect());
        Assert.Equal(
            Rect2f.CreateUnbounded(new(-4f, float.NegativeInfinity), new(-4f, float.PositiveInfinity)),
            Line2D.Vertical(-4f).GetBoundingRect());
        Assert.Equal(Rect2f.Unbounded, Line2D.Create(Vector2f.Zero, new(1, 1)).GetBoundingRect());
        Assert.Equal(float.PositiveInfinity, Line2D.Horizontal(3f).GetBoundingCircle().Radius);

        var ray = Ray2D.Create(new(2, -3), new(-1, 2));
        Assert.Equal(
            Rect2f.CreateUnbounded(new(float.NegativeInfinity, -3f), new(2f, float.PositiveInfinity)),
            ray.GetBoundingRect());
        Assert.Equal(float.PositiveInfinity, ray.GetBoundingCircle().Radius);

        Shape2D circle = Circle2D.Create(3f, new(1, 2));
        Assert.Equal(Rect2f.Create(new(-2, -1), new(4, 5)), circle.GetBoundingRect());
        Assert.Equal((new Vector2f(1, 2), 3f), circle.GetBoundingCircle());

        var mesh = TriangleMesh2D.Create([new(0, 0), new(4, 0), new(0, 3)], [0, 1, 2]);
        Assert.Equal(Rect2f.Create(new(0, 0), new(4, 3)), mesh.GetBoundingRect());
        Assert.Equal(2.5f, mesh.GetBoundingCircle().Radius, 5);

        var segment = new Segment<Vector2f, float>(new(1, 4), new(-3, 2));
        Assert.Equal(Rect2f.Create(new(-3, 2), new(1, 4)), segment.GetBoundingRect());
    }
}
