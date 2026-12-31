using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Equipment.Clothing;

/// <summary>Hair and beards mount with the face and can be covered by headgear.</summary>
public static class PersonHair
{
    public const string Brown = "#69402a", Russet = "#843f27";

    private static readonly SimplePolygon2D CavemanBeardSmall = SimplePolygon2D.Create([
        new(-0.2993f, -0.1966f), new(-0.247f, -0.2076f), new(-0.285f, -0.3277f), new(-0.19f, -0.295f),
        new(-0.2042f, -0.4152f), new(-0.0998f, -0.3933f), new(-0.0712f, -0.5026f), new(0.0143f, -0.437f),
        new(0.076f, -0.5353f), new(0.1425f, -0.3824f), new(0.228f, -0.4261f), new(0.228f, -0.2731f),
        new(0.323f, -0.3168f), new(0.266f, -0.1857f), new(0.304f, -0.142f), new(0.2565f, -0.0492f),
        new(0.209f, -0.0874f), new(0.19f, -0.1966f), new(-0.076f, -0.1966f), new(-0.0998f, -0.1092f),
        new(-0.171f, -0.0601f), new(-0.2422f, 0.0164f)]);
    private static readonly SimplePolygon2D WildHairLowerSmall = SimplePolygon2D.Create([
        new(-0.2755f, 0.19f), new(-0.3515f, 0.057f), new(-0.2945f, 0.057f), new(-0.3705f, -0.0855f),
        new(-0.2945f, -0.057f), new(-0.304f, -0.2185f), new(-0.1995f, -0.1615f), new(0.2185f, -0.171f),
        new(0.323f, -0.2185f), new(0.2945f, -0.0475f), new(0.361f, -0.095f), new(0.304f, 0.1235f),
        new(0.2185f, 0.2565f)]);
    private static readonly SimplePolygon2D WildHairUpperSmall = SimplePolygon2D.Create([
        new(-0.209f, 0.0268f), new(-0.171f, 0.1288f), new(-0.1045f, 0.2362f), new(-0.0143f, 0.204f),
        new(0.0665f, 0.2576f), new(0.1615f, 0.1932f), new(0.2755f, 0.204f), new(0.2185f, 0.2684f),
        new(0.266f, 0.3221f), new(0.1425f, 0.3328f), new(0.1805f, 0.4079f), new(0.0428f, 0.365f),
        new(0.0333f, 0.4616f), new(-0.057f, 0.365f), new(-0.1425f, 0.4294f), new(-0.1425f, 0.3221f),
        new(-0.2755f, 0.3435f), new(-0.2185f, 0.2469f), new(-0.285f, 0.2576f), new(-0.2565f, 0.1074f)]);
    private static readonly SimplePolygon2D CavemanBeardLarge = SimplePolygon2D.Create([
        new(-0.3307f, -0.1739f), new(-0.273f, -0.1835f), new(-0.315f, -0.2898f), new(-0.21f, -0.2608f),
        new(-0.2258f, -0.3671f), new(-0.1103f, -0.3478f), new(-0.0788f, -0.4444f), new(0.0158f, -0.3864f),
        new(0.084f, -0.4733f), new(0.1575f, -0.3381f), new(0.252f, -0.3767f), new(0.252f, -0.2415f),
        new(0.357f, -0.2801f), new(0.294f, -0.1642f), new(0.336f, -0.1256f), new(0.2835f, -0.0435f),
        new(0.231f, -0.0773f), new(0.21f, -0.1739f), new(-0.084f, -0.1739f), new(-0.1103f, -0.0966f),
        new(-0.189f, -0.0531f), new(-0.2677f, 0.0145f)]);
    private static readonly SimplePolygon2D WildHairLowerLarge = SimplePolygon2D.Create([
        new(-0.3045f, 0.21f), new(-0.3885f, 0.063f), new(-0.3255f, 0.063f), new(-0.4095f, -0.0945f),
        new(-0.3255f, -0.063f), new(-0.336f, -0.2415f), new(-0.2205f, -0.1785f), new(0.2415f, -0.189f),
        new(0.357f, -0.2415f), new(0.3255f, -0.0525f), new(0.399f, -0.105f), new(0.336f, 0.1365f),
        new(0.2415f, 0.2835f)]);
    private static readonly SimplePolygon2D WildHairUpperLarge = SimplePolygon2D.Create([
        new(-0.231f, 0.0297f), new(-0.189f, 0.1424f), new(-0.1155f, 0.261f), new(-0.0158f, 0.2254f),
        new(0.0735f, 0.2848f), new(0.1785f, 0.2136f), new(0.3045f, 0.2254f), new(0.2415f, 0.2966f),
        new(0.294f, 0.3559f), new(0.1575f, 0.3678f), new(0.1995f, 0.4509f), new(0.0473f, 0.4034f),
        new(0.0367f, 0.5102f), new(-0.063f, 0.4034f), new(-0.1575f, 0.4746f), new(-0.1575f, 0.3559f),
        new(-0.3045f, 0.3797f), new(-0.2415f, 0.2729f), new(-0.315f, 0.2848f), new(-0.2835f, 0.1187f)]);
    private static readonly SimplePolygon2D HairShortBackLock = SimplePolygon2D.Create([
        new(-0.25f, 0.18f), new(-0.28f, 0.03f), new(-0.25f, -0.14f), new(-0.19f, -0.17f), new(-0.19f, 0.19f)]);
    private static readonly SimplePolygon2D HairShortTop = SimplePolygon2D.Create([
        new(-0.22f, 0.0217f), new(-0.18f, 0.1044f), new(-0.11f, 0.1914f), new(-0.015f, 0.1653f),
        new(0.07f, 0.2088f), new(0.17f, 0.1566f), new(0.29f, 0.1653f), new(0.23f, 0.2175f),
        new(0.28f, 0.261f), new(0.15f, 0.2697f), new(0.19f, 0.3306f), new(0.045f, 0.2958f),
        new(0.035f, 0.3741f), new(-0.06f, 0.2958f), new(-0.15f, 0.348f), new(-0.15f, 0.261f),
        new(-0.29f, 0.2784f), new(-0.23f, 0.2001f), new(-0.3f, 0.2088f), new(-0.27f, 0.087f)]);
    private static readonly SimplePolygon2D HairShortBackShape = SimplePolygon2D.Create([
        new(-0.28f, -0.06f), new(-0.23f, -0.17f), new(-0.12f, -0.24f), new(0.11f, -0.25f),
        new(0.22f, -0.19f), new(0.28f, -0.08f), new(0.29f, 0.16f), new(0.23f, 0.22f), new(0.28f, 0.26f),
        new(0.15f, 0.27f), new(0.19f, 0.33f), new(0.045f, 0.3f), new(0.035f, 0.37f), new(-0.06f, 0.3f),
        new(-0.15f, 0.35f), new(-0.15f, 0.26f), new(-0.29f, 0.28f), new(-0.23f, 0.2f), new(-0.3f, 0.21f),
        new(-0.27f, 0.1f)]);

    internal static void Register(EquipmentArt resources)
    {
        const string source = nameof(PersonHair);
        resources.RegisterMaterial("hair/chestnut", static () => Paint("#654334", 0.045f), source);
        RenderMaterial2D Chestnut() => resources.Material("hair/chestnut");

        resources.RegisterPart("gear/hair-short", () => new CharacterPart("gear/hair-short", RenderGraphic.Group(
            RenderGraphic.Shape(HairShortBackLock, Chestnut(), -0.095f, name: "hair-short/back"),
            RenderGraphic.Shape(HairShortTop, Chestnut(), -0.15f, name: "hair-short/top"))), source);

        resources.RegisterPart("gear/hair-short-back", () => CharacterPart.FromShape(
            "gear/hair-short-back", HairShortBackShape, Chestnut(), -0.15f), source);
    }

    public static Worn Short(MountId mount, EquipmentArt? art = null)
    {
        art ??= EquipmentArt.Standard;
        return new("hair-short", mount, art.Part("gear/hair-short").Bind(mount),
            Behind: [art.Part("gear/hair-short-back").Bind(mount)]);
    }

    public static Attachment Beard(MountId mount, string color, bool large = false, float layer = 0) =>
        Attachment.Shape("caveman-beard", mount, large ? CavemanBeardLarge : CavemanBeardSmall, Paint(color, 0.045f), layer - 0.16f);

    public static Attachment Wild(MountId mount, string color, bool large = false, float layer = 0) =>
        Attachment.Graphic("wild-hair", mount, RenderGraphic.Group(
            RenderGraphic.Shape(large ? WildHairLowerLarge : WildHairLowerSmall, Paint(color, 0.045f), -0.095f, name: "wild-hair/lower"),
            RenderGraphic.Shape(large ? WildHairUpperLarge : WildHairUpperSmall, Paint(color, 0.045f), -0.15f, name: "wild-hair/upper")), layer);
}
