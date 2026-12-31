using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects;

public static class SpiritArt
{
    public static readonly StatusArt Curse = new([], DrawHalo, DrawCurseImpact, .22f);

    private static void DrawHalo(ICanvas2D canvas, Rect2f bounds, int seed, float clock)
    {
        var center = new Vector2f(bounds.Center.X, bounds.Max.Y + 23 + 2 * MathF.Sin(clock * 3 + seed));
        Orbit(canvas, center, 16, .32f, clock * 3 + seed);
    }

    private static void Orbit(ICanvas2D canvas, Vector2f center, float radius, float aspect, float phase)
    {
        Vector2f Point(float angle) => center + new Vector2f(MathF.Cos(angle), aspect * MathF.Sin(angle)) * radius;
        var last = Point(0);
        for (var i = 1; i <= 24; i++)
        {
            var next = Point(i * MathF.Tau / 24);
            canvas.StrokeSegment(last, next, new Color4b(94, 20, 162, 180), 4);
            canvas.StrokeSegment(last, next, new Color4b(223, 144, 255), 1.6f);
            last = next;
        }
        for (var i = 0; i < 3; i++)
        {
            var spark = Point(phase + i * MathF.Tau / 3);
            canvas.FillDisk(spark, 3.4f, new Color4b(159, 52, 255));
            canvas.FillDisk(spark, 1.8f, new Color4b(255, 226, 255));
        }
    }

    public static void DrawCurse(ICanvas2D canvas, Vector2f center, float progress, float phase)
    {
        canvas.FillDisk(center, 5 + progress * 5, new Color4b(95, 24, 163, 150));
        canvas.FillDisk(center, 2 + progress * 3, new Color4b(218, 106, 255));
        Orbit(canvas, center, 12 - 4 * progress, .86f, phase);
    }

    public static void DrawCurseImpact(ICanvas2D canvas, Vector2f point, float fade) =>
        canvas.StrokeCircle(point, 6 + (1 - fade) * 20, new Color4b(201, 97, 255, (int)(fade * 240)), 1 + fade * 3);

    public static void DrawDart(ICanvas2D canvas, Vector2f point, float facing, float progress)
    {
        var tail = point - new Vector2f(facing * (4 + 18 * progress), 0);
        canvas.StrokeSegment(tail, point, new Color4b(39, 176, 233, 172), 6);
        canvas.StrokeSegment((tail + point) * .5f, point, new Color4b(211, 255, 255), 2);
        canvas.FillDisk(point, 3, Color4b.White);
    }

    public static void DrawDartImpact(ICanvas2D canvas, Vector2f point, float fade)
    {
        for (var i = 0; i < 6; i++)
        {
            var ray = Vector2f.FromPolar(1, i * MathF.Tau / 6);
            canvas.StrokeSegment(point + ray * (1 - fade) * 10, point + ray * 13, new Color4b(119, 245, 255, (int)(fade * 255)), 2);
        }
    }
}
