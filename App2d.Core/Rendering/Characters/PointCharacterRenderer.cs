using App2d.Core.Validation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaRectangle = Microsoft.Xna.Framework.Rectangle;

namespace App2d.Core.Rendering.Characters;

/// <summary>Draws a character's mesh in a depth layer of its own, so its pieces are layered against each other and nothing else.</summary>
public sealed class PointCharacterRenderer(GraphicsDevice device) : LayeredMeshRenderer(device)
{
    // DeviceProjection maps [-64, +64] to [0, 1]. Within a frame, actors pack from the back (+63) toward the viewer (-63)
    // whenever their screen scissors overlap, so an entire frame of characters only clears the depth buffer once.
    private const float BackCeiling = 63f;
    private const float FrontLimit = -63f;
    private const float SlabGap = 0.05f;

    private readonly List<(XnaRectangle Scissor, float Ceiling)> _dirtyRegions = [];
    private bool _frameActive;
    private bool _depthPrimed;

    /// <summary>Begins frame-scoped depth slab sharing across actors so non-overlapping and layered actors avoid full depth clears.</summary>
    public void BeginFrame()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        _frameActive = true;
        _depthPrimed = false;
        _dirtyRegions.Clear();
    }

    public void EndFrame()
    {
        _frameActive = false;
        _dirtyRegions.Clear();
    }

    /// <summary>A new depth layer, the optional underlay behind, then the character, clipped to <paramref name="scissor"/> when given.</summary>
    public void DrawActor(LayeredMesh mesh, Matrix projection, Matrix world, LayeredMesh? underlay = null, XnaRectangle? scissor = null)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        Ensure.NotNull(mesh);
        var hasUnderlay = underlay is { Count: > 0 };
        var hasMesh = mesh.Count > 0;
        if (!hasMesh && !hasUnderlay)
        {
            return;
        }

        var viewport = Device.Viewport.Bounds;
        var clipped = scissor is { } rect ? XnaRectangle.Intersect(rect, viewport) : viewport;
        if (clipped.Width <= 0 || clipped.Height <= 0)
        {
            return;
        }

        if (!_frameActive)
        {
            ClearDepth();
            if (hasUnderlay) Draw(underlay!, projection, world, scissor: clipped);
            if (hasMesh) Draw(mesh, projection, world, scissor: clipped);
            return;
        }

        var (minDepth, maxDepth) = CombinedDepthRange(mesh, hasMesh, underlay, hasUnderlay);
        var span = maxDepth - minDepth;
        if (span > BackCeiling - FrontLimit)
        {
            ClearDepth();
            _dirtyRegions.Clear();
            _depthPrimed = true;
            if (hasUnderlay) Draw(underlay!, projection, world, scissor: clipped);
            if (hasMesh) Draw(mesh, projection, world, scissor: clipped);
            _dirtyRegions.Add((clipped, FrontLimit - 1f));
            return;
        }

        if (!_depthPrimed)
        {
            ClearDepth();
            _depthPrimed = true;
        }

        var ceiling = BackCeiling;
        for (var i = 0; i < _dirtyRegions.Count; i++)
        {
            var (Scissor, Ceiling) = _dirtyRegions[i];
            if (Scissor.Intersects(clipped) && Ceiling < ceiling)
            {
                ceiling = Ceiling;
            }
        }

        var targetMax = ceiling < BackCeiling ? ceiling - SlabGap : BackCeiling;
        var newCeiling = targetMax - span;
        if (newCeiling < FrontLimit)
        {
            ClearDepth();
            _dirtyRegions.Clear();
            targetMax = BackCeiling;
            newCeiling = targetMax - span;
        }

        var zBias = targetMax - maxDepth;
        var shiftedProjection = projection;
        shiftedProjection.M43 += zBias * projection.M33;

        if (hasUnderlay)
        {
            Draw(underlay!, shiftedProjection, world, scissor: clipped);
        }

        if (hasMesh)
        {
            Draw(mesh, shiftedProjection, world, scissor: clipped);
        }

        _dirtyRegions.Add((clipped, newCeiling));
    }

    private static (float Min, float Max) CombinedDepthRange(LayeredMesh mesh, bool hasMesh, LayeredMesh? underlay, bool hasUnderlay)
    {
        if (hasMesh && hasUnderlay)
        {
            var (meshMin, meshMax) = mesh.DepthRange;
            var (underlayMin, underlayMax) = underlay!.DepthRange;
            return (MathF.Min(meshMin, underlayMin), MathF.Max(meshMax, underlayMax));
        }

        return hasMesh ? mesh.DepthRange : underlay!.DepthRange;
    }
}
