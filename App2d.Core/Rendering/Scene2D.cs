using App2d.Core.Validation;
using App2d.Rendering;
using System.Collections;

namespace App2d.Core.Rendering;

/// <summary>
/// Everything that is drawn, in the order it is drawn. Each thing is added to a layer: lower layers are drawn first, and
/// within a layer things are drawn in the order they were added. That is the whole rule for order among things. Order
/// within a thing belongs to the thing: a <see cref="RenderGroup2D"/> for parts, or whatever its own
/// <see cref="IRenderable2D.Draw"/> does.
/// </summary>
public sealed class Scene2D : IEnumerable<IRenderable2D>
{
    // Kept in draw order.
    private readonly List<(IRenderable2D Item, int Layer)> _entries = [];

    public int Count => _entries.Count;

    /// <summary>Every shape in the scene, in draw order, including those inside groups. For looking a scene over, not for every frame: it allocates.</summary>
    public IEnumerable<WorldObject2D> WorldObjects => _entries.SelectMany(entry => Leaves(entry.Item));

    public void Add(IRenderable2D item, int layer = 0)
    {
        Ensure.ThrowIfNull(item);
        Ensure.ThrowIf(Contains(item), "The item is already in the scene.", nameof(item));
        // After everything already on its layer, before the first thing on a higher one.
        var index = _entries.Count;
        while (index > 0 && _entries[index - 1].Layer > layer)
        {
            index--;
        }

        _entries.Insert(index, (item, layer));
    }

    public bool Remove(IRenderable2D item)
    {
        for (var index = 0; index < _entries.Count; index++)
        {
            if (ReferenceEquals(_entries[index].Item, item))
            {
                _entries.RemoveAt(index);
                return true;
            }
        }

        return false;
    }

    public bool Contains(IRenderable2D item)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Item, item))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The layer an item was added to.</summary>
    public int LayerOf(IRenderable2D item)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Item, item))
            {
                return entry.Layer;
            }
        }

        throw Ensure.CreateInvalid("The item is not in the scene.", nameof(item));
    }

    internal void Draw(Renderer2D renderer)
    {
        // By index: something that draws may not add to or remove from the scene, and this says so by throwing.
        var count = _entries.Count;
        for (var index = 0; index < count; index++)
        {
            _entries[index].Item.Draw(renderer);
            Ensure.ThrowIf(_entries.Count != count, "The scene changed while it was being drawn.");
        }
    }

    /// <summary>The things in the scene, in draw order. Walking them with foreach allocates nothing.</summary>
    public Enumerator GetEnumerator() => new(_entries.GetEnumerator());
    IEnumerator<IRenderable2D> IEnumerable<IRenderable2D>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1815", Justification = "A mutable foreach cursor has no useful value-equality contract.")]
    public struct Enumerator : IEnumerator<IRenderable2D>
    {
        private List<(IRenderable2D Item, int Layer)>.Enumerator _entries;

        internal Enumerator(List<(IRenderable2D Item, int Layer)>.Enumerator entries) => _entries = entries;

        public readonly IRenderable2D Current => _entries.Current.Item;
        readonly object IEnumerator.Current => Current;
        public bool MoveNext() => _entries.MoveNext();
        public readonly void Reset() => throw new NotSupportedException();
        public void Dispose() => _entries.Dispose();
    }

    private static IEnumerable<WorldObject2D> Leaves(IRenderable2D item) => item switch
    {
        WorldObject2D worldObject => [worldObject],
        RenderGroup2D group => group.SelectMany(Leaves),
        _ => []
    };
}
