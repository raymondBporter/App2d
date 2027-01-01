using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.WorldGeneration;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using SimulationLevel = App2d.Simulation.Level.Level;

namespace App2d.Views.Level;

/// <summary>
/// Draws a level: its terrain, vegetation, placed objects and checkpoints. Terrain is drawn for whatever the camera
/// sees, whether or not the simulation has that chunk loaded; everything else is read from the level as it is now. Each of
/// them is in the scene on its own layer of <see cref="DrawLayers"/>; drawing the scene draws the level.
/// </summary>
public sealed class LevelView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly TextureCache2D _textures;
    private readonly TerrainSource _terrain;
    private readonly SimulationLevel _level;
    private readonly Dictionary<LevelObject, WorldObject2D> _objects = [];
    private readonly List<(SavePoint Point, SavePointView Visual)> _checkpoints = [];
    private readonly Dictionary<TileChunk2D, ChunkView> _chunks = [];
    private readonly Dictionary<(string Id, float Size), TerrainTileset> _tilesets = [];
    private readonly List<RenderPass2D> _passes = [];
    private long _revision = -1;

    private readonly WorldPlan? _areas;

    internal LevelView(Scene2D scene, TextureCache2D textures, TerrainSource terrain, SimulationLevel level,
        Action<Renderer2D>? drawTerrain = null, WorldPlan? plan = null)
    {
        _areas = plan?.Zones[0].Plateau is null ? null : plan;
        _scene = scene;
        _textures = textures;
        _terrain = terrain;
        _level = level;
        Vegetation = new(terrain);
        AddPass(DrawLayers.Trees, DrawTrees);
        AddPass(DrawLayers.BackWalls, DrawBackWalls);
        AddPass(DrawLayers.Terrain, drawTerrain ?? DrawTerrain);
        AddPass(DrawLayers.BackGrass, renderer => Vegetation.DrawGrass(renderer, renderer.View.VisibleWorldBounds, VegetationLayer.Back));
        AddPass(DrawLayers.FrontGrass, renderer => Vegetation.DrawGrass(renderer, renderer.View.VisibleWorldBounds, VegetationLayer.Front));
        _terrain.ChunkChanged += InvalidateTerrain;
        _terrain.ChunkDropped += InvalidateTerrain;
        Sync();
        foreach (var point in level.SavePoints)
        {
            _checkpoints.Add((point, new SavePointView(scene, point.BasePosition)));
        }

        Sync();
    }

    internal VegetationView Vegetation { get; }
    public int CachedChunkCount => _chunks.Count;

    private void AddPass(int layer, Action<Renderer2D> draw)
    {
        var pass = new RenderPass2D(draw);
        _passes.Add(pass);
        _scene.Add(pass, layer);
    }

    /// <summary>The level's first pass of a frame, so it also lets go of what the camera has left far behind.</summary>
    private void DrawTrees(Renderer2D renderer)
    {
        _terrain.KeepNear(renderer.View.VisibleWorldBounds);
        Vegetation.DrawTrees(renderer, renderer.View.VisibleWorldBounds);
    }

    private void DrawBackWalls(Renderer2D renderer)
    {
        var bounds = renderer.View.VisibleWorldBounds;
        if (_areas != null) bounds = Rect2f.Create(bounds.Min - new Vector2f(280, 520), bounds.Max + new Vector2f(280, 60));
        foreach (var cell in _terrain.QueryTerrain(bounds))
        {
            var view = GetChunkView(_terrain.GetChunk(new(cell.X, cell.Y)));
            foreach (var visual in view.BackWalls)
            {
                renderer.Draw(visual);
            }
            if (view.BackWallGraphic is { } wallGraphic)
            {
                renderer.Draw(wallGraphic);
            }
            if (view.SceneryGraphic is { } scenery)
            {
                renderer.Draw(scenery);
            }
        }
    }

    private void DrawTerrain(Renderer2D renderer)
    {
        foreach (var cell in _terrain.QueryTerrain(renderer.View.VisibleWorldBounds))
        {
            var view = GetChunkView(_terrain.GetChunk(new(cell.X, cell.Y)));
            foreach (var visual in view.Visuals)
            {
                renderer.Draw(visual);
            }
            if (view.TerrainGraphic is { } terrainGraphic)
            {
                renderer.Draw(terrainGraphic);
            }
        }
    }

    private void InvalidateTerrain(TileChunk2D chunk) => _chunks.Remove(chunk);

    /// <summary>Animates grass, trees and checkpoints and brings everything up to date with the level.</summary>
    public void Advance(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        Vegetation.Advance(deltaSeconds);
        Sync();
        foreach (var (point, visual) in _checkpoints)
        {
            visual.Update(deltaSeconds, point.IsActive);
        }
    }

    /// <summary>Brings what is drawn up to date with the level as it is now, without advancing any animation.</summary>
    public void Sync()
    {
        if (_revision != _level.Revision)
        {
            _revision = _level.Revision;
            SyncObjects();
            Vegetation.SetGiantTrees(_level.GiantTrees);
        }

        Vegetation.ApplyCuts(_level.CutGrassCells);
        foreach (var (item, visual) in _objects)
        {
            visual.Position = item.Position;
            visual.Rotation = item.Rotation;
            visual.IsVisible = item.IsEnabled;
        }
    }

    /// <summary>The level replaces its objects wholesale when they are edited; drop the visuals of those that are gone and add the new ones.</summary>
    private void SyncObjects()
    {
        foreach (var gone in _objects.Keys.Where(item => !_level.Objects.Contains(item)).ToArray())
        {
            _scene.Remove(_objects[gone]);
            _objects.Remove(gone);
        }

        foreach (var item in _level.Objects)
        {
            if (!_objects.ContainsKey(item))
            {
                var visual = new WorldObject2D(item.Placement.Asset.Bounds(), new ObjectShader2D(item.Placement.Asset));
                _scene.Add(visual, DrawLayers.Props);
                _objects.Add(item, visual);
            }
        }
    }

    internal List<WorldObject2D> GetTerrainVisuals(TerrainChunk chunk) => GetChunkView(chunk).Visuals;

    internal List<WorldObject2D> GetBackWallVisuals(TerrainChunk chunk) => GetChunkView(chunk).BackWalls;

    private ChunkView GetChunkView(TerrainChunk chunk)
    {
        if (_chunks.TryGetValue(chunk.Chunk, out var loaded) && loaded.Revision == chunk.Revision)
        {
            return loaded;
        }

        // Built in a method of its own: the lambda below captures the chunk, and here that would allocate on every call.
        return BuildChunkView(chunk);
    }

    private ChunkView BuildChunkView(TerrainChunk chunk)
    {
        if (AreaTerrainArt.UsesAreaPalette(chunk))
        {
            var terrainGraphic = AreaTerrainArt.BuildTerrain(chunk, _areas);
            var backWallGraphic = AreaTerrainArt.BuildBackWalls(chunk, _areas);
            var sceneryGraphic = _areas is not null ? AreaArt.Decorate(chunk, _areas) : null;
            var areaView = new ChunkView(chunk.Revision, [], [], backWallGraphic, sceneryGraphic, terrainGraphic);
            _chunks[chunk.Chunk] = areaView;
            return areaView;
        }

        var catalog = chunk.TilesetIds.Select(id => GetTileset(id, chunk.TileSize)).ToArray();
        var resolver = new TerrainTilesetResolver((x, y) => catalog[chunk.GetTilesetIndex(x, y)]);
        var factory = new TerrainVisualFactory(chunk, resolver);
        var visuals = new List<WorldObject2D>();
        foreach (var collision in chunk.Collisions)
        {
            if (collision.Slope is { } slope)
            {
                var tile = (collision.Bounds.Min - chunk.Origin) / chunk.TileSize;
                var palette = resolver.GetTileset((int)tile.X, (int)tile.Y).Palette;
                visuals.Add(new WorldObject2D(slope.Shape(collision.Bounds.Size), new SolidColorShader(palette?.Ground ?? new Color4b(203, 137, 72)))
                {
                    Position = collision.Bounds.Center
                });
                if (palette is not null)
                {
                    var width = collision.Bounds.Size.X;
                    var rim = ConvexPolygon2D.Create([new(0, slope.LeftHeight - 5), new(width, slope.RightHeight - 5),
                        new(width, slope.RightHeight), new(0, slope.LeftHeight)]);
                    visuals.Add(new WorldObject2D(rim, new SolidColorShader(palette.Surface)) { Position = collision.Bounds.Min });
                }
            }
            else if (collision.Kind.IsSolid())
            {
                visuals.AddRange(factory.CreateSolidFill(collision.Bounds));
            }
        }

        visuals.AddRange(factory.CreateSurfaceVisuals(chunk.Chunk));
        var walls = factory.CreateBackWalls(chunk.Chunk, catalog);
        var view = new ChunkView(chunk.Revision, walls, visuals, null, null, null);
        _chunks[chunk.Chunk] = view;
        return view;
    }

    private TerrainTileset GetTileset(string id, float size)
    {
        if (!_tilesets.TryGetValue((id, size), out var tileset))
        {
            tileset = TerrainTileset.Load(_textures, id, size);
            _tilesets.Add((id, size), tileset);
        }

        return tileset;
    }

    public void Dispose()
    {
        foreach (var visual in _objects.Values)
        {
            _scene.Remove(visual);
        }

        _objects.Clear();
        foreach (var (_, visual) in _checkpoints)
        {
            visual.Dispose();
        }

        _checkpoints.Clear();
        foreach (var pass in _passes)
        {
            _scene.Remove(pass);
        }

        _passes.Clear();
        Vegetation.Dispose();
        _terrain.ChunkChanged -= InvalidateTerrain;
        _terrain.ChunkDropped -= InvalidateTerrain;
        _chunks.Clear();
    }

    private sealed record ChunkView(
        long Revision,
        List<WorldObject2D> BackWalls,
        List<WorldObject2D> Visuals,
        GraphicVisual2D? BackWallGraphic,
        GraphicVisual2D? SceneryGraphic,
        GraphicVisual2D? TerrainGraphic);
}
