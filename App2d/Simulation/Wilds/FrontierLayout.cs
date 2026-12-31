namespace App2d.Simulation.Wilds;

/// <summary>Reusable level settings. Each world gets fresh animals, stones and gates.</summary>
public sealed class FrontierLayout
{
    /// <summary>Generate wildlife near the player and move the population as the player travels.</summary>
    public static FrontierLayout Roaming { get; } = new();

    /// <summary>A fixed level fills its stone field and returns its herd once at world creation.</summary>
    public Func<StoneField, WildlifePack>? Populate { get; init; }
    public Func<IReadOnlyList<PenGate>> CreateGates { get; init; } = static () => [];
    public string? Theme { get; init; }
}
