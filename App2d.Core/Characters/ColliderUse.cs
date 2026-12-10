namespace App2d.Core.Characters;

/// <summary>What a collider on a character or held part is for.</summary>
public enum ColliderUse
{
    /// <summary>Where the character can be hit.</summary>
    Hurt,
    /// <summary>What it hits with, while one of its action's hits is open.</summary>
    Attack,
    /// <summary>What stops a hit from the front, such as a shield.</summary>
    Guard,
    /// <summary>A region that only reports what is inside it.</summary>
    Trigger,
}
