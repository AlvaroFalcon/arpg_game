#!/usr/bin/env python3
"""The Arcanist's sheet with her long hair (the Thaumaturge is a woman since 2026-12-28) and without the staff she cast with.

  python3 tools/art/sculpt/arcanist.py            # writes assets/sprites/player/player.png
  python3 tools/art/sculpt/arcanist.py --to DIR   # a look first

Her sheet is the one that is not sculpted: it set the style of all the rest, so it stays as it was drawn
(pictures/arcanist_sheet.png) and this adds the hair on top, following the head in every frame. Four frames of the attack held
a staff whose glow ran into the edge of the frame and was cut there in a straight line, and no other frame had a staff: since
2026-12-31 she casts with her hand (CAST).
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

SKIN = {"K": "130b0d", "p": "f3d5c9", "b": "eac0b1", "r": "d7a781", "a": "bb894e", "q": "c49459", "d": "8d683e",
        "0": "242f4b", "3": "1d243b", "f": "1f2842"}
RAISED = ["KpbK.........",
          "KppbK........",
          "KpppbK.......",
          ".KbbrK.......",
          ".KqadK.......",
          "..KaddK......",
          "..Kf00K......",
          "...Kf00K.....",
          "...K3f00K....",
          "....K3f00KK..",
          ".....K3f000K.",
          "......K3f000.",
          ".......KK3f3.",
          ".........KK.."]
# frame: (boxes to empty, boxes taken from the view's first frame, first row and column of the arm, the arm). A box is top,
# bottom, left, right; what is taken follows the head.
CAST = {
    5: ([(9, 32, 0, 10)], [(4, 27, 0, 32)], (19, 1), RAISED),
    13: ([(9, 33, 0, 9)], [(5, 26, 0, 32)], None, []),
    14: ([(18, 25, 24, 32), (25, 27, 23, 32), (27, 38, 20, 32)], [], (26, 19), [".KKKK....",
                                                                 "KqaKKppK.",
                                                                 "0qadbpppK",
                                                                 "0qadbppK.",
                                                                 "3dadrbbK.",
                                                                 "KKKKKKK..",
                                                                 "KK......."]),
    21: ([(10, 34, 23, 32)], [(13, 24, 21, 32)], (19, 19), [row[::-1] for row in RAISED]),
}
GLOW = "6e261c"  # the red of the staff's light, which also fell on the coat beside it


def head(frame: np.ndarray, first: np.ndarray) -> tuple[int, int]:
    """How far the hat is from where it is in the view's first frame."""
    def miss(dx: int, dy: int) -> float:
        a, b = first[4:19, 4:28], frame[4 + dy:19 + dy, 4 + dx:28 + dx]
        return float(np.abs(a[..., :3].astype(int) - b[..., :3]).sum() + 300 * (a[..., 3] != b[..., 3]).sum())
    return min(((dx, dy) for dx in range(-4, 5) for dy in range(-4, 7)), key=lambda d: (miss(*d), abs(d[0]) + abs(d[1])))


def unarmed(sheet: np.ndarray) -> np.ndarray:
    """The sheet without the staff and its light: what they covered comes from the same view standing still."""
    out = sheet.copy()
    for i, (empty, taken, at, arm) in CAST.items():
        frame, first = out[:, i * W:][:, :W], sheet[:, i // EACH * EACH * W:][:, :W]
        dx, dy = head(sheet[:, i * W:][:, :W], first)
        for top, bottom, left, right in empty:
            frame[top:bottom, left:right] = 0
        for top, bottom, left, right in taken:
            frame[top:bottom, left:right] = np.roll(first, (dy, dx), (0, 1))[top:bottom, left:right]
        lit = (frame[26:42, 8:13, :3] == tuple(bytes.fromhex(GLOW))).all(-1)
        frame[26:42, 8:13][lit] = (*bytes.fromhex(SKIN["K"]), 255)
        for r, row in enumerate(arm):
            for c, ink in enumerate(row):
                if ink in SKIN:
                    frame[at[0] + r, at[1] + c] = (*bytes.fromhex(SKIN[ink]), 255)
    return out


def drawn() -> np.ndarray:
    """The sheet the game should have; build.py --check compares it with the one there."""
    sheet = np.array(Image.open(SHEET).convert("RGBA"))
    out = unarmed(sheet)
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


def cut_off(sheet: np.ndarray) -> list[int]:
    """The frames whose drawing goes on past their left or right side: five pixels in a row there are no tip of a hat or a hand."""
    solid = sheet[..., 3] > 0
    runs = lambda column: max(map(len, "".join(".#"[int(v)] for v in column).split(".")))
    return [i for i in range(sheet.shape[1] // W) if max(runs(solid[:, i * W]), runs(solid[:, i * W + W - 1])) >= 5]


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--to", type=Path, metavar="DIR")
    to = ap.parse_args().to
    Image.fromarray(drawn()).save(to / "player.png" if to else OUT, optimize=True)
