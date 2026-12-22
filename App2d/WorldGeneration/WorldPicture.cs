using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Levels;
using System.Collections.Immutable;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace App2d.WorldGeneration;

/// <summary>
/// A picture of a whole world with a pixel for each tile, cut into <see cref="Rows"/> stretches that lie below each other. It
/// needs only a map and its things, so it can be drawn again after a change by hand.
/// </summary>
internal static class WorldPicture
{
    public const int Rows = 3;

    /// <summary>Nothing else in the picture is red.</summary>
    public static readonly Color LostFloor = Color.FromArgb(255, 0, 0);

    private static readonly Color Sky = Color.FromArgb(170, 208, 236), Cave = Color.FromArgb(56, 50, 60), Plank = Color.FromArgb(240, 164, 62), Ladder = Color.FromArgb(255, 238, 88), Spikes = Color.White;
    private static readonly Color Trunk = Color.FromArgb(122, 88, 60), Leaves = Color.FromArgb(82, 142, 70);
    private static readonly Color Outline = Color.Black, Start = Color.Lime, SavePoint = Color.Cyan, Enemy = Color.Magenta, Mount = Color.White;
    private static readonly Color OtherRock = Color.FromArgb(140, 134, 128);

    /// <summary>About the colours of the tile art.</summary>
    private static readonly ImmutableDictionary<string, Color> Rock = new Dictionary<string, Color>
    {
        ["ink-prehistoric-ground"] = Color.FromArgb(138, 79, 44),
        ["ink-prehistoric-wall"] = Color.FromArgb(156, 127, 86),
        ["ink-medieval-ground"] = Color.FromArgb(125, 83, 52),
        ["ink-medieval-wall"] = Color.FromArgb(143, 137, 124),
        ["ink-wasteland-ground"] = Color.FromArgb(110, 92, 78),
        ["ink-wasteland-wall"] = Color.FromArgb(156, 152, 143),
    }.ToImmutableDictionary(StringComparer.Ordinal);

    public static void Save(string path, IChunkedTileMap2D map, IReadOnlyList<PlacedThing> things, IEnumerable<FloorSpan> lost)
    {
        Ensure.NotNull(map);
        Ensure.NotNull(things);
        Ensure.NotNull(lost);
        var canvas = new Canvas(map);
        DrawTiles(canvas, map);
        DrawTrees(canvas, map, things);
        foreach (var thing in things.Where(thing => thing.Enabled))
        {
            DrawThing(canvas, map, thing);
        }

        foreach (var floor in lost)
        {
            canvas.Fill(floor.X, floor.Y - 1, floor.X + floor.Length - 1, floor.Y + 1, LostFloor);
        }

        canvas.Save(path);
    }

    /// <summary>The tile at a spot of the picture. Both parts of the spot go from 0 to 1, from the top left.</summary>
    public static Vector2i TileAt(float u, float v, int mapWidth, int mapHeight)
    {
        var columns = ColumnsPerRow(mapWidth);
        var (x, y) = (Math.Clamp((int)(u * columns), 0, columns - 1), Math.Clamp((int)(v * Rows * mapHeight), 0, (Rows * mapHeight) - 1));
        return new(Math.Min((y / mapHeight * columns) + x, mapWidth - 1), mapHeight - 1 - (y % mapHeight));
    }

    private static int ColumnsPerRow(int mapWidth) => (Ensure.Positive(mapWidth) + Rows - 1) / Rows;

    private static void DrawTiles(Canvas canvas, IChunkedTileMap2D map)
    {
        Color[] rock = [.. map.TilesetIds.Select(id => Rock.GetValueOrDefault(id, OtherRock))];
        int[] highest = [.. Enumerable.Range(0, map.Width).Select(x => Enumerable.Range(0, map.Height).LastOrDefault(y => map.IsSolid(x, y), -1))];
        for (var x = 0; x < map.Width; x++)
        {
            // What has rock above it is a cave, but the post of a bridge is no roof.
            var roof = Math.Min(highest[x], Math.Min(highest[Math.Max(0, x - 1)], highest[Math.Min(map.Width - 1, x + 1)]));
            for (var y = 0; y < map.Height; y++)
            {
                var kind = map.GetTileKind(x, y);
                canvas.Fill(x, y, x, y, kind.IsSolid() ? rock[map.GetTilesetIndex(x, y)] : kind.IsOneWay() ? Plank : kind.IsLadder() ? Ladder : kind.IsSpikes() ? Spikes : y < roof ? Cave : Sky);
            }
        }
    }

    /// <summary>Trees stand behind the tiles, and the tops of their branches are planks.</summary>
    private static void DrawTrees(Canvas canvas, IChunkedTileMap2D map, IReadOnlyList<PlacedThing> things)
    {
        foreach (var tree in ThingTypes.ToGiantTrees(things))
        {
            var (trunk, radius) = (tree.TrunkBounds, tree.Settings.FoliageRadius.Max);
            var crown = MathF.Max(tree.Settings.TrunkWidth, 1.7f * radius);
            FillLeaves(new(tree.Root.X, trunk.Top), new(1.4f * crown, crown));
            foreach (var branch in tree.Branches)
            {
                FillLeaves(new(branch.Side < 0 ? branch.Bounds.Left : branch.Bounds.Right, branch.Bounds.Top), new(radius, 0.7f * radius));
            }

            var (bottomLeft, topRight) = (TileOf(map, trunk.Min), TileOf(map, trunk.Max));
            canvas.FillWhere(bottomLeft.X, bottomLeft.Y, topRight.X, topRight.Y, Trunk, IsBehind);
            foreach (var branch in tree.Branches)
            {
                var (left, right) = (TileOf(map, branch.Bounds.Min), TileOf(map, branch.Bounds.Max));
                canvas.FillWhere(left.X, left.Y, right.X, left.Y, Plank, IsBehind);
            }
        }

        bool IsBehind(int x, int y) => map.GetTileKind(x, y) == TileKind2D.Empty;

        void FillLeaves(Vector2f middle, Vector2f radii)
        {
            var (min, max) = (TileOf(map, middle - radii), TileOf(map, middle + radii));
            canvas.FillWhere(min.X, min.Y, max.X, max.Y, Leaves, (x, y) => IsBehind(x, y) && ((map.Origin + (new Vector2f(x + 0.5f, y + 0.5f) * map.TileSize) - middle) / radii).LengthSquared() <= 1f);
        }
    }

    private static void DrawThing(Canvas canvas, IChunkedTileMap2D map, PlacedThing thing)
    {
        var type = ThingTypes.Require(thing.TypeKey);
        var tile = TileOf(map, new(thing.X, thing.Y));
        if (type == ThingTypes.PlayerSpawn)
        {
            DrawMark(4, 4, Start);
        }
        else if (type == ThingTypes.SavePoint)
        {
            DrawMark(2, 4, SavePoint);
        }
        else if (type.Enemy is not null)
        {
            canvas.Fill(tile.X - 1, tile.Y - 1, tile.X + 1, tile.Y + 1, Enemy);
        }
        else if (type.Mount is not null)
        {
            DrawMark(3, 2, Mount);
        }

        void DrawMark(int halfWidth, int halfHeight, Color color)
        {
            canvas.Fill(tile.X - halfWidth, tile.Y - halfHeight, tile.X + halfWidth, tile.Y + halfHeight, Outline);
            canvas.Fill(tile.X - halfWidth + 1, tile.Y - halfHeight + 1, tile.X + halfWidth - 1, tile.Y + halfHeight - 1, color);
        }
    }

    private static Vector2i TileOf(IChunkedTileMap2D map, Vector2f position)
    {
        var tile = (position - map.Origin) / map.TileSize;
        return new((int)MathF.Floor(tile.X), (int)MathF.Floor(tile.Y));
    }

    /// <summary>The pixels, by the tiles they stand for. What is outside the map is left out.</summary>
    private sealed class Canvas(IChunkedTileMap2D map)
    {
        private readonly int _columns = ColumnsPerRow(map.Width);
        private readonly int[] _pixels = new int[ColumnsPerRow(map.Width) * Rows * map.Height];

        public void Fill(int left, int bottom, int right, int top, Color color) => FillWhere(left, bottom, right, top, color, static (_, _) => true);

        public void FillWhere(int left, int bottom, int right, int top, Color color, Func<int, int, bool> isPart)
        {
            var value = color.ToArgb();
            for (var y = Math.Max(0, bottom); y <= Math.Min(map.Height - 1, top); y++)
            {
                for (var x = Math.Max(0, left); x <= Math.Min(map.Width - 1, right); x++)
                {
                    if (isPart(x, y))
                    {
                        var (row, column) = Math.DivRem(x, _columns);
                        _pixels[(((row * map.Height) + map.Height - 1 - y) * _columns) + column] = value;
                    }
                }
            }
        }

        public void Save(string path)
        {
            using var picture = new Bitmap(_columns, Rows * map.Height, PixelFormat.Format32bppArgb);
            var bits = picture.LockBits(new(Point.Empty, picture.Size), ImageLockMode.WriteOnly, picture.PixelFormat);
            Marshal.Copy(_pixels, 0, bits.Scan0, _pixels.Length);
            picture.UnlockBits(bits);
            picture.Save(path, ImageFormat.Png);
        }
    }
}
