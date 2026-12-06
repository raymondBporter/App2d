using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;

namespace App2d.Cast.Skeletons;

/// <summary>
/// A centaur: the quadruped without its head, and a person from the waist up, at nine tenths of the size, where its neck was.
/// It has no joints, art or clips of its own. Each half plays a clip made for the skeleton it came from: the quadruped's clip
/// owns the body, legs and travel, and the person's clip is laid over the rider's joints.
/// </summary>
public static class Centaur
{
    public const float RiderScale = 0.9f;

    /// <summary>How the two skeletons are joined, and where each one's joints, limbs and mounts went.</summary>
    public static SkeletonGraft2D Graft { get; } = new(QuadrupedSkeleton.Skeleton, [QuadrupedSkeleton.Head], PersonSkeleton.Skeleton,
        [PersonSkeleton.LeftHip, PersonSkeleton.RightHip], QuadrupedSkeleton.Body, new(new(0.42f, 0.395f)), RiderScale, -0.05f);

    public static Skeleton2D Skeleton => Graft.Skeleton;

    /// <summary>The quadruped's body, then the person's from the waist up.</summary>
    public static ImmutableArray<Attachment> Body { get; } =
    [
        .. Attachment.Renumbered(QuadrupedBodies.Quadruped, Graft.HostJoints, Graft.HostMounts),
        .. Attachment.Renumbered(PersonBody.Standard, Graft.GuestJoints, Graft.GuestMounts, RiderScale),
    ];

    /// <summary>What the rider's clip owns: the person's upper body.</summary>
    public static SkeletonMask2D Rider { get; } = PersonSkeleton.UpperBody.Renumbered(Graft.GuestJoints, Graft.GuestLimbs, Graft.GuestMounts);

    /// <summary>The two idle clips share a two-second loop, with the quadruped's ground contacts.</summary>
    public static SkeletonClip2D Idle { get; } = CreateIdle();

    /// <summary>The rider's hit recoil on a horse that flinches with all four hooves planted.</summary>
    public static SkeletonClip2D Hit { get; } = CreateHit();

    private static SkeletonClip2D CreateIdle()
    {
        var horse = Horse(QuadrupedClips.QuadrupedIdle);
        var rider = Person(PersonClips.PersonIdle);
        return new("centaur-idle", horse.Duration, loop: true)
        {
            Joints = [.. horse.Joints, .. rider.Joints.Where(track => Rider.Joints.Contains(track.Joint))],
            Limbs = [.. horse.Limbs, .. rider.Limbs],
            Contacts = horse.Contacts,
        };
    }

    private static SkeletonClip2D CreateHit()
    {
        var horse = Horse(QuadrupedClips.QuadrupedIdle);
        var rider = Person(PersonClips.PersonHit);
        var body = Graft.HostJoints[QuadrupedSkeleton.Body];
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        return new("centaur-hit", rider.Duration)
        {
            Joints =
            [
                new(body, Move: new(smooth,
                    new(0f, new(-.015f, -.01f)), new(.05f, new(-.04f, -.03f)), new(.3f, default))),
                .. rider.Joints,
            ],
            Limbs = rider.Limbs,
            Contacts = [.. horse.Contacts.Select(contact => contact with { Finish = rider.Duration })],
            AttachmentStates = rider.AttachmentStates,
        };
    }

    /// <summary>A quadruped clip, for the centaur's body and legs.</summary>
    public static SkeletonClip2D Horse(SkeletonClip2D quadruped) => quadruped.Renumbered(Graft.HostJoints, Graft.HostLimbs, Graft.HostMounts);

    /// <summary>A person clip, for the rider. It keeps what it keys from the chest up; the horse owns the ground.</summary>
    public static SkeletonClip2D Person(SkeletonClip2D person) => person.Renumbered(Graft.GuestJoints, Graft.GuestLimbs, Graft.GuestMounts, rides: true);

    /// <summary>Poses the centaur: the horse's clip, with the rider's laid over the rider's joints, each at its own time.</summary>
    public static void Pose(SkeletonClip2D horse, float horseTime, SkeletonClip2D rider, float riderTime, Span<RigidTransform2D> local)
    {
        Span<LimbSample2D> limbs = stackalloc LimbSample2D[Skeleton.Limbs.Length];
        Span<LimbSample2D> riderLimbs = stackalloc LimbSample2D[Skeleton.Limbs.Length];
        Span<RigidTransform2D> riderLocal = stackalloc RigidTransform2D[Skeleton.Count];
        horse.Sample(Skeleton, horseTime, local, limbs);
        rider.Sample(Skeleton, riderTime, riderLocal, riderLimbs);
        SkeletonClip2D.Overlay(local, limbs, riderLocal, riderLimbs, Rider);
        SkeletonClip2D.Place(Skeleton, local, limbs);
    }
}
