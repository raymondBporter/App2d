using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Mounts;

namespace App2d.Views.Combat;

/// <summary>Draws the level's mounts in the pose the simulation gave them, behind whoever rides them.</summary>
public sealed class MountsView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly IReadOnlyList<Mount> _mounts;
    private readonly CharacterVisual2D[] _visuals;

    public MountsView(Scene2D scene, IReadOnlyList<Mount> mounts)
    {
        _scene = scene;
        _mounts = mounts;
        _visuals = new CharacterVisual2D[mounts.Count];
        for (var i = 0; i < _visuals.Length; i++)
        {
            scene.Add(_visuals[i] = new() { Scale = mounts[i].Scale }, DrawLayers.Mounts);
        }

        Sync();
    }

    public void Sync()
    {
        for (var i = 0; i < _visuals.Length; i++)
        {
            var mount = _mounts[i];
            var visual = _visuals[i];
            visual.IsVisible = mount.IsEnabled;
            if (!mount.IsEnabled) continue;
            visual.Pose = mount.Pose;
            visual.Drawn.Clear();
            mount.Character.AppendDrawn(visual.Drawn, mount.Pose);
        }
    }

    public void Dispose()
    {
        foreach (var visual in _visuals)
        {
            _scene.Remove(visual);
        }
    }
}
