using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Wilds;
using static System.MathF;

namespace App2d.Views.Level;

/// <summary>Procedural silhouettes in the game's Y-up coordinates. Gait phase follows distance, not the wall clock.</summary>
public static class WildlifeView
{
    private static readonly Color4b Ink = new(33, 36, 46), Ivory = new(255, 239, 194), Gold = new(246, 180, 82);
    private static readonly Color4b TuskShadow = new(186, 148, 104), HornSkin = new(95, 178, 156), HornDark = new(45, 103, 108);
    private static readonly Color4b Red = new(181, 75, 53), Rufous = new(232, 119, 66), Brown = new(102, 47, 52);
    private static readonly Color4b Shade = new(34, 24, 30, 85);

    public static void Draw(Renderer2D renderer, WildlifePack pack)
    {
        var bounds = renderer.View.VisibleWorldBounds;
        foreach (var a in pack.Animals)
        {
            if (!a.Alive && a.TimeLeft <= 0) continue;
            if (a.Position.X < bounds.Min.X - 160 || a.Position.X > bounds.Max.X + 160 ||
                a.Position.Y < bounds.Min.Y - 155 || a.Position.Y > bounds.Max.Y + 160) continue;
            float size = a.IsCalf ? .54f : 1;
            var shadow = new Pen(renderer, new(a.Position.X, a.Ground), size, 1, 1);
            shadow.Oval(0, 1, a.IsPredator ? 33 : 51, 5, Shade, false);
            if (a.DustAge < .32f)
            {
                float p = a.DustAge / .32f;
                for (int i = 0; i < 5; i++)
                {
                    var point = new Vector2f(a.DustX - a.DustSign * (i * 3 + (i + 1) * 6 * p), a.DustY + 4 + (i % 3 + 1) * 8 * p);
                    renderer.DrawWorldDisk(point, (2 + i % 3 + p * 4) * size, new(242, 197, 133, (int)(168 * (1 - p))));
                }
            }
            float collapse = a.Alive ? 1 : .27f + .73f * Math.Clamp((a.TimeLeft - 1.14f) / .51f, 0, 1);
            float fade = a.Alive ? 1 : Math.Min(1, a.TimeLeft * 4);
            var pen = new Pen(renderer, a.Position, size * fade, a.Facing, collapse);
            float jump = Math.Clamp((a.Position.Y - a.Ground) / 21, 0, 1);
            float gait = Math.Min(1, a.Hurry * 2.8f);
            float bounce = 1.45f * Sin(a.Clock * 3.9f) + gait * 2.4f * Cos(2 * a.Phase) - 7 * a.Landing;
            bool brace = a.Action == WildAction.Brace;
            bool blink = !a.Alive || a.Impact > .47f || a.Clock % 3.26f < .094f;
            if (a.IsPredator) Raptor(pen, a, bounce, jump, gait, blink, brace);
            else Ceratops(pen, a.IsCalf, a.Clock, a.Phase, bounce, jump, gait, blink, a.Crouch, brace, a.Impact);
            if (brace && a.TimeLeft < .25f)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float h = a.IsPredator ? 63 : 70;
                    float length = 3 + (.25f - a.TimeLeft) * 48;
                    pen.Line(48 + 8 * i, h, 48 + 12 * i, h + length - 4 * Abs(i), Ivory, 2.4f);
                }
            }
            if (a.Impact > 0)
            {
                var point = a.Center;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * PI / 4;
                    var dir = new Vector2f(Cos(angle), Sin(angle));
                    var start = point + dir * (a.Radius + (1 - a.Impact) * 19);
                    renderer.DrawWorldSegment(start, start + dir * a.Impact * (10 + (i % 3) * 7), Ivory, 3, LineCap2D.Round, StrokeUnits2D.World);
                }
            }
        }
    }

    public static void DrawCalf(Renderer2D renderer, Vector2f feet, float seconds)
    {
        var pen = new Pen(renderer, feet, .54f, -1, 1);
        Ceratops(pen, true, seconds, 0, Sin(seconds * 4) * 1.8f, 0, 0, seconds % 3 < .1f, .19f + .14f * Sin(seconds * 3), false, 0);
    }

    private static void Ceratops(Pen pen, bool calf, float t, float phase, float bounce, float jump, float gait,
        bool blink, float duck, bool brace, float impact)
    {
        var body = calf ? new Color4b(139, 204, 154) : HornSkin;
        if (impact > .63f) body = Ivory;
        var trim = calf ? new Color4b(67, 135, 115) : HornDark;
        var frill = calf ? new Color4b(238, 161, 72) : new Color4b(212, 105, 57);
        float y = 47 + bounce - duck * 4;
        float tail = y + Sin(t * 4 + phase * .27f) * 7;
        pen.Tri(-32, y + 19, -95, tail - 7, -29, y - 10, body);
        pen.Tri(-38, y + 4, -89, tail - 7, -36, y - 8, trim, false);
        Leg(-27, phase + PI, true);
        Leg(28, phase, true);
        pen.Oval(-2, y, 50, 30, body);
        pen.Oval(1, y - 12, 39, 14, new(182, 212, 155), false);
        for (int i = 0; i < 5; i++)
        {
            float x = -34 + 13 * i, spot = y + 21 - x * x * .009f;
            pen.Oval(x, spot, 5.2f, i % 2 == 0 ? 4 : 6, trim, false);
            pen.Oval(x - 4, spot - 8, 2.1f, 2.1f, trim, false);
        }
        Leg(-32, phase, false);
        Leg(24, phase + PI, false);
        float hx = 51 + duck * 6 - impact * 11;
        float hy = y + 10 - duck * 23 + Sin(t * 3) * 1.6f;
        // The bony shield fans back into the neck. Short brow horns distinguish calves even at distance.
        for (int i = 0; i < 5; i++)
        {
            float a = .97f + i * .60f;
            float x = hx - 12 + Cos(a) * 23, h = hy + 6 + Sin(a) * 30;
            pen.Tri(x - 4 * Sin(a), h + 4 * Cos(a), x + 10 * Cos(a), h + 10 * Sin(a), x + 4 * Sin(a), h - 4 * Cos(a), Ivory);
        }
        pen.Oval(hx - 14, hy + 6, 23, 32, trim);
        pen.Oval(hx - 15, hy + 8, 19, 27, frill, false);
        pen.Oval(hx - 24, hy + 10, 4, 7, Gold, false);
        pen.Oval(hx - 13, hy + 24, 4, 6, Gold, false);
        Horn(hx + 9, hy + 9, calf ? 15 : 31, 19 - 7 * duck, TuskShadow);
        pen.Oval(hx + 3, hy, 25, 21, body);
        pen.Oval(hx + 16, hy - 9, 15, 10, new(173, 199, 146), false);
        pen.Tri(hx + 23, hy, hx + 36, hy - 6, hx + 30, hy - 17, TuskShadow);
        Horn(hx + 24, hy - 1, 10, calf ? 9 : 16, Ivory);
        Horn(hx - 4, hy + 12, calf ? 15 : 29, 18 - 10 * duck, Ivory);
        pen.Line(hx + 17, hy - 12, hx + 30, hy - 10, Ink, 1.8f);
        pen.Dot(hx + 21, hy - 5, 1.6f, Ink);
        Eye(pen, hx + 7, hy + 4, calf ? 6.2f : 4.7f, blink, brace || duck > .9f);
        void Horn(float x, float cy, float w, float h, Color4b fill) =>
            pen.Tri(x - 6, cy, x + w, cy + h, x + 6, cy - 4, fill);
        void Leg(float x, float cycle, bool far)
        {
            var c = far ? trim : body;
            float swing = Sin(cycle) * 18 * gait;
            float toe = x + swing + jump * (x > 0 ? -9 : 11);
            float bottom = 4 + Math.Max(0, Cos(cycle)) * 11 * gait + jump * 11;
            float knee = x + swing * .51f + (x > 0 ? 3 : -4);
            float level = (y + bottom) * .44f;
            pen.Limb(x, y - 6, knee, level, 17, c);
            pen.Limb(knee, level + 3, toe, bottom + 4, 13, c);
            pen.Oval(toe + 2, bottom, 9.4f, 4.8f, far ? HornDark : TuskShadow);
            pen.Line(toe + 4, bottom - 3, toe + 4, bottom + 1, Ink, 1.1f);
        }
    }

    private static void Raptor(Pen p, WildAnimal a, float bounce, float jump, float gait, bool blink, bool brace)
    {
        float t = a.Clock, phase = a.Phase;
        var skin = a.Impact > .58f ? Ivory : Red;
        float y = 43 + bounce - 9 * a.Crouch;
        float tip = y + 4 + 7 * Sin(t * 3 - phase * .23f);
        p.Tri(-9, y + 12, -90, tip, -10, y - 9, skin);
        p.Tri(-18, y, -85, tip, -17, y - 7, Brown, false);
        Leg(phase + PI, true);
        p.Oval(0, y, 32, 18, skin);
        p.Oval(11, y - 7, 19, 9, Rufous, false);
        float hx = 48 - a.Crouch * 14 + (a.Attacking ? 11 : 0) - 8 * a.Impact;
        float hy = y + 16 - a.Crouch * 6 - (a.Attacking ? 13 : 0) + Sin(5 * t) * 2;
        p.Limb(21, y + 2, hx - 3, hy - 3, 15, skin);
        p.Line(19, y - 5, hx - 2, hy - 7, Rufous, 5);
        for (int i = 0; i < 5; i++)
        {
            float x = -22 + 10 * i, crest = y + 16 - x * x * .009f;
            p.Tri(x - 9, crest + 7, x + 4, crest - 1, x, crest - 10, Brown, false);
        }
        Leg(phase, false);
        p.Limb(21, y + 1, 17, y - 11, 5, Red);
        p.Limb(17, y - 11, 34, y - 7, 4.2f, Red);
        p.Tri(31, y - 6, 39, y - 14, 36, y - 6, Ivory);
        p.Tri(hx - 2, hy + 5, hx - 25, hy + 18, hx - 10, hy - 1, Brown);
        float jaw = (brace ? 11 : a.Attacking ? 4 : 1) + 2 * Sin(t * 4);
        p.Tri(hx - 9, hy - 4, hx + 22, hy - 6, hx + 19, hy - jaw - 10, Brown);
        p.Limb(hx - 7, hy - 8, hx + 19, hy - jaw - 9, 5, Rufous);
        p.Oval(hx, hy, 16, 13, skin);
        p.Oval(hx + 14, hy - 1, 15, 7, skin);
        p.Line(hx + 5, hy - 5, hx + 25, hy - 6, Ink, 2);
        p.Dot(hx + 22, hy + 1, 1.6f, Ink);
        if (brace || a.Attacking)
            for (int i = 0; i < 4; i++)
            {
                float x = hx + 9 + 4 * i;
                p.Tri(x - 2, hy - 6, x + 2, hy - 6, x, hy - 11, Ivory, false);
            }
        Eye(p, hx - 2, hy + 3, 5, blink, true);
        void Leg(float cycle, bool far)
        {
            var fill = far ? Brown : skin;
            float swing = Sin(cycle) * 22 * gait;
            float toe = -9 + swing + (far ? 9 : -7);
            float low = 3 + Math.Max(0, Cos(cycle)) * 14 * gait + jump * 9;
            float knee = 3 + .4f * swing;
            p.Limb(-12, y, knee, y - 15, 15, fill);
            p.Limb(knee, y - 15, toe - 7, low + 10, 7, fill);
            p.Limb(toe - 7, low + 10, toe, low, 5, fill);
            p.Line(toe, low, toe + 13, low, Ink, 5);
            p.Tri(toe + 4, low + 1, toe + 9, low + 10, toe + 10, low + 1, Ivory);
        }
    }

    private static void Eye(Pen p, float x, float y, float radius, bool blink, bool angry)
    {
        if (blink) { p.Line(x - radius, y, x + radius, y - 1, Ink, 2); return; }
        p.Dot(x, y, radius + 1.2f, Ink);
        p.Dot(x, y, radius, angry ? Gold : Ivory);
        p.Dot(x + 1, y, radius * .62f, Ink);
        p.Dot(x + 1.8f, y + 1, radius * .23f, Ivory);
        if (angry) p.Line(x - 6, y + 6, x + 6, y + 2, Ink, 2.5f);
    }

    private readonly struct Pen(Renderer2D renderer, Vector2f feet, float scale, int facing, float vertical)
    {
        private Vector2f Point(float x, float y) => feet + new Vector2f(x * scale * facing, y * scale * vertical);
        public void Dot(float x, float y, float radius, Color4b fill) => renderer.DrawWorldDisk(Point(x, y), radius * scale, fill);
        public void Line(float x, float y, float xx, float yy, Color4b fill, float width) =>
            renderer.DrawWorldSegment(Point(x, y), Point(xx, yy), fill, scale * width, LineCap2D.Round, StrokeUnits2D.World);
        public void Limb(float x, float y, float xx, float yy, float width, Color4b fill)
        {
            Line(x, y, xx, yy, Ink, width + 3.1f);
            Line(x, y, xx, yy, fill, width);
        }
        public void Tri(float x, float y, float xx, float yy, float tx, float ty, Color4b fill, bool edge = true) =>
            renderer.DrawWorldConvexPolygon([Point(x, y), Point(xx, yy), Point(tx, ty)], fill, edge ? Ink : null, 1.5f * scale);
        public void Oval(float x, float y, float rx, float ry, Color4b fill, bool edge = true)
        {
            Span<Vector2f> ring = stackalloc Vector2f[16];
            for (var i = 0; i < ring.Length; i++)
            {
                var (s, c) = SinCos(i * Tau / ring.Length);
                ring[i] = Point(x + c * rx, y + s * ry);
            }
            renderer.DrawWorldConvexPolygon(ring, fill, edge ? Ink : null, 1.75f * scale);
        }
    }
}
