#!/usr/bin/env python3
"""The launcher's cover, letters and icon (docs/design/distribution.md -> "Look").

  python3 tools/art/sculpt/launcher.py          # writes tools/launcher/Assets/
  python3 tools/art/sculpt/launcher.py --to DIR # somewhere else, to look at it first

The cover is a picture painted by `paint.py launcher` and cut here into 480x270 pixels of the game's palette, which the
launcher shows at twice their size. The letters are the game's own (assets/fonts/ui), as a sheet the launcher draws from.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from picture import _lonely, lab, main_colour  # noqa: E402
from sculpt import OUTLINE, RAMPS  # noqa: E402

PICTURE = HERE / "pictures" / "launcher.png"
FONTS = HERE.parents[2] / "assets/fonts/ui"
W, H, CELL = 480, 270, 2
# The greens belong to slimes and leaves; without them the dark stone doesn't turn mossy. The Rogue's hood keeps `leaf`.
BARRED = {"slime", "poison", "teal", "drowned"}
# name, file, the size at which one of its pixels is one of the picture's
FACES = [("text", "InkText10", 18), ("text", "InkText15", 27), ("title", "InkTitle", 24)]
CHARS = [chr(c) for c in range(0x20, 0x7F)] + [chr(c) for c in range(0xA1, 0x100) if c != 0xAD] + list("–‘’“”…")


def cover() -> Image.Image:
    art = lab(np.asarray(Image.open(PICTURE).convert("RGB").crop((0, 0, W * CELL, H * CELL))))
    cells = art.reshape(H, CELL, W, CELL, 3).swapaxes(1, 2).reshape(H * W, CELL * CELL, 3)
    colours = np.array([OUTLINE] + [c for r in RAMPS if r not in BARRED for c in RAMPS[r]], np.uint8)
    main = np.array([main_colour(c) for c in cells])
    # The model paints dark cloth nearly black. Lifted a little where there is colour, and matched by hue more than by
    # light, a dark blue coat finds a blue instead of a violet.
    hue = np.clip((np.hypot(main[:, 1], main[:, 2]) - .015) / .04, 0, 1)
    main[:, 0] += .08 * np.exp(-(main[:, 0] / .32) ** 2) * hue
    space = np.array([1.0, 2.6, 2.6])
    known, main = lab(colours) * space, main * space
    pick = np.concatenate([((main[i:i + 4096, None] - known[None]) ** 2).sum(-1).argmin(1) for i in range(0, len(main), 4096)]).reshape(H, W)
    lone = _lonely(pick, known)
    pick[lone >= 0] = lone[lone >= 0]
    return Image.fromarray(colours[pick])


def letters(to: Path) -> None:
    """letters.png: white letters on nothing, a row per face. letters.txt: `face name size y height`, then `code x advance`."""
    pad, rows, index = 2, [], []
    y = 0
    for kind, name, size in FACES:
        font = ImageFont.truetype(str(FONTS / f"{name}.ttf"), size)
        up, down = font.getmetrics()
        row = Image.new("L", (12000, up + down + 2 * pad), 0)
        pen = ImageDraw.Draw(row)
        pen.fontmode = "1"
        index.append(f"face {kind} {size} {y} {row.height}")
        x = 0
        for ch in CHARS:
            advance = round(font.getlength(ch))
            pen.text((x + pad, pad + up), ch, font=font, fill=255, anchor="ls")
            index.append(f"{ord(ch)} {x} {advance}")
            x += advance + 2 * pad
        rows.append(row.crop((0, 0, x, row.height)))
        y += row.height
    alpha = Image.new("L", (max(r.width for r in rows), y), 0)
    y = 0
    for r in rows:
        alpha.paste(r, (0, y))
        y += r.height
    sheet = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    sheet.putalpha(alpha)
    sheet.save(to / "letters.png", optimize=True)
    (to / "letters.txt").write_text("\n".join(index) + "\n")


def icon(to: Path) -> None:
    """The Arcanist's portrait on a dark plate: whole in the big sizes, only the face in the small one."""
    face = Image.open(HERE.parents[2] / "assets/portraits/player.png").convert("RGBA")

    def plate(side: int, left: int, top: int) -> Image.Image:
        a = np.zeros((side, side, 4), np.uint8)
        a[:] = (*RAMPS["violet"][0], 255)
        out = Image.fromarray(a)
        out.alpha_composite(face.crop((left, top, left + side - 6, top + side - 6)), (3, 3))
        a = np.array(out)
        for k, tone in ((0, 1), (1, 3), (2, 1)):
            edge = np.zeros((side, side), bool)
            edge[k:side - k, k:side - k] = True
            edge[k + 1:side - 1 - k, k + 1:side - 1 - k] = False
            a[edge] = (*RAMPS["gold"][tone], 255)
        return Image.fromarray(a)

    whole = plate(128, 3, 1)
    whole.resize((256, 256), 0).save(to, sizes=[(64, 64), (128, 128), (256, 256)], append_images=[plate(64, 31, 33), whole])


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--to", type=Path, default=HERE.parents[2] / "tools/launcher/Assets")
    to = ap.parse_args().to
    to.mkdir(parents=True, exist_ok=True)
    cover().save(to / "background.png", optimize=True)
    letters(to)
    icon(to / "icon.ico")


if __name__ == "__main__":
    main()
