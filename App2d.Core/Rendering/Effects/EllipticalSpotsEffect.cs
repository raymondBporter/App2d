using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Rendering;

/// <summary>
/// Scatters ellipses across the resting shape's bounds; overhanging spots are clipped to its silhouette.
/// Radii are in artwork units. With MaxRadii set, each spot's radii interpolate between the two sizes.
/// </summary>
public sealed record EllipticalSpotsEffect(string Fill, int Seed, int Count, Vector2f Radii, Vector2f? MaxRadii = null) : MarkingEffect2D
{
    // Preserve the axes in which the seeded centers were generated when the artwork is turned or reflected.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public float Rotation { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Mirrored { get; init; }

    private Similarity2D PatternFrame => Similarity2D.FromRotation(Rotation).WithMirrored(Mirrored);

    public override void Validate()
    {
        ColorExtensions.FromHexRgb(Fill);
        Ensure.NonNegative(Count);
        Ensure.Positive(Radii);
        Ensure.Finite(Rotation);
        if (MaxRadii is { } max)
        {
            Ensure.Positive(max, nameof(MaxRadii));
            Ensure.ThrowIf(max.X < Radii.X || max.Y < Radii.Y, "Maximum spot radii must cover the minimum radii.", nameof(MaxRadii));
        }
    }

    public override void Prepare(Shape2D shape, List<PaintPatch> output)
    {
        Validate();
        var frame = PatternFrame;
        var patternShape = frame == Similarity2D.Identity ? shape : shape.Transform(Similarity2D.Identity.RelativeTo(frame));
        var bounds = patternShape.GetBoundingRect();
        bounds.Validate();

        var state = unchecked((uint)Seed);
        for (var i = 0; i < Count; i++)
        {
            var center = new Vector2f(float.Lerp(bounds.Min.X, bounds.Max.X, NextUnit(ref state)),
                float.Lerp(bounds.Min.Y, bounds.Max.Y, NextUnit(ref state)));
            var radius = Vector2f.Lerp(Radii, MaxRadii ?? Radii, NextUnit(ref state));
            output.Add(new(Fill, Ellipse2D.Create(radius, frame.TransformPoint(center), frame.XAxis)));
        }
    }

    public override RenderEffect2D Transformed(Similarity2D transform)
    {
        var frame = PatternFrame.Then(transform);
        return this with
        {
            Radii = Radii * transform.Scale,
            MaxRadii = MaxRadii * transform.Scale,
            Rotation = frame.Rotation,
            Mirrored = frame.IsMirrored
        };
    }

    // Fixed 32-bit LCG so a saved seed keeps its pattern across runtime versions.
    private static float NextUnit(ref uint state)
    {
        state = unchecked(1664525u * state + 1013904223u);
        return (state >> 8) * (1f / 16777216f);
    }
}
