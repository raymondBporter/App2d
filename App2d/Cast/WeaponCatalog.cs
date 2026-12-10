using App2d.Core.Characters.Attachments;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

internal enum SwingStyle { Punch, Slash, Thrust, Overhead, Bow, Shield }

/// <summary>Tip is measured from the grip in model units. Speed is a multiplier on the shared clip.</summary>
internal sealed record WeaponDefinition(WeaponId Kind, string Id, string Name, SwingStyle Style, Vector2f Tip,
    int Damage, float Speed, Func<int, ImmutableArray<Attachment>> Art)
{
    public string? PartKey { get; init; }
    public CharacterPart? Part { get; init; }
}

internal static class WeaponCatalog
{
    private static readonly (WeaponId Kind, string Id, string Name, SwingStyle Style, int Damage, float Speed, string? PartKey)[] Specs =
    [
        (WeaponId.None, "punch", "Punch", SwingStyle.Punch, 1, 1f, null),
        (WeaponId.Sword, "sword", "Sword", SwingStyle.Slash, 2, 1f, "weapons/sword"),
        (WeaponId.Falchion, "falchion", "Falchion", SwingStyle.Slash, 3, .8f, FalchionAssets.Key),
        (WeaponId.Spear, "spear", "Spear", SwingStyle.Thrust, 2, 1f, "weapons/spear"),
        (WeaponId.ShortSpear, "short-spear", "Short spear", SwingStyle.Thrust, 2, 1.4f, "weapons/short-spear"),
        (WeaponId.Axe, "axe", "Bearded axe", SwingStyle.Overhead, 3, 2.2f, "weapons/axe"),
        (WeaponId.Hammer, "hammer", "War hammer", SwingStyle.Overhead, 5, 1.45f, "weapons/hammer"),
        (WeaponId.Bow, "bow", "Bow", SwingStyle.Bow, 2, 1f, null),
        (WeaponId.WoodenClub, "wooden-club", "Wooden club", SwingStyle.Overhead, 3, 1.55f, "weapons/wooden-club"),
        (WeaponId.ScavengedShell, "scavenged-shell", "Scavenged shell", SwingStyle.Shield, 2, 1.25f, "shields/scavenged-shell"),
    ];

    private static readonly Lazy<ImmutableArray<WeaponDefinition>> AllCached =
        new(() => [.. Specs.Select(item => GameResources.Shared.Get<WeaponDefinition>(item.Id))]);

    internal static void Register(GameResources resources)
    {
        foreach (var spec in Specs)
        {
            var (kind, id, name, style, damage, speed, partKey) = spec;
            resources.Register(id, () =>
            {
                if (partKey is not null)
                {
                    var part = resources.Get<CharacterPart>(partKey);
                    return new WeaponDefinition(kind, id, name, style, part.EffectiveTip, damage, speed, m => part.Bind(m))
                    {
                        PartKey = partKey,
                        Part = part
                    };
                }
                return kind == WeaponId.Bow
                    ? new WeaponDefinition(kind, id, name, style, PersonWardrobe.ArrowRest, damage, speed, PersonWardrobe.Bow)
                    : new WeaponDefinition(kind, id, name, style, default, damage, speed, _ => []);
            }, nameof(WeaponCatalog));
        }
    }

    public static ImmutableArray<WeaponDefinition> All => AllCached.Value;

    public static bool IsKnown(WeaponId weapon) => GameResources.Shared.IsRegistered<WeaponDefinition>(weapon.Id);

    public static WeaponDefinition Get(WeaponId weapon) => GameResources.Shared.Get<WeaponDefinition>(weapon.Id);
}
