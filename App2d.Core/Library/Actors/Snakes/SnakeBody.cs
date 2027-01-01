using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Snakes.SnakeSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Snakes;

public static class SnakeBody
{
    public static ImmutableArray<Attachment> Build(PartContact body, PartContact bite,
        string back = "#418c60", string belly = "#edce79", string mark = "#204f48", string ink = "#142e31") =>
    [
        .. Spine(body, back, belly, mark, ink),
        Attachment.Shape("jaw", Chin, SimplePolygon2D.Create([
            new(-.11f, .04f), new(.61f, .01f), new(.55f, -.105f), new(.22f, -.18f), new(-.1f, -.13f)]),
            Paint(belly, .029f, ink), -.29f, collision: bite.Mask, collisionGroup: bite.Group),
        Attachment.Shape("mouth", Chin, SimplePolygon2D.Create([
            new(-.04f, .025f), new(.57f, .01f), new(.23f, -.09f)]), Paint("#bc5056"), -.3f),
        Attachment.Shape("head", Face, SimplePolygon2D.Create([
            new(-.24f, .02f), new(-.15f, .24f), new(.18f, .31f), new(.43f, .25f), new(.66f, .1f),
            new(.68f, -.026f), new(.58f, -.094f), new(.13f, -.08f), new(-.12f, -.18f)]),
            Paint(back, .034f, ink), -.31f, collision: body.Mask),
        Attachment.Shape("cheek", Face, SimplePolygon2D.Create([
            new(-.19f, .09f), new(.31f, .16f), new(.36f, .05f), new(-.06f, -.095f)]), Paint(mark), -.32f),
        Attachment.Shape("eye", Face, Ellipse2D.Create(new(.112f, .097f), new(.32f, .135f)),
            Paint("#ffbb39", .023f, ink), -.33f),
        Attachment.Shape("pupil", Face, Ellipse2D.Create(new(.023f, .083f), new(.345f, .135f)), Paint(ink), -.34f),
        Attachment.Shape("nostril", Face, Ellipse2D.Create(new(.034f, .024f), new(.59f, .061f)), Paint(ink), -.34f),
        Attachment.Shape("fang", Face, SimplePolygon2D.Create([
            new(.42f, -.078f), new(.56f, -.078f), new(.515f, -.216f), new(.43f, -.31f)]),
            Paint("#fff6dc", .018f, ink), -.35f, collision: bite.Mask, collisionGroup: bite.Group),
    ];

    private static IEnumerable<Attachment> Spine(PartContact body, string back, string belly, string mark, string ink)
    {
        // Overlap the outlines behind the entire belly, then the back scales over it.
        // The aimed mounts point +Y along the spine, so +X is the underside.
        for (var i = 0; i < Segments; i++)
        {
            var mount = (MountId)i;
            var r = Radius(i);
            var shape = Ellipse2D.Create(new(r, r + .105f), new(0, .09f));
            yield return Attachment.Shape($"outline-{i}", mount,
                Ellipse2D.Create(new(r + .018f, r + .123f), new(0, .09f)), Paint(ink), .22f);
            yield return Attachment.Shape($"segment-{i}", mount, shape, Paint(belly), .1f,
                collision: i >= 4 && i % 2 == 0 ? body.Mask : default);
            yield return Attachment.Shape($"scale-{i}", mount,
                Ellipse2D.Create(new(.8f * r, r + .09f), new(-.18f * r, .09f)), Paint(back), -.03f);
            if (i >= 3 && i % 2 != 0)
                yield return Attachment.Shape($"diamond-{i}", mount, SimplePolygon2D.Create([
                    new(-.78f * r, .09f), new(-.24f * r, .232f), new(.26f * r, .09f), new(-.24f * r, -.052f)]),
                    Paint(mark), -.15f);
        }
    }
}
