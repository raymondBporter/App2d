using App2d.Core.Tiles;

namespace App2d.WorldGeneration.Places;

/// <summary>
/// A mountain. The ground route goes through it at ground height, and the climb goes over it. The shapes are one or two peaks
/// with ledges on both slopes, a table with cliffs on both sides, two halves with a gorge between them, and a long slope that
/// ends in an overhanging cliff. One to three galleries lie inside it, and most of them open in its sides.
/// </summary>
internal sealed class Mountain : Place
{
    /// <summary>The columns at each end in which planks lead up over the mouth of the tunnel.</summary>
    private const int Foot = 6;
    /// <summary>The first ledge is this high: the lowest passage, and enough rock to carry the ledge.</summary>
    private const int FirstLedge = RouteBuilder.LowestRoof + 3;
    /// <summary>How high the mountain is. Its rough top adds up to 3 rows.</summary>
    private const int Lowest = 36, Highest = 55;
    private const int LowestDeck = 22;
    /// <summary>The level ground below a cliff, and the ledge on top of it.</summary>
    private const int BelowCliff = 6, OnCliff = 2;
    /// <summary>How much rock a wall has from the floor of a gallery that opens in it to its top.</summary>
    private const int MouthCliff = 8;
    private const int DeckLedge = 4;
    /// <summary>A gallery is at least this far above the ground, and above a gallery below it.</summary>
    private const int GalleryGap = 12;
    /// <summary>A shorter gallery has no room for a shaft between its ends. One that is open at both of them needs none.</summary>
    private const int ShortestGallery = 16, ShortestPassage = 8;
    /// <summary>The low part of a gallery behind its mouth, and the rock that a window goes through.</summary>
    private const int Entrance = 6, WindowWall = 2;
    /// <summary>The columns that a climb takes up: planks at one side and the other in turn, a ladder, or a lift with planks beside it.</summary>
    private const int ClimbWidth = 5;

    public override string Id => "mountain";
    public override PlaceLevel Level => PlaceLevel.Up;
    public override Interval<int> Width => Interval<int>.Create(100, 160);
    public override int Shapes => 4;
    public override bool KeepsGround => true;
    public override int WayDirection => 1;
    public override int? LevelEnds => Foot + BelowCliff;
    public override Interval<int> DeckRise(int width) => Interval<int>.Create(LowestDeck, LowestDeck + 4 + ((width - Width.Min) / 3));

    public override void Build(PlaceSite site)
    {
        var rock = new Massif(site) { WantsLift = site.Chance(0.33f) };
        switch (site.Shape)
        {
            case 0: BuildPeaks(rock); break;
            case 1: BuildTable(rock); break;
            case 2: BuildSplit(rock); break;
            default: BuildLeaning(rock); break;
        }

        AddDecks(rock);
        AddFeet(rock);
        foreach (var cliff in rock.Cliffs)
        {
            ClimbCliff(rock, cliff);
        }

        site.AddHighDoorways();
        site.AddWay(site.Left + (Foot / 2), 1);
        site.AddWay(site.Right - (Foot / 2), 1);
    }

    /// <summary>A level stretch of a slope, and the cliff at its end if there is one. What is only there for looks gives way where columns are short.</summary>
    private readonly record struct Ledge(int Row, int Width, int Cliff = 0, bool IsSpare = false)
    {
        public int Columns => Width + (Cliff > 0 ? OnCliff : 0);

        public int Top => Row + Cliff;
    }

    /// <summary>One side of the mountain from its foot to the top, as a floor row for each column, and the ledges with cliffs by the column of their wall.</summary>
    private sealed record Slope(int[] Rows, List<(int Column, Ledge Ledge)> Cliffs);

    /// <summary>
    /// A wall with a floor below it and one on top of it. Outward (-1 is left) is where the climb goes up before it. Where the
    /// cliff hangs over, there is nothing beside the climb.
    /// </summary>
    private readonly record struct Cliff(int X, int Low, int High, int Outward, bool HangsOver = false)
    {
        /// <summary>The first of the columns in which the climb before the wall goes up.</summary>
        public int ClimbLeft => Outward < 0 ? X - ClimbWidth : X + 1;

        /// <summary>Whether that climb is in some columns, or right beside them, and somewhere below a floor.</summary>
        public bool ClimbsBelow(int from, int to, int floor) => to >= ClimbLeft && from < ClimbLeft + ClimbWidth && floor > Low;
    }

    /// <summary>How a gallery ends: in the rock, at a window beside it, or open.</summary>
    private enum End { Rock, Window, Mouth }

    /// <summary>A passage through the rock that is still to be dug.</summary>
    private readonly record struct Gallery(int Row, int Left, int Right, End AtLeft, End AtRight)
    {
        public bool GoesThrough => AtLeft == End.Mouth && AtRight == End.Mouth;

        public bool HasRoom => Right - Left + 1 >= (GoesThrough ? ShortestPassage : ShortestGallery);
    }

    /// <summary>A floor in the mountain or on it, column by column. The row is about where it lies.</summary>
    private sealed record Passage(int Left, int Row, int[] Floors)
    {
        public int Right => Left + Floors.Length - 1;

        public int[] Between(int from, int to) => Floors[(from - Left)..(to - Left + 1)];
    }

    /// <summary>The rock between the two feet, in the world's columns, and what is built into it.</summary>
    private sealed class Massif(PlaceSite site)
    {
        private int[] _tops = [];

        public PlaceSite Site { get; } = site;
        public int Left { get; } = site.Left + Foot;
        public int Right { get; } = site.Right - Foot;
        public int Count => Right - Left + 1;
        /// <summary>The highest ground below it.</summary>
        public int Ground { get; } = Enumerable.Range(site.Left, site.Width).Max(site.GroundAt);
        /// <summary>How far above the ground bridges arrive, or 0 without any.</summary>
        public int DeckRise => Site.Deck.AtLeft || Site.Deck.AtRight ? Site.Deck.Row - Ground : 0;
        /// <summary>The walls that have a climb before them.</summary>
        public List<Cliff> Cliffs { get; } = [];
        /// <summary>The first column inside each mouth of a gallery, and the gallery's row.</summary>
        public List<(int X, int Row)> Mouths { get; } = [];
        public List<Passage> Passages { get; } = [];
        public List<int> Shafts { get; } = [];
        /// <summary>The first climb with enough room becomes a lift.</summary>
        public bool WantsLift { get; set; }

        /// <summary>The top of the rock, or the ground where there is none.</summary>
        public int TopAt(int x) => _tops[Math.Clamp(x, Left, Right) - Left];

        public int FirstRow(int side) => Site.GroundAt(side < 0 ? Site.Left : Site.Right) + FirstLedge;

        public bool HasBridge(int side) => side < 0 ? Site.Deck.AtLeft : Site.Deck.AtRight;

        /// <summary>The lowest top that leaves enough rock over the tunnel, also where the ground below rises.</summary>
        public int LowestTop(int x)
        {
            // The roof of the tunnel in the columns beside this one counts too, or the rock over it would meet only at corners
            // where the ground is steep.
            int[] floors = [.. Enumerable.Range(x - 4, 9).Select(column => Site.GroundAt(Math.Clamp(column, Left, Right)))];
            return Enumerable.Range(3, 3).Max(column => RouteBuilder.RoofAt(floors, new int[floors.Length], column)) + 2;
        }

        /// <summary>Draws the rock from the left slope to the right one. A row of 0 between them leaves the ground open to the sky.</summary>
        public void Raise(Slope left, int[] middle, Slope right)
        {
            int[] rows = [.. left.Rows, .. middle, .. right.Rows.Reverse()];
            _tops = [.. rows.Select((row, i) => row == 0 ? Site.GroundAt(Left + i) : Math.Max(row, LowestTop(Left + i)))];
            Cliffs.AddRange(left.Cliffs.Select(cliff => new Cliff(Left + cliff.Column, cliff.Ledge.Row, cliff.Ledge.Top, -1)));
            Cliffs.AddRange(right.Cliffs.Select(cliff => new Cliff(Right - cliff.Column, cliff.Ledge.Row, cliff.Ledge.Top, 1)));
            Fill();
        }

        /// <summary>The stretches of rock that the ground route goes through.</summary>
        public IEnumerable<(int Left, int Right)> Stretches()
        {
            for (var x = Left; x <= Right; x++)
            {
                var from = x;
                while (x <= Right && TopAt(x) > Site.GroundAt(x))
                {
                    x++;
                }

                if (x > from)
                {
                    yield return (from, x - 1);
                }
            }
        }

        /// <summary>The lowest that the outside of the mountain is near a column, so that a room there has rock on all sides.</summary>
        public int Surface(int x) => Enumerable.Range(x - 3, 7).Min(TopAt);

        /// <summary>The wall at one side in which a gallery in this row can open.</summary>
        public Cliff? WallAt(int row, int side) => Cliffs.Where(cliff => cliff.Outward == side && cliff.Low == row && cliff.High >= row + MouthCliff).Select(cliff => (Cliff?)cliff).FirstOrDefault();

        /// <summary>How far a gallery can go in one direction with rock around it.</summary>
        public int Extend(int from, int direction, int row, int longest)
        {
            const int EndWall = 4;
            var x = from;
            while (Math.Abs(x - from) < longest && TopAt(x + (direction * (EndWall + 1))) >= row + MouthCliff)
            {
                x += direction;
            }

            return x;
        }

        /// <summary>The highest passage below a row that touches some columns, or null when it does not go on through all of them.</summary>
        public Passage? Below(int row, int from, int to)
        {
            var below = Passages.Where(passage => passage.Row < row && passage.Left <= to && passage.Right >= from).MaxBy(passage => passage.Row);
            return below is not null && below.Left <= from && below.Right >= to ? below : null;
        }

        /// <summary>Bare rock, with soil on the lower ledges. Below the ground the rock goes on, so that the tunnel has no earth in it. A gorge has some.</summary>
        private void Fill()
        {
            const int Deepest = 18, GorgeSoil = 3;
            var (soil, line) = (WorldSeeds.Waves(Site.Random, Count, 5f), Ground + ((_tops.Max() - Ground) / 2));
            for (var i = 0; i < Count; i++)
            {
                var (x, floor, top) = (Left + i, Site.GroundAt(Left + i), _tops[i]);
                Site.Canvas.Rock(x, floor - Math.Min(Deepest, 1 + Math.Min(i, Count - 1 - i)), x, top - 1, Site.Tiles.Wall);
                var depth = top == floor ? GorgeSoil : (int)MathF.Round(2.2f + (1.5f * soil[i]) - Math.Max(0f, (top - line) / 4f));
                if (depth > 0)
                {
                    Site.Canvas.Rock(x, top - depth, x, top - 1, Site.Tiles.Ground);
                }
            }
        }
    }

    /// <summary>
    /// A summit, or two with a saddle between them. The main gallery opens in one slope or in both, and there may be a chamber
    /// below it and one above it.
    /// </summary>
    private static void BuildPeaks(Massif rock)
    {
        const int AboveMouth = MouthCliff + 5;
        var (site, ground, deck) = (rock.Site, rock.Ground, rock.DeckRise);
        var isMouthAtDeck = deck is > 0 and <= LowestDeck + 4;
        var lowest = Math.Max(Lowest, deck + (isMouthAtDeck ? AboveMouth : 4));
        var (height, lift) = (site.Between(Math.Max(44, lowest), Highest), site.Between(-3, 3));
        var (mouthAtLeft, both, cliffs) = (site.Chance(0.5f), site.Chance(0.5f), site.Chance(0.8f));
        var (summit, saddle) = (site.Between(7, 13), rock.Count > 110 && site.Chance(0.6f) ? site.Between(7, 12) : 0);
        var (lowLeft, lowRight) = (rock.FirstRow(-1), rock.FirstRow(1));
        int row;
        while (true)
        {
            // The gallery is half way up. A bridge arrives right at its mouth, or else well above it.
            var top = ground + height;
            row = ground + (height / 2) + lift - 2;
            row = deck == 0 ? row : isMouthAtDeck ? site.Deck.Row : Math.Min(row, site.Deck.Row - AboveMouth);
            var topRight = saddle > 0 ? Math.Max(Math.Max(ground + lowest, row + AboveMouth), top - site.Between(2, 6)) : top;
            var left = Ledges(site, lowLeft, top, mouthAtLeft || both ? row : null, site.Deck.AtLeft, cliffs);
            var right = Ledges(site, lowRight, topRight, !mouthAtLeft || both ? row : null, site.Deck.AtRight, cliffs);
            var peak = saddle == 0 ? Crown(site, top, summit, Interval<int>.Create(2, 4)) : Twins(site, top, topRight, Math.Max(topRight - saddle, row + AboveMouth));
            var (needLeft, needRight) = (Needed(left, lowLeft, top), Needed(right, lowRight, topRight));
            var spare = rock.Count - peak.Length - needLeft - needRight;
            if (spare >= 0)
            {
                var toLeft = (int)(spare * site.Random.NextFloat(0.25f, 0.75f));
                rock.Raise(BuildSlope(site, left, lowLeft, top, needLeft + toLeft), peak, BuildSlope(site, right, lowRight, topRight, needRight + spare - toLeft));
                break;
            }

            // What does not fit is left out, first of all some of the height. In the end a slope begins higher above its foot.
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
            else if (needLeft >= needRight)
            {
                lowLeft++;
            }
            else
            {
                lowRight++;
            }
        }

        var (leftWall, rightWall) = (rock.WallAt(row, -1), rock.WallAt(row, 1));
        var longest = site.Between(28, 44);
        var main = new Gallery(row,
            leftWall?.X ?? rock.Extend(rightWall!.Value.X, -1, row, longest),
            rightWall?.X ?? rock.Extend(leftWall!.Value.X, 1, row, longest),
            leftWall is null ? End.Rock : End.Mouth, rightWall is null ? End.Rock : End.Mouth);
        var galleries = new List<Gallery> { main };
        if (row - ground >= 2 * GalleryGap && site.Chance(0.7f))
        {
            AddChamber(rock, galleries, site.Between(ground + GalleryGap, row - GalleryGap), rock.Left, rock.Right);
        }

        if (site.Chance(0.7f))
        {
            AddChamber(rock, galleries, row + GalleryGap + site.Between(0, 2), main.Left, main.Right);
        }

        Dig(rock, galleries);
    }

    /// <summary>
    /// Steep cliffs, which stand back a little from shelf to shelf, and a broad top to run on. Galleries behind the cliffs open on
    /// balconies and in windows, and a shaft may lead from the highest one out onto the top.
    /// </summary>
    private static void BuildTable(Massif rock)
    {
        const int LeastSide = 18;
        var (site, ground, count) = (rock.Site, rock.Ground, rock.Count);
        var lowest = Math.Max(38, rock.DeckRise + MouthCliff + 1);
        var top = ground + site.Between(lowest, Math.Max(lowest, 50));
        var width = Math.Min((int)(count * site.Random.NextFloat(0.4f, 0.75f)), count - (2 * LeastSide));
        var toLeft = Math.Clamp((int)((count - width) * site.Random.NextFloat(0.3f, 0.7f)), LeastSide, count - width - LeastSide);

        // Each gallery opens at one side, in turn, and at the other one if it gets that far. A bridge leads to a mouth.
        var fromLeft = site.Chance(0.5f);
        var levels = Levels(site, ground + GalleryGap, top - MouthCliff - 2).Select(row =>
        {
            fromLeft = !fromLeft;
            var hasBridge = rock.DeckRise > 0 && row == site.Deck.Row;
            return (Row: row, OpensLeft: hasBridge ? site.Deck.AtLeft : fromLeft, OpensRight: hasBridge ? site.Deck.AtRight : !fromLeft, HasFarWall: site.Chance(0.7f));
        }).ToArray();
        var left = Side(rock.FirstRow(-1), [.. levels.Where(level => level.OpensLeft || level.HasFarWall).Select(level => level.Row)], toLeft);
        var right = Side(rock.FirstRow(1), [.. levels.Where(level => level.OpensRight || level.HasFarWall).Select(level => level.Row)], count - width - toLeft);
        rock.Raise(left, Crown(site, top, width, Interval<int>.Create(5, 11)), right);

        Gallery[] galleries = [.. levels.Select(level =>
        {
            var length = site.Between(24, 52);
            var (leftWall, rightWall) = (rock.WallAt(level.Row, -1), rock.WallAt(level.Row, 1));
            var (from, atLeft) = level.OpensLeft ? (leftWall!.Value.X, End.Mouth) : FarEnd(rock.Extend(rightWall!.Value.X, -1, level.Row, length), leftWall);
            var (to, atRight) = level.OpensRight ? (rightWall!.Value.X, End.Mouth) : FarEnd(rock.Extend(from, 1, level.Row, length), rightWall);
            return new Gallery(level.Row, from, to, atLeft, atRight);
        })];
        Dig(rock, galleries);
        if (site.Chance(0.65f))
        {
            OpenTop(rock, galleries[^1], rock.Left + left.Rows.Length, width, top);
        }

        // Short walls from the foot to the top, with a shelf at each row in which a gallery opens, and some more where a wall is high.
        Slope Side(int low, int[] mouths, int columns)
        {
            const int Widest = 6;
            var foot = Math.Min(low + site.Between(0, 7), mouths.Append(top).Min() - 4);
            var spare = columns - (2 * OnCliff) - BelowCliff - (OnCliff * mouths.Length);
            foot = Needed(foot - low) > spare ? low : foot;
            spare -= Needed(foot - low);
            List<int> rows = [foot, .. mouths, top];
            for (; spare >= OnCliff; spare -= OnCliff)
            {
                var highest = Enumerable.Range(1, rows.Count - 1).MaxBy(i => rows[i] - rows[i - 1]);
                if (rows[highest] - rows[highest - 1] < 2 * MouthCliff)
                {
                    break;
                }

                rows.Insert(highest, site.Between(rows[highest - 1] + MouthCliff, rows[highest] - MouthCliff));
            }

            var ledges = new List<Ledge> { new(foot, BelowCliff, rows[1] - foot) };
            for (var i = 1; i < rows.Count - 1; i++)
            {
                var wide = site.Chance(0.4f) ? site.Between(0, Math.Min(Widest, spare)) : 0;
                ledges.Add(new(rows[i], wide, rows[i + 1] - rows[i]));
                spare -= wide;
            }

            return BuildSlope(site, ledges, low, top, columns);
        }

        // A gallery that comes near the wall at its other end opens there too, or has a window in it.
        (int X, End End) FarEnd(int x, Cliff? wall) => wall is not { } near || Math.Abs(near.X - x) > 9 ? (x, End.Rock)
            : site.Chance(0.4f) ? (near.X, End.Mouth)
            : (near.X - (near.Outward * WindowWall), End.Window);
    }

    /// <summary>Leads from a gallery out onto the top of a table. The climb outside may then end where the gallery opens.</summary>
    private static void OpenTop(Massif rock, Gallery highest, int left, int width, int top)
    {
        // Between the shaft and an open end of the gallery stays enough rock to look like the top of a mountain.
        const int Roof = 12;
        var crown = new Passage(left, top, [.. Enumerable.Range(left, width).Select(rock.TopAt)]);
        var (from, to) = (highest.Left + (highest.AtLeft == End.Rock ? 0 : Roof), highest.Right - (highest.AtRight == End.Rock ? 0 : Roof));
        if (!AddShaft(rock, crown, Math.Max(left, from) + 2, Math.Min(crown.Right, to) - 2, isOpen: true))
        {
            return;
        }

        CaveTools.Bridge(rock.Site, left, crown.Floors);
        foreach (var (side, end) in new[] { (-1, highest.AtLeft), (1, highest.AtRight) })
        {
            if (end == End.Mouth && rock.Site.Chance(0.5f))
            {
                rock.Cliffs.RemoveAll(cliff => cliff.Outward == side && cliff.Low >= highest.Row);
            }
        }
    }

    /// <summary>
    /// Two halves of different heights. The ground route crosses the gorge between them under the open sky. Bridges hang across it
    /// at two or three heights, the highest from the top of the lower half to a gallery in the other one.
    /// </summary>
    private static void BuildSplit(Massif rock)
    {
        const int Shelf = 2, NarrowGorge = 10, NarrowTop = 5, AboveBridge = MouthCliff + 1;
        var (site, ground) = (rock.Site, rock.Ground);
        var (highSide, openSide) = (site.Chance(0.5f) ? -1 : 1, site.Chance(0.5f) ? -1 : 1);
        var least = Math.Max(28, rock.DeckRise);
        var (lower, first) = (ground + site.Between(least, Math.Max(40, least)), ground + site.Between(GalleryGap, rock.DeckRise > 0 ? Math.Min(16, rock.DeckRise - MouthCliff) : 16));
        var upper = Math.Max(lower + AboveBridge, ground + site.Between(44, Highest));
        List<int> levels = lower - first >= 2 * GalleryGap && site.Chance(0.6f) ? [first, site.Between(first + GalleryGap, lower - GalleryGap)] : [first];
        while (Need() > rock.Count)
        {
            if (upper > Math.Max(lower + AboveBridge, ground + Lowest))
            {
                upper--;
            }
            else if (levels.Count > 1)
            {
                levels.RemoveAt(1);
            }
            else if (lower > ground + least)
            {
                lower--;
            }
            else
            {
                break;
            }
        }

        var spare = Math.Max(0, rock.Count - Need());
        var gorge = NarrowGorge + site.Between(0, Math.Min(10, spare / 2));
        var (topLeft, topRight) = (NarrowTop + site.Between(0, Math.Min(9, spare / 4)), NarrowTop + site.Between(0, Math.Min(9, spare / 4)));
        var outside = rock.Count - gorge - topLeft - topRight - (Shelf * (RowsOf(-1).Length + RowsOf(1).Length));
        var (onLeft, onRight) = (LedgesOf(-1), LedgesOf(1));
        var toLeft = Math.Clamp(outside * Outside(-1) / (Outside(-1) + Outside(1)), Least(onLeft, TopOf(-1)), outside - Least(onRight, TopOf(1)));
        var (left, right) = (SlopeTo(site, onLeft, rock.FirstRow(-1), TopOf(-1), toLeft), SlopeTo(site, onRight, rock.FirstRow(1), TopOf(1), outside - toLeft));
        rock.Raise(left, [.. Crown(site, TopOf(-1), topLeft, Interval<int>.Create(2, 5)), .. Shelves(-1).Reverse(), .. new int[gorge], .. Shelves(1), .. Crown(site, TopOf(1), topRight, Interval<int>.Create(2, 5))], right);

        var gorgeLeft = rock.Left + left.Rows.Length + topLeft + Shelves(-1).Length;
        var galleries = new List<Gallery>();
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var (index, row) in RowsOf(side).Index())
            {
                var (wall, outer) = (WallX(side, index + 1), rock.WallAt(row, side));
                var (end, far) = outer is { } cliff ? (cliff.X, End.Mouth) : (rock.Extend(wall, side, row, site.Between(18, 34)), End.Rock);
                galleries.Add(side < 0 ? new(row, end, wall, far, End.Mouth) : new(row, wall, end, End.Mouth, far));
            }
        }

        // A gallery that goes right through a half is worth more than one that ends in the rock. Near the top it would leave only
        // a small cap in the air.
        const int LeastCap = 60, Opening = 6;
        int CapOf(Gallery gallery) => Enumerable.Range(gallery.Left, gallery.Right - gallery.Left + 1).Sum(x => rock.TopAt(x) - gallery.Row - Opening);
        var chosen = galleries.Where(gallery => gallery.HasRoom && (!gallery.GoesThrough || CapOf(gallery) >= LeastCap)).ToArray();
        site.Random.Shuffle(chosen);
        Dig(rock, chosen.OrderByDescending(gallery => gallery.GoesThrough).Take(site.Between(1, 3)));

        for (var index = 0; index <= levels.Count; index++)
        {
            HangBridge(site, WallX(-1, index) + 1, WallX(1, index) - 1, RowsOf(highSide)[index]);
        }

        foreach (var side in new[] { -1, 1 })
        {
            var rows = RowsOf(side);
            for (var index = 0; index <= rows.Length; index++)
            {
                // Where a bridge ends at bare rock, a climb goes on from it.
                var x = WallX(side, index);
                var isBlind = index > 0 && !rock.Mouths.Contains((x, rows[index - 1]));
                if (isBlind || site.Chance(index == 0 ? 0.6f : 0.25f))
                {
                    var low = index > 0 ? rows[index - 1] : Enumerable.Range(1, ClimbWidth).Min(i => rock.TopAt(x - (side * i)));
                    rock.Cliffs.Add(new(x, low, index < rows.Length ? rows[index] : TopOf(side), -side));
                }
            }
        }

        int TopOf(int side) => side == highSide ? upper : lower;

        // Where bridges end in the wall of a half, the lowest first.
        int[] RowsOf(int side) => side == highSide ? [.. levels, lower] : [.. levels];

        int[] Shelves(int side) => [.. RowsOf(side).SelectMany(row => Enumerable.Repeat(row, Shelf))];

        // The gorge gets wider with every shelf.
        int WallX(int side, int shelves) => (side < 0 ? gorgeLeft - 1 : gorgeLeft + gorge) + (side * Shelf * shelves);

        int Outside(int side) => OnCliff + Needed(TopOf(side) - rock.FirstRow(side)) + BelowCliff + OnCliff + DeckLedge;

        int Need() => Outside(-1) + Outside(1) + NarrowGorge + (2 * NarrowTop) + (Shelf * (RowsOf(-1).Length + RowsOf(1).Length));

        // One half always has a ledge in its outer slope where a passage from the gorge can come out. There is no passage where only
        // a small cap would be left above it.
        List<Ledge> LedgesOf(int side)
        {
            var (rows, isOpen) = (RowsOf(side), side == openSide);
            int? mouth = isOpen ? first : site.Chance(0.5f) ? rows[site.Random.Next(rows.Length)] : null;
            return Ledges(site, rock.FirstRow(side), TopOf(side), mouth, rock.HasBridge(side), site.Chance(0.6f), isMouthSpare: !isOpen);
        }
    }

    /// <summary>
    /// A long slope up to a lookout, and behind it a cliff that leans out over the ground route. The climb goes up before it from
    /// ledge to ledge, and galleries open on some of the ledges.
    /// </summary>
    private static void BuildLeaning(Massif rock)
    {
        var (site, ground) = (rock.Site, rock.Ground);
        var side = site.Deck.AtLeft == site.Deck.AtRight ? (site.Chance(0.5f) ? 1 : -1) : site.Deck.AtRight ? 1 : -1;
        var (room, width) = (site.Between(11, 15), site.Between(6, 14));
        var top = ground + site.Between(Math.Max(42, rock.DeckRise + MouthCliff + 1), Highest);
        var face = side > 0 ? rock.Right - room : rock.Left + room;
        var foot = Math.Max(rock.FirstRow(side), Enumerable.Range(1, room).Max(i => rock.LowestTop(face + (side * i))));
        var hasLiftOutside = rock.WantsLift && site.Chance(0.5f);
        var rows = LedgeRows(site, foot, top, rock.HasBridge(side) ? site.Deck.Row : null, hasLiftOutside);

        var open = rows[..^1].Where(row => row >= ground + GalleryGap && row <= top - MouthCliff - 1).ToArray();
        site.Random.Shuffle(open);

        var low = rock.FirstRow(-side);
        int? through = open.Length > 0 && site.Chance(0.5f) ? open[0] : null;
        var slope = SlopeTo(site, Ledges(site, low, top, through, rock.HasBridge(-side), site.Chance(0.3f), isMouthSpare: true), low, top, rock.Count - room - width);
        var below = new Slope([.. Enumerable.Repeat(rock.FirstRow(side), room)], []);
        rock.Raise(side > 0 ? slope : below, Crown(site, top, width, Interval<int>.Create(3, 6)), side > 0 ? below : slope);

        var walls = BuildOverhang(rock, face, side, rows);

        // A lift outside is built last, so the shafts between the galleries leave it.
        rock.WantsLift &= !hasLiftOutside;
        var (galleries, count) = (new List<Gallery>(), site.Between(1, 3));
        foreach (var row in open)
        {
            var (wall, outer) = (walls[Array.IndexOf(rows, row) + 1], rock.WallAt(row, -side));
            var (end, far) = outer is { } cliff ? (cliff.X, End.Mouth) : (rock.Extend(face, -side, row, site.Between(24, 46)), End.Rock);
            var gallery = side > 0 ? new Gallery(row, end, wall, far, End.Mouth) : new(row, wall, end, End.Mouth, far);
            if (galleries.Count < count && gallery.HasRoom && galleries.TrueForAll(other => Math.Abs(other.Row - row) >= GalleryGap))
            {
                galleries.Add(gallery);
            }
        }

        Dig(rock, galleries);
        rock.WantsLift |= hasLiftOutside;
    }

    /// <summary>The rows of the ledges in a cliff, from the first one to the top. A bridge has one of its own, and so has a lift.</summary>
    private static int[] LedgeRows(PlaceSite site, int foot, int top, int? bridge, bool hasLift)
    {
        const int Nearest = 7;
        var (rows, low) = (new List<int>(), foot);
        foreach (var stop in bridge is { } deck ? new[] { deck, top } : [top])
        {
            if (hasLift && rows.Count == 0 && stop - low >= PlaceSite.LiftTravel + 2 + Nearest)
            {
                low += PlaceSite.LiftTravel + 2;
                rows.Add(low);
            }

            var count = Math.Clamp((int)MathF.Round((stop - low) / site.Random.NextFloat(8f, 11f)), 1, Math.Max(1, (stop - low) / Nearest));
            for (var i = 1; i <= count; i++)
            {
                rows.Add(low + ((stop - low) * i / count));
            }

            low = stop;
        }

        return [.. rows];
    }

    /// <summary>
    /// Draws a cliff before the face of the mountain that stands further out from ledge to ledge, up to a heavy top. The climb goes
    /// up outside, from the end of each ledge to the next one. Returns the outermost column of the wall below each ledge.
    /// </summary>
    private static int[] BuildOverhang(Massif rock, int face, int side, int[] rows)
    {
        // Columns count outward from the face. A ledge keeps some floor before the wall above it.
        const int Floor = 4, Clear = 5;
        var (site, canvas) = (rock.Site, rock.Site.Canvas);
        var most = Math.Abs((side > 0 ? site.Right : site.Left) - face) - 1 - ClimbWidth;
        var (walls, ends) = (new int[rows.Length], new int[rows.Length]);
        ends[0] = site.Between(4, 6);
        for (var i = 1; i < rows.Length; i++)
        {
            ends[i] = Math.Min(most, ends[i - 1] + site.Between(1, 2));
            walls[i] = Math.Min(walls[i - 1] + site.Between(0, 2), ends[i - 1] - Floor);
        }

        foreach (var (index, high) in rows.Index())
        {
            var (low, wall, end, isTop) = (index == 0 ? 0 : rows[index - 1], walls[index], ends[index], index == rows.Length - 1);
            var rough = WorldSeeds.Waves(site.Random, end + 1, 2f);
            var thick = isTop ? site.Between(7, 11) : site.Between(4, 6);
            for (var i = 1; i <= end; i++)
            {
                // It gets thinner from the wall to its end, and leaves room to stand on the ledge below.
                var x = face + (side * i);
                var floor = Math.Max(low, rock.TopAt(x));
                var depth = (int)MathF.Round(float.Lerp(thick, isTop ? 3f : 1.5f, Math.Max(0, i - wall) / (float)(end - wall)) + rough[i]);
                canvas.Rock(x, i <= wall ? floor : Math.Max(high - Math.Max(depth, 1), floor + Clear), x, high - 1, site.Tiles.Wall);
            }

            // The climb stands before the longer one of two ledges, and planks lead over to it.
            var (before, after) = (Math.Max(end, index == 0 ? 0 : ends[index - 1]), isTop ? end : ends[index + 1]);
            var (from, to) = (face + (side * (end + 1)), face + (side * (Math.Max(before, after) + ClimbWidth)));
            canvas.Planks(Math.Min(from, to), Math.Max(from, to), high - 1, site.Tiles.Ground);
            rock.Cliffs.Add(new(face + (side * before), low, high, side, HangsOver: true));
        }

        return [.. walls.Select(wall => face + (side * wall))];
    }

    /// <summary>The rows of one to three galleries, the lowest first. A bridge always arrives at one.</summary>
    private static int[] Levels(PlaceSite site, int lowest, int highest)
    {
        const int Tries = 12;
        var rows = new List<int>();
        if (site.Deck.AtLeft || site.Deck.AtRight)
        {
            rows.Add(site.Deck.Row);
        }

        var count = site.Between(1, 3);
        for (var i = 0; i < Tries && rows.Count < count; i++)
        {
            var row = site.Between(lowest, highest);
            if (rows.TrueForAll(other => Math.Abs(other - row) >= GalleryGap))
            {
                rows.Add(row);
            }
        }

        return [.. rows.Order()];
    }

    /// <summary>
    /// The level stretches of one slope, the lowest first: one where a bridge ends, one below the mouth of a gallery, and one below
    /// a cliff. A mouth that a bridge would cross is left out.
    /// </summary>
    private static List<Ledge> Ledges(PlaceSite site, int low, int top, int? mouth, bool hasBridge, bool hasCliffs, bool isMouthSpare = false)
    {
        var (ledges, deck) = (new List<Ledge>(), site.Deck.Row);
        if (mouth is { } row && !(hasBridge && deck > row && deck < row + MouthCliff))
        {
            ledges.Add(new(row, BelowCliff, MouthCliff, isMouthSpare && !(hasBridge && deck == row)));
        }

        if (hasBridge && !ledges.Exists(ledge => ledge.Row == deck))
        {
            ledges.Add(new(deck, DeckLedge));
        }

        for (var i = 0; hasCliffs && i < 2; i++)
        {
            var cliff = new Ledge(site.Between(low + 3, Math.Max(low + 3, top - 12)), BelowCliff, site.Between(6, 9), IsSpare: true);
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

    /// <summary>The fewest columns for a slope that has lost its spare ledges, and begins at the first one of the others.</summary>
    private static int Least(List<Ledge> ledges, int top)
    {
        List<Ledge> kept = [.. ledges.Where(ledge => !ledge.IsSpare)];
        return Needed(kept, kept.Count > 0 ? kept[0].Row : top, top);
    }

    /// <summary>How much a slope rises before each of its ledges, and from the last one to the top.</summary>
    private static IEnumerable<int> Rises(List<Ledge> ledges, int low, int top) => ledges.Select(ledge => ledge.Row).Append(top).Zip(ledges.Select(ledge => ledge.Top).Prepend(low), (to, from) => to - from);

    /// <summary>Builds a slope in some columns. Where they are too few it loses its spare ledges, and then it begins higher above its foot.</summary>
    private static Slope SlopeTo(PlaceSite site, List<Ledge> ledges, int low, int top, int count)
    {
        while (Needed(ledges, low, top) > count && ledges.FindLastIndex(ledge => ledge.IsSpare) is >= 0 and var spare)
        {
            ledges.RemoveAt(spare);
        }

        var highest = ledges.Count > 0 ? ledges[0].Row : top;
        return BuildSlope(site, ledges, Enumerable.Range(low, highest - low + 1).First(row => Needed(ledges, row, top) <= count), top, count);
    }

    private static Slope BuildSlope(PlaceSite site, List<Ledge> ledges, int low, int top, int count)
    {
        var (rows, cliffs, row) = (new List<int>(Enumerable.Repeat(low, OnCliff)), new List<(int, Ledge)>(), low);
        var (rises, spare) = (Rises(ledges, low, top).ToArray(), count - Needed(ledges, low, top));
        for (var i = 0; i < rises.Length; i++)
        {
            // The spare columns make the stretches less steep, all by the same share.
            var isLast = i == rises.Length - 1;
            var columns = isLast ? count - rows.Count : Needed(rises[i]) + (spare * rises[i] / Math.Max(1, rises.Sum()));
            if (rises[i] == 0)
            {
                rows.AddRange(Enumerable.Repeat(row, columns));
            }
            else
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
                cliffs.Add((rows.Count, ledge));
                rows.AddRange(Enumerable.Repeat(ledge.Top, OnCliff));
            }

            row = ledge.Top;
        }

        return new([.. rows], cliffs);
    }

    /// <summary>A rough top that is about as high as its two ends.</summary>
    private static int[] Crown(PlaceSite site, int top, int count, Interval<int> run)
    {
        var waves = WorldSeeds.Waves(site.Random, count, 2f * run.Min);
        return RouteBuilder.Steps(site.Random, top, top, count, i => top + 1f + (1.6f * waves[i]), 2, run);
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

    /// <summary>A closed gallery somewhere between two columns, if there is enough rock in that row.</summary>
    private static void AddChamber(Massif rock, List<Gallery> galleries, int row, int left, int right)
    {
        const int Longest = 34;
        var (from, to) = (0, -1);
        for (var x = left; x <= right; x++)
        {
            var first = x;
            while (x <= right && rock.Surface(x) >= row + MouthCliff)
            {
                x++;
            }

            (from, to) = x - 1 - first > to - from ? (first, x - 1) : (from, to);
        }

        if (to - from + 1 >= ShortestGallery)
        {
            var length = rock.Site.Between(ShortestGallery, Math.Min(Longest, to - from + 1));
            var start = rock.Site.Between(from, to - length + 1);
            galleries.Add(new(row, start, start + length - 1, End.Rock, End.Rock));
        }
    }

    /// <summary>Digs the ground route and then the galleries, from the lowest to the highest. Each has rock left above it.</summary>
    private static void Dig(Massif rock, IEnumerable<Gallery> galleries)
    {
        const int Between = 4;
        var rising = galleries.OrderBy(gallery => gallery.Row).ToArray();
        foreach (var (left, right) in rock.Stretches())
        {
            DigTunnel(rock, left, right, HighestRoof(0, left, right));
        }

        foreach (var gallery in rising)
        {
            DigGallery(rock, gallery, HighestRoof(gallery.Row, gallery.Left, gallery.Right));
        }

        int HighestRoof(int row, int left, int right) =>
            rising.Where(gallery => gallery.Row > row && gallery.Left <= right + Between && gallery.Right >= left - Between).Select(gallery => gallery.Row - Between).DefaultIfEmpty(WorldPlan.Height).Min();
    }

    /// <summary>The ground route: low at its mouths, with a hall or two in the middle, and shelves of planks. No spikes stand in it.</summary>
    private static void DigTunnel(Massif rock, int left, int right, int highest)
    {
        // A shelf cuts a niche into the roof, which must not come near the outside.
        const int Hall = 60, Shelter = 12;
        var (site, count) = (rock.Site, right - left + 1);
        int[] floors = [.. Enumerable.Range(left, count).Select(site.GroundAt)];
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 7f);
        for (var hall = site.Between(1, count > Hall ? 2 : 1); hall > 0; hall--)
        {
            var (middle, half, rise) = (site.Between(count / 4, count * 3 / 4), site.Between(9, 16), site.Between(4, 7));
            for (var i = Math.Max(0, middle - half); i <= Math.Min(count - 1, middle + half); i++)
            {
                heights[i] += (int)MathF.Round(rise * MathF.Sqrt(1f - (MathF.Abs(i - middle) / (half + 1f))));
            }
        }

        for (var i = 0; i < count; i++)
        {
            heights[i] = Math.Min(heights[i], Math.Min(rock.Surface(left + i) - 2, highest) - floors[i]);
        }

        RouteBuilder.Dig(site.Canvas, left, floors, heights, site.Tiles.Back);
        var inside = Enumerable.Range(0, count).Where(i => rock.Surface(left + i) >= floors[i] + Shelter).ToArray();
        CaveTools.FurnishFloor(site, left + inside[0], floors.AsSpan(inside[0]..(inside[^1] + 1)), 0f, 0.5f);
        CaveTools.HangRock(site, left, [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(floors, heights, i))], 0.2f);
        rock.Passages.Add(new(left, 0, floors));
    }

    /// <summary>Digs a gallery with a hall or more in it, and joins it to the passage below.</summary>
    private static void DigGallery(Massif rock, Gallery gallery, int highest)
    {
        const int Cover = 3, Hall = 36, WindowHeight = 3;
        var (site, left, row, count) = (rock.Site, gallery.Left, gallery.Row, gallery.Right - gallery.Left + 1);
        var (waves, high) = (WorldSeeds.Waves(site.Random, count, 11f), site.Between(9, 14));
        // The outside is at least MouthCliff above the row. A floor much higher would leave too little rock over the passage.
        var floors = RouteBuilder.Steps(site.Random, row, row, count, i => row + MathF.Min(1f, 1.6f * waves[i]), 2, Interval<int>.Create(4, 9));
        var heights = RouteBuilder.Roofs(site.Random, count, 5f, 6f);
        var (from, to) = (gallery.AtLeft == End.Mouth ? Entrance : 0, count - 1 - (gallery.AtRight == End.Mouth ? Entrance : 0));
        var halls = Math.Max(1, (to - from + 1) / Hall);
        for (var i = from; i <= to; i++)
        {
            var across = (2f * ((i - from) * halls / (to - from + 1f) % 1f)) - 1f;
            heights[i] = Math.Min(heights[i] + (int)MathF.Round((high - 5) * MathF.Pow(1f - (across * across), 0.4f)), Math.Min(rock.Surface(left + i) - Cover, highest) - floors[i]);
        }

        RouteBuilder.Dig(site.Canvas, left, floors, heights, site.Tiles.Back);
        CaveTools.HangRock(site, left, [.. Enumerable.Range(0, count).Select(i => RouteBuilder.RoofAt(floors, heights, i))], 0.25f);
        Open(gallery.AtLeft, left, -1);
        Open(gallery.AtRight, gallery.Right, 1);
        var passage = new Passage(left, row, floors);
        AddShaft(rock, passage, left + from + 2, left + to - 2);
        CaveTools.Bridge(site, left, floors);
        rock.Passages.Add(passage);

        void Open(End end, int x, int side)
        {
            if (end == End.Window)
            {
                var (inner, wall) = (x + side, x + (side * WindowWall));
                site.Canvas.Hollow(Math.Min(inner, wall), row + 1, Math.Max(inner, wall), row + WindowHeight, site.Tiles.Back);
            }
            else if (end == End.Mouth)
            {
                rock.Mouths.Add((x, row));
            }
        }
    }

    /// <summary>
    /// Joins a floor to the highest passage below it, somewhere between two columns, and away from other shafts if it can. One that
    /// opens to the sky must be, or light would fall through the whole mountain. False when there is no room.
    /// </summary>
    private static bool AddShaft(Massif rock, Passage above, int from, int to, bool isOpen = false)
    {
        var site = rock.Site;
        var shafts = Enumerable.Range(from, Math.Max(0, to - from - ClimbWidth + 2)).Select(x => (X: x, Below: rock.Below(above.Row, x - 1, x + ClimbWidth))).Where(shaft => shaft.Below is not null).ToArray();
        var apart = shafts.Where(shaft => rock.Shafts.TrueForAll(other => Math.Abs(other - shaft.X) > ClimbWidth)).ToArray();
        shafts = isOpen || apart.Length > 0 ? apart : shafts;
        if (shafts.Length == 0)
        {
            return false;
        }

        var highest = shafts.Max(shaft => shaft.Below!.Row);
        var lifts = rock.WantsLift ? shafts.Where(shaft => HasRoomForLift(shaft.Below!.Between(shaft.X, shaft.X + ClimbWidth - 1), above.Between(shaft.X, shaft.X + ClimbWidth - 1))).ToArray() : [];
        shafts = lifts.Length > 0 ? lifts : [.. shafts.Where(shaft => shaft.Below!.Row == highest)];
        var (left, passage) = shafts[site.Random.Next(shafts.Length)];
        var (low, high) = (passage!.Between(left, left + ClimbWidth - 1), above.Between(left, left + ClimbWidth - 1));
        for (var i = 0; i < ClimbWidth; i++)
        {
            site.Canvas.Hollow(left + i, low[i], left + i, high[i] - 1, site.Tiles.Back);
        }

        Climb(rock, left, low, high, 0.4f);
        rock.Shafts.Add(left);
        return true;
    }

    /// <summary>
    /// Leads from one floor to another in the open columns of a climb: the lift, if it is not built yet and has room here, a ladder,
    /// or planks. The upper floor itself is left to the caller. Outside, planks need the wall, and before a cliff that hangs over
    /// a ladder has to do.
    /// </summary>
    private static void Climb(Massif rock, int left, int[] below, int[] above, float ladders, Cliff? outside = null)
    {
        const int LadderRise = 5, Middle = ClimbWidth / 2;
        var (site, low, high) = (rock.Site, below.Max(), above.Min());
        var hangsOver = outside is { HangsOver: true };
        if (rock.WantsLift && HasRoomForLift(below, above) && Enumerable.Range(left, ClimbWidth).All(IsClear))
        {
            rock.WantsLift = false;
            AddLift(site, left, low, high, outside is { } wall ? wall.Outward < 0 : site.Chance(0.5f), hangsOver);
        }
        else if (high - low >= LadderRise && site.Canvas.Kind(left + Middle, below[Middle] - 1) != TileKind2D.Empty && (hangsOver || site.Chance(ladders)))
        {
            site.Canvas.Ladder(left + Middle, below[Middle], above[Middle] - 2, site.Tiles.Ground);
        }
        else if (outside is { } cliff)
        {
            RouteBuilder.WallSteps(site.Canvas, left, left + ClimbWidth - 1, low, high, site.Tiles.Ground, wallAtLeft: cliff.Outward > 0);
        }
        else
        {
            RouteBuilder.PlankSteps(site.Canvas, left, left + ClimbWidth - 1, low, high, site.Tiles.Ground, startsLeft: site.Chance(0.5f));
        }

        // In a gorge there may be a bridge in the way, or a mouth of the tunnel below.
        bool IsClear(int x) => site.Canvas.Kind(x, low - 1) != TileKind2D.Empty && Enumerable.Range(low, PlaceSite.LiftTravel + 1).All(y => site.Canvas.Kind(x, y) == TileKind2D.Empty);
    }

    /// <summary>A lift rests on a level floor, and at the end of its travel the row in which it stops is clear in all of its columns.</summary>
    private static bool HasRoomForLift(int[] below, int[] above) => below.AsSpan().IndexOfAnyExcept(below[0]) < 0 && above.Min() - below[0] >= PlaceSite.LiftTravel + 2;

    /// <summary>
    /// A lift, and beside it planks at most 4 rows apart, one of them where the lift stops. Above it they fill the shaft. Or a
    /// ladder all the way up.
    /// </summary>
    private static void AddLift(PlaceSite site, int left, int bottom, int top, bool atLeft, bool hasLadder)
    {
        site.AddLift(new(atLeft ? left + 1 : left + 3, bottom));
        if (hasLadder)
        {
            site.Canvas.Ladder(atLeft ? left + 4 : left, bottom, top - 2, site.Tiles.Ground);
            return;
        }

        var stop = bottom + PlaceSite.LiftTravel;
        AddPlanks(bottom, stop, atLeft ? left + 3 : left, 2);
        site.Canvas.Planks(atLeft ? left + 3 : left, atLeft ? left + 4 : left + 1, stop - 1, site.Tiles.Ground);
        AddPlanks(stop, top, left, ClimbWidth);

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

    /// <summary>The climb before a wall. Planks make a balcony of a shelf that a gallery opens on. A bare wall may have handholds as well.</summary>
    private static void ClimbCliff(Massif rock, Cliff cliff)
    {
        var (site, left, low, high) = (rock.Site, cliff.ClimbLeft, cliff.Low, cliff.High);
        int[] below = [.. Enumerable.Range(left, ClimbWidth).Select(x => Math.Max(low, rock.TopAt(x)))];
        Climb(rock, left, below, [.. Enumerable.Repeat(high, ClimbWidth)], 0.35f, cliff);
        if (site.Canvas.Kind(left + (ClimbWidth / 2), high - 2).IsLadder() || rock.Mouths.Exists(mouth => mouth.Row == high && Math.Abs(mouth.X - cliff.X) <= ClimbWidth))
        {
            for (var x = left; x < left + ClimbWidth; x++)
            {
                // A bridge that hangs lower here gives way to the balcony, or its planks would lie right below.
                if (site.Canvas.Kind(x, high - 2).IsOneWay())
                {
                    site.Canvas.Hollow(x, high - 2, x, high - 2, null);
                }

                site.Canvas.Planks(x, x, high - 1, site.Tiles.Ground);
            }
        }

        if (high - below.Max() > 4 && site.Chance(0.5f) && Enumerable.Range(below.Max() + 1, high - below.Max() - 1).All(y => site.Canvas.Kind(cliff.X, y).IsSolid()))
        {
            site.Canvas.Grip(cliff.X, below.Max() + 1, high - 1);
        }
    }

    /// <summary>A bridge of planks without posts, which hangs a little.</summary>
    private static void HangBridge(PlaceSite site, int from, int to, int row)
    {
        var slack = Math.Min(2, (to - from + 1) / 8);
        for (var x = from; x <= to; x++)
        {
            site.Canvas.Planks(x, x, row - 1 - Math.Min(slack, Math.Min(x - from, to - x) / 3), site.Tiles.Ground);
        }
    }

    /// <summary>
    /// Planks from the sides of the place to where the bridges' row meets the mountain. Low over a slope, beside a wall and where a
    /// climb goes up they have no post.
    /// </summary>
    private static void AddDecks(Massif rock)
    {
        const int Headroom = 8;
        var (site, row) = (rock.Site, rock.Site.Deck.Row);
        foreach (var side in new[] { -1, 1 }.Where(rock.HasBridge))
        {
            var length = Enumerable.Range(0, site.Width).First(i => site.Canvas.Kind(side < 0 ? site.Left + i : site.Right - i, row - 1).IsSolid());
            var left = side < 0 ? site.Left : site.Right - length + 1;
            RouteBuilder.Planks(site.Canvas, left, [.. Enumerable.Repeat(row, length)], site.Tiles, HasRoomForPost);
        }

        bool HasRoomForPost(int x) => site.HasRoomForPost(x, row) && Enumerable.Range(row - Headroom, Headroom - 1).All(y => !site.Canvas.IsWall(x, y)) &&
            !rock.Cliffs.Exists(cliff => cliff.ClimbsBelow(x - RouteBuilder.PostClearance, x + RouteBuilder.PostClearance, row));
    }

    /// <summary>Planks from the ground onto the first ledges, over the mouths of the tunnel.</summary>
    private static void AddFeet(Massif rock)
    {
        var site = rock.Site;
        RouteBuilder.WallSteps(site.Canvas, site.Left, rock.Left - 1, site.GroundAt(site.Left), rock.TopAt(rock.Left), site.Tiles.Ground, wallAtLeft: false);
        RouteBuilder.WallSteps(site.Canvas, rock.Right + 1, site.Right, site.GroundAt(site.Right), rock.TopAt(rock.Right), site.Tiles.Ground, wallAtLeft: true);
    }
}
