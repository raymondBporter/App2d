using App2d.Core.Animation;
using System.Collections.Immutable;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Cast.Skeletons;

/// <summary>Shared animations, for <see cref="PersonSkeleton"/>: movement, reactions and drawing a bow. Values are changes from rest, in the skeleton's own units.</summary>
public static class PersonClips
{
    private static readonly Interpolator<Vector2f, float> Straight = Interpolation.Default<Vector2f, float>();
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<Vector2f, float> Sine = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.SineInOut);
    private static readonly Interpolator<float, float> StraightTurn = Interpolation.ShortestAngle<float>();
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<Vector3f, float> StraightOrient = Interpolation.Default<Vector3f, float>();
    private static readonly Interpolator<Vector3f, float> SmoothOrient = Interpolation.Default<Vector3f, float>().WithProgress(Easingf.Smooth);

    private static Interpolator<Vector2f, float> Cubic(Vector2f c1, Vector2f c2) => Interpolation.Cubic(c1, c2);

    private const float BowReleaseTime = .68f;
    // The charging pose stops on full draw. The shot follows the same arm curves through release and recovery.
    public static SkeletonClip2D BowDraw { get; } = new("bow-draw", BowReleaseTime)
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

    public static SkeletonClip2D BowAttack { get; } = new("archer-draw-release", 1.1f)
    {
        Limbs = BowDraw.Limbs,
        Markers = [new("release", BowReleaseTime)],
        AttachmentStates = [PersonFace.State(Track.Constant("focused")), WeaponParts.BowDraw(BowReleaseTime, release: true)]
    };

    private const float CrossbowDrawTime = .68f;
    // Unsheathe -> grab string & cock back -> dip to bolt quiver & load rail -> shoulder & aim level.
    public static SkeletonClip2D CrossbowDraw { get; } = new("crossbow-draw", CrossbowDrawTime)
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

    public static SkeletonClip2D PersonDeath { get; } = new("person-death", 1.1f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.036f, -0.02f), Straight), new(0.0167f, new(-0.104f, -0.048f), Straight), new(0.075f, new(-0.128f, -0.064f)),
                    new(0.25f, new(-0.16f, -0.16f)), new(0.75f, new(-0.224f, -0.648f)), new(1.1f, new(-0.24f, -0.632f))),
                Turn: new(SmoothTurn,
                    new(0f, 0.16f, StraightTurn), new(0.0167f, 0.34f, StraightTurn), new(0.075f, 0.37f), new(0.25f, 0.53f), new(0.75f, 1.42f),
                    new(1.1f, 1.45f))),
            new(Chest,
                Turn: new(SmoothTurn,
                    new(0f, 0.08f, StraightTurn), new(0.0167f, 0.18f, StraightTurn), new(0.075f, 0.18f), new(0.25f, 0.12f), new(0.75f, 0.05f),
                    new(1.1f, 0.05f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0.1f)), new(0.0167f, new(0.24f, 0.18f)), new(0.075f, new(0.24f, 0.18f), Smooth),
                    new(0.4f, new(0.15f, 0.25f), Smooth), new(1.1f, new(-0.1f, 0.05f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.05f, 0.06f)), new(0.0167f, new(-0.14f, 0.18f)), new(0.075f, new(-0.14f, 0.18f), Smooth),
                    new(0.4f, new(0.15f, 0.25f), Smooth), new(1.1f, new(-0.05f, 0f)))),
        ],
        Mounts =
        [
            new(RightGrip, new(SmoothOrient,
                new(0f, new(0f, 0f, 0f), StraightOrient), new(0.075f, new(0f, 0f, 0f)), new(0.75f, new(0f, 0f, -1.47f)),
                new(1.1f, new(0f, 0f, -1.5f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1.1f, new(0f, 0f)), new(RightLeg, 0f, 1.1f, new(0f, 0f))],
        Markers = [new("impact", 0.75f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "hurt"), new(0.75f, "knocked-out")))],
    };

    public static SkeletonClip2D PersonHeavyWalk { get; } = new("person-heavy-walk", 1.56f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: new(Sine,
                    new(0f, new(0f, -0.0681f)), new(0.39f, new(0f, -0.0221f)), new(0.78f, new(0f, -0.0681f)),
                    new(1.17f, new(0f, -0.0221f)), new(1.56f, new(0f, -0.0681f)))),
            new(Chest, Move: Track.Constant(new Vector2f(0.05f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Sine,
                    new(0f, new(0.0992f, 0.04f)), new(0.78f, new(-0.1528f, 0.04f)), new(1.56f, new(0.0992f, 0.04f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f), Cubic(new(-0.1334f, -0.0032f), new(-0.0666f, 0.0992f))),
                    new(0.39f, new(0f, 0.096f), Cubic(new(0.0666f, 0.0992f), new(0.1334f, -0.0032f))),
                    new(0.78f, new(0.1f, 0f)), new(1.56f, new(-0.1f, 0f)))),
            new(RightArm,
                Target: new(Sine,
                    new(0f, new(-0.1592f, 0.04f)), new(0.78f, new(0.0928f, 0.04f)), new(1.56f, new(-0.1592f, 0.04f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0f)),
                    new(0.78f, new(-0.1f, 0f), Cubic(new(-0.1334f, -0.0032f), new(-0.0666f, 0.0992f))),
                    new(1.17f, new(0f, 0.096f), Cubic(new(0.0666f, 0.0992f), new(0.1334f, -0.0032f))),
                    new(1.56f, new(0.1f, 0f)))),
        ],
        Contacts = [new(RightLeg, 0f, 0.78f, new(0.1f, 0f)), new(LeftLeg, 0.78f, 1.56f, new(0.3f, 0f))],
        Travel = Track.Of<Vector2f>(
            new(0f, new(0f, 0f)), new(1.56f, new(0.4f, 0f))),
    };

    public static SkeletonClip2D PersonHit { get; } = new("person-hit", 0.3f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.036f, -0.02f)), new(0.0167f, new(-0.08f, -0.044f)), new(0.05f, new(-0.08f, -0.044f), Smooth),
                    new(0.17f, new(-0.024f, -0.012f), Smooth), new(0.3f, new(0f, 0f))),
                Turn: Track.Angle(
                    new(0f, 0.16f), new(0.0167f, 0.32f), new(0.05f, 0.32f, SmoothTurn), new(0.17f, 0.08f, SmoothTurn), new(0.3f, 0f))),
            new(Chest,
                Turn: Track.Angle(
                    new(0f, 0.08f), new(0.0167f, 0.16f), new(0.05f, 0.16f, SmoothTurn), new(0.17f, 0.04f, SmoothTurn), new(0.3f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0.1f)), new(0.0167f, new(0.22f, 0.16f)), new(0.05f, new(0.22f, 0.16f), Smooth), new(0.3f, new(0f, 0f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.05f, 0.06f)), new(0.0167f, new(-0.12f, 0.16f)), new(0.05f, new(-0.12f, 0.16f), Smooth),
                    new(0.3f, new(0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.3f, new(0f, 0f)), new(RightLeg, 0f, 0.3f, new(0f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Constant("hurt"))],
    };

    public static SkeletonClip2D PersonIdle { get; } = new("person-idle", 2f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(0f, -0.0096f)), new(2f, new(0f, 0f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(1f, 0.018f), new(2f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(-0.01f, 0.02f)), new(2f, new(0f, 0f)))),
            new(RightArm, Target: new(Smooth, new(0f, new(0f, 0f)), new(1f, new(0.01f, 0.02f)), new(2f, new(0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 2f, new(0f, 0f)), new(RightLeg, 0f, 2f, new(0f, 0f))],
    };

    public static SkeletonClip2D PersonJump { get; } = new("person-jump", 0.9f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.14f, new(0f, -0.112f)), new(0.24f, new(0f, 0.032f)), new(0.5f, new(0f, 0f)), new(0.9f, new(0f, 0f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.14f, new(-0.12f, 0.08f)), new(0.26f, new(0.2f, 0.45f)), new(0.9f, new(0.06f, 0.12f)))),
            new(LeftLeg,
                Target: new(Smooth, new(0f, new(0f, 0f)), new(0.2f, new(0f, 0f)), new(0.36f, new(0.096f, 0.256f)), new(0.9f, new(0.048f, 0.064f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.14f, new(-0.12f, 0.08f)), new(0.26f, new(0.22f, 0.42f)), new(0.9f, new(0.08f, 0.12f)))),
            new(RightLeg,
                Target: new(Smooth, new(0f, new(0f, 0f)), new(0.2f, new(0f, 0f)), new(0.36f, new(-0.032f, 0.192f)), new(0.9f, new(0.016f, 0.048f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.2f, new(0f, 0f)), new(RightLeg, 0f, 0.2f, new(0f, 0f))],
        Markers = [new("launch", 0.2f), new("apex", 0.5f)],
    };

    public static SkeletonClip2D PersonRun { get; } = new("person-run", 0.72f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.044f), Cubic(new(0f, -0.0634f), new(0f, -0.1097f))),
                    new(0.1f, new(0f, -0.0995f), Cubic(new(0f, -0.0948f), new(0f, -0.0239f))),
                    new(0.3f, new(0f, -0.013f), Cubic(new(0f, -0.0202f), new(0f, -0.1035f))),
                    new(0.46f, new(0f, -0.0995f), Cubic(new(0f, -0.0948f), new(0f, -0.0239f))),
                    new(0.66f, new(0f, -0.013f), Cubic(new(0f, -0.0172f), new(0f, -0.0328f))),
                    new(0.72f, new(0f, -0.044f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.12f, -0.0071f), Cubic(new(0.1173f, -0.0064f), new(0.1161f, -0.0056f))),
                    new(0.04f, new(0.1164f, -0.0048f), Cubic(new(0.117f, -0.0088f), new(0.1574f, -0.0252f))),
                    new(0.22f, new(0.1545f, -0.0218f), Cubic(new(0.154f, -0.0268f), new(0.1136f, -0.0014f))),
                    new(0.4f, new(0.1164f, -0.0048f), Cubic(new(0.117f, -0.0088f), new(0.1574f, -0.0252f))),
                    new(0.58f, new(0.1545f, -0.0218f), Cubic(new(0.1542f, -0.0289f), new(0.1294f, -0.0069f))),
                    new(0.72f, new(0.12f, -0.0071f)))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0889f, -0.0034f), Cubic(new(0.087f, -0.003f), new(0.0861f, -0.0021f))),
                    new(0.04f, new(0.0863f, -0.0005f), Cubic(new(0.0874f, -0.0068f), new(0.1221f, -0.029f))),
                    new(0.24f, new(0.1131f, -0.023f), Cubic(new(0.1079f, -0.0257f), new(0.0843f, 0.0041f))),
                    new(0.4f, new(0.0863f, -0.0005f), Cubic(new(0.0874f, -0.0068f), new(0.1221f, -0.029f))),
                    new(0.6f, new(0.1131f, -0.023f), Cubic(new(0.1094f, -0.0304f), new(0.0947f, -0.0023f))),
                    new(0.72f, new(0.0889f, -0.0034f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0166f, 0.022f)),
                    new(0.02f, new(0.0174f, 0.0214f), Cubic(new(0.0179f, 0.0258f), new(-0.0489f, 0.0328f))),
                    new(0.38f, new(-0.0426f, 0.0214f), Cubic(new(-0.0462f, 0.0241f), new(0.0064f, 0.0345f))),
                    new(0.72f, new(0.0166f, 0.022f)))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.021f, 0f), Cubic(new(-0.0114f, 0f), new(0.0168f, 0f))),
                    new(0.28f, new(0.023f, 0f), Cubic(new(0.022f, 0f), new(0.0152f, 0f))),
                    new(0.36f, new(0.0115f, 0f), Cubic(new(0.0291f, 0f), new(-0.0304f, 0f))),
                    new(0.66f, new(-0.0267f, 0f), Cubic(new(-0.0257f, 0f), new(-0.0238f, 0f))),
                    new(0.72f, new(-0.021f, 0f)))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0454f, -0.0112f)),
                    new(0.02f, new(-0.0455f, -0.011f), Cubic(new(-0.0512f, -0.0128f), new(0.0076f, -0.0154f))),
                    new(0.38f, new(0.0145f, -0.011f), Cubic(new(0.0153f, -0.0119f), new(-0.0499f, -0.0162f))),
                    new(0.72f, new(-0.0454f, -0.0112f)))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0115f, 0f), Cubic(new(0.0291f, 0f), new(-0.0304f, 0f))),
                    new(0.3f, new(-0.0267f, 0f), Cubic(new(-0.0216f, 0f), new(0.0144f, 0f))),
                    new(0.64f, new(0.023f, 0f), Cubic(new(0.022f, 0f), new(0.0152f, 0f))),
                    new(0.72f, new(0.0115f, 0f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.2278f, 0.3875f)),
                    new(0.02f, new(0.2323f, 0.3806f), Cubic(new(0.2408f, 0.3123f), new(-0.3456f, 0.2018f))),
                    new(0.38f, new(-0.3043f, 0.2567f), Cubic(new(-0.3251f, 0.3202f), new(0.1767f, 0.427f))),
                    new(0.72f, new(0.2278f, 0.3875f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.2629f, 0.3358f), Cubic(new(-0.2157f, 0.3985f), new(-0.138f, 0.4068f))),
                    new(0.1f, new(-0.0657f, 0.4002f), Cubic(new(0.0423f, 0.3958f), new(0.2595f, 0.2601f))),
                    new(0.28f, new(0.287f, 0.1323f), Cubic(new(0.2763f, 0.0842f), new(0.1885f, 0.0445f))),
                    new(0.36f, new(0.144f, 0f)),
                    new(0.56f, new(-0.2116f, 0f), Cubic(new(-0.2533f, -0.0189f), new(-0.3173f, 0.0797f))),
                    new(0.64f, new(-0.3339f, 0.141f), Cubic(new(-0.3445f, 0.1991f), new(-0.3048f, 0.2835f))),
                    new(0.72f, new(-0.2629f, 0.3358f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.3016f, 0.2499f)),
                    new(0.02f, new(-0.3043f, 0.2567f), Cubic(new(-0.3265f, 0.3256f), new(0.2376f, 0.4368f))),
                    new(0.38f, new(0.2323f, 0.3806f), Cubic(new(0.2448f, 0.3175f), new(-0.2899f, 0.2118f))),
                    new(0.72f, new(-0.3016f, 0.2499f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.144f, 0f)),
                    new(0.2f, new(-0.2116f, 0f), Cubic(new(-0.2533f, -0.0189f), new(-0.3173f, 0.0797f))),
                    new(0.28f, new(-0.3339f, 0.141f), Cubic(new(-0.3377f, 0.3065f), new(-0.1937f, 0.4401f))),
                    new(0.46f, new(-0.0657f, 0.4002f), Cubic(new(0.0423f, 0.3958f), new(0.2595f, 0.2601f))),
                    new(0.64f, new(0.287f, 0.1323f), Cubic(new(0.2763f, 0.0842f), new(0.1885f, 0.0445f))),
                    new(0.72f, new(0.144f, 0f)))),
        ],
        Contacts = [new(RightLeg, 0f, 0.216f, new(0.144f, 0f)), new(LeftLeg, 0.36f, 0.576f, new(0.784f, 0f))],
        Travel = Track.Of<Vector2f>(
            new(0f, new(0f, 0f)), new(0.72f, new(1.28f, 0f))),
    };

    public static SkeletonClip2D PersonWalk { get; } = new("person-walk", 1.2f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: new(Sine,
                    new(0f, new(0f, -0.02f)), new(0.3f, new(0f, 0.0088f)), new(0.6f, new(0f, -0.02f)),
                    new(0.9f, new(0f, 0.0088f)), new(1.2f, new(0f, -0.02f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Sine,
                    new(0f, new(0.15f, 0.04f)), new(0.6f, new(-0.21f, 0.04f)), new(1.2f, new(0.15f, 0.04f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f), Cubic(new(-0.1334f, -0.0032f), new(-0.0666f, 0.0992f))),
                    new(0.3f, new(0f, 0.096f), Cubic(new(0.0666f, 0.0992f), new(0.1334f, -0.0032f))),
                    new(0.6f, new(0.1f, 0f)), new(1.2f, new(-0.1f, 0f)))),
            new(RightArm,
                Target: new(Sine,
                    new(0f, new(-0.21f, 0.04f)), new(0.6f, new(0.15f, 0.04f)), new(1.2f, new(-0.21f, 0.04f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0f)),
                    new(0.6f, new(-0.1f, 0f), Cubic(new(-0.1334f, -0.0032f), new(-0.0666f, 0.0992f))),
                    new(0.9f, new(0f, 0.096f), Cubic(new(0.0666f, 0.0992f), new(0.1334f, -0.0032f))),
                    new(1.2f, new(0.1f, 0f)))),
        ],
        Contacts = [new(RightLeg, 0f, 0.6f, new(0.1f, 0f)), new(LeftLeg, 0.6f, 1.2f, new(0.3f, 0f))],
        Travel = Track.Of<Vector2f>(
            new(0f, new(0f, 0f)), new(1.2f, new(0.4f, 0f))),
    };

    public static ImmutableArray<SkeletonClip2D> All { get; } = [PersonDeath, PersonHeavyWalk, PersonHit, PersonIdle, PersonJump, PersonRun, PersonWalk];
}
