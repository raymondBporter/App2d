using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class UndeadTests
{
    [Fact]
    public void BareSkeletonUsesOnlyItsFist()
    {
        var type = Roster.Skeleton;
        Assert.Same(PersonSkeleton.Skeleton, type.Character.Skeleton);
        Assert.Empty(type.Character.Worn);
        Assert.Equal(1, type.Health);
        var fist = Assert.Single(type.Character.Action("attack")!.Hits);
        Assert.Equal("right-hand", fist.Collider);
        Assert.Equal(1, fist.Strike.Damage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EachPlacementRollsOneToThreeDistinctArmorSlotsAndKeepsItsKit(bool knight)
    {
        var type = knight ? Roster.SkeletonKnight : Roster.SkeletonArcher;
        string[] finishes = knight ? ["plate", "chainmail"] : ["leather", "studded-leather", "ringmail"];
        var weapons = new HashSet<string>();
        var counts = new HashSet<int>();
        for (var seed = 1; seed <= 60; seed++)
        {
            var character = type.Loadout!(seed).Character;
            var armor = character.Body.Where(part => part.Name.StartsWith("armor/", StringComparison.Ordinal)).ToArray();
            Assert.InRange(armor.Length, 1, 3);
            Assert.Equal(armor.Length, armor.Select(part => part.Mount).Distinct().Count());
            Assert.All(armor, part => Assert.Contains(finishes, id => part.Name.StartsWith($"armor/{id}-", StringComparison.Ordinal)));
            counts.Add(armor.Length);
            var held = Assert.Single(character.Worn);
            // The melee weapons share the "weapon" slot. Their catalog colliders distinguish them.
            var weapon = knight ? WeaponCatalog.All.Single(item =>
                item.Rules.Colliders == held.Pieces.Single().Colliders).Id : held.Name;
            weapons.Add(weapon);
            var again = type.Loadout(seed).Character;
            if (knight) Assert.Equal(held.Pieces.Single().Colliders, Assert.Single(again.Worn).Pieces.Single().Colliders);
            else Assert.Equal(weapon, Assert.Single(again.Worn).Name);
            Assert.Equal(character.Body.Select(p => (p.Name, p.Mount)), again.Body.Select(p => (p.Name, p.Mount)));
            foreach (var action in character.Actions) character.Resolve(action);
            if (!knight) Assert.True(character.Action("attack")!.Projectile!.Pointed);
        }
        Assert.Equal(3, counts.Count);
        Assert.True(weapons.SetEquals(knight
            ? ["sword", "falchion", "spear", "short-spear", "buckler", "round-shield", "heater-shield", "tower-shield"]
            : ["bow"]));
    }

    private static World Arena(int seed, SpellTuning tuning, EnemyType? type = null, float distance = 260)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(seed, ThingKind.Enemy, null, true, new(distance, 35)) { Enemy = type ?? Roster.SkeletonMage },
        ])
        { Spells = tuning, PlayerMaximumHealth = 50 });
    }

    [Theory]
    [InlineData("skeleton", 1)]
    [InlineData("skeleton-knight", 1)]
    [InlineData("skeleton-knight", 4)]
    [InlineData("skeleton-knight", 6)]
    [InlineData("skeleton-knight", 8)]
    [InlineData("skeleton-knight", 12)]
    [InlineData("skeleton-knight", 11)]
    [InlineData("skeleton-knight", 14)]
    [InlineData("skeleton-knight", 19)]
    [InlineData("skeleton-archer", 1)]
    public void SkeletonsApproachAndLandTheirAttack(string key, int seed)
    {
        var type = Roster.Enemies.Single(enemy => enemy.Key == key);
        using var world = Arena(seed, new(), type, 190);
        for (var i = 0; i < 6 / World.TickSeconds && world.Player.Health.Current == 50; i++) world.Step(default);
        Assert.True(world.Player.Health.Current < 50);
    }

    [Fact]
    public void EveryOffensiveSpellChargesOnThePlayerTimerAndHurtsThePlayer()
    {
        var tuning = new SpellTuning { PoisonTickIntervalSeconds = .2f, FireballDamage = 7, EnergyBoltSeconds = .25f };
        var seen = new HashSet<SpellId>();
        var offensive = SpellCatalog.All.Where(s => !s.IsSelfCast).Select(s => s.Id).ToArray();
        for (var seed = 1; seed <= 50 && seen.Count < offensive.Length; seed++)
        {
            using var world = Arena(seed, tuning);
            var mage = Assert.Single(world.Level.Enemies.All);
            world.Step(default);
            var id = mage.Spells.ActiveSpell;
            Assert.NotEqual(SpellId.None, id);
            Assert.False(SpellCatalog.IsSelfCast(id));
            if (!seen.Add(id)) continue;
            var ticks = 1;
            while (mage.Spells.IsCasting && ticks < 150)
            {
                world.Step(default);
                ticks++;
            }
            Assert.InRange(Math.Abs(ticks * World.TickSeconds - tuning.For(id).CastSeconds), 0, World.TickSeconds + .00001f);
            for (var i = 0; i < 2 / World.TickSeconds && world.Player.Health.Current == 50; i++) world.Step(default);
            var damage = id == SpellId.Poison ? tuning.PoisonTickDamage : tuning.DamageOf(id);
            Assert.True(world.Player.Health.Current == 50 - damage, $"{id} dealt {50 - world.Player.Health.Current} instead of {damage}.");
            Assert.Equal(mage.Health.Maximum, mage.Health.Current);
        }
        Assert.True(seen.SetEquals(offensive));
    }

    [Fact]
    public void HittingTheMageInterruptsTheCast()
    {
        using var world = Arena(1, new());
        var mage = Assert.Single(world.Level.Enemies.All);
        world.Step(default);
        Assert.True(mage.Spells.IsCasting);
        mage.TakeDamage(1, default);
        Assert.False(mage.Spells.IsCasting);
        for (var i = 0; i < 1 / World.TickSeconds; i++) world.Step(default);
        Assert.Equal(50, world.Player.Health.Current);
    }
}
