using App2d.Core.Animation;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Snakes.SnakeSkeleton;

namespace App2d.Core.Library.Actors.Snakes;

public static class SnakeClips
{
    public static SkeletonClip2D Idle { get; } = Wave(false);
    public static SkeletonClip2D Slither { get; } = Wave(true);

    // Bake the side projection once. The wave travels from head to tail. At the bends the spine
    // comes forward or recedes in the drawing order, and the belly follows a shallow arc on screen.
    private static SkeletonClip2D Wave(bool moving)
    {
        const int frames = 24;
        var duration = moving ? 1f : 2.4f;
        var tracks = ImmutableArray.CreateBuilder<JointTrack2D>();
        for (var i = 0; i <= Segments; i++)
        {
            var moves = new Key<Vector2f>[frames + 1];
            var layers = new Key<float>[frames + 1];
            for (var frame = 0; frame <= frames; frame++)
            {
                var time = duration * frame / frames;
                var phase = MathF.Tau * (frame % frames) / frames;
                var here = Offset(i, phase);
                var parent = i == 0 ? default : Offset(i - 1, phase);
                moves[frame] = new(time, here.Move - parent.Move);
                layers[frame] = new(time, here.Depth - parent.Depth);
            }
            tracks.Add(new((JointId)i, Track.Of<Vector2f>(moves), Layer: Track.Linear(layers)));
        }
        return new(moving ? "snake-slither" : "snake-idle", duration, loop: true)
        {
            Joints = tracks.ToImmutable(),
            Travel = moving ? Track.Of<Vector2f>(new(0, default), new(duration, new(1.8f, 0))) : null,
        };

        (Vector2f Move, float Depth) Offset(int i, float phase)
        {
            var angle = phase + MathF.Tau * i / 10;
            var sway = MathF.Sin(angle);
            var amplitude = moving ? 1f : .28f;
            var lift = .08f * (1 + sway) * amplitude + MathF.Max(0, i - 13) * .012f * MathF.Sin(phase);
            return (new(.047f * MathF.Sin(2 * angle) * amplitude, lift), .045f * sway * amplitude);
        }
    }

    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);

    public static SkeletonClip2D Bite { get; } = new("snake-bite", 1.12f)
    {
        Joints = [.. RearAndStrike(),
            new(Jaw, Turn: Track.Angle(new(0, 0), new(.28f, -.28f), new(.46f, -.94f), new(.56f, -.82f),
                new(.63f, 0), new(.82f, -.13f), new(1.12f, 0)))],
        Markers = [new("hiss", .04f), new("strike", .47f), new("recover", .69f)],
    };

    private static IEnumerable<JointTrack2D> RearAndStrike()
    {
        // The back half stays planted. Curl the neck into an S, then unfold it toward the target.
        Vector2f[] rear = [new(-.54f, .245f), new(-.37f, .34f), new(-.26f, .51f), new(-.26f, .72f),
            new(-.35f, .91f), new(-.43f, 1.1f), new(-.43f, 1.32f), new(-.33f, 1.51f), new(-.14f, 1.63f), new(.08f, 1.66f)];
        for (var i = 1; i < rear.Length; i++)
        {
            var joint = (JointId)(9 + i);
            var rest = Skeleton.Joints[(int)joint].Rest.Translation;
            var coil = rear[i] - rear[i - 1] - rest;
            var extend = new Vector2f(.22f, .065f + .065f * MathF.Sin(i * .65f)) - rest;
            yield return new(joint, Move: new(Smooth, new(0, default), new(.36f, coil), new(.45f, coil),
                new(.6f, extend), new(.68f, extend), new(.86f, coil * .46f), new(1.12f, default)),
                Turn: joint == Head ? Track.Angle(new(0, 0), new(.36f, .17f), new(.48f, .08f),
                    new(.6f, -.17f), new(.81f, .06f), new(1.12f, 0)) : null);
        }
    }

    public static SkeletonClip2D Hit { get; } = new("snake-hit", .3f)
    {
        Joints = [new((JointId)0, Move: new(Smooth, new(0, default), new(.09f, new(-.16f, 0)), new(.3f, default))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.08f, .35f), new(.3f, 0)))],
    };

    public static SkeletonClip2D Death { get; } = new("snake-death", .55f)
    {
        Joints = [.. Enumerable.Range(14, 5).Select(i => new JointTrack2D((JointId)i,
            Move: new(Smooth, new(0, default), new(.12f, new(0, .025f)),
                new(.42f, new(.02f, Rest(i - 1).Y - Rest(i).Y)))))],
    };
}
