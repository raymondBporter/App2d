using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Simulation.Player;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Cast.Clips;

public static partial class HumanoidClips
{
    private const float BowReleaseTime = .68f;
    private const float CrossbowDrawTime = .68f;
    private const float ThrowGrab = .35f, ThrowRelease = 1.14f;

    // The charging pose stops on full draw. The shot follows the same arm curves through release and recovery.
    public static SkeletonClip2D BowDraw { get; } = new("humanoid-bow-draw", BowReleaseTime)
    {
        Limbs =
        [
            new(RightArm, Target: Track.Of<Vector2f>(new(0, new(.08f, .12f)), new(.24f, new(.615f, .63f)),
                new(.73f, new(.615f, .63f)), new(1.1f, new(.08f, .12f)))),
            new(LeftArm, Target: Track.Of<Vector2f>(new(0, new(.02f, .12f)), new(.24f, new(.47f, .56f)),
                new(.66f, new(.04f, .64f)), new(.73f, new(-.08f, .64f)), new(1.1f, new(.02f, .12f))))
        ],
        AttachmentStates = [PersonFace.State(Track.Constant("focused")), WeaponParts.BowDraw(BowReleaseTime, release: false)]
    };

    public static SkeletonClip2D BowDrawAndShoot { get; } = new("humanoid-bow-draw-shoot", 1.1f)
    {
        Limbs = BowDraw.Limbs,
        Markers = [new("release", BowReleaseTime)],
        AttachmentStates = [PersonFace.State(Track.Constant("focused")), WeaponParts.BowDraw(BowReleaseTime, release: true)]
    };

    public static SkeletonClip2D BowShot { get; } = new("humanoid-bow-shot", 0.2f)
    {
        Joints =
        [
            new(Chest,
                Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.03f, new(-0.039f, -0.0012f), Smooth), new(0.2f, new(0f, 0f))),
                Turn: Track.Angle(new(0f, 0f), new(0.03f, 0.06f, SmoothTurn), new(0.2f, 0f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0076f, -0.0001f)), new(0.03f, new(-0.019f, -0.0005f), Smooth),
                    new(0.2f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder, Turn: Track.Angle(new(0f, 0f), new(0.03f, 0.32f, SmoothTurn), new(0.2f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(.04f, .64f)), new(.03f, new(-.08f, .64f), Smooth), new(.2f, new(.15f, .38f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.615f, 0.63f)), new(0.03f, new(0.4715f, 0.4497f), Smooth), new(0.2f, new(0.615f, 0.63f)))),
        ],
        Mounts =
        [
            new(BowHand, Track.Of<Vector3f>(
                new(0f, new(-0.2094f, 0.1745f, 0f)), new(0.03f, new(-0.4538f, 0.2443f, 0f)), new(0.2f, new(-0.2094f, 0.1745f, 0f)))),
        ],
        Markers = [new("release", 0f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "determined"), new(0.14f, "focused")))],
    };

    public static SkeletonClip2D BowWallShot { get; } = new("humanoid-bow-wall-shot", 0.3f)
    {
        Joints =
        [
            new(Hips, Move: Track.Of<Vector2f>(new(0f, new(-0.08f, -0.16f)), new(0.3f, new(-0.08f, -0.16f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0519f, -0.0021f)), new(0.03f, new(-0.0843f, -0.0055f), Smooth),
                    new(0.3f, new(-0.0519f, -0.0021f))),
                Turn: Track.Angle(new(0f, 0.08f), new(0.03f, 0.13f, SmoothTurn), new(0.3f, 0.08f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0076f, -0.0001f)), new(0.03f, new(-0.0076f, -0.0001f), Smooth),
                    new(0.3f, new(0.0076f, -0.0001f)))),
            new(RightShoulder, Turn: Track.Angle(new(0f, -0.08f), new(0.03f, 0.27f, SmoothTurn), new(0.3f, -0.08f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: Track.Of<Vector2f>(new(0f, new(-0.0877f, 0.5952f)), new(0.3f, new(-0.0877f, 0.5952f)))),
            new(LeftLeg, Target: Track.Of<Vector2f>(new(0f, new(-0.192f, 0.284f)), new(0.3f, new(-0.192f, 0.284f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.615f, 0.63f)), new(0.03f, new(0.4528f, 0.4567f), Smooth), new(0.3f, new(0.615f, 0.63f)))),
            new(RightLeg, Target: Track.Of<Vector2f>(new(0f, new(-0.192f, 0.028f)), new(0.3f, new(-0.192f, 0.028f)))),
        ],
        Mounts =
        [
            new(BowHand, Track.Of<Vector3f>(
                new(0f, new(-0.2094f, 0.1745f, 0f)), new(0.03f, new(-0.4538f, 0.2443f, 0f)), new(0.3f, new(-0.2094f, 0.1745f, 0f)))),
        ],
        Markers = [new("release", 0f)],
        AttachmentStates = [PersonFace.State(Track.Constant("determined"))],
    };

    // Unsheathe -> grab string & cock back -> dip to bolt quiver & load rail -> shoulder & aim level.
    public static SkeletonClip2D CrossbowDraw { get; } = new("humanoid-crossbow-draw", CrossbowDrawTime)
    {
        Joints =
        [
            new(Chest, Turn: new(SmoothTurn,
                new(0f, -0.04f), new(0.14f, -0.02f), new(0.28f, 0.04f), new(0.36f, 0.06f),
                new(0.48f, -0.02f), new(0.54f, -0.03f), new(CrossbowDrawTime, -0.03f))),
            new(Head, Move: new(Smooth,
                new(0f, Vector2f.Zero), new(0.36f, new(-0.01f, -0.004f)),
                new(0.54f, new(0.02f, -0.005f)), new(CrossbowDrawTime, new(0.02f, -0.005f)))),
            new(RightShoulder, Turn: new(SmoothTurn,
                new(0f, -0.45f), new(0.14f, -0.18f), new(0.36f, -0.12f),
                new(0.48f, -0.05f), new(0.54f, -0.02f), new(CrossbowDrawTime, 0f))),
        ],
        Limbs =
        [
            new(RightArm, Target: new(Smooth,
                new(0f, new(-0.12f, 0.42f)), new(0.14f, new(0.20f, 0.44f)), new(0.26f, new(0.18f, 0.44f)),
                new(0.36f, new(0.20f, 0.47f)), new(0.54f, new(0.22f, 0.56f)), new(CrossbowDrawTime, new(0.22f, 0.57f)))),
            new(LeftArm, Target: new(Smooth,
                new(0f, new(0.14f, 0.24f)), new(0.14f, new(0.58f, 0.45f)), new(0.26f, new(0.44f, 0.50f)),
                new(0.36f, new(0.28f, 0.54f)), new(0.45f, new(0.08f, 0.30f)), new(0.54f, new(0.46f, 0.62f)),
                new(CrossbowDrawTime, new(0.55f, 0.55f)))),
        ],
        AttachmentStates =
        [
            PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.14f, "strained"), new(0.38f, "focused"), new(0.54f, "determined"))),
            WeaponParts.CrossbowDrawTrack(CrossbowDrawTime),
        ]
    };

    public static SkeletonClip2D CrossbowShot { get; } = new("humanoid-crossbow-shot", 0.24f)
    {
        Joints =
        [
            new(Chest,
                Move: Track.Of<Vector2f>(new(0f, Vector2f.Zero), new(0.04f, new(-0.045f, -0.002f), Smooth), new(0.24f, Vector2f.Zero)),
                Turn: Track.Angle(new(0f, -0.03f), new(0.04f, 0.05f, SmoothTurn), new(0.14f, 0f), new(0.24f, 0f))),
            new(Head,
                Move: Track.Of<Vector2f>(new(0f, new(0.02f, -0.005f)), new(0.04f, new(-0.015f, -0.002f), Smooth), new(0.24f, Vector2f.Zero))),
            new(RightShoulder, Turn: Track.Angle(new(0f, 0f), new(0.04f, 0.20f, SmoothTurn), new(0.14f, 0.03f), new(0.24f, -0.05f))),
        ],
        Limbs =
        [
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.22f, 0.57f)), new(0.04f, new(0.14f, 0.60f), Smooth),
                    new(0.14f, new(0.24f, 0.52f), Smooth), new(0.24f, new(0.22f, 0.44f)))),
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.55f, 0.55f)), new(0.04f, new(0.46f, 0.62f), Smooth),
                    new(0.14f, new(0.50f, 0.48f), Smooth), new(0.24f, new(0.44f, 0.38f)))),
        ],
        Mounts =
        [
            new(BowHand, Track.Of<Vector3f>(
                new(0f, Vector3f.Zero), new(0.04f, new(-0.18f, 0.08f, 0f)), new(0.24f, Vector3f.Zero))),
        ],
        Markers = [new("release", 0f)],
        AttachmentStates =
        [
            PersonFace.State(Track.Held<string>(new(0f, "determined"), new(0.14f, "focused"))),
            new("crossbow", Track.Constant("rest")),
        ],
    };

    public static SkeletonClip2D CrossbowWallShot { get; } = new("humanoid-crossbow-wall-shot", 0.28f)
    {
        Joints =
        [
            new(Hips, Move: Track.Of<Vector2f>(new(0f, new(-0.08f, -0.16f)), new(0.28f, new(-0.08f, -0.16f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0519f, -0.0021f)), new(0.04f, new(-0.0843f, -0.0055f), Smooth),
                    new(0.28f, new(-0.0519f, -0.0021f))),
                Turn: Track.Angle(new(0f, 0.08f), new(0.04f, 0.13f, SmoothTurn), new(0.28f, 0.08f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0076f, -0.0001f)), new(0.04f, new(-0.0076f, -0.0001f), Smooth),
                    new(0.28f, new(0.0076f, -0.0001f)))),
            new(RightShoulder, Turn: Track.Angle(new(0f, -0.08f), new(0.04f, 0.18f, SmoothTurn), new(0.28f, -0.08f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: Track.Of<Vector2f>(new(0f, new(-0.0877f, 0.5952f)), new(0.28f, new(-0.0877f, 0.5952f)))),
            new(LeftLeg, Target: Track.Of<Vector2f>(new(0f, new(-0.192f, 0.284f)), new(0.28f, new(-0.192f, 0.284f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.36f, 0.58f)), new(0.04f, new(0.25f, 0.62f), Smooth), new(0.28f, new(0.36f, 0.58f)))),
            new(RightLeg, Target: Track.Of<Vector2f>(new(0f, new(-0.192f, 0.028f)), new(0.28f, new(-0.192f, 0.028f)))),
        ],
        Mounts =
        [
            new(BowHand, Track.Of<Vector3f>(
                new(0f, Vector3f.Zero), new(0.04f, new(-0.18f, 0.08f, 0f)), new(0.28f, Vector3f.Zero))),
        ],
        Markers = [new("release", 0f)],
        AttachmentStates =
        [
            PersonFace.State(Track.Constant("determined")),
            WeaponParts.CrossbowWallShotTrack(),
        ],
    };

    public static SkeletonClip2D EnergyBlast { get; } = new(HeroCombat.EnergyBlast, .6f)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, Vector2f.Zero), new(.42f, new(-.05f, -.07f)), new(.6f, new(.04f, -.03f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(.42f, .14f), new(.6f, -.16f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(.12f, .25f)), new(.42f, new(.21f, .54f)), new(.6f, new(.41f, .49f)))),
            new(RightArm, Target: new(Smooth, new(0f, new(.10f, .23f)), new(.42f, new(.10f, .46f)), new(.6f, new(.64f, .54f)))),
        ],
        Contacts = [new(LeftLeg, 0f, .6f, new(-.052f, 0f)), new(RightLeg, 0f, .6f, new(.052f, 0f))],
        Markers = [new("release", .6f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(.49f, "determined")))],
    };

    public static SkeletonClip2D OverheadThrow { get; } = new("humanoid-overhead-throw", 1.85f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, -0.032f)), new(0.8f, new(0f, 0f)), new(1.05f, new(0f, 0f), Straight), new(1.14f, new(0.064f, -0.064f)),
                    new(1.3f, new(0.064f, -0.064f)), new(1.85f, new(-0.008f, -0.032f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.8f, new(0f, 0f)), new(1.05f, new(0f, 0f), Straight),
                    new(1.14f, new(0.2531f, -0.0513f)), new(1.3f, new(0.265f, -0.0565f)), new(1.85f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.8f, 0f), new(1.05f, 0f, StraightTurn), new(1.14f, -0.28f), new(1.3f, -0.28f), new(1.85f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.8f, new(0f, 0f)), new(1.05f, new(0f, 0f), Straight),
                    new(1.14f, new(-0.0455f, -0.0027f)), new(1.3f, new(-0.053f, -0.0037f)),
                    new(1.85f, new(-0.0076f, -0.0001f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.8f, new(0.03f, 1.5f)), new(1.05f, new(0.03f, 1.5f), Straight),
                    new(1.14f, new(-0.0584f, 0.2037f)), new(1.3f, new(-0.0678f, 0.1951f)), new(1.85f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0138f, 0.0317f)), new(0.35f, new(-0.32f, -0.18f)), new(0.8f, new(-0.03f, 1.5f)),
                    new(1.05f, new(-0.03f, 1.5f), Straight), new(1.14f, new(0.3858f, 0.6457f)), new(1.3f, new(0.3978f, 0.6872f)),
                    new(1.85f, new(0.0138f, 0.0317f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.85f, new(-0.112f, 0f)), new(RightLeg, 0f, 1.85f, new(0.112f, 0f))],
        Markers = [new("search", 0.15f), new("grab", ThrowGrab), new("lift", 0.55f), new("aim", 0.8f), new("release", ThrowRelease), new("recover", 1.3f)],
        AttachmentStates =
        [
            PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.8f, "determined"), new(ThrowRelease, "angry"))),
            new(ThrownItem.Slot, Track.Held<string>(new(0, ""), new(ThrowGrab, ThrownItem.Held), new(ThrowRelease, "")))
        ],
    };
}
