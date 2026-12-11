using App2d.Core;

namespace App2d.Simulation.Player;

/// <summary>Something the player launched, in flight.</summary>
public readonly record struct ShotState(EntityId2D Id, Vector2f Position, Vector2f Velocity, Vector2f Origin);

/// <summary>What the bow is doing this tick, for its sounds.</summary>
public readonly record struct BowState(bool IsCharging, float ChargeProgress, Vector2f LaunchPoint)
{
    public static BowState Empty => new(false, 0f, Vector2f.Zero);
}
