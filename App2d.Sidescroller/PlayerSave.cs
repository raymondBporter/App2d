namespace App2d;

/// <summary>
/// The player's progress: the world being played, and the checkpoint reached in it with the health the player had there. A
/// checkpoint of zero is the world's start.
/// </summary>
public sealed record PlayerSave(string Level, long SavePointId, int HitPoints)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Level) && SavePointId >= 0 && HitPoints > 0;
}
