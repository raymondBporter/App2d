using App2d.Core.Characters.Attachments;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

public static class ZombieBody
{
    private const string Skin = "#89a667", Bruise = "#536344", Linen = "#e6d7ae", Stain = "#b6a27d", Seam = "#514638";

    public static ImmutableArray<Attachment> Build(PersonContacts contacts = default)
    {
        var parts = PersonBody.Build(skin: Skin, contacts: contacts).ToBuilder();
        parts.Add(Attachment.Graphic("zombie-face", HeadArt, Face(), -.14f));
        parts.Add(Attachment.Graphic("neck-wrap", NeckArt, Wrap(.36f, .065f, Stain), .01f));
        parts.Add(Attachment.Graphic("chest-wraps", BodyArt, RenderGraphic.Group(
            Band(.18f, .035f, .10f, .04f, Stain),
            Band(.18f, .11f, .095f, -.05f, Linen),
            Band(.16f, .32f, .105f, -.14f, Stain),
            Band(.16f, .44f, .105f, .15f, Linen),
            Band(.15f, .55f, .09f, -.035f, Stain),
            Polygon(Paint(Linen, .012f, Seam), -.01f, new(-.14f, .39f), new(-.22f, .18f),
                new(-.32f, .07f), new(-.27f, .085f), new(-.29f, .028f), new(-.16f, .14f), new(-.09f, .35f))), -.03f));

        // Mount each section separately so the seams follow the elbows and knees.
        var arm = Wrap(.32f, .056f, Linen);
        var leg = Wrap(.39f, .068f, Linen);
        var farArm = Wrap(.32f, .056f, Stain);
        var farLeg = Wrap(.39f, .068f, Stain);
        parts.Add(Attachment.Graphic("left-sleeve", LeftUpperArmArt, arm, -.012f));
        parts.Add(Attachment.Graphic("left-wrist", LeftForearmArt, arm, -.012f));
        parts.Add(Attachment.Graphic("left-thigh-wrap", LeftThighArt, leg, -.012f));
        parts.Add(Attachment.Graphic("left-shin-wrap", LeftShinArt, leg, -.012f));
        parts.Add(Attachment.Graphic("right-sleeve", RightUpperArmArt, farArm, -.012f));
        parts.Add(Attachment.Graphic("right-wrist", RightForearmArt, farArm, -.012f));
        parts.Add(Attachment.Graphic("right-thigh-wrap", RightThighArt, farLeg, -.012f));
        parts.Add(Attachment.Graphic("right-shin-wrap", RightShinArt, farLeg, -.012f));
        var fingers = RenderGraphic.Group(
            Polygon(Paint(Bruise, .01f), 0, new(-.02f, -.01f), new(-.062f, -.046f),
                new(-.103f, -.028f), new(-.072f, -.084f), new(.008f, -.06f)),
            Polygon(Paint(Skin, .01f), -.002f, new(.03f, -.027f), new(.028f, -.102f),
                new(-.048f, -.142f), new(-.092f, -.119f), new(-.049f, -.11f), new(-.015f, -.08f), new(-.02f, -.036f)));
        parts.Add(Attachment.Graphic("left-fingers", LeftHandArt, fingers, -.003f));
        parts.Add(Attachment.Graphic("right-fingers", RightHandArt, fingers, -.003f));
        return parts.ToImmutable();
    }

    /// <summary>A greener, rotting, falling-apart corpse sharing the zombie rig and shamble.</summary>
    public static ImmutableArray<Attachment> BuildDiseased(PersonContacts contacts = default)
    {
        const string skin = "#649c49", rot = "#35572c", ooze = "#a8e838", bone = "#dfd5b0",
            rag = "#55614a", ragDark = "#3b4435", ragSeam = "#262e23";
        var parts = PersonBody.Build(skin: skin, contacts: contacts).ToBuilder();

        // Rotting face: exposed skull patch, glowing toxic eye, oozing boils, and sagging jaw.
        parts.Add(Attachment.Graphic("corpse-face", HeadArt, RenderGraphic.Group(
            // Exposed cranium bone peeking through torn scalp on top-back of head.
            Polygon(Paint(bone, .012f, ragSeam), -.002f,
                new(-.23f, .16f), new(-.11f, .275f), new(.08f, .275f), new(.14f, .19f), new(-.03f, .16f), new(-.18f, .09f)),
            // Dark rotting flesh patches.
            Oval(rot, 0, -.12f, -.03f, .078f, .062f),
            Oval(rot, 0, -.03f, -.14f, .042f, .035f),
            Oval(rot, 0, .135f, .025f, .112f, .105f),
            // Sunken socket with glowing toxic green eye.
            Oval(Ink, -.003f, .15f, .024f, .086f, .082f),
            Oval(ooze, -.005f, .176f, .017f, .041f, .043f),
            // Gaping rotting mouth with jagged teeth and dripping green bile.
            Polygon(Paint("#3a222b", .015f), -.002f,
                new(-.01f, -.10f), new(.145f, -.085f), new(.245f, -.115f), new(.19f, -.225f), new(.06f, -.21f)),
            Polygon(bone, -.004f, new(.05f, -.097f), new(.095f, -.092f), new(.09f, -.145f), new(.058f, -.14f)),
            Polygon(bone, -.004f, new(.155f, -.10f), new(.195f, -.11f), new(.18f, -.148f), new(.152f, -.136f)),
            Polygon(Paint(ooze, .009f, rot), -.006f,
                new(.105f, -.19f), new(.155f, -.195f), new(.145f, -.27f), new(.125f, -.31f), new(.108f, -.255f)),
            // Bulging toxic pustules.
            Oval(Paint(ooze, .01f, rot), -.007f, -.15f, .03f, .042f, .038f),
            Oval(Paint(ooze, .009f, rot), -.007f, -.065f, -.075f, .03f, .028f),
            Oval(Paint(ooze, .009f, rot), -.007f, .045f, .155f, .028f, .025f)), -.14f));

        // Gaping rot cavity with exposed ribs, tattered rags, and oozing sores on the torso.
        parts.Add(Attachment.Graphic("corpse-torso", BodyArt, RenderGraphic.Group(
            // Tattered dark rags hanging in shreds.
            Polygon(Paint(ragDark, .012f, ragSeam), -.002f,
                new(-.18f, .02f), new(.18f, .01f), new(.16f, .14f), new(.07f, .09f), new(-.03f, .17f), new(-.17f, .11f)),
            Polygon(Paint(rag, .012f, ragSeam), -.004f,
                new(-.17f, .54f), new(.16f, .58f), new(.14f, .65f), new(-.15f, .64f)),
            Polygon(Paint(rag, .012f, ragSeam), -.006f,
                new(-.14f, .38f), new(-.23f, .17f), new(-.34f, .04f), new(-.26f, .08f), new(-.29f, -.02f), new(-.17f, .12f), new(-.10f, .34f)),
            // Dark chest cavity with three exposed ribs.
            Oval(Paint("#283622", .012f, rot), -.005f, .035f, .34f, .125f, .155f),
            Polygon(Paint(bone, .009f, ragSeam), -.007f, new(-.05f, .42f), new(.12f, .44f), new(.11f, .40f), new(-.05f, .38f)),
            Polygon(Paint(bone, .009f, ragSeam), -.007f, new(-.06f, .35f), new(.13f, .37f), new(.12f, .33f), new(-.06f, .31f)),
            Polygon(Paint(bone, .009f, ragSeam), -.007f, new(-.04f, .28f), new(.11f, .295f), new(.10f, .255f), new(-.04f, .24f)),
            // Oozing sores on the torso.
            Oval(Paint(ooze, .01f, rot), -.009f, -.09f, .48f, .036f, .032f),
            Oval(Paint(ooze, .01f, rot), -.009f, .09f, .18f, .032f, .028f),
            Polygon(Paint(ooze, .008f, rot), -.009f, new(.08f, .16f), new(.105f, .16f), new(.095f, .06f))), -.03f));

        // Rotting limbs with exposed bone segments and ragged hanging tatters.
        var nearArm = RotLimb(.32f, .054f, skin, rot, rag, bone, ooze, exposedBone: true);
        var farArm = RotLimb(.32f, .054f, rot, ragSeam, ragDark, bone, ooze, exposedBone: false);
        var nearLeg = RotLimb(.39f, .066f, skin, rot, rag, bone, ooze, exposedBone: true);
        var farLeg = RotLimb(.39f, .066f, rot, ragSeam, ragDark, bone, ooze, exposedBone: false);
        parts.Add(Attachment.Graphic("left-sleeve", LeftUpperArmArt, nearArm, -.012f));
        parts.Add(Attachment.Graphic("left-wrist", LeftForearmArt, nearArm, -.012f));
        parts.Add(Attachment.Graphic("left-thigh-rot", LeftThighArt, nearLeg, -.012f));
        parts.Add(Attachment.Graphic("left-shin-rot", LeftShinArt, nearLeg, -.012f));
        parts.Add(Attachment.Graphic("right-sleeve", RightUpperArmArt, farArm, -.012f));
        parts.Add(Attachment.Graphic("right-wrist", RightForearmArt, farArm, -.012f));
        parts.Add(Attachment.Graphic("right-thigh-rot", RightThighArt, farLeg, -.012f));
        parts.Add(Attachment.Graphic("right-shin-rot", RightShinArt, farLeg, -.012f));

        // Dripping venomous claws.
        var fingers = RenderGraphic.Group(
            Polygon(Paint(rot, .01f), 0, new(-.02f, -.01f), new(-.062f, -.046f),
                new(-.103f, -.028f), new(-.072f, -.084f), new(.008f, -.06f)),
            Polygon(Paint(skin, .01f), -.002f, new(.03f, -.027f), new(.028f, -.102f),
                new(-.048f, -.142f), new(-.092f, -.119f), new(-.049f, -.11f), new(-.015f, -.08f), new(-.02f, -.036f)),
            Oval(ooze, -.004f, -.055f, -.13f, .022f, .024f));
        parts.Add(Attachment.Graphic("left-fingers", LeftHandArt, fingers, -.003f));
        parts.Add(Attachment.Graphic("right-fingers", RightHandArt, fingers, -.003f));
        return parts.ToImmutable();
    }

    private static RenderGraphic RotLimb(
        float length, float width, string flesh, string rot, string rag, string bone, string ooze, bool exposedBone) =>
        RenderGraphic.Group(
            Line(rot, .004f, width * 1.45f, new(0, 0), new(0, length)),
            Band(width * .95f, .03f, length * .24f, .04f, rag),
            exposedBone
                ? Line(bone, -.001f, width * .55f, new(0, length * .28f), new(0, length * .62f))
                : Line(flesh, -.001f, width * .95f, new(0, length * .26f), new(0, length * .64f)),
            Band(width * .9f, length * .66f, length * .22f, -.05f, rag),
            Oval(ooze, -.003f, width * .3f, length * .55f, .022f, .02f));

    private static RenderGraphic Band(float width, float y, float height, float tilt, string cloth) =>
        Polygon(Paint(cloth, .011f, Seam), 0, new(-width, y - tilt / 2), new(width, y + tilt / 2),
            new(width, y + height + tilt / 2), new(-width, y + height - tilt / 2));

    private static RenderGraphic Wrap(float length, float width, string cloth) => RenderGraphic.Group(
        Line(Bruise, .004f, width * 1.45f, new(0, 0), new(0, length)),
        Band(width, .02f, length * .26f, .03f, cloth),
        Band(width, length * .35f, length * .22f, -.04f, Stain),
        Band(width, length * .66f, length * .26f, .05f, cloth));

    private static RenderGraphic Face() => RenderGraphic.Group(
        Oval(Bruise, 0, -.104f, -.05f, .056f, .038f),
        Oval(Bruise, 0, -.06f, -.117f, .019f, .017f),
        Oval(Bruise, 0, .135f, .025f, .108f, .102f),
        Oval(Ink, -.002f, .15f, .024f, .084f, .081f),
        Oval("#ffe354", -.004f, .176f, .017f, .038f, .04f),
        Polygon(Paint("#432735", .015f), -.002f, new(.005f, -.105f), new(.145f, -.089f),
            new(.237f, -.113f), new(.177f, -.203f), new(.079f, -.191f)),
        Polygon(Linen, -.004f, new(.061f, -.101f), new(.103f, -.096f), new(.1f, -.14f), new(.068f, -.136f)),
        Polygon(Linen, -.004f, new(.161f, -.102f), new(.195f, -.111f), new(.18f, -.139f), new(.156f, -.13f)),
        Polygon(Paint(Stain, .013f, Seam), -.006f, new(-.278f, .066f), new(.161f, .212f),
            new(.081f, .291f), new(-.134f, .254f), new(-.242f, .183f)),
        Polygon(Paint(Linen, .013f, Seam), -.008f, new(-.294f, -.031f), new(.265f, .104f),
            new(.225f, .185f), new(-.285f, .076f)),
        Polygon(Paint(Stain, .013f, Seam), -.01f, new(-.289f, -.028f), new(-.148f, .005f),
            new(-.069f, -.261f), new(-.187f, -.21f)));
}
