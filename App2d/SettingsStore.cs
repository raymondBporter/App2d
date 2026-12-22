using App2d.Core.Input;
using App2d.Core.IO;
using App2d.Core.Json;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d;

internal sealed record AudioLevels(int Master = 100, int SoundEffects = 100, int Music = 45)
{
    [JsonIgnore] public float EffectsGain => Master * SoundEffects / 10000f;
    [JsonIgnore] public float MusicGain => Master * Music / 10000f;
}

internal sealed class GameSettings(IReadOnlyDictionary<string, ButtonBinding>? bindings = null)
{
    public GameControls Controls { get; } = new(bindings);
    public AudioLevels Audio { get; set; } = new();
}

/// <summary>Preferences belong to the local player, whichever world or standalone level is played.</summary>
internal sealed class SettingsStore(string path)
{
    public static SettingsStore Alongside(SaveStore progress)
    {
        var user = new UserDataLocations(Path.GetDirectoryName(progress.Path)!);
        // A caller can choose any filename for the progress, even settings.json.
        return new(string.Equals(user.Settings, progress.Path, StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(progress.Path, "preferences.json") : user.Settings);
    }

    private sealed record FileData(AudioLevels? Audio, Dictionary<string, ButtonBinding>? Bindings);
    private static readonly JsonSerializerOptions Format = new(JsonProfiles.CamelCaseInsensitive)
    {
        Converters =
        {
            new JsonStringEnumConverter<GamepadButton2D>(allowIntegerValues: false),
            new JsonStringEnumConverter<Keys>(allowIntegerValues: false)
        }
    };

    public GameSettings Load()
    {
        try
        {
            if (!File.Exists(path)) return new();
            var file = JsonSerializer.Deserialize<FileData>(File.ReadAllText(path), Format);
            var audio = file?.Audio ?? new();
            return new(file?.Bindings)
            {
                Audio = new(Math.Clamp(audio.Master, 0, 100), Math.Clamp(audio.SoundEffects, 0, 100), Math.Clamp(audio.Music, 0, 100))
            };
        }
        catch (Exception error) when (FileError(error) || error is JsonException)
        {
            return new();
        }
    }

    public bool TrySave(GameSettings settings)
    {
        try
        {
            var bindings = GameControls.Actions.ToDictionary(item => item.Action.ToString(), item => settings.Controls[item.Action]);
            AtomicFile.WriteAllText(path, JsonSerializer.Serialize(new FileData(settings.Audio, bindings), Format));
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
