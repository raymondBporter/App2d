using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Collision;

public interface ICollisionContactProvider2D
{
    bool TryGetContact(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out CollisionContact2D contact);
}
