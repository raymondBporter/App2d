using App2d.Core.Library.Effects.Spells;
using App2d.Core.Rendering;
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
    private readonly TimedEffects<Vector2f> _shatters = new();

    public void Apply(WorldEvent cue)
    {
        switch (cue)
        {
            case EnergyBoltImpact bolt: _bolts.Add(bolt.Position, EnergyBoltArt.ImpactSeconds); break;
            case FireballImpact fireball: _fireballs.Add(fireball.Position, FireballArt.ImpactSeconds); break;
            case MeteorSwarmCast swarm: _rifts.Add(swarm.SkyOrigin, MeteorArt.RiftSeconds); break;
            case MeteorImpact meteor: _meteors.Add(meteor.Position, MeteorArt.ImpactSeconds); break;
            case RockShattered rock: _shatters.Add(rock.Position, .23f); break;
        }
    }

    public void Advance(float dt)
    {
        _bolts.Advance(dt);
        _fireballs.Advance(dt);
        _rifts.Advance(dt);
        _meteors.Advance(dt);
        _shatters.Advance(dt);
    }

    public void Draw(ICanvas2D canvas, SpellState spells)
    {
        DrawFlights(canvas, spells);
        for (var i = 0; i < _shatters.Count; i++)
        {
            var (point, fade) = _shatters[i];
            TelekinesisView.DrawShards(canvas, point, fade);
        }
        for (var i = 0; i < _bolts.Count; i++)
        {
            var (point, fade) = _bolts[i];
            EnergyBoltArt.DrawImpact(canvas, point, fade);
        }
        for (var i = 0; i < _fireballs.Count; i++)
        {
            var (point, fade) = _fireballs[i];
            FireballArt.DrawImpact(canvas, point, fade);
        }
    }

    public static void DrawFlights(ICanvas2D canvas, SpellState spells)
    {
        foreach (var bolt in spells.EnergyBolts.AsSpan())
            EnergyBoltArt.DrawFlight(canvas, bolt.Position, bolt.Velocity);
        foreach (var fireball in spells.Fireballs.AsSpan())
            FireballArt.DrawFlight(canvas, fireball.Position, fireball.Velocity);
        foreach (var rock in spells.ThrownRocks.AsSpan())
            TelekinesisView.DrawFlight(canvas, rock);
        foreach (var meteor in spells.Meteors.AsSpan())
            MeteorArt.DrawFlight(canvas, meteor.Position, meteor.Velocity);
        foreach (var shot in spells.ExplodeShots.AsSpan())
            ExplodeArt.DrawFlight(canvas, shot.Position, shot.Velocity);
        foreach (var charge in spells.ExplodeCharges.AsSpan())
            ExplodeArt.DrawCharge(canvas, charge.Position, charge.FuseProgress);
    }

    public void DrawMeteors(ICanvas2D canvas)
    {
        for (var i = 0; i < _rifts.Count; i++)
        {
            var (point, fade) = _rifts[i];
            MeteorArt.DrawRift(canvas, point, fade);
        }
        for (var i = 0; i < _meteors.Count; i++)
        {
            var (point, fade) = _meteors[i];
            MeteorArt.DrawImpact(canvas, point, fade);
        }
    }

    public void Reset()
    {
        _bolts.Clear();
        _fireballs.Clear();
        _rifts.Clear();
        _meteors.Clear();
        _shatters.Clear();
    }
}
