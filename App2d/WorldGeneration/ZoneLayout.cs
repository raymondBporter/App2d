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

/// <summary>
/// Which places a zone has and where. They lie in two rows that overlap freely: what stands on the ground, and the caves below.
/// A way down is in both.
/// </summary>
internal sealed record ZoneLayout(ImmutableArray<Site> Sites, ImmutableArray<CaveStretch> Stretches)
{
    /// <summary>The ground this close to the start of the world is gentle.</summary>
    public const int GentleStart = 90;
    /// <summary>The rock at either end of the world.</summary>
    public const int EndWall = 6;
    /// <summary>A way stands so far from the sides of its zone that the zones beside it need not know of it.</summary>
    private const int NearestWay = 90, FarthestWay = 250;
    private const int GateMargin = 14;
    private static readonly Interval<int> RouteLength = Interval<int>.Create(10, 24), GroundGap = Interval<int>.Create(8, 28);

    public static ZoneLayout Create(ZonePlan zone, Gate leftGate, Gate rightGate, Random random)
    {
        var (first, last) = (zone.Left, zone.Left + zone.Width - 1);
        var choices = Recipes.Require(zone.Recipe).Places.Select(choice => (Place: Place.Require(choice.Place), choice.Weight)).ToArray();
        var waysDown = ChooseWays([.. choices.Where(choice => choice.Place.WayDirection == -1)], first, last, random);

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
        var groundChoices = choices.Where(choice => choice.Place.IsOnGround && choice.Place.WayDirection == 0).ToArray();
        for (var i = 0; i <= waysDown.Count; i++)
        {
            var from = i == 0 ? first + GateMargin : waysDown[i - 1].Right + 1;
            var to = i == waysDown.Count ? last - GateMargin : waysDown[i].Left - 1;
            sites.AddRange(Fill(groundChoices, from, to, GroundGap, random, IsAllowed));
        }

        return new([.. sites], stretches.ToImmutable());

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
            (place.KeepsGround || zone.Index != 0 || x >= first + GentleStart + 3);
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

    /// <summary>One way in the middle that serves the whole zone, or one for each half, of two kinds.</summary>
    private static List<Site> ChooseWays((Place Place, int Weight)[] choices, int first, int last, Random random)
    {
        var middle = (first + last) / 2;
        if (random.Next(3) == 0 && ChooseIn(choices, Math.Max(first + NearestWay, last - FarthestWay), Math.Min(first + FarthestWay, last - NearestWay), random) is { } only)
        {
            return [only];
        }

        const int Apart = 30;
        var left = ChooseIn(choices, first + NearestWay, Math.Min(first + FarthestWay, middle - Apart), random);
        var right = ChooseIn([.. choices.Where(choice => choice.Place != left?.Place)], Math.Max(last - FarthestWay, middle + Apart), last - NearestWay, random);
        return left is { } one && right is { } other ? [one, other] : throw new InvalidOperationException("A recipe needs two kinds of way down that fit into 40 columns.");
    }

    private static Site? ChooseIn((Place Place, int Weight)[] choices, int from, int to, Random random)
    {
        if (Pick(choices.Where(choice => choice.Place.Width.Min <= to - from + 1), random) is not { } place)
        {
            return null;
        }

        var width = random.Next(place.Width.Min, Math.Min(place.Width.Max, to - from + 1) + 1);
        return new(place, random.Next(place.Shapes), random.Next(from, to - width + 2), width);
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
