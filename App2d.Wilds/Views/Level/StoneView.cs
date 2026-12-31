using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Wilds;

namespace App2d.Views.Level;

/// <summary>Inked stone, moving mineral veins, magnetic streamlines and the predicted path of the cast.</summary>
public static class StoneView
{
    private static readonly Color4b Ink = new(29, 28, 42);
    private static readonly Color4b Shade = new(66, 62, 82);
    private static readonly Color4b Side = new(100, 95, 115);
    private static readonly Color4b Face = new(140, 137, 154);
    private static readonly Color4b Light = new(205, 201, 196);
    private static readonly Color4b Gold = new(255, 215, 102);
    private static readonly Color4b Flux = new(36, 235, 240);
    private static readonly Color4b Core = new(235, 255, 243);
    private static readonly Color4b Deep = new(12, 56, 91);

    public static void Draw(Renderer2D renderer, StoneField field)
    {
        var visible = renderer.View.VisibleWorldBounds;
        var time = field.Clock;
        if (field.Carrying is { } caught)
        {
            Trajectory(renderer, field);
            Tether(renderer, field.Hand, caught.Center, time, field.Charge);
        }
        else if (field.Seeking)
        {
            Orbit(renderer, field.Hand, 29, time * 4, .5f);
        }

        for (var i = 0; i < field.Stones.Count; i++)
        {
            var s = field.Stones[i];
            var p = s.Center;
            if (p.X < visible.Min.X - 260 || p.X > visible.Max.X + 260 ||
                p.Y < visible.Min.Y - 180 || p.Y > visible.Max.Y + 180) continue;
            var reach = s == field.Reachable && field.Carrying is null;
            var intensity = s.Held ? .5f + field.Charge * .5f : MathF.Min(1, s.Flux * 2);
            Wake(renderer, s, intensity);
            if (s.Held)
            {
                renderer.DrawWorldDisk(p, s.Radius + 13 + 7 * field.Charge, Flux.WithAlpha(.16f));
                renderer.DrawWorldDisk(p, s.Radius + 5, Core.WithAlpha(.48f));
                Orbit(renderer, p, s.Radius + 9 + 4 * field.Charge, time * -5, intensity);
            }
            Boulder(renderer, s, intensity);
            if (reach)
            {
                var tip = p + new Vector2f(0, s.Radius + 10 + 2.8f * MathF.Sin(time * 4));
                renderer.DrawWorldConvexPolygon([tip, tip + new Vector2f(6, 7), tip + new Vector2f(-6, 7)], Flux, Ink, 1.25f);
            }
            if (s.Held)
            {
                var r = s.Radius + 5;
                Arc(renderer, p, r, MathF.PI / 2, -MathF.Tau * field.Charge, Deep, 4);
                Arc(renderer, p, r, MathF.PI / 2, -MathF.Tau * field.Charge, field.Charge == 1 ? Gold : Core, 2);
            }
        }
        foreach (var strike in field.Strikes)
            if (strike.Speed > 0 && time - strike.Time < .5f) Debris(renderer, strike, time - strike.Time);
    }

    private static Vector2f Ray(float a) => new(MathF.Cos(a), MathF.Sin(a));

    private static void Boulder(Renderer2D g, Stone s, float current)
    {
        var x = Ray(s.Angle) * s.Radius;
        var y = new Vector2f(-x.Y, x.X);
        var p = s.Center;
        Vector2f At(float a, float b) => p + x * a + y * b;
        // Asymmetric decagon with a broad face, broken bevel and a seam of light-catching ore.
        ReadOnlySpan<Vector2f> hull =
        [
            At(-.97f, -.19f), At(-.71f, -.74f), At(-.19f, -.97f), At(.48f, -.88f),
            At(.96f, -.32f), At(.92f, .34f), At(.55f, .86f), At(-.11f, 1),
            At(-.78f, .67f), At(-1, .26f)
        ];
        g.DrawWorldConvexPolygon(hull, Side);
        var a = At(-.62f, .23f);
        var b = At(-.19f, -.55f);
        var c = At(.51f, -.35f);
        var d = At(.39f, .44f);
        var e = At(-.27f, .65f);
        g.DrawWorldConvexPolygon([a, b, c, d, e], Face);
        g.DrawWorldConvexPolygon([a, hull[0], hull[1], b], Side);
        g.DrawWorldConvexPolygon([b, hull[1], hull[2], hull[3], c], Shade);
        g.DrawWorldConvexPolygon([c, hull[3], hull[4]], Ink);
        g.DrawWorldConvexPolygon([d, c, hull[4], hull[5]], Side);
        g.DrawWorldConvexPolygon([d, hull[5], hull[6]], Face);
        g.DrawWorldConvexPolygon([e, d, hull[6], hull[7]], Light);
        g.DrawWorldConvexPolygon([a, e, hull[8], hull[9]], Light);
        g.DrawWorldConvexPolygon([hull[9], hull[0], a], Face);
        g.DrawWorldPolyline([hull[1], b, c, At(.59f, -.08f)], Ink, 1.15f);
        g.DrawWorldPolyline([hull[8], e, At(-.06f, .56f)], Ink, 1);
        g.DrawWorldConvexPolygon([At(-.53f, .2f), At(-.28f, .53f), At(.11f, .44f)], Light);
        g.DrawWorldConvexPolygon([At(-.17f, -.22f), At(.31f, -.13f), c], Side);
        var ore = current > 0 ? Core : new Color4b(150, 217, 210);
        ReadOnlySpan<Vector2f> seam = [hull[0], At(-.25f, .10f), At(-.31f, -.09f), At(.23f, .19f), hull[5]];
        g.DrawWorldPolyline(seam, Ink, 4.2f);
        if (current > 0) g.DrawWorldPolyline(seam, Flux.WithAlpha(.55f * current), 7);
        g.DrawWorldPolyline(seam, ore, 1.35f + 1.5f * current);
        g.DrawWorldSegment(At(.23f, .19f), At(.10f, -.05f), ore, 1.4f);
        g.DrawWorldConvexPolygon(hull, s.Flash > .01f ? Core.WithAlpha(s.Flash * .85f) : null, Ink, 1.6f);
        if (current > 0)
            g.DrawWorldConvexPolygon(hull, null, Flux.WithAlpha(current), 1.05f);
    }

    private static void Tether(Renderer2D g, Vector2f hand, Vector2f center, float time, float charge)
    {
        var reach = center - hand;
        if (reach.LengthSquared() < 1) return;
        var up = Vector2f.Normalize(new Vector2f(-reach.Y, reach.X));
        Span<Vector2f> curve = stackalloc Vector2f[17];
        for (var i = 0; i < 2; i++)
        {
            for (var j = 0; j < curve.Length; j++)
            {
                var t = j / 16f;
                var offset = MathF.Sin(t * MathF.PI) * (7 + charge * 5) * MathF.Sin(time * 10 - 6 * t + i * MathF.PI);
                curve[j] = hand + reach * t + up * offset;
            }
            g.DrawWorldPolyline(curve, Deep.WithAlpha(.65f), 4);
            g.DrawWorldPolyline(curve, i == 0 ? Flux : Core, 1.8f);
            var pulse = (time * 2.5f + i * .5f) % 1;
            g.DrawWorldDisk(curve[(int)(16 * pulse)], 2.8f, Core);
        }
        g.DrawWorldDisk(hand, 8, Flux.WithAlpha(.45f));
        g.DrawWorldDisk(hand, 4.5f, Core);
    }

    private static void Orbit(Renderer2D g, Vector2f p, float r, float a, float intensity)
    {
        for (var i = 0; i < 3; i++)
        {
            var phase = a + i * MathF.Tau / 3;
            Arc(g, p, r, phase, 1.28f, Deep.WithAlpha(intensity), 3.4f);
            Arc(g, p, r, phase, 1.28f, Flux, 1.6f);
            var u = Ray(phase);
            var v = new Vector2f(-u.Y, u.X);
            var q = p + u * r;
            g.DrawWorldConvexPolygon([q + u * 3, q + v * 5, q - u * 3, q - v * 5], Core, Deep, 1);
        }
    }

    private static void Arc(Renderer2D g, Vector2f p, float r, float start, float sweep, Color4b color, float width)
    {
        if (MathF.Abs(sweep) < .01f) return;
        Span<Vector2f> path = stackalloc Vector2f[33];
        VertexGenerator2D.WriteArc(path, p, new(r), start, sweep);
        g.DrawWorldPolyline(path, color, width);
    }

    private static void Trajectory(Renderer2D g, StoneField field)
    {
        Span<Vector2f> path = stackalloc Vector2f[21];
        var n = field.Preview(path);
        for (var j = 1; j < n; j++)
        {
            var alpha = 1 - .7f * j / path.Length;
            var u = path[j] - path[j - 1];
            if (u.LengthSquared() < .1f) break;
            var t = (field.Clock * 4) % 1f;
            var a = path[j - 1] + u * (t * .52f);
            var b = a + u * .39f;
            g.DrawWorldSegment(a, b, Deep.WithAlpha(.8f * alpha), 4);
            g.DrawWorldSegment(a, b, (field.Charge == 1 ? Gold : Core).WithAlpha(alpha), 2);
        }
    }

    private static void Wake(Renderer2D g, Stone s, float power)
    {
        var speed = s.Velocity.Length();
        if (speed < 240 || s.Held) return;
        var normal = new Vector2f(-s.Velocity.Y, s.Velocity.X) / speed;
        var extent = s.Radius * (.25f + power * .43f) * normal;
        Span<Vector2f> left = stackalloc Vector2f[11];
        Span<Vector2f> right = stackalloc Vector2f[11];
        for (var i = 0; i <= 10; i++)
        {
            var p = i == 0 ? s.Center : s.Track[i - 1];
            left[i] = p - extent * (1 - i / 10f);
            right[i] = p + extent * (1 - i / 10f);
        }
        g.DrawWorldQuadStrip(left, right, power > 0 ? Deep.WithAlpha(.52f) : Light.WithAlpha(.42f));
        if (power > 0)
        {
            g.DrawWorldPolyline(left, Flux.WithAlpha(power), 2);
            g.DrawWorldPolyline(right, Core.WithAlpha(power), 2);
            g.DrawWorldPolyline(s.Track, Flux.WithAlpha(.8f * power), 4);
        }
    }

    private static void Debris(Renderer2D g, StoneStrike hit, float age)
    {
        var strength = Math.Clamp(hit.Speed * .001f, .15f, 1);
        var tint = hit.Magnetic ? Flux : Gold;
        var k = age / .22f;
        if (k < 1)
        {
            var radius = (8 + 54 * k) * (.55f + strength * .5f);
            g.DrawWorldCircle(hit.Point, radius, tint.WithAlpha(1 - k), 3 * (1 - k) + 1);
            g.DrawWorldDisk(hit.Point, radius * .76f, Core.WithAlpha(.54f * (1 - k) * (1 - k)));
        }
        var tangent = new Vector2f(-hit.Normal.Y, hit.Normal.X);
        for (var i = 0; i < 5 + 11 * strength; i++)
        {
            var t = age / (.24f + .25f * (i * 17 % 13) / 13);
            if (t >= 1) continue;
            var direction = i * 2.4f + hit.Time;
            var speed = (110 + 260 * strength) * (.6f + .4f * MathF.Sin(i * 3.7f));
            var velocity = speed * (tangent * MathF.Cos(direction) + hit.Normal * (.2f + MathF.Abs(MathF.Sin(direction))));
            var p = hit.Point + velocity * age - Vector2f.UnitY * (age * age * 395);
            if (hit.Magnetic || i % 3 == 0)
            {
                g.DrawWorldSegment(p - velocity * .032f, p, tint.WithAlpha(1 - t), 2.3f);
                g.DrawWorldDisk(p, 1.65f * (1 - t), Core);
            }
            else
            {
                var x = Ray(direction + age * 13) * (2 + 3 * strength) * (1 - t);
                var y = new Vector2f(-x.Y, x.X);
                g.DrawWorldConvexPolygon([p + x, p + y * .65f, p - x * .63f, p - y], i % 2 == 0 ? Side : Light, Ink, .7f);
            }
        }
    }
}
