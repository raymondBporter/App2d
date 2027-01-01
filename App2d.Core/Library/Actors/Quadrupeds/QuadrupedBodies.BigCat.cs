using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors.Quadrupeds;

public enum BigCatKind { Cougar, Panther, SnowPanther }

public static partial class QuadrupedBodies
{
    public static ImmutableArray<Attachment> BigCat(QuadrupedContacts contacts, BigCatKind kind)
    {
        var (coat, dark, light, eye) = kind switch
        {
            BigCatKind.Cougar => ("#d19a5a", "#794832", "#fff0cc", "#ffcb53"),
            BigCatKind.Panther => ("#28293c", "#131626", "#56566c", "#9deb88"),
            BigCatKind.SnowPanther => ("#f5faff", "#586881", "#cbd9e9", "#65dafa"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        return Scaled(WolfScale,
        [
            .. Legs(coat, dark, LegStyle.LightPaw, contacts),
            Attachment.Graphic("tail", TailToTailUp, Line(coat, .04f, .084f,
                new(0, .08f), new(-.36f, 0), new(-.73f, -.43f), new(-1.07f, -.54f), new(-1.31f, -.44f))),
            Attachment.Graphic("tip", TailToTailUp, Line(dark, .03f, .09f, new(-1.28f, -.46f), new(-1.39f, -.29f))),
            Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(1.03f, .39f)), Paint(coat, .034f), collision: contacts.Torso),
            Attachment.Graphic("belly", BodyArt, Oval(light, -.02f, .03f, -.27f, .63f, .107f)),
            .. kind == BigCatKind.SnowPanther ? SnowMarkings() : Array.Empty<Attachment>(),
            Attachment.Graphic("haunch", BodyArt, Oval(coat, -.14f, -.59f, -.065f, .31f, .42f)),
            Attachment.Shape("shoulder", BodyArt, Ellipse2D.Create(new(.37f, .46f), new(.57f, -.01f)), Paint(coat), -.14f, collision: contacts.Shoulders),
            Attachment.Graphic("far-ear", HeadArt, Oval(Paint(dark, .025f), -.16f, .18f, .29f, .125f, .14f)),
            Attachment.Shape("jaw", JawArt, Ellipse2D.Create(new(.25f, .115f), new(.14f, -.09f)), Paint(light, .022f), -.17f,
                collision: contacts.Jaw.Mask, collisionGroup: contacts.Jaw.Group),
            Attachment.Shape("head", HeadArt, Ellipse2D.Create(new(.394f, .335f)), Paint(coat, .026f), -.18f, collision: contacts.Head.Mask),
            Attachment.Graphic("ear", HeadArt, Oval(Paint(coat, .026f), -.2f, -.212f, .266f, .15f, .15f)),
            Attachment.Graphic("ear-inner", HeadArt, Oval(dark, -.21f, -.186f, .272f, .094f, .09f)),
            Attachment.Graphic("fang", HeadArt, Polygon(Ivory, -.2f, new(.33f, -.11f), new(.42f, -.28f), new(.45f, -.1f))),
            Attachment.Shape("muzzle", HeadArt, Ellipse2D.Create(new(.23f, .127f), new(.31f, -.066f)), Paint(light), -.22f, collision: contacts.Muzzle),
            Attachment.Graphic("nose", HeadArt, Oval("#161521", -.24f, .487f, -.012f, .08f, .054f)),
            Attachment.Graphic("eye", HeadArt, Oval(Paint(eye, .018f), -.24f, .181f, .106f, .087f, .064f)),
            Attachment.Graphic("pupil", HeadArt, Oval(Ink, -.25f, .207f, .105f, .022f, .06f)),
            Attachment.Graphic("brow", HeadArt, Polygon(dark, -.26f, new(-.043f, .24f), new(.32f, .134f), new(.23f, .103f), new(.02f, .176f))),
        ]);
    }

    private static IEnumerable<Attachment> SnowMarkings()
    {
        for (var i = 0; i < 5; i++)
        {
            var x = -.37f + .165f * i;
            yield return Attachment.Graphic($"rosette-{i}", BodyArt,
                Oval(Paint("#d3dfeb", .023f, "#677793"), -.17f, x, .21f - (i % 2) * .145f, .054f, .048f));
        }
        yield return Attachment.Graphic("ring", TailToTailUp, Line("#697991", .02f, .086f,
            new(-.94f, -.5f), new(-1.01f, -.52f)));
    }
}
