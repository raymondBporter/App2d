using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Grids;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Views.Level;

/// <summary>
/// One chunk of a tile map as it was when captured, with a one-cell halo so edges and corners can be sampled without
/// reaching into the map. The terrain view builds a chunk's visuals from one of these and rebuilds when the chunk changes.
/// </summary>
public sealed class TerrainChunk : IChunkedTileMap2D
{
    /// <summary>Row-major cells, including a one-cell halo on every side.</summary>
    public ImmutableArray<TileCell2D> Cells { get; }
    public TileChunk2D Chunk { get; }
    public long Revision { get; }
    public int Width { get; }
    public int Height { get; }
    public int ChunkSize { get; }
    public float TileSize { get; }
    public Vector2f Origin { get; }
    public int ChunkColumns => (Width + ChunkSize - 1) / ChunkSize;
    public int ChunkRows => (Height + ChunkSize - 1) / ChunkSize;
    public Rect2f WorldBounds => this.GridGeometry.GetBounds(
        new GridCellRange2D(default, new(Width - 1, Height - 1)));
    public ImmutableArray<string> TilesetIds { get; }
    IReadOnlyList<string> IChunkedTileMap2D.TilesetIds => TilesetIds;
    public ImmutableArray<TileCollisionRectangle2D> Collisions { get; }

    public TerrainChunk(TileChunk2D chunk, long revision, int width, int height,
        int chunkSize, float tileSize, Vector2f origin, ImmutableArray<string> tilesetIds,
        ImmutableArray<TileCollisionRectangle2D> collisions, ImmutableArray<TileCell2D> cells)
    {
        Ensure.Positive(width);
        Ensure.Positive(height);
        Ensure.Positive(chunkSize);
        Ensure.Positive(tileSize);
        Ensure.Finite(origin);
        Ensure.NonNegative(revision);
        if (chunk.X < 0 || chunk.Y < 0 || chunk.X > (width - 1) / chunkSize || chunk.Y > (height - 1) / chunkSize)
        {
            Ensure.ThrowOutOfRange(chunk, "Chunk coordinates must lie within the map.");
        }

        var cellCount = checked((chunkSize + 2) * (chunkSize + 2));
        Ensure.ThrowIf(cells.IsDefault || cells.Length != cellCount,
            "Cells must include the complete chunk and its one-cell halo.", nameof(cells));
        Ensure.ThrowIf(tilesetIds.IsDefaultOrEmpty || tilesetIds.Length > TileCell2D.MaximumTilesetCount ||
            tilesetIds.Any(string.IsNullOrWhiteSpace), "A valid tileset catalog is required.", nameof(tilesetIds));
        Ensure.ThrowIf(cells.Any(cell => cell.TilesetIndex >= tilesetIds.Length || cell.BackWall > tilesetIds.Length),
            "A cell refers to a missing tileset.", nameof(cells));
        Ensure.ThrowIf(collisions.IsDefault ||
            collisions.Any(c => !c.Bounds.IsFinite || !NumericValidation.IsPositive(c.Bounds.Size)),
            "Collision rectangles must be initialized and finite.", nameof(collisions));
        Chunk = chunk;
        Revision = revision;
        Width = width;
        Height = height;
        ChunkSize = chunkSize;
        TileSize = tileSize;
        Origin = origin;
        TilesetIds = tilesetIds;
        Collisions = collisions;
        Cells = cells;
    }

    public static TerrainChunk Capture(IChunkedTileMap2D map, TileChunk2D chunk, long revision)
    {
        Ensure.NotNull(map);
        var cells = ImmutableArray.CreateBuilder<TileCell2D>(checked((map.ChunkSize + 2) * (map.ChunkSize + 2)));
        for (var y = -1; y <= map.ChunkSize; y++)
        {
            for (var x = -1; x <= map.ChunkSize; x++)
            {
                var tileX = chunk.X * map.ChunkSize + x;
                var tileY = chunk.Y * map.ChunkSize + y;
                cells.Add(new(map.GetTileKind(tileX, tileY), map.GetTilesetIndex(tileX, tileY), map.GetBackWall(tileX, tileY)));
            }
        }

        return new(chunk, revision, map.Width, map.Height, map.ChunkSize, map.TileSize, map.Origin,
            [.. map.TilesetIds], [.. map.BuildCollisionRectangles(chunk)], cells.MoveToImmutable());
    }

    private TileCell2D GetCell(int x, int y)
    {
        var localX = x - Chunk.X * ChunkSize + 1;
        var localY = y - Chunk.Y * ChunkSize + 1;
        return localX >= 0 && localX < ChunkSize + 2 && localY >= 0 && localY < ChunkSize + 2
            ? Cells[localY * (ChunkSize + 2) + localX] : default;
    }

    public TileKind2D GetTileKind(int x, int y) => GetCell(x, y).Kind;
    public byte GetTilesetIndex(int x, int y) => GetCell(x, y).TilesetIndex;
    public byte GetBackWall(int x, int y) => GetCell(x, y).BackWall;
    public bool IsSolid(int x, int y) => GetTileKind(x, y).IsSolid();
    public TileChunk2D WorldToChunk(Vector2f position) => new(
        (int)MathF.Floor((position.X - Origin.X) / (TileSize * ChunkSize)),
        (int)MathF.Floor((position.Y - Origin.Y) / (TileSize * ChunkSize)));
    public IReadOnlyList<TileCollisionRectangle2D> BuildCollisionRectangles(TileChunk2D chunk) =>
        chunk == Chunk ? Collisions : throw Ensure.CreateInvalid("This snapshot contains one chunk.", nameof(chunk));
}
