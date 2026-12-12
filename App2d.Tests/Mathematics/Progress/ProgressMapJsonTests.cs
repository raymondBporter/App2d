using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Physics.Motion;
using App2d.Core.Timing;
using System.Text.Json;

namespace App2d.Tests.Mathematics.Progress;

public sealed class ProgressMapJsonTests
{
    [Fact]
    public void CurveDirectionAndPlaybackOptionsRoundTripIndependently()
    {
        foreach (var curve in Enum.GetValues<EasingCurve>()) AssertRoundTrip(curve);
        foreach (var direction in Enum.GetValues<EasingDirection>()) AssertRoundTrip(direction);
        foreach (var endMode in Enum.GetValues<PlaybackEndMode>()) AssertRoundTrip(endMode);
        foreach (var travel in Enum.GetValues<PlaybackDirection>()) AssertRoundTrip(travel);
        Assert.Equal("\"in-out\"", JsonSerializer.Serialize(EasingDirection.InOut));
        Assert.Equal("\"ping-pong\"", JsonSerializer.Serialize(PlaybackEndMode.PingPong));
        Assert.Equal("\"reverse\"", JsonSerializer.Serialize(PlaybackDirection.Reverse));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EasingCurve>("\"smoth\""));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EasingDirection>("0"));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PlaybackEndMode>("0"));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PlaybackDirection>("0"));
    }

    [Fact]
    public void SavedMotionKeepsIndependentSelectionsPositionsAndVelocities()
    {
        var definition = new CurveMotionDefinition2D
        {
            Curve = LineSegmentCurve2D.Create(Vector2f.Zero, new(10f, 0f)),
            DurationSeconds = 2d,
            EndMode = PlaybackEndMode.PingPong,
            Ease = EasingCurve.Cubic,
            EaseDirection = EasingDirection.InOut
        };
        var json = JsonSerializer.Serialize(definition, GeometryJson2D.JsonOptions);
        var restored = JsonSerializer.Deserialize<CurveMotionDefinition2D>(json, GeometryJson2D.JsonOptions)!;
        Assert.Equal(definition.EndMode, restored.EndMode);
        Assert.Equal(definition.Direction, restored.Direction);
        Assert.Equal(definition.Ease, restored.Ease);
        Assert.Equal(definition.EaseDirection, restored.EaseDirection);
        var motion = restored.CreateMotion(new(100f, 20f));
        var expected = new CurveMotion2D(definition.Curve, 2d,
            Easingd.Power(3).WithDirection(EasingDirection.InOut), new(100f, 20f), PlaybackEndMode.PingPong);
        foreach (var time in new[] { 0d, .25d, 1d, 2d, 2.5d, 4d, 6.25d })
        {
            Assert.Equal(expected.Position(time), motion.Position(time));
            Assert.Equal(expected.Velocity(time), motion.Velocity(time));
        }
        Assert.Equal(new Vector2f(110f, 20f), motion.Position(2d));
        Assert.Equal(Vector2f.Zero, motion.Velocity(2d));
    }

    [Theory]
    [InlineData(PlaybackDirection.Forward, 0f, 10f)]
    [InlineData(PlaybackDirection.Reverse, 10f, 0f)]
    public void OneShotDirectionHoldsItsEndpoint(PlaybackDirection direction, float start, float end)
    {
        var definition = new CurveMotionDefinition2D
        {
            Curve = LineSegmentCurve2D.Create(Vector2f.Zero, new(10f, 0f)),
            DurationSeconds = 2d,
            EndMode = PlaybackEndMode.Hold,
            Direction = direction,
            Ease = EasingCurve.Smooth
        };
        var motion = definition.CreateMotion();
        Assert.Equal(new Vector2f(start, 0f), motion.Position(0d));
        Assert.Equal(new Vector2f(end, 0f), motion.Position(2d));
        Assert.Equal(motion.Position(2d), motion.Position(10d));
        Assert.Equal(Vector2f.Zero, motion.Velocity(10d));
        Assert.Throws<ArgumentException>(() => (definition with { EndMode = PlaybackEndMode.Loop }).Validate());
    }

    [Fact]
    public void PhysicalMotionRejectsDiscontinuousCurvesAndInvalidSelections()
    {
        var curve = LineSegmentCurve2D.Create(Vector2f.Zero, Vector2f.UnitX);
        var definition = new CurveMotionDefinition2D { Curve = curve, EndMode = PlaybackEndMode.Hold, Ease = EasingCurve.Step };
        Assert.Throws<ArgumentException>(definition.Validate);
        Assert.Throws<ArgumentException>(() => new CurveMotion2D(curve, 1d, Easingd.Step, endMode: PlaybackEndMode.Hold));
        Assert.Throws<ArgumentOutOfRangeException>(() => (definition with { Ease = EasingCurve.Smooth, EndMode = (PlaybackEndMode)99 }).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => (definition with { Ease = EasingCurve.Smooth, Direction = (PlaybackDirection)99 }).Validate());
    }

    private static void AssertRoundTrip<T>(T value) => Assert.Equal(value, JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value)));
}
