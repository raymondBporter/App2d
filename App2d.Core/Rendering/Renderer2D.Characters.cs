using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Validation;
using Microsoft.Xna.Framework;
using System.Runtime.InteropServices;

namespace App2d.Rendering;

public sealed partial class Renderer2D
{
    private PointCharacterRenderer? _characterRenderer;
    private LayeredMesh? _swooshMesh;

    private LayeredMesh? _characterMesh;

    /// <summary>
    /// Draws a character in a depth layer of its own, over everything drawn so far. Its pieces are layered against each
    /// other by depth; where it comes among other things is the order of the calls, as for anything else.
    /// </summary>
    public void Draw(CharacterVisual2D character)
    {
        RequireFrame();
        Ensure.ThrowIfNull(character);
        if (!character.IsVisible || character.Pose is not { } pose || !character.WorldBounds.Intersects(View.VisibleWorldBounds))
        {
            return;
        }

        var localToDevice = View.LocalToDevice(System.Numerics.Matrix3x2.CreateScale(character.Scale) * System.Numerics.Matrix3x2.CreateTranslation(character.Position.X, character.Position.Y));
        // The character goes to the GPU now, so everything batched before it has to get there first.
        Flush();
        _characterRenderer ??= new(_device);
        (_characterMesh ??= new()).Clear();
        // Device pixels per character unit, so round pieces are cut only as fine as they will be seen.
        _characterMesh.PixelsPerUnit = MathF.Sqrt(MathF.Abs(localToDevice.GetDeterminant()));
        AttachmentPainter.Paint(_characterMesh, pose.Posed, CollectionsMarshal.AsSpan(character.Drawn));
        var world = Matrix.CreateScale(pose.Facing, 1, 1) * LayeredMeshRenderer.ToXnaMatrix(localToDevice);
        var projection = LayeredMeshRenderer.DeviceProjection(_device.Viewport.Width, _device.Viewport.Height);
        LayeredMesh? swoosh = null;
        if (character.Swoosh is { IsVisible: true } visible)
        {
            (_swooshMesh ??= new(4096)).Clear();
            visible.Build(_swooshMesh);
            swoosh = _swooshMesh;
        }
        _characterRenderer.DrawActor(_characterMesh, projection, world, swoosh);
    }

    private void DisposeCharacters()
    {
        _characterRenderer?.Dispose();
    }
}
