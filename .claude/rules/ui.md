---
paths:
  - "scripts/UI/**"
  - "scenes/ui/**"
  - "scenes/menus/**"
  - "scripts/Core/GameSettings.cs"
---

# UI, HUD, menus and accessibility

Before changing these files, read `docs/design/menus.md` (flows, HUD from the owner's sketch,
controls, settings).

- **Run and observe:** a change on screen is captured windowed (`RunCapture --only=<area>`, Xvfb
  recipe in `docs/knowledge/toolchain.md`) and the PNG is read before it is done; clipped text, overlaps, missing
  elements and wrong colours are defects. Before/after captures for a PR go in
  `docs/devlog/screenshots/`.
- Every action gets visible feedback within 100 ms; anything slower shows progress, what is
  happening in plain words and a way to cancel. Errors say what went wrong and what to do next,
  next to where the player acted, never only in a log. Empty states explain how to fill them.
- Anything placed over the world goes through `View3D/Diorama.cs` (`ToScreen`, `Mouse`), never
  `CanvasTransform` or `GetGlobalMousePosition()`: the camera has perspective and those answer for the
  flat world, further off the further from the middle of the screen.
- One primary action per screen; destructive actions confirm. The same thing looks and behaves
  the same everywhere (Esc goes back, Enter confirms).
- Layout is 1280×720 logical and must hold at 1080p, 1440p and ultrawide; body text at least
  14 px; nothing clipped.
- **The look is ink in pixels** (`docs/design/menus.md` -> "Look"; read it before drawing anything):
  black ink where you act, torn paper for what you read, red only for what is chosen or the one main
  button. Build screens from `scripts/UI/UiTheme.cs`, `InkButton` and `PaperCard`, draw with
  `scripts/UI/Ink.cs` (the launcher has a copy of the brush and its colours, `tools/launcher/Ink.cs`:
  change both); extend them, don't style per screen. No `StyleBoxFlat`, font size or colour
  literal in a screen: a `Letter` and a `Tone`. Copy in sentence case, without capitals, exclamation
  marks, long dashes or dots between facts; "3 of 5", "+40%". Tooltips go through `UiTheme.InstantTooltip`,
  never `TooltipText`. Pixel art comes from the pipeline in `tools/art/sculpt/`.
- Accessibility: information is never carried by colour alone (rarity also by label, border or
  sound; telegraphs also by shape). Never remove an effect for everyone to fix it for some: make
  it an option. Options persist through `GameSettings`; remapping goes through `InputMap` and must
  survive co-op and the playground. Check captures against the Game Accessibility Guidelines and
  simulate colour-vision deficiencies on them before judging colours.
- A co-op flow that touches the session or transport follows `.claude/rules/multiplayer.md`.
  Changes to gameplay rules are the owner's call, not a UX fix.
