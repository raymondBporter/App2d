using App2d.Core.Mathematics.Vectors;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Geometry.Primitives;

public readonly partial record struct Rect2<TVector, TReal>
    where TVector : unmanaged, IVector2<TVector, TReal>
    where TReal : unmanaged, IFloatingPointIeee754<TReal>
{
    public static class Builder
    {
        public static Rect2<TVector, TReal> Create(TVector min, TVector max)
        {
            Validate(min, max);
            return new(min, max);
        }

        public static Rect2<TVector, TReal> CreateUnbounded(TVector min, TVector max)
        {
            Validate(min, max, allowUnbounded: true);
            return new(min, max);
        }
    }

    /// <summary>The rectangle covering the whole plane.</summary>
    public static Rect2<TVector, TReal> Unbounded => Builder.CreateUnbounded(TVector.Create(TReal.NegativeInfinity, TReal.NegativeInfinity), TVector.Create(TReal.PositiveInfinity, TReal.PositiveInfinity));

    /// <summary>Copies and validates the corners of any type that has Min and Max. A struct is not boxed.</summary>
    public static Rect2<TVector, TReal> From<TOther>(TOther other, bool allowUnbounded = false) where TOther : IRect2<TVector, TReal> =>
        allowUnbounded ? Builder.CreateUnbounded(other.Min, other.Max) : Builder.Create(other.Min, other.Max);

    public static Rect2<TVector, TReal> FromPoints(TVector first, TVector second) => Builder.Create(Lower(first, second), Upper(first, second));

    public static Rect2<TVector, TReal> FromSize(TVector size, TVector center = default)
    {
        Ensure.NonNegative(size.X);
        Ensure.NonNegative(size.Y);
        Ensure.Finite(center.X);
        Ensure.Finite(center.Y);
        var halfSize = Real<TReal>.Half * size;
        return Builder.Create(center - halfSize, center + halfSize);
    }

    public static bool IsValid(TVector min, TVector max, bool allowUnbounded = false) => Interval<TReal>.IsValid(min.X, max.X, allowUnbounded) && Interval<TReal>.IsValid(min.Y, max.Y, allowUnbounded);

    public static void Validate(TVector min, TVector max, bool allowUnbounded = false)
    {
        Interval<TReal>.Validate(min.X, max.X, allowUnbounded);
        Interval<TReal>.Validate(min.Y, max.Y, allowUnbounded);
    }

    public void Validate(bool allowUnbounded = false) => Validate(Min, Max, allowUnbounded);
}
