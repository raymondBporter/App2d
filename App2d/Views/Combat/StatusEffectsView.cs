using App2d.Core;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;

namespace App2d.Views.Combat;

/// <summary>Draws lightweight untextured overlays and tint queries for active status effects.</summary>
public sealed class StatusEffectsView(StatusEffects statuses)
{
    private const float TickBurstSeconds = 0.28f;
    private static readonly Circle2D Disk = Circle2D.Create(1);
    private readonly record struct TickBurst(Vector2f Position, StatusEffectKind Kind, float Remaining);

    private readonly List<TickBurst> _tickBursts = [];
    private float _clock;

    public void Apply(IReadOnlyList<WorldEvent> events)
    {
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is StatusEffectTicked ticked)
            {
                _tickBursts.Add(new(ticked.Position, ticked.Kind, TickBurstSeconds));
            }
        }
    }

    public void Advance(float dt)
    {
        _clock += dt;
        for (var i = _tickBursts.Count - 1; i >= 0; i--)
        {
            var burst = _tickBursts[i];
            if (burst.Remaining <= dt) _tickBursts.RemoveAt(i);
            else _tickBursts[i] = burst with { Remaining = burst.Remaining - dt };
        }
    }

    public void Draw(Renderer2D renderer)
    {
        var active = statuses.Active;
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            if (effect.Target is Enemy { IsEnabled: false } || !effect.Target.IsAlive)
            {
                continue;
            }

            if (effect.Kind == StatusEffectKind.Poison)
            {
                DrawPoisonAura(renderer, effect);
            }
        }

        for (var i = 0; i < _tickBursts.Count; i++)
        {
            var burst = _tickBursts[i];
            if (burst.Kind == StatusEffectKind.Poison)
            {
                var fade = Realf.Clamp01(burst.Remaining / TickBurstSeconds);
                var progress = 1f - fade;
                renderer.DrawWorldCircle(
                    burst.Position,
                    float.Lerp(8f, 28f, progress),
                    new Color4b(92, 240, 102, (int)(220 * fade)),
                    2f * fade + 0.5f);
                for (var d = 0; d < 4; d++)
                {
                    var angle = d * MathF.Tau / 4f + 0.4f;
                    var pos = burst.Position + Vector2f.FromPolar(10f + 20f * progress, angle);
                    DrawDisk(renderer, pos, 2f + 1.8f * fade, new Color4b(145, 255, 118, (int)(230 * fade)));
                }
            }
        }
    }

    public bool TryGetTint(EntityId2D targetId, out Color4b color, out float strength)
    {
        var active = statuses.Active;
        for (var i = 0; i < active.Count; i++)
        {
            var effect = active[i];
            if (effect.TargetId != targetId)
            {
                continue;
            }

            switch (effect.Kind)
            {
                case StatusEffectKind.Poison:
                    color = new Color4b(86, 232, 92);
                    strength = 0.48f;
                    return true;
            }
        }

        color = default;
        strength = 0f;
        return false;
    }

    public void Reset() => _tickBursts.Clear();

    private void DrawPoisonAura(Renderer2D renderer, StatusEffect effect)
    {
        var bounds = effect.Target.Body.WorldBounds;
        var center = bounds.Center;
        var halfWidth = MathF.Max(12f, bounds.HalfSize.X);
        var height = MathF.Max(28f, bounds.Size.Y);
        var baseY = bounds.Min.Y;
        var seed = (int)(effect.TargetId.Value * 13);

        for (var i = 0; i < 5; i++)
        {
            var cycle = (_clock * (0.65f + (i % 3) * 0.14f) + i * 0.21f + (seed & 7) * 0.09f) % 1f;
            var x = center.X + MathF.Sin(_clock * 3.1f + i * 1.9f + seed) * (halfWidth * 0.85f);
            var y = baseY + cycle * (height + 16f);
            var alpha = (int)(210f * MathF.Sin(cycle * MathF.PI));
            var radius = 2.2f + (i % 2) * 1.6f * (1f - cycle * 0.4f);
            var pos = new Vector2f(x, y);
            DrawDisk(renderer, pos, radius, new Color4b(88, 224, 96, alpha));
            renderer.DrawWorldCircle(pos, radius, new Color4b(180, 255, 160, alpha), 0.9f);
        }
    }

    private static void DrawDisk(Renderer2D renderer, Vector2f center, float radius, Color4b color) =>
        renderer.Draw(Disk, RenderMaterial2D.FromColors(color), Similarity2D.FromTranslation(center).WithScale(radius).ToMatrix());
}
