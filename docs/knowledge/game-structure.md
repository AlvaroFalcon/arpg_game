# Knowledge: game structure and repo layout

How the game flows from the title screen to the endgame, where each system's code lives, and the
repo layout, moved from `CLAUDE.md` (2026-12-24). The annotated tree, the mind map and how the
code layers depend on each other are in `docs/PROJECT_MAP.md`.

## Game structure (PoE-style endgame + persistent characters)

- Main scene `scenes/menus/MainMenu.tscn` → press any key → Start → Solo or With friends (friends: a lobby leading into the host's shared hideout; from a solo hideout, Esc → Invite friends opens it online; any player proposes a Rift or reality with a 30 s popup — `docs/design/multiplayer.md`) → (character select/create; a new character first plays The Threshold, the introduction reality — `docs/design/tutorial.md`) → `scenes/Hideout.tscn` (a walled town — `docs/design/hideout.md`; H opens its edit mode) → Mirror (F) → `scenes/reality/Reality.tscn` (an Altered Reality: a cellular-automata cavern generated fresh on every entry, behind a loading screen — `CaveGenerator`; the older room-graph layouts are kept in `LayoutCatalog.RoomLayouts` and still build the tutorial — packs, boss behind a gate) → exit portal → hideout. The town has Odran the Trader (sell/buyback, shards) and Ysolde's Furnishings (floor tiles, decorations) in the plaza and the Artificer's forge (disenchant, forge) in the smithy, and Escaldón east of the plaza (Buy skills: every skill by character level; Your skills: levels for gold up to 20 and each skill's upgrade tree — `docs/design/skills.md` -> "Rework of 2026-10-30", "Escaldón sells the skills"); orbs are used from the inventory's Crafting tab (I) — `docs/design/crafting.md`. Orbs, dust and the town layout are account-wide (`Profile.Currency`, `Profile.Hideout`). The hideout portal is the Survival Rift (`scenes/run/Run.tscn`, the original survivor mode; the Colossus kill asks whether to take the reward or keep going — `docs/design/run.md`). `scenes/Main.tscn` is the original dummy sandbox ("Training Grounds", no longer on the menu). Controls since 2026-11-01: skills LMB/RMB/Q/E/R/T, Space = the dodge roll or the movement skill in the Space slot (Blink, Leap Slam — `docs/design/skills.md` -> "Auras, totems and stacks"), flasks 1/2, interact F, pick up G, map Tab; the HUD is the owner's sketch (mirror vitals, square minimap + clock + quests top right, loot feed left) — `docs/design/menus.md` -> "UI from the owner's sketch".
- Persistent character code lives in `scripts/Characters/` (classes, passive tree, gems/loadout, ascendancies, class resources; three base classes — Rogue, Warrior, Thaumaturge (id `arcanist`) — each evolving into two ascendancies, and skills tied to no class: `docs/design/classes.md` -> "The six evolutions"); realities in `scripts/World/` (layouts, flow field, tiers, controller). Design: `docs/design/endgame.md`, `classes.md`.
- Gameplay events other systems may listen to (quests) go through the static `GameEvents` bus (`scripts/Core/GameEvents.cs`); UI tooltips go through `UiTheme.InstantTooltip`, never the built-in `TooltipText`.
- Quests: `scripts/Quests/` (pure `QuestBook` rules, `QuestCatalog` with all the copy, `QuestService` facade) and `scripts/UI/Quest*.cs` (world marker, dialogue, toast, tracker, log on J). Six tutorial quests unlock by themselves and teach one station each; they listen to `GameEvents` (via the `Profile` autoload), pay through `Player.Wallet`, and save in `CharacterData.Quests` / `Profile.Quests` — `docs/design/quests.md`.
- Autoloads (`scenes/core/`): `GameSettings` (user://settings.cfg), `Profile` (characters + stash, user://profile.json), `Sfx` (procedural sounds/music), `HdView` (voxel HD-2D view), `NetSession` (co-op session and every RPC — `scripts/Net/`). Code must tolerate their absence: tests run scenes directly.
- **Graphics: 2D simulation, voxel presentation.** Gameplay is all 2D nodes; `scripts/View3D/` renders a voxel 3D world under the 2D canvas with a camera that follows the Camera2D. By default it is the diorama view, a perspective camera: `DioramaOverlay` lays what is drawn in 2D on the 3D floor and `Diorama` answers where a point is on screen and what the mouse points at. `-- --classic-view` is the previous orthographic one, where the ground lines up pixel for pixel with the 2D world. 2D sprites are hidden via `SelfModulate` alpha 0 — don't use `SelfModulate` for gameplay effects. Headless runs never create the 3D stage. Forward+ captures in the cloud: install `mesa-vulkan-drivers`, run with `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json` and `--rendering-driver vulkan` (Compatibility/opengl3 works but has no shadows/glow/DOF in 4.1).
- Design docs per system: endgame, classes, run, progression, quests, dodge, enemies, bosses, menus, art-pipeline, distribution, tutorial, crafting, hideout, multiplayer, playground (plus the earlier movement, skills, stats, items, affixes).

## Repo layout

```
project.godot
scenes/            # .tscn, organized by feature/area
scripts/           # .gd / .cs, mirrors scenes/ structure where sensible
assets/            # art, audio, fonts (all of it built by tools/art/sculpt)
tools/art/         # sculpt/ builds all the art (Python)
addons/            # third-party plugins
docs/
  design/          # design decisions, written AFTER a system is decided/implemented (see below)
  devlog/
    journal.md     # raw running notes, append-only, one entry per notable session
    posts/         # polished devlog posts drafted from journal.md
    screenshots/   # images referenced by devlog posts
build/             # git-ignored export output (Windows .exe, macOS .app/.zip)
ArpgGame.csproj / .sln  # generated by Godot, targets net6.0 — don't hand-edit the TFM
```
