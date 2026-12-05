using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using App2d.Rendering;

namespace App2d.Core.Rendering;

/// <summary>
/// A placed shape that is drawn: the shape, where it is and what it is filled with. When it is drawn among other things is
/// decided by where it is put: its layer in a <see cref="Scene2D"/>, or its place in a <see cref="RenderGroup2D"/>.
/// </summary>
public sealed class WorldObject2D(IShape2D shape, IShader2D shader) : SpatialObject2D(shape), IRenderable2D
{
    public IShader2D Shader { get; set; } = Ensure.RequireNotNull(shader);
    public bool IsVisible { get; set; } = true;

    public void Draw(Renderer2D renderer) => Ensure.RequireNotNull(renderer).Draw(this);
}
