"""The town's houses: the pieces of a half-timbered front and of its roof, which `scripts/View3D/TownHouse.cs`
puts on a building of any size (one bay or one roof tile to the metre)."""
import numpy as np

from asset import Asset
from figures.tiles import T, bricks, noise, over, paint
from sculpt import RAMPS

TALL = 80
Y, X = np.mgrid[:TALL, :T]
GROUND, RAIL = 68, 28  # where the stone foot begins, and the beam between the storeys


def beam(img, mask, seed, along):
    """Old timber: grain along it, lit on its upper left edge, dark on the lower right."""
    up = mask & ~(np.roll(mask, 1, 0) & np.roll(mask, 1, 1))
    low = mask & ~(np.roll(mask, -1, 0) & np.roll(mask, -1, 1))
    grain = noise(seed, np.floor(X / (5 if along == "x" else 1)), np.floor(Y / (5 if along == "y" else 1)))
    img[mask] = paint("wood", 1 + (grain > .72) - (grain < .1))[mask]
    over(img, up, "wood", 2)
    over(img, low & ~up, "wood", 0)


def plaster(v):
    """The bare bay: rubble foot, limewash gone warm, and its frame."""
    img = paint("marble", 3 + 0 * X)
    soft = np.sin(X * .33 + v * 2.1) * np.sin(Y * .21 + v) + .5 * np.sin((X + Y) * .17 + v * 3)
    over(img, soft > .8, "marble", 4)
    over(img, soft < -.85, "sand", 4)
    over(img, noise(v + 5, X, Y) > .985, "marble", 2)
    over(img, (Y > GROUND - 9) & (noise(v + 6, X // 2, Y // 2) > .5 + (GROUND - Y) * .06), "sand", 3)  # rain from the street
    foot = np.array([[RAMPS[r][t] for r, t in (bricks(x, TALL - 1 - y, "stone") for x in range(T))] for y in range(GROUND, TALL)], np.uint8)
    img[GROUND:] = foot
    for post in (X < 3, X >= T - 3):
        beam(img, post & (Y < GROUND), v + 1, "y")
    for top, deep in ((0, 5), (RAIL, 5), (GROUND - 4, 4)):
        beam(img, (Y >= top) & (Y < top + deep), v + top, "x")
    for x in (1, T - 2):  # pegs
        for y in (2, RAIL + 2):
            img[y, x] = RAMPS["iron"][3]
    return img


def brace(img, side, top, low, v=0):
    slope = (X - T / 2) * side + (Y - (top + low) / 2) * (T - 10) / (low - top)
    beam(img, (np.abs(slope) < 2.6) & (Y >= top) & (Y < low) & (X >= 3) & (X < T - 3), v + 9, "y")


def framed(img, light, x0, x1, y0, y1, bars):
    """A window with somebody at home: panes of warm glass between lead, in a timber frame with a stone sill."""
    beam(img, (X >= x0 - 2) & (X < x1 + 2) & (Y >= y0 - 2) & (Y < y1 + 2), 3, "y")
    pane = (X >= x0) & (X < x1) & (Y >= y0) & (Y < y1)
    glow = np.hypot((X - (x0 + x1) / 2) / 1.1, Y - (y0 * .35 + y1 * .65)) / (y1 - y0)
    for limit, tone in ((9, 0), (.62, 1), (.42, 2), (.2, 3)):
        over(img, pane & (glow < limit), "gleam", tone)
    lead = pane & (((X - x0) % bars == bars - 1) | ((Y - y0) % bars == bars - 1))
    over(img, lead, "wood", 0)
    shine = pane & ~lead
    light[shine] = np.concatenate([img[shine], np.full((shine.sum(), 1), 255, np.uint8)], 1)
    sill = (X >= x0 - 3) & (X < x1 + 3)
    over(img, sill & (Y == y1 + 2), "stone", 4)
    over(img, sill & (Y == y1 + 3), "stone", 2)
    over(img, sill & (Y == y1 + 4), "wood", 0)


def shutters(img, x0, x1, y0, y1, ramp):
    for a, b in ((x0 - 7, x0 - 2), (x1 + 2, x1 + 7)):
        leaf = (X >= a) & (X < b) & (Y >= y0 - 1) & (Y < y1 + 1)
        over(img, leaf, ramp, 2)
        over(img, leaf & ((Y - y0) % 3 == 0), ramp, 1)
        over(img, leaf & ((X == a) | (Y == y0 - 1)), ramp, 3)
        over(img, leaf & ((X == b - 1) | (Y == y1)), ramp, 0)


def flowers(img, x0, x1, y):
    """A box of geraniums under the window."""
    tub = (X >= x0) & (X < x1) & (Y >= y) & (Y < y + 5)
    beam(img, tub, 12, "x")
    for k in range(26):
        x, h = x0 + int(noise(31, k, 0) * (x1 - x0)), int(noise(32, k, 1) * 6)
        img[y - h, x] = RAMPS["leaf"][1 + k % 3]
        if x + 1 < x1:
            img[y - h + 1, x + 1] = RAMPS["leaf"][1 + (k + 1) % 2]
    for k in range(9):
        x, h = x0 + 1 + (k * 5 + int(noise(33, k, 0) * 3)) % (x1 - x0 - 2), 2 + int(noise(34, k, 1) * 5)
        ramp = "red" if k % 3 else "gold"
        img[y - h, x], img[y - h, x + 1], img[y - h + 1, x] = RAMPS[ramp][4], RAMPS[ramp][3], RAMPS[ramp][3]


def door(img, light):
    """An arched oak door on iron hinges, a step, and a lantern over it."""
    cx, top, half = 15.5, 26, 9
    r = np.hypot(X - cx, Y - (top + half))
    arch = (np.where(Y < top + half, r, np.abs(X - cx)) < half + 3.6) & (Y < TALL - 3)
    over(img, arch, "stone", 2)
    around = np.floor(np.arctan2(Y - (top + half), X - cx) * 4)
    course = np.where(Y < top + half, around, np.floor(Y / 6) + 40)
    over(img, arch & (noise(8, course, 1) > .55), "stone", 3)
    over(img, arch & (np.roll(course, 1, 0) != course), "stone", 1)
    leaf = (np.where(Y < top + half, r, np.abs(X - cx)) < half) & (Y < TALL - 3)
    over(img, leaf, "leather", 2)
    over(img, leaf & ((X - 7) % 4 == 0), "leather", 1)
    over(img, leaf & ((X - 7) % 4 == 1), "leather", 3)
    over(img, leaf & ~np.roll(leaf, 1, 0) | leaf & ~np.roll(leaf, 1, 1), "wood", 0)
    for y in (42, 64):
        over(img, leaf & (Y >= y) & (Y < y + 2) & (X < 19), "iron", 3)
        over(img, leaf & (Y == y + 2) & (X < 19), "iron", 1)
    over(img, (np.hypot(X - 21, Y - 55) < 1.7), "gold", 3)
    img[56, 21] = RAMPS["gold"][1]
    step = Y >= TALL - 3
    over(img, step & (X > 2) & (X < T - 3), "stone", 3)
    over(img, (Y == TALL - 3) & (X > 2) & (X < T - 3), "stone", 4)
    # The lantern hangs from the beam over the arch.
    case = (np.abs(X - cx) < 3) & (Y >= 13) & (Y < 21)
    over(img, (np.abs(X - cx) < 1) & (Y >= 5) & (Y < 11), "iron", 1)
    over(img, (np.abs(X - cx) < 4) & (Y >= 11) & (Y < 13) | (np.abs(X - cx) < 3) & (Y == 21), "iron", 2)
    over(img, case, "gleam", 2)
    over(img, case & (np.abs(X - cx) < 1.2) & (Y > 14), "gleam", 4)
    over(img, case & (np.abs(np.abs(X - cx) - 2.5) < .1), "iron", 1)
    shine = case & (np.abs(X - cx) < 2)
    light[shine] = np.concatenate([img[shine], np.full((shine.sum(), 1), 255, np.uint8)], 1)


def bays():
    """The five bays of a front (a bare one, a window, the door, a window with flowers, the other bare one) and what shines in them."""
    fronts, lights = [], []
    for k in range(5):
        img, light = plaster(k), np.zeros((TALL, T, 4), np.uint8)
        if k in (0, 4):
            brace(img, 1 if k == 0 else -1, RAIL + 5, GROUND - 4, k)
            brace(img, -1 if k == 0 else 1, 5, RAIL, k)
        elif k == 2:
            door(img, light)
        else:
            shutters(img, 10, 22, 38, 55, "azure" if k == 1 else "green")
            framed(img, light, 10, 22, 38, 55, 6)
            framed(img, light, 11, 21, 9, 21, 5)
            if k == 3:
                flowers(img, 7, 25, 60)
        fronts.append(np.concatenate([img, np.full((TALL, T, 1), 255, np.uint8)], 2))
        lights.append(light)
    return np.concatenate(fronts, 1), np.concatenate(lights, 1)


# ---------------------------------------------------------------- the roof (32x32 tiles)

RY, RX = np.mgrid[:T, :T]


def shingles(ramp, seed):
    """Courses of round-ended tiles, each one lying over the joint of the two below it."""
    img = paint(ramp, 0 * RX)
    for course, only in ((3, 8), (2, 12), (1, 12), (0, 12), (3, 12)):  # from the eaves up, and round to the next tile's
        for k in range(4):
            dx = (RX - k * 8 - 4 * (course % 2) + T // 2) % T - T // 2 + .5 - 4
            dy = (RY - course * 8) % T
            round_end = 7 + np.sqrt(np.clip(16 - dx * dx, 0, None))
            tile = (np.abs(dx) < 4) & (dy < round_end) & (dy < only) & ((RY < T // 2) | (course < 3) | (only == 8))
            n = noise(seed, course, k)
            tone = 2 - (n < .13)  # few of another tone: the roof repeats every metre
            over(img, tile, ramp, tone)
            over(img, tile & (dx < -2), ramp, tone + (n > .3))
            over(img, tile & (dx > 2), ramp, tone - 1)
            over(img, tile & (dy > round_end - 1.6), ramp, 0)
            over(img, tile & (dy > round_end - 3) & (dy <= round_end - 1.6) & (np.abs(dx) < 2.6), ramp, tone + 1)
    if ramp == "navy":
        over(img, noise(seed + 2, RX // 2, RY // 2) > .97, "leaf", 1)  # moss
    return img


def gable():
    """The boards of the gable."""
    img = paint("wood", 1 + 0 * RX)
    n = noise(17, RX // 8, 0 * RY)
    over(img, n > .6, "wood", 2)
    over(img, noise(18, RX, RY // 6) > .85, "wood", 0)
    over(img, RX % 8 == 0, "wood", 3)
    over(img, RX % 8 == 7, "wood", 0)
    return img


def trim():
    """The boards along the edges of the roof."""
    img = paint("wood", 1 + 0 * RX)
    over(img, noise(19, RX // 6, RY) > .8, "wood", 2)
    over(img, RY % 8 == 0, "wood", 3)
    over(img, RY % 8 == 7, "wood", 0)
    return img


def chimney():
    return np.array([[RAMPS[r][t] for r, t in (bricks(x, T - 1 - y, "clay") for x in range(T))] for y in range(T)], np.uint8)


def roof(anim, i, yaw):
    img = np.concatenate([shingles("clay", 3), shingles("navy", 5), gable(), trim(), chimney()], 1)
    return np.concatenate([img, np.full((T, img.shape[1], 1), 255, np.uint8)], 2)


ASSETS = [
    Asset("house_front", "tiles", (5 * T, TALL), draw=lambda anim, i, yaw: bays()[0], frames=False, edges=True),
    Asset("house_light", "tiles", (5 * T, TALL), draw=lambda anim, i, yaw: bays()[1], frames=False, edges=True),
    Asset("house_roof", "tiles", (5 * T, T), draw=roof, frames=False, edges=True),
]
