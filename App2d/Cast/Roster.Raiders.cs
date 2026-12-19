using App2d.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using CentaurRig = App2d.Cast.Skeletons.Centaur;

namespace App2d.Cast;

/// <summary>
/// Mix-and-match raiders built by grafting existing skeletons, scattering random upper-body armor pieces (cuirass plus
/// shoulders, arm plates, gloves, and optional helmets where a human head sits), and binding weapons from <see cref="WeaponCatalog"/>.
/// </summary>
public static partial class Roster
{
    private const string DinoCentaurSwordKey = "dino-centaur-sword";
    private const string DinoCentaurFalchionKey = "dino-centaur-falchion";
    private const string DinoCentaurAxeKey = "dino-centaur-axe";
    private const string DinoCentaurSpearKey = "dino-centaur-spear";
    private const string DinoCentaurJavelinKey = "dino-centaur-javelin";

    private const string CentaurHammerKey = "centaur-hammer";
    private const string CentaurAxeKey = "centaur-axe";

    private const string DinoChargerSwordKey = "dino-charger-sword";
    private const string DinoChargerFalchionKey = "dino-charger-falchion";
    private const string DinoChargerHammerKey = "dino-charger-hammer";
    private const string DinoChargerClubKey = "dino-charger-club";
    private const string DinoChargerAxeKey = "dino-charger-axe";
    private const string DinoChargerSpearKey = "dino-charger-spear";

    public static EnemyType DinoCentaurSword => ResolveEnemy(DinoCentaurSwordKey);
    public static EnemyType DinoCentaurFalchion => ResolveEnemy(DinoCentaurFalchionKey);
    public static EnemyType DinoCentaurAxe => ResolveEnemy(DinoCentaurAxeKey);
    public static EnemyType DinoCentaurSpear => ResolveEnemy(DinoCentaurSpearKey);
    public static EnemyType DinoCentaurJavelin => ResolveEnemy(DinoCentaurJavelinKey);

    public static EnemyType CentaurHammer => ResolveEnemy(CentaurHammerKey);
    public static EnemyType CentaurAxe => ResolveEnemy(CentaurAxeKey);

    public static EnemyType DinoChargerSword => ResolveEnemy(DinoChargerSwordKey);
    public static EnemyType DinoChargerFalchion => ResolveEnemy(DinoChargerFalchionKey);
    public static EnemyType DinoChargerHammer => ResolveEnemy(DinoChargerHammerKey);
    public static EnemyType DinoChargerClub => ResolveEnemy(DinoChargerClubKey);
    public static EnemyType DinoChargerAxe => ResolveEnemy(DinoChargerAxeKey);
    public static EnemyType DinoChargerSpear => ResolveEnemy(DinoChargerSpearKey);

    private static readonly string[] GlovePartKeys = ["armor/plate-gauntlet", "gear/glove-steel", "gear/glove-leather"];

    /// <summary>
    /// Builds a deterministic random upper-body armor loadout on <see cref="PersonSkeleton"/> mounts: always a cuirass on the
    /// torso, plus at least two random arm, shoulder, glove, gorget, or helmet pieces. Leg mounts are untouched so centaurs
    /// work, and <paramref name="allowHelmet"/> keeps helmets off dino-headed fighters.
    /// </summary>
    private static ImmutableArray<Attachment> RandomUpperArmor(GameResources resources, int seed, bool allowHelmet, out bool hasHelmet)
    {
        var rng = new Random(seed);
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        pieces.Add(resources.Get<CharacterPart>("armor/plate-cuirass").Bind(PersonSkeleton.BodyArt));

        hasHelmet = allowHelmet && rng.Next(100) < 45;
        if (hasHelmet)
            pieces.Add(resources.Get<CharacterPart>("armor/plate-helmet").Bind(PersonSkeleton.HeadArt));

        if (allowHelmet && rng.Next(100) < 40)
            pieces.Add(resources.Get<CharacterPart>("armor/plate-gorget").Bind(PersonSkeleton.NeckArt));

        void MaybePair(string partKey, MountId left, MountId right, int chancePercent)
        {
            var part = resources.Get<CharacterPart>(partKey);
            if (rng.Next(100) < chancePercent) pieces.Add(part.Bind(left));
            if (rng.Next(100) < chancePercent) pieces.Add(part.Bind(right));
        }

        MaybePair("armor/plate-pauldron", PersonSkeleton.LeftShoulderArt, PersonSkeleton.RightShoulderArt, 55);
        MaybePair("armor/plate-rerebrace", PersonSkeleton.LeftUpperArmArt, PersonSkeleton.RightUpperArmArt, 45);
        MaybePair("armor/plate-vambrace", PersonSkeleton.LeftForearmArt, PersonSkeleton.RightForearmArt, 50);

        if (rng.Next(100) < 70)
        {
            var glove = resources.Get<CharacterPart>(GlovePartKeys[rng.Next(GlovePartKeys.Length)]);
            var mode = rng.Next(4); // 0..1: both hands, 2: left only, 3: right only
            if (mode != 3) pieces.Add(glove.Bind(PersonSkeleton.LeftHandArt));
            if (mode != 2) pieces.Add(glove.Bind(PersonSkeleton.RightHandArt));
        }

        // Guarantee visible random variety beyond the cuirass alone.
        if (pieces.Count < 3)
        {
            pieces.Add(resources.Get<CharacterPart>("armor/plate-pauldron").Bind(
                rng.Next(2) == 0 ? PersonSkeleton.LeftShoulderArt : PersonSkeleton.RightShoulderArt));
            var glove = resources.Get<CharacterPart>(GlovePartKeys[rng.Next(GlovePartKeys.Length)]);
            pieces.Add(glove.Bind(PersonSkeleton.LeftHandArt));
            pieces.Add(glove.Bind(PersonSkeleton.RightHandArt));
        }

        if (!hasHelmet && allowHelmet)
        {
            var hairColor = rng.Next(2) == 0 ? PersonHair.Brown : PersonHair.Russet;
            pieces.Add(rng.Next(3) == 0
                ? resources.Get<CharacterPart>("gear/hair-short").Bind(PersonSkeleton.HeadArt)
                : PersonHair.Wild(PersonSkeleton.HeadArt, hairColor, large: rng.Next(2) == 0));
        }

        return pieces.ToImmutable();
    }

    private static EnemyType CreateArmoredCentaur(GameResources resources, string key, string displayName, WeaponId weapon, bool dinoBody, int armorSeed)
    {
        var graft = dinoBody ? DinoCentaur.Graft : CentaurRig.Graft;
        var riderScale = dinoBody ? DinoCentaur.RiderScale : CentaurRig.RiderScale;
        var riderMask = dinoBody ? DinoCentaur.Rider : CentaurRig.Rider;
        var item = resources.Get<WeaponDefinition>(weapon.Id);
        var armor = Attachment.Renumbered(RandomUpperArmor(resources, armorSeed, allowHelmet: true, out var hasHelmet), graft.Guest, riderScale);

        SkeletonClip2D RiderClip(SkeletonClip2D personClip) =>
            dinoBody ? DinoCentaur.Person(personClip) : CentaurRig.Person(personClip);

        var (wornWeapon, carrierPieces, actions, meleeRange, combo, isRanged) =
            BuildRaiderWeapon(item, weapon, graft.Guest, riderScale, RiderClip, riderMask, centaurCharge: true,
                scrapeTime: (dinoBody ? DinoCentaur.Dino(BabyTriceratopsClips.BabyTriceratopsScrape) : CentaurRig.Horse(QuadrupedClips.QuadrupedScrape)).Marker("scrape")!.Value);

        var worn = ImmutableArray.CreateBuilder<Worn>();
        if (!hasHelmet)
            worn.Add(PersonFace.Wear(graft.Guest[PersonSkeleton.HeadArt], riderScale, "angry"));
        var shirt = dinoBody ? PersonWardrobe.DarkShirt : PersonWardrobe.LinenShirt;
        worn.Add(shirt.Wear(graft.Guest[PersonSkeleton.BodyArt], localTransform: Similarity2D.FromScale(riderScale)));
        worn.Add(wornWeapon);

        var baseBody = dinoBody ? DinoCentaur.Body : [.. CentaurRig.Body.Select(PaintCoat)];
        var character = new Combatant
        {
            Name = key,
            Skeleton = dinoBody ? DinoCentaur.Skeleton : CentaurRig.Skeleton,
            Body = [.. baseBody, .. armor, .. carrierPieces],
            Worn = worn.ToImmutable(),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = dinoBody ? DinoCentaur.Idle : CentaurRig.Idle,
                [CharacterAnimator.Walk] = dinoBody
                    ? DinoCentaur.Dino(BabyTriceratopsClips.BabyTriceratopsWalk)
                    : CentaurRig.Horse(QuadrupedClips.QuadrupedWalk),
                [CharacterAnimator.ChargeWindup] = dinoBody
                    ? DinoCentaur.Dino(BabyTriceratopsClips.BabyTriceratopsScrape)
                    : CentaurRig.Horse(QuadrupedClips.QuadrupedScrape),
                [CharacterAnimator.ChargeRush] = dinoBody
                    ? DinoCentaur.Dino(BabyTriceratopsClips.BabyTriceratopsRush)
                    : CentaurRig.Horse(QuadrupedClips.QuadrupedRush),
                [CharacterAnimator.ChargeBrake] = dinoBody
                    ? DinoCentaur.Dino(BabyTriceratopsClips.BabyTriceratopsBrake)
                    : CentaurRig.Horse(QuadrupedClips.QuadrupedBrake),
                [CharacterAnimator.Hit] = dinoBody ? DinoCentaur.Hit : CentaurRig.Hit,
                [CharacterAnimator.Death] = dinoBody ? DinoCentaur.Death : Collapse(),
            },
            Actions = actions,
            Movement = dinoBody
                ? Rectangle2D.FromSize(1.16f, 1.75f, new(-.14f, .875f))
                : Rectangle2D.FromSize(1.65f, 2.35f, new(-.22f, 1.175f)),
        };

        var control = isRanged
            ? new EnemyControl
            {
                WalkSpeed = dinoBody ? 1.65f : 1.4f,
                Range = 6.2f,
                VerticalRange = 2.6f,
                RetreatRange = 2f,
                Cooldown = 1f,
                RespectTerrain = true,
            }
            : new EnemyControl
            {
                WalkSpeed = dinoBody ? 2.1f : 2.3f,
                Range = meleeRange,
                VerticalRange = dinoBody ? 1.5f : 1.9f,
                Combo = combo,
                RetreatRange = .85f,
                RetreatSeconds = .3f,
                RetreatPause = .14f,
                ChargeRange = dinoBody ? 5.4f : 6.2f,
                ChargeSpeed = dinoBody ? 6.6f : 7.6f,
                ChargeStartSeconds = RushStart,
                ChargeEndSeconds = BrakeStart,
                BrakeSeconds = .32f,
                Cooldown = .8f,
                RespectTerrain = true,
            };

        return new(displayName, character, control)
        {
            Health = dinoBody ? (isRanged ? 12 : 18) : 26,
            KnockbackResistance = dinoBody ? 2.4f : 3.4f,
            EditorColor = dinoBody ? new(108, 196, 158) : new(156, 172, 188),
        };
    }

    private static EnemyType CreateDinoHeadCharger(GameResources resources, string key, string displayName, WeaponId weapon, int armorSeed)
    {
        var item = resources.Get<WeaponDefinition>(weapon.Id);
        var armor = RandomUpperArmor(resources, armorSeed, allowHelmet: false, out _);
        var identityMap = DinoPerson.Graft.Host;

        var (wornWeapon, carrierPieces, weaponActions, meleeRange, combo, _) =
            BuildRaiderWeapon(item, weapon, identityMap, 1f, static clip => clip, mask: null, centaurCharge: false, scrapeTime: 0f);

        var hornCharge = new CharacterAction(CharacterAnimator.Charge, DinoPerson.HornCharge)
        {
            Mask = DinoPerson.UpperBody,
            BlendIn = .12f,
            BlendOut = .24f,
            UninterruptibleUntil = DinoPerson.BrakeStart,
            Hits = [new("horns", DinoPerson.RushStart, DinoPerson.BrakeStart, "horns", new(4, "heavy"))],
            Cues =
            [
                new("scrape", DinoPerson.ChargeWindup.Marker("scrape")!.Value, "charge-scrape"),
                new("rush", DinoPerson.RushStart, "charge-rush"),
                new("brake", DinoPerson.BrakeStart, "charge-stop"),
            ],
        };

        var roles = PersonRoles(PersonClips.PersonWalk, jump: false);
        roles[CharacterAnimator.ChargeWindup] = DinoPerson.ChargeWindup;
        roles[CharacterAnimator.ChargeRush] = PersonClips.PersonRun;
        roles[CharacterAnimator.ChargeBrake] = DinoPerson.ChargeBrake;

        var character = new Combatant
        {
            Name = key,
            Skeleton = DinoPerson.Skeleton,
            Body = [.. DinoPerson.Body, .. armor, .. carrierPieces],
            Worn = [PersonWardrobe.DarkShirt.Wear(PersonSkeleton.BodyArt), wornWeapon],
            Roles = roles,
            Actions = [.. weaponActions, hornCharge],
            Movement = Rectangle2D.FromSize(.55f, 1.78f, new(0, .89f)),
            Colliders = PersonLegHurt(),
        };

        return new(displayName, character, new()
        {
            WalkSpeed = 1.7f,
            Range = meleeRange,
            VerticalRange = 1.15f,
            Combo = combo,
            ChargeRange = 5.4f,
            ChargeSpeed = 6.5f,
            ChargeStartSeconds = DinoPerson.RushStart,
            ChargeEndSeconds = DinoPerson.BrakeStart,
            BrakeSeconds = .3f,
            Cooldown = .85f,
            RespectTerrain = true,
        })
        {
            Health = 15,
            KnockbackResistance = 2f,
            EditorColor = new(96, 184, 142),
        };
    }

    private static (Worn Held, ImmutableArray<Attachment> Carrier, ImmutableArray<CharacterAction> Actions, float Range, int Combo, bool IsRanged)
        BuildRaiderWeapon(
            WeaponDefinition item,
            WeaponId kind,
            SkeletonMap2D map,
            float scale,
            Func<SkeletonClip2D, SkeletonClip2D> mapClip,
            SkeletonMask2D? mask,
            bool centaurCharge,
            float scrapeTime)
    {
        var gripPerson = item.HandMount(WeaponHand.Right);
        var grip = map[gripPerson];
        var transform = Similarity2D.FromScale(scale);

        var carriers = ImmutableArray.CreateBuilder<Attachment>();
        if (item.Carrier is { } carrier)
        {
            var carrierMount = map[carrier.Mount ?? PersonSkeleton.Back];
            if (carrierMount != MountId.None)
                carriers.Add(carrier.Part.Bind(carrierMount, localTransform: transform));
        }

        if (item.IsThrown)
        {
            var held = item.InHand(grip, scale);
            if (held.LaunchPoint is null && item.Part is { } thrownPart)
                held = held with { LaunchPoint = thrownPart.Bounds().Center * scale };
            var toss = mapClip(EnemyClips.RockThrowerThrow);
            var shot = kind == WeaponId.ThrowingSpears
                ? item.Projectile! with { Speed = 9 }
                : new Projectile(new(.36f, .36f), new(item.Damage), Gravity: 15, FlightSeconds: .85f) { Part = item.Part };
            ImmutableArray<CharacterAction> throwActions =
            [
                new(CharacterAnimator.Attack, toss)
                {
                    Mask = mask,
                    BlendIn = mask is null ? 0f : .12f,
                    BlendOut = mask is null ? 0f : .16f,
                    Cues = [Cue("bag-search", toss, "search", "rock-search"), Cue("launch", toss, "release", "rock-throw")],
                    Projectile = shot,
                },
            ];
            return (held, carriers.ToImmutable(), throwActions, 6f, 1, true);
        }

        var worn = item.Part!.Wear(grip, "weapon", localTransform: transform);
        var chargeCues = centaurCharge
            ? ImmutableArray.Create(
                new ActionCue("scrape", scrapeTime, "charge-scrape"),
                new ActionCue("rush", RushStart, "charge-rush"),
                new ActionCue("brake", BrakeStart, "charge-stop"))
            : [];

        switch (item.Melee?.Style)
        {
            case MeleeStyle.Slash:
                {
                    var timeScale = 2.5f / item.Speed;
                    var strike = new Strike(item.Damage, "hit", Sword: true);
                    CharacterAction Swing(string name, SkeletonClip2D raw, string next)
                    {
                        var clip = ScaleClip(mapClip(raw), timeScale);
                        return new(name, clip)
                        {
                            Mask = mask,
                            BlendIn = mask is null ? 0f : .06f,
                            BlendOut = mask is null ? 0f : .1f,
                            Hits = [Hit("blade", clip, "strike", "recover", "weapon", strike)],
                            Cues = [Cue("swing", clip, "strike", "swing")],
                            Next = next,
                        };
                    }

                    var actions = ImmutableArray.CreateBuilder<CharacterAction>();
                    actions.Add(Swing("attack", HeroClips.SwordSideCut, "follow-up"));
                    actions.Add(Swing("follow-up", HeroClips.SwordBackhand, "forehand"));
                    actions.Add(Swing("forehand", HeroClips.SwordForehand, "follow-up"));

                    if (centaurCharge)
                    {
                        var chargeSlash = ScaleClip(mapClip(HeroClips.SwordForehand), 6f);
                        actions.Add(new(CharacterAnimator.Charge, chargeSlash)
                        {
                            Mask = mask,
                            BlendIn = .14f,
                            BlendOut = .28f,
                            UninterruptibleUntil = BrakeStart,
                            Hits =
                            [
                                new("charge", RushStart, BrakeStart, "hooves", new(item.Damage + 2, "heavy")),
                            new("charge", chargeSlash.Marker("strike")!.Value, BrakeStart, "weapon", new(item.Damage + 2, "hit", Sword: true)),
                        ],
                            Cues = chargeCues,
                        });
                    }

                    return (worn, carriers.ToImmutable(), actions.ToImmutable(), 1.3f + .2f * scale, 3, false);
                }

            case MeleeStyle.Overhead:
                {
                    var raw = kind == WeaponId.WoodenClub ? EnemyClips.ClubCavemanSlam : EnemyClips.HammerSlam;
                    var slam = ScaleClip(mapClip(raw), 1.45f / item.Speed);
                    var actions = ImmutableArray.CreateBuilder<CharacterAction>();
                    actions.Add(new(CharacterAnimator.Attack, slam)
                    {
                        Mask = mask,
                        BlendIn = mask is null ? 0f : .12f,
                        BlendOut = mask is null ? 0f : .18f,
                        Hits = [Hit("weapon-head", slam, "strike", "recover", "weapon", new(item.Damage, "heavy"))],
                        Cues = [Cue("heavy", slam, "strike", "heavy")],
                    });

                    if (centaurCharge)
                    {
                        var chargeSlam = mapClip(EnemyClips.HammerSlam);
                        actions.Add(new(CharacterAnimator.Charge, chargeSlam)
                        {
                            Mask = mask,
                            BlendIn = .14f,
                            BlendOut = .28f,
                            UninterruptibleUntil = BrakeStart,
                            Hits =
                            [
                                new("charge", RushStart, BrakeStart, "hooves", new(item.Damage + 1, "heavy")),
                            new("charge", chargeSlam.Marker("strike")!.Value, 1.05f, "weapon", new(item.Damage + 1, "heavy")),
                        ],
                            Cues = chargeCues,
                        });
                    }

                    return (worn, carriers.ToImmutable(), actions.ToImmutable(), 1.15f + .25f * scale, 1, false);
                }

            default:
                {
                    var baseThrust = mapClip(EnemyClips.Thrust);
                    var jab = mask is not null
                        ? AimThrust(baseThrust, grip, 1f / item.Speed)
                        : ScaleClip(baseThrust, 1f / item.Speed);
                    var actions = ImmutableArray.CreateBuilder<CharacterAction>();
                    actions.Add(new(CharacterAnimator.Attack, jab)
                    {
                        Mask = mask,
                        BlendIn = mask is null ? 0f : .12f,
                        BlendOut = mask is null ? 0f : .18f,
                        UninterruptibleUntil = mask is null ? 0f : jab.Marker("recover")!.Value,
                        Hits = [Hit("spear-tip", jab, "strike", "recover", "weapon", new(item.Damage, "hit"))],
                        Cues = [Cue("jab", jab, "strike", "swing")],
                    });

                    if (centaurCharge)
                    {
                        var chargeThrust = AimThrust(baseThrust, grip, 2f);
                        actions.Add(new(CharacterAnimator.Charge, chargeThrust)
                        {
                            Mask = mask,
                            BlendIn = .16f,
                            BlendOut = .38f,
                            UninterruptibleUntil = BrakeStart,
                            Hits =
                            [
                                new("charge", RushStart, BrakeStart, "hooves", new(item.Damage + 3, "heavy")),
                            new("charge", chargeThrust.Marker("strike")!.Value, BrakeStart, "weapon", new(item.Damage + 3, "heavy")),
                        ],
                            Cues = chargeCues,
                        });
                    }

                    var reach = kind == WeaponId.ShortSpear ? 1.35f + .3f * scale : 1.75f + .35f * scale;
                    return (worn, carriers.ToImmutable(), actions.ToImmutable(), reach, 1, false);
                }
        }
    }

    private static SkeletonClip2D ScaleClip(SkeletonClip2D source, float timeScale)
    {
        if (timeScale == 1f) return source;
        var duration = source.Duration * timeScale;
        float ClampTime(float t) => MathF.Min(duration, t * timeScale);
        return new(source.Name, duration, source.Loop)
        {
            Joints = [.. source.Joints.Select(track => new JointTrack2D(
                track.Joint,
                ScaleTime(track.Move, timeScale),
                ScaleTime(track.Turn, timeScale),
                ScaleTime(track.Layer, timeScale)))],
            Limbs = [.. source.Limbs.Select(track => track with
            {
                Target = ScaleTime(track.Target, timeScale),
                Bend = ScaleTime(track.Bend, timeScale),
            })],
            Mounts = [.. source.Mounts.Select(track => track with { Turn = ScaleTime(track.Turn, timeScale)! })],
            Contacts = [.. source.Contacts.Select(contact => new LimbContact2D(
                contact.Limb, ClampTime(contact.Start), ClampTime(contact.Finish), contact.Target))],
            Markers = [.. source.Markers.Select(marker => new ClipMarker2D(marker.Name, ClampTime(marker.Time)))],
            Travel = ScaleTime(source.Travel, timeScale),
            AttachmentStates = [.. source.AttachmentStates.Select(track => track with { State = ScaleTime(track.State, timeScale)! })],
        };
    }
}
