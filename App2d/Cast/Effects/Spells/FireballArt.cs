using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class FireballArt
{
    public const float ImpactSeconds = .20f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress)
    {
        FireArt.DrawEmber(renderer, center, 2.5f + 4f * progress);
        renderer.DrawWorldCircle(center, 14 - 6 * progress, new Color4b(255, 164, 58, 170), 1.2f);
    }

    public static void DrawFlight(Renderer2D renderer, Vector2f position, Vector2f velocity)
    {
        var direction = MathF.Sign(velocity.X);
        var tail = position - new Vector2f(direction * 14, 0);
        renderer.DrawWorldSegment(tail, position, new Color4b(255, 148, 56, 185), 3.5f);
        FireArt.DrawEmber(renderer, position, 5.5f);
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, float fade)
    {
        renderer.DrawWorldDisk(position, float.Lerp(14, 4, fade), new Color4b(255, 110, 32, (int)(210 * fade)));
        renderer.DrawWorldCircle(position, float.Lerp(22, 6, fade), new Color4b(255, 206, 92, (int)(240 * fade)), 2);
    }
}
