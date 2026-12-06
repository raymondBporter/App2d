using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using System.Numerics;

namespace App2d.Tests.Geometry;

public sealed class Ray3DTests
{
    [Fact]
    public void PlaneHitsUseWorldDistancesAndRejectParallelOrBackwardHits()
    {
        var ray = Ray3D.Create(new(0, 0, 3), new(0, 0, -100));
        Assert.True(ray.TryIntersect(new Plane(0, 0, 2, 0), out var distance));
        Assert.Equal(3f, distance);
        Assert.Equal(Vector3f.Zero, ray.At(distance));
        Assert.False(ray.TryIntersect(new Plane(1, 0, 0, -1), out _));
        Assert.False(ray.TryIntersect(new Plane(0, 0, 1, -4), out _));
        Assert.False(ray.TryIntersect(new Plane(0, 0, 0, 1), out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ray3D.Create(Vector3f.Zero, Vector3f.Zero));
    }

    [Fact]
    public void TriangleHitsAreTwoSidedIncludeEdgesAndIgnoreDegenerateGeometry()
    {
        var triangle = Triangle3D.Create(new(-1, -1, 0), new(1, -1, 0), new(0, 1, 0));
        var ray = Ray3D.Create(new(0, 0, 2), -Vector3f.UnitZ);
        Assert.True(ray.TryIntersect(triangle, out var distance));
        Assert.Equal(2, distance);
        Assert.True(ray.TryIntersect(Triangle3D.Create(triangle.C, triangle.B, triangle.A), out _));
        Assert.True(Ray3D.Create(new(0, 1, 2), -Vector3f.UnitZ).TryIntersect(triangle, out _));
        Assert.False(Ray3D.Create(new(2, 0, 2), -Vector3f.UnitZ).TryIntersect(triangle, out _));
        Assert.False(Ray3D.Create(new(0, 0, -2), -Vector3f.UnitZ).TryIntersect(triangle, out _));
        Assert.False(ray.TryIntersect(Triangle3D.Create(Vector3f.Zero, Vector3f.One, Vector3f.One * 2), out _));
        Assert.False(default(Ray3D).TryIntersect(triangle, out _));
    }
}
