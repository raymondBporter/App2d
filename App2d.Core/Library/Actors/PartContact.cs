using App2d.Core.Collision;

namespace App2d.Core.Library.Actors;

/// <summary>Optional layers and group for a shape. Several moving parts can share a group.</summary>
public readonly record struct PartContact(CollisionMask Mask, string? Group = null);
