using App2d.Animation;

namespace App2d.Simulation.Player;

/// <summary>
/// Authoritative action phase. Duration is gameplay time; a completed shot retains
/// its elapsed age so presentation can finish authored recoil independently.
/// A zero duration denotes no observed action. <see cref="Swing"/> names the authored entity action a sword swing plays
/// (the attack, or the combo swing it chained to): gameplay decides it, and the drawing plays that action's clip.
/// </summary>
public readonly record struct AttackState(AttackKind Kind, float ElapsedSeconds, float DurationSeconds, string? Swing, WeaponId Weapon)
{
    public AttackState(AttackKind kind, float elapsedSeconds, float durationSeconds, string? swing = null)
        : this(kind, elapsedSeconds, durationSeconds, swing, WeaponId.Sword)
    {
    }

    // Present for actions advanced by gameplay. Shots and manually supplied states use their own duration.
    internal ActionClock Clock { get; init; }

    public bool IsActive => Clock.Action is not null ? !Clock.Complete : DurationSeconds > 0f && ElapsedSeconds < DurationSeconds;
}
