using App2d.Cast.Effects;
using App2d.Cast.Effects.Spells;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Effects;

namespace App2d.Views.Spells;

internal sealed class CastView
{
    private readonly TimedEffects<(Vector2f Position, bool Small)> _pulses = new();
    private float _cancel;

    public void Apply(WorldEvent cue)
    {
        if (cue is HealCompleted heal)
        {
            var small = heal.Spell == SpellId.Heal;
            _pulses.Add((heal.Position + new Vector2f(0, 8), small), HealingArt.PulseSeconds(small));
        }
        else if (cue is HealCancelled)
        {
            _cancel = HealingArt.CancelSeconds;
        }
    }

    public void Advance(float dt)
    {
        _pulses.Advance(dt);
        _cancel = Math.Max(0, _cancel - dt);
    }

    public static void DrawCharge(Renderer2D renderer, PlayerState state, float clock)
    {
        var progress = state.Spells.CastProgress;
        if (progress <= 0) return;
        var center = state.Pose.TransformPoint(new(7 + 9 * progress, 8));
        DrawCharge(renderer, state.Spells, center, state.Facing < 0, clock);
    }

    public static void DrawCharge(Renderer2D renderer, SpellState spells, Vector2f center, bool mirror, float clock)
    {
        var progress = spells.CastProgress;
        switch (spells.ActiveSpell)
        {
            case SpellId.EnergyBolt: EnergyBoltArt.DrawCast(renderer, center, progress, mirror); break;
            case SpellId.Fireball: FireballArt.DrawCast(renderer, center, progress); break;
            case SpellId.Explode: ExplodeArt.DrawCast(renderer, center, progress); break;
            case SpellId.Lightning: LightningArt.DrawCast(renderer, center, progress, mirror, clock); break;
            case SpellId.Flamestrike: FlamestrikeArt.DrawCast(renderer, center, progress, clock); break;
            case SpellId.Poison: PoisonArt.DrawCast(renderer, center, progress, clock); break;
            case SpellId.MeteorSwarm: MeteorArt.DrawCast(renderer, center, progress, clock); break;
        }
    }

    public void DrawHealing(Renderer2D renderer, SpellState spells, Vector2f center, float clock)
    {
        if (spells.IsHealing)
            HealingArt.DrawCast(renderer, center, spells.ActiveSpell == SpellId.Heal, Realf.Clamp01(spells.HealProgress), clock);
        for (var i = 0; i < _pulses.Count; i++)
        {
            var (pulse, fade) = _pulses[i];
            HealingArt.DrawPulse(renderer, pulse.Position, pulse.Small, fade);
        }
        if (_cancel > 0) HealingArt.DrawCancel(renderer, center, _cancel / HealingArt.CancelSeconds);
    }

    public void Reset()
    {
        _pulses.Clear();
        _cancel = 0;
    }
}
