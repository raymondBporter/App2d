using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;

namespace App2d.Cast.Effects;

/// <summary>Poison from charging the spell through the last damage tick. All times here are visual only.</summary>
internal static class PoisonArt
{
    public static readonly StatusArt Status = new(
        [new TintEffect2D(new(86, 232, 92), .48f, PulseDepth: .28f, PulseRate: 7f)],
        DrawAura, DrawTick, TickSeconds: .28f);

    public static float ImpactSeconds(bool hit) => hit ? .34f : .18f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress, float clock)
    {
        renderer.DrawWorldDisk(center, 3f + 4.5f * progress, new Color4b(46, 148, 52, 220));
        renderer.DrawWorldDisk(center, 2f + 2.8f * progress, new Color4b(122, 246, 118, 240));
        renderer.DrawWorldCircle(center, 15 - 6 * progress, new Color4b(92, 226, 104, 185), 1.3f);
        for (var i = 0; i < 4; i++)
        {
            var angle = clock * 7.5f + i * MathF.Tau / 4f;
            var drop = center + Vector2f.FromPolar(8 + 5 * progress, angle);
            renderer.DrawWorldDisk(drop, 2.2f, new Color4b(148, 255, 128, 230));
        }
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, bool hit, float fade)
    {
        var progress = 1f - fade;
        if (hit)
        {
            renderer.DrawWorldDisk(position, float.Lerp(10f, 34f, progress), new Color4b(58, 188, 66, (int)(160 * fade)));
            renderer.DrawWorldCircle(position, float.Lerp(12f, 44f, progress), new Color4b(110, 245, 112, (int)(230 * fade)), 2.5f * fade + 0.5f);
            for (var d = 0; d < 6; d++)
            {
                var angle = d * MathF.Tau / 6f + 0.3f;
                var pos = position + Vector2f.FromPolar(12f + 30f * progress, angle);
                renderer.DrawWorldDisk(pos, 2.5f + 2.5f * fade, new Color4b(150, 255, 128, (int)(235 * fade)));
            }
        }
        else
        {
            renderer.DrawWorldDisk(position, float.Lerp(6f, 16f, progress), new Color4b(76, 208, 86, (int)(170 * fade)));
            renderer.DrawWorldCircle(position, float.Lerp(8f, 22f, progress), new Color4b(132, 245, 128, (int)(200 * fade)), 1.5f);
        }
    }

    private static void DrawTick(Renderer2D renderer, Vector2f position, float fade)
    {
        var progress = 1f - fade;
        renderer.DrawWorldCircle(
            position,
            float.Lerp(8f, 28f, progress),
            new Color4b(92, 240, 102, (int)(220 * fade)),
            2f * fade + 0.5f);
        for (var d = 0; d < 4; d++)
        {
            var angle = d * MathF.Tau / 4f + 0.4f;
            var pos = position + Vector2f.FromPolar(10f + 20f * progress, angle);
            renderer.DrawWorldDisk(pos, 2f + 1.8f * fade, new Color4b(145, 255, 118, (int)(230 * fade)));
        }
    }

    private static void DrawAura(Renderer2D renderer, StatusState effect, float clock)
    {
        var bounds = effect.Bounds;
        var center = bounds.Center;
        var halfWidth = MathF.Max(12f, bounds.HalfSize.X);
        var height = MathF.Max(28f, bounds.Size.Y);
        var baseY = bounds.Min.Y;
        var seed = (int)(effect.TargetId.Value * 13);

        for (var i = 0; i < 5; i++)
        {
            var cycle = (clock * (0.65f + (i % 3) * 0.14f) + i * 0.21f + (seed & 7) * 0.09f) % 1f;
            var x = center.X + MathF.Sin(clock * 3.1f + i * 1.9f + seed) * (halfWidth * 0.85f);
            var y = baseY + cycle * (height + 16f);
            var alpha = (int)(210f * MathF.Sin(cycle * MathF.PI));
            var radius = 2.2f + (i % 2) * 1.6f * (1f - cycle * 0.4f);
            var pos = new Vector2f(x, y);
            renderer.DrawWorldDisk(pos, radius, new Color4b(88, 224, 96, alpha));
            renderer.DrawWorldCircle(pos, radius, new Color4b(180, 255, 160, alpha), 0.9f);
        }
    }
}
