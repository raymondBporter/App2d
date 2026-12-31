using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Crossing;
using static System.MathF;

namespace App2d.Views.Level;

/// <summary>All silhouettes and effects use world-space geometry. No sprite sheets or sampled art.</summary>
public static class MatterView
{
    private static readonly Color4b Ink = new(35, 33, 43), Brown = new(114, 61, 43), Pine = new(189, 110, 60),
        Sun = new(252, 183, 87), Straw = new(255, 220, 148), Shade = new(51, 68, 91), Silver = new(137, 167, 178),
        Bright = new(222, 249, 245), Cyan = new(66, 225, 243), Red = new(197, 58, 39), Deep = new(107, 41, 43),
        Leaf = new(77, 144, 65), Olive = new(155, 189, 67), Jungle = new(26, 95, 73);

    private readonly struct Pen(Renderer2D r, Vector2f origin, float angle = 0)
    {
        private readonly float _c = Cos(angle), _s = Sin(angle);
        public Vector2f P(float x, float y) => origin + new Vector2f(_c * x + _s * y, _c * y - _s * x);
        public void Line(float x, float y, float u, float v, float w, Color4b c) =>
            r.DrawWorldSegment(P(x, y), P(u, v), c, w, units: StrokeUnits2D.World);
        public void Dot(float x, float y, float radius, Color4b c) => r.DrawWorldDisk(P(x, y), radius, c);
        public void Ring(float x, float y, float radius, float width, Color4b c) =>
            r.DrawWorldCircle(P(x, y), radius, c, width, StrokeUnits2D.World);
        public void Tri(float a, float b, float c, float d, float e, float f, Color4b color) =>
            r.DrawWorldConvexPolygon([P(a, b), P(c, d), P(e, f)], color);
        public void Box(float x, float y, float w, float h, Color4b color) =>
            r.DrawWorldConvexPolygon([P(x, y), P(x + w, y), P(x + w, y + h), P(x, y + h)], color);
        public void Timber(float x, float y, float u, float v, float width)
        {
            Line(x, y, u, v, width + 3, Ink);
            Line(x, y, u, v, width, Brown);
            Line(x, y + 1, u, v + 1, width * .67f, Pine);
            Line(x, y + width * .31f, u, v + width * .31f, 1.3f, Sun);
        }
    }

    public static void Draw(Renderer2D r, MatterField field)
    {
        var bounds = r.View.VisibleWorldBounds;
        var t = field.Time;
        if (bounds.Max.X > MatterField.Left && bounds.Min.X < MatterField.Right + 110) Water(r, field);
        if (field.HasLift && field.LiftX > bounds.Min.X - 130 && field.LiftX < bounds.Max.X + 130)
            Lift(r, field);
        foreach (var b in field.Bodies)
        {
            if (b.X < bounds.Min.X - 320 || b.X > bounds.Max.X + 320) continue;
            if (!b.Active)
            {
                if (b.Kind == MatterKind.Rope && b.X > MatterField.Right) Rig(new(r, b.Center), b, t);
                continue;
            }
            var pen = new Pen(r, b.Center, b.Angle);
            switch (b.Kind)
            {
                case MatterKind.Tree:
                    Tree(new(r, new(b.X, 0), b.Angle + b.Flash * .25f), b, t);
                    break;
                case MatterKind.Log:
                    pen.Timber(-108, 0, 108, 0, 18);
                    pen.Timber(-19, 4, -30, 20, 6);
                    pen.Timber(45, 0, 58, 13, 5);
                    pen.Dot(102, 0, 10, Ink); pen.Dot(102, 0, 8, Straw); pen.Ring(102, 0, 5, 1.5f, Brown);
                    break;
                case MatterKind.Cargo:
                case MatterKind.Crate:
                    Crate(pen, b.Width, b.Height);
                    break;
                case MatterKind.Bridge:
                    pen.Timber(-31, 0, 31, 0, 8);
                    for (int j = -1; j <= 1; j += 2) { pen.Dot(j * 21, 0, 2.5f, Ink); pen.Dot(j * 21, 1, 1, Straw); }
                    break;
                case MatterKind.Rope: Rig(pen, b, t); break;
                case MatterKind.Keg: Keg(pen, b, t); break;
                case MatterKind.Pole: Pole(pen, b, t); break;
                case MatterKind.Ingot:
                    pen.Box(-19, -14, 38, 28, Ink);
                    pen.Box(-17, -12, 34, 24, Shade);
                    pen.Box(-16, -1, 32, 11, Silver);
                    pen.Box(-16, 8, 32, 3, Bright);
                    pen.Box(-13, -11, 5, 20, Ink); pen.Box(8, -11, 5, 20, Ink);
                    pen.Box(-12, -10, 3, 19, Sun); pen.Box(9, -10, 3, 19, Sun);
                    break;
                case MatterKind.Sluice:
                    Sluice(pen, new(r, b.Center), field.Draining);
                    break;
                case MatterKind.Column:
                    if (b.Rise > 1)
                    {
                        float h = b.Height;
                        pen.Box(-48, -h, 96, h * 2, Ink);
                        pen.Box(-45, -h, 90, h * 2 - 2, new(137, 71, 51));
                        pen.Box(-44, -h, 68, h * 2 - 2, Pine);
                        for (int j = 0; j < 4; ++j)
                            pen.Tri(-38 + 15 * j, h - 2, -16 + 15 * j, h - 2, -28 + 15 * j, -h + 2, Brown);
                        pen.Box(-48, h - 5, 96, 6, Olive);
                    }
                    break;
                case MatterKind.Boulder:
                case MatterKind.Vein: Ore(pen, b.Kind == MatterKind.Vein); break;
            }
            if (b.Burning) Flames(new(r, b.Center), b.Height, t);
            if (b.Kind == MatterKind.Keg && b.Burning)
            {
                float fuse = Math.Clamp(b.Life / .38f, 0, 1);
                pen.Ring(0, 0, 32 + fuse * 28, 2.4f, Red.WithAlpha(1 - fuse * .84f));
            }
            if (b.Frost > 0)
            {
                pen.Box(-b.Width, b.Height - 6, 2 * b.Width, 6, Bright);
                for (int j = -1; j < 2; ++j) pen.Tri(j * 10 - 4, b.Height, j * 10 + 4, b.Height, j * 10, b.Height - 17 - j * 5, Cyan);
            }
            if (b.Slow > 0 || b.Reverse > 0 || b.Shock > 0)
            {
                var c = b.Slow > 0 ? new Color4b(199, 148, 255) : b.Reverse > 0 ? Sun : Cyan;
                for (int j = 0; j < 3; j++)
                {
                    float a = t * 5 + j * Tau / 3, x = Cos(a) * (b.Width + 8), y = Sin(a) * (b.Height + 8);
                    pen.Dot(x, y, 3, c); pen.Dot(x, y, 1.5f, Bright);
                }
                if (b.Shock > 0) pen.Ring(0, 0, b.Height + 3 + 3 * Sin(t * 27), 1.6f, Cyan);
            }
            if (b.Health < b.Profile.Durability && b.Kind is not MatterKind.Tree && b.Height > 12)
            {
                pen.Line(-7, b.Height, 0, b.Height * .61f, 2, Ink);
                pen.Line(0, b.Height * .61f, -5, b.Height * .48f, 2, Ink);
                pen.Line(-5, b.Height * .48f, 5, -4, 2, Ink);
            }
            if (b.Flash > .07f) pen.Dot(0, 0, Min(26, b.Height + 1), new(255, 250, 213, 128));
        }
        foreach (var f in field.Effects) Effect(r, f, t - f.Born);
    }

    private static void Tree(Pen p, MatterBody b, float t)
    {
        p.Tri(-34, 0, 0, 53, 31, 0, Ink);
        p.Tri(-29, 2, 0, 48, 26, 2, Brown);
        p.Timber(0, 0, 0, 193, 25);
        p.Timber(0, 94, -53, 141, 11);
        p.Timber(5, 115, 58, 165, 10);
        p.Timber(-37, 129, -39, 154, 6);
        p.Line(-7, 7, -9, 113, 2.5f, Sun);
        p.Line(4, 14, 6, 76, 2.5f, Brown);
        p.Dot(2, 77, 7, Brown); p.Dot(2, 77, 5, Sun); p.Dot(1, 77, 3, Brown);
        if (b.Health < b.Profile.Durability) p.Tri(-16, 28, 6, 36, -16, 43, Straw);
        ReadOnlySpan<Vector2f> crown = [new(-55, 154), new(59, 165), new(29, 192), new(-30, 199), new(0, 225), new(-9, 159)];
        int i = 0;
        foreach (var c in crown)
        {
            float x = c.X + Sin(2 * t + i) * 2.5f, y = c.Y + Cos(t + i) * 1.8f, s = i == 4 ? 41 : 38;
            p.Dot(x, y, s + 2, Ink); p.Dot(x, y, s, Jungle); p.Dot(x - 3, y + 7, s - 5, Leaf);
            p.Dot(x - 10, y + 16, s * .45f, Olive);
            p.Dot(x + 7, y + 21, 8, Olive); p.Dot(x + 16, y - 12, 5, Jungle);
            p.Tri(x - 30, y + 2, x - 16, y + 7, x - 31, y - 8, Leaf);
            p.Tri(x - 17, y + 26, x - 6, y + 29, x - 20, y + 17, new(220, 219, 102));
            i++;
        }
    }

    private static void Crate(Pen p, float w, float h)
    {
        p.Box(-w, -h, w * 2, h * 2, Ink);
        p.Box(-w + 2, -h + 2, w * 2 - 4, h * 2 - 4, Sun);
        p.Box(-w + 6, -h + 6, w * 2 - 12, h * 2 - 12, Brown);
        for (float i = -w + 13; i < w - 6; i += 10) p.Line(i, -h + 6, i, h - 6, 2, Pine);
        p.Timber(-w + 5, -h + 5, w - 5, h - 5, 5);
        p.Timber(-w + 5, h - 5, w - 5, -h + 5, 5);
        for (int i = -1; i < 2; i += 2) for (int j = -1; j < 2; j += 2) p.Dot(i * (w - 4), j * (h - 4), 1.6f, Ink);
    }

    private static void Rig(Pen p, MatterBody b, float t)
    {
        if (b.X < MatterField.Right + 1)
        {
            p.Timber(0, -51, 0, 47, 11);
            p.Dot(0, 48, 8, Ink); p.Dot(0, 48, 6, Sun);
            int sign = b.X < 3072 ? 1 : -1;
            for (int i = 0; i < 10; i++)
            {
                float x = sign * i * 25.2f, y = 40 - i * (10 - i) * 1.33f;
                float u = x + sign * 25.2f, v = 40 - (i + 1) * (9 - i) * 1.33f;
                p.Line(x, y, u, v, 5, Ink); p.Line(x, y, u, v, 2.6f, Straw);
                if (i % 2 == 1) { p.Line(x, y, x, -34, 2.8f, Brown); p.Line(x + 1, y, x + 1, -34, 1.4f, Sun); }
            }
            p.Tri(0, 40, 26 * sign, 35 + Sin(5 * t) * 3, 0, 22, Red);
        }
        else
        {
            p.Timber(-81, -178, -81, 56, 13);
            p.Timber(-81, -8, -32, 51, 10);
            p.Timber(-100, 53, 25, 53, 12);
            p.Dot(0, 43, 14, Ink); p.Dot(0, 43, 11, Silver); p.Dot(0, 43, 6, Shade);
            if (!b.Active)
            {
                float x = Sin(t * 2.6f) * 5;
                p.Line(0, 40, x, 9, 4, Ink);
                p.Line(0, 40, x, 9, 2, Straw);
                p.Line(x, 9, x + 3, 4, 2, Straw);
                p.Line(x, 9, x - 2, 3, 1.5f, Straw);
                return;
            }
            p.Line(0, 40, 0, -46, 6, Ink); p.Line(0, 40, 0, -46, 3, Straw);
            p.Line(0, -45, -31, -46, 4, Brown); p.Line(0, -45, 31, -46, 4, Brown);
        }
        for (int i = 0; i < 4; i++) p.Line(-8, i * 4, 8, i * 4 + 2, 3, Red);
    }

    private static void Keg(Pen p, MatterBody b, float t)
    {
        p.Box(-20, -25, 40, 50, Ink);
        p.Box(-18, -23, 36, 46, Deep);
        p.Box(-14, -23, 25, 46, Red);
        p.Box(-13, -22, 4, 43, new(250, 113, 56));
        for (int i = -1; i < 2; i += 2)
        {
            p.Box(-22, i * 16 - 4, 44, 8, Ink);
            p.Box(-20, i * 16 - 2, 40, 4, Silver);
            p.Dot(-12, i * 16, 1.6f, Shade); p.Dot(12, i * 16, 1.6f, Shade);
        }
        p.Line(-5, -6, 5, 6, 4, Straw); p.Line(-5, 6, 5, -6, 4, Straw);
        p.Line(0, 24, 4, 33, 4, Ink); p.Line(4, 33, 10, 33, 3, Ink);
        if (b.Burning) p.Dot(10, 33, 4 + 2 * Sin(t * 41), Sun);
    }

    private static void Pole(Pen p, MatterBody b, float t)
    {
        p.Box(-8, -37, 16, 63, Ink); p.Box(-5, -36, 10, 61, Shade);
        p.Box(-3, -35, 3, 61, Silver);
        p.Box(-17, -37, 34, 7, Ink);
        for (int i = 0; i < 6; i++)
        {
            p.Line(-10, 5 * i - 9, 10, 5 * i - 7, 6, Ink);
            p.Line(-9, 5 * i - 9, 9, 5 * i - 7, 3, Pine);
            p.Line(-7, 5 * i - 8, -2, 5 * i - 7, 2, Straw);
        }
        p.Dot(0, 32, 13, Ink); p.Dot(0, 32, 11, Pine); p.Dot(-2, 34, 8, Sun); p.Dot(-4, 37, 3, Bright);
        if (b.Shock > 0) p.Dot(0, 32, 17 + 3 * Sin(t * 39), new(84, 233, 255, 157));
    }

    private static void Lift(Renderer2D r, MatterField f)
    {
        var p = new Pen(r, new(f.LiftX, 0));
        float y = f.LiftY;
        float counter = 259 - y;
        p.Timber(-108, 271, 108, 271, 14);
        p.Timber(-87, 260, 87, 260, 7);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float x = sign * 82;
            p.Timber(x, 0, x, 286, 14);
            p.Timber(x, 221, sign * 36, 266, 8);
            p.Timber(x, 45, sign * 112, 0, 9);
            p.Box(x - 12, 0, 24, 17, Ink);
            p.Box(x - 10, 3, 20, 10, Shade);
            p.Dot(x, 9, 2.4f, Silver);
            p.Line(sign * 66, y, sign * 66, 269, 5, Ink);
            p.Line(sign * 66, y, sign * 66, 269, 2.3f, Straw);
            p.Line(sign * 98, counter, sign * 98, 269, 5, Ink);
            p.Line(sign * 98, counter, sign * 98, 269, 2.3f, Straw);
            p.Box(sign * 98 - 9, counter - 15, 18, 29, Ink);
            p.Box(sign * 98 - 7, counter - 13, 14, 24, Shade);
            p.Box(sign * 98 - 6, counter - 13, 5, 24, Silver);
            p.Box(sign * 98 - 9, counter + 4, 18, 3, Sun);
            p.Dot(x, 269, 18, Ink);
            p.Dot(x, 269, 15, Brown);
            p.Ring(x, 269, 13, 3, Sun);
            for (int j = 0; j < 4; ++j)
            {
                float a = sign * y / 16 + j * PI / 2;
                p.Line(x, 269, x + Cos(a) * 12, 269 + Sin(a) * 12, 3, Sun);
            }
            p.Dot(x, 269, 6, Ink);
            p.Dot(x, 269, 3, Silver);
            for (int j = 0; j < 3; j++)
            {
                float v = 19 + 72 * j + y % 72;
                if (v > y + 11 && v < 250) p.Line(sign * 66 - 3, v - 2, sign * 66 + 3, v + 2, 2, Sun);
            }
            for (int j = 0; j < 3; j++) p.Line(x - 7, 54 + j * 4, x + 7, 56 + j * 4, 3, f.LiftHealth < 24 ? Red : Straw);
            p.Timber(sign * 66, y + 6, sign * 49, y - 7, 6);
        }
        p.Timber(-76, y - 6, 76, y - 6, 10);
        p.Line(-76, y - 1, 76, y - 1, 2, Straw);
        for (int i = -3; i <= 3; i++)
        {
            p.Dot(i * 21, y - 6, 2.4f, Ink);
            p.Dot(i * 21, y - 5, 1.2f, Silver);
        }
    }

    private static void Sluice(Pen p, Pen fixedPart, bool open)
    {
        fixedPart.Box(-9, -40, 18, 49, Ink); fixedPart.Box(-6, -40, 12, 47, Shade);
        fixedPart.Line(-103, -17, 0, -17, 8, Ink); fixedPart.Line(-103, -17, 0, -17, 4, Silver);
        for (int j = 0; j < 6; j++)
        {
            float a = j * PI / 3;
            p.Line(0, 0, 22 * Cos(a), 22 * Sin(a), 5, Ink);
            p.Line(0, 0, 22 * Cos(a), 22 * Sin(a), 2, Silver);
        }
        p.Ring(0, 0, 22, 9, Ink); p.Ring(0, 0, 22, 5, open ? Cyan : Red);
        p.Dot(0, 0, 7, Ink); p.Dot(0, 0, 4, Sun);
        p.Dot(16, 15, 5, Straw);
    }

    private static void Ore(Pen p, bool ore)
    {
        p.Dot(0, 0, 22, Ink); p.Dot(-1, 1, 19, Shade);
        p.Tri(-17, -4, -1, 19, 10, 4, Silver);
        if (!ore) return;
        p.Box(-36, -31, 72, 22, Ink);
        p.Box(-34, -29, 68, 19, Shade);
        for (int j = -2; j <= 2; j++)
        {
            float x = j * 13, y = 36 - Abs(j) * 13;
            p.Tri(x - 13, -22, x + j * 4, y, x + 13, -22, Ink);
            p.Tri(x - 9, -19, x + j * 4, y - 5, x + 9, -19, new(69, 172, 157));
            p.Tri(x - 9, -19, x + j * 4, y - 5, x, -19, new(143, 242, 201));
            p.Tri(x - 6, -14, x + j * 4, y - 9, x - 3, -12, Bright);
        }
    }

    private static void Water(Renderer2D r, MatterField field)
    {
        float h = 96 + field.WaterLevel, t = field.Time;
        var p = new Pen(r, new(MatterField.Left, -96));
        p.Box(0, 0, 512, h, new(25, 88, 121));
        p.Box(0, h * .33f, 512, h * .67f, new(29, 126, 147));
        p.Box(0, h * .66f, 512, h * .34f, new(44, 174, 173));
        for (int i = 0; i < 17; i++)
        {
            float x = 12 + ((i * 69 + t * field.Flow) % 478 + 478) % 478, y = h * (.18f + .65f * (i * 7 % 17) / 17);
            p.Line(x, y, x + 14, y, 1.4f, new(166, 242, 225, 140));
            p.Dot(x - 6, y + 5, 1.1f, Bright);
        }
        if (field.Freeze > 0)
        {
            p.Box(0, h - 9, 512, 12, new(128, 208, 232));
            p.Box(0, h, 512, 3, Bright);
            for (int i = 0; i < 22; i++)
            {
                p.Tri(i * 23, h - 8, i * 23 + 17, h - 8, i * 23 + 8, h - 18 - (i * 7 % 14), new(166, 226, 251));
                p.Line(i * 23 + 3, h - 7, i * 23 + 10, h - 1, 2, Bright);
            }
        }
        else for (int i = 0; i < 32; i++)
        {
            float y = h + Sin(i + t * 4) * 2, v = h + Sin(i + 1 + t * 4) * 2;
            p.Line(i * 16, y, i * 16 + 16, v, 2.5f, field.WaterCharge > 0 ? Sun : Bright);
            if (field.WaterCharge > 0)
            {
                float d = 4 + 13 * Abs(Sin(i * 93 + 37 * t));
                p.Line(i * 16, y, i * 16 + 9, v + d, 2, Cyan);
                p.Line(i * 16 + 9, v + d, i * 16 + 16, v, 2, Bright);
            }
        }
        p.Box(503, 0, 9, 96, Shade);
        p.Box(503, field.Draining ? 44 : 0, 9, 52, Silver);
    }

    private static void Flames(Pen p, float height, float t)
    {
        for (int j = -2; j <= 2; j++)
        {
            float a = t * 6 + j * 2.9f, x = j * 8, h = height * .45f, y = h + 22 + 14 * Sin(a) + 16 * Cos(j * .97f);
            p.Tri(x - 10, h - 6, x + Sin(a) * 11, y, x + 10, h - 6, Red);
            p.Tri(x - 7, h - 6, x + Sin(a) * 8, y - 6, x + 7, h - 6, Sun);
            p.Dot(x, h - 3, 5, Straw);
            float u = (t * 1.7f + j * 2.3f + 6) % 1;
            p.Dot(x + 11 * Sin(3 * u + j), height + 18 + u * 45, 1.8f - u, Sun);
        }
    }

    private static void Effect(Renderer2D r, MatterFlash f, float age)
    {
        if (age < 0 || age >= .74f) return;
        var p = new Pen(r, new(f.X, f.Y));
        var u = age / .74f;
        if (f.Power == MatterPower.Lightning)
        {
            if (age > .39f) return;
            float x = 0, y = 0;
            for (int j = 1; j <= 11; j++)
            {
                float a = (f.ToX - f.X) * j / 11 + (j == 11 ? 0 : 11 * Sin(97 * j + Floor(age * 29)));
                float b = (f.ToY - f.Y) * j / 11 + (j == 11 ? 0 : 9 * Cos(j * 592 + Floor(age * 32)));
                p.Line(x, y, a, b, 12, new(48, 185, 251, 81));
                p.Line(x, y, a, b, 4, Cyan);
                p.Line(x, y, a, b, 1.9f, Bright);
                x = a; y = b;
            }
            p.Dot(x, y, 11, Bright);
            return;
        }
        bool blast = f.Power == MatterPower.Blast;
        var tint = f.Power switch
        {
            MatterPower.Ice or MatterPower.Wind or MatterPower.Pull => Cyan,
            MatterPower.Gravity or MatterPower.Slow => new Color4b(200, 176, 255),
            _ => Sun
        };
        float progress = 1 - (1 - u) * (1 - u);
        if (blast)
        {
            float rad = 107 * progress + 9;
            p.Dot(0, 0, rad, new(255, 126, 33, (int)(209 * (1 - u))));
            if (u < .46f) p.Dot(0, 0, rad * .71f, Straw);
            for (int j = 0; j < 8; ++j)
            {
                float a = Tau * j / 8, dx = rad * .75f * Cos(a), dy = rad * .7f * Sin(a) + u * 98;
                p.Dot(dx, dy, 27 - 17 * u, new(65, 42, 55, (int)(230 * (1 - u))));
                p.Dot(dx, dy, 23 - 17 * u, new(253, 138, 56, (int)(228 * (1 - u))));
            }
        }
        if (f.Power != MatterPower.Chop && u < .86f)
            p.Ring(0, 0, 8 + progress * (blast ? 145 : 87), 1 + 4 * (1 - u), tint.WithAlpha(1 - u));
        for (int j = 0; j < (blast ? 22 : 10); ++j)
        {
            float a = Tau * j / (blast ? 22 : 10), d = (1 + j % 5 * .19f) * (blast ? 120 : 42) * progress;
            float x = Cos(a) * d, y = Sin(a) * d + 24 * u - 68 * u * u;
            if (f.Power == MatterPower.Wind)
            {
                x = (f.ToX - f.X) * progress * .8f;
                y = j * 12 - 38 + 9 * Sin(progress * 6 + j);
            }
            float length = (f.Power == MatterPower.Wind ? 52 : 8) * (1 - u);
            p.Line(x, y, x + length * (f.Power == MatterPower.Wind ? 1 : Cos(a)), y + length * Sin(a), 1 + 2 * (1 - u), j % 3 == 0 ? Bright : tint);
        }
    }
}
