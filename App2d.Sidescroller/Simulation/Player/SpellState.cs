using App2d.Core;
using System.Collections.Immutable;

namespace App2d.Simulation.Player;

/// <summary>Observed spell progress and energy values, including presentation timing.</summary>
public readonly record struct SpellState(int Energy, int MaximumEnergy)
{
    public static SpellState Empty { get; } = new(0, 0);
    public SpellLoadout Equipped { get; init; }
    public SpellId ActiveSpell { get; init; }
    public int ActiveSlot { get; init; }
    public bool IsCasting { get; init; }
    public bool IsSpellReady { get; init; }
    public float CastProgress { get; init; }
    public int Slot1Cost { get; init; }
    public int Slot2Cost { get; init; }
    public int Slot3Cost { get; init; }
    public int Slot4Cost { get; init; }

    public int CostOfSlot(int slot) => slot switch
    {
        0 => Slot1Cost,
        1 => Slot2Cost,
        2 => Slot3Cost,
        3 => Slot4Cost,
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public bool IsHealing => IsCasting && SpellCatalog.IsSelfCast(ActiveSpell);
    public bool IsCastingOffensive => IsCasting && ActiveSpell != SpellId.None && !SpellCatalog.IsSelfCast(ActiveSpell);
    public float HealProgress => IsHealing ? CastProgress : 0f;

    public ImmutableArray<ShotState> EnergyBolts { get; init; } = [];
    public ImmutableArray<ShotState> Curses { get; init; } = [];
    public ImmutableArray<ShotState> MagicDarts { get; init; } = [];
    public ImmutableArray<ShotState> Fireballs { get; init; } = [];
    public ImmutableArray<ShotState> ExplodeShots { get; init; } = [];
    public ImmutableArray<StickyChargeState> ExplodeCharges { get; init; } = [];
    public ImmutableArray<ShotState> Meteors { get; init; } = [];
    public ImmutableArray<Vector2f> LooseRocks { get; init; } = [];
    public HeldRockState? HeldRock { get; init; }
    public ImmutableArray<ShotState> ThrownRocks { get; init; } = [];
}

public readonly record struct HeldRockState(Vector2f Position, Vector2f Velocity, int ClearTicks)
{
    internal const float Gravity = 660f;
    public Vector2f AtTick(int tick)
    {
        var t = tick * World.TickSeconds;
        return Position + Velocity * t - Vector2f.UnitY * (.5f * Gravity * t * t);
    }
}

public readonly record struct StickyChargeState(EntityId2D TargetId, Vector2f Position, float FuseProgress);
