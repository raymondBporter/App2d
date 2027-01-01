using App2d.Core.Rendering;
using App2d.Simulation.Player;

namespace App2d.Views.Spells;

internal static class TelekinesisView
{
    private static readonly Color4b Mint = new(89, 242, 217);
    private static readonly Color4b Glow = new(64, 231, 214, 70);

    public static void Draw(ICanvas2D canvas, SpellState spells, Vector2f hand, float clock, float missFade)
    {
        foreach (var rock in spells.LooseRocks.AsSpan())
            Stone(canvas, rock);

        if (spells.HeldRock is { } held)
        {
            var center = held.Position;
            var pulse = MathF.Sin(clock * 7);
            canvas.StrokeSegment(hand, center, Glow, 5);
            canvas.StrokeSegment(hand, center, Mint, 1);
            canvas.FillDisk(hand, 7 + pulse, Glow);
            canvas.FillDisk(hand, 3, Mint);
            canvas.FillDisk(center, 19 + pulse * 2, Glow);
            canvas.StrokeCircle(center, 16 + pulse, Mint, 1.5f);
            Stone(canvas, center);

            // Samples of the same ballistic arc the shot follows on release.
            for (var tick = 1; tick <= held.ClearTicks; tick++)
                canvas.FillDisk(held.AtTick(tick), 3.3f - tick * .15f, new Color4b(136, 255, 233, 255 - tick * 16));
        }
        else if (missFade > 0 && spells.ActiveSpell == SpellId.None)
        {
            canvas.FillDisk(hand, 10 * missFade, Glow);
            canvas.FillDisk(hand, 4 * missFade, Mint);
            canvas.StrokeCircle(hand, 5 + (1 - missFade) * 14, new Color4b(89, 242, 217, (int)(255 * missFade)), 2);
        }
    }

    public static void DrawFlight(ICanvas2D canvas, ShotState shot)
    {
        var tail = shot.Position - shot.Velocity * .045f;
        canvas.StrokeSegment(tail, shot.Position, Glow, 10);
        canvas.StrokeSegment(Vector2f.Lerp(tail, shot.Position, .3f), shot.Position, Mint, 3);
        Stone(canvas, shot.Position);
    }

    public static void Stone(ICanvas2D canvas, Vector2f p)
    {
        var a = p + new Vector2f(-11, -3);
        var b = p + new Vector2f(-6, -11);
        var c = p + new Vector2f(7, -11);
        var d = p + new Vector2f(11, 2);
        var e = p + new Vector2f(3, 11);
        var f = p + new Vector2f(-8, 7);
        canvas.FillConvexPolygon([a, b, c, d, e, f], new(43, 50, 70));
        canvas.FillConvexPolygon([a, p + new Vector2f(4, -5), d, e, f], new(103, 119, 139));
        canvas.FillConvexPolygon([f, p + new Vector2f(-2, 2), d, e], new(170, 192, 202));
        canvas.StrokePolyline([p + new Vector2f(-5, -3), p + new Vector2f(0, 2), p + new Vector2f(5, -3)], Mint, 2);
    }

    public static void DrawShards(ICanvas2D canvas, Vector2f p, float fade)
    {
        canvas.StrokeCircle(p, 10 + (1 - fade) * 30, new Color4b(89, 242, 217, (int)(180 * fade)), 2);
        for (var i = 0; i < 7; i++)
        {
            var v = Vector2f.FromPolar(1, i * MathF.Tau / 7);
            var tip = p + v * ((1 - fade) * (34 + i % 3 * 9));
            var side = new Vector2f(-v.Y, v.X) * (3 * fade);
            canvas.FillConvexPolygon([tip + side, tip - side, tip + v * (9 * fade)], i % 2 == 0 ? Mint : new(123, 138, 156));
        }
    }
}
