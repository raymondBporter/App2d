using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Intersection.Raycast;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Tests.Geometry;

public sealed class Triangle2DTests
{
    private static Triangle2D RightTriangle(bool reversed = false) => reversed
        ? Triangle2D.Create(new(0, 0), new(0, 3), new(4, 0))
        : Triangle2D.Create(new(0, 0), new(4, 0), new(0, 3));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AreaContainmentSupportAndBoundsWorkInEitherWinding(bool reversed)
    {
        var triangle = RightTriangle(reversed);
        Assert.Equal(6f, triangle.Area);
        Assert.True(triangle.ContainsPoint(new(1, 1)));
        Assert.True(triangle.ContainsPoint(new(2, 0)));
        Assert.True(triangle.ContainsPoint(new(0, 3)));
        Assert.False(triangle.ContainsPoint(new(3, 2)));
        Assert.False(triangle.ContainsPoint(new(-.1f, 1)));
        Assert.Equal(new Vector2f(4, 0), triangle.GetSupportPoint(Vector2f.UnitX));
        Assert.Equal(new Vector2f(0, 3), triangle.GetSupportPoint(Vector2f.UnitY));
        Assert.Equal(Rect2f.Create(default, new(4, 3)), ShapeBounds2D.Calculate(triangle));
        Assert.Equal(-1f, ShapeDistance2D.SignedDistance(new Vector2f(1, 1), triangle), 5);
        Assert.Equal(1f, ShapeDistance2D.Distance(new Vector2f(5, 0), triangle), 5);
    }

    [Fact]
    public void VerticesAreWrittenWithoutAnArrayOwnedByTheShape()
    {
        var triangle = RightTriangle();
        Span<Vector2f> buffer = stackalloc Vector2f[4];
        buffer[3] = new(99, 99);
        triangle.WriteVertices(buffer);
        Assert.Equal(new Vector2f(0, 0), buffer[0]);
        Assert.Equal(new Vector2f(4, 0), buffer[1]);
        Assert.Equal(new Vector2f(0, 3), buffer[2]);
        Assert.Equal(new Vector2f(99, 99), buffer[3]);
        Assert.Throws<ArgumentOutOfRangeException>(() => triangle.WriteVertices(new Vector2f[2]));
    }

    [Fact]
    public void InvalidOrDegenerateTrianglesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Triangle2D.Create(default, Vector2f.One, new(2, 2)));
        Assert.ThrowsAny<ArgumentException>(() => Triangle2D.Create(default, default, Vector2f.UnitX));
        Assert.Throws<ArgumentOutOfRangeException>(() => Triangle2D.Create(new(float.NaN, 0), Vector2f.UnitX, Vector2f.UnitY));
        Assert.Throws<ArgumentOutOfRangeException>(() => Triangle2D.Create(default, new(float.PositiveInfinity, 0), Vector2f.UnitY));
        Assert.Throws<ArgumentOutOfRangeException>(() => Triangle2D.Create(default, new(float.MaxValue, 0), new(0, float.MaxValue)));
        Assert.Throws<ArgumentOutOfRangeException>(() => RightTriangle().ContainsPoint(new(float.NaN, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => { RightTriangle().GetSupportPoint(new(float.NaN, 0)); });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RaycastsHitTransformedTrianglesAndRespectTheNearestSurface(bool reversed)
    {
        var local = reversed
            ? Triangle2D.Create(new(0, -1), new(0, 1), new(2, -1))
            : Triangle2D.Create(new(0, -1), new(2, -1), new(0, 1));
        var pose = Similarity2D.FromTranslation(new(10, 0));
        Assert.True(ShapeRaycast2D.TryIntersect(Ray2D.Create(default, Vector2f.UnitX), local, pose, 20, out var hit));
        Assert.Equal(10f, hit.Distance, 5);
        Assert.Equal(new Vector2f(10, 0), hit.Point);
        Assert.Equal(-Vector2f.UnitX, hit.Normal);
        Assert.False(ShapeRaycast2D.TryIntersect(Ray2D.Create(default, Vector2f.UnitX), local, pose, 9, out _));
        pose = pose.WithRotation(MathF.PI / 2);
        Assert.True(ShapeRaycast2D.TryIntersect(Ray2D.Create(new(10, -5), Vector2f.UnitY), local, pose, 20, out _));
    }

    [Fact]
    public void CollisionContactsWorkInBothOrdersWithEachSupportedShapeFamily()
    {
        var triangle = RightTriangle();
        Shape2D[] others =
        [
            Circle2D.Create(.4f, new(1, 1)),
            Capsule2.Create(new(.5f, .5f), new(2, .5f), .3f),
            Rectangle2D.Create(new(.5f, .5f), new(2, 1.5f)),
            Triangle2D.Create(new(.5f, .5f), new(2, .5f), new(.5f, 2)),
            ConvexPolygon2D.Create([new(.5f, .5f), new(2, .5f), new(2, 1.5f), new(.5f, 1.5f)]),
            HalfSpace2D.Create(Vector2f.UnitY, 1),
            CompositeShape2D.Create([Circle2D.Create(.4f, new(1, 1)), Circle2D.Create(.4f, new(10, 10))]),
        ];
        foreach (var shape in others)
        {
            Assert.True(ShapeCollision2D.TryGetContact(triangle, Similarity2D.Identity, shape, Similarity2D.Identity, out var forward), shape.GetType().Name);
            Assert.True(ShapeCollision2D.TryGetContact(shape, Similarity2D.Identity, triangle, Similarity2D.Identity, out var reverse), shape.GetType().Name);
            Assert.True(forward.PenetrationDepth > 0f, shape.GetType().Name);
            Assert.Equal(forward.PenetrationDepth, reverse.PenetrationDepth, 4);
            Assert.True(Vector2f.Distance(-forward.Normal, reverse.Normal) < .0001f, shape.GetType().Name);
        }
    }

    [Fact]
    public void BarycentricWeightsRebuildThePointAndMarkTheCorners()
    {
        Vector2f a = new(1, 1), b = new(5, 2), c = new(2, 6);
        Assert.Equal(Vector3f.UnitX, TriangleMath2D.Barycentric(a, b, c, a));
        Assert.Equal(Vector3f.UnitZ, TriangleMath2D.Barycentric(a, b, c, c));
        var point = new Vector2f(2.5f, 3);
        var w = TriangleMath2D.Barycentric(a, b, c, point);
        Assert.Equal(1, w.X + w.Y + w.Z, 5);
        Assert.True(Vector2f.Distance(point, a * w.X + b * w.Y + c * w.Z) < 1e-5f);
        Assert.True(TriangleMath2D.Barycentric(a, b, c, new(-5, -5)).X > 1);
    }

    [Fact]
    public void BarycentricWeightsRemainFiniteForThinTriangles()
    {
        Vector2f b = new(10000, 10001), c = new(10001, 10002);
        // The two determinant products round to the same float; their actual difference is -1.
        var point = (b + c) * .25f;
        Assert.Equal(new Vector3f(.5f, .25f, .25f), TriangleMath2D.Barycentric(Vector2f.Zero, b, c, point));
    }
}
