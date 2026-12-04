using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;

namespace App2d.Tests.Game;

public sealed class MeleeAttack2DTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void SpearReachesItsDrawnTipBeyondTheSwordOnEitherSide(int facing)
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        arsenal.UsePrimary(facing);
        var cut = Roster.Hero.Action("attack")!;
        arsenal.UpdateAfterPhysics(cut.Hits[0].Start, facing);
        var sword = Assert.Single(arsenal.GetActiveAttackHitboxes()).WorldBounds;

        arsenal.EquipWeapon(HeroWeapon.Spear);
        arsenal.UseDownwardPrimary(facing);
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
