using App2d.Core;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Gameplay.Characters;
using App2d.Gameplay.Combat;
using App2d.Gameplay.Enemies;

namespace App2d.Gameplay.World;

/// <summary>Places the level's enemies: each enemy thing becomes the character its kind names.</summary>
internal sealed class SideScrollerThingSpawner2D(PhysicsWorld2D physics, EntityIdAllocator2D ids, IChunkedTileMap2D tileMap, EnemySystem2D enemies, SideScrollerChunkStreamer2D streamer, uint worldLayer, uint enemyLayer)
{
    public ICombatant2D? Create(IReadOnlyList<WorldThingSpec2D> things, CombatSystem2D combat, long? goalGuardianThingId)
    {
        Ensure.ThrowIfNull(things);
        Ensure.ThrowIfNull(combat);

        ICombatant2D? guardian = null;
        foreach (var thing in things)
        {
            if (!thing.Enabled || GameCharacters.Enemy(thing.Kind) is not { } type)
            {
                continue;
            }

            var enemy = new CharacterEnemy2D(ids.Allocate(), type, physics, thing.Position, worldLayer, enemyLayer);
            combat.Combatants.Register(enemy);
            enemies.Register(enemy, tileMap.WorldToChunk(enemy.WorldObject.Position));
            if (thing.ThingId == goalGuardianThingId)
            {
                guardian = enemy;
            }
        }

        enemies.UpdateStreaming(streamer.IsChunkActive);
        if (goalGuardianThingId is not null && guardian is null)
        {
            throw new InvalidDataException($"Goal guardian {goalGuardianThingId} must name an enabled enemy placement.");
        }

        return guardian;
    }
}
