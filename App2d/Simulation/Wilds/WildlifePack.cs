using App2d.Core.Library.Materials;

namespace App2d.Simulation.Wilds;

internal enum WildAction { Graze, Walk, Stalk, Sprint, Brace, Rush, Recover, Recoil, Flee, Fallen }

/// <summary>Feet and velocity are in world units. A family travels together, but each calf can panic independently.</summary>
public sealed class WildAnimal
{
    internal WildAnimal(float x, float y, int facing, int index, bool predator, WildAnimal? parent, int order)
    {
        Position = new(x, y);
        Facing = facing;
        IsPredator = predator;
        Parent = parent;
        Order = order;
        Phase = index * 1.713f;
        Clock = index * .823f;
        MaximumHealth = Health = predator ? 10 : IsCalf ? 7 : 24;
    }

    public MaterialProfile Profile => MaterialProfiles.Get(Material.Flesh).Scaled(IsPredator ? 1.4f : IsCalf ? .75f : 12);
    public int Owner { get; internal set; } = -1;
    internal int Trust, Coat;
    internal bool Stay, Harvested;
    internal float Chill, Scent, Hunger, Destination = -1;
    internal Vector2f Handler;
    public Vector2f Position { get; internal set; }
    public Vector2f Velocity { get; internal set; }
    public Vector2f Center => Position + new Vector2f(0, IsPredator ? 37 : IsCalf ? 22 : 41);
    public float Radius => IsPredator ? 35f : IsCalf ? 26f : 52f;
    public int Facing { get; internal set; }
    public int MaximumHealth { get; }
    public int Health { get; internal set; }
    public bool Alive => Health > 0;
    public bool IsPredator { get; }
    public bool IsCalf => Order != 0;
    public bool Attacking => Action == WildAction.Rush;
    internal WildAnimal? Parent { get; }
    internal int Order { get; }
    internal WildAction Action;
    internal float Clock, Phase, TimeLeft, Threat, Alarm, Rest, Grace, StrikeDelay, HopDelay;
    internal float Ground, Crouch, Landing, Hurry, Impact, DustAge, DustX, DustY;
    internal int DustSign;
    internal bool HasStruck, Called;

    internal void Set(WildAction next, float seconds = 0)
    {
        Called = false;
        Action = next;
        TimeLeft = seconds;
        HasStruck = false;
        StrikeDelay = 0;
    }
}

/// <summary>A deterministic local food chain. Stalkers commit to a bite after a tell. Adults guard the nearest threat,
/// so the family can cross a fight or turn a predator's chase into a counterattack.</summary>
public sealed class WildlifePack
{
    private readonly List<WildAnimal> _animals = [];
    private readonly float _left, _right;
    private readonly Func<float, float> _floor;
    private const float HornTell = .52f, BiteTell = .42f, Gravity = 1380f;
    public WildlifePack(float left, float right, float ground, Func<float, float>? groundAt = null)
    {
        _left = left;
        _right = right;
        _floor = groundAt ?? (_ => ground);
    }

    public IReadOnlyList<WildAnimal> Animals => _animals;
    /// <summary>Attacker, world impact point, contact radius, damage. Charge samples are separated by 0.15 s.</summary>
    public event Action<WildAnimal, Vector2f, float, int>? Strike;

    public WildAnimal AddRaptor(float x, int direction) => Add(x, direction, true, null, 0);
    /// <summary>Freed calves leave the cage at a bound and keep moving in their escape direction.</summary>
    public WildAnimal AddCalf(float x, int direction)
    {
        var parent = NearestAdult(x);
        var order = parent == null ? 1 : _animals.Count(a => a.Parent == parent) + 1;
        var calf = Add(x, direction, false, parent, order);
        calf.Set(WildAction.Flee, 1.65f);
        calf.Velocity = new(calf.Facing * 178, 261);
        Dust(calf);
        return calf;
    }

    private WildAnimal? NearestAdult(float x) =>
        _animals.Where(a => a.Alive && !a.IsCalf && !a.IsPredator).MinBy(a => MathF.Abs(a.Position.X - x));

    /// <summary>Draw a charge across the caller's position. There is time to jump out of its way.</summary>
    public bool Rally(float x)
    {
        if (NearestAdult(x) is not { } adult || adult.Action is WildAction.Recoil or WildAction.Rush) return false;
        Face(adult, x);
        adult.Set(WildAction.Brace, HornTell);
        adult.Called = true;
        Dust(adult);
        foreach (var a in _animals)
            if (a.Parent == adult) Alarm(a, x);
        return true;
    }

    public WildAnimal AddFamily(float x, int direction)
    {
        var guard = Add(x, direction, false, null, 0);
        Add(x - 128 * guard.Facing, direction, false, guard, 1);
        Add(x - 218 * guard.Facing, direction, false, guard, 2);
        return guard;
    }

    private WildAnimal Add(float x, int direction, bool predator, WildAnimal? adult, int order)
    {
        x = Math.Clamp(x, _left, _right);
        var animal = new WildAnimal(x, _floor(x), direction < 0 ? -1 : 1, _animals.Count, predator, adult, order);
        animal.Ground = animal.Position.Y;
        animal.DustAge = 1;
        _animals.Add(animal);
        return animal;
    }

    internal void ReconcileCount(int count)
    {
        while (_animals.Count < count) AddCalf(400, 1);
        if (count < _animals.Count) _animals.RemoveRange(count, _animals.Count - count);
    }

    public void Startle(Vector2f near, float radius)
    {
        foreach (var animal in _animals)
        {
            if (!animal.Alive || animal.IsPredator || (near - animal.Center).LengthSquared() > radius * radius) continue;
            Alarm(animal, near.X);
        }
    }

    private static void Alarm(WildAnimal animal, float x)
    {
        animal.Alarm = animal.IsCalf ? 1.55f : 1.15f;
        animal.Threat = x;
    }

    public bool Hit(WildAnimal animal, Vector2f impulse, int damage)
    {
        if (!animal.Alive || damage <= 0 || animal.Grace > 0) return false;
        animal.Health = Math.Max(0, animal.Health - damage);
        animal.Grace = .38f;
        animal.Impact = 1;
        float direction = impulse.X > 0 ? 1 : impulse.X < 0 ? -1 : -animal.Facing;
        var strength = animal.IsCalf ? .95f : animal.IsPredator ? .80f : .34f;
        float kick = Math.Clamp(Math.Abs(impulse.X) * strength, 105, 475);
        animal.Velocity = new(direction * kick, Math.Clamp(impulse.Y * strength + 94f, 86, 290));
        animal.Set(animal.Alive ? WildAction.Recoil : WildAction.Fallen, animal.Alive ? .28f : 1.65f);
        animal.Rest = .52f;
        animal.Threat = animal.Position.X - direction * 80;
        if (!animal.IsPredator)
            Startle(new(animal.Threat, animal.Center.Y), 420);
        Dust(animal);
        return true;
    }

    public void Step(float dt, Vector2f player, bool attacking)
    {
        if (dt <= 0) return;
        if (attacking) Startle(player, 154);
        // A horn impact can open a pen and append a calf. New arrivals start on the next tick.
        int count = _animals.Count;
        for (int i = 0; i < count; i++)
        {
            var a = _animals[i];
            if (!a.Alive && a.TimeLeft <= 0) continue;
            a.Clock += dt;
            a.DustAge += dt;
            a.TimeLeft = Math.Max(0, a.TimeLeft - dt);
            a.Rest = Math.Max(0, a.Rest - dt);
            a.Alarm = Math.Max(0, a.Alarm - dt);
            a.Grace = Math.Max(0, a.Grace - dt);
            a.HopDelay = Math.Max(0, a.HopDelay - dt);
            a.Impact = Math.Max(0, a.Impact - dt * 5.8f);
            a.Landing = Math.Max(0, a.Landing - dt * 6);
            float desired = Intent(a, player);
            if (a.Chill > 0) { a.Chill -= dt; desired *= .15f; }
            Move(a, desired, dt);
            if (!a.Attacking) continue;
            a.StrikeDelay -= dt;
            if (a.StrikeDelay > 0 || (a.IsPredator && a.HasStruck)) continue;
            a.StrikeDelay = .15f;
            a.HasStruck = true;
            var center = a.Center + new Vector2f(a.Facing * (a.IsPredator ? 56 : 78), a.IsPredator ? 2 : -7);
            float radius = a.IsPredator ? 25 : 34;
            int damage = a.IsPredator ? 3 : 5;
            Strike?.Invoke(a, center, radius, damage);
            for (int j = 0; j < count; j++)
            {
                var target = _animals[j];
                if (!target.Alive || a.IsPredator == target.IsPredator) continue;
                float reach = radius + target.Radius * .82f;
                if ((center - target.Center).LengthSquared() <= reach * reach)
                    Hit(target, new(a.Facing * (a.IsPredator ? 236 : 502), 183), damage);
            }
        }
    }

    private float Intent(WildAnimal a, Vector2f player)
    {
        if (!a.Alive) return 0;
        if (a.TimeLeft > 0)
        {
            switch (a.Action)
            {
                case WildAction.Recoil: return 0;
                case WildAction.Brace: return 0;
                case WildAction.Recover: return 0;
                case WildAction.Rush: return a.Facing * (a.IsPredator ? 380 : 478);
                case WildAction.Flee: return a.Facing * (a.IsCalf ? 344 : 292);
            }
        }
        else if (a.Action == WildAction.Brace)
        {
            a.Set(WildAction.Rush, a.IsPredator ? .19f : a.Called ? 2.1f : .86f);
            if (a.IsPredator)
            {
                a.Velocity = new(a.Facing * 222f, 111f);
                a.StrikeDelay = .096f;
            }
            Dust(a);
            return a.Facing * (a.IsPredator ? 380 : 478);
        }
        else if (a.Action == WildAction.Rush)
        {
            a.Set(WildAction.Recover, a.IsPredator ? .60f : .49f);
            a.Rest = a.IsPredator ? .99f : 2.7f;
            Dust(a);
            return 0;
        }
        else if (a.Action == WildAction.Recoil && (a.IsCalf || (a.IsPredator && a.Health <= 5)))
        {
            return Flee(a, a.Threat, 1.20f);
        }

        var x = a.Position.X;
        if (a.Owner >= 0)
        {
            if (a.Stay || Math.Abs(x - a.Handler.X) < 90)
            {
                a.Set(WildAction.Graze);
                return 0;
            }
            Face(a, a.Handler.X);
            a.Set(WildAction.Sprint);
            return a.Facing * Math.Min(520, Math.Abs(x - a.Handler.X) * 3);
        }
        if (a.IsPredator)
        {
            var prey = player;
            float best = Math.Abs(x - player.X) - 76;
            foreach (var other in _animals)
            {
                if (!other.Alive || !other.IsCalf) continue;
                var dist = Math.Abs(other.Position.X - x);
                if (dist >= best) continue;
                best = dist;
                prey = other.Center;
            }
            float gap = Math.Abs(prey.X - x);
            if (gap > 1020) return Wander(a);
            Face(a, prey.X);
            if (gap is >= 66 and < 119 && Math.Abs(a.Center.Y - prey.Y) < 85 && a.Rest <= 0)
                return Brace(a, BiteTell);
            a.Set(gap > 515 ? WildAction.Stalk : WildAction.Sprint);
            if (gap < 78) return -a.Facing * 51;
            return a.Facing * (gap > 515 ? 76 : 265);
        }

        float danger = 415;
        float threat = x;
        foreach (var other in _animals)
        {
            if (!other.Alive || !other.IsPredator || other.Action == WildAction.Flee) continue;
            float dist = Math.Abs(other.Position.X - x);
            if (dist >= danger) continue;
            danger = dist;
            threat = other.Position.X;
        }
        if (a.Parent is { } parent)
        {
            if (danger < 350) return Flee(a, threat, .85f);
            if (a.Alarm > 0) return Flee(a, a.Threat, .75f);
            if (!parent.Alive) return Wander(a);
            var destination = parent.Position.X - parent.Facing * (66 + a.Order * 66);
            float margin = Math.Min(38, (_right - _left) * .25f);
            destination = Math.Clamp(destination, _left + margin, _right - margin);
            var gap = Math.Abs(destination - x);
            if (gap < 26) { a.Set(WildAction.Graze); return 0; }
            Face(a, destination);
            a.Set(gap > 135 ? WildAction.Sprint : WildAction.Walk);
            return a.Facing * Math.Clamp(gap * 2.3f, 30, 333);
        }
        if (a.IsCalf)
        {
            if (danger < 350 || a.Alarm > 0) return Flee(a, danger < 350 ? threat : a.Threat, .85f);
            return Wander(a);
        }
        if (danger < 380 || a.Alarm > 0)
        {
            var source = danger < 380 ? threat : a.Threat;
            if (a.Rest > 0) return Flee(a, source, .63f);
            Face(a, source);
            foreach (var other in _animals)
                if (other.Parent == a) Alarm(other, source);
            return Brace(a, HornTell);
        }
        return Wander(a);
    }

    private static float Brace(WildAnimal a, float time)
    {
        a.Set(WildAction.Brace, time);
        Dust(a);
        return 0;
    }

    private float Flee(WildAnimal a, float source, float time)
    {
        a.Facing = source > a.Position.X ? -1 : 1;
        if (a.Position.X < _left + 110) a.Facing = 1;
        if (a.Position.X > _right - 110) a.Facing = -1;
        a.Set(WildAction.Flee, time);
        if (a.IsCalf && a.HopDelay <= 0 && a.Position.Y <= a.Ground + 2)
        {
            a.HopDelay = 1.21f;
            a.Velocity = new(a.Velocity.X, 212 + 32 * a.Order);
            Dust(a);
        }
        return a.Facing * 302;
    }

    private static void Face(WildAnimal a, float x)
    {
        if (Math.Abs(x - a.Position.X) > 4) a.Facing = x < a.Position.X ? -1 : 1;
    }

    private float Wander(WildAnimal a)
    {
        if (a.Destination > 0 && MathF.Abs(a.Position.X - a.Destination) > 240)
        {
            Face(a, a.Destination);
            a.Set(WildAction.Walk);
            return a.Facing * 61;
        }
        if (a.Position.X < _left + 140) a.Facing = 1;
        if (a.Position.X > _right - 140) a.Facing = -1;
        bool walk = a.Clock % 5.1f > 2.55f;
        a.Set(walk ? WildAction.Walk : WildAction.Graze);
        return walk ? a.Facing * 48 : 0;
    }

    private void Move(WildAnimal a, float desired, float dt)
    {
        var vx = a.Velocity.X;
        var acceleration = a.Attacking ? 3200 : a.Action == WildAction.Recoil || !a.Alive ? 690 : 1470;
        vx += Math.Clamp(desired - vx, -acceleration * dt, acceleration * dt);
        float x = a.Position.X + vx * dt;
        var limit = Math.Min(a.Radius, (_right - _left) * .25f);
        if (x < _left + limit || x > _right - limit)
        {
            x = Math.Clamp(x, _left + limit, _right - limit);
            vx = 0;
            a.Facing = x < (_left + _right) / 2 ? 1 : -1;
            if (a.Attacking) { a.Set(WildAction.Recover, .42f); a.Rest = 1.4f; }
        }
        float vy = a.Velocity.Y - Gravity * dt;
        float y = a.Position.Y + vy * dt;
        float floor = _floor(x);
        if (floor > a.Ground + 12 && a.Position.Y < floor - 5)
        {
            x = a.Position.X;
            vx = 0;
            if (a.Position.Y <= a.Ground && floor - a.Ground < 102) vy = 548;
            floor = a.Ground;
        }
        a.Ground = floor;
        if (y <= floor && vy <= 0)
        {
            if (vy < -120) { a.Landing = 1; Dust(a); }
            y = floor;
            vy = 0;
        }
        a.Velocity = new(vx, vy);
        a.Position = new(x, y);
        a.Phase += Math.Abs(vx) * dt * MathF.Tau / (a.IsCalf ? 75 : a.IsPredator ? 101 : 139);
        float lowering = a.Action switch
        {
            WildAction.Brace => 1,
            WildAction.Graze => a.IsPredator ? 0 : .69f + .20f * MathF.Sin(4 * a.Clock),
            WildAction.Rush when !a.IsPredator => 1,
            WildAction.Stalk => .49f,
            _ => 0
        };
        a.Crouch += (lowering - a.Crouch) * Math.Min(1, 11 * dt);
        a.Hurry += (Math.Min(1, Math.Abs(vx) / 172) - a.Hurry) * Math.Min(1, 14 * dt);
        if (a.DustAge > .17f && Math.Abs(vx) > 147 && y == floor) Dust(a);
    }

    private static void Dust(WildAnimal a)
    {
        a.DustAge = 0;
        a.DustX = a.Position.X - a.Facing * a.Radius * .70f;
        a.DustY = a.Ground;
        a.DustSign = a.Facing;
    }
}
