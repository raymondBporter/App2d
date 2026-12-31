using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Hybrids;

/// <summary>
/// A scaly green lizardman on the standard person rig, mirroring <see cref="RatmanBody"/>:
/// hands, armor mounts, and weapon mounts stay free, while a muscular lizard tail follows the hips.
/// </summary>
public static class LizardmanBody
{
    public const string Scales = "#4e8c4c";
    private const string Shade = "#2d5935";
    private const string Ridge = "#7fb24f";
    private const string Belly = "#dfd084";
    private const string Crest = "#c8b566";
    private const string Eye = "#ffbf2e";
    private const string InkColor = "#1a2b22";
    private const float Line = 0.024f;
    private const float Thin = 0.016f;

    public static ImmutableArray<Attachment> Build(PersonContacts contacts = default) =>
    [
        .. PersonBody.Build(skin: Scales, contacts: contacts).Where(piece => piece.Mount != HeadArt),
        // Muscular curved reptilian tail trailing from the hips
        Attachment.Graphic("tail", HipsArt, Tail(), 0.06f),
        // Subtle sandy lizard belly scales on bare torso (covered cleanly if wearing a cuirass)
        Attachment.Graphic("belly", BodyArt, RenderGraphic.Group(
            Polygon(Belly, -0.005f,
                new(-0.04f, 0.02f), new(0.14f, 0.02f), new(0.12f, 0.54f), new(-0.02f, 0.54f)),
            Line(InkColor, -0.008f, 0.012f, [new(-0.02f, 0.16f), new(0.12f, 0.16f)]),
            Line(InkColor, -0.008f, 0.012f, [new(-0.02f, 0.30f), new(0.12f, 0.30f)]),
            Line(InkColor, -0.008f, 0.012f, [new(-0.01f, 0.44f), new(0.11f, 0.44f)])), -0.002f),
        // Serrated reptilian neck frill / crest behind the neck
        Attachment.Graphic("frill", NeckArt, RenderGraphic.Group(
            Polygon(Paint(Crest, Thin, InkColor), 0.02f,
                new(-0.05f, 0.04f), new(-0.22f, 0.10f), new(-0.12f, 0.17f),
                new(-0.24f, 0.24f), new(-0.12f, 0.29f), new(-0.22f, 0.36f), new(-0.04f, 0.34f)),
            Polygon(Paint(Shade, Thin, InkColor), 0f,
                new(-0.11f, 0.02f), new(0.11f, 0.02f), new(0.09f, 0.32f), new(-0.10f, 0.32f))), -0.06f),
        // Fierce scaly lizardman head with snout, dorsal spines, jagged teeth, and amber slit eye
        Attachment.Graphic("head", HeadArt, Head(), -0.12f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(0.32f, 0.24f), new(0.08f, 0.02f)))),
    ];

    private static RenderGraphic Tail() => RenderGraphic.Group(
        // Dorsal tail ridge spines
        Polygon(Paint(Crest, Thin, InkColor), 0.01f,
            new(-0.14f, 0.02f), new(-0.22f, 0.12f), new(-0.30f, -0.01f),
            new(-0.42f, 0.06f), new(-0.48f, -0.09f), new(-0.60f, -0.05f),
            new(-0.64f, -0.18f), new(-0.18f, -0.10f)),
        // Thick muscular lizard tail curving down-back and flicking upward at the tip
        Polygon(Paint(Scales, Line, InkColor), 0f,
            new(-0.06f, 0.07f), new(-0.28f, 0.02f), new(-0.54f, -0.12f), new(-0.82f, -0.25f),
            new(-1.08f, -0.18f), new(-1.26f, -0.04f), new(-1.06f, -0.26f), new(-0.78f, -0.37f),
            new(-0.46f, -0.28f), new(-0.18f, -0.17f), new(-0.04f, -0.12f)),
        // Pale yellow-tan reptile tail belly stripe
        Polygon(Belly, -0.005f,
            new(-0.10f, -0.09f), new(-0.46f, -0.22f), new(-0.78f, -0.31f),
            new(-1.02f, -0.23f), new(-0.78f, -0.35f), new(-0.46f, -0.27f), new(-0.12f, -0.14f)),
        // Subtle dark green scale bands across the tail
        Polygon(Shade, -0.006f, new(-0.26f, 0.01f), new(-0.34f, -0.03f), new(-0.30f, -0.14f), new(-0.22f, -0.11f)),
        Polygon(Shade, -0.006f, new(-0.48f, -0.09f), new(-0.56f, -0.13f), new(-0.52f, -0.22f), new(-0.44f, -0.19f)),
        Polygon(Shade, -0.006f, new(-0.72f, -0.20f), new(-0.80f, -0.24f), new(-0.76f, -0.30f), new(-0.68f, -0.27f)));

    private static RenderGraphic Head() => RenderGraphic.Group(
        // Swept-back lizard crest spines along the crown
        Polygon(Paint(Crest, Thin, InkColor), 0.02f,
            new(-0.10f, 0.16f), new(-0.32f, 0.30f), new(-0.20f, 0.10f),
            new(-0.36f, 0.16f), new(-0.22f, 0.02f), new(-0.34f, 0.01f), new(-0.14f, -0.06f)),
        // Lower jaw + sandy throat
        Polygon(Paint(Belly, Line, InkColor), 0.01f,
            new(-0.10f, -0.04f), new(0.42f, -0.04f), new(0.36f, -0.15f), new(0.08f, -0.18f), new(-0.14f, -0.12f)),
        // Dark mouth crease & jagged white reptile fangs
        Polygon("#7a2d33", 0.005f,
            new(0.04f, -0.03f), new(0.44f, -0.03f), new(0.36f, -0.09f), new(0.06f, -0.08f)),
        Polygon(Paint("#fff5d6", 0.012f, InkColor), 0.002f,
            new(0.36f, -0.03f), new(0.42f, -0.03f), new(0.39f, -0.10f)),
        Polygon(Paint("#fff5d6", 0.012f, InkColor), 0.002f,
            new(0.22f, -0.03f), new(0.28f, -0.03f), new(0.25f, -0.09f)),
        // Main sculpted lizard skull & elongated snout
        Polygon(Paint(Scales, Line, InkColor), 0f,
            new(-0.22f, -0.06f), new(-0.20f, 0.12f), new(-0.04f, 0.22f), new(0.18f, 0.20f),
            new(0.44f, 0.13f), new(0.52f, 0.04f), new(0.46f, -0.04f), new(0.14f, -0.05f),
            new(-0.08f, -0.10f)),
        // Lighter green snout ridge & darker scaly cheek
        Polygon(Ridge, -0.004f,
            new(-0.08f, 0.13f), new(0.14f, 0.17f), new(0.42f, 0.10f), new(0.18f, 0.09f)),
        Polygon(Shade, -0.004f,
            new(-0.18f, -0.04f), new(0.12f, -0.01f), new(0.08f, -0.07f), new(-0.08f, -0.09f)),
        // Flared nostril near snout tip
        Oval(InkColor, -0.012f, 0.44f, 0.062f, 0.026f, 0.018f),
        // Fierce amber reptilian eye + vertical slit pupil + angled scaly brow
        Oval(Paint(Eye, Thin, InkColor), -0.014f, 0.16f, 0.078f, 0.072f, 0.056f),
        Oval(InkColor, -0.018f, 0.17f, 0.078f, 0.016f, 0.046f),
        Polygon(InkColor, -0.020f,
            new(0.06f, 0.12f), new(0.25f, 0.09f), new(0.24f, 0.13f), new(0.08f, 0.15f)));
}
