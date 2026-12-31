using App2d.Animation;
using App2d.Core;
using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.EditorUi;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Views.Hero;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;
using System.Numerics;
using System.Runtime.InteropServices;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Views.Hud;

/// <summary>The in-game paper doll. Its preview and item icons render the actual authored parts; its Spells tab uses pure vector icons.</summary>
internal sealed partial class EquipmentScreen(Wardrobe wardrobe, GameControls controls)
{
    internal EquipmentScreen(Wardrobe wardrobe) : this(wardrobe, new GameControls()) { }

    private EquipmentState Equipment => wardrobe.Equipment;

    private enum Tab { Gear, Spells }

    private readonly record struct Cell(
        int X,
        int Y,
        int Index = 0,
        EquipmentSlot? Slot = null,
        string? Label = null,
        int? SpellSlot = null,
        SpellId? BookSpell = null)
    {
        public const int InventoryHeight = 44;
        public bool IsSpellCell => SpellSlot is not null || BookSpell is not null;
        public const int BookHeight = 38;
        public int Height => IsSpellCell ? (SpellSlot is not null ? 96 : BookHeight) : (Slot is null ? InventoryHeight : 54);
        public int Width => IsSpellCell ? 460 : (Slot is null ? 66 : Height);
        public Vector2f Center => new(X + Width / 2f, Y + Height / 2f);
        public ScreenRectangle2D Bounds => new(X, Y, X + Width, Y + Height);
    }

    private static readonly Vector2f PanelSize = new(1080, 700);
    private static readonly ScreenRectangle2D GearTabButton = new(28, 22, 188, 64);
    private static readonly ScreenRectangle2D SpellsTabButton = new(200, 22, 360, 64);
    private static readonly ScreenRectangle2D SpellbookArea = new(552, 99, 1056, 624);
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
    private static readonly Color4b TabIdleFill = new(25, 34, 49), TabActiveFill = new(34, 52, 68);
    private static readonly (EquipmentSlot Slot, string Label)[] LeftSlots =
    [
        (EquipmentSlot.Head, "Head"), (EquipmentSlot.Neck, "Neck"), (EquipmentSlot.Body, "Body"),
        (EquipmentSlot.Legs, "Legs"), (EquipmentSlot.LeftWeapon, "Left weapon"),
    ];
    private static readonly (EquipmentSlot Slot, string Label)[] RightSlots =
    [
        (EquipmentSlot.Arms, "Arms"), (EquipmentSlot.Gloves, "Gloves"), (EquipmentSlot.Robe, "Robe"),
        (EquipmentSlot.Cape, "Cape"), (EquipmentSlot.RightWeapon, "Right weapon"),
    ];
    private static readonly Cell[] Cells = [.. LayoutGear()];
    private static readonly Cell[] SpellCells = [.. LayoutSpells()];
    private static readonly Lazy<SpellTuning> DisplayTuning = new(() => GameResources.Shared.Get<SpellTuning>("player-spells"));

    private static IEnumerable<Cell> LayoutGear()
    {
        for (var i = 0; i < EquipmentState.Columns * EquipmentState.Rows; i++)
            yield return new(570 + i % EquipmentState.Columns * 74, 144 + i / EquipmentState.Columns * (Cell.InventoryHeight + 4), Index: i);
        for (var i = 0; i < LeftSlots.Length; i++)
            yield return new(46, 132 + i * 108, Slot: LeftSlots[i].Slot, Label: LeftSlots[i].Label);
        for (var i = 0; i < RightSlots.Length; i++)
            yield return new(446, 132 + i * 108, Slot: RightSlots[i].Slot, Label: RightSlots[i].Label);
    }

    private static IEnumerable<Cell> LayoutSpells()
    {
        for (var i = 0; i < SpellLoadout.SlotCount; i++)
            yield return new(46, 152 + i * 112, SpellSlot: i);
        for (var i = 0; i < SpellCatalog.All.Length; i++)
            yield return new(574, 148 + i * (Cell.BookHeight + 1), BookSpell: SpellCatalog.All[i].Id);
    }

    private Cell[] ActiveCells => _tab == Tab.Gear ? Cells : SpellCells;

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

        if (ImGui.IsKeyPressed(ImGuiKey.Tab, false))
        {
            SwitchTab(_tab == Tab.Gear ? Tab.Spells : Tab.Gear);
            shortcut = true;
        }

        var io = ImGui.GetIO();
        if (io.DisplaySize.X <= 32 || io.DisplaySize.Y <= 32) return shortcut;
        _scale = MathF.Min(Ui.Scale, MathF.Min((io.DisplaySize.X - 32) / PanelSize.X, (io.DisplaySize.Y - 32) / PanelSize.Y));
        var size = PanelSize * _scale;
        _origin = (new Vector2f(io.DisplaySize) - size) / 2;
        UpdateMouse(io, time.TotalSeconds);
        _clock += time.DeltaSeconds;
        if (_tab == Tab.Gear) PrepareImages(device, gui);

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

        DrawTabs(draw);
        if (DrawCloseButton())
        {
            Toggle();
            shortcut = true;
        }
        draw.AddLine(At(24, 83).ToVector2(), At(1056, 83).ToVector2(), Border.PackedValue);

        if (_tab == Tab.Gear) DrawGearTab(draw);
        else DrawSpellsTab(draw);

        DrawItemTooltip();
        if (_usingGamepad) DrawGamepadCursor();
        draw.AddLine(At(24, 634).ToVector2(), At(1056, 634).ToVector2(), Border.PackedValue);
        Text(draw, At(28, 646), Status(), 16, Gold);
        var controls = _tab == Tab.Gear
            ? (!_usingGamepad ? "Game paused  /  Tab  Spells  /  View, F7 or Esc to return" : IsDragging
                ? "Release A to drop on a highlighted slot     B  Cancel     View  Close"
                : "LB/RB  Tabs     Left stick  Move     D-pad  Step     Hold A  Drag     Double-tap A / X  Equip     B / View  Close")
            : (!_usingGamepad ? "Game paused  /  Tab  Equipment  /  Drag, double-click to equip, right-click to unequip" : IsDragging
                ? "Release A on an active slot to equip / swap, or spellbook to clear     B  Cancel"
                : "LB/RB  Tabs     D-pad  Step     Hold A  Drag     A  Select slot     X  Equip / unequip     B / View  Close");
        Text(draw, At(28, 671), controls, 16, Muted);
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
        return shortcut;
    }

    private void DrawTabs(ImDrawListPtr draw)
    {
        DrawTab(draw, GearTabButton, "Equipment", Tab.Gear);
        DrawTab(draw, SpellsTabButton, "Spells", Tab.Spells);
        if (_usingGamepad)
        {
            Text(draw, At(SpellsTabButton.Right + 14, 34), "[LB / RB]", 15, Muted);
        }
    }

    private void DrawTab(ImDrawListPtr draw, ScreenRectangle2D bounds, string label, Tab tab)
    {
        var active = _tab == tab;
        var hovered = bounds.Contains(CursorPosition.X, CursorPosition.Y);
        var min = At(bounds.Left, bounds.Top).ToVector2();
        var max = At(bounds.Right, bounds.Bottom).ToVector2();
        var fill = active ? TabActiveFill : TabIdleFill;
        var edge = active ? Accent : hovered ? Gold : Border;
        draw.AddRectFilled(min, max, fill.PackedValue, 8 * _scale);
        draw.AddRect(min, max, edge.PackedValue, 8 * _scale, ImDrawFlags.None, (active ? 2.5f : 1.5f) * _scale);
        if (active)
        {
            draw.AddLine(
                At(bounds.Left + 14, bounds.Bottom - 2).ToVector2(),
                At(bounds.Right - 14, bounds.Bottom - 2).ToVector2(),
                Accent.PackedValue,
                3 * _scale);
        }
        Text(draw, At(bounds.Left + 20, bounds.Top + 10), label, 22, active ? Color4b.White : Muted);
    }

    private void DrawGearTab(ImDrawListPtr draw)
    {
        draw.AddRectFilled(At(24, 99).ToVector2(), At(528, 624).ToVector2(), Stage.PackedValue, 10 * _scale);
        draw.AddImage(_previewId, At(142, 151).ToVector2(), At(410, 551).ToVector2());
        draw.AddLine(At(170, 548).ToVector2(), At(383, 548).ToVector2(), Border.PackedValue, _scale);

        Text(draw, At(570, 103), "Inventory", 23, Color4b.White);
        Text(draw, At(942, 108), $"{Equipment.Inventory.Count(item => item is not null)} / {Equipment.Inventory.Count}", 16, Muted);
        foreach (var cell in Cells) DrawCell(draw, cell);
    }

    private void DrawSpellsTab(ImDrawListPtr draw)
    {
        draw.AddRectFilled(At(24, 99).ToVector2(), At(528, 624).ToVector2(), Stage.PackedValue, 10 * _scale);
        Text(draw, At(46, 108), "Active Spells", 23, Color4b.White);
        Text(draw, At(376, 113), "Selected highlighted", 14, Muted);

        draw.AddRectFilled(At(SpellbookArea.Left, SpellbookArea.Top).ToVector2(), At(SpellbookArea.Right, SpellbookArea.Bottom).ToVector2(), Stage.PackedValue, 10 * _scale);
        var equippedCount = 0;
        for (var i = 0; i < SpellLoadout.SlotCount; i++)
            if (Equipment.Spells[i] != SpellId.None) equippedCount++;
        Text(draw, At(574, 108), "Spellbook", 23, Color4b.White);
        Text(draw, At(952, 113), $"{equippedCount} / {SpellLoadout.SlotCount} active", 15, Muted);

        foreach (var cell in SpellCells) DrawSpellCell(draw, cell);

        if (DragSource is { SpellSlot: not null } &&
            SpellbookArea.Contains(CursorPosition.X, CursorPosition.Y) &&
            _hovered?.SpellSlot is null)
        {
            var min = At(SpellbookArea.Left + 4, SpellbookArea.Top + 4).ToVector2();
            var max = At(SpellbookArea.Right - 4, SpellbookArea.Bottom - 4).ToVector2();
            draw.AddRect(min, max, DropBorder.PackedValue, 8 * _scale, ImDrawFlags.None, 2.5f * _scale);
        }
    }

    private void DrawSpellCell(ImDrawListPtr draw, Cell cell)
    {
        var min = At(cell.X, cell.Y);
        var max = min + new Vector2f(cell.Width, cell.Height) * _scale;
        var spell = SpellOf(cell);
        var info = SpellPresentation.Get(spell);
        var hovered = _hovered == cell;
        var draggingThis = DragSource == cell;
        var selectedSlot = cell.SpellSlot is { } s && s == _selectedSpellSlot;

        var isDropTarget = DragSource is { } src && src != cell && (
            cell.SpellSlot is not null ||
            (src.SpellSlot is not null && cell.BookSpell is not null));
        var edge = hovered && IsDragging && DragSource != cell
            ? Accent
            : hovered ? Gold
            : isDropTarget && cell.SpellSlot is not null ? Accent
            : selectedSlot ? DropBorder
            : Border;
        var fill = isDropTarget && hovered ? DropFill : selectedSlot ? TabActiveFill : CellFill;

        draw.AddRectFilled(min.ToVector2(), max.ToVector2(), fill.PackedValue, 8 * _scale);
        draw.AddRect(min.ToVector2(), max.ToVector2(), edge.PackedValue, 8 * _scale, ImDrawFlags.None,
            (hovered || (isDropTarget && cell.SpellSlot is not null) ? 2.5f : selectedSlot ? 2f : 1.2f) * _scale);

        var tuning = DisplayTuning.Value;
        var iconCenter = min + new Vector2f(cell.SpellSlot is not null ? 44 : 27, cell.Height / 2f) * _scale;
        var iconRadius = (cell.SpellSlot is not null ? 24 : 15) * _scale;

        if (cell.SpellSlot is { } slot)
        {
            var badgeMin = min + new Vector2f(14, 10) * _scale;
            var badgeMax = min + new Vector2f(84, 30) * _scale;
            draw.AddRectFilled(badgeMin.ToVector2(), badgeMax.ToVector2(), TabIdleFill.PackedValue, 4 * _scale);
            draw.AddRect(badgeMin.ToVector2(), badgeMax.ToVector2(), (selectedSlot ? Accent : Border).PackedValue, 4 * _scale, ImDrawFlags.None, _scale);
            DrawBinding(draw, slot, badgeMin, badgeMax, selectedSlot ? Accent : Gold);

            if (spell != SpellId.None)
            {
                var layer = draggingThis ? ImGui.GetForegroundDrawList() : draw;
                var dragOffset = draggingThis ? (CursorPosition - _pressPosition) * _scale : Vector2f.Zero;
                var alpha = IsDragging && hovered && !draggingThis ? 90 : 255;
                DrawSpellIcon(layer, iconCenter + new Vector2f(0, 10) * _scale + dragOffset, iconRadius * 0.9f, info, alpha);

                Text(draw, min + new Vector2f(96, 14) * _scale, info.Name, 20, Color4b.White);
                Text(draw, min + new Vector2f(96, 40) * _scale, SpellStatsLine(spell, tuning), 14, info.Accent);
                Text(draw, min + new Vector2f(96, 63) * _scale, info.Description, 14, Muted);
            }
            else
            {
                Text(draw, min + new Vector2f(96, 36) * _scale, "Empty slot", 18, Muted);
                Text(draw, min + new Vector2f(96, 60) * _scale, "Drag or quick-equip a spell here", 13, Muted);
            }
        }
        else if (cell.BookSpell is { } bookSpell)
        {
            var layer = draggingThis ? ImGui.GetForegroundDrawList() : draw;
            var dragOffset = draggingThis ? (CursorPosition - _pressPosition) * _scale : Vector2f.Zero;
            var alpha = IsDragging && hovered && !draggingThis ? 90 : 255;
            DrawSpellIcon(layer, iconCenter + dragOffset, iconRadius, info, alpha);

            Text(draw, min + new Vector2f(52, 2) * _scale, info.Name, 16, Color4b.White);
            Text(draw, min + new Vector2f(52, 20) * _scale, SpellStatsLine(bookSpell, tuning), 13, Muted);

            var equippedSlot = Equipment.Spells.IndexOf(bookSpell);
            if (equippedSlot >= 0)
            {
                var pillMin = min + new Vector2f(cell.Width - 82, 6) * _scale;
                var pillMax = min + new Vector2f(cell.Width - 12, 32) * _scale;
                draw.AddRectFilled(pillMin.ToVector2(), pillMax.ToVector2(), DropFill.PackedValue, 5 * _scale);
                draw.AddRect(pillMin.ToVector2(), pillMax.ToVector2(), Accent.PackedValue, 5 * _scale, ImDrawFlags.None, 1.5f * _scale);
                DrawBinding(draw, equippedSlot, pillMin, pillMax, Accent);
            }
        }
    }

    private static string SpellStatsLine(SpellId spell, SpellTuning tuning)
    {
        var (cost, secs, damage, _) = tuning.For(spell);
        return spell switch
        {
            SpellId.Heal => $"Energy {cost}  /  {secs:0.00}s  /  Small self-heal",
            SpellId.GreaterHeal => $"Energy {cost}  /  {secs:0.00}s  /  Medium self-heal",
            SpellId.Fireball or SpellId.EnergyBolt => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage} projectile",
            SpellId.Explode => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage} delayed blast",
            SpellId.Lightning => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage} sky ray",
            SpellId.Telekinesis => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage} rock throw",
            SpellId.Curse => $"Energy {cost}  /  {secs:0.00}s  /  -{tuning.CurseReduction * 100:0}% max life for {tuning.CurseDuration:0.#}s",
            SpellId.MagicDart => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage}  /  {tuning.MagicDartInterruptChance * 100:0}% interrupt",
            SpellId.Flamestrike => $"Energy {cost}  /  {secs:0.00}s  /  Dmg {damage} ground ray",
            SpellId.Poison => $"Energy {cost}  /  {secs:0.00}s  /  {tuning.PoisonTickDamage}x{tuning.PoisonTickCount} poison / {tuning.PoisonTickIntervalSeconds:0.0}s",
            SpellId.MeteorSwarm => $"Energy {cost}  /  {secs:0.00}s  /  {tuning.MeteorSwarmCount}x{damage} meteors",
            _ => ""
        };
    }

    private static void DrawSpellIcon(ImDrawListPtr draw, Vector2f center, float radius, SpellInfo info, int alpha)
    {
        Color4b Tint(Color4b c, float factor = 1f) => new(c.R, c.G, c.B, (int)Math.Clamp(c.A * factor * (alpha / 255f), 0, 255));
        var bg = Tint(new(18, 24, 35), 0.9f);
        var accent = Tint(info.Accent);
        var white = Tint(new(245, 252, 255));
        var c = center.ToVector2();
        Vector2 P(float x, float y) => (center + new Vector2f(x, y) * radius).ToVector2();

        draw.AddCircleFilled(c, radius, bg.PackedValue);
        draw.AddCircle(c, radius, Tint(info.Accent, 0.7f).PackedValue, 0, MathF.Max(1f, radius * 0.1f));

        switch (info.Id)
        {
            case SpellId.Heal:
            case SpellId.GreaterHeal:
                var arm = radius * (info.Id == SpellId.Heal ? 0.42f : 0.56f);
                var thick = radius * (info.Id == SpellId.Heal ? 0.2f : 0.26f);
                draw.AddRectFilled(P(-thick / radius, -arm / radius), P(thick / radius, arm / radius), accent.PackedValue, 2);
                draw.AddRectFilled(P(-arm / radius, -thick / radius), P(arm / radius, thick / radius), accent.PackedValue, 2);
                if (info.Id == SpellId.GreaterHeal)
                    draw.AddCircle(c, radius * 0.76f, Tint(accent, 0.65f).PackedValue, 0, MathF.Max(1f, radius * 0.08f));
                break;
            case SpellId.Fireball:
                draw.AddCircleFilled(P(-0.08f, 0.08f), radius * 0.48f, Tint(new(246, 82, 30)).PackedValue);
                draw.AddCircleFilled(P(0.02f, 0.04f), radius * 0.3f, Tint(new(255, 200, 72)).PackedValue);
                draw.AddTriangleFilled(P(-0.45f, -0.05f), P(0.18f, -0.58f), P(0.32f, 0.18f), Tint(new(255, 132, 42), 0.9f).PackedValue);
                break;
            case SpellId.Explode:
                for (var i = 0; i < 8; i++)
                {
                    var a = i * MathF.Tau / 8f;
                    var inner = (center + Vector2f.FromPolar(radius * 0.32f, a)).ToVector2();
                    var outer = (center + Vector2f.FromPolar(radius * 0.72f, a)).ToVector2();
                    draw.AddLine(inner, outer, accent.PackedValue, MathF.Max(1.5f, radius * 0.12f));
                }
                draw.AddCircleFilled(c, radius * 0.36f, Tint(new(255, 210, 82)).PackedValue);
                break;
            case SpellId.EnergyBolt:
                draw.AddCircleFilled(c, radius * 0.5f, Tint(accent, 0.55f).PackedValue);
                draw.AddCircle(c, radius * 0.5f, accent.PackedValue, 0, MathF.Max(1.5f, radius * 0.1f));
                draw.AddLine(P(0.24f, -0.55f), P(-0.22f, 0.02f), white.PackedValue, MathF.Max(1.5f, radius * 0.12f));
                draw.AddLine(P(-0.22f, 0.02f), P(0.18f, 0.02f), white.PackedValue, MathF.Max(1.5f, radius * 0.12f));
                draw.AddLine(P(0.18f, 0.02f), P(-0.24f, 0.55f), white.PackedValue, MathF.Max(1.5f, radius * 0.12f));
                break;
            case SpellId.Curse:
                draw.AddCircle(c, radius * .55f, accent.PackedValue, 0, MathF.Max(1.5f, radius * .13f));
                draw.AddCircleFilled(P(.4f, -.4f), radius * .18f, white.PackedValue);
                draw.AddCircleFilled(P(-.4f, .4f), radius * .18f, white.PackedValue);
                break;
            case SpellId.MagicDart:
                draw.AddTriangleFilled(P(-.53f, .1f), P(.66f, -.66f), P(-.1f, .53f), accent.PackedValue);
                draw.AddLine(P(-.65f, .65f), P(.22f, -.22f), white.PackedValue, MathF.Max(1.5f, radius * .12f));
                break;
            case SpellId.Telekinesis:
                draw.AddCircle(c, radius * .7f, accent.PackedValue, 0, MathF.Max(1.5f, radius * .1f));
                draw.AddTriangleFilled(P(-.43f, .22f), P(.05f, -.46f), P(.43f, .22f), white.PackedValue);
                draw.AddLine(P(-.27f, .4f), P(.27f, .4f), accent.PackedValue, 1.5f);
                break;
            case SpellId.Lightning:
                draw.AddLine(P(0.15f, -0.74f), P(-0.28f, -0.04f), accent.PackedValue, MathF.Max(2f, radius * 0.18f));
                draw.AddLine(P(-0.28f, -0.04f), P(0.22f, -0.04f), accent.PackedValue, MathF.Max(2f, radius * 0.18f));
                draw.AddLine(P(0.22f, -0.04f), P(-0.18f, 0.72f), accent.PackedValue, MathF.Max(2f, radius * 0.18f));
                draw.AddLine(P(0.15f, -0.74f), P(-0.28f, -0.04f), white.PackedValue, MathF.Max(1f, radius * 0.08f));
                draw.AddLine(P(-0.28f, -0.04f), P(0.22f, -0.04f), white.PackedValue, MathF.Max(1f, radius * 0.08f));
                draw.AddLine(P(0.22f, -0.04f), P(-0.18f, 0.72f), white.PackedValue, MathF.Max(1f, radius * 0.08f));
                break;
            case SpellId.Flamestrike:
                draw.AddTriangleFilled(P(-0.5f, 0.58f), P(0.5f, 0.58f), P(0f, -0.68f), Tint(new(210, 42, 24)).PackedValue);
                draw.AddTriangleFilled(P(-0.32f, 0.58f), P(0.32f, 0.58f), P(0f, -0.34f), Tint(new(255, 138, 36)).PackedValue);
                draw.AddTriangleFilled(P(-0.16f, 0.58f), P(0.16f, 0.58f), P(0f, 0.02f), Tint(new(255, 236, 130)).PackedValue);
                break;
            case SpellId.Poison:
                draw.AddTriangleFilled(P(-0.38f, 0.12f), P(0.38f, 0.12f), P(0f, -0.66f), Tint(new(64, 198, 76)).PackedValue);
                draw.AddCircleFilled(P(0f, 0.18f), radius * 0.4f, Tint(new(92, 226, 104)).PackedValue);
                draw.AddCircleFilled(P(-0.12f, 0.12f), radius * 0.14f, Tint(new(196, 255, 180)).PackedValue);
                draw.AddCircleFilled(P(0.38f, -0.26f), radius * 0.14f, Tint(new(148, 255, 128)).PackedValue);
                draw.AddCircleFilled(P(-0.36f, -0.18f), radius * 0.1f, Tint(new(148, 255, 128)).PackedValue);
                break;
            case SpellId.MeteorSwarm:
                draw.AddLine(P(-0.52f, -0.46f), P(-0.16f, 0.14f), Tint(new(255, 104, 38)).PackedValue, MathF.Max(1.5f, radius * 0.14f));
                draw.AddLine(P(-0.18f, -0.62f), P(0.18f, 0.2f), Tint(new(255, 152, 52)).PackedValue, MathF.Max(1.8f, radius * 0.16f));
                draw.AddLine(P(0.16f, -0.46f), P(0.46f, 0.26f), Tint(new(255, 104, 38)).PackedValue, MathF.Max(1.5f, radius * 0.14f));
                draw.AddCircleFilled(P(-0.16f, 0.18f), radius * 0.18f, Tint(new(255, 222, 108)).PackedValue);
                draw.AddCircleFilled(P(0.18f, 0.26f), radius * 0.22f, Tint(new(255, 222, 108)).PackedValue);
                draw.AddCircleFilled(P(0.46f, 0.3f), radius * 0.16f, Tint(new(255, 180, 72)).PackedValue);
                break;
        }
    }

    private Vector2f At(float x, float y) => _origin + new Vector2f(x, y) * _scale;
    private void DrawBinding(ImDrawListPtr draw, int slot, Vector2f min, Vector2f max, Color4b color)
    {
        var text = controls.SpellBadge(slot);
        var width = ImGui.CalcTextSize(text).X / ImGui.GetFontSize();
        var size = MathF.Min(14f, ((max.X - min.X) / _scale - 6) / width);
        Text(draw, (min + max - new Vector2f(width, 1) * size * _scale) / 2, text, size, color);
    }
    private void Text(ImDrawListPtr draw, Vector2f position, string text, float size, Color4b color) =>
        draw.AddText(ImGui.GetFont(), size * _scale, position.ToVector2(), color.PackedValue, text);
    private WardrobeItem? Item(Cell cell) => cell.Slot is { } slot ? wardrobe.Equipped(slot) : wardrobe.Inventory[cell.Index];
    private SpellId SpellOf(Cell cell) => cell.SpellSlot is { } slot ? Equipment.Spells[slot] : cell.BookSpell ?? SpellId.None;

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
        if (_tab == Tab.Spells)
        {
            if (DragSource is { } spellSource)
            {
                var name = SpellPresentation.Get(SpellOf(spellSource)).Name;
                if (_hovered is { SpellSlot: { } targetSlot })
                {
                    return Equipment.Spells[targetSlot] != SpellId.None
                        ? $"Swap {name} with {SpellPresentation.Get(Equipment.Spells[targetSlot]).Name} on {controls.SpellBadge(targetSlot)}"
                        : $"Equip {name} on {controls.SpellBadge(targetSlot)}";
                }

                if (spellSource.SpellSlot is not null && SpellbookArea.Contains(CursorPosition.X, CursorPosition.Y))
                    return $"Clear {name} from {controls.SpellBadge(spellSource.SpellSlot.Value)}";
                return $"Dragging {name}";
            }
            if (!_usingGamepad) return $"Selected slot: {controls.SpellBadge(_selectedSpellSlot)}  /  Drag a spell onto a button or double-click to equip.";
            if (OverClose) return "Press A to close equipment.";
            if (_hovered is { SpellSlot: { } slot })
                return $"{controls.SpellBadge(slot)}  /  {SpellPresentation.Get(Equipment.Spells[slot]).Name}";
            if (_hovered is { BookSpell: { } book })
                return $"{SpellPresentation.Get(book).Name}  —  {SpellPresentation.Get(book).Description}";
            return $"Selected slot: {controls.SpellBadge(_selectedSpellSlot)}";
        }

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
        var max = min + new Vector2f(cell.Width, cell.Height) * _scale;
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
            var iconSize = Math.Min(44, cell.Height - 4);
            var pad = new Vector2f((cell.Width - iconSize) / 2f, (cell.Height - iconSize) / 2f) * _scale;
            var alpha = IsDragging && hovered && !dragging ? 80 : 255;
            layer.AddImage(_icons[item.Id].Id, (min + pad + offset).ToVector2(), (max - pad + offset).ToVector2(),
                Vector2.Zero, Vector2.One, new Color4b(255, 255, 255, alpha).PackedValue);
        }
        else if (cell.Slot is not null && !(hovered && IsDragging))
        {
            var empty = cell.Slot is EquipmentSlot.LeftWeapon or EquipmentSlot.RightWeapon ? "Punch" : "Empty";
            Text(draw, min + new Vector2f(10, (cell.Height - 14) / 2) * _scale, empty, 14, Muted);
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
    }

    internal string? HoveredTooltip =>
        IsOpen && _tab == Tab.Gear && !IsDragging && _hovered is { } cell ? Item(cell)?.Name : null;

    internal static ScreenRectangle2D LayoutTooltip(Vector2f cursor, Vector2f boxSize)
    {
        const float margin = 12f, bottomLimit = 630f;
        var x = cursor.X + 18f;
        var y = cursor.Y + 22f;
        if (x + boxSize.X > PanelSize.X - margin)
            x = cursor.X - 10f - boxSize.X;
        if (y + boxSize.Y > bottomLimit)
            y = cursor.Y - 10f - boxSize.Y;
        x = Math.Clamp(x, margin, MathF.Max(margin, PanelSize.X - margin - boxSize.X));
        y = Math.Clamp(y, margin, MathF.Max(margin, bottomLimit - boxSize.Y));
        return new(x, y, x + boxSize.X, y + boxSize.Y);
    }

    private void DrawItemTooltip()
    {
        if (HoveredTooltip is not { } text) return;
        const float fontSize = 16f, padX = 10f, padY = 6f;
        var baseFontSize = ImGui.GetFontSize();
        var textScale = baseFontSize > 0 ? fontSize / baseFontSize : 1f;
        var measured = new Vector2f(ImGui.CalcTextSize(text)) * textScale;
        var box = LayoutTooltip(CursorPosition, new(measured.X + padX * 2f, measured.Y + padY * 2f));
        var min = At(box.Left, box.Top);
        var max = At(box.Right, box.Bottom);
        var draw = ImGui.GetForegroundDrawList();
        var shadowOffset = new Vector2f(2f, 3f) * _scale;
        draw.AddRectFilled((min + shadowOffset).ToVector2(), (max + shadowOffset).ToVector2(), new Color4b(4, 8, 15, 160).PackedValue, 6f * _scale);
        draw.AddRectFilled(min.ToVector2(), max.ToVector2(), new Color4b(14, 20, 30, 245).PackedValue, 6f * _scale);
        draw.AddRect(min.ToVector2(), max.ToVector2(), Gold.PackedValue, 6f * _scale, ImDrawFlags.None, 1.5f * _scale);
        Text(draw, min + new Vector2f(padX, padY) * _scale, text, fontSize, Color4b.White);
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
        var leftShield = wardrobe.Equipped(EquipmentSlot.LeftWeapon)?.Weapon is { } lw && WeaponCatalog.Get(lw.Kind).IsShield
            ? HeldShield.RestOverlay(PersonSkeleton.LeftGrip) : (PoseOverlay?)null;
        var rightShield = wardrobe.Equipped(EquipmentSlot.RightWeapon)?.Weapon is { } rw && WeaponCatalog.Get(rw.Kind).IsShield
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
