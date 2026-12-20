using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;
using System.Collections.Immutable;

namespace App2d.Cast.Effects;

/// <summary>Shared character shading, persistent overlay and one-shot artwork for a status.</summary>
internal sealed record StatusArt(
    ImmutableArray<MeshVertexEffect2D> CharacterEffects,
    Action<Renderer2D, StatusState, float> DrawAura,
    Action<Renderer2D, Vector2f, float> DrawTick,
    float TickSeconds)
{
    public static StatusArt For(StatusEffectKind kind) => kind switch
    {
        StatusEffectKind.Poison => PoisonArt.Status,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
