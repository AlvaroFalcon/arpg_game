# Distribution: releases and the launcher **[IMPLEMENTED 2026-10-12]**

## What it is

- **Releases are built by CI.** `.github/workflows/release.yml` runs on every
  push to `main` (version `v0.1.<run number>`), on a pushed `v*` tag (that exact
  version) or by hand from the Actions tab. It downloads Godot
  4.1.1 mono and its export templates (cached), imports the project, exports the
  `Windows Desktop` preset, zips it and publishes a GitHub release with three
  assets: `ArpgGame-windows.zip`, `version.txt` and `ArpgGameLauncher.exe`.
- **The launcher** (`tools/launcher/`, a .NET Framework 4.8 WinForms app, so
  nothing to install on Windows 10/11) asks the GitHub API for recent releases
  and takes the newest that already has the zip attached (a release exists about
  a minute before its files finish uploading, and `releases/latest/download`
  404s in that window — the first owner test hit exactly that). If the API is
  unreachable or rate-limited (60 requests/hour per IP) it falls back to
  `releases/latest/download/version.txt`. If the version differs from the installed
  `game/version.txt` it downloads the zip with a progress bar, extracts it to
  `game.new` and swaps folders (the old build survives a failed download), then
  Play starts `ArpgGame.exe`. Offline, it plays what is installed. The game lives
  in `<install folder>\game` (see "Install folder"); saves stay in Godot's user
  folder (`%APPDATA%\Godot\app_userdata\ARPG Game`), untouched by updates and by
  where the game is installed.
- **Look** (launcher 3.0, 2026-12-30): a borderless, custom-drawn 960×540 window
  (`LauncherView`, pure System.Drawing so it renders off-screen for previews;
  `LauncherForm` handles DPI, dragging and the Win11 rounded corners).
  - **The cover** is the Mirror breaking: the Thaumaturge, the Warrior and the Rogue
    from behind, before a giant mirror that cracks while the Ember Colossus steps
    out of it. The Rogue stands on the other side, which balances the picture. The owner chose it out of three ideas (the group fighting the
    Colossus head-on; this one; the Colossus alone, looming): it says what this
    game is about, and no other game could use it. It is painted by the portraits'
    image model (`paint.py launcher`; the picture is `pictures/launcher.png`) and
    `launcher.py` takes the Thaumaturge's staffs away (`mend`: the model painted two and
    would not remove them, and the owner preferred none) and cuts it into 480×270 pixels of the game's palette, shown at twice
    their size.
  - **The controls** are the game's pixel ink ([menus](menus.md) -> "Look"): an ink
    foot torn along the top, a green stroke for the progress, a red one for the
    main button (Play, Install, Retry; grey while it can't be pressed). `Ink.cs`
    is the same brush as the game's `scripts/UI/Ink.cs`: change both together.
  - **The letters** are the game's too, baked by `launcher.py` into a sheet
    (`Assets/letters.png` and `letters.txt`) and drawn at whole multiples of their
    pixels at any DPI, because Windows blurs a font this small. A folder name in
    letters the game lacks (Cyrillic, Chinese) falls back to Segoe UI.
  - **What moves**: slivers of glass drift out of the mirror, its edges glint and
    sparks rise from the lava. `Mirror`, `Glass`, `People` and `Glints` in `LauncherView`
    are points of the cover: change them with the picture.
  - Before: a glass bar with gold and a glowing button over a fight of the game's
    sculpted models (2.0). A first draft had a literal "VS" over a rift of light,
    which the owner found too on the nose.
  - To look at it without Windows: "Launcher preview" in
    [toolchain](../knowledge/toolchain.md).
- **Icon** (2026-12-30, the owner's choice): the broken Mirror with the Colossus in it, the same for the launcher and
  the game. Before, the launcher had the Thaumaturge's portrait, a smudge in the taskbar, and the game had Godot's logo.
  `tools/art/sculpt/icon.py` writes it to `assets/ui/icon.png`, `assets/ui/icon.ico` and the launcher's `Assets/icon.ico`.
  Every size is made for itself: 128, 64 and 48 are the painted picture cut straight to that size, 256 is the one of 128
  doubled, and 32, 24 and 16 are drawn with only the Colossus's head, because the whole figure is not readable there.
  - The window takes it from `config/icon` and, on Windows, `config/windows_native_icon` (the `.ico` is in the preset's
    `include_filter`; without that it does not reach the game's package). macOS takes the PNG.
  - The `.exe` file has its own. Godot sets it with rcedit, a Windows program that on Linux needs Wine; without it the
    export goes on and the old icon stays. `scripts/set_exe_icon.py`, a step of `release.yml`, writes
    ours over the icons of Godot's program instead, byte for byte in the same place. It stops the release if one does not fit.
- An optional first argument (a folder URL serving `version.txt` and the zip)
  skips the API; it is how the updater was tested against a local server.

## Why

The owner wanted friends to install once and always play the latest build, with
no billing risk and no extra services. Alternatives considered:

- **Google Drive** — the connector can't upload a 90 MB build or replace a file
  in place, can't create public links, and Drive throttles/blocks automated
  downloads of large files. Rejected.
- **Cloudflare R2** — robust and effectively free, but no hard spending cap; the
  owner was not comfortable with that. **Dropbox** — workable but fragile.
- **itch.io + butler** — great (delta patches, the itch app is the launcher) but
  needs everyone to use the itch app. Kept as a later option.
- **A separate public builds repo** — the owner preferred to make the game repo
  itself public instead.

## Install folder

The launcher used to install silently into `%LOCALAPPDATA%\ArpgGame`. Now, when
the game isn't installed anywhere it knows of, it asks first
(`InstallLocation.cs`, `LauncherPhase.ChooseFolder`):

- **First run:** the bottom bar shows "Install to: <folder>" with the free space on
  that drive, a **Change** button (folder picker) and **Install**. Nothing is
  downloaded until Install is pressed.
- **The choice is remembered** in `%LOCALAPPDATA%\ArpgGame\launcher.cfg`
  (`install_root=<path>`): that small file never moves, so the launcher finds the
  game wherever it went. Older installs in the old default folder are adopted
  without asking.
- **Picking a folder:** a folder that already holds the game (its root, its
  `game` folder, or an `ArpgGame` folder inside it) is adopted as is — useful after
  moving the game or reinstalling Windows. Any other non-empty folder gets an
  `ArpgGame` subfolder, so choosing `D:\Games` doesn't scatter files into it.
- **Write check:** before downloading, the launcher writes and deletes a probe
  file; a folder it can't write to (e.g. Program Files without admin) shows the
  reason in red and stays on the choose step instead of failing mid-download.
- If the very first download fails, Change stays available so a different folder
  can be tried. Saves never move: they live in Godot's user folder.

Rejected: a full installer (MSI/Inno Setup) — overkill for a zip the launcher
already swaps in place, and it would need admin rights; a plain "always ask"
dialog — returning players shouldn't see it.

## The rename

Before going public the project stopped using the "Path to Exile" name: the
assembly, namespaces, solution, export presets and window title are now
`ArpgGame` / "ARPG Game" (a placeholder until the game has a real name). Godot
keys `user://` on the project name, so `Core/LegacySave.cs` copies
`profile.json`/`settings.cfg` from the old folder once if the new one has no
profile.

## Open questions

- The launcher doesn't update itself yet (it is tiny and rarely changes; a new
  one can be downloaded from the release page).
- Unsigned binaries: SmartScreen warns on first run ("More info" → "Run anyway").
- macOS builds aren't published yet; the launcher is Windows-only.
- Moving an existing install from the launcher (copying the files) isn't offered:
  move the folder by hand and point Change at it.
