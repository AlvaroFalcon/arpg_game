#!/usr/bin/env python3
"""The launcher's key art and icon, from the game's own sculpted figures (docs/design/distribution.md -> "Look").

  python3 tools/art/sculpt/launcher.py          # writes tools/launcher/Assets/{background.png, icon.ico}
  python3 tools/art/sculpt/launcher.py --to DIR # somewhere else, to look at it first

One picture of 480x270 that the launcher shows at twice its size. Same rules as the sprites: one pixel size, only
colours of palette.json; the light of the scene moves each pixel along its own ramp instead of tinting it.
"""
from __future__ import annotations

import argparse
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from figures import bosses, classes, landmarks, monsters  # noqa: E402
from kit import Body  # noqa: E402
from sculpt import OUTLINE, RAMPS, V, ball, box, capsule, cylinder, ellipsoid, gem, render, ring, turned, unit  # noqa: E402

W, H, HORIZON = 480, 270, 112
Y, X = np.mgrid[:H, :W]
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]])[Y % 4, X % 4] / 16 - .47
CLASH = (250, 172)  # where the warrior's blade meets the brute; LauncherView.PaintLife pulses there, at twice this
ORB, TOME, CORE = (151, 109), (75, 146), (402, 127)


# ---------------------------------------------------------------- figures

class Hero(Body):
    """A Body seen at any angle: its face is sculpted, not stamped."""

    def face(self, iris, skin="skin", brow="hair_dark", mouth=True, masked=None, dy=-1):
        for k in (-1, 1):
            self.add(ellipsoid(self.H(k * 2.25, -.9, 4.35), (.95, 1.55, .7)), "void", "eyes", 0)
            self.add(ellipsoid(self.H(k * 2.25, -1.6, 4.75), (.7, .75, .5)), iris, "eyes", .1)
            self.add(capsule(self.H(k * 1.3, 1.1, 4.85), self.H(k * 3.2, 1.35, 4.25), .42), brow, "brows", -.1)


def arcanist(b):
    """The Arcanist, after her own sheet: the big hat, long brown hair, a blue coat edged in gold."""
    b.reach = 1.0
    b.legs("navy", "leather", trim="gold", light=.02)
    b.torso("navy", ("gold", lambda p: (np.abs(np.abs(p[:, 0]) - 1.5) < .3) & (p[:, 2] > 0)), light=.03)
    b.belt("gold")
    b.arms("navy", "navy", cuff="gold", pad="navy", pad_trim="gold", pad_size=(2.7, 1.8, 2.5), light=.04)
    b.collar("red", 2.8, 1.35)
    b.add(ellipsoid(b.at(0, 17.2, 3.4), (1.0, 1.2, .8)), "gold", "clasp", .05)
    for k in (-1, 1):
        b.add(turned(box(b.at(k * 2.6, 17.8, 2.4), (1.5, 1.5, .5), .4), b.at(k * 2.6, 17.8, 2.4), "z", k * 35), "navy", f"lapel{k}", .16, ("gold", lambda p, y=b.y(16.7): p[:, 1] + np.abs(p[:, 0]) * .2 < y + .6))
    b.head()
    b.hair("hair_brown", 8.0, 1.02, light=-.08)
    b.spikes("hair_brown", [((-5, 0, 1), (-5.6, -12.5, 3.4), 1.8), ((5, 0, 1), (5.6, -12.5, 3.4), 1.8), ((-5.4, 1, -1), (-7.4, -2.6, 0), 1.6), ((5.4, 1, -1), (7.4, -2.6, 0), 1.6),
                            ((-1.6, 3.4, 4.6), (-.4, -.6, 5.8), 1.2), ((1.4, 3.4, 4.6), (2.2, .4, 5.6), 1.1)], light=-.05)
    brim = lambda p: np.maximum(np.hypot(p[..., 0], p[..., 2] * 1.05) - 11.6, np.abs(p[..., 1] - b.hy - 3.6 + .012 * p[..., 0] ** 2 - .004 * p[..., 2] ** 2) - .42) * .8
    b.add(brim, "navy", "brim", .04, ("gold", lambda p: np.hypot(p[:, 0], p[:, 2] * 1.05) > 11.0))
    b.add(cylinder(b.H(0, 6.4, -.4), 6.2, 3.0, .6, top=5.0), "navy", "hat", .06, None, lambda p: .07 * np.sin(p[:, 0] * 1.1 + p[:, 1]))
    b.add(capsule(b.H(0, 9, -.4), b.H(1.4, 15, -1), 4.8, 2.4), "navy", "hat", .06, None, lambda p: .07 * np.sin(p[:, 0] * 1.1 + p[:, 1] * 1.3))
    b.add(ring(b.H(0, 4.8, -.4), 6.0, .9), "leather", "band", .06, ("gold", lambda p, y=b.hy + 4.8: np.abs(np.abs(p[:, 1] - y) - .7) < .22))
    b.add(gem(b.H(0, 5.0, 5.8), 1.7, 2.0, None, 4), "gold", "buckle", .04)
    b.add(gem(b.H(0, 5.0, 6.8), 1.0, 1.2, None, 4), "blood", "gem", .2)
    b.face("hair_brown", brow="hair_brown")
    b.skirt("navy", 7.4, trim="gold", r1=6.0, split=True, light=.04)
    top = b.staff(up=15, d=(.28, .9, .5))
    b.orb(top + V(0, 1.6, 0), "spirit", 2.3, "gold")


def hero(look, anim, i, yaw, zoom, size, foot=8, pitch=12):
    b = Hero(anim, i)
    look(b)
    return render(b.parts, size, yaw, [], foot=foot, zoom=zoom, pitch=pitch, light=(.55, .7, .55))


def monster(f, anim, i, yaw, zoom, size, foot=8, light=(.55, .7, .55)):
    parts, stamps = f(anim, i, yaw)
    return render(parts, size, yaw, stamps, foot=foot, zoom=zoom, light=light)


# name: (call, x of its middle, y of its feet, mirrored)
CAST = {
    "colossus": ((monster, bosses.ember_colossus, "windup", 0, 0, 1.3, (170, 160), 10, (-.6, .6, .5)), 402, 176, False),
    "caster": ((monster, monsters.caster, "idle", 0, 90, 1.35, (64, 80)), 338, 140, True),
    "bat1": ((monster, monsters.bat, "move", 1, 90, 1.2, (62, 48)), 318, 62, True),
    "bat2": ((monster, monsters.bat, "move", 3, 90, 1.0, (52, 40)), 206, 44, True),
    "sage": ((hero, classes.sage, "attack", 0, 48, 2.1, (130, 116)), 56, 180, False),
    "arcanist": ((hero, arcanist, "attack", 1, 48, 2.1, (140, 128)), 128, 162, False),
    "rogue": ((hero, classes.rogue, "attack", 1, 62, 2.0, (120, 108)), 240, 88, False),
    "brute": ((monster, monsters.brute, "move", 1, 90, 2.0, (124, 112)), 284, 192, True),
    "warrior": ((hero, classes.warrior, "attack", 1, 60, 2.35, (150, 130)), 200, 198, False),
    "imp": ((monster, monsters.imp, "primed", 0, 90, 1.5, (66, 66)), 352, 204, True),
    "slime": ((monster, monsters.slime, "move", 1, 90, 1.4, (56, 52)), 432, 206, True),
}


def pose(job):
    return job[0](*job[1:])


# ---------------------------------------------------------------- the picture: a ramp and a tone per pixel

NAMES = list(RAMPS)
TABLE = np.array([RAMPS[n] for n in NAMES], np.uint8)
WHERE = {}
for r, name in enumerate(NAMES):
    for t, colour in enumerate(RAMPS[name]):
        WHERE.setdefault(colour, (r, t))
ID = {n: i for i, n in enumerate(NAMES)}


class Picture:
    def __init__(self):
        self.ramp, self.tone = np.zeros((H, W), int), np.zeros((H, W))
        self.line = np.zeros((H, W), bool)  # outlines keep their colour
        self.figure = np.zeros((H, W), bool)

    def fill(self, mask, ramp, tone):
        self.ramp[mask] = ID[ramp]
        self.tone[mask] = np.broadcast_to(tone, (H, W))[mask]
        self.line[mask] = False

    def put(self, art, x, foot_y, foot):
        h, w = art.shape[:2]
        x0, y0 = x - w // 2, foot_y - h + foot
        for y, xx in zip(*np.where(art[..., 3] > 0)):
            Yy, Xx = y0 + y, x0 + xx
            if 0 <= Yy < H and 0 <= Xx < W:
                c = tuple(int(v) for v in art[y, xx, :3])
                self.line[Yy, Xx] = c == OUTLINE
                self.ramp[Yy, Xx], self.tone[Yy, Xx] = WHERE.get(c, (0, 0))
                self.figure[Yy, Xx] = True

    def pixels(self, light):
        dither = np.where(self.figure, 0, BAYER)
        tone = np.clip(np.floor(self.tone + light + dither + .5), 0, 4).astype(int)
        out = TABLE[self.ramp, tone]
        out[self.line] = OUTLINE
        return out


def glow(at, r, k, flat=1.0):
    return k * np.clip(1 - np.hypot(X - at[0], (Y - at[1]) / flat) / r, 0, 1) ** 1.4


def chance(*keys):
    """A fixed random number from 0 to 1 for each stone of the picture."""
    n = sum(np.asarray(k, float) * m for k, m in zip(keys, (12.9898, 78.233, 37.719)))
    return np.modf(np.abs(np.sin(n) * 43758.5453))[0]


def hall(P):
    """A ruined hall: pillars and arches against a violet dark, slabs running away from us."""
    course, off = Y // 9, 9 * ((Y // 9) % 2)
    joint = (Y % 9 == 0) | ((X + off) % 18 == 0)
    block = chance(course, (X + off) // 18)
    P.fill(Y < HORIZON, "violet", np.where(joint, -.1, 1.0 + (block > .7) * .6 + (Y % 9 == 1) * .5))
    for k in range(6):
        cx = 40 + 80 * k
        inside = (np.abs(X - cx) < 27) & (Y > 44) | (np.hypot(X - cx, Y - 44) < 27)
        P.fill(inside & (Y < HORIZON), "violet", -.6 + .012 * Y)
        rim = (np.abs(np.hypot(X - cx, Y - 44) - 29) < 2.4) & (Y <= 44) | (np.abs(np.abs(X - cx) - 29) < 2.4) & (Y > 44)
        P.fill(rim & (Y < HORIZON), "stone", .9 + (np.hypot(X - cx, Y - 44) < 28.4) * .8)
    # The floor, in perspective: slabs in the world, joints and lit edges a pixel wide.
    d = 34.0 / (np.maximum(Y - HORIZON, 0) + 6)
    u, v = (X - 250) * d / 34, d * 5.2
    row = np.floor(v)
    u = u * 1.5 + (row % 2) * .5
    fu, fv = u - np.floor(u), v - row
    pu, pv = np.abs(np.gradient(u, axis=1)), np.abs(np.gradient(v, axis=0))
    low = Y >= HORIZON
    slab = chance(row, np.floor(u))
    P.fill(low, "ash", 1.7 + (slab > .66) * .5 - (slab < .25) * .5 + (chance(X, Y) > .96) * .8)
    P.fill(low & ((fv > 1 - 1.4 * pv) | (fu < 1.4 * pu)) & (Y > HORIZON + 5), "ash", 2.6)
    far = Y < HORIZON + 11  # too far to tell one slab from the next
    P.fill(low & ~far & ((fv < 1.05 * pv) | (fu > 1 - 1.05 * pu)), "ash", 0)
    P.fill(low & far, "ash", 1.2)
    P.fill(Y == HORIZON, "ash", 0)


def ellipse(P, cx, cy, r, ramp, tone, light):
    """A caster's rune circle, flat on the floor."""
    q, a = np.hypot(X - cx, (Y - cy) * 3.0), np.arctan2((Y - cy) * 3.0, X - cx)
    line = (np.abs(q - r) < 1.6) | (np.abs(q - r * .78) < 1.0) | ((q > r * .78) & (q < r) & (np.abs(np.sin(a * 7)) < .16))
    P.fill(line, ramp, tone)
    light += np.where(line, 0, glow((cx, cy), r * 1.5, .9, .34))


def slash(P, cx, cy, r, a0, a1, thick, squash=.8):
    """The trail of a blade: thin where it began, wide and white where it is now."""
    a, q = np.arctan2((Y - cy) / squash, X - cx), np.hypot(X - cx, (Y - cy) / squash)
    k = np.clip((a - a0) / (a1 - a0), 0, 1)
    body = (a > a0) & (a < a1) & (q < r) & (q > r - 1 - thick * k)
    fade = k + BAYER * .5 > .16
    P.fill(body & fade, "gleam", 2 + 2.4 * k + (q > r - 1.6))


def sparks(P, at, n, reach, ramp, seed):
    rng = np.random.default_rng(seed)
    for _ in range(n):
        a, ln = rng.uniform(0, 2 * np.pi), rng.uniform(.35, 1) * reach
        for t in np.arange(3, ln, .7):
            x, y = int(at[0] + np.cos(a) * t), int(at[1] + np.sin(a) * t * .85)
            if 0 <= x < W and 0 <= y < H:
                P.fill((X == x) & (Y == y), ramp, 4.4 - 2.8 * t / ln)
    q = np.abs(X - at[0]) * np.abs(Y - at[1])
    star = (q < reach * .28) & (np.hypot(X - at[0], Y - at[1]) < reach * .8)
    P.fill(star, ramp, 4.6 - np.hypot(X - at[0], Y - at[1]) / reach * 2.2)


def background() -> Image.Image:
    with ProcessPoolExecutor() as pool:
        jobs = {n: pool.submit(pose, c[0]) for n, c in CAST.items()}
        gate = pool.submit(pose, (monster, landmarks.portal, "idle", 1, 0, 1.45, (130, 120), 2))
        art = {n: j.result() for n, j in jobs.items()}
        gate = gate.result()
    P, light = Picture(), np.full((H, W), -1.0)
    hall(P)
    light += glow((300, 60), 130, 1.7) + glow(CORE, 150, 1.6) + glow(ORB, 120, 1.0) + glow((CLASH[0], 186), 170, 1.9, .5) + glow((90, 176), 120, 1.0, .4)
    ellipse(P, 62, 170, 34, "poison", 1.6, light)
    ellipse(P, 122, 158, 32, "spirit", 1.4, light)
    P.put(gate, 318, 108, 2)
    P.figure[:] = False
    back = light.copy()
    for name, (job, x, y, mirrored) in CAST.items():
        a = art[name]
        a = a[:, ::-1] if mirrored else a
        if name not in ("bat1", "bat2", "rogue"):  # its shadow on the floor
            w = (a[..., 3] > 0).any(0).sum() * .42
            back = np.where(np.hypot((X - x) / w, (Y - y + 1) / (w * .24)) < 1, back - 1.3, back)
        P.put(a, x, y, 8 if name != "colossus" else 10)
    # Figures keep their own light; those far behind sit a tone darker, and what looks at the clash catches it.
    fig = np.zeros((H, W))
    away = np.pad(~P.figure, 1)
    left, right = away[1:-1, :-2], away[1:-1, 2:]
    toward = np.where(X < CLASH[0], np.roll(P.line, -1, 1), np.roll(P.line, 1, 1))
    fig += np.where(toward & (np.hypot(X - CLASH[0], Y - CLASH[1]) < 95), 1, 0)
    slash(P, 204, 168, 47, -2.3, .06, 10, 1.0)
    slash(P, 243, 63, 30, -1.75, .1, 6, 1.0)
    sparks(P, CLASH, 22, 24, "gleam", 5)
    sparks(P, (273, 66), 10, 13, "spirit", 9)
    sparks(P, ORB, 14, 15, "spirit", 3)
    sparks(P, TOME, 10, 11, "poison", 8)
    rng = np.random.default_rng(12)
    for _ in range(90):  # embers on the horde's side, motes of light on the heroes'
        x, y = int(rng.uniform(4, W - 4)), int(rng.uniform(6, 205))
        if not P.figure[y, x]:
            P.fill((X == x) & (Y == y), "ember" if x > 265 else "gleam", rng.uniform(1, 4))
            back[y, x] = 0
    lit = np.where(P.figure, fig, back)
    glowing = np.isin(P.ramp, [ID[n] for n in ("gleam", "spirit", "poison", "ember", "arcane")])
    lit = np.where(glowing & ~P.figure, np.maximum(lit, 0), lit)
    edge = np.hypot((X - W / 2) / (W / 2), (Y - 120) / 190)
    lit = lit - np.where(glowing, 0, np.clip(edge - .82, 0, 1) * 3)
    return Image.fromarray(P.pixels(lit).astype(np.uint8), "RGB")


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
    background().save(to / "background.png", optimize=True)
    icon(to / "icon.ico")


if __name__ == "__main__":
    main()
