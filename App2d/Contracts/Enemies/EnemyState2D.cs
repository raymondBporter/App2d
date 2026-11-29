using App2d.Contracts.Persons;
using App2d.Contracts.Persons.Actions;
using App2d.Core;
using App2d.Core.Characters;
using App2d.Gameplay.Characters;
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace App2d.Contracts.Enemies;

/// <summary>An enemy observation for presentation, including the final pose when it uses authored geometry.</summary>
public readonly record struct EnemyState2D(EntityId2D Id, Vector2f Position, Vector2f Velocity, float Rotation, float Facing, bool IsEnabled, bool IsAlive)
{
    public string? TypeId { get; init; }
    public string? ActionId { get; init; }
    public float ActionSeconds { get; init; }
    public ImmutableArray<EntityBoltState2D> Bolts { get; init; } = [];
    public float MoveSpeed { get; init; }
    public bool IsAttacking { get; init; }
    public float AttackElapsedSeconds { get; init; }

    /// <summary>For enemies compiled from authored entities: the shared compiled entity and this tick's final pose, drawn as is.</summary>
    /// <summary>
    /// The kind of enemy and its pose this tick, for an enemy that is a character. Both are shared with whoever draws it in
    /// the same process; neither is written when a state is serialized.
    /// </summary>
    [JsonIgnore] public EnemyType? Type { get; init; }
    [JsonIgnore] public CharacterPose? Pose { get; init; }
}

public readonly record struct EntityBoltState2D(Vector2f Position, Vector2f Velocity, Vector2f Size, float Lifetime)
{
    public float Gravity { get; init; }
}

public abstract record EnemyEvent2D(EntityId2D EntityId, Vector2f Position);

public sealed record EntityCue2D(EntityId2D EntityId, Vector2f Position, string Cue)
    : EnemyEvent2D(EntityId, Position);

