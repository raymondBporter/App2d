using App2d.WorldGeneration;
using App2d.Core.Json;
using App2d.Core.Tiles;
using App2d.Simulation.Wilds;
using System.Text.Json;

namespace App2d.Levels;

/// <summary>Build the standalone expedition in a private, temporary level folder. No campaign writes.</summary>
internal sealed class RescueTrail : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "app2d-rescue-" + Guid.NewGuid().ToString("N"));
    public string Manifest => Path.Combine(_root, WorldFolder.ManifestFile);

    internal static FrontierLayout Layout { get; } = new()
    {
        Populate = PopulateWilds,
        CreateGates = static () =>
        [
            new(620, boards: 1, releaseDirection: 1),
            new(1910, boards: 2, releaseDirection: 1),
            new(3320, boards: 3, releaseDirection: -1)
        ]
    };

    private static WildlifePack PopulateWilds(StoneField stones)
    {
        var herd = new WildlifePack(74, 3760, 0);
        herd.AddFamily(1050, 1);
        herd.AddRaptor(1480, -1);
        herd.AddFamily(2730, -1);
        herd.AddRaptor(2130, 1);
        herd.AddRaptor(3630, -1);
        int[] positions = [126, 450, 875, 1140, 1400, 1600, 1765, 2100, 2350, 2540, 2860, 3090, 3420, 3630];
        for (var i = 0; i < positions.Length; ++i)
        {
            var radius = 17 + i * 7 % 11;
            stones.Add(new(positions[i], radius + 1), radius);
        }
        return herd;
    }

    public RescueTrail()
    {
        Directory.CreateDirectory(_root);
        const int floor = 16;
        var map = new EditableTileMap2D(120, 64, 32f, 32, new(0f, -512f), ["ink-prehistoric-ground", "ink-prehistoric-wall"]);
        map.Fill((x, y) => y < floor || x == 0 || x == 119 ? TileKind2D.Solid : TileKind2D.Empty);
        foreach (var (column, height, count) in Ledges)
            for (var x = column; x < column + count; ++x)
                map.SetTile(x, floor + height, new(TileKind2D.OneWay, 1));

        using (var db = LevelDatabase.Open(Path.Combine(_root, "level.db")))
        {
            db.Save(map, sourceSeed: 0);
            void Place(string key, float x, float y) =>
                db.CreatePositionThing(new(db.CreateThingDefinition(key, key).DefinitionId, null, true, x, y));
            Place("player-spawn", 320, 34);
            Place("horse", 208, 48);
            Place("club-caveman", 1270, 45);
            Place("spear-guard", 1750, 40);
            Place("save-point", 1530, 34);
            Place("rock-thrower", 2260, 210);
            Place("centaur-axe", 2990, 67);
            Place("winged-centaur", 3500, 198);
        }
        var manifest = new WorldFile.WorldDocument(1, [new("pass", "Pass", 0, [new("trail", "Trail", 0, "level.db")])])
        {
            Name = "Stampede",
            Briefing = "Free three calves. Hold B to lift a rock. Aim with W or S, then release to throw.",
            Zoom = 2.08f
        };
        File.WriteAllText(Manifest, JsonSerializer.Serialize(manifest, JsonProfiles.World));
    }

    public static readonly (int Column, int Height, int Count)[] Ledges =
        [(29, 4, 6), (40, 7, 5), (56, 4, 5), (68, 4, 7), (81, 8, 4), (97, 5, 6), (111, 4, 5)];

    public void Dispose()
    {
        LevelDatabase.ReleaseFile(Path.Combine(_root, "level.db"));
        Directory.Delete(_root, recursive: true);
    }
}
