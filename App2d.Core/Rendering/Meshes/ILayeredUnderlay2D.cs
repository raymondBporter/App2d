namespace App2d.Core.Rendering;

/// <summary>Optional dynamic layered mesh drawn behind a visual in its own local coordinates and depth slab.</summary>
public interface ILayeredUnderlay2D
{
    bool IsVisible { get; }
    void Build(LayeredMesh mesh);
}
