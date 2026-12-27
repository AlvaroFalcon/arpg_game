"""A painted picture (an image model's, a scan, a drawing) turned into the game's pixels.

The picture is cut into art pixels, the plain backdrop goes transparent, and every pixel takes the nearest
colour of the ramps it is allowed: the same ones as the character's sprite, so skin can't turn to bone.
"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image

from sculpt import OUTLINE, RAMPS

PART = 4  # samples per side of an art pixel


def lab(rgb) -> np.ndarray:
    """OKLab: distances in it are about what the eye sees."""
    c = np.asarray(rgb, float) / 255
    c = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
    lms = np.cbrt(c @ np.array([[.4122214708, .2119034982, .0883024619], [.5363325363, .6806995451, .2817188376], [.0514459929, .1073969566, .6299787005]]))
    return lms @ np.array([[.2104542553, 1.9779984951, .0259040371], [.7936177850, -2.4285922050, .7827717662], [-.0040720468, .4505937099, -.8086757660]])


def backdrop(art: np.ndarray, reach: float, sky: float = 1.0, holes: tuple[tuple[int, int], ...] = (), glow: float = 0) -> np.ndarray:
    """The plain colour behind the figure: whatever is like the upper corners and joined to the edges, whose sides
    count down to `sky` (below it, dark armour that leaves the picture would be taken for it). `holes` are points of it the
    figure closes in, like the inside of a halo. `glow` is for a backdrop with light on it: from the top edge, whatever
    changes less than that from one pixel to the next, up to the figure's dark outline."""
    h, w = art.shape[:2]
    corner = np.median(np.concatenate([art[:h // 12, :w // 12].reshape(-1, 3), art[:h // 12, -w // 12:].reshape(-1, 3)]), 0)
    like = np.sqrt(((art - corner) ** 2).sum(-1)) < reach if not glow else art[..., 0] > .12
    down = np.ones((h - 1, w), bool) if not glow else np.sqrt(((art[1:] - art[:-1]) ** 2).sum(-1)) < glow
    across = np.ones((h, w - 1), bool) if not glow else np.sqrt(((art[:, 1:] - art[:, :-1]) ** 2).sum(-1)) < glow
    out = np.zeros((h, w), bool)
    out[0] = like[0]
    if not glow:
        low = int(h * sky)
        out[:low, 0], out[:low, -1] = like[:low, 0], like[:low, -1]
    for x, y in holes:
        out[y, x] = like[y, x]
    while True:
        grown = out.copy()
        grown[1:] |= out[:-1] & down
        grown[:-1] |= out[1:] & down
        grown[:, 1:] |= out[:, :-1] & across
        grown[:, :-1] |= out[:, 1:] & across
        grown &= like
        if (grown == out).all():
            return out
        out = grown


def main_colour(cell: np.ndarray) -> np.ndarray:
    """The colour of most of a cell, not its average: averages make mud of every edge."""
    spread = cell - cell.mean(0)
    if (spread ** 2).sum(1).max() < .0016:
        return cell.mean(0)
    axis = np.linalg.svd(spread, full_matrices=False)[2][0]
    side = spread @ axis > 0
    return cell[side if side.sum() * 2 > len(cell) else ~side].mean(0)


def pixels(path: Path, size: int, ramps: list[str], only: dict[str, tuple[int, ...]] | None = None,
           face: tuple[tuple[int, int, int, int], tuple[str, ...]] | None = None, light: float = 1.0,
           crop: tuple[float, float, float] = (0, 0, 1), reach: float = .055, sky: float = 1.0,
           holes: tuple[tuple[int, int], ...] = (), glow: float = 0,
           lit: tuple[str, ...] = (), hue: float = 1.7) -> np.ndarray:
    """RGBA of `size` art pixels a side.

    `only` keeps a ramp inside a box of art pixels (left, top, right, bottom): the glow of an orb out of the hair.
    `face` is a box and the only ramps allowed in it: no gold or wood in a cheek.
    `light` above 1 lifts a dark picture. `crop` is the square used: left, top and side, as parts of the picture's side.
    `reach` is how far from the backdrop's colour still counts as backdrop; `sky`, `holes` and `glow`: see `backdrop`.
    `lit` are the ramps that take no dark rim: a halo is only a line or two wide."""
    im = Image.open(path).convert("RGB")
    left, top, side = (v * im.width for v in crop)
    fine = size * PART
    im = im.resize((fine, fine), Image.LANCZOS if side > fine else Image.NEAREST, (left, top, left + side, top + side))
    art = lab(np.asarray(im))
    empty = backdrop(art, reach, sky, tuple((x * PART, y * PART) for x, y in holes), glow)
    cut = lambda a: a.reshape(size, PART, size, PART, -1).swapaxes(1, 2).reshape(size, size, PART * PART, -1)
    cells, gone = cut(art), cut(empty)[..., 0]
    owner = [(None, OUTLINE), *((r, c) for r in ramps for c in RAMPS[r])]
    colours = np.array([c for _, c in owner], np.uint8)
    space = np.array([1.0, hue, hue])
    known = lab(colours) * space
    out = np.zeros((size, size, 4), np.uint8)
    pick = np.full((size, size), -1)
    yy, xx = np.mgrid[:size, :size]
    barred = np.zeros((size, size, len(owner)), bool)
    inside = lambda x0, y0, x1, y1: (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
    for ramp, area in (only or {}).items():
        barred[..., [r == ramp for r, _ in owner]] = ~inside(*area)[..., None]
    if face:
        barred[inside(*face[0])] |= np.array([r is not None and r not in face[1] for r, _ in owner])
    for y in range(size):
        for x in range(size):
            if gone[y, x].sum() * 2 <= PART * PART:
                c = main_colour(cells[y, x][~gone[y, x]]) * space
                c[0] = min(c[0] ** (1 / light), 1)
                pick[y, x] = (((known - c) ** 2).sum(1) + barred[y, x] * 9).argmin()
    lone = _lonely(pick, known)
    pick[lone >= 0] = lone[lone >= 0]
    solid = pick >= 0
    rim = np.zeros_like(solid)
    rim[1:] |= ~solid[:-1]
    rim[:, 1:] |= ~solid[:, :-1]
    rim[:, :-1] |= ~solid[:, 1:]
    pick[solid & rim & ~np.array([r in lit for r, _ in owner])[pick]] = 0
    out[solid] = np.concatenate([colours, np.full((len(colours), 1), 255, np.uint8)], 1)[pick[solid]]
    return out


def _lonely(pick: np.ndarray, known: np.ndarray) -> np.ndarray:
    """For a pixel unlike all its neighbours, but not by much, the colour around it (noise); -1 elsewhere: glints stay."""
    out = np.full_like(pick, -1)
    h, w = pick.shape
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            me = pick[y, x]
            around = [pick[y - 1, x], pick[y + 1, x], pick[y, x - 1], pick[y, x + 1]]
            if me >= 0 and me not in around and min(around) >= 0:
                near = min(around, key=lambda c: ((known[c] - known[me]) ** 2).sum())
                if ((known[near] - known[me]) ** 2).sum() < .012 and around.count(near) > 1:
                    out[y, x] = near
    return out
