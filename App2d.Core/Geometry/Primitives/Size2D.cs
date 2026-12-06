using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>A finite, strictly positive width and height. The default value is invalid.</summary>
public readonly record struct Size2D : IValidatable
{
    [JsonConstructor]
    public Size2D(float width, float height)
    {
        Width = width;
        Height = height;
    }

    public float Width { get; }
    public float Height { get; }

    [JsonIgnore]
    public bool IsValid => float.IsFinite(Width) && Width > 0f && float.IsFinite(Height) && Height > 0f;

    public void Validate()
    {
        Ensure.Positive(Width);
        Ensure.Positive(Height);
    }

    public static Size2D Create(float width, float height) => new Size2D(width, height).Validated();

    public static Size2D FromVector2(Vector2f value) => Create(value.X, value.Y);

    public Vector2f ToVector2() => new(Width, Height);
}
