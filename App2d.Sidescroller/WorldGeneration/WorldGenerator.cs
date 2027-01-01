using App2d.Core.Tiles;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using System.Runtime.ExceptionServices;

namespace App2d.WorldGeneration;

/// <summary>A whole world before it is saved: its map, and what stands in it zone by zone.</summary>
internal sealed record GeneratedWorld(WorldPlan Plan, EditableTileMap2D Map, ImmutableArray<BuiltZone> Zones, ImmutableArray<ImmutableArray<GeneratedThing>> Things);

/// <summary>Makes a world from its seed. The zones are made at the same time, which changes nothing: each has its own canvas and its own random numbers.</summary>
internal static class WorldGenerator
{
    public static GeneratedWorld Create(ulong seed, Traversal traversal, int zoneCount = WorldPlan.DefaultZoneCount)
        => Create(WorldPlan.Create(seed, zoneCount), traversal);

    public static GeneratedWorld Create(WorldPlan plan, Traversal traversal)
    {
        var zoneCount = plan.Zones.Length;
        var zones = new BuiltZone[zoneCount];
        var things = new ImmutableArray<GeneratedThing>[zoneCount];
        try
        {
            Parallel.For(0, zoneCount, index =>
            {
                zones[index] = ZoneBuilder.Build(plan, index, traversal);
                things[index] = ZonePopulation.Create(plan, zones[index]);
            });
        }
        catch (AggregateException failures)
        {
            // Whoever asks for a world wants the reason itself, and not that it came from another thread.
            ExceptionDispatchInfo.Throw(failures.Flatten().InnerExceptions[0]);
        }

        var map = new EditableTileMap2D(plan.Width, WorldPlan.Height, WorldPlan.TileSize, WorldPlan.ChunkSize, Vector2f.Zero, plan.Tilesets);
        foreach (var zone in zones)
        {
            Copy(zone, map);
        }

        return new(plan, map, [.. zones], [.. things]);
    }

    /// <summary>Puts the cells of a zone into the map of its world.</summary>
    public static void Copy(BuiltZone zone, EditableTileMap2D map)
    {
        for (var y = 0; y < WorldPlan.Height; y++)
        {
            for (var x = zone.Plan.Left; x < zone.Plan.Left + zone.Plan.Width; x++)
            {
                map.SetTile(x, y, new(zone.Canvas.Kind(x, y), zone.Canvas.Tileset(x, y), zone.Canvas.BackWall(x, y) is { } tileset ? (byte)(tileset + 1) : (byte)0));
            }
        }
    }
}
