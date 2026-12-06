using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A rectangle stored as axis-aligned bounds. A transform that tilts its axes produces an oriented rectangle.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record AxisAlignedRectangle2D : ConvexShape2D, IRect2f
{
    public override GeometryKind Kind => GeometryKind.AxisAlignedRectangle;

    /// <summary>The rectangle from (0, 0) to (1, 1), covering a whole image in normalized coordinates.</summary>
    public static AxisAlignedRectangle2D UnitRect { get; } = Create(Vector2f.Zero, Vector2f.One);

    public AxisAlignedRectangle2D() { }

    public AxisAlignedRectangle2D(Vector2f min, Vector2f max)
    {
        Min = min;
        Max = max;
    }

    public Vector2f Min { get; init; }
    public Vector2f Max { get; init; }

    public override void Validate() => Ensure.LessThan(Min, Max);

    public static AxisAlignedRectangle2D Create(Vector2f min, Vector2f max) => new AxisAlignedRectangle2D(min, max).Validated();

    public static AxisAlignedRectangle2D Create(float width, float height, Vector2f center = default) => FromSize(width, height, center);

    public static AxisAlignedRectangle2D FromSize(float width, float height, Vector2f center = default) => FromSize(new Vector2f(width, height), center);

    public static AxisAlignedRectangle2D FromSize(Vector2f size, Vector2f center = default) => Create(center - size / 2, center + size / 2);

    public static AxisAlignedRectangle2D FromSize(Size2D size, Vector2f center = default) => FromSize(size.ToVector2(), center);

    public static AxisAlignedRectangle2D FromMinAndSize(Vector2f min, Size2D size) => Create(min, min + size.ToVector2());

    public override ConvexShape2D Transform(Similarity2D pose)
    {
        pose.Validate();
        if ((pose.XAxis.Y == 0 && pose.YAxis.X == 0) || (pose.XAxis.X == 0 && pose.YAxis.Y == 0))
            return TransformAligned(pose);

        var halfSize = ((Max.ToVector2d() - Min.ToVector2d()) * (0.5d * pose.Scale)).ToVector2f();
        return Rectangle2D.Create(pose.TransformPoint(this.Center), halfSize, pose.XAxis);
    }

    public AxisAlignedRectangle2D Scale(float amount, Vector2f centerOfScaling = default) =>
        TransformAligned(Similarity2D.FromScale(amount, centerOfScaling));

    public ConvexShape2D Rotate(float angleRadians, Vector2f centerOfRotation = default) =>
        Transform(Similarity2D.FromRotation(angleRadians, centerOfRotation));

    public AxisAlignedRectangle2D Translate(Vector2f offset) => TransformAligned(Similarity2D.FromTranslation(offset));

    private AxisAlignedRectangle2D TransformAligned(Similarity2D pose)
    {
        var first = pose.TransformPoint(Min);
        var second = pose.TransformPoint(Max);
        return Create(Vector2f.Min(first, second), Vector2f.Max(first, second));
    }

    public override float Area => Area2D.Rectangle(Min, Max);
    public override float Diameter => Diameter2D.Rectangle(Min, Max);
    public override bool ContainsPoint(Vector2f localPoint) => Containment2D.Rectangle(localPoint, Min, Max);
    public override Vector2f GetSupportPoint(Vector2f localDirection) => SupportPoint2D.Rectangle(localDirection, Min, Max);
    public void WriteCorners(Span<Vector2f> corners) => VertexGenerator2D.WriteRectangle(corners, Min, Max);
}
