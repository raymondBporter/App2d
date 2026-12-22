using App2d.Core.Tiles;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.WorldGeneration.Places;

internal enum PlaceLevel { Ground, Down, Up }

internal enum RouteLevel { Ground, Cave, High }

/// <summary>Where a route can join a place. The floor is the first floor tile outside the place, and the direction points away from it.</summary>
internal readonly record struct Doorway(Vector2i Floor, int Direction, RouteLevel Level);

/// <summary>A spot where a way up (1) or down (-1) leaves the ground.</summary>
internal readonly record struct Way(int X, int Direction);

/// <summary>Where bridges reach a place that stands above the ground: the row that the player walks in, and the sides that have one.</summary>
internal readonly record struct Deck(int Row, bool AtLeft, bool AtRight);

/// <summary>A kind of place. It is built from rules, so two of a kind are related but never alike.</summary>
internal abstract class Place
{
    /// <summary>The name that recipes use.</summary>
    public abstract string Id { get; }

    public abstract PlaceLevel Level { get; }

    public abstract Interval<int> Width { get; }

    /// <summary>How many clearly different versions there are.</summary>
    public virtual int Shapes => 1;

    /// <summary>Whether it takes up the ground over its whole width. A cave deep below leaves room for another place above it.</summary>
    public virtual bool IsOnGround => Level != PlaceLevel.Down;

    /// <summary>Whether the ground through it stays as level as it was, which is all that the start of the world allows.</summary>
    public virtual bool KeepsGround => false;

    /// <summary>Whether it leads up (1) or down (-1) far enough to join another level, or neither (0).</summary>
    public virtual int WayDirection => 0;

    /// <summary>
    /// For a low thing with walls, over which bridges go: how many columns from its sides the outer walls may stand. Null when it
    /// has none.
    /// </summary>
    public virtual int? WallsWithin => null;

    /// <summary>How many columns at each end need level ground, or null when all of them do.</summary>
    public virtual int? LevelEnds => null;

    /// <summary>How high above the ground a bridge may reach a place that leads up.</summary>
    public virtual Interval<int> DeckRise(int width) => default;

    public abstract void Build(PlaceSite site);

    public static ImmutableArray<Place> All { get; } =
    [
        new Terraces(), new RockArch(), new SpikePit(), new SmallRuin(),
        new CaveMouth(), new Tunnel(), new Cavern(), new Shaft(), new Burrow(), new DeepLoop(),
        new Mountain(), new GiantTrees(), new CastleTower(), new RuinedBuilding(),
    ];

    public static Place Require(string id) =>
        All.SingleOrDefault(place => string.Equals(place.Id, id, StringComparison.Ordinal)) ??
        throw new InvalidOperationException($"Place '{id}' does not exist.");
}

/// <summary>Everything a place may see and touch: its own columns, and the two lines that the zone follows.</summary>
internal sealed class PlaceSite(WorldCanvas canvas, ZoneTiles tiles, Random random, ZoneLines lines, int left, int width, int shape, Deck deck = default)
{
    /// <summary>How far a lift rises, in tiles.</summary>
    public const int LiftTravel = 10;

    private readonly List<Doorway> _doorways = [];
    private readonly List<Way> _ways = [];
    private readonly List<Vector2i> _trees = [];
    private readonly List<Vector2i> _lifts = [];

    public WorldCanvas Canvas { get; } = canvas;
    public ZoneTiles Tiles { get; } = tiles;
    public Random Random { get; } = random;
    public int Left { get; } = left;
    public int Width { get; } = Ensure.Positive(width);
    public int Right => Left + Width - 1;
    public int Shape { get; } = shape;
    /// <summary>It is fixed before any place is built, so building one again moves no bridge.</summary>
    public Deck Deck { get; } = deck;

    public IReadOnlyList<Doorway> Doorways => _doorways;
    public IReadOnlyList<Way> Ways => _ways;
    public IReadOnlyList<Vector2i> Trees => _trees;
    public IReadOnlyList<Vector2i> Lifts => _lifts;

    /// <summary>The row in which the player walks along the ground. Other places may change it in their columns, so a cave below them asks for the lowest ground.</summary>
    public int GroundAt(int x) => lines.Ground[x - lines.Left];

    /// <summary>How low the ground can be, whatever stands on it.</summary>
    public int LowestGroundAt(int x) => lines.LowestGround[x - lines.Left];

    /// <summary>The row that the caves of the zone follow, between the caves at its gates. It is always well below the ground.</summary>
    public int CaveAt(int x) => lines.Cave[x - lines.Left];

    /// <summary>Raises or lowers the ground in one of the place's own columns.</summary>
    public void SetGround(int x, int row)
    {
        ref var ground = ref lines.Ground[Ensure.InRange(x, Left, Right) - lines.Left];
        if (row > ground)
        {
            Canvas.Rock(x, ground, x, row - 1, Tiles.Ground);
        }
        else if (row < ground)
        {
            Canvas.Hollow(x, row, x, ground - 1, null);
        }

        ground = row;
    }

    /// <summary>
    /// Whether a post under a floor stands free, and not right beside a wall for some way down. Only the place's own columns
    /// count, because the others may change without it.
    /// </summary>
    public bool HasRoomForPost(int x, int floor)
    {
        const int Long = 8;
        var bottom = floor - 2;
        while (bottom > 0 && !Canvas.Kind(x, bottom).IsSolid())
        {
            bottom--;
        }

        return Enumerable.Range(1, RouteBuilder.PostClearance).All(distance => !IsBesideWall(distance) && !IsBesideWall(-distance));

        bool IsBesideWall(int side) => IsOwn(x + side) &&
            Enumerable.Range(bottom, floor - 1 - bottom).Count(y => Canvas.IsWall(x + side, y) && !(IsOwn(x - Math.Sign(side)) && Canvas.IsWall(x - Math.Sign(side), y))) >= Long;

        bool IsOwn(int column) => column >= Left && column <= Right;
    }

    public void AddDoorway(Doorway doorway) => _doorways.Add(doorway);

    /// <summary>A way up (1) or down (-1) leaves the ground here.</summary>
    public void AddWay(int x, int direction) => _ways.Add(new(x, direction));

    public void AddTree(Vector2i root) => _trees.Add(root);

    /// <summary>A lift rests on the floor in this row, with its middle in this column. It is 3 columns wide and rises <see cref="LiftTravel"/> rows.</summary>
    public void AddLift(Vector2i bottom) => _lifts.Add(bottom);

    /// <summary>A random number from one value to another, both included.</summary>
    public int Between(int minimum, int maximum) => Random.Next(minimum, maximum + 1);

    public bool Chance(float share) => Random.NextSingle() < share;

    /// <summary>Opens the cave route at both sides of the place, in the rows of its first and last floor.</summary>
    public void AddCaveDoorways(int leftRow, int rightRow)
    {
        AddDoorway(new(new(Left - 1, leftRow), -1, RouteLevel.Cave));
        AddDoorway(new(new(Right + 1, rightRow), 1, RouteLevel.Cave));
    }

    /// <summary>Opens the high route at each side of the place that has a bridge.</summary>
    public void AddHighDoorways()
    {
        if (Deck.AtLeft)
        {
            AddDoorway(new(new(Left - 1, Deck.Row), -1, RouteLevel.High));
        }

        if (Deck.AtRight)
        {
            AddDoorway(new(new(Right + 1, Deck.Row), 1, RouteLevel.High));
        }
    }
}

/// <summary>The rows that a zone's ground and its caves follow, from its left border on.</summary>
internal sealed record ZoneLines(int Left, int[] Ground, int[] Cave)
{
    /// <summary>The ground before any place changed it, less the deepest pit. Caves go by it, so they stay the same when a place above them is built again.</summary>
    public ImmutableArray<int> LowestGround { get; } = [.. Ground.Select(row => row - SpikePit.Depth)];
}
