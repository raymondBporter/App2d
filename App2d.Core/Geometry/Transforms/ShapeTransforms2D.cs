using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Transforms;

/// <summary>Transforms local shape parameters and vertex buffers, or creates uniformly scaled shape copies.</summary>
public static class ShapeTransforms2D
{
    /// <summary>The world center and radius of a posed circle.</summary>
    /// <param name="circle">The local circle.</param>
    /// <param name="pose">The local-to-world similarity.</param>
    /// <returns>The transformed center and the uniformly scaled radius.</returns>
    public static (Vector2f Center, float Radius) Circle(Circle2D circle, Similarity2D pose)
    {
        return (pose.TransformPoint(circle.Center), circle.Radius * pose.Scale);
    }

    /// <summary>The world spine and radius of a posed capsule.</summary>
    /// <param name="capsule">The local capsule.</param>
    /// <param name="pose">The local-to-world similarity.</param>
    /// <returns>The transformed endpoints and the uniformly scaled radius.</returns>
    public static (Vector2f Start, Vector2f End, float Radius) Capsule(Capsule2 capsule, Similarity2D pose)
    {
        return (pose.TransformPoint(capsule.Start), pose.TransformPoint(capsule.End), capsule.Radius * pose.Scale);
    }

    /// <summary>The world unit normal and offset of a posed half-space.</summary>
    /// <param name="halfSpace">The local half-space.</param>
    /// <param name="pose">The local-to-world similarity.</param>
    /// <returns>The normalized transformed normal and the offset of the transformed boundary point along it.</returns>
    public static (Vector2f UnitNormal, float Offset) HalfSpace(HalfSpace2D halfSpace, Similarity2D pose)
    {
        // Normals transform by (A⁻¹)ᵀ = A / Scale² for this family, so the direct direction transform is exact once normalized.
        var normal = new Direction2D(pose.TransformDirection(halfSpace.Normal)).Vector;
        var boundary = pose.TransformPoint(halfSpace.Normal * halfSpace.Offset);
        return (normal, Vector2f.Dot(boundary, normal));
    }

    /// <summary>Writes a drawing outline transformed into world space; returns zero for shapes without a single outline.</summary>
    /// <param name="shape">The local shape.</param>
    /// <param name="pose">The local-to-world similarity.</param>
    /// <param name="vertices">A caller-owned buffer large enough for the local outline.</param>
    /// <param name="roundSegments">Samples around circles and ellipses; capsules use half per cap.</param>
    public static int WriteWorldOutline(IShape2D shape, Similarity2D pose, Span<Vector2f> vertices, int roundSegments = Ellipse2D.DefaultOutlineSegments)
    {
        if (shape.GetOutlineVertCount(roundSegments) == 0)
        {
            return 0;
        }

        return shape.GetOutlineVerts(pose, vertices, roundSegments).Length;
    }

    /// <summary>
    /// Writes the world-space convex core of a shape: a point plus radius for circles, a segment plus radius for capsules,
    /// and the perimeter with zero radius for polygonal shapes. Ellipses have no polygonal core and return zero. This is the form
    /// <see cref="Distance2D.SignedDistanceBetweenConvexPolygons"/> takes; <see cref="ShapeVertices2D.GetVerts"/> exposes only exact local cores.
    /// </summary>
    /// <param name="shape">Any shape.</param>
    /// <param name="pose">The local-to-world similarity.</param>
    /// <param name="vertices">A buffer of at least <see cref="ShapeVertices2D.GetVertCount"/> entries.</param>
    /// <param name="radius">The world-space round radius of the core.</param>
    /// <returns>The number of vertices written, or 0 for shapes without a convex core.</returns>
    public static int WriteWorldConvexCore(IShape2D shape, Similarity2D pose, Span<Vector2f> vertices, out float radius)
    {
        var count = shape.GetVertCount();
        radius = 0f;
        if (count == 0)
        {
            return 0;
        }

        shape.GetVerts(vertices, out radius);

        for (var i = 0; i < count; i++)
        {
            vertices[i] = pose.TransformPoint(vertices[i]);
        }

        radius *= pose.Scale;
        return count;
    }

    /// <summary>A copy of a convex shape uniformly scaled about the origin by a positive factor.</summary>
    public static IConvexShape2D Scaled(IConvexShape2D shape, float scale)
    {
        Ensure.ThrowIfNull(shape);
        Ensure.Positive(scale);
        return shape.Scale(scale);
    }

    /// <summary>Transforms a shape into the target space of the pose.</summary>
    public static IShape2D Posed(IShape2D shape, Similarity2D pose)
    {
        Ensure.ThrowIfNull(shape);
        return shape.Transform(pose);
    }
}
