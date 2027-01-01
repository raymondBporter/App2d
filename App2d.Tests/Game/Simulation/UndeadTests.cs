using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class UndeadTests
{
    [Fact]
    public void GhostCanOpenWithAnyOfItsSpellsAndDoesNotKeepRefreshingCurse()
    {
        var openings = new HashSet<SpellId>();
        for (var seed = 1; seed <= 50 && openings.Count < 3; seed++)
        {
            using var world = Arena(seed, new(), Roster.Ghost);
            var ghost = Assert.Single(world.Level.Enemies.All);
            world.Step(default);
            var spell = ghost.Spells.ActiveSpell;
            Assert.True(spell is SpellId.Curse or SpellId.MagicDart or SpellId.Fireball);
            if (!openings.Add(spell)) continue;
            for (var i = 0; i < 75 && world.Player.Health.Current == 50; i++) world.Step(default);
            if (spell == SpellId.Curse)
            {
                Assert.Equal(40, world.Player.Health.Maximum);
                for (var i = 0; i < 450; i++)
                {
                    world.Step(default);
                    Assert.NotEqual(SpellId.Curse, ghost.Spells.ActiveSpell);
                }
            }
            else Assert.Equal(50 - world.Setup.Spells.DamageOf(spell), world.Player.Health.Current);
        }
        Assert.Equal(3, openings.Count);
    }

    [Fact]
    public void GhostBacksAwayButSwipesInReach()
    {
        using var world = Arena(4, new(), Roster.Ghost, 90);
        var ghost = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 30; i++) world.Step(default);
        Assert.True(ghost.Position.X > 110);
        Assert.InRange(ghost.Position.Y, 35, 37);
        using var close = Arena(4, new(), Roster.Ghost, 40);
        for (var i = 0; i < 35; i++) close.Step(default);
        Assert.Equal(48, close.Player.Health.Current);
        Assert.False(Assert.Single(close.Level.Enemies.All).Spells.IsCasting);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    public void DartAlwaysDamagesButOnlyInterruptsOnSuccessfulRoll(float chance)
    {
        var tuning = new SpellTuning { MagicDartInterruptChance = chance, EnergyBoltSeconds = .85f };
        var type = Roster.Ghost with { SpellIndex = static (_, _) => 0 };
        using var world = Arena(3, tuning, type, 180);
        world.Step(new() { Spell1Held = true });
        for (var i = 0; i < 38; i++) world.Step(default);
        Assert.Equal(49, world.Player.Health.Current);
        Assert.Equal(chance == 0, world.Arsenal.IsCasting);
        for (var i = 0; i < 15; i++) world.Step(default);
        Assert.Equal(chance == 0, !world.Player.CaptureState().Spells.EnergyBolts.IsEmpty);
    }

    [Fact]
    public void CurseReducesOnlyTheCapRefreshesWithoutStackingAndExpiresAfterTwentySeconds()
    {
        using var world = Arena(1, new(), Roster.Skeleton, 610);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var hp = world.Player.Health;
        hp.Damage(18);
        void Curse() => world.Combat.Statuses.Apply(new CurseStatusEffect(world.Player, enemy.Id, enemy.Faction,
            world.Setup.Spells.CurseDuration, world.Setup.Spells.CurseReduction));
        Curse();
        Assert.Equal(32, hp.Current);
        Assert.Equal(40, hp.Maximum);
        for (var i = 0; i < 60; i++) world.Step(default);
        Curse();
        Assert.Single(world.Combat.Statuses.Active);
        Assert.Equal(8, hp.Heal(100));
        for (var i = 0; i < 1199; i++) world.Step(default);
        Assert.Equal(40, hp.Maximum);
        world.Step(default);
        Assert.Equal(50, hp.Maximum);
        Assert.Equal(40, hp.Current);
        Assert.Empty(world.Combat.Statuses.Active);
        Curse();
        world.Travel(world.Player.Position);
        world.Step(default);
        Assert.Equal(50, hp.Current);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    public void PlayerDartCanInterruptAnEnemyCaster(float chance)
    {
        var tuning = new SpellTuning { MagicDartInterruptChance = chance, CurseSeconds = .85f };
        var type = Roster.Ghost with { SpellIndex = static (_, _) => 1 };
        using var world = Arena(3, tuning, type, 180);
        world.Arsenal.EquipSpells(SpellLoadout.Starting.With(0, SpellId.MagicDart));
        world.Player.Face(1);
        world.Step(new() { Spell1Held = true });
        var ghost = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 38; i++) world.Step(default);
        Assert.Equal(ghost.Health.Maximum - 1, ghost.Health.Current);
        Assert.Equal(chance == 0, ghost.Spells.IsCasting);
        for (var i = 0; i < 15; i++) world.Step(default);
        Assert.Equal(chance == 0, !ghost.Spells.Curses.IsEmpty);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    public void ZombieWalksWithBothHandsOutAndSwipesOnceForOneDamage(float distance)
    {
        var type = Roster.Zombie;
        Assert.Equal(2, type.Health);
        Assert.True(type.Control.WalkSpeed < Roster.Skeleton.Control.WalkSpeed);
        Assert.Null(type.Character.Clip("run"));
        using var world = Arena(1, new(), type, distance);
        var zombie = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 2 / World.TickSeconds; i++)
        {
            world.Step(default);
            if (i < .4f / World.TickSeconds) continue;
            Assert.Equal("walk", zombie.ActionName);
            var pose = zombie.Pose.World;
            Assert.True(pose[(int)PersonSkeleton.LeftHand].Translation.X - pose[(int)PersonSkeleton.LeftShoulder].Translation.X > .5f);
            Assert.True(pose[(int)PersonSkeleton.RightHand].Translation.X - pose[(int)PersonSkeleton.RightShoulder].Translation.X > .5f);
        }
        Assert.True(Math.Abs(zombie.Position.X) < Math.Abs(distance));
        Assert.Equal(50, world.Player.Health.Current);
        for (var i = 0; i < 3 / World.TickSeconds && world.Player.Health.Current == 50; i++) world.Step(default);
        Assert.Equal(49, world.Player.Health.Current);
        for (var i = 0; i < 1 / World.TickSeconds; i++) world.Step(default);
        Assert.Equal(49, world.Player.Health.Current);
    }

    [Fact]
    public void DiseasedCorpseShamblesSwipesAndCanPoisonOnHit()
    {
        var poisonSeed = Enumerable.Range(1, 500).First(seed => new Random(seed).Next(100) < 20);
        var drySeed = Enumerable.Range(1, 500).First(seed => new Random(seed).Next(100) >= 20);

        using var poisonedWorld = Arena(poisonSeed, new(), Roster.DiseasedCorpse, 80);
        var corpse = Assert.Single(poisonedWorld.Level.Enemies.All);
        for (var i = 0; i < 4 / World.TickSeconds && poisonedWorld.Player.Health.Current == 50; i++)
            poisonedWorld.Step(default);
        Assert.Equal(49, poisonedWorld.Player.Health.Current);
        Assert.True(poisonedWorld.Combat.Statuses.Has(poisonedWorld.Player.Id, StatusEffectKind.Poison));
        Assert.Same(PersonSkeleton.Skeleton, corpse.Character.Skeleton);

        using var dryWorld = Arena(drySeed, new(), Roster.DiseasedCorpse, 80);
        for (var i = 0; i < 4 / World.TickSeconds && dryWorld.Player.Health.Current == 50; i++)
            dryWorld.Step(default);
        Assert.Equal(49, dryWorld.Player.Health.Current);
        Assert.Empty(dryWorld.Combat.Statuses.Active);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    public void HeadlessMutantHasNoHeadAndPunchesThePlayer(float distance)
    {
        var type = Roster.Mutant;
        Assert.Same(PersonSkeleton.Skeleton, type.Character.Skeleton);
        Assert.DoesNotContain(type.Character.Body, part => part.Mount == PersonSkeleton.HeadArt || part.Name == "head");
        Assert.DoesNotContain(type.Character.AllColliders, collider => collider.Name == "head");

        using var world = Arena(1, new(), type, distance);
        for (var i = 0; i < 5 / World.TickSeconds && world.Player.Health.Current == 50; i++)
            world.Step(default);
        Assert.True(world.Player.Health.Current <= 48);
    }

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

    [Theory]
    [InlineData("skeleton-mage")]
    [InlineData("orc-magi")]
    [InlineData("lich")]
    [InlineData("skeleton-magi")]
    public void EveryOffensiveSpellChargesOnThePlayerTimerAndAffectsThePlayer(string key)
    {
        var type = Roster.Enemies.Single(enemy => enemy.Key == key);
        var tuning = new SpellTuning { PoisonTickIntervalSeconds = .2f, FireballDamage = 7, EnergyBoltSeconds = .25f };
        var seen = new HashSet<SpellId>();
        var offensive = SpellCatalog.All.Where(s => !s.IsSelfCast).Select(s => s.Id).ToArray();
        for (var seed = 1; seed <= 50 && seen.Count < offensive.Length; seed++)
        {
            using var world = Arena(seed, tuning, type);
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
            Assert.Equal(id == SpellId.Curse ? 40 : 50, world.Player.Health.Maximum);
            Assert.Equal(world.Player.Health.Maximum - damage, world.Player.Health.Current);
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
