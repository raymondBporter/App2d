using App2d.Core.Mathematics.Progress;
using App2d.Core.Mathematics.Vectors;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Mathematics;

public static partial class Interpolation
{
    public static Interpolator<TValue, TReal> Default<TValue, TReal>()
        where TValue : IInterpolatable<TValue, TReal>
        where TReal : IFloatingPointIeee754<TReal>
    {
        return new(static (start, end, amount) => TValue.Lerp(start, end, amount), InterpolationKind.Default);
    }

    public static Interpolator<TReal, TReal> Linear<TReal>()
        where TReal : IFloatingPointIeee754<TReal>
    {
        return new(static (start, end, amount) => Interval.Lerp(start, end, amount), InterpolationKind.Linear);
    }

    /// <summary>Holds the first value regardless of time. Timeline sampling still returns exact keys directly.</summary>
    public static Interpolator<TValue, TReal> Hold<TValue, TReal>() where TReal : IFloatingPointIeee754<TReal>
    {
        return new(static (start, _, _) => start, InterpolationKind.Hold);
    }

    /// <summary>Takes the signed shortest angular difference; half-turn ties follow IEEE remainder.</summary>
    public static Interpolator<TReal, TReal> ShortestAngle<TReal>() where TReal : IFloatingPointIeee754<TReal>
    {
        return new(static (start, end, amount) => start + Angles.WrapSigned(end - start) * amount, InterpolationKind.ShortestAngle);
    }

    /// <summary>Relative handles shape progress; absolute handles specify actual values, including excursions between equal endpoints.</summary>
    public static Interpolator<TReal, TReal> Bezier<TReal>(TReal firstTime, TReal firstValue, TReal secondTime, TReal secondValue,
        bool absolute = false) where TReal : IFloatingPointIeee754<TReal>
    {
        Ensure.InRange(firstTime, TReal.Zero, TReal.One);
        Ensure.InRange(secondTime, TReal.Zero, TReal.One);
        Ensure.Finite(firstValue);
        Ensure.Finite(secondValue);
        if (!absolute)
            return Linear<TReal>().WithProgress(Easing<TReal>.TimedBezier(firstTime, firstValue, secondTime, secondValue));
        var function = new BezierInterpolation<TReal>(firstTime, firstValue, secondTime, secondValue);
        return new(function.Evaluate);
    }

    /// <summary>
    /// Evaluates a spatial/value cubic Bezier between the segment endpoints with absolute interior controls
    /// <paramref name="firstControl"/> and <paramref name="secondControl"/>. Compose with <c>WithProgress</c> to retime
    /// along the curve without changing its shape.
    /// </summary>
    public static Interpolator<TValue, TReal> Cubic<TValue, TReal>(TValue firstControl, TValue secondControl)
        where TValue : IAdditionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, TReal, TValue>
        where TReal : IFloatingPointIeee754<TReal>
    {
        var function = new CubicInterpolation<TValue, TReal>(firstControl, secondControl);
        return new(function.Evaluate);
    }

    /// <summary>Single-precision shorthand for <see cref="Cubic{TValue, TReal}"/>.</summary>
    public static Interpolator<TValue, float> Cubic<TValue>(TValue firstControl, TValue secondControl)
        where TValue : IAdditionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, float, TValue> =>
        Cubic<TValue, float>(firstControl, secondControl);

    /// <summary>
    /// Evaluates a cubic Hermite span between the segment endpoints with derivatives <paramref name="startTangent"/> and
    /// <paramref name="endTangent"/> taken with respect to the normalized segment parameter [0, 1].
    /// </summary>
    public static Interpolator<TValue, TReal> Hermite<TValue, TReal>(TValue startTangent, TValue endTangent)
        where TValue : IAdditionOperators<TValue, TValue, TValue>, ISubtractionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, TReal, TValue>
        where TReal : IFloatingPointIeee754<TReal>
    {
        var function = new HermiteInterpolation<TValue, TReal>(startTangent, endTangent);
        return new(function.Evaluate);
    }

    /// <summary>Single-precision shorthand for <see cref="Hermite{TValue, TReal}"/>.</summary>
    public static Interpolator<TValue, float> Hermite<TValue>(TValue startTangent, TValue endTangent)
        where TValue : IAdditionOperators<TValue, TValue, TValue>, ISubtractionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, float, TValue> =>
        Hermite<TValue, float>(startTangent, endTangent);

    /// <summary>
    /// Interpolates Cartesian vectors in polar coordinates about the origin. Defaults to linear radius and shortest angle.
    /// At the origin, uses the other endpoint's heading. Signed radius overshoot is preserved in the Cartesian result.
    /// </summary>
    public static Interpolator<TVector, TReal> Polar<TVector, TReal>(Interpolator<TReal, TReal>? radius = null,
        Interpolator<TReal, TReal>? angle = null)
        where TVector : unmanaged, IVector2<TVector, TReal>
        where TReal : unmanaged, IFloatingPointIeee754<TReal>
    {
        var function = new PolarInterpolation<TVector, TReal>(radius ?? Linear<TReal>(), angle ?? ShortestAngle<TReal>());
        return new(function.Evaluate);
    }
}
