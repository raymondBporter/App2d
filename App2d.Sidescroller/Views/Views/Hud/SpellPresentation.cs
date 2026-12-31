using App2d.Simulation.Player;

namespace App2d.Views.Hud;

internal sealed record SpellInfo(
    SpellId Id,
    string Name,
    string HudLabel,
    string Description,
    Color4b Accent);

internal static class SpellPresentation
{
    private static readonly SpellInfo Empty = new(
        SpellId.None,
        "Empty",
        "EMPTY",
        "No spell equipped.",
        new(147, 166, 185));

    private static readonly SpellInfo[] Entries =
    [
        new(SpellId.Heal, "Heal", "HEAL", "Fast self-heal for a small amount of life.", new(110, 240, 175)),
        new(SpellId.Fireball, "Fireball", "FIREBALL", "Fast fire projectile with lighter damage.", new(255, 148, 56)),
        new(SpellId.Lightning, "Lightning", "LIGHTNING", "Instant sky bolt along your sightline.", new(135, 228, 255)),
        new(SpellId.GreaterHeal, "Greater Heal", "G.HEAL", "Medium self-heal for a solid amount of life.", new(93, 219, 255)),
        new(SpellId.Explode, "Explode", "EXPLODE", "Sticks a delayed charge that explodes on the target.", new(247, 96, 40)),
        new(SpellId.EnergyBolt, "Energy Bolt", "E.BOLT", "Heavy arcane projectile with solid damage.", new(132, 125, 255)),
        new(SpellId.Flamestrike, "Flamestrike", "FLAME", "Erupts ground flames along your sightline for heavy damage.", new(255, 86, 38)),
        new(SpellId.Poison, "Poison", "POISON", "Fast venom strike that poisons the target over time.", new(92, 226, 104)),
        new(SpellId.MeteorSwarm, "Meteor Swarm", "METEOR", "Calls a spread of flaming meteors down onto the area ahead.", new(255, 114, 46)),
        new(SpellId.Telekinesis, "Telekinesis", "TELEKINESIS", "Hold to lift. Aim with right stick. Release to throw.", new(89, 242, 217)),
        new(SpellId.Curse, "Curse", "CURSE", "A violet orb temporarily lowers maximum life.", new(206, 139, 255)),
        new(SpellId.MagicDart, "Magic Dart", "DART", "A quick dart that can interrupt a spell.", new(113, 235, 255)),
    ];

    public static SpellInfo Get(SpellId id)
    {
        for (var i = 0; i < Entries.Length; i++)
        {
            if (Entries[i].Id == id) return Entries[i];
        }
        return Empty;
    }
}
