using App2d.Simulation.Wilds;

namespace App2d.Simulation.Crossing;

internal sealed partial class CrossingSession
{
    private int _generation;
    internal readonly record struct Track(float X, float Y, float Age, bool Blood, int Facing);
    internal List<Track> Trail { get; } = [];

    private void Companion(int id, Vector2f point, bool feed)
    {
        var list = Wilds.Herd.Animals;
        if (!feed)
        {
            var pet = list.Where(a => a.Alive && a.Owner == id).MinBy(a => (a.Center - point).LengthSquared());
            if (pet == null) { Note(id, "Feed a grazing animal with O first"); return; }
            pet.Stay = !pet.Stay;
            Note(id, pet.Stay ? "Staying here" : "Following you");
            return;
        }
        var target = list.Where(a => a.Alive && !a.IsPredator && (a.Owner == -1 || a.Owner == id))
            .MinBy(a => (a.Center - point).LengthSquared());
        if (target == null || (target.Center - point).Length() > 174)
        {
            Note(id, "Move closer to a grazer");
            return;
        }
        if (!Village.TrySpend(id, "grain") && !Village.TrySpend(id, "leaf"))
        {
            Note(id, "Find grain or herbs first");
            return;
        }
        target.Trust++;
        target.Hunger = 0;
        target.Health = Math.Min(target.MaximumHealth, target.Health + 3);
        Village.Gain(id, "Taming", 2);
        if (target.Trust >= 2)
        {
            target.Owner = id;
            target.Stay = false;
            target.Alarm = 0;
            target.Set(WildAction.Graze);
            Note(id, "Bonded   X  Stay or follow");
        }
        else Note(id, "Trust  1 / 2    Feed again");
        Sound?.Invoke(point, WildCue.Free, 0);
    }

    // Derive short-lived prints locally from the movements synchronized by the host.
    private void StepTracks()
    {
        for (int i = Trail.Count - 1; i >= 0; --i)
        {
            var t = Trail[i];
            if (t.Age > (Wilds.Storm > .5f ? .6f : 3.6f)) Trail.RemoveAt(i);
            else Trail[i] = t with { Age = t.Age + Dt };
        }
        foreach (var a in Wilds.Herd.Animals)
        {
            if (!a.Alive) continue;
            a.Scent -= Dt;
            if (a.Scent <= 0 && MathF.Abs(a.Velocity.X) > 79 && Trail.Count < 160)
            {
                Trail.Add(new(a.Position.X, Math.Max(0, a.Ground) + 2, 0, a.Health < a.MaximumHealth, a.Facing));
                a.Scent = .22f;
            }
        }
    }

    private void StepLife()
    {
        var animals = Wilds.Herd.Animals;
        foreach (var a in animals)
        {
            if (!a.Alive)
            {
                if (!a.Harvested)
                {
                    a.Harvested = true;
                    Village.SpawnDrop(a.Center, "hide", a.IsCalf ? 1 : 2);
                    foreach (var predator in animals)
                        if (predator.IsPredator && predator.Alive) predator.Destination = a.Center.X;
                }
                continue;
            }
            if (a.Owner >= 0)
            {
                if (a.Owner == 0) a.Handler = Player.Position;
                else if (_guests.TryGetValue(a.Owner, out var guest)) a.Handler = guest.Player.Position;
                else a.Handler = a.Position;
            }
            a.Hunger = Math.Clamp(a.Hunger + (a.Action == WildAction.Graze ? -.085f : .016f) * Dt, 0, 1);
            if (!a.IsCalf && !a.IsPredator)
            {
                float region = a.Clock % 95 < 47 ? 1 : -1;
                a.Destination = Math.Clamp((a.Position.X < 3000 ? 1580 : 5500) + region * 693, 820, 6500);
                if (a.Hunger > .65f) a.Destination = a.Position.X < 3000 ? 700 : 5350;
            }
            if (a.IsPredator && Village.State.TrapAt >= 0 && MathF.Abs(a.Position.X - Settlement.Sites[4].X) < 37)
            {
                a.Chill = 2.8f;
                a.Velocity = default;
            }
        }
        if (animals.Count < 26 && Wilds.Time > (_generation + 1) * 42)
        {
            _generation++;
            var pair = animals.Where(a => a.Alive && !a.IsCalf && !a.IsPredator && a.Hunger < .8f)
                .OrderBy(a => a.Position.X).ToArray();
            for (var i = 1; i < pair.Length; ++i)
            {
                if (pair[i].Position.X - pair[i - 1].Position.X > 1040) continue;
                var newborn = Wilds.Herd.AddCalf(pair[i].Position.X, -1);
                newborn.Coat = _generation % 4 == 0 ? 1 : pair[i - 1].Coat;
                break;
            }
        }
    }
}
