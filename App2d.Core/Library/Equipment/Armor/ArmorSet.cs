using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library.Equipment.Armor;

/// <summary>One finish for the shared armor shapes. The same parts supply the icons and the worn outfit.</summary>
public sealed partial record ArmorSet(string Id, string Name, string Fill, string Shadow, string Ink)
{
    private sealed record Pattern(string Color, float Pitch, float Radius, float Hole = 0);
    private Pattern? Mark { get; init; }
    public Headgear? Head { get; private init; }
    internal Func<string, float, RenderGraphic>? CustomPart { get; private init; }
    public bool CoversFeet { get; private init; }
    public string MaterialKey { get; private init; } = $"armor/{Id}";
    public RenderMaterial2D Material { get; } = new() { Fill = Fill, Outline = new(Ink, .012f) };

    // Collect the rows after the definitions in all partial files have initialized.
    public static ImmutableArray<ArmorSet> All { get; }
    static ArmorSet() => All = [Leather, StuddedLeather, Ringmail, Chainmail, Platemail, Bone];

    public string PartKey(string part) => $"armor/{Id}-{part}";
    public Attachment Bind(string part, MountId mount, EquipmentArt? art = null) =>
        (art ?? EquipmentArt.Standard).Part(PartKey(part)).Bind(mount, name: $"{Id}-{part}");

    internal RenderGraphic Panel(SimplePolygon2D shape, float layer, ConvexPolygon2D[] shadows, string? name = null)
    {
        var patches = new List<PaintPatch>();
        if (Mark is { } mark)
        {
            // Stagger short rows of studs or hollow links. Clipping and tessellation happen once per part.
            var bounds = shape.GetBoundingRect();
            var pitch = mark.Pitch;
            var rows = Math.Max(1, (int)MathF.Round(bounds.Height / pitch));
            var columns = Math.Max(1, (int)MathF.Round(bounds.Width / pitch));
            for (var row = 0; row < rows; row++)
            {
                var y = bounds.MidY + (row - (rows - 1) * .5f) * pitch;
                var count = row % 2 == 0 || columns == 1 ? columns : columns - 1;
                for (var col = 0; col < count; col++)
                {
                    var center = new Vector2f(bounds.MidX + (col - (count - 1) * .5f) * pitch, y);
                    patches.Add(new(mark.Color, ConvexPolygon2D.CreateRegularHexagon(mark.Radius, center)));
                    if (mark.Hole > 0) patches.Add(new(Shadow, ConvexPolygon2D.CreateRegularHexagon(mark.Hole, center)));
                }
            }
        }
        // Keep the original seams and visor readable over the pattern.
        foreach (var shadow in shadows) patches.Add(new(Shadow, shadow));
        return RenderGraphic.Shape(shape, Material, layer, effects: [new ClippedMarkingsEffect([.. patches])], name: name);
    }
}
