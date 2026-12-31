using App2d.Core;
using App2d.Core.Library.Effects;
using App2d.Core.Rendering;
using App2d.Simulation.Combat;
using App2d.Views.Effects;
using System.Collections.Immutable;

namespace App2d.Views.Combat;

/// <summary>Shows the current status snapshot and plays tick bursts where they occurred.</summary>
public sealed class StatusEffectsView(IReadOnlyList<StatusState> active)
{
    private readonly TimedEffects<(Vector2f Position, StatusArt Art)> _tickBursts = new();
    private float _clock;

    private static StatusArt ArtFor(StatusEffectKind kind) => kind switch
    {
        StatusEffectKind.Poison => PoisonArt.Status,
        StatusEffectKind.Curse => SpiritArt.Curse,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public void Apply(IReadOnlyList<WorldEvent> events)
    {
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is not StatusEffectTicked ticked) continue;
            var art = ArtFor(ticked.Kind);
            _tickBursts.Add((ticked.Position, art), art.TickSeconds);
        }
    }

    public void Advance(float dt)
    {
        _clock += dt;
        _tickBursts.Advance(dt);
    }

    public void Draw(ICanvas2D canvas)
    {
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            ArtFor(effect.Kind).DrawAura(canvas, effect.Bounds, (int)(effect.TargetId.Value * 13), _clock);
        }

        for (var i = 0; i < _tickBursts.Count; i++)
        {
            var (burst, fade) = _tickBursts[i];
            burst.Art.DrawTick(canvas, burst.Position, fade);
        }
    }

    public ImmutableArray<MeshVertexEffect2D> EffectsOn(EntityId2D targetId)
    {
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            if (effect.TargetId == targetId && ArtFor(effect.Kind).CharacterEffects is { IsEmpty: false } effects)
                return effects;
        }
        return [];
    }

    public void Reset() => _tickBursts.Clear();
}
