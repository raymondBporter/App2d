using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Curves;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Physics;
using App2d.Core.Physics.Motion;
using App2d.Core.Timing;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class LevelObjectMotionTests
{
    [Fact]
    public void PlatformReachesEachSampleThroughPhysicsAndReleasesItsBody()
    {
        var physics = new PhysicsWorld2D();
        var motion = new CurveMotionDefinition2D
        {
            Curve = Arc2D.Create(Vector2f.Zero, 10f, 0f, MathF.Tau),
            DurationSeconds = 1,
            EndMode = PlaybackEndMode.Loop,
            Ease = EasingCurve.Linear
        };

        using (var platform = Place(physics, motion))
        {
            var body = Assert.Single(physics.Bodies);
            Assert.Same(body, platform.Body);
            Assert.Equal(BodyMotionType2D.Kinematic, body.MotionType);
            Assert.Equal(new Vector2f(10, 0), body.Position);

            platform.Update(.25f);
            Assert.InRange(Vector2f.Distance(new(-40, 40), body.LinearVelocity), 0, .001f);
            physics.Step(.25f);
            Assert.InRange(Vector2f.Distance(new(0, 10), body.Position), 0, .001f);

            platform.Update(.25f);
            physics.Step(.25f);
            Assert.InRange(Vector2f.Distance(new(-10, 0), body.Position), 0, .001f);
        }
        Assert.Empty(physics.Bodies);
    }

    [Theory]
    [InlineData(EasingCurve.Smooth)]
    [InlineData(EasingCurve.Smoother)]
    [InlineData(EasingCurve.Smoothest)]
    public void PolynomialRoundoffKeepsNearEndpointKinematicUpdatesValid(EasingCurve ease)
    {
        var physics = new PhysicsWorld2D();
        var motion = new CurveMotionDefinition2D
        {
            Curve = LineSegmentCurve2D.Create(Vector2f.Zero, new(10, 0)),
            DurationSeconds = 1,
            EndMode = PlaybackEndMode.Hold,
            Ease = ease
        };
        using var platform = Place(physics, motion);
        Assert.Equal(new Vector2f(10, 0), motion.CreateMotion().Position(.9999999d));
        platform.Update(.9999999f);
        physics.Step(.9999999f);
        Assert.InRange(Vector2f.Distance(new(10, 0), platform.Position), 0, .0001f);
    }

    private static LevelObject Place(PhysicsWorld2D physics, CurveMotionDefinition2D motion) =>
        new(EntityId2D.Create(), new("lift", ObjectPlatforms.Asset("lift", motion), Vector2f.Zero),
            physics, CollisionMask.DefaultLayer, CollisionMask.All);
}
