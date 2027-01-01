using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Dragons.DragonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Dragons;

public readonly record struct DragonContacts(
    CollisionMask Body,
    CollisionMask Head,
    PartContact Bite,
    PartContact Claws);

/// <summary>
/// Procedural dragon artwork on <see cref="DragonSkeleton"/>: Fire (red), Ice (white),
/// Bone (skeletal undead), plus their three breath projectiles.
/// </summary>
public static class DragonBody
{
    private const float Line = 0.032f;
    private const float Thin = 0.022f;

    private sealed record Palette(
        string Scale,
        string Shadow,
        string Highlight,
        string Belly,
        string WingNear,
        string WingFar,
        string WingArmNear,
        string WingArmFar,
        string Horn,
        string Eye,
        string Mouth,
        string Ink);

    private static readonly Palette FirePalette = new(
        Scale: "#c8362a",
        Shadow: "#7d1f22",
        Highlight: "#ea603d",
        Belly: "#e8a84c",
        WingNear: "#9e2b27",
        WingFar: "#5d1a1f",
        WingArmNear: "#b53028",
        WingArmFar: "#6c1d22",
        Horn: "#f3dfb2",
        Eye: "#ffd23c",
        Mouth: "#6c1721",
        Ink: "#26191e");

    private static readonly Palette IcePalette = new(
        Scale: "#eef6fd",
        Shadow: "#9dbbd6",
        Highlight: "#ffffff",
        Belly: "#cde3f5",
        WingNear: "#c2dff7",
        WingFar: "#81a6c7",
        WingArmNear: "#dcecf9",
        WingArmFar: "#8eb1cf",
        Horn: "#7ce4ff",
        Eye: "#2be0ff",
        Mouth: "#4b6c8c",
        Ink: "#24354a");

    private static readonly Palette DrakePalette = new(
        Scale: "#8c5c38",
        Shadow: "#523523",
        Highlight: "#b8824e",
        Belly: "#d9be82",
        WingNear: "#704a30",
        WingFar: "#442c1e",
        WingArmNear: "#7c5032",
        WingArmFar: "#4d3221",
        Horn: "#d8c79e",
        Eye: "#c8e03c",
        Mouth: "#722b30",
        Ink: "#241b17");

    private const string BoneIvory = "#fff1cc";
    private const string BoneShade = "#c9b896";
    private const string BoneSocket = "#20202c";
    private const string BoneEmber = "#ff893e";
    private const string BoneInk = "#231f27";

    private static readonly RenderMaterial2D TatteredNear = RenderMaterial2D.FromColors(
        new Color4b(86, 92, 108, 175), ColorExtensions.FromHexRgb(BoneInk), 0.02f, StrokeUnits2D.World);
    private static readonly RenderMaterial2D TatteredFar = RenderMaterial2D.FromColors(
        new Color4b(54, 59, 72, 165), ColorExtensions.FromHexRgb(BoneInk), 0.02f, StrokeUnits2D.World);

    public static ImmutableArray<Attachment> Fire(DragonContacts contacts = default) => BuildScaled(FirePalette, contacts);

    public static ImmutableArray<Attachment> Ice(DragonContacts contacts = default) => BuildScaled(IcePalette, contacts);

    public static ImmutableArray<Attachment> Drake(DragonContacts contacts = default) => BuildScaled(DrakePalette, contacts, lizard: true);

    public static ImmutableArray<Attachment> Bone(DragonContacts contacts = default)
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();

        // Double-folded skeletal wings (far behind, near on side)
        AddBoneWing(parts, near: false);
        AddBoneWing(parts, near: true);

        // Far skeletal legs
        AddBoneLeg(parts, "far-hind", FarHindThigh, FarHindShin, FarHindFootArt, 0.31f, 0.31f, BoneShade, 0.20f, default);
        AddBoneLeg(parts, "far-front", FarFrontUpper, FarFrontLower, FarFrontClawArt, 0.27f, 0.30f, BoneShade, 0.20f, contacts.Claws);

        // Articulated skeletal tail vertebrae + bony spade tip
        AddBoneTail(parts);

        // Ribcage & spine torso with a continuous hurtbox across the ribs
        parts.Add(Attachment.Graphic("body", BodyArt, BoneTorso(), 0f,
            colliders: PartCollider.Optional("body", contacts.Body, Ellipse2D.Create(new(0.64f, 0.34f), new(0f, 0.02f)))));

        // Near skeletal legs
        AddBoneLeg(parts, "near-hind", NearHindThigh, NearHindShin, NearHindFootArt, 0.31f, 0.31f, BoneIvory, -0.06f, default);
        AddBoneLeg(parts, "near-front", NearFrontUpper, NearFrontLower, NearFrontClawArt, 0.27f, 0.30f, BoneIvory, -0.06f, contacts.Claws);

        // Articulated neck vertebrae
        parts.Add(Attachment.Graphic("neck-lower", NeckLowerArt, BoneNeckSegment(0.416f, 0.12f), 0f,
            colliders: PartCollider.Optional("neck-lower", contacts.Body, Capsule2.Create(default, new(0f, 0.416f), 0.13f))));
        parts.Add(Attachment.Graphic("neck-upper", NeckUpperArt, BoneNeckSegment(0.368f, 0.105f), 0f));

        // Dragon skull & hinged skeletal jaw (slightly scaled up for strong silhouette readability)
        parts.Add(Attachment.Graphic("jaw", JawArt, BoneJaw(), -0.02f,
            colliders: PartCollider.Optional("jaw", contacts.Bite.Mask,
                SimplePolygon2D.Create([new(-0.08f, 0.03f), new(0.60f, 0.01f), new(0.50f, -0.16f), new(-0.06f, -0.13f)]),
                contacts.Bite.Group)));
        parts.Add(Attachment.Graphic("head", HeadArt, BoneSkull(), -0.06f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(0.42f, 0.27f), new(0.20f, 0.05f)))));

        return parts.ToImmutable();
    }

    private static ImmutableArray<Attachment> BuildScaled(Palette p, DragonContacts contacts, bool lizard = false)
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();

        // Double-folded dragon wings
        AddScaledWing(parts, p, near: false);
        AddScaledWing(parts, p, near: true);

        // Far legs
        AddScaledLeg(parts, p, "far-hind", FarHindThigh, FarHindShin, FarHindFootArt, 0.31f, 0.31f, p.Shadow, 0.20f, default);
        AddScaledLeg(parts, p, "far-front", FarFrontUpper, FarFrontLower, FarFrontClawArt, 0.27f, 0.30f, p.Shadow, 0.20f, contacts.Claws);

        // 4-segment articulated tail (whip-like lizard tail for drake, barbed spade tip for dragons)
        AddScaledTail(parts, p, lizard);

        // Muscular torso + segmented belly plates + dorsal back spines
        parts.Add(Attachment.Graphic("body", BodyArt, ScaledTorso(p, lizard), 0f,
            colliders: PartCollider.Optional("body", contacts.Body, Ellipse2D.Create(new(0.66f, 0.36f), new(0f, 0.02f)))));

        // Near legs
        AddScaledLeg(parts, p, "near-hind", NearHindThigh, NearHindShin, NearHindFootArt, 0.31f, 0.31f, p.Scale, -0.06f, default);
        AddScaledLeg(parts, p, "near-front", NearFrontUpper, NearFrontLower, NearFrontClawArt, 0.27f, 0.30f, p.Scale, -0.06f, contacts.Claws);

        // 2-segment neck with belly plates and dorsal spines
        parts.Add(Attachment.Graphic("neck-lower", NeckLowerArt, ScaledNeckSegment(p, 0.416f, 0.165f, 0.14f, lizard), 0f,
            colliders: PartCollider.Optional("neck-lower", contacts.Body, Capsule2.Create(default, new(0f, 0.416f), 0.15f))));
        parts.Add(Attachment.Graphic("neck-upper", NeckUpperArt, ScaledNeckSegment(p, 0.368f, 0.14f, 0.12f, lizard), 0f));

        // Hinged lower jaw + head (broader, hornless/low-ridged lizard snout for drake)
        parts.Add(Attachment.Graphic("jaw", JawArt, lizard ? LizardJaw(p) : ScaledJaw(p), -0.02f,
            colliders: PartCollider.Optional("jaw", contacts.Bite.Mask,
                SimplePolygon2D.Create([new(-0.08f, 0.03f), new(0.60f, 0.01f), new(0.50f, -0.16f), new(-0.08f, -0.14f)]),
                contacts.Bite.Group)));
        parts.Add(Attachment.Graphic("head", HeadArt, lizard ? LizardHead(p) : ScaledHead(p), -0.06f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(0.42f, 0.27f), new(0.20f, 0.05f)))));

        return parts.ToImmutable();
    }

    // --- Scaled Dragon Parts ---

    private static RenderGraphic ScaledTorso(Palette p, bool lizard) => RenderGraphic.Group(
        // Dorsal spines along back (lower serrated iguana ridge for drake)
        lizard
            ? Polygon(Paint(p.Shadow, Thin, p.Ink), 0.01f,
                new(-0.46f, 0.24f), new(-0.44f, 0.34f), new(-0.34f, 0.29f),
                new(-0.24f, 0.38f), new(-0.12f, 0.32f), new(0.02f, 0.40f),
                new(0.14f, 0.33f), new(0.28f, 0.38f), new(0.42f, 0.26f))
            : Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
                new(-0.46f, 0.24f), new(-0.52f, 0.42f), new(-0.34f, 0.30f),
                new(-0.22f, 0.47f), new(-0.08f, 0.34f), new(0.08f, 0.49f),
                new(0.20f, 0.34f), new(0.38f, 0.45f), new(0.44f, 0.26f)),
        // Main muscular chest & torso silhouette
        Polygon(Paint(p.Scale, Line, p.Ink), 0f,
            new(-0.62f, 0.08f), new(-0.46f, 0.28f), new(-0.12f, 0.36f), new(0.32f, 0.34f),
            new(0.64f, 0.22f), new(0.72f, -0.06f), new(0.52f, -0.32f), new(0.12f, -0.36f),
            new(-0.34f, -0.28f), new(-0.64f, -0.14f)),
        // Upper highlight crest
        Polygon(p.Highlight, -0.005f,
            new(-0.44f, 0.20f), new(-0.12f, 0.31f), new(0.28f, 0.29f), new(0.52f, 0.19f),
            new(0.22f, 0.18f), new(-0.14f, 0.21f)),
        // Lower flank shadow
        Polygon(p.Shadow, -0.005f,
            new(-0.54f, -0.06f), new(-0.20f, -0.02f), new(0.24f, -0.06f), new(0.56f, -0.16f),
            new(0.46f, -0.28f), new(0.08f, -0.31f), new(-0.34f, -0.24f)),
        // Reptilian flank mottling for drake
        lizard
            ? RenderGraphic.Group(
                Oval(p.Shadow, -0.007f, -0.26f, 0.08f, 0.11f, 0.055f),
                Oval(p.Shadow, -0.007f, 0.04f, 0.10f, 0.12f, 0.055f),
                Oval(p.Shadow, -0.007f, 0.34f, 0.06f, 0.10f, 0.05f))
            : RenderGraphic.Empty,
        // Armored belly plates
        Polygon(Paint(p.Belly, Thin, p.Ink), -0.01f,
            new(-0.44f, -0.22f), new(-0.10f, -0.20f), new(0.32f, -0.18f), new(0.62f, -0.08f),
            new(0.50f, -0.32f), new(0.12f, -0.36f), new(-0.30f, -0.29f)),
        Line(p.Ink, -0.015f, 0.018f, [new(-0.14f, -0.20f), new(-0.18f, -0.32f)]),
        Line(p.Ink, -0.015f, 0.018f, [new(0.08f, -0.19f), new(0.04f, -0.35f)]),
        Line(p.Ink, -0.015f, 0.018f, [new(0.30f, -0.18f), new(0.24f, -0.34f)]),
        Line(p.Ink, -0.015f, 0.018f, [new(0.49f, -0.13f), new(0.43f, -0.30f)]));

    private static RenderGraphic ScaledNeckSegment(Palette p, float len, float r0, float r1, bool lizard) => RenderGraphic.Group(
        // Dorsal crest spines on -X side (lower reptilian ridges for drake)
        Polygon(Paint(lizard ? p.Shadow : p.Horn, Thin, p.Ink), 0.01f,
            new(-r0 * 0.45f, len * 0.08f), new(-r0 * (lizard ? 1.25f : 1.55f), len * 0.34f), new(-r1 * 0.85f, len * 0.50f),
            new(-r1 * (lizard ? 1.25f : 1.55f), len * 0.78f), new(-r1 * 0.45f, len * 0.94f)),
        // Neck body
        Polygon(Paint(p.Scale, Line, p.Ink), 0f,
            new(-r0, -0.04f), new(-r1, len + 0.04f), new(r1, len + 0.04f), new(r0, -0.04f)),
        // Belly plates on +X (throat) side
        Polygon(Paint(p.Belly, Thin, p.Ink), -0.008f,
            new(r0 * 0.25f, -0.02f), new(r1 * 0.25f, len + 0.02f), new(r1, len + 0.02f), new(r0, -0.02f)),
        Line(p.Ink, -0.012f, 0.016f, [new(r0 * 0.3f, len * 0.35f), new(r0 * 0.95f, len * 0.35f)]),
        Line(p.Ink, -0.012f, 0.016f, [new(r1 * 0.3f, len * 0.70f), new(r1 * 0.95f, len * 0.70f)]));

    private static RenderGraphic ScaledHead(Palette p) => RenderGraphic.Group(
        // Far swept horn behind head
        Polygon(Paint(p.Shadow, Thin, p.Ink), 0.03f,
            new(-0.04f, 0.20f), new(-0.38f, 0.44f), new(-0.60f, 0.50f), new(-0.36f, 0.29f), new(0.06f, 0.14f)),
        // Upper fangs protruding down
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
            new(0.52f, -0.05f), new(0.61f, -0.05f), new(0.57f, -0.19f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
            new(0.34f, -0.05f), new(0.42f, -0.05f), new(0.38f, -0.15f)),
        // Fierce angular dragon skull & snout
        Polygon(Paint(p.Scale, Line, p.Ink), 0f,
            new(-0.24f, -0.04f), new(-0.20f, 0.18f), new(0.05f, 0.28f), new(0.30f, 0.23f),
            new(0.64f, 0.15f), new(0.75f, 0.05f), new(0.70f, -0.07f), new(0.28f, -0.08f),
            new(-0.09f, -0.11f)),
        // Snout highlight & cheek shadow
        Polygon(p.Highlight, -0.005f,
            new(-0.11f, 0.15f), new(0.09f, 0.23f), new(0.55f, 0.13f), new(0.21f, 0.13f)),
        Polygon(p.Shadow, -0.005f,
            new(-0.20f, -0.03f), new(0.21f, -0.01f), new(0.16f, -0.08f), new(-0.09f, -0.10f)),
        // Near swept horn
        Polygon(Paint(p.Horn, Thin, p.Ink), -0.015f,
            new(-0.09f, 0.16f), new(-0.43f, 0.35f), new(-0.71f, 0.42f), new(-0.43f, 0.18f), new(-0.02f, 0.07f)),
        // Cheek frill spike
        Polygon(Paint(p.Horn, Thin, p.Ink), -0.015f,
            new(-0.14f, 0.02f), new(-0.39f, 0.02f), new(-0.20f, -0.08f)),
        // Nostril
        Oval(p.Ink, -0.02f, 0.64f, 0.074f, 0.036f, 0.023f),
        // Fierce glowing eye + angry brow + vertical slit pupil
        Polygon(Paint(p.Eye, Thin, p.Ink), -0.02f,
            new(0.11f, 0.08f), new(0.26f, 0.14f), new(0.36f, 0.06f), new(0.22f, 0.02f)),
        Oval(p.Ink, -0.025f, 0.24f, 0.078f, 0.020f, 0.052f),
        Polygon(p.Ink, -0.028f,
            new(0.07f, 0.14f), new(0.37f, 0.09f), new(0.34f, 0.15f), new(0.09f, 0.19f)));

    private static RenderGraphic ScaledJaw(Palette p) => RenderGraphic.Group(
        // Open mouth interior
        Polygon(p.Mouth, 0.01f,
            new(-0.04f, 0.02f), new(0.55f, 0.01f), new(0.44f, -0.09f), new(-0.04f, -0.07f)),
        // Lower fangs
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.005f,
            new(0.41f, -0.01f), new(0.48f, -0.01f), new(0.46f, 0.09f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.005f,
            new(0.23f, -0.02f), new(0.30f, -0.02f), new(0.26f, 0.07f)),
        // Lower jaw armor
        Polygon(Paint(p.Belly, Line, p.Ink), 0f,
            new(-0.11f, 0.02f), new(0.02f, -0.02f), new(0.57f, -0.02f), new(0.50f, -0.12f),
            new(0.18f, -0.16f), new(-0.11f, -0.11f)),
        // Chin spike
        Polygon(Paint(p.Horn, Thin, p.Ink), -0.005f,
            new(0.20f, -0.15f), new(0.09f, -0.24f), new(0.07f, -0.12f)));

    // Flatter, broader monitor-lizard / komodo-like head with low bumpy brow ridges & stubby horn nubs
    private static RenderGraphic LizardHead(Palette p) => RenderGraphic.Group(
        // Row of jagged reptile teeth along the upper jaw
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
            new(0.56f, -0.04f), new(0.64f, -0.04f), new(0.60f, -0.15f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
            new(0.41f, -0.05f), new(0.49f, -0.05f), new(0.45f, -0.14f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.01f,
            new(0.26f, -0.05f), new(0.34f, -0.05f), new(0.30f, -0.12f)),
        // Low, elongated reptilian skull & rounded snout (no tall sweeping dragon antlers)
        Polygon(Paint(p.Scale, Line, p.Ink), 0f,
            new(-0.24f, -0.04f), new(-0.20f, 0.14f), new(-0.02f, 0.21f), new(0.26f, 0.19f),
            new(0.62f, 0.14f), new(0.76f, 0.06f), new(0.74f, -0.05f), new(0.28f, -0.07f),
            new(-0.09f, -0.10f)),
        // Warm tan lizard snout ridge & dark mottled cheek
        Polygon(p.Highlight, -0.005f,
            new(-0.10f, 0.12f), new(0.14f, 0.17f), new(0.62f, 0.11f), new(0.22f, 0.09f)),
        Polygon(p.Shadow, -0.005f,
            new(-0.21f, -0.02f), new(0.18f, -0.01f), new(0.14f, -0.07f), new(-0.09f, -0.09f)),
        // Low scaly temporal ridge & stubby lizard ear-nubs instead of huge dragon horns
        Polygon(Paint(p.Shadow, Thin, p.Ink), -0.014f,
            new(-0.14f, 0.14f), new(-0.34f, 0.22f), new(-0.24f, 0.09f), new(-0.36f, 0.06f), new(-0.18f, -0.02f)),
        Oval(p.Shadow, -0.012f, -0.04f, 0.02f, 0.055f, 0.042f),
        // Prominent lizard nostril near tip of snout
        Oval(p.Ink, -0.02f, 0.65f, 0.072f, 0.036f, 0.022f),
        // Bright yellow-green reptilian eye + dark slit pupil + heavy scaly brow
        Oval(Paint(p.Eye, Thin, p.Ink), -0.02f, 0.23f, 0.085f, 0.092f, 0.066f),
        Oval(p.Ink, -0.025f, 0.24f, 0.085f, 0.020f, 0.052f),
        Polygon(p.Ink, -0.028f,
            new(0.11f, 0.13f), new(0.35f, 0.11f), new(0.33f, 0.15f), new(0.13f, 0.17f)));

    private static RenderGraphic LizardJaw(Palette p) => RenderGraphic.Group(
        Polygon(p.Mouth, 0.01f,
            new(-0.04f, 0.02f), new(0.56f, 0.01f), new(0.45f, -0.08f), new(-0.04f, -0.06f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.005f,
            new(0.44f, -0.01f), new(0.51f, -0.01f), new(0.48f, 0.08f)),
        Polygon(Paint(p.Horn, Thin, p.Ink), 0.005f,
            new(0.28f, -0.02f), new(0.34f, -0.02f), new(0.31f, 0.06f)),
        // Sleek tapered lizard lower jaw (no spiky dragon chin beard)
        Polygon(Paint(p.Belly, Line, p.Ink), 0f,
            new(-0.11f, 0.02f), new(0.02f, -0.02f), new(0.60f, -0.02f), new(0.52f, -0.11f),
            new(0.18f, -0.14f), new(-0.11f, -0.10f)));

    private static void AddScaledTail(ImmutableArray<Attachment>.Builder parts, Palette p, bool lizard)
    {
        (MountId Mount, float Len, float R0, float R1, bool Tip)[] segs =
        [
            (Tail0Art, 0.467f, 0.21f, 0.16f, false),
            (Tail1Art, 0.442f, 0.16f, 0.115f, false),
            (Tail2Art, 0.403f, 0.115f, 0.075f, false),
            (Tail3Art, 0.354f, 0.075f, 0.036f, true),
        ];
        for (var i = 0; i < segs.Length; i++)
        {
            var (mount, len, r0, r1, tip) = segs[i];
            var g = ImmutableArray.CreateBuilder<RenderGraphic>();
            // Dorsal spine on +X side (remember for tail aiming -X, local +X is UP!)
            g.Add(Polygon(Paint(lizard ? p.Shadow : p.Horn, Thin, p.Ink), 0.01f,
                new(r0 * 0.7f, len * 0.15f), new(r0 * (lizard ? 1.25f : 1.5f), len * 0.42f), new(r1 * 0.85f, len * 0.65f)));
            // Main tail segment
            g.Add(Polygon(Paint(p.Scale, Line, p.Ink), 0f,
                new(-r0, -0.03f), new(-r1, len + 0.03f), new(r1, len + 0.03f), new(r0, -0.03f)));
            // Belly stripe on -X (underside)
            g.Add(Polygon(p.Belly, -0.005f,
                new(-r0 * 0.92f, 0f), new(-r1 * 0.92f, len), new(-r1 * 0.35f, len), new(-r0 * 0.35f, 0f)));
            if (tip)
            {
                if (lizard)
                {
                    // Sleek tapering lizard whip-tail tip
                    g.Add(Polygon(Paint(p.Scale, Thin, p.Ink), -0.008f,
                        new(-r1, len - 0.02f), new(0f, len + 0.34f), new(r1, len - 0.02f)));
                }
                else
                {
                    // Barbed dragon tail spade
                    g.Add(Polygon(Paint(p.Shadow, Thin, p.Ink), -0.01f,
                        new(0f, len - 0.04f), new(0.14f, len + 0.06f), new(0.02f, len + 0.28f),
                        new(-0.14f, len + 0.06f)));
                    g.Add(Polygon(p.Highlight, -0.015f,
                        new(0f, len + 0.02f), new(0.08f, len + 0.08f), new(0.01f, len + 0.22f)));
                }
            }
            parts.Add(Attachment.Graphic($"tail-{i}", mount, RenderGraphic.Group(g.ToImmutable()), 0.01f * i));
        }
    }

    private static void AddScaledLeg(
        ImmutableArray<Attachment>.Builder parts,
        Palette p,
        string prefix,
        MountId upper,
        MountId lower,
        MountId foot,
        float upperLen,
        float lowerLen,
        string color,
        float layer,
        PartContact claws)
    {
        parts.Add(Attachment.Graphic($"{prefix}-upper", upper,
            Oval(Paint(color, Line, p.Ink), 0f, 0f, upperLen * 0.5f, 0.135f, upperLen * 0.62f), layer));
        parts.Add(Attachment.Graphic($"{prefix}-lower", lower,
            Oval(Paint(color, Line, p.Ink), 0f, 0f, lowerLen * 0.5f, 0.095f, lowerLen * 0.58f), layer - 0.01f));
        parts.Add(Attachment.Graphic($"{prefix}-foot", foot, RenderGraphic.Group(
            Polygon(Paint(color, Thin, p.Ink), 0f,
                new(-0.09f, 0.05f), new(0.14f, 0.04f), new(0.18f, -0.05f), new(-0.08f, -0.06f)),
            // Three sharp talons
            Polygon(Paint(p.Horn, Thin, p.Ink), -0.005f,
                new(0.10f, 0.02f), new(0.27f, -0.01f), new(0.15f, -0.06f)),
            Polygon(Paint(p.Horn, Thin, p.Ink), -0.008f,
                new(0.05f, -0.02f), new(0.21f, -0.11f), new(0.08f, -0.07f)),
            Polygon(Paint(p.Horn, Thin, p.Ink), -0.005f,
                new(-0.05f, -0.02f), new(-0.18f, -0.09f), new(-0.08f, 0.01f))),
            layer - 0.02f,
            colliders: PartCollider.Optional($"{prefix}-claws", claws.Mask,
                Ellipse2D.Create(new(0.22f, 0.14f), new(0.08f, -0.02f)), claws.Group)));
    }

    internal static ImmutableArray<Attachment> FireWings()
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();
        AddScaledWing(parts, FirePalette, near: false);
        AddScaledWing(parts, FirePalette, near: true);
        return parts.ToImmutable();
    }

    private static void AddScaledWing(ImmutableArray<Attachment>.Builder parts, Palette p, bool near)
    {
        var prefix = near ? "near-wing" : "far-wing";
        var membraneColor = near ? p.WingNear : p.WingFar;
        var armColor = near ? p.WingArmNear : p.WingArmFar;
        var baseLayer = near ? 0f : 0.02f;
        var corners = WingMembraneCorners(near, tattered: false);

        // Stretched scalloped bat/dragon wing membrane spanning ALL 4 joints (2 folds!)
        parts.Add(WingSkin($"{prefix}-membrane", corners, Paint(membraneColor, Line, p.Ink), baseLayer));

        // Radiating wing-finger struts from wrist knuckle into the scalloped membrane
        AddWingFingerStruts(parts, prefix, near, Paint(armColor, Thin, p.Ink), baseLayer - 0.01f);

        // Articulated 3-segment wing arm bone (Shoulder -> Elbow -> Wrist -> Tip)
        JointId[] armJoints = near
            ? [NearWingShoulder, NearWingElbow, NearWingWrist, NearWingTip]
            : [FarWingShoulder, FarWingElbow, FarWingWrist, FarWingTip];
        parts.Add(Attachment.Limb($"{prefix}-arm", [.. armJoints],
            Paint(armColor, Thin, p.Ink, stroke: near ? 0.085f : 0.072f), baseLayer - 0.02f, softness: 0.45f));

        // Iconic dragon wing thumb-claw protruding forward/up from the wrist fold!
        var wristMount = near ? NearWingHand : FarWingHand;
        parts.Add(Attachment.Graphic($"{prefix}-claw", wristMount,
            Polygon(Paint(p.Horn, Thin, p.Ink), 0f,
                new(0f, -0.04f), new(0.28f, 0.14f), new(0.10f, -0.08f)),
            baseLayer - 0.03f));
    }

    // --- Bone Dragon Parts ---

    private static RenderGraphic BoneTorso()
    {
        var g = ImmutableArray.CreateBuilder<RenderGraphic>();
        // Dorsal neural spine ridge
        g.Add(Polygon(Paint(BoneShade, Thin, BoneInk), 0.02f,
            new(-0.56f, 0.10f), new(-0.46f, 0.36f), new(-0.32f, 0.24f),
            new(-0.18f, 0.42f), new(-0.04f, 0.28f), new(0.12f, 0.45f),
            new(0.24f, 0.29f), new(0.42f, 0.40f), new(0.54f, 0.18f)));
        // Curved spine column
        g.Add(Polygon(Paint(BoneShade, Thin, BoneInk), 0.01f,
            new(-0.62f, 0.02f), new(-0.24f, 0.24f), new(0.26f, 0.24f), new(0.62f, 0.14f),
            new(0.56f, 0.02f), new(0.22f, 0.10f), new(-0.22f, 0.10f), new(-0.58f, -0.08f)));
        // Dark hollow cavity behind the ribs for crisp silhouette readability
        g.Add(Oval(BoneSocket, 0.005f, 0.06f, -0.04f, 0.42f, 0.24f));
        // Pelvis & shoulder girdle
        g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), -0.005f,
            new(-0.62f, 0.02f), new(-0.40f, 0.16f), new(-0.26f, -0.04f), new(-0.38f, -0.24f), new(-0.56f, -0.18f)));
        g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), -0.005f,
            new(0.32f, 0.22f), new(0.62f, 0.16f), new(0.66f, -0.08f), new(0.44f, -0.26f), new(0.28f, -0.14f)));
        // Sternum keel plate
        g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), -0.01f,
            new(-0.08f, -0.26f), new(0.34f, -0.32f), new(0.56f, -0.18f), new(0.46f, -0.14f), new(0.26f, -0.22f)));
        // Five sweeping ivory ribs
        for (var i = 0; i < 5; i++)
        {
            var x = -0.26f + i * 0.16f;
            var drop = 0.28f + (i is 2 or 3 ? 0.06f : 0f);
            g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), -0.015f,
                new(x - 0.04f, 0.20f), new(x + 0.04f, 0.20f), new(x + 0.10f, -drop * 0.45f),
                new(x + 0.03f, -drop), new(x - 0.05f, -drop + 0.03f), new(x + 0.01f, -drop * 0.42f)));
        }
        return RenderGraphic.Group(g.ToImmutable());
    }

    private static RenderGraphic BoneNeckSegment(float len, float w)
    {
        var g = ImmutableArray.CreateBuilder<RenderGraphic>();
        // Three articulated neck vertebrae per segment
        for (var i = 0; i < 3; i++)
        {
            var y0 = len * (i / 3f);
            var y1 = len * ((i + 1) / 3f);
            var ym = (y0 + y1) * 0.5f;
            g.Add(Polygon(Paint(BoneShade, Thin, BoneInk), 0.005f,
                new(-w * 0.8f, y0 + 0.02f), new(-w * 1.65f, ym), new(-w * 0.8f, y1 - 0.02f)));
            g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), 0f,
                new(-w * 0.85f, y0), new(-w * 0.55f, ym), new(-w * 0.85f, y1),
                new(w * 0.70f, y1), new(w * 0.45f, ym), new(w * 0.70f, y0)));
        }
        return RenderGraphic.Group(g.ToImmutable());
    }

    private static RenderGraphic BoneSkull() => RenderGraphic.Group(
        // Far curved bony horn
        Polygon(Paint(BoneShade, Thin, BoneInk), 0.03f,
            new(-0.04f, 0.20f), new(-0.38f, 0.44f), new(-0.62f, 0.50f), new(-0.36f, 0.28f), new(0.06f, 0.14f)),
        // Craggy dragon skull outline with tooth row
        Polygon(Paint(BoneIvory, Line, BoneInk), 0f,
            new(-0.24f, -0.02f), new(-0.20f, 0.19f), new(0.05f, 0.29f), new(0.32f, 0.23f),
            new(0.66f, 0.15f), new(0.75f, 0.04f), new(0.69f, -0.07f),
            new(0.64f, -0.18f), new(0.57f, -0.08f), new(0.48f, -0.16f), new(0.41f, -0.08f),
            new(0.32f, -0.15f), new(0.25f, -0.07f), new(0.14f, -0.14f), new(0.07f, -0.07f),
            new(-0.11f, -0.10f)),
        // Shaded back cranium
        Polygon(BoneShade, -0.005f,
            new(-0.22f, 0.02f), new(-0.16f, 0.16f), new(0.02f, 0.05f), new(-0.09f, -0.08f)),
        // Cranium crack
        Line(BoneInk, -0.008f, 0.016f, [new(-0.04f, 0.25f), new(0.02f, 0.17f), new(-0.03f, 0.11f)]),
        // Near curved bony horn
        Polygon(Paint(BoneIvory, Thin, BoneInk), -0.015f,
            new(-0.09f, 0.16f), new(-0.45f, 0.35f), new(-0.73f, 0.42f), new(-0.43f, 0.18f), new(-0.02f, 0.07f)),
        // Hollow dark eye socket + ember glow (matching UndeadBody!)
        Polygon(BoneSocket, -0.018f,
            new(0.09f, 0.07f), new(0.25f, 0.16f), new(0.39f, 0.07f), new(0.27f, 0.00f), new(0.14f, 0.01f)),
        Oval(BoneEmber, -0.024f, 0.24f, 0.074f, 0.046f, 0.039f),
        Oval("#ffe89c", -0.028f, 0.25f, 0.080f, 0.020f, 0.018f),
        // Hollow dark nasal cavity
        Polygon(BoneSocket, -0.018f,
            new(0.52f, 0.07f), new(0.64f, 0.10f), new(0.66f, 0.02f), new(0.55f, 0.01f)));

    private static RenderGraphic BoneJaw() => RenderGraphic.Group(
        Polygon(BoneSocket, 0.01f,
            new(-0.04f, 0.02f), new(0.53f, 0.01f), new(0.41f, -0.08f), new(-0.04f, -0.06f)),
        Polygon(Paint(BoneShade, Line, BoneInk), 0f,
            new(-0.11f, 0.03f), new(0.02f, -0.03f), new(0.16f, -0.03f), new(0.21f, 0.05f),
            new(0.26f, -0.03f), new(0.34f, -0.02f), new(0.40f, 0.06f), new(0.46f, -0.02f),
            new(0.55f, -0.01f), new(0.50f, -0.12f), new(0.16f, -0.16f), new(-0.11f, -0.10f)));

    private static void AddBoneTail(ImmutableArray<Attachment>.Builder parts)
    {
        (MountId Mount, float Len, float R, bool Tip)[] segs =
        [
            (Tail0Art, 0.467f, 0.135f, false),
            (Tail1Art, 0.442f, 0.105f, false),
            (Tail2Art, 0.403f, 0.078f, false),
            (Tail3Art, 0.354f, 0.052f, true),
        ];
        for (var i = 0; i < segs.Length; i++)
        {
            var (mount, len, r, tip) = segs[i];
            var g = ImmutableArray.CreateBuilder<RenderGraphic>();
            for (var v = 0; v < 2; v++)
            {
                var y0 = len * (v * 0.5f);
                var y1 = len * ((v + 1) * 0.5f);
                var ym = (y0 + y1) * 0.5f;
                // Dorsal spine (+X is up on tail!)
                g.Add(Polygon(Paint(BoneShade, Thin, BoneInk), 0.006f,
                    new(r * 0.6f, y0 + 0.02f), new(r * 1.65f, ym), new(r * 0.6f, y1 - 0.02f)));
                g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), 0f,
                    new(-r * 0.8f, y0), new(-r * 0.45f, ym), new(-r * 0.8f, y1),
                    new(r * 0.8f, y1), new(r * 0.45f, ym), new(r * 0.8f, y0)));
            }
            if (tip)
            {
                g.Add(Polygon(Paint(BoneIvory, Thin, BoneInk), -0.008f,
                    new(0f, len - 0.03f), new(0.13f, len + 0.07f), new(0.01f, len + 0.27f), new(-0.13f, len + 0.07f)));
            }
            parts.Add(Attachment.Graphic($"tail-{i}", mount, RenderGraphic.Group(g.ToImmutable()), 0.01f * i));
        }
    }

    private static void AddBoneLeg(
        ImmutableArray<Attachment>.Builder parts,
        string prefix,
        MountId upper,
        MountId lower,
        MountId foot,
        float upperLen,
        float lowerLen,
        string color,
        float layer,
        PartContact claws)
    {
        parts.Add(Attachment.Graphic($"{prefix}-upper", upper, LongBone(upperLen, 0.075f, color), layer));
        parts.Add(Attachment.Graphic($"{prefix}-lower", lower, LongBone(lowerLen, 0.056f, color), layer - 0.01f));
        parts.Add(Attachment.Graphic($"{prefix}-foot", foot, RenderGraphic.Group(
            Oval(Paint(color, Thin, BoneInk), 0f, 0.02f, 0f, 0.085f, 0.05f),
            Polygon(Paint(BoneIvory, Thin, BoneInk), -0.005f, new(0.08f, 0.02f), new(0.26f, -0.01f), new(0.12f, -0.05f)),
            Polygon(Paint(BoneIvory, Thin, BoneInk), -0.008f, new(0.04f, -0.02f), new(0.20f, -0.11f), new(0.07f, -0.06f)),
            Polygon(Paint(BoneIvory, Thin, BoneInk), -0.005f, new(-0.04f, -0.02f), new(-0.17f, -0.08f), new(-0.06f, 0.01f))),
            layer - 0.02f,
            colliders: PartCollider.Optional($"{prefix}-claws", claws.Mask,
                Ellipse2D.Create(new(0.22f, 0.14f), new(0.08f, -0.02f)), claws.Group)));
    }

    private static RenderGraphic LongBone(float len, float r, string color) => Polygon(
        Paint(color, Thin, BoneInk), 0f,
        new(-r * 1.1f, 0f), new(-r * 0.6f, len * 0.22f), new(-r * 0.55f, len * 0.78f),
        new(-r * 1.15f, len * 0.96f), new(-r * 0.5f, len + 0.03f), new(r * 0.5f, len + 0.03f),
        new(r * 1.15f, len * 0.96f), new(r * 0.55f, len * 0.78f), new(r * 0.6f, len * 0.22f),
        new(r * 1.1f, 0f), new(r * 0.5f, -0.03f), new(-r * 0.5f, -0.03f));

    private static void AddBoneWing(ImmutableArray<Attachment>.Builder parts, bool near)
    {
        var prefix = near ? "near-wing" : "far-wing";
        var boneColor = near ? BoneIvory : BoneShade;
        var baseLayer = near ? 0f : 0.02f;

        // Tattered smoky-grey membrane shreds stretched across the double-folded wing
        parts.Add(WingSkin($"{prefix}-membrane", WingMembraneCorners(near, tattered: true),
            near ? TatteredNear : TatteredFar, baseLayer));

        // Stark bony finger struts radiating from wrist
        AddWingFingerStruts(parts, prefix, near, Paint(boneColor, Thin, BoneInk), baseLayer - 0.01f);

        // Articulated double-folded wing arm bones (Shoulder -> Elbow -> Wrist -> Tip)
        var upper = near ? NearWingUpper : FarWingUpper;
        var forearm = near ? NearWingForearm : FarWingForearm;
        var hand = near ? NearWingHand : FarWingHand;
        var upperLen = near ? 0.566f : 0.514f;
        var forearmLen = near ? 0.699f : 0.700f;
        var handLen = near ? 1.246f : 0.868f;
        parts.Add(Attachment.Graphic($"{prefix}-humerus", upper, LongBone(upperLen, 0.070f, boneColor), baseLayer - 0.02f));
        parts.Add(Attachment.Graphic($"{prefix}-radius", forearm, LongBone(forearmLen, 0.058f, boneColor), baseLayer - 0.025f));
        parts.Add(Attachment.Graphic($"{prefix}-phalanx", hand, LongBone(handLen, 0.044f, boneColor), baseLayer - 0.03f));

        // Bony thumb-claw protruding from the wrist knuckle
        parts.Add(Attachment.Graphic($"{prefix}-claw", hand,
            Polygon(Paint(boneColor, Thin, BoneInk), 0f,
                new(0f, -0.04f), new(0.28f, 0.14f), new(0.10f, -0.08f)),
            baseLayer - 0.035f));
    }

    // --- Shared Double-Folded Wing Skin & Strut Helpers ---

    private static ImmutableArray<SkinCorner> WingMembraneCorners(bool near, bool tattered)
    {
        var depth = tattered ? 0.18f : 0f;
        if (near)
        {
            return
            [
                new(NearWingUpper, Vector2f.Zero),
                new(NearWingForearm, Vector2f.Zero),
                new(NearWingHand, Vector2f.Zero),
                new(NearWingHand, new(0f, 1.246f)),
                // Trailing scalloped bays (deeper ragged notches for the bone dragon)
                new(NearWingHand, new(-0.28f + depth * 0.5f, 0.74f)),
                new(NearWingHand, new(-0.94f, 0.62f)),
                new(NearWingHand, new(-0.56f + depth, 0.20f)),
                new(NearWingUpper, new(-0.50f, 0.50f)),
                new(BodyArt, new(-0.26f, 0.08f + depth * 0.35f), -0.12f),
            ];
        }

        return
        [
            new(FarWingUpper, Vector2f.Zero),
            new(FarWingForearm, Vector2f.Zero),
            new(FarWingHand, Vector2f.Zero),
            new(FarWingHand, new(0f, 0.868f)),
            new(FarWingHand, new(-0.32f + depth * 0.5f, 0.52f)),
            new(FarWingHand, new(-0.90f, 0.34f)),
            new(FarWingForearm, new(-0.34f + depth, 0.02f)),
            new(FarWingUpper, new(-0.46f, 0.22f)),
            new(BodyArt, new(0.06f, 0.18f + depth * 0.3f), 0.28f),
        ];
    }

    private static void AddWingFingerStruts(
        ImmutableArray<Attachment>.Builder parts,
        string prefix,
        bool near,
        RenderMaterial2D material,
        float layer)
    {
        if (near)
        {
            // Finger 1: Wrist -> outer trailing finger point
            parts.Add(WingSkin($"{prefix}-finger-1",
            [
                new(NearWingHand, new(-0.02f, 0.04f)),
                new(NearWingHand, new(0.02f, -0.02f)),
                new(NearWingHand, new(-0.94f, 0.62f)),
            ], material, layer));
            // Finger 2: Wrist -> inner trailing finger point
            parts.Add(WingSkin($"{prefix}-finger-2",
            [
                new(NearWingHand, new(-0.02f, 0.02f)),
                new(NearWingHand, new(0.02f, -0.03f)),
                new(NearWingUpper, new(-0.50f, 0.50f)),
            ], material, layer));
        }
        else
        {
            parts.Add(WingSkin($"{prefix}-finger-1",
            [
                new(FarWingHand, new(-0.02f, 0.04f)),
                new(FarWingHand, new(0.02f, -0.02f)),
                new(FarWingHand, new(-0.90f, 0.34f)),
            ], material, layer));
            parts.Add(WingSkin($"{prefix}-finger-2",
            [
                new(FarWingHand, new(-0.02f, 0.02f)),
                new(FarWingHand, new(0.02f, -0.03f)),
                new(FarWingUpper, new(-0.46f, 0.22f)),
            ], material, layer));
        }
    }

    private static Attachment WingSkin(string name, ImmutableArray<SkinCorner> corners, RenderMaterial2D material, float layer)
    {
        var restWorld = Skeleton.RestWorld.AsSpan();
        var vertices = new Vector2f[corners.Length];
        for (var i = 0; i < corners.Length; i++)
            vertices[i] = Skeleton.Mounts[(int)corners[i].Mount].World(restWorld).TransformPoint(corners[i].Point);
        return Attachment.Skin(name, SimplePolygon2D.Create(vertices), corners, material, layer);
    }

    // --- Breath Projectiles (aimed along +X when Pointed = true) ---

    /// <summary>Fiery crimson-and-gold dragon fireball bolt.</summary>
    public static RenderGraphic FireBreath()
    {
        var flicker = new WaveEffect2D(new(0.02f, 0.022f), new(1.5f, 10f), -16f);
        return RenderGraphic.Group(
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-0.56f, 0.08f), new(-0.26f, 0.22f), new(0.08f, 0.23f), new(0.32f, 0.12f),
                new(0.38f, 0f), new(0.32f, -0.12f), new(0.08f, -0.23f), new(-0.26f, -0.22f),
                new(-0.54f, -0.09f), new(-0.32f, 0f)]),
                Paint("#8a1c22"), 0f, effects: [flicker]),
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-0.44f, 0.04f), new(-0.18f, 0.17f), new(0.10f, 0.18f), new(0.31f, 0.08f),
                new(0.34f, 0f), new(0.31f, -0.08f), new(0.10f, -0.18f), new(-0.18f, -0.17f),
                new(-0.42f, -0.05f), new(-0.24f, 0f)]),
                Paint("#f3471e"), -0.01f, effects: [flicker]),
            Oval("#ffa726", -0.02f, 0.08f, 0f, 0.20f, 0.13f),
            Oval("#fff4b2", -0.03f, 0.14f, 0.01f, 0.11f, 0.07f),
            Oval("#ff8c24", 0f, -0.50f, 0.10f, 0.055f, 0.032f),
            Oval("#ffd54f", 0f, -0.46f, -0.11f, 0.045f, 0.028f));
    }

    /// <summary>White crystalline frost lance / ice breath blast.</summary>
    public static RenderGraphic IceBreath() => RenderGraphic.Group(
        Polygon(Paint("#8cc7eb", 0.02f, "#2b4d6e"), 0f,
            new(-0.52f, 0.06f), new(-0.18f, 0.19f), new(0.06f, 0.15f), new(0.42f, 0f),
            new(0.06f, -0.15f), new(-0.18f, -0.19f), new(-0.52f, -0.06f), new(-0.30f, 0f)),
        Polygon("#e5f4ff", -0.01f,
            new(-0.34f, 0.03f), new(-0.10f, 0.13f), new(0.34f, 0f), new(-0.10f, -0.13f), new(-0.34f, -0.03f)),
        Polygon("#ffffff", -0.02f,
            new(-0.14f, 0.05f), new(0.30f, 0f), new(-0.04f, -0.04f)),
        // Trailing frost crystals
        Polygon("#ffffff", -0.01f,
            new(-0.58f, 0.11f), new(-0.50f, 0.15f), new(-0.44f, 0.11f), new(-0.50f, 0.07f)),
        Polygon("#d7efff", -0.01f,
            new(-0.54f, -0.11f), new(-0.47f, -0.08f), new(-0.42f, -0.11f), new(-0.47f, -0.14f)));

    /// <summary>Ashen-grey jagged bone shard / necrotic breath bolt.</summary>
    public static RenderGraphic BoneBreath() => RenderGraphic.Group(
        // Smoky grey aura
        Polygon(RenderMaterial2D.FromColors(new Color4b(122, 128, 140, 175)), 0.01f,
            new(-0.56f, 0.09f), new(-0.22f, 0.19f), new(0.18f, 0.15f), new(0.38f, 0f),
            new(0.18f, -0.15f), new(-0.22f, -0.19f), new(-0.56f, -0.09f), new(-0.34f, 0f)),
        // Jagged grey-ivory bone lance
        Polygon(Paint("#c5c8cf", 0.022f, "#262830"), 0f,
            new(-0.42f, 0.08f), new(-0.34f, 0.14f), new(-0.22f, 0.07f), new(0.14f, 0.11f),
            new(0.40f, 0f), new(0.14f, -0.11f), new(-0.22f, -0.07f), new(-0.34f, -0.14f),
            new(-0.42f, -0.08f), new(-0.32f, 0f)),
        // Upper bone highlight & fracture line
        Polygon("#e6e8ec", -0.01f,
            new(-0.26f, 0.05f), new(0.12f, 0.08f), new(0.34f, 0f), new(0.06f, 0.01f)),
        Line("#3b3e4a", -0.015f, 0.016f, [new(-0.04f, 0.07f), new(0.02f, -0.01f), new(-0.02f, -0.08f)]),
        // Trailing grey bone splinters
        Polygon("#9aa0ac", 0f, new(-0.58f, 0.09f), new(-0.46f, 0.12f), new(-0.50f, 0.05f)),
        Polygon("#787e8b", 0f, new(-0.54f, -0.10f), new(-0.42f, -0.07f), new(-0.48f, -0.13f)));
}
