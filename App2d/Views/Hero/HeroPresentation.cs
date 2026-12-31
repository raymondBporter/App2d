using App2d.Animation;
using App2d.Core;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Views.Hero;

/// <summary>One view's facial reactions, contact delay and suspended playback. Never writes to the combat pose.</summary>
internal sealed class HeroPresentation(HeroDirector director)
{
    private readonly HeroFrameHistory _history = new();
    private readonly HeroHitstop _hitstop = new(Hitstop.Curve);
    private readonly HeroAttachmentReactions _face = new();
    private readonly CharacterPose _display = CharacterPose.Rest(director.Moves.Skeleton);
    private CharacterPlayback? _playback;
    private WeaponLoadout _weapons;
    private int _actionSequence;
    private CharacterAction? _action;
    private double _lastTick = director.Clock;
    private double _pausedSeconds;
    private bool _celebrating;
    private CharacterPose? _alternate;

    public CharacterFrame Frame { get; private set; }
    public CharacterPose Pose => _alternate ?? _display;

    public void PresentContact(CombatDamage damage, EntityId2D playerId)
    {
        TrackAction();
        _hitstop.Present(damage, playerId, director.Clock);
    }

    public void Hit()
    {
        ResetContact();
        _face.Hit();
    }

    public void Celebrate()
    {
        ResetContact();
        _face.Celebrate();
        _celebrating = true;
    }

    public void ResetContact()
    {
        _hitstop.Reset();
        _alternate = null;
    }

    public void Reset()
    {
        ResetContact();
        _history.Clear();
        _face.Reset();
        _playback?.Reset();
        _celebrating = false;
        _action = null;
        _pausedSeconds = 0;
        _lastTick = director.Clock;
        Frame = default;
    }

    private void TrackAction()
    {
        if (_weapons != director.State.Weapons)
        {
            ResetContact();
            _history.Clear();
            _weapons = director.State.Weapons;
        }
        var animator = director.Animator;
        // A queued swing can begin on the tick the previous contact closes, even with the same clip.
        if (animator.Action is not null && (!ReferenceEquals(_action, animator.Action) || _actionSequence != animator.ActionSequence))
            ResetContact();
        _action = animator.Action;
        _actionSequence = animator.ActionSequence;
    }

    /// <summary>Record each simulation step, even when several steps are drawn together.</summary>
    public void Apply(PlayerState state)
    {
        if (director.Clock < _lastTick) Reset();
        TrackAction();
        var dt = (float)(director.Clock - _lastTick);
        _lastTick = director.Clock;
        if (_pausedSeconds > 0)
        {
            _pausedSeconds = 0;
            _alternate = null;
            _celebrating = false;
        }
        if (state.LandingSpeedThisFrame > 0 && state.LandingSpeedThisFrame >= director.HardLandingSpeed) _face.Land();

        var live = director.Animator.Frame;
        if (live.Clip is null)
        {
            Frame = default;
            return;
        }
        _history.Record(director.Clock, live);
        Frame = _hitstop.Sample(_history, director.Clock, live);
        if (Frame != live)
        {
            SampleVisual(dt, director.Clock, restart: _alternate is null);
        }
        else
        {
            _alternate = null;
            _display.CopyFrom(director.GameplayPose);
        }
        ApplyFace(state, dt, director.GameplayPose, live);
    }

    /// <summary>The briefing and goal screen can advance while the world and its collision geometry stand still.</summary>
    public void AdvancePaused(float dt)
    {
        if (dt <= 0 || director.Animator.Frame.Clip is null) return;
        var restart = _pausedSeconds == 0;
        _pausedSeconds += dt;
        Frame = _celebrating ? Celebration(_pausedSeconds) : director.Preview(_pausedSeconds);
        SampleVisual(dt, director.Clock + _pausedSeconds, restart);
        ApplyFace(director.State, dt, Pose, Frame);
    }

    private CharacterFrame Celebration(double seconds)
    {
        var moves = director.Moves;
        var gear = HeroDirector.DefaultSheathedGear(director.State.Weapons);
        var celebrate = moves[HeroMoves.Celebrate];
        // The last action may still be held at the goal. The screen owns the celebration and subsequent idle.
        var cheering = seconds < celebrate.Duration;
        if (director.State.IsMounted)
        {
            return new(HeroMoves.Ride, moves[HeroMoves.Ride], seconds, true,
                cheering ? new PoseOverlay(celebrate, seconds, PersonSkeleton.UpperBody) : null, gear);
        }

        return cheering
            ? new(HeroMoves.Celebrate, celebrate, seconds, false, Gear: gear)
            : new(HeroMoves.Idle, moves[HeroMoves.Idle], seconds - celebrate.Duration, true, Gear: gear);
    }

    private void SampleVisual(float dt, double clock, bool restart)
    {
        _playback ??= new(director.Moves.Skeleton);
        if (restart) _playback.Reset();
        var live = director.GameplayPose;
        _playback.Sample(Frame, dt, clock, live.Position, live.Transform.IsMirrored,
            [director.Stance(Frame), director.OtherShieldRest], CharacterPlayback.BlendTime(Frame.PropClip));
        _alternate = _playback.Pose;
    }

    private void ApplyFace(PlayerState state, float dt, CharacterPose source, CharacterFrame frame)
    {
        var authored = source.AttachmentState(PersonFace.Slot);
        _face.Update(state, dt, authored, falling: frame.Key == HeroMoves.Fall && frame.Overlay is null);
        director.Moves.Hero.ApplyAttachmentState(Pose, PersonFace.Slot, _face.State);
    }
}
