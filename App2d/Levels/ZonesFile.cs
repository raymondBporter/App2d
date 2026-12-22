using App2d.Core.Geometry.Primitives;
using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Simulation.Level;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Levels;

/// <summary>Reads and writes <c>zones.json</c>: the named regions of a level, with what the player is told to do in each.</summary>
public static class ZonesFile
{

    public static ImmutableArray<Zone> Load(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            var file = JsonSerializer.Deserialize<ZoneFile>(File.ReadAllText(path), JsonProfiles.StrictCamelCase)
                ?? throw new InvalidDataException("Zone document is null.");
            if (file.Version != 1 || file.Zones is null)
            {
                throw new InvalidDataException("Expected zone format version 1.");
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var zones = ImmutableArray.CreateBuilder<Zone>(file.Zones.Length);
            foreach (var entry in file.Zones)
            {
                if (entry is null)
                {
                    throw new InvalidDataException("A zone entry cannot be null.");
                }

                var zone = new Zone(entry.Id, entry.Name, Rect2f.Create(new(entry.MinX, entry.MinY), new(entry.MaxX, entry.MaxY)), entry.Priority)
                {
                    Theme = entry.Theme ?? "",
                    Objective = entry.Objective ?? "",
                    Hint = entry.Hint ?? "",
                    GamepadHint = entry.GamepadHint ?? entry.Hint ?? "",
                };
                if (!ids.Add(zone.Id))
                {
                    throw new InvalidDataException($"Duplicate zone ID '{zone.Id}'.");
                }

                zones.Add(zone);
            }
            return zones.MoveToImmutable();
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException($"Invalid zones in '{path}': {e.Message}", e);
        }
    }

    public static void Save(string path, IEnumerable<Zone> zones)
    {
        var entries = zones.Select(zone => new ZoneEntry(zone.Id, zone.Name, zone.Bounds.Min.X, zone.Bounds.Min.Y, zone.Bounds.Max.X, zone.Bounds.Max.Y, zone.Priority)
        {
            Theme = NullIfEmpty(zone.Theme),
            Objective = NullIfEmpty(zone.Objective),
            Hint = NullIfEmpty(zone.Hint),
            GamepadHint = zone.GamepadHint == zone.Hint ? null : NullIfEmpty(zone.GamepadHint),
        });
        AtomicFile.WriteAllText(path, JsonSerializer.Serialize(new ZoneFile(1, [.. entries]), JsonProfiles.World));

        static string? NullIfEmpty(string text) => text.Length > 0 ? text : null;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Instantiated by System.Text.Json.")]
    private sealed record ZoneFile(int Version, ZoneEntry[] Zones);
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Instantiated by System.Text.Json.")]
    private sealed record ZoneEntry(string Id, string Name,
        [property: JsonRequired] float MinX, [property: JsonRequired] float MinY,
        [property: JsonRequired] float MaxX, [property: JsonRequired] float MaxY, int Priority)
    {
        public string? Theme { get; init; }
        public string? Objective { get; init; }
        public string? Hint { get; init; }
        public string? GamepadHint { get; init; }
    }
}
