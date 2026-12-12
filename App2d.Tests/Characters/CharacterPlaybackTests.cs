using App2d.Animation;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Simulation.Player;

namespace App2d.Tests.Characters;

public sealed class CharacterPlaybackTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void IdleFeetPlantAtSpawnAndRideTheSameMovingGround(int facing)
    {
        var hero = Roster.Hero;
        var combat = new HeroCombat(hero, new(26, 72));
        var player = new HeroAnimator(combat, 0);
        var actor = new CharacterAnimator(hero);
        var events = new List<CharacterEvent>();
        var state = new PlayerState
        {
            Facing = facing, Position = new(360, 180), IsGrounded = true,
            HitPoints = 5, MaximumHitPoints = 5, Weapons = new(WeaponId.None, WeaponId.None)
        };
        for (var i = 0; i < 20; i++)
        {
            var dt = i == 0 ? 0 : World.TickSeconds;
            var velocity = i == 0 ? Vector2f.Zero : new Vector2f(18, -6);
            var delta = velocity * dt;
            state = state with { Position = state.Position + delta, GroundVelocity = velocity };
            player.Step(state, dt);
            actor.Carry(delta / combat.WorldUnitsPerModelUnit);
            actor.Step(dt, combat.Feet(state.Position), facing, CharacterAnimator.Idle, 0, false, events);
            AssertSamePose(player.Pose, actor.Pose);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SwordAndShieldMatchAcrossControllersWithOrWithoutALegGait(bool moving)
    {
        var hero = Roster.Hero;
        var combat = new HeroCombat(hero, new(26, 72));
        var stance = HeldShield.RestOverlay(PersonSkeleton.LeftGrip);
        var player = new HeroAnimator(combat, 0) { EquipmentStance = (_, _) => stance };
        var actor = new CharacterAnimator(hero);
        var events = new List<CharacterEvent>();
        var state = new PlayerState
        {
            Position = new(0, 36), Facing = 1, IsGrounded = true, HitPoints = 5, MaximumHitPoints = 5,
            Weapons = new(WeaponId.ScavengedShell, WeaponId.Sword),
            LinearVelocity = moving ? new(combat.WorldUnitsPerModelUnit * .5f, 0) : default
        };
        var role = moving ? CharacterAnimator.Walk : CharacterAnimator.Idle;
        player.Step(state, 0);
        actor.Step(0, default, 1, role, 0, false, events, equipment: [stance]);
        AssertSamePose(player.Pose, actor.Pose);

        Assert.True(actor.TryStart(CharacterAnimator.Attack, moving ? PersonSkeleton.UpperBody : null));
        var attack = actor.Action!;
        const float dt = .015625f;
        for (var tick = 1; tick <= 9; tick++)
        {
            var previous = combat.Feet(state.Position);
            state = state with
            {
                Position = state.Position + state.LinearVelocity * dt,
                Action = new(AttackKind.Melee, tick * dt, attack.Clip.Duration, attack.Name, WeaponId.Sword)
            };
            var feet = combat.Feet(state.Position);
            player.Step(state, dt);
            actor.Step(dt, feet, 1, role, feet.X - previous.X, false, events, equipment: [stance]);
            Assert.Same(attack.Clip, actor.Frame.PropClip);
            Assert.Same(attack.Clip, player.Frame.PropClip);
            Assert.Equal(moving, actor.Frame.Overlay.HasValue);
            AssertSamePose(player.Pose, actor.Pose);
        }
    }

    private static void AssertSamePose(CharacterPose expected, CharacterPose actual)
    {
        Assert.Equal(expected.Clock, actual.Clock);
        Assert.Equal(expected.Transform, actual.Transform);
        Assert.Equal(expected.Local.ToArray(), actual.Local.ToArray());
        Assert.Equal(expected.World.ToArray(), actual.World.ToArray());
        Assert.Equal(expected.Layers.ToArray(), actual.Layers.ToArray());
        Assert.Equal(expected.MountRotations.ToArray(), actual.MountRotations.ToArray());
    }
}
