using App2d.Core.Collision;
using App2d.Core.Collision.Contacts;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Simulation.Level;

/// <summary>Checkpoint sensor collider and activation hysteresis for the current campaign player.</summary>
public sealed class SavePoint : IDisposable
{
    private readonly CollisionSystem2D _collision;
    private bool _playerWasInside;

    public SavePoint(LevelThing spec, float respawnGroundOffset, CollisionSystem2D collision)
    {
        Ensure.ThrowIfNull(spec);
        Ensure.Positive(respawnGroundOffset);
        Ensure.ThrowIfNull(collision);
        Ensure.ThrowIf(spec.Kind != ThingKind.SavePoint, "A checkpoint requires a save-point thing.");
        Spec = spec;
        _collision = collision;
        BasePosition = spec.Position - new Vector2f(0f, respawnGroundOffset);
        WorldObject = new SpatialObject2D(AxisAlignedRectangle2D.Create(
            new Vector2f(-64f, -8f), new Vector2f(64f, 132f)))
        {
            Position = BasePosition
        };
        Collider = collision.AddCollider(WorldObject, ColliderMobility2D.Static);
        Collider.IsSensor = true;
        Collider.CollisionLayer = Layers.Trigger;
        Collider.CollisionMask = Layers.Player;
        Collider.UserData = this;
    }

    public LevelThing Spec { get; }
    public bool IsActive { get; private set; }
    /// <summary>Where it stands on the ground.</summary>
    public Vector2f BasePosition { get; }
    public SpatialObject2D WorldObject { get; }
    public Collider2D Collider { get; }
    internal long LastTouchedQuery { get; set; }

    public bool Update(float deltaSeconds, SpatialObject2D playerObject)
    {
        Ensure.NonNegative(deltaSeconds);
        Ensure.ThrowIfNull(playerObject);
        var isInside = Collider.IsEnabled &&
            WorldObject.WorldBounds.Intersects(playerObject.WorldBounds) &&
            ShapeCollision2D.Overlaps(playerObject.Shape, playerObject.CollisionPose, WorldObject.Shape, WorldObject.CollisionPose);
        return SetTouching(isInside);
    }

    internal bool SetTouching(bool isInside)
    {
        var entered = isInside && !_playerWasInside;
        _playerWasInside = isInside;
        return entered;
    }

    public void SetActive(bool active) => IsActive = active;

    public void Dispose() => _collision.RemoveCollider(Collider);
}
