using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using System.Numerics;

namespace App2d.Tests.Characters;

public sealed class PoseTransitionTests
{
    [Fact]
    public void OrderedLayersShareTheSameRulesForMountsFacesAndViewMarkers()
    {
        const MountId grip = PersonSkeleton.LeftGrip;
        var mask = new SkeletonMask2D([], [], [grip]);
        PoseOverlay Layer(float angle, string face, string marker, float weight = 1) =>
            new(new SkeletonClip2D(face, 1)
            {
                Mounts = [new(grip, Track.Constant(new Vector3f(0, angle, 0)))],
                AttachmentStates = [PersonFace.State(Track.Constant(face))],
                Markers = [new(marker, 0)]
            }, 0, mask, weight);

        var pose = CharacterPose.Sample(PersonSkeleton.Skeleton, PersonClips.PersonIdle, 0, overlays:
        [
            Layer(.2f, "hurt", ClipMarkers.ProfileView),
            Layer(.4f, "focused", ClipMarkers.ProfileView),
            Layer(.8f, "delighted", ClipMarkers.BackView),
            Layer(1, "worried", ClipMarkers.ProfileView, .25f)
        ]);
        Assert.Equal("delighted", pose.AttachmentState(PersonFace.Slot));
        Assert.True(pose.SeenFromBehind);
        Assert.InRange(pose.MountTilt(grip), .84f, .86f);
    }

    [Fact]
    public void SwitchingClipsHoldsContinuityAtZeroKeepsBonesRigidAndSettlesOnTheNewClip()
    {
        var skeleton = PersonSkeleton.Skeleton;
        var pose = CharacterPose.Rest(skeleton);
        var transition = new PoseTransition(skeleton);

        pose.Resample(PersonClips.PersonRun, .18, true, transition: transition);
        var before = pose.World.ToArray();

        // Starting a transition at dt = 0 leaves the pose where it was rather than popping to the new clip.
        transition.Begin(.1f);
        pose.Resample(PersonClips.PersonIdle, 0, true, transition: transition);
        Assert.True(transition.IsBlending);
        for (var i = 0; i < skeleton.Count; i++)
        {
            AssertClose(before[i].Translation, pose.World[i].Translation);
        }

        // Half way through, the hand is half way between the two clips while IK keeps every limb segment its exact length.
        transition.Advance(.05f);
        pose.Resample(PersonClips.PersonIdle, .05, true, transition: transition);
        var idleMid = CharacterPose.Sample(skeleton, PersonClips.PersonIdle, .05, true);
        const int hand = (int)PersonSkeleton.RightHand;
        const int elbow = (int)PersonSkeleton.RightElbow;
        const int upper = (int)PersonSkeleton.RightUpperArm;
        Assert.True(Vector2f.Distance(pose.World[hand].Translation, before[hand].Translation) > .05f);
        Assert.True(Vector2f.Distance(pose.World[hand].Translation, idleMid.World[hand].Translation) > .05f);
        Assert.Equal(skeleton.Joints[elbow].Rest.Translation.Length(),
            Vector2f.Distance(pose.World[upper].Translation, pose.World[elbow].Translation), 4);
        Assert.Equal(skeleton.Joints[hand].Rest.Translation.Length(),
            Vector2f.Distance(pose.World[elbow].Translation, pose.World[hand].Translation), 4);

        // Once the duration has passed, the blend is finished and the pose matches the target clip alone.
        transition.Advance(.05f);
        pose.Resample(PersonClips.PersonIdle, .1, true, transition: transition);
        Assert.False(transition.IsBlending);
        var settled = CharacterPose.Sample(skeleton, PersonClips.PersonIdle, .1, true);
        for (var i = 0; i < skeleton.Count; i++)
        {
            AssertClose(settled.World[i].Translation, pose.World[i].Translation);
        }
    }

    [Fact]
    public void JointTurnsWrapTheShortWayRoundAndMountsInterpolateOnUnitQuaternions()
    {
        var skeleton = PersonSkeleton.Skeleton;
        var pose = CharacterPose.Rest(skeleton);
        var transition = new PoseTransition(skeleton);

        // SwordSideCut keys RightShoulder near -5.81 rad (-333 deg, or +27 deg wrapped); Idle keys 0 rad.
        pose.Resample(HeroClips.SwordSideCut, .0833, transition: transition);
        var sideCutShoulder = pose.Local[(int)PersonSkeleton.RightShoulder].Rotation;
        Assert.True(sideCutShoulder < -5f);

        transition.Begin(.1f);
        transition.Advance(.05f);
        pose.Resample(PersonClips.PersonIdle, 0, true, transition: transition);

        // Half way back to 0 rad should sit near +0.23 rad (+13.5 deg), not spin through -2.9 rad (-166 deg).
        var wrappedMid = Angles.WrapSigned(pose.Local[(int)PersonSkeleton.RightShoulder].Rotation);
        Assert.InRange(wrappedMid, 0f, .5f);

        // 3D sword mount stays unit-length and smoothly rotates out-of-plane between the two poses.
        var swordQ = pose.MountRotations[(int)PersonSkeleton.SwordHand];
        Assert.Equal(1f, swordQ.Length(), 4);
        Assert.True(Quaternion.Dot(Quaternion.Identity, swordQ) is > .7f and < .9999f);
    }

    [Fact]
    public void InterruptingABlendStartsFromWhatWasOnScreenAndLeavesUnchangedLimbsMovingAtFullPace()
    {
        var skeleton = PersonSkeleton.Skeleton;
        var pose = CharacterPose.Rest(skeleton);
        var transition = new PoseTransition(skeleton);
        var overlay = new PoseOverlay(PersonClips.BowAttack, .4, PersonSkeleton.UpperBody);

        // Running with a bow overlay: start blending the overlay off while continuing to run.
        pose.Resample(PersonClips.PersonRun, .20, true, [overlay], transition: transition);
        transition.Begin(.1f);
        transition.Advance(.03f);
        pose.Resample(PersonClips.PersonRun, .20, true, transition: transition);
        var midBlend = pose.World.ToArray();

        // The legs never jumped when the upper-body overlay ended, so they match the run pose immediately.
        var pureRun = CharacterPose.Sample(skeleton, PersonClips.PersonRun, .20, true);
        AssertClose(pureRun.World[(int)PersonSkeleton.LeftFoot].Translation, pose.World[(int)PersonSkeleton.LeftFoot].Translation);
        Assert.True(Vector2f.Distance(pureRun.World[(int)PersonSkeleton.LeftHand].Translation, pose.World[(int)PersonSkeleton.LeftHand].Translation) > .05f);

        // Interrupting mid-blend into Jump starts from midBlend at dt = 0 with zero pop.
        transition.Begin(.1f);
        pose.Resample(PersonClips.PersonJump, 0, transition: transition);
        for (var i = 0; i < skeleton.Count; i++)
        {
            AssertClose(midBlend[i].Translation, pose.World[i].Translation);
        }
    }

    private static void AssertClose(Vector2f expected, Vector2f actual) =>
        Assert.True(Vector2f.Distance(expected, actual) < 1e-3f, $"Expected {expected}, got {actual}.");
}
