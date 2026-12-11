using System.Numerics;

namespace App2d.Core.Validation;

/// <summary>
/// Nonthrowing numeric predicates shared by <see cref="Ensure"/> and other callers.
/// IsNumber accepts infinity and rejects NaN. Sign, nonzero, and range checks require finite values by default.
/// Equality and ordering predicates use ordinary operators. The corresponding Ensure guards require finite operands by default.
/// </summary>
public static partial class NumericValidation
{
    public static bool IsNumber<T>(T value) where T : INumberBase<T> => !T.IsNaN(value);
    public static bool IsFinite<T>(T value) where T : INumberBase<T> => T.IsFinite(value);
    public static bool IsPositive<T>(T value) where T : INumber<T> => IsFinite(value) && value > T.Zero;
    public static bool IsNegative<T>(T value, bool allowNegativeInfinity = false) where T : INumber<T> =>
        (allowNegativeInfinity || IsFinite(value)) && value < T.Zero;
    public static bool IsNonNegative<T>(T value, bool allowInfinity = false) where T : INumber<T> =>
        (allowInfinity || IsFinite(value)) && value >= T.Zero;
    public static bool IsNonPositive<T>(T value) where T : INumber<T> => IsFinite(value) && value <= T.Zero;
    public static bool IsNonZero<T>(T value) where T : INumberBase<T> => IsFinite(value) && value != T.Zero;
    public static bool IsEqual<T>(T value, T expected) where T : INumberBase<T> => value == expected;
    public static bool IsNotEqual<T>(T value, T other) where T : INumberBase<T> => value != other;
    public static bool IsLessThan<T>(T value, T limit) where T : INumber<T> => value < limit;
    public static bool IsLessThanOrEqual<T>(T value, T limit) where T : INumber<T> => value <= limit;
    public static bool IsGreaterThan<T>(T value, T limit) where T : INumber<T> => value > limit;
    public static bool IsGreaterThanOrEqual<T>(T value, T limit) where T : INumber<T> => value >= limit;
    public static bool IsInRange<T>(T value, T minimum, T maximum, RangeBounds bounds = RangeBounds.Closed) where T : INumber<T> =>
        IsFinite(value) && (bounds switch
        {
            RangeBounds.Closed => value >= minimum && value <= maximum,
            RangeBounds.Open => value > minimum && value < maximum,
            RangeBounds.ClosedOpen => value >= minimum && value < maximum,
            RangeBounds.OpenClosed => value > minimum && value <= maximum,
            _ => false
        });
}
