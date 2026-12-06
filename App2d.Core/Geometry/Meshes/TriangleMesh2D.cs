using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Meshes;

/// <summary>An indexed set of filled triangles in XY, independent of rendering and authoring.</summary>
public sealed class TriangleMesh2D : IValidatable, ITransformable2D<TriangleMesh2D>
{
    private readonly Vector2f[] _vertices;
    private readonly int[] _indices;
    private (int Start, int End)[]? _boundaryEdges;
    private float? _area;
    private Rect2f? _bounds;

    public TriangleMesh2D(IEnumerable<Vector2f> vertices, IEnumerable<int> indices)
        : this(vertices?.ToArray() ?? [], indices?.ToArray() ?? []) { }

    private TriangleMesh2D(Vector2f[] vertices, int[] indices)
    {
        _vertices = vertices;
        _indices = indices;
    }

    public ReadOnlySpan<Vector2f> Vertices => _vertices;
    public ReadOnlySpan<int> Indices => _indices;

    public void Validate()
    {
        Ensure.ThrowIf(_vertices.Length < 3, "A triangle mesh needs at least three vertices.", "vertices");
        Ensure.ThrowIf(_indices.Length == 0 || _indices.Length % 3 != 0,
            "Triangle indices must form complete triples.", "indices");
        foreach (var vertex in _vertices)
        {
            Ensure.Finite(vertex, "vertices");
        }

        foreach (var index in _indices)
        {
            Ensure.Index(index, _vertices.Length, "indices");
        }

        var area = 0d;
        foreach (var (a, b, c) in Triangles)
        {
            var twice = new Vector2d(a).Orientation(new(b), new(c));
            Ensure.NonZero(twice);
            area += Math.Abs(twice) / 2;
        }
        Ensure.LessThanOrEqual(area, float.MaxValue);
        _area = (float)area;
        _bounds = Rect2f.FromPoints(_vertices);
    }

    public static TriangleMesh2D Create(IEnumerable<Vector2f> vertices, IEnumerable<int> indices) =>
        new TriangleMesh2D([.. Ensure.RequireNotNull(vertices)], [.. Ensure.RequireNotNull(indices)]).Validated();

    /// <summary>Transforms each vertex and retains the triangle indices and boundary connectivity.</summary>
    public TriangleMesh2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return new TriangleMesh2D(VertexTransforms2D.Transform(Vertices, pose), _indices).Validated();
    }

    /// <summary>A borrowed, allocation-free view of the mesh's vertex triples in index-buffer order.</summary>
    public IndexedTriangleEnumerable<Vector2f> Triangles => MeshTopology.IndexedTriangles(_vertices, _indices);
    /// <summary>Cached index topology, independent of vertex positions and rendering.</summary>
    public ReadOnlySpan<(int Start, int End)> BoundaryEdges => _boundaryEdges ??= MeshTopology.BoundaryEdges(_indices);
    public SegmentVertexEnumerable<Segment<Vector2f, float>, Vector2f> BoundarySegments => MeshTopology.IndexedSegments(_vertices, BoundaryEdges);
    public int TriangleCount => _indices.Length / 3;

    /// <summary>The sum of triangle areas; overlaps are counted once per triangle.</summary>
    public float Area
    {
        get
        {
            if (_area is not { } area)
            {
                Validate();
                area = _area!.Value;
            }
            return area;
        }
    }

    public Rect2f Bounds
    {
        get
        {
            if (_bounds is not { } bounds)
            {
                Validate();
                bounds = _bounds!.Value;
            }
            return bounds;
        }
    }

    public Rect2f GetBoundingRect() => Bounds;

    public (Vector2f Center, float Radius) GetBoundingCircle()
    {
        Validate();
        return ShapeBounds2D.BoundingCircleFromPoints(_vertices);
    }

    public Triangle<Vector2f> TriangleAt(int index)
    {
        Ensure.Index(index, TriangleCount);

        var i = index * 3;
        return new(_vertices[_indices[i]], _vertices[_indices[i + 1]], _vertices[_indices[i + 2]]);
    }

    /// <summary>Contains a point when it lies in any triangle, including an edge.</summary>
    public bool ContainsPoint(Vector2f point, double edgeTolerance = 0)
    {
        Ensure.Finite(point);
        Ensure.NonNegative(edgeTolerance);
        if (edgeTolerance == 0 && !Bounds.Contains(point))
        {
            return false;
        }

        foreach (var triangle in Triangles)
        {
            if (triangle.Contains(point, edgeTolerance))
            {
                return true;
            }
        }
        return false;
    }

    public float Distance(Vector2f point) => Math.Max(0f, SignedDistance(point));

    public float SignedDistance(Vector2f point)
    {
        Validate();
        Ensure.Finite(point);
        var nearestSquared = float.PositiveInfinity;
        foreach (var edge in BoundarySegments)
        {
            nearestSquared = MathF.Min(nearestSquared, Distance2D.DistanceSquaredToSegment(point, edge.Start, edge.End));
        }
        var distance = MathF.Sqrt(nearestSquared);
        return ContainsPoint(point) ? -distance : distance;
    }
}
