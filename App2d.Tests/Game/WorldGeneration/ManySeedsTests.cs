using App2d.WorldGeneration;
using System.Globalization;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>Twelve whole worlds keep to the rules. They are three classes, because only classes run at the same time.</summary>
public sealed class ManySeedsTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void AWorldKeepsToTheRules(ulong seed) => WorldRules.Check(zones.Whole.Single(world => world.Plan.Seed == seed));

    internal static void Check(ulong seed) => WorldRules.Check(WorldGenerator.Create(seed, LevelFiles.HeroTraversal()));
}

public sealed class ManySeedsTests5To8
{
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void AWorldKeepsToTheRules(ulong seed) => ManySeedsTests.Check(seed);
}

public sealed class ManySeedsTests9To12
{
    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    public void AWorldKeepsToTheRules(ulong seed) => ManySeedsTests.Check(seed);
}

/// <summary>As many worlds as one asks for, to be sure after the generator has changed. It takes 12 to 14 seconds for each at lowered priority.</summary>
public sealed class SeedRangeTests
{
    [SeedRangeFact]
    public void EverySeedInARangePasses()
    {
        var range = SeedRangeFactAttribute.Asked!.Split('-');
        var (first, last) = (ulong.Parse(range[0], CultureInfo.InvariantCulture), ulong.Parse(range[1], CultureInfo.InvariantCulture));
        Assert.True(first <= last, $"There is no seed from {first} to {last}.");
        var failures = new List<string>();
        for (var seed = first; seed <= last; seed++)
        {
            try
            {
                ManySeedsTests.Check(seed);
            }
            catch (Exception error)
            {
                failures.Add($"Seed {seed}: {error}");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} seeds from {first} to {last} fail.{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
    }
}

/// <summary>Skips a test unless the environment variable APP2D_SEEDS says which seeds to check, as "first-last".</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SeedRangeFactAttribute : FactAttribute
{
    public SeedRangeFactAttribute() => Skip = Asked is null ? "Set APP2D_SEEDS=<first>-<last> to check these seeds." : null;

    internal static string? Asked { get; } = Environment.GetEnvironmentVariable("APP2D_SEEDS") is { Length: > 0 } range ? range : null;
}
