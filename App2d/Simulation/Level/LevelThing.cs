namespace App2d.Simulation.Level;

public enum ThingKind
{
    PlayerSpawn,
    SavePoint,
    Goal,
    Enemy,
    Mount,
}

/// <summary>Something placed at a position in a level. An enemy or a mount says which kind it is.</summary>
public sealed record LevelThing(long ThingId, ThingKind Kind, string? Name, bool Enabled, Vector2f Position)
{
    public EnemyType? Enemy { get; init; }
    public MountType? Mount { get; init; }
}
