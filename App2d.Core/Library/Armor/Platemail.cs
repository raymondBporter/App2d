using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using static App2d.Core.Library.Armor.ArmorParts;

namespace App2d.Core.Library.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet Platemail { get; } = new("plate", "Platemail",
        Fill: "#adb6c2", Shadow: "#566171", Ink: "#343c46")
    {
        Head = new("plate-helmet", "Platemail helmet", true, BucketHelm),
        MaterialKey = PersonPlateArmor.SteelMaterialKey,
        CoversFeet = true,
    };

    private static RenderGraphic BucketHelm(bool behind)
    {
        var shell = SimplePolygon2D.Create([
            new(-.32f, .298f), new(-.293f, .336f), new(.287f, .336f), new(.321f, .303f),
            new(.347f, -.239f), new(.216f, -.312f), new(-.17f, -.315f), new(-.326f, -.243f)]);
        return RenderGraphic.Group(
            Platemail.Panel(shell, -.14f, [
                Shade(new(-.36f, .35f), new(-.175f, .35f), new(-.137f, -.34f), new(-.365f, -.34f)),
                Shade(new(-.35f, -.199f), new(.36f, -.264f), new(.36f, -.35f), new(-.35f, -.35f))]),
            Line("#e3ebef", -.142f, .019f, new(-.272f, .302f), new(.281f, .302f)),
            Line(Platemail.Ink, -.142f, .014f, new(-.32f, .255f), new(.32f, .255f)),
            Oval("#dce3ec", -.143f, -.243f, .182f, .019f, .019f),
            Oval("#dce3ec", -.143f, -.232f, -.126f, .019f, .019f),
            behind ? RenderGraphic.Empty : Patch("#151f2e", -.143f, new(-.132f, .107f), new(.329f, .107f),
                new(.329f, .042f), new(-.133f, .021f), new(-.159f, .063f)));
    }
}

/// <summary>Individual plate parts for characters that use only some of the standard mounts.</summary>
public static class PersonPlateArmor
{
    public const string SteelMaterialKey = "armor/steel";

    public static CharacterPart Part(string key) => EquipmentArt.Standard.Part(key);

    public static Attachment Boot(MountId mount) => ArmorSet.Platemail.Bind("boot", mount);
    public static Attachment Greave(MountId mount) => ArmorSet.Platemail.Bind("greave", mount);
    public static Attachment Cuisse(MountId mount) => ArmorSet.Platemail.Bind("cuisse", mount);
    public static Attachment Fauld(MountId mount) => ArmorSet.Platemail.Bind("fauld", mount);
    public static Attachment Cuirass(MountId mount) => ArmorSet.Platemail.Bind("cuirass", mount);
    public static Attachment Pauldron(MountId mount) => ArmorSet.Platemail.Bind("pauldron", mount);
    public static Attachment Rerebrace(MountId mount) => ArmorSet.Platemail.Bind("rerebrace", mount);
    public static Attachment Vambrace(MountId mount) => ArmorSet.Platemail.Bind("vambrace", mount);
    public static Attachment Gauntlet(MountId mount) => ArmorSet.Platemail.Bind("gauntlet", mount);
    public static Attachment Gorget(MountId mount) => ArmorSet.Platemail.Bind("gorget", mount);
    public static Attachment Helmet(MountId mount) => ArmorSet.Platemail.Bind("helmet", mount);
}
