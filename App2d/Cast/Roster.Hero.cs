using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Skeletons;

namespace App2d.Cast;

public static partial class Roster
{
    /// <summary>How much damage the player can take.</summary>
    public const int HeroHealth = 30;

    /// <summary>The player's sword combo, spear thrust, pistol and traversal animations.</summary>
    public static Combatant Hero { get; } = CreateHero();

    private static Combatant CreateHero()
    {
        var thrust = EnemyClips.Thrust;
        var extended = CharacterPose.Sample(PersonSkeleton.Skeleton, thrust, thrust.Marker("recover")!.Value);
        var grip = extended.MountPoint(PersonSkeleton.RightGrip, default);
        var tip = extended.MountPoint(PersonSkeleton.RightGrip, PersonWardrobe.SpearTip);
        var character = new Combatant
        {
            Name = "hero",
            Skeleton = PersonSkeleton.Skeleton,
            Body = PersonBody.Standard,
            Worn =
            [
                PersonFace.Wear(PersonSkeleton.HeadArt, 1),
                new("sword", PersonSkeleton.SwordHand, PersonWardrobe.Sword(PersonSkeleton.SwordHand)),
                new("pistol", PersonSkeleton.GunHand, PersonWardrobe.Pistol(PersonSkeleton.GunHand), new(.26f, .06f)),
                new("hair-short", PersonSkeleton.HeadArt, PersonWardrobe.HairShort(PersonSkeleton.HeadArt), Behind: PersonWardrobe.HairShortBack(PersonSkeleton.HeadArt)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = HeroClips.Idle,
                ["walk"] = PersonClips.PersonWalk,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = HeroClips.Jump,
                ["hit"] = HeroClips.Hit,
                ["death"] = HeroClips.Death,
                ["fall"] = HeroClips.Fall,
                ["land"] = HeroClips.Land,
                ["dash"] = HeroClips.Dash,
                ["climb-on"] = HeroClips.ClimbOn,
                ["climb"] = HeroClips.Climb,
                ["climb-off"] = HeroClips.ClimbOff,
                ["wall-grip"] = HeroClips.WallGrip,
                ["balance-forward"] = HeroClips.BalanceForward,
                ["balance-backward"] = HeroClips.BalanceBackward,
                ["celebrate"] = HeroClips.Celebrate,
                ["sheathe"] = HeroClips.SwordSheathe,
                ["down-attack"] = HeroClips.SwordDownAttack,
                ["gun-shot"] = HeroClips.GunShot,
                ["gun-wall-shot"] = HeroClips.GunWallShot,
                ["gun-charge"] = HeroClips.GunCharge,
                ["heal-gather"] = HeroClips.HealGather,
            },
            Actions =
            [
                new("attack", HeroClips.SwordSideCut) { Hits = [Hit("blade", HeroClips.SwordSideCut, "strike", "recover", 0, new(2, Sword: true))], Cues = [Cue("swing", HeroClips.SwordSideCut, "strike", "swing")], Next = "follow-up", Recovery = HeroClips.SwordPutAway },
                new("follow-up", HeroClips.SwordBackhand) { Hits = [Hit("blade", HeroClips.SwordBackhand, "strike", "recover", 1, new(2, Sword: true))], Cues = [Cue("swing", HeroClips.SwordBackhand, "strike", "swing")], Next = "forehand", Recovery = HeroClips.SwordPutAwayBackhand },
                new("forehand", HeroClips.SwordForehand) { Hits = [Hit("blade", HeroClips.SwordForehand, "strike", "recover", 2, new(2, Sword: true))], Cues = [Cue("swing", HeroClips.SwordForehand, "strike", "swing")], Next = "follow-up", Recovery = HeroClips.SwordPutAway },
                new(HeroCombat.SpearThrust, thrust) { Hits = [Hit("spear", thrust, "strike", "recover", 3, new(2))], Cues = [Cue("swing", thrust, "strike", "swing")] },
                new(HeroCombat.LeftPunch, HeroClips.LeftPunch) { Hits = [Hit("fist", HeroClips.LeftPunch, "strike", "recover", 4, new(1))] },
                new(HeroCombat.RightPunch, HeroClips.RightPunch) { Hits = [Hit("fist", HeroClips.RightPunch, "strike", "recover", 5, new(1))] },
                new("shoot", HeroClips.GunShot) { Cues = [Cue("fire", HeroClips.GunShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
                new(HeroCombat.EnergyBlast, HeroClips.EnergyBlast) { Cues = [Cue("fire", HeroClips.EnergyBlast, "fire", "blast")], Projectile = new(new(.44f, .44f), new(3), Speed: 20, Lifetime: 1.2f) },
                new("wall-shot", HeroClips.GunWallShot) { Cues = [Cue("fire", HeroClips.GunWallShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
            ],
            Movement = Box(.55f, 1.705f, new(0, .8525f)),
            Colliders =
            [
                CharacterCollider.OnBody("attack-blade", ColliderUse.Attack, Box(1.274f, .667f), new(1.143f, .874f)),
                CharacterCollider.OnBody("follow-up-blade", ColliderUse.Attack, Box(1.342f, .559f), new(.937f, .946f)),
                CharacterCollider.OnBody("forehand-blade", ColliderUse.Attack, Box(1.524f, .667f), new(1.018f, .874f)),
                CharacterCollider.OnBody("thrust-spear", ColliderUse.Attack, Box(tip.X - grip.X, .26f), (grip + tip) * .5f),
                Fist(HeroClips.LeftPunch, PersonSkeleton.LeftGrip),
                Fist(HeroClips.RightPunch, PersonSkeleton.RightGrip),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.46f, .93f), PersonSkeleton.Hips, new(-.02165f, .325f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.332f, .92f), PersonSkeleton.LeftHip, new(.096f, -.39f)),
            ],
        };
        return character;

        static CharacterCollider Fist(SkeletonClip2D clip, int hand)
        {
            var pose = CharacterPose.Sample(PersonSkeleton.Skeleton, clip, clip.Marker("strike")!.Value);
            return CharacterCollider.OnBody(clip.Name, ColliderUse.Attack, Box(.36f, .32f), pose.MountPoint(hand, default));
        }
    }
}
