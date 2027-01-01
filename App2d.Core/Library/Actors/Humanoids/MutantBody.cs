using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>A headless, lumpy, flesh-colored humanoid mutant built on <see cref="PersonSkeleton"/>.</summary>
public static class MutantBody
{
    public const string Flesh = "#e2a48d";
    private const string Shadow = "#bd7a6b", DeepShadow = "#9f5d54", Highlight = "#f3c5b2", Crease = "#8a4b47";

    public static ImmutableArray<Attachment> Build(PersonContacts contacts = default)
    {
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        // Keep only the hands and feet from PersonBody (no head, no neck stick, no thin limbs, no neat torso).
        foreach (var piece in PersonBody.Build(skin: Flesh, contacts: contacts))
        {
            if (piece.Name is "left-hand" or "right-hand" or "left-foot" or "right-foot")
            {
                pieces.Add(piece);
            }
        }

        // Lumpy, misshapen headless torso collider & base shape.
        pieces.Add(Attachment.Shape("body", BodyArt, SimplePolygon2D.Create([
            new(-.21f, -.03f), new(-.27f, .14f), new(-.25f, .34f), new(-.30f, .52f),
            new(-.23f, .70f), new(-.10f, .82f), new(.07f, .80f), new(.21f, .72f),
            new(.27f, .55f), new(.24f, .34f), new(.28f, .15f), new(.21f, -.03f)]),
            Paint(Flesh, .042f), 0f, collision: contacts.Torso));

        // Merge organic outer lumps seamlessly into the torso: ink outlines behind, unstroked flesh over top.
        pieces.Add(Attachment.Graphic("mutant-torso-outline", BodyArt, RenderGraphic.Group(
            Oval(Ink, 0f, -.09f, .77f, .165f, .135f),
            Oval(Ink, 0f, .09f, .72f, .145f, .122f),
            Oval(Ink, 0f, -.24f, .54f, .135f, .150f),
            Oval(Ink, 0f, .19f, .49f, .140f, .125f),
            Oval(Ink, 0f, .18f, .18f, .155f, .135f),
            Oval(Ink, 0f, -.18f, .24f, .120f, .110f)), .015f));

        pieces.Add(Attachment.Graphic("mutant-torso-flesh", BodyArt, RenderGraphic.Group(
            // Merged fleshy bulges (no internal ink rings).
            Oval(Flesh, 0f, -.09f, .77f, .130f, .100f),
            Oval(Flesh, 0f, .09f, .72f, .110f, .088f),
            Oval(Flesh, 0f, -.24f, .54f, .100f, .115f),
            Oval(Flesh, 0f, .19f, .49f, .105f, .090f),
            Oval(Flesh, 0f, .18f, .18f, .120f, .100f),
            Oval(Flesh, 0f, -.18f, .24f, .085f, .076f),
            // Organic shading, swollen lump highlights, and fleshy creases.
            Polygon(Shadow, -.002f,
                new(-.19f, -.01f), new(-.25f, .16f), new(-.23f, .36f), new(-.28f, .53f),
                new(-.20f, .69f), new(-.10f, .78f), new(-.09f, .46f), new(-.08f, .04f)),
            Oval(Shadow, -.003f, -.24f, .53f, .088f, .095f),
            Oval(Shadow, -.003f, -.16f, .22f, .072f, .062f),
            Oval(Highlight, -.004f, -.07f, .80f, .068f, .038f),
            Oval(Highlight, -.004f, .11f, .74f, .052f, .034f),
            Oval(Highlight, -.004f, .20f, .52f, .058f, .042f),
            Oval(Highlight, -.004f, .20f, .21f, .068f, .048f),
            Oval(Shadow, -.004f, .02f, .56f, .045f, .038f),
            Oval(Highlight, -.005f, .03f, .575f, .026f, .020f),
            Oval(Shadow, -.004f, -.04f, .34f, .042f, .034f),
            Oval(Highlight, -.005f, -.03f, .355f, .024f, .018f),
            Line(Crease, -.006f, .016f, new(-.08f, .67f), new(.08f, .63f)),
            Line(Crease, -.006f, .015f, new(-.03f, .43f), new(.12f, .39f)),
            Line(Crease, -.006f, .015f, new(-.10f, .14f), new(.08f, .10f))), -.01f));

        // Cohesive lumpy fleshy arms and legs (near side lighter, far side shaded).
        var nearArmUpper = LumpyLimb(.33f, .072f, Flesh, Shadow, Highlight, Crease, bumpSide: 1f);
        var nearArmLower = LumpyLimb(.32f, .066f, Flesh, Shadow, Highlight, Crease, bumpSide: -1f);
        var farArmUpper = LumpyLimb(.33f, .070f, Shadow, DeepShadow, Flesh, Crease, bumpSide: 1f);
        var farArmLower = LumpyLimb(.32f, .064f, Shadow, DeepShadow, Flesh, Crease, bumpSide: -1f);
        var nearThigh = LumpyLimb(.40f, .086f, Flesh, Shadow, Highlight, Crease, bumpSide: 1f);
        var nearShin = LumpyLimb(.40f, .076f, Flesh, Shadow, Highlight, Crease, bumpSide: -1f);
        var farThigh = LumpyLimb(.40f, .084f, Shadow, DeepShadow, Flesh, Crease, bumpSide: 1f);
        var farShin = LumpyLimb(.40f, .074f, Shadow, DeepShadow, Flesh, Crease, bumpSide: -1f);

        pieces.Add(Attachment.Graphic("left-upper-arm", LeftUpperArmArt, nearArmUpper, -.008f));
        pieces.Add(Attachment.Graphic("left-forearm", LeftForearmArt, nearArmLower, -.008f));
        pieces.Add(Attachment.Graphic("right-upper-arm", RightUpperArmArt, farArmUpper, .008f));
        pieces.Add(Attachment.Graphic("right-forearm", RightForearmArt, farArmLower, .008f));
        pieces.Add(Attachment.Graphic("left-thigh", LeftThighArt, nearThigh, -.008f));
        pieces.Add(Attachment.Graphic("left-shin", LeftShinArt, nearShin, -.008f));
        pieces.Add(Attachment.Graphic("right-thigh", RightThighArt, farThigh, .008f));
        pieces.Add(Attachment.Graphic("right-shin", RightShinArt, farShin, .008f));

        // Chunky mutated fists.
        var nearFist = RenderGraphic.Group(
            Oval(Paint(Flesh, .030f), 0f, .005f, -.018f, .074f, .078f),
            Oval(Highlight, -.002f, .022f, .004f, .032f, .028f));
        var farFist = RenderGraphic.Group(
            Oval(Paint(Shadow, .030f), 0f, .005f, -.018f, .072f, .076f));
        pieces.Add(Attachment.Graphic("left-fist", LeftHandArt, nearFist, -.01f));
        pieces.Add(Attachment.Graphic("right-fist", RightHandArt, farFist, -.01f));

        return pieces.ToImmutable();
    }

    private static RenderGraphic LumpyLimb(
        float length, float width, string fill, string shade, string highlight, string crease, float bumpSide)
    {
        const float border = .028f;
        return RenderGraphic.Group(
            // Merged outer ink outline behind the entire limb + bulges.
            Polygon(Paint(Ink, border * 2f), .004f,
                new(-width * .82f, -.02f), new(width * .82f, -.02f),
                new(width * 1.12f, length * .36f), new(width * .78f, length * .70f),
                new(width * .74f, length + .02f), new(-width * .74f, length + .02f),
                new(-width * 1.02f, length * .62f), new(-width * .80f, length * .26f)),
            Oval(Ink, .004f, bumpSide * width * .74f, length * .38f, width * .72f + border, width * .88f + border),
            Oval(Ink, .004f, -bumpSide * width * .62f, length * .72f, width * .62f + border, width * .74f + border),
            // Unstroked flesh fill merging limb + bulges into one lumpy silhouette.
            Polygon(fill, 0f,
                new(-width * .82f, -.02f), new(width * .82f, -.02f),
                new(width * 1.12f, length * .36f), new(width * .78f, length * .70f),
                new(width * .74f, length + .02f), new(-width * .74f, length + .02f),
                new(-width * 1.02f, length * .62f), new(-width * .80f, length * .26f)),
            Oval(fill, -.001f, bumpSide * width * .74f, length * .38f, width * .72f, width * .88f),
            Oval(fill, -.001f, -bumpSide * width * .62f, length * .72f, width * .62f, width * .74f),
            // Subtle shading, highlight, and skin fold.
            Oval(shade, -.002f, -bumpSide * width * .58f, length * .70f, width * .46f, width * .54f),
            Oval(highlight, -.003f, bumpSide * width * .78f, length * .41f, width * .34f, width * .42f),
            Line(crease, -.004f, .012f, new(-width * .32f, length * .54f), new(width * .32f, length * .48f)));
    }
}
