using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering.Characters;
using App2d.Core.Validation;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using XnaRectangle = Microsoft.Xna.Framework.Rectangle;

namespace App2d.Core.Rendering;

public sealed partial class Renderer2D
{
    private PointCharacterRenderer? _characterRenderer;
    private LayeredMesh? _underlayMesh;
    private LayeredMesh? _characterMesh;

    internal PointCharacterRenderer? CharacterRenderer => _characterRenderer;

    /// <summary>Draws the bones and joints of a character's current pose as a screen-space debug overlay.</summary>
    public void DrawSkeleton(CharacterVisual2D character)
    {
        RequireFrame();
        Ensure.NotNull(character);
        if (!character.IsVisible || character.Pose is not { } pose) return;

        var placement = character.LocalToWorld;
        var joints = pose.Skeleton.Joints;
        var world = pose.World;
        for (var i = 0; i < joints.Length; i++)
        {
            var parent = joints[i].Parent;
            if (parent == Skeleton2D.NoParent) continue;
            DrawScreenSegment(
                View.WorldToDevice(placement.TransformPoint(world[(int)parent].Translation)),
                View.WorldToDevice(placement.TransformPoint(world[i].Translation)),
                DebugTheme.SkeletonBone);
        }

        foreach (var joint in world)
            DrawScreenDisk(View.WorldToDevice(placement.TransformPoint(joint.Translation)), 3f, DebugTheme.SkeletonJoint);
    }

    /// <summary>
    /// Draws a character in a depth layer of its own, over everything drawn so far. Its pieces are layered against each
    /// other by depth; where it comes among other things is the order of the calls, as for anything else.
    /// </summary>
    public void Draw(CharacterVisual2D character)
    {
        RequireFrame();
        Ensure.NotNull(character);
        if (!character.IsVisible || character.Pose is not { } pose || !character.MayDrawIn(View.VisibleWorldBounds))
        {
            return;
        }

        DrawLayeredMesh(character.LocalToWorld, character.VertexEffects, character.Underlay,
            (Pose: pose, character.Drawn, Time: _effectTime),
            static (mesh, state) => AttachmentPainter.Paint(mesh, state.Pose.Posed, CollectionsMarshal.AsSpan(state.Drawn), state.Time));
    }

    /// <summary>Draws a standalone <see cref="GraphicVisual2D"/> (2D shapes, curves, extrusions, or 3D solids) in its own depth layer.</summary>
    public void Draw(GraphicVisual2D visual)
    {
        RequireFrame();
        Ensure.NotNull(visual);
        if (!visual.IsVisible || !visual.MayDrawIn(View.VisibleWorldBounds))
        {
            return;
        }

        DrawLayeredMesh(visual.LocalToWorld, visual.VertexEffects, null,
            (Visual: visual, Time: _effectTime),
            static (mesh, state) =>
            {
                var frame = state.Visual.Rotation3D == Quaternion.Identity
                    ? Frame3D.Identity
                    : Frame3D.FromQuaternion(state.Visual.Rotation3D);
                state.Visual.Graphic.Paint(mesh, frame, 0, new RenderContext(state.Time, state.Visual.State));
            });
    }

    private void DrawLayeredMesh<TState>(
        Similarity2D localToWorld,
        ImmutableArray<MeshVertexEffect2D> vertexEffects,
        ILayeredUnderlay2D? underlaySource,
        TState state,
        Action<LayeredMesh, TState> paint)
    {
        var localToDevice = View.LocalToDevice(localToWorld.ToMatrix());
        (_characterMesh ??= new()).Clear();
        _characterMesh.PixelsPerUnit = MathF.Sqrt(MathF.Abs(localToDevice.GetDeterminant()));
        paint(_characterMesh, state);
        _characterMesh.ApplyVertexEffects(vertexEffects, _effectTime);
        if (_desaturation > 0f)
        {
            _characterMesh.Desaturate(_desaturation);
        }

        LayeredMesh? underlay = null;
        if (underlaySource is { IsVisible: true })
        {
            (_underlayMesh ??= new(4096)).Clear();
            underlaySource.Build(_underlayMesh);
            if (_underlayMesh.Count > 0)
            {
                if (_desaturation > 0f)
                {
                    _underlayMesh.Desaturate(_desaturation);
                }

                underlay = _underlayMesh;
            }
        }

        if (!TryGetDeviceScissor(_characterMesh, underlay, localToDevice, _device.Viewport, out var scissor))
        {
            return;
        }

        Flush();
        if (_characterRenderer is null)
        {
            _characterRenderer = new(_device);
            if (_frameActive)
            {
                _characterRenderer.BeginFrame();
            }
        }

        var world = LayeredMeshRenderer.ToXnaMatrix(localToDevice);
        var projection = LayeredMeshRenderer.DeviceProjection(_device.Viewport.Width, _device.Viewport.Height);
        _characterRenderer.DrawActor(_characterMesh, projection, world, underlay, scissor);
    }

    private static bool TryGetDeviceScissor(
        LayeredMesh primary,
        LayeredMesh? secondary,
        Matrix3x2 localToDevice,
        Viewport viewport,
        out XnaRectangle scissor)
    {
        var hasPrimary = primary.Count > 0;
        var hasSecondary = secondary is { Count: > 0 };
        if (!hasPrimary && !hasSecondary)
        {
            scissor = default;
            return false;
        }

        Vector2f localMin, localMax;
        if (hasPrimary && hasSecondary)
        {
            localMin = Vector2f.Min(primary.Min.XY, secondary!.Min.XY);
            localMax = Vector2f.Max(primary.Max.XY, secondary.Max.XY);
        }
        else if (hasPrimary)
        {
            localMin = primary.Min.XY;
            localMax = primary.Max.XY;
        }
        else
        {
            localMin = secondary!.Min.XY;
            localMax = secondary.Max.XY;
        }

        var c0 = Vector2f.Transform(localMin, localToDevice);
        var c1 = Vector2f.Transform(new(localMax.X, localMin.Y), localToDevice);
        var c2 = Vector2f.Transform(localMax, localToDevice);
        var c3 = Vector2f.Transform(new(localMin.X, localMax.Y), localToDevice);

        var minX = MathF.Min(MathF.Min(c0.X, c1.X), MathF.Min(c2.X, c3.X));
        var minY = MathF.Min(MathF.Min(c0.Y, c1.Y), MathF.Min(c2.Y, c3.Y));
        var maxX = MathF.Max(MathF.Max(c0.X, c1.X), MathF.Max(c2.X, c3.X));
        var maxY = MathF.Max(MathF.Max(c0.Y, c1.Y), MathF.Max(c2.Y, c3.Y));
        if (!float.IsFinite(minX) || !float.IsFinite(minY) || !float.IsFinite(maxX) || !float.IsFinite(maxY))
        {
            scissor = default;
            return false;
        }

        var left = (int)MathF.Max(0f, MathF.Floor(minX) - 1f);
        var top = (int)MathF.Max(0f, MathF.Floor(minY) - 1f);
        var right = (int)MathF.Min(viewport.Width, MathF.Ceiling(maxX) + 1f);
        var bottom = (int)MathF.Min(viewport.Height, MathF.Ceiling(maxY) + 1f);
        if (right <= left || bottom <= top)
        {
            scissor = default;
            return false;
        }

        scissor = new XnaRectangle(left, top, right - left, bottom - top);
        return true;
    }

    private void DisposeCharacters()
    {
        _characterRenderer?.Dispose();
    }
}
