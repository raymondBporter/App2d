using App2d.Core.Kinematics;

namespace App2d.Cast;

/// <summary>
/// A kind of animal the player can ride: the character it is and where on it the rider sits. It needs "idle", "walk" and
/// "run" clips. A level places one by its <see cref="Key"/>. Lengths are in its character's units.
/// </summary>
public sealed record MountType(string Name, Combatant Character)
{
    /// <summary>What a level calls this mount.</summary>
    public string Key => Character.Name;
    /// <summary>The colour of its marker in the level editor.</summary>
    public Color4b EditorColor { get; init; } = new(182, 127, 97);
    /// <summary>How many times its character's authored size it is in the world.</summary>
    public float Size { get; init; } = 1;
    /// <summary>The joint the rider sits on.</summary>
    public JointId SeatJoint { get; init; }
    /// <summary>Where the rider's hips rest from <see cref="SeatJoint"/>, with +X the way the mount faces.</summary>
    public Vector2f Seat { get; init; }
    /// <summary>How much faster than on foot the rider moves.</summary>
    public float SpeedScale { get; init; } = 1;
    /// <summary>The ground speed above which it runs rather than walks.</summary>
    public float RunSpeed { get; init; } = 3;
    /// <summary>The ground speed at which the gait reaches its fastest cadence.</summary>
    public float MaximumGaitSpeed { get; init; } = 9;
    /// <summary>Maximum complete leg cycles per second, independent of the rider's speed limit.</summary>
    public float MaximumStridesPerSecond { get; init; } = 3.5f;
}
