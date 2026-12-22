namespace App2d.Tests;

/// <summary>
/// Measures what warm code allocates on this thread. When another test causes a garbage collection in the middle, the runtime
/// counts what is left of this thread's buffer as allocated, up to 8 KB. So the least of a few tries counts: code that allocates
/// does so in every one of them.
/// </summary>
internal static class Allocations
{
    private const int Tries = 5;

    /// <summary>Fails when the code allocates every time.</summary>
    /// <param name="what">What the code does, for the message.</param>
    public static void AssertNone(Action run, string what = "The code") => AssertNoneMeasured(() => Measure(run), what);

    /// <summary>The same for code that measures only some of what it does. It has a name of its own, because a lambda that sets a number fits both.</summary>
    /// <param name="measure">Does everything once and returns the bytes that count.</param>
    public static void AssertNoneMeasured(Func<long> measure, string what = "The code")
    {
        var least = LeastMeasured(measure);
        Assert.True(least == 0, $"{what} allocated {least} bytes in the best of {Tries} tries.");
    }

    /// <summary>The fewest bytes that the code allocates in a try.</summary>
    public static long Least(Action run) => LeastMeasured(() => Measure(run));

    /// <summary>The bytes that the code allocates now.</summary>
    public static long Measure(Action run)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        run();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static long LeastMeasured(Func<long> measure)
    {
        var least = long.MaxValue;
        for (var attempt = 0; attempt < Tries && least > 0; attempt++)
        {
            least = Math.Min(least, measure());
        }

        return least;
    }
}
