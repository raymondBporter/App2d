using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Kinematics;
using App2d.Simulation.Player;
using System.Runtime.CompilerServices;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Cast.Clips;

/// <summary>The hero's animations, for the person skeleton: getting about, the sword swings and their recoveries, the bow and the heal. Values are changes from rest, in the skeleton's own units.</summary>
public static class HeroClips
{
    private static readonly Interpolator<Vector2f, float> Straight = Interpolation.Default<Vector2f, float>();
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<Vector2f, float> Sine = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.SineInOut);
    private static readonly Interpolator<Vector2f, float> SmoothStraightX = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth).With(Vector2f.Channels.X, Interpolation.Linear<float>());
    private static readonly Interpolator<float, float> StraightTurn = Interpolation.ShortestAngle<float>();
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<float, float> SineTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.SineInOut);
    private static readonly Interpolator<float, float> StraightLayer = Interpolation.Linear<float>();
    private static readonly Interpolator<float, float> SmoothLayer = Interpolation.Linear<float>().WithProgress(Easingf.Smooth);

    [OverloadResolutionPriority(1)]
    private static Interpolator<Vector2f, float> Cubic(Vector2f c1, Vector2f c2) => Interpolation.Cubic(c1, c2);
    private static Interpolator<float, float> Cubic(float c1, float c2) => Interpolation.Cubic(c1, c2);

    public static SkeletonClip2D BalanceBackward { get; } = new("player-balance-backward", 1f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0.04f, -0.032f)), new(0.5f, new(0.056f, -0.04f)), new(1f, new(0.04f, -0.032f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.1545f, -0.0186f), Cubic(new(0.1236f, -0.0118f), new(0.1066f, -0.0083f))),
                    new(0.25f, new(0.1036f, -0.0083f), Cubic(new(0.1005f, -0.0052f), new(0.2086f, -0.0317f))),
                    new(0.75f, new(0.2045f, -0.033f), Cubic(new(0.2018f, -0.0317f), new(0.1852f, -0.0269f))),
                    new(1f, new(0.1545f, -0.0186f))),
                Turn: Track.Angle(
                    new(0f, -0.24f, Cubic(-0.1912f, -0.1645f)),
                    new(0.25f, -0.16f, SineTurn),
                    new(0.75f, -0.32f, Cubic(-0.3155f, -0.2888f)),
                    new(1f, -0.24f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0379f, -0.0019f), Cubic(new(0.0471f, -0.0029f), new(0.0522f, -0.0035f))),
                    new(0.25f, new(0.053f, -0.0037f), Sine),
                    new(0.75f, new(0.0228f, -0.0007f), Cubic(new(0.0236f, -0.0007f), new(0.0287f, -0.0011f))),
                    new(1f, new(0.0379f, -0.0019f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.3306f, 0.8037f), Cubic(new(0.4633f, 0.5581f), new(0.4227f, 0.3553f))),
                    new(0.25f, new(0.209f, 0.1954f), Cubic(new(-0.0136f, 0.0863f), new(-0.1977f, 0.1218f))),
                    new(0.5f, new(-0.3431f, 0.302f), Cubic(new(-0.467f, 0.4985f), new(-0.4444f, 0.6881f))),
                    new(0.75f, new(-0.2755f, 0.8708f), Cubic(new(-0.0615f, 1.029f), new(0.1405f, 1.0067f))),
                    new(1f, new(0.3306f, 0.8037f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.3431f, 0.302f), Cubic(new(-0.4852f, 0.5455f), new(-0.4499f, 0.7472f))),
                    new(0.25f, new(-0.2372f, 0.9071f), Cubic(new(-0.0135f, 1.0162f), new(0.1757f, 0.9818f))),
                    new(0.5f, new(0.3306f, 0.8037f), Cubic(new(0.464f, 0.6097f), new(0.4466f, 0.4216f))),
                    new(0.75f, new(0.2784f, 0.2393f), Cubic(new(0.0637f, 0.0807f), new(-0.1435f, 0.1016f))),
                    new(1f, new(-0.3431f, 0.302f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1f, new(0.016f, 0f)), new(RightLeg, 0f, 1f, new(0.032f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Constant("worried"))],
    };

    public static SkeletonClip2D BalanceForward { get; } = new("player-balance-forward", 1f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(-0.048f, -0.024f)), new(0.5f, new(-0.064f, -0.032f)), new(1f, new(-0.048f, -0.024f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0778f, -0.0047f), Cubic(new(-0.1092f, -0.0091f), new(-0.1263f, -0.0119f))),
                    new(0.25f, new(-0.1291f, -0.013f), Cubic(new(-0.1332f, -0.0111f), new(-0.0225f, 0.0021f))),
                    new(0.75f, new(-0.026f, -0.0005f), Cubic(new(-0.029f, -0.0002f), new(-0.0463f, -0.0016f))),
                    new(1f, new(-0.0778f, -0.0047f))),
                Turn: Track.Angle(
                    new(0f, 0.12f, Cubic(0.1688f, 0.1955f)),
                    new(0.25f, 0.2f, SineTurn),
                    new(0.75f, 0.04f, Cubic(0.0445f, 0.0712f)),
                    new(1f, 0.12f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.105f, -0.0148f), Cubic(new(0.1139f, -0.0174f), new(0.1187f, -0.0189f))),
                    new(0.25f, new(0.1195f, -0.0193f), Sine),
                    new(0.75f, new(0.0903f, -0.0109f), Cubic(new(0.0911f, -0.0111f), new(0.096f, -0.0124f))),
                    new(1f, new(0.105f, -0.0148f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.3617f, 0.6668f), Cubic(new(0.2794f, 0.8881f), new(0.1144f, 0.9871f))),
                    new(0.25f, new(-0.1333f, 0.9636f), Cubic(new(-0.3888f, 0.889f), new(-0.4929f, 0.7127f))),
                    new(0.5f, new(-0.4456f, 0.4346f), Cubic(new(-0.3295f, 0.1767f), new(-0.1429f, 0.0842f))),
                    new(0.75f, new(0.114f, 0.157f), Cubic(new(0.3356f, 0.2684f), new(0.4181f, 0.4383f))),
                    new(1f, new(0.3617f, 0.6668f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.4456f, 0.4346f), Cubic(new(-0.3731f, 0.2147f), new(-0.2133f, 0.1166f))),
                    new(0.25f, new(0.0336f, 0.1404f), Cubic(new(0.2898f, 0.2148f), new(0.3992f, 0.3903f))),
                    new(0.5f, new(0.3617f, 0.6668f), Cubic(new(0.2552f, 0.9237f), new(0.074f, 1.0159f))),
                    new(0.75f, new(-0.182f, 0.9432f), Cubic(new(-0.4044f, 0.8317f), new(-0.4923f, 0.6621f))),
                    new(1f, new(-0.4456f, 0.4346f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1f, new(-0.016f, 0f)), new(RightLeg, 0f, 1f, new(0f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Constant("panic"))],
    };

    public static SkeletonClip2D Celebrate { get; } = new("player-celebrate", 1.4f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, 0.0096f)), new(0.16f, new(-0.008f, -0.128f)), new(0.4f, new(0f, 0.096f), Straight),
                    new(0.62f, new(-0.008f, -0.096f)), new(0.86f, new(-0.008f, 0.0096f)), new(1.4f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.16f, new(0.1164f, -0.0105f)),
                    new(0.4f, new(-0.039f, -0.0012f), Straight), new(0.62f, new(0.0519f, -0.0021f)),
                    new(0.86f, new(-0.0195f, -0.0003f)), new(1.4f, new(-0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.16f, -0.18f), new(0.4f, 0.06f, StraightTurn), new(0.62f, -0.08f), new(0.86f, 0.03f), new(1.4f, 0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.16f, new(-0.0379f, -0.0019f)),
                    new(0.4f, new(-0.0304f, -0.0012f), Straight), new(0.62f, new(-0.0228f, -0.0007f)),
                    new(0.86f, new(-0.0304f, -0.0012f)), new(1.4f, new(-0.0304f, -0.0012f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.16f, new(-0.0585f, 0.1366f)), new(0.4f, new(-0.3194f, 1.1683f), Straight),
                    new(0.62f, new(-0.3626f, 1.0447f)), new(0.86f, new(-0.3349f, 1.1594f)), new(1.02f, new(-0.3003f, 0.9783f)),
                    new(1.18f, new(-0.3349f, 1.1594f)), new(1.4f, new(-0.3352f, 1.1494f)))),
            new(LeftLeg,
                Target: new(Smooth,
                    new(0f, new(-0.052f, 0f)), new(0.16f, new(-0.052f, 0f)), new(0.4f, new(-0.048f, 0.124f), Straight), new(0.62f, new(-0.052f, 0f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0675f, 0.0677f)), new(0.16f, new(-0.0156f, 0.1241f)), new(0.4f, new(0.2994f, 1.1311f), Straight),
                    new(0.62f, new(0.2155f, 1.091f)), new(0.86f, new(0.2849f, 1.1408f)), new(1.02f, new(0.2395f, 0.9621f)),
                    new(1.18f, new(0.2849f, 1.1408f)), new(1.4f, new(0.2846f, 1.1308f)))),
            new(RightLeg,
                Target: new(Smooth,
                    new(0f, new(0.052f, 0f)), new(0.16f, new(0.052f, 0f)), new(0.4f, new(0.032f, 0.172f), Straight), new(0.62f, new(0.052f, 0f)))),
        ],
        Contacts = [
            new(LeftLeg, 0f, 0.3f, new(-0.052f, 0f)), new(RightLeg, 0f, 0.3f, new(0.052f, 0f)), new(LeftLeg, 0.62f, 1.4f, new(-0.052f, 0f)),
            new(RightLeg, 0.62f, 1.4f, new(0.052f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "happy"), new(0.3f, "delighted")))],
    };

    public static SkeletonClip2D Climb { get; } = new("player-climb", 0.8f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.08f)), new(0.2f, new(0f, -0.064f)), new(0.4f, new(0f, -0.08f)), new(0.6f, new(0f, -0.064f)),
                    new(0.8f, new(0f, -0.08f)))),
            new(Chest,
                Move: Track.Constant(new Vector2f(0.013f, -0.0001f)),
                Turn: Track.Constant(-0.02f),
                Layer: Track.Constant(-0.35f)),
            new(LeftShoulder,
                Move: Track.Constant(new Vector2f(0.2917f, 0f)),
                Layer: Track.Constant(0.1184f)),
            new(LeftHip,
                Move: Track.Constant(new Vector2f(0.144f, 0f)),
                Layer: Track.Constant(0.0539f)),
            new(RightShoulder,
                Move: Track.Constant(new Vector2f(-0.2483f, 0f)),
                Layer: Track.Constant(-0.1934f)),
            new(RightHip,
                Move: Track.Constant(new Vector2f(-0.144f, 0f)),
                Layer: Track.Constant(-0.1539f)),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1289f, 1.137f)), new(0.2f, new(0.1343f, 0.867f)), new(0.4f, new(0.1389f, 0.6371f)),
                    new(0.6f, new(0.2123f, 0.9686f)), new(0.8f, new(0.1289f, 1.137f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.128f, 0.02f)), new(0.2f, new(0.176f, 0.284f)), new(0.4f, new(0.128f, 0.46f)), new(0.8f, new(0.128f, 0.02f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.2209f, 0.6227f)), new(0.2f, new(-0.3075f, 0.951f)), new(0.4f, new(-0.2309f, 1.1226f)),
                    new(0.6f, new(-0.2255f, 0.8526f)), new(0.8f, new(-0.2209f, 0.6227f))),
                Bend: Track.Constant(1)),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.128f, 0.46f)), new(0.4f, new(-0.128f, 0.02f)), new(0.6f, new(-0.176f, 0.284f)), new(0.8f, new(-0.128f, 0.46f))),
                Bend: Track.Constant(-1)),
        ],
        Markers = [new("view-back", 0f), new("rung-right", 0f), new("rung-left", 0.4f)],
        AttachmentStates = [PersonFace.State(Track.Constant(""))],
    };

    public static SkeletonClip2D ClimbOff { get; } = new("player-climb-off", 0.3f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, -0.08f)), new(0.08f, new(0f, -0.056f)), new(0.15f, new(0f, -0.024f)), new(0.21f, new(0f, 0.008f)),
                    new(0.3f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.013f, -0.0001f)), new(0.15f, new(0.013f, -0.0001f), Smooth), new(0.27f, new(0f, 0f)), new(0.3f, new(0f, 0f))),
                Turn: Track.Angle(
                    new(0f, -0.02f), new(0.15f, -0.02f, SmoothTurn), new(0.27f, 0f), new(0.3f, 0f)),
                Layer: Track.Linear(
                    new(0f, -0.35f), new(0.15f, -0.35f, SmoothLayer), new(0.27f, 0f), new(0.3f, 0f))),
            new(Head, Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.15f, new(0f, 0f)), new(0.3f, new(-0.0076f, -0.0001f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.2917f, 0f)), new(0.15f, new(0.2917f, 0f), Cubic(new(0.2793f, 0f), new(0.1023f, 0f))),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0.1184f), new(0.15f, 0.1184f, Cubic(-0.0157f, -0.0874f)), new(0.3f, 0f))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.144f, 0f)), new(0.15f, new(0.144f, 0f), Cubic(new(0.1472f, 0f), new(0.0599f, 0f))),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0.0539f), new(0.15f, 0.0539f, Cubic(-0.0392f, -0.0254f)), new(0.3f, 0f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.2483f, 0f)), new(0.15f, new(-0.2483f, 0f), Cubic(new(-0.2732f, 0f), new(-0.122f, 0f))),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.1934f), new(0.15f, -0.1934f, Cubic(-0.061f, 0.0563f)), new(0.3f, 0f))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.144f, 0f)), new(0.15f, new(-0.144f, 0f), Cubic(new(-0.1472f, 0f), new(-0.0599f, 0f))),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.1539f), new(0.15f, -0.1539f, Cubic(-0.0695f, 0.0704f)), new(0.3f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1289f, 1.137f)),
                    new(0.08f, new(0.4213f, 1.0891f), Cubic(new(0.5908f, 0.9603f), new(0.6644f, 0.6407f))),
                    new(0.115f, new(0.5661f, 0.417f), Cubic(new(0.5061f, 0.1826f), new(0.1667f, 0.0088f))),
                    new(0.15f, new(0.0628f, 0.0117f)), new(0.21f, new(-0.0231f, 0.005f)), new(0.3f, new(0.02f, 0.05f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.128f, 0.02f)), new(0.08f, new(0.128f, 0.004f)), new(0.15f, new(0.128f, 0f)),
                    new(0.21f, new(0.112f, 0f)), new(0.3f, new(-0.052f, 0f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.2209f, 0.6227f)),
                    new(0.08f, new(-0.4975f, 1.0207f), Cubic(new(-0.6636f, 0.9767f), new(-0.7232f, 0.5964f))),
                    new(0.115f, new(-0.6163f, 0.3933f), Cubic(new(-0.5471f, 0.1616f), new(-0.2007f, 0.0014f))),
                    new(0.15f, new(-0.0972f, 0.0085f)), new(0.21f, new(-0.0231f, 0.005f)), new(0.3f, new(0.05f, 0.065f))),
                Bend: Track.Held<int>(new(0f, 1), new(0.21f, -1))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.128f, 0.46f)), new(0.08f, new(-0.128f, 0.22f)), new(0.15f, new(-0.128f, 0f)),
                    new(0.21f, new(-0.112f, 0f)), new(0.3f, new(0.052f, 0f))),
                Bend: Track.Held<int>(new(0f, -1), new(0.21f, 1))),
        ],
        Markers = [new("view-back", 0f), new("view-profile", 0.21f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, ""), new(0.24f, "relaxed")))],
    };

    public static SkeletonClip2D ClimbOn { get; } = new("player-climb-on", 0.3f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.008f, 0.0096f)), new(0.09f, new(0f, 0.008f)), new(0.15f, new(0f, -0.024f)), new(0.22f, new(0f, -0.056f)),
                    new(0.3f, new(0f, -0.08f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.03f, new(0f, 0f), Smooth), new(0.15f, new(0.013f, -0.0001f)), new(0.3f, new(0.013f, -0.0001f))),
                Turn: Track.Angle(
                    new(0f, 0f), new(0.03f, 0f, SmoothTurn), new(0.15f, -0.02f), new(0.3f, -0.02f)),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, 0f, SmoothLayer), new(0.15f, -0.35f), new(0.3f, -0.35f))),
            new(Head, Move: Track.Of<Vector2f>(new(0f, new(-0.0076f, -0.0001f)), new(0.15f, new(0f, 0f)), new(0.3f, new(0f, 0f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f), Cubic(new(0.1023f, 0f), new(0.2793f, 0f))),
                    new(0.15f, new(0.2917f, 0f)), new(0.3f, new(0.2917f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f, Cubic(-0.0874f, -0.0157f)), new(0.15f, 0.1184f), new(0.3f, 0.1184f))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f), Cubic(new(0.0599f, 0f), new(0.1472f, 0f))),
                    new(0.15f, new(0.144f, 0f)), new(0.3f, new(0.144f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f, Cubic(-0.0254f, -0.0392f)), new(0.15f, 0.0539f), new(0.3f, 0.0539f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f), Cubic(new(-0.122f, 0f), new(-0.2732f, 0f))),
                    new(0.15f, new(-0.2483f, 0f)), new(0.3f, new(-0.2483f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f, Cubic(0.0563f, -0.061f)), new(0.15f, -0.1934f), new(0.3f, -0.1934f))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f), Cubic(new(-0.0599f, 0f), new(-0.1472f, 0f))),
                    new(0.15f, new(-0.144f, 0f)), new(0.3f, new(-0.144f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f, Cubic(0.0704f, -0.0695f)), new(0.15f, -0.1539f), new(0.3f, -0.1539f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.02f, 0.05f)), new(0.09f, new(-0.0231f, 0.005f)),
                    new(0.15f, new(0.0628f, 0.0117f), Cubic(new(0.1667f, 0.0088f), new(0.5061f, 0.1826f))),
                    new(0.185f, new(0.5661f, 0.417f), Cubic(new(0.6644f, 0.6407f), new(0.5908f, 0.9603f))),
                    new(0.22f, new(0.4213f, 1.0891f)), new(0.3f, new(0.1289f, 1.137f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.052f, 0f)), new(0.09f, new(0.112f, 0f)), new(0.15f, new(0.128f, 0f)), new(0.22f, new(0.128f, 0.004f)),
                    new(0.3f, new(0.128f, 0.02f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.05f, 0.065f)), new(0.09f, new(-0.0231f, 0.005f)),
                    new(0.15f, new(-0.0972f, 0.0085f), Cubic(new(-0.2007f, 0.0014f), new(-0.5471f, 0.1616f))),
                    new(0.185f, new(-0.6163f, 0.3933f), Cubic(new(-0.7232f, 0.5964f), new(-0.6636f, 0.9767f))),
                    new(0.22f, new(-0.4975f, 1.0207f)), new(0.3f, new(-0.2209f, 0.6227f))),
                Bend: Track.Held<int>(new(0f, -1), new(0.09f, 1))),
            new(RightLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.052f, 0f)), new(0.09f, new(-0.112f, 0f)), new(0.15f, new(-0.128f, 0f)), new(0.22f, new(-0.128f, 0.22f)),
                    new(0.3f, new(-0.128f, 0.46f))),
                Bend: Track.Held<int>(new(0f, 1), new(0.09f, -1))),
        ],
        Markers = [new("view-profile", 0f), new("view-back", 0.09f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "relaxed"), new(0.06f, "")))],
    };

    public static SkeletonClip2D Dash { get; } = new("player-dash", 0.28f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0.016f, -0.08f)), new(0.04f, new(0.048f, -0.208f)), new(0.16f, new(0.056f, -0.2f)), new(0.28f, new(0.016f, -0.056f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.2229f, -0.0394f)), new(0.04f, new(0.4286f, -0.1613f)), new(0.16f, new(0.4087f, -0.1446f)),
                    new(0.28f, new(0.1291f, -0.013f))),
                Turn: new(SmoothTurn, new(0f, -0.35f), new(0.04f, -0.72f), new(0.16f, -0.68f), new(0.28f, -0.2f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.068f, -0.0061f)), new(0.04f, new(-0.1409f, -0.0271f)), new(0.16f, new(-0.1339f, -0.0244f)),
                    new(0.28f, new(-0.0379f, -0.0019f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(-0.0934f, 0.0946f)), new(0.04f, new(-0.1799f, 0.0929f)), new(0.16f, new(-0.2427f, 0.1179f)),
                    new(0.28f, new(-0.0168f, 0.0813f)))),
            new(LeftLeg,
                Target: new(Smooth,
                    new(0f, new(-0.152f, 0.028f)), new(0.04f, new(-0.4f, 0.076f)), new(0.16f, new(-0.384f, 0.06f)), new(0.28f, new(-0.112f, 0.012f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(-0.0276f, 0.1186f)), new(0.04f, new(-0.1611f, 0.1626f)), new(0.16f, new(-0.2149f, 0.1789f)),
                    new(0.28f, new(0.1009f, 0.1051f)))),
            new(RightLeg,
                Target: new(Smooth,
                    new(0f, new(0.072f, 0.02f)), new(0.04f, new(0.192f, 0.028f)), new(0.16f, new(0.2f, 0.028f)), new(0.28f, new(0.072f, 0.004f)))),
        ],
        Markers = [new("dash-end", 0.16f)],
        AttachmentStates = [PersonFace.State(Track.Constant("determined"))],
    };

    public static SkeletonClip2D Death { get; } = new("player-death", 1.6f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, 0.0096f)), new(0.07f, new(-0.064f, -0.048f), Straight), new(0.34f, new(-0.192f, -0.144f)),
                    new(0.68f, new(-0.368f, -0.448f), Straight), new(0.92f, new(-0.48f, -0.664f), Straight), new(1.06f, new(-0.48f, -0.608f)),
                    new(1.3f, new(-0.48f, -0.664f)), new(1.6f, new(-0.48f, -0.664f))),
                Turn: new(SmoothTurn,
                    new(0f, 0f), new(0.07f, 0f, StraightTurn), new(0.34f, 0.12f), new(0.68f, 0.85f, StraightTurn), new(0.92f, 1.45f, StraightTurn),
                    new(1.06f, 1.38f), new(1.3f, 1.5f), new(1.6f, 1.5f))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.07f, new(-0.2531f, -0.0513f), Straight),
                    new(0.34f, new(-0.1921f, -0.029f)), new(0.68f, new(-0.1418f, -0.0157f), Straight),
                    new(0.92f, new(-0.0519f, -0.0021f), Straight), new(1.06f, new(-0.0778f, -0.0047f)),
                    new(1.3f, new(-0.039f, -0.0012f)), new(1.6f, new(-0.039f, -0.0012f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.03f), new(0.07f, 0.4f, StraightTurn), new(0.34f, 0.3f), new(0.68f, 0.22f, StraightTurn),
                    new(0.92f, 0.08f, StraightTurn), new(1.06f, 0.12f), new(1.3f, 0.06f), new(1.6f, 0.06f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.07f, new(-0.1195f, -0.0193f), Straight),
                    new(0.34f, new(-0.0755f, -0.0076f)), new(0.68f, new(-0.053f, -0.0037f), Straight),
                    new(0.92f, new(-0.0455f, -0.0027f), Straight), new(1.06f, new(-0.0755f, -0.0076f)),
                    new(1.3f, new(-0.0379f, -0.0019f)), new(1.6f, new(-0.0379f, -0.0019f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.07f, new(0.1869f, 0.3412f), Straight), new(0.34f, new(0.173f, 0.6141f)),
                    new(0.68f, new(0.2812f, 0.7063f), Straight), new(0.92f, new(0.0974f, 0.4309f), Straight),
                    new(1.06f, new(-0.025f, 0.4534f)), new(1.3f, new(-0.0429f, 0.4987f)), new(1.6f, new(-0.0429f, 0.4987f)))),
            new(LeftLeg,
                Target: new(Smooth,
                    new(0f, new(-0.052f, 0f)), new(0.07f, new(-0.052f, 0f), Straight), new(0.34f, new(-0.256f, 0f)),
                    new(0.68f, new(-0.032f, 0.012f), Straight), new(0.92f, new(0.256f, 0.044f), Straight), new(1.06f, new(0.272f, 0.06f)),
                    new(1.3f, new(0.288f, 0.012f)), new(1.6f, new(0.288f, 0.012f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0675f, 0.0677f)), new(0.07f, new(0.2655f, 0.3731f), Straight), new(0.34f, new(0.2664f, 0.6271f)),
                    new(0.68f, new(0.3356f, 0.5651f), Straight), new(0.92f, new(0.0474f, 0.186f), Straight),
                    new(1.06f, new(-0.047f, 0.2039f)), new(1.3f, new(-0.229f, 0.1386f)), new(1.6f, new(-0.229f, 0.1386f)))),
            new(RightLeg,
                Target: new(Smooth,
                    new(0f, new(0.052f, 0f)), new(0.07f, new(0.052f, 0f), Straight), new(0.34f, new(-0.032f, 0.028f)),
                    new(0.68f, new(0.128f, 0.14f), Straight), new(0.92f, new(0.216f, 0.092f), Straight), new(1.06f, new(0.224f, 0.116f)),
                    new(1.3f, new(0.24f, 0.036f)), new(1.6f, new(0.24f, 0.036f)))),
        ],
        Markers = [new("impact", 0.92f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "hurt"), new(0.92f, "knocked-out")))],
    };

    public static SkeletonClip2D Fall { get; } = new("player-fall", 0.6f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0f, 0.016f)), new(0.3f, new(0f, 0.024f)), new(0.6f, new(0f, 0.016f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(-0.039f, -0.0012f)), new(0.3f, new(-0.0519f, -0.0021f)), new(0.6f, new(-0.039f, -0.0012f))),
                Turn: new(SmoothTurn, new(0f, 0.06f), new(0.3f, 0.08f), new(0.6f, 0.06f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(0.0379f, -0.0019f)), new(0.3f, new(0.0493f, -0.0032f)), new(0.6f, new(0.0379f, -0.0019f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth, new(0f, new(-0.3394f, 1.1695f)), new(0.3f, new(-0.2859f, 1.2123f)), new(0.6f, new(-0.3394f, 1.1695f)))),
            new(LeftLeg, Target: new(Smooth, new(0f, new(-0.048f, 0.076f)), new(0.3f, new(-0.032f, 0.116f)), new(0.6f, new(-0.048f, 0.076f)))),
            new(RightArm,
                Target: new(Smooth, new(0f, new(0.3969f, 1.0852f)), new(0.3f, new(0.3688f, 1.1196f)), new(0.6f, new(0.3969f, 1.0852f)))),
            new(RightLeg, Target: new(Smooth, new(0f, new(0.072f, 0.188f)), new(0.3f, new(0.056f, 0.148f)), new(0.6f, new(0.072f, 0.188f)))),
        ],
        AttachmentStates = [PersonFace.State(Track.Constant("focused"))],
    };

    public static SkeletonClip2D LeftPunch { get; } = Punch("player-left-punch", LeftArm, RightArm);
    public static SkeletonClip2D RightPunch { get; } = Punch("player-right-punch", RightArm, LeftArm);

    private static SkeletonClip2D Punch(string name, LimbId strikingArm, LimbId guardArm) => new(name, .24f)
    {
        Joints = [new(Chest, Move: new(Smooth, new(0, default), new(.09f, new(.10f, 0)), new(.24f, default)))],
        Limbs =
        [
            new(strikingArm, Target: new(Smooth, new(0, new(.08f, .26f)), new(.05f, new(.04f, .42f)),
                new(.09f, new(.62f, .6f)), new(.13f, new(.62f, .6f)), new(.24f, new(.08f, .26f)))),
            new(guardArm, Target: new(Smooth, new(0, new(.08f, .26f)), new(.09f, new(.12f, .43f)), new(.24f, new(.08f, .26f)))),
        ],
        Markers = [new("strike", .09f), new("recover", .14f)],
    };

    public static SkeletonClip2D BowShot { get; } = new("player-bow-shot", 0.2f)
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

    public static SkeletonClip2D BowWallShot { get; } = new("player-bow-wall-shot", 0.3f)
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

    public static SkeletonClip2D CrossbowShot { get; } = new("player-crossbow-shot", 0.24f)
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

    public static SkeletonClip2D CrossbowWallShot { get; } = new("player-crossbow-wall-shot", 0.28f)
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

    public static SkeletonClip2D HealGather { get; } = new("player-heal-gather", 1f)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0f, 0.0096f)), new(0.25f, new(0f, -0.0224f)), new(1f, new(0f, -0.0464f)))),
            new(Chest,
                Move: new(Smooth, new(0f, new(0f, 0f)), new(0.25f, new(0.0649f, -0.0032f)), new(1f, new(0.0907f, -0.0064f))),
                Turn: new(SmoothTurn, new(0f, 0f), new(0.25f, -0.1f), new(1f, -0.14f))),
            new(Head, Move: new(Smooth, new(0f, new(0f, 0f)), new(0.25f, new(0.0605f, -0.0049f)), new(1f, new(0.0755f, -0.0076f)))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(0.15f, 0.3f)), new(0.25f, new(0.2248f, 0.5148f)), new(1f, new(0.2173f, 0.5435f)))),
            new(RightArm, Target: new(Smooth, new(0f, new(0.09f, 0.3f)), new(0.25f, new(0.189f, 0.471f)), new(1f, new(0.1833f, 0.4983f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 1f, new(-0.052f, 0f)), new(RightLeg, 0f, 1f, new(0.052f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Constant("focused"))],
    };

    public static SkeletonClip2D Hit { get; } = new("player-hit", 0.35f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, 0.0096f)), new(0.05f, new(-0.056f, -0.048f), Straight), new(0.18f, new(-0.04f, -0.048f)),
                    new(0.35f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(0.05f, new(-0.229f, -0.0417f), Straight),
                    new(0.18f, new(-0.0907f, -0.0064f)), new(0.35f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn, new(0f, -0.03f), new(0.05f, 0.36f, StraightTurn), new(0.18f, 0.14f), new(0.35f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.05f, new(-0.1123f, -0.017f), Straight),
                    new(0.18f, new(-0.0379f, -0.0019f)), new(0.35f, new(-0.0076f, -0.0001f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.05f, new(0.1733f, 0.3384f), Straight), new(0.18f, new(0.0896f, 0.209f)),
                    new(0.35f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0675f, 0.0677f)), new(0.05f, new(0.2506f, 0.3734f), Straight), new(0.18f, new(0.1348f, 0.243f)),
                    new(0.35f, new(0.0675f, 0.0677f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.35f, new(-0.052f, 0f)), new(RightLeg, 0f, 0.35f, new(0.052f, 0f))],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "hurt"), new(0.24f, "strained")))],
    };

    public static SkeletonClip2D Idle => GameResources.Shared.Get<SkeletonClip2D>("hero/idle");

    internal static SkeletonClip2D CreateIdle() => new("player-idle", 2.4f, loop: true)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, 0.0096f), SmoothStraightX), new(1.2f, new(-0.008f, 0.0032f)), new(2.4f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.0195f, -0.0003f)), new(1.2f, new(0.0032f, 0f)), new(2.4f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn, new(0f, -0.03f), new(1.2f, -0.005f), new(2.4f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(1.2f, new(0.0038f, 0f)),
                    new(2.4f, new(-0.0076f, -0.0001f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.0518f)), new(0.35f, new(0.0349f, 0.0514f)), new(1.55f, new(0.0112f, 0.0354f)),
                    new(2.4f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.0675f, 0.0677f)), new(0.35f, new(0.0645f, 0.0672f)), new(1.55f, new(0.0411f, 0.0507f)),
                    new(2.4f, new(0.0675f, 0.0677f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 2.4f, new(-0.052f, 0f)), new(RightLeg, 0f, 2.4f, new(0.052f, 0f))],
    };

    public static SkeletonClip2D Jump { get; } = new("player-jump", 0.5f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0.016f, -0.064f)), new(0.08f, new(0f, 0.016f), Straight), new(0.3f, new(0f, 0.048f)), new(0.5f, new(0f, 0.04f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.1418f, -0.0157f)), new(0.08f, new(0.026f, -0.0005f), Straight),
                    new(0.3f, new(0.0649f, -0.0032f)), new(0.5f, new(0.0519f, -0.0021f))),
                Turn: new(SmoothTurn, new(0f, -0.22f), new(0.08f, -0.04f, StraightTurn), new(0.3f, -0.1f), new(0.5f, -0.08f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0455f, -0.0027f)), new(0.08f, new(-0.0076f, -0.0001f), Straight),
                    new(0.3f, new(-0.0228f, -0.0007f)), new(0.5f, new(-0.019f, -0.0005f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(-0.1985f, 0.1205f)), new(0.08f, new(0.0819f, 0.8546f), Straight), new(0.3f, new(0.1691f, 0.469f)),
                    new(0.5f, new(0.1303f, 0.402f)))),
            new(LeftLeg,
                Target: new(Smooth,
                    new(0f, new(-0.112f, 0.028f)), new(0.08f, new(-0.064f, -0.004f), Straight), new(0.3f, new(-0.096f, 0.348f)),
                    new(0.5f, new(-0.072f, 0.284f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(-0.1356f, 0.114f)), new(0.08f, new(0.161f, 0.8778f), Straight), new(0.3f, new(0.2248f, 0.5148f)),
                    new(0.5f, new(0.1869f, 0.4467f)))),
            new(RightLeg,
                Target: new(Smooth,
                    new(0f, new(0f, 0.004f)), new(0.08f, new(-0.032f, 0.06f), Straight), new(0.3f, new(0.048f, 0.396f)),
                    new(0.5f, new(0.032f, 0.332f)))),
        ],
        Markers = [new("launch", 0f), new("apex", 0.3f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "determined"), new(0.3f, "focused")))],
    };

    public static SkeletonClip2D Land { get; } = new("player-land", 0.36f)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(-0.016f, -0.144f)), new(0.09f, new(-0.016f, -0.192f)), new(0.36f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.1796f, -0.0253f)), new(0.09f, new(0.2168f, -0.0372f)), new(0.36f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn, new(0f, -0.28f), new(0.09f, -0.34f), new(0.36f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0605f, -0.0049f)), new(0.09f, new(-0.0755f, -0.0076f)),
                    new(0.36f, new(-0.0076f, -0.0001f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.3222f, 0.2935f)), new(0.09f, new(0.3485f, 0.3596f)), new(0.36f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.3689f, 0.3485f)), new(0.09f, new(0.3917f, 0.4173f)), new(0.36f, new(0.0675f, 0.0677f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.36f, new(-0.052f, 0f)), new(RightLeg, 0f, 0.36f, new(0.052f, 0f))],
        Markers = [new("impact", 0f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "strained"), new(0.2f, "relaxed")))],
    };

    public static SkeletonClip2D SwordBackhand { get; } = new("player-sword-backhand", 0.25f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0.048f, -0.128f)), new(0.0333f, new(0.016f, -0.064f)), new(0.1f, new(0.016f, -0.064f), Straight),
                    new(0.1167f, new(0f, -0.064f), Straight), new(0.1333f, new(0.048f, -0.104f), Straight),
                    new(0.1667f, new(0.04f, -0.128f)), new(0.2333f, new(0.032f, -0.112f)), new(0.25f, new(0.032f, -0.112f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.2351f, -0.044f)), new(0.0333f, new(0.0325f, -0.0008f)),
                    new(0.1f, new(0.0325f, -0.0008f), Straight), new(0.1167f, new(-0.013f, -0.0001f), Straight),
                    new(0.1333f, new(0.1921f, -0.029f), Straight), new(0.1667f, new(0.2229f, -0.0394f)),
                    new(0.2333f, new(0.2106f, -0.0351f)), new(0.25f, new(0.2106f, -0.0351f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.37f), new(0.0333f, -0.05f), new(0.1f, -0.05f, StraightTurn), new(0.1167f, 0.02f, StraightTurn),
                    new(0.1333f, -0.3f, StraightTurn), new(0.1667f, -0.35f), new(0.2333f, -0.33f), new(0.25f, -0.33f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.068f, -0.0061f)), new(0.0333f, new(-0.0379f, -0.0019f)),
                    new(0.1f, new(-0.0379f, -0.0019f), Straight), new(0.1167f, new(-0.0304f, -0.0012f), Straight),
                    new(0.1333f, new(-0.068f, -0.0061f), Straight), new(0.1667f, new(-0.068f, -0.0061f)),
                    new(0.2333f, new(-0.0605f, -0.0049f)), new(0.25f, new(-0.0605f, -0.0049f)))),
            new(LeftShoulder,
                Move: new(Smooth,
                    new(0f, new(-0.07f, 0f)), new(0.0333f, new(-0.0423f, 0f)), new(0.1f, new(-0.0423f, 0f), Straight),
                    new(0.1167f, new(-0.0621f, 0f), Straight), new(0.1333f, new(0f, 0f), Straight),
                    new(0.1667f, new(0.0867f, 0f)), new(0.2333f, new(0.1024f, 0f)), new(0.25f, new(0.1024f, 0f))),
                Layer: new(SmoothLayer,
                    new(0f, 0.1367f), new(0.0333f, 0.0468f), new(0.1f, 0.0468f, StraightLayer),
                    new(0.1167f, 0.09f, StraightLayer), new(0.1333f, 0f, StraightLayer), new(0.1667f, -0.0366f),
                    new(0.2333f, -0.0381f), new(0.25f, -0.0381f))),
            new(RightShoulder,
                Move: new(Smooth,
                    new(0f, new(0.1046f, 0f)), new(0.0333f, new(0.0535f, 0f)), new(0.1f, new(0.0535f, 0f), Straight),
                    new(0.1167f, new(0.0842f, 0f), Straight), new(0.1333f, new(0f, 0f), Straight),
                    new(0.1667f, new(-0.0933f, 0f)), new(0.2333f, new(-0.1089f, 0f)), new(0.25f, new(-0.1089f, 0f))),
                Turn: new(SmoothTurn,
                    new(0f, -5.7523f), new(0.0333f, -3.8612f), new(0.1f, -3.8612f, StraightTurn),
                    new(0.1167f, -3.9312f, StraightTurn), new(0.1333f, -5.5638f, StraightTurn), new(0.1667f, -5.7477f),
                    new(0.2333f, -5.7065f), new(0.25f, -5.7065f)),
                Layer: new(SmoothLayer,
                    new(0f, -0.1125f), new(0.0333f, -0.0335f), new(0.1f, -0.0335f, StraightLayer),
                    new(0.1167f, -0.0697f, StraightLayer), new(0.1333f, 0f, StraightLayer), new(0.1667f, 0.0116f),
                    new(0.2333f, 0.0088f), new(0.25f, 0.0088f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(-0.091f, 0.1437f)), new(0.0333f, new(-0.1868f, 0.1816f)),
                    new(0.1f, new(-0.1868f, 0.1816f), Straight), new(0.1167f, new(-0.2392f, 0.1941f), Straight),
                    new(0.1333f, new(0.1537f, 0.2253f), Straight), new(0.1667f, new(0.2405f, 0.259f)),
                    new(0.2333f, new(0.2137f, 0.2472f)), new(0.25f, new(0.2137f, 0.2472f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.2201f, 0.0471f)), new(0.0333f, new(0.1096f, 0.0387f)),
                    new(0.1f, new(0.1654f, 0.0665f), Straight), new(0.1167f, new(0.3629f, 0.508f), Straight),
                    new(0.1333f, new(0.172f, 0.0274f), Straight), new(0.1667f, new(0.1801f, 0.0339f)),
                    new(0.2333f, new(0.189f, 0.0353f)), new(0.25f, new(0.189f, 0.0353f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.3491f, 0.518f, 0f)), new(0.0333f, new(0.1745f, 0.3931f, 0f)),
                new(0.1f, new(0.1745f, 0.3931f, 0f)), new(0.1167f, new(0.6981f, 0.3931f, 0f)),
                new(0.1333f, new(1.309f, 0.4026f, 0f)), new(0.1667f, new(0.9599f, -0.3435f, 0f)),
                new(0.2333f, new(0.3491f, -0.1355f, 0f)), new(0.25f, new(0.3491f, -0.1355f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.25f, new(-0.08f, 0f)), new(RightLeg, 0f, 0.25f, new(0.08f, 0f))],
        Markers = [
            new(WeaponMarkers.Draw, 0f), new(WeaponMarkers.Swoosh, 0.1167f), new("strike", 0.1333f), new(WeaponMarkers.SwooshEnd, 0.15f),
            new("recover", 0.2167f)],
    };

    public static SkeletonClip2D SwordDownAttack { get; } = new("player-sword-down-attack", 0.25f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0f, 0.032f), Straight), new(0.04f, new(0f, 0.048f)), new(0.18f, new(0f, 0.048f)), new(0.25f, new(0f, 0.04f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0f, 0f), Straight), new(0.04f, new(0.1291f, -0.013f)), new(0.18f, new(0.1418f, -0.0157f)),
                    new(0.25f, new(0.0778f, -0.0047f))),
                Turn: new(SmoothTurn, new(0f, 0f, StraightTurn), new(0.04f, -0.2f), new(0.18f, -0.22f), new(0.25f, -0.12f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(0f, 0f), Straight), new(0.04f, new(0.0605f, -0.0049f)), new(0.18f, new(0.068f, -0.0061f)),
                    new(0.25f, new(0.0304f, -0.0012f)))),
            new(RightShoulder,
                Turn: new(SmoothTurn, new(0f, -1.6908f, StraightTurn), new(0.04f, -1.3708f), new(0.18f, -1.3508f), new(0.25f, -1.13f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.07f, 0.25f), Straight), new(0.04f, new(0.199f, 0.2058f)), new(0.18f, new(0.2008f, 0.1886f)),
                    new(0.25f, new(0.0894f, 0.1608f)))),
            new(LeftLeg,
                Target: new(Smooth,
                    new(0f, new(-0.064f, 0.268f), Straight), new(0.04f, new(-0.096f, 0.396f)), new(0.18f, new(-0.096f, 0.412f)),
                    new(0.25f, new(-0.072f, 0.316f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(-0.0098f, 0.4829f), Straight), new(0.04f, new(0.4951f, 0.6298f)), new(0.18f, new(0.5113f, 0.6189f)),
                    new(0.25f, new(0.434f, 0.5632f)))),
            new(RightLeg,
                Target: new(Smooth,
                    new(0f, new(0.032f, 0.316f), Straight), new(0.04f, new(0.016f, 0.428f)), new(0.18f, new(0.016f, 0.444f)),
                    new(0.25f, new(0.032f, 0.348f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(1.1345f, 0.2618f, 0f)), new(0.04f, new(0.2618f, 0f, 0f)), new(0.18f, new(0.2618f, 0f, 0f)),
                new(0.25f, new(0.5236f, 0f, 0f)))),
        ],
        // Downward contact starts immediately and lasts for the first two authored poses.
        Markers = [new(WeaponMarkers.Draw, 0f), new("strike", 0f), new("recover", 2f / 24f)],
        AttachmentStates = [PersonFace.State(Track.Constant("determined"))],
    };

    public static SkeletonClip2D SwordForehand { get; } = new("player-sword-forehand", 0.25f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.032f, -0.112f), Smooth), new(0.0333f, new(-0.016f, -0.048f), Smooth), new(0.1f, new(-0.016f, -0.048f)),
                    new(0.1167f, new(0.008f, -0.064f)), new(0.1333f, new(0.048f, -0.088f)), new(0.1667f, new(0.048f, -0.136f), Smooth),
                    new(0.2333f, new(0.048f, -0.128f), Smooth), new(0.25f, new(0.048f, -0.128f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.2106f, -0.0351f), Smooth), new(0.0333f, new(-0.0325f, -0.0008f), Smooth), new(0.1f, new(-0.0325f, -0.0008f)),
                    new(0.1167f, new(0.0649f, -0.0032f)), new(0.1333f, new(0.2045f, -0.033f)), new(0.1667f, new(0.2531f, -0.0513f), Smooth),
                    new(0.2333f, new(0.2351f, -0.044f), Smooth), new(0.25f, new(0.2351f, -0.044f))),
                Turn: Track.Angle(
                    new(0f, -0.33f, SmoothTurn), new(0.0333f, 0.05f, SmoothTurn), new(0.1f, 0.05f), new(0.1167f, -0.1f), new(0.1333f, -0.32f),
                    new(0.1667f, -0.4f, SmoothTurn), new(0.2333f, -0.37f, SmoothTurn), new(0.25f, -0.37f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0605f, -0.0049f), Smooth), new(0.0333f, new(-0.0228f, -0.0007f), Smooth), new(0.1f, new(-0.0228f, -0.0007f)),
                    new(0.1167f, new(-0.0379f, -0.0019f)), new(0.1333f, new(-0.068f, -0.0061f)), new(0.1667f, new(-0.0755f, -0.0076f), Smooth),
                    new(0.2333f, new(-0.068f, -0.0061f), Smooth), new(0.25f, new(-0.068f, -0.0061f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.1024f, 0f), Smooth), new(0.0333f, new(0.1183f, 0f), Smooth), new(0.1f, new(0.1183f, 0f)),
                    new(0.1167f, new(0.0558f, 0f)), new(0.1333f, new(-0.066f, 0f)), new(0.1667f, new(-0.0698f, 0f), Smooth),
                    new(0.2333f, new(-0.07f, 0f), Smooth), new(0.25f, new(-0.07f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.0381f, SmoothLayer), new(0.0333f, -0.0382f, SmoothLayer), new(0.1f, -0.0382f), new(0.1167f, -0.0295f),
                    new(0.1333f, 0.1053f), new(0.1667f, 0.1526f, SmoothLayer), new(0.2333f, 0.1367f, SmoothLayer), new(0.25f, 0.1367f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.1089f, 0f), Smooth), new(0.0333f, new(-0.1242f, 0f), Smooth), new(0.1f, new(-0.1242f, 0f)),
                    new(0.1167f, new(-0.0617f, 0f)), new(0.1333f, new(0.0922f, 0f)), new(0.1667f, new(0.1088f, 0f), Smooth),
                    new(0.2333f, new(0.1046f, 0f), Smooth), new(0.25f, new(0.1046f, 0f))),
                Turn: Track.Angle(
                    new(0f, -5.7065f, SmoothTurn), new(0.0333f, -3.9943f, SmoothTurn), new(0.1f, -3.9943f), new(0.1167f, -3.7921f),
                    new(0.1333f, -5.7407f), new(0.1667f, -5.8149f, SmoothTurn), new(0.2333f, -5.7523f, SmoothTurn), new(0.25f, -5.7523f)),
                Layer: Track.Linear(
                    new(0f, 0.0088f, SmoothLayer), new(0.0333f, 0.0045f, SmoothLayer), new(0.1f, 0.0045f), new(0.1167f, 0.0132f),
                    new(0.1333f, -0.0833f), new(0.1667f, -0.1278f, SmoothLayer), new(0.2333f, -0.1125f, SmoothLayer), new(0.25f, -0.1125f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.2137f, 0.2472f), Smooth), new(0.0333f, new(0.1278f, 0.2016f), Smooth), new(0.1f, new(0.1278f, 0.2016f)),
                    new(0.1167f, new(0.0657f, 0.1973f)), new(0.1333f, new(-0.0941f, 0.1441f)), new(0.1667f, new(-0.0889f, 0.1474f), Smooth),
                    new(0.2333f, new(-0.091f, 0.1437f), Smooth), new(0.25f, new(-0.091f, 0.1437f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.189f, 0.0353f), Smooth), new(0.0333f, new(0.5464f, 0.7757f), Smooth), new(0.1f, new(0.5464f, 0.7757f)),
                    new(0.1167f, new(-0.0739f, 0.5311f)), new(0.1333f, new(0.2697f, 0.0682f)), new(0.1667f, new(0.2098f, 0.044f), Smooth),
                    new(0.2333f, new(0.2201f, 0.0471f), Smooth), new(0.25f, new(0.2201f, 0.0471f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.3491f, -0.1355f, 0f)), new(0.0333f, new(0.1745f, -0.184f, 0f)),
                new(0.0833f, new(0.5236f, -0.184f, 0f)), new(0.1f, new(0.5236f, -0.184f, 0f)),
                new(0.1167f, new(1.2217f, -0.9025f, 0f)), new(0.1333f, new(1.309f, -0.3411f, 0f)),
                new(0.1667f, new(0.9599f, 0.697f, 0f)), new(0.2333f, new(0.3491f, 0.518f, 0f)),
                new(0.25f, new(0.3491f, 0.518f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.25f, new(-0.08f, 0f)), new(RightLeg, 0f, 0.25f, new(0.08f, 0f))],
        Markers = [
            new(WeaponMarkers.Draw, 0f), new(WeaponMarkers.Swoosh, 0.1f), new("strike", 0.1333f), new(WeaponMarkers.SwooshEnd, 0.15f),
            new("recover", 0.2167f)],
    };

    public static SkeletonClip2D SwordPutAway { get; } = new("player-sword-put-away", 0.4833f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0.048f, -0.128f)), new(0.1833f, new(0.048f, -0.128f)), new(0.2633f, new(0.008f, -0.04f), Straight),
                    new(0.3333f, new(-0.008f, 0.0096f), Straight), new(0.4833f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.2351f, -0.044f)), new(0.1833f, new(0.2351f, -0.044f)),
                    new(0.2633f, new(0.013f, -0.0001f), Straight), new(0.3333f, new(-0.026f, -0.0005f), Straight),
                    new(0.4033f, new(-0.013f, -0.0001f)), new(0.4833f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.37f), new(0.1833f, -0.37f), new(0.2633f, -0.02f, StraightTurn), new(0.3333f, 0.04f, StraightTurn),
                    new(0.4033f, 0.02f), new(0.4833f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.068f, -0.0061f)), new(0.1833f, new(-0.068f, -0.0061f)), new(0.2633f, new(-0.0228f, -0.0007f), Straight),
                    new(0.4033f, new(-0.0076f, -0.0001f)), new(0.4833f, new(-0.0076f, -0.0001f)))),
            new(LeftShoulder,
                Move: new(Smooth,
                    new(0f, new(-0.07f, 0f)), new(0.1833f, new(-0.07f, 0f)), new(0.2633f, new(0.0266f, 0f), Straight),
                    new(0.3333f, new(0.0867f, 0f), Straight), new(0.4033f, new(0.0558f, 0f)), new(0.4833f, new(0f, 0f))),
                Layer: new(SmoothLayer,
                    new(0f, 0.1367f), new(0.1833f, 0.1367f), new(0.2633f, -0.0172f, StraightLayer),
                    new(0.3333f, -0.0366f, StraightLayer), new(0.4033f, -0.0295f), new(0.4833f, 0f))),
            new(RightShoulder,
                Move: new(Smooth,
                    new(0f, new(0.1046f, 0f)), new(0.1833f, new(0.1046f, 0f)), new(0.2633f, new(-0.0303f, 0f), Straight),
                    new(0.3333f, new(-0.0933f, 0f), Straight), new(0.4033f, new(-0.0617f, 0f)), new(0.4833f, new(0f, 0f))),
                Turn: new(SmoothTurn,
                    new(0f, -5.7523f), new(0.1833f, -5.7523f), new(0.2633f, -4.6632f, StraightTurn),
                    new(0.3333f, -2.8232f, StraightTurn), new(0.4033f, -1.6908f), new(0.4833f, -1.6408f)),
                Layer: new(SmoothLayer,
                    new(0f, -0.1125f), new(0.1833f, -0.1125f), new(0.2633f, 0.0093f, StraightLayer),
                    new(0.3333f, 0.0116f, StraightLayer), new(0.4033f, 0.0132f), new(0.4833f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(-0.091f, 0.1437f)), new(0.1833f, new(-0.091f, 0.1437f)),
                    new(0.2633f, new(-0.0184f, 0.0701f), Straight), new(0.3333f, new(-0.014f, 0.0489f), Straight),
                    new(0.4033f, new(0.008f, 0.0491f)), new(0.4833f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.2201f, 0.0471f)), new(0.1833f, new(0.2201f, 0.0471f)),
                    new(0.2633f, new(0.4483f, 0.5555f), Straight), new(0.3333f, new(-0.1539f, 0.1417f), Straight),
                    new(0.4033f, new(-0.0172f, 0.5441f)), new(0.4833f, new(0.5441f, 0.788f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.3491f, 0.518f, 0f)), new(0.1833f, new(0.3491f, 0.518f, 0f)), new(0.2633f, new(0f, 0f, 0f)),
                new(0.4833f, new(0f, 0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.4833f, new(-0.08f, 0f)), new(RightLeg, 0f, 0.4833f, new(0.08f, 0f))],
        Markers = [new(WeaponMarkers.Sheathe, 0.4033f)],
    };

    public static SkeletonClip2D SwordPutAwayBackhand { get; } = new("player-sword-put-away-backhand", 0.4833f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0.032f, -0.112f)), new(0.1833f, new(0.032f, -0.112f)), new(0.2633f, new(0.008f, -0.04f), Straight),
                    new(0.3333f, new(-0.008f, 0.0096f), Straight), new(0.4833f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.2106f, -0.0351f)), new(0.1833f, new(0.2106f, -0.0351f)),
                    new(0.2633f, new(0.013f, -0.0001f), Straight), new(0.3333f, new(-0.026f, -0.0005f), Straight),
                    new(0.4033f, new(-0.013f, -0.0001f)), new(0.4833f, new(0.0195f, -0.0003f))),
                Turn: new(SmoothTurn,
                    new(0f, -0.33f), new(0.1833f, -0.33f), new(0.2633f, -0.02f, StraightTurn), new(0.3333f, 0.04f, StraightTurn),
                    new(0.4033f, 0.02f), new(0.4833f, -0.03f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0605f, -0.0049f)), new(0.1833f, new(-0.0605f, -0.0049f)), new(0.2633f, new(-0.0228f, -0.0007f), Straight),
                    new(0.4033f, new(-0.0076f, -0.0001f)), new(0.4833f, new(-0.0076f, -0.0001f)))),
            new(LeftShoulder,
                Move: new(Smooth,
                    new(0f, new(0.1024f, 0f)), new(0.1833f, new(0.1024f, 0f)), new(0.2633f, new(0.0266f, 0f), Straight),
                    new(0.3333f, new(0.0867f, 0f), Straight), new(0.4033f, new(0.0558f, 0f)), new(0.4833f, new(0f, 0f))),
                Layer: new(SmoothLayer,
                    new(0f, -0.0381f), new(0.1833f, -0.0381f), new(0.2633f, -0.0172f, StraightLayer),
                    new(0.3333f, -0.0366f, StraightLayer), new(0.4033f, -0.0295f), new(0.4833f, 0f))),
            new(RightShoulder,
                Move: new(Smooth,
                    new(0f, new(-0.1089f, 0f)), new(0.1833f, new(-0.1089f, 0f)), new(0.2633f, new(-0.0303f, 0f), Straight),
                    new(0.3333f, new(-0.0933f, 0f), Straight), new(0.4033f, new(-0.0617f, 0f)), new(0.4833f, new(0f, 0f))),
                Turn: new(SmoothTurn,
                    new(0f, -5.7065f), new(0.1833f, -5.7065f), new(0.2633f, -4.6632f, StraightTurn),
                    new(0.3333f, -2.8232f, StraightTurn), new(0.4033f, -1.6908f), new(0.4833f, -1.6408f)),
                Layer: new(SmoothLayer,
                    new(0f, 0.0088f), new(0.1833f, 0.0088f), new(0.2633f, 0.0093f, StraightLayer),
                    new(0.3333f, 0.0116f, StraightLayer), new(0.4033f, 0.0132f), new(0.4833f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.2137f, 0.2472f)), new(0.1833f, new(0.2137f, 0.2472f)),
                    new(0.2633f, new(-0.0184f, 0.0701f), Straight), new(0.3333f, new(-0.014f, 0.0489f), Straight),
                    new(0.4033f, new(0.008f, 0.0491f)), new(0.4833f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.189f, 0.0353f)), new(0.1833f, new(0.189f, 0.0353f)),
                    new(0.2633f, new(0.4483f, 0.5555f), Straight), new(0.3333f, new(-0.1539f, 0.1417f), Straight),
                    new(0.4033f, new(-0.0172f, 0.5441f)), new(0.4833f, new(0.5441f, 0.788f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.3491f, -0.1355f, 0f)), new(0.1833f, new(0.3491f, -0.1355f, 0f)), new(0.2633f, new(0f, 0f, 0f)),
                new(0.4833f, new(0f, 0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.4833f, new(-0.08f, 0f)), new(RightLeg, 0f, 0.4833f, new(0.08f, 0f))],
        Markers = [new(WeaponMarkers.Sheathe, 0.4033f)],
    };

    public static SkeletonClip2D SwordSheathe { get; } = new("player-sword-sheathe", 0.42f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.024f, -0.056f), Smooth), new(0.12f, new(0.008f, -0.04f)), new(0.22f, new(-0.008f, 0.0096f)),
                    new(0.42f, new(-0.008f, 0.0096f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0778f, -0.0047f), Smooth), new(0.12f, new(0.013f, -0.0001f)),
                    new(0.22f, new(-0.026f, -0.0005f)), new(0.3f, new(-0.013f, -0.0001f), Smooth),
                    new(0.42f, new(0.0195f, -0.0003f))),
                Turn: Track.Angle(
                    new(0f, -0.12f, SmoothTurn), new(0.12f, -0.02f), new(0.22f, 0.04f), new(0.3f, 0.02f, SmoothTurn), new(0.42f, -0.03f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0304f, -0.0012f), Smooth), new(0.12f, new(-0.0228f, -0.0007f)),
                    new(0.22f, new(-0.0152f, -0.0003f)), new(0.3f, new(-0.0076f, -0.0001f), Smooth),
                    new(0.42f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder,
                Turn: Track.Angle(
                    new(0f, -0.1f, SmoothTurn), new(0.12f, 1.62f), new(0.22f, 3.46f), new(0.3f, 4.5924f, SmoothTurn), new(0.42f, 4.6424f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.0448f, 0.1043f), Smooth), new(0.12f, new(-0.0184f, 0.0701f)), new(0.22f, new(-0.014f, 0.0489f)),
                    new(0.3f, new(0.008f, 0.0491f), Smooth), new(0.42f, new(0.038f, 0.0518f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.2025f, 0.4072f), Smooth), new(0.12f, new(0.4498f, 0.5857f)), new(0.22f, new(-0.0653f, 0.1125f)),
                    new(0.3f, new(-0.0098f, 0.4829f), Smooth), new(0.42f, new(0.5441f, 0.788f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0.3491f, 0f, 0f)), new(0.12f, new(1.1345f, -0.3142f, 0f)), new(0.22f, new(0.4363f, -0.1745f, 0f)),
                new(0.3f, new(0f, 0f, 0f)), new(0.42f, new(0f, 0f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.42f, new(-0.052f, 0f)), new(RightLeg, 0f, 0.42f, new(0.052f, 0f))],
        Markers = [new(WeaponMarkers.Sheathe, 0.3f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.3f, "relaxed")))],
    };

    public static SkeletonClip2D SwordSideCut { get; } = new("player-sword-side-cut", 0.1667f)
    {
        Joints =
        [
            new(Hips,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.024f, -0.032f)), new(0.0167f, new(-0.024f, -0.04f)), new(0.0333f, new(-0.016f, -0.048f)),
                    new(0.05f, new(0.048f, -0.088f)), new(0.0833f, new(0.048f, -0.136f), Smooth),
                    new(0.15f, new(0.048f, -0.128f), Smooth), new(0.1667f, new(0.048f, -0.128f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0649f, -0.0032f)), new(0.0167f, new(-0.0195f, -0.0003f)),
                    new(0.0333f, new(-0.0325f, -0.0008f)), new(0.05f, new(0.2045f, -0.033f)),
                    new(0.0833f, new(0.2531f, -0.0513f), Smooth), new(0.15f, new(0.2351f, -0.044f), Smooth),
                    new(0.1667f, new(0.2351f, -0.044f))),
                Turn: Track.Angle(
                    new(0f, 0.1f), new(0.0167f, 0.03f), new(0.0333f, 0.05f), new(0.05f, -0.32f), new(0.0833f, -0.4f, SmoothTurn),
                    new(0.15f, -0.37f, SmoothTurn), new(0.1667f, -0.37f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0076f, -0.0001f)), new(0.0167f, new(-0.0076f, -0.0001f)),
                    new(0.0333f, new(-0.0228f, -0.0007f)), new(0.05f, new(-0.068f, -0.0061f)),
                    new(0.0833f, new(-0.0755f, -0.0076f), Smooth), new(0.15f, new(-0.068f, -0.0061f), Smooth),
                    new(0.1667f, new(-0.068f, -0.0061f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0867f, 0f)), new(0.0167f, new(0.1183f, 0f)), new(0.0333f, new(0.1183f, 0f)),
                    new(0.05f, new(-0.066f, 0f)), new(0.0833f, new(-0.0698f, 0f), Smooth),
                    new(0.15f, new(-0.07f, 0f), Smooth), new(0.1667f, new(-0.07f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.0366f), new(0.0167f, -0.0382f), new(0.0333f, -0.0382f), new(0.05f, 0.1053f),
                    new(0.0833f, 0.1526f, SmoothLayer), new(0.15f, 0.1367f, SmoothLayer), new(0.1667f, 0.1367f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0933f, 0f)), new(0.0167f, new(-0.1242f, 0f)), new(0.0333f, new(-0.1242f, 0f)),
                    new(0.05f, new(0.0922f, 0f)), new(0.0833f, new(0.1088f, 0f), Smooth),
                    new(0.15f, new(0.1046f, 0f), Smooth), new(0.1667f, new(0.1046f, 0f))),
                Turn: Track.Angle(
                    new(0f, -1.6908f), new(0.0167f, -1.7708f), new(0.0333f, -3.9943f), new(0.05f, -5.7407f),
                    new(0.0833f, -5.8149f, SmoothTurn), new(0.15f, -5.7523f, SmoothTurn), new(0.1667f, -5.7523f)),
                Layer: Track.Linear(
                    new(0f, 0.0116f), new(0.0167f, 0.0045f), new(0.0333f, 0.0045f), new(0.05f, -0.0833f),
                    new(0.0833f, -0.1278f, SmoothLayer), new(0.15f, -0.1125f, SmoothLayer), new(0.1667f, -0.1125f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.0375f, 0.1206f)), new(0.0167f, new(0.1161f, 0.1854f)), new(0.0333f, new(0.1278f, 0.2016f)),
                    new(0.05f, new(-0.0941f, 0.1441f)), new(0.0833f, new(-0.0889f, 0.1474f), Smooth),
                    new(0.15f, new(-0.091f, 0.1437f), Smooth), new(0.1667f, new(-0.091f, 0.1437f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.021f, 0.5755f)), new(0.0167f, new(-0.5105f, 0.2458f)), new(0.0333f, new(0.5464f, 0.7757f)),
                    new(0.05f, new(0.2697f, 0.0682f)), new(0.0833f, new(0.2098f, 0.044f), Smooth),
                    new(0.15f, new(0.2201f, 0.0471f), Smooth), new(0.1667f, new(0.2201f, 0.0471f)))),
        ],
        Mounts =
        [
            new(SwordHand, Track.Of<Vector3f>(
                new(0f, new(0f, 0f, 0f)), new(0.0167f, new(0f, 0f, 0f)), new(0.0333f, new(0.5236f, -0.184f, 0f)),
                new(0.05f, new(1.309f, -0.3411f, 0f)), new(0.0833f, new(0.9599f, 0.697f, 0f)),
                new(0.15f, new(0.3491f, 0.518f, 0f)), new(0.1667f, new(0.3491f, 0.518f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.1667f, new(-0.08f, 0f)), new(RightLeg, 0f, 0.1667f, new(0.08f, 0f))],
        Markers = [
            new(WeaponMarkers.Draw, 0.0167f), new(WeaponMarkers.Swoosh, 0.0333f), new("strike", 0.05f), new(WeaponMarkers.SwooshEnd, 0.0667f),
            new("recover", 0.1333f)],
    };

    public static SkeletonClip2D WallGrip { get; } = new("player-wall-grip", 1.2f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(-0.064f, -0.08f)), new(0.6f, new(-0.064f, -0.092f)), new(1.2f, new(-0.064f, -0.08f)))),
            new(Chest,
                Move: new(Smooth,
                    new(0f, new(0.3116f, -0.0796f)), new(0.6f, new(0.3002f, -0.0735f)), new(1.2f, new(0.3116f, -0.0796f))),
                Turn: new(SmoothTurn, new(0f, -0.5f), new(0.6f, -0.48f), new(1.2f, -0.5f))),
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.1123f, -0.017f)), new(0.6f, new(-0.105f, -0.0148f)), new(1.2f, new(-0.1123f, -0.017f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth, new(0f, new(-1.2734f, 1.1629f)), new(0.6f, new(-1.2492f, 1.1854f)), new(1.2f, new(-1.2734f, 1.1629f)))),
            new(LeftLeg, Target: new(Smooth, new(0f, new(-0.272f, 0.028f)), new(0.6f, new(-0.272f, 0.02f)), new(1.2f, new(-0.272f, 0.028f)))),
            new(RightArm,
                Target: new(Smooth, new(0f, new(0.3852f, 0.3071f)), new(0.6f, new(0.3953f, 0.3528f)), new(1.2f, new(0.3852f, 0.3071f)))),
            new(RightLeg, Target: new(Smooth, new(0f, new(-0.048f, 0.14f)), new(0.6f, new(-0.032f, 0.124f)), new(1.2f, new(-0.048f, 0.14f)))),
        ],
        AttachmentStates = [PersonFace.State(Track.Constant("strained"))],
    };

    public static SkeletonClip2D ShieldBash { get; } = new("player-shield-bash", 0.38f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(-0.008f, 0.0096f)), new(0.05f, new(-0.028f, -0.024f)),
                    new(0.1f, new(0.092f, -0.048f), Straight), new(0.24f, new(0.092f, -0.048f)),
                    new(0.38f, new(0f, 0f)))),
            new(Chest,
                Turn: new(SmoothTurn,
                    new(0f, -0.02f), new(0.05f, 0.07f),
                    new(0.1f, -0.18f, StraightTurn), new(0.24f, -0.18f),
                    new(0.38f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.038f, 0.052f)), new(0.05f, new(-0.02f, 0.09f)),
                    new(0.1f, new(0.86f, 0.18f), Straight), new(0.24f, new(0.86f, 0.18f)),
                    new(0.38f, new(0.5f, 0.12f)))),
            new(RightArm,
                Target: new(Smooth,
                    new(0f, new(0.068f, 0.068f)), new(0.1f, new(-0.12f, 0.12f)),
                    new(0.24f, new(-0.12f, 0.12f)), new(0.38f, new(0.068f, 0.068f)))),
        ],
        Mounts =
        [
            new(LeftGrip, Track.Of<Vector3f>(
                new(0f, new(0.20f, -0.58f, -0.16f)),
                new(0.05f, new(0.12f, -0.40f, -0.08f)),
                new(0.1f, new(0f, -1.25f, 0f)),
                new(0.24f, new(0f, -1.22f, 0f)),
                new(0.38f, new(0f, -1.16f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.38f, new(-0.052f, 0f)), new(RightLeg, 0f, 0.38f, new(0.052f, 0f))],
        Markers = [new("pullback", 0.04f), new("strike", 0.1f), new("recover", 0.24f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "determined"), new(0.1f, "angry"), new(0.26f, "focused")))],
    };
}
