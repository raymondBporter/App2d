using System.Numerics;

namespace App2d.Core.Mathematics.Curves;

/// <summary>A cubic Bezier over scalar or vector values with a normalized parameter.</summary>
public readonly record struct CubicBezier<TValue, TReal>(TValue Start, TValue Control1, TValue Control2, TValue End)
    : ITwiceDifferentiableCurve<TValue, TReal>, IControlPointCurve<TValue, CubicBezier<TValue, TReal>>
    where TValue : IAdditionOperators<TValue, TValue, TValue>, ISubtractionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, TReal, TValue>
    where TReal : IFloatingPointIeee754<TReal>
{
    public Interval<TReal> Domain => Interval.UnitInterval<TReal>();
    public TValue Evaluate(TReal amount) => BezierMath.Cubic(Start, Control1, Control2, End, amount);
    public TValue Derivative(TReal amount) => BezierMath.CubicDerivative(Start, Control1, Control2, End, amount);
    public TValue SecondDerivative(TReal amount) => BezierMath.CubicSecondDerivative(Start, Control1, Control2, End, amount);

    public int ControlPointCount => 4;
    public TValue GetControlPoint(int index) => index switch { 0 => Start, 1 => Control1, 2 => Control2, 3 => End, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
    /// <summary>Creates a cubic from endpoints and tangents with respect to its normalized parameter.</summary>
    public static CubicBezier<TValue, TReal> FromHermite(TValue start, TValue end, TValue startTangent, TValue endTangent)
    {
        var third = TReal.One / TReal.CreateChecked(3);
        return new(start, start + startTangent * third, end - endTangent * third, end);
    }

    /// <summary>
    /// Least-squares cubic Bezier through pinned first and last samples, parameterized linearly by time over
    /// [<c>times[0]</c>, <c>times[^1]</c>]. Exact for two, three, or four cubic samples.
    /// </summary>
    public static CubicBezier<TValue, TReal> Fit(ReadOnlySpan<TReal> times, ReadOnlySpan<TValue> values)
    {
        if (times.Length != values.Length)
            throw new ArgumentException("Provide one sample value per sample time.", nameof(values));
        if (times.Length < 2)
            throw new ArgumentException("Fitting a cubic needs at least two samples.", nameof(times));
        var t0 = times[0];
        var span = times[^1] - t0;
        if (!(span > TReal.Zero))
            throw new ArgumentException("Sample times must span a positive interval.", nameof(times));

        var p0 = values[0];
        var p3 = values[^1];
        var third = TReal.One / TReal.CreateChecked(3);
        var twoThirds = TReal.One - third;
        if (times.Length == 2)
        {
            return new(p0, BezierMath.Blend(p0, p3, twoThirds, third), BezierMath.Blend(p0, p3, third, twoThirds), p3);
        }
        if (times.Length == 3)
        {
            var u = (times[1] - t0) / span;
            var inv = TReal.One - u;
            var denom = TReal.CreateChecked(2) * u * inv;
            if (denom <= TReal.CreateChecked(1e-6))
                return new(p0, BezierMath.Blend(p0, p3, twoThirds, third), BezierMath.Blend(p0, p3, third, twoThirds), p3);
            var q = (values[1] - p0 * (inv * inv) - p3 * (u * u)) * (TReal.One / denom);
            return new(p0, BezierMath.Blend(p0, q, third, twoThirds), BezierMath.Blend(q, p3, twoThirds, third), p3);
        }

        var three = TReal.CreateChecked(3);
        var (a11, a12, a22) = (TReal.Zero, TReal.Zero, TReal.Zero);
        var zero = p0 - p0;
        var (c1, c2) = (zero, zero);
        for (var i = 1; i < times.Length - 1; i++)
        {
            var u = (times[i] - t0) / span;
            var inv = TReal.One - u;
            var b0 = inv * inv * inv;
            var b1 = three * inv * inv * u;
            var b2 = three * inv * u * u;
            var b3 = u * u * u;
            var residual = values[i] - p0 * b0 - p3 * b3;
            a11 += b1 * b1;
            a12 += b1 * b2;
            a22 += b2 * b2;
            c1 += residual * b1;
            c2 += residual * b2;
        }
        var det = a11 * a22 - a12 * a12;
        if (!(det > TReal.CreateChecked(1e-12)))
        {
            return new(p0, BezierMath.Blend(p0, p3, twoThirds, third), BezierMath.Blend(p0, p3, third, twoThirds), p3);
        }
        var invDet = TReal.One / det;
        return new(p0, (c1 * a22 - c2 * a12) * invDet, (c2 * a11 - c1 * a12) * invDet, p3);
    }

    /// <summary>Splits at any parameter. Both halves are exact, and together they are this curve.</summary>
    public (CubicBezier<TValue, TReal> Left, CubicBezier<TValue, TReal> Right) Split(TReal amount)
    {
        var point = Blossom(amount, amount, amount);
        return (new(Start, Blossom(TReal.Zero, TReal.Zero, amount), Blossom(TReal.Zero, amount, amount), point),
            new(point, Blossom(amount, amount, TReal.One), Blossom(amount, TReal.One, TReal.One), End));
    }

    /// <summary>The exact curve over [from, to], remapped to [0, 1]. The interval may be reversed, empty, or reach outside [0, 1].</summary>
    public CubicBezier<TValue, TReal> Slice(TReal from, TReal to) =>
        new(Blossom(from, from, from), Blossom(from, from, to), Blossom(from, to, to), Blossom(to, to, to));

    // The polar form: de Casteljau with a different parameter at each level. Equal arguments give a point on the curve.
    private TValue Blossom(TReal first, TReal second, TReal third)
    {
        var a = BezierMath.Blend(Start, Control1, TReal.One - first, first);
        var b = BezierMath.Blend(Control1, Control2, TReal.One - first, first);
        var c = BezierMath.Blend(Control2, End, TReal.One - first, first);
        return BezierMath.Blend(BezierMath.Blend(a, b, TReal.One - second, second), BezierMath.Blend(b, c, TReal.One - second, second), TReal.One - third, third);
    }

    public CubicBezier<TValue, TReal> WithControlPoints(ReadOnlySpan<TValue> points) => points.Length == 4 ? new(points[0], points[1], points[2], points[3]) : throw new InvalidDataException("Curve point count must match its definition.");
}
