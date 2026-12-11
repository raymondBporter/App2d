using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Json;
using App2d.Core.Physics;
using App2d.Core.Physics.Motion;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Core.Objects;

/// <summary>One filled or outlined shape of an object, in the object's own axes. A shape that collides is part of the object's body.</summary>
public sealed record ObjectShape2D
{
    public required Shape2D Shape { get; init; }
    /// <summary>Key of a shared <see cref="RenderMaterial2D"/> in the resource catalog.</summary>
    public string? MaterialKey { get; init; }
    /// <summary>Paint authored directly in the object file.</summary>
    [JsonInclude, JsonPropertyName("material")]
    internal RenderMaterial2D? InlineMaterial { get; init; }
    internal RenderMaterial2D? CatalogMaterial { get; init; }
    /// <summary>The paint used at runtime. Assigning it authors an inline material.</summary>
    [JsonIgnore]
    public RenderMaterial2D? Material { get => CatalogMaterial ?? InlineMaterial; init => InlineMaterial = value; }
    /// <summary>The fill colour, as "#rrggbb", when <see cref="Material"/> is omitted.</summary>
    public string? Fill { get; init; }
    /// <summary>A line drawn round the shape, or null for none, when <see cref="Material"/> is omitted.</summary>
    public RenderOutline2D? Outline { get; init; }
    public bool Collides { get; init; } = true;

    public RenderMaterial2D ResolvedMaterial()
    {
        if (MaterialKey is { } key && CatalogMaterial is null)
            throw new InvalidOperationException($"Render material '{key}' must be resolved before drawing.");
        return Material ?? new RenderMaterial2D { Fill = Fill ?? "#b8bdc5", Outline = Outline };
    }
}

/// <summary>
/// A thing placed in a level, such as a lift or a crate: one or more filled shapes, and optionally a physics body, a surface
/// that is solid from one side only, and a path it moves along. It is stored as one JSON file beside the level.
/// </summary>
public sealed record ObjectAsset2D
{
    public const string FormatId = "app2d-object";
    public const int CurrentVersion = 1;

    public string Format { get; init; } = FormatId;
    public int Version { get; init; } = CurrentVersion;
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public IReadOnlyList<ObjectShape2D> Shapes { get; init; } = [];
    public PhysicsBodySettings2D? Physics { get; init; }
    public ObjectSurface2D? Surface { get; init; }
    public CurveMotionDefinition2D? Motion { get; init; }

    /// <summary>Checks the object as read from a file. Anything wrong with its contents is reported as invalid data.</summary>
    public void Validate()
    {
        if (Format != FormatId || Version != CurrentVersion) throw new InvalidDataException($"'{Id}' is not an {FormatId} file of version {CurrentVersion}.");
        if (string.IsNullOrWhiteSpace(Id)) throw new InvalidDataException("An object needs an id.");
        if (Shapes is null || Shapes.Count == 0) throw new InvalidDataException($"Object '{Id}' needs at least one shape.");
        foreach (var item in Shapes)
        {
            if (item?.Shape is null) throw new InvalidDataException($"Object '{Id}' has a shape entry with no shape.");
            item.Shape.Validate();
            if (!ShapeBounds2D.Calculate(item.Shape).IsFinite) throw new InvalidDataException($"Object '{Id}' needs shapes of finite size.");
            if (item.MaterialKey is not null && string.IsNullOrWhiteSpace(item.MaterialKey))
                throw new InvalidDataException($"Object '{Id}' has an empty render material key.");
            if (item.MaterialKey is null) item.ResolvedMaterial().Validate();
            else item.Material?.Validate();
        }
        Physics?.Validate();
        Surface?.Validate();
        Motion?.Validate();
        if (Physics is not null) CollisionShape();
    }

    /// <summary>The shape the object's body collides as: its one colliding shape, or all of them together.</summary>
    public Shape2D CollisionShape()
    {
        var shapes = Shapes.Where(s => s.Collides).Select(s => s.Shape).ToList();
        return shapes.Count switch
        {
            0 => throw new InvalidDataException($"Object '{Id}' has a body but no shape that collides."),
            1 => shapes[0],
            _ => CompositeShape2D.Create(shapes.SelectMany(shape => shape switch
            {
                ConvexShape2D convex => [convex],
                CompositeShape2D composite => composite.Parts.ToArray().Cast<ConvexShape2D>(),
                _ => throw new InvalidDataException($"Object '{Id}' has several colliding shapes; each must be convex."),
            })),
        };
    }

    /// <summary>The rectangle around everything the object draws.</summary>
    public Rectangle2D Bounds()
    {
        var bounds = ShapeBounds2D.Calculate(Shapes[0].Shape);
        var (min, max) = (bounds.Min, bounds.Max);
        foreach (var item in Shapes.Skip(1))
        {
            bounds = ShapeBounds2D.Calculate(item.Shape);
            (min, max) = (Vector2f.Min(min, bounds.Min), Vector2f.Max(max, bounds.Max));
        }
        return Rectangle2D.Create(min, max);
    }

    /// <summary>The shape to pick and outline the object by: its body when it has one, otherwise its bounds.</summary>
    public Shape2D Outline() => Physics is not null ? CollisionShape() : Bounds();

    public string ToJson() => JsonSerializer.Serialize(this, JsonProfiles.Objects);

    public static ObjectAsset2D FromJson(string json)
    {
        var asset = JsonSerializer.Deserialize<ObjectAsset2D>(json, JsonProfiles.Objects) ?? throw new InvalidDataException("The object file is empty.");
        asset.Validate();
        return asset;
    }

    public static ObjectAsset2D Load(string path) => FromJson(File.ReadAllText(path));

    public void Save(string path)
    {
        Validate();
        File.WriteAllText(path, ToJson());
    }
}

/// <summary>One shape of an object as it is drawn: its shader, outline and bounds, read once. The outline's width is in the object's units.</summary>
public readonly record struct ObjectPaint2D(Shape2D Shape, Rect2f Bounds, IShader2D? Fill, Color4b? Outline, float OutlineWidth);

/// <summary>Draws an object: its shapes in order, each filled and then outlined, in the visual's own axes.</summary>
public sealed class ObjectShader2D(ObjectAsset2D asset) : IShader2D
{
    public ObjectAsset2D Asset { get; } = asset;

    public ImmutableArray<ObjectPaint2D> Paints { get; } = [.. asset.Shapes.Select(static item =>
    {
        var material = item.ResolvedMaterial();
        var edge = material.Edge;
        return new ObjectPaint2D(item.Shape, ShapeBounds2D.Calculate(item.Shape), material.ToShader(), edge?.Color, edge?.Width ?? 0);
    })];

    public Color4b BaseColor => Color4b.White;
}
