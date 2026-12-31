using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
namespace App2d.Cast;

/// <summary>
/// Enemies nobody designed: each is a <see cref="Humanoid"/> rolled from a seed, so the same seed is always the same enemy.
/// Raise <see cref="RabbleCount"/> for more of them, or change what <see cref="RandomHumanoid"/> picks from.
/// </summary>
public static partial class Roster
{
    /// <summary>How many rolled enemies levels can place, as "rabble-01" upward.</summary>
    public const int RabbleCount = 24;

    private static string RabbleKey(int number) => $"rabble-{number:00}";

    /// <summary>The rolled enemy with this number, from 1 to <see cref="RabbleCount"/>.</summary>
    public static EnemyType Rabble(int number) => ResolveEnemy(RabbleKey(number));

    private static (string Key, Func<GameResources, EnemyType> Create) RabbleDefinition(int number) =>
        (RabbleKey(number), resources => CreateHumanoid(resources, RandomHumanoid(RabbleKey(number), number)));

    /// <summary>Every weapon a person can be armed with, and what someone who carries it is called.</summary>
    private static readonly (string Weapon, string Title)[] RabbleWeapons =
    [
        ("sword", "swordsman"), ("falchion", "reaver"), ("spear", "pikeman"), ("short-spear", "lancer"), ("axe", "axeman"),
        ("hammer", "mauler"), ("wooden-club", "bruiser"), ("round-shield", "shieldbearer"), ("bow", "archer"),
        ("rock-bag", "rock thrower"), ("throwing-spears", "javelineer"),
    ];

    private static readonly string[] RabbleSkins = ["#fff8e7", "#f3dcc6", "#ead6c1", "#e9d3bd", "#d2a57c", "#9c6b4a"];
    private static readonly string[] RabbleShirts = ["#d9e2ef", "#d8e9db", "#3f4756", "#8a4b3c", "#c9b458", "#5d7a8c"];
    private static readonly string[] RabbleFaces = ["relaxed", "smug", "angry", "grumpy", "determined", "focused"];

    /// <summary>
    /// Rolls a whole enemy from a seed. It is one of three kinds: a soldier of standard build in scattered plate, a winged
    /// one who throws or shoots from the air, or a tribesman whose build is anything from lanky to brute. Its speed, health
    /// and how hard it is to knock back follow from the build and the weapon, so a wide one with a hammer is slow and tough.
    /// </summary>
    private static Humanoid RandomHumanoid(string key, int seed)
    {
        var rng = new Random(seed);
        T Pick<T>(IReadOnlyList<T> options) => options[rng.Next(options.Count)];
        float Vary(float around, float by) => around + (rng.NextSingle() * 2 - 1) * by;
        bool Chance(int percent) => rng.Next(100) < percent;

        var (weapon, title) = Pick(RabbleWeapons);
        var ranged = weapon is "bow" or "rock-bag" or "throwing-spears";
        var skin = Pick(RabbleSkins);
        var winged = ranged && Chance(25);
        var armored = !winged && Chance(35);

        PersonBuild build;
        string kind;
        if (winged || armored)
        {
            // Wings are grafted onto the standard skeleton, and plate is cut for it.
            (build, kind) = (PersonBuild.Standard with { Skin = skin }, winged ? "Winged" : "Armored");
        }
        else
        {
            var (basis, name) = Pick<(PersonBuild, string)>([(PersonBuild.Standard, "Wiry"), (PersonBuild.Caveman, "Stocky"), (PersonBuild.Lanky, "Lanky"), (PersonBuild.Brute, "Hulking")]);
            build = basis with
            {
                Legs = Vary(basis.Legs, .06f),
                Torso = Vary(basis.Torso, .05f),
                Arms = Vary(basis.Arms, .06f),
                Width = Vary(basis.Width, .08f),
                Head = Vary(basis.Head, .05f),
                Skin = skin,
            };
            kind = name;
        }

        var hairColor = Chance(50) ? PersonHair.Brown : PersonHair.Russet;
        var hide = Chance(50) ? PersonWardrobe.HideOchre : PersonWardrobe.HideRusset;
        var look = armored
            ? new PersonLook { Face = Pick(RabbleFaces), Shirt = Pick(RabbleShirts), ArmorSeed = rng.Next(), Feet = Footwear.Boots }
            : new PersonLook
            {
                Face = Pick(RabbleFaces),
                Shirt = Chance(60) ? (Chance(50) ? hide : Pick(RabbleShirts)) : null,
                Wrap = Chance(70) ? hide : null,
                Hair = Chance(85) ? new(hairColor, Large: Chance(40), Beard: Chance(50)) : null,
                Feet = Pick<Footwear>([Footwear.None, Footwear.None, Footwear.Sandals, Footwear.Boots]),
            };
        // A shirt in a hide's colour is a hide.
        if (look.Shirt == hide) look = look with { Spotted = true };

        // Wide is slow and long-legged is quick; a ranged one hangs back rather than running in.
        var heavy = build.Width > 1.25f;
        var speed = ranged ? Vary(1.6f, .2f) : heavy ? Vary(1.1f, .1f) : Vary(1.9f, .5f) * build.Legs;
        var control = new EnemyControl
        {
            WalkSpeed = speed,
            VerticalRange = ranged ? 3 : .9f,
            Cooldown = Vary(ranged ? 1.1f : .8f, .3f),
            RetreatRange = ranged && !winged ? 2 : 0,
            RespectTerrain = true,
            Flight = winged ? new(HoverHeight: Vary(2.6f, .4f), Speed: Vary(3.2f, .4f), ReadyDistance: 2) : null,
        };

        return new(key, $"Rabble {seed}: {kind.ToLowerInvariant()} {title}", weapon)
        {
            Build = build,
            Look = look,
            Gait = heavy ? Gait.Heavy : speed > 2 ? Gait.Run : Gait.Walk,
            Control = control,
            Health = Math.Max(3, (int)MathF.Round(8 * build.Width * build.Width * build.Torso) + (armored ? 4 : 0) - (ranged ? 2 : 0)),
            KnockbackResistance = Math.Clamp(build.Width * build.Width * (armored ? 1.3f : 1), .8f, 3),
            EditorColor = new((byte)rng.Next(90, 240), (byte)rng.Next(90, 240), (byte)rng.Next(90, 240)),
        };
    }
}
