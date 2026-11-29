using App2d.Core.Objects;
using App2d.Core.Validation;
using System.Globalization;

namespace App2d.Levels;

internal sealed record ThingType(
    string TypeKey,
    string DisplayName,
    ThingKind? WorldKind,
    Color4b EditorColor)
{
    /// <summary>A placed authored object: the definition names an asset file and the thing is a position.</summary>
    public bool IsObject => string.Equals(TypeKey, LevelDatabase.ObjectTypeKey, StringComparison.Ordinal);
}

internal static class ThingTypes
{
    public static ThingType Object { get; } = new(LevelDatabase.ObjectTypeKey, "Object", null, new Color4b(37, 210, 190));

    public static ThingType PlayerSpawn { get; } = new("player-spawn", "Player spawn", ThingKind.PlayerSpawn, new Color4b(90, 220, 130));

    public static ThingType SavePoint { get; } = new("save-point", "Save point", ThingKind.SavePoint, new Color4b(105, 225, 255));

    public static ThingType Goal { get; } = new("goal", "Goal", ThingKind.Goal, new Color4b(255, 79, 120));

    public static ThingType Shieldback { get; } = new("shieldback", "Needle", ThingKind.Shieldback, new Color4b(150, 190, 230));

    public static ThingType BoilerBrute { get; } = new("boiler-brute", "Maul", ThingKind.BoilerBrute, new Color4b(240, 160, 100));

    public static ThingType ClubCaveman { get; } = new("club-caveman", "Club caveman", ThingKind.ClubCaveman, new Color4b(215, 163, 72));

    public static ThingType RockThrower { get; } = new("rock-thrower", "Rock thrower", ThingKind.RockThrower, new Color4b(83, 142, 137));

    public static ThingType BabyTriceratops { get; } = new("baby-triceratops", "Baby triceratops", ThingKind.BabyTriceratops, new Color4b(121, 189, 176));

    public static ThingType ShieldDefender { get; } = new("shield-defender", "Shell-shield defender", ThingKind.ShieldDefender, new Color4b(145, 162, 118));

    public static ThingType Pterosaur { get; } = new("pterosaur", "Pterosaur", ThingKind.Pterosaur, new Color4b(181, 110, 139));

    public static ThingType Centaur { get; } = new("centaur", "Centaur", ThingKind.Centaur, new Color4b(130, 185, 165));

    public static ThingType Rival { get; } = new("rival", "Cinder", ThingKind.Rival, new Color4b(240, 210, 110));

    public static ThingType GreenDinosaur { get; } = new("green-dinosaur", "Scrap Hound", ThingKind.GreenDinosaur, new Color4b(142, 205, 92));

    public static IReadOnlyList<ThingType> All { get; } =
        [
            Object,
            PlayerSpawn,
            SavePoint,
            Goal,
            Shieldback,
            BoilerBrute,
            ClubCaveman,
            RockThrower,
            BabyTriceratops,
            ShieldDefender,
            Pterosaur,
            Centaur,
            Rival,
            GreenDinosaur
        ];

    public static ThingType Require(string typeKey) =>
        All.SingleOrDefault(type => string.Equals(type.TypeKey, typeKey, StringComparison.Ordinal)) ??
        throw new InvalidOperationException($"Thing type '{typeKey}' is not registered.");

    /// <summary>An object thing becomes a placement whose id is the world-wide thing id, so placements stay unique across maps.</summary>
    public static ObjectPlacement2D ToPlacement(PlacedThing record, ObjectAsset2D asset, long worldThingId)
    {
        Ensure.ThrowIfNull(record);
        Ensure.ThrowIfNull(asset);
        Ensure.ThrowIf(!Require(record.TypeKey).IsObject, $"Thing type '{record.TypeKey}' is not an object.");
        return new ObjectPlacement2D(worldThingId.ToString(CultureInfo.InvariantCulture), asset, new Vector2f(record.X, record.Y));
    }

    public static LevelThing ToRuntime(PlacedThing record)
    {
        var descriptor = Require(record.TypeKey);
        if (descriptor.WorldKind is not { } kind)
        {
            throw new InvalidOperationException($"Thing type '{record.TypeKey}' is not position-only.");
        }

        return new LevelThing(
            record.ThingId,
            kind,
            record.Name,
            record.Enabled,
            new Vector2f(record.X, record.Y));
    }
}
