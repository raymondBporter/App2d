using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Tiles;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Simulation.Spells;

/// <summary>Loose stones are scenery until picked up. Only a released stone becomes a combat collider.</summary>
internal sealed class Telekinesis(Level.Level level, Player.Player player, CollisionSystem2D collision)
{
    private const float Reach = 450f;
    internal const float Radius = 11f;
    internal const float Speed = 1050f;
    private readonly List<CollisionOverlap2D> _contacts = [];
    private static readonly AxisAlignedRectangle2D Shape = AxisAlignedRectangle2D.FromSize(new Vector2f(Radius * 2));
    private readonly List<Vector2f> _homes = [];
    private readonly Dictionary<Vector2f, float> _returnAt = [];
    private ImmutableArray<Vector2f> _available = [];
    private long _version = -1;
    private float _time;
    private Vector2f? _home;
    private Vector2f _position;
    private Vector2f _direction;
    private HeldRockState _preview;
    private bool _aimed;

    public bool IsHolding => _home.HasValue;
    private Vector2f Pivot => player.Position + new Vector2f(0, 6);

    // Sample one column per short stretch, jittered deterministically so revisiting a chunk
    // puts the same stones back on exposed floors, including underground ledges.
    private void RefreshTerrain()
    {
        if (_version == level.StreamingVersion) return;
        _version = level.StreamingVersion;
        _homes.Clear();
        var map = level.TileMap;
        var spacing = Math.Max(3, (int)MathF.Round(230 / map.TileSize));
        foreach (var chunk in level.ActiveChunks)
        {
            var left = chunk.X * map.ChunkSize;
            var bottom = chunk.Y * map.ChunkSize;
            var right = Math.Min(left + map.ChunkSize, map.Width);
            var top = Math.Min(bottom + map.ChunkSize, map.Height - 1);
            for (var x = left; x < right; x++)
            {
                var group = x / spacing;
                var offset = 1 + (int)(unchecked((uint)group * 2654435761u) >> 16) % (spacing - 2);
                if (x % spacing != offset) continue;
                for (var y = bottom; y < top; y++)
                {
                    var floor = map.GetTileKind(x, y);
                    if (!floor.IsSolid() || floor.IsSlope() || floor.IsSpikes() ||
                        map.GetTileKind(x, y + 1) != TileKind2D.Empty) continue;
                    _homes.Add(map.Origin + new Vector2f((x + .5f) * map.TileSize, (y + 1) * map.TileSize + Radius + .5f));
                }
            }
        }
        RefreshAvailable();
    }

    private void RefreshAvailable() =>
        _available = [.. _homes.Where(p => p != _home && !_returnAt.ContainsKey(p))];

    public bool TryGrab(Vector2f aim)
    {
        RefreshTerrain();
        var nearest = Reach * Reach;
        foreach (var point in _available)
        {
            var distance = Vector2f.DistanceSquared(point, Pivot);
            if (distance > nearest || MoveClear(Pivot, point) != point) continue;
            nearest = distance;
            _home = point;
        }
        if (_home is not { } home) return false;
        _position = home;
        _aimed = false;
        Aim(aim);
        RefreshAvailable();
        return true;
    }

    public void Aim(Vector2f aim)
    {
        // Retain the last deliberate direction when the thumb and bumper lift together.
        if (aim.LengthSquared() > .01f)
        {
            _aimed = true;
            _direction = Vector2f.Normalize(aim);
        }
        else if (!_aimed) _direction = new(player.Facing, 0);
    }

    public void Advance(float dt, bool equipped)
    {
        _time += dt;
        if (!equipped) return;
        RefreshTerrain();
        if (_returnAt.Count > 0)
        {
            var changed = false;
            foreach (var (home, due) in _returnAt)
                if (due <= _time) changed |= _returnAt.Remove(home);
            if (changed) RefreshAvailable();
        }
        if (!IsHolding) return;
        var target = MoveClear(Pivot, Pivot + _direction * 66);
        var next = Vector2f.Lerp(_position, target, MathF.Min(1, dt * 21));
        _position = MoveClear(_position, next);
        if (Vector2f.DistanceSquared(_position, Pivot) > Reach * Reach || MoveClear(Pivot, _position) != _position)
        {
            Cancel();
            return;
        }

        _preview = new(_position, _direction * Speed, 12);
        for (var tick = 1; tick <= _preview.ClearTicks; tick++)
        {
            if (!Blocked(_preview.AtTick(tick))) continue;
            _preview = _preview with { ClearTicks = tick - 1 };
            break;
        }
    }

    private bool Blocked(Vector2f point) =>
        collision.Overlap(Shape, Similarity2D.FromTranslation(point), _contacts, Layers.World, includeSensors: false) != 0;

    // Test the entire stone along the tether and its movement so swinging the stick
    // across a corner cannot carry it through a thin floor or wall.
    private Vector2f MoveClear(Vector2f from, Vector2f to)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(Vector2f.Distance(from, to) / Radius));
        var clear = from;
        for (var i = 1; i <= steps; i++)
        {
            var point = i == steps ? to : Vector2f.Lerp(from, to, (float)i / steps);
            if (Blocked(point)) break;
            clear = point;
        }
        return clear;
    }

    public HeldRockState Release()
    {
        if (_home is not { } home) throw new InvalidOperationException("No stone held.");
        _returnAt[home] = _time + 5;
        _home = null;
        return _preview;
    }

    public void Cancel()
    {
        _home = null;
        RefreshAvailable();
    }

    public void Reset()
    {
        _returnAt.Clear();
        _version = -1;
        Cancel();
    }

    public SpellState Capture(SpellState state) => state with
    {
        LooseRocks = state.Equipped.Contains(SpellId.Telekinesis) ? _available : [],
        HeldRock = IsHolding ? _preview : null
    };
}
