using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class ExplodeArt
{
    public const float ExplosionSeconds = .42f;
    public const float FizzleSeconds = .16f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress)
    {
        FireArt.DrawEmber(renderer, center, 3 + 5 * progress);
    }

    public static void DrawFlight(Renderer2D renderer, Vector2f position, Vector2f velocity)
    {
        var tail = position - new Vector2f(MathF.Sign(velocity.X) * 16, 0);
        renderer.DrawWorldSegment(tail, position, new Color4b(247, 96, 40, 190), 4);
        FireArt.DrawEmber(renderer, position, 7);
    }

    public static void DrawCharge(Renderer2D renderer, Vector2f position, float progress)
    {
        var pulse = .5f + .5f * MathF.Cos(MathF.Tau * (progress + 5 * progress * progress));
        var radius = 6 + 3 * progress + 2 * pulse;
        renderer.DrawWorldCircle(position, radius + 3, new Color4b(255, 106, 37, (int)(95 + 100 * pulse)), 1.5f);
        FireArt.DrawEmber(renderer, position, radius);
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, bool hit, float fade)
    {
        if (hit) FireArt.DrawExplosion(renderer, position, 1 - fade);
        else renderer.DrawWorldDisk(position, float.Lerp(12, 4, fade), new Color4b(255, 125, 43, (int)(185 * fade)));
    }
}
