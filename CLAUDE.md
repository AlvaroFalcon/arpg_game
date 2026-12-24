# ARPG Game — Project Guide

Godot game project. This file orients any agent (or future-you) working here.

## Engine rules

- **Godot 4.x only.** Never write or suggest Godot 3 syntax/APIs.
- **Language: C# (.NET), not GDScript.** Requires the Mono/.NET build of the Godot editor (plain `Godot.app` cannot run C#) — see Toolchain below.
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

- Godot editor: **Mono/.NET build** required, installed at `~/Applications/Godot_mono.app` — the standard (non-mono) build silently can't load C# scripts. `godot --version` must contain `mono`.
- **Always open the editor via [scripts/run_editor.sh](scripts/run_editor.sh), never from Finder/Dock/`open`.** A GUI-launched app gets a minimal environment without your shell `PATH`, so Godot can't find the SDK at `~/.dotnet` (it probes `/usr/local/share/dotnet`, which doesn't exist here) and fails with *"Failed to load .NET runtime ... hostfxr"* — C# is then dead in that session. The script exports `DOTNET_ROOT`/`PATH` first and refuses to launch a non-mono binary.
- `global.json` pins the .NET 6 SDK (roll-forward within 6.0) so machines/CI runners with newer SDKs still build with 6. .NET SDK: installed at **`~/.dotnet`** (.NET 6 SDK, matches this project's `net6.0` target). **Do not rely on a Homebrew-installed `dotnet`** if one exists on this machine — Homebrew's keg layout puts `hostfxr` under `libexec/host/fxr/` instead of the standard location Godot's resolver checks, and if it's a newer major version (e.g. 7.x) than this project targets, Godot's MSBuild/SDK resolution picks it up via `PATH` regardless of `DOTNET_ROOT`, causing a `FileNotFoundException` for `System.Runtime` at the wrong version. Both `DOTNET_ROOT=~/.dotnet` **and** `~/.dotnet` prepended to `PATH` are required together — `scripts/run_headless.sh` sets both automatically; do the same for any other Godot invocation (editor, `--build-solutions`, `--export-release`).
- Export templates: the **mono** export-templates package, installed under `~/Library/Application Support/Godot/export_templates/4.1.1.stable.mono/`.
- Known quirks (Godot 4.1.1 mono, macOS): headless `--quit`/`--quit-after` exits with code **1** by design — not a failure signal, check stdout/output files instead. `--build-solutions` run fully headless (no prior GUI editor session) can hang indefinitely after the actual compile succeeds (spamming harmless `EditorSettings` errors) — check `.godot/mono/temp/bin/Debug/ArpgGame.dll`'s existence/timestamp rather than trusting a clean process exit; prefer `--export-release`, which triggers the build internally and does exit cleanly. The one-time initial `ArpgGame.csproj`/`.sln` generation (via "Project > Tools > C# > Create C# Solution") has **no headless/CLI equivalent** in this version — it must be triggered once from the actual editor GUI; after that, headless builds/exports work fine.
- **Opening this project with a non-mono Godot silently breaks it — and corrupts scenes on save.** A plain `Godot.app` (e.g. the one at `~/Downloads/Godot.app`) loads the project without any error, renders nodes fine, but ignores every C# script: nothing responds to input, no `_Ready`/`_PhysicsProcess` runs. Worse, it **strips `script = ExtResource(...)` lines from any scene it re-saves**, because it can't resolve the C# type — so scenes silently lose their script attachments. Symptom pattern: visuals render but nothing moves, and `git diff` shows script lines vanishing from `.tscn` files. Always open with `~/Applications/Godot_mono.app` (`--version` must contain `mono`). If script lines have gone missing, restore them by hand after reopening in the mono build.
- **Never invoke Godot through a symlink — it silently disables C#.** Godot locates its bundled `GodotSharp` API assemblies *relative to the executable path it was invoked through*, not relative to the real binary. `~/bin/godot` and `~/bin/godot4` are symlinks into `Godot_mono.app`, and `~/bin` is on `PATH`, so a bare `godot` resolves there — Godot then looks for `~/bin/GodotSharp/` (which does not exist) and dies at startup with *"The specified runtimeconfig.json ... does not exist"*, `hostfxr_initialize_for_runtime_config failed`, and a `recursive_mutex lock failed` abort. Same binary, same flags, same environment: only the path it was reached by differs. `scripts/run_headless.sh` and `scripts/run_editor.sh` now canonicalise whatever they resolve (via `os.path.realpath`) before running it, so both are safe — but any ad-hoc `godot ...` invocation is still exposed. Use the real path inside the `.app`, or the scripts.
- **Never judge a headless test by the absence of FAIL lines.** When C# fails to load the scene prints *nothing*, so `grep -c ": FAIL"` returns 0 and a completely dead run is indistinguishable from a clean pass. Assert on the positive `RESULT: PASS` line and treat its absence as a failure.
- **Leftover Godot processes silently disable C#.** `scripts/run_headless.sh` decides whether it has a Mono build by running `godot --version` and grepping for `mono`. If earlier Godot processes are still alive (very easy after a run that hangs at shutdown — see the NavigationServer note below), that `--version` call itself **hangs**, the check produces no output, and the script warns *"is not a Mono/.NET build"* and runs anyway. The scene then loads with **no C# at all**: no `_Ready`, no test output, no quit condition, so it hangs forever and the log is empty. Symptom pattern: a test that passed minutes ago now produces zero output and never exits. Fix: `pkill -9 -f "Godot.*--headless"`, confirm it is empty, then re-run. Match on `--headless` rather than `Godot_mono`: the broader pattern also kills the *editor*, and relaunching that from Finder/Dock then hits the missing-`PATH` problem above. Worth doing between consecutive headless runs as a matter of course.
- **Judge a headless test by its RESULT line in a log, not by the process exiting.** Any scene that touches the NavigationServer hangs at shutdown *after* passing, and that now includes several test scenes rather than just `MovementSmokeTest` — anything asserting on movement or pickup pulls navigation in. A runner that pipes to `grep` and waits for exit will time out on a green test. Redirect to a file, poll it for `RESULT: (PASS|FAIL)`, then kill the process.
- **Godot block-buffers stdout when it is not a terminal.** A test that prints under ~4 KB and then hangs at shutdown never flushes, so redirecting to a file and killing the process yields an empty log — indistinguishable from "crashed at startup". `script -q /dev/null` does not help here (no tty is available in agent shells). Two workarounds that do: let the process exit on its own (it flushes at exit), or have the test mirror its verdict to a file before quitting — `MovementSmokeTest` writes `user://movement_smoketest_result.txt` for exactly this reason, since it is the one scene that reliably hangs at shutdown.
- **Running a scene headless does NOT build C# first.** `godot --headless <scene>` runs against the last-compiled `.godot/mono/temp/bin/Debug/ArpgGame.dll`, so new/edited `.cs` files are silently ignored until built. Build first with `DOTNET_ROOT=~/.dotnet PATH=~/.dotnet:$PATH dotnet build ArpgGame.csproj` — it's fast (~2s), exits cleanly, and writes to the same DLL path the runtime loads (unlike `--build-solutions`, which can hang).
- **Pass scene paths as `res://...`, not a relative path.** `godot --headless --path . scenes/foo.tscn` resolves the scene against the *cwd*, not the project, silently falls back to the main scene, and then runs forever if that scene has no quit condition. Use `res://scenes/foo.tscn` and add `--quit-after <frames>` as a safety net.
- Quitting a scene that used the NavigationServer can emit `FATAL: Condition "!rc_owner" is true.` at shutdown and leave the process hanging *after* everything ran successfully. Read the captured stdout to judge the result; kill the leftover process rather than treating the hang as a failure.

- **Linux (cloud sessions):** the same toolchain works on Linux. Godot 4.1.1 mono for Linux unzipped anywhere (e.g. `/opt/godot/...`), .NET 6 via `dotnet-install.sh --channel 6.0 --install-dir ~/.dotnet`, and `GODOT_BIN` pointed at the real binary. A fresh checkout must be imported once with `"$GODOT_BIN" --headless --path . --editor --quit` (with `DOTNET_ROOT`/`PATH` set — without them the editor crashes on a missing hostfxr). On a checkout with no `.godot/` at all, `--quit` can exit before the first scan and import nothing (seen 2026-11-09: `.godot/imported/` empty, every scene then fails on missing `.ctex` files and the autoplay bot hangs); use `--editor --quit-after 2000` instead and check `ls .godot/imported | wc -l` is in the hundreds. That session also found `dot.net` reachable again, so `dotnet-install.sh --channel 6.0` worked and the .NET 8 recipe below wasn't needed. Re-run that import after adding a new C# script that a scene references for the first time, and after re-exporting art (changed PNGs are only re-imported by the editor). Windowed captures work under Xvfb with the compatibility renderer: `xvfb-run -a -s "-screen 0 1280x720x24" "$GODOT_BIN" --path . --rendering-driver opengl3 res://scenes/tools/RunCapture.tscn -- --out=/tmp/shots`.
- **Cloud sessions without .NET 6 (use this whenever `~/.dotnet` has no 6.0 SDK):** the container image ships only the .NET 8 SDK/runtime at `/usr/lib/dotnet`, and `dotnet-install.sh` can't be downloaded (the proxy refuses `dot.net`). Use .NET 8 instead: move `global.json` aside for the build/test command and **always put it back** (never commit its deletion), and run Godot on the 8 runtime with `DOTNET_ROOT=/usr/lib/dotnet DOTNET_ROLL_FORWARD=Major`. Verified on 2026-10-31 (the import, `dotnet build` and all 19 suites):
  ```bash
  mv global.json /tmp/global.json.bak; GODOT_BIN=/opt/godot/Godot_v4.1.1-stable_mono_linux_x86_64/Godot_v4.1.1-stable_mono_linux.x86_64 DOTNET_ROOT=/usr/lib/dotnet DOTNET_ROLL_FORWARD=Major ./scripts/run_all_tests.sh; mv /tmp/global.json.bak global.json
  ```
  Known side effect: on the 8 runtime Godot 4.1.1's C# bridge sometimes fails a scene change with `InvalidOperationException: Handle is not initialized` / `FATAL: gchandle.is_released()` and crashes (signal 4), seen in `CoopRealityTest` when the guest leaves. It happens on clean `main` too: re-run the suite before blaming your change. `SkillReworkTest`'s `SPARK-PIERCES-ONE` is also occasionally flaky.
- **Containers without .NET or Godot at all (seen 2026-11-10):** `apt-get install -y dotnet-sdk-8.0` puts the 8 SDK at `/usr/lib/dotnet`, and Godot downloads from GitHub (`curl -sSL -o g.zip https://github.com/godotengine/godot/releases/download/4.1.1-stable/Godot_v4.1.1-stable_mono_linux_x86_64.zip` into `/opt/godot`, then unzip). On that fresh checkout `--editor --quit` imported **nothing** (0 files in `.godot/imported`, "Scan thread aborted") and tests then failed on missing textures: start the headless editor without `--quit` in the background, wait until `ls .godot/imported | wc -l` stops growing (~400), then kill it.
- **`pkill -f` patterns match your own shell.** A pattern like `pkill -f "Godot_v4"` also matches the bash command line that contains it and kills the very shell running it. Use a bracket trick: `pkill -9 -f "[G]odot_v4.1.1"`.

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

## Working rules

- **Watch a regression test fail before you trust it.** Every bug fix gets a check that would have caught the bug: run it against the *unfixed* code, see it FAIL, then apply the fix and see it PASS. A test only ever seen passing is not known to test anything — the fixture, not the assertion, is what usually makes it useless (e.g. a scenario where the buggy branch is never reached).
- **Run and observe anything a player can see.** Compiling proves the code loads and tests prove the logic; neither proves the text fits in the box. A change to UI, HUD, menus, VFX or anything on screen is launched windowed and captured before it's called done: `RunCapture` (`--only=<area>`, Xvfb recipe above) or a dedicated capture, then `Read` the PNG and compare with what was asked. Clipped text, overlapping panels, missing elements and wrong colours are defects. Keep captures meant for a PR or devlog in `docs/devlog/screenshots/`.
- Never skip, disable or loosen a check to get a green run; a known flake is recorded in the Toolchain notes above, not silenced.

## Scripts

- `scripts/run_all_tests.sh [filter]` — builds C#, runs every `scenes/tests/*.tscn` headless (25 suites), judges by the `RESULT:` line (never by exit codes or absence of FAIL), kills leftovers between runs. Per-suite timeout defaults to 180 s (`TEST_TIMEOUT_S`) for the multi-process co-op tests; after building it runs `dotnet build-server shutdown`, because idle `VBCSCompiler` processes (~1 GB each) starved the multi-process tests until guests ran at 1 fps.
- **`run_all_tests.sh` kills `Godot.*--headless` — including your own shell** if its command line contains `"$GODOT_BIN" --headless`. Run the one-time import and the test runner in separate shell calls, never chained in one command.
- `scripts/autoplay.sh --runs=3 [--skill=spark] [--report=30]` — the autoplay bot plays full runs headless at ~3× speed for balance work; lines are mirrored to `user://autoplay.log` (stdout is block-buffered). `--mode=reality --class=warrior|rogue|arcanist --tier=1 [--level=N|auto] [--gear=typical|none] [--layouts=id,id] --runs=6` plays Altered Realities back to back with an in-memory character (the real profile is untouched); `--gear=typical` (default) makes it the reference character of `MonsterScaling` (gems, supports, ascendancy, rare gear for the tier) and each reality logs a `ttk` line (time to kill per monster rarity) — the numbers the monster life table is calibrated against. In survival mode `--class=warrior|rogue|arcanist [--level=N] [--tree=off] [--ascend=1]` plays the Rift with an in-memory character (its tree and ascendancy apply, its skills start at level 1, the start pick is random) instead of a preset `--skill`. Survival RESULT lines carry `lv730=` (level at 7:30), `chests=` and `endless=` (minutes); `--endless=1` (or `=N` minutes, 1 = 30) keeps playing past the Colossus instead of cashing out, for the roadmap's "Measuring" table. Without `--level`, `--class` survival characters are level 1.
- `scripts/coop_local.sh [port]` — co-op on one PC: builds, opens a host window (lobby on port 7777; "Go to the hideout" takes the party into the host's shared hideout) and a client window joining 127.0.0.1 (`COOP_CLIENTS=3` for a party of four; joiners use `--profile-readonly`). Game flags: `-- --coop-host[=port]`, `--coop-join=ip:port`, `--coop-autostart=N` (enters the hideout once N players are in), `--profile-readonly`. Design: `docs/design/multiplayer.md`.
- `scenes/tests/CoopRiftLoopTest.tscn` is the same host and clients playing only the Survival Rift's 2026-11 loop across machines (tier/Fear cards, Skip, Banish, chests, shrines — `CoopSmokeTest.RiftLoop.cs`), its own suite because `CoopSmokeTest` already fills the runner's `--quit-after 6000` frames. `scenes/tests/CoopSmokeTest.tscn` spawns two more Godot processes as clients on localhost (needs a free UDP port in 7790–8190) and judges everything from the host; `scenes/tools/CoopBench.tscn` (`-- --clients=3 --run-time=350`) measures bandwidth and CPU for a party of four into `user://bench/coop_bench.txt` (`--mode=reality --tier=10` benches a co-op Altered Reality into `user://bench/coop_bench_reality.txt`). `scenes/tests/HideoutCoopTest.tscn` (host plus up to 4 guest processes with scratch saves — never `--profile-readonly`, which would hide guest-save bugs) and `scenes/tests/CoopRealityTest.tscn` (host plus one guest in a co-op reality) drive their guests through `NetSession.TestHooks` (shared driver `scripts/tests/CoopTestDriver.cs`) and mirror results to `user://test_results/`. Hideout presence is sent reliable on purpose: ENet's packet throttle dropped 30–70 % of unreliable presence on loopback while its loss counter read 0. Godot 4.1.1 sends RPCs on transfer channels above 0 unreliably whatever their mode: keep every RPC on channel 0.
- `scripts/flaky_stats.sh --runs=5 [filter]` (or `DIR …` of saved logs) — runs the suites N times into separate log dirs and tabulates pass/fail per suite (RESULT line) and per check; observations only, the `/test-flakiness` skill classifies them.
- Tests that can hang at shutdown mirror their lines to `user://test_results/<Name>.txt`; `run_all_tests.sh` reads that file too (see `EndgameSmokeTest`).
- `scenes/tools/RunCapture.tscn` — scripted windowed run that saves devlog/PR screenshots (menu, skill pick, mid-run, level-up, pause, both bosses and their mechanics, results). `-- --only=endgame` captures character select/create, hideout, Mirror, skills/tree/altar panels, all three realities and Nereth's mechanics with demo characters; `--only=crafting` the merchant, the inventory's Crafting tab and seal, the bench tabs, the tooltip with/without Alt, the instant orb tooltips (with orbs and on a disabled button) and Odran's Skill gems tab (skills, supports, after a purchase); `--only=town` the hideout town's quarters, an overview, Ysolde's shop and the three edit-mode tools; `--only=townmap` the town minimap during a station walk and the big map (M); `--only=update` the Rift HUD, power-ups, the Colossus cash-out offer, the endless phase with its reward panel, the portal's leave panel, the results (five cards), the co-op cash-out vote, Arehucaz, the Mirror jewels and liquids; `--only=caves` each cavern style in game (entrance, liquid, the boss arena entrance, overview), the hideout canal and the loading screen; `--only=layouts` (works headless) top-down sheets of four seeds per cavern style; `--only=settings` the settings panel's three tabs; `--only=coop` the co-op screen's states (host/join choice, inline errors, host lobby with free slots, a friend's lobby, wrong code, connecting, unreachable — host and friends run in one process); `--only=rework` Escaldón's panel (Fireball and Corruption trees), its station, the Witch at the altar, Fireball/Spark/curses in a reality and the Thaumaturge at creation; `--only=ui` the title (press any key, the menu with its brush underline) and the sketch's HUD in a reality (with the loot feed and the Tab map), the hideout and the Rift; `--only=menus` every menu reachable from the title screen, as a new player and with demo characters (incl. pause and results). `--only=rift` the Survival Rift's progression screens with a full-bag demo character: the start pick, a lesser and a great keystone row, a row after a per-card reroll, results sending the reward to Pending items, results of a run left at once (no item, and why), the hideout banner and the stash's Pending tab. `--only=bossarrow` the off-screen boss arrow (boss right, top-left, back on screen). `--only=riftloop` the Survival Rift's 2026-11 loop (entry panel with tier and Fear cards, a 4-card level-up with Skip/Banish, shrines and chests, the Charge shrine, a golden chest, an evolution, the Onslaught). `--only=quests` the quests: the tier-5 boss toast and the log inside a reality, the hideout's arrival toast, the world markers, directory, minimaps, big map and E prompt, the dialogues (Odran's, Arehucaz's, the altar's), the altar's quest strip (armed, ready), the turn-in and the claimed reward, the forge's strip, and the log (selected, ready, empty).
- `.github/workflows/release.yml` + `tools/launcher/` — releases and the Windows launcher (see `docs/design/distribution.md`). Every push to `main` publishes a version automatically; a `v*` tag publishes that exact version (cloud sessions can't push tags: the git proxy only allows the session branch). The launcher is a separate .NET Framework 4.8 project (`ArpgGame.csproj` excludes `tools/**`); build it with `dotnet build tools/launcher -c Release`.
- Launcher art: `cd tools/art && npx tsx launcher.ts` regenerates `tools/launcher/Assets/{background.png,icon.ico}` (embedded in the exe).
- `tools/skill-tree-editor/` — Escaldón's Workbench, a one-file HTML editor of the skill trees for the owner. Refresh its data: run `scenes/tools/DumpSkillTrees.tscn` headless, copy `user://skill_trees.json` (Linux: `~/.local/share/godot/app_userdata/ARPG Game/`) to `docs/design/skill-trees.json`, then `python3 tools/skill-tree-editor/build.py`, and **republish the claude.ai page** (Artifact tool, its URL is in `docs/design/skills.md`; read it first, the owner's saved edits live in it) — any skill number changed in the game must reach it, or the owner keeps seeing the old one. The owner's edits come back as an exported JSON, a pasted change list, or the saved claude.ai Artifact (read it with the Artifact tool).
- **The hidden playground** (`docs/design/playground.md`): Ctrl+Shift+P in the hideout, or `-- --playground`. A sandbox copy of the character with every skill at level 20, Escaldón and the Artificer, a spawner (F2) for hordes, bosses of any tier and an immortal training dummy, and a DPS meter (F3, by skill, damage over time included); the profile is not written while inside and is reloaded from disk on leaving. `scenes/tests/PlaygroundTest.tscn` covers it; `RunCapture -- --only=playground` captures it.
- `scenes/tests/RiftLoopTest.tscn` and `RiftShrineTest.tscn` — the Survival Rift's 2026-11 loop (`docs/design/survival-roadmap.md`): difficulty, Skip/Banish/gold rerolls, chests, evolutions, unlocks; shrines, tiers and Fear cards at launch, the Onslaught, endless milestones, challenges and the entry panel. The Rift's systems are behind `Features.Rift*` flags; the bot takes `--rift-tier=N --fear=swift,thick`.
- `scenes/tests/SkillKitTest.tscn` — the 2026-11-01 skill kit (R/T/Space slots, stacking bleed/ignite, Douse/Combust/Exsanguinate, the seven auras, Titan's knockback immunity, totems, Blink, Leap Slam).
- `tools/art/python/skill_icons.py` — the 16×16 icons of the 2026-11-01 skills (same frame as `tools/art/sprites/icons.ts`); re-run it, then re-import.
- `tools/art/` — the EasyPixel art pipeline (see `docs/design/art-pipeline.md`): `npm install && npm run setup && npm run build`; `npx tsx voxels.ts` exports the voxel models (`assets/voxels/`) used by the HD-2D view — re-run it (then re-import) whenever sprites or tilesets change.

## Game structure (PoE-style endgame + persistent characters)

- Main scene `scenes/menus/MainMenu.tscn` → press any key → Start → Solo or With friends (friends: a lobby leading into the host's shared hideout; from a solo hideout, Esc → Invite friends opens it online; any player proposes a Rift or reality with a 30 s popup — `docs/design/multiplayer.md`) → (character select/create; a new character first plays The Threshold, the introduction reality — `docs/design/tutorial.md`) → `scenes/Hideout.tscn` (a walled town — `docs/design/hideout.md`; H opens its edit mode) → Mirror (F) → `scenes/reality/Reality.tscn` (an Altered Reality: a cellular-automata cavern generated fresh on every entry, behind a loading screen — `CaveGenerator`; the older room-graph layouts are kept in `LayoutCatalog.RoomLayouts` and still build the tutorial — packs, boss behind a gate) → exit portal → hideout. The town has Odran the Trader (sell/buyback, shards) and Ysolde's Furnishings (floor tiles, decorations) in the plaza and the Artificer's forge (disenchant, forge) in the smithy, and Escaldón east of the plaza (Buy skills: every skill by character level; Your skills: levels for gold up to 20 and each skill's upgrade tree — `docs/design/skills.md` -> "Rework of 2026-10-30", "Escaldón sells the skills"); orbs are used from the inventory's Crafting tab (I) — `docs/design/crafting.md`. Orbs, dust and the town layout are account-wide (`Profile.Currency`, `Profile.Hideout`). The hideout portal is the Survival Rift (`scenes/run/Run.tscn`, the original survivor mode; the Colossus kill asks whether to take the reward or keep going — `docs/design/run.md`). `scenes/Main.tscn` is the original dummy sandbox ("Training Grounds", no longer on the menu). Controls since 2026-11-01: skills LMB/RMB/Q/E/R/T, Space = the dodge roll or the movement skill in the Space slot (Blink, Leap Slam — `docs/design/skills.md` -> "Auras, totems and stacks"), flasks 1/2, interact F, pick up G, map Tab; the HUD is the owner's sketch (mirror vitals, square minimap + clock + quests top right, loot feed left) — `docs/design/menus.md` -> "UI from the owner's sketch".
- Persistent character code lives in `scripts/Characters/` (classes, passive tree, gems/loadout, ascendancies, class resources; three base classes — Rogue, Warrior, Thaumaturge (id `arcanist`) — each evolving into two ascendancies, and skills tied to no class: `docs/design/classes.md` -> "The six evolutions"); realities in `scripts/World/` (layouts, flow field, tiers, controller). Design: `docs/design/endgame.md`, `classes.md`.
- Gameplay events other systems may listen to (quests) go through the static `GameEvents` bus (`scripts/Core/GameEvents.cs`); UI tooltips go through `UiTheme.InstantTooltip`, never the built-in `TooltipText`.
- Quests: `scripts/Quests/` (pure `QuestBook` rules, `QuestCatalog` with all the copy, `QuestService` facade) and `scripts/UI/Quest*.cs` (world marker, dialogue, toast, tracker, log on J). Six tutorial quests unlock by themselves and teach one station each; they listen to `GameEvents` (via the `Profile` autoload), pay through `Player.Wallet`, and save in `CharacterData.Quests` / `Profile.Quests` — `docs/design/quests.md`.
- Autoloads (`scenes/core/`): `GameSettings` (user://settings.cfg), `Profile` (characters + stash, user://profile.json), `Sfx` (procedural sounds/music), `HdView` (voxel HD-2D view), `NetSession` (co-op session and every RPC — `scripts/Net/`). Code must tolerate their absence: tests run scenes directly.
- **Graphics: 2D simulation, voxel presentation.** Gameplay is all 2D nodes; `scripts/View3D/` renders a voxel 3D world under the 2D canvas with an orthographic camera synced to the Camera2D (ground plane lines up pixel-for-pixel with 2D overlays). 2D sprites are hidden via `SelfModulate` alpha 0 — don't use `SelfModulate` for gameplay effects. Headless runs never create the 3D stage. Forward+ captures in the cloud: install `mesa-vulkan-drivers`, run with `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json` and `--rendering-driver vulkan` (Compatibility/opengl3 works but has no shadows/glow/DOF in 4.1).
- Design docs per system: endgame, classes, run, progression, quests, dodge, enemies, bosses, menus, art-pipeline, distribution, tutorial, crafting, hideout, multiplayer, playground (plus the earlier movement, skills, stats, items, affixes).

## Repo layout (create as needed, keep consistent)

```
project.godot
scenes/            # .tscn, organized by feature/area
scripts/           # .gd / .cs, mirrors scenes/ structure where sensible
assets/            # art, audio, fonts (sprites/tiles exported by EasyPixel)
assets/art_src/    # editable EasyPixel .epx.json sources of every sprite
tools/art/         # EasyPixel-core art pipeline (Node/TypeScript)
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

## Running the game headless

Use [scripts/run_headless.sh](scripts/run_headless.sh) so agents can launch/test the game without a GUI session:

```bash
./scripts/run_headless.sh [extra godot args...]
```

It auto-detects the Mono/.NET Godot binary (checks `$GODOT_BIN`, `godot4`/`godot` on PATH, then `~/Applications/Godot_mono.app`), sets `DOTNET_ROOT`/`PATH` to the correct `~/.dotnet` SDK (see Toolchain above), and runs `--headless --path .` against the project. Use `--quit-after <N>` style args or a dedicated headless test scene/autoload for automated checks. Remember: exit code 1 on quit is normal here, not a failure.

## Where knowledge lives

| Topic | File |
|---|---|
| Who the game is for, pillars, goals, priorities | `docs/knowledge/product.md` |
| How design, balance and economy work is done | `docs/knowledge/design-method.md` |
| Each system's design (one doc per system) | `docs/design/` (see "Design docs per system" above) |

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
(C# and scenes), `.claude/rules/multiplayer.md` (`scripts/Net/`, the co-op tests) and
`.claude/rules/ui.md` (UI, menus, HUD, accessibility). The method for design, balance and economy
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
