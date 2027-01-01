using App2d.Core;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Simulation;

/// <summary>Something that happened during one tick of a <see cref="World"/>, for whoever draws it and plays its sounds. Positions are where it happened, even when its source moved later in the tick.</summary>
public abstract record WorldEvent;

public sealed record PlayerJumped : WorldEvent;
public sealed record PlayerAirJumped(Vector2f Position) : WorldEvent;
public sealed record PlayerLanded(float ImpactSpeed) : WorldEvent;
public sealed record PlayerStepped : WorldEvent;
public sealed record PlayerDamaged : WorldEvent;
public sealed record PlayerBlocked(Vector2f Position) : WorldEvent
{
    public WeaponId Weapon { get; init; }
}
public sealed record PlayerDied : WorldEvent;
public sealed record PlayerResurrected(Vector2f Position) : WorldEvent;
public sealed record PlayerMounted(Vector2f Position) : WorldEvent;
public sealed record PlayerDismounted(Vector2f Position) : WorldEvent;
public sealed record PlayerRespawned(Vector2f Position) : WorldEvent;
public sealed record CheckpointActivated(long CheckpointId, int HitPoints, Vector2f Position) : WorldEvent;
/// <summary>A hit that was accepted: the target took the damage.</summary>
public sealed record DamageDealt(CombatDamage Damage) : WorldEvent;
public sealed record EnemyAttackStarted(string EnemyKey, Vector2f Position) : WorldEvent;
/// <summary>A named moment of an enemy's action or of something it threw: a swing, a shot, an impact. Mostly sounds.</summary>
public sealed record EnemyCue(EntityId2D EnemyId, Vector2f Position, string Cue) : WorldEvent;

public enum AttackKind
{
    Melee, Downward, Shot, Punch, Throw
}

/// <summary>Something the player's weapons or either side's spells did.</summary>
public abstract record WeaponEvent(Vector2f Position) : WorldEvent;
public sealed record PlayerActionSound(Vector2f Position, string Sound) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; }
}
public sealed record ChargeStarted(Vector2f Position) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; } = WeaponId.Bow;
}
public sealed record ChargeCancelled(Vector2f Position, float Progress) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; } = WeaponId.Bow;
}
public sealed record ArrowShot(Vector2f Position) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; } = WeaponId.Bow;
}
/// <summary>Something thrown left the hand.</summary>
public sealed record WeaponThrown(Vector2f Position) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; }
}
/// <summary>An arrow, bolt, or thrown item ended its flight; a pointed one sticks, another knocks.</summary>
public sealed record ShotLanded(Vector2f Position, bool Pointed) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; }
}
public sealed record SwordImpact(Vector2f Position) : WeaponEvent(Position)
{
    public WeaponId Weapon { get; init; }
}
public sealed record HealStarted(Vector2f Position) : WeaponEvent(Position)
{
    public SpellId Spell { get; init; } = SpellId.GreaterHeal;
}
public sealed record HealCancelled(Vector2f Position) : WeaponEvent(Position)
{
    public SpellId Spell { get; init; } = SpellId.GreaterHeal;
}
public sealed record HealCompleted(Vector2f Position, int Amount) : WeaponEvent(Position)
{
    public SpellId Spell { get; init; } = SpellId.GreaterHeal;
}
public sealed record EnergyBoltFired(Vector2f Position) : WeaponEvent(Position);
public sealed record EnergyBoltImpact(Vector2f Position) : WeaponEvent(Position);
public sealed record CurseFired(Vector2f Position) : WeaponEvent(Position);
public sealed record CurseImpact(Vector2f Position) : WeaponEvent(Position);
public sealed record MagicDartFired(Vector2f Position) : WeaponEvent(Position);
public sealed record MagicDartImpact(Vector2f Position) : WeaponEvent(Position);
public sealed record FireballFired(Vector2f Position) : WeaponEvent(Position);
public sealed record FireballImpact(Vector2f Position) : WeaponEvent(Position);
public sealed record ExplodeFired(Vector2f Position) : WeaponEvent(Position);
public sealed record ExplodeFizzled(Vector2f Position) : WeaponEvent(Position);
public sealed record ExplodeDetonated(Vector2f Position, EntityId2D TargetId) : WeaponEvent(Position);
public sealed record LightningStruck(Vector2f Position, EntityId2D TargetId, Vector2f Origin) : WeaponEvent(Position);
public sealed record FlamestrikeHit(Vector2f Position, Vector2f GroundPosition, EntityId2D TargetId, Vector2f Origin) : WeaponEvent(Position);
public sealed record PoisonCast(Vector2f Position, EntityId2D TargetId, Vector2f Origin) : WeaponEvent(Position);
public sealed record MeteorSwarmCast(Vector2f Position, Vector2f SkyOrigin) : WeaponEvent(Position);
public sealed record MeteorImpact(Vector2f Position) : WeaponEvent(Position);
public sealed record RockGrabMissed(Vector2f Position) : WeaponEvent(Position);
public sealed record RockThrown(Vector2f Position) : WeaponEvent(Position);
public sealed record RockShattered(Vector2f Position) : WeaponEvent(Position);
public sealed record StatusEffectTicked(EntityId2D TargetId, Vector2f Position, StatusEffectKind Kind) : WorldEvent;
public sealed record StatusEffectExpired(EntityId2D TargetId, Vector2f Position, StatusEffectKind Kind) : WorldEvent;
