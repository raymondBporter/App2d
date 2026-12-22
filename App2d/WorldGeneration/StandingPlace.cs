using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.WorldGeneration;

/// <summary>Where the player can stand, for a click on the picture of a world and for a world that changed under the player's feet.</summary>
internal static class StandingPlace
{
    /// <summary>A branch of a giant tree is chosen only when it is this many tiles nearer than any floor.</summary>
    private const float BranchHandicap = 10f;
    /// <summary>The columns to each side that are looked at first. For most spots they are enough, and a click has to be quick.</summary>
    private const int FirstLook = 16;

    /// <summary>Where the middle of the player is when its feet are in a tile that has a floor below it.</summary>
    public static Vector2f On(Vector2i floor, Traversal traversal) =>
        new((floor.X + 0.5f) * traversal.TileSize, (floor.Y * traversal.TileSize) + (traversal.PlayerColliderSize.Y / 2f) + traversal.GroundProbeDistance);

    /// <summary>The tile in which a player who is at such a place has its feet.</summary>
    public static Vector2i FloorAt(Vector2f place, Traversal traversal) =>
        new((int)MathF.Floor(place.X / traversal.TileSize), (int)MathF.Round((place.Y - (traversal.PlayerColliderSize.Y / 2f) - traversal.GroundProbeDistance) / traversal.TileSize));

    /// <summary>The place for the middle of the player that is nearest to a wanted one, in the open and on a floor. Whether the player could walk there is not asked.</summary>
    public static Vector2f Nearest(IChunkedTileMap2D map, IEnumerable<GiantTree> trees, Traversal traversal, Vector2f wanted)
    {
        Ensure.NotNull(map);
        Ensure.NotNull(traversal);
        Ensure.Finite(wanted);
        GiantTree[] all = [.. trees];
        var middle = (int)Math.Clamp((wanted.X - map.Origin.X) / map.TileSize, 0f, map.Width - 1f);
        for (var look = FirstLook; ; )
        {
            var (left, right) = (Math.Max(0, middle - look), Math.Min(map.Width - 1, middle + look));
            var grid = ReachGrid.From(map, all, left, right - left + 1);
            var (nearest, distance) = (Vector2f.Zero, float.PositiveInfinity);
            for (var x = left; x <= right; x++)
            {
                // The grid is open above the map, but the player's head belongs inside.
                for (var y = 1; y + traversal.StandingPassageTiles <= map.Height; y++)
                {
                    if (!IsPlace(grid, x, y, traversal.StandingPassageTiles))
                    {
                        continue;
                    }

                    var place = map.Origin + On(new(x, y), traversal);
                    var away = ((place - wanted).Length() / map.TileSize) + (grid.IsBranch(x, y - 1) ? BranchHandicap : 0f);
                    if (away < distance)
                    {
                        (nearest, distance) = (place, away);
                    }
                }
            }

            // Every column that was left out is farther to the side than this.
            if (distance <= look || (left == 0 && right == map.Width - 1))
            {
                return float.IsFinite(distance) ? nearest : throw Ensure.Create("The map has no floor to stand on.");
            }

            look = (int)MathF.Min(map.Width, float.IsFinite(distance) ? MathF.Ceiling(distance) : look * 2);
        }
    }

    /// <summary>Stricter than the reach check, which lets the body be in planks, because there it only passes through them.</summary>
    private static bool IsPlace(ReachGrid grid, int x, int y, int headroom)
    {
        if ((grid[x, y - 1] & (ReachCell.Solid | ReachCell.Plank)) == 0)
        {
            return false;
        }

        for (var row = y; row < y + headroom; row++)
        {
            if ((grid[x, row] & ~ReachCell.Ladder) != 0)
            {
                return false;
            }
        }

        return true;
    }
}
