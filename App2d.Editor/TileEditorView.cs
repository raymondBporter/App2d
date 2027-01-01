using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Grids;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Views.Hud;

namespace App2d.Editor;

/// <summary>Draws the tile grid, cursor and editor status while editor mode is active.</summary>
public static class TileEditorView
{
    public static void DrawWorldDebug(Renderer2D renderer, TileEditor editor)
    {
        // The World tab is for looking at the world, and nothing is edited there.
        if (!editor.IsActive || editor.Mode == EditorMode.World)
        {
            return;
        }

        DrawGrid(renderer, editor.VisibleWorldBounds, editor.MapBounds, editor.GridGeometry);

        if (editor.Mode == EditorMode.Things)
        {
            DrawThings(renderer, editor);
            return;
        }

        var hasTile = editor.TryGetHoveredTile(out var tileX, out var tileY);
        if (hasTile)
        {
            var bounds = editor.GridGeometry.GetCellBounds(new Vector2i(tileX, tileY));
            renderer.DrawScreenOverlay(Rectangle2D.Create(bounds.Min, bounds.Max),
                outlineColor: GameUiTheme.EditorSelection, screenOutlineWidth: 2f);
        }
    }

    private static void DrawThings(Renderer2D renderer, TileEditor editor)
    {
        var selectedColor = GameUiTheme.EditorSelection;
        var disabledColor = GameUiTheme.EditorDisabled;
        var view = renderer.View;

        foreach (var thing in editor.PositionThings)
        {
            var descriptor = ThingTypes.Require(thing.TypeKey);
            var markerPosition = new Vector2f(thing.X, thing.Y);
            var isSelected = editor.SelectedThingId == thing.ThingId;
            var color = isSelected ? selectedColor : thing.Enabled ? descriptor.EditorColor : disabledColor;
            if (descriptor.IsObject && editor.TryGetObjectAsset(thing.Asset, out var asset))
            {
                DrawObject(renderer, asset, new(markerPosition, thing.Rotation), color, isSelected);
                continue;
            }

            renderer.DrawScreenCircle(view.WorldToDevice(markerPosition), isSelected ? 11f : 8f, color, isSelected ? 4f : 3f);
        }

        if (editor.TryGetPositionPlacementPreview(out var positionDefinition, out var positionPreview))
        {
            var descriptor = ThingTypes.Require(positionDefinition.TypeKey);
            if (descriptor.IsObject && editor.TryGetObjectAsset(positionDefinition.Asset, out var previewAsset))
            {
                DrawObject(renderer, previewAsset, new(positionPreview), GameUiTheme.EditorPlacementPreview, isSelected: false);
            }
            else
            {
                renderer.DrawScreenCircle(view.WorldToDevice(positionPreview), 11f, descriptor.EditorColor, 3f);
            }
        }
    }

    /// <summary>An object's collider (or drawn shape) outline at its placement, and its path when it moves.</summary>
    private static void DrawObject(Renderer2D renderer, ObjectAsset2D asset, RigidTransform2D placement, Color4b color, bool isSelected)
    {
        var path = ObjectPathPreview.Sample(asset, placement.Translation, rotation: placement.Rotation);
        var initial = path.Length > 0 ? placement with { Translation = path[0] } : placement;
        renderer.DrawScreenOverlay(asset.Outline(), initial.Matrix, outlineColor: color, screenOutlineWidth: isSelected ? 3f : 2f);
        if (path.Length == 0)
        {
            return;
        }

        var view = renderer.View;
        Span<Vector2f> screenPath = path.Length <= 128 ? stackalloc Vector2f[path.Length] : new Vector2f[path.Length];
        for (var i = 0; i < path.Length; i++)
        {
            screenPath[i] = view.WorldToDevice(path[i]);
        }

        renderer.DrawScreenPolyline(screenPath, color, isSelected ? 3f : 2f);
        if (isSelected)
        {
            renderer.DrawScreenCircle(screenPath[0], 9f, color, 3f);
            renderer.DrawScreenCircle(screenPath[^1], 9f, color, 3f);
        }
    }

    /// <summary>
    /// Draws grid lines over the tiles currently on screen, projecting world grid lines into screen space
    /// so the grid tracks pan and zoom with crisp 1px lines. Bounded to the visible region rather
    /// than the whole map and clamped to the map bounds so nothing is drawn outside the paintable area.
    /// </summary>
    private static void DrawGrid(Renderer2D renderer, Rect2f visible, Rect2f mapBounds, GridGeometry2D grid)
    {
        if (!visible.TryIntersect(mapBounds, out var clipped) ||
            !clipped.TryGetPositiveSize(out _))
        {
            return;
        }

        var view = renderer.View;
        var cells = grid.GetCellRange(clipped);
        for (var x = cells.Minimum.X; x <= cells.Maximum.X; x++)
        {
            var worldX = grid.GetCellBounds(new Vector2i(x, 0)).Left;
            renderer.DrawScreenSegment(
                view.WorldToDevice(new(worldX, clipped.Bottom)),
                view.WorldToDevice(new(worldX, clipped.Top)),
                GameUiTheme.EditorGrid, 1f);
        }

        for (var y = cells.Minimum.Y; y <= cells.Maximum.Y; y++)
        {
            var worldY = grid.GetCellBounds(new Vector2i(0, y)).Bottom;
            renderer.DrawScreenSegment(
                view.WorldToDevice(new(clipped.Left, worldY)),
                view.WorldToDevice(new(clipped.Right, worldY)),
                GameUiTheme.EditorGrid, 1f);
        }
    }

}
