using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Curves;

/// <summary>A quadratic Bezier curve over normalized progress [0, 1].</summary>
public readonly partial record struct QuadraticBezier2D : ICurve2D, ITwiceDifferentiableCurve<Vector2f, float>, IControlPointCurve<Vector2f, ICurve2D>, IPolynomialCurve2D, IInterpolatable<QuadraticBezier2D, float>, ISimilarityTransformable2D<QuadraticBezier2D>
{
    public GeometryKind Kind => GeometryKind.QuadraticBezier;

    public QuadraticBezier2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Builder.Create(pose.TransformPoint(Start), pose.TransformPoint(Control), pose.TransformPoint(End));
    }

    ICurve2D ICurve2D.Transform(Similarity2D pose) => Transform(pose);

    public Interval<float> Domain => Interval.UnitInterval<float>();

    public QuadraticBezier2D(Vector2f start, Vector2f control, Vector2f end)
    {
        Start = start;
        Control = control;
        End = end;
    }

    public Vector2f Start { get; init; }
    public Vector2f Control { get; init; }
    public Vector2f End { get; init; }

    public Vector2f Evaluate(float amount) =>
        BezierMath.Quadratic(Start, Control, End, amount);

    public Vector2f Derivative(float amount) =>
        BezierMath.QuadraticDerivative(Start, Control, End, amount);

    public Vector2f SecondDerivative(float amount) => BezierMath.QuadraticSecondDerivative<Vector2f, float>(Start, Control, End);

    public int ControlPointCount => 3;
    public Vector2f GetControlPoint(int index) => index switch { 0 => Start, 1 => Control, 2 => End, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
    public ICurve2D WithControlPoints(ReadOnlySpan<Vector2f> points) => points.Length == 3 ? this with { Start = points[0], Control = points[1], End = points[2] } : throw new InvalidDataException("Curve point count must match its definition.");

    public PolynomialSpans2D GetPolynomialSpans() => new(Start, Control, End);

    public float Distance(Vector2f point) =>
        (float)Math.Sqrt(CurveDistance2D.QuadraticDistanceSquared(point.ToVector2d(), Start.ToVector2d(), Control.ToVector2d(), End.ToVector2d(), 0, 1));
}
