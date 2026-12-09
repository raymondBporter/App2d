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
/// </summary>
public sealed class WorldObject2D(Shape2D shape, IShader2D shader) : IRenderable2D
{
    private Vector2f _position;
    private float _rotation;
    private Vector2f _scale = Vector2f.One;
    private Matrix3x2 _matrix = Matrix3x2.Identity;
    private Rect2f _worldBounds;
    private bool _matrixDirty;
    private bool _worldBoundsDirty = true;

    public Shape2D Shape { get; } = Ensure.RequireNotNull(shape);
    public IShader2D Shader { get; set; } = Ensure.RequireNotNull(shader);
    public bool IsVisible { get; set; } = true;

    private bool IsIdentity => _position == Vector2f.Zero && _rotation == 0f && _scale == Vector2f.One;

    public Vector2f Position
    {
        get => _position;
        set
        {
            Ensure.Finite(value);
            if (_position == value)
            {
                return;
            }

            _position = value;
            _matrixDirty = true;
            _worldBoundsDirty = true;
        }
    }

    /// <summary>Rotation in radians.</summary>
    public float Rotation
    {
        get => _rotation;
        set
        {
            Ensure.Finite(value);
            if (_rotation == value)
            {
                return;
            }

            _rotation = value;
            _matrixDirty = true;
            _worldBoundsDirty = true;
        }
    }

    /// <summary>Independent axis scales, applied before rotation and translation.</summary>
    public Vector2f Scale
    {
        get => _scale;
        set
        {
            Ensure.Finite(value);
            if (_scale == value)
            {
                return;
            }

            _scale = value;
            _matrixDirty = true;
            _worldBoundsDirty = true;
        }
    }

    public Matrix3x2 Matrix
    {
        get
        {
            if (!_matrixDirty)
            {
                return _matrix;
            }

            _matrix = _rotation == 0f
                ? Matrix3x2.CreateScale(_scale.ToVector2()) * Matrix3x2.CreateTranslation(_position.ToVector2())
                : Matrix3x2.CreateScale(_scale.ToVector2()) * Matrix3x2.CreateRotation(_rotation) * Matrix3x2.CreateTranslation(_position.ToVector2());
            _matrixDirty = false;
            return _matrix;
        }
    }

    /// <summary>Calculated once when the immutable shape is attached; independent of this object's transform.</summary>
    public Rect2f LocalBounds { get; } = ShapeBounds2D.Calculate(shape);

    public Rect2f WorldBounds
    {
        get
        {
            if (IsIdentity)
            {
                return LocalBounds;
            }

            if (!_worldBoundsDirty)
            {
                return _worldBounds;
            }

            var matrix = Matrix;
            _worldBounds = Similarity2D.TryFromMatrix(matrix, out var pose)
                ? ShapeBounds2D.CalculateTransformed(Shape, pose, LocalBounds)
                : Shape is HalfSpace2D ? Rect2f.Unbounded : LocalBounds.TransformedBy(matrix);
            _worldBoundsDirty = false;
            return _worldBounds;
        }
    }

    public bool ContainsWorldPoint(Vector2f worldPoint)
    {
        if (IsIdentity)
        {
            return Shape.ContainsPoint(worldPoint);
        }

        if (!Matrix3x2.Invert(Matrix, out var worldToLocal))
        {
            return false;
        }

        return Shape.ContainsPoint(Vector2f.Transform(worldPoint, worldToLocal));
    }

    public void Draw(Renderer2D renderer) => Ensure.RequireNotNull(renderer).Draw(this);
}
