using App2d.Cast.Clips;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>
/// Selects one frame per update. Movement advances by the distance the feet travel in model units.
/// Player velocities are in world units per second. Attack progress comes from the current player action.
/// </summary>
public sealed class HeroDirector(HeroMoves moves, float worldUnitsPerModelUnit = 1)
{
    /// <summary>Height climbed per climb cycle: two rungs of the ladder the clip is keyed against.</summary>
    public const float ClimbRise = 1.1f;
    private readonly float _walkStride = MathF.Abs(moves[HeroMoves.Walk].Stride(moves.Skeleton).X);
    private readonly float _runStride = MathF.Abs(moves[HeroMoves.Run].Stride(moves.Skeleton).X);
    private Vector2f _position;
    private bool _hasState;
    private double _stateClock, _keyStart, _reactionStart = double.NegativeInfinity, _celebrateStart = double.NegativeInfinity;
    private double _climbStart = double.NegativeInfinity, _climbEnd = double.NegativeInfinity, _airStart, _landUntil = double.NegativeInfinity;
    private double _dashStart;
    private double _cycle;
    private bool _outpaced;
    private string? _reaction;
    private CharacterFrame _frame;
    private CharacterAction? _swing;
    private bool _swingLayered;
    private Recovery? _recovery;
    private readonly record struct Recovery(string Key, WeaponId Weapon, double Start);

    internal PlayerState State { get; private set; }
    internal double Clock { get; private set; }
    public HeroMoves Moves => moves;
    public float HardLandingSpeed { get; init; }
    public string Key => _frame.Key ?? "";

    public void PlayHit()
    {
        _reaction = HeroMoves.Hit;
        _reactionStart = Clock;
        RefreshFrame();
    }

    public void PlayDeath()
    {
        _reaction = HeroMoves.Death;
        _reactionStart = Clock;
        RefreshFrame();
    }

    public void PlayCelebrate()
    {
        // The level stops ticking at the goal. A held action must not mask the celebration forever.
        State = State with { Action = default, IsDrawingBow = false, IsDashing = false, Spells = default, IsGuarding = false };
        _swing = null;
        _recovery = null;
        _celebrateStart = Clock;
        RefreshFrame();
    }

    public void Reset()
    {
        _reaction = null;
        _reactionStart = _celebrateStart = _climbStart = _climbEnd = _landUntil = double.NegativeInfinity;
        _swing = null;
        _recovery = null;
        _frame = default;
        State = default;
        _hasState = false;
    }

    /// <summary>A new authoritative state; <paramref name="feet"/> is its feet position in model units.</summary>
    public void ApplyState(PlayerState state, Vector2f feet, double clock)
    {
        if (_hasState) AdvanceGait(state, feet, Math.Max(0, clock - _stateClock));
        UpdateSwing(state, clock);
        if (state.LandingSpeedThisFrame > 0)
        {
            _landUntil = state.LandingSpeedThisFrame >= HardLandingSpeed
                ? clock + moves[HeroMoves.Land].Duration : double.NegativeInfinity;
        }

        if (state.IsClimbingLadder && !State.IsClimbingLadder) _climbStart = clock;
        if (!state.IsClimbingLadder && State.IsClimbingLadder) _climbEnd = clock;
        if (state.IsDashing && !State.IsDashing) _dashStart = clock;
        if (!state.IsGrounded && (!_hasState || State.IsGrounded)) _airStart = clock;

        State = state;
        _position = feet;
        _hasState = true;
        Clock = _stateClock = clock;
        RefreshFrame();
    }

    private void AdvanceGait(PlayerState state, Vector2f feet, double dt)
    {
        var (covered, stride) = Key switch
        {
            HeroMoves.Walk when state.IsGrounded => (MathF.Abs(feet.X - _position.X), _walkStride),
            HeroMoves.Run when state.IsGrounded => (MathF.Abs(feet.X - _position.X), _runStride),
            HeroMoves.Climb when state.IsClimbingLadder => (MathF.Abs(feet.Y - _position.Y), ClimbRise),
            _ => (0f, 0f),
        };
        if (stride <= 0) return;
        var matched = covered / stride * moves[Key].Duration;
        var limit = MaxCadence * dt;
        _outpaced = matched > limit + 1e-9;
        _cycle += Math.Min(matched, limit);
    }

    private void UpdateSwing(PlayerState state, double clock)
    {
        var action = state.Action;
        var previous = State.Action;
        if (state.Weapons != State.Weapons)
        {
            _swing = null;
            _recovery = null;
        }

        if (action.IsActive && action.Kind is AttackKind.Melee or AttackKind.Downward or AttackKind.Punch or AttackKind.Throw)
        {
            // A combo can start the next swing without an idle tick between them.
            if (_swing is null || action.Swing != previous.Swing || action.Weapon != previous.Weapon ||
                action.Kind != previous.Kind || action.ElapsedSeconds < previous.ElapsedSeconds)
            {
                _swing = moves.Swing(action.Swing);
                _swingLayered = false;
                _recovery = null;
            }
            // Once moving, keep the legs free until this swing ends.
            _swingLayered |= !state.IsGrounded || state.IsClimbingLadder || state.IsWallGripping ||
                Speed(state) > WalkSpeedThreshold;
        }
        else if (_swing is { } finished)
        {
            var clip = previous.Kind == AttackKind.Downward ? HeroMoves.Sheathe : finished.Recovery?.Name;
            _recovery = clip is null ? null : new(clip, previous.Weapon, clock);
            _swing = null;
        }
    }

    public void Advance(float dt)
    {
        Clock += dt;
        RefreshFrame();
    }

    /// <summary>Reads the last selection without advancing a swing, gait or recovery.</summary>
    public CharacterFrame Frame() => _frame;

    private void RefreshFrame()
    {
        if (!_hasState) return;
        if (_recovery is { } recovery && Clock - recovery.Start >= moves[recovery.Key].Duration)
            _recovery = null;

        var frame = SelectFrame();
        if (frame.Key != Key)
        {
            _keyStart = Clock;
            _cycle = 0;
            _outpaced = false;
        }
        // An interruption cancels the put-away instead of resuming it after the reaction.
        if (_recovery is { } playing && frame.PropClip != moves[playing.Key]) _recovery = null;
        _frame = moves.EquipHand(frame, State.Weapons.Left);
    }

    private CharacterFrame Play(string id, double seconds, WeaponId gear, PoseOverlay? overlay = null)
    {
        var clip = moves[id];
        return new(id, clip, seconds, clip.Loop, overlay, gear);
    }

    private double ActionTime(string id) =>
        Reald.Clamp01((State.Action.ElapsedSeconds + (Clock - _stateClock)) / State.Action.DurationSeconds) * moves[id].Duration;

    private CharacterFrame OverLegs(string id, double seconds, WeaponId gear) =>
        Locomotion(gear) with { Overlay = new(moves[id], seconds, PersonSkeleton.UpperBody) };

    private CharacterFrame SelectFrame()
    {
        var s = State;
        var gear = _swing is not null ? s.Action.Weapon : _recovery?.Weapon ??
            (s.Weapons.Contains(WeaponId.Sword) ? WeaponId.Sword : WeaponId.None);

        if (!s.IsAlive)
            return Play(HeroMoves.Death, _reaction == HeroMoves.Death ? Clock - _reactionStart : moves[HeroMoves.Death].Duration, gear);
        if (_reaction == HeroMoves.Hit && Clock - _reactionStart < moves[HeroMoves.Hit].Duration)
            return Play(HeroMoves.Hit, Clock - _reactionStart, gear);

        if (s.Action.IsActive && s.Action.Kind == AttackKind.Shot && s.Weapons.Contains(WeaponId.Bow))
            return s.IsWallGripping
                ? Play(HeroMoves.BowWallShot, ActionTime(HeroMoves.BowWallShot), WeaponId.Bow)
                : OverLegs(HeroMoves.BowShot, ActionTime(HeroMoves.BowShot), WeaponId.Bow);
        if (s.Spells.IsCastingBlast)
            return Play(HeroCombat.EnergyBlast, s.Spells.BlastProgress * moves[HeroCombat.EnergyBlast].Duration, WeaponId.None);
        if (s.Spells.IsHealing)
            return Play(HeroMoves.HealGather, s.Spells.HealProgress * moves[HeroMoves.HealGather].Duration, gear);
        if (s.IsDrawingBow)
        {
            var progress = s.Spells.Enabled ? s.Spells.ChargeProgress : .5f;
            return s.IsWallGripping ? Play(HeroMoves.BowWallShot, 0, WeaponId.Bow)
                : OverLegs(HeroMoves.BowDraw, progress * EnemyClips.BowReleaseTime, WeaponId.Bow);
        }
        if (_swing is { } swing)
        {
            if (s.Action.Kind == AttackKind.Downward)
                return Play(HeroMoves.DownAttack, ActionTime(HeroMoves.DownAttack), gear);
            if (s.Action.Kind == AttackKind.Punch) gear = WeaponId.None;
            var mask = _swingLayered ? PersonSkeleton.UpperBody : null;
            return Locomotion(gear).WithAction(swing, ActionTime(swing.Clip.Name), mask);
        }
        if (s.IsDashing) return Play(HeroMoves.Dash, Clock - _dashStart, gear);
        if (s.IsGrounded && Clock - _celebrateStart < moves[HeroMoves.Celebrate].Duration)
            return Play(HeroMoves.Celebrate, Clock - _celebrateStart, gear);
        return Locomotion(gear, _recovery);
    }

    private float Speed(PlayerState state) => MathF.Abs(state.LinearVelocity.X) / worldUnitsPerModelUnit;

    private CharacterFrame Locomotion(WeaponId gear, Recovery? recovery = null)
    {
        var s = State;
        double TimeInClip(string id) => id == Key ? Clock - _keyStart : 0;
        CharacterFrame Gait(string id, PoseOverlay? overlay = null) => Play(id, id == Key ? _cycle : 0, gear, overlay) with
        {
            Planted = id != Key || !_outpaced
        };

        if (s.IsClimbingLadder)
            return Clock - _climbStart < moves[HeroMoves.ClimbOn].Duration
                ? Play(HeroMoves.ClimbOn, Clock - _climbStart, gear) : Gait(HeroMoves.Climb);
        if (s.IsGrounded && Clock - _climbEnd < moves[HeroMoves.ClimbOff].Duration)
            return Play(HeroMoves.ClimbOff, Clock - _climbEnd, gear);
        if (s.IsWallGripping)
            return Play(HeroMoves.WallGrip, TimeInClip(HeroMoves.WallGrip), gear);

        PoseOverlay? arms = recovery is { } putAway ? new(moves[putAway.Key], Clock - putAway.Start, PersonSkeleton.UpperBody) : null;
        if (!s.IsGrounded)
            return s.LinearVelocity.Y > 0 ? Play(HeroMoves.Jump, Clock - _airStart, gear, arms)
                : Play(HeroMoves.Fall, TimeInClip(HeroMoves.Fall), gear, arms);
        var speed = Speed(s);
        if (speed > WalkSpeedThreshold)
            return Gait(!s.IsGuarding && speed > RunThreshold ? HeroMoves.Run : HeroMoves.Walk, arms);
        if (recovery is { } rest) return Play(rest.Key, Clock - rest.Start, gear);
        if (Clock < _landUntil)
            return Play(HeroMoves.Land, Clock - (_landUntil - moves[HeroMoves.Land].Duration), gear);
        if (s.BalanceDirection != 0)
        {
            var edge = s.BalanceDirection == Math.Sign(s.Facing) ? HeroMoves.BalanceForward : HeroMoves.BalanceBackward;
            return Play(edge, TimeInClip(edge), gear);
        }
        return Play(HeroMoves.Idle, TimeInClip(HeroMoves.Idle), gear);
    }

    /// <summary>
    /// The fastest a gait cycle may play, as a multiple of its authored pace. The game's movement outruns the run's stride
    /// by far (430 px/s is several times the run's own pace at the player's drawn size), so distance matching stops here.
    /// </summary>
    public double MaxCadence { get; set; } = 2.5;
    /// <summary>Ground speed, in model units per second, above which the body walks rather than stands.</summary>
    public float WalkSpeedThreshold { get; set; } = .12f;
    /// <summary>Above this ground speed the run plays: halfway between the walk's and the run's own paces.</summary>
    public float RunThreshold => (_walkStride / moves[HeroMoves.Walk].Duration + _runStride / moves[HeroMoves.Run].Duration) / 2;
}
