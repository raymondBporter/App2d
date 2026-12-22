using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.Rendering;
using App2d.Tests.Game.Simulation;
using App2d.Tests.Rendering;
using App2d.Views.Level;

namespace App2d.Tests.Game.Views;

[Collection("Graphics")]
public sealed class ViewportTerrainSource2DTests
{
    [Fact]
    public void SnapshotWorldBoundsCoverMapsWithMoreThanIntMaxValueCells()
    {
        var snapshot = new TerrainChunk(default, revision: 0, width: 100_000, height: 50_000,
            chunkSize: 1, tileSize: .25f, origin: new(-10, 20), tilesetIds: ["ground"],
            collisions: [], cells: [.. new TileCell2D[9]]);

        Assert.Equal(Rect2f.Create(new(-10, 20), new(24_990, 12_520)), snapshot.WorldBounds);
    }

    [Fact]
    public void PartialEdgeChunksDoNotExtendTheVisibleMapFootprint()
    {
        var map = new EditableTileMap2D(10, 6, 10f, 4, new(-30, -20));
        using var source = new TerrainSource(map);
        var all = ReadTerrain(source, map.WorldBounds);
        Assert.Equal(6, all.Count);
        Assert.Contains(all, c => c.Chunk == new TileChunk2D(2, 1));
        // The final chunk extends to X=90, but terrain ends at X=70 plus one tile of artwork padding.
        Assert.True(source.QueryTerrain(Rect2f.Create(new(81, 0), new(89, 10))).IsEmpty);
        Assert.Contains(ReadTerrain(source, Rect2f.Create(new(69, 0), new(70, 10))), c => c.Chunk.X == 2);
    }

    [Theory]
    [InlineData(800, 600, 1.35f, 0f)]
    [InlineData(3840, 2160, 0.25f, 0f)]
    [InlineData(1600, 900, 0.5f, 0.7f)]
    public void CoversEveryVisibleChunkForZoomResizeAndRotation(int width, int height, float zoom, float rotation)
    {
        var map = CreateMap();
        using var source = new TerrainSource(map);
        var camera = new Camera2D { Position = map.WorldBounds.Center, Zoom = zoom, Rotation = rotation };
        camera.SetViewport(width, height);
        var terrain = ReadTerrain(source, camera.VisibleWorldBounds);

        for (var y = 0; y < map.ChunkRows; y++)
        {
            for (var x = 0; x < map.ChunkColumns; x++)
            {
                var min = map.Origin + new Vector2f(x, y) * map.ChunkSize * map.TileSize;
                var bounds = Rect2f.Create(min, min + new Vector2f(map.ChunkSize * map.TileSize));
                if (bounds.Intersects(camera.VisibleWorldBounds))
                {
                    Assert.Contains(terrain, c => c.Chunk == new TileChunk2D(x, y));
                }
            }
        }
    }

    [Fact]
    public void ZoomingOutSelectsDistantChunksAndZoomingInKeepsTheirSnapshotsCached()
    {
        var map = CreateMap();
        using var source = new TerrainSource(map);
        var camera = new Camera2D { Position = map.WorldBounds.Center };
        camera.SetViewport(1600, 900);
        var original = ReadTerrain(source, camera.VisibleWorldBounds);
        Assert.Equal(original, ReadTerrain(source, camera.VisibleWorldBounds));
        camera.Zoom = 0.2f;
        var wide = ReadTerrain(source, camera.VisibleWorldBounds);
        var center = map.WorldToChunk(camera.Position);
        Assert.Contains(wide, c => Math.Abs(c.Chunk.X - center.X) > 2);
        Assert.True(wide.Count > original.Count);
        camera.Zoom = 1f;
        var narrow = ReadTerrain(source, camera.VisibleWorldBounds);
        Assert.Equal(original.Select(c => c.Chunk), narrow.Select(c => c.Chunk));
        Assert.All(original, c => Assert.Same(c, narrow.Single(n => n.Chunk == c.Chunk)));
        camera.Zoom = 0.2f;
        Assert.Equal(wide, ReadTerrain(source, camera.VisibleWorldBounds));
    }

    [Fact]
    public void PaintingAnEdgeRefreshesBothChunkSnapshotsAndPreservesOldObservations()
    {
        var map = CreateMap();
        using var source = new TerrainSource(map);
        var before = ReadTerrain(source, map.WorldBounds);
        map.SetTileKind(31, 4, TileKind2D.Solid);
        map.SetTileKind(31, 5, TileKind2D.Solid);
        var after = ReadTerrain(source, map.WorldBounds);
        foreach (var chunk in new[] { new TileChunk2D(0, 0), new TileChunk2D(1, 0) })
        {
            var old = before.Single(c => c.Chunk == chunk);
            var updated = after.Single(c => c.Chunk == chunk);
            Assert.True(updated.Revision > old.Revision);
            Assert.Equal(TileKind2D.Empty, old.GetTileKind(31, 4));
            Assert.Equal(TileKind2D.Solid, updated.GetTileKind(31, 4));
        }
        Assert.Same(before.Single(c => c.Chunk == new TileChunk2D(2, 0)),
            after.Single(c => c.Chunk == new TileChunk2D(2, 0)));
        Assert.Equal(after, ReadTerrain(source, map.WorldBounds));
    }

    [Fact]
    public void PanningOutsideMapSelectsNothingAndReturningReusesSnapshots()
    {
        var map = CreateMap();
        using var source = new TerrainSource(map);
        var original = ReadTerrain(source, map.WorldBounds);
        Assert.True(source.QueryTerrain(Rect2f.Create(new Vector2f(-10000f), new Vector2f(-9000f))).IsEmpty);
        Assert.Equal(original, ReadTerrain(source, map.WorldBounds));
    }

    [Fact]
    public void LocalTerrainVisualsSurvivePanningAndSimulationStreamingUntilEdited()
    {
        var map = new EditableTileMap2D(24, 32, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        map.SetTileKind(4, 4, TileKind2D.Solid);
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        using var terrain = new TerrainSource(map);
        using var level = TestLevels.Create(map);
        using var view = new LevelView(scene, textures, terrain, level);
        var chunk = new TileChunk2D(0, 0);
        var snapshot = terrain.GetChunk(chunk);
        var visuals = view.GetTerrainVisuals(snapshot);
        Assert.NotEmpty(visuals);
        Assert.Empty(scene.WorldObjects);

        // Simulation streaming far from the camera does not disturb what was built for the view.
        level.UpdateStreaming(map.WorldBounds.Max - new Vector2f(1));
        view.Sync();
        var outside = Rect2f.Create(map.WorldBounds.Max + new Vector2f(128), map.WorldBounds.Max + new Vector2f(256));
        Assert.True(terrain.QueryTerrain(outside).IsEmpty);
        Assert.Same(snapshot, terrain.GetChunk(chunk));
        Assert.Same(visuals, view.GetTerrainVisuals(snapshot));

        map.SetTileKind(4, 4, TileKind2D.Empty);
        var updated = terrain.GetChunk(chunk);
        Assert.True(updated.Revision > snapshot.Revision);
        Assert.Empty(view.GetTerrainVisuals(updated));
        Assert.Empty(scene.WorldObjects);
    }

    [Fact]
    public void TreeCanopyQueriesItsOffscreenRootAndAnEditInAnotherChunkRechecksClearance()
    {
        var map = new EditableTileMap2D(24, 32, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        for (var x = 3; x <= 5; x++)
            map.SetTileKind(x, 5, TileKind2D.Solid);

        using var terrain = new TerrainSource(map);
        using var vegetation = new VegetationView(terrain);
        var root = new TileChunk2D(0, 0);
        var visible = Rect2f.Create(new(128, 320), new(160, 352));
        Assert.False(terrain.QueryTerrain(visible).Contains(new(root.X, root.Y)));
        Assert.True(vegetation.QueryTreeChunks(visible).Contains(new(root.X, root.Y)));

        var trees = vegetation.GetTrees(root);
        Assert.True(Assert.Single(trees).Bounds.Intersects(visible));
        Assert.Same(trees, vegetation.GetTrees(root));
        var unaffected = new TileChunk2D(2, 0);
        var unaffectedTrees = vegetation.GetTrees(unaffected);

        map.SetTileKind(4, 12, TileKind2D.Solid);
        Assert.Empty(vegetation.GetTrees(root));
        Assert.Same(unaffectedTrees, vegetation.GetTrees(unaffected));

        map.SetTileKind(4, 12, TileKind2D.Empty);
        Assert.Equal(Assert.Single(trees).Bounds, Assert.Single(vegetation.GetTrees(root)).Bounds);
    }

    [Fact]
    public void WorldDrawRendersOffscreenCanopyAndQueriesTerrainOutsideTheScene()
    {
        var map = new EditableTileMap2D(24, 32, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        for (var x = 3; x <= 5; x++)
            map.SetTileKind(x, 5, TileKind2D.Solid);

        using var graphics = new GraphicsTestContext();
        var camera = new Camera2D { Position = new(144, 335), Zoom = 2f };
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        var scene = new Scene2D();
        using var level = TestLevels.Create(map);
        using var world = new LevelView(scene, textures, terrain, level);

        var clear = Color4b.Magenta;
        Assert.Contains(Render(), color => color != clear);
        Assert.False(terrain.QueryTerrain(renderer.View.VisibleWorldBounds).Contains(new(0, 0)));
        map.SetTileKind(4, 14, TileKind2D.Solid);
        Assert.All(Render(), color => Assert.Equal(clear, color));

        camera.Position = new(144, 176);
        // Rows below the top of the tile contain terrain artwork, below any grass blades.
        Assert.Contains(Render().Skip(32 * 128), color => color != clear);
        Assert.Empty(scene.WorldObjects);

        Color4b[] Render()
        {
            renderer.BeginFrame(128, 128);
            renderer.Clear(clear);
            renderer.Draw(scene);
            renderer.EndFrame();
            return graphics.ReadPixels();
        }
    }

    [Theory]
    [InlineData("ink-medieval-ground")]
    [InlineData("ink-medieval-wall")]
    [InlineData("ink-prehistoric-ground")]
    [InlineData("ink-prehistoric-wall")]
    [InlineData("ink-wasteland-ground")]
    [InlineData("ink-wasteland-wall")]
    public void AFloorUnderABackWallUsesThePlainEdge(string tileset)
    {
        var map = new EditableTileMap2D(8, 8, 32f, 8, Vector2f.Zero, [tileset]);
        map.SetTileKind(1, 1, TileKind2D.Solid);
        map.SetTile(5, 1, new(TileKind2D.Solid, 0));
        map.SetTile(5, 2, new(TileKind2D.Empty, 0, 1));
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        using var level = TestLevels.Create(map);
        using var view = new LevelView(new Scene2D(), textures, terrain, level);

        var visuals = view.GetTerrainVisuals(terrain.GetChunk(new(0, 0)));

        var surfaces = Path.Combine("environments", "tilesets", tileset, "surfaces");
        var grassy = textures.Load(Path.Combine(surfaces, "top.png"));
        var plain = textures.Load(Path.Combine(surfaces, "top-inside.png"));
        Assert.Equal(map.GridGeometry.GetCellBounds(new(1, 1)).Center.X, Assert.Single(visuals, Uses(grassy)).Position.X);
        Assert.Equal(map.GridGeometry.GetCellBounds(new(5, 1)).Center.X, Assert.Single(visuals, Uses(plain)).Position.X);

        static Predicate<WorldObject2D> Uses(Texture2D texture) =>
            visual => visual.Shader is TextureShader2D shader && shader.Texture == texture;
    }

    [Fact]
    public void ABackWallHasAnInkEdgeOnlyWhereItFacesTheSky()
    {
        // A wall with a window in it, framed by terrain: only the window shows sky, and it is inked on all four sides.
        const string tileset = "ink-prehistoric-ground";
        var map = new EditableTileMap2D(8, 8, 32f, 8, Vector2f.Zero, [tileset]);
        for (var y = 1; y <= 5; y++)
        {
            for (var x = 1; x <= 5; x++)
            {
                if (x is 1 or 5 || y is 1 or 5)
                    map.SetTileKind(x, y, TileKind2D.Solid);
                else if (x != 3 || y != 3)
                    map.SetTile(x, y, new(TileKind2D.Empty, 0, 1));
            }
        }

        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        using var level = TestLevels.Create(map);
        using var view = new LevelView(new Scene2D(), textures, terrain, level);

        var walls = view.GetBackWallVisuals(terrain.GetChunk(new(0, 0)));

        // The lines are 12 high or wide, at the side of their tile that is towards the window.
        var lines = walls.Where(wall => wall.LocalBounds.Size.X < 32f || wall.LocalBounds.Size.Y < 32f).ToArray();
        Assert.Equal(4, lines.Length);
        AssertLine(3, 2, new(0, 10), "top-inside.png");
        AssertLine(3, 4, new(0, -10), "bottom.png");
        AssertLine(2, 3, new(10, 0), "right.png");
        AssertLine(4, 3, new(-10, 0), "left.png");

        void AssertLine(int x, int y, Vector2f offset, string picture)
        {
            var texture = textures.Load(Path.Combine("environments", "tilesets", tileset, "surfaces", picture));
            var line = Assert.Single(lines, wall => wall.Position == map.GridGeometry.GetCellBounds(new(x, y)).Center + offset);
            Assert.Same(texture, Assert.IsType<TextureShader2D>(line.Shader).Texture);
        }
    }

    [Fact]
    public void ABackWallPaintedAtAChunkEdgeRedrawsTheNeighbourChunk()
    {
        const string tileset = "ink-prehistoric-ground";
        var map = new EditableTileMap2D(16, 16, 32f, 8, Vector2f.Zero, [tileset]);
        // In the first chunk: a floor in its top row, and a wall in its right column with sky beside it.
        map.SetTileKind(2, 7, TileKind2D.Solid);
        map.SetTile(7, 3, new(TileKind2D.Empty, 0, 1));
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        using var level = TestLevels.Create(map);
        using var view = new LevelView(new Scene2D(), textures, terrain, level);
        var plain = textures.Load(Path.Combine("environments", "tilesets", tileset, "surfaces", "top-inside.png"));
        var right = textures.Load(Path.Combine("environments", "tilesets", tileset, "surfaces", "right.png"));
        bool Draws(List<WorldObject2D> visuals, Texture2D texture) => visuals.Any(visual => visual.Shader is TextureShader2D shader && shader.Texture == texture);

        var before = terrain.GetChunk(new(0, 0));
        Assert.False(Draws(view.GetTerrainVisuals(before), plain));
        Assert.True(Draws(view.GetBackWallVisuals(before), right));

        // Both in other chunks: above the floor, and beside the wall.
        map.SetTile(2, 8, new(TileKind2D.Empty, 0, 1));
        map.SetTile(8, 3, new(TileKind2D.Empty, 0, 1));

        var after = terrain.GetChunk(new(0, 0));
        Assert.True(Draws(view.GetTerrainVisuals(after), plain));
        Assert.False(Draws(view.GetBackWallVisuals(after), right));
    }

    [Fact]
    public void ABackWallIsDrawnBehindTerrainAndDarker()
    {
        var map = new EditableTileMap2D(8, 8, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        using var graphics = new GraphicsTestContext();
        var camera = new Camera2D { Position = map.GridGeometry.GetCellBounds(new(4, 4)).Center };
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        var scene = new Scene2D();
        using var level = TestLevels.Create(map);
        using var view = new LevelView(scene, textures, terrain, level);

        map.SetTile(4, 4, new(TileKind2D.Solid, 0, 1));
        var fill = CenterPixel();
        map.SetTile(4, 4, new(TileKind2D.Empty, 0, 1));
        var wall = CenterPixel();

        Assert.InRange(wall.R - fill.R * 105 / 255, -2, 2);
        Assert.InRange(wall.G - fill.G * 105 / 255, -2, 2);
        Assert.InRange(wall.B - fill.B * 120 / 255, -2, 2);
        Assert.True(fill.R > wall.R + 20, $"The terrain {fill} must cover the wall {wall}.");

        Color4b CenterPixel()
        {
            renderer.BeginFrame(128, 128);
            renderer.Clear(Color4b.Magenta);
            renderer.Draw(scene);
            renderer.EndFrame();
            return graphics.ReadPixels()[64 * 128 + 64];
        }
    }

    [Fact]
    public void CrossingTheWorldKeepsCachesBounded()
    {
        using var opened = LevelFiles.Load(LevelFiles.OpenedWorld());
        var map = opened.TileMap;
        using var graphics = new GraphicsTestContext(width: 1280, height: 720);
        var camera = new Camera2D();
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        var scene = new Scene2D();
        using var level = TestLevels.Create(map);
        using var view = new LevelView(scene, textures, terrain, level);
        var plants = view.Vegetation;
        var bounds = map.WorldBounds;
        var screens = (int)MathF.Ceiling(bounds.Width / 1280f);
        var pictures = 0;

        // Out along the middle of the world and back again.
        for (var step = 0; step <= screens * 2; step++)
        {
            var screen = step <= screens ? step : screens * 2 - step;
            camera.Position = new(Math.Min(bounds.Left + 640f + screen * 1280f, bounds.Right - 640f), bounds.Center.Y);
            renderer.BeginFrame(1280, 720);
            renderer.Draw(scene);
            renderer.EndFrame();

            var visible = terrain.QueryChunks(renderer.View.VisibleWorldBounds);
            var columns = Math.Min(visible.Maximum.X + 4, map.ChunkColumns - 1) - Math.Max(visible.Minimum.X - 4, 0) + 1;
            var rows = Math.Min(visible.Maximum.Y + 4, map.ChunkRows - 1) - Math.Max(visible.Minimum.Y - 4, 0) + 1;
            var limit = columns * rows;
            Assert.InRange(terrain.CachedChunkCount, 1, limit);
            Assert.InRange(view.CachedChunkCount, 1, limit);
            Assert.InRange(plants.CachedChunkCount, 1, limit);

            // The first frame reads the pictures of every tileset, and from then on nothing waits for the disk.
            pictures = step == 0 ? textures.Count : pictures;
            Assert.InRange(textures.Count, 1, pictures);
        }
    }

    [Fact]
    public void AChunkSeenAgainLooksTheSame()
    {
        var map = new EditableTileMap2D(200, 32, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        map.Fill((x, y) => y < 4 ? TileKind2D.Solid : TileKind2D.Empty);
        for (var x = 9; x <= 11; x++)
            map.SetTile(x, 5, new(TileKind2D.Empty, 0, 1));

        using var graphics = new GraphicsTestContext(width: 512, height: 512);
        var home = new Vector2f(256, 256);
        var camera = new Camera2D { Position = home };
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(map);
        var scene = new Scene2D();
        using var level = TestLevels.Create(map);
        using var view = new LevelView(scene, textures, terrain, level);
        var chunk = new TileChunk2D(0, 0);

        var uncut = Render();
        level.CutGrass(Rect2f.Create(new(64, 128), new(256, 160)));
        view.Sync();
        // Long enough for nothing to be left in the air: what was cut off is not part of the chunk.
        for (var i = 0; i < 600; i++)
            view.Advance(1f / 60f);

        var before = Render();
        Assert.NotEqual(uncut, before);
        var snapshot = terrain.GetChunk(chunk);
        var visuals = Describe(view.GetTerrainVisuals(snapshot));
        var walls = Describe(view.GetBackWallVisuals(terrain.GetChunk(new(1, 0))));
        var trees = view.Vegetation.GetTrees(chunk).Select(tree => tree.Bounds).ToArray();
        Assert.NotEmpty(trees);
        Assert.NotEmpty(walls);

        camera.Position = new(6000, 256);
        Render();
        camera.Position = home;
        var after = Render();

        Assert.NotSame(snapshot, terrain.GetChunk(chunk));
        Assert.Equal(before, after);
        Assert.Equal(visuals, Describe(view.GetTerrainVisuals(terrain.GetChunk(chunk))));
        Assert.Equal(walls, Describe(view.GetBackWallVisuals(terrain.GetChunk(new(1, 0)))));
        Assert.Equal(trees, view.Vegetation.GetTrees(chunk).Select(tree => tree.Bounds));

        // The wind stands where it stood when the picture was taken, as no time passes between frames.
        Color4b[] Render()
        {
            renderer.BeginFrame(512, 512);
            renderer.Clear(Color4b.Magenta);
            renderer.Draw(scene);
            renderer.EndFrame();
            return graphics.ReadPixels();
        }

        static (Vector2f, Rect2f, Texture2D)[] Describe(List<WorldObject2D> visuals) =>
            [.. visuals.Select(visual => (visual.Position, visual.LocalBounds, Assert.IsType<TextureShader2D>(visual.Shader).Texture))];
    }

    [Fact]
    public void DroppingAChunkLeavesItsNeighboursTreesAlone()
    {
        var map = new EditableTileMap2D(200, 32, 32f, 8, Vector2f.Zero, ["ink-prehistoric-ground"]);
        using var terrain = new TerrainSource(map);
        using var vegetation = new VegetationView(terrain);
        var dropped = new List<TileChunk2D>();
        terrain.ChunkDropped += dropped.Add;
        terrain.KeepNear(Rect2f.Create(new(10, 10), new(20, 20)));
        var trees = vegetation.GetTrees(new(1, 0));
        vegetation.GetTrees(new(0, 0));

        // One chunk is 256 wide, so this is in chunk 5: chunk 0 is now five away, and chunk 1 four.
        terrain.KeepNear(Rect2f.Create(new(1290, 10), new(1300, 20)));

        Assert.Contains(new TileChunk2D(0, 0), dropped);
        Assert.DoesNotContain(new TileChunk2D(1, 0), dropped);
        Assert.Equal(1, vegetation.CachedChunkCount);
        Assert.Same(trees, vegetation.GetTrees(new(1, 0)));
    }

    private static List<TerrainChunk> ReadTerrain(TerrainSource source, Rect2f bounds)
    {
        var terrain = new List<TerrainChunk>();
        foreach (var cell in source.QueryTerrain(bounds))
            terrain.Add(source.GetChunk(new(cell.X, cell.Y)));
        return terrain;
    }

    private static EditableTileMap2D CreateMap() => new(640, 96, 32f, 32, new Vector2f(-512f, -640f));
}
