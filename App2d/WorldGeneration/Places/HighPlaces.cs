namespace App2d.WorldGeneration.Places;

/// <summary>
/// A mountain. The ground route goes through it in a tunnel, and the climb goes over it: ledges up one slope and down the other,
/// with a cliff here and there. Half way up is a hollow that opens in one slope or in both, with a way down into the tunnel.
/// </summary>
internal sealed class Mountain : Place
{
    /// <summary>The columns at each end in which planks lead up over the mouth of the tunnel.</summary>
    private const int Foot = 6;
    /// <summary>The first ledge is this high: the lowest passage, and enough rock to carry the ledge.</summary>
    private const int FirstLedge = RouteBuilder.LowestRoof + 3;
    private const int Lowest = 36, Highest = 58;
    /// <summary>The level ground below a cliff, and the ledge on top of it.</summary>
    private const int BelowCliff = 6, OnCliff = 2;
    /// <summary>How high the cliff is that a hollow opens in.</summary>
    private const int MouthCliff = 8;
    private const int DeckLedge = 4;

    public override string Id => "mountain";
    public override PlaceLevel Level => PlaceLevel.Up;
    public override Interval<int> Width => Interval<int>.Create(100, 160);
    public override bool KeepsGround => true;
    public override int WayDirection => 1;
    public override int? LevelEnds => Foot + BelowCliff;
    public override Interval<int> DeckRise(int width) => Interval<int>.Create(22, 26 + ((width - Width.Min) / 3));

    public override void Build(PlaceSite site)
    {
        var (count, ground) = (site.Width - (2 * Foot), Enumerable.Range(site.Left, site.Width).Max(site.GroundAt));
        var (left, peak, right, hollow) = Shape(site, count, ground);
        int[] tops = [.. left.Rows, .. peak, .. right.Rows.Reverse()];

        // The rock is thick enough over the tunnel everywhere, also where the ground below rises.
        var floors = Enumerable.Range(site.Left + Foot, count).Select(site.GroundAt).ToArray();
        var noHeights = new int[count];
        for (var i = 0; i < count; i++)
        {
            tops[i] = Math.Max(tops[i], RouteBuilder.RoofAt(floors, noHeights, i) + 2);
        }

        FillRock(site, tops, floors, ground);
        DigTunnel(site, tops, floors, hollow - 4);
        foreach (var fromLeft in new[] { true, false })
        {
            BuildFoot(site, fromLeft);
            foreach (var cliff in (fromLeft ? left : right).Cliffs)
            {
                Furnish(site, cliff, fromLeft, tops);
            }
        }

        DigHollow(site, tops, floors, hollow, left.Mouth, right.Mouth);
        if (site.Deck.AtLeft)
        {
            RouteBuilder.Planks(site.Canvas, site.Left, [.. Enumerable.Repeat(site.Deck.Row, Foot + Array.FindIndex(tops, top => top >= site.Deck.Row))], site.Tiles);
        }

        if (site.Deck.AtRight)
        {
            var first = site.Left + Foot + Array.FindLastIndex(tops, top => top >= site.Deck.Row) + 1;
            RouteBuilder.Planks(site.Canvas, first, [.. Enumerable.Repeat(site.Deck.Row, site.Right - first + 1)], site.Tiles);
        }

        site.AddHighDoorways();
        site.AddWay(site.Left + (Foot / 2), 1);
        site.AddWay(site.Right - (Foot / 2), 1);
    }

    /// <summary>A level stretch of a slope, and the cliff at its end if there is one.</summary>
    private readonly record struct Ledge(int Row, int Width, int Cliff = 0, bool IsMouth = false)
    {
        public int Columns => Width + (Cliff > 0 ? OnCliff : 0);

        public int Top => Row + Cliff;
    }

    /// <summary>A cliff in a slope: how far its wall is from the foot, and the floor on top of it.</summary>
    private readonly record struct Cliff(int Column, int High, bool IsMouth);

    /// <summary>One side of the mountain from its foot to the top, as a floor row for each column.</summary>
    private sealed record Slope(int[] Rows, List<Cliff> Cliffs)
    {
        public int? Mouth => Cliffs.Where(cliff => cliff.IsMouth).Select(cliff => (int?)cliff.Column).SingleOrDefault();
    }

    /// <summary>Chooses the two slopes and the top. What does not fit is left out, first of all some of the height.</summary>
    private (Slope Left, int[] Peak, Slope Right, int Hollow) Shape(PlaceSite site, int count, int ground)
    {
        const int AboveMouth = MouthCliff + 5;
        var (hasBridge, deck) = (site.Deck.AtLeft || site.Deck.AtRight, site.Deck.Row - ground);
        var isMouthAtDeck = deck <= DeckRise(site.Width).Min + 4;
        var lowest = hasBridge ? Math.Max(Lowest, deck + (isMouthAtDeck ? AboveMouth : 4)) : Lowest;
        var (height, lift) = (site.Between(Math.Max(44, lowest), Highest), site.Between(-3, 3));
        var (mouthAtLeft, both, cliffs) = (site.Chance(0.5f), site.Chance(0.5f), site.Chance(0.8f));
        var (summit, saddle) = (site.Between(7, 13), count > 110 && site.Chance(0.6f) ? site.Between(7, 12) : 0);
        var (lowLeft, lowRight) = (site.GroundAt(site.Left) + FirstLedge, site.GroundAt(site.Right) + FirstLedge);
        while (true)
        {
            // The hollow is half way up. A bridge arrives right at its mouth, or else well above it.
            var (top, hollow) = (ground + height, ground + (height / 2) + lift - 2);
            hollow = !hasBridge ? hollow : isMouthAtDeck ? site.Deck.Row : Math.Min(hollow, site.Deck.Row - MouthCliff - 5);
            var (topLeft, topRight) = saddle > 0 ? (top, Math.Max(Math.Max(ground + lowest, hollow + AboveMouth), top - site.Between(2, 6))) : (top, top);
            var left = Ledges(site, lowLeft, topLeft, hollow, site.Deck.AtLeft, mouthAtLeft || both, cliffs);
            var right = Ledges(site, lowRight, topRight, hollow, site.Deck.AtRight, !mouthAtLeft || both, cliffs);
            var peak = saddle == 0 ? Summit(site, top, summit) : Twins(site, topLeft, topRight, Math.Max(Math.Min(topLeft, topRight) - saddle, hollow + AboveMouth));
            var (needLeft, needRight) = (Needed(left, lowLeft, topLeft), Needed(right, lowRight, topRight));
            var spare = count - peak.Length - needLeft - needRight;
            if (spare >= 0)
            {
                var toLeft = (int)(spare * site.Random.NextFloat(0.25f, 0.75f));
                return (BuildSlope(site, left, lowLeft, topLeft, needLeft + toLeft), peak, BuildSlope(site, right, lowRight, topRight, needRight + spare - toLeft), hollow);
            }

            if (height > lowest)
            {
                height--;
            }
            else if (saddle > 0)
            {
                saddle = 0;
            }
            else if (cliffs)
            {
                cliffs = false;
            }
            else if (both)
            {
                both = false;
            }
            else if (summit > 4)
            {
                summit--;
            }
            else
            {
                throw new InvalidOperationException($"A mountain {height} high needs {-spare} columns more than {site.Width}.");
            }
        }
    }

    /// <summary>The level stretches of one slope, the lowest first: one where a bridge ends, one below the mouth of the hollow, and one below a cliff.</summary>
    private static List<Ledge> Ledges(PlaceSite site, int low, int top, int hollow, bool hasBridge, bool hasMouth, bool hasCliffs)
    {
        var ledges = new List<Ledge>();
        if (hasMouth)
        {
            ledges.Add(new(hollow, BelowCliff, MouthCliff, IsMouth: true));
        }

        if (hasBridge && !ledges.Exists(ledge => ledge.Row == site.Deck.Row))
        {
            ledges.Add(new(site.Deck.Row, DeckLedge));
        }

        for (var i = 0; hasCliffs && i < 2; i++)
        {
            var cliff = new Ledge(site.Between(low + 3, Math.Max(low + 3, top - 12)), BelowCliff, site.Between(6, 9));
            if (cliff.Top + 3 <= top && ledges.TrueForAll(ledge => ledge.Top + 3 <= cliff.Row || cliff.Top + 3 <= ledge.Row))
            {
                ledges.Add(cliff);
            }
        }

        ledges.Sort((a, b) => a.Row.CompareTo(b.Row));
        return ledges;
    }

    /// <summary>The fewest columns in which a floor can climb some rows.</summary>
    private static int Needed(int rise) => rise <= 0 ? 0 : 2 * (((rise + RouteBuilder.HighestStep - 1) / RouteBuilder.HighestStep) + 1);

    private static int Needed(List<Ledge> ledges, int low, int top) => OnCliff + ledges.Sum(ledge => ledge.Columns) + Rises(ledges, low, top).Sum(Needed);

    /// <summary>How much a slope rises before each of its ledges, and from the last one to the top.</summary>
    private static IEnumerable<int> Rises(List<Ledge> ledges, int low, int top) => ledges.Select(ledge => ledge.Row).Append(top).Zip(ledges.Select(ledge => ledge.Top).Prepend(low), (to, from) => to - from);

    private static Slope BuildSlope(PlaceSite site, List<Ledge> ledges, int low, int top, int count)
    {
        var (rows, cliffs, row) = (new List<int>(Enumerable.Repeat(low, OnCliff)), new List<Cliff>(), low);
        var (rises, spare) = (Rises(ledges, low, top).ToArray(), count - Needed(ledges, low, top));
        for (var i = 0; i < rises.Length; i++)
        {
            // The spare columns make the stretches less steep, all by the same share.
            var isLast = i == rises.Length - 1;
            var columns = isLast ? count - rows.Count : Needed(rises[i]) + (spare * rises[i] / Math.Max(1, rises.Sum()));
            if (columns > 0)
            {
                var (from, waves) = (row, WorldSeeds.Waves(site.Random, columns, 6f));
                rows.AddRange(RouteBuilder.Steps(site.Random, from, from + rises[i], columns, column => MathF.Max(from, from + (rises[i] * column / (columns - 1f)) + (2.5f * waves[column])), RouteBuilder.HighestStep, Interval<int>.Create(2, 5)));
            }

            if (isLast)
            {
                break;
            }

            var ledge = ledges[i];
            rows.AddRange(Enumerable.Repeat(ledge.Row, ledge.Width));
            if (ledge.Cliff > 0)
            {
                cliffs.Add(new(rows.Count, ledge.Top, ledge.IsMouth));
                rows.AddRange(Enumerable.Repeat(ledge.Top, OnCliff));
            }

            row = ledge.Top;
        }

        return new([.. rows], cliffs);
    }

    /// <summary>A rough lookout at the top.</summary>
    private static int[] Summit(PlaceSite site, int top, int count)
    {
        var waves = WorldSeeds.Waves(site.Random, count, 4f);
        return RouteBuilder.Steps(site.Random, top, top, count, i => top + 1f + (1.6f * waves[i]), 2, Interval<int>.Create(2, 4));
    }

    /// <summary>Two lookouts with a saddle between them.</summary>
    private static int[] Twins(PlaceSite site, int left, int right, int dip)
    {
        return [.. Enumerable.Repeat(left, 6), .. Side(left, dip), .. Enumerable.Repeat(dip, 4), .. Side(dip, right), .. Enumerable.Repeat(right, 6)];

        int[] Side(int from, int to)
        {
            var count = Math.Max(4, Needed(Math.Abs(to - from))) + site.Between(0, 5);
            return RouteBuilder.Steps(site.Random, from, to, count, i => float.Lerp(from, to, i / (count - 1f)), RouteBuilder.HighestStep, Interval<int>.Create(2, 4));
        }
    }

    /// <summary>Bare rock, with soil on the lower ledges. Below the ground the rock goes on, so that the tunnel has no earth in it.</summary>
    private static void FillRock(PlaceSite site, int[] tops, int[] floors, int ground)
    {
        const int Deepest = 18;
        var (soil, line) = (WorldSeeds.Waves(site.Random, tops.Length, 5f), ground + ((tops.Max() - ground) / 2));
        for (var i = 0; i < tops.Length; i++)
        {
            var x = site.Left + Foot + i;
            site.Canvas.Rock(x, floors[i] - Math.Min(Deepest, 1 + Math.Min(i, tops.Length - 1 - i)), x, tops[i] - 1, site.Tiles.Wall);
            var depth = (int)MathF.Round(2.2f + (1.5f * soil[i]) - Math.Max(0f, (tops[i] - line) / 4f));
            if (depth > 0)
            {
                site.Canvas.Rock(x, tops[i] - depth, x, tops[i] - 1, site.Tiles.Ground);
            }
        }
    }

    /// <summary>The ground route: low at its mouths, with a hall or two in the middle, and shelves of planks. No spikes stand in it.</summary>
    private static void DigTunnel(PlaceSite site, int[] tops, int[] floors, int highest)
    {
        var count = floors.Length;
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 7f);
        for (var hall = site.Between(1, 2); hall > 0; hall--)
        {
            var (middle, half, rise) = (site.Between(count / 4, count * 3 / 4), site.Between(9, 16), site.Between(4, 7));
            for (var i = Math.Max(0, middle - half); i <= Math.Min(count - 1, middle + half); i++)
            {
                heights[i] += (int)MathF.Round(rise * MathF.Sqrt(1f - (MathF.Abs(i - middle) / (half + 1f))));
            }
        }

        for (var i = 0; i < count; i++)
        {
            heights[i] = Math.Min(heights[i], Math.Min(i < Foot || i >= count - Foot ? tops[i] - 2 : Surface(tops, i) - 2, highest) - floors[i]);
        }

        RouteBuilder.Dig(site.Canvas, site.Left + Foot, floors, heights, site.Tiles.Back);
        var inside = Inside(tops, floors, 12);
        CaveTools.FurnishFloor(site, site.Left + Foot + inside.Start.Value, floors.AsSpan(inside), 0f, 0.5f);
        CaveTools.HangRock(site, site.Left + Foot, [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(floors, heights, i))], 0.2f);
    }

    /// <summary>The lowest that the outside of the mountain is near a column, so that a room there has rock on all sides.</summary>
    private static int Surface(int[] tops, int column) => Enumerable.Range(column - 3, 7).Min(i => tops[Math.Clamp(i, 0, tops.Length - 1)]);

    /// <summary>The columns between the first and the last that have some rows of rock above their floor.</summary>
    private static Range Inside(int[] tops, int[] floors, int rows)
    {
        var columns = Enumerable.Range(0, tops.Length).Where(i => tops[i] >= floors[i] + rows).ToArray();
        return columns[0]..(columns[^1] + 1);
    }

    /// <summary>Planks from the ground onto the first ledge, over the mouth of the tunnel.</summary>
    private static void BuildFoot(PlaceSite site, bool fromLeft)
    {
        var (left, right) = fromLeft ? (site.Left, site.Left + Foot - 1) : (site.Right - Foot + 1, site.Right);
        RouteBuilder.PlankSteps(site.Canvas, left, right, site.GroundAt(left), site.GroundAt(left) + FirstLedge, site.Tiles.Ground, startsLeft: fromLeft);
    }

    /// <summary>Puts planks before a cliff. A wall without a hollow behind it may have handholds as well.</summary>
    private static void Furnish(PlaceSite site, Cliff cliff, bool fromLeft, int[] tops)
    {
        const int PlanksWidth = 5;
        var wall = fromLeft ? site.Left + Foot + cliff.Column : site.Right - Foot - cliff.Column;
        var left = fromLeft ? wall - PlanksWidth : wall + 1;
        var low = Enumerable.Range(left, PlanksWidth).Max(x => tops[x - site.Left - Foot]);
        RouteBuilder.PlankSteps(site.Canvas, left, left + PlanksWidth - 1, low, cliff.High, site.Tiles.Ground, startsLeft: fromLeft);
        if (!cliff.IsMouth && cliff.High - low > 4 && site.Chance(0.6f))
        {
            site.Canvas.Grip(wall, low + 1, cliff.High - 1);
        }
    }

    /// <summary>
    /// The hollow half way up. It goes in from the mouth in one slope, and out at the other one if that has a mouth too. A shaft
    /// with planks, a ladder or a lift joins it to the tunnel below.
    /// </summary>
    private static void DigHollow(PlaceSite site, int[] tops, int[] tunnel, int row, int? leftMouth, int? rightMouth)
    {
        const int Entrance = 6, Cover = 3, EndWall = 4;
        var longest = site.Between(28, 44);
        var first = leftMouth ?? DeadEnd(tops.Length - 1 - rightMouth!.Value, -1);
        var last = tops.Length - 1 - rightMouth ?? DeadEnd(first, 1);
        var count = last - first + 1;
        var (waves, high) = (WorldSeeds.Waves(site.Random, count, 11f), site.Between(9, 14));
        var floors = RouteBuilder.Steps(site.Random, row, row, count, i => row + (1.6f * waves[i]), 2, Interval<int>.Create(4, 9));
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 6f);
        var (roomFrom, roomTo) = (leftMouth is null ? 0 : Entrance, count - 1 - (rightMouth is null ? 0 : Entrance));
        for (var i = roomFrom; i <= roomTo; i++)
        {
            var across = ((2f * (i - roomFrom)) / (roomTo - roomFrom)) - 1f;
            heights[i] = Math.Min(heights[i] + (int)MathF.Round((high - 5) * MathF.Pow(1f - (across * across), 0.4f)), Surface(tops, first + i) - Cover - floors[i]);
        }

        var left = site.Left + Foot + first;
        RouteBuilder.Dig(site.Canvas, left, floors, heights, site.Tiles.Back);
        CaveTools.HangRock(site, left, [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(floors, heights, i))], 0.25f);
        AddShaft(site, left, floors, tunnel.AsSpan(first, count).ToArray(), roomFrom + 2, roomTo - 6);
        CaveTools.Bridge(site, left, floors);

        // The last column of a hollow with one mouth, with rock behind it.
        int DeadEnd(int mouth, int direction)
        {
            var end = mouth;
            while (Math.Abs(end - mouth) < longest && tops[end + (direction * (EndWall + 1))] >= row + MouthCliff)
            {
                end += direction;
            }

            return end;
        }
    }

    /// <summary>Joins the hollow to the tunnel somewhere between two columns. Planks close the hollow's floor over it again.</summary>
    private static void AddShaft(PlaceSite site, int left, int[] above, int[] below, int from, int to)
    {
        const int ShaftWidth = 5;
        var level = Enumerable.Range(from, to - from + 1).Where(i => below.AsSpan(i, ShaftWidth).IndexOfAnyExcept(below[i]) < 0 && above[i] - below[i] > PlaceSite.LiftTravel).ToArray();
        var hasLift = level.Length > 0 && site.Chance(0.35f);
        var column = hasLift ? level[site.Random.Next(level.Length)] : site.Between(from, to);
        for (var i = column; i < column + ShaftWidth; i++)
        {
            site.Canvas.Hollow(left + i, below[i], left + i, above[i] - 1, site.Tiles.Back);
        }

        var (low, high) = (CaveTools.Highest(below, column, column + ShaftWidth - 1), Enumerable.Range(column, ShaftWidth).Min(i => above[i]));
        if (hasLift)
        {
            AddLift(site, left + column, low, high, site.Chance(0.5f));
        }
        else if (site.Chance(0.4f))
        {
            var middle = column + (ShaftWidth / 2);
            site.Canvas.Ladder(left + middle, below[middle], above[middle] - 2, site.Tiles.Ground);
        }
        else
        {
            RouteBuilder.PlankSteps(site.Canvas, left + column, left + column + ShaftWidth - 1, low, high, site.Tiles.Ground, site.Chance(0.5f));
        }
    }

    /// <summary>A lift, and beside it planks at most 4 rows apart, one of them where the lift stops. Above it they fill the shaft.</summary>
    private static void AddLift(PlaceSite site, int left, int bottom, int top, bool atLeft)
    {
        site.AddLift(new(atLeft ? left + 1 : left + 3, bottom));
        var stop = bottom + PlaceSite.LiftTravel;
        AddPlanks(bottom, stop, atLeft ? left + 3 : left, 2);
        site.Canvas.Planks(atLeft ? left + 3 : left, atLeft ? left + 4 : left + 1, stop - 1, site.Tiles.Ground);
        AddPlanks(stop, top, left, 5);

        void AddPlanks(int low, int high, int from, int length)
        {
            const int Gap = 4;
            var count = (high - low + Gap - 1) / Gap;
            for (var i = 1; i < count; i++)
            {
                site.Canvas.Planks(from, from + length - 1, low + ((high - low) * i / count) - 1, site.Tiles.Ground);
            }
        }
    }
}

/// <summary>
/// One to three giant trees. Their branches are steps up to the crown, planks join branches of equal height from tree to tree, and
/// one tree has a lookout at its top.
/// </summary>
internal sealed class GiantTrees : Place
{
    /// <summary>How far the longest branch reaches from the middle of its trunk.</summary>
    private const int Reach = 17;
    private const int NearestTrees = 28;
    /// <summary>A bridge lower than this is not worth the climb.</summary>
    private const int LowestBridge = 14;

    public override string Id => "giant-tree";
    public override PlaceLevel Level => PlaceLevel.Up;
    public override Interval<int> Width => Interval<int>.Create(40, 110);
    public override bool KeepsGround => true;
    public override int WayDirection => 1;
    public override Interval<int> DeckRise(int width) => Interval<int>.Create(20, 37);

    public override void Build(PlaceSite site)
    {
        var trees = Plant(site);
        foreach (var tree in trees)
        {
            site.AddTree(tree.Root);
            site.AddWay(tree.Root.X, 1);
        }

        for (var i = 1; i < trees.Count; i++)
        {
            var lowest = site.GroundAt(site.Left) + LowestBridge;
            var row = int.MaxValue;
            foreach (var (left, right) in LevelPairs(trees[i - 1], trees[i]).Where(pair => pair.Left.Row >= lowest).OrderByDescending(pair => pair.Left.Row))
            {
                if (row - left.Row >= 7)
                {
                    row = left.Row;
                    AddBridge(site, left, right);
                }
            }
        }

        // A bridge from outside goes on to the first trunk, where branches just above and below it are near.
        if (site.Deck.AtLeft)
        {
            AddPlatform(site, trees, site.Left, trees[0].Root.X + 3, site.Deck.Row);
        }

        if (site.Deck.AtRight)
        {
            AddPlatform(site, trees, trees[^1].Root.X - 3, site.Right, site.Deck.Row);
        }

        site.AddHighDoorways();
        var highest = trees.MaxBy(tree => tree.Branches.Max(branch => branch.Row));
        AddPlatform(site, trees, highest.Root.X - site.Between(3, 5), highest.Root.X + site.Between(3, 5), highest.Branches.Max(branch => branch.Row) + 3);
    }

    /// <summary>A branch in tiles: where it begins and ends, the row that the player stands in, and the side of the trunk it is on.</summary>
    private readonly record struct Branch(float Left, float Right, int Row, int Side);

    private readonly record struct Tree(Vector2i Root, Branch[] Branches);

    /// <summary>Chooses where trees stand. A tree's shape follows from its place, so of a few places the one is best where most branches are level with the last tree's.</summary>
    private static List<Tree> Plant(PlaceSite site)
    {
        const int Choices = 5;
        var room = site.Width - 1 - (2 * Reach);
        var count = Math.Min(3, 1 + (room / NearestTrees));
        count -= count == 3 && site.Chance(0.25f) ? 1 : 0;
        var trees = new List<Tree>();
        for (var i = 0; i < count; i++)
        {
            // What the trees after this one need stays free.
            var from = i == 0 ? site.Left + Reach : trees[^1].Root.X + NearestTrees;
            var to = site.Right - Reach - ((count - 1 - i) * NearestTrees);
            from = i == count - 1 && count > 1 ? Math.Max(from, to - 8) : from;
            var middle = count == 1 ? site.Between(from, to) : from + ((to - from) * (i == 0 ? 1 : 2) / 4);
            var choices = Enumerable.Range(0, Choices).Select(_ => At(new(Math.Clamp(middle + site.Between(-4, 4), from, to), site.GroundAt(site.Left)))).ToArray();
            trees.Add(i == 0 ? choices[0] : choices.MaxBy(tree => LevelPairs(trees[^1], tree).Count(pair => pair.Left.Row >= site.GroundAt(site.Left) + LowestBridge)));
        }

        return trees;
    }

    private static Tree At(Vector2i root) => new(root, [.. ZoneBuilder.TreeAt(root).Branches.Select(branch =>
        new Branch(branch.Bounds.Min.X / WorldPlan.TileSize, branch.Bounds.Max.X / WorldPlan.TileSize, (int)(branch.Bounds.Max.Y / WorldPlan.TileSize), branch.Side))]);

    /// <summary>Branches of equal height that point at each other with some room between them.</summary>
    private static IEnumerable<(Branch Left, Branch Right)> LevelPairs(Tree left, Tree right) =>
        from a in left.Branches
        where a.Side > 0
        from b in right.Branches
        where b.Side < 0 && b.Row == a.Row && b.Left >= a.Right + 2f
        select (a, b);

    /// <summary>Planks from the tip of one branch to the tip of another. A long bridge hangs a little.</summary>
    private static void AddBridge(PlaceSite site, Branch left, Branch right)
    {
        var (from, to) = ((int)MathF.Ceiling(left.Right - 0.5f), (int)MathF.Floor(right.Left + 0.5f) - 1);
        var slack = Math.Min(3, (to - from + 1) / 8);
        for (var x = from; x <= to; x++)
        {
            var sag = Math.Min(slack, Math.Min(x - from, to - x) / 3);
            site.Canvas.Planks(x, x, left.Row - 1 - sag, site.Tiles.Ground);
        }
    }

    /// <summary>Planks between two columns, except where a branch in the same row is the floor already.</summary>
    private static void AddPlatform(PlaceSite site, List<Tree> trees, int from, int to, int row)
    {
        var branches = trees.SelectMany(tree => tree.Branches).Where(branch => branch.Row == row).ToArray();
        for (var x = from; x <= to; x++)
        {
            if (!Array.Exists(branches, branch => MathF.Min(branch.Right, x + 1f) - MathF.Max(branch.Left, x) >= 0.5f))
            {
                site.Canvas.Planks(x, x, row - 1, site.Tiles.Ground);
            }
        }
    }
}
