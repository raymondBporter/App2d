using App2d.Core.Json;
using App2d.Core.Tiles;
using App2d.WorldGeneration;
using System.Text.Json;

namespace App2d.Levels;

/// <summary>The map is reproducible. The host owns changes to the settlement in a separate save.</summary>
internal sealed class RiverRoad : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"app2d-crossing-{Guid.NewGuid():N}");
    public string Manifest => Path.Combine(_root, WorldFolder.ManifestFile);

    internal static EditableTileMap2D Terrain()
    {
        var map = new EditableTileMap2D(240, 64, 32f, 32, new(0, -512), ["ink-medieval-ground", "ink-medieval-wall"]);
        map.Fill((x, y) => x is 0 or 239 || y < (x is >= 88 and < 104 ? 13 : 16)
            ? TileKind2D.Solid : TileKind2D.Empty);
        foreach (var (column, height, count) in Ledges)
            for (int x = column; x < column + count; ++x)
                map.SetTile(x, 15 + height, new(TileKind2D.OneWay, 1));
        return map;
    }

    public RiverRoad()
    {
        Directory.CreateDirectory(_root);
        using (var db = LevelDatabase.Open(Path.Combine(_root, "level.db")))
        {
            db.Save(Terrain(), sourceSeed: 0);
            db.CreatePositionThing(new(db.CreateThingDefinition("player-spawn", "player-spawn").DefinitionId, null, true, 320, 34));
        }
        var manifest = new WorldFile.WorldDocument(1, [new("valley", "Valley", 0, [new("road", "River road", 0, "level.db")])])
        {
            Name = "The Crossing",
            Briefing = "Buy two herbs with Y. Press K to brew a tonic. Deliver it to the east clinic with I.",
            Zoom = 2.33f
        };
        File.WriteAllText(Manifest, JsonSerializer.Serialize(manifest, JsonProfiles.World));
    }

    public static readonly (int Column, int Height, int Count)[] Ledges =
        [(63, 5, 5), (69, 8, 7), (76, 5, 4), (145, 4, 5), (151, 7, 6), (181, 4, 6), (188, 7, 5), (196, 4, 5)];

    public void Dispose()
    {
        LevelDatabase.ReleaseFile(Path.Combine(_root, "level.db"));
        Directory.Delete(_root, recursive: true);
    }
}
