using App2d.Core.Animation;
using static App2d.Core.Library.Quadrupeds.QuadrupedSkeleton;

namespace App2d.Core.Library.Quadrupeds;

/// <summary>The wolf strikes with its jaws while the shared paw rig handles the ground.</summary>
public static class WolfClips
{
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);

    public static SkeletonClip2D Snap { get; } = new("wolf-snap", .64f)
    {
        Joints =
        [
            new(Body, Move: new(Smooth, new(0, default), new(.16f, new(-.1f, -.125f)),
                new(.3f, new(.18f, -.07f)), new(.4f, new(.13f, -.1f)), new(.64f, default))),
            new(Head, Move: new(Smooth, new(0, default), new(.16f, new(-.04f, .04f)),
                new(.32f, new(.11f, -.025f)), new(.64f, default)),
                Turn: Track.Angle(new(0, 0), new(.19f, .19f), new(.33f, -.16f), new(.64f, 0))),
            new(Jaw, Turn: Track.Angle(new(0, 0), new(.14f, -.24f), new(.23f, -.86f), new(.33f, 0), new(.64f, 0))),
            new(Tail, Turn: Track.Angle(new(0, 0), new(.2f, -.43f), new(.4f, .13f), new(.64f, 0))),
        ],
        Limbs =
        [
            new(NearFront, Target: new(Smooth, new(0, default), new(.18f, new(.08f, .22f)),
                new(.31f, new(.36f, 0)), new(.47f, new(.18f, .075f)), new(.64f, default))),
        ],
        Contacts = [new(FarHind, 0, .64f, default), new(NearHind, 0, .64f, default), new(FarFront, 0, .64f, default)],
        Markers = [new("strike", .23f), new("recover", .39f)],
    };

    public static SkeletonClip2D LeapingBite { get; } = CreateLeapingBite();

    private static SkeletonClip2D CreateLeapingBite()
    {
        var leap = QuadrupedClips.Pounce;
        var takeoff = leap.Marker("takeoff")!.Value;
        var strike = leap.Marker("strike")!.Value;
        var land = leap.Marker("land")!.Value;
        return new("wolf-leaping-bite", leap.Duration)
        {
            Joints =
            [
                .. leap.Joints,
                new(Jaw, Turn: Track.Angle(new(0, 0), new(takeoff, -.15f), new(strike, -.87f), new(land, 0))),
                new(Tail, Turn: Track.Angle(new(0, 0), new(takeoff, -.32f), new(strike, -.52f), new(land, .13f), new(leap.Duration, 0))),
            ],
            Limbs = leap.Limbs,
            Contacts = leap.Contacts,
            Markers = leap.Markers,
        };
    }
}
