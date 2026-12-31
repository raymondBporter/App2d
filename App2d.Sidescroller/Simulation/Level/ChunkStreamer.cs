using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Simulation.Level;

internal sealed class ChunkStreamer(PhysicsWorld2D physics, IChunkedTileMap2D tileMap, CollisionMask worldLayer, CollisionMask collisionMask) : IDisposable
{
    private const int HorizontalChunkRadius = 2;
    private const int VerticalChunkRadius = 1;
    private const float OneWaySurfaceThickness = 8f;

    private readonly PhysicsWorld2D _physics = Ensure.RequireNotNull(physics);
    private readonly IChunkedTileMap2D _tileMap = Ensure.RequireNotNull(tileMap);
    private readonly Dictionary<TileChunk2D, List<RigidBody2D>> _loadedChunks = [];
    private readonly List<TileChunk2D> _unloadBuffer = [];
    private int _loadedColliderCount;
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

    public int ActiveChunkCount => _loadedChunks.Count;
    internal IEnumerable<TileChunk2D> ActiveChunks => _loadedChunks.Keys;
    public int LoadedColliderCount => _loadedColliderCount;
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
        if (_center is { } current)
        {
            var chunkSpan = _tileMap.ChunkSize * _tileMap.TileSize;
            var margin = MathF.Min(chunkSpan * 0.25f, _tileMap.TileSize * 2f);
            var origin = _tileMap.Origin;
            if (focus.X >= origin.X + current.X * chunkSpan - margin &&
                focus.X <= origin.X + (current.X + 1) * chunkSpan + margin &&
                focus.Y >= origin.Y + current.Y * chunkSpan - margin &&
                focus.Y <= origin.Y + (current.Y + 1) * chunkSpan + margin)
            {
                return;
            }
        }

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
        foreach (var chunk in _loadedChunks.Keys)
        {
            if (chunk.X < minimumX || chunk.X > maximumX ||
                chunk.Y < minimumY || chunk.Y > maximumY)
            {
                _unloadBuffer.Add(chunk);
            }
        }
        _unloadBuffer.Sort(static (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));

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
        var bodies = new List<RigidBody2D>();
        foreach (var collision in _tileMap.BuildCollisionRectangles(chunk))
        {
            var isOneWay = collision.Kind.IsOneWay();
            var bounds = isOneWay
                ? Rect2f.Create(new Vector2f(collision.Bounds.Min.X, collision.Bounds.Max.Y - OneWaySurfaceThickness), collision.Bounds.Max)
                : collision.Bounds;

            Shape2D shape = collision.Slope is { } slope ? slope.Shape(bounds.Size) : AxisAlignedRectangle2D.FromSize(bounds.Size);
            var body = _physics.AddBody(shape, Similarity2D.FromTranslation(bounds.Center), BodyMotionType2D.Static);
            body.Restitution = 0f;
            body.CollisionLayer = worldLayer;
            body.CollisionMask = collisionMask;
            var surface = PlatformRules.Attach(_physics).Surface(body);
            surface.Slope = collision.Slope;
            surface.OneWaySurfaceNormal = isOneWay ? Vector2f.UnitY : null;
            surface.IsWallGrippable = collision.Kind.IsGrippable();
            bodies.Add(body);
        }

        _loadedChunks.Add(chunk, bodies);
        _loadedColliderCount += bodies.Count;
        Version++;
    }

    private void Unload(TileChunk2D chunk)
    {
        var bodies = _loadedChunks[chunk];
        foreach (var body in bodies)
        {
            _physics.RemoveBody(body);
        }
        _loadedColliderCount -= bodies.Count;
        _loadedChunks.Remove(chunk);
        Version++;
    }
}
