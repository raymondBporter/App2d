using App2d.Core;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>A player projectile in flight.</summary>
public readonly record struct BulletState(EntityId2D Id, Vector2f Position, Vector2f Velocity, Vector2f Origin);

/// <summary>What the pistol is doing this tick, for drawing it.</summary>
public readonly record struct GunState(bool IsCharging, float ChargeProgress, Vector2f MuzzlePosition, ImmutableArray<BulletState> Projectiles)
{
    public static GunState Empty => new(false, 0f, Vector2f.Zero, []);
}

