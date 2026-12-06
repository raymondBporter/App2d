using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Distance;

/// <summary>
/// Distance and signed distance for local or posed shapes, built on <see cref="Distance2D"/>.
/// Signed distance is positive when separated, zero at contact and negative inside or overlapping;
/// for two convex solids its magnitude is the shortest translation needed to reach contact.
/// Finite convex pairs share the support-based query used by collision contacts. Curves are not polygonized.
/// </summary>
public static class ShapeDistance2D
{
    private static readonly Similarity2D IdentityPose = Similarity2D.FromTranslation(Vector2f.Zero);

    /// <summary>Signed distance from a point to a shape in the same coordinate space.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="shape">A circle, ellipse, capsule, rectangle, triangle, convex polygon or half-space.</param>
    /// <returns>Negative inside, zero on the boundary, positive outside.</returns>
    /// <exception cref="NotSupportedException">The shape is a composite or an unknown type.</exception>
    public static float SignedDistance(Vector2f point, Shape2D shape)
    {
        Ensure.ThrowIfNull(shape);
        return shape switch
        {
            Circle2D circle => Distance2D.SignedDistanceToCircle(point, circle.Center, circle.Radius),
            Ellipse2D ellipse => Distance2D.SignedDistanceToEllipse(ellipse.Frame.ToFrame(point), Vector2f.Zero, ellipse.Radii),
            Capsule2 capsule => Distance2D.SignedDistanceToCapsule(point, capsule.Start, capsule.End, capsule.Radius),
            RoundedRectangle2D rounded => Distance2D.SignedDistanceToRectangle(rounded.Frame.ToFrame(point), -rounded.InnerHalfSize, rounded.InnerHalfSize) - rounded.Radius,
            Rectangle2D rectangle => Distance2D.SignedDistanceToRectangle(rectangle.Frame.ToFrame(point), -rectangle.HalfSize, rectangle.HalfSize),
            AxisAlignedRectangle2D rectangle => Distance2D.SignedDistanceToRectangle(point, rectangle.Min, rectangle.Max),
            HalfSpace2D halfSpace => Distance2D.SignedDistanceToHalfSpace(point, halfSpace.Normal, halfSpace.Offset),
            Triangle2D or ConvexPolygon2D => SignedDistanceToPerimeter(point, shape),
            SimplePolygon2D polygon => SignedDistanceToSimplePolygon(point, polygon),
            CompositeShape2D => throw Unsupported(shape),
        };
    }

    /// <summary>Signed distance from a point to a shape; argument order does not matter.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="point">The query point.</param>
    /// <returns>Negative inside, zero on the boundary, positive outside.</returns>
    public static float SignedDistance(Shape2D shape, Vector2f point) => SignedDistance(point, shape);

    /// <summary>Distance from a point to a filled shape; zero inside. Composites take the minimum over their parts.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="shape">Any built-in shape, including composites.</param>
    /// <returns>The nonnegative distance to the filled shape.</returns>
    public static float Distance(Vector2f point, Shape2D shape)
    {
        Ensure.ThrowIfNull(shape);
        if (shape is not CompositeShape2D composite)
        {
            return Math.Max(0f, SignedDistance(point, shape));
        }

        var distance = float.PositiveInfinity;
        foreach (var part in composite.Parts)
        {
            distance = Math.Min(distance, Distance(point, part));
        }

        return distance;
    }

    /// <summary>Distance from a point to a filled shape; argument order does not matter.</summary>
    /// <param name="shape">Any built-in shape, including composites.</param>
    /// <param name="point">The query point.</param>
    /// <returns>The nonnegative distance to the filled shape.</returns>
    public static float Distance(Shape2D shape, Vector2f point) => Distance(point, shape);

    /// <summary>Signed distance between two shapes expressed in the same coordinate space.</summary>
    /// <param name="first">The first shape.</param>
    /// <param name="second">The second shape.</param>
    /// <returns>The gap when separated, or the negated minimum escape translation when overlapping.</returns>
    public static float SignedDistance(Shape2D first, Shape2D second) => SignedDistance(first, IdentityPose, second, IdentityPose);

    /// <summary>Distance between two filled shapes in the same coordinate space; zero when touching or overlapping.</summary>
    /// <param name="first">The first shape.</param>
    /// <param name="second">The second shape.</param>
    /// <returns>The nonnegative gap.</returns>
    public static float Distance(Shape2D first, Shape2D second) => Distance(first, IdentityPose, second, IdentityPose);

    /// <summary>
    /// Signed world-unit distance between two posed shapes. Supports every pairing of circles, ellipses, capsules,
    /// rectangles, triangles and convex polygons, plus any convex shape against a half-space.
    /// </summary>
    /// <param name="first">The first shape.</param>
    /// <param name="firstPose">The first local-to-world similarity.</param>
    /// <param name="second">The second shape.</param>
    /// <param name="secondPose">The second local-to-world similarity.</param>
    /// <returns>The gap when separated, or the negated minimum escape translation when overlapping.</returns>
    /// <exception cref="NotSupportedException">Composite shapes, simple polygons and half-space pairs.</exception>
    public static float SignedDistance(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        return first switch
        {
            ConvexShape2D convexFirst => second switch
            {
                ConvexShape2D convexSecond => ShapeConvexQuery2D.SignedDistance(convexFirst, firstPose, convexSecond, secondPose),
                HalfSpace2D secondPlane => ShapeHalfSpaceQuery2D.Query(convexFirst, firstPose, secondPlane, secondPose).SignedDistance,
                SimplePolygon2D or CompositeShape2D => throw Unsupported(second),
            },
            HalfSpace2D firstPlane => second switch
            {
                ConvexShape2D secondConvex => ShapeHalfSpaceQuery2D.Query(secondConvex, secondPose, firstPlane, firstPose).SignedDistance,
                HalfSpace2D => throw Unsupported(first),
                SimplePolygon2D or CompositeShape2D => throw Unsupported(second),
            },
            SimplePolygon2D or CompositeShape2D => throw Unsupported(first),
        };
    }

    /// <summary>World-unit distance between two posed filled shapes. Composites take the minimum over their parts.</summary>
    /// <param name="first">The first shape.</param>
    /// <param name="firstPose">The first local-to-world similarity.</param>
    /// <param name="second">The second shape.</param>
    /// <param name="secondPose">The second local-to-world similarity.</param>
    /// <returns>The nonnegative gap.</returns>
    public static float Distance(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        if (first is SimplePolygon2D firstPolygon)
        {
            return Distance(firstPolygon.ConvexPieces, firstPose, second, secondPose);
        }

        if (second is SimplePolygon2D secondPolygon)
        {
            return Distance(first, firstPose, secondPolygon.ConvexPieces, secondPose);
        }

        if (first is CompositeShape2D composite)
        {
            var distance = float.PositiveInfinity;
            foreach (var part in composite.Parts)
            {
                distance = Math.Min(distance, Distance(part, firstPose, second, secondPose));
            }

            return distance;
        }
        if (second is CompositeShape2D)
        {
            return Distance(second, secondPose, first, firstPose);
        }

        if (first is ConvexShape2D convexFirst && second is ConvexShape2D convexSecond)
        {
            return ShapeConvexQuery2D.Distance(convexFirst, firstPose, convexSecond, secondPose);
        }

        return Math.Max(0f, SignedDistance(first, firstPose, second, secondPose));
    }

    private static float SignedDistanceToPerimeter(Vector2f point, Shape2D shape)
    {
        var count = shape.GetOutlineVertCount();
        Span<Vector2f> vertices = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
        shape.GetOutlineVerts(vertices);
        return Distance2D.SignedDistanceToConvexPolygon(point, vertices);
    }

    private static float SignedDistanceToSimplePolygon(Vector2f point, SimplePolygon2D polygon)
    {
        var vertices = polygon.Vertices;
        var distance = float.PositiveInfinity;
        foreach (var (a, b) in MeshTopology.Edges(vertices.Length))
        {
            distance = Math.Min(distance, Distance2D.DistanceToSegment(point, vertices[a], vertices[b]));
        }

        return polygon.ContainsPoint(point) ? -distance : distance;
    }

    private static NotSupportedException Unsupported(Shape2D shape) => new($"Signed distance does not support {shape.GetType().Name} in this query. Composite unions support unsigned Distance only.");

}
