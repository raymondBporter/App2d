using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Numerics;

namespace App2d.Core.Rendering.Characters;

/// <summary>
/// A character as it is drawn: a pose and the attachments painted on it. Whoever plays the character hands over the same pose its
/// colliders were placed from, so what is drawn is what was hit. <see cref="Pose"/>'s transform places and orients the character,
/// and <see cref="Scale"/> turns character units into world units.
/// </summary>
public sealed class CharacterVisual2D : IRenderable2D
{
    public CharacterPose? Pose { get; set; }
    /// <summary>The attachments painted on the pose. Whoever plays the character clears and refills this list each frame.</summary>
    public List<Attachment> Drawn { get; } = [];
    /// <summary>Live effects applied in order to the complete posed mesh.</summary>
    public ImmutableArray<MeshVertexEffect2D> VertexEffects { get; set; } = [];
    /// <summary>Optional dynamic underlay drawn in the character's own space behind its attachments.</summary>
    public ILayeredUnderlay2D? Underlay { get; set; }
    /// <summary>World units per character unit.</summary>
    public float Scale
    {
        get;
        set => field = Ensure.Positive(value);
    } = 1f;
    public bool IsVisible { get; set; } = true;
    /// <summary>Nominal extent around the feet, in character units. Equipped artwork can reach beyond it.</summary>
    public Rect2f Extent { get; set; } = Rect2f.Create(new(-6, -4), new(6, 8));

    /// <summary>Places the character's own space into world units: its pose transform scaled by <see cref="Scale"/>.</summary>
    public Similarity2D LocalToWorld => Pose is { } pose
        ? (Scale == 1f ? pose.Transform : pose.Transform.ScaledBy(Scale))
        : Similarity2D.FromScale(Scale);

    /// <summary>The part of the world <see cref="Extent"/> covers.</summary>
    public Rect2f WorldBounds => Extent.TransformedBy(LocalToWorld.ToMatrix());

    internal bool MayDrawIn(Rect2f visibleBounds)
    {
        if (Pose is not { } pose) return false;
        if (!VertexEffects.IsDefaultOrEmpty || Underlay is { IsVisible: true }) return true;

        // Most actors in view need no part checks. For the rest, bring the view into the pose's
        // coordinates once. A weapon or a grafted limb can reach in even when the feet are far out.
        var transform = LocalToWorld;
        if (visibleBounds.Contains(transform.Translation)) return true;
        if (!Matrix3x2.Invert(transform.ToMatrix(), out var inverse)) return true;
        var view = visibleBounds.TransformedBy(inverse);
        var posed = pose.Posed;
        foreach (var piece in Drawn)
        {
            if (!pose.Shows(piece)) continue;
            if (piece.HasVertexEffects) return true;
            if (piece.Posed is { } art)
            {
                if (view.Intersects(art.DrawBounds(posed, piece))) return true;
            }
            else if (!piece.Visual.IsEmpty && piece.Visual.MayDrawIn(piece.Place(posed.MountFrame(piece.Mount)), view))
            {
                return true;
            }
        }
        return false;
    }

    public void Draw(Renderer2D renderer) => Ensure.RequireNotNull(renderer).Draw(this);
}
