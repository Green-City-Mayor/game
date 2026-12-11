# Previewing replacement 3D art inside the game

How to test open-source building models (KayKit, Kenney, Sketchfab CC BY) against the real
Level 1 scene, without committing anything. Done once on 2026-10-26; results in
`TestResults/kitpreview/` (`before-*.png` vs `after-*.png`).

## Lesson first

Do not judge art with an offline Python renderer. A flat-shaded PIL render (tried in
`_local\kaykit\city-builder-bits\level1_scene.py`) looked dull and the user rejected it.
The game's look comes from URP lighting, soft shadows, the bright lime grass lots, sidewalks,
crosswalks, coast, and forest. Always render inside Unity with the real scene and swap only the
building meshes.

## Where the assets live (inside the repo folder, hidden from git)

`_local\` at the repo root (Unity ignores folders outside `Assets/`), plus `Assets/_Preview/`
and `KitPreviewTest.cs`. All of these are listed in `.git/info/exclude`, a local file that is
never committed, so `git status` never shows them. On a fresh clone they don't exist.
**`_local\ASSETS.md` is the provenance ledger:** source, author, license, and every
modification. Update it whenever you add or change an asset.

| Path | What | License |
|------|------|---------|
| `kaykit\city-builder-bits\KayKit_City_Builder_Bits_1.0_SOURCE.zip` | Paid "source" download: buildings A-H, roads, park tiles, cars, props, .blend | CC0 |
| `kaykit\forest-nature-pack\KayKit_Forest_Nature_Pack_1.0_SOURCE.zip` | Paid "source" download: trees, bushes, grass, rocks, hills, cliffs, 8 color variants | CC0 |
| `kaykit\city-builder-bits\gltf\` | Extracted glTF (for Python) | CC0 |
| `kenney-zips\*.zip` | Kenney city-kit-commercial, city-kit-industrial, mini-characters, coaster, pirate, racing, train, watercraft, mini-arena | CC0 |
| `kenney-sample\` | Extracted Kenney GLBs, `colormap.png`, `tint_atlas.py` | CC0 |
| `3dassets\` | 3dassets.dev GLBs, `fetch.py`, `glb2obj.py` | CC0 |
| `sketchfab\*\` | Nuclear plant, thermal plant, floating wind turbine, subway entrances, coral bed, EV charger, rubble, Ferris wheel. Each folder has `CREDITS.txt` | CC BY 4.0 (credit authors) |
| `KitPreviewTest.cs` | Canonical copy of the Unity test below | ours |

## The CC0 skin (committed: `Assets/_/Skin/`)

The game's third-party art packs are gone. In their place, CC0 models (`Assets/_/Skin/Resources/Skin/`,
sources and slugs in `Assets/_/Skin/CREDITS.md`) are baked into the prefabs and scenes, so the game
needs no code at runtime to look right:

- **Buildings:** each building prefab in `Assets/_/Prefabs/Buildings/PlotBuildings/` has a `Skin` child
  (Boardwalk has two piers, `Skin` and `Skin East`, and `BoardwalkPier` shows the one facing the land).
  Its `BakedSkin` component sits it on the plot when it spawns (sized from the plot's click collider,
  on the plot's top surface, or the `Water*` surface on ocean plots), turns it to face the camera,
  spins wind turbine blades, and shows upgrade props: each has a key and shows once a completed
  policy's asset name contains it (`"A|B"` means either; no key means any policy). Examples: `Solar`
  gives roof panels on the other houses, `Bike` and `ElectricVehicle` give the town hall's racks and
  chargers, `Diet` gives the school's raised beds, and `Electric` gives green buses and chargers.
- **Empty plots:** `EmptyPlot.prefab` has one baked layout of KayKit trees, bushes, rocks, cones and
  barriers under `Visuals/Skin`; the starting empty plots in each scene have their own varied layouts
  (`Visuals/PlotSkin`) and the prefab's is hidden there. The construction site is baked the same way.
- **Scenes:** roads, coast, forest, hills, boats, beach props and flat ground were baked into each
  level once, from the positions of the art they replaced. Roads: dead-end stubs (roads running out of
  town or into the sea) are trimmed to grass, then every road cell gets its piece from which of its
  4 neighbours are road (2 opposite: straight, 2 adjacent: corner, 3: T, 4: crossing). KayKit's
  crossing marks a priority road, so it is covered with plain road and zebra stripes on all four sides;
  the patches hug the road, since the isometric camera shows anything raised as shifted. The grid, as
  letters (H, V, X, T1-T4, U1-U4), is kept on the scene's `BakedScene` object.
- **People:** `NPC.prefab` has the Quaternius townsfolk baked under `PeopleSkin`; `PeopleWalker`
  shows one at random and plays its walk or idle clip from the agent's speed.
- **Materials:** every material is a copy of `Resources/Skin/matte` (URP Simple Lit with specular,
  gloss and environment reflections off), saved under `Assets/_/Skin/Baked/Materials`.

The scene, empty-plot and construction-site bakes were made from the old art's meshes, which are
gone, so they can't be rerun; change them in the editor. Building prefabs and people can be rebaked.

`SkinTest` (`-Filter SkinTest`) builds every type on the empty plots in rounds and saves
`TestResults/skin/skin-[prefix]overview<n>-{base,upgraded}.png`, a close-up per building, the town,
its roads and people, a construction site, and damage. `RoadGridTest` (`-Filter RoadGridTest`) checks
each scene's road letters against the grid it should have, and for every piece its size and spacing,
which of its four sides actually carry road (sampled from the model's own surface, so a wrongly turned
piece fails even with the right letter), that yellow edge lines meet the neighbouring pieces' without
a step, and the X patches.

### Dynamic skin (`Assets/_/Skin/Scripts/SkinSwap.cs`)

`SkinSwap` starts itself in every play session and build, in the four level scenes. It gives each plot
emptied in play (by demolition or damage) its own mix of the empty plot's trees, bushes and rocks, so
no two look alike; builds damage (rubble, fire, flood) on skinned buildings; raises the plot's
progress-bar canvas above the building; and runs the person cheats (`person` swaps the townsfolk for
Kenney Mini Characters and back, `bigperson`/`smallperson` scale them; `PersonCheatTest`). It also
holds the building layouts that `Assets/Editor/BakeSkin.cs` bakes: `scripts/bake-skin.ps1` rebakes the
building prefabs, `scripts/bake-people.ps1` the townsfolk. To add a model: copy it, with its `.meta`,
into `Resources/Skin/<source>/`, add a credits row, reference it as `"<source>/<name>"` in `SkinSwap`,
and rebake. OBJ models need their `.mtl` next to them for the importer to name the materials, plus a
`.mtl.txt` copy for the colors.

Kelp forest and seagrass meadow have project assets but no prefab, so they can't be built.
## Plugging in your own art (assessment, nothing built yet)

Goal for later: anyone can swap in their own models. How hard each part is today:

- **Buildings: easy.** Each `BuildingProjectSO` points to one prefab in
  `Assets/_/Prefabs/Buildings/PlotBuildings/`. Replace the mesh children of that prefab and keep
  the root and its components. Size to the lot by eye. The plot scales its contents in at start.
- **Policy visuals: easy, but unused.** `BuildingUpgradeManager` on each building prefab maps
  policy to child object and turns the child on when the policy completes. Every list is empty
  today, so add props as hidden children and fill the list in the Inspector. No code needed.
- **Roads, coast, forest, and city dressing: hard.** They're hand-placed in the level scenes
  (`Level1.unity`, `Level2-Costal.unity`) and point at third-party prefabs by GUID. Swapping
  means re-placing them by hand or rebuilding the layout from a script, like `Showcase` does.
- **People: medium.** `NPCSpawner` uses one NPC prefab. `NPCController` picks from a list of
  `Avatar`s, which drive the walk animations, so replacement characters need a compatible
  humanoid rig.
- **Formats:** Unity imports FBX and OBJ natively. GLB/glTF needs the glTFast package, which is
  not installed. Adding it would let people drop in GLBs, the most common free format.
- **Credits:** there is no credits file in the game yet. Each plugged asset needs a row
  (author, URL, license) like `_local\ASSETS.md`.

## Recoloring Kenney to match KayKit

Kenney models take all their color from one shared gradient atlas (`colormap.png`, outside the
GLB/FBX, in `Models/<format>/Textures/`). Recolor a whole building by hue-shifting that atlas:

```
_local\.venv\Scripts\python.exe _local\kenney-sample\tint_atlas.py <colormap.png> <outdir> teal=0.46 cream=0.10 brick=0.02 sand=0.08 blue=0.58
```

Greys become warm low-saturation greys; colored pixels get the target hue at saturation of 0.42 or more.

## Steps

Unity must be closed (batch mode locks the project).

1. Copy models into a throwaway folder `Assets/_Preview/{Kay,Kenney,People}/`:
   - KayKit: use the zip's `Assets/fbx (unity)/` folder (FBX plus `citybits_texture.png`).
   - Kenney: `Models/FBX format/*.fbx` plus `Textures/colormap.png`, and the tinted atlases.
   - No glTF importer is installed, so use FBX, not GLB.
   - 3dassets.dev models are GLB only (quantized, untextured, flat material colors). Convert with
     `python _local\3dassets\glb2obj.py in.glb out.obj [skip-node-prefix ...]` into
     `Assets/_Preview/3dassets/`. The test reads each material's color from the `.mtl` and applies
     it to a copy of the game's material. Skip the scene's own ground or water tile nodes
     (e.g. `000-harbor-water`).
2. Put `KitPreviewTest.cs` in `Assets/_/Tests/PlayMode/`. There's no test asmdef, so it compiles into
   Assembly-CSharp, and `#if UNITY_EDITOR` allows `AssetDatabase`.
3. Run `scripts\run-tests.ps1 -Platform PlayMode -Filter KitPreviewTest.Level1_Swap` (about 25 s).
4. Look at `TestResults/kitpreview/before-*.png` and `after-*.png` (overview plus close-ups of
   Residential, Business, School, and Government).
5. No cleanup needed: `Assets/_Preview/` and the test are git-excluded. Never commit them.

## How the test works

- It loads `Level1`. For each `PlotController` it reads the private `visualAnchor` by reflection;
  the spawned building prefab is `visualAnchor.GetChild(0)`.
- To hide the old building, it disables renderers whose parent is named `Buildings`. Grass,
  trees, parking lots, and cars stay.
- New models get a copy of the hidden building's material (URP Simple Lit) with `_BaseMap` set
  to the atlas, so lighting matches.
- `Place(plot, model, texture, x, z, yaw, width)`: scales the model so its larger horizontal side
  equals `width`, then sits it on the ground at (x, z).
- Screenshots: disable all canvases, render `Camera.main` into a 1920x1080 RenderTexture, and save it
  with `ReadPixels`. For close-ups, move the camera back along its forward vector from the plot center
  and shrink `orthographicSize`.

## Gotchas

- **The plots grow in at startup.** Their contents scale up about 7.6 times over the first
  seconds. Bounds logged at frame 10 are about 7.6 times too small, so the first attempt placed
  tiny, clumped buildings. Fix: record each plot root's `worldToLocalMatrix` and `lossyScale` at
  frame 10 (where the layout numbers were measured), wait 5 s real time, then map placements
  through the settled transform. Scale widths and the close-up zoom by the same ratio.
- Coordinates in the test are frame-10 world coordinates. Plot anchors: Residential (70, 230),
  School (150, 230), Business (230, 230), Government (150, 150); empty plots at the rest of the
  70/150/230 grid.
- The camera looks toward -x, +z (yaw 315, pitch 25, orthographic). Rotate building fronts to face
  -z or +x.
- The sandbox can't run shell commands here; use `required_permissions: ["all"]`.

## Findings (2026-10-26)

- KayKit houses and shops look native in the game. Business works best as recolored Kenney
  towers at the back and KayKit shops at the front.
- Neither kit has a real school or city hall. Recolored Kenney apartment blocks read as housing
  and come out too big. These still need dedicated models.
- People: Kenney Mini Characters (CC0) if needed. The game already has its own NPCs.
- Full district: `KitPreviewTest.Showcase` builds an 8-block district away from Level 1
  (x=3000), using Level 1's camera and lights. It has KayKit roads, cars, trees and
  streetlights, Kenney people, and a flat sidewalk ring. Blocks: park, city hall (palace),
  school (civic square), residential, business, bus station, wind and solar energy, recycling.
  `upOn`/`upOff` objects toggle between `showcase-*-base.png` and `showcase-*-upgraded.png`
  (rooftop solar, cacti instead of bushes, rain barrels, EV posts, bike racks, bunting,
  raised beds, playground). `fetch.py` in `_local\3dassets\` downloads and converts its
  3dassets models. Keep tall blocks in the back row: the camera's depth key is (x - z).
- User feedback on the first Showcase: too crowded for a game. Use one main building per block,
  plenty of open grass, and one or two upgrade props. 3dassets "starter scenes" bring their own
  roads, tiles and cars. Pull out only the main building with `glb2obj.py ... +primary-school`.
  Wind and solar are separate buildings in the game (`WindEnergyPlant`, `SolarEnergyPlant`), so
  they get separate blocks.
- 3dassets.dev colors (`baseColorFactor`, so the MTL `Kd`) are really sRGB values. Use them
  as-is. Converting them with `.gamma` washed everything out (pale brick, white quays). Recolor
  single materials with `Recolor(go, "light", color)` when something still blends into water or grass.
- Upgrades must be obvious at game zoom. Prefer "more of the same" (1 to 3 turbines, solar rows,
  chargers) or a clear swap (blue buses to green electric buses, bushes to cacti) over one small prop.
- Rooftop solar: don't drop a ground solar model on a roof, because it overhangs or clips. For pitched
  roofs, `RoofPanels` raycasts onto the house mesh, picks the largest slope facing the camera and lays
  flat panel cubes on it. `FlatPanels` tiles 70% of a flat roof.
- Trees: the KayKit Forest pack trees look like fantasy trees (orange trunks, cube and mushroom canopies).
  Use the KayKit City Builder `tree_A..E` and the forest fir `Tree_5_A` instead.
- Fishery: 3dassets.dev "Working Fishing Harbor" (CC0, 44k triangles without its water tile) looks
  native on a Level 2 ocean plot (`KitPreviewTest.Level2_Harbor`, `*-l2-fishery.png`). The same site
  has CC0 wind/solar farm and recycling-yard sets; its Voxel City school and town hall are plain boxes.
