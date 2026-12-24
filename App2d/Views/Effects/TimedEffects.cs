using App2d.Core.Validation;

namespace App2d.Views.Effects;

/// <summary>Short-lived visual events in draw order. Reuses list storage across frames and resets.</summary>
internal sealed class TimedEffects<T>
{
    private readonly List<(T Value, float Remaining, float Duration)> _items = [];

    public int Count => _items.Count;

    public (T Value, float Fade) this[int index]
    {
        get
        {
            var (Value, Remaining, Duration) = _items[index];
            return (Value, Remaining / Duration);
        }
    }

    public void Add(T value, float duration) => _items.Add((value, Ensure.Positive(duration), duration));

    public void Advance(float dt)
    {
        Ensure.NonNegative(dt);
        var kept = 0;
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            item.Remaining -= dt;
            if (item.Remaining > 0) _items[kept++] = item;
        }
        _items.RemoveRange(kept, _items.Count - kept);
    }

    public void Clear() => _items.Clear();
}
