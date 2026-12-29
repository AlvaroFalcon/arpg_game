"""Equipment: inventory pictures at 32 px per cell, and the same models at half size, leaning, for the ground (items/ground/)."""
import numpy as np

from asset import Asset
from sculpt import (V, above, ball, below, box, capsule, carve, cloth, cylinder, disc, ellipsoid, gem, hoop, meet, melt,
                    ring, rough, slab, turned, union)
from shapes import Parts, blade, hilt, star

wrap = lambda y0, y1, step=2.2: ("wood", lambda p: (np.abs((p[:, 1] + p[:, 0] * .5) % step - step / 2) < .5) & (p[:, 1] > y0) & (p[:, 1] < y1))


def bone_dagger(P):
    P.add(slab([(-3.4, -6), (-4.2, 6), (-2.4, 18), (1.2, 28.4), (2.8, 16), (3.4, 4), (3.2, -6)], 0, 1.8, 2.4), "bone", "blade", .08, ("leather", lambda p: (np.abs(p[:, 0] + .4 + .9 * np.sin(p[:, 1] * .3)) < .5) & (p[:, 1] > -3) & (p[:, 1] < 17)))
    P.add(capsule((-8.6, -6.4, 0), (8.6, -6.4, 0), 2.6), "bone", "guard", -.04)
    for s in (-1, 1):
        P.add(ball((s * 9.0, -5.4, 0), 2.6), "bone", "guard", .04)
        P.add(ball((s * 9.0, -8.0, 0), 2.3), "bone", "guard", -.02)
    P.add(capsule((0, -9, 0), (0, -22, 0), 2.7, 2.5), "leather", "grip", .1, wrap(-30, 0))
    P.add(ellipsoid((0, -25.6, 0), (3.6, 3.4, 3.2)), "bone", "skull", .06, ("void", lambda p: (np.abs(np.abs(p[:, 0]) - 1.4) < .75) & (np.abs(p[:, 1] + 25.4) < .8)))


def copper_amulet(P):
    P.add(lambda p: np.hypot(np.hypot(p[..., 0] * 1.05, np.maximum(p[..., 1] - 3, (p[..., 1] - 3) * .7)) - 9.4, p[..., 2]) - .95, "silver", "chain", .0, ("iron", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 1] - 3) * 11)) < .35))
    P.add(disc((0, -6.6, 1.6), 7.0, 1.6), "clay", "setting", .06, ("leather", lambda p: np.abs(np.hypot(p[:, 0], p[:, 1] + 6.6) - 5.4) < .45))
    P.add(gem((0, -6.6, 3.4), 4.0, 4.4, None, 6), "blood", "gem", .2)
    P.add(ball((0, 1.2, 1.6), 1.6), "clay", "loop", .1)


def copper_ring(P):
    P.add(hoop((0, -3.6, 0), 8.4, 2.3), "clay", "band", .04, ("leather", lambda p: np.abs(np.hypot(p[:, 0], p[:, 1] + 3.6) - 8.4) < .3))
    P.add(cylinder((0, 5.8, 0), 3.6, 1.6, .4, top=4.8), "clay", "claw", .06)
    P.add(gem((0, 8.8, 0), 4.8, 4.6, 4.0, 6), "spirit", "gem", -.24)


def iron_axe(P):
    P.add(capsule((3, -45, 0), (3, 42, 0), 3.0, 2.8), "wood", "haft", .06, wrap(-42, -22, 3), lambda p: .1 * np.sin(p[:, 0] * 2 + p[:, 1] * .2))
    P.add(slab([(1, 38), (-8, 38.6), (-20, 46), (-27.6, 33), (-28, 20), (-24, 6), (-10, 19.4), (1, 21)], 1, 2.0, 2.2), "iron", "axe", .1, ("ash", lambda p: np.sin(p[:, 0] * .7) * np.sin(p[:, 1] * .5 + 1) > .8), lambda p: .24 * (np.hypot(p[:, 0] - 4, p[:, 1] - 28) > 27.4))
    P.add(slab([(5, 36), (14, 33.6), (26, 28), (14, 25), (5, 23)], 1, 1.6, 1.6), "iron", "spike", .06)
    P.add(box((3, 29.6, 1), (4.6, 10.4, 3.4), 1), "iron", "socket", .18, ("gold", lambda p: np.abs(np.abs(p[:, 1] - 29.6) - 8.4) < .9))
    P.add(cylinder((3, 42.4, 0), 3.6, 1.6, .5), "iron", "cap", .1)
    P.add(cylinder((3, -44, 0), 3.8, 2.0, .6), "iron", "butt", .06)


def iron_wand(P):
    P.add(capsule((0, -28, 0), (0, 12, 0), 1.9, 2.4), "iron", "rod", .1, ("gold", lambda p: np.abs((p[:, 1] - p[:, 0] * .8) % 13 - 6.5) < .6))
    P.add(capsule((0, -27, 0), (0, -14, 0), 2.7), "leather", "grip", .1, wrap(-30, -13))
    P.add(cylinder((0, -28.4, 0), 3.2, 1.6, .5), "gold", "butt", .04)
    P.add(cylinder((0, 12.4, 0), 3.2, 1.8, .5, top=4.6), "gold", "collar", .04)
    for s in (-1, 1):
        P.add(union(capsule((s * 3.6, 13, 0), (s * 7.4, 18.6, 0), 1.3, 1.2), capsule((s * 7.4, 18.6, 0), (s * 5.4, 25, 0), 1.2, .4)), "iron", "claw", .12)
    P.add(gem((0, 21, 0), 4.8, 8.2, 6.4, 6), "frost", "gem", -.14)


def leather_cap(P):
    dome = above(ellipsoid((0, -8, 0), (22.6, 27, 22)), -9)
    P.add(dome, "leather", "dome", .08, [("wood", lambda p: (np.abs(np.abs(p[:, 0]) - 1.6) < .5) & (np.abs(p[:, 1] % 3 - 1.5) < .8)), ("night", lambda p: np.abs(p[:, 0]) < .55)], lambda p: .07 * np.sin(p[:, 0] * .4 + 1) * np.sin(p[:, 1] * .3))
    P.add(ring((0, -10, 0), 22.2, 3.4, 1.1), "leather", "brim", -.04, ("gold", lambda p: (np.abs(p[:, 0] % 11 - 5.5) < 1.1) & (np.abs(p[:, 1] + 9.6) < 1.1)))
    for s in (-1, 1):
        P.add(slab([(s * 23, -8), (s * 12, -9), (s * 13.4, -23), (s * 18, -27), (s * 23, -20)], 8, 1.6, 1.4), "leather", f"flap{s}", .0, ("wood", lambda p: (np.abs(p[:, 1] + 12) < .5)))
        P.add(ball((s * 18, -23.6, 10), 1.7), "gold", f"stud{s}", .1)
    P.add(ball((0, 19.4, 0), 2.4), "gold", "button", .04)


def linen_trousers(P):
    folds = lambda p: .12 * np.sin(p[:, 0] * .8 + 1.4 * np.sin(p[:, 1] * .16))
    for s in (-1, 1):
        P.add(union(capsule((s * 7, 16, 0), (s * 10.6, -4, 0), 8.6, 7.6), capsule((s * 10.6, -4, 0), (s * 11, -24, 0), 7.6, 6.4)), "sand", f"leg{s}", .08, None, folds)
        P.add(ring((s * 11, -26.6, 0), 5.6, 1.9), "sand", f"leg{s}", .16)
        P.add(rough(box((s * 11.4, -4.4, 7), (4.4, 4.0, 1.6), .8), .2, 2), "leather", f"patch{s}", .12, ("sand", lambda p, s=s: (np.abs(np.maximum(np.abs(p[:, 0] - s * 11.4) - 3.4, np.abs(p[:, 1] + 4.4) - 3)) < .35)))
    P.add(cylinder((0, 21, 0), 15.6, 6, 2, sz=.6), "sand", "waist", .06, None, folds)
    P.add(ring((0, 26, 0), 14.8, 2.0, 1, .6), "sand", "hem", .16)
    P.add(capsule((-1, 24.4, 9.4), (-4.4, 13, 9), .8), "leather", "cord", .16)
    P.add(capsule((1, 24.4, 9.4), (3.4, 14.6, 9), .8), "leather", "cord", .16)
    P.add(ball((0, 24.6, 9.4), 1.6), "leather", "cord", .2)


def oak_buckler(P):
    boards = [("leather", lambda p: np.abs((p[:, 0] + 3.6) % 7.2 - 3.6) > 3.2)]
    P.add(disc((0, 0, 0), 25.4, 2.0, .008), "wood", "boards", .04, boards, lambda p: .1 * np.sin(p[:, 0] * 2 + 1.2 * np.sin(p[:, 1] * .22)) + .05 * np.sin(np.floor((p[:, 0] + 3.6) / 7.2) * 2.4))
    P.add(hoop((0, 0, 0), 26.2, 3.0), "iron", "rim", .08, ("rust", lambda p: np.sin(np.arctan2(p[:, 0], p[:, 1]) * 5 + 1) * np.sin(p[:, 0] * .4) > .8))
    for k in range(8):
        a = np.radians(45 * k + 22)
        P.add(ball((np.sin(a) * 26.2, np.cos(a) * 26.2, 2.8), 1.5), "gold", "rivets", .06)
    P.add(box((0, 0, 1.6), (25, 2.6, 1.2), .5), "iron", "brace", .02)
    P.add(ellipsoid((0, 0, 2), (8.4, 8.4, 6.4)), "iron", "boss", .06)
    P.add(hoop((0, 0, 2.4), 8.4, 1.4), "gold", "bossrim", .02)
    P.add(gem((0, 0, 8.6), 2.9, 3.6, None, 4), "gold", "tip", .1)


def rawhide_boots(P):
    for k, (x, z) in enumerate(((-11, -5), (11, 5))):
        lace = ("sand", lambda p, x=x: (np.abs(p[:, 0] - x - 3.6) < 2.6) & (np.abs(p[:, 1] % 5 - 2.5) < .6) & (p[:, 1] < 17) & (p[:, 1] > -7) & (p[:, 2] > z))
        P.add(melt(4, capsule((x, 18, z), (x, -8, z), 8.0, 7.0), capsule((x, -17, z), (x + 9, -19, z + 2), 7.0, 5.6)), "leather", f"boot{k}", .1, lace, lambda p: .07 * np.sin(p[:, 1] * .5 + p[:, 0] * .3))
        P.add(box((x + 4, -25.4, z), (11.6, 1.8, 7), 1.2), "leather", f"sole{k}", -.12)
        P.add(ring((x, 20.4, z), 7.6, 3.4), "fur", f"cuff{k}", .14, None, lambda p: .14 * np.sin(np.arctan2(p[:, 0] - x, p[:, 2] - z) * 9 + p[:, 1]))
        P.add(ring((x, -7, z), 7.2, 1.6), "wood", f"strap{k}", .04)
        P.add(box((x - 1.6, -7, z + 7.6), (2.2, 2.2, 1), .5), "gold", f"buckle{k}", .06)


def rawhide_gloves(P):
    for s in (-1, 1):
        c = V(s * 13.4, 0, s * 2.0)
        at = lambda x, y, z=0.0: c + V(-s * x, y, z)
        P.add(ellipsoid(at(0, 0), (8.6, 10.4, 5)), "leather", f"palm{s}", .08, ("sand", lambda p, c=c: (np.abs(np.abs(p[:, 0] - c[0]) - 3.4) < .5) & (np.abs(p[:, 1] % 3 - 1.5) < .8) & (np.abs(p[:, 1]) < 5)))
        for k, (x, top) in enumerate(((-5.4, 16.4), (-1.6, 20.4), (2.4, 19.6), (6.0, 14.4))):
            P.add(capsule(at(x, 4, .6), at(x * 1.1, top, .6), 2.6, 2.2), "leather", f"f{s}{k}", .12)
        P.add(capsule(at(6.6, -5, 1.4), at(12.4, 5, 1.6), 3.0, 2.2), "leather", f"thumb{s}", .14)
        P.add(ring(at(0, -12), 7.0, 2.0, 1, .7), "wood", f"strap{s}", .06)
        P.add(cylinder(at(0, -18.6), 9.0, 6.4, 1.4, top=7.4, sz=.7), "leather", f"cuff{s}", .0)
        P.add(ring(at(0, -24.4), 8.6, 1.9, 1, .7), "fur", f"hem{s}", .14)
        P.add(ball(at(0, -12, 6), 1.7), "gold", f"stud{s}", .1)


def ringmail_vest(P):
    mail = lambda p: .17 * np.sign(np.sin(p[:, 0] * 1.57 + (np.floor(p[:, 1] / 2) % 2) * np.pi)) * (np.abs(p[:, 1] % 2 - 1) < .8)
    P.add(melt(4, ellipsoid((0, 14, 0), (21, 23, 12)), box((0, -14, 0), (17.6, 24, 9), 6)), "iron", "mail", .06, None, mail)
    for s in (-1, 1):
        P.add(capsule((s * 18, 24, 0), (s * 25.4, 10, 0), 7.4, 6.0), "iron", f"sleeve{s}", .1, None, mail)
        P.add(turned(ring((s * 25.8, 8.4, 0), 5.4, 1.5), (s * 25.8, 8.4, 0), "z", s * 28), "leather", f"cuff{s}", .1)
        P.add(rough(ellipsoid((s * 15.6, 31.4, 0), (9.4, 5.4, 8)), .2, 2), "leather", f"pad{s}", .1, ("gold", lambda p, s=s: (np.abs(p[:, 0] * s % 5 - 2.5) < .7) & (np.abs(p[:, 1] - 29) < .8)))
        P.add(capsule((s * 14, 28, 9), (s * 9, -8, 11), 1.9), "leather", "straps", .06)
    P.add(ring((0, 35, 0), 8.6, 2.6, 1, .8), "leather", "collar", .12)
    P.add(ellipsoid((0, 35.6, 1), (7.0, 3.4, 5.6)), "void", "neck")
    P.add(ring((0, -9, 0), 17.2, 2.6, 1.2, .62), "leather", "belt", .06)
    P.add(box((0, -9, 11.4), (4.2, 3.6, 1.2), .6), "gold", "buckle", .06, ("leather", lambda p: (np.abs(p[:, 0]) < 2) & (np.abs(p[:, 1] + 9) < 1.5)))
    P.add(ring((0, -36, 0), 17.4, 2.0, 1, .58), "leather", "hem", .04)


def rope_belt(P):
    twist = lambda p: .3 * np.sin(p[:, 0] * 1.3 + p[:, 1] * 1.5)
    P.add(union(capsule((-28, 4, 0), (-6, 1.6, 2), 3.4), capsule((28, 4, 0), (6, 1.6, 2), 3.4)), "sand", "rope", .06, None, twist)
    P.add(union(capsule((-4, 0, 3), (-10.6, -10.6, 3), 2.3, 2.0), capsule((4, 0, 3), (8.6, -11, 3), 2.3, 2.0)), "sand", "ends", .1, None, twist)
    P.add(rough(ellipsoid((0, 1.6, 3), (6.4, 5.6, 4.4)), .2, 1.4), "sand", "knot", .14, None, lambda p: .3 * np.sin(p[:, 0] * 1.1 - p[:, 1] * 1.5))
    for x, y in ((-10.8, -11.0), (8.8, -11.4)):
        P.add(ring((x, y + 1.6, 3), 2.0, .8), "leather", "whip", .1)
    for s in (-1, 1):
        P.add(ring((s * 27, 4, 0), 1.0, 3.2), "leather", "tips", .08)


def rusted_sword(P):
    chips = slab([(-5.6, 14), (-3.2, 15.4), (-5.6, 17)], 0, 9)
    P.add(carve(slab([(-4.4, -20), (-4.4, 34), (0, 45), (4.4, 34), (4.4, -20)], 0, 1.8, 2.6), chips, slab([(5.6, 2), (3.4, 3.4), (5.6, 5)], 0, 9)), "iron", "blade", .1,
          [("rust", lambda p: np.sin(p[:, 0] * .8 + 1.3 * np.sin(p[:, 1] * .3)) * np.sin(p[:, 1] * .35 + 1) > .5), ("clay", lambda p: np.sin(p[:, 0] * 1.1 + 2) * np.sin(p[:, 1] * .55 + 2 * np.sin(p[:, 0])) > .74)],
          lambda p: -.12 * (np.abs(p[:, 0]) < 1.2) + .14 * (p[:, 0] < -1.2))
    P.add(capsule((-11.4, -21, 0), (11.4, -21, 0), 2.7, 2.7), "rust", "guard", .04)
    for s in (-1, 1):
        P.add(ball((s * 12, -21, 0), 3.0), "gold", "guardtips", -.08)
    P.add(capsule((0, -23, 0), (0, -39, 0), 2.7), "leather", "grip", .1, wrap(-60, 0))
    P.add(ball((0, -42.4, 0), 3.9), "rust", "pommel", .1)


CELLS = {bone_dagger: (1, 2), copper_amulet: (1, 1), copper_ring: (1, 1), iron_axe: (2, 3), iron_wand: (1, 2), leather_cap: (2, 2), linen_trousers: (2, 2),
         oak_buckler: (2, 2), rawhide_boots: (2, 2), rawhide_gloves: (2, 2), ringmail_vest: (2, 3), rope_belt: (2, 1), rusted_sword: (1, 3)}


LEAN = 20  # degrees an item on the ground leans to the left; turning its sprite in the game would break its pixels


def leaning(parts):
    c, s = np.cos(np.radians(LEAN)), np.sin(np.radians(LEAN))
    m = np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
    lean = lambda f: f and (lambda p: f(p @ m))
    for part in parts:
        part.sdf, part.shade = lean(part.sdf), lean(part.shade)
        veins = part.vein if isinstance(part.vein, list) else [part.vein] if part.vein else []
        part.vein = [(ramp, lean(mask)) for ramp, mask in veins] or None
    return parts


def model(f, ground=False):
    def g(anim, i, yaw):
        P = Parts()
        f(P)
        return leaning(P) if ground else P, []
    return g


def on_ground(w, h):
    """The frame of an item of w x h cells once it leans, in even pixels."""
    c, s = np.cos(np.radians(LEAN)), np.sin(np.radians(LEAN))
    return tuple(2 * int(np.ceil((17 * a + 1) / 2)) for a in (w * c + h * s, h * c + w * s))


ASSETS = []
for f, (w, h) in CELLS.items():
    ASSETS += [Asset(f.__name__, "sprites/items", (32 * w, 32 * h), model(f), foot=16 * h, pitch=4, frames=False, zoom=.94),
               Asset(f.__name__, "sprites/items/ground", (size := on_ground(w, h)), model(f, True), foot=size[1] / 2, pitch=4, frames=False, zoom=.52)]
