using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Combat;
using App2d.Views.Hero;

namespace App2d.Views.Combat;

/// <summary>
/// Draws one shooter's shots in flight: an enemy's, or the player's. A shot that is a part, such as a rock or a spear, is
/// drawn as that part with its middle where the shot is; any other is an arrow. A pointed one is turned the way it flies.
/// </summary>
internal sealed class ShotViews(Scene2D scene, TextureCache2D textures) : IDisposable
{
    private readonly List<View> _views = [];

    public void Update(IReadOnlyList<Shot> flying, bool visible)
    {
        var count = visible ? flying.Count : 0;
        for (var i = 0; i < count; i++)
        {
            var shot = flying[i];
            if (i == _views.Count)
            {
                _views.Add(new(scene, textures, shot));
            }
            else if (!_views[i].Fits(shot))
            {
                _views[i].Remove();
                _views[i] = new(scene, textures, shot);
            }

            _views[i].Show(shot);
        }

        for (var i = count; i < _views.Count; i++)
        {
            _views[i].Hide();
        }
    }

    public void Dispose()
    {
        foreach (var view in _views)
        {
            view.Remove();
        }
    }

    /// <summary>One shot's drawing, kept and used again for the next shot of the same kind.</summary>
    private sealed class View
    {
        private readonly Scene2D _scene;
        private readonly CharacterPart? _part;
        private readonly Vector2f _size, _middle;
        private readonly CharacterVisual2D? _thing;
        private readonly WorldObject2D? _arrow;

        public View(Scene2D scene, TextureCache2D textures, Shot shot)
        {
            _scene = scene;
            _part = shot.Part;
            _size = shot.Size;
            if (shot.Part is { } part)
            {
                _middle = part.Bounds().Center;
                _thing = new() { Pose = CharacterPose.Rest(Wardrobe.IconSkeleton), Scale = shot.Scale };
                _thing.Drawn.AddRange(part.Bind(0));
                scene.Add(_thing, DrawLayers.Shots);
            }
            else
            {
                _arrow = ArrowVisual.Create(textures, shot.Size);
                scene.Add(_arrow, DrawLayers.Shots);
            }
        }

        public bool Fits(Shot shot) => ReferenceEquals(shot.Part, _part) && (_thing is { } thing ? thing.Scale == shot.Scale : _size == shot.Size);

        public void Show(Shot shot)
        {
            if (_thing is { } thing)
            {
                // The part is drawn about its own middle, so that is put where the shot is.
                var axis = shot.Pointed && shot.Velocity.LengthSquared() > 0 ? Vector2f.Normalize(shot.Velocity) : Vector2f.UnitX;
                var middle = axis * _middle.X + new Vector2f(-axis.Y, axis.X) * _middle.Y;
                thing.Pose!.Transform = Similarity2D.FromAxis(shot.Position / thing.Scale - middle, axis);
                thing.IsVisible = true;
            }
            else
            {
                _arrow!.Position = shot.Position;
                _arrow.Rotation = shot.Velocity.AngleRadians;
                _arrow.IsVisible = true;
            }
        }

        public void Hide()
        {
            if (_thing is { } thing) thing.IsVisible = false;
            if (_arrow is { } arrow) arrow.IsVisible = false;
        }

        public void Remove()
        {
            if (_thing is { } thing) _scene.Remove(thing);
            if (_arrow is { } arrow) _scene.Remove(arrow);
        }
    }
}

internal static class ArrowVisual
{
    public static WorldObject2D Create(TextureCache2D textures, Vector2f size) =>
        new(AxisAlignedRectangle2D.FromSize(size), new SpriteShader2D(textures.Load("effects/bow/arrow.png")));
}
