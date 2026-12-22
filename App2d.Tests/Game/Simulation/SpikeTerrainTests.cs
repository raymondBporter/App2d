using App2d.Core.Geometry.Primitives;
using App2d.Core.Tiles;

namespace App2d.Tests.Game.Simulation;

public sealed class SpikeTerrainTests
{
    [Fact]
    public void SpikesHurtInTheirOwnTilesAndNotInTheOnesAround()
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y < 20 ? TileKind2D.Solid : y == 20 && x is >= 30 and <= 32 ? TileKind2D.Spikes : TileKind2D.Empty);
        using var level = TestLevels.Create(map);

        for (var x = 28; x <= 34; x++)
        {
            for (var y = 20; y <= 22; y++)
            {
                var corner = map.Origin + (new Vector2f(x, y) * map.TileSize);
                var hurts = level.TryGetSpikeSource(Rect2f.Create(corner + new Vector2f(8f, 0f), corner + new Vector2f(24f, 20f)), out var sourceX);
                Assert.Equal(map.GetTileKind(x, y).IsSpikes(), hurts);
                if (hurts)
                {
                    Assert.Equal(corner.X + (map.TileSize / 2f), sourceX);
                }
            }
        }
    }
}
