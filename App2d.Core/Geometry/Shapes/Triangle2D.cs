using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled triangle in local space. Either perimeter winding is accepted; collinear vertices are rejected.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record Triangle2D : ConvexShape2D, ITriangle<Triangle2D, Vector2f>, ISimilarityTransformable2D<Triangle2D>
{
    private const double EdgeTolerance = 0.0001;
    private bool CounterClockwise => this.SignedAreaTwice() > 0;

    public override GeometryKind Kind => GeometryKind.Triangle;

    public Triangle2D() { }

    /// <summary>Creates a triangle from three finite, non-collinear vertices.</summary>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    public Triangle2D(Vector2f a, Vector2f b, Vector2f c)
    {
        A = a;
        B = b;
        C = c;
    }

    /// <summary>The first vertex.</summary>
    public Vector2f A { get; init; }

    /// <summary>The second vertex.</summary>
    public Vector2f B { get; init; }

    /// <summary>The third vertex.</summary>
    public Vector2f C { get; init; }

    public override void Validate()
    {
        Ensure.Finite(A);
        Ensure.Finite(B);
        Ensure.Finite(C);
        var twice = this.SignedAreaTwice();
        Ensure.NonZero(twice);
        Ensure.Positive((float)(Math.Abs(twice) * .5), "area");
    }

    public static Triangle2D Create(Vector2f a, Vector2f b, Vector2f c) => new Triangle2D(a, b, c).Validated();

    public override Triangle2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(pose.TransformPoint(A), pose.TransformPoint(B), pose.TransformPoint(C));
    }

    /// <inheritdoc/>
    public override float Area => (float)this.GetArea();

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.Triangle(A, B, C);

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f localPoint) =>
        TriangleMath2D.Contains(this, localPoint, EdgeTolerance, CounterClockwise ? 1 : -1);

    /// <inheritdoc/>
    public override Vector2f GetSupportPoint(Vector2f localDirection)
    {
        Ensure.Finite(localDirection);
        var direction = localDirection.ToVector2d();
        var best = A;
        var projection = A.ToVector2d().Dot(direction);
        var next = B.ToVector2d().Dot(direction);
        if (next > projection)
        {
            best = B;
            projection = next;
        }
        if (C.ToVector2d().Dot(direction) > projection)
        {
            best = C;
        }

        return best;
    }

    /// <summary>Writes A, B and C in perimeter order without allocating.</summary>
    /// <param name="vertices">A buffer of at least three entries; extra entries are untouched.</param>
    public void WriteVertices(Span<Vector2f> vertices) => TriangleMath2D.WriteVertices(this, vertices);
}
