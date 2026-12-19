using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;

namespace App2d.Cast;

/// <summary>The animals the player can ride.</summary>
public static partial class Roster
{
    private const string HorseKey = "horse";

    private static readonly (string Key, Func<GameResources, MountType> Create)[] MountDefinitions =
    [
        (HorseKey, _ => CreateHorse()),
    ];

    private static readonly Lazy<MountType[]> AllMounts = new(() => [.. MountDefinitions.Select(definition => GameResources.Shared.Get<MountType>(definition.Key))]);

    /// <summary>Every kind of mount.</summary>
    public static IReadOnlyList<MountType> Mounts => AllMounts.Value;

    /// <summary>The horse in the centaur's coat. It stands where it is left until someone climbs on.</summary>
    public static MountType Horse => GameResources.Shared.Get<MountType>(HorseKey);

    private static MountType CreateHorse()
    {
        var character = new Combatant
        {
            Name = HorseKey,
            Skeleton = QuadrupedSkeleton.Skeleton,
            Body = [.. QuadrupedBodies.Horse.Select(PaintCoat)],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.QuadrupedIdle,
                [CharacterAnimator.Walk] = QuadrupedClips.QuadrupedWalk,
                [CharacterAnimator.Run] = QuadrupedClips.QuadrupedRush,
            },
            Movement = Rectangle2D.FromSize(1.5f, 1.3f, new(0, .65f)),
        };
        return new("Horse", character) { SeatJoint = QuadrupedSkeleton.Body, Seat = new(-.05f, .3f), SpeedScale = 1.35f };
    }
}
