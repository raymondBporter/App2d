using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Validation;
using System.Security;
using System.Text.Json;

namespace App2d;

public sealed class SaveStore
{
    private readonly Action<string, string> _write;

    public SaveStore(string path) : this(path, AtomicFile.WriteAllText) { }

    /// <param name="write">Puts a text in the file at a path.</param>
    internal SaveStore(string path, Action<string, string> write)
    {
        Ensure.NotNullOrWhiteSpace(path);
        Path = System.IO.Path.GetFullPath(path);
        _write = write;
    }

    public string Path { get; }

    public static SaveStore CreateDefault() => new(UserDataLocations.ForCurrentUser().PlayerSave);

    /// <summary>The saved progress, or null when there is none or the file cannot be used.</summary>
    public PlayerSave? TryLoad()
    {
        try
        {
            if (!File.Exists(Path))
            {
                return null;
            }

            return JsonSerializer.Deserialize<PlayerSave>(File.ReadAllText(Path), JsonProfiles.CamelCaseInsensitive) is { IsValid: true } save ? save : null;
        }
        catch (Exception exception) when (IsRecoverableFileException(exception) || exception is JsonException or ArgumentException)
        {
            return null;
        }
    }

    public bool TrySave(PlayerSave save)
    {
        Ensure.NotNull(save);
        try
        {
            _write(Path, JsonSerializer.Serialize(save, JsonProfiles.CamelCaseInsensitive));
            return true;
        }
        catch (Exception exception) when (IsRecoverableFileException(exception))
        {
            return false;
        }
    }

    private static bool IsRecoverableFileException(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or SecurityException or NotSupportedException;
}
