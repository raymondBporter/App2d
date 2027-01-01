using App2d.Core.Animation;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;

namespace App2d.Core.Library.Actors.Quadrupeds;

public static partial class QuadrupedClips
{
    // Lift the snout as the lower jaw drops, then drive both forward to snap shut.
    public static SkeletonClip2D Chomp { get; } = new("alligator-chomp", .86f)
    {
        Joints =
        [
            new(Body, Move: new(Smooth, new(0, default), new(.29f, new(-.09f, -.055f)),
                new(.43f, new(.19f, -.09f)), new(.56f, new(.16f, -.08f)), new(.86f, default))),
            new(Head, Move: new(Smooth, new(0, default), new(.29f, new(-.04f, .1f)),
                new(.43f, new(.13f, .02f)), new(.86f, default)),
                Turn: new(SmoothTurn, new(0, 0), new(.3f, .33f), new(.46f, -.04f), new(.86f, 0))),
            new(Jaw, Turn: new(SmoothTurn, new(0, 0), new(.29f, -.74f), new(.33f, -.74f),
                new(.45f, 0), new(.86f, 0))),
            new(Tail, Turn: Track.Angle(new(0, 0), new(.3f, -.14f), new(.48f, .06f), new(.86f, 0))),
        ],
        Contacts = [new(FarHind, 0, .86f, default), new(NearHind, 0, .86f, default),
            new(FarFront, 0, .86f, default), new(NearFront, 0, .86f, default)],
        Markers = [new("strike", .36f), new("recover", .52f)],
    };
}
