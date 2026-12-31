using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Simulation.Player;

namespace App2d.Cast;

public static partial class Roster
{
    private const string HeroKey = "hero";

    /// <summary>How much damage the player can take.</summary>
    public const int HeroHealth = 30;

    /// <summary>The player's sword combo, spear thrust, bow and traversal animations.</summary>
    public static Combatant Hero => GameResources.Shared.Get<Combatant>(HeroKey);

    private static Combatant CreateHero(GameResources resources)
    {
        var skeleton = resources.Get<Skeleton2D>("person");
        var idle = resources.Get<SkeletonClip2D>("humanoid/ready-idle");
        var combo = SwordCombo(new(resources.Get<WeaponRules>("sword").Damage, Sword: true));
        var thrust = HumanoidClips.Thrust;
        return new Combatant
        {
            Name = HeroKey,
            Skeleton = skeleton,
            Body = PersonBuild.Standard.Body(),
            Worn =
            [
                PersonWardrobe.LinenShirt.Wear(PersonSkeleton.BodyArt),
                PersonFace.Wear(PersonSkeleton.HeadArt, 1),
                resources.Get<WeaponDefinition>("sword").InHand(PersonSkeleton.SwordHand, slot: "weapon"),
                resources.Get<WeaponDefinition>("bow").InHand(PersonSkeleton.BowHand),
                PersonHair.Short(PersonSkeleton.HeadArt, resources.Equipment),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = idle,
                ["walk"] = HumanoidClips.Walk,
                ["run"] = HumanoidClips.Run,
                ["jump"] = HumanoidClips.Jump,
                ["hit"] = HumanoidClips.StaggerHit,
                ["death"] = HumanoidClips.HeavyDeath,
                ["fall"] = HumanoidClips.Fall,
                ["land"] = HumanoidClips.Land,
                ["dash"] = HumanoidClips.Dash,
                ["climb-on"] = HumanoidClips.ClimbOn,
                ["climb"] = HumanoidClips.Climb,
                ["climb-off"] = HumanoidClips.ClimbOff,
                ["wall-grip"] = HumanoidClips.WallGrip,
                ["balance-forward"] = HumanoidClips.BalanceForward,
                ["balance-backward"] = HumanoidClips.BalanceBackward,
                ["celebrate"] = HumanoidClips.Celebrate,
                ["sheathe"] = HumanoidClips.Sheathe,
                ["down-attack"] = HumanoidClips.DownSlash,
                ["bow-shot"] = HumanoidClips.BowShot,
                ["bow-wall-shot"] = HumanoidClips.BowWallShot,
                ["bow-draw"] = HumanoidClips.BowDraw,
                ["crossbow-shot"] = HumanoidClips.CrossbowShot,
                ["crossbow-wall-shot"] = HumanoidClips.CrossbowWallShot,
                ["crossbow-draw"] = HumanoidClips.CrossbowDraw,
                ["heal-gather"] = HumanoidClips.Gather,
                ["ride"] = HumanoidClips.Ride(idle),
            },
            Actions =
            [
                .. combo,
                new(HeroCombat.SpearThrust, thrust) { Hits = [Hit("spear", thrust, "strike", "recover", "weapon", new(resources.Get<WeaponRules>("spear").Damage))], Cues = [Cue("swing", thrust, "strike", "swing")] },
                new(HeroCombat.Overhead, HumanoidClips.OverheadSwing)
                {
                    Hits = [Hit("head", HumanoidClips.OverheadSwing, "strike", "recover", "weapon", new(resources.Get<WeaponRules>("hammer").Damage))],
                    Cues = [Cue("swing", HumanoidClips.OverheadSwing, "strike", "swing")]
                },
                new(HeroCombat.ShieldBash, HumanoidClips.ShieldBash)
                {
                    Hits = [Hit("shield", HumanoidClips.ShieldBash, "strike", "recover", "weapon", new(resources.Get<WeaponRules>(WeaponLoadout.Starting.Right.Id).Damage))],
                    Cues = [Cue("bash", HumanoidClips.ShieldBash, "strike", "shield-bash")]
                },
                new(HeroCombat.LeftPunch, HumanoidClips.LeftPunch) { Hits = [Hit("fist", HumanoidClips.LeftPunch, "strike", "recover", "left-hand", new(1))] },
                new(HeroCombat.RightPunch, HumanoidClips.RightPunch) { Hits = [Hit("fist", HumanoidClips.RightPunch, "strike", "recover", "right-hand", new(1))] },
                new(HeroCombat.DownAttack, HumanoidClips.DownSlash)
                {
                    Cues = [Cue("swing", HumanoidClips.DownSlash, "strike", "swing")],
                    Recovery = HumanoidClips.Sheathe
                },
                new(HeroCombat.Shoot, HumanoidClips.BowShot) { Cues = [Cue("launch", HumanoidClips.BowShot, "release", "shot")] },
                new(HeroCombat.CrossbowShot, HumanoidClips.CrossbowShot) { Cues = [Cue("launch", HumanoidClips.CrossbowShot, "release", "shot")] },
                new(HeroCombat.EnergyBlast, HumanoidClips.EnergyBlast) { Cues = [Cue("launch", HumanoidClips.EnergyBlast, "release", "blast")], Projectile = new(new(.44f, .44f), new(3), Speed: 20, Lifetime: 1.2f) },
                new(HeroCombat.WallShot, HumanoidClips.BowWallShot) { Cues = [Cue("launch", HumanoidClips.BowWallShot, "release", "shot")] },
                new(HeroCombat.CrossbowWallShot, HumanoidClips.CrossbowWallShot) { Cues = [Cue("launch", HumanoidClips.CrossbowWallShot, "release", "shot")] },
                new(HeroCombat.Throw, HumanoidClips.OverheadThrow) { Cues = [Cue("launch", HumanoidClips.OverheadThrow, "release", "throw")] },
            ],
            Movement = Rectangle2D.FromSize(.55f, 1.705f, new(0, .8525f)),
            Colliders = PersonLegHurt(),
        };
    }
}
