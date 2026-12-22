using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>Every zone of four worlds. They are built once, for all the test classes that look at them.</summary>
public sealed class GeneratedZones
{
    private static readonly Lazy<ImmutableArray<ImmutableArray<BuiltZone>>> Built = new(BuildAll);

    /// <summary>The zones of each world, from left to right.</summary>
    internal ImmutableArray<ImmutableArray<BuiltZone>> Worlds { get; } = Built.Value;

    internal IEnumerable<BuiltZone> All => Worlds.SelectMany(zones => zones);

    internal static WorldPlan Plan(int world) => WorldPlan.Create((ulong)world + 1);

    private static ImmutableArray<ImmutableArray<BuiltZone>> BuildAll()
    {
        var hero = LevelFiles.HeroTraversal();
        var plans = Enumerable.Range(0, 4).Select(Plan).ToArray();
        var zones = new BuiltZone[plans.Length * WorldPlan.DefaultZoneCount];
        Parallel.For(0, zones.Length, index =>
        {
            var (world, zone) = Math.DivRem(index, WorldPlan.DefaultZoneCount);
            zones[index] = ZoneBuilder.Build(plans[world], zone, hero);
        });
        return [.. zones.Chunk(WorldPlan.DefaultZoneCount).Select(world => world.ToImmutableArray())];
    }
}

public sealed class ZoneBuilderTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    [Fact]
    public void TheGroundRouteCrossesTheZoneBothWays()
    {
        Assert.All(zones.All, zone =>
        {
            var (first, last) = OpenColumns(zone);
            Assert.True(zone.Reach.IsReached(first, zone.Ground[0]));
            Assert.True(zone.Reach.IsReached(last, zone.Ground[^1]));
        });
        Assert.All(zones.Worlds.Index(), world => Assert.All(GeneratedZones.Plan(world.Index).Gates.Skip(1).SkipLast(1).Index(), gate =>
        {
            Assert.Equal(gate.Item.Ground, world.Item[gate.Index].Ground[^1]);
            Assert.Equal(gate.Item.Ground, world.Item[gate.Index + 1].Ground[0]);
        }));
    }

    [Fact]
    public void NoFloorIsLost() => Assert.All(zones.All, zone => Assert.Empty(zone.Reach.LostFloors));

    [Fact]
    public void RepairLaddersAreAtMostTwelveTiles() => Assert.All(zones.All, zone => Assert.All(zone.RepairLadders, length => Assert.InRange(length, 1, 12)));

    [Fact]
    public void EveryGroundTileHasAWayDownWithin250() =>
        Assert.All(zones.All, zone => Assert.All(Columns(zone), x => Assert.Contains(zone.Ways, way => way.Direction == -1 && Math.Abs(way.X - x) <= 250)));

    [Fact]
    public void AWayDownLeadsToFortyTilesOfFloorTwentyBelow() =>
        Assert.All(zones.All, zone => Assert.All(zone.Ways.Where(way => way.Direction == -1), way => Assert.True(ReachedFloorTiles(zone, way.X - 120, way.X + 120, belowGroundBy: 20) >= 40)));

    [Fact]
    public void ACaveCrossingIsFloorOnBothSidesOfTheGate()
    {
        var crossings = 0;
        foreach (var (world, built) in zones.Worlds.Index())
        {
            foreach (var (index, gate) in GeneratedZones.Plan(world).Gates.Index())
            {
                if (gate.Cave is { } cave)
                {
                    Assert.True(built[index - 1].Check.CanStand(gate.X - 1, cave));
                    Assert.True(built[index].Check.CanStand(gate.X, cave));
                    crossings++;
                }
            }
        }

        Assert.NotEqual(0, crossings);
    }

    [Fact]
    public void TheFirstNinetyTilesAreFlatEnoughAndHaveNoPit() => Assert.All(zones.Worlds, world =>
    {
        var zone = world[0];
        Assert.All(Enumerable.Range(0, 90), x => Assert.True(Math.Abs(zone.Ground[x + 1] - zone.Ground[x]) <= 1));
        Assert.DoesNotContain(zone.Places, place => place.Id == "spike-pit" && place.Left < 90);
    });

    [Fact]
    public void CavesHaveABackWallAndOpenGroundHasNone() => Assert.All(zones.All, zone =>
    {
        var canvas = zone.Canvas;
        foreach (var x in Columns(zone))
        {
            var ground = zone.Ground[x - zone.Plan.Left];
            for (var y = 0; y <= ground - 20; y++)
            {
                Assert.True(canvas.Kind(x, y).IsSolid() || canvas.BackWall(x, y) is not null, $"No back wall at {x}, {y}.");
            }

            // A ruin is an inside too, also where its roof has a hole.
            var isInside = zone.Places.Any(place => place.Id == "small-ruin" && x >= place.Left && x < place.Left + place.Width);
            if (!isInside && !Enumerable.Range(ground, WorldPlan.Height - ground).Any(y => canvas.Kind(x, y).IsSolid()))
            {
                Assert.Null(canvas.BackWall(x, ground));
            }
        }
    });

    [Fact]
    public void DeepLoopsComeInAtLeastThreeShapes() =>
        Assert.True(zones.All.SelectMany(zone => zone.Places).Where(place => place.Id == "deep-loop").Select(place => place.Shape).Distinct().Count() >= 3);

    [Fact]
    public void AZoneIsTheSameWhenBuiltAlone() => Assert.Equal(Cells(zones.Worlds[2][5]), Cells(ZoneBuilder.Build(GeneratedZones.Plan(2), 5, LevelFiles.HeroTraversal())));

    private static IEnumerable<int> Columns(BuiltZone zone) => Enumerable.Range(zone.Plan.Left, zone.Plan.Width);

    /// <summary>The first and last column that are not the rock at an end of the world.</summary>
    private static (int First, int Last) OpenColumns(BuiltZone zone)
    {
        var (first, last) = (zone.Plan.Left, zone.Plan.Left + zone.Plan.Width - 1);
        return (zone.Plan.Index == 0 ? first + 6 : first, zone.Plan.Index == WorldPlan.DefaultZoneCount - 1 ? last - 6 : last);
    }

    private static int ReachedFloorTiles(BuiltZone zone, int left, int right, int belowGroundBy) =>
        Columns(zone).Where(x => x >= left && x <= right).Sum(x => Enumerable.Range(0, zone.Ground[x - zone.Plan.Left] - belowGroundBy + 1).Count(y => zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)));

    private static (TileKind2D, byte, byte?)[] Cells(BuiltZone zone) =>
        [.. Columns(zone).SelectMany(x => Enumerable.Range(0, WorldPlan.Height).Select(y => (zone.Canvas.Kind(x, y), zone.Canvas.Tileset(x, y), zone.Canvas.BackWall(x, y))))];
}
