using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;

namespace App2d.Core.Tiles;

/// <summary>A sparse world view over independently editable, non-overlapping maps.</summary>
public sealed class WorldTileMap2D : IChangingTileMap2D, IDisposable
{
    private readonly Entry[] _entries;
    private readonly string[] _tilesets;
    private sealed record Entry(EditableTileMap2D Map, int X, int Y, byte[] Catalog, Action<TileChunk2D> Changed);

    public WorldTileMap2D(IEnumerable<EditableTileMap2D> maps)
    {
        var sources = maps.ToArray();
        if (sources.Length == 0)
        {
            throw new ArgumentException("A world needs at least one map.", nameof(maps));
        }

        TileSize = sources[0].TileSize;
        ChunkSize = sources[0].ChunkSize;
        Origin = sources.Select(m => m.Origin).Aggregate(Vector2f.Min);
        var max = sources.Select(m => m.WorldBounds.Max).Aggregate(Vector2f.Max);
        _tilesets = [.. sources.SelectMany(m => m.TilesetIds).Distinct(StringComparer.Ordinal)];
        if (_tilesets.Length > TileCell2D.MaximumTilesetCount)
        {
            throw new ArgumentException("The world supports at most 16 distinct tilesets.", nameof(maps));
        }

        _entries = new Entry[sources.Length];
        for (var i = 0; i < sources.Length; i++)
        {
            var map = sources[i];
            var offset = (map.Origin - Origin) / TileSize;
            Ensure.Equal(map.TileSize, TileSize);
            Ensure.Equal(map.ChunkSize, ChunkSize);
            Ensure.Finite(offset.X);
            Ensure.Finite(offset.Y);
            Ensure.Equal(offset.X, MathF.Floor(offset.X));
            Ensure.Equal(offset.Y, MathF.Floor(offset.Y));

            for (var j = 0; j < i; j++)
            {
                if (map.WorldBounds.Min.X < sources[j].WorldBounds.Max.X && map.WorldBounds.Max.X > sources[j].WorldBounds.Min.X &&
                    map.WorldBounds.Min.Y < sources[j].WorldBounds.Max.Y && map.WorldBounds.Max.Y > sources[j].WorldBounds.Min.Y)
                {
                    throw new ArgumentException("World maps cannot overlap.", nameof(maps));
                }
            }

            var x = checked((int)offset.X);
            var y = checked((int)offset.Y);
            _entries[i] = new(map, x, y,
                [.. map.TilesetIds.Select(id => checked((byte)Array.IndexOf(_tilesets, id)))],
                chunk => Invalidate(map, x, y, chunk));
        }
        Width = checked((int)((max.X - Origin.X) / TileSize));
        Height = checked((int)((max.Y - Origin.Y) / TileSize));
        foreach (var entry in _entries)
        {
            entry.Map.ChunkChanged += entry.Changed;
        }
    }

    public int Width { get; }
    public int Height { get; }
    public int ChunkSize { get; }
    public int ChunkColumns => (Width - 1) / ChunkSize + 1;
    public int ChunkRows => (Height - 1) / ChunkSize + 1;
    public float TileSize { get; }
    public Vector2f Origin { get; }
    public Rect2f WorldBounds => Rect2f.Create(Origin, Origin + new Vector2f(Width, Height) * TileSize);
    public IReadOnlyList<string> TilesetIds => _tilesets;
    public event Action<TileChunk2D>? ChunkChanged;

    private Entry? Find(int x, int y)
    {
        foreach (var entry in _entries)
        {
            if (x >= entry.X && y >= entry.Y && x - entry.X < entry.Map.Width && y - entry.Y < entry.Map.Height)
            {
                return entry;
            }
        }

        return null;
    }
    public TileKind2D GetTileKind(int x, int y) => Find(x, y) is { } e ? e.Map.GetTileKind(x - e.X, y - e.Y) : TileKind2D.Empty;
    public byte GetTilesetIndex(int x, int y) => Find(x, y) is { } e ? e.Catalog[e.Map.GetTilesetIndex(x - e.X, y - e.Y)] : (byte)0;
    public byte GetBackWall(int x, int y) => Find(x, y) is { } e && e.Map.GetBackWall(x - e.X, y - e.Y) is > 0 and var wall ? (byte)(e.Catalog[wall - 1] + 1) : (byte)0;
    public bool IsSolid(int x, int y) => GetTileKind(x, y).IsSolid();
    public TileChunk2D WorldToChunk(Vector2f position) => new(
        Math.Clamp((int)MathF.Floor((position.X - Origin.X) / (TileSize * ChunkSize)), 0, ChunkColumns - 1),
        Math.Clamp((int)MathF.Floor((position.Y - Origin.Y) / (TileSize * ChunkSize)), 0, ChunkRows - 1));

    public IReadOnlyList<TileCollisionRectangle2D> BuildCollisionRectangles(TileChunk2D chunk)
    {
        Ensure.Index(chunk.X, ChunkColumns, nameof(chunk));
        Ensure.Index(chunk.Y, ChunkRows, nameof(chunk));

        var x = chunk.X * ChunkSize;
        var y = chunk.Y * ChunkSize;
        var cells = new List<TileCellRectangle2D>();
        TileRectangleMesher2D.Mesh(Math.Min(ChunkSize, Width - x), Math.Min(ChunkSize, Height - y),
            (cx, cy) => GetTileKind(x + cx, y + cy), cells);
        return [.. cells.Select(c => new TileCollisionRectangle2D(Rect2f.Create(
            Origin + new Vector2f(x + c.X, y + c.Y) * TileSize,
            Origin + new Vector2f(x + c.X + c.Width, y + c.Y + c.Height) * TileSize), c.Kind)
        {
            Slope = TileSlope2D.FromRun(this, c.Kind, x + c.X, y + c.Y, c.Width)
        })];
    }

    private void Invalidate(EditableTileMap2D map, int x, int y, TileChunk2D chunk)
    {
        // Include neighbouring world chunks: their snapshots sample a one-cell halo across map seams.
        var minX = Math.Max(0, x + chunk.X * ChunkSize - 1) / ChunkSize;
        var minY = Math.Max(0, y + chunk.Y * ChunkSize - 1) / ChunkSize;
        var maxX = Math.Min(Width - 1, x + Math.Min(map.Width, (chunk.X + 1) * ChunkSize)) / ChunkSize;
        var maxY = Math.Min(Height - 1, y + Math.Min(map.Height, (chunk.Y + 1) * ChunkSize)) / ChunkSize;
        // A ramp can continue into another map. A change at the seam alters that part's pitch too.
        if (_entries.Length > 1 && (chunk.X == 0 || chunk.X == map.ChunkColumns - 1))
        {
            for (var row = y + chunk.Y * ChunkSize; row < y + Math.Min(map.Height, (chunk.Y + 1) * ChunkSize); row++)
            {
                if (chunk.X == 0 && x > 0)
                    minX = Math.Min(minX, TileSlope2D.RunEnd(this, x - 1, row, -1) / ChunkSize);
                if (chunk.X == map.ChunkColumns - 1 && x + map.Width < Width)
                    maxX = Math.Max(maxX, TileSlope2D.RunEnd(this, x + map.Width, row, 1) / ChunkSize);
            }
        }
        for (var cy = minY; cy <= maxY; cy++)
        {
            for (var cx = minX; cx <= maxX; cx++)
            {
                ChunkChanged?.Invoke(new(cx, cy));
            }
        }
    }

    public void Dispose()
    {
        foreach (var entry in _entries)
        {
            entry.Map.ChunkChanged -= entry.Changed;
        }
    }
}
