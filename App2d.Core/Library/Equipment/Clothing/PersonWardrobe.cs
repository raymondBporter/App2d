using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Rendering.Paints;

using App2d.Core.Library.Actors.Humanoids;

namespace App2d.Core.Library.Equipment.Clothing;

/// <summary>Clothes and accessories for <see cref="PersonSkeleton"/>. Each piece sits relative to its own mount.</summary>
public static class PersonWardrobe
{
    public const string HideOchre = "#d7a348", HideRusset = "#b97549";

    public static CharacterPart LinenShirt { get; } = Shirt("#d8e9db");
    public static CharacterPart DarkShirt { get; } = Shirt("#3f4756");

    private static readonly SimplePolygon2D BootBody = SimplePolygon2D.Create([
        new(-0.058f, -0.023f), new(0.145f, -0.023f), new(0.153f, -0.006f), new(0.145f, 0.027f), new(0.11f, 0.045f),
        new(0.047f, 0.055f), new(0.043f, 0.165f), new(-0.05f, 0.165f)]);
    private static readonly SimplePolygon2D BootSole = SimplePolygon2D.Create([
        new(-0.06f, -0.024f), new(0.147f, -0.024f), new(0.153f, -0.009f), new(-0.06f, -0.009f)]);
    private static readonly Rectangle2D BootCuff = Rectangle2D.Create(new(-0.052f, 0.135f), new(0.045f, 0.163f));
    private static readonly SimplePolygon2D SandalSole = SimplePolygon2D.Create([
        new(-0.053f, -0.023f), new(0.135f, -0.023f), new(0.15f, -0.012f), new(0.146f, 0.004f), new(-0.05f, 0.004f)]);
    private static readonly SimplePolygon2D SandalBackStrap = SimplePolygon2D.Create([
        new(-0.037f, 0.003f), new(-0.015f, 0.003f), new(0.009f, 0.072f), new(-0.014f, 0.078f)]);
    private static readonly SimplePolygon2D SandalFrontStrap = SimplePolygon2D.Create([
        new(0.054f, 0.003f), new(0.079f, 0.003f), new(0.06f, 0.038f), new(0.037f, 0.033f)]);

    private static readonly SimplePolygon2D HideWrapBodyWide = SimplePolygon2D.Create([
        new(-0.29f, -0.0788f), new(-0.1668f, -0.0525f), new(-0.0798f, -0.1155f),
        new(0.0145f, -0.0683f), new(0.1087f, -0.1207f), new(0.1812f, -0.0525f),
        new(0.2973f, -0.0788f), new(0.261f, 0.084f), new(-0.261f, 0.084f)]);
    private static readonly SimplePolygon2D HideWrapBeltWide = SimplePolygon2D.Create([
        new(-0.2755f, 0.0262f), new(0.2755f, 0.0262f), new(0.2682f, 0.0892f), new(-0.2682f, 0.0892f)]);
    private static readonly ImmutableArray<PaintPatch> HideWrapSpotsWide =
    [
        new("#765033", [
            new(-0.1371f, -0.0158f), new(-0.1428f, -0.0009f), new(-0.1556f, 0.0028f),
            new(-0.1659f, -0.0075f), new(-0.1659f, -0.024f), new(-0.1556f, -0.0343f), new(-0.1428f, -0.0306f)]),
        new("#765033", [
            new(0.1481f, -0.021f), new(0.1415f, -0.0038f), new(0.1266f, 0.0004f),
            new(0.1146f, -0.0115f), new(0.1146f, -0.0305f), new(0.1266f, -0.0424f), new(0.1415f, -0.0382f)]),
    ];
    private static readonly SimplePolygon2D HideWrapBody = SimplePolygon2D.Create([
        new(-0.21f, -0.0712f), new(-0.1207f, -0.0475f), new(-0.0578f, -0.1045f),
        new(0.0105f, -0.0617f), new(0.0788f, -0.1092f), new(0.1313f, -0.0475f),
        new(0.2152f, -0.0712f), new(0.189f, 0.076f), new(-0.189f, 0.076f)]);
    private static readonly SimplePolygon2D HideWrapBelt = SimplePolygon2D.Create([
        new(-0.1995f, 0.0238f), new(0.1995f, 0.0238f), new(0.1943f, 0.0808f), new(-0.1943f, 0.0808f)]);
    private static readonly ImmutableArray<PaintPatch> HideWrapSpots =
    [
        new("#765033", [
            new(-0.095f, -0.0143f), new(-0.1008f, 0.0006f), new(-0.1136f, 0.0043f),
            new(-0.1239f, -0.006f), new(-0.1239f, -0.0225f), new(-0.1136f, -0.0328f), new(-0.1008f, -0.0291f)]),
        new("#765033", [
            new(0.1121f, -0.019f), new(0.1055f, -0.0018f), new(0.0906f, 0.0024f),
            new(0.0786f, -0.0095f), new(0.0786f, -0.0285f), new(0.0906f, -0.0404f), new(0.1055f, -0.0362f)]),
    ];

    internal static void Register(EquipmentArt resources)
    {
        const string source = nameof(PersonWardrobe);
        (string Key, Func<RenderMaterial2D> Create)[] materials =
        [
            ("gear/boot-leather", static () => Paint("#754c38", 0.01f)),
            ("gear/boot-sole", static () => Paint("#3d302b", 0.01f)),
            ("gear/boot-cuff", static () => Paint("#b98a59", 0.01f)),
            ("gear/sandal-sole", static () => Paint("#68432e", 0.008f)),
            ("gear/sandal-strap", static () => Paint("#bc8853", 0.008f)),
        ];
        foreach (var (key, create) in materials) resources.RegisterMaterial(key, create, source);
        RenderMaterial2D Mat(string key) => resources.Material(key);

        resources.RegisterPart("gear/boot", () => new CharacterPart("gear/boot", RenderGraphic.Group(
            RenderGraphic.Shape(BootBody, Mat("gear/boot-leather"), -0.036f, name: "boot/body"),
            RenderGraphic.Shape(BootSole, Mat("gear/boot-sole"), -0.04f, name: "boot/sole"),
            RenderGraphic.Shape(BootCuff, Mat("gear/boot-cuff"), -0.04f, name: "boot/cuff"))), source);

        resources.RegisterPart("gear/sandal", () => new CharacterPart("gear/sandal", RenderGraphic.Group(
            RenderGraphic.Shape(SandalSole, Mat("gear/sandal-sole"), -0.03f, name: "sandal/sole"),
            RenderGraphic.Shape(SandalBackStrap, Mat("gear/sandal-strap"), -0.034f, name: "sandal/back-strap"),
            RenderGraphic.Shape(SandalFrontStrap, Mat("gear/sandal-strap"), -0.034f, name: "sandal/front-strap"))), source);
    }

    public static Attachment Boot(MountId mount, float layer = 0) => EquipmentArt.Standard.Part("gear/boot").Bind(mount, layer);
    public static Attachment Sandal(MountId mount, float layer = 0) => EquipmentArt.Standard.Part("gear/sandal").Bind(mount, layer);

    /// <summary>A fitted shirt sits just above the skin, under the cuirass. Patterns belong to its surface.</summary>
    public static CharacterPart Shirt(string color, float torso = 1, float width = 1, ImmutableArray<RenderEffect2D> effects = default) =>
        // Fill between the body and its outline so we only draw the outline once.
        CharacterPart.FromShape("shirt", PersonBody.TorsoShape(torso, width), Paint(color), -.0002f, effects: effects);

    public static CharacterPart SpottedHide(string color, string skin, float torso = 1, float width = 1)
    {
        Vector2f At(float x, float y) => PersonBody.TorsoPoint(new(x, y), torso, width);
        return Shirt(color, torso, width, [new ClippedMarkingsEffect([
            new(skin, [At(-.35f, .65f), At(.8f, .65f), At(.8f, -.04f)]),
            new("#765033", [At(-0.165f, 0.2f), At(-0.197f, 0.243f), At(-0.2689f, 0.2536f), At(-0.3266f, 0.2239f),
                At(-0.3266f, 0.1761f), At(-0.2689f, 0.1464f), At(-0.197f, 0.157f)]),
            new("#765033", [At(0.28f, -0.07f), At(0.2423f, -0.0192f), At(0.1577f, -0.0066f), At(0.0899f, -0.0418f),
                At(0.0899f, -0.0982f), At(0.1577f, -0.1334f), At(0.2423f, -0.1208f)]),
            new("#765033", [At(-0.16f, -0.3f), At(-0.1864f, -0.2648f), At(-0.2456f, -0.2561f), At(-0.2931f, -0.2805f),
                At(-0.2931f, -0.3195f), At(-0.2456f, -0.3439f), At(-0.1864f, -0.3352f)]),
        ])]);
    }

    public static Attachment HideWrap(MountId mount, string color, bool wide = false, float layer = 0)
    {
        var wrapLayer = layer - (wide ? 0.18f : 0.13f);
        return Attachment.Graphic("hide-wrap", mount, RenderGraphic.Group(
            RenderGraphic.Shape(wide ? HideWrapBodyWide : HideWrapBody, Paint(color, 0.045f), 0f,
                effects: [new ClippedMarkingsEffect(wide ? HideWrapSpotsWide : HideWrapSpots)], name: "hide-wrap/body"),
            RenderGraphic.Shape(wide ? HideWrapBeltWide : HideWrapBelt, Paint("#705039", 0.045f), -0.004f, name: "hide-wrap/belt")), wrapLayer);
    }
}
