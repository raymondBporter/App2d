using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Physics;

/// <summary>Serializable body settings. The world creates and owns the live body and collider.</summary>
public sealed record PhysicsBodySettings2D
{
    [JsonConverter(typeof(JsonStringEnumConverter<BodyMotionType2D>))]
    public BodyMotionType2D MotionType { get; set; } = BodyMotionType2D.Dynamic;
    /// <summary>Key of a shared <see cref="PhysicsMaterial2D"/> in the resource catalog.</summary>
    public string? MaterialKey { get; set; }
    [JsonInclude, JsonPropertyName("material")]
    internal PhysicsMaterial2D? InlineMaterial { get; set; }
    internal PhysicsMaterial2D? CatalogMaterial { get; init; }
    /// <summary>Contact properties from the named preset, the surface, or an explicitly authored inline material.</summary>
    [JsonIgnore]
    public PhysicsMaterial2D? Material { get => CatalogMaterial ?? InlineMaterial; set => InlineMaterial = value; }
    public float Mass { get; set; } = 1f;
    public float MomentOfInertia { get; set; } = 1f;
    public bool FreezeRotation { get; set; } = true;
    public float GravityScale { get; set; } = 1f;
    public float Friction { get; set; }
    public float Restitution { get; set; } = .5f;
    public bool TransfersContactMotion { get; set; }

    public void Validate()
    {
        Ensure.ThrowIf(!Enum.IsDefined(MotionType), "Unknown body motion type.", nameof(MotionType));
        Ensure.Positive(Mass, nameof(Mass));
        Ensure.Positive(MomentOfInertia, nameof(MomentOfInertia));
        Ensure.Finite(GravityScale, nameof(GravityScale));
        Ensure.NonNegative(Friction, nameof(Friction));
        Ensure.InRange(Restitution, 0f, 1f, nameof(Restitution));
        if (MaterialKey is not null) Ensure.ThrowIfNullOrWhiteSpace(MaterialKey);
        Material?.Validate();
    }

    /// <summary>Validates before registering anything. Identity and collision layers belong to the spawning world.</summary>
    public RigidBody2D CreateBody(PhysicsWorld2D world, Shape2D shape) =>
        CreateBody(world, shape, Similarity2D.Identity);

    /// <summary>Validates before registering anything. Identity and collision layers belong to the spawning world.</summary>
    public RigidBody2D CreateBody(PhysicsWorld2D world, Shape2D shape, Similarity2D pose)
    {
        Ensure.ThrowIfNull(world);
        Ensure.ThrowIfNull(shape);
        pose.Validate();
        Validate();
        RequireResolvedMaterial();
        var body = world.AddBody(shape, pose, MotionType);
        ApplyTo(body);
        return body;
    }

    /// <summary>Applies settings to an existing body, including a path-driven kinematic body.</summary>
    public void ApplyTo(RigidBody2D body)
    {
        Ensure.ThrowIfNull(body);
        Validate();
        RequireResolvedMaterial();
        body.MotionType = MotionType;
        body.Mass = Mass;
        body.MomentOfInertia = MomentOfInertia;
        body.FreezeRotation = FreezeRotation;
        body.GravityScale = GravityScale;
        if (Material is not null)
        {
            Material.ApplyTo(body);
            return;
        }
        body.Friction = Friction;
        body.Restitution = Restitution;
        body.TransfersContactMotion = TransfersContactMotion;
    }

    private void RequireResolvedMaterial()
    {
        if (MaterialKey is { } key && CatalogMaterial is null)
            throw new InvalidOperationException($"Physics material '{key}' must be resolved before creating or updating a body.");
    }
}
