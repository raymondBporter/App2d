using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using static App2d.Core.Rendering.Paints;

namespace App2d.Cast;

/// <summary>Art, colliders and grip-local points for weapons, shields and their carriers. <see cref="WeaponCatalog"/> defines how they are used.</summary>
public static class WeaponParts
{
    public static readonly Vector2f HammerTip = new(0.8f, 0f);
    public static readonly Vector2f ArrowRest = new(.02f, .045f);
    public static readonly Vector2f CrossbowTip = new(0.8f, 0.085f);
    public static readonly Vector2f CrossbowLaunch = new(0.725f, 0.085f);
    public static readonly Vector2f HeavyCrossbowTip = new(1.1165f, 0.1131f);
    public static readonly Vector2f HeavyCrossbowLaunch = new(1.015f, 0.1131f);
    public static readonly Vector2f SheathTip = new(1.07f, 0.03f);
    public static readonly Vector2f SpearTip = new(1.38f, 0f);
    public static readonly Vector2f SwordTip = new(1.02f, 0.03f);
    public static readonly Vector2f SwordGuard = new(0.07f, 0f);
    public static readonly Vector2f ThrowingRockTip = new(0f, 0.17f);
    public static readonly Vector2f WoodenClubTip = new(0.98f, 0f);

    private static readonly SimplePolygon2D HammerShape1 = SimplePolygon2D.Create([
        new(-0.128f, -0.028f), new(0.728f, -0.028f), new(0.74f, -0.016f), new(0.74f, 0.016f), new(0.728f, 0.028f),
        new(-0.128f, 0.028f), new(-0.14f, 0.016f), new(-0.14f, -0.016f)]);
    private static readonly SimplePolygon2D HammerShape2 = SimplePolygon2D.Create([
        new(-0.088f, -0.041f), new(0.158f, -0.041f), new(0.17f, -0.029f), new(0.17f, 0.029f), new(0.158f, 0.041f),
        new(-0.088f, 0.041f), new(-0.1f, 0.029f), new(-0.1f, -0.029f)]);
    private static readonly SimplePolygon2D HammerShape3 = SimplePolygon2D.Create([
        new(0.598f, -0.046f), new(0.642f, -0.046f), new(0.65f, -0.038f), new(0.65f, 0.038f), new(0.642f, 0.046f),
        new(0.598f, 0.046f), new(0.59f, 0.038f), new(0.59f, -0.038f)]);
    private static readonly SimplePolygon2D HammerShape4 = SimplePolygon2D.Create([
        new(0.69f, -0.165f), new(0.91f, -0.165f), new(0.95f, -0.125f), new(0.95f, 0.125f), new(0.91f, 0.165f),
        new(0.69f, 0.165f), new(0.65f, 0.125f), new(0.65f, -0.125f)]);
    private static readonly SimplePolygon2D HammerShape5 = SimplePolygon2D.Create([
        new(0.662f, -0.193f), new(0.938f, -0.193f), new(0.96f, -0.171f), new(0.96f, -0.142f), new(0.938f, -0.12f),
        new(0.662f, -0.12f), new(0.64f, -0.142f), new(0.64f, -0.171f)]);
    private static readonly SimplePolygon2D HammerShape6 = SimplePolygon2D.Create([
        new(0.662f, 0.12f), new(0.938f, 0.12f), new(0.96f, 0.142f), new(0.96f, 0.171f), new(0.938f, 0.193f),
        new(0.662f, 0.193f), new(0.64f, 0.171f), new(0.64f, 0.142f)]);
    private static readonly SimplePolygon2D HammerShape7 = SimplePolygon2D.Create([
        new(0.768f, -0.115f), new(0.832f, -0.115f), new(0.844f, -0.103f), new(0.844f, 0.103f), new(0.832f, 0.115f),
        new(0.768f, 0.115f), new(0.756f, 0.103f), new(0.756f, -0.103f)]);

    private static readonly SimplePolygon2D RockThrowerPouch = SimplePolygon2D.Create([
        new(-0.39f, -0.12f), new(-0.58f, -0.02f), new(-0.56f, 0.25f), new(-0.39f, 0.29f), new(-0.21f, 0.22f),
        new(-0.23f, -0.05f)]);
    private static readonly SimplePolygon2D RockThrowerStrap = SimplePolygon2D.Create([
        new(-0.42f, 0.18f), new(0.13f, 0.71f), new(0.17f, 0.67f), new(-0.37f, 0.13f)]);

    private static readonly Vector2f[] ScavengedShellOutline =
    [
        new(-0.10f, -0.62f), new(0.19f, -0.58f), new(0.37f, -0.35f), new(0.41f, -0.04f), new(0.33f, 0.33f),
        new(0.15f, 0.58f), new(-0.10f, 0.62f), new(-0.33f, 0.40f), new(-0.39f, 0.07f), new(-0.33f, -0.35f),
    ];
    private static readonly SimplePolygon2D ScavengedShellGuardSilhouette = SimplePolygon2D.Create([
        new(-0.08f, -0.61f), new(0.11f, -0.58f), new(0.23f, -0.32f), new(0.25f, 0.01f), new(0.22f, 0.33f),
        new(0.10f, 0.58f), new(-0.08f, 0.61f), new(-0.16f, 0.39f), new(-0.18f, 0.06f), new(-0.16f, -0.34f)]);
    private static readonly IndexedMesh3D ScavengedShellBackSolid = MeshGenerators3D.Extrude(
        [.. ScavengedShellOutline.Select(p => new Vector3f(p.X * 0.80f, p.Y * 0.80f, 0.041f))], 0.020f);
    private static readonly IndexedMesh3D ScavengedShellRimSolid = MeshGenerators3D.Extrude(
        [.. ScavengedShellOutline.Select(p => new Vector3f(p.X, p.Y, -0.012f))], 0.084f);
    private static readonly IndexedMesh3D ScavengedShellDomeSolid = BuildScavengedShellDome();
    private static readonly IndexedMesh3D ScavengedShellLowerScuteSolid = ExtrudeTiltedScute(
        [new(-0.08f, -0.45f), new(0.09f, -0.44f), new(0.16f, -0.30f), new(0.08f, -0.18f), new(-0.07f, -0.18f), new(-0.14f, -0.31f)],
        z0: -0.195f, slopeX: -0.04f, slopeY: -0.22f, thickness: 0.056f);
    private static readonly IndexedMesh3D ScavengedShellMidScuteSolid = ExtrudeTiltedScute(
        [new(-0.08f, -0.13f), new(0.10f, -0.13f), new(0.18f, 0.01f), new(0.10f, 0.14f), new(-0.08f, 0.14f), new(-0.15f, 0.01f)],
        z0: -0.194f, slopeX: -0.04f, slopeY: 0f, thickness: 0.060f);
    private static readonly IndexedMesh3D ScavengedShellUpperScuteSolid = ExtrudeTiltedScute(
        [new(-0.07f, 0.18f), new(0.08f, 0.18f), new(0.16f, 0.31f), new(0.09f, 0.45f), new(-0.08f, 0.45f), new(-0.14f, 0.31f)],
        z0: -0.195f, slopeX: -0.04f, slopeY: 0.22f, thickness: 0.056f);

    private static IndexedMesh3D ExtrudeTiltedScute(ReadOnlySpan<Vector2f> xy, float z0, float slopeX, float slopeY, float thickness)
    {
        var ring = new Vector3f[xy.Length];
        for (var i = 0; i < xy.Length; i++)
        {
            ring[i] = new(xy[i].X, xy[i].Y, z0 + slopeX * xy[i].X + slopeY * xy[i].Y);
        }
        return MeshGenerators3D.Extrude(ring, thickness);
    }

    private static IndexedMesh3D BuildScavengedShellDome()
    {
        var n = ScavengedShellOutline.Length;
        var vertices = new Vector3f[n * 2 + 1];
        for (var i = 0; i < n; i++)
        {
            var p = ScavengedShellOutline[i];
            vertices[i] = new(p.X * 0.86f, p.Y * 0.86f, -0.055f);
            vertices[n + i] = new(p.X * 0.54f + 0.015f, p.Y * 0.54f, -0.152f);
        }
        var apex = n * 2;
        vertices[apex] = new(0.02f, 0.01f, -0.205f);

        var indices = new List<int>((n * 3 + (n - 2)) * 3);
        for (var i = 0; i < n; i++)
        {
            var j = (i + 1) % n;
            indices.AddRange([j, i, n + j, i, n + i, n + j, n + j, n + i, apex]);
        }
        for (var i = 1; i < n - 1; i++)
        {
            indices.AddRange([0, i, i + 1]);
        }
        return IndexedMesh3D.Create(vertices, indices);
    }

    private static readonly SimplePolygon2D SheathShape1 = SimplePolygon2D.Create([
        new(0.075f, -0.095f), new(0.9f, -0.095f), new(1.07f, 0.03f), new(0.97f, 0.095f), new(0.075f, 0.095f)]);
    private static readonly SimplePolygon2D SheathShape2 = SimplePolygon2D.Create([
        new(0.078f, -0.105f), new(0.104f, -0.105f), new(0.112f, -0.097f), new(0.112f, 0.097f), new(0.104f, 0.105f),
        new(0.078f, 0.105f), new(0.07f, 0.097f), new(0.07f, -0.097f)]);
    private static readonly SimplePolygon2D SheathShape3 = SimplePolygon2D.Create([new(0.93f, -0.073f), new(1.07f, 0.03f), new(0.97f, 0.095f)]);

    private static readonly Vector2f QuiverFoot = new(-.2f, .12f), QuiverAlong = Vector2f.Normalize(new(-.24f, .6f));
    private static readonly Vector2f BoltQuiverFoot = new(-.22f, .06f), BoltQuiverAlong = Vector2f.Normalize(new(-.28f, .52f));
    private static readonly Vector2f SpearQuiverFoot = new(-.16f, -.04f), SpearQuiverAlong = Vector2f.Normalize(new(-.34f, .6f));

    private static Vector2f Slung(Vector2f foot, Vector2f along, float x, float y = 0) => foot + along * x + new Vector2f(along.Y, -along.X) * y;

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

    private static readonly SimplePolygon2D SwordGuardShape = SimplePolygon2D.Create([
        new(0.045f, -0.11f), new(0.055f, -0.11f), new(0.065f, -0.1f), new(0.065f, 0.1f), new(0.055f, 0.11f),
        new(0.045f, 0.11f), new(0.035f, 0.1f), new(0.035f, -0.1f)]);
    private static readonly SimplePolygon2D SwordBladeShape = SimplePolygon2D.Create([
        new(0.065f, -0.075f), new(0.88f, -0.075f), new(1.02f, 0.03f), new(0.96f, 0.075f), new(0.065f, 0.075f)]);
    private static readonly SimplePolygon2D ShortSpearHeadShape = SimplePolygon2D.Create([
        new(.56f, 0), new(.63f, -.09f), new(.85f, 0), new(.63f, .09f)]);
    private static readonly SimplePolygon2D AxeHeadShape = SimplePolygon2D.Create([
        new(.72f, .1f), new(.71f, -.09f), new(.58f, -.18f), new(.55f, -.29f), new(.82f, -.24f), new(.96f, -.11f), new(.91f, .1f)]);
    private static readonly SimplePolygon2D ThrowingRockShape = SimplePolygon2D.Create([
        new(-0.19f, 0.07f), new(-0.08f, -0.01f), new(0.13f, 0.01f), new(0.22f, 0.15f), new(0.13f, 0.33f),
        new(-0.1f, 0.35f), new(-0.22f, 0.21f)]);
    private static readonly SimplePolygon2D WoodenClubShape = SimplePolygon2D.Create([
        new(-0.14f, -0.04f), new(0.35f, -0.055f), new(0.68f, -0.16f), new(0.94f, -0.14f), new(1.06f, -0.07f),
        new(1.08f, 0.05f), new(0.99f, 0.13f), new(0.72f, 0.17f), new(0.35f, 0.055f), new(-0.14f, 0.04f)]);

    private static readonly SimplePolygon2D CrossbowStockShape = SimplePolygon2D.Create([
        new(-0.3f, -0.06875f), new(-0.275f, -0.1f), new(-0.1f, -0.06875f), new(-0.05f, -0.1125f),
        new(-0.0125f, -0.11875f), new(0.025f, -0.05f), new(0.15f, -0.0375f), new(0.45f, -0.03125f),
        new(0.6625f, -0.0125f), new(0.675f, 0.05625f), new(0.1f, 0.06f), new(-0.075f, 0.03125f), new(-0.3f, 0.00625f)]);
    private static readonly SimplePolygon2D CrossbowGripShape = SimplePolygon2D.Create([
        new(-0.05625f, -0.0525f), new(-0.04375f, -0.115f), new(0.00625f, -0.12f), new(0.0275f, -0.0525f)]);
    private static readonly SimplePolygon2D CrossbowRailShape = SimplePolygon2D.Create([
        new(0.05f, 0.0525f), new(0.68125f, 0.05f), new(0.68125f, 0.08f), new(0.05f, 0.0825f)]);
    private static readonly SimplePolygon2D CrossbowNutShape = SimplePolygon2D.Create([
        new(0.0625f, 0.0475f), new(0.13125f, 0.0475f), new(0.13125f, 0.09f), new(0.0625f, 0.09f)]);
    private static readonly SimplePolygon2D CrossbowNoseShape = SimplePolygon2D.Create([
        new(0.6f, -0.0225f), new(0.68125f, -0.015f), new(0.68125f, 0.07f), new(0.6f, 0.07f)]);
    private static readonly SimplePolygon2D CrossbowBoltHeadShape = SimplePolygon2D.Create([
        new(0.2f, -0.0425f), new(0.3625f, 0f), new(0.2f, 0.0425f), new(0.225f, 0f)]);
    private static readonly SimplePolygon2D CrossbowBoltFletchUpper = SimplePolygon2D.Create([
        new(-0.3625f, 0.06f), new(-0.325f, 0.015f), new(-0.1875f, 0.015f), new(-0.2375f, 0.06f)]);
    private static readonly SimplePolygon2D CrossbowBoltFletchLower = SimplePolygon2D.Create([
        new(-0.3625f, -0.06f), new(-0.2375f, -0.06f), new(-0.1875f, -0.015f), new(-0.325f, -0.015f)]);

    private static readonly SimplePolygon2D HeavyCrossbowStockShape = SimplePolygon2D.Create([
        new(-0.4205f, -0.0986f), new(-0.377f, -0.15225f), new(-0.145f, -0.1044f), new(-0.0725f, -0.1711f),
        new(-0.00725f, -0.1769f), new(0.0435f, -0.0754f), new(0.203f, -0.06525f), new(0.638f, -0.0551f),
        new(0.928f, -0.0261f), new(0.9425f, 0.0841f), new(0.1595f, 0.0899f), new(-0.087f, 0.0551f),
        new(-0.319f, 0.0319f), new(-0.4205f, 0.0145f)]);
    private static readonly SimplePolygon2D HeavyCrossbowGripShape = SimplePolygon2D.Create([
        new(-0.0754f, -0.0725f), new(-0.0609f, -0.1682f), new(0.0029f, -0.174f), new(0.0406f, -0.0725f)]);
    private static readonly SimplePolygon2D HeavyCrossbowRailShape = SimplePolygon2D.Create([
        new(0.0725f, 0.0783f), new(0.94975f, 0.0754f), new(0.94975f, 0.116f), new(0.0725f, 0.1189f)]);
    private static readonly SimplePolygon2D HeavyCrossbowNutShape = SimplePolygon2D.Create([
        new(0.07975f, 0.0667f), new(0.18125f, 0.0667f), new(0.18125f, 0.1276f), new(0.07975f, 0.1276f)]);
    private static readonly SimplePolygon2D HeavyCrossbowMidBandShape = SimplePolygon2D.Create([
        new(0.493f, -0.0667f), new(0.5655f, -0.0667f), new(0.5655f, 0.0986f), new(0.493f, 0.0986f)]);
    private static readonly SimplePolygon2D HeavyCrossbowNoseShape = SimplePolygon2D.Create([
        new(0.8265f, -0.0406f), new(0.94975f, -0.029f), new(0.94975f, 0.1015f), new(0.8265f, 0.1015f)]);
    private static readonly Circle2D HeavyCrossbowWinchWheel = Circle2D.Create(0.0986f, new(0.12325f, 0.02175f));
    private static readonly Circle2D HeavyCrossbowWinchHub = Circle2D.Create(0.0406f, new(0.12325f, 0.02175f));
    private static readonly SimplePolygon2D HeavyCrossbowBoltHeadShape = SimplePolygon2D.Create([
        new(0.2635f, -0.0806f), new(0.527f, 0f), new(0.2635f, 0.0806f), new(0.31775f, 0f)]);
    private static readonly SimplePolygon2D HeavyCrossbowBoltCollarShape = SimplePolygon2D.Create([
        new(0.22475f, -0.0341f), new(0.28675f, -0.0341f), new(0.28675f, 0.0341f), new(0.22475f, 0.0341f)]);
    private static readonly SimplePolygon2D HeavyCrossbowBoltFletchUpper = SimplePolygon2D.Create([
        new(-0.527f, 0.0899f), new(-0.465f, 0.02325f), new(-0.279f, 0.02325f), new(-0.341f, 0.0899f)]);
    private static readonly SimplePolygon2D HeavyCrossbowBoltFletchLower = SimplePolygon2D.Create([
        new(-0.527f, -0.0899f), new(-0.341f, -0.0899f), new(-0.279f, -0.02325f), new(-0.465f, -0.02325f)]);

    internal static void Register(GameResources resources)
    {
        const string source = nameof(WeaponParts);
        (string Key, Func<RenderMaterial2D> Create)[] materials =
        [
            ("props/hide-pouch", static () => Paint("#987347", 0.025f, "#30373a")),
            ("props/teal-strap", static () => Paint("#538e89", 0.025f, "#30373a")),
            ("shields/shell-rim", static () => Paint("#4b6653", 0.03f, "#303b32")),
            ("shields/shell-dome", static () => Paint("#91a276", 0.03f, "#303b32")),
            ("shields/shell-scute", static () => Paint("#738e65", 0.03f, "#303b32")),
            ("props/quiver-leather", static () => Paint("#7b5537", 0.02f, "#30373a")),
            ("props/quiver-rim", static () => Paint("#c5a26b", 0.02f, "#30373a")),
            ("props/arrow-shaft", static () => Paint("#dbc69d", 0.012f, stroke: 0.022f)),
            ("props/arrow-fletch", static () => Paint("#b9503f", 0.012f, stroke: 0.05f)),
            ("props/sheath-body", static () => Paint("#344b53", 0.012f)),
            ("props/sheath-brass", static () => Paint("#c5a26b", 0.012f)),
            ("weapons/sword-guard", static () => Paint("#465963", 0.02f)),
            ("weapons/sword-blade", static () => Paint("#dce5e7", 0.02f)),
            ("weapons/sword-grip", static () => Paint("#714b3e", 0.02f, stroke: 0.006f)),
            ("weapons/hammer-haft", static () => Paint("#866344", 0.016f)),
            ("weapons/hammer-grip", static () => Paint("#714b3e", 0.016f)),
            ("weapons/hammer-collar", static () => Paint("#c5a26b", 0.016f)),
            ("weapons/hammer-block", static () => Paint("#798c96", 0.016f)),
            ("weapons/hammer-face", static () => Paint("#dce5e7", 0.016f)),
            ("weapons/hammer-band", static () => Paint("#465963", 0.016f)),
            ("weapons/short-spear-shaft", static () => Paint("#a67e52", .012f, stroke: .05f)),
            ("weapons/short-spear-head", static () => Paint("#c08357", .014f)),
            ("weapons/axe-haft", static () => Paint("#9c6f49", .015f, stroke: .065f)),
            ("weapons/axe-head", static () => Paint("#9cadaf", .018f)),
            ("weapons/spear-shaft", static () => Paint("#876646", 0.013f)),
            ("weapons/spear-butt", static () => Paint("#465963", 0.013f)),
            ("weapons/spear-collar", static () => Paint("#c5a26b", 0.013f)),
            ("weapons/spear-point", static () => Paint("#dce5e7", 0.013f)),
            ("weapons/flint-rock", static () => Paint("#858b86", 0.025f, "#30373a")),
            ("weapons/oak-club", static () => Paint("#895a32", 0.025f, "#392b23")),
            ("weapons/crossbow-stock", static () => Paint("#8a5a36", 0.014f)),
            ("weapons/crossbow-heavy-stock", static () => Paint("#5a3b2c", 0.014f)),
            ("weapons/crossbow-grip", static () => Paint("#5e3b28", 0.014f)),
            ("weapons/crossbow-steel", static () => Paint("#465963", 0.012f)),
            ("weapons/crossbow-brass", static () => Paint("#c5a26b", 0.012f)),
            ("weapons/crossbow-rail", static () => Paint("#798c96", 0.012f)),
            ("weapons/bolt-head", static () => Paint("#dce5e7", 0.012f)),
            ("weapons/bolt-shaft", static () => Paint("#dbc69d", 0.012f, stroke: 0.035f)),
            ("weapons/heavy-bolt-shaft", static () => Paint("#b08d63", 0.012f, stroke: 0.058f)),
            ("weapons/bolt-fletch", static () => Paint("#b9503f", 0.012f)),
            ("weapons/heavy-bolt-fletch", static () => Paint("#8e2f27", 0.012f)),
            ("weapons/crossbow-trigger", static () => Paint("#c5a26b", 0.010f, stroke: 0.028f)),
            ("weapons/heavy-crossbow-trigger", static () => Paint("#c5a26b", 0.012f, stroke: 0.036f)),
            ("weapons/crossbow-stirrup", static () => Paint("#465963", 0.010f, stroke: 0.030f)),
            ("weapons/heavy-crossbow-stirrup", static () => Paint("#3a4a53", 0.010f, stroke: 0.052f)),
        ];
        foreach (var (key, create) in materials) resources.Register(key, create, source);
        RenderMaterial2D Mat(string key) => resources.Get<RenderMaterial2D>(key);

        resources.Register("props/rock-thrower-bag", () => new CharacterPart("props/rock-thrower-bag", RenderGraphic.Group(
            RenderGraphic.Shape(RockThrowerPouch, Mat("props/hide-pouch"), 0.12f, name: "rock-thrower-bag/pouch"),
            RenderGraphic.Shape(RockThrowerStrap, Mat("props/teal-strap"), 0.116f, name: "rock-thrower-bag/strap"))), source);

        resources.Register("props/quiver", () =>
        {
            Vector2f At(float x, float y = 0) => Slung(QuiverFoot, QuiverAlong, x, y);
            var graphics = new List<RenderGraphic>
            {
                RenderGraphic.Shape(SimplePolygon2D.Create([At(0, -.06f), At(0, .06f), At(.62f, .075f), At(.62f, -.075f)]), Mat("props/quiver-leather"), 0.12f, name: "quiver/body"),
                RenderGraphic.Shape(SimplePolygon2D.Create([At(.56f, -.082f), At(.56f, .082f), At(.63f, .082f), At(.63f, -.082f)]), Mat("props/quiver-rim"), 0.119f, name: "quiver/rim"),
                RenderGraphic.Shape(RockThrowerStrap, Mat("props/quiver-leather"), 0.116f, name: "quiver/strap"),
            };
            for (var i = 0; i < 3; i++)
            {
                float across = (i - 1) * .04f, end = .84f + i * .03f;
                graphics.Add(RenderGraphic.Path([At(.5f, across), At(end, across)], Mat("props/arrow-shaft"), 0.122f, name: $"quiver/arrow-{i}"));
                graphics.Add(RenderGraphic.Path([At(end - .13f, across), At(end - .02f, across)], Mat("props/arrow-fletch"), 0.1215f, name: $"quiver/fletching-{i}"));
            }
            return new CharacterPart("props/quiver", RenderGraphic.Group([.. graphics]));
        }, source);

        resources.Register("props/spear-quiver", () =>
        {
            Vector2f At(float x, float y = 0) => Slung(SpearQuiverFoot, SpearQuiverAlong, x, y);
            var graphics = new List<RenderGraphic>
            {
                RenderGraphic.Shape(SimplePolygon2D.Create([At(0, -.08f), At(0, .08f), At(.5f, .095f), At(.5f, -.095f)]), Mat("props/quiver-leather"), 0.12f, name: "spear-quiver/body"),
                RenderGraphic.Shape(SimplePolygon2D.Create([At(.44f, -.102f), At(.44f, .102f), At(.51f, .102f), At(.51f, -.102f)]), Mat("props/quiver-rim"), 0.119f, name: "spear-quiver/rim"),
                RenderGraphic.Shape(RockThrowerStrap, Mat("props/quiver-leather"), 0.116f, name: "spear-quiver/strap"),
            };
            for (var i = 0; i < 2; i++)
            {
                float across = i == 0 ? -.04f : .045f, neck = .94f - i * .14f;
                graphics.Add(RenderGraphic.Path([At(.08f, across), At(neck + .05f, across)], Mat("weapons/short-spear-shaft"), 0.123f, name: $"spear-quiver/shaft-{i}"));
                graphics.Add(RenderGraphic.Shape(SimplePolygon2D.Create([At(neck, across), At(neck + .07f, across - .09f), At(neck + .29f, across), At(neck + .07f, across + .09f)]), Mat("weapons/short-spear-head"), 0.122f, name: $"spear-quiver/head-{i}"));
            }
            return new CharacterPart("props/spear-quiver", RenderGraphic.Group([.. graphics]));
        }, source);

        resources.Register("shields/scavenged-shell", () =>
        {
            var guardCollider = PartCollider.Of("scavenged-shell/rim", Layers.GuardRole, ScavengedShellGuardSilhouette);
            var bashCollider = new PartCollider("shell-bash", Layers.AttackRole, guardCollider.Shape, new(0.28f, 0f));
            return new CharacterPart("shields/scavenged-shell", RenderGraphic.Group(
                RenderGraphic.Solid(ScavengedShellBackSolid, Mat("gear/boot-sole"), -0.06f, name: "scavenged-shell/back"),
                RenderGraphic.Solid(ScavengedShellRimSolid, Mat("shields/shell-rim"), -0.06f, name: "scavenged-shell/rim"),
                RenderGraphic.Solid(ScavengedShellDomeSolid, Mat("shields/shell-dome"), -0.06f, name: "scavenged-shell/dome"),
                RenderGraphic.Solid(ScavengedShellLowerScuteSolid, Mat("shields/shell-scute"), -0.06f, name: "scavenged-shell/lower-scute"),
                RenderGraphic.Solid(ScavengedShellMidScuteSolid, Mat("shields/shell-scute"), -0.06f, name: "scavenged-shell/mid-scute"),
                RenderGraphic.Solid(ScavengedShellUpperScuteSolid, Mat("shields/shell-scute"), -0.06f, name: "scavenged-shell/upper-scute")))
            {
                Colliders = [guardCollider, bashCollider]
            };
        }, source);

        resources.Register("props/sheath", () => new CharacterPart("props/sheath", RenderGraphic.Group(
            RenderGraphic.Extrude(SheathShape1, Mat("props/sheath-body"), 0.064f, name: "sheath/mesh-1"),
            RenderGraphic.Extrude(SheathShape2, Mat("props/sheath-brass"), 0.078f, name: "sheath/mesh-2"),
            RenderGraphic.Extrude(SheathShape3, Mat("props/sheath-brass"), 0.067f, name: "sheath/mesh-3")))
        { Tip = SheathTip }, source);

        resources.Register("weapons/sword", () => new CharacterPart("weapons/sword", RenderGraphic.Group(
            RenderGraphic.Extrude(SwordGuardShape, Mat("weapons/sword-guard"), 0.06f, name: "sword/mesh-1"),
            RenderGraphic.Extrude(SwordBladeShape, Mat("weapons/sword-blade"), 0.03f, name: "sword/mesh-2"),
            RenderGraphic.Path([new(-0.055f, 0f), new(0.025f, 0f)], Mat("weapons/sword-grip"), name: "sword/shape-1")))
        {
            Colliders = [PartCollider.Of("sword/mesh-2", Layers.AttackRole, SwordBladeShape)],
            Guard = SwordGuard,
            Tip = SwordTip
        }, source);

        resources.Register("weapons/hammer", () => new CharacterPart("weapons/hammer", RenderGraphic.Group(
            RenderGraphic.Extrude(HammerShape1, Mat("weapons/hammer-haft"), 0.049f, name: "hammer/mesh-1"),
            RenderGraphic.Extrude(HammerShape2, Mat("weapons/hammer-grip"), 0.066f, name: "hammer/mesh-2"),
            RenderGraphic.Extrude(HammerShape3, Mat("weapons/hammer-collar"), 0.075f, name: "hammer/mesh-3"),
            RenderGraphic.Extrude(HammerShape4, Mat("weapons/hammer-block"), 0.235f, name: "hammer/mesh-4"),
            RenderGraphic.Extrude(HammerShape5, Mat("weapons/hammer-face"), 0.25f, name: "hammer/mesh-5"),
            RenderGraphic.Extrude(HammerShape6, Mat("weapons/hammer-face"), 0.25f, name: "hammer/mesh-6"),
            RenderGraphic.Extrude(HammerShape7, Mat("weapons/hammer-band"), 0.247f, name: "hammer/mesh-7")))
        {
            Colliders = [PartCollider.Of("hammer/mesh-4", Layers.AttackRole, HammerShape4)],
            Tip = HammerTip
        }, source);

        resources.Register("weapons/short-spear", () => new CharacterPart("weapons/short-spear", RenderGraphic.Group(
            RenderGraphic.Path([new(-.43f, 0), new(.65f, 0)], Mat("weapons/short-spear-shaft"), name: "short-spear/shaft"),
            RenderGraphic.Extrude(ShortSpearHeadShape, Mat("weapons/short-spear-head"), .035f, name: "short-spear/head")))
        {
            Colliders = [PartCollider.Of("short-spear/head", Layers.AttackRole, ShortSpearHeadShape)],
            Tip = new(.85f, 0),
            LaunchPoint = new(.1975f, 0)
        }, source);

        resources.Register("weapons/axe", () => new CharacterPart("weapons/axe", RenderGraphic.Group(
            RenderGraphic.Path([new(-.22f, -.02f), new(.88f, 0)], Mat("weapons/axe-haft"), name: "axe/haft"),
            RenderGraphic.Extrude(AxeHeadShape, Mat("weapons/axe-head"), .05f, name: "axe/head")))
        {
            Colliders = [PartCollider.Of("axe/head", Layers.AttackRole, AxeHeadShape)],
            Tip = new(.96f, 0)
        }, source);

        resources.Register("weapons/spear", () => new CharacterPart("weapons/spear", RenderGraphic.Group(
            RenderGraphic.Solid(SpearMesh1, Mat("weapons/spear-shaft"), name: "spear/mesh-1"),
            RenderGraphic.Solid(SpearMesh2, Mat("weapons/spear-butt"), name: "spear/mesh-2"),
            RenderGraphic.Solid(SpearMesh3, Mat("weapons/spear-collar"), name: "spear/mesh-3"),
            RenderGraphic.Solid(SpearMesh4, Mat("weapons/spear-point"), name: "spear/mesh-4")))
        {
            Tip = SpearTip,
            Colliders =
            [
                PartCollider.Of("spear/mesh-4", Layers.AttackRole, Triangle2D.Create(new(0.45f, -0.076f), new(1.38f, 0f), new(0.45f, 0.076f))),
                PartCollider.Of("reach", Layers.Trigger, Circle2D.Create(.35f), SpearTip)
            ]
        }, source);

        resources.Register("weapons/throwing-rock", () => CharacterPart.FromShape(
            "throwing-rock", ThrowingRockShape, Mat("weapons/flint-rock"), -0.31f) with
        {
            Tip = ThrowingRockTip,
            LaunchPoint = ThrowingRockTip
        }, source);

        resources.Register("weapons/wooden-club", () => CharacterPart.FromShape(
            "weapons/wooden-club", WoodenClubShape, Mat("weapons/oak-club"), thickness: 0.09f, collision: Layers.AttackRole) with
        {
            Tip = WoodenClubTip
        }, source);

        resources.Register("props/bolt-quiver", () =>
        {
            Vector2f At(float x, float y = 0) => Slung(BoltQuiverFoot, BoltQuiverAlong, x, y);
            var graphics = new List<RenderGraphic>
            {
                RenderGraphic.Shape(SimplePolygon2D.Create([At(0, -.07f), At(0, .07f), At(.42f, .085f), At(.42f, -.085f)]), Mat("props/quiver-leather"), 0.12f, name: "bolt-quiver/body"),
                RenderGraphic.Shape(SimplePolygon2D.Create([At(.36f, -.092f), At(.36f, .092f), At(.43f, .092f), At(.43f, -.092f)]), Mat("props/quiver-rim"), 0.119f, name: "bolt-quiver/rim"),
                RenderGraphic.Shape(RockThrowerStrap, Mat("props/quiver-leather"), 0.116f, name: "bolt-quiver/strap"),
            };
            for (var i = 0; i < 3; i++)
            {
                float across = (i - 1) * .045f, end = .60f + i * .025f;
                graphics.Add(RenderGraphic.Path([At(.32f, across), At(end, across)], Mat("props/arrow-shaft"), 0.122f, name: $"bolt-quiver/bolt-{i}"));
                graphics.Add(RenderGraphic.Path([At(end - .11f, across), At(end - .015f, across)], Mat("props/arrow-fletch"), 0.1215f, name: $"bolt-quiver/fletching-{i}"));
            }
            return new CharacterPart("props/bolt-quiver", RenderGraphic.Group([.. graphics]));
        }, source);

        resources.Register("props/arrow", static () => Arrow("props/arrow", .75f), source);
        resources.Register("props/centaur-arrow", static () => Arrow("props/centaur-arrow", .72f), source);

        resources.Register("props/crossbow-bolt", () => new CharacterPart("props/crossbow-bolt", RenderGraphic.Group(
            RenderGraphic.Path([new(-0.3625f, 0f), new(0.225f, 0f)], Mat("weapons/bolt-shaft"), name: "crossbow-bolt/shaft"),
            RenderGraphic.Shape(CrossbowBoltFletchUpper, Mat("weapons/bolt-fletch"), -0.005f, name: "crossbow-bolt/fletch-upper"),
            RenderGraphic.Shape(CrossbowBoltFletchLower, Mat("weapons/bolt-fletch"), -0.005f, name: "crossbow-bolt/fletch-lower"),
            RenderGraphic.Extrude(CrossbowBoltHeadShape, Mat("weapons/bolt-head"), 0.03125f, name: "crossbow-bolt/head")))
        {
            Tip = new(0.3625f, 0f),
            LaunchPoint = new(0.3625f, 0f)
        }, source);

        resources.Register("props/heavy-crossbow-bolt", () => new CharacterPart("props/heavy-crossbow-bolt", RenderGraphic.Group(
            RenderGraphic.Path([new(-0.527f, 0f), new(0.31f, 0f)], Mat("weapons/heavy-bolt-shaft"), name: "heavy-crossbow-bolt/shaft"),
            RenderGraphic.Shape(HeavyCrossbowBoltFletchUpper, Mat("weapons/heavy-bolt-fletch"), -0.005f, name: "heavy-crossbow-bolt/fletch-upper"),
            RenderGraphic.Shape(HeavyCrossbowBoltFletchLower, Mat("weapons/heavy-bolt-fletch"), -0.005f, name: "heavy-crossbow-bolt/fletch-lower"),
            RenderGraphic.Extrude(HeavyCrossbowBoltCollarShape, Mat("weapons/crossbow-brass"), 0.062f, name: "heavy-crossbow-bolt/collar"),
            RenderGraphic.Extrude(HeavyCrossbowBoltHeadShape, Mat("weapons/bolt-head"), 0.0496f, name: "heavy-crossbow-bolt/head")))
        {
            Tip = new(0.527f, 0f),
            LaunchPoint = new(0.527f, 0f)
        }, source);

        resources.Register("weapons/crossbow", () => new CharacterPart("weapons/crossbow", RenderGraphic.Group(
            RenderGraphic.Extrude(CrossbowStockShape, Mat("weapons/crossbow-stock"), 0.085f, name: "crossbow/stock"),
            RenderGraphic.Extrude(CrossbowGripShape, Mat("weapons/crossbow-grip"), 0.0925f, name: "crossbow/grip"),
            RenderGraphic.Extrude(CrossbowRailShape, Mat("weapons/crossbow-rail"), 0.07f, name: "crossbow/rail"),
            RenderGraphic.Extrude(CrossbowNutShape, Mat("weapons/crossbow-brass"), 0.0825f, -0.006f, name: "crossbow/nut"),
            RenderGraphic.Extrude(CrossbowNoseShape, Mat("weapons/crossbow-brass"), 0.0975f, -0.004f, name: "crossbow/nose"),
            RenderGraphic.Path([new(0.0625f, -0.0375f), new(0.09375f, -0.0975f), new(0.14375f, -0.115f)], Mat("weapons/crossbow-trigger"), 0.01f, name: "crossbow/trigger"),
            RenderGraphic.Path([new(0.66875f, 0.0525f), new(0.8f, 0.065f), new(0.8f, 0.005f), new(0.66875f, 0.0075f)], Mat("weapons/crossbow-stirrup"), 0.008f, closed: true, name: "crossbow/stirrup"),
            CrossbowProdGraphic(heavy: false)))
        {
            Tip = CrossbowTip,
            LaunchPoint = CrossbowLaunch
        }, source);

        resources.Register("weapons/heavy-crossbow", () => new CharacterPart("weapons/heavy-crossbow", RenderGraphic.Group(
            RenderGraphic.Extrude(HeavyCrossbowStockShape, Mat("weapons/crossbow-heavy-stock"), 0.1276f, name: "heavy-crossbow/stock"),
            RenderGraphic.Extrude(HeavyCrossbowGripShape, Mat("weapons/crossbow-grip"), 0.1363f, name: "heavy-crossbow/grip"),
            RenderGraphic.Extrude(HeavyCrossbowRailShape, Mat("weapons/crossbow-rail"), 0.1044f, name: "heavy-crossbow/rail"),
            RenderGraphic.Extrude(HeavyCrossbowMidBandShape, Mat("weapons/crossbow-brass"), 0.1392f, -0.004f, name: "heavy-crossbow/mid-band"),
            RenderGraphic.Extrude(HeavyCrossbowNutShape, Mat("weapons/crossbow-brass"), 0.1189f, -0.006f, name: "heavy-crossbow/nut"),
            RenderGraphic.Extrude(HeavyCrossbowNoseShape, Mat("weapons/crossbow-brass"), 0.1421f, -0.005f, name: "heavy-crossbow/nose"),
            RenderGraphic.Shape(HeavyCrossbowWinchWheel, Mat("weapons/crossbow-brass"), -0.052f, name: "heavy-crossbow/winch-wheel"),
            RenderGraphic.Shape(HeavyCrossbowWinchHub, Mat("weapons/crossbow-steel"), -0.058f, name: "heavy-crossbow/winch-hub"),
            RenderGraphic.Path([new(0.087f, -0.0609f), new(0.13775f, -0.15225f), new(0.21025f, -0.174f)], Mat("weapons/heavy-crossbow-trigger"), 0.01f, name: "heavy-crossbow/trigger"),
            RenderGraphic.Path([new(0.93525f, 0.0841f), new(1.1165f, 0.0986f), new(1.1165f, 0.0087f), new(0.93525f, 0.0145f)], Mat("weapons/heavy-crossbow-stirrup"), 0.008f, closed: true, name: "heavy-crossbow/stirrup"),
            CrossbowProdGraphic(heavy: true)))
        {
            Tip = HeavyCrossbowTip,
            LaunchPoint = HeavyCrossbowLaunch
        }, source);
    }

    private static CharacterPart Arrow(string name, float length)
    {
        var fletching = Paint("#bd8255");
        return new(name, RenderGraphic.Group(
            RenderGraphic.Shape(AxisAlignedRectangle2D.FromSize(length * .72f, .0252f), Paint("#d8d4bd")),
            RenderGraphic.Shape(Triangle2D.Create(new(-length * .5f, 0), new(-length * .22f, 0),
                new(-length * .43f, .07f)), fletching),
            RenderGraphic.Shape(Triangle2D.Create(new(-length * .5f, 0), new(-length * .43f, -.07f),
                new(-length * .22f, 0)), fletching),
            RenderGraphic.Shape(Triangle2D.Create(new(length * .28f, -.049f), new(length * .5f, 0),
                new(length * .28f, .049f)), Paint("#9bb8ba"))));
    }

    public static Attachment Bow(MountId mount, float scale = 1) =>
        Attachment.Graphic("bow", mount, BowGraphic(scale), stateSlot: "bow");

    private static readonly string[] BowStages =
        ["nocked", "1/8", "1/4", "3/8", "half", "5/8", "3/4", "7/8", "full"];

    private static readonly RenderMaterial2D BowStringPaint = Paint("#ece3cd", .008f, stroke: .014f);
    private static readonly RenderMaterial2D BowLimbPaint = Paint("#c18b53", .014f, stroke: .055f);
    private static readonly RenderMaterial2D BowGripPaint = Paint("#634539", .016f, stroke: .075f);
    private static readonly RenderMaterial2D BowArrowPaint = Paint("#dbc69d", .018f, stroke: .026f);
    private static readonly Rect2f BowBounds = Rect2f.Create(new(-.65f, -.66f), new(.66f, .66f));

    internal static AttachmentStateTrack BowDraw(float duration, bool release)
    {
        var count = BowStages.Length;
        var keys = new Key<string>[release ? count + 1 : count];
        for (var i = 0; i < count; i++) keys[i] = new(duration * i / count, BowStages[i]);
        if (release) keys[^1] = new(duration, "rest");
        return new("bow", Track.Held<string>(keys));
    }

    public static (float Draw, bool Nocked) ParseBowState(string? state)
    {
        if (string.IsNullOrEmpty(state) || state == "rest") return (0f, false);
        for (var i = 0; i < BowStages.Length; i++)
        {
            if (BowStages[i] == state) return ((float)i / (BowStages.Length - 1), true);
        }
        return (0f, false);
    }

    public static RenderGraphic BowGraphic(float scale = 1)
    {
        var graphic = RenderGraphic.Dynamic(
            BowBounds,
            static (mesh, placement, layer, in context) =>
            {
                var (draw, nocked) = ParseBowState(context.State);
                Vector2f upper = new(-.17f, .62f), lower = new(-.17f, -.62f);
                var nock = new Vector2f(-.17f - .42f * draw, ArrowRest.Y);
                ReadOnlySpan<Vector2f> stringPts = [upper, nock, lower];
                ReadOnlySpan<Vector2f> limbPts = [lower, new(-.04f, -.46f), new(.035f, -.21f), default, new(.035f, .21f), new(-.04f, .46f), upper];
                ReadOnlySpan<Vector2f> gripPts = [new(0, -.1f), new(0, .1f)];
                RenderGraphic.PaintStroke(mesh, stringPts, placement, BowStringPaint, layer);
                RenderGraphic.PaintStroke(mesh, limbPts, placement, BowLimbPaint, layer);
                RenderGraphic.PaintStroke(mesh, gripPts, placement, BowGripPaint, layer);
                if (nocked)
                {
                    ReadOnlySpan<Vector2f> arrowPts = [nock, nock + new Vector2f(.8f, 0)];
                    RenderGraphic.PaintStroke(mesh, arrowPts, placement, BowArrowPaint, layer);
                }
            },
            hasState: static state => state is "" or "rest" || Array.IndexOf(BowStages, state) >= 0,
            name: "bow");
        return scale == 1 ? graphic : graphic.Transformed(Similarity2D.FromScale(scale));
    }

    public static Worn WearBow(MountId mount, float scale = 1) =>
        new("bow", mount, Bow(mount, scale), ArrowRest * scale);

    private static readonly string[] CrossbowStages = ["1/4", "1/2", "3/4", "cocked", "loaded"];

    private static readonly RenderMaterial2D CrossbowProdFarPaint = Paint("#35454e", .012f, stroke: .052f);
    private static readonly RenderMaterial2D CrossbowProdNearPaint = Paint("#617682", .012f, stroke: .058f);
    private static readonly RenderMaterial2D HeavyProdFarPaint = Paint("#29343c", .012f, stroke: .092f);
    private static readonly RenderMaterial2D HeavyProdNearPaint = Paint("#52636d", .012f, stroke: .102f);
    private static readonly RenderMaterial2D CrossbowStringPaint = Paint("#ece3cd", .006f, stroke: .016f);
    private static readonly RenderMaterial2D HeavyStringPaint = Paint("#ece3cd", .006f, stroke: .026f);
    private static readonly RenderMaterial2D CrossbowBoltShaftPaint = Paint("#dbc69d", .010f, stroke: .028f);
    private static readonly RenderMaterial2D CrossbowBoltFletchPaint = Paint("#b9503f", .008f, stroke: .042f);
    private static readonly RenderMaterial2D CrossbowBoltTipPaint = Paint("#dce5e7", .010f, stroke: .025f);
    private static readonly RenderMaterial2D HeavyBoltShaftPaint = Paint("#b08d63", .010f, stroke: .046f);
    private static readonly RenderMaterial2D HeavyBoltFletchPaint = Paint("#8e2f27", .008f, stroke: .068f);
    private static readonly RenderMaterial2D HeavyBoltTipPaint = Paint("#dce5e7", .012f, stroke: .034f);
    private static readonly Rect2f CrossbowProdBounds = Rect2f.Create(new(0.025f, -0.325f), new(0.85f, 0.35f));
    private static readonly Rect2f HeavyCrossbowProdBounds = Rect2f.Create(new(0.029f, -0.493f), new(1.189f, 0.522f));

    internal static AttachmentStateTrack CrossbowDrawTrack(float duration)
    {
        var scale = duration / 0.68f;
        return new("crossbow", Track.Held<string>(
            new(0f, "rest"),
            new(0.14f * scale, "1/4"),
            new(0.22f * scale, "1/2"),
            new(0.30f * scale, "3/4"),
            new(0.36f * scale, "cocked"),
            new(0.54f * scale, "loaded")));
    }

    internal static AttachmentStateTrack CrossbowWallShotTrack() =>
        new("crossbow", Track.Held<string>(new(0f, "loaded"), new(0.02f, "rest")));

    public static (float Draw, bool Loaded) ParseCrossbowState(string? state) => state switch
    {
        "1/4" => (0.25f, false),
        "1/2" => (0.50f, false),
        "3/4" => (0.75f, false),
        "cocked" => (1.0f, false),
        "loaded" => (1.0f, true),
        _ => (0f, false)
    };

    private static bool IsCrossbowState(string state) =>
        string.IsNullOrEmpty(state) || state == "rest" || Array.IndexOf(CrossbowStages, state) >= 0;

    private static RenderGraphic CrossbowProdGraphic(bool heavy) =>
        heavy
            ? RenderGraphic.Dynamic(HeavyCrossbowProdBounds, PaintHeavyCrossbowProd, IsCrossbowState, name: "heavy-crossbow/prod")
            : RenderGraphic.Dynamic(CrossbowProdBounds, PaintLightCrossbowProd, IsCrossbowState, name: "crossbow/prod");

    private static void PaintLightCrossbowProd(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context)
    {
        var (draw, loaded) = ParseCrossbowState(context.State);
        Vector2f pivot = new(0.6f, 0.06f);
        Vector2f upperMid = new(0.575f - 0.0375f * draw, 0.2f - 0.0125f * draw);
        Vector2f upperTip = new(0.5125f - 0.125f * draw, 0.3125f - 0.0375f * draw);
        Vector2f lowerMid = new(0.5875f - 0.04375f * draw, -0.125f + 0.0125f * draw);
        Vector2f lowerTip = new(0.55f - 0.1375f * draw, -0.275f + 0.0375f * draw);
        Vector2f nock = new(0.5375f - 0.4375f * draw, 0.06875f);

        ReadOnlySpan<Vector2f> upperLimb = [pivot, upperMid, upperTip];
        ReadOnlySpan<Vector2f> lowerLimb = [pivot, lowerMid, lowerTip];
        ReadOnlySpan<Vector2f> bowstring = [upperTip, nock, lowerTip];

        RenderGraphic.PaintStroke(mesh, upperLimb, placement, CrossbowProdFarPaint, layer + 0.015f);
        RenderGraphic.PaintStroke(mesh, bowstring, placement, CrossbowStringPaint, layer - 0.018f);
        RenderGraphic.PaintStroke(mesh, lowerLimb, placement, CrossbowProdNearPaint, layer - 0.015f);

        if (loaded)
        {
            ReadOnlySpan<Vector2f> shaft = [new(0.1125f, 0.085f), new(0.725f, 0.085f)];
            ReadOnlySpan<Vector2f> fletch = [new(0.1375f, 0.085f), new(0.2625f, 0.085f)];
            ReadOnlySpan<Vector2f> tipUpper = [new(0.66875f, 0.115f), new(0.8f, 0.085f), new(0.66875f, 0.055f)];
            RenderGraphic.PaintStroke(mesh, shaft, placement, CrossbowBoltShaftPaint, layer - 0.022f);
            RenderGraphic.PaintStroke(mesh, fletch, placement, CrossbowBoltFletchPaint, layer - 0.020f);
            RenderGraphic.PaintStroke(mesh, tipUpper, placement, CrossbowBoltTipPaint, layer - 0.024f);
        }
    }

    private static void PaintHeavyCrossbowProd(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context)
    {
        var (draw, loaded) = ParseCrossbowState(context.State);
        Vector2f pivot = new(0.841f, 0.087f);
        Vector2f upperMid = new(0.7975f - 0.05075f * draw, 0.3045f - 0.0174f * draw);
        Vector2f upperTip = new(0.7105f - 0.174f * draw, 0.4785f - 0.058f * draw);
        Vector2f lowerMid = new(0.812f - 0.058f * draw, -0.174f + 0.0174f * draw);
        Vector2f lowerTip = new(0.754f - 0.1885f * draw, -0.4205f + 0.058f * draw);
        Vector2f nock = new(0.754f - 0.6235f * draw, 0.0957f);

        ReadOnlySpan<Vector2f> upperLimb = [pivot, upperMid, upperTip];
        ReadOnlySpan<Vector2f> lowerLimb = [pivot, lowerMid, lowerTip];
        ReadOnlySpan<Vector2f> bowstring = [upperTip, nock, lowerTip];

        RenderGraphic.PaintStroke(mesh, upperLimb, placement, HeavyProdFarPaint, layer + 0.018f);
        RenderGraphic.PaintStroke(mesh, bowstring, placement, HeavyStringPaint, layer - 0.020f);
        RenderGraphic.PaintStroke(mesh, lowerLimb, placement, HeavyProdNearPaint, layer - 0.018f);

        if (loaded)
        {
            ReadOnlySpan<Vector2f> shaft = [new(0.145f, 0.1131f), new(1.015f, 0.1131f)];
            ReadOnlySpan<Vector2f> fletch = [new(0.174f, 0.1131f), new(0.348f, 0.1131f)];
            ReadOnlySpan<Vector2f> tipHead = [new(0.928f, 0.1624f), new(1.1165f, 0.1131f), new(0.928f, 0.0638f)];
            RenderGraphic.PaintStroke(mesh, shaft, placement, HeavyBoltShaftPaint, layer - 0.025f);
            RenderGraphic.PaintStroke(mesh, fletch, placement, HeavyBoltFletchPaint, layer - 0.023f);
            RenderGraphic.PaintStroke(mesh, tipHead, placement, HeavyBoltTipPaint, layer - 0.028f);
        }
    }
}

/// <summary>The clip decides when a thrown item is in hand. With no throw playing it stays hidden inside its carrier.</summary>
internal static class ThrownItem
{
    public const string Slot = "thrown-item";
    public const string Held = "held";

    public static Worn Animate(Worn item) => item with { Name = Slot, Pieces = [.. item.Pieces.Select(piece => piece with { StateSlot = Slot, ShownOnlyIn = Held })] };
}
