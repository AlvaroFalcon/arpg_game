#!/usr/bin/env python3
"""The Arcanist's sheet with her long hair (the Thaumaturge is a woman since 2026-12-28) and her staff.

  python3 tools/art/sculpt/arcanist.py            # writes assets/sprites/player/player.png
  python3 tools/art/sculpt/arcanist.py --to DIR   # a look first

Her sheet is the one that is not sculpted: it set the style of all the rest, so it stays as it was drawn
(pictures/arcanist_sheet.png) and this adds the hair on top, following the head in every frame.

The sheet had a staff only in four frames of the attack, with a glow that ran into the side of the frame and was cut there in a
straight line. That one is taken out (CAST) and she carries another in every frame, with no light (STAFF), as the Witch and the
Elementalist do (owner decision 2026-12-31).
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
HAND = [".KKK.", "KpbbK", "KbbrK", ".KKK."]
RAISED = [".KqadK.......",
          "..KaddK......",
          "..Kf00K......",
          "...Kf00K.....",
          "...K3f00K....",
          "....K3f00KK..",
          ".....K3f000K.",
          "......K3f000.",
          ".......KK3f3.",
          ".........KK.."]
# The frames that held the old staff: (boxes to empty, boxes taken from the view's first frame, first row and column of the
# arm, the arm). A box is top, bottom, left, right; what is taken follows the head.
CAST = {
    5: ([(9, 32, 0, 10)], [(4, 27, 0, 32)], (23, 1), RAISED),
    13: ([(9, 33, 0, 9)], [(5, 26, 0, 32)], None, []),
    14: ([(18, 25, 24, 32), (25, 27, 23, 32), (27, 38, 20, 32)], [], (26, 19),
         [".KKKK....", "KqaKKppK.", "0qadbpppK", "0qadbppK.", "3dadrbbK.", "KKKKKKK..", "KK......."]),
    21: ([(10, 34, 23, 32)], [(13, 24, 21, 32)], (23, 19), [row[::-1] for row in RAISED]),
}
# Her staff, like the ones her ascendancies carry: wood, a gold claw and a red gem to go with the one on her hat. No light.
WOOD = {"K": "130b0d", "w": "603725", "v": "45281b", "q": "c49459", "a": "bb894e", "d": "8d683e",
        "t": "e08e74", "T": "bc4a3c", "R": "8e2422"}
GEM = ["..K..", ".KtK.", "KtTRK", "KTTRK", "qKRKq", "KqadK", ".KdK."]
# view: (the gem's middle column and its top row, the staff's foot, the hand's middle column and top row), as the view's first
# frame has them; in the back view the staff is on her far side, so the hat and the coat cover it. STRIKE: the frames that move it.
STAFF = [((7, 5), (7, 43), (8, 33)), ((24, 6), (24, 43), (23, 30)), ((25, 5), (25, 42), (24, 33))]
STRIKE = {
    5: ((3, 1), (3, 37), (3, 20)), 6: ((6, 6), (7, 44), (8, 35)),
    13: ((25, 2), (24, 38), (24, 27)), 14: ((29, 15), (18, 39), (25, 28)),
    21: ((28, 1), (28, 37), (28, 20)),
}
# The hand that now holds the staff used to swing free in these frames (top, bottom, left, right): it goes back into the coat.
FREE = {3: (31, 41, 9, 15), 6: (31, 41, 9, 15), 7: (28, 36, 10, 17), 15: (28, 41, 12, 17),
        16: (31, 37, 20, 24), 18: (31, 37, 20, 24), 19: (31, 39, 19, 24), 20: (31, 37, 20, 24)}
SLEEVE = ["KKKK", "00fa", "03fd", "KKKK"]  # from the coat to the hand, in the side view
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
    for i, (empty, taken, at, limb) in CAST.items():
        frame, first = out[:, i * W:][:, :W], sheet[:, i // EACH * EACH * W:][:, :W]
        dx, dy = head(sheet[:, i * W:][:, :W], first)
        for top, bottom, left, right in empty:
            frame[top:bottom, left:right] = 0
        for top, bottom, left, right in taken:
            frame[top:bottom, left:right] = np.roll(first, (dy, dx), (0, 1))[top:bottom, left:right]
        lit = (frame[26:42, 8:13, :3] == tuple(bytes.fromhex(GLOW))).all(-1)
        frame[26:42, 8:13][lit] = (*bytes.fromhex(SKIN["K"]), 255)
        for r, row in enumerate(limb):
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
    arm(out, sheet)
    return out


def arm(out: np.ndarray, sheet: np.ndarray) -> None:
    """Puts the staff in her hand, in every frame."""
    for i in range(sheet.shape[1] // W):
        frame, first = out[:, i * W:][:, :W], sheet[:, i // EACH * EACH * W:][:, :W]
        dx, dy = (0, 0) if i in STRIKE else head(sheet[:, i * W:][:, :W], first)
        (gx, gy), (fx, fy), (hx, hy) = STRIKE.get(i, STAFF[i // EACH])
        gx, gy, fx, hx, hy = gx + dx, gy + dy, fx + dx, hx + dx, hy + dy
        if i in FREE:
            top, bottom, left, right = FREE[i]
            bare = np.isin([int.from_bytes(bytes(p), "big") for p in frame[top:bottom, left:right, :3].reshape(-1, 3)],
                           [int(c, 16) for c in ("f3d5c9", "eac0b1", "d7a781", "d4aea1", "ae877a")]).reshape(bottom - top, right - left)
            frame[top:bottom, left:right][bare] = (*bytes.fromhex(SKIN["0"]), 255)
        free = frame[..., 3] == 0 if i // EACH == 2 and i not in STRIKE else np.ones((H, W), bool)

        def put(x: int, y: int, ink: str, inks: dict[str, str]) -> None:
            if ink in inks and 0 <= x < W and 0 <= y < H and free[y, x]:
                frame[y, x] = (*bytes.fromhex(inks[ink]), 255)

        top = gy + len(GEM)
        pole = [(round(gx + (fx - gx) * (y - top + 1) / (fy - top + 1)), y) for y in range(top, fy + 1)]
        for x, y in pole:
            put(x - 1, y, "K", WOOD), put(x + 1, y, "K", WOOD)
        for x, y in pole:
            put(x, y, "K" if y == fy else "wwvww"[y % 5], WOOD)
        for r, row in enumerate(GEM):
            for c, ink in enumerate(row):
                put(gx - 2 + c, gy + r, ink, WOOD)
        free[:] = True
        if i // EACH == 1 and i != 14:
            for r, row in enumerate(SLEEVE):
                for c, ink in enumerate(row):
                    put(hx - 5 + c, hy - 1 + r, ink, SKIN)
        for r, row in enumerate(HAND):
            for c, ink in enumerate(row):
                put(hx - 2 + c, hy - 1 + r, ink, SKIN)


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
