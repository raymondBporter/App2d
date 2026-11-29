using App2d.Core.Spatial;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Simulation;

/// <summary>The level's enemies. Each one plays only while the terrain chunk it was placed in is loaded.</summary>
public sealed class EnemySystem2D
{
    private readonly List<(CharacterEnemy2D Enemy, TileChunk2D Home)> _enemies = [];

    public IEnumerable<CharacterEnemy2D> All => _enemies.Select(e => e.Enemy);
    public int Count => _enemies.Count;

    public void Register(CharacterEnemy2D enemy, TileChunk2D homeChunk)
    {
        Ensure.ThrowIfNull(enemy);
        Ensure.ThrowIf(_enemies.Any(e => e.Enemy.Id == enemy.Id), "The enemy is already registered.");
        enemy.SetSimulationEnabled(false);
        _enemies.Add((enemy, homeChunk));
    }

    public void UpdateStreaming(Func<TileChunk2D, bool> isChunkActive)
    {
        foreach (var (enemy, home) in _enemies)
        {
            var active = isChunkActive(home);
            if (enemy.IsEnabled != active)
            {
                enemy.SetSimulationEnabled(active);
            }
        }
    }

    public void Update(float deltaSeconds, Vector2f targetPosition)
    {
        foreach (var (enemy, _) in _enemies)
        {
            enemy.Update(deltaSeconds, targetPosition);
        }
    }

    public void SyncAfterPhysics()
    {
        foreach (var (enemy, _) in _enemies)
        {
            enemy.SyncAfterPhysics();
        }
    }

    public void ResolvePlayerHits(Person2D player)
    {
        foreach (var (enemy, _) in _enemies)
        {
            enemy.ResolvePlayerHit(player);
        }
    }

    /// <summary>Moves what the enemies did this tick onto the end of <paramref name="events"/>.</summary>
    public void DrainEvents(List<WorldEvent> events)
    {
        foreach (var (enemy, _) in _enemies)
        {
            enemy.DrainEvents(events);
        }
    }

    public IEnumerable<SpatialObject2D> GetActiveAttackHitboxes() => _enemies.SelectMany(e => e.Enemy.GetActiveAttackHitboxes());
}
