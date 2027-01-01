# App2d

A 2D engine library and a side-scroller that shows it in action.

| Project | What it is |
| --- | --- |
| `App2d.Core` | The library: math, geometry, curves, collision, physics, tiles, skeletons and animation, rendering, audio, input, and the window host. |
| `App2d` | The game. A side-scroller built on Core. |
| `App2d.EditorUi` | Shared Dear ImGui host and controls for the in-game editor, equipment screen, standalone demos, and ImageLab. |
| `App2d.Demos` | Standalone Person demo for trying animation clips, upper-body overlays, and body proportions. |
| `App2d.Tests` | Tests for Core and the game. |
| [Analyzers](Analyzers/App2d.Analyzers.slnx) | Roslyn analyzers, code fixes and their tests. |

For game development, open `App2d.slnx` and run `App2d`. The first build prepares the analyzers automatically.
Open `Analyzers/App2d.Analyzers.slnx` only when working on the rules or code fixes.

Browse the [Core geometry catalog](App2d.Core/Geometry/README.md) for the available shapes, curves and operations.

## The Crossing

Run a medicine delivery solo or bring up to three friends on a private LAN. Cut timber,
hitch the cart, rebuild a damaged span or freeze the water and race the thaw.
The river road has its own save, wildlife, craftable gear and trading posts.

On Windows with the .NET 11 SDK, run `dotnet run --project App2d -- --crossing`.
Tilt the Xbox right stick to open the [Crossing action wheel](CROSSING.md#xbox-controls). Use LB or RB to change pages and RT to confirm.
See [The Crossing guide](CROSSING.md) for keyboard controls, host setup and limits of the LAN playtest.
Starting without a mode flag still loads the campaign.

## Stampede

This branch adds a timed rescue and free play in existing worlds. On Windows with the .NET 11 SDK,
run `Stampede.cmd` or choose a mode below. Press Enter or Xbox A to start.

```powershell
dotnet run --project App2d -- --wild
dotnet run --project App2d -- --wild world-1
```

The first command creates a temporary trail. Free three triceratops calves and beat your time.
The second lets you experiment with wildlife and boulders in World 1 without a timer.
Neither command loads campaign progress. Starting the game normally plays the original campaign.

| Default input | What happens |
| --- | --- |
| Hold B or click and hold the right stick | Pull in a nearby boulder. The gold ring shows full power. |
| W / S or left stick up / down | Aim high or low. Release B or the right stick to throw. Try a low bank shot. |
| H or click the left stick | Call a charge toward your position. Jump over the horns or block. |
| T | Drop five rocks ahead. Grab one on the bounce. |
| Shift | Dash into stones to kick them. |
| F4 | Return to the start of the run. |

The gold fasteners show the strength of a pen. A fully charged direct hit can break all three.
Sword strikes, spell impacts and charging adults can break wood too. Raptors hunt calves and the
player. Adults brace before a charge. Thunder scatters families and gusts bend shots. The clock
stops at the last release, so you can keep experimenting afterward.

The trail, sky, weather, animals, stones, effects and pens use geometry drawn in code.
The original renderer, cast, equipment and assets are shared with the base game.
The optional simulation lives in `App2d/Simulation/Wilds`. Set `WorldSetup.Wilds` to
`FrontierLayout.Roaming` to populate the area around the player, or leave it null to disable wildlife.
For fixed layouts, edit the animals and stones in [RiverRoad](App2d/Levels/RiverRoad.cs) or
[RescueTrail](App2d/Levels/RescueTrail.cs). Crossing saves and network updates match animals by spawn order.

Run the wildlife and layout tests on Windows with

```powershell
dotnet test App2d.Tests --filter "FullyQualifiedName~WildlifeTests|FullyQualifiedName~StoneFieldTests|FullyQualifiedName~FrontierTests|FullyQualifiedName~CrossingSessionTests|FullyQualifiedName~RiverJourneyTests"
```

## Running

```powershell
dotnet run --project App2d
```

plays the opened world from the saved game. `Assets/Static/levels/open-world.json` names it. To play any other level without
saving progress, give the name of its folder there, or the path of its `world.json`:

```powershell
dotnet run --project App2d -- --level path/to/world.json
```

### Pause and settings

Press Xbox `Menu`, `P` or `Esc` during play to resume, open Settings or quit to desktop. Quitting asks for confirmation.
Use the D-pad, left stick or arrow keys to move through the menu. Press `A` or `Enter` to select, or click a control.

In **Settings → Controls**, select a cell and press the new button or key. An occupied control swaps with the selected one.
Press `X`, `Delete` or right-click a cell to clear it. While assigning a button, `Menu` or `Esc` cancels so you can bind `B` too.
Each action has one Xbox binding and two keyboard bindings. Reset either device independently.
The left stick still moves and climbs, and left and right clicks always use the corresponding hands.

Switch to **Audio** with `LB`/`RB`, `Tab` or the mouse. Adjust master volume, sound effects and music with left/right or drag a slider.
Use `B`, `Esc` or **Save & back** to save the settings to `%LOCALAPPDATA%\App2d\settings.json`.
Crossing has its own bindings and two extra settings tabs, **Field** and **Powers**. Audio settings apply across games.
Progress stays in `save.json`. A save of another world is not used, and stays there until you reach a save point.

### Default controls

| Action | Xbox | Keyboard |
| --- | --- | --- |
| Move | Left stick or D-pad left/right | A/D or left/right arrows |
| Climb | Left stick up/down | W/S or up/down arrows |
| Jump | A | Space |
| Dash | LB | Shift |
| Left / right hand | LT / RT | F / Q |
| Spell slots 1–4 | X / Y / B / RB | C / V / R / G |
| Mount or dismount | D-pad up | E |
| Equipment | View | F7 |

The hero starts with a sword and round shield. With a bow equipped, hold its button through the draw to fire one arrow, then release to ready the next. Each shot costs 30 energy. An empty hand punches.
The sword and falchion share a three-cut combo, the spear and short spear share a thrust, and the bearded axe and war hammer share an overhead swing. The weapon catalog sets each item's art, reach, damage and swing speed.
Stand still to start a spell. Once casting, you stay in place and can't turn, jump, dash, use weapons, or mount until the cast finishes. Taking damage interrupts the cast without spending energy. You can only cast or hold one spell at a time.
The Sidescroller starts with Energy Bolt, Explode, Greater Heal and Telekinesis. Lightning remains in **Equipment → Spells**. Each binding stays with its slot when you change equipment.

Hold **RB** to lift the nearest reachable stone with a turquoise mark. Aim with the **right stick** and release **RB** to throw. Tap **RB** for a quick forward throw. On keyboard, hold **G** and aim with **I/J/K/L**. Rocks shatter on impact and return after five seconds.
Tap to fire when the cast finishes, or keep holding to save the blast. Once the bar fills, you can move, attack, or take a hit without losing it. Release to fire in the direction you face.
Keep holding a healing spell to repeat it.
Open or close equipment with `View` or `F7`. Drag a weapon to either slot, drag between slots to swap them, or right-click to unequip.
The hero starts without armor. The first six inventory rows hold Leather, Studded Leather, Ringmail, Chainmail, Platemail and Bone.
Each row runs from Head through Neck, Body, Arms, Gloves and Legs. Ringmail leaves its Head cell empty.
The last row has four standalone helmets. Double-click a piece to equip it. You can mix sets.
The wizard robe and crimson cape fit over armor. The wizard hat swaps with your helmet in the Head slot.
On a controller, move the cursor freely with the left stick or step between slots with the D-pad. Hold `A` to drag, then release over a highlighted slot to move or swap the item. Green checks mark compatible gear slots. Double-tap `A` or press `X` to equip or unequip. Press `A` on Close to return to the game. `B` cancels a drag or closes equipment.
Tools: `F1` level editor, `F2` map list (levels with several maps), `F3` jump arcs, `F5` debug panel, `F6` resource browser, `F7` equipment.

## The game

The game shares the five top-level namespaces below. Files import subfolder namespaces such as `App2d.Simulation.Level` as needed.

| Folder | What is in it |
| --- | --- |
| `Simulation` | `World` and everything it steps: the player, enemies, combat and the level. No drawing, no sound, no files. |
| `Cast` | Who is in the game: the hero and every enemy type, as data. |
| `Views` | Everything that draws the world and plays its sounds. |
| `Levels` | Reading and writing level files. |
| `Editor` | The in-game level editor and debug windows. |

`SideScrollerGame` owns what lasts for the whole run (sound, music, the save file, the tool windows) and one
`LevelSession` at a time. A `LevelSession` is one level in play: a `World` plus its views. The game restarts the level by
replacing the session.

Each tick the game calls `World.Step(command)`. What happened in that tick is in `World.Events`; the views read the
level, the player and the enemies directly and react to those events.

### Making, changing and keeping a world

World 1 is one continuous road through 23 named areas. In a Debug build, press `F1` and choose **World** to
edit it or try a new layout. The game waits meanwhile, and `F1` goes back to playing.

- **Move places** by reordering [overworld.json](Assets/Static/levels/overworld.json). Each entry has a unique name,
  a kind, a width in 32-tile chunks and the height of its central clearing in tiles. The generator joins the clearings
  with ramps. If a climb is too steep, widen either area or bring their heights closer together. Keep the name to
  keep its random seeds. An optional `entrance` draws a barred gate for a future dungeon.
- **Tune fights** in [encounters.json](Assets/Static/levels/encounters.json). Lower `tilesPerEnemy` for more enemies.
  The target is the area width divided by that number, rounded and capped by `limit`. Each weight is relative to
  the others in its pool. Available space and safe distances can reduce the count. Towns have a hostile limit of zero.
- **Place wildlife** with the optional `animals` list in the same file. Each entry requests one defensive animal per
  area where space permits. Repeat a key to request more of that animal. These placements leave the hostile
  count unchanged. Animals roam near home and only fight back after taking damage. Birds flit and rabbits hop,
  so a standing sword swing can catch them in the air.
  After changing this file, use **Reroll enemies** on the World tab. These are initial placements. No timer runs.
- **Preview a layout** with an unused seed in the editor or run the command below in the repository root.
  The output folder must be new. Inspect its `picture.png` and try it with `--level`. A full rebuild replaces hand
  edits, so keep a copy of the current folder before replacing the four generated files in `Assets/Static/levels/world-1`.

```powershell
dotnet run --project App2d -- --generate-overworld "$PWD/Assets/Static/levels/overworld.json" "$PWD/artifacts/layout-preview" 1
dotnet run --project App2d -- --level "$PWD/artifacts/layout-preview/world.json"
```

- **Make:** type a seed and press **New world**, or press **Next seed** until you like the start. New worlds go to
  `artifacts/worlds/world-<seed>`, which git ignores. A seed that you used before opens its world as you left it.
  **Back to your world** opens the one in `open-world.json` again, at the save point you reached last.
- **Look around:** click a spot on the picture to go there. The white dot is you.
- **Change by hand:** paint tiles and place things on the other two tabs. Every change is saved at once, and `Ctrl+Z` takes it back.
- **Slopes** rise or fall one tile from left to right. In **Tiles**, paint **Slope up** or **Slope down** across a row.
  Five adjacent matching tiles make a single 5:1 ramp. Start the next run one row higher or lower to keep going.
  Splitrock Pass has long runs of connected ramps.
  **Check world** still treats each slope tile as a full block.
- **Make a zone again:** the tab names the zone you are in. **Reroll ground** replaces everything in it. If you changed the zone by hand,
  it asks first, and keeps the map from before as `level.before-reroll.db` until you reroll such a zone again. A zone that you did not
  change leaves no copy, so however often you reroll, that file has what you made last. **Reroll enemies** changes no tile and
  leaves alone what you placed, moved or changed, but one you deleted may come back nearby. **Reroll all enemies** does the same in
  every zone, and first names the zones that you changed by hand. `Ctrl+Z` takes none of this back.
- **Check:** **Check world** marks every floor that cannot be reached from the start in red. Use it after changes by hand, or
  after changing how the hero jumps. It changes nothing.
- **Keep:** **Keep this world** copies the world to `Assets/Static/levels` and names it in `open-world.json`, so the game opens it from
  now on. You go on in the copy. It never replaces a folder, and only the world that the game opens saves your progress.

A world is a folder. `world.json` has its name, the text of its briefing screen, its camera zoom and backdrop, and what the generator
planned. `zones.json` names its zones and the tips shown in each. `level.db` is the map with everything in it, and `picture.png` shows it.
The area catalog is in [Overworld](App2d.Sidescroller/WorldGeneration/Overworld.cs). Append new kinds to preserve the
tile indices in existing maps. [Terrain colors](App2d.Sidescroller/WorldGeneration/AreaPalette.cs),
[decorations](App2d.Sidescroller/Views/Views/Level/AreaArt.cs) and
[parallax](App2d.Sidescroller/Views/Views/Level/AreaBackdrop.cs) can change without regenerating terrain.

### Adding an enemy

Write its `EnemyType` factory in `Cast` and register its key and factory in `Roster.EnemyDefinitions`.
Levels place it by that key and the level editor lists it.

### Hero animation and combat

[HeroDirector](App2d/Animation/HeroDirector.Playback.cs) samples the live skeleton on simulation ticks.
Hurtboxes and shields read `GameplayPose`. A swing uses `PoseForHit` so its final contact still uses the
outgoing attack when the next action starts on the same tick.

[HeroPresentation](App2d/Views/Hero/HeroPresentation.cs) belongs to the view. It copies the sampled pose
into reusable storage for facial reactions. Hitstop, briefings and celebrations can sample a different
frame without advancing the combat clock. [LevelSession](App2d/LevelSession.cs) connects the existing
damage events to the visual reactions and sound cues.

When an animation should move a hitbox, edit the gameplay clip or stance. When it should only change
what the player sees, apply the effect in the view.

### Reusing the animated person

[App2d.Core.Library.Actors.Humanoids](App2d.Core/Library/Actors/Humanoids) supplies the rig, body, face and clips.
The [Person demo](App2d.Demos/PersonDemo.cs) uses them without a reference to the game.
Use `PersonBody.Standard` for display, or pass `PersonContacts` to enable individual colliders.

```csharp
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Library.Actors.Humanoids;

var body = PersonBody.Build(contacts: new PersonContacts { RightHand = CollisionMask.Layer(1) });
var pose = CharacterPose.Sample(PersonSkeleton.Skeleton, HumanoidClips.Walk, 0.25);
```

Only the right hand has a collider here. The caller decides what that layer means.
The game assigns its attack and hurt layers in [PersonBuild](App2d/Cast/Roster.Humanoid.cs).
Clips provide timing markers such as `strike` and `release`. Game code handles damage and projectiles.

### Reusing creatures

[Core's library](App2d.Core/Library/Actors) also includes horses, bulls, bears, wolves, hawks, toads,
undead bodies and elementals. [Hybrids](App2d.Core/Library/Actors/Hybrids) combines these rigs into
centaurs, minotaurs and winged characters. The default bodies have no colliders.

```csharp
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Library.Actors.Quadrupeds;

var wolf = QuadrupedBodies.Wolf(new() { Jaw = new(CollisionMask.Layer(2), "sensor") });
var pose = CharacterPose.Sample(QuadrupedSkeleton.Wolf, QuadrupedClips.Snap, 0.25);
```

Here only the jaw has a sensor. Build the body once and reuse it as the pose changes.
The game assigns its own layers and groups in [CreatureBodies](App2d/Cast/CreatureBodies.cs).
[Roster.Beasts](App2d/Cast/Roster.Beasts.cs) decides when a bite connects and how much damage it deals.

### Dressing a character

[EquipmentArt.Standard](App2d.Core/Library/Equipment/EquipmentArt.cs) supplies clothing, armor, weapons and props
with built-in materials and empty collider lists. A demo can use it with just a reference to Core.
Binding a shared `CharacterPart` to a mount makes an `Attachment`.

```csharp
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Equipment.Weapons;

var cuirass = ArmorSet.Leather.Bind("cuirass", PersonSkeleton.BodyArt);
var sword = EquipmentArt.Standard.Part("weapons/sword").Bind(PersonSkeleton.RightGrip);
var shield = EquipmentArt.Standard.Part(ShieldArt.Round.PartKey).Bind(PersonSkeleton.LeftGrip);
```

For a separate catalog, define `CharacterPart` and `RenderMaterial2D` on a `ResourceCatalog2D`, then
create one `EquipmentArt` for it. Supply a function from part key to colliders to make selected pieces
interactive. [GameResources](App2d/GameResources.cs) uses the weapon catalog for those assignments.

Add the face, hair and default outfit to `Worn` in the roster. For a yellow shirt with orange spots,
give the shirt its color and use an effect for the pattern.

```csharp
var shirt = PersonWardrobe.Shirt("#ffdc38", effects: [
    new EllipticalSpotsEffect("#ff8600", Seed: 7, Count: 6, Radii: new(.035f, .05f))
]);
var worn = shirt.Wear(PersonSkeleton.BodyArt);
```

For a custom build, give the shirt the same `torso` and `width` as the body. Each piece's layer is relative to its
mount. Smaller values sit closer to the camera. This lets a shirt sit under a cuirass and a robe over it.
Use `Worn.Behind` when the back view needs different art.

The player's [wardrobe](App2d/Views/Hero/Wardrobe.cs) decides what can be equipped together. Each set has its
own file in [Library/Equipment/Armor](App2d.Core/Library/Equipment/Armor) for colors, markings, headgear and foot coverage. Most use the outlines in
[ArmorParts](App2d.Core/Library/Equipment/Armor/ArmorParts.cs). [Bone](App2d.Core/Library/Equipment/Armor/Bone.cs) supplies its own skeleton artwork.
[ExtraHelmets](App2d.Core/Library/Equipment/Armor/ExtraHelmets.cs) defines the standalone helmets. Open headgear hides the hair and keeps
the animated face visible. [ArmorArt](App2d/Views/Hero/ArmorArt.cs) groups the shoulder and arm
mounts into Arms and the hip and leg mounts into Legs. Platemail legs also cover the feet. Each mount still animates
independently.

### Changing weapons and projectiles

Edit [WeaponParts](App2d.Core/Library/Equipment/Weapons/WeaponParts.cs) for held artwork and
[ShieldArt](App2d.Core/Library/Equipment/Weapons/ShieldArt.cs) for shield designs. Define attacks, timing and ammunition in
[WeaponCatalog](App2d/Cast/WeaponCatalog.cs). Each entry registers [WeaponRules](App2d/Cast/WeaponRules.cs)
for gameplay and a separate `WeaponDefinition` for presentation. Use `WeaponCatalog.Rules(id)` in simulation.

[WeaponShapes](App2d.Core/Library/Weapons/WeaponShapes.cs) supplies outlines and release points.
[WeaponGeometry](App2d/Cast/WeaponGeometry.cs) assigns combat layers and
[MetalShields](App2d/Cast/MetalShields.cs) sets guard widths and bash offsets. Assign a
`LaunchPoint` to each ranged entry and give its ammunition a `ProjectileId`. To swap an arrow or thrown
weapon in flight, change the part binding in [ProjectileArt](App2d/Cast/ProjectileArt.cs).
[ShotViews](App2d/Views/Combat/ShotViews.cs) centers that artwork on the moving collider. Changing the
artwork leaves the launch point, hitbox and trajectory alone. The bow and both centaur archers share one arrow.

### Inventory and equipment

[EquipmentCatalog](App2d/Cast/EquipmentCatalog.cs) defines the starting bag layout and hand assignments.
[EquipmentState](App2d/Simulation/Equipment/EquipmentState.cs) owns each player's items, equipment and spell slots.
Use its equip, swap and move methods to change the loadout. The level session listens for loadout changes and
updates the arsenal. Moving an item between bag cells leaves the active loadout alone.
[Wardrobe](App2d/Views/Hero/Wardrobe.cs) looks up icons and worn attachments by item ID.

### Changing spells

Edit [player-spells.json](Assets/Static/gameplay/player-spells.json) for balance.
[SpellCatalog](App2d/Simulation/Player/SpellCatalog.cs) maps each spell to a delivery type and the values it
uses from [SpellTuning](App2d/Simulation/Player/SpellTuning.cs). The equipment screen gets its names,
labels, descriptions and colors from [SpellPresentation](App2d/Views/Hud/SpellPresentation.cs).

[SpellCaster](App2d/Simulation/Spells/SpellCaster.cs) handles input, energy, interruptions, healing and
release. The world resolves damage before completing the cast, so the last tick can still be interrupted.
[SpellTargeting](App2d/Simulation/Spells/SpellTargeting.cs) finds the nearest visible opponent or a miss point.
[TargetedSpells](App2d/Simulation/Spells/TargetedSpells.cs) applies the strike or status to that target.

[SpellProjectiles](App2d/Simulation/Spells/SpellProjectiles.cs) registers ordinary projectile spells and
tracks their flights. Sticky charges and meteor swarms keep their own timers. The player's full snapshot
includes in-flight shots for drawing. Pose selection reads cast progress without copying the projectile lists.

### Changing effects

The [spell artwork](App2d.Core/Library/Effects/Spells) draws into [ICanvas2D](App2d.Core/Rendering/ICanvas2D.cs).
The game passes its live `Renderer2D`. A preview can build the same effect with just Core and a reusable mesh.

```csharp
using App2d.Core.Library.Effects.Spells;
using App2d.Core.Rendering;

var mesh = new LayeredMesh();
MeteorArt.DrawImpact(mesh, position: default, fade: .75f);
```

Call `mesh.Clear()` before sampling the next frame. Positions, radii, and stroke widths all use the mesh's
own units (world units when drawn onto `Renderer2D`). Optionally set `PixelsPerUnit` as a tessellation LOD hint
for curve and round-cap segment counts; leaving it at `0` uses standard detail.

[AirJumpArt](App2d.Core/Library/Effects/AirJumpArt.cs) draws its launch cloud and trailing wisps onto `ICanvas2D`.
The view samples the player's feet at `TrailTimes`. [PoisonArt](App2d.Core/Library/Effects/PoisonArt.cs)
defines the cast, impact, aura, tick burst and character tint. [StatusEffectsView](App2d/Views/Combat/StatusEffectsView.cs)
selects the artwork and supplies the target bounds and a stable seed. Damage and tick timing stay in the simulation.

Spell sounds and the healing loop live in
[SpellAudio](App2d/Views/Audio/SpellAudio.cs). [SpellView](App2d/Views/Hero/SpellView.cs) coordinates
the [cast, projectile and impact views](App2d/Views/Spells) in draw order. Short-lived effects use
[TimedEffects](App2d/Views/Effects/TimedEffects.cs) to expire independently.

### Game resources

`GameResources.Shared.Get<T>(name)` returns the shared definition for a typed resource key. Render, physics and surface
materials, meshes, clips, sound cues and gameplay tuning support JSON under `Assets/Static`. Skeletons, character parts,
combatants, enemies and weapons use C# factories. Before starting a session the game discovers and validates its catalog,
including surface material references and sound cue stems. Duplicate definitions report the key and its sources.
`GameResources` requires `gameplay/player-spells.json`.
When adding a file to a folder shared by several kinds, such as `gameplay`, declare its type with `RequireFile<T>(name)`
in the catalog setup. A successful load is cached for the life of the catalog.

For example, the falchion is registered as a mount-independent `CharacterPart` (`weapons/falchion`) in
[WeaponParts.cs](App2d.Core/Library/Equipment/Weapons/WeaponParts.cs) using 2D shapes with extrusion `Thickness`.
Each hand or inventory icon binds that shared part to its own mount. The blade uses the built-in paint by default.
To customize it, add `Assets/Static/materials/render/falchion/blade.json` before the game creates its catalog.

Level objects save a named material as `materialKey`. Loading resolves the key to a shared definition in the catalog.
An object with its own inline `material` saves that definition directly.

For simulation, [MaterialProfiles](App2d.Core/Library/Materials/MaterialProfiles.cs) provides reference values for
mass, buoyancy, flammability and conductivity. For example, `MaterialProfiles.Get(Material.Wood).Scaled(4)` gives
a piece of wood four times the reference mass. [ContentMaterials](App2d/Simulation/Level/ContentMaterials.cs)
maps game keys to profiles. Each game decides how to use the values, such as how fire spreads in
[MatterField](App2d/Simulation/Crossing/MatterField.cs). Rigid body contacts still use `PhysicsMaterial2D`.

### Drawing shapes with effects

`renderer.Draw(shape, material, localToWorld)` draws a flat shape. Pass an ordered array of effects as the fourth
argument to decorate or deform it. Keep that array with the artwork so repeated draws share the prepared geometry.
`CharacterPart.FromShape`, `Attachment.Shape`, and `Attachment.Skin` accept the same array through `effects`.

```csharp
ImmutableArray<RenderEffect2D> hide = [
    new EllipticalSpotsEffect("#765033", Seed: 17, Count: 3, Radii: new(.04f, .03f))
];
renderer.Draw(torso, yellowMaterial, localToWorld, hide);
```

A `MarkingEffect2D.Prepare` callback appends colored shapes in rest coordinates. The painter clips them to the
surface and caches the cuts for that shape, effect array, and tessellation detail. A `VertexEffect2D.Deform`
callback receives a surface vertex and frame time in seconds and returns its new position. Effects run in list order
within each stage. Markings follow their parent triangles and the outline follows the displaced boundary.
`WaveEffect2D` moves existing vertices, so the geometry needs vertices wherever you want it to bend.

## Tests

```powershell
dotnet test App2d.Tests
dotnet test Analyzers/App2d.Analyzers.slnx
```

`GameSmokeTests` boots the real game without a window, plays a small level and the start of the opened world from scripted keys and draws them.
Set `APP2D_SMOKE_DIR` to a folder to keep the frames as PNGs and a trace of the run; the run is deterministic, so two
builds can be compared file for file.
