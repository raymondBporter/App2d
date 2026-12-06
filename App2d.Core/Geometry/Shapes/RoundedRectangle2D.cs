using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>
/// A rectangle with circular corners and its own orientation in local space: the inset rectangle at
/// <see cref="InnerHalfSize"/> expanded by <see cref="Radius"/>, in the frame of <see cref="Center"/> and <see cref="Axis"/>.
/// </summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record RoundedRectangle2D : ConvexShape2D, ISimilarityTransformable2D<RoundedRectangle2D>
{
    private readonly Vector2f _axis;

    public override GeometryKind Kind => GeometryKind.RoundedRectangle;

    public RoundedRectangle2D() { }

    /// <summary>Creates a rounded rectangle from its center, outer half extents, corner radius and axis.</summary>
    /// <param name="center">The finite local center.</param>
    /// <param name="halfSize">Finite, positive outer half extents along the shape's own axes.</param>
    /// <param name="radius">The corner radius, at most the smaller half extent.</param>
    /// <param name="axis">The unit direction of the shape's local +X.</param>
    public RoundedRectangle2D(Vector2f center, Vector2f halfSize, float radius, Vector2f axis)
    {
        Center = center;
        HalfSize = halfSize;
        Radius = radius;
        _axis = axis;
    }

    /// <summary>The local center.</summary>
    public Vector2f Center { get; init; }

    /// <summary>Half the outer width and height, measured along the shape's own axes.</summary>
    public Vector2f HalfSize { get; init; }

    /// <summary>The corner radius.</summary>
    public float Radius { get; init; }

    /// <summary>The unit direction of the shape's local +X. An unset axis reads as local +X.</summary>
    public Vector2f Axis
    {
        get => OrientedFrame2D.AxisOrUnitX(_axis);
        init => _axis = value;
    }

    public override void Validate()
    {
        Ensure.Finite(Center);
        Ensure.Finite(HalfSize);
        Ensure.LessThan(-HalfSize, HalfSize);
        Ensure.InRange((double)Radius, 0, Math.Min((double)HalfSize.X, (double)HalfSize.Y), "radius");
        OrientedFrame2D.ValidateAxis(Axis, "axis");
    }

    /// <summary>An axis-aligned rounded rectangle from ordered outer corners.</summary>
    public static RoundedRectangle2D Create(Vector2f min, Vector2f max, float radius) => new RoundedRectangle2D((min + max) / 2f, (max - min) / 2f, radius, Vector2f.UnitX).Validated();

    /// <summary>A rounded rectangle whose local +X follows any finite nonzero direction; its length is ignored.</summary>
    public static RoundedRectangle2D Create(Vector2f center, Vector2f halfSize, float radius, Vector2f axis) => new RoundedRectangle2D(center, halfSize, radius, new Direction2D(axis).Vector).Validated();

    public static RoundedRectangle2D Create(float width, float height, float radius, Vector2f center = default, float angleRadians = 0f) => FromSize(width, height, radius, center, angleRadians);

    public static RoundedRectangle2D FromSize(float width, float height, float radius, Vector2f center = default, float angleRadians = 0f) => FromSize(new Vector2f(width, height), radius, center, angleRadians);

    public static RoundedRectangle2D FromSize(Vector2f size, float radius, Vector2f center = default, float angleRadians = 0f) => new RoundedRectangle2D(center, size / 2f, radius, OrientedFrame2D.AxisFromAngle(angleRadians)).Validated();

    /// <summary>The same center, axis and corner radius at a new outer size, with the radius clamped to fit.</summary>
    public RoundedRectangle2D WithSize(Vector2f size) => Create(Center, size / 2f, MathF.Min(Radius, MathF.Min(size.X, size.Y) / 2), Axis);

    public override RoundedRectangle2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(pose.TransformPoint(Center), HalfSize * pose.Scale, Radius * pose.Scale, pose.TransformDirection(Axis));
    }

    /// <summary>Value equality on the effective axis, so an unset axis equals an explicit +X.</summary>
    public bool Equals(RoundedRectangle2D? other) => other is not null && Center.Equals(other.Center) && HalfSize.Equals(other.HalfSize) && Radius.Equals(other.Radius) && Axis.Equals(other.Axis);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Center, HalfSize, Radius, Axis);

    /// <summary>Half extents of the inset rectangle whose expansion by <see cref="Radius"/> forms the shape. It may collapse to a segment or point.</summary>
    public Vector2f InnerHalfSize => HalfSize - new Vector2f(Radius);

    /// <summary>The full outer width and height along the shape's own axes.</summary>
    public Vector2f Size => HalfSize * 2f;

    /// <summary>The heading of <see cref="Axis"/> in radians, counter-clockwise from local +X.</summary>
    public float AngleRadians => Frame.AngleRadians;

    /// <summary>True when the shape's axes coincide with the local axes.</summary>
    public bool IsAxisAligned => Frame.IsAxisAligned;

    /// <summary>The frame every query projects through.</summary>
    public OrientedFrame2D Frame => new(Center, Axis);

    /// <inheritdoc/>
    public override float Area => Area2D.RoundedRectangle(-HalfSize, HalfSize, Radius);

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.RoundedRectangle(-InnerHalfSize, InnerHalfSize, Radius);

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f point) => Distance2D.SignedDistanceToRectangle(Frame.ToFrame(point), -InnerHalfSize, InnerHalfSize) <= Radius;

    /// <inheritdoc/>
    public override Vector2f GetSupportPoint(Vector2f direction)
    {
        var frame = Frame;
        var frameDirection = frame.ToFrameDirection(direction);
        return frame.FromFrame(SupportPoint2D.Circle(frameDirection, SupportPoint2D.Rectangle(frameDirection, -InnerHalfSize, InnerHalfSize), Radius));
    }

    /// <summary>
    /// Writes the local-space corners of the inset rectangle: one point when both inner extents are zero, the two ends
    /// when one is, otherwise four corners counter-clockwise from the corner at negative inner extents.
    /// </summary>
    /// <param name="corners">A buffer of at least four entries; only the returned count is written.</param>
    /// <returns>The number of corners written.</returns>
    public int WriteInnerCorners(Span<Vector2f> corners)
    {
        var inner = InnerHalfSize;
        int count;
        if (inner == Vector2f.Zero)
        {
            corners[0] = Vector2f.Zero;
            count = 1;
        }
        else if (inner.X == 0f || inner.Y == 0f)
        {
            corners[0] = -inner;
            corners[1] = inner;
            count = 2;
        }
        else
        {
            VertexGenerator2D.WriteRectangle(corners, -inner, inner);
            count = 4;
        }

        Frame.MapFromFrame(corners[..count]);
        return count;
    }
}
