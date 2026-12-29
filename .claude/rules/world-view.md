---
paths:
  - "scripts/View3D/**"
  - "resources/shaders/**"
  - "scripts/Hideout.cs"
  - "scripts/World/HideoutCatalog.cs"
  - "scripts/World/HideoutTown.cs"
  - "scripts/World/SolidBase.cs"
---

# The 3D view and what stands in the town

Read `docs/design/art-pipeline.md` ("Diorama view", "Standing in front of a wall") before touching the view, and
`docs/design/hideout.md` ("What stands is solid") before adding something to the town.

- **What stands keeps an upright depth.** Figures and props lean back only in the picture. Draw them with
  `figure.gdshader` or `prop.gdshader`, or call `at_depth` / `leaning` from `upright.gdshaderinc`. A plain material or an
  engine billboard puts their heads inside the wall behind them; an overlay needs the same (`prop_tint.gdshader`).
- **What can hide the player opens the window** of `player_window.gdshaderinc` (`hides_player`). Never decide who is in front
  by distance to the camera: the top of a wall behind the player is nearer than their chest. Compare how far south they are.
- **A shader that treats the camera and the lights differently** asks `for_a_light`: Godot 4.1 has no `MAIN_CAM_INV_VIEW_MATRIX`.
- **Shaders must compile in both renderers**: the game runs on Forward+, the quick captures on OpenGL. No `instance uniform`,
  and colours are converted only `if (!OUTPUT_IS_SRGB)`. Look for `SHADER ERROR` in the log: the game goes on without the shader.
- **What stands is solid.** A new prop needs its `PropDef.Base` (the foot of its model) and a person a `SolidBase` around their
  feet, with nobody inside a prop. `TOWN-CATALOG-HAS-BASES` and `TOWN-PROPS-ARE-SOLID` fail without them.
- **Look at it touching things, not only in the open.** After changing the view, a figure, a wall or a prop, run
  `RunCapture --only=diorama -- --part=touching` and read the pictures. The view was called done
  without anyone standing right under a house, and that is where the owner found it broken.
