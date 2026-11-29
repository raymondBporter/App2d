using App2d.Core;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Simulation;

/// <summary>Places the level's enemies: each enemy thing becomes the character its kind names.</summary>
internal sealed class EnemySpawner(PhysicsWorld2D physics, EntityIdAllocator2D ids, IChunkedTileMap2D tileMap, Enemies enemies, ChunkStreamer streamer, uint worldLayer, uint enemyLayer)
{
    public ICombatant? Create(IReadOnlyList<LevelThing> things, Combat combat, long? goalGuardianThingId)
    {
        Ensure.ThrowIfNull(things);
        Ensure.ThrowIfNull(combat);

        ICombatant? guardian = null;
        foreach (var thing in things)
        {
            if (!thing.Enabled || GameCharacters.Enemy(thing.Kind) is not { } type)
            {
                continue;
            }

            var enemy = new Enemy(ids.Allocate(), type, physics, thing.Position, worldLayer, enemyLayer);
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
