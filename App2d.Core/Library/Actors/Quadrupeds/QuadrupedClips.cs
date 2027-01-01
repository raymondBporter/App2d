using App2d.Core.Animation;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;

namespace App2d.Core.Library.Actors.Quadrupeds;

/// <summary>Shared four-legged animations. Moves and limb targets are offsets from each animal's rest pose.</summary>
public static partial class QuadrupedClips
{
    // Clips in other partial files can initialize before the fields in this file.
    private static Interpolator<Vector2f, float> Smooth => Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static Interpolator<float, float> SmoothTurn => Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
    private static Interpolator<Vector2f, float> Cubic(Vector2f c1, Vector2f c2) => Interpolation.Cubic(c1, c2);

    /// <summary>The far front and near hind feet move together through the charge.</summary>
    private static readonly Track<Vector2f> ChargeOffPair = new(Smooth,
        new(0f, new(0f, 0f)), new(1f, new(0f, 0f)),
        new(1.0202f, new(-0.1926f, 0f), Cubic(new(-0.1243f, 0f), new(0.133f, 0f))),
        new(1.1214f, new(0.196f, 0f), Cubic(new(0.3416f, 0.0894f), new(-0.2436f, 0.2439f))),
        new(1.2833f, new(-0.2137f, 0f), Cubic(new(-0.2104f, 0f), new(0.1399f, 0f))),
        new(1.4048f, new(0.2019f, 0f), Cubic(new(0.3236f, 0.1254f), new(-0.2691f, 0.2114f))),
        new(1.5667f, new(-0.2119f, 0f), Cubic(new(-0.1911f, 0f), new(0.1601f, 0f))),
        new(1.6881f, new(0.2067f, 0f), Cubic(new(0.3037f, 0.1594f), new(-0.2913f, 0.179f))),
        new(1.85f, new(-0.2089f, 0f)),
        new(2.05f, new(0.2f, 0f)), new(2.15f, new(0.1429f, 0f)), new(2.7f, new(0f, 0f)));

    /// <summary>Every foot slides forward in the brake, then settles.</summary>
    private static readonly Track<Vector2f> BrakeSlide = Track.Of<Vector2f>(new(0f, new(0.15f, 0f)), new(0.3f, new(0.22f, 0f)), new(0.65f, new(0f, 0f)));

    public static SkeletonClip2D Brake { get; } = new("quadruped-brake", 0.65f)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(new(0f, new(0f, -0.055f)), new(0.25f, new(0.08f, -0.1f)), new(0.65f, new(0f, 0f))),
                Turn: Track.Angle(new(0f, 0f), new(0.325f, 0.08f), new(0.65f, 0f))),
            new(Head, Turn: Track.Angle(new(0f, -0.32f), new(0.325f, 0.1f), new(0.65f, 0f))),
        ],
        Limbs =
        [
            new(FarHind, Target: BrakeSlide),
            new(FarFront, Target: BrakeSlide),
            new(NearHind, Target: BrakeSlide),
            new(NearFront, Target: BrakeSlide),
        ],
        Markers = [new("stop", 0.3f)],
    };

    public static SkeletonClip2D Charge { get; } = new("quadruped-charge", 2.7f)
    {
        Joints =
        [
            new(Body,
                Move: new(Smooth, new(0f, new(0f, 0f)), new(0.65f, new(0f, 0.0286f)), new(1f, new(0f, -0.0571f)), new(1.85f, new(0f, -0.0571f)), new(2.15f, new(0.0571f, -0.0857f)), new(2.7f, new(0f, 0f)))),
            new(Head,
                Move: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(0f, -0.1286f)), new(1.85f, new(0f, -0.1286f)), new(2.15f, new(0f, -0.0571f)), new(2.7f, new(0f, 0f))),
                Turn: new(SmoothTurn, new(0f, -0.1f), new(0.65f, -0.2f), new(1f, -0.55f), new(1.85f, -0.55f), new(2.15f, 0.1f), new(2.7f, 0f))),
            new(Tail,
                Turn: new(SmoothTurn, new(0f, 0f), new(0.3f, 0.15f), new(0.65f, -0.1f), new(1.85f, -0.1f), new(2.7f, 0f))),
        ],
        Limbs =
        [
            new(FarHind,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(1f, new(0f, 0f)),
                    new(1.0202f, new(0.1926f, 0.0627f), Cubic(new(0.1069f, 0.203f), new(-0.2359f, 0.137f))),
                    new(1.1417f, new(-0.2141f, 0f), Cubic(new(-0.2184f, 0f), new(0.1283f, 0f))),
                    new(1.2631f, new(0.199f, 0f), Cubic(new(0.333f, 0.1076f), new(-0.2566f, 0.2279f))),
                    new(1.425f, new(-0.213f, 0f), Cubic(new(-0.201f, 0f), new(0.1501f, 0f))),
                    new(1.5464f, new(0.2044f, 0f), Cubic(new(0.3137f, 0.142f), new(-0.2796f, 0.1957f))),
                    new(1.7083f, new(-0.2106f, 0f), Cubic(new(-0.1824f, 0f), new(0.1709f, 0f))),
                    new(1.8298f, new(0.2087f, 0f)),
                    new(1.85f, new(0.2089f, 0.0319f)), new(2.05f, new(0.2f, 0f)), new(2.15f, new(0.1429f, 0f)), new(2.7f, new(0f, 0f)))),
            new(FarFront, Target: ChargeOffPair),
            new(NearHind, Target: ChargeOffPair),
            new(NearFront,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.2f, new(0.1714f, 0.1429f)), new(0.4f, new(0.2286f, 0f)), new(0.65f, new(-0.1714f, 0f)), new(1f, new(0f, 0f)),
                    new(1.0202f, new(0.1926f, 0.0627f), Cubic(new(0.1069f, 0.203f), new(-0.2359f, 0.137f))),
                    new(1.1417f, new(-0.2141f, 0f), Cubic(new(-0.2184f, 0f), new(0.1283f, 0f))),
                    new(1.2631f, new(0.199f, 0f), Cubic(new(0.333f, 0.1076f), new(-0.2566f, 0.2279f))),
                    new(1.425f, new(-0.213f, 0f), Cubic(new(-0.201f, 0f), new(0.1501f, 0f))),
                    new(1.5464f, new(0.2044f, 0f), Cubic(new(0.3137f, 0.142f), new(-0.2796f, 0.1957f))),
                    new(1.7083f, new(-0.2106f, 0f), Cubic(new(-0.1824f, 0f), new(0.1709f, 0f))),
                    new(1.8298f, new(0.2087f, 0f)),
                    new(1.85f, new(0.2089f, 0.0319f)), new(2.05f, new(0.2f, 0f)), new(2.15f, new(0.1429f, 0f)), new(2.7f, new(0f, 0f)))),
        ],
        Contacts = [
            new(FarHind, 0f, 1f, new(0f, 0f)), new(FarHind, 2.15f, 2.7f, new(0f, 0f)), new(FarFront, 0f, 1f, new(0f, 0f)),
            new(FarFront, 2.15f, 2.7f, new(0f, 0f)), new(NearHind, 0f, 1f, new(0f, 0f)), new(NearHind, 2.15f, 2.7f, new(0f, 0f)),
            new(NearFront, 2.15f, 2.7f, new(0f, 0f))],
        Markers = [new("scrape", 0.4f), new("rush", 1f), new("brake", 1.85f), new("recover", 2.15f)],
    };

    public static SkeletonClip2D Death { get; } = new("quadruped-death", 0.8f)
    {
        Joints =
        [
            new(Body,
                Move: new(Smooth, new(0f, new(0f, 0f)), new(0.32f, new(-0.1143f, -0.5f)), new(0.8f, new(-0.1143f, -0.5f))),
                Turn: new(SmoothTurn, new(0f, 0f), new(0.32f, 0.12f), new(0.8f, 0.12f))),
        ],
    };

    public static SkeletonClip2D HeadDown { get; } = new("quadruped-head-down", 0.55f)
    {
        Joints =
        [
            new(Head,
                Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.55f, new(0f, -0.18f))),
                Turn: Track.Angle(new(0f, 0f), new(0.275f, -0.4f), new(0.55f, -0.95f))),
        ],
        Contacts = [
            new(FarHind, 0f, 0.55f, new(0f, 0f)), new(FarFront, 0f, 0.55f, new(0f, 0f)), new(NearHind, 0f, 0.55f, new(0f, 0f)),
            new(NearFront, 0f, 0.55f, new(0f, 0f))],
    };

    public static SkeletonClip2D Hit { get; } = new("quadruped-hit", 0.3f)
    {
        Joints =
        [
            new(Body,
                Move: new(Smooth, new(0f, new(0f, 0f)), new(0.12f, new(-0.1143f, 0f)), new(0.3f, new(0f, 0f))),
                Turn: new(SmoothTurn, new(0f, 0f), new(0.12f, 0.18f), new(0.3f, 0f))),
        ],
    };

    public static SkeletonClip2D Idle { get; } = new("quadruped-idle", 2f, loop: true)
    {
        Joints =
        [
            new(Body, Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(1f, new(0f, 0.025f)), new(2f, new(0f, 0f)))),
            new(Head, Turn: Track.Angle(new(0f, 0f), new(1f, -0.025f), new(2f, 0f))),
            new(Tail, Turn: Track.Angle(new(0f, 0f), new(1f, 0.12f), new(2f, 0f))),
        ],
        Contacts = [
            new(FarHind, 0f, 2f, new(0f, 0f)), new(FarFront, 0f, 2f, new(0f, 0f)), new(NearHind, 0f, 2f, new(0f, 0f)),
            new(NearFront, 0f, 2f, new(0f, 0f))],
    };

    public static SkeletonClip2D Recover { get; } = new("quadruped-recover", 1.2f)
    {
        Joints =
        [
            new(Head,
                Move: Track.Of<Vector2f>(new(0f, new(0f, -0.18f)), new(1.2f, new(0f, 0f))),
                Turn: Track.Angle(new(0f, -0.95f), new(0.6f, -0.35f), new(1.2f, 0f))),
            new(Tail, Turn: Track.Angle(new(0f, -0.15f), new(0.6f, 0.16f), new(1.2f, 0f))),
        ],
        Contacts = [
            new(FarHind, 0f, 1.2f, new(0f, 0f)), new(FarFront, 0f, 1.2f, new(0f, 0f)), new(NearHind, 0f, 1.2f, new(0f, 0f)),
            new(NearFront, 0f, 1.2f, new(0f, 0f))],
    };

    public static SkeletonClip2D Run { get; } = new("quadruped-run", 0.65f, loop: true)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.0813f, new(0f, 0.025f)), new(0.2437f, new(0f, -0.025f)), new(0.4062f, new(0f, 0.025f)),
                    new(0.5687f, new(0f, -0.025f)), new(0.65f, new(0f, 0f)))),
            new(Head, Turn: Track.Angle(new(0f, 0f), new(0.325f, -0.04f), new(0.65f, 0f))),
            new(Tail, Turn: Track.Angle(new(0f, 0.05f), new(0.325f, -0.12f), new(0.65f, 0.05f))),
        ],
        Limbs =
        [
            new(FarHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.21f, 0f)), new(0.39f, new(-0.21f, 0f), Cubic(new(-0.07f, 0.2451f), new(0.0701f, 0.2451f))),
                    new(0.65f, new(0.21f, 0f)))),
            new(FarFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.14f, 0f)), new(0.065f, new(-0.21f, 0f), Cubic(new(-0.0701f, 0.245f), new(0.0701f, 0.2452f))),
                    new(0.325f, new(0.21f, 0f)), new(0.65f, new(-0.14f, 0f)))),
            new(NearHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.14f, 0f)), new(0.065f, new(-0.21f, 0f), Cubic(new(-0.0701f, 0.245f), new(0.0701f, 0.2452f))),
                    new(0.325f, new(0.21f, 0f)), new(0.65f, new(-0.14f, 0f)))),
            new(NearFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.21f, 0f)), new(0.39f, new(-0.21f, 0f), Cubic(new(-0.07f, 0.2451f), new(0.0701f, 0.2451f))),
                    new(0.65f, new(0.21f, 0f)))),
        ],
        Contacts = [
            new(FarHind, 0f, 0.39f, new(0.21f, 0f)), new(FarFront, 0f, 0.065f, new(-0.14f, 0f)),
            new(FarFront, 0.325f, 0.65f, new(0.56f, 0f)), new(NearHind, 0f, 0.065f, new(-0.14f, 0f)),
            new(NearHind, 0.325f, 0.65f, new(0.56f, 0f)), new(NearFront, 0f, 0.39f, new(0.21f, 0f))],
        Travel = Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.65f, new(0.7f, 0f))),
    };

    public static SkeletonClip2D Rush { get; } = new("quadruped-rush", 0.48f, loop: true)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.055f)), new(0.06f, new(0f, -0.03f)), new(0.18f, new(0f, -0.08f)), new(0.3f, new(0f, -0.03f)),
                    new(0.42f, new(0f, -0.08f)), new(0.48f, new(0f, -0.055f)))),
            new(Head, Turn: Track.Angle(new(0f, -0.32f), new(0.24f, -0.36f), new(0.48f, -0.32f))),
            new(Tail, Turn: Track.Angle(new(0f, 0.05f), new(0.24f, -0.12f), new(0.48f, 0.05f))),
        ],
        Limbs =
        [
            new(FarHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.23f, 0f)), new(0.288f, new(-0.23f, 0f), Cubic(new(-0.0767f, 0.1934f), new(0.0766f, 0.1936f))),
                    new(0.48f, new(0.23f, 0f)))),
            new(FarFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1533f, 0f)), new(0.048f, new(-0.23f, 0f), Cubic(new(-0.0767f, 0.1934f), new(0.0766f, 0.1936f))),
                    new(0.24f, new(0.23f, 0f)), new(0.48f, new(-0.1533f, 0f)))),
            new(NearHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1533f, 0f)), new(0.048f, new(-0.23f, 0f), Cubic(new(-0.0767f, 0.1934f), new(0.0766f, 0.1936f))),
                    new(0.24f, new(0.23f, 0f)), new(0.48f, new(-0.1533f, 0f)))),
            new(NearFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.23f, 0f)), new(0.288f, new(-0.23f, 0f), Cubic(new(-0.0767f, 0.1934f), new(0.0766f, 0.1936f))),
                    new(0.48f, new(0.23f, 0f)))),
        ],
        Contacts = [
            new(FarHind, 0f, 0.288f, new(0.23f, 0f)), new(FarFront, 0f, 0.048f, new(-0.1533f, 0f)),
            new(FarFront, 0.24f, 0.48f, new(0.6133f, 0f)), new(NearHind, 0f, 0.048f, new(-0.1533f, 0f)),
            new(NearHind, 0.24f, 0.48f, new(0.6133f, 0f)), new(NearFront, 0f, 0.288f, new(0.23f, 0f))],
        Travel = Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.48f, new(0.7667f, 0f))),
    };

    public static SkeletonClip2D Scrape { get; } = new("quadruped-scrape", 1.1f, loop: true)
    {
        Joints =
        [
            new(Head, Turn: Track.Angle(new(0f, -0.12f), new(0.55f, -0.18f), new(1.1f, -0.12f))),
        ],
        Limbs =
        [
            new(NearFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.25f, new(0.16f, 0.12f)), new(0.45f, new(0.22f, 0f)), new(0.78f, new(-0.18f, 0f)),
                    new(1.1f, new(0f, 0f)))),
        ],
        Contacts = [new(FarHind, 0f, 1.1f, new(0f, 0f)), new(FarFront, 0f, 1.1f, new(0f, 0f)), new(NearHind, 0f, 1.1f, new(0f, 0f))],
        Markers = [new("scrape", 0.45f)],
    };

    public static SkeletonClip2D Walk { get; } = new("quadruped-walk", 1.2f, loop: true)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.15f, new(0f, 0.025f)), new(0.45f, new(0f, -0.025f)), new(0.75f, new(0f, 0.025f)),
                    new(1.05f, new(0f, -0.025f)), new(1.2f, new(0f, 0f)))),
            new(Head, Turn: Track.Angle(new(0f, 0f), new(0.6f, -0.04f), new(1.2f, 0f))),
            new(Tail, Turn: Track.Angle(new(0f, 0.05f), new(0.6f, -0.12f), new(1.2f, 0.05f))),
        ],
        Limbs =
        [
            new(FarHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.15f, 0f)), new(0.72f, new(-0.15f, 0f), Cubic(new(-0.05f, 0.1675f), new(0.0501f, 0.1678f))),
                    new(1.2f, new(0.15f, 0f)))),
            new(FarFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f)), new(0.12f, new(-0.15f, 0f), Cubic(new(-0.0501f, 0.1675f), new(0.05f, 0.1678f))),
                    new(0.6f, new(0.15f, 0f)), new(1.2f, new(-0.1f, 0f)))),
            new(NearHind,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f)), new(0.12f, new(-0.15f, 0f), Cubic(new(-0.0501f, 0.1675f), new(0.05f, 0.1678f))),
                    new(0.6f, new(0.15f, 0f)), new(1.2f, new(-0.1f, 0f)))),
            new(NearFront,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.15f, 0f)), new(0.72f, new(-0.15f, 0f), Cubic(new(-0.05f, 0.1675f), new(0.0501f, 0.1678f))),
                    new(1.2f, new(0.15f, 0f)))),
        ],
        Contacts = [
            new(FarHind, 0f, 0.72f, new(0.15f, 0f)), new(FarFront, 0f, 0.12f, new(-0.1f, 0f)), new(FarFront, 0.6f, 1.2f, new(0.4f, 0f)),
            new(NearHind, 0f, 0.12f, new(-0.1f, 0f)), new(NearHind, 0.6f, 1.2f, new(0.4f, 0f)), new(NearFront, 0f, 0.72f, new(0.15f, 0f))],
        Travel = Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(1.2f, new(0.5f, 0f))),
    };

    /// <summary>Weight over the hind feet, then a high forepaw sweeping down across the target.</summary>
    public static SkeletonClip2D Swipe { get; } = new("quadruped-swipe", .96f)
    {
        Joints =
        [
            new(Body, Move: new(Smooth, new(0, default), new(.3f, new(-.08f, .035f)),
                new(.51f, new(.23f, -.055f)), new(.69f, new(.15f, -.12f)), new(.96f, default)),
                Turn: new(SmoothTurn, new(0, 0), new(.3f, .28f), new(.6f, -.12f), new(.96f, 0))),
            new(Head, Turn: new(SmoothTurn, new(0, 0), new(.3f, -.23f), new(.59f, .1f), new(.96f, 0))),
        ],
        Limbs =
        [
            new(NearFront, Target: new(Smooth, new(0, default), new(.25f, new(.08f, 1.13f)),
                new(.4f, new(.58f, 1.52f)), new(.5f, new(.91f, 1.05f)),
                new(.62f, new(.74f, .36f)), new(.76f, new(.31f, .04f)), new(.96f, default))),
        ],
        Contacts = [new(FarHind, 0, .96f, default), new(NearHind, 0, .96f, default), new(FarFront, 0, .96f, default)],
        Markers = [new("strike", .4f), new("recover", .66f)],
    };

    /// <summary>The legs gather, reach forward in flight and compress on landing. Physics supplies the arc.</summary>
    public static SkeletonClip2D Pounce { get; } = new("quadruped-pounce", 1.18f)
    {
        Joints =
        [
            new(Body, Move: new(Smooth, new(0, default), new(.28f, new(-.13f, -.2f)), new(.4f, default),
                new(.76f, default), new(.85f, new(.1f, -.19f)), new(1.18f, default)),
                Turn: new(SmoothTurn, new(0, 0), new(.3f, -.12f), new(.45f, .19f), new(.74f, -.16f), new(1.18f, 0))),
            new(Head, Turn: new(SmoothTurn, new(0, 0), new(.3f, .15f), new(.47f, -.18f), new(.77f, .1f), new(1.18f, 0))),
        ],
        Limbs =
        [
            new(FarFront, Target: Reach()), new(NearFront, Target: Reach()),
            new(FarHind, Target: Tuck()), new(NearHind, Target: Tuck()),
        ],
        Contacts = [new(FarHind, 0, .4f, default), new(NearHind, 0, .4f, default),
            new(FarFront, 0, .3f, default), new(NearFront, 0, .3f, default)],
        Markers = [new("takeoff", .4f), new("strike", .56f), new("land", .76f), new("recover", .85f)],
    };

    private static Track<Vector2f> Reach() => new(Smooth, new(0, default), new(.3f, default),
        new(.46f, new(.43f, .63f)), new(.6f, new(.76f, .64f)), new(.74f, new(.55f, .23f)),
        new(.85f, new(.28f, 0)), new(1.18f, default));

    private static Track<Vector2f> Tuck() => new(Smooth, new(0, default), new(.4f, default),
        new(.48f, new(-.35f, .06f)), new(.65f, new(.17f, .32f)), new(.81f, default));

    public static ImmutableArray<SkeletonClip2D> All { get; } = [
        Brake, Charge, Death, HeadDown, Hit, Idle, Pounce, Recover, Run, Rush, Scrape, Swipe, Walk];
}
