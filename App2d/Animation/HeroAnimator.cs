using App2d.Cast.Skeletons;
using App2d.Simulation.Player;
using App2d.Core;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Simulation.Combat;

namespace App2d.Animation;

/// <summary>One live pose per player. Equipment contributes a stance and reads the same pose as the view.</summary>
internal sealed class HeroAnimator(HeroCombat hero, float hardLandingSpeed)
{
    private readonly HeroFrameHistory _history = new();
    private readonly HeroHitstop _hitstop = new(Hitstop.Curve);
    private readonly HeroDirector _director = new(new(hero.Character), hero.WorldUnitsPerModelUnit)
    {
        HardLandingSpeed = hardLandingSpeed
    };
    private readonly HeroAttachmentReactions _face = new();
    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition = new(hero.Character.Skeleton);
    private SkeletonClip2D? _stance;

    public Func<PlayerState, HeroFrame, PoseOverlay?>? EquipmentStance { private get; set; }

    public HeroMoves Moves => _director.Moves;
    public float Scale => hero.WorldUnitsPerModelUnit;
    public CharacterPose Pose { get; } = CharacterPose.Rest(hero.Character.Skeleton);
    public HeroFrame Frame { get; private set; }

    public void Step(PlayerState state, float dt)
    {
        if (state.Weapons != _director.State.Weapons)
        {
            // A different grip must take effect immediately, even when equipping between ticks.
            ClearPose();
        }
        if (state.LandingSpeedThisFrame > 0 && state.LandingSpeedThisFrame >= _director.HardLandingSpeed)
            _face.Land();
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
            _planted.Shift(state.GroundVelocity * dt / Scale);
        _director.ApplyState(state, hero.Feet(state.Position), _director.Clock + dt);
        var frame = _director.Frame();
        _history.Record(_director.Clock, frame);
        Sample(_hitstop.Sample(_history, _director.Clock, frame), dt);
    }

    // Only while gameplay is suspended (briefing or celebration). No combat tick competes with this clock.
    public void AdvancePresentation(float dt)
    {
        _director.Advance(dt);
        Sample(_director.Frame(), dt);
    }

    private void Sample(HeroFrame frame, float dt)
    {
        var state = _director.State;
        var stance = state.IsAlive ? EquipmentStance?.Invoke(state, frame) : null;
        var changed = Frame.Key != frame.Key;
        if (Frame.Clip is not null && (changed || Frame.Overlay?.Clip != frame.Overlay?.Clip || _stance != stance?.Clip))
            _transition.Begin(frame.PropClip.Duration <= .3f ? .04f : .085f);
        _transition.Advance(dt);
        if (changed) _planted.Clear();
        Frame = frame;
        _stance = stance?.Clip;
        _planted.Sample(Pose, frame.Clip, Math.Max(0, frame.Seconds), frame.Repeat,
            hero.Feet(state.Position), state.Facing < 0, [frame.Overlay, stance],
            hold: frame.Planted, transition: _transition);
        // Falling starts with the clip's expression, then escalates with time in the air.
        var authored = Pose.AttachmentState(PersonFace.Slot);
        _face.Update(state, dt, authored, falling: frame.Key == HeroMoves.Fall && frame.Overlay is null);
        Pose.SetAttachmentState(PersonFace.Slot, _face.State);
        Pose.Clock = _director.Clock;
    }

    public void PresentContact(CombatDamage damage, EntityId2D playerId) => _hitstop.Present(damage, playerId, _director.Clock);
    public void ResetContact() => _hitstop.Reset();

    public void PlayCelebrate()
    {
        _director.PlayCelebrate();
        _face.Celebrate();
    }

    public void PlayHit()
    {
        ResetContact();
        _director.PlayHit();
        _face.Hit();
    }

    public void PlayDeath() => _director.PlayDeath();

    public void Reset()
    {
        _director.Reset();
        _face.Reset();
        ClearPose();
    }

    private void ClearPose()
    {
        Frame = default;
        _stance = null;
        _planted.Clear();
        _transition.Clear();
        ResetContact();
        _history.Clear();
    }
}
