using App2d.Core.Validation;

namespace App2d.WorldGeneration;

/// <summary>
/// Every step of the generator draws from its own stream, named by the world's seed, the step and the zone, so a step added
/// later changes what no other step draws. Nothing here may vary from run to run, as <see cref="string.GetHashCode()"/> does.
/// </summary>
internal static class WorldSeeds
{
    public static Random Stream(ulong seed, string step, int index = 0, int attempt = 0) => new((int)(Mix(Derive(seed, step, index) + (ulong)Ensure.NonNegative(attempt)) >> 32));

    public static ulong Derive(ulong seed, string step, int index = 0) => Mix(Mix(Mix(seed) ^ Hash(step)) + (ulong)Ensure.NonNegative(index));

    /// <summary>Numbers from -1 to 1 that drift smoothly, with a new high or low every <paramref name="length"/> or so.</summary>
    public static float[] Waves(Random random, int count, float length)
    {
        Ensure.Positive(length);
        var turns = new float[(int)(count / length) + 2];
        for (var i = 0; i < turns.Length; i++)
        {
            turns[i] = random.NextFloat(-1f, 1f);
        }

        var waves = new float[count];
        for (var i = 0; i < count; i++)
        {
            var (turn, share) = ((int)(i / length), (i / length) % 1f);
            waves[i] = float.Lerp(turns[turn], turns[turn + 1], share * share * (3f - (2f * share)));
        }

        return waves;
    }

    /// <summary>FNV-1a over the characters of a step's name.</summary>
    private static ulong Hash(string step)
    {
        var hash = 0xCBF29CE484222325UL;
        foreach (var letter in Ensure.RequireNotNullOrWhiteSpace(step))
        {
            hash = unchecked((hash ^ letter) * 0x100000001B3UL);
        }

        return hash;
    }

    /// <summary>One step of SplitMix64, which spreads numbers that are close together far apart.</summary>
    private static ulong Mix(ulong value)
    {
        unchecked
        {
            value += 0x9E3779B97F4A7C15UL;
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }
}
