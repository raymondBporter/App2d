using App2d.Core.Json;
using App2d.Levels;
using System.Collections.Immutable;
using System.Text.Json;

namespace App2d.WorldGeneration;

/// <summary>The order of the journey is authored. Ground and encounters have independent, reproducible seeds.</summary>
internal static class Overworld
{
    private sealed record Area(string Name, string Kind, int Chunks, int Height, string? Entrance);
    internal sealed record Encounter(int TilesPerEnemy, int Limit, Dictionary<string, int> Weights)
    {
        public string[] Animals { get; init; } = [];
    }

    // These IDs, in this order, are also the tile catalog in the saved database.
    public static readonly ImmutableArray<string> Kinds =
        ["plains", "forest", "swamp", "desert", "mountain", "snow", "graveyard", "brute-camp", "orc-city", "town", "jungle"];
    public static readonly ImmutableArray<string> Tilesets = [.. Kinds.Select(kind => "area-" + kind)];

    public static WorldPlan Plan(ulong seed, string layout)
    {
        var areas = JsonSerializer.Deserialize<Area[]>(File.ReadAllText(layout), JsonProfiles.World);
        if (areas is not { Length: > 0 }) throw new InvalidDataException("The overworld needs areas.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var zones = ImmutableArray.CreateBuilder<ZonePlan>();
        var gates = ImmutableArray.CreateBuilder<Gate>();
        var left = 0;
        for (var i = 0; i < areas.Length; i++)
        {
            var a = areas[i];
            if (a is null || !Kinds.Contains(a.Kind) || string.IsNullOrWhiteSpace(a.Name) || !names.Add(a.Name) ||
                a.Chunks is < 2 or > 24 || a.Height is < 32 or > WorldPlan.Height - 40)
                throw new InvalidDataException($"Check overworld area {i + 1}. Use a unique name, known kind, 2–24 chunks and height 32–260.");
            var theme = a.Kind switch
            {
                "forest" or "jungle" or "swamp" or "plains" => "prehistoric",
                "desert" or "orc-city" or "brute-camp" => "wasteland",
                _ => "medieval"
            };
            zones.Add(new ZonePlan(i, a.Kind, a.Name, theme, left, a.Chunks * WorldPlan.ChunkSize,
                WorldSeeds.Derive(seed, "terrain/" + a.Name), WorldSeeds.Derive(seed, "population/" + a.Name))
            { Plateau = a.Height, Entrance = a.Entrance });
            var previous = areas[Math.Max(0, i - 1)];
            // Give the wider area more of the climb. Short towns keep a broad, level middle.
            var (before, after) = (Capacity(previous), Capacity(a));
            if (Math.Abs(a.Height - previous.Height) > before + after)
                throw new InvalidDataException($"Widen {a.Name} or reduce the climb from {previous.Name}.");
            var border = previous.Height + (int)Math.Round((a.Height - previous.Height) * (double)before / (before + after));
            gates.Add(new(left, border, null, null));
            left += a.Chunks * WorldPlan.ChunkSize;
        }
        gates.Add(new(left, areas[^1].Height, null, null));
        var plan = new WorldPlan(seed, zones.ToImmutable(), gates.ToImmutable());
        plan.Validate();
        return plan;

        static int Capacity(Area area)
        {
            var width = area.Chunks * WorldPlan.ChunkSize;
            return (width / 2 - AreaTerrain.Radius(width, area.Kind) - 10) / 2;
        }
    }

    public static Encounter Population(string kind)
    {
        var path = Path.Combine(LevelFiles.Root, "encounters.json");
        var rules = JsonSerializer.Deserialize<Dictionary<string, Encounter>>(File.ReadAllText(path), JsonProfiles.World);
        if (rules is null || !rules.TryGetValue(kind, out var rule) || rule is null || rule.Limit < 0 ||
            rule.TilesPerEnemy < 1 || rule.Weights is null || (rule.Limit > 0 && rule.Weights.Count == 0) ||
            (kind == "town" && rule.Limit != 0) ||
            rule.Animals is null || rule.Animals.Any(key => ThingTypes.Require(key).Enemy?.Control.Disposition != Disposition.Defensive) ||
            rule.Weights.Any(pair => pair.Value <= 0 || ThingTypes.Require(pair.Key).Enemy?.Control.Disposition != Disposition.Offensive))
            throw new InvalidDataException($"Invalid enemy pool for {kind} in {path}.");
        return rule;
    }
}
