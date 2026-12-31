using App2d.Core.Collision;
using App2d.Core.Geometry.Intersection;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Materials;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Simulation.Level;

/// <summary>Checkpoint sensor collider and activation hysteresis for the player.</summary>
public sealed class SavePoint : IDisposable
{
    public static MaterialProfile Profile => MaterialProfiles.Get(Material.Stone);
    private readonly CollisionSystem2D _collision;
    private bool _playerWasInside;

    public SavePoint(LevelThing spec, float respawnGroundOffset, CollisionSystem2D collision)
    {
        Ensure.NotNull(spec);
        Ensure.Positive(respawnGroundOffset);
        Ensure.NotNull(collision);
        Ensure.ThrowIf(spec.Kind != ThingKind.SavePoint, "A checkpoint requires a save-point thing.");
        Spec = spec;
        _collision = collision;
        BasePosition = spec.Position - new Vector2f(0f, respawnGroundOffset);
        Collider = collision.AddCollider(
            AxisAlignedRectangle2D.Create(new Vector2f(-64f, -8f), new Vector2f(64f, 132f)),
            Similarity2D.FromTranslation(BasePosition),
            ColliderMobility2D.Static);
        Collider.IsSensor = true;
        Collider.CollisionLayer = Layers.Trigger;
        Collider.CollisionMask = Layers.Player;
        Collider.UserData = this;
    }

    public LevelThing Spec { get; }
    public bool IsActive { get; private set; }
    /// <summary>Where it stands on the ground.</summary>
    public Vector2f BasePosition { get; }
    public Collider2D Collider { get; }
    internal long LastTouchedQuery { get; set; }

    public bool Update(float deltaSeconds, Collider2D playerCollider)
    {
        Ensure.NonNegative(deltaSeconds);
        Ensure.NotNull(playerCollider);
        var isInside = Collider.IsEnabled &&
            Collider.WorldBounds.Intersects(playerCollider.WorldBounds) &&
            ShapeIntersection2D.Intersects(playerCollider.Shape, playerCollider.Pose, Collider.Shape, Collider.Pose);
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
