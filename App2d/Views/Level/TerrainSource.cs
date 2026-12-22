using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Grids;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Views.Level;

/// <summary>
/// Camera-independent chunk observations and a grid query for the local map. It says which chunks are still worth keeping,
/// so that what is held for a world does not grow with how much of it has been seen.
/// </summary>
internal sealed class TerrainSource : IDisposable
{
    /// <summary>How far beyond the visible chunks one is kept: well past anything a frame draws or a tree reaches.</summary>
    private const int KeptMargin = 4;
    private readonly Dictionary<TileChunk2D, TerrainChunk> _chunks = [];
    private GridCellRange2D _visible;
    private long _revision;

    public IChunkedTileMap2D Map { get; }
    public int CachedChunkCount => _chunks.Count;
    public event Action<TileChunk2D>? ChunkChanged;
    /// <summary>
    /// The chunk is far from the camera: let go of what was built for it. Its tiles are as they were, so what is built for
    /// its neighbours still holds. Also raised for chunks that nothing was built for.
    /// </summary>
    public event Action<TileChunk2D>? ChunkDropped;

    public TerrainSource(IChunkedTileMap2D map)
    {
        Map = Ensure.RequireNotNull(map);
        if (map is IChangingTileMap2D editable)
        {
            editable.ChunkChanged += Invalidate;
        }
    }

    public GridCellRange2D QueryChunks(Rect2f bounds)
    {
        Ensure.ThrowIf(!bounds.IsFinite, "Viewport bounds must be finite.", nameof(bounds));
        return bounds.TryIntersect(Map.WorldBounds, out var clipped)
            ? Map.ChunkGridGeometry.GetCellRange(clipped, Map.ChunkGridSize)
            : default;
    }

    public GridCellRange2D QueryTerrain(Rect2f visible)
    {
        // The tileset can draw artwork one tile past the owning cell.
        return QueryChunks(visible.InflatedBy(Map.TileSize));
    }

    /// <summary>Drops every chunk far from what is <paramref name="visible"/>. Does nothing until other chunks come into view.</summary>
    public void KeepNear(Rect2f visible)
    {
        var chunks = QueryChunks(visible);
        if (chunks.IsEmpty || chunks == _visible)
        {
            return;
        }

        _visible = chunks;
        // The whole map, not just what is held here: the views also build for chunks that were never captured.
        for (var y = 0; y < Map.ChunkRows; y++)
        {
            for (var x = 0; x < Map.ChunkColumns; x++)
            {
                if (x < chunks.Minimum.X - KeptMargin || x > chunks.Maximum.X + KeptMargin ||
                    y < chunks.Minimum.Y - KeptMargin || y > chunks.Maximum.Y + KeptMargin)
                {
                    _chunks.Remove(new(x, y));
                    ChunkDropped?.Invoke(new(x, y));
                }
            }
        }
    }

    public TerrainChunk GetChunk(TileChunk2D chunk)
    {
        if (!_chunks.TryGetValue(chunk, out var snapshot))
        {
            snapshot = TerrainChunk.Capture(Map, chunk, ++_revision);
            _chunks.Add(chunk, snapshot);
        }
        return snapshot;
    }

    private void Invalidate(TileChunk2D chunk)
    {
        _chunks.Remove(chunk);
        ChunkChanged?.Invoke(chunk);
    }

    public void Dispose()
    {
        if (Map is IChangingTileMap2D editable)
        {
            editable.ChunkChanged -= Invalidate;
        }

        _chunks.Clear();
    }
}
