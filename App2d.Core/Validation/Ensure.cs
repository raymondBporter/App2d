using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace App2d.Core.Validation;

/// <summary>
/// Guards for arguments and live values. Numeric guards and Require methods return the validated value.
/// ThrowIf methods check a condition without returning a value.
/// </summary>
public static partial class Ensure
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotNull<T>([NotNull] T? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null, string? message = null)
    {
        if (IsNull(value))
        {
            ThrowNullException(paramName, message);
        }
    }

    // Checking the type's default first avoids boxing a non-nullable struct even in Debug builds.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsNull<T>([NotNullWhen(false)] T? value) => default(T) is null && value is null;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T RequireNotNull<T>([NotNull] T? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null, string? message = null) where T : class
    {
        NotNull(value, paramName, message);
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotNullOrWhiteSpace([NotNull] string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        NotNull(value, paramName);
        if (string.IsNullOrWhiteSpace(value))
        {
            ThrowInvalid("Value cannot be empty or whitespace.", paramName);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string RequireNotNullOrWhiteSpace([NotNull] string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        NotNullOrWhiteSpace(value, paramName);
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfTooShort<T>(ReadOnlySpan<T> value, int minimumLength,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        NonNegative(minimumLength);
        if (value.Length < minimumLength)
        {
            ThrowOutOfRange(value.Length, $"Collection must contain at least {minimumLength} items.", paramName);
        }
    }

    /// <summary>Requires two collections to have the same number of items.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SameCount(int actual, int expected, string? message = null,
        [CallerArgumentExpression(nameof(actual))] string? paramName = null)
    {
        NonNegative(actual, paramName);
        NonNegative(expected);
        if (actual != expected)
        {
            ThrowInvalid(message ?? $"Expected {expected} items, received {actual}.", paramName);
        }
    }

    /// <summary>Requires a nonnegative item count made up of complete groups of the given size.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MultipleOf(int count, int groupSize, string? message = null,
        [CallerArgumentExpression(nameof(count))] string? paramName = null)
    {
        Positive(groupSize);
        NonNegative(count, paramName);
        if (count % groupSize != 0)
        {
            ThrowInvalid(message ?? $"Item count {count} must be a multiple of {groupSize}.", paramName);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfContainsNull<T>(ReadOnlySpan<T> value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        // A non-null default means every value of T is present.
        if (!IsNull(default(T))) return;

        foreach (var item in value)
        {
            if (item is null)
            {
                ThrowInvalid("Collection cannot contain null values.", paramName);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void EnumIsDefined<TEnum>(TEnum value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null, string? message = null) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value)) throw CreateOutOfRange(value, message ?? $"Unknown {typeof(TEnum).Name}: {value}", paramName);
    }

    /// <summary>For domain-specific argument rules that do not fit a numeric guard.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIf([DoesNotReturnIf(true)] bool invalidCondition, string? message = null, string? paramName = null,
        [CallerArgumentExpression(nameof(invalidCondition))] string? expression = null)
    {
        if (invalidCondition)
        {
            ThrowInvalid(message ?? $"Condition must be false: {expression}.", paramName);
        }
    }

    /// <summary>Requires a custom condition, capturing its source expression when no message is supplied.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfNot([DoesNotReturnIf(false)] bool condition, string? message = null, string? paramName = null,
        [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
        {
            ThrowInvalid(message ?? $"Condition must be true: {expression}.", paramName);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ThrowIfSameReference<T>(T first, T second, string message,
        [CallerArgumentExpression(nameof(first))] string? paramName = null) where T : class =>
        ThrowIf(ReferenceEquals(first, second), message, paramName);

    public static TExpected RequireType<TExpected>(object? value, string message,
        [CallerArgumentExpression(nameof(value))] string? paramName = null) =>
        value is TExpected typedValue ? typedValue : throw CreateInvalid(message, paramName);
}
