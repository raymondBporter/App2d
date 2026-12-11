using App2d.Core.Validation;

namespace App2d.Core.Objects;

/// <summary>Authored contact and traversal properties shared by objects with the same surface.</summary>
public sealed record SurfaceMaterial : IValidatable
{
    public required string Id { get; init; }
    public string Physics { get; init; } = "stone";
    public string? FootstepCue { get; init; }
    public string? ImpactCue { get; init; }
    public bool BlocksBlades { get; init; }
    public bool IsWallGrippable { get; init; } = true;

    public void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Id);
        Ensure.ThrowIfNullOrWhiteSpace(Physics);
    }
}
