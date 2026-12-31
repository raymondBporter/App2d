using App2d.Core.Animation;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>
/// The player's character and its clips by name: one for each role below, and the clip and recovery clip of each of its
/// actions under the clip's own name. A missing clip is an error naming it.
/// </summary>
public sealed class HeroMoves
{
    public const string Idle = CharacterAnimator.Idle, Walk = CharacterAnimator.Walk, Run = CharacterAnimator.Run, Jump = "jump", Fall = "fall", Land = "land", Dash = "dash";
    public const string ClimbOn = "climb-on", Climb = "climb", ClimbOff = "climb-off", WallGrip = "wall-grip";
    public const string BalanceForward = "balance-forward", BalanceBackward = "balance-backward";
    public const string Hit = CharacterAnimator.Hit, Death = CharacterAnimator.Death, Celebrate = "celebrate", Sheathe = "sheathe", DownAttack = HeroCombat.DownAttack;
    public const string BowShot = "bow-shot", BowWallShot = "bow-wall-shot", BowDraw = "bow-draw", HealGather = "heal-gather";
    public const string CrossbowShot = "crossbow-shot", CrossbowWallShot = "crossbow-wall-shot", CrossbowDraw = "crossbow-draw";
    /// <summary>Seated on a mount: the base every other motion plays over from the waist up.</summary>
    public const string Ride = "ride";

    /// <summary>Every role the player's character must have a clip for.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Idle, Walk, Run, Jump, Fall, Land, Dash, ClimbOn, Climb, ClimbOff, WallGrip, BalanceForward, BalanceBackward, Hit, Death, Celebrate, Sheathe,
        DownAttack, BowShot, BowWallShot, BowDraw, CrossbowShot, CrossbowWallShot, CrossbowDraw, HealGather, Ride,
    ];

    private readonly Dictionary<string, SkeletonClip2D> _clips = [with(StringComparer.Ordinal)];
    private readonly Dictionary<SkeletonClip2D, string> _roles = [];
    private readonly LeftWeaponPoses _leftHanded;

    public HeroMoves(Combatant hero)
    {
        Hero = hero;
        _leftHanded = new(hero.Skeleton);
        var missing = All.Where(role => hero.Clip(role) is null).ToList();
        if (missing.Count > 0) throw new InvalidDataException($"'{hero.Name}' cannot be the player; it has no clip for: {string.Join(", ", missing)}.");
        foreach (var role in All)
        {
            var clip = hero.Clip(role)!;
            _clips[role] = clip;
            _roles.TryAdd(clip, role);
        }
        foreach (var action in hero.Actions)
        {
            _clips[action.Clip.Name] = action.Clip;
            if (action.Recovery is { } recovery) _clips[recovery.Name] = recovery;
        }
    }

    public Combatant Hero { get; }
    public Skeleton2D Skeleton => Hero.Skeleton;
    /// <summary>Actions and recoveries can double as roles. Use the role key when one exists.</summary>
    internal string KeyFor(SkeletonClip2D clip) => _roles.GetValueOrDefault(clip, clip.Name);

    public CharacterAction Action(string? name) => Hero.Action(name ?? CharacterAnimator.Attack)
        ?? throw new InvalidOperationException($"'{Hero.Name}' has no '{name ?? CharacterAnimator.Attack}' action.");
    public SkeletonClip2D this[string name] => _clips[name];

    internal CharacterFrame EquipHand(CharacterFrame frame, WeaponId leftWeapon)
    {
        if (frame.Gear.IsNone) return frame;
        var weapon = WeaponCatalog.Rules(frame.Gear);
        // Shield bashes are authored on the left grip; all other weapon clips are authored on the right hand.
        var authoredLeft = weapon.Melee?.AuthoredHand == WeaponHand.Left;
        var swapArms = authoredLeft ? frame.Gear != leftWeapon : frame.Gear == leftWeapon;
        if (!swapArms) return frame;
        if (weapon.Rig.Presence == WeaponPresence.Sheathed && frame.PropClip.Marker(WeaponMarkers.Draw) is null
            && frame.PropClip.Marker(WeaponMarkers.Sheathe) is null)
        {
            return frame;
        }

        var clip = _leftHanded.Get(frame.PropClip);
        return frame.Overlay is { } overlay ? frame with { Overlay = overlay with { Clip = clip } } : frame with { Clip = clip };
    }
}
