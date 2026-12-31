using App2d.Core.Animation;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Dragons.DragonSkeleton;

namespace App2d.Core.Library.Actors.Dragons;

/// <summary>
/// Flying, breath, swoop, hit, and death clips for <see cref="DragonSkeleton"/>.
/// Both wing folds (elbow and wrist) articulate cleanly across upstroke, downstroke, and dive tuck.
/// </summary>
public static class DragonClips
{
    public static SkeletonClip2D Hover { get; } = new("dragon-hover", 1.15f, loop: true)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(new(0f, new(0f, -0.04f)), new(0.55f, new(0f, 0.10f)), new(1.15f, new(0f, -0.04f))),
                Turn: Track.Angle(new(0f, 0.04f), new(0.55f, -0.04f), new(1.15f, 0.04f))),
            new(NeckBase, Turn: Track.Angle(new(0f, 0.05f), new(0.55f, -0.07f), new(1.15f, 0.05f))),
            new(NeckMid, Turn: Track.Angle(new(0f, -0.04f), new(0.55f, 0.06f), new(1.15f, -0.04f))),
            new(Head, Turn: Track.Angle(new(0f, -0.08f), new(0.55f, -0.14f), new(1.15f, -0.08f))),
            new(Jaw, Turn: Track.Angle(new(0f, -0.05f), new(0.55f, -0.12f), new(1.15f, -0.05f))),

            // Undulating 4-segment tail wave
            new(Tail0, Turn: Track.Angle(new(0f, 0.10f), new(0.58f, -0.10f), new(1.15f, 0.10f))),
            new(Tail1, Turn: Track.Angle(new(0f, 0.06f), new(0.30f, 0.16f), new(0.85f, -0.14f), new(1.15f, 0.06f))),
            new(Tail2, Turn: Track.Angle(new(0f, -0.08f), new(0.42f, 0.18f), new(0.95f, -0.16f), new(1.15f, -0.08f))),
            new(Tail3, Turn: Track.Angle(new(0f, -0.14f), new(0.55f, 0.20f), new(1.15f, -0.14f))),

            // Airborne tucked legs & curled talons shifting subtly with the wingbeat
            new(NearFrontShoulder, Turn: Track.Angle(new(0f, -0.18f), new(0.55f, -0.34f), new(1.15f, -0.18f))),
            new(NearFrontClaw, Turn: Track.Angle(new(0f, -0.45f), new(0.55f, -0.58f), new(1.15f, -0.45f))),
            new(FarFrontShoulder, Turn: Track.Angle(new(0f, -0.28f), new(0.55f, -0.16f), new(1.15f, -0.28f))),
            new(FarFrontClaw, Turn: Track.Angle(new(0f, -0.45f), new(0.55f, -0.55f), new(1.15f, -0.45f))),
            new(NearHindHip, Turn: Track.Angle(new(0f, -0.42f), new(0.55f, -0.26f), new(1.15f, -0.42f))),
            new(NearHindFoot, Turn: Track.Angle(new(0f, -0.52f), new(0.55f, -0.40f), new(1.15f, -0.52f))),
            new(FarHindHip, Turn: Track.Angle(new(0f, -0.32f), new(0.55f, -0.46f), new(1.15f, -0.32f))),
            new(FarHindFoot, Turn: Track.Angle(new(0f, -0.48f), new(0.55f, -0.58f), new(1.15f, -0.48f))),

            // Double-folded near wing: folds tightly on upstroke (0..0.34s), snaps wide on power downstroke (0.34..0.74s)
            new(NearWingShoulder, Turn: Track.Angle(new(0f, -0.38f), new(0.32f, -0.52f), new(0.72f, 0.88f), new(1.15f, -0.38f))),
            new(NearWingElbow, Turn: Track.Angle(new(0f, 0.42f), new(0.32f, 0.62f), new(0.72f, -0.34f), new(1.15f, 0.42f))),
            new(NearWingWrist, Turn: Track.Angle(new(0f, 0.50f), new(0.32f, 0.72f), new(0.72f, -0.26f), new(1.15f, 0.50f))),

            // Double-folded far wing beating in sync
            new(FarWingShoulder, Turn: Track.Angle(new(0f, 0.34f), new(0.32f, 0.46f), new(0.72f, -0.74f), new(1.15f, 0.34f))),
            new(FarWingElbow, Turn: Track.Angle(new(0f, -0.36f), new(0.32f, -0.50f), new(0.72f, 0.32f), new(1.15f, -0.36f))),
            new(FarWingWrist, Turn: Track.Angle(new(0f, -0.46f), new(0.32f, -0.64f), new(0.72f, 0.26f), new(1.15f, -0.46f))),
        ],
    };

    public static SkeletonClip2D Breath { get; } = new("dragon-breath", 1.10f)
    {
        Joints =
        [
            new(Body,
                Move: Track.Of<Vector2f>(new(0f, default), new(0.38f, new(-0.10f, 0.08f)), new(0.54f, new(0.10f, -0.02f)), new(1.10f, default)),
                Turn: Track.Angle(new(0f, 0f), new(0.38f, 0.16f), new(0.54f, -0.10f), new(1.10f, 0f))),
            // Coil neck back, then lunge head forward to spit breath
            new(NeckBase, Turn: Track.Angle(new(0f, 0f), new(0.38f, 0.40f), new(0.54f, -0.24f), new(0.78f, -0.12f), new(1.10f, 0f))),
            new(NeckMid, Turn: Track.Angle(new(0f, 0f), new(0.38f, 0.26f), new(0.54f, -0.16f), new(1.10f, 0f))),
            new(Head, Turn: Track.Angle(new(0f, -0.08f), new(0.38f, -0.42f), new(0.54f, 0.08f), new(0.80f, 0.02f), new(1.10f, -0.08f))),
            new(Jaw, Turn: Track.Angle(new(0f, -0.06f), new(0.36f, -0.48f), new(0.54f, -0.62f), new(0.76f, -0.42f), new(1.10f, -0.06f))),

            new(Tail0, Turn: Track.Angle(new(0f, 0f), new(0.38f, -0.16f), new(0.54f, 0.18f), new(1.10f, 0f))),
            new(Tail1, Turn: Track.Angle(new(0f, 0f), new(0.42f, -0.20f), new(0.65f, 0.20f), new(1.10f, 0f))),
            new(Tail2, Turn: Track.Angle(new(0f, 0f), new(0.48f, -0.18f), new(0.75f, 0.18f), new(1.10f, 0f))),

            // Airborne legs tucked during breath
            new(NearFrontShoulder, Turn: Track.Angle(new(0f, -0.22f), new(0.54f, -0.10f), new(1.10f, -0.22f))),
            new(NearFrontClaw, Turn: Track.Angle(new(0f, -0.45f), new(1.10f, -0.45f))),
            new(FarFrontShoulder, Turn: Track.Angle(new(0f, -0.26f), new(0.54f, -0.14f), new(1.10f, -0.26f))),
            new(FarFrontClaw, Turn: Track.Angle(new(0f, -0.45f), new(1.10f, -0.45f))),
            new(NearHindHip, Turn: Track.Angle(new(0f, -0.38f), new(1.10f, -0.38f))),
            new(NearHindFoot, Turn: Track.Angle(new(0f, -0.50f), new(1.10f, -0.50f))),
            new(FarHindHip, Turn: Track.Angle(new(0f, -0.34f), new(1.10f, -0.34f))),
            new(FarHindFoot, Turn: Track.Angle(new(0f, -0.48f), new(1.10f, -0.48f))),

            // Wings flare wide to brake in mid-air while breathing, then beat down
            new(NearWingShoulder, Turn: Track.Angle(new(0f, -0.35f), new(0.38f, -0.48f), new(0.62f, 0.62f), new(1.10f, -0.35f))),
            new(NearWingElbow, Turn: Track.Angle(new(0f, 0.36f), new(0.38f, 0.12f), new(0.62f, -0.24f), new(1.10f, 0.36f))),
            new(NearWingWrist, Turn: Track.Angle(new(0f, 0.45f), new(0.38f, -0.10f), new(0.62f, -0.20f), new(1.10f, 0.45f))),

            new(FarWingShoulder, Turn: Track.Angle(new(0f, 0.32f), new(0.38f, 0.45f), new(0.62f, -0.56f), new(1.10f, 0.32f))),
            new(FarWingElbow, Turn: Track.Angle(new(0f, -0.32f), new(0.38f, -0.12f), new(0.62f, 0.22f), new(1.10f, -0.32f))),
            new(FarWingWrist, Turn: Track.Angle(new(0f, -0.42f), new(0.38f, 0.10f), new(0.62f, 0.18f), new(1.10f, -0.42f))),
        ],
        Markers = [new("roar", 0.18f), new("release", 0.52f)],
    };

    public static SkeletonClip2D Swoop { get; } = new("dragon-swoop", 3.75f)
    {
        Joints =
        [
            new(Body, Turn: Track.Angle(
                new(0f, 0f), new(0.25f, -0.20f), new(0.50f, -0.44f), new(1.20f, -0.58f),
                new(1.38f, -0.06f), new(1.55f, 0.08f), new(2.05f, 0f), new(2.45f, 0.06f),
                new(2.95f, 0.16f), new(3.75f, 0f))),
            new(NeckBase, Turn: Track.Angle(
                new(0f, 0f), new(0.25f, 0.24f), new(0.50f, -0.22f), new(1.20f, -0.30f),
                new(1.55f, 0.08f), new(2.45f, 0f), new(3.75f, 0f))),
            new(NeckMid, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, -0.14f), new(1.20f, -0.18f), new(1.55f, 0.04f), new(3.75f, 0f))),
            new(Head, Turn: Track.Angle(
                new(0f, -0.08f), new(0.25f, -0.18f), new(0.50f, 0.22f), new(1.20f, 0.26f),
                new(1.55f, -0.08f), new(3.75f, -0.08f))),
            new(Jaw, Turn: Track.Angle(
                new(0f, -0.05f), new(0.24f, -0.52f), new(0.46f, -0.18f), new(0.75f, -0.55f),
                new(1.18f, -0.55f), new(1.42f, -0.08f), new(3.75f, -0.05f))),

            // Claws thrust forward to rake during the dive
            new(NearFrontShoulder, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, 0.72f), new(1.20f, 0.80f), new(1.55f, 0.15f), new(2.45f, 0f), new(3.75f, 0f))),
            new(NearFrontElbow, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, 0.45f), new(1.20f, 0.45f), new(1.55f, 0f), new(3.75f, 0f))),
            new(FarFrontShoulder, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, 0.65f), new(1.20f, 0.72f), new(1.55f, 0.12f), new(2.45f, 0f), new(3.75f, 0f))),
            new(FarFrontElbow, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, 0.40f), new(1.20f, 0.40f), new(1.55f, 0f), new(3.75f, 0f))),
            new(NearHindHip, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, -0.45f), new(1.20f, -0.45f), new(1.55f, 0.10f), new(2.45f, 0f), new(3.75f, 0f))),
            new(FarHindHip, Turn: Track.Angle(
                new(0f, 0f), new(0.50f, -0.45f), new(1.20f, -0.45f), new(1.55f, 0.10f), new(2.45f, 0f), new(3.75f, 0f))),

            // Tail streams straight behind during the dive
            new(Tail0, Turn: Track.Angle(new(0f, 0f), new(0.50f, -0.20f), new(1.20f, -0.18f), new(1.55f, 0.14f), new(3.75f, 0f))),
            new(Tail1, Turn: Track.Angle(new(0f, 0f), new(0.50f, -0.12f), new(1.20f, -0.12f), new(1.55f, 0.12f), new(3.75f, 0f))),
            new(Tail2, Turn: Track.Angle(new(0f, 0f), new(0.50f, 0.08f), new(1.20f, 0.10f), new(1.55f, -0.10f), new(3.75f, 0f))),

            // Double-folded wings tuck tightly for dive, flare wide on brake, then beat powerfully to climb back up
            new(NearWingShoulder, Turn: Track.Angle(
                new(0f, -0.35f), new(0.28f, 0.18f), new(1.20f, 0.18f), new(1.42f, -0.35f),
                new(1.75f, 0.65f), new(2.20f, -0.35f), new(2.75f, 0.72f), new(3.25f, -0.42f), new(3.75f, -0.35f))),
            new(NearWingElbow, Turn: Track.Angle(
                new(0f, 0.36f), new(0.28f, 0.98f), new(1.20f, 0.98f), new(1.42f, -0.15f),
                new(1.75f, -0.26f), new(2.20f, 0.45f), new(2.75f, -0.28f), new(3.25f, 0.48f), new(3.75f, 0.36f))),
            new(NearWingWrist, Turn: Track.Angle(
                new(0f, 0.45f), new(0.28f, -0.48f), new(1.20f, -0.48f), new(1.42f, -0.18f),
                new(1.75f, -0.22f), new(2.20f, 0.58f), new(2.75f, -0.22f), new(3.25f, 0.62f), new(3.75f, 0.45f))),

            new(FarWingShoulder, Turn: Track.Angle(
                new(0f, 0.32f), new(0.28f, 0.72f), new(1.20f, 0.72f), new(1.42f, 0.25f),
                new(1.75f, -0.58f), new(2.20f, 0.34f), new(2.75f, -0.62f), new(3.25f, 0.38f), new(3.75f, 0.32f))),
            new(FarWingElbow, Turn: Track.Angle(
                new(0f, -0.32f), new(0.28f, 0.58f), new(1.20f, 0.58f), new(1.42f, 0.14f),
                new(1.75f, 0.24f), new(2.20f, -0.38f), new(2.75f, 0.26f), new(3.25f, -0.42f), new(3.75f, -0.32f))),
            new(FarWingWrist, Turn: Track.Angle(
                new(0f, -0.42f), new(0.28f, 0.36f), new(1.20f, 0.36f), new(1.42f, 0.16f),
                new(1.75f, 0.20f), new(2.20f, -0.52f), new(2.75f, 0.22f), new(3.25f, -0.56f), new(3.75f, -0.42f))),
        ],
        Markers =
        [
            new("roar", 0.20f),
            new("commit", 0.42f),
            new("rush", 0.50f),
            new("brake", 1.20f),
            new("low", 1.55f),
            new("reset", 2.45f),
        ],
    };

    public static SkeletonClip2D Hit { get; } = new("dragon-hit", 0.48f)
    {
        Joints =
        [
            new(Body, Turn: Track.Angle(new(0f, 0f), new(0.14f, 0.26f), new(0.48f, 0f))),
            new(NeckBase, Turn: Track.Angle(new(0f, 0f), new(0.14f, 0.32f), new(0.48f, 0f))),
            new(Jaw, Turn: Track.Angle(new(0f, 0f), new(0.14f, -0.45f), new(0.48f, 0f))),
            new(NearWingShoulder, Turn: Track.Angle(new(0f, 0f), new(0.14f, -0.55f), new(0.48f, 0f))),
            new(NearWingElbow, Turn: Track.Angle(new(0f, 0f), new(0.14f, 0.45f), new(0.48f, 0f))),
            new(FarWingShoulder, Turn: Track.Angle(new(0f, 0f), new(0.14f, 0.55f), new(0.48f, 0f))),
            new(FarWingElbow, Turn: Track.Angle(new(0f, 0f), new(0.14f, -0.45f), new(0.48f, 0f))),
        ],
    };

    public static SkeletonClip2D Death { get; } = new("dragon-death", 0.90f)
    {
        Joints =
        [
            new(Body, Turn: Track.Angle(new(0f, 0f), new(0.32f, 1.45f), new(0.90f, 1.65f))),
            new(NeckBase, Turn: Track.Angle(new(0f, 0f), new(0.32f, -0.50f), new(0.90f, -0.75f))),
            new(NeckMid, Turn: Track.Angle(new(0f, 0f), new(0.32f, -0.40f), new(0.90f, -0.55f))),
            new(Jaw, Turn: Track.Angle(new(0f, 0f), new(0.24f, -0.50f), new(0.90f, -0.35f))),
            new(Tail0, Turn: Track.Angle(new(0f, 0f), new(0.90f, 0.45f))),
            new(Tail1, Turn: Track.Angle(new(0f, 0f), new(0.90f, 0.35f))),
            new(NearWingShoulder, Turn: Track.Angle(new(0f, 0f), new(0.32f, -0.75f), new(0.90f, -0.85f))),
            new(NearWingElbow, Turn: Track.Angle(new(0f, 0f), new(0.32f, 0.85f), new(0.90f, 1.05f))),
            new(NearWingWrist, Turn: Track.Angle(new(0f, 0f), new(0.32f, 0.70f), new(0.90f, 0.90f))),
            new(FarWingShoulder, Turn: Track.Angle(new(0f, 0f), new(0.32f, 0.75f), new(0.90f, 0.85f))),
            new(FarWingElbow, Turn: Track.Angle(new(0f, 0f), new(0.32f, -0.75f), new(0.90f, -0.95f))),
            new(FarWingWrist, Turn: Track.Angle(new(0f, 0f), new(0.32f, -0.60f), new(0.90f, -0.80f))),
        ],
    };

    public static ImmutableArray<SkeletonClip2D> All { get; } =
    [
        Hover,
        Breath,
        Swoop,
        Hit,
        Death,
    ];
}
