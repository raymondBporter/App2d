using App2d.Core.Validation;

namespace App2d.Simulation.Level;

/// <summary>
/// Gameplay surface and contact definition: links a named physics material preset to traversal rules and sound cues for
/// footsteps and weapon hits.
/// </summary>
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

    internal static void RegisterDefaults(GameResources resources)
    {
        const string source = nameof(SurfaceMaterial);
        resources.Register("stone", static () => new SurfaceMaterial
        {
            Id = "stone",
            Physics = "stone",
            FootstepCue = "player-footstep",
            ImpactCue = "hammer-impact",
            BlocksBlades = true
        }, source);
        resources.Register("wood", static () => new SurfaceMaterial
        {
            Id = "wood",
            Physics = "wood",
            FootstepCue = "player-footstep",
            ImpactCue = "arrow-impact"
        }, source);
        resources.Register("metal", static () => new SurfaceMaterial
        {
            Id = "metal",
            Physics = "metal",
            FootstepCue = "player-footstep",
            ImpactCue = "sword-hit",
            BlocksBlades = true
        }, source);
        resources.Register("ice", static () => new SurfaceMaterial
        {
            Id = "ice",
            Physics = "ice",
            FootstepCue = "player-land-soft",
            IsWallGrippable = false
        }, source);
        resources.Register("flesh", static () => new SurfaceMaterial
        {
            Id = "flesh",
            Physics = "rubber",
            ImpactCue = "sword-hit",
            IsWallGrippable = false
        }, source);
        resources.Register("shell", static () => new SurfaceMaterial
        {
            Id = "shell",
            Physics = "stone",
            ImpactCue = "hammer-impact",
            BlocksBlades = true,
            IsWallGrippable = false
        }, source);
    }
}
