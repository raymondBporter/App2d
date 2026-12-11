using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace App2d.Core.Geometry.Intersection;

/// <summary>
/// One question asked of two posed shapes: distance, overlap or contact. A query answers the three leaf pairings;
/// <see cref="ShapePairQuery2D"/> walks concave polygons and composites part by part and keeps the best answer.
/// </summary>
internal interface IShapePairQuery2D<TResult>
{
    /// <summary>The answer when no part pairing produced one.</summary>
    static abstract TResult None { get; }

    /// <summary>True when parts whose bounds miss the other shape cannot change the answer.</summary>
    static abstract bool RejectsOnBounds { get; }

    static abstract TResult Convex(ConvexShape2D first, Similarity2D firstPose, ConvexShape2D second, Similarity2D secondPose);

    static abstract TResult ConvexHalfSpace(ConvexShape2D convex, Similarity2D convexPose, HalfSpace2D halfSpace, Similarity2D halfSpacePose);

    static abstract TResult HalfSpaces(HalfSpace2D first, Similarity2D firstPose, HalfSpace2D second, Similarity2D secondPose);

    /// <summary>Positive when the candidate replaces the best so far; zero for a tie, which keeps the earlier part.</summary>
    static abstract int Compare(TResult candidate, TResult best);

    /// <summary>True when no later part can improve on this answer.</summary>
    static abstract bool IsFinal(TResult result);

    /// <summary>Restates an answer computed with the two shapes exchanged.</summary>
    static virtual TResult Swapped(TResult result) => result;

    /// <summary>A pairing answered exactly before any decomposition, such as a circle against a concave perimeter.</summary>
    static virtual bool TryDirect(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose, out TResult result)
    {
        result = default!;
        return false;
    }
}

/// <summary>
/// The single pair table for filled shapes. Poses are neither validated nor bounds-tested for the whole pair here:
/// the caller owns both. Only per-part rejects happen inside.
/// </summary>
internal static class ShapePairQuery2D
{
    private const int IndexedPartCount = 32;
    private static readonly ConditionalWeakTable<object, CompositeIndex> CompositeIndexes = [];

    internal static TResult Query<TQuery, TResult>(Shape2D first, Similarity2D firstPose, Shape2D second, Similarity2D secondPose) where TQuery : IShapePairQuery2D<TResult>
    {
        if (TQuery.TryDirect(first, firstPose, second, secondPose, out var direct)) return direct;
        if (first is SimplePolygon2D firstPolygon) return Parts<TQuery, TResult>(firstPolygon.ConvexPieces, firstPose, second, secondPose);
        if (second is SimplePolygon2D secondPolygon) return TQuery.Swapped(Parts<TQuery, TResult>(secondPolygon.ConvexPieces, secondPose, first, firstPose));
        if (first is CompositeShape2D firstComposite) return Parts<TQuery, TResult>(firstComposite, firstPose, second, secondPose);
        if (second is CompositeShape2D secondComposite) return TQuery.Swapped(Parts<TQuery, TResult>(secondComposite, secondPose, first, firstPose));
        return (first, second) switch
        {
            (ConvexShape2D a, ConvexShape2D b) => TQuery.Convex(a, firstPose, b, secondPose),
            (ConvexShape2D a, HalfSpace2D b) => TQuery.ConvexHalfSpace(a, firstPose, b, secondPose),
            (HalfSpace2D a, ConvexShape2D b) => TQuery.Swapped(TQuery.ConvexHalfSpace(b, secondPose, a, firstPose)),
            (HalfSpace2D a, HalfSpace2D b) => TQuery.HalfSpaces(a, firstPose, b, secondPose),
            _ => throw new UnreachableException(),
        };
    }

    // Each convex part answers independently and the best answer wins. Never use a union support map here:
    // that would query the composite's convex hull and fill its notches.
    private static TResult Parts<TQuery, TResult>(CompositeShape2D composite, Similarity2D compositePose, Shape2D other, Similarity2D otherPose) where TQuery : IShapePairQuery2D<TResult>
    {
        var reject = TQuery.RejectsOnBounds;
        if (reject && composite.Parts.Length > IndexedPartCount) return IndexedParts<TQuery, TResult>(composite, compositePose, other, otherPose);
        var best = TQuery.None;
        var otherBounds = reject ? ShapeBounds2D.CalculateTransformed(other, otherPose) : default;
        foreach (var part in composite.Parts)
        {
            if (reject && !ShapeBounds2D.CalculateTransformed(part, compositePose).Intersects(otherBounds)) continue;
            var result = Query<TQuery, TResult>(part, compositePose, other, otherPose);
            if (TQuery.Compare(result, best) > 0) best = result;
            if (TQuery.IsFinal(best)) break;
        }
        return best;
    }

    private static TResult IndexedParts<TQuery, TResult>(CompositeShape2D composite, Similarity2D compositePose, Shape2D other, Similarity2D otherPose) where TQuery : IShapePairQuery2D<TResult>
    {
        var index = CompositeIndexes.GetValue(composite.PartsIdentity, static parts => new CompositeIndex((Shape2D[])parts));
        var localBounds = ShapeBounds2D.CalculateInFrame(other, otherPose, compositePose);
        var best = TQuery.None;
        var bestPart = int.MaxValue;
        Visit(0);
        return best;

        void Visit(int nodeIndex)
        {
            if (TQuery.IsFinal(best)) return;
            var node = index.Nodes[nodeIndex];
            if (!node.Bounds.Intersects(localBounds)) return;
            if (node.Part < 0)
            {
                Visit(node.Left);
                Visit(node.Right);
                return;
            }
            var result = Query<TQuery, TResult>(index.Parts[node.Part], compositePose, other, otherPose);
            var order = TQuery.Compare(result, best);
            if (order > 0 || order == 0 && node.Part < bestPart)
            {
                best = result;
                bestPart = node.Part;
            }
        }
    }

    // Immutable shapes permit a reusable local-space BVH. Transform the query into its coordinates;
    // moving the body does not rebuild the tree. Ties retain the original part ordering.
    private sealed class CompositeIndex
    {
        internal readonly Shape2D[] Parts;
        internal readonly List<CompositeNode> Nodes = [];

        internal CompositeIndex(Shape2D[] shapes)
        {
            Parts = shapes;
            var bounds = Parts.Select(ShapeBounds2D.Calculate).ToArray();
            var parts = Enumerable.Range(0, Parts.Length).ToArray();
            Build(0, parts.Length);

            int Build(int start, int count)
            {
                var box = bounds[parts[start]];
                var centers = Rect2f.FromPoints(box.Center, box.Center);
                for (var i = start + 1; i < start + count; i++)
                {
                    box = box.Union(bounds[parts[i]]);
                    centers = centers.Union(Rect2f.FromPoints(bounds[parts[i]].Center, bounds[parts[i]].Center));
                }
                var nodeIndex = Nodes.Count;
                Nodes.Add(new(box, -1, -1, count == 1 ? parts[start] : -1));
                if (count == 1) return nodeIndex;
                var sortX = centers.Max.X - centers.Min.X >= centers.Max.Y - centers.Min.Y;
                Array.Sort(parts, start, count, Comparer<int>.Create((a, b) =>
                    (sortX ? bounds[a].Center.X : bounds[a].Center.Y).CompareTo(sortX ? bounds[b].Center.X : bounds[b].Center.Y)));
                var half = count / 2;
                var left = Build(start, half);
                var right = Build(start + half, count - half);
                Nodes[nodeIndex] = new(box, left, right, -1);
                return nodeIndex;
            }
        }
    }

    private readonly record struct CompositeNode(Rect2f Bounds, int Left, int Right, int Part);
}
