using App2d.Core.Characters.Attachments;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

internal enum SwingStyle { Punch, Slash, Thrust, Overhead, Bow }

/// <summary>Tip is measured from the grip in model units. Speed is a multiplier on the shared clip.</summary>
internal sealed record WeaponDefinition(HeroWeapon Kind, string Id, string Name, SwingStyle Style, Vector2f Tip,
    int Damage, float Speed, Func<int, ImmutableArray<Attachment>> Art);

internal static class WeaponCatalog
{
    public static readonly ImmutableArray<WeaponDefinition> All =
    [
        new(HeroWeapon.None, "punch", "Punch", SwingStyle.Punch, default, 1, 1, _ => []),
        new(HeroWeapon.Sword, "sword", "Sword", SwingStyle.Slash, PersonWardrobe.SwordTip, 2, 1, m => PersonWardrobe.Sword(m)),
        new(HeroWeapon.Falchion, "falchion", "Falchion", SwingStyle.Slash, new(.85f, .09f), 3, .8f, PersonWardrobe.Falchion),
        new(HeroWeapon.Spear, "spear", "Spear", SwingStyle.Thrust, PersonWardrobe.SpearTip, 2, 1, m => PersonWardrobe.Spear(m)),
        new(HeroWeapon.ShortSpear, "short-spear", "Short spear", SwingStyle.Thrust, new(.85f, 0), 2, 1.4f, PersonWardrobe.ShortSpear),
        new(HeroWeapon.Axe, "axe", "Bearded axe", SwingStyle.Overhead, new(.96f, 0), 3, 2.2f, PersonWardrobe.Axe),
        new(HeroWeapon.Hammer, "hammer", "War hammer", SwingStyle.Overhead, PersonWardrobe.HammerTip, 5, 1.45f, m => PersonWardrobe.Hammer(m)),
        new(HeroWeapon.Bow, "bow", "Bow", SwingStyle.Bow, PersonWardrobe.ArrowRest, 2, 1, PersonWardrobe.Bow)
    ];

    private static readonly Dictionary<HeroWeapon, WeaponDefinition> ByKind = All.ToDictionary(item => item.Kind);
    public static WeaponDefinition Get(HeroWeapon weapon) => ByKind[weapon];
}
