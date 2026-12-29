"""The ordinary monsters (the skeleton has its own module)."""
import numpy as np

from asset import FACING, Asset
from kit import Body, body
from sculpt import (OUTLINE, RAMPS, Stamp, V, above, ball, below, box, capsule, carve, cloth, disc, ellipsoid, gem, meet,
                    melt, moved, ring, rough, slab, turned, union, unit)

R = RAMPS


def seen(yaw, front, side=None):
    """The stamps of this view: a face from the front, a profile from the side, none from behind."""
    return front if yaw == 0 else (side or []) if yaw == 90 else []


# ---------------------------------------------------------------- slime

def slime(anim, i, yaw):
    """A lump of living acid with half-digested bones inside; it moves in hops."""
    b = Body()
    q = [0.0, -.16, .06, .2][i] if anim == "move" else [0.0, -.07][i]  # squash (-) and stretch (+)
    hop = [0, 0, 3.0, 2.2][i] if anim == "move" else 0
    w, h = 1 - q * .75, 1 + q
    tall = 17.5 * h
    P = lambda x, y, z=0.0: V(x * w, y * h + hop, z * w)
    drip = lambda p: (np.sin(p[:, 0] * .9 + p[:, 2] * .5) > .55) & (p[:, 1] < hop + 5.5 * h)
    shine = lambda p: .16 * np.clip((p[:, 1] - hop) / tall, 0, 1) - .1
    mass = melt(4.0, ellipsoid(P(0, 6.2), (12.6 * w, 7.0 * h, 10.5 * w)), ellipsoid(P(.6, 11.2, -.6), (8.6 * w, 7.4 * h, 7.8 * w)),
                *[ball(P(9.8 * np.sin(a), 2.0, 8.6 * np.cos(a)), 3.0) for a in np.arange(7) * .9 + .3])
    b.add(above(mass, hop - .2), "slime", "body", -.02, None, shine)
    for x, y, z, r in ((-8.2, 9, 6.2, 1.5), (7.4, 11.5, 5.6, 1.1), (9.6, 6.4, 6, 1.4), (-3.6, 17.2, 2.2, 1.2), (3, 15.6, -7, 1.5), (-6, 8, -8, 1.8), (6, 6, -9, 1.3)):
        b.add(ball(P(x, y, z), r), "slime", "body", .24)
    # A bone and an old coin stuck in the jelly.
    b.add(capsule(P(5.2, 5.0, 9.4), P(9.4, 9.0, 5.6), .8), "bone", "bone", .04)
    b.add(ball(P(9.8, 9.7, 5.2), 1.25), "bone", "bone", .08)
    b.add(capsule(P(-9.6, 5.6, 2.8), P(-7.2, 3.4, 8), .8), "bone", "bone", .02)
    s = R["slime"]
    lg = {"K": OUTLINE, "a": s[0], "b": s[1], "e": s[4], "w": R["white"][4], "t": R["bone"][3]}
    face = ["..bb......bb..", ".bKKb....bKKb.", ".KKwKa..aKwKK.", ".aKKKa..aKKKa.", "..aKa....aKa..", "..............", "..KKaaaaaaKK..", "...KtKKKKtK...", "....KaKKaK....", ".....bbbb....."]
    side = ["..bbb.", ".bKKKb", ".KKwKa", ".aKKKa", "..aKa.", "......", "..aKKK", "...KtK", "....KK"]
    if q < -.1:
        face, side = face[:3] + face[5:], side[:3] + side[5:]
    return b.parts, seen(yaw, [Stamp(face, lg, P(0, 12.2, 0), -7, 0, {"body"})], [Stamp(side, lg, P(0, 12.2, 0), 3, 1, {"body"})])


# ---------------------------------------------------------------- bat

def bat(anim, i, yaw):
    """A cave bat the size of a cat: fur, big ears, wings on long fingers."""
    b = Body()
    flap = [26, 2, -30, -6][i] if anim == "move" else [16, -14][i]
    y = 15.5 - flap * .055
    c = V(0, y, 0)
    fuzz = lambda p: .1 * np.sin(p[:, 0] * 2.1 + p[:, 1] * 1.3) * np.sin(p[:, 1] * 1.9 + p[:, 2])
    b.add(melt(1.5, ellipsoid(c + V(0, -1.6, -.6), (4.3, 5.0, 4.0)), ellipsoid(c + V(0, 2.8, 1.4), (4.5, 4.0, 4.2))), "fur", "body", .0, None, fuzz)
    b.add(ellipsoid(c + V(0, -1.8, 2.0), (2.6, 3.2, 1.7)), "sand", "belly", -.12, None, fuzz)
    b.add(ellipsoid(c + V(0, 1.8, 5.0), (1.9, 1.4, 1.5)), "sand", "snout", .02)
    for k in (-1, 1):
        ear = slab([(-1.9, 0), (1.9, 0), (1.0, 4.0), (.1, 6.4), (-1.5, 3.6)], 0, .55)
        m = turned(moved(ear, k * 2.9, y + 5.0, .6), (k * 2.9, y + 5.0, .6), "z", -k * 20)
        b.add(m, "fur", f"ear{k}", .02)
        inner = slab([(-1, .6), (1, .6), (.3, 3.8)], 0, .55)
        b.add(turned(moved(inner, k * 2.9, y + 5.2, 1.0), (k * 2.9, y + 5.0, .6), "z", -k * 20), "wing", f"ear{k}", .1)
        # The wing: an arm, three fingers and the skin between them, all turned by the flap.
        sh = c + V(k * 3.0, 1.4, -.8)
        W = lambda x, h, z=0.0: V(k * x, h, z)
        skin = slab([(k * x, h) for x, h in ((0, 1.2), (5.5, 5.2), (10.5, 6.4), (16.5, 3.8), (14.2, 1.4), (13.6, -2.6), (10.6, -.6), (8.4, -5.2), (5.6, -2.4), (2.4, -5.4), (0, -3.4))], 0, .45)
        parts = [(skin, "wing", "skin", -.04, None)]
        for a, e in (((0, 1.2), (5.5, 5.2)), ((5.5, 5.2), (10.5, 6.4))):
            parts.append((capsule(W(*a, .4), W(*e, .4), 1.0, .8), "fur", "arm", .04, None))
        for e in ((16.5, 3.8), (13.6, -2.6), (8.4, -5.2)):
            parts.append((capsule(W(10.3 if e[0] > 9 else 5.5, 6.2 if e[0] > 9 else 5.0, .4), W(*e, .4), .55, .3), "wing", "finger", -.24, None))
        parts.append((capsule(W(10.5, 6.2, .4), W(10.0, 8.6, .8), .7, .25), "bone", "claw", .06, None))
        for f, ramp, g, light, vein in parts:
            f = moved(f, *sh)
            f = turned(turned(f, sh, "z", k * flap), sh, "y", k * (14 if yaw != 90 else 46))
            b.add(f, ramp, f"{g}{k}", light, vein)
        b.add(capsule(c + V(k * 1.6, -6, .4), c + V(k * 1.8, -8.4, 1.0), .8, .4), "sand", f"foot{k}", -.05)
    lg = {"K": OUTLINE, "r": R["blood"][2], "R": R["blood"][3], "w": R["bone"][4], "o": R["ember"][3], "p": R["red"][2]}
    face = ["rR....Rr", "KoR..RoK", ".KK..KK.", "...KK...", "..pKKp..", "..wKKw..", "..w..w.."]
    side = ["RR..", "oRK.", "KK..", "..KK", ".wKw", ".w.w"]
    return b.parts, seen(yaw, [Stamp(face, lg, c + V(0, 4.2, 0), -4, 0, {"body", "snout"})], [Stamp(side, lg, c + V(0, 4.2, 0), 2, 1, {"body", "snout"})])


# ---------------------------------------------------------------- imp

def imp(anim, i, yaw):
    """A furnace imp that runs at you and blows up: `primed` swells and glows."""
    primed = anim == "primed"
    b = body("move" if anim == "move" else "idle", i, yaw, stride=3.4)
    fat = [1.1, 1.24][i] if primed else 1.0
    y = 9.6 + b.b
    skin, hot = ("ember", "ember") if primed and i else ("clay", "ember")
    lit = -.12 if primed and i else .06
    crack = lambda p: (np.abs(np.sin(p[:, 0] * .8 + np.sin(p[:, 1] * 1.1) * .9)) < (.28 if primed else .13)) & (p[:, 1] < y + 1) & (p[:, 2] > 0)
    for side, k in ((-1, 1), (1, -1)):
        step = k * b.s * 3.2
        lift = max(0.0, -k * np.cos(b.phase)) * 1.6 if b.walk else 0.0
        b.add(capsule((side * 3.0, 6.0 + b.b, 0), (side * 3.6, 2.2 + lift, step), 1.8, 1.4), skin, f"leg{side}", lit - .08)
        b.add(ellipsoid((side * 3.8, 1.3 + lift, step + 1.0), (1.9, 1.3, 2.7)), "ash", f"foot{side}", .06)
    b.add(ellipsoid((0, y, 0), (6.6 * fat, 6.0 * fat, 5.8 * fat)), skin, "body", lit, (hot, crack))
    b.add(ellipsoid((0, y - 1.2, 3.4 * fat), (3.8 * fat, 3.6 * fat, 3.0 * fat)), "gold" if not primed else "ember", "belly", .02 if not primed else -.05, None if primed else ("clay", lambda p: np.abs((p[:, 1] - y) % 1.9 - .9) < .3))
    hy = y + 9.4 * (1 + (fat - 1) * .5)
    b.add(ellipsoid((0, hy, .4), (7.2, 5.9, 6.0)), skin, "head", lit + .02)
    for side, k in ((-1, 1), (1, -1)):
        swing = b.s * 2.0 * k
        up = 5.0 if primed else 0.0
        sh, ha = V(side * 5.6 * fat, y + 2.6, 0), V(side * (8.8 * fat + .4), y - 2.2 + up * 1.6, 2.4 - swing)
        el = (sh + ha) / 2 + V(side * 1.2, -.6, -1)
        b.add(capsule(sh, el, 1.5, 1.3), skin, f"arm{side}", lit)
        b.add(capsule(el, ha, 1.3, 1.2), skin, f"arm{side}", lit)
        for c in (-1, 0, 1):
            b.add(capsule(ha + V(c * .9, 0, .6), ha + V(c * 1.3 + side * .4, -2.1 if not primed else 2.0, 1.6), .7, .3), "ash", f"claw{side}", .16)
        b.add(capsule((side * 4.6, hy + 3.4, .2), (side * 7.4, hy + 6.4, .8), 1.7, 1.2), "bone", f"horn{side}", -.04)
        b.add(capsule((side * 7.4, hy + 6.4, .8), (side * 6.9, hy + 10.2, 2.0), 1.2, .35), "bone", f"horn{side}", .04)
        ear = slab([(0, -1.4), (0, 1.6), (side * 5.0, 2.8)] if side > 0 else [(0, 1.6), (0, -1.4), (side * 5.0, 2.8)], 0, .6)
        b.add(moved(ear, side * 6.2, hy, -.6), skin, f"ear{side}", lit + .02)
        wing = slab([(side * x, h) for x, h in ((0, 0), (3.4, 4.6), (7.2, 6.2), (6.8, 2.4), (5.0, 2.0), (4.6, -1.2), (2.6, .2), (.6, -2.6))], 0, .5)
        b.add(turned(moved(wing, side * 3.2, y + 2.4, -5.2 * fat), (side * 3.2, y + 2, -5), "y", side * 18), "wing", f"wing{side}", -.02)
    b.add(capsule((0, y - 3, -5), (2.6 + b.s, y - 5.6, -9), 1.0, .7), skin, "tail", lit)
    b.add(capsule((2.6 + b.s, y - 5.6, -9), (5.4 + b.s * 1.6, y - .6, -10.6), .7, .5), skin, "tail", lit)
    b.add(gem((5.8 + b.s * 1.6, y + .8, -10.8), 1.7, 2.6, 1.6, 4), "ash", "spade", .15)
    if primed:
        b.add(gem((0, hy + 6.4, .4), 2.0 + i, 5.2 + 2 * i, 1.5, 6), "ember", "flame", -.1)
    e = R["ember"]
    lg = {"K": OUTLINE, "y": e[3], "Y": e[4], "o": e[2], "t": R["bone"][4], "b": R["clay"][0]}
    face = ["KK........KK", "bKKK....KKKb", "KYyKb..bKyYK", "bKyK....KyKb", ".bb......bb.", ".....bb.....", "KtKtKttKtKtK", ".KKtKKKKtKK.", "..KooooooK..", "...KKKKKK..."]
    side = ["..KKK.", ".bKKKb", ".KYyK.", "..KyK.", "......", ".....b", "KtKtKt", ".KKtKK", "..Kooo", "...KKK"]
    return b.parts, seen(yaw, [Stamp(face, lg, (0, hy + 1.8, .4), -6, 1, {"head"})], [Stamp(side, lg, (0, hy + 1.8, .4), 1, 2, {"head"})])


# ---------------------------------------------------------------- caster

def caster(anim, i, yaw):
    """A crypt acolyte: a skull in a deep hood, a robe of rags and a staff with a caged soul."""
    b = body(anim, i, yaw, tall=1.12)
    b.reach = 3.0
    b.robe("violet", None, 6.6, tear=1.7, length=12.6, light=-.06, vein=("gold", lambda p: (np.abs(np.abs(p[:, 0]) - 1.5) < .42) & (p[:, 2] > 0)))
    b.torso("violet", light=-.04, vein=("bone", lambda p: (np.abs(p[:, 0]) < 2.2) & (np.abs((p[:, 1] - b.y(12.4)) % 1.9 - .9) < .42) & (p[:, 2] > 1)))
    b.belt("leather", "bone")
    b.cape("violet", 16.0, 6.8, tear=2.2, light=-.12)
    b.arms("violet", "violet", hand="bone", cuff="gold", thick=1.8, light=-.04)
    for k in (-1, 1):  # loose sleeves
        h, e = b.arms_at[k], V(0, -3.4, -1.4)
        b.add(capsule(h + V(0, .6, -1.2), h + e, 1.7, 1.2), "violet", f"sleeve{k}", -.12)
    b.head("bone", (5.0, 5.0, 4.8), y=24.2)
    b.hood("violet", "gold", light=-.03, point=3.0)
    b.add(ellipsoid(b.H(0, -.6, 1.2), (4.9, 4.4, 4.2)), "bone", "skull", .02)
    b.collar("violet", 3.2, 1.6, light=-.02)
    top = b.staff(up=15.5, down=12)
    for a in (0, 90):
        b.add(turned(carve(ellipsoid(top + V(0, 2.4, 0), (3.0, 3.6, 3.0)), ellipsoid(top + V(0, 2.4, 0), (2.3, 2.9, 2.3)), box(top + V(3, 2.4, 0), (2.4, 9, 9)), box(top + V(-3, 2.4, 0), (2.4, 9, 9))), top, "y", a + 45), "bone", "cage", .06)
    b.add(ball(top + V(0, 2.3, 0), 1.9 + .3 * (i % 2)), "arcane", "soul", -.08)
    b.add(gem(top + V(0, 6.2, 0), 1.0, 2.0, 1.0, 4), "bone", "cage", .1)
    B, A = R["bone"], R["arcane"]
    lg = {"K": OUTLINE, "a": B[0], "b": B[1], "c": B[2], "d": B[3], "e": B[4], "v": A[1], "V": A[3]}
    face = [".cdeedc.", "dKKddKKd", "KKvKKvKK", "KvVKKVvK", "cKKddKKc", ".cdKKdc.", ".KdKdKd.", ".KcKcKc."]
    side = [".deed.", "ddKKKd", "cKKvKd", "cKvVKd", "ccKKcK", ".cddd.", ".KdKdK", "..cKc."]
    return b.parts, b.stamps + seen(yaw, [Stamp(face, lg, tuple(b.H(0, 1.0, 0)), -4, 0, {"skull", "head", "collar", "hood"})], [Stamp(side, lg, tuple(b.H(0, 1.0, 0)), 0, 2, {"skull", "head"})])


# ---------------------------------------------------------------- siren

def siren(anim, i, yaw):
    """A drowned singer who never touches the floor: hair adrift, a gown that ends in water."""
    b = body("idle", 0, yaw, tall=1.08)
    sway = np.sin(i * np.pi / 2) if anim == "move" else [0.0, .5][i]
    b.b = 2.6 + .7 * np.cos(i * np.pi / 2)
    b.arms_at = {}
    wave = lambda p: .12 * np.sin(p[:, 1] * 1.3 + p[:, 0] * .8 + i * 1.5)
    skirt = cloth((0, b.y(12.0), 0), 12.0, 3.2, 6.6, .8, 1.9, 5, i * 1.57, .85)
    bend = lambda f: (lambda p: f(p - np.stack([sway * 1.2 * np.clip((10 - p[..., 1]) / 10, 0, 1.2), np.zeros(p.shape[:-1]), np.zeros(p.shape[:-1])], -1)) * .9)
    b.add(bend(skirt), "tide", "gown", .06, ("frost", lambda p: p[:, 1] < 3.0 + .8 * np.sin(p[:, 0] * 1.1 + i * 1.57)), wave)
    b.add(bend(cloth((0, b.y(12.2), 0), 6.4, 3.4, 6.0, .7, 1.4, 7, 1 + i, .85)), "drowned", "overskirt", .04, None, wave)
    b.torso("drowned", ("tide", lambda p: (np.abs(np.abs(p[:, 0]) - .4 - (p[:, 1] - b.y(12)) * .5) < .5) & (p[:, 2] > 0)), chest=3.9, wide=3.1, light=.04)
    b.belt("gold", "frost", r=3.1, y=11.8)
    for side in (-1, 1):
        sh = b.at(side * 3.9, 17.6)
        el = b.at(side * 7.0, 15.8 + sway * side, 1.4)
        ha = b.at(side * 8.6, 19.6 + sway * side * .8, 3.2)
        b.add(capsule(sh, el, 1.2, 1.0), "drowned", f"arm{side}", .24)
        b.add(capsule(el, ha, 1.0, .85), "drowned", f"arm{side}", .26)
        b.add(ball(ha, 1.2), "drowned", f"hand{side}", .28)
        b.add(ring(ha + (el - ha) * .3, 1.0, .45), "gold", f"bangle{side}", .05)
        for f in (-1, 0, 1):
            b.add(capsule(ha, ha + V(side * .4 + f * .9, 2.1, .6), .5, .3), "drowned", f"hand{side}", .2)
    b.head("drowned", (4.9, 5.0, 4.7), y=24.4)
    b.parts[-1].light = .28
    b.hair("tide", 2.0, .98, light=-.02)
    drift = lambda k: sway * 1.6 * k
    b.spikes("tide", [((-4.4, 1, -1.5), (-8.2 + drift(1), -5.5, -2), 2.2), ((4.4, 1, -1.5), (8.4 + drift(1), -4.5, -2), 2.2), ((-3, 3.4, -3), (-8 + drift(1.3), 4.4, -6), 2.0),
                      ((-2.6, -2, -4.2), (-5 + drift(1.4), -13, -5), 2.5), ((2.6, -2, -4.2), (5 + drift(1.4), -12, -5), 2.5), ((0, -2, -4.6), (drift(1.5), -15, -6), 2.6), ((3, 3.4, -3), (7.4 + drift(1.2), 5.2, -6), 1.9)], light=-.02)
    for x, h in ((-3.6, 1.6), (0, 2.6), (3.6, 1.6)):  # a crown of coral
        b.add(capsule(b.H(x, 4.4, 2.8 - abs(x) * .3), b.H(x * 1.25, 6.6 + h, 2.6), .8, .4), "red", f"coral{int(x) % 2}", .14)
    b.add(ring(b.H(0, 3.6, -.4), 5.6, .6), "gold", "crown", .06)
    d, f = R["drowned"], R["frost"]
    lg = {"K": OUTLINE, "b": d[1], "c": d[2], "d": d[3], "e": d[4], "f": f[2], "F": f[3], "m": R["tide"][0]}
    face = [".deeeed.", "dKKeeKKd", "KFfeefFK", "dFfeefFd", "cbeeeebc", ".dcKKcd.", "..cKKc.."]
    side = [".eeed.", "eeKKKd", "deKFfd", "deeFfd", "cdeeed", ".cdcKK", "..ccK."]
    stamps = seen(yaw, [Stamp(face, lg, tuple(b.H(0, 0)), -4, -1, {"head"})], [Stamp(side, lg, tuple(b.H(0, 0)), 0, 0, {"head"})])
    return b.parts, stamps


# ---------------------------------------------------------------- thrall

def thrall(anim, i, yaw):
    """A drowned sailor that keeps on hauling: bloated, green, weeds on its shoulders and an anchor chain."""
    b = body(anim, i, yaw, tall=1.16, stride=3.4)
    rot = lambda p: .1 * np.sin(p[:, 0] * 1.4 + 1) * np.sin(p[:, 1] * 1.1 + p[:, 2])
    b.legs("tide", "drowned", thick=2.1, wide=2.9, boot_top=2.4, light=.06)
    b.skirt("tide", 5.0, r0=4.6, r1=6.0, tear=1.6, folds=7, light=.02, sz=.85)
    b.add(ellipsoid(b.at(0, 14.6, -.2), (6.4, 5.6, 4.6)), "drowned", "chest", 0, ("tide", lambda p: (np.abs((p[:, 1] - b.y(14)) % 2.4 - 1.2) < .42) & (p[:, 0] > -1) | (p[:, 0] > 2.6)), rot)
    b.add(ellipsoid(b.at(-1.8, 12.4, 3.4), (2.4, 2.1, 1.6)), "red", "wound", -.1, ("bone", lambda p: np.abs((p[:, 0] + 1.8) % 1.7 - .85) < .3))
    b.belt("leather", "rust", r=4.7)
    for side in (-1, 1):
        fwd = b.s * side * 1.8
        sh = b.at(side * 6.0, 17.4)
        el = b.at(side * 8.2, 13.2, 1.0)
        ha = b.at(side * 8.0, 9.4 + (3.4 if side < 0 else 0), 4.8 + fwd)
        b.add(capsule(sh, el, 2.4, 2.0), "drowned", f"arm{side}", .02, None, rot)
        b.add(capsule(el, ha, 2.0, 2.2), "drowned", f"arm{side}", .04, None, rot)
        b.add(ellipsoid(ha, (2.4, 2.2, 2.4)), "drowned", f"hand{side}", .1)
        for f in (-1, 0, 1):
            b.add(capsule(ha + V(f * 1.2, -.6, 1), ha + V(f * 1.5, -2.6, 1.8), .8, .4), "bone", f"nail{side}", -.05)
        b.arms_at[side] = ha
    b.head("drowned", (5.4, 5.2, 5.0), y=23.0)
    b.add(ellipsoid(b.H(0, -3.6, 2.2), (4.2, 2.2, 3.4)), "drowned", "head", .02)
    # Weeds over the head and shoulders, barnacles, and the chain over one shoulder.
    for k, (x, z, dx, ln) in enumerate(((-4.4, 1.6, -1.4, 7), (-2.2, 3.4, -.8, 3.4), (1.4, 3.6, .2, 2.8), (3.8, 2.4, 1.4, 5.6), (-3, -3.4, -1, 9), (.2, -4.2, 0, 11), (3.2, -3.2, 1, 9))):
        b.add(capsule(b.H(x * .8, 4.0, z * .8), b.H(x + dx, 4.4 - ln, z * 1.45), 1.7, .6), "leaf", f"weed{k % 3}", -.06)
    b.add(ellipsoid(b.H(0, 3.0, -.4), (5.7, 3.4, 5.4)), "leaf", "weed0", -.1)
    for x, y, z in ((5.6, 19.0, 1.6), (7.2, 17.6, 1.8), (6.0, 18.6, -2)):
        b.add(ellipsoid(b.at(x, y, z), (1.6, 1.5, 1.5)), "bone", "barnacle", -.12, ("ash", lambda p, c=b.at(x, y, z): np.hypot(p[:, 0] - c[0], p[:, 1] - c[1] - .4) < .55))
    for k in range(7):
        a = k / 6
        b.add(turned(ring(b.at(-5.6 + 10.6 * a, 18.4 - 7.6 * a + np.sin(a * 3.1) * -1.0, 3.8 + 1.2 * np.sin(a * 3.1)), 1.0, .5, 1, .7), b.at(-5.6 + 10.6 * a, 18.4 - 7.6 * a, 4), "x", 90 * (k % 2)), "rust", f"chain{k % 2}", .04)
    d, g = R["drowned"], R["poison"]
    lg = {"K": OUTLINE, "a": d[0], "b": d[1], "c": d[2], "d": d[3], "e": d[4], "g": g[2], "G": g[3], "t": R["bone"][3]}
    face = [".cddddddc.", "aKKKddKKKa", "KKgKddKgKK", "aKGKccKGKa", "bbKKbbKKbb", ".cdcaacdc.", ".KtKKKtKKb", ".bKKtKKtb.", "..cddddc.."]
    side = [".cddd.", "ddKKKd", "cKKgKd", "cbKGKd", "ccbKKb", "ccdddK", ".KtKtK", "..KKKb", ".cddc."]
    return b.parts, seen(yaw, [Stamp(face, lg, tuple(b.H(0, 0)), -5, 0, {"head"})], [Stamp(side, lg, tuple(b.H(0, 0)), 0, 1, {"head"})])


# ---------------------------------------------------------------- brute

def brute(anim, i, yaw):
    """A mountain of ash-stained fur that charges head first: tusks, iron fists, embers in its belly."""
    b = body(anim, i, yaw, tall=1.3, stride=4.2)
    lurch = 2.4
    hair = lambda p: .13 * np.sin(p[:, 0] * 1.7 + 2 * np.sin(p[:, 1] * .7)) * np.sin(p[:, 1] * 1.5 + p[:, 2] * .8)
    b.legs("fur", "ash", thick=2.8, wide=4.2, boot_top=2.6, light=.04)
    y = b.y(13.6)
    b.add(melt(3.0, ellipsoid((0, y, 0), (9.4, 8.4, 7.0)), ellipsoid((0, y + 5.6, 1.6), (10.4, 6.6, 7.2))), "fur", "body", .03, None, hair)
    b.add(ellipsoid((0, y - 1.0, 4.4), (5.6, 5.6, 3.6)), "clay", "belly", -.02, ("ember", lambda p: (np.abs(np.sin(p[:, 0] * .75 + np.sin(p[:, 1] * .9))) < .15)))
    b.skirt("leather", 5.4, r0=7.2, r1=8.0, y=7.4, tear=1.6, folds=6, light=.02, sz=.85)
    b.belt("leather", "iron", y=7.6, r=7.6, light=.08)
    for side in (-1, 1):
        fwd = b.s * side * 2.6
        sh, el = V(side * 10.2, y + 6.2, .8), V(side * 13.6, y - .6, 1.2 + fwd * .4)
        ha = V(side * 12.6, y - 6.6, 4.6 + fwd)
        b.add(ellipsoid(sh, (4.8, 4.6, 4.8)), "fur", f"shoulder{side}", .05, None, hair)
        b.add(capsule(sh, el, 3.8, 3.3), "fur", f"arm{side}", .02, None, hair)
        b.add(capsule(el, ha, 3.4, 3.0), "clay", f"fore{side}", .02)
        b.add(capsule(el + (ha - el) * .35, el + (ha - el) * .85, 3.7), "iron", f"cuff{side}", .02, ("gold", lambda p, c=el + (ha - el) * .6: np.abs(p[:, 1] - c[1]) < .5))
        b.add(ellipsoid(ha + V(0, -1.4, .4), (3.7, 3.3, 3.7)), "clay", f"fist{side}", .04)
        for f in (-1, 0, 1):
            b.add(ellipsoid(ha + V(f * 2.0, -2.4, 3.2), (1.15, 1.3, 1.0)), "clay", f"knuckle{side}{f % 2}", .12)
            b.add(capsule(V(side * (8.6 + f * 1.6), y + 10.0, -1 + f), V(side * (10.6 + f * 2.4), y + 13.6 - abs(f), -2 + f), 1.2, .3), "bone", f"spike{side}{f % 2}", -.02)
    hy, hz = y + 8.2, 6.4 + lurch
    b.add(ellipsoid((0, hy, hz), (6.2, 5.6, 5.0)), "fur", "head", .05, None, hair)
    b.add(ellipsoid((0, hy - 2.4, hz + 2.6), (4.8, 3.2, 3.4)), "clay", "jaw", .05)
    for side in (-1, 1):
        b.add(capsule((side * 5.0, hy + 3.4, hz - .8), (side * 9.6, hy + 5.0, hz + .8), 1.9, 1.4), "bone", f"horn{side}", -.03)
        b.add(capsule((side * 9.6, hy + 5.0, hz + .8), (side * 11.0, hy + 9.0, hz + 3), 1.4, .4), "bone", f"horn{side}", .05)
        b.add(capsule((side * 3.0, hy - 3.8, hz + 4.6), (side * 4.2, hy - .2, hz + 6.0), 1.0, .4), "bone", f"tusk{side}", .1)
    c, e = R["clay"], R["ember"]
    lg = {"K": OUTLINE, "a": c[0], "b": c[1], "c": c[2], "o": e[2], "y": e[3], "Y": e[4], "f": R["fur"][0]}
    face = ["ffKK....KKff", "KKKKK..KKKKK", ".KyYK..KYyK.", "..KKa..aKK..", "....cKKc....", "....aKKa....", "...aKKKKa...", "...KKaaKK..."]
    side = [".fKKK.", "KKKKKK", ".KyYK.", "..KKa.", "....cK", "....KK", ".aKKKK"]
    return b.parts, seen(yaw, [Stamp(face, lg, (0, hy + 1.6, hz), -6, 0, {"head", "jaw"})], [Stamp(side, lg, (0, hy + 1.6, hz), 0, 1, {"head", "jaw"})])


MOVE = [("idle", 2, 1.6), ("move", 4, 7.0)]
ASSETS = [
    Asset("slime", "sprites/enemies", (36, 34), slime, foot=5, anims=[("idle", 2, 1.8), ("move", 4, 6.25)], views=FACING),
    Asset("bat", "sprites/enemies", (48, 36), bat, anims=[("idle", 2, 7.0), ("move", 4, 12.0)], views=FACING),
    Asset("imp", "sprites/enemies", (40, 40), imp, anims=[("idle", 2, 2.4), ("move", 4, 9.0), ("primed", 2, 12.5)], views=FACING),
    Asset("caster", "sprites/enemies", (42, 56), caster, foot=7, anims=MOVE, views=FACING),
    Asset("siren", "sprites/enemies", (40, 48), siren, anims=[("idle", 2, 2.0), ("move", 4, 4.5)], views=FACING),
    Asset("thrall", "sprites/enemies", (40, 46), thrall, anims=[("idle", 2, 1.4), ("move", 4, 5.0)], views=FACING),
    Asset("brute", "sprites/enemies", (56, 54), brute, anims=[("idle", 2, 1.5), ("move", 4, 6.0)], views=FACING),
]
