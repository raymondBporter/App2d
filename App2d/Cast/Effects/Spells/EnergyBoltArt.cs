using App2d.Core.Mathematics.Transforms;
using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class EnergyBoltArt
{
    public const float ImpactSeconds = .16f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress, bool mirror)
    {
        LightningArt.DrawOrb(renderer, Similarity2D.FromTranslation(center, mirror).WithScale(3 + 5 * progress));
        renderer.DrawWorldCircle(center, 16 - 7 * progress, new Color4b(132, 125, 255, 170), 1);
    }

    public static void DrawFlight(Renderer2D renderer, Vector2f position, Vector2f velocity)
    {
        var direction = MathF.Sign(velocity.X);
        var tail = position - new Vector2f(direction * 17, 0);
        renderer.DrawWorldSegment(tail, position, new Color4b(114, 110, 255, 140), 4);
        LightningArt.DrawOrb(renderer, Similarity2D.FromTranslation(position, direction < 0).WithScale(7));
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, float fade)
    {
        renderer.DrawWorldCircle(position, float.Lerp(18, 6, fade), new Color4b(173, 198, 255, (int)(245 * fade)), 2);
    }
}
