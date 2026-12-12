using App2d.Core.Geometry.Curves;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Timing;
using App2d.Core.Validation;

namespace App2d.Core.Physics.Motion;

/// <summary>Local-space translation with independent easing, direction, and end behaviour. DurationSeconds is one trip along the curve.</summary>
public sealed record CurveMotionDefinition2D
{
    public ICurve2D Curve { get; init; } = null!;
    public double DurationSeconds { get; init; } = 2d;
    public PlaybackEndMode EndMode { get; init; } = PlaybackEndMode.PingPong;
    public PlaybackDirection Direction { get; init; } = PlaybackDirection.Forward;
    public EasingCurve Ease { get; init; } = EasingCurve.Smooth;
    public EasingDirection EaseDirection { get; init; } = EasingDirection.In;

    public CurveMotion2D CreateMotion(Vector2f origin = default, float rotation = 0f)
    {
        Ensure.NotNull(Curve);
        Curve.Validate();
        var easing = Easingd.FromCurve(Ease, EaseDirection);
        Ensure.ThrowIf(easing.IsContinuous != true, "Motion paths require continuous easing.", nameof(Ease));
        return new(Curve, DurationSeconds, easing, origin, EndMode, Direction, rotation);
    }

    public void Validate() => _ = CreateMotion();
}
