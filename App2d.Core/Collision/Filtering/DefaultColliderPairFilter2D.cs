namespace App2d.Core.Collision.Filtering;

public sealed class DefaultColliderPairFilter2D : IPairFilter2D<Collider2D>
{
    public bool ShouldInclude(Collider2D item) => item.IsEnabled && !item.CollisionLayer.IsEmpty && !item.CollisionMask.IsEmpty;
    public bool ShouldTest(Collider2D first, Collider2D second) => first.CanCollideWith(second);
}
