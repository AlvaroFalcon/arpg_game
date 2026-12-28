---
paths:
  - "tools/art/**"
  - "assets/sprites/**"
  - "assets/portraits/**"
  - "assets/tiles/**"
  - "assets/ui/**"
  - "assets/voxels/**"
  - "tools/launcher/Assets/**"
---

# Art

Before drawing or changing anything, read `docs/design/art-pipeline.md` ("Style contract", "Adding or
changing something", "Portraits"). The owner wants all the art homogeneous, pretty and detailed, at the
Arcanist's level.

- Images are outputs. Change their source in `tools/art/sculpt/` and rebuild; a PNG edited by hand is
  lost in the next build and fails `build.py --check` (in `scripts/check_all.sh` and CI).
- One art pixel is ×1 everywhere and every colour comes from `tools/art/sculpt/palette.json`: that is
  what makes pieces from different sessions match. Reuse a ramp before adding one: touching the
  palette means rebuilding every sprite (about 4 minutes).
- A new thing uses the kit (`kit.py`, `shapes.py`) and its module in `figures/`. Compare it beside what
  exists with `--try DIR`, which puts the Arcanist in the sheet for scale.
- Who each character is, and what the owner decided about their looks: `docs/design/classes.md` ->
  "Art". A portrait and its figure show the same person: change both.
- To change a portrait, edit its picture (`EDITS` in `tools/art/sculpt/paint.py`); a new prompt gives
  another person. Save the prompt and seed there.
- No spend beyond the Claude subscription, and only models and assets whose licence allows publishing
  (`docs/design/art-research.md`).
- Re-import, then look at it in the game with `RunCapture` before calling it done.
