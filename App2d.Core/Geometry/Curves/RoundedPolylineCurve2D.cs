using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Curves;

/// <summary>
/// Straight spans joined by quadratic Bezier fillets. Progress follows the original polyline's XY length,
/// not the shortened curve's arc length. Each corner trims at most 48% of either adjacent span, so fillets
/// cannot overlap. Repeated points and exact reversals remain finite; an exact reversal has no unique tangent.
/// </summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public readonly record struct RoundedPolylineCurve2D : ICurve2D, ITwiceDifferentiableCurve<Vector2f, float>, IControlPointCurve<Vector2f, ICurve2D>, IPolynomialCurve2D, ITransformable2D<RoundedPolylineCurve2D>
{
    private static readonly ConditionalWeakTable<float[], PolynomialCurveSpan2D[]> PolynomialSpans = [];

    private readonly Vector2f[]? _points;
    private readonly float[]? _distance, _trim;
    private readonly float _softness = 1;

    public GeometryKind Kind => GeometryKind.RoundedPolyline;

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

    public void Validate() => Validate(Points, Softness);

    private static void Validate(ReadOnlySpan<Vector2f> points, float softness)
    {
        Ensure.ThrowIf(points.Length < 2, "A rounded polyline needs at least two points.", nameof(points));
        foreach (var point in points)
        {
            Ensure.Finite(point, nameof(points));
        }

        Ensure.InRange(softness, 0f, 1f, nameof(softness));
    }

    public static RoundedPolylineCurve2D Create(IEnumerable<Vector2f> points, float softness = 1) =>
        new RoundedPolylineCurve2D(points, softness).Validated();

    public RoundedPolylineCurve2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(VertexTransforms2D.Transform(Points, pose), Softness);
    }

    ICurve2D ICurve2D.Transform(Similarity2D pose) => Transform(pose);

    public Interval<float> Domain => Interval.UnitInterval<float>();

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

    /// <summary>Exact bounds over the straight endpoints and quadratic Bezier fillets, without allocating spans.</summary>
    public Rect2f GetBoundingRect()
    {
        Validate();
        var points = Points;
        var min = points[0].ToVector2d();
        var max = min;
        CurveBounds2D.Include(ref min, ref max, points[^1].ToVector2d());
        for (var i = 1; i < points.Length - 1; i++)
        {
            if (_trim![i] > 1e-8f)
            {
                var corner = Corner(i);
                var (cMin, cMax) = CurveBounds2D.QuadraticBounds(
                    corner.Start.ToVector2d(), corner.Control.ToVector2d(), corner.End.ToVector2d());
                min = Vector2d.Min(min, cMin);
                max = Vector2d.Max(max, cMax);
            }
            else
            {
                CurveBounds2D.Include(ref min, ref max, points[i].ToVector2d());
            }
        }

        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public (Vector2f Center, float Radius) GetBoundingCircle() => CurveBounds2D.BoundingCircleFromBox(GetBoundingRect());

    public float Distance(Vector2f point) => Distance(point, 0, 1);

    internal float Distance(Vector2f point, double from, double to)
    {
        // Evaluate can still return a distinct endpoint if accumulated float lengths merge adjacent spans.
        var target = point.ToVector2d();
        var first = (Evaluate((float)from).ToVector2d() - target).LengthSquared();
        var last = (Evaluate((float)to).ToVector2d() - target).LengthSquared();
        return (float)Math.Sqrt(CurveDistance2D.PolynomialDistanceSquared(target, GetPolynomialSpans(), from, to, Math.Min(first, last)));
    }

    internal PolynomialCurveSpan2D[] PreparePolynomialSpans()
    {
        // The measured array is immutable and unique to this points/softness pair.
        return PolynomialSpans.TryGetValue(_distance!, out var spans) ? spans : Prepare(this);
    }

    private static PolynomialCurveSpan2D[] Prepare(RoundedPolylineCurve2D curve) =>
        PolynomialSpans.GetValue(curve._distance!, _ => curve.CreatePolynomialSpans());

    private PolynomialCurveSpan2D[] CreatePolynomialSpans()
    {
        var spans = new List<PolynomialCurveSpan2D>();
        if (Length <= 1e-8f)
        {
            for (var i = 0; i < Points.Length - 1; i++)
            {
                spans.Add(new(i / (double)(Points.Length - 1), (i + 1d) / (Points.Length - 1),
                    [Points[i].ToVector2d(), Points[i + 1].ToVector2d()]));
            }

            return [.. spans];
        }
        for (var i = 0; i < Points.Length - 1; i++)
        {
            var distance = _distance![i + 1] - _distance[i];
            var startTrim = _trim![i] > 1e-8f ? _trim[i] : 0;
            var endTrim = _trim[i + 1] > 1e-8f ? _trim[i + 1] : 0;
            if (distance > 0 && distance > startTrim + endTrim)
            {
                var start = Points[i].ToVector2d();
                var edge = Points[i + 1].ToVector2d() - start;
                spans.Add(new(((double)_distance[i] + startTrim) / Length, ((double)_distance[i + 1] - endTrim) / Length,
                    [start + edge * (startTrim / distance), start + edge * (1d - endTrim / distance)]));
            }
            if (endTrim > 0)
            {
                var corner = Corner(i + 1);
                spans.Add(new(((double)_distance[i + 1] - endTrim) / Length, ((double)_distance[i + 1] + endTrim) / Length,
                    [corner.Start.ToVector2d(), corner.Control.ToVector2d(), corner.End.ToVector2d()]));
            }
        }
        return [.. spans];
    }

    /// <summary>
    /// The same curve over points and measurements its caller keeps, for something that rounds a different polyline every
    /// frame, such as a limb through its joints: nothing is copied and nothing is allocated. The curve itself is this, over
    /// the arrays it owns.
    /// </summary>
    internal readonly ref struct Borrowed
    {
        private readonly ReadOnlySpan<Vector2f> _points;
        private readonly ReadOnlySpan<float> _distance, _trim;

        internal Borrowed(ReadOnlySpan<Vector2f> points, ReadOnlySpan<float> distance, ReadOnlySpan<float> trim)
        {
            _points = points;
            _distance = distance;
            _trim = trim;
        }

        internal float Length => _distance.Length > 0 ? _distance[^1] : 0;

        internal SampleLocation Locate(float amount)
        {
            var points = _points;
            var distance = _distance;
            var trim = _trim;
            if (Length <= 1e-8f)
            {
                var progress = Realf.Clamp01(amount) * (points.Length - 1);
                var index = Math.Min(points.Length - 2, (int)progress);
                return new(index, progress - index, SpanKind.Line);
            }
            var s = Realf.Clamp01(amount) * Length;
            for (var i = 1; i < points.Length - 1; i++)
            {
                if (trim[i] > 1e-8f && s >= distance[i] - trim[i] && s <= distance[i] + trim[i])
                {
                    var (before, after) = CornerFractions(i);
                    return new(i, (s - distance[i] + trim[i]) / (2 * trim[i]), SpanKind.Corner, before, after);
                }
            }

            for (var i = 0; i < points.Length - 1; i++)
            {
                if (distance[i + 1] > distance[i] && s <= distance[i + 1])
                {
                    return new(i, (s - distance[i]) / (distance[i + 1] - distance[i]), SpanKind.Line);
                }
            }

            return new(points.Length - 2, 1, SpanKind.Line);
        }

        internal (float Before, float After) CornerFractions(int index)
        {
            var distance = _distance;
            var trim = _trim[index];
            return (trim / (distance[index] - distance[index - 1]), trim / (distance[index + 1] - distance[index]));
        }

        internal QuadraticBezier2D Corner(int index, float before, float after)
        {
            var points = _points;
            var control = points[index];
            return QuadraticBezier2D.Create(
                Vector2f.Lerp(control, points[index - 1], before), control, Vector2f.Lerp(control, points[index + 1], after));
        }

        internal SampleLocation LocateSample(float amount)
        {
            if (amount <= 0) return new(0, 0, SpanKind.Point);
            if (amount >= 1) return new(_points.Length - 1, 0, SpanKind.Point);
            return Locate(amount);
        }

        internal Vector2f Evaluate(SampleLocation sample)
        {
            var points = _points;
            return sample.Kind switch
            {
                SpanKind.Point => points[sample.Index],
                SpanKind.Line => Vector2f.Lerp(points[sample.Index], points[sample.Index + 1], sample.Fraction),
                _ => Corner(sample.Index, sample.Before, sample.After).Evaluate(sample.Fraction)
            };
        }

        /// <summary>A point of the curve and a caller-supplied scalar, such as a layer, interpolated with the same fillet weights.</summary>
        internal (Vector2f Position, float Value) EvaluateWithAttribute(ReadOnlySpan<float> values, float amount)
        {
            if (values.Length != _points.Length) throw new ArgumentException("Provide one value per control point.", nameof(values));
            var sample = LocateSample(amount);
            return (Evaluate(sample), Interpolate(values, sample));
        }

        internal int SampleCapacity(int sections) => checked(Ensure.Positive(sections) + 1 + 3 * Math.Max(0, _points.Length - 2));

        internal ReadOnlySpan<float> SampleParameters(int sections, Span<float> buffer)
        {
            var count = 0;
            for (var i = 0; i <= sections; i++) buffer[count++] = i / (float)sections;
            if (Length > 1e-8f)
            {
                var distance = _distance;
                var trim = _trim;
                for (var i = 1; i < _points.Length - 1; i++)
                {
                    buffer[count++] = (distance[i] - trim[i]) / Length;
                    buffer[count++] = distance[i] / Length;
                    buffer[count++] = (distance[i] + trim[i]) / Length;
                }
            }
            var samples = buffer[..count];
            samples.Sort();
            var unique = 1;
            for (var i = 1; i < samples.Length; i++)
                if (!samples[i].Equals(samples[unique - 1])) samples[unique++] = samples[i];
            return samples[..unique];
        }
    }

    /// <summary>
    /// The curve through <paramref name="points"/>, measured into <paramref name="distance"/> and <paramref name="trim"/>:
    /// one entry of each per point. All three stay the caller's and must outlive the result.
    /// </summary>
    internal static Borrowed Borrow(ReadOnlySpan<Vector2f> points, float softness, Span<float> distance, Span<float> trim)
    {
        Validate(points, softness);
        Ensure.ThrowIf(distance.Length != points.Length || trim.Length != points.Length, "Provide one distance and one trim per point.", nameof(distance));
        Measure(points, softness, distance, trim);
        return new(points, distance, trim);
    }

    /// <summary>Each point's distance along the polyline, and how much of the spans beside it its fillet takes.</summary>
    private static void Measure(ReadOnlySpan<Vector2f> points, float softness, Span<float> distance, Span<float> trim)
    {
        distance.Clear();
        trim.Clear();
        for (var i = 1; i < points.Length; i++)
        {
            distance[i] = distance[i - 1] + Vector2f.Distance(points[i - 1], points[i]);
        }

        var scale = .48f * Realf.Clamp01(float.IsFinite(softness) ? softness : 0);
        for (var i = 1; i < points.Length - 1; i++)
        {
            trim[i] = scale * MathF.Min(distance[i] - distance[i - 1], distance[i + 1] - distance[i]);
        }
    }
}
