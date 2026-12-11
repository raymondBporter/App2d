using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Mathematics.Curves;

/// <summary>What a curve does outside its domain. The user of a curve chooses; the curve itself never does.</summary>
public enum Extrapolation
{
    /// <summary>The curve's own formula continues.</summary>
    None,
    /// <summary>Holds the end value. The derivative is zero outside and the curve's own at exactly either end.</summary>
    Clamp,
    /// <summary>Continues in a straight line along the endpoint tangent.</summary>
    Extend
}

/// <summary>A curve with a chosen behaviour before and after its domain. Inside the domain, and for NaN, it is the source curve.</summary>
public readonly record struct Extrapolated<TCurve, TValue, TReal>(TCurve Curve, Extrapolation Before, Extrapolation After) : IDifferentiableCurve<TValue, TReal>
    where TCurve : IDifferentiableCurve<TValue, TReal>
    where TValue : IAdditionOperators<TValue, TValue, TValue>, IMultiplyOperators<TValue, TReal, TValue>, IAdditiveIdentity<TValue, TValue>
    where TReal : IFloatingPointIeee754<TReal>
{
    public void Validate()
    {
        Ensure.NotNull(Curve, nameof(Curve));
        Ensure.EnumIsDefined(Before, nameof(Before));
        Ensure.EnumIsDefined(After, nameof(After));
    }

    public Extrapolated<TCurve, TValue, TReal> Validated() { Validate(); return this; }

    public Interval<TReal> Domain => Curve.Domain;

    public TValue Evaluate(TReal t)
    {
        var domain = Curve.Domain;
        return t < domain.Min ? EvaluateOutside(Before, domain.Min, t) : t > domain.Max ? EvaluateOutside(After, domain.Max, t) : Curve.Evaluate(t);
    }

    public TValue Derivative(TReal t)
    {
        var domain = Curve.Domain;
        return t < domain.Min ? DerivativeOutside(Before, domain.Min, t) : t > domain.Max ? DerivativeOutside(After, domain.Max, t) : Curve.Derivative(t);
    }

    private TValue EvaluateOutside(Extrapolation mode, TReal end, TReal t) => mode switch
    {
        Extrapolation.None => Curve.Evaluate(t),
        Extrapolation.Clamp => Curve.Evaluate(end),
        Extrapolation.Extend => Curve.Evaluate(end) + Curve.Derivative(end) * (t - end),
        _ => throw UnknownMode(mode, nameof(mode))
    };

    private TValue DerivativeOutside(Extrapolation mode, TReal end, TReal t) => mode switch
    {
        Extrapolation.None => Curve.Derivative(t),
        Extrapolation.Clamp => TValue.AdditiveIdentity,
        Extrapolation.Extend => Curve.Derivative(end),
        _ => throw UnknownMode(mode, nameof(mode))
    };

    private static ArgumentOutOfRangeException UnknownMode(Extrapolation mode, string paramName) =>
        Ensure.CreateOutOfRange(mode, "Unknown extrapolation.", paramName);
}
