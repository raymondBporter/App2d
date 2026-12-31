using App2d.EditorUi;
using ImGuiNET;

namespace App2d.Editor;

/// <summary>Thing inspector view and draft state. Persistence and undo remain in TileEditor.</summary>
public sealed class ThingInspector(TileEditor editor)
{
    private readonly TileEditor _editor = editor;
    private readonly PropertyInspector _inspector = new();
    private object? _properties;
    private string _selection = "Choose an enemy or thing to place.";
    private string _search = "";
    private long? _editingDefinitionId, _editingThingId;
    private string? _editingTypeKey, _error, _assetPath;
    private bool _isNewDefinition;

    public void Draw()
    {
        var deleteRequested = false;
        Ui.Section("Definitions", () =>
        {
            DrawPalette("Bestiary", enemies: true);
            DrawPalette("Things", enemies: false);
            if (_editingThingId is null && _editingTypeKey == ThingTypes.Object.TypeKey &&
                Ui.Combo("Asset", _assetPath ?? "Choose an asset", _editor.ObjectAssetPaths) is { } chosen)
            {
                _assetPath = chosen;
                if (_properties is ThingDefinitionProperties draft && (string.IsNullOrWhiteSpace(draft.Name) || draft.Name == ThingTypes.Object.DisplayName))
                {
                    draft.Name = Path.GetFileNameWithoutExtension(chosen);
                }
            }
            Ui.Row(
                () => Ui.Button("New definition", () => BeginNewDefinition(_editingTypeKey ?? ThingTypes.Object.TypeKey)),
                () => Ui.Button("Delete definition", DeleteDefinition, !_isNewDefinition && _editor.SelectedDefinitionId is not null));
        });
        Ui.Section("Placement", () => Ui.Row(
            () => Ui.Button(_editor.IsPlacingThing ? "Placing…" : "Place", Place, _isNewDefinition || _editor.SelectedDefinitionId is not null),
            () => Ui.Button("Delete thing", () => deleteRequested = true, !_isNewDefinition && _editor.HasSelectedThing),
            () => Ui.Button("Undo", _editor.UndoThingEdit, _editor.CanUndoThingEdit)));
        Ui.Help(_selection);
        Ui.Panel("properties", () => _inspector.Draw(_properties),
            size: new(0, MathF.Max(70 * Ui.Scale, ImGui.GetContentRegionAvail().Y - ImGui.GetFrameHeightWithSpacing() - 28 * Ui.Scale)));
        Ui.Row(
            () => Ui.Button("Apply", Apply, _properties is not null),
            () => Ui.Button("Cancel", CancelEdit, _properties is not null));
        if (_error is { } error)
        {
            Ui.Problem(error);
        }

        if (deleteRequested)
        {
            ImGui.OpenPopup("delete-thing");
        }

        if (ImGui.BeginPopupModal("delete-thing", ImGuiWindowFlags.AlwaysAutoResize))
        {
            Ui.Help($"Delete {_editor.SelectedPositionThing?.Name ?? "this thing"}?");
            Ui.Row(
                () => Ui.Button("Delete", () =>
                {
                    _editor.DeleteSelectedThing();
                    ImGui.CloseCurrentPopup();
                }),
                () => Ui.Button("Keep", ImGui.CloseCurrentPopup));
            ImGui.EndPopup();
        }
    }

    internal readonly record struct Choice(ThingType Type, ThingDefinition? Definition)
    {
        public string Label => Definition is { } saved && saved.Name != Type.DisplayName
            ? $"{Type.DisplayName} — {saved.Name}" : Type.DisplayName;
    }

    // A map only stores definitions it has used. Offer every catalog type even on a blank map,
    // retaining each custom definition when a type has more than one.
    internal IEnumerable<Choice> Choices(bool enemies, string search = "")
    {
        var saved = _editor.ThingDefinitions.ToLookup(d => d.TypeKey);
        foreach (var type in ThingTypes.All.OrderBy(t => t.DisplayName, StringComparer.OrdinalIgnoreCase))
        {
            if ((type.Enemy is not null) != enemies) continue;
            foreach (var definition in saved[type.TypeKey].DefaultIfEmpty())
            {
                var choice = new Choice(type, definition);
                if (choice.Label.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    type.TypeKey.Contains(search, StringComparison.OrdinalIgnoreCase))
                    yield return choice;
            }
        }
    }

    private void DrawPalette(string label, bool enemies)
    {
        var type = _editingTypeKey is null ? null : ThingTypes.Require(_editingTypeKey);
        var preview = type is not null && (type.Enemy is not null) == enemies
            ? new Choice(type, _isNewDefinition ? null : _editor.SelectedDefinition).Label
            : enemies ? "Choose an enemy" : "Choose a thing";
        ImGui.TextUnformatted(label);
        ImGui.SetNextItemWidth(-1);
        if (!ImGui.BeginCombo("##" + label, preview, ImGuiComboFlags.HeightLarge)) return;

        if (ImGui.IsWindowAppearing())
        {
            _search = "";
            if (enemies) ImGui.SetKeyboardFocusHere();
        }
        if (enemies)
        {
            ImGui.SetNextItemWidth(-1);
            ImGui.InputTextWithHint("##search", "Search enemies", ref _search, 80);
        }
        var found = false;
        foreach (var choice in Choices(enemies, enemies ? _search.Trim() : ""))
        {
            found = true;
            var selected = _isNewDefinition ? choice.Type == type && choice.Definition is null
                : choice.Definition is not null && choice.Definition.DefinitionId == _editor.SelectedDefinitionId;
            if (ImGui.Selectable($"{choice.Label}##{choice.Type.TypeKey}/{choice.Definition?.DefinitionId}", selected))
                Select(choice);
        }
        if (!found) Ui.Help("No matching enemies.");
        ImGui.EndCombo();
    }

    internal void Select(Choice choice)
    {
        _error = null;
        if (choice.Definition is { } definition)
        {
            _editor.SelectDefinition(definition.DefinitionId);
            ShowDefinitionCore(definition);
        }
        else
        {
            BeginNewDefinition(choice.Type.TypeKey);
        }
    }

    internal void Place()
    {
        if (_isNewDefinition) Apply();
        if (!_isNewDefinition && _editor.SelectedDefinitionId is not null)
            _editor.BeginThingPlacement();
    }

    public void RefreshFromEditor()
    {
        if (_editor.SelectedPositionThing is { } position)
        {
            ShowPositionThingCore(position);
        }
        else if (!_isNewDefinition && _editor.SelectedDefinition is { } definition)
        {
            ShowDefinitionCore(definition);
        }
        else if (!_isNewDefinition)
        {
            ClearProperties();
        }
    }
    public void ShowPositionThing(PlacedThing thing) => ShowPositionThingCore(thing);

    private void BeginNewDefinition(string typeKey)
    {
        var descriptor = ThingTypes.Require(typeKey);
        _editor.CancelThingPlacement();
        _error = null;
        _isNewDefinition = true;
        _editingDefinitionId = null;
        _editingThingId = null;
        _editingTypeKey = typeKey;
        _assetPath = null;
        _selection = $"New {descriptor.DisplayName} definition";
        _properties = new ThingDefinitionProperties { Name = descriptor.DisplayName };
    }

    private void ShowDefinitionCore(ThingDefinition definition)
    {
        _isNewDefinition = false;
        _editingDefinitionId = definition.DefinitionId;
        _editingThingId = null;
        _editingTypeKey = definition.TypeKey;
        _ = ThingTypes.Require(definition.TypeKey);
        _selection = $"Definition: {definition.Name}";
        _assetPath = definition.Asset;
        _properties = ThingDefinitionProperties.From(definition);
    }

    private void ShowPositionThingCore(PlacedThing thing)
    {
        _isNewDefinition = false;
        _editingDefinitionId = null;
        _editingThingId = thing.ThingId;
        _editingTypeKey = thing.TypeKey;
        _selection = $"Thing {thing.ThingId}: {thing.Name ?? thing.DefinitionName}";
        _properties = PlacedThingProperties.From(thing);
    }

    private void Apply()
    {
        if (!_inspector.Commit(_properties))
        {
            return;
        }

        try
        {
            switch (_properties)
            {
                case ThingDefinitionProperties definition when _editingTypeKey is { } type:
                    if (type == ThingTypes.Object.TypeKey && _assetPath is null)
                    {
                        _error = "Choose an asset file.";
                        return;
                    }
                    _editor.ApplyPositionDefinition(_isNewDefinition ? null : _editingDefinitionId, type, definition, _assetPath);
                    break;
                case PlacedThingProperties thing when _editingThingId is { } id:
                    _editor.ApplyPositionThing(id, thing);
                    break;
            }
            _isNewDefinition = false;
            _error = null;
            RefreshFromEditor();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            _error = exception.Message;
        }
    }
    private void CancelEdit()
    {
        _isNewDefinition = false;
        _error = null;
        RefreshFromEditor();
    }
    private void DeleteDefinition()
    {
        if (_editor.SelectedDefinitionId is not { } id)
        {
            return;
        }

        try
        {
            _editor.DeleteDefinition(id);
            _error = null;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _error = "This definition is still used by a placed thing.";
        }
    }
    private void ClearProperties()
    {
        _editingDefinitionId = null;
        _editingThingId = null;
        _editingTypeKey = null;
        _selection = "Choose an enemy or thing to place.";
        _properties = null;
    }
}
