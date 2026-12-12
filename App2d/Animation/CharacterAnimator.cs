using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Timing;
using App2d.Core.Validation;

namespace App2d.Animation;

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

    private readonly CharacterPlayback _playback;
    private bool _fresh, _reversed;
    private SkeletonMask2D? _actionMask;
    private SkeletonClip2D _roleClip;
    private float _stride;

    public CharacterAnimator(Combatant character)
    {
        Character = character;
        _playback = new(character.Skeleton);
        // Preview idle without planting at the origin. The first step supplies the actual placement.
        _roleClip = Clip(Idle);
        _stride = MathF.Abs(_roleClip.Stride(character.Skeleton).X);
        Pose.Resample(_roleClip, 0);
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
    public double Clock => Pose.Clock;

    /// <summary>The character as the latest step left it. It is the same pose every step, sampled again in place.</summary>
    public CharacterPose Pose => _playback.Pose;
    public CharacterFrame Frame => _playback.Frame;
    public bool ActionComplete => Action is { } action && ActionTime >= action.Clip.Duration;

    /// <summary>Whether the role is playing: no action, or a masked one over it.</summary>
    public bool Locomoting => Action is null || _actionMask is not null;

    private SkeletonClip2D Clip(string role) => Character.Clip(role) ?? throw new InvalidOperationException($"'{Character.Name}' has no '{role}' clip.");

    /// <summary>Starts a known action. An optional moving mask lets a full-body clip play
    /// over locomotion without modifying the shared action.</summary>
    public bool TryStart(string action, SkeletonMask2D? movingMask = null)
    {
        if (Character.Action(action) is not { } found) return false;
        StartAction(found, movingMask);
        return true;
    }

    private void StartAction(CharacterAction found, SkeletonMask2D? movingMask)
    {
        _actionMask = found.Mask ?? movingMask;
        // A masked clip already has its own authored weight curve.
        if (found.Mask is null) _playback.Blend(CharacterPlayback.BlendTime(found.Clip));
        else if (Action is not null) _playback.Blend(ActionBlendSeconds);
        Action = found;
        ActionTime = PreviousActionTime = 0;
        ActionSequence++;
        _fresh = true;
        if (_actionMask is null) _playback.Lift();
    }

    /// <summary>Follow a gameplay clock instead of advancing by dt. A rewind starts a new
    /// play. Once movement frees the legs, keep them free for the rest of that play.</summary>
    internal void FollowAction(CharacterAction action, double progress, SkeletonMask2D? movingMask = null, bool restart = false)
    {
        var seconds = Reald.Clamp01(progress) * action.Clip.Duration;
        if (restart || !ReferenceEquals(Action, action) || seconds < ActionTime) StartAction(action, movingMask);
        else _actionMask ??= movingMask;
        // Gameplay already emitted its events. Sampling must not emit them a second time.
        SetActionTime(action, seconds, null);
    }

    private void SetActionTime(CharacterAction action, double seconds, List<CharacterEvent>? events)
    {
        PreviousActionTime = ActionTime;
        ActionTime = PlaybackClock.SampleTime(seconds, action.Clip.Duration, PlaybackEndMode.Hold);
        if (events is not null)
        {
            Cross(action.Clip, PreviousActionTime, ActionTime, false, _fresh, events, action.Name);
            foreach (var cue in action.Cues)
            {
                if (Crosses(cue.Seconds, PreviousActionTime, ActionTime, _fresh))
                    events.Add(new(cue.Name, true, cue.Sound, action.Name, ActionSequence));
            }
        }
        _fresh = false;
    }

    /// <summary>Returns to the role. A masked action leaves the gait and its anchors intact.</summary>
    public void EndAction()
    {
        if (Action is not { } action) return;
        var blend = action.Weight(ActionTime) > 1e-3f;
        Action = null;
        if (blend) _playback.Blend(RoleBlendSeconds);
        if (_actionMask is null)
        {
            _playback.Lift();
            RoleTime = 0;
        }
    }

    /// <summary>Plays a role from its start, even the one already playing, and ends any action. A clip that does not loop then holds its end.</summary>
    public void Play(string role, bool reversed = false)
    {
        StartRole(role, ActionBlendSeconds, reversed);
        Action = null;
    }

    private void StartRole(string role, float blendSeconds, bool reversed = false)
    {
        SetRole(role, Clip(role), 0, reversed);
        _playback.Blend(blendSeconds);
        _playback.Lift();
    }

    private void SetRole(string role, SkeletonClip2D clip, double seconds, bool reversed)
    {
        Role = role;
        RoleTime = seconds;
        _reversed = reversed;
        if (_roleClip == clip) return;
        _roleClip = clip;
        _stride = MathF.Abs(clip.Stride(Character.Skeleton).X);
    }

    /// <summary>The ground under the character moved; planted limbs ride with it.</summary>
    public void Carry(Vector2f delta) => _playback.Carry(delta);

    /// <summary>The character left the ground; planted limbs let go.</summary>
    public void Lift() => _playback.Lift();

    /// <summary>
    /// Advances one step and poses the character at <paramref name="position"/>. <paramref name="groundDistance"/> is how far
    /// it moved along the ground this step. <paramref name="hold"/> freezes the role where it is.
    /// <paramref name="attachmentState"/> can override a state selected by the clip.
    /// Equipment layers follow the action. Set planted to false in flight to release all contacts.
    /// </summary>
    public void Step(
        float dt,
        Vector2f position,
        int facing,
        string role,
        float groundDistance,
        bool hold,
        List<CharacterEvent> events,
        (string Slot, string State)? attachmentState = null,
        bool planted = true,
        ReadOnlySpan<PoseOverlay?> equipment = default)
    {
        if (Action is { } action) SetActionTime(action, ActionTime + dt, events);
        if (Locomoting)
        {
            if (role != Role) StartRole(role, RoleBlendSeconds);
            if (!hold)
            {
                var clip = _roleClip;
                var advance = clip.Loop && _stride > 1e-4f ? groundDistance / _stride * clip.Duration : dt;
                var from = RoleTime;
                var to = RoleTime + advance;
                Cross(clip, from, to, clip.Loop, from == 0, events, null);
                RoleTime = clip.Loop ? to : Math.Min(to, clip.Duration);
            }
        }

        var frame = new CharacterFrame(Role, _roleClip, RoleTime, _roleClip.Loop, Planted: planted, ReverseMotion: _reversed);
        Sample(Compose(frame), dt, Clock + dt, position, facing, equipment);
        if (attachmentState is { } state) Character.ApplyAttachmentState(Pose, state.Slot, state.State);
    }

    /// <summary>Combine the selected role with the current action before any presentation delay.</summary>
    internal CharacterFrame Compose(CharacterFrame role, double presentationProgress = 0)
    {
        if (Locomoting) SetRole(role.Key, role.Clip, role.Seconds, role.ReverseMotion);
        if (Action is not { } active) return role;
        var seconds = Math.Min(ActionTime + presentationProgress * active.Clip.Duration, active.Clip.Duration);
        return role.WithAction(active, seconds, _actionMask);
    }

    internal void Sample(CharacterFrame frame, float dt, double clock, Vector2f position, int facing,
        ReadOnlySpan<PoseOverlay?> equipment, float blendSeconds = 0)
    {
        Facing = facing;
        _playback.Sample(frame, dt, clock, position, facing < 0, equipment, blendSeconds);
    }

    internal void Reset()
    {
        Play(Idle);
        ActionTime = PreviousActionTime = 0;
        ActionSequence = 0;
        _playback.Reset();
        Pose.Clock = 0;
    }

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
        if (clip.Markers.Length == 0 || to < from) return;
        // A fresh action owns time zero, even if the first update only places the pose.
        // A stationary role can stay at zero for many ticks and reports on its first advance.
        if (to == from && (action is null || !inclusiveStart)) return;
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

/// <summary>A wince is independent of whether the hit interrupts the current action.</summary>
internal struct DamageExpression
{
    private float _remaining;

    public void Wince(float seconds) => _remaining = seconds;
    public void Tick(float dt) => _remaining = MathF.Max(0, _remaining - dt);
    public readonly string? State(bool alive) => !alive ? "knocked-out" : _remaining > 0 ? "hurt" : null;
}

/// <summary>
/// How a character reacts to being hit. Whoever deals damage says when; the character's "hit" and "death" clips say what it
/// looks like. A hit ends the action and staggers the character for the length of the hit clip, or a given time without
/// one; while staggered it should not be steered, so a knockback carries. Death plays once and holds its last frame.
/// </summary>
public sealed class CharacterReaction(float staggerSeconds = .3f)
{
    private DamageExpression _damage;
    public float Stagger { get; private set; }
    public bool Staggered => Stagger > 0;

    /// <summary>A hit can show on the face even during an action that cannot be interrupted.</summary>
    public void Wince(float seconds) => _damage.Wince(seconds);

    public (string Slot, string State)? Expression(bool alive) =>
        _damage.State(alive) is { } state ? (PersonFace.Slot, state) : null;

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

    /// <summary>Advances the wince and stagger timers. True on the step the stagger ends.</summary>
    public bool Tick(float dt)
    {
        _damage.Tick(dt);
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
