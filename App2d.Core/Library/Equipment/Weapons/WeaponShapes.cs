using App2d.Core.Geometry.Shapes;

namespace App2d.Core.Library.Equipment.Weapons;

/// <summary>Grip-local outlines and anchor points shared by artwork and optional contacts.</summary>
public static class WeaponShapes
{
    public static readonly Vector2f HammerTip = new(0.8f, 0f);
    public static readonly Vector2f ArrowRest = new(.02f, .045f);
    public static readonly Vector2f CrossbowTip = new(0.8f, 0.085f);
    public static readonly Vector2f CrossbowLaunch = new(.725f, .085f);
    public static readonly Vector2f HeavyCrossbowTip = new(1.1165f, 0.1131f);
    public static readonly Vector2f HeavyCrossbowLaunch = new(1.015f, .1131f);
    public static readonly Vector2f SheathTip = new(1.07f, 0.03f);
    public static readonly Vector2f RockLaunch = new(0, .17f);
    public static readonly Vector2f JavelinLaunch = new(.1975f, 0);
    public static readonly Vector2f SpearTip = new(1.38f, 0);
    public static readonly Vector2f SwordTip = new(1.02f, 0.03f);
    public static readonly Vector2f SwordGuard = new(0.07f, 0f);
    public static readonly Vector2f WoodenClubTip = new(0.98f, 0f);
    public static readonly Vector2f FalchionGuard = new(.10f, 0f);
    public static readonly Vector2f FalchionTip = new(.85f, .09f);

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
    public static readonly SimplePolygon2D FalchionBlade = SimplePolygon2D.Create([
        new(.12f, -.04f), new(.61f, -.09f), new(.78f, -.06f), new(.85f, .09f), new(.67f, .04f), new(.14f, .04f)]);
}
