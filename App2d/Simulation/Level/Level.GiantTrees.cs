using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Simulation;

public sealed partial class Level
{
    private readonly List<RigidBody2D> _giantTreeBranches = [];
    public ImmutableArray<GiantTree> GiantTrees { get; private set; } = [];
    public IReadOnlyList<RigidBody2D> GiantTreeBranches => _giantTreeBranches;

    /// <summary>Replaces the authored trees and their one-way platforms, publishing new level content.</summary>
    public void ReloadGiantTrees(IEnumerable<GiantTree> trees)
    {
        _ = RequireEnvironment();
        var replacements = ValidateTrees(trees);
        RemoveGiantTreeBranches();
        GiantTrees = replacements;
        CreateGiantTreeBranches();
        _definitionRevision++;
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
        var environment = RequireEnvironment();
        foreach (var tree in GiantTrees)
        {
            foreach (var branch in tree.Branches)
            {
                var platform = new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(branch.Bounds.Size))
                {
                    Position = branch.Bounds.Center
                };
                var body = environment.Physics.AddBody(platform, BodyMotionType2D.Static);
                body.CollisionLayer = environment.WorldLayer;
                body.CollisionMask = environment.WorldLayer | environment.PlayerLayer | environment.EnemyLayer;
                PlatformRules.Attach(environment.Physics).Surface(body).OneWaySurfaceNormal = Vector2f.UnitY;
                body.Restitution = 0;
                _giantTreeBranches.Add(body);
            }
        }
    }

    private void RemoveGiantTreeBranches()
    {
        foreach (var body in _giantTreeBranches)
        {
            _environment!.Physics.RemoveBody(body);
        }

        _giantTreeBranches.Clear();
    }
}
