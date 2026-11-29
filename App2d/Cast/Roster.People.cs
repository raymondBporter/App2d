using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Shapes;

namespace App2d.Cast;

/// <summary>The enemies built on the person skeleton.</summary>
public static partial class Roster
{
    /// <summary>A tall, thin guard who thrusts a spear.</summary>
    public static EnemyType SpearGuard => field ??= CreateSpearGuard();

    private static EnemyType CreateSpearGuard()
    {
        var skeleton = PersonSkeleton.Build(1.2f, 1.12f, 1.15f, .8f);
        var character = new Combatant
        {
            Name = "spear-guard",
            Skeleton = skeleton,
            Body = PersonBody.Build(1.12f, .8f, .92f, shirt: "#d9e2ef"),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, .92f, PersonFace.Layer),
            Worn =
            [
                new("spear", PersonSkeleton.RightGrip, PersonWardrobe.Spear(PersonSkeleton.RightGrip)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.PersonIdle,
                ["walk"] = PersonClips.PersonWalk,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.PersonThrust) { Hits = [Hit("spear-tip", PersonClips.PersonThrust, "strike", "recover", 0, new())], Cues = [Cue("swing", PersonClips.PersonThrust, "strike", "swing")] },
            ],
            Movement = Box(.5f, 1.866f, new(0, .933f)),
            Colliders =
            [
                CharacterCollider.OnMount("spear-tip", ColliderUse.Attack, Box(.42f, .26f), PersonSkeleton.RightGrip, new(1.24f, 0)),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.424f, 1.008f), PersonSkeleton.Hips, new(-.01732f, .364f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3224f, 1.076f), PersonSkeleton.LeftHip, new(.0912f, -.468f)),
                CharacterCollider.OnMount("reach", ColliderUse.Trigger, Circle2D.Builder.Create(.35f), PersonSkeleton.RightGrip, new(1.38f, 0)),
            ],
        };
        return new("Spear guard", character, new() { WalkSpeed = .9f, Range = 2.1f, Cooldown = 1.1f }) { EditorColor = new(150, 190, 230) };
    }

    /// <summary>A gunner in a spotted hide who shoots a pistol.</summary>
    public static EnemyType CinderGunner => field ??= CreateCinderGunner();

    private static EnemyType CreateCinderGunner()
    {
        var skeleton = PersonSkeleton.Build(.9f, .95f, .95f, 1.05f);
        var character = new Combatant
        {
            Name = "cinder-gunner",
            Skeleton = skeleton,
            Body = PersonBody.Build(.95f, 1.05f, 1.05f, skin: "#f3dcc6", shirt: "#b97549", spottedHide: true),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, 1.05f, PersonFace.Layer, "smug"),
            Worn =
            [
                new("pistol", PersonSkeleton.GunHand, PersonWardrobe.Pistol(PersonSkeleton.GunHand), new(.26f, .06f)),
                new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, PersonWardrobe.HideRusset)),
                new("hair", PersonSkeleton.HeadArt, PersonWardrobe.WildHair(PersonSkeleton.HeadArt, PersonWardrobe.HairRusset, large: true)),
                new("beard", PersonSkeleton.HeadArt, PersonWardrobe.CavemanBeard(PersonSkeleton.HeadArt, PersonWardrobe.HairRusset, large: true)),
                new("sandal-left", PersonSkeleton.LeftFootArt, PersonWardrobe.Sandal(PersonSkeleton.LeftFootArt)),
                new("sandal-right", PersonSkeleton.RightFootArt, PersonWardrobe.Sandal(PersonSkeleton.RightFootArt)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.PersonIdle,
                ["walk"] = PersonClips.PersonWalk,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = PersonClips.PersonJump,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.PersonPistolShot) { Cues = [Cue("fire", PersonClips.PersonPistolShot, "fire", "shot")], Projectile = new(new(.3f, .12f), new(2)) },
            ],
            Movement = Box(.353f, 2.01f, new(0, 1.005f)),
            Colliders =
            [
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.469f, .8975f), PersonSkeleton.Hips, new(-.02273f, .30875f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3308f, .842f), PersonSkeleton.LeftHip, new(.0954f, -.351f)),
            ],
        };
        return new("Cinder gunner", character, new() { WalkSpeed = 1.4f, Range = 4.5f }) { Health = 7, EditorColor = new(240, 210, 110) };
    }

    /// <summary>A broad brute who slams a hammer.</summary>
    public static EnemyType MaulBrute => field ??= CreateMaulBrute();

    private static EnemyType CreateMaulBrute()
    {
        var skeleton = PersonSkeleton.Build(.95f, 1.05f, 1.1f, 1.45f);
        var character = new Combatant
        {
            Name = "maul-brute",
            Skeleton = skeleton,
            Body = PersonBody.Build(1.05f, 1.45f, .95f, skin: "#ead6c1", shirt: "#ead6c1"),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, .95f, PersonFace.Layer, "angry"),
            Worn =
            [
                new("hammer", PersonSkeleton.SwordHand, PersonWardrobe.Hammer(PersonSkeleton.SwordHand)),
                new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, PersonWardrobe.HideOchre, wide: true)),
                new("hair", PersonSkeleton.HeadArt, PersonWardrobe.WildHair(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
                new("beard", PersonSkeleton.HeadArt, PersonWardrobe.CavemanBeard(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
                new("boot-left", PersonSkeleton.LeftFootArt, PersonWardrobe.Boot(PersonSkeleton.LeftFootArt)),
                new("boot-right", PersonSkeleton.RightFootArt, PersonWardrobe.Boot(PersonSkeleton.RightFootArt)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.PersonIdle,
                ["walk"] = PersonClips.PersonHeavyWalk,
                ["run"] = PersonClips.PersonRun,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.PersonHammerSlam) { Hits = [Hit("hammer-head", PersonClips.PersonHammerSlam, "strike", "recover", 0, new(5, "heavy"))], Cues = [Cue("heavy", PersonClips.PersonHammerSlam, "strike", "heavy")] },
            ],
            Movement = Box(.319f, 2.123f, new(0, 1.0615f)),
            Colliders =
            [
                CharacterCollider.OnMount("hammer-head", ColliderUse.Attack, Box(1.2f, 1), PersonSkeleton.SwordHand, new(.8f, 0)),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.541f, .9625f), PersonSkeleton.Hips, new(-.03139f, .34125f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3824f, .881f), PersonSkeleton.LeftHip, new(.1212f, -.3705f)),
            ],
        };
        return new("Maul brute", character, new() { WalkSpeed = 1.1f, Range = 1.3f }) { Health = 22, KnockbackResistance = 3, EditorColor = new(240, 160, 100) };
    }

    /// <summary>A caveman who runs in and slams a club.</summary>
    public static EnemyType ClubCaveman => field ??= CreateClubCaveman();

    private static EnemyType CreateClubCaveman()
    {
        var skeleton = PersonSkeleton.Build(.9f, .95f, .95f, 1.05f);
        var character = new Combatant
        {
            Name = "club-caveman",
            Skeleton = skeleton,
            Body = PersonBody.Build(.95f, 1.05f, 1.05f, skin: "#f3dcc6", shirt: "#d7a348", spottedHide: true),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, 1.05f, PersonFace.Layer, "smug"),
            Worn =
            [
                new("wooden-club", PersonSkeleton.SwordHand, PersonWardrobe.WoodenClub(PersonSkeleton.SwordHand)),
                new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, PersonWardrobe.HideOchre)),
                new("hair", PersonSkeleton.HeadArt, PersonWardrobe.WildHair(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
                new("beard", PersonSkeleton.HeadArt, PersonWardrobe.CavemanBeard(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.PersonIdle,
                ["walk"] = PersonClips.PersonRun,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = PersonClips.PersonJump,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.ClubCavemanSlam) { Hits = [Hit("club-head", PersonClips.ClubCavemanSlam, "strike", "recover", 0, new(3, "heavy"))], Cues = [Cue("club-lift", PersonClips.ClubCavemanSlam, "windup", "club-windup"), Cue("heavy", PersonClips.ClubCavemanSlam, "strike", "heavy")] },
            ],
            Movement = Box(.353f, 2.01f, new(0, 1.005f)),
            Colliders =
            [
                CharacterCollider.OnMount("club-head", ColliderUse.Attack, Box(.7f, .65f), PersonSkeleton.SwordHand, new(.98f, 0)),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.469f, .8975f), PersonSkeleton.Hips, new(-.02273f, .30875f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3308f, .842f), PersonSkeleton.LeftHip, new(.0954f, -.351f)),
            ],
        };
        return new("Club caveman", character, new() { WalkSpeed = 2.5f, Range = 1.15f, VerticalRange = .75f, Cooldown = .35f, RespectTerrain = true }) { Health = 9, EditorColor = new(215, 163, 72) };
    }

    /// <summary>A caveman who keeps his distance and lobs rocks from a bag.</summary>
    public static EnemyType RockThrower => field ??= CreateRockThrower();

    private static EnemyType CreateRockThrower()
    {
        var skeleton = PersonSkeleton.Build(.9f, .95f, 1.05f, 1.05f);
        var character = new Combatant
        {
            Name = "rock-thrower",
            Skeleton = skeleton,
            Body = PersonBody.Build(.95f, 1.05f, 1.05f, skin: "#f3dcc6", shirt: "#f3dcc6"),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, 1.05f, PersonFace.Layer, "smug"),
            Worn =
            [
                new("throwing-rock", PersonSkeleton.SwordHand, PersonWardrobe.ThrowingRock(PersonSkeleton.SwordHand), new(0, .17f)),
                new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, PersonWardrobe.HideRusset)),
                new("rock-thrower-bag", PersonSkeleton.BodyArt, PersonWardrobe.RockThrowerBag(PersonSkeleton.BodyArt)),
                new("hair", PersonSkeleton.HeadArt, PersonWardrobe.WildHair(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown, large: true)),
                new("beard", PersonSkeleton.HeadArt, PersonWardrobe.CavemanBeard(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown, large: true)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.PersonIdle,
                ["walk"] = PersonClips.PersonRun,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = PersonClips.PersonJump,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.RockThrowerThrow) { Cues = [Cue("bag-search", PersonClips.RockThrowerThrow, "search", "rock-search"), Cue("fire", PersonClips.RockThrowerThrow, "release", "rock-throw")], Projectile = new(new(.36f, .36f), new(2), Gravity: 15, FlightSeconds: .85f) },
            ],
            Movement = Box(.353f, 2.01f, new(0, 1.005f)),
            Colliders =
            [
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.469f, .8975f), PersonSkeleton.Hips, new(-.02273f, .30875f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3308f, .842f), PersonSkeleton.LeftHip, new(.0954f, -.351f)),
            ],
        };
        return new("Rock thrower", character, new() { WalkSpeed = 1.8f, Range = 7, VerticalRange = 3, Cooldown = .7f, RetreatRange = 2, RespectTerrain = true }) { Health = 6, EditorColor = new(83, 142, 137) };
    }

    /// <summary>A caveman behind a shell shield, who opens his guard only to bash with it.</summary>
    public static EnemyType ShieldDefender => field ??= CreateShieldDefender();

    private static EnemyType CreateShieldDefender()
    {
        var skeleton = PersonSkeleton.Build(.9f, .95f, .95f, 1.05f);
        var character = new Combatant
        {
            Name = "shield-defender",
            Skeleton = skeleton,
            Body = PersonBody.Build(.95f, 1.05f, 1.05f, skin: "#f3dcc6", shirt: "#d7a348", spottedHide: true),
            Face = new(PersonFace.Face, PersonSkeleton.HeadArt, 1.05f, PersonFace.Layer, "smug"),
            Worn =
            [
                new("scavenged-shell", PersonSkeleton.LeftGrip, PersonWardrobe.ScavengedShell(PersonSkeleton.LeftGrip)),
                new("hide-wrap", PersonSkeleton.BodyArt, PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, PersonWardrobe.HideOchre)),
                new("hair", PersonSkeleton.HeadArt, PersonWardrobe.WildHair(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
                new("beard", PersonSkeleton.HeadArt, PersonWardrobe.CavemanBeard(PersonSkeleton.HeadArt, PersonWardrobe.HairBrown)),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = PersonClips.ShieldDefenderIdle,
                ["walk"] = PersonClips.ShieldDefenderWalk,
                ["run"] = PersonClips.PersonRun,
                ["jump"] = PersonClips.PersonJump,
                ["hit"] = PersonClips.PersonHit,
                ["death"] = PersonClips.PersonDeath,
            },
            Actions =
            [
                new("attack", PersonClips.ShieldDefenderBash) { Hits = [Hit("shell-bash", PersonClips.ShieldDefenderBash, "strike", "recover", 0, new(2, "hit"))], Cues = [Cue("guard-open", PersonClips.ShieldDefenderBash, "pullback", "shield-pullback"), Cue("bash", PersonClips.ShieldDefenderBash, "strike", "shield-bash")] },
            ],
            Movement = Box(.353f, 2.01f, new(0, 1.005f)),
            Colliders =
            [
                CharacterCollider.OnMount("shell-bash", ColliderUse.Attack, Box(.9f, 1.4f), PersonSkeleton.LeftGrip),
                CharacterCollider.OnMount("guard", ColliderUse.Guard, Box(.9f, 1.4f), PersonSkeleton.LeftGrip),
                CharacterCollider.OnJoint("body", ColliderUse.Hurt, Box(.469f, .8975f), PersonSkeleton.Hips, new(-.02273f, .30875f)),
                CharacterCollider.OnJoint("head", ColliderUse.Hurt, Box(.6f, .6f), PersonSkeleton.Head),
                CharacterCollider.OnJoint("legs", ColliderUse.Hurt, Box(.3308f, .842f), PersonSkeleton.LeftHip, new(.0954f, -.351f)),
            ],
        };
        return new("Shell-shield defender", character, new() { WalkSpeed = .8f, Range = 1.1f, VerticalRange = .75f, Cooldown = .5f, RespectTerrain = true }) { Health = 8, KnockbackResistance = 1.5f, Guard = 1, EditorColor = new(145, 162, 118) };
    }
}
