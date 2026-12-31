using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Hero;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Views.Hud;

internal sealed partial class PauseMenu
{
    private static readonly Color4b Ink = new(18, 26, 31, 252), Copper = new(250, 183, 111), Muted = new(175, 195, 199);
    private static readonly Color4b Tile = new(33, 45, 53), Focus = new(64, 55, 47), Line = new(58, 75, 81);
    private static readonly Color4b Accent = new(132, 226, 205), Warning = new(255, 143, 120);
    private static readonly ScreenRectangle2D ControlsTab = new(440, 21, 635, 66), AudioTab = new(643, 21, 805, 66);
    private const float XboxLeft = 454, ColumnWidth = 156, TrackLeft = 64, TrackRight = 886;
    private int ResetTop => 127 + (Crossing ? GameControls.Actions.Length : VisibleActions) * 36 + 32;
    private ScreenRectangle2D TabBounds(int index)
    {
        if (!Crossing) return index == 0 ? ControlsTab : AudioTab;
        float left = 255 + index * 139;
        return new(left, 21, left + 132, 66);
    }
    private Vector2f PanelSize => _page switch
    {
        Page.Pause => new(554, 386),
        Page.Controls or Page.Audio => new(950, ResetTop + 148),
        _ => new(600, 338)
    };
    private ScreenRectangle2D BackButton => new(698, PanelSize.Y - 73, 918, PanelSize.Y - 24);
    private float TrackY(int row) => Row(row).Bottom - 35;

    // Drawing and hit testing use the same panel coordinates, including on a resized window.
    private (Vector2f Origin, float Scale) Layout(Vector2f viewport)
    {
        var size = PanelSize;
        var scale = MathF.Min(1.35f, MathF.Min((viewport.X - 32) / size.X, (viewport.Y - 32) / size.Y));
        return ((viewport - size * scale) / 2, scale);
    }

    private ScreenRectangle2D Row(int row)
    {
        var top = _page switch
        {
            Page.Pause => 132 + row * 64,
            Page.Controls => row == RowCount - 1 ? ResetTop : 127 + row * 36 + (row >= 4 ? 8 : 0) + (row >= 8 ? 8 : 0),
            Page.Audio => row == 3 ? ResetTop : 117 + row * 170,
            _ => 184 + row * 64
        };
        var height = _page switch
        {
            Page.Controls => row == RowCount - 1 ? 42 : 34,
            Page.Audio => row == 3 ? 42 : 150,
            _ => 54
        };
        return new(32, top, PanelSize.X - 32, top + height);
    }

    public void Draw(Renderer2D renderer, string level, Wardrobe wardrobe, bool savesProgress)
    {
        var size = renderer.View.TargetBounds.Size;
        var (origin, scale) = Layout(size);
        if (scale <= 0) return;
        var canvas = new Canvas(renderer, origin, scale);
        renderer.DrawScreenRoundedRectangle(new(0, 0, size.X, size.Y), 0, new(6, 12, 18, 166));
        canvas.Box(new(0, 0, PanelSize.X, PanelSize.Y), Ink, 14);
        canvas.Box(new(0, 0, PanelSize.X, PanelSize.Y), Line, 14, 1);
        if (!InSettings)
        {
            DrawChoices(canvas, level, savesProgress);
            return;
        }

        canvas.Text("Settings", 32, 58, GameUiTheme.Text, 1.36f);
        DrawTab(TabBounds(0), "Controls", _tab == 0);
        if (Crossing)
        {
            DrawTab(TabBounds(1), "Field", _tab == 1);
            DrawTab(TabBounds(2), "Powers", _tab == 2);
        }
        DrawTab(TabBounds(AudioIndex), "Audio", _tab == AudioIndex);
        canvas.Center(_usingPad ? "LB / RB" : "Tab", new(813, 21, 918, 66), Muted, .68f);
        canvas.Box(new(32, 84, 918, 85), Line);
        if (_page == Page.Controls) DrawControls(canvas, wardrobe);
        else DrawAudio(canvas);
        DrawFooter(canvas);

        void DrawTab(ScreenRectangle2D bounds, string label, bool selected)
        {
            canvas.Box(bounds, selected ? Copper : Tile, 6);
            canvas.Center(label, bounds, selected ? Ink : Muted, .81f);
        }
    }

    private void DrawChoices(Canvas canvas, string level, bool savesProgress)
    {
        var main = _page == Page.Pause;
        var heading = _page switch
        {
            Page.Pause => "Paused",
            Page.Quit => "Quit to desktop?",
            Page.ResetAudio => "Reset audio?",
            _ => _column == Column.Xbox ? "Reset Xbox controls?" : "Reset keyboard controls?"
        };
        canvas.Box(new(32, 31, 66, 35), Copper);
        canvas.Text(main ? level : "PAUSED", 80, 41, Copper, .73f, PanelSize.X - 112);
        canvas.Text(heading, 32, 100, GameUiTheme.Text, main ? 1.72f : 1.38f, PanelSize.X - 64);
        if (!main)
        {
            var warning = _page == Page.Quit
                ? savesProgress ? "Progress since your last save will be lost." : "Progress in this standalone level will be lost."
                : "This will replace your current settings with the defaults.";
            canvas.Text(warning, 32, 143, Muted, .78f, PanelSize.X - 64);
        }
        for (var row = 0; row < RowCount; row++)
        {
            var label = _page switch
            {
                Page.Pause => row switch { 0 => "Resume", 1 => "Settings", _ => "Quit to desktop" },
                Page.Quit => row == 0 ? "Quit to desktop" : "Cancel",
                _ => row == 0 ? "Cancel" : "Restore defaults"
            };
            var box = Row(row);
            var selected = _row == row;
            var color = _page == Page.Quit && row == 0 ? Warning : Copper;
            canvas.Box(box, selected ? color : Tile, 7);
            canvas.Text(label, box.Left + 18, box.MidY + 9, selected ? Ink : GameUiTheme.Text, .91f);
            if (!selected) continue;
            var chip = new ScreenRectangle2D(box.Right - (_usingPad ? 46 : 82), box.Top + 10, box.Right - 12, box.Bottom - 10);
            canvas.Box(chip, Ink, _usingPad ? 17 : 5);
            canvas.Center(_usingPad ? "A" : "Enter", chip, color, .68f);
        }
        if (main)
        {
            var help = _usingPad ? "D-pad or stick   Move         B or Menu   Resume" : "↑ ↓   Move         Enter   Select         Esc   Resume";
            canvas.Text(_note ?? help, 32, 354, _note is null ? Muted : Dirty ? Warning : Accent, .66f, PanelSize.X - 64);
        }
    }

    private void DrawControls(Canvas canvas, Wardrobe wardrobe)
    {
        canvas.Text("ACTION", 45, 113, Muted, .59f);
        canvas.Text(_tab == 0 ? "EQUIPPED" : "WHEEL", 254, 113, Muted, .59f);
        for (var col = 0; col < 3; col++)
        {
            var x = XboxLeft + col * ColumnWidth;
            var label = col switch { 0 => "XBOX", 1 => "KEYBOARD", _ => "ALTERNATE" };
            canvas.Center(label, new(x, 90, x + ColumnWidth, 124), col == (int)_column ? Copper : Muted, .59f);
        }

        for (var row = 0; row < VisibleActions; row++)
        {
            var (action, name, _, _) = Item(row);
            var binding = settings.Controls[action];
            var bounds = Row(row);
            if (_row == row) canvas.Box(bounds, Focus, 5);
            var baseline = bounds.MidY + 7;
            canvas.Text(name, 45, baseline, _row == row ? Copper : GameUiTheme.Text, .72f, 201);
            var equipped = action switch
            {
                GameAction.LeftWeapon => WeaponCatalog.Get(wardrobe.Equipment.Weapons.Left).Name,
                GameAction.RightWeapon => WeaponCatalog.Get(wardrobe.Equipment.Weapons.Right).Name,
                >= GameAction.Spell1 and <= GameAction.Spell4 => SpellPresentation.Get(wardrobe.Equipment.Spells[action - GameAction.Spell1]).Name,
                _ => Crossing ? CrossingWheel.PageFor(action) : null
            };
            if (equipped is not null) canvas.Text(equipped, 254, baseline, Muted, .67f, 190);

            for (var col = 0; col < 3; col++)
            {
                var selected = _row == row && (int)_column == col;
                var x = XboxLeft + col * ColumnWidth;
                var cell = new ScreenRectangle2D(x + 4, bounds.Top + 1, x + ColumnWidth - 4, bounds.Bottom - 1);
                var label = col == 0 ? binding.Xbox == Pad.None ? "—" : GameControls.ButtonName(binding.Xbox, full: true)
                    : GameControls.KeyName(col == 1 ? binding.Key : binding.Alternate);
                var color = selected ? Ink : label == "—" ? GameUiTheme.MenuHelp : GameUiTheme.Text;
                canvas.Box(cell, selected ? _capturing ? Accent : Copper : Tile, 5);
                if (selected && _capturing)
                {
                    label = col == 0 ? "Press button…" : "Press key…";
                }
                else if (col == 0 && binding.Xbox is Pad.A or Pad.B or Pad.X or Pad.Y)
                {
                    var face = binding.Xbox switch
                    {
                        Pad.A => new Color4b(137, 225, 132),
                        Pad.B => Warning,
                        Pad.X => new Color4b(117, 194, 255),
                        _ => new Color4b(255, 215, 102)
                    };
                    canvas.Box(new(cell.MidX - 13, cell.MidY - 13, cell.MidX + 13, cell.MidY + 13), selected ? Ink : face, 13);
                    color = selected ? face : Ink;
                }
                canvas.Center(label, cell, color, .66f);
            }
        }
        var reset = Row(RowCount - 1);
        DrawReset(canvas, new(reset.Left, reset.Top, reset.MidX - 5, reset.Bottom), "Reset Xbox controls", _row == RowCount - 1 && _column == Column.Xbox);
        DrawReset(canvas, new(reset.MidX + 5, reset.Top, reset.Right, reset.Bottom), "Reset keyboard controls", _row == RowCount - 1 && _column != Column.Xbox);
    }

    private void DrawAudio(Canvas canvas)
    {
        for (var row = 0; row < 3; row++)
        {
            var bounds = Row(row);
            var selected = row == _row;
            var volume = Volume(row);
            var y = TrackY(row);
            var x = float.Lerp(TrackLeft, TrackRight, volume / 100f);
            var color = selected ? Copper : Accent;
            canvas.Box(bounds, selected ? Focus : Tile, 7);
            var (label, description) = row switch
            {
                0 => ("Master volume", "Adjust all game audio together. Set to zero to mute."),
                1 => ("Sound effects", "Footsteps, weapon strikes, spells and other sounds in the world."),
                _ => ("Music", "The soundtrack changes as you explore each area.")
            };
            canvas.Text(label, 58, bounds.Top + 43, selected ? Copper : GameUiTheme.Text, .98f);
            canvas.Text(description, 58, bounds.Top + 76, Muted, .71f);
            canvas.Box(new(TrackLeft, y - 5, TrackRight, y + 5), Ink, 5);
            if (volume > 0) canvas.Box(new(TrackLeft, y - 5, x, y + 5), color, 5);
            canvas.Box(new(x - 10, y - 10, x + 10, y + 10), color, 10);
            canvas.Center($"{volume}%", new(792, bounds.Top + 10, 904, bounds.Top + 56), color, .96f);
        }
        DrawReset(canvas, Row(3), "Reset audio", _row == 3);
    }

    private static void DrawReset(Canvas canvas, ScreenRectangle2D box, string text, bool selected)
    {
        canvas.Box(box, selected ? Copper : Line, 6, selected ? 0 : 1);
        canvas.Center(text, box, selected ? Ink : Muted, .69f);
    }

    private void DrawFooter(Canvas canvas)
    {
        var y = PanelSize.Y;
        canvas.Box(new(32, y - 89, 918, y - 88), Line);
        var tip = _page == Page.Audio ? "Volume changes take effect as you adjust the sliders."
            : _capturing ? "An assigned control will swap places with this one."
            : _row == RowCount - 1 ? "Reset one device and keep the other as it is."
            : Crossing && _tab != 0 ? "Tilt right stick for wheel. LB / RB change page. RT confirms."
            : Item(_row).Action switch
            {
                GameAction.LeftWeapon or GameAction.RightWeapon => "Left and right mouse buttons also use the corresponding hand.",
                >= GameAction.Left and <= GameAction.Down => "The left stick always moves and climbs.",
                _ => "Assigning a control that's in use swaps the two bindings."
            };
        var instructions = _page == Page.Audio ? "↑ ↓   Select       ← →   Adjust       Hold to change faster"
            : _capturing ? _column == Column.Xbox ? "Press a button or trigger. You can bind B here." : "Press a keyboard key to bind it."
            : _usingPad ? "D-pad / stick   Move        A   Select        X   Clear"
            : "Arrows   Move      Enter   Select      Del or right-click   Clear";
        canvas.Text(_note ?? tip, 32, y - 54, _note is null ? Muted : Accent, .68f, 650);
        canvas.Text(instructions, 32, y - 25, GameUiTheme.Text, .68f, 650);
        var back = _capturing ? "Menu / Esc   Cancel" : _usingPad ? "B   Save & back" : "Esc   Save & back";
        canvas.Box(BackButton, Tile, 6);
        canvas.Center(back, BackButton, Copper, .72f);
    }

    private readonly record struct Canvas(Renderer2D Renderer, Vector2f Origin, float Scale)
    {
        public void Box(ScreenRectangle2D box, Color4b color, float radius = 0, float stroke = 0) =>
            Renderer.DrawScreenRoundedRectangle(new(Origin.X + Scale * box.Left, Origin.Y + Scale * box.Top,
                Origin.X + Scale * box.Right, Origin.Y + Scale * box.Bottom), radius * Scale, color, stroke * Scale);

        public void Text(string label, float x, float baseline, Color4b color, float size, float width = float.PositiveInfinity)
        {
            if (float.IsFinite(width)) size = MathF.Min(size, width / Renderer.MeasureScreenText(label));
            Renderer.DrawScreenText(label, Origin + new Vector2f(x, baseline) * Scale, color, size * Scale);
        }

        public void Center(string label, ScreenRectangle2D box, Color4b color, float size)
        {
            var width = Renderer.MeasureScreenText(label);
            size = MathF.Min(size, (box.Width - 10) / width);
            Text(label, box.MidX - width * size / 2, box.MidY + 10 * size, color, size);
        }
    }
}
