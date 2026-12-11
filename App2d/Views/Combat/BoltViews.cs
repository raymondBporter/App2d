using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Combat;
using App2d.Views.Hero;
using System.Numerics;

namespace App2d.Views.Combat;

/// <summary>Pooled visuals for one shooter's flying bolts and thrown rocks: an enemy's, or the player's rocks.</summary>
internal sealed class BoltViews(Scene2D scene, TextureCache2D textures) : IDisposable
{
    private static readonly Vector2f[] RockVertices = [new(-.5f, -.15f), new(-.2f, -.5f), new(.35f, -.4f), new(.5f, .1f), new(.2f, .5f), new(-.35f, .4f)];
    private readonly List<(WorldObject2D Visual, Vector2f Size, bool Rock)> _bolts = [];

    public void Update(IReadOnlyList<Bullet> flying, bool visible)
    {
        var count = visible ? flying.Count : 0;
        for (var i = 0; i < count; i++)
        {
            var bolt = flying[i];
            var rock = !bolt.IsArrow;
            if (i == _bolts.Count)
            {
                _bolts.Add(AddBolt(bolt.Size, rock));
            }
            else if (_bolts[i].Size != bolt.Size || _bolts[i].Rock != rock)
            {
                var previous = _bolts[i].Visual;
                _bolts[i] = AddBolt(bolt.Size, rock);
                scene.Remove(previous);
            }

            var visual = _bolts[i].Visual;
            visual.Position = bolt.Position;
            if (!rock) visual.Rotation = bolt.Velocity.AngleRadians;
            visual.IsVisible = true;
        }

        for (var i = count; i < _bolts.Count; i++)
        {
            _bolts[i].Visual.IsVisible = false;
        }
    }

    private (WorldObject2D Visual, Vector2f Size, bool Rock) AddBolt(Vector2f size, bool rock)
    {
        WorldObject2D visual;
        if (rock)
        {
            var vertices = new Vector2f[RockVertices.Length];
            VertexTransforms2D.Transform(RockVertices, vertices, Matrix3x2.CreateScale(size.ToVector2()));
            visual = new(ConvexPolygon2D.Create(vertices), new SolidColorShader(new Color4b(133, 139, 134)));
        }
        else
        {
            visual = ArrowVisual.Create(textures, size);
        }

        scene.Add(visual, DrawLayers.Shots);
        return (visual, size, rock);
    }

    public void Dispose()
    {
        foreach (var bolt in _bolts)
        {
            scene.Remove(bolt.Visual);
        }
    }
}
