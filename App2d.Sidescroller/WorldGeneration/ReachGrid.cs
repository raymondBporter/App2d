using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Level;

namespace App2d.WorldGeneration;

/// <summary>What a cell is to the player. As in <see cref="TileKind2D"/>, a ladder that is also solid is a wall with handholds.</summary>
[Flags]
internal enum ReachCell : byte
{
    Open = 0,
    Solid = 1,
    Plank = 2,
    Ladder = 4,
    Spikes = 8,
    Slope = 16,
}

/// <summary>The flat top of a giant tree's branch, as a plank from one place to another in tiles, carried by the cells of a row.</summary>
internal readonly record struct ReachBranch(float Left, float Right, int Row);

/// <summary>
/// The part of a map that a reach check looks at, in the map's own columns and rows. Outside it is rock at the sides and below,
/// and open air above.
/// </summary>
internal sealed class ReachGrid(int left, int width, int height)
{
    private readonly ReachCell[] _cells = new ReachCell[Ensure.Positive(width) * Ensure.Positive(height)];
    private readonly List<ReachBranch> _branches = [];
    private readonly HashSet<Vector2i> _branchCells = [];

    public int Left { get; } = Ensure.NonNegative(left);
    public int Width { get; } = width;
    public int Height { get; } = height;

    /// <summary>The game makes its collision boxes chunk by chunk, so a wall is cut wherever a chunk ends.</summary>
    public int ChunkSize { get; private init; } = WorldPlan.ChunkSize;

    /// <summary>The branches, which seldom end where a tile does. A cell is a plank where one reaches its middle half, enough to carry the player.</summary>
    public IReadOnlyList<ReachBranch> Branches => _branches;

    /// <summary>Whether a cell is a plank only because a branch passes through it.</summary>
    public bool IsBranch(int x, int y) => _branchCells.Contains(new(x, y));

    public ReachCell this[int x, int y]
    {
        get => y >= Height ? ReachCell.Open : y < 0 || x < Left || x >= Left + Width ? ReachCell.Solid : _cells[(y * Width) + x - Left];
        set => _cells[(Ensure.Index(y, Height) * Width) + Ensure.Index(x - Left, Width)] = value;
    }

    public static ReachGrid From(IChunkedTileMap2D map, IEnumerable<GiantTree> trees, int left = 0, int? width = null)
    {
        var grid = new ReachGrid(left, width ?? map.Width - left, map.Height) { ChunkSize = map.ChunkSize };
        for (var y = 0; y < grid.Height; y++)
        {
            for (var x = left; x < left + grid.Width; x++)
            {
                grid[x, y] = CellOf(map.GetTileKind(x, y));
            }
        }

        grid.AddTrees(trees, map.Origin, map.TileSize);
        return grid;
    }

    /// <summary>Adds the branches of trees that stand on a map with this origin and tile size.</summary>
    public void AddTrees(IEnumerable<GiantTree> trees, Vector2f origin, float tileSize)
    {
        foreach (var branch in trees.SelectMany(tree => tree.Branches))
        {
            var from = (branch.Bounds.Min - origin) / tileSize;
            var to = (branch.Bounds.Max - origin) / tileSize;
            AddBranch(new(from.X, to.X, (int)to.Y - 1));
        }
    }

    public static ReachCell CellOf(TileKind2D kind) =>
        (kind.IsSlope() ? ReachCell.Slope : ReachCell.Open) |
        (kind.IsOneWay() ? ReachCell.Plank : kind.IsSolid() ? ReachCell.Solid : ReachCell.Open) |
        (kind.IsLadder() || kind.IsSolid() && kind.IsGrippable() ? ReachCell.Ladder : ReachCell.Open) |
        (kind.IsSpikes() ? ReachCell.Spikes : ReachCell.Open);

    private void AddBranch(ReachBranch branch)
    {
        if (branch.Row < 0 || branch.Row >= Height || branch.Right <= Left || branch.Left >= Left + Width)
        {
            return;
        }

        _branches.Add(branch);
        var last = Math.Min(Left + Width - 1, (int)MathF.Floor(branch.Right - 0.25f));
        for (var x = Math.Max(Left, (int)MathF.Ceiling(branch.Left - 0.75f)); x <= last; x++)
        {
            if ((this[x, branch.Row] & (ReachCell.Solid | ReachCell.Plank)) == 0)
            {
                this[x, branch.Row] |= ReachCell.Plank;
                _branchCells.Add(new(x, branch.Row));
            }
        }
    }
}
