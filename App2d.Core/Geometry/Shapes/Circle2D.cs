using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled circle in local space.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record Circle2D : ConvexShape2D, ISimilarityTransformable2D<Circle2D>
{
    public override GeometryKind Kind => GeometryKind.Circle;

    public Circle2D() { }

    public Circle2D(float radius, Vector2f center = default)
    {
        Radius = radius;
        Center = center;
    }

    public float Radius { get; init; }

    public Vector2f Center { get; init; }

    public override void Validate()
    {
        Ensure.Positive(Radius);
        Ensure.Finite(Center);
    }

    public static Circle2D Create(float radius, Vector2f center = default) => new Circle2D(radius, center).Validated();

    /// <summary>The circumcircle through three finite non-collinear points.</summary>
    public static Circle2D FromPoints(Vector2f a, Vector2f b, Vector2f c)
    {
        Ensure.Finite(a);
        Ensure.Finite(b);
        Ensure.Finite(c);
        var origin = a.ToVector2d();
        var u = b.ToVector2d() - origin;
        var v = c.ToVector2d() - origin;
        var cross = u.Cross(v);
        Ensure.NonZero(cross);

        var offset = (v.LengthSquared() * u - u.LengthSquared() * v).PerpCcw / (2 * cross);
        var center = (origin + offset).ToVector2f();
        var radius = (float)offset.Length();
        return Create(radius, center);
    }

    public override Circle2D Transform(Similarity2D pose)
    {
        pose.Validate();
        var (center, radius) = ShapeTransforms2D.Circle(this, pose);
        return Create(radius, center);
    }

    /// <inheritdoc/>
    public override float Area => Area2D.Circle(Radius);

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.Circle(Radius);

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f localPoint) => Containment2D.Circle(localPoint, Center, Radius);

    /// <inheritdoc/>
    public override Vector2f GetSupportPoint(Vector2f localDirection) => SupportPoint2D.Circle(localDirection, Center, Radius);
}
