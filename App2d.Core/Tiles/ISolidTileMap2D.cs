using App2d.Core.Geometry.Primitives;

namespace App2d.Core.Tiles;

public interface IChangingTileMap2D : IChunkedTileMap2D
{
    event Action<TileChunk2D>? ChunkChanged;
}

public interface ISolidTileMap2D
{
    int Width { get; }
    int Height { get; }
    float TileSize { get; }
    Vector2f Origin { get; }

    bool IsSolid(int x, int y);
}

/// <summary>
/// The synchronous data view consumed by chunk streaming. Implementations may
/// generate chunks, read them from storage, or front either source with a cache.
/// </summary>
public interface IChunkedTileMap2D : ISolidTileMap2D
{
    int ChunkSize { get; }
    int ChunkColumns { get; }
    int ChunkRows { get; }
    Rect2f WorldBounds { get; }
    IReadOnlyList<string> TilesetIds { get; }

    TileKind2D GetTileKind(int x, int y);
    byte GetTilesetIndex(int x, int y);
    /// <summary>The wall seen behind a tile: 0 for none, else its index in <see cref="TilesetIds"/> plus one.</summary>
    byte GetBackWall(int x, int y);
    TileChunk2D WorldToChunk(Vector2f worldPosition);
    IReadOnlyList<TileCollisionRectangle2D> BuildCollisionRectangles(TileChunk2D chunk);
}
