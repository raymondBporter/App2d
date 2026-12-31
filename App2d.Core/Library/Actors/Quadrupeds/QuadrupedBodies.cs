using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Quadrupeds;

/// <summary>Each build uses the contacts for the parts it has. Empty masks leave the art visible without sensors.</summary>
public readonly record struct QuadrupedContacts
{
    public CollisionMask Torso { get; init; }
    public CollisionMask Shoulders { get; init; }
    public CollisionMask Legs { get; init; }
    public CollisionMask HindFeet { get; init; }
    public PartContact FrontFeet { get; init; }
    public PartContact Head { get; init; }
    public PartContact Horns { get; init; }
    public PartContact Jaw { get; init; }
    public CollisionMask Muzzle { get; init; }
}

/// <summary>The drawn bodies of the four-legged animals, as attachments on the builds of <see cref="QuadrupedSkeleton"/>.</summary>
public static partial class QuadrupedBodies
{
    private const string NearSide = "#b67f61", FarSide = "#775348", Outline = "#2c2020", Hair = "#422a28";
    private const string Chestnut = "#98502f", Umber = "#633727", Ivory = "#ffebc3";

    public static ImmutableArray<Attachment> Horse(QuadrupedContacts contacts = default) =>
    [
        .. Legs(NearSide, FarSide, LegStyle.Hoof, contacts),
        Attachment.Shape("tail", TailToTailUp, SimplePolygon2D.Create([
            new(.1f, .2f), new(-.14f, .24f), new(-.34f, .04f), new(-.42f, -.4f), new(-.34f, -.86f),
            new(-.2f, -.6f), new(-.16f, -.3f), new(-.02f, -.04f)]), Paint(Hair, .04f, Outline), .02f),
        Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(.96f, .41f), new(-.05f, .04f)),
            Paint(NearSide, .04f, Outline), collision: contacts.Torso),
        Attachment.Shape("flank", BodyArt, Ellipse2D.Create(new(.32f, .32f), new(-.63f, .02f)),
            Paint(NearSide), -.13f),
        Attachment.Shape("shine", BodyArt, Ellipse2D.Create(new(.18f, .045f), new(-.58f, .28f)),
            Paint("#d49d76"), -.14f),
        Attachment.Shape("shoulder", BodyArt, Ellipse2D.Create(new(.22f, .245f), new(.41f, -.05f)),
            Paint(NearSide), -.13f, collision: contacts.Shoulders),
        Attachment.Shape("neck", HeadToHeadUp, SimplePolygon2D.Create([
            new(-0.5f, 0.22f), new(-0.3f, -0.3f), new(0.1f, -0.12f), new(0.44f, 0.5f), new(0.14f, 0.8f)]),
            Paint(NearSide, 0.045f, Outline), 0.01f), // Just behind the body, which hides where the neck joins it.
        Attachment.Shape("mane", HeadToHeadUp, SimplePolygon2D.Create([
            new(-0.56f, 0.2f), new(-0.4f, 0.14f), new(-0.2f, 0.34f), new(-0.02f, 0.5f), new(0.12f, 0.62f), new(0.26f, 0.86f),
            new(0.12f, 0.92f), new(-0.2f, 0.66f), new(-0.42f, 0.42f)]),
            Paint(Hair, 0.045f, Outline), -0.22f),
        Attachment.Shape("far-ear", HeadToHeadUp, SimplePolygon2D.Create([new(0.2f, 0.84f), new(0.32f, 0.86f), new(0.3f, 1.04f)]),
            Paint(FarSide, 0.045f, Outline), -0.23f),
        Attachment.Shape("head", HeadToHeadUp, SimplePolygon2D.Create([
            new(0.1f, 0.62f), new(0.3f, 0.46f), new(0.6f, 0.2f), new(0.76f, 0.16f), new(0.86f, 0.26f), new(0.82f, 0.4f),
            new(0.56f, 0.7f), new(0.38f, 0.88f), new(0.2f, 0.9f), new(0.08f, 0.78f)]),
            Paint(NearSide, 0.045f, Outline), -0.24f, collision: contacts.Head.Mask, collisionGroup: contacts.Head.Group),
        Attachment.Shape("near-ear", HeadToHeadUp, SimplePolygon2D.Create([new(0.1f, 0.82f), new(0.24f, 0.86f), new(0.16f, 1.08f)]),
            Paint(NearSide, 0.045f, Outline), -0.25f),
        Attachment.Shape("forelock", HeadToHeadUp, SimplePolygon2D.Create([
            new(0.2f, 0.9f), new(0.34f, 0.74f), new(0.46f, 0.74f), new(0.4f, 0.9f), new(0.28f, 0.96f)]),
            Paint(Hair, 0.045f, Outline), -0.26f),
        Attachment.Shape("eye", HeadToHeadUp, Ellipse2D.Create(new(0.035f, 0.045f), new(0.42f, 0.64f)), Paint(Outline), -0.31f),
        Attachment.Shape("nostril", HeadToHeadUp, Ellipse2D.Create(new(0.022f, 0.03f), new(0.78f, 0.3f)), Paint(Outline), -0.31f),
        Attachment.Shape("mouth", HeadToHeadUp, SimplePolygon2D.Create([
            new(0.6f, 0.26f), new(0.74f, 0.2f), new(0.745f, 0.215f), new(0.61f, 0.28f)]), Paint(Outline), -0.31f),
    ];

    public static ImmutableArray<Attachment> Bull(QuadrupedContacts contacts = default) => Scaled(BullScale,
    [
        .. Legs(Chestnut, Umber, LegStyle.Hoof, contacts),
        Attachment.Shape("tail", TailToTailUp, SimplePolygon2D.Create([
            new(.02f, .19f), new(-.23f, .13f), new(-.32f, -.05f), new(-.31f, -.48f), new(-.26f, -.5f),
            new(-.23f, -.09f), new(-.14f, .02f), new(.04f, .07f)]), Paint(Umber, .03f, Outline), .02f),
        Attachment.Shape("tassel", TailToTailUp, SimplePolygon2D.Create([
            new(-.28f, -.36f), new(-.4f, -.53f), new(-.42f, -.73f), new(-.26f, -.65f), new(-.21f, -.52f)]),
            Paint(Hair, .03f, Outline), .01f),
        Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(1f, .48f), new(-.04f, .05f)),
            Paint(Chestnut, .04f, Outline), collision: contacts.Torso),
        Attachment.Shape("shoulder", BodyArt, Ellipse2D.Create(new(.48f, .56f), new(.46f, .11f)),
            Paint(Umber, .04f, Outline), -.14f, collision: contacts.Shoulders),
        Attachment.Shape("brisket", BodyArt, SimplePolygon2D.Create([
            new(.38f, .58f), new(.62f, .6f), new(.94f, .39f), new(1.02f, -.26f), new(.82f, -.53f),
            new(.73f, -.4f), new(.64f, -.49f), new(.53f, -.26f)]), Paint(Umber), -.15f),
        .. BullHead(contacts.Head, contacts.Horns, contacts.Muzzle),
    ]);

    internal static ImmutableArray<Attachment> BullHead(PartContact head, PartContact horns, CollisionMask muzzle = default) =>
    [
        Attachment.Shape("far-horn", HeadToHeadUp, SimplePolygon2D.Create([
            new(.12f, .14f), new(.43f, .24f), new(.6f, .44f), new(.58f, .54f), new(.49f, .43f), new(.15f, .33f)]),
            Paint(Ivory, .032f, Outline), -.19f, collision: horns.Mask, collisionGroup: horns.Group),
        Attachment.Shape("head", HeadToHeadUp, SimplePolygon2D.Create([
            new(-.25f, .21f), new(-.21f, -.15f), new(.03f, -.34f), new(.4f, -.32f), new(.5f, -.12f),
            new(.34f, .27f), new(.17f, .37f), new(-.09f, .36f)]),
            Paint(Chestnut, .04f, Outline), -.21f, collision: head.Mask, collisionGroup: head.Group),
        Attachment.Shape("ear", HeadToHeadUp, SimplePolygon2D.Create([
            new(-.07f, .13f), new(-.36f, .18f), new(-.29f, .03f), new(-.1f, -.02f)]), Paint(Umber, .03f, Outline), -.22f),
        Attachment.Shape("muzzle", HeadToHeadUp, Ellipse2D.Create(new(.24f, .155f), new(.34f, -.22f)),
            Paint("#d39270", .032f, Outline), -.23f, collision: muzzle),
        Attachment.Shape("nostril", HeadToHeadUp, Ellipse2D.Create(new(.045f, .033f), new(.38f, -.19f)), Paint(Outline), -.24f),
        Attachment.Shape("eye", HeadToHeadUp, Ellipse2D.Create(new(.068f, .06f), new(.223f, .05f)), Paint(Ivory), -.25f),
        Attachment.Shape("pupil", HeadToHeadUp, Ellipse2D.Create(new(.03f, .046f), new(.248f, .048f)), Paint(Outline), -.26f),
        Attachment.Shape("brow", HeadToHeadUp, SimplePolygon2D.Create([
            new(.08f, .19f), new(.32f, .09f), new(.31f, .04f), new(.11f, .1f)]), Paint(Outline), -.27f),
        Attachment.Shape("near-horn", HeadToHeadUp, SimplePolygon2D.Create([
            new(-.12f, .14f), new(.04f, .13f), new(.13f, .26f), new(.04f, .39f),
            new(.015f, .55f), new(.07f, .69f), new(-.095f, .58f), new(-.19f, .38f)]),
            Paint(Ivory, .035f, Outline), -.28f, collision: horns.Mask, collisionGroup: horns.Group),
    ];

    /// <summary>A different coat keeps the same paw mounts, shapes and movement.</summary>
    public static ImmutableArray<Attachment> Bear(QuadrupedContacts contacts = default, string fur = "#744832",
        string shadow = "#472f29", string ruff = "#95603d", string muzzle = "#d09868") => Scaled(BearScale,
    [
        .. Legs(fur, shadow, LegStyle.HeavyPaw, contacts),
        Attachment.Shape("tail", TailToTailUp, Ellipse2D.Create(new(.16f, .14f), new(-.2f, .07f)), Paint(shadow, .04f, Outline), .02f),
        Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(1.03f, .53f), new(-.075f, .01f)),
            Paint(fur, .04f, Outline), collision: contacts.Torso),
        Attachment.Shape("hump", BodyArt, Ellipse2D.Create(new(.55f, .58f), new(.36f, .16f)),
            Paint(fur, .04f, Outline), .01f, collision: contacts.Shoulders),
        Attachment.Shape("ruff", BodyArt, SimplePolygon2D.Create([
            new(.13f, .47f), new(.23f, .63f), new(.52f, .67f), new(.87f, .36f), new(.99f, -.23f),
            new(.83f, -.44f), new(.79f, -.34f), new(.61f, -.52f), new(.48f, -.24f), new(.44f, .15f)]),
            Paint(ruff), -.14f),
        Attachment.Shape("far-ear", HeadToHeadUp, Circle2D.Create(.136f, new(.17f, .365f)), Paint(shadow, .03f, Outline), -.19f),
        Attachment.Shape("head", HeadToHeadUp, Ellipse2D.Create(new(.395f, .347f), new(.016f, .06f)),
            Paint(fur, .04f, Outline), -.21f, collision: contacts.Head.Mask, collisionGroup: contacts.Head.Group),
        Attachment.Shape("near-ear", HeadToHeadUp, Circle2D.Create(.15f, new(-.22f, .335f)), Paint(fur, .034f, Outline), -.22f),
        Attachment.Shape("ear-inner", HeadToHeadUp, Circle2D.Create(.082f, new(-.21f, .335f)), Paint(shadow), -.23f),
        Attachment.Shape("muzzle", HeadToHeadUp, Ellipse2D.Create(new(.25f, .16f), new(.33f, -.094f)),
            Paint(muzzle, .028f, Outline), -.24f, collision: contacts.Muzzle),
        Attachment.Shape("nose", HeadToHeadUp, Ellipse2D.Create(new(.102f, .074f), new(.51f, -.025f)), Paint(Outline), -.25f),
        Attachment.Shape("mouth", HeadToHeadUp, SimplePolygon2D.Create([
            new(.26f, -.11f), new(.46f, -.155f), new(.51f, -.08f), new(.46f, -.12f)]), Paint(shadow), -.26f),
        Attachment.Shape("eye", HeadToHeadUp, Circle2D.Create(.05f, new(.188f, .128f)), Paint(Outline), -.25f),
        Attachment.Shape("glint", HeadToHeadUp, Circle2D.Create(.018f, new(.205f, .146f)), Paint(Ivory), -.26f),
        Attachment.Shape("brow", HeadToHeadUp, SimplePolygon2D.Create([
            new(.02f, .255f), new(.29f, .183f), new(.27f, .145f), new(.055f, .185f)]), Paint(shadow), -.27f),
    ]);

    private static ImmutableArray<Attachment> Scaled(float scale, Attachment[] pieces) =>
        [.. pieces.Select(piece => piece.Transformed(Similarity2D.FromScale(scale)))];

    private enum LegStyle { Hoof, HeavyPaw, LightPaw }

    private static Attachment[] Legs(string near, string far, LegStyle style, QuadrupedContacts contacts) =>
    [
        .. Leg("far-hind", FarHindRootToFarHindJoint, far, style, contacts, front: false),
        .. Leg("far-front", FarFrontRootToFarFrontJoint, far, style, contacts, front: true),
        .. Leg("near-hind", NearHindRootToNearHindJoint, near, style, contacts, front: false),
        // Keep the striking paw in front of the muzzle all the way through a swipe.
        .. Leg("near-front", NearFrontRootToNearFrontJoint, near, style, contacts, front: true)
            .Select(piece => style == LegStyle.HeavyPaw ? piece.WithLayerOffset(-.19f) : piece),
    ];

    private static IEnumerable<Attachment> Leg(string name, MountId upper, string color, LegStyle style, QuadrupedContacts contacts, bool front)
    {
        var (lower, foot) = (upper + 1, upper + 2);
        var contact = front ? contacts.FrontFeet : new PartContact(contacts.HindFeet);
        var coat = Paint(color, style == LegStyle.HeavyPaw ? .04f : .03f, Outline);
        var width = style switch { LegStyle.Hoof => .087f, LegStyle.HeavyPaw => .158f, _ => front ? .089f : .123f };
        yield return Attachment.Shape($"{name}-upper", upper, Ellipse2D.Create(new(width, .272f), new(0, .17f)),
            coat, collision: contacts.Legs);

        if (style == LegStyle.Hoof)
        {
            // Taper from the knee or hock into a dark fetlock.
            var length = front ? .38f : .33f;
            yield return Attachment.Shape($"{name}-lower", lower, SimplePolygon2D.Create([
                new(-.068f, -.035f), new(.068f, -.035f), new(.047f, length), new(-.047f, length)]),
                coat, -.005f, collision: contacts.Legs);
            yield return Attachment.Shape($"{name}-hoof", foot, SimplePolygon2D.Create([
                new(-.087f, -.093f), new(.13f, -.093f), new(.067f, .04f), new(-.063f, .052f)]),
                Paint(Hair, .03f, Outline), -.015f, collision: contact.Mask, collisionGroup: contact.Group);
            yield break;
        }

        var heavy = style == LegStyle.HeavyPaw;
        yield return Attachment.Shape($"{name}-lower", lower, Ellipse2D.Create(new(heavy ? .136f : .067f, .27f), new(0, .19f)),
            coat, -.005f, collision: contacts.Legs);
        var paw = heavy ? Ellipse2D.Create(new(.196f, .103f), new(.04f, .01f)) : Ellipse2D.Create(new(.136f, .093f), new(.04f, 0));
        yield return Attachment.Shape($"{name}-paw", foot, paw,
            coat, -.015f, collision: contact.Mask, collisionGroup: contact.Group);
        if (!heavy) yield break;
        for (var i = 0; i < 3; i++)
        {
            var x = .055f + .066f * i;
            yield return Attachment.Shape($"{name}-claw-{i}", foot, SimplePolygon2D.Create([
                new(x, -.022f), new(x + .043f, -.016f), new(x + .064f, -.095f)]), Paint(Ivory, .01f, Outline), -.03f);
        }
    }
}
