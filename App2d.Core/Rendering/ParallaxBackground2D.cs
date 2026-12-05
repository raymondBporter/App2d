using App2d.Core.Validation;
using System.Collections;

namespace App2d.Core.Rendering;

/// <summary>Any number of background layers, drawn from greatest depth to smallest depth.</summary>
public sealed class ParallaxBackground2D : IEnumerable<ParallaxLayer2D>
{
    private readonly List<ParallaxLayer2D> _layers = [];
    private readonly List<ParallaxLayer2D> _drawOrder = [];

    public void Add(ParallaxLayer2D layer) => _layers.Add(Ensure.RequireNotNull(layer));
    public bool Remove(ParallaxLayer2D layer) => _layers.Remove(layer);

    /// <summary>
    /// The layers deepest first, and in the order they were added where two are as deep. A layer's depth can change at any
    /// time, so the order is worked out for each frame, into a list that is kept.
    /// </summary>
    internal List<ParallaxLayer2D> GetDrawOrder()
    {
        _drawOrder.Clear();
        foreach (var layer in _layers)
        {
            var index = _drawOrder.Count;
            while (index > 0 && _drawOrder[index - 1].Depth < layer.Depth)
            {
                index--;
            }

            _drawOrder.Insert(index, layer);
        }

        return _drawOrder;
    }

    public List<ParallaxLayer2D>.Enumerator GetEnumerator() => _layers.GetEnumerator();
    IEnumerator<ParallaxLayer2D> IEnumerable<ParallaxLayer2D>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
