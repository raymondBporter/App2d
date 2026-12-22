# Open World Generator Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the list of levels with one large world made from a seed, chosen by picture and fixed by hand in the F1 editor.

**Architecture:** A generator in the game project plans zones and gates, builds each zone alone on its own canvas, and proves each zone with a reach check that uses the player's real jump numbers. The result is saved as an ordinary world folder. The F1 window gets a World tab that makes, rerolls, checks and keeps worlds.

**Tech Stack:** C# / .NET 11, MonoGame, SQLite (`Microsoft.Data.Sqlite`), ImGui.NET, xunit.

**Spec:** `docs/superpowers/specs/2026-12-21-open-world-generator-design.md`

## Global Constraints

- The game must run after every task: `dotnet test App2d.Tests/App2d.Tests.csproj --filter "FullyQualifiedName~GameSmokeTests"` passes.
- Work in the main checkout, on `main`. Do not push. No worktrees.
- On 2026-12-21 the checkout held 36 modified files that belong to the user. Stage files by name, never `git add -A`, `git add .` or `git commit -a`. Look at `git status --short` before each commit.
- Commit messages end with `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Keep changes to `App2d.Core` small: the cell format, what reads it, and the colour on `TextureShader2D`.
- Bad data crashes with a clear message. Only `WorldGenerationException` is caught, and only by the World tab, which shows it.
- Method signatures go on one line. Constructors of value types only assign; `Validate()` checks.
- Text files in the working copy use CRLF. Check with `git ls-files --eol`.
- The preview code in `artifacts/world-preview/generator-source` is for ideas and numbers. Do not copy it in.
- World: 4,800 × 300 tiles, 12 zones, each 320 to 480 wide, borders on multiples of 32. Tile size 32, map origin (0, 0), chunk size 32.
- Reach check: single jump only. Steps at most 3 tiles; above 4 gets a ladder or planks. A repair ladder is at most 12 tiles. A failing place is rebuilt at most eight times.
- All rows and columns are world tiles, rows count up, and "row of a floor" means the row the feet stand in, one above the tile that carries them.
- Full test run: build once, then run the two halves at the same time. On 2026-12-21 all 2,440 tests passed in 38 s.

```powershell
dotnet build App2d.Tests/App2d.Tests.csproj -v q -nologo
```
```powershell
dotnet test App2d.Tests/App2d.Tests.csproj --no-build --filter "FullyQualifiedName~App2d.Tests.Game"
```
```powershell
dotnet test App2d.Tests/App2d.Tests.csproj --no-build --filter "FullyQualifiedName!~App2d.Tests.Game"
```

Below, "Run: `X`" means `dotnet test App2d.Tests/App2d.Tests.csproj --filter "FullyQualifiedName~X"`.

## Review Focus

1. **An old save file.** The user's machine has one from `ember-crossing` that names a save point. The new world has other save points with the same numbers. Expected: the game starts at the new world's start with full health. (Task 8)
2. **A new world that stops half way** (crash, closed window). An existing folder is opened, never overwritten, so a half-written one would break that seed for good. Expected: no folder is left. (Task 7)
3. **A reroll while the player stands in that zone.** The spot may now be rock. Expected: the player stands on the nearest floor, never inside a tile. (Task 12)
4. **Junk in the seed field**: empty, letters, a minus sign, a number too large. Expected: the buttons are off and nothing crashes. (Task 13)
5. **One brush stroke across a zone border.** Expected: both zones are marked as changed by hand, so neither can be rerolled without the warning. (Task 12)

## Files

New, all in `App2d/WorldGeneration/` (namespace `App2d.WorldGeneration`):

| File | Holds |
|---|---|
| `ReachGrid.cs`, `ReachCheck.cs` | What can be stood on, and what can be reached |
| `WorldSeeds.cs` | One random stream per seed, step and zone |
| `WorldPlan.cs` | Zones, gates and seeds; saved in `world.json` |
| `Recipes.cs` | `ZoneRecipe` and the four recipes |
| `WorldCanvas.cs` | The one surface that places and routes draw on |
| `Places/Place.cs`, `Places/*.cs` | One class per kind of place |
| `RouteBuilder.cs`, `ZoneBuilder.cs`, `ZoneRepair.cs` | Building and repairing one zone |
| `ZonePopulation.cs` | Save points, horses, lifts, enemies |
| `WorldGenerator.cs` | The whole world from a seed |
| `WorldFolder.cs`, `WorldPicture.cs` | Saving, and the picture |
| `ZoneReroll.cs`, `StandingPlace.cs` | Rerolling one zone; the nearest floor |

New in `App2d/Editor/`: `WorldTools.cs` (commands, no drawing), `WorldTab.cs` (drawing). Tests go in `App2d.Tests/Game/WorldGeneration/`.

Deleted on the way: `GiantTreeFile.cs`, `campaign.json`, the `cavern` and `ember-crossing` folders, and the goal.

---

### Task 1: Reach check, compared with the real player

**Files:**
- Create: `App2d/WorldGeneration/ReachGrid.cs`, `App2d/WorldGeneration/ReachCheck.cs`
- Modify: `App2d/Levels/LevelFiles.cs` (take the hero's `Traversal` out of `CreateSetup`)
- Test: `App2d.Tests/Game/WorldGeneration/ReachCheckTests.cs`, `ReachReplayTests.cs`, `ReachCourse.cs`

**Interfaces:**
- Produces:

```csharp
internal static Traversal LevelFiles.HeroTraversal();

[Flags] internal enum ReachCell : byte { Open = 0, Solid = 1, Plank = 2, Ladder = 4, Spikes = 8 }

/// Outside the grid: Solid at the sides and below, Open above.
internal sealed class ReachGrid(int left, int width, int height)
{
    public int Left { get; }  public int Width { get; }  public int Height { get; }
    public ReachCell this[int x, int y] { get; set; }
    public static ReachGrid From(IChunkedTileMap2D map, IEnumerable<GiantTree> trees, int left = 0, int? width = null);
}

internal enum ReachMoveKind { Walk, Fall, Jump, Drop, Climb }
/// What the player's hands do. RunUp needs the tile behind the start to be floor too. Times are seconds after take-off.
internal readonly record struct JumpScript(bool RunUp, float SteerFrom, float SteerUntil);
internal readonly record struct ReachMove(Vector2i From, Vector2i To, ReachMoveKind Kind, int Direction, JumpScript Script);
internal readonly record struct FloorSpan(int X, int Y, int Length);

internal sealed class ReachCheck(Traversal traversal, ReachGrid grid)
{
    public ReachGrid Grid { get; }
    public IReadOnlyList<ReachMove> Moves { get; }
    public bool CanStand(int x, int y);
    public ReachResult From(Vector2i start);
}
internal sealed class ReachResult
{
    public bool IsReached(int x, int y);                 // from the start, and back to it
    public ImmutableArray<FloorSpan> LostFloors { get; } // five tiles or longer, not reached
}
```

- [ ] **Step 1: Write the failing tests.** `ReachCourse` draws small maps from text rows (`#` solid, `=` plank, `H` ladder, `^` spikes, space open; the last row is row 0). In `ReachCheckTests`:

```csharp
[Fact] public void AStepOfFourCanBeClimbedAndFiveCannot()        // floors at rows 1, 5 and 1, 6
{   Assert.Empty(LostAfterStep(4)); Assert.Single(LostAfterStep(5)); }
[Fact] public void AFloorYouCanDropIntoButNotLeaveIsLost()       // pit 9 deep, 8 wide, no ladder
{   Assert.Equal(new FloorSpan(12, 1, 8), Assert.Single(result.LostFloors)); }
[Fact] public void ALadderInThatPitMakesItReached()
{   Assert.Empty(result.LostFloors); }
[Fact] public void PlanksCanBeJumpedThroughAndDroppedThrough()
{   Assert.True(result.IsReached(10, 5)); Assert.True(result.IsReached(10, 1)); }
[Fact] public void SpikesAndTwoTilesOfHeadroomAreNotFloor()
{   Assert.False(check.CanStand(4, 1)); Assert.False(check.CanStand(9, 1)); }
[Fact] public void TheSidesOfTheGridAreWalls()                   // no move ends outside
{   Assert.All(check.Moves, move => Assert.InRange(move.To.X, grid.Left, grid.Left + grid.Width - 1)); }
```

- [ ] **Step 2: Run to see them fail.** Run: `ReachCheckTests`. Expected: does not compile, `ReachCheck` missing.
- [ ] **Step 3: Implement the grid and the check.** The body is `traversal.PlayerColliderSize`; headroom is `traversal.StandingPassageTiles`. A start is every standing place and every ladder cell with headroom. Flight steps at 1/60 s, with `AdvanceVerticalSpeed`, the apex rule (`ApexVelocityThreshold`, `ApexGravityScale`), and `AirAcceleration` toward the steered speed, or toward zero when not steering, as `PlayerLocomotion` does. Jump is held for the whole rise. Scripts, each to both sides: run-up and hold; run-up and let go at 0.10 s and at 0.25 s; standing with steering from 0, 0.22 and 0.42 s; straight up. Find moves by column in parallel, and join the lists in column order so that `Moves` is always the same. `From` keeps what a flood forward and a flood backward both reach.
- [ ] **Step 4: Run to see them pass.** Run: `ReachCheckTests`. Expected: 6 passed.
- [ ] **Step 5: Write the replay test.** `ReachReplayTests` uses one 200 × 60 course with steps of 1 to 4, gaps of 2 to 7, planks at 3 and 4, a low ceiling, a spike pit and a 12-tile ladder. It drives a real `World` with `PlayerCommand`s:

```csharp
[Fact] public void TwoHundredJumpsLandWhereTheCheckSaid()
{
    var jumps = EvenlyChosen(check.Moves.Where(m => m.Kind == ReachMoveKind.Jump), 200);
    Assert.Equal(200, jumps.Length);
    var wrong = jumps.Where(jump => !LandsOn(world, jump)).ToArray();   // same row, at most one column off
    Assert.True(wrong.Length == 0, string.Join('\n', wrong));
}
[Fact] public void TheRealPlayerClimbsATwelveTileLadderAndStepsOffOnEitherSide()
{   Assert.Equal((13, true), ClimbAndStepOff(direction: 1)); Assert.Equal((13, true), ClimbAndStepOff(direction: -1)); }
```

`LandsOn` calls `world.Player.Reset(...)`, waits 10 ticks, plays the script and stops at the first grounded tick. A run-up starts one tile behind and jumps when the body's centre passes the middle of the start tile.

- [ ] **Step 6: Run it and correct the check until it agrees.** Run: `ReachReplayTests`. Expected at the end: 2 passed. Where they differ, the real player is right: change `ReachCheck`, never `PlayerLocomotion` and never the tolerance.
- [ ] **Step 7: Commit** the files above: `Check what the player can reach`.

---

### Task 2: Giant trees are things

**Files:**
- Modify: `App2d/Simulation/Level/GiantTree.cs`, `App2d/Levels/ThingTypes.cs`, `App2d/Levels/WorldFile.cs`, `App2d/Editor/TileEditor.cs`, `App2d/SideScrollerGame.cs` (editor event, reload button)
- Delete: `App2d/Levels/GiantTreeFile.cs`, `App2d.Tests/Game/Levels/GiantTreeFileTests.cs`, `Assets/Static/levels/cavern/giant-trees.json`
- Test: `App2d.Tests/Game/Simulation/GiantTreeTests.cs`, `App2d.Tests/Game/Levels/WorldMapEditorTests.cs`, `App2d.Tests/Game/Simulation/WorldFileTests.cs`

**Interfaces:**
- Produces: `public static GiantTree GiantTree.At(Vector2f root)`; `ThingTypes.GiantTree` with key `"giant-tree"`; `ThingType.IsGiantTree`; `MapData.GiantTrees { get; set; }` beside `Objects`; `TileEditor.PlacementsChanged`, an `Action<IReadOnlyList<ObjectPlacement2D>, ImmutableArray<GiantTree>>` that replaces `ObjectsChanged`.

The old `cavern` level loses its trees here. It is deleted in Task 8.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] public void ATreesShapeComesFromWhereItStands()
{
    var tree = GiantTree.At(new(3200, 4160));
    Assert.Equal(tree.Branches, GiantTree.At(new(3200, 4160)).Branches);
    Assert.NotEqual(tree.Branches, GiantTree.At(new(3264, 4160)).Branches);
}
[Fact] public void EveryBranchTopLiesOnATileLine()              // roots at 40 different places
{   Assert.All(tree.Branches, branch => Assert.Equal(0f, branch.Bounds.Top % 32f)); }
[Fact] public void ATreeReachesTheHighStretch()                 // same 40
{   Assert.InRange(tree.Branches.Max(b => b.Bounds.Top) - tree.Root.Y, 35 * 32, 58 * 32); }
[Fact] public void PlacingMovingAndUndoingATreeReachesTheRunningLevel()   // WorldMapEditorTests
{   Assert.Single(placed); Assert.Equal(moved, treesAfterMove[0].Root); Assert.Empty(treesAfterUndo); }
```

- [ ] **Step 2: Run to see them fail.** Run: `GiantTree`. Expected: does not compile, `GiantTree.At` missing.
- [ ] **Step 3: Implement.** `At` draws its sizes from the position, in tiles: height 44 to 62, trunk 5 to 8, branch length 4 to 12, gap 2 to 3, thickness 0.75, foliage 1.75 to 3.5. The constructor rounds each branch height to a whole tile. In `TileEditor`, the undo flag `TouchesObjects` becomes `ChangesWorld` and is true for objects and giant trees. The game's handler sets both lists on the map and calls `Level.ReloadObjects` and `Level.ReloadGiantTrees`. Remove `LoadGiantTrees`, the "Reload giant trees" button, and the tree assertion in `WorldFileTests.ShippedPlayground…`.
- [ ] **Step 4: Run to see them pass.** Run: `GiantTree`, then `WorldMapEditorTests`, `WorldFileTests`, `ReachReplayTests`. Expected: all pass.
- [ ] **Step 5: Commit:** `Place giant trees like anything else`.

---

### Task 3: Seeds, recipes and the world plan

**Files:**
- Create: `App2d/WorldGeneration/WorldSeeds.cs`, `Recipes.cs`, `WorldPlan.cs`, `WorldCanvas.cs`
- Test: `App2d.Tests/Game/WorldGeneration/WorldPlanTests.cs`, `WorldCanvasTests.cs`

**Interfaces:**
- Produces:

```csharp
internal static class WorldSeeds
{
    public static Random Stream(ulong seed, string step, int index = 0, int attempt = 0);
    public static ulong Derive(ulong seed, string step, int index = 0);
}

// Public because world.json holds them.
public sealed record Gate(int X, int Ground, int? Cave, int? High);      // rows of floors both sides share
public sealed record ZonePlan(int Index, string Recipe, string Name, string Theme, int Left, int Width, ulong GroundSeed, ulong EnemySeed);
public sealed record WorldPlan(ulong Seed, ImmutableArray<ZonePlan> Zones, ImmutableArray<Gate> Gates)   // one more gate than zones
{
    public const int Height = 300, TilesPerZone = 400, DefaultZoneCount = 12, GroundBase = 130;
    public int Width { get; }
    public static WorldPlan Create(ulong seed, int zoneCount = DefaultZoneCount);
    public void Validate();
}

internal enum Difficulty { Easy, Medium, Hard }
internal readonly record struct PlaceChoice(string Place, int Weight);
internal readonly record struct EnemyChoice(string Enemy, Difficulty Difficulty);   // a Roster key
internal readonly record struct ZoneTiles(byte Ground, byte Wall, byte Back);       // indices into Recipes.Tilesets
internal sealed record ZoneRecipe(string Id, ImmutableArray<string> Names, string? Theme, ImmutableDictionary<string, ZoneTiles> Tiles, float Roughness, ImmutableArray<PlaceChoice> Places, ImmutableArray<EnemyChoice> Enemies);
internal static class Recipes
{
    public static ImmutableArray<string> Tilesets { get; }   // the six ink tilesets
    public static ImmutableArray<ZoneRecipe> All { get; }    // giant-forest, mountain-range, old-kingdom, ruined-city
    public static ZoneRecipe Require(string id);
}

/// One zone's cells. All ranges are inclusive. Drawing outside its columns throws.
internal sealed class WorldCanvas(int left, int width)
{
    public TileKind2D Kind(int x, int y);  public byte Tileset(int x, int y);  public byte? BackWall(int x, int y);
    public void Rock(int left, int bottom, int right, int top, byte tileset);
    public void Hollow(int left, int bottom, int right, int top, byte? backWall);
    public void Planks(int left, int right, int row, byte tileset);
    public void Ladder(int x, int bottom, int top, byte tileset);
    public void Spikes(int left, int right, int row, byte tileset);
    public void Grip(int x, int bottom, int top);
    public ReachGrid ToReachGrid(IEnumerable<GiantTree> trees);
}
```

`Theme` is null for `mountain-range` only: the plan gives it a neighbour's theme. `Tiles` is keyed by theme.

- [ ] **Step 1: Write the failing tests.** `WorldPlanTests`, each for seeds 1 to 200:

```csharp
[Fact] public void ZonesFillTheWorldOnChunkBorders()
{
    Assert.Equal(4800, plan.Width); Assert.Equal(12, plan.Zones.Length); Assert.Equal(13, plan.Gates.Length);
    Assert.All(plan.Zones, zone => { Assert.InRange(zone.Width, 320, 480); Assert.Equal(0, zone.Left % 32); });
}
[Fact] public void NeighboursDifferAndTheFirstZoneIsNoMountain()
{   Assert.NotEqual("mountain-range", plan.Zones[0].Recipe); Assert.All(pairs, p => Assert.NotEqual(p.Left.Recipe, p.Right.Recipe)); }
[Fact] public void AMountainTakesANeighboursTheme()
{   Assert.Contains(mountain.Theme, new[] { before.Theme, after.Theme }); }
[Fact] public void GatesStayInsideTheHeightsOfTheDesign()
{
    Assert.InRange(gate.Ground, 118, 142);
    if (gate.Cave is { } cave) Assert.InRange(gate.Ground - cave, 25, 45);
    if (gate.High is { } high) Assert.InRange(high - gate.Ground, 35, 58);
    Assert.Null(plan.Gates[0].Cave ?? plan.Gates[0].High ?? plan.Gates[^1].Cave ?? plan.Gates[^1].High);
}
[Fact] public void TheSameSeedGivesTheSamePlanAndAnotherSeedDoesNot()
{   Assert.Equal(Json(WorldPlan.Create(7)), Json(WorldPlan.Create(7))); Assert.NotEqual(Json(WorldPlan.Create(7)), Json(WorldPlan.Create(8))); }
[Fact] public void AnExtraStepChangesNoOtherStream()
{   var before = WorldSeeds.Stream(7, "ground", 3).Next(); _ = WorldSeeds.Stream(7, "doodads", 3).Next(); Assert.Equal(before, WorldSeeds.Stream(7, "ground", 3).Next()); }
[Fact] public void EveryRecipeCanFillEasyMediumAndHardZones()
{   Assert.True(easy >= 4 && medium >= 3 && hard >= 2); Assert.All(recipe.Enemies, e => ThingTypes.Require(e.Enemy)); }
```

`WorldCanvasTests`: `DrawingOutsideTheZoneThrows` (one column left and right of it), `HollowKeepsTheBackWallAndRockRemovesIt`, `ALadderReplacesRockAndKeepsTheBackWall`.

- [ ] **Step 2: Run to see them fail.** Run: `WorldPlanTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** `WorldSeeds` mixes the seed, an FNV-1a hash of the step's name, the index and the attempt with SplitMix64. Do not use `string.GetHashCode`: it changes on every run. Zone widths are whole chunks that add up to `zoneCount × 400`, so `zoneCount` must be even. Neighbouring gates differ by at most 12 rows. An inner gate has a cave crossing half the time and a high crossing a third of the time. The six tilesets are `ink-{prehistoric,medieval,wasteland}-{ground,wall}`; a zone's back wall is its theme's wall tileset. Which enemy is easy, medium or hard is your call from `Roster`; prehistoric beasts and cavemen go to the forest, guards and centaurs to the kingdom, raiders and winged throwers to the city, and mountains mix.
- [ ] **Step 4: Run to see them pass.** Run: `WorldPlanTests`, `WorldCanvasTests`. Expected: 10 passed.
- [ ] **Step 5: Commit:** `Plan a world from a seed`.

---

### Task 4: Build a zone with ground and caves

**Files:**
- Create: `App2d/WorldGeneration/Places/Place.cs`, `Places/GroundPlaces.cs` (terraces, rock arch, spike pit, small ruin), `Places/CavePlaces.cs` (cave mouth, tunnel, cavern, shaft, burrow, deep loop), `RouteBuilder.cs`, `ZoneRepair.cs`, `ZoneBuilder.cs`
- Test: `App2d.Tests/Game/WorldGeneration/ZoneBuilderTests.cs`, `RouteBuilderTests.cs`, `ZoneRepairTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 3.
- Produces:

```csharp
internal enum PlaceLevel { Ground, Down, Up }
internal enum RouteLevel { Ground, Cave, High }
/// Floor is the first floor tile outside the place; Direction points away from it.
internal readonly record struct Doorway(Vector2i Floor, int Direction, RouteLevel Level);

internal abstract class Place
{
    public abstract string Id { get; }            // "cave-mouth", as recipes name it
    public abstract PlaceLevel Level { get; }
    public abstract Interval<int> Width { get; }
    public virtual int Shapes => 1;               // clearly different versions
    public abstract void Build(PlaceSite site);
    public static ImmutableArray<Place> All { get; }
}
/// Everything a place may see and touch.
internal sealed class PlaceSite
{
    public WorldCanvas Canvas { get; }  public ZoneTiles Tiles { get; }  public Random Random { get; }
    public int Left { get; }  public int Width { get; }  public int Shape { get; }
    public int GroundAt(int x);
    public void SetGround(int x, int row);
    public void AddDoorway(Doorway doorway);
    public void AddWay(int x, int direction);     // a way up (+1) or down (-1) leaves the ground here
    public void AddTree(Vector2i root);
    public void AddLift(Vector2i bottom);
}
internal static class RouteBuilder { public static void Join(WorldCanvas canvas, Doorway from, Doorway to, ZoneTiles tiles, Random random); }

internal readonly record struct BuiltPlace(string Id, PlaceLevel Level, int Shape, int Left, int Width);
internal readonly record struct Way(int X, int Direction);
internal sealed record BuiltZone(ZonePlan Plan, WorldCanvas Canvas, ImmutableArray<int> Ground, ImmutableArray<BuiltPlace> Places, ImmutableArray<Way> Ways, ImmutableArray<Vector2i> Trees, ImmutableArray<Vector2i> Lifts, ImmutableArray<int> RepairLadders, ReachCheck Check, ReachResult Reach);
internal static class ZoneBuilder { public static BuiltZone Build(WorldPlan plan, int zone, Traversal traversal); }

internal static class ZoneRepair
{
    public const int LongestLadder = 12;
    /// The length of the ladder it drew, or null when none of at most 12 tiles joins the floor to a reached one.
    public static int? TryJoin(WorldCanvas canvas, ReachCheck check, ReachResult reach, FloorSpan lost, byte tileset);
}
public sealed class WorldGenerationException(ulong seed, int zone, Vector2i spot, string reason) : Exception;   // message names all four
```

- [ ] **Step 1: Write the failing tests.** `ZoneBuilderTests`, over zones 0 to 11 of plans 1 to 4, built once in a class fixture in parallel:

```csharp
[Fact] public void TheGroundRouteCrossesTheZoneBothWays()
{   Assert.True(zone.Reach.IsReached(zone.Plan.Left, leftGate.Ground)); Assert.True(zone.Reach.IsReached(zone.Plan.Left + zone.Plan.Width - 1, rightGate.Ground)); }
[Fact] public void NoFloorIsLost()                      { Assert.Empty(zone.Reach.LostFloors); }
[Fact] public void RepairLaddersAreAtMostTwelveTiles()  { Assert.All(zone.RepairLadders, length => Assert.InRange(length, 1, 12)); }
[Fact] public void EveryGroundTileHasAWayDownWithin250()
{   Assert.All(columns, x => Assert.Contains(zone.Ways, way => way.Direction == -1 && Math.Abs(way.X - x) <= 250)); }
[Fact] public void AWayDownLeadsToFortyTilesOfFloorTwentyBelow()
{   Assert.True(ReachedFloorTiles(zone, way.X - 120, way.X + 120, belowGroundBy: 20) >= 40); }
[Fact] public void ACaveCrossingIsFloorOnBothSidesOfTheGate()
{   Assert.True(left.Check.CanStand(gate.X - 1, cave)); Assert.True(right.Check.CanStand(gate.X, cave)); }
[Fact] public void TheFirstNinetyTilesAreFlatEnoughAndHaveNoPit()
{   Assert.All(firstNinety, x => Assert.True(Math.Abs(zone.Ground[x + 1] - zone.Ground[x]) <= 1)); Assert.DoesNotContain(zone.Places, p => p.Id == "spike-pit" && p.Left < 90); }
[Fact] public void CavesHaveABackWallAndOpenGroundHasNone()
{   Assert.All(openCellsTwentyBelowGround, c => Assert.NotNull(zone.Canvas.BackWall(c.X, c.Y))); Assert.All(openColumns, x => Assert.Null(zone.Canvas.BackWall(x, zone.Ground[x - zone.Plan.Left]))); }
[Fact] public void DeepLoopsComeInAtLeastThreeShapes()  { Assert.True(shapesSeen["deep-loop"].Count >= 3); }
[Fact] public void AZoneIsTheSameWhenBuiltAlone()
{   Assert.Equal(Cells(ZoneBuilder.Build(plan, 5, traversal)), Cells(zones[5])); }
```

`RouteBuilderTests.ARouteEndsExactlyAtBothDoorways` joins 100 random doorway pairs and asserts both floors are reached from each other with no step over 3. `ZoneRepairTests`: a floor 12 above gets a ladder of 12; a floor 13 above gives null.

- [ ] **Step 2: Run to see them fail.** Run: `ZoneBuilderTests`. Expected: does not compile.
- [ ] **Step 3: Implement the frame.** In this order, each with its own stream from the zone's ground seed: ground line between the two gate heights (wander up to 12, steps by roughness, 1 to 3 tiles); choice of places by the recipe's weights; build places; join doorways with routes; check; repair. The zone is about 400 wide, so put a way down inside columns 90 to 250 from each side; one place can serve both when it stands in the middle. Outside the zone is solid to the check, so a zone passes alone. Zone 0 has 6 columns of rock to the top of the map on its left, and the last zone on its right.

When a lost floor cannot be repaired, find the place whose columns hold it (else the nearest), raise that place's attempt number, and build the whole zone again. Only that place's stream changes. After eight attempts for one place, throw `WorldGenerationException` with the world seed, the zone and the spot.

- [ ] **Step 4: Implement the ten places.** Sizes in tiles; ranges are drawn from `site.Random`.

| Place | Width | What it is |
|---|---|---|
| terraces | 24–60 | 3 to 6 ledges, each 1 to 3 up, then down again |
| rock-arch | 16–30 | a rock bridge 8 to 14 above the ground; steps up one side |
| spike-pit | 10–16 | gap of 4 to 6 across, 3 deep, spikes on the floor, a step out on each side |
| small-ruin | 14–24 | walls, a roof with a hole, a back wall, one plank floor inside |
| cave-mouth | 20–40 | a sloped cut from the ground down to a doorway 25 to 35 below, in steps of at most 3 |
| tunnel | 30–90 | 5 to 8 high, uneven floor and roof, doorway at each end |
| cavern | 40–90 | 14 to 25 high, ledges and plank bridges at 2 to 3 heights |
| shaft | 7–11 | straight down 25 to 40 with planks every 4, or a ladder; grip walls on some |
| burrow | 14–26 | a room 10 to 15 below, one ladder |
| deep-loop | 60–120 | leaves the cave route, goes to 45 to 60 below, comes back elsewhere; shapes: ring round a rock core, stacked galleries, one big hall with islands |

- [ ] **Step 5: Run to see them pass.** Run: `ZoneBuilderTests`, `RouteBuilderTests`, `ZoneRepairTests`. Expected: 13 passed, in under a minute.
- [ ] **Step 6: Commit:** `Build zones with ground and caves`.

---

### Task 5: Mountains, trees, towers and buildings

**Files:**
- Create: `App2d/WorldGeneration/Places/HighPlaces.cs` (mountain, giant tree), `Places/BuildingPlaces.cs` (castle tower, ruined building)
- Modify: `ZoneBuilder.cs`, `RouteBuilder.cs` (plank bridges for `RouteLevel.High`)
- Test: `App2d.Tests/Game/WorldGeneration/HighPlacesTests.cs`, `ReachReplayTests.cs`

**Interfaces:**
- Consumes: Task 4's `Place`, `PlaceSite`, `BuiltZone`; `GiantTree.At`.
- Produces: places `"mountain"`, `"giant-tree"`, `"castle-tower"`, `"ruined-building"`. `BuiltZone` keeps its shape.

- [ ] **Step 1: Write the failing tests**, on the same fixture as Task 4:

```csharp
[Fact] public void EveryGroundTileHasAWayUpWithin250()          // as Task 4, Direction == 1
[Fact] public void AWayUpLeadsToFortyTilesOfFloorTwentyAbove()
{   Assert.True(ReachedFloorTiles(zone, way.X - 120, way.X + 120, aboveGroundBy: 20) >= 40); }
[Fact] public void AHighCrossingIsFloorOnBothSidesOfTheGate()
{   Assert.True(left.Check.CanStand(gate.X - 1, high)); Assert.True(right.Check.CanStand(gate.X, high)); }
[Fact] public void TheGroundRouteGoesThroughAMountain()
{   Assert.All(mountainColumns, x => Assert.True(zone.Reach.IsReached(x, zone.Ground[x]))); Assert.True(TopFloor(zone, mountain) - ground >= 35); }
[Fact] public void TowersAndBuildingsEachComeInAtLeastThreeShapes()
{   Assert.True(shapesSeen["castle-tower"].Count >= 3); Assert.True(shapesSeen["ruined-building"].Count >= 3); }
[Fact] public void EveryLiftHasClearTravelAndALadderOrPlanksBesideIt()     // 3 wide, 10 up
[Fact] public void TreesStandOnGroundInsideTheirZoneWithTheWholeCrown()
[Fact] public void InsideATowerThereIsABackWall()
```

In `ReachReplayTests`, add `TwoHundredJumpsInAGeneratedZoneLandWhereTheCheckSaid` on zone 1 of seed 1, with its trees.

- [ ] **Step 2: Run to see them fail.** Run: `HighPlacesTests`. Expected: FAIL, no place with those ids.
- [ ] **Step 3: Implement.** Every zone has a way up within reach of every ground column, by the same rule as the ways down.

| Place | Width | What it is |
|---|---|---|
| mountain | 90–160 | 35 to 58 high, ledges of 1 to 3 on both slopes, a tunnel through at ground height, one hollow half way up, a grip wall on some cliffs |
| giant-tree | 40–110 | 1 to 3 trees from `GiantTree.At`, plank bridges between branches of equal height, planks from the ground to the first branch |
| castle-tower | 16–28 | 36 to 50 high; shapes: single keep, twin towers with a bridge, stepped wall with a corner tower |
| ruined-building | 24–44 | 35 to 48 high; shapes: open girder frame, block with a collapsed side, two blocks with a girder bridge |

About one in three towers, buildings and mountains has a lift shaft: 5 wide, 10 of travel, planks every 4 beside it. Bridges to a high gate are planks with a post every 12 tiles.

- [ ] **Step 4: Run to see them pass.** Run: `App2d.Tests.Game.WorldGeneration`. Expected: all pass. If the replay test fails here, fix the check as in Task 1.
- [ ] **Step 5: Commit:** `Build mountains, treetops, towers and ruins`.

---

### Task 6: Enemies, horses, save points, lifts and music

**Files:**
- Create: `App2d/WorldGeneration/ZonePopulation.cs`
- Create: `Assets/Static/levels/objects/canyon-lift.json`, a copy of the one in `cavern/objects`. Things name it `parts/canyon-lift.json`. The original goes with `cavern` in Task 8
- Modify: `App2d/Simulation/Level/Zone.cs` (`Theme`), `App2d/Levels/ZonesFile.cs`, `App2d/Views/Audio/Soundtrack.cs`
- Test: `App2d.Tests/Game/WorldGeneration/ZonePopulationTests.cs`, `App2d.Tests/Game/Views/WorldMusicTests.cs`

**Interfaces:**
- Consumes: `BuiltZone`, `WorldPlan`.
- Produces:

```csharp
internal readonly record struct GeneratedThing(string TypeKey, Vector2f Position, string? Asset = null);
internal static class ZonePopulation
{
    /// Player spawn (zone 0), save points, horses, trees, lifts, then enemies.
    public static ImmutableArray<GeneratedThing> Create(WorldPlan plan, BuiltZone zone);
    /// Enemies only, for a reroll. keep holds save points and hand-placed enemies already there.
    public static ImmutableArray<GeneratedThing> Enemies(ZonePlan plan, ReachCheck check, ReachResult reach, IReadOnlyList<PlacedThing> keep);
}
public string Zone.Theme { get; init; } = "";      // zones.json: "theme"
```

- [ ] **Step 1: Write the failing tests**, on Task 4's fixture:

```csharp
[Fact] public void SavePointsAre150To300TilesApartAlongEachRoute()      // whole world, so also across gates
{   Assert.All(gapsAlongRoute, gap => Assert.InRange(gap, 150, 300)); }
[Fact] public void EveryCaveOrHighStretchOver150TilesHasASavePoint()
{   Assert.All(stretches.Where(s => s.Length > 150), s => Assert.Contains(saves, save => s.Holds(save))); }
[Fact] public void ASavePointStandsBesideTheStart()               { Assert.InRange(Math.Abs(save.X - spawn.X), 0, 10 * 32); }
[Fact] public void NoEnemyIsInTheFirst90TilesOrWithin14OfASavePoint()
{   Assert.All(enemies, e => { Assert.True(e.Position.X >= 90 * 32); Assert.All(saves, s => Assert.True((e.Position - s.Position).Length() >= 14 * 32)); }); }
[Fact] public void EveryEnemyFitsWhereItStands()                  // every tile its Movement shape covers is open, floor under all of its width, floor reached
[Fact] public void AZoneHasFourToSixKindsOfTheRightDifficulty()
{   Assert.InRange(kinds.Count, 4, 6); Assert.All(kinds, k => Assert.True(DifficultyOf(k) <= Allowed(zone.Plan.Index))); }   // 0-1 easy, 2-5 medium, 6+ hard
[Fact] public void ThereIsAboutOneEnemyPer35To40TilesOfFloor()    { Assert.InRange(floorTiles / (float)enemies, 30f, 45f); }
[Fact] public void HorsesStandOnOpenGroundNearTheStartAndEveryThirdZone()
{   Assert.Equal([0, 3, 6, 9], horses.Select(h => h.Zone)); Assert.InRange(horses[0].Position.X, 0, 90 * 32); Assert.All(horses, h => Assert.True(OpenSkyAbove(h))); }
[Fact] public void AnotherEnemySeedMovesOnlyEnemies()
{   Assert.Equal(NotEnemies(a), NotEnemies(b)); Assert.NotEqual(Enemies(a), Enemies(b)); }
```

In `WorldMusicTests`: `MusicFollowsTheZonesThemeNotItsId`, with two zones of the same theme and different ids.

- [ ] **Step 2: Run to see them fail.** Run: `ZonePopulationTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** Enemy size comes from `ShapeBounds2D.Calculate(enemy.Movement)` and `WorldUnits.AuthoredToWorld`, as `LevelFiles` does for the hero. A thing's `Y` is not the same point for each type: read how `SavePoint`, `Enemy` and `Mount` use it. Groups of 1 to 3, six tiles apart. Each zone puts its first and last save point of a route 75 to 150 tiles from its gates, so the spacing also holds across gates without knowing the neighbour. `Soundtrack.ForZone` looks up `zone.Theme`. `ember-crossing` plays the default music until Task 8 deletes it.
- [ ] **Step 4: Run to see them pass.** Run: `ZonePopulationTests`, `WorldMusicTests`. Expected: all pass.
- [ ] **Step 5: Commit:** `Fill zones with enemies, horses and save points`.

---

### Task 7: The whole world, saved, with a picture

**Files:**
- Create: `App2d/WorldGeneration/WorldGenerator.cs`, `WorldFolder.cs`, `WorldPicture.cs`
- Modify: `App2d/Levels/WorldFile.cs` (`WorldPlan? WorldDocument.Generator`, `WorldPlan? LevelData.Plan`)
- Test: `App2d.Tests/Game/WorldGeneration/WorldRules.cs`, `ManySeedsTests.cs`, `WorldFolderTests.cs`

**Interfaces:**
- Produces:

```csharp
internal sealed record GeneratedWorld(WorldPlan Plan, EditableTileMap2D Map, ImmutableArray<BuiltZone> Zones, ImmutableArray<ImmutableArray<GeneratedThing>> Things);   // Things by zone
internal static class WorldGenerator { public static GeneratedWorld Create(ulong seed, Traversal traversal, int zoneCount = WorldPlan.DefaultZoneCount); }
internal static class WorldFolder
{
    public static void Write(string folder, GeneratedWorld world);
    public static void WriteManifest(string folder, WorldPlan plan);       // world.json and zones.json
}
internal static class WorldPicture
{
    public const int Rows = 3;
    public static void Save(string path, IChunkedTileMap2D map, IReadOnlyList<PlacedThing> things, IEnumerable<FloorSpan> lost);
    public static Vector2i TileAt(float u, float v, int mapWidth, int mapHeight);   // u, v from 0 to 1, top left first
}
public WorldPlan? LevelData.Plan { get; init; }       // null for a world made by hand
```

- [ ] **Step 1: Write the failing tests.** `WorldRules.Check(GeneratedWorld)` in the test project asserts what the design calls passing: whole-world reach from the spawn with no lost floor, no repair ladder over 12, a way up and a way down within 250, and every enemy fits. `ManySeedsTests` has three classes of four seeds each (1–4, 5–8, 9–12), so that xunit runs them at the same time. `WorldFolderTests`, with `zoneCount: 2` where the size does not matter:

```csharp
[Fact] public void AWrittenWorldLoadsAndPlaysThreeHundredTicks()
[Fact] public void TheSameSeedWritesTheSameTilesThingsAndPlan()
[Fact] public void ThePlanComesBackFromWorldJson()            { Assert.Equal(world.Plan, loaded.Plan, PlanComparer); }
[Fact] public void AFailedWriteLeavesNoFolder()               // a world whose last zone's things name an unknown type
{   Assert.ThrowsAny<Exception>(() => WorldFolder.Write(folder, broken)); Assert.False(Directory.Exists(folder)); Assert.Empty(Directory.GetDirectories(parent)); }
[Fact] public void WritingOverAnExistingFolderThrowsAndChangesNothing()
[Fact] public void APictureSpotAndItsTileAgree()              // centre of row 2 is the middle of the world
[Fact] public void WritesTheWorldAskedFor()                   // only with APP2D_WRITE_WORLD=<seed>;<folder>, else returns
```

- [ ] **Step 2: Run to see them fail.** Run: `WorldFolderTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** Build zones with `Parallel.For`; the result does not depend on the order because each zone has its own canvas and streams. `Write` fills `<folder>.partial`, releases SQLite's pooled file handles (`SqliteConnection.ClearPool`), and renames it as the last act; on failure it deletes `.partial` and lets the exception go on. `world.json` gets the name `World <seed>`, a one-sentence briefing, and `generator` with the whole `WorldPlan`, so a later generator version still rerolls between the same gates. `zones.json` gets each zone's name, theme and bounds; zones 0 and 1 also get the key hints that `ember-crossing/zones.json` has for jumping and climbing. Back walls are not saved yet. The picture uses `System.Drawing`, one pixel per tile, in three rows: sky, rock, caves, planks, ladders, spikes, trees, save points, enemies, and lost floors in red.
- [ ] **Step 4: Run to see them pass.** Run: `WorldGeneration`. Expected: all pass. Note the time for one 12-zone world. Over 10 s in Debug: find the slow part first, then make it faster, before anything is made smaller.
- [ ] **Step 5: Look at it.** Write seeds 1 to 6 with `APP2D_WRITE_WORLD` and open the six pictures. Towers, buildings and loops must look different from each other, and no stretch may repeat like a pattern. Correct the places if they do not.
- [ ] **Step 6: Commit:** `Generate whole worlds`.

---

### Task 8: New cell format, stand-in world, old levels gone

**Files:**
- Modify in `App2d.Core/Tiles`: `TileKind2D.cs`, `ISolidTileMap2D.cs`, `EditableTileMap2D.cs`, `WorldTileMap2D.cs`, `TileEditSession2D.cs`
- Modify: `App2d/Levels/TileRunCodec.cs`, `LevelDatabase.cs`, `LevelDatabase.Things.cs`, `ThingRecords.cs`, `LevelFiles.cs`, `App2d/Views/Level/TerrainChunk.cs`, `App2d/WorldGeneration/WorldFolder.cs`, `App2d/SideScrollerGame.cs`, `App2d/PlayerSave.cs`, `README.md` (lines 22, 93, 231)
- Create: `Assets/Static/levels/open-world.json`, `Assets/Static/levels/world-<seed>/`
- Delete: `Assets/Static/levels/campaign.json`, `cavern/`, `ember-crossing/`
- Test: `LevelDatabaseTests`, `EditableTileMap2DTests`, `TileEditSession2DTests`, `WorldTileMapTests`, `ThingDatabaseTests`, `SaveStoreTests`, `GameSmokeTests`, plus the list in Step 5

**Interfaces:**
- Produces:

```csharp
public readonly record struct TileCell2D   // bits 0-3 kind, 4-7 tileset, 8-12 back wall, 13-15 zero
{
    public TileCell2D(TileKind2D kind, byte tilesetIndex, byte backWall = 0);   // 0 none, else tileset index + 1
    public TileCell2D(ushort packed);
    public ushort Packed { get; }  public byte BackWall { get; }  public bool HasBackWall { get; }
}
byte IChunkedTileMap2D.GetBackWall(int x, int y);
public const int LevelDatabase.CurrentFormatVersion = 4;
public sealed record GeneratedZone(int Index, int FirstColumn, int LastColumn, bool ChangedByHand);
public void LevelDatabase.WriteGeneratedZones(IReadOnlyList<GeneratedZone> zones);
public IReadOnlyList<GeneratedZone> LevelDatabase.LoadGeneratedZones();     // empty for a world made by hand
// PlacedThing and NewThing get a last member: bool Generated = false
public static string LevelFiles.OpenedWorld();                              // reads open-world.json: { "world": "world-1" }
```

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] public void ACellKeepsItsKindTilesetAndBackWall()          // all 16 × 16 × 17
[Fact] public void SpareBitsAndUnknownBackWallsAreRefused()       { Assert.ThrowsAny<ArgumentException>(() => new TileCell2D((ushort)0x2000)); }
[Fact] public void AChunkWithOnlyBackWallsIsSaved()               // reload: GetBackWall(3, 3) == 5
[Fact] public void SettingAKindKeepsTheBackWall()
[Fact] public void ACombinedMapFindsEachMapsOwnBackWallTileset()  // two maps with different catalogs
[Fact] public void AVersionThreeDatabaseIsRefused()
[Fact] public void GeneratedMarksComeBack()                       // things and zones
[Fact] public void ASaveFromAnotherWorldStartsAtTheStart()        // save names "ember-crossing", point 27, health 1
{   Assert.Null(game.Session.World.Respawn.CheckpointId); Assert.Equal(maximum, game.Session.World.Player.Health.Current); }
[Fact] public void TheOpenedWorldLoadsHasBackWallsAndPassesTheRules()
```

- [ ] **Step 2: Run to see them fail.** Run: `LevelDatabaseTests`. Expected: does not compile.
- [ ] **Step 3: Implement the format.** Runs become `[cell: u16 little-endian][count: u8]`. `WriteChunk` skips a chunk only when every cell is empty and has no back wall. `SetChunkCells`, `FloodCellsMatch` and `TerrainChunk` carry whole cells. The database gets a `generated` column on `things` and the table `generated_zones(zone_index, first_column, last_column, changed)`. `WorldFolder` now writes back walls, marks its things as generated, and writes the zones.
- [ ] **Step 4: Open one world.** `SideScrollerGame` holds one world name instead of `_levels` and `_levelIndex`; "Restart level" and `--level` still work. A save is used only when `save.Level` is the opened world's name. `Completed` leaves `PlayerSave`. Make the stand-in: write the first seed from 1 up that passes with `APP2D_WRITE_WORLD`, into `Assets/Static/levels/world-<seed>`, and name it in `open-world.json`.
- [ ] **Step 5: Move the tests off the old levels.**

| Test file | What happens |
|---|---|
| `EmberCrossingTests` | Becomes `CentaurTests` on a flat map built in code: the three centaur tests, the broad phase test, and the lantern test. The ferry and signal tests are deleted |
| `CheckpointBacktrackingTests` | Deleted |
| `SpikeTerrainTests` | Paints its own spikes |
| `WorldFileTests.ShippedPlayground…` | Deleted; the opened-world test replaces it |
| `ObjectCatalogTests`, `ObjectEditorTests`, `ObjectPathPreviewTests`, `WorldObjectsTests` | Use `lift.json`, moved to `App2d.Tests/Game/Data/lift.json` and copied to the output |
| `GameSmokeTests`, `GameTickAllocationTests` | Play a level written by a new helper, `SmokeLevel.Write(folder)`: flat ground, a ladder, a horse, a save point and four enemies. One new test, `TheOpenedWorldBootsPlaysAndDraws`, starts the default game |
| `SaveStoreTests` | The completed-campaign test is deleted |

- [ ] **Step 6: Run the full suite** (two halves, see Global Constraints). Expected: all pass. Then `git grep -nE "campaign|ember-crossing|cavern"`: what is left is only names in unrelated tests.
- [ ] **Step 7: Commit**, with the stand-in world: `Open one generated world`.

---

### Task 9: Back walls on screen and in the editor

**Files:**
- Modify: `App2d.Core/Rendering/Textures/TextureShader2D.cs`, `App2d.Core/Tiles/TileEditSession2D.cs`, `App2d/Simulation/Level/GrassPlacement.cs`, `App2d/Views/Level/TerrainTileset.cs`, `TerrainVisualFactory.cs`, `LevelView.cs`, `App2d/Views/DrawLayers.cs`, `App2d/Editor/TileEditor.cs`, `TileMenu.cs`
- Create: `surfaces/top-inside.png` in five folders of `Assets/Static/environments/tilesets` (all but `ink-wasteland-wall`)
- Test: `App2d.Tests/Game/Views/TerrainSourceTests.cs`, `GrassCuttingTests.cs`, `App2d.Tests/Tiles/TileEditSession2DTests.cs`, `App2d.Tests/Game/Levels/TileEditCommitRoundTripTests.cs`

**Interfaces:**
- Produces: `TextureShader2D(…, Color4b? color = null)`; `DrawLayers.BackWalls = 1` (was `Scenery`); `enum TileBrush { Tile, BackWall }`; `TileEditSession2D.Paint(int x, int y, TileCell2D cell, TileBrush brush)` and the same for `PaintLine` and `FloodFill`; `TileEditor.SelectBrush(TileBrush brush)`.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] public void GrassAndTreesNeedOpenSky()                     { Assert.True(GrassPlacement.HasGrass(map, 4, 4)); map.SetTile(4, 5, new(TileKind2D.Empty, 0, 1)); Assert.False(GrassPlacement.HasGrass(map, 4, 4)); }
[Fact] public void PaintingATileKeepsItsBackWall()                // was (Empty, 0, 3); paint Solid, tileset 2
{   Assert.Equal(new TileCell2D(TileKind2D.Solid, 2, 3), map.GetTile(4, 4)); }
[Fact] public void PaintingABackWallKeepsItsTile()                // was (OneWay, 2, 0); paint back wall 3
{   Assert.Equal(new TileCell2D(TileKind2D.OneWay, 2, 3), map.GetTile(4, 4)); }
[Fact] public void UndoBringsBackBothParts()                      // after each of the two
[Fact] public void AFloorUnderABackWallUsesThePlainEdge()         // the visual's texture is top-inside.png
[Fact] public void ABackWallIsDrawnBehindTerrainAndDarker()       // render one chunk; the pixel in a cave is the fill × the colour
```

- [ ] **Step 2: Run to see them fail.** Run: `TileEditSession2DTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** Back walls are merged into rectangles per tileset like the solid fill, with colour (105, 105, 120), also behind planks, ladders and spikes. Make each `top-inside.png` by flipping that tileset's `bottom.png` top to bottom: it is the same ink line without grass. `TerrainTileset` finds it with `ResolveOptional`, falling back to `top.png`. In `TileMenu`, a Tile / Back wall switch sits above the palette, and right click removes only the selected part. The goal's flag moves to the `BackWalls` layer until Task 10.
- [ ] **Step 4: Run to see them pass**, then look. Run the full suite. Then write frames with `APP2D_SMOKE_DIR` from `TheOpenedWorldBootsPlaysAndDraws`, which also visits one cave and one high stretch. Expected: no sky, grass or flowers inside.
- [ ] **Step 5: Commit:** `Draw walls behind caves and rooms`.

---

### Task 10: Remove the goal

**Files:**
- Modify: `App2d/Simulation/Level/Level.cs`, `LevelThing.cs`, `App2d/Simulation/World.cs`, `WorldEvents.cs`, `App2d/Levels/ThingTypes.cs`, `WorldFile.cs`, `LevelFiles.cs`, `App2d/Views/Level/LevelView.cs`, `App2d/Views/Hud/LevelHud.cs`, `App2d/Views/Audio/SoundEffect.cs`, `SoundEffectCues.cs`, `App2d/SideScrollerGame.cs`, `App2d/LevelSession.cs`, `README.md`
- Delete: `Assets/Static/audio/sfx/goal-reached.wav`
- The victory pose: `App2d/Animation/HeroMoves.cs`, `HeroAttachmentReactions.cs`, `App2d/Cast/Clips/HumanoidClips.cs`, `App2d/Cast/Roster.Hero.cs`, `App2d/Simulation/Player/HeldShield.cs`, `App2d/Views/Hero/HeroPresentation.cs`
- Test: `LevelTests`, `SpatialSoundEffectTests`, `ThingDatabaseTests`, `HeroShieldTests`, `HeroAttachmentReactionsTests`

**Interfaces:**
- Produces: `LevelScreen` without `Cleared`; `LevelHud.DrawObjective(renderer, LevelInfo level, Zone? zone, bool gamepad, …)` without the guardian; `Zone` and `zones.json` without `Objective`; `LevelInfo` without `Cleared`, `GuardianObjective`, `GuardianHint`.

- [ ] **Step 1: Change the tests first.** `LevelTests`: the spawn and save point test loses its goal; add `ALevelIsNeverFinished`, which walks a level to its right end and asserts that the screen stays `Playing`. `SpatialSoundEffectTests` uses `SoundEffect.PlayerRespawn` where it used `GoalReached`.
- [ ] **Step 2: Remove everything that `git grep -nE "Goal|Guardian|Cleared"` finds in `App2d`**, except unrelated uses. The panel shows the zone's name and its hint; without a hint it is one line high.
- [ ] **Step 3: Remove the victory pose only if** `git status --short App2d/Views/Hero/HeroPresentation.cs` prints nothing. Otherwise leave all of the pose and tell the user at the end.
- [ ] **Step 4: Run the full suite.** Expected: all pass, and the grep from Step 2 finds nothing that belongs to the goal.
- [ ] **Step 5: Commit:** `Remove the goal`.

---

### Task 11: Let go of chunks far from the camera

**Files:**
- Modify: `App2d/Views/Level/TerrainSource.cs`, `LevelView.cs`, `VegetationView.cs`
- Test: `App2d.Tests/Game/Views/TerrainSourceTests.cs`, `App2d.Tests/Game/GameTickAllocationTests.cs`

**Interfaces:**
- Produces: `void TerrainSource.KeepNear(Rect2f visible)`; `event Action<TileChunk2D>? TerrainSource.ChunkDropped`; `int CachedChunkCount` on all three.

- [ ] **Step 1: Write the failing test.**

```csharp
[Fact] public void CrossingTheWorldKeepsCachesBounded()    // the opened world at 1280 × 720, one screen at a time, end to end and back
{
    Assert.InRange(terrain.CachedChunkCount, 1, limit); Assert.InRange(view.CachedChunkCount, 1, limit); Assert.InRange(plants.CachedChunkCount, 1, limit);
}   // limit = the chunks within 4 chunks of the visible range
[Fact] public void AChunkSeenAgainLooksTheSame()           // same visuals and same grass patches before and after
```

- [ ] **Step 2: Run to see it fail.** Run: `TerrainSourceTests`. Expected: FAIL, the count grows to the whole world.
- [ ] **Step 3: Implement.** `LevelView` calls `KeepNear` once a frame. It works only when the visible chunk range has changed, so a quiet frame still allocates nothing. Chunks more than 4 away are dropped, and both views drop theirs on `ChunkDropped`. Cut grass lives in `Level`, so it stays cut.
- [ ] **Step 4: Run to see it pass.** Run: `TerrainSourceTests`, `GrassCuttingTests`, `GameTickAllocationTests`. Expected: all pass.
- [ ] **Step 5: Commit:** `Drop drawn chunks far from the camera`.

---

### Task 12: Marks, and rerolling one zone

**Files:**
- Create: `App2d/WorldGeneration/ZoneReroll.cs`, `StandingPlace.cs`
- Modify: `App2d/Levels/LevelDatabase.cs`, `LevelDatabase.Things.cs`, `App2d/Editor/TileEditor.cs`, `.gitignore` (add `*.before-reroll.db`)
- Test: `App2d.Tests/Game/WorldGeneration/ZoneRerollTests.cs`, `StandingPlaceTests.cs`, `App2d.Tests/Game/Levels/WorldMapEditorTests.cs`

**Interfaces:**
- Produces:

```csharp
public void LevelDatabase.SaveChunks(EditableTileMap2D map, ReadOnlySpan<TileChunk2D> chunks, bool byHand = false);
internal static class ZoneReroll
{
    public static WorldPlan Ground(string folder, WorldPlan plan, int zone, Traversal traversal);    // returns and saves the new plan
    public static WorldPlan Enemies(string folder, WorldPlan plan, int zone, Traversal traversal);
}
internal static class StandingPlace { public static Vector2f Nearest(IChunkedTileMap2D map, IEnumerable<GiantTree> trees, Traversal traversal, Vector2f wanted); }
```

Marking rules, inside `LevelDatabase`: a chunk saved `byHand` marks its zone. Creating a thing that is not `Generated` marks the zone it stands in. Updating a thing clears its `Generated` mark and marks the zones it left and entered. Deleting marks its zone. Undo leaves marks as they are.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] public void AStrokeAcrossABorderMarksBothZones()           // driven through TileEditor
[Fact] public void PlacingMovingAndDeletingMarkTheRightZones()
[Fact] public void RerollingGroundChangesNothingOutsideTheZone()  // cells, things and plan of the other three zones; gates equal
[Fact] public void ARerolledWorldStillPassesTheRules()            // WorldRules on the reloaded folder
[Fact] public void RerollingGroundSavesOneBackupAndClearsTheMark()   // two rerolls: one backup file, holding the tiles from before the second
[Fact] public void AFailedRerollChangesNoFile()                   // a plan whose gates cannot be joined: WorldGenerationException, equal bytes
[Fact] public void RerollingEnemiesChangesNoTileAndKeepsYours()   // placed, moved and changed enemies stay; horses, save points and lifts stay
[Fact] public void RerollingEnemiesUsesHandEditedFloors()         // none stands where a floor was erased
[Fact] public void ThePlayerNeverEndsUpInsideATile()              // wanted spots in rock, in the air, in spikes, and outside the world
```

- [ ] **Step 2: Run to see them fail.** Run: `ZoneRerollTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** The new seed is `WorldSeeds.Derive(oldSeed, "reroll")`. `Ground` builds the zone first, and only then touches files: backup with `SqliteConnection.BackupDatabase` to `level.before-reroll.db`, one transaction that replaces the zone's chunks and every thing inside its columns, then `world.json` through `AtomicFile`, then the picture. `Enemies` runs the reach check on the zone's tiles as they are now, and replaces only things that are enemies and still `Generated`.
- [ ] **Step 4: Run to see them pass.** Run: `ZoneRerollTests`, `StandingPlaceTests`, `WorldMapEditorTests`. Expected: all pass.
- [ ] **Step 5: Commit:** `Reroll one zone at a time`.

---

### Task 13: The World tab

**Files:**
- Create: `App2d/Editor/WorldTools.cs`, `App2d/Editor/WorldTab.cs`
- Modify: `App2d/Editor/EditorMode.cs` (`World`), `ToolUi.cs`, `App2d/SideScrollerGame.cs`, `App2d/Levels/LevelFiles.cs`, `README.md`
- Test: `App2d.Tests/Game/Editor/WorldToolsTests.cs`, `App2d.Tests/Game/GameSmokeTests.cs`

**Interfaces:**
- Consumes: Tasks 7, 8 and 12.
- Produces:

```csharp
internal sealed class WorldTools(string worldsFolder, string levelsFolder, Traversal traversal, Action<string, Vector2f?> open)   // open: path of world.json, where to stand
{
    public string SeedText { get; set; }
    public bool HasSeed { get; }          // a whole number from 0 to ulong.MaxValue
    public string? Busy { get; }          // "Making world 8", or null
    public string Message { get; }        // the last result or generator error
    public void Show(LevelData level, Func<Vector2f> playerPosition);
    public void NewWorld();  public void NextSeed();
    public void RerollGround(int zone);  public void RerollEnemies(int zone);  public void RerollAllEnemies();
    public void CheckWorld();  public void KeepWorld();
    public void Update();                 // on the game thread: finishes work, then calls open
}
public static void LevelFiles.SetOpenedWorld(string name);
```

- [ ] **Step 1: Write the failing tests**, in temporary folders with 2-zone worlds:

```csharp
[Theory] [InlineData("")] [InlineData("abc")] [InlineData("-1")] [InlineData("1.5")] [InlineData("99999999999999999999")]
public void JunkIsNotASeed(string text)            { tools.SeedText = text; Assert.False(tools.HasSeed); tools.NewWorld(); tools.NextSeed(); Assert.Null(tools.Busy); }
[Fact] public void ANewWorldIsMadeOnceAndOpenedAfterThat()     // second NewWorld leaves the bytes alone
[Fact] public void NextSeedAddsOne()                           { Assert.Equal("8", tools.SeedText); Assert.True(Directory.Exists(Path.Combine(worlds, "world-8"))); }
[Fact] public void KeepingCopiesTheWorldAndMakesItTheOpenedOne()
[Fact] public void KeepingTheSameSeedTwiceAddsANumber()        { Assert.True(Directory.Exists(Path.Combine(levels, "world-7-2"))); }
[Fact] public void AGeneratorErrorIsShownAndTheWorldStays()    { Assert.Contains("zone 2", tools.Message, StringComparison.Ordinal); Assert.Equal(before, Bytes(folder)); Assert.Null(opened); }
[Fact] public void CheckWorldReportsLostFloorsAndChangesNoTile()
```

In `GameSmokeTests`: `TheWorldTabDrawsTravelsAndRerolls` opens F1, draws the tab, clicks the picture, asserts that the player stands on a floor within 40 tiles of the click, rerolls the zone, and asserts that the editor is still open and Ctrl+Z changes no tile.

- [ ] **Step 2: Run to see them fail.** Run: `WorldToolsTests`. Expected: does not compile.
- [ ] **Step 3: Implement.** Long work runs in one background task; the buttons are off while it runs. `Update` rethrows everything except `WorldGenerationException`. The game's `OpenWorld(string path, Vector2f? standAt)` replaces the session and the editor as `StartLevel` does today, stands the player at `StandingPlace.Nearest`, and for a reroll keeps the editor and its tab open. A world opened from the tab does not write to the player's save until it is kept.

The tab follows the sketch in the design, with these exact texts. Its sidebar is 900 wide. The tab button is inside `#if DEBUG`.

| Where | Text |
|---|---|
| Zone line | `Zone 3 of 12: Giant forest`, and `changed by hand` when marked |
| Reroll ground, zone marked | `Your changes in this zone will be lost.` with buttons `Reroll anyway` and `Cancel` |
| Reroll enemies, zone marked | `Enemies you placed stay. One you deleted may come back nearby.` |
| Check passed / failed | `Every floor can be reached.` / `12 floors cannot be reached. They are red on the picture.` |

- [ ] **Step 4: Run to see them pass.** Run: `WorldToolsTests`, `GameSmokeTests`. Expected: all pass.
- [ ] **Step 5: Update `README.md`:** replace "Adding a level" with how to make, choose, change and keep a world.
- [ ] **Step 6: Commit:** `Choose and change worlds in the editor`.

---

### Task 14: Long run, speed, pictures and handover

**Files:**
- Modify: `App2d.Tests/Game/WorldGeneration/ManySeedsTests.cs`; anything the runs show to be wrong

- [ ] **Step 1: Add `EverySeedInARangePasses`**, which runs only with `APP2D_SEEDS=<first>-<last>` and applies `WorldRules` to each seed, reporting every failing seed at the end instead of stopping at the first.
- [ ] **Step 2: Run seeds 13 to 112** in the background, as four ranges one after another. Expected: 100 pass. A failing seed is a bug in a place or a route: fix the cause, then run all 100 again.
- [ ] **Step 3: Measure** in Debug at 1280 × 720 in the opened world, at three spots (cave, ground, high). Aims: a new world in about 5 s, a tick under 2 ms, a frame under 8 ms. Write the numbers down for the handover.
- [ ] **Step 4: Take pictures** from the game in a cave, on the ground and on a high stretch, for two zones of each recipe. Look at every one: no sky, grass or flowers inside, no enemy inside a wall, no bridge to nowhere.
- [ ] **Step 5: Run the full suite** (two halves). Expected: all pass.
- [ ] **Step 6: Commit** any corrections, then hand over: how to open the World tab, the three pictures, the measured numbers, and whether the victory pose is still there. The project is finished when the user has made some worlds, kept one, and played its first zone up and down.
