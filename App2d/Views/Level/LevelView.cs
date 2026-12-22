using App2d.Core.Geometry.Shapes;
using App2d.Core.Objects;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Rendering;
using App2d.Simulation.Level;
using SimulationLevel = App2d.Simulation.Level.Level;

namespace App2d.Views.Level;

/// <summary>
/// Draws a level: its terrain, vegetation, placed objects, checkpoints and goal. Terrain is drawn for whatever the camera
/// sees, whether or not the simulation has that chunk loaded; everything else is read from the level as it is now. Each of
/// them is in the scene on its own layer of <see cref="DrawLayers"/>; drawing the scene draws the level.
/// </summary>
public sealed class LevelView : IDisposable
{
    private static readonly SolidColorShader OpenFlag = new(new Color4b(250, 183, 111));
    private static readonly SolidColorShader LockedFlag = new(new Color4b(136, 105, 113));
    private readonly Scene2D _scene;
    private readonly TextureCache2D _textures;
    private readonly TerrainSource _terrain;
    private readonly SimulationLevel _level;
    private readonly Dictionary<LevelObject, WorldObject2D> _objects = [];
    private readonly List<(SavePoint Point, SavePointView Visual)> _checkpoints = [];
    private readonly Dictionary<TileChunk2D, ChunkView> _chunks = [];
    private readonly Dictionary<(string Id, float Size), TerrainTileset> _tilesets = [];
    private readonly RenderGroup2D _goal = [];
    private readonly List<RenderPass2D> _passes = [];
    private readonly VegetationView _vegetation;
    private WorldObject2D? _goalFlag;
    private long _revision = -1;

    internal LevelView(Scene2D scene, TextureCache2D textures, TerrainSource terrain, SimulationLevel level)
    {
        _scene = scene;
        _textures = textures;
        _terrain = terrain;
        _level = level;
        _vegetation = new(terrain);
        AddPass(DrawLayers.Trees, renderer => _vegetation.DrawTrees(renderer, renderer.View.VisibleWorldBounds));
        AddPass(DrawLayers.BackWalls, DrawBackWalls);
        AddPass(DrawLayers.Terrain, DrawTerrain);
        AddPass(DrawLayers.BackGrass, renderer => _vegetation.DrawGrass(renderer, renderer.View.VisibleWorldBounds, VegetationLayer.Back));
        AddPass(DrawLayers.FrontGrass, renderer => _vegetation.DrawGrass(renderer, renderer.View.VisibleWorldBounds, VegetationLayer.Front));
        _terrain.ChunkChanged += InvalidateTerrain;
        Sync();
        foreach (var point in level.SavePoints)
        {
            _checkpoints.Add((point, new SavePointView(scene, point.BasePosition)));
        }

        if (level.GoalThing is { } goal)
        {
            CreateGoal(goal.Position);
        }

        Sync();
    }

    private void AddPass(int layer, Action<Renderer2D> draw)
    {
        var pass = new RenderPass2D(draw);
        _passes.Add(pass);
        _scene.Add(pass, layer);
    }

    private void DrawBackWalls(Renderer2D renderer)
    {
        foreach (var cell in _terrain.QueryTerrain(renderer.View.VisibleWorldBounds))
        {
            foreach (var visual in GetBackWallVisuals(_terrain.GetChunk(new(cell.X, cell.Y))))
            {
                renderer.Draw(visual);
            }
        }
    }

    private void DrawTerrain(Renderer2D renderer)
    {
        foreach (var cell in _terrain.QueryTerrain(renderer.View.VisibleWorldBounds))
        {
            foreach (var visual in GetTerrainVisuals(_terrain.GetChunk(new(cell.X, cell.Y))))
            {
                renderer.Draw(visual);
            }
        }
    }

    private void InvalidateTerrain(TileChunk2D chunk) => _chunks.Remove(chunk);

    /// <summary>Animates grass, trees and checkpoints and brings everything up to date with the level.</summary>
    public void Advance(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        _vegetation.Advance(deltaSeconds);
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
            _vegetation.SetGiantTrees(_level.GiantTrees);
        }

        _vegetation.ApplyCuts(_level.CutGrassCells);
        _goalFlag?.Shader = _level.IsGoalUnlocked ? OpenFlag : LockedFlag;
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
        var catalog = chunk.TilesetIds.Select(id => GetTileset(id, chunk.TileSize)).ToArray();
        var resolver = new TerrainTilesetResolver((x, y) => catalog[chunk.GetTilesetIndex(x, y)]);
        var factory = new TerrainVisualFactory(chunk, resolver);
        var visuals = new List<WorldObject2D>();
        foreach (var collision in chunk.Collisions)
        {
            if (collision.Kind.IsSolid())
            {
                visuals.AddRange(factory.CreateSolidFill(collision.Bounds));
            }
        }

        visuals.AddRange(factory.CreateSurfaceVisuals(chunk.Chunk));
        var view = new ChunkView(chunk.Revision, factory.CreateBackWalls(chunk.Chunk, catalog), visuals);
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

    private void CreateGoal(Vector2f position)
    {
        var pole = new WorldObject2D(Capsule2.Create(Vector2f.Zero, new Vector2f(0f, 190f), 5f), new SolidColorShader(new Color4b(238, 242, 232)))
        {
            Position = position
        };
        var flag = new WorldObject2D(ConvexPolygon2D.Create([Vector2f.Zero, new Vector2f(92f, -30f), new Vector2f(0f, -60f)]), OpenFlag)
        {
            Position = position + new Vector2f(0f, 185f)
        };
        _goal.Add(pole);
        _goal.Add(flag);
        _goalFlag = flag;
        _scene.Add(_goal, DrawLayers.BackWalls);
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
        _scene.Remove(_goal);
        foreach (var pass in _passes)
        {
            _scene.Remove(pass);
        }

        _passes.Clear();
        _vegetation.Dispose();
        _terrain.ChunkChanged -= InvalidateTerrain;
        _chunks.Clear();
    }

    private sealed record ChunkView(long Revision, List<WorldObject2D> BackWalls, List<WorldObject2D> Visuals);
}
