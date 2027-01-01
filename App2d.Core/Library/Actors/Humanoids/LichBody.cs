using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>An old, hunched, greyish undead wizard in very tattered grey robes.</summary>
public static class LichBody
{
    public const string RobeLight = "#7b8087", RobeMid = "#565b63", RobeDark = "#383c43";
    public const string Skin = "#afb4b9", EyeGlow = "#6cf0df";
    private const string SkinShade = "#747980", Bone = "#cfd3d6", Hair = "#c7ccd1", Trim = "#949aa2", Outline = "#1d2026";

    public static ImmutableArray<Attachment> Build(float torso = .94f, float width = .82f, PersonContacts contacts = default)
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();
        var skinPaint = Paint(Skin, .016f, Outline);
        var farSkinPaint = Paint(SkinShade, .016f, Outline);

        // Gaunt bony torso collider with tattered greyish robes draped over a hunched frame.
        parts.Add(Attachment.Graphic("body", BodyArt, TatteredTorso(torso, width), -.02f,
            colliders: PartCollider.Optional("body", contacts.Torso, PersonBody.TorsoShape(torso, width))));

        // Skeletal legs peeking beneath the tattered robe skirt.
        parts.Add(Attachment.Graphic("left-thigh", LeftThighArt, BoneLeg(.39f, Skin), .005f));
        parts.Add(Attachment.Graphic("left-shin", LeftShinArt, BoneLeg(.39f, Skin), .005f));
        parts.Add(Attachment.Graphic("right-thigh", RightThighArt, BoneLeg(.39f, SkinShade), .01f));
        parts.Add(Attachment.Graphic("right-shin", RightShinArt, BoneLeg(.39f, SkinShade), .01f));

        // Gaunt bony feet.
        parts.Add(Attachment.Shape("left-foot", LeftFootArt, Ellipse2D.Create(new(.085f, .024f), new(.042f, 0)),
            skinPaint, -.004f, collision: contacts.LeftFoot));
        parts.Add(Attachment.Shape("right-foot", RightFootArt, Ellipse2D.Create(new(.085f, .024f), new(.042f, 0)),
            farSkinPaint, -.004f, collision: contacts.RightFoot));

        // Very tattered hanging wizard sleeves on both arms.
        parts.Add(Attachment.Graphic("left-upper-sleeve", LeftUpperArmArt, TatteredUpperSleeve(RobeLight, RobeMid), -.025f));
        parts.Add(Attachment.Graphic("left-lower-sleeve", LeftForearmArt, TatteredLowerSleeve(RobeLight, RobeMid, Trim), -.028f));
        parts.Add(Attachment.Graphic("right-upper-sleeve", RightUpperArmArt, TatteredUpperSleeve(RobeMid, RobeDark), .015f));
        parts.Add(Attachment.Graphic("right-lower-sleeve", RightForearmArt, TatteredLowerSleeve(RobeMid, RobeDark, RobeLight), .015f));

        // Gaunt greyish clawed undead hands.
        parts.Add(Attachment.Graphic("left-hand", LeftHandArt, ClawHand(Skin, SkinShade), -.005f,
            colliders: PartCollider.Optional("left-hand", contacts.LeftHand, Ellipse2D.Create(new(.045f, .055f), new(0, -.014f)))));
        parts.Add(Attachment.Graphic("right-hand", RightHandArt, ClawHand(SkinShade, RobeDark), -.005f,
            colliders: PartCollider.Optional("right-hand", contacts.RightHand, Ellipse2D.Create(new(.045f, .055f), new(0, -.014f)))));

        // Hunched ragged shawl/cowl around the neck and shoulders.
        parts.Add(Attachment.Graphic("neck-shawl", NeckArt, Shawl(), -.09f));

        // Ancient wizened greyish skull-face pushed slightly forward/down into a stoop, framed by a ragged cowl and wispy grey beard.
        var headPose = Similarity2D.FromAxis(new(.11f, -.07f), Vector2f.FromAngle(-.08f), scale: .96f);
        parts.Add(Attachment.Graphic("head", HeadArt, LichHead(), -.22f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.27f, .28f)))).Transformed(headPose));

        return parts.ToImmutable();
    }

    private static RenderGraphic TatteredTorso(float torso, float width)
    {
        var w = .22f * width;
        var h = .66f * torso;
        return RenderGraphic.Group(
            // Back tattered drape & shredded trailing strips behind the robe.
            Polygon(Paint(RobeDark, .016f, Outline), .06f,
                new(-w * 1.15f, h * .88f), new(-w * 1.85f, h * .20f), new(-w * 2.15f, -.56f),
                new(-w * 1.65f, -.34f), new(-w * 1.48f, -.66f), new(-w * 1.05f, -.40f),
                new(-w * .75f, -.62f), new(w * .45f, -.52f), new(w * .95f, -.64f),
                new(w * 1.18f, -.22f), new(w * .95f, h * .72f)),

            // Main tattered skirt hanging over the legs with deep jagged rips.
            Polygon(Paint(RobeMid, .018f, Outline), -.12f,
                new(-w * 1.25f, .16f), new(w * 1.15f, .16f), new(w * 1.42f, -.32f),
                new(w * 1.56f, -.62f), new(w * 1.06f, -.42f), new(w * .80f, -.72f),
                new(w * .42f, -.46f), new(w * .10f, -.74f), new(-w * .28f, -.44f),
                new(-w * .64f, -.70f), new(-w * .98f, -.38f), new(-w * 1.52f, -.64f),
                new(-w * 1.38f, -.24f)),

            // Torn darker tear strips & faded ash highlights along the skirt.
            Polygon(RobeDark, -.124f,
                new(-w * .95f, .12f), new(-w * .42f, .12f), new(-w * .62f, -.66f), new(-w * .94f, -.36f)),
            Polygon(RobeLight, -.124f,
                new(w * .18f, .12f), new(w * .76f, .12f), new(w * .76f, -.66f), new(w * .42f, -.42f)),
            Polygon(RobeDark, -.126f,
                new(w * .02f, -.16f), new(w * .34f, -.10f), new(w * .26f, -.34f), new(w * .08f, -.28f)),

            // Hunched upper robe bodice with ragged seams.
            Polygon(Paint(RobeLight, .018f, Outline), -.04f,
                new(-w * 1.28f, .10f), new(-w * 1.42f, h * .58f), new(-w * 1.05f, h * .96f),
                new(w * .72f, h * .98f), new(w * 1.26f, h * .64f), new(w * 1.15f, .10f)),
            Polygon(RobeMid, -.044f,
                new(-w * 1.22f, .12f), new(-w * 1.34f, h * .56f), new(-w * .96f, h * .92f),
                new(-w * .12f, h * .88f), new(-w * .32f, .12f)),

            // Ragged chest tear revealing a peek of desiccated grey ribs underneath.
            Polygon(Paint("#23272e", .011f, Outline), -.048f,
                new(-.02f, h * .40f), new(.11f, h * .56f), new(.15f, h * .34f), new(.03f, h * .24f)),
            Line(Bone, -.05f, .016f, new(0f, h * .47f), new(.11f, h * .48f)),
            Line(Bone, -.05f, .016f, new(.01f, h * .39f), new(.12f, h * .40f)),
            Line(Bone, -.05f, .016f, new(.02f, h * .31f), new(.10f, h * .32f)),

            // Frayed tattered stole / trim strips hanging down the front.
            Polygon(Paint(Trim, .011f, Outline), -.054f,
                new(-w * .45f, h * .94f), new(-w * .12f, h * .94f), new(w * .28f, .14f), new(w * .02f, .14f)),

            // Worn frayed rope belt with dangling torn sash ends.
            Polygon(Paint(RobeDark, .014f, Outline), -.13f,
                new(-w * 1.32f, .16f), new(w * 1.22f, .16f), new(w * 1.18f, .07f), new(-w * 1.28f, .07f)),
            Polygon(Paint(Trim, .011f, Outline), -.134f,
                new(.04f, .15f), new(.13f, .15f), new(.17f, -.22f), new(.11f, -.14f), new(.06f, -.28f), new(.02f, -.04f)));
    }

    private static RenderGraphic Shawl() => RenderGraphic.Group(
        // Heavy hunched tattered mantle draped across the upper back and shoulders.
        Polygon(Paint(RobeMid, .018f, Outline), 0f,
            new(-.24f, -.02f), new(-.28f, .24f), new(-.14f, .38f), new(.14f, .34f),
            new(.24f, .16f), new(.14f, -.08f), new(.03f, .04f), new(-.08f, -.14f), new(-.18f, -.01f)),
        Polygon(RobeDark, -.004f,
            new(-.23f, 0f), new(-.26f, .22f), new(-.12f, .34f), new(-.02f, .20f), new(-.10f, -.08f)));

    private static RenderGraphic TatteredUpperSleeve(string fill, string shade) => RenderGraphic.Group(
        Polygon(Paint(fill, .015f, Outline), 0f,
            new(-.088f, -.05f), new(-.095f, .28f), new(.082f, .28f), new(.095f, -.04f),
            new(.035f, -.09f), new(-.025f, -.04f)),
        Polygon(shade, -.002f,
            new(-.082f, -.03f), new(-.088f, .26f), new(-.015f, .26f), new(-.02f, -.03f)));

    private static RenderGraphic TatteredLowerSleeve(string fill, string shade, string trim) => RenderGraphic.Group(
        // Long tattered wizard cuff with jagged hanging shreds.
        Polygon(Paint(fill, .015f, Outline), 0f,
            new(-.165f, .02f), new(-.11f, .14f), new(-.088f, .35f), new(.068f, .35f),
            new(.088f, .26f), new(.115f, .05f), new(.065f, .09f), new(.025f, -.03f),
            new(-.035f, .06f), new(-.095f, -.05f)),
        Polygon(shade, -.002f,
            new(-.14f, .04f), new(-.082f, .33f), new(-.015f, .33f), new(-.065f, .02f)),
        Line(trim, -.004f, .014f, new(-.11f, .09f), new(.095f, .095f)));

    private static RenderGraphic BoneLeg(float length, string color) =>
        Polygon(Paint(color, .012f, Outline), 0f,
            new(-.036f, 0f), new(-.024f, length * .45f), new(-.040f, length),
            new(.036f, length), new(.022f, length * .45f), new(.038f, 0f));

    private static RenderGraphic ClawHand(string fill, string shade) => RenderGraphic.Group(
        Oval(Paint(fill, .013f, Outline), 0f, 0f, -.012f, .046f, .050f),
        Polygon(Paint(shade, .01f, Outline), -.002f,
            new(.015f, -.025f), new(.058f, -.072f), new(.035f, -.092f), new(-.01f, -.055f)),
        Polygon(Paint(fill, .01f, Outline), -.004f,
            new(-.015f, -.035f), new(-.055f, -.088f), new(-.022f, -.105f), new(.015f, -.06f)));

    private static RenderGraphic LichHead() => RenderGraphic.Group(
        // Tattered greyish wizard hood/cowl behind and over the top of the skull.
        Polygon(Paint(RobeMid, .02f, Outline), .008f,
            new(-.35f, -.14f), new(-.36f, .10f), new(-.26f, .31f), new(-.04f, .37f),
            new(.19f, .29f), new(.27f, .16f), new(.12f, .22f), new(-.12f, .24f),
            new(-.24f, .10f), new(-.22f, -.16f)),
        Polygon(RobeDark, .006f,
            new(-.33f, -.10f), new(-.34f, .09f), new(-.24f, .28f), new(-.06f, .33f),
            new(-.16f, .14f), new(-.20f, -.12f)),

        // Gaunt desiccated grey lich face/skull.
        Polygon(Paint(Skin, .02f, Outline), 0f,
            new(-.21f, -.09f), new(-.23f, .08f), new(-.16f, .23f), new(.02f, .26f),
            new(.19f, .20f), new(.25f, .08f), new(.24f, -.04f), new(.26f, -.11f),
            new(.18f, -.25f), new(.02f, -.27f), new(-.13f, -.20f)),
        // Hollow gaunt cheek shading.
        Polygon(SkinShade, -.002f,
            new(-.20f, .08f), new(-.14f, -.08f), new(.02f, -.10f), new(-.08f, -.21f), new(-.19f, -.09f)),

        // Deep sunken black eye sockets with eerie glowing cyan pinpricks.
        Polygon(Outline, -.004f,
            new(-.04f, .05f), new(.02f, .10f), new(.12f, .06f), new(.10f, -.02f), new(.01f, -.03f)),
        Polygon(Outline, -.004f,
            new(.17f, .06f), new(.23f, .09f), new(.24f, -.01f), new(.18f, -.02f)),
        Oval(EyeGlow, -.006f, .055f, .032f, .026f, .026f),
        Oval(EyeGlow, -.006f, .21f, .035f, .018f, .022f),
        // Hollow nasal slit and grim skeletal mouth.
        Polygon(Outline, -.004f, new(.12f, -.08f), new(.155f, -.02f), new(.18f, -.08f)),
        Polygon(Outline, -.004f, new(.02f, -.13f), new(.22f, -.12f), new(.20f, -.19f), new(.04f, -.19f)),
        Line(Bone, -.006f, .014f, new(.06f, -.155f), new(.20f, -.15f)),

        // Long scraggly ancient grey beard & wispy hair hanging beneath the hood.
        Polygon(Paint(Hair, .015f, Outline), -.008f,
            new(-.02f, -.19f), new(.16f, -.20f), new(.22f, -.32f), new(.14f, -.48f),
            new(.07f, -.39f), new(.02f, -.52f), new(-.04f, -.36f), new(-.10f, -.42f), new(-.08f, -.24f)),
        Polygon(Paint(Hair, .014f, Outline), -.009f,
            new(-.21f, .14f), new(-.14f, .22f), new(-.15f, -.10f), new(-.24f, -.18f), new(-.26f, .02f)),

        // Ragged overhanging hood brow lip in front.
        Polygon(Paint(RobeLight, .017f, Outline), -.012f,
            new(-.29f, .14f), new(-.14f, .31f), new(.11f, .31f), new(.28f, .17f),
            new(.23f, .11f), new(.05f, .22f), new(-.15f, .21f), new(-.24f, .08f)));
}

/// <summary>Hunched-over staff-bearing clips for the ancient Lich, layered over the gnarled staff carry.</summary>
public static class LichClips
{
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Vector2f HunchChest = new(.15f, -.075f);
    private static readonly Vector2f HunchHead = new(.11f, -.085f);

    public static SkeletonClip2D Idle { get; } = Hunch(OrcClips.StaffIdle, "lich-idle");
    public static SkeletonClip2D Walk { get; } = Hunch(OrcClips.StaffWalk, "lich-walk");
    public static SkeletonClip2D Cast { get; } = Hunch(OrcClips.Cast, "lich-cast", casting: true);

    private static SkeletonClip2D Hunch(SkeletonClip2D source, string name, bool casting = false)
    {
        var end = source.Duration;
        var chestBase = HunchChest + (casting ? new Vector2f(.04f, .02f) : default);
        var headBase = HunchHead + (casting ? new Vector2f(.02f, .03f) : default);
        var joints = source.Joints.Where(track => track.Joint != Chest && track.Joint != Head).ToList();
        joints.Add(new(Chest, Move: new(Smooth,
            new(0f, chestBase), new(end * .5f, chestBase + new Vector2f(.025f, -.025f)), new(end, chestBase))));
        joints.Add(new(Head, Move: new(Smooth,
            new(0f, headBase), new(end * .5f, headBase + new Vector2f(.02f, -.02f)), new(end, headBase))));

        var limbs = casting
            ? source.Limbs
            : [
                .. source.Limbs.Where(track => track.Limb != LeftArm),
                new LimbTrack2D(LeftArm, Target: new(Smooth,
                    new(0f, new(.22f, .24f)),
                    new(end * .5f, new(.26f, .28f)),
                    new(end, new(.22f, .24f)))),
            ];

        return new(name, end, source.Loop)
        {
            Joints = [.. joints],
            Limbs = limbs,
            Mounts = source.Mounts,
            Contacts = source.Contacts,
            Travel = source.Travel,
            Markers = source.Markers,
        };
    }
}
