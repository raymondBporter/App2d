namespace App2d;

/// <summary>
/// The player's progress: the world being played, their position (or legacy checkpoint), health, and ghost state.
/// A checkpoint of zero means no shrine was reached yet.
/// </summary>
public sealed record PlayerSave(
    string Level,
    long SavePointId,
    int HitPoints,
    float? PositionX = null,
    float? PositionY = null,
    bool IsGhost = false)
{
    public bool HasPosition => PositionX is { } x && PositionY is { } y && float.IsFinite(x) && float.IsFinite(y);

    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Level) &&
        SavePointId >= 0 &&
        (IsGhost ? HitPoints == 0 : HitPoints > 0) &&
        (PositionX.HasValue == PositionY.HasValue) &&
        (!PositionX.HasValue || HasPosition);
}
