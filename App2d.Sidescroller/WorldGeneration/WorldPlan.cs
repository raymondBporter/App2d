using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace App2d.WorldGeneration;

/// <summary>
/// A border between zones, or an end of the world, at column <see cref="X"/>. Its rows are floors both sides share: the ground,
/// and a cave or a high route where one crosses.
/// </summary>
public sealed record Gate(int X, int Ground, int? Cave, int? High);

public sealed record ZonePlan(int Index, string Recipe, string Name, string Theme, int Left, int Width, [property: JsonRequired] ulong GroundSeed, [property: JsonRequired] ulong EnemySeed)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Plateau { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Entrance { get; init; }
}

/// <summary>
/// What is fixed about a world before any zone is drawn. A zone is drawn from its own plan and its two gates alone, which is
/// what makes it safe to draw one again.
/// </summary>
public sealed record WorldPlan([property: JsonRequired] ulong Seed, ImmutableArray<ZonePlan> Zones, ImmutableArray<Gate> Gates)
{
    /// <summary>The size of a tile in world units.</summary>
    public const float TileSize = 32f;
    /// <summary>How many tiles wide and high a chunk of the map is.</summary>
    public const int ChunkSize = 32;
    public const int Height = 300, TilesPerZone = 400, DefaultZoneCount = 12, GroundBase = 130;
    private const int MinimumZoneChunks = 10, MaximumZoneChunks = 15;
    private const int GroundWander = 12, MinimumCaveDepth = 25, MaximumCaveDepth = 45, MinimumHighRise = 24, MaximumHighRise = 38;

    [JsonIgnore]
    public int Width => Zones.Sum(zone => zone.Width);

    [JsonIgnore]
    internal ImmutableArray<string> Tilesets => Zones[0].Plateau is null ? Recipes.Tilesets : Overworld.Tilesets;

    /// <summary>The count of zones is even, because only then do whole chunks add up to <see cref="TilesPerZone"/> tiles a zone.</summary>
    public static WorldPlan Create(ulong seed, int zoneCount = DefaultZoneCount)
    {
        Ensure.Positive(zoneCount);
        Ensure.ThrowIf(zoneCount % 2 != 0, "A world has an even number of zones.", nameof(zoneCount));
        var widths = CreateWidths(seed, zoneCount);
        var plan = new WorldPlan(seed, CreateZones(seed, widths), CreateGates(seed, widths));
        plan.Validate();
        return plan;
    }

    public void Validate()
    {
        Ensure.ThrowIf(Zones.IsDefaultOrEmpty, "A world has zones.", nameof(Zones));
        Ensure.ThrowIf(Gates.IsDefault || Gates.Length != Zones.Length + 1, "A world has one more gate than zones.", nameof(Gates));
        var left = 0;
        foreach (var (index, zone) in Zones.Index())
        {
            Ensure.ThrowIf(zone is null, $"Zone {index} is null.", nameof(Zones));
            Ensure.ThrowIf(zone.Index != index || zone.Left != left, $"Zone {index} does not follow the zone before it.", nameof(Zones));
            Ensure.ThrowIf(zone.Width % ChunkSize != 0, $"Zone {index} does not end on a chunk border.", nameof(Zones));
            Ensure.ThrowIf(zone.Plateau.HasValue != Zones[0].Plateau.HasValue, "Cannot mix area and legacy layouts.", nameof(Zones));
            if (zone.Plateau is { } row)
            {
                Ensure.InRange(row, 32, Height - 40);
                Ensure.InRange(zone.Width, 3 * ChunkSize, 24 * ChunkSize);
                Ensure.ThrowIfNot(Overworld.Kinds.Contains(zone.Recipe), $"Unknown area '{zone.Recipe}'.", nameof(Zones));
                left += zone.Width;
                continue;
            }
            Ensure.InRange(zone.Width, MinimumZoneChunks * ChunkSize, MaximumZoneChunks * ChunkSize);
            var recipe = Recipes.All.FirstOrDefault(recipe => recipe.Id == zone.Recipe);
            Ensure.ThrowIf(recipe is null, $"Zone {index} has the recipe '{zone.Recipe}', which does not exist.", nameof(Zones));
            Ensure.ThrowIfNot(recipe.Tiles.ContainsKey(zone.Theme), $"Zone {index} has no tiles for the theme '{zone.Theme}'.", nameof(Zones));
            left += zone.Width;
        }

        foreach (var (index, gate) in Gates.Index())
        {
            Ensure.ThrowIf(gate is null, $"Gate {index} is null.", nameof(Gates));
            Ensure.ThrowIf(gate.X != (index < Zones.Length ? Zones[index].Left : left), $"Gate {index} is not on its border.", nameof(Gates));
            Ensure.InRange(gate.Ground, 1, Height - 1);
            Ensure.ThrowIf(gate.Cave is { } cave && (cave < 1 || cave >= gate.Ground), $"Gate {index} has a cave that is not below its ground.", nameof(Gates));
            Ensure.ThrowIf(gate.High is { } high && (high <= gate.Ground || high >= Height), $"Gate {index} has a high route that is not above its ground.", nameof(Gates));
        }
    }

    private static ImmutableArray<int> CreateWidths(ulong seed, int zoneCount)
    {
        var random = WorldSeeds.Stream(seed, "widths");
        var chunks = new int[zoneCount];
        for (var i = 0; i < zoneCount; i++)
        {
            chunks[i] = random.Next(MinimumZoneChunks, MaximumZoneChunks + 1);
        }

        // One chunk at a time goes to or from some zone until the world is as wide as it has to be.
        var excess = chunks.Sum() - (zoneCount * TilesPerZone / ChunkSize);
        while (excess != 0)
        {
            var i = random.Next(zoneCount);
            var changed = chunks[i] - Math.Sign(excess);
            if (changed is >= MinimumZoneChunks and <= MaximumZoneChunks)
            {
                chunks[i] = changed;
                excess -= Math.Sign(excess);
            }
        }

        return [.. chunks.Select(count => count * ChunkSize)];
    }

    private static ImmutableArray<ZonePlan> CreateZones(ulong seed, ImmutableArray<int> widths)
    {
        var zoneCount = widths.Length;
        var random = WorldSeeds.Stream(seed, "zones");
        var recipes = new ZoneRecipe[zoneCount];
        for (var i = 0; i < zoneCount; i++)
        {
            // Two neighbours are never the same kind, and a world does not begin in the mountains.
            var choices = Recipes.All.Where(recipe => i == 0 ? recipe.Theme is not null : recipe != recipes[i - 1]).ToArray();
            recipes[i] = choices[random.Next(choices.Length)];
        }

        var zones = ImmutableArray.CreateBuilder<ZonePlan>(zoneCount);
        var names = new HashSet<string>(StringComparer.Ordinal);
        var left = 0;
        for (var i = 0; i < zoneCount; i++)
        {
            var recipe = recipes[i];
            var theme = recipe.Theme ?? NeighbourTheme(random, recipes, i);
            var unused = recipe.Names.Where(name => !names.Contains(name)).ToArray();
            var name = unused.Length > 0 ? unused[random.Next(unused.Length)] : recipe.Names[random.Next(recipe.Names.Length)];
            names.Add(name);
            zones.Add(new(i, recipe.Id, name, theme, left, widths[i], WorldSeeds.Derive(seed, "ground", i), WorldSeeds.Derive(seed, "enemies", i)));
            left += widths[i];
        }

        return zones.MoveToImmutable();
    }

    /// <summary>The theme of the zone before or after one that has none of its own.</summary>
    private static string NeighbourTheme(Random random, ZoneRecipe[] recipes, int index)
    {
        var themes = new[] { index - 1, index + 1 }.Where(i => i >= 0 && i < recipes.Length).Select(i => recipes[i].Theme).OfType<string>().ToArray();
        return themes[random.Next(themes.Length)];
    }

    private static ImmutableArray<Gate> CreateGates(ulong seed, ImmutableArray<int> widths)
    {
        var random = WorldSeeds.Stream(seed, "gates");
        var gates = ImmutableArray.CreateBuilder<Gate>(widths.Length + 1);
        var (x, ground) = (0, GroundBase + random.Next(-GroundWander, GroundWander + 1));
        for (var i = 0; i <= widths.Length; i++)
        {
            var inner = i > 0 && i < widths.Length;
            int? cave = inner && random.Next(2) == 0 ? ground - random.Next(MinimumCaveDepth, MaximumCaveDepth + 1) : null;
            int? high = inner && random.Next(3) == 0 ? ground + random.Next(MinimumHighRise, MaximumHighRise + 1) : null;
            gates.Add(new(x, ground, cave, high));
            x += i < widths.Length ? widths[i] : 0;
            ground = Math.Clamp(ground + random.Next(-GroundWander, GroundWander + 1), GroundBase - GroundWander, GroundBase + GroundWander);
        }

        return gates.MoveToImmutable();
    }
}
