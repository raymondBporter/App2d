using App2d.Core.Collision;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation;

/// <summary>
/// Bits 0..3 are shared. Assets use bits 4..7 for roles, and each team gets four consecutive bits
/// when the game creates its colliders. The player uses team 0 and enemies use team 1.
/// </summary>
public static class Layers
{
    private const int TeamStride = 4;
    private const int MaxTeams = 6;

    public static readonly CollisionMask World = CollisionMask.DefaultLayer;
    public static readonly CollisionMask Trigger = CollisionMask.Layer(1);

    public static readonly CollisionMask BodyRole = CollisionMask.Layer(4);
    public static readonly CollisionMask HurtRole = CollisionMask.Layer(5);
    public static readonly CollisionMask GuardRole = CollisionMask.Layer(6);
    public static readonly CollisionMask AttackRole = CollisionMask.Layer(7);
    public static readonly CollisionMask CombatRoles = HurtRole | GuardRole | AttackRole;
    private static readonly CollisionMask TeamRoles = BodyRole | CombatRoles;

    /// <summary>The player's terrain body also meets triggers. Combat hits land on <see cref="PlayerHurt"/>.</summary>
    public static readonly CollisionMask Player = BodyRole.ForTeam(0);
    public static readonly CollisionMask PlayerHurt = HurtRole.ForTeam(0);
    public static readonly CollisionMask PlayerGuard = GuardRole.ForTeam(0);
    public static readonly CollisionMask PlayerAttack = AttackRole.ForTeam(0);
    public static readonly CollisionMask PlayerMask = World | Trigger;

    public static readonly CollisionMask Enemy = BodyRole.ForTeam(1);
    public static readonly CollisionMask EnemyHurt = HurtRole.ForTeam(1);
    public static readonly CollisionMask EnemyGuard = GuardRole.ForTeam(1);
    public static readonly CollisionMask EnemyAttack = AttackRole.ForTeam(1);

    /// <summary>Moves authored roles to a team's bits and preserves all other layers and tags.</summary>
    public static CollisionMask ForTeam(this CollisionMask mask, int team)
    {
        var shift = Ensure.Index(team, MaxTeams) * TeamStride;
        var roles = (mask.Bits & TeamRoles.Bits) << shift;
        return new((mask.Bits & ~TeamRoles.Bits) | roles);
    }

    public static int Team(Faction side) => side == Faction.Player ? 0 : 1;
    public static CollisionMask Hurt(Faction side) => HurtRole.ForTeam(Team(side));
    public static CollisionMask Attack(Faction side) => AttackRole.ForTeam(Team(side));
    public static CollisionMask Targets(Faction side) => (HurtRole | GuardRole).ForTeam(1 - Team(side));

    /// <summary>Resolves an authored role into the layers it occupies and the layers it can hit.</summary>
    public static (CollisionMask Layer, CollisionMask Mask) Filter(CollisionMask role, Faction side)
    {
        var team = Team(side);
        var mask = CollisionMask.None;
        if (role.Overlaps(AttackRole)) mask |= Targets(side);
        if (role.Overlaps(HurtRole | GuardRole)) mask |= AttackRole.ForTeam(1 - team);
        if (role.Overlaps(Trigger)) mask |= Player | Enemy;
        return (role.ForTeam(team), mask);
    }
}
