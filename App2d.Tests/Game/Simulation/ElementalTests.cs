using App2d.Animation;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class ElementalTests
{
    private static World Arena(EnemyType type, float distance, int seed = 1)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(seed, ThingKind.Enemy, null, true, new(distance, 42)) { Enemy = type }
        ])
        { PlayerMaximumHealth = 50 });
    }

    [Theory]
    [InlineData("earth-elemental", 38, CharacterAnimator.Attack, 3)]
    [InlineData("water-elemental", 31, CharacterAnimator.CloseAttack, 1)]
    [InlineData("water-elemental", 190, CharacterAnimator.Attack, 2)]
    public void FistsAndWaterShotsLand(string key, float distance, string action, int damage)
    {
        var type = ThingTypes.Require(key).Enemy!;
        using var world = Arena(type, distance);
        var enemy = Assert.Single(world.Level.Enemies.All);
        world.Step(default);
        Assert.Equal(action, enemy.ActionName);
        var shot = false;
        for (var tick = 0; tick < 90 && world.Player.Health.Current == 50; tick++)
        {
            world.Step(default);
            if (enemy.Shots.Count == 0) continue;
            Assert.Equal(ProjectileId.Water, Assert.Single(enemy.Shots).ProjectileId);
            shot = true;
        }
        Assert.Equal(distance > 100, shot);
        Assert.Equal(50 - damage, world.Player.Health.Current);
    }

    [Theory]
    [InlineData("air-elemental", SpellId.Lightning, SpellId.EnergyBolt)]
    [InlineData("fire-elemental", SpellId.Fireball, SpellId.Explode, SpellId.Flamestrike)]
    public void CastersUseTheirOwnSpells(string key, params SpellId[] spells)
    {
        var type = ThingTypes.Require(key).Enemy!;
        Assert.Equal(spells, type.Spells.Select(s => s.Id));
        var seen = new HashSet<SpellId>();
        for (var seed = 1; seed < 30 && seen.Count < spells.Length; seed++)
        {
            using var world = Arena(type, 220, seed);
            var enemy = Assert.Single(world.Level.Enemies.All);
            world.Step(default);
            var spell = enemy.Spells.ActiveSpell;
            Assert.Contains(spell, spells);
            if (!seen.Add(spell)) continue;
            for (var tick = 0; tick < 150 && world.Player.Health.Current == 50; tick++) world.Step(default);
            Assert.True(world.Player.Health.Current < 50, $"{spell} did not land.");
        }
        Assert.True(seen.SetEquals(spells));
    }
}
