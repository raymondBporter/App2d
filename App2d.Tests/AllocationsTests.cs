namespace App2d.Tests;

public sealed class AllocationsTests
{
    private byte[] _kept = [];

    [Fact]
    public void CodeThatAllocatesEveryTimeFailsAndTheMessageNamesTheBytes()
    {
        var bytes = Allocations.Measure(() => _kept = new byte[1000]);
        Assert.InRange(bytes, 1000, 2000);
        var error = Assert.ThrowsAny<Exception>(() => Allocations.AssertNone(() => _kept = new byte[1000], "Making an array"));
        Assert.Contains($"Making an array allocated {bytes} bytes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABoxInOneOfManyCallsFails()
    {
        object? box = null;
        Assert.ThrowsAny<Exception>(() => Allocations.AssertNone(() =>
        {
            for (var i = 0; i < 1000; i++)
            {
                box = i == 500 ? i : box;
            }
        }));
        Assert.Equal(500, box);
    }

    [Fact]
    public void CodeThatAllocatesNothingPassesAlsoWhenACollectionIsCountedOnce()
    {
        var tries = 0;
        Allocations.AssertNoneMeasured(() => tries++ == 0 ? 7712 : 0);
        Assert.Equal(2, tries);
    }
}
