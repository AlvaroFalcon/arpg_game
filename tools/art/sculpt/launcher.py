#!/usr/bin/env python3
"""The launcher's cover and letters (docs/design/distribution.md -> "Look").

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

PICTURE, HALL = HERE / "pictures" / "launcher.png", HERE / "pictures" / "mirror.png"  # the second: nobody in it
FONTS = HERE.parents[2] / "assets/fonts/ui"
W, H, CELL = 480, 270, 2
# The greens belong to slimes and leaves; without them the dark stone doesn't turn mossy. The Rogue's hood keeps `leaf`.
BARRED = {"slime", "poison", "teal", "drowned"}
# name, file, the size at which one of its pixels is one of the picture's
FACES = [("text", "InkText10", 18), ("text", "InkText15", 27), ("title", "InkTitle", 24)]
CHARS = [chr(c) for c in range(0x20, 0x7F)] + [chr(c) for c in range(0xA1, 0x100) if c != 0xAD] + list("–‘’“”…")


def cut(art: np.ndarray, w: int, h: int) -> Image.Image:
    """A painted picture (rows of RGB) as w x h pixels of the game's palette."""
    rows, cols = (np.linspace(0, side, n + 1).round().astype(int) for side, n in ((art.shape[0], h), (art.shape[1], w)))
    colour = lab(art)
    main = np.array([main_colour(colour[t:b, l:r].reshape(-1, 3)) for t, b in zip(rows, rows[1:]) for l, r in zip(cols, cols[1:])])
    # The model paints dark cloth nearly black. Lifted a little where there is colour, and matched by hue more than by
    # light, a dark blue coat finds a blue instead of a violet.
    hue = np.clip((np.hypot(main[:, 1], main[:, 2]) - .015) / .04, 0, 1)
    main[:, 0] += .08 * np.exp(-(main[:, 0] / .32) ** 2) * hue
    space = np.array([1.0, 2.6, 2.6])
    colours = np.array([OUTLINE] + [c for r in RAMPS if r not in BARRED for c in RAMPS[r]], np.uint8)
    known, main = lab(colours) * space, main * space
    pick = np.concatenate([((main[i:i + 4096, None] - known[None]) ** 2).sum(-1).argmin(1) for i in range(0, len(main), 4096)]).reshape(h, w)
    lone = _lonely(pick, known)
    pick[lone >= 0] = lone[lone >= 0]
    return Image.fromarray(colours[pick])


def mend(art: np.ndarray) -> np.ndarray:
    """Takes the Thaumaturge's two staffs away (the owner's decision), which the model would not do however it was asked. Each
    patch is a shape and where its pixels come from: the same hall with nobody in it, or another place of this picture."""
    hall, before = np.array(Image.open(HALL).convert("RGB"), float), art.copy()
    wall = np.s_[350:420, 240:252]  # bare in both: the empty hall is a little bluer
    hall = np.clip(hall * (art[wall].mean((0, 1)) / hall[wall].mean((0, 1))), 0, 255).astype(np.uint8)

    def patch(source: np.ndarray, dx: int, dy: int, *points: tuple[float, float]) -> None:
        shape = Image.new("1", art.shape[1::-1])
        ImageDraw.Draw(shape).polygon(points, fill=1)
        y, x = np.nonzero(np.asarray(shape))
        art[y, x] = source[y + dy, x + dx]

    # The one in her raised hand, with its crystal and the light around it.
    patch(hall, 0, 0, (186, 70), (300, 70), (300, 190), (278, 230), (240, 262), (221, 262), (221, 240), (205, 215), (186, 190))
    # The rest of it, below her arm.
    patch(hall, 0, 0, (201, 338), (215, 341), (219, 360), (227, 390), (243, 450), (258, 505), (240, 505), (231, 450), (225, 425), (217, 391), (207, 358), (200, 348))
    # The other one: the piece below her hand, and the one that crossed her coat.
    patch(hall, 0, 0, (112, 393), (119, 396), (125, 398), (128, 399), (127, 406), (104, 435), (66, 490), (50, 493), (50, 480), (86, 440), (93, 425))
    patch(before, 20, 40, (146, 339), (154, 341), (139, 376), (132, 375), (135, 367))
    return art


def cover() -> Image.Image:
    return cut(mend(np.array(Image.open(PICTURE).convert("RGB")))[:H * CELL], W, H)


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


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--to", type=Path, default=HERE.parents[2] / "tools/launcher/Assets")
    to = ap.parse_args().to
    to.mkdir(parents=True, exist_ok=True)
    cover().save(to / "background.png", optimize=True)
    letters(to)


if __name__ == "__main__":
    main()
