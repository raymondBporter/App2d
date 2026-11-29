using App2d.Core;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>A pistol bolt in flight.</summary>
public readonly record struct ProjectileState2D(EntityId2D Id, Vector2f Position, Vector2f Velocity, Vector2f Origin);

/// <summary>What the pistol is doing this tick, for drawing it.</summary>
public readonly record struct WeaponState2D(bool IsCharging, float ChargeProgress, Vector2f MuzzlePosition, ImmutableArray<ProjectileState2D> Projectiles)
{
    public static WeaponState2D Empty => new(false, 0f, Vector2f.Zero, []);
}

