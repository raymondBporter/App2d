using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.WorldGeneration;

/// <summary>Joins a floor that the player cannot reach to one that it can, with one short ladder. It is a safety net: places are meant to be right already.</summary>
internal static class ZoneRepair
{
    public const int LongestLadder = 12;

    /// <summary>The length of the ladder it drew, or null when none of at most <see cref="LongestLadder"/> tiles joins the floor to a reached one.</summary>
    public static int? TryJoin(WorldCanvas canvas, ReachCheck check, ReachResult reach, FloorSpan lost, ZoneTiles tiles)
    {
        Ensure.NotNull(canvas);
        bool IsLost(int x, int y) => y == lost.Y && x >= lost.X && x < lost.X + lost.Length;
        bool IsReached(int x, int y) => check.CanStand(x, y) && reach.IsReached(x, y);

        (int X, int Low, int High, int Rock)? best = null;
        for (var x = Math.Max(check.Grid.Left, lost.X - 1); x <= Math.Min(check.Grid.Left + check.Grid.Width - 1, lost.X + lost.Length); x++)
        {
            for (var length = 1; length <= LongestLadder; length++)
            {
                if (IsReached(x, lost.Y - length) && IsTop(check.Grid, x, lost.Y, IsLost))
                {
                    Consider(x, lost.Y - length, lost.Y);
                }

                if (IsLost(x, lost.Y) && IsTop(check.Grid, x, lost.Y + length, IsReached))
                {
                    Consider(x, lost.Y, lost.Y + length);
                }
            }
        }

        if (best is not var (column, low, high, _))
        {
            return null;
        }

        for (var y = low; y < high; y++)
        {
            if (canvas.Kind(column, y).IsSolid())
            {
                // A ladder keeps the back wall it finds, and rock has none.
                canvas.Hollow(column, y, column, y, canvas.BackWall(column, low) ?? tiles.Back);
            }
        }

        canvas.Ladder(column, low, high - 1, tiles.Ground);
        return high - low;

        // The shortest ladder is best, and of two alike the one that breaks through less rock.
        void Consider(int x, int low, int high)
        {
            var rock = 0;
            for (var y = low; y < high; y++)
            {
                if ((check.Grid[x, y] & ReachCell.Spikes) != 0)
                {
                    return;
                }

                rock += (check.Grid[x, y] & ReachCell.Solid) != 0 ? 1 : 0;
            }

            if (best is not { } other || (high - low, rock).CompareTo((other.High - other.Low, other.Rock)) < 0)
            {
                best = (x, low, high, rock);
            }
        }
    }

    /// <summary>Whether a ladder can end at a floor: in the floor itself, or right beside it with room to jump off.</summary>
    private static bool IsTop(ReachGrid grid, int x, int y, Func<int, int, bool> isFloor)
    {
        if (isFloor(x, y))
        {
            return true;
        }

        return (isFloor(x - 1, y) || isFloor(x + 1, y)) && Enumerable.Range(y, 3).All(row => (grid[x, row] & (ReachCell.Solid | ReachCell.Spikes)) == 0);
    }
}
