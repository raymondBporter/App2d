using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Simulation.Crossing;
using App2d.Simulation.Wilds;
using static System.MathF;

namespace App2d.Views.Level;

internal static class CrossingWheelView
{
    private static readonly Color4b Ink = new(14, 28, 35), Gold = new(255, 197, 89),
        Paper = new(255, 243, 211), Mint = new(142, 232, 208), Line = new(81, 122, 125);
    private static readonly Dictionary<string, string> Labels = CrossingControls.Actions
        .ToDictionary(a => a.Action, a => a.Action == WildsControls.Rockfall ? "Rockfall" : a.Name, StringComparer.Ordinal);

    public static void Draw(Renderer2D r, CrossingPlayerInput input, CrossingSession session)
    {
        var size = r.View.TargetBounds.Size;
        var scale = Min(1.3f, Min((size.X - 24) / 640f, (size.Y - 24) / 586f));
        if (scale <= 0) return;
        var center = size * .5f;
        var wheel = input.Wheel;
        var page = wheel.Current;
        var selected = page.Actions[wheel.Selected];
        bool guestSave = selected == CrossingControls.Save && !session.Authority;
        r.DrawScreenRoundedRectangle(new(0, 0, size.X, size.Y), 0, new(5, 13, 18, 115));
        Box(0, 0, 445, 445, 222, new(12, 29, 36, 231));
        Box(0, 0, 390, 390, 195, Line, 2);

        for (int i = 0; i < page.Actions.Length; ++i)
        {
            float angle = i * Tau / page.Actions.Length;
            float x = Sin(angle), y = -Cos(angle);
            bool active = i == wheel.Selected;
            var action = page.Actions[i];
            var label = action == CrossingControls.Save && !session.Authority ? "Host saves" : Labels[action];
            Box(x * 139, y * 139, active ? 15 : 7, active ? 15 : 7, 8, active ? Gold : Line);
            Box(x * 232, y * 195, 148, 48, 14, active ? Gold : Ink);
            Box(x * 232, y * 195, 148, 48, 14, active ? Paper : Line, 1.5f);
            Text(label, x * 232, y * 195, active ? Ink : Paper, .79f, 133);
        }

        Box(0, 0, 226, 226, 113, Ink);
        Box(0, 0, 226, 226, 113, Line, 1);
        Text(page.Name, 0, -48, Mint, .68f, 159);
        Text(guestSave ? "Host saves" : Labels[selected], 0, -4, Gold, 1.12f, 200);
        Text(guestSave ? "Host only" : "RT    Confirm", 0, 43, Paper, .76f, 169);

        Box(0, -260, 516, 46, 20, Ink);
        Text("LB", -230, -260, Gold, .71f, 38);
        Text("RB", 230, -260, Gold, .71f, 38);
        for (int i = 0; i < CrossingWheel.Pages.Length; ++i)
        {
            var tab = CrossingWheel.Pages[i];
            float x = (i - 1.5f) * 102;
            if (tab == page) Box(x, -260, 99, 36, 14, Mint);
            Text(tab.Name, x, -260, tab == page ? Ink : Paper, .72f, 92);
        }

        Box(0, 258, 528, 62, 16, Ink);
        var feedback = session.Message;
        if (feedback.Length == 0 && page == CrossingWheel.Pages[0])
        {
            var bag = session.Village.Pack(session.LocalId);
            var item = bag.Choice;
            feedback = $"{Settlement.Goods[item]}   x{bag.Bag[item]}      {bag.Gold}g";
            int stall = Settlement.Shop(session.Player.Position.X);
            if (stall >= 0)
                feedback += $"      Buy {session.Village.Price(stall, item, true, bag)}g    Sell {session.Village.Price(stall, item, false, bag)}g";
        }
        if (feedback.Length == 0) feedback = session.Village.Status(session.LocalId);
        Text(input.Format(feedback), 0, 245, Mint, .73f, 496);
        Text("Aim with right stick      /      Center stick to close", 0, 271, Paper, .65f, 496);

        void Box(float x, float y, float w, float h, float radius, Color4b color, float stroke = 0)
        {
            var pos = center + new Vector2f(x, y) * scale;
            r.DrawScreenRoundedRectangle(new(pos.X - .5f * w * scale, pos.Y - .5f * h * scale,
                pos.X + .5f * w * scale, pos.Y + .5f * h * scale), radius * scale, color, stroke * scale);
        }

        void Text(string text, float x, float y, Color4b color, float font, float maxWidth)
        {
            float width = r.MeasureScreenText(text);
            if (width <= 0) return;
            font = Min(font, maxWidth / width);
            r.DrawScreenText(text, center + new Vector2f(x - .5f * width * font, y + 10 * font) * scale, color, font * scale);
        }
    }
}
