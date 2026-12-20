using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Cast.Clips;

/// <summary>Shared humanoid animations, for <see cref="PersonSkeleton"/> and builds derived from it. Values are changes from rest, in the standard skeleton's units.</summary>
public static partial class HumanoidClips
{
    private static Interpolator<Vector2f, float> Straight => Interpolation.Default<Vector2f, float>();
    private static Interpolator<Vector2f, float> Smooth => Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static Interpolator<Vector2f, float> Sine => Interpolation.Default<Vector2f, float>().WithProgress(Easingf.SineInOut);
    private static Interpolator<Vector2f, float> SmoothStraightX => Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth).With(Vector2f.Channels.X, Interpolation.Linear<float>());
    private static Interpolator<float, float> StraightTurn => Interpolation.ShortestAngle<float>();
    private static Interpolator<float, float> SmoothTurn => Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
    private static Interpolator<float, float> StraightLayer => Interpolation.Linear<float>();
    private static Interpolator<float, float> SmoothLayer => Interpolation.Linear<float>().WithProgress(Easingf.Smooth);
    private static Interpolator<Vector3f, float> StraightOrient => Interpolation.Default<Vector3f, float>();
    private static Interpolator<Vector3f, float> SmoothOrient => Interpolation.Default<Vector3f, float>().WithProgress(Easingf.Smooth);

    [OverloadResolutionPriority(1)]
    private static Interpolator<Vector2f, float> Cubic(Vector2f c1, Vector2f c2) => Interpolation.Cubic(c1, c2);
    private static Interpolator<float, float> Cubic(float c1, float c2) => Interpolation.Cubic(c1, c2);

    public static SkeletonClip2D BalanceBackward { get; } = new("humanoid-balance-backward", 1f, loop: true)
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
                    new(0.25f, -0.16f, Interpolation.ShortestAngle<float>().WithProgress(Easingf.SineInOut)),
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

    public static SkeletonClip2D BalanceForward { get; } = new("humanoid-balance-forward", 1f, loop: true)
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
                    new(0.25f, 0.2f, Interpolation.ShortestAngle<float>().WithProgress(Easingf.SineInOut)),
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

    public static SkeletonClip2D Celebrate { get; } = new("humanoid-celebrate", 1.4f)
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

    public static SkeletonClip2D ChargeBrake { get; } = new("humanoid-charge-brake", 0.5f)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth,
                new(0f, new(0f, -0.06f)), new(0.2f, new(0.05f, -0.13f)), new(0.5f, Vector2f.Zero))),
        ],
        Limbs =
        [
            new(LeftLeg, Target: new(Smooth,
                new(0f, new(0.14f, 0f)), new(0.22f, new(0.2f, 0f)), new(0.5f, Vector2f.Zero))),
            new(RightLeg, Target: new(Smooth,
                new(0f, new(-0.08f, 0f)), new(0.22f, new(-0.04f, 0f)), new(0.5f, Vector2f.Zero))),
        ],
    };

    public static SkeletonClip2D Climb { get; } = new("humanoid-climb", 0.8f, loop: true)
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

    public static SkeletonClip2D ClimbOff { get; } = new("humanoid-climb-off", 0.3f)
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

    public static SkeletonClip2D ClimbOn { get; } = new("humanoid-climb-on", 0.3f)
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

    public static SkeletonClip2D Dash { get; } = new("humanoid-dash", 0.28f)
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

    public static SkeletonClip2D Death { get; } = new("humanoid-death", 1.1f)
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

    public static SkeletonClip2D Fall { get; } = new("humanoid-fall", 0.6f, loop: true)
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

    public static SkeletonClip2D FootScrape { get; } = new("humanoid-foot-scrape", 0.55f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth,
                new(0f, Vector2f.Zero), new(0.25f, new(-0.04f, -0.07f)), new(0.55f, new(-0.03f, -0.05f)))),
        ],
        Limbs =
        [
            new(RightLeg, Target: new(Smooth,
                new(0f, Vector2f.Zero), new(0.16f, new(0.1f, 0.08f)), new(0.26f, new(0.14f, 0f)),
                new(0.44f, new(-0.14f, 0f)), new(0.55f, Vector2f.Zero))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.55f, new(-0.04f, 0f))],
        Markers = [new("scrape", 0.24f)],
    };

    public static SkeletonClip2D Gather { get; } = new("humanoid-gather", 1f)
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

    public static SkeletonClip2D HeavyDeath { get; } = new("humanoid-heavy-death", 1.6f)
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

    public static SkeletonClip2D HeavyWalk { get; } = new("humanoid-heavy-walk", 1.56f, loop: true)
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

    public static SkeletonClip2D Hit { get; } = new("humanoid-hit", 0.3f)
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

    public static SkeletonClip2D Idle { get; } = new("humanoid-idle", 2f, loop: true)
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

    public static SkeletonClip2D Jump { get; } = new("humanoid-jump", 0.5f)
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

    public static SkeletonClip2D Land { get; } = new("humanoid-land", 0.36f)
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

    public static SkeletonClip2D ReadyIdle => GameResources.Shared.Get<SkeletonClip2D>("humanoid/ready-idle");

    internal static SkeletonClip2D CreateReadyIdle() => new("humanoid-ready-idle", 2.4f, loop: true)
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

    /// <summary>
    /// Seated on a mount: the idle from the waist up, the hips still, and a leg hanging down each side with the knee a little forward.
    /// The mount carries the rider, so nothing here touches the ground.
    /// </summary>
    public static SkeletonClip2D Ride(SkeletonClip2D idle) => new("humanoid-ride", idle.Duration, loop: true)
    {
        Joints = [.. idle.Joints.Where(track => UpperBody.Joints.Contains(track.Joint))],
        Limbs =
        [
            .. idle.Limbs.Where(track => UpperBody.Limbs.Contains(track.Limb)),
            new(LeftLeg, Target: Track.Of<Vector2f>(new(0f, new(.14f, .1f)), new(idle.Duration, new(.14f, .1f)))),
            new(RightLeg, Target: Track.Of<Vector2f>(new(0f, new(.1f, .09f)), new(idle.Duration, new(.1f, .09f)))),
        ],
        Mounts = idle.Mounts,
        AttachmentStates = idle.AttachmentStates,
    };

    public static SkeletonClip2D Run { get; } = new("humanoid-run", 0.72f, loop: true)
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

    public static SkeletonClip2D StaggerHit { get; } = new("humanoid-stagger-hit", 0.35f)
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

    public static SkeletonClip2D StandingJump { get; } = new("humanoid-standing-jump", 0.9f)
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

    public static SkeletonClip2D Walk { get; } = new("humanoid-walk", 1.2f, loop: true)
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

    /// <summary>The humanoid walk with the off-hand guard held out in front.</summary>
    public static SkeletonClip2D GuardWalk { get; } = new("humanoid-guard-walk", 1.2f, loop: true)
    {
        Joints = Walk.Joints,
        Limbs = [new(LeftArm, Target: Track.Constant(new Vector2f(0.5f, 0.12f))), .. Walk.Limbs.Where(limb => limb.Limb != LeftArm)],
        Mounts = [new(LeftGrip, Track.Constant(new Vector3f(0f, -1.16f, 0f)))],
        Contacts = Walk.Contacts,
        Travel = Walk.Travel,
    };

    public static SkeletonClip2D WallGrip { get; } = new("humanoid-wall-grip", 1.2f, loop: true)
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

    private static readonly Lazy<ImmutableArray<SkeletonClip2D>> AllClips = new(CreateAll);

    private static ImmutableArray<SkeletonClip2D> CreateAll() =>
    [
        BalanceBackward, BalanceForward, Celebrate, ChargeBrake, Climb, ClimbOff, ClimbOn, Dash, Death, Fall, FootScrape,
        Gather, HeavyDeath, HeavyWalk, Hit, Idle, Jump, Land, Run, StaggerHit, StandingJump, Walk, WallGrip,
        LeftPunch, RightPunch, SideSlash, BackhandSlash, ForehandSlash, DownSlash, SheatheFromForehand, SheatheFromBackhand, Sheathe,
        OverheadSwing, HeavyOverheadSwing, Thrust, GuardIdle, GuardWalk, ShieldBash, HeavyShieldBash,
        BowDraw, BowDrawAndShoot, BowShot, BowWallShot, CrossbowDraw, CrossbowShot, CrossbowWallShot, OverheadThrow, EnergyBlast,
    ];

    /// <summary>Every directly constructed humanoid clip (excludes <see cref="ReadyIdle"/>, which resolves through <see cref="GameResources"/>).</summary>
    public static ImmutableArray<SkeletonClip2D> All => AllClips.Value;
}
