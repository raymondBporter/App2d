using App2d.Core.Validation;

namespace App2d.Simulation.Player;

/// <summary>
/// Serializable player health and locomotion tuning, loaded through <see cref="GameResources"/> so constants live in one
/// inspectable definition that can be backed by C# or JSON.
/// </summary>
public sealed record PlayerTuning : IValidatable
{
    public int MaximumHealth { get; init; } = Roster.HeroHealth;
    public float RunSpeed { get; init; } = 430f;
    public float GuardSpeedMultiplier { get; init; } = .45f;
    public float LadderClimbSpeed { get; init; } = 180f;
    public float GroundAcceleration { get; init; } = 3_600f;
    public float AirAcceleration { get; init; } = 1_450f;
    public float Gravity { get; init; } = 1_900f;
    public float JumpSpeed { get; init; } = 760f;
    public float DownAttackBounceSpeed { get; init; } = 520f;
    public float AirJumpSpeedMultiplier { get; init; } = .6f;
    public int MaximumJumpCount { get; init; } = 2;
    public float CoyoteDuration { get; init; } = .11f;
    public float JumpBufferDuration { get; init; } = .12f;
    public float MaximumFallSpeed { get; init; } = 1_100f;
    public float WallJumpHorizontalSpeed { get; init; } = 380f;
    public float DashSpeed { get; init; } = 1_400f;
    public float DashDuration { get; init; } = .16f;
    public float DashCooldown { get; init; } = .35f;

    public Traversal CreateTraversal(Vector2f colliderSize, float colliderCenterOffsetX = 0f) =>
        new()
        {
            PlayerColliderSize = colliderSize,
            PlayerColliderCenterOffsetX = colliderCenterOffsetX,
            RunSpeed = RunSpeed,
            GuardSpeedMultiplier = GuardSpeedMultiplier,
            LadderClimbSpeed = LadderClimbSpeed,
            GroundAcceleration = GroundAcceleration,
            AirAcceleration = AirAcceleration,
            Gravity = Gravity,
            JumpSpeed = JumpSpeed,
            DownAttackBounceSpeed = DownAttackBounceSpeed,
            AirJumpSpeedMultiplier = AirJumpSpeedMultiplier,
            MaximumJumpCount = MaximumJumpCount,
            CoyoteDuration = CoyoteDuration,
            JumpBufferDuration = JumpBufferDuration,
            MaximumFallSpeed = MaximumFallSpeed,
            WallJumpHorizontalSpeed = WallJumpHorizontalSpeed,
            DashSpeed = DashSpeed,
            DashDuration = DashDuration,
            DashCooldown = DashCooldown,
        };

    public void Validate()
    {
        Ensure.Positive(MaximumHealth);
        Ensure.Positive(RunSpeed);
        Ensure.InRange(GuardSpeedMultiplier, .1f, 1f);
        Ensure.NonNegative(GroundAcceleration);
        Ensure.NonNegative(AirAcceleration);
        Ensure.NonNegative(CoyoteDuration);
        Ensure.NonNegative(JumpBufferDuration);
        Ensure.Positive(Gravity);
        Ensure.Positive(JumpSpeed);
        Ensure.Positive(MaximumJumpCount);
        Ensure.Positive(DashSpeed);
        Ensure.Positive(DashDuration);
        Ensure.Positive(DashCooldown);
        // Check against a standard 3-tile-tall player body to catch broken jump/grid ratios early.
        CreateTraversal(new(Traversal.DesignUnit * 2f, Traversal.DesignUnit * 9f)).ValidateScaleContract();
    }
}
