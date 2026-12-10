using App2d.Core.Validation;

namespace App2d.Core.Physics;

/// <summary>
/// Shared contact and substance properties for rigid bodies. Orientation-dependent traversal rules such as one-way
/// blocking normals stay on the surface or placement so the same material applies to crates, ramps and lifts alike.
/// </summary>
public sealed record PhysicsMaterial2D : IValidatable
{
    public static PhysicsMaterial2D Stone { get; } = new() { Friction = .6f, Restitution = .05f, Density = 2.4f };
    public static PhysicsMaterial2D Wood { get; } = new() { Friction = .45f, Restitution = .15f, Density = .7f };
    public static PhysicsMaterial2D Metal { get; } = new() { Friction = .35f, Restitution = .2f, Density = 7.8f };
    public static PhysicsMaterial2D Ice { get; } = new() { Friction = .03f, Restitution = .05f, Density = .92f };
    public static PhysicsMaterial2D Rubber { get; } = new() { Friction = .8f, Restitution = .75f, Density = 1.1f };
    public static PhysicsMaterial2D Platform { get; } = new() { Friction = 0f, Restitution = 0f, TransfersContactMotion = true };

    public float Friction { get; init; } = .4f;
    public float Restitution { get; init; } = .15f;
    public float Density { get; init; } = 1f;
    public bool TransfersContactMotion { get; init; }

    public void Validate()
    {
        Ensure.NonNegative(Friction, nameof(Friction));
        Ensure.InRange(Restitution, 0f, 1f, nameof(Restitution));
        Ensure.Positive(Density, nameof(Density));
    }

    public void ApplyTo(RigidBody2D body)
    {
        Ensure.ThrowIfNull(body);
        Validate();
        body.Friction = Friction;
        body.Restitution = Restitution;
        body.TransfersContactMotion = TransfersContactMotion;
    }
}
