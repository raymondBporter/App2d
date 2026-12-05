using App2d.Cast.Clips;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Simulation.Enemies;
using App2d.Simulation.Player;
using App2d.Views.Hero;

namespace App2d.Tests.Characters;

/// <summary>The game's cast and the character code it runs on: posing, drawing, colliders, the animator and joined skeletons.</summary>
public sealed class CharacterTests
{
    private static IEnumerable<Combatant> Cast() => Roster.Enemies.Select(e => e.Character).Prepend(Roster.Hero);

    [Fact]
    public void EveryCharacterPosesAndPaintsThroughEveryClipItPlays()
    {
        foreach (var character in Cast())
        {
            var clips = character.Roles.Values.Concat(character.Actions.Select(a => a.Clip)).Concat(character.Actions.Select(a => a.Recovery).OfType<Core.Animation.SkeletonClip2D>()).Distinct();
            foreach (var clip in clips)
            {
                for (var step = 0; step <= 4; step++)
                {
                    var pose = CharacterPose.Sample(character.Skeleton, clip, clip.Duration * step / 4);
                    Assert.All(pose.World.ToArray(), joint => Assert.True(float.IsFinite(joint.Translation.X) && float.IsFinite(joint.Translation.Y) && float.IsFinite(joint.Rotation), $"{character.Name}, {clip.Name}"));
                    var mesh = new LayeredMesh();
                    AttachmentPainter.Paint(mesh, pose.Posed, character.Drawn(pose));
                    Assert.True(mesh.Count > 0, $"{character.Name}, {clip.Name} drew nothing.");
                }
            }
            Assert.True(character.Height > .3f, $"{character.Name} has no height.");
        }
    }

    [Fact]
    public void TheHeroStartsInPlateAndEachPieceCanReturnToInventory()
    {
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        var idle = moves[HeroMoves.Idle];
        var pose = CharacterPose.Sample(moves.Skeleton, idle, .5).SetAttachmentState(PersonFace.Slot, "relaxed");
        pose.Clock = .5;
        var iconPose = CharacterPose.Rest(Wardrobe.IconSkeleton);
        var dressed = new List<Attachment>();
        wardrobe.Dress(dressed, pose, idle, .5f, HeroWeapon.None);
        var mesh = new LayeredMesh();

        foreach (var slot in Enum.GetValues<WardrobeSlot>())
        {
            var item = Assert.IsType<WardrobeItem>(wardrobe.Equipped(slot));
            Assert.All(item.Worn, piece => Assert.Contains(piece, dressed));

            mesh.Clear();
            AttachmentPainter.Paint(mesh, iconPose.Posed, item.Icon);
            Assert.True(mesh.Count > 0, $"{item.Name} has no icon geometry.");
            mesh.Clear();
            AttachmentPainter.Paint(mesh, pose.Posed, item.Worn);
            Assert.True(mesh.Count > 0, $"{item.Name} has no worn geometry.");

            Assert.True(wardrobe.Unequip(slot));
            var bareSlot = new List<Attachment>();
            wardrobe.Dress(bareSlot, pose, idle, .5f, HeroWeapon.None);
            Assert.All(item.Worn, piece => Assert.DoesNotContain(piece, bareSlot));
            if (slot == WardrobeSlot.Head)
            {
                var head = moves.Hero.Worn.Where(item => item.Mount == PersonSkeleton.HeadArt).SelectMany(item => item.Pieces);
                Assert.All(head, piece =>
                {
                    Assert.DoesNotContain(piece, dressed);
                    Assert.Contains(piece, bareSlot);
                });
            }

            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i] == item);
            Assert.True(wardrobe.Equip(cell, slot));
            Assert.Same(item, wardrobe.Equipped(slot));
            Assert.Null(wardrobe.Inventory[cell]);
        }

        var steelGreaves = wardrobe.Equipped(WardrobeSlot.Shins);
        var copperCell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == "copper-greaves");
        Assert.True(wardrobe.Equip(copperCell, WardrobeSlot.Shins));
        Assert.Equal("copper-greaves", wardrobe.Equipped(WardrobeSlot.Shins)?.Id);
        Assert.Same(steelGreaves, wardrobe.Inventory[copperCell]);
    }

    [Fact]
    public void WeaponSlotsSwapAndFillWithoutDuplicatingAnItem()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        Assert.Equal(WeaponLoadout.Starting, wardrobe.Weapons);
        Assert.True(wardrobe.SwapEquipped(WardrobeSlot.LeftWeapon, WardrobeSlot.RightWeapon));
        Assert.Equal(new(HeroWeapon.Bow, HeroWeapon.Sword), wardrobe.Weapons);
        Assert.True(wardrobe.Unequip(WardrobeSlot.RightWeapon));
        var spear = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), cell => wardrobe.Inventory[cell]?.Id == "spear");
        Assert.True(wardrobe.Equip(spear));
        Assert.Equal(new(HeroWeapon.Bow, HeroWeapon.Spear), wardrobe.Weapons);
        Assert.False(wardrobe.SwapEquipped(WardrobeSlot.RightWeapon, WardrobeSlot.Head));
        var carried = wardrobe.Inventory.Concat(Enum.GetValues<WardrobeSlot>().Select(wardrobe.Equipped)).OfType<WardrobeItem>();
        Assert.Equal(wardrobe.Items.OrderBy(i => i.Id), carried.OrderBy(i => i.Id));
    }

    [Fact]
    public void CollidersTurnRoundWithTheCharacter()
    {
        foreach (var character in Cast())
        {
            var pose = CharacterPose.Sample(character.Skeleton, character.Clip(CharacterAnimator.Idle)!, .2);
            var position = new Vector2f(4, 1);
            foreach (var collider in character.Colliders)
            {
                var (right, left) = (collider.Place(pose.At(position, 1), 10), collider.Place(pose.At(position, -1), 10));
                // Facing the other way, a collider is the same distance from the feet on the other side, and flipped.
                Assert.Equal(right.Translation.X - position.X * 10, -(left.Translation.X - position.X * 10), 3);
                Assert.Equal(right.Translation.Y, left.Translation.Y, 3);
                Assert.NotEqual(right.IsMirrored, left.IsMirrored);
            }
        }
    }

    [Fact]
    public void AnAttackReportsEachCueOnceAndOpensItsHitBetweenItsMarkers()
    {
        var character = Roster.ClubCaveman.Character;
        var animator = new CharacterAnimator(character);
        Assert.True(animator.TryStart(CharacterAnimator.Attack));
        Assert.False(animator.TryStart("no-such-action"));
        var attack = animator.Action!;
        var hit = attack.Hits.Single();
        var events = new List<CharacterEvent>();
        var cues = new List<string>();
        var open = 0;
        while (!animator.ActionComplete)
        {
            events.Clear();
            animator.Step(1 / 120f, Vector2f.Zero, 1, CharacterAnimator.Idle, 0, false, events);
            cues.AddRange(events.Where(e => e.IsCue).Select(e => e.Name));
            if (animator.ActiveHits().Any())
            {
                open++;
                Assert.True(animator.ActionTime >= hit.Start && animator.PreviousActionTime < hit.Finish);
            }
        }
        Assert.Equal(attack.Cues.OrderBy(c => c.Seconds).Select(c => c.Name), cues);
        Assert.InRange(open, (int)((hit.Finish - hit.Start) * 120) - 1, (int)((hit.Finish - hit.Start) * 120) + 2);
        animator.EndAction();
        Assert.Null(animator.Action);
    }

    [Fact]
    public void APlantedFootStaysWhereItLandedWhileTheBodyMoves()
    {
        var skeleton = PersonSkeleton.Skeleton;
        var walk = PersonClips.PersonWalk;
        var contact = walk.Contacts[0];
        var time = (contact.Start + contact.Finish) / 2;
        var foot = skeleton.Limbs[contact.Limb].End;
        var planted = new PlantedLimbs();
        var first = planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, Vector2f.Zero, 1);
        var moved = planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, new(.08f, 0), 1);
        var free = CharacterPose.Sample(skeleton, walk, time, true).At(new(.08f, 0), 1);

        Vector2f Foot(CharacterPose pose) => pose.Place(pose.World[foot].Translation);
        Assert.True(Vector2f.Distance(Foot(first), Foot(moved)) < 1e-3f, $"The planted foot moved from {Foot(first)} to {Foot(moved)}.");
        Assert.True(Vector2f.Distance(Foot(first), Foot(free)) > .05f);
        planted.Clear();
        Assert.True(Vector2f.Distance(Foot(planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, new(.08f, 0), 1)), Foot(free)) < 1e-4f);
    }

    [Fact]
    public void TheCentaurIsTheQuadrupedWithoutItsHeadAndThePersonFromTheWaistUp()
    {
        var graft = Centaur.Graft;
        Assert.Equal(SkeletonGraftGone, graft.HostJoints[QuadrupedSkeleton.Head]);
        Assert.Equal(SkeletonGraftGone, graft.GuestJoints[PersonSkeleton.LeftFoot]);
        Assert.Equal(graft.HostJoints[QuadrupedSkeleton.Body], Centaur.Skeleton.Joints[graft.GuestJoints[PersonSkeleton.Hips]].Parent);
        // Four legs under it and two arms on top; the person's legs went with its hips.
        Assert.Equal(6, Centaur.Skeleton.Limbs.Length);
        Assert.DoesNotContain(Centaur.Body, piece => piece.Name is "left-leg" or "right-foot");
        Assert.Contains(Centaur.Body, piece => piece.Name == "left-arm");

        var local = new Core.Mathematics.Transforms.RigidTransform2D[Centaur.Skeleton.Count];
        Centaur.Pose(Centaur.Horse(QuadrupedClips.QuadrupedWalk), .3f, Centaur.Person(EnemyClips.HammerSlam), .9f, local);
        var slam = local[graft.GuestJoints[PersonSkeleton.Chest]];
        Centaur.Pose(Centaur.Horse(QuadrupedClips.QuadrupedWalk), .3f, Centaur.Person(PersonClips.PersonIdle), 0, local);
        // The rider's clip owns the chest; the horse's does not.
        Assert.NotEqual(slam, local[graft.GuestJoints[PersonSkeleton.Chest]]);
    }

    private const int SkeletonGraftGone = App2d.Core.Kinematics.SkeletonGraft2D.Gone;

    [Fact]
    public void MountedShapesMirrorAndScaleTheirGeometryAndPaintTogether()
    {
        var circle = Circle2D.Builder.Create(2, new(3, 4));
        var piece = new MountedShape("mark", 0, circle, new())
        {
            Patches = [new("#ffffff", [new(3, 4), new(4, 4), new(3, 5)])]
        };
        var mirrored = Assert.IsType<MountedShape>(piece.Mirrored());
        var scaled = Assert.IsType<MountedShape>(mirrored.Renumbered([], [7], 2));
        Assert.Equal(7, scaled.Mount);
        Assert.Equal(Circle2D.Builder.Create(4, new(-6, 8)), Assert.IsType<Circle2D>(scaled.Shape));
        Assert.Equal([new(-6, 8), new(-8, 8), new(-6, 10)], scaled.Patches.Single().Corners.ToArray());
        Assert.Same(piece.Shape, Assert.IsType<MountedShape>(piece.Renumbered([], [7])).Shape);
    }

    [Fact]
    public void FlippingAPieceTwiceGivesItBack()
    {
        var pose = CharacterPose.Rest(PersonSkeleton.Skeleton);
        const int mount = PersonSkeleton.LeftShinArt;
        System.Collections.Immutable.ImmutableArray<Attachment>[] things =
        [
            PersonWardrobe.Boot(mount), PersonWardrobe.Sandal(mount), PersonWardrobe.GloveSteel(mount), PersonWardrobe.CopperGreaves(mount), PersonWardrobe.Sword(mount),
            PersonWardrobe.Bow(mount), PersonWardrobe.Sheath(mount), PersonWardrobe.CavemanBeard(mount, PersonWardrobe.HairRusset, large: true),
            PersonWardrobe.WildHair(mount, PersonWardrobe.HairBrown), PersonWardrobe.HideWrap(mount, PersonWardrobe.HideOchre, wide: true),
        ];
        foreach (var pieces in things)
        {
            LayeredMesh once = new(), twice = new(), plain = new();
            AttachmentPainter.Paint(plain, pose.Posed, pieces);
            AttachmentPainter.Paint(once, pose.Posed, [.. pieces.Select(p => p.Mirrored())]);
            AttachmentPainter.Paint(twice, pose.Posed, [.. pieces.Select(p => p.Mirrored().Mirrored())]);
            Assert.Equal(plain.Count, once.Count);
            // Flipped, it reaches as far to the other side of its mount; flipped back, it covers what it did.
            Assert.True((plain.Min - twice.Min).Length() < 1e-4f && (plain.Max - twice.Max).Length() < 1e-4f);
        }
    }

    [Fact]
    public void TheFaceReusesItsBaseGeometryAndHidesFromBehindLikeOtherWornItems()
    {
        foreach (var character in Cast().Where(c => c.HasAttachmentState(PersonFace.Slot, "relaxed")))
        {
            var face = character.Worn.Single(item => item.Name == PersonFace.Slot);
            var animation = face.Animation!;
            foreach (var (state, look) in animation.States)
            {
                Assert.True(look.Pieces == animation.Sample(state, 1.25));
                Assert.True(look.Pieces == animation.Sample(state, 2.5));
            }
            Assert.Equal(3, animation.Sample("relaxed", 1).Length);
            Assert.Single(animation.Sample("relaxed", 3.62));
            Assert.Equal(3, animation.Sample("happy", 3.62).Length);
            Assert.False(animation.HasState("no-such-state"));

            var back = new Core.Animation.SkeletonClip2D("back", 1) { Markers = [new(ClipMarkers.BackView, 0)] };
            var pose = CharacterPose.Sample(character.Skeleton, back, 0);
            Assert.All(face.Pieces, piece => Assert.DoesNotContain(piece, character.Drawn(pose)));
        }
    }

    [Fact]
    public void AOneShotMouthWincePlaysOverBlinkingEyesAndReleasesToTheBaseState()
    {
        var hero = Roster.Hero;
        var player = new AttachmentAnimator(hero);
        var rest = CharacterPose.Rest(hero.Skeleton);
        CharacterPose At(double clock)
        {
            rest.Clock = clock;
            return rest;
        }
        var animation = hero.Worn.Single(item => item.Name == PersonFace.Slot).Animation!;
        var relaxedMouth = Assert.Single(animation.States["relaxed"].Pieces, piece => piece.Name == "face/mouth");
        var strainedMouth = Assert.Single(animation.States["strained"].Pieces, piece => piece.Name == "face/mouth");
        player.Sample(At(3.54));
        Assert.True(player.PlayAnimation("mouth-wince", PersonFace.Slot, blendSeconds: 0));

        var closed = player.Sample(At(3.62));
        Assert.Same(strainedMouth, Assert.Single(hero.Drawn(closed), piece => piece.Name.StartsWith("face/", StringComparison.Ordinal)));
        var opened = player.Sample(At(3.71));
        Assert.Contains(hero.Drawn(opened), piece => piece.Name == "face/left-pupil");
        Assert.Contains(strainedMouth, hero.Drawn(opened));
        var finished = player.Sample(At(3.75));
        Assert.Contains(relaxedMouth, hero.Drawn(finished));
    }

    [Fact]
    public void AnObjectFileRoundTripsAndABodyOfSeveralShapesCollidesAsOne()
    {
        var dumbbell = ObjectAsset2D.Load(Path.Combine(TestAssetPath.StaticRoot, "levels", "objects", "dumbbell.json"));
        Assert.Equal(3, dumbbell.Shapes.Count);
        Assert.IsType<Core.Geometry.Shapes.CompositeShape2D>(dumbbell.CollisionShape());
        Assert.Equal(dumbbell.ToJson(), ObjectAsset2D.FromJson(dumbbell.ToJson()).ToJson());
        Assert.Equal(3, new ObjectShader2D(dumbbell).Paints.Length);
        Assert.Throws<InvalidDataException>(() => (dumbbell with { Shapes = [] }).Validate());
    }
}
