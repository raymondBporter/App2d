using App2d.Core.Tiles;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>The worlds of the seeds 1 to 4. They are made once, for all the test classes that look at them.</summary>
public sealed class GeneratedZones
{
    private static readonly Lazy<ImmutableArray<GeneratedWorld>> Made = new(() => [.. Enumerable.Range(0, 4).Select(world => WorldGenerator.Create((ulong)world + 1, LevelFiles.HeroTraversal()))]);

    internal ImmutableArray<GeneratedWorld> Whole { get; } = Made.Value;

    /// <summary>The zones of each world, from left to right.</summary>
    internal ImmutableArray<ImmutableArray<BuiltZone>> Worlds { get; } = [.. Made.Value.Select(world => world.Zones)];

    internal IEnumerable<BuiltZone> All => Worlds.SelectMany(zones => zones);

    internal static WorldPlan Plan(int world) => WorldPlan.Create((ulong)world + 1);

    internal static IEnumerable<int> Columns(BuiltZone zone) => Enumerable.Range(zone.Plan.Left, zone.Plan.Width);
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
        Assert.All(zones.All, zone => Assert.All(GeneratedZones.Columns(zone), x => Assert.Contains(zone.Ways, way => way.Direction == -1 && Math.Abs(way.X - x) <= 250)));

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
        foreach (var x in GeneratedZones.Columns(zone))
        {
            var ground = zone.Ground[x - zone.Plan.Left];
            for (var y = 0; y <= ground - 20; y++)
            {
                Assert.True(canvas.Kind(x, y).IsSolid() || canvas.BackWall(x, y) is not null, $"No back wall at {x}, {y}.");
            }

            // A building is an inside too, also where its roof has a hole.
            var isInside = zone.Places.Any(place => place.Id is "small-ruin" or "castle-tower" or "ruined-building" && x >= place.Left && x < place.Left + place.Width);
            if (!isInside && !Enumerable.Range(ground, WorldPlan.Height - ground).Any(y => canvas.Kind(x, y).IsSolid()))
            {
                Assert.Null(canvas.BackWall(x, ground));
            }
        }
    });

    [Fact]
    public void EveryPostCarriesItsHeadAndStandsOnSomething()
    {
        var posts = zones.All.SelectMany(zone => zone.Canvas.Posts.Select(post => (zone, post))).ToArray();
        Assert.NotEmpty(posts);
        Assert.Empty(posts.Where(item => !item.zone.Canvas.Kind(item.post.X, item.post.Y + 1).IsSolid())
            .Select(item => $"The post at {item.post} has no head."));
        Assert.Empty(posts.Where(item => !Stands(item.zone.Canvas, item.post)).Select(item => $"The post at {item.post} ends in the air."));

        static bool Stands(WorldCanvas canvas, Vector2i post)
        {
            var y = post.Y;
            while (y >= 0 && !canvas.Kind(post.X, y).IsSolid() && canvas.BackWall(post.X, y) is not null)
            {
                y--;
            }

            return y < 0 || canvas.Kind(post.X, y).IsSolid();
        }
    }

    [Fact]
    public void RockHangsOnlyFromRock()
    {
        // A passage that is open above its roof on the right, as where another one leaves it.
        const int Floor = 10, Roof = 30, Width = 80, Open = 40;
        var canvas = new WorldCanvas(0, Width);
        canvas.Rock(0, 0, Width - 1, 60, 1);
        canvas.Hollow(0, Floor, Width - 1, Roof - 1, 2);
        canvas.Hollow(Open, Roof, Width - 1, Roof + 4, 2);
        var site = new PlaceSite(canvas, new(0, 1, 2), new Random(1), new(0, new int[Width], new int[Width]), 0, Width, shape: 0);

        CaveTools.HangRock(site, 0, [.. Enumerable.Repeat(Roof, Width)], share: 1f);

        var hanging = Enumerable.Range(0, Width).Where(x => canvas.Kind(x, Roof - 1).IsSolid()).ToArray();
        Assert.NotEmpty(hanging);
        Assert.All(hanging, x => Assert.InRange(x, 0, Open - 1));
    }

    [Fact]
    public void DeepLoopsComeInAtLeastThreeShapes() =>
        Assert.True(zones.All.SelectMany(zone => zone.Places).Where(place => place.Id == "deep-loop").Select(place => place.Shape).Distinct().Count() >= 3);

    [Fact]
    public void AZoneIsTheSameWhenBuiltAlone()
    {
        var alone = ZoneBuilder.Build(GeneratedZones.Plan(2), 5, LevelFiles.HeroTraversal());
        Assert.Equal(Cells(alone.Plan, zones.Worlds[2][5].Canvas), Cells(alone.Plan, alone.Canvas));
    }

    [Theory]
    [InlineData(103, 120)]
    [InlineData(120, 103)]
    public void ADeepHallBetweenCliffsOfVeryDifferentHeightsIsBuilt(int leftCliff, int rightCliff)
    {
        // Zones have cliffs up to 17 rows apart. Halls of four widths stand beside each other in one block of rock, three of each,
        // because a hall that does not work at once is built again.
        const int Ground = 150, Widths = 4, Attempts = 3, Halls = Widths * Attempts, Room = 130;
        var hall = Place.Require("deep-loop");
        var canvas = new WorldCanvas(0, Halls * Room);
        canvas.Rock(0, 0, (Halls * Room) - 1, WorldPlan.Height - 1, 1);
        var sites = Enumerable.Range(0, Halls).Select(index =>
        {
            var width = hall.Width.Min + (index / Attempts * (hall.Width.Max - hall.Width.Min) / (Widths - 1));
            var cave = Enumerable.Range(0, width).Select(i => leftCliff + ((rightCliff - leftCliff) * i / (width - 1))).ToArray();
            var site = new PlaceSite(canvas, new(0, 1, 2), new Random(index), new((index * Room) + 5, [.. Enumerable.Repeat(Ground, width)], cave), (index * Room) + 5, width, shape: 2);
            hall.Build(site);
            return site;
        }).ToArray();

        // On top of both cliffs, and on the decks that go on from them, the player stands upright.
        const int Top = 11, Headroom = 4;
        Assert.All(sites, site => Assert.All(Enumerable.Range(0, Top), i => Assert.All(Enumerable.Range(0, Headroom), row =>
            Assert.False(canvas.Kind(site.Left + i, leftCliff + row).IsSolid() || canvas.Kind(site.Right - i, rightCliff + row).IsSolid()))));

        var check = new ReachCheck(LevelFiles.HeroTraversal(), canvas.ToReachGrid([]));
        Assert.All(sites.Chunk(Attempts), attempts => Assert.Contains(attempts, site =>
        {
            var reach = check.From(new(site.Left, leftCliff));
            return reach.IsReached(site.Right, rightCliff) && !reach.LostFloors.Any(floor => floor.X >= site.Left && floor.X <= site.Right && floor.Y < Ground);
        }));
    }

    [Fact]
    public void BuildingOnePlaceAgainChangesNoOther() =>
        Assert.Empty(Enumerable.Range(0, 4 * WorldPlan.DefaultZoneCount).AsParallel().SelectMany(index => ChangesToOthers(GeneratedZones.Plan(index / WorldPlan.DefaultZoneCount), index % WorldPlan.DefaultZoneCount)));

    /// <summary>Builds each place of a zone again, and tells of the first cell that changes where another place may be.</summary>
    private static List<string> ChangesToOthers(WorldPlan plan, int zone)
    {
        // The deepest that places on the ground dig.
        const int Burrow = 15, Pit = 3;
        var changes = new List<string>();
        var layout = ZoneBuilder.CreateLayout(plan, zone);
        var attempts = new int[layout.Sites.Length];
        var draft = ZoneBuilder.Draw(plan, zone, layout, attempts);
        var before = Cells(plan.Zones[zone], draft.Canvas);
        foreach (var (index, site) in layout.Sites.Index())
        {
            attempts[index] = 1;
            var after = Cells(plan.Zones[zone], ZoneBuilder.Draw(plan, zone, layout, attempts).Canvas);
            attempts[index] = 0;

            // A place on the ground may change its own columns down to where it digs, and a cave or a way down all of them.
            // The ground at the sides of a place stays as it was, and only a mountain stands on ground that is not level.
            var left = plan.Zones[zone].Left;
            var own = !site.Place.IsOnGround || site.Place.WayDirection == -1 ? 0
                : Enumerable.Range(site.Left - 1 - left, site.Place.Id == "mountain" ? site.Width : 1).Min(column => draft.Lines.Ground[column]) - (site.Place.Id == "burrow" ? Burrow : Pit);
            for (var cell = 0; cell < before.Length; cell++)
            {
                var (column, y) = Math.DivRem(cell, WorldPlan.Height);
                var isOwn = left + column >= site.Left && left + column <= site.Right && y >= own;
                if (!isOwn && before[cell] != after[cell])
                {
                    changes.Add($"World {plan.Seed}, zone {zone}: building {site.Place.Id} at {site.Left - left} again changes {column}, {y}.");
                    break;
                }
            }
        }

        return changes;
    }

    /// <summary>The first and last column that are not the rock at an end of the world.</summary>
    private static (int First, int Last) OpenColumns(BuiltZone zone)
    {
        var (first, last) = (zone.Plan.Left, zone.Plan.Left + zone.Plan.Width - 1);
        return (zone.Plan.Index == 0 ? first + 6 : first, zone.Plan.Index == WorldPlan.DefaultZoneCount - 1 ? last - 6 : last);
    }

    private static int ReachedFloorTiles(BuiltZone zone, int left, int right, int belowGroundBy) =>
        GeneratedZones.Columns(zone).Where(x => x >= left && x <= right).Sum(x => Enumerable.Range(0, zone.Ground[x - zone.Plan.Left] - belowGroundBy + 1).Count(y => zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)));

    private static (TileKind2D, byte, byte?)[] Cells(ZonePlan zone, WorldCanvas canvas) =>
        [.. Enumerable.Range(zone.Left, zone.Width).SelectMany(x => Enumerable.Range(0, WorldPlan.Height).Select(y => (canvas.Kind(x, y), canvas.Tileset(x, y), canvas.BackWall(x, y))))];
}
