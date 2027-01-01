using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Json;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.WorldGeneration;
using System.Text.Json;

namespace App2d.Views.Level;

internal enum OneWayTilePart
{
    Standalone,
    Left,
    Middle,
    Right
}

internal enum SpikeTilePart
{
    Standalone,
    Left,
    Middle,
    Right
}

internal sealed class TerrainTileset
{
    /// <summary>What a back wall is multiplied by, so it reads as further away than the ground.</summary>
    private static readonly Color4b BackWallShade = new(105, 105, 120);

    private readonly Texture2D? _fill;
    internal AreaPalette? Palette { get; }
    private readonly float _fillPeriod;
    private readonly IShader2D _topShader;
    private readonly IShader2D _topInsideShader;
    private readonly IShader2D _rightShader;
    private readonly IShader2D _bottomShader;
    private readonly IShader2D _leftShader;
    private readonly IShader2D _rightGripShader;
    private readonly IShader2D _leftGripShader;
    private readonly IShader2D _outerCornerShader;
    private readonly IShader2D _innerCornerShader;
    private readonly IShader2D _oneWayStandaloneShader;
    private readonly IShader2D _oneWayLeftShader;
    private readonly IShader2D _oneWayMiddleShader;
    private readonly IShader2D _oneWayRightShader;
    private readonly IShader2D _spikeStandaloneShader;
    private readonly IShader2D _spikeLeftShader;
    private readonly IShader2D _spikeMiddleShader;
    private readonly IShader2D _spikeRightShader;
    private readonly IShader2D _ladderTopShader;
    private readonly IShader2D _ladderMiddleShader;
    private readonly float _surfaceThickness;
    private readonly float _outerCornerSize;
    private readonly float _innerCornerSize;
    private readonly float _oneWayVisualHeight;
    private readonly float _spikeVisualHeight;

    private TerrainTileset(AreaPalette palette)
    {
        Palette = palette;
        _surfaceThickness = _outerCornerSize = 5;
        _innerCornerSize = 1;
        _oneWayVisualHeight = 8;
        _spikeVisualHeight = 24;
        _topShader = _outerCornerShader = new SolidColorShader(palette.Surface);
        _topInsideShader = _leftShader = _rightShader = _bottomShader = _innerCornerShader =
            new SolidColorShader(Color4b.Lerp(palette.Ground, Color4b.Black, .2f));
        _leftGripShader = _rightGripShader = new SolidColorShader(new(235, 173, 83));
        _oneWayStandaloneShader = _oneWayLeftShader = _oneWayMiddleShader = _oneWayRightShader =
            new SolidColorShader(new(162, 95, 49));
        _ladderTopShader = _ladderMiddleShader = new SolidColorShader(new(229, 174, 96));
        _spikeStandaloneShader = _spikeLeftShader = _spikeMiddleShader = _spikeRightShader =
            new SolidColorShader(new(227, 92, 76));
    }

    private TerrainTileset(TextureCache2D textures, string relativeRoot, string tilesetId, float tileSize, TilesetManifest manifest)
    {
        _surfaceThickness = manifest.SurfaceThickness;
        _outerCornerSize = manifest.OuterCornerSize;
        _innerCornerSize = manifest.InnerCornerSize;
        _oneWayVisualHeight = manifest.OneWayVisualHeight;
        _spikeVisualHeight = manifest.SpikeVisualHeight > 0f ? manifest.SpikeVisualHeight : manifest.OneWayVisualHeight;
        _fillPeriod = manifest.FillPeriod > 0f ? manifest.FillPeriod : tileSize;
        Ensure.Positive(_surfaceThickness);
        Ensure.Positive(_outerCornerSize);
        Ensure.Positive(_innerCornerSize);
        Ensure.Positive(_oneWayVisualHeight);
        Ensure.Positive(_spikeVisualHeight);

        _fill = textures.Load(Path.Combine(relativeRoot, "fill.png"));
        var horizontal = new Vector2f(tileSize, _surfaceThickness);
        var vertical = new Vector2f(_surfaceThickness, tileSize);
        var left = ResolveOptional(textures, relativeRoot, Path.Combine("surfaces", "left.png"), Path.Combine("surfaces", "side.png"));
        var right = ResolveOptional(textures, relativeRoot, Path.Combine("surfaces", "right.png"), Path.Combine("surfaces", "side.png"));
        _topShader = Strip(textures, relativeRoot, Path.Combine("surfaces", "top.png"), horizontal);
        _topInsideShader = Strip(textures, relativeRoot, Path.Combine("surfaces", "top-inside.png"), horizontal);
        _bottomShader = Strip(textures, relativeRoot, Path.Combine("surfaces", "bottom.png"), horizontal);
        _leftShader = Strip(textures, relativeRoot, left, vertical);
        _rightShader = Strip(textures, relativeRoot, right, vertical);
        _leftGripShader = Strip(textures, relativeRoot, ResolveOptional(textures, relativeRoot, Path.Combine("surfaces", "left-grip.png"), left), vertical);
        _rightGripShader = Strip(textures, relativeRoot, ResolveOptional(textures, relativeRoot, Path.Combine("surfaces", "right-grip.png"), right), vertical);
        _outerCornerShader = Strip(textures, relativeRoot, Path.Combine("corners", "outer.png"), new Vector2f(_outerCornerSize));
        _innerCornerShader = Strip(textures, relativeRoot, Path.Combine("corners", "inner.png"), new Vector2f(_innerCornerSize));
        var spikeRoot = ResolveOptional(textures, relativeRoot, Path.Combine("hazards", "spikes", "standalone.png"), Path.Combine("one-way", "standalone.png")) ==
            Path.Combine("hazards", "spikes", "standalone.png") ? Path.Combine("hazards", "spikes") : "one-way";
        _oneWayStandaloneShader = Sprite(textures, relativeRoot, "one-way", "standalone");
        _oneWayLeftShader = Sprite(textures, relativeRoot, "one-way", "left");
        _oneWayMiddleShader = Sprite(textures, relativeRoot, "one-way", "middle");
        _oneWayRightShader = Sprite(textures, relativeRoot, "one-way", "right");
        _spikeStandaloneShader = Sprite(textures, relativeRoot, spikeRoot, "standalone");
        _spikeLeftShader = Sprite(textures, relativeRoot, spikeRoot, "left");
        _spikeMiddleShader = Sprite(textures, relativeRoot, spikeRoot, "middle");
        _spikeRightShader = Sprite(textures, relativeRoot, spikeRoot, "right");
        _ladderTopShader = new SpriteShader2D(textures.Load(LadderAssets.ResolvePath(textures, tilesetId, isTop: true)));
        _ladderMiddleShader = new SpriteShader2D(textures.Load(LadderAssets.ResolvePath(textures, tilesetId, isTop: false)));
    }

    public static TerrainTileset Load(TextureCache2D textures, string tilesetId, float tileSize)
    {
        Ensure.NotNull(textures);
        AssetId.Validate(tilesetId);
        Ensure.Positive(tileSize);
        if (AreaPalette.For(tilesetId) is { } palette) return new(palette);
        var relativeRoot = Path.Combine("environments", "tilesets", tilesetId);
        var manifestPath = Path.Combine(textures.ContentRoot, relativeRoot, "tileset.json");
        if (!File.Exists(manifestPath))
        {
            throw new FileNotFoundException("Tileset manifest was not found.", manifestPath);
        }

        var manifest = JsonSerializer.Deserialize<TilesetManifest>(File.ReadAllText(manifestPath), JsonProfiles.Web) ??
            throw new InvalidDataException($"Tileset manifest is empty: {manifestPath}");
        if (!string.Equals(manifest.Id, tilesetId, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Tileset manifest ID '{manifest.Id}' must match its folder '{tilesetId}': {manifestPath}");
        }
        Ensure.LessThanOrEqual(MathF.Abs(manifest.TileSize - tileSize), 0.001f);
        return new TerrainTileset(textures, relativeRoot, tilesetId, tileSize, manifest);
    }

    /// <summary>
    /// Fill repeats on a world-anchored grid, so separate fill rectangles line up with each other
    /// whatever their size. The world origin sits on the grid because level origins are tile aligned.
    /// </summary>
    public WorldObject2D CreateSolidFill(Rect2f bounds) => CreateFill(bounds, Color4b.White);

    /// <summary>The same fill, shaded: it lines up with the ground around it.</summary>
    public WorldObject2D CreateBackWall(Rect2f bounds) => CreateFill(bounds, BackWallShade);

    /// <summary>The ink line along one side of a back wall tile.</summary>
    public WorldObject2D CreateBackWallEdge(Rect2f tileBounds, TileSurface2D side) => CreateSurface(tileBounds, side, inside: true);

    private WorldObject2D CreateFill(Rect2f bounds, Color4b color) =>
        CreateVisual(bounds.Size, bounds.Center,
            Palette is { } p
                ? new SolidColorShader(color == Color4b.White ? p.Ground : Color4b.Lerp(p.Ground, Color4b.Black, .56f))
                : new TextureShader2D(_fill!, new Vector2f(_fillPeriod), imageOrigin: -bounds.Center, color: color));

    internal void AddDetails(List<WorldObject2D> visuals, Rect2f bounds, TileKind2D kind)
    {
        var size = bounds.Size.X;
        for (var i = -1; i <= 1; i += 2)
        {
            if (kind.IsLadder())
            {
                visuals.Add(CreateVisual(new(size * .12f, size), bounds.Center + new Vector2f(size * .36f * i, 0), _ladderTopShader));
                visuals.Add(CreateVisual(new(size * .64f, size * .1f), bounds.Center + new Vector2f(0, size * .25f * i), _ladderMiddleShader));
            }
            else
            {
                visuals.Add(new WorldObject2D(ConvexPolygon2D.Create([new(-size / 4, 0), new(size / 4, 0), new(0, size * .8f)]),
                    _spikeMiddleShader) { Position = bounds.Center + new Vector2f(i * size / 4, -size / 2) });
            }
        }
    }

    public WorldObject2D CreateLadder(Rect2f tileBounds, bool isTop) =>
        CreateVisual(tileBounds.Size, tileBounds.Center, isTop ? _ladderTopShader : _ladderMiddleShader);

    /// <summary>
    /// Grippable walls keep ordinary terrain art; only their side faces show handholds. A top that is <paramref name="inside"/>,
    /// with a back wall above it, has no grass.
    /// </summary>
    public WorldObject2D CreateSurface(Rect2f tileBounds, TileSurface2D surface, bool grippable = false, bool inside = false) =>
        surface switch
        {
            TileSurface2D.Top => CreateVisual(new Vector2f(tileBounds.Size.X, _surfaceThickness), new Vector2f(tileBounds.Center.X, tileBounds.Max.Y - _surfaceThickness / 2f), inside ? _topInsideShader : _topShader),
            TileSurface2D.Right => CreateVisual(new Vector2f(_surfaceThickness, tileBounds.Size.Y), new Vector2f(tileBounds.Max.X - _surfaceThickness / 2f, tileBounds.Center.Y), grippable ? _rightGripShader : _rightShader),
            TileSurface2D.Bottom => CreateVisual(new Vector2f(tileBounds.Size.X, _surfaceThickness), new Vector2f(tileBounds.Center.X, tileBounds.Min.Y + _surfaceThickness / 2f), _bottomShader),
            TileSurface2D.Left => CreateVisual(new Vector2f(_surfaceThickness, tileBounds.Size.Y), new Vector2f(tileBounds.Min.X + _surfaceThickness / 2f, tileBounds.Center.Y), grippable ? _leftGripShader : _leftShader),
            _ => throw Ensure.CreateInvalid("Create one surface visual at a time.", nameof(surface))
        };

    public WorldObject2D CreateCorner(Rect2f tileBounds, TileCorner2D corner)
    {
        var position = corner switch
        {
            TileCorner2D.OuterTopRight => tileBounds.Max - new Vector2f(_outerCornerSize / 2f).ToVector2f(),
            TileCorner2D.OuterBottomRight => new Vector2f(tileBounds.Max.X - _outerCornerSize / 2f, tileBounds.Min.Y + _outerCornerSize / 2f),
            TileCorner2D.OuterBottomLeft => tileBounds.Min + new Vector2f(_outerCornerSize / 2f).ToVector2f(),
            TileCorner2D.OuterTopLeft => new Vector2f(tileBounds.Min.X + _outerCornerSize / 2f, tileBounds.Max.Y - _outerCornerSize / 2f),
            TileCorner2D.InnerTopRight => tileBounds.Max,
            TileCorner2D.InnerBottomRight => new Vector2f(tileBounds.Max.X, tileBounds.Min.Y),
            TileCorner2D.InnerBottomLeft => tileBounds.Min,
            TileCorner2D.InnerTopLeft => new Vector2f(tileBounds.Min.X, tileBounds.Max.Y),
            _ => throw Ensure.CreateInvalid("Create one corner visual at a time.", nameof(corner))
        };
        var isOuter = corner <= TileCorner2D.OuterTopLeft;
        return CreateVisual(new Vector2f(isOuter ? _outerCornerSize : _innerCornerSize), position, isOuter ? _outerCornerShader : _innerCornerShader);
    }

    public WorldObject2D CreateOneWay(Rect2f tileBounds, OneWayTilePart part)
    {
        var shader = part switch
        {
            OneWayTilePart.Standalone => _oneWayStandaloneShader,
            OneWayTilePart.Left => _oneWayLeftShader,
            OneWayTilePart.Middle => _oneWayMiddleShader,
            OneWayTilePart.Right => _oneWayRightShader,
            _ => throw Ensure.CreateInvalid("Unknown one-way tile part.", nameof(part))
        };
        return CreateVisual(new Vector2f(tileBounds.Size.X, _oneWayVisualHeight), new Vector2f(tileBounds.Center.X, tileBounds.Max.Y - _oneWayVisualHeight / 2f), shader);
    }

    public WorldObject2D CreateSpikes(Rect2f tileBounds, SpikeTilePart part)
    {
        var shader = part switch
        {
            SpikeTilePart.Standalone => _spikeStandaloneShader,
            SpikeTilePart.Left => _spikeLeftShader,
            SpikeTilePart.Middle => _spikeMiddleShader,
            SpikeTilePart.Right => _spikeRightShader,
            _ => throw Ensure.CreateInvalid("Unknown spike tile part.", nameof(part))
        };
        return CreateVisual(
            new Vector2f(tileBounds.Size.X, _spikeVisualHeight),
            new Vector2f(tileBounds.Center.X, tileBounds.Min.Y + _spikeVisualHeight / 2f),
            shader);
    }

    private static WorldObject2D CreateVisual(Vector2f size, Vector2f position, IShader2D shader)
    {
        var visual = new WorldObject2D(AxisAlignedRectangle2D.FromSize(size), shader)
        {
            Position = position
        };
        return visual;
    }

    /// <summary>A clamped strip whose image fills its visual exactly, upright.</summary>
    private static TextureShader2D Strip(TextureCache2D textures, string relativeRoot, string fileName, Vector2f logicalSize) =>
        new(textures.Load(Path.Combine(relativeRoot, fileName)), logicalSize,
            Microsoft.Xna.Framework.Graphics.TextureAddressMode.Clamp, Microsoft.Xna.Framework.Graphics.TextureAddressMode.Clamp,
            imageOrigin: new Vector2f(-logicalSize.X / 2f, logicalSize.Y / 2f));

    private static string ResolveOptional(TextureCache2D textures, string relativeRoot, string preferred, string fallback) =>
        File.Exists(Path.Combine(textures.ContentRoot, relativeRoot, preferred)) ? preferred : fallback;

    private static SpriteShader2D Sprite(TextureCache2D textures, string relativeRoot, string stripRoot, string part) =>
        new(textures.Load(Path.Combine(relativeRoot, stripRoot, $"{part}.png")));

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1812:Avoid uninstantiated internal classes",
        Justification = "System.Text.Json creates manifest objects through reflection.")]
    private sealed class TilesetManifest
    {
        public string Id { get; init; } = string.Empty;
        public float TileSize { get; init; }
        public float SurfaceThickness { get; init; }
        public float OuterCornerSize { get; init; }
        public float InnerCornerSize { get; init; }
        public float OneWayVisualHeight { get; init; }
        public float SpikeVisualHeight { get; init; }
        /// <summary>World size of one repeat of fill.png; defaults to one tile.</summary>
        public float FillPeriod { get; init; }
    }
}

internal sealed class TerrainTilesetResolver(Func<int, int, TerrainTileset> resolve)
{
    private readonly Func<int, int, TerrainTileset> _resolve = Ensure.RequireNotNull(resolve);

    public TerrainTileset GetTileset(int tileX, int tileY)
    {
        return Ensure.RequireNotNull(_resolve(tileX, tileY), message: "The terrain tileset resolver returned no tileset.");
    }

    public bool UsesSameTileset(int firstTileX, int firstTileY, int secondTileX, int secondTileY)
    {
        return ReferenceEquals(GetTileset(firstTileX, firstTileY), GetTileset(secondTileX, secondTileY));
    }
}
