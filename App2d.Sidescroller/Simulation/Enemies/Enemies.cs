using App2d.Core.Tiles;
using App2d.Core.Validation;
using System.Runtime.InteropServices;

namespace App2d.Simulation.Enemies;

/// <summary>The level's enemies. Each one plays only while the terrain chunk it was placed in is loaded.</summary>
public sealed class Enemies
{
    private readonly List<Enemy> _all = [];
    private readonly List<Enemy> _casters = [];
    private readonly List<TileChunk2D> _homes = [];

    internal ReadOnlySpan<Enemy> Casters => CollectionsMarshal.AsSpan(_casters);
    public IReadOnlyList<Enemy> All => _all;
    public int Count => _all.Count;

    public void Register(Enemy enemy, TileChunk2D homeChunk)
    {
        Ensure.NotNull(enemy);
        Ensure.ThrowIf(_all.Any(other => other.Id == enemy.Id), "The enemy is already registered.");
        enemy.SetSimulationEnabled(false);
        _all.Add(enemy);
        if (enemy.Magic is not null) _casters.Add(enemy);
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

    public void Update(float deltaSeconds, Vector2f targetPosition, bool targetCursed = false, bool targetAlive = true)
    {
        foreach (var enemy in _all)
        {
            enemy.Update(deltaSeconds, targetPosition, targetCursed, targetAlive);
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
}
