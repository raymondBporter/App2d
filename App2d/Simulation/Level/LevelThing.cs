namespace App2d.Simulation;

public enum ThingKind
{
    PlayerSpawn,
    SavePoint,
    Goal,
    Shieldback,
    BoilerBrute,
    Rival,
    GreenDinosaur,
    ClubCaveman,
    RockThrower,
    BabyTriceratops,
    ShieldDefender,
    Pterosaur,
    Centaur
}

/// <summary>Minimal storage-neutral input for a code-configured positioned thing.</summary>
public sealed record LevelThing(long ThingId, ThingKind Kind, string? Name, bool Enabled, Vector2f Position);
