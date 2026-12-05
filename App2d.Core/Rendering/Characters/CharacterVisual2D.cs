using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;
using App2d.Rendering;

namespace App2d.Core.Rendering.Characters;

/// <summary>
/// A character as it is drawn: a pose and the pieces to paint on it. Whoever plays the character hands over the same pose its
/// colliders were placed from, so what is drawn is what was hit. <see cref="Position"/> places the feet and the pose's
/// facing mirrors it.
/// <para>
/// Its pieces are layered against each other by depth, each on the layer its attachment gives it, in a depth layer of the
/// character's own: nothing else in the scene is ever drawn between two pieces of one character.
/// </para>
/// </summary>
public sealed class CharacterVisual2D : IRenderable2D
{
    public CharacterPose? Pose { get; set; }
    /// <summary>The pieces painted on the pose. Whoever plays the character clears and refills this list each frame.</summary>
    public List<Attachment> Drawn { get; } = [];
    /// <summary>A live blade trail in the character's own space, drawn behind it.</summary>
    public BladeSwoosh? Swoosh { get; set; }
    /// <summary>Where the feet are, in world units.</summary>
    public Vector2f Position { get; set; }
    /// <summary>World units per character unit.</summary>
    public float Scale
    {
        get;
        set => field = Ensure.Positive(value);
    } = 1f;
    public bool IsVisible { get; set; } = true;
    /// <summary>The space round the feet the character is taken to fill, in its own units; it is not drawn while none of that is in view.</summary>
    public Rect2f Extent { get; set; } = Rect2f.Builder.Create(new(-6, -4), new(6, 8));

    /// <summary>The part of the world <see cref="Extent"/> covers.</summary>
    public Rect2f WorldBounds => Rect2f.Builder.Create(Position + Extent.Min * Scale, Position + Extent.Max * Scale);

    public void Draw(Renderer2D renderer) => Ensure.RequireNotNull(renderer).Draw(this);
}
