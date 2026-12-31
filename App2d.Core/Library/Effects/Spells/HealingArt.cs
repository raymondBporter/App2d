using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects.Spells;

public static class HealingArt
{
    public const float CancelSeconds = .18f;
    public static float PulseSeconds(bool isSmall) => isSmall ? .28f : .4f;

    public static void DrawCast(ICanvas2D canvas, Vector2f center, bool isSmall, float progress, float clock)
    {
        var radius = isSmall ? float.Lerp(20, 8, progress) : float.Lerp(26, 10, progress);
        var ringColor = isSmall ? new Color4b(110, 240, 175, 160) : new Color4b(93, 219, 255, 150);
        var coreColor = isSmall ? new Color4b(215, 255, 232, 235) : new Color4b(211, 250, 255, 230);
        var sparkColor = isSmall ? new Color4b(165, 250, 205) : new Color4b(179, 245, 255);
        var count = isSmall ? 4 : 6;
        canvas.StrokeCircle(center, radius, ringColor, 1.5f);
        canvas.StrokeCircle(center, 3 + progress * 5, coreColor, 3f);
        for (var i = 0; i < count; i++)
        {
            var angle = clock * (isSmall ? 5.5f : 4f) + i * MathF.Tau / count;
            var offset = Vector2f.FromPolar(radius, angle);
            canvas.StrokeCircle(center + offset, 1.5f, sparkColor, 2f);
        }
    }

    public static void DrawPulse(ICanvas2D canvas, Vector2f position, bool isSmall, float fade)
    {
        var p = 1 - fade;
        var color = isSmall
            ? new Color4b(145, 248, 198, (int)(230 * (1 - p)))
            : new Color4b(175, 250, 233, (int)(230 * (1 - p)));
        canvas.StrokeCircle(position, isSmall ? float.Lerp(8, 32, p) : float.Lerp(10, 44, p), color, 3f);
    }

    public static void DrawCancel(ICanvas2D canvas, Vector2f center, float fade)
    {
        canvas.StrokeCircle(center, 10 + (1 - fade) * 10,
            new Color4b(124, 177, 200, (int)(140 * fade)), 1f);
    }
}
