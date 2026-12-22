using App2d.Core.Tiles;

namespace App2d.WorldGeneration.Places;

/// <summary>What more than one kind of cave needs.</summary>
internal static class CaveTools
{
    private const int TrenchLength = 6, Shelf = 4;

    /// <summary>Puts planks under each column of a floor that has lost its rock to something dug below it.</summary>
    public static void Bridge(PlaceSite site, int left, ReadOnlySpan<int> floors)
    {
        for (var i = 0; i < floors.Length; i++)
        {
            if (site.Canvas.Kind(left + i, floors[i] - 1) == TileKind2D.Empty)
            {
                site.Canvas.Planks(left + i, left + i, floors[i] - 1, site.Tiles.Ground);
            }
        }
    }

    /// <summary>Hangs rock from the roof here and there, with room to jump below it, and never over spikes.</summary>
    public static void HangRock(PlaceSite site, int left, ReadOnlySpan<int> roofs, float share)
    {
        const int Room = 7;
        for (var i = 2; i < roofs.Length - 2; i += site.Between(2, 5))
        {
            if (!site.Chance(share))
            {
                continue;
            }

            var length = site.Between(1, 4);
            foreach (var (column, drop) in new[] { (i, length), (i + 1, length / 2) })
            {
                var open = 0;
                while (open < length + Room && site.Canvas.Kind(left + column, roofs[column] - 1 - open) == TileKind2D.Empty)
                {
                    open++;
                }

                var hangs = Math.Min(drop, open - Room);
                if (hangs > 0 && site.Canvas.Kind(left + column, roofs[column]).IsSolid() && !IsOverSpikes(site, left + column, roofs[column] - 1))
                {
                    site.Canvas.Rock(left + column, roofs[column] - hangs, left + column, roofs[column] - 1, site.Tiles.Wall);
                }
            }
        }
    }

    private static bool IsOverSpikes(PlaceSite site, int x, int y)
    {
        while (site.Canvas.Kind(x, y) == TileKind2D.Empty)
        {
            y--;
        }

        return site.Canvas.Kind(x, y).IsSpikes();
    }

    /// <summary>Digs a wide space, with a floor row and a roof row for each column.</summary>
    public static void DigHall(PlaceSite site, int left, ReadOnlySpan<int> floors, ReadOnlySpan<int> roofs)
    {
        for (var i = 0; i < floors.Length; i++)
        {
            site.Canvas.Hollow(left + i, floors[i], left + i, roofs[i] - 1, site.Tiles.Back);
        }
    }

    /// <summary>The roof of a hall: an arch over the floor from side to side, up to a row, and never so low that the player has to crawl.</summary>
    public static int[] ArchedRoofs(PlaceSite site, int[] floors, int top)
    {
        var (count, rough) = (floors.Length, WorldSeeds.Waves(site.Random, floors.Length, 6f));
        var (roofs, lowest) = (new int[count], new int[count]);
        for (var i = 0; i < count; i++)
        {
            var across = ((2f * i) / (count - 1f)) - 1f;
            var arch = MathF.Pow(1f - (across * across), 0.45f);
            // One side may be much higher than the other, and the roof is over both.
            var lowestRoof = float.Lerp(floors[0], floors[^1], i / (count - 1f)) + RouteBuilder.LowestRoof;
            var roof = (int)MathF.Round(float.Lerp(lowestRoof, top, arch) + (1.6f * rough[i]));
            roofs[i] = Math.Max(Math.Min(roof, top), RouteBuilder.RoofAt(floors, lowest, i));
        }

        return roofs;
    }

    /// <summary>Digs trenches with spikes into some level stretches of a floor, and puts shelves of planks over others.</summary>
    public static void FurnishFloor(PlaceSite site, int left, ReadOnlySpan<int> floors, float spikes, float shelves)
    {
        for (var i = 0; i < floors.Length;)
        {
            var end = i;
            while (end < floors.Length && floors[end] == floors[i])
            {
                end++;
            }

            var length = end - i;
            if (length >= TrenchLength + 2 && site.Chance(spikes))
            {
                AddSpikes(site, left + i + site.Between(1, length - TrenchLength - 1), floors[i]);
            }
            else if (length >= 6 && site.Chance(shelves))
            {
                var shelf = Math.Min(length, site.Between(6, 11));
                AddShelf(site, left + i + site.Between(0, length - shelf), shelf, floors[i]);
            }

            i = end;
        }
    }

    /// <summary>A trench two deep: a step at either end and spikes between them. The roof leaves room for the jump.</summary>
    private static void AddSpikes(PlaceSite site, int left, int floor)
    {
        site.Canvas.Hollow(left - 1, floor, left + TrenchLength, floor + 6, site.Tiles.Back);
        site.Canvas.Hollow(left, floor - 1, left + TrenchLength - 1, floor - 1, site.Tiles.Back);
        site.Canvas.Hollow(left + 1, floor - 2, left + TrenchLength - 2, floor - 2, site.Tiles.Back);
        site.Canvas.Spikes(left + 1, left + TrenchLength - 2, floor - 2, site.Tiles.Ground);
    }

    /// <summary>A niche in the roof with planks to stand on.</summary>
    private static void AddShelf(PlaceSite site, int left, int length, int floor)
    {
        site.Canvas.Hollow(left, floor + Shelf, left + length - 1, floor + Shelf + 3, site.Tiles.Back);
        site.Canvas.Planks(left, left + length - 1, floor + Shelf - 1, site.Tiles.Ground);
    }

    /// <summary>Landings from wall to wall, with a ladder from each one to the next.</summary>
    public static void Landings(PlaceSite site, int left, int right, int bottom, int top)
    {
        const int Gap = 10;
        var count = (top - bottom + Gap - 1) / Gap;
        var atLeft = site.Chance(0.5f);
        for (var i = 0; i < count; i++, atLeft = !atLeft)
        {
            var (low, high) = (bottom + ((top - bottom) * i / count), bottom + ((top - bottom) * (i + 1) / count));
            var ladder = atLeft ? left + 1 : right - 1;
            while (site.Canvas.Kind(ladder, low - 1) == TileKind2D.Empty)
            {
                low--;
            }

            site.Canvas.Planks(left, right, high - 1, site.Tiles.Ground);
            site.Canvas.Ladder(ladder, low, high - 2, site.Tiles.Ground);
        }
    }

    /// <summary>The highest floor in some columns. Columns beyond the ends do not count.</summary>
    public static int Highest(int[] floors, int from, int to)
    {
        var first = Math.Max(0, from);
        return Enumerable.Range(first, Math.Min(floors.Length - 1, to) - first + 1).Max(i => floors[i]);
    }

    /// <summary>The highest row that a roof may reach, with some rock left between it and whatever stands above.</summary>
    public static int HighestRoof(PlaceSite site) => Enumerable.Range(site.Left, site.Width).Min(site.LowestGroundAt) - 6;
}

/// <summary>
/// A cut from the ground down to the caves. The shapes are a slope into the hillside, two slopes with a turn between them, and
/// a hollow with a chimney at its bottom. A passage runs below all of it, so that the caves can go on at both sides.
/// </summary>
internal sealed class CaveMouth : Place
{
    /// <summary>The passage at the bottom, and the rock that carries what is above it.</summary>
    private const int Passage = RouteBuilder.LowestRoof + 1;
    /// <summary>The space at the end of a slope in which planks lead further down.</summary>
    private const int Drop = 7;
    private const int Roof = 3;

    public override string Id => "cave-mouth";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(20, 40);
    public override int Shapes => 3;
    public override bool IsOnGround => true;
    public override int WayDirection => -1;

    public override void Build(PlaceSite site)
    {
        var middle = site.Left + (site.Width / 2);
        var (ground, depth) = (site.GroundAt(middle), Math.Clamp(site.GroundAt(middle) - site.CaveAt(middle), 25, 35));
        var bottom = ground - depth;
        site.Canvas.Hollow(site.Left, bottom, site.Right, bottom + RouteBuilder.LowestRoof - 1, site.Tiles.Back);
        site.AddCaveDoorways(bottom, bottom);
        if (site.Shape == 2)
        {
            BuildHollow(site, ground, bottom);
        }
        else
        {
            BuildSlope(site, ground, bottom, turns: site.Shape == 1, fromLeft: site.Chance(0.5f));
        }
    }

    private static void BuildSlope(PlaceSite site, int ground, int bottom, bool turns, bool fromLeft)
    {
        var (canvas, tiles, count) = (site.Canvas, site.Tiles, site.Width - Drop);
        var steepest = RouteBuilder.HighestStep * ((count / 3) - 1);
        var fall = Math.Min(steepest, turns ? Math.Max(9, ((ground - bottom) / 2) - 4) : ground - bottom - Passage);
        var floors = Slope(site, ground, ground - fall, count);
        OpenSlope(site, ground, floors, fromLeft);

        // At its end planks lead down, to the passage or to a second slope that goes back below the first.
        var (row, back) = (ground - fall, ground - fall - 8);
        var (dropLeft, dropRight) = Columns(site, count, site.Width - 1, fromLeft);
        if (!turns)
        {
            canvas.Hollow(dropLeft, bottom, dropRight, row + Passage - 1, tiles.Back);
            RouteBuilder.PlankSteps(canvas, dropLeft, dropRight, bottom, row, tiles.Ground, !fromLeft);
            return;
        }

        var end = Math.Max(bottom + Passage, back - steepest);
        var second = Slope(site, back, end, count);
        var (secondLeft, _) = Columns(site, Drop, site.Width - 1, fromLeft);
        RouteBuilder.Dig(canvas, secondLeft, fromLeft ? [.. second.Reverse()] : second, RouteBuilder.Roofs(site.Random, count, 5f, 6f), tiles.Back);
        canvas.Hollow(dropLeft, back, dropRight, row + Passage - 1, tiles.Back);
        RouteBuilder.PlankSteps(canvas, dropLeft, dropRight, back, row, tiles.Ground, !fromLeft);
        (dropLeft, dropRight) = Columns(site, 0, Drop - 1, fromLeft);
        canvas.Hollow(dropLeft, bottom, dropRight, end + Passage - 1, tiles.Back);
        RouteBuilder.PlankSteps(canvas, dropLeft, dropRight, bottom, end, tiles.Ground, fromLeft);
    }

    private static int[] Slope(PlaceSite site, int from, int to, int count) =>
        RouteBuilder.Steps(site.Random, from, to, count, i => float.Lerp(from, to, i / (count - 1f)), RouteBuilder.HighestStep, Interval<int>.Create(3, 4));

    /// <summary>
    /// Digs the first slope. It lies open to the sky until enough rock is left above it for a roof, and from there on it has one.
    /// Before that, planks carry the ground route over the cut, up to the last steps, which are low enough to jump from.
    /// </summary>
    private static void OpenSlope(PlaceSite site, int ground, int[] floors, bool fromLeft)
    {
        var (canvas, tiles, heights) = (site.Canvas, site.Tiles, RouteBuilder.Roofs(site.Random, floors.Length, 5f, 7f));
        var isInside = false;
        for (var i = 0; i < floors.Length; i++)
        {
            var (x, _) = Columns(site, i, i, fromLeft);
            var (floor, roof) = (floors[i], RouteBuilder.RoofAt(floors, heights, i));
            isInside |= roof <= ground - Roof;
            if (isInside)
            {
                canvas.Hollow(x, floor, x, Math.Min(roof, ground - Roof) - 1, tiles.Back);
            }
            else if (floor >= ground - RouteBuilder.HighestStep)
            {
                site.SetGround(x, floor);
            }
            else
            {
                canvas.Hollow(x, floor, x, ground - 1, null);
                canvas.Planks(x, x, ground - 1, tiles.Ground);
            }
        }

        var (way, _) = Columns(site, 4, 4, fromLeft);
        site.AddWay(way, -1);
    }

    /// <summary>The columns from one distance to another, counted from the side where the cut begins.</summary>
    private static (int Left, int Right) Columns(PlaceSite site, int from, int to, bool fromLeft) =>
        fromLeft ? (site.Left + from, site.Left + to) : (site.Right - to, site.Right - from);

    private static void BuildHollow(PlaceSite site, int ground, int bottom)
    {
        var (canvas, tiles) = (site.Canvas, site.Tiles);
        var hole = Math.Clamp(site.Width / 4, 6, 8);
        var side = (site.Width - hole) / 2;
        var rim = ground - Math.Min(site.Between(5, 9), RouteBuilder.HighestStep * ((side / 2) - 1));
        var (left, right) = (site.Left + side, site.Left + side + hole - 1);
        for (var x = left; x <= right; x++)
        {
            site.SetGround(x, rim);
        }

        foreach (var fromLeft in new[] { true, false })
        {
            var count = fromLeft ? side : site.Right - right;
            var floors = RouteBuilder.Steps(site.Random, ground, rim, count, i => float.Lerp(ground, rim, i / (count - 1f)), RouteBuilder.HighestStep, Interval<int>.Create(2, 4));
            for (var i = 0; i < count; i++)
            {
                site.SetGround(fromLeft ? site.Left + i : site.Right - i, floors[i]);
            }
        }

        // Below the hole the walls draw apart, down to a hall as wide as the place.
        var height = rim - bottom;
        int[][] walls = [Wall(left - site.Left - 1), Wall(site.Right - right - 1)];
        for (var y = 0; y < height; y++)
        {
            canvas.Hollow(left - walls[0][y], bottom + y, right + walls[1][y], bottom + y, tiles.Back);
        }

        // Ledges grow out of the two walls in turn, with planks at their tips to jump up through.
        var (middle, steps) = ((left + right) / 2, (height + RouteBuilder.HighestStep - 1) / RouteBuilder.HighestStep);
        var atLeft = site.Chance(0.5f);
        for (var i = 1; i < steps; i++, atLeft = !atLeft)
        {
            var y = (height * i / steps) - 1;
            var wall = atLeft ? walls[0][y] : walls[1][y];
            if (wall > 0 && y >= Passage)
            {
                canvas.Rock(atLeft ? left - wall : right + 1, bottom + y, atLeft ? left - 1 : right + wall, bottom + y, tiles.Wall);
            }

            canvas.Planks(atLeft ? left : middle - 1, atLeft ? middle + 1 : right, bottom + y, tiles.Ground);
        }

        canvas.Planks(left, right, rim - 1, tiles.Ground);
        site.AddWay(middle, -1);

        int[] Wall(int widest)
        {
            var rough = WorldSeeds.Waves(site.Random, height, 3f);
            return [.. Enumerable.Range(0, height).Select(y => (int)(widest * Realf.Clamp01(((height - 3f - y) / height) + (0.15f * rough[y]))))];
        }
    }
}

/// <summary>A long low passage with an uneven floor and roof, shelves of planks where it is high, and spikes in some of its flat stretches.</summary>
internal sealed class Tunnel : Place
{
    public override string Id => "tunnel";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(30, 90);

    public override void Build(PlaceSite site)
    {
        var (canvas, tiles, count) = (site.Canvas, site.Tiles, site.Width);
        var waves = WorldSeeds.Waves(site.Random, count, 14f);
        var floors = RouteBuilder.Steps(site.Random, site.CaveAt(site.Left), site.CaveAt(site.Right), count, i => site.CaveAt(site.Left + i) + (3f * waves[i]), 2, Interval<int>.Create(3, 10));
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 8f);
        RouteBuilder.Dig(canvas, site.Left, floors, heights, tiles.Back);
        CaveTools.FurnishFloor(site, site.Left, floors, 0.4f, 0.6f);
        CaveTools.HangRock(site, site.Left, [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(floors, heights, i))], 0.2f);
        site.AddCaveDoorways(floors[0], floors[^1]);
    }
}

/// <summary>A high cave. Ledges of rock grow out of its walls at two or three heights, and planks go on from them.</summary>
internal sealed class Cavern : Place
{
    private const int LevelHeight = 6, Headroom = 4, Overlap = 7, ShortestLevel = 12;

    public override string Id => "cavern";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(40, 90);

    public override void Build(PlaceSite site)
    {
        var count = site.Width;
        var (from, to) = (site.CaveAt(site.Left), site.CaveAt(site.Right));
        var (bowl, waves) = (site.Between(1, 4), WorldSeeds.Waves(site.Random, count, 13f));
        var floors = RouteBuilder.Steps(site.Random, from, to, count,
            i => float.Lerp(from, to, i / (count - 1f)) - (bowl * MathF.Sin(MathF.PI * i / count)) + (1.5f * waves[i]), 2, Interval<int>.Create(3, 9));
        var top = Math.Min(CaveTools.HighestRoof(site), floors[count / 2] + site.Between(16, 25));
        var roofs = CaveTools.ArchedRoofs(site, floors, top);
        CaveTools.DigHall(site, site.Left, floors, roofs);
        AddLevels(site, floors, roofs);
        CaveTools.HangRock(site, site.Left, roofs, 0.3f);
        site.AddCaveDoorways(floors[0], floors[^1]);
    }

    /// <summary>
    /// Each level starts at the other wall than the one below it and ends above that one's end, where a short plank between the
    /// two is the step from one to the next.
    /// </summary>
    private static void AddLevels(PlaceSite site, int[] floors, int[] roofs)
    {
        var (count, highest) = (floors.Length, roofs.Max() - Headroom - 1);
        var rough = WorldSeeds.Waves(site.Random, count, 4f);
        var fromLeft = site.Chance(0.5f);
        var end = site.Between(count * 45 / 100, count * 6 / 10);
        for (var row = floors[end] + LevelHeight; row <= highest; row += LevelHeight)
        {
            var level = row;
            bool IsOpen(int i) => roofs[i] > level && floors[i] <= level - RouteBuilder.HighestStep;
            var wall = fromLeft ? Enumerable.Range(0, count).FirstOrDefault(IsOpen, -1) : Enumerable.Range(0, count).LastOrDefault(IsOpen, -1);
            if (wall < 0 || Math.Abs(end - wall) < ShortestLevel)
            {
                return;
            }

            for (var i = Math.Min(wall, end); i <= Math.Max(wall, end); i++)
            {
                roofs[i] = Math.Max(roofs[i], row + Headroom + (rough[i] > 0f ? 1 : 0));
                site.Canvas.Hollow(site.Left + i, row, site.Left + i, roofs[i] - 1, site.Tiles.Back);
            }

            AddLevel(site, floors, wall, end, row);
            end += fromLeft ? 1 - Overlap : Overlap - 1;
            fromLeft = !fromLeft;
        }
    }

    /// <summary>
    /// A ledge begins one column inside the wall, right below the roof there, so that it is part of the rock. Planks go on from
    /// it, or begin at the wall where a ledge has no room.
    /// </summary>
    private static void AddLevel(PlaceSite site, int[] floors, int wall, int end, int row)
    {
        var (canvas, tiles, direction) = (site.Canvas, site.Tiles, Math.Sign(end - wall));
        var length = Math.Abs(end - wall) + 1;
        var ledge = Math.Min(site.Between(4, 10), length - Overlap);
        var isRock = wall - direction >= 0 && wall - direction < floors.Length;
        for (var i = 0; i < length; i++)
        {
            var column = wall + (i * direction);
            var x = site.Left + column;

            // Rock needs room below it for the floor, also where that is about to step up. Planks do not.
            isRock &= i < ledge && CaveTools.Highest(floors, column - 3, column + 3) <= row - LevelHeight;
            if (!isRock)
            {
                canvas.Planks(x, x, row - 1, tiles.Ground);
                continue;
            }

            canvas.Rock(x, row - (i < ledge - 1 ? 2 : 1), x, row - 1, tiles.Wall);
            if (i == 0)
            {
                canvas.Rock(x - direction, row - 1, x - direction, row - 1, tiles.Wall);
            }
        }

        var step = site.Left + end - (direction * site.Between(1, Overlap - 5));
        canvas.Planks(Math.Min(step, step - (3 * direction)), Math.Max(step, step - (3 * direction)), row - 1 - (LevelHeight / 2), tiles.Ground);
    }
}

/// <summary>Straight down between two walls: planks from side to side, or ladders from one landing to the next.</summary>
internal sealed class Shaft : Place
{
    public override string Id => "shaft";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(7, 11);
    public override int Shapes => 2;
    public override bool IsOnGround => true;
    public override int WayDirection => -1;

    public override void Build(PlaceSite site)
    {
        var (canvas, tiles, left, right) = (site.Canvas, site.Tiles, site.Left + 1, site.Right - 1);
        var ground = site.GroundAt(left);
        var bottom = ground - Math.Clamp(ground - site.CaveAt(left), 25, 40);
        canvas.Hollow(left, bottom, right, ground - 1, tiles.Back);
        canvas.Hollow(site.Left, bottom, site.Right, bottom + RouteBuilder.LowestRoof - 1, tiles.Back);
        canvas.Planks(left, right, ground - 1, tiles.Ground);

        if (site.Shape == 1)
        {
            CaveTools.Landings(site, left, right, bottom, ground);
        }
        else
        {
            AddPlanks(site, left, right, bottom, ground);
        }

        site.AddWay((left + right) / 2, -1);
        site.AddCaveDoorways(bottom, bottom);
    }

    /// <summary>Planks from the two walls in turn. One of the walls may be one to hold on to.</summary>
    private static void AddPlanks(PlaceSite site, int left, int right, int bottom, int ground)
    {
        const int Gap = 4;
        var (count, atLeft) = ((ground - bottom + Gap - 1) / Gap, site.Chance(0.5f));
        for (var i = 1; i < count; i++, atLeft = !atLeft)
        {
            var row = bottom + ((ground - bottom) * i / count) - 1;
            var length = Math.Min(right - left + 1, ((right - left + 1) / 2) + site.Between(1, 2));
            site.Canvas.Planks(atLeft ? left : right - length + 1, atLeft ? left + length - 1 : right, row, site.Tiles.Ground);
        }

        if (site.Chance(0.5f))
        {
            site.Canvas.Grip(site.Chance(0.5f) ? site.Left : site.Right, bottom + RouteBuilder.LowestRoof + 1, ground - 3);
        }
    }
}

/// <summary>A small room not far below the ground, with one ladder down to it.</summary>
internal sealed class Burrow : Place
{
    public override string Id => "burrow";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(14, 26);
    public override bool IsOnGround => true;
    public override bool KeepsGround => true;

    public override void Build(PlaceSite site)
    {
        var (canvas, tiles, left, count) = (site.Canvas, site.Tiles, site.Left + 1, site.Width - 2);
        var ground = site.GroundAt(left);
        var bottom = ground - site.Between(10, 15);
        // One end of the room lies higher than the rest.
        var bed = site.Between(3, count / 3);
        var bedAtLeft = site.Chance(0.5f);
        var floors = Enumerable.Range(0, count).Select(i => bottom + ((bedAtLeft ? i : count - 1 - i) < bed ? 2 : 0)).ToArray();
        CaveTools.DigHall(site, left, floors, CaveTools.ArchedRoofs(site, floors, bottom + site.Between(6, 7)));

        var ladder = left + (bedAtLeft ? site.Between(bed + 2, count - 4) : site.Between(3, count - bed - 3));
        canvas.Hollow(ladder - 1, bottom, ladder + 1, ground - 1, tiles.Back);
        canvas.Planks(ladder - 1, ladder + 1, ground - 1, tiles.Ground);
        canvas.Ladder(ladder, bottom, ground - 2, tiles.Ground);
    }
}

/// <summary>
/// The deepest part of the caves. It leaves the cave route at one side, goes down, and comes back to it at the other. The shapes
/// are a ring round a core of rock, galleries on top of each other, and one hall that is crossed over islands.
/// </summary>
internal sealed class DeepLoop : Place
{
    public override string Id => "deep-loop";
    public override PlaceLevel Level => PlaceLevel.Down;
    public override Interval<int> Width => Interval<int>.Create(60, 120);
    public override int Shapes => 3;

    public override void Build(PlaceSite site)
    {
        var (from, to) = (site.CaveAt(site.Left), site.CaveAt(site.Right));
        var depth = site.LowestGroundAt(site.Left + (site.Width / 2)) - site.Between(45, 60);
        var bottom = Math.Max(Math.Min(depth, Math.Min(from, to) - 16), Math.Max(from, to) - 34);
        switch (site.Shape)
        {
            case 0: BuildRing(site, from, to, bottom); break;
            case 1: BuildGalleries(site, (from + to) / 2, bottom); break;
            default: BuildHall(site, from, to, bottom); break;
        }
    }

    private static void BuildRing(PlaceSite site, int from, int to, int bottom)
    {
        var (canvas, tiles, count) = (site.Canvas, site.Tiles, site.Width);
        var arch = Math.Min(site.Between(3, 7), CaveTools.HighestRoof(site) - 7 - Math.Max(from, to));
        var upper = RouteBuilder.Steps(site.Random, from, to, count, i => float.Lerp(from, to, i / (count - 1f)) + (arch * MathF.Sin(MathF.PI * i / count)), 2, Interval<int>.Create(4, 9));
        RouteBuilder.Dig(canvas, site.Left, upper, RouteBuilder.Roofs(site.Random, count, 5f, 7f), tiles.Back);

        var (down, up) = (Leg(from - bottom), Leg(to - bottom));
        int Leg(int fall) => Math.Min((count / 2) - 4, fall + 6);
        var middle = count - down - up;
        var waves = WorldSeeds.Waves(site.Random, middle, 9f);
        int[] lower =
        [
            .. Slope(from, bottom, down),
            .. RouteBuilder.Steps(site.Random, bottom, bottom, middle, i => bottom + 1.5f + (1.5f * waves[i]), 2, Interval<int>.Create(3, 8)),
            .. Slope(bottom, to, up),
        ];
        int[] Slope(int start, int end, int length) =>
            RouteBuilder.Steps(site.Random, start, end, length, i => float.Lerp(start, end, i / (length - 1f)), RouteBuilder.HighestStep, Interval<int>.Create(2, 5));
        int[] heights = [.. RouteBuilder.Roofs(site.Random, down, 5f, 6f), .. RouteBuilder.Roofs(site.Random, middle, 7f, 11f), .. RouteBuilder.Roofs(site.Random, up, 5f, 6f)];
        RouteBuilder.Dig(canvas, site.Left, lower, heights, tiles.Back);
        int[] roofs = [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(lower, heights, i))];
        ClearTips(site, upper, roofs);
        CaveTools.HangRock(site, site.Left, roofs, 0.25f);
        if (middle >= 12 && site.Chance(0.6f))
        {
            AddShaft(site, upper, lower, down + site.Between(2, middle - 9), isLadder: false);
        }

        CaveTools.Bridge(site, site.Left, upper);
        site.AddCaveDoorways(from, to);
    }

    /// <summary>
    /// Where the two passages part, the rock between them begins thin. What of it does not hang together with the core goes, from
    /// the roof of the lower one to the floor of the upper one.
    /// </summary>
    private static void ClearTips(PlaceSite site, int[] upper, int[] roofs)
    {
        var middle = site.Width / 2;
        foreach (var direction in new[] { -1, 1 })
        {
            var isCore = true;
            for (var i = middle; i >= 0 && i < upper.Length; i += direction)
            {
                // Rock in this column has to touch the rock in the one before it with a whole side.
                isCore &= roofs[i] < Math.Min(upper[i], upper[i - direction]) && roofs[i - direction] < upper[i];
                if (!isCore && roofs[i] < upper[i])
                {
                    site.Canvas.Hollow(site.Left + i, roofs[i], site.Left + i, upper[i] - 1, site.Tiles.Back);
                }
            }
        }
    }

    private static void BuildGalleries(PlaceSite site, int top, int bottom)
    {
        // The two shafts from one gallery to the next stand so far apart that the rock between them is a floor and not a lump.
        const int WidestShaft = 7, Between = 12;
        var count = Math.Clamp((top - bottom) / 9, 2, 4);
        var above = Gallery(site, 0, top);
        site.AddCaveDoorways(above[0], above[^1]);
        for (var i = 1; i <= count; i++)
        {
            var below = Gallery(site, site.Between(2, site.Width / 6), top - ((top - bottom) * i / count), above);
            var ladderAtLeft = site.Chance(0.5f);
            var (first, last) = (FirstOpen(above, below), LastOpen(above, below));
            var farthest = Math.Min(site.Width / 5, (last - first + 1 - (2 * WidestShaft) - Between) / 2);
            AddShaft(site, above, below, first + site.Between(1, farthest), ladderAtLeft);
            AddShaft(site, above, below, last - WidestShaft + 1 - site.Between(1, farthest), !ladderAtLeft);
            CaveTools.Bridge(site, site.Left + FirstOpen(above, above), above.AsSpan(FirstOpen(above, above)..(LastOpen(above, above) + 1)));
            above = below;
        }
    }

    /// <summary>
    /// One gallery, as its floor in each column of the place, or 0 where it does not reach. Below another one it leaves that a
    /// floor of rock.
    /// </summary>
    private static int[] Gallery(PlaceSite site, int inset, int row, int[]? above = null)
    {
        const int Thickness = 2;
        var (left, right) = (inset, site.Width - 1 - (inset == 0 ? 0 : site.Between(2, site.Width / 6)));
        var count = right - left + 1;
        var waves = WorldSeeds.Waves(site.Random, count, 11f);
        var floors = RouteBuilder.Steps(site.Random, row, row, count, i => row + (1.4f * waves[i]), 1, Interval<int>.Create(4, 9));
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 6f);
        for (var i = 0; above is not null && i < count; i++)
        {
            heights[i] = above[left + i] > 0 ? Math.Min(heights[i], above[left + i] - Thickness - floors[i]) : heights[i];
        }

        RouteBuilder.Dig(site.Canvas, site.Left + left, floors, heights, site.Tiles.Back);
        var all = new int[site.Width];
        floors.CopyTo(all, left);
        return all;
    }

    private static int FirstOpen(int[] above, int[] below) => Enumerable.Range(0, above.Length).First(i => above[i] > 0 && below[i] > 0);

    private static int LastOpen(int[] above, int[] below) => Enumerable.Range(0, above.Length).Last(i => above[i] > 0 && below[i] > 0);

    /// <summary>Joins two floors, one above the other. The upper one is left open, for planks to close.</summary>
    private static void AddShaft(PlaceSite site, int[] above, int[] below, int left, bool isLadder)
    {
        var right = left + site.Between(4, 6);
        for (var i = left; i <= right; i++)
        {
            site.Canvas.Hollow(site.Left + i, below[i], site.Left + i, above[i] - 1, site.Tiles.Back);
        }

        var middle = (left + right) / 2;
        if (isLadder)
        {
            site.Canvas.Ladder(site.Left + middle, below[middle], above[middle] - 2, site.Tiles.Ground);
            return;
        }

        var lowest = Enumerable.Range(left, right - left + 1).Min(i => above[i]);
        RouteBuilder.PlankSteps(site.Canvas, site.Left + left, site.Left + right, CaveTools.Highest(below, left, right), lowest, site.Tiles.Ground, site.Chance(0.5f));
    }

    private static void BuildHall(PlaceSite site, int from, int to, int bottom)
    {
        const int Climb = 7;
        var (canvas, tiles, count) = (site.Canvas, site.Tiles, site.Width);
        var (cliff, farCliff) = (site.Between(4, 8), site.Between(4, 8));
        var width = count - cliff - farCliff;
        var waves = WorldSeeds.Waves(site.Random, width, 12f);
        int[] floors =
        [
            .. Enumerable.Repeat(from, cliff),
            .. RouteBuilder.Steps(site.Random, bottom, bottom, width, i => bottom + 3.5f + (3.5f * waves[i]), RouteBuilder.HighestStep, Interval<int>.Create(3, 9)),
            .. Enumerable.Repeat(to, farCliff),
        ];
        var roofs = CaveTools.ArchedRoofs(site, floors, Math.Min(CaveTools.HighestRoof(site), Math.Max(from, to) + site.Between(9, 13)));
        CaveTools.DigHall(site, site.Left, floors, roofs);
        CaveTools.FurnishFloor(site, site.Left + cliff + Climb, floors.AsSpan((cliff + Climb)..(count - farCliff - Climb)), 0.5f, 0.6f);

        // Planks or ladders lead up both cliffs. A deck on top of each is where the islands begin.
        var (left, right) = (site.Left + cliff, site.Right - farCliff);
        var ladderAtLeft = site.Chance(0.5f);
        AddClimb(left, from, ladderAtLeft);
        AddClimb(right - Climb + 1, to, !ladderAtLeft && site.Chance(0.5f));
        AddIslands(site, floors, new(left + Climb, from), new(right - Climb, to));
        CaveTools.HangRock(site, site.Left, roofs, 0.3f);
        site.AddCaveDoorways(from, to);

        void AddClimb(int x, int row, bool isLadder)
        {
            var floor = CaveTools.Highest(floors, x - site.Left, x - site.Left + Climb - 1);
            if (isLadder)
            {
                CaveTools.Landings(site, x, x + Climb - 1, floor, row);
                return;
            }

            RouteBuilder.PlankSteps(canvas, x, x + Climb - 1, floor, row, tiles.Ground, site.Chance(0.5f));
            canvas.Planks(x, x + Climb - 1, row - 1, tiles.Ground);
        }
    }

    /// <summary>Rocks in the air from one deck to the other, each a short jump from the last. Where there is nothing to climb some are long.</summary>
    private static void AddIslands(PlaceSite site, int[] floors, Vector2i from, Vector2i to)
    {
        var (x, row) = (from.X + site.Between(2, 4), from.Y);
        while (x + 4 <= to.X)
        {
            // What is left after this island must fit another one, or be a gap that can be jumped.
            var room = to.X - x;
            var isLong = Math.Abs(row - to.Y) <= RouteBuilder.HighestStep && site.Chance(0.4f);
            var length = Math.Min(isLong ? site.Between(10, 16) : site.Between(4, 8), room - 1);
            if (room - length is > 5 and < 10)
            {
                length = Math.Min(room - 3, 12);
            }

            var wanted = (int)MathF.Round(float.Lerp(row, to.Y, Math.Min(1f, 8f / room))) + site.Between(-2, 2);
            var reach = RouteBuilder.HighestStep * (((room - length) / 12) + 1);
            // The step counts most. Between cliffs too far apart in height the last gap stays too high, and the way is over the floor.
            row = Math.Clamp(Math.Clamp(wanted, to.Y - reach, to.Y + reach), row - RouteBuilder.HighestStep, row + RouteBuilder.HighestStep);
            AddIsland(site, floors, x, row, length);
            x += length + site.Between(3, 4);
        }
    }

    /// <summary>One rock: ragged below, and thinner where the floor under it is high. A long one has a rise on top.</summary>
    private static void AddIsland(PlaceSite site, int[] floors, int left, int row, int length)
    {
        const int RoomBelow = 8;
        var (rough, steepness, deepest) = (WorldSeeds.Waves(site.Random, length, 3f), site.Between(1, 2), site.Between(2, 6));
        var rise = length >= 10 ? site.Between(1, 2) : 0;
        var (riseFrom, riseTo) = (site.Between(2, 4), length - 1 - site.Between(2, 4));
        for (var i = 0; i < length; i++)
        {
            var (x, edge) = (left + i, Math.Min(i, length - 1 - i));
            var column = x - site.Left;
            var depth = Math.Min(deepest, edge * steepness) + (int)MathF.Round(edge > 0 ? 1.2f * rough[i] : 0f);
            var lowest = CaveTools.Highest(floors, column - 3, column + 3) + RoomBelow;
            var top = row - 1 + (i >= riseFrom && i <= riseTo ? rise : 0);
            site.Canvas.Rock(x, Math.Clamp(row - 1 - depth, Math.Min(lowest, row - 1), row - 1), x, top, site.Tiles.Wall);
        }
    }
}
