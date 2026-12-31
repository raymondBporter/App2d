using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;

namespace App2d.Animation;

public sealed partial class HeroDirector
{
    private CharacterPlayback? _finishing;
    internal CharacterPose GameplayPose => Animator.Pose;
    internal float Scale => worldUnitsPerModelUnit;
    internal Func<PlayerState, CharacterFrame, PoseOverlay?>? EquipmentStance { private get; set; }
    internal PoseOverlay? OtherShieldRest { get; set; }

    /// <summary>Sample the live pose once per simulation step. Guard, hurtboxes and weapon mounts use this pose.</summary>
    internal void Step(PlayerState state, Vector2f feet, float dt)
    {
        if (state.Weapons != State.Weapons) Animator.Reset();
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
            Animator.Carry(state.GroundVelocity * dt / Scale);
        ApplyState(state, feet, Clock + dt);
        Animator.Sample(_frame, dt, Clock, _position, State.Facing < 0 ? -1 : 1, [Stance(_frame), OtherShieldRest], CharacterPlayback.BlendTime(_frame.PropClip));
    }

    // A finishing step can already be showing recovery or the next buffered action.
    // Sample its outgoing contact separately so neither the new pose nor its transitions are disturbed.
    internal CharacterPose PoseForHit(AttackPlayback.Contact contact, HitWindow hit)
    {
        if (!contact.Clock.Complete) return GameplayPose;
        // Sample at strike if a long tick crossed the entire window, otherwise the last active time.
        var seconds = Math.Clamp(contact.Clock.PreviousClipTime, hit.Start, hit.Finish);
        var profile = contact.Profile;
        var mask = UseUpperBody(State, profile.Kind) ? PersonSkeleton.UpperBody : null;
        var frame = Locomotion(profile.Weapon, Clock).WithAction(profile.Timing.Action, seconds, mask);
        frame = moves.EquipHand(frame, State.Weapons.Left);
        _finishing ??= new(moves.Skeleton);
        _finishing.Sample(frame with { Planted = false }, 0, Clock, _position, contact.Facing < 0, [Stance(frame), OtherShieldRest]);
        return _finishing.Pose;
    }

    internal PoseOverlay? Stance(CharacterFrame frame) => State.IsAlive ? EquipmentStance?.Invoke(State, frame) : null;
}
