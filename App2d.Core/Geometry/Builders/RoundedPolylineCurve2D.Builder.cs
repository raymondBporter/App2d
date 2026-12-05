using App2d.Core.Geometry.Builders;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Curves;

[System.Text.Json.Serialization.JsonConverter(typeof(GeometryJsonConverterFactory))]
public readonly partial record struct RoundedPolylineCurve2D
{
    public void Validate() => Validate(Points, Softness);

    private static void Validate(ReadOnlySpan<Vector2f> points, float softness)
    {
        Ensure.ThrowIf(points.Length < 2, "A rounded polyline needs at least two points.", nameof(points));
        foreach (var point in points)
        {
            Ensure.Finite(point, nameof(points));
        }

        Ensure.InRange(softness, 0f, 1f, nameof(softness));
    }

    /// <summary>Stateless validated construction.</summary>
    public static class Builder
    {
        public static RoundedPolylineCurve2D Create(IEnumerable<Vector2f> points, float softness = 1) => new RoundedPolylineCurve2D(points, softness).Validated();
    }
}
