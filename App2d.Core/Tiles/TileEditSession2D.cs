using App2d.Core.Validation;

namespace App2d.Core.Tiles;

/// <summary>Which half of a cell painting changes: the tile with its tileset, or the back wall behind it.</summary>
public enum TileBrush
{
    Tile,
    BackWall
}

/// <summary>
/// The editable core of the tile painter: strokes, undo, and which chunks a stroke's data
/// touched. Knows nothing about input, cameras, rendering or storage.
/// </summary>
public sealed class TileEditSession2D(EditableTileMap2D map)
{
    private static readonly (int X, int Y)[] Sides = [(-1, 0), (1, 0), (0, -1), (0, 1)];
    private static readonly (int X, int Y)[] Corners = [(-1, -1), (1, -1), (-1, 1), (1, 1)];

    private readonly EditableTileMap2D _map = Ensure.RequireNotNull(map);
    private readonly List<TileEdit2D> _currentStroke = [];
    private readonly List<TileEdit2D[]> _undoStack = [];

    public bool IsStrokeActive { get; private set; }
    public int UndoCount => _undoStack.Count;

    public void BeginStroke()
    {
        _currentStroke.Clear();
        IsStrokeActive = true;
    }

    /// <summary>
    /// Paints the brush's half of one cell as one undoable value and keeps the other half. Out-of-bounds coordinates and
    /// writes that would not change the cell are ignored, so a drag over unchanged tiles records nothing to undo.
    /// Rock without a wall behind it that gives way to something else takes the wall from beside it: a cave goes on where one
    /// digs, instead of showing the sky.
    /// </summary>
    public void Paint(int x, int y, TileCell2D cell, TileBrush brush)
    {
        Ensure.ThrowIf(!IsStrokeActive, "Begin a stroke before painting.");

        if (x < 0 || x >= _map.Width || y < 0 || y >= _map.Height)
        {
            return;
        }

        var before = _map.GetTile(x, y);
        var tile = Brushed(before, cell, brush);
        if (before.Kind.IsSolid() && !tile.Kind.IsSolid() && !tile.HasBackWall)
        {
            tile = new(tile.Kind, tile.TilesetIndex, BackWallBeside(x, y));
        }

        Write(x, y, tile);
    }

    /// <summary>
    /// The wall behind the first neighbour through which one can be seen, or 0. The corners count only for a tile with rock
    /// on all four sides, which a slanted stroke leaves between two tiles: any other one lies at the open sky.
    /// </summary>
    private byte BackWallBeside(int x, int y)
    {
        var isBuried = true;
        foreach (var (stepX, stepY) in Sides)
        {
            var next = _map.GetTile(x + stepX, y + stepY);
            if (next.Kind.IsSolid())
            {
                continue;
            }

            if (next.HasBackWall)
            {
                return next.BackWall;
            }

            isBuried = false;
        }

        if (!isBuried)
        {
            return 0;
        }

        foreach (var (stepX, stepY) in Corners)
        {
            var next = _map.GetTile(x + stepX, y + stepY);
            if (!next.Kind.IsSolid() && next.HasBackWall)
            {
                return next.BackWall;
            }
        }

        return 0;
    }

    private void Write(int x, int y, TileCell2D tile)
    {
        var before = _map.GetTile(x, y);
        if (before == tile)
        {
            return;
        }

        _map.SetTile(x, y, tile);
        _currentStroke.Add(new TileEdit2D(x, y, before, tile));
    }

    private static TileCell2D Brushed(TileCell2D tile, TileCell2D cell, TileBrush brush) => brush == TileBrush.Tile
        ? new TileCell2D(cell.Kind, cell.TilesetIndex, tile.BackWall)
        : new TileCell2D(tile.Kind, tile.TilesetIndex, cell.BackWall);

    /// <summary>
    /// Paints every tile on the line between two tile coordinates, so a fast mouse drag
    /// leaves no gaps between sampled positions.
    /// </summary>
    public void PaintLine(int fromX, int fromY, int toX, int toY, TileCell2D cell, TileBrush brush) => PaintLine(fromX, fromY, toX, toY, (x, y) => Paint(x, y, cell, brush));

    private void PaintLine(int fromX, int fromY, int toX, int toY, Action<int, int> paint)
    {
        Ensure.ThrowIf(!IsStrokeActive, "Begin a stroke before painting.");

        var deltaX = Math.Abs(toX - fromX);
        var deltaY = Math.Abs(toY - fromY);
        var stepX = fromX < toX ? 1 : -1;
        var stepY = fromY < toY ? 1 : -1;
        var error = deltaX - deltaY;

        var x = fromX;
        var y = fromY;
        while (true)
        {
            paint(x, y);
            if (x == toX && y == toY)
            {
                return;
            }

            var doubledError = error * 2;
            if (doubledError > -deltaY)
            {
                error -= deltaY;
                x += stepX;
            }

            if (doubledError < deltaX)
            {
                error += deltaX;
                y += stepY;
            }
        }
    }

    /// <summary>
    /// Replaces one four-way-connected region of cells that look the same. Non-empty cells match in kind, tileset and back
    /// wall; empty ones only in their back wall, because their retained tileset is invisible. The brush says which half of
    /// each cell in the region is replaced.
    /// </summary>
    public void FloodFill(int startX, int startY, TileCell2D replacement, TileBrush brush)
    {
        Ensure.ThrowIf(!IsStrokeActive, "Begin a stroke before filling.");
        if (startX < 0 || startX >= _map.Width || startY < 0 || startY >= _map.Height)
        {
            return;
        }

        var target = _map.GetTile(startX, startY);
        if (FloodCellsMatch(target, Brushed(target, replacement, brush)))
        {
            return;
        }

        var visited = new bool[_map.Width * _map.Height];
        var pending = new Queue<(int X, int Y)>();
        pending.Enqueue((startX, startY));

        while (pending.Count > 0)
        {
            var (x, y) = pending.Dequeue();
            if (x < 0 || x >= _map.Width || y < 0 || y >= _map.Height)
            {
                continue;
            }

            var index = y * _map.Width + x;
            if (visited[index])
            {
                continue;
            }

            visited[index] = true;

            if (!FloodCellsMatch(_map.GetTile(x, y), target))
            {
                continue;
            }

            Paint(x, y, replacement, brush);
            pending.Enqueue((x - 1, y));
            pending.Enqueue((x + 1, y));
            pending.Enqueue((x, y - 1));
            pending.Enqueue((x, y + 1));
        }
    }

    /// <summary>
    /// Ends the stroke and returns the chunks whose tile DATA changed — the chunks that
    /// must be persisted. This is deliberately narrower than the chunks whose appearance
    /// changed: painting near a chunk border dirties neighbours visually, but their stored
    /// tiles are untouched.
    /// </summary>
    public IReadOnlyCollection<TileChunk2D> EndStroke()
    {
        Ensure.ThrowIf(!IsStrokeActive, "No stroke is in progress.");
        IsStrokeActive = false;

        if (_currentStroke.Count == 0)
        {
            return [];
        }

        _undoStack.Add([.. _currentStroke]);
        var chunks = CollectChunks(_currentStroke);
        _currentStroke.Clear();
        return chunks;
    }

    /// <summary>
    /// Reverts the most recent stroke by replaying its previous values through the same
    /// paint path, so invalidation and persistence behave identically to painting.
    /// </summary>
    public IReadOnlyCollection<TileChunk2D> Undo()
    {
        Ensure.ThrowIf(IsStrokeActive, "Finish the stroke before undoing.");
        if (_undoStack.Count == 0)
        {
            return [];
        }

        var stroke = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);

        BeginStroke();
        for (var index = stroke.Length - 1; index >= 0; index--)
        {
            var edit = stroke[index];
            Write(edit.X, edit.Y, edit.Before);
        }

        IsStrokeActive = false;
        var chunks = CollectChunks(_currentStroke);
        _currentStroke.Clear();
        return chunks;
    }

    private HashSet<TileChunk2D> CollectChunks(List<TileEdit2D> edits)
    {
        var chunks = new HashSet<TileChunk2D>();
        foreach (var edit in edits)
        {
            chunks.Add(_map.TileToChunk(edit.X, edit.Y));
        }

        return chunks;
    }

    private static bool FloodCellsMatch(TileCell2D first, TileCell2D second) =>
        first.Kind == second.Kind && first.BackWall == second.BackWall &&
        (first.Kind == TileKind2D.Empty || first.TilesetIndex == second.TilesetIndex);

    private readonly record struct TileEdit2D(int X, int Y, TileCell2D Before, TileCell2D After);
}
