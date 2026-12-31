using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;

namespace App2d.Core.Tiles;

/// <summary>Heights above the base at the two ends of a chunk's part of a slope.</summary>
public readonly record struct TileSlope2D(float LeftHeight, float RightHeight)
{
    // Find both ends on the live map, before the terrain view takes its one-cell halo snapshot.
    internal static TileSlope2D? FromRun(IChunkedTileMap2D map, TileKind2D kind, int x, int y, int width)
    {
        if (!kind.IsSlope()) return null;

        var start = RunEnd(map, x, y, -1);
        var end = RunEnd(map, x + width - 1, y, 1) + 1;
        return new(Height(x), Height(x + width));

        float Height(int column) =>
            map.TileSize * (kind == TileKind2D.SlopeUp ? column - start : end - column) / (end - start);
    }

    /// <summary>Last column of the same ramp in either direction, or the column itself for a non-slope.</summary>
    internal static int RunEnd(IChunkedTileMap2D map, int x, int y, int step)
    {
        var kind = map.GetTileKind(x, y);
        if (!kind.IsSlope()) return x;
        while (x + step >= 0 && x + step < map.Width && map.GetTileKind(x + step, y) == kind) x += step;
        return x;
    }

    /// <summary>Local to the cell rectangle's center. An interior chunk cuts the triangle into a trapezoid.</summary>
    public ConvexPolygon2D Shape(Vector2f size)
    {
        var half = size / 2f;
        var a = -half;
        var b = new Vector2f(half.X, -half.Y);
        var c = b + new Vector2f(0, RightHeight);
        var d = a + new Vector2f(0, LeftHeight);
        return LeftHeight == 0 ? ConvexPolygon2D.Create([a, b, c])
            : RightHeight == 0 ? ConvexPolygon2D.Create([a, b, d])
            : ConvexPolygon2D.Create([a, b, c, d]);
    }

    /// <summary>The uphill corner of an upright body touches first.</summary>
    public float FloorY(Rect2f bounds, Rect2f body)
    {
        var x = LeftHeight < RightHeight ? body.Right : body.Left;
        var t = Math.Clamp((x - bounds.Left) / bounds.Width, 0f, 1f);
        return bounds.Bottom + float.Lerp(LeftHeight, RightHeight, t);
    }
}
