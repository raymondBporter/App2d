using App2d.Core;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Levels;
using App2d.Simulation.Level;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class ZonePopulationTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    private const float Tile = WorldPlan.TileSize;
    /// <summary>How far above or below the ground a floor belongs to the high route or to the caves.</summary>
    private const int Away = 10;

    private static readonly Lazy<float> FeetToThing = new(() =>
    {
        var hero = LevelFiles.HeroTraversal();
        return (hero.PlayerColliderSize.Y / 2f) + hero.GroundProbeDistance;
    });

    [Fact]
    public void SavePointsAre150To300TilesApartAlongEachRoute() => Assert.All(zones.Worlds.Index(), world =>
    {
        var saves = Saves(world.Item);
        var stretches = Stretches(world.Index, world.Item);
        var ground = saves.Where(save => save.Y == GroundAt(world.Item, save.X)).Select(save => save.X).Order().ToArray();
        Assert.All(ground.Zip(ground.Skip(1), (left, right) => right - left), gap => Assert.InRange(gap, 150, 300));
        Assert.All(stretches, stretch =>
        {
            var held = saves.Where(stretch.Cells.Contains).Select(save => save.X).Order().ToArray();
            Assert.All(held.Zip(held.Skip(1), (left, right) => right - left), gap => Assert.InRange(gap, 150, 300));
        });
        Assert.All(saves, save => Assert.True(save.Y == GroundAt(world.Item, save.X) || stretches.Any(stretch => stretch.Cells.Contains(save)), $"The save point at {save} is on no route."));
    });

    [Fact]
    public void EveryCaveOrHighStretchOver150TilesHasASavePoint()
    {
        var longStretches = 0;
        Assert.All(zones.Worlds.Index(), world =>
        {
            var saves = Saves(world.Item);
            var long_ = Stretches(world.Index, world.Item).Where(stretch => stretch.Length > 150).ToArray();
            longStretches += long_.Length;
            Assert.All(long_, stretch => Assert.Contains(saves, stretch.Cells.Contains));
        });
        Assert.NotEqual(0, longStretches);
    }

    [Fact]
    public void ASavePointStandsBesideTheStart() => Assert.All(zones.Worlds, world =>
    {
        var things = ThingsOf(world[0]);
        var spawn = Assert.Single(things, thing => thing.TypeKey == ThingTypes.PlayerSpawn.TypeKey);
        Assert.Contains(things.Where(IsSavePoint), save => Math.Abs(save.Position.X - spawn.Position.X) <= 10 * Tile);
        Assert.All(world.Skip(1), zone => Assert.DoesNotContain(ThingsOf(zone), thing => thing.TypeKey == ThingTypes.PlayerSpawn.TypeKey));
    });

    [Fact]
    public void NoEnemyIsInTheFirst90TilesOrWithin14OfASavePoint() => Assert.All(zones.Worlds, world =>
    {
        var things = world.SelectMany(zone => ThingsOf(zone)).ToArray();
        var saves = things.Where(IsSavePoint).ToArray();
        Assert.All(things.Where(IsEnemy), enemy =>
        {
            Assert.True(enemy.Position.X >= 90 * Tile);
            Assert.All(saves, save => Assert.True((enemy.Position - save.Position).Length() >= 14 * Tile));
        });
    });

    [Fact]
    public void EveryEnemyFitsWhereItStands() =>
        Assert.All(zones.All, zone => Assert.All(ThingsOf(zone).Where(IsEnemy), enemy => Assert.Null(WorldRules.WhyNoRoom(enemy, zone.Check, zone.Reach))));

    [Fact]
    public void EnemiesStandAloneOrInGroupsOfUpToThree() => Assert.All(zones.Whole, WorldRules.AssertGroups);

    [Fact]
    public void GiantToadsSpawnWithRoomForTheirJump()
    {
        var toads = zones.All.SelectMany(zone => ThingsOf(zone)
            .Where(thing => thing.TypeKey == Roster.GiantToad.Key).Select(thing => (zone, thing))).ToArray();
        Assert.NotEmpty(toads);
        foreach (var (zone, thing) in toads)
        {
            var x = (int)(thing.Position.X / Tile);
            var floor = (int)(thing.Position.Y / Tile) - 1;
            for (var col = x - 4; col <= x + 4; col++)
            {
                Assert.True(zone.Reach.IsReached(col, floor));
                for (var row = floor; row < floor + 4; row++)
                    Assert.Equal(ReachCell.Open, zone.Check.Grid[col, row]);
            }
        }
    }

    [Fact]
    public void OldKingdomHasOneGroupOfUndeadTogether() => Assert.All(zones.All, zone =>
    {
        var graveyard = Recipes.Require("old-kingdom").Enemies.Where(choice => choice.Graveyard).Select(choice => choice.Enemy);
        var undead = ThingsOf(zone).Where(thing => graveyard.Contains(thing.TypeKey)).ToArray();
        if (zone.Plan.Recipe != "old-kingdom")
        {
            Assert.Empty(undead);
            return;
        }
        Assert.Equal(3, undead.Length);
        if (zone.Plan.Index < 2)
        {
            Assert.Contains(undead, thing => thing.TypeKey == "zombie");
            Assert.Contains(undead, thing => thing.TypeKey == "skeleton");
        }
        Assert.Single(undead.Select(enemy => enemy.Position.Y).Distinct());
        Assert.Equal(12 * Tile, undead.Max(enemy => enemy.Position.X) - undead.Min(enemy => enemy.Position.X));
    });

    [Fact]
    public void AZoneHasFourToSixKindsOfTheRightDifficulty() => Assert.All(zones.All, zone =>
    {
        var kinds = ThingsOf(zone).Where(IsEnemy).Select(enemy => enemy.TypeKey).Distinct().ToArray();
        var pool = Recipes.Require(zone.Plan.Recipe).Enemies.ToDictionary(choice => choice.Enemy, choice => choice.Difficulty);
        var allowed = zone.Plan.Index < 2 ? Difficulty.Easy : zone.Plan.Index < 6 ? Difficulty.Medium : Difficulty.Hard;
        Assert.InRange(kinds.Length, 4, 6);
        Assert.All(kinds, kind => Assert.True(pool[kind] <= allowed));
    });

    [Fact]
    public void ThereIsAboutOneEnemyPer35To40TilesOfFloor() => Assert.All(zones.All, zone =>
    {
        var floorTiles = GeneratedZones.Columns(zone).Where(x => x >= 90)
            .Sum(x => Enumerable.Range(0, WorldPlan.Height).Count(y => zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)));
        Assert.InRange(floorTiles / (float)ThingsOf(zone).Count(IsEnemy), 30f, 45f);
    });

    [Fact]
    public void HorsesStandOnOpenGroundNearTheStartAndEveryThirdZone() => Assert.All(zones.Worlds, world =>
    {
        var horses = world.SelectMany(zone => ThingsOf(zone).Where(thing => thing.TypeKey == Roster.Horse.Key).Select(thing => (Zone: zone, Thing: thing))).ToArray();
        Assert.Equal([0, 3, 6, 9], horses.Select(horse => horse.Zone.Plan.Index));
        Assert.InRange(horses[0].Thing.Position.X, 0, 90 * Tile);
        Assert.All(horses, horse =>
        {
            var size = ShapeBounds2D.Calculate(Roster.Horse.Character.Movement).Size * (WorldUnits.WorldUnitsPerAuthoredUnit * Roster.Horse.Size);
            var (min, max) = (horse.Thing.Position - (size / 2f), horse.Thing.Position + (size / 2f));
            var floor = (int)MathF.Round(min.Y / Tile);
            for (var x = (int)MathF.Floor(min.X / Tile); x <= (int)MathF.Ceiling(max.X / Tile) - 1; x++)
            {
                Assert.NotEqual<ReachCell>(0, horse.Zone.Check.Grid[x, floor - 1] & (ReachCell.Solid | ReachCell.Plank));
                Assert.All(Enumerable.Range(floor, WorldPlan.Height - floor), y =>
                {
                    Assert.NotEqual(ReachCell.Solid, horse.Zone.Check.Grid[x, y]);
                    Assert.Null(horse.Zone.Canvas.BackWall(x, y));
                });
            }
        });
    });

    [Fact]
    public void ALiftIsFlushWithTheFloorsAtBothEndsOfItsTravel()
    {
        var asset = File.ReadAllText(WorldFile.ResolveObjectAssetPath("unused", "parts/canyon-lift.json"));
        Assert.Contains("\"y\": 320", asset);
        Assert.All(zones.All, zone =>
        {
            var lifts = ThingsOf(zone).Where(thing => thing.TypeKey == LevelDatabase.ObjectTypeKey).ToArray();
            Assert.All(lifts, lift => Assert.Equal("parts/canyon-lift.json", lift.Asset));
            // Its platform is 16 thick around the object's position.
            Assert.Equal(zone.Lifts.Select(bottom => new Vector2f((bottom.X + 0.5f) * Tile, (bottom.Y * Tile) - 8f)), lifts.Select(lift => lift.Position));
        });
    }

    [Fact]
    public void AnotherEnemySeedMovesOnlyEnemies() => Assert.All(zones.Worlds[0], zone =>
    {
        var other = zone with { Plan = zone.Plan with { EnemySeed = zone.Plan.EnemySeed + 1 } };
        var (a, b) = (ThingsOf(zone), ZonePopulation.Create(GeneratedZones.Plan(0), other));
        Assert.Equal(a.Where(thing => !IsEnemy(thing)), b.Where(thing => !IsEnemy(thing)));
        Assert.NotEqual(a.Where(IsEnemy), b.Where(IsEnemy));
    });

    [Fact]
    public void ARerollLeavesRoomForWhatStays()
    {
        var zone = zones.Worlds[0][4];
        var things = ThingsOf(zone);
        GeneratedThing[] keep = [.. things.Where(IsSavePoint), .. things.Where(IsEnemy).Take(5)];

        var rerolled = ZonePopulation.Enemies(zone.Plan with { EnemySeed = 1 }, zone.Check, zone.Reach, keep);

        Assert.InRange(rerolled.Length, things.Count(IsEnemy) - 7, things.Count(IsEnemy) - 3);
        Assert.All(rerolled, enemy =>
        {
            Assert.True(IsEnemy(enemy));
            Assert.All(keep, kept => Assert.True((enemy.Position - kept.Position).Length() >= (IsSavePoint(kept) ? 14 : 12) * Tile));
        });
    }

    private ImmutableArray<GeneratedThing> ThingsOf(BuiltZone zone) => zones.Whole[WorldOf(zone)].Things[zone.Plan.Index];

    private static int WorldOf(BuiltZone zone) => Enumerable.Range(0, 4).First(world => GeneratedZones.Plan(world).Zones[zone.Plan.Index].GroundSeed == zone.Plan.GroundSeed);

    private static bool IsEnemy(GeneratedThing thing) => ThingTypes.Require(thing.TypeKey).Enemy is not null;

    private static bool IsSavePoint(GeneratedThing thing) => thing.TypeKey == ThingTypes.SavePoint.TypeKey;

    private Vector2i[] Saves(ImmutableArray<BuiltZone> world) =>
    [
        .. world.SelectMany(zone => ThingsOf(zone)).Where(IsSavePoint)
            .Select(save => new Vector2i((int)(save.Position.X / Tile), (int)MathF.Round((save.Position.Y - FeetToThing.Value) / Tile))),
    ];

    private static int GroundAt(ImmutableArray<BuiltZone> world, int x)
    {
        var zone = world.Single(zone => x >= zone.Plan.Left && x < zone.Plan.Left + zone.Plan.Width);
        return zone.Ground[x - zone.Plan.Left];
    }

    /// <summary>A run of reached floors high above the ground or deep below it, through as many zones as it goes.</summary>
    private sealed record Stretch(HashSet<Vector2i> Cells, int Length);

    private static List<Stretch> Stretches(int world, ImmutableArray<BuiltZone> built)
    {
        var parents = new Dictionary<Vector2i, Vector2i>();
        // A long fall leads from the high route into the caves, so which of the two a place belongs to is kept.
        var high = new HashSet<Vector2i>();
        var standing = new HashSet<Vector2i>();
        foreach (var zone in built)
        {
            foreach (var x in GeneratedZones.Columns(zone))
            {
                for (var y = 0; y < WorldPlan.Height; y++)
                {
                    if (zone.Reach.IsReached(x, y) && Math.Abs(y - zone.Ground[x - zone.Plan.Left]) >= Away)
                    {
                        parents[new(x, y)] = new(x, y);
                        if (y > zone.Ground[x - zone.Plan.Left])
                        {
                            high.Add(new(x, y));
                        }

                        if (zone.Check.CanStand(x, y))
                        {
                            standing.Add(new(x, y));
                        }
                    }
                }
            }

            foreach (var move in zone.Check.Moves)
            {
                Join(move.From, move.To);
            }
        }

        foreach (var gate in GeneratedZones.Plan(world).Gates)
        {
            foreach (var row in new[] { gate.Cave, gate.High }.OfType<int>())
            {
                Join(new(gate.X - 1, row), new(gate.X, row));
            }
        }

        return [.. parents.Keys.GroupBy(Root).Select(cells =>
        {
            var columns = cells.Where(standing.Contains).Select(cell => cell.X).DefaultIfEmpty().ToArray();
            return new Stretch([.. cells], columns.Max() - columns.Min() + 1);
        })];

        Vector2i Root(Vector2i cell)
        {
            while (parents[cell] != cell)
            {
                cell = parents[cell] = parents[parents[cell]];
            }

            return cell;
        }

        void Join(Vector2i a, Vector2i b)
        {
            if (parents.ContainsKey(a) && parents.ContainsKey(b) && high.Contains(a) == high.Contains(b))
            {
                parents[Root(a)] = Root(b);
            }
        }
    }
}
