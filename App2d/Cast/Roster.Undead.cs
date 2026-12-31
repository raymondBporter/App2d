using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Cast;

public static partial class Roster
{
    private const string SkeletonKey = "skeleton", SkeletonKnightKey = "skeleton-knight",
        SkeletonMageKey = "skeleton-mage", SkeletonArcherKey = "skeleton-archer";

    public static EnemyType Skeleton => ResolveEnemy(SkeletonKey);
    public static EnemyType SkeletonKnight => ResolveEnemy(SkeletonKnightKey);
    public static EnemyType SkeletonMage => ResolveEnemy(SkeletonMageKey);
    public static EnemyType SkeletonArcher => ResolveEnemy(SkeletonArcherKey);

    private static readonly (string Piece, MountId Mount)[] ScrapSlots =
    [
        ("pauldron", LeftShoulderArt), ("pauldron", RightShoulderArt),
        ("rerebrace", LeftUpperArmArt), ("rerebrace", RightUpperArmArt),
        ("vambrace", LeftForearmArt), ("vambrace", RightForearmArt),
        ("gauntlet", LeftHandArt), ("gauntlet", RightHandArt),
        ("cuisse", LeftThighArt), ("cuisse", RightThighArt),
        ("greave", LeftShinArt), ("greave", RightShinArt),
        ("fauld", HipsArt), ("cuirass", BodyArt), ("gorget", NeckArt),
    ];

    private static ImmutableArray<Attachment> ScrapArmor(GameResources resources, Random random, params ReadOnlySpan<ArmorSet> sets)
    {
        // Sample mounts without replacement. Keep the skull visible even with a full three pieces.
        var slots = ScrapSlots.ToArray();
        random.Shuffle(slots);
        var pieces = ImmutableArray.CreateBuilder<Attachment>(random.Next(1, 4));
        for (var i = 0; i < pieces.Capacity; i++)
        {
            var (piece, mount) = slots[i];
            var key = sets[random.Next(sets.Length)].PartKey(piece);
            pieces.Add(resources.Get<CharacterPart>(key).Bind(mount));
        }
        return pieces.MoveToImmutable();
    }

    private static EnemyType CreateUndead(GameResources resources, string key, int? seed = null)
    {
        var random = new Random(seed ?? 0);
        Armament? kit = null;
        ImmutableArray<Attachment> clothes = [];
        var control = new EnemyControl { WalkSpeed = 1.15f, RespectTerrain = true };
        var mage = key == SkeletonMageKey;
        if (key == SkeletonKnightKey)
        {
            // Keep a one-in-five shield roll as more shield designs are added.
            var weapon = random.Next(5) switch
            {
                0 => WeaponId.Sword,
                1 => WeaponId.Falchion,
                2 => WeaponId.Spear,
                3 => WeaponId.ShortSpear,
                _ => MetalShields.All[random.Next(MetalShields.All.Length)].Kind,
            };
            kit = Equip(weapon);
            if (weapon == WeaponId.ShortSpear) kit = kit with { Range = 1.45f };
            clothes = ScrapArmor(resources, random, ArmorSet.Chainmail, ArmorSet.Platemail);
        }
        else if (key == SkeletonArcherKey)
        {
            kit = Equip(WeaponId.Bow);
            clothes = ScrapArmor(resources, random, ArmorSet.Leather, ArmorSet.StuddedLeather, ArmorSet.Ringmail);
            control = control with { RetreatRange = 1.6f, VerticalRange = 2.5f, Cooldown = 1.35f };
        }
        else if (mage)
        {
            clothes = PersonWizardClothing.Robe;
            control = control with { RetreatRange = 2f, Cooldown = 2.2f };
        }

        var (name, health, color) = key switch
        {
            SkeletonKnightKey => ("Skeleton knight", 6, new Color4b(154, 177, 199)),
            SkeletonArcherKey => ("Skeleton archer", 3, new Color4b(195, 151, 98)),
            SkeletonMageKey => ("Skeleton mage", 3, new Color4b(109, 214, 204)),
            _ => ("Skeleton", 1, new Color4b(255, 241, 204)),
        };
        var character = new Combatant
        {
            Name = key,
            Skeleton = PersonSkeleton.Skeleton,
            Body = [.. CreatureBodies.Undead, .. clothes, .. kit?.Carrier ?? []],
            Worn = kit is null ? [] : [kit.Held],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = kit?.Idle ?? HumanoidClips.Idle,
                [CharacterAnimator.Walk] = kit?.Walk ?? HumanoidClips.Walk,
                [CharacterAnimator.Run] = HumanoidClips.Run,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions = kit?.Actions ?? (mage
                ? [new(CharacterAnimator.Attack, HumanoidClips.EnergyBlast)]
                : [new(CharacterAnimator.Attack, HumanoidClips.RightPunch)
                {
                    Hits = [Hit("fist", HumanoidClips.RightPunch, "strike", "recover", "right-hand", new(1))],
                }]),
            Movement = PersonBuild.Standard.Movement(),
            Colliders = PersonLegHurt(),
        };
        return new(name, character, control with { Range = kit?.Range ?? (mage ? 8f : .85f), Combo = kit?.Combo ?? 1 })
        {
            Health = health,
            EditorColor = color,
            Spells = mage ? [.. SpellCatalog.All.Where(spell => !spell.IsSelfCast && spell.Delivery != SpellDelivery.None)] : [],
            Loadout = kit is not null && seed is null ? value => CreateUndead(resources, key, value) : null,
        };

        Armament Equip(WeaponId weapon) => Arm(resources.Get<WeaponDefinition>(weapon.Id), PersonMounts, 1,
            static clip => clip, null, centaurCharge: false, scrapeTime: 0);
    }
}
