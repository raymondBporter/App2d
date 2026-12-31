using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>Optional collision layers for each shape. An empty mask draws the part without a collider.</summary>
public readonly record struct PersonContacts
{
    public CollisionMask Torso { get; init; }
    public CollisionMask Head { get; init; }
    public CollisionMask LeftHand { get; init; }
    public CollisionMask RightHand { get; init; }
    public CollisionMask LeftFoot { get; init; }
    public CollisionMask RightFoot { get; init; }
}

/// <summary>The bare person. Add the face, hair, clothes and held items to <see cref="Character.Worn"/>.</summary>
public static class PersonBody
{
    private const string InkColor = Paints.Ink;
    private const float LimbWidth = 0.045f;
    private static readonly RenderMaterial2D Ink = new() { Fill = InkColor, StrokeWidth = LimbWidth };

    // The torso's outline in a unit box: wider at the hips than the shoulders, with rounded corners.
    private static readonly Vector2f[] Torso =
    [
        new(0.3619f, 0.4206f), new(0.3575f, 0.4361f), new(0.3492f, 0.451f), new(0.3373f, 0.4647f), new(0.3224f, 0.4767f),
        new(0.3051f, 0.4866f), new(0.2859f, 0.494f), new(0.2657f, 0.4985f), new(0.245f, 0.5f), new(-0.245f, 0.5f),
        new(-0.2657f, 0.4985f), new(-0.2859f, 0.494f), new(-0.3051f, 0.4866f), new(-0.3224f, 0.4767f), new(-0.3373f, 0.4647f),
        new(-0.3492f, 0.451f), new(-0.3575f, 0.4361f), new(-0.3619f, 0.4206f), new(-0.4881f, -0.4206f), new(-0.4876f, -0.4361f),
        new(-0.4814f, -0.451f), new(-0.4697f, -0.4647f), new(-0.4529f, -0.4767f), new(-0.4316f, -0.4866f),
        new(-0.4067f, -0.494f), new(-0.3791f, -0.4985f), new(-0.35f, -0.5f), new(0.35f, -0.5f), new(0.3791f, -0.4985f),
        new(0.4067f, -0.494f), new(0.4316f, -0.4866f), new(0.4529f, -0.4767f), new(0.4697f, -0.4647f), new(0.4814f, -0.451f),
        new(0.4876f, -0.4361f), new(0.4881f, -0.4206f),
    ];

    /// <summary>Maps a point on the unit torso to the fitted body or clothing.</summary>
    public static Vector2f TorsoPoint(Vector2f point, float torso, float width) =>
        point * new Vector2f(.36f * width, .68f * torso) + new Vector2f(0, .32f * torso);

    public static SimplePolygon2D TorsoShape(float torso, float width) =>
        SimplePolygon2D.Create(Torso.Select(corner => TorsoPoint(corner, torso, width)));

    /// <summary>The standard appearance without collision sensors.</summary>
    public static ImmutableArray<Attachment> Standard { get; } = Build();

    public static ImmutableArray<Attachment> Build(float torso = 1, float width = 1, float head = 1,
        string skin = "#fff8e7", PersonContacts contacts = default)
    {
        static RenderMaterial2D Filled(string fill, float outline) => new() { Fill = fill, Outline = new(InkColor, outline) };
        var limbInk = width == 1 ? Ink : new RenderMaterial2D { Fill = InkColor, StrokeWidth = LimbWidth * Math.Clamp(width, .75f, 1.5f) };
        var handScale = Math.Clamp(width, .85f, 1.3f);
        var footScale = Math.Clamp(width, .85f, 1.12f);
        var hand = Ellipse2D.Create(new Vector2f(0.043f, 0.055f) * handScale, new Vector2f(0, -0.014f) * handScale);
        var foot = Ellipse2D.Create(new Vector2f(0.088f, 0.024f) * footScale, new Vector2f(0.044f, 0) * footScale);
        return
        [
            Attachment.Limb("chest-head", [Chest, Head], limbInk),
            Attachment.Limb("left-arm", [LeftShoulder, LeftElbow, LeftHand], limbInk),
            Attachment.Limb("left-leg", [LeftHip, LeftKnee, LeftFoot], limbInk),
            Attachment.Limb("right-arm", [RightShoulder, RightElbow, RightHand], limbInk),
            Attachment.Limb("right-leg", [RightHip, RightKnee, RightFoot], limbInk),
            Attachment.Shape("body", BodyArt, TorsoShape(torso, width), Filled(skin, 0.045f), collision: contacts.Torso),
            Attachment.Shape("head", HeadArt, Ellipse2D.Create(new Vector2f(0.28f, 0.29f) * head),
                Filled(skin, 0.045f), layer: -0.12f, collision: contacts.Head),
            Attachment.Shape("left-hand", LeftHandArt, hand, Filled(skin, 0.012f), layer: -0.004f, collision: contacts.LeftHand),
            Attachment.Shape("right-hand", RightHandArt, hand, Filled(skin, 0.012f), layer: -0.004f, collision: contacts.RightHand),
            Attachment.Shape("left-foot", LeftFootArt, foot, Filled(skin, 0.012f), layer: -0.004f, collision: contacts.LeftFoot),
            Attachment.Shape("right-foot", RightFootArt, foot, Filled(skin, 0.012f), layer: -0.004f, collision: contacts.RightFoot),
        ];
    }
}
