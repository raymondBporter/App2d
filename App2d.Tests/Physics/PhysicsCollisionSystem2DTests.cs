using App2d.Core.Collision;
using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;

namespace App2d.Tests.Physics;

public sealed class PhysicsCollisionSystem2DTests
{
    [Fact]
    public void BodiesRegisterWithTheInjectedCollisionSystem()
    {
        var collision = new CollisionSystem2D();
        var physics = new PhysicsWorld2D(collision);
        var body = physics.AddBody(
            Circle2D.Create(5f),
            BodyMotionType2D.Dynamic);

        Assert.Same(body.Collider, Assert.Single(collision.Colliders));
        Assert.Same(body, body.Collider.UserData);

        Assert.True(physics.RemoveBody(body));
        Assert.Empty(collision.Colliders);
    }

    /// <summary>Contacts are worked out in this order, so it is part of what makes a simulation come out the same.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void RemovingABodyLeavesTheOthersInOrder(int removed)
    {
        var physics = new PhysicsWorld2D(new CollisionSystem2D());
        RigidBody2D[] bodies = [.. Enumerable.Range(0, 3).Select(_ => physics.AddBody(Circle2D.Create(5f), BodyMotionType2D.Static))];
        RigidBody2D[] left = [.. bodies.Where((_, index) => index != removed)];

        Assert.True(physics.RemoveBody(bodies[removed]));
        Assert.Equal(left, physics.Bodies);
        Assert.Equal(left.Select(body => body.Collider), physics.CollisionSystem.Colliders);
        Assert.False(physics.RemoveBody(bodies[removed]));
        Assert.Equal(left, physics.Bodies);
    }

    [Fact]
    public void ASimulationIsTheSameStepForStepWhicheverBroadPhasesHoldItsColliders()
    {
        static List<Vector2f> Run(CollisionSystem2D collision)
        {
            var physics = new PhysicsWorld2D(collision) { Gravity = new(0f, -600f) };
            physics.AddBody(HalfSpace2D.Create(Vector2f.UnitY, 0f), BodyMotionType2D.Static);
            for (var i = 0; i < 6; i++)
            {
                physics.AddBody(Rectangle2D.FromSize(60f, 8f), Similarity2D.FromTranslation(new(i * 50f, 20f + i * 6f)), BodyMotionType2D.Static);
            }

            var bodies = new List<RigidBody2D>();
            for (var i = 0; i < 24; i++)
            {
                var shape = i % 2 == 0 ? (Shape2D)Circle2D.Create(5f + i % 3) : Rectangle2D.FromSize(10f, 8f + i % 4);
                bodies.Add(physics.AddBody(shape, Similarity2D.FromTranslation(new(i * 11f, 80f + i % 5 * 14f)), BodyMotionType2D.Dynamic));
            }

            var trace = new List<Vector2f>();
            for (var step = 0; step < 240; step++)
            {
                physics.Step(1f / 120f);
                trace.AddRange(bodies.Select(body => body.Position));
            }

            Assert.Contains(bodies, body => physics.IsTouching(body));
            return trace;
        }

        var expected = Run(new CollisionSystem2D());

        Assert.Equal(expected, Run(new CollisionSystem2D(new GridBroadPhase2D<Collider2D>(32f), new SweepAndPruneBroadPhase2D<Collider2D>())));
        Assert.Equal(expected, Run(new CollisionSystem2D(new SweepAndPruneBroadPhase2D<Collider2D>(), new BruteForceBroadPhase2D<Collider2D>())));
        Assert.Equal(expected, Run(new CollisionSystem2D(new BruteForceBroadPhase2D<Collider2D>(), new GridBroadPhase2D<Collider2D>(8f))));
    }

    [Fact]
    public void PhysicsConsumesContactsProducedByCollision()
    {
        var collision = new CollisionSystem2D();
        var physics = new PhysicsWorld2D(collision)
        {
            Gravity = Vector2f.Zero,
            PositionIterations = 1,
            VelocityIterations = 1
        };
        physics.AddBody(
            Circle2D.Create(10f),
            BodyMotionType2D.Static);
        physics.AddBody(Circle2D.Create(10f), Similarity2D.FromTranslation(new Vector2f(15f, 0f)), BodyMotionType2D.Dynamic);

        physics.Step(1f / 60f);

        Assert.Single(physics.LastContacts);
        Assert.Equal(1, collision.LastCandidatePairCount);
        Assert.Equal(1, collision.LastNarrowPhaseTestCount);
    }
}
