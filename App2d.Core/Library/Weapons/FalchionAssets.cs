using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;

namespace App2d.Core.Library.Weapons;

/// <summary>Falchion part in grip-local coordinates, shared by hands, equipment slots and the inventory icon.</summary>
public static class FalchionAssets
{
    public const string Key = "weapons/falchion";
    private const string Grip = "falchion/grip";
    private const string Guard = "falchion/guard";
    private const string Blade = "falchion/blade";
    private static readonly Rectangle2D GripShape = Rectangle2D.Create(new(-.13f, -.03f), new(.1f, .03f));

    internal static void Register(EquipmentArt resources)
    {
        const string source = nameof(FalchionAssets);
        resources.RegisterMaterial(Grip, static () => Paints.Paint("#855535", .012f), source);
        resources.RegisterMaterial(Guard, static () => Paints.Paint("#dba356", .012f, stroke: .045f), source);
        if (!resources.HasMaterial(Blade))
            resources.RegisterMaterial(Blade, static () => Paints.Paint("#c4dcde", .016f, "#222b32"), source);
        resources.RegisterPart(Key, () => new CharacterPart(
            Key,
            RenderGraphic.Group(
                RenderGraphic.Extrude(GripShape, resources.Material(Grip), .04f, name: Grip),
                RenderGraphic.Path([new(.08f, -.13f), new(.12f, .12f)], resources.Material(Guard), name: Guard),
                RenderGraphic.Extrude(WeaponShapes.FalchionBlade, resources.Material(Blade), .035f, name: Blade)))
        {
            Guard = new(.10f, 0f),
            Tip = new(.85f, .09f)
        }, source);
    }

    public static Attachment Bind(MountId mount, EquipmentArt? art = null) =>
        (art ?? EquipmentArt.Standard).Part(Key).Bind(mount);
}
