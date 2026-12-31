using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Rendering;
using System.Numerics;

namespace App2d.Views.Level;

/// <summary>
/// Vector scenery for the crossing. Coordinates are measured down from the skyline in
/// thousandths of a viewport height. No texture downloads or per-particle scene objects.
/// </summary>
internal sealed class WildScenery
{
    private enum Age { Ferns, Keeps, Dust }
    private static readonly Rectangle2D Paper = Rectangle2D.Create(new(0, 0), new(1, 1));
    private Renderer2D _r = null!;
    private float _unit, _w, _cameraX, _rise, _wind, _storm, _t, _travel, _lastTime;
    private Age _age;

    private static float Sin(float a) => MathF.Sin(a);
    private static float Wrap(float value, float period) => value - MathF.Floor(value / period) * period;
    private static float Noise(int i)
    {
        uint n = unchecked((uint)i * 0x9E3779B9u);
        n = unchecked((n ^ (n >> 16)) * 0x85EBCA6Bu);
        return (n ^ (n >> 13)) * (1f / uint.MaxValue);
    }

    private static Color4b Fade(Color4b c, float alpha) =>
        new((int)c.R, c.G, c.B, (int)Math.Clamp(alpha, 0f, 255f));

    private Color4b Palette(Color4b fern, Color4b keep, Color4b dust, Color4b rain) =>
        Color4b.Lerp(_age == Age.Dust ? dust : _age == Age.Keeps ? keep : fern, rain, _storm);

    private Vector2f P(float x, float y) => _r.View.DeviceToWorld(new(x * _unit, y * _unit));

    private void Tri(float a, float b, float c, float d, float e, float f, Color4b color) =>
        _r.DrawWorldConvexPolygon([P(a, b), P(c, d), P(e, f)], color);

    private void Quad(float a, float b, float c, float d, float e, float f, float g, float h, Color4b color) =>
        _r.DrawWorldConvexPolygon([P(a, b), P(c, d), P(e, f), P(g, h)], color);

    private void Box(float x, float y, float width, float height, Color4b color) =>
        Quad(x, y, x + width, y, x + width, y + height, x, y + height, color);

    private void Line(float x, float y, float x2, float y2, float width, Color4b color) =>
        _r.DrawWorldSegment(P(x, y), P(x2, y2), color, MathF.Max(.7f, width * _unit));

    private void Oval(float x, float y, float rx, float ry, Color4b color, int sides = 14)
    {
        Span<Vector2f> p = stackalloc Vector2f[sides];
        for (int i = 0; i < sides; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / sides);
            p[i] = P(x + c * rx, y + s * ry);
        }
        _r.DrawWorldConvexPolygon(p, color);
    }

    private void Wash(float y1, float y2, Color4b top, Color4b bottom)
    {
        var transform = Matrix3x2.CreateScale(_w * _unit, (y2 - y1) * _unit)
            * Matrix3x2.CreateTranslation(0, y1 * _unit) * _r.View.DeviceToWorldMatrix;
        _r.Draw(Paper, transform, new LinearGradientShader(bottom, top));
    }

    public void Draw(Renderer2D renderer, float seconds, float storm, float wind, string theme)
    {
        _r = renderer;
        _unit = renderer.View.TargetBounds.Height / 1000f;
        _w = renderer.View.TargetBounds.Width / _unit;
        var centre = renderer.View.DeviceToWorld(renderer.View.TargetBounds.Center);
        _cameraX = centre.X;
        // The two level origins use different altitudes. Keep the horizon in sight above deep falls.
        _rise = Math.Clamp((centre.Y - (centre.Y > 2000f ? 4200 : 0) - 80) * .14f, -65, 85);
        _age = theme.Contains("medieval", StringComparison.OrdinalIgnoreCase) ? Age.Keeps :
            theme.Contains("wasteland", StringComparison.OrdinalIgnoreCase) ? Age.Dust : Age.Ferns;
        _storm = Math.Clamp(storm, 0, 1);
        _wind = Math.Clamp(wind, -1, 1);
        // Integrate changes of wind. Multiplying the current gust by elapsed time would
        // teleport the clouds as the wind reverses.
        if (seconds < _lastTime) _travel = 0;
        _travel += (seconds - _lastTime) * _wind;
        _t = _lastTime = seconds;

        var zenith = Palette(new(32, 117, 146), new(69, 99, 151), new(118, 82, 111), new(26, 37, 66));
        var mid = Palette(new(117, 196, 192), new(172, 191, 212), new(239, 147, 96), new(76, 105, 129));
        var horizon = Palette(new(255, 222, 154), new(255, 225, 186), new(255, 218, 139), new(159, 186, 185));
        Wash(-1, 216, zenith, mid);
        Wash(216, 454 + _rise, mid, horizon);
        Wash(454 + _rise, 1001, horizon, mid);

        float sunX = _w * (.71f - .09f * Sin(_cameraX * .00044f)), sunY = 194 + .34f * _rise;
        for (int i = 6; i > 0; --i)
        {
            float r = 60 + i * i * 4;
            Oval(sunX, sunY, r, r, new(255, 222, 125, (int)((43 - i * 5) * (1 - _storm))), 48);
        }
        Oval(sunX, sunY, 57, 57, Fade(new(255, 250, 192), 255 - 221 * _storm), 48);
        Clouds();
        Lightning();
        Flock();
        Peaks();
        Valley();
        if (_storm < .9f)
        {
            for (int j = 0; j < 7; ++j)
            {
                float d = (j - 4.6f) * 104 + 26 * Sin(_t * .24f + j * 19);
                float b = j % 3 == 0 ? 69 : j % 3 == 1 ? 18 : 39;
                float light = (1 - _storm) * (14 + 7 * Sin(_t * .35f + j));
                Quad(sunX + .09f * d, sunY + 42, sunX + .09f * (d + b), sunY + 42,
                    sunX + d + b, 733, sunX + d, 733, Fade(new(255, 235, 147), light));
            }
        }
        if (_storm > 0) Rain(false);
    }

    private void Clouds()
    {
        for (int row = 0; row < 2; ++row)
        {
            float step = 440 + row * 127;
            float shift = _cameraX * (.026f + .02f * row) - _travel * (15 + 17 * row) - _t * 4;
            int start = (int)MathF.Floor(shift / step);
            for (int i = start - 1; i < start + _w / step + 2; ++i)
            {
                int k = 314 + i * 13 + row;
                float x = i * step - shift + 146 * Noise(k);
                float y = 265 - 149 * row + 47 * Sin(k) + .34f * _rise;
                float s = .62f + .28f * Noise(k + 1) + .38f * row + .48f * _storm;
                float h = s * (.47f + .71f * _storm);
                var c = Color4b.Lerp(row == 0 ? new(255, 228, 181) : new(240, 241, 226),
                    row == 0 ? new(81, 105, 131) : new Color4b(47, 60, 86), _storm);
                var light = Color4b.Lerp(c, new(255, 248, 212), .54f - .43f * _storm);
                var shade = Color4b.Lerp(c, new(75, 111, 141), .18f + .09f * _storm);
                Oval(x + 18 * s, y, 203 * s, 15 * h, shade, 22);
                for (int b = 0; b < 5; ++b)
                {
                    float cx = x + s * (b - 2) * 54, r = 32 + 19 * Noise(k + b) + (2 - Math.Abs(b - 2)) * 21;
                    float cy = y - .35f * r * h;
                    Oval(cx, cy - 4 * h, r * s, r * h * .67f, light, 20);
                    Oval(cx + 5 * s, cy + 3 * h, r * s, r * h * .66f, c, 20);
                }
                Oval(x + 12 * s, y + 4 * h, 170 * s, 12 * h, shade, 18);
                Oval(x - 122 * s, y + 26 * h, 76 * s, 3 * h, c);
                Oval(x + 94 * s, y + 35 * h, 41 * s, 2 * h, c);
            }
        }
    }

    private void Peaks()
    {
        var far = Palette(new(150, 181, 165), new(157, 169, 190), new(202, 138, 112), new(105, 132, 151));
        var near = Palette(new(104, 156, 152), new(120, 141, 173), new(168, 103, 86), new(78, 108, 130));
        for (int row = 0; row < 2; ++row)
        {
            float shift = _cameraX * (.064f + row * .045f) + row * 200;
            const int step = 361;
            int start = (int)MathF.Floor(shift / step);
            var c = row == 0 ? far : near;
            var light = Color4b.Lerp(c, new(255, 234, 192), .27f - _storm * .14f);
            var dark = Color4b.Lerp(c, new(58, 70, 110), .13f);
            for (int i = start - 1; i < start + _w / step + 3; i++)
            {
                var k = i * 17 + row * 47;
                float x = i * step - shift + 40 * Sin(k + 2);
                float y = 217 + 110 * Noise(k + 5) + _rise * .5f + row * 77;
                float baseY = 580 + _rise;
                float ledge = _age == Age.Dust ? 83 : 12 + 17 * Noise(k + 3);
                float lip = y + (_age == Age.Dust ? 6 : 26);
                Quad(x - 411, baseY, x - ledge, y, x + ledge, lip, x + 389, baseY, c);
                Tri(x - 282, baseY, x - ledge, y, x - 108, baseY, dark);
                Tri(x - ledge, y, x + ledge, lip, x + 125, baseY, light);
                Tri(x + ledge, lip, x + 198, baseY, x + 274, baseY, light);
                Tri(x - ledge, y, x - 109, y + 47, x - 234, baseY, c);
                Tri(x - ledge, y, x - 109, y + 47, x - 72, y + 37, dark);
                if (_age == Age.Keeps)
                {
                    var ice = Color4b.Lerp(light, new(244, 245, 229), .55f - .28f * _storm);
                    Tri(x - ledge, y, x - 88, y + 64, x + ledge, lip, ice);
                    Tri(x + ledge, lip, x + 24, y + 85, x - 17, y + 35, ice);
                    Tri(x + ledge, lip, x + 65, y + 62, x + 28, y + 48, ice);
                }
                if (_age == Age.Dust)
                {
                    Quad(x - 91, y + 3, x + 86, y + 6, x + 122, y + 86, x - 119, y + 93, c);
                    Box(x - 85, y, 166, 8, light);
                    Box(x - 82, y + 23, 175, 5, dark);
                    Box(x + 17, y + 34, 69, 29, light);
                    Box(x - 36, y + 43, 13, 46, dark);
                }
            }
        }
    }

    private void Valley()
    {
        var fog = Palette(new(204, 216, 173), new(201, 199, 195), new(248, 189, 129), new(142, 166, 180));
        var far = Palette(new(75, 130, 124), new(79, 110, 138), new(144, 83, 74), new(61, 86, 115));
        var near = Palette(new(45, 99, 92), new(52, 78, 106), new(97, 63, 71), new(43, 62, 90));
        float floor = 494 + _rise;
        Wash(floor - 132, floor + 4, Fade(fog, 0), fog);
        Wash(floor + 4, 1001, fog, far);
        float shift = _cameraX * .161f - (_age == Age.Ferns ? _t * 10 : 0);
        const int gap = 814;
        int first = (int)MathF.Floor(shift / gap);
        for (int i = first - 1; i < first + _w / gap + 2; ++i)
        {
            float x = i * gap - shift + 152;
            if (_age == Age.Ferns)
            {
                Grazer(x, floor, 1f, far, i * 3);
                Grazer(x + 194, floor, .56f, far, i * 3 + 2);
            }
            else if (_age == Age.Keeps) Castle(x, floor, far);
            else
            {
                for (int j = 0; j < 5; ++j)
                {
                    float h = 55 + 109 * Noise(52 + j + i);
                    float b = x + 41 * j;
                    Quad(b - 31, floor, b - 11, floor - h, b + 14, floor - h, b + 33, floor, far);
                    Quad(b - 23, floor - h, b + 25, floor - h - 4, b + 18, floor - h + 16, b - 18, floor - h + 16, far);
                }
            }
        }
        Wash(floor - 64, floor + 4, Fade(fog, 0), fog);
        for (int row = 0; row < 2; ++row)
        {
            float pan = _cameraX * (.21f + row * .141f);
            var c = row == 0 ? Color4b.Lerp(far, fog, .21f) : near;
            const int step = 42;
            int start = (int)MathF.Floor(pan / step);
            float Ridge(float k) => floor - 9 + 94 * row + 28 * Sin(k * .32f + row) + 13 * Sin(k * .81f);
            for (int i = start - 3; i < start + _w / step + 4; ++i)
            {
                float x = i * step - pan, y = Ridge(i);
                Quad(x, y, x + step, Ridge(i + 1), x + step, 1001, x, 1001, c);
                if (_age == Age.Dust)
                {
                    Tri(x, y + 5, x + 11, y - 19, x + 57, y + 19, c);
                    if (i % 3 == 1) Line(x, y + 4, x + 32, y + 11, 2, far);
                }
                else if (_age == Age.Keeps)
                {
                    for (int b = 0; b < 3; ++b)
                    {
                        float h = 28 + 98 * MathF.Pow(Noise(71 + 3 * i + b), 3);
                        float stem = x + b * 14;
                        Tri(stem - h * .23f, y + 20, stem + _wind * 4, y - h, stem + h * .23f, y + 20, c);
                        Tri(stem - h * .19f, y - h * .25f, stem + _wind * 4, y - h, stem + h * .19f, y - h * .25f, c);
                    }
                }
                else
                {
                    Oval(x, y + 4, 44, 21 + 18 * Noise(i + 6), c, 10);
                    if (i % 5 == 0 || Noise(i + 47) > .87f)
                    {
                        float h = 49 + 106 * Noise(i + 33);
                        float top = x + 23 * Sin(i) + _wind * 5;
                        Quad(x - 7, y + 15, top - 3, y - h, top + 3, y - h, x + 7, y + 15, c);
                        for (int j = -3; j <= 3; ++j)
                        {
                            float tip = top + j * 21 + _wind * 14 + 3 * Sin(_t * 1.6f + j + i);
                            float sy = y - h + j * j * 5 - 29;
                            float mid = (top + tip) * .5f;
                            Tri(top, y - h + 8, mid - 12, sy - 17, mid + 12, sy - 17, c);
                            Tri(mid - 12, sy - 17, mid + 12, sy - 17, tip, sy + 15, c);
                        }
                    }
                }
            }
            if (row == 0) Wash(floor - 70, floor + 63, Fade(fog, 0), Fade(fog, 175));
        }
        Wash(floor + 64, 1001, Fade(near, 0), near);
    }

    private void Grazer(float x, float ground, float s, Color4b ink, float phase)
    {
        if (x < -178 * s || x > _w + 248 * s) return;
        float walk = _t * 1.76f + phase;
        float y = ground - (89 + 2 * Sin(walk * 2)) * s;
        var shadow = Color4b.Lerp(ink, new(31, 55, 78), .23f);
        for (int i = 0; i < 4; ++i)
        {
            float hip = x + s * ((i % 2 == 0 ? -46 : 41) + (i / 2 - .5f) * 9);
            float a = walk + (i % 2) * 1.48f + i / 2 * 3.14f;
            float foot = hip - 14 * s * Sin(a);
            float bottom = ground - MathF.Max(0, Sin(a - 1.57f)) * 6 * s;
            var color = i < 2 ? shadow : ink;
            Quad(hip - 17 * s, y, hip + 19 * s, y, foot + 9 * s, bottom, foot - 9 * s, bottom, color);
            Oval(foot + 3 * s, bottom, 12 * s, 5 * s, color);
        }
        // Taper a continuously bent neck and tail along their visible spines.
        Span<Vector2f> left = stackalloc Vector2f[23], right = stackalloc Vector2f[23];
        float headX = x, headY = y;
        for (int j = 0; j < 23; ++j)
        {
            float u = j / 22f;
            float tx = x - (42 + 196 * u) * s;
            float ty = y + (27 * u + 12 * Sin(u * 4 - .5f) + u * 9 * Sin(walk * .6f - u * 4)) * s;
            float r = (.9f + 22 * (1 - u) * (1 - u)) * s;
            left[j] = P(tx, ty - r);
            right[j] = P(tx, ty + r);
        }
        _r.DrawWorldQuadStrip(left, right, ink);
        Oval(x, y, 72 * s, 39 * s, ink, 30);
        Oval(x + 37 * s, y - 7 * s, 43 * s, 34 * s, ink, 22);
        for (int j = 0; j < 23; ++j)
        {
            float u = j / 22f;
            headX = x + s * (53 + 87 * u + 13 * Sin(u * 5.9f) + u * 8 * Sin(_t * .83f + phase));
            headY = y - s * (12 + 133 * u + u * 11 * Sin(_t * .71f + phase));
            float r = (8 + 23 * (1 - u) * (1 - u)) * s;
            left[j] = P(headX - r, headY - .44f * r);
            right[j] = P(headX + r, headY + .44f * r);
        }
        _r.DrawWorldQuadStrip(left, right, ink);
        Oval(headX + 6 * s, headY, 16 * s, 11 * s, ink);
        Oval(headX + 16 * s, headY + 3 * s, 13 * s, 7 * s, ink);
        Oval(headX + 8 * s, headY - 2 * s, 1.4f * s, 1.4f * s, shadow, 8);
    }

    private void Castle(float x, float y, Color4b ink)
    {
        if (x < -142 || x > _w + 142) return;
        Box(x - 114, y - 91, 228, 91, ink);
        for (int i = -2; i <= 2; ++i)
        {
            float h = 112 + 32 * (2 - Math.Abs(i)) + 16 * Sin(i * 4);
            float b = x + i * 56, top = y - h;
            Box(b - 19, top, 38, h, ink);
            Box(b - 24, top, 48, 11, ink);
            Tri(b - 26, top, b, top - 53, b + 26, top, ink);
            Line(b, top - 48, b, top - 81, 2, ink);
            float tip = b + (_wind < 0 ? -1 : 1) * (25 + 9 * MathF.Abs(_wind));
            Tri(b, top - 81, b, top - 67, tip, top - 73 + 5 * Sin(_t * 5 + i), new(152, 78, 72));
            for (int j = -1; j <= 1; ++j)
                Box(b + j * 9 - 2, top + 24, 4, 13, new(255, 213, 137, 165));
        }
    }

    private void Flock()
    {
        var ink = Palette(new(42, 81, 84), new(64, 74, 101), new(92, 58, 74), new(28, 41, 63));
        float lead = Wrap(_t * 42 + _travel * 8 - _cameraX * .075f + 336, _w + 341) - 25;
        for (int i = 0; i < 11; ++i)
        {
            float x = lead - i * 19 - 19 * Noise(i + 3);
            float y = 154 + _rise * .4f + (i % 2 == 0 ? 6 : -4) * i + 15 * Sin(_t * .91f - i * .3f) + 22 * Noise(i + 4);
            float f = Sin(_t * 6.3f + i * 9 + Sin(_t));
            float w = 7 + Noise(i + 9) * 8;
            for (int side = -1; side <= 1; side += 2)
            {
                float elbow = x + w * side * .46f;
                Tri(x, y + 1, elbow, y - 4 + 4 * f, elbow, y + 4 * f, ink);
                Tri(elbow, y - 4 + 4 * f, x + w * side, y + w * .61f * f, elbow, y + 4 * f, ink);
            }
        }
    }

    private void Lightning()
    {
        float age = Wrap(_t - 1.25f, 4.7f);
        if (_storm < .5f || age > .39f) return;
        int strike = (int)MathF.Floor((_t - 1.25f) / 4.7f);
        float flash = Math.Clamp((_storm - .5f) * 3, 0, 1) * MathF.Pow(1 - age / .39f, 2);
        float x = (.18f + Noise(strike + 87) * .64f) * _w;
        Box(0, 0, _w, 1000, Fade(new(194, 226, 255), 62 * flash));
        Branch(x, 60, 18, 1);
        void Branch(float px, float py, int steps, int direction)
        {
            for (int i = 0; i < steps; ++i)
            {
                float dx = direction * (steps > 10 ? 6 : 17) + (Noise(i * 51 + strike + steps) - .5f) * 59;
                float dy = 13 + 18 * Noise(i + 31);
                Line(px, py, px + dx, py + dy, 12, Fade(new(141, 188, 255), 78 * flash));
                Line(px, py, px + dx, py + dy, steps > 10 ? 3 : 1.6f, Fade(new(239, 252, 255), 255 * flash));
                if (steps > 10 && (i == 4 || i == 9)) Branch(px, py, 10 - i / 2, i == 4 ? -1 : 1);
                px += dx;
                py += dy;
            }
        }
    }

    private void Rain(bool front)
    {
        int count = Math.Min(640, (int)(_w * (front ? .084f : .19f)));
        for (int i = 0; i < count; ++i)
        {
            int k = 43 * i + (front ? 1125 : 348);
            float size = Noise(k + 2);
            float speed = (front ? 1420 : 926) + 440 * size;
            float x = Wrap(Noise(k) * (_w + 150) + _travel * speed * .47f - _cameraX * (front ? .93f : .49f), _w + 150) - 75;
            float y = Wrap(Noise(k + 1) * 1100 + _t * speed, 1100) - 50;
            float length = (front ? 27 : 14) + 19 * size;
            float alpha = Math.Clamp((_storm - Noise(k + 3) * .74f) * 4, 0, 1) * (front ? 65 : 57);
            if (alpha > 1)
                Line(x, y, x + length * _wind * .47f, y + length, front ? 1.8f : 1.05f, Fade(new(211, 239, 248), alpha));
        }
    }

    public void Foreground(Renderer2D renderer, float seconds, float storm, float wind)
    {
        if (renderer != _r) return;
        if (storm > 0)
        {
            Box(0, 0, _w, 1000, Fade(new(21, 40, 80), storm * 33));
            Rain(true);
        }
        int count = Math.Min(62, (int)(_w * .027f));
        for (int i = 0; i < count; ++i)
        {
            float size = 1 + 2 * Noise(19 + i), angle = seconds * 1.8f + i * 4.77f;
            float x = Wrap(_travel * (74 + size * 42) + seconds * 11 + Noise(i + 35) * _w - _cameraX * (.45f + .15f * size), _w + 34) - 17;
            float y = 460 + 233 * Noise(i + 8) + 45 * Sin(angle) + 71 * Sin(angle * .32f);
            float alpha = (102 + 71 * Sin(1.7f * angle)) * (1 - storm);
            var c = Fade(new(255, 242, 163), alpha);
            Tri(x - size * 2, y + size * Sin(angle), x, y - size, x + size * 2, y - size * Sin(angle), c);
            Line(x, y, x + 7 * wind, y - 5 * Sin(angle), .9f, c);
        }
    }
}
