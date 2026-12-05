using App2d.Core.Validation;
using App2d.Rendering;
using System.Collections;

namespace App2d.Core.Rendering;

/// <summary>
/// Something that draws itself: one shape, a whole character, a patch of grass. A <see cref="Scene2D"/> decides when it is
/// drawn among the other things; what order its own parts go down in is its own business, inside <see cref="Draw"/>.
/// </summary>
public interface IRenderable2D
{
    void Draw(Renderer2D renderer);
}

/// <summary>Drawing done by a method, so code that paints straight to the renderer can take a place in a scene.</summary>
public sealed class RenderPass2D(Action<Renderer2D> draw) : IRenderable2D
{
    private readonly Action<Renderer2D> _draw = Ensure.RequireNotNull(draw);

    public bool IsVisible { get; set; } = true;

    public void Draw(Renderer2D renderer)
    {
        if (IsVisible)
        {
            _draw(renderer);
        }
    }
}

/// <summary>
/// The parts of one thing, drawn together in the order they were added: first added is furthest back. The group takes one
/// place in a scene, so nothing else is ever drawn between its parts, and how they overlap each other never depends on
/// what else is in the scene. A part may itself be a group.
/// </summary>
public sealed class RenderGroup2D : IRenderable2D, IEnumerable<IRenderable2D>
{
    private readonly List<IRenderable2D> _parts = [];

    public bool IsVisible { get; set; } = true;
    public int Count => _parts.Count;

    public void Add(IRenderable2D part)
    {
        Ensure.ThrowIfNull(part);
        Ensure.ThrowIf(_parts.Contains(part), "The part is already in the group.", nameof(part));
        _parts.Add(part);
    }

    public bool Remove(IRenderable2D part) => _parts.Remove(part);

    public void Draw(Renderer2D renderer)
    {
        if (!IsVisible)
        {
            return;
        }

        foreach (var part in _parts)
        {
            part.Draw(renderer);
        }
    }

    public List<IRenderable2D>.Enumerator GetEnumerator() => _parts.GetEnumerator();
    IEnumerator<IRenderable2D> IEnumerable<IRenderable2D>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
