using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>
/// Selects the hero's attachment state from gameplay and short-lived reactions.
/// </summary>
public sealed class HeroAttachmentReactions
{
    private DamageExpression _damage;
    private float _landing, _celebrate, _fall;
    public string State { get; private set; } = PersonFace.Default;
    public void Hit() => _damage.Wince(PersonFace.WinceSeconds);
    public void Land() => _landing = .3f;
    public void Celebrate() => _celebrate = 1.8f;
    public void Reset()
    {
        _damage = default;
        _landing = _celebrate = _fall = 0;
        State = PersonFace.Default;
    }
    /// <summary>A clip can key a face, including the empty string to hide it. Unkeyed clips use gameplay cues.</summary>
    public void Update(PlayerState state, float dt, string? authored = null, bool falling = false)
    {
        _damage.Tick(dt);
        _landing = MathF.Max(0, _landing - dt);
        _celebrate = MathF.Max(0, _celebrate - dt);
        _fall = state.IsAlive && !state.IsGrounded && !state.IsWallGripping && !state.IsClimbingLadder && state.LinearVelocity.Y < 0 ? _fall + dt : 0;
        if (authored is not null && (!falling || _fall <= .25f || authored.Length == 0))
        {
            State = authored;
            return;
        }
        State = _damage.State(state.IsAlive) ?? GameplayExpression(state);
    }

    private string GameplayExpression(PlayerState state) =>
        _celebrate > 0 ? "delighted"
        : state.IsDrawingBow ? "determined"
        : state.Action.IsActive || state.IsDashing ? "focused"
        : state.IsWallGripping ? "strained"
        : _fall > .65f ? "panic" : _fall > .25f ? "surprised"
        : _landing > 0 ? "strained"
        : state.HitPoints <= state.MaximumHitPoints * .3f ? "worried"
        : state.IsClimbingLadder || MathF.Abs(state.LinearVelocity.X) > 5 ? "focused"
        : PersonFace.Default;
}
