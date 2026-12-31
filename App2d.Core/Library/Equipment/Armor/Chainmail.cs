using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Equipment.Armor.ArmorParts;

namespace App2d.Core.Library.Equipment.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet Chainmail { get; } = new("chainmail", "Chainmail",
        Fill: "#647487", Shadow: "#3b4859", Ink: "#263141")
    {
        Head = new("chainmail-coif", "Chainmail coif", false, Coif),
        Mark = new("#abbdca", Pitch: .078f, Radius: .031f, Hole: .019f),
    };

    private static RenderGraphic Coif(bool behind)
    {
        Vector2f[] opening = behind ? [] : [
            new(.278f, .117f), new(.206f, .165f), new(.035f, .193f), new(-.099f, .163f),
            new(-.155f, .071f), new(-.146f, -.078f), new(-.074f, -.19f), new(.071f, -.239f),
            new(.202f, -.195f), new(.272f, -.115f)];
        var hood = SimplePolygon2D.Create([
            new(-.359f, -.34f), new(-.313f, -.19f), new(-.334f, .053f), new(-.292f, .2f),
            new(-.185f, .309f), new(-.043f, .351f), new(.09f, .34f), new(.214f, .289f),
            new(.294f, .203f), new(.321f, .104f), .. opening, new(.309f, -.149f),
            new(.256f, -.239f), new(.282f, -.36f), new(.162f, -.41f), new(.061f, -.448f),
            new(-.061f, -.412f), new(-.173f, -.424f), new(-.31f, -.393f)]);
        return RenderGraphic.Group(
            Chainmail.Panel(hood, -.14f, [Shade(new(-.365f, -.45f), new(-.346f, .262f), new(-.259f, .262f), new(-.228f, -.45f))]),
            behind ? RenderGraphic.Empty : Line(Chainmail.Ink, -.143f, .024f, [.. opening]),
            Line(Chainmail.Ink, -.143f, .019f, new(-.303f, -.366f), new(-.178f, -.397f),
                new(-.057f, -.384f), new(.062f, -.42f), new(.256f, -.347f)));
    }
}
