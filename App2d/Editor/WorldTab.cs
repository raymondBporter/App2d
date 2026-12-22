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
internal sealed class WorldTab(WorldTools tools, Action<Vector2f> travel)
{
    /// <summary>How many rows of buttons have room below the picture, so that in a low window it is the picture that gets smaller.</summary>
    private const int RowsBelowPicture = 6;

    private Texture2D? _picture;
    private nint _pictureId;
    private int _pictureVersion;
    /// <summary>The zone whose ground is made again once the user has read what is lost.</summary>
    private int? _warnedZone;

    /// <summary>Where the picture was drawn last.</summary>
    public ScreenRectangle2D PictureArea { get; private set; }

    public void Draw(GraphicsDevice device, ImGuiHost gui)
    {
        if (tools.Level is not { } level)
        {
            return;
        }

        if (_picture is null || _pictureVersion != tools.PictureVersion)
        {
            LoadPicture(device, gui);
        }

        var isIdle = tools.Busy is null;
        DrawSeed(isIdle);
        DrawPicture(level.Maps[0].TileMap);
        if (level.Plan is { } plan && tools.Zone is { } zone)
        {
            DrawZone(plan, zone, isIdle);
            Ui.Button("Reroll all enemies", tools.RerollAllEnemies, isIdle);
            ButtonBeside("Check world", tools.CheckWorld, isIdle);
            ButtonBeside("Keep this world", tools.KeepWorld, isIdle && tools.CanKeep);
        }

        DrawMessage();
    }

    /// <summary>Lets go of the picture when the tab is not drawn. It costs nothing when that is done already.</summary>
    public void Close(ImGuiHost? gui)
    {
        _warnedZone = null;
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
        var (width, height, pixels) = tools.Look();
        _picture = new(device, width, height, false, SurfaceFormat.Bgra32);
        _picture.SetData(pixels);
        _pictureId = gui.Register(_picture);
    }

    private void DrawSeed(bool isIdle)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("World seed");
        ImGui.SameLine();
        // Room for the longest seed.
        ImGui.SetNextItemWidth(ImGui.CalcTextSize("18446744073709551615").X + (2 * ImGui.GetStyle().FramePadding.X));
        var seed = tools.SeedText;
        if (ImGui.InputText("##seed", ref seed, 32))
        {
            tools.SeedText = seed;
        }

        ButtonBeside("New world", tools.NewWorld, isIdle && tools.HasSeed);
        ButtonBeside("Next seed", tools.NextSeed, isIdle && tools.HasSeed);
        if (!tools.HasSeed)
        {
            KeepOnLine("Whole numbers only");
            ImGui.TextColored(UiTheme.Warning, "Whole numbers only");
        }
    }

    private void DrawPicture(EditableTileMap2D map)
    {
        var room = ImGui.GetContentRegionAvail() - new Vector2(0, RowsBelowPicture * ImGui.GetFrameHeightWithSpacing());
        var scale = MathF.Min(room.X / _picture!.Width, MathF.Max(room.Y, 100 * Ui.Scale) / _picture.Height);
        ImGui.Image(_pictureId, new Vector2(_picture.Width, _picture.Height) * scale);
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

    private void DrawZone(WorldPlan plan, int zone, bool isIdle)
    {
        var recipe = plan.Zones[zone].Recipe;
        ImGui.TextUnformatted($"Zone {zone + 1} of {plan.Zones.Length}: {char.ToUpperInvariant(recipe[0])}{recipe[1..].Replace('-', ' ')}");
        var isChanged = tools.IsChangedByHand(zone);
        if (isChanged)
        {
            KeepOnLine("changed by hand");
            ImGui.TextColored(UiTheme.Accent, "changed by hand");
        }

        // The question and the note are as high as a button. So the buttons below stay where they are, and wherever the mouse
        // rests after a click, a second click there does nothing.
        if (_warnedZone == zone)
        {
            ImGui.AlignTextToFramePadding();
            Ui.Problem("Your changes in this zone will be lost.");
            Ui.Button("Reroll anyway", () => RerollGround(zone), isIdle);
            ButtonBeside("Cancel", () => _warnedZone = null, true);
            return;
        }

        // The player went to another zone, and the question was about the last one.
        _warnedZone = null;
        Ui.Button("Reroll ground", () =>
        {
            if (isChanged)
            {
                _warnedZone = zone;
            }
            else
            {
                RerollGround(zone);
            }
        }, isIdle);
        ButtonBeside("Reroll enemies", () => tools.RerollEnemies(zone), isIdle);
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

    private void RerollGround(int zone)
    {
        _warnedZone = null;
        tools.RerollGround(zone);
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
