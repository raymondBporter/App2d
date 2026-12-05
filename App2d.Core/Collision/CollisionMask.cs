using App2d.Core.Validation;

namespace App2d.Core.Collision;

/// <summary>An immutable set of collision layers. Each game gives its layers names.</summary>
public readonly record struct CollisionMask
{
    private readonly uint _bits;

    private CollisionMask(uint bits) => _bits = bits;

    public static CollisionMask None => default;
    public static CollisionMask All => new(uint.MaxValue);
    public static CollisionMask DefaultLayer => new(1u);

    /// <summary>A set containing a single layer, numbered from 0 to 31.</summary>
    public static CollisionMask Layer(int index) => new(1u << Ensure.Index(index, 32));

    /// <summary>Whether this set includes every requested layer.</summary>
    public bool Contains(CollisionMask layers) => (_bits & layers._bits) == layers._bits;

    /// <summary>Whether the two sets share any layer.</summary>
    public bool Overlaps(CollisionMask other) => (_bits & other._bits) != 0;

    public CollisionMask With(CollisionMask layers) => new(_bits | layers._bits);
    public CollisionMask Without(CollisionMask layers) => new(_bits & ~layers._bits);
    public CollisionMask Intersect(CollisionMask other) => new(_bits & other._bits);
    public CollisionMask SymmetricDifference(CollisionMask other) => new(_bits ^ other._bits);
}
