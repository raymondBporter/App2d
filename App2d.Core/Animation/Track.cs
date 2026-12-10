using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Core.Animation;

/// <summary>A value at a time, and how to move from it to the next key. A null <see cref="Next"/> uses the track's rule.</summary>
public readonly record struct Key<T>(float Time, T Value, Interpolator<T, float>? Next = null);

/// <summary>
/// Keys in increasing time order. Sampling between two keys interpolates from the earlier one; before the first key and
/// after the last, their values hold.
/// </summary>
public sealed class Track<T>
{
    [JsonConstructor]
    private Track(Interpolator<T, float> rule, ImmutableArray<Key<T>> keys) : this(rule, keys.AsSpan())
    {
        if (!rule.IsInitialized) throw new JsonException("A track needs an interpolation rule.");
    }

    public Track(Interpolator<T, float> rule, params ReadOnlySpan<Key<T>> keys)
    {
        Ensure.ThrowIf(keys.IsEmpty, "A track needs at least one key.", nameof(keys));
        for (var i = 1; i < keys.Length; i++)
        {
            Ensure.ThrowIf(!(keys[i].Time > keys[i - 1].Time), "Keys must be in increasing time order.", nameof(keys));
        }
        Rule = rule;
        Keys = [.. keys];
    }

    /// <summary>How to move between two keys when the earlier one does not say.</summary>
    public Interpolator<T, float> Rule { get; }
    public ImmutableArray<Key<T>> Keys { get; }

    public T Sample(float time)
    {
        // A single key is one value at any time, including NaN.
        if (Keys.Length == 1 || time <= Keys[0].Time) return Keys[0].Value;
        if (time >= Keys[^1].Time) return Keys[^1].Value;
        // The first key after the time; the one before it starts the segment. A NaN time keeps the first segment.
        var next = Math.Clamp(OrderedSearch.UpperBound(Keys.AsSpan(), time, static key => key.Time), 1, Keys.Length - 1);
        var from = Keys[next - 1];
        var to = Keys[next];
        return time == from.Time ? from.Value : (from.Next ?? Rule).Evaluate(from.Value, to.Value, (time - from.Time) / (to.Time - from.Time));
    }
}

/// <summary>Tracks with the usual rule for their value.</summary>
public static class Track
{
    /// <summary>Interpolates by the value type's own rule.</summary>
    public static Track<T> Of<T>(params ReadOnlySpan<Key<T>> keys) where T : IInterpolatable<T, float> => new(Interpolation.Default<T, float>(), keys);
    /// <summary>Interpolates numbers in a straight line.</summary>
    public static Track<float> Linear(params ReadOnlySpan<Key<float>> keys) => new(Interpolation.Linear<float>(), keys);
    /// <summary>Interpolates angles in radians the shortest way round.</summary>
    public static Track<float> Angle(params ReadOnlySpan<Key<float>> keys) => new(Interpolation.ShortestAngle<float>(), keys);
    /// <summary>One value for the whole clip.</summary>
    public static Track<T> Constant<T>(T value) => new(Interpolation.Hold<T, float>(), [new(0, value)]);
    /// <summary>Holds each key's value until the next key.</summary>
    public static Track<T> Held<T>(params ReadOnlySpan<Key<T>> keys) => new(Interpolation.Hold<T, float>(), keys);
}
