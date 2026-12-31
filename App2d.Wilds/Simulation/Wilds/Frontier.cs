using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Simulation.Player;

namespace App2d.Simulation.Wilds;

public enum WildCue { Bounce, Hit, Lift, Throw, Break, Free, Thunder, Call }
public sealed record WildImpact(Vector2f Position, WildCue Kind, float Strength) : WorldEvent;

/// <summary>Couples the herd, the stones and the game's normal combat clock. No camera or device state.</summary>
public sealed class Frontier : IDisposable
{
    private readonly World _world;
    private float _lastThud = -1, _lastDash = -1;
    private float _ground, _home;
    private int _alarm;
    private bool _called, _rained, _disposed;
    public float CallDelay { get; private set; }
    public float RainDelay { get; private set; }
    public Vector2f CallOrigin { get; private set; }
    private readonly Queue<PenGate> _opening = new();
    private readonly Dictionary<Enemy, long> _struck = [];
    private readonly Attack _collision;
    private Vector2f _impulse;

    public Frontier(World world, FrontierLayout layout)
    {
        _world = world;
        _collision = new(world.Player.Id, Faction.Player) { Knockback = _ => _impulse };
        Layout = layout;
        Gates = layout.CreateGates();
        Populate();
        _world.AfterDamage += OnAfterDamage;
    }

    public FrontierLayout Layout { get; }
    public WildsCommand Input { get; set; }
    public bool Replica { get; set; }
    public WildlifePack Herd { get; private set; } = null!;
    public StoneField Field { get; private set; } = null!;
    public IReadOnlyList<PenGate> Gates { get; }
    public int Rescued { get; private set; }
    public int RockHits { get; private set; }
    public int HerdHits { get; private set; }
    public float Time { get; set; }
    public float? FinishTime { get; private set; }
    public float Storm { get; private set; }
    public float Wind { get; private set; }
    public Vector2f PlayerPosition => _world.Player.Position;

    private void Populate()
    {
        _home = PlayerPosition.X;
        _ground = _world.Player.Feet.Y;
        Field = new(_world);
        Field.Impact += OnImpact;
        Herd = Layout.Populate is { } populate ? populate(Field) : PopulateNearPlayer(Field);
        Herd.Strike += OnStrike;
    }

    private WildlifePack PopulateNearPlayer(StoneField stones)
    {
        var bounds = _world.Setup.TileMap.WorldBounds;
        var lo = Math.Max(bounds.Min.X, _home - 1536);
        var hi = Math.Min(bounds.Max.X, _home + 1536);
        var herd = new WildlifePack(lo, hi, _ground, Floor);
        var sign = hi - _home > _home - lo ? 1 : -1;
        if (hi - lo > 760)
        {
            herd.AddFamily(_home + sign * 520, sign);
            herd.AddRaptor(_home + sign * 980, -sign);
        }
        for (var x = lo + 100; x < hi - 40; x += 275) stones.Add(new(x, Floor(x) + 25), 20);
        return herd;
    }

    // Prefer a walkable shelf near the current travel height rather than the roof of a cave.
    private float Floor(float x)
    {
        var map = _world.Setup.TileMap;
        int column = Math.Clamp((int)((x - map.Origin.X) / map.TileSize), 0, map.Width - 1);
        var start = (int)((_ground - map.Origin.Y) / map.TileSize) - 1;
        for (var i = 0; i <= 24; ++i)
        {
            var y = start + (i % 2 == 0 ? i / 2 : -(i + 1) / 2);
            if (y >= 0 && y < map.Height - 1 && map.IsSolid(column, y) && !map.IsSolid(column, y + 1))
                return map.Origin.Y + (y + 1) * map.TileSize;
        }
        return _ground;
    }

    private void OnAfterDamage(PlayerCommand input) => Step(input, Input);

    public void Step(PlayerCommand input, WildsCommand wilds = default)
    {
        const float dt = World.TickSeconds;
        Time += dt;
        var phase = Time % 48;
        Storm = Math.Clamp(Math.Min((phase - 9) / 5, (33 - phase) / 7), 0, 1);
        Wind = .16f * MathF.Sin(Time * .92f) + Storm * (.65f + .21f * MathF.Sin(Time * 2.5f));
        if (Replica) return;
        var hero = _world.Player;
        if (Layout.Populate is null && (MathF.Abs(_home - hero.Position.X) > 1120 || MathF.Abs(_ground - hero.Feet.Y) > 530))
            Populate();
        var thunder = (int)((Time + 3.45f) / 4.7f);
        if (thunder != _alarm && Storm > .5f)
        {
            Cue(hero.Position, WildCue.Thunder, 1.3f);
            Herd.Startle(hero.Position + new Vector2f(-130, 0), 760);
        }
        _alarm = thunder;
        CallDelay = Math.Max(0, CallDelay - dt);
        RainDelay = Math.Max(0, RainDelay - dt);
        if (hero.IsAlive && wilds.RallyHeld && !_called && CallDelay == 0 && Herd.Rally(hero.Position.X))
        {
            CallOrigin = hero.Position + new Vector2f(0, 19);
            Cue(CallOrigin, WildCue.Call, .4f);
            CallDelay = 4;
        }
        if (hero.IsAlive && wilds.RockfallHeld && !_rained && RainDelay == 0)
        {
            Field.Rain(hero.Position, hero.Facing);
            Cue(hero.Position, WildCue.Thunder, 1);
            RainDelay = 3;
        }
        _called = wilds.RallyHeld;
        _rained = wilds.RockfallHeld;
        var was = Field.Carrying;
        Field.Step(dt, wilds.GravityHeld, input.ClimbY, Wind);
        if (was != Field.Carrying)
            Cue(hero.Position, was is null ? WildCue.Lift : WildCue.Throw, was is null ? 0 : .6f);
        if (hero.IsDashing && Time - _lastDash > .34f)
        {
            Field.Kick(hero.Position, 94, new(hero.Facing * 750, 230));
            Herd.Startle(hero.Position, 240);
            _lastDash = Time;
        }
        Herd.Step(dt, hero.Position, _world.Arsenal.IsMeleeAttackActive);
        ApplyWeaponContacts();
        foreach (var stone in Field.Stones)
            if (stone.CanHit) ResolveStone(stone);
        while (_opening.TryDequeue(out var gate))
        {
            Herd.AddCalf(gate.Center.X, gate.ReleaseDirection);
            Cue(gate.Center, WildCue.Free, 0);
            if (++Rescued == Gates.Count) FinishTime = Time;
        }
    }

    private void ApplyWeaponContacts()
    {
        var p = _world.Player;
        var boxes = _world.Arsenal.GetActiveAttackHitboxes();
        for (int i = 0; i < boxes.Count; ++i)
        {
            var area = boxes[i].WorldBounds;
            var center = (area.Min + area.Max) * .5f;
            var radius = Math.Min(55, .5f * (area.Max - area.Min).Length());
            foreach (var gate in Gates)
                if (Near(center, gate.Center, 48 + radius)) Break(gate, 1);
            foreach (var animal in Herd.Animals)
                if (animal.Alive && !animal.IsCalf && Near(center, animal.Center, radius + animal.Radius * .78f) &&
                    Herd.Hit(animal, new(p.Facing * 360, 115), 3))
                    Cue(animal.Center, WildCue.Hit, 1.7f);
            Field.Kick(center, radius + 15, new(p.Facing * 620, 260));
        }

        var events = _world.Events;
        var count = events.Count;
        for (var i = 0; i < count; ++i)
        {
            if (events[i] is not WeaponEvent e ||
                e is not (MeteorImpact or LightningStruck or FlamestrikeHit or ExplodeDetonated or FireballImpact or EnergyBoltImpact))
                continue;
            Field.Kick(e.Position, 175, new(p.Facing * 505, 455));
            Herd.Startle(e.Position, 530);
            foreach (var gate in Gates)
                if (Near(e.Position, gate.Center, 135)) Break(gate, 2);
            foreach (var a in Herd.Animals)
                if (!a.IsCalf && Near(e.Position, a.Center, 95)) Herd.Hit(a, new(p.Facing * 460, 240), 6);
        }
    }

    private static bool Near(Vector2f a, Vector2f b, float r) => (a - b).LengthSquared() <= r * r;

    private void ResolveStone(Stone s)
    {
        var speed = s.Velocity.Length();
        foreach (var gate in Gates)
        {
            if (gate.Open || !Near(s.Center, gate.Center, 53 + s.Radius)) continue;
            Break(gate, speed > 850 ? 3 : speed > 500 ? 2 : 1);
            Field.HitActor(s, gate.Center);
            RockHits++;
            return;
        }
        var force = new Vector2f(s.Velocity.X * .65f, Math.Clamp(speed * .38f, 135, 440));
        var damage = Math.Clamp((int)(speed / 108), 2, 12);
        foreach (var a in Herd.Animals)
        {
            if (!a.Alive || a.IsCalf || !Near(a.Center, s.Center, s.Radius + a.Radius)) continue;
            if (!Herd.Hit(a, force, damage)) continue;
            Field.HitActor(s, a.Center);
            Cue(a.Center, WildCue.Hit, 2.2f);
            RockHits++;
            return;
        }
        foreach (var enemy in _world.Level.Enemies.All)
        {
            if (!enemy.IsEnabled || !enemy.IsAlive || !Near(enemy.Position, s.Center, s.Radius + 31)) continue;
            Knock(enemy, force, damage);
            Field.HitActor(s, enemy.Position);
            RockHits++;
            return;
        }
    }

    private void OnStrike(WildAnimal a, Vector2f point, float radius, int damage)
    {
        var hero = _world.Player;
        if (a.Owner != 0 && Near(point, hero.Position, radius + 23))
        {
            if (_world.Arsenal.ActiveGuard is not null && hero.GuardFaces(a.Center))
                hero.OnBlocked(point);
            else hero.TryTakeDamageFromX(damage, a.Center.X, 380, 264);
        }
        if (a.IsPredator) return;
        Field.Kick(point, radius + 15, new(a.Facing * 768, 276));
        foreach (var gate in Gates)
            if (Near(point, gate.Center, radius + 52)) Break(gate, 1);
        foreach (var enemy in _world.Level.Enemies.All)
        {
            if (!enemy.IsEnabled || !enemy.IsAlive || !Near(point, enemy.Position, radius + 36)) continue;
            if (_struck.TryGetValue(enemy, out var tick) && _world.Tick - tick < 30) continue;
            _struck[enemy] = _world.Tick;
            Knock(enemy, new(a.Facing * 592, 354), damage);
            HerdHits++;
        }
    }

    private void Knock(Enemy enemy, Vector2f impulse, int damage)
    {
        _collision.Damage = damage;
        _impulse = impulse;
        _world.Combat.DetonateOn(enemy, _collision, enemy.Position);
        Cue(enemy.Position, WildCue.Hit, 2.4f);
    }

    private void Break(PenGate gate, int damage)
    {
        if (gate.Open || MathF.Abs(gate.Center.X - PlayerPosition.X) > 635 || Time - gate.HitAt < .32f) return;
        gate.HitAt = Time;
        gate.Boards = Math.Max(0, gate.Boards - damage);
        Cue(gate.Center, WildCue.Break, gate.Open ? 3.3f : 1.5f);
        Herd.Startle(gate.Center, 410);
        if (gate.Open) _opening.Enqueue(gate);
    }

    private void OnImpact(Stone stone, Vector2f point, float speed)
    {
        if (speed > 335) Herd.Startle(point, Math.Min(380, speed * .37f));
        if (speed < 235 || Time - _lastThud < .12f) return;
        _lastThud = Time;
        Cue(point, WildCue.Bounce, Math.Clamp(speed / 410, .3f, 2.6f));
    }

    private void Cue(Vector2f position, WildCue kind, float strength) => _world.Emit(new WildImpact(position, kind, strength));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _world.AfterDamage -= OnAfterDamage;
    }
}
