using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using System.Collections.Immutable;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Simulation.Level;

public sealed partial class Level
{
    private readonly List<RigidBody2D> _giantTreeBranches = [];
    public ImmutableArray<GiantTree> GiantTrees { get; private set; } = [];
    public IReadOnlyList<RigidBody2D> GiantTreeBranches => _giantTreeBranches;

    /// <summary>Replaces the giant trees and the one-way platforms their branches make.</summary>
    public void ReloadGiantTrees(IEnumerable<GiantTree> trees)
    {
        var replacements = ValidateTrees(trees);
        RemoveGiantTreeBranches();
        GiantTrees = replacements;
        CreateGiantTreeBranches();
        _revision++;
    }

    private static ImmutableArray<GiantTree> ValidateTrees(IEnumerable<GiantTree> trees)
    {
        Ensure.ThrowIfNull(trees);
        var result = trees.ToImmutableArray();
        Ensure.ThrowIfContainsNull(result.AsSpan(), nameof(trees));
        return result;
    }

    private void CreateGiantTreeBranches()
    {
        foreach (var tree in GiantTrees)
        {
            foreach (var branch in tree.Branches)
            {
                var platform = new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(branch.Bounds.Size))
                {
                    Position = branch.Bounds.Center
                };
                var body = _physics.AddBody(platform, BodyMotionType2D.Static);
                body.CollisionLayer = Layers.World;
                body.CollisionMask = CollisionMask.All;
                PlatformRules.Attach(_physics).Surface(body).OneWaySurfaceNormal = Vector2f.UnitY;
                body.Restitution = 0;
                _giantTreeBranches.Add(body);
            }
        }
    }

    private void RemoveGiantTreeBranches()
    {
        foreach (var body in _giantTreeBranches)
        {
            _physics.RemoveBody(body);
        }

        _giantTreeBranches.Clear();
    }
}
