using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Player;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Cast;

public static partial class Roster
{
    private const string OrcKey = "orc", OrcKnightKey = "orc-knight", OrcMagiKey = "orc-magi";
    public static EnemyType Orc => ResolveEnemy(OrcKey);
    public static EnemyType OrcKnight => ResolveEnemy(OrcKnightKey);
    public static EnemyType OrcMagi => ResolveEnemy(OrcMagiKey);

    private static EnemyType CreateOrc(GameResources resources, bool knight)
    {
        var build = knight
            ? new PersonBuild(1.05f, 1.1f, 1.15f, 1.56f, 1.08f, "#919747")
            : new PersonBuild(.96f, 1, 1.04f, 1.18f, 1, "#a3a455");
        var fighter = new Humanoid(knight ? OrcKnightKey : OrcKey, knight ? "Orc knight" : "Orc", knight ? "sword" : "axe")
        {
            Build = build,
            Idle = OrcClips.Idle,
            Walk = knight ? OrcClips.HeavyWalk : OrcClips.Walk,
            Health = knight ? 14 : 6,
            KnockbackResistance = knight ? 2f : 1.1f,
            Control = new() { WalkSpeed = knight ? 1.35f : 1.85f, Cooldown = .9f, RespectTerrain = true },
            EditorColor = knight ? new(139, 159, 167) : new(163, 164, 85),
        };
        var body = OrcBody.Build(build.Torso, build.Width, build.Head, build.Skin, false, PersonBuild.CombatContacts);
        if (!knight)
            return CreateHumanoid(resources, fighter, [.. body,
                Armor(ArmorSet.Leather, "pauldron", LeftShoulderArt, 1.2f),
                Armor(ArmorSet.Leather, "vambrace", LeftForearmArt),
                Armor(ArmorSet.Leather, "vambrace", RightForearmArt),
                resources.Get<CharacterPart>("gear/boot").Bind(LeftFootArt),
                resources.Get<CharacterPart>("gear/boot").Bind(RightFootArt)]);

        var plate = ArmorSet.Platemail;
        var mail = ArmorSet.Chainmail;
        return CreateHumanoid(resources, fighter, [.. body,
            Armor(plate, "cuirass", BodyArt, 1.29f),
            Armor(plate, "pauldron", LeftShoulderArt, 1.62f), Armor(plate, "pauldron", RightShoulderArt, 1.62f),
            Armor(mail, "rerebrace", LeftUpperArmArt, 1.26f), Armor(mail, "rerebrace", RightUpperArmArt, 1.26f),
            Armor(plate, "vambrace", LeftForearmArt), Armor(plate, "vambrace", RightForearmArt),
            Armor(mail, "fauld", HipsArt, 1.27f),
            Armor(mail, "cuisse", LeftThighArt), Armor(mail, "cuisse", RightThighArt),
            Armor(plate, "greave", LeftShinArt), Armor(plate, "greave", RightShinArt),
            Armor(plate, "boot", LeftFootArt), Armor(plate, "boot", RightFootArt)]);

        Attachment Armor(ArmorSet set, string part, MountId mount, float scale = 1.1f) =>
            resources.Get<CharacterPart>(set.PartKey(part)).Bind(mount, localTransform: Similarity2D.FromScale(scale));
    }

    private static EnemyType CreateOrcMagi()
    {
        var build = new PersonBuild(1, .94f, 1, .78f, .94f, "#b1aa69");
        var swing = ScaleClip(HumanoidClips.OverheadSwing, .72f);
        var character = new Combatant
        {
            Name = OrcMagiKey,
            Skeleton = build.Skeleton(),
            Movement = build.Movement(),
            Colliders = PersonLegHurt(build.Legs, build.Width),
            Body = OrcBody.Build(build.Torso, build.Width, build.Head, build.Skin, true, PersonBuild.CombatContacts),
            Worn = [new("weapon", SwordHand, OrcStaff.Build(Layers.AttackRole))],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = OrcClips.StaffIdle,
                [CharacterAnimator.Walk] = OrcClips.StaffWalk,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, OrcClips.Cast),
                new(CharacterAnimator.CloseAttack, swing)
                {
                    Hits = [Hit("staff", swing, "strike", "recover", "weapon", new(2, "hit"))],
                    Cues = [Cue("swing", swing, "strike", "swing")],
                },
            ],
        };
        return new("Orc magi", character, new()
        {
            Range = 8f, MeleeRange = 1.45f, WalkSpeed = 1.05f, Cooldown = 1.65f, RespectTerrain = true,
        })
        {
            Health = 5,
            Spells = SpellCatalog.Offensive,
            EditorColor = new(153, 93, 162),
        };
    }
}
