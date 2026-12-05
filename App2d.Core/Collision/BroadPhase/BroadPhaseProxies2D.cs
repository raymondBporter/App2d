using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;

namespace App2d.Core.Collision.BroadPhase;

/// <summary>
/// The items of one broad phase and their rectangles, stored by proxy number. Numbers of removed items are reused, so
/// the storage only grows to the most items ever held at once.
/// </summary>
internal sealed class BroadPhaseProxies2D<T> where T : class
{
    private readonly Stack<int> _free = new();
    private T?[] _items = new T?[16];
    private Rect2f[] _bounds = new Rect2f[16];

    public int Count { get; private set; }
    /// <summary>One past the highest proxy number handed out so far. Numbers below it may be free: see <see cref="IsLive"/>.</summary>
    public int Limit { get; private set; }

    public int Add(T item, Rect2f bounds)
    {
        Ensure.ThrowIfNull(item);
        if (!_free.TryPop(out var proxy))
        {
            proxy = Limit++;
            if (proxy == _items.Length)
            {
                Array.Resize(ref _items, proxy * 2);
                Array.Resize(ref _bounds, proxy * 2);
            }
        }

        _items[proxy] = item;
        _bounds[proxy] = bounds;
        Count++;
        return proxy;
    }

    public void Remove(int proxy)
    {
        RequireLive(proxy);
        _items[proxy] = null;
        _free.Push(proxy);
        Count--;
    }

    public void Clear()
    {
        Array.Clear(_items, 0, Limit);
        _free.Clear();
        Count = 0;
        Limit = 0;
    }

    public bool IsLive(int proxy) => (uint)proxy < (uint)Limit && _items[proxy] is not null;
    public T Item(int proxy) => _items[proxy]!;
    public ref Rect2f Bounds(int proxy) => ref _bounds[proxy];

    public void RequireLive(int proxy) => Ensure.ThrowIf(!IsLive(proxy), "The proxy does not name an item of this broad phase.", nameof(proxy));
}
