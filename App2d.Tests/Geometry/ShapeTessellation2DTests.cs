using App2d.Core.Geometry;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using System.Numerics;

namespace App2d.Tests.Geometry;

public sealed class ShapeTessellation2DTests
{
    private static readonly Shape2D[] SampleShapes =
    [
        Circle2D.Create(2), Ellipse2D.Create(new(2, 1)),
        Capsule2.Create(new(-1, 0), new(1, 0), 1),
        Rectangle2D.Create(Vector2f.Zero, new(4, 3)), AxisAlignedRectangle2D.Create(Vector2f.Zero, new(4, 3)),
        RoundedRectangle2D.Create(Vector2f.Zero, new(4, 3), .5f),
        Triangle2D.Create(Vector2f.Zero, new(4, 0), new(0, 3)),
        ConvexPolygon2D.Create([Vector2f.Zero, new(2, 0), new(3, 1), new(0, 2)]),
        SimplePolygon2D.Create([Vector2f.Zero, new(3, 0), new(3, 1), new(1, 1), new(1, 3), new(0, 3)])
    ];

    public static TheoryData<GeometryKind> FiniteShapes => [.. SampleShapes.Select(item => item.Kind)];

    [Theory]
    [MemberData(nameof(FiniteShapes))]
    public void ShapeTriangleAndSegmentViewsAgreeWithItsAreaAndOutline(GeometryKind kind)
    {
        var shape = SampleShapes.Single(item => item.Kind == kind);
        Span<Vector2f> buffer = stackalloc Vector2f[260];
        var area = 0d;
        foreach (var triangle in shape.Triangles(buffer, 64)) area += triangle.GetArea();
        Assert.InRange(area, shape.Area * .98, shape.Area * 1.001);
        var count = 0;
        foreach (var segment in shape.OutlineSegments(buffer, 64))
        {
            Assert.True(float.IsFinite(segment.Start.X));
            count++;
        }
        Assert.Equal(shape.GetOutlineVertCount(64), count);
    }

    [Fact]
    public void ConcaveTrianglesReuseTopologyAndLeaveTheNotchEmpty()
    {
        Shape2D shape = SimplePolygon2D.Create([Vector2f.Zero, new(3, 0), new(3, 1), new(1, 1), new(1, 3), new(0, 3)]);
        foreach (var triangle in shape.Triangles([])) Assert.False(triangle.Contains(new(2, 2)));
        Assert.Equal(4, shape.Triangles([]).Count);
        Assert.Equal(6, shape.OutlineSegments([]).Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(16)]
    public void RoundedCornerSamplingIsConfigurableAndRespectsCallerStorage(int segments)
    {
        Shape2D shape = RoundedRectangle2D.Create(Vector2f.Zero, new(4, 3), .5f);
        var count = shape.GetOutlineVertCount(cornerSegments: segments);
        Assert.Equal(4 * (segments + 1), count);
        var buffer = Enumerable.Repeat(new Vector2f(99), count + 1).ToArray();
        var outline = shape.GetOutlineVerts(buffer, cornerSegments: segments);
        Assert.Equal(count, outline.Length);
        Assert.Equal(new Vector2f(99), buffer[^1]);
        Assert.Equal(count - 2, shape.Triangles(buffer, cornerSegments: segments).Count);
        Assert.Equal(count, shape.OutlineSegments(buffer, cornerSegments: segments).Count);
    }

    [Theory]
    [InlineData(-10, 0, 0d)]
    [InlineData(0, 1, 12d)]
    [InlineData(10, 0, 24d)]
    public void ClippedHalfSpaceFillAndTrueBoundaryStaySeparate(float offset, int boundaryCount, double expectedArea)
    {
        Shape2D shape = HalfSpace2D.Create(Vector2f.UnitY, offset);
        var bounds = Rect2f.Create(new(-3, -2), new(3, 2));
        Span<Vector2f> buffer = stackalloc Vector2f[5];
        var area = 0d;
        foreach (var triangle in shape.Triangles(buffer, clipBounds: bounds)) area += triangle.GetArea();
        Assert.Equal(expectedArea, area, 6);
        var segments = shape.OutlineSegments(buffer, clipBounds: bounds);
        Assert.Equal(boundaryCount, segments.Count);
        foreach (var segment in segments)
        {
            Assert.Equal(offset, segment.Start.Y);
            Assert.Equal(offset, segment.End.Y);
            Assert.Equal(6f, segment.Length());
        }
        Assert.Throws<ArgumentException>(() => shape.Triangles(new Vector2f[5]));
        Assert.Throws<ArgumentException>(() => shape.OutlineSegments(new Vector2f[5]));
    }

    [Fact]
    public void CurveQualityRespondsToScaleAndRemainsBoundedAtExtremeSizes()
    {
        Shape2D circle = Circle2D.Create(10);
        Assert.True(circle.RoundSegmentsFor(Matrix3x2.CreateScale(10)) > circle.RoundSegmentsFor(Matrix3x2.Identity));
        Assert.Equal(240, ShapeTessellation2D.CurveSegments(float.MaxValue, Matrix3x2.CreateScale(float.MaxValue)));
        Assert.Equal(12, ShapeTessellation2D.CurveSegments(0, Matrix3x2.Identity));
        Assert.Equal(12, ShapeTessellation2D.CurveSegments(0, Matrix3x2.CreateScale(float.MaxValue)));
    }

    [Fact]
    public void CurveDetailUsesExactCircleStridesAndBoundsTheErrorUntilTheCap()
    {
        var previous = 12;
        for (var pixels = .25f; pixels <= 4_000; pixels *= 1.01f)
        {
            var sides = ShapeTessellation2D.CurveSegments(pixels, Matrix3x2.Identity);
            Assert.InRange(sides, previous, VertexGenerator2D.UnitCircleSegments);
            Assert.Equal(0, VertexGenerator2D.UnitCircleSegments % sides);
            if (sides < VertexGenerator2D.UnitCircleSegments)
                Assert.True(pixels * (1 - Math.Cos(Math.PI / sides)) <= .25);
            previous = sides;
        }
        Assert.Equal(240, previous);
    }

    [Fact]
    public void ParallelProjectedAxesCanReachFurtherThanEitherAxisAlone()
    {
        // Each axis is only six pixels long, but together they project a radius of 6 * sqrt(2).
        Assert.Equal(12, ShapeTessellation2D.CurveSegments(6, Matrix3x2.Identity));
        Assert.Equal(16, ShapeTessellation2D.CurveSegments(6, new(1, 0, 1, 0, 42, 10)));
    }

    [Fact]
    public void AxisAlignedRectanglesUseTheSharedOutlineAndTrianglePath()
    {
        Shape2D rectangle = AxisAlignedRectangle2D.Create(Vector2f.Zero, new(3, 2));
        Span<Vector2f> scratch = stackalloc Vector2f[4];
        Assert.Equal(4, rectangle.GetVertCount());
        Assert.Equal(4, rectangle.OutlineSegments(scratch).Count);
        var area = 0d;
        foreach (var triangle in rectangle.Triangles(scratch)) area += triangle.GetArea();
        Assert.Equal(rectangle.Area, area);

        var mirrored = Assert.IsType<AxisAlignedRectangle2D>(rectangle.Transform(Similarity2D.FlipX));
        Assert.Equal(new Vector2f(-3, 0), mirrored.Min);
        Assert.Equal(new Vector2f(0, 2), mirrored.Max);
    }

    [Theory]
    [InlineData(LineCap2D.Butt, 20d)]
    [InlineData(LineCap2D.Square, 24d)]
    [InlineData(LineCap2D.Round, 23.09d)]
    public void ThickSegmentsProduceReusablePackedTriangles(LineCap2D cap, double expectedArea)
    {
        Span<Vector2f> buffer = stackalloc Vector2f[StrokeTessellation2D.MaximumSegmentVertices + 1];
        buffer.Fill(new(99));
        var count = StrokeTessellation2D.WriteSegment(buffer, Vector2f.Zero, new(10, 0), 2, cap, cap);
        var area = 0d;
        foreach (var triangle in MeshTopology.TriangleList(buffer[..count])) area += triangle.GetArea();
        Assert.InRange(area, expectedArea - .01, expectedArea + .01);
        Assert.Equal(new Vector2f(99), buffer[count]);
    }

    [Fact]
    public void TaperedSegmentsProduceTrapezoidPackedTriangles()
    {
        Span<Vector2f> buffer = stackalloc Vector2f[StrokeTessellation2D.MaximumSegmentVertices];
        var count = StrokeTessellation2D.WriteSegment(buffer, Vector2f.Zero, new(10, 0), startWidth: 2, endWidth: 4, LineCap2D.Butt, LineCap2D.Butt);
        Assert.Equal(6, count);
        var area = 0d;
        foreach (var triangle in MeshTopology.TriangleList(buffer[..count])) area += triangle.GetArea();
        Assert.InRange(area, 29.99, 30.01);
    }

    [Theory]
    [InlineData(LineCap2D.Butt, 0)]
    [InlineData(LineCap2D.Square, 6)]
    [InlineData(LineCap2D.Round, 60)]
    public void CollapsedSegmentsFollowCapPolicy(LineCap2D cap, int expectedVertices)
    {
        Span<Vector2f> buffer = stackalloc Vector2f[StrokeTessellation2D.MaximumSegmentVertices];
        Assert.Equal(expectedVertices, StrokeTessellation2D.WriteSegment(buffer, Vector2f.One, Vector2f.One, 2, cap, cap));
    }

    [Fact]
    public void WarmSamplingAndStrokeIterationDoesNotAllocate()
    {
        Shape2D shape = Circle2D.Create(2);
        _ = Sum(shape);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = 0d;
        for (var i = 0; i < 100; i++) sum += Sum(shape);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(sum > 0);
        Assert.Equal(0, allocated);

        static double Sum(Shape2D shape)
        {
            Span<Vector2f> scratch = stackalloc Vector2f[128];
            var sum = 0d;
            foreach (var triangle in shape.Triangles(scratch)) sum += triangle.GetArea();
            foreach (var segment in shape.OutlineSegments(scratch)) sum += segment.Length();
            var count = StrokeTessellation2D.WriteSegment(scratch, Vector2f.Zero, Vector2f.One, 1, LineCap2D.Round, LineCap2D.Round);
            foreach (var triangle in MeshTopology.TriangleList(scratch[..count])) sum += triangle.GetArea();
            return sum;
        }
    }

    [Fact]
    public void CachedTriangulationTracksEditedListsAndToleranceWithoutReturningStaleGeometry()
    {
        List<Vector2f> points = [Vector2f.Zero, new(2, 0), new(2, 2), new(0, 2)];
        var original = PolygonTriangulationCache2D.Get(points);
        Assert.Same(original, PolygonTriangulationCache2D.Get(points));
        points[1] = new(3, 0);
        var edited = PolygonTriangulationCache2D.Get(points);
        Assert.NotSame(original, edited);
        Assert.NotEqual(original.Area, edited.Area);
        points.RemoveAt(3);
        var resized = PolygonTriangulationCache2D.Get(points);
        Assert.Equal(1, resized.TriangleCount);
        Assert.NotSame(resized, PolygonTriangulationCache2D.Get(points, 1e-8));
        points[1] = new(float.NaN, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => PolygonTriangulationCache2D.Get(points));
    }

    [Fact]
    public void RestTopologyCacheIgnoresDepthChangesButObservesXYChanges()
    {
        List<Vector3f> points = [Vector3f.Zero, Vector3f.UnitX, Vector3f.UnitY];
        var original = PolygonTriangulationCache2D.GetXY(points);
        points[1] += new Vector3f(0, 0, 3);
        Assert.Same(original, PolygonTriangulationCache2D.GetXY(points));
        points[1] += new Vector3f(2, 0, 0);
        Assert.NotSame(original, PolygonTriangulationCache2D.GetXY(points));
    }
}
