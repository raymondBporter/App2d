using App2d.Core.Audio;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Combat;
using App2d.Simulation.Equipment;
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
public sealed class LevelSession : IDisposable
{
    private const float SaveFeedbackSeconds = 1.1f;
    private const float ResurrectFeedbackSeconds = 0.85f;
    private const float ShrineOrbHeight = 82f;
    /// <summary>How long the player needs to stand where it is put, and to be seen there: it blinks when it comes back.</summary>
    private const int TravelTicks = 6;
    private readonly GameControls _controls;
    private readonly PlayerInput _input;
    private readonly TerrainSource _terrain;
    private readonly SoundEffectBank2D<SoundEffect> _sounds;
    private readonly SpatialSoundEffectSink2D<SoundEffect> _worldSounds;
    private readonly FollowCamera _camera;
    private readonly LevelView _level;
    private readonly HeroView _hero;
    private readonly BowView _weapons;
    private readonly ShotViews _shots;
    private readonly SpellView _spells;
    private readonly List<StatusState> _activeStatuses = [];
    private readonly StatusEffectsView _statusEffects;
    private readonly EnemiesView _enemies;
    private readonly CreatureAudio _creatureAudio;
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
    private bool _showSaveFeedbackRing;
    private float _resurrectFeedbackSeconds;
    private Vector2f _resurrectFeedbackCenter;
    private float _overlayClock;
    private bool _paused;

    public LevelSession(
        LevelData asset,
        SavedProgress? progress,
        Scene2D scene,
        Camera2D camera,
        TextureCache2D textures,
        SoundEffectBank2D<SoundEffect> sounds,
        GameControls controls,
        Action<Renderer2D>? drawTerrain = null,
        bool ghostDeath = false)
    {
        Asset = asset;
        _controls = controls;
        _input = new(controls);
        _sounds = sounds;
        _scene = scene;
        _terrain = new(asset.TileMap);
        World = new(LevelFiles.CreateSetup(asset, progress, ghostDeath));
        var traversal = World.Setup.Traversal;
        _camera = new(camera, asset.TileMap.WorldBounds, World.Player.Position);
        camera.Zoom = asset.Info.Zoom;
        _camera.Reset(World.Player.Position);

        _traversalDebug = new(traversal);
        _level = new(scene, textures, _terrain, World.Level, drawTerrain, asset.Plan);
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
        _creatureAudio = new(World, _worldSounds, new Random());
        _mounts = new(scene, World.Level.Mounts);
        _contacts = new(scene);
        _airJump = new(scene);
        _enemies.Sync();
        _hero.ApplyState(_player);
    }

    public LevelData Asset { get; }
    public World World { get; }
    public Scene2D Scene => _scene;
    public FollowCamera Camera => _camera;
    public HeroView Hero => _hero;
    public PlayerInput Input => _input;
    public SpatialSoundEffectSink2D<SoundEffect> WorldSounds => _worldSounds;
    /// <summary>The player as of the latest tick.</summary>
    public PlayerState PlayerState => _player;
    public EquipmentState Equipment { get; } = EquipmentCatalog.CreateStarting();
    public Wardrobe Wardrobe => _hero.Wardrobe;
    public bool ShowTraversalDebug { get; set; }
    public bool SuppressPlayerHud { get; set; }
    /// <summary>Whether the screen says that progress was saved, or that it could not be.</summary>
    public bool ShowsSaveResult => _saveFeedbackSeconds > 0f;
    /// <summary>Whether the screen says that progress could not be saved.</summary>
    public bool ShowsFailedSave => ShowsSaveResult && !_lastSaveSucceeded;
    /// <summary>How long a world tick takes to work out, smoothed over about a second of ticks.</summary>
    public double TickMilliseconds { get; private set; }

    /// <summary>Handles game-specific <see cref="WorldEvent"/> subtypes emitted during a tick.</summary>
    public event Action<WorldEvent>? CustomEvent;
    /// <summary>Raised when the session is paused or silenced so extensions can clear held input state.</summary>
    public event Action? Quieted;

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

    /// <summary>Handles session-wide debug toggles (F3) before reading gameplay input.</summary>
    public void HandleDebugKeys(InputState input)
    {
        if (!input.IsSuppressed && input.Keyboard.WasPressed(Keys.F3))
        {
            ShowTraversalDebug = !ShowTraversalDebug;
        }
    }

    /// <summary>
    /// Advances the world one tick with the player's input and lets the views react to what happened. What is drawn of the
    /// level and the enemies is brought up to date by <see cref="Advance"/>, once per drawn frame.
    /// </summary>
    public void Step(InputState input)
    {
        HandleDebugKeys(input);
        Step(_input.Capture(input));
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

    public void Step(PlayerCommand command)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        World.Step(command);
        CompleteStep(started);
    }

    /// <summary>
    /// Synchronizes views, audio, and events after an external wrapper (such as a networked session) stepped <see cref="World"/>.
    /// </summary>
    public void CompleteStep(long startedTimestamp)
    {
        TickMilliseconds += (System.Diagnostics.Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds - TickMilliseconds) / 60;
        _player = World.Player.CaptureState();
        _weapons.ApplyState(World.Arsenal.CaptureWeaponState(), World.Events);
        _shots.Update(World.Arsenal.Shots, true);
        _spells.Apply(_player, World.Events);
        _statusEffects.Apply(World.Events);
        _creatureAudio.Step();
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
            case DamageDealt { Damage: var damage }:
                _contacts.Present(damage);
                _enemies.PresentContact(damage);
                _creatureAudio.Hurt(damage);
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
            case EnemyAttackStarted attack:
                _creatureAudio.Attack(attack);
                break;
            case EnemyCue cue:
                if (!_creatureAudio.TryCue(cue)) _enemies.Play(cue);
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
            case PlayerResurrected resurrected:
                EndJumpSound();
                _hero.Reset();
                _sounds.Play(SoundEffect.PlayerRespawn);
                _weapons.Reset();
                _spells.Reset();
                _statusEffects.Reset();
                _contacts.Reset();
                _airJump.Reset();
                _resurrectFeedbackCenter = resurrected.Position;
                _resurrectFeedbackSeconds = ResurrectFeedbackSeconds;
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
            default:
                CustomEvent?.Invoke(occurrence);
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
        _camera.Update(_player.Position, _player.LinearVelocity, _player.IsGrounded, deltaSeconds, _player.IsClimbingLadder);
    }

    /// <summary>
    /// Runs every drawn frame, paused or not, for what belongs to the screen rather than the world. The seconds are those in which
    /// the player could see its messages: none while a menu hides them.
    /// </summary>
    public void AdvanceFeedback(float deltaSeconds)
    {
        _saveFeedbackSeconds = Math.Max(0f, _saveFeedbackSeconds - deltaSeconds);
        _resurrectFeedbackSeconds = Math.Max(0f, _resurrectFeedbackSeconds - deltaSeconds);
        _overlayClock += deltaSeconds;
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

    public void ShowSaveResult(bool succeeded, Vector2f position, bool showWorldRing = true)
    {
        _lastSaveSucceeded = succeeded;
        _saveFeedbackCenter = position;
        _saveFeedbackSeconds = SaveFeedbackSeconds;
        _showSaveFeedbackRing = showWorldRing;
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
        Quieted?.Invoke();
    }

    private void DrawSaveFeedback(Renderer2D renderer)
    {
        if (ShowsSaveResult && _showSaveFeedbackRing)
        {
            var progress = 1f - _saveFeedbackSeconds / SaveFeedbackSeconds;
            var alpha = (int)Math.Clamp(230f * (1f - progress), 0f, 230f);
            renderer.DrawWorldCircle(_saveFeedbackCenter, float.Lerp(28f, 108f, progress), _lastSaveSucceeded ? new Color4b(105, 225, 255, alpha) : new Color4b(255, 95, 95, alpha), 4f);
        }
    }

    /// <summary>
    /// Draws full-color world-space overlays after the world pass: glowing resurrect shrine beacons while the player is a ghost,
    /// plus the expanding light ring on resurrection.
    /// </summary>
    public void DrawWorldOverlay(Renderer2D renderer)
    {
        if (_player.IsGhost)
        {
            DrawGhostShrineBeacons(renderer);
        }

        if (_resurrectFeedbackSeconds > 0f)
        {
            var progress = 1f - _resurrectFeedbackSeconds / ResurrectFeedbackSeconds;
            var alpha = (int)Math.Clamp(235f * (1f - progress), 0f, 235f);
            var innerAlpha = (int)Math.Clamp(140f * (1f - progress), 0f, 140f);
            renderer.DrawWorldDisk(_resurrectFeedbackCenter, float.Lerp(24f, 96f, progress), new Color4b(145, 240, 255, innerAlpha));
            renderer.DrawWorldCircle(_resurrectFeedbackCenter, float.Lerp(28f, 150f, progress), new Color4b(235, 252, 255, alpha), 5f);
            renderer.DrawWorldCircle(_resurrectFeedbackCenter, float.Lerp(16f, 115f, progress), new Color4b(95, 225, 255, alpha), 3f);
        }
    }

    private void DrawGhostShrineBeacons(Renderer2D renderer)
    {
        var shrines = World.Level.SavePoints;
        if (shrines.Count == 0) return;

        var visible = renderer.View.VisibleWorldBounds;
        var expanded = Rect2f.Create(visible.Min - new Vector2f(220f, 220f), visible.Max + new Vector2f(220f, 220f));
        var pulse = 0.5f + 0.5f * MathF.Sin(_overlayClock * 4.5f);
        var bob = MathF.Sin(_overlayClock * 4.5f) * 5f;
        Span<Vector2f> orb = stackalloc Vector2f[4];
        Span<Vector2f> beam = stackalloc Vector2f[4];

        for (var i = 0; i < shrines.Count; i++)
        {
            var basePos = shrines[i].BasePosition;
            var orbCenter = basePos + new Vector2f(0f, ShrineOrbHeight + bob);
            if (!expanded.Contains(orbCenter)) continue;

            // Soft vertical spirit light pillar rising from the shrine so it stands out against the greyscale world.
            var pillarHalfWidth = float.Lerp(22f, 30f, pulse);
            var pillarTop = orbCenter + new Vector2f(0f, 260f);
            beam[0] = basePos + new Vector2f(-pillarHalfWidth, 8f);
            beam[1] = basePos + new Vector2f(pillarHalfWidth, 8f);
            beam[2] = pillarTop + new Vector2f(pillarHalfWidth * 0.45f, 0f);
            beam[3] = pillarTop + new Vector2f(-pillarHalfWidth * 0.45f, 0f);
            renderer.DrawWorldConvexPolygon(beam, new Color4b(78, 220, 255, (int)(28 + 16 * pulse)));

            // Layered ethereal glow halos.
            renderer.DrawWorldDisk(orbCenter, float.Lerp(82f, 98f, pulse), new Color4b(55, 205, 255, (int)(30 + 18 * pulse)));
            renderer.DrawWorldDisk(orbCenter, float.Lerp(46f, 56f, pulse), new Color4b(115, 232, 255, (int)(68 + 28 * pulse)));
            renderer.DrawWorldCircle(orbCenter, float.Lerp(32f, 64f, pulse), new Color4b(170, 245, 255, (int)(120 * (1f - pulse * 0.6f))), 2.5f);

            // Vibrant colored diamond shrine orb cutting through the greyscale world.
            orb[0] = orbCenter + new Vector2f(0f, 25f);
            orb[1] = orbCenter + new Vector2f(19f, 0f);
            orb[2] = orbCenter + new Vector2f(0f, -25f);
            orb[3] = orbCenter + new Vector2f(-19f, 0f);
            renderer.DrawWorldConvexPolygon(orb, new Color4b(72, 214, 255, 245), new Color4b(235, 252, 255, 255), 2.5f);
            renderer.DrawWorldDisk(orbCenter + new Vector2f(0f, 5f), 8f, new Color4b(245, 255, 255, 230));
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
        if (!SuppressPlayerHud) PlayerHud.Draw(renderer, _player, _controls);
        if (_player.IsGhost && !SuppressPlayerHud)
        {
            DrawGhostShrineIndicator(renderer);
        }

        if (ShowsSaveResult)
        {
            renderer.DrawScreenLabel(_lastSaveSucceeded ? "SAVED" : "SAVE FAILED", new Vector2f(24f, 222f));
        }

        if (ShowTraversalDebug)
        {
            _traversalDebug.DrawUI(renderer);
        }
    }

    /// <summary>When dead as a ghost and no resurrect shrine is on screen, points along the screen edge toward the nearest shrine.</summary>
    private void DrawGhostShrineIndicator(Renderer2D renderer)
    {
        var shrines = World.Level.SavePoints;
        if (shrines.Count == 0) return;

        var visible = renderer.View.VisibleWorldBounds;
        var playerPos = _player.Position;
        var nearestDistanceSq = float.PositiveInfinity;
        var nearestPos = Vector2f.Zero;

        for (var i = 0; i < shrines.Count; i++)
        {
            var orbPos = shrines[i].BasePosition + new Vector2f(0f, ShrineOrbHeight);
            if (visible.Contains(orbPos))
            {
                return;
            }

            var distSq = (orbPos - playerPos).LengthSquared();
            if (distSq < nearestDistanceSq)
            {
                nearestDistanceSq = distSq;
                nearestPos = orbPos;
            }
        }

        var viewport = renderer.View.TargetBounds.Size;
        if (viewport.X < 160f || viewport.Y < 160f) return;

        var center = viewport * 0.5f;
        var targetDevice = renderer.View.WorldToDevice(nearestPos);
        var toTarget = targetDevice - center;
        var length = toTarget.Length();
        if (length < 1f) return;

        var dir = toTarget / length;
        const float margin = 64f;
        var half = center - new Vector2f(margin, margin);
        var scaleX = MathF.Abs(dir.X) > 1e-4f ? half.X / MathF.Abs(dir.X) : float.PositiveInfinity;
        var scaleY = MathF.Abs(dir.Y) > 1e-4f ? half.Y / MathF.Abs(dir.Y) : float.PositiveInfinity;
        var edgePos = center + dir * MathF.Min(scaleX, scaleY);

        var pulse = 0.5f + 0.5f * MathF.Sin(_overlayClock * 5f);
        var pill = new ScreenRectangle2D(edgePos.X - 24f, edgePos.Y - 24f, edgePos.X + 24f, edgePos.Y + 24f);
        renderer.DrawScreenRoundedRectangle(pill, 24f, new Color4b(14, 24, 38, 210));
        renderer.DrawScreenRoundedRectangle(pill, 24f, new Color4b(85, 224, 255, (int)(180 + 70 * pulse)), 2.5f);

        // Draw a directional chevron arrow pointing toward the nearest shrine directly in screen space.
        var perp = new Vector2f(-dir.Y, dir.X);
        Span<Vector2f> arrow = stackalloc Vector2f[3];
        arrow[0] = edgePos + dir * 13f;
        arrow[1] = edgePos - dir * 7f + perp * 9f;
        arrow[2] = edgePos - dir * 7f - perp * 9f;
        renderer.DrawScreenConvexPolygon(arrow, new Color4b(135, 238, 255, 255), new Color4b(245, 255, 255, 255), 1.5f);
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
