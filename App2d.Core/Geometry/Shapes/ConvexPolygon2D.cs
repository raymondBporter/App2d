using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled convex polygon in local space, given in perimeter order in either winding.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record ConvexPolygon2D : ConvexShape2D, ISimilarityTransformable2D<ConvexPolygon2D>
{
    private const float Epsilon = 0.0001f;
    private readonly Vector2f[]? _vertices;

    public override GeometryKind Kind => GeometryKind.ConvexPolygon;

    public ConvexPolygon2D() { }

    /// <summary>Creates a convex polygon and copies its vertices.</summary>
    /// <param name="vertices">At least three finite vertices in perimeter order, with distinct neighbors and consistent turning.</param>
    public ConvexPolygon2D(Vector2f[] vertices)
    {
        _vertices = vertices?.ToArray();
    }

    /// <summary>The perimeter vertices.</summary>
    public ReadOnlySpan<Vector2f> Vertices { get => _vertices; init => _vertices = value.ToArray(); }

    public override void Validate() => ValidateVertices(Vertices);

    private static void ValidateVertices(ReadOnlySpan<Vector2f> vertices)
    {
        Ensure.ThrowIfTooShort(vertices, 3);
        for (var i = 0; i < vertices.Length; i++)
        {
            var current = vertices[i];
            var next = vertices[(i + 1) % vertices.Length];

            Ensure.Finite(current, nameof(vertices));
            if (Vector2f.DistanceSquared(current, next) <= Epsilon * Epsilon)
            {
                Ensure.ThrowInvalid("Adjacent polygon vertices must be distinct.", nameof(vertices));
            }
        }
        if (!PolygonGeometry2D.IsConvexPerimeter(vertices, Epsilon))
        {
            Ensure.ThrowInvalid("Vertices must form a convex polygon in perimeter order with nonzero area.", nameof(vertices));
        }
    }

    public static ConvexPolygon2D Create(IEnumerable<Vector2f> vertices) => new ConvexPolygon2D([.. Ensure.RequireNotNull(vertices)]).Validated();

    /// <summary>Creates a regular hexagon with the given center-to-corner radius and rotation in radians.</summary>
    public static ConvexPolygon2D CreateRegularHexagon(float radius, Vector2f center = default, float angleRadians = 0f)
    {
        Span<Vector2f> vertices = stackalloc Vector2f[6];
        VertexGenerator2D.WriteRegularHexagon(vertices, center, radius, angleRadians);
        return new ConvexPolygon2D { Vertices = vertices }.Validated();
    }

    public override ConvexPolygon2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(VertexTransforms2D.Transform(Vertices, pose));
    }

    /// <inheritdoc/>
    public override float Area => Area2D.Polygon(_vertices);

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.Polygon(_vertices);

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f localPoint) => Containment2D.ConvexPolygon(localPoint, _vertices, Epsilon);

    /// <inheritdoc/>
    public override Vector2f GetSupportPoint(Vector2f localDirection) => SupportPoint2D.Polygon(localDirection, _vertices);
}
