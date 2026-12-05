using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Simulation.Level;

internal sealed class ChunkStreamer(PhysicsWorld2D physics, IChunkedTileMap2D tileMap, CollisionMask worldLayer, CollisionMask collisionMask) : IDisposable
{
    private const int HorizontalChunkRadius = 2;
    private const int VerticalChunkRadius = 1;
    private const float OneWaySurfaceThickness = 8f;

    private readonly PhysicsWorld2D _physics = Ensure.RequireNotNull(physics);
    private readonly IChunkedTileMap2D _tileMap = Ensure.RequireNotNull(tileMap);
    private readonly Dictionary<TileChunk2D, List<ChunkCollider>> _loadedChunks = [];
    private readonly List<SpatialObject2D> _platforms = [];
    private readonly List<TileChunk2D> _unloadBuffer = [];
    /// <summary>The chunk the loaded set was last built around.</summary>
    private TileChunk2D? _center;

    /// <summary>Changes whenever the set of loaded chunks or any chunk's tiles change.</summary>
    public long Version { get; private set; }
    public void Dispose()
    {
        foreach (var chunk in _loadedChunks.Keys.ToArray())
        {
            Unload(chunk);
        }
    }

    public IReadOnlyList<SpatialObject2D> Platforms => _platforms;
    public int ActiveChunkCount => _loadedChunks.Count;
    public int LoadedColliderCount => _platforms.Count;
    public static int MaximumActiveChunkCount => (HorizontalChunkRadius * 2 + 1) * (VerticalChunkRadius * 2 + 1);

    public bool IsChunkActive(TileChunk2D chunk) => _loadedChunks.ContainsKey(chunk);

    /// <summary>
    /// Rebuilds a chunk whose tiles changed. Does nothing when the chunk is not loaded -
    /// loading it later reads the current map anyway.
    /// </summary>
    public void Invalidate(TileChunk2D chunk)
    {
        if (!_loadedChunks.ContainsKey(chunk))
        {
            return;
        }

        Unload(chunk);
        Load(chunk);
    }

    public void Update(Vector2f focus)
    {
        Ensure.Finite(focus);
        var center = _tileMap.WorldToChunk(focus);
        if (center == _center)
        {
            return;
        }

        _center = center;
        var minimumX = Math.Max(0, center.X - HorizontalChunkRadius);
        var maximumX = Math.Min(_tileMap.ChunkColumns - 1, center.X + HorizontalChunkRadius);
        var minimumY = Math.Max(0, center.Y - VerticalChunkRadius);
        var maximumY = Math.Min(_tileMap.ChunkRows - 1, center.Y + VerticalChunkRadius);

        _unloadBuffer.Clear();
        foreach (var chunk in _loadedChunks.Keys.OrderBy(c => c.Y).ThenBy(c => c.X))
        {
            if (chunk.X < minimumX || chunk.X > maximumX ||
                chunk.Y < minimumY || chunk.Y > maximumY)
            {
                _unloadBuffer.Add(chunk);
            }
        }

        foreach (var chunk in _unloadBuffer)
        {
            Unload(chunk);
        }

        for (var y = minimumY; y <= maximumY; y++)
        {
            for (var x = minimumX; x <= maximumX; x++)
            {
                var chunk = new TileChunk2D(x, y);
                if (!_loadedChunks.ContainsKey(chunk))
                {
                    Load(chunk);
                }
            }
        }
    }

    private void Load(TileChunk2D chunk)
    {
        var colliders = new List<ChunkCollider>();
        foreach (var collision in _tileMap.BuildCollisionRectangles(chunk))
        {
            var isOneWay = collision.Kind.IsOneWay();
            var bounds = isOneWay
                ? Rect2f.Builder.Create(new Vector2f(collision.Bounds.Min.X, collision.Bounds.Max.Y - OneWaySurfaceThickness), collision.Bounds.Max)
                : collision.Bounds;
            var platform = new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(bounds.Size))
            {
                Position = bounds.Center
            };
            _platforms.Add(platform);

            var body = _physics.AddBody(platform, BodyMotionType2D.Static);
            body.Restitution = 0f;
            body.CollisionLayer = worldLayer;
            body.CollisionMask = collisionMask;
            var surface = PlatformRules.Attach(_physics).Surface(body);
            surface.OneWaySurfaceNormal = isOneWay ? Vector2f.UnitY : null;
            surface.IsWallGrippable = collision.Kind.IsGrippable();
            colliders.Add(new ChunkCollider(platform, body));
        }

        _loadedChunks.Add(chunk, colliders);
        Version++;
    }

    private void Unload(TileChunk2D chunk)
    {
        foreach (var collider in _loadedChunks[chunk])
        {
            _physics.RemoveBody(collider.Body);
            _platforms.Remove(collider.Platform);
        }
        _loadedChunks.Remove(chunk);
        Version++;
    }

    private readonly record struct ChunkCollider(SpatialObject2D Platform, RigidBody2D Body);
}
