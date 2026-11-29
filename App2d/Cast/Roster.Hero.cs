using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Shapes;

namespace App2d.Cast;

public static partial class Roster
{
    /// <summary>How much damage the player can take.</summary>
    public const int HeroHealth = 30;

    /// <summary>The player: a person with a sword, a pistol and short hair. Its sword swings chain one into the next.</summary>
    public static Combatant Hero => field ??= CreateHero();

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
                ["idle"] = PersonClips.PlayerIdle,
                ["walk"] = PersonClips.PersonWalk,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = PersonClips.PlayerJump,
                ["hit"] = PersonClips.PlayerHit,
                ["death"] = PersonClips.PlayerDeath,
                ["fall"] = PersonClips.PlayerFall,
                ["land"] = PersonClips.PlayerLand,
                ["dash"] = PersonClips.PlayerDash,
                ["climb-on"] = PersonClips.PlayerClimbOn,
                ["climb"] = PersonClips.PlayerClimb,
                ["climb-off"] = PersonClips.PlayerClimbOff,
                ["wall-grip"] = PersonClips.PlayerWallGrip,
                ["balance-forward"] = PersonClips.PlayerBalanceForward,
                ["balance-backward"] = PersonClips.PlayerBalanceBackward,
                ["celebrate"] = PersonClips.PlayerCelebrate,
                ["sheathe"] = PersonClips.PlayerSwordSheathe,
                ["down-attack"] = PersonClips.PlayerSwordDownAttack,
                ["gun-aim"] = PersonClips.PlayerGunAim,
                ["gun-shot"] = PersonClips.PlayerGunShot,
                ["gun-wall-shot"] = PersonClips.PlayerGunWallShot,
                ["gun-charge"] = PersonClips.PlayerGunCharge,
                ["heal-gather"] = PersonClips.PlayerHealGather,
            },
            Actions =
            [
                new("attack", PersonClips.PlayerSwordSideCut) { Hits = [Hit("blade", PersonClips.PlayerSwordSideCut, "strike", "recover", 0, new(2, Sword: true))], Cues = [Cue("swing", PersonClips.PlayerSwordSideCut, "strike", "swing")], Next = "follow-up", Recovery = PersonClips.PlayerSwordPutAway },
                new("follow-up", PersonClips.PlayerSwordBackhand) { Hits = [Hit("blade", PersonClips.PlayerSwordBackhand, "strike", "recover", 1, new(2, Sword: true))], Cues = [Cue("swing", PersonClips.PlayerSwordBackhand, "strike", "swing")], Next = "forehand", Recovery = PersonClips.PlayerSwordPutAwayBackhand },
                new("forehand", PersonClips.PlayerSwordForehand) { Hits = [Hit("blade", PersonClips.PlayerSwordForehand, "strike", "recover", 2, new(2, Sword: true))], Cues = [Cue("swing", PersonClips.PlayerSwordForehand, "strike", "swing")], Next = "follow-up", Recovery = PersonClips.PlayerSwordPutAway },
                new("shoot", PersonClips.PlayerGunShot) { Cues = [Cue("fire", PersonClips.PlayerGunShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
                new("wall-shot", PersonClips.PlayerGunWallShot) { Cues = [Cue("fire", PersonClips.PlayerGunWallShot, "fire", "shot")], Projectile = new(new(.75f, .25f), new(2), Speed: 31, Lifetime: 1.5f) },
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
