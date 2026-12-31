using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;

namespace App2d.Simulation.Level;

/// <summary>Side-scroller traversal metadata, separate from the engine's rigid body.</summary>
public sealed class PlatformSurface
{
    internal TileSlope2D? Slope { get; set; }

    internal float FloorGap(Rect2f platform, Rect2f rider) =>
        rider.Bottom - (Slope?.FloorY(platform, rider) ?? platform.Top);

    private Vector2f? _oneWaySurfaceNormal;
    private RigidBody2D? _normalFrame;

    /// <summary>World-space outward normal of the blocking face; null makes every face solid.</summary>
    public Vector2f? OneWaySurfaceNormal
    {
        get
        {
            if (_normalFrame is null || _oneWaySurfaceNormal is not { } local) return _oneWaySurfaceNormal;
            var pose = _normalFrame.Pose;
            return pose.TransformDirection(local) / pose.Scale;
        }
        set
        {
            if (value is not { } normal)
            {
                _oneWaySurfaceNormal = null;
                _normalFrame = null;
                return;
            }
            Ensure.Finite(normal);
            var length = Ensure.Positive(normal.Length(), nameof(OneWaySurfaceNormal));
            _oneWaySurfaceNormal = Ensure.Finite(normal / length);
            _normalFrame = null;
        }
    }

    /// <summary>Attaches the blocking face to a body's axes so it follows the body as it turns.</summary>
    internal void SetLocalOneWayNormal(RigidBody2D body, Vector2f normal)
    {
        OneWaySurfaceNormal = normal;
        _normalFrame = body;
    }

    public float OneWaySlop
    {
        get;
        set => field = Ensure.NonNegative(value);
    } = 2f;

    public bool IsWallGrippable { get; set; }

    /// <summary>Resolved gameplay surface definition when configured by material key.</summary>
    public SurfaceMaterial? Material { get; internal set; }
}
