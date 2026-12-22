# Open world generator: design

Date: 2026-12-21. Status: approved 2026-12-21.

## What this is

App2d stops being a list of levels with a flag at the end. It becomes one large world that you mostly cross left and right, at about three heights: caves, ground, and mountains or treetops above.

A generator makes the world from a seed. You change the seed until you like the start, keep that world, and fix single tiles by hand in the F1 editor.

**Why:** the current maps were a proof of concept, and building a large world by hand is too much work for one person. The generator makes a decent first version that is quick to change.

## Goals

- One seed makes a whole playable world in a few seconds.
- You choose a world by looking at a picture of it, then by walking in it.
- Every floor of five or more tiles can be reached from the start, and you can get back.
- Every change of height makes sense where you stand: a cave mouth, a shaft, a slope, a tree, a tower, a ladder. The whole world only has to make rough sense.
- You can reroll one zone and leave the rest alone, including tiles you changed by hand.
- Jump numbers can change later. The generator reads them from `Traversal`, and an existing world can be checked again.
- A new zone is one recipe. A new kind of place is one class.

## Not in this project

These come next, in this order, each with its own design:

1. Sky: scenery per zone, fades between zones, wind-blown particles.
2. Decoration and art: props, more tiles, and the third seed for doodads. It starts from the tile art script in git (`e3a5f0f5^:tools/TileArt`).
3. Doors to small side areas.
4. Slopes.

Also not here: areas locked behind abilities, quests, an in-game map for players, and worlds that grow while you play.

**This has failed if** it feels like random noise (the August generator), or like the same 40-tile piece again and again (the October one).

## Ways to build it

1. **Random terrain, then fix it.** Quick to write, but nothing has a purpose. This is what the August generator did.
2. **Stitch hand-made rooms together.** Each room can be very good. It needs dozens of rooms before the world looks varied, and they must be redone when the jumps change.
3. **Plan first, then build each place from rules.** Decide the zones, places and routes, build them, then test them with the real jump numbers. The weak point is variety, because it is only as varied as its rules.

**Picked: 3.** This is what the preview did. Hand-made rooms can still join later as one more kind of place that stamps a saved piece of map.

The world is made once and saved as ordinary files, not made again at each start. Otherwise there would be nothing to edit by hand.

## The world

**Size:** 4,800 × 300 tiles, 12 zones, about six minutes of nonstop running from end to end. The size is one number. The preview worlds are half this wide. A copy of the preview widened to this size made a world in 2–3.5 seconds, including checks and picture, with its generator code compiled with optimisation on.

**Heights**, in tiles from the local ground line, which itself wanders about 12 up or down over long distances:

| Stretch | Height | What is there |
|---|---|---|
| High | 35 to 58 above | mountain tops, treetops with plank bridges, tower and roof bridges |
| In between | 8 to 27 above | rock arches, ledges, tunnels halfway up a mountain |
| Ground | 0 | the main route, always walkable from end to end |
| Shallow | 10 to 15 below | burrows, cellars |
| Caves | 25 to 45 below, pockets to 60 | tunnels, caverns, deep loops |

A high crossing between two zones lies 24 to 38 above, where the places on both sides can meet it.

- High and cave stretches start, stop and overlap. Neither runs unbroken across the world.
- From any spot on the ground there is a way up and a way down within 250 tiles, inside the same zone. A way up leads to at least 40 tiles of floor that is 20 or more above the ground. A way down leads to the same, 20 or more below. An arch or a burrow does not count.
- The ground route goes through a mountain by tunnel. The climb goes over it.
- The first 90 tiles are gentle: no enemies, no pits, and a save point beside the start. The first zone is never a mountain.

**Zones** are 320 to 480 tiles wide, and their borders fall on chunk borders (multiples of 32). Two neighbours are never the same kind. The first four recipes are Giant forest, Mountain range, Old kingdom and Ruined city. A mountain takes its rock from a neighbour's era.

A recipe is a C# record that holds:

- names to pick from, and a theme (`prehistoric`, `medieval` or `wasteland`)
- ground, wall and back wall tilesets
- how rough the ground is
- which kinds of place it uses, and how often
- a pool of enemies, each marked easy, medium or hard

Music follows the theme. Today `soundtrack.json` is matched by zone id, which cannot work with three forests in one world. `Zone` and `zones.json` get a theme, and music uses that.

**Kinds of place** in the first version:

- Ground: terraces, rock arch, spike pit, small ruin with an inside
- Down: cave mouth, tunnel, cavern, shaft, burrow, deep loop
- Up: mountain, giant tree with bridges, castle tower with bridges, ruined building with girders
- Extras: a lift shaft in towers, ruined buildings and mountains; grip walls on some cliffs and shafts

The preview's towers and deep loops all looked alike. Towers, buildings and deep loops each need at least three clearly different shapes.

## How it is made

The generator lives in the game project, in its own folder, because it needs `Traversal`, `GiantTree`, `Roster` and `LevelDatabase`. It does not need graphics.

1. **Plan the world.** The world seed picks the zones and the ground line. It also fixes the *gates*: at each zone border, the ground height, and whether a cave or a high route crosses there and at what height.
2. **Build each zone.** A zone uses its own seed and works only between its two gates. It places its kinds of place, then the routes that join them. This is what makes it safe to reroll one zone.
3. **Check each zone** (next section).
4. **Fill it.** Save points, horses, then enemies, only on floors the check has reached.
5. **Save it** as a normal world folder, with a picture.

**Doorways.** Each kind of place says where its doorways are, and a route ends exactly at a doorway. In the preview, tunnels were aimed at a room and sometimes missed it. That looks like the main cause of its repair ladders, some of them 44 tiles long.

**One drawing surface.** Places never write tiles directly. They ask one surface for ground, steps, hollows, planks, ladders and back walls. Slopes can then be added later in that one class.

**Seeds.** Each zone has a ground seed and an enemy seed. At first both come from the world seed. Each step draws its own random numbers from the seed, the step's name and the zone, so a doodad step added later changes neither ground nor enemies. The seeds are saved in `world.json`. A later version of the generator may make a different world from the same seed. Saved worlds are files, so they do not change.

## The reach check

It starts from every standing place and tries walking, falling, climbing, dropping through planks and a set of jumps, using the numbers in `Traversal`. It then keeps the places that can be reached from a starting point and also lead back to it.

**Each zone must pass on its own.** Two things must be true inside a zone:

- The ground route can be walked both ways between its two gates.
- Every floor can be reached from that ground route and leads back to it, without leaving the zone.

If every zone passes, the whole world passes. A cave or high route may still cross a gate, at a floor height both sides share, but neither side may need the other for its only way out. So rerolling one zone can never strand floors in the next one, and hand edits elsewhere cannot make a reroll fail.

- It uses a single jump only. Double jump, wall grip and moving platforms are extra routes, never the only one.
- Normal steps are at most 3 tiles, because a standing jump rises 4.6. Anything above 4 gets a ladder or planks.
- A floor that fails may get a ladder of at most 12 tiles. If that is not enough, the place is built again with its next seed, up to eight times. After that, making a new world stops with an error that names the seed and the spot. A reroll that fails keeps the old zone and says why.

The preview's check was never compared with the real player. The real one must be: a test replays 200 of its jumps in a real `World` and confirms where the player lands.

## Enemies, horses and save points

- Each zone draws four to six kinds of enemy from its recipe's pool, so two forests do not have the same enemies.
- Zones 1 and 2 use easy enemies. Zones 3 to 6 add medium ones. The rest use all.
- There is about one enemy per 35 to 40 tiles of floor, alone or in groups of up to three. None stands within 14 tiles of a save point, and each needs a floor and headroom that fit its body.
- Save points are 150 to 300 tiles apart along each route. Every cave stretch and high stretch longer than 150 tiles has one.
- There is a horse near the start, and about one in every third zone after that, on open ground.
- The lift is `canyon-lift.json` from the old `cavern` level: 3 tiles wide, straight up 10 tiles. It moves to `Assets/Static/levels/objects`, which every world can use. A lift shaft is built to fit the lift's travel, always beside a ladder or planks. Other moving objects are placed by hand.

## Back walls

In the preview, caves showed blue sky, grass and flowers. Fixing that is part of this project, because only the generator knows what is inside.

- Each cell can also have a back wall. `TileCell2D` grows from 8 to 16 bits: 4 for the kind, 4 for the tileset, 5 for the back wall (none, or one of 16 tilesets), and 3 spare for slope shapes.
- `TileRunCodec` and the database format change to match (version 4). There is no converter, because the old levels go away.
- A back wall is the tileset's fill drawn darker, behind everything except trees. It takes the `Scenery` place in `DrawLayers`, which only the goal's flag uses. `TextureShader2D` needs a colour for this.
- Grass and small trees need open sky, so `GrassPlacement.HasGrass` is false where the cell above has a back wall.
- Five of the six tilesets have grass drawn into their top edge. Those five get a plain edge picture for floors that have a back wall above them.
- The tile editor gets a back wall brush. Painting a tile keeps its back wall, and painting a back wall keeps its tile.

## Choosing and changing a world

The F1 tool window gets a third tab beside Tiles and Things. It exists in Debug builds only.

```
Tiles | Things | World

World seed [    7 ]   [New world]  [Next seed]
+--------------------------------------------------+
|  picture of the whole world, in three rows       |
|  click a spot to go there                        |
+--------------------------------------------------+
Zone 3 of 12: Giant forest          changed by hand
  [Reroll ground]  [Reroll enemies]
[Reroll all enemies]  [Check world]  [Keep this world]
```

- **New world** and **Next seed** write to `artifacts/worlds/world-<seed>`, which git ignores, and drop you at its start. If that folder already exists it is opened, never overwritten.
- **Keep this world** copies the folder to `Assets/Static/levels/world-<seed>` and makes it the world the game opens. It never replaces an existing folder. If the name is taken, it adds a number.
- **Reroll ground** rebuilds one zone: its tiles, trees, save points and enemies. If the zone was changed by hand, the button first says those changes will be lost, and the database as it was is kept as one backup copy. A zone that nobody changed leaves no copy, so the backup always has the last work by hand that was given up.
- **Reroll enemies** changes no tiles. It replaces only enemies the generator placed. An enemy you placed, moved or changed is yours and stays. One you deleted may be replaced by a new one nearby, and the button says so if the zone was changed by hand.
- After a reroll the world reloads and you stand where you were, or on the nearest floor.
- **Check world** runs the reach check from the start, over the whole world as it is now, and marks unreachable floors in red on the picture. Use it after editing by hand or changing the jumps. It reports only. It never edits your world.

To support this, the database keeps two kinds of mark. The editor updates both when it saves:

- each zone that was changed by hand, by editing tiles or by placing, moving, changing or deleting a thing
- each thing that the generator placed and nobody has touched since

**Giant trees become things.** Today they live in `giant-trees.json`, outside the database, and the editor cannot touch them. They become a thing type like any other, so you can place, move and delete them with F1, and the marks and the backup cover them. The thing's position is the tree's root, and its shape comes from that position, so moving a tree changes its shape. The size ranges move into code. `giant-trees.json` and its reload button go away.

## What goes away

- The goal: thing type, flag, guardian, `GoalReached`, the cleared screen, the victory pose and its sound.
- `campaign.json`, and `Completed` in the save file. A small file names the world that the game opens.
- The `cavern` and `ember-crossing` levels. Tests that only need some level build a small one in code. Tests of those levels' own layout are deleted.

**The world the game opens until one is kept:** the step that changes the cell format also commits a stand-in world, made from the first seed that passes. The generator must therefore work before that step. Keeping a world replaces the stand-in as the one the game opens.

What stays: `--level <path>` still opens any world folder. The briefing remains as a plain start screen. The objective panel shows the zone's name and hints, without an objective line. If a save names a save point that is gone, the player starts at the world's start, as today.

## Speed

- Terrain, plants and tile pictures are cached per chunk and never released. In a world this size that must change: chunks far from the camera are dropped.
- Aims for a Debug build on this machine: a new world in about 5 seconds; game logic under 2 ms a tick and drawing under 8 ms a frame at 1280 × 720. The preview measured about 1 ms and 2–5 ms, in a world half as wide.
- The 5 seconds is an aim, not a pass or fail. If a new world takes longer than 10, compile the generator with optimisation on in Debug, or check zones at the same time, before making the world smaller.

## Finished when

- 12 different seeds pass in the normal tests, and 100 pass in one longer run before handover. Passing means: every floor of five or more tiles is reachable both ways, no repair ladder is over 12 tiles, there is a way up and a way down within 250 tiles, and every enemy fits where it stands.
- The same seed gives the same world twice.
- Rerolling one zone's ground changes nothing outside that zone. Rerolling enemies changes no tile, and leaves hand-placed enemies alone.
- The replayed jumps land where the check said.
- Walking the world from end to end keeps the number of cached chunks bounded.
- Real game pictures from a cave, the ground and a high stretch show no sky or grass inside, checked by eye.
- The user has generated some worlds, kept one and played its first zone, both up and down.

## Rules for the builder

- The game must run after every step of the plan.
- Work in the main checkout, on `main`, and do not push.
- On 2026-12-21 the checkout held 36 modified files that belong to the user. Removing the victory pose touches one of them, `HeroPresentation.cs`. Remove the rest of the goal on schedule. If those files are still not committed at the end, leave only the pose and say so.
- Keep changes to `App2d.Core` small: the cell format, what reads it, and the colour on `TextureShader2D`.
- Bad data should crash with a clear message. Do not catch it and carry on.
- The preview's code is in `artifacts/world-preview/generator-source`. Use it for ideas and numbers. Do not copy it in: it was written to be thrown away and has the faults listed here.

**Left to the builder:** class and file names, the exact numbers that shape each place, which enemy is easy, medium or hard, and the five plain edge pictures.
