using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;

namespace App2d.Core.Tiles;

[Flags]
public enum TileKind2D : byte
{
    Empty = 0,
    Solid = 1 << 0,
    OneWay = 1 << 1,
    Grippable = 1 << 2,
    Spikes = 1 << 3,
    // A grippable cell without a solid wall is a climb-through ladder.
    // This uses the existing four-bit format; Solid | Grippable stays a wall.
    Ladder = Grippable
}

public static class TileKind2DExtensions
{
    public static bool IsLadder(this TileKind2D kind) => kind == TileKind2D.Ladder;

    public static bool IsSolid(this TileKind2D kind) => (kind & TileKind2D.Solid) != 0;

    public static bool IsOneWay(this TileKind2D kind) => (kind & TileKind2D.OneWay) != 0;

    public static bool IsGrippable(this TileKind2D kind) => (kind & TileKind2D.Grippable) != 0;

    public static bool IsSpikes(this TileKind2D kind) => (kind & TileKind2D.Spikes) != 0;

    public static bool IsCollidable(this TileKind2D kind) => kind.IsSolid() || kind.IsOneWay();
}

public readonly record struct TileCollisionRectangle2D(Rect2f Bounds, TileKind2D Kind);

/// <summary>
/// One compact authored map cell: the lowest four bits are the tile type, the next four its tileset, and the five above them
/// the wall seen behind it. The three highest bits are spare and must be zero.
/// </summary>
public readonly record struct TileCell2D
{
    public const int MaximumTilesetCount = 16;
    private const byte KindMask = 0x0f;

    /// <param name="backWall">0 for none, else the index of its tileset plus one.</param>
    public TileCell2D(TileKind2D kind, byte tilesetIndex, byte backWall = 0)
    {
        if (((byte)kind & ~KindMask) != 0)
        {
            Ensure.ThrowOutOfRange(kind, "Tile kind must fit in four bits.");
        }

        if (tilesetIndex >= MaximumTilesetCount)
        {
            Ensure.ThrowOutOfRange(tilesetIndex, "Tileset index must fit in four bits.");
        }

        if (backWall > MaximumTilesetCount)
        {
            Ensure.ThrowOutOfRange(backWall, "A back wall must be zero, or a tileset index plus one.");
        }

        Packed = (ushort)((backWall << 8) | (tilesetIndex << 4) | (byte)kind);
    }

    public TileCell2D(ushort packed)
    {
        if (packed >> 8 > MaximumTilesetCount)
        {
            Ensure.ThrowOutOfRange(packed, "A packed cell has an unknown back wall, or spare bits that are not zero.");
        }

        Packed = packed;
    }

    public ushort Packed { get; }
    public TileKind2D Kind => (TileKind2D)(Packed & KindMask);
    public byte TilesetIndex => (byte)((Packed >> 4) & 0x0f);
    /// <summary>0 for none, else the index of its tileset plus one.</summary>
    public byte BackWall => (byte)(Packed >> 8);
    public bool HasBackWall => BackWall != 0;
}
