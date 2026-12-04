using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;

namespace App2d.Tests.Game;

public sealed class MeleeAttack2DTests
{
    [Fact]
    public void PistolMuzzleMatchesTheFirePoseForBothStancesAndFacings()
    {
        var colliderSize = new Vector2f(22, 56);
        var hero = Roster.Hero;
        var combat = new HeroCombat(hero, colliderSize);
        foreach (var facing in new[] { 1, -1 })
        foreach (var wallGrip in new[] { false, true })
        {
            var action = hero.Action(wallGrip ? "wall-shot" : "shoot")!;
            var pose = CharacterPose.Sample(hero.Skeleton, action.Clip, action.Cue("fire")!.Seconds);
            var muzzle = hero.Muzzle(pose.At(Vector2f.Zero, facing)).Point;
            var expected = muzzle * combat.WorldUnitsPerModelUnit - new Vector2f(0, colliderSize.Y / 2);
            Assert.Equal(expected, combat.Muzzle(facing, wallGrip));
        }
    }

    [Fact]
    public void SwappedPistolUsesItsOwnButtonAndLocksOutMeleeThroughRecovery()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        world.Arsenal.EquipWeapons(new(HeroWeapon.Pistol, HeroWeapon.Sword));
        var left = new PlayerCommand { LeftWeaponHeld = true };
        var right = new PlayerCommand { RightWeaponHeld = true };
        world.Step(left);
        Assert.True(world.Player.CaptureState().IsChargingGun);
        world.Step(left with { RightWeaponHeld = true });
        Assert.False(world.Arsenal.IsMeleeAttackActive);
        var chargeTicks = (int)Math.Ceiling(world.Setup.Spells.ShotChargeSeconds / World.TickSeconds);
        for (var i = 2; i < chargeTicks; i++) world.Step(left);
        Assert.Contains(world.Events, e => e is GunFired);
        world.Step(right);
        Assert.Equal(AttackKind.Shot, world.Player.CaptureState().Action.Kind);
        var recoveryTicks = (int)Math.Ceiling(world.Setup.Spells.ShotRecoverySeconds / World.TickSeconds);
        for (var i = 0; i < recoveryTicks; i++) world.Step(default);
        world.Step(right);
        Assert.Equal("attack", world.Player.CaptureState().Action.Swing);
        world.Step(left);
        Assert.False(world.Player.CaptureState().IsChargingGun);
    }

    [Fact]
    public void RemovingChargingPistolRequiresANewPressAndEmptyHandsShareTheSwing()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(),
            [new(1, ThingKind.PlayerSpawn, "Start", true, Vector2f.Zero)]));
        var right = new PlayerCommand { RightWeaponHeld = true };
        world.Step(right);
        Assert.True(world.Arsenal.IsChargingGun);
        world.Arsenal.EquipWeapons(default);
        for (var i = 0; i < 40; i++)
        {
            world.Step(right);
            Assert.False(world.Arsenal.IsChargingGun);
            Assert.False(world.Player.CaptureState().Action.IsActive);
            Assert.DoesNotContain(world.Events, e => e is GunFired);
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

        arsenal.EquipWeapons(new(HeroWeapon.Spear, HeroWeapon.Pistol));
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
            EntityId2D.Create(),
            new SpatialObject2D(
                AxisAlignedRectangle2D.Builder.CreateFromSize(56f, 72f)),
            new MeleeAttackProfile(
                durationSeconds: 0.35f,
                damageStartSeconds: 0.10f,
                damageEndSeconds: 0.27f,
                inputBufferSeconds: 0.10f,
                forwardOffset: 52f));
}
