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
    Ladder = Grippable,
    // A horizontal run of matching cells rises or falls one tile from left to right.
    SlopeUp = Solid | (1 << 4),
    SlopeDown = Solid | (1 << 5)
}

public static class TileKind2DExtensions
{
    public static bool IsLadder(this TileKind2D kind) => kind == TileKind2D.Ladder;

    public static bool IsSolid(this TileKind2D kind) => (kind & TileKind2D.Solid) != 0;

    public static bool IsSlope(this TileKind2D kind) => kind is TileKind2D.SlopeUp or TileKind2D.SlopeDown;

    public static bool IsOneWay(this TileKind2D kind) => (kind & TileKind2D.OneWay) != 0;

    public static bool IsGrippable(this TileKind2D kind) => (kind & TileKind2D.Grippable) != 0;

    public static bool IsSpikes(this TileKind2D kind) => (kind & TileKind2D.Spikes) != 0;

    public static bool IsCollidable(this TileKind2D kind) => kind.IsSolid() || kind.IsOneWay();
}

public readonly record struct TileCollisionRectangle2D(Rect2f Bounds, TileKind2D Kind)
{
    /// <summary>For a slope, only the part of the rectangle under this edge is solid.</summary>
    public TileSlope2D? Slope { get; init; }
}

/// <summary>
/// One compact authored map cell: the lowest four bits are the tile type, the next four its tileset, and the five above them
/// the wall seen behind it. Bits 13 and 14 extend the kind for slopes. Bit 15 is reserved.
/// </summary>
public readonly record struct TileCell2D
{
    public const int MaximumTilesetCount = 16;
    private const byte KindMask = 0x0f;

    /// <param name="backWall">0 for none, else the index of its tileset plus one.</param>
    public TileCell2D(TileKind2D kind, byte tilesetIndex, byte backWall = 0)
    {
        if (((byte)kind & ~KindMask) != 0 && !kind.IsSlope())
        {
            Ensure.ThrowOutOfRange(kind, "Unknown extended tile kind.");
        }

        if (tilesetIndex >= MaximumTilesetCount)
        {
            Ensure.ThrowOutOfRange(tilesetIndex, "Tileset index must fit in four bits.");
        }

        if (backWall > MaximumTilesetCount)
        {
            Ensure.ThrowOutOfRange(backWall, "A back wall must be zero, or a tileset index plus one.");
        }

        Packed = (ushort)((((byte)kind & ~KindMask) << 9) | (backWall << 8) | (tilesetIndex << 4) | ((byte)kind & KindMask));
    }

    public TileCell2D(ushort packed)
    {
        Packed = packed;
        if (BackWall > MaximumTilesetCount || (packed >> 13 != 0 && !Kind.IsSlope()))
        {
            Ensure.ThrowOutOfRange(packed, "A packed cell has an unknown back wall, or spare bits that are not zero.");
        }
    }

    public ushort Packed { get; }
    public TileKind2D Kind => (TileKind2D)((Packed & KindMask) | ((Packed >> 9) & 0x70));
    public byte TilesetIndex => (byte)((Packed >> 4) & 0x0f);
    /// <summary>0 for none, else the index of its tileset plus one.</summary>
    public byte BackWall => (byte)((Packed >> 8) & 0x1f);
    public bool HasBackWall => BackWall != 0;
}
