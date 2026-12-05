using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Simulation.Level;

/// <summary>
/// A level in play: its terrain, loaded into physics around whoever it follows, and what stands in it: moving objects, save
/// points, the goal, giant trees, grass and enemies. Objects and enemies play only while the terrain chunk under them is
/// loaded.
/// </summary>
public sealed partial class Level : IDisposable
{
    private readonly float _tileSize;
    private readonly Traversal _traversal;
    private readonly PhysicsWorld2D _physics;
    private readonly EntityIdAllocator2D _ids;
    private readonly ChunkStreamer _streamer;
    private readonly IReadOnlyList<LevelThing> _things;
    private IReadOnlyList<ObjectPlacement2D> _objectPlacements;
    private readonly List<LevelObject> _objects = [];
    private readonly List<SavePoint> _savePoints = [];
    private readonly List<Enemy> _guardians = [];
    private readonly Rect2f? _goalBounds;
    private readonly DirtyChunkTracker2D _dirtyChunks = new();
    private Combatants? _combatants;
    private long _revision;
    private bool _disposed;

    public Level(Traversal traversal,
        IChunkedTileMap2D tileMap,
        PhysicsWorld2D physics, EntityIdAllocator2D ids,
        IReadOnlyList<LevelThing>? things = null,
        IEnumerable<Zone>? zones = null,
        IEnumerable<GiantTree>? giantTrees = null,
        IReadOnlyList<ObjectPlacement2D>? objects = null)
    {
        _traversal = Ensure.RequireNotNull(traversal);
        TileMap = Ensure.RequireNotNull(tileMap);
        _physics = Ensure.RequireNotNull(physics);
        _ids = Ensure.RequireNotNull(ids);
        _tileSize = traversal.TileSize;
        Ensure.Positive(_tileSize);
        Ensure.Equal(tileMap.TileSize, _tileSize);
        _things = things ?? [];
        _objectPlacements = ValidatePlacements(objects ?? []);
        Zones = zones is null ? [] : [.. zones];
        GiantTrees = giantTrees is null ? [] : ValidateTrees(giantTrees);

        // Only an editable map can change under us. A read-only map never raises the event.
        if (tileMap is IChangingTileMap2D editable)
        {
            editable.ChunkChanged += OnMapChanged;
        }

        if (_things.FirstOrDefault(thing => thing.Enabled && thing.Kind == ThingKind.PlayerSpawn) is { } spawn)
        {
            SpawnPoint = spawn.Position;
        }
        else
        {
            // A level with nothing placed in it must still start, so it can be opened in the editor: stand the player on the
            // ground near its left edge.
            var column = Math.Min(4, TileMap.Width - 1);
            SpawnPoint = new Vector2f(TileMap.Origin.X + (column + 0.5f) * _tileSize,
                TileMap.Origin.Y + TileGroundHeights2D.AtColumn(TileMap, column) * _tileSize + traversal.PlayerColliderSize.Y / 2f + traversal.GroundProbeDistance);
        }

        GoalThing = _things.FirstOrDefault(thing => thing.Enabled && thing.Kind == ThingKind.Goal);
        if (GoalThing is { } goal)
        {
            _goalBounds = Rect2f.Builder.Create(goal.Position + new Vector2f(-_tileSize, -_tileSize), goal.Position + new Vector2f(_tileSize, _tileSize * 4f));
        }

        _streamer = new ChunkStreamer(physics, TileMap, Layers.World, CollisionMask.All);
        UpdateStreaming(SpawnPoint);
        CreateObjects();
        CreateGiantTreeBranches();
        foreach (var thing in _things)
        {
            if (thing.Enabled && thing.Kind == ThingKind.SavePoint)
            {
                _savePoints.Add(new SavePoint(thing, traversal.PlayerColliderSize.Y / 2f + traversal.GroundProbeDistance));
            }
        }
    }

    public IChunkedTileMap2D TileMap { get; }
    public ImmutableArray<Zone> Zones { get; }
    public Vector2f SpawnPoint { get; }
    public LevelThing? GoalThing { get; }
    /// <summary>The goal's X, or positive infinity when the level has none.</summary>
    public float GoalX => GoalThing?.Position.X ?? float.PositiveInfinity;
    /// <summary>The enemies that must all fall before the goal opens.</summary>
    public IReadOnlyList<Enemy> GoalGuardians => _guardians;
    public bool IsGoalUnlocked => !_guardians.Exists(enemy => enemy.IsAlive);
    /// <summary>The living guardian nearest a position, or null. The HUD asks every frame, so it is found without a query that would allocate.</summary>
    public Enemy? NearestLivingGuardian(Vector2f position)
    {
        Enemy? nearest = null;
        var least = float.PositiveInfinity;
        foreach (var enemy in _guardians)
        {
            if (!enemy.IsAlive) continue;
            var distance = Vector2f.DistanceSquared(enemy.WorldObject.Position, position);
            if (nearest is null || distance < least)
            {
                nearest = enemy;
                least = distance;
            }
        }
        return nearest;
    }
    public IReadOnlyList<LevelObject> Objects => _objects;
    public IReadOnlyList<SavePoint> SavePoints => _savePoints;
    public Enemies.Enemies Enemies { get; } = new();
    /// <summary>Goes up whenever what is placed in the level changes: its terrain, objects or trees.</summary>
    public long Revision => _revision;
    public int ActiveChunkCount => _streamer.ActiveChunkCount;
    public int LoadedColliderCount => _streamer.LoadedColliderCount;
    public static int MaximumActiveChunkCount => ChunkStreamer.MaximumActiveChunkCount;

    public bool CanReachGoal(Rect2f playerBounds) => IsGoalUnlocked && _goalBounds is { } goal && goal.Intersects(playerBounds);

    public LevelThing? FindSavePoint(long thingId) =>
        _things.FirstOrDefault(thing => thing.Enabled && thing.Kind == ThingKind.SavePoint && thing.ThingId == thingId);

    /// <summary>Whether the bounds touch a spike tile, and the X of the middle of the tile they touch.</summary>
    public bool TryGetSpikeSource(Rect2f actorBounds, out float sourceX)
    {
        if (!actorBounds.IsFinite)
        {
            Ensure.ThrowOutOfRange(actorBounds, "Bounds must be finite.");
        }

        var horizontalInset = _tileSize * 0.1f;
        foreach (var cell in TileMap.GridGeometry.GetCellRange(actorBounds, TileMap.GridSize))
        {
            if (!TileMap.GetTileKind(cell.X, cell.Y).IsSpikes())
            {
                continue;
            }

            var tileMin = TileMap.GridGeometry.GetCellBounds(cell).Min;
            var spikeBounds = Rect2f.Builder.Create(tileMin + new Vector2f(horizontalInset, 0f), tileMin + new Vector2f(_tileSize - horizontalInset, _tileSize * 0.9f));
            if (actorBounds.Intersects(spikeBounds))
            {
                sourceX = tileMin.X + _tileSize / 2f;
                return true;
            }
        }

        sourceX = 0f;
        return false;
    }

    /// <summary>Places the level's enemies. Called once, after the player exists, so the player's body comes first in the physics world.</summary>
    public void SpawnEnemies(Combat.Combat combat, ImmutableArray<long> goalGuardianThingIds = default)
    {
        Ensure.ThrowIf(_combatants is not null, "The level's enemies have already been placed.");
        _combatants = combat.Combatants;
        foreach (var thing in _things)
        {
            if (!thing.Enabled || thing.Enemy is not { } type)
            {
                continue;
            }

            var enemy = new Enemy(_ids.Allocate(), type, _physics, thing.Position, Layers.World);
            combat.Combatants.Register(enemy);
            Enemies.Register(enemy, TileMap.WorldToChunk(enemy.WorldObject.Position));
            if (!goalGuardianThingIds.IsDefaultOrEmpty && goalGuardianThingIds.Contains(thing.ThingId))
            {
                _guardians.Add(enemy);
            }
        }

        if (!goalGuardianThingIds.IsDefaultOrEmpty && _guardians.Count != goalGuardianThingIds.Length)
        {
            throw new InvalidDataException("Each goal guardian must name an enabled enemy placement.");
        }

        Enemies.UpdateStreaming(_streamer.IsChunkActive);
        UpdateObjectStreaming();
        _revision++;
    }

    /// <summary>The save point the player just walked into, if any.</summary>
    public LevelThing? UpdateSavePoints(float deltaSeconds, Rect2f playerBounds)
    {
        Ensure.NonNegative(deltaSeconds);
        foreach (var savePoint in _savePoints)
        {
            if (savePoint.Update(deltaSeconds, playerBounds))
            {
                return savePoint.Spec;
            }
        }

        return null;
    }

    public void SetActiveSavePoint(long? thingId)
    {
        foreach (var savePoint in _savePoints)
        {
            savePoint.SetActive(savePoint.Spec.ThingId == thingId);
        }
    }

    public void UpdateWorldMotion(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        foreach (var item in _objects)
        {
            item.Update(deltaSeconds);
        }
    }

    /// <summary>Replaces every placed object.</summary>
    public void ReloadObjects(IReadOnlyList<ObjectPlacement2D> placements)
    {
        Ensure.ThrowIfNull(placements);
        ValidatePlacements(placements);
        _revision++;
        foreach (var item in _objects)
        {
            item.Dispose();
        }

        _objects.Clear();
        _objectPlacements = placements;
        CreateObjects();
    }

    private static IReadOnlyList<ObjectPlacement2D> ValidatePlacements(IReadOnlyList<ObjectPlacement2D> placements)
    {
        foreach (var placement in placements)
        {
            placement.Validate();
        }

        Ensure.ThrowIf(placements.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count() != placements.Count, "Object placements need unique IDs.", nameof(placements));
        return placements;
    }

    private void CreateObjects()
    {
        foreach (var placement in _objectPlacements)
        {
            _objects.Add(new(_ids.Allocate(), placement, _physics, Layers.World, CollisionMask.All));
        }

        UpdateObjectStreaming();
    }

    private void UpdateObjectStreaming()
    {
        foreach (var item in _objects)
        {
            item.SetSimulationEnabled(_streamer.IsChunkActive(TileMap.WorldToChunk(item.WorldObject.Position)));
        }
    }

    /// <summary>Loads the terrain around a point and unloads what is far from it, with the objects and enemies standing on it.</summary>
    public void UpdateStreaming(Vector2f focus)
    {
        Ensure.Finite(focus);
        var previousVersion = _streamer.Version;
        _streamer.Update(focus);
        if (_streamer.Version != previousVersion)
        {
            // Grass and enemies stay where they are, so they only change when the loaded terrain does. Objects move.
            ForgetUnloadedGrass();
            Enemies.UpdateStreaming(_streamer.IsChunkActive);
        }

        UpdateObjectStreaming();
    }

    /// <summary>Rebuilds the physics of every loaded chunk whose tiles were edited since the last call.</summary>
    public void FlushDirtyChunks()
    {
        if (!_dirtyChunks.IsEmpty)
        {
            _dirtyChunks.Flush(_streamer.Invalidate);
        }
    }

    private void OnMapChanged(TileChunk2D chunk)
    {
        _revision++;
        _dirtyChunks.Mark(chunk);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (TileMap is IChangingTileMap2D editable)
        {
            editable.ChunkChanged -= OnMapChanged;
        }

        RemoveGiantTreeBranches();
        foreach (var item in _objects)
        {
            item.Dispose();
        }

        _objects.Clear();
        _streamer.Dispose();
        foreach (var enemy in Enemies.All)
        {
            _physics.RemoveBody(enemy.Body);
            _combatants?.Unregister(enemy.Id);
        }
    }
}
