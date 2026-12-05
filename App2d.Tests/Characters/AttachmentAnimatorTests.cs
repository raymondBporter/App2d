using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;

namespace App2d.Tests.Characters;

public sealed class AttachmentAnimatorTests
{
    [Fact]
    public void AnInterruptedBlendStartsAtTheLastDisplayedShapeAndKeepsOtherTracksPlaying()
    {
        var body = Piece("body", 1);
        var trim = Piece("trim", 1);
        var character = CharacterWith([body, trim], ImmutableDictionary<string, AttachmentAnimation>.Empty
            .Add("flutter", new(2, [AttachmentTrack.Replace(body.Name, Piece(body.Name, 5))], AttachmentPlayMode.Loop))
            .Add("settle", new(2, [AttachmentTrack.Replace(body.Name, Piece(body.Name, 7))]))
            .Add("glow", new(4, [AttachmentTrack.Replace(trim.Name, Piece(trim.Name, 9))])));
        var player = new AttachmentAnimator(character);
        var rest = CharacterPose.Rest(character.Skeleton);
        player.Sample(rest);
        Assert.True(player.PlayAnimation("flutter", "banner", blendSeconds: 1));
        Assert.True(player.PlayAnimation("glow", "banner", blendSeconds: 0));

        var halfway = player.Sample(At(rest, .5));
        Assert.Equal(3, Radius(character, halfway, "body"));
        Assert.Equal(9, Radius(character, halfway, "trim"));
        Assert.True(player.PlayAnimation("settle", blendSeconds: 1));

        Assert.Equal(3, Radius(character, player.Sample(At(rest, .5)), "body"));
        var interrupted = player.Sample(At(rest, 1));
        Assert.Equal(5, Radius(character, interrupted, "body"));
        Assert.Equal(9, Radius(character, interrupted, "trim"));
        Assert.Equal(3, Radius(character, halfway, "body"));
        Assert.Equal(4, Radius(character, player.Sample(At(rest, 3)), "body"));
        Assert.Equal(1, Radius(character, player.Sample(At(rest, 3.5)), "body"));
    }

    [Theory]
    [InlineData(AttachmentPlayMode.Once, 1)]
    [InlineData(AttachmentPlayMode.Hold, 4)]
    [InlineData(AttachmentPlayMode.Loop, 2)]
    [InlineData(AttachmentPlayMode.PingPong, 4)]
    public void PlaybackModeControlsHowAFrameClipSamplesPastItsEnd(AttachmentPlayMode mode, float expected)
    {
        var basis = Piece("body", 1);
        var frames = new AnimationClip2D<Attachment>([Piece(basis.Name, 2), Piece(basis.Name, 4)], 2);
        var character = CharacterWith([basis], ImmutableDictionary<string, AttachmentAnimation>.Empty
            .Add("flutter", new(frames.Duration, [AttachmentTrack.Frames(basis.Name, frames)])));
        var player = new AttachmentAnimator(character);
        Assert.True(player.PlayAnimation("flutter", mode: mode, blendSeconds: 0));
        var pose = player.Sample(At(CharacterPose.Rest(character.Skeleton), 1.25));
        Assert.Equal(expected, Radius(character, pose, basis.Name));
    }

    /// <summary>A pose of its own at a clock, so an earlier sample keeps what it showed.</summary>
    private static CharacterPose At(CharacterPose pose, double clock)
    {
        var copy = pose.Copy();
        copy.Clock = clock;
        return copy;
    }

    private static MountedShape Piece(string name, float radius) =>
        new(name, PersonSkeleton.HeadArt, Ellipse2D.Builder.Create(new(radius, radius)), new() { Fill = "#000000" });

    private static Character CharacterWith(ImmutableArray<Attachment> pieces, ImmutableDictionary<string, AttachmentAnimation> clips) => new()
    {
        Name = "banner",
        Skeleton = PersonSkeleton.Skeleton,
        Roles = ImmutableDictionary<string, SkeletonClip2D>.Empty,
        Worn = [new("banner", PersonSkeleton.HeadArt, pieces)
        {
            Animation = new("idle", ImmutableDictionary<string, AttachmentState>.Empty.Add("idle", new(pieces)), clips)
        }]
    };

    private static float Radius(Character character, CharacterPose pose, string piece) =>
        Assert.IsType<Ellipse2D>(Assert.IsType<MountedShape>(Assert.Single(character.Drawn(pose), item => item.Name == piece)).Shape).Radii.X;
}
