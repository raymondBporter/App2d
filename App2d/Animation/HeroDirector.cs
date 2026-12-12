using App2d.Cast.Clips;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Core.Kinematics;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>
/// The player's character and its clips by name: one for each role below, and the clip and recovery clip of each of its
/// actions under the clip's own name. A missing clip is an error naming it.
/// </summary>
public sealed class HeroMoves
{
    public const string Idle = "idle", Walk = "walk", Run = "run", Jump = "jump", Fall = "fall", Land = "land", Dash = "dash";
    public const string ClimbOn = "climb-on", Climb = "climb", ClimbOff = "climb-off", WallGrip = "wall-grip";
    public const string BalanceForward = "balance-forward", BalanceBackward = "balance-backward";
    public const string Hit = "hit", Death = "death", Celebrate = "celebrate", Sheathe = "sheathe", DownAttack = "down-attack";
    public const string BowShot = "bow-shot", BowWallShot = "bow-wall-shot", BowDraw = "bow-draw", HealGather = "heal-gather";

    /// <summary>Every role the player's character must have a clip for.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Idle, Walk, Run, Jump, Fall, Land, Dash, ClimbOn, Climb, ClimbOff, WallGrip, BalanceForward, BalanceBackward, Hit, Death, Celebrate, Sheathe,
        DownAttack, BowShot, BowWallShot, BowDraw, HealGather,
    ];

    private readonly Dictionary<string, SkeletonClip2D> _clips = [with(StringComparer.Ordinal)];
    private readonly LeftWeaponPoses _leftHanded;

    public HeroMoves(Combatant hero)
    {
        Hero = hero;
        _leftHanded = new(hero.Skeleton);
        var missing = All.Where(role => hero.Clip(role) is null).ToList();
        if (missing.Count > 0) throw new InvalidDataException($"'{hero.Name}' cannot be the player; it has no clip for: {string.Join(", ", missing)}.");
        foreach (var role in All) _clips[role] = hero.Clip(role)!;
        foreach (var action in hero.Actions)
        {
            _clips[action.Clip.Name] = action.Clip;
            if (action.Recovery is { } recovery) _clips[recovery.Name] = recovery;
        }
    }

    public Combatant Hero { get; }
    public Skeleton2D Skeleton => Hero.Skeleton;
    /// <summary>The action a sword swing plays: the one named, or the first of the chain.</summary>
    public CharacterAction Swing(string? action) => Hero.Action(action ?? "attack")!;
    public SkeletonClip2D this[string name] => _clips[name];

    internal HeroFrame EquipHand(HeroFrame frame, WeaponId leftWeapon)
    {
        if (frame.Gear.IsNone) return frame;
        var style = WeaponCatalog.Get(frame.Gear).Style;
        // Shield bashes are authored on the left grip; all other weapon clips are authored on the right hand.
        var swapArms = style == SwingStyle.Shield ? frame.Gear != leftWeapon : frame.Gear == leftWeapon;
        if (!swapArms) return frame;
        if (style == SwingStyle.Slash && frame.PropClip.Marker(ClipMarkers.Draw) is null
            && frame.PropClip.Marker(ClipMarkers.Sheathe) is null)
        {
            return frame;
        }

        var clip = _leftHanded.Get(frame.PropClip);
        return frame.Overlay is { } overlay ? frame with { Overlay = overlay with { Clip = clip } } : frame with { Clip = clip };
    }
}

/// <summary>
/// What to draw this frame: a base clip at a time, an optional upper-body overlay and the gear worn. <see cref="Planted"/> is
/// false when the gait could not keep pace with the body (see <see cref="HeroDirector.MaxCadence"/>); contacts
/// should then follow the clip rather than hold world anchors that would stretch the legs.
/// </summary>
public readonly record struct HeroFrame(string Key, SkeletonClip2D Clip, double Seconds, bool Repeat, PoseOverlay? Overlay, WeaponId Gear, bool Planted = true)
{
    /// <summary>The clip that decides where the sword is and how the character is seen: the overlay's when there is one.</summary>
    public SkeletonClip2D PropClip => Overlay?.Clip ?? Clip;
    public double PropSeconds => Overlay?.Seconds ?? Seconds;
}

/// <summary>
/// Chooses the player's authored animation from observed traversal/controller state, the way an animator would sequence
/// it. A held shield follows this pose during combat. Positions and speeds are in model units. Walk and run advance by
/// ground distance over their stride, and the climb by height over its rise. State velocities are in world units per second and
/// are divided by <c>worldUnitsPerModelUnit</c>; so feet and hands keep pace with the body;
/// everything else runs on the clock from the moment it starts. Attacks map the controller's timing onto their clips.
/// </summary>
public sealed class HeroDirector(HeroMoves moves, float worldUnitsPerModelUnit = 1)
{
    /// <summary>Height climbed per climb cycle: two rungs of the ladder the clip is keyed against.</summary>
    public const float ClimbRise = 1.1f;
    private const float TurnSeconds = .3f;
    private readonly float _walkStride = MathF.Abs(moves[HeroMoves.Walk].Stride(moves.Skeleton).X);
    private readonly float _runStride = MathF.Abs(moves[HeroMoves.Run].Stride(moves.Skeleton).X);
    private PlayerState _state;
    private Vector2f _position;
    private bool _hasState;
    private double _stateClock, _clock, _sinceState, _keyStart, _reactionStart = double.NegativeInfinity, _celebrateStart = double.NegativeInfinity;
    private double _climbStart = double.NegativeInfinity, _climbEnd = double.NegativeInfinity, _airStart, _landUntil = double.NegativeInfinity;
    private double _dashStart;
    private double _cycle;
    private bool _outpaced;
    private string? _reaction;
    private bool _wasClimbing, _wasDashing, _wasGrounded = true, _meleeActive, _swingLayered;
    private string _key = "", _swing = "";
    private string? _swingRecovery, _pendingRecovery;
    private string? _swingAction;
    private WeaponId _swingWeapon;
    private float _swingElapsed;
    private double _recoveryStart;

    public HeroMoves Moves => moves;
    public float HardLandingSpeed { get; init; }
    public string Key => _key;

    public void PlayHit()
    {
        _reaction = HeroMoves.Hit;
        _reactionStart = _clock;
    }
    public void PlayDeath()
    {
        _reaction = HeroMoves.Death;
        _reactionStart = _clock;
    }
    public void PlayCelebrate()
    {
        // The level stops ticking at the goal. A held action must not mask the celebration forever.
        _state = _state with { Action = default, IsDrawingBow = false, IsDashing = false, Spells = default, IsGuarding = false };
        _celebrateStart = _clock;
    }
    public void Reset()
    {
        _reaction = null;
        _reactionStart = _celebrateStart = _climbStart = _climbEnd = _landUntil = double.NegativeInfinity;
        _pendingRecovery = null;
        _meleeActive = false;
        _key = "";
        _hasState = false;
    }

    /// <summary>A new authoritative state; <paramref name="feet"/> is its feet position in model units.</summary>
    public void ApplyState(PlayerState state, Vector2f feet, double clock)
    {
        if (_hasState)
        {
            if (state.Weapons != _state.Weapons)
            {
                _pendingRecovery = null;
                _meleeActive = false;
            }
            // Walk, run and climb advance by distance covered this tick, never faster than MaxCadence times their own pace.
            var dt = Math.Max(0, clock - _stateClock);
            var (covered, stride) = _key switch
            {
                HeroMoves.Walk when state.IsGrounded => (MathF.Abs(feet.X - _position.X), _walkStride),
                HeroMoves.Run when state.IsGrounded => (MathF.Abs(feet.X - _position.X), _runStride),
                HeroMoves.Climb when state.IsClimbingLadder => (MathF.Abs(feet.Y - _position.Y), ClimbRise),
                _ => (0f, 0f),
            };
            if (stride > 0)
            {
                var duration = moves[_key].Duration;
                var matched = covered / stride * duration;
                var limit = MaxCadence * dt;
                _outpaced = matched > limit + 1e-9;
                _cycle += Math.Min(matched, limit);
            }
        }
        if (state.LandingSpeedThisFrame > 0)
        {
            _landUntil = state.LandingSpeedThisFrame >= HardLandingSpeed
                ? clock + moves[HeroMoves.Land].Duration : double.NegativeInfinity;
        }

        if (state.IsClimbingLadder && !_wasClimbing)
        {
            _climbStart = clock;
        }

        if (!state.IsClimbingLadder && _wasClimbing)
        {
            _climbEnd = clock;
        }

        if (state.IsDashing && !_wasDashing)
        {
            _dashStart = clock;
        }

        if (!state.IsGrounded && _wasGrounded)
        {
            _airStart = clock;
        }

        _wasClimbing = state.IsClimbingLadder;
        _wasDashing = state.IsDashing;
        _wasGrounded = state.IsGrounded;
        _state = state;
        _position = feet;
        _hasState = true;
        _clock = _stateClock = clock;
        _sinceState = 0;
    }

    public void Advance(float dt)
    {
        _clock += dt;
        _sinceState += dt;
    }

    public HeroFrame Frame()
    {
        var s = _state;
        var gear = s.Weapons.Contains(WeaponId.Sword) ? WeaponId.Sword : WeaponId.None;
        HeroFrame Play(string id, double seconds, PoseOverlay? overlay = null) => new(id, moves[id], seconds, moves[id].Loop, overlay, gear);
        double Scaled(string id) => Reald.Clamp01((s.Action.ElapsedSeconds + _sinceState) / s.Action.DurationSeconds) * moves[id].Duration;

        // A throw plays like a swing: the hero action gameplay names, over the legs' gait once the body moves.
        var melee = s.Action.IsActive && s.Action.Kind is AttackKind.Melee or AttackKind.Downward or AttackKind.Punch or AttackKind.Throw;
        if (_meleeActive && !melee)
        {
            _pendingRecovery = _swingRecovery;
            _recoveryStart = _clock;
        }
        if (_pendingRecovery is { } recovery && _clock - _recoveryStart >= moves[recovery].Duration)
        {
            _pendingRecovery = null;
        }
        // Gameplay names the hero action each swing plays (the attack, or the combo swing it chained to); a new one starts
        // when the action changes or its time restarts. What follows it is that action's recovery clip.
        if (melee && (!_meleeActive || s.Action.Swing != _swingAction || s.Action.Weapon != _swingWeapon || s.Action.ElapsedSeconds < _swingElapsed))
        {
            var swing = moves.Swing(s.Action.Swing);
            _swingWeapon = s.Action.Weapon;
            _swingAction = s.Action.Swing;
            _swing = swing.Clip.Name;
            _swingLayered = false;
            _swingRecovery = s.Action.Kind == AttackKind.Downward ? HeroMoves.Sheathe : swing.Recovery?.Name;
        }
        _meleeActive = melee;
        _swingElapsed = melee ? s.Action.ElapsedSeconds : 0;

        if (melee || _pendingRecovery is not null) gear = _swingWeapon;

        HeroFrame frame;
        if (!s.IsAlive)
        {
            frame = Play(HeroMoves.Death, _reaction == HeroMoves.Death ? _clock - _reactionStart : moves[HeroMoves.Death].Duration);
        }
        else if (_reaction == HeroMoves.Hit && _clock - _reactionStart < moves[HeroMoves.Hit].Duration)
        {
            frame = Play(HeroMoves.Hit, _clock - _reactionStart);
        }
        else if (s.Action.IsActive && s.Action.Kind == AttackKind.Shot && s.Weapons.Contains(WeaponId.Bow))
        {
            gear = WeaponId.Bow;
            _pendingRecovery = null;
            frame = s.IsWallGripping ? Play(HeroMoves.BowWallShot, Scaled(HeroMoves.BowWallShot))
                        : Locomotion(gear) with
                        {
                            Overlay = new(moves[HeroMoves.BowShot], Scaled(HeroMoves.BowShot), PersonSkeleton.UpperBody)
                        };
        }
        else if (s.Spells.IsCastingBlast)
        {
            _pendingRecovery = null;
            gear = WeaponId.None;
            frame = Play(HeroCombat.EnergyBlast, s.Spells.BlastProgress * moves[HeroCombat.EnergyBlast].Duration);
        }
        else if (s.Spells.IsHealing)
        {
            _pendingRecovery = null;
            frame = Play(HeroMoves.HealGather, s.Spells.HealProgress * moves[HeroMoves.HealGather].Duration);
        }
        else if (s.IsDrawingBow)
        {
            _pendingRecovery = null;
            var progress = s.Spells.Enabled ? s.Spells.ChargeProgress : .5f;
            // Wall casting keeps the gripping arm planted; the standing overlay uses both arms.
            frame = s.IsWallGripping
                ? Play(HeroMoves.BowWallShot, 0) with
                {
                    Gear = WeaponId.Bow
                }
                : Locomotion(WeaponId.Bow) with
                {
                    Overlay = new(moves[HeroMoves.BowDraw], progress * EnemyClips.BowReleaseTime, PersonSkeleton.UpperBody)
                };
        }
        else if (s.Action.IsActive && s.Action.Kind == AttackKind.Downward)
        {
            _pendingRecovery = null;
            frame = Play(HeroMoves.DownAttack, Scaled(HeroMoves.DownAttack));
        }
        else if (melee)
        {
            if (s.Action.Kind == AttackKind.Punch) gear = WeaponId.None;
            // Swings plant both feet, which drags the legs out behind a moving body. Once the body moves during a swing,
            // the legs keep their gait and the swing plays over them from the waist up until it ends.
            _pendingRecovery = null;
            _swingLayered |= !s.IsGrounded || s.IsClimbingLadder || s.IsWallGripping || MathF.Abs(s.LinearVelocity.X) / worldUnitsPerModelUnit > WalkSpeedThreshold;
            frame = _swingLayered ? Locomotion(gear) with
            {
                Overlay = new(moves[_swing], Scaled(_swing), PersonSkeleton.UpperBody)
            } : Play(_swing, Scaled(_swing));
        }
        else if (s.IsDashing)
        {
            frame = Play(HeroMoves.Dash, _clock - _dashStart);
        }
        else if (s.IsGrounded && _clock - _celebrateStart < moves[HeroMoves.Celebrate].Duration)
        {
            frame = Play(HeroMoves.Celebrate, _clock - _celebrateStart);
        }
        else
        {
            frame = Locomotion(gear);
        }

        if (frame.Key != _key)
        {
            _key = frame.Key;
            _keyStart = _clock;
            _cycle = 0;
            _outpaced = false;
        }
        // Reactions/traversal that require both arms cancel recovery rather than replaying it later.
        if (_pendingRecovery is { } playing && frame.PropClip != moves[playing])
        {
            _pendingRecovery = null;
        }

        return moves.EquipHand(frame, s.Weapons.Left);
    }

    private HeroFrame Locomotion(WeaponId gear)
    {
        var s = _state;
        HeroFrame Play(string id, double seconds, PoseOverlay? overlay = null) => new(id, moves[id], seconds, moves[id].Loop, overlay, gear);
        double Clock(string id) => id == _key ? _clock - _keyStart : 0;
        HeroFrame Gait(string id, PoseOverlay? overlay = null) => Play(id, id == _key ? _cycle : 0, overlay) with
        {
            Planted = id != _key || !_outpaced
        };
        PoseOverlay? recovery = _pendingRecovery is { } clip ? new(moves[clip], _clock - _recoveryStart, PersonSkeleton.UpperBody) : null;

        var speed = MathF.Abs(s.LinearVelocity.X) / worldUnitsPerModelUnit;
        if (s.IsClimbingLadder)
        {
            _pendingRecovery = null;
            if (_clock - _climbStart < TurnSeconds)
            {
                return Play(HeroMoves.ClimbOn, _clock - _climbStart);
            }

            return Gait(HeroMoves.Climb);
        }
        if (s.IsGrounded && _clock - _climbEnd < TurnSeconds)
        {
            return Play(HeroMoves.ClimbOff, _clock - _climbEnd);
        }

        if (s.IsWallGripping)
        {
            _pendingRecovery = null;
            return Play(HeroMoves.WallGrip, Clock(HeroMoves.WallGrip));
        }
        if (!s.IsGrounded)
        {
            return s.LinearVelocity.Y > 0 ? Play(HeroMoves.Jump, _clock - _airStart, recovery) : Play(HeroMoves.Fall, Clock(HeroMoves.Fall), recovery);
        }
        if (speed > WalkSpeedThreshold)
        {
            var run = !s.IsGuarding && speed > RunThreshold;
            return Gait(run ? HeroMoves.Run : HeroMoves.Walk, recovery);
        }
        if (_pendingRecovery is { } rest)
        {
            return Play(rest, _clock - _recoveryStart);
        }

        if (_clock < _landUntil)
        {
            return Play(HeroMoves.Land, _clock - (_landUntil - moves[HeroMoves.Land].Duration));
        }

        if (s.BalanceDirection != 0)
        {
            var edge = s.BalanceDirection == Math.Sign(s.Facing) ? HeroMoves.BalanceForward : HeroMoves.BalanceBackward;
            return Play(edge, Clock(edge));
        }
        return Play(HeroMoves.Idle, Clock(HeroMoves.Idle));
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
