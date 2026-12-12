using App2d.Core;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Tiles;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class MeleeAttack2DTests
{
    [Fact]
    public void TheBowsLaunchPointMatchesTheReleasePoseForBothStancesAndFacings()
    {
        var colliderSize = new Vector2f(22, 56);
        var hero = Roster.Hero;
        var combat = new HeroCombat(hero, colliderSize);
        foreach (var facing in new[] { 1, -1 })
        {
            foreach (var wallGrip in new[] { false, true })
            {
                var action = hero.Action(wallGrip ? "wall-shot" : "shoot")!;
                var pose = CharacterPose.Sample(hero.Skeleton, action.Clip, action.Cue("launch")!.Seconds);
                var point = hero.LaunchPoint(pose.At(Vector2f.Zero, facing < 0)).Point;
                var expected = point * combat.WorldUnitsPerModelUnit - new Vector2f(0, colliderSize.Y / 2);
                Assert.Equal(expected, combat.BowLaunchPoint(facing, wallGrip));
            }
        }
    }

    [Fact]
    public void SwappedBowUsesItsOwnButtonAndLocksOutMeleeThroughRecovery()
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map,
            [new(1, ThingKind.PlayerSpawn, "Start", true, new(100, 28))])
        {
            Spells = GameResources.Shared.Get<SpellTuning>("player-spells")
        });
        world.Arsenal.EquipWeapons(new(WeaponId.Bow, WeaponId.Sword));
        var left = new PlayerCommand { LeftWeaponHeld = true };
        var right = new PlayerCommand { RightWeaponHeld = true };
        world.Step(left);
        Assert.True(world.Player.CaptureState().IsDrawingBow);
        world.Step(left with { RightWeaponHeld = true });
        Assert.False(world.Arsenal.IsMeleeAttackActive);
        var attack = Roster.CinderArcher.Character.Action("attack")!;
        var release = attack.Cue("launch")!.Seconds;
        Assert.Equal(release, world.Setup.Spells.ShotChargeSeconds);
        Assert.Equal(attack.Clip.Duration - release, world.Setup.Spells.ShotRecoverySeconds);
        var chargeTicks = (int)Math.Ceiling(release / World.TickSeconds);
        for (var i = 2; i < chargeTicks - 1; i++) world.Step(left);
        Assert.True(world.Player.CaptureState().IsDrawingBow);
        world.Step(left);
        Assert.Contains(world.Events, e => e is ArrowShot);
        world.Step(right);
        Assert.Equal(AttackKind.Shot, world.Player.CaptureState().Action.Kind);
        var recoveryTicks = (int)Math.Ceiling(world.Setup.Spells.ShotRecoverySeconds / World.TickSeconds);
        for (var i = 0; i < recoveryTicks; i++) world.Step(default);
        world.Step(right);
        Assert.Equal("attack", world.Player.CaptureState().Action.Swing);
        world.Step(left);
        Assert.False(world.Player.CaptureState().IsDrawingBow);
    }

    [Fact]
    public void RemovingChargingBowRequiresANewPressAndEmptyHandsShareTheSwing()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(),
            [new(1, ThingKind.PlayerSpawn, "Start", true, Vector2f.Zero)]));
        world.Arsenal.EquipWeapons(new(WeaponId.Sword, WeaponId.Bow));
        var right = new PlayerCommand { RightWeaponHeld = true };
        world.Step(right);
        Assert.True(world.Arsenal.IsDrawingBow);
        world.Arsenal.EquipWeapons(default);
        for (var i = 0; i < 40; i++)
        {
            world.Step(right);
            Assert.False(world.Arsenal.IsDrawingBow);
            Assert.False(world.Player.CaptureState().Action.IsActive);
            Assert.DoesNotContain(world.Events, e => e is ArrowShot);
        }
        Assert.Equal(world.Setup.Spells.StartingEnergy, world.Arsenal.CaptureSpellState().Energy);
        world.Step(default);
        world.Step(right);
        Assert.Equal(HeroCombat.RightPunch, world.Player.CaptureState().Action.Swing);
        world.Step(new PlayerCommand { LeftWeaponHeld = true });
        Assert.Equal(HeroCombat.RightPunch, world.Player.CaptureState().Action.Swing);
        var punch = Roster.Hero.Action(HeroCombat.RightPunch)!;
        var strikeTicks = (int)Math.Ceiling(punch.Hits[0].Start / World.TickSeconds);
        for (var i = 2; i < strikeTicks; i++) world.Step(default);
        Assert.Single(world.Arsenal.GetActiveAttackHitboxes());
        Assert.Empty(world.Arsenal.GetActiveSwordHitboxes());
        for (var i = 0; i < 30 && world.Player.CaptureState().Action.Swing != HeroCombat.LeftPunch; i++) world.Step(default);
        Assert.Equal(HeroCombat.LeftPunch, world.Player.CaptureState().Action.Swing);
        Assert.Equal(AttackKind.Punch, world.Player.CaptureState().Action.Kind);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void SpearReachesItsDrawnTipBeyondTheSwordOnEitherSide(int facing)
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        arsenal.UseWeapon(WeaponHand.Left, facing);
        var cut = Roster.Hero.Action("attack")!;
        arsenal.UpdateAfterPhysics(cut.Hits[0].Start, facing);
        var sword = Assert.Single(arsenal.GetActiveAttackHitboxes()).WorldBounds;

        arsenal.EquipWeapons(new(WeaponId.Spear, WeaponId.Bow));
        arsenal.UseWeapon(WeaponHand.Left, facing, downward: true);
        var thrust = Roster.Hero.Action(HeroCombat.SpearThrust)!;
        Assert.Equal(thrust.Name, arsenal.CaptureActionState().Swing);
        arsenal.UpdateAfterPhysics(thrust.Hits[0].Start - .01f, facing);
        Assert.Empty(arsenal.GetActiveAttackHitboxes());
        arsenal.UpdateAfterPhysics(.03f, facing);
        var spear = Assert.Single(arsenal.GetActiveAttackHitboxes()).WorldBounds;
        Assert.True(facing > 0 ? spear.Right > sword.Right : spear.Left < sword.Left);
        Assert.True(spear.Height < sword.Height);

        var pose = CharacterPose.Sample(Roster.Hero.Skeleton, thrust.Clip, thrust.Hits[0].Finish);
        var tip = pose.MountPoint(PersonSkeleton.RightGrip, PersonWardrobe.SpearTip);
        var scale = world.Setup.Traversal.PlayerColliderSize.Y / Roster.Hero.Height;
        Assert.Equal(world.Player.Position.X + facing * tip.X * scale, facing > 0 ? spear.Right : spear.Left, 3);
    }

    [Theory]
    [InlineData("sword", "falchion", "attack")]
    [InlineData("spear", "short-spear", HeroCombat.SpearThrust)]
    [InlineData("axe", "hammer", HeroCombat.Overhead)]
    public void TwoWeaponsSharingAClipKeepTheirOwnReachTimingAndBufferedHand(string leftKey, string rightKey, string action)
    {
        WeaponId left = leftKey, right = rightKey;
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        arsenal.EquipWeapons(new(left, right));
        arsenal.UseWeapon(WeaponHand.Left, 1);
        var first = arsenal.CaptureActionState();
        var hit = Roster.Hero.Action(action)!.Hits[0];
        arsenal.UpdateAfterPhysics(hit.Start / WeaponCatalog.Get(left).Speed, 1);
        var firstBounds = Assert.Single(arsenal.GetActiveAttackHitboxes()).WorldBounds;
        arsenal.UseWeapon(WeaponHand.Right, 1);
        Assert.Equal(left, arsenal.CaptureActionState().Weapon);
        arsenal.UpdateAfterPhysics(first.DurationSeconds - arsenal.CaptureActionState().ElapsedSeconds + .0001f, 1);
        var second = arsenal.CaptureActionState();
        Assert.Equal((left, action), (first.Weapon, first.Swing));
        Assert.Equal((right, action), (second.Weapon, second.Swing));
        Assert.NotEqual(first.DurationSeconds, second.DurationSeconds);
        arsenal.UpdateAfterPhysics(hit.Start / WeaponCatalog.Get(right).Speed, 1);
        var secondBounds = Assert.Single(arsenal.GetActiveAttackHitboxes()).WorldBounds;
        Assert.True(firstBounds.Right > secondBounds.Right);
    }

    [Theory]
    [InlineData("sword", 2)]
    [InlineData("falchion", 3)]
    [InlineData("spear", 2)]
    [InlineData("short-spear", 2)]
    [InlineData("axe", 3)]
    [InlineData("hammer", 5)]
    [InlineData("wooden-club", 3)]
    [InlineData("scavenged-shell", 2, 26)] // The shield bashes with the rim at the hand.
    public void EachMeleeWeaponDamagesAnEnemyOnce(string weaponKey, int damage, int targetX = 34)
    {
        WeaponId weapon = weaponKey;
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Start", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Target", true, new(targetX, 36)) { Enemy = Roster.ClubCaveman }
        ]));
        world.Arsenal.EquipWeapons(new(weapon, WeaponId.None));
        world.Step(new() { LeftWeaponHeld = true });
        var enemy = Assert.Single(world.Level.Enemies.All);
        var ticks = (int)Math.Ceiling(world.Arsenal.CaptureActionState().DurationSeconds / World.TickSeconds);
        for (var i = 0; i < ticks; i++) world.Step(default);
        Assert.Equal(enemy.Health.Maximum - damage, enemy.Health.Current);
    }

    [Theory]
    [InlineData(WeaponHand.Left, "rock-bag")]
    [InlineData(WeaponHand.Right, "rock-bag")]
    [InlineData(WeaponHand.Left, "throwing-spears")]
    [InlineData(WeaponHand.Right, "throwing-spears")]
    public void WhatIsThrownLeavesTheHandAtTheReleaseAndLandsOnAnEnemyOnce(WeaponHand hand, string weaponKey)
    {
        WeaponId weapon = weaponKey;
        var item = WeaponCatalog.Get(weapon);
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Start", true, new(0, 28)),
            new(2, ThingKind.Enemy, "Target", true, new(230, 36)) { Enemy = Roster.SpearGuard }
        ]));
        var left = hand == WeaponHand.Left;
        world.Arsenal.EquipWeapons(left ? new(weapon, WeaponId.None) : new(WeaponId.None, weapon));
        world.Step(new() { LeftWeaponHeld = left, RightWeaponHeld = !left });

        var action = world.Player.CaptureState().Action;
        var thrown = Roster.Hero.Action(HeroCombat.Throw)!;
        var speed = item.Speed;
        Assert.Equal((AttackKind.Throw, HeroCombat.Throw, weapon), (action.Kind, action.Swing, action.Weapon));
        Assert.Equal(thrown.Clip.Duration / speed, action.DurationSeconds, 4);
        Assert.True(world.Arsenal.IsMeleeAttackActive);

        var ticks = 1;
        while (!world.Events.Any(e => e is WeaponThrown))
        {
            Assert.Empty(world.Arsenal.Shots);
            Assert.True(ticks++ < 240, "Nothing ever left the hand.");
            world.Step(default);
        }
        Assert.InRange(ticks * World.TickSeconds - thrown.Cue("launch")!.Seconds / speed, -.0001f, World.TickSeconds + .0001f);
        // What flies is the weapon itself: the part that was in the hand.
        var thing = Assert.Single(world.Arsenal.Shots);
        Assert.True(thing.Velocity.X > 0 && thing.Velocity.Y > 0);
        Assert.Same(item.Part, thing.Part);
        Assert.Equal(item.Projectile!.Pointed, thing.Pointed);

        var enemy = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 240 && world.Arsenal.Shots.Count > 0; i++) world.Step(default);
        Assert.Empty(world.Arsenal.Shots);
        Assert.Equal(enemy.Health.Maximum - item.Damage, enemy.Health.Current);
        Assert.Equal(item.Projectile.Pointed, Assert.Single(world.Events.OfType<ShotLanded>()).Pointed);
    }

    [Fact]
    public void APressDuringAThrowIsKeptForItsEndAndASwingWaitsForTheThrow()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        arsenal.EquipWeapons(new(WeaponId.RockBag, WeaponId.Sword));
        arsenal.UseWeapon(WeaponHand.Left, 1);
        var first = arsenal.CaptureActionState();
        arsenal.UpdateAfterPhysics(first.DurationSeconds * .75f, 1);
        arsenal.UseWeapon(WeaponHand.Right, 1);
        arsenal.UseWeapon(WeaponHand.Left, 1);
        Assert.Equal(AttackKind.Throw, arsenal.CaptureActionState().Kind);
        Assert.Single(arsenal.Shots);
        arsenal.UpdateAfterPhysics(first.DurationSeconds * .25f + .0001f, 1);
        var second = arsenal.CaptureActionState();
        Assert.Equal((AttackKind.Throw, 0f), (second.Kind, second.ElapsedSeconds));
        arsenal.UpdateAfterPhysics(second.DurationSeconds, 1);
        Assert.False(arsenal.CaptureActionState().IsActive);
        Assert.Equal(2, arsenal.Shots.Count);
        arsenal.UseWeapon(WeaponHand.Right, 1);
        Assert.Equal("attack", arsenal.CaptureActionState().Swing);
    }

    [Fact]
    public void DamageWindowTracksTheVisibleMiddleOfTheSwing()
    {
        var attack = CreateAttack();

        Assert.True(attack.TryStart());
        Assert.True(attack.IsInProgress);
        Assert.False(attack.IsDamageActive);

        Assert.False(attack.Update(0.09f, Vector2f.Zero, 1f));
        Assert.False(attack.IsDamageActive);

        Assert.False(attack.Update(0.02f, Vector2f.Zero, 1f));
        Assert.True(attack.IsDamageActive);

        Assert.False(attack.Update(0.15f, Vector2f.Zero, 1f));
        Assert.True(attack.IsDamageActive);

        Assert.False(attack.Update(0.02f, Vector2f.Zero, 1f));
        Assert.True(attack.IsDamageActive);

        Assert.False(attack.Update(0.01f, Vector2f.Zero, 1f));
        Assert.False(attack.IsDamageActive);
        Assert.True(attack.IsInProgress);
    }

    [Fact]
    public void LatePressStartsBufferedSwingAfterRecovery()
    {
        var attack = CreateAttack();
        attack.TryStart();
        attack.Update(0.27f, Vector2f.Zero, 1f);

        Assert.False(attack.TryStart());
        Assert.Equal(1, attack.AttackId);

        Assert.True(attack.Update(0.081f, Vector2f.Zero, 1f));
        Assert.Equal(2, attack.AttackId);
        Assert.True(attack.IsInProgress);
        Assert.False(attack.IsDamageActive);
    }

    [Fact]
    public void EarlyPressExpiresInsteadOfRestartingTheAnimation()
    {
        var attack = CreateAttack();
        attack.TryStart();

        Assert.False(attack.TryStart());
        Assert.False(attack.Update(0.11f, Vector2f.Zero, 1f));
        Assert.Equal(1, attack.AttackId);

        Assert.False(attack.Update(0.25f, Vector2f.Zero, 1f));
        Assert.Equal(1, attack.AttackId);
        Assert.False(attack.IsInProgress);

        Assert.False(attack.Update(0.001f, Vector2f.Zero, 1f));
        Assert.False(attack.IsDamageActive);
    }

    [Fact]
    public void DamageWindowUsesOneAttackIdAcrossMultipleUpdates()
    {
        var attack = CreateAttack();
        attack.TryStart();
        attack.Update(0.11f, Vector2f.Zero, 1f);

        var attackId = attack.AttackId;
        Assert.True(attack.IsDamageActive);

        attack.Update(0.05f, Vector2f.Zero, 1f);

        Assert.True(attack.IsDamageActive);
        Assert.Equal(attackId, attack.AttackId);
    }

    private static MeleeAttack CreateAttack() =>
        new(
            AxisAlignedRectangle2D.FromSize(56f, 72f),
            new MeleeAttackProfile(
                durationSeconds: 0.35f,
                damageStartSeconds: 0.10f,
                damageEndSeconds: 0.27f,
                inputBufferSeconds: 0.10f,
                forwardOffset: 52f));
}
