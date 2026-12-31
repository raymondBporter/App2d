using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Simulation.Player;

namespace App2d.Cast;

/// <summary>
/// The enemies built on the person skeleton. Each is a <see cref="Humanoid"/>: a build, a look, a weapon and a temperament.
/// To add one, write its recipe here and list it in <c>EnemyDefinitions</c>.
/// </summary>
public static partial class Roster
{
    private const string SpearGuardKey = "spear-guard";
    private const string CinderArcherKey = "cinder-gunner";
    private const string MaulBruteKey = "maul-brute";
    private const string ClubCavemanKey = "club-caveman";
    private const string RockThrowerKey = "rock-thrower";
    private const string ShieldDefenderKey = "shield-defender";
    private const string SwordsmanKey = "swordsman";
    private const string WingedThrowerKey = "winged-thrower";

    private const string MinotaurSwordKey = "minotaur-sword";
    private const string MinotaurFalchionKey = "minotaur-falchion";
    private const string MinotaurHammerKey = "minotaur-hammer";
    private const string MinotaurClubKey = "minotaur-club";
    private const string MinotaurAxeKey = "minotaur-axe";
    private const string MinotaurSpearKey = "minotaur-spear";

    /// <summary>A caveman in a spotted hide of this colour, with brown hair and a beard.</summary>
    private static PersonLook CavemanLook(string hide) => new()
    {
        Face = "smug",
        Shirt = hide,
        Spotted = true,
        Wrap = hide,
        Hair = new(PersonHair.Brown, Beard: true),
    };

    /// <summary>A tall, thin guard who thrusts a spear.</summary>
    public static EnemyType SpearGuard => ResolveEnemy(SpearGuardKey);

    private static Humanoid SpearGuardRecipe() => new(SpearGuardKey, "Spear guard", "spear")
    {
        Build = PersonBuild.Lanky,
        Look = new() { Shirt = "#d9e2ef" },
        Control = new() { WalkSpeed = .9f, Cooldown = 1.1f },
        EditorColor = new(150, 190, 230),
    };

    /// <summary>An archer in a spotted hide.</summary>
    public static EnemyType CinderArcher => ResolveEnemy(CinderArcherKey);

    private static Humanoid CinderArcherRecipe() => new(CinderArcherKey, "Cinder archer", "bow")
    {
        Build = PersonBuild.Caveman,
        Look = CavemanLook(PersonWardrobe.HideRusset) with { Hair = new(PersonHair.Russet, Large: true, Beard: true), Feet = Footwear.Sandals },
        Control = new() { WalkSpeed = 1.4f },
        Health = 7,
        EditorColor = new(240, 210, 110),
    };

    /// <summary>A broad brute who slams a hammer.</summary>
    public static EnemyType MaulBrute => ResolveEnemy(MaulBruteKey);

    private static Humanoid MaulBruteRecipe() => new(MaulBruteKey, "Maul brute", "hammer")
    {
        Build = PersonBuild.Brute,
        Look = new() { Face = "angry", Wrap = PersonWardrobe.HideOchre, Hair = new(PersonHair.Brown, Beard: true), Feet = Footwear.Boots },
        Gait = Gait.Heavy,
        Control = new() { WalkSpeed = 1.1f },
        Range = 1.3f,
        Health = 22,
        KnockbackResistance = 3,
        EditorColor = new(240, 160, 100),
    };

    /// <summary>A caveman who runs in and slams a club.</summary>
    public static EnemyType ClubCaveman => ResolveEnemy(ClubCavemanKey);

    private static Humanoid ClubCavemanRecipe() => new(ClubCavemanKey, "Club caveman", "wooden-club")
    {
        Build = PersonBuild.Caveman,
        Look = CavemanLook(PersonWardrobe.HideOchre),
        Gait = Gait.Run,
        Control = new() { WalkSpeed = 2.5f, VerticalRange = .75f, Cooldown = .35f, RespectTerrain = true },
        Range = 1.15f,
        Health = 9,
        EditorColor = new(215, 163, 72),
    };

    /// <summary>A caveman who keeps his distance and lobs rocks from a bag.</summary>
    public static EnemyType RockThrower => ResolveEnemy(RockThrowerKey);

    private static Humanoid RockThrowerRecipe() => new(RockThrowerKey, "Rock thrower", "rock-bag")
    {
        Build = PersonBuild.Caveman with { Arms = 1.05f },
        Look = new() { Face = "smug", Wrap = PersonWardrobe.HideRusset, Hair = new(PersonHair.Brown, Large: true, Beard: true) },
        Gait = Gait.Run,
        Control = new() { WalkSpeed = 1.8f, VerticalRange = 3, Cooldown = .7f, RetreatRange = 2, RespectTerrain = true },
        Range = 7,
        Health = 6,
        EditorColor = new(83, 142, 137),
    };

    /// <summary>A caveman behind a round shield, who opens his guard only to bash with it.</summary>
    public static EnemyType ShieldDefender => ResolveEnemy(ShieldDefenderKey);

    private static Humanoid ShieldDefenderRecipe() => new(ShieldDefenderKey, "Round shield defender", "round-shield")
    {
        Build = PersonBuild.Caveman,
        Look = CavemanLook(PersonWardrobe.HideOchre),
        Control = new() { WalkSpeed = .8f, VerticalRange = .75f, Cooldown = .5f, RespectTerrain = true },
        Health = 8,
        KnockbackResistance = 1.5f,
        EditorColor = new(145, 162, 118),
    };

    /// <summary>A soldier in plate who fights with the player's own sword: the same three swings, slowed so each can be read.</summary>
    public static EnemyType Swordsman => ResolveEnemy(SwordsmanKey);

    private static Humanoid SwordsmanRecipe() => new(SwordsmanKey, "Swordsman", "sword")
    {
        Build = PersonBuild.Standard with { Skin = "#e9d3bd" },
        Look = new()
        {
            Face = "angry",
            Shirt = "#3f4756",
            Hair = new(PersonHair.Brown),
            Feet = Footwear.Boots,
            Armor = [("armor/plate-cuirass", PersonSkeleton.BodyArt), ("armor/plate-pauldron", PersonSkeleton.RightShoulderArt)],
        },
        Control = new() { WalkSpeed = 1.6f, VerticalRange = .9f, Cooldown = 1.1f, RespectTerrain = true },
        Health = 12,
        KnockbackResistance = 1.3f,
        EditorColor = new(170, 178, 196),
    };

    /// <summary>A javelin thrower with wings, who keeps to the air above its target.</summary>
    public static EnemyType WingedThrower => ResolveEnemy(WingedThrowerKey);

    private static Humanoid WingedThrowerRecipe() => new(WingedThrowerKey, "Winged javelin thrower", "throwing-spears")
    {
        Build = PersonBuild.Standard with { Skin = "#f3dcc6" },
        Look = new() { Face = "smug", Wrap = PersonWardrobe.HideOchre, Hair = new(PersonHair.Russet, Large: true) },
        Control = new() { Cooldown = 1.3f, Flight = new(HoverHeight: 2.4f, Speed: 3.4f, ReadyDistance: 2) },
        Health = 6,
        KnockbackResistance = .9f,
        EditorColor = new(214, 205, 180),
    };

    public static EnemyType MinotaurSword => ResolveEnemy(MinotaurSwordKey);
    public static EnemyType MinotaurFalchion => ResolveEnemy(MinotaurFalchionKey);
    public static EnemyType MinotaurHammer => ResolveEnemy(MinotaurHammerKey);
    public static EnemyType MinotaurClub => ResolveEnemy(MinotaurClubKey);
    public static EnemyType MinotaurAxe => ResolveEnemy(MinotaurAxeKey);
    public static EnemyType MinotaurSpear => ResolveEnemy(MinotaurSpearKey);

    /// <summary>A soldier in scattered plate with a bull head, who lowers its horns to charge from afar and fights with its weapon up close.</summary>
    private static Humanoid MinotaurRecipe(string key, string name, WeaponId weapon, int armorSeed) => new(key, name, weapon.Id)
    {
        BullHead = true,
        Look = new() { Shirt = "#3f4756", ArmorSeed = armorSeed },
        Control = new()
        {
            WalkSpeed = 1.7f,
            VerticalRange = 1.15f,
            ChargeRange = 5.4f,
            ChargeSpeed = 6.5f,
            ChargeStartSeconds = Minotaur.RushStart,
            ChargeEndSeconds = Minotaur.BrakeStart,
            BrakeSeconds = .3f,
            Cooldown = .85f,
            RespectTerrain = true,
        },
        Health = 15,
        KnockbackResistance = 2f,
        EditorColor = new(96, 184, 142),
    };
}
