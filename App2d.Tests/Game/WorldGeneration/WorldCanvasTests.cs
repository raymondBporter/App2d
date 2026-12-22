using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class WorldCanvasTests
{
    [Fact]
    public void DrawingOutsideTheZoneThrows()
    {
        var canvas = new WorldCanvas(320, 64);

        foreach (var x in new[] { 319, 384 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Rock(x, 10, x, 10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Hollow(x, 10, x, 10, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Planks(x, x, 10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Ladder(x, 10, 12, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Spikes(x, x, 10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => canvas.Grip(x, 10, 12));
        }
    }

    [Fact]
    public void HollowKeepsTheBackWallAndRockRemovesIt()
    {
        var canvas = new WorldCanvas(320, 64);
        canvas.Rock(320, 0, 383, 20, 2);

        canvas.Hollow(330, 5, 340, 9, 3);

        Assert.Equal(TileKind2D.Empty, canvas.Kind(340, 9));
        Assert.Equal((byte)3, canvas.BackWall(340, 9));
        Assert.Equal(TileKind2D.Solid, canvas.Kind(341, 9));
        Assert.Equal((byte)2, canvas.Tileset(341, 9));
        Assert.Null(canvas.BackWall(341, 9));

        canvas.Rock(340, 9, 340, 9, 1);

        Assert.Equal(TileKind2D.Solid, canvas.Kind(340, 9));
        Assert.Null(canvas.BackWall(340, 9));
    }

    [Fact]
    public void ALadderReplacesRockAndKeepsTheBackWall()
    {
        var canvas = new WorldCanvas(320, 64);
        canvas.Rock(320, 0, 383, 20, 2);
        canvas.Hollow(330, 5, 340, 9, 3);

        canvas.Ladder(335, 5, 12, 4);

        Assert.Equal(TileKind2D.Ladder, canvas.Kind(335, 12));
        Assert.Equal((byte)4, canvas.Tileset(335, 12));
        Assert.Equal((byte)3, canvas.BackWall(335, 9));
        Assert.Null(canvas.BackWall(335, 12));
    }

    [Fact]
    public void OnlyRockCanHaveHandholds()
    {
        var canvas = new WorldCanvas(320, 64);
        canvas.Rock(320, 0, 383, 20, 2);
        canvas.Hollow(330, 5, 340, 9, 3);

        canvas.Grip(329, 5, 9);

        Assert.Equal(TileKind2D.Solid | TileKind2D.Grippable, canvas.Kind(329, 9));
        Assert.Equal((byte)2, canvas.Tileset(329, 9));
        Assert.Throws<ArgumentException>(() => canvas.Grip(340, 8, 10));
    }

    [Fact]
    public void APostGoesOnThroughWhatIsLeftOfAnInsideDownToRock()
    {
        const byte Inside = 3, Post = 4;
        var canvas = new WorldCanvas(320, 64);
        canvas.Rock(320, 0, 383, 20, 2);
        canvas.Hollow(330, 21, 340, 24, Inside);
        canvas.Hollow(330, 28, 340, 30, Inside);

        canvas.Post(335, 33, Post);

        byte?[] expected = [Inside, Inside, Inside, Inside, Post, Post, Post, Inside, Inside, Inside, Post, Post, Post, null];
        Assert.Equal(expected, Enumerable.Range(21, expected.Length).Select(y => canvas.BackWall(335, y)));
        Assert.Null(canvas.BackWall(335, 20));
    }

    [Fact]
    public void TheReachGridSeesHandholdsAndTreeBranches()
    {
        var canvas = new WorldCanvas(320, 320);
        canvas.Rock(320, 0, 639, 99, 0);
        canvas.Grip(400, 90, 99);
        var tree = GiantTree.At(new(480 * 32f, 100 * 32f));

        var grid = canvas.ToReachGrid([tree]);

        Assert.Equal((320, 320, WorldPlan.Height), (grid.Left, grid.Width, grid.Height));
        Assert.Equal(ReachCell.Solid | ReachCell.Ladder, grid[400, 95]);
        Assert.Equal(ReachCell.Solid, grid[401, 95]);
        Assert.Equal(tree.Branches.Length, grid.Branches.Count);
    }
}
