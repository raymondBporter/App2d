using App2d.Cast.Clips;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using System.Collections.Immutable;

namespace App2d.Cast.Skeletons;

/// <summary>
/// A centaur on the baby triceratops body: the small green quadruped without its head, and a person from the waist up where
/// its neck was. Cutting <see cref="QuadrupedSkeleton.Head"/> drops the horned head from <see cref="QuadrupedBodies.BabyTriceratops"/>
/// and keeps the 0.7-scale green trunk, tail, four clawed legs and front-paw attack colliders.
/// </summary>
public static class DinoCentaur
{
    public const float RiderScale = 0.72f;

    public static SkeletonGraft2D Graft { get; } = new(
        QuadrupedSkeleton.Baby,
        [QuadrupedSkeleton.Head],
        PersonSkeleton.Skeleton,
        [PersonSkeleton.LeftHip, PersonSkeleton.RightHip],
        QuadrupedSkeleton.Body,
        new(new(0.294f, 0.2765f)),
        RiderScale,
        -0.04f);

    public static Skeleton2D Skeleton => Graft.Skeleton;

    public static ImmutableArray<Attachment> Body { get; } =
    [
        .. Attachment.Renumbered(QuadrupedBodies.BabyTriceratops, Graft.Host),
        .. Attachment.Renumbered(PersonBody.Build(skin: "#e9d3bd", shirt: "#3f4756"), Graft.Guest, RiderScale),
    ];

    public static SkeletonMask2D Rider { get; } = PersonSkeleton.UpperBody.Renumbered(Graft.Guest);

    public static SkeletonClip2D Idle { get; } = CreateIdle();
    public static SkeletonClip2D Hit { get; } = CreateHit();
    public static SkeletonClip2D Death { get; } = CreateDeath();

    private static SkeletonClip2D CreateIdle()
    {
        var dino = Dino(BabyTriceratopsClips.BabyTriceratopsIdle);
        var rider = Person(PersonClips.PersonIdle);
        return new("dino-centaur-idle", dino.Duration, loop: true)
        {
            Joints = [.. dino.Joints, .. rider.Joints.Where(track => Rider.Joints.Contains(track.Joint))],
            Limbs = [.. dino.Limbs, .. rider.Limbs],
            Contacts = dino.Contacts,
        };
    }

    private static SkeletonClip2D CreateHit()
    {
        var dino = Dino(BabyTriceratopsClips.BabyTriceratopsIdle);
        var rider = Person(PersonClips.PersonHit);
        var body = Graft.Host[QuadrupedSkeleton.Body];
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        return new("dino-centaur-hit", rider.Duration)
        {
            Joints =
            [
                new(body, Move: new(smooth,
                    new(0f, new(-.012f, -.008f)), new(.05f, new(-.032f, -.022f)), new(.3f, default))),
                .. rider.Joints,
            ],
            Limbs = rider.Limbs,
            Contacts = [.. dino.Contacts.Select(contact => contact with { Finish = rider.Duration })],
            AttachmentStates = rider.AttachmentStates,
        };
    }

    private static SkeletonClip2D CreateDeath()
    {
        var rider = Person(PersonClips.PersonDeath);
        var body = Graft.Host[QuadrupedSkeleton.Body];
        return new("dino-centaur-collapse", rider.Duration)
        {
            Joints =
            [
                .. rider.Joints,
                new(body,
                    Move: Track.Of<Vector2f>(new(0f, Vector2f.Zero), new(.22f, new(0f, .03f)), new(.73f, new(.06f, -.35f))),
                    Turn: Track.Angle(new(0f, 0f), new(.24f, .2f), new(.73f, -.12f))),
            ],
            Limbs = rider.Limbs,
            Mounts = rider.Mounts,
            AttachmentStates = rider.AttachmentStates,
        };
    }

    /// <summary>A baby-triceratops clip renumbered for the dino centaur's body and legs.</summary>
    public static SkeletonClip2D Dino(SkeletonClip2D dino) => dino.Renumbered(Graft.Host);

    /// <summary>A person clip renumbered for the dino centaur's rider.</summary>
    public static SkeletonClip2D Person(SkeletonClip2D person) => person.Renumbered(Graft.Guest, rides: true);
}
