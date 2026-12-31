using App2d.Core.Input;
using App2d.Core.IO;
using App2d.Core.Json;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d;

public sealed record AudioLevels(int Master = 100, int SoundEffects = 100, int Music = 45)
{
    [JsonIgnore] public float EffectsGain => Master * SoundEffects / 10000f;
    [JsonIgnore] public float MusicGain => Master * Music / 10000f;
}

public sealed class GameSettings
{
    internal Dictionary<string, ButtonBinding>? SavedDefaultBindings { get; }
    internal Dictionary<string, Dictionary<string, ButtonBinding>> SavedProfiles { get; }

    public GameSettings(
        IReadOnlyDictionary<string, ButtonBinding>? bindings = null,
        ControlProfile? profile = null,
        Dictionary<string, ButtonBinding>? savedDefaultBindings = null,
        Dictionary<string, Dictionary<string, ButtonBinding>>? savedProfiles = null)
    {
        Controls = new(bindings, profile);
        SavedDefaultBindings = savedDefaultBindings;
        SavedProfiles = savedProfiles ?? new(StringComparer.Ordinal);
    }

    public GameControls Controls { get; }
    public AudioLevels Audio { get; set; } = new();
}

/// <summary>Preferences belong to the local player, whichever world or standalone level is played.</summary>
public sealed class SettingsStore(string path)
{
    public static SettingsStore Alongside(SaveStore progress)
    {
        var user = new UserDataLocations(Path.GetDirectoryName(progress.Path)!);
        // A caller can choose any filename for the progress, even settings.json.
        return new(string.Equals(user.Settings, progress.Path, StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(progress.Path, "preferences.json") : user.Settings);
    }

    private sealed record FileData(
        AudioLevels? Audio,
        Dictionary<string, ButtonBinding>? Bindings,
        Dictionary<string, Dictionary<string, ButtonBinding>>? Profiles = null);

    private static readonly JsonSerializerOptions Format = new(JsonProfiles.CamelCaseInsensitive)
    {
        Converters =
        {
            new JsonStringEnumConverter<GamepadButton2D>(allowIntegerValues: false),
            new JsonStringEnumConverter<Keys>(allowIntegerValues: false)
        }
    };

    public GameSettings Load(ControlProfile? profile = null)
    {
        var active = profile ?? GameControls.DefaultProfile;
        var isDefault = string.Equals(active.Name, ControlProfile.DefaultName, StringComparison.Ordinal);
        try
        {
            if (!File.Exists(path)) return new(profile: active);
            var file = JsonSerializer.Deserialize<FileData>(File.ReadAllText(path), Format);
            var audio = file?.Audio ?? new();
            var profiles = file?.Profiles is not null
                ? new Dictionary<string, Dictionary<string, ButtonBinding>>(file.Profiles, StringComparer.Ordinal)
                : new Dictionary<string, Dictionary<string, ButtonBinding>>(StringComparer.Ordinal);

            Dictionary<string, ButtonBinding>? activeBindings = isDefault
                ? file?.Bindings
                : profiles.TryGetValue(active.Name, out var found) ? found : null;

            return new(activeBindings, active, file?.Bindings, profiles)
            {
                Audio = new(Math.Clamp(audio.Master, 0, 100), Math.Clamp(audio.SoundEffects, 0, 100), Math.Clamp(audio.Music, 0, 100))
            };
        }
        catch (Exception error) when (FileError(error) || error is JsonException)
        {
            return new(profile: active);
        }
    }

    public bool TrySave(GameSettings settings)
    {
        try
        {
            var profileName = settings.Controls.Profile.Name;
            var isDefault = string.Equals(profileName, ControlProfile.DefaultName, StringComparison.Ordinal);
            var defaultBindings = isDefault ? settings.Controls.Snapshot() : settings.SavedDefaultBindings;
            var profiles = new Dictionary<string, Dictionary<string, ButtonBinding>>(settings.SavedProfiles, StringComparer.Ordinal);
            if (!isDefault)
                profiles[profileName] = settings.Controls.Snapshot();

            var file = new FileData(
                settings.Audio,
                defaultBindings,
                profiles.Count > 0 ? profiles : null);
            AtomicFile.WriteAllText(path, JsonSerializer.Serialize(file, Format));
            return true;
        }
        catch (Exception error) when (FileError(error))
        {
            return false;
        }
    }

    private static bool FileError(Exception error) =>
        error is IOException or UnauthorizedAccessException or SecurityException or NotSupportedException or ArgumentException;
}
