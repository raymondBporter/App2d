using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;

namespace App2d.Tests.Characters;

public sealed class HumanoidLibraryTests
{
    [Fact]
    public void APersonCanHaveJustOneHandSensor()
    {
        Assert.All(PersonBody.Standard, piece => Assert.Empty(piece.Colliders));
        var sensor = CollisionMask.Layer(12);
        var body = PersonBody.Build(contacts: new() { RightHand = sensor });
        var hand = Assert.Single(body, piece => !piece.Colliders.IsEmpty);
        Assert.Equal(PersonSkeleton.RightHandArt, hand.Mount);
        var collider = Assert.Single(hand.Colliders);
        Assert.Equal("right-hand", collider.Name);
        Assert.Equal(sensor, collider.Collision);
        collider.Validate();
    }

    [Theory]
    [InlineData(.7f)]
    [InlineData(1f)]
    [InlineData(1.4f)]
    public void ContactsPreserveTheAnimatedMesh(float scale)
    {
        var rig = PersonSkeleton.Build(scale, scale, scale, scale);
        var face = PersonFace.Wear(PersonSkeleton.HeadArt, scale).Pieces;
        var visual = PersonBody.Build(scale, scale, scale).AddRange(face);
        var contacts = new PersonContacts
        {
            Torso = CollisionMask.Layer(0),
            Head = CollisionMask.Layer(1),
            LeftHand = CollisionMask.Layer(2),
            RightHand = CollisionMask.Layer(3),
            LeftFoot = CollisionMask.Layer(4),
            RightFoot = CollisionMask.Layer(5)
        };
        var interactive = PersonBody.Build(scale, scale, scale, contacts: contacts).AddRange(face);
        var masks = interactive.SelectMany(piece => piece.Colliders).ToDictionary(c => c.Name, c => c.Collision);
        Assert.Equal(contacts.Torso, masks["body"]);
        Assert.Equal(contacts.Head, masks["head"]);
        Assert.Equal(contacts.LeftHand, masks["left-hand"]);
        Assert.Equal(contacts.RightHand, masks["right-hand"]);
        Assert.Equal(contacts.LeftFoot, masks["left-foot"]);
        Assert.Equal(contacts.RightFoot, masks["right-foot"]);

        var pose = CharacterPose.Rest(rig);
        var expected = new LayeredMesh();
        var actual = new LayeredMesh();
        Assert.Contains(HumanoidClips.ReadyIdle, HumanoidClips.All);
        foreach (var clip in HumanoidClips.All)
        {
            for (var frame = 0; frame <= 8; frame++)
            {
                pose.Resample(clip, frame * clip.Duration / 8);
                expected.Clear();
                actual.Clear();
                AttachmentPainter.Paint(expected, pose.Posed, visual);
                AttachmentPainter.Paint(actual, pose.Posed, interactive);
                Assert.True(expected.Count > 0, clip.Name);
                Assert.True(expected.Vertices.SequenceEqual(actual.Vertices), $"{clip.Name} frame {frame}");
            }
        }
    }
}
