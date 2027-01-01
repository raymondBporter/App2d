using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.WorldGeneration;
using System.Collections.Immutable;

namespace App2d.Views.Level;

/// <summary>
/// Non-colliding dark-ink-outlined scenery anchored to ground chunks: Big City castles &amp; townhouses,
/// rustic mud/thatched huts, tall timber stilt buildings, dungeon portal arches, and stylized biome props.
/// </summary>
internal sealed class AreaArt
{
    private const float InkW = 2.2f;
    private const float ThinInkW = 1.4f;

    private static readonly Color4b Ink = AreaPalette.Ink;
    private static readonly Color4b WindowGlow = ColorExtensions.FromHexRgb("#ffe28a");
    private static readonly Color4b WindowBright = ColorExtensions.FromHexRgb("#fff5c8");
    private static readonly Color4b WoodMid = ColorExtensions.FromHexRgb("#8b5a3c");
    private static readonly Color4b WoodDark = ColorExtensions.FromHexRgb("#5c3a27");
    private static readonly Color4b WoodLight = ColorExtensions.FromHexRgb("#b67d53");
    private static readonly Color4b BannerRed = ColorExtensions.FromHexRgb("#b83539");
    private static readonly Color4b BannerGold = ColorExtensions.FromHexRgb("#f0c45d");
    private static readonly Color4b BannerBlue = ColorExtensions.FromHexRgb("#356199");

    private readonly List<RenderGraphic> _items;
    private readonly Vector2f _root;
    private float _layer;

    private AreaArt(List<RenderGraphic> items, Vector2f root, float startLayer)
    {
        _items = items;
        _root = root;
        _layer = startLayer;
    }

    public static GraphicVisual2D? Decorate(TerrainChunk map, WorldPlan plan)
    {
        var items = new List<RenderGraphic>(128);
        var left = map.Chunk.X * map.ChunkSize;
        var bottom = map.Chunk.Y * map.ChunkSize;
        var chunkMin = map.Origin + new Vector2f(left, bottom) * map.TileSize;
        var zone = plan.Zones.FirstOrDefault(z => left >= z.Left && left < z.Left + z.Width);
        if (zone is null) return null;

        var townStyle = ResolveTownStyle(plan, zone);
        var propOrder = 0;

        for (var y = bottom; y < Math.Min(bottom + map.ChunkSize, map.Height - 1); y++)
        for (var x = left; x < Math.Min(left + map.ChunkSize, map.Width); x++)
        {
            var kind = map.GetTileKind(x, y);
            if (!kind.IsSolid() || kind.IsSlope() || kind.IsSpikes()) continue;
            var above = map.GetTileKind(x, y + 1);
            if (above != TileKind2D.Empty) continue;
            var id = map.TilesetIds[map.GetTilesetIndex(x, y)];
            if (AreaPalette.For(id) is null) continue;

            var hasBackWall = map.GetBackWall(x, y + 1) != 0;
            var offset = x - zone.Left - zone.Width / 2;
            var seed = GrassPlacement.Seed(x - zone.Left, y);
            var localRoot = new Vector2f(x - left + 0.5f, y - bottom + 1f) * map.TileSize;
            var art = new AreaArt(items, localRoot, 48f - (propOrder++ % 40) * 0.8f);

            // Context-aware dressing for real walkable castle cities, shops, stilt towns, and sewers!
            if (id == "area-town" && zone.Plateau is { } plateau)
            {
                art.DecorateWalkableTown(map, x, y, offset, seed, plateau, hasBackWall, townStyle);
                continue;
            }

            if (id == "area-graveyard" && hasBackWall)
            {
                if (Math.Abs(x) % 6 == 2 && CountHeadroom(map, x, y + 1, 5) >= 4)
                {
                    art.SewerTorch();
                }
                continue;
            }

            if (hasBackWall) continue;

            if (y + 1 == zone.Plateau)
            {
                if (zone.Entrance != null && Math.Abs(offset) <= 5)
                {
                    if (offset == 0) art.DungeonArch();
                    continue;
                }

                if (id == "area-brute-camp" && Math.Abs(offset) == 14)
                {
                    art.WarTent(seed);
                    continue;
                }

                // Standalone stilt watch-huts in swamp, jungle & forest clearings for vertical silhouette variety.
                if (id is "area-swamp" or "area-forest" or "area-jungle" && Math.Abs(offset) == 22 && zone.Entrance is null)
                {
                    art.StiltBuilding(seed, tall: id is "area-swamp" or "area-jungle", mossy: id is "area-swamp" or "area-jungle");
                    continue;
                }
            }

            // Blend prop style across zone boundaries too so props transition naturally.
            var styleId = AreaPalette.StyleIdAt(plan, x, y, id);
            art.Scatter(styleId, offset, seed);
        }

        if (items.Count == 0) return null;
        return new GraphicVisual2D(RenderGraphic.Group([.. items]))
        {
            Transform = Similarity2D.FromTranslation(chunkMin)
        };
    }

    private enum TownStyle { FrontierVillage, BigCity, StiltVillage, DesertTown, AlpineKeep }

    private static TownStyle ResolveTownStyle(WorldPlan plan, ZonePlan zone)
    {
        if (zone.Recipe != "town") return TownStyle.FrontierVillage;
        if (zone.Width >= 160) return TownStyle.BigCity;
        var prev = zone.Index > 0 ? plan.Zones[zone.Index - 1].Recipe : "";
        var next = zone.Index + 1 < plan.Zones.Length ? plan.Zones[zone.Index + 1].Recipe : "";
        if (prev == "swamp" || next == "swamp") return TownStyle.StiltVillage;
        if (prev == "desert" || next == "desert") return TownStyle.DesertTown;
        if (prev is "mountain" or "snow" || next is "mountain" or "snow") return TownStyle.AlpineKeep;
        return TownStyle.FrontierVillage;
    }

    private void DecorateWalkableTown(
        TerrainChunk map, int x, int y, int offset, int seed, int plateau, bool hasBackWall, TownStyle style)
    {
        // Keep the Save Point shrine at offset == -8 completely clear.
        if (Math.Abs(offset + 8) <= 2 && Math.Abs((y + 1) - plateau) <= 2) return;

        var headroom = CountHeadroom(map, x, y + 1, 8);
        if (headroom < 3) return;

        // 1. SUBTERRANEAN SEWER DRESSING (below the hidden basement cellar, back-walled)
        if (hasBackWall && y < plateau - 13)
        {
            if (Math.Abs(x) % 9 == 4 && headroom >= 4)
            {
                SewerTorch();
            }
            else if (Math.Abs(x) % 11 == 2 && headroom >= 4)
            {
                SewerGrate(seed);
            }
            else if (Math.Abs(x) % 7 == 0 && headroom >= 4)
            {
                SewerBarrelCluster(seed);
            }
            return;
        }

        // 1b. QUIET CELLAR BASEMENT (between castle street and deep sewer drop)
        if (hasBackWall && y < plateau - 2)
        {
            if (Math.Abs(x) % 3 == 0 && headroom >= 3)
            {
                SewerBarrelCluster(seed);
            }
            return;
        }

        // 2. CASTLE INTERIOR HALLS & SHOP ROOMS (above street level, back-walled)
        if (hasBackWall && y >= plateau - 2)
        {
            var isFloorWide = map.IsSolid(x - 1, y) && map.IsSolid(x + 1, y) &&
                map.GetTileKind(x - 1, y + 1) == TileKind2D.Empty && map.GetTileKind(x + 1, y + 1) == TileKind2D.Empty;
            if (!isFloorWide) return;

            var slot = ((x % 9) + 9) % 9;
            if (slot == 2 && headroom >= 5)
            {
                // Walkable indoor shop counter & shelves (NPC store ready!)
                ShopCounter(seed);
            }
            else if (slot == 6 && headroom >= 6)
            {
                // Grand hall arched window + flanking royal banner!
                ArchedWindow(0f, 52f, 24f, 42f, lit: true);
                if ((seed & 1) == 0 && map.GetTileKind(x + 1, y + 2) == TileKind2D.Empty)
                    Banner(32f, 126f, 16f, 48f, BannerRed, BannerGold);
            }
            else if (slot == 6 && headroom >= 4)
            {
                ArchedWindow(0f, 42f, 20f, 32f, lit: true);
            }
            return;
        }

        // 3. OPEN-SKY CASTLE STREETS, RAMPARTS, MARKET PLAZAS, SUBURBS & RURAL VILLAGES
        if (hasBackWall) return;
        var flatSpan = map.IsSolid(x - 2, y) && map.IsSolid(x + 2, y) &&
            map.GetTileKind(x - 1, y + 1) == TileKind2D.Empty && map.GetTileKind(x + 1, y + 1) == TileKind2D.Empty;

        // High castle ramparts & battlements (Level 2 & Level 3 rooftops!)
        if (y >= plateau + 11)
        {
            if (Math.Abs(x) % 10 == 5 && headroom >= 5)
            {
                CastleFlagpole(seed, style == TownStyle.BigCity);
            }
            else if (Math.Abs(x) % 10 == 0 && headroom >= 4)
            {
                CastleBrazier();
            }
            return;
        }

        // Cozy Rural Mud/Thatched Huts (or Desert Adobe Huts) on open-sky ground in Rural Villages & Town Suburbs!
        var isGroundStreet = Math.Abs((y + 1) - plateau) <= 1;
        var clearForHut = isGroundStreet && headroom >= 6 &&
            HasOpenSkySpan(map, x - 3, x + 3, y, minSky: 6) &&
            Math.Abs(offset + 8) >= 6;
        var inRuralOrSuburb = style is TownStyle.FrontierVillage or TownStyle.DesertTown or TownStyle.AlpineKeep ||
            (style == TownStyle.BigCity && Math.Abs(offset) >= 50);
        if (clearForHut && inRuralOrSuburb && Math.Abs(offset) % 14 == 6)
        {
            if (style == TownStyle.DesertTown)
                AdobeHut(seed);
            else
                MudHut(seed, snowCap: style == TownStyle.AlpineKeep && y > 180);
            return;
        }

        // Mid-tier terraces & ground-level market plazas
        if (flatSpan && headroom >= 5 && Math.Abs(x) % 14 == 6)
        {
            MarketStall(seed, style == TownStyle.BigCity);
            return;
        }

        if (Math.Abs(x) % 11 == 3 && headroom >= 4)
        {
            StreetLamp(ornate: style == TownStyle.BigCity);
            return;
        }

        if (flatSpan && headroom >= 4 && Math.Abs(x) % 13 == 9)
        {
            SewerBarrelCluster(seed);
        }
    }

    private static bool HasOpenSkySpan(TerrainChunk map, int fromX, int toX, int floorY, int minSky)
    {
        for (var cx = fromX; cx <= toX; cx++)
        {
            if (!map.IsSolid(cx, floorY) || map.GetBackWall(cx, floorY + 1) != 0) return false;
            if (CountHeadroom(map, cx, floorY + 1, minSky) < minSky) return false;
        }
        return true;
    }

    private static int CountHeadroom(TerrainChunk map, int x, int startY, int max)
    {
        var count = 0;
        for (var dy = 0; dy < max && startY + dy < map.Height; dy++)
        {
            var k = map.GetTileKind(x, startY + dy);
            if (k.IsSolid() || k.IsOneWay() || k.IsLadder()) break;
            count++;
        }
        return count;
    }

    private void ShopCounter(int seed)
    {
        var cloth = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#a93d37" : "#3a668c");
        var trim = BannerGold;
        // Back wall shelf with jars & potions
        Box(0f, 54f, 66f, 6f, WoodDark, ThinInkW);
        Box(-20f, 60f, 10f, 14f, "#5aa879", ThinInkW);
        Box(-6f, 60f, 9f, 12f, "#d95b52", ThinInkW);
        Box(12f, 60f, 12f, 16f, "#6ea3d4", ThinInkW);
        // Warm hanging shop lamp
        Line(0f, 98f, 0f, 84f, Ink, 2f);
        Box(0f, 70f, 14f, 14f, "#433845", ThinInkW);
        Box(0f, 72f, 9f, 10f, WindowGlow, 0f);
        Oval(0f, 77f, 38f, 38f, new Color4b(255, 224, 130, 44), 0f);
        // Timber merchant counter
        Box(0f, 0f, 78f, 32f, WoodMid);
        Box(0f, 26f, 84f, 7f, WoodLight);
        Box(0f, 6f, 64f, 18f, cloth, ThinInkW);
        Box(0f, 20f, 64f, 4f, trim, 0f);
    }

    private void MarketStall(int seed, bool royal)
    {
        var stripeA = ColorExtensions.FromHexRgb(royal ? "#b5363c" : (seed % 2 == 0 ? "#9e4d37" : "#3c7260"));
        var stripeB = ColorExtensions.FromHexRgb("#f0dec0");
        // Timber awning posts
        Box(-44f, 0f, 7f, 74f, WoodDark, ThinInkW);
        Box(44f, 0f, 7f, 74f, WoodDark, ThinInkW);
        // Counter & crates
        Box(0f, 0f, 84f, 28f, WoodMid);
        Box(0f, 23f, 90f, 6f, WoodLight);
        Box(-22f, 29f, 18f, 14f, "#c98b49", ThinInkW);
        Oval(16f, 35f, 16f, 12f, "#d95b48", ThinInkW);
        Oval(28f, 34f, 14f, 11f, "#7ab04c", ThinInkW);
        // Striped sloped canopy awning
        for (var i = -2; i <= 2; i++)
        {
            var c = (i & 1) == 0 ? stripeA : stripeB;
            Poly([new(i * 19f - 9.5f, 66f), new(i * 19f + 9.5f, 66f), new(i * 19f + 8f, 84f), new(i * 19f - 8f, 84f)], c, ThinInkW);
        }
    }

    private void CastleFlagpole(int seed, bool royal)
    {
        var flagColor = royal ? BannerRed : (seed % 2 == 0 ? BannerBlue : BannerRed);
        Box(0f, 0f, 14f, 12f, "#706d7c");
        Line(0f, 12f, 0f, 112f, Ink, 4f);
        Oval(0f, 114f, 9f, 9f, BannerGold, ThinInkW);
        Poly([new(0f, 108f), new(54f, 96f), new(0f, 82f)], flagColor);
        Box(12f, 91f, 12f, 9f, BannerGold, 0f);
    }

    private void CastleBrazier()
    {
        Box(0f, 0f, 24f, 10f, "#4a4654");
        Poly([new(-8f, 10f), new(8f, 10f), new(18f, 32f), new(-18f, 32f)], ColorExtensions.FromHexRgb("#5c5769"));
        Peak(0f, 30f, 28f, 32f, "#f27435", 4f, ThinInkW);
        Peak(0f, 32f, 14f, 20f, WindowGlow, -2f, 0f);
        Oval(0f, 44f, 62f, 52f, new Color4b(255, 192, 92, 46), 0f);
    }

    private void SewerTorch()
    {
        Box(0f, 42f, 10f, 22f, WoodDark, ThinInkW);
        Box(0f, 62f, 16f, 6f, "#54505e", ThinInkW);
        Peak(0f, 66f, 20f, 26f, "#f07735", 3f, ThinInkW);
        Peak(0f, 68f, 10f, 16f, WindowGlow, -2f, 0f);
        Oval(0f, 76f, 72f, 72f, new Color4b(255, 196, 98, 48), 0f);
    }

    private void SewerGrate(int seed)
    {
        // Recessed circular iron drainage pipe opening in the sewer brick wall + moss trickle!
        var iron = ColorExtensions.FromHexRgb("#646d68");
        Oval(0f, 50f, 44f, 44f, "#4e5652");
        Oval(0f, 50f, 32f, 32f, "#181d1c", ThinInkW);
        for (var i = -1; i <= 1; i++) Line(i * 8f, 35f, i * 8f, 65f, iron, 2.6f);
        Line(-14f, 50f, 14f, 50f, iron, 2.6f);
        // Subtle damp moss trickle below the grate
        var moss = ColorExtensions.FromHexRgb("#496846");
        Poly([new(-9f, 30f), new(9f, 30f), new(4f, 2f), new(-5f, 2f)], moss, 0f);
        if ((seed & 1) == 0)
            Oval(0f, 4f, 28f, 8f, "#395d54", ThinInkW);
    }

    private void SewerBarrelCluster(int seed)
    {
        var band = ColorExtensions.FromHexRgb("#4c4854");
        Box(-12f, 0f, 22f, 26f, WoodMid);
        Line(-22f, 7f, -2f, 7f, band, 2.4f);
        Line(-22f, 19f, -2f, 19f, band, 2.4f);
        if ((seed & 1) == 0)
        {
            Box(12f, 0f, 20f, 20f, "#a97748");
            Line(3f, 2f, 21f, 18f, WoodDark, 2f);
        }
    }

    // --- Primitive helpers (each call nudges _layer slightly forward so painter's order stays exact) ---

    private float NextLayer()
    {
        var l = _layer;
        _layer -= 0.008f;
        return l;
    }

    private void Box(float x, float y, float w, float h, string hex, float outline = InkW) =>
        Box(x, y, w, h, ColorExtensions.FromHexRgb(hex), outline);

    private void Box(float x, float y, float w, float h, Color4b fill, float outline = InkW)
    {
        var mat = outline > 0f ? RenderMaterial2D.FromColors(fill, Ink, outline) : RenderMaterial2D.FromColors(fill);
        _items.Add(RenderGraphic.Shape(AxisAlignedRectangle2D.FromSize(new Vector2f(w, h)), mat, NextLayer())
            .Transformed(Similarity2D.FromTranslation(_root + new Vector2f(x, y + h * 0.5f))));
    }

    private void Peak(float x, float y, float w, float h, string hex, float lean = 0f, float outline = InkW) =>
        Peak(x, y, w, h, ColorExtensions.FromHexRgb(hex), lean, outline);

    private void Peak(float x, float y, float w, float h, Color4b fill, float lean = 0f, float outline = InkW)
    {
        var mat = outline > 0f ? RenderMaterial2D.FromColors(fill, Ink, outline) : RenderMaterial2D.FromColors(fill);
        _items.Add(RenderGraphic.Shape(
                ConvexPolygon2D.Create([new(-w * 0.5f, 0f), new(w * 0.5f, 0f), new(lean, h)]), mat, NextLayer())
            .Transformed(Similarity2D.FromTranslation(_root + new Vector2f(x, y))));
    }

    private void Poly(ReadOnlySpan<Vector2f> pts, Color4b fill, float outline = InkW)
    {
        var mat = outline > 0f ? RenderMaterial2D.FromColors(fill, Ink, outline) : RenderMaterial2D.FromColors(fill);
        _items.Add(RenderGraphic.Shape(ConvexPolygon2D.Create([.. pts]), mat, NextLayer())
            .Transformed(Similarity2D.FromTranslation(_root)));
    }

    private void Oval(float x, float y, float w, float h, string hex, float outline = InkW) =>
        Oval(x, y, w, h, ColorExtensions.FromHexRgb(hex), outline);

    private void Oval(float x, float y, float w, float h, Color4b fill, float outline = InkW)
    {
        var mat = outline > 0f ? RenderMaterial2D.FromColors(fill, Ink, outline) : RenderMaterial2D.FromColors(fill);
        _items.Add(RenderGraphic.Shape(Ellipse2D.Create(new(w * 0.5f, h * 0.5f)), mat, NextLayer())
            .Transformed(Similarity2D.FromTranslation(_root + new Vector2f(x, y))));
    }

    private void Line(float x1, float y1, float x2, float y2, Color4b color, float width = ThinInkW) =>
        _items.Add(RenderGraphic.Path(
            [_root + new Vector2f(x1, y1), _root + new Vector2f(x2, y2)],
            new RenderMaterial2D { DirectFill = color, StrokeWidth = width }, NextLayer()));

    private void ArchedWindow(float x, float y, float w, float h, bool lit = true)
    {
        var frame = ColorExtensions.FromHexRgb("#494454");
        var glass = lit ? WindowGlow : ColorExtensions.FromHexRgb("#2d293a");
        Box(x, y, w + 6f, h * 0.65f, frame, ThinInkW);
        Oval(x, y + h * 0.65f, w + 6f, w + 6f, frame, ThinInkW);
        Box(x, y + 3f, w, h * 0.62f, glass, 0f);
        Oval(x, y + h * 0.65f, w, w, glass, 0f);
        if (lit)
        {
            Box(x - w * 0.18f, y + 6f, w * 0.24f, h * 0.52f, WindowBright, 0f);
        }
        Line(x, y + 2f, x, y + h * 0.65f + w * 0.45f, frame, 2f);
        Line(x - w * 0.5f, y + h * 0.45f, x + w * 0.5f, y + h * 0.45f, frame, 2f);
    }

    private void Battlements(float centerX, float y, float width, int merlons, Color4b stone, Color4b highlight)
    {
        Box(centerX, y - 10f, width + 10f, 12f, stone);
        Box(centerX, y - 1f, width + 8f, 3f, highlight, 0f);
        var step = width / merlons;
        var mw = step * 0.56f;
        for (var i = 0; i < merlons; i++)
        {
            var mx = centerX - width * 0.5f + step * (i + 0.5f);
            Box(mx, y + 2f, mw, 16f, stone);
            Box(mx, y + 14.5f, mw - 2f, 3f, highlight, 0f);
        }
    }

    private void Banner(float x, float topY, float w, float h, Color4b primary, Color4b trim)
    {
        // Pole + hanging forked pennant.
        Box(x, topY - 2f, w + 8f, 5f, WoodDark, ThinInkW);
        Box(x, topY - h * 0.72f, w, h * 0.72f, primary, ThinInkW);
        Poly([new(x - w * 0.5f, topY - h * 0.72f), new(x, topY - h * 0.72f), new(x - w * 0.5f, topY - h)], primary, ThinInkW);
        Poly([new(x, topY - h * 0.72f), new(x + w * 0.5f, topY - h * 0.72f), new(x + w * 0.5f, topY - h)], primary, ThinInkW);
        Box(x, topY - h * 0.56f, w * 0.34f, h * 0.38f, trim, 0f);
    }

    // --- 1. BIG CITY WITH CASTLES ---

    private void CastleCitadel()
    {
        var stone = ColorExtensions.FromHexRgb("#9b98a6");
        var stoneLight = ColorExtensions.FromHexRgb("#bbb8c4");
        var stoneDark = ColorExtensions.FromHexRgb("#737080");
        var roof = ColorExtensions.FromHexRgb("#365373");
        var roofLight = ColorExtensions.FromHexRgb("#4e749c");

        // Rear flanking spire towers rising high behind the curtain wall.
        foreach (var sign in new[] { -1, 1 })
        {
            var tx = sign * 145f;
            Box(tx, -2f, 76f, 290f, stoneDark);
            Box(tx - 18f, 0f, 26f, 286f, stone, 0f);
            Battlements(tx, 286f, 84f, 4, stone, stoneLight);
            Peak(tx, 300f, 94f, 96f, roof);
            Peak(tx - 14f, 302f, 40f, 84f, roofLight, 14f, 0f);
            // Spire finial & small flag.
            Line(tx, 395f, tx, 428f, Ink, 3f);
            Poly([new(tx, 426f), new(tx + 34f, 417f), new(tx, 408f)], BannerRed, ThinInkW);
            ArchedWindow(tx, 195f, 18f, 34f);
            ArchedWindow(tx, 115f, 18f, 34f);
        }

        // Tall central Royal Keep rising above everything.
        Box(0f, -2f, 164f, 345f, stone);
        Box(-44f, 0f, 54f, 340f, stoneLight, 0f);
        Box(56f, 0f, 46f, 340f, stoneDark, 0f);
        // Subtle stone ashlar courses on the keep (kept cleanly clear of the windows).
        Box(-42f, 178f, 34f, 14f, stoneDark, ThinInkW);
        Box(38f, 174f, 30f, 14f, stoneLight, ThinInkW);
        Box(-24f, 302f, 36f, 14f, stoneDark, ThinInkW);
        Box(28f, 294f, 28f, 12f, stoneLight, ThinInkW);
        Battlements(0f, 342f, 174f, 7, stone, stoneLight);
        Peak(0f, 356f, 146f, 108f, roof);
        Peak(-20f, 358f, 64f, 94f, roofLight, 20f, 0f);
        Line(0f, 462f, 0f, 504f, Ink, 3.5f);
        Poly([new(0f, 500f), new(46f, 488f), new(0f, 476f)], BannerGold, ThinInkW);

        // Front curtain wall & grand gatehouse arch.
        Box(0f, -2f, 250f, 152f, stone);
        Box(0f, 0f, 250f, 22f, stoneDark);
        Battlements(0f, 150f, 258f, 9, stone, stoneLight);

        // Vaulted castle gate with portcullis grill.
        Oval(0f, 74f, 94f, 88f, stoneDark);
        Oval(0f, 74f, 70f, 68f, "#262130", ThinInkW);
        Box(0f, 0f, 70f, 76f, "#262130", ThinInkW);
        for (var i = -2; i <= 2; i++) Line(i * 13f, 0f, i * 13f, 102f - MathF.Abs(i) * 5f, ColorExtensions.FromHexRgb("#5b5466"), 3f);
        Line(-34f, 34f, 34f, 34f, ColorExtensions.FromHexRgb("#5b5466"), 3.5f);
        Line(-34f, 68f, 34f, 68f, ColorExtensions.FromHexRgb("#5b5466"), 3.5f);

        // Royal banners & glowing castle windows.
        Banner(-80f, 134f, 22f, 64f, BannerRed, BannerGold);
        Banner(80f, 134f, 22f, 64f, BannerRed, BannerGold);
        ArchedWindow(0f, 232f, 28f, 46f);
        ArchedWindow(-46f, 228f, 18f, 34f);
        ArchedWindow(46f, 228f, 18f, 34f);
    }

    private void CastleTower(int side, int seed, bool snowCap = false)
    {
        var stone = ColorExtensions.FromHexRgb("#918e9c");
        var stoneLight = ColorExtensions.FromHexRgb("#b4b1bf");
        var stoneDark = ColorExtensions.FromHexRgb("#6b6878");
        var roof = snowCap ? ColorExtensions.FromHexRgb("#e9f6ff") : ColorExtensions.FromHexRgb("#3c5a78");
        var roofShade = snowCap ? ColorExtensions.FromHexRgb("#b9d8ea") : ColorExtensions.FromHexRgb("#2d435c");
        var h = 215f + (seed % 36);

        // Slight tapered stone base buttresses.
        Poly([new(-54f, 0f), new(-34f, 0f), new(-34f, 54f)], stoneDark);
        Poly([new(54f, 0f), new(34f, 0f), new(34f, 54f)], stoneDark);

        Box(0f, -2f, 92f, h, stone);
        Box(-24f, 0f, 32f, h - 4f, stoneLight, 0f);
        Box(26f, 0f, 28f, h - 4f, stoneDark, 0f);
        Box(0f, 0f, 96f, 20f, stoneDark);

        // Masonry block accents.
        Box(-18f, 64f, 26f, 14f, stoneDark, ThinInkW);
        Box(16f, 128f, 28f, 14f, stoneLight, ThinInkW);
        Box(-20f, 168f, 24f, 12f, stoneDark, ThinInkW);

        // Heavy wooden arched door.
        Oval(0f, 44f, 38f, 36f, WoodDark);
        Box(0f, 0f, 38f, 46f, WoodMid);
        Line(0f, 0f, 0f, 60f, WoodDark, 2f);
        Oval(10f, 28f, 6f, 6f, BannerGold, ThinInkW);

        ArchedWindow(0f, h - 84f, 20f, 36f);
        Battlements(0f, h - 4f, 104f, 5, stone, stoneLight);

        // Steep roof & banner.
        Peak(0f, h + 10f, 114f, 86f, roof);
        Peak(16f, h + 12f, 50f, 76f, roofShade, -16f, 0f);
        Banner(side < 0 ? -24f : 24f, h - 18f, 18f, 48f, side == 0 ? BannerBlue : BannerRed, BannerGold);
    }

    private void CityTownhouse(int seed, bool tall)
    {
        var stone = ColorExtensions.FromHexRgb("#8f8682");
        var plaster = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#edd4aa" : "#e3c596");
        var plasterShade = ColorExtensions.FromHexRgb("#cfa978");
        var roof = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#9e4938" : "#445c75");
        var roofLight = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#be634d" : "#5e7d9e");
        var h1 = 88f;
        var h2 = tall ? 104f : 78f;
        var w = 154f;

        // Chimney.
        Box(50f, h1 + h2 - 12f, 24f, 72f, "#7c6b69");
        Box(50f, h1 + h2 + 56f, 32f, 10f, "#544749");

        // Ground stone story.
        Box(0f, -2f, w, h1 + 2f, stone);
        Box(0f, 0f, w, 16f, "#6b6362");

        // Overhanging half-timber upper story.
        Box(0f, h1 - 2f, w + 16f, h2 + 4f, plaster);
        Box(w * 0.34f, h1, w * 0.32f, h2, plasterShade, 0f);
        Box(0f, h1 - 6f, w + 22f, 12f, WoodDark);
        foreach (var bx in new[] { -w * 0.46f, -w * 0.16f, w * 0.16f, w * 0.46f })
            Box(bx, h1, 10f, h2, WoodDark, ThinInkW);
        // Diagonal timber bracing.
        Line(-w * 0.46f, h1 + 4f, -w * 0.16f, h1 + h2 - 4f, WoodDark, 5f);
        Line(w * 0.46f, h1 + 4f, w * 0.16f, h1 + h2 - 4f, WoodDark, 5f);

        // Door & upper glowing windows.
        Box(0f, 0f, 38f, 64f, WoodMid);
        Oval(10f, 30f, 5f, 5f, BannerGold, ThinInkW);
        foreach (var wx in new[] { -48f, 48f })
        {
            Box(wx, 24f, 30f, 34f, WoodDark, ThinInkW);
            Box(wx, 27f, 24f, 28f, WindowGlow, 0f);
            Line(wx, 27f, wx, 55f, WoodDark, 2f);
            Line(wx - 12f, 41f, wx + 12f, 41f, WoodDark, 2f);
        }
        ArchedWindow(-38f, h1 + 24f, 20f, 34f);
        ArchedWindow(38f, h1 + 24f, 20f, 34f);

        // Steep gabled roof with highlight slope.
        Box(0f, h1 + h2 - 4f, w + 32f, 12f, WoodDark);
        Peak(0f, h1 + h2 + 4f, w + 48f, 92f, roof);
        Peak(-26f, h1 + h2 + 6f, (w + 48f) * 0.44f, 80f, roofLight, 26f, 0f);
        Oval(0f, h1 + h2 + 34f, 24f, 24f, WoodDark, ThinInkW);
        Oval(0f, h1 + h2 + 34f, 16f, 16f, WindowGlow, 0f);
    }

    // --- 2. RUSTIC MUD / THATCHED HUTS ---

    private void MudHut(int seed, bool snowCap = false)
    {
        var mud = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#c89f72" : "#be9268");
        var mudShade = ColorExtensions.FromHexRgb("#9d754e");
        var mudLight = ColorExtensions.FromHexRgb("#dfc095");
        var thatch = snowCap ? ColorExtensions.FromHexRgb("#eaf6ff") : ColorExtensions.FromHexRgb("#b58643");
        var thatchLight = snowCap ? ColorExtensions.FromHexRgb("#ffffff") : ColorExtensions.FromHexRgb("#d4a65c");
        var thatchDark = snowCap ? ColorExtensions.FromHexRgb("#a9cadf") : ColorExtensions.FromHexRgb("#855d2b");
        var w = 136f + (seed % 20);
        var h = 76f + (seed % 16);

        // Stone chimney with subtle smoke puffs.
        Box(w * 0.34f, h - 6f, 22f, 58f, "#7a706d");
        Oval(w * 0.37f, h + 66f, 20f, 16f, "#dce2e8", ThinInkW);
        Oval(w * 0.44f, h + 84f, 26f, 18f, "#e9edf2", ThinInkW);

        // Slightly tapered wattle-and-daub mud wall.
        Poly([new(-w * 0.52f, -2f), new(w * 0.52f, -2f), new(w * 0.46f, h), new(-w * 0.46f, h)], mud);
        Poly([new(-w * 0.5f, 0f), new(-w * 0.14f, 0f), new(-w * 0.12f, h - 2f), new(-w * 0.44f, h - 2f)], mudLight, 0f);
        Poly([new(w * 0.18f, 0f), new(w * 0.5f, 0f), new(w * 0.44f, h - 2f), new(w * 0.2f, h - 2f)], mudShade, 0f);
        // Stone plinth & timber corner posts.
        Box(0f, -2f, w + 8f, 14f, "#7c726b");
        Box(-w * 0.43f, 0f, 10f, h, WoodDark, ThinInkW);
        Box(w * 0.43f, 0f, 10f, h, WoodDark, ThinInkW);

        // Cozy arched wooden door & warm shuttered windows.
        Oval(0f, 38f, 34f, 30f, WoodDark);
        Box(0f, 0f, 34f, 40f, WoodMid);
        Oval(9f, 24f, 5f, 5f, BannerGold, ThinInkW);
        foreach (var wx in new[] { -w * 0.26f, w * 0.26f })
        {
            Box(wx, 26f, 24f, 26f, WoodDark, ThinInkW);
            Box(wx, 29f, 18f, 20f, WindowGlow, 0f);
            Line(wx, 29f, wx, 49f, WoodDark, 2f);
            Line(wx - 9f, 39f, wx + 9f, 39f, WoodDark, 2f);
        }

        // Layered rounded-overhang thatched roof.
        Peak(0f, h - 6f, w + 46f, 76f, thatchDark);
        Peak(0f, h + 2f, w + 38f, 74f, thatch);
        Peak(-16f, h + 6f, (w + 30f) * 0.48f, 64f, thatchLight, 16f, 0f);
        // Thatch reed texture strokes.
        for (var i = -3; i <= 3; i++)
            Line(i * 18f, h + 10f, i * 11f, h + 44f, thatchDark, 1.6f);
    }

    private void AdobeHut(int seed)
    {
        var clay = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#dfb17c" : "#d4a06d");
        var clayShade = ColorExtensions.FromHexRgb("#b37d4f");
        var clayLight = ColorExtensions.FromHexRgb("#f0cda0");
        var awning = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#b84539" : "#3a787e");
        var w = 148f;
        var h = 92f;

        Box(0f, -2f, w, h + 2f, clay);
        Box(-w * 0.34f, 0f, w * 0.28f, h - 2f, clayLight, 0f);
        Box(w * 0.34f, 0f, w * 0.28f, h - 2f, clayShade, 0f);
        Battlements(0f, h - 2f, w + 6f, 6, clay, clayLight);
        // Exposed desert roof beams.
        for (var i = -3; i <= 3; i++)
            Oval(i * 20f, h - 14f, 8f, 8f, WoodDark, ThinInkW);
        // Cloth awning & doorway.
        Poly([new(-w * 0.46f, 54f), new(w * 0.46f, 54f), new(w * 0.4f, 68f), new(-w * 0.4f, 68f)], awning);
        Oval(0f, 36f, 36f, 32f, "#3b2c2d");
        Box(0f, 0f, 36f, 38f, "#3b2c2d");
        ArchedWindow(-44f, 18f, 18f, 26f);
        ArchedWindow(44f, 18f, 18f, 26f);
    }

    private void AdobeTower(int seed)
    {
        var clay = ColorExtensions.FromHexRgb("#deb078");
        var clayLight = ColorExtensions.FromHexRgb("#f3d2a4");
        var clayShade = ColorExtensions.FromHexRgb("#b67f50");
        var dome = ColorExtensions.FromHexRgb("#4d8d8f");
        var domeLight = ColorExtensions.FromHexRgb("#75b8b6");

        // Draw dome behind tower parapet so only the upper hemisphere rises above the battlements.
        Oval(0f, 194f, 102f, 88f, dome);
        Oval(-14f, 206f, 44f, 52f, domeLight, 0f);
        Line(0f, 238f, 0f, 266f, BannerGold, 3.5f);
        Oval(0f, 268f, 10f, 10f, BannerGold, ThinInkW);
        Box(0f, -2f, 108f, 198f, clay);
        Box(-28f, 0f, 36f, 194f, clayLight, 0f);
        Box(30f, 0f, 32f, 194f, clayShade, 0f);
        Battlements(0f, 192f, 118f, 5, clay, clayLight);
        ArchedWindow(0f, 112f, 22f, 40f);
        Oval(0f, 44f, 42f, 38f, "#3a2a2c");
        Box(0f, 0f, 42f, 46f, "#3a2a2c");
    }

    // --- 3. STILT BUILDINGS (Verticality Showcase!) ---

    private void StiltBuilding(int seed, bool tall, bool mossy)
    {
        var stiltH = tall ? 116f : 78f;
        var deckW = tall ? 148f : 126f;
        var hutW = deckW - 26f;
        var hutH = 74f + (seed % 14);
        var wall = ColorExtensions.FromHexRgb(mossy ? "#a69772" : "#c79e6e");
        var wallShade = ColorExtensions.FromHexRgb(mossy ? "#7e7152" : "#9c744a");
        var roof = ColorExtensions.FromHexRgb(mossy ? "#4e6d48" : "#994e36");
        var roofLight = ColorExtensions.FromHexRgb(mossy ? "#6f925f" : "#bc6b4a");

        // Sturdy timber stilt pilings reaching down into the ground.
        var outerX = deckW * 0.4f;
        var innerX = deckW * 0.14f;
        foreach (var px in new[] { -outerX, -innerX, innerX, outerX })
        {
            Box(px, -4f, 11f, stiltH + 8f, WoodDark);
            Box(px - 2f, 0f, 3.5f, stiltH, WoodLight, 0f);
        }

        // Diagonal X cross-braces & mid horizontal stringer for authentic structural look.
        var midY = stiltH * 0.52f;
        Box(0f, midY - 4f, outerX * 2f + 12f, 8f, WoodMid, ThinInkW);
        Line(-outerX, 6f, -innerX, midY, WoodMid, 5.5f);
        Line(-innerX, 6f, -outerX, midY, WoodMid, 5.5f);
        Line(innerX, 6f, outerX, midY, WoodMid, 5.5f);
        Line(outerX, 6f, innerX, midY, WoodMid, 5.5f);
        Line(-outerX, midY, -innerX, stiltH, WoodMid, 5.5f);
        Line(outerX, midY, innerX, stiltH, WoodMid, 5.5f);
        // Dark ink outlines along cross-braces.
        Line(-outerX, 6f, -innerX, midY, Ink, 1.3f);
        Line(outerX, 6f, innerX, midY, Ink, 1.3f);

        // Side timber climbing ladder up to the veranda deck.
        var ladX = outerX + 12f;
        Box(ladX - 6f, -2f, 4f, stiltH + 8f, WoodLight, ThinInkW);
        Box(ladX + 6f, -2f, 4f, stiltH + 8f, WoodLight, ThinInkW);
        for (var ry = 12f; ry < stiltH + 2f; ry += 16f)
            Box(ladX, ry, 14f, 3.5f, WoodLight, ThinInkW);

        // Hanging glowing lantern suspended under the elevated deck!
        Line(0f, stiltH, 0f, stiltH - 22f, Ink, 2f);
        Box(0f, stiltH - 38f, 14f, 16f, "#433845", ThinInkW);
        Box(0f, stiltH - 35f, 9f, 11f, WindowGlow, 0f);
        Oval(0f, stiltH - 30f, 34f, 34f, new Color4b(255, 224, 130, 52), 0f);

        // Elevated timber plank deck & veranda railing.
        Box(0f, stiltH, deckW + 10f, 12f, WoodMid);
        Box(0f, stiltH + 8.5f, deckW + 8f, 3f, WoodLight, 0f);
        foreach (var rx in new[] { -deckW * 0.48f, -deckW * 0.34f, deckW * 0.34f, deckW * 0.48f })
            Box(rx, stiltH + 12f, 5f, 22f, WoodDark, ThinInkW);
        Box(-deckW * 0.41f, stiltH + 28f, deckW * 0.16f, 4.5f, WoodLight, ThinInkW);
        Box(deckW * 0.41f, stiltH + 28f, deckW * 0.16f, 4.5f, WoodLight, ThinInkW);

        // Upper hut sitting on the stilt platform.
        var baseY = stiltH + 12f;
        Box(0f, baseY, hutW, hutH, wall);
        Box(hutW * 0.28f, baseY + 2f, hutW * 0.2f, hutH - 4f, wallShade, 0f);
        foreach (var tx in new[] { -hutW * 0.45f, hutW * 0.45f })
            Box(tx, baseY, 8f, hutH, WoodDark, ThinInkW);

        // Door & warm glowing window on the stilt hut.
        Box(-hutW * 0.16f, baseY, 28f, 48f, WoodMid);
        Oval(-hutW * 0.16f + 7f, baseY + 22f, 4.5f, 4.5f, BannerGold, ThinInkW);
        Box(hutW * 0.2f, baseY + 20f, 24f, 24f, WoodDark, ThinInkW);
        Box(hutW * 0.2f, baseY + 23f, 18f, 18f, WindowGlow, 0f);
        Line(hutW * 0.2f, baseY + 23f, hutW * 0.2f, baseY + 41f, WoodDark, 1.8f);
        Line(hutW * 0.2f - 9f, baseY + 32f, hutW * 0.2f + 9f, baseY + 32f, WoodDark, 1.8f);

        // Steep overhanging roof.
        Box(0f, baseY + hutH - 4f, hutW + 24f, 8f, WoodDark);
        Peak(0f, baseY + hutH + 2f, hutW + 38f, 62f, roof);
        Peak(-14f, baseY + hutH + 4f, (hutW + 34f) * 0.46f, 54f, roofLight, 14f, 0f);

        // Optional hanging moss vines under swamp stilt decks.
        if (mossy)
        {
            var vine = ColorExtensions.FromHexRgb("#5f7d47");
            foreach (var vx in new[] { -deckW * 0.36f, -deckW * 0.18f, deckW * 0.24f })
                Poly([new(vx - 5f, stiltH), new(vx + 5f, stiltH), new(vx, stiltH - 28f)], vine, ThinInkW);
        }
    }

    // --- 4. STREET LAMPS, DUNGEON ARCH, AND BIOME PROPS ---

    private void StreetLamp(bool ornate)
    {
        var post = ColorExtensions.FromHexRgb(ornate ? "#444252" : "#644435");
        var h = ornate ? 106f : 92f;
        Box(0f, -2f, ornate ? 14f : 10f, 14f, post);
        Box(0f, 10f, 7f, h, post);
        if (ornate)
        {
            Box(10f, h + 4f, 24f, 5f, post, ThinInkW);
            Box(18f, h - 14f, 18f, 22f, post, ThinInkW);
            Box(18f, h - 11f, 12f, 16f, WindowGlow, 0f);
            Peak(18f, h + 8f, 24f, 12f, post, 0f, ThinInkW);
            Oval(18f, h - 3f, 44f, 44f, new Color4b(255, 224, 130, 48), 0f);
        }
        else
        {
            Box(0f, h - 2f, 24f, 28f, "#493943");
            Box(0f, h + 2f, 16f, 20f, WindowGlow, 0f);
            Peak(0f, h + 26f, 34f, 15f, "#544545");
            Oval(0f, h + 12f, 44f, 44f, new Color4b(255, 224, 130, 45), 0f);
        }
    }

    private void WarTent(int seed)
    {
        var hide = ColorExtensions.FromHexRgb(seed % 2 == 0 ? "#9c4736" : "#8d583a");
        var hideLight = ColorExtensions.FromHexRgb("#cc8952");
        var hideDark = ColorExtensions.FromHexRgb("#5e2c26");
        // Guy ropes.
        Line(-108f, 0f, -54f, 68f, WoodDark, 2f);
        Line(108f, 0f, 54f, 68f, WoodDark, 2f);
        Box(0f, 126f, 9f, 36f, WoodDark);
        Peak(0f, -2f, 204f, 138f, hide);
        Peak(-20f, 0f, 140f, 134f, hideLight, 20f, 0f);
        Peak(38f, 0f, 88f, 122f, hideDark, -38f, 0f);
        Peak(-8f, -2f, 76f, 98f, "#321f24", 6f);
    }

    private void DungeonArch()
    {
        var stone = ColorExtensions.FromHexRgb("#7b7888");
        var stoneLight = ColorExtensions.FromHexRgb("#9d9aa9");
        var stoneDark = ColorExtensions.FromHexRgb("#524e61");
        var iron = ColorExtensions.FromHexRgb("#5e5766");

        // Outer stone portal ring + dark cave interior.
        Oval(0f, 108f, 174f, 158f, stoneDark);
        Box(0f, -2f, 174f, 110f, stoneDark);
        Oval(0f, 106f, 108f, 102f, "#1e1a26", ThinInkW);
        Box(0f, -2f, 108f, 108f, "#1e1a26", ThinInkW);

        // Dressed pillar quoins on left and right jambs.
        for (var i = 0; i < 4; i++)
        foreach (var px in new[] { -68f, 68f })
            Box(px, i * 28f, 40f, 26f, i % 2 == 0 ? stone : stoneLight);

        // Carved keystone & glowing rune crest.
        Poly([new(-16f, 142f), new(16f, 142f), new(22f, 186f), new(-22f, 186f)], ColorExtensions.FromHexRgb("#b9a78c"));
        Oval(0f, 165f, 14f, 18f, WindowGlow, ThinInkW);

        // Portcullis iron bars.
        for (var i = -2; i <= 2; i++)
            Line(i * 19f, 0f, i * 19f, 146f - i * i * 6f, iron, 4.5f);
        Line(-50f, 48f, 50f, 48f, iron, 5f);
        Line(-50f, 94f, 50f, 94f, iron, 5f);

        // Twin flickering wall sconces flanking the dungeon gate.
        foreach (var sx in new[] { -68f, 68f })
        {
            Box(sx, 78f, 10f, 22f, WoodDark, ThinInkW);
            Peak(sx, 98f, 20f, 26f, "#f27435", 3f, ThinInkW);
            Peak(sx, 100f, 11f, 16f, WindowGlow, -2f, 0f);
            Oval(sx, 108f, 48f, 48f, new Color4b(255, 196, 95, 52), 0f);
        }
    }

    private void Scatter(string id, int x, int seed)
    {
        var h = 72f + seed % 64;
        switch (id)
        {
            case "area-town" when Math.Abs(x) % 10 == 5:
                StreetLamp(ornate: false);
                break;

            case "area-forest" when seed % 3 == 0:
                StylizedTree(h, seed, evergreen: (seed & 1) == 0, snow: false);
                break;

            case "area-jungle" when seed % 3 == 0:
                if (seed % 12 == 0)
                    JungleRuinPillar(h);
                else
                    JunglePalm(h, seed);
                break;

            case "area-jungle" when seed % 4 == 0:
                JungleFern(seed);
                break;

            case "area-plains" when seed % 9 == 0:
                StylizedTree(h * 0.85f, seed, evergreen: false, snow: false);
                break;

            case "area-snow" when seed % 6 == 0:
                StylizedTree(h, seed, evergreen: true, snow: true);
                break;

            case "area-swamp" when seed % 3 == 0:
                if (seed % 9 == 0)
                    SwampCypress(h, seed);
                else
                    SwampReeds(h);
                break;

            case "area-desert" when seed % 5 == 0:
                if (seed % 15 == 0)
                    DesertObelisk(h);
                else
                    DesertCactus(h);
                break;

            case "area-mountain" when seed % 4 == 0:
            case "area-snow" when seed % 5 == 0:
                CragSpire(h, ice: id == "area-snow");
                break;

            case "area-graveyard" when x % 3 == 0:
                Gravestone(h, seed);
                break;

            case "area-orc-city" when x % 8 == 0:
                OrcPalisade(h);
                break;

            case "area-brute-camp" when Math.Abs(x) % 12 == 6:
                Campfire();
                break;

            case "area-plains" when seed % 4 == 0:
            case "area-forest" when seed % 4 == 0:
                FloweringBush(seed);
                break;
        }
    }

    private void StylizedTree(float h, int seed, bool evergreen, bool snow)
    {
        var bark = ColorExtensions.FromHexRgb("#6b4938");
        var barkLight = ColorExtensions.FromHexRgb("#8a6149");

        // Tapered trunk with root flare.
        Poly([new(-13f, -3f), new(13f, -3f), new(7f, h * 0.9f), new(-7f, h * 0.9f)], bark);
        Poly([new(-10f, 0f), new(-2f, 0f), new(-1f, h * 0.85f), new(-5f, h * 0.85f)], barkLight, 0f);

        if (evergreen)
        {
            var leafDark = ColorExtensions.FromHexRgb(snow ? "#2f576b" : "#255444");
            var leafMid = ColorExtensions.FromHexRgb(snow ? "#45748a" : "#387551");
            var leafHi = ColorExtensions.FromHexRgb(snow ? "#eefaff" : "#649e58");
            for (var i = 0; i < 3; i++)
            {
                var w = h * (1.12f - 0.22f * i);
                var y = h * (0.38f + 0.31f * i);
                var tierH = h * (0.72f - 0.08f * i);
                Peak(0f, y, w, tierH, leafDark);
                Peak(-w * 0.08f, y + tierH * 0.08f, w * 0.72f, tierH * 0.84f, leafMid, w * 0.08f, 0f);
                Peak(0f, y + tierH * 0.34f, w * 0.62f, tierH * 0.62f, leafHi, 0f, snow ? ThinInkW : 0f);
            }
            return;
        }

        // Broad billowing leafy canopy with cel-shaded shadow/mid/sunlit clusters.
        var canopyDark = ColorExtensions.FromHexRgb("#2b5c42");
        var canopyMid = ColorExtensions.FromHexRgb((seed & 2) == 0 ? "#43824c" : "#518d49");
        var canopyLight = ColorExtensions.FromHexRgb((seed & 2) == 0 ? "#77b558" : "#8fc45a");
        var cy = h * 0.92f;
        var r = h * 0.44f;

        Oval(-r * 0.72f, cy - r * 0.1f, r * 1.35f, r * 1.05f, canopyDark);
        Oval(r * 0.72f, cy - r * 0.14f, r * 1.28f, r * 0.98f, canopyDark);
        Oval(0f, cy + r * 0.28f, r * 1.75f, r * 1.28f, canopyMid);
        Oval(-r * 0.42f, cy + r * 0.08f, r * 1.1f, r * 0.84f, canopyMid, 0f);
        Oval(-r * 0.22f, cy + r * 0.5f, r * 1.08f, r * 0.66f, canopyLight, 0f);
    }

    private void SwampCypress(float h, int seed)
    {
        var bark = ColorExtensions.FromHexRgb("#534a41");
        var canopy = ColorExtensions.FromHexRgb("#496844");
        var canopyHi = ColorExtensions.FromHexRgb("#6d8b4e");
        var moss = ColorExtensions.FromHexRgb("#8ea462");

        Poly([new(-16f, -3f), new(16f, -3f), new(6f, h * 0.95f), new(-6f, h * 0.95f)], bark);
        Oval(-28f, h * 0.9f, 68f, 38f, canopy);
        Oval(28f, h * 0.86f, 62f, 34f, canopy);
        Oval(0f, h * 1.06f, 84f, 44f, canopyHi);
        // Hanging moss drapes.
        for (var i = -2; i <= 2; i++)
        {
            var len = 24f + ((seed + i * 7) & 15);
            Poly([new(i * 18f - 4f, h * 0.84f), new(i * 18f + 4f, h * 0.84f), new(i * 18f, h * 0.84f - len)], moss, ThinInkW);
        }
    }

    private void SwampReeds(float h)
    {
        for (var i = -2; i <= 2; i++)
        {
            var top = h * 0.52f + i * 7f;
            Peak(i * 7f, -3f, 9f, top, "#586d39", i * 5f, ThinInkW);
            if (i % 2 == 0) Oval(i * 12f, top, 9f, 20f, "#864c33", ThinInkW);
        }
    }

    private void JunglePalm(float h, int seed)
    {
        var trunk = ColorExtensions.FromHexRgb("#9c7853");
        var trunkLight = ColorExtensions.FromHexRgb("#bf986b");
        var frondDark = ColorExtensions.FromHexRgb("#1d7c4c");
        var frondLight = ColorExtensions.FromHexRgb("#3fc76f");
        var lean = ((seed & 1) == 0 ? 1 : -1) * (14f + (seed % 14));
        var topY = h * 1.18f;

        // Curved/leaning segmented tropical palm trunk
        Poly([new(-11f, -3f), new(11f, -3f), new(lean * 0.55f + 7f, topY * 0.55f), new(lean * 0.55f - 7f, topY * 0.55f)], trunk);
        Poly([new(lean * 0.55f - 7f, topY * 0.52f), new(lean * 0.55f + 7f, topY * 0.52f), new(lean + 5f, topY), new(lean - 5f, topY)], trunkLight);

        // Hanging coconuts & emerald vines under the crown
        Oval(lean - 7f, topY - 7f, 11f, 11f, "#6b472d", ThinInkW);
        Oval(lean + 6f, topY - 8f, 10f, 10f, "#5c3b25", ThinInkW);

        // Radiating tropical palm fronds
        var frondSpan = h * 0.72f;
        Poly([new(lean, topY + 4f), new(lean - frondSpan, topY - 12f), new(lean - frondSpan * 0.45f, topY + 24f)], frondDark);
        Poly([new(lean, topY + 4f), new(lean + frondSpan, topY - 10f), new(lean + frondSpan * 0.45f, topY + 24f)], frondDark);
        Poly([new(lean, topY + 6f), new(lean - frondSpan * 0.85f, topY + 22f), new(lean - frondSpan * 0.25f, topY + 42f)], frondLight);
        Poly([new(lean, topY + 6f), new(lean + frondSpan * 0.85f, topY + 24f), new(lean + frondSpan * 0.25f, topY + 42f)], frondLight);
        Peak(lean, topY + 6f, frondSpan * 0.42f, 44f, frondLight, lean * 0.12f);
    }

    private void JungleRuinPillar(float h)
    {
        var stone = ColorExtensions.FromHexRgb("#7e867c");
        var stoneDark = ColorExtensions.FromHexRgb("#555e57");
        var moss = ColorExtensions.FromHexRgb("#2fb565");
        var ph = h * 1.05f;
        Box(0f, -2f, 52f, 18f, stoneDark);
        Box(0f, 14f, 38f, ph, stone);
        Box(0f, ph + 10f, 48f, 14f, stoneDark);
        // Carved temple glyph bands
        Line(-14f, 42f, 14f, 42f, stoneDark, 2.5f);
        Line(-14f, 68f, 14f, 68f, stoneDark, 2.5f);
        // Draped jungle vines & moss crown
        Oval(0f, ph + 24f, 44f, 16f, moss, ThinInkW);
        Poly([new(-16f, ph + 18f), new(-8f, ph + 18f), new(-12f, ph - 24f)], moss, ThinInkW);
        Poly([new(10f, ph + 18f), new(18f, ph + 18f), new(14f, ph - 14f)], moss, ThinInkW);
    }

    private void JungleFern(int seed)
    {
        var fernDark = ColorExtensions.FromHexRgb("#1f7d4d");
        var fernLight = ColorExtensions.FromHexRgb("#3ec46e");
        var bloom = ColorExtensions.FromHexRgb((seed & 1) == 0 ? "#f05c8a" : "#ffcf54");
        Peak(-16f, -2f, 26f, 44f, fernDark, -18f, ThinInkW);
        Peak(16f, -2f, 26f, 44f, fernDark, 18f, ThinInkW);
        Peak(0f, -2f, 30f, 52f, fernLight, 0f, ThinInkW);
        Oval(0f, 28f, 13f, 13f, bloom, ThinInkW);
        Oval(-14f, 18f, 9f, 9f, bloom, ThinInkW);
    }

    private void DesertCactus(float h)
    {
        var green = ColorExtensions.FromHexRgb("#4c8768");
        var hi = ColorExtensions.FromHexRgb("#83b56c");
        Box(0f, -2f, 18f, h, green);
        Oval(0f, h, 18f, 18f, green);
        Box(-4f, 4f, 4f, h - 6f, hi, 0f);
        foreach (var sign in new[] { -1, 1 })
        {
            Box(15f * sign, h * 0.34f, 28f, 12f, green);
            Box(25f * sign, h * 0.34f, 12f, 34f + 10f * sign, green);
            Oval(25f * sign, h * 0.34f + 34f + 10f * sign, 12f, 12f, green);
        }
        Oval(0f, h + 10f, 14f, 10f, "#e85c4e", ThinInkW);
    }

    private void DesertObelisk(float h)
    {
        var sand = ColorExtensions.FromHexRgb("#cfa16b");
        var sandLight = ColorExtensions.FromHexRgb("#e8c38d");
        var sandShade = ColorExtensions.FromHexRgb("#a37548");
        var obH = h * 1.15f;
        Box(0f, -2f, 46f, 16f, sandShade);
        Poly([new(-17f, 12f), new(17f, 12f), new(11f, obH), new(-11f, obH)], sand);
        Poly([new(-14f, 14f), new(-2f, 14f), new(-2f, obH - 2f), new(-9f, obH - 2f)], sandLight, 0f);
        Peak(0f, obH, 22f, 22f, sandLight);
        Line(-6f, 38f, 6f, 38f, sandShade, 2f);
        Line(-5f, 64f, 5f, 64f, sandShade, 2f);
    }

    private void CragSpire(float h, bool ice)
    {
        var dark = ColorExtensions.FromHexRgb(ice ? "#5faed4" : "#566176");
        var mid = ColorExtensions.FromHexRgb(ice ? "#a6e1f6" : "#778497");
        var hi = ColorExtensions.FromHexRgb(ice ? "#effcff" : "#9ba7b8");
        Peak(0f, -3f, 66f, h, dark, 8f);
        Peak(-10f, -3f, 32f, h * 0.92f, hi, 18f, 0f);
        Peak(22f, -3f, 32f, h * 0.88f, mid, -10f);
        Peak(-26f, -3f, 48f, h * 0.56f, mid, -10f);
    }

    private void Gravestone(float h, int seed)
    {
        var stone = ColorExtensions.FromHexRgb("#7b7887");
        var dark = ColorExtensions.FromHexRgb("#504c5e");
        if (seed % 2 == 0)
        {
            Box(0f, 0f, 14f, h * 0.72f, dark);
            Box(0f, h * 0.44f, 50f, 13f, dark);
        }
        else
        {
            Oval(0f, 40f, 42f, 46f, stone);
            Box(0f, 0f, 42f, 42f, stone);
            for (var i = 0; i < 3; i++) Box(0f, 18f + i * 8f, 22f - i * 3f, 3f, dark, 0f);
        }
        Box(0f, -2f, 58f, 11f, dark);
    }

    private void OrcPalisade(float h)
    {
        for (var i = -2; i <= 2; i++)
        {
            var top = h - Math.Abs(i) * 12f;
            Box(i * 22f, -2f, 20f, top, "#583c39");
            Peak(i * 22f, top - 2f, 20f, 30f, "#b6885e");
        }
        Box(0f, 28f, 108f, 8f, WoodDark);
        Box(0f, -2f, 7f, 196f, "#3b2c32");
        Banner(26f, 188f, 44f, 56f, BannerRed, BannerGold);
    }

    private void Campfire()
    {
        Box(0f, -2f, 54f, 12f, "#5c3b2f");
        Peak(0f, 8f, 44f, 58f, "#f47536", 6f);
        Peak(0f, 10f, 26f, 38f, WindowGlow, -4f, 0f);
        Oval(0f, 24f, 76f, 56f, new Color4b(255, 178, 78, 42), 0f);
    }

    private void FloweringBush(int seed)
    {
        Oval(0f, 12f, 68f, 34f, "#447a43");
        Oval(12f, 22f, 44f, 34f, "#6ea84b");
        for (var i = 0; i < 3; i++)
            Oval(i * 17f - 16f, 18f + ((seed >> (i * 4)) & 15), 9f, 9f, "#ffdc78", ThinInkW);
    }
}
