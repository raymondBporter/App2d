using App2d.Core.Geometry.Meshes;
using App2d.Core.Validation;
using System.Numerics;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>A spatial ray with a unit direction. Hit distances are measured from its origin in world units.</summary>
public readonly record struct Ray3D : IValidatable
{
    [JsonConstructor]
    public Ray3D(Vector3f origin, Vector3f direction)
    {
        Origin = origin;
        Direction = direction;
    }

    public Vector3f Origin { get; }
    public Vector3f Direction { get; }

    public void Validate()
    {
        Ensure.Finite(Origin);
        Ensure.NonZero(Direction);
        Ensure.LessThanOrEqual(Math.Abs(Direction.ToVector3d().Length() - 1d), 1e-5, nameof(Direction));
    }

    public static Ray3D Create(Vector3f origin, Vector3f direction)
    {
        Ensure.Finite(origin);
        Ensure.NonZero(direction);
        var wide = direction.ToVector3d();
        return new Ray3D(origin, (wide / wide.Length()).ToVector3f()).Validated();
    }

    public Vector3f At(float distance) => Origin + Direction * Ensure.NonNegative(distance);

    /// <summary>Intersects a plane Normal dot point + D = 0. Parallel rays and hits behind the origin return false.</summary>
    public bool TryIntersect(Plane plane, out float distance)
    {
        var planeNormal = Ensure.Finite(new Vector3f(plane.Normal), "plane.Normal");
        Ensure.Finite(plane.D);
        distance = 0;
        var normal = planeNormal.ToVector3d();
        var denominator = normal.Dot(Direction.ToVector3d());
        if (normal.LengthSquared() == 0 || Math.Abs(denominator) <= normal.Length() * 1e-12) return false;
        var hit = -(normal.Dot(Origin.ToVector3d()) + plane.D) / denominator;
        if (!double.IsFinite(hit) || hit < 0 || hit > float.MaxValue) return false;
        distance = (float)hit;
        return true;
    }

    /// <summary>Two-sided triangle hit, including shared edges. Degenerate triangles do not intersect.</summary>
    public bool TryIntersect(Triangle3D triangle, out float distance)
    {
        distance = 0;
        var a = triangle.A.ToVector3d();
        var first = triangle.B.ToVector3d() - a;
        var second = triangle.C.ToVector3d() - a;
        var direction = Direction.ToVector3d();
        var p = direction.Cross(second);
        var determinant = first.Dot(p);
        if (Math.Abs(determinant) <= 1e-12 * first.Length() * second.Length() || determinant == 0) return false;
        var offset = Origin.ToVector3d() - a;
        var u = offset.Dot(p) / determinant;
        if (u < 0 || u > 1) return false;
        var q = offset.Cross(first);
        var v = direction.Dot(q) / determinant;
        if (v < 0 || u + v > 1) return false;
        var hit = second.Dot(q) / determinant;
        if (!double.IsFinite(hit) || hit < 0 || hit > float.MaxValue) return false;
        distance = (float)hit;
        return true;
    }
}
