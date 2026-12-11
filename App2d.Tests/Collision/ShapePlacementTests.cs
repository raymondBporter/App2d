using App2d.Core.Geometry.Intersection;
using App2d.Core.Collision;
using App2d.Core.Geometry.Contacts;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Tests.Collision;

public sealed class ShapePlacementTests
{
    [Theory]
    [InlineData(0f, true, true)]
    [InlineData(1.5f, true, true)]
    [InlineData(2f, true, false)]
    [InlineData(2.01f, false, false)]
    public void OverlapIncludesTouchingWhileContactRequiresPenetration(float separation, bool overlaps, bool penetrates)
    {
        var shape = Circle2D.Create(1);
        var first = Similarity2D.FromTranslation(new(7, -3));
        var second = Similarity2D.FromTranslation(new(7 + separation, -3));
        Assert.Equal(overlaps, ShapeIntersection2D.Intersects(shape, first, shape, second));
        Assert.Equal(overlaps, ShapeIntersection2D.Intersects(shape, second, shape, first));
        Assert.Equal(penetrates, ShapeContact2D.TryGetContact(shape, first, shape, second, out _));
    }

    [Fact]
    public void DirectQueriesAgreeWithPlacedObjectsIncludingMirroringScalingAndCompositeParts()
    {
        var shape = Capsule2.Create(new(-1, -2), new(-1, 2), 1);
        var pose = Similarity2D.FromAxis(new(4, 3), Vector2f.UnitY, mirror: true, scale: 2);
        var system = new CollisionSystem2D();
        var first = system.AddCollider(shape, pose);
        var second = system.AddCollider(CompositeShape2D.Create([Circle2D.Create(2, new(4, 4)), Circle2D.Create(1, new(50, 50))]));
        Assert.True(ShapeIntersection2D.Intersects(shape, pose, second.Shape, second.Pose));
        Assert.True(first.TryGetContact(second, out var expected));
        Assert.True(ShapeContact2D.TryGetContact(shape, pose, second.Shape, second.Pose, out var actual));
        Assert.Equal(expected, actual);
        Assert.True(ShapeContact2D.TryGetContact(second.Shape, second.Pose, shape, pose, out var reversed));
        Assert.Equal(-actual.Normal, reversed.Normal);
        Assert.Equal(actual.PenetrationDepth, reversed.PenetrationDepth);
    }
}
