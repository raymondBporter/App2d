using App2d.Core.Library.Materials;
using System.Collections.Immutable;
using static System.MathF;

namespace App2d.Simulation.Crossing;

public enum MatterPower : byte { Chop, Fire, Ice, Lightning, Wind, Blast, Earth, Gravity, Slow, Pull }
public enum MatterKind : byte { Tree, Log, Crate, Keg, Ingot, Vein, Rope, Bridge, Cargo, Pole, Column, Boulder, Sluice }

/// <summary>Stable IDs index a fixed roster. Timers, position, velocity and material changes belong to the host.</summary>
public sealed class MatterBody
{
    internal MatterBody(int id, MatterKind kind, float x, float y)
    {
        Id = id;
        Kind = kind;
        X = x;
        Y = y;
        Health = Profile.Durability;
        Temperature = Profile.Temperature;
    }

    public int Id { get; }
    public MatterKind Kind { get; internal set; }
    public MaterialProfile Profile => MaterialProfiles.Get(Kind switch
    {
        MatterKind.Keg => Material.Powder,
        MatterKind.Ingot or MatterKind.Sluice => Material.Iron,
        MatterKind.Pole => Material.Copper,
        MatterKind.Vein or MatterKind.Boulder => Material.Stone,
        MatterKind.Rope => Material.Rope,
        MatterKind.Column => Material.Soil,
        _ => Material.Wood
    }).Scaled(Kind switch
    {
        MatterKind.Tree or MatterKind.Log => 4,
        MatterKind.Cargo => 2.6f,
        MatterKind.Bridge => .32f,
        MatterKind.Vein => 4,
        _ => 1
    });

    public float X, Y, VX, VY;
    public Vector2f Center => new(X, Y);
    public Vector2f Velocity => new(VX, VY);
    public float Temperature { get; internal set; }
    public float Health { get; internal set; }
    public bool Active => Health > 0;
    public float Height => Kind switch
    {
        MatterKind.Tree => 58,
        MatterKind.Log => 10,
        MatterKind.Rope => 44,
        MatterKind.Keg => 26,
        MatterKind.Pole => 37,
        MatterKind.Cargo => 30,
        MatterKind.Bridge => 5,
        MatterKind.Ingot => 14,
        MatterKind.Vein => 31,
        MatterKind.Column => Rise * .5f,
        _ => 22
    };
    public float Width => Kind switch
    {
        MatterKind.Log => 109,
        MatterKind.Column => 48,
        MatterKind.Tree => 15,
        MatterKind.Rope => 6,
        MatterKind.Bridge => 32,
        MatterKind.Cargo => 37,
        MatterKind.Pole => 10,
        MatterKind.Vein => 38,
        MatterKind.Ingot => 19,
        _ => 22
    };
    public bool Loose => Kind is MatterKind.Ingot or MatterKind.Log or MatterKind.Keg or MatterKind.Crate or MatterKind.Boulder ||
                         Released && Kind is MatterKind.Cargo or MatterKind.Bridge;
    public bool Burning => Active && Temperature >= 96 && Profile.Flammability > 0;
    public bool Released { get; internal set; }
    public float Angle, Spin, Rise, Frost, Shock, Reverse, Slow, Flash, Grace, Life;
    internal bool InRiver => X is >= MatterField.Left and <= MatterField.Right;
    internal float Distance(Vector2f p)
    {
        float dx = Max(0, Abs(p.X - X) - Width), dy = Max(0, Abs(p.Y - Y) - Height);
        return Sqrt(dx * dx + dy * dy);
    }

    internal MatterState State => new(Kind, X, Y, VX, VY, Health, Temperature, Released, Angle, Spin, Rise, Frost, Shock, Reverse, Slow, Flash, Grace, Life);
    internal void Load(MatterState s)
    {
        Kind = s.Kind; X = s.X; Y = s.Y; VX = s.VX; VY = s.VY; Health = s.Health;
        Temperature = s.Temperature; Released = s.Released; Angle = s.Angle; Spin = s.Spin;
        Rise = s.Rise; Frost = s.Frost; Shock = s.Shock; Reverse = s.Reverse; Slow = s.Slow;
        Flash = s.Flash; Grace = s.Grace; Life = s.Life;
    }
}

public readonly record struct MatterState(MatterKind Kind, float X, float Y, float VX, float VY, float Health, float Temperature,
    bool Released, float Angle, float Spin, float Rise, float Frost, float Shock, float Reverse, float Slow, float Flash, float Grace, float Life);
public readonly record struct MatterFlash(MatterPower Power, float X, float Y, float ToX, float ToY, float Born);
public sealed record MatterSnapshot(
    float Time, 
    float Freeze, 
    float WaterCharge, 
    float WaterLevel, 
    bool Draining, 
    ImmutableArray<MatterState> Bodies,
    ImmutableArray<MatterFlash> Effects,
    float LiftX = 0, 
    float LiftTime = 0, 
    float LiftHealth = 0);

/// <summary>Props use explicit world-space impulses. Shared spells, horn strikes and throws all resolve through Damage.</summary>
public sealed class MatterField
{
    public const float Left = 2816, Right = 3328, SurfaceY = 0;
    private readonly List<MatterBody> _bodies = [];
    private readonly List<MatterFlash> _effects = [];
    private readonly List<(MatterBody Body, MatterState Initial)> _bridge = [];
    public bool BridgeIntact => _bridge.TrueForAll(p => p.Body.Active && !p.Body.Released);

    public const float LiftHalfWidth = 76;
    public float LiftX { get; private set; }
    public float LiftHealth { get; private set; }
    public bool HasLift => LiftHealth > 0;
    private float _liftTime;

    /// <summary>One second at each stop, with acceleration and braking at both ends.</summary>
    public float LiftY
    {
        get
        {
            if (!HasLift) return 0;
            float phase = _liftTime <= 3.6f ? _liftTime : 7.2f - _liftTime;
            float u = Math.Clamp((phase - .5f) / 2.6f, 0, 1);
            return 6 + 230 * u * u * (3 - 2 * u);
        }
    }
    public bool OverLift(float x) => HasLift && Abs(x - LiftX) <= LiftHalfWidth;
    public IReadOnlyList<MatterBody> Bodies => _bodies;
    public IReadOnlyList<MatterFlash> Effects => _effects;
    public float Time { get; private set; }
    public float Freeze { get; private set; }
    public float WaterCharge { get; private set; }
    public float WaterLevel { get; private set; }
    public bool Draining { get; private set; }
    public float Flow => Freeze > 0 || Draining && WaterLevel <= -66 ? 0 : Draining ? 222 : WaterLevel < 0 ? -42 : 11;
    public event Action<Vector2f, string, int>? Drop;
    public event Action<Vector2f, float>? Impact;

    public MatterField()
    {
        Place(MatterKind.Crate, 808);
        Place(MatterKind.Tree, 1500);
        Place(MatterKind.Crate, 1640);
        Place(MatterKind.Keg, 1750);
        Place(MatterKind.Keg, 1840);
        Place(MatterKind.Vein, 1950);
        Place(MatterKind.Ingot, 2080);
        Place(MatterKind.Vein, 2320);
        Place(MatterKind.Tree, 2730);
        Place(MatterKind.Rope, Left + 4, 8);
        Place(MatterKind.Rope, Right - 4, 8);
        for (var i = 0; i < 8; ++i) Place(MatterKind.Bridge, Left + 32 + i * 64, 6);
        foreach (var plank in _bodies)
            if (plank.Kind is MatterKind.Bridge or MatterKind.Rope) _bridge.Add((plank, plank.State));
        Place(MatterKind.Sluice, 3430, 18);
        Place(MatterKind.Rope, 3650, 136);
        Place(MatterKind.Cargo, 3650, 75);
        Place(MatterKind.Keg, 3650);
        Place(MatterKind.Pole, 4060);
        Place(MatterKind.Ingot, 4155);
        Place(MatterKind.Pole, 4250);
        Place(MatterKind.Ingot, 4345);
        Place(MatterKind.Pole, 4440);
        Place(MatterKind.Keg, 4540);
        Place(MatterKind.Vein, 4635);
        Place(MatterKind.Tree, 4860);
        Place(MatterKind.Crate, 5050);
        Place(MatterKind.Tree, 5820);
        Place(MatterKind.Boulder, 6000);
        Place(MatterKind.Keg, 6220);
        Place(MatterKind.Vein, 6350);
        Place(MatterKind.Tree, 6510);
        Place(MatterKind.Crate, 6660);
        for (var i = 0; i < 4; ++i) Place(MatterKind.Column, 0).Health = 0;
    }

    private MatterBody Place(MatterKind kind, float x, float floor = 0)
    {
        var body = new MatterBody(_bodies.Count, kind, x, floor);
        body.Y += body.Height;
        _bodies.Add(body);
        return body;
    }

    /// <summary>The caller spends timber only when this succeeds. Reuse the original plank identities so
    /// a repaired segment disappears from the downstream cargo instead of duplicating it.</summary>
    public bool TryBuild(float playerX)
    {
        if (!float.IsFinite(playerX) || playerX is < 32 or > 7648) return false;
        if (playerX is >= 2600 and <= 3500)
        {
            if (BridgeIntact) return false;
            foreach (var (body, initial) in _bridge)
            {
                body.Load(initial);
                body.Flash = .11f;
                Effect(MatterPower.Chop, body.Center, body.Center);
            }
            Impact?.Invoke(new(playerX, 15), 1.2f);
            return true;
        }
        var x = Math.Clamp(playerX, 124, 7556);
        if (OverLift(x)) return false;
        LiftX = x;
        LiftHealth = MaterialProfiles.Get(Material.Wood).Durability;
        _liftTime = 0;
        Effect(MatterPower.Chop, new(x, LiftY), new(x, LiftY));
        Impact?.Invoke(new(x, LiftY), .88f);
        return true;
    }

    private void HitLift(Vector2f position, float damage)
    {
        LiftHealth = Max(0, LiftHealth - damage);
        Effect(MatterPower.Chop, position, position);
        Impact?.Invoke(position, HasLift ? .56f : 1.6f);
        if (!HasLift) Drop?.Invoke(position, "wood", 1);
    }

    public MatterSnapshot Capture() => new(Time, Freeze, WaterCharge, WaterLevel, Draining, [.. _bodies.Select(b => b.State)], [.. _effects], LiftX, _liftTime, LiftHealth);

    public void Restore(MatterSnapshot state)
    {
        if (state.Bodies.Length != _bodies.Count) throw new ArgumentException("Different crossing layout.", nameof(state));
        Time = state.Time;
        Freeze = state.Freeze;
        WaterCharge = state.WaterCharge;
        WaterLevel = state.WaterLevel;
        Draining = state.Draining;
        LiftX = state.LiftX;
        LiftHealth = state.LiftHealth;
        _liftTime = state.LiftTime;
        _effects.Clear();
        _effects.AddRange(state.Effects.TakeLast(48));
        for (int i = 0; i < _bodies.Count; ++i) _bodies[i].Load(state.Bodies[i]);
    }

    public float? Surface(float x, float feetY)
    {
        float? best = null;
        void Check(float y)
        {
            if (y <= feetY + 24 && y >= feetY - 55 && (!best.HasValue || y > best.Value)) best = y;
        }
        if (Freeze > 0 && x is >= Left and <= Right) Check(WaterLevel + 3);
        if (OverLift(x)) Check(LiftY);
        foreach (var b in _bodies)
        {
            if (!b.Active || Abs(b.X - x) > b.Width + 1) continue;
            if (b.Kind is MatterKind.Tree or MatterKind.Rope or MatterKind.Pole) continue;
            Check(b.Y + b.Height);
        }
        return best;
    }

    private void Effect(MatterPower power, Vector2f from, Vector2f to)
    {
        if (_effects.Count >= 48) _effects.RemoveAt(0);
        _effects.Add(new(power, from.X, from.Y, to.X, to.Y, Time));
    }

    public void Cast(MatterPower power, Vector2f position, float facing)
    {
        var sign = facing < 0 ? -1 : 1;
        float x = Math.Clamp(position.X, 82, 7598);
        var at = new Vector2f(x, position.Y);
        if (power == MatterPower.Chop)
        {
            MatterBody? chosen = null;
            float score = 78;
            foreach (var body in _bodies)
            {
                if (!body.Active || body.Kind == MatterKind.Bridge && !body.Released) continue;
                float d = body.Distance(at);
                // A high swing slices the line above the load, a low one strikes the keg.
                if (body.Kind == MatterKind.Rope && body.X > Right && at.Y >= 106 && Abs(body.X - x) < 44)
                    d = -1;
                if (d >= score) continue;
                chosen = body;
                score = d;
            }
            if (chosen == null && HasLift && Abs(Abs(at.X - LiftX) - 65) <= 26 && at.Y is >= 0 and <= 276)
                HitLift(at, 24);
            if (chosen != null)
            {
                if (chosen.Kind == MatterKind.Sluice)
                {
                    Draining = !Draining;
                    chosen.Spin = Draining ? 4 : -4;
                    Effect(MatterPower.Ice, new(Right, WaterLevel), chosen.Center);
                    Impact?.Invoke(chosen.Center, 1.2f);
                    return;
                }
                float damage = chosen.Kind == MatterKind.Vein ? 41 : 24;
                Damage(chosen, damage, sign);
                if (chosen.Loose) Push(chosen, new(sign * 180, 115));
            }
            return;
        }
        if (power == MatterPower.Lightning) { Chain(at); return; }
        if (power == MatterPower.Blast) { Blast(at); return; }
        if (power == MatterPower.Earth)
        {
            var b = _bodies.Where(a => a.Kind == MatterKind.Column).MinBy(a => a.Life)!;
            b.X = x;
            b.Y = b.Rise = 0;
            b.Health = b.Profile.Durability;
            b.Life = 8;
            Effect(power, at, at);
            Impact?.Invoke(at, 1.3f);
            return;
        }

        if (x is >= Left - 120 and <= Right + 120 && at.Y < 138)
        {
            if (power == MatterPower.Ice) { Freeze = 9; WaterCharge = 0; }
            if (power == MatterPower.Fire) Freeze = 0;
        }
        float reach = power switch { MatterPower.Fire => 120, MatterPower.Ice => 135, _ => 230 };
        Effect(power, at, at + new Vector2f(sign * reach, 0));
        foreach (var b in _bodies)
        {
            if (!b.Active || b.Distance(at) > reach) continue;
            switch (power)
            {
                case MatterPower.Fire:
                    b.Temperature = 175;
                    b.Frost = 0;
                    break;
                case MatterPower.Ice:
                    b.Temperature = -15;
                    b.Frost = 4;
                    break;
                case MatterPower.Wind:
                    Push(b, new(795 * sign, 335));
                    break;
                case MatterPower.Pull:
                    Push(b, new(Math.Clamp((at.X - b.X) * 6, -815, 815), 460));
                    break;
                case MatterPower.Gravity: b.Reverse = 2.5f; break;
                case MatterPower.Slow: b.Slow = 4; break;
            }
        }
    }

    public void Strike(Vector2f point, Vector2f velocity, float radius)
    {
        float speed = velocity.Length();
        if (speed < 120) return;
        foreach (var b in _bodies)
        {
            if (!b.Active || b.Grace > 0 || b.Distance(point) > radius) continue;
            b.Grace = .22f;
            Damage(b, Math.Clamp(speed * .071f, 9, 90), velocity.X < 0 ? -1 : 1);
            Push(b, new(velocity.X * .75f, Max(135, speed * .4f)));
        }
    }

    private static void Push(MatterBody b, Vector2f kick)
    {
        if (!b.Loose || !b.Active) return;
        float scalar = Math.Clamp(34 / b.Profile.Mass, .31f, 1.5f);
        b.VX = Math.Clamp(b.VX + kick.X * scalar, -1150, 1150);
        b.VY = Math.Clamp(b.VY + kick.Y * scalar, -925, 925);
        b.Spin = Math.Clamp(-b.VX / 74, -8, 8);
    }

    private void Damage(MatterBody b, float amount, int sign)
    {
        if (!b.Active || b.Kind == MatterKind.Sluice || b.Kind == MatterKind.Tree && b.Released) return;
        b.Health = Max(0, b.Health - amount * (b.Frost > 0 ? 1.8f : 1));
        b.Flash = .13f;
        if (amount >= 5)
        {
            Effect(MatterPower.Chop, b.Center, b.Center);
            Impact?.Invoke(b.Center, b.Health <= 0 ? 1.8f : .55f);
        }
        if (b.Active) return;
        switch (b.Kind)
        {
            case MatterKind.Tree:
                b.Health = 1;
                b.Released = true;
                b.Spin = sign * .48f;
                b.Temperature = 34;
                Drop?.Invoke(b.Center, "leaf", 2);
                Drop?.Invoke(b.Center, "wood", 2);
                break;
            case MatterKind.Keg:
                Blast(b.Center);
                break;
            case MatterKind.Rope:
                bool cargo = b.X > Right;
                foreach (var linked in _bodies)
                {
                    if (!cargo && linked.Kind == MatterKind.Rope && linked.X < Right) linked.Health = 0;
                    if (linked.Kind != (cargo ? MatterKind.Cargo : MatterKind.Bridge)) continue;
                    linked.Released = true;
                    linked.VX = cargo ? 0 : (3072 - linked.X) * .17f;
                    linked.VY = cargo ? -242 : -Abs(linked.X - b.X) * .34f;
                }
                break;
            case MatterKind.Vein or MatterKind.Ingot or MatterKind.Pole:
                Drop?.Invoke(b.Center, "ore", b.Kind == MatterKind.Vein ? 4 : 2);
                break;
            case MatterKind.Cargo:
                Drop?.Invoke(b.Center, "hide", 2);
                Drop?.Invoke(b.Center, "ore", 3);
                break;
            case MatterKind.Log or MatterKind.Crate:
                Drop?.Invoke(b.Center, "wood", 3);
                break;
            case MatterKind.Bridge:
                // Two timbers restore the whole deck. Its eight pieces only yield one salvage bundle.
                if (!_bridge.Exists(link => link.Body.Kind == MatterKind.Bridge && link.Body != b && !link.Body.Active))
                    Drop?.Invoke(b.Center, "wood", 1);
                break;
        }
    }

    private void Blast(Vector2f at)
    {
        Effect(MatterPower.Blast, at, at);
        Impact?.Invoke(at, 3.5f);
        if (at.X is >= Left and <= Right) Freeze = 0;
        if (OverLift(at.X) && Abs(at.Y - LiftY) < 120) HitLift(at, 45);
        foreach (var b in _bodies)
        {
            if (!b.Active || b.Distance(at) > 165) continue;
            int sign = b.X < at.X ? -1 : 1;
            float strength = 1 - b.Distance(at) / 195;
            Push(b, new Vector2f(sign * 780, 665) * strength);
            Damage(b, strength * (b.Kind == MatterKind.Vein ? 192 : 56), sign);
        }
    }

    private void Chain(Vector2f at)
    {
        if (at.X is >= Left - 65 and <= Right + 65 && Freeze <= 0)
        {
            WaterCharge = 1.7f;
            Effect(MatterPower.Lightning, new(at.X, at.Y + 370), new(at.X, 0));
        }
        var from = at + new Vector2f(0, 370);
        for (int i = 0; i < 12; ++i)
        {
            MatterBody? target = null;
            float best = i == 0 ? 175 : 162;
            foreach (var b in _bodies)
            {
                if (!b.Active || b.Shock > 0) continue;
                bool conductor = b.Profile.Conductivity > .55f || b.InRiver && b.Y < b.Height + WaterLevel && Freeze <= 0;
                if (!conductor && b.Kind != MatterKind.Keg) continue;
                float d = Vector2f.DistanceSquared(at, b.Center);
                if (d >= best * best) continue;
                best = Sqrt(d);
                target = b;
            }
            if (target == null)
            {
                if (i == 0) Effect(MatterPower.Lightning, from, at);
                break;
            }
            target.Shock = .9f;
            Effect(MatterPower.Lightning, from, target.Center);
            Impact?.Invoke(target.Center, .67f);
            if (target.Kind == MatterKind.Keg) { target.Temperature = 144; break; }
            Damage(target, 14, 1);
            from = at = target.Center;
        }
    }
    public void Step(float dt, float wind, float rain)
    {
        if (dt <= 0) return;
        Time += dt;
        if (HasLift) _liftTime = (_liftTime + dt) % 7.2f;
        Freeze = Max(0, Freeze - dt);
        WaterCharge = Max(0, WaterCharge - dt);
        if (Freeze == 0) WaterLevel = Math.Clamp(WaterLevel + dt * (Draining ? -24 : 15), -66, 0);
        for (int i = _effects.Count - 1; i >= 0; --i)
            if (Time - _effects[i].Born > .74f) _effects.RemoveAt(i);
        foreach (var b in _bodies)
        {
            if (!b.Active) continue;
            b.Flash = Max(0, b.Flash - dt);
            b.Frost = Max(0, b.Frost - dt);
            b.Slow = Max(0, b.Slow - dt);
            b.Reverse = Max(0, b.Reverse - dt);
            b.Grace = Max(0, b.Grace - dt);
            b.Shock = Max(0, b.Shock - dt);
            float step = dt * (b.Slow > 0 ? .18f : 1);
            if (b.Kind == MatterKind.Sluice)
            {
                b.Angle += b.Spin * step;
                b.Spin *= Max(0, 1 - step * 1.8f);
                continue;
            }
            if (b.Kind == MatterKind.Column)
            {
                b.Life -= step;
                b.Rise = Math.Clamp(b.Rise + (b.Life > .49f ? 345 : -300) * step, 0, 133);
                b.Y = b.Rise * .5f;
                if (b.Life <= 0) b.Health = 0;
                continue;
            }
            if (b.Kind == MatterKind.Tree && b.Released)
            {
                b.Spin += step * (b.Spin < 0 ? -1 : 1) * (.84f + 9 * Abs(Sin(b.Angle)));
                b.Angle += b.Spin * step;
                if (Abs(b.Angle) >= PI / 2) LandTree(b);
                continue;
            }
            var profile = b.Profile;
            float wet = b.InRiver && b.Y < b.Height + WaterLevel ? 1 : Math.Clamp(rain, 0, 1);
            if (b.Burning)
            {
                if (b.Kind == MatterKind.Keg)
                {
                    b.Life += step;
                    if (b.Life >= .38f) Damage(b, 50, 1);
                }
                else Damage(b, 31 * profile.Flammability * step, wind < 0 ? -1 : 1);
                if (!b.Active) continue;
                foreach (var near in _bodies)
                {
                    if (near == b || !near.Active || near.Frost > 0 || near.Profile.Flammability <= 0 || near.Burning) continue;
                    float range = 112 + 46 * wind * Sign(near.X - b.X);
                    if (near.Distance(b.Center) < range) near.Temperature += step * 138 * near.Profile.Flammability;
                }
            }
            else b.Life = 0;
            if (b.Frost <= 0)
                b.Temperature += (profile.Temperature - b.Temperature) * Math.Clamp(step * (.094f + wet * 2.5f), 0, 1);
            if (b.Loose) Move(b, step, wind, profile);
        }
        for (int i = 0; i < _bodies.Count; ++i)
        {
            var a = _bodies[i];
            if (!a.Active || !a.Loose) continue;
            for (int j = i + 1; j < _bodies.Count; ++j)
            {
                var b = _bodies[j];
                if (!b.Active || !b.Loose) continue;
                float x = a.Width + b.Width - Abs(a.X - b.X);
                float y = a.Height + b.Height - Abs(a.Y - b.Y);
                if (x > 0 && y > 0) Collide(a, b, x, y);
            }
        }
    }

    private void LandTree(MatterBody b)
    {
        int side = b.Angle < 0 ? -1 : 1;
        b.Angle = b.Spin = 0;
        b.Kind = MatterKind.Log;
        b.Health = b.Profile.Durability;
        b.X += b.Width * side;
        b.Y = b.Height + 1;
        b.VY = 70;
        Effect(MatterPower.Chop, b.Center, b.Center);
        Impact?.Invoke(b.Center, 2.8f);
        foreach (var other in _bodies)
        {
            if (other == b || !other.Active || other.Distance(b.Center) > b.Width || other.Y > 73) continue;
            if (other.Kind == MatterKind.Bridge || other.Kind == MatterKind.Rope) continue;
            Damage(other, 47, side);
            Push(other, new(side * 435, 298));
        }
    }

    private void Move(MatterBody b, float dt, float wind, MaterialProfile p)
    {
        float floor = !b.InRiver ? 0 : Freeze > 0 ? WaterLevel : -96;
        foreach (var column in _bodies)
            if (column.Kind == MatterKind.Column && column.Active && Abs(b.X - column.X) < column.Width + b.Width * .35f)
                floor = Max(floor, column.Rise);
        if (OverLift(b.X) && b.Y - b.Height >= LiftY - 14)
            floor = Max(floor, LiftY);
        bool wasDry = b.Y >= b.Height + WaterLevel;
        float depth = floor < 0 && Freeze <= 0 ? Math.Clamp((WaterLevel + b.Height - b.Y) / (2 * b.Height), 0, 1) : 0;
        var gravity = b.Reverse > 0 && b.Y < 320 ? .46f : p.BuoyantAcceleration(depth);
        b.VY = Math.Clamp(b.VY + 1240 * gravity * dt, -1220, b.Reverse > 0 ? 280 : 1050);
        b.VY *= Max(0, 1 - depth * 13 * dt);
        b.VX += Math.Clamp(24 / p.Mass, .4f, 2) * wind * dt * 110;
        b.VX += (Flow - b.VX) * Min(1, depth * 2.7f * dt);
        b.X += b.VX * dt;
        b.Y += b.VY * dt;
        if (b.Kind != MatterKind.Log && b.Kind != MatterKind.Bridge) b.Angle += b.Spin * dt;
        if (wasDry && b.InRiver && b.Y < b.Height + WaterLevel && b.VY < -80 && Freeze <= 0)
            Effect(MatterPower.Ice, new(b.X, WaterLevel), new(b.X, WaterLevel));
        if (b.Y <= floor + b.Height)
        {
            b.Y = floor + b.Height;
            if (b.VY < -184)
            {
                Impact?.Invoke(b.Center, Min(2, -b.VY * p.Mass / 17500));
                Effect(MatterPower.Chop, new(b.X, floor), b.Center);
                if (b.Kind == MatterKind.Keg && b.VY < -590 && b.Frost == 0)
                    Damage(b, 28, 1);
            }
            b.VY = b.VY < -84 ? -b.VY * .31f : Max(0, b.VY);
            float friction = b.Frost > 0 || b.InRiver && Freeze > 0 ? MaterialProfiles.Get(Material.Ice).Friction : p.Friction;
            b.VX *= Max(0, 1 - dt * 16 * friction);
            b.Spin *= Max(0, 1 - dt * 12);
            b.Angle *= Max(0, 1 - dt * 14);
        }
        if (b.X < 32 + b.Width || b.X > 7648 - b.Width)
        {
            b.X = Math.Clamp(b.X, 32 + b.Width, 7648 - b.Width);
            b.VX *= -.56f;
        }
    }

    private void Collide(MatterBody a, MatterBody b, float overlapX, float overlapY)
    {
        float massA = a.Profile.Mass, massB = b.Profile.Mass;
        float share = massB / (massA + massB);
        float nx = overlapX < overlapY ? (a.X < b.X ? -1 : 1) : 0;
        float ny = nx == 0 ? (a.Y < b.Y ? -1 : 1) : 0;
        float depth = Min(overlapX, overlapY);
        float separation = share;
        if (ny != 0)
        {
            if (a.Y <= a.Height && !a.InRiver && ny < 0) separation = 0;
            else if (b.Y <= b.Height && !b.InRiver && ny > 0) separation = 1;
        }
        a.X += nx * depth * separation;
        a.Y += ny * depth * separation;
        b.X -= nx * depth * (1 - separation);
        b.Y -= ny * depth * (1 - separation);
        float speed = (b.VX - a.VX) * nx + (b.VY - a.VY) * ny;
        if (speed <= 0) return;
        float impulse = 1.34f * speed;
        a.VX += nx * impulse * share; a.VY += ny * impulse * share;
        b.VX -= nx * impulse * (1 - share); b.VY -= ny * impulse * (1 - share);
        if (speed < 287) return;
        int side = a.X < b.X ? 1 : -1;
        Damage(a, impulse * share * .093f, -side);
        Damage(b, impulse * (1 - share) * .093f, side);
    }
}
