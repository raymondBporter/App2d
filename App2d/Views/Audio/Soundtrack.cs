using App2d.Core.Audio;
using App2d.Core.Json;
using App2d.Simulation.Level;
using System.Collections.Immutable;
using System.Text.Json;

namespace App2d.Views.Audio;

public readonly record struct MusicSelection(string Piece, string Mood);

/// <summary>Presentation policy binds reusable world IDs to music, without adding audio to zone geometry.</summary>
public sealed class Soundtrack
{
    public ImmutableDictionary<string, MusicCue2D> Cues { get; }
    public MusicSelection Default { get; }
    public ImmutableDictionary<string, MusicSelection> Zones { get; }

    public Soundtrack(IReadOnlyDictionary<string, MusicCue2D> cues, MusicSelection fallback,
        IReadOnlyDictionary<string, MusicSelection> zones)
    {
        Cues = cues.ToImmutableDictionary(StringComparer.Ordinal);
        Default = fallback;
        Zones = zones.ToImmutableDictionary(StringComparer.Ordinal);
        Validate(Default);
        foreach (var selection in Zones.Values)
        {
            Validate(selection);
        }
    }

    public MusicSelection ForZone(Zone? zone) => zone is not null && Zones.TryGetValue(zone.Id, out var selection) ? selection : Default;

    public void Validate(MusicSelection selection)
    {
        if (string.IsNullOrWhiteSpace(selection.Piece) || string.IsNullOrWhiteSpace(selection.Mood) ||
            !Cues.TryGetValue(selection.Piece, out var cue) || !cue.Moods.ContainsKey(selection.Mood))
        {
            throw new InvalidDataException($"Unknown music selection: {selection}");
        }
    }

    /// <summary>Loads <c>soundtrack.json</c> and its cues. Its zone table is keyed by zone id; a level's zone without an entry plays the default.</summary>
    public static Soundtrack Load(string root)
    {
        var file = JsonSerializer.Deserialize<SoundtrackFile>(File.ReadAllText(Path.Combine(root, "soundtrack.json")), JsonProfiles.StrictCamelCase)
            ?? throw new InvalidDataException("Empty soundtrack definition.");
        if (file.Version != 1 || file.Cues is not { Length: > 0 } || file.Zones is null)
        {
            throw new InvalidDataException("Expected soundtrack format version 1.");
        }

        var cues = new Dictionary<string, MusicCue2D>(StringComparer.Ordinal);
        foreach (var id in file.Cues)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            {
                throw new InvalidDataException("Music cue IDs must use letters, digits and hyphens.");
            }

            if (!cues.TryAdd(id, MusicCue2D.Load(Path.Combine(root, id, "manifest.json"))))
            {
                throw new InvalidDataException($"Duplicate music cue '{id}'.");
            }
        }
        return new(cues, file.Default, file.Zones);
    }

    private sealed record SoundtrackFile(int Version, string[] Cues, MusicSelection Default, Dictionary<string, MusicSelection> Zones);
}
