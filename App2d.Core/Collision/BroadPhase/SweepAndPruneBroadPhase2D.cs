using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Validation;

namespace App2d.Core.Collision.BroadPhase;

/// <summary>
/// Keeps the items in order of where their rectangles start along one axis. Finding the pairs is then one walk along the
/// list, looking ahead from each item only as far as its own end. Adding and moving cost nothing until the next question,
/// which first puts the list back in order; things that move a little each step leave it almost in order, so that is one
/// cheap pass. It suits a set where most things move every step.
/// <para>Pick the axis the items are spread along: X for a side-scroller.</para>
/// <para>An item with no finite extent on the axis goes on a short side list that every query and pair pass also reads.</para>
/// </summary>
public sealed class SweepAndPruneBroadPhase2D<T> : IBroadPhase2D<T> where T : class
{
    // More new items than this since the last question and a full sort is cheaper than sliding each into place.
    private const int MaximumInsertionSortArrivals = 16;

    private readonly BroadPhaseProxies2D<T> _proxies = new();
    private readonly List<int> _order = [];
    private readonly List<int> _unbounded = [];
    private readonly Comparison<int> _byStart;
    private bool[] _isUnbounded = new bool[16];
    private bool _ordered = true;
    private int _arrivals;
    // The longest item along the axis, rounded up: nothing starting further than this before a query can reach it.
    private float _longest;

    public SweepAndPruneBroadPhase2D(SweepAxis2D axis = SweepAxis2D.X)
    {
        Ensure.ThrowIf(axis is not (SweepAxis2D.X or SweepAxis2D.Y), "Unknown sweep axis.", nameof(axis));
        Axis = axis;
        _byStart = (first, second) => Start(first).CompareTo(Start(second));
    }

    public SweepAxis2D Axis { get; }
    public int Count => _proxies.Count;

    public int Add(T item, Rect2f bounds)
    {
        var proxy = _proxies.Add(item, bounds);
        if (proxy >= _isUnbounded.Length)
        {
            Array.Resize(ref _isUnbounded, _isUnbounded.Length * 2);
        }

        _isUnbounded[proxy] = !HasFiniteExtent(bounds);
        Enter(proxy);
        return proxy;
    }

    public void Move(int proxy, Rect2f bounds)
    {
        _proxies.RequireLive(proxy);
        _proxies.Bounds(proxy) = bounds;
        var unbounded = !HasFiniteExtent(bounds);
        if (unbounded != _isUnbounded[proxy])
        {
            Leave(proxy);
            _isUnbounded[proxy] = unbounded;
            Enter(proxy);
        }

        _ordered = false;
    }

    public void Remove(int proxy)
    {
        _proxies.RequireLive(proxy);
        Leave(proxy);
        _proxies.Remove(proxy);
    }

    public void Clear()
    {
        _order.Clear();
        _unbounded.Clear();
        _proxies.Clear();
        _ordered = true;
        _arrivals = 0;
        _longest = 0;
    }

    public void Query(Rect2f bounds, List<T> results)
    {
        Ensure.ThrowIfNull(results);
        PutInOrder();
        var (start, end) = Extent(bounds);
        // Only items starting within the longest item's length before the query can reach into it.
        var index = float.IsFinite(start) ? FirstStartingAtOrAfter(MathF.BitDecrement(start - _longest)) : 0;
        for (; index < _order.Count; index++)
        {
            var proxy = _order[index];
            var candidate = _proxies.Bounds(proxy);
            if (StartOf(candidate) > end)
            {
                break;
            }

            if (bounds.Intersects(candidate))
            {
                results.Add(_proxies.Item(proxy));
            }
        }

        foreach (var proxy in _unbounded)
        {
            if (bounds.Intersects(_proxies.Bounds(proxy)))
            {
                results.Add(_proxies.Item(proxy));
            }
        }
    }

    public void CollectPairs(List<BroadPhasePair2D<T>> pairs)
    {
        Ensure.ThrowIfNull(pairs);
        PutInOrder();
        for (var i = 0; i < _order.Count; i++)
        {
            var first = _order[i];
            var bounds = _proxies.Bounds(first);
            var end = Extent(bounds).End;
            for (var j = i + 1; j < _order.Count; j++)
            {
                var second = _order[j];
                var candidate = _proxies.Bounds(second);
                if (StartOf(candidate) > end)
                {
                    break;
                }

                if (bounds.Intersects(candidate))
                {
                    pairs.Add(new(_proxies.Item(first), _proxies.Item(second)));
                }
            }
        }

        for (var i = 0; i < _unbounded.Count; i++)
        {
            var first = _unbounded[i];
            var bounds = _proxies.Bounds(first);
            foreach (var second in _order)
            {
                if (bounds.Intersects(_proxies.Bounds(second)))
                {
                    pairs.Add(new(_proxies.Item(first), _proxies.Item(second)));
                }
            }

            for (var j = i + 1; j < _unbounded.Count; j++)
            {
                if (bounds.Intersects(_proxies.Bounds(_unbounded[j])))
                {
                    pairs.Add(new(_proxies.Item(first), _proxies.Item(_unbounded[j])));
                }
            }
        }
    }

    private void Enter(int proxy)
    {
        if (_isUnbounded[proxy])
        {
            _unbounded.Add(proxy);
            return;
        }

        _order.Add(proxy);
        _arrivals++;
        _ordered = false;
    }

    private void Leave(int proxy)
    {
        // Taking one out leaves the rest in the order they were in.
        if (_isUnbounded[proxy])
        {
            _unbounded.Remove(proxy);
        }
        else
        {
            _order.Remove(proxy);
        }
    }

    private void PutInOrder()
    {
        if (_ordered)
        {
            return;
        }

        if (_arrivals > MaximumInsertionSortArrivals)
        {
            _order.Sort(_byStart);
        }
        else
        {
            // Almost in order already, so each item slides at most a place or two.
            for (var i = 1; i < _order.Count; i++)
            {
                var proxy = _order[i];
                var start = Start(proxy);
                var j = i - 1;
                while (j >= 0 && Start(_order[j]) > start)
                {
                    _order[j + 1] = _order[j];
                    j--;
                }

                _order[j + 1] = proxy;
            }
        }

        var longest = 0f;
        foreach (var proxy in _order)
        {
            var (start, end) = Extent(_proxies.Bounds(proxy));
            longest = MathF.Max(longest, end - start);
        }

        // Rounded up, with the rounded-down search start in Query, so float error can only widen the search.
        _longest = MathF.BitIncrement(longest);
        _arrivals = 0;
        _ordered = true;
    }

    private int FirstStartingAtOrAfter(float value)
    {
        var low = 0;
        var high = _order.Count;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (Start(_order[middle]) < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private float Start(int proxy) => StartOf(_proxies.Bounds(proxy));
    private float StartOf(Rect2f bounds) => Axis == SweepAxis2D.X ? bounds.Min.X : bounds.Min.Y;
    private (float Start, float End) Extent(Rect2f bounds) => Axis == SweepAxis2D.X ? (bounds.Min.X, bounds.Max.X) : (bounds.Min.Y, bounds.Max.Y);

    private bool HasFiniteExtent(Rect2f bounds)
    {
        var (start, end) = Extent(bounds);
        return float.IsFinite(start) && float.IsFinite(end);
    }
}
