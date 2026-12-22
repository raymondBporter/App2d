using App2d.Core.Validation;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Core.Rendering.Textures;

/// <param name="imageOrigin">
/// When set, the local point where the image's top-left corner sits, with the image upright
/// (image rows run down as local Y falls). Without it, tiles repeat from the local origin
/// using the original positive-Y convention.
/// </param>
public sealed class TextureShader2D(Texture2D texture, Vector2f tileSize,
    TextureAddressMode tileModeX = TextureAddressMode.Wrap,
    TextureAddressMode tileModeY = TextureAddressMode.Wrap,
    TextureFilter filterMode = TextureFilter.Linear,
    Vector2f? imageOrigin = null,
    Color4b? color = null) : IShader2D
{
    public Vector2f? ImageOrigin { get; } = imageOrigin;
    public Texture2D Texture { get; } = Ensure.RequireNotNull(texture);
    public Vector2f TileSize { get; } = Ensure.Positive(tileSize);
    public TextureAddressMode TileModeX { get; } = tileModeX;
    public TextureAddressMode TileModeY { get; } = tileModeY;
    public TextureFilter FilterMode { get; } = filterMode;
    /// <summary>Multiplies the texture; white draws it as it is.</summary>
    public Color4b BaseColor { get; } = color ?? Color4b.White;
}
