using App2d.Core.Validation;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.WorldGeneration;

internal readonly record struct BuiltPlace(string Id, PlaceLevel Level, int Shape, int Left, int Width);

/// <summary>
/// A finished zone. The ground is the row in which the player walks from gate to gate, for each column from the zone's left
/// border on. The reach starts from the ground at the left gate.
/// </summary>
internal sealed record BuiltZone(ZonePlan Plan, WorldCanvas Canvas, ImmutableArray<int> Ground, ImmutableArray<BuiltPlace> Places, ImmutableArray<Way> Ways, ImmutableArray<Vector2i> Trees, ImmutableArray<Vector2i> Lifts, ImmutableArray<int> RepairLadders, ReachCheck Check, ReachResult Reach);

/// <summary>A zone that is drawn but not checked yet, with a site for each place of its layout.</summary>
internal sealed record ZoneDraft(WorldCanvas Canvas, ZoneLines Lines, ImmutableArray<PlaceSite> Sites);

/// <summary>A world that cannot be made. It says which seed and which spot, because another seed will do. Its zones count from 1, as the World tab counts them.</summary>
public sealed class WorldGenerationException(ulong seed, int zone, Vector2i spot, string reason)
    : Exception($"World {seed} cannot be made: zone {zone + 1} fails at column {spot.X}, row {spot.Y}. {reason}");

/// <summary>
/// Builds a zone from its own plan and its two gates, and from nothing else. Every step draws from its own stream, so building
/// one place again changes no other.
/// </summary>
internal static class ZoneBuilder
{
    private const int MaximumAttempts = 8, MostLadders = 4;
    /// <summary>The ground stays level for this many columns at a gate, and beside a place.</summary>
    private const int GateFlat = 6, SiteMargin = 2;
    private const int GroundWander = 12, ShortestRun = 3;
    /// <summary>A floor this close below the ground still belongs to what stands on the ground.</summary>
    private const int GroundDepth = 4;
    /// <summary>How far below the ground the caves are, away from the gates.</summary>
    private const int NearestCave = 28, FarthestCave = 42;

    public static BuiltZone Build(WorldPlan plan, int zone, Traversal traversal) =>
        plan.Zones[zone].Plateau is not null ? AreaTerrain.Build(plan, zone, traversal) : Build(plan, zone, CreateLayout(plan, zone), traversal);

    /// <summary>Builds a zone with the places that a layout names, whatever its recipe is.</summary>
    public static BuiltZone Build(WorldPlan plan, int zone, ZoneLayout layout, Traversal traversal)
    {
        var zonePlan = plan.Zones[zone];
        var tiles = Recipes.Require(zonePlan.Recipe).Tiles[zonePlan.Theme];
        var attempts = new int[layout.Sites.Length];
        while (true)
        {
            var (canvas, lines, sites) = Draw(plan, zone, layout, attempts);
            ImmutableArray<Vector2i> trees = [.. sites.SelectMany(site => site.Trees)];
            var start = new Vector2i(zonePlan.Left + (zone == 0 ? ZoneLayout.EndWall : 0), plan.Gates[zone].Ground);
            var ladders = ImmutableArray.CreateBuilder<int>();
            while (true)
            {
                var check = new ReachCheck(traversal, canvas.ToReachGrid(trees.Select(TreeAt)));
                var reach = check.From(start);
                if (reach.LostFloors.IsEmpty)
                {
                    return new(zonePlan, canvas, [.. lines.Ground], [.. layout.Sites.Select(site => new BuiltPlace(site.Place.Id, site.Place.Level, site.Shape, site.Left, site.Width))],
                        [.. sites.SelectMany(site => site.Ways)], trees, [.. sites.SelectMany(site => site.Lifts)], ladders.ToImmutable(), check, reach);
                }

                var length = ladders.Count < MostLadders ? reach.LostFloors.Select(floor => ZoneRepair.TryJoin(canvas, check, reach, floor, tiles)).FirstOrDefault(ladder => ladder is not null) : null;
                if (length is not null)
                {
                    ladders.Add(length.Value);
                    continue;
                }

                var lost = reach.LostFloors[0];
                var spot = new Vector2i(lost.X + (lost.Length / 2), lost.Y);
                var failed = layout.FindSite(spot, spot.Y < lines.Ground[spot.X - lines.Left] - GroundDepth);
                if (++attempts[failed] == MaximumAttempts)
                {
                    throw new WorldGenerationException(plan.Seed, zone, spot, $"The place '{layout.Sites[failed].Place.Id}' was built {MaximumAttempts} times, and a floor there is still out of reach.");
                }

                break;
            }
        }
    }

    public static ZoneLayout CreateLayout(WorldPlan plan, int zone)
    {
        Ensure.NotNull(plan);
        var zonePlan = plan.Zones[Ensure.Index(zone, plan.Zones.Length)];
        return ZoneLayout.Create(plan.Seed, zonePlan, plan.Gates[zone], plan.Gates[zone + 1], WorldSeeds.Stream(zonePlan.GroundSeed, "places"));
    }

    /// <summary>Draws a zone without looking whether the player can get everywhere. Each place is drawn as its attempt number says.</summary>
    public static ZoneDraft Draw(WorldPlan plan, int zone, ZoneLayout layout, int[] attempts)
    {
        var (zonePlan, leftGate, rightGate, isLast) = (plan.Zones[zone], plan.Gates[zone], plan.Gates[zone + 1], zone == plan.Zones.Length - 1);
        var tiles = Recipes.Require(zonePlan.Recipe).Tiles[zonePlan.Theme];
        var lines = CreateLines(plan.Seed, zonePlan, leftGate, rightGate, layout, isLast);
        var canvas = new WorldCanvas(zonePlan.Left, zonePlan.Width);
        FillGround(canvas, zonePlan, lines, tiles, isLast);
        var sites = BuildPlaces(canvas, zonePlan, lines, tiles, layout, CreateDecks(zonePlan, leftGate, rightGate, lines, layout), attempts);
        JoinCaves(canvas, zonePlan, leftGate, rightGate, tiles, layout, sites);
        BuildBridges(canvas, zonePlan, leftGate, rightGate, tiles, layout, sites);
        return new(canvas, lines, [.. sites]);
    }

    /// <summary>The tree that a zone has at a root tile. Its shape follows from the position, so nothing else turns the tile into one.</summary>
    public static GiantTree TreeAt(Vector2i root) => GiantTree.At(new((root.X + 0.5f) * WorldPlan.TileSize, root.Y * WorldPlan.TileSize));

    /// <summary>The ground from gate to gate, level where a place stands on it, and the row that the caves follow below it.</summary>
    private static ZoneLines CreateLines(ulong seed, ZonePlan zone, Gate leftGate, Gate rightGate, ZoneLayout layout, bool isLast)
    {
        var random = WorldSeeds.Stream(zone.GroundSeed, "ground line");
        var roughness = Recipes.Require(zone.Recipe).Roughness;
        var (far, near) = (WorldSeeds.Waves(random, zone.Width, 95f), WorldSeeds.Waves(random, zone.Width, 21f));
        float Wanted(int i)
        {
            var share = i / (zone.Width - 1f);
            var freedom = Realf.Clamp01(MathF.Min(i, zone.Width - 1 - i) / 40f);
            return float.Lerp(leftGate.Ground, rightGate.Ground, share) + (freedom * Math.Clamp((9f * far[i]) + (6f * roughness * near[i]), -GroundWander, GroundWander));
        }

        // Level stretches, as columns from the zone's left border on: the gates, and each place on the ground.
        (int Left, int Right)[] flats =
        [
            (0, GateFlat + (zone.Index == 0 ? ZoneLayout.EndWall : 0)),
            .. layout.Sites.Where(site => site.Place.IsOnGround).OrderBy(site => site.Left).SelectMany(LevelColumns).Select(level => (level.Left - zone.Left, level.Right - zone.Left)),
            (zone.Width - 1 - GateFlat - (isLast ? ZoneLayout.EndWall : 0), zone.Width - 1),
        ];
        int CountAfter(int flat) => flats[flat + 1].Left - flats[flat].Right + 1;
        int StepAfter(int flat) => zone.Index == 0 && flats[flat].Right < ZoneLayout.GentleStart ? 1 : 1 + (int)MathF.Round((RouteBuilder.HighestStep - 1) * roughness);
        int RiseAfter(int flat) => StepAfter(flat) * ((CountAfter(flat) / ShortestRun) - 1);

        // A stretch must be low and high enough for the ground to reach the gate behind it.
        var allowed = new Interval<int>[flats.Length];
        allowed[^1] = Interval<int>.Singleton(rightGate.Ground);
        for (var i = flats.Length - 2; i >= 0; i--)
        {
            allowed[i] = Interval<int>.Create(allowed[i + 1].Min - RiseAfter(i), allowed[i + 1].Max + RiseAfter(i));
        }

        if (!allowed[0].Contains(leftGate.Ground))
        {
            throw new WorldGenerationException(seed, zone.Index, new(zone.Left, leftGate.Ground), $"The ground cannot get from there to row {rightGate.Ground} at the other gate.");
        }

        var ground = new int[zone.Width];
        var run = Interval<int>.Create(ShortestRun, 12 - (int)(6f * roughness));
        var level = leftGate.Ground;
        for (var i = 0; ; i++)
        {
            Array.Fill(ground, level, flats[i].Left, flats[i].Right - flats[i].Left + 1);
            if (i == flats.Length - 1)
            {
                break;
            }

            var (from, count) = (flats[i].Right, CountAfter(i));
            var next = allowed[i + 1].Clamp(Math.Clamp((int)MathF.Round(Wanted((flats[i + 1].Left + flats[i + 1].Right) / 2)), level - RiseAfter(i), level + RiseAfter(i)));
            RouteBuilder.Steps(random, level, next, count, column => Wanted(from + column), StepAfter(i), run).CopyTo(ground, from);
            level = next;
        }

        static (int Left, int Right)[] LevelColumns(Site site) => site.Place.LevelEnds is { } ends
            ? [(site.Left - SiteMargin, site.Left + ends - 1), (site.Right - ends + 1, site.Right + SiteMargin)]
            : [(site.Left - SiteMargin, site.Right + SiteMargin)];

        random = WorldSeeds.Stream(zone.GroundSeed, "cave line");
        var (start, end) = (leftGate.Cave ?? leftGate.Ground - random.Next(NearestCave, FarthestCave), rightGate.Cave ?? rightGate.Ground - random.Next(NearestCave, FarthestCave));
        var drift = WorldSeeds.Waves(random, zone.Width, 70f);
        var cave = ground.Select((row, i) => Math.Clamp((int)MathF.Round(float.Lerp(start, end, i / (zone.Width - 1f)) + (7f * drift[i])), row - FarthestCave, row - NearestCave)).ToArray();
        return new(zone.Left, ground, cave);
    }

    /// <summary>Fills everything below the ground line, with a ragged border between the ground and the rock deeper down.</summary>
    private static void FillGround(WorldCanvas canvas, ZonePlan zone, ZoneLines lines, ZoneTiles tiles, bool isLast)
    {
        var random = WorldSeeds.Stream(zone.GroundSeed, "soil");
        var (slow, fast) = (WorldSeeds.Waves(random, zone.Width, 25f), WorldSeeds.Waves(random, zone.Width, 3f));
        for (var i = 0; i < zone.Width; i++)
        {
            var (x, ground) = (zone.Left + i, lines.Ground[i]);
            var soil = 11 + (int)MathF.Round((4f * slow[i]) + (1.5f * fast[i]));
            canvas.Rock(x, 0, x, ground - soil - 1, tiles.Wall);
            canvas.Rock(x, ground - soil, x, ground - 1, tiles.Ground);
        }

        if (zone.Index == 0)
        {
            canvas.Rock(zone.Left, 0, zone.Left + ZoneLayout.EndWall - 1, WorldPlan.Height - 1, tiles.Wall);
        }

        if (isLast)
        {
            canvas.Rock(zone.Left + zone.Width - ZoneLayout.EndWall, 0, zone.Left + zone.Width - 1, WorldPlan.Height - 1, tiles.Wall);
        }
    }

    /// <summary>The rows in which bridges reach the places above the ground. Each follows the one before it, or the gate, as far as its place allows.</summary>
    private static Deck[] CreateDecks(ZonePlan zone, Gate leftGate, Gate rightGate, ZoneLines lines, ZoneLayout layout)
    {
        var random = WorldSeeds.Stream(zone.GroundSeed, "decks");
        var decks = new Deck[layout.Sites.Length];
        foreach (var (index, site) in layout.Sites.Index().Where(site => site.Item.Place.Level == PlaceLevel.Up).OrderBy(site => site.Item.Left))
        {
            var before = Find(bridge => bridge.To == index);
            var after = Find(bridge => bridge.From == index);
            var (ground, rises) = (lines.Ground.AsSpan(site.Left - lines.Left, site.Width).ToArray().Max(), site.Place.DeckRise(site.Width));
            var near = after is { To: null } ? rightGate.High : before is { From: { } place } ? decks[place].Row : before is not null ? leftGate.High : null;
            var rise = (near - ground + random.Next(-4, 5)) ?? random.Next(rises.Min, rises.Max + 1);
            decks[index] = new(ground + rises.Clamp(rise), before is not null, after is not null);
        }

        return decks;

        Bridge? Find(Func<Bridge, bool> isIt)
        {
            var found = layout.Bridges.Where(isIt).ToArray();
            return found.Length > 0 ? found[0] : null;
        }
    }

    /// <summary>What stands on the ground comes first, because the caves keep away from the ground above them.</summary>
    private static PlaceSite[] BuildPlaces(WorldCanvas canvas, ZonePlan zone, ZoneLines lines, ZoneTiles tiles, ZoneLayout layout, Deck[] decks, int[] attempts)
    {
        var sites = new PlaceSite[layout.Sites.Length];
        foreach (var (index, site) in layout.Sites.Index().OrderByDescending(site => site.Item.Place.IsOnGround))
        {
            sites[index] = new(canvas, tiles, WorldSeeds.Stream(zone.GroundSeed, "place", index, attempts[index]), lines, site.Left, site.Width, site.Shape, decks[index]);
            site.Place.Build(sites[index]);
        }

        return sites;
    }

    private static void JoinCaves(WorldCanvas canvas, ZonePlan zone, Gate leftGate, Gate rightGate, ZoneTiles tiles, ZoneLayout layout, PlaceSite[] sites)
    {
        var route = 0;
        foreach (var stretch in layout.Stretches)
        {
            Doorway? from = stretch.FromLeftGate ? new(new(zone.Left, leftGate.Cave!.Value), 1, RouteLevel.Cave) : null;
            foreach (var index in stretch.Sites)
            {
                JoinTo(DoorwayOf(sites[index], -1));
                from = DoorwayOf(sites[index], 1);
            }

            if (stretch.ToRightGate)
            {
                JoinTo(new(new(zone.Left + zone.Width - 1, rightGate.Cave!.Value), -1, RouteLevel.Cave));
            }

            void JoinTo(Doorway to)
            {
                if (from is { } start)
                {
                    RouteBuilder.Join(canvas, start, to, tiles, WorldSeeds.Stream(zone.GroundSeed, "route", route++));
                }
            }
        }

        static Doorway DoorwayOf(PlaceSite site, int direction) => site.Doorways.Single(doorway => doorway.Level == RouteLevel.Cave && doorway.Direction == direction);
    }

    /// <summary>They come last, so that their posts stand on whatever is below.</summary>
    private static void BuildBridges(WorldCanvas canvas, ZonePlan zone, Gate leftGate, Gate rightGate, ZoneTiles tiles, ZoneLayout layout, PlaceSite[] sites)
    {
        foreach (var (index, bridge) in layout.Bridges.Index())
        {
            var from = bridge.From is { } left ? DoorwayOf(sites[left], 1) : new(new(zone.Left, leftGate.High!.Value), 1, RouteLevel.High);
            var to = bridge.To is { } right ? DoorwayOf(sites[right], -1) : new(new(zone.Left + zone.Width - 1, rightGate.High!.Value), -1, RouteLevel.High);
            RouteBuilder.Join(canvas, from, to, tiles, WorldSeeds.Stream(zone.GroundSeed, "bridge", index), CanHavePost);
        }

        // By the layout and not by what is drawn, or building a place again could move a post beside it.
        bool CanHavePost(int x) => !layout.Sites.Any(site => site.Place.WallsWithin is { } within &&
            ((x >= site.Left - RouteBuilder.PostClearance && x < site.Left + within) || (x > site.Right - within && x <= site.Right + RouteBuilder.PostClearance)));

        static Doorway DoorwayOf(PlaceSite site, int direction) => site.Doorways.Single(doorway => doorway.Level == RouteLevel.High && doorway.Direction == direction);
    }
}
