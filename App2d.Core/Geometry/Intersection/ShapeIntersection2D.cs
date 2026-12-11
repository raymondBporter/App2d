using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Intersection;

/// <summary>
/// The yes-or-no overlap test for all 11 × 11 filled shape pairings. Touching counts as intersecting;
/// no distance, normal or depth is computed. The whole-pair bounds test belongs to the caller.
/// </summary>
public static class ShapeIntersection2D
{
    public static bool Intersects(Shape2D first, Shape2D second) => Intersects(first, Similarity2D.Identity, second, Similarity2D.Identity);

    public static bool Intersects(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose)
    {
        Ensure.NotNull(first);
        Ensure.NotNull(second);
        firstPose.Validate();
        secondPose.Validate();
        return ShapePairQuery2D.Query<IntersectsQuery, bool>(first, firstPose, second, secondPose);
    }

    private readonly struct IntersectsQuery : IShapePairQuery2D<bool>
    {
        public static bool None => false;
        public static bool RejectsOnBounds => true;

        public static bool Convex(ConvexShape2D first, Similarity2D firstPose, ConvexShape2D second, Similarity2D secondPose) =>
            ShapeConvexQuery2D.Intersects(first, firstPose, second, secondPose);

        public static bool ConvexHalfSpace(ConvexShape2D convex, Similarity2D convexPose, HalfSpace2D halfSpace, Similarity2D halfSpacePose) =>
            ShapeHalfSpaceQuery2D.Query(convex, convexPose, halfSpace, halfSpacePose).SignedDistance <= 0f;

        public static bool HalfSpaces(HalfSpace2D first, Similarity2D firstPose, HalfSpace2D second, Similarity2D secondPose) =>
            ShapeDistance2D.DistanceBetweenHalfSpaces(first, firstPose, second, secondPose) == 0f;

        public static int Compare(bool candidate, bool best) => candidate.CompareTo(best);

        public static bool IsFinal(bool result) => result;
    }
}
