using App2d.Cast.Effects.Spells;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Effects;

namespace App2d.Views.Spells;

/// <summary>Moving shots come from the current frame. Each confirmed impact can outlive its shot.</summary>
internal sealed class SpellProjectileView
{
    private readonly TimedEffects<Vector2f> _bolts = new();
    private readonly TimedEffects<Vector2f> _fireballs = new();
    private readonly TimedEffects<Vector2f> _rifts = new();
    private readonly TimedEffects<Vector2f> _meteors = new();

    public void Apply(WorldEvent cue)
    {
        switch (cue)
        {
            case EnergyBoltImpact bolt: _bolts.Add(bolt.Position, EnergyBoltArt.ImpactSeconds); break;
            case FireballImpact fireball: _fireballs.Add(fireball.Position, FireballArt.ImpactSeconds); break;
            case MeteorSwarmCast swarm: _rifts.Add(swarm.SkyOrigin, MeteorArt.RiftSeconds); break;
            case MeteorImpact meteor: _meteors.Add(meteor.Position, MeteorArt.ImpactSeconds); break;
        }
    }

    public void Advance(float dt)
    {
        _bolts.Advance(dt);
        _fireballs.Advance(dt);
        _rifts.Advance(dt);
        _meteors.Advance(dt);
    }

    public void Draw(Renderer2D renderer, SpellState spells)
    {
        DrawFlights(renderer, spells);
        for (var i = 0; i < _bolts.Count; i++)
        {
            var (point, fade) = _bolts[i];
            EnergyBoltArt.DrawImpact(renderer, point, fade);
        }
        for (var i = 0; i < _fireballs.Count; i++)
        {
            var (point, fade) = _fireballs[i];
            FireballArt.DrawImpact(renderer, point, fade);
        }
    }

    public static void DrawFlights(Renderer2D renderer, SpellState spells)
    {
        foreach (var bolt in spells.EnergyBolts.AsSpan())
            EnergyBoltArt.DrawFlight(renderer, bolt.Position, bolt.Velocity);
        foreach (var fireball in spells.Fireballs.AsSpan())
            FireballArt.DrawFlight(renderer, fireball.Position, fireball.Velocity);
        foreach (var meteor in spells.Meteors.AsSpan())
            MeteorArt.DrawFlight(renderer, meteor.Position, meteor.Velocity);
        foreach (var shot in spells.ExplodeShots.AsSpan())
            ExplodeArt.DrawFlight(renderer, shot.Position, shot.Velocity);
        foreach (var charge in spells.ExplodeCharges.AsSpan())
            ExplodeArt.DrawCharge(renderer, charge.Position, charge.FuseProgress);
    }

    public void DrawMeteors(Renderer2D renderer)
    {
        for (var i = 0; i < _rifts.Count; i++)
        {
            var (point, fade) = _rifts[i];
            MeteorArt.DrawRift(renderer, point, fade);
        }
        for (var i = 0; i < _meteors.Count; i++)
        {
            var (point, fade) = _meteors[i];
            MeteorArt.DrawImpact(renderer, point, fade);
        }
    }

    public void Reset()
    {
        _bolts.Clear();
        _fireballs.Clear();
        _rifts.Clear();
        _meteors.Clear();
    }
}
