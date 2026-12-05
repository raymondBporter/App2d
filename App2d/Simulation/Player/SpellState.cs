using System.Collections.Immutable;

namespace App2d.Simulation.Player;

/// <summary>Observed spell progress and resource values, including presentation timing.</summary>
public readonly record struct SpellState(int Energy, int MaximumEnergy, int ShotCost, int HealCost, bool IsHealing, float HealProgress, float ChargeProgress, float HealSeconds, float ChargeSeconds)
{
    public bool Enabled => MaximumEnergy > 0;
    public int BlastCost { get; init; }
    public bool IsCastingBlast { get; init; }
    public float BlastProgress { get; init; }
    public ImmutableArray<BulletState> Blasts { get; init; } = [];
}
