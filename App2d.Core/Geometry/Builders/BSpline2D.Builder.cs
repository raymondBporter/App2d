using App2d.Core.Geometry.Builders;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Curves;

[System.Text.Json.Serialization.JsonConverter(typeof(GeometryJsonConverterFactory))]
public readonly partial record struct BSpline2D
{
    public void Validate()
    {
        Ensure.Positive(Degree);
        Ensure.ThrowIf(ControlPoints.Length <= Degree, $"A degree-{Degree} B-spline needs at least {(long)Degree + 1} control points.", "controlPoints");
        foreach (var point in ControlPoints) Ensure.Finite(point, "controlPoints");
    }
    public static class Builder
    {
        public static BSpline2D Create(IEnumerable<Vector2f> controlPoints, int degree = 3)
        {
            return new BSpline2D(controlPoints, degree).Validated();
        }
    }
}
