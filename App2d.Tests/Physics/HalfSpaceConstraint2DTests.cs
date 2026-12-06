using App2d.Core.Collision;
using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;

namespace App2d.Tests.Physics;

public sealed class HalfSpaceConstraint2DTests
{
    [Fact]
    public void ResolutionUsesWorldUnitsAndStopsAtContactWithATransformedPlane()
    {
        var system = new CollisionSystem2D();
        var wall = system.AddCollider(
            HalfSpace2D.Create(Vector2f.UnitX, 1),
            Similarity2D.FromTranslation(new(3, 5)).WithRotation(MathF.PI / 2).WithScale(2));
        var box = system.AddCollider(
            Rectangle2D.FromSize(2, 2),
            Similarity2D.FromTranslation(new(3, 8)).WithScale(2).WithMirrored(true));

        Assert.True(ShapeCollision2D.TryGetContact(box, wall, out var expected));
        Assert.True(HalfSpaceConstraint2D.ConstrainOutside(box, wall, out CollisionContact2D contact));
        Assert.Equal(expected, contact);
        Assert.Equal(1, contact.PenetrationDepth, 5);
        Assert.True(Vector2f.Distance(new(3, 9), box.Position) < .00001f);
        Assert.Equal(7, box.WorldBounds.Bottom, 5);
        Assert.False(HalfSpaceConstraint2D.ConstrainOutside(box, wall, out _));
    }
}
