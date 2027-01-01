using System.Collections.Immutable;

namespace App2d.Simulation.Player;

public enum SpellId
{
    None,
    Heal,
    Fireball,
    Lightning,
    GreaterHeal,
    Explode,
    EnergyBolt,
    Flamestrike,
    Poison,
    MeteorSwarm,
    Telekinesis,
    Curse,
    MagicDart
}

public enum SpellDelivery
{
    SelfHeal,
    Projectile,
    StickyExplode,
    RaycastSky,
    RaycastGround,
    RaycastStatus,
    SkyBarrage,
    ThrowRock,
    None
}

/// <summary>Values resolved from the current world's tuning. Poison's periodic damage is configured separately.</summary>
public readonly record struct SpellStats(int Cost, float CastSeconds, int Damage = 0, float HealFraction = 0);

public sealed record SpellDefinition(SpellId Id, SpellDelivery Delivery, Func<SpellTuning, SpellStats> Stats)
{
    public bool IsSelfCast => Delivery == SpellDelivery.SelfHeal;
}

/// <summary>Gameplay definitions in spellbook order. Empty slots have no delivery or cost.</summary>
public static class SpellCatalog
{
    private static readonly SpellDefinition Empty = new(SpellId.None, SpellDelivery.None, static _ => default);

    public static ImmutableArray<SpellDefinition> All { get; } =
    [
        new(SpellId.Heal, SpellDelivery.SelfHeal, static t => new(t.HealCost, t.HealSeconds, HealFraction: t.HealFraction)),
        new(SpellId.Fireball, SpellDelivery.Projectile, static t => new(t.FireballCost, t.FireballSeconds, t.FireballDamage)),
        new(SpellId.Lightning, SpellDelivery.RaycastSky, static t => new(t.LightningCost, t.LightningSeconds, t.LightningDamage)),
        new(SpellId.GreaterHeal, SpellDelivery.SelfHeal, static t => new(t.GreaterHealCost, t.GreaterHealSeconds, HealFraction: t.GreaterHealFraction)),
        new(SpellId.Explode, SpellDelivery.StickyExplode, static t => new(t.ExplodeCost, t.ExplodeSeconds, t.ExplodeDamage)),
        new(SpellId.EnergyBolt, SpellDelivery.Projectile, static t => new(t.EnergyBoltCost, t.EnergyBoltSeconds, t.EnergyBoltDamage)),
        new(SpellId.Flamestrike, SpellDelivery.RaycastGround, static t => new(t.FlamestrikeCost, t.FlamestrikeSeconds, t.FlamestrikeDamage)),
        new(SpellId.Poison, SpellDelivery.RaycastStatus, static t => new(t.PoisonCost, t.PoisonSeconds)),
        new(SpellId.MeteorSwarm, SpellDelivery.SkyBarrage, static t => new(t.MeteorSwarmCost, t.MeteorSwarmSeconds, t.MeteorSwarmDamage)),
        new(SpellId.Telekinesis, SpellDelivery.ThrowRock, static t => new(t.TelekinesisCost, t.TelekinesisSeconds, t.TelekinesisDamage)),
        new(SpellId.Curse, SpellDelivery.Projectile, static t => new(t.CurseCost, t.CurseSeconds)),
        new(SpellId.MagicDart, SpellDelivery.Projectile, static t => new(t.MagicDartCost, t.MagicDartSeconds, t.MagicDartDamage))
    ];

    internal static ImmutableArray<SpellDefinition> Offensive { get; } =
        [.. All.Where(spell => !spell.IsSelfCast && spell.Delivery != SpellDelivery.None)];

    private static readonly Dictionary<SpellId, SpellDefinition> ById = All.ToDictionary(spell => spell.Id);

    public static SpellDefinition Get(SpellId id) => ById.GetValueOrDefault(id, Empty);
    public static bool IsSelfCast(SpellId id) => Get(id).IsSelfCast;
}

public readonly record struct SpellLoadout(SpellId Slot1, SpellId Slot2, SpellId Slot3, SpellId Slot4)
{
    public const int SlotCount = 4;

    public static SpellLoadout Starting => new(SpellId.EnergyBolt, SpellId.Explode, SpellId.GreaterHeal, SpellId.Lightning);

    public SpellId this[int slot] => slot switch
    {
        0 => Slot1,
        1 => Slot2,
        2 => Slot3,
        3 => Slot4,
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public SpellLoadout With(int slot, SpellId spell) => slot switch
    {
        0 => this with { Slot1 = spell },
        1 => this with { Slot2 = spell },
        2 => this with { Slot3 = spell },
        3 => this with { Slot4 = spell },
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public int IndexOf(SpellId spell)
    {
        if (spell == SpellId.None) return -1;
        for (var i = 0; i < SlotCount; i++)
        {
            if (this[i] == spell) return i;
        }
        return -1;
    }

    public bool Contains(SpellId spell) => IndexOf(spell) >= 0;
}
