using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>A resolved action. A buffered press keeps its timing, weapon and geometry together.</summary>
internal abstract record AttackProfile(ActionTiming Timing, WeaponId Weapon, AttackKind Kind, float InputBufferSeconds);

internal sealed record MeleeAttackProfile(ActionTiming Timing, WeaponId Weapon, AttackKind Kind,
    ActionWindow Damage, float InputBufferSeconds, Shape2D Shape, Vector2f Offset, string Group, ImpactKind Impact)
    : AttackProfile(Timing, Weapon, Kind, InputBufferSeconds);

internal sealed record ThrowProfile(ActionTiming Timing, WeaponId Weapon, float Release, Vector2f LaunchPoint)
    : AttackProfile(Timing, Weapon, AttackKind.Throw, Timing.Duration);

/// <summary>One clock and one pending press for the player's swings, punches and throws.</summary>
internal sealed class AttackPlayback
{
    private (AttackProfile Profile, float Facing)? _queued;
    private float _facing;

    public AttackProfile? Profile { get; private set; }
    public int AttackId { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public float SinceEnd { get; private set; } = float.PositiveInfinity;
    public bool IsInProgress => Profile is { } profile && ElapsedSeconds < profile.Timing.Duration;

    // The step can finish one action and start another. Contacts still belong to the action that made them.
    public readonly record struct Contact(MeleeAttackProfile Profile, int Sequence, float Facing);
    public Contact? Hit { get; private set; }
    public ThrowProfile? Released { get; private set; }

    public AttackState CaptureActionState() => IsInProgress && Profile is { } profile
        ? new(profile.Kind, ElapsedSeconds, profile.Timing.Duration, profile.Timing.Action.Name, profile.Weapon)
        : default;

    public bool TryStart(AttackProfile next, float facing)
    {
        if (IsInProgress && Profile is { } current)
        {
            // Decide on the press. A large finishing step cannot expire an accepted input.
            if (current.Timing.Duration - ElapsedSeconds <= current.InputBufferSeconds) _queued = (next, facing);
            return false;
        }

        Start(next, facing);
        return true;
    }

    /// <summary>Returns true when a buffered action starts.</summary>
    public bool Update(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        Hit = null;
        Released = null;
        if (!IsInProgress || Profile is not { } current)
        {
            SinceEnd += deltaSeconds;
            return false;
        }

        var previous = ElapsedSeconds;
        ElapsedSeconds = Math.Min(current.Timing.Duration, previous + deltaSeconds);
        switch (current)
        {
            case MeleeAttackProfile swing when swing.Damage.Active(previous, ElapsedSeconds):
                Hit = new(swing, AttackId, _facing);
                break;
            case ThrowProfile toss when previous < toss.Release && ElapsedSeconds >= toss.Release:
                Released = toss;
                break;
        }

        if (IsInProgress || _queued is not { } next) return false;
        Start(next.Profile, next.Facing);
        return true;
    }

    public void Cancel()
    {
        Profile = null;
        _queued = null;
        Hit = null;
        Released = null;
        ElapsedSeconds = 0;
        SinceEnd = float.PositiveInfinity;
    }

    private void Start(AttackProfile next, float facing)
    {
        Profile = next;
        _facing = facing;
        _queued = null;
        AttackId++;
        ElapsedSeconds = SinceEnd = 0;
    }
}
