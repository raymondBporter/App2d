using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Intersection.Raycast;

/// <summary>Local-space and similarity-posed ray queries over shape parameters, independent of collision systems.</summary>
public static class ShapeRaycast2D
{
    private const float NormalEpsilon = 0.000001f;

    /// <summary>Finds where a world ray first hits a similarity-posed shape.</summary>
    public static bool TryIntersect(Ray2D ray, Shape2D shape, Similarity2D pose, float maxDistance, out RayHit2D hit, Rect2f? worldBounds = null)
    {
        Ensure.ThrowIfNull(shape);
        ray.Validate();
        pose.Validate();
        Ensure.NonNegative(maxDistance, allowInfinity: true);

        if (worldBounds is { } bounds && bounds.IsFinite && !IntersectsBounds(ray, bounds, maxDistance))
        {
            hit = default;
            return false;
        }

        // A direction of length 1 / Scale makes the local ray parameter equal the world distance.
        var localOrigin = pose.InverseTransformPoint(ray.Origin);
        var localDirection = pose.InverseTransformDirection(ray.Direction);
        if (!TryIntersect(localOrigin, localDirection, shape, maxDistance, out var localHit))
        {
            hit = default;
            return false;
        }

        // Normals transform by (A⁻¹)ᵀ = A / Scale² for similarities; normalize after.
        var worldNormal = pose.TransformDirection(localHit.Normal);
        if (worldNormal.LengthSquared() <= NormalEpsilon)
        {
            hit = default;
            return false;
        }

        hit = new RayHit2D(ray.PointAt(localHit.Distance), Vector2f.Normalize(worldNormal), localHit.Distance);
        return true;
    }

    /// <summary>Tests whether a world ray passes through a bounding box within a distance. Unbounded boxes always pass.</summary>
    public static bool IntersectsBounds(Ray2D ray, Rect2f bounds, float maxDistance)
    {
        ray.Validate();
        Ensure.NonNegative(maxDistance, allowInfinity: true);
        return Raycast2D.IntersectsRectangle(ray.Origin, ray.Direction, bounds.Min, bounds.Max, maxDistance);
    }
    /// <summary>Finds the first hit; composites choose the nearest part and unsupported shapes return false.</summary>
    /// <param name="origin">The local ray origin.</param>
    /// <param name="direction">A finite nonzero direction, which may be unnormalized.</param>
    /// <param name="shape">The shape in the same coordinate space.</param>
    /// <param name="maxDistance">The largest ray parameter accepted; parameters are distances only for unit directions.</param>
    /// <param name="hit">The local hit, normal and ray parameter.</param>
    public static bool TryIntersect(Vector2f origin, Vector2f direction, Shape2D shape, float maxDistance, out RayHit2D hit)
    {
        Ensure.ThrowIfNull(shape);
        Ensure.NonNegative(maxDistance, allowInfinity: true);
        switch (shape)
        {
            case Circle2D circle:
                return Raycast2D.TryCircle(origin, direction, circle.Center, circle.Radius, maxDistance, out hit);
            case Ellipse2D ellipse:
                // Cast in the ellipse's own frame; it is rigid, so the ray parameter maps back unchanged.
                var frame = ellipse.Frame;
                if (!Raycast2D.TryEllipse(frame.ToFrame(origin), frame.ToFrameDirection(direction), Vector2f.Zero, ellipse.Radii, maxDistance, out var frameHit))
                {
                    hit = default;
                    return false;
                }
                hit = new(frame.FromFrame(frameHit.Point), frame.FromFrameDirection(frameHit.Normal), frameHit.Distance);
                return true;
            case Capsule2 capsule:
                return Raycast2D.TryCapsule(origin, direction, capsule.Start, capsule.End, capsule.Radius, maxDistance, out hit);
            case RoundedRectangle2D rounded:
                return Raycast2D.TryRoundedRectangle(origin, direction, rounded, maxDistance, out hit);
            case HalfSpace2D halfSpace:
                return Raycast2D.TryHalfSpace(origin, direction, halfSpace.Normal, halfSpace.Offset, maxDistance, out hit);
            case SimplePolygon2D polygon:
                return Raycast2D.TrySimplePolygon(origin, direction, polygon.Vertices, maxDistance, out hit);
            case CompositeShape2D composite:
                hit = default;
                var found = false;
                foreach (var part in composite.Parts)
                {
                    if (TryIntersect(origin, direction, part, maxDistance, out var partHit) && (!found || partHit.Distance < hit.Distance))
                    {
                        hit = partHit;
                        found = true;
                    }
                }
                return found;
            case Rectangle2D or AxisAlignedRectangle2D or Triangle2D or ConvexPolygon2D:
                var count = shape.GetOutlineVertCount();
                Span<Vector2f> vertices = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
                shape.GetOutlineVerts(vertices);
                return Raycast2D.TryConvexPolygon(origin, direction, vertices, maxDistance, out hit);
            default:
                throw new InvalidOperationException("Unreachable closed shape case.");
        }
    }

}
