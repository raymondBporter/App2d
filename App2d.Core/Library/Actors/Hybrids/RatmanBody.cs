using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Hybrids;

/// <summary>The person's hands and weapon mounts stay free. The tail follows the hips.</summary>
public static class RatmanBody
{
    public static ImmutableArray<Attachment> Build(PersonContacts contacts = default)
    {
        var head = Similarity2D.FromScale(.56f).Then(Similarity2D.FromTranslation(new(.06f, .026f)));
        var tail = Similarity2D.FromScale(.73f).Then(Similarity2D.FromTranslation(new(-.08f, .01f)));
        return
        [
            .. PersonBody.Build(skin: QuadrupedBodies.RatFur, contacts: contacts).Where(piece => piece.Mount != HeadArt),
            QuadrupedBodies.RatTail(HipsArt).Transformed(tail),
            Attachment.Shape("ruff", NeckArt, SimplePolygon2D.Create([
                new(-.19f, .29f), new(.15f, .32f), new(.22f, .05f), new(.14f, .09f),
                new(.1f, -.06f), new(.04f, .01f), new(-.03f, -.12f), new(-.1f, .012f),
                new(-.21f, -.05f), new(-.18f, .07f), new(-.3f, .04f)]),
                Paint(QuadrupedBodies.RatShade, .02f, "#271f23"), -.1f),
            .. QuadrupedBodies.RatHead(HeadArt, new(contacts.Head)).Select(piece => piece.Transformed(head)),
        ];
    }
}
