using App2d.Core.Mathematics.Transforms;
using App2d.Rendering;

namespace App2d.Cast.Effects.Spells;

internal static class LightningArt
{
    private const float SkyDropHeight = 460f;
    public static float ImpactSeconds(bool hit) => hit ? .28f : .18f;

    public static void DrawCast(Renderer2D renderer, Vector2f center, float progress, bool mirror, float clock)
    {
        DrawOrb(renderer, Similarity2D.FromTranslation(center, mirror).WithScale(3 + 4.5f * progress));
        for (var i = 0; i < 3; i++)
        {
            var angle = clock * 14f + i * MathF.Tau / 3f;
            var a = center + Vector2f.FromPolar(7 + 4 * progress, angle);
            var b = center + Vector2f.FromPolar(12 + 5 * progress, angle + .35f);
            var c = center + Vector2f.FromPolar(16 + 4 * progress, angle - .1f);
            renderer.DrawWorldSegment(a, b, new Color4b(135, 228, 255, 210), 1.5f);
            renderer.DrawWorldSegment(b, c, new Color4b(240, 252, 255, 230), 1.0f);
        }
    }

    public static void DrawImpact(Renderer2D renderer, Vector2f position, bool hit, int seed, float fade, float clock)
    {
        Span<Vector2f> path = stackalloc Vector2f[10];
        Span<Vector2f> branch = stackalloc Vector2f[3];
        if (hit)
        {
            var top = position + new Vector2f(MathF.Sin(seed * 3.1f) * 26f, SkyDropHeight);
            for (var i = 0; i < path.Length; i++)
            {
                var t = i / (float)(path.Length - 1);
                var p = Vector2f.Lerp(top, position, t);
                if (i > 0 && i < path.Length - 1)
                {
                    var jitter = MathF.Sin(seed * 7.3f + i * 2.9f + clock * 28f) * 20f;
                    p = new(p.X + jitter, p.Y);
                }
                path[i] = p;
            }

            renderer.DrawWorldPolyline(path, new Color4b(90, 175, 255, (int)(110 * fade)), 11f * fade + 3f);
            renderer.DrawWorldPolyline(path, new Color4b(135, 228, 255, (int)(225 * fade)), 5f * fade + 1.5f);
            renderer.DrawWorldPolyline(path, new Color4b(245, 253, 255, (int)(255 * fade)), 2f * fade + 0.8f);

            // Two small forked side branches off the main bolt.
            for (var b = 0; b < 2; b++)
            {
                var startIndex = b == 0 ? 3 : 6;
                var dir = b == 0 ? -1f : 1f;
                var origin = path[startIndex];
                branch[0] = origin;
                branch[1] = origin + new Vector2f(dir * 26f, -34f);
                branch[2] = origin + new Vector2f(dir * 48f, -72f);
                renderer.DrawWorldPolyline(branch, new Color4b(135, 228, 255, (int)(180 * fade)), 3f * fade + 0.5f);
                renderer.DrawWorldPolyline(branch, new Color4b(245, 253, 255, (int)(230 * fade)), 1.2f * fade + 0.4f);
            }

            var expansion = 1 - fade;
            renderer.DrawWorldDisk(position, 10 + 18 * fade, new Color4b(230, 250, 255, (int)(220 * fade)));
            renderer.DrawWorldCircle(position, 14 + 42 * expansion, new Color4b(135, 228, 255, (int)(220 * fade)), 2.5f * fade + 0.5f);
        }
        else
        {
            // Wall-blocked or miss sparks.
            for (var s = 0; s < 3; s++)
            {
                var angle = seed * 1.7f + s * MathF.Tau / 3f;
                var mid = position + Vector2f.FromPolar(11, angle + .35f);
                var tip = position + Vector2f.FromPolar(21, angle - .1f);
                renderer.DrawWorldSegment(position, mid, new Color4b(135, 228, 255, (int)(220 * fade)), 2.2f);
                renderer.DrawWorldSegment(mid, tip, new Color4b(245, 253, 255, (int)(240 * fade)), 1.2f);
            }
            renderer.DrawWorldCircle(position, float.Lerp(20, 6, fade), new Color4b(175, 238, 255, (int)(210 * fade)), 1.8f);
        }
    }

    public static void DrawOrb(Renderer2D renderer, Similarity2D orb)
    {
        var center = orb.Translation;
        var radius = orb.Scale;
        renderer.DrawWorldCircle(center, radius + 1.5f, new Color4b(103, 102, 255, 120), 4);
        renderer.DrawWorldCircle(center, radius, new Color4b(131, 226, 255), 2);
        var white = new Color4b(243, 252, 255);
        Vector2f Point(float x, float y) => orb.TransformPoint(new(x, y));
        var corner = Point(-.36f, -.08f);
        var kink = Point(.32f, .12f);
        renderer.DrawWorldSegment(Point(.28f, .78f), corner, white, 2);
        renderer.DrawWorldSegment(corner, kink, white, 2);
        renderer.DrawWorldSegment(kink, Point(-.24f, -.8f), white, 2);
    }
}
