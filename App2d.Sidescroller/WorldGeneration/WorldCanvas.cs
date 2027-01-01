using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Level;

namespace App2d.WorldGeneration;

/// <summary>
/// One zone's cells, in the world's columns and rows. Places never write tiles themselves: they ask this for ground, hollows,
/// planks and ladders. All ranges include both ends. Drawing outside the zone throws, so no zone can change its neighbour.
/// </summary>
internal sealed class WorldCanvas(int left, int width)
{
    private readonly Cell[] _cells = new Cell[Ensure.Positive(width) * WorldPlan.Height];

    private readonly List<Vector2i> _posts = [];

    /// <summary>The top cell of each post that was stood here, for the rule that every post carries something.</summary>
    public IReadOnlyList<Vector2i> Posts => _posts;

    public TileKind2D Kind(int x, int y) => At(x, y).Kind;

    public byte Tileset(int x, int y) => At(x, y).Tileset;

    public byte? BackWall(int x, int y) => At(x, y).BackWall;

    /// <summary>Whether there is rock, or a wall or a post behind the player.</summary>
    public bool IsWall(int x, int y) => Kind(x, y).IsSolid() || BackWall(x, y) is not null;

    public void Rock(int left, int bottom, int right, int top, byte tileset) => Draw(left, bottom, right, top, _ => new(TileKind2D.Solid, tileset, null));

    public void Ramp(int left, int right, int row, bool up, byte tileset) =>
        Draw(left, row, right, row, cell => new(up ? TileKind2D.SlopeUp : TileKind2D.SlopeDown, tileset, cell.BackWall));

    /// <summary>Empties cells. A back wall makes them an inside; without one the sky shows.</summary>
    public void Hollow(int left, int bottom, int right, int top, byte? backWall) => Draw(left, bottom, right, top, _ => new(TileKind2D.Empty, 0, backWall));

    public void Planks(int left, int right, int row, byte tileset) => Draw(left, row, right, row, cell => new(TileKind2D.OneWay, tileset, cell.BackWall));

    public void Ladder(int x, int bottom, int top, byte tileset) => Draw(x, bottom, x, top, cell => new(TileKind2D.Ladder, tileset, cell.BackWall));

    public void Spikes(int left, int right, int row, byte tileset) => Draw(left, row, right, row, cell => new(TileKind2D.Spikes, tileset, cell.BackWall));

    /// <summary>Stands a post behind everything, from a row down to the first rock. An inside on its way hides it, and may have holes in which it shows.</summary>
    public void Post(int x, int top, byte tileset)
    {
        _posts.Add(new(x, top));
        for (var y = top; y >= 0 && !Kind(x, y).IsSolid(); y--)
        {
            At(x, y) = At(x, y) with { BackWall = BackWall(x, y) ?? tileset };
        }
    }

    /// <summary>Gives handholds to rock that is there already.</summary>
    public void Grip(int x, int bottom, int top) => Draw(x, bottom, x, top, cell =>
    {
        Ensure.ThrowIfNot(cell.Kind.IsSolid(), $"Column {x} is not rock from row {bottom} to {top}, so it cannot have handholds.", nameof(x));
        return cell with { Kind = TileKind2D.Solid | TileKind2D.Grippable };
    });

    /// <summary>The zone as a reach check sees it, with the branches of the trees that stand in it.</summary>
    public ReachGrid ToReachGrid(IEnumerable<GiantTree> trees)
    {
        var grid = new ReachGrid(left, width, WorldPlan.Height);
        for (var y = 0; y < WorldPlan.Height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                grid[x, y] = ReachGrid.CellOf(Kind(x, y));
            }
        }

        grid.AddTrees(trees, Vector2f.Zero, WorldPlan.TileSize);
        return grid;
    }

    private ref Cell At(int x, int y) => ref _cells[(Ensure.Index(y, WorldPlan.Height) * width) + Ensure.Index(x - left, width)];

    private void Draw(int from, int bottom, int to, int top, Func<Cell, Cell> paint)
    {
        Ensure.GreaterThanOrEqual(to, from);
        Ensure.GreaterThanOrEqual(top, bottom);
        for (var y = bottom; y <= top; y++)
        {
            for (var x = from; x <= to; x++)
            {
                ref var cell = ref At(x, y);
                cell = paint(cell);
            }
        }
    }

    private readonly record struct Cell(TileKind2D Kind, byte Tileset, byte? BackWall);
}
