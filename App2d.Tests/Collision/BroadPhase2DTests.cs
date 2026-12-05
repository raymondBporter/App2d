using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Tests.Collision;

public sealed class BroadPhase2DTests
{
    private sealed class Item(int number)
    {
        public int Number { get; } = number;
        public int Proxy { get; set; }
        public Rect2f Bounds { get; set; }
    }

    public static TheoryData<string> Kinds => ["grid-small", "grid-large", "sweep-x", "sweep-y", "brute-force"];

    private static IBroadPhase2D<Item> Create(string kind) => kind switch
    {
        "grid-small" => new GridBroadPhase2D<Item>(8f),
        "grid-large" => new GridBroadPhase2D<Item>(256f),
        "sweep-x" => new SweepAndPruneBroadPhase2D<Item>(SweepAxis2D.X),
        "sweep-y" => new SweepAndPruneBroadPhase2D<Item>(SweepAxis2D.Y),
        "brute-force" => new BruteForceBroadPhase2D<Item>(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>Rectangles on a coarse lattice, so many share an edge or a corner exactly; now and then one with no end, or one far too big for a grid.</summary>
    private static Rect2f RandomBounds(Random random)
    {
        var min = new Vector2f(random.Next(-40, 40) * 4, random.Next(-20, 20) * 4);
        return random.Next(40) switch
        {
            0 => Rect2f.Unbounded,
            1 => Rect2f.Builder.CreateUnbounded(new Vector2f(float.NegativeInfinity, float.NegativeInfinity), new Vector2f(float.PositiveInfinity, min.Y)),
            2 => Rect2f.Builder.CreateUnbounded(new Vector2f(min.X, float.NegativeInfinity), new Vector2f(float.PositiveInfinity, float.PositiveInfinity)),
            3 => Rect2f.Builder.Create(min - new Vector2f(50_000f), min + new Vector2f(50_000f)),
            _ => Rect2f.Builder.Create(min, min + new Vector2f(random.Next(0, 6) * 4, random.Next(0, 6) * 4))
        };
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AnswersMatchTestingEveryRectangleThroughAddsMovesAndRemovals(string kind)
    {
        var broadPhase = Create(kind);
        var random = new Random(4127);
        var items = new List<Item>();
        var found = new List<Item>();
        var pairs = new List<BroadPhasePair2D<Item>>();
        var number = 0;
        for (var round = 0; round < 60; round++)
        {
            for (var change = 0; change < 12; change++)
            {
                var roll = random.Next(10);
                if (items.Count == 0 || roll < 4)
                {
                    var item = new Item(number++) { Bounds = RandomBounds(random) };
                    item.Proxy = broadPhase.Add(item, item.Bounds);
                    items.Add(item);
                }
                else if (roll < 8)
                {
                    var item = items[random.Next(items.Count)];
                    // Mostly a small step, as things that move do; sometimes anywhere at all.
                    var step = new Vector2f(random.Next(-2, 3), random.Next(-2, 3));
                    item.Bounds = random.Next(4) == 0 || !item.Bounds.IsFinite ? RandomBounds(random) : Rect2f.Builder.Create(item.Bounds.Min + step, item.Bounds.Max + step);
                    broadPhase.Move(item.Proxy, item.Bounds);
                }
                else
                {
                    var index = random.Next(items.Count);
                    broadPhase.Remove(items[index].Proxy);
                    items.RemoveAt(index);
                }
            }

            Assert.Equal(items.Count, broadPhase.Count);
            for (var query = 0; query < 6; query++)
            {
                var bounds = RandomBounds(random);
                found.Clear();
                broadPhase.Query(bounds, found);
                Assert.Equal(items.Where(item => bounds.Intersects(item.Bounds)).Select(item => item.Number).Order(), found.Select(item => item.Number).Order());
            }

            pairs.Clear();
            broadPhase.CollectPairs(pairs);
            var expected = from first in items from second in items where first.Number < second.Number && first.Bounds.Intersects(second.Bounds) select (first.Number, second.Number);
            Assert.Equal(expected.Order(), pairs.Select(pair => (Math.Min(pair.First.Number, pair.Second.Number), Math.Max(pair.First.Number, pair.Second.Number))).Order());
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void QueriesAndPairsAppendToWhatTheListAlreadyHolds(string kind)
    {
        var broadPhase = Create(kind);
        var first = new Item(0);
        var second = new Item(1);
        broadPhase.Add(first, Rect2f.Builder.Create(new(0, 0), new(4, 4)));
        broadPhase.Add(second, Rect2f.Builder.Create(new(4, 4), new(8, 8)));
        var found = new List<Item> { second };
        var pairs = new List<BroadPhasePair2D<Item>> { new(second, second) };

        broadPhase.Query(Rect2f.Builder.Create(new(-1, -1), new(1, 1)), found);
        broadPhase.CollectPairs(pairs);

        Assert.Equal([second, first], found);
        // Touching at one corner counts as meeting.
        Assert.Equal(2, pairs.Count);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ClearingForgetsEveryItemAndStartsProxiesAgain(string kind)
    {
        var broadPhase = Create(kind);
        for (var i = 0; i < 40; i++)
        {
            broadPhase.Add(new Item(i), i == 7 ? Rect2f.Unbounded : Rect2f.Builder.Create(new(i * 3, 0), new(i * 3 + 5, 5)));
        }

        broadPhase.Clear();

        var found = new List<Item>();
        var pairs = new List<BroadPhasePair2D<Item>>();
        broadPhase.Query(Rect2f.Unbounded, found);
        broadPhase.CollectPairs(pairs);
        Assert.Equal(0, broadPhase.Count);
        Assert.Empty(found);
        Assert.Empty(pairs);
        Assert.Equal(0, broadPhase.Add(new Item(0), Rect2f.Unbounded));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ARemovedProxyIsRefused(string kind)
    {
        var broadPhase = Create(kind);
        var proxy = broadPhase.Add(new Item(0), Rect2f.Builder.Create(new(0, 0), new(1, 1)));
        broadPhase.Remove(proxy);

        Assert.ThrowsAny<ArgumentException>(() => broadPhase.Remove(proxy));
        Assert.ThrowsAny<ArgumentException>(() => broadPhase.Move(proxy, Rect2f.Unbounded));
    }

    [Fact]
    public void AGridKeepsNoCellsForItemsThatHaveMovedOn()
    {
        var grid = new GridBroadPhase2D<Item>(8f);
        var item = new Item(0);
        var proxy = grid.Add(item, Rect2f.Builder.Create(new(0, 0), new(2, 2)));
        var found = new List<Item>();
        for (var step = 1; step < 5_000; step++)
        {
            grid.Move(proxy, Rect2f.Builder.Create(new(step * 8, 0), new(step * 8 + 2, 2)));
        }

        grid.Query(Rect2f.Builder.Create(new(0, 0), new(39_000, 4)), found);
        Assert.Empty(found);
        grid.Query(Rect2f.Builder.Create(new(39_990, 0), new(40_000, 4)), found);
        Assert.Same(item, Assert.Single(found));
    }

    [Fact]
    public void MovingItemsAllocatesNothingOnceWarm()
    {
        foreach (var kind in new[] { "grid-small", "grid-large", "sweep-x", "sweep-y", "brute-force" })
        {
            var broadPhase = Create(kind);
            var proxies = new int[64];
            for (var i = 0; i < proxies.Length; i++)
            {
                proxies[i] = broadPhase.Add(new Item(i), Rect2f.Builder.Create(new(i * 3, 0), new(i * 3 + 5, 5)));
            }

            var found = new List<Item>(256);
            var pairs = new List<BroadPhasePair2D<Item>>(4_096);
            void Step(int step)
            {
                for (var i = 0; i < proxies.Length; i++)
                {
                    var x = i * 3 + step % 7;
                    broadPhase.Move(proxies[i], Rect2f.Builder.Create(new(x, 0), new(x + 5, 5)));
                }

                found.Clear();
                pairs.Clear();
                broadPhase.Query(Rect2f.Builder.Create(new(10, 0), new(60, 5)), found);
                broadPhase.CollectPairs(pairs);
            }

            for (var step = 0; step < 20; step++)
            {
                Step(step);
            }

            // The runtime now and then allocates on this thread for its own reasons while the whole suite runs, so one
            // clean stretch out of a few is the proof: code that allocated would do it in every one.
            var least = long.MaxValue;
            for (var attempt = 0; attempt < 5 && least > 0; attempt++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var step = 20; step < 60; step++)
                {
                    Step(step);
                }

                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            Assert.Equal(0, least);
        }
    }
}
