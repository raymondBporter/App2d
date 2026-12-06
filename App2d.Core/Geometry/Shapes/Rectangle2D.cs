using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>
/// A filled rectangle with its own orientation in local space: a center, half extents along its own axes, and a unit
/// <see cref="Axis"/> for its local +X. Every query projects into that frame and runs the axis-aligned math there.
/// A rectangle that must stay aligned with the world axes is an <see cref="AxisAlignedRectangle2D"/>.
/// </summary>
public readonly partial record struct Rectangle2D : IConvexShape2D, ISimilarityTransformable2D<Rectangle2D>
{
    public GeometryKind Kind => GeometryKind.Rectangle;

    public Rectangle2D Transform(Similarity2D pose)
    {
        pose.Validate();
        return Builder.Create(pose.TransformPoint(Center), HalfSize * pose.Scale, pose.TransformDirection(Axis));
    }

    IConvexShape2D IConvexShape2D.Transform(Similarity2D pose) => Transform(pose);

    private readonly Vector2f _axis;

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

    /// <summary>Value equality on the effective axis, so an unset axis equals an explicit +X.</summary>
    public bool Equals(Rectangle2D other) => Center.Equals(other.Center) && HalfSize.Equals(other.HalfSize) && Axis.Equals(other.Axis);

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
    public float Area => Area2D.Rectangle(-HalfSize, HalfSize);

    /// <inheritdoc/>
    public float Diameter => Diameter2D.Rectangle(-HalfSize, HalfSize);

    /// <inheritdoc/>
    public bool ContainsPoint(Vector2f localPoint) => Containment2D.Rectangle(Frame.ToFrame(localPoint), -HalfSize, HalfSize);

    /// <inheritdoc/>
    public Vector2f GetSupportPoint(Vector2f localDirection)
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
