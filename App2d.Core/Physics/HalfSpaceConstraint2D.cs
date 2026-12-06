using App2d.Core.Collision;
using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Physics;

/// <summary>Moves a convex shape or collider out of a half-space using its minimum translation.</summary>
public static class HalfSpaceConstraint2D
{
    public static bool ConstrainOutside(Shape2D convexShape, ref Similarity2D convexPose, Shape2D halfSpaceShape, Similarity2D halfSpacePose, out CollisionContact2D contact)
    {
        if (!HalfSpaceCollision2D.TryGetContact(convexShape, convexPose, halfSpaceShape, halfSpacePose, out contact))
        {
            return false;
        }

        convexPose = convexPose.Translated(contact.MinimumTranslationVector);
        return true;
    }

    public static bool ConstrainOutside(Collider2D convexCollider, Collider2D halfSpaceCollider, out CollisionContact2D contact)
    {
        if (!HalfSpaceCollision2D.TryGetContact(convexCollider, halfSpaceCollider, out contact))
        {
            return false;
        }

        convexCollider.Position += contact.MinimumTranslationVector;
        return true;
    }
}
