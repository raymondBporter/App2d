using App2d.Core.Geometry.Primitives;
using App2d.Core.Grids;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Views.Level;

internal sealed class TerrainVisualFactory(IChunkedTileMap2D tileMap, TerrainTilesetResolver tilesets)
{
    private readonly IChunkedTileMap2D _tileMap = Ensure.RequireNotNull(tileMap);
    private readonly TerrainTilesetResolver _tilesets = Ensure.RequireNotNull(tilesets);
    private readonly GridGeometry2D _gridGeometry = tileMap.GridGeometry;

    public List<WorldObject2D> CreateSolidFill(Rect2f bounds)
    {
        var cells = new GridCellRange2D(
            new(WorldToTileX(bounds.Min.X), WorldToTileY(bounds.Min.Y)),
            new(WorldToTileX(bounds.Max.X) - 1, WorldToTileY(bounds.Max.Y) - 1));
        return MergeCells(cells, _tilesets.GetTileset, (tileset, area) => tileset.CreateSolidFill(area));
    }

    /// <summary>
    /// The chunk's back walls, whatever stands in front of them, then the ink lines where they face the sky, so that a post or
    /// a window frame reads as built and not as a piece cut out of a cave. <paramref name="catalog"/> is in the order of the
    /// map's tilesets.
    /// </summary>
    public List<WorldObject2D> CreateBackWalls(TileChunk2D chunk, IReadOnlyList<TerrainTileset> catalog)
    {
        var start = new Vector2i(chunk.X * _tileMap.ChunkSize, chunk.Y * _tileMap.ChunkSize);
        var cells = new GridCellRange2D(start, new(
            Math.Min(start.X + _tileMap.ChunkSize, _tileMap.Width) - 1,
            Math.Min(start.Y + _tileMap.ChunkSize, _tileMap.Height) - 1));
        var visuals = MergeCells(cells, (x, y) => _tileMap.GetBackWall(x, y) is var wall && wall != 0 ? catalog[wall - 1] : null,
            (tileset, area) => tileset.CreateBackWall(area));
        for (var y = cells.Minimum.Y; y <= cells.Maximum.Y; y++)
        {
            for (var x = cells.Minimum.X; x <= cells.Maximum.X; x++)
            {
                if (_tileMap.GetBackWall(x, y) is var wall && wall != 0)
                {
                    AddBackWallEdges(visuals, catalog[wall - 1], x, y);
                }
            }
        }

        return visuals;
    }

    private void AddBackWallEdges(List<WorldObject2D> visuals, TerrainTileset tileset, int x, int y)
    {
        Add(x, y + 1, TileSurface2D.Top);
        Add(x + 1, y, TileSurface2D.Right);
        Add(x, y - 1, TileSurface2D.Bottom);
        Add(x - 1, y, TileSurface2D.Left);

        void Add(int besideX, int besideY, TileSurface2D side)
        {
            // Terrain draws its own edge against the wall.
            if (!_tileMap.IsSolid(besideX, besideY) && _tileMap.GetBackWall(besideX, besideY) == 0)
            {
                visuals.Add(tileset.CreateBackWallEdge(GetTileBounds(x, y), side));
            }
        }
    }

    /// <summary>One visual for each rectangle of cells with the same tileset: equal runs in rows above each other are joined.</summary>
    private List<WorldObject2D> MergeCells(GridCellRange2D cells, Func<int, int, TerrainTileset?> tilesetAt, Func<TerrainTileset, Rect2f, WorldObject2D> create)
    {
        var visuals = new List<WorldObject2D>();
        var activeRuns = new Dictionary<FillRun, int>();
        var endY = cells.Maximum.Y + 1;

        for (var y = cells.Minimum.Y; y < endY; y++)
        {
            var rowRuns = GetFillRuns(cells.Minimum.X, cells.Maximum.X + 1, y, tilesetAt);
            foreach (var active in activeRuns.ToArray())
            {
                if (rowRuns.Contains(active.Key))
                {
                    continue;
                }

                Add(active.Key, active.Value, y);
                activeRuns.Remove(active.Key);
            }

            foreach (var run in rowRuns)
            {
                activeRuns.TryAdd(run, y);
            }
        }

        foreach (var active in activeRuns)
        {
            Add(active.Key, active.Value, endY);
        }

        return visuals;

        void Add(FillRun run, int startY, int afterY)
        {
            var area = new GridCellRange2D(new(run.StartX, startY), new(run.EndX - 1, afterY - 1));
            visuals.Add(create(run.Tileset, _gridGeometry.GetBounds(area)));
        }
    }

    private static HashSet<FillRun> GetFillRuns(int startX, int endX, int y, Func<int, int, TerrainTileset?> tilesetAt)
    {
        var runs = new HashSet<FillRun>();
        var runStartX = startX;
        while (runStartX < endX)
        {
            var tileset = tilesetAt(runStartX, y);
            var runEndX = runStartX + 1;
            while (runEndX < endX && ReferenceEquals(tileset, tilesetAt(runEndX, y)))
            {
                runEndX++;
            }

            if (tileset is not null)
            {
                runs.Add(new FillRun(runStartX, runEndX, tileset));
            }

            runStartX = runEndX;
        }

        return runs;
    }

    public List<WorldObject2D> CreateSurfaceVisuals(TileChunk2D chunk)
    {
        var visuals = new List<WorldObject2D>();
        var startX = chunk.X * _tileMap.ChunkSize;
        var startY = chunk.Y * _tileMap.ChunkSize;
        var endX = Math.Min(startX + _tileMap.ChunkSize, _tileMap.Width);
        var endY = Math.Min(startY + _tileMap.ChunkSize, _tileMap.Height);

        for (var y = startY; y < endY; y++)
        {
            for (var x = startX; x < endX; x++)
            {
                var kind = _tileMap.GetTileKind(x, y);
                if (kind.IsSlope()) continue;
                if ((kind.IsLadder() || kind.IsSpikes()) && _tilesets.GetTileset(x, y) is { Palette: not null } style)
                {
                    style.AddDetails(visuals, GetTileBounds(x, y), kind);
                    continue;
                }
                if (kind.IsLadder())
                {
                    visuals.Add(_tilesets.GetTileset(x, y).CreateLadder(
                        GetTileBounds(x, y), !_tileMap.GetTileKind(x, y + 1).IsLadder()));
                    continue;
                }
                if (kind.IsSpikes())
                {
                    var spikeBounds = GetTileBounds(x, y);
                    visuals.Add(_tilesets.GetTileset(x, y).CreateSpikes(spikeBounds, GetSpikePart(x, y)));
                    continue;
                }

                if (kind.IsOneWay())
                {
                    var oneWayBounds = GetTileBounds(x, y);
                    visuals.Add(_tilesets.GetTileset(x, y).CreateOneWay(oneWayBounds, GetOneWayPart(x, y)));
                    continue;
                }

                var surfaces = _tileMap.GetExposedSurfaces(x, y);
                if (surfaces == TileSurface2D.None)
                {
                    continue;
                }

                var tileset = _tilesets.GetTileset(x, y);
                var tileBounds = GetTileBounds(x, y);
                var grippable = kind.IsGrippable();
                if (surfaces.HasFlag(TileSurface2D.Top))
                {
                    visuals.Add(tileset.CreateSurface(tileBounds, TileSurface2D.Top, inside: _tileMap.GetBackWall(x, y + 1) != 0));
                }

                if (surfaces.HasFlag(TileSurface2D.Right))
                {
                    visuals.Add(tileset.CreateSurface(tileBounds, TileSurface2D.Right, grippable));
                }

                if (surfaces.HasFlag(TileSurface2D.Bottom))
                {
                    visuals.Add(tileset.CreateSurface(tileBounds, TileSurface2D.Bottom));
                }

                if (surfaces.HasFlag(TileSurface2D.Left))
                {
                    visuals.Add(tileset.CreateSurface(tileBounds, TileSurface2D.Left, grippable));
                }
            }
        }

        for (var y = startY; y < endY; y++)
        {
            for (var x = startX; x < endX; x++)
            {
                if (_tileMap.GetTileKind(x, y).IsSlope()) continue;
                var corners = _tileMap.GetCorners(x, y);
                if (corners == TileCorner2D.None)
                {
                    continue;
                }

                AddCornerVisuals(visuals, x, y, GetTileBounds(x, y), corners);
            }
        }

        return visuals;
    }

    private void AddCornerVisuals(List<WorldObject2D> visuals, int tileX, int tileY, Rect2f tileBounds, TileCorner2D corners)
    {
        var tileset = _tilesets.GetTileset(tileX, tileY);
        if (corners.HasFlag(TileCorner2D.OuterTopRight))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.OuterTopRight));
        }

        if (corners.HasFlag(TileCorner2D.OuterBottomRight))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.OuterBottomRight));
        }

        if (corners.HasFlag(TileCorner2D.OuterBottomLeft))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.OuterBottomLeft));
        }

        if (corners.HasFlag(TileCorner2D.OuterTopLeft))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.OuterTopLeft));
        }

        if (corners.HasFlag(TileCorner2D.InnerTopRight))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.InnerTopRight));
        }

        if (corners.HasFlag(TileCorner2D.InnerBottomRight))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.InnerBottomRight));
        }

        if (corners.HasFlag(TileCorner2D.InnerBottomLeft))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.InnerBottomLeft));
        }

        if (corners.HasFlag(TileCorner2D.InnerTopLeft))
        {
            visuals.Add(tileset.CreateCorner(tileBounds, TileCorner2D.InnerTopLeft));
        }
    }

    private OneWayTilePart GetOneWayPart(int x, int y)
    {
        var hasLeft = x > 0 &&
            _tilesets.UsesSameTileset(x, y, x - 1, y) &&
            _tileMap.GetTileKind(x - 1, y).IsOneWay();
        var hasRight = x < _tileMap.Width - 1 &&
            _tilesets.UsesSameTileset(x, y, x + 1, y) &&
            _tileMap.GetTileKind(x + 1, y).IsOneWay();
        return (hasLeft, hasRight) switch
        {
            (false, false) => OneWayTilePart.Standalone,
            (false, true) => OneWayTilePart.Left,
            (true, false) => OneWayTilePart.Right,
            _ => OneWayTilePart.Middle
        };
    }

    private SpikeTilePart GetSpikePart(int x, int y)
    {
        var hasLeft = x > 0 &&
            _tilesets.UsesSameTileset(x, y, x - 1, y) &&
            _tileMap.GetTileKind(x - 1, y).IsSpikes();
        var hasRight = x < _tileMap.Width - 1 &&
            _tilesets.UsesSameTileset(x, y, x + 1, y) &&
            _tileMap.GetTileKind(x + 1, y).IsSpikes();
        return (hasLeft, hasRight) switch
        {
            (false, false) => SpikeTilePart.Standalone,
            (false, true) => SpikeTilePart.Left,
            (true, false) => SpikeTilePart.Right,
            _ => SpikeTilePart.Middle
        };
    }

    private Rect2f GetTileBounds(int x, int y) =>
        _gridGeometry.GetCellBounds(new Vector2i(x, y));

    private int WorldToTileX(float worldX) => (int)MathF.Round((worldX - _gridGeometry.Origin.X) / _gridGeometry.CellSize.Width);

    private int WorldToTileY(float worldY) => (int)MathF.Round((worldY - _gridGeometry.Origin.Y) / _gridGeometry.CellSize.Height);

    private readonly record struct FillRun(int StartX, int EndX, TerrainTileset Tileset);
}
