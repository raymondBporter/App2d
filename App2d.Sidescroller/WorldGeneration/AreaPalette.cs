using App2d.Core.Rendering;
using App2d.Simulation.Level;

namespace App2d.WorldGeneration;

internal sealed record AreaPalette(Color4b Ground, Color4b Surface, Color4b Sky, Color4b Ridge)
{
    /// <summary>Shared warm-dark comic ink matching the hero and creature linework.</summary>
    public static readonly Color4b Ink = ColorExtensions.FromHexRgb("#231c24");

    /// <summary>Half-width in tiles over which adjacent biomes blend colors and strata.</summary>
    public const float TransitionHalfWidth = 10f;

    private static readonly Dictionary<string, AreaPalette> Styles = new()
    {
        ["area-plains"]     = Colors("#865744", "#9bc24c", "#83cef0", "#619981"),
        ["area-forest"]     = Colors("#51433a", "#659e48", "#8dcabb", "#376f61"),
        ["area-jungle"]     = Colors("#4f382b", "#2eb86b", "#79d9c8", "#1e7d5a"),
        ["area-swamp"]      = Colors("#3f4237", "#8c9646", "#9caa89", "#495f56"),
        ["area-desert"]     = Colors("#cc8d54", "#f7d586", "#f6c485", "#c4805b"),
        ["area-mountain"]   = Colors("#52586c", "#9da8b3", "#95b8d2", "#566987"),
        ["area-snow"]       = Colors("#7ba2c2", "#f6fbff", "#d8ebff", "#829bc7"),
        ["area-graveyard"]  = Colors("#3e384a", "#7e778c", "#9d96b2", "#554e6a"),
        ["area-brute-camp"] = Colors("#78483b", "#cfa361", "#edaf88", "#916058"),
        ["area-orc-city"]   = Colors("#4f3834", "#b56e4d", "#db866f", "#6c4549"),
        ["area-town"]       = Colors("#7a685b", "#d6bb8b", "#a9daef", "#789989")
    };

    public static AreaPalette? For(string id) => Styles.GetValueOrDefault(id);

    public static AreaPalette Lerp(AreaPalette a, AreaPalette b, float t) =>
        new(Color4b.Lerp(a.Ground, b.Ground, t),
            Color4b.Lerp(a.Surface, b.Surface, t),
            Color4b.Lerp(a.Sky, b.Sky, t),
            Color4b.Lerp(a.Ridge, b.Ridge, t));

    /// <summary>
    /// Smoothly blends adjacent zone palettes across a border band, removing harsh vertical seams.
    /// Optional row-based jitter interlocks rock and earth strata organically across the transition.
    /// </summary>
    public static AreaPalette BlendAt(WorldPlan? plan, float column, string fallbackId, int? strataRow = null)
    {
        var fallback = For(fallbackId) ?? Styles["area-plains"];
        if (plan is null || plan.Zones.Length < 2) return fallback;

        var jitter = strataRow is { } row
            ? ((GrassPlacement.Seed(row, 17) % 3) - 1) * 0.45f
            : 0f;
        var sample = column + jitter;

        for (var i = 1; i < plan.Zones.Length; i++)
        {
            var border = plan.Zones[i].Left;
            var distance = sample - border;
            if (MathF.Abs(distance) >= TransitionHalfWidth) continue;
            var left = For("area-" + plan.Zones[i - 1].Recipe);
            var right = For("area-" + plan.Zones[i].Recipe);
            if (left is null || right is null) return fallback;
            var u = Math.Clamp((distance + TransitionHalfWidth) / (2f * TransitionHalfWidth), 0f, 1f);
            var smooth = u * u * (3f - 2f * u);
            return Lerp(left, right, smooth);
        }

        return fallback;
    }

    /// <summary>Returns the dominant biome id at a tile, with organic jitter near a zone border so textures weave together.</summary>
    public static string StyleIdAt(WorldPlan? plan, int x, int y, string fallbackId)
    {
        if (plan is null || plan.Zones.Length < 2) return fallbackId;
        var jitter = ((GrassPlacement.Seed(x / 2, y) % 7) - 3) * 1.4f;
        var sample = x + jitter;
        for (var i = 1; i < plan.Zones.Length; i++)
        {
            var border = plan.Zones[i].Left;
            if (MathF.Abs(x - border) >= TransitionHalfWidth) continue;
            return sample < border ? "area-" + plan.Zones[i - 1].Recipe : "area-" + plan.Zones[i].Recipe;
        }

        return fallbackId;
    }

    private static AreaPalette Colors(string ground, string surface, string sky, string ridge) =>
        new(ColorExtensions.FromHexRgb(ground), ColorExtensions.FromHexRgb(surface),
            ColorExtensions.FromHexRgb(sky), ColorExtensions.FromHexRgb(ridge));
}
