using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Intersection;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Validation;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace App2d.Core.Geometry.Primitives.Operations;

/// <summary>
/// Shared float rectangle properties and queries. Generic receivers keep value-type
/// rectangles unboxed. All coordinates belong to the rectangle's own space; Top means Max.Y.
/// </summary>
public static class Rect2DExtensions
{
    extension<T>(T rectangle) where T : IRect2f
    {
        /// <summary>Checks the finite, ordered bounds required by clipping. Zero extents are valid.</summary>
        internal void ValidateClippingBounds()
        {
            Ensure.ThrowIfNull(rectangle);
            Ensure.Finite(rectangle.Min);
            Ensure.Finite(rectangle.Max);
            Ensure.LessThanOrEqual(rectangle.Min, rectangle.Max);
        }

        /// <summary>Min.X.</summary>
        public float Left => rectangle.Min.X;

        /// <summary>Max.X.</summary>
        public float Right => rectangle.Max.X;

        /// <summary>Min.Y.</summary>
        public float Bottom => rectangle.Min.Y;

        /// <summary>Max.Y.</summary>
        public float Top => rectangle.Max.Y;

        /// <summary>The closed range covered along the X axis.</summary>
        public Interval<float> XInterval => Interval<float>.CreateUnbounded(rectangle.Min.X, rectangle.Max.X);

        /// <summary>The closed range covered along the Y axis.</summary>
        public Interval<float> YInterval => Interval<float>.CreateUnbounded(rectangle.Min.Y, rectangle.Max.Y);

        /// <summary>The extent along X.</summary>
        public float Width => rectangle.Max.X - rectangle.Min.X;

        /// <summary>The extent along Y.</summary>
        public float Height => rectangle.Max.Y - rectangle.Min.Y;

        /// <summary>The extents along both axes.</summary>
        public Vector2f Size => rectangle.Max - rectangle.Min;

        /// <summary>Returns a typed size when both extents are finite and strictly positive.</summary>
        public bool TryGetPositiveSize(out Size2D size)
        {
            var width = rectangle.Max.X - rectangle.Min.X;
            var height = rectangle.Max.Y - rectangle.Min.Y;
            if (!float.IsFinite(width) || width <= 0f || !float.IsFinite(height) || height <= 0f)
            {
                size = default;
                return false;
            }
            size = Size2D.Create(width, height);
            return true;
        }

        /// <summary>Half the extents along both axes.</summary>
        public Vector2f HalfSize => (rectangle.Max - rectangle.Min) / 2f;

        /// <summary>Width times height.</summary>
        public float Area => Area2D.Rectangle(rectangle.Min, rectangle.Max);

        /// <summary>The midpoint of the rectangle; undefined for infinite bounds.</summary>
        public Vector2f Center => new(rectangle.MidX, rectangle.MidY);

        /// <summary>The midpoint along X.</summary>
        public float MidX => (float)(((double)rectangle.Min.X + rectangle.Max.X) / 2);

        /// <summary>The midpoint along Y.</summary>
        public float MidY => (float)(((double)rectangle.Min.Y + rectangle.Max.Y) / 2);

        /// <summary>The (Min.X, Max.Y) corner.</summary>
        public Vector2f TopLeft => new(rectangle.Min.X, rectangle.Max.Y);

        /// <summary>The midpoint of the top edge.</summary>
        public Vector2f TopCenter => new(rectangle.MidX, rectangle.Max.Y);

        /// <summary>The Max corner.</summary>
        public Vector2f TopRight => rectangle.Max;

        /// <summary>The midpoint of the left edge.</summary>
        public Vector2f CenterLeft => new(rectangle.Min.X, rectangle.MidY);

        /// <summary>The midpoint of the right edge.</summary>
        public Vector2f CenterRight
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new(rectangle.Max.X, rectangle.MidY);
        }

        /// <summary>The Min corner.</summary>
        public Vector2f BottomLeft => rectangle.Min;

        /// <summary>The midpoint of the bottom edge.</summary>
        public Vector2f BottomCenter => new(rectangle.MidX, rectangle.Min.Y);

        /// <summary>The (Max.X, Min.Y) corner.</summary>
        public Vector2f BottomRight => new(rectangle.Max.X, rectangle.Min.Y);

        /// <summary>True when every coordinate is finite.</summary>
        public bool IsFinite => NumericValidation.IsFinite(rectangle.Min) && NumericValidation.IsFinite(rectangle.Max);

        /// <summary>Tests whether a point lies inside, including all four edges.</summary>
        /// <param name="point">The point to test.</param>
        /// <returns>True when the point is in or on the rectangle.</returns>
        public bool Contains(Vector2f point) => Containment2D.Rectangle(point, rectangle.Min, rectangle.Max);

        /// <summary>Tests the open interior; points on any edge or corner are excluded.</summary>
        public bool ContainsInterior(Vector2f point) => Containment2D.RectangleInterior(point, rectangle.Min, rectangle.Max);

        /// <summary>Tests whether another rectangle lies entirely inside this one, shared edges included.</summary>
        /// <param name="other">The rectangle to test.</param>
        /// <returns>True when the whole other rectangle is contained.</returns>
        public bool Contains<TOther>(TOther other) where TOther : IRect2f => Containment2D.RectangleInRectangle(rectangle.Min, rectangle.Max, other.Min, other.Max);

        /// <summary>Tests overlap with another rectangle; touching edges and corners count.</summary>
        /// <param name="other">The other rectangle.</param>
        /// <returns>True when the rectangles share at least a point.</returns>
        public bool Intersects<TOther>(TOther other) where TOther : IRect2f => Intersection2D.RectanglesOverlap(rectangle.Min, rectangle.Max, other.Min, other.Max);

        /// <summary>Computes the shared rectangle, including zero-area edge and corner contacts.</summary>
        /// <param name="other">The other rectangle.</param>
        /// <param name="result">The intersection, or default when the rectangles are disjoint.</param>
        /// <returns>True when the rectangles intersect.</returns>
        public bool TryIntersect<TOther>(TOther other, out Rect2f result) where TOther : IRect2f
        {
            if (!rectangle.Intersects(other))
            {
                result = default;
                return false;
            }
            result = Rect2f.CreateUnbounded(Vector2f.Max(rectangle.Min, other.Min), Vector2f.Min(rectangle.Max, other.Max));
            return true;
        }

        /// <summary>The center of the shared rectangle, a natural contact point; for disjoint rectangles, the middle of the gap between them.</summary>
        public Vector2f OverlapCenter<TOther>(TOther other) where TOther : IRect2f => (Vector2f.Max(rectangle.Min, other.Min) + Vector2f.Min(rectangle.Max, other.Max)) / 2;

        /// <summary>The smallest rectangle containing both operands.</summary>
        /// <param name="other">The other rectangle.</param>
        /// <returns>The bounding box of both rectangles.</returns>
        public Rect2f Union<TOther>(TOther other) where TOther : IRect2f =>
            Rect2f.UnionUnchecked(rectangle, other).Validated(allowUnbounded: true);

        /// <summary>The closest point in or on this rectangle; interior points are returned unchanged.</summary>
        /// <param name="point">The query point.</param>
        /// <returns>The point clamped to the rectangle.</returns>
        public Vector2f ClosestPoint(Vector2f point) => ClosestPoint2D.OnRectangle(point, rectangle.Min, rectangle.Max);

        /// <summary>The distance from a finite point to the filled rectangle; zero inside.</summary>
        /// <param name="point">The query point.</param>
        /// <returns>The nonnegative distance.</returns>
        public float DistanceTo(Vector2f point) => Distance2D.DistanceToRectangle(point, rectangle.Min, rectangle.Max);

        /// <summary>The squared distance from a finite point to the filled rectangle; zero inside.</summary>
        /// <param name="point">The query point.</param>
        /// <returns>The nonnegative squared distance.</returns>
        public float DistanceSquaredTo(Vector2f point) => Distance2D.DistanceSquaredToRectangle(point, rectangle.Min, rectangle.Max);

        /// <summary>The signed distance from a finite point: positive outside, zero on the boundary, negative inside.</summary>
        /// <param name="point">The query point.</param>
        /// <returns>The signed distance to the boundary.</returns>
        public float SignedDistanceTo(Vector2f point) => Distance2D.SignedDistanceToRectangle(point, rectangle.Min, rectangle.Max);

        /// <summary>The distance between two filled rectangles; zero when touching or overlapping.</summary>
        /// <param name="other">The other rectangle.</param>
        /// <returns>The nonnegative gap.</returns>
        public float DistanceTo<TOther>(TOther other) where TOther : IRect2f => Distance2D.Distance(rectangle.ToRect(), other.ToRect());

        /// <summary>The signed distance between two finite rectangles: the gap, or the negated minimum escape translation when overlapping.</summary>
        /// <param name="other">The other rectangle.</param>
        /// <returns>The signed distance.</returns>
        public float SignedDistanceTo<TOther>(TOther other) where TOther : IRect2f => Distance2D.SignedDistance(rectangle.ToRect(), other.ToRect());

        /// <summary>Moves the rectangle by a finite offset.</summary>
        /// <param name="offset">The translation to apply.</param>
        /// <returns>The translated rectangle.</returns>
        public Rect2f TranslatedBy(Vector2f offset)
        {
            Ensure.Finite(offset);
            return Rect2f.CreateUnbounded(rectangle.Min + offset, rectangle.Max + offset);
        }

        /// <summary>Expands all four sides by the same nonnegative finite amount.</summary>
        /// <param name="amount">The amount added on each side.</param>
        /// <returns>The inflated rectangle.</returns>
        public Rect2f InflatedBy(float amount) => rectangle.InflatedBy(amount, amount);

        /// <summary>Expands both sides of each axis by nonnegative finite amounts.</summary>
        /// <param name="x">The amount added to the left and right.</param>
        /// <param name="y">The amount added to the bottom and top.</param>
        /// <returns>The inflated rectangle.</returns>
        public Rect2f InflatedBy(float x, float y)
        {
            Ensure.NonNegative(x);
            Ensure.NonNegative(y);
            var amount = new Vector2f(x, y);
            return Rect2f.CreateUnbounded(rectangle.Min - amount, rectangle.Max + amount);
        }

        /// <summary>Shrinks both sides of each axis by nonnegative finite amounts. Oversized insets collapse that axis to its midpoint.</summary>
        /// <param name="x">The amount removed from the left and right.</param>
        /// <param name="y">The amount removed from the bottom and top.</param>
        /// <returns>The inset rectangle.</returns>
        public Rect2f InsetBy(float x, float y)
        {
            Ensure.NonNegative(x);
            Ensure.NonNegative(y);
            var amount = Vector2f.Min(new(x, y), rectangle.HalfSize);
            return Rect2f.CreateUnbounded(rectangle.Min + amount, rectangle.Max - amount);
        }

        /// <summary>Copies Min and Max into a <see cref="Rect2f"/> value.</summary>
        /// <returns>An equivalent rectangle value.</returns>
        public Rect2f ToRect() => Rect2f.CreateUnbounded(rectangle.Min, rectangle.Max);

        /// <summary>
        /// Encloses this rectangle after a matrix transform. Rotation or shear transforms all four corners;
        /// otherwise the two corners are scaled and translated directly. This bounds the box, not the shape
        /// inside it. Non-finite rectangles stay <see cref="Rect2f.Unbounded"/> so broad-phase candidates survive.
        /// </summary>
        /// <param name="transform">The local-to-world matrix to apply.</param>
        /// <returns>The axis-aligned box around the transformed corners.</returns>
        public Rect2f TransformedBy(Matrix3x2 transform)
        {
            if (!rectangle.IsFinite)
            {
                return Rect2f.Unbounded;
            }

            if (transform.M12 == 0f && transform.M21 == 0f)
            {
                var scale = new Vector2f(transform.M11, transform.M22);
                var translation = new Vector2f(transform.Translation);
                var first = rectangle.Min * scale + translation;
                var second = rectangle.Max * scale + translation;
                return Rect2f.Create(Vector2f.Min(first, second), Vector2f.Max(first, second));
            }
            Span<Vector2f> corners = stackalloc Vector2f[4];
            rectangle.WriteCorners(corners);
            for (var i = 0; i < corners.Length; i++)
            {
                corners[i] = Vector2f.Transform(corners[i], transform);
            }

            return Rect2f.FromPoints(corners);
        }

        /// <summary>Writes the four finite corners counter-clockwise from Min, leaving extra entries untouched.</summary>
        /// <param name="corners">A buffer of at least four entries.</param>
        public void WriteCorners(Span<Vector2f> corners) => VertexGenerator2D.WriteRectangle(corners, rectangle.Min, rectangle.Max);
    }
}
