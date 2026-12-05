using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Grids;
using App2d.Core.Validation;

namespace App2d.Core.Collision.BroadPhase;

/// <summary>
/// A sparse grid of square cells; each item is listed in every cell its rectangle touches. A query only looks at the cells
/// under it, so it stays quick however many items the set holds, and moving an item inside the cells it already covers
/// costs nothing. It suits things that are queried far more often than they change: terrain above all.
/// <para>
/// An item too big for the grid (an unbounded half-space, or one covering more than <see cref="MaximumCellsPerItem"/>
/// cells) goes on a short side list that every query and pair pass also reads.
/// </para>
/// </summary>
public sealed class GridBroadPhase2D<T> : IBroadPhase2D<T> where T : class
{
    public const int MaximumCellsPerItem = 4_096;
    private const int MaximumSpareBuckets = 256;

    private readonly BroadPhaseProxies2D<T> _proxies = new();
    private readonly Dictionary<Vector2i, List<int>> _cells = [];
    private readonly Stack<List<int>> _spareBuckets = new();
    private readonly List<int> _oversized = [];
    private readonly GridGeometry2D _grid;
    // The cells each proxy is listed in; empty for a proxy on the oversized list.
    private GridCellRange2D[] _ranges = new GridCellRange2D[16];
    private int[] _stamps = new int[16];
    private int _stamp;

    public GridBroadPhase2D(float cellSize = 256f)
    {
        Ensure.Positive(cellSize);
        _grid = new(cellSize);
    }

    public float CellSize => _grid.CellSize.Width;
    public int Count => _proxies.Count;

    public int Add(T item, Rect2f bounds)
    {
        var proxy = _proxies.Add(item, bounds);
        if (proxy >= _ranges.Length)
        {
            Array.Resize(ref _ranges, _ranges.Length * 2);
            Array.Resize(ref _stamps, _stamps.Length * 2);
        }

        _stamps[proxy] = 0;
        _ranges[proxy] = Cover(bounds);
        AddToCells(proxy, _ranges[proxy]);
        return proxy;
    }

    public void Move(int proxy, Rect2f bounds)
    {
        _proxies.RequireLive(proxy);
        _proxies.Bounds(proxy) = bounds;
        var range = Cover(bounds);
        if (range == _ranges[proxy])
        {
            return;
        }

        RemoveFromCells(proxy, _ranges[proxy]);
        _ranges[proxy] = range;
        AddToCells(proxy, range);
    }

    public void Remove(int proxy)
    {
        _proxies.RequireLive(proxy);
        RemoveFromCells(proxy, _ranges[proxy]);
        _proxies.Remove(proxy);
    }

    public void Clear()
    {
        foreach (var bucket in _cells.Values)
        {
            Spare(bucket);
        }

        _cells.Clear();
        _oversized.Clear();
        _proxies.Clear();
    }

    public void Query(Rect2f bounds, List<T> results)
    {
        Ensure.ThrowIfNull(results);
        if (!_grid.TryGetCellRange(bounds, out var range))
        {
            // No cell range (unbounded, say): everything is a candidate.
            for (var proxy = 0; proxy < _proxies.Limit; proxy++)
            {
                if (_proxies.IsLive(proxy) && bounds.Intersects(_proxies.Bounds(proxy)))
                {
                    results.Add(_proxies.Item(proxy));
                }
            }

            return;
        }

        var stamp = NextStamp();
        if (range.CellCount > _cells.Count)
        {
            // A wide query over a sparse grid: walk the cells that exist instead of every cell asked about.
            foreach (var (cell, bucket) in _cells)
            {
                if (range.Contains(cell))
                {
                    Visit(bucket, bounds, stamp, results);
                }
            }
        }
        else
        {
            foreach (var cell in range)
            {
                if (_cells.TryGetValue(cell, out var bucket))
                {
                    Visit(bucket, bounds, stamp, results);
                }
            }
        }

        foreach (var proxy in _oversized)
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
        foreach (var (cell, bucket) in _cells)
        {
            for (var i = 0; i < bucket.Count; i++)
            {
                var first = bucket[i];
                var firstRange = _ranges[first];
                var firstBounds = _proxies.Bounds(first);
                for (var j = i + 1; j < bucket.Count; j++)
                {
                    var second = bucket[j];
                    var secondRange = _ranges[second];
                    // Two items can share several cells; the pair belongs to the lowest-left cell they share.
                    if (cell.X == Math.Max(firstRange.Minimum.X, secondRange.Minimum.X) &&
                        cell.Y == Math.Max(firstRange.Minimum.Y, secondRange.Minimum.Y) &&
                        firstBounds.Intersects(_proxies.Bounds(second)))
                    {
                        pairs.Add(new(_proxies.Item(first), _proxies.Item(second)));
                    }
                }
            }
        }

        foreach (var first in _oversized)
        {
            var bounds = _proxies.Bounds(first);
            for (var second = 0; second < _proxies.Limit; second++)
            {
                // Two oversized items would otherwise find each other twice.
                if (second == first || !_proxies.IsLive(second) || (_ranges[second].IsEmpty && second < first))
                {
                    continue;
                }

                if (bounds.Intersects(_proxies.Bounds(second)))
                {
                    pairs.Add(new(_proxies.Item(first), _proxies.Item(second)));
                }
            }
        }
    }

    private void Visit(List<int> bucket, Rect2f bounds, int stamp, List<T> results)
    {
        foreach (var proxy in bucket)
        {
            if (_stamps[proxy] == stamp)
            {
                continue;
            }

            _stamps[proxy] = stamp;
            if (bounds.Intersects(_proxies.Bounds(proxy)))
            {
                results.Add(_proxies.Item(proxy));
            }
        }
    }

    /// <summary>The cells a rectangle is listed in, or empty when it belongs on the oversized list.</summary>
    private GridCellRange2D Cover(Rect2f bounds) =>
        _grid.TryGetCellRange(bounds, out var range) && range.CellCount <= MaximumCellsPerItem ? range : default;

    private void AddToCells(int proxy, GridCellRange2D range)
    {
        if (range.IsEmpty)
        {
            _oversized.Add(proxy);
            return;
        }

        foreach (var cell in range)
        {
            if (!_cells.TryGetValue(cell, out var bucket))
            {
                bucket = _spareBuckets.TryPop(out var spare) ? spare : [];
                _cells.Add(cell, bucket);
            }

            bucket.Add(proxy);
        }
    }

    private void RemoveFromCells(int proxy, GridCellRange2D range)
    {
        if (range.IsEmpty)
        {
            _oversized.Remove(proxy);
            return;
        }

        foreach (var cell in range)
        {
            var bucket = _cells[cell];
            var index = bucket.IndexOf(proxy);
            bucket[index] = bucket[^1];
            bucket.RemoveAt(bucket.Count - 1);
            if (bucket.Count == 0)
            {
                _cells.Remove(cell);
                Spare(bucket);
            }
        }
    }

    // Emptied buckets are kept for the next cell that needs one, so things moving from cell to cell allocate nothing.
    private void Spare(List<int> bucket)
    {
        bucket.Clear();
        if (_spareBuckets.Count < MaximumSpareBuckets)
        {
            _spareBuckets.Push(bucket);
        }
    }

    private int NextStamp()
    {
        if (_stamp == int.MaxValue)
        {
            Array.Clear(_stamps);
            _stamp = 0;
        }

        return ++_stamp;
    }
}
