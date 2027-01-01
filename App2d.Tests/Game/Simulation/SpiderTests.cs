using App2d.Core.Characters;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Library.Actors.Spiders;
using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.Simulation;

public sealed class SpiderTests
{
    private static World Arena(int distance, int seed = 1)
    {
        var map = TestLevels.Map();
        var height = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.GiantSpider.Character.Movement).Size.Y);
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(seed, ThingKind.Enemy, null, true, new(distance, height / 2)) { Enemy = Roster.GiantSpider },
        ]) { PlayerMaximumHealth = Roster.HeroHealth });
    }

    [Fact]
    public void GiantSpiderIsRoughlyThreeQuartersOfTheHerosHeight()
    {
        var heroHeight = ShapeBounds2D.Calculate(Roster.Hero.Movement).Size.Y;
        var spiderHeight = ShapeBounds2D.Calculate(Roster.GiantSpider.Character.Movement).Size.Y;
        var ratio = spiderHeight / heroHeight;
        Assert.InRange(ratio, .70f, .80f);

        var rest = CharacterPose.Sample(SpiderSkeleton.Skeleton, SpiderClips.Idle, 0);
        var highestKnee = MathF.Max(
            rest.World[(int)SpiderSkeleton.NearLeg1Knee].Translation.Y,
            rest.World[(int)SpiderSkeleton.NearLeg4Knee].Translation.Y);
        Assert.InRange(highestKnee, 1.2f, 1.45f);
    }

    [Fact]
    public void WalkAlternatesTetrapodsAndBiteRearsThenLunges()
    {
        var rig = SpiderSkeleton.Skeleton;
        var start = CharacterPose.Sample(rig, SpiderClips.Walk, 0);
        var quarter = CharacterPose.Sample(rig, SpiderClips.Walk, .15f);
        var threeQuarter = CharacterPose.Sample(rig, SpiderClips.Walk, .45f);
        // Group B swings during the first half; Group A swings during the second half.
        Assert.True(quarter.World[(int)SpiderSkeleton.NearLeg2Foot].Translation.Y > .08f);
        Assert.True(quarter.World[(int)SpiderSkeleton.NearLeg1Foot].Translation.Y < .02f);
        Assert.True(threeQuarter.World[(int)SpiderSkeleton.NearLeg1Foot].Translation.Y > .08f);
        Assert.True(threeQuarter.World[(int)SpiderSkeleton.NearLeg2Foot].Translation.Y < .02f);

        var rearUp = CharacterPose.Sample(rig, SpiderClips.Bite, .26f);
        var lunge = CharacterPose.Sample(rig, SpiderClips.Bite, .44f);
        Assert.True(rearUp.World[(int)SpiderSkeleton.NearLeg1Foot].Translation.Y > .7f);
        Assert.True(lunge.World[(int)SpiderSkeleton.Thorax].Translation.X > start.World[(int)SpiderSkeleton.Thorax].Translation.X + .3f);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    [InlineData(52)]
    public void GiantSpiderApproachesAndBitesOnce(int distance)
    {
        using var world = Arena(distance, seed: 7);
        var spider = Assert.Single(world.Level.Enemies.All);
        var fang = spider.Colliders.Find("near-fang", Layers.AttackRole)!;
        var struck = false;
        for (var i = 0; i < 200; i++)
        {
            world.Step(default);
            if (fang.Enabled) struck = true;
            else if (struck) break;
        }
        Assert.True(struck);
        Assert.Equal(Roster.HeroHealth - 2, world.Player.Health.Current);
    }

    [Fact]
    public void StandingSwordSwingReachesTheGiantSpider()
    {
        using var world = Arena(56, seed: 7);
        var spider = Assert.Single(world.Level.Enemies.All);
        world.Step(new() { LeftWeaponHeld = true });
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        Assert.True(spider.Health.Current < spider.Health.Maximum);
    }

    [Fact]
    public void SpiderBiteRollsTenPercentPoisonAndOnePercentGreaterPoison()
    {
        using var world = Arena(120, seed: 7);
        var spider = Assert.Single(world.Level.Enemies.All);
        var tuning = world.Setup.Spells;
        // Stop the spider from landing extra bites while poison ticks are measured.
        spider.TakeDamage(spider.Health.Maximum, default);

        var poisoned = 0;
        var greater = 0;
        for (var roll = 0; roll < 100; roll++)
        {
            var effect = spider.BitePoison(world.Player, tuning, roll);
            if (effect is null) continue;
            poisoned++;
            var before = world.Player.Health.Current;
            world.Combat.Statuses.Apply(effect);
            var interval = (int)MathF.Round(tuning.PoisonTickIntervalSeconds / World.TickSeconds);
            for (var i = 0; i < 9 * interval; i++) world.Step(default);
            var dealt = before - world.Player.Health.Current;
            world.Player.Health.Heal(dealt);
            if (dealt == 12) greater++;
            else Assert.Equal(8, dealt);
        }

        Assert.Equal(10, poisoned);
        Assert.Equal(1, greater);
    }

    [Theory]
    [InlineData(0, 12)]  // Roll 0 -> 1% greater poison.
    [InlineData(5, 8)]   // Rolls 1..9 -> 9% ordinary poison (10% total).
    [InlineData(10, 0)]  // Rolls 10..99 -> dry bite.
    public void LiveBiteAppliesExpectedPoisonOutcomeForRoll(int targetRoll, int expectedPoisonDamage)
    {
        var seed = Enumerable.Range(1, 2000).First(candidate => new Random(candidate).Next(100) == targetRoll);
        using var world = Arena(52, seed);
        var spider = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 60 && world.Player.Health.Current == Roster.HeroHealth; i++) world.Step(default);
        var hpAfterBite = Roster.HeroHealth - 2;
        Assert.Equal(hpAfterBite, world.Player.Health.Current);

        if (expectedPoisonDamage == 0)
        {
            Assert.Empty(world.Combat.Statuses.Active);
            return;
        }

        var status = Assert.IsType<PoisonStatusEffect>(Assert.Single(world.Combat.Statuses.Active));
        Assert.Equal(spider.Id, status.Source);
        spider.TakeDamage(spider.Health.Maximum, default);
        var interval = (int)MathF.Round(world.Setup.Spells.PoisonTickIntervalSeconds / World.TickSeconds);
        for (var i = 0; i < 9 * interval; i++) world.Step(default);
        Assert.Equal(hpAfterBite - expectedPoisonDamage, world.Player.Health.Current);
        Assert.Empty(world.Combat.Statuses.Active);
    }

    [Fact]
    public void BlockingASpiderBitePreventsPoison()
    {
        // Find a seed whose first Next(100) roll is < 10 so an unblocked bite would poison.
        var poisonSeed = Enumerable.Range(1, 500).First(seed => new Random(seed).Next(100) < 10);
        using var world = Arena(120, poisonSeed);
        world.Arsenal.EquipWeapons(new(WeaponId.RoundShield, WeaponId.Sword));
        var blocks = 0;
        world.Player.Blocked += _ => blocks++;
        for (var tick = 0; tick < 200 && blocks == 0; tick++) world.Step(new() { LeftWeaponHeld = true });
        Assert.Equal(1, blocks);
        Assert.Equal(Roster.HeroHealth, world.Player.Health.Current);
        Assert.Empty(world.Combat.Statuses.Active);
    }

    [Fact]
    public void GiantSpiderAppearsInForestEncountersAndGiantForestRecipe()
    {
        var forest = Overworld.Population("forest");
        Assert.True(forest.Weights.TryGetValue(Roster.GiantSpider.Key, out var weight) && weight > 0);
        var recipe = Recipes.Require("giant-forest");
        Assert.Contains(recipe.Enemies, choice => choice.Enemy == Roster.GiantSpider.Key);
    }
}
