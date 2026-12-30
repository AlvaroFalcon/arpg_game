# Interface look: proposals

**Status (2026-12-30): second round.** The owner likes the colours and the idea of 3 (Ink) and asked for it
closer to the pixel art of 4: that is 5 and 6 below, waiting for a choice. Nothing in the game has changed. The owner asked
for something more modern than the current interface and for several proposals to choose from, tried on a
small menu that holds every kind of element.

The menu is real Godot, not a drawing: `scenes/tools/UiLab.tscn` (`scripts/tools/UiLab/`). Run the scene and
press 1 to 6 for the proposals and 0 for today's look; it answers to the mouse. All of them hold the same
content in the same places, so only the look differs.

![The four proposals](../devlog/screenshots/ui-proposals.jpg)

Today, for comparison: [`ui-proposal-0-today.jpg`](../devlog/screenshots/ui-proposal-0-today.jpg).

## What is wrong today

Read from captures of the title, settings, character sheet, inventory, crafting, Odran's shop and the HUD:

- **No type of its own.** Everything is set in the engine's fallback font, one weight, with drop shadows.
- **Every surface is a box with a 2 px border**, and boxes sit inside boxes, so nothing leads.
- **Violet, gold, orange and five rarity colours compete.** Gold means title, selection, hover, main action
  and money at once.
- **Raw colours in tooltips**: pure yellow names, saturated green and red, no order between them.
- **Rows and buttons of different heights**, and a Close button as big as the main action.

## What others do

Looked at on the official Steam screenshots of ten games, plus player criticism of Diablo IV:

- *Octopath Traveler II* (also pixel art in a 3D world) blurs the world behind a menu and draws almost no
  boxes: hairlines, and a filled shape only on what is chosen.
- *Last Epoch* keeps panels nearly black and spends its one strong colour on the main action.
- *Metaphor: ReFantazio* gets its character from huge type and slanted cuts, not from ornament.
- *Halls of Torment* frames everything in carved stone: closest to the classic genre, and the heaviest.
- A graphic designer's critique of Diablo IV's demo names the same faults we have: "words choked with outlines
  and drop-shadow", frames "either too thick or too many", too many typefaces
  ([Blizzard forum](https://us.forums.blizzard.com/en/d3/t/diablo-iv-ui-ux-feedback-from-a-graphic-designer/9549)).

Pixel art does not force pixel lettering. Octopath and Halls of Torment use smooth type, because
an ARPG makes people read long lists of numbers.

## The proposals

| | 1. Mirror | 2. Shards | 3. Ink | 4. Workshop |
|---|---|---|---|---|
| Idea | A bevelled plate of mirror over the game, which goes out of focus behind it | One plate broken in pieces; what is chosen turns to pale glass | The brush of our title screen, and a sheet of paper for what is read | Timber and iron, like the town, in the art's palette |
| Type | Alegreya Sans | League Gothic, Barlow Semi Condensed | Grenze Gotisch, Sofia Sans Semi Condensed | Jersey 15 and Jersey 10 (pixel) |
| Accent | Pale mirror blue | Ember | Red | Gold |
| Best at | Dense screens, long sessions | Impact, clear selection | Character, story and quests | Unity with the sprites |
| Weak at | The quietest of the four | Slanted cuts waste space in dense lists | Bright paper in a dark fight; ragged edges need care at small sizes | The least modern; pixel type reads worst in long lists |
| Work to apply | Lowest | Medium | Highest | High (frames come from the art pipeline) |

**Recommended in the first round: 1, Mirror.** The game is about mirrors, so it belongs to this game and no other; it is the easiest
to read in the screens where players spend their time (inventory, crafting, skill trees); and it lets the new
art be seen behind. Its weakness, being quiet, can be mended by borrowing from 2 for the few big moments
(level-up, results, the death screen).

## Second round: ink in pixels

![5, everything in pixels](../devlog/screenshots/ui-proposal-5.jpg)
![6, pixels with smooth text](../devlog/screenshots/ui-proposal-6.jpg)

The ink, the paper and the one red of 3, drawn on the grid of 4: every drawn pixel is two units of the interface
(two screen pixels at 720p, three at 1080p, four at 1440p). Strokes have three tones, light above and dark below,
like the sprites; the sheet is torn in steps and lit from the top left.

- **Titles** are the letters of 3 redrawn in pixels by `tools/art/pixelfont.py` from Grenze Gotisch. Jacquard, a
  ready-made pixel blackletter, was tried first and dropped: "Quests" could not be read.
- **5** sets everything in pixel letters (Jersey). Closest to the request and to the sprites. The family comes
  drawn 10 and 15 pixels tall, and the size that lands on whole pixels is picked from the window: 10 at 720p and
  1440p, 15 at 1080p.
- **6** keeps smooth letters (Sofia Sans) for what is read. Easier in long lists, less of a piece.

**Recommended: 5**, trying it first on the item tooltips, which have the longest texts. If they tire, 6 is the
same drawing with another font.

Traps found: Godot 4.1 cuts a button's text to a whole number of units, and pixel letters at 1.5× lost the last
one ("Sort" became "Sor"); and short strokes scattered on the paper read as minus signs next to numbers, so the
fibres stay by its edges.

## Checked

- Captured at 1920×1080 and 1280×720 (5 also at 2560×1440); nothing clipped. Jersey 15 at body size turned "29%" into "28%" at 720p,
  so Workshop uses Jersey 10 for body text.
- Normal, hover, keyboard focus and disabled buttons are told apart in all six.
- Text contrast is about 4.5 to 1 at the lowest in all six; for Mirror, computed over a pure white world.
- Mirror and Shards were also opened inside the running town with the real renderer (Vulkan), over the HUD: the blur works on the 3D view.

Not checked: what the blur costs on a real graphics card (one pass over the panel, only while a menu is
open); colour-vision simulation; Spanish text, which runs longer than English.

## After choosing

1. The chosen look goes into `scripts/UI/UiTheme.cs`: type, colours, boxes, the shared pieces.
2. Screens in order of time spent in them: inventory and tooltips, crafting, shops, character sheet and
   skills, settings and pause, title. The layouts the owner drew (title, the mirror HUD, minimap, loot feed) stay.
3. Rarity gets a sign besides colour (a shape or a count), as `.claude/rules/ui.md` asks.
4. The laboratory, the backdrop and the fonts not chosen are deleted.

All fonts are under the SIL Open Font License, which allows shipping them; each licence is beside its font in
`assets/fonts/lab/`.
