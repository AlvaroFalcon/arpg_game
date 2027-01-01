# Art pipeline

Status: **implemented**. All the game's art is sculpted in code by `tools/art/sculpt/` **[DECIDED and
IMPLEMENTED 2026-12-27]**. How it was drawn before is at the end ("Before the sculpted art").

## Sculpted sprites

Owner: *all our art homogeneous, pretty and detailed, about like the new Arcanist; the only spend is
the Claude subscription.* The research, the routes tried and the licences are in
[`art-research.md`](art-research.md). Claude can't generate images, so it draws with code: a thing is
**modelled in 3D from simple shapes and turned into pixels**, and small features (faces, ribs) are
**drawn by hand over it**, one drawing per direction. One model gives every view and frame, and the
light, outline and palette are the same for everything.

### Style contract

- One art pixel is ×1 for everything (the Arcanist's size; 32 art pixels = one tile = one metre). No
  sprite has a `scale` in a scene, and none is drawn at half a pixel.
- Colours come from one palette of 5-tone ramps, `tools/art/sculpt/palette.json`.
- Light from the upper left, one outline colour, no half-transparent pixels.
- Humanoids keep the Arcanist's proportions (about 48 px tall, a head of a third or more).
- The 3D view shows colours about as they were drawn: its sun and ambient light are set for that
  (`VoxelStage.SunEnergy`, `AmbientEnergy`). The light the player carries falls on the floor only; it
  burned the figures' faces.

### What there is

| Kind | Module of `figures/` | Size | In the 3D view |
|---|---|---|---|
| Classes (10) | `classes` | 48×48; `idle` 2, `walk` 4, `attack` 2 frames × 4 views | flat figure |
| Monsters (8) | `monsters`, `skeleton` | 36×34 to 56×54 | flat figure |
| Bosses (3) | `bosses` | up to 104×114; `idle`, `move`, `windup` | flat figure |
| Props, projectiles | `props`, `effects` | by thing | voxel model, from the same shapes; a projectile with an animation `turn` (the knife: one picture for each of 16 headings) is flat |
| Altar, shrines, totem, portal, boss gate, cavern lights | `landmarks` | by thing | voxel model (the portal is flat) |
| Pickups | `effects` | 11 to 32 px | flat |
| Pieces of the skills' effects: ice, slabs, stones, dust, fire, flashes, splinters | `impacts`, `auras`, `moves` | 10 to 80 px, frames in one row | flat, many in one MultiMesh ([skill-art](skill-art.md)) |
| Items and currencies | `items`, `icons` | 32 px per inventory cell, plus a smaller drawing in `ground/` | flat |
| Skill icons | `icons` | 48×48, from painted pictures ("Skill icons" below) | - |
| Map marks | `icons` | 32×32 | - |
| Portraits | `portraits` | 128×128, from a painted picture ("Portraits" below) | - |
| Mouse pointers | `cursors` | about 26×36, shown ×2 in windows taller than 1500 px | - |
| Floors and walls | `tiles` | 32×32 tiles | floors: the tileset itself on slabs; walls: `.glb` |
| The town's houses | `town` | bays of 32×80, roof tiles of 32×32 | put together by `View3D/TownHouses.cs` ("Town houses" below) |
| Launcher art | `launcher.py`, beside `build.py` | cover of 480×270 from a painted picture, and the letters | - |
| Icon of the game and the launcher | `icon.py`, beside `build.py` | 256 to 16 px, each made for its size ([distribution](distribution.md) -> "Icon") | - |

The Arcanist's sheet (`assets/sprites/player/player.png`) is the one piece that is not sculpted: it set the style. The
drawn sheet is `tools/art/sculpt/pictures/arcanist_sheet.png`, and `arcanist.py` adds her long hair to it (she is a woman
since 2026-12-28), following the head in every frame; edit the hair there and rerun it.
It also gives her a staff in every frame, wood with a red gem and no light, as the Witch and the Elementalist carry theirs. The drawn sheet
had one only while casting, with a glow that the side of the frame cut in a straight line (owner decision 2026-12-31). `build.py --check` fails if a frame of her sheet runs into its side again.
How the skills look, which ones follow the art and which ones are still flat shapes, is in [skill-art](skill-art.md).

### Adding or changing something

Write or edit the function in its module and its line in `ASSETS`, then:

```bash
pip install numpy pillow                                  # once
python3 tools/art/sculpt/build.py brute --try /tmp/art     # quick look, writes nothing in the game
python3 tools/art/sculpt/build.py brute --preview /tmp/art # writes the game files and an enlarged sheet
python3 tools/art/sculpt/build.py --stale                  # everything whose source changed
python3 tools/art/sculpt/launcher.py                       # the launcher's cover and letters
python3 tools/art/sculpt/icon.py                           # the icon of the game and the launcher
```

It writes the PNG, the `.tres` and `.tscn` with the animations and, for props, the `.glb` in
`assets/voxels/`. Re-import (`docs/knowledge/toolchain.md`), then look at it in the game: `RunCapture`
with `--only=monsters --monster=<Scene>`, `town`, `crafting`, `caves --layout=<id>`…

Never edit a PNG by hand: `build.py --check`, part of `scripts/check_all.sh`, fails when a sprite is not
what its source gave, uses a colour outside the palette, has half-transparent pixels or is cut off by its
frame. It also compares the Arcanist's sheet with what `arcanist.py` gives.

**A figure is flat when it has no `.glb`** (`VoxelStage.IsFigure`): characters, monsters, bosses and
Arehucaz. Everything else with a sprite needs its voxel model (`voxels=` depth in its `Asset`).

**Animations.** Views are `_side` (facing right, mirrored for left) and `_up`; the front has no suffix. A
monster whose sheet has them faces the way it walks, or its target while it stands (`Enemy.ShowView`); the
views hold 14° past the diagonal because chasers weave, and a frozen monster keeps its pose. An attack pose
is one more animation played with `Enemy.Pose` / `EndPose`: `primed` (the exploding imp) and `windup` (the
bosses).

**Deaths.** The `Monster` burst preset is 26 cubes of 3.5 art pixels: at ×1 the earlier 1.5 went unnoticed
next to a voxel monster's crumble.

### Portraits **[IMPLEMENTED 2026-12-27]**

The one kind of art that is not sculpted. The first ones were the class's model seen close, and the owner found them
very ugly: eleven times the same face, from the front, with no expression. A face lives from its lines, and a model made
of balls has none. Now each portrait starts as a picture painted by an image model and ends as pixels of the game:

1. **Paint** (`paint.py`): FLUX.2 Klein 4B, a free model with an Apache 2.0 licence, run by
   [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp) on the processor, no GPU. One sentence of style
   shared by all of them, one line per character. About 5 minutes per picture on a 4-core cloud machine. The chosen
   pictures are kept in `tools/art/sculpt/pictures/`, the prompt and the seed in `paint.py`. To change one thing of a
   good picture, don't repaint it (a new prompt gives another person): give the model the picture and the change in
   words (`EDITS` in `paint.py`). Escaldón lost a dagger that no hand held and got black hair that way, same face. It
   is also how an evolution keeps the face of its class: the Hunter's picture starts from the Rogue's.
2. **Cut into pixels** (`picture.py`, called by `build.py portraits`): the model draws with "pixels" of 4×4 in a picture of
   512, so 128×128 is its natural size. The backdrop goes transparent, each pixel takes the colour that covers most of it
   and then the nearest one **of the ramps that character's sprite wears** (`CAST` in `figures/portraits.py`). `TUNED`
   holds the retouches: which ramps may appear in the face, where an orb may glow, how much to lift a dark picture.
3. **Show** (`UiTheme.Portrait`): never resized. A frame smaller than the picture closes in on the face
   (`PortraitFaces`), so its pixels are as big as the rest of the game's.

Setting it up, about 9 GB to download, all free:

```bash
pip download stable-diffusion-cpp-python --no-deps && tar xzf stable_diffusion_cpp_python-*.tar.gz   # its source, on PyPI
cd stable_diffusion_cpp_python-*/vendor/stable-diffusion.cpp
cmake -B build -DCMAKE_BUILD_TYPE=Release -DGGML_LLAMAFILE=ON && cmake --build build -j4 --target sd-cli
# into the same folder as sd-cli, from huggingface.co:
#   leejet/FLUX.2-klein-4B-GGUF  flux-2-klein-4b-Q8_0.gguf
#   unsloth/Qwen3-4B-GGUF        Qwen3-4B-Q8_0.gguf
#   Comfy-Org/flux2-klein-4B     split_files/vae/flux2-vae.safetensors
python3 tools/art/sculpt/paint.py warlock --sd DIR --seed 7 8   # tries; then put the good one in pictures/warlock.png
python3 tools/art/sculpt/build.py portraits --preview /tmp/art
```

**A picture from anywhere else works the same** (ChatGPT, a drawing, a commission): square, a plain dark backdrop, saved as
`pictures/<name>.png`, then `build.py portraits`. The palette is what makes them match.

**The launcher's cover** (since 2026-12-30) is painted by the same model and cut the same way by `launcher.py`, with two
differences: the picture is wide (960×544) and its "pixels" are 2×2, half a portrait's, because the scene is full of small
things; and it may use every ramp but the greens of slimes and water, which would turn the dark stone mossy. A wide picture takes about 7
minutes, and one that starts from another about 13; three small references together took 30, so say the change in words instead.
Its recipe is a chain (`COVER` in `paint.py`): paint the scene, then change one or two things at a time. Asked for three heroes at
once, the model drew two and a green smudge; asked for the third alone, on free ground, it got her right. What it refuses to change after two tries is quicker to fix in code: `mend` in `paint.py`
covers two unwanted staffs with the wall of the same hall painted empty (`pictures/mirror.png`, which is also the icon).
To change one person, give the model only the piece around them (`PIECE`): 4 minutes instead of 15, and nothing else can move.

### Skill icons **[IMPLEMENTED 2026-12-31]**

Painted by the same model, the owner's idea: a sculpted figure this small only had room for a symbol. Every skill, plus the
passive, keystone and support ones, has a line in `ICONS` of `paint.py`, one style and one seed, so that they read as a set:
one thing, seen from close, on dark smoke. The picture is 256×256 (about 3 minutes), kept in `pictures/icons/`, and
`figures/icons.py` cuts it to 48×48 with every ramp but the greens of slimes and water, like the launcher's cover.

```bash
python3 tools/art/sculpt/paint.py icon_meteor --sd DIR --seed 7 8   # tries; the good one goes to pictures/icons/meteor.png
python3 tools/art/sculpt/build.py icons
```

48 pixels because the interface shows them at 32, 48 and 64 units of a 1280×720 screen: at 1920×1080 the bar's small slots are
one to one and the cards exactly double. The Rift's slots grew from 46 to 52 to show them whole.
A new skill needs its line in `ICONS`, its picture, and the `.tres` pointing to `icon_<skill>.png`.
What to look for before keeping one: a light subject, because the bar darkens it on cooldown (a black boot and black oil
vanished); a shape no other icon has (two parallel knives were Double Strike again, so Throwing Knives is a fan); and true
colours after the cut. `GREENS` and `LIGHT` in `figures/icons.py` correct those that turn olive or pink.

### Decisions of the migration (2026-12-27)

- **Props stay voxels** (the owner's decision of 2026-10-29), but the model is now the prop's real shape
  instead of its drawing inflated.
- **Floors are the tileset itself.** The 3D floor is a slab textured with the 32×32 tile, so what is drawn is
  what is seen; before, every tile was hundreds of cubes.
- **Everything that stands in the world is a sprite.** The altar, the Rift's shrines, totems, portals, the
  boss gate, chests, skill gems and jewels were shapes drawn by code.
- **The monsters' and classes' old voxel models were deleted**, 51 MB of the repository's working copy.
- The fireball and the ashen floors approved in October (ComfyUI) were redrawn too: they had their own colours.

**Open questions.** Whether the Arcanist's colours snap to the palette or the palette keeps adopting her 34. Attack poses for the monsters
that have none.

### Four directions **[IMPLEMENTED 2026-10-12]**

For the fake-3D look the owner wanted characters to face up, down and sideways.
Each character sheet holds three views of the same poses:
the front (`idle`, `walk`, `attack` — unchanged names, so every existing caller
still works), the back (`idle_up`, `walk_up`, `attack_up`: hair or hood, cape over
the shoulders, the weapon behind the body; painted like the front and mirrored so
the weapon hand lands on the correct side) and a profile facing right
(`idle_side`, ...; the game mirrors it for left) with a real stride and the near
arm swinging. `Player.UpdateFacing` faces the aim (the cursor), walking or
standing (owner feedback 2026-10-16: walking used to face the movement direction).
A dash faces where it goes, and a co-op puppet faces where it moves since its aim
isn't replicated. A little hysteresis keeps diagonals steady. Sprites without the
directional animations keep the old left/right flip.

## Voxels — the HD-2D view **[IMPLEMENTED 2026-10-12]**

Owner brief: *"EasyPixel now exports voxels; use them as the game's main graphics
instead of flat 2D sprites, so enemies, the floor and walls can explode. Take the
look to an HD-2D like Octopath Traveler, with the same camera we use now."*

**Models.** Props and projectiles have one `.glb` in `assets/voxels/...` with **one node per animation
frame** (`f<index>`), built by `tools/art/sculpt/voxel.py` from the same shapes as the sprite: colours travel
per vertex, and the ramps that glow go to a second, emissive surface. A tileset gives its `wall` block. One
voxel is one art pixel, 1/32 m.

**Runtime (`scripts/View3D/`).** The game still *simulates* in 2D; the voxel
world is a presentation layer underneath the 2D canvas:

- `HdView` (autoload) attaches a `VoxelStage` to each scene, turns its TileMaps
  into voxel terrain (MultiMeshes) and mirrors every `AnimatedSprite2D` that has a
  voxel model with a `VoxelActor` (also sprites spawned later).
- **Same camera.** An orthographic `Camera3D` pitched 40° follows the active
  `Camera2D` at the same zoom, and the 3D world is stretched in depth by
  1/sin(pitch). The ground plane therefore lands on screen exactly where the 2D
  world was drawn, so every 2D overlay — telegraphs, rarity plates, labels, damage
  numbers, the gate bars — still lines up, with no gameplay code changed. Things
  with height (walls, figures) rise up the screen like 2D sprites did.
- `VoxelActor` follows its sprite's owner each frame (feet position, facing via
  FlipH, frame → voxel mesh, scale, visibility); projectiles lie flat and yaw with
  their heading at chest height. The 2D sprite is made transparent but keeps
  animating, so all existing sprite-driving code still works. Hit flashes and tints
  become a colour overlay.
- **Explosions.** A dying boss breaks its current voxel frame into cubes of its
  own colours that burst, bounce and shrink away (`VoxelDebris`). Ordinary monsters
  only crumble (16 cubes at about a third of the speed, gone in under a second): the
  owner found full bursts on every pack death too much. Heavy telegraphed
  hits (radius ≥ 55 px) kick up floor cubes and knock bricks off walls they reach.
- **HD-2D look** (Forward+): key light with shadows, a warm light on the player,
  coloured lights over lava/ichor/water, glow, tilt-shift depth of field (top and
  bottom of the screen blur), a touch of saturation. Walls that hide the player
  open a window (`player_window.gdshaderinc`) so you never lose your character. The
  rules are in "Standing in front of a wall" below; the first versions also turned
  walls you merely stood beside, or in front of, to noise.
- **No off switch** (removed 2026-10-29, see "HD-2D with flat figures"): the old
  Settings → *Voxel graphics* toggle is gone. Headless runs (tests, the autoplay
  bot) never create the stage; `HdView.ForceOff` exists for the look capture only.

### Liquids **[IMPLEMENTED 2026-10-14]**

Owner feedback: the water looked like a flat painted floor. Liquid tiles keep their
one-voxel slab (the bed), and `VoxelStage.AddLiquidSurface` lays an instanced,
subdivided quad over every liquid tile with `resources/shaders/voxel_liquid.gdshader`:

- **Waves in world space**: two layers of fbm noise scrolling in different
  directions displace the vertices and bend the normal, so the surface rolls and
  catches the sun without seams between tiles.
- **Caustics**: thin bright ridges where a drifting fbm crosses its bands.
- **Shore foam**: each instance's custom data says which of its four sides touch
  land; the shader draws a lapping, noisy foam line along those edges and darkens
  the middle of wide pools (depth without a depth texture).
- **One shader, three liquids** (`VoxelStage.LiquidLook`): clear blue water (the
  Drowned Mirror, the hideout canal), slow glowing lava (Ashen Halls) and a sickly
  green ooze (Bone Crypt). The level picks it through `SetMood`.

**On the pixel grid (2026-12-27).** The shader now computes everything at the centre of an art pixel, moves
eight times a second and picks the nearest of six palette tones (`ramp` in `VoxelStage.LiquidLook`), so water,
ooze and lava look drawn like the rest. A liquid's own lights fall on its shore, not on itself.

**Living lava (2026-10-14).** Owner: "make the lava as alive as the water". The
shader has a `style` switch: lava is now **dark crust plates** (cellular noise,
drifting apart slowly) warmed red near their edges over **molten cracks** that burn
bright and breathe, with **bubbles** swelling and popping, and a cooled rim at the
shore; its emission follows the cracks, so in Forward+ the glow comes off the
cracks, not the crust. Ooze gained slow fat bubbles. Liquid lights flicker by type:
lava hard and fast, ooze pulsing slowly, water barely shimmering.

**Caverns** (endgame.md -> "Caverns"): wall blocks rise to uneven heights (smooth
noise plus a little per-block jitter), and glowing clusters (`glow_*` in `figures/landmarks.py`), each with a soft
flickering light, at least seven metres apart, at most thirty per map, line the cave
walls: split embers (Ashen Depths), glowing mushrooms (Bone Warrens), crystals
(Drowned Grotto). The ambient light is a
little darker in caverns so the glows carry the scene.

**Rounded shorelines (2026-10-14).** Owner: "the lava and the water are squares".
The shoreline no longer follows the tiles. `AddLiquidSurface` writes the liquid
tiles into a mask (one texel per tile), blurs it with a 5-tap Gaussian, and the
shader cuts the surface where the blurred mask crosses one half, wobbled by
world-space noise: square steps become smooth, rounded banks. Liquid quads also
cover the floor tiles bordering the liquid so inside corners can fill out, and the
bed under liquid is ordinary floor, seen where the bank curves in. Two earlier
attempts were dropped: rounding each tile from its eight neighbours left the map's
two-tile steps as straight runs; a per-tile marching-squares field did the same
at the larger scale. The tile sheet was not the way: in the voxel view the 2D
tiles are hidden, and gameplay collision stays per cell (the visual bank can sit up
to about a third of a tile off it).

Opaque on purpose: transparent liquid would need sorting against the voxel
terrain and showed the slab through it; the shore foam and colour depth carry the
"it's deep" read instead. Rejected: a screen-space refraction shader (no depth
texture in Compatibility, and heavy on the software renderer the captures use).

Captures: Forward+ renders in the cloud session through Mesa's software Vulkan
(`VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json ... --rendering-driver
vulkan`); the Compatibility renderer works but drops shadows, glow and DOF.

**Alternatives considered.**
- *Porting gameplay to 3D nodes.* Rejected for now: weeks of rework across
  physics, telegraphs and UI for the same play; the bridge gives the look today and
  leaves that door open.
- *HD-2D billboards (`AnimatedSprite3D`, EasyPixel's other new export).* Closer to
  Octopath's characters, but the brief asked for voxels that can explode; the
  billboard export stays available if characters should go back to flat sprites.
- *Voxelising at runtime in C#.* Would avoid the `.glb` files, but the owner asked
  for EasyPixel's export; keeping it in the pipeline also means the models can be
  opened in Blender/MagicaVoxel.

**Open questions.** Perspective camera (tried in "Diorama view" below) would need the
overlays re-projected; per-voxel destructible walls (today walls only shed chips);
hand-authored voxel props (`slices` mode) for the hideout and realities.

### Cave walls **[IMPLEMENTED 2026-10-15]**

Owner feedback: the cavern walls "don't join up — each block looks like its own
piece, worst on curves like the boss entrance". They were the tileset's brick
wall block, one per wall cell, each with its own random height: the tops
stepped, every block drew its own mortar edges, and a diagonal (the arena's
ring) became a staircase of cubes.

Caverns now build their walls as **one rock mesh** (`CaveWalls`,
scripts/View3D/CaveWalls.cs; `VoxelStage.AddCaveRock`):

- **Outline by marching squares** over the cell centres. A straight wall still
  ends exactly on the cell edge, where its collision is; a convex corner is cut
  on the diagonal and an inside corner filled, so curves read as one chamfered
  face (the floor is drawn under wall cells for the cut corners). A diagonal
  pair of rock cells joins into one piece.
- **Heights from a continuous field** (two noise octaves around the tile wall's
  height) sampled at the vertices, so neighbouring pieces share their edges —
  no steps. The tops are lit flat per triangle: faceted rock.
- **Solid mass**: every cell of the map's rectangle that isn't open ground is
  rock, including the empty cells deep inside the rock that used to show as
  black pits.
- **`voxel_rock.gdshader`** draws it as fitted boulders on the art's pixel grid
  (since 2026-12-27; blotches of colour before): each stone has a lit edge, a dark
  joint and one of the five tones of the tileset's wall, the top a tone darker than
  the floor so the way through reads at a glance. It keeps the wall dither in front
  of the player (same uniforms as `voxel_wall.gdshader`).

Room layouts (the introduction, the hideout) keep the brick blocks: built
walls are supposed to look built. Screenshots: `cave-*-gate.png` (the arena
entrance), `cave-*-overview.png`.

## Diorama view — the Octopath framing **[53° CHOSEN BY THE OWNER, IMPLEMENTED 2026-12-29]**

The owner asked whether the game could look like Octopath Traveler with the new art, chose the 53° camera, and asked for
what was missing to play with it. It is the default framing; `-- --classic-view` runs the previous one.
Captures: `RunCapture --only=diorama -- --part=town|touching|ashen_depths|bone_warrens|drowned_grotto|overlays [--classic-view]`.

**What makes the difference**, most important first (numbers in `View3D/Diorama.cs`, try others with `--dio-pitch=`, `--dio-fov=`, `--dio-wall=`, `--dio-blur=`, `--dio-fog=`):

1. **The floor in perspective.** The classic view stretches the world so the floor looks seen from straight above. Here nothing is stretched and the camera has perspective (53° down, 26° of field of view).
   The first try looked down 36°, closer to Octopath; the owner asked for a camera higher up. Of 45°, 53° and 61° (`diorama-heights.png`),
   53° keeps the volume of the walls while they hide little, and the blur stays at the very edges. At 61° the walls are nearly gone.
2. **Light from things.** Braziers, lamps, the forge and the Mirror light what is around them, the caves' glows and liquids reach further, the ambient light drops and the sun is low and warm, with long shadows.
3. **Walls 1.9 times taller**, more blur at the top and bottom of the screen, a light mist, contact shadows and darker corners.

### The 2D world over a floor in perspective

The game still simulates and draws in a flat 2D world: warnings, rings, slashes, names, bars. `DioramaOverlay` splits it in two:

- **What lies on the floor** (everything, unless said otherwise) is drawn from straight above into a picture, by a second viewport
  on the same 2D world, and that picture is a sheet in the 3D world (`FloorSheet`, `floor_picture.gdshader`) lying just over the floor.
  A warning circle covers exactly the tiles that will hurt, and figures, props and walls stand over it. Gameplay code changes nothing.
  Until 2026-12-31 it was laid over the finished picture, so a circle covered whoever stood in it.
- **What stands** (names, bars, icons, light beams) has the `IUpright` mark, or is an `UprightPainter` child when the same thing
  draws both. It is drawn by the screen itself, sharp, over its owner's feet and at the size the figure has there.

`Diorama.Lens` is that camera in 2D units, and everything asks it: `Diorama.Mouse` (aiming, click to move, dodging, co-op, the
hideout editor), `Diorama.ToScreen` (labels of drops, prompts, off-screen arrows), `Diorama.View` (where monsters appear out of sight).
In headless runs and with the classic view the answers are the plain 2D ones. Three `DIORAMA-*` checks in `EndgameSmokeTest` hold it to the real 3D camera.

**Rejected.** *Drawing every warning as a 3D decal*: about twenty-five files draw their own shapes in the 2D world, and
all of them would have to be written again. *Bending the whole 2D picture, names included*: text would lie on the floor, leaning
and hard to read. *Only moving things to their new place without bending them*: a circle would stay round over a floor that is not,
so its edge would lie about where it hurts.

### Town houses

The town's map only has wall tiles, which from this angle were blank blocks. `TownHouses` dresses them:

- A **solid block** is a house: a half-timbered front with a door, a lantern, lit windows and flower boxes, and a tiled roof with its
  chimney. Neighbours differ: every other one turns its gable to the street, and roofs are clay or slate.
- The **smithy** is a ring of walls around a floor. It stays open, like a doll's house, with the same fronts outside: a roof would hide the Artificer and whoever is with him.
- What touches the edge of the map (the town wall, and the temple and the vault built against it) stays stone.

Everything tall opens the same window over the player behind it (`player_window.gdshaderinc`). Collisions and the map are the same.
The classic view keeps the blocks. The temple and the vault have no roof for the same reason as the smithy.

### Standing in front of a wall **[IMPLEMENTED 2026-12-29]**

Owner report: at the foot of a house or a wall the figure was cut by it and covered in noise, and so were Arehucaz and
Escaldón's rack. Two causes:

- **Figures lean back so their faces read from above, and their heads leaned into the wall behind them.** They still lean
  in the picture, but each point now has the *depth* of someone standing upright, slid along its own line of sight
  (`upright.gdshaderinc`): it is seen in the same place and is never inside the wall. Flat figures use `figure.gdshader` and
  the voxel props `prop.gdshader` (their tints, `prop_tint.gdshader`). The shadow is that of the upright shape.
- **The see-through window compared distances to the camera**, and the top of a wall behind the player is nearer than their
  chest, so it turned to noise. Now a wall opens only if all of this holds: it stands south of the player's feet, it overlaps
  their silhouette on screen, and there is a wall right in front of them (`VoxelStage.OpenWindow` looks south from both sides
  of the figure). The last one keeps doorways whole. The window fades in and out, its middle is clean and its edge is a regular
  dither. It opens for the camera only: the wall keeps its whole shadow.

Godot 4.1 does not tell a shader whether a light or the camera is looking, so `VoxelStage` gives the camera's place to all of them as the
global uniform `camera_pos`.

`--part=touching` stands the player against the walls and the stations of the town and prints how much of the figure shows
(`--spots=temple,house` picks some); below 90 % it says so. Behind the altar's flame that is right.

**Rejected.** *Moving the figures away from the walls*: the collision would no longer be where the wall is seen. *Drawing figures
over everything*: they would show through the walls that do stand in front of them.

### Open questions

- **The frame cost on a real graphics card.** Cloud sessions have none. Lights, mist, blur, and drawing the 2D world a second time all cost. To measure on the owner's machine against `--classic-view`.
- Monsters behind a wall show from the chest up; the see-through window is only for the player. Names, bars and rings always show.

## HD-2D with flat figures — sprites in the voxel world **[DECIDED 2026-10-29]**

Owner decision after a side-by-side comparison of three presentations on the same
Ashen Depths spot (`RunCapture --only=look -- --look=voxel|2d|billboard`):

1. **All voxel** (what shipped on 2026-10-12): figures are inflated to voxels.
   The scenery is the richest, but generated or hand-cleaned character art loses
   its detail (faces and small shapes soften) and is never seen as drawn.
2. **All 2D** (the "Voxel graphics" setting off): figures are crisp, but the
   caverns never had 2D art: flat brick walls, old square lava. Every environment
   would have to be repainted with front-facing walls.
3. **HD-2D, flat figures** (chosen, "sin duda"): the voxel world stays (terrain,
   cave walls, liquids, lights, shadows, depth of field) and everything that moves
   — characters, monsters, bosses, effects — is its **2D sprite as a camera-facing
   plane** in that world, lit and shadowed by it. This is Octopath Traveler's
   recipe, and the art pipeline gets simpler: a sheet generated with
   `tools/comfyui/spritegen.py` (ComfyUI) or cleaned in Aseprite is what the
   player sees, frame for frame.

**How it works [IMPLEMENTED 2026-10-29].** A figure is shown flat when it has **no
voxel model**: `VoxelStage.Track` gives any character, monster or boss sprite (a
`CharacterBody2D`'s sprite from `assets/sprites/player|enemies|bosses`) without a
`.glb`, whether it is in the scene from the start or appears later, a `VoxelActor` with `Flat` set, which draws a `Sprite3D` of the current 2D
frame (engine billboard, nearest filtering, shaded, alpha-cut so it casts a shadow,
flipped with `FlipH`, feet 0.15 m up so they clear the floor slabs). Projectiles and
downed co-op players lie on the ground. The overhead bars lift above a flat figure's head. `VoxelActor.ForceFlat` and
`RunCapture --only=look` remain for comparisons.

**Deaths.** Flat figures burst into their own pixels: `View3D/DeathBurst` turns the
current frame's opaque pixels into cubes of their colours (cached per frame; one
MultiMesh for every death of a frame). The effect lives in one place on purpose, so
it is easy to change (owner): `DeathBurst.Style` (`Pixels` / `None`), the
`Monster` and `Boss` presets (cubes, power, life, cube size in pixels), or replace
`DeathBurst.Play` with another effect. Figures still in voxels keep `VoxelDebris`.

**Owner answers (2026-10-29).** Props stay voxels as part of the scenery, but
redrawn so their design matches (done on 2026-12-27). Deaths burst into
pixels, configurable (above). Monsters will face four directions, like the player.
The "Voxel graphics" switch is removed.

**Attack animation [IMPLEMENTED 2026-10-29].** Every cast (`SkillUser.CastStarted`)
plays `attack` + the facing suffix once from its first frame (a cast during it
restarts it); walk/idle resume when it ends. On a co-op client other players'
puppets don't cast, so they don't play it. `hurt` is not played (owner: not for
now).

## Before the sculpted art

- **2026-10-12 to 2026-12-27: EasyPixel.** Sprites were written as rows of characters in TypeScript and
  exported by [EasyPixel](https://github.com/AlvaroFalcon/EasyPixel)'s core (in `tools/art`). At 16×24 the characters were too small to read, so the
  classes were redone at 32×48 with a parametric painter, and the rest stayed at half that detail and scaled
  ×2 to ×3.5: that mismatch is what the sculpted art fixes. Its code and sources were **deleted on 2026-12-27**;
  they are in git's history, last in commit `0b763b2`.
- **2026-10-29: ComfyUI** (`tools/comfyui/`), local image models on the owner's PC, gave the Arcanist's concept
  and his hand-cleaned sheet. It stays for ideas.

**Alternatives considered.** Drawing in the live editor through its MCP server (nicer to watch, not
reproducible in CI); PNGs with no source (rejected: nothing could be rebuilt or checked).
