using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;

namespace App2d.Views.Hud;

/// <summary>What is on screen around a level.</summary>
internal enum LevelScreen
{
    /// <summary>The level's introduction, before play starts.</summary>
    Briefing,
    Playing,
    Paused,
    /// <summary>The goal was reached.</summary>
    Cleared,
}

/// <summary>The objective panel shown during play, and the briefing, pause and cleared screens.</summary>
internal static class LevelHud
{
    private const string DefaultObjective = "Reach the signal flag";
    /// <summary>How close to the goal's guardian the player is before its health and tip are shown.</summary>
    private const float GuardianRange = 480f;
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

    /// <summary>
    /// The zone the player is in and what to do there. While the goal's guardian lives, its zone asks for it to be defeated,
    /// and close to it shows its health and the level's tip for fighting it.
    /// </summary>
    public static void DrawObjective(Renderer2D renderer, LevelInfo level, Zone? zone, ICombatant? guardian, bool gamepad, Vector2f playerPosition)
    {
        var guarded = guardian is { IsAlive: true } && zone is not null && zone.Contains(guardian.WorldObject.Position);
        var isNearBoss = guarded && MathF.Abs(playerPosition.X - guardian!.WorldObject.Position.X) < GuardianRange;
        var objective = guarded && level.GuardianObjective.Length > 0 ? level.GuardianObjective : zone is { Objective.Length: > 0 } ? zone.Objective : DefaultObjective;
        var hint = isNearBoss && level.GuardianHint.Length > 0 ? level.GuardianHint : zone is null ? "" : gamepad ? zone.GamepadHint : zone.Hint;
        var size = renderer.View.TargetBounds.Size;
        var width = MathF.Min(306f, size.X - 24f);
        var height = isNearBoss ? 131f : 105f;
        if (width <= 28f || size.Y < height + 20f)
        {
            return;
        }

        var textScale = width / 306f;
        var x = MathF.Max(12f, size.X - width - 24f);
        var y = size.X >= 720f ? 24f : size.Y - height - 16f;
        renderer.DrawScreenRoundedRectangle(new(x, y, x + width, y + height), 8f, Ink);
        renderer.DrawScreenText(zone?.Name ?? level.Name, new(x + 14f, y + 22f), Copper, .8f * textScale);
        renderer.DrawScreenText(objective, new(x + 14f, y + 48f), GameUiTheme.Text, .92f * textScale);
        if (hint.Length > 0)
        {
            var hintScale = MathF.Min(.72f * textScale, (width - 28f) / renderer.MeasureScreenText(hint));
            renderer.DrawScreenText(hint, new(x + 14f, y + 71f), Muted, hintScale);
        }
        if (isNearBoss)
        {
            var left = x + 14f;
            var trackWidth = width - 28f;
            var fill = trackWidth * guardian!.Health.Current / guardian.Health.Maximum;
            renderer.DrawScreenRoundedRectangle(new(left, y + 83f, left + trackWidth, y + 94f), 4f, GameUiTheme.EmptyBar);
            renderer.DrawScreenRoundedRectangle(new(left, y + 83f, left + fill, y + 94f), 4f, Copper);
        }

        renderer.DrawScreenText(gamepad ? "View  Equipment   /   Menu  Pause" : "F7  Equipment   /   P  Pause", new(x + 14f, y + height - 13f), Muted, .68f * textScale);
    }

    public static void DrawScreen(Renderer2D renderer, LevelScreen screen, LevelInfo level, bool hasCheckpoint, bool progressSaved, bool hasNextLevel, bool gamepad)
    {
        var size = renderer.View.TargetBounds.Size;
        var (origin, scale) = Layout(size);
        if (scale <= 0f)
        {
            return;
        }

        var (label, heading, body, action) = screen switch
        {
            LevelScreen.Briefing => ("EXPEDITION", level.Name, level.Briefing, hasCheckpoint ? "Continue from checkpoint" : "Begin expedition"),
            LevelScreen.Paused => (level.Name, "Expedition paused", "Checkpoint lanterns restore life and save your place.", "Resume expedition"),
            LevelScreen.Cleared => (level.Name, "Signal lit", progressSaved ? level.Cleared : "The way is open. Your progress could not be saved.", hasNextLevel ? "Continue" : "Play again"),
            _ => throw new ArgumentOutOfRangeException(nameof(screen)),
        };
        renderer.DrawScreenRoundedRectangle(new(0f, 0f, size.X, size.Y), 0f, Scrim);
        renderer.DrawScreenRoundedRectangle(Box(0f, 0f, PanelWidth, PanelHeight), 12f * scale, Ink);
        renderer.DrawScreenRoundedRectangle(Box(28f, 29f, 64f, 32f), 0f, Copper);
        renderer.DrawScreenText(label, At(28f, 54f), Copper, .9f * scale);
        renderer.DrawScreenText(heading, At(28f, 106f), GameUiTheme.Text, 1.95f * scale);
        renderer.DrawScreenTextWrapped(body, At(28f, 149f), (PanelWidth - 56f) * scale, Muted, .92f * scale, maxLines: 2);
        renderer.DrawScreenRoundedRectangle(Box(Action.Left, Action.Top, Action.Right, Action.Bottom), 6f * scale, Copper);
        renderer.DrawScreenText(action, At(44f, 243f), Ink, scale);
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
