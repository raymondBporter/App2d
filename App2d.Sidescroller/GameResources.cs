using App2d.Core.Animation;
using App2d.Core.Assets;
using App2d.Core.Audio;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.IO;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Library.Actors.Flyers;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d;

/// <summary>
/// Unified resource catalog for the game: materials (render, physics, gameplay surfaces), character skeletons, parts, meshes
/// and clips, combatants and enemies, weapons, sound cues, and gameplay tuning. Callers ask for definitions by type and name
/// through <see cref="Get{T}"/> regardless of whether a definition currently lives in C# or JSON; having both for the same
/// key throws so neither ever silently shadows the other.
/// </summary>
public sealed class GameResources : IDisposable
{
    /// <summary>The process-wide catalog rooted at the authored static assets directory.</summary>
    public static GameResources Shared { get; } = new(AssetPaths.Current.Authored);

    private readonly ResourceCatalog2D _catalog;

    public GameResources(string root)
    {
        _catalog = new(root);

        // Tier 1: shared atomic resources.
        _catalog.DefineKind<RenderMaterial2D>("materials/render");
        _catalog.DefineKind<PhysicsMaterial2D>("materials/physics");
        _catalog.DefineKind<SurfaceMaterial>("materials/surfaces", validate: surface =>
        {
            Get<PhysicsMaterial2D>(surface.Physics);
            if (surface.FootstepCue is { } step) Get<SoundCue2D>(step);
            if (surface.ImpactCue is { } impact) Get<SoundCue2D>(impact);
        });
        _catalog.DefineKind<IndexedMesh3D>("characters/meshes");
        _catalog.DefineKind<CharacterPart>("characters/parts", readsJson: false);
        _catalog.DefineKind<Skeleton2D>("characters/skeletons", readsJson: false);
        _catalog.DefineKind<SkeletonClip2D>("characters/clips");
        _catalog.DefineKind<SoundCue2D>("audio/cues", validate: static cue =>
        {
            Ensure.ThrowIf(cue.Stems.IsDefaultOrEmpty, "A sound cue needs at least one stem.");
            Ensure.InRange(cue.Volume, 0f, 1f);
            foreach (var stem in cue.Stems) Ensure.NotNullOrWhiteSpace(stem);
        });

        // Tier 2: shared templates, definitions, and gameplay tuning.
        _catalog.DefineKind<Combatant>("characters/combatants", readsJson: false);
        _catalog.DefineKind<EnemyType>("characters/enemies", readsJson: false);
        _catalog.DefineKind<MountType>("characters/mounts", readsJson: false);
        _catalog.DefineKind<ProjectileArt>("projectiles", readsJson: false);
        _catalog.DefineKind<WeaponRules>("weapon-rules", readsJson: false);
        _catalog.DefineKind<WeaponDefinition>("weapons", readsJson: false);
        _catalog.DefineKind<SpellTuning>("gameplay");
        _catalog.DefineKind<Traversal>("gameplay");

        _catalog.RequireFile<SpellTuning>("player-spells");
        // Honor an authored blade finish before EquipmentArt supplies its built-in paint.
        if (File.Exists(Path.Combine(Root, "materials/render/falchion/blade.json")))
            _catalog.RequireFile<RenderMaterial2D>("falchion/blade");
        Equipment = new(_catalog, WeaponCatalog.PartContacts);
        RegisterBuiltIns();
    }

    public string Root => _catalog.Root;

    internal EquipmentArt Equipment { get; }

    internal void Register<T>(string name, Func<T> create, string source) where T : class =>
        _catalog.Register(name, create, source);

    public bool IsRegistered<T>(string name) where T : class => _catalog.IsRegistered<T>(name);

    public T Get<T>(string name) where T : class => _catalog.Get<T>(name);

    public object Load(string key) => _catalog.Load(key);

    public void DiscoverFiles() => _catalog.DiscoverFiles();

    /// <summary>Validates the catalog and its audio references against this host's sound-effects directory.</summary>
    public void ValidateAll(string? soundEffectsRoot = null)
    {
        var sounds = soundEffectsRoot ?? Path.Combine(Root, "audio", "sfx");
        _catalog.ValidateAll(asset =>
        {
            if (asset is not SoundCue2D cue) return;
            foreach (var stem in cue.Stems)
            {
                var path = FilePaths.ResolveUnderRoot(sounds, stem + ".wav");
                if (!File.Exists(path)) throw new FileNotFoundException($"Sound stem '{stem}' was not found at '{path}'.", path);
            }
        });
    }

    public IReadOnlyList<ResourceInfo2D> Snapshot() => _catalog.Snapshot();

    /// <summary>Resolves any catalog material keys referenced by a world object's shapes, physics body, or gameplay surface.</summary>
    public ObjectAsset2D Resolve(ObjectAsset2D asset)
    {
        Ensure.NotNull(asset);
        var shapesChanged = asset.Shapes.Any(s => s.CatalogMaterial is null && s.MaterialKey is not null);
        var shapes = shapesChanged
            ? [.. asset.Shapes.Select(s => s.CatalogMaterial is null && s.MaterialKey is { } key
                ? s with { CatalogMaterial = Get<RenderMaterial2D>(key), InlineMaterial = null } : s)]
            : asset.Shapes;

        var surface = asset.Surface;
        if (surface is { Material: null, MaterialKey: { } surfaceKey })
            surface = surface with { Material = Get<SurfaceMaterial>(surfaceKey) };
        var physics = asset.Physics;
        if (physics is { CatalogMaterial: null })
        {
            if (physics.MaterialKey is { } physicsKey)
                physics = physics with { CatalogMaterial = Get<PhysicsMaterial2D>(physicsKey), InlineMaterial = null };
            else if (physics.InlineMaterial is null && surface?.Material is { } surfaceMaterial)
                physics = physics with { CatalogMaterial = Get<PhysicsMaterial2D>(surfaceMaterial.Physics) };
        }

        return shapesChanged || !ReferenceEquals(physics, asset.Physics) || !ReferenceEquals(surface, asset.Surface)
            ? asset with { Shapes = shapes, Physics = physics, Surface = surface }
            : asset;
    }

    internal ObjectPlacement2D ResolvePlacement(ObjectPlacement2D placement)
    {
        placement.Validate();
        var asset = Resolve(placement.Asset);
        return ReferenceEquals(asset, placement.Asset) ? placement : placement with { Asset = asset };
    }

    private void RegisterBuiltIns()
    {
        // Physics material presets.
        const string physicsSource = nameof(PhysicsMaterial2D);
        Register("stone", static () => PhysicsMaterial2D.Stone, physicsSource);
        Register("wood", static () => PhysicsMaterial2D.Wood, physicsSource);
        Register("metal", static () => PhysicsMaterial2D.Metal, physicsSource);
        Register("ice", static () => PhysicsMaterial2D.Ice, physicsSource);
        Register("rubber", static () => PhysicsMaterial2D.Rubber, physicsSource);
        Register("platform", static () => PhysicsMaterial2D.Platform, physicsSource);

        // Gameplay surface materials.
        SurfaceMaterials.RegisterDefaults(this);

        // Built-in C# rigs reused across character archetypes.
        Register("person", static () => PersonSkeleton.Skeleton, nameof(PersonSkeleton));
        Register("quadruped", static () => QuadrupedSkeleton.Skeleton, nameof(QuadrupedSkeleton));
        Register("bull", static () => QuadrupedSkeleton.Bull, nameof(QuadrupedSkeleton));
        Register("bear", static () => QuadrupedSkeleton.Bear, nameof(QuadrupedSkeleton));
        Register("wolf", static () => QuadrupedSkeleton.Wolf, nameof(QuadrupedSkeleton));
        Register("snake", static () => SnakeSkeleton.Skeleton, nameof(SnakeSkeleton));
        Register("hawk", static () => HawkSkeleton.Skeleton, nameof(HawkSkeleton));
        Register("dragon", static () => DragonSkeleton.Skeleton, nameof(DragonSkeleton));
        Register("centaur", static () => Centaur.Skeleton, nameof(Centaur));

        // Clips, weapons, and cast.
        Register("humanoid/ready-idle", static () => HumanoidClips.ReadyIdle, nameof(HumanoidClips));
        ProjectileArt.Register(this);
        WeaponCatalog.Register(this);
        Roster.RegisterCharacters(this);

        // Audio cues and gameplay tuning.
        SoundEffectCues.Register(this);
        Register("player-tuning", static () => new Traversal(), nameof(Traversal));
    }

    public void Dispose() => _catalog.Dispose();
}
