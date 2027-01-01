"""The three bosses of the realities: twice the height of a hero and more, sculpted at the same pixel size."""
import numpy as np

from asset import FACING, Asset
from sculpt import (OUTLINE, RAMPS, Part, Stamp, V, above, ball, below, box, capsule, carve, cloth, cylinder, disc,
                    ellipsoid, gem, hoop, meet, melt, moved, ring, rough, slab, turned, union, unit)

R = RAMPS


class Parts(list):
    def add(self, sdf, ramp, group, light=0.0, vein=None, shade=None):
        self.append(Part(sdf, ramp, group, light, vein, shade))


def seen(yaw, front, side):
    return front if yaw == 0 else side if yaw == 90 else []


def bone_herald(anim, i, yaw):
    """The Bone Herald: a crowned giant's skull over a robe of banners, four arms, and the bell it calls the dead with."""
    P = Parts()
    cast = anim == "cast"
    s = np.sin(i * np.pi / 2) if anim == "move" else 0.0
    b = [0, -.8][i] if anim == "idle" else .8 * abs(np.cos(i * np.pi / 2)) if anim == "move" else 1.6
    fold = lambda p: .1 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 11 + 1) - .04
    gold_hem = lambda p: (np.abs(p[:, 1] - 8.5 - 1.2 * np.sin(p[:, 0] * .5)) < .75)
    # The robe, its inner darkness, and the banner of the crypt down its front.
    P.add(cloth((s * .8, 40 + b, 0), 38.5, 9.5, 21 + abs(s), 1.0, 2.2, 7, .4 + i * .4, .72), "violet", "robe", -.02, ("gold", gold_hem), fold)
    P.add(cylinder((0, 21, 0), 13, 18, 1, top=8, sz=.7), "void", "robe")
    P.add(cloth((0, 41 + b, 0), 31, 7.5, 15.5, 1.0, 1.4, 3, .5 + i * .3, .98, lambda q: np.maximum(np.abs(q[..., 0]) - 5.6 + q[..., 1] * .03, -q[..., 2])), "red", "banner", .06,
          [("gold", lambda p: np.abs(np.abs(p[:, 0]) - 5.0 - (41 - p[:, 1]) * .0) < .8), ("bone", lambda p: (np.abs(p[:, 0]) < 2.6) & (np.abs(p[:, 1] - 24 - b + np.abs(p[:, 0]) * .8) < .9) | (np.abs(p[:, 0]) < .8) & (np.abs(p[:, 1] - 22 - b) < 6))])
    # Ribs and spine.
    P.add(ellipsoid((0, 49 + b, -.5), (11.5, 11, 7.6)), "void", "chest")
    P.add(capsule((0, 36 + b, -1), (0, 60 + b, -1), 2.2), "bone", "chest", -.06)
    for k, (y, r) in enumerate(((42, 9.0), (46, 11.0), (50, 12.4), (54, 12.8))):
        P.add(ring((0, y + b, 0), r, 1.25, 1, .7), "bone", f"rib{k % 2}", .04)
    P.add(capsule((0, 41 + b, 8.2), (0, 55 + b, 9.0), 1.7, 2.2), "bone", "sternum", .06)
    P.add(ball((0, 48 + b, 2), 4.2 + (1.4 if cast else 0)), "arcane", "heart", -.1)
    P.add(cloth((0, 61 + b, -4), 52, 10, 22, 1.0, 3.4, 6, i * .5, .6, lambda q: q[..., 2] + 1), "violet", "cloak", -.12, None, fold)
    P.add(ring((0, 41 + b, 0), 9.8, 1.7, 1, .74), "gold", "belt", 0, ("leather", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 2]) * 9)) < .25))
    for k in (-1, 1):
        for n, (x, y) in enumerate(((7.4, 37), (11, 35.4))):  # skulls at the belt
            P.add(ellipsoid((k * x, y + b, 7.4 - n * 1.6), (2.2, 2.4, 2.1)), "bone", f"trophy{k}{n}", .02,
                  ("void", lambda p, c=(k * x, y + b): (np.abs(np.abs(p[:, 0] - c[0]) - .9) < .55) & (np.abs(p[:, 1] - c[1] - .1) < .7)))
        P.add(ellipsoid((k * 14.6, 58.5 + b, -.5), (7.4, 5.2, 6.6)), "bone", f"pauldron{k}", -.02, ("gold", lambda p, y=54.6 + b: np.abs(p[:, 1] - y) < .9))
        for n in range(3):
            P.add(capsule((k * (12 + n * 3.6), 62 + b - n * .9, -1), (k * (14.5 + n * 5.2), 69 + b - n * 2.6, -2.5), 1.8, .4), "bone", f"spine{k}{n % 2}", .02)
        # Great arms: one with the bell-staff, one open; small arms folded over the heart.
        if k < 0:
            el, ha = V(-22, 46 + b, 2 + s), V(-23.5, 37 + b + (12 if cast else 0), 9 + s * 2)
        else:
            el, ha = V(22, 47 + b, 2 - s), V(25, 40 + b + (20 if cast else 0), 10 - s * 2)
        sh = V(k * 15, 57 + b, 0)
        P.add(capsule(sh, el, 2.6, 2.1), "bone", f"arm{k}", 0)
        P.add(ball(el, 2.9), "bone", f"arm{k}", .06)
        P.add(capsule(el, ha, 2.1, 1.7), "bone", f"arm{k}", .02)
        P.add(cloth(sh + V(k * 2.5, 1, 0), 15, 4.4, 7.4, .8, 2.2, 5, k + i * .3, 1), "violet", f"sleeve{k}", .02, None, fold)
        P.add(ellipsoid(ha, (2.6, 2.4, 2.5)), "bone", f"hand{k}", .08)
        for f in range(4):
            a = (f - 1.5) * .5
            if k > 0:
                tip = ha + (V(np.sin(a) * 4.6, 5.2, 2) if cast else V(np.sin(a) * 4 + 1, -4.6, 2.4))
                P.add(capsule(ha, tip, 1.0, .5), "bone", f"hand{k}", .1)
            else:
                P.add(capsule(ha + V(-1.5, f * 1.3 - 2, 2.2), ha + V(2.0, f * 1.3 - 2, 2.4), .9, .7), "bone", f"hand{k}{f % 2}", .08)
        P.add(capsule((k * 9, 52 + b, 6), (k * 9.4, 45 + b, 10.5), 1.4, 1.2), "bone", f"small{k}", .06)
        P.add(capsule((k * 9.4, 45 + b, 10.5), (k * 3.2, 46.5 + b, 12.4), 1.2, 1.0), "bone", f"small{k}", .08)
    ha = V(-23.5, 37 + b + (12 if cast else 0), 9 + s * 2)
    if cast:
        P.add(gem(V(25, 71 + b, 13), 4.2, 7, 5, 6), "arcane", "spell", -.12)
    top = ha + V(-1.0, 38 if not cast else 32, -2)
    P.add(capsule(V(ha[0] + .8, 1.2, ha[2] + 1), top, 1.15, 1.0), "wood", "pole", .02)
    P.add(capsule(top, top + V(8.5, 1.5, 1.5), 1.0, .8), "wood", "pole", .02)
    bell = top + V(8.0, -7.5, 1.6)
    P.add(capsule(bell + V(0, 8, 0), bell + V(0, 5, 0), .6), "iron", "chain", .1)
    P.add(union(ellipsoid(bell + V(0, 2.6, 0), (3.6, 4.0, 3.6)), cylinder(bell + V(0, -1.4, 0), 5.2, 2.8, .5, top=3.6), ring(bell + V(0, -4, 0), 5.0, 1.0)), "gold", "bell", -.02,
          ("void", lambda p, y=bell[1] - 1.4: (np.abs(np.sin(p[:, 0] * 1.4)) < .22) & (np.abs(p[:, 1] - y) < 1.3)))
    P.add(ball(bell + V(0, -5.8, 0), 1.7), "arcane", "clapper", -.1)
    # The skull and its crown of soul crystals.
    y = 71.5 + b
    P.add(ring((0, 62.5 + b, .5), 7.8, 3.0, 1, .85), "violet", "ruff", .04, None, fold)
    P.add(melt(1.5, ellipsoid((0, y, 0), (11.4, 10.0, 10.0)), box((0, y - 8.0 - (1.6 if cast else 0), 4.4), (6.0, 3.0, 4.8), 1.6)), "bone", "skull", .04)
    P.add(ring((0, y + 5.6, -.4), 11.0, 2.0, 1, .92), "gold", "crown", 0, ("red", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 2]) * 5)) < .16))
    for a, h in ((-75, 6), (-40, 9), (0, 12), (40, 9), (75, 6), (130, 6), (180, 8), (230, 6)):
        r = np.radians(a)
        base = V(10.6 * np.sin(r), y + 7.4, 9.6 * np.cos(r) - .4)
        P.add(turned(gem(base + V(0, h * .35, 0), 2.1, h * .65, h * .45, 5), base, "z", -np.sin(r) * 16), "arcane", f"crystal{int(a) % 2}", -.2)
    B, A = R["bone"], R["arcane"]
    lg = {"K": OUTLINE, "a": B[0], "b": B[1], "c": B[2], "d": B[3], "e": B[4], "v": A[0], "V": A[1], "W": A[2], "X": A[4]}
    face = ["..bKKKb......bKKKb..", ".bKKKKKKb..bKKKKKKb.", ".KKKKKKKKddKKKKKKKK.", ".KKvVWVKKddKKVWVvKK.",
            ".KKVWXWKKddKKWXWVKK.", ".bKKVWVKccKKKVWVKKb.", "..bKKKKccKKccKKKKb..", "..ccbbccKKKKccbbcc..",
            "...cddccKKKKccddc...", "....bcddccccddcb....", "....aKaKaKaKaKaKa...", "....KdKdKdKdKdKdK...",
            "....KeKeKeKeKeKeK...", "....KcKcKcKcKcKcK...", "....aKaKaKaKaKaKa...", "....bdbdbdbdbdbdb..."]
    side = ["..bKKKb..", ".bKKKKKKd", "bKKKKKKKd", "bKKVWVvKd", "bKKWXWVKd", ".bKKVWVKd", "..bKKKKcK", "ccccbbcKK", "bbccddccK", ".abcddcc.", "..aKaKaKa", "..KdKdKdK", "..KeKeKeK", "..KcKcKcK", "..aKaKaKa", "..bdbdbdb"]
    return P, seen(yaw, [Stamp(face, lg, (0, y, 0), -10, -2, {"skull"})], [Stamp(side, lg, (0, y, 0), 1, -1, {"skull"})])


def ember_colossus(anim, i, yaw):
    """The Ember Colossus: a walking forge of black rock with molten seams and a furnace for a heart."""
    P = Parts()
    up = anim == "windup"
    walk = anim == "move"
    ph = i * np.pi / 2
    s = np.sin(ph) if walk else 0.0
    b = [0, -1.0][i] if anim == "idle" else 1.3 * abs(np.cos(ph)) if walk else 1.8
    seam = lambda w, f=.36: (lambda p: np.abs(np.sin(p[:, 0] * f + 1.6 * np.sin(p[:, 1] * f * .9 + p[:, 2] * .2)) * np.cos(p[:, 2] * f * .8 + .9 * np.sin(p[:, 1] * f * 1.2))) < w)
    chip = lambda p: .1 * np.sign(np.sin(p[:, 0] * .55 + p[:, 1] * .35) * np.sin(p[:, 1] * .6 - p[:, 2] * .4))
    hot = .15 if up else .05
    rock = lambda f, a=1.0, size=2.6, seed=0.0: rough(f, a, size, seed)

    def stone(f, group, light=0.0, w=None, seed=0.0, a=1.0):
        P.add(rock(f, a, 2.6, seed), "ash", group, light, ("ember", seam(hot if w is None else w)), chip)

    for side, k in ((-1, 1), (1, -1)):
        step, lift = k * s * 6, max(0.0, -k * np.cos(ph)) * 3 if walk else 0.0
        stone(capsule((side * 11, 26 + b, 0), (side * 13, 14 + lift + b * .5, step * .5 + 1), 7.0, 6.2), f"thigh{side}", .04, seed=side)
        stone(cylinder((side * 13.4, 7 + lift, step), 7.8, 6.6, 1.6, top=6.2), f"shin{side}", .02, .06, 2 + side)
        for t in (-1, 0, 1):
            P.add(ellipsoid((side * 13.4 + t * 4.4, 2.4 + lift, step + 7.2), (2.4, 2.4, 3.0)), "stone", f"toe{side}{t % 2}", -.1)
    stone(melt(5, ellipsoid((0, 30 + b, 0), (14, 9, 10)), ellipsoid((0, 46 + b, -1), (22, 15.5, 14))), "torso", .03, .045 if not up else .14)
    stone(ellipsoid((0, 57 + b, -4), (20, 9, 12)), "back", .04, .05, 3)
    # The furnace: an iron-banded hole with the fire inside.
    c = V(0, 42 + b, 10.4)
    P.add(ellipsoid(c + V(0, 0, 1.4), (8.0, 7.8, 4.0)), "ember", "core", -.12 if not up else 0.0, None, lambda p: .5 * (1 - np.hypot(p[:, 0] - c[0], p[:, 1] - c[1]) / 7.5) - .12 + .08 * np.sin(p[:, 0] * 1.4 + i) * np.sin(p[:, 1] * 1.2 + i * 2))
    P.add(hoop(c + V(0, 0, 3.4), 8.6, 1.9), "iron", "door", .06, ("gold", lambda p: np.abs(np.sin(np.arctan2(p[:, 0], p[:, 1] - c[1]) * 4)) < .16))
    for x in (-3.4, 0, 3.4):
        P.add(capsule(c + V(x, -7.4, 4.0), c + V(x, 7.4, 4.0), .85), "iron", "grate", -.04)
    for side, k in ((-1, 1), (1, -1)):
        swing = k * s * -4
        sh = V(side * 27, 55 + b, 0)
        el, ha = (V(side * 36, 42 + b, 1 + swing * .5), V(side * 35, 22 + b, 7 + swing)) if not up else (V(side * 37, 66 + b, 2), V(side * 30, 82 + b, 6))
        stone(ellipsoid(sh, (11.5, 10.5, 11)), f"shoulder{side}", .05, .07, 5 + side)
        for n, (dx, dy, h) in enumerate(((-3, 7.5, 9), (3.2, 7.6, 11), (8, 4, 8))):
            P.add(turned(gem(sh + V(side * dx, dy, -1), 3.0, h, 4, 5), sh + V(side * dx, dy, -1), "z", -side * (6 + n * 14)), "ash", f"shard{side}{n % 2}", .1, ("ember", lambda p, y=sh[1] + dy + 1.0: p[:, 1] < y))
        stone(capsule(sh, el, 7.0, 6.4), f"arm{side}", .02, seed=1 + side)
        stone(capsule(el, ha, 7.0, 8.4), f"fore{side}", .04, .07 if not up else .2, 3 + side)
        d = unit(*(ha - el))
        P.add(lambda p, a=el + (ha - el) * .45, d=d: np.hypot(np.linalg.norm((p - a) - ((p - a) @ d)[..., None] * d, axis=-1) - 7.9, (p - a) @ d) - 1.7, "iron", f"cuff{side}", .04,
              ("gold", lambda p, a=el + (ha - el) * .45, d=d: np.abs((p - a) @ d) < .55))
        stone(box(ha + d * 7, (8.0, 7.0, 7.4), 3), f"fist{side}", .06, .08 if not up else .3, 7 + side, .7)
        for f in range(4):
            P.add(ellipsoid(ha + d * 11 + V((f - 1.5) * 3.9, 0, 5.4), (2.1, 2.5, 2.4)), "stone", f"knuckle{side}{f % 2}", -.08, ("ember", seam(.12, .5)) if up else None)
    # Head: sunk between the shoulders, horned, with a furnace grin.
    y, z = 64 + b, 8.5
    stone(melt(2, ellipsoid((0, y, z), (10.5, 9, 9)), box((0, y - 5, z + 3), (8.5, 4.2, 6.6), 2)), "head", .08, .035, 4, .6)
    P.add(box((0, y + 3.4, z + 7.8), (9.4, 1.9, 2.0), 1.0), "ash", "brow", .16)
    for side in (-1, 1):
        P.add(capsule((side * 8, y + 5, z - 1), (side * 17, y + 9, z), 4.0, 3.2), "bone", f"horn{side}", -.02, ("rust", lambda p: np.abs(p[:, 0] % 3.6 - 1.8) < .5))
        P.add(capsule((side * 17, y + 9, z), (side * 21, y + 20, z + 3), 3.2, .7), "bone", f"horn{side}", .04, ("rust", lambda p: (np.abs(p[:, 1] % 3.6 - 1.8) < .5) & (p[:, 1] < y + 15)))
    e = R["ember"]
    lg = {"K": OUTLINE, "a": R["ash"][1], "r": e[0], "o": e[1], "O": e[2], "y": e[3], "Y": e[4]}
    face = [".KKKK........KKKK.", "KKOyyKK....KKyyOKK", "KoyYYyKK..KKyYYyoK", "KKoOyyK....KyyOoKK",
            "..KKKK......KKKK..", "........KK........", ".......KKKK.......", ".KKKKKKKKKKKKKKKK.",
            ".KoOKOyOKyyKOyOKoK", ".KKyYKYYKYYKYYKyKK", ".KoOyOyyOyyOyyOoKK", "..KKKKKKKKKKKKKK.."]
    if up:
        face = face[:9] + [".KKyYYYYYYYYYYyKK."[:18], ".KoyYYYYYYYYYYyoK."[:18]] + face[9:]
    side = ["...KKKK.", "..KKyyOK", ".KKyYYyK", "..KyyOKK", "...KKK..", "........", ".......K", "..KKKKKK", ".KOKyOKy", ".KYKYYKY", ".KOyOyOy", "..KKKKKK"]
    return P, seen(yaw, [Stamp(face, lg, (0, y, z), -9, 1, {"head", "brow"})], [Stamp(side, lg, (0, y, z), 2, 3, {"head", "brow"})])


def nereth(anim, i, yaw):
    """Nereth, the Drowned Mirror: a porcelain mask under a crown of gilded coral, a gown that is the tide itself."""
    P = Parts()
    up = anim == "windup"
    ph = i * np.pi / 2
    s = np.sin(ph) if anim == "move" else 0.0
    b = 2 + ([0, -1.2][i] if anim == "idle" else 1.2 * np.cos(ph) if anim == "move" else 3.0)
    curl = lambda p: .13 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 8 + p[:, 1] * .22 + i * 1.1) - .02
    foam = lambda p: p[:, 1] < 6.0 + 2.4 * np.sin(p[:, 0] * .42 + i * 1.3) + 1.2 * np.sin(p[:, 0] * 1.1)
    P.add(cloth((s, 40 + b, 0), 40 + b - 1.5, 6.4, 24, 1.1, 2.0, 6, ph * .6 + i * .3, .74), "tide", "gown", .06, [("frost", foam)], curl)
    P.add(cylinder((0, 20, 0), 15, 17, 1, top=5, sz=.7), "tide", "gown", -.5)
    P.add(cloth((0, 41 + b, 0), 25, 6.4, 18, 1.0, 3.2, 5, 1 + ph * .5, .8, lambda q: 1.2 - np.abs(q[..., 0]) - q[..., 1] * -.16 - np.where(q[..., 2] > 0, 0, 99)), "azure", "overgown", .06, ("gold", lambda p: (np.abs(np.abs(p[:, 0]) - 2.2 - (41 + b - p[:, 1]) * .17) < .9) & (p[:, 2] > 0)), curl)
    # Tentacles that rise out of the tide.
    for k, (x, z, h, lean) in enumerate(((-19, 5, 15, -7), (19, 5, 17, 7), (-14, -7, 22, -9), (14, -7, 20, 9), (-24, -2, 9, -5), (24, -2, 10, 5))):
        w = np.sin(i * 1.57 + k * 1.3) * 1.8
        h = h * (1.5 if up else 1)
        a, m, t = V(x, 3, z), V(x + lean * .9 + w * .4, h * .6 + 2, z + 1), V(x + lean * .3 + w, h + 5, z + 2)
        P.add(union(capsule(a, m, 3.6, 2.3), capsule(m, t, 2.3, .8), capsule(t, t + V(-np.sign(x) * 2.6, 1.4, .4), .9, .5)), "violet", f"tentacle{k}", -.02,
              ("frost", lambda p, a=a, m=m: (np.abs((p[:, 1]) % 3.2 - 1.6) < .55) & (np.abs(p[:, 0] - (a[0] + (m[0] - a[0]) * np.clip((p[:, 1] - 3) / max(m[1] - 3, 1), 0, 1.6))) < .95) & (p[:, 2] > a[2])))
    # Bodice, collar and pearls.
    P.add(melt(2, ellipsoid((0, 43 + b, 0), (6.6, 6, 5)), ellipsoid((0, 52 + b, 0), (9.2, 8.0, 6.2))), "azure", "bodice", -.02, [("gold", lambda p: (np.abs(np.abs(p[:, 0]) - (p[:, 1] - 41 - b) * .42) < .7) & (p[:, 2] > 0)), ("frost", lambda p: (np.abs(p[:, 0]) < 1.1) & (np.abs((p[:, 1] - b) % 3.4 - 1.7) < .9) & (p[:, 2] > 0))])
    P.add(ring((0, 40.6 + b, 0), 6.6, 1.4, 1, .8), "gold", "belt", .02)
    P.add(gem((0, 40.4 + b, 6.4), 2.4, 3.2, 3.6, 4), "frost", "jewel", -.1)
    P.add(ellipsoid((0, 56.6 + b, .4), (8.6, 3.6, 5.8)), "marble", "neck", .02)
    P.add(capsule((0, 56 + b, 0), (0, 62 + b, 0), 2.8), "marble", "neck", -.02)
    for a in range(-4, 5):
        r = np.radians(a * 26)
        turn = np.array([[np.cos(r), -np.sin(r), 0], [np.sin(r), np.cos(r), 0], [0, 0, 1.]]).T @ np.array([[1, 0, 0], [0, .94, -.34], [0, .34, .94]]).T
        P.add(lambda p, r=r, turn=turn: slab([(-2.4, 0), (2.4, 0), (3.2, 7), (0, 12.5), (-3.2, 7)], 0, .7)((p - V(9.0 * np.sin(r), 55.5 + b, -5.5 + 1.5 * np.cos(r))) @ turn),
              "azure", f"fan{a % 2}", .06, ("gold", lambda p, r=r: np.abs((p[:, 0] - 9.0 * np.sin(r)) * np.cos(r) - (p[:, 1] - 55.5 - b) * np.sin(r)) < .6))
    for side in (-1, 1):
        k = side
        sh = V(k * 9.5, 55 + b, 0)
        el = V(k * 17, 48 + b + s * k, 3) if not up else V(k * 17, 58 + b, 3)
        ha = V(k * 21.5, 56 + b + s * k * 1.5, 9) if not up else V(k * 17.5, 72 + b, 7)
        P.add(capsule(sh, el, 2.7, 2.2), "marble", f"arm{k}", .04)
        P.add(capsule(el, ha, 2.2, 1.7), "marble", f"arm{k}", .06)
        P.add(cloth(sh + V(k * 1.2, 2.4, 0), 9, 3.2, 6.6, .8, 1.6, 5, i * .7 + k, 1), "azure", f"puff{k}", .06, ("gold", lambda p, y=sh[1] - 5.0: p[:, 1] < y), curl)
        for t in (.5, .72):
            q, d = el + (ha - el) * t, unit(*(ha - el))
            P.add(lambda p, q=q, d=d: np.hypot(np.linalg.norm((p - q) - ((p - q) @ d)[..., None] * d, axis=-1) - 2.2, (p - q) @ d) - .75, "gold", f"bangle{k}", .04)
        P.add(ellipsoid(ha, (2.1, 2.2, 2.0)), "marble", f"hand{k}", .08)
        for f in range(4):
            P.add(capsule(ha, ha + V((f - 1.5) * 1.7 + k * 1.2, 5.0 - abs(f - 1.5) * .8, 1.4), .95, .5), "marble", f"hand{k}", .1)
        orb = ha + V(k * 1.5, 10 + (3 if up else 0), 3)
        r = 4.4 if up else 2.8
        P.add(ball(orb, r), "frost", f"orb{k}", -.18, None, lambda p, o=orb: .16 * np.sin(p[:, 0] * 1.6 + p[:, 1] * 1.1 + i * 2))
        for n in range(3):  # drops around it
            t = n * 2.1 + i * .8
            P.add(ball(orb + V(np.cos(t) * (r + 2.2), np.sin(t) * 1.6, np.sin(t) * (r + 2.2)), .9), "frost", f"drop{k}{n}", -.1)
    # The mask, the hair adrift and the crown.
    y = 70 + b
    for n, (x, dy, dx, ln, r) in enumerate(((-7, 2, -9, 30, 4.0), (7, 2, 9, 30, 4.0), (-3.4, 0, -4, 38, 4.4), (3.4, 0, 4, 38, 4.4), (0, 1, 0, 41, 4.6), (-8.4, 3, -14, 21, 3.4), (8.4, 3, 14, 21, 3.4))):
        w = 2.2 * np.sin(i * 1.57 + n)
        a, m, t = V(x, y + dy, -4.5), V(x + dx * .75 + w * .4, y - ln * .5, -8), V(x + dx * .7 + w, y - ln, -8.5)
        P.add(union(capsule(a, m, r, r * .8), capsule(m, t, r * .8, 1.0)), "tide", f"hair{n % 3}", .0, None, lambda p: .1 * np.sin(p[:, 0] * 1.5 + p[:, 1] * .2))
    P.add(ellipsoid((0, y + 1, -1.6), (10.8, 10.4, 9.8)), "tide", "hair0", .02, None, lambda p: .1 * np.sin(p[:, 0] * 1.5))
    P.add(melt(2, ellipsoid((0, y + .4, 1.4), (9.2, 8.8, 8.4)), ellipsoid((0, y - 6.2, 3.8), (4.8, 4.0, 5.0))), "white", "mask", .02)
    P.add(ring((0, y + 6.4, -.2), 10.2, 1.5, 1, .95), "gold", "crown", .04)
    P.add(gem((0, y + 7.4, 10.0), 2.6, 4.4, 3.2, 4), "frost", "gem", -.1)
    for k in (-1, 1):
        for a, b1, t, r in (((8.6, 7, 1), (13, 13, 1), (12, 20, 2), 1.8), ((13, 13, 1), (17.5, 15, 1), (19.5, 19.5, 2), 1.3), ((4.4, 8, 6), (6, 14, 6), (4.6, 21, 6), 1.6), ((6, 14, 6), (9, 16.5, 6), (9.4, 20, 6), 1.1)):
            q = lambda v: V(k * v[0], y + v[1], v[2] - 1)
            P.add(union(capsule(q(a), q(b1), r, r * .85), capsule(q(b1), q(t), r * .85, r * .4)), "gold", f"coral{k}{int(a[2]) % 2}", .02)
            P.add(ball(q(t), 1.2), "red", f"coral{k}{int(a[2]) % 2}", .18)
    f, m = R["frost"], R["white"]
    lg = {"K": OUTLINE, "a": m[0], "b": m[1], "c": m[2], "g": R["gold"][3], "G": R["gold"][1], "f": f[1], "F": f[2], "w": f[4], "t": R["tide"][1], "r": R["blood"][2]}
    face = ["..GG........GG..", ".G.gKKK..KKKg.G.", "..KKKKKK..KKKKKK", ".KKfFwFK..KFwFfK",
            ".gKKFfK....KfFKK", "..gGKK......KKGg", "...f...bb...f...", "...F...bb...F...",
            "...f..a..a..f...", "......KrrK......", ".......KK.......", "...F........F..."]
    side = ["...GG..", "..KKKg.", ".KKKKKK", ".KKFwFK", "..KfFKK", "...KKg.", "...f..b", "...F..b", "...f...", ".....Kr", ".....KK", "...F..."]
    return P, seen(yaw, [Stamp(face, lg, (0, y, 1.4), -8, 0, {"mask"})], [Stamp(side, lg, (0, y, 1.4), 1, 2, {"mask"})])


ASSETS = [
    Asset("bone_herald", "sprites/bosses", (76, 110), bone_herald, foot=11, anims=[("idle", 2, 1.8), ("move", 4, 5.0), ("windup", 1, 8.333)], views=FACING),
    Asset("ember_colossus", "sprites/bosses", (104, 114), ember_colossus, foot=9, anims=[("idle", 2, 1.6), ("move", 4, 4.0), ("windup", 1, 10.0)], views=FACING),
    Asset("nereth", "sprites/bosses", (76, 114), nereth, foot=11, anims=[("idle", 2, 1.8), ("move", 4, 4.0), ("windup", 1, 8.333)], views=FACING),
]
