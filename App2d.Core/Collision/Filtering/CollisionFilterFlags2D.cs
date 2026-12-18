namespace App2d.Core.Collision.Filtering;

/// <summary>Declarative switches for narrowing collision queries and contact passes before narrow-phase geometry.</summary>
[Flags]
public enum CollisionFilterFlags2D
{
    None = 0,
    /// <summary>Skips sensor colliders (<see cref="Collider2D.IsSensor"/>).</summary>
    ExcludeSensors = 1 << 0,
    /// <summary>Skips solid (non-sensor) colliders.</summary>
    ExcludeSolids = 1 << 1,
    /// <summary>Skips static-mobility colliders (<see cref="ColliderMobility2D.Static"/>).</summary>
    ExcludeStatic = 1 << 2,
    /// <summary>Skips dynamic-mobility colliders (<see cref="ColliderMobility2D.Dynamic"/>).</summary>
    ExcludeDynamic = 1 << 3,
    /// <summary>Rejects pairs whose colliders share the same valid <see cref="Collider2D.EntityId"/>.</summary>
    IgnoreSameEntity = 1 << 4,
}
