using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects.Spells;

public static class FireballArt
{
    public const float ImpactSeconds = .20f;

    public static void DrawCast(ICanvas2D canvas, Vector2f center, float progress)
    {
        FireArt.DrawEmber(canvas, center, 2.5f + 4f * progress);
        canvas.StrokeCircle(center, 14 - 6 * progress, new Color4b(255, 164, 58, 170), 1.2f);
    }

    public static void DrawFlight(ICanvas2D canvas, Vector2f position, Vector2f velocity)
    {
        var direction = MathF.Sign(velocity.X);
        var tail = position - new Vector2f(direction * 14, 0);
        canvas.StrokeSegment(tail, position, new Color4b(255, 148, 56, 185), 3.5f);
        FireArt.DrawEmber(canvas, position, 5.5f);
    }

    public static void DrawImpact(ICanvas2D canvas, Vector2f position, float fade)
    {
        canvas.FillDisk(position, float.Lerp(14, 4, fade), new Color4b(255, 110, 32, (int)(210 * fade)));
        canvas.StrokeCircle(position, float.Lerp(22, 6, fade), new Color4b(255, 206, 92, (int)(240 * fade)), 2);
    }
}
