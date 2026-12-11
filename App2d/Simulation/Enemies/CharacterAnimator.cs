using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Validation;
using SharpDX.DirectWrite;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Simulation.Enemies;

/// <summary>Something an animator passed while stepping: a clip's marker, or one of an action's cues.</summary>
public readonly record struct CharacterEvent(string Name, bool IsCue, string? Sound, string? Action, int Sequence);

/// <summary>
/// The animation of one character in play: which role it is in and how far through, the action it is taking, and its pose.
/// It never moves the character; whoever does tells it each step where the character is and how far it went. A walk advances
/// by the ground actually covered over the clip's stride, so feet keep pace with the body. A masked action plays over the
/// role underneath, which keeps its own time and its planted feet. Every marker and cue is reported by the step that passes it.
/// It keeps one <see cref="Pose"/> and samples into it every step, so stepping allocates nothing.
/// </summary>
public sealed class CharacterAnimator
{
    public const string Idle = "idle";
    public const string Walk = "walk";
    public const string Run = "run";
    public const string Hit = "hit";
    public const string Death = "death";
    public const string Attack = "attack";
    public const string Launch = "launch";
    public const string Charge = "charge";
    public const string ChargeWindup = "charge-windup";
    public const string ChargeRush = "charge-rush";
    public const string ChargeBrake = "charge-brake";

    public const float RoleBlendSeconds = .1f; 
    public const float ActionBlendSeconds = .06f;


    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition;
    private readonly AttachmentAnimator _attachments;
    private ClipPlayback _actionPlayback;
    private bool _fresh, _reversed;

    public CharacterAnimator(Combatant character)
    {
        Character = character;
        _transition = new(character.Skeleton);
        _attachments = new(character);
        Pose = CharacterPose.Rest(character.Skeleton);
        _planted.Sample(Pose, Clip(Idle), 0, true, Similarity2D.Identity, transition: _transition);
        _attachments.Sample(Pose);
    }

    public Combatant Character { get; }
    public string Role { get; private set; } = Idle;
    public double RoleTime { get; private set; }
    public CharacterAction? Action { get; private set; }
    public double ActionTime { get; private set; }

    /// <summary>The action's time before the latest step, so a hit shorter than the step is not missed.</summary>
    public double PreviousActionTime { get; private set; }
    
    /// <summary>Goes up each time an action starts; a hit is counted once per target for each value.</summary>
    public int ActionSequence { get; private set; }
    public int Facing { get; private set; } = 1;
    
    /// <summary>Time since the character was made, independent of the role or action.</summary>
    public double Clock { get; private set; }

    /// <summary>The character as the latest step left it. It is the same pose every step, sampled again in place.</summary>
    public CharacterPose Pose { get; }
    public bool ActionComplete => Action is { } action && ActionTime >= action.Clip.Duration;

    /// <summary>Whether the role is playing: no action, or a masked one over it.</summary>
    public bool Locomoting => Action is null || Action.Mask is not null;

    private SkeletonClip2D Clip(string role) => Character.Clip(role) ?? throw new InvalidOperationException($"'{Character.Name}' has no '{role}' clip.");

    public bool PlayAnimation(string name, string? slot = null, AttachmentPlayMode? mode = null, float blendSeconds = .08f) =>
        _attachments.PlayAnimation(name, slot, mode, blendSeconds);

    public void StopAnimations(string slot, float fadeSeconds = 0) => _attachments.StopAnimations(slot, fadeSeconds);

    /// <summary>Starts an action the character has. One it does not have is refused.</summary>
    public bool TryStart(string action)
    {
        if (Character.Action(action) is not { } found) return false;
        _actionPlayback = found.Playback;
        if (found.Mask is null || Action is not null) _transition.Begin(ActionBlendSeconds);
        Action = found;
        ActionTime = PreviousActionTime = 0;
        ActionSequence++;
        _fresh = true;
        if (found.Mask is null) _planted.Clear();
        return true;
    }

    /// <summary>Ends the action, finished or not, and returns to the role with nothing planted.</summary>
    public void EndAction()
    {
        if (Action is not { } action) return;
        var blend = _actionPlayback.WeightAt(ActionTime) > 1e-3f;
        Action = null;
        if (blend) _transition.Begin(RoleBlendSeconds);
        if (action.Mask is null)
        {
            _planted.Clear();
            RoleTime = 0;
        }
    }

    /// <summary>Plays a role from its start, even the one already playing, and ends any action. A clip that does not loop then holds its end.</summary>
    public void Play(string role, bool reversed = false)
    {
        Clip(role);
        _transition.Begin(ActionBlendSeconds);
        Action = null;
        Role = role;
        RoleTime = 0;
        _planted.Clear();
        _reversed = reversed;
    }

    /// <summary>The ground under the character moved; planted limbs ride with it.</summary>
    public void Carry(Vector2f delta) => _planted.Shift(delta);

    /// <summary>The character left the ground; planted limbs let go.</summary>
    public void Lift() => _planted.Clear();

    /// <summary>
    /// Advances one step and poses the character at <paramref name="position"/>. <paramref name="groundDistance"/> is how far
    /// it moved along the ground this step. <paramref name="hold"/> freezes the role where it is.
    /// <paramref name="attachmentState"/> can override a state selected by the clip.
    /// </summary>
    public void Step(
        float dt,
        Vector2f position,
        int facing,
        string role,
        float groundDistance,
        bool hold,
        List<CharacterEvent> events,
        (string Slot, string State)? attachmentState = null)
    {
        Facing = facing;
        Clock += dt;
        if (Action is { } action)
        {
            PreviousActionTime = ActionTime;
            var from = ActionTime;
            var to = _actionPlayback.TimeAt(ActionTime + dt);
            Cross(action.Clip, from, to, false, _fresh, events, action.Name);
            foreach (var cue in action.Cues)
            {
                if (Crosses(cue.Seconds, from, to, _fresh)) events.Add(new(cue.Name, true, cue.Sound, action.Name, ActionSequence));
            }
            ActionTime = to;
            _fresh = false;
        }
        if (Locomoting)
        {
            if (role != Role)
            {
                Clip(role);
                _transition.Begin(RoleBlendSeconds);
                Role = role;
                RoleTime = 0;
                _planted.Clear();
                _reversed = false;
            }
            var clip = Clip(Role);
            if (!hold)
            {
                var stride = MathF.Abs(clip.Stride(Character.Skeleton).X);
                var advance = clip.Loop && stride > 1e-4f ? groundDistance / stride * clip.Duration : dt;
                var from = RoleTime;
                var to = RoleTime + advance;
                Cross(clip, from, to, clip.Loop, from == 0, events, null);
                RoleTime = clip.Loop ? to : Math.Min(to, clip.Duration);
            }
        }

        _transition.Advance(dt);
        if (Action is { Mask: null } whole)
        {
            _planted.Sample(Pose, whole.Clip, ActionTime, false, position, Facing < 0, transition: _transition);
        }
        else
        {
            _planted.Sample(Pose, Clip(Role), RoleTime, Clip(Role).Loop, position, Facing < 0,
                Action is { Mask: { } mask } masked ? new(masked.Clip, ActionTime, mask, _actionPlayback.WeightAt(ActionTime)) : null,
                _reversed, transition: _transition);
        }
        if (attachmentState is { } state && Character.HasAttachmentState(state.Slot, state.State)) Pose.SetAttachmentState(state.Slot, state.State);
        Pose.Clock = Clock;
        _attachments.Sample(Pose);
    }

    /// <summary>The hits open at any moment of the latest step.</summary>
    /// <summary>Fills a list with the hits open during the last step, replacing what it held. Unlike the sequence, it allocates nothing.</summary>
    public void ActiveHits(List<HitWindow> open)
    {
        open.Clear();
        if (Action is not { } action) return;
        foreach (var hit in action.Hits)
        {
            if (hit.Active(PreviousActionTime, ActionTime)) open.Add(hit);
        }
    }

    public IEnumerable<HitWindow> ActiveHits()
    {
        if (Action is not { } action) yield break;
        foreach (var hit in action.Hits)
        {
            if (hit.Active(PreviousActionTime, ActionTime)) yield return hit;
        }
    }

    private static bool Crosses(double time, double from, double to, bool inclusiveStart) =>
        NumericValidation.IsInRange(time, from, to, inclusiveStart ? RangeBounds.Closed : RangeBounds.OpenClosed);

    /// <summary>Reports the markers passed in (from, to], and one at the very start of a fresh play. A looping clip reports every cycle passed.</summary>
    private void Cross(SkeletonClip2D clip, double from, double to, bool loop, bool inclusiveStart, List<CharacterEvent> events, string? action)
    {
        if (clip.Markers.Length == 0 || to <= from) return;
        var duration = loop ? clip.Duration : 0;
        for (var cycle = loop ? Math.Floor(from / duration) : 0; cycle * duration <= to; cycle++)
        {
            foreach (var marker in clip.Markers)
            {
                var time = cycle * duration + marker.Time;
                if (Crosses(time, from, to, inclusiveStart)) events.Add(new(marker.Name, false, null, action, ActionSequence));
            }
            if (!loop) break;
        }
    }
}

/// <summary>
/// How a character reacts to being hit. Whoever deals damage says when; the character's "hit" and "death" clips say what it
/// looks like. A hit ends the action and staggers the character for the length of the hit clip, or a given time without
/// one; while staggered it should not be steered, so a knockback carries. Death plays once and holds its last frame.
/// </summary>
public sealed class CharacterReaction(float staggerSeconds = .3f)
{
    public float Stagger { get; private set; }
    public bool Staggered => Stagger > 0;

    public void Hit(CharacterAnimator animator, int incomingDirection = 0)
    {
        animator.EndAction();
        var clip = animator.Character.Clip(CharacterAnimator.Hit);
        Stagger = clip?.Duration ?? staggerSeconds;
        if (clip is not null) animator.Play(CharacterAnimator.Hit, incomingDirection * animator.Facing > 0);
    }

    public void Die(CharacterAnimator animator, int incomingDirection = 0)
    {
        animator.EndAction();
        Stagger = 0;
        if (animator.Character.Clip(CharacterAnimator.Death) is not null) animator.Play(CharacterAnimator.Death, incomingDirection * animator.Facing > 0);
    }

    /// <summary>Counts the stagger down. True on the step it ends.</summary>
    public bool Tick(float dt)
    {
        if (!Staggered) return false;
        Stagger = MathF.Max(0, Stagger - dt);
        return !Staggered;
    }

    /// <summary>The role to play instead of moving about: death when dead, hit while staggered, if the character has the clip.</summary>
    public string? Role(Character character, bool alive)
    {
        var role = !alive ? CharacterAnimator.Death : Staggered ? CharacterAnimator.Hit : null;
        return role is not null && character.Clip(role) is not null ? role : null;
    }
}
