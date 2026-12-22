using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.WorldGeneration;
using System.Collections.Immutable;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class ReachCheckTests
{
    [Fact]
    public void AStepOfFourCanBeClimbedAndFiveCannot()
    {
        Assert.Empty(LostAfterStep(4));
        Assert.Single(LostAfterStep(5));
    }

    [Fact]
    public void AFloorYouCanDropIntoButNotLeaveIsLost()
    {
        var result = Check(Pit(' ')).From(new(5, 10));

        Assert.True(result.IsReached(25, 10));
        Assert.Equal(new FloorSpan(12, 1, 8), Assert.Single(result.LostFloors));
    }

    [Fact]
    public void ALadderInThatPitMakesItReached()
    {
        var result = Check(Pit('H')).From(new(5, 10));

        Assert.True(result.IsReached(12, 1));
        Assert.Empty(result.LostFloors);
    }

    [Fact]
    public void PlanksCanBeJumpedThroughAndDroppedThrough()
    {
        // The planks go from wall to wall, so the only ways past them are up through them and down through them.
        var result = Check(
            "#                  #",
            "#                  #",
            "#                  #",
            "#                  #",
            "#==================#",
            "#                  #",
            "#                  #",
            "#                  #",
            "####################").From(new(3, 1));

        Assert.True(result.IsReached(10, 5));
        Assert.True(result.IsReached(10, 1));
    }

    [Fact]
    public void SpikesAndTwoTilesOfHeadroomAreNotFloor()
    {
        var check = Check(
            "#            #",
            "#       ###  #",
            "#            #",
            "#   ^        #",
            "##############");

        Assert.True(check.CanStand(3, 1));
        Assert.False(check.CanStand(4, 1));
        Assert.True(check.CanStand(7, 1));
        Assert.False(check.CanStand(9, 1));
    }

    [Fact]
    public void TheSidesOfTheGridAreWalls()
    {
        var check = Check(
            "            ",
            "            ",
            "            ",
            "            ",
            "    ====    ",
            "            ",
            "            ",
            "            ",
            "############");
        var grid = check.Grid;

        Assert.Equal(ReachCell.Solid, grid[grid.Left - 1, 3]);
        Assert.Equal(ReachCell.Solid, grid[grid.Left + grid.Width, 3]);
        Assert.NotEmpty(check.Moves);
        Assert.All(check.Moves, move => Assert.InRange(move.To.X, grid.Left, grid.Left + grid.Width - 1));
    }

    [Fact]
    public void AWallWithHandholdsIsNoWayOutOfThatPit()
    {
        var map = ReachCourse.Map(Pit(' '));
        for (var y = 1; y < 10; y++)
        {
            map.SetTileKind(11, y, TileKind2D.Solid | TileKind2D.Grippable);
        }

        var result = new ReachCheck(LevelFiles.HeroTraversal(), ReachGrid.From(map, [])).From(new(5, 10));

        Assert.Equal(new FloorSpan(12, 1, 8), Assert.Single(result.LostFloors));
    }

    [Fact]
    public void TheBranchesOfAGiantTreeArePlanks()
    {
        var map = ReachCourse.Map([.. Enumerable.Repeat(new string(' ', 60), 70), new string('#', 60)]);
        var tree = new GiantTree(new(30f * map.TileSize, map.TileSize), new(), 3107);

        var check = new ReachCheck(LevelFiles.HeroTraversal(), ReachGrid.From(map, [tree]));

        Assert.NotEmpty(tree.Branches);
        Assert.All(tree.Branches, branch =>
        {
            var (x, y) = ((int)(branch.Bounds.Center.X / map.TileSize), (int)MathF.Round(branch.Bounds.Top / map.TileSize));
            Assert.Equal(ReachCell.Plank, check.Grid[x, y - 1]);
            Assert.True(check.CanStand(x, y));
        });
    }

    private static ReachCheck Check(params string[] rows) => new(LevelFiles.HeroTraversal(), ReachCourse.Grid(rows));

    /// <summary>The floors that are lost when the right half of a room is raised by some tiles, seen from the left half.</summary>
    private static ImmutableArray<FloorSpan> LostAfterStep(int height)
    {
        var rows = Enumerable.Range(0, height + 8).Select(row => row == 0 ? new string('#', 20) : '#' + new string(' ', 9) + new string(row <= height ? '#' : ' ', 9) + '#');
        var check = Check([.. rows.Reverse()]);
        Assert.True(check.CanStand(5, 1));
        Assert.True(check.CanStand(14, height + 1));
        return check.From(new(5, 1)).LostFloors;
    }

    /// <summary>Level ground at row 10 with a pit nine deep and eight wide in it, and a column of something from its floor to the ground.</summary>
    private static string[] Pit(char column)
    {
        var open = '#' + new string(' ', 30) + '#';
        var pit = new string('#', 12) + "    " + column + "   " + new string('#', 12);
        return [.. Enumerable.Repeat(open, 8), .. Enumerable.Repeat(pit, 9), new string('#', 32)];
    }
}
