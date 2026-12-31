using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.EditorUi;
using App2d.Views.Level;
using ImGuiNET;
using System.Numerics;

namespace App2d.Editor;

/// <summary>The map tile palette, composed from shared editor panels and ImGui image buttons.</summary>
internal static class TileMenu
{
    private static readonly (string Label, TileKind2D Kind)[] TileTypes =
    [
        ("Filled", TileKind2D.Solid), ("Grippable", TileKind2D.Solid | TileKind2D.Grippable),
        ("One-way", TileKind2D.OneWay), ("Spikes", TileKind2D.Spikes), ("Ladder", TileKind2D.Ladder),
        ("Slope up", TileKind2D.SlopeUp), ("Slope down", TileKind2D.SlopeDown)
    ];

    public static void Draw(TileEditor editor, TextureCache2D textures, Func<string, nint> textureId)
    {
        Ui.Section("Paint", () =>
        {
            if (ImGui.RadioButton("Tile", editor.SelectedBrush == TileBrush.Tile))
            {
                editor.SelectBrush(TileBrush.Tile);
            }

            ImGui.SameLine();
            if (ImGui.RadioButton("Back wall", editor.SelectedBrush == TileBrush.BackWall))
            {
                editor.SelectBrush(TileBrush.BackWall);
            }
        });
        Ui.Section("Tileset", () =>
        {
            if (Ui.Combo("Terrain", editor.SelectedTilesetId, editor.TilesetIds) is { } selected)
            {
                editor.SelectTileset(editor.TilesetIds.ToList().IndexOf(selected));
            }
        });
        if (editor.SelectedBrush == TileBrush.Tile)
        {
            DrawTileTypes(editor, textures, textureId);
        }

        Ui.Section("Painting", () =>
        {
            Ui.Button("Undo tiles [Ctrl+Z]", editor.UndoTiles);
            Ui.Help("Left drag paints. Right drag erases the tile or the back wall. Middle drag pans. Scroll zooms.");
            if (editor.TryGetHoveredTile(out var x, out var y))
            {
                ImGui.TextUnformatted($"Tile {x}, {y}");
            }
        });
    }

    private static void DrawTileTypes(TileEditor editor, TextureCache2D textures, Func<string, nint> textureId) =>
        Ui.Section("Tile type", () =>
        {
            if (ImGui.BeginTable("tile-types", 3))
            {
                foreach (var (label, kind) in TileTypes)
                {
                    ImGui.TableNextColumn();
                    ImGui.PushID(label);
                    var selected = editor.SelectedKind == kind;
                    if (selected)
                    {
                        ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetStyle().Colors[(int)ImGuiCol.HeaderActive]);
                    }

                    var size = new Vector2(58, 58) * Ui.Scale;
                    if (kind.IsSlope() ? SlopeButton(kind, size) :
                        ImGui.ImageButton("preview", textureId(PreviewPath(textures, editor.SelectedTilesetId, kind)), size))
                    {
                        editor.SelectKind(kind);
                    }

                    if (selected)
                    {
                        ImGui.PopStyleColor();
                    }

                    if (ImGui.Selectable(label, selected))
                    {
                        editor.SelectKind(kind);
                    }

                    ImGui.PopID();
                }
                ImGui.EndTable();
            }
            if (editor.SelectedKind.IsSlope())
            {
                Ui.Help("Paint across one row. Five matching tiles make one ramp five tiles wide and one tile high.");
            }
        });

    private static bool SlopeButton(TileKind2D kind, Vector2 size)
    {
        var clicked = ImGui.Button("##preview", size + 2 * ImGui.GetStyle().FramePadding);
        var min = ImGui.GetItemRectMin() + ImGui.GetStyle().FramePadding;
        var max = min + size;
        ImGui.GetWindowDrawList().AddTriangleFilled(new(min.X, max.Y), max,
            kind == TileKind2D.SlopeUp ? new(max.X, min.Y) : min, ImGui.GetColorU32(new Vector4(.8f, .54f, .28f, 1f)));
        return clicked;
    }

    private static string PreviewPath(TextureCache2D textures, string tileset, TileKind2D kind)
    {
        var root = Path.Combine("environments", "tilesets", tileset);
        if (kind.IsLadder())
        {
            return LadderAssets.ResolvePath(textures, tileset, isTop: true);
        }

        var path = kind.IsGrippable() ? Path.Combine(root, "grippable.png") :
            kind.IsSpikes() ? Path.Combine(root, "hazards", "spikes", "standalone.png") :
            kind.IsOneWay() ? Path.Combine(root, "one-way", "standalone.png") : Path.Combine(root, "fill.png");
        return File.Exists(Path.Combine(textures.ContentRoot, path)) ? path : Path.Combine(root, kind.IsSpikes() ? "one-way/standalone.png" : "fill.png");
    }
}
