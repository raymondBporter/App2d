using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Crossing;
using static System.MathF;

namespace App2d.Views.Level;

/// <summary>The same ink, flat shapes and jointed movement at every zoom. The stall stripes
/// mark the two ends of the route and the bottle above the door marks the clinic.</summary>
public static class SettlementView
{
    private static readonly Color4b Ink = new(33, 33, 44), Oak = new(141, 82, 54), Pine = new(218, 151, 83),
        Paper = new(255, 237, 191), Brass = new(255, 188, 62), Red = new(193, 64, 44),
        Leaf = new(81, 155, 83), Mint = new(135, 233, 187), Sea = new(40, 129, 140),
        Iron = new(115, 144, 173), Shade = new(74, 53, 54), Lime = new(165, 204, 90);

    private readonly struct Brush(Renderer2D r, float x, float seconds)
    {
        private Vector2f P(float a, float b) => new(x + a, b);
        public bool Visible => x >= r.View.VisibleWorldBounds.Min.X - 202 && x <= r.View.VisibleWorldBounds.Max.X + 202;

        public void Box(float a, float b, float w, float h, Color4b c, float outline = 1.6f) =>
            r.DrawWorldConvexPolygon([P(a, b), P(a + w, b), P(a + w, b + h), P(a, b + h)], c, outline > 0 ? Ink : null, outline);
        public void Tri(float a, float b, float d, float e, float f, float g, Color4b c, float outline = 1.5f) =>
            r.DrawWorldConvexPolygon([P(a, b), P(d, e), P(f, g)], c, outline > 0 ? Ink : null, outline);
        public void Line(float a, float b, float d, float e, Color4b c, float width) =>
            r.DrawWorldSegment(P(a, b), P(d, e), c, width, units: StrokeUnits2D.World);
        public void Disc(float a, float b, float size, Color4b c, float border = 1.3f)
        {
            if (border > 0) r.DrawWorldDisk(P(a, b), size + border, Ink);
            r.DrawWorldDisk(P(a, b), size, c);
        }
        public void Beam(float a, float b, float d, float e, float width = 6)
        {
            Line(a, b, d, e, Ink, width + 3);
            Line(a, b, d, e, Oak, width);
            Line(a, b + width * .25f, d, e + width * .25f, Pine, width * .35f);
        }
        public void Mark(float y, Color4b fill)
        {
            float v = y + Sin(5f * seconds + x * .013f) * 3f;
            Tri(-7, v + 8, 7, v + 8, 0, v, fill);
        }

        private void Window(float a, float b, bool lit)
        {
            Box(a - 13, b - 10, 26, 29, Oak, 2);
            Box(a - 10, b - 7, 20, 23, lit ? Brass : new(44, 71, 81));
            Line(a, b - 8, a, b + 17, Ink, 2);
            Line(a - 11, b + 3, a + 11, b + 3, Ink, 2);
            Box(a - 16, b - 12, 32, 4, Pine);
        }

        public void House(bool clinic, int stage)
        {
            if (!Visible) return;
            if (stage == 0)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Beam(i * 70, 0, i * 70, 30);
                    Beam(i * 61, 26, i * 80, 26);
                }
                Beam(-49, 7, 49, 7, 10);
                Beam(-32, 18, 31, 18, 8);
                Box(-22, 25, 44, 25, Pine);
                Box(-8, 28, 16, 10, Shade);
                Tri(-12, 37, 0, 46, 12, 37, Red);
                Mark(55, Brass);
                return;
            }
            var roof = clinic ? Sea : Red;
            if (stage == 2)
            {
                for (int i = 0; i < 6; ++i)
                {
                    float p = (seconds * .48f + i / 6f) % 1;
                    Disc(47 + p * 28 + Sin(6 * p + seconds * 1.3f) * 6, 140 + 76 * p, 5 + 13 * p, new(232, 240, 212, (int)(127 * (1 - p))), 0);
                }
            }
            Box(38, 79, 18, 60, Oak);
            Box(35, 134, 24, 8, Shade);
            Box(-74, 1, 148, 86, Paper, 3);
            Tri(-74, 86, 0, 140, 74, 86, Pine);
            for (int j = -1; j <= 1; j += 2)
            {
                Beam(71 * j, 1, 71 * j, 86, 8);
                Beam(72 * j, 60, 48 * j, 85);
                Window(j * 43, 46, stage == 2);
                Beam(j * 87, 76, 0, 143, 9);
                Line(j * 84, 84, 0, 148, Ink, 15);
                Line(j * 84, 84, 0, 148, roof, 11);
                Line(j * 83, 89, 0, 152, clinic ? Mint : Pine, 2);
            }
            Beam(-78, 86, 78, 86);
            Beam(-74, 8, 74, 8, 10);
            Box(-17, 4, 34, 58, Shade, 3);
            Box(-13, 6, 26, 53, Oak);
            for (int j = -1; j <= 1; j++) Line(j * 6, 7, j * 6, 57, Pine, 1);
            Disc(8, 32, 2, Brass);
            if (clinic)
            {
                Disc(0, 107, 17, stage == 2 ? Mint : Paper, 2);
                Item(4, 0, 107);
                Mark(162, stage == 2 ? Mint : Brass);
                if (stage == 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float q = (i * .25f + seconds * .45f) % 1;
                        Star(35 + i * 9, 40 + q * 50, 4 * Sin(PI * q), Mint);
                    }
            }
            else
            {
                Window(0, 103, true);
                if (stage == 2)
                {
                    for (int i = 0; i < 3; i++) Plant(89 + i * 21, 23, 1, 12);
                    Box(75, 0, 71, 17, Oak);
                    Box(72, 14, 78, 6, Pine);
                }
            }
        }

        public void MarketStall(bool east, int stock)
        {
            if (!Visible) return;
            var drape = east ? Sea : Red;
            float phase = (seconds + (east ? 16 : 0)) % 75f;
            var walk = Math.Clamp(Min(phase - 50, 71 - phase) / 4f, 0, 1);
            var dx = -43 - walk * 72;
            var pace = walk is > 0 and < 1 ? Sin(seconds * 11) : 0;
            Beam(-84, 7, -84, 110);
            Beam(82, 7, 82, 110);
            Beam(-88, 89, 86, 89);
            Beam(-84, 55, -53, 89);
            Beam(82, 55, 51, 89);
            for (int i = 0; i < 4; i++)
            {
                float u = 14 + i * 14;
                Line(u, 88, u, 76 + i % 3 * 3, Ink, 1.6f);
                Disc(u, 73 + i % 3 * 3, 4, i % 2 == 0 ? Brass : Mint);
            }
            Person(dx, 0, phase < 60 ? -1 : 1, pace, false, false, drape);
            Box(-88, 1, 175, 26, Oak, 3);
            for (int i = -3; i <= 3; i++) Box(-10 + i * 22, 3, 20, 22, Pine, 1);
            Box(-92, 24, 184, 8, Pine, 2);
            for (int i = 0; i < Math.Min(5, stock); i++) Item(i % 2 == 0 ? 0 : 4, 3 + i * 16, 42 + i % 2 * 4);
            // Each stripe terminates in its own scalloped valance.
            for (int i = 0; i < 9; i++)
            {
                int a = -99 + i * 22;
                var c = i % 2 == 0 ? drape : Paper;
                Box(a, 94, 22, 24, c, 1.3f);
                Disc(a + 11, 94, 10.8f, c, 1.1f);
                Box(a + 1, 93, 20, 7, c, 0);
            }
            Beam(-103, 119, 103, 119, 4);
            Beam(-59, 119, -59, 145, 4);
            Tri(-57, 143, -18, 135 + 4 * Sin(6 * seconds), -57, 124, drape);
            Mark(127, Brass);
        }

        public void Person(float dx, float y, int facing, float pace, bool guard, bool alert, Color4b coat)
        {
            var bob = Abs(pace) * 2 + Sin(seconds * 3 + x) * .65f;
            for (int j = -1; j <= 1; j += 2)
            {
                float foot = dx + j * (5 + 6 * pace);
                float step = y + 3 + Max(0, j * pace) * 5;
                Line(dx + j * 4, y + 23 + bob, foot, step, Ink, 5);
                Line(foot - 3, step, foot + 4, step, Ink, 4);
                Line(dx + 7 * j, y + 39 + bob, dx + j * (10 - pace * 5), y + 24 + bob, Ink, 4);
                Disc(dx + j * (10 - pace * 5), y + 24 + bob, 2.6f, Paper);
            }
            Box(dx - 9, y + 20 + bob, 18, 22, coat, 2.2f);
            Box(dx - 10, y + 22 + bob, 20, 4, Shade, 1);
            Box(dx - 2, y + 22 + bob, 5, 4, Brass, 1);
            float head = y + 52 + bob;
            Disc(dx, head, 10, Paper, 1.8f);
            Line(dx + facing - 4, head - 3, dx + facing + 3, head - 3, Ink, 1f);
            if ((seconds + x * .008f) % 3 > .08f)
                for (int j = -1; j <= 1; j += 2) Disc(dx + facing * 3 + j * 3, head + 1, 1.25f, Ink, 0);
            if (guard)
            {
                Box(dx - 11, head + 4, 22, 9, Iron);
                Box(dx - 13, head + 3, 26, 4, Shade);
                Box(dx - 2, head + 7, 4, 8, Brass);
                var shaft = dx + facing * 15;
                Beam(shaft, y + 5, shaft + 3 * pace, head + 9, 2);
                Tri(shaft + 3 * pace - 4, head + 7, shaft + 3 * pace + 4, head + 7, shaft + 3 * pace, head + 19, Iron, 1);
                if (alert)
                {
                    Disc(dx, head + 25, 2.5f, Red);
                    Box(dx - 2, head + 31, 4, 12, Red);
                }
            }
            else
            {
                Box(dx - 10, head + 6, 20, 9, coat, 1.5f);
                Box(dx - 13, head + 4, 26, 4, Brass);
                Tri(dx + 7, head + 13, dx + 13, head + 22, dx + 13, head + 14, Mint, 1);
            }
        }

        public void Mill()
        {
            if (!Visible) return;
            Box(-37, 0, 74, 127, Paper, 2.5f);
            Tri(-48, 126, 0, 173, 48, 126, Red, 3);
            Box(-10, 1, 20, 36, Shade);
            Window(0, 66, false);
            for (int j = 0; j < 4; j++)
            {
                float a = seconds * .54f + j * PI / 2;
                var d = new Vector2f(Cos(a), Sin(a));
                var n = new Vector2f(-d.Y, d.X);
                var center = P(0, 117);
                var q = center + d * 22;
                var f = center + d * 103;
                r.DrawWorldConvexPolygon([q, f, f + n * 20, q + n * 9], new(248, 207, 136), Ink, 1.5f);
                Beam(0, 117, d.X * 107, 117 + d.Y * 107, 4);
            }
            Disc(0, 117, 9, Brass, 2);
        }

        public void Plant(float dx, float h, float growth, float y = 0)
        {
            float lean = 3 * Sin(seconds * 2.5f + dx * .32f);
            float b = y + growth * h;
            Line(dx, y, dx + lean, b, Ink, 2.7f);
            for (int j = -1; j <= 1; j += 2)
            {
                float u = dx + lean;
                Tri(u, b - 7, u + 14 * j * growth, b + 5, u + 9 * j * growth, b - 6, j == 1 ? Lime : Leaf, 1);
            }
            Disc(dx + lean, b + 2, 3.1f, Brass);
        }

        public void Site(int key, float progress, bool trapping, bool caught)
        {
            if (!Visible) return;
            switch (key)
            {
                case 0:
                    for (int i = -2; i <= 2; i++) Plant(i * 12, 32 - Abs(i) * 5, progress);
                    break;
                case 1:
                    for (int i = 0; i < (progress >= 1 ? 3 : 1); i++)
                    {
                        Beam(-32 + i * 6, 7 + i * 10, 32 - i * 3, 7 + i * 10, 10);
                        Disc(31 - i * 3, 7 + i * 10, 5, Pine);
                    }
                    break;
                case 2:
                    Tri(-36, 0, -4, 31, 20, 0, Iron, 2);
                    Tri(-12, 0, 13, 43, 34, 0, Shade, 2);
                    if (progress >= 1) { Item(2, 12, 23); Star(-4, 33, 6, Paper); }
                    break;
                case 3:
                    for (int i = -4; i <= 4; i++)
                    {
                        float a = i * 11;
                        float b = progress * (49 - i % 3 * 4);
                        var lean = Sin(seconds * 2 + i * .34f) * 5;
                        Line(a, 3, a + lean, b, Oak, 2.4f);
                        for (int j = 0; j < 4; j++) Disc(a + lean + 2 * (j % 2 == 0 ? 1 : -1), b - 4 * j, 2.7f, Brass, .6f);
                    }
                    break;
                case 5:
                    Beam(-26, 4, -26, 51);
                    Beam(-31, 48, 18, 48);
                    if (trapping)
                    {
                        Line(6, 48, 6, 30, Pine, 2);
                        r.DrawWorldCircle(P(6, 19), 11, Pine, 2, StrokeUnits2D.World);
                        if (caught) Item(5, 6, 19);
                    }
                    break;
            }
            if (progress >= 1) Mark(key == 5 ? 56 : 46, Mint);
        }

        public void Star(float a, float b, float radius, Color4b c)
        {
            if (radius <= 0) return;
            Line(a - radius, b, a + radius, b, c, 2);
            Line(a, b - radius * 1.3f, a, b + radius * 1.3f, c, 2);
        }
        public void Item(int i, float a, float b)
        {
            switch (i)
            {
                case 0:
                    Tri(a - 4, b - 6, a - 9, b + 9, a + 3, b + 6, Leaf, 1);
                    Tri(a + 4, b - 5, a, b + 6, a + 11, b + 9, Lime, 1);
                    Box(a - 5, b - 4, 10, 4, Brass, 1);
                    break;
                case 1: Beam(a - 12, b - 4, a + 9, b + 4, 9); Disc(a + 8, b + 4, 4, Pine); break;
                case 2:
                    Tri(a - 11, b - 6, a - 3, b + 10, a + 9, b - 7, Iron);
                    Tri(a - 4, b - 1, a + 8, b + 6, a + 11, b - 7, Paper, 1);
                    break;
                case 3: Disc(a, b, 8, Pine); Box(a - 6, b + 6, 12, 4, Brass); break;
                case 4:
                    Box(a - 3, b, 6, 9, Paper);
                    Disc(a, b - 2, 7, Mint, 1.6f);
                    Disc(a - 3, b, 1.8f, Paper, 0);
                    Box(a - 4, b + 6, 8, 4, Pine, 1);
                    break;
                case 5:
                    Box(a - 8, b - 8, 16, 16, Oak, 1.5f);
                    Tri(a - 7, b + 7, a - 11, b + 11, a + 4, b + 8, Pine, 1);
                    Line(a - 5, b + 3, a + 5, b - 2, Pine, 2);
                    break;
                case 6: r.DrawWorldCircle(P(a, b), 8, Brass, 3, StrokeUnits2D.World); break;
            }
        }
    }

    private static void Cart(Renderer2D r, SettlementState world)
    {
        var cart = world.Cart;
        var pen = new Brush(r, cart.X, world.Clock);
        if (!pen.Visible) return;
        var y = cart.Y + 2.5f * cart.Bounce + Min(1, Abs(cart.Vx) / 160) * Sin(cart.Spin * 3);
        var a = cart.Tilt;
        float h = cart.Y;
        if (cart.Driver >= 0 && world.Players.TryGetValue(cart.Driver, out var driver))
        {
            float dx = driver.LastX - cart.X;
            float sign = dx < 0 ? -1 : 1;
            float end = driver.LastY + 2;
            float sag = Min(15, Max(0, 81 - Abs(dx)) * .58f);
            float mid = (end + y + 27) * .5f - sag;
            float mx = (dx + sign * 30) * .5f;
            pen.Line(30 * sign, y + 27, mx, mid, Ink, 4);
            pen.Line(mx, mid, dx, end, Ink, 4);
            pen.Line(30 * sign, y + 27, mx, mid, Pine, 1.8f);
            pen.Line(mx, mid, dx, end, Pine, 1.8f);
            int n = 0;
            for (int i = 0; i < driver.Bag.Count && n < 5; i++)
            {
                if (driver.Bag[i] < 1) continue;
                pen.Item(i, -24 + 12 * n, y + 38 + (n % 2) * 7);
                ++n;
            }
        }
        else pen.Mark(y + 48, Brass);
        // Cargo rails pitch as the axle accelerates, the wheel stays planted.
        for (int i = -1; i <= 1; i += 2)
        {
            float yy = y + i * 30 * a;
            pen.Beam(i * 27, yy + 14, i * 33, yy + 39, 6);
        }
        pen.Beam(-33, y + 18 - 33 * a, 33, y + 18 + 33 * a, 10);
        pen.Beam(-37, y + 30 - 37 * a, 37, y + 30 + 37 * a, 9);
        for (int i = -1; i <= 1; i += 2) pen.Disc(i * 29, y + 30 + i * 29 * a, 2, Brass, .9f);
        for (int k = -1; k <= 1; k += 2)
        {
            float xx = k * 21;
            pen.Disc(xx, h + 14, 13, Oak, 2);
            pen.Disc(xx, h + 14, 9, Shade, 1.5f);
            for (int i = 0; i < 3; i++)
            {
                float theta = i * PI / 3 + cart.Spin;
                float u = 10 * Cos(theta), v = 10 * Sin(theta);
                pen.Line(xx + u, h + 14 + v, xx - u, h + 14 - v, Pine, 2.3f);
            }
            pen.Disc(xx, h + 14, 3, Brass);
        }
        if (Abs(cart.Vx) > 100 && cart.Y < 8)
        {
            for (int k = 0; k < 5; k++)
            {
                float t = (world.Clock * 2.5f + k * .2f) % 1;
                float dx = -Sign(cart.Vx) * (28 + t * 44);
                pen.Disc(dx, h + 6 + 13 * t, 2 + 3 * t, new(255, 223, 164, (int)(145 * (1 - t))), 0);
            }
        }
    }

    public static void Draw(Renderer2D r, Settlement s)
    {
        var world = s.State;
        var t = world.Clock;
        Brush At(float x) => new(r, x, t);
        At(Settlement.Market).MarketStall(false, world.Stores[0][0] + 1);
        At(Settlement.East).MarketStall(true, world.Stores[1][4] + 1);
        At(Settlement.Clinic).House(true, s.Recovered ? 2 : 1);
        int largest = 0;
        foreach (var p in world.Players.Values) largest = Math.Max(largest, p.House);
        At(Settlement.Home).House(false, largest);
        if (s.FindSeller(-1) is { } seller)
        {
            var shelf = At(Settlement.Home - 104);
            if (shelf.Visible)
            {
                shelf.Beam(-14, 2, -14, 32);
                shelf.Beam(14, 2, 14, 32);
                shelf.Beam(-23, 29, 23, 29, 9);
                shelf.Box(-15, 8, 30, 14, Oak);
                shelf.Disc(0, 15, 4, Brass);
                shelf.Item(seller.Listing, 0, 46 + Sin(t * 4) * 2);
                shelf.Mark(61, Brass);
            }
        }
        if (largest > 0)
        {
            var customer = At(s.CustomerX);
            if (customer.Visible) customer.Person(0, 0, s.CustomerDirection, Sin(t * 7), false, false, Leaf);
        }
        At(5660).Mill();
        for (int i = 0; i < Settlement.Sites.Length; i++)
        {
            var site = Settlement.Sites[i];
            float growth = Math.Clamp(1 - (world.Ready[i] - t) / site.Delay, .22f, 1);
            At(site.X).Site(site.Item, growth, world.TrapAt >= 0, world.TrapAt >= 0 && world.TrapAt <= t);
        }
        for (int j = 0; j < 2; j++)
        {
            var watch = At(world.Guards[j]);
            if (!watch.Visible) continue;
            bool alert = world.Chase[j] >= 0;
            float goal = alert && world.Players.TryGetValue(world.Chase[j], out var fugitive)
                ? fugitive.LastX - world.Guards[j] : Cos(t * .28f + j * 4);
            watch.Person(0, 0, goal < 0 ? -1 : 1, Sin(t * (alert ? 18 : 9)), true, alert, Iron);
        }
        foreach (var d in world.Drops)
        {
            var loot = At(d.X);
            if (!loot.Visible) continue;
            loot.Disc(0, d.Y + 4, 13, new(255, 218, 91, 76), 0);
            loot.Item(d.Item, 0, d.Y + 4);
            loot.Star(10, d.Y + 17, 3 + 2 * Sin(7 * t), Paper);
        }
        Cart(r, world);
        float remaining = world.FlashUntil - t;
        if (remaining > 0)
        {
            var pop = At(world.FlashX);
            float u = 1 - remaining / .72f;
            float y = 78 + 60 * (1 - (1 - u) * (1 - u));
            if (u < .85f)
            {
                pop.Disc(0, y, 15, Shade, 1.4f);
                pop.Item(world.FlashItem, 0, y);
            }
            for (int j = 0; j < 7; j++)
            {
                float a = j * Tau / 7;
                pop.Star(Cos(a) * (12 + 35 * u), y + Sin(a) * (12 + 33 * u) - u * 21, 4.4f * (1 - u), Brass);
            }
        }
    }

    internal static void DrawPack(Renderer2D r, Settlement s, int id, CrossingPlayerInput input)
    {
        var p = s.Pack(id);
        var size = r.View.TargetBounds.Size;
        float z = Min(1.26f, Min((size.X - 24) / 680, (size.Y - 24) / 512));
        if (z <= 0) return;
        var origin = (size - new Vector2f(680, 512) * z) * .5f;
        void Panel(float x, float y, float w, float h, Color4b c, float round = 4) =>
            r.DrawScreenRoundedRectangle(new(origin.X + z * x, origin.Y + z * y, origin.X + z * (x + w), origin.Y + z * (y + h)), z * round, c);
        void Type(string text, float x, float y, float scale, Color4b c, float limit = 635) =>
            r.DrawScreenText(text, origin + new Vector2f(x, y) * z, c, z * Min(scale, limit / Max(1, r.MeasureScreenText(text))));
        Panel(0, 0, 680, 512, new(19, 30, 36, 248), 15);
        Panel(21, 64, 638, 2, new(80, 111, 115), 0);
        Type(p.Towing ? "Pack + cart" : "Travel pack", 25, 45, 1.12f, Paper);
        Type($"{p.Gold} gold     {p.Weight} / {p.Capacity} kg", 318, 44, .88f, Brass, 320);
        Type("CARGO", 25, 94, .75f, Mint);
        Type("SKILLS IN USE", 365, 94, .75f, Mint);
        int side = Settlement.Shop(p.LastX);
        for (int i = 0; i < Settlement.Goods.Length; i++)
        {
            var y = 105 + 31 * i;
            if (i == p.Choice) Panel(16, y, 321, 30, Sea);
            Type(Settlement.Goods[i], 25, y + 22, .75f, Paper, 140);
            Type($"x{p.Bag[i]}", 158, y + 22, .71f, Paper, 47);
            Type($"{Settlement.Mass[i]} kg", 220, y + 22, .68f, Paper, 54);
            if (side >= 0) Type($"{s.Price(side, i, true, p)}g", 282, y + 22, .68f, Brass, 42);
        }
        int row = 0;
        foreach (var (skill, score) in p.Skills.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(12))
        {
            int x = 365 + (row / 6) * 143, y = 127 + (row % 6) * 35;
            Type(skill, x, y, .63f, Paper, 110);
            Type(score.ToString(), x + 111, y, .61f, Brass, 25);
            Panel(x, y + 5, 128, 3, Shade);
            Panel(x, y + 5, Min(128, score * 1.28f), 3, Mint);
            row++;
        }
        Panel(21, 329, 638, 2, new(80, 111, 115), 0);
        Type(input.Format("{NextItem}  Select     {Drop}  Drop     {Use}  Use     {Craft}  Craft     {Pack}  Close"), 25, 357, .69f, Brass);
        Type(input.Format("Stalls       {Buy}  Buy       {Sell}  Sell       {Steal}  Steal       {Use}  Arrest"), 25, 385, .69f, Paper);
        Type("Clinic       Brew 2 herbs into tonic. Follow the road east.", 25, 412, .69f, Paper);
        Type(p.House > 0 ? input.Format("Cabin       {ListGoods}  List or reclaim one unit      {Buy}  Buy a listing") :
             "Cabin       2 timber + 1 iron at west plot. Snare costs 1 of each.", 25, 439, .69f, Paper);
        Type(input.Format("Cart         {Cart}  Hitch or park. Earn 8g per crossing."), 25, 466, .69f, Paper);
        Type(s.Notice(id) is { Length: > 0 } note ? note : s.Status(id), 25, 494, .73f, Mint);
    }
}
