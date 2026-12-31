using App2d.Core.Library.Materials;

namespace App2d.Simulation.Level;

public enum ThingKind
{
    PlayerSpawn,
    SavePoint,
    Enemy,
    Mount,
}

/// <summary>Something placed at a position in a level. An enemy or a mount says which kind it is.</summary>
public sealed record LevelThing(long ThingId, ThingKind Kind, string? Name, bool Enabled, Vector2f Position)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public MaterialProfile Profile => ContentMaterials.For(Name ?? Kind.ToString());
    public EnemyType? Enemy { get; init; }
    public MountType? Mount { get; init; }
}
