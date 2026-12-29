#!/usr/bin/env python3
"""The Arcanist's sheet with her long hair (the Thaumaturge is a woman since 2026-12-28).

  python3 tools/art/sculpt/arcanist.py            # writes assets/sprites/player/player.png
  python3 tools/art/sculpt/arcanist.py --to DIR   # a look first

Her sheet is the one that is not sculpted: it set the style of all the rest, so it stays as it was drawn
(pictures/arcanist_sheet.png) and this adds the hair on top, following the head in every frame.
"""
from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
SHEET, OUT = HERE / "pictures/arcanist_sheet.png", HERE.parents[2] / "assets/sprites/player/player.png"
W, H, EACH = 32, 48, 8  # frames of a view: idle, walk 1, idle, walk 2, idle, attack 1 and 2, hurt
INK = {"K": "130b0d", "0": "1e1111", "1": "2b1712", "2": "3a1f16", "3": "45281b", "4": "603725"}

# view: (first row, first column, the hair in the view's first frame). '.' leaves what was there.
HAIR = [
    (24, 8, ["K1432........2421K",
             "K1432........2421K",
             "K143K........K321K",
             "K143K........K321K",
             ".K43K........K32K.",
             ".K32K........K21K.",
             "..KK..........KK.."]),
    (22, 8, ["K1233",
             "K1343",
             "K1343",
             "K1343K",
             "K1343K",
             "K1343K",
             "K1343K",
             "K1343K",
             "K1342K",
             "K134K",
             ".K23K",
             ".K2K",
             "..K"]),
    (25, 10, ["K23443222321K",
             "K13443224321K",
             "K13443224321K",
             "K13443224321K",
             "K13443224321K",
             ".K134322421K.",
             ".K134322421K.",
             ".K134212321K.",
             "..K232K231K..",
             "...K2K.K2K...",
             "....K...K...."]),
]


def head(frame: np.ndarray, first: np.ndarray) -> tuple[int, int]:
    """How far the hat is from where it is in the view's first frame."""
    def miss(dx: int, dy: int) -> float:
        a, b = first[4:19, 4:28], frame[4 + dy:19 + dy, 4 + dx:28 + dx]
        return float(np.abs(a[..., :3].astype(int) - b[..., :3]).sum() + 300 * (a[..., 3] != b[..., 3]).sum())
    return min(((dx, dy) for dx in range(-4, 5) for dy in range(-4, 7)), key=lambda d: (miss(*d), abs(d[0]) + abs(d[1])))


def drawn() -> np.ndarray:
    """The sheet the game should have; build.py --check compares it with the one there."""
    sheet = np.array(Image.open(SHEET).convert("RGBA"))
    out = sheet.copy()
    for i in range(sheet.shape[1] // W):
        top, left, rows = HAIR[i // EACH]
        first = sheet[:, i // EACH * EACH * W:][:, :W]
        dx, dy = head(sheet[:, i * W:][:, :W], first)
        sway = {1: -1, 3: 1}.get(i % EACH, 0)  # the ends swing with the step
        for r, row in enumerate(rows):
            for c, ink in enumerate(row):
                x, y = left + c + dx + (sway if r >= len(rows) - 4 else 0), top + r + dy
                if ink in INK and 0 <= x < W and 0 <= y < H:
                    out[y, i * W + x] = (*bytes.fromhex(INK[ink]), 255)
    return out


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--to", type=Path, metavar="DIR")
    to = ap.parse_args().to
    Image.fromarray(drawn()).save(to / "player.png" if to else OUT, optimize=True)
