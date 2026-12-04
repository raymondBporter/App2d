using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Distance;

/// <summary>The closest points of two segments and their parameters along each segment.</summary>
/// <param name="First">The closest point on the first segment.</param>
/// <param name="Second">The closest point on the second segment.</param>
/// <param name="FirstParameter">The position of <paramref name="First"/> along the first segment, in [0, 1].</param>
/// <param name="SecondParameter">The position of <paramref name="Second"/> along the second segment, in [0, 1].</param>
public readonly record struct SegmentClosestPoints2D(Vector2f First, Vector2f Second, float FirstParameter, float SecondParameter);

/// <summary>Closest points on raw primitives. Inputs are finite; a query point inside a filled primitive is returned unchanged only where documented.</summary>
public static class ClosestPoint2D
{
    /// <summary>The closest point on an infinite line.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="origin">A point on the line.</param>
    /// <param name="direction">A finite, nonzero direction; unit length is not required.</param>
    /// <returns>The perpendicular foot of the point on the line.</returns>
    public static Vector2f OnLine(Vector2f point, Vector2f origin, Vector2f direction) =>
        Project(point, origin, direction, forwardOnly: false);

    /// <summary>The closest point on a forward ray, clamped at its origin.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="origin">The ray origin.</param>
    /// <param name="direction">A finite, nonzero direction; unit length is not required.</param>
    /// <returns>The nearest point on the ray.</returns>
    public static Vector2f OnRay(Vector2f point, Vector2f origin, Vector2f direction) =>
        Project(point, origin, direction, forwardOnly: true);

    private static Vector2f Project(Vector2f point, Vector2f origin, Vector2f direction, bool forwardOnly)
    {
        Ensure.Finite(point);
        Ensure.Finite(origin);
        Ensure.NonZero(direction);
        var start = origin.ToVector2d();
        var axis = direction.ToVector2d();
        var parameter = (point.ToVector2d() - start).Dot(axis) / axis.LengthSquared();
        return (start + axis * (forwardOnly ? Math.Max(0, parameter) : parameter)).ToVector2f();
    }

    /// <summary>The closest point on a segment, including its endpoints. A point-like segment returns its start.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="start">The segment start.</param>
    /// <param name="end">The segment end.</param>
    /// <returns>The nearest point on the segment.</returns>
    public static Vector2f OnSegment(Vector2f point, Vector2f start, Vector2f end)
    {
        var segment = end - start;
        var lengthSquared = segment.LengthSquared();
        if (lengthSquared <= float.Epsilon)
        {
            return start;
        }

        var t = Realf.Clamp01(Vector2f.Dot(point - start, segment) / lengthSquared);
        return start + segment * t;
    }

    /// <summary>The closest point in or on an ordered axis-aligned rectangle. Interior points are returned unchanged.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="min">The lower-left corner.</param>
    /// <param name="max">The upper-right corner.</param>
    /// <returns>The point clamped to the rectangle.</returns>
    public static Vector2f OnRectangle(Vector2f point, Vector2f min, Vector2f max) => Vector2f.Clamp(point, min, max);

    /// <summary>The closest point on the perimeter of a circle. The center itself maps to the +X extreme.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="center">The circle center.</param>
    /// <param name="radius">The circle radius.</param>
    /// <returns>The nearest point on the circle boundary.</returns>
    public static Vector2f OnCirclePerimeter(Vector2f point, Vector2f center, float radius)
    {
        var offset = point - center;
        var length = offset.Length();
        return length <= float.Epsilon ? center + new Vector2f(radius, 0f) : center + offset * (radius / length);
    }

    /// <summary>
    /// The closest point on the perimeter of an axis-aligned ellipse. Eberly's monotone root is bracketed
    /// and bisected in double precision, with explicit center and axis cases. No allocations or polygonizing.
    /// </summary>
    /// <param name="point">The query point.</param>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radii">The positive half-extents along X and Y.</param>
    /// <returns>The nearest point on the ellipse boundary.</returns>
    public static Vector2f OnEllipsePerimeter(Vector2f point, Vector2f center, Vector2f radii)
    {
        var delta = point.ToVector2d() - center.ToVector2d();
        var swapped = radii.X < radii.Y;
        var a = (double)(swapped ? radii.Y : radii.X);
        var b = (double)(swapped ? radii.X : radii.Y);
        var px = Math.Abs(swapped ? delta.Y : delta.X);
        var py = Math.Abs(swapped ? delta.X : delta.Y);
        double x, y;
        // 2D specialization of Geometric Tools DistPointHyperellipsoid, version 8.0.2025.05.10.
        // Copyright (c) 1998-2026 David Eberly, Boost Software License 1.0; see THIRD-PARTY-NOTICES.md.
        if (py == 0d)
        {
            var numerator = a * px;
            var denominator = a * a - b * b;
            if (numerator < denominator)
            {
                var ratio = numerator / denominator;
                x = a * ratio;
                y = b * Math.Sqrt(Math.Max(0d, 1d - ratio * ratio));
            }
            else if (px == 0d)
            {
                x = 0d;
                y = b;
            }
            else
            {
                x = a;
                y = 0d;
            }
        }
        else if (px == 0d)
        {
            x = 0d;
            y = b;
        }
        else
        {
            var zx = px / a;
            var zy = py / b;
            var normalizedSquared = zx * zx + zy * zy;
            var ratioSquared = a / b * (a / b);
            var numerator = ratioSquared * zx;
            // Shift Eberly's root by +1 so points very close to the major axis do not lose the minor term
            // through cancellation in s + 1. The bracket remains positive even for subnormal coordinates.
            var denominator = ratioSquared - 1d;
            var lower = zy;
            var largest = Math.Max(numerator, zy);
            var smallest = Math.Min(numerator, zy);
            var upper = normalizedSquared < 1d ? 1d : largest * Math.Sqrt(1d + smallest / largest * (smallest / largest));
            var root = 1d;
            if (normalizedSquared != 1d)
            {
                for (var i = 0; i < 2048; i++)
                {
                    root = (lower + upper) * .5d;
                    if (root == lower || root == upper)
                    {
                        break;
                    }

                    var rx = numerator / (root + denominator);
                    var ry = zy / root;
                    var residual = rx * rx + ry * ry - 1d;
                    if (residual > 0d)
                    {
                        lower = root;
                    }
                    else if (residual < 0d)
                    {
                        upper = root;
                    }
                    else
                    {
                        break;
                    }
                }
            }
            x = ratioSquared * px / (root + denominator);
            y = py / root;
        }
        var boundaryX = swapped ? y : x;
        var boundaryY = swapped ? x : y;
        return new((float)(center.X + (delta.X < 0d ? -boundaryX : boundaryX)), (float)(center.Y + (delta.Y < 0d ? -boundaryY : boundaryY)));
    }

    /// <summary>The closest point on the perimeter of a polygon given in perimeter order, and the edge it lies on.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="vertices">At least one vertex; edges wrap from the last vertex to the first.</param>
    /// <param name="edgeIndex">The index of the edge (from vertex i to i + 1) holding the result.</param>
    /// <returns>The nearest point on the perimeter.</returns>
    public static Vector2f OnPolygonPerimeter(Vector2f point, ReadOnlySpan<Vector2f> vertices, out int edgeIndex)
    {
        var closest = vertices[0];
        var bestDistanceSquared = float.PositiveInfinity;
        edgeIndex = 0;
        foreach (var (a, b) in MeshTopology.Edges(vertices.Length))
        {
            var candidate = OnSegment(point, vertices[a], vertices[b]);
            var distanceSquared = Vector2f.DistanceSquared(point, candidate);
            if (distanceSquared < bestDistanceSquared)
            {
                closest = candidate;
                bestDistanceSquared = distanceSquared;
                edgeIndex = a;
            }
        }
        return closest;
    }

    /// <summary>The closest point on the perimeter of a polygon given in perimeter order.</summary>
    /// <param name="point">The query point.</param>
    /// <param name="vertices">At least one vertex; edges wrap from the last vertex to the first.</param>
    /// <returns>The nearest point on the perimeter.</returns>
    public static Vector2f OnPolygonPerimeter(Vector2f point, ReadOnlySpan<Vector2f> vertices) => OnPolygonPerimeter(point, vertices, out _);

    /// <summary>The closest points between two segments, including parallel, crossing and point-like segments.</summary>
    /// <param name="firstStart">The first segment start.</param>
    /// <param name="firstEnd">The first segment end.</param>
    /// <param name="secondStart">The second segment start.</param>
    /// <param name="secondEnd">The second segment end.</param>
    /// <returns>Both closest points and their parameters; the points coincide when the segments cross.</returns>
    public static SegmentClosestPoints2D BetweenSegments(Vector2f firstStart, Vector2f firstEnd, Vector2f secondStart, Vector2f secondEnd)
    {
        var firstDirection = firstEnd - firstStart;
        var secondDirection = secondEnd - secondStart;
        var startDelta = firstStart - secondStart;
        var firstLengthSquared = firstDirection.LengthSquared();
        var secondLengthSquared = secondDirection.LengthSquared();
        float firstParameter;
        float secondParameter;

        if (firstLengthSquared <= float.Epsilon && secondLengthSquared <= float.Epsilon)
        {
            firstParameter = 0f;
            secondParameter = 0f;
        }
        else if (firstLengthSquared <= float.Epsilon)
        {
            firstParameter = 0f;
            secondParameter = Realf.Clamp01(Vector2f.Dot(secondDirection, startDelta) / secondLengthSquared);
        }
        else if (secondLengthSquared <= float.Epsilon)
        {
            secondParameter = 0f;
            firstParameter = Realf.Clamp01(-Vector2f.Dot(firstDirection, startDelta) / firstLengthSquared);
        }
        else
        {
            var firstDotDelta = Vector2f.Dot(firstDirection, startDelta);
            var directionsDot = Vector2f.Dot(firstDirection, secondDirection);
            var secondDotDelta = Vector2f.Dot(secondDirection, startDelta);
            // In 2D the closest points of two non-parallel lines is their crossing; cross products keep precision near parallel.
            var determinant = new Vector2d(firstDirection).Cross(new(secondDirection));
            var numerator = new Vector2d(secondDirection).Cross(new(startDelta));
            firstParameter = determinant != 0d ? (float)Reald.Clamp01(numerator / determinant) : 0f;

            var secondNumerator = directionsDot * firstParameter + secondDotDelta;
            if (secondNumerator < 0f)
            {
                secondParameter = 0f;
                firstParameter = Realf.Clamp01(-firstDotDelta / firstLengthSquared);
            }
            else if (secondNumerator > secondLengthSquared)
            {
                secondParameter = 1f;
                firstParameter = Realf.Clamp01((directionsDot - firstDotDelta) / firstLengthSquared);
            }
            else
            {
                secondParameter = secondNumerator / secondLengthSquared;
            }
        }

        return new SegmentClosestPoints2D(firstStart + firstDirection * firstParameter, secondStart + secondDirection * secondParameter, firstParameter, secondParameter);
    }
}
