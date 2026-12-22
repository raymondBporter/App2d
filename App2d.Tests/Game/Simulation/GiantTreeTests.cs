using App2d.Core.Geometry.Primitives.Operations;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class GiantTree2DTests
{
    [Fact]
    public void SeededPlatformsStayTheSameWhenOnlyFoliageChanges()
    {
        var settings = new GiantTreeSettings();
        var first = new GiantTree(new(300, -256), settings, 3107);
        var copy = new GiantTree(first.Root, settings, first.Seed);
        var leafy = new GiantTree(first.Root, settings with
        {
            FoliageRadius = Interval<float>.Create(100, 200)
        }, first.Seed);
        var different = new GiantTree(first.Root, settings, 8821);
        Assert.Equal([.. first.Branches], [.. copy.Branches]);
        Assert.Equal([.. first.Branches], [.. leafy.Branches]);
        Assert.NotEqual([.. first.Branches], [.. different.Branches]);
    }

    [Theory]
    [InlineData(3107)]
    [InlineData(8821)]
    [InlineData(4219)]
    [InlineData(6503)]
    public void BranchesRespectLengthAndJumpSpacingAndFitTheWholeTreeBounds(int seed)
    {
        var tree = new GiantTree(new(300, -256), new(), seed);
        Assert.NotEmpty(tree.Branches);
        Assert.Contains(tree.Branches, branch => branch.Side == -1);
        Assert.Contains(tree.Branches, branch => branch.Side == 1);
        var previousY = tree.Root.Y;
        foreach (var level in tree.Branches.GroupBy(branch => branch.Bounds.Top))
        {
            Assert.InRange(level.Key - previousY, tree.Settings.BranchGap.Min - 0.001f, tree.Settings.BranchGap.Max + 0.001f);
            previousY = level.Key;
            foreach (var branch in level)
            {
                var tipX = branch.Side < 0 ? branch.Bounds.Left : branch.Bounds.Right;
                var length = Math.Abs(tipX - tree.Root.X) - tree.Settings.TrunkWidth * 0.5f;
                Assert.InRange(length, tree.Settings.BranchLength.Min - 0.001f, tree.Settings.BranchLength.Max + 0.001f);
                Assert.Equal(tree.Settings.BranchThickness, branch.Bounds.Height, 3);
                Assert.True(tree.Bounds.Contains(branch.Bounds));
            }
        }
    }

    [Fact]
    public void ATreesShapeComesFromWhereItStands()
    {
        var shape = ShapeAt(new(3200, 4160));
        Assert.Equal(shape, ShapeAt(new(3200, 4160)));
        Assert.NotEqual(shape, ShapeAt(new(3264, 4160)));
    }

    /// <summary>The branches of the tree at a place, measured from its root, so that trees in different places can be compared.</summary>
    private static (Vector2f Min, Vector2f Max, int Side)[] ShapeAt(Vector2f root) =>
        [.. GiantTree.At(root).Branches.Select(branch => (branch.Bounds.Min - root, branch.Bounds.Max - root, branch.Side))];

    [Fact]
    public void EveryBranchTopLiesOnATileLine() =>
        Assert.All(TreesAtManyPlaces(), tree => Assert.All(tree.Branches, branch => Assert.Equal(0f, branch.Bounds.Top % 32f)));

    [Fact]
    public void ATreeReachesTheHighStretch() =>
        Assert.All(TreesAtManyPlaces(), tree => Assert.InRange(tree.Branches.Max(b => b.Bounds.Top) - tree.Root.Y, 35 * 32, 58 * 32));

    /// <summary>Forty trees, most of them rooted between tile lines.</summary>
    private static IEnumerable<GiantTree> TreesAtManyPlaces() => Enumerable.Range(0, 40).Select(index => GiantTree.At(new(index * 416f - 4000f, index * 72f - 600f)));

    [Fact]
    public void InvalidAndUnboundedGenerationInputsAreRejectedBeforeGrowing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GiantTree(new(float.NaN, 0), new(), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GiantTree(Vector2f.Zero, new() { BranchGap = Interval<float>.Create(0, 10) }, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GiantTree(Vector2f.Zero, new() { BranchLength = Interval<float>.Create(100, 50) }, 1));
        Assert.ThrowsAny<ArgumentException>(() => new GiantTree(Vector2f.Zero, new() { Height = 1_000_000 }, 1));
    }
}
