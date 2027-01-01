using App2d.Core;
using App2d.Core.Input;
using App2d.Core.Validation;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Hud;
using App2d.WorldGeneration;

namespace App2d;

/// <summary>How the campaign game is started.</summary>
public sealed record GameOptions : SideScrollerHostOptions
{
    /// <summary>A level to play instead of the opened world, without saving progress: a folder name or the path of a <c>world.json</c>.</summary>
    public string? Level { get; init; }
    /// <summary>Where the opened world and the worlds that are kept are. Tests have a folder of their own, because the game's belongs to whoever plays it.</summary>
    public string LevelsFolder { get; init; } = LevelFiles.Root;
}

/// <summary>
/// The campaign game: one open world, or a single level on its own, with checkpoint saving, the in-game map editor, and
/// world generation tools.
/// </summary>
public sealed class SideScrollerGame : SideScrollerHost
{
    private readonly string _levelsFolder;
    /// <summary>What is played, as <see cref="LevelFiles.Load(string, string)"/> takes it.</summary>
    private string _level;
    /// <summary>Whether progress in what is played is saved. It is in the opened world, but not in a single level that is played instead.</summary>
    private bool _savesProgress;
    /// <summary>The write of the last save. The disk may take longer than a frame, so the game goes on meanwhile.</summary>
    private Task<bool>? _saving;
    private Vector2f _savedAt;
    private TileEditor _editor = null!;
    private MapPicker _mapPicker = null!;
    private WorldTools _worldTools = null!;
    private float _worldDesaturation;

    public SideScrollerGame(GameOptions options)
        : base(options)
    {
        _levelsFolder = options.LevelsFolder;
        _worldTools = new(LevelFiles.GeneratedWorlds, _levelsFolder, LevelFiles.HeroTraversal(), OpenWorld);
        _editorToolUi = new(Textures, DebugPanel, Controls, new(_worldTools, TravelTo));
        UseToolUi(_editorToolUi);

        _level = options.Level ?? LevelFiles.OpenedWorld(_levelsFolder);
        _savesProgress = options.Level is null;
        RestartCurrentLevel(LoadProgress());
    }

    private readonly ToolUi _editorToolUi;

    public TileEditor Editor => _editor;
    public WorldTools WorldTools => _worldTools;
    /// <summary>Whether progress is still being written.</summary>
    public bool IsSaving => _saving is { IsCompleted: false };

    protected override bool SavesProgress => _savesProgress;
    protected override bool GhostDeath => true;
    protected override float WorldDesaturation => _editor.IsActive ? 0f : _worldDesaturation;
    protected override bool IsEditorActive => _editor.IsActive;
    protected override bool IsMapPickerOpen => _mapPicker.IsOpen;
    protected override bool ShowZonePanel => true;
    protected override string? BusyReasonForRestart() => _worldTools.Busy;

    /// <summary>The progress saved in what is played, or null. A save of another world says nothing about this one. It stays in its file until the player saves again.</summary>
    private SavedProgress? LoadProgress() => _savesProgress && SaveStore.TryLoad() is { SavePointId: > 0 } save && save.Level == _level ? new(save.SavePointId, save.HitPoints) : null;

    protected override void RestartCurrentLevel(SavedProgress? progress)
    {
        _editor?.Dispose();
        var level = LevelFiles.Load(_level, _levelsFolder);
        LoadAndStart(level, LevelFiles.IsOpenedWorld(level.Root, _levelsFolder), progress);
    }

    /// <summary>
    /// Plays a world that the World tab opened, made, changed or kept: with the player near a place, or as at a start of the game,
    /// which goes on from the save if there is one. The editor stays as it was left, because the next click is often on the same
    /// button. Only the opened world saves progress.
    /// </summary>
    public void OpenWorld(LevelData level, bool isOpenedWorld, Vector2f? standAt)
    {
        if (level.Root != Session.Asset.Root)
        {
            _savesProgress = isOpenedWorld;
            _level = isOpenedWorld ? Path.GetFileName(level.Root) : Path.Combine(level.Root, WorldFolder.ManifestFile);
        }

        var (editor, focusFromPlayer, zoom) = (_editor, _editor.CameraFocus - Session.PlayerState.Position, Camera.Zoom);
        PlaySession(level, isOpenedWorld, standAt is null ? LoadProgress() : null);
        Screen = LevelScreen.Playing;
        // Whoever goes on from a save point stands there already, and traveling would forget which one it was.
        if (!HasCheckpoint)
        {
            StandNear(standAt ?? Session.PlayerState.Position);
        }

        if (editor.IsActive)
        {
            _editor.TakeOverFrom(editor, standAt is null ? null : (Session.PlayerState.Position + focusFromPlayer, zoom));
        }
    }

    /// <summary>Puts the player on the floor nearest to a place, and shows it in the part of the screen beside the editor's panel.</summary>
    private void TravelTo(Vector2f wanted)
    {
        StandNear(wanted);
        // The session has framed the player as in play, in the middle of the screen.
        _editor.LookAt(Camera.Position + new Vector2f(Camera.PixelsToWorldUnits(_editorToolUi.SidebarWidth / 2f), 0f));
    }

    private void StandNear(Vector2f wanted) => Session.Travel(StandingPlace.Nearest(Session.Asset.TileMap, Session.Asset.GiantTrees, Session.World.Setup.Traversal, wanted));

    protected override void OnBeforeReplaceSession()
    {
        FinishSaving();
        _editor?.Dispose();
    }

    protected override void OnSessionCreated(LevelSession session, LevelData level, bool isOpenedWorld)
    {
        session.Equipment.EquipSpell(SpellId.Telekinesis, 3);
        // Only editor mode opens a writable database handle.
        _editor = new(level.Maps[0].TileMap, () => LevelDatabase.Open(level.Maps[0].DatabasePath), Camera);
        _editor.ConfigureMaps(level.Maps, level.Root);
        _editor.PlacementsChanged += (objects, trees) =>
        {
            var map = level.Maps[_editor.SelectedMapIndex];
            map.Objects = objects;
            map.GiantTrees = trees;
            session.World.Level.ReloadObjects(level.Objects);
            session.World.Level.ReloadGiantTrees(level.GiantTrees);
        };
        _mapPicker = new(level.Maps);
        _editorToolUi.Show(_editor, session.Wardrobe);
        _worldTools.Show(level, isOpenedWorld, () => session.PlayerState.Position);
        _worldDesaturation = session.PlayerState.IsGhost ? 1f : 0f;
    }

    public override void AdvancePresentation(FrameTime time)
    {
        base.AdvancePresentation(time);
        var target = Session.PlayerState.IsGhost ? 1f : 0f;
        if (_worldDesaturation < target)
        {
            _worldDesaturation = MathF.Min(target, _worldDesaturation + time.DeltaSeconds * 2.5f);
        }
        else if (_worldDesaturation > target)
        {
            _worldDesaturation = MathF.Max(target, _worldDesaturation - time.DeltaSeconds * 3.5f);
        }
    }

    protected override void OnBeforeUpdate(FrameTime time, InputState input)
    {
        if (_saving is { IsCompleted: true })
        {
            FinishSaving();
        }

        _worldTools.Update();
        _editor.IsLocked = _worldTools.Busy is not null;
    }

    protected override bool OnUpdateWhilePlaying(InputState input, FrameTime time)
    {
        if (!_editor.IsActive && UpdateMapPicker(input))
        {
            return true;
        }

        UpdateEditor(input);
        Session.Paused = _editor.IsActive;
        if (_editor.IsActive)
        {
            Session.SyncWithEditor(_editor.CameraFocus);
            return true;
        }

        return false;
    }

    protected override void OnAfterSessionStep(LevelSession session)
    {
        var events = session.World.Events;
        for (var i = 0; i < events.Count; i++)
        {
            if (_savesProgress && events[i] is CheckpointActivated checkpoint)
            {
                StartSaving(new(_level, checkpoint.CheckpointId, checkpoint.HitPoints), checkpoint.Position);
            }
        }
    }

    protected override void OnRenderWorldDebug(Renderer2D renderer) => TileEditorView.DrawWorldDebug(renderer, _editor);

    protected override void OnDrawUiOverPlaying(Renderer2D renderer)
    {
        if (Session.Asset.Maps.Count > 1)
        {
            _mapPicker.Draw(renderer);
        }
    }

    private void StartSaving(PlayerSave save, Vector2f position)
    {
        // One after the other, so that the last one stays.
        FinishSaving();
        _savedAt = position;
        _saving = Task.Run(() => SaveStore.TrySave(save));
    }

    /// <summary>Shows how the last save went, and waits for it if it is still being written.</summary>
    private void FinishSaving()
    {
        if (_saving is { } saving)
        {
            _saving = null;
            Session.ShowSaveResult(saving.GetAwaiter().GetResult(), _savedAt);
        }
    }

    /// <summary>F2 lists a level's maps and jumps the player to the one chosen. True while the list is open.</summary>
    private bool UpdateMapPicker(InputState input)
    {
        if (Session.Asset.Maps.Count < 2)
        {
            return false;
        }

        var wasOpen = _mapPicker.IsOpen;
        if (_mapPicker.Update(input) is { } destination)
        {
            var traversal = Session.World.Setup.Traversal;
            Session.World.Travel(Session.Asset.Maps[destination].Arrival(traversal.PlayerColliderSize.Y, traversal.GroundProbeDistance));
        }

        if (wasOpen != _mapPicker.IsOpen)
        {
            input.CancelButtons();
        }

        if (_mapPicker.IsOpen)
        {
            Session.Paused = true;
        }

        return _mapPicker.IsOpen;
    }

    private void UpdateEditor(InputState input)
    {
        var wasEditing = _editor.IsActive;
        _editor.Update(input);
        if (wasEditing == _editor.IsActive)
        {
            return;
        }

        input.CancelButtons();
        if (_editor.IsActive)
        {
            // Open the editor on the map the player is standing in.
            var position = Session.PlayerState.Position;
            var maps = Session.Asset.Maps;
            for (var index = 0; index < maps.Count; index++)
            {
                var bounds = maps[index].TileMap.WorldBounds;
                if (NumericValidation.IsInRange(position, bounds.Min, bounds.Max, RangeBounds.ClosedOpen))
                {
                    if (index != _editor.SelectedMapIndex)
                    {
                        _editor.CycleMap(index - _editor.SelectedMapIndex);
                    }

                    break;
                }
            }
        }
    }

    protected override void OnDisposing()
    {
        _worldTools.Dispose();
        _editor?.Dispose();
    }
}
