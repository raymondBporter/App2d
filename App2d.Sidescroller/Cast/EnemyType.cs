using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>How a flying enemy flies: the height it hovers above its target, and its speeds when cruising, diving and skimming low.</summary>
/// <param name="ReadyDistance">How near its hovering place it must be before it attacks.</param>
/// <param name="SwoopChance">How often a flying attacker with a <c>close-attack</c> swoop dives instead of using its primary attack.</param>
public sealed record EnemyFlight(float HoverHeight = 3.2f, float Speed = 3, float DiveSpeed = 10, float LowSpeed = .8f, float ReadyDistance = .5f, float SwoopChance = 0);

public enum Disposition { Offensive, Defensive }
public enum RoamingMotion { Walk, Hop, Flit, OccasionalHop }

/// <summary>How an enemy moves and picks its fights. Lengths are in its character's units and speeds in those units per second.</summary>
public sealed record EnemyControl
{
    public Disposition Disposition { get; init; } = Disposition.Offensive;
    public RoamingMotion Roaming { get; init; }
    public float WalkSpeed { get; init; } = 1.5f;
    /// <summary>How near its target must be, sideways and in height, before it attacks.</summary>
    public float Range { get; init; } = 1.5f;
    /// <summary>A ranged fighter can switch to its close attack inside this distance.</summary>
    public float MeleeRange { get; init; }
    /// <summary>Cast from this far out while closing for a pounce or a melee attack. Zero keeps normal ranged steering.</summary>
    public float ApproachCastRange { get; init; }
    public float VerticalRange { get; init; } = 2;
    /// <summary>The wait after an attack before the next.</summary>
    public float Cooldown { get; init; } = 1;
    /// <summary>How many actions it strings together, each going on to the last one's next, before that wait.</summary>
    public int Combo { get; init; } = 1;
    /// <summary>Stops at ledges and walls instead of walking off or into them.</summary>
    public bool RespectTerrain { get; init; }
    /// <summary>Backs away once when its target comes this near, for this long, then waits.</summary>
    public float RetreatRange { get; init; }
    public float RetreatSeconds { get; init; } = .35f;
    public float RetreatPause { get; init; } = .65f;
    /// <summary>The speed it rushes at during its attack, between the action's "rush" and "brake" cues, or these times without them.</summary>
    public float ChargeSpeed { get; init; }
    /// <summary>Starts a separate charge action outside melee range and within this distance. Zero uses the attack's own motion.</summary>
    public float ChargeRange { get; init; }
    /// <summary>Beyond melee range, leap at a fixed target point within this distance.</summary>
    public float PounceRange { get; init; }
    /// <summary>Use successive pounces for the entire approach, including the close-range attack.</summary>
    public bool Hops { get; init; }
    public float ChargeStartSeconds { get; init; }
    public float ChargeEndSeconds { get; init; }
    public float BrakeSeconds { get; init; } = .3f;
    public EnemyFlight? Flight { get; init; }
}

/// <summary>Out of 100 rolls on a landed hit in <see cref="Group"/>, how many apply poison and how many of those apply greater poison.</summary>
internal readonly record struct BiteVenom(int PoisonChance, int GreaterChance, string Group = "bite");

/// <summary>
/// A kind of enemy: the character it is, how it behaves and how much it can take. A level places one by its
/// <see cref="Key"/>, which is its character's name; the level editor lists it by <see cref="Name"/>.
/// </summary>
public sealed record EnemyType(string Name, Combatant Character, EnemyControl Control)
{
    /// <summary>What a level calls this enemy.</summary>
    public string Key => Character.Name;
    /// <summary>Optional equipment variation, seeded by the placement so a reload keeps the same gear.</summary>
    internal Func<int, EnemyType>? Loadout { get; init; }
    internal ImmutableArray<SpellDefinition> Spells { get; init; } = [];
    internal Func<Random, bool, int>? SpellIndex { get; init; }
    internal BiteVenom? VenomousBite { get; init; }
    internal MountId CastMount { get; init; } = PersonSkeleton.RightGrip;
    /// <summary>The colour of its marker in the level editor.</summary>
    public Color4b EditorColor { get; init; } = new(215, 163, 72);
    public int Health { get; init; } = 3;
    /// <summary>A knockback is divided by this.</summary>
    public float KnockbackResistance { get; init; } = 1;
    /// <summary>How long it looks hurt after a hit.</summary>
    public float HurtSeconds { get; init; } = .45f;
    /// <summary>How long a hit staggers it when it has no hit clip.</summary>
    public float StaggerSeconds { get; init; } = .3f;
    public string GuardOpenCue { get; init; } = "guard-open";
    public string? BlockSound { get; init; } = "shield-block";
}
