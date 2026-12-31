using App2d.Core;
using App2d.Simulation.Player;

namespace App2d.Simulation.Combat;

public readonly record struct CombatDamage(EntityId2D TargetId, Faction Faction, Vector2f Position, bool WasKilled)
{
    public CombatContact? Contact { get; init; }
}

public enum ImpactKind
{
    Generic, Sword
}

/// <summary>A confirmed strike. Position is inside the overlapping hurt region, before the reaction changes its pose.</summary>
public readonly record struct CombatContact(EntityId2D AttackerId, Vector2f Position, Vector2f Direction, ImpactKind Kind)
{
    public WeaponId Weapon { get; init; }
}
