"""Projectiles (they fly to the right; the game turns them) and the things picked up from the ground."""
import numpy as np

from asset import Asset
from figures.props import coffer
from sculpt import RAMPS, V, _rot, ball, box, capsule, cylinder, disc, ellipsoid, gem, hoop, meet, melt, render, ring, rough, slab, turned, union
from shapes import Parts, blade, bolt, crystal, hilt, posed, star


def fireball(anim, i, yaw):
    P = Parts()
    ph = i * np.pi / 2
    P.add(ball((4.2, 0, 0), 4.6), "ember", "core", .0, None, lambda p: .44 - .1 * np.hypot(p[:, 0] - 5, p[:, 1]) + .1 * np.sin(p[:, 0] * 1.7 + ph) * np.sin(p[:, 1] * 1.9 + ph))
    for k, (y, ln, r) in enumerate(((0, 12, 3.8), (3.0, 8.6, 2.2), (-3.0, 9.4, 2.2), (1.4, 11, 2.2), (-1.6, 10.4, 2.0))):
        w = np.sin(ph + k * 2.2)
        P.add(capsule((3.0, y * .8, 0), (3.0 - ln - w * 1.2, y * 1.25 + w * 1.0, 0), r, .3), "ember", "tail", -.05, None, lambda p: .4 * np.clip((p[:, 0] + 10) / 16, 0, 1) - .16)
    return P, []


def frost_shard(anim, i, yaw):
    P = Parts()
    P.add(turned(gem((1.4, 0, 0), 3.0, 8.0, 7.4, 5, 10), (1.4, 0, 0), "z", -90), "frost", "shard", -.1)
    for k, y in enumerate((-2.4, 2.4)):
        P.add(turned(gem((-3.6, y, 0), 1.7, 4.4, 4.0, 4, 20), (-3.6, y, 0), "z", -90 + (14 if y < 0 else -14)), "frost", f"chip{k}", -.2)
    return P, []


def spark(anim, i, yaw):
    P = Parts()
    turn = i * 24
    P.add(ball((0, 0, 0), 2.5), "gleam", "core", .05)
    for k in range(5):
        a = np.radians(k * 72 + turn)
        e, s = V(np.sin(a), np.cos(a)), V(np.cos(a), -np.sin(a))
        z = (-1) ** (k + i)
        P.add(bolt([e * 1.6, e * 3.7 + s * 1.2 * z, e * 5.0 - s * .8 * z, e * 7.0 + s * .4 * z], .95), "frost", f"arc{k % 2}", -.02)
    return P, []


WAYS = 16  # how many headings a sheet with a "turn" animation has: the game picks the nearest and never turns the picture
SEEN = 50  # from how high the game's camera sees what flies


def knife(anim, i, yaw):
    """A throwing knife that flies level, towards heading `i` (0: right, then clockwise), and the line it leaves in the air."""
    a = 2 * np.pi * i / WAYS
    P = Parts()
    d, _ = blade(P, (-1.6, 0), (12.4, 0), 2.1, light=.14, point=3.0)
    hilt(P, (-2.0, 0), d, 3.0, 6.4, thick=1.1, pommel=1.3, ramp="iron", wrap="red")
    m = _rot("y", -np.degrees(a)) @ _rot("x", -90 + 24)  # its face up, tipped towards the camera
    size = (62, 50)
    out = render(posed(P, lambda p: p @ m), size, foot=size[1] / 2, pitch=SEEN)
    way = V(np.cos(a), np.sin(a) * np.sin(np.radians(SEEN)))
    ends = min(1 / max(abs(way[0]), 1e-6) * (size[0] / 2 - 2), 1 / max(abs(way[1]), 1e-6) * (size[1] / 2 - 2), 30 / np.linalg.norm(way))
    silver = RAMPS["silver"]
    for k, (aside, far, gap) in enumerate(((0, 1.0, 9), (2, .74, 5), (-2, .62, 7))):
        side = V(-way[1], way[0]) / np.linalg.norm(way) * aside
        for t in np.arange(9.0, ends * far, .5):
            u = (t - 9) / (ends * far - 9)
            if int(t) % gap == gap - 1 or (u > .6 and int(t) % 3 == 0):
                continue  # broken, more so at its end
            x, y = (int(np.floor(v)) for v in V(size[0] / 2, size[1] / 2) - way * t + side)
            if out[y, x, 3] == 0:
                out[y, x] = (*silver[4 if u < .25 and not k else 3 if u < .55 else 2], 255)
    return out


def enemy_bolt(anim, i, yaw):
    """The bone callers' bolt: a skull of soul fire."""
    P = Parts()
    P.add(ball((2.4, 0, 0), 3.7), "arcane", "core", -.12, ("void", lambda p: (np.hypot(p[:, 0] - 3.6, p[:, 1] - 1.0) < .8) & (p[:, 2] > 0)), lambda p: .3 - .07 * np.hypot(p[:, 0] - 3, p[:, 1]))
    for k, (y, ln) in enumerate(((0, 9.0), (2.4, 6.6), (-2.4, 7.0))):
        w = 1.0 if (k + i) % 2 else -.6
        P.add(capsule((1.8, y, 0), (1.8 - ln - w, y * 1.2 + w * .6, 0), 2.5 if k == 0 else 1.7, .3), "arcane", "tail", -.16)
    return P, []


def tide_orb(anim, i, yaw):
    P = Parts()
    P.add(ball((1.2, 0, 0), 4.2), "frost", "core", -.12, ("azure", lambda p: np.abs(np.sin(p[:, 0] * .8 + p[:, 1] * 1.1 + i * 1.6)) < .2), lambda p: .1 * np.sin(p[:, 1] * 1.3 + i * 2))
    for k, (x, y, r) in enumerate(((-4.2, 1.6, 1.3), (-5.8, -1.2 + i * 1.2, .95), (-3.6, -2.8, 1.1))):
        P.add(ball((x + i * .6 * (-1) ** k, y, 0), r), "frost", f"drop{k}", -.08)
    return P, []


def boss_orb(anim, i, yaw):
    P = Parts()
    P.add(ball((0, 0, 0), 5.0), "ember", "core", 0, ("ash", lambda p: np.sin(p[:, 0] * 1.1 + i * 1.7 + np.sin(p[:, 1])) * np.sin(p[:, 1] * 1.2 + i) > .5), lambda p: .32 - .075 * np.hypot(p[:, 0], p[:, 1]))
    for k in range(8):
        a = np.radians(k * 45 + i * 22)
        P.add(capsule((np.sin(a) * 4, np.cos(a) * 4, 0), (np.sin(a - .3) * 8.0, np.cos(a - .3) * 8.0, 0), 2.0, .35), "ember", "corona", -.12)
    return P, []


def shot(name, size, f, frames=1, fps=10.0, anim="fly", depth=None):
    return Asset(name, "sprites/projectiles", size, f, anims=[(anim if frames > 1 else "default", frames, fps)], foot=size[1] / 2, pitch=0, voxels=depth or min(size[1], 14), lies=True)


# ---------------------------------------------------------------- pickups

def life_orb(anim, i, yaw):
    P = Parts()
    P.add(melt(1.0, ball((-2.6, 1.6, 0), 3.2), ball((2.6, 1.6, 0), 3.2), turned(box((0, -.6, 0), (3.2, 3.2, 2.2), 1.0), (0, -.6, 0), "z", 45)), "blood", "heart", .2)
    P.add(ellipsoid((-3.0, 2.8, 2.8), (1.1, .8, .8)), "white", "glint", .3)
    return P, []


def shard(ramp, light=-.1):
    def f(anim, i, yaw):
        P = Parts()
        P.add(gem((0, 0, 0), 4.0, 9.4, 8.6, 5, 18 + i * 36), ramp, "shard", light + i * .05)
        P.add(gem((3.0, -4.4, 1), 1.7, 4.0, 3.6, 4, 10), ramp, "chip", light - .1)
        return P, []
    return f


def xp(ramp, r):
    def f(anim, i, yaw):
        P = Parts()
        P.add(gem((0, 0, 0), r, r * 1.6, r * 1.6, 6, i * 30), ramp, "gem", -.1 + .08 * i)
        return P, []
    return f


def chest(metal, trim, stone):
    """The Rift's chests: bronze, silver and gold."""
    return lambda anim, i, yaw: coffer(metal, trim, stone)


def jewel(anim, i, yaw):
    P = Parts()
    P.add(gem((0, 0, 0), 8.6, 9.4, None, 6, 0), "arcane", "jewel", -.16)
    P.add(gem((0, 0, 5.4), 4.6, 5.0, None, 6, 30), "violet", "table", .16)
    P.add(star((-3.4, 4.0), 4, 3.0, .8, 0, 9), "white", "glint", .3)
    return P, []


def cut(ramp, light):
    """A skill or support gem."""
    def f(anim, i, yaw):
        P = Parts()
        P.add(gem((0, 0, 0), 6.6, 8.6, None, 4, 45), ramp, "gem", light)
        P.add(gem((0, 0, 3.6), 3.4, 4.6, None, 4, 0), ramp, "table", light + .2)
        P.add(hoop((0, -.4, 0), 8.0, .9), "gold", "setting", .02)
        return P, []
    return f


def nuke(anim, i, yaw):
    """The Cataclysm: a burning star in a dark orb."""
    P = Parts()
    P.add(ball((0, 0, -4), 10.0), "void", "orb", .1)
    P.add(hoop((0, 0, 0), 10.6, 1.0), "gold", "rim", .02)
    P.add(star((0, 0), 8, 8.4 - i * .8, 4.0, 22 * i, 5), "ember", "burst", -.02)
    P.add(ball((0, 0, 6), 2.8), "gleam", "core", .1)
    return P, []


def magnet(anim, i, yaw):
    """The Lodestone: a horseshoe magnet with silver tips."""
    P = Parts()
    P.add(union(meet(hoop((0, 0, 0), 7.0, 2.9), box((0, 6, 0), (14, 6, 6), 0)), box((-7, -3, 0), (2.9, 3.4, 2.4), .8), box((7, -3, 0), (2.9, 3.4, 2.4), .8)), "red", "shoe", .1)
    for x in (-7, 7):
        P.add(box((x, -8, 0), (3.1, 2.2, 2.6), .6), "silver", "tips", .1)
        P.add(bolt([(x - 1.2, -10.6), (x + 1.2, -12 - i)], .8), "frost", "arcs", .1)
    return P, []


def coin(anim, i, yaw):
    P = Parts()
    P.add(disc((0, 0, 0), 5.0, 1.2), "gold", "coin", .04)
    P.add(hoop((0, 0, 1), 4.4, .7), "gold", "coin", .14)
    P.add(star((0, 0), 4, 2.6, 1.1, 0, 1.6, .6), "gleam", "mark", 0)
    return P, []


def pick(name, size, f, frames=1, fps=10.0, **kw):
    return Asset(name, "sprites/pickups", size, f, anims=[("idle" if frames > 1 else "default", frames, fps)], **{"foot": size[1] / 2, "pitch": 6, **kw})


ASSETS = [
    shot("fireball", (24, 18), fireball, 4, 12.5), shot("frost_shard", (22, 14), frost_shard), shot("spark", (18, 18), spark, 2, 16.667),
    Asset("knife", "sprites/projectiles", (62, 50), draw=knife, anims=[("turn", WAYS, 10.0, False)], foot=25), shot("enemy_bolt", (20, 14), enemy_bolt, 2),
    shot("tide_orb", (18, 14), tide_orb, 2, 8.333), shot("boss_orb", (22, 22), boss_orb, 2, 11.111),
    pick("life_orb", (16, 15), life_orb), pick("shard_low", (14, 24), shard("silver", .1), 2, 5.0), pick("shard_mid", (14, 24), shard("gleam"), 2, 5.0),
    pick("shard_high", (14, 24), shard("ember"), 2, 5.0), pick("shard_top", (14, 24), shard("blood", .14), 2, 5.0),
    pick("xp_small", (12, 14), xp("poison", 3.0), 2, 3.333), pick("xp_medium", (12, 16), xp("frost", 3.7), 2, 3.333), pick("xp_large", (14, 18), xp("blood", 4.4), 2, 3.333),
    *(pick(f"chest_{n}", (34, 32), chest(*m), foot=4, pitch=18, zoom=.66) for n, m in {"bronze": ("iron", "tan", "blood"), "silver": ("silver", "silver", "spirit"), "gold": ("gold", "gold", "arcane")}.items()),
    pick("jewel", (22, 24), jewel), pick("gem_skill", (20, 22), cut("ember", -.06)), pick("gem_support", (20, 22), cut("poison", -.16)),
    pick("nuke", (26, 26), nuke, 2, 4.0), pick("magnet", (24, 30), magnet, 2, 6.0), pick("gold", (14, 14), coin),
]
