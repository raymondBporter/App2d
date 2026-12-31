using App2d.Core.Library.Materials;
using App2d.Simulation.Crossing;
using App2d.Simulation.Level;
using System.Text.Json;

namespace App2d.Tests.Game;

public sealed class MatterTests
{
    private static void Step(MatterField f, int ticks, float wind = 0, float rain = 0)
    {
        for (int i = 0; i < ticks; ++i) f.Step(1f / 60, wind, rain);
    }

    [Fact]
    public void EveryMaterialHasAUsableReferenceProfile()
    {
        foreach (var kind in Enum.GetValues<Material>())
        {
            var p = MaterialProfiles.Get(kind);
            Assert.Equal(kind, p.Kind);
            Assert.True(p.Weight > 0 && p.Durability > 0);
            Assert.InRange(p.Friction, 0, 1);
            Assert.InRange(p.Flammability, 0, 1);
            Assert.InRange(p.Conductivity, 0, 1);
        }
    }

    [Fact]
    public void ScalingChangesMassWithoutChangingTheMaterialOrItsBuoyancy()
    {
        var wood = MaterialProfiles.Get(Material.Wood);
        var log = wood.Scaled(4);
        Assert.Equal(wood with { Mass = 76 }, log);
        Assert.Equal(wood, MaterialProfiles.Get(Material.Wood));
        Assert.Equal(-1f, log.BuoyantAcceleration(-1));
        Assert.Equal(log.Buoyancy - 1, log.BuoyantAcceleration(2));
    }

    [Fact]
    public void ContentKeysSelectTheMaterialAndSize()
    {
        Assert.True(ContentMaterials.For("log").BuoyantAcceleration(1) > 0);
        Assert.True(ContentMaterials.For("iron").BuoyantAcceleration(1) < 0);
        Assert.True(ContentMaterials.For("copper").Conductivity > ContentMaterials.For("timber").Conductivity);
        Assert.True(ContentMaterials.For("horse").Mass > ContentMaterials.For("player").Mass);
    }

    [Fact]
    public void SecondCutDropsTimberAndTheFallingTrunkSmashesACrate()
    {
        var f = new MatterField();
        int wood = 0;
        f.Drop += (_, key, count) => { if (key == "wood") wood += count; };
        var tree = f.Bodies.Single(b => b.X == 1500);
        var crate = f.Bodies.Single(b => b.X == 1640);
        f.Cast(MatterPower.Chop, new(1500, 34), 1);
        Assert.False(tree.Released);
        f.Cast(MatterPower.Chop, new(1500, 34), 1);
        Step(f, 125);
        Assert.Equal(MatterKind.Log, tree.Kind);
        Assert.False(crate.Active);
        Assert.Equal(5, wood);
        Assert.NotNull(f.Surface(1520, 5));
    }

    [Fact]
    public void FallingAwayFromTheCrateSparesIt()
    {
        var f = new MatterField();
        for (int i = 0; i < 2; ++i) f.Cast(MatterPower.Chop, new(1500, 40), -1);
        Step(f, 125);
        Assert.Contains(f.Bodies, b => b.X < 1500 && b.Kind == MatterKind.Log);
        Assert.Contains(f.Bodies, b => b.X == 1640 && b.Active);
    }

    [Fact]
    public void CutTheBridgeAndDrainOrFreezeTheWater()
    {
        var f = new MatterField();
        Assert.Equal(16f, f.Surface(3072, 0));
        f.Cast(MatterPower.Chop, new(2820, 35), 1);
        Assert.All(f.Bodies.Where(b => b.Kind == MatterKind.Bridge), b => Assert.True(b.Released));
        f.Cast(MatterPower.Chop, new(3430, 39), 1);
        Step(f, 180);
        Assert.Equal(-66, f.WaterLevel);
        f.Cast(MatterPower.Ice, new(3024, 22), 1);
        Assert.Equal(-63f, f.Surface(3024, -65));
        f.Cast(MatterPower.Chop, new(3430, 39), 1);
        Step(f, 60);
        Assert.Equal(-66, f.WaterLevel);
        f.Cast(MatterPower.Fire, new(3100, 35), 1);
        Step(f, 310);
        Assert.Equal(0, f.WaterLevel);
        Assert.Contains(f.Bodies, b => b.Kind == MatterKind.Bridge && b.Y > -20);
    }

    [Fact]
    public void LightningCrossesFiveConductorsAndTriggersOreDrop()
    {
        var f = new MatterField();
        int ore = 0;
        f.Drop += (_, key, count) => { if (key == "ore") ore += count; };
        f.Cast(MatterPower.Lightning, new(4060, 31), 1);
        Assert.Equal(6, f.Effects.Count(e => e.Power == MatterPower.Lightning));
        Step(f, 40);
        Assert.DoesNotContain(f.Bodies, b => b.Kind == MatterKind.Keg && b.X == 4540 && b.Active);
        Assert.Equal(4, ore);
    }

    [Fact]
    public void IceQuenchesAFuseBeforeItDetonates()
    {
        var f = new MatterField();
        f.Cast(MatterPower.Fire, new(1680, 20), 1);
        Step(f, 6);
        Assert.Contains(f.Bodies, b => b.Burning);
        f.Cast(MatterPower.Ice, new(1680, 20), 1);
        Step(f, 120);
        Assert.DoesNotContain(f.Bodies, b => b.Burning);
        Assert.Contains(f.Bodies, b => b.Kind == MatterKind.Keg && b.X == 1750 && b.Active);
    }

    [Fact]
    public void ReleasedLoadTriggersTheBarrel()
    {
        var f = new MatterField();
        f.Cast(MatterPower.Chop, new(3650, 125), 1);
        Step(f, 65);
        Assert.Contains(f.Bodies, b => b.Kind == MatterKind.Cargo && b.Released);
        Assert.DoesNotContain(f.Bodies, b => b.Kind == MatterKind.Keg && b.Active && Math.Abs(b.X - 3650) < 60);
    }

    [Fact]
    public void SlowChangesTheGravityArcWithoutChangingTheClock()
    {
        var slow = new MatterField();
        var normal = new MatterField();
        slow.Cast(MatterPower.Slow, new(808, 55), 1);
        foreach (var f in new[] { normal, slow })
        {
            f.Cast(MatterPower.Gravity, new(808, 55), 1);
            Step(f, 50);
        }
        Assert.Equal(normal.Time, slow.Time);
        Assert.True(normal.Bodies[0].Y - slow.Bodies[0].Y > 85);
    }

    [Fact]
    public void JsonSnapshotRestoresTheSameMotionAndHeat()
    {
        var a = new MatterField();
        a.Cast(MatterPower.Gravity, new(1740, 26), 1);
        a.Cast(MatterPower.Fire, new(1750, 26), 1);
        Step(a, 12);
        var b = new MatterField();
        b.Restore(JsonSerializer.Deserialize<MatterSnapshot>(JsonSerializer.Serialize(a.Capture()))!);
        Step(a, 36, .57f);
        Step(b, 36, .57f);
        Assert.Equal(JsonSerializer.Serialize(a.Capture()), JsonSerializer.Serialize(b.Capture()));
    }

    [Fact]
    public void EarthRaisesCargoAndRetractsToLeaveTheRouteOpen()
    {
        var f = new MatterField();
        f.Cast(MatterPower.Earth, new(808, 25), 1);
        Step(f, 60);
        Assert.True(f.Bodies[0].Y > 135);
        Assert.Equal(133f, f.Surface(848, 130));
        Step(f, 470);
        Assert.Null(f.Surface(848, 130));
        Assert.True(f.Bodies[0].Y < 40);
    }

    [Fact]
    public void OppositeGustsAndPullRedirectLooseProps()
    {
        var right = new MatterField();
        var left = new MatterField();
        var pulled = new MatterField();
        right.Cast(MatterPower.Wind, new(808, 36), 1);
        left.Cast(MatterPower.Wind, new(808, 36), -1);
        pulled.Cast(MatterPower.Pull, new(725, 36), 1);
        Step(right, 6); Step(left, 6); Step(pulled, 6);
        Assert.True(right.Bodies[0].X > 900);
        Assert.True(left.Bodies[0].X < 710);
        Assert.InRange(pulled.Bodies[0].X, 710, 790);
        Assert.True(pulled.Bodies[0].Y > right.Bodies[0].Y);
    }

    [Fact]
    public void RebuildingRecoversTheOriginalSlatsAfterTheyDrift()
    {
        var f = new MatterField();
        var initial = f.Bodies.Where(b => b.Kind == MatterKind.Bridge).Select(b => (b.Id, b.Center)).ToArray();
        Assert.False(f.TryBuild(2760));
        f.Cast(MatterPower.Chop, new(3324, 40), 1);
        Step(f, 96);
        Assert.False(f.BridgeIntact);
        Assert.True(f.TryBuild(3390));
        Assert.Equal(initial, f.Bodies.Where(b => b.Kind == MatterKind.Bridge).Select(b => (b.Id, b.Center)).ToArray());
        Assert.True(f.BridgeIntact);
        Assert.Equal(16f, f.Surface(2990, 0));
        Assert.False(f.TryBuild(2770));
        f.Cast(MatterPower.Chop, new(2820, 35), 1);
        Assert.False(f.BridgeIntact);
    }

    [Fact]
    public void LiftCarriesACrateAndResumesAtTheSamePhase()
    {
        var f = new MatterField();
        Assert.True(f.TryBuild(808));
        Assert.False(f.TryBuild(808));
        Assert.Equal(6f, f.Surface(765, 0));
        Step(f, 201);
        Assert.Equal(236f, f.LiftY);
        Assert.InRange(f.Bodies[0].Y, 257f, 259f);
        var b = new MatterField();
        b.Restore(JsonSerializer.Deserialize<MatterSnapshot>(JsonSerializer.Serialize(f.Capture()))!);
        Step(f, 114);
        Step(b, 114);
        Assert.Equal(f.LiftY, b.LiftY);
        Assert.Equal(f.Bodies[0].Y, b.Bodies[0].Y);
        Assert.True(b.TryBuild(1200));
        Assert.False(b.OverLift(808));
        Assert.True(b.OverLift(1201));
        b.Cast(MatterPower.Blast, new(1200, 20), 1);
        Assert.False(b.HasLift);
    }

    [Fact]
    public void RepeatedSalvageCannotProduceMoreTimberThanItCostsToBuild()
    {
        var f = new MatterField();
        int timber = 0;
        f.Drop += (_, key, amount) => { if (key == "wood") timber += amount; };
        for (var round = 0; round < 2; ++round)
        {
            f.Strike(new(3072, 15), new(1000, 0), 245);
            Assert.Equal(round + 1, timber);
            Assert.True(f.TryBuild(3370));
        }
    }
}
