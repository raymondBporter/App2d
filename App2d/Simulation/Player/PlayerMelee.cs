using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Physics;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>Chooses a hand action and applies its gameplay effects. AttackPlayback owns the timeline.</summary>
internal sealed class PlayerMelee
{
    private readonly AttackPlayback _attack = new();
    private readonly MeleeHitbox _hitbox;
    private readonly HeroCombat _hero;
    private readonly Action<float> _attackStarted, _downAttackStarted;
    private readonly Action<ThrowProfile, float> _thrown;
    private readonly Action<WeaponEvent> _publish;
    private readonly Func<Rect2f, bool> _overlapsSpikes;
    private readonly RigidBody2D _owner;
    private bool _hasBounced, _bouncePending;

    public PlayerMelee(CollisionSystem2D collision, RigidBody2D owner, Faction faction,
        Action<float> attackStarted, Action<WeaponEvent> publish, Action<float> downAttackStarted,
        Func<Rect2f, bool> overlapsSpikes, HeroCombat hero, Action<ThrowProfile, float> thrown)
    {
        _hitbox = new(collision, owner, faction, OnHit);
        _owner = owner;
        _hero = hero;
        _attackStarted = attackStarted;
        _downAttackStarted = downAttackStarted;
        _publish = publish;
        _overlapsSpikes = overlapsSpikes;
        _thrown = thrown;
    }

    public bool IsAttackActive => _attack.IsInProgress;
    public AttackState CaptureActionState() => _attack.CaptureActionState();
    public Collider2D? ActiveHitbox => _hitbox.Active;
    public WeaponId ContactWeapon => _attack.Hit?.Profile.Weapon ?? WeaponId.None;
    public bool PastDamageWindow => _attack.PastDamageWindow;

    public void AppendActiveHitboxes(List<Collider2D> hitboxes)
    {
        if (ActiveHitbox is { } hit) hitboxes.Add(hit);
    }

    public void AppendSwordHitboxes(List<Collider2D> hitboxes)
    {
        if (_attack.Hit?.Profile.Impact == ImpactKind.Sword) AppendActiveHitboxes(hitboxes);
    }

    public float Use(WeaponId weapon, WeaponHand hand, float facing, bool downward)
    {
        var style = WeaponCatalog.Get(weapon).Style;
        var down = downward && style == SwingStyle.Slash;
        var last = _attack.Profile;
        // A downward press must recheck airborne eligibility. Throws only buffer another throw.
        if (IsAttackActive && (down || last?.Kind == AttackKind.Downward ||
            (style == SwingStyle.Throw) != (last?.Kind == AttackKind.Throw))) return facing;

        var action = style switch
        {
            SwingStyle.Slash when down => HeroCombat.DownAttack,
            SwingStyle.Slash => _hero.Chain(last?.Weapon == weapon ? last.Timing.Action.Name : null, _attack.SinceEnd),
            SwingStyle.Thrust => HeroCombat.SpearThrust,
            SwingStyle.Overhead => HeroCombat.Overhead,
            SwingStyle.Shield => HeroCombat.ShieldBash,
            SwingStyle.Punch => hand == WeaponHand.Left ? HeroCombat.LeftPunch : HeroCombat.RightPunch,
            SwingStyle.Throw => HeroCombat.Throw,
            _ => throw new ArgumentOutOfRangeException(nameof(weapon))
        };
        AttackProfile profile = style == SwingStyle.Throw ? _hero.ThrowProfile(weapon) : _hero.Profile(action, weapon, hand);
        if (_attack.TryStart(profile, MathF.Sign(facing))) Started(profile);
        return facing;
    }

    private void Started(AttackProfile profile)
    {
        if (profile.Kind == AttackKind.Downward)
        {
            _hasBounced = _bouncePending = false;
            _downAttackStarted(profile.Timing.Duration);
        }
        else _attackStarted(profile.Timing.Duration);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        var started = _attack.Update(deltaSeconds);
        if (_attack.Released is { } toss) _thrown(toss, facing);
        if (started) Started(_attack.Profile!);
    }

    public void SyncHitbox(CharacterPose pose)
    {
        if (_attack.Hit is not { } contact)
        {
            _hitbox.Disable();
            return;
        }
        _hitbox.Sync(contact, pose, _hero.WorldUnitsPerModelUnit);
        if (!_hasBounced && contact.Profile.Kind == AttackKind.Downward &&
            ActiveHitbox is { } hit && _overlapsSpikes(hit.WorldBounds))
        {
            _publish(new SwordImpact(_owner.Position));
            OnHit();
        }
    }

    private void OnHit()
    {
        if (_hasBounced || _attack.Hit?.Profile.Kind != AttackKind.Downward) return;
        _hasBounced = _bouncePending = true;
    }

    public bool ConsumeBounce()
    {
        var pending = _bouncePending;
        _bouncePending = false;
        return pending;
    }

    public void Reset()
    {
        _attack.Cancel();
        _hitbox.Disable();
        _hasBounced = _bouncePending = false;
    }
}
