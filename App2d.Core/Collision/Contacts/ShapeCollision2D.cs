using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Collision.Contacts;

/// <summary>
/// Contacts for finite convex shapes use the same support query as signed distances. Half-spaces have a direct
/// support-plane query; concave polygons and composites resolve independently over their convex parts.
/// </summary>
public static partial class ShapeCollision2D
{
    /// <summary>Finds the deepest contact between two colliders.</summary>
    public static bool TryGetContact(Collider2D first, Collider2D second, out CollisionContact2D contact)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        return TryGetContact(first.Shape, first.Pose, second.Shape, second.Pose, out contact);
    }

    /// <summary>Finds the deepest penetrating contact directly from shapes and their placements, without registering objects.</summary>
    public static bool TryGetContact(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out CollisionContact2D contact)
    {
        Ensure.ThrowIfNull(first);
        Ensure.ThrowIfNull(second);
        var result = Dispatch(first, firstPose, second, secondPose);
        contact = result.Contact;
        return result.HasContact;
    }

    /// <summary>Tests filled shapes in a common space. Touching counts as overlap; no contact details or object wrappers are needed.</summary>
    public static bool Overlaps(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose) =>
        ShapeDistance2D.Distance(first, firstPose, second, secondPose) == 0f;

    private readonly record struct CollisionResult(bool HasContact, CollisionContact2D Contact)
    {
        public static CollisionResult None => default;
        public static CollisionResult From(CollisionContact2D contact) => new(true, contact);
        public static CollisionResult From(ConvexQueryResult2D query) => query.SignedDistance < 0f
            ? From(new CollisionContact2D(query.PointOnSecond, query.Normal, -query.SignedDistance))
            : None;
        public CollisionResult Flipped() => HasContact ? From(Contact.Flipped()) : None;
    }

    private static CollisionResult Dispatch(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        // Query the actual perimeter for circles, rather than the internal decomposition seams.
        if (first is Circle2D circle && second is SimplePolygon2D circlePolygon)
            return CircleVsSimplePolygon(circle, firstPose, circlePolygon, secondPose);
        if (second is Circle2D otherCircle && first is SimplePolygon2D otherCirclePolygon)
            return CircleVsSimplePolygon(otherCircle, secondPose, otherCirclePolygon, firstPose).Flipped();

        if (first is SimplePolygon2D polygon)
        {
            return CompositeAgainst(polygon.ConvexPieces, firstPose, second, secondPose);
        }

        if (second is SimplePolygon2D otherPolygon)
        {
            return CompositeAgainst(otherPolygon.ConvexPieces, secondPose, first, firstPose).Flipped();
        }

        if (first is CompositeShape2D composite)
        {
            return CompositeAgainst(composite, firstPose, second, secondPose);
        }

        if (second is CompositeShape2D otherComposite)
        {
            return CompositeAgainst(otherComposite, secondPose, first, firstPose).Flipped();
        }

        if (first is HalfSpace2D firstPlane && second is ConvexShape2D secondConvex)
        {
            return CollisionResult.From(ShapeHalfSpaceQuery2D.Query(secondConvex, secondPose, firstPlane, firstPose)).Flipped();
        }

        if (second is HalfSpace2D secondPlane && first is ConvexShape2D firstConvex)
        {
            return CollisionResult.From(ShapeHalfSpaceQuery2D.Query(firstConvex, firstPose, secondPlane, secondPose));
        }

        if (first is not ConvexShape2D convexFirst || second is not ConvexShape2D convexSecond)
        {
            return CollisionResult.None;
        }

        return CollisionResult.From(ShapeConvexQuery2D.Query(convexFirst, firstPose, convexSecond, secondPose));
    }
}
