using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects.Spells;

public static class MeteorArt
{
    public const float RiftSeconds = .55f;
    public const float ImpactSeconds = .46f;

    public static void DrawCast(ICanvas2D canvas, Vector2f center, float progress, float clock)
    {
        FireArt.DrawEmber(canvas, center, 3.5f + 5f * progress);
        canvas.StrokeCircle(center, 19 - 5 * progress, new Color4b(255, 114, 46, 195), 1.6f);
        for (var i = 0; i < 3; i++)
        {
            var angle = clock * 6f + i * MathF.Tau / 3f;
            var chunk = center + Vector2f.FromPolar(10 + 6 * progress, angle);
            canvas.FillDisk(chunk, 3.4f, new Color4b(96, 36, 26, 235));
            canvas.FillDisk(chunk, 2.1f, new Color4b(255, 148, 52, 240));
        }
    }

    public static void DrawRift(ICanvas2D canvas, Vector2f position, float fade)
    {
        var width = 34f + 26f * (1f - fade);
        canvas.FillDisk(position, width * 0.55f, new Color4b(180, 44, 24, (int)(145 * fade)));
        canvas.StrokeCircle(position, width, new Color4b(255, 134, 48, (int)(205 * fade)), 2.5f * fade + 0.5f);
        canvas.FillDisk(position, width * 0.28f, new Color4b(255, 226, 122, (int)(220 * fade)));
    }

    public static void DrawFlight(ICanvas2D canvas, Vector2f position, Vector2f velocity)
    {
        Span<Vector2f> rock = stackalloc Vector2f[5];
        var dir = velocity.LengthSquared() > 0.001f
            ? Vector2f.Normalize(velocity)
            : new Vector2f(0f, -1f);
        var back = -dir;
        var perp = new Vector2f(-dir.Y, dir.X);

        canvas.StrokeSegment(position + back * 54f, position, new Color4b(188, 42, 22, 130), 14f);
        canvas.StrokeSegment(position + back * 36f, position, new Color4b(255, 118, 36, 200), 8.5f);
        canvas.StrokeSegment(position + back * 18f, position, new Color4b(255, 222, 108, 240), 4.2f);

        rock[0] = position + dir * 11f;
        rock[1] = position + dir * 2f + perp * 10f;
        rock[2] = position + back * 10f + perp * 7f;
        rock[3] = position + back * 11f - perp * 7f;
        rock[4] = position + dir * 2f - perp * 10f;
        canvas.FillConvexPolygon(rock, new Color4b(84, 32, 24));
        FireArt.DrawEmber(canvas, position + dir * 1.5f, 6.2f);
    }

    public static void DrawImpact(ICanvas2D canvas, Vector2f position, float fade)
    {
        var progress = 1f - fade;
        FireArt.DrawExplosion(canvas, position, progress);
        for (var d = 0; d < 5; d++)
        {
            var angle = 0.25f + d * 0.62f;
            var debrisPos = position + new Vector2f(MathF.Cos(angle) * 58f * progress, MathF.Sin(angle) * 52f * progress - 36f * progress * progress);
            canvas.FillDisk(debrisPos, 2.2f + 2.4f * fade, new Color4b(74, 30, 22, (int)(235 * fade)));
            canvas.FillDisk(debrisPos, 1.2f + 1.2f * fade, new Color4b(255, 152, 54, (int)(220 * fade)));
        }
    }
}
