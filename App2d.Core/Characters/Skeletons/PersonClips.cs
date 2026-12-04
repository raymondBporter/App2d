using App2d.Core.Animation;
using System.Collections.Immutable;
using static App2d.Core.Characters.Skeletons.PersonSkeleton;

namespace App2d.Core.Characters.Skeletons;

/// <summary>A person's everyday animations, for <see cref="PersonSkeleton"/>: standing, walking, running, jumping, being hit and falling down. Values are changes from rest, in the skeleton's own units.</summary>
public static class PersonClips
{
    private static readonly Interpolator<Vector2f, float> Straight = Interpolation.Default<Vector2f, float>();
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<float, float> StraightTurn = Interpolation.Linear<float>();
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.Linear<float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<Vector3f, float> StraightOrient = Interpolation.Default<Vector3f, float>();
    private static readonly Interpolator<Vector3f, float> SmoothOrient = Interpolation.Default<Vector3f, float>().WithProgress(Easingf.Smooth);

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
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.0681f)), new(0.0975f, new(0f, -0.0614f)), new(0.2925f, new(0f, -0.0288f)), new(0.39f, new(0f, -0.0221f)),
                    new(0.4875f, new(0f, -0.0288f)), new(0.6825f, new(0f, -0.0614f)), new(0.78f, new(0f, -0.0681f)), new(0.8775f, new(0f, -0.0614f)),
                    new(1.0725f, new(0f, -0.0288f)), new(1.17f, new(0f, -0.0221f)), new(1.2675f, new(0f, -0.0288f)), new(1.4625f, new(0f, -0.0614f)),
                    new(1.56f, new(0f, -0.0681f)))),
            new(Chest, Move: Track.Of<Vector2f>(new(0f, new(0.05f, 0f)), new(1.56f, new(0.05f, 0f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.0992f, 0.04f)), new(0.0975f, new(0.0896f, 0.04f)), new(0.195f, new(0.0623f, 0.04f)),
                    new(0.2925f, new(0.0214f, 0.04f)), new(0.4875f, new(-0.075f, 0.04f)), new(0.585f, new(-0.1159f, 0.04f)),
                    new(0.6825f, new(-0.1432f, 0.04f)), new(0.78f, new(-0.1528f, 0.04f)), new(0.8775f, new(-0.1432f, 0.04f)),
                    new(0.975f, new(-0.1159f, 0.04f)), new(1.0725f, new(-0.075f, 0.04f)), new(1.2675f, new(0.0214f, 0.04f)),
                    new(1.365f, new(0.0623f, 0.04f)), new(1.4625f, new(0.0896f, 0.04f)), new(1.56f, new(0.0992f, 0.04f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1f, 0f)), new(0.0975f, new(-0.1078f, 0.0141f)), new(0.195f, new(-0.0875f, 0.048f)),
                    new(0.2925f, new(-0.0484f, 0.0819f)), new(0.39f, new(0f, 0.096f)), new(0.4875f, new(0.0484f, 0.0819f)),
                    new(0.585f, new(0.0875f, 0.048f)), new(0.6825f, new(0.1078f, 0.0141f)), new(0.78f, new(0.1f, 0f)), new(1.56f, new(-0.1f, 0f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.1592f, 0.04f)), new(0.0975f, new(-0.1496f, 0.04f)), new(0.195f, new(-0.1223f, 0.04f)),
                    new(0.2925f, new(-0.0814f, 0.04f)), new(0.4875f, new(0.015f, 0.04f)), new(0.585f, new(0.0559f, 0.04f)),
                    new(0.6825f, new(0.0832f, 0.04f)), new(0.78f, new(0.0928f, 0.04f)), new(0.8775f, new(0.0832f, 0.04f)),
                    new(0.975f, new(0.0559f, 0.04f)), new(1.0725f, new(0.015f, 0.04f)), new(1.2675f, new(-0.0814f, 0.04f)),
                    new(1.365f, new(-0.1223f, 0.04f)), new(1.4625f, new(-0.1496f, 0.04f)), new(1.56f, new(-0.1592f, 0.04f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1f, 0f)), new(0.78f, new(-0.1f, 0f)), new(0.8775f, new(-0.1078f, 0.0141f)), new(0.975f, new(-0.0875f, 0.048f)),
                    new(1.0725f, new(-0.0484f, 0.0819f)), new(1.17f, new(0f, 0.096f)), new(1.2675f, new(0.0484f, 0.0819f)),
                    new(1.365f, new(0.0875f, 0.048f)), new(1.4625f, new(0.1078f, 0.0141f)), new(1.56f, new(0.1f, 0f)))),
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
                Turn: Track.Linear(
                    new(0f, 0.16f), new(0.0167f, 0.32f), new(0.05f, 0.32f, SmoothTurn), new(0.17f, 0.08f, SmoothTurn), new(0.3f, 0f))),
            new(Chest,
                Turn: Track.Linear(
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
                    new(0f, new(0f, -0.044f)), new(0.02f, new(0f, -0.058f)), new(0.04f, new(0f, -0.0749f)), new(0.06f, new(0f, -0.0902f)),
                    new(0.08f, new(0f, -0.0992f)), new(0.1f, new(0f, -0.0995f)), new(0.12f, new(0f, -0.0955f)), new(0.14f, new(0f, -0.0885f)),
                    new(0.16f, new(0f, -0.0795f)), new(0.2f, new(0f, -0.0594f)), new(0.22f, new(0f, -0.0501f)), new(0.24f, new(0f, -0.0373f)),
                    new(0.26f, new(0f, -0.0231f)), new(0.28f, new(0f, -0.0134f)), new(0.3f, new(0f, -0.013f)), new(0.32f, new(0f, -0.0204f)),
                    new(0.34f, new(0f, -0.0319f)), new(0.36f, new(0f, -0.044f)), new(0.38f, new(0f, -0.058f)), new(0.4f, new(0f, -0.0749f)),
                    new(0.42f, new(0f, -0.0902f)), new(0.44f, new(0f, -0.0992f)), new(0.46f, new(0f, -0.0995f)), new(0.48f, new(0f, -0.0955f)),
                    new(0.5f, new(0f, -0.0885f)), new(0.52f, new(0f, -0.0795f)), new(0.56f, new(0f, -0.0594f)), new(0.58f, new(0f, -0.0501f)),
                    new(0.6f, new(0f, -0.0373f)), new(0.62f, new(0f, -0.0231f)), new(0.64f, new(0f, -0.0134f)), new(0.66f, new(0f, -0.013f)),
                    new(0.68f, new(0f, -0.0204f)), new(0.7f, new(0f, -0.0319f)), new(0.72f, new(0f, -0.044f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.12f, -0.0071f)), new(0.02f, new(0.1171f, -0.006f)),
                    new(0.04f, new(0.1164f, -0.0048f)), new(0.06f, new(0.118f, -0.0056f)),
                    new(0.08f, new(0.1217f, -0.0084f)), new(0.1f, new(0.1271f, -0.0123f)),
                    new(0.12f, new(0.1335f, -0.0152f)), new(0.14f, new(0.1401f, -0.0176f)),
                    new(0.16f, new(0.1461f, -0.0197f)), new(0.18f, new(0.1509f, -0.0211f)),
                    new(0.2f, new(0.1538f, -0.0219f)), new(0.22f, new(0.1545f, -0.0218f)),
                    new(0.24f, new(0.1529f, -0.0225f)), new(0.26f, new(0.1492f, -0.0221f)),
                    new(0.28f, new(0.1438f, -0.0195f)), new(0.3f, new(0.1375f, -0.015f)), new(0.32f, new(0.1309f, -0.0109f)),
                    new(0.34f, new(0.1248f, -0.0082f)), new(0.36f, new(0.12f, -0.0071f)),
                    new(0.38f, new(0.1171f, -0.006f)), new(0.4f, new(0.1164f, -0.0048f)),
                    new(0.42f, new(0.118f, -0.0056f)), new(0.44f, new(0.1217f, -0.0084f)),
                    new(0.46f, new(0.1271f, -0.0123f)), new(0.48f, new(0.1335f, -0.0152f)), new(0.5f, new(0.1401f, -0.0176f)),
                    new(0.52f, new(0.1461f, -0.0197f)), new(0.54f, new(0.1509f, -0.0211f)), new(0.56f, new(0.1538f, -0.0219f)),
                    new(0.58f, new(0.1545f, -0.0218f)), new(0.6f, new(0.1529f, -0.0225f)), new(0.62f, new(0.1492f, -0.0221f)),
                    new(0.64f, new(0.1438f, -0.0195f)), new(0.66f, new(0.1375f, -0.015f)), new(0.68f, new(0.1309f, -0.0109f)),
                    new(0.7f, new(0.1248f, -0.0082f)), new(0.72f, new(0.12f, -0.0071f)))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0889f, -0.0034f)), new(0.02f, new(0.0868f, -0.0024f)),
                    new(0.04f, new(0.0863f, -0.0005f)), new(0.06f, new(0.0875f, -0.0009f)),
                    new(0.08f, new(0.0902f, -0.0042f)), new(0.1f, new(0.0942f, -0.0097f)),
                    new(0.12f, new(0.0989f, -0.0142f)), new(0.14f, new(0.1037f, -0.0174f)),
                    new(0.16f, new(0.1081f, -0.02f)), new(0.18f, new(0.1116f, -0.0217f)),
                    new(0.2f, new(0.1137f, -0.0226f)), new(0.22f, new(0.1142f, -0.0225f)),
                    new(0.24f, new(0.1131f, -0.023f)), new(0.26f, new(0.1104f, -0.0238f)),
                    new(0.28f, new(0.1065f, -0.0212f)), new(0.3f, new(0.1018f, -0.0156f)), new(0.32f, new(0.0969f, -0.0093f)),
                    new(0.34f, new(0.0925f, -0.0052f)), new(0.36f, new(0.0889f, -0.0034f)),
                    new(0.38f, new(0.0868f, -0.0024f)), new(0.4f, new(0.0863f, -0.0005f)),
                    new(0.42f, new(0.0875f, -0.0009f)), new(0.44f, new(0.0902f, -0.0042f)),
                    new(0.46f, new(0.0942f, -0.0097f)), new(0.48f, new(0.0989f, -0.0142f)), new(0.5f, new(0.1037f, -0.0174f)),
                    new(0.52f, new(0.1081f, -0.02f)), new(0.54f, new(0.1116f, -0.0217f)), new(0.56f, new(0.1137f, -0.0226f)),
                    new(0.58f, new(0.1142f, -0.0225f)), new(0.6f, new(0.1131f, -0.023f)), new(0.62f, new(0.1104f, -0.0238f)),
                    new(0.64f, new(0.1065f, -0.0212f)), new(0.66f, new(0.1018f, -0.0156f)),
                    new(0.68f, new(0.0969f, -0.0093f)), new(0.7f, new(0.0925f, -0.0052f)),
                    new(0.72f, new(0.0889f, -0.0034f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0166f, 0.022f)), new(0.02f, new(0.0174f, 0.0214f)),
                    new(0.04f, new(0.0171f, 0.0213f)), new(0.06f, new(0.0157f, 0.0216f)),
                    new(0.08f, new(0.0132f, 0.0223f)), new(0.1f, new(0.0098f, 0.0234f)),
                    new(0.12f, new(0.0056f, 0.0246f)), new(0.14f, new(0.0007f, 0.0259f)),
                    new(0.16f, new(-0.0045f, 0.0272f)), new(0.18f, new(-0.0099f, 0.0281f)),
                    new(0.2f, new(-0.0153f, 0.0287f)), new(0.22f, new(-0.0206f, 0.0288f)),
                    new(0.24f, new(-0.0255f, 0.0285f)), new(0.26f, new(-0.03f, 0.0278f)),
                    new(0.28f, new(-0.0339f, 0.0267f)), new(0.3f, new(-0.0371f, 0.0254f)),
                    new(0.32f, new(-0.0396f, 0.0241f)), new(0.34f, new(-0.0413f, 0.0229f)),
                    new(0.36f, new(-0.0423f, 0.022f)), new(0.38f, new(-0.0426f, 0.0214f)),
                    new(0.4f, new(-0.0421f, 0.0213f)), new(0.42f, new(-0.041f, 0.0216f)),
                    new(0.44f, new(-0.0392f, 0.0223f)), new(0.46f, new(-0.0367f, 0.0234f)),
                    new(0.48f, new(-0.0337f, 0.0246f)), new(0.5f, new(-0.03f, 0.0259f)),
                    new(0.52f, new(-0.0258f, 0.0272f)), new(0.54f, new(-0.0211f, 0.0281f)),
                    new(0.56f, new(-0.0162f, 0.0287f)), new(0.58f, new(-0.011f, 0.0288f)),
                    new(0.6f, new(-0.0058f, 0.0285f)), new(0.62f, new(-0.0007f, 0.0278f)),
                    new(0.64f, new(0.004f, 0.0267f)), new(0.66f, new(0.0083f, 0.0254f)),
                    new(0.68f, new(0.0119f, 0.0241f)), new(0.7f, new(0.0148f, 0.0229f)), new(0.72f, new(0.0166f, 0.022f)))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.021f, 0f)), new(0.02f, new(-0.0185f, 0f)), new(0.04f, new(-0.0155f, 0f)), new(0.1f, new(-0.0053f, 0f)),
                    new(0.16f, new(0.0056f, 0f)), new(0.2f, new(0.0125f, 0f)), new(0.22f, new(0.0164f, 0f)), new(0.24f, new(0.0199f, 0f)),
                    new(0.26f, new(0.0224f, 0f)), new(0.28f, new(0.023f, 0f)), new(0.3f, new(0.0213f, 0f)), new(0.32f, new(0.0183f, 0f)),
                    new(0.34f, new(0.0147f, 0f)), new(0.36f, new(0.0115f, 0f)), new(0.6f, new(-0.0225f, 0f)), new(0.62f, new(-0.0251f, 0f)),
                    new(0.64f, new(-0.0267f, 0f)), new(0.66f, new(-0.0267f, 0f)), new(0.68f, new(-0.0254f, 0f)), new(0.7f, new(-0.0235f, 0f)),
                    new(0.72f, new(-0.021f, 0f)))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0454f, -0.0112f)), new(0.02f, new(-0.0455f, -0.011f)), new(0.04f, new(-0.045f, -0.0109f)),
                    new(0.06f, new(-0.044f, -0.0111f)), new(0.08f, new(-0.0424f, -0.0114f)), new(0.1f, new(-0.0402f, -0.0118f)),
                    new(0.12f, new(-0.0375f, -0.0123f)), new(0.14f, new(-0.0342f, -0.0129f)), new(0.16f, new(-0.0304f, -0.0133f)),
                    new(0.18f, new(-0.0261f, -0.0137f)), new(0.2f, new(-0.0213f, -0.0139f)), new(0.22f, new(-0.0162f, -0.014f)),
                    new(0.26f, new(-0.0056f, -0.0136f)), new(0.28f, new(-0.0004f, -0.0131f)), new(0.3f, new(0.0042f, -0.0126f)),
                    new(0.32f, new(0.0083f, -0.0121f)), new(0.34f, new(0.0114f, -0.0116f)), new(0.36f, new(0.0135f, -0.0112f)),
                    new(0.38f, new(0.0145f, -0.011f)), new(0.4f, new(0.0142f, -0.0109f)), new(0.42f, new(0.0127f, -0.0111f)),
                    new(0.44f, new(0.01f, -0.0114f)), new(0.46f, new(0.0063f, -0.0118f)), new(0.48f, new(0.0017f, -0.0123f)),
                    new(0.5f, new(-0.0035f, -0.0129f)), new(0.56f, new(-0.0204f, -0.0139f)), new(0.58f, new(-0.0258f, -0.014f)),
                    new(0.6f, new(-0.0306f, -0.0138f)), new(0.62f, new(-0.0348f, -0.0136f)), new(0.64f, new(-0.0384f, -0.0131f)),
                    new(0.66f, new(-0.0412f, -0.0126f)), new(0.68f, new(-0.0433f, -0.0121f)), new(0.7f, new(-0.0447f, -0.0116f)),
                    new(0.72f, new(-0.0454f, -0.0112f)))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0115f, 0f)), new(0.24f, new(-0.0225f, 0f)), new(0.26f, new(-0.0251f, 0f)), new(0.28f, new(-0.0267f, 0f)),
                    new(0.3f, new(-0.0267f, 0f)), new(0.32f, new(-0.0254f, 0f)), new(0.34f, new(-0.0235f, 0f)), new(0.38f, new(-0.0185f, 0f)),
                    new(0.4f, new(-0.0155f, 0f)), new(0.46f, new(-0.0053f, 0f)), new(0.52f, new(0.0056f, 0f)), new(0.56f, new(0.0125f, 0f)),
                    new(0.58f, new(0.0164f, 0f)), new(0.6f, new(0.0199f, 0f)), new(0.62f, new(0.0224f, 0f)), new(0.64f, new(0.023f, 0f)),
                    new(0.66f, new(0.0213f, 0f)), new(0.68f, new(0.0183f, 0f)), new(0.7f, new(0.0147f, 0f)), new(0.72f, new(0.0115f, 0f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.2278f, 0.3875f)), new(0.02f, new(0.2323f, 0.3806f)), new(0.04f, new(0.2281f, 0.3714f)),
                    new(0.06f, new(0.2153f, 0.36f)), new(0.08f, new(0.1942f, 0.3469f)),
                    new(0.1f, new(0.1655f, 0.3329f)), new(0.12f, new(0.1301f, 0.3186f)), new(0.14f, new(0.0893f, 0.3047f)),
                    new(0.16f, new(0.0444f, 0.2918f)), new(0.18f, new(-0.0028f, 0.2803f)),
                    new(0.2f, new(-0.0508f, 0.2703f)), new(0.22f, new(-0.0979f, 0.262f)),
                    new(0.24f, new(-0.1427f, 0.2552f)), new(0.26f, new(-0.1837f, 0.2499f)),
                    new(0.28f, new(-0.2199f, 0.2461f)), new(0.3f, new(-0.2504f, 0.244f)), new(0.32f, new(-0.2744f, 0.2437f)),
                    new(0.34f, new(-0.2916f, 0.2457f)), new(0.36f, new(-0.3016f, 0.2499f)), new(0.38f, new(-0.3043f, 0.2567f)),
                    new(0.4f, new(-0.2996f, 0.266f)), new(0.42f, new(-0.2878f, 0.2774f)),
                    new(0.44f, new(-0.269f, 0.2905f)), new(0.46f, new(-0.2437f, 0.3046f)),
                    new(0.48f, new(-0.2123f, 0.3191f)), new(0.5f, new(-0.1756f, 0.3331f)), new(0.52f, new(-0.1345f, 0.3462f)),
                    new(0.54f, new(-0.0902f, 0.3578f)), new(0.56f, new(-0.0441f, 0.3679f)), new(0.58f, new(0.0026f, 0.3762f)),
                    new(0.6f, new(0.0484f, 0.383f)), new(0.62f, new(0.0918f, 0.3882f)), new(0.64f, new(0.1313f, 0.3918f)),
                    new(0.66f, new(0.1657f, 0.3937f)), new(0.68f, new(0.1939f, 0.3938f)), new(0.7f, new(0.2148f, 0.3918f)),
                    new(0.72f, new(0.2278f, 0.3875f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.2629f, 0.3358f)), new(0.02f, new(-0.2309f, 0.3674f)), new(0.04f, new(-0.1942f, 0.3873f)),
                    new(0.06f, new(-0.1529f, 0.3984f)), new(0.08f, new(-0.1092f, 0.4022f)), new(0.1f, new(-0.0657f, 0.4002f)),
                    new(0.12f, new(-0.0218f, 0.3921f)), new(0.14f, new(0.0238f, 0.3772f)), new(0.16f, new(0.0694f, 0.3564f)),
                    new(0.18f, new(0.1131f, 0.3304f)), new(0.2f, new(0.1563f, 0.2988f)), new(0.22f, new(0.2047f, 0.2588f)),
                    new(0.24f, new(0.2493f, 0.2146f)), new(0.26f, new(0.2801f, 0.1709f)), new(0.28f, new(0.287f, 0.1323f)),
                    new(0.3f, new(0.2664f, 0.0976f)), new(0.32f, new(0.2282f, 0.0648f)), new(0.34f, new(0.1836f, 0.0327f)),
                    new(0.36f, new(0.144f, 0f)), new(0.56f, new(-0.2116f, 0f)), new(0.58f, new(-0.2464f, 0.0049f)), new(0.6f, new(-0.2815f, 0.0412f)),
                    new(0.62f, new(-0.3141f, 0.0899f)), new(0.64f, new(-0.3339f, 0.141f)), new(0.66f, new(-0.3332f, 0.1887f)),
                    new(0.68f, new(-0.318f, 0.2404f)), new(0.7f, new(-0.2932f, 0.2916f)), new(0.72f, new(-0.2629f, 0.3358f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.3016f, 0.2499f)), new(0.02f, new(-0.3043f, 0.2567f)),
                    new(0.04f, new(-0.2996f, 0.266f)), new(0.06f, new(-0.2878f, 0.2774f)),
                    new(0.08f, new(-0.269f, 0.2905f)), new(0.1f, new(-0.2437f, 0.3046f)),
                    new(0.12f, new(-0.2123f, 0.3191f)), new(0.14f, new(-0.1756f, 0.3331f)), new(0.16f, new(-0.1345f, 0.3462f)),
                    new(0.18f, new(-0.0902f, 0.3578f)), new(0.2f, new(-0.0441f, 0.3679f)),
                    new(0.22f, new(0.0026f, 0.3762f)), new(0.24f, new(0.0484f, 0.383f)),
                    new(0.26f, new(0.0918f, 0.3882f)), new(0.28f, new(0.1313f, 0.3918f)), new(0.3f, new(0.1657f, 0.3937f)),
                    new(0.32f, new(0.1939f, 0.3938f)), new(0.34f, new(0.2148f, 0.3918f)), new(0.36f, new(0.2278f, 0.3875f)),
                    new(0.38f, new(0.2323f, 0.3806f)), new(0.4f, new(0.2281f, 0.3714f)),
                    new(0.42f, new(0.2153f, 0.36f)), new(0.44f, new(0.1942f, 0.3469f)), new(0.46f, new(0.1655f, 0.3329f)),
                    new(0.48f, new(0.1301f, 0.3186f)), new(0.5f, new(0.0893f, 0.3047f)), new(0.52f, new(0.0444f, 0.2918f)),
                    new(0.54f, new(-0.0028f, 0.2803f)), new(0.56f, new(-0.0508f, 0.2703f)), new(0.58f, new(-0.0979f, 0.262f)),
                    new(0.6f, new(-0.1427f, 0.2552f)), new(0.62f, new(-0.1837f, 0.2499f)), new(0.64f, new(-0.2199f, 0.2461f)),
                    new(0.66f, new(-0.2504f, 0.244f)), new(0.68f, new(-0.2744f, 0.2437f)), new(0.7f, new(-0.2916f, 0.2457f)),
                    new(0.72f, new(-0.3016f, 0.2499f)))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.144f, 0f)), new(0.2f, new(-0.2116f, 0f)), new(0.22f, new(-0.2464f, 0.0049f)), new(0.24f, new(-0.2815f, 0.0412f)),
                    new(0.26f, new(-0.3141f, 0.0899f)), new(0.28f, new(-0.3339f, 0.141f)), new(0.3f, new(-0.3332f, 0.1887f)),
                    new(0.32f, new(-0.318f, 0.2404f)), new(0.34f, new(-0.2932f, 0.2916f)), new(0.36f, new(-0.2629f, 0.3358f)),
                    new(0.38f, new(-0.2309f, 0.3674f)), new(0.4f, new(-0.1942f, 0.3873f)), new(0.42f, new(-0.1529f, 0.3984f)),
                    new(0.44f, new(-0.1092f, 0.4022f)), new(0.46f, new(-0.0657f, 0.4002f)), new(0.48f, new(-0.0218f, 0.3921f)),
                    new(0.5f, new(0.0238f, 0.3772f)), new(0.52f, new(0.0694f, 0.3564f)), new(0.54f, new(0.1131f, 0.3304f)),
                    new(0.56f, new(0.1563f, 0.2988f)), new(0.58f, new(0.2047f, 0.2588f)), new(0.6f, new(0.2493f, 0.2146f)),
                    new(0.62f, new(0.2801f, 0.1709f)), new(0.64f, new(0.287f, 0.1323f)), new(0.66f, new(0.2664f, 0.0976f)),
                    new(0.68f, new(0.2282f, 0.0648f)), new(0.7f, new(0.1836f, 0.0327f)), new(0.72f, new(0.144f, 0f)))),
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
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.02f)), new(0.075f, new(0f, -0.0158f)), new(0.225f, new(0f, 0.0046f)), new(0.3f, new(0f, 0.0088f)),
                    new(0.375f, new(0f, 0.0046f)), new(0.525f, new(0f, -0.0158f)), new(0.6f, new(0f, -0.02f)), new(0.675f, new(0f, -0.0158f)),
                    new(0.825f, new(0f, 0.0046f)), new(0.9f, new(0f, 0.0088f)), new(0.975f, new(0f, 0.0046f)), new(1.125f, new(0f, -0.0158f)),
                    new(1.2f, new(0f, -0.02f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.15f, 0.04f)), new(0.075f, new(0.1363f, 0.04f)), new(0.15f, new(0.0973f, 0.04f)), new(0.225f, new(0.0389f, 0.04f)),
                    new(0.375f, new(-0.0989f, 0.04f)), new(0.45f, new(-0.1573f, 0.04f)), new(0.525f, new(-0.1963f, 0.04f)),
                    new(0.6f, new(-0.21f, 0.04f)), new(0.675f, new(-0.1963f, 0.04f)), new(0.75f, new(-0.1573f, 0.04f)),
                    new(0.825f, new(-0.0989f, 0.04f)), new(0.975f, new(0.0389f, 0.04f)), new(1.05f, new(0.0973f, 0.04f)),
                    new(1.125f, new(0.1363f, 0.04f)), new(1.2f, new(0.15f, 0.04f)))),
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

    public static ImmutableArray<SkeletonClip2D> All { get; } = [PersonDeath, PersonHeavyWalk, PersonHit, PersonIdle, PersonJump, PersonRun, PersonWalk];
}
