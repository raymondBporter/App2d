using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Physics;
using App2d.Core.Physics.Motion;
using App2d.Core.Timing;

namespace App2d.Tests.Game.Simulation;

public sealed class KinematicEntity2DTests
{
    [Fact]
    public void MotionRotatesTheLocalStartAndVelocityAboutThePlacementOrigin()
    {
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(new(2f, 3f), new(12f, 3f)),
            2d, ProgressMapd.Linear, new(50f, 40f), PlaybackEndMode.Hold, rotation: MathF.PI / 2f);

        Assert.Equal(new Vector2f(47f, 42f), motion.Position(0d), new Vector2Tolerance(.0001f));
        Assert.Equal(new Vector2f(0f, 5f), motion.Velocity(1d), new Vector2Tolerance(.0001f));
    }

    [Fact]
    public void CustomMotionDrivesAnyShapeThroughKinematicPhysics()
    {
        var physics = new PhysicsWorld2D { Gravity = Vector2f.Zero };
        var motion = new OrbitMotion();
        using var entity = new KinematicEntity2D(EntityId2D.Create(), physics,
            Circle2D.Create(2f), motion, collisionLayer: CollisionMask.DefaultLayer, collisionMask: CollisionMask.All);

        Assert.Equal(BodyMotionType2D.Kinematic, entity.Body.MotionType);
        Assert.Equal(new Vector2f(10f, 0f), entity.Body.Position);
        var displacement = entity.Update(0.25f);
        Assert.Equal(new Vector2f(-10f, 10f), displacement, new Vector2Tolerance(0.001f));
        physics.Step(0.25f);
        Assert.Equal(new Vector2f(0f, 10f), entity.Body.Position, new Vector2Tolerance(0.001f));
        Assert.Equal(0.25d, entity.TimeSeconds);
        Assert.Equal(new Vector2f(-20f * MathF.PI, 0f), entity.MotionVelocity,
            new Vector2Tolerance(0.001f));
        entity.Update(0.25f);
        physics.Step(0.25f);
        Assert.Equal(new Vector2f(-10f, 0f), entity.Body.Position,
            new Vector2Tolerance(0.001f));
        entity.Dispose();
        Assert.DoesNotContain(entity.Body, physics.Bodies);
    }

    [Fact]
    public void PingPongMotionReflectsAtEndpointsForArbitrarySampleTimes()
    {
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(Vector2f.Zero, new Vector2f(10f, 0f)), 2.5d);
        Assert.Equal(new Vector2f(8f, 0f), motion.Position(2d));
        Assert.Equal(new Vector2f(10f, 0f), motion.Position(2.5d));
        Assert.Equal(new Vector2f(-4f, 0f), motion.Velocity(2.5d));
        Assert.Equal(new Vector2f(8f, 0f), motion.Position(3d));
        Assert.Equal(Vector2f.Zero, motion.Position(5d));
        Assert.Equal(new Vector2f(4f, 0f), motion.Velocity(5d));
    }

    [Theory]
    [InlineData("smooth", 1.5625f)]
    [InlineData("smoother", 1.03515625f)]
    [InlineData("smoothest", .70556640625f)]
    public void EasedPingPongCurveHasContinuousPositionAndZeroTurnaroundSpeed(string kind, float quarterPosition)
    {
        var easing = kind switch
        {
            "smoother" => Easingd.Smoother,
            "smoothest" => Easingd.Smoothest,
            _ => Easingd.Smooth
        };
        var motion = new CurveMotion2D(
            LineSegmentCurve2D.Create(Vector2f.Zero, new Vector2f(10f, 0f)),
            1d,
            easing);

        Assert.Equal(Vector2f.Zero, motion.Position(0d));
        Assert.Equal(new Vector2f(10f, 0f), motion.Position(1d));
        Assert.Equal(Vector2f.Zero, motion.Position(2d));
        Assert.Equal(Vector2f.Zero, motion.Position(4d));
        Assert.Equal(new Vector2f(quarterPosition, 0f), motion.Position(0.25d));
        Assert.Equal(Vector2f.Zero, motion.Velocity(1d));
        Assert.Equal(Vector2f.Zero, motion.Velocity(2d));
        Assert.Equal(motion.Position(0.4d), motion.Position(4.4d), new Vector2Tolerance(0.0001f));
    }

    [Fact]
    public void ClosedArcCanLoopWithoutChangingTheMotionDriver()
    {
        var motion = new CurveMotion2D(Arc2D.Create(Vector2f.Zero, 10f, 0f, 2f * MathF.PI),
            4d, ProgressMapd.Linear, endMode: PlaybackEndMode.Loop);

        Assert.Equal(new Vector2f(10f, 0f), motion.Position(0d), new Vector2Tolerance(0.0001f));
        Assert.Equal(new Vector2f(0f, 10f), motion.Position(1d), new Vector2Tolerance(0.0001f));
        Assert.Equal(motion.Position(0d), motion.Position(4d), new Vector2Tolerance(0.0001f));
        Assert.Equal(new Vector2f(0f, 5f * MathF.PI), motion.Velocity(0d),
            new Vector2Tolerance(0.0001f));
    }

    [Fact]
    public void OpenCurveCannotWrapToItsStartWithoutPingPong()
    {
        var line = LineSegmentCurve2D.Create(Vector2f.Zero, new Vector2f(10f, 0f));
        Assert.Throws<ArgumentException>(() => new CurveMotion2D(line, 4d, ProgressMapd.Linear, endMode: PlaybackEndMode.Loop));
    }

    [Theory]
    [InlineData(EasingCurve.Smooth)]
    [InlineData(EasingCurve.Smoother)]
    [InlineData(EasingCurve.Smoothest)]
    public void PolynomialRoundoffKeepsNearEndpointKinematicUpdatesValid(EasingCurve curve)
    {
        var physics = new PhysicsWorld2D();
        var progress = Easingd.FromCurve(curve);
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(Vector2f.Zero, new(10, 0)), 1, progress, endMode: PlaybackEndMode.Hold);
        using var entity = new KinematicEntity2D(EntityId2D.Create(), physics, Circle2D.Create(1), motion, CollisionMask.DefaultLayer, CollisionMask.All);

        Assert.Equal(new Vector2f(10, 0), motion.Position(.9999999d));
        Assert.Equal(new Vector2f(10, 0), entity.Update(.9999999f));
        physics.Step(.9999999f);
        Assert.Equal(new Vector2f(10, 0), entity.Body.Position, new Vector2Tolerance(.0001f));
    }

    [Theory]
    [InlineData(1.0000000000000004d)]
    [InlineData(-4.440892098500626e-16d)]
    [InlineData(1.00000001d)]
    [InlineData(-.00000001d)]
    [InlineData(1.2d)]
    [InlineData(-.2d)]
    [InlineData(1.5d)]
    [InlineData(-.5d)]
    public void LooseSanityGuardPreservesRoundoffAndIntentionalOvershoot(double sampledProgress)
    {
        var progress = new ProgressMapd(phase => phase is 0d or 1d ? phase : sampledProgress, _ => 1d);
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(Vector2f.Zero, new(10f, 0f)), 1d, progress, endMode: PlaybackEndMode.Hold);
        Assert.Equal(new Vector2f((float)sampledProgress * 10f, 0f), motion.Position(.25d), new Vector2Tolerance(.00001f));
        Assert.Equal(new Vector2f(10f, 0f), motion.Velocity(.25d));
    }

    [Theory]
    [InlineData(1.5000000000000002d)]
    [InlineData(-.5000000000000001d)]
    [InlineData(2d)]
    [InlineData(-1d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void MajorOvershootAndNonfiniteProgressRemainInvalid(double sampledProgress)
    {
        var progress = new ProgressMapd(phase => phase is 0d or 1d ? phase : sampledProgress, _ => 1d);
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(Vector2f.Zero, new(10, 0)), 1, progress, endMode: PlaybackEndMode.Hold);
        Assert.Throws<ArgumentOutOfRangeException>(() => { motion.Position(.25); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { motion.Velocity(.25); });
    }

    [Fact]
    public void OvershootCanReturnToTheEndpointWithoutFlatteningItsVelocity()
    {
        var progress = new ProgressMapd(x => x + .4d * Math.Sin(Math.PI * x), x => 1d + .4d * Math.PI * Math.Cos(Math.PI * x));
        var motion = new CurveMotion2D(LineSegmentCurve2D.Create(Vector2f.Zero, new(10f, 0f)), 1d, progress, endMode: PlaybackEndMode.Hold);
        Assert.True(motion.Position(.9d).X > 10f);
        Assert.True(motion.Velocity(.9d).X < 0f);
        Assert.Equal(new Vector2f(10f, 0f), motion.Position(1d));
        Assert.Equal(Vector2f.Zero, motion.Velocity(1d));
    }

    [Fact]
    public void OvershootExtendsCurvesAlongEndpointTangentsWithMatchingVelocity()
    {
        var curve = Arc2D.Create(Vector2f.Zero, 10f, 0f, MathF.PI / 2f);
        var motion = new CurveMotion2D(curve, 1d, new ProgressMapd(x => 1.2d * x, _ => 1.2d), endMode: PlaybackEndMode.Hold);
        var expected = curve.Evaluate(1f) + curve.Derivative(1f) * .08f;
        Assert.Equal(expected, motion.Position(.9d), new Vector2Tolerance(.00001f));
        Assert.Equal(curve.Derivative(1f) * 1.2f, motion.Velocity(.9d));
        var difference = (motion.Position(.9001d) - motion.Position(.8999d)) / .0002f;
        Assert.Equal(motion.Velocity(.9d), difference, new Vector2Tolerance(.01f));
    }

    private sealed class OrbitMotion : IKinematicMotion2D
    {
        public Vector2f Position(double seconds)
        {
            var angle = (float)(seconds * Math.PI * 2d);
            return new Vector2f(MathF.Cos(angle), MathF.Sin(angle)) * 10f;
        }

        public Vector2f Velocity(double seconds)
        {
            var angle = (float)(seconds * Math.PI * 2d);
            return new Vector2f(-MathF.Sin(angle), MathF.Cos(angle)) * (20f * MathF.PI);
        }
    }

    private sealed class Vector2Tolerance(float tolerance) : IEqualityComparer<Vector2f>
    {
        public bool Equals(Vector2f first, Vector2f second) =>
            Vector2f.Distance(first, second) <= tolerance;

        public int GetHashCode(Vector2f value) => value.GetHashCode();
    }
}
