using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled simple polygon, including concave outlines, in either winding.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record SimplePolygon2D : FiniteShape2D, IInterpolatable<SimplePolygon2D, float>, ISimilarityTransformable2D<SimplePolygon2D>
{
    private const double TriangulationTolerance = 1e-8;
    private readonly Vector2f[]? _vertices;
    private static readonly ConditionalWeakTable<Vector2f[], ReadOnlyCollection<Vector2f>> Views = [];
    internal IReadOnlyList<Vector2f> VertexList => Views.GetValue(_vertices!, static vertices => Array.AsReadOnly(vertices));

    public override GeometryKind Kind => GeometryKind.SimplePolygon;

    public SimplePolygon2D() { }

    /// <summary>Creates a polygon snapshot. Prefer <see cref="Create"/> for construction.</summary>
    public SimplePolygon2D(Vector2f[] vertices) => _vertices = vertices?.ToArray();

    public ReadOnlySpan<Vector2f> Vertices { get => _vertices; init => _vertices = value.ToArray(); }

    public override void Validate() => _ = Mesh;

    public static SimplePolygon2D Create(IEnumerable<Vector2f> vertices) => new SimplePolygon2D([.. Ensure.RequireNotNull(vertices)]).Validated();

    /// <summary>
    /// Fills beneath a strictly left-to-right polyline down to a horizontal bottom. Builds a strip mesh
    /// directly, avoiding long triangulation diagonals and ear clipping for large terrain outlines.
    /// </summary>
    public static SimplePolygon2D BelowPolyline(ReadOnlySpan<Vector2f> surface, float bottom)
    {
        Ensure.ThrowIfTooShort(surface, 2);
        Ensure.Finite(bottom);
        var count = surface.Length;
        var perimeter = new Vector2f[count * 2];
        var indices = new int[(count - 1) * 6];
        for (var index = 0; index < count; index++)
        {
            Ensure.Finite(surface[index]);
            Ensure.GreaterThan(surface[index].Y, bottom);
            Ensure.ThrowIf(index > 0 && surface[index].X <= surface[index - 1].X, "Terrain must run strictly left to right.");
            perimeter[index] = surface[index];
            perimeter[2 * count - 1 - index] = new(surface[index].X, bottom);
            if (index == count - 1) continue;
            var offset = index * 6;
            var lowerLeft = 2 * count - 1 - index;
            var lowerRight = lowerLeft - 1;
            indices[offset] = index;
            indices[offset + 1] = index + 1;
            indices[offset + 2] = lowerRight;
            indices[offset + 3] = index;
            indices[offset + 4] = lowerRight;
            indices[offset + 5] = lowerLeft;
        }
        return FromTriangulation(TriangleMesh2D.Create(perimeter, indices));
    }

    public override SimplePolygon2D Transform(Similarity2D pose) => FromTriangulation(Mesh.Transform(pose));

    public override float Area => Mesh.Area;

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.Polygon(_vertices);

    public override bool ContainsPoint(Vector2f point) => Containment2D.SimplePolygon(point, Vertices);

    internal TriangleMesh2D Mesh => PolygonTriangulationCache2D.Get(VertexList, TriangulationTolerance);
    internal CompositeShape2D ConvexPieces => PolygonTriangulationCache2D.GetConvexPieces(VertexList, TriangulationTolerance);

    private static SimplePolygon2D FromTriangulation(TriangleMesh2D mesh)
    {
        var polygon = new SimplePolygon2D { Vertices = mesh.Vertices };
        PolygonTriangulationCache2D.StorePrepared(polygon.VertexList, mesh, TriangulationTolerance);
        return polygon;
    }

    /// <summary>
    /// Moves each corner in a straight line to the corner with the same number, so both polygons need the same number of
    /// corners. Nothing checks the shape on the way: corners that cross each other give an outline that crosses itself.
    /// </summary>
    public static SimplePolygon2D Lerp(SimplePolygon2D start, SimplePolygon2D end, float amount)
    {
        var from = start.Vertices;
        var to = end.Vertices;
        if (from.Length != to.Length)
            throw new ArgumentException($"Polygons of {from.Length} and {to.Length} corners cannot be interpolated corner to corner.", nameof(end));

        var corners = new Vector2f[from.Length];
        for (var i = 0; i < corners.Length; i++) corners[i] = Vector2f.Lerp(from[i], to[i], amount);
        return new(corners);
    }
}
