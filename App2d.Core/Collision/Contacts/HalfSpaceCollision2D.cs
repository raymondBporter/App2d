using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Collision.Contacts;

public static class HalfSpaceCollision2D
{
    public static bool TryGetContact(Shape2D convexShape, Similarity2D convexPose, Shape2D halfSpaceShape, Similarity2D halfSpacePose, out CollisionContact2D contact)
    {
        Ensure.ThrowIfNull(convexShape);
        Ensure.ThrowIfNull(halfSpaceShape);
        Ensure.RequireType<ConvexShape2D>(convexShape, "The constrained shape must be a finite convex shape.", nameof(convexShape));
        Ensure.RequireType<HalfSpace2D>(halfSpaceShape, "The constraint shape must be a HalfSpace2D.", nameof(halfSpaceShape));

        return ShapeCollision2D.TryGetContact(convexShape, convexPose, halfSpaceShape, halfSpacePose, out contact);
    }

    public static bool TryGetContact(Collider2D convexCollider, Collider2D halfSpaceCollider, out CollisionContact2D contact)
    {
        Ensure.ThrowIfNull(convexCollider);
        Ensure.ThrowIfNull(halfSpaceCollider);
        return TryGetContact(convexCollider.Shape, convexCollider.Pose, halfSpaceCollider.Shape, halfSpaceCollider.Pose, out contact);
    }
}
