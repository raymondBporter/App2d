using App2d.Core;

namespace App2d.Simulation;

/// <summary>Something that happened during one tick of a <see cref="World"/>, for whoever draws it and plays its sounds. Positions are where it happened, even when its source moved later in the tick.</summary>
public abstract record WorldEvent;

public sealed record PlayerJumped : WorldEvent;
public sealed record PlayerAirJumped(Vector2f Position) : WorldEvent;
public sealed record PlayerLanded(float ImpactSpeed) : WorldEvent;
public sealed record PlayerStepped : WorldEvent;
public sealed record PlayerDamaged : WorldEvent;
public sealed record PlayerDied : WorldEvent;
public sealed record PlayerRespawned(Vector2f Position) : WorldEvent;
public sealed record PlayerAttacked(PlayerAttackKind2D Kind) : WorldEvent;
public sealed record GoalReached : WorldEvent;
public sealed record CheckpointActivated(long CheckpointId, int HitPoints, Vector2f Position) : WorldEvent;
/// <summary>A hit that was accepted: the target took the damage.</summary>
public sealed record DamageDealt(CombatDamage2D Damage) : WorldEvent;
/// <summary>A named moment of an enemy's action or of something it threw: a swing, a shot, an impact. Mostly sounds.</summary>
public sealed record EnemyCue(EntityId2D EnemyId, Vector2f Position, string Cue) : WorldEvent;

public enum PlayerAttackKind2D
{
    Melee, Downward, Shot
}

/// <summary>Something the player's sword, pistol or spells did.</summary>
public abstract record WeaponEvent2D(Vector2f Position) : WorldEvent;
public sealed record ChargeStarted2D(Vector2f Position) : WeaponEvent2D(Position);
public sealed record ChargeCancelled2D(Vector2f Position, float Progress) : WeaponEvent2D(Position);
public sealed record GunFired2D(Vector2f Position) : WeaponEvent2D(Position);
public sealed record ProjectileImpact2D(Vector2f Position, EntityId2D ProjectileId) : WeaponEvent2D(Position);
public sealed record SwordImpact2D(Vector2f Position) : WeaponEvent2D(Position);
public sealed record HealStarted2D(Vector2f Position) : WeaponEvent2D(Position);
public sealed record HealCancelled2D(Vector2f Position) : WeaponEvent2D(Position);
public sealed record HealCompleted2D(Vector2f Position, int Amount) : WeaponEvent2D(Position);
