namespace App2d.Core.Geometry.Curves;

public readonly partial record struct QuadraticBezier2D
{
    /// <summary>The three points of the curve, each of which an interpolator can drive on its own.</summary>
    public static class Channels
    {
        public static InterpolationChannel<QuadraticBezier2D, QuadraticBezier2D> V => InterpolationChannel<QuadraticBezier2D, QuadraticBezier2D>.Whole;
        public static InterpolationChannel<QuadraticBezier2D, Vector2f> Start { get; } = new(static value => value.Start, static (value, point) => value with { Start = point });
        public static InterpolationChannel<QuadraticBezier2D, Vector2f> Control { get; } = new(static value => value.Control, static (value, point) => value with { Control = point });
        public static InterpolationChannel<QuadraticBezier2D, Vector2f> End { get; } = new(static value => value.End, static (value, point) => value with { End = point });
    }

    /// <summary>Moves each of the three points in a straight line.</summary>
    public static QuadraticBezier2D Lerp(QuadraticBezier2D start, QuadraticBezier2D end, float amount)
    {
        return new(Vector2f.Lerp(start.Start, end.Start, amount), Vector2f.Lerp(start.Control, end.Control, amount), Vector2f.Lerp(start.End, end.End, amount));
    }
}
