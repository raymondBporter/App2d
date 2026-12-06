using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using App2d.Rendering;
using System.Numerics;

namespace App2d.Core.Rendering;

/// <summary>
/// A placed shape that is drawn: the shape, where it is and what it is filled with. When it is drawn among other things is
/// decided by where it is put: its layer in a <see cref="Scene2D"/>, or its place in a <see cref="RenderGroup2D"/>.
/// World-space static visuals pay for no transform allocation until <see cref="Transform"/>, <see cref="Position"/>,
/// <see cref="Rotation"/> or <see cref="Scale"/> is touched.
/// </summary>
public sealed class WorldObject2D(Shape2D shape, IShader2D shader) : IRenderable2D
{
    private Affine2D? _transform;
    private Rect2f _worldBounds;
    private int _worldBoundsVersion = -1;

    public Shape2D Shape { get; } = Ensure.RequireNotNull(shape);
    public IShader2D Shader { get; set; } = Ensure.RequireNotNull(shader);
    public bool IsVisible { get; set; } = true;

    public Affine2D Transform => _transform ??= new();
    internal Matrix3x2 Matrix => _transform?.Matrix ?? Matrix3x2.Identity;

    public Vector2f Position
    {
        get => _transform?.Position ?? Vector2f.Zero;
        set
        {
            if (_transform is null && value == Vector2f.Zero)
            {
                return;
            }

            Transform.Position = value;
        }
    }

    /// <summary>Rotation in radians.</summary>
    public float Rotation
    {
        get => _transform?.Rotation ?? 0f;
        set
        {
            if (_transform is null && value == 0f)
            {
                return;
            }

            Transform.Rotation = value;
        }
    }

    /// <summary>Uniform scale convenience channel; preserves any existing axis signs on <see cref="Transform"/>.</summary>
    public float Scale
    {
        get => _transform is null ? 1f : MathF.Abs(_transform.ScaleX);
        set
        {
            Ensure.Positive(value);
            if (_transform is null && value == 1f)
            {
                return;
            }

            var scale = Transform.Scale;
            Transform.Scale = new(MathF.CopySign(value, scale.X), MathF.CopySign(value, scale.Y));
        }
    }

    /// <summary>Calculated once when the immutable shape is attached; independent of this object's transform.</summary>
    public Rect2f LocalBounds { get; } = ShapeBounds2D.Calculate(shape);

    public Rect2f WorldBounds
    {
        get
        {
            if (_transform is null)
            {
                return LocalBounds;
            }

            if (_worldBoundsVersion == _transform.Version)
            {
                return _worldBounds;
            }

            var matrix = _transform.Matrix;
            _worldBounds = Similarity2D.TryFromMatrix(matrix, out var pose)
                ? ShapeBounds2D.CalculateTransformed(Shape, pose, LocalBounds)
                : Shape is HalfSpace2D ? Rect2f.Unbounded : LocalBounds.TransformedBy(matrix);
            _worldBoundsVersion = _transform.Version;
            return _worldBounds;
        }
    }

    public bool ContainsWorldPoint(Vector2f worldPoint)
    {
        if (_transform is null)
        {
            return Shape.ContainsPoint(worldPoint);
        }

        if (!Matrix3x2.Invert(_transform.Matrix, out var worldToLocal))
        {
            return false;
        }

        return Shape.ContainsPoint(Vector2f.Transform(worldPoint, worldToLocal));
    }

    public void Draw(Renderer2D renderer) => Ensure.RequireNotNull(renderer).Draw(this);
}
