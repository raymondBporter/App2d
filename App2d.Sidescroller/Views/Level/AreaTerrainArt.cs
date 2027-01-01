using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.WorldGeneration;
using System.Collections.Immutable;

namespace App2d.Views.Level;

/// <summary>
/// Renders area-palette terrain, slopes, back walls, planks, ladders, grip walls, and spikes in a cohesive
/// dark-ink-outlined cel-shaded vector style matching the game's characters, with smooth color &amp; strata blending
/// across zone boundaries.
/// </summary>
internal static class AreaTerrainArt
{
    private const float InkWidth = 2.4f;
    private const float ThinInkWidth = 1.6f;
    private const float DetailInkWidth = 1.15f;
    private const float CapHeight = 8.5f;
    private const float SlopeCapHeight = 8.5f;
    private const float SeamOverlap = 0.35f;

    // Layer ordering in LayeredMesh: smaller is nearer the viewer.
    private const float LayerBackWallFill = 60f;
    private const float LayerBackWallDetail = 55f;
    private const float LayerBackWallInk = 50f;
    private const float LayerGroundFill = 40f;
    private const float LayerGroundStrata = 34f;
    private const float LayerGroundDetail = 28f;
    private const float LayerEdgeShade = 22f;
    private const float LayerSurfaceCap = 16f;
    private const float LayerSurfaceHighlight = 12f;
    private const float LayerFixtures = 10f;
    private const float LayerInkOutline = 4f;

    private static readonly Color4b Ink = AreaPalette.Ink;
    private static readonly Color4b DeepShadow = ColorExtensions.FromHexRgb("#19151d");
    private static readonly Color4b SewerRock = ColorExtensions.FromHexRgb("#49514d");
    private static readonly Color4b SewerBackWall = ColorExtensions.FromHexRgb("#2f3834");
    private static readonly Color4b SewerMoss = ColorExtensions.FromHexRgb("#4a6246");
    private static readonly Color4b CastleStone = ColorExtensions.FromHexRgb("#908b94");
    private static readonly Color4b WoodBase = ColorExtensions.FromHexRgb("#9d623b");
    private static readonly Color4b WoodLight = ColorExtensions.FromHexRgb("#c68652");
    private static readonly Color4b WoodDark = ColorExtensions.FromHexRgb("#693e24");
    private static readonly Color4b GripColor = ColorExtensions.FromHexRgb("#e8b058");
    private static readonly Color4b GripLight = ColorExtensions.FromHexRgb("#ffe09c");
    private static readonly Color4b SpikeMetal = ColorExtensions.FromHexRgb("#adb4c2");
    private static readonly Color4b SpikeShade = ColorExtensions.FromHexRgb("#6e7585");
    private static readonly Color4b SpikeTip = ColorExtensions.FromHexRgb("#eef3fa");
    private static readonly Color4b RivetColor = ColorExtensions.FromHexRgb("#494452");

    private static readonly RenderMaterial2D InkStroke = Stroke(Ink, InkWidth);
    private static readonly RenderMaterial2D ThinInkStroke = Stroke(Ink, ThinInkWidth);

    public static bool UsesAreaPalette(TerrainChunk chunk) =>
        chunk.TilesetIds.Any(id => AreaPalette.For(id) is not null);

    public static GraphicVisual2D? BuildTerrain(TerrainChunk chunk, WorldPlan? plan)
    {
        var items = new List<RenderGraphic>(256);
        var tile = chunk.TileSize;
        var origin = chunk.Origin;
        var startX = chunk.Chunk.X * chunk.ChunkSize;
        var startY = chunk.Chunk.Y * chunk.ChunkSize;
        var endX = Math.Min(startX + chunk.ChunkSize, chunk.Width);
        var endY = Math.Min(startY + chunk.ChunkSize, chunk.Height);

        var chunkMin = origin + new Vector2f(startX, startY) * tile;

        // 1. Solid ground fills (merged per horizontal run of matching color), interior strata, caps, and exposed outlines.
        for (var y = startY; y < endY; y++)
        {
            var x = startX;
            while (x < endX)
            {
                var kind = chunk.GetTileKind(x, y);
                if (!kind.IsSolid() || kind.IsSlope() || kind.IsSpikes())
                {
                    x++;
                    continue;
                }

                var id = chunk.TilesetIds[chunk.GetTilesetIndex(x, y)];
                if (AreaPalette.For(id) is null)
                {
                    x++;
                    continue;
                }

                var depthShade = SubsurfaceShade(chunk, x, y);
                var fill = GroundFillAt(plan, id, x, y, depthShade);
                var runEnd = x + 1;
                while (runEnd < endX)
                {
                    var nextKind = chunk.GetTileKind(runEnd, y);
                    if (!nextKind.IsSolid() || nextKind.IsSlope() || nextKind.IsSpikes()) break;
                    var nextId = chunk.TilesetIds[chunk.GetTilesetIndex(runEnd, y)];
                    if (AreaPalette.For(nextId) is null) break;
                    var nextShade = SubsurfaceShade(chunk, runEnd, y);
                    var nextFill = GroundFillAt(plan, nextId, runEnd, y, nextShade);
                    if (nextFill != fill) break;
                    runEnd++;
                }

                var rx = (x - startX) * tile;
                var ry = (y - startY) * tile;
                var rw = (runEnd - x) * tile;
                AddRect(items, rx - SeamOverlap, ry - SeamOverlap, rw + SeamOverlap * 2f, tile + SeamOverlap * 2f, fill, LayerGroundFill);
                x = runEnd;
            }
        }

        // 2. Per-tile biome interior details, surface caps, exposed cliff/ceiling edges, and fixtures.
        for (var y = startY; y < endY; y++)
        {
            for (var x = startX; x < endX; x++)
            {
                var kind = chunk.GetTileKind(x, y);
                if (kind == TileKind2D.Empty || kind.IsSlope()) continue;
                var id = chunk.TilesetIds[chunk.GetTilesetIndex(x, y)];
                if (AreaPalette.For(id) is null) continue;

                var lx = (x - startX) * tile;
                var ly = (y - startY) * tile;
                var palette = AreaPalette.BlendAt(plan, x + 0.5f, id, y);

                if (kind.IsOneWay())
                {
                    AddOneWayPlank(items, chunk, x, y, lx, ly, tile);
                    continue;
                }

                if (kind.IsLadder())
                {
                    AddLadder(items, chunk, x, y, lx, ly, tile);
                    continue;
                }

                if (kind.IsSpikes())
                {
                    AddSpikes(items, lx, ly, tile);
                    continue;
                }

                if (!kind.IsSolid()) continue;

                var styleId = AreaPalette.StyleIdAt(plan, x, y, id);
                var depthShade = SubsurfaceShade(chunk, x, y);
                AddGroundTexture(items, styleId, palette, depthShade, x, y, lx, ly, tile);

                var exposedTop = !chunk.IsSolid(x, y + 1);
                var exposedBottom = !chunk.IsSolid(x, y - 1);
                var exposedLeft = !chunk.IsSolid(x - 1, y);
                var exposedRight = !chunk.IsSolid(x + 1, y);
                var inside = chunk.GetBackWall(x, y + 1) != 0;

                if (exposedTop)
                {
                    var topPalette = AreaPalette.BlendAt(plan, x + 0.5f, id);
                    AddTopCap(items, styleId, topPalette, inside, x, y, lx, ly, tile, exposedLeft, exposedRight);
                }

                if (exposedBottom)
                {
                    var shade = Color4b.Lerp(palette.Ground, DeepShadow, 0.36f);
                    AddRect(items, lx, ly, tile, 5f, shade, LayerEdgeShade);
                    AddLine(items, new(lx, ly), new(lx + tile, ly), InkStroke, LayerInkOutline);
                }

                if (exposedLeft)
                {
                    AddSideEdge(items, palette, lx, ly, tile, isRight: false, kind.IsGrippable());
                }

                if (exposedRight)
                {
                    AddSideEdge(items, palette, lx, ly, tile, isRight: true, kind.IsGrippable());
                }
            }
        }

        // 3. Smooth slopes with zone-blended fills, surface cap, highlight strip, and bold ink silhouette.
        foreach (var collision in chunk.Collisions)
        {
            if (collision.Slope is not { } slope) continue;
            var localMin = collision.Bounds.Min - chunkMin;
            var startTileX = (int)MathF.Floor((collision.Bounds.Min.X - origin.X) / tile + 0.01f);
            var startTileY = (int)MathF.Floor((collision.Bounds.Min.Y - origin.Y) / tile + 0.01f);
            var columns = Math.Max(1, (int)MathF.Round(collision.Bounds.Size.X / tile));
            var fallbackId = chunk.TilesetIds[chunk.GetTilesetIndex(startTileX, startTileY)];
            if (AreaPalette.For(fallbackId) is null) continue;

            AddSlopeRun(items, chunk, plan, slope, startTileX, startTileY, columns, localMin, tile, fallbackId);
        }

        if (items.Count == 0) return null;
        return new GraphicVisual2D(RenderGraphic.Group([.. items]))
        {
            Transform = Similarity2D.FromTranslation(chunkMin)
        };
    }

    public static GraphicVisual2D? BuildBackWalls(TerrainChunk chunk, WorldPlan? plan)
    {
        var items = new List<RenderGraphic>(128);
        var tile = chunk.TileSize;
        var startX = chunk.Chunk.X * chunk.ChunkSize;
        var startY = chunk.Chunk.Y * chunk.ChunkSize;
        var endX = Math.Min(startX + chunk.ChunkSize, chunk.Width);
        var endY = Math.Min(startY + chunk.ChunkSize, chunk.Height);
        var chunkMin = chunk.Origin + new Vector2f(startX, startY) * tile;

        for (var y = startY; y < endY; y++)
        {
            for (var x = startX; x < endX; x++)
            {
                var wall = chunk.GetBackWall(x, y);
                if (wall == 0) continue;
                var id = chunk.TilesetIds[wall - 1];
                if (AreaPalette.For(id) is null) continue;

                var lx = (x - startX) * tile;
                var ly = (y - startY) * tile;
                var palette = AreaPalette.BlendAt(plan, x + 0.5f, id, y);
                var plateau = PlateauAt(plan, x);
                var inSewer = id == "area-town" && plateau is { } pRow && y < pRow - 10;
                var inCastle = id == "area-town" && plateau is { } cRow && y >= cRow - 10;
                var isTimberPost = !chunk.IsSolid(x - 1, y) && chunk.GetBackWall(x - 1, y) == 0 &&
                    !chunk.IsSolid(x + 1, y) && chunk.GetBackWall(x + 1, y) == 0 && !inSewer;
                if (isTimberPost)
                {
                    // Single-column open-air back-wall posts render as sturdy ink-outlined timber stilts!
                    var pw = tile * 0.44f;
                    var px = lx + (tile - pw) * 0.5f;
                    AddRect(items, px, ly - SeamOverlap, pw, tile + SeamOverlap * 2f, WoodBase, LayerBackWallFill);
                    AddRect(items, px + 1.5f, ly, pw * 0.28f, tile, WoodLight, LayerBackWallDetail);
                    AddLine(items, new(px, ly), new(px, ly + tile), ThinInkStroke, LayerBackWallInk);
                    AddLine(items, new(px + pw, ly), new(px + pw, ly + tile), ThinInkStroke, LayerBackWallInk);
                    continue;
                }

                // Natural open-air rolling Background Hills (e.g. Plains hills holding up foreground trails!)
                var isNaturalHill = id is "area-plains" or "area-forest" or "area-jungle" or "area-swamp" &&
                    plateau is { } hillBase && y >= hillBase - 1;
                if (isNaturalHill)
                {
                    var hillEarth = Color4b.Lerp(palette.Ground, palette.Ridge, 0.34f);
                    var hillFill = Color4b.Lerp(hillEarth, DeepShadow, 0.26f);
                    var hillGrass = Color4b.Lerp(palette.Surface, palette.Ridge, 0.42f);
                    var hillEdge = Color4b.Lerp(hillFill, DeepShadow, 0.48f);
                    AddRect(items, lx - SeamOverlap, ly - SeamOverlap, tile + SeamOverlap * 2f, tile + SeamOverlap * 2f, hillFill, LayerBackWallFill);

                    // Subtle earthen rolling contour bands inside the background hill (no brick lines!)
                    if ((y & 1) == 0 && (GrassPlacement.Seed(x / 2, y) % 3) == 0)
                    {
                        AddRect(items, lx, ly + 8f, tile, 6f, Color4b.Lerp(hillFill, DeepShadow, 0.12f), LayerBackWallDetail);
                    }

                    // Soft grassy hillcrest rim wherever the background hill meets the open sky
                    var openTop = !chunk.IsSolid(x, y + 1) && chunk.GetBackWall(x, y + 1) == 0;
                    var openLeft = !chunk.IsSolid(x - 1, y) && chunk.GetBackWall(x - 1, y) == 0;
                    var openRight = !chunk.IsSolid(x + 1, y) && chunk.GetBackWall(x + 1, y) == 0;
                    if (openTop)
                    {
                        AddRect(items, lx - SeamOverlap, ly + tile - 8f, tile + SeamOverlap * 2f, 8f, hillGrass, LayerBackWallDetail);
                        AddLine(items, new(lx, ly + tile), new(lx + tile, ly + tile), Stroke(hillEdge, 1.5f), LayerBackWallInk);
                    }
                    if (openLeft) AddLine(items, new(lx, ly), new(lx, ly + tile), Stroke(hillEdge, 1.3f), LayerBackWallInk);
                    if (openRight) AddLine(items, new(lx + tile, ly), new(lx + tile, ly + tile), Stroke(hillEdge, 1.3f), LayerBackWallInk);
                    continue;
                }

                var fill = inSewer
                    ? SewerBackWall
                    : inCastle
                        ? Color4b.Lerp(CastleStone, DeepShadow, 0.44f)
                        : Color4b.Lerp(palette.Ground, DeepShadow, 0.56f);
                AddRect(items, lx - SeamOverlap, ly - SeamOverlap, tile + SeamOverlap * 2f, tile + SeamOverlap * 2f, fill, LayerBackWallFill);

                // Subtle recessed masonry / timber framing inside back walls so interiors read as built chambers.
                var seed = GrassPlacement.Seed(x, y);
                var stone = inSewer && (seed % 5 == 0)
                    ? Color4b.Lerp(fill, SewerMoss, 0.35f)
                    : Color4b.Lerp(fill, inCastle ? CastleStone : palette.Ground, 0.16f);
                var mortar = Color4b.Lerp(fill, DeepShadow, 0.34f);
                var mortarStroke = Stroke(mortar, 1.1f);
                var brickOffset = (y & 1) == 0 ? 0f : tile * 0.5f;
                AddLine(items, new(lx, ly + tile * 0.5f), new(lx + tile, ly + tile * 0.5f), mortarStroke, LayerBackWallDetail);
                AddLine(items, new(lx + brickOffset, ly), new(lx + brickOffset, ly + tile * 0.5f), mortarStroke, LayerBackWallDetail);
                var upperJoint = (brickOffset + tile * 0.5f) % tile;
                AddLine(items, new(lx + upperJoint, ly + tile * 0.5f), new(lx + upperJoint, ly + tile), mortarStroke, LayerBackWallDetail);
                if ((seed & 3) == 0)
                {
                    var bx = lx + 3f + (seed % 9);
                    var by = ly + ((seed >> 4) % 2 == 0 ? 3f : tile * 0.5f + 3f);
                    AddRect(items, bx, by, MathF.Min(13f, lx + tile - bx - 2f), 9f, stone, LayerBackWallDetail + 0.5f);
                }

                // Crisp ink edges only where a back wall opens to sky.
                if (!chunk.IsSolid(x, y + 1) && chunk.GetBackWall(x, y + 1) == 0)
                    AddLine(items, new(lx, ly + tile), new(lx + tile, ly + tile), ThinInkStroke, LayerBackWallInk);
                if (!chunk.IsSolid(x, y - 1) && chunk.GetBackWall(x, y - 1) == 0)
                    AddLine(items, new(lx, ly), new(lx + tile, ly), ThinInkStroke, LayerBackWallInk);
                if (!chunk.IsSolid(x - 1, y) && chunk.GetBackWall(x - 1, y) == 0)
                    AddLine(items, new(lx, ly), new(lx, ly + tile), ThinInkStroke, LayerBackWallInk);
                if (!chunk.IsSolid(x + 1, y) && chunk.GetBackWall(x + 1, y) == 0)
                    AddLine(items, new(lx + tile, ly), new(lx + tile, ly + tile), ThinInkStroke, LayerBackWallInk);
            }
        }

        if (items.Count == 0) return null;
        return new GraphicVisual2D(RenderGraphic.Group([.. items]))
        {
            Transform = Similarity2D.FromTranslation(chunkMin)
        };
    }

    private static void AddSlopeRun(
        List<RenderGraphic> items,
        TerrainChunk chunk,
        WorldPlan? plan,
        TileSlope2D slope,
        int startTileX,
        int startTileY,
        int columns,
        Vector2f localMin,
        float tile,
        string fallbackId)
    {
        var totalWidth = columns * tile;

        for (var i = 0; i < columns; i++)
        {
            var tx = startTileX + i;
            var id = chunk.TilesetIds[chunk.GetTilesetIndex(tx, startTileY)];
            var resolvedId = AreaPalette.For(id) is not null ? id : fallbackId;
            var palette = AreaPalette.BlendAt(plan, tx + 0.5f, resolvedId);
            var styleId = AreaPalette.StyleIdAt(plan, tx, startTileY, resolvedId);
            var inside = chunk.GetBackWall(tx, startTileY) != 0 || chunk.GetBackWall(tx, startTileY + 1) != 0;
            var slopeGround = GroundFillAt(plan, resolvedId, tx, startTileY, 0f);

            var t0 = (float)i / columns;
            var t1 = (float)(i + 1) / columns;
            var x0 = localMin.X + i * tile;
            var x1 = localMin.X + (i + 1) * tile;
            var y0 = localMin.Y + float.Lerp(slope.LeftHeight, slope.RightHeight, t0);
            var y1 = localMin.Y + float.Lerp(slope.LeftHeight, slope.RightHeight, t1);
            var baseY = localMin.Y - SeamOverlap;

            // Main slope wedge fill (slight horizontal overlap prevents hairline seams between segments).
            var leftPad = i == 0 ? 0f : SeamOverlap;
            var rightPad = i == columns - 1 ? 0f : SeamOverlap;
            var h0 = MathF.Max(1.5f, y0 - baseY);
            var h1 = MathF.Max(1.5f, y1 - baseY);
            AddTrap(items, x0 - leftPad, x1 + rightPad, baseY, baseY, baseY + h0, baseY + h1, slopeGround, LayerGroundFill);

            // Subtle biome rock/earth stripe inside taller portions of the slope.
            if (MathF.Min(y0, y1) - localMin.Y > 12f)
            {
                var strata = Color4b.Lerp(slopeGround, DeepShadow, 0.16f);
                var sy0 = localMin.Y + (y0 - localMin.Y) * 0.42f;
                var sy1 = localMin.Y + (y1 - localMin.Y) * 0.42f;
                AddTrap(items, x0, x1, localMin.Y, localMin.Y, sy0, sy1, strata, LayerGroundStrata);
            }

            // Cel-shaded surface cap along the slope.
            var capColor = inside ? Color4b.Lerp(slopeGround, DeepShadow, 0.22f) : palette.Surface;
            var capDark = Color4b.Lerp(capColor, DeepShadow, 0.26f);
            var capLight = Color4b.Lerp(capColor, Color4b.White, styleId == "area-snow" ? 0.55f : 0.28f);
            var capBottom0 = MathF.Max(localMin.Y, y0 - SlopeCapHeight);
            var capBottom1 = MathF.Max(localMin.Y, y1 - SlopeCapHeight);

            AddTrap(items, x0 - leftPad, x1 + rightPad, capBottom0, capBottom1, y0, y1, capColor, LayerSurfaceCap);

            // Highlight strip right beneath the ink outline.
            var hi0 = MathF.Max(capBottom0, y0 - 2.6f);
            var hi1 = MathF.Max(capBottom1, y1 - 2.6f);
            AddTrap(items, x0, x1, hi0, hi1, y0, y1, capLight, LayerSurfaceHighlight);

            // Subtle lower shadow rim of the turf/stone cap.
            if (MathF.Max(y0 - capBottom0, y1 - capBottom1) >= 1f)
            {
                AddLine(items, new(x0, capBottom0), new(x1, capBottom1), Stroke(capDark, 1.5f), LayerSurfaceHighlight - 0.5f);
            }
        }

        // Bold continuous comic ink line across the entire slope run.
        var pLeft = new Vector2f(localMin.X, localMin.Y + slope.LeftHeight);
        var pRight = new Vector2f(localMin.X + totalWidth, localMin.Y + slope.RightHeight);
        AddLine(items, pLeft, pRight, InkStroke, LayerInkOutline);
    }

    private static void AddTopCap(
        List<RenderGraphic> items,
        string styleId,
        AreaPalette palette,
        bool inside,
        int x,
        int y,
        float lx,
        float ly,
        float tile,
        bool exposedLeft,
        bool exposedRight)
    {
        var topY = ly + tile;
        if (inside)
        {
            var rim = Color4b.Lerp(palette.Ground, DeepShadow, 0.24f);
            AddRect(items, lx, topY - 5f, tile, 5f, rim, LayerSurfaceCap);
            AddLine(items, new(lx, topY), new(lx + tile, topY), InkStroke, LayerInkOutline);
            return;
        }

        var cap = palette.Surface;
        var capLight = Color4b.Lerp(cap, Color4b.White, styleId == "area-snow" ? 0.5f : 0.26f);
        var capDark = Color4b.Lerp(cap, DeepShadow, 0.28f);
        var seed = GrassPlacement.Seed(x, y);

        AddRect(items, lx - (exposedLeft ? 0f : SeamOverlap), topY - CapHeight,
            tile + (exposedLeft ? 0f : SeamOverlap) + (exposedRight ? 0f : SeamOverlap), CapHeight, cap, LayerSurfaceCap);
        AddRect(items, lx, topY - 2.6f, tile, 2.6f, capLight, LayerSurfaceHighlight);

        // Biome-tailored surface overhang or masonry trim along the bottom of the cap.
        switch (styleId)
        {
            case "area-town":
            case "area-graveyard":
                // Dressed cobble / flagstone joints along the paved top edge.
                AddLine(items, new(lx, topY - CapHeight), new(lx + tile, topY - CapHeight), Stroke(capDark, 1.5f), LayerSurfaceHighlight - 0.4f);
                var seam = 8f + (seed % 15);
                AddLine(items, new(lx + seam, topY - CapHeight), new(lx + seam, topY), Stroke(capDark, 1.3f), LayerSurfaceHighlight - 0.4f);
                break;

            case "area-plains":
            case "area-forest":
            case "area-jungle":
            case "area-swamp":
                // Organic overhanging turf scallops.
                var dropA = 2.5f + (seed % 4);
                var dropB = 2.5f + ((seed >> 3) % 4);
                AddPoly(items,
                [
                    new(lx + 1f, topY - CapHeight + 1f),
                    new(lx + tile * 0.52f, topY - CapHeight + 1f),
                    new(lx + tile * 0.26f, topY - CapHeight - dropA)
                ], cap, LayerSurfaceCap - 0.2f);
                AddPoly(items,
                [
                    new(lx + tile * 0.48f, topY - CapHeight + 1f),
                    new(lx + tile - 1f, topY - CapHeight + 1f),
                    new(lx + tile * 0.74f, topY - CapHeight - dropB)
                ], cap, LayerSurfaceCap - 0.2f);
                AddLine(items, new(lx, topY - CapHeight), new(lx + tile * 0.26f, topY - CapHeight - dropA), Stroke(capDark, 1.35f), LayerSurfaceHighlight - 0.5f);
                AddLine(items, new(lx + tile * 0.26f, topY - CapHeight - dropA), new(lx + tile * 0.5f, topY - CapHeight), Stroke(capDark, 1.35f), LayerSurfaceHighlight - 0.5f);
                AddLine(items, new(lx + tile * 0.5f, topY - CapHeight), new(lx + tile * 0.74f, topY - CapHeight - dropB), Stroke(capDark, 1.35f), LayerSurfaceHighlight - 0.5f);
                AddLine(items, new(lx + tile * 0.74f, topY - CapHeight - dropB), new(lx + tile, topY - CapHeight), Stroke(capDark, 1.35f), LayerSurfaceHighlight - 0.5f);
                break;

            case "area-snow":
                // Soft rounded snowdrift lip.
                var puff = 3f + (seed % 3);
                AddPoly(items,
                [
                    new(lx, topY - CapHeight + 1f),
                    new(lx + tile, topY - CapHeight + 1f),
                    new(lx + tile * 0.72f, topY - CapHeight - puff),
                    new(lx + tile * 0.28f, topY - CapHeight - puff * 0.8f)
                ], cap, LayerSurfaceCap - 0.2f);
                AddLine(items, new(lx, topY - CapHeight), new(lx + tile * 0.28f, topY - CapHeight - puff * 0.8f), Stroke(capDark, 1.3f), LayerSurfaceHighlight - 0.5f);
                AddLine(items, new(lx + tile * 0.28f, topY - CapHeight - puff * 0.8f), new(lx + tile * 0.72f, topY - CapHeight - puff), Stroke(capDark, 1.3f), LayerSurfaceHighlight - 0.5f);
                AddLine(items, new(lx + tile * 0.72f, topY - CapHeight - puff), new(lx + tile, topY - CapHeight), Stroke(capDark, 1.3f), LayerSurfaceHighlight - 0.5f);
                break;

            default:
                // Chiseled stone / sandstone rim.
                AddLine(items, new(lx, topY - CapHeight), new(lx + tile, topY - CapHeight), Stroke(capDark, 1.6f), LayerSurfaceHighlight - 0.4f);
                break;
        }

        // Bold top ink silhouette.
        AddLine(items, new(lx, topY), new(lx + tile, topY), InkStroke, LayerInkOutline);
    }

    private static void AddSideEdge(List<RenderGraphic> items, AreaPalette palette, float lx, float ly, float tile, bool isRight, bool grippable)
    {
        var edgeX = isRight ? lx + tile : lx;
        var trimX = isRight ? lx + tile - 5f : lx;
        var shade = Color4b.Lerp(palette.Ground, DeepShadow, isRight ? 0.28f : 0.14f);
        AddRect(items, trimX, ly, 5f, tile, shade, LayerEdgeShade);

        if (grippable)
        {
            var holdX = isRight ? lx + tile - 6.5f : lx + 0.5f;
            for (var i = 0; i < 2; i++)
            {
                var hy = ly + 5f + i * 14f;
                AddOutlinedRect(items, holdX, hy, 6f, 8f, GripColor, Ink, 1.5f, LayerFixtures);
                AddRect(items, holdX + 1f, hy + 5.5f, 4f, 1.8f, GripLight, LayerFixtures - 0.5f);
            }
        }

        AddLine(items, new(edgeX, ly), new(edgeX, ly + tile), InkStroke, LayerInkOutline);
    }

    private static void AddGroundTexture(
        List<RenderGraphic> items,
        string styleId,
        AreaPalette palette,
        float depthShade,
        int x,
        int y,
        float lx,
        float ly,
        float tile)
    {
        var seed = GrassPlacement.Seed(x, y);
        var baseColor = Color4b.Lerp(palette.Ground, DeepShadow, depthShade);
        var light = Color4b.Lerp(baseColor, Color4b.White, 0.11f);
        var dark = Color4b.Lerp(baseColor, DeepShadow, 0.22f);
        var lineStroke = Stroke(Color4b.Lerp(baseColor, DeepShadow, 0.36f), DetailInkWidth);

        switch (styleId)
        {
            case "area-town":
            case "area-graveyard":
                // Dressed ashlar stone courses (subtle mortar lines & varied stone values).
                var offset = (y & 1) == 0 ? 0f : tile * 0.5f;
                if ((seed % 3) == 0)
                {
                    AddRect(items, lx + 2f, ly + 2f, tile - 4f, tile * 0.44f, (seed & 4) == 0 ? light : dark, LayerGroundStrata);
                }
                AddLine(items, new(lx, ly + tile * 0.5f), new(lx + tile, ly + tile * 0.5f), lineStroke, LayerGroundDetail);
                AddLine(items, new(lx + offset, ly), new(lx + offset, ly + tile * 0.5f), lineStroke, LayerGroundDetail);
                break;

            case "area-mountain":
            case "area-snow":
                // Wide, natural angular cliff facets and sparse diagonal rock fissures.
                if ((seed % 5) == 0)
                {
                    var w = tile * (1.2f + (seed % 3) * 0.35f);
                    var h = tile * 0.62f;
                    var slant = ((seed >> 3) % 2 == 0) ? 9f : -9f;
                    AddPoly(items,
                    [
                        new(lx + 2f, ly + 4f),
                        new(lx + w, ly + 6f),
                        new(lx + w - 6f + slant * 0.4f, ly + h + 4f),
                        new(lx + 6f + slant * 0.4f, ly + h + 2f)
                    ], (seed & 8) == 0 ? light : dark, LayerGroundStrata);
                    AddLine(items, new(lx + 4f, ly + 5f), new(lx + w - 6f, ly + h + 1f), lineStroke, LayerGroundDetail);
                }
                else if ((seed % 7) == 2)
                {
                    AddLine(items, new(lx + 4f, ly + 6f), new(lx + tile - 4f, ly + tile - 10f), lineStroke, LayerGroundDetail);
                }
                break;

            case "area-desert":
                // Layered horizontal sandstone bands.
                if ((y & 1) == 0)
                {
                    AddRect(items, lx, ly + 6f, tile, 6f, light, LayerGroundStrata);
                }
                if ((seed % 4) == 0)
                {
                    AddRect(items, lx + 3f, ly + 19f, tile - 6f, 4f, dark, LayerGroundStrata);
                }
                break;

            case "area-orc-city":
            case "area-brute-camp":
                // Rough dark carved stone & slanted strata.
                if ((seed % 3) == 0)
                {
                    AddRect(items, lx + 2f, ly + 4f, tile - 4f, 10f, dark, LayerGroundStrata);
                    AddLine(items, new(lx + 2f, ly + 14f), new(lx + tile - 2f, ly + 14f), lineStroke, LayerGroundDetail);
                }
                break;

            default:
                // Plains, forest, swamp: organic soil strata and occasional embedded rounded pebbles.
                if ((seed % 4) == 0)
                {
                    var px = lx + 8f + (seed % 14);
                    var py = ly + 8f + ((seed >> 4) % 14);
                    var rx = 4.5f + ((seed >> 8) % 4);
                    var ry = 3f + ((seed >> 10) % 3);
                    items.Add(RenderGraphic.Shape(
                        Ellipse2D.Create(new(rx, ry)),
                        RenderMaterial2D.FromColors((seed & 1) == 0 ? dark : light, Color4b.Lerp(baseColor, DeepShadow, 0.42f), 1.1f),
                        LayerGroundDetail).Transformed(Similarity2D.FromTranslation(new(px, py))));
                }
                else if ((seed % 5) == 1)
                {
                    AddRect(items, lx + 2f, ly + 10f + (seed % 10), tile - 4f, 4f, dark, LayerGroundStrata);
                }
                break;
        }
    }

    private static void AddOneWayPlank(List<RenderGraphic> items, TerrainChunk chunk, int x, int y, float lx, float ly, float tile)
    {
        var hasLeft = chunk.GetTileKind(x - 1, y).IsOneWay();
        var hasRight = chunk.GetTileKind(x + 1, y).IsOneWay();
        var deckH = 10f;
        var topY = ly + tile;
        var bottomY = topY - deckH;
        var padL = hasLeft ? SeamOverlap : 0f;
        var padR = hasRight ? SeamOverlap : 0f;

        // Shadow underside beam & main wood deck.
        AddRect(items, lx - padL, bottomY, tile + padL + padR, deckH, WoodBase, LayerFixtures + 1f);
        AddRect(items, lx - padL, topY - 3.2f, tile + padL + padR, 3.2f, WoodLight, LayerFixtures + 0.5f);
        AddRect(items, lx - padL, bottomY, tile + padL + padR, 2.5f, WoodDark, LayerFixtures + 0.5f);

        // Timber plank seam + iron bolt rivets.
        if ((x & 1) == 0)
        {
            AddLine(items, new(lx + tile * 0.5f, bottomY + 1f), new(lx + tile * 0.5f, topY - 1f), Stroke(WoodDark, 1.3f), LayerFixtures);
        }

        if (!hasLeft || !hasRight)
        {
            var rivetX = !hasLeft ? lx + 5f : lx + tile - 5f;
            items.Add(RenderGraphic.Shape(Circle2D.Create(2f), RenderMaterial2D.FromColors(RivetColor, Ink, 1f), LayerFixtures - 0.5f)
                .Transformed(Similarity2D.FromTranslation(new(rivetX, bottomY + deckH * 0.5f))));
        }

        // Bold ink frame on top, bottom, and exposed plank ends.
        AddLine(items, new(lx, topY), new(lx + tile, topY), InkStroke, LayerInkOutline);
        AddLine(items, new(lx, bottomY), new(lx + tile, bottomY), ThinInkStroke, LayerInkOutline);
        if (!hasLeft) AddLine(items, new(lx, bottomY), new(lx, topY), InkStroke, LayerInkOutline);
        if (!hasRight) AddLine(items, new(lx + tile, bottomY), new(lx + tile, topY), InkStroke, LayerInkOutline);
    }

    private static void AddLadder(List<RenderGraphic> items, TerrainChunk chunk, int x, int y, float lx, float ly, float tile)
    {
        var railW = 4.5f;
        var leftRailX = lx + 4.5f;
        var rightRailX = lx + tile - 4.5f - railW;

        // Vertical rails.
        AddOutlinedRect(items, leftRailX, ly, railW, tile, WoodBase, Ink, 1.6f, LayerFixtures + 1f);
        AddOutlinedRect(items, rightRailX, ly, railW, tile, WoodBase, Ink, 1.6f, LayerFixtures + 1f);
        AddRect(items, leftRailX + 0.8f, ly, 1.4f, tile, WoodLight, LayerFixtures + 0.6f);
        AddRect(items, rightRailX + 0.8f, ly, 1.4f, tile, WoodLight, LayerFixtures + 0.6f);

        // Two wooden rungs per tile.
        for (var i = 0; i < 2; i++)
        {
            var ry = ly + 6f + i * 15f;
            AddOutlinedRect(items, leftRailX + railW - 1f, ry, rightRailX - leftRailX - railW + 2f, 4.2f, WoodLight, Ink, 1.4f, LayerFixtures);
        }

        // Top rail cap if this is the top of the ladder.
        if (!chunk.GetTileKind(x, y + 1).IsLadder())
        {
            AddOutlinedRect(items, leftRailX - 1f, ly + tile - 3.5f, railW + 2f, 3.5f, WoodLight, Ink, 1.4f, LayerFixtures - 0.5f);
            AddOutlinedRect(items, rightRailX - 1f, ly + tile - 3.5f, railW + 2f, 3.5f, WoodLight, Ink, 1.4f, LayerFixtures - 0.5f);
        }
    }

    private static void AddSpikes(List<RenderGraphic> items, float lx, float ly, float tile)
    {
        var count = 2;
        var width = tile / count;
        var height = tile * 0.78f;
        for (var i = 0; i < count; i++)
        {
            var bx = lx + i * width;
            var mid = bx + width * 0.5f;
            AddPoly(items, [new(bx + 1f, ly), new(mid, ly), new(mid, ly + height)], SpikeMetal, LayerFixtures + 0.5f);
            AddPoly(items, [new(mid, ly), new(bx + width - 1f, ly), new(mid, ly + height)], SpikeShade, LayerFixtures + 0.5f);
            AddPoly(items, [new(bx + width * 0.34f, ly + height * 0.55f), new(mid, ly + height * 0.55f), new(mid, ly + height)], SpikeTip, LayerFixtures);
            items.Add(RenderGraphic.Path(
                [new(bx + 1f, ly), new(mid, ly + height), new(bx + width - 1f, ly)],
                ThinInkStroke, LayerInkOutline, closed: true));
        }
    }

    private static float SubsurfaceShade(TerrainChunk chunk, int x, int y)
    {
        if (!chunk.IsSolid(x, y + 1)) return 0f;
        if (!chunk.IsSolid(x, y + 2)) return 0.07f;
        if (!chunk.IsSolid(x, y + 3)) return 0.14f;
        return 0.2f;
    }

    private static int? PlateauAt(WorldPlan? plan, int x)
    {
        if (plan is null) return null;
        foreach (var zone in plan.Zones)
        {
            if (x >= zone.Left && x < zone.Left + zone.Width) return zone.Plateau;
        }
        return null;
    }

    private static Color4b GroundFillAt(WorldPlan? plan, string id, int x, int y, float depthShade)
    {
        var baseGround = AreaPalette.BlendAt(plan, x + 0.5f, id, y).Ground;
        if (id == "area-town" && PlateauAt(plan, x) is { } plateau)
        {
            if (y >= plateau)
            {
                // Elevated castle walls & towers read as crisp cut stone above street level.
                baseGround = Color4b.Lerp(baseGround, CastleStone, 0.58f);
            }
            else if (y < plateau - 11)
            {
                // Deep underground sewer rock transitions smoothly into damp mossy slate-stone below the cellar.
                var sewerT = Math.Clamp((plateau - 11 - y) / 10f, 0f, 1f);
                baseGround = Color4b.Lerp(baseGround, SewerRock, sewerT * 0.78f);
            }
        }
        return Color4b.Lerp(baseGround, DeepShadow, depthShade);
    }

    private static void AddRect(List<RenderGraphic> items, float x, float y, float w, float h, Color4b fill, float layer)
    {
        if (w <= 0f || h <= 0f) return;
        items.Add(RenderGraphic.Shape(
            AxisAlignedRectangle2D.FromSize(new Vector2f(w, h)),
            RenderMaterial2D.FromColors(fill),
            layer).Transformed(Similarity2D.FromTranslation(new(x + w * 0.5f, y + h * 0.5f))));
    }

    private static void AddOutlinedRect(List<RenderGraphic> items, float x, float y, float w, float h, Color4b fill, Color4b outline, float width, float layer)
    {
        if (w <= 0f || h <= 0f) return;
        items.Add(RenderGraphic.Shape(
            AxisAlignedRectangle2D.FromSize(new Vector2f(w, h)),
            RenderMaterial2D.FromColors(fill, outline, width),
            layer).Transformed(Similarity2D.FromTranslation(new(x + w * 0.5f, y + h * 0.5f))));
    }

    private static void AddPoly(List<RenderGraphic> items, ImmutableArray<Vector2f> points, Color4b fill, float layer) =>
        items.Add(RenderGraphic.Shape(ConvexPolygon2D.Create(points), RenderMaterial2D.FromColors(fill), layer));

    private static void AddTrap(
        List<RenderGraphic> items,
        float x0,
        float x1,
        float bottom0,
        float bottom1,
        float top0,
        float top1,
        Color4b fill,
        float layer)
    {
        if (x1 - x0 <= 0.25f) return;
        var leftH = top0 - bottom0;
        var rightH = top1 - bottom1;
        if (leftH <= 0.25f && rightH <= 0.25f) return;
        if (leftH <= 0.25f)
        {
            AddPoly(items, [new(x0, bottom0), new(x1, bottom1), new(x1, top1)], fill, layer);
        }
        else if (rightH <= 0.25f)
        {
            AddPoly(items, [new(x0, bottom0), new(x1, bottom1), new(x0, top0)], fill, layer);
        }
        else
        {
            AddPoly(items, [new(x0, bottom0), new(x1, bottom1), new(x1, top1), new(x0, top0)], fill, layer);
        }
    }

    private static void AddLine(List<RenderGraphic> items, Vector2f a, Vector2f b, RenderMaterial2D stroke, float layer) =>
        items.Add(RenderGraphic.Path([a, b], stroke, layer));

    private static RenderMaterial2D Stroke(Color4b color, float width) =>
        new() { DirectFill = color, StrokeWidth = width };
}
