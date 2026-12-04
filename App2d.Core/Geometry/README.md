# Core geometry

## Pick a geometry value

| Family | Available types |
| --- | --- |
| [Filled shapes](Shapes/) | `Circle2D`, `Ellipse2D`, `Capsule2`, `AxisAlignedRectangle2D`, `Rectangle2D`, `RoundedRectangle2D`, `Triangle2D`, `ConvexPolygon2D`, `SimplePolygon2D`, `HalfSpace2D`, `CompositeShape2D` |
| [Curves](Curves/) | `LineSegmentCurve2D`, `PolylineCurve2D`, `RoundedPolylineCurve2D`, `Arc2D`, `QuadraticBezier2D`, `CubicBezier2D`, `BSpline2D`, `NormalOffsetCurve2D` |
| [Primitives](Primitives/) | Lines and rays for queries, generic segments and triangles for endpoints and vertices, `Rect2f` and `Rect2<,>` for bounds, plus sizes, frames and conic equations |
| [Meshes](Meshes/) | `TriangleMesh2D` for indexed triangles and boundary edges, `IndexedMesh3D` for solids |

A filled rectangle is an `IShape2D` with area and containment. Its bounding box is a `Rect2f`. A segment you want to evaluate or animate along a path is a `LineSegmentCurve2D`. A segment returned as a mesh edge just carries its endpoints. A `SpatialObject2D` places a shape in the world and caches its bounds and collision pose. [SpatialObject2D](../Spatial/SpatialObject2D.cs)

## Pick an operation

| Task | Entry point |
| --- | --- |
| Construct or edit a value | Use `Circle2D.Builder.Create(...)` or another type's `Builder`. Use `Validated()` to check an edited value. [Builders](Builders/) · [Construction and conversions](Construction/) |
| Interpolate values | `Ellipse2D`, `SimplePolygon2D`, `LineSegmentCurve2D` and `QuadraticBezier2D` implement `Lerp`. The ellipse and the two curves also expose individual `Channels`. [Geometry interpolation](Interpolation/) |
| Sample a path | `curve.Evaluate(t)` gives a point. `Curve2D.Tangent`, `Normal` and `ToPolyline` supply a local frame or a sampled path. [Curve2D](Curves/Curve2D.cs) |
| Measure a shape | `shape.Area`, `shape.Diameter`, `ShapeMassProperties2D` and `ShapeBounds2D`. [Measurements](Measurements/) · [Bounds](Bounds/) |
| Test points or shapes | `shape.ContainsPoint(point)`, `ShapeDistance2D`, `curve.Distance(point)` and `Intersection2D`. [Containment](Containment/) · [Distance](Distance/) · [Intersection](Intersection/) |
| Transform geometry | `ShapeTransforms2D.Posed(shape, pose)` produces a shape through translation, rotation, uniform scale or reflection. `VertexTransforms2D.Transform` applies an affine matrix to a vertex buffer. [Transforms](Transforms/) |
| Get triangles or an outline | `shape.Triangles(scratch)` and `shape.OutlineSegments(scratch)` supply local geometry. Iterate composite parts individually and supply finite clip bounds for a half-space. [Tessellation](Meshes/Tessellation/) |
| Draw | In an active frame, call `renderer.Draw(shape, localToWorld, material)` with an `IShader2D`. For a color fill or outline use `DrawShape`. For a curve, stroke the points from `Curve2D.ToPolyline` at the desired width. [Shape drawing](../Rendering/Renderer2D.Shapes.cs) |

### Choose a raycast

| What you have | What to call |
| --- | --- |
| A shape or curve and an optional affine transform | `GeometryRaycast2D.TryIntersect` dispatches to the shape or curve algorithm. Direct curve hits support arcs and polynomial spans. [Geometry raycasts](Intersection/Raycast/GeometryRaycast2D.cs) |
| One placed shape | `SpatialRaycast2D.TryIntersect` checks cached bounds and uses the object's collision pose. [Spatial raycast](../Spatial/SpatialRaycast2D.cs) |
| A collection of placed objects | `objects.Raycast` returns the nearest hit. `objects.RaycastAll` fills a caller-supplied buffer, nearest first. [Collection queries](../Collision/Queries/RaycastQueries2D.cs) |
| A physics world | `world.Raycast` and `world.RaycastAll` select eligible bodies by layer, sensor status and an optional predicate, then use the same collection queries. [Physics queries](../Physics/Queries/PhysicsRaycastQueries2D.cs) |
