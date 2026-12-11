using App2d.Cast.Skeletons;
using App2d.Core.Characters.Attachments;
using App2d.Simulation.Player;
using App2d.Core.Validation;
using System.Collections.Immutable;
using App2d.Core.Kinematics;

namespace App2d.Cast;

internal enum SwingStyle { Punch, Slash, Thrust, Overhead, Bow, Shield, Throw }

/// <summary>The authored guard, and the attack geometry of a weapon that can bash with it.</summary>
internal readonly record struct WeaponGuard(ResolvedPartCollider Guard, ResolvedPartCollider? Bash);

/// <summary>
/// What a weapon comes in and where that is worn: the bag a thrower's rocks are in, on the body. It is worn the whole time
/// the weapon is equipped, and the weapon is put away in it rather than slung on the back.
/// </summary>
internal readonly record struct WeaponCarrier(CharacterPart Part, MountId Mount);

/// <summary>Tip is measured from the grip in model units. Speed is a multiplier on the shared clip.</summary>
internal sealed record WeaponDefinition(WeaponId Kind, string Id, string Name, SwingStyle Style, Vector2f Tip,
    int Damage, float Speed, Func<MountId, ImmutableArray<Attachment>> Art) : IValidatable
{
    public string? PartKey { get; init; }
    public CharacterPart? Part { get; init; }
    public WeaponCarrier? Carrier { get; init; }
    public WeaponGuard? Shield { get; private set; }

    public void Validate()
    {
        Shield = null;
        if (Part is null)
        {
            if (Style == SwingStyle.Shield) throw new InvalidDataException($"Shield weapon '{Id}' needs a character part.");
            return;
        }
        var geometry = Part.EffectiveColliders();
        var guard = geometry.FirstOrDefault(c => c.Use == ColliderUse.Guard);
        if (guard.Shape is null)
        {
            if (Style == SwingStyle.Shield) throw new InvalidDataException($"Shield weapon '{Id}' part '{Part.Name}' needs a Guard collider.");
            return;
        }
        ResolvedPartCollider? bash = null;
        if (Style == SwingStyle.Shield)
        {
            var attack = geometry.FirstOrDefault(c => c.Use == ColliderUse.Attack);
            if (attack.Shape is null) throw new InvalidDataException($"Shield weapon '{Id}' part '{Part.Name}' needs an Attack collider for its bash.");
            bash = attack;
        }
        Shield = new(guard, bash);
    }
}

internal static class WeaponCatalog
{
    /// <summary>A weapon as the catalog lists it. Parts are named by their keys; the carrier's is worn on its mount.</summary>
    private sealed record Spec(WeaponId Kind, string Id, string Name, SwingStyle Style, int Damage, float Speed, string? PartKey, (string PartKey, MountId Mount)? Carrier = null);

    private static readonly Spec[] Specs =
    [
        new(WeaponId.None, "punch", "Punch", SwingStyle.Punch, 1, 1f, null),
        new(WeaponId.Sword, "sword", "Sword", SwingStyle.Slash, 2, 1f, "weapons/sword"),
        new(WeaponId.Falchion, "falchion", "Falchion", SwingStyle.Slash, 3, .8f, FalchionAssets.Key),
        new(WeaponId.Spear, "spear", "Spear", SwingStyle.Thrust, 2, 1f, "weapons/spear"),
        new(WeaponId.ShortSpear, "short-spear", "Short spear", SwingStyle.Thrust, 2, 1.4f, "weapons/short-spear"),
        new(WeaponId.Axe, "axe", "Bearded axe", SwingStyle.Overhead, 3, 2.2f, "weapons/axe"),
        new(WeaponId.Hammer, "hammer", "War hammer", SwingStyle.Overhead, 5, 1.45f, "weapons/hammer"),
        new(WeaponId.Bow, "bow", "Bow", SwingStyle.Bow, 2, 1f, null),
        new(WeaponId.WoodenClub, "wooden-club", "Wooden club", SwingStyle.Overhead, 3, 1.55f, "weapons/wooden-club"),
        new(WeaponId.ScavengedShell, "scavenged-shell", "Scavenged shell", SwingStyle.Shield, 2, 1f, "shields/scavenged-shell"),
        new(WeaponId.RockBag, "rock-bag", "Rock bag", SwingStyle.Throw, 2, 2.2f, "weapons/throwing-rock", ("props/rock-thrower-bag", PersonSkeleton.BodyArt)),
    ];

    private static readonly Lazy<ImmutableArray<WeaponDefinition>> AllCached =
        new(() => [.. Specs.Select(item => GameResources.Shared.Get<WeaponDefinition>(item.Id))]);

    internal static void Register(GameResources resources)
    {
        foreach (var spec in Specs)
        {
            var (kind, id, name, style, damage, speed, partKey, carrier) = spec;
            resources.Register(id, () =>
            {
                if (partKey is not null)
                {
                    var part = resources.Get<CharacterPart>(partKey);
                    return new WeaponDefinition(kind, id, name, style, part.EffectiveTip, damage, speed, m => part.Bind(m))
                    {
                        PartKey = partKey,
                        Part = part,
                        Carrier = carrier is { } worn ? new(resources.Get<CharacterPart>(worn.PartKey), worn.Mount) : null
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
