using App2d.Core.Input;
using App2d.Core.Objects;
using App2d.Core.Rendering;

namespace App2d.Tests.Game.Editor;

public sealed class ObjectEditorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "app2d-object-editor-" + Guid.NewGuid().ToString("N"));

    public ObjectEditorTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "objects"));
        File.Copy(TestAssetPath.Lift, Path.Combine(_root, "objects", "lift.json"));
        using var database = LevelDatabase.Open(Path.Combine(_root, "map.db"));
        database.Save(new(16, 16, 32, 4, new(0, 0)), 0);
    }

    [Fact]
    public void BlankMapOffersEveryEnemyInTheBestiaryAndEverythingElseInThings()
    {
        using var editor = CreateEditor(out _, out _, out _);
        var palette = editor.InspectorView;
        Assert.Equal(Roster.Enemies.OrderBy(enemy => enemy.Name, StringComparer.OrdinalIgnoreCase),
            palette.Choices(enemies: true).Select(item => item.Type.Enemy));
        Assert.Equal(ThingTypes.All.Where(type => type.Enemy is null).OrderBy(type => type.DisplayName, StringComparer.OrdinalIgnoreCase),
            palette.Choices(enemies: false).Select(item => item.Type));
        Assert.Same(Roster.GiantRat, Assert.Single(palette.Choices(true, "GIANT RAT")).Type.Enemy);
        Assert.Same(Roster.GiantSnake, Assert.Single(palette.Choices(true, "giant-snake")).Type.Enemy);
        Assert.Same(Roster.Wolf, Assert.Single(palette.Choices(true, "Grey wolf")).Type.Enemy);
        Assert.Empty(editor.ThingDefinitions);
    }

    [Theory]
    [InlineData("giant-rat")]
    [InlineData("giant-snake")]
    [InlineData("ice-serpent")]
    [InlineData("giant-spider")]
    [InlineData("alligator")]
    [InlineData("black-bear")]
    [InlineData("grizzly-bear")]
    [InlineData("polar-bear")]
    [InlineData("dire-wolf")]
    [InlineData("timber-wolf")]
    [InlineData("white-wolf")]
    [InlineData("orc-knight")]
    [InlineData("orc-magi")]
    [InlineData("zombie")]
    [InlineData("diseased-corpse")]
    [InlineData("mutant")]
    [InlineData("lich")]
    [InlineData("skeleton-magi")]
    [InlineData("ghost")]
    [InlineData("fire-dragon")]
    [InlineData("ice-dragon")]
    [InlineData("bone-dragon")]
    [InlineData("drake")]
    [InlineData("lizardman")]
    [InlineData("ogre")]
    [InlineData("ice-ogre")]
    [InlineData("ice-troll")]
    [InlineData("demon")]
    public void BestiaryPlacesAnEnemyOnABlankMapAndReusesItsDefinition(string key)
    {
        using var editor = CreateEditor(out var map, out var input, out _);
        var palette = editor.InspectorView;
        for (var i = 0; i < 2; i++)
        {
            palette.Select(Assert.Single(palette.Choices(true, key), item => item.Type.TypeKey == key));
            Assert.Equal(i, editor.ThingDefinitions.Count);
            palette.Place();
            Assert.True(editor.TryGetPositionPlacementPreview(out var preview, out _));
            Assert.Equal(key, preview.TypeKey);
            input.Mouse.SetClientPosition(new(400 + i * 64, 300));
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            input.SetMouseButton(MouseButtons.Left, false);
            input.EndFrame();
        }
        using var database = LevelDatabase.OpenRead(map.DatabasePath);
        var definition = Assert.Single(database.LoadThingDefinitions());
        var placed = database.LoadPositionThings();
        Assert.Equal(2, placed.Count);
        Assert.All(placed, thing =>
        {
            Assert.Equal(definition.DefinitionId, thing.DefinitionId);
            Assert.Equal(key, ThingTypes.ToRuntime(thing).Enemy?.Key);
        });
        editor.UndoThingEdit();
        Assert.Single(editor.PositionThings);
    }

    [Fact]
    public void SwitchingFromACustomEnemyToThingsCancelsTheOldPlacement()
    {
        using var editor = CreateEditor(out _, out var input, out _);
        var palette = editor.InspectorView;
        editor.ApplyPositionDefinition(null, Roster.GiantRat.Key, new() { Name = "Sewer rat" });
        editor.ApplyPositionDefinition(null, Roster.GiantRat.Key, new() { Name = "Whiskers" });
        Assert.Equal(2, palette.Choices(true, "giant rat").Count());
        palette.Select(Assert.Single(palette.Choices(true, "sewer")));
        palette.Place();
        Assert.Equal("Sewer rat", editor.SelectedDefinition?.Name);
        editor.IsPointerOverUi = true;
        input.SetMouseButton(MouseButtons.Left, true);
        editor.Update(input);
        Assert.Empty(editor.PositionThings);
        palette.Select(Assert.Single(palette.Choices(false, "save-point")));
        Assert.False(editor.IsPlacingThing);
        palette.Place();
        Assert.Equal(ThingTypes.SavePoint.TypeKey, editor.SelectedDefinition?.TypeKey);
    }

    [Fact]
    public void ObjectDefinitionPlacesDragsUndoesAndNotifiesTheRuntime()
    {
        var map = WorldFile.LoadMap(Path.Combine(_root, "map.db"), "map", "Map", "zone", 3, worldRoot: _root);
        var camera = new Camera2D { Position = new(128, 128) };
        using var editor = new TileEditor(map.TileMap, () => LevelDatabase.Open(map.DatabasePath), camera);
        editor.ConfigureMaps([map], _root);
        var notified = new List<IReadOnlyList<ObjectPlacement2D>>();
        editor.PlacementsChanged += (objects, _) => notified.Add(objects);
        var input = new InputState();
        input.Mouse.SetClientPosition(new(400, 300));
        input.SetKey(Keys.F1, true);
        editor.Update(input);
        input.EndFrame();
        input.SetKey(Keys.F1, false);
        editor.SelectMode(EditorMode.Things);
        Assert.Equal(["objects/lift.json"], editor.ObjectAssets.Paths);
        // Entering the editor already reloads things and notifies the runtime; count from there.
        var baseline = notified.Count;

        editor.ApplyPositionDefinition(null, ThingTypes.Object.TypeKey, new() { Name = "Lift" }, "objects/lift.json");
        var definition = Assert.Single(editor.ThingDefinitions);
        Assert.Equal("objects/lift.json", definition.Asset);
        Assert.Equal(baseline + 1, notified.Count);

        editor.BeginThingPlacement();
        input.SetMouseButton(MouseButtons.Left, true);
        editor.Update(input);
        input.SetMouseButton(MouseButtons.Left, false);
        input.EndFrame();
        var placed = Assert.Single(editor.ObjectPlacements);
        var placedAt = editor.GridGeometry.SnapToNearestCorner(camera.DeviceToWorld(new(400, 300)));
        Assert.Equal(map.WorldThingId(1).ToString(), placed.Id);
        Assert.Equal(placedAt, placed.Position);
        Assert.Same(editor.ObjectAssets.Load("objects/lift.json"), placed.Asset);
        Assert.Equal(baseline + 2, notified.Count);

        // Press on the lift, drag it, release: the move is persisted and undoable.
        input.SetMouseButton(MouseButtons.Left, true);
        editor.Update(input);
        input.EndFrame();
        input.Mouse.SetClientPosition(new(432, 300));
        editor.Update(input);
        input.EndFrame();
        input.SetMouseButton(MouseButtons.Left, false);
        editor.Update(input);
        input.EndFrame();
        var movedTo = editor.GridGeometry.SnapToNearestCorner(camera.DeviceToWorld(new(432, 300)));
        Assert.NotEqual(placedAt, movedTo);
        Assert.Equal(movedTo, Assert.Single(editor.ObjectPlacements).Position);
        Assert.Equal(baseline + 3, notified.Count);
        using (var database = LevelDatabase.OpenRead(map.DatabasePath))
        {
            var stored = Assert.Single(database.LoadPositionThings());
            Assert.Equal(movedTo, new Vector2f(stored.X, stored.Y));
        }

        editor.UndoThingEdit();
        Assert.Equal(placedAt, Assert.Single(editor.ObjectPlacements).Position);
        editor.UndoThingEdit();
        Assert.Empty(editor.ObjectPlacements);
        Assert.Equal(baseline + 5, notified.Count);
        Assert.Empty(notified[^1]);
    }

    [Fact]
    public void RotatingALiftChangesItsPickAreaAndKeepsTheGrabPointWhenDragging()
    {
        var camera = new Camera2D { Position = new(128, 128) };
        using var editor = CreateEditor(out var map, out var input, out var changes, camera);
        editor.ApplyPositionDefinition(null, ThingTypes.Object.TypeKey, new() { Name = "Lift" }, "objects/lift.json");
        editor.BeginThingPlacement();
        var origin = new Vector2f(128, 128);
        Pointer(origin, true);
        Pointer(origin, false);
        var thing = Assert.Single(editor.PositionThings);
        var draft = Assert.IsType<PlacedObjectProperties>(PlacedThingProperties.From(thing));
        draft.RotationDegrees = 90;
        editor.ApplyPositionThing(thing.ThingId, draft);
        Assert.Equal(MathF.PI / 2, Assert.Single(changes[^1]).Rotation, .00001f);

        // The outer end of the thin lift now lies above its origin.
        var horizontal = origin + new Vector2f(32, 0);
        var vertical = origin + new Vector2f(0, 32);
        Pointer(horizontal, true);
        Assert.Null(editor.SelectedThingId);
        Pointer(horizontal, false);
        Pointer(vertical, true);
        Assert.Equal(thing.ThingId, editor.SelectedThingId);
        var selected = Assert.IsType<PlacedThing>(editor.SelectedPositionThing);
        Assert.Equal(origin, new Vector2f(selected.X, selected.Y));
        Pointer(vertical + new Vector2f(32, 0), true);
        Pointer(vertical + new Vector2f(32, 0), false);
        using (var database = LevelDatabase.OpenRead(map.DatabasePath))
        {
            var moved = Assert.Single(database.LoadPositionThings());
            Assert.Equal(horizontal, new Vector2f(moved.X, moved.Y));
            Assert.Equal(MathF.PI / 2, moved.Rotation, .00001f);
        }

        editor.UndoThingEdit();
        Assert.Equal(origin, Assert.Single(editor.ObjectPlacements).Position);
        Assert.Equal(MathF.PI / 2, Assert.Single(editor.ObjectPlacements).Rotation, .00001f);
        editor.UndoThingEdit();
        Assert.Equal(0f, Assert.Single(editor.ObjectPlacements).Rotation);

        void Pointer(Vector2f world, bool pressed)
        {
            input.Mouse.SetClientPosition(camera.WorldToDevice(world));
            input.SetMouseButton(MouseButtons.Left, pressed);
            editor.Update(input);
            input.EndFrame();
        }
    }

    [Fact]
    public void ADisabledObjectThingStaysInTheEditorButLeavesTheRuntime()
    {
        using var editor = CreateEditor(out _, out var input, out var notified);
        editor.ApplyPositionDefinition(null, ThingTypes.Object.TypeKey, new() { Name = "Lift" }, "objects/lift.json");
        editor.BeginThingPlacement();
        input.SetMouseButton(MouseButtons.Left, true);
        editor.Update(input);
        input.SetMouseButton(MouseButtons.Left, false);
        input.EndFrame();
        var placed = Assert.Single(editor.PositionThings);
        Assert.Single(editor.ObjectPlacements);

        editor.ApplyPositionThing(placed.ThingId, new() { Name = "parked", Enabled = false, PositionX = placed.X, PositionY = placed.Y });
        Assert.False(Assert.Single(editor.PositionThings).Enabled);
        Assert.Empty(editor.ObjectPlacements);
        Assert.Empty(notified[^1]);

        editor.ApplyPositionThing(placed.ThingId, new() { Name = "parked", Enabled = true, PositionX = placed.X, PositionY = placed.Y });
        Assert.Single(editor.ObjectPlacements);
        Assert.Single(notified[^1]);
    }

    [Fact]
    public void ADefinitionWhoseAssetDoesNotLoadIsRefusedBeforeAnythingIsWritten()
    {
        File.WriteAllText(Path.Combine(_root, "objects", "broken.json"), "{ \"format\": \"app2d-object\", \"id\": \"broken\" }");
        using var editor = CreateEditor(out var map, out _, out _);
        var error = Assert.Throws<InvalidOperationException>(() =>
            editor.ApplyPositionDefinition(null, ThingTypes.Object.TypeKey, new() { Name = "Broken" }, "objects/broken.json"));
        Assert.Contains("objects/broken.json", error.Message);
        Assert.Empty(editor.ThingDefinitions);
        using var database = LevelDatabase.OpenRead(map.DatabasePath);
        Assert.Empty(database.LoadThingDefinitions());
    }

    [Fact]
    public void UndoingANonObjectEditLeavesTheRuntimeAlone()
    {
        using var editor = CreateEditor(out _, out var input, out var notified);
        editor.ApplyPositionDefinition(null, ThingTypes.SavePoint.TypeKey, new() { Name = "Checkpoint" });
        editor.BeginThingPlacement();
        input.SetMouseButton(MouseButtons.Left, true);
        editor.Update(input);
        input.SetMouseButton(MouseButtons.Left, false);
        input.EndFrame();
        Assert.Single(editor.PositionThings);
        var baseline = notified.Count;

        editor.UndoThingEdit();
        Assert.Empty(editor.PositionThings);
        Assert.Equal(baseline, notified.Count);
    }

    /// <summary>An editor on the fixture map, already in Things mode with its database open, and the runtime notifications it raises.</summary>
    private TileEditor CreateEditor(out MapData map, out InputState input, out List<IReadOnlyList<ObjectPlacement2D>> notified, Camera2D? camera = null)
    {
        map = WorldFile.LoadMap(Path.Combine(_root, "map.db"), "map", "Map", "zone", 3, worldRoot: _root);
        var loaded = map;
        var editor = new TileEditor(map.TileMap, () => LevelDatabase.Open(loaded.DatabasePath), camera ?? new Camera2D { Position = new(128, 128) });
        editor.ConfigureMaps([map], _root);
        var changes = new List<IReadOnlyList<ObjectPlacement2D>>();
        editor.PlacementsChanged += (objects, _) => changes.Add(objects);
        notified = changes;
        input = new InputState();
        input.Mouse.SetClientPosition(new(400, 300));
        input.SetKey(Keys.F1, true);
        editor.Update(input);
        input.EndFrame();
        input.SetKey(Keys.F1, false);
        editor.SelectMode(EditorMode.Things);
        return editor;
    }

    public void Dispose() => SmokeLevel.Delete(_root);
}
