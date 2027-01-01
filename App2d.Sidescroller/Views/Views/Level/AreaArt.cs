using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.WorldGeneration;

namespace App2d.Views.Level;

/// <summary>Non-colliding scenery. Each root belongs to its ground chunk and disappears with that tile.</summary>
internal sealed class AreaArt(List<WorldObject2D> walls, Vector2f root)
{
    public static void Decorate(List<WorldObject2D> walls, TerrainChunk map, WorldPlan plan)
    {
        var left = map.Chunk.X * map.ChunkSize;
        var bottom = map.Chunk.Y * map.ChunkSize;
        var zone = plan.Zones.FirstOrDefault(z => left >= z.Left && left < z.Left + z.Width);
        if (zone is null) return;
        for (var y = bottom; y < Math.Min(bottom + map.ChunkSize, map.Height - 1); y++)
        for (var x = left; x < Math.Min(left + map.ChunkSize, map.Width); x++)
        {
            var kind = map.GetTileKind(x, y);
            if (!kind.IsSolid() || kind.IsSlope() || kind.IsSpikes() ||
                map.GetTileKind(x, y + 1) != TileKind2D.Empty || map.GetBackWall(x, y + 1) != 0) continue;
            var id = map.TilesetIds[map.GetTilesetIndex(x, y)];
            if (AreaPalette.For(id) is null) continue;
            var offset = x - zone.Left - zone.Width / 2;
            var seed = GrassPlacement.Seed(x - zone.Left, y);
            var art = new AreaArt(walls, map.Origin + new Vector2f(x + .5f, y + 1) * map.TileSize);
            if (y + 1 == zone.Plateau)
            {
                if (zone.Entrance != null && Math.Abs(offset) <= 4)
                {
                    if (offset == 0) art.Arch();
                    continue;
                }
                if (id == "area-town" && offset % 16 == 0 && Math.Abs(offset) <= (zone.Width >= 192 ? 48 : 16))
                {
                    art.House(seed, offset == 0);
                    continue;
                }
                if (id == "area-brute-camp" && offset % 12 == 0 && Math.Abs(offset) <= 12)
                {
                    art.Tent();
                    continue;
                }
            }
            art.Scatter(id, offset, seed);
        }
    }

    private void Box(float x, float y, float w, float h, string color) =>
        walls.Add(new WorldObject2D(AxisAlignedRectangle2D.FromSize(new Vector2f(w, h)), Ink(color))
            { Position = root + new Vector2f(x, y + h / 2) });

    private void Peak(float x, float y, float w, float h, string color, float lean = 0) =>
        walls.Add(new WorldObject2D(ConvexPolygon2D.Create([new(-w / 2, 0), new(w / 2, 0), new(lean, h)]), Ink(color))
            { Position = root + new Vector2f(x, y) });

    private void Oval(float x, float y, float w, float h, string color) =>
        walls.Add(new WorldObject2D(Ellipse2D.Create(new(w / 2, h / 2)), Ink(color))
            { Position = root + new Vector2f(x, y) });

    private static SolidColorShader Ink(string color) => new(ColorExtensions.FromHexRgb(color));

    private void Scatter(string id, int x, int seed)
    {
        var h = 65 + seed % 66;
        switch (id)
        {
            case "area-town" when x % 8 == 4 || x % 8 == -4:
                Box(0, 0, 7, 102, "#634238");
                Box(0, 88, 26, 32, "#493943");
                Box(0, 92, 18, 23, "#ffda80");
                Peak(0, 120, 39, 17, "#4f4241");
                break;
            case "area-forest" when seed % 3 == 0:
            case "area-snow" when seed % 7 == 0:
                var snow = id == "area-snow";
                Box(0, -7, 15, h, "#5c4339");
                for (var i = 0; i < 3; i++)
                {
                    var w = h * (1.2f - .22f * i);
                    var y = h * (.42f + .34f * i);
                    Peak(0, y, w, h * .87f, snow ? "#396176" : i == 0 ? "#26584a" : "#367555");
                    Peak(0, y + h * .29f, w * .67f, h * .58f, snow ? "#effbff" : "#538c58");
                }
                break;
            case "area-swamp" when seed % 3 == 0:
                for (var i = -2; i <= 2; i++)
                {
                    var top = h / 2 + i * 8;
                    Peak(i * 7, -3, 10, top, "#526234", i * 6);
                    if (i % 2 == 0) Oval(i * 13, top, 8, 19, "#834a31");
                }
                break;
            case "area-desert" when seed % 5 == 0:
                Box(0, 0, 16, h, "#4c8468");
                Oval(0, h, 16, 16, "#4c8468");
                Box(-5, 3, 3, h - 4, "#8bb365");
                foreach (var sign in new[] { -1, 1 })
                {
                    Box(13 * sign, h / 3, 28, 11, "#4c8468");
                    Box(24 * sign, h / 3, 11, 35 + 10 * sign, "#4c8468");
                }
                Oval(0, h + 9, 13, 9, "#e4574c");
                break;
            case "area-mountain" when seed % 4 == 0:
            case "area-snow" when seed % 5 == 0:
                var ice = id == "area-snow";
                Peak(0, -3, 61, h, ice ? "#65b9dc" : "#586479", 9);
                Peak(19, -3, 26, h, ice ? "#dbfaff" : "#868fa0", -10);
                Peak(-25, -3, 49, h * .55f, ice ? "#a6e1f4" : "#727f90", -12);
                break;
            case "area-graveyard" when x % 3 == 0:
                if (seed % 2 == 0)
                {
                    Box(0, 0, 13, h * .7f, "#484453");
                    Box(0, h * .45f, 50, 12, "#484453");
                }
                else
                {
                    Oval(0, 37, 39, 44, "#797784");
                    Box(0, 0, 39, 38, "#797784");
                    for (var i = 0; i < 3; i++) Box(0, 20 + i * 7, 22 - i * 3, 3, "#514e5e");
                }
                Box(0, 0, 57, 10, "#535263");
                break;
            case "area-orc-city" when x % 8 == 0:
                for (var i = -2; i <= 2; i++)
                {
                    var top = h - Math.Abs(i) * 13;
                    Box(i * 24, 0, 22, top, "#523737");
                    Peak(i * 24, top, 22, 33, "#a67b55");
                }
                Box(0, 0, 6, 194, "#38292f");
                Box(24, 137, 49, 51, "#a12e32");
                Peak(24, 144, 32, 38, "#eac884");
                break;
            case "area-brute-camp" when x % 12 is 6 or -6:
                Box(0, 0, 54, 11, "#57382c");
                Peak(0, 9, 43, 57, "#f47536", 7);
                Peak(0, 9, 26, 37, "#ffda71", -4);
                break;
            case "area-plains" when seed % 4 == 0:
            case "area-forest" when seed % 4 == 0:
                Oval(0, 10, 67, 32, "#4e8446");
                Oval(13, 20, 43, 35, "#70a448");
                for (var i = 0; i < 3; i++)
                    Oval(i * 17 - 15, 19 + (seed >> (i * 4) & 15), 8, 8, "#ffda76");
                break;
        }
    }

    private void House(int seed, bool hall)
    {
        var h = hall ? 153 : 101 + seed % 23;
        var roof = hall ? "#38576a" : seed % 2 == 0 ? "#994c39" : "#924535";
        Box(65, 0, 28, h + 62, "#76605b");
        Box(65, h + 58, 37, 12, "#534143");
        Box(0, -2, 202, h + 2, "#edc68f");
        foreach (var x in new[] { -94, -28, 28, 94 }) Box(x, 0, 11, h, "#704735");
        Box(0, 0, 202, 16, "#8b7364");
        Box(0, 0, 45, 78, "#664039");
        Oval(14, 36, 6, 6, "#ffd274");
        foreach (var x in new[] { -61, 61 })
        {
            Box(x, 34, 43, 49, "#624437");
            Box(x, 39, 33, 39, "#ffe090");
            Box(x, 39, 4, 39, "#875744");
            Box(x, 56, 33, 4, "#875744");
        }
        Box(0, h - 10, 227, 14, "#553c37");
        Peak(0, h, 254, 93, roof);
        Peak(0, h, 152, 61, "#e0b57f");
        Oval(0, h + 20, 26, 26, "#624437");
        Oval(0, h + 20, 17, 17, "#ffdc82");
    }

    private void Tent()
    {
        Peak(0, 0, 210, 139, "#914533");
        Peak(-22, 0, 166, 139, "#d18b53", 22);
        Peak(-22, 0, 83, 107, "#492d30", 9);
        Box(0, 138, 9, 34, "#583831");
    }

    private void Arch()
    {
        Oval(0, 104, 165, 151, "#535163");
        Oval(0, 104, 102, 97, "#25202e");
        Box(0, 0, 102, 106, "#25202e");
        for (var i = 0; i < 4; i++)
        foreach (var x in new[] { -65, 65 })
            Box(x, i * 29, 39, 27, i % 2 == 0 ? "#827c7e" : "#9b9290");
        Box(0, 146, 27, 40, "#b3a185");
        Oval(0, 166, 13, 16, "#ffcf79");
        for (var i = -2; i <= 2; i++) Box(i * 18, 0, 5, 132 - i * i * 3, "#645359");
        Box(0, 53, 100, 7, "#645359");
    }
}
