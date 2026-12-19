using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.EditorUi;
using App2d.Simulation.Player;
using App2d.Views.Hero;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;
using System.Numerics;
using System.Runtime.InteropServices;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Views.Hud;

/// <summary>The in-game paper doll. Its preview and item icons render the actual authored parts.</summary>
internal sealed partial class EquipmentScreen(Wardrobe wardrobe)
{
    private readonly record struct Cell(int X, int Y, int Index = 0, WardrobeSlot? Slot = null, string? Label = null)
    {
        public int Width => Slot is null ? 66 : 46;
        public Vector2f Center => new(X + Width / 2, Y + Width / 2);
        public ScreenRectangle2D Bounds => new(X, Y, X + Width, Y + Width);
    }

    private static readonly Vector2f PanelSize = new(1080, 700);
    private static readonly ScreenRectangle2D CloseButton = new(937, 27, 1049, 59);
    private readonly Dictionary<string, (RenderTarget2D Target, nint Id)> _icons = [];
    private readonly LayeredMesh _drawing = new(), _iconDrawing = new();
    private readonly List<Attachment> _dressed = [];
    private CharacterPose? _pose;
    private PointCharacterRenderer? _renderer;
    private RenderTarget2D? _preview;
    private nint _previewId;
    private double _clock;
    private Vector2f _origin;
    private float _scale;

    private static readonly Color4b Panel = new(18, 24, 35), Stage = new(24, 33, 48), CellFill = new(29, 41, 58);
    private static readonly Color4b Border = new(59, 78, 98), Accent = new(126, 221, 197), Muted = new(147, 166, 185);
    private static readonly Color4b Gold = new(239, 204, 137), WrongSlot = new(230, 126, 114);
    private static readonly Color4b DropFill = new(29, 67, 68), DropBorder = new(74, 146, 136);
    private static readonly (WardrobeSlot Slot, string Label)[] LeftSlots =
    [
        (WardrobeSlot.Head, "Head"), (WardrobeSlot.Neck, "Neck"), (WardrobeSlot.Torso, "Torso"),
        (WardrobeSlot.Hips, "Hips"), (WardrobeSlot.Thighs, "Upper legs"), (WardrobeSlot.Shins, "Lower legs"),
        (WardrobeSlot.Robe, "Robe"),
    ];
    private static readonly (WardrobeSlot Slot, string Label)[] RightSlots =
    [
        (WardrobeSlot.Shoulders, "Shoulders"), (WardrobeSlot.UpperArms, "Upper arms"),
        (WardrobeSlot.Forearms, "Forearms"), (WardrobeSlot.Gloves, "Gloves"), (WardrobeSlot.Shoes, "Feet"),
    ];
    private static readonly Cell[] Cells = [.. Layout()];

    private static IEnumerable<Cell> Layout()
    {
        for (var i = 0; i < Wardrobe.Columns * Wardrobe.Rows; i++)
            yield return new(570 + i % Wardrobe.Columns * 74, 176 + i / Wardrobe.Columns * 74, Index: i);
        for (var i = 0; i < LeftSlots.Length; i++)
            yield return new(46, 120 + i * 64, Slot: LeftSlots[i].Slot, Label: LeftSlots[i].Label);
        for (var i = 0; i < RightSlots.Length; i++)
            yield return new(446, 120 + i * 64, Slot: RightSlots[i].Slot, Label: RightSlots[i].Label);
        yield return new(446, 504, Slot: WardrobeSlot.Cape, Label: "Cape");
        yield return new(46, 570, Slot: WardrobeSlot.LeftWeapon, Label: "Left weapon");
        yield return new(446, 570, Slot: WardrobeSlot.RightWeapon, Label: "Right weapon");
    }

    /// <summary>
    /// Draws the paper doll and handles mouse and keyboard interaction.
    /// </summary>
    /// <returns>Whether a shortcut was consumed, including Escape when closing.</returns>
    public bool Draw(GraphicsDevice device, ImGuiHost gui, FrameTime time, bool canOpen)
    {
        var shortcut = false;
        if ((canOpen && ImGui.IsKeyPressed(ImGuiKey.F7, false)) || (IsOpen && ImGui.IsKeyPressed(ImGuiKey.Escape, false)))
        {
            Toggle();
            shortcut = true;
        }
        if (!IsOpen) return shortcut;

        var io = ImGui.GetIO();
        if (io.DisplaySize.X <= 32 || io.DisplaySize.Y <= 32) return shortcut;
        _scale = MathF.Min(Ui.Scale, MathF.Min((io.DisplaySize.X - 32) / PanelSize.X, (io.DisplaySize.Y - 32) / PanelSize.Y));
        var size = PanelSize * _scale;
        _origin = (new Vector2f(io.DisplaySize) - size) / 2;
        UpdateMouse(io, time.TotalSeconds);
        _clock += time.DeltaSeconds;
        PrepareImages(device, gui);

        ImGui.GetBackgroundDrawList().AddRectFilled(Vector2.Zero, io.DisplaySize, new Color4b(4, 8, 15, 195).PackedValue);
        ImGui.SetNextWindowPos(_origin.ToVector2(), ImGuiCond.Always);
        ImGui.SetNextWindowSize(size.ToVector2(), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 14 * _scale);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Panel.PackedValue);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar |
                                        ImGuiWindowFlags.NoResize |
                                        ImGuiWindowFlags.NoMove |
                                        ImGuiWindowFlags.NoCollapse |
                                        ImGuiWindowFlags.NoSavedSettings |
                                        ImGuiWindowFlags.NoScrollbar |
                                        ImGuiWindowFlags.NoScrollWithMouse;
        ImGui.Begin("Equipment###PaperDoll", flags);
        var draw = ImGui.GetWindowDrawList();
        Text(draw, At(28, 19), "Equipment", 30, Color4b.White);
        if (DrawCloseButton())
        {
            Toggle();
            shortcut = true;
        }
        draw.AddLine(At(24, 83).ToVector2(), At(1056, 83).ToVector2(), Border.PackedValue);
        draw.AddRectFilled(At(24, 99).ToVector2(), At(528, 624).ToVector2(), Stage.PackedValue, 10 * _scale);
        draw.AddImage(_previewId, At(142, 151).ToVector2(), At(410, 551).ToVector2());
        draw.AddLine(At(170, 548).ToVector2(), At(383, 548).ToVector2(), Border.PackedValue, _scale);

        Text(draw, At(570, 111), "Inventory", 23, Color4b.White);
        foreach (var cell in Cells) DrawCell(draw, cell);

        if (_usingGamepad) DrawGamepadCursor();
        draw.AddLine(At(24, 634).ToVector2(), At(1056, 634).ToVector2(), Border.PackedValue);
        Text(draw, At(28, 646), Status(), 16, Gold);
        var controls = !_usingGamepad ? "Game paused  /  View, F7 or Esc to return" : IsDragging
            ? "Release A to drop on a highlighted slot     B  Cancel     View  Close"
            : "Left stick  Move cursor     D-pad  Step by slot     Hold A  Drag     Double-tap A or press X  Equip / unequip     B / View  Close";
        Text(draw, At(28, 671), controls, 16, Muted);
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
        return shortcut;
    }

    private Vector2f At(float x, float y) => _origin + new Vector2f(x, y) * _scale;
    private void Text(ImDrawListPtr draw, Vector2f position, string text, float size, Color4b color) =>
        draw.AddText(ImGui.GetFont(), size * _scale, position.ToVector2(), color.PackedValue, text);
    private WardrobeItem? Item(Cell cell) => cell.Slot is { } slot ? wardrobe.Equipped(slot) : wardrobe.Inventory[cell.Index];

    private bool DrawCloseButton()
    {
        ImGui.SetCursorScreenPos(At(CloseButton.Left, CloseButton.Top).ToVector2());
        var label = "Close [F7]###equipment-close";
        if (_usingGamepad)
        {
            var hovered = OverClose && _pressed is null;
            label = hovered ? "Close [A]###equipment-close" : "Close [View]###equipment-close";
            var color = !hovered ? UiTheme.Button : _closePressed ? UiTheme.ButtonActive : UiTheme.ButtonHovered;
            ImGui.PushStyleColor(ImGuiCol.Button, color);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, color);
        }
        var clicked = ImGui.Button(label, new Vector2(CloseButton.Width, CloseButton.Height) * _scale);
        if (_usingGamepad) ImGui.PopStyleColor(2);
        return clicked;
    }

    private string Status()
    {
        if (_message is not null) return _message;
        if (DragSource is { } source)
        {
            var name = Item(source)?.Name;
            if (_hovered is not { } target || target == source) return $"Dragging {name}";
            if (!CanDrop(source, target)) return $"{name} doesn't fit here.";
            return Item(target) is { } other ? $"Swap {name} with {other.Name}" : $"Move {name} to {target.Label ?? "inventory"}";
        }
        if (!_usingGamepad) return "Drag gear to a slot or double-click to equip. Right-click to unequip.";
        if (OverClose) return "Press A to close equipment.";
        if (_hovered is not { } cell) return "Game paused";
        var item = Item(cell)?.Name ?? "Empty";
        return cell.Label is { } label ? $"{label}  /  {item}" : item;
    }

    private void DrawCell(ImDrawListPtr draw, Cell cell)
    {
        var min = At(cell.X, cell.Y);
        var max = min + new Vector2f(cell.Width) * _scale;
        var item = Item(cell);
        var hovered = _hovered == cell;
        // Preview compatible gear slots on hover. During a drag, also show legal inventory swaps.
        var candidate = DragSource ?? (cell.Slot is not null && _hovered?.Slot is null ? _hovered : null);
        var fits = candidate is { } source && CanDrop(source, cell);
        var gearTarget = fits && cell.Slot is not null;
        var invalid = hovered && IsDragging && DragSource != cell && !fits;
        var edge = invalid ? WrongSlot : hovered ? Gold : gearTarget ? Accent : fits ? DropBorder : Border;
        var fill = gearTarget || (hovered && fits) ? DropFill : CellFill;
        draw.AddRectFilled(min.ToVector2(), max.ToVector2(), fill.PackedValue, 7 * _scale);
        draw.AddRect(min.ToVector2(), max.ToVector2(), edge.PackedValue, 7 * _scale, ImDrawFlags.None,
            (hovered ? 3 : fits ? 2 : 1) * _scale);
        if (item is not null)
        {
            // Lift the original icon in place and keep the grabbed point under the cursor.
            var dragging = DragSource == cell;
            var layer = dragging ? ImGui.GetForegroundDrawList() : draw;
            var offset = dragging ? (CursorPosition - _pressPosition) * _scale : Vector2f.Zero;
            var pad = new Vector2f(7) * _scale;
            var alpha = IsDragging && hovered && !dragging ? 80 : 255;
            layer.AddImage(_icons[item.Id].Id, (min + pad + offset).ToVector2(), (max - pad + offset).ToVector2(),
                Vector2.Zero, Vector2.One, new Color4b(255, 255, 255, alpha).PackedValue);
        }
        else if (cell.Slot is not null && !(hovered && IsDragging))
        {
            var empty = cell.Slot is WardrobeSlot.LeftWeapon or WardrobeSlot.RightWeapon ? "Punch" : "Empty";
            Text(draw, min + new Vector2f(7, (cell.Width - 14) / 2) * _scale, empty, 14, Muted);
        }
        if (cell.Label is { } label) Text(draw, min - new Vector2f(0, 18) * _scale, label, 13, Gold);
        if (gearTarget || (hovered && fits))
        {
            var badge = At(cell.X + cell.Width - 3, cell.Y + 4);
            draw.AddCircleFilled(badge.ToVector2(), 8 * _scale, Accent.PackedValue);
            var join = badge + new Vector2f(-1, 3) * _scale;
            draw.AddLine((badge - new Vector2f(4, 0) * _scale).ToVector2(), join.ToVector2(), Panel.PackedValue, 2 * _scale);
            draw.AddLine(join.ToVector2(), (badge + new Vector2f(4, -3) * _scale).ToVector2(), Panel.PackedValue, 2 * _scale);
        }
        if (!_usingGamepad && hovered && !IsDragging && item is not null)
        {
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(item.Name);
            ImGui.EndTooltip();
        }
    }

    private void DrawGamepadCursor()
    {
        var draw = ImGui.GetForegroundDrawList();
        var tip = _origin + CursorPosition * _scale;
        ImGui.SetMouseCursor(ImGuiMouseCursor.None);
        Vector2 P(float x, float y) => (tip + new Vector2f(x, y) * _scale).ToVector2();
        draw.AddLine(P(7, 12), P(13, 24), Panel.PackedValue, 7 * _scale);
        draw.AddTriangleFilled(P(-1, -2), P(20, 14), P(-1, 21), Panel.PackedValue);
        draw.AddLine(P(7, 12), P(13, 24), Color4b.White.PackedValue, 3 * _scale);
        draw.AddTriangleFilled(P(1, 2), P(16, 13), P(1, 18), Color4b.White.PackedValue);
    }

    private void PrepareImages(GraphicsDevice device, ImGuiHost gui)
    {
        foreach (var item in wardrobe.Items)
        {
            if (_icons.ContainsKey(item.Id)) continue;
            var target = RenderCapture2D.CreateTarget(device, 112, 112);
            _iconDrawing.Clear();
            item.Icon.Paint(_iconDrawing, Frame3D.Identity);
            RenderIcon(device, target);
            _icons.Add(item.Id, (target, gui.Register(target)));
        }
        var width = Math.Max(1, (int)(268 * _scale));
        var height = Math.Max(1, (int)(400 * _scale));
        if (_preview is null || _preview.Width != width || _preview.Height != height)
        {
            if (_preview is not null)
            {
                gui.Unregister(_previewId);
                _preview.Dispose();
            }
            _preview = RenderCapture2D.CreateTarget(device, width, height);
            _previewId = gui.Register(_preview);
        }
        RenderPreview(device, _preview);
    }

    internal void RenderPreview(GraphicsDevice device, RenderTarget2D target)
    {
        var moves = wardrobe.Moves;
        var idle = moves[HeroMoves.Idle];
        var leftShield = wardrobe.Equipped(WardrobeSlot.LeftWeapon)?.Weapon is { } lw && WeaponCatalog.Get(lw.Kind).Style == SwingStyle.Shield
            ? HeldShield.RestOverlay(PersonSkeleton.LeftGrip) : (PoseOverlay?)null;
        var rightShield = wardrobe.Equipped(WardrobeSlot.RightWeapon)?.Weapon is { } rw && WeaponCatalog.Get(rw.Kind).Style == SwingStyle.Shield
            ? HeldShield.RestOverlay(PersonSkeleton.RightGrip) : (PoseOverlay?)null;
        var pose = (_pose ??= CharacterPose.Rest(moves.Skeleton))
            .Resample(idle, _clock, repeat: true, overlays: [leftShield, rightShield])
            .SetAttachmentState(PersonFace.Slot, PersonFace.Default);
        pose.Clock = _clock;
        _drawing.Clear();
        wardrobe.Dress(_dressed, pose, idle, (float)(_clock % idle.Duration), WeaponId.None);
        AttachmentPainter.Paint(_drawing, pose.Posed, CollectionsMarshal.AsSpan(_dressed), (float)_clock);

        // Use the body at rest and leave room above it for gear. Keep the floor fixed through changes of outfit and pose.
        var ppu = target.Height * .74f / moves.Hero.Height;
        var anchor = new Vector2f(target.Width * .5f, target.Height * .97f);
        RenderDrawing(device, target, _drawing, anchor, ppu);
    }

    private void RenderIcon(GraphicsDevice device, RenderTarget2D target)
    {
        var min = _iconDrawing.Min;
        var max = _iconDrawing.Max;
        var ppu = MathF.Min(target.Width / MathF.Max(.01f, max.X - min.X), target.Height / MathF.Max(.01f, max.Y - min.Y)) * .76f;
        var anchor = new Vector2f(target.Width / 2f - (min.X + max.X) / 2 * ppu, target.Height / 2f + (min.Y + max.Y) / 2 * ppu);
        RenderDrawing(device, target, _iconDrawing, anchor, ppu);
    }

    private void RenderDrawing(GraphicsDevice device, RenderTarget2D target, LayeredMesh drawing, Vector2f anchor, float ppu)
    {
        _renderer ??= new(device);
        using var bound = device.UseRenderTarget(target, Color4b.Transparent);
        _renderer.DrawActor(drawing, LayeredMeshRenderer.Projection(target.Width, target.Height, anchor, ppu), Matrix.Identity);
    }

    public void ReleaseDevice(ImGuiHost? gui)
    {
        if (_preview is not null) gui?.Unregister(_previewId);
        _preview?.Dispose();
        _preview = null;
        foreach (var (target, id) in _icons.Values)
        {
            gui?.Unregister(id);
            target.Dispose();
        }
        _icons.Clear();
        _renderer?.Dispose();
        _renderer = null;
    }
}
