using App2d.Core.Animation;
using App2d.Core.Kinematics;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Animation;

/// <summary>Plays the authored weapon motion with the near arm. Both shoulders trade places in the plane so the
/// grip, blade tip and launch point follow the same path the simulation uses. Each arm keeps its own depth.</summary>
internal sealed class LeftWeaponPoses(Skeleton2D skeleton)
{
    private readonly Dictionary<SkeletonClip2D, SkeletonClip2D> _clips = [];

    public SkeletonClip2D Get(SkeletonClip2D clip)
    {
        if (_clips.TryGetValue(clip, out var left)) return left;
        return _clips[clip] = new(clip.Name, clip.Duration, clip.Loop)
        {
            Joints = [.. clip.Joints.Where(t => t.Joint is not (LeftShoulder or RightShoulder)),
                Shoulder(RightShoulder, LeftShoulder), Shoulder(LeftShoulder, RightShoulder)],
            Limbs = [.. clip.Limbs.Select(t => t with { Limb = SwapArm(t.Limb) })],
            Contacts = [.. clip.Contacts.Select(c => c with { Limb = SwapArm(c.Limb) })],
            Mounts = [.. clip.Mounts.Select(t => t with { Mount = SwapGrip(t.Mount) })],
            Markers = clip.Markers,
            Travel = clip.Travel,
            AttachmentStates = clip.AttachmentStates
        };

        JointTrack2D Shoulder(JointId from, JointId to)
        {
            var source = clip.Joints.FirstOrDefault(t => t.Joint == from);
            var offset = (skeleton.Joints[(int)from].Rest.Translation - skeleton.Joints[(int)to].Rest.Translation) / skeleton.Joints[(int)to].MoveScale;
            var move = source.Move is { } track
                ? new Track<Vector2f>(track.Rule, [.. track.Keys.Select(k => k with { Value = k.Value + offset })])
                : Track.Constant(offset);
            return source with { Joint = to, Move = move };
        }
    }

    private static LimbId SwapArm(LimbId limb) => limb switch { LeftArm => RightArm, RightArm => LeftArm, _ => limb };
    private static MountId SwapGrip(MountId mount) => mount switch
    {
        SwordHand or BowHand => LeftWeaponHand,
        RightGrip => LeftGrip,
        LeftGrip => RightGrip,
        _ => mount
    };
}
