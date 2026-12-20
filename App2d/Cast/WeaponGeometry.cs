using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>Grip-local gameplay geometry. Art may reuse these outlines, but replacing a graphic cannot change a hit or launch.</summary>
internal static class WeaponGeometry
{
    public static readonly Vector2f ArrowRest = new(.02f, .045f);
    public static readonly Vector2f CrossbowLaunch = new(.725f, .085f);
    public static readonly Vector2f HeavyCrossbowLaunch = new(1.015f, .1131f);
    public static readonly Vector2f RockLaunch = new(0, .17f);
    public static readonly Vector2f JavelinLaunch = new(.1975f, 0);
    public static readonly Vector2f SpearTip = new(1.38f, 0);

    public static readonly SimplePolygon2D HammerHead = SimplePolygon2D.Create([
        new(0.69f, -0.165f), new(0.91f, -0.165f), new(0.95f, -0.125f), new(0.95f, 0.125f), new(0.91f, 0.165f),
        new(0.69f, 0.165f), new(0.65f, 0.125f), new(0.65f, -0.125f)]);
    public static readonly SimplePolygon2D SwordBlade = SimplePolygon2D.Create([
        new(0.065f, -0.075f), new(0.88f, -0.075f), new(1.02f, 0.03f), new(0.96f, 0.075f), new(0.065f, 0.075f)]);
    public static readonly SimplePolygon2D ShortSpearHead = SimplePolygon2D.Create([
        new(.56f, 0), new(.63f, -.09f), new(.85f, 0), new(.63f, .09f)]);
    public static readonly SimplePolygon2D AxeHead = SimplePolygon2D.Create([
        new(.72f, .1f), new(.71f, -.09f), new(.58f, -.18f), new(.55f, -.29f), new(.82f, -.24f), new(.96f, -.11f), new(.91f, .1f)]);
    public static readonly SimplePolygon2D WoodenClubOutline = SimplePolygon2D.Create([
        new(-0.14f, -0.04f), new(0.35f, -0.055f), new(0.68f, -0.16f), new(0.94f, -0.14f), new(1.06f, -0.07f),
        new(1.08f, 0.05f), new(0.99f, 0.13f), new(0.72f, 0.17f), new(0.35f, 0.055f), new(-0.14f, 0.04f)]);
    private static readonly SimplePolygon2D ShieldOutline = SimplePolygon2D.Create([
        new(-0.08f, -0.61f), new(0.11f, -0.58f), new(0.23f, -0.32f), new(0.25f, 0.01f), new(0.22f, 0.33f),
        new(0.10f, 0.58f), new(-0.08f, 0.61f), new(-0.16f, 0.39f), new(-0.18f, 0.06f), new(-0.16f, -0.34f)]);
    public static readonly SimplePolygon2D FalchionBlade = SimplePolygon2D.Create([
        new(.12f, -.04f), new(.61f, -.09f), new(.78f, -.06f), new(.85f, .09f), new(.67f, .04f), new(.14f, .04f)]);

    public static readonly ImmutableArray<PartCollider> Sword = [PartCollider.Of("sword/mesh-2", Layers.AttackRole, SwordBlade)];
    public static readonly ImmutableArray<PartCollider> Falchion = [PartCollider.Of("falchion/blade", Layers.AttackRole, FalchionBlade)];
    public static readonly ImmutableArray<PartCollider> Hammer = [PartCollider.Of("hammer/mesh-4", Layers.AttackRole, HammerHead)];
    public static readonly ImmutableArray<PartCollider> Axe = [PartCollider.Of("axe/head", Layers.AttackRole, AxeHead)];
    public static readonly ImmutableArray<PartCollider> WoodenClub = [PartCollider.Of("weapons/wooden-club", Layers.AttackRole, WoodenClubOutline)];
    public static readonly ImmutableArray<PartCollider> ShortSpear = [PartCollider.Of("short-spear/head", Layers.AttackRole, ShortSpearHead)];
    public static readonly ImmutableArray<PartCollider> Spear =
    [
        PartCollider.Of("spear/mesh-4", Layers.AttackRole, Triangle2D.Create(new(.45f, -.076f), SpearTip, new(.45f, .076f))),
        PartCollider.Of("reach", Layers.Trigger, Circle2D.Create(.35f), SpearTip)
    ];

    private static readonly PartCollider Rim = PartCollider.Of("scavenged-shell/rim", Layers.GuardRole, ShieldOutline);
    public static readonly ImmutableArray<PartCollider> Shield = [Rim, new("shell-bash", Layers.AttackRole, Rim.Shape, new(.28f, 0))];
}
