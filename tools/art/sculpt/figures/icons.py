"""Skill icons (on a dark tile), currencies and the town map's marks: 32x32, seen from the front."""
import numpy as np

from asset import Asset
from sculpt import (OUTLINE, RAMPS, V, ball, below, above, box, capsule, carve, cylinder, disc, ellipsoid, gem, hoop, meet,
                    melt, render, ring, rough, slab, turned, union)
from shapes import Parts, blade, bolt, crystal, drop, flame, hilt, star

N = 32


def tile():
    """The dark violet plate behind a skill: lighter in the middle, a bevelled rim."""
    y, x = np.mgrid[:N, :N] - (N - 1) / 2
    v = RAMPS["violet"]
    out = np.zeros((N, N, 4), np.uint8)
    out[..., 3] = 255
    out[..., :3] = np.where((np.hypot(x * .9, y + 2) < 12.5)[..., None], v[1], v[0])
    edge = np.maximum(np.abs(x), np.abs(y))
    out[edge > 14] = (*OUTLINE, 255)
    out[(edge > 13) & (edge < 14)] = (*v[1], 255)
    out[(edge > 13) & (edge < 14) & ((y < -13) | (x < -13))] = (*v[2], 255)
    return out


def plate(f, pitch=0, zoom=1.0):
    def d(anim, i, yaw):
        P = Parts()
        f(P)
        art, out = render(P, (N, N), 0, (), N / 2, pitch, zoom=zoom), tile()
        art[[0, -1]] = art[:, [0, -1]] = 0
        solid = art[..., 3] > 0
        out[solid] = art[solid]
        return out
    return d


def loose(f, pitch=0, zoom=1.0):
    def g(anim, i, yaw):
        P = Parts()
        f(P)
        return P, []
    return g


# ---------------------------------------------------------------- skills

def blades(P):
    for k in range(4):
        a = np.radians(90 * k + 20)
        e, s = V(np.sin(a), np.cos(a)), V(np.cos(a), -np.sin(a))
        p, q = e * 3.2 + s * 3.0, e * 12.6 + s * .4
        d, _ = blade(P, p, q, 1.7, group=f"blade{k}")
        hilt(P, p, d, 2.4, 2.6, pommel=0, thick=.85)


def blink(P):
    for k, (t, r) in enumerate(((0, 2.0), (.24, 1.2), (.4, 1.5), (.56, 1.9), (.74, 2.4))):
        P.add(ball((-9 + 17 * t, -9 + 17 * t + 2 * np.sin(t * 6), 0), r), "azure" if t < .5 else "frost", f"trail{k}", .1)
    P.add(ball((6.6, 6.6, 0), 4.0), "frost", "orb", -.08, None, lambda p: .3 - .1 * np.hypot(p[:, 0] - 6.6, p[:, 1] - 6.6))
    for k in range(4):
        a = np.radians(45 + 90 * k)
        P.add(capsule((6.6 + np.sin(a) * 4.4, 6.6 + np.cos(a) * 4.4, 0), (6.6 + np.sin(a) * 6.6, 6.6 + np.cos(a) * 6.6, 0), .9, .4), "frost", "rays", .1)
    P.add(hoop((-8.6, -8.6, 0), 3.4, .7), "azure", "from", .12)


def bloodthirst(P):
    P.add(slab([(-12, 9), (-5, 11.5), (0, 9.4), (5, 11.5), (12, 9), (10, 4), (4, 2.4), (-4, 2.4), (-10, 4)], -.6, 1.6, 1.4), "blood", "lips", .08)
    P.add(slab([(-9, 6.2), (9, 6.2), (8, 3.6), (-8, 3.6)], .9, .8), "void", "mouth")
    for x, h in ((-6, 9.5), (6, 9.5), (-2.4, 4.0), (2.4, 4.0)):
        P.add(slab([(x - 1.9, 6.4), (x + 1.9, 6.4), (x, 6.4 - h)], 1.6, .9, .7), "white", f"fang{int(x > 0)}", .12)
    P.add(drop((0, -9.0), 3.0, 1.9), "blood", "drop", .2)
    P.add(drop((-6, -6.4), 1.3, 1.8), "blood", "drop2", .2)


def axe(P, a, b, size=1.0, head="iron", light=.1):
    """An axe with its haft from a to b, the edge to the left of the haft."""
    a, b = V(*a), V(*b)
    d = (b - a) / np.linalg.norm(b - a)
    n = V(-d[1], d[0])
    c = b - d * 2.6 * size
    P.add(capsule((*a, 0), (*b, 0), 1.05 * size), "wood", "haft", .06)
    pt = lambda u, v: c + (n * u + d * v) * size
    P.add(slab([pt(-1.2, 1.8), pt(3, 2.6), pt(6.8, 5.6), pt(8.4, 1.0), pt(7.4, -4.6), pt(3, -1.8), pt(-1.2, -1.8)], .6, 1.0 * size, .8), head, "axe", light, None, lambda p: .24 * (((p[:, :2] - c) @ n) > 5.6 * size))
    P.add(capsule((*pt(0, -2.2), .9), (*pt(0, 2.2), .9), 1.3 * size), "gold", "socket", .04)


def cleave(P):
    axe(P, (8.6, -11.4), (-1.0, 7.4), 1.0)
    arc = lambda p: np.maximum(np.maximum(np.hypot(p[..., 0] - 1, p[..., 1] + 3) - 13.6, 10.6 + 2.0 * np.abs(np.arctan2(p[..., 0] - 1 + 4, p[..., 1] + 3)) ** 1.3 - np.hypot(p[..., 0] - 1, p[..., 1] + 3)), np.abs(p[..., 2] + 2) - .8) * .8
    P.add(meet(arc, above(lambda p: np.abs(p[..., 0]) - 14, -1.0)), "ember", "arc", .02)


def combust(P):
    P.add(star((0, 0), 8, 13.2, 5.6, 0, -1), "ember", "burst", .05, None, lambda p: .24 - .055 * np.hypot(p[:, 0], p[:, 1]))
    P.add(star((0, 0), 8, 7.6, 4.0, 22, .8), "gleam", "heart", -.14)
    P.add(ball((0, 0, 1), 2.6), "gleam", "core", .3)
    for k in range(4):
        a = np.radians(22 + 90 * k)
        P.add(ball((np.sin(a) * 11.4, np.cos(a) * 11.4, 0), 1.0), "ember", "embers", .2)


def corruption(P):
    P.add(rough(ellipsoid((0, -1, 0), (10.6, 11.4, 8)), .9, 3), "violet", "heart", .06, ("arcane", lambda p: np.abs((np.hypot(p[:, 0], p[:, 1] + 1) - 1.7 * np.arctan2(p[:, 0], p[:, 1] + 1)) % 5.3 - 2.6) < .55))
    for k, (x, y, dx, dy) in enumerate(((-6, 8, -3, 5), (0, 10, 1, 5), (6, 8, 4, 4))):
        P.add(capsule((x, y, 0), (x + dx, y + dy, 0), 2.6, .5), "violet", f"horn{k}", .02)
    P.add(ball((0, -1, 6), 2.4), "arcane", "eye", .1)


def curse_elements(P):
    P.add(slab([(0, 14), (13.4, -10), (-13.4, -10)], -1.2, 1.1, .8), "gold", "frame", -.12)
    P.add(slab([(0, 9.4), (9.4, -7.6), (-9.4, -7.6)], -.4, 1.2), "void", "hole")
    P.add(gem((0, 3.6, .6), 3.4, 4.6, None, 6), "ember", "fire", .0)
    P.add(gem((-5.0, -4.6, .6), 3.0, 4.0, None, 6), "frost", "ice", -.08)
    P.add(gem((5.0, -4.6, .6), 3.0, 4.0, None, 6), "gleam", "storm", -.04)
    for x, y in ((0, 13.4), (12.8, -9.6), (-12.8, -9.6)):
        P.add(ball((x, y, 0), 1.9), "gold", "knobs", .06)


def curse_time(P):
    for y in (-12, 12):
        P.add(box((0, y, 0), (9, 1.6, 5), .6), "gold", "caps", .04)
    for x in (-7.6, 7.6):
        P.add(capsule((x, -11, 0), (x, 11, 0), 1.0), "gold", "posts", -.06)
    glass = lambda p: np.maximum(np.hypot(p[..., 0], p[..., 2]) - (.9 + 5.4 * np.abs(p[..., 1] / 10.6) ** .8), np.abs(p[..., 1]) - 10.6) * .7
    P.add(glass, "frost", "glass", -.2, ("gleam", lambda p: ((p[:, 1] < -5.4 - .5 * np.abs(p[:, 0])) | (p[:, 1] > 1) & (p[:, 1] < 6)) | (np.abs(p[:, 0]) < .8) & (p[:, 1] < 1)))


def dodge(P):
    P.add(union(capsule((-1.5, 6, 0), (-1.5, -4, 0), 3.2, 2.8), capsule((-1.0, -6.4, 0), (6.6, -7.2, 0), 2.8, 2.3)), "leather", "boot", .12, ("gold", lambda p: (np.abs(p[:, 1] - 7.0) < .9)))
    P.add(box((2.4, -10.0, 0), (6.6, 1.1, 2.6), .5), "leather", "sole", -.1)
    for k, (x, y, ln) in enumerate(((-4, 3.4, 9.6), (-4.2, .4, 8.2), (-4.2, -2.4, 6.4))):
        P.add(slab([(x + 1.6, y - 1.8), (x + 1.6, y + 1.0), (x - ln * .6, y + 3.8), (x - ln, y + 3.2), (x - ln * .5, y - .4)], 2 - k * .5, .7, .5), "white", f"wing{k}", .08 - k * .05)


def double_strike(P):
    for k, s in enumerate((-1, 1)):
        d, _ = blade(P, (-s * 4.8, -5.6), (s * 11, 11.6), 1.8, group=f"blade{k}", z=k * 1.6)
        hilt(P, (-s * 5.0, -5.8), d, 3.8, 5.0, z=k * 1.6)
    P.add(star((0, .4), 4, 5.4, 1.2, 0, 3), "gleam", "clash", .3)


def douse(P):
    """An oil flask, tipped over."""
    tip = lambda f: turned(f, (-3, 3, 0), "z", -118)
    P.add(tip(union(ellipsoid((-3, 1, 0), (6.0, 6.4, 5.6)), cylinder((-3, 8.6, 0), 2.1, 3.0, .4))), "teal", "flask", .16, ("gold", lambda p: np.abs(p[:, 0] - 1.4 + p[:, 1] * -.3) < .7))
    P.add(tip(cylinder((-3, 11.6, 0), 3.0, .9, .3)), "gold", "lip", .06)
    P.add(union(capsule((6.4, -1.8, 0), (8.4, -5.4, 0), 1.6, 1.9), capsule((8.4, -5.4, 0), (8.6, -11, 0), 1.9, 2.2)), "hair_gold", "oil", .04)
    P.add(ellipsoid((3.0, -11.4, 0), (10.6, 1.9, 3)), "hair_gold", "pool", .04)
    P.add(ellipsoid((-6.4, 5.8, 5.0), (1.8, 1.0, .8)), "white", "glint", .1)


def elemental_storm(P):
    for k, (ramp, l) in enumerate((("ember", -.16), ("frost", -.18), ("gleam", -.22))):
        a0 = np.radians(120 * k)
        for t in range(6):
            a, b = a0 + t * .33, a0 + (t + 1) * .33
            r = 11.4
            P.add(capsule((np.sin(a) * r, np.cos(a) * r, 0), (np.sin(b) * r, np.cos(b) * r, 0), .5 + t * .38, .5 + (t + 1) * .38), ramp, f"arm{k}", l)
    P.add(bolt([(1.6, 7.4), (-2.6, 1.0), (1.8, .6), (-1.6, -7.4)], 1.7), "arcane", "bolt", -.1)


def elemental_ward(P):
    out = [(-10.6, 10.4), (0, 13), (10.6, 10.4), (10, 0), (6, -8), (0, -13), (-6, -8), (-10, 0)]
    P.add(slab(out, -.6, 1.6, 1.2), "silver", "rim", .04)
    P.add(slab([(x * .78, y * .78 + .1) for x, y in out], .6, 1.2, .5), "navy", "field", .06)
    for x, y, r, l in ((0, 5.4, "ember", 0), (-4.2, -1.2, "frost", -.08), (4.2, -1.2, "gleam", -.04)):
        P.add(gem((x, y, 2.4), 2.7, 3.2, None, 6), r, r, l)
    P.add(ball((0, -7, 1.6), 1.5), "silver", "stud", .1)


def exsanguinate(P):
    P.add(star((0, -1), 7, 12.8, 5.4, 8, -1.4), "blood", "splash", -.08)
    P.add(drop((0, -3), 5.2, 2.1), "blood", "drop", .22)
    P.add(ellipsoid((-1.8, -1.6, 4.6), (1.0, 1.8, .8)), "white", "glint", .2)
    for k in range(5):
        a = np.radians(30 + 72 * k)
        P.add(ball((np.sin(a) * 12, np.cos(a) * 12, 0), 1.1), "blood", "drops", .24)


def fireball(P):
    P.add(ball((-3.6, -3.6, 0), 6.4), "ember", "core", 0, None, lambda p: .42 - .075 * np.hypot(p[:, 0] + 4.4, p[:, 1] + 4.4) + .08 * np.sin(p[:, 0] * 1.4) * np.sin(p[:, 1] * 1.5))
    for k, (o, ln, r) in enumerate(((0, 17, 5.0), (4.4, 12.5, 2.9), (-4.4, 12.5, 2.9), (2.4, 15, 2.4), (-2.2, 14.6, 2.4))):
        a, u = V(-2.6 - o * .7, -2.6 + o * .7), V(.707, .707) * ln
        b = a + u + V(o * .12, -o * .12)
        P.add(capsule((*a, 0), (*b, 0), r, .3), "ember", "tail", -.05, None, lambda p: .4 - .03 * (p[:, 0] + p[:, 1] + 8))


def frost_nova(P):
    for k in range(6):
        a = np.radians(60 * k)
        e, s = V(np.sin(a), np.cos(a)), V(np.cos(a), -np.sin(a))
        P.add(capsule((0, 0, 0), (*(e * 12.8), 0), 1.3, .8), "frost", f"arm{k % 2}", .12)
        for t, ln in ((5.4, 3.0), (9.0, 3.4)):
            for q in (-1, 1):
                P.add(capsule((*(e * t), 0), (*(e * (t + ln * .7) + s * q * ln), 0), .9, .5), "frost", f"arm{k % 2}", .06)
    P.add(gem((0, 0, 1.6), 3.2, 3.2, None, 6), "frost", "core", -.1)


def frost_shards(P):
    crystal(P, (-5, -9), (-10.4, 6), 2.7, group="left")
    crystal(P, (5, -9), (10.4, 5), 2.7, group="right")
    crystal(P, (0, -10), (0, 12.6), 4.0, group="mid", z=2)
    P.add(ellipsoid((0, -10.6, 0), (10.6, 2.0, 4)), "frost", "base", -.2)


def glacial_hammer(P):
    P.add(capsule((-10, -11, 0), (3, 3.4, 0), 1.3), "wood", "haft", .06, ("leather", lambda p: (np.abs((p[:, 0] + p[:, 1]) % 3 - 1.5) < .5) & (p[:, 0] < -4)))
    P.add(turned(box((4, 4.6, 0), (7.8, 4.6, 4.4), .8), (4, 4.6, 0), "z", -42), "frost", "head", -.14, ("azure", lambda p: np.abs(np.sin(p[:, 0] * .9 + p[:, 1] * 1.4)) < .14))
    P.add(turned(box((4, 4.6, 0), (1.7, 5.4, 5.0), .4), (4, 4.6, 0), "z", -42), "gold", "band", .04)
    for a, b in (((-4.4, 8), (-6.4, 12.6)), ((11, -4), (12.6, -8.4)), ((11.6, 7), (13, 11.4))):
        crystal(P, a, b, 1.3, group="chips")


def ground_slam(P):
    P.add(capsule((0, 13, 0), (0, -2, 0), 1.3), "wood", "haft", .06, ("leather", lambda p: (np.abs(p[:, 1] % 2.4 - 1.2) < .4) & (p[:, 1] > 7)))
    P.add(box((0, -2.6, 0), (7.4, 4.0, 4), .8), "iron", "head", .08, ("gold", lambda p: np.abs(np.abs(p[:, 0]) - 4.6) < .7))
    P.add(slab([(-13, -9), (-7.6, -7.6), (-3, -8.4), (2, -7.4), (7, -8.6), (13, -8.8), (12, -13), (-12, -13)], -1, 2, 1), "stone", "ground", .02, ("ember", lambda p: np.abs(p[:, 0] * .8 + 2.4 * np.sin(p[:, 1] * 1.3)) % 5 < .8))
    for s in (-1, 1):
        for k, (x, y, r) in enumerate(((8.6, -4.6, 1.7), (11.4, -.6, 1.3), (12, -6, 1.2))):
            P.add(rough(ball((s * x, y, 0), r), .3, .8, k), "stone", f"rock{k % 2}", .14)


def immolation(P):
    for k in range(9):
        a = np.radians(40 * k)
        e, s = V(np.sin(a), np.cos(a)), V(np.cos(a), -np.sin(a))
        p = e * 8.4
        P.add(capsule((*p, 0), (*(e * 12.6 + s * 2.6), 0), 2.3, .3), "ember", "ring", -.16, None, lambda p: .34 - .05 * (np.hypot(p[:, 0], p[:, 1]) - 6))
    P.add(hoop((0, 0, 0), 7.6, 1.6), "ember", "ring", .0)
    flame(P, (0, -3.6), .62, "heart", phase=1.0)


def keystone(P):
    P.add(star((0, -.6), 5, 13.4, 6.0, 0, 0, 1.6, 2.4), "gold", "star", .06)
    P.add(gem((0, -.6, 2.2), 3.4, 3.4, None, 6), "blood", "gem", .2)


def meteor(P):
    P.add(rough(ball((-4.2, -4.6, 1.5), 6.0), .9, 1.8), "ash", "rock", .1, ("ember", lambda p: np.abs(np.sin(p[:, 0] * .8 + 1.5 * np.sin(p[:, 1] * .7))) < .24))
    for k, (o, ln, r) in enumerate(((0, 18, 5.4), (4.6, 14, 3.0), (-4.6, 14, 3.0), (2.4, 16.4, 2.6), (-2.4, 16, 2.6))):
        a = V(-3.4 - o * .7, -3.4 + o * .7)
        P.add(capsule((*a, -1), (*(a + V(.707, .707) * ln), -1), r, .3), "ember", "tail", -.14, None, lambda p: .34 - .025 * (p[:, 0] + p[:, 1] + 6))
    for x, y in ((9, -8), (-9.6, 8.4), (3, -11.6)):
        P.add(ball((x, y, 0), 1.0), "ember", "sparks", .24)


def passive(P):
    P.add(hoop((0, 0, 0), 9.6, 1.5), "gold", "ring", .02)
    P.add(gem((0, 0, .6), 5.6, 6.8, None, 6), "spirit", "gem", -.18)
    for k in range(4):
        a = np.radians(90 * k)
        P.add(gem((np.sin(a) * 11.2, np.cos(a) * 11.2, .8), 2.2, 2.6, None, 4), "gold", "points", .08)


def precision(P):
    P.add(hoop((0, 0, 0), 9.4, 1.3), "gold", "ring", .06)
    for k in range(4):
        a = np.radians(90 * k)
        P.add(capsule((np.sin(a) * 13, np.cos(a) * 13, 0), (np.sin(a) * 5, np.cos(a) * 5, 0), 1.2, .5), "gold", "hairs", .1)
    P.add(ellipsoid((0, 0, 0), (6.4, 4.0, 3)), "white", "eye", .04)
    P.add(ball((0, 0, 1.6), 2.9), "blood", "iris", .2)
    P.add(ball((0, 0, 3.8), 1.25), "void", "pupil")


def spark(P):
    P.add(slab([(2.6, 13), (-7.6, -1.6), (-1.4, -1.6), (-4.2, -13), (7.8, 3.0), (1.4, 3.0), (6.6, 13)], 0, 1.5, 1.2), "gleam", "bolt", .04)
    for a, b, c in (((-7, 9), (-9.6, 6.4), (-7.6, 4)), ((9, -3), (11, -6.6), (8.4, -9))):
        P.add(bolt([a, b, c], .9), "frost", "arcs", .2)


def storm_strike(P):
    d, _ = blade(P, (-5.4, -5.4), (12, 12), 2.0)
    hilt(P, (-5.6, -5.6), d, 4.2, 5.4)
    P.add(bolt([(-9.4, 12.4), (-3.4, 7.6), (-6.4, 4.4), (2.0, 1.0), (-1.2, -2.6), (8.6, -9.8)], 1.5, 3), "gleam", "bolt", -.06)


def sunder(P):
    d, _ = blade(P, (8.4, 10.4), (-6, -9.4), 2.3, vein=("ember", lambda p: (np.abs(np.sin(p[:, 0] * 1.1 + p[:, 1] * .7)) < .22) & (p[:, 1] < 2)))
    hilt(P, (8.6, 10.6), d, 3.8, 3.4, pommel=0)
    P.add(slab([(-13.4, -7.4), (-9, -6.4), (-6.4, -9.8), (-3.4, -6.8), (3, -8.6), (13.4, -7.8), (12.6, -13), (-12.6, -13)], 1, 1.8, .8), "stone", "ground", 0, ("ember", lambda p: np.abs((p[:, 0] + 6) * .7 + 1.6 * np.sin(p[:, 1] * 1.6)) % 4.6 < .7))
    for x, y in ((-12, -2.4), (-1.0, -3.6), (3.4, -5.0)):
        P.add(rough(ball((x, y, 1), 1.3), .3, .8), "stone", "rocks", .14)


def support(P):
    P.add(gem((0, 0, 0), 8.4, 11.4, 11.0, 6, 0), "poison", "gem", -.24)


def throwing_knives(P):
    for k, a in enumerate((-32, 0, 32)):
        r = np.radians(a)
        e = V(np.sin(r), np.cos(r))
        p = V(0, -13) + e * 11
        d, _ = blade(P, p, p + e * (13.4 if a == 0 else 12), 1.8, group=f"blade{k}", z=2 if a == 0 else 0)
        hilt(P, p, d, 2.7, 5.4, pommel=.9, thick=.95, z=2 if a == 0 else 0)


def titan(P):
    """A breastplate that glows: the armour aura."""
    out = [(-11, 9), (-6.4, 12.4), (-3, 9.4), (3, 9.4), (6.4, 12.4), (11, 9), (9, 3), (8, -8), (4, -12), (-4, -12), (-8, -8), (-9, 3)]
    P.add(slab(out, 0, 2.4, 2.4), "silver", "plate", 0, ("gold", lambda p: (np.abs(p[:, 0]) < .8) | (np.abs(p[:, 1] + 5.6 + np.abs(p[:, 0]) * .3) < .6)), lambda p: .16 * np.cos(p[:, 0] * .55) + .06 * np.sin(p[:, 1] * .7))
    for s in (-1, 1):
        P.add(ellipsoid((s * 9.6, 8.6, .6), (3.8, 3.4, 3.4)), "gold", f"pad{s}", 0)
    P.add(gem((0, 2.8, 3), 2.4, 3.0, None, 6), "gleam", "gem", -.02)


def totem(P):
    P.add(box((0, -1, 0), (5.6, 11, 4.6), 1.0), "wood", "post", -.02, ("leather", lambda p: np.abs(p[:, 1] % 7.4 - 3.7) > 3.2))
    for y, r in ((6.4, "gleam"), (-1.0, "gleam")):
        for s in (-1, 1):
            P.add(box((s * 2.4, y, 4.6), (1.3, 1.0, .8), .3), r, "eyes", .1)
    P.add(box((0, 2.8, 4.6), (3.0, .9, .8), .3), "void", "mouth")
    P.add(slab([(-3, -4.6), (3, -4.6), (2.4, -7.4), (1, -5.8), (0, -7.4), (-1, -5.8), (-2.4, -7.4)], 5, .7), "white", "teeth", .04)
    for s in (-1, 1):
        P.add(slab([(s * 5, 8), (s * 12.6, 11.4), (s * 11, 6.8), (s * 12, 3.6), (s * 5, 3.6)], 0, .9, .7), "red", f"wing{s}", .1, ("gold", lambda p: np.abs(p[:, 1] - 5.4) < .5))
    P.add(box((0, 11, 0), (7, 1.6, 5.2), .6), "gold", "cap", .02)
    P.add(box((0, -12, 0), (7.4, 1.6, 5.2), .6), "stone", "foot", .06)


def vitality(P):
    P.add(melt(1.6, ball((-4.6, 3.4, 0), 5.8), ball((4.6, 3.4, 0), 5.8), turned(box((0, -1.2, 0), (6.2, 6.2, 4), 1.6), (0, -1.2, 0), "z", 45)), "blood", "heart", .18)
    P.add(ellipsoid((-6, 5.6, 5.2), (1.9, 1.4, 1)), "white", "glint", .2)
    P.add(union(box((7.4, -6.4, 5), (4.2, 1.5, 1.2), .4), box((7.4, -6.4, 5), (1.5, 4.2, 1.2), .4)), "poison", "plus", .1)


SKILLS = [blades, blink, bloodthirst, cleave, combust, dodge, double_strike, douse, elemental_storm, elemental_ward, exsanguinate, fireball,
          frost_nova, frost_shards, glacial_hammer, ground_slam, immolation, keystone, meteor, passive, precision, spark, storm_strike, sunder,
          support, throwing_knives, titan, totem, vitality]
CURSES = [corruption, curse_elements, curse_time]


# ---------------------------------------------------------------- currencies

def orb(ramp, vein=None, light=0.0, shade=None):
    def f(P):
        P.add(ball((0, 0, 0), 12.0), ramp, "orb", light, vein, shade)
        P.add(ellipsoid((-4.6, 5.6, 9.2), (2.4, 1.6, 1)), "white", "glint", .2)
    return f


def ash_orb(P):
    P.add(rough(ball((0, 0, 0), 11.8), .8, 2.2), "stone", "orb", .06, ("ember", lambda p: np.abs(np.sin(p[:, 0] * .45 + 1.4 * np.sin(p[:, 1] * .5 + 1)) ) < .08))


def ascendant_orb(P):
    orb("white", ("gold", lambda p: (np.abs(p[:, 0]) < 1.5) | (np.abs(p[:, 1]) < 1.5)), .02)(P)
    P.add(gem((0, 0, 11), 3.4, 3.8, None, 4), "gleam", "gem", 0)


def crown_orb(P):
    P.add(ball((0, -2.6, 0), 9.8), "blood", "orb", .06)
    P.add(ring((0, 2.4, 0), 9.4, 1.5), "gold", "band", .04)
    for x, h in ((-8.4, 6.4), (-4.4, 8.6), (0, 10.6), (4.4, 8.6), (8.4, 6.4)):
        P.add(slab([(x - 2.2, 2.4), (x + 2.2, 2.4), (x * 1.08, 3 + h)], 5 - abs(x) * .4, 1, .7), "gold", f"point{int(x) % 2}", .06)
        P.add(ball((x * 1.08, 3.4 + h, 5 - abs(x) * .4), 1.1), "gleam", "pearls", .1)
    P.add(gem((0, 2.4, 10.4), 2.0, 2.4, None, 4), "frost", "gem", -.06)


def tuning_orb(P):
    P.add(hoop((0, 0, 0), 11.6, 1.5), "gold", "ring", .04)
    P.add(turned(ring((0, 0, 0), 9.4, 1.2), (0, 0, 0), "z", 28), "gold", "ring2", .1)
    P.add(turned(ring((0, 0, 0), 9.4, 1.2, 1, .9), (0, 0, 0), "z", -58), "silver", "ring3", .06)
    P.add(ball((0, 0, 0), 4.8), "gleam", "core", .1)


def dust(ramp, light, spark=None):
    def f(P):
        P.add(rough(lambda p: np.maximum((np.hypot(p[..., 0], p[..., 2]) - (12.6 - (p[..., 1] + 12) * .92)) * .7, -12 - p[..., 1]), .8, 1.5), ramp, "pile", light, spark, lambda p: .1 * np.sin(p[:, 0] * 2.1) * np.sin(p[:, 1] * 2.3))
        for k, (x, y, r) in enumerate(((-7.6, 6.4, 1.4), (6.6, 8.6, 1.6), (0, 11.4, 1.2), (10.6, 2.4, 1.1))):
            P.add(star((x, y), 4, r * 2.1, r * .7, 0), ramp if not spark else spark[0], f"mote{k}", light + .22)
    return f


def shard(ramp, mark, light=-.12):
    def f(P):
        crystal(P, (0, -13.4), (0, 13.4), 6.0, ramp, "shard", light, 6, 0)
        crystal(P, (-5.6, -11.4), (-9.4, 1.6), 2.6, ramp, "chip", light - .06)
        crystal(P, (5.8, -11.4), (9.2, -1.6), 2.4, ramp, "chip2", light - .06)
        P.add(mark, "gold", "mark", .16)
    return f


def coin(P, c, r, group, turn=0.0, light=.04):
    x, y, z = c
    P.add(turned(disc(c, r, 1.3, .0), c, "y", turn), "gold", group, light)
    P.add(turned(hoop((x, y, z + 1.0), r - .8, .75), c, "y", turn), "gold", group, light + .1)
    P.add(turned(star((x, y), 5, r * .52, r * .24, 0, z + 1.4, .7, .5), c, "y", turn), "gleam", group, .0)


def gold(P):
    for k in range(3):  # a stack behind, coins leaning on it
        P.add(cylinder((6.2, -11.4 + k * 3.6, -4), 7.2, 1.7, .5), "gold", f"stack{k % 2}", -.04, ("leather", lambda p: np.abs(np.sin(np.arctan2(p[:, 0] - 6.2, p[:, 2] + 4) * 12)) < .25))
    coin(P, (4.6, 5.4, -1), 7.0, "back", -24, .0)
    coin(P, (-5.6, -5.4, 3), 7.8, "front", 14, .06)


def artificer_seal(P):
    P.add(rough(disc((0, 1.6, 0), 11, 2.2), 1.2, 2.4), "blood", "wax", .1)
    P.add(slab([(-6, -6), (-1, -7), (-3.4, -14), (-6, -11.4), (-9.4, -13)], -2, 1, .5), "red", "ribbon1", .08)
    P.add(slab([(6, -6), (1, -7), (3.4, -14), (6, -11.4), (9.4, -13)], -2, 1, .5), "red", "ribbon2", .08)
    P.add(hoop((0, 1.6, 2), 7.6, .9), "blood", "rim", .26)
    P.add(union(turned(box((0, 1.6, 2.4), (1.2, 5.4, 1), .3), (0, 1.6, 0), "z", 45), turned(box((3.4, 5.0, 2.4), (3.4, 1.9, 1.3), .4), (3.4, 5, 0), "z", -45)), "gold", "hammer", .1)


CURRENCY = {
    "artificer_seal": artificer_seal, "ascendant_orb": ascendant_orb, "ash_orb": ash_orb, "crown_orb": crown_orb, "gold": gold, "tuning_orb": tuning_orb,
    "sundering_orb": orb("blood", ("void", lambda p: np.abs(p[:, 0] + 2.6 * np.sin(p[:, 1] * .7) - 1) < .8), .08),
    "tempest_orb": orb("violet", ("gleam", lambda p: np.abs(p[:, 0] + 3.0 * (np.abs((p[:, 1] * .22) % 2 - 1) - .5) * 2) < 1.0), .1, lambda p: .1 * np.sin(p[:, 0] * .8 + 2 * np.sin(p[:, 1] * .4))),
    "grey_dust": dust("silver", 0), "azure_dust": dust("azure", .08), "gilded_dust": dust("gold", .06),
    "prismatic_dust": dust("violet", .12, ("spirit", lambda p: np.sin(p[:, 0] * 1.7 + 2 * np.sin(p[:, 1] * .9)) * np.sin(p[:, 1] * 1.5 + 1.7 * np.sin(p[:, 0] * .6)) > .45)),
    "flux_shard": shard("frost", bolt([(1.6, 6), (-1.8, 1), (1.6, .4), (-1.4, -5)], 1.0, 6)),
    "graft_shard": shard("poison", union(box((0, 1, 6), (.9, 5.4, 1), .3), box((0, 2.6, 6), (3.4, .9, 1), .3)), -.24),
    "kindling_shard": shard("ember", star((0, 1), 4, 4.6, 1.4, 0, 6), -.02),
}


# ---------------------------------------------------------------- the town map

def prop(module, name, zoom, dy, pitch=14, only=None):
    """A mark made from a prop's own model, seen from afar."""
    def d(anim, i, yaw):
        import importlib
        parts = getattr(importlib.import_module(f"figures.{module}"), name)("idle", 0, 0)[0]
        if only:
            parts = [p for p in parts if only(p.group)]
        return render(parts, (N, N), 0, (), dy, pitch, zoom=zoom)
    return d


def altar(P):
    P.add(box((0, -11.6, 0), (11, 2, 6), .6), "stone", "foot", .08)
    P.add(box((0, -6, 0), (7, 4, 4.4), .6), "stone", "body", -.02, ("arcane", lambda p: (np.abs(np.hypot(p[:, 0], p[:, 1] + 6) - 2.2) < .5) & (p[:, 2] > 3)))
    P.add(box((0, -1.2, 0), (10.4, 1.7, 6), .5), "stone", "slab", .16)
    P.add(gem((0, 7.4, 0), 4.4, 6.0, None, 6), "arcane", "soul", -.18)


def shard_mark(P):
    crystal(P, (0, -14), (0, 14), 6.4, "arcane", "shard", -.16, 6, 0)


def anvil(P):
    P.add(union(box((0, -9.6, 0), (7, 2.2, 5), .6), box((0, -4, 0), (3.8, 4.4, 3.4), .6), box((1.6, 3, 0), (8.6, 3.4, 5), .6), capsule((-6, 4, 0), (-13, 5, 0), 2.6, .7)), "iron", "anvil", .1)
    P.add(box((2, 7.2, 1), (6.4, .9, 1.4), .3), "ember", "blade", .2)
    P.add(turned(capsule((6, 9, 3), (12.6, 13, 3), 1.0), (6, 9, 3), "z", 0), "wood", "haft", .1)
    P.add(turned(box((4.6, 9.8, 3), (2.4, 3.6, 2.2), .5), (4.6, 9.8, 3), "z", 32), "silver", "hammer", .04)


def sack(P):
    P.add(rough(melt(3, ellipsoid((0, -5, 0), (11.4, 8.6, 9)), ellipsoid((0, 2, 0), (6.6, 6, 6))), .5, 3), "sand", "sack", -.04)
    P.add(cylinder((0, 10, 0), 3.0, 2.6, .5, top=6), "sand", "neck", .04)
    P.add(ring((0, 7.2, 0), 3.4, 1.0), "leather", "tie", .14)
    P.add(disc((0, -4.6, 8.8), 4.4, 1), "gold", "coin", .08)
    P.add(star((0, -4.6), 4, 2.8, 1, 0, 10), "gleam", "mark", .1)


def swords(P):
    """Escaldón trains skills: two crossed practice swords over a round shield."""
    P.add(disc((0, 0, -3), 10.4, 1.4), "teal", "shield", .1)
    P.add(hoop((0, 0, -2.4), 10.4, 1.2), "gold", "rim", -.04)
    for k, s in enumerate((-1, 1)):
        d, _ = blade(P, (-s * 5.4, -6.2), (s * 11.4, 11.8), 1.7, group=f"blade{k}", z=k * 1.8)
        hilt(P, (-s * 5.6, -6.4), d, 3.6, 4.6, z=k * 1.8)


def portal(P):
    P.add(hoop((0, 0, 0), 11.6, 2.3), "arcane", "rim", -.14)
    P.add(disc((0, 0, -1), 10.6, 1), "violet", "well", .0, ("arcane", lambda p: np.abs((np.hypot(p[:, 0], p[:, 1]) - 1.55 * np.arctan2(p[:, 0], p[:, 1])) % 4.87 - 2.4) < .7))
    P.add(ball((0, 0, 0), 2.4), "arcane", "core", .3)


ASSETS = (
    [Asset(f"icon_{f.__name__}", "sprites/icons", (N, N), draw=plate(f), edges=True, frames=False) for f in SKILLS]
    + [Asset(f"icon_{f.__name__}", "sprites/icons", (N, N), loose(f), foot=N / 2, pitch=0, frames=False) for f in CURSES]
    + [Asset(n, "sprites/currency", (N, N), loose(f), foot=N / 2, pitch=8, frames=False) for n, f in CURRENCY.items()]
    + [Asset(n, "sprites/currency/ground", (20, 20), loose(f), foot=10, pitch=8, zoom=.6, frames=False) for n, f in CURRENCY.items()]
    + [Asset(f"map_{n}", "ui/mapicons", (N, N), loose(f), foot=N / 2, pitch=10, frames=False) for n, f in
       {"altar": altar, "arehucaz": shard_mark, "forge": anvil, "merchant": sack, "portal": portal, "escaldon": swords}.items()]
    + [Asset(f"map_{n}", "ui/mapicons", (N, N), draw=d, frames=False) for n, d in
       {"decorator": prop("props", "potted_plant", .82, 2), "mirror": prop("props", "mirror", .31, 2, 0), "stash": prop("props", "stash_chest", .62, 4)}.items()]
)
