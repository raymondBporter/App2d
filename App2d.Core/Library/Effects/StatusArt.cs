using App2d.Core.Geometry.Primitives;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library.Effects;

/// <summary>Draws an aura around a region, with a stable seed to vary the motion between instances.</summary>
public delegate void AuraPainter(ICanvas2D canvas, Rect2f bounds, int seed, float clock);

/// <summary>Character shading, persistent overlay and one-shot artwork for a status.</summary>
public sealed record StatusArt(
    ImmutableArray<MeshVertexEffect2D> CharacterEffects,
    AuraPainter DrawAura,
    Action<ICanvas2D, Vector2f, float> DrawTick,
    float TickSeconds);
