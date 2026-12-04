using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;
using static App2d.Core.Characters.Skeletons.PersonSkeleton;

namespace App2d.Cast;

/// <summary>The hero's animations, for the person skeleton: getting about, the sword swings and their recoveries, the pistol and the heal. Values are changes from rest, in the skeleton's own units.</summary>
public static class HeroClips
{
    private static readonly Interpolator<Vector2f, float> Straight = Interpolation.Default<Vector2f, float>();
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
    private static readonly Interpolator<Vector2f, float> SmoothStraightX = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth).With(Vector2f.Channels.X, Interpolation.Linear<float>());
    private static readonly Interpolator<float, float> StraightTurn = Interpolation.Linear<float>();
    private static readonly Interpolator<float, float> SmoothTurn = Interpolation.Linear<float>().WithProgress(Easingf.Smooth);

    public static SkeletonClip2D BalanceBackward { get; } = new("player-balance-backward", 1f, loop: true)
    {
        Joints =
        [
            new(Hips, Move: new(Smooth, new(0f, new(0.04f, -0.032f)), new(0.5f, new(0.056f, -0.04f)), new(1f, new(0.04f, -0.032f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.1545f, -0.0186f)), new(0.125f, new(0.1186f, -0.0109f)), new(0.25f, new(0.1036f, -0.0083f)),
                    new(0.375f, new(0.1186f, -0.0109f)), new(0.5f, new(0.1545f, -0.0186f)), new(0.625f, new(0.19f, -0.0284f)),
                    new(0.75f, new(0.2045f, -0.033f)), new(0.875f, new(0.19f, -0.0284f)), new(1f, new(0.1545f, -0.0186f))),
                Turn: Track.Linear(
                    new(0f, -0.24f), new(0.125f, -0.1834f), new(0.25f, -0.16f), new(0.375f, -0.1834f), new(0.625f, -0.2966f), new(0.75f, -0.32f),
                    new(0.875f, -0.2966f), new(1f, -0.24f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0379f, -0.0019f)), new(0.125f, new(0.0486f, -0.0031f)), new(0.25f, new(0.053f, -0.0037f)),
                    new(0.375f, new(0.0486f, -0.0031f)), new(0.625f, new(0.0272f, -0.001f)), new(0.75f, new(0.0228f, -0.0007f)),
                    new(0.875f, new(0.0272f, -0.001f)), new(1f, new(0.0379f, -0.0019f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.3306f, 0.8037f)), new(0.125f, new(0.3997f, 0.4674f)), new(0.25f, new(0.209f, 0.1954f)),
                    new(0.375f, new(-0.096f, 0.1402f)), new(0.5f, new(-0.3431f, 0.302f)), new(0.625f, new(-0.4191f, 0.5916f)),
                    new(0.75f, new(-0.2755f, 0.8708f)), new(0.875f, new(0.0365f, 0.9727f)), new(1f, new(0.3306f, 0.8037f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.3431f, 0.302f)), new(0.125f, new(-0.4232f, 0.6359f)), new(0.25f, new(-0.2372f, 0.9071f)),
                    new(0.375f, new(0.0725f, 0.9631f)), new(0.5f, new(0.3306f, 0.8037f)), new(0.625f, new(0.4176f, 0.5171f)),
                    new(0.75f, new(0.2784f, 0.2393f)), new(0.875f, new(-0.038f, 0.136f)), new(1f, new(-0.3431f, 0.302f)))),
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
                    new(0f, new(-0.0778f, -0.0047f)), new(0.125f, new(-0.1142f, -0.0101f)), new(0.25f, new(-0.1291f, -0.013f)),
                    new(0.375f, new(-0.1142f, -0.0101f)), new(0.5f, new(-0.0778f, -0.0047f)), new(0.625f, new(-0.0412f, -0.0013f)),
                    new(0.75f, new(-0.026f, -0.0005f)), new(0.875f, new(-0.0412f, -0.0013f)),
                    new(1f, new(-0.0778f, -0.0047f))),
                Turn: Track.Linear(
                    new(0f, 0.12f), new(0.125f, 0.1766f), new(0.25f, 0.2f), new(0.375f, 0.1766f), new(0.625f, 0.0634f), new(0.75f, 0.04f),
                    new(0.875f, 0.0634f), new(1f, 0.12f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.105f, -0.0148f)), new(0.125f, new(0.1153f, -0.0179f)), new(0.25f, new(0.1195f, -0.0193f)),
                    new(0.375f, new(0.1153f, -0.0179f)), new(0.625f, new(0.0946f, -0.012f)), new(0.75f, new(0.0903f, -0.0109f)),
                    new(0.875f, new(0.0946f, -0.012f)), new(1f, new(0.105f, -0.0148f)))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.3617f, 0.6668f)), new(0.125f, new(0.1762f, 0.907f)), new(0.25f, new(-0.1333f, 0.9636f)),
                    new(0.375f, new(-0.403f, 0.7754f)), new(0.5f, new(-0.4456f, 0.4346f)), new(0.625f, new(-0.2186f, 0.1718f)),
                    new(0.75f, new(0.114f, 0.157f)), new(0.875f, new(0.3421f, 0.368f)), new(1f, new(0.3617f, 0.6668f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.4456f, 0.4346f)), new(0.125f, new(-0.2714f, 0.1961f)), new(0.25f, new(0.0336f, 0.1404f)),
                    new(0.375f, new(0.3078f, 0.3278f)), new(0.5f, new(0.3617f, 0.6668f)), new(0.625f, new(0.1459f, 0.9286f)),
                    new(0.75f, new(-0.182f, 0.9432f)), new(0.875f, new(-0.4147f, 0.7324f)), new(1f, new(-0.4456f, 0.4346f)))),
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
                Move: Track.Of<Vector2f>(new(0f, new(0.013f, -0.0001f)), new(0.8f, new(0.013f, -0.0001f))),
                Turn: Track.Linear(new(0f, -0.02f), new(0.8f, -0.02f)),
                Layer: Track.Linear(new(0f, -0.35f), new(0.8f, -0.35f))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(new(0f, new(0.2917f, 0f)), new(0.8f, new(0.2917f, 0f))),
                Layer: Track.Linear(new(0f, 0.1184f), new(0.8f, 0.1184f))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(new(0f, new(0.144f, 0f)), new(0.8f, new(0.144f, 0f))),
                Layer: Track.Linear(new(0f, 0.0539f), new(0.8f, 0.0539f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(new(0f, new(-0.2483f, 0f)), new(0.8f, new(-0.2483f, 0f))),
                Layer: Track.Linear(new(0f, -0.1934f), new(0.8f, -0.1934f))),
            new(RightHip,
                Move: Track.Of<Vector2f>(new(0f, new(-0.144f, 0f)), new(0.8f, new(-0.144f, 0f))),
                Layer: Track.Linear(new(0f, -0.1539f), new(0.8f, -0.1539f))),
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
                    new(0f, new(0.013f, -0.0001f)), new(0.15f, new(0.013f, -0.0001f)), new(0.18f, new(0.0121f, -0.0001f)),
                    new(0.24f, new(0.0017f, 0f)), new(0.27f, new(0f, 0f)), new(0.3f, new(0f, 0f))),
                Turn: Track.Linear(
                    new(0f, -0.02f), new(0.15f, -0.02f), new(0.18f, -0.0187f), new(0.24f, -0.0027f), new(0.27f, 0f), new(0.3f, 0f)),
                Layer: Track.Linear(
                    new(0f, -0.35f), new(0.15f, -0.35f), new(0.18f, -0.3267f), new(0.24f, -0.0467f), new(0.27f, 0f), new(0.3f, 0f))),
            new(Head, Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.15f, new(0f, 0f)), new(0.3f, new(-0.0076f, -0.0001f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.2917f, 0f)), new(0.15f, new(0.2917f, 0f)), new(0.18f, new(0.2659f, 0f)),
                    new(0.21f, new(0.2135f, 0f)), new(0.24f, new(0.1435f, 0f)), new(0.27f, new(0.068f, 0f)),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0.1184f), new(0.15f, 0.1184f), new(0.18f, 0.0473f), new(0.21f, -0.0071f),
                    new(0.24f, -0.0355f), new(0.27f, -0.033f), new(0.3f, 0f))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.144f, 0f)), new(0.15f, new(0.144f, 0f)), new(0.18f, new(0.1357f, 0f)), new(0.21f, new(0.1122f, 0f)),
                    new(0.24f, new(0.0777f, 0f)), new(0.27f, new(0.038f, 0f)), new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0.0539f), new(0.15f, 0.0539f), new(0.18f, 0.0084f), new(0.21f, -0.0119f),
                    new(0.24f, -0.0169f), new(0.27f, -0.0154f), new(0.3f, 0f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.2483f, 0f)), new(0.15f, new(-0.2483f, 0f)), new(0.18f, new(-0.243f, 0f)),
                    new(0.21f, new(-0.2074f, 0f)), new(0.24f, new(-0.1477f, 0f)), new(0.27f, new(-0.0744f, 0f)),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.1934f), new(0.15f, -0.1934f), new(0.18f, -0.118f), new(0.21f, -0.0513f),
                    new(0.24f, -0.0049f), new(0.27f, 0.0132f), new(0.3f, 0f))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.144f, 0f)), new(0.15f, new(-0.144f, 0f)), new(0.18f, new(-0.1357f, 0f)),
                    new(0.21f, new(-0.1122f, 0f)), new(0.24f, new(-0.0777f, 0f)), new(0.27f, new(-0.038f, 0f)),
                    new(0.3f, new(0f, 0f))),
                Layer: Track.Linear(
                    new(0f, -0.1539f), new(0.15f, -0.1539f), new(0.18f, -0.1018f), new(0.21f, -0.0414f),
                    new(0.24f, 0.0035f), new(0.27f, 0.0154f), new(0.3f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.1289f, 1.137f)), new(0.08f, new(0.4213f, 1.0891f)), new(0.0917f, new(0.5563f, 0.9067f)),
                    new(0.1033f, new(0.6099f, 0.6628f)), new(0.115f, new(0.5661f, 0.417f)),
                    new(0.1267f, new(0.4315f, 0.2066f)), new(0.1383f, new(0.2267f, 0.0637f)),
                    new(0.15f, new(0.0628f, 0.0117f)), new(0.21f, new(-0.0231f, 0.005f)), new(0.3f, new(0.02f, 0.05f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.128f, 0.02f)), new(0.08f, new(0.128f, 0.004f)), new(0.15f, new(0.128f, 0f)),
                    new(0.21f, new(0.112f, 0f)), new(0.3f, new(-0.052f, 0f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.2209f, 0.6227f)), new(0.08f, new(-0.4975f, 1.0207f)), new(0.0917f, new(-0.6261f, 0.883f)),
                    new(0.1033f, new(-0.6699f, 0.6372f)), new(0.115f, new(-0.6163f, 0.3933f)),
                    new(0.1267f, new(-0.4734f, 0.1885f)), new(0.1383f, new(-0.263f, 0.0539f)),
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
                    new(0f, new(0f, 0f)), new(0.03f, new(0f, 0f)), new(0.06f, new(0.0017f, 0f)), new(0.12f, new(0.0121f, -0.0001f)),
                    new(0.15f, new(0.013f, -0.0001f)), new(0.3f, new(0.013f, -0.0001f))),
                Turn: Track.Linear(
                    new(0f, 0f), new(0.03f, 0f), new(0.06f, -0.0027f), new(0.12f, -0.0187f), new(0.15f, -0.02f), new(0.3f, -0.02f)),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, 0f), new(0.06f, -0.0467f), new(0.12f, -0.3267f), new(0.15f, -0.35f), new(0.3f, -0.35f))),
            new(Head, Move: Track.Of<Vector2f>(new(0f, new(-0.0076f, -0.0001f)), new(0.15f, new(0f, 0f)), new(0.3f, new(0f, 0f)))),
            new(LeftShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.03f, new(0.068f, 0f)), new(0.06f, new(0.1435f, 0f)), new(0.09f, new(0.2135f, 0f)),
                    new(0.12f, new(0.2659f, 0f)), new(0.15f, new(0.2917f, 0f)), new(0.3f, new(0.2917f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, -0.033f), new(0.06f, -0.0355f), new(0.09f, -0.0071f), new(0.12f, 0.0473f),
                    new(0.15f, 0.1184f), new(0.3f, 0.1184f))),
            new(LeftHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.03f, new(0.038f, 0f)), new(0.06f, new(0.0777f, 0f)), new(0.09f, new(0.1122f, 0f)),
                    new(0.12f, new(0.1357f, 0f)), new(0.15f, new(0.144f, 0f)), new(0.3f, new(0.144f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, -0.0154f), new(0.06f, -0.0169f), new(0.09f, -0.0119f), new(0.12f, 0.0084f),
                    new(0.15f, 0.0539f), new(0.3f, 0.0539f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.03f, new(-0.0744f, 0f)), new(0.06f, new(-0.1477f, 0f)), new(0.09f, new(-0.2074f, 0f)),
                    new(0.12f, new(-0.243f, 0f)), new(0.15f, new(-0.2483f, 0f)), new(0.3f, new(-0.2483f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, 0.0132f), new(0.06f, -0.0049f), new(0.09f, -0.0513f), new(0.12f, -0.118f),
                    new(0.15f, -0.1934f), new(0.3f, -0.1934f))),
            new(RightHip,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0f, 0f)), new(0.03f, new(-0.038f, 0f)), new(0.06f, new(-0.0777f, 0f)), new(0.09f, new(-0.1122f, 0f)),
                    new(0.12f, new(-0.1357f, 0f)), new(0.15f, new(-0.144f, 0f)), new(0.3f, new(-0.144f, 0f))),
                Layer: Track.Linear(
                    new(0f, 0f), new(0.03f, 0.0154f), new(0.06f, 0.0035f), new(0.09f, -0.0414f), new(0.12f, -0.1018f),
                    new(0.15f, -0.1539f), new(0.3f, -0.1539f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.02f, 0.05f)), new(0.09f, new(-0.0231f, 0.005f)), new(0.15f, new(0.0628f, 0.0117f)),
                    new(0.1617f, new(0.2267f, 0.0637f)), new(0.1733f, new(0.4315f, 0.2066f)),
                    new(0.185f, new(0.5661f, 0.417f)), new(0.1967f, new(0.6099f, 0.6628f)), new(0.2083f, new(0.5563f, 0.9067f)),
                    new(0.22f, new(0.4213f, 1.0891f)), new(0.3f, new(0.1289f, 1.137f)))),
            new(LeftLeg,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.052f, 0f)), new(0.09f, new(0.112f, 0f)), new(0.15f, new(0.128f, 0f)), new(0.22f, new(0.128f, 0.004f)),
                    new(0.3f, new(0.128f, 0.02f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.05f, 0.065f)), new(0.09f, new(-0.0231f, 0.005f)), new(0.15f, new(-0.0972f, 0.0085f)),
                    new(0.1617f, new(-0.263f, 0.0539f)), new(0.1733f, new(-0.4734f, 0.1885f)),
                    new(0.185f, new(-0.6163f, 0.3933f)), new(0.1967f, new(-0.6699f, 0.6372f)),
                    new(0.2083f, new(-0.6261f, 0.883f)), new(0.22f, new(-0.4975f, 1.0207f)), new(0.3f, new(-0.2209f, 0.6227f))),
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

    private static SkeletonClip2D Punch(string name, int strikingArm, int guardArm) => new(name, .24f)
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

    public static SkeletonClip2D GunCharge { get; } = new("player-gun-charge", 1f)
    {
        Joints =
        [
            new(Head,
                Move: new(Smooth,
                    new(0f, new(-0.0076f, -0.0001f)), new(0.45f, new(0.0114f, -0.0002f)), new(1f, new(0.0228f, -0.0007f)))),
        ],
        Limbs =
        [
            new(LeftArm, Target: new(Smooth, new(0f, new(0.01f, 0.15f)), new(0.45f, new(0.32f, 0.53f)), new(1f, new(0.41f, 0.59f)))),
            new(RightArm, Target: new(Smooth, new(0f, new(0.615f, 0.63f)), new(1f, new(0.615f, 0.63f)))),
        ],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.7f, "determined")))],
    };

    public static SkeletonClip2D GunShot { get; } = new("player-gun-shot", 0.2f)
    {
        Joints =
        [
            new(Chest,
                Move: Track.Of<Vector2f>(new(0f, new(0f, 0f)), new(0.03f, new(-0.039f, -0.0012f), Smooth), new(0.2f, new(0f, 0f))),
                Turn: Track.Linear(new(0f, 0f), new(0.03f, 0.06f, SmoothTurn), new(0.2f, 0f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0076f, -0.0001f)), new(0.03f, new(-0.019f, -0.0005f), Smooth),
                    new(0.2f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder, Turn: Track.Linear(new(0f, 0f), new(0.03f, 0.32f, SmoothTurn), new(0.2f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(-0.01f, 0.05f)), new(0.03f, new(-0.056f, 0.0505f), Smooth), new(0.2f, new(-0.01f, 0.05f)))),
            new(RightArm,
                Target: Track.Of<Vector2f>(
                    new(0f, new(0.615f, 0.63f)), new(0.03f, new(0.4715f, 0.4497f), Smooth), new(0.2f, new(0.615f, 0.63f)))),
        ],
        Mounts =
        [
            new(GunHand, Track.Of<Vector3f>(
                new(0f, new(-0.2094f, 0.1745f, 0f)), new(0.03f, new(-0.4538f, 0.2443f, 0f)), new(0.2f, new(-0.2094f, 0.1745f, 0f)))),
        ],
        Markers = [new("fire", 0f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "determined"), new(0.14f, "focused")))],
    };

    public static SkeletonClip2D GunWallShot { get; } = new("player-gun-wall-shot", 0.3f)
    {
        Joints =
        [
            new(Hips, Move: Track.Of<Vector2f>(new(0f, new(-0.08f, -0.16f)), new(0.3f, new(-0.08f, -0.16f)))),
            new(Chest,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0519f, -0.0021f)), new(0.03f, new(-0.0843f, -0.0055f), Smooth),
                    new(0.3f, new(-0.0519f, -0.0021f))),
                Turn: Track.Linear(new(0f, 0.08f), new(0.03f, 0.13f, SmoothTurn), new(0.3f, 0.08f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(0.0076f, -0.0001f)), new(0.03f, new(-0.0076f, -0.0001f), Smooth),
                    new(0.3f, new(0.0076f, -0.0001f)))),
            new(RightShoulder, Turn: Track.Linear(new(0f, -0.08f), new(0.03f, 0.27f, SmoothTurn), new(0.3f, -0.08f))),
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
            new(GunHand, Track.Of<Vector3f>(
                new(0f, new(-0.2094f, 0.1745f, 0f)), new(0.03f, new(-0.4538f, 0.2443f, 0f)), new(0.3f, new(-0.2094f, 0.1745f, 0f)))),
        ],
        Markers = [new("fire", 0f)],
        AttachmentStates = [PersonFace.State(Track.Constant("determined"))],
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
        Markers = [new("fire", .6f)],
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

    public static SkeletonClip2D Idle { get; } = new("player-idle", 2.4f, loop: true)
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
                Layer: new(SmoothTurn,
                    new(0f, 0.1367f), new(0.0333f, 0.0468f), new(0.1f, 0.0468f, StraightTurn),
                    new(0.1167f, 0.09f, StraightTurn), new(0.1333f, 0f, StraightTurn), new(0.1667f, -0.0366f),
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
                Layer: new(SmoothTurn,
                    new(0f, -0.1125f), new(0.0333f, -0.0335f), new(0.1f, -0.0335f, StraightTurn),
                    new(0.1167f, -0.0697f, StraightTurn), new(0.1333f, 0f, StraightTurn), new(0.1667f, 0.0116f),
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
            new("sword-draw", 0f), new("swoosh", 0.1167f), new("strike", 0.1333f), new("swoosh-end", 0.15f),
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
        Markers = [new("sword-draw", 0f), new("strike", 0.02f), new("recover", 0.083f)],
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
                Turn: Track.Linear(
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
                    new(0f, -0.0381f, SmoothTurn), new(0.0333f, -0.0382f, SmoothTurn), new(0.1f, -0.0382f), new(0.1167f, -0.0295f),
                    new(0.1333f, 0.1053f), new(0.1667f, 0.1526f, SmoothTurn), new(0.2333f, 0.1367f, SmoothTurn), new(0.25f, 0.1367f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.1089f, 0f), Smooth), new(0.0333f, new(-0.1242f, 0f), Smooth), new(0.1f, new(-0.1242f, 0f)),
                    new(0.1167f, new(-0.0617f, 0f)), new(0.1333f, new(0.0922f, 0f)), new(0.1667f, new(0.1088f, 0f), Smooth),
                    new(0.2333f, new(0.1046f, 0f), Smooth), new(0.25f, new(0.1046f, 0f))),
                Turn: Track.Linear(
                    new(0f, -5.7065f, SmoothTurn), new(0.0333f, -3.9943f, SmoothTurn), new(0.1f, -3.9943f), new(0.1167f, -3.7921f),
                    new(0.1333f, -5.7407f), new(0.1667f, -5.8149f, SmoothTurn), new(0.2333f, -5.7523f, SmoothTurn), new(0.25f, -5.7523f)),
                Layer: Track.Linear(
                    new(0f, 0.0088f, SmoothTurn), new(0.0333f, 0.0045f, SmoothTurn), new(0.1f, 0.0045f), new(0.1167f, 0.0132f),
                    new(0.1333f, -0.0833f), new(0.1667f, -0.1278f, SmoothTurn), new(0.2333f, -0.1125f, SmoothTurn), new(0.25f, -0.1125f))),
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
            new("sword-draw", 0f), new("swoosh", 0.1f), new("strike", 0.1333f), new("swoosh-end", 0.15f),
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
                Layer: new(SmoothTurn,
                    new(0f, 0.1367f), new(0.1833f, 0.1367f), new(0.2633f, -0.0172f, StraightTurn),
                    new(0.3333f, -0.0366f, StraightTurn), new(0.4033f, -0.0295f), new(0.4833f, 0f))),
            new(RightShoulder,
                Move: new(Smooth,
                    new(0f, new(0.1046f, 0f)), new(0.1833f, new(0.1046f, 0f)), new(0.2633f, new(-0.0303f, 0f), Straight),
                    new(0.3333f, new(-0.0933f, 0f), Straight), new(0.4033f, new(-0.0617f, 0f)), new(0.4833f, new(0f, 0f))),
                Turn: new(SmoothTurn,
                    new(0f, -5.7523f), new(0.1833f, -5.7523f), new(0.2633f, -4.6632f, StraightTurn),
                    new(0.3333f, -2.8232f, StraightTurn), new(0.4033f, -1.6908f), new(0.4833f, -1.6408f)),
                Layer: new(SmoothTurn,
                    new(0f, -0.1125f), new(0.1833f, -0.1125f), new(0.2633f, 0.0093f, StraightTurn),
                    new(0.3333f, 0.0116f, StraightTurn), new(0.4033f, 0.0132f), new(0.4833f, 0f))),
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
        Markers = [new("sword-sheathe", 0.4033f)],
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
                Layer: new(SmoothTurn,
                    new(0f, -0.0381f), new(0.1833f, -0.0381f), new(0.2633f, -0.0172f, StraightTurn),
                    new(0.3333f, -0.0366f, StraightTurn), new(0.4033f, -0.0295f), new(0.4833f, 0f))),
            new(RightShoulder,
                Move: new(Smooth,
                    new(0f, new(-0.1089f, 0f)), new(0.1833f, new(-0.1089f, 0f)), new(0.2633f, new(-0.0303f, 0f), Straight),
                    new(0.3333f, new(-0.0933f, 0f), Straight), new(0.4033f, new(-0.0617f, 0f)), new(0.4833f, new(0f, 0f))),
                Turn: new(SmoothTurn,
                    new(0f, -5.7065f), new(0.1833f, -5.7065f), new(0.2633f, -4.6632f, StraightTurn),
                    new(0.3333f, -2.8232f, StraightTurn), new(0.4033f, -1.6908f), new(0.4833f, -1.6408f)),
                Layer: new(SmoothTurn,
                    new(0f, 0.0088f), new(0.1833f, 0.0088f), new(0.2633f, 0.0093f, StraightTurn),
                    new(0.3333f, 0.0116f, StraightTurn), new(0.4033f, 0.0132f), new(0.4833f, 0f))),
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
        Markers = [new("sword-sheathe", 0.4033f)],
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
                Turn: Track.Linear(
                    new(0f, -0.12f, SmoothTurn), new(0.12f, -0.02f), new(0.22f, 0.04f), new(0.3f, 0.02f, SmoothTurn), new(0.42f, -0.03f))),
            new(Head,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0304f, -0.0012f), Smooth), new(0.12f, new(-0.0228f, -0.0007f)),
                    new(0.22f, new(-0.0152f, -0.0003f)), new(0.3f, new(-0.0076f, -0.0001f), Smooth),
                    new(0.42f, new(-0.0076f, -0.0001f)))),
            new(RightShoulder,
                Turn: Track.Linear(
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
        Markers = [new("sword-sheathe", 0.3f)],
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
                Turn: Track.Linear(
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
                    new(0.0833f, 0.1526f, SmoothTurn), new(0.15f, 0.1367f, SmoothTurn), new(0.1667f, 0.1367f))),
            new(RightShoulder,
                Move: Track.Of<Vector2f>(
                    new(0f, new(-0.0933f, 0f)), new(0.0167f, new(-0.1242f, 0f)), new(0.0333f, new(-0.1242f, 0f)),
                    new(0.05f, new(0.0922f, 0f)), new(0.0833f, new(0.1088f, 0f), Smooth),
                    new(0.15f, new(0.1046f, 0f), Smooth), new(0.1667f, new(0.1046f, 0f))),
                Turn: Track.Linear(
                    new(0f, -1.6908f), new(0.0167f, -1.7708f), new(0.0333f, -3.9943f), new(0.05f, -5.7407f),
                    new(0.0833f, -5.8149f, SmoothTurn), new(0.15f, -5.7523f, SmoothTurn), new(0.1667f, -5.7523f)),
                Layer: Track.Linear(
                    new(0f, 0.0116f), new(0.0167f, 0.0045f), new(0.0333f, 0.0045f), new(0.05f, -0.0833f),
                    new(0.0833f, -0.1278f, SmoothTurn), new(0.15f, -0.1125f, SmoothTurn), new(0.1667f, -0.1125f))),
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
            new("sword-draw", 0.0167f), new("swoosh", 0.0333f), new("strike", 0.05f), new("swoosh-end", 0.0667f),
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
}
