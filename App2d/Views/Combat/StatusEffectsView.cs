using App2d.Cast.Effects;
using App2d.Core;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;
using App2d.Views.Effects;
using System.Collections.Immutable;

namespace App2d.Views.Combat;

/// <summary>Shows the current status snapshot and plays tick bursts where they occurred.</summary>
public sealed class StatusEffectsView(IReadOnlyList<StatusState> active)
{
    private readonly TimedEffects<(Vector2f Position, StatusArt Art)> _tickBursts = new();
    private float _clock;

    public void Apply(IReadOnlyList<WorldEvent> events)
    {
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is not StatusEffectTicked ticked) continue;
            var art = StatusArt.For(ticked.Kind);
            _tickBursts.Add((ticked.Position, art), art.TickSeconds);
        }
    }

    public void Advance(float dt)
    {
        _clock += dt;
        _tickBursts.Advance(dt);
    }

    public void Draw(Renderer2D renderer)
    {
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            StatusArt.For(effect.Kind).DrawAura(renderer, effect, _clock);
        }

        for (var i = 0; i < _tickBursts.Count; i++)
        {
            var (burst, fade) = _tickBursts[i];
            burst.Art.DrawTick(renderer, burst.Position, fade);
        }
    }

    public ImmutableArray<MeshVertexEffect2D> EffectsOn(EntityId2D targetId)
    {
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            if (effect.TargetId == targetId) return StatusArt.For(effect.Kind).CharacterEffects;
        }
        return [];
    }

    public void Reset() => _tickBursts.Clear();
}
