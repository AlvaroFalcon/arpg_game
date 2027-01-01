"""The hideout's furniture. Each is sculpted once: its sprite (menus, 2D) and its voxel model (3D view) come from the same shapes."""
import numpy as np

from asset import Asset
from sculpt import (OUTLINE, RAMPS, Part, Stamp, V, above, ball, below, box, capsule, carve, cloth, cylinder, disc,
                    ellipsoid, gem, hoop, meet, melt, moved, ring, rough, slab, turned, union, unit)


class Parts(list):
    def add(self, sdf, ramp, group, light=0.0, vein=None, shade=None):
        self.append(Part(sdf, ramp, group, light, vein, shade))


def planks(axis, width, dark="leather", gap=.3, shift=0.0):
    """Seams between boards, across x, y or z."""
    k = "xyz".index(axis)
    return dark, lambda p: np.abs((p[:, k] + shift) % width - width / 2) > width / 2 - gap


def grain(axis="y", amount=.09):
    a, b = [k for k in range(3) if k != "xyz".index(axis)]
    return lambda p: amount * np.sin(p[:, a] * 2.1 + 1.3 * np.sin(p[:, b] * 1.7)) * np.sin(p[:, "xyz".index(axis)] * .35 + p[:, a])


def flame(P, c, size, i, group="fire"):
    """A fire: tongues that change place every frame."""
    c = V(*c)
    for k, (x, z, h, r) in enumerate(((0, 0, 9, 2.6), (-2.3, .6, 6, 1.9), (2.2, -.4, 6.6, 2.0), (.6, 1.8, 5, 1.7), (-.8, -1.8, 5.6, 1.7))):
        w = np.sin(i * 2.1 + k * 1.9)
        a, b = c + V(x, 0, z) * size, c + V(x * .5 + w * 1.1, h + 1.6 * np.cos(i * 2.1 + k * 2.3), z * .5) * size
        P.add(capsule(a, b, r * size, .35 * size), "ember", group, -.1, None, lambda p, y=a[1], h=h * size: .3 * (1 - np.clip((p[:, 1] - y) / h, 0, 1.2)) + .05)


# ---------------------------------------------------------------- wood and iron

def barrel(anim, i, yaw):
    P = Parts()
    body = lambda p: (np.hypot(p[..., 0], p[..., 2]) - (12.6 - .021 * (p[..., 1] - 16) ** 2)) * .9
    P.add(meet(body, box((0, 16, 0), (20, 15.6, 20), .4)), "wood", "staves", .02, ("leather", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 2]) * 7)) < .13), grain())
    for y in (4.2, 10.8, 21.2, 27.8):
        r = 12.6 - .021 * (y - 16) ** 2
        P.add(meet(lambda p, r=r: np.abs(np.hypot(p[..., 0], p[..., 2]) - r) - .75, box((0, y, 0), (20, 1.2, 20), .2)), "iron", "hoops", .06, ("rust", lambda p: np.sin(p[:, 0] * 1.3 + p[:, 2] + y) > .75))
    P.add(cylinder((0, 31.0, 0), 8.6, .8, .2), "wood", "lid", .1, planks("x", 4.2))
    P.add(cylinder((3, 32, 2), 1.5, .9, .3), "leather", "cork", .1)
    return P, []


def crate(anim, i, yaw):
    P = Parts()
    P.add(box((0, 14, 0), (12.6, 13, 12.6), .4), "wood", "boards", -.1, [planks("y", 5.2, shift=.6)], grain("x"))
    for s in (-1, 1):
        for t in (-1, 1):
            P.add(box((s * 12.2, 14, t * 12.2), (1.9, 14, 1.9), .5), "wood", "frame", .1, None, grain())
            P.add(box((0, 14 + s * 12.2, t * 12.6), (13.4, 1.9, 1.4), .5), "wood", "frame", .12, None, grain("x"))
            P.add(box((t * 12.6, 14 + s * 12.2, 0), (1.4, 1.9, 13.4), .5), "wood", "frame", .12, None, grain("z"))
            P.add(ball((s * 12.2, 14 + t * 12.2, 14.0), .9), "iron", "nails", .1)
    for z in (13.0, -13.0):
        P.add(turned(box((0, 14, z), (1.9, 14.5, 1.1), .4), (0, 14, z), "z", 45), "wood", "brace", .06, None, grain())
    P.add(box((0, 27.2, 0), (11, .9, 11), .3), "wood", "lid", .02, planks("x", 5.5))
    P.add(meet(ellipsoid((3, 27.4, -1), (7, 2.2, 6.4)), box((3, 29, -1), (9, 3, 9))), "sand", "straw", .02, None, lambda p: .14 * np.sin(p[:, 0] * 2.7 + p[:, 2] * 1.9))
    return P, []


def bench(anim, i, yaw):
    P = Parts()
    for k, z in enumerate((-3.2, .2, 3.6)):
        P.add(box((0, 11.6, z), (24, 1.2, 1.5), .5), "wood", f"seat{k % 2}", .08, None, grain("x"))
    for k, y in enumerate((17.0, 21.6)):
        P.add(box((0, y, -6.2), (24, 1.9, 1.0), .6), "wood", "back", .04 + k * .04, None, grain("x"))
    for s in (-1, 1):
        for x in (18.5,):
            P.add(turned(box((s * x, 13, -6.2), (1.5, 12.0, 1.3), .4), (s * x, 4, -5), "x", -4), "iron", "legs", .04)
            P.add(box((s * x, 5.6, 3.8), (1.5, 5.6, 1.3), .4), "iron", "legs", .06)
            P.add(box((s * x, 10.0, -1), (1.4, 1.0, 6), .4), "iron", "legs", .02)
            P.add(capsule((s * x, 16.2, 4.4), (s * x, 16.8, -6), 1.0), "iron", "arm", .12)
            P.add(capsule((s * x, 11, 4.2), (s * x, 16.2, 4.4), 1.0), "iron", "arm", .1)
            P.add(ball((s * x, 16.3, 5.0), 1.5), "gold", "knob", .08)
    return P, []


def brazier(anim, i, yaw):
    P = Parts()
    for k in range(3):
        a = np.radians(30 + 120 * k)
        x, z = np.sin(a), np.cos(a)
        P.add(capsule((x * 9.5, .9, z * 9.5), (x * 5.0, 21, z * 5.0), 1.2, 1.3), "iron", f"leg{k}", .04)
        P.add(ball((x * 9.8, 1.2, z * 9.8), 1.5), "gold", f"leg{k}", .02)
    P.add(ring((0, 9.5, 0), 6.8, .8), "iron", "stay", .04)
    P.add(carve(ellipsoid((0, 26, 0), (11.6, 7.4, 11.6)), box((0, 34, 0), (20, 7.4, 20), .1), ellipsoid((0, 28.4, 0), (9.6, 6.4, 9.6))), "iron", "bowl", .02, ("ember", lambda p: (np.abs(np.sin(np.arctan2(p[:, 0], p[:, 2]) * 4)) < .24) & (np.abs(p[:, 1] - 23) < 1.3)))
    P.add(ring((0, 26.6, 0), 11.0, 1.1), "gold", "rim", .02)
    P.add(ellipsoid((0, 25.4, 0), (9.2, 3.0, 9.2)), "ember", "coals", -.16, ("ash", lambda p: np.sin(p[:, 0] * 1.5) * np.sin(p[:, 2] * 1.6) > .2))
    flame(P, (0, 27, 0), 1.25, i)
    return P, []


def forge(anim, i, yaw):
    """A stone hearth with its hood and chimney, and the anvil beside it."""
    P = Parts()
    brick = [("ash", lambda p: (np.abs(p[:, 1] % 5 - 2.5) > 2.15) | (np.abs((p[:, 0] + p[:, 2] + 4.5 * (np.floor(p[:, 1] / 5) % 2)) % 9 - 4.5) > 4.15))]
    tone = lambda p: .09 * np.sin(np.floor(p[:, 1] / 5) * 2.3 + np.floor((p[:, 0] + p[:, 2] + 4.5 * (np.floor(p[:, 1] / 5) % 2)) / 9) * 4.1)
    x = -14
    P.add(carve(box((x, 16, -4), (19, 16, 15), .8), box((x, 15, 10), (11, 9.5, 14), 3)), "stone", "hearth", .02, brick, tone)
    P.add(box((x, 33.4, -3.6), (21, 2.0, 16.6), .6), "stone", "mantel", .14, ("ash", lambda p: np.abs(p[:, 0] % 11 - 5.5) > 5.1))
    hood = lambda p: np.maximum(np.maximum(np.abs(p[..., 0] - x) - (17.5 - (p[..., 1] - 35) * .55), np.abs(p[..., 2] + 5) - (13.5 - (p[..., 1] - 35) * .4)), np.abs(p[..., 1] - 42) - 7.2) * .8
    P.add(hood, "clay", "hood", -.05, brick, tone)
    P.add(box((x, 55, -6), (8.6, 7.4, 8.6), .5), "stone", "chimney", .04, brick, tone)
    P.add(carve(box((x, 62.4, -6), (10, 1.9, 10), .5), box((x, 64, -6), (6, 3, 6))), "stone", "cap", .16)
    P.add(box((x, 6.6, 4), (12, 1.6, 8), .4), "ash", "bed", .1)
    P.add(ellipsoid((x, 8.4, 3), (10, 2.8, 6)), "ember", "coals", -.12, ("ash", lambda p: np.sin(p[:, 0] * 1.3) * np.sin(p[:, 2] * 1.5) > .3))
    flame(P, (x, 9, 3), 1.15, i)
    for k in range(4):  # tools on the wall
        P.add(capsule((x + 21.4, 28, -9 + k * 4), (x + 21.4, 14 + (k % 2) * 3, -9 + k * 4), .7), "iron", "tools", .1)
    # The anvil on its stump.
    a = 23
    P.add(cylinder((a, 7.5, 4), 8.6, 7.5, .8, top=7.8), "wood", "stump", 0, None, grain())
    P.add(ring((a, 11, 4), 8.0, .9), "iron", "stump_band", .06)
    P.add(union(box((a, 16.4, 4), (5.4, 1.6, 4.4), .5), box((a, 19.4, 4), (3.2, 2.4, 2.8), .5), box((a, 24, 4), (9, 2.8, 4.2), .5), capsule((a - 8, 24.8, 4), (a - 14.6, 25.6, 4), 2.6, .7)), "iron", "anvil", .1)
    P.add(box((a + 1.5, 27.3, 4), (7.5, .8, 1.5), .3), "ember", "blade", -.05 + .1 * (i % 2))
    P.add(capsule((a + 8, 27.4, 4), (a + 11, 27.4, 4), .8), "leather", "tang", .1)
    P.add(capsule((a + 2, 28.6, 7), (a + 12, 30, 10), .8), "wood", "hammer", .1)
    P.add(box((a + 1.5, 28.6, 6.8), (2.6, 1.6, 1.6), .4), "iron", "hammerhead", .16)
    return P, []


def lamp_post(anim, i, yaw):
    P = Parts()
    P.add(cylinder((0, 2, 0), 6.6, 2, .6), "stone", "foot", .06)
    P.add(cylinder((0, 6, 0), 4.2, 2.6, .8, top=2.6), "iron", "base", .06)
    P.add(cylinder((0, 30, 0), 1.7, 24, .3), "iron", "post", .06)
    for y in (12, 34, 50):
        P.add(ring((0, y, 0), 1.8, 1.0), "gold", "bands", .02)
    for s in (-1, 1):
        P.add(capsule((0, 46, 0), (s * 5.4, 51, 0), .8), "iron", "scroll", .08)
        P.add(ball((s * 5.4, 51, 0), 1.2), "gold", "scroll", .02)
    P.add(box((0, 55, 0), (5.4, 1.2, 5.4), .4), "iron", "tray", .1)
    P.add(box((0, 61.4, 0), (4.3, 5.4, 4.3), .8), "gleam", "light", -.06 + .06 * (i % 2), None, lambda p: .25 - .07 * np.hypot(p[:, 0], p[:, 1] - 60))
    for sx in (-1, 1):
        for sz in (-1, 1):
            P.add(capsule((sx * 4.7, 55, sz * 4.7), (sx * 4.7, 67, sz * 4.7), .75), "iron", "cage", .08)
    P.add(cylinder((0, 69, 0), 7.4, 2.4, .4, top=2.2), "iron", "roof", .08)
    P.add(ball((0, 72.4, 0), 1.4), "gold", "finial", .06)
    return P, []


def market_stall(anim, i, yaw):
    P = Parts()
    for sx in (-1, 1):
        for sz in (-1, 1):
            P.add(box((sx * 38, 29 + (2 if sz < 0 else 0), sz * 15), (1.8, 29 + (2 if sz < 0 else 0), 1.8), .5), "wood", "posts", .02, None, grain())
    P.add(box((0, 11.5, 10), (39, 11.5, 7), .5), "wood", "counter", -.06, planks("x", 7.8), grain())
    P.add(box((0, 24, 10), (41.5, 1.6, 9), .6), "wood", "top", .14, planks("z", 6), grain("x"))
    P.add(cloth((0, 25.6, 10), 1, 1, 1, .1), "red", "none")
    P.add(box((0, 20.4, 17.4), (39, 2.6, .7), .3), "red", "runner", .04, ("gold", lambda p: (np.abs(p[:, 1] - 18.4) < .5) | (np.abs((p[:, 0] % 6) - 3) + np.abs(p[:, 1] - 20.8) < 1.3)))
    # The striped awning, scalloped in front.
    roof = lambda p: np.maximum(np.maximum(np.abs(p[..., 1] - (66 - (p[..., 2] + 18) * .32)) - 1.3, np.abs(p[..., 0]) - 43), np.abs(p[..., 2]) - 21) * .85
    stripes = ("marble", lambda p: (p[:, 0] + 43) % 12.3 < 6.15)
    P.add(roof, "red", "awning", .08, stripes, lambda p: .07 * np.cos(p[:, 0] * 2 * np.pi / 6.15))
    val = lambda p: np.maximum(np.maximum(np.abs(p[..., 2] - 21) - .9, np.abs(p[..., 0]) - 43), np.maximum(p[..., 1] - 54.4, 47.6 + 2.6 * (1 - np.abs(np.cos((p[..., 0] + 43) * np.pi / 6.15 + np.pi / 2))) - p[..., 1])) * .7
    P.add(val, "red", "valance", .1, stripes)
    P.add(box((0, 31, -15.4), (38, 14, .8), .3), "leather", "back", -.04, planks("x", 6.4))
    P.add(box((0, 40, -12.4), (37, 1.2, 3.4), .4), "wood", "shelf", .08)
    # The goods.
    for k, (x, r) in enumerate(((-33, "azure"), (-27.6, "green"), (-22.2, "blood"), (-30, "violet"), (-24.6, "gold"))):
        z, y = (12, 25.6) if k < 3 else (6.6, 25.6)
        P.add(cylinder((x, y + 3.2, z), 2.1, 3.4, 1.0), r, f"bottle{k}", .12)
        P.add(cylinder((x, y + 7.4, z), 1.0, 1.4, .3), "marble", f"bottle{k}", 0)
        P.add(ball((x, y + 9, z), .9), "leather", f"bottle{k}", .1)
    P.add(box((-7, 28.6, 10), (7, 3.4, 5.4), .5), "wood", "tray", 0, planks("x", 3.5))
    for k, (x, z) in enumerate(((-11, 8), (-7, 7.4), (-3, 8.4), (-9.2, 12), (-5, 12), (-7.6, 9.8))):
        P.add(ball((x, 33.0 + (k % 3) * .4, z), 2.3), ["red", "gold", "leaf"][k % 3], f"fruit{k % 3}", .1)
    P.add(ellipsoid((13, 31, 10), (7.4, 6.4, 6)), "sand", "sack", -.02, None, lambda p: .08 * np.sin(p[:, 0] * 1.6 + p[:, 1]))
    P.add(cylinder((13, 37.4, 10), 2.4, 1.2, .4, top=4), "sand", "sack", .06)
    P.add(ring((13, 36.4, 10), 2.5, .8), "leather", "sack_tie", .1)
    P.add(box((30, 27, 10), (5, 1.4, 4), .4), "leather", "books", .08)
    P.add(box((30.6, 29.6, 10), (4.6, 1.2, 3.8), .4), "azure", "books2", .1)
    P.add(box((29.6, 32, 10), (4.4, 1.2, 3.6), .4), "red", "books", .1)
    for k, x in enumerate((-30, -20, -8, 4, 16, 28)):
        P.add(union(cylinder((x, 44, -12), 2.7, 3, .8), cylinder((x, 48, -12), 1.5, 1.4, .3)), ["clay", "teal", "stone"][k % 3], f"jar{k % 2}", .1)
    for k, x in enumerate((-26, -14, 24)):
        P.add(capsule((x, 58, 12), (x, 52 - k, 12), .4), "leather", "string")
        P.add(ellipsoid((x, 49 - k, 12), (2.2, 3.6, 2.0)), ["leaf", "hair_gold", "clay"][k], f"hang{k}", .06, None, lambda p: .1 * np.sin(p[:, 0] * 3))
    P.pop([q.group for q in P].index("none"))
    return P, []


STARS = np.array([(r * np.sin(k * 2.4), r * 1.28 * np.cos(k * 2.4), .95) for k in range(26) for r in [4.6 * np.sqrt(k + 1.5)]])  # a sunflower spiral


def mirror(anim, i, yaw):
    """The Mirror of Realities: a tall gilded frame and a glass that shows somewhere else."""
    P = Parts()
    c = V(0, 50, 0)
    oval = lambda rx, ry: (lambda p: (np.hypot((p[..., 0]) / rx, (p[..., 1] - 50) / ry) - 1) * min(rx, ry) * .8)
    P.add(meet(oval(27, 35), box((0, 50, 0), (60, 60, 1.6), .2)), "navy", "glass", .1,
          [("spirit", lambda p, i=i: np.abs(np.hypot(p[:, 0] * 1.25, p[:, 1] - 50) - 9 - 3.2 * np.arctan2(p[:, 0], p[:, 1] - 50) - i * 2.4) % 19 < 1.6),
           ("arcane", lambda p, i=i: np.hypot(p[:, None, 0] - STARS[None, i::2, 0], p[:, None, 1] - 50 - STARS[None, i::2, 1]).min(1) < STARS[0, 2]),
           ("void", lambda p: np.hypot(p[:, 0] * 1.25, p[:, 1] - 50) < 3.4)], lambda p: .28 * (np.hypot(p[:, 0] / 27, (p[:, 1] - 50) / 35) - .55) + .06 * np.sin(p[:, 0] * .5 + p[:, 1] * .4))
    P.add(lambda p: np.hypot(oval(29.5, 37.5)(p), p[..., 2]) - 3.4, "gold", "frame", .02, ("leather", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 1] - 50) * 14)) < .1))
    P.add(lambda p: np.hypot(oval(26.4, 34.4)(p), p[..., 2] - 2) - 1.1, "gold", "bead", .16)
    for a in range(0, 360, 45):
        r = np.radians(a)
        q = c + V(30.6 * np.sin(r), 38.6 * np.cos(r), 1.6)
        big = a % 90 == 0
        P.add(ball(q, 4.4 if big else 3.2), "gold", f"boss{a % 90}", .04)
        P.add(gem(q + V(0, 0, 2.6), 2.6 if big else 1.7, 3.2 if big else 2.1, None, 4), "spirit" if big else "red", f"stone{a % 90}", -.18 if big else .2)
    for k in (-1, 1):  # two wings of leaf on top, and lion feet
        for n in range(3):
            P.add(turned(ellipsoid((k * (8 + n * 4.6), 88.4 - n * 3.0, 0), (5.2, 2.2, 1.8)), (k * (8 + n * 4.6), 88 - n * 3, 0), "z", k * (24 - n * 14)), "gold", f"leaf{n % 2}", .08)
        P.add(capsule((k * 22, 24, 0), (k * 27, 6, 0), 3.2, 2.6), "gold", "stand", 0)
        P.add(capsule((k * 27, 6, 0), (k * 31, 2.6, 5), 2.8, 2.6), "gold", "foot", .06)
        P.add(capsule((k * 27, 6, 0), (k * 28, 2.6, -6), 2.8, 2.4), "gold", "foot", 0)
    P.add(capsule((-26, 8.5, 0), (26, 8.5, 0), 1.9), "gold", "stretcher", -.04)
    P.add(gem((0, 9, 2.4), 3.4, 4.6, None, 4), "spirit", "stone0", -.18)
    return P, []


def leaves(amount=.2, size=1.0):
    return lambda p: amount * np.sin(p[:, 0] * 1.35 / size + 2 * np.sin(p[:, 1] * .6 / size)) * np.sin(p[:, 1] * 1.5 / size + 1.7 * np.sin(p[:, 2] * .7 / size)) * np.sin(p[:, 2] * 1.3 / size + p[:, 0] * .5)


def potted_plant(anim, i, yaw):
    P = Parts()
    P.add(cylinder((0, 6.4, 0), 6.4, 6.4, .8, top=8.6), "clay", "pot", .02, ("gold", lambda p: np.abs(p[:, 1] - 8.2 - np.abs((np.arctan2(p[:, 0], p[:, 2]) * 3.2) % 2 - 1) * 1.6) < .5))
    P.add(cylinder((0, 13.2, 0), 9.8, 1.5, .5), "clay", "rim", .14)
    P.add(cylinder((0, 14.4, 0), 8.4, .7, .2), "leather", "soil", -.1)
    P.add(rough(melt(3, ball((0, 23, 0), 9.2), ball((-5.4, 20.6, 2), 6.0), ball((5.6, 21.6, 1), 6.2), ball((0, 28.4, -1), 6.0)), .9, 1.7), "leaf", "bush", .06, None, leaves())
    for k, (x, y, z) in enumerate(((-6, 25, 7), (2, 22, 9.4), (6.4, 27, 6), (-1, 31.6, 4.6), (-9.6, 20, 5), (9.6, 21, 5.6), (0, 26.4, -9), (-6, 29, -5))):
        P.add(ball((x, y, z), 1.6), ["gold", "red", "white"][k % 3], f"flower{k % 3}", .16)
    return P, []


def flower_bed(anim, i, yaw):
    P = Parts()
    P.add(carve(box((0, 4.6, 0), (18, 4.6, 8.4), .5), box((0, 9, 0), (16, 3, 6.4), .2)), "wood", "box", .04, planks("y", 4.6), grain("x"))
    for s in (-1, 1):
        P.add(box((s * 17.4, 5.2, 0), (1.3, 5.2, 8.8), .4), "wood", "ends", .12)
    P.add(box((0, 6.4, 0), (16, 1.4, 6.6), .3), "leather", "soil", -.05, None, leaves(.12))
    for k, (x, z) in enumerate(((-13.5, 2), (-10, -2.6), (-7.4, 3), (-3.4, -1.4), (-.6, 3.4), (3, -2.8), (5.6, 2), (9, -2), (11.6, 3), (14, -1.6))):
        h = 12.5 + 3.2 * np.sin(k * 2.4)
        P.add(capsule((x, 7, z), (x + .5, h, z), .7), "leaf", "stem", 0)
        P.add(ellipsoid((x - 1.4, 9.4, z + .4), (2.0, .9, 1.2)), "leaf", "stem", .12)
        P.add(ellipsoid((x + 1.7, 10.4, z), (2.0, .9, 1.2)), "leaf", "stem", .08)
        P.add(ellipsoid((x + .5, h + 1.0, z), (2.3, 1.9, 2.3)), ["blood", "gold", "azure", "white", "violet"][k % 5], f"bloom{k % 5}", .16)
        P.add(ball((x + .5, h + 2.4, z + .6), .9), "hair_gold" if k % 5 != 1 else "leather", f"bloom{k % 5}", .1)
    return P, []


def tree(anim, i, yaw):
    P = Parts()
    w = [0.0, .9][i]
    bark = lambda p: .14 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 6 + p[:, 1] * .3)
    P.add(melt(4, capsule((0, 0, 0), (1, 26, 0), 5.8, 4.2), capsule((-8, 0, 3), (-1, 10, 0), 2.2, 3.4), capsule((8, 0, 2), (1, 9, 0), 2.2, 3.4), capsule((1, -1, 8), (0, 8, 0), 2.2, 3.2),
               capsule((1, 24, 0), (-13, 44, 2), 3.6, 2.0), capsule((1, 24, 0), (13, 46, -2), 3.6, 2.0)), "wood", "trunk", -.05, None, bark)
    for k, (x, y, z, r) in enumerate(((0, 68, -2, 17), (-14, 57, 2, 14), (15, 58, 0, 14), (0, 54, 9, 14), (-7, 73, 4, 11), (9, 74, 1, 11), (1, 56, -10, 13))):
        d = w * (1 if k % 2 else -1) * .6
        P.add(rough(ellipsoid((x + d + w * (y - 50) * .03, y, z), (r, r * .86, r)), 1.3, 2.6, k), "leaf", f"leaves{k}", .05 + (y - 60) * .004, None, leaves(.2, 1.5))
    for k, (x, y, z) in enumerate(((-16, 50, 13), (8, 48, 20), (21, 53, 11), (-6, 62, 20), (13, 66, 14), (-20, 62, 9))):
        P.add(ball((x + w * .5, y, z), 1.9), "red", f"apple{k % 2}", .2)
    P.add(rough(ellipsoid((0, .4, 0), (14, 1.6, 12)), .6, 1.6), "leaf", "grass", -.02, None, leaves())
    return P, []


def well(anim, i, yaw):
    P = Parts()
    stones = [("ash", lambda p: (np.abs(p[:, 1] % 6 - 3) > 2.6) | (np.abs((np.arctan2(p[:, 0], p[:, 2]) * 18.5 + 5 * (np.floor(p[:, 1] / 6) % 2)) % 9.7 - 4.8) > 4.4))]
    tone = lambda p: .1 * np.sin(np.floor(p[:, 1] / 6) * 2.7 + np.floor((np.arctan2(p[:, 0], p[:, 2]) * 18.5 + 5 * (np.floor(p[:, 1] / 6) % 2)) / 9.7) * 3.7)
    P.add(carve(cylinder((0, 9, 0), 18.6, 9, .6), cylinder((0, 14, 0), 13.6, 9, .3)), "stone", "wall", .04, stones, tone)
    P.add(carve(cylinder((0, 19, 0), 20.2, 1.6, .5), cylinder((0, 19, 0), 13.4, 4, .3)), "stone", "rim", .16, ("ash", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 2]) * 6)) < .08))
    P.add(cylinder((0, 12, 0), 13.6, .8, .1), "azure", "water", -.02, ("frost", lambda p: np.sin(p[:, 0] * .9 + p[:, 2] * .4) * np.sin(p[:, 2] * 1.1) > .72))
    for s in (-1, 1):
        P.add(box((s * 18.4, 33, 0), (1.9, 16, 2.2), .5), "wood", "posts", .04, None, grain())
    P.add(turned(capsule((-20, 38, 0), (20, 38, 0), 1.6), (0, 38, 0), "x", 0), "wood", "axle", .06)
    P.add(capsule((-5, 38, 0), (5, 38, 0), 3.0), "sand", "coil", .02, ("leather", lambda p: np.abs(p[:, 0] % 1.9 - .95) < .28))
    P.add(capsule((20, 38, 0), (23.4, 38, 0), .9), "iron", "crank", .1)
    P.add(capsule((23.4, 38, 0), (23.4, 32.6, 3), .9), "iron", "crank", .1)
    P.add(capsule((2, 38, 0), (2, 29, 0), .55), "sand", "rope", .1)
    P.add(cylinder((2, 24.6, 0), 3.6, 3.6, .5, top=4.6), "wood", "bucket", .06, planks("x", 2.6))
    P.add(ring((2, 26.6, 0), 4.5, .55), "iron", "bucket_band", .1)
    for s in (-1, 1):
        P.add(turned(box((0, 55, s * 9.4), (24.4, 1.3, 12.4), .4), (0, 59, 0), "x", s * 34), "red", "roof" if s > 0 else "roof_back", .06,
              ("ash", lambda p: (np.abs(p[:, 1] % 3.6 - 1.8) > 1.42) | (np.abs((p[:, 0] + 2.4 * (np.floor(p[:, 1] / 3.6) % 2)) % 4.8 - 2.4) > 2.05)))
    P.add(capsule((-24.4, 61.2, 0), (24.4, 61.2, 0), 1.6), "wood", "ridge", .1)
    return P, []


# ---------------------------------------------------------------- fighting

def coffer(metal="iron", trim="gold", stone="spirit"):
    """A big chest; the Rift's are the same one in other metals."""
    P = Parts()
    P.add(box((0, 10, 0), (22, 10, 13), .8), "wood", "body", -.02, planks("y", 6.6, shift=1), grain("x"))
    lid = lambda p: np.maximum(np.hypot((p[..., 1] - 20) * 1.15, p[..., 2]) - 13.6, np.maximum(np.abs(p[..., 0]) - 22, 20.6 - p[..., 1])) * .9
    P.add(lid, "wood", "lid", .06, ("leather", lambda p: np.abs((np.arctan2(p[:, 1] - 20, p[:, 2]) * 7) % 3.4 - 1.7) > 1.4), grain("x"))
    for x in (-16, 16):
        P.add(meet(moved(lambda p: np.maximum(np.hypot((p[..., 1] - 20) * 1.15, p[..., 2]) - 14.6, 20.6 - p[..., 1]) * .9, 0), box((x, 24, 0), (2.4, 20, 20), .2)), metal, "straps", .1)
        P.add(box((x, 10, 13.2), (2.4, 10, .9), .3), metal, "straps", .1)
        for y in (4, 16):
            P.add(ball((x, y, 14.2), 1.0), trim, "studs", .1)
    for sx in (-1, 1):
        for sy in (1.6, 18.6):
            P.add(box((sx * 20.8, sy, 12.0), (2.2, 2.0, 2.2), .5), trim, "corners", .02)
    P.add(box((0, 20.4, 0), (22.8, 1.3, 13.8), .4), trim, "band", -.02)
    P.add(box((0, 18.4, 14.4), (4.4, 5.2, 1.4), .8), trim, "lock", .08, ("void", lambda p: ((np.hypot(p[:, 0], p[:, 1] - 19.6) < 1.5) | (np.abs(p[:, 0]) < .8) & (p[:, 1] < 19.6) & (p[:, 1] > 15.6)) & (p[:, 2] > 15)))
    P.add(gem((0, 27.6, 12.4), 2.4, 3.2, None, 4), stone, "gem", -.2)
    return P, []


def stash_chest(anim, i, yaw):
    return coffer()


def statue(anim, i, yaw):
    """A forgotten hero in stone, sword grounded, with moss on the shady side."""
    P = Parts()
    moss = ("leaf", lambda p: np.sin(p[:, 0] * .5 + 1.9 * np.sin(p[:, 1] * .31 + 1) + 2) * np.sin(p[:, 1] * .43 + 1.6 * np.sin(p[:, 0] * .27)) > .74 - .02 * p[:, 0])
    P.add(box((0, 5, 0), (18, 5, 15), .8), "stone", "plinth", 0, [("ash", lambda p: np.abs(p[:, 1] - 8.4) < .4), moss])
    P.add(box((0, 13, 0), (14.5, 4, 12), .8), "stone", "plinth2", .08, ("gold", lambda p: (np.abs(p[:, 0]) < 7) & (np.abs(p[:, 1] - 13) < 1.6) & (p[:, 2] > 11)))
    m = "marble"
    for s in (-1, 1):
        P.add(capsule((s * 3.8, 34, 0), (s * 4.4, 25, 1.2 * -s), 3.5, 3.0), m, f"leg{s}", -.2)
        P.add(capsule((s * 4.4, 25, 1.2 * -s), (s * 4.6, 18.4, 0), 3.0, 3.0), m, f"leg{s}", -.18)
        P.add(ellipsoid((s * 4.8, 18.4, 2), (3.0, 2.2, 4.4)), m, f"leg{s}", -.1)
    P.add(cloth((0, 40, 0), 11, 6.4, 9, .9, .7, 6, .4, .8), m, "skirt", -.16)
    P.add(melt(2, ellipsoid((0, 42, 0), (6.6, 6, 5)), ellipsoid((0, 48.6, 0), (8.6, 6.8, 6))), m, "chest", -.14)
    P.add(ring((0, 39.6, 0), 6.6, 1.4, 1, .82), m, "belt", -.05)
    P.add(cloth((0, 54, -2.6), 34, 6, 11, .9, 1.2, 4, 1, .6, lambda q: q[..., 2] + .8), m, "cape", -.2, moss)
    for s in (-1, 1):
        P.add(ellipsoid((s * 9, 51.8, 0), (4.6, 3.6, 4.4)), m, f"pad{s}", -.08)
        P.add(capsule((s * 9.4, 50.4, 0), (s * 10.4, 42.6, 2.4), 2.6, 2.3), m, f"arm{s}", -.16)
        P.add(capsule((s * 10.4, 42.6, 2.4), (s * 2.0, 39.6, 9.6), 2.3, 1.9), m, f"arm{s}", -.1)
    P.add(ball((0, 40, 10), 2.9), m, "hands", -.04)
    P.add(capsule((0, 38, 10.4), (0, 18.4, 11.4), 1.7, 1.0), "stone", "sword", .2)
    P.add(capsule((-5.4, 37.4, 10.4), (5.4, 37.4, 10.4), 1.1), "stone", "guard", .22)
    P.add(capsule((0, 41, 10), (0, 45, 10), .9), "stone", "guard", .22)
    P.add(ellipsoid((0, 60.6, 0), (6.6, 6.8, 6.4)), m, "head", -.12)
    helm = carve(ellipsoid((0, 61.8, -.4), (7.6, 7.6, 7.4)), box((0, 58, 7), (1.2, 5, 4), .4), box((0, 60.6, 7), (5, 1.2, 4), .4))
    P.add(helm, m, "helm", -.06)
    P.add(box((0, 60.4, 5.6), (4.8, 1.0, .8), .2), "void", "visor")
    P.add(meet(ellipsoid((0, 66, -1.4), (1.6, 8, 9)), box((0, 72, -1), (3, 9, 12))), m, "crest", .0, ("stone", lambda p: np.abs(np.sin(p[:, 2] * 1.3)) < .25))
    return P, []


def training_dummy(anim, i, yaw):
    P = Parts()
    t = [0, 1][i % 2] * .8
    straw = lambda p: .13 * np.sin(p[:, 0] * 2.6 + p[:, 1] * .7) * np.sin(p[:, 1] * 1.7)
    P.add(box((0, 1.4, 0), (11, 1.4, 2.4), .4), "wood", "foot", .04)
    P.add(box((0, 1.4, 0), (2.4, 1.4, 9), .4), "wood", "foot", .08)
    P.add(capsule((0, 2, 0), (t * .4, 22, 0), 1.6), "wood", "post", .02)
    P.add(ellipsoid((t * .5, 24.6, 0), (6.6, 8.2, 5.4)), "sand", "body", 0, None, straw)
    P.add(ellipsoid((t * .5, 25, 3.0), (4.4, 4.4, 3.2)), "marble", "target", -.04, ("red", lambda p: ((np.hypot(p[:, 0] - t * .5, p[:, 1] - 25) % 2.9) < 1.35)))
    for y in (18.6, 31.0):
        P.add(ring((t * .5, y, 0), 4.6, .9, 1, .85), "leather", "ropes", .1)
    P.add(capsule((-13 + t, 29.6, -.4), (13 + t, 28.8, -.4), 1.5), "wood", "arms", .05)
    for s in (-1, 1):
        P.add(ellipsoid((s * 10.4 + t, 29.2, -.2), (3.8, 2.7, 2.7)), "sand", f"sleeve{s}", .04, None, straw)
        P.add(ring((s * 6.8 + t, 29.2, -.2), 1.4, .7), "leather", f"sleeve{s}", .06)
    P.add(ellipsoid((t, 38.6, 0), (5.6, 5.8, 5.2)), "sand", "head", .06, None, straw)
    P.add(ring((t * .7, 33.4, 0), 3.0, .9), "leather", "ropes", .1)
    P.add(carve(ellipsoid((t, 40.2, -.3), (6.8, 6.0, 6.6)), box((t, 35, 0), (9, 4.6, 9))), "rust", "helm", .02)
    P.add(ring((t, 39.4, -.3), 6.7, .8), "iron", "helm_rim", .08)
    for s in (-1, 1):
        for d in (-45, 45):
            P.add(turned(box((s * 2.2 + t, 37.4, 5.0), (.45, 1.5, .5), .2), (s * 2.2 + t, 37.4, 5), "z", d), "void", "eyes")
    P.add(capsule((5.0 + t * .5, 27, 3.8), (9.8 + t * .5, 32, 9.4), .5), "wood", "arrow", .16)
    P.add(slab([(8.6, 32), (10.6, 30.6), (12.4, 34), (10.4, 35)], 9.4, .4), "white", "fletch", 0)
    return P, []


def weapon_rack(anim, i, yaw):
    P = Parts()
    for s in (-1, 1):
        P.add(box((s * 19, 23, -1), (2.0, 23, 2.2), .5), "wood", "posts", .04, None, grain())
        P.add(box((s * 19, 1.8, 0), (2.6, 1.8, 7), .5), "wood", "feet", .08)
        P.add(ball((s * 19, 47, -1), 2.2), "gold", "knobs", .02)
    for y in (14, 36):
        P.add(box((0, y, -1), (20, 2.0, 1.6), .5), "wood", "rails", .08, None, grain("x"))
    z = 3.0
    P.add(capsule((-13, 41, z), (-13, 12, z), 1.8, 1.0), "silver", "sword1", .06)
    P.add(capsule((-16.6, 41.4, z), (-9.4, 41.4, z), .9), "gold", "guard", .06)
    P.add(capsule((-13, 42, z), (-13, 47, z), .8), "leather", "guard", .1)
    P.add(ball((-13, 48, z), 1.2), "gold", "guard", .06)
    P.add(capsule((-5, 50, z), (-5, 4, z), .8), "wood", "spear", .06)
    P.add(slab([(-7, 45), (-5, 53), (-3, 45), (-5, 43)], z, .7, .5), "silver", "spearhead", .06)
    P.add(capsule((4, 48, z), (4, 8, z), .9), "wood", "axe", .06)
    P.add(slab([(4, 46), (10.6, 48.4), (12, 42.6), (10.4, 37.4), (4, 40)], z, .8, .6), "iron", "axehead", .1)
    P.add(disc((13.4, 23, z + .6), 6.6, .9), "iron", "shield", .06)
    P.add(disc((13.4, 23, z + 1), 5.0, .9), "red", "shield_face", .08, ("gold", lambda p: (np.abs(p[:, 0] - 13.4) < .7) | (np.abs(p[:, 1] - 23) < .7)))
    P.add(ball((13.4, 23, z + 1.6), 1.5), "gold", "shield_boss", .1)
    return P, []


def banner(ramp, trim, sign):
    def f(anim, i, yaw):
        P = Parts()
        P.add(cylinder((-9.4, 2, 0), 4.4, 2, .6), "stone", "foot", .08)
        P.add(cylinder((-9.4, 34, 0), 1.3, 32, .3), "wood", "pole", .04, None, grain())
        P.add(gem((-9.4, 67.6, 0), 1.9, 3.4, 1.6, 4), "gold", "tip", .06)
        P.add(capsule((-10.4, 62.6, 0), (12, 62.6, 0), 1.1), "wood", "bar", .1)
        P.add(ball((12.4, 62.6, 0), 1.6), "gold", "tip", .06)
        wave = lambda p: np.sin(p[..., 1] * .22 + i * 2.1) * 1.3 * np.clip((62 - p[..., 1]) / 30, 0, 1)

        def flag(p):
            x, y = p[..., 0] - 2.4 - wave(p) * .5, p[..., 1]
            tails = 18 + 7 * np.abs(np.abs(x) / 9 - .0) ** 1.0 * -1 + 7
            return np.maximum(np.maximum(np.abs(x) - 9, np.maximum(y - 62, tails - y)), np.abs(p[..., 2] - .6 - wave(p)) - .8) * .7
        X = lambda p: p[:, 0] - 2.4 - wave(p) * .5
        P.add(flag, ramp, "flag", .06, [(trim, lambda p: (np.abs(np.abs(X(p)) - 7.6) < .7) | (np.abs(p[:, 1] - 58) < .7)), (trim, lambda p: sign(X(p), p[:, 1] - 42))], lambda p: .12 * np.sin(p[:, 1] * .22 + i * 2.1 + 1.2))
        for k in range(4):
            P.add(ring((-4 + k * 4.4, 62.6, 0), 1.4, .5, 1, .9), "gold", "rings", .1)
        return P, []
    return f


def sun(x, y):
    r, a = np.hypot(x, y), np.arctan2(x, y)
    return (r < 2.0) | (np.abs(r - 3.6) < .55) | ((r > 3.6) & (r < 5.6 + .6 * np.cos(a * 8)) & (np.cos(a * 8) > .35))


def wave_sign(x, y):
    r = np.hypot(x, y)
    return (np.abs(r - 4.9) < .6) | ((np.abs(y - 1.3 * np.sin(x * 1.1)) < .7) | (np.abs(y + 2.4 - 1.1 * np.sin(x * 1.1 + 1)) < .55)) & (r < 4.6)


# ---------------------------------------------------------------- the shard vendor

def arehucaz(anim, i, yaw):
    """Arehucaz, who trades in Mirror Shards: no face in the hood, a lantern of soul light, and his table."""
    P = Parts()
    b = [0, -.7, -1.2][i]
    fold = lambda p: .12 * np.sin(np.arctan2(p[:, 0] + 6, p[:, 2]) * 9 + 1) - .02
    x = -6
    P.add(cloth((x, 52 + b, 0), 51, 6, 17.5, 1.0, 1.8, 6, .4, .72), "night", "robe", .0, ("violet", lambda p: np.abs(p[:, 1] - 6.2 - np.sin(p[:, 0] * .4)) < .8), fold)
    P.add(cylinder((x, 25, 0), 11, 24, 1, top=6, sz=.7), "void", "robe")
    P.add(cloth((x, 60 + b, -1), 42, 7, 16, 1.0, 2.8, 7, 1, .75, lambda q: 2.6 - np.abs(q[..., 0]) - np.where(q[..., 2] > 0, 0, 99) + q[..., 1] * .06), "night", "cloak", .09, None, fold)
    P.add(ring((x, 58 + b, .5), 7.4, 3.0, 1, .85), "violet", "cowl", -.12, None, fold)
    P.add(ellipsoid((x, 56 + b, 6.4), (2.4, 2.4, 1.2)), "gold", "clasp", .08)
    y = 68 + b
    hood = carve(melt(3, ellipsoid((x, y, 0), (10, 11, 10)), capsule((x, y + 7, -3), (x + 1, y + 13, -9), 5.4, 1.4)), ellipsoid((x, y - 1.4, 9.6), (7.4, 8.8, 8.6)))
    P.add(hood, "night", "hood", .06, ("violet", lambda p: np.abs(np.linalg.norm((p - V(x, y - 1.4, 9.6)) / V(7.4, 8.8, 8.6), axis=1) - 1.07) < .06), fold)
    P.add(ellipsoid((x, y - 1, 1), (8, 8.8, 7.4)), "void", "face")
    for s in (-1, 1):
        P.add(ellipsoid((x + s * 3.1, y - .6, 8.0), (1.5, 1.1, 1.0)), "arcane", "eyes", .0)
        sh = V(x + s * 10, 53 + b, 1)
        el, ha = (V(-22, 45 + b, 3), V(-25, 49 + b, 8)) if s < 0 else (V(9, 42 + b, 5), V(12.5, 34 + b, 12))
        P.add(capsule(sh, el, 4.4, 4.0), "night", f"arm{s}", .06, None, fold)
        P.add(capsule(el, ha, 4.4, 3.6), "night", f"arm{s}", .1, ("violet", lambda p, h=ha, e=el: np.linalg.norm(p - h, axis=1) < 3.5), fold)
        P.add(ball(ha, 2.1), "bone", f"hand{s}", -.04)
        for f in range(3):
            P.add(capsule(ha, ha + V((f - 1) * 1.4 + s * .6, -2.4 if s > 0 else 1.6, 2.0), .8, .4), "bone", f"hand{s}", 0)
    # The crooked staff and its lantern.
    P.add(union(capsule((-26, 1, 9), (-25, 70, 8), 1.4, 1.1), capsule((-25, 70, 8), (-28, 79, 8), 1.2, 1.0), capsule((-28, 79, 8), (-33, 78.4, 8.6), 1.0, .8)), "wood", "staff", .02, None, grain())
    L = V(-32.6, 67 + .4 * i, 9)
    P.add(capsule(L + V(0, 11, 0), L + V(0, 6, 0), .5), "iron", "lamp", .1)
    P.add(cylinder(L + V(0, 6, 0), 4.6, 1.4, .3, top=1.4), "iron", "lamp", .1)
    P.add(cylinder(L + V(0, -5.6, 0), 4.0, .9, .3), "iron", "lamp", .1)
    P.add(gem(L, 2.9, 4.6, None, 6), "arcane", "soul", -.05 + .05 * (i % 2))
    for a in range(4):
        r = np.radians(45 + 90 * a)
        P.add(capsule(L + V(3.6 * np.sin(r), -5, 3.6 * np.cos(r)), L + V(3.6 * np.sin(r), 5, 3.6 * np.cos(r)), .55), "iron", "lamp_bars", .06)
    # The table under a dark red cloth, with shards on it.
    P.add(box((18, 8, 12), (14, 8, 8), .8), "blood", "table", -.12, ("gold", lambda p: (np.abs(p[:, 1] - 3.0) < .7) | (np.abs(p[:, 1] - 14.6) < .4)), lambda p: .1 * np.sin(p[:, 0] * 1.1))
    P.add(box((18, 16.4, 12), (14.8, .9, 8.8), .4), "blood", "table_top", .02)
    for k, (sx, z, h, ramp) in enumerate(((9, 13, 5, "arcane"), (14.6, 9, 7, "frost"), (20, 14, 5.4, "gleam"), (25.6, 10, 6.4, "arcane"), (28, 15, 3.8, "ember"))):
        P.add(turned(gem((sx, 17 + h * .8, z), 2.1, h, h * .55, 5), (sx, 17, z), "z", (-1) ** k * 9), ramp, f"shard{k % 2}", -.18)
    return P, []


IDLE = [("idle", 1, 2.0)]


def prop(name, size, depth, f, frames=1, fps=2.0, foot=4):
    return Asset(name, "sprites/props", size, f, anims=[("idle", frames, fps)], voxels=depth, foot=foot)


ASSETS = [
    prop("barrel", (30, 40), 28, barrel, foot=5), prop("crate", (34, 42), 32, crate, foot=6), prop("bench", (52, 32), 20, bench),
    prop("brazier", (30, 52), 28, brazier, 3, 6.667, 5), prop("forge", (76, 74), 40, forge, 3, 5.556, 7),
    prop("lamp_post", (22, 80), 18, lamp_post, 2, 2.0), prop("market_stall", (92, 84), 46, market_stall, foot=8),
    prop("mirror", (78, 96), 20, mirror, 2, 2.0), prop("potted_plant", (30, 42), 28, potted_plant, foot=5),
    prop("flower_bed", (40, 26), 20, flower_bed, foot=5), prop("tree", (68, 96), 62, tree, 2, 1.2, 8),
    prop("well", (54, 74), 46, well, foot=8), prop("stash_chest", (50, 44), 34, stash_chest, foot=6),
    prop("statue", (42, 88), 32, statue, foot=7), prop("training_dummy", (32, 52), 24, training_dummy, 2, 1.0),
    prop("weapon_rack", (46, 58), 18, weapon_rack), prop("banner_red", (32, 76), 12, banner("red", "gold", sun), 3, 3.846),
    prop("banner_blue", (32, 76), 12, banner("azure", "silver", wave_sign), 3, 3.846),
    # He is a person, not furniture: a flat figure like the rest of the town (VoxelStage.IsFigure).
    Asset("arehucaz", "sprites/props", (78, 98), arehucaz, anims=[("idle", 3, 2.0)], foot=9),
]
