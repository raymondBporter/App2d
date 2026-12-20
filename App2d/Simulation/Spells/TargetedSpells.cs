using App2d.Core;
using App2d.Core.Collision;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Simulation.Spells;

/// <summary>Instant strikes and status applications share one targeting query and report misses at the same point.</summary>
internal sealed class TargetedSpells(CollisionSystem2D collision, EntityId2D owner, Faction faction, CollisionMask worldLayer,
    SpellTuning tuning, Action<WeaponEvent> publish)
{
    private readonly SpellTargeting _targeting = new(collision, worldLayer, faction, tuning);
    private readonly Attack _lightning = Strike(owner, faction, tuning.DamageOf(SpellId.Lightning), 180, 220);
    private readonly Attack _flamestrike = Strike(owner, faction, tuning.DamageOf(SpellId.Flamestrike), 200, 290);

    private static Attack Strike(EntityId2D owner, Faction faction, int damage, float horizontal, float vertical)
    {
        var attack = new Attack(owner, faction) { Damage = damage };
        attack.Knockback = target => Attack.Away(target, attack.From.X, horizontal, vertical);
        return attack;
    }

    public void Resolve(SpellDelivery delivery, SpellLaunch launch, Combat.Combat? combat)
    {
        var target = _targeting.Find(launch.Origin, launch.Facing, combat);
        var ground = target.Position;
        if (target.Victim is { } victim && combat is not null)
        {
            if (delivery == SpellDelivery.RaycastStatus)
            {
                combat.Statuses.Apply(new PoisonStatusEffect(victim, owner, faction,
                    tuning.PoisonTickDamage, tuning.PoisonTickIntervalSeconds, tuning.PoisonTickCount));
            }
            else
            {
                var attack = delivery == SpellDelivery.RaycastSky ? _lightning : _flamestrike;
                attack.From = launch.Owner;
                attack.Sequence++;
                combat.DetonateOn(victim, attack, target.Position);
                if (delivery == SpellDelivery.RaycastGround) ground = _targeting.GroundBeneath(victim);
            }
        }

        publish(delivery switch
        {
            SpellDelivery.RaycastSky => new LightningStruck(target.Position, target.Id, launch.Hand),
            SpellDelivery.RaycastGround => new FlamestrikeHit(target.Position, ground, target.Id, launch.Hand),
            SpellDelivery.RaycastStatus => new PoisonCast(target.Position, target.Id, launch.Hand),
            _ => throw new ArgumentOutOfRangeException(nameof(delivery))
        });
    }
}
