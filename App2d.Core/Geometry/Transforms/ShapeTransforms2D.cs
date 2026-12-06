using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Transforms;

/// <summary>Transforms local shape parameters and vertex buffers into world space without allocating shapes.</summary>
public static class ShapeTransforms2D
{
    /// <summary>The world center and radius of a posed circle.</summary>
    public static (Vector2f Center, float Radius) Circle(Circle2D circle, Similarity2D pose) =>
        (pose.TransformPoint(circle.Center), circle.Radius * pose.Scale);

    /// <summary>The world unit normal and offset of a posed half-space.</summary>
    public static (Vector2f UnitNormal, float Offset) HalfSpace(HalfSpace2D halfSpace, Similarity2D pose)
    {
        // Normals transform by (A⁻¹)ᵀ = A / Scale² for similarities, so the direct direction transform is exact once normalized.
        var normal = new Direction2D(pose.TransformDirection(halfSpace.Normal)).Vector;
        var boundary = pose.TransformPoint(halfSpace.Normal * halfSpace.Offset);
        return (normal, Vector2f.Dot(boundary, normal));
    }

    /// <summary>Writes a drawing outline transformed into world space; returns zero for shapes without a single outline.</summary>
    public static int WriteWorldOutline(Shape2D shape, Similarity2D pose, Span<Vector2f> vertices, int roundSegments = Ellipse2D.DefaultOutlineSegments)
    {
        if (shape.GetOutlineVertCount(roundSegments) == 0)
        {
            return 0;
        }

        return shape.GetOutlineVerts(pose, vertices, roundSegments).Length;
    }

    /// <summary>
    /// Writes the world-space convex core of a shape: a point plus radius for circles, a segment plus radius for capsules,
    /// and the perimeter with zero radius for polygonal shapes. Ellipses have no polygonal core and return zero.
    /// </summary>
    public static int WriteWorldConvexCore(Shape2D shape, Similarity2D pose, Span<Vector2f> vertices, out float radius)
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
}
