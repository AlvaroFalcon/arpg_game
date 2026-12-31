# How skills look

Every skill was reviewed on 2026-12-31 (`RunCapture --only=skills`) and most of them were flat discs, rings and bands you can see through, next to figures in detailed pixel art. This is how they are being redrawn, in groups.

| Group | Skills | State |
|---|---|---|
| Bolt | Spark | **[IMPLEMENTED 2026-12-31]** |
| Blows | Cleave, Double Strike, Glacial Hammer, Storm Strike | **[IMPLEMENTED 2026-12-31]** |
| Ground | Sunder, Leap Slam, Frost Nova, Meteor | **[IMPLEMENTED 2026-12-31]** |
| Fire, oil and blood | Douse, Combust, Exsanguinate, the bursts of Fireball and Spark | **[IMPLEMENTED 2026-12-31]** |
| Curses and auras | the ten of them | next |
| The rest | Blink, Throwing Knives, Ethereal Blades, Ancestral Totem | last |

## The rules

1. **What is drawn is what it hits.** A mark on the floor has the radius (or the length) of the damage, with everything that widens it. `DRAWN-IS-HIT-*` in `SkillKitTest` holds the ground skills, the bursts and the three that work on ailments to it. A ragged edge eats a fixed number of pixels at most, not a share of the radius, or a grown area would show a quarter less than it reaches.
2. **Like the sprites**: whole pixels, never scaled or turned; colours of `tools/art/sculpt/palette.json`; hard edges, thinning out in dots or in patches, not by fading. A grown area has more pieces, not bigger ones.
3. **Nothing on the floor covers a figure.** Marks go under everybody's feet. Pieces stand in the 3D world, so they hide what is behind them and are hidden by what is in front.
4. **Boss warnings stay as they are**, red and filled. Nothing of the player's may be mistaken for one: where Meteor will fall is a shadow and two thin orange rings, with no colour inside.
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
- **Meteor**: a shadow and a ring that closes, a burning rock from the upper right, a blast of several fires, and burnt ground with flames on it.
- **Douse**: a dark pool that spreads to the edge, with short glints on its ripples and a few splashes. The glints are few on purpose: with more of them it was lava.
- **Combust**: a front of flames that runs from the middle to the edge, and a small blast on every body it sets off.
- **Exsanguinate**: blood in streaks from the middle to the edge, and a crown of it on every body.
- **A burst of fire** (Fireball's, the one Chain Reaction adds to Combust, a body that dies of a fire hit): a blast, small ones around it, a ragged ring of flame and burnt ground. Of cold (Frostfire), it is Frost Nova's; of lightning (Spark's Arc Blast), forks of blue light. `SkillArt.BurstOf` picks by the damage.

A body that bursts and hurts nobody else (Combust and Exsanguinate without their splash) marks no floor: a mark says "it reaches this far", and it does not reach.

A pack that bursts at once would lay thirty marks in one spot, so a burst leaves none if one as big has just been drawn there, and no blast comes up on top of another (`FloorMark.Covered`, `FxPieces.Crowded`; `PACK-BURST-MARKS`). It is one node and one draw saved each time, and the monsters inside stay visible.

Still plain rings: the bursts of keystones (`RunState`, `RealityController`), of curses, of the ascendancies, and the ones Blink leaves with two of its nodes.

A skill with its own look throws no coloured cubes (`HdView.OnImpact`).

## Co-op

Bursts and blows carry their look to the clients in one byte (protocol 9), and each machine throws its own pieces: where each crystal stands is not the same on every screen, how big the thing is is. A look the client does not know is drawn plain. `SKILL-LOOKS-ON-CLIENT-*` in `CoopSmokeTest` checks that they arrive.

## The right colours on screen

The 3D picture goes through a film curve that washes out anything that shines by itself. `on_screen.gdshaderinc` has that curve backwards (`as_drawn`), so a colour of the palette reaches the screen as it is in the palette. Everything unshaded in the stage uses it: the floor's picture, the strokes, the fire.

## Rejected

- **Sheets of frames for the marks**: areas grow with the build, and a sheet would have to be stretched or drawn at every size.
- **Particles of the engine**: they turn, scale and fade, which is what tells them from the rest of the art.
- **The strokes on the floor**: they passed under the monsters they hit.
