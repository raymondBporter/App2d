using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Simulation.Level;

/// <summary>Checkpoint entry and activation state for the current campaign player.</summary>
public sealed class SavePoint
{
    private bool _playerWasInside;
    public SavePoint(LevelThing spec, float respawnGroundOffset)
    {
        Ensure.ThrowIfNull(spec);
        Ensure.Positive(respawnGroundOffset);
        Ensure.ThrowIf(spec.Kind != ThingKind.SavePoint, "A checkpoint requires a save-point thing.");
        Spec = spec;
        BasePosition = spec.Position - new Vector2f(0f, respawnGroundOffset);
    }
    public LevelThing Spec { get; }
    public bool IsActive { get; private set; }
    /// <summary>Where it stands on the ground.</summary>
    public Vector2f BasePosition { get; }
    public bool Update(float deltaSeconds, Rect2f playerBounds)
    {
        Ensure.NonNegative(deltaSeconds);
        var isInside = TriggerBounds.Intersects(playerBounds);
        var entered = isInside && !_playerWasInside;
        _playerWasInside = isInside;
        return entered;
    }
    public void SetActive(bool active) => IsActive = active;
    private Rect2f TriggerBounds =>
        Rect2f.Builder.Create(BasePosition + new Vector2f(-64f, -8f), BasePosition + new Vector2f(64f, 132f));
}
