using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Simulation.Combat;

namespace App2d.Views.Combat;

/// <summary>Places one shooter's projectile art. Reuse scene objects even when the next shot is a different weapon.</summary>
internal sealed class ShotViews(Scene2D scene) : IDisposable
{
    private readonly List<GraphicVisual2D> _views = [];
    private readonly Dictionary<ProjectileId, ProjectileArt> _art = [];

    public void Update(IReadOnlyList<Shot> flying, bool visible)
    {
        var used = 0;
        for (var i = 0; visible && i < flying.Count; i++)
        {
            var shot = flying[i];
            var id = shot.ProjectileId;
            if (id == default) continue;
            if (!_art.TryGetValue(id, out var art))
                _art[id] = art = GameResources.Shared.Get<ProjectileArt>(id.Name);

            if (used == _views.Count)
            {
                var visual = new GraphicVisual2D();
                scene.Add(visual, DrawLayers.Shots);
                _views.Add(visual);
            }

            var view = _views[used++];
            view.Graphic = art.Part.Visual;
            view.Scale = shot.Scale;
            var axis = shot.Pointed && shot.Velocity.LengthSquared() > 0 ? Vector2f.Normalize(shot.Velocity) : Vector2f.UnitX;
            var center = art.Center;
            var offset = axis * center.X + new Vector2f(-axis.Y, axis.X) * center.Y;
            view.Transform = Similarity2D.FromAxis(shot.Position / shot.Scale - offset, axis);
            view.IsVisible = true;
        }

        for (var i = used; i < _views.Count; i++) _views[i].IsVisible = false;
    }

    public void Dispose()
    {
        foreach (var view in _views) scene.Remove(view);
        _views.Clear();
    }
}
