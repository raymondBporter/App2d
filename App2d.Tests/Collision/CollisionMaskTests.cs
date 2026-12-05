using App2d.Core.Collision;

namespace App2d.Tests.Collision;

public sealed class CollisionMaskTests
{
    [Fact]
    public void MasksDistinguishSharingALayerFromContainingEveryLayer()
    {
        var first = CollisionMask.Layer(0);
        var last = CollisionMask.Layer(31);
        var both = first.With(last);

        Assert.Equal(CollisionMask.DefaultLayer, first);
        Assert.True(CollisionMask.All.Contains(both));
        Assert.True(both.Contains(last));
        Assert.True(first.Overlaps(both));
        Assert.False(first.Contains(both));
        Assert.False(both.Overlaps(CollisionMask.None));
        Assert.Equal(first, both.Without(last));
        Assert.Equal(last, both.Intersect(last));
        Assert.Equal(first, both.SymmetricDifference(last));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(32)]
    public void LayerNumbersOutsideTheMaskAreRejected(int index) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CollisionMask.Layer(index));
}
