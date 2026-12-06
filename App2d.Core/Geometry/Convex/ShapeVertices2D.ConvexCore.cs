using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Shapes;

public static partial class ShapeVertices2D
{
    /// <summary>
    /// The exact core vertex count: one point for circles, two endpoints for capsules, inset corners for rounded
    /// rectangles, and perimeter vertices for triangles, rectangles and convex polygons.
    /// Ellipses, concave polygons, composites, half-spaces and custom shapes return zero.
    /// </summary>
    public static int GetVertCount(this Shape2D shape)
    {
        Ensure.ThrowIfNull(shape);
        return shape switch
        {
            Circle2D => 1,
            Capsule2 => 2,
            RoundedRectangle2D rounded when rounded.InnerHalfSize == Vector2f.Zero => 1,
            RoundedRectangle2D rounded when rounded.InnerHalfSize.X == 0f || rounded.InnerHalfSize.Y == 0f => 2,
            RoundedRectangle2D => 4,
            Rectangle2D => 4,
            AxisAlignedRectangle2D => 4,
            Triangle2D => 3,
            ConvexPolygon2D polygon => polygon.Vertices.Length,
            Ellipse2D or SimplePolygon2D or CompositeShape2D or HalfSpace2D => 0,
        };
    }

    /// <summary>
    /// Writes the exact local convex core and returns only the written portion of the buffer.
    /// Expanding this core by <paramref name="radius"/> gives the shape; round edges are never sampled here.
    /// </summary>
    /// <param name="shape">A built-in shape with a finite polygonal convex core.</param>
    /// <param name="vertices">A buffer of at least <see cref="GetVertCount"/> entries; extra entries are untouched.</param>
    /// <param name="radius">The local round radius, or zero for an unrounded polygon.</param>
    /// <returns>A read-only view into the caller's buffer, valid for the lifetime of that buffer.</returns>
    /// <exception cref="NotSupportedException">The shape has no exact finite polygonal convex core.</exception>
    public static ReadOnlySpan<Vector2f> GetVerts(this Shape2D shape, Span<Vector2f> vertices, out float radius)
    {
        var count = shape.GetVertCount();
        if (count == 0) throw new NotSupportedException($"A {shape.Kind} has no exact finite polygonal convex core.");

        Ensure.ThrowIfTooShort(vertices, count);
        radius = 0f;
        switch (shape)
        {
            case Circle2D circle:
                vertices[0] = circle.Center;
                radius = circle.Radius;
                break;
            case Capsule2 capsule:
                vertices[0] = capsule.Start;
                vertices[1] = capsule.End;
                radius = capsule.Radius;
                break;
            case RoundedRectangle2D rounded:
                radius = rounded.Radius;
                rounded.WriteInnerCorners(vertices);
                break;
            case Rectangle2D rectangle:
                rectangle.WriteCorners(vertices);
                break;
            case AxisAlignedRectangle2D rectangle:
                VertexGenerator2D.WriteRectangle(vertices, rectangle.Min, rectangle.Max);
                break;
            case Triangle2D triangle:
                triangle.WriteVertices(vertices);
                break;
            case ConvexPolygon2D polygon:
                polygon.Vertices.CopyTo(vertices);
                break;
        }
        return vertices[..count];
    }
}
