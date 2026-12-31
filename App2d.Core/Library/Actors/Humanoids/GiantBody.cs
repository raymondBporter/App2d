using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>The giants use person clips. Both Jotun heads ride the animated neck, each with its own hurt shape.</summary>
public static class GiantBody
{
    public const float Legs = 1.4f;
    private const float Torso = 1.5f;
    private static float Width(bool jotun) => jotun ? 2.7f : 1.9f;

    public static Skeleton2D Skeleton(bool jotun) => PersonSkeleton.Build(Legs, Torso, 1.6f, Width(jotun));

    public static ImmutableArray<Attachment> Build(bool jotun, PersonContacts contacts = default)
    {
        var skin = jotun ? "#e9a57d" : "#97a5aa";
        var flesh = Paint(skin, .045f);
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        foreach (var piece in PersonBody.Build(Torso, Width(jotun), skin: skin, contacts: contacts))
        {
            if (piece.Name is "head" or "chest-head") continue;
            if (piece.Name == "body")
            {
                if (!jotun) pieces.Add(piece);
                continue;
            }
            pieces.Add(piece.Mount == MountId.None ? piece : piece.Transformed(Similarity2D.FromScale(1.42f)));
        }

        if (jotun)
        {
            pieces.Add(Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(.57f, .61f), new(.035f, .48f)),
                flesh, collision: contacts.Torso));
            pieces.Add(Attachment.Shape("navel", BodyArt, Ellipse2D.Create(new(.033f, .024f), new(.29f, .34f)),
                Paint("#aa644d"), -.01f));
            var back = HeadAt("back", new(-.36f, .51f), 1.2f, .13f, "confused");
            var front = HeadAt("front", new(.36f, .41f), 1.22f, -.1f, "surprised");
            pieces.Add(PersonHair.Wild(NeckArt, PersonHair.Brown).Transformed(back));
            pieces.Add(PersonHair.Beard(NeckArt, PersonHair.Russet).Transformed(front));
        }
        else
        {
            var frame = HeadAt("troll", new(.05f, .49f), 1.47f, 0, "grumpy");
            pieces.Add(Attachment.Shape("ear", NeckArt, SimplePolygon2D.Create([
                new(-.19f, .08f), new(-.47f, .18f), new(-.35f, -.045f), new(-.19f, -.09f)]), flesh, -.1f).Transformed(frame));
            pieces.Add(Attachment.Shape("crest", NeckArt, SimplePolygon2D.Create([
                new(-.22f, .2f), new(-.31f, .35f), new(-.15f, .29f), new(-.17f, .41f),
                new(-.03f, .32f), new(.06f, .4f), new(.11f, .24f)]), Paint("#596575", .025f), -.1f).Transformed(frame));
            foreach (var x in new[] { -.07f, .19f })
            {
                pieces.Add(Attachment.Shape(x < 0 ? "left-tusk" : "right-tusk", NeckArt, SimplePolygon2D.Create([
                    new(x - .032f, -.16f), new(x + .032f, -.16f), new(x + .022f, -.034f)]),
                    Paint("#fff2c8", .014f), -.16f).Transformed(frame));
            }
        }
        return pieces.ToImmutable();

        Similarity2D HeadAt(string name, Vector2f center, float scale, float tilt, string expression)
        {
            var frame = Similarity2D.FromAxis(center, Vector2f.FromAngle(tilt), scale: scale);
            pieces.Add(Attachment.Shape(name + "-neck", NeckArt, Capsule2.Create(default, center, .135f), flesh, .02f));
            pieces.Add(Attachment.Shape(name + "-head", NeckArt, Ellipse2D.Create(new(.28f, .29f)), flesh,
                -.12f, collision: contacts.Head).Transformed(frame));
            pieces.Add(Attachment.Graphic(name + "-face", NeckArt, PersonFace.Graphic(defaultExpression: expression),
                stateSlot: PersonFace.Slot).Transformed(frame));
            return frame;
        }
    }
}
