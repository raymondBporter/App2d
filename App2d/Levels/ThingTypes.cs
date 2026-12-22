using App2d.Core.Objects;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using System.Collections.Immutable;
using System.Globalization;

namespace App2d.Levels;

/// <summary>A kind of thing a level can place, as the level database and the editor know it.</summary>
internal sealed record ThingType(string TypeKey, string DisplayName, ThingKind? WorldKind, Color4b EditorColor)
{
    /// <summary>The kind of enemy this places, when it places one.</summary>
    public EnemyType? Enemy { get; init; }
    /// <summary>The kind of mount this places, when it places one.</summary>
    public MountType? Mount { get; init; }
    /// <summary>A placed authored object: the definition names an asset file and the thing is a position.</summary>
    public bool IsObject => string.Equals(TypeKey, LevelDatabase.ObjectTypeKey, StringComparison.Ordinal);
    /// <summary>A placed giant tree, grown from its position.</summary>
    public bool IsGiantTree => string.Equals(TypeKey, ThingTypes.GiantTreeKey, StringComparison.Ordinal);
    /// <summary>Whether placing, moving or removing one changes the running level at once.</summary>
    public bool ChangesWorld => IsObject || IsGiantTree;
}

/// <summary>Everything a level can place: objects, giant trees, the player's spawn, save points, the goal, and every enemy and mount in the <see cref="Roster"/>.</summary>
internal static class ThingTypes
{
    public const string GiantTreeKey = "giant-tree";

    public static ThingType Object { get; } = new(LevelDatabase.ObjectTypeKey, "Object", null, new Color4b(37, 210, 190));
    public static ThingType GiantTree { get; } = new(GiantTreeKey, "Giant tree", null, new Color4b(196, 140, 80));
    public static ThingType PlayerSpawn { get; } = new("player-spawn", "Player spawn", ThingKind.PlayerSpawn, new Color4b(90, 220, 130));
    public static ThingType SavePoint { get; } = new("save-point", "Save point", ThingKind.SavePoint, new Color4b(105, 225, 255));
    public static ThingType Goal { get; } = new("goal", "Goal", ThingKind.Goal, new Color4b(255, 79, 120));

    public static IReadOnlyList<ThingType> All { get; } =
    [
        Object, GiantTree, PlayerSpawn, SavePoint, Goal,
        .. Roster.Enemies.Select(enemy => new ThingType(enemy.Key, enemy.Name, ThingKind.Enemy, enemy.EditorColor) { Enemy = enemy }),
        .. Roster.Mounts.Select(mount => new ThingType(mount.Key, mount.Name, ThingKind.Mount, mount.EditorColor) { Mount = mount }),
    ];

    public static ThingType Require(string typeKey) =>
        All.SingleOrDefault(type => string.Equals(type.TypeKey, typeKey, StringComparison.Ordinal)) ??
        throw new InvalidOperationException($"Thing type '{typeKey}' is not registered.");

    /// <summary>An object thing becomes a placement whose id is the world-wide thing id, so placements stay unique across maps.</summary>
    public static ObjectPlacement2D ToPlacement(PlacedThing record, ObjectAsset2D asset, long worldThingId)
    {
        Ensure.NotNull(record);
        Ensure.NotNull(asset);
        Ensure.ThrowIf(!Require(record.TypeKey).IsObject, $"Thing type '{record.TypeKey}' is not an object.");
        return new ObjectPlacement2D(worldThingId.ToString(CultureInfo.InvariantCulture), asset, new Vector2f(record.X, record.Y))
        {
            Rotation = record.Rotation
        };
    }

    /// <summary>The trees that the enabled giant tree things among these grow into.</summary>
    public static ImmutableArray<GiantTree> ToGiantTrees(IEnumerable<PlacedThing> things) =>
        [.. things.Where(thing => thing.Enabled && thing.TypeKey == GiantTreeKey).Select(thing => Simulation.Level.GiantTree.At(new(thing.X, thing.Y)))];

    public static LevelThing ToRuntime(PlacedThing record)
    {
        var descriptor = Require(record.TypeKey);
        if (descriptor.WorldKind is not { } kind)
        {
            throw new InvalidOperationException($"Thing type '{record.TypeKey}' is not position-only.");
        }

        return new LevelThing(record.ThingId, kind, record.Name, record.Enabled, new Vector2f(record.X, record.Y)) { Enemy = descriptor.Enemy, Mount = descriptor.Mount };
    }
}
