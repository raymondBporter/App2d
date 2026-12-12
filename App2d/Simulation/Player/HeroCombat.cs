using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>
/// The player's action timing and geometry, read from its <see cref="Character"/>. The sword swings are the "attack" action
/// and the actions its <see cref="CharacterAction.Next"/> chain reaches: each takes its length and its hit's times from its
/// clip, and hits with a box fixed to the player. A press chains to the next swing while one runs or its recovery clip still
/// holds the sword out. Where an arrow, a blast or a thrown thing leaves from comes from the same pose the player is drawn in. Sizes are scaled by the collider's
/// height over the character's drawn height; positions are offsets from the collider's centre, Y up.
/// </summary>
public sealed class HeroCombat
{
    public const string DownAttack = "down-attack";
    public const string Overhead = "overhead";
    public const string SpearThrust = "spear-thrust";
    public const string ShieldBash = "shield-bash";
    public const string EnergyBlast = "energy-blast";
    public const string Throw = "throw";
    public const string LeftPunch = "left-punch", RightPunch = "right-punch";
    public const string Shoot = "shoot", WallShot = "wall-shot";
    private const string Attack = "attack", Launch = "launch";
    private readonly float _halfHeight;
    private Vector2f? _standingBow, _wallBow;
    private readonly Dictionary<WeaponId, ThrowProfile> _throws = [];
    private readonly Dictionary<string, Shape2D> _shapes = [with(StringComparer.Ordinal)];

    private readonly Dictionary<(string, WeaponId), MeleeAttackProfile> _profiles = [];

    public HeroCombat(Combatant character, Vector2f colliderSize)
    {
        Character = character;
        WorldUnitsPerModelUnit = colliderSize.Y / character.Height;
        _halfHeight = colliderSize.Y / 2;
        CacheChain(Swing(null));
        foreach (var action in character.Actions.Where(action => action.Hits.Length > 0)) CacheChain(action);
    }

    private void CacheChain(CharacterAction swing)
    {
        while (!_shapes.ContainsKey(swing.Name))
        {
            if (swing.Hits is not [var hit] || Character.Colliders[hit.Collider] is not { Joint: JointId.None, Mount: MountId.None } collider)
            {
                throw new InvalidDataException($"'{Character.Name}' action '{swing.Name}' needs exactly one hit whose collider is fixed to the character.");
            }
            _shapes[swing.Name] = collider.Shape.Scale(WorldUnitsPerModelUnit);
            if (swing.Next is not { } next) break;
            swing = Swing(next);
        }
    }

    public Combatant Character { get; }
    public float WorldUnitsPerModelUnit { get; }
    internal Vector2f Feet(Vector2f centre) => (centre - new Vector2f(0, _halfHeight)) / WorldUnitsPerModelUnit;

    /// <summary>The swing with a name, or the first swing of the chain.</summary>
    public CharacterAction Swing(string? name) => Character.Action(name ?? Attack) ?? throw new InvalidDataException($"'{Character.Name}' has no '{name ?? Attack}' action.");

    public Shape2D Shape(string? swing = null) => _shapes[Swing(swing).Name];
    public int Damage(string? swing = null) => Swing(swing).Hits[0].Strike.Damage;
    /// <summary>The group a swing's contacts are counted once in.</summary>
    public string HitGroup(string? swing = null) => Swing(swing).Hits[0].Group;
    public ImpactKind Impact(string? swing = null) => Swing(swing).Hits[0].Strike.Sword ? ImpactKind.Sword : ImpactKind.Generic;

    /// <summary>A swing's timing and its box, centred where the character puts it. A press at any time during the swing is kept for its end, so mashing never drops one.</summary>
    internal MeleeAttackProfile Profile(string? name, WeaponId weapon = default)
    {
        if (weapon.IsNone && name is not (LeftPunch or RightPunch)) weapon = WeaponId.Sword;
        var swing = Swing(name);
        var key = (swing.Name, weapon);
        if (_profiles.TryGetValue(key, out var profile)) return profile;
        var item = WeaponCatalog.Get(weapon);
        if (swing.Name == DownAttack)
        {
            // The bounce uses a fixed world-space probe and must recheck airborne eligibility on every press.
            var down = new ActionTiming(swing, 1);
            var window = new ActionWindow(swing.Clip.Marker("strike")!.Value, swing.Clip.Marker("recover")!.Value).Validate(swing.Clip.Duration);
            return _profiles[key] = new(down, weapon, AttackKind.Downward, window, 0,
                AxisAlignedRectangle2D.FromSize(64, 48), new(0, -32), "", ImpactKind.Sword);
        }
        var hit = swing.Hits[0];
        var centre = ToWorld(Character.Colliders[hit.Collider].Offset);
        var shape = _shapes[swing.Name];
        var extraReach = item.Style switch
        {
            SwingStyle.Slash => item.Tip.X - PersonWardrobe.SwordTip.X,
            SwingStyle.Thrust => item.Tip.X - PersonWardrobe.SpearTip.X,
            SwingStyle.Overhead => item.Tip.X - PersonWardrobe.HammerTip.X,
            _ => 0f
        };
        if (extraReach != 0f)
        {
            var size = ShapeBounds2D.Calculate(shape).Size;
            var extra = extraReach * WorldUnitsPerModelUnit;
            shape = AxisAlignedRectangle2D.FromSize(size.X + extra, size.Y);
            centre += new Vector2f(extra * .5f, 0);
        }
        else if (item.Shield?.Bash is { } bash)
        {
            // The live hand supplies position, facing and world scale before contacts are resolved.
            shape = bash.Shape;
            centre = Vector2f.Zero;
        }
        var timing = new ActionTiming(swing, item.Speed);
        var kind = item.Style == SwingStyle.Punch ? AttackKind.Punch : AttackKind.Melee;
        return _profiles[key] = new(timing, weapon, kind, hit.Window.Validate(swing.Clip.Duration), timing.Duration,
            shape, centre, hit.Group, Impact(swing.Name));
    }

    /// <summary>
    /// The swing a press plays <paramref name="sinceEnd"/> seconds after <paramref name="last"/> ended (zero while it runs):
    /// its next while its recovery still holds the sword out, otherwise the first swing again.
    /// </summary>
    public string Chain(string? last, float sinceEnd)
    {
        return last is null ? Attack : Swing(last).FollowUp(sinceEnd) ?? Attack;
    }

    /// <summary>What the energy blast launches.</summary>
    internal Projectile BlastProjectile => Swing(EnergyBlast).Projectile ?? throw new InvalidDataException($"'{Character.Name}' action '{EnergyBlast}' launches nothing.");

    /// <summary>Where the energy blast leaves the hand.</summary>
    internal Vector2f BlastLaunchPoint() => LaunchPointOf(EnergyBlast, PersonSkeleton.RightGrip, default);

    /// <summary>
    /// A throw with a weapon: the throw's clip and launch cue at the weapon's speed, and the point of the weapon that is in
    /// the hand at that cue. It is worked out once for each weapon.
    /// </summary>
    internal ThrowProfile ThrowProfile(WeaponId weapon)
    {
        if (_throws.TryGetValue(weapon, out var profile)) return profile;
        var action = Swing(Throw);
        var item = WeaponCatalog.Get(weapon);
        var held = item.Part is { } part ? part.LaunchPoint ?? part.Bounds().Center : default;
        var timing = new ActionTiming(action, item.Speed);
        return _throws[weapon] = new(timing, weapon, action.RequireCue(Launch), LaunchPointOf(Throw, PersonSkeleton.RightGrip, held));
    }

    /// <summary>A point on what a hand holds, at the moment an action launches.</summary>
    private Vector2f LaunchPointOf(string name, MountId mount, Vector2f point)
    {
        var action = Swing(name);
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.RequireCue(Launch).Seconds);
        return ToWorld(pose.MountPoint(mount, point));
    }

    /// <summary>Where an arrow leaves the bow: the arrow rest at release, standing or gripping a wall.</summary>
    public Vector2f BowLaunchPoint(float facing, bool wallGrip)
    {
        ref var cached = ref (wallGrip ? ref _wallBow : ref _standingBow);
        var offset = cached ??= SampleBowLaunchPoint(wallGrip);
        return facing < 0 ? Similarity2D.FlipX.TransformPoint(offset) : offset;
    }

    private Vector2f SampleBowLaunchPoint(bool wallGrip)
    {
        var action = (wallGrip ? Character.Action(WallShot) : null) ?? Character.Action(Shoot) ?? throw new InvalidOperationException($"'{Character.Name}' has no shoot action.");
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.RequireCue(Launch).Seconds);
        return ToWorld(Character.LaunchPoint(pose).Point);
    }

    private Vector2f ToWorld(Vector2f units) => units * WorldUnitsPerModelUnit - new Vector2f(0, _halfHeight);
}
