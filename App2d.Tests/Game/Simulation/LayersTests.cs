using App2d.Core.Collision;
using App2d.Simulation.Combat;

namespace App2d.Tests.Game.Simulation;

public sealed class LayersTests
{
    [Fact]
    public void AuthoredRolesKeepTheirBitPositionsAcrossTeams()
    {
        Assert.Equal(1u, Layers.World.Bits);
        Assert.Equal(2u, Layers.Trigger.Bits);
        Assert.Equal(1u << 4, Layers.Player.Bits);
        Assert.Equal(1u << 5, Layers.PlayerHurt.Bits);
        Assert.Equal(1u << 6, Layers.PlayerGuard.Bits);
        Assert.Equal(1u << 7, Layers.PlayerAttack.Bits);
        Assert.Equal(1u << 8, Layers.Enemy.Bits);
        Assert.Equal(1u << 9, Layers.EnemyHurt.Bits);
        Assert.Equal(1u << 10, Layers.EnemyGuard.Bits);
        Assert.Equal(1u << 11, Layers.EnemyAttack.Bits);
    }

    [Fact]
    public void ForTeamShiftsOnlyTheAuthoredRoles()
    {
        var shared = Layers.World | Layers.Trigger | CollisionMask.Layer(31);
        var roles = Layers.BodyRole | Layers.GuardRole | Layers.AttackRole;
        Assert.Equal(shared | CollisionMask.Layer(24) | CollisionMask.Layer(26) | CollisionMask.Layer(27), (shared | roles).ForTeam(5));
        Assert.Throws<ArgumentOutOfRangeException>(() => roles.ForTeam(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => roles.ForTeam(6));
    }

    [Fact]
    public void AttacksMeetTheOpposingHurtboxesAndGuardsWhileTriggersMeetBothBodies()
    {
        Assert.Equal((Layers.PlayerAttack, Layers.EnemyHurt | Layers.EnemyGuard), Layers.Filter(Layers.AttackRole, Faction.Player));
        Assert.Equal((Layers.EnemyGuard, Layers.PlayerAttack), Layers.Filter(Layers.GuardRole, Faction.Enemy));
        Assert.Equal((Layers.Trigger, Layers.Player | Layers.Enemy), Layers.Filter(Layers.Trigger, Faction.Enemy));
    }
}
