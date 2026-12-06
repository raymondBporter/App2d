using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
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
/// A filled rectangle with its own orientation in local space: a center, half extents along its own axes, and a unit
/// <see cref="Axis"/> for its local +X. Every query projects into that frame and runs the axis-aligned math there.
/// A rectangle that must stay aligned with the world axes is an <see cref="AxisAlignedRectangle2D"/>.
/// </summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record Rectangle2D : ConvexShape2D, ISimilarityTransformable2D<Rectangle2D>
{
    private readonly Vector2f _axis;

    public override GeometryKind Kind => GeometryKind.Rectangle;

    public Rectangle2D() { }

    /// <summary>Creates a rectangle from its center, half extents and axis.</summary>
    /// <param name="center">The finite local center.</param>
    /// <param name="halfSize">Finite, positive half extents along the rectangle's own axes.</param>
    /// <param name="axis">The unit direction of the rectangle's local +X.</param>
    public Rectangle2D(Vector2f center, Vector2f halfSize, Vector2f axis)
    {
        Center = center;
        HalfSize = halfSize;
        _axis = axis;
    }

    /// <summary>The local center.</summary>
    public Vector2f Center { get; init; }

    /// <summary>Half the width and height, measured along the rectangle's own axes.</summary>
    public Vector2f HalfSize { get; init; }

    /// <summary>The unit direction of the rectangle's local +X. An unset axis reads as local +X.</summary>
    public Vector2f Axis
    {
        get => OrientedFrame2D.AxisOrUnitX(_axis);
        init => _axis = value;
    }

    public override void Validate()
    {
        Ensure.Finite(Center);
        Ensure.Finite(HalfSize);
        // Positive half extents are the ordered-corner rule of every rectangle, so the same guard and exception apply.
        Ensure.LessThan(-HalfSize, HalfSize);
        OrientedFrame2D.ValidateAxis(Axis, "axis");
    }

    /// <summary>An axis-aligned rectangle from ordered corners.</summary>
    public static Rectangle2D Create(Vector2f min, Vector2f max) => new Rectangle2D((min + max) / 2f, (max - min) / 2f, Vector2f.UnitX).Validated();

    /// <summary>A rectangle whose local +X follows any finite nonzero direction; its length is ignored.</summary>
    public static Rectangle2D Create(Vector2f center, Vector2f halfSize, Vector2f axis) => new Rectangle2D(center, halfSize, new Direction2D(axis).Vector).Validated();

    public static Rectangle2D Create(float width, float height, Vector2f center = default, float angleRadians = 0f) => FromSize(width, height, center, angleRadians);

    public static Rectangle2D FromSize(float width, float height, Vector2f center = default, float angleRadians = 0f) => FromSize(new Vector2f(width, height), center, angleRadians);

    public static Rectangle2D FromSize(Vector2f size, Vector2f center = default, float angleRadians = 0f) => new Rectangle2D(center, size / 2f, OrientedFrame2D.AxisFromAngle(angleRadians)).Validated();

    public static Rectangle2D FromSize(Size2D size, Vector2f center = default, float angleRadians = 0f) => FromSize(size.ToVector2(), center, angleRadians);

    public static Rectangle2D FromMinAndSize(Vector2f min, Size2D size) => Create(min, min + size.ToVector2());

    public override Rectangle2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Create(pose.TransformPoint(Center), HalfSize * pose.Scale, pose.TransformDirection(Axis));
    }

    /// <summary>Value equality on the effective axis, so an unset axis equals an explicit +X.</summary>
    public bool Equals(Rectangle2D? other) => other is not null && Center.Equals(other.Center) && HalfSize.Equals(other.HalfSize) && Axis.Equals(other.Axis);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Center, HalfSize, Axis);

    /// <summary>The full width and height along the rectangle's own axes.</summary>
    public Vector2f Size => HalfSize * 2f;

    /// <summary>The extent along the rectangle's own +X.</summary>
    public float Width => Size.X;

    /// <summary>The extent along the rectangle's own +Y.</summary>
    public float Height => Size.Y;

    /// <summary>The heading of <see cref="Axis"/> in radians, counter-clockwise from local +X.</summary>
    public float AngleRadians => Frame.AngleRadians;

    /// <summary>True when the rectangle's axes coincide with the local axes.</summary>
    public bool IsAxisAligned => Frame.IsAxisAligned;

    /// <summary>The frame every query projects through.</summary>
    public OrientedFrame2D Frame => new(Center, Axis);

    /// <inheritdoc/>
    public override float Area => Area2D.Rectangle(-HalfSize, HalfSize);

    /// <inheritdoc/>
    public override float Diameter => Diameter2D.Rectangle(-HalfSize, HalfSize);

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f localPoint) => Containment2D.Rectangle(Frame.ToFrame(localPoint), -HalfSize, HalfSize);

    /// <inheritdoc/>
    public override Vector2f GetSupportPoint(Vector2f localDirection)
    {
        var frame = Frame;
        return frame.FromFrame(SupportPoint2D.Rectangle(frame.ToFrameDirection(localDirection), -HalfSize, HalfSize));
    }

    /// <summary>Writes the four local-space corners counter-clockwise from the corner at negative half extents.</summary>
    /// <param name="corners">A buffer of at least four entries.</param>
    public void WriteCorners(Span<Vector2f> corners)
    {
        VertexGenerator2D.WriteRectangle(corners, -HalfSize, HalfSize);
        Frame.MapFromFrame(corners[..4]);
    }
}
