using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;
using static App2d.Core.Characters.Skeletons.PersonSkeleton;

namespace App2d.Cast;

/// <summary>The attacks and stances of the enemies built on the person skeleton. Values are changes from rest, in the skeleton's own units.</summary>
public static class EnemyClips
{
    private static readonly Interpolator<Vector2f, float> Straight = Interpolation.Default<Vector2f, float>();
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<float, float> StraightTurn = Interpolation.Linear<float>();
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.Linear<float>().WithProgress(Easingf.Smooth);

    public static SkeletonClip2D ClubCavemanSlam { get; } = new("club-caveman-slam", 1.8f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, -0.032f)), new(0.55f, new(-0.048f, -0.016f)), new(0.7f, new(-0.048f, -0.016f), Straight),
                    new(0.78f, new(0.064f, -0.176f)), new(0.95f, new(0.064f, -0.192f)), new(1.35f, new(0.064f, -0.192f)),
                    new(1.8f, new(-0.008f, -0.032f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.55f, new(-0.1608f, -0.0202f)),
                    new(0.7f, new(-0.1796f, -0.0253f), Straight), new(0.78f, new(0.2531f, -0.0513f)),
                    new(0.95f, new(0.265f, -0.0565f)), new(1.35f, new(0.265f, -0.0565f)), new(1.8f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.55f, 0.25f), new(0.7f, 0.28f, StraightTurn), new(0.78f, -0.4f), new(0.95f, -0.42f), new(1.35f, -0.42f),
                    new(1.8f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.55f, new(0.0076f, -0.0001f)),
                    new(0.7f, new(0.0114f, -0.0002f), Straight), new(0.78f, new(-0.0455f, -0.0027f)),
                    new(0.95f, new(-0.053f, -0.0037f)), new(1.35f, new(-0.053f, -0.0037f)),
                    new(1.8f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder,
                Turn: new(SmoothTurn,
                    new(0f, 0.33f), new(0.55f, 2.15f), new(0.7f, 2.27f, StraightTurn), new(0.78f, -0.5f), new(0.95f, -0.63f), new(1.35f, -0.63f),
                    new(1.8f, 0.33f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.55f, new(-0.0444f, 0.1892f)), new(0.7f, new(-0.0363f, 0.194f), Straight),
                    new(0.78f, new(-0.0584f, 0.2037f)), new(0.95f, new(-0.0678f, 0.1951f)), new(1.35f, new(-0.0678f, 0.1951f)),
                    new(1.8f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0138f, 0.0317f)), new(0.55f, new(0.3195f, 0.291f)), new(0.7f, new(0.2908f, 0.223f), Straight),
                    new(0.78f, new(0.3858f, 0.6457f)), new(0.95f, new(0.3978f, 0.6872f)), new(1.35f, new(0.3978f, 0.6872f)),
                    new(1.8f, new(0.0138f, 0.0317f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.4189f, 0f, 0f)), new(0.55f, new(0.733f, -0.2443f, 0f)), new(0.7f, new(0.733f, -0.2443f, 0f)),
                new(0.78f, new(0.3142f, 0f, 0f)), new(1.35f, new(0.3142f, 0f, 0f)), new(1.8f, new(0.4189f, 0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.8f, new(-0.112f, 0f)), new(RightLeg, 0f, 1.8f, new(0.112f, 0f))],
        Markers = [new("windup", 0.1f), new("strike", 0.78f), new("recover", 0.95f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.5f, "determined"), new(0.78f, "angry")))],
    };

    public static SkeletonClip2D HammerSlam { get; } = new("person-hammer-slam", 1.5f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, -0.032f)), new(0.55f, new(-0.048f, -0.016f)), new(0.7f, new(-0.048f, -0.016f), Straight),
                    new(0.78f, new(0.064f, -0.176f)), new(0.95f, new(0.064f, -0.192f)), new(1.5f, new(-0.008f, -0.032f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.55f, new(-0.1608f, -0.0202f)),
                    new(0.7f, new(-0.1796f, -0.0253f), Straight), new(0.78f, new(0.2531f, -0.0513f)),
                    new(0.95f, new(0.265f, -0.0565f)), new(1.5f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.55f, 0.25f), new(0.7f, 0.28f, StraightTurn), new(0.78f, -0.4f), new(0.95f, -0.42f), new(1.5f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.55f, new(0.0076f, -0.0001f)),
                    new(0.7f, new(0.0114f, -0.0002f), Straight), new(0.78f, new(-0.0455f, -0.0027f)),
                    new(0.95f, new(-0.053f, -0.0037f)), new(1.5f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder,
                Turn: new(SmoothTurn,
                    new(0f, 0.33f), new(0.55f, 2.15f), new(0.7f, 2.27f, StraightTurn), new(0.78f, -0.5f), new(0.95f, -0.63f), new(1.5f, 0.33f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.55f, new(-0.0444f, 0.1892f)), new(0.7f, new(-0.0363f, 0.194f), Straight),
                    new(0.78f, new(-0.0584f, 0.2037f)), new(0.95f, new(-0.0678f, 0.1951f)), new(1.5f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0138f, 0.0317f)), new(0.55f, new(0.3195f, 0.291f)), new(0.7f, new(0.2908f, 0.223f), Straight),
                    new(0.78f, new(0.3858f, 0.6457f)), new(0.95f, new(0.3978f, 0.6872f)), new(1.5f, new(0.0138f, 0.0317f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.4189f, 0f, 0f)), new(0.55f, new(0.733f, -0.2443f, 0f)), new(0.7f, new(0.733f, -0.2443f, 0f)),
                new(0.78f, new(0.3142f, 0f, 0f)), new(0.95f, new(0.3142f, 0f, 0f)), new(1.5f, new(0.4189f, 0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.5f, new(-0.112f, 0f)), new(RightLeg, 0f, 1.5f, new(0.112f, 0f))],
        Markers = [new("windup", 0.1f), new("strike", 0.78f), new("recover", 0.95f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.5f, "determined"), new(0.78f, "angry")))],
    };

    public static SkeletonClip2D PistolShot { get; } = new("person-pistol-shot", 1.1f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, -0.032f)), new(0.35f, new(-0.016f, -0.024f)), new(0.6f, new(-0.016f, -0.028f), Straight),
                    new(0.85f, new(-0.016f, -0.024f)), new(1.1f, new(-0.008f, -0.032f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.35f, new(0f, 0f)), new(0.6f, new(0f, 0f), Straight),
                    new(0.63f, new(-0.039f, -0.0012f)), new(0.85f, new(0f, 0f)), new(1.1f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.35f, 0f), new(0.6f, 0f, StraightTurn), new(0.63f, 0.06f), new(0.85f, 0f), new(1.1f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.6f, new(-0.0076f, -0.0001f), Straight), new(0.63f, new(-0.019f, -0.0005f)),
                    new(0.85f, new(-0.0076f, -0.0001f)), new(1.1f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder,
                Turn: new(SmoothTurn,
                    new(0f, 0.03f), new(0.35f, 0f), new(0.6f, 0f, StraightTurn), new(0.63f, 0.32f), new(0.85f, 0f), new(1.1f, 0.03f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.35f, new(-0.01f, 0.05f)), new(0.6f, new(-0.01f, 0.05f), Straight),
                    new(0.63f, new(-0.056f, 0.0505f)), new(0.85f, new(-0.01f, 0.05f)), new(1.1f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.05f, 0.065f)), new(0.35f, new(0.615f, 0.63f)), new(0.6f, new(0.615f, 0.63f), Straight),
                    new(0.63f, new(0.4715f, 0.4497f)), new(0.85f, new(0.615f, 0.63f)), new(1.1f, new(0.05f, 0.065f)))),
        ],
        Mounts =
        [
            new(GunHand, Track.Of<Vector3f>(
                new(0f, new(-0.2094f, 0.1745f, 0f)), new(0.58f, new(-0.2094f, 0.1745f, 0f)), new(0.65f, new(-0.4538f, 0.2443f, 0f)),
                new(1.1f, new(-0.2094f, 0.1745f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.1f, new(-0.052f, 0f)), new(RightLeg, 0f, 1.1f, new(0.052f, 0f))],
        Markers = [new("fire", 0.6f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.6f, "determined"), new(0.85f, "focused")))],
    };

    public static SkeletonClip2D Thrust { get; } = new("person-thrust", 0.9f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.32f, new(-0.032f, -0.024f)), new(0.42f, new(0.072f, -0.04f), Straight),
                    new(0.58f, new(0.072f, -0.04f)), new(0.9f, new(0f, 0f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(0.32f, 0.14f), new(0.42f, -0.16f, StraightTurn), new(0.58f, -0.16f), new(0.9f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.32f, new(0.12f, 0.1f)), new(0.42f, new(-0.18f, 0.12f), Straight), new(0.58f, new(-0.18f, 0.12f)),
                    new(0.9f, new(0f, 0f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.32f, new(-0.33f, 0.35f)), new(0.42f, new(0.57f, 0.5f), Straight), new(0.58f, new(0.57f, 0.5f)),
                    new(0.9f, new(0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.9f, new(0f, 0f)), new(RightLeg, 0f, 0.9f, new(0f, 0f))],
        Markers = [new("windup", 0.05f), new("strike", 0.4f), new("recover", 0.58f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.36f, "determined"), new(0.7f, "focused")))],
    };

    public static SkeletonClip2D RockThrowerThrow { get; } = new("rock-thrower-throw", 1.85f)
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
        Markers = [new("search", 0.15f), new("lift", 0.55f), new("aim", 0.8f), new("release", 1.14f), new("recover", 1.3f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.8f, "determined"), new(1.14f, "angry")))],
    };

    public static SkeletonClip2D ShieldDefenderBash { get; } = new("shield-defender-bash", 1.4f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.45f, new(-0.028f, -0.032f)), new(0.55f, new(0.048f, -0.048f)), new(0.7f, new(0.048f, -0.048f)),
                    new(1.4f, new(0f, 0f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(0.45f, 0.1f), new(0.55f, -0.16f), new(0.7f, -0.16f), new(1.4f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.5f, 0.12f)), new(0.25f, new(-0.35f, 0.22f)), new(0.45f, new(-0.35f, 0.22f)), new(0.55f, new(0.78f, 0.3f)),
                    new(0.7f, new(0.78f, 0.3f)), new(0.95f, new(-0.25f, 0.12f)), new(1.2f, new(-0.25f, 0.12f)), new(1.4f, new(0.5f, 0.12f)))),
            new(RightArm,
                Target: new(Smooth, new(0f, new(0f, 0f)), new(0.45f, new(0.1f, 0.15f)), new(0.55f, new(0.15f, 0.2f)), new(1.4f, new(0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.4f, new(0f, 0f)), new(RightLeg, 0f, 1.4f, new(0f, 0f))],
        Markers = [new("pullback", 0.2f), new("strike", 0.55f), new("recover", 0.7f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.45f, "determined"), new(0.55f, "angry")))],
    };

    public static SkeletonClip2D ShieldDefenderIdle { get; } = new("shield-defender-idle", 2f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(0f, -0.0096f)), new(2f, new(0f, 0f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(1f, 0.018f), new(2f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(0.5f, 0.12f)), new(2f, new(0.5f, 0.12f)))),
            new(RightArm, Target: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(0.01f, 0.02f)), new(2f, new(0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 2f, new(0f, 0f)), new(RightLeg, 0f, 2f, new(0f, 0f))],
    };

    public static SkeletonClip2D ShieldDefenderWalk { get; } = new("shield-defender-walk", 1.2f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.02f)), new(0.075f, new(0f, -0.0158f)), new(0.225f, new(0f, 0.0046f)), new(0.3f, new(0f, 0.0088f)),
                    new(0.375f, new(0f, 0.0046f)), new(0.525f, new(0f, -0.0158f)), new(0.6f, new(0f, -0.02f)), new(0.675f, new(0f, -0.0158f)),
                    new(0.825f, new(0f, 0.0046f)), new(0.9f, new(0f, 0.0088f)), new(0.975f, new(0f, 0.0046f)), new(1.125f, new(0f, -0.0158f)),
                    new(1.2f, new(0f, -0.02f)))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(0.5f, 0.12f)), new(1.2f, new(0.5f, 0.12f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f)), new(0.075f, new(-0.1078f, 0.0141f)), new(0.15f, new(-0.0875f, 0.048f)),
                    new(0.225f, new(-0.0484f, 0.0819f)), new(0.3f, new(0f, 0.096f)), new(0.375f, new(0.0484f, 0.0819f)),
                    new(0.45f, new(0.0875f, 0.048f)), new(0.525f, new(0.1078f, 0.0141f)), new(0.6f, new(0.1f, 0f)), new(1.2f, new(-0.1f, 0f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.21f, 0.04f)), new(0.075f, new(-0.1963f, 0.04f)), new(0.15f, new(-0.1573f, 0.04f)),
                    new(0.225f, new(-0.0989f, 0.04f)), new(0.375f, new(0.0389f, 0.04f)), new(0.45f, new(0.0973f, 0.04f)),
                    new(0.525f, new(0.1363f, 0.04f)), new(0.6f, new(0.15f, 0.04f)), new(0.675f, new(0.1363f, 0.04f)), new(0.75f, new(0.0973f, 0.04f)),
                    new(0.825f, new(0.0389f, 0.04f)), new(0.975f, new(-0.0989f, 0.04f)), new(1.05f, new(-0.1573f, 0.04f)),
                    new(1.125f, new(-0.1963f, 0.04f)), new(1.2f, new(-0.21f, 0.04f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0f)), new(0.6f, new(-0.1f, 0f)), new(0.675f, new(-0.1078f, 0.0141f)), new(0.75f, new(-0.0875f, 0.048f)),
                    new(0.825f, new(-0.0484f, 0.0819f)), new(0.9f, new(0f, 0.096f)), new(0.975f, new(0.0484f, 0.0819f)),
                    new(1.05f, new(0.0875f, 0.048f)), new(1.125f, new(0.1078f, 0.0141f)), new(1.2f, new(0.1f, 0f)))),
        ],
        Contacts = [new(RightLeg, 0f, 0.6f, new(0.1f, 0f)), new(LeftLeg, 0.6f, 1.2f, new(0.3f, 0f))],
        Travel = Track.Of<Vector2f>(
            new(0f, new(0f, 0f)), new(1.2f, new(0.4f, 0f))),
    };
}
