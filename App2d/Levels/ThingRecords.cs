namespace App2d.Levels;

/// <summary><paramref name="Asset"/> is the object file an <c>object</c> definition places, relative to the world root; null for every other type.</summary>
public sealed record ThingDefinition(
    long DefinitionId,
    string TypeKey,
    string Name,
    string? Asset = null);

/// <summary><paramref name="Generated"/> is true for what a world's generator placed and nobody has changed since.</summary>
public sealed record PlacedThing(
    long ThingId,
    long DefinitionId,
    string TypeKey,
    string DefinitionName,
    string? Name,
    bool Enabled,
    float X,
    float Y,
    float Rotation,
    string? Asset = null,
    bool Generated = false);

public sealed record NewThing(
    long DefinitionId,
    string? Name,
    bool Enabled,
    float X,
    float Y,
    float Rotation = 0f,
    bool Generated = false);

/// <summary>One zone of a generated world, with the columns that belong to it, and whether somebody has changed it since it was made.</summary>
public sealed record GeneratedZone(int Index, int FirstColumn, int LastColumn, bool ChangedByHand);
