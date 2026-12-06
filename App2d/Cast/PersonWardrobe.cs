using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;
using static App2d.Core.Characters.Attachments.Paints;

namespace App2d.Cast;

/// <summary>What a person wears and holds: each function returns one thing's pieces as attachments on a mount of <see cref="PersonSkeleton"/>, at a layer.</summary>
public static class PersonWardrobe
{
    /// <summary>A flat 2D outline pushed out to a thickness, for 3D-turned weapons.</summary>
    private static IndexedMesh3D Extrude(float thickness, params ReadOnlySpan<Vector2f> outline) =>
        MeshGenerators3D.Extrude(outline, thickness);

    private static SimplePolygon2D Polygon(params ReadOnlySpan<Vector2f> outline) =>
        SimplePolygon2D.Create(outline.ToArray());

    private static readonly SimplePolygon2D BootBody = Polygon(
        new(-0.058f, -0.023f), new(0.145f, -0.023f), new(0.153f, -0.006f), new(0.145f, 0.027f), new(0.11f, 0.045f),
        new(0.047f, 0.055f), new(0.043f, 0.165f), new(-0.05f, 0.165f));
    private static readonly SimplePolygon2D BootSole = Polygon(
        new(-0.06f, -0.024f), new(0.147f, -0.024f), new(0.153f, -0.009f), new(-0.06f, -0.009f));
    private static readonly Rectangle2D BootCuff = Rectangle2D.Create(new(-0.052f, 0.135f), new(0.045f, 0.163f));
    private static readonly SimplePolygon2D CavemanBeardSmall = Polygon(
        new(-0.2993f, -0.1966f), new(-0.247f, -0.2076f), new(-0.285f, -0.3277f), new(-0.19f, -0.295f),
        new(-0.2042f, -0.4152f), new(-0.0998f, -0.3933f), new(-0.0712f, -0.5026f), new(0.0143f, -0.437f),
        new(0.076f, -0.5353f), new(0.1425f, -0.3824f), new(0.228f, -0.4261f), new(0.228f, -0.2731f),
        new(0.323f, -0.3168f), new(0.266f, -0.1857f), new(0.304f, -0.142f), new(0.2565f, -0.0492f),
        new(0.209f, -0.0874f), new(0.19f, -0.1966f), new(-0.076f, -0.1966f), new(-0.0998f, -0.1092f),
        new(-0.171f, -0.0601f), new(-0.2422f, 0.0164f));
    private static readonly SimplePolygon2D WildHairLowerSmall = Polygon(
        new(-0.2755f, 0.19f), new(-0.3515f, 0.057f), new(-0.2945f, 0.057f), new(-0.3705f, -0.0855f),
        new(-0.2945f, -0.057f), new(-0.304f, -0.2185f), new(-0.1995f, -0.1615f), new(0.2185f, -0.171f),
        new(0.323f, -0.2185f), new(0.2945f, -0.0475f), new(0.361f, -0.095f), new(0.304f, 0.1235f),
        new(0.2185f, 0.2565f));
    private static readonly SimplePolygon2D WildHairUpperSmall = Polygon(
        new(-0.209f, 0.0268f), new(-0.171f, 0.1288f), new(-0.1045f, 0.2362f), new(-0.0143f, 0.204f),
        new(0.0665f, 0.2576f), new(0.1615f, 0.1932f), new(0.2755f, 0.204f), new(0.2185f, 0.2684f),
        new(0.266f, 0.3221f), new(0.1425f, 0.3328f), new(0.1805f, 0.4079f), new(0.0428f, 0.365f),
        new(0.0333f, 0.4616f), new(-0.057f, 0.365f), new(-0.1425f, 0.4294f), new(-0.1425f, 0.3221f),
        new(-0.2755f, 0.3435f), new(-0.2185f, 0.2469f), new(-0.285f, 0.2576f), new(-0.2565f, 0.1074f));
    private static readonly SimplePolygon2D HideWrapBodyWide = Polygon(
        new(-0.29f, -0.0788f), new(-0.1668f, -0.0525f), new(-0.0798f, -0.1155f),
        new(0.0145f, -0.0683f), new(0.1087f, -0.1207f), new(0.1812f, -0.0525f),
        new(0.2973f, -0.0788f), new(0.261f, 0.084f), new(-0.261f, 0.084f));
    private static readonly SimplePolygon2D HideWrapBeltWide = Polygon(
        new(-0.2755f, 0.0262f), new(0.2755f, 0.0262f), new(0.2682f, 0.0892f), new(-0.2682f, 0.0892f));
    private static readonly ImmutableArray<PaintPatch> HideWrapSpotsWide =
    [
        new("#765033", [
            new(-0.1371f, -0.0158f), new(-0.1428f, -0.0009f), new(-0.1556f, 0.0028f),
            new(-0.1659f, -0.0075f), new(-0.1659f, -0.024f), new(-0.1556f, -0.0343f), new(-0.1428f, -0.0306f)]),
        new("#765033", [
            new(0.1481f, -0.021f), new(0.1415f, -0.0038f), new(0.1266f, 0.0004f),
            new(0.1146f, -0.0115f), new(0.1146f, -0.0305f), new(0.1266f, -0.0424f), new(0.1415f, -0.0382f)]),
    ];
    private static readonly SimplePolygon2D CavemanBeardLarge = Polygon(
        new(-0.3307f, -0.1739f), new(-0.273f, -0.1835f), new(-0.315f, -0.2898f), new(-0.21f, -0.2608f),
        new(-0.2258f, -0.3671f), new(-0.1103f, -0.3478f), new(-0.0788f, -0.4444f), new(0.0158f, -0.3864f),
        new(0.084f, -0.4733f), new(0.1575f, -0.3381f), new(0.252f, -0.3767f), new(0.252f, -0.2415f),
        new(0.357f, -0.2801f), new(0.294f, -0.1642f), new(0.336f, -0.1256f), new(0.2835f, -0.0435f),
        new(0.231f, -0.0773f), new(0.21f, -0.1739f), new(-0.084f, -0.1739f), new(-0.1103f, -0.0966f),
        new(-0.189f, -0.0531f), new(-0.2677f, 0.0145f));
    private static readonly SimplePolygon2D WildHairLowerLarge = Polygon(
        new(-0.3045f, 0.21f), new(-0.3885f, 0.063f), new(-0.3255f, 0.063f), new(-0.4095f, -0.0945f),
        new(-0.3255f, -0.063f), new(-0.336f, -0.2415f), new(-0.2205f, -0.1785f), new(0.2415f, -0.189f),
        new(0.357f, -0.2415f), new(0.3255f, -0.0525f), new(0.399f, -0.105f), new(0.336f, 0.1365f),
        new(0.2415f, 0.2835f));
    private static readonly SimplePolygon2D WildHairUpperLarge = Polygon(
        new(-0.231f, 0.0297f), new(-0.189f, 0.1424f), new(-0.1155f, 0.261f), new(-0.0158f, 0.2254f),
        new(0.0735f, 0.2848f), new(0.1785f, 0.2136f), new(0.3045f, 0.2254f), new(0.2415f, 0.2966f),
        new(0.294f, 0.3559f), new(0.1575f, 0.3678f), new(0.1995f, 0.4509f), new(0.0473f, 0.4034f),
        new(0.0367f, 0.5102f), new(-0.063f, 0.4034f), new(-0.1575f, 0.4746f), new(-0.1575f, 0.3559f),
        new(-0.3045f, 0.3797f), new(-0.2415f, 0.2729f), new(-0.315f, 0.2848f), new(-0.2835f, 0.1187f));
    private static readonly SimplePolygon2D HideWrapBody = Polygon(
        new(-0.21f, -0.0712f), new(-0.1207f, -0.0475f), new(-0.0578f, -0.1045f),
        new(0.0105f, -0.0617f), new(0.0788f, -0.1092f), new(0.1313f, -0.0475f),
        new(0.2152f, -0.0712f), new(0.189f, 0.076f), new(-0.189f, 0.076f));
    private static readonly SimplePolygon2D HideWrapBelt = Polygon(
        new(-0.1995f, 0.0238f), new(0.1995f, 0.0238f), new(0.1943f, 0.0808f), new(-0.1943f, 0.0808f));
    private static readonly ImmutableArray<PaintPatch> HideWrapSpots =
    [
        new("#765033", [
            new(-0.095f, -0.0143f), new(-0.1008f, 0.0006f), new(-0.1136f, 0.0043f),
            new(-0.1239f, -0.006f), new(-0.1239f, -0.0225f), new(-0.1136f, -0.0328f), new(-0.1008f, -0.0291f)]),
        new("#765033", [
            new(0.1121f, -0.019f), new(0.1055f, -0.0018f), new(0.0906f, 0.0024f),
            new(0.0786f, -0.0095f), new(0.0786f, -0.0285f), new(0.0906f, -0.0404f), new(0.1055f, -0.0362f)]),
    ];
    private static readonly SimplePolygon2D HairShortBackLock = Polygon(
        new(-0.25f, 0.18f), new(-0.28f, 0.03f), new(-0.25f, -0.14f), new(-0.19f, -0.17f), new(-0.19f, 0.19f));
    private static readonly SimplePolygon2D HairShortTop = Polygon(
        new(-0.22f, 0.0217f), new(-0.18f, 0.1044f), new(-0.11f, 0.1914f), new(-0.015f, 0.1653f),
        new(0.07f, 0.2088f), new(0.17f, 0.1566f), new(0.29f, 0.1653f), new(0.23f, 0.2175f),
        new(0.28f, 0.261f), new(0.15f, 0.2697f), new(0.19f, 0.3306f), new(0.045f, 0.2958f),
        new(0.035f, 0.3741f), new(-0.06f, 0.2958f), new(-0.15f, 0.348f), new(-0.15f, 0.261f),
        new(-0.29f, 0.2784f), new(-0.23f, 0.2001f), new(-0.3f, 0.2088f), new(-0.27f, 0.087f));
    private static readonly SimplePolygon2D HairShortBackShape = Polygon(
        new(-0.28f, -0.06f), new(-0.23f, -0.17f), new(-0.12f, -0.24f), new(0.11f, -0.25f),
        new(0.22f, -0.19f), new(0.28f, -0.08f), new(0.29f, 0.16f), new(0.23f, 0.22f), new(0.28f, 0.26f),
        new(0.15f, 0.27f), new(0.19f, 0.33f), new(0.045f, 0.3f), new(0.035f, 0.37f), new(-0.06f, 0.3f),
        new(-0.15f, 0.35f), new(-0.15f, 0.26f), new(-0.29f, 0.28f), new(-0.23f, 0.2f), new(-0.3f, 0.21f),
        new(-0.27f, 0.1f));
    private static readonly IndexedMesh3D HammerMesh1 = Extrude(0.049f,
        new(-0.128f, -0.028f), new(0.728f, -0.028f), new(0.74f, -0.016f), new(0.74f, 0.016f), new(0.728f, 0.028f),
        new(-0.128f, 0.028f), new(-0.14f, 0.016f), new(-0.14f, -0.016f));
    private static readonly IndexedMesh3D HammerMesh2 = Extrude(0.066f,
        new(-0.088f, -0.041f), new(0.158f, -0.041f), new(0.17f, -0.029f), new(0.17f, 0.029f), new(0.158f, 0.041f),
        new(-0.088f, 0.041f), new(-0.1f, 0.029f), new(-0.1f, -0.029f));
    private static readonly IndexedMesh3D HammerMesh3 = Extrude(0.075f,
        new(0.598f, -0.046f), new(0.642f, -0.046f), new(0.65f, -0.038f), new(0.65f, 0.038f), new(0.642f, 0.046f),
        new(0.598f, 0.046f), new(0.59f, 0.038f), new(0.59f, -0.038f));
    private static readonly IndexedMesh3D HammerMesh4 = Extrude(0.235f,
        new(0.69f, -0.165f), new(0.91f, -0.165f), new(0.95f, -0.125f), new(0.95f, 0.125f), new(0.91f, 0.165f),
        new(0.69f, 0.165f), new(0.65f, 0.125f), new(0.65f, -0.125f));
    private static readonly IndexedMesh3D HammerMesh5 = Extrude(0.25f,
        new(0.662f, -0.193f), new(0.938f, -0.193f), new(0.96f, -0.171f), new(0.96f, -0.142f), new(0.938f, -0.12f),
        new(0.662f, -0.12f), new(0.64f, -0.142f), new(0.64f, -0.171f));
    private static readonly IndexedMesh3D HammerMesh6 = Extrude(0.25f,
        new(0.662f, 0.12f), new(0.938f, 0.12f), new(0.96f, 0.142f), new(0.96f, 0.171f), new(0.938f, 0.193f),
        new(0.662f, 0.193f), new(0.64f, 0.171f), new(0.64f, 0.142f));
    private static readonly IndexedMesh3D HammerMesh7 = Extrude(0.247f,
        new(0.768f, -0.115f), new(0.832f, -0.115f), new(0.844f, -0.103f), new(0.844f, 0.103f), new(0.832f, 0.115f),
        new(0.768f, 0.115f), new(0.756f, 0.103f), new(0.756f, -0.103f));
    private static readonly SimplePolygon2D RockThrowerPouch = Polygon(
        new(-0.39f, -0.12f), new(-0.58f, -0.02f), new(-0.56f, 0.25f), new(-0.39f, 0.29f), new(-0.21f, 0.22f),
        new(-0.23f, -0.05f));
    private static readonly SimplePolygon2D RockThrowerStrap = Polygon(
        new(-0.42f, 0.18f), new(0.13f, 0.71f), new(0.17f, 0.67f), new(-0.37f, 0.13f));
    private static readonly SimplePolygon2D SandalSole = Polygon(
        new(-0.053f, -0.023f), new(0.135f, -0.023f), new(0.15f, -0.012f), new(0.146f, 0.004f), new(-0.05f, 0.004f));
    private static readonly SimplePolygon2D SandalBackStrap = Polygon(
        new(-0.037f, 0.003f), new(-0.015f, 0.003f), new(0.009f, 0.072f), new(-0.014f, 0.078f));
    private static readonly SimplePolygon2D SandalFrontStrap = Polygon(
        new(0.054f, 0.003f), new(0.079f, 0.003f), new(0.06f, 0.038f), new(0.037f, 0.033f));
    private static readonly SimplePolygon2D ScavengedShellRim = Polygon(
        new(-0.12f, -0.7f), new(0.22f, -0.65f), new(0.43f, -0.4f), new(0.48f, -0.05f), new(0.38f, 0.37f), new(0.17f, 0.65f),
        new(-0.12f, 0.7f), new(-0.38f, 0.45f), new(-0.46f, 0.08f), new(-0.38f, -0.4f));
    private static readonly SimplePolygon2D ScavengedShellDome = Polygon(
        new(-0.0984f, -0.595f), new(0.1804f, -0.5525f), new(0.3526f, -0.34f), new(0.3936f, -0.0425f),
        new(0.3116f, 0.3145f), new(0.1394f, 0.5525f), new(-0.0984f, 0.595f), new(-0.3116f, 0.3825f),
        new(-0.3772f, 0.068f), new(-0.3116f, -0.34f));
    private static readonly SimplePolygon2D ScavengedShellLowerScute = Polygon(
        new(-0.28f, -0.32f), new(-0.12f, -0.05f), new(0.1f, -0.15f), new(0.16f, -0.46f), new(-0.08f, -0.52f));
    private static readonly SimplePolygon2D ScavengedShellUpperScute = Polygon(
        new(-0.1f, 0.02f), new(-0.18f, 0.32f), new(0.05f, 0.48f), new(0.27f, 0.26f), new(0.12f, -0.08f));
    private static readonly IndexedMesh3D SheathMesh1 = Extrude(0.064f,
        new(0.075f, -0.056f), new(0.68f, -0.043f), new(0.85f, 0f), new(0.68f, 0.043f), new(0.075f, 0.056f));
    private static readonly IndexedMesh3D SheathMesh2 = Extrude(0.078f,
        new(0.078f, -0.065f), new(0.104f, -0.065f), new(0.112f, -0.057f), new(0.112f, 0.057f), new(0.104f, 0.065f),
        new(0.078f, 0.065f), new(0.07f, 0.057f), new(0.07f, -0.057f));
    private static readonly IndexedMesh3D SheathMesh3 = Extrude(0.067f, new(0.71f, -0.036f), new(0.85f, 0f), new(0.71f, 0.036f));
    private static readonly IndexedMesh3D SpearMesh1 = IndexedMesh3D.Create([
        new(-0.5f, -0.024f, -0.0195f), new(1.12f, -0.021f, -0.0195f), new(1.12f, 0.021f, -0.0195f), new(-0.5f, 0.024f, -0.0195f),
        new(-0.5f, -0.024f, 0.0195f), new(1.12f, -0.021f, 0.0195f), new(1.12f, 0.021f, 0.0195f), new(-0.5f, 0.024f, 0.0195f)], [0, 2, 1, 4, 5, 6, 0, 3, 2, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7]);
    private static readonly IndexedMesh3D SpearMesh2 = IndexedMesh3D.Create([
        new(-0.5f, -0.031f, -0.025f), new(-0.41f, -0.031f, -0.025f), new(-0.41f, 0.031f, -0.025f), new(-0.5f, 0.031f, -0.025f),
        new(-0.5f, -0.031f, 0.025f), new(-0.41f, -0.031f, 0.025f), new(-0.41f, 0.031f, 0.025f), new(-0.5f, 0.031f, 0.025f)], [0, 2, 1, 4, 5, 6, 0, 3, 2, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7]);
    private static readonly IndexedMesh3D SpearMesh3 = IndexedMesh3D.Create([
        new(1.035f, -0.039f, -0.032f), new(1.115f, -0.039f, -0.032f), new(1.115f, 0.039f, -0.032f), new(1.035f, 0.039f, -0.032f),
        new(1.035f, -0.039f, 0.032f), new(1.115f, -0.039f, 0.032f), new(1.115f, 0.039f, 0.032f), new(1.035f, 0.039f, 0.032f)], [0, 2, 1, 4, 5, 6, 0, 3, 2, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7]);
    private static readonly IndexedMesh3D SpearMesh4 = IndexedMesh3D.Create([
        new(1.1f, -0.076f, 0f), new(1.1f, 0f, -0.022f), new(1.1f, 0.076f, 0f), new(1.1f, 0f, 0.022f), new(1.17f, -0.0547f, 0f),
        new(1.17f, 0f, -0.022f), new(1.17f, 0.0547f, 0f), new(1.17f, 0f, 0.022f), new(1.38f, 0f, 0f)], [0, 2, 1, 0, 3, 2, 0, 1, 5, 0, 5, 4, 4, 5, 8, 1, 2, 6, 1, 6, 5, 5, 6, 8, 2, 3, 7, 2, 7, 6, 6, 7, 8, 3, 0, 4, 3, 4, 7, 7, 4, 8]);
    private static readonly IndexedMesh3D SwordMesh1 = Extrude(0.06f,
        new(0.045f, -0.11f), new(0.055f, -0.11f), new(0.065f, -0.1f), new(0.065f, 0.1f), new(0.055f, 0.11f),
        new(0.045f, 0.11f), new(0.035f, 0.1f), new(0.035f, -0.1f));
    private static readonly IndexedMesh3D SwordMesh2 = Extrude(0.03f,
        new(0.065f, -0.075f), new(0.88f, -0.075f), new(1.02f, 0.03f), new(0.96f, 0.075f), new(0.065f, 0.075f));
    private static readonly SimplePolygon2D ThrowingRockShape = Polygon(
        new(-0.19f, 0.07f), new(-0.08f, -0.01f), new(0.13f, 0.01f), new(0.22f, 0.15f), new(0.13f, 0.33f),
        new(-0.1f, 0.35f), new(-0.22f, 0.21f));
    private static readonly IndexedMesh3D WoodenClubMesh1 = Extrude(0.09f,
        new(-0.14f, -0.04f), new(0.35f, -0.055f), new(0.68f, -0.16f), new(0.94f, -0.14f), new(1.06f, -0.07f),
        new(1.08f, 0.05f), new(0.99f, 0.13f), new(0.72f, 0.17f), new(0.35f, 0.055f), new(-0.14f, 0.04f));

    /// <summary>A short leather boot. The same boot goes on either foot.</summary>
    public static ImmutableArray<Attachment> Boot(int mount, float layer = 0) =>
    [
        new MountedShape("boot/body", mount, BootBody, Paint("#754c38", 0.01f), layer - 0.036f),
        new MountedShape("boot/sole", mount, BootSole, Paint("#3d302b", 0.01f), layer - 0.04f),
        new MountedShape("boot/cuff", mount, BootCuff, Paint("#b98a59", 0.01f), layer - 0.04f),
    ];

    /// <summary>The colours wild hair and a caveman's beard come in.</summary>
    public const string HairBrown = "#69402a", HairRusset = "#843f27";
    /// <summary>The colours a hide wrap comes in.</summary>
    public const string HideOchre = "#d7a348", HideRusset = "#b97549";

    /// <summary>A caveman's ragged beard, in a hair colour. The large one is a tenth bigger.</summary>
    public static ImmutableArray<Attachment> CavemanBeard(int mount, string color, bool large = false, float layer = 0) =>
    [
        new MountedShape("caveman-beard", mount, large ? CavemanBeardLarge : CavemanBeardSmall, Paint(color, 0.045f), layer - 0.16f),
    ];

    /// <summary>Wild hair in two ragged pieces, one round the head and one on top, in a hair colour. The large one is a tenth bigger.</summary>
    public static ImmutableArray<Attachment> WildHair(int mount, string color, bool large = false, float layer = 0) =>
    [
        new MountedShape("wild-hair/lower", mount, large ? WildHairLowerLarge : WildHairLowerSmall, Paint(color, 0.045f), layer - 0.095f),
        new MountedShape("wild-hair/upper", mount, large ? WildHairUpperLarge : WildHairUpperSmall, Paint(color, 0.045f), layer - 0.15f),
    ];

    /// <summary>A ragged hide wrapped round the body, in a hide colour, with a darker belt and two spots. The wide one fits a broad build.</summary>
    public static ImmutableArray<Attachment> HideWrap(int mount, string color, bool wide = false, float layer = 0)
    {
        var wrapLayer = layer - (wide ? 0.18f : 0.13f);
        return
        [
            new MountedShape("hide-wrap/body", mount, wide ? HideWrapBodyWide : HideWrapBody, Paint(color, 0.045f), wrapLayer)
            {
                Patches = wide ? HideWrapSpotsWide : HideWrapSpots,
            },
            new MountedShape("hide-wrap/belt", mount, wide ? HideWrapBeltWide : HideWrapBelt, Paint("#705039", 0.045f), wrapLayer - 0.004f),
        ];
    }

    /// <summary>A copper greave for the left shin; flip it for the right.</summary>
    public static ImmutableArray<Attachment> CopperGreaves(int mount, float layer = 0) =>
    [
        new MountedShape("copper-greaves/piece", mount, SimplePolygon2D.Create([new(0.0081f, 0.0725f), new(-0.0179f, 0.0482f), new(-0.0208f, 0.4086f), new(0.0052f, 0.4115f), new(0.0289f, 0.2781f)]), Paint("#856d43"), layer),
    ];

    /// <summary>Russet leather gloves.</summary>
    public static ImmutableArray<Attachment> GloveLeather(int mount, float layer = 0) =>
    [
        new MountedShape("glove-leather/palm", mount, Ellipse2D.Create(new(0.053f, 0.068f), new(0f, -0.018f)), Paint("#b7593f", 0.01f, "#402d32"), layer - 0.016f),
        new MountedShape("glove-leather/cuff", mount, Rectangle2D.FromSize(0.114f, 0.032f, new(0f, 0.034f)), Paint("#e6b87a", 0.008f, "#402d32"), layer - 0.018f),
        new MountedShape("glove-leather/stitch", mount, Rectangle2D.FromSize(0.058f, 0.009f, new(0f, -0.012f)), Paint("#e6b87a"), layer - 0.02f),
    ];

    /// <summary>Blue steel gauntlets.</summary>
    public static ImmutableArray<Attachment> GloveSteel(int mount, float layer = 0) =>
    [
        new MountedShape("glove-steel/palm", mount, Ellipse2D.Create(new(0.058f, 0.071f), new(0f, -0.018f)), Paint("#679fb8", 0.011f, "#24384c"), layer - 0.016f),
        new MountedShape("glove-steel/cuff", mount, Rectangle2D.FromSize(0.124f, 0.055f, new(0f, 0.045f)), Paint("#365b79", 0.009f, "#24384c"), layer - 0.018f),
        new MountedShape("glove-steel/plate", mount, Rectangle2D.FromSize(0.073f, 0.018f, new(0f, -0.014f)), Paint("#c6e4e9", 0.004f, "#365b79"), layer - 0.02f),
    ];

    /// <summary>Short tousled hair.</summary>
    public static ImmutableArray<Attachment> HairShort(int mount, float layer = 0) =>
    [
        new MountedShape("hair-short/back", mount, HairShortBackLock, Paint("#654334", 0.045f), layer - 0.095f),
        new MountedShape("hair-short/top", mount, HairShortTop, Paint("#654334", 0.045f), layer - 0.15f),
    ];

    /// <summary>Short tousled hair / back.</summary>
    public static ImmutableArray<Attachment> HairShortBack(int mount, float layer = 0) =>
    [
        new MountedShape("hair-short-back", mount, HairShortBackShape, Paint("#654334", 0.045f), layer - 0.15f),
    ];

    /// <summary>Hammer.</summary>
    public static ImmutableArray<Attachment> Hammer(int mount, float layer = 0) =>
    [
        new MountedSolid("hammer/mesh-1", mount, HammerMesh1, Paint("#866344", 0.016f), layer),
        new MountedSolid("hammer/mesh-2", mount, HammerMesh2, Paint("#714b3e", 0.016f), layer),
        new MountedSolid("hammer/mesh-3", mount, HammerMesh3, Paint("#c5a26b", 0.016f), layer),
        new MountedSolid("hammer/mesh-4", mount, HammerMesh4, Paint("#798c96", 0.016f), layer),
        new MountedSolid("hammer/mesh-5", mount, HammerMesh5, Paint("#dce5e7", 0.016f), layer),
        new MountedSolid("hammer/mesh-6", mount, HammerMesh6, Paint("#dce5e7", 0.016f), layer),
        new MountedSolid("hammer/mesh-7", mount, HammerMesh7, Paint("#465963", 0.016f), layer),
    ];
    public static readonly Vector2f HammerTip = new(0.8f, 0f);

    public static ImmutableArray<Attachment> Falchion(int mount) =>
    [
        new MountedSolid("falchion/grip", mount, Extrude(.04f, new(-.13f, -.03f), new(.1f, -.03f), new(.1f, .03f), new(-.13f, .03f)), Paint("#855535", .012f)),
        new MountedPath("falchion/guard", mount, [new(.08f, -.13f), new(.12f, .12f)], Paint("#dba356", .012f, stroke: .045f)),
        new MountedSolid("falchion/blade", mount, Extrude(.035f, new(.12f, -.04f), new(.61f, -.09f), new(.78f, -.06f),
            new(.85f, .09f), new(.67f, .04f), new(.14f, .04f)), Paint("#c4dcde", .016f))
    ];

    public static ImmutableArray<Attachment> ShortSpear(int mount) =>
    [
        new MountedPath("short-spear/shaft", mount, [new(-.43f, 0), new(.65f, 0)], Paint("#a67e52", .012f, stroke: .05f)),
        new MountedSolid("short-spear/head", mount, Extrude(.035f, new(.56f, 0), new(.63f, -.09f), new(.85f, 0),
            new(.63f, .09f)), Paint("#c08357", .014f))
    ];

    public static ImmutableArray<Attachment> Axe(int mount) =>
    [
        new MountedPath("axe/haft", mount, [new(-.22f, -.02f), new(.88f, 0)], Paint("#9c6f49", .015f, stroke: .065f)),
        new MountedSolid("axe/head", mount, Extrude(.05f, new(.72f, .1f), new(.71f, -.09f), new(.58f, -.18f),
            new(.55f, -.29f), new(.82f, -.24f), new(.96f, -.11f), new(.91f, .1f)), Paint("#9cadaf", .018f))
    ];

    public static readonly Vector2f ArrowRest = new(.02f, .045f);

    public static ImmutableArray<Attachment> Bow(int mount) => Bow(mount, 0, false);

    public static Worn WearBow(int mount, float scale = 1)
    {
        var states = ImmutableDictionary<string, AttachmentState>.Empty
            .Add("rest", new(Bow(mount, 0, false, scale)))
            .Add("nocked", new(Bow(mount, 0, true, scale)))
            .Add("half", new(Bow(mount, .5f, true, scale)))
            .Add("full", new(Bow(mount, 1, true, scale)));
        return new("bow", mount, states["rest"].Pieces, ArrowRest * scale)
        {
            Animation = new("rest", states, [])
        };
    }

    public static ImmutableArray<Attachment> Bow(int mount, float draw, bool nocked, float scale = 1)
    {
        Vector2f upper = new(-.17f, .62f), lower = new(-.17f, -.62f);
        var nock = new Vector2f(-.17f - .42f * draw, ArrowRest.Y);
        ImmutableArray<Attachment> bow =
        [
            new MountedPath("bow/string", mount, [upper, nock, lower], Paint("#ece3cd", .008f, stroke: .014f)),
            new MountedPath("bow/limbs", mount, [lower, new(-.04f, -.46f), new(.035f, -.21f), default,
                new(.035f, .21f), new(-.04f, .46f), upper], Paint("#c18b53", .014f, stroke: .055f)),
            new MountedPath("bow/grip", mount, [new(0, -.1f), new(0, .1f)], Paint("#634539", .016f, stroke: .075f))
        ];
        if (nocked)
        {
            bow = bow.Add(new MountedPath("bow/nocked-arrow", mount, [nock, nock + new Vector2f(.8f, 0)],
                Paint("#dbc69d", .018f, stroke: .026f)));
        }

        return scale == 1 ? bow : [.. bow.Cast<MountedPath>().Select(path => path with { Points = [.. path.Points.Select(p => p * scale)] })];
    }

    /// <summary>Hide stone bag with teal sling.</summary>
    public static ImmutableArray<Attachment> RockThrowerBag(int mount, float layer = 0) =>
    [
        new MountedShape("rock-thrower-bag/pouch", mount, RockThrowerPouch, Paint("#987347", 0.025f, "#30373a"), layer + 0.12f),
        new MountedShape("rock-thrower-bag/strap", mount, RockThrowerStrap, Paint("#538e89", 0.025f, "#30373a"), layer + 0.116f),
    ];

    /// <summary>A leather sandal. The same sandal goes on either foot.</summary>
    public static ImmutableArray<Attachment> Sandal(int mount, float layer = 0) =>
    [
        new MountedShape("sandal/sole", mount, SandalSole, Paint("#68432e", 0.008f), layer - 0.03f),
        new MountedShape("sandal/back-strap", mount, SandalBackStrap, Paint("#bc8853", 0.008f), layer - 0.034f),
        new MountedShape("sandal/front-strap", mount, SandalFrontStrap, Paint("#bc8853", 0.008f), layer - 0.034f),
    ];

    /// <summary>Scavenged shell shield.</summary>
    public static ImmutableArray<Attachment> ScavengedShell(int mount, float layer = 0) =>
    [
        new MountedShape("scavenged-shell/rim", mount, ScavengedShellRim, Paint("#4b6653", 0.03f, "#303b32"), layer),
        new MountedShape("scavenged-shell/dome", mount, ScavengedShellDome, Paint("#91a276", 0.03f, "#303b32"), layer - 0.004f),
        new MountedShape("scavenged-shell/lower-scute", mount, ScavengedShellLowerScute, Paint("#738e65", 0.03f, "#303b32"), layer - 0.008f),
        new MountedShape("scavenged-shell/upper-scute", mount, ScavengedShellUpperScute, Paint("#738e65", 0.03f, "#303b32"), layer - 0.008f),
    ];

    /// <summary>Sheath.</summary>
    public static ImmutableArray<Attachment> Sheath(int mount, float layer = 0) =>
    [
        new MountedSolid("sheath/mesh-1", mount, SheathMesh1, Paint("#344b53", 0.012f), layer),
        new MountedSolid("sheath/mesh-2", mount, SheathMesh2, Paint("#c5a26b", 0.012f), layer),
        new MountedSolid("sheath/mesh-3", mount, SheathMesh3, Paint("#c5a26b", 0.012f), layer),
    ];
    public static readonly Vector2f SheathTip = new(0.85f, 0f);

    /// <summary>Spear.</summary>
    public static ImmutableArray<Attachment> Spear(int mount, float layer = 0) =>
    [
        new MountedSolid("spear/mesh-1", mount, SpearMesh1, Paint("#876646", 0.013f), layer),
        new MountedSolid("spear/mesh-2", mount, SpearMesh2, Paint("#465963", 0.013f), layer),
        new MountedSolid("spear/mesh-3", mount, SpearMesh3, Paint("#c5a26b", 0.013f), layer),
        new MountedSolid("spear/mesh-4", mount, SpearMesh4, Paint("#dce5e7", 0.013f), layer),
    ];
    public static readonly Vector2f SpearTip = new(1.38f, 0f);
    public static readonly Vector2f SpearSecondGrip = new(-0.3f, 0f);

    /// <summary>Sword.</summary>
    public static ImmutableArray<Attachment> Sword(int mount, float layer = 0) =>
    [
        new MountedSolid("sword/mesh-1", mount, SwordMesh1, Paint("#465963", 0.02f), layer),
        new MountedSolid("sword/mesh-2", mount, SwordMesh2, Paint("#dce5e7", 0.02f), layer),
        new MountedPath("sword/shape-1", mount, [new(-0.055f, 0f), new(0.025f, 0f)], Paint("#714b3e", 0.02f, stroke: 0.006f), layer),
    ];
    public static readonly Vector2f SwordTip = new(1.02f, 0.03f);

    /// <summary>Throwing rock.</summary>
    public static ImmutableArray<Attachment> ThrowingRock(int mount, float layer = 0) =>
    [
        new MountedShape("throwing-rock", mount, ThrowingRockShape, Paint("#858b86", 0.025f, "#30373a"), layer - 0.31f),
    ];
    public static readonly Vector2f ThrowingRockTip = new(0f, 0.17f);
    public static readonly Vector2f ThrowingRockMuzzle = new(0f, 0.17f);

    /// <summary>Heavy wooden club.</summary>
    public static ImmutableArray<Attachment> WoodenClub(int mount, float layer = 0) =>
    [
        new MountedSolid("wooden-club/mesh-1", mount, WoodenClubMesh1, Paint("#895a32", 0.025f, "#392b23"), layer),
    ];
    public static readonly Vector2f WoodenClubTip = new(0.98f, 0f);

}
