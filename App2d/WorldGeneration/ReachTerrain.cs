using App2d.Core.Tiles;
using App2d.Simulation.Player;

namespace App2d.WorldGeneration;

/// <summary>A collision box of the terrain, in world units. Only the top of a plank stops anything.</summary>
internal readonly record struct ReachBox(float Left, float Bottom, float Right, float Top, bool IsPlank, bool IsGrip);

/// <summary>
/// A grid as the player meets it: where it can stand or hang, and the same collision boxes that the running game makes of the
/// tiles. The boxes matter, not only the cells: the real player notices where two of them meet, on a floor and on a wall.
/// </summary>
internal sealed class ReachTerrain
{
    private readonly ReachGrid _grid;
    private readonly int _headroom;
    private readonly float _bodyWidth;
    private readonly ReachBox[] _boxes;
    /// <summary>The boxes of the cells that have more than one, where branches pass through rock or each other.</summary>
    private readonly List<int[]> _shared = [];
    // Column by column, because a body is much taller than it is wide. A cell has the number of its box, -1 for none, or -2 and
    // below for a place in the list above.
    private readonly int[] _boxAt;
    private readonly byte[] _clear;
    private readonly bool[] _stand;
    private readonly bool[] _hang;

    public ReachTerrain(ReachGrid grid, Traversal traversal)
    {
        _grid = grid;
        _headroom = traversal.StandingPassageTiles;
        _bodyWidth = traversal.PlayerColliderSize.X;
        TileSize = traversal.TileSize;
        Left = grid.Left;
        Right = grid.Left + grid.Width;
        Height = grid.Height;
        _boxAt = new int[grid.Width * grid.Height];
        _clear = new byte[_boxAt.Length];
        _stand = new bool[_boxAt.Length];
        _hang = new bool[_boxAt.Length];
        Array.Fill(_boxAt, -1);
        var boxes = new List<ReachBox>();
        AddTiles(boxes);
        AddBranches(boxes);
        _boxes = [.. boxes];
        HasGrips = boxes.Exists(box => box.IsGrip);
        Parallel.For(Left, Right, MeasureColumn);
    }

    public float TileSize { get; }
    public int Left { get; }
    /// <summary>The first column past the grid.</summary>
    public int Right { get; }
    public int Height { get; }
    public bool HasGrips { get; }

    public bool CanStand(int x, int y) => Contains(x, y) && _stand[Index(x, y)];

    /// <summary>
    /// Whether the floor goes on from a place to stand to the one on its right. Two branches can each carry the middle of their
    /// own cell and still leave a gap between them that the body falls through.
    /// </summary>
    public bool IsJoined(int x, int y)
    {
        var (end, start) = (float.NegativeInfinity, float.PositiveInfinity);
        foreach (var number in BoxesAt(x, y - 1))
        {
            end = Carries(_boxes[number], x) ? MathF.Max(end, _boxes[number].Right) : end;
        }

        foreach (var number in BoxesAt(x + 1, y - 1))
        {
            start = Carries(_boxes[number], x + 1) ? MathF.Min(start, _boxes[number].Left) : start;
        }

        return start - end < _bodyWidth;
    }

    /// <summary>Whether the cell is a rung with room for the body.</summary>
    public bool CanHang(int x, int y) => Contains(x, y) && _hang[Index(x, y)];

    public bool HasRoom(int x, int y)
    {
        for (var row = y; row < y + _headroom; row++)
        {
            if ((_grid[x, row] & (ReachCell.Solid | ReachCell.Spikes)) != 0)
            {
                return false;
            }
        }

        return true;
    }

    public bool HasSpikes(int x, int y) => (_grid[x, y] & ReachCell.Spikes) != 0;

    public bool IsPlank(int x, int y) => (_grid[x, y] & (ReachCell.Solid | ReachCell.Plank)) == ReachCell.Plank;

    public bool IsRung(int x, int y) => (_grid[x, y] & (ReachCell.Solid | ReachCell.Ladder)) == ReachCell.Ladder;

    /// <summary>The row above the highest rung of the ladder that passes through a cell.</summary>
    public int LadderTop(int x, int y)
    {
        while (IsRung(x, y))
        {
            y++;
        }

        return y;
    }

    /// <summary>Whether some rows of a column hold neither a box nor spikes. The rows above the grid never do.</summary>
    public bool IsClear(int x, int bottom, int top) => bottom >= Height || _clear[Index(x, bottom)] > top - bottom;

    /// <summary>The numbers of the boxes in a cell.</summary>
    public ReadOnlySpan<int> BoxesAt(int x, int y)
    {
        if (y < 0 || y >= Height)
        {
            return [];
        }

        var index = Index(x, y);
        return _boxAt[index] switch
        {
            -1 => [],
            < -1 and var place => _shared[-2 - place],
            _ => _boxAt.AsSpan(index, 1),
        };
    }

    public ref readonly ReachBox Box(int number) => ref _boxes[number];

    /// <summary>Whether a box is under a body in the middle of a column.</summary>
    private bool Carries(in ReachBox box, int x)
    {
        var middle = (x + 0.5f) * TileSize;
        return box.Left < middle + (_bodyWidth / 2f) && box.Right > middle - (_bodyWidth / 2f);
    }

    private bool Contains(int x, int y) => x >= Left && x < Right && y >= 0 && y < Height;

    private int Index(int x, int y) => ((x - Left) * Height) + y;

    private void AddTiles(List<ReachBox> boxes)
    {
        var size = _grid.ChunkSize;
        var chunk = new List<TileCellRectangle2D>();
        for (var left = Left; left < Right; left = Math.Min(Right, ((left / size) + 1) * size))
        {
            for (var bottom = 0; bottom < Height; bottom += size)
            {
                var (x0, y0) = (left, bottom);
                chunk.Clear();
                TileRectangleMesher2D.Mesh(Math.Min(Right - left, size - (left % size)), Math.Min(Height - bottom, size), (x, y) => KindAt(x0 + x, y0 + y), chunk);
                foreach (var cells in chunk)
                {
                    var (x, y) = (left + cells.X, bottom + cells.Y);
                    Mark(x, x + cells.Width, y, y + cells.Height, boxes.Count);
                    boxes.Add(new(x * TileSize, y * TileSize, (x + cells.Width) * TileSize, (y + cells.Height) * TileSize, cells.Kind.IsOneWay(), cells.Kind.IsGrippable()));
                }
            }
        }
    }

    private void AddBranches(List<ReachBox> boxes)
    {
        foreach (var branch in _grid.Branches)
        {
            Mark(Math.Max(Left, (int)MathF.Floor(branch.Left)), Math.Min(Right, (int)MathF.Ceiling(branch.Right)), branch.Row, branch.Row + 1, boxes.Count);
            boxes.Add(new(branch.Left * TileSize, branch.Row * TileSize, branch.Right * TileSize, (branch.Row + 1) * TileSize, IsPlank: true, IsGrip: false));
        }
    }

    private void Mark(int left, int right, int bottom, int top, int number)
    {
        for (var x = left; x < right; x++)
        {
            for (var y = bottom; y < top; y++)
            {
                var others = BoxesAt(x, y);
                var index = Index(x, y);
                if (others.IsEmpty)
                {
                    _boxAt[index] = number;
                    continue;
                }

                _shared.Add([.. others, number]);
                _boxAt[index] = -1 - _shared.Count;
            }
        }
    }

    private TileKind2D KindAt(int x, int y)
    {
        var cell = _grid[x, y];
        return (cell & ReachCell.Solid) != 0 ? (cell & ReachCell.Ladder) != 0 ? TileKind2D.Solid | TileKind2D.Grippable : TileKind2D.Solid
            : (cell & ReachCell.Plank) != 0 && !_grid.IsBranch(x, y) ? TileKind2D.OneWay
            : TileKind2D.Empty;
    }

    private void MeasureColumn(int x)
    {
        var clear = byte.MaxValue;
        for (var y = Height - 1; y >= 0; y--)
        {
            var index = Index(x, y);
            clear = _boxAt[index] != -1 || HasSpikes(x, y) ? (byte)0 : (byte)Math.Min(byte.MaxValue, clear + 1);
            _clear[index] = clear;
            if (!HasRoom(x, y))
            {
                continue;
            }

            // Row 0 has no floor: what falls out of the grid comes back at the last save point.
            _stand[index] = y > 0 && (_grid[x, y - 1] & (ReachCell.Solid | ReachCell.Plank)) != 0;
            _hang[index] = IsRung(x, y);
        }
    }
}
