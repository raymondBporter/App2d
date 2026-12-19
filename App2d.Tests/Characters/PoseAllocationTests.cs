using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Cast.Skeletons;
using App2d.Core.Rendering;
using App2d.Simulation.Enemies;
using System.Runtime.InteropServices;
using App2d.Core.Rendering.Characters;

namespace App2d.Tests.Characters;

/// <summary>Posing a character every tick, listing what is drawn on it and painting those pieces every frame reuse what they made the first time.</summary>
public sealed class PoseAllocationTests
{
    [Fact]
    public void SteppingAndDrawingEveryEnemyAllocatesNothingOnceWarm()
    {
        foreach (var type in Roster.Enemies)
        {
            var character = type.Character;
            var animator = new CharacterAnimator(character);
            var role = character.Clip(CharacterAnimator.Walk) is null ? CharacterAnimator.Idle : CharacterAnimator.Walk;
            var events = new List<CharacterEvent>(64);
            var drawn = new List<Attachment>(256);
            var step = 0;

            // Walks along, attacks whenever the last attack is over, takes a hurt face now and then, and is drawn.
            void Step()
            {
                step++;
                if (animator.ActionComplete) animator.EndAction();
                if (step % 150 == 0) animator.TryStart(CharacterAnimator.Attack);
                events.Clear();
                animator.Step(1f / 120, new(step * .01f, 0), step / 400 % 2 == 0 ? 1 : -1, role, .01f, false, events, step % 90 < 20 ? (PersonFace.Slot, "hurt") : null);
                drawn.Clear();
                character.AppendDrawn(drawn, animator.Pose);
            }

            for (var i = 0; i < 1200; i++) Step();

            // The runtime now and then allocates on this thread for its own reasons while the whole suite runs, so one
            // clean stretch out of a few is the proof: code that allocated would do it in every one.
            var least = long.MaxValue;
            for (var attempt = 0; attempt < 5 && least > 0; attempt++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 300; i++) Step();
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            Assert.True(least == 0, $"'{character.Name}' allocated {least} bytes over 300 steps.");
        }
    }

    [Fact]
    public void PaintingEveryCharactersPiecesAllocatesNothingOnceWarm()
    {
        var mesh = new LayeredMesh { PixelsPerUnit = 60 };
        foreach (var character in Roster.Enemies.Select(e => e.Character).Append(Roster.Hero))
        {
            var animator = new CharacterAnimator(character);
            var role = character.Clip(CharacterAnimator.Walk) is null ? CharacterAnimator.Idle : CharacterAnimator.Walk;
            var events = new List<CharacterEvent>(64);
            var drawn = new List<Attachment>(256);
            var step = 0;

            // A frame: the character moves on, and every piece on it is painted into the mesh the renderer keeps.
            void Frame()
            {
                step++;
                events.Clear();
                animator.Step(1f / 60, new(step * .02f, 0), 1, role, .02f, false, events, null);
                drawn.Clear();
                character.AppendDrawn(drawn, animator.Pose);
                mesh.Clear();
                AttachmentPainter.Paint(mesh, animator.Pose.Posed, CollectionsMarshal.AsSpan(drawn));
            }

            for (var i = 0; i < 240; i++) Frame();

            var least = long.MaxValue;
            for (var attempt = 0; attempt < 5 && least > 0; attempt++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 120; i++) Frame();
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            Assert.True(least == 0, $"Painting '{character.Name}' allocated {least} bytes over 120 frames.");
        }
    }

    [Fact]
    public void ResamplingAPoseChangesItInPlaceAndLeavesACopyAlone()
    {
        var skeleton = PersonSkeleton.Skeleton;
        var walk = PersonClips.PersonWalk;
        var pose = CharacterPose.Sample(skeleton, walk, 0).At(new(3, 0), mirror: true);
        var kept = pose.Copy();
        var before = pose.World.ToArray();

        Assert.Same(pose, pose.Resample(walk, walk.Duration / 3));

        Assert.NotEqual(before, pose.World.ToArray());
        Assert.Equal(before, kept.World.ToArray());
        Assert.Equal(new Vector2f(3, 0), pose.Position);
        Assert.True(pose.Transform.IsMirrored);
        Assert.Equal(CharacterPose.Sample(skeleton, walk, walk.Duration / 3).World.ToArray(), pose.World.ToArray());
    }
}
