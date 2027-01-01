#!/usr/bin/env bash
# Draws the Windows launcher in every state into PNG files, on Linux or macOS (docs/knowledge/toolchain.md ->
# "Launcher preview"). Needs mono: apt-get install -y mono-runtime mono-mcs libmono-system-drawing4.0-cil libgdiplus
#   scripts/launcher_preview.sh OUT_DIR [ASSETS_DIR]
set -euo pipefail
cd "$(dirname "$0")/../tools/launcher"
out="${1:?where to put the pictures}"
mkdir -p "$out"
exe="$(mktemp -d)/preview.exe"
mcs -nologo -langversion:latest -r:System.Drawing.dll -out:"$exe" preview/Preview.cs LauncherView.cs Ink.cs Letters.cs
mono "$exe" "${2:-Assets}" "$out"
ls "$out"
