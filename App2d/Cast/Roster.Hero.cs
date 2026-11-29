using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;

namespace App2d.Cast;

public static partial class Roster
{
    /// <summary>How much damage the player can take.</summary>
    public const int HeroHealth = 30;

    /// <summary>The player: a person with a sword, a pistol and short hair. Its sword swings chain one into the next.</summary>
    public static Combatant Hero { get; } = CreateHero();

    private static Combatant CreateHero()
    {
        var character = new Combatant
        {
            Name = "hero",
            Skeleton = PersonSkeleton.Skeleton,
            Body = PersonBody.Standard,
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, 1, PersonFace.Layer),
            Worn =
            [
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
                new("shoot", HeroClips.GunShot) { Cues = [Cue("fire", HeroClips.GunShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
                new("wall-shot", HeroClips.GunWallShot) { Cues = [Cue("fire", HeroClips.GunWallShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
            ],
            Movement = Box(.55f, 1.705f, new(0, .8525f)),
            Colliders =
            [
                CharacterCollider.OnBody("attack-blade", ColliderUse.Attack, Box(1.274f, .667f), new(1.143f, .874f)),
                CharacterCollider.OnBody("follow-up-blade", ColliderUse.Attack, Box(1.342f, .559f), new(.937f, .946f)),
                CharacterCollider.OnBody("forehand-blade", ColliderUse.Attack, Box(1.524f, .667f), new(1.018f, .874f)),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.46f, .93f), PersonSkeleton.Hips, new(-.02165f, .325f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.332f, .92f), PersonSkeleton.LeftHip, new(.096f, -.39f)),
            ],
        };
        return character;
    }
}
