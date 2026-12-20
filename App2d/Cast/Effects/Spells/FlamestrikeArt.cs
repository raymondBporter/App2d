using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class FlamestrikeArt
{
    private const float PillarHeight = 135f;
    public const float BurnSeconds = .75f;
    public static float ImpactSeconds(bool hit) => hit ? .55f : .18f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress, float clock)
    {
        renderer.DrawWorldCircle(center, 18 - 6 * progress, new Color4b(255, 86, 38, 190), 1.8f);
        renderer.DrawWorldCircle(center, 11 - 3 * progress, new Color4b(255, 198, 72, 220), 1.3f);
        Span<Vector2f> tongue = stackalloc Vector2f[3];
        for (var i = 0; i < 3; i++)
        {
            var xOff = (i - 1) * 5.5f;
            var sway = MathF.Sin(clock * 18f + i * 2.1f) * 2.5f;
            var h = (8f + 9f * progress) * (i == 1 ? 1.25f : 0.85f);
            tongue[0] = center + new Vector2f(xOff - 3.5f, -3f);
            tongue[1] = center + new Vector2f(xOff + 3.5f, -3f);
            tongue[2] = center + new Vector2f(xOff + sway, h);
            renderer.DrawWorldConvexPolygon(tongue, i == 1 ? new Color4b(255, 222, 92, 230) : new Color4b(255, 92, 32, 210));
        }
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, Vector2f ground, bool hit, float fade, float clock)
    {
        Span<Vector2f> poly = stackalloc Vector2f[5];
        var progress = 1f - fade;

        if (!hit)
        {
            renderer.DrawWorldDisk(position, float.Lerp(16, 5, fade), new Color4b(255, 112, 34, (int)(195 * fade)));
            renderer.DrawWorldCircle(position, float.Lerp(22, 6, fade), new Color4b(255, 200, 74, (int)(190 * fade)), 1.5f);
            return;
        }

        var rise = MathF.Min(1f, progress * 4.5f);
        var height = PillarHeight * rise * (0.65f + 0.35f * fade);
        var widthScale = 0.6f + 0.4f * fade;

        // Ground coal base & expanding heat ring.
        renderer.DrawWorldDisk(ground, 22f * widthScale + 8f, new Color4b(180, 42, 22, (int)(210 * fade)));
        renderer.DrawWorldDisk(ground, 14f * widthScale + 4f, new Color4b(255, 175, 52, (int)(230 * fade)));
        renderer.DrawWorldCircle(ground, 18f + 50f * progress, new Color4b(255, 120, 36, (int)(200 * fade)), 2f * fade + 0.5f);

        // Outer crimson-red tongue.
        WriteFlameTongue(poly, ground, 34f * widthScale, height, MathF.Sin(clock * 22f) * 9f);
        renderer.DrawWorldConvexPolygon(poly, new Color4b(205, 36, 22, (int)(220 * fade)));

        // Mid bright-orange tongue.
        WriteFlameTongue(poly, ground, 23f * widthScale, height * 0.86f, MathF.Sin(clock * 27f + 1.4f) * 7f);
        renderer.DrawWorldConvexPolygon(poly, new Color4b(255, 108, 28, (int)(235 * fade)));

        // Inner yellow-white spire.
        WriteFlameTongue(poly, ground, 12f * widthScale, height * 0.64f, MathF.Sin(clock * 31f + 2.8f) * 4f);
        renderer.DrawWorldConvexPolygon(poly, new Color4b(255, 236, 130, (int)(245 * fade)));

        // Rising spark disks.
        for (var i = 0; i < 6; i++)
        {
            var sparkX = MathF.Sin(i * 2.3f + clock * 8f) * 24f;
            var sparkY = ((progress * 1.4f + i * 0.19f) % 1f) * (PillarHeight * 1.15f);
            var sparkPos = ground + new Vector2f(sparkX, sparkY);
            renderer.DrawWorldDisk(sparkPos, 1.8f + 2.4f * fade, new Color4b(255, 215, 90, (int)(230 * fade)));
        }
    }

    private static void WriteFlameTongue(Span<Vector2f> poly, Vector2f ground, float halfWidth, float height, float sway)
    {
        poly[0] = ground + new Vector2f(-halfWidth, -2f);
        poly[1] = ground + new Vector2f(halfWidth, -2f);
        poly[2] = ground + new Vector2f(halfWidth * 0.72f + sway * 0.4f, height * 0.45f);
        poly[3] = ground + new Vector2f(sway, height);
        poly[4] = ground + new Vector2f(-halfWidth * 0.72f + sway * 0.4f, height * 0.45f);
    }
}
