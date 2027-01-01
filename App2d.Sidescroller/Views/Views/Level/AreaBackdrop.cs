using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.WorldGeneration;

namespace App2d.Views.Level;

/// <summary>Finite skylines anchored to each area's elevation. Adjacent areas share the same horizon at a gate.</summary>
internal static class AreaBackdrop
{
    public static void AddTo(ParallaxBackground2D background, WorldPlan plan)
    {
        var styles = plan.Zones.Select(z => AreaPalette.For("area-" + z.Recipe)!).ToArray();
        Build(new ParallaxLayer2D(4), true);
        Build(new ParallaxLayer2D(1.3f), false);

        // Tint the entire silhouette together, even when both neighbors are visible from a small area.
        (Color4b Sky, Color4b Ridge) ColorsAt(float column)
        {
            for (var i = 1; i < styles.Length; i++)
            {
                var distance = column - plan.Zones[i].Left;
                if (distance >= 22) continue;
                var t = Math.Max(0, .5f + distance / 44);
                return (Color4b.Lerp(styles[i - 1].Sky, styles[i].Sky, t),
                    Color4b.Lerp(styles[i - 1].Ridge, styles[i].Ridge, t));
            }
            return (styles[^1].Sky, styles[^1].Ridge);
        }

        void Build(ParallaxLayer2D layer, bool distant)
        {
            var scale = WorldPlan.TileSize * layer.ScrollFactor;
            var sections = new List<Vector2f>();
            foreach (var area in plan.Zones)
            {
                var random = WorldSeeds.Stream(area.GroundSeed, distant ? "far" : "near");
                var jagged = area.Recipe is "mountain" or "snow";
                var count = Math.Max(6, (int)(area.Width * scale / (distant ? 210 : 150)));
                for (var i = 0; i < count; i++)
                {
                    var t = (float)i / count;
                    var edge = plan.Gates[area.Index + (t < .5f ? 0 : 1)].Ground;
                    var row = float.Lerp(area.Plateau!.Value, edge, Math.Abs(2 * t - 1));
                    var height = (distant ? 122 : 0) + random.Next(-70, jagged ? 270 : 105);
                    sections.Add(new((area.Left + area.Width * t) * scale, row * scale + height));
                }
            }
            sections.Insert(0, new(-3000, sections[0].Y));
            sections.Add(new(plan.Width * scale + 3000, sections[^1].Y));
            layer.Scene.Add(new RenderPass2D(renderer =>
            {
                var bounds = renderer.View.VisibleWorldBounds;
                var (sky, ridge) = ColorsAt(bounds.Center.X / scale);
                if (distant)
                    renderer.DrawWorldConvexPolygon([bounds.Min, new(bounds.Right, bounds.Min.Y), bounds.Max, new(bounds.Left, bounds.Max.Y)], sky);
                var color = Color4b.Lerp(ridge, sky, distant ? .55f : .16f);
                for (var i = 1; i < sections.Count; i++)
                {
                    var a = sections[i - 1];
                    var b = sections[i];
                    if (b.X < bounds.Left) continue;
                    if (a.X > bounds.Right) break;
                    renderer.DrawWorldConvexPolygon([new(a.X, -2000), new(b.X, -2000), b, a], color);
                }
            }));
            background.Add(layer);
        }
    }
}
