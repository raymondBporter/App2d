using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Collision;

public sealed class CompositeCollisionContactProvider2D(params IEnumerable<ICollisionContactProvider2D> providers) :
    ICollisionContactProvider2D
{
    public bool TryGetContact(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out CollisionContact2D contact)
    {
        foreach (var provider in providers)
        {
            if (provider.TryGetContact(first, firstPose, second, secondPose, out contact))
            {
                return true;
            }
        }

        contact = default;
        return false;
    }
}
