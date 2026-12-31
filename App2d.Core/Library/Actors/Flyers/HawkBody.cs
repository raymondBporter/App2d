using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Flyers.HawkSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Flyers;

public readonly record struct HawkContacts(CollisionMask Body, CollisionMask Head, PartContact Beak);

/// <summary>The hawk's drawn body, as attachments on <see cref="HawkSkeleton"/>.</summary>
public static class HawkBody
{
    /// <summary>Body, head, legs, and two wings whose skin stretches between shoulder, bend and tip.</summary>
    public static ImmutableArray<Attachment> Build(HawkContacts contacts = default) =>
    [
        Attachment.Skin("far-wing", SimplePolygon2D.Create([new(0.1f, 0.12f), new(0.31f, -0.02f), new(0.62f, 0.12f), new(0.79f, 0.35f), new(1.08f, 0.85f), new(0.48f, 0.6f)]),
            [
                new(FarShoulderUpright, new(0f, 0f), -0.12f), new(FarShoulderToFarBend, new(0.2515f, 0.0206f), -0.12f),
                new(FarBendToFarTip, new(0.4969f, -0.0554f), -0.12f), new(FarTipToFarBend, new(-0.35f, 0.46f), -0.12f),
                new(FarTipUpright, new(0f, 0f), -0.12f), new(FarBendUpright, new(0f, 0f), -0.12f)],
            Paint("#633f37", 0.028f, "#302632"), 0.12f,
            [new ClippedMarkingsEffect([new("#432e30", [new(0.15f, 0.15f), new(0.18f, 0.15f), new(0.53f, 0.59f), new(0.48f, 0.6f)])])]),
        Attachment.Limb("far-leg", [FarLeg, FarFoot], Paint("#302632", 0.028f, "#302632", stroke: 0.025f), 0.12f),
        Attachment.Limb("far-toe-0", [FarFoot, FarToe0], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), 0.12f),
        Attachment.Limb("far-toe-1", [FarFoot, FarToe1], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), 0.12f),
        Attachment.Limb("far-toe-2", [FarFoot, FarToe2], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), 0.12f),
        Attachment.Skin("near-wing", SimplePolygon2D.Create([new(-0.1f, 0.12f), new(-0.31f, -0.02f), new(-0.62f, 0.12f), new(-0.79f, 0.35f), new(-1.08f, 0.85f), new(-0.48f, 0.6f)]),
            [
                new(NearShoulderUpright, new(0f, 0f), 0.02f), new(NearShoulderToNearBend, new(-0.2515f, 0.0206f), 0.02f),
                new(NearBendToNearTip, new(-0.4969f, -0.0554f), 0.02f), new(NearTipToNearBend, new(0.35f, 0.46f), 0.02f),
                new(NearTipUpright, new(0f, 0f), 0.02f), new(NearBendUpright, new(0f, 0f), 0.02f)],
            Paint("#af623c", 0.028f, "#302632"), -0.02f,
            [new ClippedMarkingsEffect([new("#432e30", [new(-0.15f, 0.15f), new(-0.18f, 0.15f), new(-0.53f, 0.59f), new(-0.48f, 0.6f)])])]),
        Attachment.Limb("near-leg", [NearLeg, NearFoot], Paint("#302632", 0.028f, "#302632", stroke: 0.025f), -0.02f),
        Attachment.Limb("near-toe-0", [NearFoot, NearToe0], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), -0.02f),
        Attachment.Limb("near-toe-1", [NearFoot, NearToe1], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), -0.02f),
        Attachment.Limb("near-toe-2", [NearFoot, NearToe2], Paint("#302632", 0.028f, "#302632", stroke: 0.021f), -0.02f),
        FlightFeathers(near: true), FlightFeathers(near: false),
        Attachment.Shape("tail", BodyToBodyUp, SimplePolygon2D.Create([
            new(-.55f, -.22f), new(-.53f, -.08f), new(-.47f, -.12f), new(-.49f, .01f), new(-.13f, .055f), new(-.12f, -.1f)]), Paint("#854936", 0.028f, "#302632"), -0.04f),
        Attachment.Shape("body", BodyToBodyUp, Ellipse2D.Create(new(0.225f, 0.19f), new(0f, -0.01f)),
            Paint("#854936", 0.028f, "#302632"), -0.07f, collision: contacts.Body),
        Attachment.Shape("breast", BodyToBodyUp, Ellipse2D.Create(new(.145f, .166f), new(.11f, -.055f)),
            Paint("#eac083"), -.09f),
        Attachment.Shape("head", HeadToHeadUp, Ellipse2D.Create(new(0.165f, 0.145f), new(0.015f, 0.015f)),
            Paint("#fff1cd", 0.028f, "#302632"), -0.16f, collision: contacts.Head),
        Attachment.Shape("beak", HeadToHeadUp, SimplePolygon2D.Create([
            new(.12f, .07f), new(.28f, .036f), new(.355f, -.025f), new(.345f, -.13f), new(.29f, -.065f), new(.12f, -.06f)]), Paint("#edbd71", 0.028f, "#302632"), -0.17f,
            collision: contacts.Beak.Mask, collisionGroup: contacts.Beak.Group),
        Attachment.Shape("lower-beak", JawToJawUp, SimplePolygon2D.Create([
            new(-0.03f, 0.0125f), new(.155f, -.025f), new(-0.03f, -0.0625f)]), Paint("#d99a54", 0.028f, "#302632"), -0.18f,
            collision: contacts.Beak.Mask, collisionGroup: contacts.Beak.Group),
        Attachment.Shape("eye", HeadToHeadUp, Ellipse2D.Create(new(0.024f, 0.0345f), new(0.079f, 0.019f)), Paint("#302632"), -0.19f),
        Attachment.Shape("brow", HeadToHeadUp, SimplePolygon2D.Create([
            new(0.025f, 0.1095f), new(0.125f, 0.0885f), new(0.115f, 0.0745f), new(0.025f, 0.0962f)]), Paint("#302632"), -0.19f),
    ];

    private static Attachment FlightFeathers(bool near)
    {
        var side = near ? -1f : 1f;
        return Attachment.Shape(near ? "near-primaries" : "far-primaries", near ? NearBendToNearTip : FarBendToFarTip,
            SimplePolygon2D.Create([
                new(0, .15f), new(0, .62f), new(side * .05f, .77f), new(side * .14f, .59f),
                new(side * .15f, .72f), new(side * .23f, .5f), new(side * .26f, .61f),
                new(side * .31f, .33f), new(side * .33f, .4f), new(side * .34f, .18f)]),
            Paint("#493538", .021f, "#302632"), -.015f);
    }
}
