using App2d.Simulation.Wilds;
using System.Text.Json;

namespace App2d.Simulation.Crossing;

internal readonly record struct ActorFrame(int Id, float X, float Y, float Vx, float Vy, float Face,
    int Health, float Morph, bool Attack, bool Guard);
internal readonly record struct RockFrame(float X, float Y, float Vx, float Vy, float Radius, float Angle, float Flux, bool Held);
internal readonly record struct AnimalFrame(float X, float Y, float Vx, float Vy, int Face, int Health,
    WildAction Action, float Phase, float Time, float Left, int Owner, int Trust, int Coat, bool Stay,
    bool Harvested, float Hunger, float Crouch, float Hurry, float Chill);
internal sealed record RiverState(int Version, float Clock, SettlementState Village, MatterSnapshot Matter,
    AnimalFrame[] Animals, RockFrame[] Stones, ActorFrame[] Actors, int Generation);

internal sealed partial class CrossingSession
{
    private ActorFrame[] _others = [];
    public IEnumerable<ActorFrame> Others => Authority ?
        _guests.Select(pair => Frame(pair.Key, pair.Value)) : _others.Where(a => a.Id != LocalId);
    private ActorFrame Frame(int id, World world)
    {
        var p = world.Player;
        var w = WalkerFor(id);
        return new(id, p.Position.X, p.Position.Y, p.Body.LinearVelocity.X, p.Body.LinearVelocity.Y,
            p.Facing, p.Health.Current, w.Morph, world.Arsenal.IsMeleeAttackActive, w.Previous.RightWeaponHeld);
    }

    private RiverState Capture()
    {
        var animals = Wilds.Herd.Animals.Select(a => new AnimalFrame(a.Position.X, a.Position.Y, a.Velocity.X,
            a.Velocity.Y, a.Facing, a.Health, a.Action, a.Phase, a.Clock, a.TimeLeft, a.Owner, a.Trust,
            a.Coat, a.Stay, a.Harvested, a.Hunger, a.Crouch, a.Hurry, a.Chill)).ToArray();
        var rocks = Wilds.Field.Stones.Select(r => new RockFrame(r.Center.X, r.Center.Y, r.Velocity.X,
            r.Velocity.Y, r.Radius, r.Angle, r.Flux, _link != null && r.Held)).ToArray();
        return new(1, Wilds.Time, Village.Capture(), Matter.Capture(), animals, rocks, [Frame(0, _world), .. Others], _generation);
    }

    private void Restore(RiverState state, bool loading)
    {
        if (state.Version != 1 || !float.IsFinite(state.Clock) || state.Animals.Length is < 14 or > 32 ||
            state.Stones.Length is < 11 or > 21 || state.Actors.Length is < 1 or > 4 ||
            state.Village.Ready.Length != Settlement.Sites.Length ||
            state.Village.Players.Values.Any(p => p.Bag.Length != Settlement.Keys.Length))
            throw new InvalidDataException("Unsupported crossing state.");
        Matter.Restore(state.Matter);
        Village.Restore(state.Village);
        Wilds.Time = state.Clock;
        _generation = state.Generation;
        Wilds.Herd.ReconcileCount(state.Animals.Length);
        for (int i = 0; i < state.Animals.Length; ++i)
        {
            var a = Wilds.Herd.Animals[i];
            var s = state.Animals[i];
            a.Position = new(s.X, s.Y);
            a.Velocity = new(s.Vx, s.Vy);
            a.Health = s.Health;
            a.Action = s.Action;
            a.Facing = s.Face;
            a.Clock = s.Time;
            a.TimeLeft = s.Left;
            a.Phase = s.Phase;
            a.Owner = s.Owner;
            a.Trust = s.Trust;
            a.Coat = s.Coat;
            a.Stay = s.Stay;
            a.Harvested = s.Harvested;
            a.Hunger = s.Hunger;
            a.Crouch = s.Crouch;
            a.Hurry = s.Hurry;
            a.Chill = s.Chill;
        }
        Wilds.Field.SyncRocks(state.Stones);
        if (loading) foreach (var rock in Wilds.Field.Stones) rock.Held = false;
        _others = state.Actors;
        foreach (var p in state.Actors)
        {
            if (p.Id != LocalId) continue;
            var target = new Vector2f(p.X, p.Y);
            if (loading) Player.Reset(target, Math.Max(1, p.Health));
            else
            {
                var err = (Player.Position - target).Length();
                if (err > 60 || !Player.IsAlive && p.Health > 0) Player.Reset(target, Math.Max(1, p.Health));
                else if (err > 1) Player.Body.Position = Vector2f.Lerp(Player.Position, target, .35f);
                if (p.Health > 0) Player.Health.Reset(p.Health);
                else if (Player.IsAlive) Player.TakeDamage(Player.Health.Current, default);
            }
            if (loading || (Player.Position - target).Length() < 1)
                Player.Body.LinearVelocity = new(p.Vx, p.Vy);
            WalkerFor(p.Id).Morph = p.Morph;
        }
    }

    private void Receive(byte[] bytes)
    {
        try
        {
            if (JsonSerializer.Deserialize<RiverState>(bytes) is { } packet) Restore(packet, false);
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
        {
            Report("Incompatible world snapshot");
        }
    }

    private void Report(string text)
    {
        _saveNotice = text;
        _saveAge = 155;
    }

    private void Load()
    {
        if (_path == null || !File.Exists(_path)) return;
        try
        {
            var state = JsonSerializer.Deserialize<RiverState>(File.ReadAllBytes(_path)) ?? throw new InvalidDataException();
            Restore(state, true);
            Report("Journey resumed");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException
            or ArgumentException or NullReferenceException)
        {
            _canSave = false;
            Report("Save unreadable. Original kept.");
        }
    }

    private void Save(bool manual)
    {
        _saveCountdown = 12;
        if (_path == null || !_canSave) return;
        var temp = _path + ".new-" + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(Capture()));
            File.Move(temp, _path, true);
            if (manual) Report("Journey saved");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Report("Save failed. Check the save folder.");
        }
    }
}
