using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Curves;

/// <summary>
/// A clamped uniform B-spline. Cubic is the default; lower degrees are useful
/// for polylines and higher degrees are supported when enough control points exist.
/// </summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public readonly record struct BSpline2D : ICurve2D, ITwiceDifferentiableCurve<Vector2f, float>, IControlPointCurve<Vector2f, ICurve2D>, IPolynomialCurve2D, ITransformable2D<BSpline2D>
{
    private readonly Vector2f[]? _controlPoints;
    private static readonly ConditionalWeakTable<Vector2f[], Dictionary<int, Prepared>> PreparedCurves = [];

    public GeometryKind Kind => GeometryKind.BSpline;

    public BSpline2D() { }

    public BSpline2D(IEnumerable<Vector2f> controlPoints, int degree = 3)
    {
        _controlPoints = controlPoints?.ToArray();
        Degree = degree;
    }

    public int Degree { get; init; } = 3;
    public ReadOnlySpan<Vector2f> ControlPoints { get => _controlPoints; init => _controlPoints = value.ToArray(); }

    public void Validate()
    {
        Ensure.Positive(Degree);
        if (ControlPoints.Length <= Degree)
        {
            Ensure.ThrowInvalid($"A degree-{Degree} B-spline needs at least {(long)Degree + 1} control points.", "controlPoints");
        }
        foreach (var point in ControlPoints) Ensure.Finite(point, "controlPoints");
    }

    public static BSpline2D Create(IEnumerable<Vector2f> controlPoints, int degree = 3) =>
        new BSpline2D(controlPoints, degree).Validated();

    public BSpline2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(VertexTransforms2D.Transform(ControlPoints, pose), Degree);
    }

    ICurve2D ICurve2D.Transform(Similarity2D pose) => Transform(pose);

    public Interval<float> Domain => Interval.UnitInterval<float>();

    private Prepared Data
    {
        get
        {
            var entries = PreparedCurves.GetValue(_controlPoints!, static _ => []);
            lock (entries)
            {
                if (!entries.TryGetValue(Degree, out var data))
                {
                    Validate();
                    var knots = CreateClampedUniformKnots(_controlPoints!.Length, Degree);
                    var first = CreateDerivativeControlPoints(_controlPoints, knots, Degree);
                    // The derivative of a B-spline is a B-spline one degree lower on the inner knots, so the same step applies twice.
                    data = new(knots, first, Degree < 2 ? [] : CreateDerivativeControlPoints(first, knots.AsSpan(1, knots.Length - 2), Degree - 1));
                    entries[Degree] = data;
                }
                return data;
            }
        }
    }
    private sealed record Prepared(float[] Knots, Vector2f[] DerivativePoints, Vector2f[] SecondDerivativePoints)
    {
        internal PolynomialCurveSpan2D[]? PolynomialSpans;
    }

    public Vector2f Evaluate(float amount) => EvaluateDeBoor(_controlPoints, Data.Knots, Degree, amount);
    public Vector2f Derivative(float amount)
    {
        // A degree-1 spline has a constant tangent per span, which would otherwise hide a NaN parameter.
        if (float.IsNaN(amount)) return new Vector2f(float.NaN, float.NaN);
        var data = Data;
        return EvaluateDeBoor(data.DerivativePoints, data.Knots.AsSpan(1, data.Knots.Length - 2), Degree - 1, amount);
    }
    public Vector2f SecondDerivative(float amount)
    {
        var data = Data;
        return Degree < 2 ? Vector2f.Zero : EvaluateDeBoor(data.SecondDerivativePoints, data.Knots.AsSpan(2, data.Knots.Length - 4), Degree - 2, amount);
    }

    public int ControlPointCount => ControlPoints.Length;
    public Vector2f GetControlPoint(int index) => ControlPoints[index];
    public ICurve2D WithControlPoints(ReadOnlySpan<Vector2f> points)
    {
        ControlPointCurve.EnsureCount(points.Length, ControlPointCount);
        return this with { ControlPoints = points };
    }

    /// <summary>Knot insertion splits the spline into Bézier pieces exactly; the result is cached.</summary>
    public PolynomialSpans2D GetPolynomialSpans() => new(PreparePolynomialSpans(), Degree);

    public Rect2f GetBoundingRect() => CurveBounds2D.PolynomialSpans(GetPolynomialSpans());

    public (Vector2f Center, float Radius) GetBoundingCircle() => CurveBounds2D.BoundingCircleFromBox(GetBoundingRect());

    /// <summary>Exact for pieces up to cubic, which covers the default degree; higher degrees are measured against chords of each piece.</summary>
    public float Distance(Vector2f point) =>
        (float)Math.Sqrt(CurveDistance2D.PolynomialDistanceSquared(point.ToVector2d(), GetPolynomialSpans(), 0, 1, double.PositiveInfinity));

    internal PositionSampler PreparePositionSampler() => new(_controlPoints!, Data.Knots, Degree);

    internal readonly struct PositionSampler(Vector2f[] points, float[] knots, int degree) : ICurve<Vector2f, float>
    {
        private readonly Vector2f[] _points = points;
        private readonly float[] _knots = knots;
        private readonly int _degree = degree;

        // Position only, with the prepared knots held directly, so sampling does not look the data up per point.
        public Interval<float> Domain => Interval.UnitInterval<float>();
        public Vector2f Evaluate(float t) => EvaluateDeBoor(_points, _knots, _degree, t);
    }

    /// <summary>Knot insertion preserves the curve; this is not sampling. Cached with the existing prepared data.</summary>
    internal PolynomialCurveSpan2D[] PreparePolynomialSpans()
    {
        var prepared = Data;
        lock (prepared)
        {
            if (prepared.PolynomialSpans is { } cached) return cached;
            var controls = ControlPoints;
            var sourceKnots = prepared.Knots;
            var points = new Vector2d[controls.Length];
            var knots = new double[sourceKnots.Length];
            for (var i = 0; i < controls.Length; i++) points[i] = controls[i].ToVector2d();
            for (var i = 0; i < sourceKnots.Length; i++) knots[i] = sourceKnots[i];
            var degree = Degree;
            for (var i = degree + 1; i < controls.Length;)
            {
                var start = i;
                var knot = sourceKnots[i++];
                while (i < controls.Length && sourceKnots[i] == knot) i++;
                if (knot <= 0 || knot >= 1) continue;
                for (var multiplicity = i - start; multiplicity < degree; multiplicity++)
                    InsertKnot(ref points, ref knots, degree, knot, multiplicity);
            }
            var spans = new List<PolynomialCurveSpan2D>();
            for (var i = degree; i < points.Length; i++)
                if (knots[i] < knots[i + 1]) spans.Add(new(knots[i], knots[i + 1], points[(i - degree)..(i + 1)]));
            return prepared.PolynomialSpans = [.. spans];
        }
    }

    private static void InsertKnot(ref Vector2d[] points, ref double[] knots, int degree, double knot, int multiplicity)
    {
        var span = FindKnotSpan(knots, degree, points.Length, knot);
        var nextPoints = new Vector2d[points.Length + 1];
        var nextKnots = new double[knots.Length + 1];
        Array.Copy(knots, 0, nextKnots, 0, span + 1);
        nextKnots[span + 1] = knot;
        Array.Copy(knots, span + 1, nextKnots, span + 2, knots.Length - span - 1);
        Array.Copy(points, 0, nextPoints, 0, span - degree + 1);
        Array.Copy(points, span - multiplicity, nextPoints, span - multiplicity + 1, points.Length - span + multiplicity);
        for (var i = span - degree + 1; i <= span - multiplicity; i++)
        {
            var blend = (knot - knots[i]) / (knots[i + degree] - knots[i]);
            nextPoints[i] = BezierMath.Blend(points[i - 1], points[i], 1 - blend, blend);
        }
        points = nextPoints;
        knots = nextKnots;
    }

    private static float[] CreateClampedUniformKnots(int controlPointCount, int degree)
    {
        var knots = new float[controlPointCount + degree + 1];
        var spanCount = controlPointCount - degree;
        for (var index = degree + 1; index < controlPointCount; index++)
        {
            knots[index] = (index - degree) / (float)spanCount;
        }

        for (var index = controlPointCount; index < knots.Length; index++)
        {
            knots[index] = 1f;
        }

        return knots;
    }

    private static Vector2f[] CreateDerivativeControlPoints(
        ReadOnlySpan<Vector2f> controlPoints,
        ReadOnlySpan<float> knots,
        int degree)
    {
        var derivativePoints = new Vector2f[controlPoints.Length - 1];
        for (var index = 0; index < derivativePoints.Length; index++)
        {
            var denominator = knots[index + degree + 1] - knots[index + 1];
            derivativePoints[index] = degree / denominator * (controlPoints[index + 1] - controlPoints[index]);
        }
        return derivativePoints;
    }

    private static Vector2f EvaluateDeBoor(
        ReadOnlySpan<Vector2f> controlPoints,
        ReadOnlySpan<float> knots,
        int degree,
        float amount)
    {
        var span = FindKnotSpan(knots, degree, controlPoints.Length, amount);

        var values = degree <= 15
            ? stackalloc Vector2f[degree + 1]
            : new Vector2f[degree + 1];
        for (var index = 0; index <= degree; index++)
        {
            values[index] = controlPoints[span - degree + index];
        }

        for (var level = 1; level <= degree; level++)
        {
            for (var index = degree; index >= level; index--)
            {
                var knotIndex = span - degree + index;
                var lower = knots[knotIndex];
                var upper = knots[index + span - level + 1];
                var blend = upper == lower ? 0f : (amount - lower) / (upper - lower);
                values[index] = Vector2f.Lerp(values[index - 1], values[index], blend);
            }
        }
        return values[degree];
    }

    // At a repeated knot select its rightmost span, bounded by the last control point.
    private static int FindKnotSpan<TReal>(ReadOnlySpan<TReal> knots, int degree, int controlPointCount, TReal amount)
        where TReal : IComparisonOperators<TReal, TReal, bool>
    {
        var lower = degree;
        var upper = controlPointCount - 1;
        while (lower < upper)
        {
            var middle = lower + (upper - lower) / 2;
            if (amount >= knots[middle + 1]) lower = middle + 1;
            else upper = middle;
        }
        return lower;
    }
}
