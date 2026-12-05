using App2d.Core.Spatial;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Simulation;

/// <summary>The level's enemies. Each one plays only while the terrain chunk it was placed in is loaded.</summary>
public sealed class Enemies
{
    private readonly List<Enemy> _all = [];
    private readonly List<TileChunk2D> _homes = [];

    public IReadOnlyList<Enemy> All => _all;
    public int Count => _all.Count;

    public void Register(Enemy enemy, TileChunk2D homeChunk)
    {
        Ensure.ThrowIfNull(enemy);
        Ensure.ThrowIf(_all.Any(other => other.Id == enemy.Id), "The enemy is already registered.");
        enemy.SetSimulationEnabled(false);
        _all.Add(enemy);
        _homes.Add(homeChunk);
    }

    public void UpdateStreaming(Func<TileChunk2D, bool> isChunkActive)
    {
        for (var i = 0; i < _all.Count; i++)
        {
            var active = isChunkActive(_homes[i]);
            if (_all[i].IsEnabled != active)
            {
                _all[i].SetSimulationEnabled(active);
            }
        }
    }

    public void Update(float deltaSeconds, Vector2f targetPosition)
    {
        foreach (var enemy in _all)
        {
            enemy.Update(deltaSeconds, targetPosition);
        }
    }

    public void SyncAfterPhysics()
    {
        foreach (var enemy in _all)
        {
            enemy.SyncAfterPhysics();
        }
    }

    /// <summary>Flies what the enemies have shot or thrown one step.</summary>
    public void AdvanceShots()
    {
        foreach (var enemy in _all)
        {
            enemy.AdvanceShots();
        }
    }

    /// <summary>Moves what the enemies did this tick onto the end of <paramref name="events"/>.</summary>
    public void DrainEvents(List<WorldEvent> events)
    {
        foreach (var enemy in _all)
        {
            enemy.DrainEvents(events);
        }
    }

    public IEnumerable<SpatialObject2D> GetActiveAttackHitboxes() => _all.SelectMany(enemy => enemy.GetActiveAttackHitboxes());
}
