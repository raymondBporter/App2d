using App2d.Core;
using App2d.Core.Collision;

namespace App2d.Simulation.Combat;

internal static class CharacterSensors
{
    public static Collider2D Register(CollisionSystem2D system, CharacterCollider definition, EntityId2D owner, Faction side)
    {
        var sensor = system.AddCollider(definition.Shape, ColliderMobility2D.Dynamic);
        sensor.IsSensor = true;
        sensor.EntityId = owner;
        sensor.IsEnabled = false;
        var incoming = side == Faction.Player ? Layers.EnemyAttack : Layers.PlayerAttack;
        (sensor.CollisionLayer, sensor.CollisionMask) = definition.Use switch
        {
            ColliderUse.Hurt => (side == Faction.Player ? Layers.Player : Layers.EnemyHurt, incoming),
            ColliderUse.Guard => (side == Faction.Player ? Layers.PlayerGuard : Layers.EnemyGuard, incoming),
            ColliderUse.Attack => (Layers.Attack(side), Layers.Targets(side)),
            _ => (CollisionMask.None, CollisionMask.None),
        };
        return sensor;
    }
}
