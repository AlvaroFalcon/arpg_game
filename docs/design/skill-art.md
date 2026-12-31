# How skills look

Every skill was reviewed on 2026-12-31 (`RunCapture --only=skills`) and most of them were flat discs, rings and bands you can see through, next to figures in detailed pixel art. This is how they were redrawn, in groups.

| Group | Skills | State |
|---|---|---|
| Bolt | Spark | **[IMPLEMENTED 2026-12-31]** |
| Blows | Cleave, Double Strike, Glacial Hammer, Storm Strike | **[IMPLEMENTED 2026-12-31]** |
| Ground | Sunder, Leap Slam, Frost Nova, Meteor | **[IMPLEMENTED 2026-12-31]** |
| Fire, oil and blood | Douse, Combust, Exsanguinate, the bursts of Fireball and Spark | **[IMPLEMENTED 2026-12-31]** |
| Curses and auras | Corruption, Curse of Elements, Curse of the World; Immolation and the six timed auras | **[IMPLEMENTED 2026-12-31]** |
| The rest | Blink, Throwing Knives, Ethereal Blades, Spell Totem; the bursts of keystones, ascendancies and Blink's nodes | **[IMPLEMENTED 2026-12-31]** |

## The rules

1. **What is drawn is what it hits.** A mark on the floor has the radius (or the length) of the damage, with everything that widens it. `DRAWN-IS-HIT-*` in `SkillKitTest` holds the ground skills, the bursts, the three that work on ailments, the two curses with a circle, Immolation, and the bursts Blink leaves to it. A ragged edge eats a fixed number of pixels at most, not a share of the radius, or a grown area would show a quarter less than it reaches.
2. **Like the sprites**: whole pixels, never scaled or turned; colours of `tools/art/sculpt/palette.json`; hard edges, thinning out in dots or in patches, not by fading. A grown area has more pieces, not bigger ones.
3. **Nothing on the floor covers a figure.** Marks go under everybody's feet. Pieces stand in the 3D world, so they hide what is behind them and are hidden by what is in front.
4. **Boss warnings stay as they are**, red and filled. Nothing of the player's may be mistaken for one: where Meteor will fall is a shadow and two thin orange rings, with no colour inside, and the circles of auras and curses are lines, open inside.
5. **Short.** The blow is gone in a quarter of a second; what stays on the floor goes in one or two and a half, and never hides who is standing there. Only what is still working stays longer: an aura's ring, a curse's sign.

## The three things an effect is made of

| | What | Where |
|---|---|---|
| Mark | A picture on the floor: a crack, frost, a shadow, burnt ground, a circle with its signs. It stays where it was laid, or goes with somebody (`FloorMark.Follow`). Computed in a shader on the world's pixels, tile by tile so that none of it hangs over the void outside the level | `scripts/Combat/FloorMark.cs`, `floor_mark.gdshader` |
| Pieces | Ice, slabs, stones, dust, fire, the blast and the rock of Meteor. Sculpted sheets of frames; all the pieces of a sheet are one MultiMesh, 256 at most, so thirty crystals cost one draw | `scripts/View3D/FxPieces.cs`, `piece.gdshader`, `tools/art/sculpt/figures/impacts.py`, `auras.py` and `moves.py` |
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

- **The bursts of keystones and ascendancies** wear the look of what they do: Chain Reaction's is fire, Phase Dancer's is frost, and the Paladin's Radiance is light (`EffectLook.Holy`): beams that fall on the ground and rays that run out of them to the edge.

## Moving, throwing, turning

- **Blink**: a streak of light from where the body was to where it is, as long as the way it really went (a wall cuts both), a star where it comes out and a few motes at both ends. With *Static Wake* the ground it leaves cracks in rays; with *Frozen Arrival* it lands in Frost Nova's frost.
- **What a move leaves behind** (`ghost.gdshader`, `Dodge.SpawnGhost`): the body's outline in ink with one lit edge, which breaks up in a quarter of a second. The same for the roll, Blink, its rewind and Leap Slam; only the edge changes colour. They used to be tinted copies of the sprite, half see-through. None is left on the last 34 px, or it would stand on top of the body that arrives.
- **Throwing Knives**: sixteen headings drawn one by one, with the steel lit from the same side in all of them and a short streak behind. A projectile whose sheet has an animation called `turn` shows the picture of its heading and is not turned (`Projectile.FaceHeading`), so its pixels stay straight.
- **Ethereal Blades**: curved blades with a trail that thins out behind, all in one drawing at the height of the hands, so they pass in front of and behind whoever they cut. A blade is as long as what it cuts (`OrbitBlades.Length`), shorter only when many share a small circle and would run into each other. Lingering draws a wider circle, not bigger blades.

## Totems

- It comes out of the floor in a fifth of a second, with stones and dust, and stands inside **a ring of twelve studs that go out one by one**: that is the time it has left. It used to be a thin arc.
- When it casts, its eyes and mouths light up and a glint leaves the upper mouth.
- When its time is up it sinks back. If it is broken it flies apart: planks, feathers, the two horns, the eyes. So how it went is seen without reading anything.
- Its life bar is ink, like a monster's, and shows once it has been hit.

`BLINK-LIGHT`, `KNIFE-FACES-ITS-WAY`, `BLADES-AS-LONG-AS-THEY-CUT` and `TOTEM-RISES-AND-SINKS` in `SkillKitTest` hold this.

## Auras

Six smooth rings that only differed in colour said nothing about which aura was up, and a caster with three of them had three rings on top of each other. Immolation was a red filled circle, which is what a boss's warning looks like.

- **One ring for all of them** (`AuraShow`, `FloorMark.Look.Aura`): 34 px around the feet, with six medallions that go round slowly. Each carries the sign of an aura, always upright, and they are shared out in turns: Titan alone has the six, with Precision they have three each. When the last one ends, the ring breaks up. The signs are 7x7 bitmaps in the shader, and each means what the skill's icon does.
- **What each raises when it is cast**, and lets go now and then while it lasts, around the caster and never in front of the body:

| Aura | Sign | Raises | Lets go |
|---|---|---|---|
| Elemental Ward | shield | three shields, each with the stone of an element, that turn to face you and away | a shield |
| Elemental Storm | flame, flake and bolt | lightning, ice and sparks | a bolt or a crystal |
| Precision | eye | four flashes that close in on one point | a flash |
| Bloodthirst | drop | a jaw of teeth that shuts, and blood | a drop |
| Titan | fist | slabs of floor, stones and dust | a stone |
| Vitality | leaf | shoots that open, sway and fold | a leaf that floats up |

- **Immolation**: a line of fire at the edge of what it burns, that goes with the caster and grows with the area; flames that stand on it and stay a moment where they were lit; and a thin wave of heat that runs out to it twice a second, as often as it hurts. Nothing is filled.

## Curses

- **Corruption**: black and violet roots under the body it catches (one mark for each, not one where the mouse was), and a wisp of smoke each time it eats. Whatever bursts in shadow has the same roots: the Ruin of a cursed body reaches 80 px and they are 80 px long.
- **Curse of Elements**: a seal as big as the circle, with the signs of fire, cold and lightning in turns and a triangle with a side of each. It cracks half a second after it closes. Fire, ice and lightning come up inside it.
- **Curse of the World**: a clock as big as the circle, whose hands start fast, slow down and stop.
- **Over the head** (`CurseSigns`), as long as the curse lasts: a skull, three cracked stones, an hourglass that turns over. They stand on the monster's life bar, or on its head if it has none; a rare monster has its name there, so they hang at the left of the bar. A big monster's sign has the same pixels as a small one's.

`CURSE-SHOWN-ON-THE-BODY` and `AURAS-SHARE-A-RING` in `SkillKitTest` hold this.

A skill with its own look throws no coloured cubes (`HdView.OnImpact`).

## Co-op

Bursts and blows carry their look to the clients in one byte (protocol 9), and each machine throws its own pieces: where each crystal stands is not the same on every screen, how big the thing is is. A look the client does not know is drawn plain. `SKILL-LOOKS-ON-CLIENT-*` in `CoopSmokeTest` checks that they arrive.

Auras and curses last, so they are state and go in the snapshot (protocol 10): a byte with the auras each player has up, another with Immolation's radius if it is among them, and three bits of a monster's flags for the curses on it. Before, neither was sent, and a client saw no aura, not even its own. `AURAS-AND-CURSES-ON-CLIENT-*` checks them, and `SecuritySmokeTest` sends auras that don't exist.

A totem lasts and changes, so the host says when it stands, casts, is hurt, sinks or breaks (`RiftProtocol.TotemState`, protocol 11), and a guest who joins late is told of the ones already standing. Before, a guest saw a totem's shots and never the totem, and blades going round one were left out. `TOTEM-ON-CLIENTS` checks it, and `SecuritySmokeTest` sends totems that never end in states that don't exist. The silhouettes of another player's roll are still not sent.

## The right colours on screen

The 3D picture goes through a film curve that washes out anything that shines by itself. `on_screen.gdshaderinc` has that curve backwards (`as_drawn`), so a colour of the palette reaches the screen as it is in the palette. Everything unshaded in the stage uses it: the floor's picture, the strokes, the fire.

## Rejected

- **Sheets of frames for the marks**: areas grow with the build, and a sheet would have to be stretched or drawn at every size.
- **Particles of the engine**: they turn, scale and fade, which is what tells them from the rest of the art.
- **The strokes on the floor**: they passed under the monsters they hit.
- **A ring for each aura**, one inside another: three of them were as wide as Frost Nova and hid the floor where it matters most, at the feet.
- **One picture of a knife, turned by the engine**: at any angle but a right one its pixels were diamonds, and the light turned with it.
- **The silhouettes in the 2D layer**: they were drawn over the monsters they passed behind, and over the body that had just arrived.
- **The curses' signs on the floor, under the monster**: a pack stands so close that nobody could tell whose they were.
