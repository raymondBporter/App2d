using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Distance;

/// <summary>
/// Distance and signed distance for local or posed shapes in the closed <see cref="Shape2D"/> hierarchy.
/// Unsigned <see cref="Distance(Shape2D, Shape2D)"/> supports all 11 × 11 shape pairings symmetrically;
/// <see cref="SignedDistance(Shape2D, Shape2D)"/> supports all convex–convex and convex–half-space pairs.
/// </summary>
public static class ShapeDistance2D
{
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

    public static float SignedDistance(Shape2D shape, Vector2f point) => SignedDistance(point, shape);

    public static float Distance(Vector2f point, Shape2D shape)
    {
        Ensure.ThrowIfNull(shape);
        return shape switch
        {
            CompositeShape2D composite => DistancePointToComposite(point, composite),
            ConvexShape2D or SimplePolygon2D or HalfSpace2D => Math.Max(0f, SignedDistance(point, shape)),
        };
    }

    public static float Distance(Shape2D shape, Vector2f point) => Distance(point, shape);

    public static float SignedDistance(Vector2f worldPoint, Shape2D shape, Similarity2D pose)
    {
        Ensure.ThrowIfNull(shape);
        pose.Validate();
        return SignedDistance(pose.InverseTransformPoint(worldPoint), shape) * pose.Scale;
    }

    public static float SignedDistance(Shape2D shape, Similarity2D pose, Vector2f worldPoint) =>
        SignedDistance(worldPoint, shape, pose);

    public static float Distance(Vector2f worldPoint, Shape2D shape, Similarity2D pose)
    {
        Ensure.ThrowIfNull(shape);
        pose.Validate();
        return Distance(pose.InverseTransformPoint(worldPoint), shape) * pose.Scale;
    }

    public static float Distance(Shape2D shape, Similarity2D pose, Vector2f worldPoint) =>
        Distance(worldPoint, shape, pose);

    public static float SignedDistance(Shape2D first, Shape2D second) =>
        SignedDistance(first, Similarity2D.Identity, second, Similarity2D.Identity);

    public static float Distance(Shape2D first, Shape2D second) =>
        Distance(first, Similarity2D.Identity, second, Similarity2D.Identity);

    public static float SignedDistance(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        firstPose.Validate();
        secondPose.Validate();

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

    public static float Distance(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        firstPose.Validate();
        secondPose.Validate();

        return first switch
        {
            ConvexShape2D convexFirst => second switch
            {
                ConvexShape2D convexSecond => ShapeConvexQuery2D.Distance(convexFirst, firstPose, convexSecond, secondPose),
                HalfSpace2D secondPlane => Math.Max(0f, ShapeHalfSpaceQuery2D.Query(convexFirst, firstPose, secondPlane, secondPose).SignedDistance),
                SimplePolygon2D secondPolygon => Distance(convexFirst, firstPose, secondPolygon.ConvexPieces, secondPose),
                CompositeShape2D secondComposite => DistanceToComposite(secondComposite, secondPose, convexFirst, firstPose),
            },
            HalfSpace2D firstPlane => second switch
            {
                ConvexShape2D secondConvex => Math.Max(0f, ShapeHalfSpaceQuery2D.Query(secondConvex, secondPose, firstPlane, firstPose).SignedDistance),
                HalfSpace2D secondPlane => DistanceBetweenHalfSpaces(firstPlane, firstPose, secondPlane, secondPose),
                SimplePolygon2D secondPolygon => Distance(firstPlane, firstPose, secondPolygon.ConvexPieces, secondPose),
                CompositeShape2D secondComposite => DistanceToComposite(secondComposite, secondPose, firstPlane, firstPose),
            },
            SimplePolygon2D firstPolygon => Distance(firstPolygon.ConvexPieces, firstPose, second, secondPose),
            CompositeShape2D firstComposite => DistanceToComposite(firstComposite, firstPose, second, secondPose),
        };
    }

    private static float DistancePointToComposite(Vector2f point, CompositeShape2D composite)
    {
        var distance = float.PositiveInfinity;
        foreach (var part in composite.Parts)
        {
            distance = Math.Min(distance, Distance(point, part));
        }
        return distance;
    }

    private static float DistanceToComposite(CompositeShape2D composite, Similarity2D compositePose, Shape2D other, Similarity2D otherPose)
    {
        var distance = float.PositiveInfinity;
        foreach (var part in composite.Parts)
        {
            distance = Math.Min(distance, Distance(part, compositePose, other, otherPose));
            if (distance == 0f) break;
        }
        return distance;
    }

    private static float DistanceBetweenHalfSpaces(HalfSpace2D first, Similarity2D firstPose, HalfSpace2D second, Similarity2D secondPose)
    {
        var (n1, d1) = ShapeTransforms2D.HalfSpace(first, firstPose);
        var (n2, d2) = ShapeTransforms2D.HalfSpace(second, secondPose);
        // Two half-spaces in 2D are disjoint only when their outward normals are anti-parallel and -(d1 + d2) > 0.
        if (Math.Abs(n1.ToVector2d().Cross(n2.ToVector2d())) <= 1e-6 && Vector2f.Dot(n1, n2) < 0f)
        {
            return Math.Max(0f, (float)(-((double)d1 + d2)));
        }

        return 0f;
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

    private static NotSupportedException Unsupported(Shape2D shape) =>
        new($"Signed distance does not support {shape.GetType().Name} in this query. Use unsigned Distance instead.");
}
