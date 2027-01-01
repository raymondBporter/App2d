using App2d.Core;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Levels;
using App2d.Simulation.Level;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.WorldGeneration;

/// <summary>A thing that the generator puts into a world, before it is placed.</summary>
internal readonly record struct GeneratedThing(string TypeKey, Vector2f Position, string? Asset = null);

/// <summary>
/// Decides what stands in a zone. Only the enemies follow from the enemy seed, so a reroll of them moves nothing else. A route
/// is the ground, or a run of floors far below it or far above it.
/// </summary>
internal static class ZonePopulation
{
    private const string LiftAsset = "parts/canyon-lift.json";
    /// <summary>Half the height of the lift's platform, so that its top is flush with a floor at both ends of its travel.</summary>
    private const float LiftHalfThickness = 8f;
    /// <summary>How far in tiles a floor is from the ground before it belongs to the caves or to the high route.</summary>
    private const int Away = 10;
    /// <summary>More columns than any jump crosses.</summary>
    private const int LongestJump = 10;
    /// <summary>
    /// Save points of a route are this far apart. The first and the last in a zone are between half of the least and the least
    /// from its gates, which keeps the spacing across a gate without knowing the zone beyond it.
    /// </summary>
    private const int LeastSaveGap = 150, MostSaveGap = 300, GateNear = LeastSaveGap / 2;
    /// <summary>The columns of the player's spawn and of the save point beside it, both on the level ground at the start.</summary>
    private const int SpawnColumn = ZoneLayout.EndWall + 2, StartSaveColumn = SpawnColumn + 3;
    private const int ZonesPerHorse = 3;
    private const int TilesPerEnemy = 37, LargestGroup = 3;
    /// <summary>In tiles. A flying enemy rests this far above its floor.</summary>
    private const int GroupSpacing = 6, GroupsApart = 12, SaveClearance = 14, HoverRows = 2;

    /// <summary>Player spawn (zone 0), save points, horses, trees, lifts, then enemies.</summary>
    public static ImmutableArray<GeneratedThing> Create(WorldPlan plan, BuiltZone zone)
    {
        var hero = LevelFiles.HeroTraversal();
        var things = ImmutableArray.CreateBuilder<GeneratedThing>();
        var spawnZone = zone.Plan.Plateau is null
            ? 0
            : plan.Zones.FirstOrDefault(z => z.Recipe == "town" && z.Width >= 160)?.Index ?? 0;
        if (zone.Plan.Index == spawnZone)
        {
            var spawnCol = zone.Plan.Plateau is null
                ? SpawnColumn
                : zone.Plan.Left + zone.Plan.Width / 2 - 11;
            var spawnRow = zone.Plan.Plateau ?? zone.Ground[spawnCol - zone.Plan.Left];
            things.Add(new(ThingTypes.PlayerSpawn.TypeKey, StandingPlace.On(new(spawnCol, spawnRow), hero)));
        }

        Vector2i[] saves = zone.Plan.Plateau is { } height
            ? [new(zone.Plan.Left + zone.Plan.Width / 2 - 8, height)]
            : [.. SavePoints(plan, zone)];
        things.AddRange(saves.Select(save => new GeneratedThing(ThingTypes.SavePoint.TypeKey, StandingPlace.On(save, hero))));
        if (zone.Plan.Plateau is null ? zone.Plan.Index % ZonesPerHorse == 0 : zone.Plan.Recipe == "town")
        {
            things.Add(Horse(plan, zone, saves));
        }

        things.AddRange(zone.Trees.Select(root => new GeneratedThing(ThingTypes.GiantTreeKey, ZoneBuilder.TreeAt(root).Root)));
        things.AddRange(zone.Lifts.Select(bottom => new GeneratedThing(LevelDatabase.ObjectTypeKey, new((bottom.X + 0.5f) * WorldPlan.TileSize, (bottom.Y * WorldPlan.TileSize) - LiftHalfThickness), LiftAsset)));
        things.AddRange(Enemies(zone.Plan, zone.Check, zone.Reach, [.. things]));
        return things.ToImmutable();
    }

    /// <summary>Enemies only, for a reroll. keep holds save points and hand-placed enemies already there.</summary>
    public static ImmutableArray<GeneratedThing> Enemies(ZonePlan plan, ReachCheck check, ReachResult reach, IReadOnlyList<GeneratedThing> keep)
    {
        var population = plan.Plateau is null ? null : Overworld.Population(plan.Recipe);
        var combatants = Hostiles(plan, check, reach, keep, population);
        if (population is null || population.Animals.Length == 0) return combatants;
        return [.. combatants, .. Animals(plan, check, reach, [.. keep, .. combatants], population)];
    }

    // Animals use their own seed stream and do not consume the area's combat budget.
    private static IEnumerable<GeneratedThing> Animals(ZonePlan plan, ReachCheck check, ReachResult reach,
        IReadOnlyList<GeneratedThing> keep, Overworld.Encounter population)
    {
        var animals = population.Animals.ToList();
        var occupied = new List<Vector2f>();
        foreach (var thing in keep)
        {
            animals.Remove(thing.TypeKey);
            occupied.Add(thing.Position);
        }
        if (animals.Count == 0) yield break;

        var random = WorldSeeds.Stream(plan.EnemySeed, "animals");
        var spacing = (plan.Recipe == "town" ? 5 : GroupSpacing) * WorldPlan.TileSize;
        var floors = new List<Vector2i>();
        for (var x = plan.Left + 8; x < plan.Left + plan.Width - 8; x++)
        {
            // Pick the surface instead of the tunnel below it.
            for (var y = check.Grid.Height - 1; y > 0; y--)
            {
                if (!check.CanStand(x, y) || !reach.IsReached(x, y)) continue;
                floors.Add(new(x, y));
                break;
            }
        }
        var candidates = floors.ToArray();
        random.Shuffle(candidates);
        foreach (var key in animals)
        {
            var type = ThingTypes.Require(key).Enemy!;
            var size = ShapeBounds2D.Calculate(type.Character.Movement).Size * WorldUnits.WorldUnitsPerAuthoredUnit;
            // Walkers turn at ledges. Hopping and flying animals need extra room to land.
            var walking = type.Control.Roaming == RoamingMotion.Walk;
            var clearance = size + new Vector2f(walking ? 2 : 4, walking ? 0 : 2) * WorldPlan.TileSize;
            foreach (var floor in candidates)
            {
                if (occupied.Any(p => MathF.Abs(p.X - (floor.X + .5f) * WorldPlan.TileSize) < spacing)) continue;
                if (TryStand(check, reach, floor, clearance, 0) is null ||
                    TryStand(check, reach, floor, size, 0) is not { } point) continue;
                occupied.Add(point);
                yield return new(key, point);
                break;
            }
        }
    }

    private static ImmutableArray<GeneratedThing> Hostiles(ZonePlan plan, ReachCheck check, ReachResult reach,
        IReadOnlyList<GeneratedThing> keep, Overworld.Encounter? population)
    {
        if (plan.Plateau is { } townPlateau && plan.Recipe == "town")
        {
            return SewerHostiles(plan, townPlateau, check, reach, keep);
        }

        if (population?.Limit == 0) return [];
        var random = WorldSeeds.Stream(plan.EnemySeed, "enemies");
        var allowed = plan.Index < 2 ? Difficulty.Easy : plan.Index < 6 ? Difficulty.Medium : Difficulty.Hard;
        var choices = population is null ? Recipes.Require(plan.Recipe).Enemies.Where(choice => choice.Difficulty <= allowed) : [];
        string[] pool = population is null ? [.. choices.Where(choice => !choice.Graveyard).Select(choice => choice.Enemy)] : [.. population.Weights.Keys];
        string[] graveyard = [.. choices.Where(choice => choice.Graveyard).Select(choice => choice.Enemy)];
        random.Shuffle(pool);
        random.Shuffle(graveyard);
        var variety = population is null ? random.Next(4, 7) : pool.Length;

        // The first steps in the world have no enemies, and groups on both sides of a gate are as far apart as any others.
        var (first, end) = (plan.Left + (plan.Index == 0 ? ZoneLayout.GentleStart : GroupsApart / 2), plan.Left + plan.Width - (GroupsApart / 2));
        var floors = new List<Vector2i>();
        for (var x = first; x < end; x++)
        {
            for (var y = 0; y < check.Grid.Height; y++)
            {
                if (check.CanStand(x, y) && reach.IsReached(x, y))
                {
                    floors.Add(new(x, y));
                }
            }
        }

        var savePoints = keep.Where(thing => thing.TypeKey == ThingTypes.SavePoint.TypeKey).Select(thing => thing.Position).ToArray();
        var taken = keep.Where(thing => ThingTypes.Require(thing.TypeKey).Enemy is not null).Select(thing => thing.Position).ToList();
        var budget = population is null ? (int)MathF.Round(floors.Count / (float)TilesPerEnemy)
            : Math.Min(population.Limit, (int)MathF.Round(plan.Width / (float)population.TilesPerEnemy));
        var left = budget - keep.Count(t => ThingTypes.Require(t.TypeKey).Enemy?.Control.Disposition == Disposition.Offensive);
        var enemies = ImmutableArray.CreateBuilder<GeneratedThing>();
        var anchors = floors.ToArray();
        random.Shuffle(anchors);
        // Reserve one small encounter on a level stretch before filling the rest of the zone.
        // Use the same budget and clearances as other groups, including on an enemy-only reroll.
        if (graveyard.Length > 0 && left >= LargestGroup)
        {
            var size = ShapeBounds2D.Calculate(ThingTypes.Require(graveyard[0]).Enemy!.Character.Movement).Size * WorldUnits.WorldUnitsPerAuthoredUnit;
            var spots = new List<Vector2f>(LargestGroup);
            foreach (var anchor in anchors.OrderBy(floor => Math.Abs(floor.Y - WorldPlan.GroundBase)))
            {
                if (anchor.X + (LargestGroup - 1) * GroupSpacing >= end) continue;
                spots.Clear();
                for (var i = 0; i < LargestGroup; i++)
                {
                    var floor = anchor + new Vector2i(i * GroupSpacing, 0);
                    if (TryStand(check, reach, floor, size, 0) is not { } point || !Clear(point, size, spots)) break;
                    spots.Add(point);
                }
                if (spots.Count != LargestGroup) continue;
                for (var i = 0; i < spots.Count; i++)
                    enemies.Add(new(graveyard[i % graveyard.Length], spots[i]));
                taken.AddRange(spots);
                left -= spots.Count;
                break;
            }
        }
        var reserved = enemies.Select(enemy => enemy.TypeKey).Distinct().Count();
        var kinds = pool.Take(Math.Max(3, variety - reserved)).Select(key => (Key: key, Type: ThingTypes.Require(key).Enemy!)).ToArray();
        var used = new int[kinds.Length];
        var groups = new List<List<Vector2f>>();
        foreach (var anchor in anchors)
        {
            var (size, side, group) = (random.Next(1, LargestGroup + 1), random.Next(2) == 0 ? -1 : 1, new List<Vector2f>());
            for (var i = 0; i < size; i++)
            {
                if (!TryAdd(anchor + new Vector2i(side * i * GroupSpacing, 0), group))
                {
                    break;
                }
            }

            groups.Add(group);
        }

        // Where the floors are too small for more groups, those that are there grow.
        groups.RemoveAll(group => group.Count is 0 or LargestGroup);
        foreach (var anchor in anchors)
        {
            foreach (var group in groups)
            {
                if (group.Count < LargestGroup && TryAdd(anchor, group))
                {
                    break;
                }
            }
        }

        return enemies.ToImmutable();

        bool Clear(Vector2f position, Vector2f size, List<Vector2f> group) =>
            position.X - (size.X / 2f) >= first * WorldPlan.TileSize &&
            position.X + (size.X / 2f) <= end * WorldPlan.TileSize &&
            savePoints.All(save => (position - save).Length() >= SaveClearance * WorldPlan.TileSize) &&
            taken.TrueForAll(other => (position - other).Length() >= (group.Contains(other) ? GroupSpacing : GroupsApart) * WorldPlan.TileSize);

        // Legacy zones give the least common kind first choice. Authored areas use their own weights.
        bool TryAdd(Vector2i floor, List<Vector2f> group)
        {
            if (left <= 0)
            {
                return false;
            }

            // Weighted sampling without replacement lets a smaller enemy try a site a larger one cannot fit.
            var order = population is null
                ? Enumerable.Range(0, kinds.Length).OrderBy(kind => used[kind]).ThenBy(_ => random.Next())
                : Enumerable.Range(0, kinds.Length).OrderBy(kind => -Math.Log(1 - random.NextDouble()) / population.Weights[kinds[kind].Key]);
            foreach (var kind in order)
            {
                var type = kinds[kind].Type;
                var size = ShapeBounds2D.Calculate(type.Character.Movement).Size * WorldUnits.WorldUnitsPerAuthoredUnit;
                // A hopper needs two extra rows for the arc and a short stretch to land on either side.
                if (type.Control.Hops && TryStand(check, reach, floor, size + new Vector2f(6, 2) * WorldPlan.TileSize, 0) is null)
                    continue;
                if (TryStand(check, reach, floor, size, type.Control.Flight is null ? 0 : HoverRows) is { } position &&
                    Clear(position, size, group))
                {
                    enemies.Add(new(kinds[kind].Key, position));
                    taken.Add(position);
                    group.Add(position);
                    used[kind]++;
                    left--;
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Populates the hidden underground sewers beneath a town while keeping the castle streets and basement cellar completely safe.
    /// Deeper sewer levels transition organically from rats &amp; toads into alligators, ratmen, and lizardmen.
    /// </summary>
    private static ImmutableArray<GeneratedThing> SewerHostiles(ZonePlan plan, int plateau, ReachCheck check, ReachResult reach, IReadOnlyList<GeneratedThing> keep)
    {
        var random = WorldSeeds.Stream(plan.EnemySeed, "sewer-enemies");
        var sewerCeiling = plateau - 14;
        var target = plan.Width >= 160 ? 14 : 7;
        var spacing = 9f * WorldPlan.TileSize;

        var floors = new List<Vector2i>();
        for (var x = plan.Left + 4; x < plan.Left + plan.Width - 4; x++)
        {
            for (var y = 2; y <= sewerCeiling; y++)
            {
                if (check.CanStand(x, y) && reach.IsReached(x, y))
                {
                    floors.Add(new(x, y));
                }
            }
        }

        if (floors.Count == 0) return [];

        var anchors = floors.ToArray();
        random.Shuffle(anchors);
        var taken = keep.Where(thing => ThingTypes.Require(thing.TypeKey).Enemy is not null).Select(thing => thing.Position).ToList();
        var left = target - keep.Count(t => ThingTypes.Require(t.TypeKey).Enemy?.Control.Disposition == Disposition.Offensive);
        var enemies = ImmutableArray.CreateBuilder<GeneratedThing>();

        (string Key, int Weight)[] upperPool = [("giant-rat", 5), ("giant-toad", 4), ("alligator", 1)];
        (string Key, int Weight)[] midPool = [("alligator", 4), ("ratman", 4), ("giant-rat", 2), ("giant-toad", 2), ("lizardman", 1)];
        (string Key, int Weight)[] deepPool = [("lizardman", 5), ("ratman", 4), ("alligator", 3), ("giant-rat", 1), ("giant-toad", 1)];

        foreach (var floor in anchors)
        {
            if (left <= 0) break;
            var depth = plateau - floor.Y;
            var pool = depth < 27 ? upperPool : depth < 45 ? midPool : deepPool;
            var ordered = pool.OrderBy(choice => -Math.Log(1 - random.NextDouble()) / choice.Weight);
            foreach (var (key, _) in ordered)
            {
                var type = ThingTypes.Require(key).Enemy!;
                var size = ShapeBounds2D.Calculate(type.Character.Movement).Size * WorldUnits.WorldUnitsPerAuthoredUnit;
                if (type.Control.Hops && TryStand(check, reach, floor, size + new Vector2f(4, 2) * WorldPlan.TileSize, 0) is null)
                    continue;
                if (TryStand(check, reach, floor, size, 0) is not { } position) continue;
                if (taken.Any(other => (position - other).Length() < spacing)) continue;
                enemies.Add(new(key, position));
                taken.Add(position);
                left--;
                break;
            }
        }

        return enemies.ToImmutable();
    }

    /// <summary>
    /// Where the middle of a body this large goes when it stands on the floor tile, or rests some rows above it: null unless all
    /// of it is in the open and there is reached floor under its whole width.
    /// </summary>
    private static Vector2f? TryStand(ReachCheck check, ReachResult reach, Vector2i floor, Vector2f size, int lift)
    {
        var grid = check.Grid;
        var x = (floor.X + 0.5f) * WorldPlan.TileSize;
        var (left, right) = ((int)MathF.Floor((x - (size.X / 2f)) / WorldPlan.TileSize), (int)MathF.Ceiling((x + (size.X / 2f)) / WorldPlan.TileSize) - 1);
        var top = floor.Y + lift + (int)MathF.Ceiling(size.Y / WorldPlan.TileSize) - 1;
        for (var column = left; column <= right; column++)
        {
            // A branch ends where no tile does, so it is not floor for a whole body.
            if (!reach.IsReached(column, floor.Y) || (grid[column, floor.Y - 1] & (ReachCell.Solid | ReachCell.Plank)) == 0 ||
                (grid[column, floor.Y - 1] & ReachCell.Slope) != 0 || grid.IsBranch(column, floor.Y - 1))
            {
                return null;
            }

            for (var row = floor.Y; row <= top; row++)
            {
                if (grid[column, row] != ReachCell.Open)
                {
                    return null;
                }
            }
        }

        return new(x, ((floor.Y + lift) * WorldPlan.TileSize) + (size.Y / 2f));
    }

    /// <summary>A horse on level ground with nothing but sky above it. In the first zone it stands on the gentle ground after the first save point.</summary>
    private static GeneratedThing Horse(WorldPlan plan, BuiltZone zone, Vector2i[] saves)
    {
        var type = Roster.Horse;
        var size = ShapeBounds2D.Calculate(type.Character.Movement).Size * (WorldUnits.WorldUnitsPerAuthoredUnit * type.Size);
        var (first, end) = zone.Plan.Index == 0 ? (StartSaveColumn + 5, Math.Min(ZoneLayout.GentleStart - 2, zone.Plan.Width - 2)) : (zone.Plan.Left, zone.Plan.Left + zone.Plan.Width);
        var spots = new List<Vector2f>();
        for (var x = first; x < end; x++)
        {
            var floor = new Vector2i(x, zone.Ground[x - zone.Plan.Left]);
            if (saves.All(save => Math.Abs(save.X - x) > 4) && TryStand(zone.Check, zone.Reach, floor, size, 0) is { } position && IsOpenSky(floor))
            {
                spots.Add(position);
            }
        }

        if (spots.Count == 0)
        {
            throw new WorldGenerationException(plan.Seed, zone.Plan.Index, new(first, zone.Ground[first - zone.Plan.Left]), "No open ground has room for a horse.");
        }

        return new(type.Key, spots[WorldSeeds.Stream(zone.Plan.GroundSeed, "horses").Next(spots.Count)]);

        // As wide as the horse and a column more at each side. Planks high up are bridges and branches, which leave the sky.
        bool IsOpenSky(Vector2i floor)
        {
            var reach = (int)MathF.Ceiling(size.X / WorldPlan.TileSize / 2f) + 1;
            for (var x = floor.X - reach; x <= floor.X + reach; x++)
            {
                for (var y = floor.Y; y < WorldPlan.Height; y++)
                {
                    if (zone.Check.Grid[x, y] == ReachCell.Solid || zone.Canvas.BackWall(x, y) is not null)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }

    /// <summary>The floor tiles that have a save point: along the ground first, then along each cave and high stretch.</summary>
    private static List<Vector2i> SavePoints(WorldPlan plan, BuiltZone zone)
    {
        var random = WorldSeeds.Stream(zone.Plan.GroundSeed, "save points");
        var (left, end) = (zone.Plan.Left, zone.Plan.Left + zone.Plan.Width);
        var (leftGate, rightGate) = (plan.Gates[zone.Plan.Index], plan.Gates[zone.Plan.Index + 1]);
        var saves = new List<Vector2i>();

        // The ground goes from one end of the zone to the other. The start of the world has its save point beside the spawn.
        var ground = zone.Ground.Select((row, i) => new Vector2i(left + i, row)).Where(floor => zone.Check.CanStand(floor.X, floor.Y) && zone.Reach.IsReached(floor.X, floor.Y));
        var start = zone.Plan.Index == 0 ? Interval<int>.Singleton(StartSaveColumn) : AfterGate(left);
        AddRoute([.. ground], start, BeforeGate(end), isRequired: true);

        foreach (var isHigh in new[] { false, true })
        {
            var (gateLeft, gateRight) = isHigh ? (leftGate.High, rightGate.High) : (leftGate.Cave, rightGate.Cave);
            foreach (var cells in Stretches(zone, isHigh))
            {
                var columns = cells.Where(cell => zone.Check.CanStand(cell.X, cell.Y)).Select(cell => cell.X).DefaultIfEmpty(left).ToArray();
                var (first, last) = (columns.Min(), columns.Max());
                var fromGate = first == left && gateLeft is not null;
                var toGate = last == end - 1 && gateRight is not null;
                var isRequired = last - first + 1 > LeastSaveGap;
                if (!isRequired && !fromGate && !toGate)
                {
                    continue;
                }

                var path = Path(zone, cells, fromGate ? gateLeft : null, toGate ? gateRight : null);
                AddRoute(path, fromGate ? AfterGate(left) : Interval<int>.Create(first, first + LeastSaveGap), toGate ? BeforeGate(end) : Interval<int>.Create(last - LeastSaveGap, last), isRequired);
            }
        }

        return saves;

        static Interval<int> AfterGate(int gate) => Interval<int>.Create(gate + GateNear, gate + LeastSaveGap - 1);

        static Interval<int> BeforeGate(int gate) => Interval<int>.Create(gate - LeastSaveGap, gate - GateNear);

        // A save point has level floor and room around it, if the route has such a spot.
        void AddRoute(Vector2i[] route, Interval<int> first, Interval<int> last, bool isRequired)
        {
            Vector2i[] floors = [.. route.OrderBy(floor => floor.X).ThenBy(floor => floor.Y)];
            var chain = Chain([.. floors.Where(IsRoomy)], first, last, random) ?? Chain(floors, first, last, random);
            if (chain is not null)
            {
                saves.AddRange(chain);
            }
            else if (isRequired)
            {
                var spot = floors.Length > 0 ? floors[floors.Length / 2] : new(left, zone.Ground[0]);
                throw new WorldGenerationException(plan.Seed, zone.Plan.Index, spot, "A route has no floors on which its save points are near enough to each other.");
            }
        }

        bool IsRoomy(Vector2i floor)
        {
            for (var x = floor.X - 1; x <= floor.X + 1; x++)
            {
                if (!zone.Check.CanStand(x, floor.Y) || Enumerable.Range(floor.Y, 4).Any(y => zone.Check.Grid[x, y] != ReachCell.Open))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// As few floors as can be, the first in one range of columns and the last in another, each the right distance from the one
    /// before it; or null. The floors are in the order of their columns.
    /// </summary>
    private static List<Vector2i>? Chain(Vector2i[] floors, Interval<int> first, Interval<int> last, Random random)
    {
        var steps = new int[floors.Length];
        for (var i = 0; i < floors.Length; i++)
        {
            steps[i] = first.Contains(floors[i].X) ? 1 : int.MaxValue;
            for (var j = 0; j < i && steps[i] > 1; j++)
            {
                if (steps[j] < int.MaxValue && floors[i].X - floors[j].X is >= LeastSaveGap and <= MostSaveGap)
                {
                    steps[i] = Math.Min(steps[i], steps[j] + 1);
                }
            }
        }

        var ends = Enumerable.Range(0, floors.Length).Where(i => steps[i] < int.MaxValue && last.Contains(floors[i].X)).ToArray();
        if (ends.Length == 0)
        {
            return null;
        }

        var fewest = ends.Min(i => steps[i]);
        var at = Pick(ends.Where(i => steps[i] == fewest));
        var chain = new List<Vector2i> { floors[at] };
        while (steps[at] > 1)
        {
            at = Pick(Enumerable.Range(0, at).Where(j => steps[j] == steps[at] - 1 && floors[at].X - floors[j].X is >= LeastSaveGap and <= MostSaveGap));
            chain.Add(floors[at]);
        }

        chain.Reverse();
        return chain;

        int Pick(IEnumerable<int> choices)
        {
            var all = choices.ToArray();
            return all[random.Next(all.Length)];
        }
    }

    /// <summary>The runs of reached places far above the ground, or far below it, that moves join.</summary>
    private static List<HashSet<Vector2i>> Stretches(BuiltZone zone, bool isHigh)
    {
        var open = new HashSet<Vector2i>();
        for (var x = zone.Plan.Left; x < zone.Plan.Left + zone.Plan.Width; x++)
        {
            var ground = zone.Ground[x - zone.Plan.Left];
            var (bottom, top) = isHigh ? (ground + Away, WorldPlan.Height) : (0, ground - Away + 1);
            for (var y = bottom; y < top; y++)
            {
                if (zone.Reach.IsReached(x, y))
                {
                    open.Add(new(x, y));
                }
            }
        }

        var beside = Neighbours(zone, open);
        var stretches = new List<HashSet<Vector2i>>();
        var seen = new HashSet<Vector2i>();
        foreach (var cell in open.OrderBy(cell => cell.X).ThenBy(cell => cell.Y))
        {
            if (seen.Contains(cell))
            {
                continue;
            }

            var stretch = Walk(beside, cell).Keys.ToHashSet();
            seen.UnionWith(stretch);
            stretches.Add(stretch);
        }

        return stretches;
    }

    /// <summary>
    /// The floors that a stretch passes from its left end to its right end, by the fewest moves. An end at a gate is the gate's
    /// own floor.
    /// </summary>
    private static Vector2i[] Path(BuiltZone zone, HashSet<Vector2i> stretch, int? leftRow, int? rightRow)
    {
        Vector2i[] floors = [.. stretch.Where(cell => zone.Check.CanStand(cell.X, cell.Y)).OrderBy(cell => cell.X).ThenBy(cell => cell.Y)];
        if (floors.Length == 0)
        {
            return [];
        }

        var from = floors.FirstOrDefault(floor => floor.X == floors[0].X && floor.Y == leftRow, floors[0]);
        var to = floors.FirstOrDefault(floor => floor.X == floors[^1].X && floor.Y == rightRow, floors[^1]);
        var came = Walk(Neighbours(zone, stretch), from);
        var path = new List<Vector2i> { to };
        while (path[^1] != from)
        {
            path.Add(came[path[^1]]);
        }

        // A jump passes over floor that it does not touch, so the floor around each landing belongs to the path too.
        var passed = new HashSet<Vector2i>();
        foreach (var cell in path.Where(cell => zone.Check.CanStand(cell.X, cell.Y)))
        {
            passed.Add(cell);
            foreach (var step in new[] { -1, 1 })
            {
                for (var i = 1; i <= LongestJump && IsFloor(cell + new Vector2i(step * i, 0)); i++)
                {
                    passed.Add(cell + new Vector2i(step * i, 0));
                }
            }
        }

        return [.. passed];

        bool IsFloor(Vector2i cell) => stretch.Contains(cell) && zone.Check.CanStand(cell.X, cell.Y);
    }

    /// <summary>The places that a move joins to each place of a set, whichever way the move goes.</summary>
    private static ILookup<Vector2i, Vector2i> Neighbours(BuiltZone zone, HashSet<Vector2i> cells) =>
        zone.Check.Moves.Where(move => cells.Contains(move.From) && cells.Contains(move.To))
            .SelectMany(move => new[] { (move.From, move.To), (From: move.To, To: move.From) })
            .ToLookup(pair => pair.From, pair => pair.To);

    /// <summary>Every place that can be walked to from a start, each with the place before it on the shortest way there.</summary>
    private static Dictionary<Vector2i, Vector2i> Walk(ILookup<Vector2i, Vector2i> beside, Vector2i start)
    {
        var came = new Dictionary<Vector2i, Vector2i> { [start] = start };
        var open = new Queue<Vector2i>([start]);
        while (open.TryDequeue(out var cell))
        {
            foreach (var next in beside[cell])
            {
                if (came.TryAdd(next, cell))
                {
                    open.Enqueue(next);
                }
            }
        }

        return came;
    }
}
