using App2d.Core.Animation;
using static App2d.Core.Library.Actors.Toads.ToadSkeleton;

namespace App2d.Core.Library.Actors.Toads;

public static class ToadClips
{
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);

    public static SkeletonClip2D Idle { get; } = new("toad-idle", 1.8f, loop: true)
    {
        Joints =
        [
            new(Trunk, Move: new(Smooth, new(0, default), new(.9f, new(0, .042f)), new(1.8f, default))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.9f, .04f), new(1.8f, 0))),
            new(Jaw, Move: new(Smooth, new(0, default), new(.82f, new(0, -.035f)), new(1.8f, default))),
        ],
    };

    // Physics supplies the arc. Limb targets move relative to the feet origin throughout the jump.
    private static readonly Track<Vector2f> Kick = new(Smooth, new(0, default), new(.26f, default),
        new(.38f, new(-1.23f, -.24f)), new(.5f, new(-1.06f, -.08f)), new(.64f, new(.13f, .18f)), new(.7f, default));
    private static readonly Track<Vector2f> Reach = new(Smooth, new(0, default), new(.21f, default),
        new(.36f, new(.47f, .84f)), new(.49f, new(.56f, .65f)), new(.62f, new(.38f, .11f)), new(.7f, default));
    private static readonly Track<float> Extend = Track.Angle(new(0, 0), new(.26f, 0), new(.39f, -2.48f),
        new(.49f, -2.56f), new(.61f, -.45f), new(.7f, 0));

    public static SkeletonClip2D Hop { get; } = new("toad-hop", .97f)
    {
        Joints =
        [
            new(Trunk, Move: new(Smooth, new(0, default), new(.21f, new(-.1f, -.145f)), new(.31f, new(0, .07f)),
                new(.62f, default), new(.74f, new(.066f, -.148f)), new(.97f, default)),
                Turn: Track.Angle(new(0, 0), new(.21f, -.07f), new(.35f, .28f), new(.54f, 0), new(.67f, -.18f), new(.78f, 0))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.21f, .11f), new(.39f, -.06f), new(.64f, .11f), new(.8f, 0))),
            new(Jaw, Turn: Track.Angle(new(0, 0), new(.29f, 0), new(.49f, -.18f), new(.68f, 0))),
            new(Heel, Turn: Extend), new(FarHeel, Turn: Extend),
        ],
        Limbs = [new(Hind, Kick), new(FarHind, Kick), new(Front, Reach), new(FarFront, Reach)],
        Markers = [new("takeoff", .26f), new("strike", .53f), new("land", .7f), new("recover", .79f)],
    };

    public static SkeletonClip2D Hit { get; } = new("toad-hit", .3f)
    {
        Joints =
        [
            new(Trunk, Move: new(Smooth, new(0, default), new(.1f, new(-.16f, 0)), new(.3f, default))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.1f, .2f), new(.3f, 0))),
        ],
    };

    public static SkeletonClip2D Death { get; } = new("toad-death", .6f)
    {
        Joints =
        [
            new(Trunk, Move: new(Smooth, new(0, default), new(.12f, new(-.1f, .09f)), new(.36f, new(-.12f, -.19f)))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.12f, .16f), new(.38f, -.37f))),
        ],
        Limbs =
        [
            new(Front, new(Smooth, new(0, default), new(.38f, new(.5f, 0)))),
            new(FarFront, new(Smooth, new(0, default), new(.38f, new(.5f, 0)))),
        ],
    };
}
