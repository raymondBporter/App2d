using App2d.Core.Rendering;

namespace App2d.WorldGeneration;

internal sealed record AreaPalette(Color4b Ground, Color4b Surface, Color4b Sky, Color4b Ridge)
{
    private static readonly Dictionary<string, AreaPalette> Styles = new()
    {
        ["area-plains"]     = Colors("#865744", "#a1c550", "#83cef0", "#619981"),
        ["area-forest"]     = Colors("#493f38", "#6ba34a", "#8dcabb", "#376f61"),
        ["area-swamp"]      = Colors("#393c33", "#959b46", "#9caa89", "#495f56"),
        ["area-desert"]     = Colors("#cb8b53", "#ffdb8b", "#f6c485", "#c4805b"),
        ["area-mountain"]   = Colors("#494e61", "#98a4ae", "#95b8d2", "#566987"),
        ["area-snow"]       = Colors("#7ca4c3", "#fafcff", "#d8ebff", "#829bc7"),
        ["area-graveyard"]  = Colors("#393343", "#797285", "#9d96b2", "#554e6a"),
        ["area-brute-camp"] = Colors("#744438", "#cda262", "#edaf88", "#916058"),
        ["area-orc-city"]   = Colors("#493430", "#b16c4c", "#db866f", "#6c4549"),
        ["area-town"]       = Colors("#736153", "#d2b583", "#a9daef", "#789989")
    };

    public static AreaPalette? For(string id) => Styles.GetValueOrDefault(id);

    private static AreaPalette Colors(string ground, string surface, string sky, string ridge) =>
        new(ColorExtensions.FromHexRgb(ground), ColorExtensions.FromHexRgb(surface),
            ColorExtensions.FromHexRgb(sky), ColorExtensions.FromHexRgb(ridge));
}
