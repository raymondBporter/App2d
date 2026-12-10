using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Physics.Motion;
using App2d.Core.Validation;

namespace App2d.Simulation.Level;

/// <summary>The world owns a placed object and its optional body. An object takes no part in combat and has no AI.</summary>
public sealed class LevelObject : IDisposable
{
    private readonly PhysicsWorld2D _physics;
    private readonly CurveMotion2D? _motion;
    private Vector2f _position;
    private Vector2f _pausedVelocity;
    private float _pausedSpin;
    private double _time;
    private bool _disposed;

    public LevelObject(EntityId2D id, ObjectPlacement2D placement, PhysicsWorld2D physics, CollisionMask layer, CollisionMask mask)
    {
        Ensure.ThrowIf(!id.IsValid, "An object needs a valid entity id.", nameof(id));
        Ensure.ThrowIfNull(placement);
        placement.Validate();
        _physics = Ensure.RequireNotNull(physics);
        Id = id;
        Placement = placement;
        var asset = placement.Asset;
        _motion = asset.Motion?.CreateMotion(placement.Position, placement.Rotation);
        _position = _motion?.Position(0) ?? placement.Position;
        Body = asset.Physics?.CreateBody(physics, asset.Outline(), placement.Pose.WithTranslation(_position));
        if (Body is not null)
        {
            Body.EntityId = id;
            Body.CollisionLayer = layer;
            Body.CollisionMask = mask;
            if (asset.Surface is { } surface)
            {
                var settings = PlatformRules.Attach(physics).Surface(Body);
                if (surface.OneWayNormal is { } normal) settings.SetLocalOneWayNormal(Body, normal);
                settings.OneWaySlop = surface.OneWaySlop;
                if (surface.MaterialKey is { } surfaceKey)
                {
                    var material = GameResources.Shared.Get<SurfaceMaterial>(surfaceKey);
                    settings.Material = material;
                    settings.IsWallGrippable = material.IsWallGrippable;
                    if (asset.Physics is { Material: null, MaterialKey: null })
                    {
                        GameResources.Shared.Get<PhysicsMaterial2D>(material.Physics).ApplyTo(Body);
                    }
                }
            }
            if (asset.Physics is { Material: null, MaterialKey: { } physicsKey })
            {
                GameResources.Shared.Get<PhysicsMaterial2D>(physicsKey).ApplyTo(Body);
            }
        }
    }

    public EntityId2D Id { get; }
    public ObjectPlacement2D Placement { get; }
    public RigidBody2D? Body { get; }
    public Vector2f Position => Body?.Position ?? _position;
    public float Rotation => Body?.Rotation ?? Placement.Rotation;
    public bool IsEnabled { get; private set; } = true;

    public void Update(float dt)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Ensure.NonNegative(dt);
        if (!IsEnabled) return;
        _time += dt;
        if (_motion is null) return;
        var target = _motion.Position(_time);
        if (Body is not null) Body.LinearVelocity = dt == 0 ? Vector2f.Zero : (target - Body.Position) / dt;
        else _position = target;
    }

    public void SetSimulationEnabled(bool enabled)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsEnabled == enabled) return;
        if (Body is not null)
        {
            if (!enabled) { _pausedVelocity = Body.LinearVelocity; _pausedSpin = Body.AngularVelocity; }
            Body.IsCollider = enabled;
            Body.MotionType = enabled ? Placement.Asset.Physics!.MotionType : BodyMotionType2D.Static;
            Body.LinearVelocity = enabled ? _pausedVelocity : Vector2f.Zero;
            Body.AngularVelocity = enabled ? _pausedSpin : 0;
        }
        IsEnabled = enabled;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Body is not null) _physics.RemoveBody(Body);
    }
}
