using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Tests.Collision;

public sealed class ShapeContactCharacterizationTests
{
    private static readonly ShapeCollisionContactProvider2D Provider = new();

    private static (Shape2D Shape, Similarity2D Pose) At(Shape2D shape, Vector2f position, float rotation = 0f) =>
        (shape, Similarity2D.FromTranslation(position).WithRotation(rotation));

    [Fact]
    public void RectangleVsHalfSpaceReportsUpNormalAndDepth()
    {
        var box = At(Rectangle2D.FromSize(10f, 10f), new Vector2f(0f, -3f));
        var ground = At(HalfSpace2D.Create(Vector2f.UnitY, 0f), Vector2f.Zero);

        Assert.True(Provider.TryGetContact(box.Shape, box.Pose, ground.Shape, ground.Pose, out var contact));
        Assert.Equal(1f, contact.Normal.Y, 3);
        Assert.Equal(8f, contact.PenetrationDepth, 3);

        Assert.True(Provider.TryGetContact(ground.Shape, ground.Pose, box.Shape, box.Pose, out var flipped));
        Assert.Equal(-1f, flipped.Normal.Y, 3);
        Assert.Equal(8f, flipped.PenetrationDepth, 3);
    }

    [Fact]
    public void CapsuleVsHalfSpaceReportsDepthFromDeepestPoint()
    {
        var capsule = At(Capsule2.Create(new Vector2f(0f, -2f), new Vector2f(0f, 2f), 1f), new Vector2f(0f, 1f));
        var ground = At(HalfSpace2D.Create(Vector2f.UnitY, 0f), Vector2f.Zero);

        Assert.True(Provider.TryGetContact(capsule.Shape, capsule.Pose, ground.Shape, ground.Pose, out var contact));
        Assert.Equal(1f, contact.Normal.Y, 3);
        Assert.Equal(2f, contact.PenetrationDepth, 3);
    }

    [Fact]
    public void CircleVsHalfSpaceContactPointLiesOnTheBoundary()
    {
        var circle = At(Circle2D.Create(2f), new Vector2f(5f, 1f));
        var ground = At(HalfSpace2D.Create(Vector2f.UnitY, 0f), Vector2f.Zero);

        Assert.True(Provider.TryGetContact(circle.Shape, circle.Pose, ground.Shape, ground.Pose, out var contact));
        Assert.Equal(0f, contact.Point.Y, 3);
        Assert.Equal(1f, contact.PenetrationDepth, 3);
    }

    [Fact]
    public void OverlappingCapsulesResolveAlongTheShortestAxis()
    {
        var first = At(Capsule2.Create(new Vector2f(-2f, 0f), new Vector2f(2f, 0f), 1f), Vector2f.Zero);
        var second = At(Capsule2.Create(new Vector2f(-2f, 0f), new Vector2f(2f, 0f), 1f), new Vector2f(0f, 1.5f));

        Assert.True(Provider.TryGetContact(first.Shape, first.Pose, second.Shape, second.Pose, out var contact));
        Assert.Equal(0f, contact.Normal.X, 3);
        Assert.Equal(-1f, contact.Normal.Y, 3);
        Assert.Equal(0.5f, contact.PenetrationDepth, 3);
    }

    [Fact]
    public void MirroredCapsuleStillCollides()
    {
        var capsuleShape = Capsule2.Create(new Vector2f(-1f, -2f), new Vector2f(-1f, 2f), 1f);
        var capsulePose = Similarity2D.FlipX; // player facing flip
        var wall = At(Rectangle2D.FromSize(2f, 10f), new Vector2f(2.5f, 0f));

        Assert.True(Provider.TryGetContact(capsuleShape, capsulePose, wall.Shape, wall.Pose, out var contact));
        Assert.True(contact.PenetrationDepth > 0.4f);
    }

    [Fact]
    public void UniformlyScaledCircleUsesScaledRadius()
    {
        var circle = Circle2D.Create(1f);
        var circlePose = Similarity2D.FromScale(3f);
        var other = At(Circle2D.Create(1f), new Vector2f(3.5f, 0f));

        Assert.True(Provider.TryGetContact(circle, circlePose, other.Shape, other.Pose, out var contact));
        Assert.Equal(0.5f, contact.PenetrationDepth, 3);
    }

    [Fact]
    public void DegenerateDefaultPoseOnACollidableThrows()
    {
        var circle = Circle2D.Create(1f);
        var other = At(Circle2D.Create(1f), new Vector2f(1f, 0f));

        Assert.Throws<ArgumentOutOfRangeException>(() => Provider.TryGetContact(circle, default, other.Shape, other.Pose, out _));
    }

    [Fact]
    public void RotatedRectangleVsRectangleFindsMtv()
    {
        var first = At(Rectangle2D.FromSize(4f, 4f), Vector2f.Zero);
        var second = At(Rectangle2D.FromSize(4f, 4f), new Vector2f(3.5f, 0f), MathF.PI / 4f);

        Assert.True(Provider.TryGetContact(first.Shape, first.Pose, second.Shape, second.Pose, out var contact));
        Assert.True(contact.PenetrationDepth > 0f);
        Assert.True(MathF.Abs(contact.Normal.Length() - 1f) < 0.001f);
    }
}
