using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Core.Rendering;

/// <summary>Material data evaluated by the MonoGame renderer in object space.</summary>
public interface IShader2D
{
    Color4b BaseColor { get; }
    Color4b GetVertexColor(Vector2f position, Rect2f bounds) => BaseColor;
}

public sealed class SolidColorShader(Color4b color) : IShader2D
{
    public Color4b BaseColor { get; } = color;
}

public sealed class LinearGradientShader(Color4b startColor, Color4b endColor) : IShader2D
{
    public Color4b BaseColor => Color4b.White;
    public Color4b GetVertexColor(Vector2f position, Rect2f bounds) =>
        SampleY(startColor, endColor, position.Y, bounds.Min.Y, bounds.Max.Y);

    internal static Color4b SampleY(Color4b top, Color4b bottom, float y, float min, float max) =>
        Color4b.Lerp(top, bottom, max > min ? Realf.Clamp01((max - y) / (max - min)) : 0f);
}
