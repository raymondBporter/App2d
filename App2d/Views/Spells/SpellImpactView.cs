using App2d.Core;
using App2d.Core.Library.Effects;
using App2d.Core.Library.Effects.Spells;
using App2d.Core.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Effects;

namespace App2d.Views.Spells;

/// <summary>Targeted effects, including the heat that lingers after a flame pillar disappears.</summary>
internal sealed class SpellImpactView
{
    private readonly TimedEffects<(Vector2f Position, EntityId2D Target)> _bursts = new();
    private readonly TimedEffects<(Vector2f Position, bool Hit, int Seed)> _lightning = new();
    private readonly TimedEffects<(Vector2f Position, Vector2f Ground, bool Hit)> _pillars = new();
    private readonly TimedEffects<EntityId2D> _burns = new();
    private readonly TimedEffects<(Vector2f Position, bool Hit)> _poison = new();
    private int _seed;

    public void Apply(WorldEvent cue)
    {
        switch (cue)
        {
            case ExplodeFizzled fizzle:
                _bursts.Add((fizzle.Position, default), ExplodeArt.FizzleSeconds);
                break;
            case ExplodeDetonated burst:
                _bursts.Add((burst.Position, burst.TargetId), ExplodeArt.ExplosionSeconds);
                break;
            case LightningStruck bolt:
                _lightning.Add((bolt.Position, bolt.TargetId.IsValid, ++_seed), LightningArt.ImpactSeconds(bolt.TargetId.IsValid));
                break;
            case FlamestrikeHit flame:
                var hit = flame.TargetId.IsValid;
                _pillars.Add((flame.Position, flame.GroundPosition, hit), FlamestrikeArt.ImpactSeconds(hit));
                if (hit) _burns.Add(flame.TargetId, FlamestrikeArt.BurnSeconds);
                break;
            case PoisonCast poison:
                _poison.Add((poison.Position, poison.TargetId.IsValid), PoisonArt.ImpactSeconds(poison.TargetId.IsValid));
                break;
        }
    }

    public void Advance(float dt)
    {
        _bursts.Advance(dt);
        _lightning.Advance(dt);
        _pillars.Advance(dt);
        _burns.Advance(dt);
        _poison.Advance(dt);
    }

    public float BurnHeatOn(EntityId2D target, SpellState spells)
    {
        if (!target.IsValid) return 0;
        var heat = 0f;
        foreach (var charge in spells.ExplodeCharges.AsSpan())
            if (charge.TargetId == target) heat = MathF.Max(heat, .24f + .52f * charge.FuseProgress);
        for (var i = 0; i < _bursts.Count; i++)
        {
            var (burst, fade) = _bursts[i];
            if (burst.Target == target) heat = MathF.Max(heat, fade);
        }
        for (var i = 0; i < _burns.Count; i++)
        {
            var (burn, fade) = _burns[i];
            if (burn == target) heat = MathF.Max(heat, .85f * fade);
        }
        return heat;
    }

    public void Draw(ICanvas2D canvas, float clock)
    {
        for (var i = 0; i < _bursts.Count; i++)
        {
            var (burst, fade) = _bursts[i];
            ExplodeArt.DrawImpact(canvas, burst.Position, burst.Target.IsValid, fade);
        }
        for (var i = 0; i < _lightning.Count; i++)
        {
            var (bolt, fade) = _lightning[i];
            LightningArt.DrawImpact(canvas, bolt.Position, bolt.Hit, bolt.Seed, fade, clock);
        }
        for (var i = 0; i < _pillars.Count; i++)
        {
            var (flame, fade) = _pillars[i];
            FlamestrikeArt.DrawImpact(canvas, flame.Position, flame.Ground, flame.Hit, fade, clock);
        }
        for (var i = 0; i < _poison.Count; i++)
        {
            var (poison, fade) = _poison[i];
            PoisonArt.DrawImpact(canvas, poison.Position, poison.Hit, fade);
        }
    }

    public void Reset()
    {
        _bursts.Clear();
        _lightning.Clear();
        _pillars.Clear();
        _burns.Clear();
        _poison.Clear();
        _seed = 0;
    }
}
