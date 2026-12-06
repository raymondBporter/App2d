using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Distance;

/// <summary>
/// Low-level Euclidean distance and signed distance kernels over raw primitive parameters in one coordinate space.
/// Higher-level shape, curve, and placed-object queries live on the geometry types themselves and in
/// <see cref="ShapeDistance2D"/>, <see cref="CurveDistance2D"/>, and <see cref="Spatial.SpatialDistance2D"/>.
/// </summary>
public static class Distance2D
{
    // ---- Points & 1D intervals ----

    public static float Distance(Vector2f first, Vector2f second) => Vector2f.Distance(first, second);

    public static float DistanceSquared(Vector2f first, Vector2f second) => Vector2f.DistanceSquared(first, second);

    public static float Distance(Interval<float> first, Interval<float> second) => first.Distance(second);

    public static float SignedDistance(Interval<float> first, Interval<float> second) => SignedDistance(first, second, out _);

    /// <summary>The signed gap between two intervals and the direction (+1 or -1) that separates them fastest.</summary>
    public static float SignedDistance(Interval<float> first, Interval<float> second, out float direction)
    {
        var pushPositive = second.Max - first.Min;
        var pushNegative = first.Max - second.Min;
        direction = pushPositive < pushNegative ? 1f : -1f;
        return -Math.Min(pushPositive, pushNegative);
    }

    // ---- Lines, rays & segments ----

    public static float DistanceToLine(Vector2f point, Vector2f origin, Vector2f direction) =>
        (float)LinearGeometry2D.Distance(point, origin, direction, forwardOnly: false);

    public static float DistanceSquaredToLine(Vector2f point, Vector2f origin, Vector2f direction) =>
        (float)LinearGeometry2D.DistanceSquared(point, origin, direction, forwardOnly: false);

    public static float DistanceToRay(Vector2f point, Vector2f origin, Vector2f direction) =>
        (float)LinearGeometry2D.Distance(point, origin, direction, forwardOnly: true);

    public static float DistanceSquaredToRay(Vector2f point, Vector2f origin, Vector2f direction) =>
        (float)LinearGeometry2D.DistanceSquared(point, origin, direction, forwardOnly: true);

    public static float Distance(Vector2f point, Line2D line)
    {
        line.Validate();
        return DistanceToLine(point, line.Origin, line.Direction);
    }

    public static float Distance(Line2D line, Vector2f point) => Distance(point, line);

    public static float Distance(Vector2f point, Ray2D ray)
    {
        ray.Validate();
        return DistanceToRay(point, ray.Origin, ray.Direction);
    }

    public static float Distance(Ray2D ray, Vector2f point) => Distance(point, ray);

    public static float DistanceToSegment(Vector2f point, Vector2f start, Vector2f end, float degenerateLengthSquared = float.Epsilon) =>
        MathF.Sqrt(DistanceSquaredToSegment(point, start, end, degenerateLengthSquared));

    public static float DistanceSquaredToSegment(Vector2f point, Vector2f start, Vector2f end, float degenerateLengthSquared = float.Epsilon) =>
        Vector2f.DistanceSquared(point, (end - start).LengthSquared() < degenerateLengthSquared ? start : ClosestPoint2D.OnSegment(point, start, end));

    public static float DistanceBetweenSegments(Vector2f firstStart, Vector2f firstEnd, Vector2f secondStart, Vector2f secondEnd) =>
        MathF.Sqrt(DistanceSquaredBetweenSegments(firstStart, firstEnd, secondStart, secondEnd));

    public static float DistanceSquaredBetweenSegments(Vector2f firstStart, Vector2f firstEnd, Vector2f secondStart, Vector2f secondEnd)
    {
        var closest = ClosestPoint2D.BetweenSegments(firstStart, firstEnd, secondStart, secondEnd);
        return Vector2f.DistanceSquared(closest.First, closest.Second);
    }

    // ---- Circles, ellipses & capsules ----

    public static float SignedDistanceToCircle(Vector2f point, Vector2f center, float radius) =>
        Vector2f.Distance(point, center) - radius;

    public static float DistanceToCircle(Vector2f point, Vector2f center, float radius) =>
        Math.Max(0f, SignedDistanceToCircle(point, center, radius));

    public static float SignedDistanceBetweenCircles(Vector2f firstCenter, float firstRadius, Vector2f secondCenter, float secondRadius) =>
        Vector2f.Distance(firstCenter, secondCenter) - (firstRadius + secondRadius);

    public static float DistanceBetweenCircles(Vector2f firstCenter, float firstRadius, Vector2f secondCenter, float secondRadius) =>
        Math.Max(0f, SignedDistanceBetweenCircles(firstCenter, firstRadius, secondCenter, secondRadius));

    public static float SignedDistanceToEllipse(Vector2f point, Vector2f center, Vector2f radii)
    {
        var distance = Vector2f.Distance(point, ClosestPoint2D.OnEllipsePerimeter(point, center, radii));
        return Containment2D.Ellipse(point, center, radii) ? -distance : distance;
    }

    public static float DistanceToEllipse(Vector2f point, Vector2f center, Vector2f radii) =>
        Math.Max(0f, SignedDistanceToEllipse(point, center, radii));

    public static float SignedDistanceToCapsule(Vector2f point, Vector2f start, Vector2f end, float radius) =>
        DistanceToSegment(point, start, end) - radius;

    public static float DistanceToCapsule(Vector2f point, Vector2f start, Vector2f end, float radius) =>
        Math.Max(0f, SignedDistanceToCapsule(point, start, end, radius));

    public static float SignedDistanceBetweenCapsules(Vector2f firstStart, Vector2f firstEnd, float firstRadius, Vector2f secondStart, Vector2f secondEnd, float secondRadius) =>
        SignedDistanceBetweenConvexPolygons([firstStart, firstEnd], [secondStart, secondEnd], firstRadius, secondRadius);

    public static float DistanceBetweenCapsules(Vector2f firstStart, Vector2f firstEnd, float firstRadius, Vector2f secondStart, Vector2f secondEnd, float secondRadius) =>
        DistanceBetweenConvexPolygons([firstStart, firstEnd], [secondStart, secondEnd], firstRadius, secondRadius);

    // ---- Rectangles & half-spaces ----

    public static float SignedDistanceToRectangle(Vector2f point, Vector2f min, Vector2f max)
    {
        var outside = Vector2f.Max(Vector2f.Max(min - point, point - max), Vector2f.Zero);
        if (outside != Vector2f.Zero)
        {
            return outside.Length();
        }

        return -Math.Min(Math.Min(point.X - min.X, max.X - point.X), Math.Min(point.Y - min.Y, max.Y - point.Y));
    }

    public static float DistanceToRectangle(Vector2f point, Vector2f min, Vector2f max) =>
        Math.Max(0f, SignedDistanceToRectangle(point, min, max));

    public static float DistanceSquaredToRectangle(Vector2f point, Vector2f min, Vector2f max) =>
        Vector2f.Max(Vector2f.Max(min - point, point - max), Vector2f.Zero).LengthSquared();

    public static float SignedDistance(Vector2f point, Rect2f rectangle) =>
        SignedDistanceToRectangle(point, rectangle.Min, rectangle.Max);

    public static float SignedDistance(Rect2f rectangle, Vector2f point) => SignedDistance(point, rectangle);

    public static float Distance(Vector2f point, Rect2f rectangle) => Math.Max(0f, SignedDistance(point, rectangle));

    public static float Distance(Rect2f rectangle, Vector2f point) => Distance(point, rectangle);

    public static float SignedDistance(Rect2f first, Rect2f second)
    {
        var x = SignedDistance(first.XInterval, second.XInterval);
        var y = SignedDistance(first.YInterval, second.YInterval);
        return x > 0f || y > 0f ? new Vector2f(Math.Max(0f, x), Math.Max(0f, y)).Length() : Math.Max(x, y);
    }

    public static float Distance(Rect2f first, Rect2f second) => Math.Max(0f, SignedDistance(first, second));

    public static float SignedDistanceToHalfSpace(Vector2f point, Vector2f unitNormal, float offset) =>
        Vector2f.Dot(point, unitNormal) - offset;

    public static float DistanceToHalfSpace(Vector2f point, Vector2f unitNormal, float offset) =>
        Math.Max(0f, SignedDistanceToHalfSpace(point, unitNormal, offset));

    // ---- Convex polygons & cores ----

    public static float SignedDistanceToConvexPolygon(Vector2f point, ReadOnlySpan<Vector2f> vertices) =>
        SignedDistanceToConvexPolygon(point, vertices, out _, out _);

    public static float DistanceToConvexPolygon(Vector2f point, ReadOnlySpan<Vector2f> vertices) =>
        Math.Max(0f, SignedDistanceToConvexPolygon(point, vertices));

    public static float DistanceSquaredToConvexPolygon(Vector2f point, ReadOnlySpan<Vector2f> vertices)
    {
        Ensure.ThrowIfTooShort(vertices, 3);
        return Containment2D.ConvexPolygon(point, vertices, 0f) ? 0f : Vector2f.DistanceSquared(point, ClosestPoint2D.OnPolygonPerimeter(point, vertices));
    }

    public static float DistanceSquaredToPolygonPerimeter(Vector2f point, ReadOnlySpan<Vector2f> vertices)
    {
        Ensure.ThrowIfTooShort(vertices, 1);
        return Vector2f.DistanceSquared(point, ClosestPoint2D.OnPolygonPerimeter(point, vertices));
    }

    public static float SignedDistanceToConvexPolygon(Vector2f point, ReadOnlySpan<Vector2f> vertices, out Vector2f closestPoint, out int edgeIndex, float collinearEpsilon = 0f)
    {
        Ensure.ThrowIfTooShort(vertices, 3);
        closestPoint = ClosestPoint2D.OnPolygonPerimeter(point, vertices, out edgeIndex);
        var distance = Vector2f.Distance(point, closestPoint);
        return Containment2D.ConvexPolygon(point, vertices, collinearEpsilon) ? -distance : distance;
    }

    public static float SignedDistanceBetweenConvexPolygons(ReadOnlySpan<Vector2f> first, ReadOnlySpan<Vector2f> second, float firstRadius = 0f, float secondRadius = 0f)
    {
        Ensure.ThrowIfTooShort(first, 1);
        Ensure.ThrowIfTooShort(second, 1);
        return Gjk2D.SignedDistance(new ConvexProxy2D(first, firstRadius), new ConvexProxy2D(second, secondRadius));
    }

    public static float DistanceBetweenConvexPolygons(ReadOnlySpan<Vector2f> first, ReadOnlySpan<Vector2f> second, float firstRadius = 0f, float secondRadius = 0f) =>
        Gjk2D.Distance(new ConvexProxy2D(first, firstRadius), new ConvexProxy2D(second, secondRadius));
}
