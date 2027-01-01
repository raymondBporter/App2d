using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.EditorUi;
using App2d.WorldGeneration;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;
using System.Numerics;

namespace App2d.Editor;

/// <summary>
/// The World tab: a picture of the whole world to travel by, and the buttons that make worlds and zones again. What the
/// buttons do is in <see cref="WorldTools"/>.
/// </summary>
/// <param name="travel">Puts the player near a place in the world.</param>
public sealed class WorldTab(WorldTools tools, Action<Vector2f> travel)
{
    /// <summary>
    /// How much room there is below the picture, in rows of buttons, so that in a low window it is the picture that gets smaller.
    /// It is enough for a question of two lines below everything else.
    /// </summary>
    private const float RowsBelowPicture = 6.5f;

    private Texture2D? _picture;
    private nint _pictureId;
    /// <summary>The version of the picture that was asked for last, also when there was none to be had.</summary>
    private int? _pictureVersion;
    private Question? _question;

    /// <summary>What the user has to read before a change that cannot be taken back. It is about the ground of one zone, or about the enemies of all.</summary>
    private sealed record Question(int? Zone, string Text, string Yes, Action Answer);

    /// <summary>Where the picture was drawn last.</summary>
    public ScreenRectangle2D PictureArea { get; private set; }

    /// <summary>What the tab asks now, or null. There is one question at a time.</summary>
    public string? QuestionText => _question?.Text;

    public void Draw(GraphicsDevice device, ImGuiHost gui)
    {
        if (tools.Level is not { } level)
        {
            return;
        }

        if (_pictureVersion != tools.PictureVersion)
        {
            LoadPicture(device, gui);
        }

        var isIdle = tools.Busy is null;
        // What was asked may not be true any more when the work is done. And one that is about another zone than the player's is over.
        if (!isIdle || (_question is { Zone: { } asked } && asked != tools.Zone))
        {
            _question = null;
        }

        DrawSeed(isIdle);
        if (_picture is not null)
        {
            DrawPicture(_picture, level.Maps[0].TileMap);
        }

        if (level.Plan is { } plan && tools.Zone is { } zone)
        {
            // Without a look at the map nobody knows what was changed by hand, and so there would be no question.
            var canReroll = isIdle && _picture is not null;
            DrawZone(plan, zone, canReroll);
            Ui.Button("Reroll all enemies", () => RerollAllEnemies(plan.Zones.Length), canReroll);
            ButtonBeside("Check world", tools.CheckWorld, isIdle);
            ButtonBeside("Keep this world", tools.KeepWorld, isIdle && tools.CanKeep);
        }

        if (_question is { Zone: null } question)
        {
            DrawQuestion(question);
        }
        else
        {
            DrawMessage();
        }
    }

    /// <summary>Lets go of the picture when the tab is not drawn. It costs nothing when that is done already.</summary>
    public void Close(ImGuiHost? gui)
    {
        (_question, _pictureVersion) = (null, null);
        if (_picture is not null)
        {
            gui?.Unregister(_pictureId);
            _picture.Dispose();
            _picture = null;
        }
    }

    private void LoadPicture(GraphicsDevice device, ImGuiHost gui)
    {
        Close(gui);
        _pictureVersion = tools.PictureVersion;
        if (tools.Look() is { } look)
        {
            _picture = new(device, look.Width, look.Height, false, SurfaceFormat.Bgra32);
            _picture.SetData(look.Pixels);
            _pictureId = gui.Register(_picture);
        }
    }

    private void DrawSeed(bool isIdle)
    {
        const string Label = "World seed", WhatItMustBe = "Whole number";
        var left = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        if (tools.HasSeed)
        {
            ImGui.TextUnformatted(Label);
        }
        else
        {
            ImGui.TextColored(UiTheme.Warning, WhatItMustBe);
        }

        // There is room for either, so that nothing moves while a seed is typed.
        ImGui.SameLine(left + MathF.Max(ImGui.CalcTextSize(Label).X, ImGui.CalcTextSize(WhatItMustBe).X) + ImGui.GetStyle().ItemSpacing.X);
        // Room for the longest seed.
        ImGui.SetNextItemWidth(ImGui.CalcTextSize("18446744073709551615").X + (2 * ImGui.GetStyle().FramePadding.X));
        var seed = tools.SeedText;
        if (ImGui.InputText("##seed", ref seed, 32))
        {
            tools.SeedText = seed;
        }

        ButtonBeside("New world", tools.NewWorld, isIdle && tools.HasSeed);
        ButtonBeside("Next seed", tools.NextSeed, isIdle && tools.HasSeed);
        ButtonBeside("Back to your world", tools.BackToYourWorld, isIdle && tools.CanGoBack);
    }

    private void DrawPicture(Texture2D picture, EditableTileMap2D map)
    {
        var room = ImGui.GetContentRegionAvail() - new Vector2(0, RowsBelowPicture * ImGui.GetFrameHeightWithSpacing());
        var scale = MathF.Min(room.X / picture.Width, MathF.Max(room.Y, 100 * Ui.Scale) / picture.Height);
        ImGui.Image(_pictureId, new Vector2(picture.Width, picture.Height) * scale);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        PictureArea = new(min.X, min.Y, max.X, max.Y);
        if (ImGui.IsItemClicked())
        {
            var spot = (ImGui.GetIO().MousePos - min) / (max - min);
            var tile = WorldPicture.TileAt(spot.X, spot.Y, map.Width, map.Height);
            travel(map.Origin + (new Vector2f(tile.X + .5f, tile.Y + .5f) * map.TileSize));
        }

        var pen = ImGui.GetWindowDrawList();
        var (red, black, white) = (Ui.Color(255, 0, 0), Ui.Color(0, 0, 0), Ui.Color(255, 255, 255));
        // A lost floor may be only a few pixels long, so each has a ring that can be seen.
        foreach (var floor in tools.LostFloors)
        {
            pen.AddCircle(OnScreen(new(floor.X + (floor.Length / 2f), floor.Y)), 7 * Ui.Scale, red, 0, 2 * Ui.Scale);
        }

        var player = OnScreen((tools.PlayerPosition - map.Origin) / map.TileSize);
        pen.AddCircleFilled(player, 5 * Ui.Scale, black);
        pen.AddCircleFilled(player, 3.5f * Ui.Scale, white);
        Ui.Help("Click a spot to go there. The white dot is you.");

        Vector2 OnScreen(Vector2f place) => min + (WorldPicture.SpotOf(place, map.Width, map.Height).ToVector2() * (max - min));
    }

    private void DrawZone(WorldPlan plan, int zone, bool canReroll)
    {
        var recipe = plan.Zones[zone].Recipe;
        ImGui.TextUnformatted($"Zone {zone + 1} of {plan.Zones.Length}: {char.ToUpperInvariant(recipe[0])}{recipe[1..].Replace('-', ' ')}");
        if (plan.Zones[zone] is { Plateau: not null } area)
        {
            ImGui.TextUnformatted(area.Name);
            if (area.Entrance != null) ImGui.TextUnformatted($"Dungeon entrance · {area.Entrance}");
        }
        var isChanged = tools.IsChangedByHand(zone);
        if (isChanged)
        {
            KeepOnLine("changed by hand");
            ImGui.TextColored(UiTheme.Accent, "changed by hand");
        }

        // The question and the note are as high as a button. So the buttons below stay where they are, and wherever the mouse
        // rests after a click, a second click there does nothing.
        if (_question is { Zone: not null } question)
        {
            ImGui.AlignTextToFramePadding();
            DrawQuestion(question);
            return;
        }

        Ui.Button("Reroll ground", () =>
        {
            if (isChanged)
            {
                _question = new(zone, "Your changes in this zone will be lost.", "Reroll anyway", () => tools.RerollGround(zone));
            }
            else
            {
                tools.RerollGround(zone);
            }
        }, canReroll);
        ButtonBeside("Reroll enemies", () => tools.RerollEnemies(zone), canReroll);
        if (isChanged)
        {
            ImGui.AlignTextToFramePadding();
            Ui.Help("Enemies you placed stay. One you deleted may come back nearby.");
        }
        else
        {
            ImGui.Dummy(new(0, ImGui.GetFrameHeight()));
        }
    }

    private void RerollAllEnemies(int zoneCount)
    {
        int[] changed = [.. Enumerable.Range(0, zoneCount).Where(tools.IsChangedByHand)];
        if (changed.Length > 0)
        {
            _question = new(null, AskAboutAllEnemies(changed), "Reroll all anyway", tools.RerollAllEnemies);
        }
        else
        {
            tools.RerollAllEnemies();
        }
    }

    /// <summary>What to ask before the enemies of all zones are replaced when these, counted from 0, were changed by hand.</summary>
    internal static string AskAboutAllEnemies(int[] changedZones)
    {
        var numbers = changedZones.Select(zone => $"{zone + 1}").ToArray();
        var zones = numbers.Length == 1 ? $"zone {numbers[0]}" : $"zones {string.Join(", ", numbers[..^1])} and {numbers[^1]}";
        return $"You changed {zones} by hand. Enemies you placed stay. Ones you deleted may come back nearby.";
    }

    private void DrawQuestion(Question question)
    {
        Ui.Problem(question.Text);
        Ui.Button(question.Yes, () =>
        {
            _question = null;
            question.Answer();
        });
        ButtonBeside("Cancel", () => _question = null, true);
    }

    private void DrawMessage()
    {
        if (tools.Busy is { } busy)
        {
            ImGui.TextColored(UiTheme.Accent, busy + "...");
        }
        else if (tools.IsProblem)
        {
            Ui.Problem(tools.Message);
        }
        else
        {
            ImGui.TextWrapped(tools.Message);
        }
    }

    private static void ButtonBeside(string label, Action onClick, bool isEnabled)
    {
        KeepOnLine(label);
        Ui.Button(label, onClick, isEnabled);
    }

    /// <summary>Puts what comes next to the right of the last thing, or below it where there is no room for its text.</summary>
    private static void KeepOnLine(string text)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < ImGui.CalcTextSize(text).X + (2 * ImGui.GetStyle().FramePadding.X))
        {
            ImGui.NewLine();
        }
    }
}
