namespace App2d.WorldGeneration.Places;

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
