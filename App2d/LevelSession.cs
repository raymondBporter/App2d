using App2d.Simulation.Crossing;
using App2d.Core.Audio;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Equipment;
using App2d.Simulation.Wilds;
using App2d.Simulation.Player;
using App2d.Views.Audio;
using App2d.Views.Combat;
using App2d.Views.Effects;
using App2d.Views.Hero;
using App2d.Views.Hud;
using App2d.Views.Level;

namespace App2d;

/// <summary>
/// One level in play: its <see cref="World"/> and everything that draws it and plays its sounds. <see cref="Step"/> advances
/// the world a tick and shows what happened; <see cref="Advance"/> moves the animations on by a drawn frame. Disposing it
/// removes everything it put in the scene, so another level can take its place.
/// </summary>
internal sealed class LevelSession : IDisposable
{
    private const float SaveFeedbackSeconds = 1.1f;
    /// <summary>How long the player needs to stand where it is put, and to be seen there: it blinks when it comes back.</summary>
    private const int TravelTicks = 6;
    private readonly GameControls _controls;
    private readonly PlayerInput _input;
    private readonly CrossingPlayerInput? _crossingInput;
    private readonly TerrainSource _terrain;
    private readonly SoundEffectBank2D<SoundEffect> _sounds;
    private readonly SpatialSoundEffectSink2D<SoundEffect> _worldSounds;
    private readonly FollowCamera _camera;
    private readonly LevelView _level;
    private readonly FrontierView? _frontier;
    private readonly CrossingView? _road;
    internal CrossingSession? Crossing { get; }
    private readonly HeroView _hero;
    private readonly BowView _weapons;
    private readonly ShotViews _shots;
    private readonly SpellView _spells;
    private readonly List<StatusState> _activeStatuses = [];
    private readonly StatusEffectsView _statusEffects;
    private readonly EnemiesView _enemies;
    private readonly MountsView _mounts;
    private readonly ContactView _contacts;
    private readonly AirJumpView _airJump;
    private readonly TraversalDebugView _traversalDebug;
    private readonly Scene2D _scene;
    private readonly RenderPass2D _spellPass, _statusPass, _saveFeedbackPass;
    private SoundEffectVoice2D _jumpSound;
    private PlayerState _player;
    private float _saveFeedbackSeconds;
    private Vector2f _saveFeedbackCenter;
    private bool _lastSaveSucceeded;
    private bool _paused;

    public LevelSession(LevelData asset, SavedProgress? progress, Scene2D scene, Camera2D camera, TextureCache2D textures, SoundEffectBank2D<SoundEffect> sounds, GameControls controls, bool wilds = false, bool rescue = false, GameOptions? options = null)
    {
        Asset = asset;
        _controls = controls;
        _input = new(controls, wilds);
        _sounds = sounds;
        _scene = scene;
        _terrain = new(asset.TileMap);
        FrontierLayout? layout = null;
        Action<Renderer2D>? drawTerrain = null;
        if (options?.Crossing == true)
        {
            layout = RiverRoad.Layout;
            drawTerrain = CrossingView.DrawTerrain;
        }
        else if (rescue)
        {
            layout = RescueTrail.Layout;
            drawTerrain = RescueTrailView.DrawTerrain;
        }
        else if (wilds)
        {
            layout = FrontierLayout.Roaming;
        }

        World = new(LevelFiles.CreateSetup(asset, progress) with { Wilds = layout });
        var traversal = World.Setup.Traversal;
        _camera = new(camera, asset.TileMap.WorldBounds, World.Player.Position);
        camera.Zoom = asset.Info.Zoom;
        _camera.Reset(World.Player.Position);

        _traversalDebug = new(traversal);
        _level = new(scene, textures, _terrain, World.Level, drawTerrain);
        if (World.Wilds is { } frontier)
            _frontier = new(scene, frontier, asset, controls);
        if (options?.Crossing == true)
        {
            Crossing = new(World, options.Link, options.CrossingSave);
            _crossingInput = new(controls);
            _road = new(scene, Crossing, _crossingInput);
            Crossing.Sound += (point, cue, shake) => Present(new WildImpact(point, cue, shake));
        }
        _hero = new(scene, World.Arsenal.Director, Equipment);
        World.Arsenal.EquipWeapons(Equipment.Weapons);
        World.Arsenal.EquipSpells(Equipment.Spells);
        _player = World.Player.CaptureState();
        Equipment.LoadoutChanged += ApplyEquipment;
        _worldSounds = new(sounds, () => _player.Position, SoundEffectCues.Falloff);
        _weapons = new(_worldSounds);
        _weapons.ApplyState(World.Arsenal.CaptureWeaponState(), []);
        _shots = new(scene);
        _spells = new(_worldSounds, World.Level.Enemies);
        _spells.Apply(_player, []);
        _statusEffects = new(_activeStatuses);
        scene.Add(_spellPass = new(_spells.Draw), DrawLayers.Spells);
        scene.Add(_statusPass = new(_statusEffects.Draw), DrawLayers.Spells);
        scene.Add(_saveFeedbackPass = new(DrawSaveFeedback), DrawLayers.Feedback);
        _enemies = new(scene, _worldSounds, World.Level.Enemies);
        _mounts = new(scene, World.Level.Mounts);
        _contacts = new(scene);
        _airJump = new(scene);
        _enemies.Sync();
        _hero.ApplyState(_player);
    }

    public LevelData Asset { get; }
    public World World { get; }
    /// <summary>The player as of the latest tick.</summary>
    public PlayerState PlayerState => _player;
    public EquipmentState Equipment { get; } = EquipmentCatalog.CreateStarting();
    public Wardrobe Wardrobe => _hero.Wardrobe;
    public bool ShowTraversalDebug { get; set; }
    /// <summary>Whether the screen says that progress was saved, or that it could not be.</summary>
    public bool ShowsSaveResult => _saveFeedbackSeconds > 0f;
    /// <summary>Whether the screen says that progress could not be saved.</summary>
    public bool ShowsFailedSave => ShowsSaveResult && !_lastSaveSucceeded;
    /// <summary>How long a world tick takes to work out, smoothed over about a second of ticks.</summary>
    public double TickMilliseconds { get; private set; }

    private void ApplyEquipment()
    {
        World.Arsenal.EquipWeapons(Equipment.Weapons);
        World.Arsenal.EquipSpells(Equipment.Spells);
        _player = World.Player.CaptureState();
        _hero.ApplyState(_player);
    }

    /// <summary>Pausing freezes the world, including casts in progress, and silences ongoing effects.</summary>
    public bool Paused
    {
        get => _paused;
        set
        {
            if (value && !_paused)
            {
                World.InterruptPlayer();
            }

            _paused = value;
            if (value)
            {
                Quiet();
            }
        }
    }

    /// <summary>
    /// Advances the world one tick with the player's input and lets the views react to what happened. What is drawn of the
    /// level and the enemies is brought up to date by <see cref="Advance"/>, once per drawn frame.
    /// </summary>
    public void Step(InputState input)
    {
        if (!input.IsSuppressed && input.Keyboard.WasPressed(Keys.F3))
        {
            ShowTraversalDebug = !ShowTraversalDebug;
        }

        if (_crossingInput is null)
        {
            Step(_input.Capture(input));
            return;
        }

        var (command, action) = _crossingInput.Capture(input, _input);
        if (_crossingInput.SaveRequested) Crossing!.SaveNow();
        Step(command, action);
    }

    /// <summary>Moves the player somewhere else in the level at once, also while the level is paused. A tenth of a second goes by, in which no key is held.</summary>
    public void Travel(Vector2f destination)
    {
        World.Travel(destination);
        for (var tick = 0; tick < TravelTicks; tick++)
        {
            Step(default(PlayerCommand));
        }
    }

    // A player's equipment and pause menus suppress only that player's controls on LAN.
    public void StepOnlineMenu()
    {
        if (Crossing is { IsOnline: true }) Step(default(PlayerCommand));
    }

    private void Step(PlayerCommand command, int action = 0)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (Crossing == null) World.Step(command);
        else
        {
            Crossing.Step(command, action);
            _hero.ShapeShifted = Crossing.Morphed;
        }
        TickMilliseconds += (System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds - TickMilliseconds) / 60;
        _player = World.Player.CaptureState();
        _weapons.ApplyState(World.Arsenal.CaptureWeaponState(), World.Events);
        _shots.Update(World.Arsenal.Shots, true);
        _spells.Apply(_player, World.Events);
        _statusEffects.Apply(World.Events);
        for (var i = 0; i < World.Events.Count; i++)
        {
            Present(World.Events[i]);
        }

        UpdateJumpSound();
        _hero.ApplyState(_player);
    }

    private void Present(WorldEvent occurrence)
    {
        var traversal = World.Setup.Traversal;
        switch (occurrence)
        {
            case WildImpact impact:
                _worldSounds.PlayAt(impact.Kind switch
                {
                    WildCue.Call => SoundEffect.HealCharge,
                    WildCue.Free => SoundEffect.HealComplete,
                    WildCue.Break => SoundEffect.HammerImpact,
                    WildCue.Throw => SoundEffect.SwordSwing,
                    WildCue.Lift => SoundEffect.BowDraw,
                    WildCue.Hit => SoundEffect.SwordHit,
                    WildCue.Thunder => SoundEffect.FireballImpact,
                    _ => SoundEffect.PlayerLandHard
                }, impact.Position);
                if ((impact.Position - _player.Position).LengthSquared() < 470f * 470f && impact.Strength > 0)
                    _camera.Shake(impact.Strength);
                break;
            case DamageDealt { Damage: var damage }:
                _contacts.Present(damage);
                _enemies.PresentContact(damage);
                _hero.Presentation.PresentContact(damage, World.Player.Id);
                if (damage.Contact is { } contact)
                {
                    var hitSound = !contact.Weapon.IsNone && WeaponCatalog.IsKnown(contact.Weapon)
                        ? WeaponCatalog.Get(contact.Weapon).Sounds.Hit
                        : contact.Kind == ImpactKind.Sword ? SoundEffect.SwordHit : null;
                    if (hitSound is { } hit)
                    {
                        _worldSounds.PlayAt(hit, contact.Position);
                    }
                }

                if (damage.Faction != Faction.Player && (!damage.WasKilled || damage.Faction == Faction.Enemy))
                {
                    _worldSounds.PlayAt(damage.WasKilled ? SoundEffect.EnemyDeath : SoundEffect.EnemyHurt, damage.Position);
                }

                break;
            case PlayerMounted mounted:
                _worldSounds.PlayAt(SoundEffect.PlayerLandSoft, mounted.Position);
                break;
            case EnemyCue cue:
                _enemies.Play(cue);
                break;
            case PlayerJumped:
                EndJumpSound();
                _jumpSound = _sounds.Begin(SoundEffect.PlayerJump, 0.3f);
                break;
            case PlayerAirJumped jump:
                _airJump.Present(jump.Position - new Vector2f(0, traversal.PlayerColliderSize.Y * .5f));
                break;
            case PlayerLanded landed:
                EndJumpSound();
                _sounds.Play(SoundEffect.PlayerLandHard);
                if (landed.ImpactSpeed >= traversal.HardLandingSpeed)
                {
                    _camera.Shake(float.Lerp(1f, 1.75f, traversal.HardLandingIntensity(landed.ImpactSpeed)), stabilizeVerticalFollow: true);
                }

                break;
            case PlayerStepped:
                _sounds.Play(SoundEffect.PlayerFootstep);
                break;
            case PlayerDamaged:
                _hero.Presentation.Hit();
                _sounds.Play(SoundEffect.PlayerHurt);
                _camera.Shake(4f);
                break;
            case PlayerBlocked blocked:
                var blockSound = (!blocked.Weapon.IsNone && WeaponCatalog.IsKnown(blocked.Weapon)
                    ? WeaponCatalog.Get(blocked.Weapon).Sounds.Block : null) ?? SoundEffect.HammerImpact;
                _worldSounds.PlayAt(blockSound, blocked.Position);
                break;
            case PlayerDied:
                _hero.Presentation.ResetContact();
                EndJumpSound();
                break;
            case MeteorImpact:
                _camera.Shake(2.0f);
                break;
            case PlayerRespawned respawn:
                EndJumpSound();
                _hero.Reset();
                _camera.Reset(respawn.Position);
                _sounds.Play(SoundEffect.PlayerRespawn);
                _weapons.Reset();
                _spells.Reset();
                _statusEffects.Reset();
                _contacts.Reset();
                _airJump.Reset();
                _enemies.ResetContact();
                break;
            case PlayerActionSound actionSound:
                var swingSound = (!actionSound.Weapon.IsNone && WeaponCatalog.IsKnown(actionSound.Weapon)
                    ? WeaponCatalog.Get(actionSound.Weapon).Sounds.Swing : null)
                    ?? (actionSound.Sound switch
                    {
                        "shield-bash" => SoundEffect.ShieldSwing,
                        "swing" => SoundEffect.SwordSwing,
                        _ => (SoundEffect?)null
                    });
                if (swingSound is { } swing) _sounds.Play(swing);
                break;
        }
    }

    /// <summary>Moves every animation on by a drawn frame and follows the player with the camera.</summary>
    public void Advance(float deltaSeconds)
    {
        _level.Advance(deltaSeconds);
        _spells.Advance(deltaSeconds);
        World.Combat.Statuses.CaptureActive(_activeStatuses);
        _statusEffects.Advance(deltaSeconds);
        _enemies.Sync(_spells, _statusEffects);
        _mounts.Sync();
        _contacts.Advance(deltaSeconds);
        _airJump.Advance(deltaSeconds, _player.Position - new Vector2f(0, World.Setup.Traversal.PlayerColliderSize.Y * .5f));
        _hero.Advance(deltaSeconds, Paused);
        _hero.ApplyStatusTint(World.Player.Id, _statusEffects);
        _camera.Update(_player.Position, _player.LinearVelocity, _player.IsGrounded, deltaSeconds);
    }

    /// <summary>
    /// Runs every drawn frame, paused or not, for what belongs to the screen rather than the world. The seconds are those in which
    /// the player could see its messages: none while a menu hides them.
    /// </summary>
    public void AdvanceFeedback(float deltaSeconds)
    {
        _saveFeedbackSeconds = Math.Max(0f, _saveFeedbackSeconds - deltaSeconds);
        _worldSounds.Update();
    }

    /// <summary>Shows the level as the editor left it: terrain and objects where they are now, enemies standing where they are.</summary>
    public void SyncWithEditor(Vector2f focus)
    {
        World.Level.UpdateStreaming(focus);
        World.Level.FlushDirtyChunks();
        _enemies.ResetContact();
        _hero.Presentation.ResetContact();
        _level.Sync();
        _enemies.Sync();
        _mounts.Sync();
    }

    public void ShowSaveResult(bool succeeded, Vector2f position)
    {
        _lastSaveSucceeded = succeeded;
        _saveFeedbackCenter = position;
        _saveFeedbackSeconds = SaveFeedbackSeconds;
    }

    private void Quiet()
    {
        EndJumpSound();
        _weapons.Suspend();
        _spells.Reset();
        _statusEffects.Reset();
        _contacts.Reset();
        _airJump.Reset();
        _enemies.ResetContact();
        _hero.Presentation.ResetContact();
        _input.Reset();
        _crossingInput?.Wheel.Reset();
    }

    private void DrawSaveFeedback(Renderer2D renderer)
    {
        if (ShowsSaveResult)
        {
            var progress = 1f - _saveFeedbackSeconds / SaveFeedbackSeconds;
            var alpha = (int)Math.Clamp(230f * (1f - progress), 0f, 230f);
            renderer.DrawWorldCircle(_saveFeedbackCenter, float.Lerp(28f, 108f, progress), _lastSaveSucceeded ? new Color4b(105, 225, 255, alpha) : new Color4b(255, 95, 95, alpha), 4f);
        }
    }

    public void DrawDebug(Renderer2D renderer)
    {
        if (ShowTraversalDebug)
        {
            _traversalDebug.DrawWorldDebug(renderer, _player.Position, _player.Facing);
        }
    }

    public void DrawHud(Renderer2D renderer)
    {
        if (_crossingInput?.OverlayOpen != true) PlayerHud.Draw(renderer, _player, _controls);
        _frontier?.DrawHud(renderer);
        _road?.DrawHud(renderer);
        if (ShowsSaveResult)
        {
            renderer.DrawScreenLabel(_lastSaveSucceeded ? "SAVED" : "SAVE FAILED", new Vector2f(24f, 222f));
        }

        if (ShowTraversalDebug)
        {
            _traversalDebug.DrawUI(renderer);
        }
    }

    private void UpdateJumpSound()
    {
        if (!_jumpSound.IsPlaying)
        {
            return;
        }

        if (!_player.IsSustainingJump)
        {
            EndJumpSound();
            return;
        }

        _jumpSound.SetVolumeScale(float.Lerp(0.3f, 1f, Easingf.SmoothStepValue(_player.JumpPower)), 0.015f);
    }

    private void EndJumpSound()
    {
        _jumpSound.Stop(0.04f);
        _jumpSound = default;
    }

    public void Dispose()
    {
        Equipment.LoadoutChanged -= ApplyEquipment;
        EndJumpSound();
        _road?.Dispose();
        Crossing?.Dispose();
        _frontier?.Dispose();
        _level.Dispose();
        _enemies.Dispose();
        _mounts.Dispose();
        _contacts.Dispose();
        _airJump.Dispose();
        _weapons.Dispose();
        _shots.Dispose();
        _spells.Dispose();
        _scene.Remove(_spellPass);
        _scene.Remove(_statusPass);
        _scene.Remove(_saveFeedbackPass);
        _hero.Dispose();
        _terrain.Dispose();
        World.Dispose();
        Asset.Dispose();
    }
}
