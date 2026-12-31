using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects.Spells;

public static class EnergyBoltArt
{
    public const float ImpactSeconds = .16f;

    public static void DrawCast(ICanvas2D canvas, Vector2f center, float progress, bool mirror)
    {
        LightningArt.DrawOrb(canvas, Similarity2D.FromTranslation(center, mirror).WithScale(3 + 5 * progress));
        canvas.StrokeCircle(center, 16 - 7 * progress, new Color4b(132, 125, 255, 170), 1);
    }

    public static void DrawFlight(ICanvas2D canvas, Vector2f position, Vector2f velocity)
    {
        var direction = MathF.Sign(velocity.X);
        var tail = position - new Vector2f(direction * 17, 0);
        canvas.StrokeSegment(tail, position, new Color4b(114, 110, 255, 140), 4);
        LightningArt.DrawOrb(canvas, Similarity2D.FromTranslation(position, direction < 0).WithScale(7));
    }

    public static void DrawImpact(ICanvas2D canvas, Vector2f position, float fade)
    {
        canvas.StrokeCircle(position, float.Lerp(18, 6, fade), new Color4b(173, 198, 255, (int)(245 * fade)), 2);
    }
}
