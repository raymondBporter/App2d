namespace App2d.Simulation.Player;

/// <summary>
/// One tick of player intent as held state only. Edges (pressed/released) are derived by
/// the simulation from the previous tick's command, so a lost or repeated command cannot
/// drop or double a press. Axes are clamped to [-1, 1] by the session before use.
/// </summary>
public readonly record struct PlayerCommand(
    float MoveX,
    float ClimbY,
    bool JumpHeld,
    bool DashHeld,
    bool DownHeld,
    bool LeftWeaponHeld,
    bool RightWeaponHeld = false,
    bool Spell1Held = false,
    bool Spell2Held = false,
    bool Spell3Held = false,
    bool Spell4Held = false,
    bool MountHeld = false,
    bool GravityHeld = false,
    bool RallyHeld = false,
    bool RockfallHeld = false)
{
    public bool IsSpellHeld(int slot) => slot switch
    {
        0 => Spell1Held,
        1 => Spell2Held,
        2 => Spell3Held,
        3 => Spell4Held,
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };
}
