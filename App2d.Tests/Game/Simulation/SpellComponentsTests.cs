using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;
using App2d.Simulation.Spells;

namespace App2d.Tests.Game.Simulation;

public sealed class SpellComponentsTests
{
    [Fact]
    public void CastUsesTheWorldTuningAndOnlyChargesOnceOnRelease()
    {
        var tuning = new SpellTuning { FireballCost = 7, FireballSeconds = .25f, FireballDamage = 9, EnergyPerSecond = 2 };
        var caster = new SpellCaster(new Health(30), tuning, static () => default, static _ => { });
        caster.Equip(new(SpellId.Fireball, default, default, default));
        var press = new PlayerCommand { Spell1Held = true };
        caster.SetInput(press, default, canStart: true);
        caster.Advance(.25f);
        Assert.Null(caster.Resolve());
        Assert.True(caster.Capture().IsSpellReady);
        Assert.Equal(tuning.StartingEnergy, caster.Capture().Energy);

        caster.Interrupt(includeReady: false);
        caster.SetInput(default, press, canStart: false);
        var spell = Assert.IsType<SpellDefinition>(caster.Resolve());
        Assert.Equal(SpellDelivery.Projectile, spell.Delivery);
        Assert.Equal(new SpellStats(7, .25f, 9), spell.Stats(tuning));
        Assert.Null(caster.Resolve());
        Assert.Equal(83, caster.Capture().Energy);
        caster.Advance(.25f);
        Assert.Equal(83, caster.Capture().Energy);
        caster.Advance(.25f);
        Assert.Equal(84, caster.Capture().Energy);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void MissStopsAtNearestSolidWallAndIgnoresSensors(int facing)
    {
        var collision = new CollisionSystem2D();
        var targeting = new SpellTargeting(collision, Layers.World, Faction.Player, new SpellTuning());
        Assert.Equal(new Vector2f(facing * 220, 0), targeting.Find(default, facing, null).Position);
        foreach (var distance in new[] { 160, 100, 40 })
        {
            var wall = collision.AddCollider(AxisAlignedRectangle2D.FromSize(10, 10));
            wall.Position = new(facing * distance, 0);
            wall.CollisionLayer = Layers.World;
            wall.IsSensor = distance == 40;
        }

        var result = targeting.Find(default, facing, null);
        Assert.Null(result.Victim);
        Assert.Equal(new Vector2f(facing * 95, 0), result.Position);
        var inside = new Vector2f(facing * 100, 0);
        Assert.Equal(inside, targeting.Find(inside, facing, null).Position);
    }
}
