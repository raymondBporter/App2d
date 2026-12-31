using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Crossing;
using static System.MathF;

namespace App2d.Views.Level;

/// <summary>Geometry only, using the same world axes and line widths as the stock cast.</summary>
internal sealed class CrossingView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly CrossingSession _s;
    private readonly CrossingPlayerInput _input;
    private readonly List<RenderPass2D> _passes = [];
    private static readonly Color4b Ink = new(33, 32, 43), Paper = new(255, 243, 211), Gold = new(255, 197, 89),
        Mint = new(142, 232, 208), Blue = new(44, 134, 164), Skin = new(255, 253, 239), Oak = new(128, 74, 53);
    private readonly Dictionary<int, Vector2f> _shown = [];
    public CrossingView(Scene2D scene, CrossingSession session, CrossingPlayerInput input)
    {
        _scene = scene;
        _s = session;
        _input = input;
        Add(DrawLayers.BackGrass, r => SettlementView.Draw(r, _s.Village));
        Add(DrawLayers.Props, r => MatterView.Draw(r, _s.Matter));
        Add(DrawLayers.Mounts, DrawActors);
        Add(DrawLayers.Feedback, DrawMarks);
    }

    private void Add(int layer, Action<Renderer2D> draw)
    {
        var p = new RenderPass2D(draw);
        _passes.Add(p);
        _scene.Add(p, layer);
    }

    public static void DrawTerrain(Renderer2D r)
    {
        var b = r.View.VisibleWorldBounds;
        void Band(float x, float y, float right, float top, Color4b color) =>
            r.DrawWorldConvexPolygon([new(x, y), new(right, y), new(right, top), new(x, top)], color);
        Band(0, -512, 7680, -96, new(76, 53, 56));
        Band(2816, -124, 3328, -96, new(63, 82, 91));
        Ground(0, 2816);
        Ground(3328, 7680);
        void Ground(int left, int right)
        {
            Band(left, -125, right, 0, new(121, 72, 57));
            Band(left, -50, right, 0, new(166, 95, 60));
            int first = Math.Max(left, (int)(b.Min.X / 32 - 1) * 32);
            for (int x = first; x < right && x < b.Max.X; x += 32)
            {
                int k = x / 32;
                int n = (k * k * 79 + k * 17) % 61;
                Band(x, -107 - n, x + 32, -84, new(121, 72, 57));
                r.DrawWorldConvexPolygon([new(x, -45), new(x + n % 23, -54 - n % 26), new(x + 32, -45)], new(166, 95, 60));
                r.DrawWorldConvexPolygon([new(x, -9), new(x + 19, -12 - n % 16), new(x + 32, -9)], new(67, 95, 62));
                r.DrawWorldDisk(new(x + 9, -28 - n % 23), 2 + n % 5, new(207, 131, 79));
                r.DrawWorldDisk(new(x + 20, -68 - n % 27), 3 + n % 6, new(98, 59, 54));
                if (n % 4 == 0)
                {
                    var a = new Vector2f(x + 7, -99 - n);
                    r.DrawWorldSegment(a, a + new Vector2f(13, 2), new(160, 96, 65), 5, units: StrokeUnits2D.World);
                }
            }
            Band(left, -13, right, 0, new(49, 76, 54));
            Band(left, -9, right, 0, new(105, 158, 70));
            Band(left, -3, right, 0, new(206, 219, 111));
        }
        Band(0, 0, 32, 1536, Ink);
        Band(7648, 0, 7680, 1536, Ink);
        foreach (var (col, height, n) in RiverRoad.Ledges)
        {
            var y = height * 32;
            var x = col * 32;
            if (x > b.Max.X || x + n * 32 < b.Min.X) continue;
            for (int j = 0; j < n; ++j)
            {
                var q = x + j * 32;
                Band(q, y - 17, q + 32, y, Ink);
                Band(q + 1, y - 15, q + 31, y - 2, Oak);
                Band(q + 1, y - 8, q + 31, y - 2, new(201, 134, 77));
                r.DrawWorldDisk(new(q + 16, y - 9), 2.6f, Ink);
            }
        }
    }

    private static void Stroke(Renderer2D r, Vector2f a, Vector2f b, float size, Color4b color)
    {
        r.DrawWorldSegment(a, b, Ink, size + 2.9f, units: StrokeUnits2D.World);
        r.DrawWorldSegment(a, b, color, size, units: StrokeUnits2D.World);
    }

    private static void Glider(Renderer2D r, Vector2f center, float facing, float time)
    {
        var wing = 23 * Sin(13 * time);
        Vector2f P(float x, float y) => center + new Vector2f(x * facing, y);
        foreach (int side in new[] { -1, 1 })
        {
            float h = side > 0 ? wing : wing * .58f + 8;
            r.DrawWorldConvexPolygon([P(-28, 1), P(-47, 12 + h), P(8, 4), P(-10, -6)], Ink);
            r.DrawWorldConvexPolygon([P(-26, 1), P(-41, 11 + h * .86f), P(5, 4)], side > 0 ? Blue : Gold);
        }
        Stroke(r, P(-18, 0), P(10, 4), 11, Blue);
        r.DrawWorldDisk(P(11, 5), 10, Ink);
        r.DrawWorldDisk(P(11, 5), 8, Gold);
        r.DrawWorldConvexPolygon([P(17, 8), P(36, 1), P(17, 1)], Ink);
        r.DrawWorldDisk(P(13, 7), 2, Ink);
        r.DrawWorldDisk(P(14, 8), .72f, Paper);
    }

    private void DrawActors(Renderer2D r)
    {
        float t = _s.Wilds.Time;
        foreach (var mark in _s.Trail)
        {
            var p = new Vector2f(mark.X, mark.Y);
            r.DrawWorldDisk(p, 2.8f, mark.Blood ? new(140, 32, 29) : Oak);
            if (!mark.Blood) r.DrawWorldSegment(p, p + new Vector2f(-mark.Facing * 8, 2), Paper, 1.6f, units: StrokeUnits2D.World);
        }
        foreach (var a in _s.Wilds.Herd.Animals)
        {
            if (!a.Alive || a.Owner < 0 && a.Trust == 0 && a.Coat == 0) continue;
            var center = a.Center + new Vector2f(0, a.Radius + 16 + Sin(t * 4) * 2);
            Color4b color = a.Owner >= 0 ? Mint : Gold;
            r.DrawWorldConvexPolygon([center + new Vector2f(-7, 6), center + new Vector2f(0, -6), center + new Vector2f(7, 6)], color, Ink, 1.6f);
            if (a.Owner >= 0) Stroke(r, a.Center + new Vector2f(-13, 9), a.Center + new Vector2f(14, 6), 5, Blue);
        }
        if (_s.Morphed) Glider(r, _s.Player.Position, _s.Player.Facing, t);
        foreach (var actor in _s.Others)
        {
            var target = new Vector2f(actor.X, actor.Y);
            var old = _shown.GetValueOrDefault(actor.Id, target);
            var pos = _shown[actor.Id] = (old - target).Length() > 160 ? target : Vector2f.Lerp(old, target, .49f);
            if (actor.Morph > 0) { Glider(r, pos, actor.Face, t); continue; }
            float gait = Sin(t * 18) * Min(1, Abs(actor.Vx) / 176), stride = gait * 10;
            float bob = Abs(gait) * 3;
            var coat = actor.Id switch { 0 => Oak, 1 => Blue, 2 => new Color4b(162, 64, 54), _ => new Color4b(86, 153, 84) };
            Vector2f P(float x, float y) => pos + new Vector2f(actor.Face * x, y);
            foreach (int i in new[] { -1, 1 })
            {
                var knee = P(i * stride * .45f + 4, -22 + bob);
                var foot = P(i * (2 + stride), -32 + Max(0, gait * i * 6));
                Stroke(r, P(i * 3, -9 + bob), knee, 4, Ink);
                Stroke(r, knee, foot, 4, Ink);
                Stroke(r, foot, foot + new Vector2f(actor.Face * 5, 0), 4, Oak);
            }
            r.DrawWorldConvexPolygon([P(-7, 11 + bob), P(-21 - Abs(stride), -10 + bob), P(1, -9 + bob)], coat, Ink, 1.5f);
            Stroke(r, P(0, -10 + bob), P(0, 13 + bob), 13, Skin);
            Stroke(r, P(-7, 8 + bob), P(-9 - stride * .55f, -7 + bob), 3.4f, Ink);
            var hand = P(actor.Attack ? 18 : 10 + stride * .53f, actor.Attack ? 8 : -6 + bob);
            Stroke(r, P(6, 10 + bob), hand, 3.5f, Ink);
            if (actor.Attack) Stroke(r, hand, hand + new Vector2f(actor.Face * 48, 9), 4.5f, Paper);
            if (actor.Guard) r.DrawWorldDisk(P(15, 3), 11, Oak);
            r.DrawWorldDisk(P(0, 23 + bob), 12, Ink);
            r.DrawWorldDisk(P(0, 23 + bob), 10.4f, Skin);
            for (int e = -2; e < 6; e += 7) r.DrawWorldDisk(P(e, 24 + bob), 1.55f, Ink);
            Stroke(r, P(-1, 18 + bob), P(4, 18 + bob), .4f, Ink);
            Stroke(r, P(-10, 31 + bob), P(8, 32 + bob), 5, coat);
            r.DrawWorldConvexPolygon([P(-9, 31 + bob), P(-14, 22 + bob), P(-19, 33 + bob)], coat, Ink, 1);
            var arrow = P(0, 47 + bob);
            r.DrawWorldConvexPolygon([arrow + new Vector2f(-6, 9), arrow, arrow + new Vector2f(6, 9)], Mint, Ink, 1.8f);
        }
    }

    private void DrawMarks(Renderer2D r)
    {
        if (!_input.Inspecting) return;
        var b = Nearest();
        if (b != null) r.DrawWorldCircle(b.Center, Max(b.Width, b.Height) + 8, Gold, 2);
    }

    private MatterBody? Nearest() => _s.Matter.Bodies.Where(b => b.Active)
        .MinBy(b => b.Distance(_s.Player.Position));

    public void DrawHud(Renderer2D r)
    {
        var size = r.View.TargetBounds.Size;
        int id = _s.LocalId;
        if (_input.Wheel.Open)
        {
            CrossingWheelView.Draw(r, _input, _s);
            return;
        }
        if (_input.BagOpen)
        {
            SettlementView.DrawPack(r, _s.Village, id, _input);
            return;
        }
        float width = Min(size.X - 32, 450);
        if (width < 120 || size.Y < 220) return;
        float x = size.X - width - 18, y = size.X < 861 ? size.Y - 145 : 20;
        var bg = new Color4b(16, 29, 36, 241);
        void Text(string s, float left, float top, float max, float scale, Color4b color)
        {
            if (s.Length > 0) r.DrawScreenText(s, new(left, top), color, Min(scale, max / Max(1, r.MeasureScreenText(s))));
        }
        void Row(string s, float dy, Color4b color, float scale = .8f) => Text(s, x + 16, y + dy, width - 32, scale, color);
        var here = _s.Player.Position.X;
        if (_input.ShowMap)
        {
            DrawMap();
            return;
        }
        r.DrawScreenRoundedRectangle(new(x, y, x + width, y + 119), 9, bg);
        Row(_s.Village.Status(id), 26, Gold, .91f);
        string prompt = _s.Village.Prompt(id, _s.Player.Position);
        if (prompt.Length == 0 || prompt.StartsWith("Explore", StringComparison.Ordinal) ||
            prompt.StartsWith("{Pack} ", StringComparison.Ordinal) || (here is > 2630 and < 3520 && prompt.StartsWith("{Cart}", StringComparison.Ordinal)))
            prompt = here switch
            {
                > 2500 and < 3450 => "{Chop}  Cut rope or turn sluice    {Ice}  Freeze",
                > 3950 and < 4610 => "{Lightning}  Chain lightning   {Pull}  Pull metal",
                _ => "{Chop}  Chop    {Gravity}  Lift    {Feed}  Feed    {Stay}  Stay"
            };
        Row(_input.Format(prompt), 54, Paper);
        var help = _input.UsingPad ? "Tilt right stick for wheel    LB / RB  Pages    RT  Confirm"
            : "{Pack}  Pack    {Map}  Map & spells    {Inspect}  Inspect";
        Row(_input.Format(_s.Message.Length > 0 ? _s.Message : help), 81, Mint);
        var saving = _s.Authority ? _input.Format("{Save}  Save") : "Host saves";
        Row($"{_s.Network}     {saving}     {(int)here} / 7680", 105, new(181, 198, 194), .68f);
        if (_input.Inspecting && Nearest() is { } b)
        {
            y = y > 200 ? y - 109 : y + 126;
            r.DrawScreenRoundedRectangle(new(x, y, x + width, y + 100), 9, bg);
            var p = b.Profile;
            Row($"{b.Kind}   {p.Kind}   {p.Mass:0.#} kg   {b.Temperature:0} C", 26, Gold);
            Row($"Friction {p.Friction:0.00}   Float {p.Buoyancy:0.00}   HP {b.Health:0}", 54, Paper);
            Row($"Conductivity {p.Conductivity:0.00}    Flammability {p.Flammability:0.00}", 80, Mint);
        }

        void DrawMap()
        {
            string[] lines =
            [
                "THE CROSSING      /      ROAD BOOK",
                _input.UsingPad ? "320   Trade wheel    /    Buy 2 herbs, craft a tonic and hitch the cart"
                    : "320   Buy 2 herbs [{Buy}]   /   {Craft} to brew   /   {Cart} to hitch the cart",
                "1020   {Use} to build   /   1380 timber   /   2200 iron   /   2816 river",
                "3430   Sluice   /   4060 copper   /   5340 farm   /   6950 clinic [{Use}]",
                _input.UsingPad ? "Right stick   Open wheel    /    LB or RB   Pages    /    RT   Confirm"
                    : "{Chop}   Chop   /   {Fire}   Fire   /   {Ice}   Ice   /   {Lightning}   Lightning   /   {Wind}   Wind",
                _input.UsingPad ? "Powers   Fire, ice, lightning, wind, blast, earth, gravity, slow, pull"
                    : "{Blast}   Blast   /   {Earth}   Earth   /   {GravityWell}   Gravity   /   {Slow}   Slow   /   {Pull}   Pull",
                "{Glider}   Glider   /   {Gravity}   Lift   /   {Rockfall}   Rockfall   /   {Rally}   Call a charge",
                "{Feed}   Feed twice   /   {Stay}   Stay or follow   /   {Map}   Close",
                "{Build}   Build lift or repair bridge   /   {ListGoods}   List at cabin"
            ];
            width = Min(size.X - 30, 745);
            x = (size.X - width) * .5f;
            y = (size.Y - 393) * .5f;
            r.DrawScreenRoundedRectangle(new(x, y, x + width, y + 393), 12, bg);
            for (int i = 0; i < lines.Length; ++i) Row(_input.Format(lines[i]), i == 0 ? 37 : 76 + i * 35, i == 0 ? Gold : i >= 4 ? Mint : Paper, i == 0 ? 1.09f : .8f);
            float left = x + 20, end = x + width - 20;
            r.DrawScreenRoundedRectangle(new(left, y + 69, end, y + 73), 2, Oak);
            foreach (int n in new[] { 320, 1020, 1380, 2200, 2816, 3430, 4060, 5340, 6950 })
            {
                float q = left + (end - left) * n / 7680;
                r.DrawScreenRoundedRectangle(new(q - 3, y + 64, q + 3, y + 78), 2, n == 2816 ? Blue : Paper);
            }
            float marker = left + (end - left) * here / 7680;
            r.DrawScreenRoundedRectangle(new(marker - 6, y + 60, marker + 6, y + 82), 5, Gold);
        }
    }

    public void Dispose()
    {
        foreach (var pass in _passes) _scene.Remove(pass);
    }
}
