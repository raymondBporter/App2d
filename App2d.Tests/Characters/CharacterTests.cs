using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Equipment.Weapons;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Combat;
using App2d.Simulation.Equipment;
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
            var clips = character.Roles.Values
                .Concat(character.Actions.Select(a => a.Clip))
                .Concat(character.Actions.Select(a => a.Recovery).OfType<Core.Animation.SkeletonClip2D>())
                .Distinct();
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
    public void TheHeroStartsWithOnlyWeaponsEquippedAndOneRowPerArmorSet()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        Assert.Equal(WeaponLoadout.Starting, wardrobe.Equipment.Weapons);
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
            if (slot is not (EquipmentSlot.LeftWeapon or EquipmentSlot.RightWeapon)) Assert.Null(wardrobe.Equipped(slot));

        EquipmentSlot[] slots = [EquipmentSlot.Head, EquipmentSlot.Neck, EquipmentSlot.Body, EquipmentSlot.Arms, EquipmentSlot.Gloves, EquipmentSlot.Legs];
        Assert.Equal(EquipmentState.Columns, slots.Length);
        string[] sets = ["Leather", "Studded leather", "Ringmail", "Chainmail", "Platemail", "Bone"];
        for (var row = 0; row < sets.Length; row++)
        {
            for (var col = 0; col < slots.Length; col++)
            {
                var entry = wardrobe.Inventory[row * EquipmentState.Columns + col];
                if (sets[row] == "Ringmail" && slots[col] == EquipmentSlot.Head)
                {
                    Assert.Null(entry);
                    continue;
                }
                var item = Assert.IsType<WardrobeItem>(entry);
                Assert.Equal(slots[col], item.Slot);
                Assert.StartsWith(sets[row] + " ", item.Name);
            }
        }
        Assert.DoesNotContain(wardrobe.Items, item => item.Slot == EquipmentSlot.Head && item.Id.StartsWith("ringmail", StringComparison.Ordinal));
        string[] headgear = ["leather-cap", "studded-leather-cap", "chainmail-coif", "plate-helmet", "bone-helmet",
            "bascinet", "norse-helmet", "helmet", "close-helmet"];
        Assert.Equal(headgear, wardrobe.Items.Where(item => item.Headgear is not null).Select(item => item.Id));
        Assert.DoesNotContain(wardrobe.Items, item => item.Id is "boot" or "sandal" or "copper-greaves" or "glove-leather" or "glove-steel");
        Assert.Equal(wardrobe.Items.Count, wardrobe.Items.Select(item => item.Id).Distinct().Count());
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.LeftWeapon));
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.RightWeapon));
        Assert.Equal(wardrobe.Items.OrderBy(item => item.Id), wardrobe.Inventory.OfType<WardrobeItem>().OrderBy(item => item.Id));
    }

    [Theory]
    [InlineData("leather")]
    [InlineData("studded-leather")]
    [InlineData("ringmail")]
    [InlineData("chainmail")]
    [InlineData("plate")]
    [InlineData("bone")]
    public void EachArmorPieceDressesAllItsJointsAndCanReturnToInventory(string set)
    {
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        TestArmor.EquipSet(wardrobe, set);
        void CheckMounts(EquipmentSlot slot, params MountId[] expected)
        {
            var item = Assert.IsType<WardrobeItem>(wardrobe.Equipped(slot));
            Assert.Equal(expected.Order(), item.Worn.Select(piece => piece.Mount).Order());
        }
        if (set != "ringmail") CheckMounts(EquipmentSlot.Head, PersonSkeleton.HeadArt);
        CheckMounts(EquipmentSlot.Neck, PersonSkeleton.NeckArt);
        CheckMounts(EquipmentSlot.Body, PersonSkeleton.BodyArt);
        CheckMounts(EquipmentSlot.Arms, PersonSkeleton.LeftShoulderArt, PersonSkeleton.RightShoulderArt,
            PersonSkeleton.LeftUpperArmArt, PersonSkeleton.RightUpperArmArt, PersonSkeleton.LeftForearmArt, PersonSkeleton.RightForearmArt);
        CheckMounts(EquipmentSlot.Gloves, PersonSkeleton.LeftHandArt, PersonSkeleton.RightHandArt);
        MountId[] feet = set == "plate" ? [PersonSkeleton.LeftFootArt, PersonSkeleton.RightFootArt] : [];
        CheckMounts(EquipmentSlot.Legs, [PersonSkeleton.HipsArt, PersonSkeleton.LeftThighArt, PersonSkeleton.RightThighArt,
            PersonSkeleton.LeftShinArt, PersonSkeleton.RightShinArt, .. feet]);

        var idle = moves[HeroMoves.Idle];
        var pose = CharacterPose.Sample(moves.Skeleton, idle, .5).SetAttachmentState(PersonFace.Slot, "relaxed");
        pose.Clock = .5;
        var dressed = new List<Attachment>();
        wardrobe.Dress(dressed, pose, idle, .5f, WeaponId.None);
        var mesh = new LayeredMesh();

        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            if (slot is EquipmentSlot.Robe or EquipmentSlot.Cape || (set == "ringmail" && slot == EquipmentSlot.Head))
            {
                Assert.Null(wardrobe.Equipped(slot));
                continue;
            }
            var item = Assert.IsType<WardrobeItem>(wardrobe.Equipped(slot));
            var expectedAtIdle = item.Weapon is { } weapon && WeaponCatalog.Get(weapon.Kind).Rig.Presence == WeaponPresence.AlwaysInHand
                ? (slot == EquipmentSlot.LeftWeapon ? weapon.LeftHand : weapon.RightHandAtSide).Pieces
                : item.Worn;
            Assert.All(expectedAtIdle, piece => Assert.Contains(piece, dressed));

            mesh.Clear();
            item.Icon.Paint(mesh, Frame3D.Identity);
            Assert.True(mesh.Count > 0, $"{item.Name} has no icon geometry.");
            mesh.Clear();
            AttachmentPainter.Paint(mesh, pose.Posed, expectedAtIdle);
            Assert.True(mesh.Count > 0, $"{item.Name} has no worn geometry.");

            Assert.True(wardrobe.Equipment.Unequip(slot));
            var bareSlot = new List<Attachment>();
            wardrobe.Dress(bareSlot, pose, idle, .5f, WeaponId.None);
            Assert.All(expectedAtIdle, piece => Assert.DoesNotContain(piece, bareSlot));
            if (slot == EquipmentSlot.Head)
            {
                var head = moves.Hero.Worn.Where(w => w.Mount == PersonSkeleton.HeadArt).SelectMany(w => w.Pieces);
                Assert.All(head, piece =>
                {
                    if (piece.Name == PersonFace.Slot && set is "leather" or "studded-leather" or "chainmail") Assert.Contains(piece, dressed);
                    else Assert.DoesNotContain(piece, dressed);
                    Assert.Contains(piece, bareSlot);
                });
            }

            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i] == item);
            Assert.True(wardrobe.Equipment.Equip(cell, slot));
            Assert.Same(item, wardrobe.Equipped(slot));
            Assert.Null(wardrobe.Inventory[cell]);
        }

        var previous = wardrobe.Equipped(EquipmentSlot.Legs);
        var replacement = set == "plate" ? "leather-legs" : "plate-legs";
        var cellToSwap = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == replacement);
        Assert.False(wardrobe.Equipment.Equip(cellToSwap, EquipmentSlot.Arms));
        Assert.True(wardrobe.Equipment.Equip(cellToSwap, EquipmentSlot.Legs));
        Assert.Same(previous, wardrobe.Inventory[cellToSwap]);
        wardrobe.Dress(dressed, pose, idle, .5f, WeaponId.None);
        Assert.All(previous!.Worn, piece => Assert.DoesNotContain(piece, dressed));
        Assert.All(wardrobe.Equipped(EquipmentSlot.Legs)!.Worn, piece => Assert.Contains(piece, dressed));
        Assert.Equal(set != "plate", dressed.Any(piece => piece.Name == "plate-boot"));
    }

    [Fact]
    public void APatternedShirtUsesTheTorsoOutlineWithoutAddingAnotherHitbox()
    {
        var person = Roster.ClubCaveman.Character;
        var pose = CharacterPose.Rest(person.Skeleton);
        var bare = person.Drawn(pose, worn => worn.Name != "shirt");
        var body = Assert.Single(bare, piece => piece.Name == "body");
        var hide = Assert.Single(person.Drawn(pose), piece => piece.Name == "shirt");
        Assert.DoesNotContain(hide, bare);
        Assert.Single(body.Colliders);
        Assert.Empty(hide.Colliders);
        Assert.Equal(body.Visual.Bounds, hide.Visual.Bounds);

        var shirt = PersonWardrobe.Shirt("#ffdc38", effects: [new EllipticalSpotsEffect("#ff8600", 7, 6, new(.035f, .05f))]);
        var mesh = new LayeredMesh();
        shirt.Visual.Paint(mesh, Frame3D.Identity);
        var colors = mesh.Vertices.ToArray().Select(v => v.Color).ToArray();
        Assert.Contains(ColorExtensions.FromHexRgb("#ffdc38"), colors);
        Assert.Contains(ColorExtensions.FromHexRgb("#ff8600"), colors);
    }

    [Fact]
    public void ClothesStayOnTheCorrectSideOfPlateThroughTheClimbTurn()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        TestArmor.EquipSet(wardrobe, "plate");
        foreach (var id in new[] { "wizard-hat", "wizard-robe", "cape" })
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == id);
            Assert.True(wardrobe.Equipment.Equip(cell));
        }

        var drawn = new List<Attachment>();
        var mesh = new LayeredMesh();
        foreach (var role in new[] { HeroMoves.Idle, HeroMoves.Run, HeroMoves.ClimbOn, HeroMoves.Climb, HeroMoves.ClimbOff })
        {
            var clip = wardrobe.Moves[role];
            for (var i = 0; i <= 10; i++)
            {
                var t = clip.Duration * i / 10;
                var pose = CharacterPose.Sample(wardrobe.Moves.Skeleton, clip, t);
                wardrobe.Dress(drawn, pose, clip, t, WeaponId.None);
                float Layer(Attachment piece)
                {
                    mesh.Clear();
                    piece.Paint(mesh, pose.Posed, t);
                    return mesh.Vertices[0].Layer;
                }
                float Depth(string name) => Layer(Assert.Single(drawn, piece => piece.Name == name));

                Assert.True(Depth("body") > Depth("shirt"));
                Assert.True(Depth("shirt") > Depth("plate-cuirass"));
                Assert.True(Depth("plate-cuirass") > Depth("robe-bodice"));
                var skirt = Depth("robe-skirt");
                foreach (var piece in drawn.Where(p => p.Name is "plate-fauld" or "plate-cuisse" or "plate-greave" or "plate-boot"))
                    Assert.True(skirt < Layer(piece), $"{piece.Name} through skirt in {role} at {t}");
                Assert.Equal(pose.SeenFromBehind, Depth("cape-cloth") < skirt);
                Assert.Equal(!pose.SeenFromBehind, drawn.Any(p => p.Name == "cape-fastener"));
            }
        }
    }

    [Fact]
    public void WizardClothingLayersOverPlateAndTheCapeRespondsToAirflow()
    {
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        TestArmor.EquipSet(wardrobe, "plate");
        var helmet = wardrobe.Equipped(EquipmentSlot.Head);
        var plate = wardrobe.Equipped(EquipmentSlot.Body);
        var idle = moves[HeroMoves.Idle];
        var pose = CharacterPose.Sample(moves.Skeleton, idle, .5).SetAttachmentState(PersonFace.Slot, PersonFace.Default);
        var mesh = new LayeredMesh();
        var drawn = new List<Attachment>();

        foreach (var id in new[] { "wizard-hat", "wizard-robe", "cape" })
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == id);
            var item = Assert.IsType<WardrobeItem>(wardrobe.Inventory[cell]);
            Assert.False(wardrobe.Equipment.Equip(cell, EquipmentSlot.Body));
            Assert.True(wardrobe.Equipment.Equip(cell));
            Assert.Same(item, wardrobe.Equipped(item.Slot));
            mesh.Clear();
            item.Icon.Paint(mesh, Frame3D.Identity);
            Assert.True(mesh.Max.Z - mesh.Min.Z > .05f, $"{item.Name} icon needs real depth.");
        }
        Assert.Contains(helmet, wardrobe.Inventory);
        Assert.Same(plate, wardrobe.Equipped(EquipmentSlot.Body));

        wardrobe.Dress(drawn, pose, idle, .5f, WeaponId.None);
        Assert.All(helmet!.Worn, piece => Assert.DoesNotContain(piece, drawn));
        Assert.All(plate!.Worn, piece => Assert.Contains(piece, drawn));
        Assert.Contains(drawn, piece => piece.Name == "hat-brim");
        Assert.Contains(drawn, piece => piece.Name == "robe-skirt" && piece.HasVertexEffects);
        Assert.Contains(drawn, piece => piece.Mount == PersonSkeleton.HeadArt && piece.Name == PersonFace.Slot);

        mesh.Clear();
        Assert.Single(drawn, piece => piece.Name == "cape-cloth").Paint(mesh, pose.Posed, .5f);
        var idleHem = mesh.Min;
        wardrobe.Dress(drawn, pose, idle, .5f, WeaponId.None, new(1, 0));
        mesh.Clear();
        Assert.Single(drawn, piece => piece.Name == "cape-cloth").Paint(mesh, pose.Posed, .5f);
        Assert.True(mesh.Min.X < idleHem.X - .3f && mesh.Min.Y > idleHem.Y + .3f);

        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.Robe));
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.Cape));
        var helmetCell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i] == helmet);
        Assert.True(wardrobe.Equipment.Equip(helmetCell));
        wardrobe.Dress(drawn, pose, idle, .5f, WeaponId.None);
        Assert.DoesNotContain(drawn, piece => piece.Name is "cape-cloth" or "robe-skirt" or "hat-brim");
        Assert.Same(helmet, wardrobe.Equipped(EquipmentSlot.Head));
        Assert.Same(plate, wardrobe.Equipped(EquipmentSlot.Body));
    }

    [Fact]
    public void WeaponSlotsSwapAndFillWithoutDuplicatingAnItem()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        Assert.Equal(WeaponLoadout.Starting, wardrobe.Equipment.Weapons);
        Assert.True(wardrobe.Equipment.SwapEquipped(EquipmentSlot.LeftWeapon, EquipmentSlot.RightWeapon));
        Assert.Equal(new(WeaponId.RoundShield, WeaponId.Sword), wardrobe.Equipment.Weapons);
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.RightWeapon));
        var spear = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), cell => wardrobe.Inventory[cell]?.Id == "spear");
        Assert.True(wardrobe.Equipment.Equip(spear));
        Assert.Equal(new(WeaponId.RoundShield, WeaponId.Spear), wardrobe.Equipment.Weapons);
        Assert.False(wardrobe.Equipment.SwapEquipped(EquipmentSlot.RightWeapon, EquipmentSlot.Head));
        var carried = wardrobe.Inventory.Concat(Enum.GetValues<EquipmentSlot>().Select(wardrobe.Equipped)).OfType<WardrobeItem>();
        Assert.Equal(wardrobe.Items.OrderBy(i => i.Id), carried.OrderBy(i => i.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DrawingTheBowKeepsTheShieldInTheOtherHand(bool shieldOnLeft)
    {
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        if (shieldOnLeft) Assert.True(wardrobe.Equipment.SwapEquipped(EquipmentSlot.LeftWeapon, EquipmentSlot.RightWeapon));
        var shieldSlot = shieldOnLeft ? EquipmentSlot.LeftWeapon : EquipmentSlot.RightWeapon;
        var bowSlot = shieldOnLeft ? EquipmentSlot.RightWeapon : EquipmentSlot.LeftWeapon;
        var sword = wardrobe.Equipped(bowSlot);
        var shieldItem = Assert.IsType<WardrobeItem>(wardrobe.Equipped(shieldSlot));
        var bowCell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == "bow");

        Assert.True(wardrobe.Equipment.Equip(bowCell, bowSlot));
        Assert.Same(sword, wardrobe.Inventory[bowCell]);
        Assert.Same(shieldItem, wardrobe.Equipped(shieldSlot));
        var shield = Assert.IsType<WeaponArt>(wardrobe.Equipped(shieldSlot)?.Weapon);
        var clip = moves[HeroMoves.BowDraw];
        var drawn = new List<Attachment>();
        var mesh = new LayeredMesh();
        var restBowCount = 0;
        {
            var shot = moves[HeroMoves.BowShot];
            var restPose = CharacterPose.Sample(moves.Skeleton, shot, 0);
            wardrobe.Dress(drawn, restPose, shot, 0, WeaponId.Bow);
            var bowRest = Assert.Single(drawn, piece => piece.Name == "bow");
            bowRest.Paint(mesh, restPose.Posed);
            restBowCount = mesh.Count;
        }
        for (var stage = 0; stage <= 8; stage++)
        {
            var time = clip.Duration * stage / 8;
            var pose = CharacterPose.Sample(moves.Skeleton, clip, time);
            wardrobe.Dress(drawn, pose, clip, time, WeaponId.Bow);
            var bow = Assert.Single(drawn, piece => piece.Name == "bow");
            Assert.Equal(shieldOnLeft ? PersonSkeleton.BowHand : PersonSkeleton.LeftWeaponHand, bow.Mount);
            var (drawAmount, nocked) = RangedWeaponStates.ParseBowState(pose.AttachmentState("bow"));
            Assert.True(nocked);
            Assert.Equal(stage / 8f, drawAmount, 5);
            mesh.Clear();
            bow.Paint(mesh, pose.Posed);
            Assert.True(mesh.Count > restBowCount);
            Assert.Single(drawn, piece => piece.Name == "props/quiver");
        }
        Assert.All((shieldOnLeft ? shield.LeftHand : shield.RightHandAtSide).Pieces, piece => Assert.Contains(piece, drawn));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRockBagIsWornWhileEquippedAndARockIsInTheHandOnlyFromTheBagToTheThrow(bool leftHand)
    {
        var slot = leftHand ? EquipmentSlot.LeftWeapon : EquipmentSlot.RightWeapon;
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == "rock-bag");
        var item = Assert.IsType<WardrobeItem>(wardrobe.Inventory[cell]);
        var art = Assert.IsType<WeaponArt>(item.Weapon);
        var bag = item.Worn;
        var rock = Assert.Single((slot == EquipmentSlot.LeftWeapon ? art.LeftHand : art.RightHand).Pieces);
        Assert.Equal(["props/rock-thrower-bag"], bag.Select(piece => piece.Name));
        Assert.Same(GameResources.Shared.Get<CharacterPart>("props/rock-thrower-bag").Visual, item.Icon);
        Assert.Equal("rock-bag", rock.Name);

        var idle = moves[HeroMoves.Idle];
        var toss = moves.Action(HeroCombat.Throw).Clip;
        var drawn = new List<Attachment>();
        wardrobe.Dress(drawn, CharacterPose.Sample(moves.Skeleton, idle, .5), idle, .5f, WeaponId.None);
        Assert.All(bag, piece => Assert.DoesNotContain(piece, drawn));

        Assert.True(wardrobe.Equipment.Equip(cell, slot));
        bool RockInHand(Core.Animation.SkeletonClip2D clip, float seconds, WeaponId gear)
        {
            var heroPose = CharacterPose.Sample(moves.Skeleton, clip, seconds);
            wardrobe.Dress(drawn, heroPose, clip, seconds, gear);
            Assert.All(bag, piece => Assert.Contains(piece, drawn));
            return drawn.Contains(rock) && heroPose.Shows(rock);
        }
        Assert.False(RockInHand(idle, .5f, WeaponId.None));
        var enemy = Roster.RockThrower.Character;
        var attack = enemy.Action(CharacterAnimator.Attack)!;
        Assert.Same(toss, attack.Clip);
        var grab = toss.Marker("grab")!.Value;
        var release = toss.Marker("release")!.Value;
        Assert.Equal(release, attack.Cue(CharacterAnimator.Launch)!.Seconds);
        foreach (var seconds in new[] { 0, MathF.BitDecrement(grab), grab, toss.Marker("aim")!.Value, MathF.BitDecrement(release), release })
        {
            var held = seconds >= grab && seconds < release;
            Assert.Equal(held, RockInHand(toss, seconds, WeaponId.RockBag));
            var pose = CharacterPose.Sample(enemy.Skeleton, attack.Clip, seconds);
            Assert.Equal(held, enemy.Drawn(pose).Any(piece => piece.Name == rock.Name && pose.Shows(piece)));
        }
        var idlePose = CharacterPose.Sample(enemy.Skeleton, enemy.Clip(CharacterAnimator.Idle)!, 0);
        Assert.DoesNotContain(enemy.Drawn(idlePose), piece => piece.Name == rock.Name && idlePose.Shows(piece));
    }

    [Theory]
    [InlineData("sword", "props/sheath", false)]
    [InlineData("bow", "props/quiver", false)]
    [InlineData("rock-bag", "props/rock-thrower-bag", true)]
    [InlineData("throwing-spears", "props/spear-quiver", true)]
    public void WhatAWeaponComesWithIsWornInHandAndPutAwayAndHidesTheWeaponOnlyWhenItSays(string weaponKey, string comesWith, bool hides)
    {
        var wardrobe = new Wardrobe(new HeroMoves(Roster.Hero));
        var item = Assert.Single(wardrobe.Items, entry => entry.Id == weaponKey);
        var art = Assert.IsType<WeaponArt>(item.Weapon);
        var weapon = WeaponCatalog.Get(weaponKey);
        var own = weapon.Art(0).Select(piece => piece.Name).ToHashSet();
        bool Carried(IEnumerable<Attachment> pieces) => pieces.Any(piece => piece.Name == comesWith);
        bool Weapon(IEnumerable<Attachment> pieces) => pieces.Any(piece => own.Contains(piece.Name) || piece.Name == weaponKey);

        Assert.True(Carried(art.Carrier));
        Assert.All([art.RightHand, art.LeftHand], held => Assert.True(Weapon(held.Pieces)));
        Assert.All([item.Worn, art.StowedFromBehind], put => Assert.Equal((true, !hides), (Carried(put), Weapon(put))));
        var expectedIcon = hides ? weapon.Carrier!.Value.Part.Visual : weapon.Icon;
        Assert.Same(expectedIcon, item.Icon);
        var worn = weapon.Carrier!.Value;
        Assert.Contains(worn.Part.Bind(worn.Mount ?? PersonSkeleton.Back), item.Worn);
    }

    [Fact]
    public void CollidersTurnRoundWithTheCharacter()
    {
        foreach (var character in Cast())
        {
            var pose = CharacterPose.Sample(character.Skeleton, character.Clip(CharacterAnimator.Idle)!, .2);
            var position = new Vector2f(4, 1);
            foreach (var collider in character.AllColliders)
            {
                var (right, left) = (collider.Place(pose.At(position, false), 10), collider.Place(pose.At(position, true), 10));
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
        var hits = new List<HitWindow>();
        var open = 0;
        while (!animator.ActionComplete)
        {
            events.Clear();
            animator.Step(1 / 120f, Vector2f.Zero, 1, CharacterAnimator.Idle, 0, false, events);
            cues.AddRange(events.Where(e => e.IsCue).Select(e => e.Name));
            animator.ActiveHits(hits);
            if (hits.Count > 0)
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
        var walk = HumanoidClips.Walk;
        var contact = walk.Contacts[0];
        var time = (contact.Start + contact.Finish) / 2;
        var foot = (int)skeleton.Limbs[(int)contact.Limb].End;
        var planted = new PlantedLimbs();
        Assert.False(planted.IsPlanted(contact.Limb));
        var first = planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, Vector2f.Zero, false);
        Assert.True(planted.IsPlanted(contact.Limb));
        var moved = planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, new(.08f, 0), false);
        var free = CharacterPose.Sample(skeleton, walk, time, true).At(new(.08f, 0), false);

        Vector2f Foot(CharacterPose pose) => pose.Place(pose.World[foot].Translation);
        Assert.True(Vector2f.Distance(Foot(first), Foot(moved)) < 1e-3f, $"The planted foot moved from {Foot(first)} to {Foot(moved)}.");
        Assert.True(Vector2f.Distance(Foot(first), Foot(free)) > .05f);
        planted.Clear();
        Assert.False(planted.IsPlanted(contact.Limb));
        Assert.True(Vector2f.Distance(Foot(planted.Sample(CharacterPose.Rest(skeleton), walk, time, true, new(.08f, 0), false)), Foot(free)) < 1e-4f);
    }

    [Fact]
    public void TheCentaurIsTheQuadrupedWithoutItsHeadAndThePersonFromTheWaistUp()
    {
        var graft = Centaur.Graft;
        Assert.Equal(JointId.None, graft.Host[QuadrupedSkeleton.Head]);
        Assert.Equal(JointId.None, graft.Guest[PersonSkeleton.LeftFoot]);
        Assert.Equal(graft.Host[QuadrupedSkeleton.Body], Centaur.Skeleton.Joints[(int)graft.Guest[PersonSkeleton.Hips]].Parent);
        Assert.Equal(6, Centaur.Skeleton.Limbs.Length);
        var body = Centaur.BuildBody();
        Assert.DoesNotContain(body, piece => piece.Name is "left-leg" or "right-foot");
        Assert.Contains(body, piece => piece.Name == "left-arm");

        var horse = Centaur.Horse(QuadrupedClips.Walk);
        var pose = CharacterPose.Sample(Centaur.Skeleton, horse, .3f,
            overlays: [new(Centaur.Person(HumanoidClips.OverheadSwing), .9f, Centaur.Rider)]);
        var chest = (int)graft.Guest[PersonSkeleton.Chest];
        var slam = pose.Local[chest];
        pose.Resample(horse, .3f, overlays: [new(Centaur.Person(HumanoidClips.Idle), 0, Centaur.Rider)]);
        Assert.NotEqual(slam, pose.Local[chest]);
    }

    [Fact]
    public void MountedPlacementMovesSharedGeometryMarkingsAndTraceTogether()
    {
        var outline = Triangle2D.Create(new(0, 0), new(4, 0), new(0, 4));
        var marking = Triangle2D.Create(new(1, 1), new(2, 1), new(1, 2));
        var artwork = RenderGraphic.Shape(
            outline,
            new() { Fill = "#0000ff" },
            effects: [new ClippedMarkingsEffect([new("#ff0000", marking)])],
            name: "patch");
        var part = new CharacterPart("shirt", artwork);
        var bound = part.Bind(0);
        var flipped = part.Bind(0, localTransform: Similarity2D.FlipX);
        var rotated = flipped.Transformed(Similarity2D.FromRotation(MathF.PI / 2).Translated(new(3, 4)));
        var placed = Assert.IsType<Attachment>(rotated.Renumbered(new([], [], [(MountId)1]), 2));
        Assert.Equal((MountId)1, placed.Mount);
        Assert.Equal(Similarity2D.Identity, bound.LocalTransform);
        Assert.Same(artwork, placed.Visual);

        var skeleton = new Skeleton2D(new Joint2D("body", Skeleton2D.NoParent, default))
        {
            Mounts = [Mount2D.On("origin", 0), Mount2D.On("shoulder", 0, new(new(12, -8), MathF.PI / 2))]
        };
        var pose = CharacterPose.Rest(skeleton);
        var mesh = new LayeredMesh();
        placed.Paint(mesh, pose.Posed);
        var vertices = mesh.Vertices.ToArray();
        static Vector2f Expected(Vector2f p) => new(4 + 2 * p.X, -2 - 2 * p.Y);
        List<Vector2f> traced = [];
        placed.TraceRest(skeleton, pose.World, traced);
        foreach (var point in new[] { outline.A, outline.B, outline.C })
        {
            Assert.Contains(traced, p => Vector2f.Distance(p, Expected(point)) < .00001f);
            Assert.Contains(vertices, v => v.Color == Color4b.Blue && Vector2f.Distance(v.Position.XY, Expected(point)) < .00001f);
        }
        foreach (var point in new[] { marking.A, marking.B, marking.C })
            Assert.Contains(vertices, v => v.Color == Color4b.Red && Vector2f.Distance(v.Position.XY, Expected(point)) < .00001f);
    }

    [Fact]
    public void AGraftScalesAMountedGroupOnce()
    {
        var near = RenderGraphic.Shape(Triangle2D.Create(new(0, 0), new(1, 0), new(0, 1)), new() { Fill = "#0000ff" });
        var far = RenderGraphic.Shape(Triangle2D.Create(new(2, 0), new(3, 0), new(2, 1)), new() { Fill = "#ff0000" });
        var pair = RenderGraphic.Group(near, far);
        var placed = Assert.IsType<Attachment>(Attachment.Graphic("pair", 0, pair).Renumbered(new([], [], [(MountId)1]), 2));
        Assert.Equal(2, placed.LocalTransform.Scale);
        Assert.Equal((MountId)1, placed.Mount);
        Assert.Same(pair, placed.Visual);
    }

    [Fact]
    public void LimbsAndSkinsTakeTheAttachmentTransform()
    {
        var skeleton = new Skeleton2D(new Joint2D("hip", Skeleton2D.NoParent, default), new Joint2D("knee", (JointId)0, new(new(0, -2))))
        {
            Mounts = [Mount2D.On("hip", 0), Mount2D.On("knee", (JointId)1)]
        };
        var pose = CharacterPose.Rest(skeleton);
        var shift = Similarity2D.FromTranslation(new(5, 0));

        var limb = Attachment.Limb("leg", [0, (JointId)1], new() { Fill = "#0000ff", StrokeWidth = .2f }).Transformed(shift);
        List<Vector2f> traced = [];
        limb.TraceRest(skeleton, pose.World, traced);
        Assert.Equal([new Vector2f(5, 0), new Vector2f(5, -2)], traced);
        var mesh = new LayeredMesh();
        limb.Paint(mesh, pose.Posed);
        Assert.All(mesh.Vertices.ToArray(), v => Assert.InRange(v.Position.X, 4.8f, 5.2f));

        var outline = SimplePolygon2D.Create([new(0, 0), new(1, 0), new(0, 1)]);
        var skin = Attachment.Skin("web", outline, [new(0, new(0, 0)), new(0, new(1, 0)), new((MountId)1, new(0, 1))], new() { Fill = "#ff0000" }).Transformed(shift);
        mesh = new LayeredMesh();
        skin.Paint(mesh, pose.Posed);
        var corners = mesh.Vertices.ToArray().Select(v => v.Position.XY).ToArray();
        Assert.Contains(new Vector2f(5, 0), corners);
        Assert.Contains(new Vector2f(6, 0), corners);
        Assert.Contains(new Vector2f(5, -1), corners);
    }

    [Fact]
    public void AGraphicThatHasMeasuredItselfStillEqualsOneThatHasNot()
    {
        var shape = Triangle2D.Create(new(0, 0), new(1, 0), new(0, 1));
        var material = new RenderMaterial2D { Fill = "#0000ff" };
        var measured = RenderGraphic.Shape(shape, material, thickness: .5f);
        var fresh = RenderGraphic.Shape(shape, material, thickness: .5f);
        Assert.Equal(1, measured.Bounds.Max.X);
        Assert.Equal(fresh, measured);
        Assert.Equal(fresh.GetHashCode(), measured.GetHashCode());
    }

    [Fact]
    public void ExtrudedBindingsReuseTheSolidAndScaleItsDepthBeforeTheMountTilts()
    {
        var shape = Triangle2D.Create(new(0, 0), new(3, 0), new(1, 2));
        var material = new RenderMaterial2D { Fill = "#ffffff" };
        var artwork = RenderGraphic.Extrude(shape, material, .5f, name: "plate");
        var part = new CharacterPart("armor", artwork);
        var plain = part.Bind(0);
        var placed = plain.Transformed(Similarity2D.FlipX)
            .Transformed(Similarity2D.FromScale(3).Translated(new(1, 2)));
        var shapeGraphic = Assert.IsType<RenderGraphic.ShapeGraphic>(artwork);
        var solid = Assert.IsType<IndexedMesh3D>(shapeGraphic.ExtrudedSolid);
        Assert.Same(artwork, plain.Visual);
        Assert.Same(artwork, placed.Visual);

        var skeleton = new Skeleton2D(new Joint2D("arm", Skeleton2D.NoParent, new(new(3, 4)))) { Mounts = [Mount2D.On("armor", 0)] };
        var posed = new PosedSkeleton2D(skeleton, CharacterPose.Rest(skeleton).World,
            mountRotations: [Frame3D.Rotation(new(MathF.PI / 2, 0, 0))]);
        var mesh = new LayeredMesh();
        placed.Paint(mesh, posed);
        var vertices = mesh.Vertices.ToArray();
        foreach (var point in solid.Vertices)
        {
            var expected = new Vector3f(4 - 3 * point.X, 4 - 3 * point.Z, 2 + 3 * point.Y);
            Assert.Contains(vertices, v => Vector3f.Distance(v.Position, expected) < .00001f);
        }

        Vector2f[] bakedOutline = [new(1, 2), new(-8, 2), new(-2, 8)];
        var baked = Attachment.Solid("plate", 0, MeshGenerators3D.Extrude(bakedOutline, 1.5f), material);
        var reference = new LayeredMesh();
        baked.Paint(reference, posed);
        Assert.Equal(reference.Count, vertices.Length);
        foreach (var vertex in reference.Vertices)
            Assert.Contains(vertices, v => v.Color == vertex.Color && Vector3f.Distance(v.Position, vertex.Position) < .00001f);
    }

    [Fact]
    public void FlippingAPieceTwiceGivesItBack()
    {
        var pose = CharacterPose.Rest(PersonSkeleton.Skeleton);
        const MountId mount = PersonSkeleton.LeftShinArt;
        Attachment[] things =
        [
            PersonWardrobe.Boot(mount), PersonWardrobe.Sandal(mount), ArmorSet.Platemail.Bind("gauntlet", mount), ArmorSet.Platemail.Bind("greave", mount), GameResources.Shared.Get<CharacterPart>("weapons/sword").Bind(mount),
            WeaponParts.Bow(mount), GameResources.Shared.Get<CharacterPart>("props/sheath").Bind(mount), GameResources.Shared.Get<CharacterPart>("shields/round-shield").Bind(mount), PersonHair.Beard(mount, PersonHair.Russet, large: true),
            PersonHair.Wild(mount, PersonHair.Brown), PersonWardrobe.HideWrap(mount, PersonWardrobe.HideOchre, wide: true),
        ];
        foreach (var piece in things)
        {
            LayeredMesh twice = new(), plain = new();
            piece.Paint(plain, pose.Posed);
            piece.Transformed(Similarity2D.FlipX).Transformed(Similarity2D.FlipX).Paint(twice, pose.Posed);
            Assert.Equal(plain.Vertices.ToArray(), twice.Vertices.ToArray());
        }
    }

    [Fact]
    public void StatefulGraphicsSwitchAndHideWithoutMutatingAttachments()
    {
        var open = RenderGraphic.Shape(Ellipse2D.Create(Vector2f.One), new() { Fill = "#ffffff" }, name: "open");
        var closed = RenderGraphic.Path([new(-1, 0), new(1, 0)], new() { Fill = "#ffffff", StrokeWidth = .1f }, name: "closed");
        var graphic = RenderGraphic.Dynamic(
            open.Bounds,
            (into, placement, layer, in context) =>
                (context.State == "closed" ? closed : open).Paint(into, placement, layer, in context),
            hasState: static state => state is "open" or "closed");
        var character = new Character
        {
            Name = "test",
            Skeleton = PersonSkeleton.Skeleton,
            Roles = Roster.Hero.Roles,
            Worn = [new Worn("face", PersonSkeleton.HeadArt, Attachment.Graphic("face", PersonSkeleton.HeadArt, graphic, stateSlot: "face"))]
        };
        var pose = CharacterPose.Rest(character.Skeleton);
        var mesh = new LayeredMesh();

        AttachmentPainter.Paint(mesh, pose.Posed, character.Drawn(pose));
        var openCount = mesh.Count;
        Assert.True(openCount > 0);

        pose.SetAttachmentState("face", "closed");
        mesh.Clear();
        AttachmentPainter.Paint(mesh, pose.Posed, character.Drawn(pose));
        Assert.NotEqual(openCount, mesh.Count);
        Assert.True(mesh.Count > 0);

        pose.SetHidden("face");
        mesh.Clear();
        AttachmentPainter.Paint(mesh, pose.Posed, character.Drawn(pose));
        Assert.Equal(0, mesh.Count);
        Assert.False(pose.Shows(Assert.Single(character.Drawn(pose))));

        pose.SetHidden("face", false);
        AttachmentPainter.Paint(mesh, pose.Posed, character.Drawn(pose));
        Assert.Equal(openCount, mesh.Count);
    }

    [Fact]
    public void TheFaceBlinksProcedurallyAndHidesFromBehindLikeOtherWornItems()
    {
        var mesh = new LayeredMesh();
        foreach (var character in Cast().Where(c => c.HasAttachmentState(PersonFace.Slot, "relaxed")))
        {
            var face = character.Worn.Single(item => item.Name == PersonFace.Slot);
            Assert.False(character.HasAttachmentState(PersonFace.Slot, "no-such-state"));
            Assert.True(character.HasAttachmentState(PersonFace.Slot, "angry"));

            var openPose = CharacterPose.Rest(character.Skeleton).SetAttachmentState(PersonFace.Slot, "relaxed");
            openPose.Clock = 1.0;
            mesh.Clear();
            AttachmentPainter.Paint(mesh, openPose.Posed, face.Pieces);
            var openVerts = mesh.Count;

            var blinkPose = CharacterPose.Rest(character.Skeleton).SetAttachmentState(PersonFace.Slot, "relaxed");
            blinkPose.Clock = 3.62;
            mesh.Clear();
            AttachmentPainter.Paint(mesh, blinkPose.Posed, face.Pieces);
            Assert.True(mesh.Count < openVerts);

            var back = new Core.Animation.SkeletonClip2D("back", 1) { Markers = [new(ClipMarkers.BackView, 0)] };
            var pose = CharacterPose.Sample(character.Skeleton, back, 0);
            Assert.All(face.Pieces, piece => Assert.DoesNotContain(piece, character.Drawn(pose)));
        }
    }

    [Fact]
    public void AnObjectFileRoundTripsAndABodyOfSeveralShapesCollidesAsOne()
    {
        var dumbbell = ObjectAsset2D.Load(Path.Combine(TestAssetPath.StaticRoot, "levels", "objects", "dumbbell.json"));
        Assert.Equal(3, dumbbell.Shapes.Count);
        Assert.IsType<CompositeShape2D>(dumbbell.CollisionShape());
        Assert.Equal(dumbbell.ToJson(), ObjectAsset2D.FromJson(dumbbell.ToJson()).ToJson());
        Assert.Equal(3, new ObjectShader2D(dumbbell).Paints.Length);
        Assert.Throws<InvalidDataException>(() => (dumbbell with { Shapes = [] }).Validate());
    }

    [Fact]
    public void AMaskedActionFadesOutBeforeItsClipEndsEvenWhenTheFadesOverlap()
    {
        var action = new CharacterAction("reach", new("reach", 3))
        {
            Mask = new([], [], []),
            BlendIn = 2,
            BlendOut = 2
        };

        Assert.Equal(0f, action.Weight(0));
        Assert.Equal(.25f, action.Weight(.5));
        Assert.Equal(.75f, action.Weight(1.5));
        Assert.Equal(.25f, action.Weight(2.5));
        Assert.Equal(0f, action.Weight(3));
    }

    [Fact]
    public void OnlyMaskedActionsUseFadesAndAZeroBlendOutKeepsTheLastSample()
    {
        var action = new CharacterAction("reach", new("reach", 3)) { BlendIn = 1, BlendOut = 1 };
        Assert.Equal(1f, action.Weight(0));
        Assert.Equal(1f, action.Weight(3));

        var masked = action with { Mask = new([], [], []), BlendOut = 0 };
        Assert.Equal(.5f, masked.Weight(.5));
        Assert.Equal(1f, masked.Weight(3));
    }

    [Fact]
    public void AMaskedOverlayDrivesAttachmentStatesAndCentaurArcherDrawsItsBow()
    {
        var archer = Roster.CentaurArcher.Character;
        var animator = new CharacterAnimator(archer);
        Assert.True(animator.TryStart(CharacterAnimator.Attack));
        var events = new List<CharacterEvent>();
        var states = new HashSet<string?>();
        while (!animator.ActionComplete)
        {
            events.Clear();
            animator.Step(1 / 60f, Vector2f.Zero, 1, CharacterAnimator.Idle, 0, false, events);
            states.Add(animator.Pose.AttachmentState("bow"));
        }
        Assert.Equal(9, states.Count(state => state is not (null or "rest")));
        Assert.Contains("nocked", states);
        Assert.Contains("half", states);
        Assert.Contains("full", states);
        Assert.Contains("rest", states);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArchersShareTheHerosDrawUntilReleaseAndKeepTheirOwnMountAndScale(bool centaur)
    {
        var archer = centaur ? Roster.CentaurArcher.Character : Roster.CinderArcher.Character;
        var attack = archer.Action(CharacterAnimator.Attack)!;
        var release = attack.Cue(CharacterAnimator.Launch)!.Seconds;
        var hero = Roster.Hero;
        var draw = hero.Clip(HeroMoves.BowDraw)!;
        Assert.Equal(draw.Duration, release);
        var mount = centaur ? Centaur.Graft.Guest[PersonSkeleton.BowHand] : PersonSkeleton.BowHand;
        var scale = centaur ? Centaur.RiderScale : 1;
        for (var i = 0; i < 9; i++)
        {
            var time = (i + .5f) * release / 9;
            var charging = CharacterPose.Sample(hero.Skeleton, draw, time);
            var firing = CharacterPose.Sample(archer.Skeleton, attack.Clip, time);
            Assert.Equal(charging.AttachmentState("bow"), firing.AttachmentState("bow"));
            var bow = Assert.Single(archer.Drawn(firing), p => p.Name == "bow");
            Assert.Equal(mount, bow.Mount);
            var bowGraphic = bow.Visual;
            if (scale != 1)
            {
                Assert.Equal(scale, Assert.IsType<RenderGraphic.TransformedGraphic>(bowGraphic).Transform.Scale, 5);
            }
            var (drawAmount, nocked) = RangedWeaponStates.ParseBowState(firing.AttachmentState("bow"));
            Assert.True(nocked);
            Assert.Equal(i / 8f, drawAmount, 5);
        }
        var held = CharacterPose.Sample(hero.Skeleton, draw, release);
        var shot = CharacterPose.Sample(archer.Skeleton, attack.Clip, release);
        Assert.True(RangedWeaponStates.ParseBowState(held.AttachmentState("bow")).Nocked);
        Assert.False(RangedWeaponStates.ParseBowState(shot.AttachmentState("bow")).Nocked);
    }

    [Fact]
    public void CentaurHitKeepsAllFourHoovesPlantedWhileFlinching()
    {
        var centaur = Roster.Centaur.Character;
        var hit = centaur.Clip(CharacterAnimator.Hit)!;
        Assert.Equal(4, hit.Contacts.Length);
        var planted = new PlantedLimbs();
        var start = planted.Sample(CharacterPose.Rest(centaur.Skeleton), hit, 0, false, Vector2f.Zero, false).World.ToArray();
        var moved = planted.Sample(CharacterPose.Rest(centaur.Skeleton), hit, .05, false, new(.06f, 0), false);
        int[] hooves =
        [
            (int)Centaur.Graft.Host[QuadrupedSkeleton.FarHindFoot],
            (int)Centaur.Graft.Host[QuadrupedSkeleton.FarFrontFoot],
            (int)Centaur.Graft.Host[QuadrupedSkeleton.NearHindFoot],
            (int)Centaur.Graft.Host[QuadrupedSkeleton.NearFrontFoot],
        ];
        foreach (var hoof in hooves)
        {
            Assert.True(Vector2f.Distance(start[hoof].Translation, moved.Place(moved.World[hoof].Translation)) < 1e-3f);
        }
        Assert.Equal("hurt", moved.AttachmentState(PersonFace.Slot));
    }

    [Fact]
    public void PersonBodyScalesLimbStrokeWidthAndHandsWithBuildWidth()
    {
        static float ArmStroke(System.Collections.Immutable.ImmutableArray<Attachment> body) =>
            ((PosedGraphic.LimbPathGraphic)body.First(p => p.Name == "left-arm").Posed!).Material.StrokeWidth!.Value;
        static float HandWidth(System.Collections.Immutable.ImmutableArray<Attachment> body) =>
            ((Ellipse2D)body.First(p => p.Name == "left-hand").Colliders[0].Shape).Radii.X;

        var lean = new PersonBuild(Width: .8f).Body();
        var standard = PersonBuild.Standard.Body();
        var broad = new PersonBuild(Width: 1.45f).Body();
        Assert.True(ArmStroke(lean) < ArmStroke(standard) && ArmStroke(standard) < ArmStroke(broad));
        Assert.True(HandWidth(lean) < HandWidth(standard) && HandWidth(standard) < HandWidth(broad));
    }

    [Fact]
    public void HeroAndHumanoidEnemiesKeepTheirCombatContacts()
    {
        foreach (var body in new[] { Roster.Hero.Body, PersonBuild.Brute.Body() })
        {
            var contacts = body.SelectMany(piece => piece.Colliders).ToDictionary(c => c.Name, c => c.Collision);
            Assert.Equal(6, contacts.Count);
            Assert.Equal(Layers.AttackRole, contacts["left-hand"]);
            Assert.Equal(Layers.AttackRole, contacts["right-hand"]);
            Assert.Equal(Layers.HurtRole, contacts["head"]);
            Assert.Equal(Layers.HurtRole, contacts["body"]);
            Assert.Equal(Layers.HurtRole, contacts["left-foot"]);
            Assert.Equal(Layers.HurtRole, contacts["right-foot"]);
        }
    }

    [Fact]
    public void AngleTracksWrapAcrossTheHalfTurnBoundary()
    {
        var track = Core.Animation.Track.Angle(new(0f, 3f), new(1f, -3f));
        var mid = Angles.WrapSigned(track.Sample(.5f));
        Assert.Equal(MathF.PI, MathF.Abs(mid), 3);
    }

    [Fact]
    public void FlatWardrobePiecesStayIn2DAndOrderByLayerAlone()
    {
        var pose = CharacterPose.Rest(PersonSkeleton.Skeleton);
        const MountId mount = PersonSkeleton.BodyArt;
        var shortHair = PersonHair.Short(mount);
        Attachment[] flatItems =
        [
            PersonWardrobe.Boot(mount), PersonWardrobe.Sandal(mount),
            PersonHair.Beard(mount, PersonHair.Brown, large: true),
            PersonHair.Wild(mount, PersonHair.Brown, large: true),
            PersonWardrobe.HideWrap(mount, PersonWardrobe.HideOchre, wide: true),
            .. shortHair.Pieces, .. shortHair.Behind,
            GameResources.Shared.Get<CharacterPart>("props/rock-thrower-bag").Bind(mount),
            GameResources.Shared.Get<CharacterPart>("weapons/throwing-rock").Bind(mount),
        ];
        var mesh = new LayeredMesh();
        foreach (var item in flatItems)
        {
            mesh.Clear();
            item.Paint(mesh, pose.Posed);
            Assert.Equal(0, mesh.Min.Z);
            Assert.Equal(0, mesh.Max.Z);
        }

        var shield = GameResources.Shared.Get<CharacterPart>("shields/round-shield").Bind(PersonSkeleton.LeftGrip);
        mesh.Clear();
        shield.Paint(mesh, pose.Posed);
        Assert.True(mesh.Min.Z < -0.2f);
        Assert.True(mesh.Max.Z > 0.03f);
    }

    [Fact]
    public void ConvexSimplePolygonsBecomeConvexCollidersWhileConcaveOnesDecomposeIntoTriangles()
    {
        var torso = PersonBuild.Standard.Body().Single(piece => piece.Name == "body");
        var torsoCollider = Assert.Single(torso.Colliders);
        var convexTorso = Assert.IsType<ConvexPolygon2D>(torsoCollider.Shape);
        // Scaling onto a centaur rider stays a single convex polygon rather than 34 triangles.
        Assert.IsType<ConvexPolygon2D>(convexTorso.Transform(Similarity2D.FromScale(Centaur.RiderScale)));

        var withCollinearMidpoint = SimplePolygon2D.Create([new(0, 0), new(2, 0), new(4, 0), new(4, 3), new(0, 3)]);
        var boxPoly = Assert.IsType<ConvexPolygon2D>(PartCollider.ToCollisionShape(withCollinearMidpoint));
        Assert.Equal(4, boxPoly.Vertices.Length);

        var concaveL = SimplePolygon2D.Create([new(0, 0), new(4, 0), new(4, 1), new(1, 1), new(1, 4), new(0, 4)]);
        var composite = Assert.IsType<CompositeShape2D>(PartCollider.ToCollisionShape(concaveL));
        Assert.True(composite.Parts.Length >= 2);
    }

    [Theory]
    [InlineData("crossbow", "props/crossbow-bolt", true)]
    [InlineData("crossbow", "props/crossbow-bolt", false)]
    [InlineData("heavy-crossbow", "props/heavy-crossbow-bolt", true)]
    [InlineData("heavy-crossbow", "props/heavy-crossbow-bolt", false)]
    public void CrossbowsAreInInventoryHaveQuiverAndAnimateCockLoadFireAndWallShot(string weaponId, string boltKey, bool rightHand)
    {
        var moves = new HeroMoves(Roster.Hero);
        var wardrobe = new Wardrobe(moves);
        var slot = rightHand ? EquipmentSlot.RightWeapon : EquipmentSlot.LeftWeapon;
        var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == weaponId);
        var item = Assert.IsType<WardrobeItem>(wardrobe.Inventory[cell]);
        var weapon = new WeaponId(weaponId);
        var def = WeaponCatalog.Get(weapon);
        Assert.Equal(boltKey, GameResources.Shared.Get<ProjectileArt>(def.Projectile!.Id.Name).Part.Name);

        var iconMesh = new LayeredMesh();
        item.Icon.Paint(iconMesh, Frame3D.Identity);
        Assert.True(iconMesh.Count > 0, $"{weaponId} has no icon geometry.");

        Assert.True(wardrobe.Equipment.Equip(cell, slot));
        var idle = moves[HeroMoves.Idle];
        var drawn = new List<Attachment>();
        wardrobe.Dress(drawn, CharacterPose.Sample(moves.Skeleton, idle, 0.2), idle, 0.2f, WeaponId.None);
        Assert.Contains(drawn, piece => piece.Name == "props/bolt-quiver");
        var stowed = Assert.Single(drawn, piece => piece.Name == $"weapons/{weaponId}");
        var stowedMesh = new LayeredMesh();
        stowed.Paint(stowedMesh, CharacterPose.Sample(moves.Skeleton, idle, 0.2).Posed);
        Assert.True(stowedMesh.Count > 0, $"{weaponId} has no stowed geometry.");

        var drawClip = moves[HeroMoves.CrossbowDraw];
        var expectedMount = rightHand ? PersonSkeleton.BowHand : PersonSkeleton.LeftWeaponHand;
        var mesh = new LayeredMesh();
        string[] expectedStages = ["rest", "1/4", "1/2", "3/4", "cocked", "loaded"];
        var seenStages = new HashSet<string>(StringComparer.Ordinal);
        int cockedVerts = 0, loadedVerts = 0;

        for (var i = 0; i <= 40; i++)
        {
            var t = drawClip.Duration * i / 40f;
            var pose = CharacterPose.Sample(moves.Skeleton, drawClip, t);
            var state = pose.AttachmentState("crossbow");
            Assert.NotNull(state);
            seenStages.Add(state);
            wardrobe.Dress(drawn, pose, drawClip, t, weapon);
            var held = Assert.Single(drawn, piece => piece.Name == weaponId);
            Assert.Equal(expectedMount, held.Mount);
            Assert.Single(drawn, piece => piece.Name == "props/bolt-quiver");
            mesh.Clear();
            held.Paint(mesh, pose.Posed);
            Assert.True(mesh.Count > 0);
            if (state == "cocked") cockedVerts = mesh.Count;
            if (state == "loaded") loadedVerts = mesh.Count;
        }
        Assert.All(expectedStages, s => Assert.Contains(s, seenStages));
        Assert.True(loadedVerts > cockedVerts, $"{weaponId} loaded state should draw a bolt on top of the rail.");

        var shotClip = moves[HeroMoves.CrossbowShot];
        var shotPose = CharacterPose.Sample(moves.Skeleton, shotClip, 0f);
        Assert.Equal("rest", shotPose.AttachmentState("crossbow"));
        Assert.False(RangedWeaponStates.ParseCrossbowState(shotPose.AttachmentState("crossbow")).Loaded);

        var wallClip = moves[HeroMoves.CrossbowWallShot];
        var wallStart = CharacterPose.Sample(moves.Skeleton, wallClip, 0f);
        var wallAfter = CharacterPose.Sample(moves.Skeleton, wallClip, 0.05f);
        Assert.True(RangedWeaponStates.ParseCrossbowState(wallStart.AttachmentState("crossbow")).Loaded);
        Assert.False(RangedWeaponStates.ParseCrossbowState(wallAfter.AttachmentState("crossbow")).Loaded);
    }

    [Theory]
    [InlineData("crossbow", 0.48f, 3, "props/crossbow-bolt")]
    [InlineData("heavy-crossbow", 0.85f, 5, "props/heavy-crossbow-bolt")]
    public void CrossbowsChargeAndFireTheirOwnBoltsThroughArsenal(string weaponId, float drawSeconds, int expectedDamage, string expectedBolt)
    {
        var weapon = new WeaponId(weaponId);
        var physics = new PhysicsWorld2D();
        var collision = new CollisionSystem2D();
        var body = physics.AddBody(AxisAlignedRectangle2D.FromSize(22f, 56f), Similarity2D.Identity, BodyMotionType2D.Dynamic);
        body.EntityId = new(1);
        var hero = new HeroCombat(Roster.Hero, new(22f, 56f));
        var spells = GameResources.Shared.Get<SpellTuning>("player-spells");
        var arsenal = new Arsenal(
            body, collision, CollisionMask.DefaultLayer, Faction.Player,
            _ => false, hero,
            (w, facing) => hero.RangedLaunchPoint(w, facing, wallGrip: false),
            new Health(10), spells);
        arsenal.EquipWeapons(new(WeaponId.Sword, weapon));

        var hold = new PlayerCommand(0f, 0f, false, false, false, false, RightWeaponHeld: true);
        arsenal.BeginFrame(0f);
        arsenal.SetBowInput(hold, canShoot: true);
        arsenal.UseWeapon(WeaponHand.Right, facing: 1f);
        Assert.True(arsenal.IsDrawingBow);
        Assert.Equal(weapon, arsenal.DrawingWeapon);

        const float dt = 1f / 60f;
        var elapsed = 0f;
        while (elapsed < drawSeconds - 0.05f)
        {
            arsenal.BeginFrame(dt);
            arsenal.SetBowInput(hold, canShoot: true);
            arsenal.UpdateAfterPhysics(dt, 1f);
            elapsed += dt;
            if (arsenal.IsDrawingBow) Assert.Equal(HeroMoves.CrossbowDraw, arsenal.Director.Moves.KeyFor(arsenal.Director.Frame().PropClip));
        }
        Assert.True(arsenal.IsDrawingBow, $"{weaponId} fired too early at {elapsed:0.000}s (expected {drawSeconds:0.000}s).");

        for (var i = 0; i < 10 && arsenal.IsDrawingBow; i++)
        {
            arsenal.BeginFrame(dt);
            arsenal.SetBowInput(hold, canShoot: true);
            arsenal.UpdateAfterPhysics(dt, 1f);
        }

        Assert.False(arsenal.IsDrawingBow);
        Assert.Equal(HeroMoves.CrossbowShot, arsenal.Director.Moves.KeyFor(arsenal.Director.Frame().PropClip));
        var shot = Assert.Single(arsenal.Shots);
        Assert.Equal(weapon, shot.Weapon);
        Assert.Equal(expectedDamage, shot.Attack.Damage);
        Assert.Equal(expectedBolt, GameResources.Shared.Get<ProjectileArt>(shot.ProjectileId.Name).Part.Name);
        Assert.True(shot.Pointed);
    }
}
