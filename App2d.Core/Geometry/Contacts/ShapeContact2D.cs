using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Intersection;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Contacts;

/// <summary>
/// The deepest penetrating contact between two posed shapes. Finite convex shapes use the same support query as
/// signed distances; half-spaces have a direct support-plane query; concave polygons and composites resolve
/// part by part. Touching without penetration is not a contact, and two half-spaces never report one.
/// </summary>
public static class ShapeContact2D
{
    /// <summary>Finds the deepest penetrating contact. The whole-pair bounds test belongs to the caller.</summary>
    public static bool TryGetContact(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out CollisionContact2D contact)
    {
        Ensure.NotNull(first);
        Ensure.NotNull(second);
        var result = ShapePairQuery2D.Query<ContactQuery, Result>(first, firstPose, second, secondPose);
        contact = result.Contact;
        return result.HasContact;
    }

    private readonly record struct Result(bool HasContact, CollisionContact2D Contact)
    {
        public static Result From(ConvexQueryResult2D query) => query.SignedDistance < 0f
            ? new(true, new CollisionContact2D(query.PointOnSecond, query.Normal, -query.SignedDistance))
            : default;
    }

    // One contact per pair is enough: the iterative physics loop re-collects contacts every iteration.
    private readonly struct ContactQuery : IShapePairQuery2D<Result>
    {
        public static Result None => default;
        public static bool RejectsOnBounds => true;

        public static Result Convex(ConvexShape2D first, Similarity2D firstPose, ConvexShape2D second, Similarity2D secondPose) =>
            Result.From(ShapeConvexQuery2D.Query(first, firstPose, second, secondPose));

        public static Result ConvexHalfSpace(ConvexShape2D convex, Similarity2D convexPose, HalfSpace2D halfSpace, Similarity2D halfSpacePose) =>
            Result.From(ShapeHalfSpaceQuery2D.Query(convex, convexPose, halfSpace, halfSpacePose));

        public static Result HalfSpaces(HalfSpace2D first, Similarity2D firstPose, HalfSpace2D second, Similarity2D secondPose) => default;

        public static int Compare(Result candidate, Result best) =>
            !candidate.HasContact ? -1 : !best.HasContact ? 1 : candidate.Contact.PenetrationDepth.CompareTo(best.Contact.PenetrationDepth);

        public static bool IsFinal(Result result) => false;

        public static Result Swapped(Result result) => result.HasContact ? result with { Contact = result.Contact.Flipped() } : result;

        // Query the actual perimeter for circles, rather than the internal decomposition seams.
        public static bool TryDirect(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out Result result)
        {
            if (first is Circle2D circle && second is SimplePolygon2D polygon)
            {
                result = CircleVsSimplePolygon(circle, firstPose, polygon, secondPose);
                return true;
            }
            if (second is Circle2D otherCircle && first is SimplePolygon2D otherPolygon)
            {
                result = Swapped(CircleVsSimplePolygon(otherCircle, secondPose, otherPolygon, firstPose));
                return true;
            }
            result = default;
            return false;
        }
    }

    private static Result CircleVsSimplePolygon(Circle2D circle, Similarity2D circlePose, SimplePolygon2D polygon, Similarity2D polygonPose)
    {
        var center = polygonPose.InverseTransformPoint(circlePose.TransformPoint(circle.Center));
        var radius = circle.Radius * circlePose.Scale / polygonPose.Scale;
        var closest = ClosestPoint2D.OnPolygonPerimeter(center, polygon.Vertices, out var edge);
        var distance = Vector2f.Distance(center, closest);
        var inside = polygon.ContainsPoint(center);
        var signedDistance = inside ? -distance : distance;
        if (signedDistance >= radius) return default;

        // Outside: point from the boundary toward the circle. Inside: point toward the nearest exit.
        // At a vertex, the radial normal naturally connects the neighboring faces without a seam wall.
        var localNormal = distance > 1e-7f
            ? (inside ? closest - center : center - closest) / distance
            : PolygonGeometry2D.GetOutwardEdgeNormal(polygon.Vertices, edge);
        var normal = Vector2f.Normalize(polygonPose.TransformDirection(localNormal));
        return new(true, new CollisionContact2D(polygonPose.TransformPoint(closest), normal, (radius - signedDistance) * polygonPose.Scale));
    }
}
