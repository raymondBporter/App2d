using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Level;
using App2d.WorldGeneration;

namespace App2d.Views.Hud;

/// <summary>What is on screen around a level.</summary>
public enum LevelScreen
{
    /// <summary>The level's introduction, before play starts.</summary>
    Briefing,
    Playing,
    Paused,
}

/// <summary>The zone panel shown during play, and the briefing before it.</summary>
public static class LevelHud
{
    private const float PanelWidth = 530f;
    private const float PanelHeight = 294f;
    private static readonly ScreenRectangle2D Action = new(28f, 212f, PanelWidth - 28f, 260f);
    private static readonly Color4b Ink = new(18, 26, 31, 245);
    private static readonly Color4b Copper = new(250, 183, 111);
    private static readonly Color4b Muted = new(180, 198, 198);
    private static readonly Color4b Scrim = new(9, 14, 20, 150);

    public static bool HitsAction(Vector2f viewport, Vector2f pointer)
    {
        var (origin, scale) = Layout(viewport);
        if (scale <= 0f)
        {
            return false;
        }

        var local = (pointer - origin) / scale;
        return Action.Contains(local.X, local.Y);
    }

    internal static string ZoneHint(Zone? zone, bool gamepad, GameControls controls, bool holdingRock, bool mounted)
    {
        if (holdingRock) return gamepad ? "Right stick to aim  /  Release to throw" : "I J K L to aim  /  Release to throw";
        if (zone is null) return "";

        var template = gamepad ? zone.GamepadHint : zone.Hint;
        if (mounted && controls.Profile == GameControls.DefaultProfile &&
            template is WorldFolder.ClimbAndDashHint or WorldFolder.GamepadClimbAndDashHint)
            template = "{Mount} dismount to climb or dash";
        return controls.FormatHint(template, gamepad);
    }

    /// <summary>The name of the zone the player is in, its tip where it has one, and the keys for equipment and pause.</summary>
    public static void DrawZonePanel(Renderer2D renderer, LevelInfo level, Zone? zone, bool gamepad, GameControls controls, bool holdingRock = false, bool mounted = false)
    {
        var hint = ZoneHint(zone, gamepad, controls, holdingRock, mounted);
        var size = renderer.View.TargetBounds.Size;
        var width = MathF.Min(306f, size.X - 24f);
        var height = hint.Length > 0 ? 82f : 59f;
        if (width <= 28f || size.Y < height + 20f)
        {
            return;
        }

        var textScale = width / 306f;
        var x = MathF.Max(12f, size.X - width - 24f);
        var y = size.X >= 720f ? 24f : size.Y - height - 16f;
        renderer.DrawScreenRoundedRectangle(new(x, y, x + width, y + height), 8f, Ink);
        renderer.DrawScreenText(zone?.Name ?? level.Name, new(x + 14f, y + 22f), Copper, .8f * textScale);
        if (hint.Length > 0)
        {
            var hintScale = MathF.Min(.72f * textScale, (width - 28f) / renderer.MeasureScreenText(hint));
            renderer.DrawScreenText(hint, new(x + 14f, y + 46f), Muted, hintScale);
        }

        renderer.DrawScreenText(gamepad ? "View  Equipment   /   Menu  Pause" : "F7  Equipment   /   P  Pause", new(x + 14f, y + height - 13f), Muted, .68f * textScale);
    }

    public static void DrawBriefing(Renderer2D renderer, LevelInfo level, bool hasCheckpoint, bool gamepad)
    {
        var size = renderer.View.TargetBounds.Size;
        var (origin, scale) = Layout(size);
        if (scale <= 0f)
        {
            return;
        }

        renderer.DrawScreenRoundedRectangle(new(0f, 0f, size.X, size.Y), 0f, Scrim);
        renderer.DrawScreenRoundedRectangle(Box(0f, 0f, PanelWidth, PanelHeight), 12f * scale, Ink);
        renderer.DrawScreenRoundedRectangle(Box(28f, 29f, 64f, 32f), 0f, Copper);
        renderer.DrawScreenText("EXPEDITION", At(28f, 54f), Copper, .9f * scale);
        renderer.DrawScreenText(level.Name, At(28f, 106f), GameUiTheme.Text, 1.95f * scale);
        renderer.DrawScreenTextWrapped(level.Briefing, At(28f, 149f), (PanelWidth - 56f) * scale, Muted, .92f * scale, maxLines: 2);
        renderer.DrawScreenRoundedRectangle(Box(Action.Left, Action.Top, Action.Right, Action.Bottom), 6f * scale, Copper);
        renderer.DrawScreenText(hasCheckpoint ? "Continue from checkpoint" : "Begin expedition", At(44f, 243f), Ink, scale);
        var key = gamepad ? "A" : "Enter";
        var keyWidth = renderer.MeasureScreenText(key, .73f * scale) / scale;
        var chipLeft = Action.Right - keyWidth - 32f;
        renderer.DrawScreenRoundedRectangle(Box(chipLeft, 223f, Action.Right - 10f, 249f), 4f * scale, Ink);
        renderer.DrawScreenText(key, At(chipLeft + 11f, 243f), Copper, .73f * scale);

        Vector2f At(float x, float y) => origin + new Vector2f(x, y) * scale;
        ScreenRectangle2D Box(float left, float top, float right, float bottom) =>
            new(origin.X + left * scale, origin.Y + top * scale, origin.X + right * scale, origin.Y + bottom * scale);
    }

    private static (Vector2f Origin, float Scale) Layout(Vector2f size)
    {
        var scale = MathF.Min(1.25f, MathF.Min((size.X - 36f) / PanelWidth, (size.Y - 36f) / PanelHeight));
        return ((size - new Vector2f(PanelWidth, PanelHeight) * scale) * .5f, scale);
    }
}
