using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Core.Kinematics;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>
/// The player's character and its clips by name: one for each role below, and the clip and recovery clip of each of its
/// actions under the clip's own name. A missing clip is an error naming it.
/// </summary>
public sealed class HeroMoves
{
    public const string Idle = "idle", Walk = "walk", Run = "run", Jump = "jump", Fall = "fall", Land = "land", Dash = "dash";
    public const string ClimbOn = "climb-on", Climb = "climb", ClimbOff = "climb-off", WallGrip = "wall-grip";
    public const string BalanceForward = "balance-forward", BalanceBackward = "balance-backward";
    public const string Hit = "hit", Death = "death", Celebrate = "celebrate", Sheathe = "sheathe", DownAttack = "down-attack";
    public const string BowShot = "bow-shot", BowWallShot = "bow-wall-shot", BowDraw = "bow-draw", HealGather = "heal-gather";

    /// <summary>Every role the player's character must have a clip for.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Idle, Walk, Run, Jump, Fall, Land, Dash, ClimbOn, Climb, ClimbOff, WallGrip, BalanceForward, BalanceBackward, Hit, Death, Celebrate, Sheathe,
        DownAttack, BowShot, BowWallShot, BowDraw, HealGather,
    ];

    private readonly Dictionary<string, SkeletonClip2D> _clips = [with(StringComparer.Ordinal)];
    private readonly LeftWeaponPoses _leftHanded;

    public HeroMoves(Combatant hero)
    {
        Hero = hero;
        _leftHanded = new(hero.Skeleton);
        var missing = All.Where(role => hero.Clip(role) is null).ToList();
        if (missing.Count > 0) throw new InvalidDataException($"'{hero.Name}' cannot be the player; it has no clip for: {string.Join(", ", missing)}.");
        foreach (var role in All) _clips[role] = hero.Clip(role)!;
        foreach (var action in hero.Actions)
        {
            _clips[action.Clip.Name] = action.Clip;
            if (action.Recovery is { } recovery) _clips[recovery.Name] = recovery;
        }
    }

    public Combatant Hero { get; }
    public Skeleton2D Skeleton => Hero.Skeleton;
    /// <summary>The action a sword swing plays: the one named, or the first of the chain.</summary>
    public CharacterAction Swing(string? action) => Hero.Action(action ?? "attack")!;
    public SkeletonClip2D this[string name] => _clips[name];

    internal HeroFrame EquipHand(HeroFrame frame, WeaponId leftWeapon)
    {
        if (frame.Gear.IsNone) return frame;
        var style = WeaponCatalog.Get(frame.Gear).Style;
        // Shield bashes are authored on the left grip; all other weapon clips are authored on the right hand.
        var swapArms = style == SwingStyle.Shield ? frame.Gear != leftWeapon : frame.Gear == leftWeapon;
        if (!swapArms) return frame;
        if (style == SwingStyle.Slash && frame.PropClip.Marker(ClipMarkers.Draw) is null
            && frame.PropClip.Marker(ClipMarkers.Sheathe) is null)
        {
            return frame;
        }

        var clip = _leftHanded.Get(frame.PropClip);
        return frame.Overlay is { } overlay ? frame with { Overlay = overlay with { Clip = clip } } : frame with { Clip = clip };
    }
}

/// <summary>
/// What to draw this frame: a base clip at a time, an optional upper-body overlay and the gear worn. <see cref="Planted"/> is
/// false when the gait could not keep pace with the body (see <see cref="HeroDirector.MaxCadence"/>); contacts
/// should then follow the clip rather than hold world anchors that would stretch the legs.
/// </summary>
public readonly record struct HeroFrame(string Key, SkeletonClip2D Clip, double Seconds, bool Repeat, PoseOverlay? Overlay, WeaponId Gear, bool Planted = true)
{
    /// <summary>The clip that decides where the sword is and how the character is seen: the overlay's when there is one.</summary>
    public SkeletonClip2D PropClip => Overlay?.Clip ?? Clip;
    public double PropSeconds => Overlay?.Seconds ?? Seconds;
}
