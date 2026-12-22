using App2d.Core.Validation;
using App2d.WorldGeneration.Places;
using System.Collections.Immutable;

namespace App2d.WorldGeneration;

/// <summary>A place and the columns it gets.</summary>
internal readonly record struct Site(Place Place, int Shape, int Left, int Width)
{
    public int Right => Left + Width - 1;
}

/// <summary>Caves that routes join from left to right, as places in the layout's list, and whether they go on through a gate.</summary>
internal readonly record struct CaveStretch(ImmutableArray<int> Sites, bool FromLeftGate, bool ToRightGate);

/// <summary>Planks high above the ground from one place to the next, as places in the layout's list. Null is the gate at that side.</summary>
internal readonly record struct Bridge(int? From, int? To);

/// <summary>
/// Which places a zone has and where. They lie in two rows that overlap freely: what stands on the ground, and the caves below.
/// A way down is in both.
/// </summary>
internal sealed record ZoneLayout(ImmutableArray<Site> Sites, ImmutableArray<CaveStretch> Stretches, ImmutableArray<Bridge> Bridges)
{
    /// <summary>The ground this close to the start of the world is gentle.</summary>
    public const int GentleStart = 90;
    /// <summary>The rock at either end of the world.</summary>
    public const int EndWall = 6;
    /// <summary>A way down stands so far from the sides of its zone that the zones beside it need not know of it.</summary>
    private const int NearestWay = 90;
    /// <summary>From no spot on the ground is it farther than this to a way up or a way down.</summary>
    private const int FarthestWay = 250;
    private const int GateMargin = 14;
    /// <summary>The start of the world has open sky above it.</summary>
    private const int OpenStart = 40;
    /// <summary>How far a high gate is from the place that its bridge leads to.</summary>
    private static readonly Interval<int> HighGateBridge = Interval<int>.Create(26, 56);
    private static readonly Interval<int> BridgeLength = Interval<int>.Create(8, 44);
    private static readonly Interval<int> RouteLength = Interval<int>.Create(10, 24), GroundGap = Interval<int>.Create(8, 28);

    public static ZoneLayout Create(ulong seed, ZonePlan zone, Gate leftGate, Gate rightGate, Random random)
    {
        var (first, last) = (zone.Left, zone.Left + zone.Width - 1);
        var choices = Recipes.Require(zone.Recipe).Places.Select(choice => (Place: Place.Require(choice.Place), choice.Weight)).ToArray();
        var (waysDown, waysUp) = ChooseWays(seed, choices, zone, leftGate, rightGate, random);

        // The caves beside each way down, the first of them on its left. They reach a gate where a cave crosses it.
        var isOpen = new bool[waysDown.Count + 1];
        for (var i = 0; i < isOpen.Length; i++)
        {
            isOpen[i] = i == 0 ? leftGate.Cave is not null || random.Next(3) == 0
                : i == waysDown.Count ? rightGate.Cave is not null || random.Next(3) == 0
                : random.Next(4) > 0;
        }

        for (var i = 0; i < waysDown.Count; i++)
        {
            isOpen[i + 1] |= !isOpen[i];
        }

        var caveChoices = choices.Where(choice => choice.Place.Level == PlaceLevel.Down && !choice.Place.IsOnGround).ToArray();
        var sites = new List<Site>();
        var stretches = ImmutableArray.CreateBuilder<CaveStretch>();
        var stretch = ImmutableArray.CreateBuilder<int>();
        for (var i = 0; i < isOpen.Length; i++)
        {
            if (isOpen[i])
            {
                var (from, to) = (i == 0 ? first : waysDown[i - 1].Right + 1, i == waysDown.Count ? last : waysDown[i].Left - 1);
                // Caves that go to no gate end somewhere in the rock.
                from = i == 0 && leftGate.Cave is null ? Math.Max(from + GateMargin, to - random.Next(70, 140)) : from;
                to = i == waysDown.Count && rightGate.Cave is null ? Math.Min(to - GateMargin, from + random.Next(70, 140)) : to;
                foreach (var site in Fill(caveChoices, from, to, RouteLength, random, (_, _) => true))
                {
                    Add(site);
                }
            }
            else if (stretch.Count > 0)
            {
                EndStretch(false);
            }

            if (i < waysDown.Count)
            {
                Add(waysDown[i]);
            }
        }

        EndStretch(rightGate.Cave is not null);

        var deep = sites.ToArray();
        Site[] ways = [.. waysDown.Concat(waysUp).OrderBy(site => site.Left)];
        sites.AddRange(waysUp);
        var groundChoices = choices.Where(choice => choice.Place.IsOnGround && choice.Place.WayDirection != -1).ToArray();
        for (var i = 0; i <= ways.Length; i++)
        {
            var from = i == 0 ? first + GateMargin : ways[i - 1].Right + 1;
            var to = i == ways.Length ? last - GateMargin : ways[i].Left - 1;
            sites.AddRange(Fill(groundChoices, from, to, GroundGap, random, IsAllowed));
        }

        VaryShapes(sites, random);
        return new([.. sites], stretches.ToImmutable(), ChooseBridges(sites, leftGate.High is not null, rightGate.High is not null, random));

        void Add(Site site)
        {
            stretch.Add(sites.Count);
            sites.Add(site);
        }

        void EndStretch(bool toRightGate)
        {
            stretches.Add(new(stretch.ToImmutable(), stretches.Count == 0 && isOpen[0] && leftGate.Cave is not null, toRightGate));
            stretch.Clear();
        }

        // A burrow needs the rock below it, and the first steps in the world are easy.
        bool IsAllowed(Place place, int x) =>
            (place.Level != PlaceLevel.Down || !deep.Any(site => site.Place is not Tunnel && site.Left <= x + place.Width.Max && site.Right >= x)) &&
            (place.KeepsGround || zone.Index != 0 || x >= first + GentleStart + 3) &&
            (place.Level != PlaceLevel.Up || zone.Index != 0 || x >= first + OpenStart);
    }

    /// <summary>The place that holds a spot, or else the nearest one. Below the ground that is a cave if there is one.</summary>
    public int FindSite(Vector2i spot, bool isBelowGround)
    {
        var (best, shortest) = (0, int.MaxValue);
        for (var i = 0; i < Sites.Length; i++)
        {
            var site = Sites[i];
            var distance = 2 * Math.Max(0, Math.Max(site.Left - spot.X, spot.X - site.Right));
            distance += (site.Place.Level == PlaceLevel.Down) == isBelowGround ? 0 : 1;
            if (distance < shortest)
            {
                (best, shortest) = (i, distance);
            }
        }

        return best;
    }

    /// <summary>
    /// The ways down and up, which share the ground. In each direction there is one in the middle that serves the whole zone, or
    /// one for each half. Two ways down are of two kinds. One way up is of the kind that the recipe favours, because a mountain
    /// seldom fits in later, and a mountain range needs one.
    /// </summary>
    private static (List<Site> Down, List<Site> Up) ChooseWays(ulong seed, (Place Place, int Weight)[] choices, ZonePlan zone, Gate leftGate, Gate rightGate, Random random)
    {
        const int Tries = 200, Apart = 30;
        var (first, last) = (zone.Left, zone.Left + zone.Width - 1);
        var (down, up) = (choices.Where(choice => choice.Place.WayDirection == -1).ToArray(), choices.Where(choice => choice.Place.WayDirection == 1).ToArray());
        var favourite = up.MaxBy(choice => choice.Weight).Place;
        for (var i = 0; i < Tries; i++)
        {
            Slot?[] below = random.Next(3) == 0
                ? [ChooseIn(down, Math.Max(first + NearestWay, last - FarthestWay), Math.Min(first + FarthestWay, last - NearestWay))]
                : [ChooseIn(down, first + NearestWay, Math.Min(first + FarthestWay, ((first + last) / 2) - Apart)), ChooseIn(down, Math.Max(last - FarthestWay, ((first + last) / 2) + Apart), last - NearestWay)];
            Slot?[] above = leftGate.High is null && rightGate.High is null && random.Next(3) == 0
                ? [ChooseIn(up, last - FarthestWay, first + FarthestWay)]
                : [LeftWayUp(), RightWayUp()];
            Slot[] slots = [.. below.Concat(above).OfType<Slot>()];
            if (slots.Length < below.Length + above.Length || (below.Length == 2 && below[0]?.Place == below[1]?.Place) || !Array.Exists(above, slot => slot?.Place == favourite))
            {
                continue;
            }

            // Ways of one direction stay in their order. Those of the other stand anywhere between them.
            var isUp = Enumerable.Range(0, slots.Length).Select(slot => slot >= below.Length).ToArray();
            random.Shuffle(isUp);
            var (nextDown, nextUp) = (0, below.Length);
            if (Arrange([.. isUp.Select(isWayUp => slots[isWayUp ? nextUp++ : nextDown++])], random) is { } sites)
            {
                return ([.. sites.Where(site => site.Place.WayDirection == -1)], [.. sites.Where(site => site.Place.WayDirection == 1)]);
            }
        }

        throw new WorldGenerationException(seed, zone.Index, new(first, leftGate.Ground), $"The recipe '{zone.Recipe}' has no ways up and down that fit into {zone.Width} columns.");

        // A bridge leads from a high gate to the way beside it, so that one stands near.
        Slot? LeftWayUp() => leftGate.High is null
            ? ChooseIn(up, first + (zone.Index == 0 ? OpenStart : GateMargin + GroundGap.Min), first + FarthestWay)
            : ChooseIn(up, first + HighGateBridge.Min, first + FarthestWay) is { } slot ? slot with { MostLeft = first + HighGateBridge.Max } : null;

        Slot? RightWayUp() => rightGate.High is null
            ? ChooseIn(up, last - FarthestWay, last - GateMargin - GroundGap.Min)
            : ChooseIn(up, last - FarthestWay, last - HighGateBridge.Min) is { } slot ? slot with { LeastRight = last - HighGateBridge.Max } : null;

        Slot? ChooseIn((Place Place, int Weight)[] places, int from, int to) =>
            Pick(places.Where(choice => choice.Place.Width.Min <= to - from + 1), random) is { } place ? new(place, from, to, to, from) : null;
    }

    /// <summary>A place that must stand between two columns, begin no later than a third, and end no sooner than a fourth.</summary>
    private readonly record struct Slot(Place Place, int From, int To, int MostLeft, int LeastRight)
    {
        public int FirstLeft(int width) => Math.Max(From, LeastRight - width + 1);

        public int LastLeft(int width) => Math.Min(To - width + 1, MostLeft);
    }

    /// <summary>Gives places that follow each other their columns, or null when they do not fit.</summary>
    private static List<Site>? Arrange(Slot[] slots, Random random)
    {
        var widths = slots.Select(slot => slot.Place.Width.Min).ToArray();
        if (LastLefts() is null)
        {
            return null;
        }

        // Each in turn may take what the others leave.
        var turns = Enumerable.Range(0, slots.Length).ToArray();
        random.Shuffle(turns);
        foreach (var i in turns)
        {
            var width = slots[i].Place.Width;
            do
            {
                widths[i]++;
            }
            while (widths[i] <= width.Max && LastLefts() is not null);
            widths[i] = random.Next(width.Min, widths[i]);
        }

        var (sites, lefts, from) = (new List<Site>(), LastLefts()!, int.MinValue);
        for (var i = 0; i < slots.Length; i++)
        {
            var left = random.Next(Math.Max(from, slots[i].FirstLeft(widths[i])), lefts[i] + 1);
            sites.Add(new(slots[i].Place, random.Next(slots[i].Place.Shapes), left, widths[i]));
            from = left + widths[i] + GroundGap.Min;
        }

        return sites;

        // The last column in which each may begin, or null when one that begins as soon as it can is too late.
        int[]? LastLefts()
        {
            var last = new int[slots.Length];
            for (var i = slots.Length - 1; i >= 0; i--)
            {
                last[i] = Math.Min(slots[i].LastLeft(widths[i]), i == slots.Length - 1 ? int.MaxValue : last[i + 1] - GroundGap.Min - widths[i]);
            }

            var next = int.MinValue;
            for (var i = 0; i < slots.Length; i++)
            {
                var left = Math.Max(next, slots[i].FirstLeft(widths[i]));
                if (left > last[i])
                {
                    return null;
                }

                next = left + widths[i] + GroundGap.Min;
            }

            return last;
        }
    }

    /// <summary>Gives places above the ground another shape than the last one of their kind.</summary>
    private static void VaryShapes(List<Site> sites, Random random)
    {
        var shapes = new Dictionary<Place, int>();
        foreach (var (index, site) in sites.Index().Where(site => site.Item.Place.Level == PlaceLevel.Up).OrderBy(site => site.Item.Left).ToArray())
        {
            var shape = shapes.TryGetValue(site.Place, out var last) && site.Place.Shapes > 1 ? (last + random.Next(1, site.Place.Shapes)) % site.Place.Shapes : site.Shape;
            shapes[site.Place] = shape;
            sites[index] = site with { Shape = shape };
        }
    }

    /// <summary>Bridges from the high gates to the places beside them, and between most places that are near enough to each other.</summary>
    private static ImmutableArray<Bridge> ChooseBridges(List<Site> sites, bool fromLeftGate, bool toRightGate, Random random)
    {
        var high = sites.Index().Where(site => site.Item.Place.Level == PlaceLevel.Up).OrderBy(site => site.Item.Left).ToArray();
        var bridges = ImmutableArray.CreateBuilder<Bridge>();
        if (fromLeftGate)
        {
            bridges.Add(new(null, high[0].Index));
        }

        foreach (var (left, right) in high.Zip(high.Skip(1)))
        {
            if (BridgeLength.Contains(right.Item.Left - left.Item.Right - 1) && random.Next(4) > 0)
            {
                bridges.Add(new(left.Index, right.Index));
            }
        }

        if (toRightGate)
        {
            bridges.Add(new(high[^1].Index, null));
        }

        return bridges.ToImmutable();
    }

    /// <summary>Lines up places from one column to another with gaps between them, never two of a kind in a row.</summary>
    private static List<Site> Fill((Place Place, int Weight)[] choices, int from, int to, Interval<int> gap, Random random, Func<Place, int, bool> isAllowed)
    {
        var sites = new List<Site>();
        var x = from + random.Next(gap.Min, gap.Max + 1);
        while (x < to)
        {
            var last = sites.Count > 0 ? sites[^1].Place : null;
            var room = to - gap.Min - x + 1;
            if (Pick(choices.Where(choice => choice.Place != last && choice.Place.Width.Min <= room && isAllowed(choice.Place, x)), random) is not { } place)
            {
                x += gap.Min;
                continue;
            }

            var width = random.Next(place.Width.Min, Math.Min(place.Width.Max, room) + 1);
            sites.Add(new(place, random.Next(place.Shapes), x, width));
            x += width + random.Next(gap.Min, gap.Max + 1);
        }

        return sites;
    }

    private static Place? Pick(IEnumerable<(Place Place, int Weight)> choices, Random random)
    {
        var left = choices.ToArray();
        if (left.Length == 0)
        {
            return null;
        }

        var ticket = random.Next(left.Sum(choice => Ensure.Positive(choice.Weight)));
        return left.First(choice => (ticket -= choice.Weight) < 0).Place;
    }
}
