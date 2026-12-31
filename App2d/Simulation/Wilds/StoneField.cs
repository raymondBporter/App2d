using App2d.Core.Library.Materials;
using App2d.Core.Tiles;

namespace App2d.Simulation.Wilds;

/// <summary>A loose rock, simulated as a disk. Mass is proportional to its area.</summary>
public sealed class Stone
{
    internal Stone(Vector2f center, float radius, int number)
    {
        Center = Home = center;
        Radius = radius;
        Angle = number * 2.4f;
        Array.Fill(Track, center);
    }

    public MaterialProfile Profile => MaterialProfiles.Get(Material.Stone).Scaled(Radius * Radius / 400f);
    public Vector2f Center { get; internal set; }
    public Vector2f Velocity { get; internal set; }
    public float Radius { get; internal set; }
    public bool Held { get; internal set; }
    public float HitCooldown { get; internal set; }
    public bool CanHit => !Held && HitCooldown <= 0 && Velocity.LengthSquared() >= 190 * 190;
    internal Vector2f Home { get; }
    internal float Angle, Spin, KickDelay, Flash, Flux;
    internal readonly Vector2f[] Track = new Vector2f[10];
}

internal readonly record struct StoneStrike(Vector2f Point, Vector2f Normal, float Speed, float Time, bool Magnetic);

/// <summary>
/// Short-range telekinesis. Only the caught stone is tethered. Its neighbours can roll toward it
/// and take the impulse of a bank shot. All contacts and previews use the same Y-up tile space.
/// </summary>
public sealed class StoneField(World world)
{
    public const float GrabRange = 450;
    private readonly List<Stone> _stones = [];
    private readonly IChunkedTileMap2D _map = world.Level.TileMap;
    private readonly Stone _ghost = new(default, 1, 0);
    private readonly StoneStrike[] _strikes = new StoneStrike[24];
    private int _next;
    private float _aim, _wind;
    private bool _seeking;
    public IReadOnlyList<Stone> Stones => _stones;
    public Stone? Carrying { get; private set; }
    public float Charge { get; private set; }
    public event Action<Stone, Vector2f, float>? Impact;
    internal float Clock { get; private set; }
    internal Vector2f Hand => world.Player.Position + new Vector2f(world.Player.Facing * 20, 5);
    internal ReadOnlySpan<StoneStrike> Strikes => _strikes;
    internal bool Seeking => _seeking;
    internal Stone? Reachable { get; private set; }

    public void Add(Vector2f center, float radius)
    {
        if (!(radius > 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        _stones.Add(new Stone(center, radius, _stones.Count));
    }

    // Keep at most two waves, protecting the stone currently in the player's hands.
    private readonly List<Stone> _fallen = [];

    internal void Rain(Vector2f origin, float facing)
    {
        for (int i = 0; i < 5; ++i)
        {
            var center = origin + new Vector2f(facing * (95 + i * 29), 224 + (i * 3 % 5) * 65);
            int column = (int)MathF.Floor((center.X - _map.Origin.X) / _map.TileSize);
            int row = (int)MathF.Floor((center.Y - _map.Origin.Y) / _map.TileSize);
            if (column < 1 || column >= _map.Width - 1 || row < 1 || row >= _map.Height - 1) continue;
            bool clear = true;
            for (int x = column - 1; x <= column + 1; ++x)
                for (int y = row - 1; y <= row + 1; ++y)
                    if (_map.IsSolid(x, y)) clear = false;
            if (!clear) continue;
            if (_fallen.Count == 10)
            {
                var oldest = _fallen.First(s => !s.Held);
                _fallen.Remove(oldest);
                _stones.Remove(oldest);
            }
            Add(center, 15 + i * 3);
            var rock = _stones[^1];
            rock.Velocity = new(facing * (i - 2) * 55, -207);
            rock.Flux = .54f;
            _fallen.Add(rock);
        }
    }

    /// <summary>Velocity imparted by a passing animal or a blast. One shove per crossing.</summary>
    public void Kick(Vector2f position, float radius, Vector2f velocity)
    {
        foreach (var stone in _stones)
        {
            var reach = radius + stone.Radius;
            if (stone.Held || stone.KickDelay > 0 || Vector2f.DistanceSquared(stone.Center, position) > reach * reach) continue;
            stone.KickDelay = .38f;
            stone.Velocity = Limit(velocity + stone.Velocity * .32f, 1560);
            stone.Spin = -stone.Velocity.X * .6f / stone.Radius;
            var normal = Unit(stone.Velocity);
            Strike(stone, normal, MathF.Max(0, normal.Dot(velocity)));
        }
    }

    public void HitActor(Stone stone, Vector2f actorCenter)
    {
        if (!stone.CanHit) return;
        var normal = Unit(stone.Center - actorCenter);
        var speed = stone.Velocity.Length();
        if (stone.Velocity.Dot(normal) > -.1f * speed) normal = -Unit(stone.Velocity);
        stone.Velocity = Vector2f.Reflect(stone.Velocity, normal) * .55f + new Vector2f(0, 145);
        stone.HitCooldown = .20f;
        stone.Spin *= -.6f;
        Strike(stone, normal, speed);
    }

    public void Step(float dt, bool held, float aimY, float wind)
    {
        if (dt <= 0) return;
        Clock += dt;
        _wind = Math.Clamp(wind, -1, 1);
        var player = world.Player;
        // Release keeps the last vertical input even when both keys come up together.
        if (held || aimY != 0) _aim = Math.Clamp(aimY, -1, 1);
        _seeking = held && player.IsAlive;
        if (Carrying is { } caught && (!_seeking || Vector2f.DistanceSquared(caught.Center, Hand) > 540 * 540))
        {
            caught.Held = false;
            if (player.IsAlive && !held)
            {
                caught.Velocity = ThrowVelocity(caught);
                caught.Spin = -player.Facing * (9 + Charge * 12);
                caught.Flux = .62f + Charge * .52f;
                caught.HitCooldown = 0;
                caught.KickDelay = .13f;
                Pulse(caught.Center, -Unit(caught.Velocity), 420 + 590 * Charge, true);
            }
            else caught.Velocity = default;
            Carrying = null;
            Charge = 0;
        }

        Reachable = Carrying is null && player.IsAlive ? FindNearest() : null;
        if (_seeking && Reachable is { } selected)
        {
            Carrying = selected;
            selected.Held = true;
            selected.Velocity *= .16f;
            Pulse(selected.Center - Vector2f.UnitY * selected.Radius, Vector2f.UnitY, 255, true);
        }
        if (Carrying is { } rock)
        {
            var was = Charge;
            Charge = MathF.Min(1, Charge + dt / .78f);
            if (was < 1 && Charge >= 1) Pulse(rock.Center, Vector2f.UnitY, 570, true);
        }

        foreach (var s in _stones)
        {
            s.HitCooldown = MathF.Max(0, s.HitCooldown - dt);
            s.KickDelay = MathF.Max(0, s.KickDelay - dt);
            s.Flash = MathF.Max(0, s.Flash - dt * 8);
            s.Flux = MathF.Max(0, s.Flux - dt);
            Array.Copy(s.Track, 0, s.Track, 1, s.Track.Length - 1);
            s.Track[0] = s.Center;
        }

        // Three sweeps per 60 Hz tick keep even a fully charged throw inside a tile.
        var count = Math.Max(1, (int)MathF.Ceiling(dt * 180f - .0001f));
        var h = dt / count;
        var anchor = Hand + new Vector2f(player.Facing * 47, 30 + 30 * _aim + 4 * MathF.Sin(Clock * 5));
        for (var step = 0; step < count; step++)
        {
            foreach (var s in _stones)
            {
                if (s.Held && s != Carrying) continue;
                if (s.Held)
                {
                    var target = Limit((anchor - s.Center) * 19 + player.Body.LinearVelocity * .65f, 1450);
                    s.Velocity = Vector2f.Lerp(s.Velocity, target, MathF.Min(1, 39 * h));
                    s.Spin = -player.Facing * (1.1f + 3.6f * Charge);
                }
                else
                {
                    if (Carrying is { } center)
                    {
                        var to = center.Center - s.Center;
                        var d = to.Length();
                        if (d is > 1 and < 285) s.Velocity += to / d * (h * Charge * 1830 * (1 - d / 285));
                    }
                    Accelerate(s, h);
                }
                Advance(s, h, false);
                s.Angle += s.Spin * h;
                if (s.Center.Y < _map.WorldBounds.Min.Y - 200)
                {
                    s.Velocity = default;
                    s.Center = s.Home;
                    s.Spin = s.Flux = 0;
                    Array.Fill(s.Track, s.Center);
                }
            }

            for (var i = 0; i < _stones.Count; i++)
                for (var j = i + 1; j < _stones.Count; j++)
                    Collide(_stones[i], _stones[j]);
        }
    }

    internal void SyncRocks(RockFrame[] rocks)
    {
        _fallen.Clear();
        for (int i = 0; i < rocks.Length; i++)
        {
            var r = rocks[i];
            if (_stones.Count == i) Add(new(r.X, r.Y), r.Radius);
            var stone = _stones[i];
            stone.Center = new(r.X, r.Y);
            stone.Velocity = new(r.Vx, r.Vy);
            if (i >= 11) _fallen.Add(stone);
            stone.Radius = r.Radius;
            stone.Angle = r.Angle;
            stone.Held = r.Held;
            stone.Flux = r.Flux;
            Array.Fill(stone.Track, stone.Center);
        }
        if (_stones.Count > rocks.Length) _stones.RemoveRange(rocks.Length, _stones.Count - rocks.Length);
    }

    private Stone? FindNearest()
    {
        Stone? best = null;
        var nearest = GrabRange * GrabRange;
        foreach (var s in _stones)
        {
            if (s.Held) continue;
            var delta = s.Center - Hand;
            var d = delta.LengthSquared();
            if (d > nearest) continue;
            // Do not snatch through a solid wall. Planks allow upward grabs.
            var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(d) / (_map.TileSize * .4f)));
            var blocked = false;
            for (var i = 1; i < steps; i++)
            {
                var cell = (Hand + delta * (i / (float)steps) - _map.Origin) / _map.TileSize;
                var x = (int)MathF.Floor(cell.X);
                var y = (int)MathF.Floor(cell.Y);
                if (x >= 0 && x < _map.Width && y >= 0 && y < _map.Height && _map.IsSolid(x, y))
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked) continue;
            best = s;
            nearest = d;
        }
        return best;
    }

    private Vector2f ThrowVelocity(Stone s)
    {
        var angle = .15f + .63f * _aim;
        var speed = (650 + 540 * Charge) * Math.Clamp(1.14f - .006f * s.Radius, .83f, 1.08f);
        return new Vector2f(world.Player.Facing * MathF.Cos(angle), MathF.Sin(angle)) * speed
            + world.Player.Body.LinearVelocity * new Vector2f(.23f, .08f);
    }

    private void Accelerate(Stone s, float dt)
    {
        var air = 265 * _wind * Math.Clamp(21f / s.Radius, .5f, 1.6f);
        s.Velocity = Limit(s.Velocity + new Vector2f(air, -world.Setup.Traversal.Gravity) * dt, 1630);
    }

    // Query-only throw prediction. Reuse a ghost and the real terrain solver, including the first bank.
    internal int Preview(Span<Vector2f> points)
    {
        if (Carrying is not { } s) return 0;
        var ghost = _ghost;
        ghost.Radius = s.Radius;
        ghost.Center = s.Center;
        ghost.Velocity = ThrowVelocity(s);
        var bounces = 0;
        for (var i = 0; i < points.Length; i++)
        {
            for (var step = 0; step < 7; step++)
            {
                const float h = 1f / 180;
                Accelerate(ghost, h);
                if (Advance(ghost, h, true) && ++bounces > 1) return i;
            }
            points[i] = ghost.Center;
        }
        return points.Length;
    }

    private void Collide(Stone a, Stone b)
    {
        var delta = a.Center - b.Center;
        var sum = a.Radius + b.Radius;
        if (delta.LengthSquared() >= sum * sum) return;
        var normal = Unit(delta);
        var overlap = sum - delta.Length();
        var m1 = a.Profile.Mass;
        var m2 = b.Profile.Mass;
        var share = a.Held ? 0 : b.Held ? 1 : m2 / (m1 + m2);
        a.Center += normal * (share * overlap);
        b.Center -= normal * ((1 - share) * overlap);
        var approach = -(a.Velocity - b.Velocity).Dot(normal);
        if (approach <= 0) return;
        var impulse = normal * ((approach > 90 ? 1.76f : 1) * approach);
        a.Velocity += impulse * share;
        b.Velocity -= impulse * (1 - share);
        if (approach > 185)
        {
            var flux = .68f * MathF.Max(a.Flux, b.Flux);
            a.Flux = MathF.Max(a.Flux, flux);
            b.Flux = MathF.Max(b.Flux, flux);
            b.Flash = 1;
            Strike(a, normal, approach);
        }
    }

    private bool Advance(Stone s, float dt, bool preview)
    {
        var radius = s.Radius;
        var previous = s.Center;
        s.Center += s.Velocity * dt;
        var bounced = false;
        for (var pass = 0; pass < 3; pass++)
        {
            var depth = Contact(s.Center, previous, radius, out var normal);
            if (depth <= 0) break;
            s.Center += normal * depth;
            var incoming = -s.Velocity.Dot(normal);
            if (incoming <= 0) continue;
            var tangent = s.Velocity + incoming * normal;
            var floor = normal.Y > .6f;
            var rebound = s.Held || incoming < 108 ? 0 : (floor ? .51f : .79f);
            if (floor)
            {
                var drag = incoming < 108 ? MathF.Max(0, 1 - 2.6f * dt) : .89f;
                tangent = tangent.LengthSquared() < 36 ? default : tangent * drag;
                s.Spin = -tangent.X / radius;
            }
            else if (rebound > 0) s.Spin *= -.77f;
            s.Velocity = tangent + normal * (rebound * incoming);
            bounced |= rebound > 0;
            if (!preview && !s.Held) Strike(s, normal, incoming);
        }
        return bounced;
    }

    // Deepest circle / tile contact, so the seam between neighbouring floor tiles behaves as a flat plane.
    private float Contact(Vector2f p, Vector2f old, float r, out Vector2f axis)
    {
        axis = Vector2f.Zero;
        var lo = _map.WorldBounds.Min;
        var hi = _map.WorldBounds.Max;
        if (p.X - r < lo.X) { axis = Vector2f.UnitX; return lo.X - p.X + r; }
        if (p.X + r > hi.X) { axis = -Vector2f.UnitX; return p.X + r - hi.X; }
        var size = _map.TileSize;
        var lower = (p - _map.Origin - new Vector2f(r)) / size;
        var upper = (p - _map.Origin + new Vector2f(r)) / size;
        var best = 0f;
        for (var y = Math.Max(0, (int)MathF.Floor(lower.Y)); y <= Math.Min(_map.Height - 1, (int)upper.Y); y++)
            for (var x = Math.Max(0, (int)MathF.Floor(lower.X)); x <= Math.Min(_map.Width - 1, (int)upper.X); x++)
            {
                var kind = _map.GetTileKind(x, y);
                if (!kind.IsCollidable()) continue;
                var min = _map.Origin + new Vector2f(x, y) * size;
                var max = min + new Vector2f(size);
                if (kind.IsOneWay())
                {
                    var depth = max.Y + r - p.Y;
                    if (old.Y - r >= max.Y - .6f && old.Y >= p.Y && depth > best && p.X >= min.X && p.X <= max.X)
                    {
                        best = depth;
                        axis = Vector2f.UnitY;
                    }
                    continue;
                }
                var delta = p - Vector2f.Clamp(p, min, max);
                if (delta.LengthSquared() >= r * r) continue;
                var length = delta.Length();
                if (r - length <= best) continue;
                best = r - length;
                axis = length > .001f ? delta / length : Vector2f.UnitY;
            }
        return best;
    }

    private void Strike(Stone s, Vector2f normal, float speed)
    {
        if (speed < 135) return;
        s.Flash = MathF.Min(1, speed / 540);
        var contact = s.Center - normal * s.Radius;
        Pulse(contact, normal, speed, false);
        Impact?.Invoke(s, contact, speed);
    }

    private void Pulse(Vector2f point, Vector2f normal, float speed, bool magnetic)
    {
        _strikes[_next] = new(point, normal, speed, Clock, magnetic);
        _next = (_next + 1) % _strikes.Length;
    }

    private static Vector2f Unit(Vector2f v) => v.LengthSquared() < .0001f ? Vector2f.UnitY : Vector2f.Normalize(v);
    private static Vector2f Limit(Vector2f v, float max) => v.LengthSquared() > max * max ? Vector2f.Normalize(v) * max : v;
}
