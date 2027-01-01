using App2d.Core.Mathematics.Transforms;

namespace App2d.Simulation.Player;

/// <summary>
/// An immutable observation of a person. Contains no live simulation objects.
/// This is a client view, not a complete checkpoint for rollback.
/// </summary>
public readonly record struct PlayerState(
    Vector2f Position,
    Vector2f LinearVelocity,
    float Facing,
    int HitPoints,
    int MaximumHitPoints,
    float InvulnerabilitySeconds,
    float LandingSpeedThisFrame,
    int BalanceDirection,
    bool IsGrounded,
    bool IsWallGripping,
    bool IsDashing,
    bool IsClimbingLadder,
    bool IsSustainingJump,
    float JumpPower,
    bool IsDrawingBow)
{
    public static PlayerState Empty { get; } = new();

    public PlayerState()
        : this(default, default, 0f, 0, 0, 0f, 0f, 0, false, false, false, false, false, 0f, false) { }

    public AttackState Action { get; init; }
    public WeaponLoadout Weapons { get; init; }
    public WeaponId DrawingWeapon { get; init; }
    public float DrawProgress { get; init; }
    public SpellState Spells { get; init; } = SpellState.Empty;
    public bool IsGuarding { get; init; }
    public bool IsMounted { get; init; }
    /// <summary>Whether the player has died and is roaming as a ghost looking for a resurrect shrine.</summary>
    public bool IsGhost { get; init; }
    /// <summary>Where the hips rest on the mount, in world units. Only while <see cref="IsMounted"/>.</summary>
    public Vector2f Seat { get; init; }

    /// <summary>The person's world placement and horizontal mirror as a similarity transform.</summary>
    public Similarity2D Pose => Similarity2D.FromTranslation(Position, Facing < 0f);

    /// <summary>The velocity of the ground under the person, in pixels per second: a moving platform's, else zero.</summary>
    public Vector2f GroundVelocity { get; init; }
    public bool IsAlive => HitPoints > 0;
}
