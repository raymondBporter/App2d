using App2d.Core.Geometry.Primitives;

namespace App2d.Core.Collision.BroadPhase;

/// <summary>
/// A set of items known only by an axis-aligned rectangle each. It answers which items a rectangle meets and which items
/// meet each other; rectangles that only touch along an edge count as meeting. It knows nothing of layers, sensors or
/// shapes: whoever owns it filters what comes back and runs the exact tests.
/// <para>
/// An item is added with its rectangle and gets a proxy number back. The owner keeps that number and uses it to move or
/// remove the item, so no implementation has to look an item up. A removed proxy's number is handed out again later.
/// </para>
/// <para>
/// Results come in no particular order and the order may differ between implementations, so an owner that needs the same
/// outcome whichever implementation is plugged in sorts them itself.
/// </para>
/// </summary>
public interface IBroadPhase2D<T> where T : class
{
    int Count { get; }

    /// <summary>Adds an item and returns the proxy that names it from now on.</summary>
    int Add(T item, Rect2f bounds);

    /// <summary>Gives a proxy a new rectangle.</summary>
    void Move(int proxy, Rect2f bounds);

    void Remove(int proxy);

    void Clear();

    /// <summary>Appends every item whose rectangle meets <paramref name="bounds"/>, each once.</summary>
    void Query(Rect2f bounds, List<T> results);

    /// <summary>Appends every pair of items whose rectangles meet, each pair once, either item first.</summary>
    void CollectPairs(List<BroadPhasePair2D<T>> pairs);
}
