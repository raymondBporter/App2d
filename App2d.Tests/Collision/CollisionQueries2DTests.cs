using App2d.Core.Collision;
using App2d.Core.Collision.Contacts;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Physics.Queries;

namespace App2d.Tests.Collision;

public sealed class CollisionQueries2DTests
{
    [Fact]
    public void OverlappingCirclesReturnTheirPenetration()
    {
        var circle = Circle2D.Create(10f);
        var intersects = ShapeCollision2D.TryGetContact(
            circle, Similarity2D.Identity,
            circle, Similarity2D.FromTranslation(new Vector2f(15f, 0f)),
            out var contact);

        Assert.True(intersects);
        Assert.Equal(5f, contact.PenetrationDepth, 5);
        Assert.Equal(new Vector2f(-1f, 0f), contact.Normal);
    }

    [Fact]
    public void RaycastReturnsTheNearestCollider()
    {
        var system = new CollisionSystem2D();
        var farther = system.AddCollider(Circle2D.Create(2f), Similarity2D.FromTranslation(new Vector2f(10f, 0f)));
        var nearer = system.AddCollider(Circle2D.Create(2f), Similarity2D.FromTranslation(new Vector2f(5f, 0f)));
        Collider2D[] colliders = [farther, nearer];

        var found = colliders.Raycast(
            Ray2D.Create(Vector2f.Zero, Vector2f.UnitX),
            20f,
            out var hit);

        Assert.True(found);
        Assert.Same(nearer, hit.Item);
        Assert.Equal(3f, hit.Distance, 5);
        Assert.Equal(new Vector2f(3f, 0f), hit.Point);
        Assert.Equal(new Vector2f(-1f, 0f), hit.Normal);
    }

    [Fact]
    public void BodyRaycastsKeepTheNearestMatchingBodiesInDistanceOrder()
    {
        var world = new PhysicsWorld2D();
        RigidBody2D Add(float x) => world.AddBody(Circle2D.Create(1), Similarity2D.FromTranslation(new(x, 0)), BodyMotionType2D.Static);
        Add(12);
        var middle = Add(8);
        var first = Add(5);
        Add(4).IsCollider = false;
        Add(3).IsSensor = true;
        Add(2).CollisionLayer = CollisionMask.Layer(1);
        var excluded = Add(1);

        var ray = Ray2D.Create(default, Vector2f.UnitX);
        bool Include(RigidBody2D body) => body != excluded;
        Assert.True(world.Raycast(ray, 20, out var nearest, CollisionMask.DefaultLayer, false, Include));
        Assert.Same(first, nearest.Item);
        var hits = new RaycastHit2D<RigidBody2D>[2];
        Assert.Equal(2, world.RaycastAll(ray, 20, hits, CollisionMask.DefaultLayer, false, Include));
        Assert.Equal(nearest, hits[0]);
        Assert.Same(middle, hits[1].Item);
        Assert.Equal(7f, hits[1].Distance);
    }

    [Fact]
    public void RaycastHitsARotatedRectangle()
    {
        var system = new CollisionSystem2D();
        var box = system.AddCollider(Rectangle2D.FromSize(4f, 4f));
        box.Position = new Vector2f(10f, 0f);
        box.Rotation = MathF.PI / 4f;

        var found = new[] { box }.Raycast(
            Ray2D.Create(Vector2f.Zero, Vector2f.UnitX), 20f, out var hit);

        Assert.True(found);
        // The rotated box's near corner sits at x = 10 - 2âˆš2; the ray meets one
        // of its two diagonal edges, so the normal's X is -âˆš2/2 either way.
        Assert.Equal(10f - 2f * MathF.Sqrt(2f), hit.Distance, 3);
        Assert.Equal(-MathF.Sqrt(2f) / 2f, hit.Normal.X, 3);
    }
}
