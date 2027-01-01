using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Library.Actors.Hybrids;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>
/// A person's proportions and skin; 1 is the standard build the clips are made for. The skeleton, the body drawn on it, the
/// shape it moves through the world as and its leg hurt shapes all follow from these.
/// </summary>
internal sealed record PersonBuild(float Legs = 1, float Torso = 1, float Arms = 1, float Width = 1, float Head = 1, string Skin = "#fff8e7")
{
    public static readonly PersonBuild Standard = new();
    /// <summary>Short in the leg and a little broad, with a big head.</summary>
    public static readonly PersonBuild Caveman = new(.9f, .95f, .95f, 1.05f, 1.05f, "#f3dcc6");
    /// <summary>Tall and thin.</summary>
    public static readonly PersonBuild Lanky = new(1.2f, 1.12f, 1.15f, .8f, .92f);
    /// <summary>Half again as wide as anyone else.</summary>
    public static readonly PersonBuild Brute = new(.95f, 1.05f, 1.1f, 1.45f, .95f, "#ead6c1");

    /// <summary>Whether the skeleton is the standard one, which wings and a bull head are grafted onto.</summary>
    public bool StandardProportions => Legs == 1 && Torso == 1 && Arms == 1 && Width == 1;

    public Skeleton2D Skeleton() => StandardProportions ? PersonSkeleton.Skeleton : PersonSkeleton.Build(Legs, Torso, Arms, Width);

    internal static readonly PersonContacts CombatContacts = new()
    {
        Torso = Layers.HurtRole,
        Head = Layers.HurtRole,
        LeftHand = Layers.AttackRole,
        RightHand = Layers.AttackRole,
        LeftFoot = Layers.HurtRole,
        RightFoot = Layers.HurtRole
    };

    public ImmutableArray<Attachment> Body() => PersonBody.Build(Torso, Width, Head, Skin, CombatContacts);

    /// <summary>The shape it moves through the world as: feet at the origin, as tall as its legs and torso make it.</summary>
    public Rectangle2D Movement()
    {
        var height = .78f * Legs + 1.03f * Torso - .105f;
        return Rectangle2D.FromSize(.55f * Math.Clamp(Width, .8f, 1.3f), height, new(0, height / 2));
    }
}

internal enum Footwear { None, Boots, Sandals }

/// <summary>Wild hair, and the beard that goes with it.</summary>
internal sealed record PersonHairLook(string Color, bool Large = false, bool Beard = false);

/// <summary>What a person looks like apart from their build and what they hold. Everything is optional.</summary>
internal sealed record PersonLook
{
    /// <summary>The face's expression.</summary>
    public string Face { get; init; } = PersonFace.Default;
    /// <summary>The colour of a shirt fitted to the build; <see cref="Spotted"/> makes it a hide worn over one shoulder.</summary>
    public string? Shirt { get; init; }
    public bool Spotted { get; init; }
    /// <summary>The colour of a hide wrapped round the waist.</summary>
    public string? Wrap { get; init; }
    public PersonHairLook? Hair { get; init; }
    public Footwear Feet { get; init; }
    /// <summary>Armor pieces by part key, each on the mount it is made for.</summary>
    public ImmutableArray<(string Part, MountId Mount)> Armor { get; init; } = [];
    /// <summary>
    /// Scatters plate over the upper body from this seed instead: always a cuirass, then a random mix of shoulders, arms,
    /// gloves and a helmet. It brings its own hair, or a helmet in place of the face.
    /// </summary>
    public int? ArmorSeed { get; init; }
}

/// <summary>How someone gets about on foot.</summary>
internal enum Gait { Walk, Heavy, Run }

/// <summary>
/// One enemy on the person skeleton: a build, a look, a weapon and a temperament. The weapon brings its own attack, damage,
/// reach and whatever it is carried in, so a new enemy is a new combination of these and nothing else.
/// </summary>
/// <param name="Weapon">The weapon's id in <see cref="WeaponCatalog"/>.</param>
internal sealed record Humanoid(string Key, string Name, string Weapon)
{
    public PersonBuild Build { get; init; } = PersonBuild.Standard;
    public PersonLook Look { get; init; } = new();
    public Gait Gait { get; init; }
    public SkeletonClip2D? Idle { get; init; }
    public SkeletonClip2D? Walk { get; init; }
    /// <summary>How it moves and picks its fights. One that has a <see cref="EnemyControl.Flight"/> grows wings.</summary>
    public EnemyControl Control { get; init; } = new();
    /// <summary>How near its target must be before it attacks. The weapon's own reach when not given.</summary>
    public float? Range { get; init; }
    /// <summary>A bull head in place of its own, which it lowers to charge from afar.</summary>
    public bool BullHead { get; init; }
    public int Health { get; init; } = 3;
    public float KnockbackResistance { get; init; } = 1;
    public Color4b EditorColor { get; init; } = new(215, 163, 72);
}

public static partial class Roster
{
    /// <summary>A graft keeps its host's numbering, so this carries the person's mounts onto anyone built on a person.</summary>
    private static SkeletonMap2D PersonMounts => Minotaur.Graft.Host;

    private static EnemyType CreateHumanoid(GameResources resources, Humanoid who, ImmutableArray<Attachment>? customBody = null)
    {
        var (build, look) = (who.Build, who.Look);
        var wings = who.Control.Flight is null ? null : Wings.OnPerson;
        if (wings is not null && who.BullHead) throw new InvalidDataException($"'{who.Key}' cannot have both wings and a bull head.");
        if ((wings is not null || who.BullHead) && !build.StandardProportions)
            throw new InvalidDataException($"'{who.Key}' needs the standard proportions: wings and bull heads are grafted onto the standard skeleton.");

        // In the air the attack plays over the beating wings.
        var kit = Arm(resources.Get<WeaponDefinition>(who.Weapon), PersonMounts, 1f, static clip => clip, wings is null ? null : PersonSkeleton.UpperBody, centaurCharge: false, scrapeTime: 0f);

        var humanHead = !who.BullHead && customBody is null;
        var hasHelmet = false;
        var armor = look.ArmorSeed is { } seed
            ? RandomUpperArmor(resources, seed, allowHelmet: humanHead, out hasHelmet)
            : [.. look.Armor.Select(piece => resources.Get<CharacterPart>(piece.Part).Bind(piece.Mount))];

        var worn = ImmutableArray.CreateBuilder<Worn>();
        if (look.Shirt is { } shirt)
        {
            var part = look.Spotted ? PersonWardrobe.SpottedHide(shirt, build.Skin, build.Torso, build.Width) : PersonWardrobe.Shirt(shirt, build.Torso, build.Width);
            worn.Add(part.Wear(PersonSkeleton.BodyArt));
        }
        if (humanHead && !hasHelmet) worn.Add(PersonFace.Wear(PersonSkeleton.HeadArt, build.Head, look.Face));
        worn.Add(kit.Held);
        if (look.Wrap is { } wrap) worn.Add(new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, wrap, wide: build.Width > 1.25f)));
        if (look.Hair is { } hair && humanHead && look.ArmorSeed is null)
        {
            worn.Add(new("hair", PersonSkeleton.HeadArt, PersonHair.Wild(PersonSkeleton.HeadArt, hair.Color, hair.Large)));
            if (hair.Beard) worn.Add(new("beard", PersonSkeleton.HeadArt, PersonHair.Beard(PersonSkeleton.HeadArt, hair.Color, hair.Large)));
        }
        if (look.Feet != Footwear.None)
        {
            var (key, name) = look.Feet == Footwear.Boots ? ("gear/boot", "boot") : ("gear/sandal", "sandal");
            worn.Add(resources.Get<CharacterPart>(key).Wear(PersonSkeleton.LeftFootArt, $"{name}-left"));
            worn.Add(resources.Get<CharacterPart>(key).Wear(PersonSkeleton.RightFootArt, $"{name}-right"));
        }

        var idle = kit.Idle ?? who.Idle ?? HumanoidClips.Idle;
        var roles = new Dictionary<string, SkeletonClip2D>
        {
            [CharacterAnimator.Idle] = wings?.Beating(idle) ?? idle,
            [CharacterAnimator.Hit] = HumanoidClips.Hit,
            [CharacterAnimator.Death] = HumanoidClips.Death,
        };
        if (wings is null)
        {
            roles[CharacterAnimator.Walk] = kit.Walk ?? who.Walk ?? who.Gait switch
            {
                Gait.Heavy => HumanoidClips.HeavyWalk,
                Gait.Run => HumanoidClips.Run,
                _ => HumanoidClips.Walk,
            };
            roles[CharacterAnimator.Run] = HumanoidClips.Run;
            roles["jump"] = HumanoidClips.StandingJump;
        }

        var actions = kit.Actions;
        if (who.BullHead)
        {
            roles[CharacterAnimator.ChargeWindup] = HumanoidClips.FootScrape;
            roles[CharacterAnimator.ChargeRush] = HumanoidClips.Run;
            roles[CharacterAnimator.ChargeBrake] = HumanoidClips.ChargeBrake;
            actions = actions.Add(new(CharacterAnimator.Charge, Minotaur.HornCharge)
            {
                Mask = Minotaur.UpperBody,
                BlendIn = .12f,
                BlendOut = .24f,
                UninterruptibleUntil = Minotaur.BrakeStart,
                Hits = [new("horns", Minotaur.RushStart, Minotaur.BrakeStart, "horns", new(4, "heavy"))],
                Cues =
                [
                    new("scrape", HumanoidClips.FootScrape.Marker("scrape")!.Value, "charge-scrape"),
                    new("rush", Minotaur.RushStart, "charge-rush"),
                    new("brake", Minotaur.BrakeStart, "charge-stop"),
                ],
            });
        }

        var character = new Combatant
        {
            Name = who.Key,
            Skeleton = who.BullHead ? Minotaur.Skeleton : wings?.Skeleton ?? build.Skeleton(),
            Body = [.. wings?.Art ?? [], .. customBody ?? (who.BullHead ? CreatureBodies.MinotaurBody : build.Body()), .. armor, .. kit.Carrier],
            Worn = worn.ToImmutable(),
            Roles = roles,
            Actions = actions,
            Movement = build.Movement(),
            Colliders = PersonLegHurt(build.Legs, build.Width),
        };
        return new(who.Name, character, who.Control with { Range = who.Range ?? kit.Range, Combo = kit.Combo })
        {
            Health = who.Health,
            KnockbackResistance = who.KnockbackResistance,
            EditorColor = who.EditorColor,
        };
    }
}
