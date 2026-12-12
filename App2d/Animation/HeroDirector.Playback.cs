using App2d.Cast.Skeletons;
using App2d.Simulation.Player;
using App2d.Core;
using App2d.Core.Characters;
using App2d.Simulation.Combat;

namespace App2d.Animation;

public sealed partial class HeroDirector
{
    private readonly HeroFrameHistory _history = new();
    private readonly HeroHitstop _hitstop = new(Hitstop.Curve);
    private readonly HeroAttachmentReactions _face = new();

    internal float Scale => worldUnitsPerModelUnit;
    internal Func<PlayerState, CharacterFrame, PoseOverlay?>? EquipmentStance { private get; set; }

    /// <summary>Translate player state into animation requests and present the resulting frame.</summary>
    internal void Step(PlayerState state, Vector2f feet, float dt)
    {
        if (state.Weapons != State.Weapons)
        {
            // An equipment change takes effect immediately, even between ticks.
            Animator.Reset();
            ResetContact();
            _history.Clear();
        }
        if (state.LandingSpeedThisFrame > 0 && state.LandingSpeedThisFrame >= HardLandingSpeed)
            _face.Land();
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
            Animator.Carry(state.GroundVelocity * dt / Scale);
        ApplyState(state, feet, Clock + dt);
        _history.Record(Clock, _frame);
        Sample(_hitstop.Sample(_history, Clock, _frame), dt);
    }

    // Only while gameplay is suspended (briefing or celebration).
    internal void AdvancePresentation(float dt)
    {
        Advance(dt);
        Sample(_frame, dt);
    }

    private void Sample(CharacterFrame frame, float dt)
    {
        var stance = State.IsAlive ? EquipmentStance?.Invoke(State, frame) : null;
        Animator.Sample(frame, dt, Clock, _position, State.Facing < 0 ? -1 : 1, [stance], CharacterPlayback.BlendTime(frame.PropClip));
        var pose = Animator.Pose;
        // Falling starts with the clip's expression, then escalates with time in the air.
        var authored = pose.AttachmentState(PersonFace.Slot);
        _face.Update(State, dt, authored, falling: frame.Key == HeroMoves.Fall && frame.Overlay is null);
        Animator.Character.ApplyAttachmentState(pose, PersonFace.Slot, _face.State);
    }

    internal void PresentContact(CombatDamage damage, EntityId2D playerId) => _hitstop.Present(damage, playerId, Clock);
    internal void ResetContact() => _hitstop.Reset();
}
