using App2d.Core.Objects;

namespace App2d.Simulation.Level;

internal static class SurfaceMaterials
{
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
