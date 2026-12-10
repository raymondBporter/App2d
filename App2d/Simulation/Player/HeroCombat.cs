using App2d.Cast.Clips;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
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
/// holds the sword out. The arrow's origin comes from the same pose the player is drawn in. Sizes are scaled by the collider's
/// height over the character's drawn height; positions are offsets from the collider's centre, Y up.
/// </summary>
public sealed class HeroCombat
{
    public const string Overhead = "overhead";
    public const string SpearThrust = "spear-thrust";
    public const string ShieldBash = "shield-bash";
    public const string EnergyBlast = "energy-blast";
    public const string LeftPunch = "left-punch", RightPunch = "right-punch";
    private const string Attack = "attack", Shoot = "shoot", WallShot = "wall-shot", Fire = "fire";
    private readonly float _halfHeight;
    private Vector2f? _standingMuzzle, _wallMuzzle;
    private readonly Dictionary<string, Shape2D> _shapes = [with(StringComparer.Ordinal)];

    private readonly Dictionary<(string, WeaponId), MeleeAttackProfile> _profiles = [];
    private readonly Dictionary<WeaponId, (Shape2D Shape, Similarity2D RightPose, Similarity2D LeftPose)?> _guards = [];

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
            if (swing.Hits is not [var hit] || Character.Colliders[hit.Collider] is not { Joint: Skeleton2D.NoParent, Mount: Skeleton2D.NoParent } collider)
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
        var hit = swing.Hits[0];
        if (_profiles.TryGetValue((swing.Name, weapon), out var profile)) return profile;
        var item = WeaponCatalog.Get(weapon);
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
        else if (item.Style == SwingStyle.Shield && item.Part is { } shieldPart)
        {
            var pose = CharacterPose.Sample(Character.Skeleton, swing.Clip, (hit.Start + hit.Finish) * .5f);
            var effective = shieldPart.EffectiveColliders();
            if (effective.FirstOrDefault(c => c.Use == ColliderUse.Attack) is { Shape: not null } bash)
            {
                var placed = CharacterCollider.OnMount(bash.Name, ColliderUse.Attack, bash.Shape, PersonSkeleton.LeftGrip, bash.Offset)
                    .Place(pose.At(Vector2f.Zero, 1));
                centre = ToWorld(placed.Translation);
                shape = bash.Shape.Transform(placed.WithTranslation(Vector2f.Zero).WithScale(WorldUnitsPerModelUnit));
            }
            else
            {
                var bounds = shieldPart.Bounds();
                centre = ToWorld(pose.MountPoint(PersonSkeleton.LeftGrip, (bounds.Min + bounds.Max) * .5f));
                shape = AxisAlignedRectangle2D.FromSize(bounds.Size.X * WorldUnitsPerModelUnit, bounds.Size.Y * WorldUnitsPerModelUnit);
            }
        }
        var duration = swing.Clip.Duration / item.Speed;
        return _profiles[(swing.Name, weapon)] = new(duration, hit.Start / item.Speed, hit.Finish / item.Speed,
            duration, centre.X, centre.Y)
        { Shape = shape };
    }

    /// <summary>Resolves the world-scaled passive guard collider and left/right arm poses for a shield-bearing item from its part geometry.</summary>
    internal bool TryGetGuard(WeaponId weapon, out (Shape2D Shape, Similarity2D RightPose, Similarity2D LeftPose) guard)
    {
        if (!weapon.IsNone && _guards.TryGetValue(weapon, out var cached))
        {
            guard = cached ?? default;
            return cached.HasValue;
        }

        if (weapon.IsNone || WeaponCatalog.Get(weapon).Part is not { } part ||
            part.EffectiveColliders().FirstOrDefault(c => c.Use == ColliderUse.Guard) is not { Shape: not null } entry)
        {
            if (!weapon.IsNone) _guards[weapon] = null;
            guard = default;
            return false;
        }

        var idlePose = CharacterPose.Sample(Character.Skeleton, EnemyClips.ShieldDefenderIdle, 0);
        var mountCollider = CharacterCollider.OnMount(entry.Name, ColliderUse.Guard, entry.Shape, PersonSkeleton.LeftGrip, entry.Offset);
        var footOffset = new Vector2f(0, -_halfHeight);
        var rightPose = mountCollider.Place(idlePose.At(Vector2f.Zero, 1), WorldUnitsPerModelUnit).Translated(footOffset);
        var leftPose = mountCollider.Place(idlePose.At(Vector2f.Zero, -1), WorldUnitsPerModelUnit).Translated(footOffset);
        var resolved = (entry.Shape, rightPose, leftPose);
        _guards[weapon] = resolved;
        guard = resolved;
        return true;
    }

    /// <summary>
    /// The swing a press plays <paramref name="sinceEnd"/> seconds after <paramref name="last"/> ended (zero while it runs):
    /// its next while its recovery still holds the sword out, otherwise the first swing again.
    /// </summary>
    public string Chain(string? last, float sinceEnd)
    {
        if (last is null || Swing(last).Next is not { } next) return Attack;
        var recovery = Swing(last).Recovery;
        var window = recovery is null ? 0 : recovery.Marker(ClipMarkers.Sheathe) ?? recovery.Duration;
        return sinceEnd <= window ? next : Attack;
    }

    /// <summary>The projectile for a hero action, in world units.</summary>
    internal PlayerProjectiles.Shot Projectile(string action) => Character.Action(action)?.Projectile is { } shot
        ? new(shot.Size * WorldUnitsPerModelUnit, shot.Speed * WorldUnitsPerModelUnit, shot.Lifetime, shot.Strike.Damage, shot.Gravity * WorldUnitsPerModelUnit)
        : throw new InvalidDataException($"'{Character.Name}' has no '{action}' action with a projectile.");

    internal Vector2f BlastOrigin()
    {
        var action = Character.Action(EnergyBlast)!;
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.Cue(Fire)!.Seconds);
        return ToWorld(pose.MountPoint(PersonSkeleton.RightGrip, default));
    }

    /// <summary>Where a shot leaves the bow: the arrow rest at release, standing or gripping a wall.</summary>
    public Vector2f Muzzle(float facing, bool wallGrip)
    {
        ref var cached = ref (wallGrip ? ref _wallMuzzle : ref _standingMuzzle);
        var offset = cached ??= SampleMuzzle(wallGrip);
        return facing < 0 ? new(-offset.X, offset.Y) : offset;
    }

    private Vector2f SampleMuzzle(bool wallGrip)
    {
        var action = (wallGrip ? Character.Action(WallShot) : null) ?? Character.Action(Shoot) ?? throw new InvalidOperationException($"'{Character.Name}' has no shoot action.");
        var pose = CharacterPose.Sample(Character.Skeleton, action.Clip, action.Cue(Fire)!.Seconds);
        return ToWorld(Character.Muzzle(pose).Point);
    }

    private Vector2f ToWorld(Vector2f units) => units * WorldUnitsPerModelUnit - new Vector2f(0, _halfHeight);
}
