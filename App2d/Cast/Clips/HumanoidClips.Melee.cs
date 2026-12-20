using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Kinematics;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Cast.Clips;

public static partial class HumanoidClips
{
    public static SkeletonClip2D LeftPunch { get; } = Punch("humanoid-left-punch", LeftArm, RightArm);
    public static SkeletonClip2D RightPunch { get; } = Punch("humanoid-right-punch", RightArm, LeftArm);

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

    public static SkeletonClip2D BackhandSlash { get; } = new("humanoid-backhand-slash", 0.25f)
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

    public static SkeletonClip2D DownSlash { get; } = new("humanoid-down-slash", 0.25f)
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

    public static SkeletonClip2D ForehandSlash { get; } = new("humanoid-forehand-slash", 0.25f)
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

    public static SkeletonClip2D GuardIdle { get; } = new("humanoid-guard-idle", 2f, loop: true)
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
        Mounts = [new(LeftGrip, Track.Constant(new Vector3f(0f, -1.16f, 0f)))],
        Contacts = [new(LeftLeg, 0f, 2f, new(0f, 0f)), new(RightLeg, 0f, 2f, new(0f, 0f))],
    };

    public static SkeletonClip2D HeavyOverheadSwing { get; } = CreateOverheadSwing("humanoid-heavy-overhead-swing", 1.8f, holdUntil: 1.35f);

    public static SkeletonClip2D OverheadSwing { get; } = CreateOverheadSwing("humanoid-overhead-swing", 1.5f);

    private static SkeletonClip2D CreateOverheadSwing(string name, float duration, float? holdUntil = null)
    {
        static Track<T> WithHold<T>(Interpolator<T, float> rule, T holdValue, float? hold, float end, T endValue, params ReadOnlySpan<Key<T>> startKeys)
        {
            if (hold is { } holdTime)
                return new(rule, [.. startKeys, new(holdTime, holdValue), new(end, endValue)]);
            return new(rule, [.. startKeys, new(end, endValue)]);
        }

        return new(name, duration)
        {
            Joints =
            [
                new(Hips,
                    Move: WithHold(Smooth, new(0.064f, -0.192f), holdUntil, duration, new(-0.008f, -0.032f),
                        new(0f, new(-0.008f, -0.032f)), new(0.55f, new(-0.048f, -0.016f)), new(0.7f, new(-0.048f, -0.016f), Straight),
                        new(0.78f, new(0.064f, -0.176f)), new(0.95f, new(0.064f, -0.192f)))),
                new(Chest,
                    Move: WithHold(Smooth, new(0.265f, -0.0565f), holdUntil, duration, new(0.0195f, -0.0003f),
                        new(0f, new(0.0195f, -0.0003f)), new(0.55f, new(-0.1608f, -0.0202f)),
                        new(0.7f, new(-0.1796f, -0.0253f), Straight), new(0.78f, new(0.2531f, -0.0513f)),
                        new(0.95f, new(0.265f, -0.0565f))),
                    Turn: WithHold(SmoothTurn, -0.42f, holdUntil, duration, -0.03f,
                        new(0f, -0.03f), new(0.55f, 0.25f), new(0.7f, 0.28f, StraightTurn), new(0.78f, -0.4f), new(0.95f, -0.42f))),
                new(Head,
                    Move: WithHold(Smooth, new(-0.053f, -0.0037f), holdUntil, duration, new(-0.0076f, -0.0001f),
                        new(0f, new(-0.0076f, -0.0001f)), new(0.55f, new(0.0076f, -0.0001f)),
                        new(0.7f, new(0.0114f, -0.0002f), Straight), new(0.78f, new(-0.0455f, -0.0027f)),
                        new(0.95f, new(-0.053f, -0.0037f)))),
                new(RightShoulder,
                    Turn: WithHold(SmoothTurn, -0.63f, holdUntil, duration, 0.33f,
                        new(0f, 0.33f), new(0.55f, 2.15f), new(0.7f, 2.27f, StraightTurn), new(0.78f, -0.5f), new(0.95f, -0.63f))),
            ],
            Limbs =
            [
                new(LeftArm,
                    Target: WithHold(Smooth, new(-0.0678f, 0.1951f), holdUntil, duration, new(0.038f, 0.0518f),
                        new(0f, new(0.038f, 0.0518f)), new(0.55f, new(-0.0444f, 0.1892f)), new(0.7f, new(-0.0363f, 0.194f), Straight),
                        new(0.78f, new(-0.0584f, 0.2037f)), new(0.95f, new(-0.0678f, 0.1951f)))),
                new(RightArm,
                    Target: WithHold(Smooth, new(0.3978f, 0.6872f), holdUntil, duration, new(0.0138f, 0.0317f),
                        new(0f, new(0.0138f, 0.0317f)), new(0.55f, new(0.3195f, 0.291f)), new(0.7f, new(0.2908f, 0.223f), Straight),
                        new(0.78f, new(0.3858f, 0.6457f)), new(0.95f, new(0.3978f, 0.6872f)))),
            ],
            Mounts =
            [
                new(SwordHand, holdUntil is { } holdTime
                    ? Track.Of<Vector3f>(
                        new(0f, new(0.4189f, 0f, 0f)), new(0.55f, new(0.733f, -0.2443f, 0f)), new(0.7f, new(0.733f, -0.2443f, 0f)),
                        new(0.78f, new(0.3142f, 0f, 0f)), new(holdTime, new(0.3142f, 0f, 0f)), new(duration, new(0.4189f, 0f, 0f)))
                    : Track.Of<Vector3f>(
                        new(0f, new(0.4189f, 0f, 0f)), new(0.55f, new(0.733f, -0.2443f, 0f)), new(0.7f, new(0.733f, -0.2443f, 0f)),
                        new(0.78f, new(0.3142f, 0f, 0f)), new(0.95f, new(0.3142f, 0f, 0f)), new(duration, new(0.4189f, 0f, 0f)))),
            ],
            Contacts = [new(LeftLeg, 0f, duration, new(-0.112f, 0f)), new(RightLeg, 0f, duration, new(0.112f, 0f))],
            Markers = [new("windup", 0.1f), new("strike", 0.78f), new("recover", 0.95f)],
            AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.5f, "determined"), new(0.78f, "angry")))],
        };
    }

    public static SkeletonClip2D HeavyShieldBash { get; } = new("humanoid-heavy-shield-bash", 0.9f)
    {
        Joints =
        [
            new(Hips,
                Move: new(Smooth,
                    new(0f, new(0f, 0f)), new(0.22f, new(-0.032f, -0.036f)), new(0.34f, new(0.092f, -0.052f), Straight),
                    new(0.52f, new(0.092f, -0.052f)), new(0.9f, new(0f, 0f)))),
            new(Chest, Turn: new(SmoothTurn, new(0f, 0f), new(0.22f, 0.09f), new(0.34f, -0.18f, StraightTurn), new(0.52f, -0.18f), new(0.9f, 0f))),
        ],
        Limbs =
        [
            new(LeftArm,
                Target: new(Smooth,
                    new(0f, new(0.5f, 0.12f)), new(0.14f, new(0.28f, 0.1f)), new(0.24f, new(0.28f, 0.1f), Straight),
                    new(0.34f, new(0.86f, 0.18f)), new(0.52f, new(0.86f, 0.18f)), new(0.9f, new(0.5f, 0.12f)))),
            new(RightArm,
                Target: new(Smooth, new(0f, new(0f, 0f)), new(0.24f, new(-0.08f, 0.08f)), new(0.34f, new(-0.14f, 0.14f)),
                    new(0.52f, new(-0.14f, 0.14f)), new(0.9f, new(0f, 0f)))),
        ],
        Mounts =
        [
            new(LeftGrip, Track.Of<Vector3f>(
                new(0f, new(0f, -1.16f, 0f)),
                new(0.14f, new(0.12f, -0.72f, -0.08f)),
                new(0.24f, new(0.12f, -0.72f, -0.08f)),
                new(0.34f, new(0f, -1.25f, 0f)),
                new(0.52f, new(0f, -1.22f, 0f)),
                new(0.9f, new(0f, -1.16f, 0f)))),
        ],
        Contacts = [new(LeftLeg, 0f, 0.9f, new(0f, 0f)), new(RightLeg, 0f, 0.9f, new(0f, 0f))],
        Markers = [new("pullback", 0.12f), new("strike", 0.34f), new("recover", 0.52f)],
        AttachmentStates = [PersonFace.State(Track.Held<string>(new(0f, "focused"), new(0.24f, "determined"), new(0.34f, "angry"), new(0.65f, "focused")))],
    };

    public static SkeletonClip2D ShieldBash { get; } = new("humanoid-shield-bash", 0.38f)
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

    public static SkeletonClip2D Sheathe { get; } = new("humanoid-sheathe", 0.42f)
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

    public static SkeletonClip2D SheatheFromBackhand { get; } = new("humanoid-sheathe-backhand", 0.4833f)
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

    public static SkeletonClip2D SheatheFromForehand { get; } = new("humanoid-sheathe-forehand", 0.4833f)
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

    public static SkeletonClip2D SideSlash { get; } = new("humanoid-side-slash", 0.1667f)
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

    public static SkeletonClip2D Thrust { get; } = new("humanoid-thrust", 0.9f)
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
}
