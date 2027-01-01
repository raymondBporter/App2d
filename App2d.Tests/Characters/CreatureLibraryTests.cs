using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Library.Actors.Elementals;
using App2d.Core.Library.Actors.Flyers;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Actors.Spiders;
using App2d.Core.Library.Actors.Toads;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using System.Collections.Immutable;

namespace App2d.Tests.Characters;

public sealed class CreatureLibraryTests
{
    private static readonly PartContact Sensor = new(CollisionMask.Layer(12), "sensor");

    [Fact]
    public void AnimalsCanPlayTheirClipsWithoutColliders()
    {
        CheckArt(QuadrupedSkeleton.Skeleton, QuadrupedBodies.Horse(), QuadrupedClips.All);
        CheckArt(QuadrupedSkeleton.Bull, QuadrupedBodies.Bull(), QuadrupedClips.All);
        CheckArt(QuadrupedSkeleton.Bear, QuadrupedBodies.Bear(), QuadrupedClips.All);
        CheckArt(QuadrupedSkeleton.Alligator, QuadrupedBodies.Alligator(), [QuadrupedClips.Idle, QuadrupedClips.Walk, QuadrupedClips.Chomp]);
        CheckArt(QuadrupedSkeleton.Wolf, QuadrupedBodies.Wolf(), [.. QuadrupedClips.All, QuadrupedClips.Snap, QuadrupedClips.LeapingBite]);
        CheckArt(HawkSkeleton.Skeleton, HawkBody.Build(), FlyerClips.All);
        CheckArt(DragonSkeleton.Skeleton, DragonBody.Fire(), DragonClips.All);
        CheckArt(DragonSkeleton.Skeleton, DragonBody.Ice(), DragonClips.All);
        CheckArt(DragonSkeleton.Skeleton, DragonBody.Bone(), DragonClips.All);
        CheckArt(DragonSkeleton.Skeleton, DragonBody.Drake(), DragonClips.All);
        CheckArt(ToadSkeleton.Skeleton, ToadBody.Build(), [ToadClips.Idle, ToadClips.Hop, ToadClips.Hit, ToadClips.Death]);
        CheckArt(SpiderSkeleton.Skeleton, SpiderBody.Build(), SpiderClips.All);
    }

    [Fact]
    public void GraftsCanPlayTheirClipsWithoutColliders()
    {
        CheckArt(Minotaur.Skeleton, Minotaur.BuildBody(), [Minotaur.HornCharge]);
        CheckArt(Centaur.Skeleton, Centaur.BuildBody(), [Centaur.Idle, Centaur.Hit, Centaur.Death]);
        CheckArt(Wings.OnCentaur.Skeleton, Wings.OnCentaur.Art, [Wings.OnCentaur.Beating(Centaur.Idle)]);
        CheckArt(Wings.OnPerson.Skeleton, Wings.OnPerson.Art, [Wings.OnPerson.Beating(HumanoidClips.Idle)]);
    }

    [Fact]
    public void UndeadAndElementalsCanPlayTheirClipsWithoutColliders()
    {
        CheckArt(PersonSkeleton.Skeleton, UndeadBody.Build(), [HumanoidClips.Walk]);
        CheckArt(PersonSkeleton.Skeleton, ZombieBody.BuildDiseased(), [ZombieClips.Idle, ZombieClips.Walk, ZombieClips.Swipe]);
        CheckArt(PersonSkeleton.Skeleton, MutantBody.Build(), [HumanoidClips.Idle, HumanoidClips.HeavyWalk, HumanoidClips.RightPunch, HumanoidClips.LeftPunch]);
        CheckArt(PersonSkeleton.Build(1, .94f, 1, .82f), LichBody.Build(), [LichClips.Idle, LichClips.Walk, LichClips.Cast]);
        CheckArt(PersonSkeleton.Skeleton, ElementalBodies.Earth(), [HumanoidClips.HeavyWalk]);
        CheckArt(PersonSkeleton.Skeleton, ElementalBodies.Fire(), [HumanoidClips.EnergyBlast]);
        CheckArt(PersonSkeleton.Skeleton, ElementalBodies.Water(), [HumanoidClips.EnergyBlast]);
        CheckArt(AirElemental.Skeleton, AirElemental.BuildBody(),
            [AirElemental.Swirl, AirElemental.GatherStorm, AirElemental.Dissipate]);
    }

    private static void CheckArt(Skeleton2D rig, ImmutableArray<Attachment> body, ImmutableArray<SkeletonClip2D> clips)
    {
        Assert.All(body, piece => Assert.Empty(piece.Colliders));
        var mesh = new LayeredMesh();
        foreach (var clip in clips)
        {
            var pose = CharacterPose.Sample(rig, clip, clip.Duration / 2);
            mesh.Clear();
            AttachmentPainter.Paint(mesh, pose.Posed, body);
            Assert.True(mesh.Count > 0, clip.Name);
        }
    }

    [Fact]
    public void OnlySelectedPartsJoinTheSensorGroup()
    {
        CheckSensors(QuadrupedBodies.Horse(new() { Head = Sensor }), "head");
        CheckSensors(QuadrupedBodies.Wolf(new() { Jaw = Sensor }), "jaw");
        CheckSensors(QuadrupedBodies.Bear(new() { FrontFeet = Sensor }), "far-front-paw", "near-front-paw");
        CheckSensors(HawkBody.Build(new() { Beak = Sensor }), "beak", "lower-beak");
        CheckSensors(DragonBody.Fire(new() { Bite = Sensor }), "jaw");
        CheckSensors(DragonBody.Ice(new() { Claws = Sensor }), "far-front-claws", "near-front-claws");
        CheckSensors(DragonBody.Bone(new() { Bite = Sensor }), "jaw");
        CheckSensors(DragonBody.Drake(new() { Bite = Sensor }), "jaw");
        CheckSensors(ToadBody.Build(new() { Throat = Sensor }), "throat");
        CheckSensors(SpiderBody.Build(new() { Bite = Sensor }), "far-fang", "near-fang");
        CheckSensors(QuadrupedBodies.Bull(new() { Horns = Sensor }), "far-horn", "near-horn");
        var minotaur = Minotaur.BuildBody(horns: Sensor);
        CheckSensors(minotaur, "far-horn", "near-horn");
        Assert.All(minotaur.Where(p => !p.Colliders.IsEmpty), p => Assert.Equal(Minotaur.BullHeadMount, p.Mount));
    }

    private static void CheckSensors(ImmutableArray<Attachment> body, params string[] names)
    {
        var sensors = body.SelectMany(piece => piece.Colliders).ToArray();
        Assert.Equal(names, sensors.Select(c => c.Name));
        Assert.All(sensors, c =>
        {
            c.Validate();
            Assert.Equal(Sensor.Mask, c.Collision);
            Assert.Equal(Sensor.Group, c.Group);
        });
    }

    [Fact]
    public void CentaurKeepsTheRidersHandAndDropsTheRidersFootAndHorseHead()
    {
        var body = Centaur.BuildBody(new() { Head = Sensor }, new() { LeftHand = Sensor.Mask, LeftFoot = Sensor.Mask });
        var hand = Assert.Single(body, piece => !piece.Colliders.IsEmpty);
        Assert.Equal(Centaur.Graft.Guest[PersonSkeleton.LeftHandArt], hand.Mount);
        Assert.Equal(Sensor.Mask, Assert.Single(hand.Colliders).Collision);
    }

    [Fact]
    public void AlternateBodiesRespectIndividualHandMasks()
    {
        var contacts = new PersonContacts { LeftHand = Sensor.Mask };
        CheckHand(UndeadBody.Build(contacts));
        CheckHand(ElementalBodies.Earth(contacts));
        CheckHand(ElementalBodies.Fire(contacts));
        CheckHand(ElementalBodies.Water(contacts));

        static void CheckHand(ImmutableArray<Attachment> body)
        {
            var hand = Assert.Single(body, piece => !piece.Colliders.IsEmpty);
            Assert.Equal(PersonSkeleton.LeftHandArt, hand.Mount);
            Assert.Equal(Sensor.Mask, Assert.Single(hand.Colliders).Collision);
        }
    }
}
