using App2d.Core.Mathematics.Transforms;
using System.Numerics;

namespace App2d.Core.Validation;

public static partial class NumericValidation
{
    public static bool IsNumber(Matrix3x2 value) =>
        IsNumber(value.M11) && IsNumber(value.M12) &&
        IsNumber(value.M21) && IsNumber(value.M22) &&
        IsNumber(value.M31) && IsNumber(value.M32);
    public static bool IsFinite(Matrix3x2 value) => value.IsFinite();
    public static bool IsInvertible(Matrix3x2 value) => IsInvertible(value, out _);
    public static bool IsInvertible(Matrix3x2 value, out Matrix3x2 inverse)
    {
        inverse = default;
        if (!IsFinite(value)) return false;
        if (Matrix3x2.Invert(value, out inverse) && IsFinite(inverse) && (inverse.M11 != 0f || inverse.M12 != 0f))
            return true;

        // A float determinant can overflow to infinity (yielding a zero inverse) or underflow to zero.
        var determinant = (double)value.M11 * value.M22 - (double)value.M12 * value.M21;
        if (determinant == 0d) return false;
        var candidate = new Matrix3x2(
            (float)(value.M22 / determinant), (float)(-value.M12 / determinant),
            (float)(-value.M21 / determinant), (float)(value.M11 / determinant),
            (float)(((double)value.M21 * value.M32 - (double)value.M22 * value.M31) / determinant),
            (float)(((double)value.M12 * value.M31 - (double)value.M11 * value.M32) / determinant));
        if (!IsFinite(candidate)) return false;
        inverse = candidate;
        return true;
    }

    public static bool IsNumber(Matrix4x4 value) =>
        IsNumber(value.M11) && IsNumber(value.M12) && IsNumber(value.M13) && IsNumber(value.M14) &&
        IsNumber(value.M21) && IsNumber(value.M22) && IsNumber(value.M23) && IsNumber(value.M24) &&
        IsNumber(value.M31) && IsNumber(value.M32) && IsNumber(value.M33) && IsNumber(value.M34) &&
        IsNumber(value.M41) && IsNumber(value.M42) && IsNumber(value.M43) && IsNumber(value.M44);
    public static bool IsFinite(Matrix4x4 value) => value.IsFinite();
    public static bool IsInvertible(Matrix4x4 value) => IsInvertible(value, out _);
    public static bool IsInvertible(Matrix4x4 value, out Matrix4x4 inverse)
    {
        inverse = default;
        if (!IsFinite(value)) return false;
        if (Matrix4x4.Invert(value, out inverse) && IsFinite(inverse) && inverse != default)
            return true;

        // Normalize the rows by powers of two before retrying a determinant outside float range.
        // If B = D * A, then A^-1 = B^-1 * D: undo each row's scale on the corresponding inverse column.
        Span<int> exponents = stackalloc int[4];
        var scaled = value;
        for (var row = 0; row < 4; row++)
        {
            var largest = 0f;
            for (var column = 0; column < 4; column++)
                largest = MathF.Max(largest, MathF.Abs(value[row, column]));
            if (largest == 0f) return false;
            exponents[row] = MathF.ILogB(largest);
            for (var column = 0; column < 4; column++)
            {
                scaled[row, column] = MathF.ScaleB(value[row, column], -exponents[row]);
                if (MathF.ScaleB(scaled[row, column], exponents[row]) != value[row, column]) return false;
            }
        }
        if (!Matrix4x4.Invert(scaled, out var candidate)) return false;
        for (var column = 0; column < 4; column++)
        {
            for (var row = 0; row < 4; row++)
                candidate[row, column] = MathF.ScaleB(candidate[row, column], -exponents[column]);
        }
        if (!IsFinite(candidate)) return false;
        inverse = candidate;
        return true;
    }
}
