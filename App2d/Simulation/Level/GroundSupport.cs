using App2d.Core.Physics;

namespace App2d.Simulation.Level;

/// <summary>What a body stands on, read from the last physics step's contacts.</summary>
public static class GroundSupport
{
    /// <summary>How upward a contact normal must point to count as ground rather than a wall.</summary>
    public const float MinimumNormalY = 0.55f;

    internal static RigidBody2D? SupportingBody(PhysicsContact2D contact, RigidBody2D body) =>
        contact.First == body && contact.Geometry.Normal.Y >= MinimumNormalY ? contact.Second
        : contact.Second == body && -contact.Geometry.Normal.Y >= MinimumNormalY ? contact.First
        : null;

    /// <summary>
    /// The velocity of the fastest-rising support touching <paramref name="body"/> from below (a moving platform's; terrain
    /// is still), or null when nothing supports it.
    /// </summary>
    public static Vector2f? Velocity(IReadOnlyList<PhysicsContact2D> contacts, RigidBody2D body, Func<RigidBody2D, bool> canSupport)
    {
        Vector2f? support = null;
        // By index: a list seen through its interface would allocate an enumerator on every question.
        for (var index = 0; index < contacts.Count; index++)
        {
            var other = SupportingBody(contacts[index], body);
            if (other is not null && canSupport(other) && (support is not { } best || other.LinearVelocity.Y > best.Y))
            {
                support = other.LinearVelocity;
            }
        }
        return support;
    }
}
