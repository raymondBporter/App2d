using App2d.Core.Json;
using App2d.Levels;
using App2d.WorldGeneration;
using System.Text.Json;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class WorldPlanTests
{
    private const string Mountain = "mountain-range";

    private static IEnumerable<WorldPlan> Plans() => Enumerable.Range(1, 200).Select(seed => WorldPlan.Create((ulong)seed));

    private static string Json(WorldPlan plan) => JsonSerializer.Serialize(plan, JsonProfiles.World);

    [Fact]
    public void ZonesFillTheWorldOnChunkBorders()
    {
        foreach (var plan in Plans())
        {
            Assert.Equal(4800, plan.Width);
            Assert.Equal(12, plan.Zones.Length);
            Assert.Equal(13, plan.Gates.Length);
            Assert.All(plan.Zones, zone =>
            {
                Assert.InRange(zone.Width, 320, 480);
                Assert.Equal(0, zone.Left % 32);
            });
        }
    }

    [Fact]
    public void NeighboursDifferAndTheFirstZoneIsNoMountain()
    {
        foreach (var plan in Plans())
        {
            Assert.NotEqual(Mountain, plan.Zones[0].Recipe);
            Assert.All(plan.Zones.Zip(plan.Zones.Skip(1)), pair => Assert.NotEqual(pair.First.Recipe, pair.Second.Recipe));
        }
    }

    [Fact]
    public void AMountainTakesANeighboursTheme()
    {
        foreach (var plan in Plans())
        {
            foreach (var mountain in plan.Zones.Where(zone => zone.Recipe == Mountain))
            {
                var neighbours = plan.Zones.Where(zone => Math.Abs(zone.Index - mountain.Index) == 1);
                Assert.Contains(mountain.Theme, neighbours.Select(zone => zone.Theme));
            }
        }
    }

    [Fact]
    public void GatesStayInsideTheHeightsOfTheDesign()
    {
        foreach (var plan in Plans())
        {
            Assert.All(plan.Gates, gate =>
            {
                Assert.InRange(gate.Ground, 118, 142);
                if (gate.Cave is { } cave)
                {
                    Assert.InRange(gate.Ground - cave, 25, 45);
                }

                if (gate.High is { } high)
                {
                    Assert.InRange(high - gate.Ground, 24, 38);
                }
            });
            Assert.All(plan.Gates.Zip(plan.Gates.Skip(1)), pair => Assert.InRange(pair.Second.Ground - pair.First.Ground, -12, 12));
            Assert.Null(plan.Gates[0].Cave ?? plan.Gates[0].High ?? plan.Gates[^1].Cave ?? plan.Gates[^1].High);
        }
    }

    [Fact]
    public void TheSameSeedGivesTheSamePlanAndAnotherSeedDoesNot()
    {
        Assert.Equal(Json(WorldPlan.Create(7)), Json(WorldPlan.Create(7)));
        Assert.NotEqual(Json(WorldPlan.Create(7)), Json(WorldPlan.Create(8)));
    }

    [Fact]
    public void AnExtraStepChangesNoOtherStream()
    {
        var before = WorldSeeds.Stream(7, "ground", 3).Next();
        _ = WorldSeeds.Stream(7, "doodads", 3).Next();
        Assert.Equal(before, WorldSeeds.Stream(7, "ground", 3).Next());
    }

    [Fact]
    public void EveryRecipeCanFillEasyMediumAndHardZones()
    {
        Assert.Equal(["giant-forest", Mountain, "old-kingdom", "ruined-city"], Recipes.All.Select(recipe => recipe.Id));
        Assert.All(Recipes.All, recipe =>
        {
            Assert.True(recipe.Enemies.Count(enemy => enemy.Difficulty == Difficulty.Easy) >= 4);
            Assert.True(recipe.Enemies.Count(enemy => enemy.Difficulty == Difficulty.Medium) >= 3);
            Assert.True(recipe.Enemies.Count(enemy => enemy.Difficulty == Difficulty.Hard) >= 2);
            Assert.All(recipe.Enemies, enemy => ThingTypes.Require(enemy.Enemy));
        });
    }
}
