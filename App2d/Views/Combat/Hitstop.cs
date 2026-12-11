using App2d.Core;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Views.Hero;

namespace App2d.Views.Combat;

/// <summary>Code-only tuning for confirmed sword contact. All durations are seconds; simulation always stays live.</summary>
public static class Hitstop
{
    public const float HoldSeconds = .070f;
    public const float ReleaseSeconds = .025f;
    public const float RecoveryPeak = 2.5f;
    public static readonly ReactionTimeCurve Curve = new(0, ReleaseSeconds, RecoveryPeak, HoldSeconds);
}

/// <summary>Delays only the attack pose; new actions and reactions can interrupt it immediately.</summary>
public sealed class HeroHitstop(ReactionTimeCurve curve)
{
    private double _contactTime = double.NegativeInfinity;
    private string? _swing;

    public void Present(CombatDamage damage, EntityId2D playerId, double time)
    {
        if (damage.Contact is not { Kind: ImpactKind.Sword } contact || contact.AttackerId != playerId)
        {
            return;
        }

        _contactTime = time;
        _swing = null;
    }

    public void Reset()
    {
        _contactTime = double.NegativeInfinity;
        _swing = null;
    }

    public HeroFrame Sample(HeroFrameHistory history, double time, HeroFrame live)
    {
        var elapsed = time - _contactTime;
        if (elapsed < 0 || elapsed >= curve.Duration)
        {
            return live;
        }

        var locomotion = live.Key is HeroMoves.Walk or HeroMoves.Run or HeroMoves.Jump or HeroMoves.Fall;
        var swing = live.PropClip.Marker(ClipMarkers.Draw) is not null;
        var recovery = live.PropClip.Marker(ClipMarkers.Sheathe) is not null;
        if (WeaponCatalog.Get(live.Gear).Style != SwingStyle.Slash || (!locomotion && !swing && !recovery) || (swing && _swing is not null && _swing != live.PropClip.Name))
        {
            Reset();
            return live;
        }
        _swing ??= live.PropClip.Name;
        var delayed = history.Sample(_contactTime + curve.Sample(elapsed));
        return locomotion
            ? live with
            {
                Overlay = new(delayed.PropClip, delayed.PropSeconds, PersonSkeleton.UpperBody)
            }
            : delayed;
    }
}

/// <summary>Samples the contacted enemy's reaction at a delayed time, retaining its live root transform.</summary>
public sealed class EnemyHitstop(ReactionTimeCurve curve)
{
    private readonly Dictionary<EntityId2D, Reaction> _reactions = [];

    public void Present(CombatDamage damage)
    {
        if (damage.Contact is not { Kind: ImpactKind.Sword } contact)
        {
            return;
        }

        _reactions[damage.TargetId] = new(damage.WasKilled ? CharacterAnimator.Death : CharacterAnimator.Hit, contact.Direction.X);
    }

    public void Reset() => _reactions.Clear();

    /// <summary>
    /// The pose to draw an enemy in: its own, or its hit reaction held back while the contact it just took is felt. The held
    /// back pose is one the reaction keeps and samples into again each frame.
    /// </summary>
    public CharacterPose Sample(Enemy enemy)
    {
        var live = enemy.Pose;
        if (!_reactions.TryGetValue(enemy.Id, out var reaction))
        {
            return live;
        }

        var seconds = (float)enemy.ActionSeconds;
        if (enemy.ActionName != reaction.Role || !enemy.IsEnabled || seconds >= curve.Duration || enemy.Character.Clip(reaction.Role) is not { } clip)
        {
            _reactions.Remove(enemy.Id);
            return live;
        }

        reaction.Reverse ??= live.Transform.InverseTransformDirection(new(reaction.Direction, 0)).X > 0;
        var delayed = reaction.Pose ??= CharacterPose.Rest(enemy.Character.Skeleton);
        reaction.Planted.Sample(delayed, clip, curve.Sample(seconds), false, live.Transform, reversed: reaction.Reverse.Value);
        return delayed.CopyAttachmentsFrom(live)
            .SetAttachmentState(PersonFace.Slot, reaction.Role == CharacterAnimator.Death ? "knocked-out" : "hurt");
    }

    private sealed class Reaction(string role, float direction)
    {
        public string Role { get; } = role;
        public float Direction { get; } = direction;
        public bool? Reverse { get; set; }
        public PlantedLimbs Planted { get; } = new();
        public CharacterPose? Pose { get; set; }
    }
}
