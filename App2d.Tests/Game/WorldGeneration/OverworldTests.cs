using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class OverworldTests
{
    private static string Layout => Path.Combine(LevelFiles.Root, "overworld.json");
    private static string WorldPath => Path.Combine(LevelFiles.Root, "world-1", "world.json");

    [Fact]
    public void WorldOneHasSafeTownsAndPopulatedHabitats()
    {
        using var world = WorldFile.Load(WorldPath);
        var plan = world.Plan!;
        // Ground and enemy seeds change independently when the user rerolls part of the map.
        var layout = Overworld.Plan(plan.Seed, Layout);
        Assert.Equal(layout.Zones.Select(z => (z.Name, z.Recipe, z.Width, z.Plateau, z.Entrance)),
            plan.Zones.Select(z => (z.Name, z.Recipe, z.Width, z.Plateau, z.Entrance)));
        Assert.Equal(7, plan.Zones.Count(z => z.Recipe == "town"));
        Assert.Equal(7, plan.Zones.Count(z => z.Entrance != null));
        Assert.Empty(world.GiantTrees);
        Assert.All(Overworld.Kinds, kind => Assert.Contains(plan.Zones, zone => zone.Recipe == kind));
        foreach (var area in plan.Zones)
        {
            var things = world.PositionThings.Where(t => t.X >= area.Left * WorldPlan.TileSize &&
                t.X < (area.Left + area.Width) * WorldPlan.TileSize).ToArray();
            Assert.Single(things, t => t.TypeKey == "save-point");
            var enemies = things.Where(t => ThingTypes.Require(t.TypeKey).Enemy != null).ToArray();
            if (area.Recipe == "town")
            {
                Assert.Empty(enemies);
                Assert.Single(things, t => t.TypeKey == "horse");
                continue;
            }
            var pool = Overworld.Population(area.Recipe);
            Assert.InRange(enemies.Length, 1, pool.Limit);
            Assert.All(enemies, enemy => Assert.Contains(enemy.TypeKey, pool.Weights.Keys));
        }
    }

    [Fact]
    public void PlayerCanRunUpAndDownTheMountainApproachWithoutJumping()
    {
        using var level = WorldFile.Load(WorldPath);
        var area = level.Plan!.Zones.First(z => z.Recipe == "mountain");
        var hero = LevelFiles.HeroTraversal();
        var start = area.Left + 5;
        var finish = area.Left + area.Width / 2 - 37;
        var spawn = new Vector2f(start * WorldPlan.TileSize, level.Plan.Gates[area.Index].Ground * WorldPlan.TileSize + hero.PlayerColliderSize.Y / 2);
        using var world = new World(new WorldSetup(hero, level.TileMap, [new(1, ThingKind.PlayerSpawn, null, true, spawn)]));
        foreach (var sign in new[] { 1, -1 })
        {
            var goal = (sign == 1 ? finish : start) * WorldPlan.TileSize;
            for (var i = 0; i < 1800 && (goal - world.Player.Position.X) * sign > 0; i++)
                world.Step(new PlayerCommand { MoveX = sign });
            Assert.True((goal - world.Player.Position.X) * sign <= 0, $"Stopped at {world.Player.Position} heading {sign}.");
        }
    }

    [Fact]
    public void EnemyRerollKeepsEditedEnemyAndTerrainOnAnotherSeed()
    {
        var parent = Directory.CreateTempSubdirectory("app2d-area-").FullName;
        var folder = Path.Combine(parent, "generated");
        try
        {
            WorldFolder.GenerateOverworld(folder, 324, Layout);
            var plan = WorldFolder.ReadManifest(folder).Generator!;
            var area = plan.Zones.First(z => z.Recipe == "swamp");
            var path = Path.Combine(folder, WorldFolder.MapFile);
            PlacedThing mine;
            TileKind2D[] before;
            using (var db = LevelDatabase.Open(path))
            {
                var enemy = db.LoadThingsOf(area.Index).First(t => ThingTypes.Require(t.TypeKey).Enemy != null);
                mine = db.UpdatePositionThing(enemy with { Name = "Keep" });
                before = Read(db.Load());
            }

            var next = ZoneReroll.Enemies(folder, plan, area.Index, LevelFiles.HeroTraversal());
            Assert.NotEqual(area.EnemySeed, next.Zones[area.Index].EnemySeed);
            Assert.Equal(area.GroundSeed, next.Zones[area.Index].GroundSeed);
            using (var db = LevelDatabase.OpenRead(path))
            {
                Assert.Contains(mine, db.LoadThingsOf(area.Index));
                Assert.Equal(before, Read(db.Load()));
            }
            var changed = ZoneReroll.Ground(folder, next, area.Index, LevelFiles.HeroTraversal());
            Assert.NotEqual(area.GroundSeed, changed.Zones[area.Index].GroundSeed);
            Assert.Equal(plan.Gates, changed.Gates);

            TileKind2D[] Read(IChunkedTileMap2D map) =>
                [.. from x in Enumerable.Range(area.Left, area.Width)
                    from y in Enumerable.Range(0, map.Height) select map.GetTileKind(x, y)];
        }
        finally
        {
            SmokeLevel.Delete(parent);
        }
    }
}
