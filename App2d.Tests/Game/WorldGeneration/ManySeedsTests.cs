using App2d.WorldGeneration;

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
