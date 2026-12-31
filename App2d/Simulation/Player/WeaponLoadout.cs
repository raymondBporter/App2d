using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Simulation.Player;

/// <summary>
/// Open, string-backed weapon or held-gear identifier matching a key in <c>WeaponCatalog</c> / <c>GameResources</c>.
/// Default is <see cref="None"/> ("punch"), so new items can be registered dynamically or from JSON without modifying an enum.
/// </summary>
[JsonConverter(typeof(WeaponIdJsonConverter))]
public readonly record struct WeaponId : IEquatable<WeaponId>
{
    private readonly string? _id;

    public WeaponId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            _id = null;
            return;
        }
        var normalized = id.Trim().ToLowerInvariant();
        _id = normalized is "punch" or "none" ? null : normalized;
    }

    public string Id => _id ?? "punch";
    public bool IsNone => _id is null;
    public override string ToString() => Id;

    public static WeaponId None => default;
    public static readonly WeaponId Sword = new("sword");
    public static readonly WeaponId Spear = new("spear");
    public static readonly WeaponId Bow = new("bow");
    public static readonly WeaponId Crossbow = new("crossbow");
    public static readonly WeaponId HeavyCrossbow = new("heavy-crossbow");
    public static readonly WeaponId Falchion = new("falchion");
    public static readonly WeaponId ShortSpear = new("short-spear");
    public static readonly WeaponId Axe = new("axe");
    public static readonly WeaponId Hammer = new("hammer");
    public static readonly WeaponId WoodenClub = new("wooden-club");
    public static readonly WeaponId Buckler = new("buckler");
    public static readonly WeaponId RoundShield = new("round-shield");
    public static readonly WeaponId HeaterShield = new("heater-shield");
    public static readonly WeaponId TowerShield = new("tower-shield");
    public static readonly WeaponId RockBag = new("rock-bag");
    public static readonly WeaponId ThrowingSpears = new("throwing-spears");

    public static implicit operator WeaponId(string id) => new(id);
}

public sealed class WeaponIdJsonConverter : JsonConverter<WeaponId>
{
    public override WeaponId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString());

    public override void Write(Utf8JsonWriter writer, WeaponId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Id);
}

public enum WeaponHand { Left, Right }

public readonly record struct WeaponLoadout(WeaponId Left, WeaponId Right)
{
    public static WeaponLoadout Starting => new(WeaponId.Sword, WeaponId.RoundShield);

    public WeaponId this[WeaponHand hand] => hand switch
    {
        WeaponHand.Left => Left,
        WeaponHand.Right => Right,
        _ => throw new ArgumentOutOfRangeException(nameof(hand))
    };

    public bool Contains(WeaponId weapon) => Left == weapon || Right == weapon;
}
