using App2d.Core.Validation;

namespace App2d.Core.Collision;

/// <summary>An immutable 32-bit set of collision layers.</summary>
public readonly record struct CollisionMask
{
    public CollisionMask(uint bits) => Bits = bits;

    public static CollisionMask None => default;
    public static CollisionMask All => new(uint.MaxValue);
    public static CollisionMask DefaultLayer => new(1u);

    public bool IsEmpty => Bits == 0;
    public uint Bits { get; }

    /// <summary>A set containing a single layer, numbered from 0 to 31.</summary>
    public static CollisionMask Layer(int index) => new(1u << Ensure.Index(index, 32));

    /// <summary>Whether this set includes every requested layer.</summary>
    public bool Contains(CollisionMask layers) => (Bits & layers.Bits) == layers.Bits;

    /// <summary>Whether the two sets share any layer.</summary>
    public bool Overlaps(CollisionMask other) => (Bits & other.Bits) != 0;

    public CollisionMask With(CollisionMask layers) => new(Bits | layers.Bits);
    public CollisionMask Without(CollisionMask layers) => new(Bits & ~layers.Bits);
    public CollisionMask Intersect(CollisionMask other) => new(Bits & other.Bits);
    public CollisionMask SymmetricDifference(CollisionMask other) => new(Bits ^ other.Bits);

    public static CollisionMask BitwiseOr(CollisionMask left, CollisionMask right) => left.With(right);
    public static CollisionMask BitwiseAnd(CollisionMask left, CollisionMask right) => left.Intersect(right);
    public static CollisionMask operator |(CollisionMask left, CollisionMask right) => left.With(right);
    public static CollisionMask operator &(CollisionMask left, CollisionMask right) => left.Intersect(right);
}
