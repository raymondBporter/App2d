using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Clipping;
using App2d.Core.Geometry.Construction;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Tests.Geometry;

public sealed class TriangleMesh2DTests
{
    private static readonly Vector2f[] Notched =
        [new(0, 0), new(2, 0), new(2, 1), new(1, 1), new(1, 2), new(0, 2)];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EarClippingPreservesAConcaveOutlineInEitherWinding(bool reverse)
    {
        var points = reverse ? [.. Notched.Reverse()] : Notched;
        var mesh = PolygonTriangulation2D.Triangulate(points);
        Assert.Equal(4, mesh.TriangleCount);
        Assert.Equal(3f, mesh.Area, 5);
        Assert.Equal(new Vector2f(0, 0), mesh.Bounds.Min);
        Assert.Equal(new Vector2f(2, 2), mesh.Bounds.Max);
        Assert.True(mesh.ContainsPoint(new(.5f, 1.5f)));
        Assert.True(mesh.ContainsPoint(new(1, 1)));
        Assert.False(mesh.ContainsPoint(new(1.5f, 1.5f)));
        for (var i = 0; i < mesh.TriangleCount; i++)
        {
            var (a, b, c) = mesh.TriangleAt(i);
            Assert.Equal(reverse ? -1 : 1, Math.Sign(a.Orientation(b, c)));
        }
    }

    [Fact]
    public void MeshRejectsBadIndicesAndDegenerateTriangles()
    {
        Assert.ThrowsAny<ArgumentException>(() => TriangleMesh2D.Create(Notched, [0, 1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => TriangleMesh2D.Create(Notched, [0, 1, 9]));
        Assert.Throws<ArgumentOutOfRangeException>(() => TriangleMesh2D.Create(Notched, [0, 0, 1]));
        Assert.ThrowsAny<ArgumentException>(() => PolygonTriangulation2D.Triangulate(
            [new Vector2f(0, 0), new Vector2f(1, 1), new Vector2f(0, 1), new Vector2f(1, 0)]));
    }

    [Fact]
    public void TinyValidPolygonsDoNotDependOnAWorldScaleEpsilon()
    {
        var mesh = PolygonTriangulation2D.Triangulate(
            [new Vector2f(0, 0), new Vector2f(1e-5f, 0), new Vector2f(1e-5f, 1e-5f), new Vector2f(0, 1e-5f)]);
        Assert.InRange(mesh.Area, .9e-10f, 1.1e-10f);
        Assert.True(mesh.ContainsPoint(new(5e-6f, 5e-6f)));
        Assert.False(mesh.ContainsPoint(new(1.1e-5f, 5e-6f)));
    }

    [Fact]
    public void EdgeToleranceCanIncludeAPointJustOutsideTheMeshBounds()
    {
        var mesh = PolygonTriangulation2D.Triangulate(
            [new Vector2f(0, 0), new Vector2f(1, 0), new Vector2f(0, 1)]);
        Assert.False(mesh.ContainsPoint(new(1.0001f, 0)));
        Assert.True(mesh.ContainsPoint(new(1.0001f, 0), .001));
    }

    [Fact]
    public void FloatAndDoubleCrossProductsShareTheSameSignConvention()
    {
        var a = new Vector2f(1, 2);
        var b = new Vector2f(4, 2);
        var c = new Vector2f(1, 5);
        Assert.Equal(9f, a.Orientation(b, c));
        Assert.Equal(9d, new Vector2d(b - a).Cross(new Vector2d(c - a)));
        Assert.Equal(9f, (b - a).Cross(c - a));
        Assert.Equal(-9f, a.Orientation(c, b));
        Assert.Equal(9d, new Vector2d(a).Orientation(new Vector2d(b), new Vector2d(c)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NearlyCollinearTrianglesRetainTheirAreaAndHull(bool reverse)
    {
        Vector2f[] points = [Vector2f.Zero, new(16_777_216, 16_777_215), new(16_777_215, 16_777_214)];
        if (reverse)
        {
            Array.Reverse(points);
        }

        var mesh = PolygonTriangulation2D.Triangulate(points);
        var hull = PolygonGeometry2D.ConvexHull(points);

        Assert.Equal(.5f, mesh.Area);
        Assert.Equal(3, hull.Length);
        Assert.Equal(1d, PolygonGeometry2D.SignedAreaTwiceDouble(hull));
    }

    [Fact]
    public void ConcaveMeshTrianglesWorkAsACompositeCollisionShape()
    {
        var mesh = PolygonTriangulation2D.Triangulate(Notched);
        var shape = mesh.ToCompositeShape();
        var solidPoint = Circle2D.Create(.1f, new(.5f, 1.5f));
        var notch = Circle2D.Create(.1f, new(1.5f, 1.5f));

        Assert.Equal(mesh.Area, shape.Area, 5);
        Assert.True(ShapeCollision2D.TryGetContact(shape, Similarity2D.Identity, solidPoint, Similarity2D.Identity, out _));
        Assert.False(ShapeCollision2D.TryGetContact(shape, Similarity2D.Identity, notch, Similarity2D.Identity, out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConvexClippingHandlesEitherWindingAndInterpolatesDepth(bool reverse)
    {
        Vector2f[] clip = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        if (reverse)
        {
            Array.Reverse(clip);
        }

        Vector3f[] subject = [new(-1, .5f, 0), new(2, .5f, 3), new(2, 1.5f, 3), new(-1, 1.5f, 0)];
        var clipped = PolygonClipping2D.ClipConvexXY(subject, [.. clip.Select(p => new Vector3f(p, 0))]);
        Assert.NotEmpty(clipped);
        Assert.All(clipped, point =>
        {
            Assert.InRange(point.X, -1e-5f, 1 + 1e-5f);
            Assert.InRange(point.Y, .5f - 1e-5f, 1 + 1e-5f);
            Assert.Equal(point.X + 1, point.Z, 5);
        });
        Assert.Contains(clipped, point => MathF.Abs(point.X) < 1e-5f && MathF.Abs(point.Y - .5f) < 1e-5f);
        Assert.Contains(clipped, point => MathF.Abs(point.X - 1) < 1e-5f && MathF.Abs(point.Y - .5f) < 1e-5f);
        Assert.Equal(4, PolygonClipping2D.ClipConvex(
            [new(-1, -1), new(2, -1), new(2, 2), new(-1, 2)], clip).Count);
    }
}
