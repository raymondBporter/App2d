using App2d.Core;
using App2d.Core.Physics;

namespace App2d.Simulation.Combat;

public interface ICombatant
{
    EntityId2D Id { get; }
    RigidBody2D Body { get; }
    Vector2f Position => Body.Position;
    Health Health { get; }
    Faction Faction { get; }
    bool IsAlive { get; }

    bool CanBeHit => IsAlive;
    bool TakeDamage(int damage, Vector2f knockback, bool preserveCast = false);

    /// <summary>Whether its guard faces a blow coming from <paramref name="from"/>. Only asked when the blow touches a guard collider of its own.</summary>
    bool GuardFaces(Vector2f from) => false;

    /// <summary>Its guard took a blow, at <paramref name="position"/>.</summary>
    void OnBlocked(Vector2f position)
    {
    }
}
