using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class SavePoint2DTests
{
    [Fact]
    public void EnteringFiresOnceUntilPlayerLeavesAndReturns()
    {
        var collision = new CollisionSystem2D();
        using var savePoint = new SavePoint(
            new LevelThing(7, ThingKind.SavePoint, "Test", true, Vector2f.Zero),
            respawnGroundOffset: 32f,
            collision);
        var outside = PlayerAt(collision, new Vector2f(200f, 40f));
        var inside = PlayerAt(collision, new Vector2f(0f, 40f));

        Assert.Contains(savePoint.Collider, collision.Colliders);
        Assert.True(savePoint.Collider.IsSensor);
        Assert.False(savePoint.Update(0f, outside));
        Assert.True(savePoint.Update(0f, inside));
        Assert.False(savePoint.Update(0.1f, inside));
        Assert.False(savePoint.Update(0f, outside));
        Assert.True(savePoint.Update(0f, inside));
    }

    [Fact]
    public void ActiveStateCanMoveBetweenBeacons()
    {
        var collision = new CollisionSystem2D();
        using var savePoint = new SavePoint(
            new LevelThing(7, ThingKind.SavePoint, "Test", true, Vector2f.Zero),
            respawnGroundOffset: 32f,
            collision);

        savePoint.SetActive(true);
        Assert.True(savePoint.IsActive);

        savePoint.SetActive(false);
        Assert.False(savePoint.IsActive);
    }

    private static Collider2D PlayerAt(CollisionSystem2D collision, Vector2f center) =>
        collision.AddCollider(AxisAlignedRectangle2D.FromSize(20f, 20f), Similarity2D.FromTranslation(center), ColliderMobility2D.Dynamic);
}
