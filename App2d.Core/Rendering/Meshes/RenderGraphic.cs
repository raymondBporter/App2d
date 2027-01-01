using App2d.Core.Geometry;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace App2d.Core.Rendering;

/// <summary>Frame-varying inputs supplied when painting a <see cref="RenderGraphic"/>.</summary>
public readonly record struct RenderContext(float Time = 0, string? State = null)
{
    public RenderContext WithState(string? state) => new(Time, state);
}

/// <summary>Paints procedural or animated 2D/3D artwork into <paramref name="mesh"/> at <paramref name="placement"/> and <paramref name="layer"/>.</summary>
public delegate void GraphicPaintAction(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context);

/// <summary>
/// A self-contained visual definition in local coordinates: 2D shapes, stroked curves and paths, 2D extrusions, shaded 3D solids,
/// composite groups, or dynamic/state-driven artwork. Can be drawn standalone in the world or UI, or mounted onto a skeleton bone.
/// </summary>
public abstract record RenderGraphic : IValidatable
{
    public static RenderGraphic Empty { get; } = new EmptyGraphic();

    private static int _meshCacheBakeCount;
    internal static int MeshCacheBakeCount => Volatile.Read(ref _meshCacheBakeCount);

    private GraphicMeshCache _meshCache;

    public virtual string? Name { get; init; }
    public virtual bool IsEmpty => false;
    public virtual bool HasVertexEffects => false;
    internal virtual bool IsCacheable => false;
    public abstract Rect2f Bounds { get; }

    /// <summary>Whether this graphic draws <paramref name="state"/> differently from any other. Hiding is not the graphic's business.</summary>
    public virtual bool HasState(string state) => false;

    public abstract void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default);

    internal virtual void PaintUncached(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context) =>
        Paint(mesh, placement, layer, in context);

    protected void PaintCachedOrLive(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context)
    {
        var sx = placement.XAxis.Length();
        var sy = placement.YAxis.Length();
        if (sx > 1e-6f && MathF.Abs(sx - sy) <= 1e-3f * MathF.Max(1f, sx))
        {
            var vertices = _meshCache.GetOrBake(this, mesh.PixelsPerUnit, sx);
            mesh.AddCached(vertices, placement, layer, 1f / sx);
            return;
        }
        PaintUncached(mesh, placement, layer, in context);
    }

    /// <summary>
    /// Lock-free, copy-on-write local mesh cache for static flat 2D graphics. Excluded from record equality.
    /// </summary>
    private struct GraphicMeshCache : IEquatable<GraphicMeshCache>
    {
        private const int MaxEntries = 8;
        private sealed record CachedEntry(float PixelsPerUnit, float Scale, CachedGraphicVertex[] Vertices);

        [ThreadStatic]
        private static LayeredMesh? _bakeScratch;

        private CachedEntry[]? _entries;

        public CachedGraphicVertex[] GetOrBake(RenderGraphic owner, float ppu, float scale)
        {
            var entries = Volatile.Read(ref _entries);
            if (entries is not null)
            {
                for (var i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    if (Matches(entry, ppu, scale)) return entry.Vertices;
                }
            }

            var scratch = _bakeScratch ??= new(1024);
            scratch.Clear();
            scratch.PixelsPerUnit = ppu;
            owner.PaintUncached(scratch, new Frame3D(Vector3f.Zero, Vector3f.UnitX * scale, Vector3f.UnitY * scale, Vector3f.UnitZ * scale), 0f, default);
            var source = scratch.Vertices;
            var baked = new CachedGraphicVertex[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                ref readonly var v = ref source[i];
                baked[i] = new(v.Position.X, v.Position.Y, v.Layer, v.Color);
            }

            Interlocked.Increment(ref _meshCacheBakeCount);
            var added = new CachedEntry(ppu, scale, baked);
            CachedEntry[] updated;
            if (entries is null)
            {
                updated = [added];
            }
            else if (entries.Length < MaxEntries)
            {
                updated = new CachedEntry[entries.Length + 1];
                entries.CopyTo(updated, 0);
                updated[^1] = added;
            }
            else
            {
                updated = new CachedEntry[MaxEntries];
                Array.Copy(entries, 1, updated, 0, MaxEntries - 1);
                updated[^1] = added;
            }
            Volatile.Write(ref _entries, updated);
            return baked;
        }

        private static bool Matches(CachedEntry entry, float ppu, float scale)
        {
            if (MathF.Abs(scale - entry.Scale) > 1e-3f) return false;
            return ppu <= 0f
                ? entry.PixelsPerUnit <= 0f
                : entry.PixelsPerUnit > 0f && MathF.Abs(ppu - entry.PixelsPerUnit) <= entry.PixelsPerUnit * 0.15f;
        }

        public readonly bool Equals(GraphicMeshCache other) => true;
        public override readonly bool Equals(object? obj) => obj is GraphicMeshCache;
        public override readonly int GetHashCode() => 0;
    }

    /// <summary>Tests mounted artwork against a view in the character's coordinates before building its triangles.</summary>
    internal bool MayDrawIn(Frame3D frame, Rect2f view)
    {
        var ink = 0f;
        var depth = 0f;
        switch (this)
        {
            case GroupGraphic group:
                foreach (var item in group.Items.AsSpan())
                    if (item.MayDrawIn(frame, view)) return true;
                return false;
            case TransformedGraphic placed:
                return placed.Inner.MayDrawIn(Place(frame, placed.Transform), view);
            case ShapeGraphic shape:
                ink = (shape.Material.Outline?.Width ?? 0) * .5f;
                depth = shape.Thickness * .5f;
                break;
            case PathGraphic path:
                ink = (path.Material.StrokeWidth ?? 0) * .5f + (path.Material.Outline?.Width ?? 0);
                break;
            case SolidGraphic solid:
                ink = (solid.Material.Outline?.Width ?? 0) * .5f;
                if (frame.ZAxis.XY != Vector2f.Zero)
                {
                    var vertices = solid.Mesh.Vertices;
                    for (var i = 0; i < vertices.Count; i++)
                        depth = MathF.Max(depth, MathF.Abs(vertices[i].Z));
                }
                break;
            case DynamicGraphic when frame.ZAxis.XY == Vector2f.Zero:
                break;
            default:
                return true;
        }

        // Project the local box including relief on tilted mounts. Ink is applied after placement.
        var bounds = Bounds;
        if (!bounds.IsFinite) return true;
        var center = frame.TransformPoint(new(bounds.Center, 0)).XY;
        var half = Vector2f.Abs(frame.XAxis.XY) * bounds.HalfSize.X +
            Vector2f.Abs(frame.YAxis.XY) * bounds.HalfSize.Y +
            Vector2f.Abs(frame.ZAxis.XY) * depth + new Vector2f(ink);
        return view.Intersects(Rect2f.Create(center - half, center + half));
    }

    /// <summary>Appends representative 2D outline points for planar height and extent queries.</summary>
    public virtual void TraceOutline(Frame2D placement, List<Vector2f> points)
    {
        var b = Bounds;
        if (!b.IsFinite) return;
        points.Add(placement.TransformPoint(b.Min));
        points.Add(placement.TransformPoint(new(b.Max.X, b.Min.Y)));
        points.Add(placement.TransformPoint(b.Max));
        points.Add(placement.TransformPoint(new(b.Min.X, b.Max.Y)));
    }

    public abstract void Validate();

    /// <summary>Re-colors or re-styles materials and render effects without altering geometry.</summary>
    public virtual RenderGraphic MapStyle(
        Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
        Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) => this;

    /// <summary>Appends human-readable piece descriptions and materials for editor inspection.</summary>
    public virtual void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into) { }

    /// <summary>Applies a local 2D similarity transform (scaling extrusion/solid depth uniformly) and/or layer offset.</summary>
    public RenderGraphic Transformed(Similarity2D transform, float layerOffset = 0)
    {
        transform.Validate();
        Ensure.Finite(layerOffset);
        if (IsEmpty || (transform == Similarity2D.Identity && layerOffset == 0)) return this;
        if (this is TransformedGraphic existing)
        {
            var combined = existing.Transform.Then(transform);
            var totalLayer = existing.LayerOffset + layerOffset;
            return combined == Similarity2D.Identity && totalLayer == 0
                ? existing.Inner
                : new TransformedGraphic(existing.Inner, combined, totalLayer) { Name = Name ?? existing.Name };
        }
        return new TransformedGraphic(this, transform, layerOffset) { Name = Name };
    }

    public RenderGraphic WithLayerOffset(float layerOffset) => Transformed(Similarity2D.Identity, layerOffset);

    /// <summary>Embeds a 2D similarity transform in 3D, scaling Z uniformly and preserving +Z direction under X reflection.</summary>
    public static Frame3D Place(Frame3D parent, Similarity2D local)
    {
        if (local == Similarity2D.Identity) return parent;
        var frame = new Frame3D(new(local.Translation, 0), new(local.XAxis, 0), new(local.YAxis, 0), Vector3f.UnitZ * local.Scale);
        return frame.Then(parent);
    }

    public static Frame2D Place(Frame2D parent, Similarity2D local) =>
        local == Similarity2D.Identity ? parent : local.ToFrame().Then(parent);

    // --- Factory builders ---

    /// <summary>A 2D shape filled and/or outlined, optionally carrying surface effects (when flat) or extruded into a 3D solid.</summary>
    public static RenderGraphic Shape(
        Shape2D shape,
        RenderMaterial2D material,
        float layer = 0,
        float thickness = 0,
        ImmutableArray<RenderEffect2D> effects = default,
        string? name = null) =>
        new ShapeGraphic(shape, material, layer, thickness, effects.IsDefault ? [] : effects) { Name = name };

    /// <summary>A 2D shape extruded along local Z into a shaded, silhouette-inked 3D solid.</summary>
    public static RenderGraphic Extrude(
        Shape2D shape,
        RenderMaterial2D material,
        float thickness,
        float layer = 0,
        string? name = null) =>
        Shape(shape, material, layer, Ensure.Positive(thickness), name: name);

    /// <summary>A stroked polyline in local XY.</summary>
    public static RenderGraphic Path(
        ImmutableArray<Vector2f> points,
        RenderMaterial2D material,
        float layer = 0,
        bool closed = false,
        string? name = null) =>
        new PathGraphic(points, material, layer, closed) { Name = name };

    /// <summary>A shaded, crease- and silhouette-inked 3D triangle mesh in local XYZ.</summary>
    public static RenderGraphic Solid(
        IndexedMesh3D solid,
        RenderMaterial2D material,
        float layer = 0,
        string? name = null) =>
        new SolidGraphic(solid, material, layer) { Name = name };

    /// <summary>Combines multiple graphics into a single composite graphic.</summary>
    [OverloadResolutionPriority(1)]
    public static RenderGraphic Group(params ReadOnlySpan<RenderGraphic> items)
    {
        var flat = new List<RenderGraphic>(items.Length);
        Flatten(items, flat);
        return flat.Count switch
        {
            0 => Empty,
            1 => flat[0],
            _ => new GroupGraphic([.. flat])
        };
    }

    public static RenderGraphic Group(ImmutableArray<RenderGraphic> items) =>
        items.IsDefaultOrEmpty ? Empty : Group(items.AsSpan());

    /// <summary>Procedural or animated artwork evaluated directly into the mesh at paint time with zero allocations.</summary>
    public static RenderGraphic Dynamic(
        Rect2f bounds,
        GraphicPaintAction paint,
        Func<string, bool>? hasState = null,
        string? name = null) =>
        new DynamicGraphic(bounds, paint, hasState) { Name = name };

    // --- Immediate painting primitives for Dynamic graphics and custom painters ---

    public static void PaintShape(
        LayeredMesh mesh,
        Shape2D shape,
        Frame3D placement,
        RenderMaterial2D material,
        float layer = 0,
        ImmutableArray<RenderEffect2D> effects = default,
        float time = 0)
    {
        var previous = mesh.Layer;
        mesh.Layer = layer;
        ShapePainter2D.Paint(mesh, shape, material, placement, effects, time);
        mesh.Layer = previous;
    }

    public static void PaintStroke(
        LayeredMesh mesh,
        ReadOnlySpan<Vector2f> localPoints,
        Frame3D placement,
        RenderMaterial2D material,
        float layer = 0,
        bool closed = false)
    {
        if (localPoints.Length < 2) return;
        var previous = mesh.Layer;
        mesh.Layer = layer;
        Span<Vector3f> placed = localPoints.Length <= 64 ? stackalloc Vector3f[localPoints.Length] : new Vector3f[localPoints.Length];
        for (var i = 0; i < localPoints.Length; i++) placed[i] = placement.TransformPoint(new(localPoints[i], 0));
        Stroke(mesh, placed, material, placement.YAxis, closed);
        mesh.Layer = previous;
    }

    public static void PaintSolid(
        LayeredMesh mesh,
        IndexedMesh3D solid,
        Frame3D placement,
        RenderMaterial2D material,
        float layer = 0,
        ReadOnlySpan<Vector3f> localVertices = default)
    {
        var previous = mesh.Layer;
        mesh.Layer = layer;
        var edge = material.Edge;
        mesh.Solid(solid, placement, material.FillColor, edge?.Color, edge?.Width ?? 0, DirectionalLight3D.Props,
            localVertices: localVertices, gradientEnd: material.GradientEndColor);
        mesh.Layer = previous;
    }

    /// <summary>Fills a local convex polygon fan directly with zero allocations.</summary>
    public static void PaintConvexPolygon(
        LayeredMesh mesh,
        ReadOnlySpan<Vector2f> points,
        Frame3D placement,
        Color4b color,
        float layer = 0)
    {
        if (points.Length < 3) return;
        var previous = mesh.Layer;
        mesh.Layer = layer;
        var p0 = placement.TransformPoint(new(points[0], 0f));
        for (var i = 1; i + 1 < points.Length; i++)
        {
            mesh.Triangle(p0, placement.TransformPoint(new(points[i], 0f)), placement.TransformPoint(new(points[i + 1], 0f)), color);
        }
        mesh.Layer = previous;
    }

    /// <summary>Fills an axis-aligned local ellipse directly from the precomputed unit circle with zero allocations.</summary>
    public static void PaintEllipse(
        LayeredMesh mesh,
        Vector2f center,
        Vector2f radii,
        Frame3D placement,
        Color4b color,
        float layer = 0,
        int segments = 24)
    {
        if (radii.X <= 0 || radii.Y <= 0) return;
        var previous = mesh.Layer;
        mesh.Layer = layer;
        var stride = VertexGenerator2D.UnitCircleSegments / segments;
        var circle = VertexGenerator2D.UnitCircle;
        var origin = placement.TransformPoint(new(center, 0));
        var previousRim = placement.TransformPoint(new(center + circle[0] * radii, 0));
        for (var i = 1; i <= segments; i++)
        {
            var dir = stride * i <= VertexGenerator2D.UnitCircleSegments && VertexGenerator2D.UnitCircleSegments % segments == 0
                ? circle[stride * i]
                : Vector2f.FromAngle(i * MathF.Tau / segments);
            var nextRim = placement.TransformPoint(new(center + dir * radii, 0));
            mesh.Triangle(origin, previousRim, nextRim, color);
            previousRim = nextRim;
        }
        mesh.Layer = previous;
    }

    /// <summary>Strokes a local quadratic Bezier curve directly on the stack with zero allocations.</summary>
    public static void PaintQuadraticBezier(
        LayeredMesh mesh,
        Vector2f start,
        Vector2f control,
        Vector2f end,
        Frame3D placement,
        RenderMaterial2D material,
        float layer = 0,
        int segments = 16)
    {
        Ensure.Positive(segments);
        var count = segments + 1;
        Span<Vector2f> points = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
        points[0] = start;
        for (var i = 1; i < segments; i++)
        {
            var t = (float)i / segments;
            var u = 1f - t;
            points[i] = start * (u * u) + control * (2f * u * t) + end * (t * t);
        }
        points[segments] = end;
        PaintStroke(mesh, points, placement, material, layer);
    }

    private static void Stroke(LayeredMesh mesh, ReadOnlySpan<Vector3f> points, RenderMaterial2D material, Vector3f localUp, bool closed)
    {
        var width = material.StrokeWidth ?? 0;
        if (material.Edge is { } edge) mesh.Polyline(points, width + edge.Width * 2, edge.Color, closed);
        if (material.FillColor is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Polyline(points, width, ink, closed);
            mesh.ApplyGradient(first, material, ink, localUp);
        }
    }

    private static void Flatten(ReadOnlySpan<RenderGraphic> items, List<RenderGraphic> into)
    {
        foreach (var item in items)
        {
            Ensure.NotNull(item);
            if (item.IsEmpty) continue;
            if (item is GroupGraphic group && group.Name is null) Flatten(group.Items.AsSpan(), into);
            else into.Add(item);
        }
    }

    private sealed record EmptyGraphic : RenderGraphic
    {
        public override bool IsEmpty => true;
        public override Rect2f Bounds => default;
        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default) { }
        public override void TraceOutline(Frame2D placement, List<Vector2f> points) { }
        public override void Validate() { }
    }

    internal sealed record ShapeGraphic(
        Shape2D Geometry,
        RenderMaterial2D Material,
        float Layer,
        float Thickness,
        ImmutableArray<RenderEffect2D> Effects) : RenderGraphic
    {
        private Derived<IndexedMesh3D> _extruded;
        private Derived<Rect2f> _bounds;

        // Get-only: the kept bounds and extrusion are worked out from these, so `with` must not be able to change them.
        public Shape2D Geometry { get; } = Geometry;
        public float Thickness { get; } = Thickness;

        public IndexedMesh3D? ExtrudedSolid => Thickness <= 0 ? null : _extruded.TryGet(out var solid) ? solid : _extruded.Set(MeshGenerators3D.Extrude(Geometry, Thickness));
        public override bool HasVertexEffects => HasAnyVertexEffect(Effects);
        internal override bool IsCacheable => Thickness <= 0f && !HasVertexEffects;
        public override Rect2f Bounds => _bounds.TryGet(out var bounds) ? bounds : _bounds.Set(ShapeBounds2D.Calculate(Geometry));

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default)
        {
            if (IsCacheable)
            {
                PaintCachedOrLive(mesh, placement, layer, in context);
                return;
            }
            PaintUncached(mesh, placement, layer, in context);
        }

        internal override void PaintUncached(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context)
        {
            if (ExtrudedSolid is { } extrusion)
            {
                Ensure.ThrowIf(!Effects.IsDefaultOrEmpty, "Render effects require a flat surface.");
                PaintSolid(mesh, extrusion, placement, Material, layer + Layer);
                return;
            }
            PaintShape(mesh, Geometry, placement, Material, layer + Layer, Effects, context.Time);
        }

        public override void TraceOutline(Frame2D placement, List<Vector2f> points)
        {
            var count = Geometry.GetOutlineVertCount(ShapePainter2D.RoundSegments);
            Span<Vector2f> buffer = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
            foreach (var vertex in Geometry.GetOutlineVerts(buffer, ShapePainter2D.RoundSegments))
                points.Add(placement.TransformPoint(vertex));
        }

        public override RenderGraphic MapStyle(
            Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
            Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) =>
            new ShapeGraphic(
                Geometry,
                mapMaterial(Material),
                Layer,
                Thickness,
                mapEffect is null || Effects.IsDefaultOrEmpty ? Effects : [.. Effects.Select(mapEffect)])
            { Name = Name };

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into)
        {
            var kind = Thickness > 0 ? $"2D {Geometry.Kind} extruded {Thickness:0.###}" : $"2D {Geometry.Kind} (flat)";
            into.Add(($"{Name ?? "shape"}: {kind} @ layer {Layer:0.###}", Material));
        }

        public override void Validate()
        {
            Ensure.NotNull(Geometry);
            Geometry.Validate();
            Ensure.NotNull(Material);
            Material.Validate();
            Ensure.Finite(Layer);
            Ensure.NonNegative(Thickness, nameof(Thickness));
            Ensure.ThrowIf(Thickness > 0 && !Effects.IsDefaultOrEmpty, "Render effects require a flat surface.");
            foreach (var effect in Effects.AsSpan()) Ensure.RequireNotNull(effect).Validate();
        }
    }

    internal sealed record PathGraphic(
        ImmutableArray<Vector2f> Points,
        RenderMaterial2D Material,
        float Layer,
        bool Closed) : RenderGraphic
    {
        private Derived<Rect2f> _bounds;

        // Get-only: the kept bounds are worked out from the points and the stroke width.
        public ImmutableArray<Vector2f> Points { get; } = Points;
        public RenderMaterial2D Material { get; } = Material;

        internal override bool IsCacheable => true;

        public override Rect2f Bounds => _bounds.TryGet(out var bounds) ? bounds : _bounds.Set(Rect2f.FromPoints(Points.AsSpan(), (Material.StrokeWidth ?? 0f) * .5f));

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default) =>
            PaintCachedOrLive(mesh, placement, layer, in context);

        internal override void PaintUncached(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context) =>
            PaintStroke(mesh, Points.AsSpan(), placement, Material, layer + Layer, Closed);

        public override void TraceOutline(Frame2D placement, List<Vector2f> points)
        {
            foreach (var point in Points) points.Add(placement.TransformPoint(point));
        }

        public override RenderGraphic MapStyle(
            Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
            Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) =>
            new PathGraphic(Points, mapMaterial(Material), Layer, Closed) { Name = Name };

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into) =>
            into.Add(($"{Name ?? "path"}: Path ({Points.Length} pts) @ layer {Layer:0.###}", Material));

        public override void Validate()
        {
            Ensure.ThrowIf(Points.IsDefault || Points.Length < 2, $"Path graphic '{Name ?? "path"}' needs at least two points.");
            foreach (var p in Points) Ensure.Finite(p);
            Ensure.NotNull(Material);
            Material.Validate();
            Ensure.Finite(Layer);
        }
    }

    internal sealed record SolidGraphic(
        IndexedMesh3D Mesh,
        RenderMaterial2D Material,
        float Layer) : RenderGraphic
    {
        private Derived<Rect2f> _bounds;

        // Get-only: the kept bounds are worked out from the mesh.
        public IndexedMesh3D Mesh { get; } = Mesh;

        public override Rect2f Bounds => _bounds.TryGet(out var bounds) ? bounds : _bounds.Set(Rect2f.FromProjectedXY(Mesh.Vertices));

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default) =>
            PaintSolid(mesh, Mesh, placement, Material, layer + Layer);

        public override RenderGraphic MapStyle(
            Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
            Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) =>
            this with { Material = mapMaterial(Material) };

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into) =>
            into.Add(($"{Name ?? "solid"}: 3D Mesh ({Mesh.FaceCount} tris) @ layer {Layer:0.###}", Material));

        public override void Validate()
        {
            Ensure.NotNull(Mesh);
            Mesh.Validate();
            Ensure.NotNull(Material);
            Material.Validate();
            Ensure.Finite(Layer);
        }
    }

    internal sealed record GroupGraphic(ImmutableArray<RenderGraphic> Items) : RenderGraphic
    {
        private Derived<Rect2f> _bounds;

        // Get-only: everything kept here is worked out from the items.
        public ImmutableArray<RenderGraphic> Items { get; } = Items;

        public override bool HasVertexEffects { get; } = Items.Any(static item => item.HasVertexEffects);
        internal override bool IsCacheable { get; } = Items.All(static item => item.IsCacheable);
        public override Rect2f Bounds => _bounds.TryGet(out var bounds) ? bounds : _bounds.Set(CalculateBounds());

        private Rect2f CalculateBounds()
        {
            Rect2f? acc = null;
            foreach (var item in Items)
            {
                var b = item.Bounds;
                if (!b.IsFinite) continue;
                acc = acc is { } current ? Rect2f.UnionUnchecked(current, b) : b;
            }
            return acc?.Validated() ?? default;
        }

        public override bool HasState(string state)
        {
            foreach (var item in Items)
                if (item.HasState(state)) return true;
            return false;
        }

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default)
        {
            if (IsCacheable)
            {
                PaintCachedOrLive(mesh, placement, layer, in context);
                return;
            }
            foreach (var item in Items) item.Paint(mesh, placement, layer, in context);
        }

        internal override void PaintUncached(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context)
        {
            foreach (var item in Items) item.PaintUncached(mesh, placement, layer, in context);
        }

        public override void TraceOutline(Frame2D placement, List<Vector2f> points)
        {
            foreach (var item in Items) item.TraceOutline(placement, points);
        }

        public override RenderGraphic MapStyle(
            Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
            Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) =>
            new GroupGraphic([.. Items.Select(item => item.MapStyle(mapMaterial, mapEffect))]) { Name = Name };

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into)
        {
            foreach (var item in Items) item.CollectSummary(into);
        }

        public override void Validate()
        {
            Ensure.ThrowIf(Items.IsDefaultOrEmpty, "A graphic group needs at least one item.");
            foreach (var item in Items) Ensure.RequireNotNull(item).Validate();
        }
    }

    internal sealed record TransformedGraphic(
        RenderGraphic Inner,
        Similarity2D Transform,
        float LayerOffset) : RenderGraphic
    {
        private Derived<Rect2f> _bounds;

        // Get-only: the kept bounds are worked out from the inner graphic and the transform.
        public RenderGraphic Inner { get; } = Inner;
        public Similarity2D Transform { get; } = Transform;

        public override bool HasVertexEffects => Inner.HasVertexEffects;
        internal override bool IsCacheable => Inner.IsCacheable;
        public override Rect2f Bounds => _bounds.TryGet(out var bounds) ? bounds : _bounds.Set(Inner.Bounds.IsFinite ? Inner.Bounds.TransformedBy(Transform.ToMatrix()) : default);

        public override bool HasState(string state) => Inner.HasState(state);

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default)
        {
            if (IsCacheable)
            {
                PaintCachedOrLive(mesh, placement, layer, in context);
                return;
            }
            PaintUncached(mesh, placement, layer, in context);
        }

        internal override void PaintUncached(LayeredMesh mesh, Frame3D placement, float layer, in RenderContext context) =>
            Inner.PaintUncached(mesh, Place(placement, Transform), layer + LayerOffset, in context);

        public override void TraceOutline(Frame2D placement, List<Vector2f> points) =>
            Inner.TraceOutline(Place(placement, Transform), points);

        public override RenderGraphic MapStyle(
            Func<RenderMaterial2D, RenderMaterial2D> mapMaterial,
            Func<RenderEffect2D, RenderEffect2D>? mapEffect = null) =>
            new TransformedGraphic(Inner.MapStyle(mapMaterial, mapEffect), Transform, LayerOffset) { Name = Name };

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into) =>
            Inner.CollectSummary(into);

        public override void Validate()
        {
            Ensure.NotNull(Inner);
            Inner.Validate();
            Transform.Validate();
            Ensure.Finite(LayerOffset);
        }
    }

    internal sealed record DynamicGraphic(
        Rect2f LocalBounds,
        GraphicPaintAction Painter,
        Func<string, bool>? StateCheck) : RenderGraphic
    {
        public override Rect2f Bounds => LocalBounds;

        public override bool HasState(string state) => StateCheck?.Invoke(state) ?? false;

        public override void Paint(LayeredMesh mesh, Frame3D placement, float layer = 0, in RenderContext context = default) =>
            Painter(mesh, placement, layer, in context);

        public override void CollectSummary(List<(string Label, RenderMaterial2D? Material)> into) =>
            into.Add(($"{Name ?? "dynamic"}: Dynamic procedural graphic", null));

        public override void Validate()
        {
            Ensure.NotNull(Painter);
            if (LocalBounds.IsFinite)
            {
                Ensure.Finite(LocalBounds.Min);
                Ensure.Finite(LocalBounds.Max);
            }
        }
    }

    internal static bool HasAnyVertexEffect(ImmutableArray<RenderEffect2D> effects)
    {
        foreach (var effect in effects.AsSpan())
            if (effect is VertexEffect2D) return true;
        return false;
    }
}
