using App2d.Core;
using App2d.Core.Validation;

namespace App2d.Simulation.Combat;

/// <summary>
/// Session-owned lookup from runtime identity to the current gameplay object.
/// Registration is independent of alive/streaming state. Unregister when an
/// entity leaves the session, not when it dies or is temporarily disabled.
/// </summary>
public sealed class Combatants
{
    private readonly Dictionary<EntityId2D, ICombatant> _combatants = [];

    public void Register(ICombatant combatant)
    {
        Ensure.NotNull(combatant);
        Ensure.ThrowIf(!combatant.Id.IsValid, "A combatant must have a valid entity ID.");
        Ensure.ThrowIf(combatant.Body.EntityId != combatant.Id, "The body must identify its owning combatant.");
        if (!_combatants.TryAdd(combatant.Id, combatant))
        {
            Ensure.ThrowInvalid("The combatant ID is already registered.");
        }
    }

    internal IEnumerable<EntityId2D> Ids => _combatants.Keys;

    public ICombatant? Find(EntityId2D id) => _combatants.GetValueOrDefault(id);

    public bool Unregister(EntityId2D id) => _combatants.Remove(id);
}
