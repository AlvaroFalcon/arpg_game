# ARPG Game — Project Guide

Godot game project. This file orients any agent (or future-you) working here.

## Engine rules

- **Godot 4.x only.** Never write or suggest Godot 3 syntax/APIs.
- **Language: C# (.NET), not GDScript.** Requires the Mono/.NET build of the Godot editor (plain `Godot.app` cannot run C#) — see "Toolchain" below.
  - `[Export]`, `[Signal]`, `[GlobalClass]` attributes (not GDScript annotations)
  - Signals: `[Signal] public delegate void FooEventHandler(int bar);` + `Foo += Handler;` / `EmitSignal(SignalName.Foo, x)`
  - Nodes/scenes still authored as `.tscn`; scripts attached are `.cs`
  - Nullable reference types and modern C# (target framework set by the Godot-generated `.csproj`, currently `net6.0`) — don't fight the generated project settings
- Prefer composition via scenes + partial classes/components over deep inheritance chains.
- If a Godot C# API is unclear or version-sensitive, check the installed Godot version first (`godot --version`, and confirm it's the **mono** build) rather than assuming — the C# API has real gaps vs GDScript that shift between versions.

## Target platforms

- **Windows and macOS only, for now.** No Web/HTML5 export — the .NET runtime doesn't run in the browser sandbox, so C# projects structurally cannot export to Web in Godot 4 (not a temporary gap). If Web ever becomes a requirement, that means dropping C# for GDScript, not a build-config fix.
- Export presets live in `export_presets.cfg`, **committed to git** (Godot's own docs confirm this is safe — no secrets, just build config). Two presets exist: `Windows Desktop` → `build/windows/ArpgGame.exe`, `macOS` → `build/macos/ArpgGame.zip`. Both verified working end-to-end (real `dotnet publish` + packaged exe/app bundle) as of project setup.
- To export: `godot --headless --path . --export-release "Windows Desktop" build/windows/ArpgGame.exe` (or `"macOS" build/macos/ArpgGame.zip`) — this alone triggers the C# publish step, no separate build command needed. `build/` is git-ignored (export output, not source).

## Toolchain

Summary of the traps; the full notes, recipes and dates are in `docs/knowledge/toolchain.md`. Read
it before building or running Godot, a test or a capture.

- Godot **4.1.1 mono** with .NET 6 (`global.json`). A non-mono Godot loads the project without
  errors but ignores every C# script, and strips `script = ExtResource(...)` from scenes it saves.
- Mac (the owner's machine): open the editor only with `scripts/run_editor.sh`; never invoke Godot
  through a symlink (it disables C#); `DOTNET_ROOT=~/.dotnet` and `~/.dotnet` first on `PATH`,
  together, for every Godot call (`scripts/run_headless.sh` does it).
- Linux cloud sessions: Godot under `/opt/godot`, `GODOT_BIN` at the real binary. Without a .NET 6
  SDK use the .NET 8 recipe: move `global.json` aside for the command and **always put it back**.
  A fresh checkout needs a one-time import; check `ls .godot/imported | wc -l` is in the hundreds.
- Headless runs use the last compiled DLL: build first with `dotnet build ArpgGame.csproj`. Pass
  scenes as `res://...` with `--quit-after <frames>`.
- Judge a headless test **only by its `RESULT: PASS` line** in a log or its mirror file, never by
  exit codes, the process exiting or the absence of FAIL lines: dead C# prints nothing, scenes
  using navigation hang at shutdown after passing, and stdout is block-buffered.
- Kill leftover Godot processes between runs (`pkill -9 -f "[G]odot.*--headless"`; the bracket
  keeps the pattern from matching your own shell): leftovers silently disable C#.
- Known flakes on .NET 8: `CoopRealityTest` (`gchandle` crash on a scene change) and
  `SkillReworkTest`'s `SPARK-PIERCES-ONE`. Re-run before blaming a change.

## Backlog

- `docs/backlog.md` — the agreed order of work for the player feedback of 2026-11-09 (epic issue #53 and its 17 sub-issues). Read it when asked "what's next"; tick an item there when its issue is done.

## Product and planning big efforts

- `docs/knowledge/product.md` holds who the game is for, its three pillars (theorycrafting, grind
  and gear, story and lore), the current goal and what is not a priority. Judge whether a request is worth it against it
  before designing (the product check of `project-kit:feature`); update the file when the owner
  decides something about goals or priorities.
- Work too big or too foggy for one session is charted with `/project-kit:wayfinder` (the
  `project-kit` plugin, declared in `.claude/settings.json`): a map issue labelled
  `wayfinder:map` with decision tickets as sub-issues (`wayfinder:research|prototype|grilling|task`),
  one ticket per session. The owner's GitHub Project shows them as a board (it auto-adds issues
  labelled `wayfinder`). Inside a map, decision tickets put their questions to the owner in rounds
  with `project-kit:grilling`.
- Ask the owner only what would lead to materially different work or is hard to undo, with a
  recommended answer. Decide the rest and say what you assumed. Facts are looked up, never asked.
  A full interview (`project-kit:grilling`) is for when the owner asks for one. Explain in Spanish;
  say what something means, not just its name.
- The labels are created by `.github/workflows/labels.yml`; add new ones there.

## Git rules

- **NEVER push directly to `main`** — not a commit, not a merge, not a tag — unless the owner explicitly says so for that specific push. Work goes on a branch and reaches `main` through a pull request the owner merges. (Every push to `main` publishes a release.)
- Open PRs with the `create-pr` skill (`.claude/skills/create-pr/`): it fixes the description format (what's new, what changed, what to test, acceptance criteria).
- **The repository's language is English**: code, docs, commits, and the title and body of pull requests. Spanish is for talking to the owner and for the players' patch notes.

## Working rules

- **Watch a regression test fail before you trust it.** Every bug fix gets a check that would have caught the bug: run it against the *unfixed* code, see it FAIL, then apply the fix and see it PASS. A test only ever seen passing is not known to test anything — the fixture, not the assertion, is what usually makes it useless (e.g. a scenario where the buggy branch is never reached).
- **Run and observe anything a player can see.** Compiling proves the code loads and tests prove the logic; neither proves the text fits in the box. A change to UI, HUD, menus, VFX or anything on screen is launched windowed and captured before it's called done: `RunCapture` (`--only=<area>`, Xvfb recipe in `docs/knowledge/toolchain.md`) or a dedicated capture, then `Read` the PNG and compare with what was asked. Clipped text, overlapping panels, missing elements and wrong colours are defects. Capture the awkward cases too (against a wall, in a corner, behind something), not only the open floor. Keep captures meant for a PR or devlog in `docs/devlog/screenshots/`.
- Never skip, disable or loosen a check to get a green run; a known flake is recorded in `docs/knowledge/toolchain.md`, not silenced.

## Scripts

One line each; flags, capture modes and procedures are in `docs/knowledge/tools.md`.

- `scripts/check_all.sh`: every check CI runs (docs checker and C# build). Run it before a PR.
- `scripts/run_all_tests.sh [filter]`: builds C#, runs every `scenes/tests/*.tscn` headless and
  judges each by its `RESULT:` line. It kills `Godot.*--headless`, your own shell included if its
  command line contains that: run the Godot import and the tests in separate shell calls.
- `scripts/autoplay.sh`: the autoplay bot for balance work (Survival Rift, `--mode=reality`,
  `--mode=matrix`); lines are mirrored to `user://autoplay.log`.
- `scripts/coop_local.sh`: co-op on one PC. Co-op tests and the bandwidth bench:
  `.claude/rules/multiplayer.md` and `docs/knowledge/tools.md`.
- `scripts/flaky_stats.sh`: runs suites N times and tabulates; the `test-flakiness` skill reads it.
- `scenes/tools/RunCapture.tscn -- --only=<area>`: windowed screenshots per area (menus, ui,
  endgame, crafting, town, coop, rift, quests…; the list is in `docs/knowledge/tools.md`).
- `.github/workflows/release.yml` + `tools/launcher/`: every push to `main` publishes a release
  (`docs/design/distribution.md`).
- `tools/skill-tree-editor/` (Escaldón's Workbench): a skill number changed in the game must reach
  its claude.ai page; the refresh procedure is in `docs/knowledge/tools.md`.
- The hidden playground: Ctrl+Shift+P in the hideout or `-- --playground` (`docs/design/playground.md`).
- `tools/art/sculpt/build.py`: all the art, sculpted in code from one palette (portraits and skill icons: painted by a
  free local model, `paint.py`, then cut to the same palette); never edit a PNG by hand
  (`docs/design/art-pipeline.md`). Re-import after art changes.

## Game structure

Title screen → character select/create (a new character first plays The Threshold) → the hideout
town (stations: Odran, Ysolde, the Artificer, Escaldón, the altar) → the Mirror → an Altered
Reality (a cavern generated on every entry) → back home; the hideout portal opens the Survival
Rift. The full flow, where each system's code lives and the repo layout are in
`docs/knowledge/game-structure.md`; the annotated tree is `docs/PROJECT_MAP.md`. Conventions that
apply everywhere:

- Gameplay events other systems listen to go through the static `GameEvents` bus
  (`scripts/Core/GameEvents.cs`); tooltips through `UiTheme.InstantTooltip`, never `TooltipText`.
- Autoloads (`scenes/core/`: `GameSettings`, `Profile`, `Sfx`, `HdView`, `NetSession`) may be
  absent: tests run scenes directly, so code must tolerate that.
- 2D simulation, voxel presentation: gameplay is 2D nodes, `scripts/View3D/` draws the voxel
  world. 2D sprites are hidden with `SelfModulate` alpha 0, so never use `SelfModulate` for
  gameplay effects. Headless runs never create the 3D stage.
- The 3D camera has perspective, so the 2D world is not where the screen shows it: in the world, take
  the mouse from `Diorama.Mouse`, place interface with `Diorama.ToScreen`, and mark what stands over
  something (names, bars) with `IUpright`; the rest is drawn on the floor by itself
  (`docs/design/art-pipeline.md` -> "Diorama view").

## Design documentation policy

There is **no upfront GDD**. Design specs get written down incrementally:

- When a mechanic/system is **decided** (even before code exists) or **implemented**, write it up in `docs/design/<topic>.md`.
- Keep each doc scoped to one system (combat, inventory, movement, enemy AI, itemization, etc.), not one giant doc.
- Include: what it is, why it was designed that way, alternatives considered/rejected, open questions.
- Whoever reaches a concrete design outcome writes it up, following `docs/knowledge/design-method.md`; an implementation detail that turns out to be a design decision is flagged to the owner and documented the same way.

## Devlog policy

- After a session with notable progress (a working feature, a hard bug solved, a design pivot), append a short raw entry to `docs/devlog/journal.md`: date, what changed, why, screenshot references if relevant.
- Periodically (when asked, or when the journal has enough material), the `/devlog` skill compiles journal entries into a polished post under `docs/devlog/posts/`, technical but friendly, explaining decisions and trade-offs, embedding screenshots from `docs/devlog/screenshots/`.
- Screenshots: capture via the headless/editor run tooling below, save into `docs/devlog/screenshots/`, reference with relative markdown image links.

## Where knowledge lives

| Topic | File |
|---|---|
| Who the game is for, pillars, goals, priorities | `docs/knowledge/product.md` |
| How design, balance and economy work is done | `docs/knowledge/design-method.md` |
| Toolchain, headless runs and their traps (full notes) | `docs/knowledge/toolchain.md` |
| Scripts, test scenes, capture modes, tool procedures | `docs/knowledge/tools.md` |
| Game flow, where each system's code lives, repo layout | `docs/knowledge/game-structure.md` |
| Each system's design (one doc per system) | `docs/design/` |

Each area with its own constraints also has a rule, `.claude/rules/<area>.md`, which loads by
itself when you open its files. `scripts/check_all.sh` runs every check CI runs (the docs checker
`scripts/check_docs.py` and the C# build); run it before a PR.

## Who to ask

The main session does the work itself, so that whoever plans a change also carries it out.
Delegate to a subagent when it pays for the context it has to rebuild: independent work in
parallel, a search or a log whose output you won't need again, or a review by someone who did not
write the change.

| Agent | Use it for |
|---|---|
| `researcher` | Searches wide enough to flood the conversation, independent questions in parallel, wayfinder research tickets: facts from the code, the design docs and the web, with sources. Read-only; project-kit catalog |
| `verifier` | The Verify step of `project-kit:feature`: checks a change against its spec criterion by criterion, with the tests and captures. Runs commands, never edits; project-kit catalog |
| `security-expert` | An independent security review: co-op networking (RPCs, UPnP, join codes, rate limits), untrusted data (network payloads, saves), DoS, privacy; threat model + attack tests |

Area rules load by themselves when their files are opened: `.claude/rules/godot-csharp.md`
(C# and scenes), `.claude/rules/multiplayer.md` (`scripts/Net/`, the co-op tests),
`.claude/rules/ui.md` (UI, menus, HUD, accessibility), `.claude/rules/world-view.md` (the 3D view, its
shaders and what stands in the town) and `.claude/rules/art.md` (the art and its tools: read it before
drawing anything). The method for design, balance and economy
work is `docs/knowledge/design-method.md`; performance work follows `docs/design/performance.md`
-> "How performance work is done here".

## Skills for repetitive work

| Skill | Use it for |
|---|---|
| `create-pr` | Opening a PR with the project's description format (never pushes to `main`) |
| `graphify` | Building and querying the knowledge graph (see "Knowledge graph" below) |
| `balance-check` | Balance against `docs/design/balance-testing.md`'s targets: outliers, degenerate combos, economy |
| `test-flakiness` | Telling flaky suites from broken ones (`scripts/flaky_stats.sh`) |
| `soak-test` | Long bot runs watching for leaks, frame-time drift and state that breaks after N repetitions |
| `patch-notes` | Player-facing patch notes from git history, in Spanish |
| `reverse-document` | A missing or outdated design doc, drafted from the code |
| `content-audit` | What the design docs say exists vs what the code implements |
| `devlog` | Journal entries and devlog posts |

Design-doc templates for economy and difficulty work: `docs/design/templates/`. Several skills and
knowledge files are adapted from Claude Code Game Studios (MIT, `.claude/THIRD_PARTY.md`).

## Knowledge graph (graphify)

- `graphify-out/` holds a knowledge graph of the code (tree-sitter AST, free) and the design docs (LLM-extracted, cached in `graphify-out/cache/`), built by the project skill `.claude/skills/graphify/` (`/graphify`). The CLI is the PyPI package `graphifyy` (`pip install graphifyy`; cloud sessions install it in the environment's setup script; the skill installs it itself if missing). What it skips: `.graphifyignore` (art, screenshots, devlog).
- For cross-cutting questions ("what touches `CastContext`?", "how does a curse reach `Health`?") try `graphify query "<question>"`, `graphify path "A" "B"` or `graphify explain "X"` before a wide grep, then read only the lines it points at. `graphify-out/GRAPH_REPORT.md` is the architecture overview (god nodes, communities). The graph can lag behind the code: trust the source when they disagree.
- `graph.json`/`graph.html` (~10 MB, rewritten whole on every build) and the AST cache are git-ignored: **on a fresh checkout run `graphify update .` first** (~10 s, no LLM) — it rebuilds the whole graph, docs included, from the committed `graphify-out/cache/semantic/`. After code changes run it again; after design-doc changes run `/graphify . --update` (re-extracts only the changed docs) and commit `graphify-out/` (report, manifest, semantic cache).

## MCP tools available

- `mcp__godot__*` — scene creation, node manipulation, running/stopping the project, reading debug output. Prefer these over raw CLI when doing structured scene edits.
- Context7 — use for any Godot API / GDScript question where behavior might be version-specific; don't rely on training data for engine APIs.
