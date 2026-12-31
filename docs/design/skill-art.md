# How skills look

Every skill was reviewed on 2026-12-31 (`RunCapture --only=skills`) and most of them were flat discs, rings and bands you can see through, next to figures in detailed pixel art. This is how they are being redrawn, in groups.

| Group | Skills | State |
|---|---|---|
| Bolt | Spark | **[IMPLEMENTED 2026-12-31]** |
| Blows | Cleave, Double Strike, Glacial Hammer, Storm Strike | **[IMPLEMENTED 2026-12-31]** |
| Ground | Sunder, Leap Slam, Frost Nova, Meteor | **[IMPLEMENTED 2026-12-31]** |
| Fire and oil | Douse, Combust, Exsanguinate, the burst of Fireball | next |
| Curses and auras | the ten of them | after that |
| The rest | Blink, Throwing Knives, Ethereal Blades, Ancestral Totem | last |

## The rules

1. **What is drawn is what it hits.** A mark on the floor has the radius (or the length) of the damage, with everything that widens it. `DRAWN-IS-HIT-*` in `SkillKitTest` holds the four ground skills to it.
2. **Like the sprites**: whole pixels, never scaled or turned; colours of `tools/art/sculpt/palette.json`; hard edges, thinning out in dots or in patches, not by fading.
3. **Nothing on the floor covers a figure.** Marks go under everybody's feet. Pieces stand in the 3D world, so they hide what is behind them and are hidden by what is in front.
4. **Boss warnings stay as they are**, red and flat. Nothing of the player's may be mistaken for one, so a player's lane or burst draws no red outline to wait for.
5. **Short.** The blow is gone in a quarter of a second; what stays on the floor goes in one or two and a half, and never hides who is standing there.

## The three things an effect is made of

| | What | Where |
|---|---|---|
| Mark | A picture on the floor: a crack, frost, a shadow, burnt ground. Computed in a shader on the world's pixels, tile by tile so that none of it hangs over the void outside the level | `scripts/Combat/FloorMark.cs`, `floor_mark.gdshader` |
| Pieces | Ice, slabs, stones, dust, fire, the blast and the rock of Meteor. Sculpted sheets of frames; all the pieces of a sheet are one MultiMesh, 256 at most, so thirty crystals cost one draw | `scripts/View3D/FxPieces.cs`, `piece.gdshader`, `tools/art/sculpt/figures/impacts.py` |
| Stroke | The path of a weapon, lying in the air at the height of the hands | `scripts/Combat/SlashEffect.cs`, `swing.gdshader` |

`scripts/Combat/SkillArt.cs` puts them together, one function for each skill. Which one a skill uses is its `Look` (`EffectLook`), in its `.tres`. The simulation (`AreaBurst`, `LineStrike`, `SlashEffect`) only says when and how big.

- **Spark** (`scripts/Combat/SparkArc.cs`): the path it flew, drawn as a bolt that breaks anew fifteen times a second. The whole bolt is one drawing command, not one per pixel.
- **Cleave**: a crescent from white to ember that crosses the arc, every other one from the other side.
- **Double Strike**: two thin stabs of steel, crossed.
- **Glacial Hammer**: the same crescent in ice, and crystals that come up along it and break.
- **Storm Strike**: a bolt along the thrust, like Spark's, and three forks that open over the arc.
- **Sunder**: the ground splits from the feet to the end of the lane over embers that cool, with slabs thrown to both sides.
- **Leap Slam**: cracks from the feet to the radius, slabs that tip up, stones and dust.
- **Frost Nova**: a wave of frost, and three rings of crystals that come up as it passes and break one after another.
- **Meteor**: a shadow and a ring that closes, a burning rock from the upper right, a blast of five fires, and burnt ground with flames on it.

A skill with its own look throws no coloured cubes (`HdView.OnImpact`).

## Co-op

Bursts and blows carry their look to the clients in one byte (protocol 9), and each machine throws its own pieces: where each crystal stands is not the same on every screen, how big the thing is is. A look the client does not know is drawn plain. `SKILL-LOOKS-ON-CLIENT-*` in `CoopSmokeTest` checks that they arrive.

## The right colours on screen

The 3D picture goes through a film curve that washes out anything that shines by itself. `on_screen.gdshaderinc` has that curve backwards (`as_drawn`), so a colour of the palette reaches the screen as it is in the palette. Everything unshaded in the stage uses it: the floor's picture, the strokes, the fire.

## Rejected

- **Sheets of frames for the marks**: areas grow with the build, and a sheet would have to be stretched or drawn at every size.
- **Particles of the engine**: they turn, scale and fade, which is what tells them from the rest of the art.
- **The strokes on the floor**: they passed under the monsters they hit.

## Open questions

- An area grown to twice its size has the same number of fires and blasts as the plain one, spread thinner.
