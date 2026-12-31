using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Level;
using App2d.Simulation.Wilds;
using static System.MathF;

namespace App2d.Views.Level;

/// <summary>Draw all expedition props with the same world-space primitives as the cast.</summary>
internal sealed class FrontierView : IDisposable
{
    private static readonly Color4b Ink = new(34, 32, 43), Bark = new(131, 74, 46), Wood = new(210, 132, 65),
        Light = new(255, 211, 133), Brass = new(255, 172, 46), Leaf = new(103, 153, 66);
    private readonly Scene2D _scene;
    private readonly Frontier _f;
    private readonly GameControls _controls;
    private readonly List<RenderPass2D> _passes = [];

    public FrontierView(Scene2D scene, Frontier frontier, LevelData asset, GameControls controls)
    {
        _scene = scene;
        _f = frontier;
        _controls = controls;
        var sky = new WildScenery();
        void Add(int layer, Action<Renderer2D> draw)
        {
            var pass = new RenderPass2D(draw);
            _passes.Add(pass);
            scene.Add(pass, layer);
        }
        Add(DrawLayers.Trees - 1, r => sky.Draw(r, _f.Time, _f.Storm, _f.Wind,
            _f.Crossing ? "medieval" : Zone.FindAt(asset.Zones.AsSpan(), _f.PlayerPosition)?.Theme ?? "prehistoric"));
        Add(DrawLayers.Props, r =>
        {
            foreach (var gate in _f.Gates) DrawPen(r, gate);
            WildlifeView.Draw(r, _f.Herd);
        });
        Add(DrawLayers.Shots, r =>
        {
            StoneView.Draw(r, _f.Field);
            var age = 4 - _f.CallDelay;
            for (int i = 0; i < 3; ++i)
            {
                float t = (age - .092f * i) / .58f;
                if (t is >= 0 and < 1)
                    r.DrawWorldCircle(_f.CallOrigin, 12 + t * 174, new(255, 238, 151, (int)(215 * (1 - t))), 3);
            }
        });
        Add(DrawLayers.Feedback + 1, r => sky.Foreground(r, _f.Time, _f.Storm, _f.Wind));
    }

    private static void Plank(Renderer2D r, Vector2f a, Vector2f b, float width)
    {
        var scale = r.PixelsPerWorldUnit;
        r.DrawWorldSegment(a, b, Ink, (width + 4) * scale);
        r.DrawWorldSegment(a, b, Bark, width * scale);
        var d = Vector2f.Normalize(b - a);
        var edge = new Vector2f(-d.Y, d.X) * (width * .19f);
        r.DrawWorldSegment(a + edge, b + edge, Wood, width * .56f * scale);
        r.DrawWorldSegment(a + edge * 2, Vector2f.Lerp(a, b, .72f) + edge * 2, Light, scale);
    }

    private void DrawPen(Renderer2D r, PenGate gate)
    {
        var age = _f.Time - gate.HitAt;
        var x = gate.Center.X + 4 * Sin(age * 75) * Max(0, 1 - age * 5);
        var bounds = r.View.VisibleWorldBounds;
        if (x < bounds.Min.X - 340 || x > bounds.Max.X + 340) return;
        Vector2f P(float dx, float y) => new(x + dx, y);
        if (!gate.Open)
        {
            Plank(r, P(-45, 5), P(-44, 87), 9);
            Plank(r, P(45, 5), P(44, 115), 9);
            float flutter = Sin(_f.Time * 7) * 3;
            r.DrawWorldConvexPolygon([P(41, 112), P(79, 97 + flutter), P(41, 87)], Ink);
            r.DrawWorldConvexPolygon([P(44, 108), P(73, 97 + flutter), P(44, 91)], new(224, 64, 44));
            WildlifeView.DrawCalf(r, P(-3, 6), _f.Time);
            for (var i = -1; i <= 1; ++i) Plank(r, P(i * 24, 8), P(i * 24, 73), 3.6f);
            Plank(r, P(-51, 74), P(51, 74), 11);
            for (int i = 0; i < gate.Boards; ++i)
            {
                float u = (i - (gate.Boards - 1) * .5f) * 14;
                r.DrawWorldDisk(P(u, 74), 6, Ink);
                r.DrawWorldDisk(P(u, 74), 4.1f, Brass);
                r.DrawWorldDisk(P(u - 1, 75), 1.6f, Light);
            }
        }
        Plank(r, P(-51, 7), P(51, 7), 9);
        for (var i = -1; i <= 1; i += 2)
        {
            if (gate.Open) Plank(r, P(i * 40, 6), P(i * 57, 18), 7);
            r.DrawWorldDisk(P(i * 44, 7), 3, Ink);
        }
        if (age >= .88f) return;
        for (int i = 0; i < (gate.Open ? 24 : 8); ++i)
        {
            float sign = i % 2 == 0 ? 1 : -1;
            float theta = age * (5 + i) * sign + i;
            var pt = P(sign * (i + age * (62 + i * 57 % 290)), 52 + (166 + i * 79 % 285) * age - 652 * age * age);
            if (pt.Y < 3) continue;
            var d = new Vector2f(Cos(theta), Sin(theta)) * (3 + i % 5 * 2.9f);
            if (i % 3 == 0) Plank(r, pt - d, pt + d, 5);
            else r.DrawWorldDisk(pt, (1 - age) * (i % 5 + 2), i % 3 == 1 ? Light : Brass);
        }
    }

    public static void DrawTrail(Renderer2D r)
    {
        var box = r.View.VisibleWorldBounds;
        void Fill(float x, float y, float right, float top, Color4b c) =>
            r.DrawWorldConvexPolygon([new(x, y), new(right, y), new(right, top), new(x, top)], c);
        Fill(0, -512, 3840, 0, new(105, 60, 50));
        Fill(0, -86, 3840, 0, new(147, 80, 52));
        Fill(0, -37, 3840, 0, new(182, 103, 60));
        for (int i = Math.Max(0, (int)box.Min.X / 42 - 1); i <= Math.Min(91, (int)box.Max.X / 42 + 1); i++)
        {
            int x = i * 42;
            int n = (i * 171 + 11 * i * i) % 53;
            r.DrawWorldConvexPolygon([new(x, -85), new(x + 9 + n / 3, -100 - n), new(x + 45, -85)], new(147, 80, 52));
            r.DrawWorldConvexPolygon([new(x, -35), new(x + 21, -39 - n / 3), new(x + 43, -35)], new(182, 103, 60));
            r.DrawWorldDisk(new(x + n / 2, -56 - n), 2 + n % 5, new(99, 54, 46));
            r.DrawWorldDisk(new(x + 31, -26 - n % 12), 1 + n % 3, new(225, 142, 81));
            r.DrawWorldConvexPolygon([new(x, -10), new(x + 28, -13 - n % 11), new(x + 45, -10)], new(60, 87, 50));
        }
        Fill(0, -14, 3840, 0, Ink);
        Fill(0, -11, 3840, 0, Leaf);
        Fill(0, -4, 3840, 0, new(195, 213, 99));
        Fill(0, 0, 32, 1536, Ink);
        Fill(3808, 0, 3840, 1536, Ink);
        foreach (var (column, height, count) in RescueTrail.Ledges)
        {
            var x = column * 32;
            var y = (height + 1) * 32;
            if (x > box.Max.X || x + count * 32 < box.Min.X) continue;
            Plank(r, new(x, y - 9), new(x + count * 32, y - 9), 14);
            for (int i = 0; i < count; i++)
            {
                Plank(r, new(x + i * 32 + 1, y - 4), new(x + i * 32 + 31, y - 4), 5);
                r.DrawWorldDisk(new(x + i * 32 + 16, y - 11), 2, Ink);
            }
        }
    }

    public void DrawHud(Renderer2D r)
    {
        if (!_f.Rescue) return;
        var size = r.View.TargetBounds.Size;
        var time = TimeSpan.FromSeconds(_f.FinishTime ?? _f.Time);
        var gate = _f.Gates.Where(g => !g.Open).MinBy(g => Abs(g.Center.X - _f.PlayerPosition.X));
        var goal = gate == null ? "Herd reunited" : $"Calves freed   {_f.Rescued} / 3";
        var key = _controls.Badge(GameAction.Gravity);
        var hint = gate == null ? "F4   Race again" :
            _f.Field.Carrying != null ? $"Aim up or down    Release {key} to throw" :
            _f.Field.Reachable != null ? $"Hold {key} to lift a boulder" : "Strike a pen or lure a charge";
        var direction = gate == null ? "" : gate.Center.X < _f.PlayerPosition.X ? "  <" : "  >";
        var width = Min(340, size.X - 32);
        if (width < 110 || size.Y < 135) return;
        var x = size.X - width - 20;
        var y = size.X < 765 ? size.Y - 124 : 24;
        r.DrawScreenRoundedRectangle(new(x, y, x + width, y + 99), 9, new(18, 26, 31, 241));
        var title = $"{goal}     {(int)time.TotalMinutes:00}:{time.Seconds:00}.{time.Milliseconds / 100}{direction}";
        r.DrawScreenText(title, new(x + 16, y + 29), Light, Min(.91f, (width - 32) / r.MeasureScreenText(title)));
        var call = _controls.Badge(GameAction.Rally);
        var rain = _controls.Badge(GameAction.Rockfall);
        if (rain.StartsWith("-/", StringComparison.Ordinal)) rain = rain[2..];
        var extra = $"{call}  Call herd{Cooldown(_f.CallDelay)}      {rain}  Rockfall{Cooldown(_f.RainDelay)}";
        static string Cooldown(float seconds) => seconds > 0 ? $" ({Ceiling(seconds):0}s)" : "";
        r.DrawScreenText(extra, new(x + 16, y + 81), new(133, 228, 219), Min(.74f, (width - 32) / r.MeasureScreenText(extra)));
        r.DrawScreenText(hint, new(x + 16, y + 56), new(222, 239, 229), Min(.77f, (width - 32) / r.MeasureScreenText(hint)));
    }

    public void Dispose()
    {
        foreach (var pass in _passes) _scene.Remove(pass);
    }
}
