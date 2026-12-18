using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;

namespace App2d.Tests.Geometry;

public sealed class TriangleMeshBuilder3DTests
{
    /// <summary>A vertex that is only its point.</summary>
    private readonly struct Points : IMeshVertexFactory<Vector3f, byte>
    {
        public static Vector3f Create(Vector3f point, byte material, Vector2f uv) => point;
    }

    /// <summary>Fails when the material says so.</summary>
    private readonly struct Failing : IMeshVertexFactory<Vector3f, bool>
    {
        public static Vector3f Create(Vector3f point, bool fail, Vector2f uv) => fail ? throw new InvalidOperationException() : point;
    }

    /// <summary>A vertex that keeps the material it was made in.</summary>
    private readonly struct Tagged : IMeshVertexFactory<(Vector3f Position, int Material), int>
    {
        public static (Vector3f Position, int Material) Create(Vector3f point, int material, Vector2f uv) => (point, material);
    }

    [Theory]
    [InlineData(false, .03f)]
    [InlineData(false, 3.5f)]
    [InlineData(true, .03f)]
    [InlineData(true, 3.5f)]
    public void DisksAndDomesKeepTheirSurfaceRadiusWindingAndResolution(bool dome, float radius)
    {
        var center = new Vector3f(2, -3, .4f);
        var builder = new TriangleMeshBuilder3D<Vector3f, byte, Points>();
        builder.Disk(center, radius, 0, dome);
        Assert.Equal(dome ? 720 : 12, builder.TriangleCount);
        foreach (var point in builder.Vertices)
        {
            var offset = point - center;
            Assert.InRange(new Vector2f(offset.X, offset.Y).Length(), 0, radius + 1e-5f);
            if (dome) Assert.InRange(offset.Length(), radius - 1e-5f, radius + 1e-5f);
            else Assert.Equal(center.Z, point.Z);
            Assert.InRange(point.Z, center.Z - radius - 1e-5f, center.Z + 1e-5f);
        }
        for (var i = 0; i < builder.Count; i += 3)
        {
            var vertices = builder.Vertices;
            Assert.True(Vector3f.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).Z > 0);
        }
    }

    [Fact]
    public void FlatDiskGrowsAfterExistingGeometryAndMatchesTheTriangleFan()
    {
        var mesh = new TriangleMeshBuilder3D<(Vector3f Position, int Material), int, Tagged>(3);
        var expected = new TriangleMeshBuilder3D<(Vector3f Position, int Material), int, Tagged>();
        var seed = new Vector3f(-10, 2, 7);
        mesh.Vertex(seed, 1);
        expected.Vertex(seed, 1);
        var center = new Vector3f(2, -3, .4f);
        const float radius = 1.75f;
        const int step = VertexGenerator2D.UnitCircleSegments / 12;
        for (var i = 0; i < 12; i++)
        {
            var a = center + new Vector3f(VertexGenerator2D.UnitCircle[i * step] * radius, 0);
            var b = center + new Vector3f(VertexGenerator2D.UnitCircle[(i + 1) * step] * radius, 0);
            expected.Triangle(center, a, b, 7);
        }

        mesh.Disk(center, radius, 7);

        Assert.Equal(expected.Vertices.ToArray(), mesh.Vertices.ToArray());
        Assert.Equal(expected.Version, mesh.Version);
        Assert.Equal(expected.Min, mesh.Min);
        Assert.Equal(expected.Max, mesh.Max);
    }

    [Fact]
    public void FailedFlatDiskDoesNotPublishPartialGeometryOrBounds()
    {
        var mesh = new TriangleMeshBuilder3D<Vector3f, bool, Failing>(3);
        mesh.Vertex(Vector3f.One, false);
        var version = mesh.Version;
        Assert.Throws<InvalidOperationException>(() => mesh.Disk(Vector3f.Zero, 1, true));
        // The first triangle is finite. The next rim point overflows in Y.
        var center = new Vector3f(0, .4f * float.MaxValue, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => mesh.Disk(center, float.MaxValue, false));
        Assert.Equal(1, mesh.Count);
        Assert.Equal(version, mesh.Version);
        Assert.Equal(Vector3f.One, mesh.Vertices[0]);
        Assert.Equal(Vector3f.One, mesh.Min);
        Assert.Equal(Vector3f.One, mesh.Max);
    }

    [Fact]
    public void FailedVertexFactoryPreservesThePreviousMeshAndVersion()
    {
        var builder = new TriangleMeshBuilder3D<Vector3f, bool, Failing>(3);
        builder.Vertex(Vector3f.One, false);
        var version = builder.Version;
        Assert.Throws<InvalidOperationException>(() => builder.Vertex(Vector3f.Zero, true));
        Assert.Equal(1, builder.Count);
        Assert.Equal(version, builder.Version);
        Assert.Equal(Vector3f.One, builder.Vertices[0]);
    }

    [Fact]
    public void TriangleGrowsOnceAndKeepsAllThreeMaterialsAndExtrema()
    {
        var mesh = new TriangleMeshBuilder3D<(Vector3f Position, int Material), int, Tagged>(3);
        mesh.Vertex(new(4, 3, -6), 0);
        var version = mesh.Version;
        var a = new Vector3f(-3, 1, 0);
        var b = new Vector3f(1, -4, 2);
        var c = new Vector3f(0, 5, 7);
        mesh.Triangle(a, b, c, 1, 2, 3);

        Assert.Equal(4, mesh.Count);
        Assert.Equal((a, 1), mesh.Vertices[1]);
        Assert.Equal((b, 2), mesh.Vertices[2]);
        Assert.Equal((c, 3), mesh.Vertices[3]);
        Assert.Equal(version + 3, mesh.Version);
        Assert.Equal(new Vector3f(-3, -4, -6), mesh.Min);
        Assert.Equal(new Vector3f(4, 5, 7), mesh.Max);
    }

    [Fact]
    public void FailedTriangleDoesNotPublishPartialGeometry()
    {
        var mesh = new TriangleMeshBuilder3D<Vector3f, bool, Failing>(3);
        mesh.Vertex(Vector3f.One, false);
        var version = mesh.Version;
        Assert.Throws<InvalidOperationException>(() =>
            mesh.Triangle(Vector3f.Zero, Vector3f.UnitX, Vector3f.UnitY, false, false, true));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            mesh.Triangle(Vector3f.Zero, Vector3f.UnitX, new(float.NaN), false));
        Assert.Equal(1, mesh.Count);
        Assert.Equal(version, mesh.Version);
        Assert.Equal(Vector3f.One, mesh.Min);
        Assert.Equal(Vector3f.One, mesh.Max);
    }

    [Fact]
    public void RibbonSharesCrossSectionsKeepsDepthAndCapsOnlyTheEnds()
    {
        var builder = new TriangleMeshBuilder3D<Vector3f, byte, Points>();
        builder.Ribbon([new(0, 0, 0), new(1, 0, 1), new(2, 0, 2)], 0, .2f);
        Assert.Equal(28, builder.TriangleCount);
        Assert.Equal(-.1f, builder.Min.Y, 5);
        Assert.Equal(.1f, builder.Max.Y, 5);
        Assert.Equal(0, builder.Min.Z);
        Assert.Equal(2, builder.Max.Z);
        Assert.All(builder.Vertices.ToArray(), p => Assert.True(float.IsFinite(p.X + p.Y + p.Z)));
        builder.Clear();
        builder.Ribbon([Vector3f.Zero, Vector3f.Zero, Vector3f.Zero], 0, .2f);
        Assert.All(builder.Vertices.ToArray(), p => Assert.True(float.IsFinite(p.X + p.Y + p.Z)));
    }

    [Fact]
    public void IndexedTwoDimensionalMeshCanBePlacedAndColoredInThreeDimensions()
    {
        var source = PolygonTriangulation2D.Triangulate(
            [new(0f, 0f), new(2f, 0f), new(2f, 2f), new(1f, 1f), new(0f, 2f)]);
        var builder = new TriangleMeshBuilder3D<(Vector3f Position, int Material), int, Tagged>(initialCapacity: 3);

        builder.Add(source, point => new Vector3f(point, 4f), 7);

        Assert.Equal(source.TriangleCount, builder.TriangleCount);
        Assert.Equal(source.TriangleCount * 3, builder.Count);
        Assert.All(builder.Vertices.ToArray(), vertex =>
        {
            Assert.Equal(4f, vertex.Position.Z);
            Assert.Equal(7, vertex.Material);
        });
        Assert.Equal(new Vector3f(0f, 0f, 4f), builder.Min);
        Assert.Equal(new Vector3f(2f, 2f, 4f), builder.Max);
    }

    [Fact]
    public void EllipseCanFollowANonflatSurface()
    {
        var builder = new TriangleMeshBuilder3D<Vector3f, byte, Points>(3);
        builder.Ellipse(new Vector2f(1f, 2f), new Vector2f(2f, 1f),
            point => new Vector3f(point, point.X - point.Y), 0);

        Assert.Equal(24, builder.TriangleCount);
        Assert.All(builder.Vertices.ToArray(), point => Assert.Equal(point.X - point.Y, point.Z, 5));
        Assert.Equal(-1f, builder.Min.X, 5);
        Assert.Equal(3f, builder.Max.X, 5);
    }
}
