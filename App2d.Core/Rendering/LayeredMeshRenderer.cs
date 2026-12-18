using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Validation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaRectangle = Microsoft.Xna.Framework.Rectangle;

namespace App2d.Core.Rendering;

/// <summary>
/// GPU submission of <see cref="LayeredMesh"/> through a fixed orthographic camera that turns each vertex's layer into depth.
/// The caller owns targets, colour clearing, camera and draw ordering; <see cref="ClearDepth"/> starts a new depth layer.
/// </summary>
public class LayeredMeshRenderer : IDisposable
{
    private const int MaxStreamingRingVertices = 131_072;
    private readonly BasicEffect _effect;
    private readonly RasterizerState _scissorRasterizer = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private readonly MeshBufferCache<LayeredMesh> _meshes = new();

    public LayeredMeshRenderer(GraphicsDevice device)
    {
        Device = device;
        _effect = new(device)
        {
            VertexColorEnabled = true,
            LightingEnabled = false
        };
    }

    protected GraphicsDevice Device { get; }
    protected bool Disposed { get; private set; }

    /// <summary>Maximum resident vertex-buffer bytes; least recently drawn meshes are released after submission.</summary>
    public long MeshCacheBudgetBytes
    {
        get;
        set
        {
            Ensure.NonNegative(value);
            field = value;
        }
    } = 32 * 1024 * 1024;
    public long CachedMeshBytes => _meshes.Bytes;
    /// <summary>Total uploads since construction. Changing only a draw matrix does not upload vertices.</summary>
    public long MeshUploadCount { get; private set; }
    public long MeshDrawCount { get; private set; }
    public long DepthClearCount { get; private set; }

    /// <summary>Device pixels (y down) to clip space, keeping layer depth: model z from -64 (nearest) to 64 maps to 0..1.</summary>
    public static Matrix DeviceProjection(int width, int height)
    {
        var projection = Matrix.CreateOrthographicOffCenter(0, width, height, 0, -64, 64);
        // Exported Z grows away from the fixed camera. XNA's orthographic helper uses the opposite convention.
        projection.M33 = 1f / 128;
        projection.M43 = .5f;
        return projection;
    }

    /// <summary>Model units (y up) to device pixels: the model origin lands on the anchor; depth is left in model units.</summary>
    public static Matrix View(Vector2f anchor, float pixelsPerUnit)
        => Matrix.CreateScale(pixelsPerUnit, -pixelsPerUnit, 1) * Matrix.CreateTranslation(anchor.X, anchor.Y, 0);

    /// <summary>A fixed camera on a target of the given size: <see cref="View"/> over <see cref="DeviceProjection"/>.</summary>
    public static Matrix Projection(int width, int height, Vector2f anchor, float pixelsPerUnit)
        => View(anchor, pixelsPerUnit) * DeviceProjection(width, height);

    public static Matrix Projection(FrameView2D view) => ToXnaMatrix(view.WorldToDeviceMatrix) *
        DeviceProjection((int)view.TargetBounds.Width, (int)view.TargetBounds.Height);

    internal static Matrix ToXnaMatrix(System.Numerics.Matrix3x2 matrix) => new(
        matrix.M11, matrix.M12, 0, 0,
        matrix.M21, matrix.M22, 0, 0,
        0, 0, 1, 0,
        matrix.M31, matrix.M32, 0, 1);

    /// <summary>Starts a new depth layer: later draws no longer test against anything drawn before.</summary>
    public void ClearDepth()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        Device.Clear(ClearOptions.DepthBuffer, Color4b.Transparent, 1, 0);
        DepthClearCount++;
    }

    public void Draw(LayeredMesh mesh, Matrix projection, Matrix world, Texture2D? texture = null, bool writeDepth = true, int start = 0, int? count = null, bool additive = false, XnaRectangle? scissor = null)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        Ensure.NotNull(mesh);
        var vertexCount = count ?? (mesh.Count - start);
        if (start < 0 || start > mesh.Count || vertexCount < 0 || vertexCount > mesh.Count - start
            || start % 3 != 0 || vertexCount % 3 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "The draw range must contain complete triangles within the mesh.");
        }
        if (vertexCount == 0)
        {
            return;
        }

        XnaRectangle? clippedScissor = null;
        if (scissor is { } rect)
        {
            var clipped = XnaRectangle.Intersect(rect, Device.Viewport.Bounds);
            if (clipped.Width <= 0 || clipped.Height <= 0)
            {
                return;
            }

            clippedScissor = clipped;
        }

        var buffers = GetMeshBuffers(mesh);
        var blend = Device.BlendState;
        var depth = Device.DepthStencilState;
        var raster = Device.RasterizerState;
        var sampler = Device.SamplerStates[0];
        var previousScissor = Device.ScissorRectangle;
        try
        {
            Device.BlendState = additive ? BlendState.Additive : BlendState.NonPremultiplied;
            Device.DepthStencilState = writeDepth ? DepthStencilState.Default : DepthStencilState.DepthRead;
            if (clippedScissor is { } activeScissor)
            {
                Device.ScissorRectangle = activeScissor;
                Device.RasterizerState = _scissorRasterizer;
            }
            else
            {
                Device.RasterizerState = RasterizerState.CullNone;
            }
            Device.SamplerStates[0] = SamplerState.LinearClamp;
            _effect.World = world;
            _effect.View = Matrix.Identity;
            _effect.Projection = projection;
            _effect.TextureEnabled = texture is not null;
            _effect.Texture = texture;
            Device.SetVertexBuffer(buffers.Vertices);
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                // Bounded submissions work with every supported MonoGame primitive count limit.
                var end = start + vertexCount;
                for (var offset = start; offset < end; offset += 24576)
                {
                    Device.DrawPrimitives(PrimitiveType.TriangleList, buffers.BaseVertex + offset, Math.Min(24576, end - offset) / 3);
                    MeshDrawCount++;
                }
            }
        }
        finally
        {
            Device.SetVertexBuffer(null);
            _meshes.Trim(MeshCacheBudgetBytes);
            Device.BlendState = blend;
            Device.DepthStencilState = depth;
            Device.RasterizerState = raster;
            Device.SamplerStates[0] = sampler;
            if (clippedScissor.HasValue)
            {
                Device.ScissorRectangle = previousScissor;
            }
        }
    }

    private MeshBuffers GetMeshBuffers(LayeredMesh mesh)
    {
        var stride = VertexPositionColorTexture.VertexDeclaration.VertexStride;
        var hasBuffers = _meshes.TryGet(mesh, out var buffers);
        var rebuilds = hasBuffers && buffers.Version != mesh.Version ? buffers.Rebuilds + 1 : 0;
        var needsRingGrowth = hasBuffers &&
            buffers.Version != mesh.Version &&
            rebuilds >= 2 &&
            buffers.WriteOffset + mesh.Count > buffers.Vertices.VertexCount &&
            buffers.Vertices.VertexCount < MaxStreamingRingVertices &&
            (long)MaxStreamingRingVertices * stride <= MeshCacheBudgetBytes;

        if (!hasBuffers || buffers.Vertices.VertexCount < mesh.Count || needsRingGrowth)
        {
            // Geometric growth avoids reallocating the GPU buffer as a pose grows; frequently rebuilt streaming meshes
            // expand into a ring buffer so multiple actors per frame append with NoOverwrite instead of discarding every draw.
            var minVertices = needsRingGrowth ? Math.Max(mesh.Count, MaxStreamingRingVertices) : mesh.Count;
            var capacity = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)minVertices);
            buffers = new MeshBuffers(new DynamicVertexBuffer(Device, VertexPositionColorTexture.VertexDeclaration, capacity, BufferUsage.WriteOnly))
            {
                Version = mesh.Version - 1,
                Rebuilds = rebuilds
            };
            _meshes.Add(mesh, buffers);
        }
        if (buffers.Version != mesh.Version)
        {
            var dynamicBuffer = (DynamicVertexBuffer)buffers.Vertices;
            if (buffers.WriteOffset > 0 && buffers.WriteOffset + mesh.Count <= dynamicBuffer.VertexCount)
            {
                dynamicBuffer.SetData(buffers.WriteOffset * stride, mesh.Buffer, 0, mesh.Count, stride, SetDataOptions.NoOverwrite);
                buffers.BaseVertex = buffers.WriteOffset;
                buffers.WriteOffset += mesh.Count;
            }
            else
            {
                dynamicBuffer.SetData(0, mesh.Buffer, 0, mesh.Count, stride, SetDataOptions.Discard);
                buffers.BaseVertex = 0;
                buffers.WriteOffset = mesh.Count;
            }
            buffers.Rebuilds = rebuilds;
            buffers.Version = mesh.Version;
            MeshUploadCount++;
        }
        return buffers;
    }

    /// <summary>Releases retained meshes, for example when replacing a studio document.</summary>
    public void ClearMeshCache()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        _meshes.Dispose();
    }

    public void Dispose()
    {
        if (Disposed)
        {
            return;
        }
        Dispose(true);
        Disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases GPU resources; overrides release their own, then call the base.</summary>
    protected virtual void Dispose(bool disposing)
    {
        _meshes.Dispose();
        _scissorRasterizer.Dispose();
        _effect.Dispose();
    }
}
