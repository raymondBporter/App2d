using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A rectangle stored as axis-aligned bounds. A transform that tilts its axes produces an oriented rectangle.</summary>
public readonly partial record struct AxisAlignedRectangle2D : IConvexShape2D, IRect2f
{
    public GeometryKind Kind => GeometryKind.AxisAlignedRectangle;

    public IConvexShape2D Transform(Similarity2D pose)
    {
        pose.Validate();
        if ((pose.XAxis.Y == 0 && pose.YAxis.X == 0) || (pose.XAxis.X == 0 && pose.YAxis.Y == 0))
            return TransformAligned(pose);

        var halfSize = ((Max.ToVector2d() - Min.ToVector2d()) * (0.5d * pose.Scale)).ToVector2f();
        return Rectangle2D.Builder.Create(pose.TransformPoint(this.Center), halfSize, pose.XAxis);
    }

    public AxisAlignedRectangle2D Scale(float amount, Vector2f centerOfScaling = default) =>
        TransformAligned(Similarity2D.FromScale(amount, centerOfScaling));

    public AxisAlignedRectangle2D Translate(Vector2f offset) => TransformAligned(Similarity2D.FromTranslation(offset));

    private AxisAlignedRectangle2D TransformAligned(Similarity2D pose)
    {
        var first = pose.TransformPoint(Min);
        var second = pose.TransformPoint(Max);
        return Builder.Create(Vector2f.Min(first, second), Vector2f.Max(first, second));
    }

    /// <summary>The rectangle from (0, 0) to (1, 1), covering a whole image in normalized coordinates.</summary>
    public static AxisAlignedRectangle2D UnitRect { get; } = Builder.Create(Vector2f.Zero, Vector2f.One);

    public AxisAlignedRectangle2D(Vector2f min, Vector2f max)
    {
        Min = min;
        Max = max;
    }

    public Vector2f Min { get; init; }
    public Vector2f Max { get; init; }

    /// <summary>Checks a normalized image region measured from the top left.</summary>
    public void ValidateUvRect(string field = "UV region")
    {
        if (!this.IsFinite || this.Width < .00001f || this.Height < .00001f || !UnitRect.Contains(this))
            throw new InvalidDataException(field + ": region must have positive width and height and lie inside the unit image rectangle.");
    }

    public float Area => Area2D.Rectangle(Min, Max);
    public float Diameter => Diameter2D.Rectangle(Min, Max);
    public bool ContainsPoint(Vector2f localPoint) => Containment2D.Rectangle(localPoint, Min, Max);
    public Vector2f GetSupportPoint(Vector2f localDirection) => SupportPoint2D.Rectangle(localDirection, Min, Max);
    public void WriteCorners(Span<Vector2f> corners) => VertexGenerator2D.WriteRectangle(corners, Min, Max);
}
