using App2d.Core.Audio;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Rendering;

namespace App2d;

/// <summary>
/// One level in play: its <see cref="World"/> and everything that draws it and plays its sounds. <see cref="Step"/> advances
/// the world a tick and shows what happened; <see cref="Advance"/> moves the animations on by a drawn frame. Disposing it
/// removes everything it put in the scene, so another level can take its place.
/// </summary>
internal sealed class LevelSession : IDisposable
{
    private const float SaveFeedbackSeconds = 1.1f;
    private readonly PlayerInput _input = new();
    private readonly TerrainSource _terrain;
    private readonly SoundEffectBank2D<SoundEffect> _sounds;
    private readonly SpatialSoundEffectSink2D<SoundEffect> _worldSounds;
    private readonly FollowCamera _camera;
    private readonly LevelView _level;
    private readonly HeroView _hero;
    private readonly GunView _weapons;
    private readonly SpellView _spells;
    private readonly EnemiesView _enemies;
    private readonly ContactView _contacts;
    private readonly AirJumpCloud _jumpCloud;
    private readonly TraversalDebugView _traversalDebug;
    private SoundEffectVoice2D _jumpSound;
    private PlayerState _player;
    private float _saveFeedbackSeconds;
    private Vector2f _saveFeedbackCenter;
    private bool _lastSaveSucceeded;
    private bool _paused;

    public LevelSession(LevelData asset, SavedProgress? progress, Scene2D scene, Camera2D camera, TextureCache2D textures, SoundEffectBank2D<SoundEffect> sounds, HeroMoves moves)
    {
        Asset = asset;
        _sounds = sounds;
        _terrain = new(asset.TileMap);
        World = new(LevelFiles.CreateSetup(asset, progress));
        var traversal = World.Setup.Traversal;
        _player = World.Player.CaptureState();
        _camera = new(camera, asset.TileMap.WorldBounds, _player.Position);
        camera.Zoom = asset.Info.Zoom;
        _camera.Reset(_player.Position);

        _traversalDebug = new(traversal);
        _level = new(scene, textures, _terrain, World.Level);
        _hero = new(scene, moves, traversal);
        Wardrobe.Changed += ApplyEquipment;
        _worldSounds = new(sounds, () => _player.Position, SoundEffectCues.Falloff);
        _weapons = new(scene, textures, _worldSounds);
        _weapons.ApplyState(World.Arsenal.CaptureWeaponState(), []);
        _spells = new(_worldSounds);
        _spells.Apply(_player, []);
        _enemies = new(scene, _worldSounds, World.Level.Enemies);
        _contacts = new(scene);
        _jumpCloud = new(scene);
        _enemies.Sync();
        _hero.ApplyState(_player, World.Tick);
    }

    public LevelData Asset { get; }
    public World World { get; }
    /// <summary>The player as of the latest tick.</summary>
    public PlayerState PlayerState => _player;
    public Wardrobe Wardrobe => _hero.Wardrobe;
    public bool ShowTraversalDebug { get; set; }

    private void ApplyEquipment()
    {
        World.Arsenal.EquipWeapon(Wardrobe.EquippedWeapon);
        _player = World.Player.CaptureState();
        _hero.ApplyState(_player, World.Tick);
    }

    /// <summary>While paused the world does not advance. Pausing drops whatever the player was in the middle of and silences ongoing effects.</summary>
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

        World.Step(_input.Capture(input));
        _player = World.Player.CaptureState();
        _weapons.ApplyState(World.Arsenal.CaptureWeaponState(), World.Events);
        _spells.Apply(_player, World.Events);
        for (var i = 0; i < World.Events.Count; i++)
        {
            Present(World.Events[i]);
        }

        UpdateJumpSound();
        _hero.ApplyState(_player, World.Tick);
    }

    private void Present(WorldEvent occurrence)
    {
        var traversal = World.Setup.Traversal;
        switch (occurrence)
        {
            case DamageDealt { Damage: var damage }:
                _contacts.Present(damage);
                _hero.PresentContact(damage, World.Player.Id, World.Tick);
                _enemies.PresentContact(damage);
                if (damage.Contact is { Kind: ImpactKind.Sword } contact)
                {
                    _worldSounds.PlayAt(SoundEffect.SwordHit, contact.Position);
                }

                if (damage.Faction != Faction.Player && (!damage.WasKilled || damage.Faction == Faction.Enemy))
                {
                    _worldSounds.PlayAt(damage.WasKilled ? SoundEffect.EnemyDeath : SoundEffect.EnemyHurt, damage.Position);
                }

                break;
            case EnemyCue cue:
                _enemies.Play(cue);
                break;
            case PlayerJumped:
                EndJumpSound();
                _jumpSound = _sounds.Begin(SoundEffect.PlayerJump, 0.3f);
                break;
            case PlayerAirJumped jump:
                _jumpCloud.Present(jump.Position - new Vector2f(0, traversal.PlayerColliderSize.Y * .5f));
                break;
            case PlayerLanded landed:
                EndJumpSound();
                _sounds.Play(SoundEffect.PlayerLandHard);
                if (landed.ImpactSpeed >= traversal.HardLandingSpeed)
                {
                    _hero.PlayLanding();
                    _camera.Shake(float.Lerp(1f, 1.75f, traversal.HardLandingIntensity(landed.ImpactSpeed)), stabilizeVerticalFollow: true);
                }

                break;
            case PlayerStepped:
                _sounds.Play(SoundEffect.PlayerFootstep);
                break;
            case PlayerDamaged:
                _sounds.Play(SoundEffect.PlayerHurt);
                _hero.PlayHit();
                _camera.Shake(4f);
                break;
            case PlayerDied:
                EndJumpSound();
                _hero.PlayDeath();
                break;
            case PlayerRespawned respawn:
                EndJumpSound();
                _hero.Reset();
                _camera.Reset(respawn.Position);
                _sounds.Play(SoundEffect.PlayerRespawn);
                _weapons.Reset();
                _spells.Reset();
                _contacts.Reset();
                _jumpCloud.Reset();
                _enemies.ResetContact();
                break;
            case GoalReached:
                _sounds.Play(SoundEffect.GoalReached);
                _hero.PlayCelebrate();
                break;
            case PlayerAttacked attack:
                _hero.ResetContact();
                if (attack.Kind is AttackKind.Melee or AttackKind.Downward)
                {
                    _sounds.Play(SoundEffect.SwordSwing);
                }

                break;
        }
    }

    /// <summary>Moves every animation on by a drawn frame and follows the player with the camera.</summary>
    public void Advance(float deltaSeconds)
    {
        _level.Advance(deltaSeconds);
        _enemies.Sync();
        _contacts.Advance(deltaSeconds);
        _jumpCloud.Advance(deltaSeconds, _player.Position - new Vector2f(0, World.Setup.Traversal.PlayerColliderSize.Y * .5f));
        _weapons.Advance(deltaSeconds);
        _spells.Advance(deltaSeconds);
        _hero.Advance(deltaSeconds);
        _camera.Update(_player.Position, _player.LinearVelocity, _player.IsGrounded, deltaSeconds);
    }

    /// <summary>Runs every drawn frame, paused or not: timers that belong to the screen rather than the world.</summary>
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
        _hero.ResetContact();
        _level.Sync();
        _enemies.Sync();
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
        _contacts.Reset();
        _jumpCloud.Reset();
        _enemies.ResetContact();
        _hero.ResetContact();
        _input.Reset();
    }

    public void Draw(Renderer2D renderer)
    {
        _level.Draw(renderer);
        _spells.Draw(renderer);
        if (_saveFeedbackSeconds > 0f)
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
        PlayerHud.Draw(renderer, _player.HitPoints, _player.MaximumHitPoints, _player.Spells, _player.IsChargingPrimary);
        if (_saveFeedbackSeconds > 0f)
        {
            renderer.DrawScreenLabel(_lastSaveSucceeded ? "SAVED" : "SAVE FAILED", new Vector2f(24f, 198f));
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
        EndJumpSound();
        _level.Dispose();
        _enemies.Dispose();
        _contacts.Dispose();
        _jumpCloud.Dispose();
        _weapons.Dispose();
        _spells.Dispose();
        _hero.Dispose();
        _terrain.Dispose();
        World.Dispose();
        Asset.Dispose();
    }
}
