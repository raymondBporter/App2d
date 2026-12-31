using App2d.Core.Animation;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Core.Library.Actors.Humanoids;

public static class ZombieClips
{
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Vector2f Slouch = new(.12f, -.06f), Near = new(.61f, .51f), Far = new(.61f, .74f);

    public static SkeletonClip2D Idle { get; } = Shamble(null);
    public static SkeletonClip2D Walk { get; } = Shamble(HumanoidClips.Walk);

    // Keep the human stride and foot contacts. The two hands sag at different heights in profile.
    private static SkeletonClip2D Shamble(SkeletonClip2D? gait)
    {
        var duration = gait?.Duration ?? 2.4f;
        Track<Vector2f> Sway(Vector2f start, Vector2f end) =>
            new(Smooth, new(0, start), new(duration / 2, end), new(duration, start));

        return new(gait is null ? "zombie-idle" : "zombie-walk", duration, loop: true)
        {
            Joints =
            [
                .. gait?.Joints ?? [],
                new(Chest, Move: Sway(Slouch, new(.16f, -.085f))),
                new(Head, Move: Sway(new(.095f, -.04f), new(.12f, -.075f))),
            ],
            Limbs =
            [
                .. gait?.Limbs.Where(track => track.Limb == LeftLeg || track.Limb == RightLeg) ?? [],
                new(LeftArm, Target: Sway(Near, new(.62f, .59f))),
                new(RightArm, Target: Sway(Far, new(.62f, .68f))),
            ],
            Contacts = gait?.Contacts ?? [],
            Travel = gait?.Travel,
        };
    }

    public static SkeletonClip2D Swipe { get; } = new("zombie-swipe", 1f)
    {
        Joints =
        [
            new(Chest, Move: new(Smooth, new(0, Slouch), new(.3f, new(.02f, -.04f)),
                new(.49f, new(.26f, -.12f)), new(.62f, new(.24f, -.14f)), new(1, Slouch))),
            new(Head, Move: Track.Constant(new Vector2f(.095f, -.04f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0, Near), new(.46f, new(.58f, .42f)), new(1, Near))),
            new(RightArm, Target: new(Smooth, new(0, Far), new(.3f, new(.41f, .91f)),
                new(.46f, new(.62f, .65f)), new(.62f, new(.54f, .36f)), new(1, Far))),
        ],
        Markers = [new("strike", .35f), new("recover", .63f)],
    };
}
