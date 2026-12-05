using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Curves;

/// <summary>
/// Straight spans joined by quadratic Bezier fillets. Progress follows the original polyline's XY length,
/// not the shortened curve's arc length. Each corner trims at most 48% of either adjacent span, so fillets
/// cannot overlap. Repeated points and exact reversals remain finite; an exact reversal has no unique tangent.
/// </summary>
public readonly partial record struct RoundedPolylineCurve2D : ICurve2D, ITwiceDifferentiableCurve<Vector2f, float>, IControlPointCurve<Vector2f, ICurve2D>, IPolynomialCurve2D, ISimilarityTransformable2D<RoundedPolylineCurve2D>
{
    public GeometryKind Kind => GeometryKind.RoundedPolyline;

    public RoundedPolylineCurve2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Builder.Create(VertexTransforms2D.Transform(Points, pose), Softness);
    }

    ICurve2D ICurve2D.Transform(Similarity2D pose) => Transform(pose);

    public Interval<float> Domain => Interval.UnitInterval<float>();

    private readonly Vector2f[]? _points;
    private readonly float[]? _distance, _trim;
    private readonly float _softness = 1;

    public RoundedPolylineCurve2D(IEnumerable<Vector2f> points, float softness = 1)
    {
        _points = points?.ToArray();
        _softness = softness;
        (_distance, _trim) = Measure(_points, softness);
    }

    public ReadOnlySpan<Vector2f> Points
    {
        get => _points;
        init
        {
            _points = value.ToArray();
            (_distance, _trim) = Measure(_points, _softness);
        }
    }

    public float Softness
    {
        get => _softness;
        init
        {
            _softness = value;
            (_distance, _trim) = Measure(_points, value);
        }
    }

    /// <summary>The curve's own maths, over the arrays it owns.</summary>
    private Borrowed Core => new(_points, _distance, _trim);

    private float Length => Core.Length;

    private static (float[] Distance, float[] Trim) Measure(Vector2f[]? points, float softness)
    {
        if (points is null || points.Length < 2)
        {
            return ([], []);
        }

        var distance = new float[points.Length];
        var trim = new float[points.Length];
        Measure(points, softness, distance, trim);
        return (distance, trim);
    }

    internal enum SpanKind { Point, Line, Corner }
    internal readonly record struct SampleLocation(int Index, float Fraction, SpanKind Kind, float Before = 0, float After = 0);

    private SampleLocation Locate(float amount) => Core.Locate(amount);

    private (float Before, float After) CornerFractions(int index) => Core.CornerFractions(index);

    private QuadraticBezier2D Corner(int index)
    {
        var (before, after) = CornerFractions(index);
        return Corner(index, before, after);
    }

    private QuadraticBezier2D Corner(int index, float before, float after) => Core.Corner(index, before, after);

    private SampleLocation LocateSample(float amount) => Core.LocateSample(amount);

    public Vector2f Evaluate(float amount) => Evaluate(LocateSample(amount));

    private Vector2f Evaluate(SampleLocation sample) => Core.Evaluate(sample);

    public Vector2f Derivative(float amount)
    {
        var points = Points;
        var sample = Locate(amount);
        var i = sample.Index;
        if (sample.Kind == SpanKind.Corner)
        {
            return Corner(i, sample.Before, sample.After).Derivative(sample.Fraction) * (Length / (2 * _trim![i]));
        }

        var span = _distance![i + 1] - _distance[i];
        return span > 1e-8f ? (points[i + 1] - points[i]) * (Length / span) : Vector2f.Zero;
    }

    public int ControlPointCount => Points.Length;
    public Vector2f GetControlPoint(int index) => Points[index];
    public ICurve2D WithControlPoints(ReadOnlySpan<Vector2f> points) => points.Length == Points.Length ? this with { Points = points } : throw new InvalidDataException("Curve point count must match its definition.");

    /// <summary>Zero on the straight parts; in a corner, the fillet's constant second derivative scaled to this parameter.</summary>
    public Vector2f SecondDerivative(float amount)
    {
        var sample = Locate(amount);
        if (sample.Kind != SpanKind.Corner) return Vector2f.Zero;
        var scale = Length / (2 * _trim![sample.Index]);
        return Corner(sample.Index, sample.Before, sample.After).SecondDerivative(sample.Fraction) * (scale * scale);
    }

    /// <summary>Interpolates caller-supplied scalar values (e.g. depth) with the same fillet weights as XY.</summary>
    public float Interpolate(ReadOnlySpan<float> values, float amount)
    {
        ValidateValueCount(values);
        return Interpolate(values, LocateSample(amount));
    }

    internal (Vector2f Position, float Value) EvaluateWithAttribute(ReadOnlySpan<float> values, float amount) => Core.EvaluateWithAttribute(values, amount);

    private static float Interpolate(ReadOnlySpan<float> values, SampleLocation sample)
    {
        var index = sample.Index;
        var value = values[index];
        if (sample.Kind == SpanKind.Point) return value;
        if (sample.Kind == SpanKind.Line) return value + (values[index + 1] - value) * sample.Fraction;

        // The same quadratic as XY, with wider intermediates for large finite scalar attributes.
        var start = Interval.Lerp<double>(value, values[index - 1], sample.Before);
        var end = Interval.Lerp<double>(value, values[index + 1], sample.After);
        return (float)BezierMath.Quadratic(start, (double)value, end, (double)sample.Fraction);
    }

    private void ValidateValueCount(ReadOnlySpan<float> values)
    {
        if (values.Length != Points.Length)
            throw new ArgumentException("Provide one value per control point.", nameof(values));
    }

    /// <summary>Uniform base samples plus exact span/fillet boundaries and corner midpoints.</summary>
    public float[] SampleParameters(int sections)
    {
        var capacity = SampleCapacity(sections);
        Span<float> buffer = capacity <= 128 ? stackalloc float[capacity] : new float[capacity];
        return SampleParameters(sections, buffer).ToArray();
    }

    internal int SampleCapacity(int sections) => Core.SampleCapacity(sections);

    internal ReadOnlySpan<float> SampleParameters(int sections, Span<float> buffer) => Core.SampleParameters(sections, buffer);

    /// <summary>Straight runs and quadratic fillets, cached with the measured lengths.</summary>
    public PolynomialSpans2D GetPolynomialSpans() => new(PreparePolynomialSpans(), 2);

    public float Distance(Vector2f point) => Distance(point, 0, 1);

    internal float Distance(Vector2f point, double from, double to)
    {
        // Evaluate can still return a distinct endpoint if accumulated float lengths merge adjacent spans.
        var target = point.ToVector2d();
        var first = (Evaluate((float)from).ToVector2d() - target).LengthSquared();
        var last = (Evaluate((float)to).ToVector2d() - target).LengthSquared();
        return (float)Math.Sqrt(CurveDistance2D.PolynomialDistanceSquared(target, GetPolynomialSpans(), from, to, Math.Min(first, last)));
    }
}
