using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class OneWayPlatform2DTests
{
    [Fact]
    public void VerticalEdgeDoesNotBlockHorizontalMovement()
    {
        var world = CreateWorld();
        AddOneWayPlatform(world, Vector2f.Zero, new Vector2f(32f, 8f));
        var actor = AddDynamicBox(
            world,
            new Vector2f(-21f, 0f),
            new Vector2f(10f, 24f));
        actor.LinearVelocity = new Vector2f(60f, 0f);

        world.Step(1f / 60f);

        Assert.Equal(-20f, actor.Position.X, 3);
        Assert.Equal(60f, actor.LinearVelocity.X, 3);
        Assert.Empty(world.LastContacts);
    }

    [Fact]
    public void RoundedBodyDoesNotCatchOnTopCornerWhileMovingPastVerticalEdge()
    {
        var world = CreateWorld();
        AddOneWayPlatform(world, Vector2f.Zero, new Vector2f(32f, 8f));
        var actor = world.AddBody(Circle2D.Create(5f), Similarity2D.FromTranslation(new Vector2f(-18f, 8.5f)), BodyMotionType2D.Dynamic);
        actor.Restitution = 0f;
        actor.LinearVelocity = new Vector2f(60f, 0f);

        world.Step(1f / 60f);

        Assert.Equal(new Vector2f(-17f, 8.5f), actor.Position);
        Assert.Equal(new Vector2f(60f, 0f), actor.LinearVelocity);
        Assert.Empty(world.LastContacts);
    }

    [Fact]
    public void RoundedBodyStillLandsOnTopSurface()
    {
        var world = CreateWorld();
        AddOneWayPlatform(world, Vector2f.Zero, new Vector2f(32f, 8f));
        var actor = world.AddBody(Circle2D.Create(5f), Similarity2D.FromTranslation(new Vector2f(0f, 10f)), BodyMotionType2D.Dynamic);
        actor.Restitution = 0f;
        actor.LinearVelocity = new Vector2f(0f, -120f);

        world.Step(1f / 60f);

        Assert.Equal(9f, actor.Position.Y, 3);
        Assert.Equal(0f, actor.LinearVelocity.Y, 3);
        Assert.Single(world.LastContacts);
    }

    [Fact]
    public void RoundedBodyStillPassesUpThroughPlatform()
    {
        var world = CreateWorld();
        AddOneWayPlatform(world, Vector2f.Zero, new Vector2f(32f, 8f));
        var actor = world.AddBody(Circle2D.Create(5f), Similarity2D.FromTranslation(new Vector2f(0f, -10f)), BodyMotionType2D.Dynamic);
        actor.Restitution = 0f;
        actor.LinearVelocity = new Vector2f(0f, 120f);

        world.Step(1f / 60f);

        Assert.Equal(-8f, actor.Position.Y, 3);
        Assert.Equal(120f, actor.LinearVelocity.Y, 3);
        Assert.Empty(world.LastContacts);
    }

    [Fact]
    public void OneWaySurfaceNormalWorksForAWallAsWellAsAFloor()
    {
        var blockedWorld = CreateWorld();
        var blockedWall = AddOneWayPlatform(blockedWorld, Vector2f.Zero, new Vector2f(8f, 32f));
        PlatformRules.Attach(blockedWorld).Surface(blockedWall).OneWaySurfaceNormal = Vector2f.UnitX;
        var blocked = AddDynamicBox(blockedWorld, new Vector2f(7f, 0f), new Vector2f(4f));
        blocked.LinearVelocity = new Vector2f(-120f, 0f);

        blockedWorld.Step(1f / 60f);

        Assert.Equal(6f, blocked.Position.X, 3);
        Assert.Equal(0f, blocked.LinearVelocity.X, 3);
        Assert.Single(blockedWorld.LastContacts);

        var passWorld = CreateWorld();
        var passWall = AddOneWayPlatform(passWorld, Vector2f.Zero, new Vector2f(8f, 32f));
        PlatformRules.Attach(passWorld).Surface(passWall).OneWaySurfaceNormal = Vector2f.UnitX;
        var passing = AddDynamicBox(passWorld, new Vector2f(-7f, 0f), new Vector2f(4f));
        passing.LinearVelocity = new Vector2f(120f, 0f);

        passWorld.Step(1f / 60f);

        Assert.Equal(-5f, passing.Position.X, 3);
        Assert.Equal(120f, passing.LinearVelocity.X, 3);
        Assert.Empty(passWorld.LastContacts);
    }

    [Fact]
    public void BodyRestingOnOneWayFloorDoesNotBounce()
    {
        var world = CreateWorld();
        world.Gravity = new Vector2f(0f, -100f);
        AddOneWayPlatform(world, Vector2f.Zero, new Vector2f(32f, 8f));
        var actor = AddDynamicBox(world, new Vector2f(0f, 9f), new Vector2f(10f));

        for (var frame = 0; frame < 120; frame++)
        {
            world.Step(1f / 60f);
            Assert.InRange(actor.LinearVelocity.Y, -0.001f, 0.001f);
        }

        Assert.InRange(actor.Position.Y, 8.999f, 9.001f);
        Assert.Single(world.LastContacts);
    }

    [Fact]
    public void GenericKinematicSurfaceCarriesContactButAllowsJump()
    {
        var world = CreateWorld();
        world.Gravity = new Vector2f(0f, -100f);
        var surface = world.AddBody(AxisAlignedRectangle2D.FromSize(32f, 8f), BodyMotionType2D.Kinematic);
        PlatformRules.Attach(world).Surface(surface).OneWaySurfaceNormal = Vector2f.UnitY;
        surface.TransfersContactMotion = true;
        surface.Restitution = 0f;
        var actor = AddDynamicBox(world, new Vector2f(0f, 6f), new Vector2f(4f));
        const float dt = 1f / 60f;

        world.Step(dt);
        surface.LinearVelocity = new Vector2f(30f, 0f);
        world.Step(dt);
        Assert.Equal(0.5f, actor.Position.X, 3);
        Assert.Equal(6f, actor.Position.Y, 3);

        actor.LinearVelocity = new Vector2f(0f, 30f);
        world.Step(dt);
        Assert.True(actor.Position.Y > 6f);
        Assert.True(actor.LinearVelocity.Y > 0f);
    }

    [Fact]
    public void OneWayNormalCanFaceDiagonallyOnARotatedSurface()
    {
        var world = CreateWorld();
        var normal = Vector2f.Normalize(new Vector2f(-1f, 1f));
        var surface = world.AddBody(AxisAlignedRectangle2D.FromSize(8f, 32f), Similarity2D.FromRotation(MathF.PI / 4f), BodyMotionType2D.Static);
        PlatformRules.Attach(world).Surface(surface).OneWaySurfaceNormal = normal;
        surface.Restitution = 0f;
        var actor = world.AddBody(Circle2D.Create(2f), Similarity2D.FromTranslation(normal * 20f), BodyMotionType2D.Dynamic);
        actor.Restitution = 0f;
        actor.LinearVelocity = -normal * 180f;

        world.Step(1f / 60f);

        Assert.InRange(Vector2f.Dot(actor.Position, normal), 17.999f, 18.001f);
        Assert.Single(world.LastContacts);
    }

    private static PhysicsWorld2D CreateWorld() =>
        new()
        {
            Gravity = Vector2f.Zero,
            MaxSubstepSeconds = 1f / 60f,
            PositionIterations = 4,
            VelocityIterations = 1
        };

    private static RigidBody2D AddOneWayPlatform(
        PhysicsWorld2D world,
        Vector2f position,
        Vector2f size)
    {
        var platform = world.AddBody(
            AxisAlignedRectangle2D.FromSize(size),
            Similarity2D.FromTranslation(position),
            BodyMotionType2D.Static);
        PlatformRules.Attach(world).Surface(platform).OneWaySurfaceNormal = Vector2f.UnitY;
        platform.Restitution = 0f;
        return platform;
    }

    private static RigidBody2D AddDynamicBox(
        PhysicsWorld2D world,
        Vector2f position,
        Vector2f size)
    {
        var actor = world.AddBody(
            AxisAlignedRectangle2D.FromSize(size),
            Similarity2D.FromTranslation(position),
            BodyMotionType2D.Dynamic);
        actor.Restitution = 0f;
        return actor;
    }
}
