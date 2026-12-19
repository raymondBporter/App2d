using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Physics.Motion;
using App2d.Core.Timing;

namespace App2d.Tests.Game.Simulation;

/// <summary>One-way kinematic platforms with either straight, back-and-forth travel or a supplied motion curve.</summary>
internal static class ObjectPlatforms
{
    public static ObjectPlacement2D Place(string id, Vector2f position, Vector2f travel, float speed, float width = 96f, float height = 16f) =>
        new(id, Asset(id, travel, speed, width, height), position);

    public static ObjectAsset2D Asset(string id, Vector2f travel, float speed, float width = 96f, float height = 16f) =>
        Asset(id, new CurveMotionDefinition2D
        {
            Curve = LineSegmentCurve2D.Create(Vector2f.Zero, travel),
            DurationSeconds = travel.Length() / speed,
            EndMode = PlaybackEndMode.PingPong,
            Ease = EasingCurve.Smooth
        }, width, height);

    public static ObjectAsset2D Asset(string id, CurveMotionDefinition2D motion, float width = 96f, float height = 16f) =>
        new()
        {
            Id = id,
            Name = id,
            Shapes = [new() { Shape = Rectangle2D.Create(new(-width / 2f, -height / 2f), new(width / 2f, height / 2f)), Fill = "#25d2be" }],
            Physics = new PhysicsBodySettings2D { MotionType = BodyMotionType2D.Kinematic, Restitution = 0f, TransfersContactMotion = true },
            Surface = new ObjectSurface2D { OneWayNormal = Vector2f.UnitY },
            Motion = motion
        };
}
