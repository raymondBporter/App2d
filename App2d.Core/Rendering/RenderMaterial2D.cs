using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Rendering;

/// <summary>The line round a shape or piece: its colour, as "#rrggbb", and its width in local/world units.</summary>
public sealed record RenderOutline2D(string? Color = null, float? Width = null) : IValidatable
{
    [JsonIgnore]
    internal Color4b? DirectColor { get; init; }

    [JsonIgnore]
    internal Color4b? ResolvedColor => DirectColor ?? (Color is { } hex ? ColorExtensions.FromHexRgb(hex) : null);

    public void Validate()
    {
        if (Color is not null) ColorExtensions.FromHexRgb(Color);
        Ensure.NonNegative(Width ?? 0, nameof(Width));
    }
}

/// <summary>
/// Shared paint for character pieces and world objects: a solid or vertical-gradient fill, an optional line width
/// for paths, and an optional outline in local/world units. Authored colours are "#rrggbb"; runtime materials can use <see cref="FromColors"/>.
/// </summary>
public sealed record RenderMaterial2D : IValidatable
{
    public string? Fill { get; init; }
    /// <summary>Optional bottom colour for a vertical gradient fill; requires <see cref="Fill"/> as the top colour.</summary>
    public string? GradientEnd { get; init; }
    public float? StrokeWidth { get; init; }
    public RenderOutline2D? Outline { get; init; }

    [JsonIgnore]
    internal Color4b? DirectFill { get; init; }

    /// <summary>The colour this material fills with, or strokes a path in.</summary>
    [JsonIgnore]
    public Color4b? FillColor => DirectFill ?? (Fill is { } hex ? ColorExtensions.FromHexRgb(hex) : null);
    internal Color4b? GradientEndColor => GradientEnd is { } hex ? ColorExtensions.FromHexRgb(hex) : null;

    /// <summary>The colour and positive width (in local/world units) this material edges with, when it has an outline.</summary>
    [JsonIgnore]
    public (Color4b Color, float Width)? Edge =>
        Outline is { Width: > 0 and var width } outline && outline.ResolvedColor is { } color
            ? (color, width)
            : null;

    /// <summary>Builds a runtime material from straight-alpha colours, with outline width in local/world units.</summary>
    public static RenderMaterial2D FromColors(
        Color4b? fill = null,
        Color4b? outline = null,
        float outlineWidth = 2f)
    {
        if (fill is null && outline is null)
        {
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fill));
        }

        RenderOutline2D? edge = null;
        if (outline is { } line)
        {
            Ensure.Positive(outlineWidth);
            edge = new RenderOutline2D(Width: outlineWidth) { DirectColor = line };
        }

        return new RenderMaterial2D { DirectFill = fill, Outline = edge };
    }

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
            if (Fill is null && DirectFill is null) throw new InvalidDataException("A gradient material needs a fill start colour.");
            ColorExtensions.FromHexRgb(GradientEnd);
        }
        Ensure.NonNegative(StrokeWidth ?? 0, nameof(StrokeWidth));
        Outline?.Validate();
    }
}
