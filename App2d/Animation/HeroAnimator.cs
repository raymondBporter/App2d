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
    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition = new(hero.Character.Skeleton);
    private SkeletonClip2D? _stance;
    private double _clock;
    private PlayerState _state;
    public Func<PlayerState, HeroFrame, PoseOverlay?>? EquipmentStance { private get; set; }

    public HeroMoves Moves => _director.Moves;
    public float Scale => hero.WorldUnitsPerModelUnit;
    public CharacterPose Pose { get; } = CharacterPose.Rest(hero.Character.Skeleton);
    public HeroFrame Frame { get; private set; }

    public void Step(PlayerState state, float dt)
    {
        _clock += dt;
        if (state.Weapons != _state.Weapons)
        {
            // A different grip must take effect immediately, even when equipping between ticks.
            ClearPose();
        }
        _state = state;
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
            _planted.Shift(state.GroundVelocity * dt / Scale);
        _director.ApplyState(state, hero.Feet(state.Position), _clock);
        var frame = _director.Frame();
        _history.Record(_clock, frame);
        Sample(_hitstop.Sample(_history, _clock, frame), dt);
    }

    // Only while gameplay is suspended (briefing or celebration). No combat tick competes with this clock.
    public void AdvancePresentation(float dt)
    {
        _clock += dt;
        _director.Advance(dt);
        Sample(_director.Frame(), dt);
    }

    private void Sample(HeroFrame frame, float dt)
    {
        var stance = _state.IsAlive ? EquipmentStance?.Invoke(_state, frame) : null;
        var changed = Frame.Key != frame.Key;
        if (Frame.Clip is not null && (changed || Frame.Overlay?.Clip != frame.Overlay?.Clip || _stance != stance?.Clip))
            _transition.Begin(frame.PropClip.Duration <= .3f ? .04f : .085f);
        _transition.Advance(dt);
        if (changed) _planted.Clear();
        Frame = frame;
        _stance = stance?.Clip;
        _planted.Sample(Pose, frame.Clip, Math.Max(0, frame.Seconds), frame.Repeat,
            hero.Feet(_state.Position), _state.Facing < 0, [frame.Overlay, stance],
            hold: frame.Planted, transition: _transition);
        Pose.Clock = _clock;
    }

    public void PresentContact(CombatDamage damage, EntityId2D playerId) => _hitstop.Present(damage, playerId, _clock);
    public void ResetContact() => _hitstop.Reset();
    public void PlayCelebrate() => _director.PlayCelebrate();

    public void PlayHit()
    {
        ResetContact();
        _director.PlayHit();
    }

    public void PlayDeath() => _director.PlayDeath();

    public void Reset()
    {
        _director.Reset();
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
