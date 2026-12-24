using App2d.Core.Geometry;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using static App2d.Tests.Geometry.VectorComparers;

namespace App2d.Tests.Geometry;

public sealed class GeometryTransformTests
{
    private static readonly Vector2f Pivot = new(3, -2);
    private static readonly Similarity2D Mirror = Similarity2D.FromAxis(new(8, 4), new(3, 4), mirror: true, scale: 2);

    private static readonly ICurve2D[] SampleCurves =
    [
        LineSegmentCurve2D.Create(new(1, 2), new(4, 3)),
        QuadraticBezier2D.Create(new(1, 2), new(5, 1), new(2, 6)),
        CubicBezier2D.Create(new(1, 2), new(5, 1), new(2, 6), new(3, -2)),
        PolylineCurve2D.Create([new(0, 1), new(3, 3), new(-1, 5)]),
        RoundedPolylineCurve2D.Create([new(0, 1), new(3, 3), new(-1, 5)], .35f),
        BSpline2D.Create([new(1, 0), new(2, 4), new(5, 1), new(6, 3)], 2),
        Arc2D.Create(new(3, 2), 2, .6f, -4.5f),
        NormalOffsetCurve2D.Create(Arc2D.Create(new(3, 2), 2, .6f, -4.5f), ProgressMapf.Linear)
    ];

    public static TheoryData<GeometryKind> Curves => [.. SampleCurves.Select(item => item.Kind)];

    [Theory]
    [MemberData(nameof(Curves))]
    public void CurvesKeepTheirParameterAndDerivativeThroughChainedTransforms(GeometryKind kind)
    {
        var curve = SampleCurves.Single(item => item.Kind == kind);
        var shift = new Vector2f(-2, 7);
        var result = curve.Scale(-3, Pivot).Transform(Mirror).Translate(shift);
        Assert.IsType(curve.GetType(), result);
        foreach (var t in new[] { 0f, .13f, .41f, .76f, 1f })
        {
            var expected = Pivot - 3 * (curve.Evaluate(t) - Pivot);
            Assert.Equal(Mirror.TransformPoint(expected) + shift, result.Evaluate(t), Loose);
            Assert.Equal(Mirror.TransformDirection(-3 * curve.Derivative(t)), result.Derivative(t), Loose);
        }
    }

    [Fact]
    public void ConcreteScalingReturnsConcreteValuesAndKeepsThePivotFixed()
    {
        var original = Circle2D.Create(2, Pivot);
        Circle2D circle = original.Scale(-3, Pivot);
        Assert.Equal(Pivot, circle.Center);
        Assert.Equal(6, circle.Radius);

        var box = AxisAlignedRectangle2D.Create(new(1, -1), new(3, 2));
        AxisAlignedRectangle2D moved = box.Scale(-2, Pivot).Translate(new(1, 4));
        Assert.Equal(new Vector2f(4, -6), moved.Min);
        Assert.Equal(new Vector2f(8, 0), moved.Max);

        IGeometryValue2D value = original;
        Assert.Equal(original.Scale(2), Assert.IsType<Circle2D>(value.Scale(2)));
        Assert.Equal(Pivot + new Vector2f(-2, 1), Circle2D.Create(1, Pivot + new Vector2f(1, 2)).Rotate(MathF.PI / 2f, Pivot).Center, Near);
        Assert.Equal(Pivot + new Vector2f(0, 3), Arc2D.Create(Pivot + new Vector2f(3, 0), 1, 0, MathF.PI).Rotate(MathF.PI / 2f, Pivot).Center, Near);
        Assert.IsType<AxisAlignedRectangle2D>(box.Rotate(0f));
        Assert.IsType<Rectangle2D>(box.Rotate(0.4f));
        Assert.ThrowsAny<ArgumentException>(() => original.Scale(0));
        Assert.ThrowsAny<ArgumentException>(() => original.Scale(float.NaN));
        Assert.ThrowsAny<ArgumentException>(() => original.Scale(1, new(float.PositiveInfinity, 0)));
        Assert.ThrowsAny<ArgumentException>(() => LineSegmentCurve2D.Create(Pivot, Vector2f.One).Transform(default));
    }

    [Fact]
    public void ConcreteValueCurveTransformsAndQueriesAllocateNoBoxes()
    {
        var original = Arc2D.Create(Pivot, 2, 0, MathF.PI);
        var cubic = CubicBezier2D.Create(Vector2f.Zero, new(.1f, 2), new(.8f, -1), Vector2f.One);
        var offset = new Vector2f(1, 2);
        var arc = original.Translate(offset).Scale(2, Pivot);
        _ = Curve2D.Tangent(cubic, 0.5f);
        _ = Core.Geometry.Distance.CurveDistance2D.Distance(Pivot, cubic, 0.2f, 0.8f);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            arc = original.Translate(offset).Scale(2, Pivot);
            _ = Curve2D.Tangent(cubic, 0.5f);
            _ = Core.Geometry.Distance.CurveDistance2D.Distance(Pivot, cubic, 0.2f, 0.8f);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        Assert.Equal(Pivot + 2 * offset, arc.Center);
    }

    [Fact]
    public void ConvexPartsUseTheirOwnTransformInsideAComposite()
    {
        var shape = CompositeShape2D.Create(
            [Circle2D.Create(0.5f, Pivot), AxisAlignedRectangle2D.UnitRect], includeOverlap: false, areaOutlineSegments: 17);
        var result = shape.Transform(Mirror);
        Assert.False(result.IncludeOverlap);
        Assert.Equal(17, result.AreaOutlineSegments);
        Assert.True(result.Parts[0].ContainsPoint(Mirror.TransformPoint(Pivot)));
        Assert.IsType<Rectangle2D>(result.Parts[1]);
    }

    [Fact]
    public void ConcavePolygonAndHalfSpacePreserveContainment()
    {
        var polygon = SimplePolygon2D.Create([new(0, 0), new(3, 0), new(1, 1), new(1, 3), new(0, 3)]);
        var halfSpace = HalfSpace2D.Create(new(0, 1), 1.5f);
        foreach (Shape2D source in new Shape2D[] { polygon, halfSpace })
        {
            var result = source.Transform(Mirror);
            foreach (var point in new Vector2f[] { new(.3f, .3f), new(2, 2), new(0, -2) })
                Assert.Equal(source.ContainsPoint(point), result.ContainsPoint(Mirror.TransformPoint(point)));
        }
    }

    [Fact]
    public void OneSidedBoundsKeepTheirFiniteEdgeWhenScaledOrTurned()
    {
        var strip = Rect2f.CreateUnbounded(new(float.NegativeInfinity, 1), new(3, 2));
        var result = strip.Scale(-2, Pivot).Translate(new(1, 4));
        Assert.Equal(new Vector2f(4, -6), result.Min);
        Assert.Equal(new Vector2f(float.PositiveInfinity, -4), result.Max);

        var turn = Similarity2D.FromAxis(Vector2f.Zero, Vector2f.UnitY);
        var turned = strip.Transform(turn);
        Assert.Equal(new Vector2f(-2, float.NegativeInfinity), turned.Min);
        Assert.Equal(new Vector2f(-1, 3), turned.Max);
    }

    [Fact]
    public void TransformingTerrainPreservesItsStripTriangulation()
    {
        var terrain = SimplePolygon2D.BelowPolyline([new(0, 4), new(5, 0), new(10, 4), new(15, 0)], -10);
        var result = terrain.Transform(Mirror);
        Assert.True(terrain.Mesh.Indices.SequenceEqual(result.Mesh.Indices));
        Assert.Equal(terrain.Area * 4, result.Area, 3);
        Assert.False(result.ContainsPoint(Mirror.TransformPoint(new(5, 1))));
    }

    [Fact]
    public void PrimitiveVerticesFollowThePose()
    {
        var segment = new Segment<Vector2f, float>(Pivot, Vector2f.One);
        Assert.Equal(Pivot, segment.Scale(2, Pivot).Start);
        Assert.Equal(Pivot, segment.Rotate(0.7f, Pivot).Start, Near);
        Assert.Equal(Mirror.TransformPoint(segment.End), segment.Transform(Mirror).End, Near);
        var triangle = new Triangle<Vector2f>(Pivot, Vector2f.One, Vector2f.UnitX);
        Assert.Equal(Pivot, triangle.Rotate(0.7f, Pivot).A, Near);
        Assert.Equal(Mirror.TransformPoint(triangle.C), triangle.Transform(Mirror).C, Near);
    }

    [Fact]
    public void LinesRaysAndMeshesKeepTheirDirectionAndConnectivity()
    {
        var ray = Ray2D.Create(Pivot, new(1, 2));
        Ray2D posed = ray.Transform(Mirror);
        Assert.Equal(Mirror.TransformPoint(ray.PointAt(3)), posed.PointAt(6), Near);
        IGeometry2D line = Line2D.Create(Pivot, new(1, 2));
        Assert.True(line.Translate(new(2, 3)).ContainsPoint(Pivot + new Vector2f(2, 3)));
        var mesh = TriangleMesh2D.Create([new(0, 0), new(1, 0), new(0, 2)], [0, 1, 2]);
        var result = mesh.Transform(Mirror);
        Assert.True(mesh.Indices.SequenceEqual(result.Indices));
        Assert.Equal(4 * mesh.Area, result.Area, 4);
        for (var i = 0; i < mesh.Vertices.Length; i++)
            Assert.Equal(Mirror.TransformPoint(mesh.Vertices[i]), result.Vertices[i], Near);
    }
}
