using App2d.Core.Validation;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.WorldGeneration;

internal enum ReachMoveKind { Walk, Fall, Jump, Drop, Climb }

/// <summary>
/// What the player's hands do. A run-up needs the tile behind the start to be floor too. Times are seconds after take-off, and
/// jump is held until landing.
/// </summary>
internal readonly record struct JumpScript(bool RunUp, float SteerFrom, float SteerUntil)
{
    public bool Steers(float seconds) => seconds >= SteerFrom && seconds < SteerUntil;
}

internal readonly record struct ReachMove(Vector2i From, Vector2i To, ReachMoveKind Kind, int Direction, JumpScript Script);

/// <summary>A floor in tiles: its first column, the row the feet stand in, and how long it is.</summary>
internal readonly record struct FloorSpan(int X, int Y, int Length);

/// <summary>
/// Which places the player can get to. It tries a fixed set of moves from every place to stand and every rung of a ladder, with
/// a single jump only: a double jump, a wall with handholds or a moving platform may help the player, but nothing may need one.
/// </summary>
internal sealed class ReachCheck
{
    private static readonly JumpScript Hold = new(false, 0f, float.PositiveInfinity);
    private static readonly JumpScript LetGo = new(false, 0f, 0f);
    private static readonly ImmutableArray<JumpScript> Jumps =
    [
        new(true, 0f, float.PositiveInfinity), new(true, 0f, 0.10f), new(true, 0f, 0.25f),
        Hold, new(false, 0.22f, float.PositiveInfinity), new(false, 0.42f, float.PositiveInfinity),
    ];

    private readonly ReachTerrain _terrain;
    private readonly ReachMove[] _moves;

    public ReachCheck(Traversal traversal, ReachGrid grid)
    {
        Ensure.NotNull(traversal);
        Ensure.ThrowIf(traversal.PlayerColliderCenterOffsetX != 0f, "The check knows only a body that turns around its own middle.", nameof(traversal));
        Grid = Ensure.RequireNotNull(grid);
        _terrain = new(grid, traversal);
        var columns = new List<ReachMove>[grid.Width];
        Parallel.For(0, grid.Width, () => new ReachPlayer(_terrain, traversal), (column, _, player) =>
        {
            columns[column] = FindMoves(player, grid.Left + column);
            return player;
        }, static _ => { });
        _moves = [.. columns.SelectMany(moves => moves)];
    }

    public ReachGrid Grid { get; }

    /// <summary>One move for each place that a place leads to, column by column.</summary>
    public IReadOnlyList<ReachMove> Moves => _moves;

    public bool CanStand(int x, int y) => _terrain.CanStand(x, y);

    /// <summary>The places that can be reached from a place to stand or hang, and from where the player can come back to it.</summary>
    public ReachResult From(Vector2i start)
    {
        Ensure.ThrowIf(!IsPlace(start.X, start.Y), $"The player can neither stand nor hang at {start}.", nameof(start));
        var there = Flood(start, forward: true);
        var back = Flood(start, forward: false);
        for (var cell = 0; cell < there.Length; cell++)
        {
            there[cell] &= back[cell];
        }

        return new(this, there);
    }

    /// <summary>The cells a chain of moves leads to from a start, or the cells that lead to it, column by column.</summary>
    private bool[] Flood(Vector2i start, bool forward)
    {
        var seen = new bool[Grid.Width * Grid.Height];
        // The moves out of each cell, as a stretch of one list.
        var ends = new int[seen.Length + 1];
        foreach (ref readonly var move in _moves.AsSpan())
        {
            ends[CellOf(forward ? move.From : move.To) + 1]++;
        }

        for (var cell = 0; cell < seen.Length; cell++)
        {
            ends[cell + 1] += ends[cell];
        }

        var next = ends.AsSpan(0, seen.Length).ToArray();
        var targets = new int[_moves.Length];
        foreach (ref readonly var move in _moves.AsSpan())
        {
            targets[next[CellOf(forward ? move.From : move.To)]++] = CellOf(forward ? move.To : move.From);
        }

        var open = new Stack<int>();
        seen[CellOf(start)] = true;
        open.Push(CellOf(start));
        while (open.TryPop(out var cell))
        {
            for (var index = ends[cell]; index < ends[cell + 1]; index++)
            {
                if (!seen[targets[index]])
                {
                    seen[targets[index]] = true;
                    open.Push(targets[index]);
                }
            }
        }

        return seen;
    }

    private int CellOf(Vector2i place) => ((place.X - Grid.Left) * Grid.Height) + place.Y;

    private bool IsPlace(int x, int y) => _terrain.CanStand(x, y) || _terrain.CanHang(x, y);

    private List<ReachMove> FindMoves(ReachPlayer player, int x)
    {
        var moves = new List<ReachMove>();
        for (var y = 0; y < Grid.Height; y++)
        {
            var from = new Vector2i(x, y);
            var stands = CanStand(x, y);
            if (!stands && !_terrain.CanHang(x, y))
            {
                continue;
            }

            var first = moves.Count;
            void Try(ReachMoveKind kind, int direction, JumpScript script) => Add(moves, first, from, player.Land(kind, from, direction, script), kind, direction, script);

            FindClimbs(from, moves, first);
            if (stands && _terrain.IsPlank(x, y - 1))
            {
                Try(ReachMoveKind.Drop, 0, LetGo);
            }
            else if (!stands && !IsPlace(x, y - 1))
            {
                Try(ReachMoveKind.Fall, 0, LetGo);
            }

            for (var direction = -1; direction <= 1; direction += 2)
            {
                var side = x + direction;
                var floorGoesOn = CanStand(side, y) && _terrain.IsJoined(Math.Min(x, side), y);
                if (stands && (floorGoesOn || (!CanStand(side, y) && _terrain.CanHang(side, y))))
                {
                    Add(moves, first, from, new(side, y), ReachMoveKind.Walk, direction, Hold);
                }

                if (!stands)
                {
                    Try(ReachMoveKind.Fall, direction, Hold);
                }
                else if (!floorGoesOn && _terrain.HasRoom(side, y))
                {
                    Try(ReachMoveKind.Fall, direction, Hold);
                    Try(ReachMoveKind.Fall, direction, LetGo);
                }

                foreach (var script in Jumps)
                {
                    if (!script.RunUp || (stands && CanStand(x - direction, y)))
                    {
                        Try(ReachMoveKind.Jump, direction, script);
                    }
                }
            }

            Try(ReachMoveKind.Jump, 0, LetGo);
        }

        return moves;
    }

    private void FindClimbs(Vector2i from, List<ReachMove> moves, int first)
    {
        var (above, below) = (from + new Vector2i(0, 1), from - new Vector2i(0, 1));
        // The player takes hold of the lowest ladder within reach, so one that ends under its feet keeps it from the next.
        if (_terrain.CanHang(above.X, above.Y) && (_terrain.IsRung(from.X, from.Y) || !_terrain.IsRung(below.X, below.Y)))
        {
            Add(moves, first, from, above, ReachMoveKind.Climb, 1, LetGo);
        }

        if (!CanStand(from.X, from.Y) && IsPlace(below.X, below.Y) && _terrain.BoxesAt(below.X, below.Y).IsEmpty)
        {
            Add(moves, first, from, below, ReachMoveKind.Climb, -1, LetGo);
        }
    }

    /// <summary>Adds a move unless it leads nowhere new. One way from a place to another is enough.</summary>
    private static void Add(List<ReachMove> moves, int first, Vector2i from, Vector2i? to, ReachMoveKind kind, int direction, JumpScript script)
    {
        if (to is not { } place || place == from)
        {
            return;
        }

        for (var index = first; index < moves.Count; index++)
        {
            if (moves[index].To == place)
            {
                return;
            }
        }

        moves.Add(new(from, place, kind, direction, script));
    }
}

/// <summary>The places that can be reached from a start and from which the player can come back to it.</summary>
internal sealed class ReachResult
{
    /// <summary>A shorter floor may be left out of reach: it is a ledge, not a place to go.</summary>
    private const int ShortestFloor = 5;

    private readonly ReachGrid _grid;
    private readonly bool[] _reached;

    public ReachResult(ReachCheck check, bool[] reached)
    {
        _grid = check.Grid;
        _reached = reached;
        var lost = ImmutableArray.CreateBuilder<FloorSpan>();
        for (var y = 0; y < _grid.Height; y++)
        {
            var length = 0;
            for (var x = _grid.Left; x <= _grid.Left + _grid.Width; x++)
            {
                if (check.CanStand(x, y) && !IsReached(x, y))
                {
                    length++;
                    continue;
                }

                if (length >= ShortestFloor)
                {
                    lost.Add(new(x - length, y, length));
                }

                length = 0;
            }
        }

        LostFloors = lost.ToImmutable();
    }

    /// <summary>The floors of five tiles or longer that are not reached, the lowest first.</summary>
    public ImmutableArray<FloorSpan> LostFloors { get; }

    public bool IsReached(int x, int y) =>
        x >= _grid.Left && x < _grid.Left + _grid.Width && y >= 0 && y < _grid.Height && _reached[((x - _grid.Left) * _grid.Height) + y];
}
