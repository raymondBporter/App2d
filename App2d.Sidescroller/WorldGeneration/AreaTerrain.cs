using App2d.Simulation.Player;

namespace App2d.WorldGeneration;

/// <summary>A level center for a landmark, with independent approaches to the two shared border heights.</summary>
internal static class AreaTerrain
{
    internal static int Radius(int width, string kind) =>
        kind == "town"
            ? width >= 224 ? Math.Min(86, width / 3) : Math.Min(52, width / 4)
            : width <= 64 ? 16 : width >= 224 ? 38 : 22;

    internal static bool HasTunnel(ZonePlan area) =>
        area.Width >= 224 && area.Recipe is "swamp" or "forest" or "jungle" or "mountain" or "desert";

    public static BuiltZone Build(WorldPlan plan, int index, Traversal traversal)
    {
        var area = plan.Zones[index];
        var random = WorldSeeds.Stream(area.GroundSeed, "approaches");
        var tile = (byte)Overworld.Kinds.IndexOf(area.Recipe);
        var canvas = new WorldCanvas(area.Left, area.Width);
        var ground = new int[area.Width];
        int left = area.Left, end = left + area.Width, center = left + area.Width / 2;
        int height = area.Plateau!.Value, start = plan.Gates[index].Ground, finish = plan.Gates[index + 1].Ground;
        var town = area.Recipe == "town";
        var wild = area.Width >= 224 && !town;
        var radius = Radius(area.Width, area.Recipe);
        var edgeFlat = area.Width <= 64 ? 6 : 10;
        Flat(left, left + edgeFlat, start);
        Approach(left + edgeFlat, center - radius, start, height);
        Flat(center - radius, center + radius, height);
        Approach(center + radius, end - edgeFlat, height, finish);
        Flat(end - edgeFlat, end, finish);

        var customBuilt = false;
        if (town)
        {
            CastleTownTerrain.Build(plan, index, canvas, ground, tile);
            customBuilt = true;
        }
        else
        {
            customBuilt = BiomeFeaturesTerrain.TryBuild(plan, index, canvas, ground, tile);
        }

        if (HasTunnel(area))
        {
            // A low road under a high one. The shafts are narrow enough to jump across.
            var depth = random.Next(12, 24);
            var a = center - random.Next(24, 34);
            var b = center + random.Next(24, 34);
            canvas.Hollow(a, height - depth, b + 1, height - depth + random.Next(5, 9), tile);
            foreach (var x in new[] { a, b })
            {
                canvas.Hollow(x, height - depth, x + 1, height - 1, tile);
                canvas.Ladder(x, height - depth, height - 1, tile);
            }
        }

        if (wild && !customBuilt && area.Recipe is not ("swamp" or "desert"))
        {
            var lifts = area.Recipe is "mountain" or "snow" ? 6 : random.Next(3, 6);
            var island = center + random.Next(-6, 7);
            var gap = random.Next(5, 7);
            for (var step = 1; step <= lifts; step++)
            {
                var offset = gap * (lifts - step + 1);
                var row = height + step * 3 - 1;
                canvas.Planks(island - offset - 2, island - offset + 2, row, tile);
                canvas.Planks(island + offset - 2, island + offset + 2, row, tile);
            }
            var crown = height + (lifts + 1) * 3;
            canvas.Rock(island - 3, crown - 2, island + 3, crown - 1, tile);
            canvas.Rock(island - 1, crown - 3, island + 1, crown - 3, tile);
        }

        if (index == 0) canvas.Rock(left, 0, left + ZoneLayout.EndWall - 1, WorldPlan.Height - 1, tile);
        if (index == plan.Zones.Length - 1) canvas.Rock(end - ZoneLayout.EndWall, 0, end - 1, WorldPlan.Height - 1, tile);
        var check = new ReachCheck(traversal, canvas.ToReachGrid([]));
        var reach = check.From(new(left + (index == 0 ? ZoneLayout.EndWall : 0), start));
        if (!reach.LostFloors.IsEmpty)
        {
            var f = reach.LostFloors[0];
            throw new WorldGenerationException(plan.Seed, index, new(f.X, f.Y), $"Unreachable floor in {area.Name}.");
        }
        return new(area, canvas, [.. ground], [], [], [], [], [], check, reach);

        void Flat(int from, int to, int row)
        {
            if (from >= to) return;
            canvas.Rock(from, 0, to - 1, row - 1, tile);
            Array.Fill(ground, row, from - left, to - from);
        }

        void Approach(int from, int to, int low, int high)
        {
            // Break long runs into hills. Only the shared ends and the landmark have fixed elevations.
            var mid = (from + to) / 2;
            var freedom = Math.Min(10, ((to - from) / 2 - Math.Abs(high - low)) / 2);
            if (!town && freedom > 0 && to - from >= 32)
            {
                var crest = Math.Clamp((low + high) / 2 + random.Next(-freedom, freedom + 1),
                    Math.Max(low - (mid - from) / 2, high - (to - mid) / 2),
                    Math.Min(low + (mid - from) / 2, high + (to - mid) / 2));
                Grade(from, mid, low, crest);
                Grade(mid, to, crest, high);
            }
            else Grade(from, to, low, high);
        }

        void Grade(int from, int to, int first, int last)
        {
            var rise = Math.Abs(first - last);
            if (rise == 0) { Flat(from, to, first); return; }
            if (to - from < 2 * rise)
                throw new WorldGenerationException(plan.Seed, index, new(from, first), $"Widen {area.Name} or lower the height difference to its neighbor.");
            for (var i = 0; i < rise; i++)
            {
                var x = from + i * (to - from) / rise;
                var next = from + (i + 1) * (to - from) / rise;
                var up = first < last;
                var top = up ? first + i + 1 : first - i;
                var length = Math.Min(next - x, random.Next(3, 7));
                // On long ramps leave some landings suitable for placing enemies.
                if (next - x >= 5) length = Math.Min(length, next - x - 2);
                Flat(x, x + length, top);
                canvas.Ramp(x, x + length - 1, top - 1, up, tile);
                Flat(x + length, next, up ? top : top - 1);
            }
        }
    }
}
