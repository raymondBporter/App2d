using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Shapes;

/// <summary>Local convex cores and drawing outlines. Span overloads write into caller-owned buffers without allocating.</summary>
public static partial class ShapeVertices2D
{
    /// <summary>Samples a placed outline into the caller's buffer without allocating or registering a spatial object.</summary>
    public static ReadOnlySpan<Vector2f> GetOutlineVerts(this Shape2D shape, Similarity2D pose, Span<Vector2f> vertices, int roundSegments = 32, int cornerSegments = 8)
    {
        var outline = shape.GetOutlineVerts(vertices, roundSegments, cornerSegments);
        for (var i = 0; i < outline.Length; i++)
        {
            vertices[i] = pose.TransformPoint(outline[i]);
        }
        return vertices[..outline.Length];
    }

    /// <summary>Allocates a drawable outline of a placed shape. Use the span overload when supplying reusable storage.</summary>
    public static Vector2f[] Outline(this Shape2D shape, Similarity2D pose, int roundSegments = 32, int cornerSegments = 8)
    {
        var vertices = new Vector2f[shape.GetOutlineVertCount(roundSegments, cornerSegments)];
        shape.GetOutlineVerts(pose, vertices, roundSegments, cornerSegments);
        return vertices;
    }

    /// <summary>
    /// The drawing outline vertex count. Rounded rectangles use four arcs with cornerSegments + 1 samples each.
    /// Half-spaces, composites and custom shapes return zero.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="roundSegments">At least three samples around a circle or ellipse; capsules use half per cap.</param>
    public static int GetOutlineVertCount(this Shape2D shape, int roundSegments = 32, int cornerSegments = 8)
    {
        Ensure.ThrowIfNull(shape);
        Ensure.GreaterThanOrEqual(roundSegments, 3);
        Ensure.Positive(cornerSegments);
        return shape switch
        {
            Circle2D or Ellipse2D => roundSegments,
            Capsule2 => 2 * (roundSegments / 2 + 1),
            RoundedRectangle2D => checked(4 * (cornerSegments + 1)),
            SimplePolygon2D polygon => polygon.Vertices.Length,
            Rectangle2D or AxisAlignedRectangle2D => 4,
            Triangle2D => 3,
            ConvexPolygon2D polygon => polygon.Vertices.Length,
            CompositeShape2D or HalfSpace2D => 0,
        };
    }

    /// <summary>Writes a local drawing outline, without a repeated closing vertex, and returns the written buffer view.</summary>
    /// <param name="shape">A built-in shape with a single finite outline, including ellipses and concave polygons.</param>
    /// <param name="vertices">A buffer of at least <see cref="GetOutlineVertCount"/> entries; extra entries are untouched.</param>
    /// <param name="roundSegments">At least three samples around a circle or ellipse; capsules use half per cap.</param>
    /// <returns>A read-only view into the caller's buffer, valid for the lifetime of that buffer.</returns>
    /// <exception cref="NotSupportedException">The shape has no single finite outline.</exception>
    public static ReadOnlySpan<Vector2f> GetOutlineVerts(this Shape2D shape, Span<Vector2f> vertices, int roundSegments = 32, int cornerSegments = 8)
    {
        var count = shape.GetOutlineVertCount(roundSegments, cornerSegments);
        if (count == 0) throw new NotSupportedException($"A {shape.Kind} has no single finite outline.");

        Ensure.ThrowIfTooShort(vertices, count);
        switch (shape)
        {
            case Circle2D circle:
                VertexGenerator2D.WriteCircle(vertices[..count], circle.Center, circle.Radius);
                break;
            case Ellipse2D ellipse:
                ellipse.WriteVertices(vertices[..count]);
                break;
            case Capsule2 capsule:
                VertexGenerator2D.WriteCapsule(vertices, capsule.Start, capsule.End, capsule.Radius, roundSegments / 2);
                break;
            case RoundedRectangle2D rounded:
                VertexGenerator2D.WriteRoundedRectangle(vertices, -rounded.HalfSize, rounded.HalfSize, rounded.Radius, cornerSegments);
                rounded.Frame.MapFromFrame(vertices[..count]);
                break;
            case SimplePolygon2D polygon:
                polygon.Vertices.CopyTo(vertices);
                break;
            default:
                // For a sharp convex polygon, the exact core is the drawing outline.
                return shape.GetVerts(vertices, out _);
        }
        return vertices[..count];
    }
}
