namespace App2d.Simulation.Level;

public enum ThingKind
{
    PlayerSpawn,
    SavePoint,
    Goal,
    Enemy,
}

/// <summary>Something placed at a position in a level. An enemy says which kind it is.</summary>
public sealed record LevelThing(long ThingId, ThingKind Kind, string? Name, bool Enabled, Vector2f Position)
{
    public EnemyType? Enemy { get; init; }
}
