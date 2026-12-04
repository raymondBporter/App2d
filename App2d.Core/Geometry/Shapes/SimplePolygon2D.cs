using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled simple polygon, including concave outlines, in either winding.</summary>
public readonly partial record struct SimplePolygon2D : IShape2D, IInterpolatable<SimplePolygon2D, float>, ISimilarityTransformable2D<SimplePolygon2D>
{
    public GeometryKind Kind => GeometryKind.SimplePolygon;

    public SimplePolygon2D Transform(Similarity2D pose) => FromTriangulation(Mesh.Transform(pose));

    IShape2D IShape2D.Transform(Similarity2D pose) => Transform(pose);

    private readonly Vector2f[]? _vertices;
    private static readonly ConditionalWeakTable<Vector2f[], ReadOnlyCollection<Vector2f>> Views = [];
    internal IReadOnlyList<Vector2f> VertexList => Views.GetValue(_vertices!, static vertices => Array.AsReadOnly(vertices));

    /// <summary>Creates a polygon snapshot. Prefer Builder.Create for construction.</summary>
    public SimplePolygon2D(Vector2f[] vertices) => _vertices = vertices?.ToArray();

    public ReadOnlySpan<Vector2f> Vertices { get => _vertices; init => _vertices = value.ToArray(); }
    public float Area => Mesh.Area;

    /// <inheritdoc/>
    public float Diameter => Diameter2D.Polygon(_vertices);
    public bool ContainsPoint(Vector2f point) => Containment2D.SimplePolygon(point, Vertices);

    private const double TriangulationTolerance = 1e-8;
    internal TriangleMesh2D Mesh => PolygonTriangulationCache2D.Get(VertexList, TriangulationTolerance);
    internal CompositeShape2D ConvexPieces => PolygonTriangulationCache2D.GetConvexPieces(VertexList, TriangulationTolerance);

    private static SimplePolygon2D FromTriangulation(TriangleMesh2D mesh)
    {
        var polygon = new SimplePolygon2D { Vertices = mesh.Vertices };
        PolygonTriangulationCache2D.StorePrepared(polygon.VertexList, mesh, TriangulationTolerance);
        return polygon;
    }
}
