using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Validation;

namespace App2d.Core.Collision.BroadPhase;

/// <summary>
/// Tests every rectangle against every other. Adding, moving and removing cost nothing, so for a handful of items that all
/// move every step it can beat any structure; it is also the plain answer the other broad phases are checked against.
/// </summary>
public sealed class BruteForceBroadPhase2D<T> : IBroadPhase2D<T> where T : class
{
    private readonly BroadPhaseProxies2D<T> _proxies = new();

    public int Count => _proxies.Count;

    public int Add(T item, Rect2f bounds) => _proxies.Add(item, bounds);

    public void Move(int proxy, Rect2f bounds)
    {
        _proxies.RequireLive(proxy);
        _proxies.Bounds(proxy) = bounds;
    }

    public void Remove(int proxy) => _proxies.Remove(proxy);

    public void Clear() => _proxies.Clear();

    public void Query(Rect2f bounds, List<T> results)
    {
        Ensure.ThrowIfNull(results);
        for (var proxy = 0; proxy < _proxies.Limit; proxy++)
        {
            if (_proxies.IsLive(proxy) && bounds.Intersects(_proxies.Bounds(proxy)))
            {
                results.Add(_proxies.Item(proxy));
            }
        }
    }

    public void CollectPairs(List<BroadPhasePair2D<T>> pairs)
    {
        Ensure.ThrowIfNull(pairs);
        for (var first = 0; first < _proxies.Limit; first++)
        {
            if (!_proxies.IsLive(first))
            {
                continue;
            }

            var bounds = _proxies.Bounds(first);
            for (var second = first + 1; second < _proxies.Limit; second++)
            {
                if (_proxies.IsLive(second) && bounds.Intersects(_proxies.Bounds(second)))
                {
                    pairs.Add(new(_proxies.Item(first), _proxies.Item(second)));
                }
            }
        }
    }
}
