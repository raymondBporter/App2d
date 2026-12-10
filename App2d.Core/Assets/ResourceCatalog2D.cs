using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Validation;
using System.Text.Json;

namespace App2d.Core.Assets;

/// <summary>
/// Thread-safe typed resource lookup over <see cref="ResourceManager2D"/>, mapping each resource type to a subfolder under
/// <see cref="Root"/>. Definitions may come from C# factories or JSON files; having both for the same key is rejected as a
/// name clash so neither source ever silently shadows the other.
/// </summary>
public sealed class ResourceCatalog2D(string root) : IDisposable
{
    private sealed record Kind(string Folder, bool ReadsJson, Action<object>? Validate, Action<string, string> RegisterDiskFile)
    {
        public Dictionary<string, object> Resolved { get; } = [with(StringComparer.Ordinal)];
    }

    private sealed class Slot(Func<object> loader, Action markLoaded)
    {
        public Func<object> Loader { get; } = loader;
        public Action MarkLoaded { get; } = markLoaded;
        public Lock Gate { get; } = new();
        public object? Value;
        public int LoadingThreadId;
    }

    private readonly ResourceManager2D _resources = new();
    private readonly Dictionary<Type, Kind> _kinds = [];
    private readonly Dictionary<string, Slot> _slots = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _codeSources = [with(StringComparer.Ordinal)];
    private readonly Lock _gate = new();
    private bool _disposed;

    public string Root { get; } = Path.GetFullPath(Ensure.RequireNotNullOrWhiteSpace(root));

    public void DefineKind<T>(string folder, bool readsJson = true, Action<T>? validate = null) where T : class
    {
        Ensure.ThrowIfNullOrWhiteSpace(folder);
        var trimmed = folder.Trim('/');
        Action<object>? check = validate is null ? null : value => validate((T)value);
        void RegisterDiskFile(string key, string fullPath) => AddJsonSlot<T>(key, fullPath, check);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_kinds.TryAdd(typeof(T), new(trimmed, readsJson, check, RegisterDiskFile)))
                throw new ArgumentException($"Resource kind '{typeof(T).Name}' is already defined.", nameof(T));
        }
    }

    public void Register<T>(string name, Func<T> create, string source) where T : class
    {
        ArgumentNullException.ThrowIfNull(create);
        Ensure.ThrowIfNullOrWhiteSpace(source);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var (key, _) = KeyFor(typeof(T), name);
            Slot? slot = null;
            slot = new Slot(
                () => create() ?? throw new InvalidOperationException($"Resource '{key}' loader returned null."),
                () => _resources.Load<T>(key));
            _resources.Register<T>(key, () => (T)slot!.Value!, source);
            _slots.Add(key, slot);
            _codeSources[key] = source;
        }
    }

    public bool IsRegistered<T>(string name) where T : class
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var (key, _) = KeyFor(typeof(T), name);
            return _resources.IsRegistered(key);
        }
    }

    public T Get<T>(string name) where T : class
    {
        Slot slot;
        string key;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (name is not null && _kinds.TryGetValue(typeof(T), out var fastKind) && fastKind.Resolved.TryGetValue(name, out var fastValue))
            {
                return (T)fastValue;
            }
            (key, var kind) = KeyFor(typeof(T), name!);
            var jsonPath = kind.ReadsJson ? FilePaths.ResolveUnderRoot(Root, key + ".json") : null;
            if (_codeSources.TryGetValue(key, out var codeSource) && jsonPath is not null && File.Exists(jsonPath))
            {
                throw new InvalidOperationException(
                    $"Resource '{key}' is defined in both C# ({codeSource}) and '{jsonPath}'.");
            }

            if (!_slots.TryGetValue(key, out slot!))
            {
                if (jsonPath is null)
                    throw new KeyNotFoundException($"Resource '{key}' has no registered C# definition.");
                slot = AddJsonSlot<T>(key, jsonPath, kind.Validate);
            }
        }

        var resolved = RequireType<T>(key, ResolveSlot(key, slot));
        lock (_gate)
        {
            if (!_disposed && _kinds.TryGetValue(typeof(T), out var cacheKind))
            {
                cacheKind.Resolved[name!] = resolved;
            }
        }
        return resolved;
    }

    /// <summary>Loads or returns a registered resource by its full catalog key (such as <c>materials/render/armor/steel</c>).</summary>
    public object Load(string key)
    {
        Ensure.ThrowIfNullOrWhiteSpace(key);
        Slot slot;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_slots.TryGetValue(key, out slot!))
                throw new KeyNotFoundException($"Resource '{key}' is not registered.");
            if (_codeSources.TryGetValue(key, out var codeSource))
            {
                var jsonPath = FilePaths.ResolveUnderRoot(Root, key + ".json");
                if (File.Exists(jsonPath))
                {
                    throw new InvalidOperationException(
                        $"Resource '{key}' is defined in both C# ({codeSource}) and '{jsonPath}'.");
                }
            }
        }

        return ResolveSlot(key, slot);
    }

    /// <summary>Registers lazy entries for any JSON files under single-kind folders so tools can browse unloaded disk assets.</summary>
    public void DiscoverFiles()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            foreach (var group in _kinds.Values.Where(k => k.ReadsJson).GroupBy(k => k.Folder, StringComparer.Ordinal))
            {
                if (group.Count() != 1) continue;
                var kind = group.Single();
                var directory = FilePaths.ResolveUnderRoot(Root, kind.Folder);
                if (!Directory.Exists(directory)) continue;
                foreach (var file in Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories))
                {
                    var relative = Path.GetRelativePath(directory, file).Replace('\\', '/');
                    if (!relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                    var name = relative[..^".json".Length].ToLowerInvariant();
                    var key = $"{kind.Folder}/{name}";
                    if (_slots.ContainsKey(key)) continue;
                    kind.RegisterDiskFile(key, Path.GetFullPath(file));
                }
            }
        }
    }

    public IReadOnlyList<ResourceInfo2D> Snapshot()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _resources.Snapshot();
        }
    }

    private Slot AddJsonSlot<T>(string key, string jsonPath, Action<object>? validate) where T : class
    {
        Slot? slot = null;
        slot = new Slot(() => ReadJson<T>(key, jsonPath, validate), () => _resources.Load<T>(key));
        _resources.Register<T>(key, () => (T)slot!.Value!, source: jsonPath);
        _slots.Add(key, slot);
        return slot;
    }

    private object ResolveSlot(string key, Slot slot)
    {
        if (Volatile.Read(ref slot.Value) is { } ready)
        {
            return ready;
        }

        lock (slot.Gate)
        {
            if (slot.Value is { } loaded)
            {
                return loaded;
            }

            var threadId = Environment.CurrentManagedThreadId;
            if (slot.LoadingThreadId == threadId)
            {
                throw new InvalidOperationException($"Resource '{key}' is already loading.");
            }

            slot.LoadingThreadId = threadId;
            try
            {
                var created = slot.Loader();
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    Volatile.Write(ref slot.Value, created);
                    slot.MarkLoaded();
                }
                return created;
            }
            finally
            {
                slot.LoadingThreadId = 0;
            }
        }
    }

    private static T RequireType<T>(string key, object value) where T : class =>
        value as T ?? throw new InvalidOperationException($"Resource '{key}' is {value.GetType().Name}, not {typeof(T).Name}.");

    private (string Key, Kind Kind) KeyFor(Type type, string name)
    {
        ValidateName(name);
        if (!_kinds.TryGetValue(type, out var kind))
            throw new NotSupportedException($"Unknown resource type '{type.Name}'.");
        return ($"{kind.Folder}/{name.ToLowerInvariant()}", kind);
    }

    private static void ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        foreach (var segment in name.Split('/'))
        {
            if (segment.Length == 0 || segment.EndsWith('.') || segment.EndsWith(' ') ||
                segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || segment.Contains('\\'))
            {
                throw new ArgumentException($"Invalid resource name '{name}'.", nameof(name));
            }
        }
    }

    private static T ReadJson<T>(string key, string path, Action<object>? validate) where T : class
    {
        try
        {
            using var file = File.OpenRead(path);
            var asset = JsonSerializer.Deserialize<T>(file, JsonProfiles.Objects) ?? throw new JsonException("Empty definition.");
            if (asset is IValidatable validatable) validatable.Validate();
            validate?.Invoke(asset);
            return asset;
        }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new FileNotFoundException($"Resource '{key}' was not found at '{path}'.", path, error);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException or FormatException)
        {
            throw new InvalidDataException($"Invalid resource '{key}' at '{path}': {error.Message}", error);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var kind in _kinds.Values) kind.Resolved.Clear();
            _slots.Clear();
            _resources.Dispose();
        }
    }
}
