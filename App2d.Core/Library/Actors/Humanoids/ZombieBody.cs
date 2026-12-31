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
