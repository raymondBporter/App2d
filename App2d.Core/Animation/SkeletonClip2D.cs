using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Numerics;

namespace App2d.Core.Animation;

/// <summary>
/// Keys for one joint, as changes from its rest: a move in its parent's axes, a turn in radians, and a change to its layer
/// in the drawing order, which brings a far arm in front of the body or sends a near one behind.
/// </summary>
public readonly record struct JointTrack2D(JointId Joint, Track<Vector2f>? Move = null, Track<float>? Turn = null, Track<float>? Layer = null);

/// <summary>
/// Keys for one limb, by its index in <see cref="Skeleton2D.Limbs"/>: where its end goes, as a move from where the end rests
/// in the limb's frame, and the side its middle joint folds to. A limb with no keys keeps its end at rest in its frame.
/// </summary>
public readonly record struct LimbTrack2D(LimbId Limb, Track<Vector2f>? Target = null, Track<int>? Bend = null);

/// <summary>
/// Plants a limb's end on the ground from <see cref="Start"/> until <see cref="Finish"/>. <see cref="Target"/> is a move from
/// where the end rests, fixed in the ground at the start of the cycle, so the clip's travel carries the body past it.
/// </summary>
public readonly record struct LimbContact2D(LimbId Limb, float Start, float Finish, Vector2f Target);

/// <summary>
/// One limb as a clip leaves it, before anything is solved: its target's move from rest in the limb's frame, the side it
/// folds to, and where a contact plants its end. <see cref="Release"/> is how far a layer has taken the limb away from that
/// plant: 0 holds it, 1 lets go.
/// </summary>
public readonly record struct LimbSample2D(Vector2f Move, int Bend, Vector2f? Planted = null, float Release = 0);

/// <summary>
/// Keys that turn one mount out of the skeleton's plane, by its index in <see cref="Skeleton2D.Mounts"/>: a twist about the
/// mount's X, a tilt about its Y and a turn about Z, in radians, applied in that order. This is how a swung sword shows its
/// flat or its edge. The pose itself stays 2D; only what is drawn on the mount is turned.
/// </summary>
public readonly record struct MountTrack2D(MountId Mount, Track<Vector3f> Turn);

/// <summary>Keys that select a worn item's state by name. An empty state hides the item.</summary>
public readonly record struct AttachmentStateTrack(string Slot, Track<string> State);

/// <summary>The joints, limbs and mounts a layered clip takes over, such as the upper body over a walk.</summary>
public sealed record SkeletonMask2D(ImmutableArray<JointId> Joints, ImmutableArray<LimbId> Limbs, ImmutableArray<MountId> Mounts)
{
    /// <summary>This mask for a skeleton that numbers things differently, as a <see cref="SkeletonGraft2D"/> does; what is gone there is left out.</summary>
    public SkeletonMask2D Renumbered(SkeletonMap2D map) =>
        new([.. Joints.Select(j => map[j]).Where(j => j != JointId.None)], [.. Limbs.Select(l => map[l]).Where(l => l != LimbId.None)], [.. Mounts.Select(m => map[m]).Where(m => m != MountId.None)]);
}

/// <summary>A named moment in a clip, such as a footstep or a strike.</summary>
public readonly record struct ClipMarker2D(string Name, float Time);

/// <summary>
/// An animation for one <see cref="Skeleton2D"/>: keys for joints, goals for limbs, and how far the character travels.
/// Times are seconds from the start of the clip. Sampling writes a pose and limb samples; one clip can then be laid over
/// another, and IK places the limbs last.
/// </summary>
public sealed class SkeletonClip2D(string name, float duration, bool loop = false) : IValidatable
{
    public string Name { get; } = name;
    public float Duration { get; } = duration;
    public bool Loop { get; } = loop;
    public ImmutableArray<JointTrack2D> Joints { get; init; } = [];
    public ImmutableArray<LimbTrack2D> Limbs { get; init; } = [];
    public ImmutableArray<MountTrack2D> Mounts { get; init; } = [];
    public ImmutableArray<LimbContact2D> Contacts { get; init; } = [];
    public ImmutableArray<ClipMarker2D> Markers { get; init; } = [];
    /// <summary>How far the character has moved along the ground. Null stays in place.</summary>
    public Track<Vector2f>? Travel { get; init; }
    public ImmutableArray<AttachmentStateTrack> AttachmentStates { get; init; } = [];

    /// <summary>Checks the authored channels and key data independently of the rig that will play this clip.</summary>
    public void Validate()
    {
        Ensure.NotNullOrWhiteSpace(Name);
        Ensure.Positive(Duration);
        Ensure.ThrowIf(Joints.IsDefault || Limbs.IsDefault || Mounts.IsDefault || Contacts.IsDefault ||
            Markers.IsDefault || AttachmentStates.IsDefault, "A clip's channel lists must be present.");
        ValidateKeys(Travel, static value => Ensure.Finite(value));
        foreach (var joint in Joints)
        {
            Ensure.NonNegative((int)joint.Joint);
            ValidateKeys(joint.Move, static value => Ensure.Finite(value));
            ValidateKeys(joint.Turn, static value => Ensure.Finite(value));
            ValidateKeys(joint.Layer, static value => Ensure.Finite(value));
        }
        foreach (var limb in Limbs)
        {
            Ensure.NonNegative((int)limb.Limb);
            ValidateKeys(limb.Target, static value => Ensure.Finite(value));
            ValidateKeys(limb.Bend, static value => Ensure.NonZero(value));
        }
        foreach (var mount in Mounts)
        {
            Ensure.NonNegative((int)mount.Mount);
            Ensure.NotNull(mount.Turn);
            ValidateKeys(mount.Turn, static value => Ensure.Finite(value));
        }
        foreach (var contact in Contacts)
        {
            Ensure.NonNegative((int)contact.Limb);
            Ensure.InRange(contact.Start, 0f, Duration);
            Ensure.InRange(contact.Finish, contact.Start, Duration);
            Ensure.Finite(contact.Target);
        }
        foreach (var marker in Markers)
        {
            Ensure.NotNullOrWhiteSpace(marker.Name);
            Ensure.InRange(marker.Time, 0f, Duration);
        }
        foreach (var attachment in AttachmentStates)
        {
            Ensure.NotNullOrWhiteSpace(attachment.Slot);
            Ensure.NotNull(attachment.State);
            // The empty state deliberately hides the item.
            ValidateKeys(attachment.State, static value => Ensure.NotNull(value));
        }
    }

    private static void ValidateKeys<T>(Track<T>? track, Action<T> validateValue)
    {
        if (track is null) return;
        Ensure.ThrowIf(!track.Rule.IsInitialized, "A track needs an interpolation rule.");
        foreach (var key in track.Keys)
        {
            Ensure.Finite(key.Time);
            Ensure.ThrowIf(key.Next is { IsInitialized: false }, "A key's interpolation rule must be initialized.");
            validateValue(key.Value);
        }
    }

    /// <summary>The latest matching marker name at or before the sample, allowing for rounding at a frame boundary.</summary>
    public string? LastMarkerName(float seconds, Func<string, bool> named)
    {
        const float slack = 1e-4f;
        ClipMarker2D? last = null;
        foreach (var marker in Markers)
        {
            if (named(marker.Name) && marker.Time <= seconds + slack && (last is not { } found || marker.Time > found.Time)) last = marker;
        }
        return last?.Name;
    }

    /// <summary>The time of the first marker with this name, or null.</summary>
    public float? Marker(string name)
    {
        foreach (var marker in Markers)
        {
            if (marker.Name == name) return marker.Time;
        }
        return null;
    }

    /// <summary>How far the clip travels over one full play: the stride a walk covers per cycle.</summary>
    public Vector2f Stride(Skeleton2D skeleton) => TravelAt(skeleton, Duration) - TravelAt(skeleton, 0);

    /// <summary>How far this skeleton has travelled at <paramref name="time"/>.</summary>
    /// <summary>
    /// This clip for a skeleton that numbers things differently, as a <see cref="SkeletonGraft2D"/> does. A track or contact
    /// whose joint, limb or mount is gone there is left out. A half that only rides along gives up its travel and contacts.
    /// </summary>
    public SkeletonClip2D Renumbered(SkeletonMap2D map, bool rides = false) => new(Name, Duration, Loop)
    {
        Joints = [.. Joints.Where(t => map[t.Joint] != JointId.None).Select(t => t with { Joint = map[t.Joint] })],
        Limbs = [.. Limbs.Where(t => map[t.Limb] != LimbId.None).Select(t => t with { Limb = map[t.Limb] })],
        Mounts = [.. Mounts.Where(t => map[t.Mount] != MountId.None).Select(t => t with { Mount = map[t.Mount] })],
        Contacts = rides ? [] : [.. Contacts.Where(c => map[c.Limb] != LimbId.None).Select(c => c with { Limb = map[c.Limb] })],
        Markers = Markers,
        Travel = rides ? null : Travel,
        AttachmentStates = AttachmentStates,
    };

    public Vector2f TravelAt(Skeleton2D skeleton, float time) => (Travel?.Sample(time) ?? default) * skeleton.TravelScale;

    /// <summary>
    /// Writes the keyed pose and one sample per limb, in the order of <see cref="Skeleton2D.Limbs"/>. The pose is in place:
    /// travel is not added to it. Nothing is solved yet, so another clip can still be laid over this one.
    /// </summary>
    public void Sample(Skeleton2D skeleton, float time, Span<RigidTransform2D> local, Span<LimbSample2D> limbs, bool reversed = false)
    {
        // Reversed, every sideways move and every turn goes the other way, while the rest pose stays as it is.
        var side = new Vector2f(reversed ? -1 : 1, 1);
        for (var i = 0; i < skeleton.Count; i++) local[i] = skeleton.Joints[i].Rest;
        foreach (var track in Joints)
        {
            var joint = (int)track.Joint;
            var rest = local[joint];
            var move = (track.Move?.Sample(time) ?? default) * skeleton.Joints[joint].MoveScale * side;
            local[joint] = new(rest.Translation + move, rest.Rotation + (track.Turn?.Sample(time) ?? 0) * side.X);
        }
        for (var i = 0; i < skeleton.Limbs.Length; i++) limbs[i] = new(default, skeleton.Limbs[i].Bend);
        foreach (var track in Limbs)
        {
            var limb = skeleton.Limbs[(int)track.Limb];
            limbs[(int)track.Limb] = new((track.Target?.Sample(time) ?? default) * limb.TargetScale * side, track.Bend?.Sample(time) ?? limb.Bend);
        }
        foreach (var contact in Contacts)
        {
            if (time < contact.Start || time >= contact.Finish && !(time == Duration && contact.Finish == Duration)) continue;
            // The ground does not travel with the character, so in place the planted point slides back by the travel so far.
            var limb = skeleton.Limbs[(int)contact.Limb];
            var planted = skeleton.RestWorld[(int)limb.End].Translation + contact.Target * limb.TargetScale * side + TravelAt(skeleton, 0) - TravelAt(skeleton, time);
            limbs[(int)contact.Limb] = limbs[(int)contact.Limb] with { Planted = planted };
        }
    }

    /// <summary>
    /// Lays one sampled clip over another. The joints and limbs in <paramref name="mask"/> move toward the clip on top by
    /// <paramref name="weight"/> (0 keeps what is underneath, 1 replaces it); a limb takes the top clip's bend from half way. A
    /// foot the clip underneath has planted lets go as the top clip takes its leg over.
    /// </summary>
    public static void Overlay(Span<RigidTransform2D> local, Span<LimbSample2D> limbs, ReadOnlySpan<RigidTransform2D> overLocal,
        ReadOnlySpan<LimbSample2D> overLimbs, SkeletonMask2D mask, float weight = 1)
    {
        weight = MathF.Min(weight, 1);
        foreach (var id in mask.Joints)
        {
            var joint = (int)id;
            var under = local[joint];
            var over = overLocal[joint];
            local[joint] = weight >= 1
                ? over
                : new(Vector2f.Lerp(under.Translation, over.Translation, weight), under.Rotation + Angles.WrapSigned(over.Rotation - under.Rotation) * weight);
        }
        foreach (var id in mask.Limbs)
        {
            var limb = (int)id;
            var under = limbs[limb];
            var over = overLimbs[limb];
            limbs[limb] = new(weight >= 1 ? over.Move : Vector2f.Lerp(under.Move, over.Move, weight), weight >= .5f ? over.Bend : under.Bend,
                under.Planted, MathF.Max(under.Release, weight));
        }
    }

    /// <summary>
    /// Writes how each mount is turned out of the plane, in the order of <see cref="Skeleton2D.Mounts"/>. A mount with no keys
    /// lies flat. Keys are angles because angles are easy to write; this is where they become rotations, and everything after
    /// it (laying clips over each other, easing between them, drawing) works on the rotation alone.
    /// </summary>
    public void SampleMounts(float time, Span<Quaternion> mounts, bool reversed = false)
    {
        mounts.Fill(Quaternion.Identity);
        foreach (var track in Mounts)
        {
            var turn = track.Turn.Sample(time);
            mounts[(int)track.Mount] = Frame3D.Rotation(reversed ? new(turn.X, -turn.Y, -turn.Z) : turn);
        }
    }

    /// <summary>Lays one clip's mount rotations over another's: the mounts in <paramref name="mask"/> turn toward the clip on top by <paramref name="weight"/>, the short way round.</summary>
    public static void OverlayMounts(Span<Quaternion> mounts, ReadOnlySpan<Quaternion> overMounts, SkeletonMask2D mask, float weight = 1)
    {
        weight = MathF.Min(weight, 1);
        foreach (var id in mask.Mounts)
        {
            var mount = (int)id;
            mounts[mount] = weight >= 1 ? overMounts[mount] : Quaternion.Normalize(Quaternion.Slerp(mounts[mount], overMounts[mount], weight));
        }
    }

    /// <summary>
    /// Writes the change this clip keys to each joint's layer in the drawing order, zero where it keys none. Give the result to
    /// <see cref="Skeleton2D.ToLayers"/> for each joint's layer.
    /// </summary>
    public void SampleLayers(float time, Span<float> keyed)
    {
        keyed.Clear();
        foreach (var track in Joints)
        {
            if (track.Layer is { } layer) keyed[(int)track.Joint] = layer.Sample(time);
        }
    }

    /// <summary>Lays one clip's layer changes over another's: the joints in <paramref name="mask"/> move toward the clip on top by <paramref name="weight"/>.</summary>
    public static void OverlayLayers(Span<float> keyed, ReadOnlySpan<float> overKeyed, SkeletonMask2D mask, float weight = 1)
    {
        weight = MathF.Min(weight, 1);
        foreach (var joint in mask.Joints) keyed[(int)joint] = float.Lerp(keyed[(int)joint], overKeyed[(int)joint], weight);
    }

    /// <summary>Turns limb samples into goals in the skeleton's own space, against the finished pose of the joints that carry them.</summary>
    public static void Goals(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> local, ReadOnlySpan<LimbSample2D> limbs, Span<LimbGoal2D> goals)
    {
        FrameGoals(skeleton, local, limbs, goals);
        WorldGoals(skeleton, local, goals);
    }

    /// <summary>Each limb's goal position in the frame that carries it, and its end turn in the skeleton's space.</summary>
    internal static void FrameGoals(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> local, ReadOnlySpan<LimbSample2D> limbs, Span<LimbGoal2D> goals)
    {
        for (var i = 0; i < skeleton.Limbs.Length; i++)
        {
            var limb = skeleton.Limbs[i];
            var end = (int)limb.End;
            var rest = skeleton.RestWorld[end];
            // The end holds its resting angle in the skeleton's space, plus whatever its own keys turned it by.
            var turn = rest.Rotation + local[end].Rotation - skeleton.Joints[end].Rest.Rotation;
            var inFrame = (limb.Frame == JointId.None
                ? rest.Translation
                : skeleton.RestWorld[(int)limb.Frame].Inverse().TransformPoint(rest.Translation)) + limbs[i].Move;
            if (limbs[i].Planted is { } planted && limbs[i].Release < 1)
            {
                var plantedInFrame = limb.Frame == JointId.None
                    ? planted
                    : skeleton.WorldOf(local, limb.Frame).Inverse().TransformPoint(planted);
                inFrame = Vector2f.Lerp(plantedInFrame, inFrame, limbs[i].Release);
            }
            goals[i] = new(new(inFrame, turn), limbs[i].Bend);
        }
    }

    /// <summary>Carries each limb's frame-local goal to where that frame sits in <paramref name="local"/>.</summary>
    internal static void WorldGoals(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> local, Span<LimbGoal2D> goals)
    {
        for (var i = 0; i < skeleton.Limbs.Length; i++)
        {
            var frame = skeleton.Limbs[i].Frame;
            if (frame == JointId.None) continue;
            var target = goals[i].Target;
            goals[i] = goals[i] with { Target = target with { Translation = skeleton.WorldOf(local, frame).TransformPoint(target.Translation) } };
        }
    }

    /// <summary>Samples the clip and places the limbs: the finished pose at <paramref name="time"/>, in place.</summary>
    public void Pose(Skeleton2D skeleton, float time, Span<RigidTransform2D> local)
    {
        Span<LimbSample2D> limbs = stackalloc LimbSample2D[skeleton.Limbs.Length];
        Sample(skeleton, time, local, limbs);
        Place(skeleton, local, limbs);
    }

    /// <summary>Finishes a sampled, possibly layered, pose: works out each limb's goal and places it with IK.</summary>
    public static void Place(Skeleton2D skeleton, Span<RigidTransform2D> local, ReadOnlySpan<LimbSample2D> limbs)
    {
        Span<LimbGoal2D> goals = stackalloc LimbGoal2D[skeleton.Limbs.Length];
        Goals(skeleton, local, limbs, goals);
        SkeletonIk2D.Place(skeleton, local, goals);
    }
}
