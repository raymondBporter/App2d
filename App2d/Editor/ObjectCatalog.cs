using App2d.Core.Objects;
using App2d.Core.Validation;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace App2d.Editor;

/// <summary>The world's object-file palette and cached loading of world-local or shared object files.</summary>
internal sealed class ObjectCatalog
{
    private const string Folder = "objects";
    private readonly string _worldRoot;
    private readonly Dictionary<string, ObjectAsset2D> _loaded = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, Exception> _failures = [with(StringComparer.OrdinalIgnoreCase)];
    private IReadOnlyList<string> _paths = [];

    public ObjectCatalog(string worldRoot)
    {
        Ensure.ThrowIfNullOrWhiteSpace(worldRoot);
        _worldRoot = Path.GetFullPath(worldRoot);
        Refresh();
    }

    /// <summary>Relative paths such as <c>objects/lift.json</c>, forward slashes, in ordinal order.</summary>
    public IReadOnlyList<string> Paths => _paths;

    /// <summary>A file that fails to load is remembered as failed until <see cref="Refresh"/>: the editor asks every frame.</summary>
    public ObjectAsset2D Load(string relativePath)
    {
        Ensure.ThrowIfNullOrWhiteSpace(relativePath);
        var resolved = WorldFile.ResolveObjectAssetPath(_worldRoot, relativePath);
        if (_loaded.TryGetValue(resolved, out var asset))
        {
            return asset;
        }

        if (_failures.TryGetValue(resolved, out var failure))
        {
            ExceptionDispatchInfo.Throw(failure);
        }

        try
        {
            asset = GameResources.Shared.Resolve(ObjectAsset2D.Load(resolved));
        }
        catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException)
        {
            var error = new InvalidDataException($"Cannot resolve an asset in '{relativePath}': {e.Message}", e);
            _failures[resolved] = error;
            throw error;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or JsonException)
        {
            _failures[resolved] = e;
            throw;
        }

        _loaded.Add(resolved, asset);
        return asset;
    }

    public bool TryLoad(string relativePath, [NotNullWhen(true)] out ObjectAsset2D? asset)
    {
        try
        {
            asset = Load(relativePath);
            return true;
        }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException or JsonException)
        {
            asset = null;
            return false;
        }
    }

    /// <summary>Rescans the folder and forgets failed loads; assets already loaded stay cached.</summary>
    public void Refresh()
    {
        _failures.Clear();
        var folder = Path.Combine(_worldRoot, Folder);
        _paths = Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*.json").Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).Select(f => Folder + "/" + Path.GetFileName(f)).Order(StringComparer.Ordinal)]
            : [];
    }
}
