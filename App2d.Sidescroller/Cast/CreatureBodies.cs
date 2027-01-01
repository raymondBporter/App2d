using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Actors;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Library.Actors.Flyers;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Library.Actors.Spiders;
using App2d.Core.Library.Actors.Toads;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>Assign the game's combat layers and hit groups once per body shared by the roster.</summary>
internal static class CreatureBodies
{
    private static readonly QuadrupedContacts Hoofed = new()
    {
        Torso = Layers.HurtRole,
        Legs = Layers.HurtRole,
        HindFeet = Layers.HurtRole,
        FrontFeet = new(Layers.HurtRole | Layers.AttackRole, "hooves")
    };

    private static readonly QuadrupedContacts Horned = Hoofed with
    {
        Shoulders = Layers.HurtRole,
        Head = new(Layers.HurtRole | Layers.AttackRole, "horns"),
        Horns = new(Layers.AttackRole, "horns")
    };

    private static readonly QuadrupedContacts Paws = new()
    {
        Torso = Layers.HurtRole,
        Shoulders = Layers.HurtRole,
        Head = new(Layers.HurtRole),
        Legs = Layers.HurtRole,
        HindFeet = Layers.HurtRole,
        FrontFeet = new(Layers.HurtRole)
    };

    private static readonly PartContact Slam = new(Layers.HurtRole | Layers.AttackRole, "slam");

    public static ImmutableArray<Attachment> Horse { get; } = QuadrupedBodies.Horse(Hoofed);
    public static ImmutableArray<Attachment> Bull { get; } = QuadrupedBodies.Bull(Horned);
    public static ImmutableArray<Attachment> Cow { get; } = [.. QuadrupedBodies.Bull(Hoofed with
    {
        Shoulders = Layers.HurtRole,
        Head = new(Layers.HurtRole | Layers.AttackRole),
        FrontFeet = new(Layers.HurtRole),
    }).Where(piece => piece.Name is not ("near-horn" or "far-horn"))];
    private static readonly QuadrupedContacts BearContacts = Paws with
    {
        FrontFeet = new(Layers.HurtRole | Layers.AttackRole, "claws")
    };
    public static ImmutableArray<Attachment> Bear { get; } = QuadrupedBodies.Bear(BearContacts);
    public static ImmutableArray<Attachment> BlackBear { get; } = QuadrupedBodies.Bear(BearContacts,
        fur: "#222733", shadow: "#10141e", ruff: "#404959", muzzle: "#d7a972");
    public static ImmutableArray<Attachment> GrizzlyBear { get; } = QuadrupedBodies.Bear(BearContacts,
        fur: "#463331", shadow: "#2d2226", ruff: "#79604f", muzzle: "#b48c67");
    public static ImmutableArray<Attachment> PolarBear { get; } = QuadrupedBodies.Bear(BearContacts,
        fur: "#fff9e6", shadow: "#96aec2", ruff: "#dce7eb", muzzle: "#f4e2c7");
    private static readonly QuadrupedContacts WolfContacts = Paws with
    {
        Muzzle = Layers.HurtRole,
        Jaw = new(Layers.AttackRole, "bite")
    };
    public static ImmutableArray<Attachment> BigCat(BigCatKind kind) => QuadrupedBodies.BigCat(WolfContacts, kind);

    public static ImmutableArray<Attachment> Wolf { get; } = QuadrupedBodies.Wolf(WolfContacts,
        coat: "#91969c", dark: "#535963", light: "#ede9df");
    public static ImmutableArray<Attachment> DireWolf { get; } = QuadrupedBodies.Wolf(WolfContacts,
        coat: "#484452", dark: "#2d2a38", light: "#948993");
    public static ImmutableArray<Attachment> TimberWolf { get; } = QuadrupedBodies.Wolf(WolfContacts,
        coat: "#bd8350", dark: "#543e36", light: "#ffe4b7");
    public static ImmutableArray<Attachment> WhiteWolf { get; } = QuadrupedBodies.Wolf(WolfContacts,
        coat: "#edf5fc", dark: "#b8ccdc", light: "#fffefa");
    public static ImmutableArray<Attachment> Hawk { get; } = HawkBody.Build(new(
        Body: Layers.HurtRole, Head: Layers.HurtRole, Beak: new(Layers.HurtRole | Layers.AttackRole, "beak")));
    public static ImmutableArray<Attachment> GiantToad { get; } = ToadBody.Build(new(Slam, Slam, Slam, Layers.HurtRole));
    public static ImmutableArray<Attachment> GiantRat { get; } = QuadrupedBodies.Rat(Paws with
    {
        Jaw = new(Layers.AttackRole, "bite")
    });
    public static ImmutableArray<Attachment> GiantSnake { get; } = SnakeBody.Build(new(Layers.HurtRole), new(Layers.AttackRole, "bite"));
    public static ImmutableArray<Attachment> IceSerpent { get; } = SnakeBody.Build(new(Layers.HurtRole), new(Layers.AttackRole, "bite"),
        back: "#409dd2", belly: "#edfaff", mark: "#9ff6ff", ink: "#19385a");
    public static ImmutableArray<Attachment> GiantSpider { get; } = SpiderBody.Build(new(new(Layers.HurtRole), new(Layers.AttackRole, "bite")));
    public static ImmutableArray<Attachment> Alligator { get; } = QuadrupedBodies.Alligator(Paws with
    {
        Jaw = new(Layers.HurtRole | Layers.AttackRole, "bite")
    });
    public static ImmutableArray<Attachment> Ratman { get; } = RatmanBody.Build(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> Lizardman { get; } = LizardmanBody.Build(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> Undead { get; } = UndeadBody.Build(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> RedUndead { get; } = UndeadBody.Build(PersonBuild.CombatContacts,
        ivory: UndeadBody.RedIvory, shade: UndeadBody.RedShade, ember: UndeadBody.RedEmber);
    public static ImmutableArray<Attachment> Zombie { get; } = ZombieBody.Build(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> DiseasedCorpse { get; } = ZombieBody.BuildDiseased(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> Mutant { get; } = MutantBody.Build(PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> Lich { get; } = LichBody.Build(.94f, .82f, PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> CentaurBody { get; } = Centaur.BuildBody(Hoofed, PersonBuild.CombatContacts);
    public static ImmutableArray<Attachment> MinotaurBody { get; } = Minotaur.BuildBody(PersonBuild.CombatContacts, Horned.Head, Horned.Horns);

    private static readonly DragonContacts DragonContacts = new(
        Body: Layers.HurtRole,
        Head: Layers.HurtRole,
        Bite: new(Layers.HurtRole | Layers.AttackRole, "bite"),
        Claws: new(Layers.AttackRole, "claws"));

    public static ImmutableArray<Attachment> FireDragon { get; } = DragonBody.Fire(DragonContacts);
    public static ImmutableArray<Attachment> IceDragon { get; } = DragonBody.Ice(DragonContacts);
    public static ImmutableArray<Attachment> BoneDragon { get; } = DragonBody.Bone(DragonContacts);
    public static ImmutableArray<Attachment> Drake { get; } = DragonBody.Drake(DragonContacts);
}
