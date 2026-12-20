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
    MeteorSwarm
}

public enum SpellDelivery
{
    SelfHeal,
    Projectile,
    StickyExplode,
    RaycastSky,
    RaycastGround,
    RaycastStatus,
    SkyBarrage
}

public sealed record SpellInfo(
    SpellId Id,
    string Name,
    string HudLabel,
    string Description,
    SpellDelivery Delivery,
    Color4b Accent)
{
    public bool IsSelfCast => Delivery == SpellDelivery.SelfHeal;
}

public static class SpellCatalog
{
    private static readonly SpellInfo Empty = new(
        SpellId.None,
        "Empty",
        "EMPTY",
        "No spell equipped.",
        SpellDelivery.SelfHeal,
        new(147, 166, 185));

    public static ImmutableArray<SpellInfo> All { get; } =
    [
        new(SpellId.Heal, "Heal", "HEAL", "Fast self-heal for a small amount of life.", SpellDelivery.SelfHeal, new(110, 240, 175)),
        new(SpellId.Fireball, "Fireball", "FIREBALL", "Fast fire projectile with lighter damage.", SpellDelivery.Projectile, new(255, 148, 56)),
        new(SpellId.Lightning, "Lightning", "LIGHTNING", "Instant sky bolt along your sightline.", SpellDelivery.RaycastSky, new(135, 228, 255)),
        new(SpellId.GreaterHeal, "Greater Heal", "G.HEAL", "Medium self-heal for a solid amount of life.", SpellDelivery.SelfHeal, new(93, 219, 255)),
        new(SpellId.Explode, "Explode", "EXPLODE", "Sticks a delayed charge that explodes on the target.", SpellDelivery.StickyExplode, new(247, 96, 40)),
        new(SpellId.EnergyBolt, "Energy Bolt", "E.BOLT", "Heavy arcane projectile with solid damage.", SpellDelivery.Projectile, new(132, 125, 255)),
        new(SpellId.Flamestrike, "Flamestrike", "FLAME", "Erupts ground flames along your sightline for heavy damage.", SpellDelivery.RaycastGround, new(255, 86, 38)),
        new(SpellId.Poison, "Poison", "POISON", "Fast venom strike that poisons the target over time.", SpellDelivery.RaycastStatus, new(92, 226, 104)),
        new(SpellId.MeteorSwarm, "Meteor Swarm", "METEOR", "Calls a spread of flaming meteors down onto the area ahead.", SpellDelivery.SkyBarrage, new(255, 114, 46)),
    ];

    public static SpellInfo Get(SpellId id)
    {
        for (var i = 0; i < All.Length; i++)
        {
            if (All[i].Id == id) return All[i];
        }
        return Empty;
    }

    public static bool IsSelfCast(SpellId id) => id is SpellId.Heal or SpellId.GreaterHeal;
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
