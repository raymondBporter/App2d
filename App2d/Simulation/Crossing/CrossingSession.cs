using App2d.Core.Input;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;
using System.Text.Json;
using Hero = App2d.Simulation.Player.Player;

namespace App2d.Simulation.Crossing;

/// <summary>Only the authority advances trade, loot, spell effects and shared physics.
/// Additional actors run the same traversal controller on the same immutable ground.</summary>
internal sealed partial class CrossingSession : IDisposable
{
    private const float Dt = World.TickSeconds;
    private readonly World _world;
    private readonly CrossingLink? _link;
    private readonly string? _path;
    private readonly Dictionary<int, World> _guests = [];
    private readonly Dictionary<int, Walker> _walkers = [];
    private bool _disposed, _canSave = true;
    private float _saveCountdown = 12;
    private string _saveNotice = "";
    private int _saveAge;
    private sealed class Walker
    {
        public float Cooldown, Frost, Morph, Rockfall, Call, Gravity;
        public PlayerCommand Previous;
        public Stone? Held;
        public float Charge;
    }

    public Settlement Village { get; } = new();
    public MatterField Matter { get; } = new();
    public Frontier Wilds => _world.Wilds!;
    public Hero Player => _world.Player;
    public int LocalId => Math.Max(0, _link?.LocalId ?? 0);
    public bool Authority => _link is not { IsHost: false };
    public bool BagOpen { get; private set; }
    public bool ShowMap { get; private set; }
    public bool Inspect { get; private set; }
    public string Network => _link?.Status ?? "Solo";
    public bool Morphed => WalkerFor(LocalId).Morph > 0;
    public bool IsOnline => _link != null;
    public string Message => _saveAge > 0 ? _saveNotice : Village.Notice(LocalId);
    public event Action<Vector2f, WildCue, float>? Sound;

    public CrossingSession(World world, CrossingLink? link = null, string? path = null)
    {
        _world = world;
        _link = link;
        _path = Authority ? path : null;
        if (world.Wilds == null || !world.Setup.Crossing) throw new ArgumentException("Crossing world required.", nameof(world));
        Wilds.Replica = !Authority;
        Village.Surface = Matter.Surface;
        Matter.Drop += Village.SpawnDrop;
        Matter.Impact += OnImpact;
        if (Authority) Wilds.Herd.Strike += OnHorns;
        _ = Village.Pack(0);
        Load();
    }

    private Walker WalkerFor(int id)
    {
        if (!_walkers.TryGetValue(id, out var w)) _walkers[id] = w = new();
        return w;
    }

    // Actions are edge triggered and never repeat on dropped input. All purchases use host inventory and position.
    internal int CaptureAction(InputState input)
    {
        if (input.IsSuppressed) return 0;
        bool Press(Keys k) => input.Keyboard.WasPressed(k);
        if (Press(Keys.Tab)) { BagOpen = !BagOpen; ShowMap = false; }
        if (Press(Keys.M)) { ShowMap = !ShowMap; BagOpen = false; }
        if (Press(Keys.F8) && Authority) Save(true);
        if (Press(Keys.F9)) Inspect = !Inspect;
        if (Press(Keys.Back)) return 21;
        if (Press(Keys.F10)) return 22;
        if (Press(Keys.Insert)) return 23;
        if (Press(Keys.Z)) return 1;
        for (int i = 1; i <= 9; i++) if (Press(Keys.D0 + i)) return 1 + i;
        if (Press(Keys.D0)) return 18;
        if (Press(Keys.O)) return 19;
        if (Press(Keys.X)) return 20;
        if (Press(Keys.I)) return 11;
        if (Press(Keys.K)) return 12;
        if (Press(Keys.Y)) return 13;
        if (Press(Keys.U)) return 14;
        if (Press(Keys.J)) return 15;
        if (Press(Keys.N)) return 16;
        if (Press(Keys.L)) return 17;
        return 0;
    }

    private static CrossingInput Encode(PlayerCommand c, int action) =>
        new(c.MoveX, c.ClimbY, (c.JumpHeld ? 1 : 0) | (c.DashHeld ? 2 : 0) | (c.DownHeld ? 4 : 0) |
            (c.LeftWeaponHeld ? 8 : 0) | (c.RightWeaponHeld ? 16 : 0) | (c.GravityHeld ? 32 : 0) |
            (c.RallyHeld ? 64 : 0) | (c.RockfallHeld ? 128 : 0) | (c.Spell1Held ? 256 : 0) |
            (c.Spell2Held ? 512 : 0) | (c.Spell3Held ? 1024 : 0) | (c.Spell4Held ? 2048 : 0), action);

    private static PlayerCommand Decode(CrossingInput c)
    {
        bool Bit(int i) => (c.Buttons & i) != 0;
        return new(c.MoveX, c.MoveY, Bit(1), Bit(2), Bit(4), Bit(8), Bit(16), Bit(256),
            Bit(512), Bit(1024), Bit(2048), false, Bit(32), Bit(64), Bit(128));
    }

    public void Step(PlayerCommand command, int action = 0)
    {
        if (_saveAge > 0) _saveAge--;
        if (!Authority)
        {
            _link!.Send(Encode(command, action));
            _world.Step(Scale(command, LocalId));
            MoveAcross(Player, command, WalkerFor(LocalId));
            WalkerFor(LocalId).Previous = command;
            if (_link.Receive() is { } data) Receive(data);
            StepTracks();
            return;
        }

        Village.Frozen = Matter.Freeze > 0;
        Village.Flow = Matter.Flow;
        Village.WaterLevel = Matter.WaterLevel;
        Village.Step(Dt);
        Matter.Step(Dt, Wilds.Wind, Wilds.Storm);
        StepActor(0, _world, command, action);
        if (_link != null)
        {
            var ids = _link.GuestIds;
            foreach (var id in _guests.Keys.Where(id => !ids.Contains(id)).ToArray())
            {
                _guests[id].Dispose();
                _guests.Remove(id);
                if (WalkerFor(id).Held is { } rock) rock.Held = false;
                _walkers.Remove(id);
            }
            foreach (var id in ids)
            {
                if (!_guests.TryGetValue(id, out var guest))
                {
                    _guests[id] = guest = new World(_world.Setup with { Crossing = false, Wilds = false, SavedProgress = null });
                    var gear = EquipmentCatalog.CreateStarting();
                    guest.Arsenal.EquipWeapons(gear.Weapons);
                    guest.Arsenal.EquipSpells(gear.Spells);
                    guest.Player.Reset(new(320 + id * 37, 34));
                }
                var raw = _link.Read(id);
                StepActor(id, guest, Decode(raw), raw.Action);
            }
        }
        foreach (var d in Village.State.Drops)
            if (Matter.OverLift(d.X) && d.Y - 10 >= Matter.LiftY - 16 && d.Y - 10 <= Matter.LiftY + 3 && d.Vy <= 0)
                d.Y = Matter.LiftY + 10;
        StepLife();
        StepTracks();
        foreach (var stone in Wilds.Field.Stones)
        {
            if (stone.CanHit) Matter.Strike(stone.Center, stone.Velocity, stone.Radius);
            if (stone.Center.X is > 2816 and < 3328 && stone.Center.Y < Matter.WaterLevel)
                stone.Velocity *= 1 - (1 - stone.Profile.Buoyancy) * .07f;
        }
        if (_link != null && _guests.Count != 0 && _world.Tick % 3 == 0)
            _link.Publish(JsonSerializer.SerializeToUtf8Bytes(Capture()));
        _saveCountdown -= Dt;
        if (_saveCountdown <= 0) Save(false);
    }

    private PlayerCommand Scale(PlayerCommand c, int id)
    {
        var w = WalkerFor(id);
        var speed = Village.SpeedFactor(id) * (w.Frost > 0 ? .54f : 1);
        if (w.Morph > 0) speed = Math.Min(1, speed * 1.3f);
        return c with { MoveX = c.MoveX * speed };
    }

    private void StepActor(int id, World world, PlayerCommand c, int action)
    {
        var w = WalkerFor(id);
        var hero = world.Player;
        w.Cooldown = Math.Max(0, w.Cooldown - Dt);
        w.Morph = Math.Max(0, w.Morph - Dt);
        w.Gravity = Math.Max(0, w.Gravity - Dt);
        w.Frost = Math.Max(0, w.Frost - Dt);
        w.Rockfall = Math.Max(0, w.Rockfall - Dt);
        w.Call = Math.Max(0, w.Call - Dt);
        world.Step(Scale(c, id));
        MoveAcross(hero, c, w);
        Village.Observe(id, hero.Position);
        if (!hero.IsAlive && w.Held is { } held)
        {
            held.Held = false;
            w.Held = null;
            w.Charge = 0;
        }
        if (hero.IsAlive)
        {
            if (id != 0) GuestTools(w, hero, c);
            foreach (var body in Matter.Bodies)
            {
                if (!body.Active || body.Distance(hero.Position) > 22) continue;
                if (body.Burning || body.Shock > .05f)
                {
                    hero.TryTakeDamageFromX(body.Burning ? 2 : 3, body.X, 126, 218);
                    if (body.Shock > 0) w.Frost = .65f;
                }
                else if (body.Loose && body.Velocity.Length() * body.Profile.Mass > 11400 && body.Velocity.Length() > 310)
                    hero.TryTakeDamageFromX(3, body.X, 221, 227);
            }
            if (action is >= 11 and <= 17 or 21 or 22)
            {
                bool ok = Village.Act(id, hero.Position, action >= 21 ? (VillageAct)(action - 14) : (VillageAct)(action - 11));
                if (ok) Sound?.Invoke(hero.Position, action == 12 ? WildCue.Free : WildCue.Lift, 0);
            }
            if (action == 23)
            {
                var x = hero.Position.X;
                if (Village.Pack(id).Count("wood") < 2) Note(id, "Collect 2 timber to build");
                else if (!Matter.TryBuild(x)) Note(id, "Structure already here");
                else
                {
                    Village.TrySpend(id, "wood", 2);
                    Village.Gain(id, "Engineering", 3);
                    Note(id, x is >= 2600 and <= 3500 ? "Bridge repaired" : "Lift built   Board the deck");
                    Sound?.Invoke(hero.Position, WildCue.Free, .6f);
                }
            }
            if (action is 19 or 20) Companion(id, hero.Position, action == 19);
            if (action == 18)
            {
                w.Morph = w.Morph > 0 ? 0 : 9;
                Note(id, w.Morph > 0 ? "Glider form   Hold jump to soar" : "Back on foot");
                Sound?.Invoke(hero.Position, WildCue.Call, 0);
            }
            if (c.LeftWeaponHeld && !w.Previous.LeftWeaponHeld && action == 0) action = 1;
            if (action is >= 1 and <= 10 && w.Cooldown == 0)
                Cast(id, w, hero, c, (MatterPower)(action - 1));
        }
        foreach (var e in world.Events)
        {
            if (e is PlayerDied)
            {
                var pack = Village.Pack(id);
                int item = pack.Bag.FindIndex(count => count > 0);
                if (item >= 0 && Village.TrySpend(id, Settlement.Keys[item]))
                    Village.SpawnDrop(hero.Position, Settlement.Keys[item], 1);
            }
            if (e is not WeaponEvent impact) continue;
            MatterPower? power = impact switch
            {
                FireballImpact or FlamestrikeHit => MatterPower.Fire,
                ExplodeDetonated or MeteorImpact => MatterPower.Blast,
                LightningStruck or EnergyBoltImpact => MatterPower.Lightning,
                _ => null
            };
            if (power is { } effect) Matter.Cast(effect, impact.Position, hero.Facing);
        }
        w.Previous = c;
    }

    private void MoveAcross(Hero p, PlayerCommand c, Walker w)
    {
        if (!p.IsAlive) return;
        var feet = p.Feet;
        var v = p.Body.LinearVelocity;
        var next = Matter.Surface(feet.X, feet.Y);
        if (!c.DownHeld && next is { } top && feet.Y <= top + 1 && feet.Y >= top - 24 && v.Y <= 0)
        {
            p.Body.Position += new Vector2f(0, top - feet.Y);
            v = new(v.X, c.JumpHeld && !w.Previous.JumpHeld ? 735 : 0);
        }
        else if (feet.X is > 2816 and < 3328 && feet.Y < Matter.WaterLevel)
        {
            var depth = Math.Clamp((Matter.WaterLevel - feet.Y) / 50, 0, 1);
            v = new(v.X * .93f + Matter.Flow * .065f, v.Y * .82f + 39 * depth * Hero.Profile.Buoyancy);
            if (c.JumpHeld) v = new(v.X, 640);
            if (Matter.WaterCharge > 0 && Authority) p.TakeDamage(3, new(0, 340));
        }
        if (w.Gravity > 0 && p.Position.Y < 370) v = new(v.X, Math.Min(420, v.Y + 62));
        if (w.Morph > 0)
        {
            if (c.JumpHeld && p.Position.Y < 330) v = new(v.X, Math.Min(311, v.Y + 61));
            else v = new(v.X, Math.Max(v.Y, -108));
        }
        p.Body.LinearVelocity = v;
    }

    private void GuestTools(Walker w, Hero p, PlayerCommand c)
    {
        var field = Wilds.Field;
        if (c.RockfallHeld && !w.Previous.RockfallHeld && w.Rockfall == 0)
        { field.Rain(p.Position, p.Facing); w.Rockfall = 3; }
        if (c.RallyHeld && !w.Previous.RallyHeld && w.Call == 0 && Wilds.Herd.Rally(p.Position.X)) w.Call = 4;
        if (p.IsDashing) field.Kick(p.Position, 94, new(p.Facing * 750, 230));
        if (c.GravityHeld && w.Held == null)
        {
            w.Held = field.Stones.Where(s => !s.Held && (s.Center - p.Position).Length() < StoneField.GrabRange)
                .MinBy(s => (s.Center - p.Position).LengthSquared());
            if (w.Held != null) w.Held.Held = true;
        }
        if (w.Held is not { } rock) return;
        w.Charge = Math.Min(1, w.Charge + Dt / .78f);
        rock.Center = Vector2f.Lerp(rock.Center, p.Position + new Vector2f(p.Facing * 67, 30 + c.ClimbY * 31), .31f);
        rock.Velocity = default;
        if (c.GravityHeld) return;
        rock.Held = false;
        float angle = .15f + .63f * c.ClimbY;
        rock.Velocity = new Vector2f(MathF.Cos(angle) * p.Facing, MathF.Sin(angle)) * (650 + 540 * w.Charge);
        rock.Flux = 1;
        w.Charge = 0;
        w.Held = null;
    }

    private void Cast(int id, Walker walker, Hero hero, PlayerCommand c, MatterPower power)
    {
        var chop = power == MatterPower.Chop;
        walker.Cooldown = chop ? .21f : .39f;
        var pos = hero.Position + new Vector2f(hero.Facing * (chop ? 61 : 142), c.ClimbY * 91);
        Matter.Cast(power, pos, hero.Facing);
        Sound?.Invoke(pos, chop ? WildCue.Hit : power == MatterPower.Blast ? WildCue.Thunder : WildCue.Throw, chop ? .72f : 1.18f);
        if (chop)
        {
            var prop = Matter.Bodies.Where(b => b.Active && b.Distance(pos) < 85).MinBy(b => b.Distance(pos));
            if (prop != null) Village.Gain(id, prop.Kind == MatterKind.Vein ? "Mining" : "Forestry");
        }
        if (power == MatterPower.Gravity) walker.Gravity = .64f;
        if (power is MatterPower.Blast or MatterPower.Wind or MatterPower.Gravity)
            Wilds.Field.Kick(pos, 178, new(hero.Facing * (power == MatterPower.Gravity ? 88 : 680), power == MatterPower.Wind ? 172 : 638));
        foreach (var a in Wilds.Herd.Animals)
        {
            if (!a.Alive || a.IsCalf || (a.Center - pos).LengthSquared() > (chop ? 8100 : 22500)) continue;
            if (power == MatterPower.Gravity) a.Velocity = new(a.Velocity.X, 655);
            else if (power == MatterPower.Slow || power == MatterPower.Ice) a.Chill = 2.2f;
            else if (power != MatterPower.Earth && a.Owner != id)
            {
                var impulse = new Vector2f((power == MatterPower.Pull ? -1 : 1) * hero.Facing * 482, 214);
                if (Wilds.Herd.Hit(a, impulse, power is MatterPower.Blast or MatterPower.Lightning ? 6 : 2))
                    Village.Gain(id, "Hunting");
            }
        }
    }

    private void Note(int id, string text)
    {
        var info = Village.Pack(id);
        info.Message = text;
        info.MessageUntil = Village.State.Clock + 2.5f;
    }

    private long _lastImpactSound = -1;
    private void OnImpact(Vector2f pos, float strength)
    {
        if (strength >= 3)
        {
            Wilds.Herd.Startle(pos, 680);
            Wilds.Field.Kick(pos, 160, new(401, 445));
            foreach (var a in Wilds.Herd.Animals)
                if (a.Alive && !a.IsCalf && (pos - a.Center).LengthSquared() < 156 * 156)
                    Wilds.Herd.Hit(a, new(a.Center.X < pos.X ? -617 : 617, 311), 5);
            Recoil(Player);
            foreach (var guest in _guests.Values) Recoil(guest.Player);
            void Recoil(Hero hero)
            {
                if ((hero.Position - pos).Length() < 125)
                    hero.TryTakeDamageFromX(5, pos.X, 337, 304);
            }
        }
        // A single blast can scatter a dozen pieces in one tick. Play one impact for the group.
        if (_lastImpactSound == _world.Tick || (Player.Position - pos).Length() >= 720) return;
        _lastImpactSound = _world.Tick;
        Sound?.Invoke(pos, WildCue.Bounce, Math.Clamp(strength, .27f, 2.1f));
    }

    private void OnHorns(WildAnimal animal, Vector2f point, float radius, int damage)
    {
        if (!animal.IsPredator) Matter.Strike(point, new(animal.Facing * 734, 190), radius);
        foreach (var (id, world) in _guests)
            if (animal.Owner != id && (world.Player.Position - point).Length() < radius + 23)
                world.Player.TryTakeDamageFromX(damage, animal.Center.X, 380, 264);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Save(false);
        Matter.Drop -= Village.SpawnDrop;
        Matter.Impact -= OnImpact;
        Wilds.Herd.Strike -= OnHorns;
        foreach (var peer in _guests.Values) peer.Dispose();
    }
}
