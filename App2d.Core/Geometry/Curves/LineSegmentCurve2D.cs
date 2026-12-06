using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Curves;

/// <summary>A finite line segment parameterized from start to end over [0, 1].</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public readonly record struct LineSegmentCurve2D :
    ITransformable2D<LineSegmentCurve2D>,
    ICurve2D,
    ITwiceDifferentiableCurve<Vector2f, float>,
    IControlPointCurve<Vector2f, ICurve2D>,
    IPolynomialCurve2D,
    ISegment<LineSegmentCurve2D, Vector2f>,
    IInterpolatable<LineSegmentCurve2D, float>
{
    public GeometryKind Kind => GeometryKind.LineSegment;

    public LineSegmentCurve2D(Vector2f start, Vector2f end)
    {
        Start = start;
        End = end;
    }

    public Vector2f Start { get; init; }
    public Vector2f End { get; init; }

    public void Validate()
    {
        Ensure.Finite(Start);
        Ensure.Finite(End);
    }

    public static LineSegmentCurve2D Create(Vector2f start, Vector2f end) => new LineSegmentCurve2D(start, end).Validated();

    public LineSegmentCurve2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(pose.TransformPoint(Start), pose.TransformPoint(End));
    }

    ICurve2D ICurve2D.Transform(Similarity2D pose) => Transform(pose);

    public Interval<float> Domain => Interval.UnitInterval<float>();
    public Vector2f Evaluate(float amount) => Vector2f.Lerp(Start, End, amount);
    public Vector2f Derivative(float amount) => float.IsNaN(amount) ? new Vector2f(float.NaN, float.NaN) : End - Start;
    public Vector2f SecondDerivative(float amount) => Vector2f.Zero;
    public int ControlPointCount => 2;

    public Vector2f GetControlPoint(int index)
    {
        return index switch
        {
            0 => Start,
            1 => End,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }

    public ICurve2D WithControlPoints(ReadOnlySpan<Vector2f> points)
    {
        return points.Length == 2
            ? this with
            {
                Start = points[0],
                End = points[1]
            }
            : throw new InvalidDataException("Curve point count must match its definition.");
    }

    public PolynomialSpans2D GetPolynomialSpans() => new(Start, End);

    public Rect2f GetBoundingRect() => Rect2f.FromPoints(Start, End);

    public (Vector2f Center, float Radius) GetBoundingCircle() => CurveBounds2D.BoundingCircleFromBox(GetBoundingRect());

    public float Distance(Vector2f point) => Distance2D.DistanceToSegment(point, Start, End);

    /// <summary>The two ends of the segment, each of which an interpolator can drive on its own.</summary>
    public static class Channels
    {
        public static InterpolationChannel<LineSegmentCurve2D, LineSegmentCurve2D> V => InterpolationChannel<LineSegmentCurve2D, LineSegmentCurve2D>.Whole;
        public static InterpolationChannel<LineSegmentCurve2D, Vector2f> Start { get; } = new(static value => value.Start, static (value, point) => value with { Start = point });
        public static InterpolationChannel<LineSegmentCurve2D, Vector2f> End { get; } = new(static value => value.End, static (value, point) => value with { End = point });
    }

    /// <summary>Moves each end in a straight line.</summary>
    public static LineSegmentCurve2D Lerp(LineSegmentCurve2D start, LineSegmentCurve2D end, float amount) =>
        new(Vector2f.Lerp(start.Start, end.Start, amount), Vector2f.Lerp(start.End, end.End, amount));
}
