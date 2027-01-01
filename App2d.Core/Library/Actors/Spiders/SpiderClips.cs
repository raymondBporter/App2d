using App2d.Core.Animation;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Spiders.SpiderSkeleton;

namespace App2d.Core.Library.Actors.Spiders;

/// <summary>Animations for the eight-legged spider rig: menacing idle, alternating tetrapod scuttle, rearing venomous bite, hit, and death.</summary>
public static class SpiderClips
{
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
    private static Interpolator<Vector2f, float> Cubic(Vector2f c1, Vector2f c2) => Interpolation.Cubic(c1, c2);

    private static readonly LimbId[] AllLegs = [FarLeg1, FarLeg2, FarLeg3, FarLeg4, NearLeg1, NearLeg2, NearLeg3, NearLeg4];

    public static SkeletonClip2D Idle { get; } = new("spider-idle", 1.8f, loop: true)
    {
        Joints =
        [
            new(Thorax,
                Move: new(Smooth, new(0f, default), new(.9f, new(0f, -.035f)), new(1.8f, default)),
                Turn: new(SmoothTurn, new(0f, 0f), new(.9f, .025f), new(1.8f, 0f))),
            new(Abdomen,
                Turn: new(SmoothTurn, new(0f, 0f), new(.9f, -.055f), new(1.8f, 0f))),
            new(NearFang,
                Turn: Track.Angle(new(0f, 0f), new(.45f, .08f), new(.9f, -.04f), new(1.35f, .06f), new(1.8f, 0f))),
            new(FarFang,
                Turn: Track.Angle(new(0f, 0f), new(.55f, .06f), new(1.05f, -.05f), new(1.8f, 0f))),
        ],
        Contacts = [.. AllLegs.Select(leg => new LimbContact2D(leg, 0f, 1.8f, default))],
    };

    // Alternating tetrapod scuttle: Group A (Near1, Near3, Far2, Far4) and Group B (Near2, Near4, Far1, Far3)
    // alternate 50/50 between ground stance and high-arched swing. Travel = 2 * step / 0.5 = 0.64.
    private const float WalkDuration = .60f;
    private const float StepHalf = .16f;
    private const float Stride = StepHalf * 4f;

    private static readonly Track<Vector2f> StepGroupA = Track.Of<Vector2f>(
        new(0f, new(StepHalf, 0f)),
        new(WalkDuration * .5f, new(-StepHalf, 0f), Cubic(new(-StepHalf * .35f, .24f), new(StepHalf * .35f, .24f))),
        new(WalkDuration, new(StepHalf, 0f)));

    private static readonly Track<Vector2f> StepGroupB = Track.Of<Vector2f>(
        new(0f, new(-StepHalf, 0f), Cubic(new(-StepHalf * .35f, .24f), new(StepHalf * .35f, .24f))),
        new(WalkDuration * .5f, new(StepHalf, 0f)),
        new(WalkDuration, new(-StepHalf, 0f)));

    public static SkeletonClip2D Walk { get; } = new("spider-walk", WalkDuration, loop: true)
    {
        Joints =
        [
            new(Thorax,
                Move: Track.Of<Vector2f>(
                    new(0f, default), new(WalkDuration * .25f, new(0f, .028f)), new(WalkDuration * .5f, default),
                    new(WalkDuration * .75f, new(0f, .028f)), new(WalkDuration, default)),
                Turn: Track.Angle(new(0f, -.02f), new(WalkDuration * .5f, .02f), new(WalkDuration, -.02f))),
            new(Abdomen,
                Turn: Track.Angle(new(0f, .03f), new(WalkDuration * .5f, -.04f), new(WalkDuration, .03f))),
            new(NearFang,
                Turn: Track.Angle(new(0f, .04f), new(WalkDuration * .5f, -.05f), new(WalkDuration, .04f))),
            new(FarFang,
                Turn: Track.Angle(new(0f, -.04f), new(WalkDuration * .5f, .05f), new(WalkDuration, -.04f))),
        ],
        Limbs =
        [
            new(NearLeg1, StepGroupA),
            new(NearLeg3, StepGroupA),
            new(FarLeg2, StepGroupA),
            new(FarLeg4, StepGroupA),
            new(NearLeg2, StepGroupB),
            new(NearLeg4, StepGroupB),
            new(FarLeg1, StepGroupB),
            new(FarLeg3, StepGroupB),
        ],
        Contacts =
        [
            new(NearLeg1, 0f, WalkDuration * .5f, new(StepHalf, 0f)),
            new(NearLeg3, 0f, WalkDuration * .5f, new(StepHalf, 0f)),
            new(FarLeg2, 0f, WalkDuration * .5f, new(StepHalf, 0f)),
            new(FarLeg4, 0f, WalkDuration * .5f, new(StepHalf, 0f)),
            new(NearLeg2, WalkDuration * .5f, WalkDuration, new(Stride * .5f + StepHalf, 0f)),
            new(NearLeg4, WalkDuration * .5f, WalkDuration, new(Stride * .5f + StepHalf, 0f)),
            new(FarLeg1, WalkDuration * .5f, WalkDuration, new(Stride * .5f + StepHalf, 0f)),
            new(FarLeg3, WalkDuration * .5f, WalkDuration, new(Stride * .5f + StepHalf, 0f)),
        ],
        Travel = Track.Of<Vector2f>(new(0f, default), new(WalkDuration, new(Stride, 0f))),
    };

    /// <summary>Rears up with front legs raised and fangs flared, then lunges forward with a venomous bite.</summary>
    public static SkeletonClip2D Bite { get; } = new("spider-bite", .88f)
    {
        Joints =
        [
            new(Thorax,
                Move: new(Smooth,
                    new(0f, default),
                    new(.26f, new(-.16f, .16f)),
                    new(.32f, new(-.14f, .14f)),
                    new(.44f, new(.48f, -.10f)),
                    new(.56f, new(.42f, -.07f)),
                    new(.88f, default)),
                Turn: new(SmoothTurn,
                    new(0f, 0f),
                    new(.26f, .30f),
                    new(.32f, .28f),
                    new(.44f, -.12f),
                    new(.56f, -.08f),
                    new(.88f, 0f))),
            new(Abdomen,
                Turn: new(SmoothTurn,
                    new(0f, 0f),
                    new(.26f, -.18f),
                    new(.44f, .15f),
                    new(.60f, .06f),
                    new(.88f, 0f))),
            new(NearFang,
                Turn: Track.Angle(
                    new(0f, 0f), new(.26f, .64f), new(.34f, .68f), new(.44f, -.12f),
                    new(.56f, -.10f), new(.88f, 0f))),
            new(FarFang,
                Turn: Track.Angle(
                    new(0f, 0f), new(.26f, .54f), new(.34f, .58f), new(.44f, -.08f),
                    new(.56f, -.06f), new(.88f, 0f))),
        ],
        Limbs =
        [
            new(NearLeg1, new(Smooth,
                new(0f, default),
                new(.26f, new(-.16f, .86f)),
                new(.34f, new(.08f, .78f)),
                new(.45f, new(.38f, .14f)),
                new(.58f, new(.24f, 0f)),
                new(.88f, default))),
            new(FarLeg1, new(Smooth,
                new(0f, default),
                new(.26f, new(-.10f, .76f)),
                new(.34f, new(.12f, .68f)),
                new(.45f, new(.34f, .10f)),
                new(.58f, new(.20f, 0f)),
                new(.88f, default))),
            new(NearLeg2, new(Smooth,
                new(0f, default),
                new(.30f, default),
                new(.44f, new(.24f, .06f)),
                new(.56f, new(.22f, 0f)),
                new(.88f, default))),
            new(FarLeg2, new(Smooth,
                new(0f, default),
                new(.30f, default),
                new(.44f, new(.24f, .06f)),
                new(.56f, new(.22f, 0f)),
                new(.88f, default))),
        ],
        Contacts =
        [
            new(NearLeg3, 0f, .88f, default),
            new(NearLeg4, 0f, .88f, default),
            new(FarLeg3, 0f, .88f, default),
            new(FarLeg4, 0f, .88f, default),
        ],
        Markers = [new("strike", .34f), new("recover", .56f)],
    };

    public static SkeletonClip2D Hit { get; } = new("spider-hit", .3f)
    {
        Joints =
        [
            new(Thorax,
                Move: new(Smooth, new(0f, default), new(.1f, new(-.15f, .05f)), new(.3f, default)),
                Turn: new(SmoothTurn, new(0f, 0f), new(.1f, .22f), new(.3f, 0f))),
            new(Abdomen,
                Turn: new(SmoothTurn, new(0f, 0f), new(.12f, -.20f), new(.3f, 0f))),
        ],
        Limbs =
        [
            new(NearLeg1, new(Smooth, new(0f, default), new(.1f, new(-.08f, .22f)), new(.3f, default))),
            new(FarLeg1, new(Smooth, new(0f, default), new(.1f, new(-.06f, .16f)), new(.3f, default))),
        ],
    };

    public static SkeletonClip2D Death { get; } = new("spider-death", .65f)
    {
        Joints =
        [
            new(Thorax,
                Move: new(Smooth, new(0f, default), new(.15f, new(-.08f, .08f)), new(.45f, new(-.10f, -.36f)), new(.65f, new(-.10f, -.36f))),
                Turn: new(SmoothTurn, new(0f, 0f), new(.15f, .22f), new(.45f, -.18f), new(.65f, -.18f))),
            new(Abdomen,
                Turn: new(SmoothTurn, new(0f, 0f), new(.45f, -.28f), new(.65f, -.28f))),
        ],
        Limbs =
        [
            new(NearLeg1, new(Smooth, new(0f, default), new(.45f, new(-.32f, .44f)), new(.65f, new(-.32f, .44f)))),
            new(FarLeg1, new(Smooth, new(0f, default), new(.45f, new(-.28f, .38f)), new(.65f, new(-.28f, .38f)))),
            new(NearLeg2, new(Smooth, new(0f, default), new(.45f, new(-.10f, .28f)), new(.65f, new(-.10f, .28f)))),
            new(FarLeg2, new(Smooth, new(0f, default), new(.45f, new(-.08f, .24f)), new(.65f, new(-.08f, .24f)))),
            new(NearLeg3, new(Smooth, new(0f, default), new(.45f, new(.08f, .24f)), new(.65f, new(.08f, .24f)))),
            new(FarLeg3, new(Smooth, new(0f, default), new(.45f, new(.06f, .20f)), new(.65f, new(.06f, .20f)))),
            new(NearLeg4, new(Smooth, new(0f, default), new(.45f, new(.32f, .42f)), new(.65f, new(.32f, .42f)))),
            new(FarLeg4, new(Smooth, new(0f, default), new(.45f, new(.28f, .36f)), new(.65f, new(.28f, .36f)))),
        ],
    };

    public static ImmutableArray<SkeletonClip2D> All { get; } = [Idle, Walk, Bite, Hit, Death];
}
