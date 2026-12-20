using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class FireArt
{
    public static void DrawEmber(Renderer2D renderer, Vector2f center, float radius)
    {
        renderer.DrawWorldDisk(center, radius + 1.5f, new Color4b(113, 29, 26));
        renderer.DrawWorldDisk(center, radius, new Color4b(246, 82, 30));
        renderer.DrawWorldDisk(center + new Vector2f(0, radius * .18f), radius * .61f, new Color4b(255, 194, 58));
        renderer.DrawWorldDisk(center + new Vector2f(-radius * .15f, radius * .27f), radius * .25f, new Color4b(255, 246, 171));
    }

    public static void DrawExplosion(Renderer2D renderer, Vector2f center, float progress)
    {
        var expansion = 1 - (1 - progress) * (1 - progress);
        var fade = 1 - progress;
        renderer.DrawWorldCircle(center, 15 + 54 * expansion, new Color4b(255, 146, 50, (int)(210 * fade)), 1 + 2 * fade);
        renderer.DrawWorldDisk(center, 14 + 23 * expansion, new Color4b(179, 40, 28, (int)(225 * fade)));
        for (var i = 0; i < 8; i++)
        {
            var angle = (i + .25f) * MathF.Tau / 8;
            var direction = Vector2f.FromPolar(1, angle);
            var puff = center + direction * (10 + (i % 2 == 0 ? 24 : 33) * expansion);
            var radius = (i % 2 == 0 ? 13 : 10) * (.7f + .5f * expansion);
            renderer.DrawWorldDisk(puff, radius, new Color4b(255, 78, 29, (int)(253 * fade)));
            renderer.DrawWorldDisk(puff - direction * (radius * .28f), radius * .62f, new Color4b(255, 164, 42, (int)(245 * fade)));
            var spark = center + direction * (16 + 49 * progress);
            renderer.DrawWorldDisk(spark, 1.2f + 2 * fade, new Color4b(255, 224, 100, (int)(240 * fade)));
        }
        renderer.DrawWorldDisk(center, 8 + 18 * expansion, new Color4b(255, 206, 70, (int)(255 * fade * fade)));
        renderer.DrawWorldDisk(center, 4 + 10 * expansion, new Color4b(255, 250, 192, (int)(255 * fade * fade)));
    }
}
