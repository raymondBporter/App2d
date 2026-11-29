namespace App2d;

/// <summary>
/// Campaign progress: the level being played, and the checkpoint reached in it with the health the player had there. A
/// checkpoint of zero is the level's start. <see cref="Completed"/> is set once the last level's goal has been reached.
/// </summary>
public sealed record PlayerSave(string Level, long SavePointId, int HitPoints)
{
    public bool Completed { get; init; }

    public bool IsValid => !string.IsNullOrWhiteSpace(Level) && SavePointId >= 0 && HitPoints > 0;
}
