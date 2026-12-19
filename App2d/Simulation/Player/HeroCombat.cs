using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Simulation.Player;

/// <summary>
/// Resolves character actions for the player's equipment. Melee colliders stay in model units until
/// the animator has sampled the pose. Projectile launch offsets are relative to the player's centre.
/// </summary>
public sealed class HeroCombat
{
    public const string DownAttack = "down-attack";
    public const string Overhead = "overhead";
    public const string SpearThrust = "spear-thrust";
    public const string ShieldBash = "shield-bash";
    public const string EnergyBlast = "energy-blast";
    public const string Throw = "throw";
    public const string LeftPunch = "left-punch";
    public const string RightPunch = "right-punch";
    public const string Shoot = "shoot";
    public const string WallShot = "wall-shot";
    private const string Attack = "attack";
    public const string Launch = "launch";
    private readonly float _halfHeight;
    private readonly Dictionary<(WeaponId, bool), Vector2f> _rangedLaunchPoints = [];
    private readonly Dictionary<(WeaponId, string), ThrowProfile> _throws = [];
    private readonly Dictionary<(string, WeaponId, WeaponHand), MeleeAttackProfile> _profiles = [];

    public HeroCombat(Combatant character, Vector2f colliderSize)
    {
        Character = character;
        WorldUnitsPerModelUnit = colliderSize.Y / character.Height;
        _halfHeight = colliderSize.Y / 2;
        Swing(null);
    }

    public Combatant Character { get; }
    public float WorldUnitsPerModelUnit { get; }
    internal Vector2f Feet(Vector2f centre) => (centre - new Vector2f(0, _halfHeight)) / WorldUnitsPerModelUnit;
    /// <summary>How far above its feet the character's hips rest, in world units.</summary>
    internal float HipHeight => Character.Skeleton.Joints[(int)PersonSkeleton.Hips].Rest.Translation.Y * WorldUnitsPerModelUnit;
    /// <summary>Where a rider's feet would be, in model units, for hips resting at <paramref name="seat"/>: the pose is sampled from there.</summary>
    internal Vector2f FeetUnder(Vector2f seat) => (seat - new Vector2f(0, HipHeight)) / WorldUnitsPerModelUnit;

    /// <summary>The swing with a name, or the first swing of the chain.</summary>
    public CharacterAction Swing(string? name) => Character.Action(name ?? Attack) ?? throw new InvalidDataException($"'{Character.Name}' has no '{name ?? Attack}' action.");

    /// <summary>Bind the action and its hit windows to this hand's equipment once per loadout choice.</summary>
    internal MeleeAttackProfile Profile(string? name, WeaponId weapon = default, WeaponHand hand = WeaponHand.Left)
    {
        if (weapon.IsNone && name is not (LeftPunch or RightPunch)) weapon = WeaponId.Sword;
        var swing = Swing(name);
        var key = (swing.Name, weapon, hand);
        if (_profiles.TryGetValue(key, out var profile)) return profile;
        var item = WeaponCatalog.Get(weapon);
        if (swing.Name == DownAttack)
        {
            // The bounce uses a fixed world-space probe and must recheck airborne eligibility on every press.
            var window = new ActionWindow(swing.Clip.Marker("strike")!.Value, swing.Clip.Marker("recover")!.Value).Validate(swing.Clip.Duration);
            var cuts = item.Melee?.Cuts ?? true;
            var down = swing with { Hits = [new("", window.Start, window.Finish, DownAttack, new(item.Damage, Sword: cuts))] };
            var probe = CharacterCollider.OnBody(DownAttack, CollisionMask.Attack,
                AxisAlignedRectangle2D.FromSize(64 / WorldUnitsPerModelUnit, 48 / WorldUnitsPerModelUnit),
                new(0, (_halfHeight - 32) / WorldUnitsPerModelUnit));
            var bounce = new ResolvedAction(new(down, 1), [probe]);
            return _profiles[key] = new(bounce, weapon, AttackKind.Downward, 0);
        }

        var grip = item.HandMount(hand);
        var resolved = item.ResolveMelee(Character, swing, grip);
        var kind = item.Melee?.Style == MeleeStyle.Unarmed ? AttackKind.Punch : AttackKind.Melee;
        return _profiles[key] = new(resolved, weapon, kind, resolved.Timing.Duration);
    }

    /// <summary>
    /// The swing a press plays <paramref name="sinceEnd"/> seconds after <paramref name="last"/> ended (zero while it runs):
    /// its next while its recovery still holds the weapon out, otherwise <paramref name="root"/> again.
    /// </summary>
    public string Chain(string? last, float sinceEnd, string root = Attack)
    {
        return last is null ? root : Swing(last).FollowUp(sinceEnd) ?? root;
    }

    /// <summary>What the energy blast launches.</summary>
    internal Projectile BlastProjectile => Swing(EnergyBlast).Projectile ?? throw new InvalidDataException($"'{Character.Name}' action '{EnergyBlast}' launches nothing.");

    /// <summary>Where the energy blast leaves the hand.</summary>
    internal Vector2f BlastLaunchPoint() => LaunchPointOf(EnergyBlast, PersonSkeleton.RightGrip, default);

    /// <summary>
    /// A throw with a weapon: the throw's clip and launch cue at the weapon's speed, and the point of the weapon that is in
    /// the hand at that cue. It is worked out once for each weapon.
    /// </summary>
    internal ThrowProfile ThrowProfile(WeaponId weapon, string actionName = Throw)
    {
        var key = (weapon, actionName);
        if (_throws.TryGetValue(key, out var profile)) return profile;
        var action = Swing(actionName);
        var item = WeaponCatalog.Get(weapon);
        var held = item.Part is { } part ? part.LaunchPoint ?? part.Bounds().Center : default;
        var resolved = Character.Resolve(action, item.Speed);
        return _throws[key] = new(resolved, weapon, action.RequireCue(Launch), LaunchPointOf(actionName, item.Rig.RightHand, held));
    }

    /// <summary>A point on what a hand holds, at the moment an action launches.</summary>
    private Vector2f LaunchPointOf(string name, MountId mount, Vector2f point)
    {
        var action = Swing(name);
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.RequireCue(Launch).Seconds);
        return ToWorld(pose.MountPoint(mount, point));
    }

    /// <summary>Where an arrow leaves the bow: the arrow rest at release, standing or gripping a wall.</summary>
    public Vector2f BowLaunchPoint(float facing, bool wallGrip) => RangedLaunchPoint(WeaponId.Bow, facing, wallGrip);

    /// <summary>Where a projectile leaves a drawn ranged weapon (bow, crossbow, etc.) at release, standing or gripping a wall.</summary>
    public Vector2f RangedLaunchPoint(WeaponId weapon, float facing, bool wallGrip)
    {
        var key = (weapon, wallGrip);
        if (!_rangedLaunchPoints.TryGetValue(key, out var offset))
        {
            _rangedLaunchPoints[key] = offset = SampleRangedLaunchPoint(weapon, wallGrip);
        }
        return facing < 0 ? Similarity2D.FlipX.TransformPoint(offset) : offset;
    }

    private Vector2f SampleRangedLaunchPoint(WeaponId weapon, bool wallGrip)
    {
        var item = WeaponCatalog.Get(weapon);
        var ranged = item.Ranged;
        var shootName = ranged?.ShootAction ?? Shoot;
        var wallName = ranged?.WallShootAction ?? WallShot;
        var action = (wallGrip ? Character.Action(wallName) : null) ?? Character.Action(shootName)
            ?? throw new InvalidOperationException($"'{Character.Name}' has no '{shootName}' shoot action.");
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.RequireCue(Launch).Seconds);
        if (weapon == WeaponId.Bow && Character.Worn.Any(w => w.LaunchPoint is not null))
        {
            return ToWorld(Character.LaunchPoint(pose).Point);
        }
        return ToWorld(pose.Place(pose.MountPoint(item.Rig.RightHand, item.LaunchOffset)));
    }

    private Vector2f ToWorld(Vector2f units) => units * WorldUnitsPerModelUnit - new Vector2f(0, _halfHeight);
}
