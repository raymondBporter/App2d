using App2d.Core.Rendering;

namespace App2d.Views.Level;

internal static class RescueTrailView
{
    private static readonly Color4b Leaf = new(103, 153, 66);

    public static void DrawTerrain(Renderer2D r)
    {
        var box = r.View.VisibleWorldBounds;
        void Fill(float x, float y, float right, float top, Color4b c) =>
            r.DrawWorldRectangle(Core.Geometry.Primitives.Rect2f.Create(new(x, y), new(right, top)), c);
        Fill(0, -512, 3840, 0, new(105, 60, 50));
        Fill(0, -86, 3840, 0, new(147, 80, 52));
        Fill(0, -37, 3840, 0, new(182, 103, 60));
        for (int i = Math.Max(0, (int)box.Min.X / 42 - 1); i <= Math.Min(91, (int)box.Max.X / 42 + 1); i++)
        {
            int x = i * 42;
            int n = (i * 171 + 11 * i * i) % 53;
            r.DrawWorldConvexPolygon([new(x, -85), new(x + 9 + n / 3, -100 - n), new(x + 45, -85)], new(147, 80, 52));
            r.DrawWorldConvexPolygon([new(x, -35), new(x + 21, -39 - n / 3), new(x + 43, -35)], new(182, 103, 60));
            r.DrawWorldDisk(new(x + n / 2, -56 - n), 2 + n % 5, new(99, 54, 46));
            r.DrawWorldDisk(new(x + 31, -26 - n % 12), 1 + n % 3, new(225, 142, 81));
            r.DrawWorldConvexPolygon([new(x, -10), new(x + 28, -13 - n % 11), new(x + 45, -10)], new(60, 87, 50));
        }
        Fill(0, -14, 3840, 0, FrontierView.Ink);
        Fill(0, -11, 3840, 0, Leaf);
        Fill(0, -4, 3840, 0, new(195, 213, 99));
        Fill(0, 0, 32, 1536, FrontierView.Ink);
        Fill(3808, 0, 3840, 1536, FrontierView.Ink);
        foreach (var (column, height, count) in RescueTrail.Ledges)
        {
            var x = column * 32;
            var y = (height + 1) * 32;
            if (x > box.Max.X || x + count * 32 < box.Min.X) continue;
            FrontierView.Plank(r, new(x, y - 9), new(x + count * 32, y - 9), 14);
            for (int i = 0; i < count; i++)
            {
                FrontierView.Plank(r, new(x + i * 32 + 1, y - 4), new(x + i * 32 + 31, y - 4), 5);
                r.DrawWorldDisk(new(x + i * 32 + 16, y - 11), 2, FrontierView.Ink);
            }
        }
    }
}
