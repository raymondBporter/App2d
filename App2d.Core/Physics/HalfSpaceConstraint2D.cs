using App2d.Core.Collision;
using App2d.Core.Geometry.Contacts;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Physics;

/// <summary>Moves a convex shape or collider out of a half-space using its minimum translation.</summary>
public static class HalfSpaceConstraint2D
{
    public static bool ConstrainOutside(Shape2D convexShape, ref Similarity2D convexPose, Shape2D halfSpaceShape, Similarity2D halfSpacePose, out CollisionContact2D contact)
    {
        Ensure.NotNull(convexShape);
        Ensure.NotNull(halfSpaceShape);
        Ensure.RequireType<ConvexShape2D>(convexShape, "The constrained shape must be a finite convex shape.", nameof(convexShape));
        Ensure.RequireType<HalfSpace2D>(halfSpaceShape, "The constraint shape must be a HalfSpace2D.", nameof(halfSpaceShape));
        if (!ShapeContact2D.TryGetContact(convexShape, convexPose, halfSpaceShape, halfSpacePose, out contact))
        {
            return false;
        }

        convexPose = convexPose.Translated(contact.MinimumTranslationVector);
        return true;
    }

    public static bool ConstrainOutside(Collider2D convexCollider, Collider2D halfSpaceCollider, out CollisionContact2D contact)
    {
        Ensure.NotNull(convexCollider);
        Ensure.NotNull(halfSpaceCollider);
        var pose = convexCollider.Pose;
        if (!ConstrainOutside(convexCollider.Shape, ref pose, halfSpaceCollider.Shape, halfSpaceCollider.Pose, out contact))
        {
            return false;
        }

        convexCollider.Position += contact.MinimumTranslationVector;
        return true;
    }
}
