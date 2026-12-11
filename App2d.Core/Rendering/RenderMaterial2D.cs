using App2d.Core.Validation;

namespace App2d.Core.Rendering;

/// <summary>The line round a shape or piece: its colour, as "#rrggbb", and its width in local units.</summary>
public sealed record RenderOutline2D(string? Color = null, float? Width = null) : IValidatable
{
    public void Validate()
    {
        if (Color is not null) ColorExtensions.FromHexRgb(Color);
        Ensure.NonNegative(Width ?? 0, nameof(Width));
    }
}

/// <summary>
/// Shared paint for character pieces and world objects: a solid or vertical-gradient fill, an optional line width for paths,
/// and an optional outline. Colours are "#rrggbb"; anything left out is not drawn.
/// </summary>
public sealed record RenderMaterial2D : IValidatable
{
    public string? Fill { get; init; }
    /// <summary>Optional bottom colour for a vertical gradient fill; requires <see cref="Fill"/> as the top colour.</summary>
    public string? GradientEnd { get; init; }
    public float? StrokeWidth { get; init; }
    public RenderOutline2D? Outline { get; init; }

    /// <summary>The colour this material fills with, or strokes a path in.</summary>
    public Color4b? FillColor => Fill is { } hex ? ColorExtensions.FromHexRgb(hex) : null;
    internal Color4b? GradientEndColor => GradientEnd is { } hex ? ColorExtensions.FromHexRgb(hex) : null;

    /// <summary>The colour and positive width this material edges with, when it has an outline.</summary>
    public (Color4b Color, float Width)? Edge =>
        Outline is { Color: { } hex, Width: > 0 and var width } ? (ColorExtensions.FromHexRgb(hex), width) : null;

    /// <summary>Creates the 2D fill shader for this material, or null when it has no fill.</summary>
    public IShader2D? ToShader()
    {
        if (FillColor is not { } start) return null;
        return GradientEndColor is { } end
            ? new LinearGradientShader(start, end)
            : new SolidColorShader(start);
    }

    public void Validate()
    {
        if (Fill is not null) ColorExtensions.FromHexRgb(Fill);
        if (GradientEnd is not null)
        {
            if (Fill is null) throw new InvalidDataException("A gradient material needs a fill start colour.");
            ColorExtensions.FromHexRgb(GradientEnd);
        }
        Ensure.NonNegative(StrokeWidth ?? 0, nameof(StrokeWidth));
        Outline?.Validate();
    }
}
