using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>Source geometry for a union of convex parts. Construction only snapshots its input.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record CompositeShape2D : FiniteShape2D, ISimilarityTransformable2D<CompositeShape2D>
{
    private readonly Shape2D[]? _parts;
    internal object PartsIdentity => _parts!;
    private static readonly ConditionalWeakTable<Shape2D[], Dictionary<int, float>> UnionAreas = [];

    public override GeometryKind Kind => GeometryKind.Composite;

    public CompositeShape2D() { }

    public CompositeShape2D(Shape2D[] parts, bool includeOverlap = true, int areaOutlineSegments = ShapeArea2D.DefaultOutlineSegments)
    {
        _parts = parts?.ToArray();
        IncludeOverlap = includeOverlap;
        AreaOutlineSegments = areaOutlineSegments;
    }

    public ReadOnlySpan<Shape2D> Parts { get => _parts; init => _parts = value.ToArray(); }
    public bool IncludeOverlap { get; init; } = true;
    public int AreaOutlineSegments { get; init; } = ShapeArea2D.DefaultOutlineSegments;

    public override void Validate()
    {
        Ensure.ThrowIfTooShort(Parts, 1, "parts");
        Ensure.ThrowIfContainsNull(Parts, "parts");
        Ensure.GreaterThanOrEqual(AreaOutlineSegments, 3);
        foreach (var part in Parts)
        {
            if (part is not ConvexShape2D) throw new InvalidOperationException("Composite parts must be convex.");
            part.Validate();
        }
    }

    public static CompositeShape2D Create(IEnumerable<ConvexShape2D> parts, bool includeOverlap = true, int areaOutlineSegments = ShapeArea2D.DefaultOutlineSegments) =>
        new CompositeShape2D([.. Ensure.RequireNotNull(parts)], includeOverlap, areaOutlineSegments).Validated();

    public override CompositeShape2D Transform(Similarity2D pose)
    {
        pose.Validate();
        var parts = new ConvexShape2D[Parts.Length];
        for (var i = 0; i < parts.Length; i++)
            parts[i] = ((ConvexShape2D)Parts[i]).Transform(pose);

        return Create(parts, IncludeOverlap, AreaOutlineSegments);
    }

    public override float Area
    {
        get
        {
            if (IncludeOverlap)
            {
                var area = 0f;
                foreach (var part in Parts) area += part.Area;
                return area;
            }
            var areas = UnionAreas.GetValue(_parts!, static _ => []);
            lock (areas)
            {
                if (!areas.TryGetValue(AreaOutlineSegments, out var area))
                {
                    area = ShapeArea2D.Union(_parts!.Cast<ConvexShape2D>().ToArray(), AreaOutlineSegments);
                    areas[AreaOutlineSegments] = area;
                }
                return area;
            }
        }
    }

    public override float Diameter => ShapeDiameter2D.Calculate(this);

    public override bool ContainsPoint(Vector2f point)
    {
        foreach (var part in Parts) if (part.ContainsPoint(point)) return true;
        return false;
    }
}
