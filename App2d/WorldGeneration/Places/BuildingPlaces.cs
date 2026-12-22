using App2d.Core.Tiles;

namespace App2d.WorldGeneration.Places;

/// <summary>What towers and ruined buildings have in common: walls with doors, floors of planks, and a way from each floor to the next.</summary>
internal static class Storeys
{
    /// <summary>The columns that a climb takes up: a ladder with a landing round it, steps of planks, or a lift with planks beside it.</summary>
    public const int ClimbWidth = 5;
    /// <summary>A lift goes up two storeys of this height.</summary>
    public const int LiftStorey = PlaceSite.LiftTravel / 2;
    private const int DoorHeight = 4;

    /// <summary>The floors from the first of some rows to the last, one in each of them. With a lift the first two storeys are as high as it goes.</summary>
    public static List<int> Floors(PlaceSite site, int lowest, int highest, bool hasLift, params ReadOnlySpan<int> rows)
    {
        var floors = hasLift ? [rows[0], rows[0] + LiftStorey, rows[0] + PlaceSite.LiftTravel] : new List<int> { rows[0] };
        foreach (var row in rows[1..])
        {
            var rise = row - floors[^1];
            var (fewest, most) = ((rise + highest - 1) / highest, Math.Max(1, rise / lowest));
            var heights = Enumerable.Repeat(lowest, site.Between(Math.Min(fewest, most), most)).ToArray();
            for (var spare = rise - heights.Sum(); spare > 0; spare--)
            {
                // Any storey may get the next row until it is as high as they come. Where that does not work out, one is higher.
                var low = Enumerable.Range(0, heights.Length).Where(i => heights[i] < highest).ToArray();
                heights[low.Length > 0 ? low[site.Random.Next(low.Length)] : site.Random.Next(heights.Length)]++;
            }

            foreach (var height in heights[..^1])
            {
                floors.Add(floors[^1] + height);
            }

            floors.Add(row);
        }

        return floors;
    }

    /// <summary>Walls round an empty inside, below a roof that is one row thick. The player walks in the roof's row.</summary>
    public static void Shell(PlaceSite site, int left, int right, int bottom, int roof, int wall)
    {
        site.Canvas.Rock(left, bottom, right, roof - 1, site.Tiles.Wall);
        site.Canvas.Hollow(left + wall, bottom, right - wall, roof - 2, site.Tiles.Back);
    }

    /// <summary>Openings in both walls of a shell, right above a floor.</summary>
    public static void Doors(PlaceSite site, int left, int right, int floor, int wall)
    {
        Door(site, left, left + wall - 1, floor);
        Door(site, right - wall + 1, right, floor);
    }

    public static void Door(PlaceSite site, int left, int right, int floor) => site.Canvas.Hollow(left, floor, right, floor + DoorHeight - 1, site.Tiles.Back);

    /// <summary>Lays planks on every floor between the ground and the roof.</summary>
    public static void LayFloors(PlaceSite site, int left, int right, List<int> floors)
    {
        for (var i = 1; i < floors.Count - 1; i++)
        {
            site.Canvas.Planks(left, right, floors[i] - 1, site.Tiles.Ground);
        }
    }

    /// <summary>Joins each floor to the next, at one side and the other in turn. A lift takes the place of the first two climbs.</summary>
    public static void JoinFloors(PlaceSite site, int left, int right, List<int> floors, float ladders, bool hasLift)
    {
        var atLeft = site.Chance(0.5f);
        if (hasLift)
        {
            AddLift(site, atLeft ? left : right - ClimbWidth + 1, floors[0], atLeft, site.Tiles.Back);
            atLeft = !atLeft;
        }

        for (var i = hasLift ? 2 : 0; i + 1 < floors.Count; i++, atLeft = !atLeft)
        {
            var from = atLeft ? left : Math.Max(left, right - ClimbWidth + 1);
            Climb(site, from, Math.Min(right, from + ClimbWidth - 1), floors[i], floors[i + 1], site.Chance(ladders), site.Tiles.Back);
        }
    }

    /// <summary>
    /// A ladder or steps of planks from one floor to the next, and planks in the upper floor to come up through. Without a back
    /// wall there is a post at one side, which carries the steps.
    /// </summary>
    public static void Climb(PlaceSite site, int left, int right, int low, int high, bool isLadder, byte? backWall, bool postAtLeft = false)
    {
        var middle = (left + right) / 2;
        var (hatchLeft, hatchRight) = isLadder ? (middle - 1, middle + 1) : (left, right);
        site.Canvas.Hollow(hatchLeft, high - 1, hatchRight, high - 1, backWall);
        site.Canvas.Planks(hatchLeft, hatchRight, high - 1, site.Tiles.Ground);
        if (isLadder)
        {
            site.Canvas.Ladder(middle, low, high - 2, site.Tiles.Ground);
        }
        else if (backWall is null)
        {
            RouteBuilder.WallSteps(site.Canvas, left, right, low, high, site.Tiles.Ground, postAtLeft);
        }
        else
        {
            RouteBuilder.PlankSteps(site.Canvas, left, right, low, high, site.Tiles.Ground, site.Chance(0.5f));
        }
    }

    /// <summary>A lift that goes up two storeys in an open shaft, and planks beside it for who does not want to wait.</summary>
    public static void AddLift(PlaceSite site, int left, int bottom, bool atLeft, byte? backWall)
    {
        site.AddLift(new(atLeft ? left + 1 : left + 3, bottom));
        var planks = atLeft ? left + 3 : left;
        foreach (var floor in new[] { bottom + LiftStorey, bottom + (2 * LiftStorey) })
        {
            site.Canvas.Hollow(left, floor - 1, left + ClimbWidth - 1, floor - 1, backWall);
            site.Canvas.Planks(planks, planks + 1, floor - 1, site.Tiles.Ground);
            site.Canvas.Planks(planks, planks + 1, floor - 3, site.Tiles.Ground);
        }
    }

    /// <summary>A low wall with gaps along the edge of a roof.</summary>
    public static void Battlements(PlaceSite site, int left, int right, int roof)
    {
        for (var x = left; x <= right; x++)
        {
            if (Math.Min(x - left, right - x) is 0 or 2)
            {
                site.Canvas.Rock(x, roof, x, roof, site.Tiles.Wall);
            }
        }
    }
}

/// <summary>
/// A castle tower that the ground route goes through. The shapes are a keep with a narrower tower on top, two towers with
/// bridges between them, and a tower at the corner of a wall that goes up in steps.
/// </summary>
internal sealed class CastleTower : Place
{
    private const int Lowest = 36, LowestCorner = 44, Highest = 50;
    /// <summary>What stands above the deck is at least this high.</summary>
    private const int AboveDeck = 8;

    public override string Id => "castle-tower";
    public override PlaceLevel Level => PlaceLevel.Up;
    public override Interval<int> Width => Interval<int>.Create(16, 28);
    public override int Shapes => 3;
    public override bool KeepsGround => true;
    public override int WayDirection => 1;
    public override Interval<int> DeckRise(int width) => Interval<int>.Create(22, 42);

    public override void Build(PlaceSite site)
    {
        var ground = site.GroundAt(site.Left);
        var roof = ground + site.Between(Math.Max(site.Shape == 2 ? LowestCorner : Lowest, site.Deck.Row - ground + AboveDeck), Highest);
        switch (site.Shape)
        {
            case 0: BuildKeep(site, ground, roof); break;
            case 1: BuildTwins(site, ground, roof); break;
            default: BuildCorner(site, ground, roof); break;
        }

        site.AddHighDoorways();
        site.AddWay(site.Left + (site.Width / 2), 1);
    }

    /// <summary>The bridges arrive on the terrace round the upper tower.</summary>
    private static void BuildKeep(PlaceSite site, int ground, int roof)
    {
        const int Wall = 2;
        var (left, right, deck) = (site.Left, site.Right, site.Deck.Row);
        var hasLift = site.Chance(0.6f);
        var inset = site.Between(2, Math.Clamp((site.Width - 12) / 2, 2, 4));
        var upperWall = site.Width - (2 * inset) - (2 * Wall) >= 2 * Storeys.ClimbWidth ? Wall : 1;
        var (upperLeft, upperRight) = (left + inset, right - inset);
        hasLift &= upperRight - upperLeft + 1 - (2 * upperWall) >= 2 * Storeys.ClimbWidth;
        var lower = Storeys.Floors(site, 4, 7, hasLift, ground, deck);
        var upper = Storeys.Floors(site, 4, 6, false, deck, roof);

        Storeys.Shell(site, left, right, ground, deck, Wall);
        Storeys.Shell(site, upperLeft, upperRight, deck, roof, upperWall);
        Storeys.Doors(site, left, right, ground, Wall);
        Storeys.Doors(site, upperLeft, upperRight, deck, upperWall);
        AddSlits(site, left, right, lower, Wall);
        AddSlits(site, upperLeft, upperRight, upper, upperWall);

        // All climbs stay inside the upper tower's walls, where the hatch in the terrace has to be.
        Storeys.LayFloors(site, left + Wall, right - Wall, lower);
        Storeys.JoinFloors(site, upperLeft + upperWall, upperRight - upperWall, lower, 0.5f, hasLift);
        Storeys.LayFloors(site, upperLeft + upperWall, upperRight - upperWall, upper);
        Storeys.JoinFloors(site, upperLeft + upperWall, upperRight - upperWall, upper, 0.5f, false);
        AddCrown(site, upperLeft - 1, upperRight + 1, roof);
        foreach (var (edge, isOpen) in new[] { (left, site.Deck.AtLeft), (right, site.Deck.AtRight) })
        {
            if (!isOpen)
            {
                site.Canvas.Rock(edge, deck, edge, deck, site.Tiles.Wall);
            }
        }
    }

    private static void BuildTwins(PlaceSite site, int ground, int roof)
    {
        const int Wall = 1, Gap = 4;
        var widest = Math.Min(10, (site.Width - Gap) / 2);
        var (a, b) = (site.Between(6, widest), site.Between(6, widest));
        var deck = site.Deck.Row;
        var shared = Storeys.Floors(site, 4, 6, false, ground, deck);
        var lower = site.Between(deck + 5, roof - 3);
        var isLeftHigher = site.Chance(0.5f);
        var (leftTower, rightTower) = ((Left: site.Left, Right: site.Left + a - 1), (Left: site.Right - b + 1, site.Right));
        foreach (var (left, right, top) in new[] { (leftTower.Left, leftTower.Right, isLeftHigher ? roof : lower), (rightTower.Left, rightTower.Right, isLeftHigher ? lower : roof) })
        {
            List<int> floors = [.. shared, .. Storeys.Floors(site, 4, 6, false, deck, top).Skip(1)];
            Storeys.Shell(site, left, right, ground, top, Wall);
            Storeys.Doors(site, left, right, ground, Wall);
            AddSlits(site, left, right, floors, Wall);
            Storeys.LayFloors(site, left + Wall, right - Wall, floors);
            Storeys.JoinFloors(site, left + Wall, right - Wall, floors, 0.4f, false);
            Storeys.Battlements(site, left, right, top);
        }

        // Every other floor has a bridge, counted down from the deck.
        for (var i = shared.Count - 1; i > 0 && shared[i] >= ground + 10; i -= 2)
        {
            Storeys.Door(site, leftTower.Right, leftTower.Right, shared[i]);
            Storeys.Door(site, rightTower.Left, rightTower.Left, shared[i]);
            site.Canvas.Planks(leftTower.Right + 1, rightTower.Left - 1, shared[i] - 1, site.Tiles.Ground);
        }

        OpenDeck(site, site.Left, site.Right, Wall);
    }

    private static void BuildCorner(PlaceSite site, int ground, int roof)
    {
        const int Wall = 1, Foot = 5, FirstStep = RouteBuilder.LowestRoof + 2, StepWidth = 3;
        var (canvas, tiles, deck) = (site.Canvas, site.Tiles, site.Deck.Row);
        var towerAtLeft = site.Deck.AtLeft == site.Deck.AtRight ? site.Chance(0.5f) : site.Deck.AtLeft;
        var width = Math.Clamp(site.Width / 2, 9, 10);
        var (left, right) = towerAtLeft ? (site.Left, site.Left + width - 1) : (site.Right - width + 1, site.Right);

        // The wall, from its foot to the tower. The ground route goes below it.
        var length = site.Width - width - Foot;
        var steps = Math.Max(1, length / StepWidth);
        for (var i = 0; i < length; i++)
        {
            var x = towerAtLeft ? site.Right - Foot - i : site.Left + Foot + i;
            canvas.Rock(x, ground + RouteBuilder.LowestRoof, x, ground + FirstStep + (RouteBuilder.HighestStep * Math.Min(steps - 1, i * steps / length)) - 1, tiles.Wall);
            canvas.Hollow(x, ground, x, ground + RouteBuilder.LowestRoof - 1, tiles.Back);
        }

        var foot = towerAtLeft ? site.Right - Foot + 1 : site.Left;
        RouteBuilder.WallSteps(canvas, foot, foot + Foot - 1, ground, ground + FirstStep, tiles.Ground, wallAtLeft: towerAtLeft);

        var top = ground + FirstStep + (RouteBuilder.HighestStep * (steps - 1));
        var floors = Storeys.Floors(site, 4, 6, false, ground, top, deck, roof);
        Storeys.Shell(site, left, right, ground, roof, Wall);
        Storeys.Doors(site, left, right, ground, Wall);
        AddSlits(site, left, right, floors, Wall);
        Storeys.Door(site, towerAtLeft ? right : left, towerAtLeft ? right : left, top);
        Storeys.LayFloors(site, left + Wall, right - Wall, floors);
        Storeys.JoinFloors(site, left + Wall, right - Wall, floors, 0.5f, false);
        Storeys.Battlements(site, left, right, roof);
        OpenDeck(site, left, right, Wall);
    }

    /// <summary>Doors for the bridges, with planks up to them where the tower does not stand at the side of the place.</summary>
    private static void OpenDeck(PlaceSite site, int left, int right, int wall)
    {
        var deck = site.Deck.Row;
        if (site.Deck.AtLeft)
        {
            Storeys.Door(site, left, left + wall - 1, deck);
            RouteBuilder.Planks(site.Canvas, site.Left, [.. Enumerable.Repeat(deck, left - site.Left)], site.Tiles, x => site.HasRoomForPost(x, deck));
        }

        if (site.Deck.AtRight)
        {
            Storeys.Door(site, right - wall + 1, right, deck);
            RouteBuilder.Planks(site.Canvas, right + 1, [.. Enumerable.Repeat(deck, site.Right - right)], site.Tiles, x => site.HasRoomForPost(x, deck));
        }
    }

    /// <summary>A roof that is a little wider than the tower, with battlements.</summary>
    private static void AddCrown(PlaceSite site, int left, int right, int roof)
    {
        foreach (var x in new[] { left, right })
        {
            site.Canvas.Rock(x, roof - 2, x, roof - 1, site.Tiles.Wall);
        }

        Storeys.Battlements(site, left, right, roof);
    }

    /// <summary>Narrow windows in the walls, now and then.</summary>
    private static void AddSlits(PlaceSite site, int left, int right, List<int> floors, int wall)
    {
        foreach (var floor in floors.Skip(1).SkipLast(1))
        {
            foreach (var x in new[] { left, right - wall + 1 })
            {
                if (site.Chance(0.45f))
                {
                    site.Canvas.Hollow(x, floor + 1, x + wall - 1, floor + 2, site.Tiles.Back);
                }
            }
        }
    }
}

/// <summary>
/// What is left of a high building in the city. The shapes are an open frame of girders, a block with one side fallen down, and
/// two blocks with a girder bridge between them.
/// </summary>
internal sealed class RuinedBuilding : Place
{
    private const int Lowest = 36, Highest = 48, AboveDeck = 7;
    private const int LowestStorey = 5, HighestStorey = 7;

    public override string Id => "ruined-building";
    public override PlaceLevel Level => PlaceLevel.Up;
    public override Interval<int> Width => Interval<int>.Create(24, 44);
    public override int Shapes => 3;
    public override bool KeepsGround => true;
    public override int WayDirection => 1;
    public override Interval<int> DeckRise(int width) => Interval<int>.Create(20, 41);

    public override void Build(PlaceSite site)
    {
        var ground = site.GroundAt(site.Left);
        var roof = ground + site.Between(Math.Max(Lowest, site.Deck.Row - ground + AboveDeck), Highest);
        switch (site.Shape)
        {
            case 0: BuildFrame(site, ground, roof); break;
            case 1: BuildFallenBlock(site, ground, roof); break;
            default: BuildTwoBlocks(site, ground, roof); break;
        }

        site.AddHighDoorways();
        site.AddWay(site.Left + (site.Width / 2), 1);
    }

    /// <summary>Girders on posts, open to the sky. Above the deck some of the outer parts are gone.</summary>
    private static void BuildFrame(PlaceSite site, int ground, int roof)
    {
        const int Pitch = 7;
        var (canvas, tiles, deck) = (site.Canvas, site.Tiles, site.Deck.Row);
        var hasLift = site.Chance(0.4f);
        var floors = Storeys.Floors(site, LowestStorey, HighestStorey, hasLift, ground, deck, roof);
        var bays = (site.Width - 1) / Pitch;
        int PostAt(int post) => site.Left + ((site.Width - 1) * post / bays);

        // The bays that are left of each storey, and the one with the way up. That is never in the same bay as the last one.
        var storeys = new (int First, int Last, int Climb)[floors.Count - 1];
        var (first, last, climb) = (0, bays - 1, -1);
        for (var i = 0; i < storeys.Length; i++)
        {
            if (floors[i + 1] > deck && last - first >= 2 && site.Chance(0.5f))
            {
                (first, last) = site.Chance(0.5f) ? (first + 1, last) : (first, last - 1);
            }

            var free = Enumerable.Range(first, last - first + 1).Where(bay => bay != climb).ToArray();
            climb = hasLift && i == 1 ? climb : free[site.Random.Next(free.Length)];
            storeys[i] = (first, last, climb);
        }

        for (var i = 0; i < storeys.Length; i++)
        {
            (first, last, climb) = storeys[i];
            var (floor, row) = (floors[i], floors[i + 1] - 1);
            canvas.Rock(PostAt(first), row, PostAt(last + 1), row, tiles.Wall);
            for (var post = first; post <= last + 1; post++)
            {
                canvas.Post(PostAt(post), row - 1, tiles.Back);
            }

            for (var bay = first; bay <= last; bay++)
            {
                var (left, right) = (PostAt(bay) + 1, PostAt(bay + 1) - 1);
                var isWay = bay == climb || (i + 1 < storeys.Length && bay == storeys[i + 1].Climb);
                if (!isWay && site.Chance(0.4f))
                {
                    var hole = left + site.Between(1, right - left - 2);
                    canvas.Hollow(hole, row, hole + 1, row, null);
                }
                else if (bay != climb && site.Chance(0.35f))
                {
                    canvas.Hollow(left, row, right, row, null);
                    canvas.Planks(left, right, row, tiles.Ground);
                }

                if (site.Chance(0.3f))
                {
                    AddBrace(site, left, right, floor, row - 1);
                }
            }

            // A post at one side carries the planks, also those beside a lift.
            var postAtLeft = site.Chance(0.5f);
            var from = postAtLeft ? PostAt(climb) + 1 : PostAt(climb + 1) - Storeys.ClimbWidth;
            if (!hasLift || i > 1)
            {
                Storeys.Climb(site, from, from + Storeys.ClimbWidth - 1, floor, row + 1, site.Chance(0.5f), null, postAtLeft);
            }
            else if (i == 1)
            {
                Storeys.AddLift(site, from, ground, atLeft: !postAtLeft, null);
            }
        }
    }

    /// <summary>A diagonal between two floors, behind the player: one beam, so each column of it goes on to the row of the next.</summary>
    private static void AddBrace(PlaceSite site, int left, int right, int bottom, int top)
    {
        var rises = site.Chance(0.5f);
        int RowAt(int x) => bottom + ((top - bottom) * (rises ? x - left : right - x) / (right - left));
        for (var x = left; x <= right; x++)
        {
            var (row, next) = (RowAt(x), RowAt(Math.Min(x + 1, right)));
            site.Canvas.Hollow(x, Math.Min(row, next), x, Math.Max(row, next), site.Tiles.Back);
        }
    }

    /// <summary>One side has come down from the roof to a little above the ground. The floors there end in the air.</summary>
    private static void BuildFallenBlock(PlaceSite site, int ground, int roof)
    {
        const int Wall = 1, Standing = 6;
        var (canvas, deck) = (site.Canvas, site.Deck.Row);
        var fellAtLeft = site.Deck.AtLeft == site.Deck.AtRight ? site.Chance(0.5f) : site.Deck.AtRight;
        var most = site.Between(site.Width * 2 / 5, site.Width / 2);
        var (left, right) = fellAtLeft ? (site.Left + most + 3, site.Right - Wall) : (site.Left + Wall, site.Right - most - 3);
        var hasLift = right - left + 1 >= 2 * Storeys.ClimbWidth && site.Chance(0.5f);
        var floors = Storeys.Floors(site, LowestStorey, HighestStorey, hasLift, ground, deck, roof);
        Storeys.Shell(site, site.Left, site.Right, ground, roof, Wall);
        Storeys.Doors(site, site.Left, site.Right, ground, Wall);
        AddWindows(site, site.Left + Wall, site.Right - Wall, floors);
        Storeys.LayFloors(site, site.Left + Wall, site.Right - Wall, floors);

        var rough = WorldSeeds.Waves(site.Random, roof - ground, 2.5f);
        int FallenAt(int y) => y < ground + Standing ? 0 : (int)MathF.Round((most * MathF.Pow((y - ground - Standing + 1f) / (roof - ground - Standing), 0.8f)) + (1.5f * rough[y - ground]));
        for (var y = ground + Standing; y < roof; y++)
        {
            var fallen = Math.Clamp(FallenAt(y) - (floors.Contains(y + 1) ? site.Between(0, 2) : 0), 0, most);
            if (fallen > 0)
            {
                canvas.Hollow(fellAtLeft ? site.Left : site.Right - fallen + 1, y, fellAtLeft ? site.Left + fallen - 1 : site.Right, y, null);
            }
        }

        Storeys.JoinFloors(site, left, right, floors, 0.5f, hasLift);
        for (var x = 0; x < 3; x++)
        {
            site.SetGround(fellAtLeft ? site.Left + 2 + x : site.Right - 2 - x, ground + 1);
        }

        foreach (var atLeft in new[] { true, false })
        {
            if (atLeft ? !site.Deck.AtLeft : !site.Deck.AtRight)
            {
                continue;
            }

            if (atLeft == fellAtLeft)
            {
                var gap = Enumerable.Range(0, most + 1).First(i => canvas.Kind(atLeft ? site.Left + i : site.Right - i, deck - 1) != TileKind2D.Empty);
                RouteBuilder.Planks(canvas, atLeft ? site.Left : site.Right - gap + 1, [.. Enumerable.Repeat(deck, gap)], site.Tiles, x => site.HasRoomForPost(x, deck));
                canvas.Hollow(atLeft ? site.Left + gap : site.Right - gap, deck, atLeft ? site.Left + gap : site.Right - gap, deck + 3, null);
            }
            else
            {
                Storeys.Door(site, atLeft ? site.Left : site.Right, atLeft ? site.Left : site.Right, deck);
            }
        }

        DropLoosePieces(site, ground, roof);
    }

    /// <summary>Takes away the walls that the broken edge and the windows have cut off from the rest.</summary>
    private static void DropLoosePieces(PlaceSite site, int ground, int roof)
    {
        var canvas = site.Canvas;
        var joined = new HashSet<Vector2i>();
        var open = new Stack<Vector2i>(Enumerable.Range(site.Left, site.Width).Select(x => new Vector2i(x, ground)));
        while (open.TryPop(out var cell))
        {
            if (cell.X >= site.Left && cell.X <= site.Right && cell.Y >= ground && cell.Y < roof && canvas.IsWall(cell.X, cell.Y) && joined.Add(cell))
            {
                open.Push(new(cell.X - 1, cell.Y));
                open.Push(new(cell.X + 1, cell.Y));
                open.Push(new(cell.X, cell.Y - 1));
                open.Push(new(cell.X, cell.Y + 1));
            }
        }

        for (var x = site.Left; x <= site.Right; x++)
        {
            for (var y = ground; y < roof; y++)
            {
                if (canvas.IsWall(x, y) && !joined.Contains(new(x, y)))
                {
                    canvas.Hollow(x, y, x, y, null);
                }
            }
        }
    }

    private static void BuildTwoBlocks(PlaceSite site, int ground, int roof)
    {
        const int Wall = 1, Gap = 6;
        var (canvas, tiles, deck) = (site.Canvas, site.Tiles, site.Deck.Row);
        var widest = (site.Width - Gap) / 2;
        var (a, b) = (site.Between(9, widest), site.Between(9, widest));
        var (bridgeLeft, bridgeRight) = (site.Left + a, site.Right - b);
        var hasLift = Math.Max(a, b) >= (2 * Storeys.ClimbWidth) + (2 * Wall) && site.Chance(0.6f);
        var shared = Storeys.Floors(site, LowestStorey, HighestStorey, hasLift, ground, deck);
        var lower = site.Between(deck + 5, roof - 2);
        var isLeftHigher = site.Chance(0.5f);
        foreach (var isLeft in new[] { true, false })
        {
            var (left, right, top) = isLeft ? (site.Left, bridgeLeft - 1, isLeftHigher ? roof : lower) : (bridgeRight + 1, site.Right, isLeftHigher ? lower : roof);
            List<int> floors = [.. shared, .. Storeys.Floors(site, LowestStorey, HighestStorey, false, deck, top).Skip(1)];
            Storeys.Shell(site, left, right, ground, top, Wall);
            Storeys.Doors(site, left, right, ground, Wall);
            AddWindows(site, left + Wall, right - Wall, floors);
            Storeys.LayFloors(site, left + Wall, right - Wall, floors);
            Storeys.JoinFloors(site, left + Wall, right - Wall, floors, 0.5f, hasLift && isLeft == a >= b);
            canvas.Rock(left, top, left, top, tiles.Wall);
            canvas.Rock(right, top, right, top, tiles.Wall);
            if (isLeft ? site.Deck.AtLeft : site.Deck.AtRight)
            {
                Storeys.Door(site, isLeft ? site.Left : site.Right, isLeft ? site.Left : site.Right, deck);
            }
        }

        Storeys.Door(site, bridgeLeft - 1, bridgeLeft - 1, deck);
        Storeys.Door(site, bridgeRight + 1, bridgeRight + 1, deck);
        canvas.Rock(bridgeLeft, deck - 1, bridgeRight, deck - 1, tiles.Wall);
        for (var x = bridgeLeft; x <= bridgeRight; x++)
        {
            canvas.Hollow(x, deck - ((x - bridgeLeft) % 4 is 0 or 3 ? 2 : 3), x, deck - 2, tiles.Back);
        }
    }

    /// <summary>Rows of windows in the back wall, through which the sky shows. Some are gone dark.</summary>
    private static void AddWindows(PlaceSite site, int left, int right, List<int> floors)
    {
        const int Pitch = 5;
        var count = (right - left) / Pitch;
        var margin = (right - left + 1 - (count * Pitch) + 3) / 2;
        foreach (var floor in floors.SkipLast(1))
        {
            for (var i = 0; i < count; i++)
            {
                if (site.Chance(0.75f))
                {
                    var x = left + margin + (i * Pitch);
                    site.Canvas.Hollow(x, floor + 2, x + 1, floor + 3, null);
                }
            }
        }
    }
}
