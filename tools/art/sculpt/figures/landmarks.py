"""What stands in the world and does something: the altar, the Rift's shrines, totems, portals and the boss gate."""
import numpy as np

from asset import Asset
from sculpt import V, above, ball, box, capsule, carve, cylinder, ellipsoid, gem, meet, ring, rough, slab, turned
from shapes import Parts, crystal, posed


def grain(amount=.09):
    return lambda p: amount * np.sin(p[:, 0] * 2.1 + 1.3 * np.sin(p[:, 2] * 1.7)) * np.sin(p[:, 1] * .35 + p[:, 0])


def altar(anim, i, yaw):
    """The Altar of Ascension: a round dais and a crystal over a pedestal; `ready` burns gold when a point waits."""
    P = Parts()
    glow = "gleam" if anim == "ready" else "arcane"
    a = lambda p: np.arctan2(p[:, 0], p[:, 2])
    r = lambda p: np.hypot(p[:, 0], p[:, 2])
    P.add(cylinder((0, 2.4, 0), 36, 2.4, .8), "stone", "step0", -.02, ("stone", lambda p: np.abs(np.sin(a(p) * 9)) < .05))
    P.add(cylinder((0, 6.6, 0), 29, 2.2, .8), "marble", "step1", -.12,
          [("gold", lambda p: (np.abs(r(p) - 26.4) < .9) & (p[:, 1] > 8)),
           (glow, lambda p: (p[:, 1] > 8) & (np.abs(r(p) - 20) < 3) & (np.abs(np.sin(a(p) * 6 + (r(p) - 20) * .3)) < .3)),
           ("stone", lambda p: (p[:, 1] < 8) & (np.abs(np.sin(a(p) * 7)) < .07))])
    P.add(cylinder((0, 11, 0), 13.5, 2.6, .8), "marble", "foot", -.06, ("gold", lambda p: np.abs(p[:, 1] - 11.6) < .7))
    P.add(cylinder((0, 24, 0), 7.2, 12, .5, 6.2), "marble", "column", -.08, None, lambda p: .22 * np.sin(a(p) * 9))
    P.add(cylinder((0, 37.4, 0), 10.4, 1.9, .6), "marble", "top", .02, ("gold", lambda p: np.abs(p[:, 1] - 37) < .8))
    for k in range(4):
        q = np.radians(45 + 90 * k)
        P.add(capsule((9 * np.sin(q), 39, 9 * np.cos(q)), (7.6 * np.sin(q), 47.5, 7.6 * np.cos(q)), 1.5, .5), "gold", f"claw{k % 2}", .04)
    P.add(gem((0, 53 + i * 1.2, 0), 5.0, 9, 7.5, 6, 15 + 20 * i), glow, "crystal", -.2)
    return P, []


def shrine(ramp, sign):
    """A standing stone with its sign alight; each kind has its own colour and sign."""
    def f(anim, i, yaw):
        P = Parts()
        P.add(box((0, 2.6, 0), (15, 2.6, 11), .8), "stone", "plinth", .02)
        P.add(box((0, 6.6, 0), (12, 1.8, 9), .6), "stone", "plinth2", .1)
        moss = ("leaf", lambda p: np.sin(p[:, 0] * .8 + 2 * np.sin(p[:, 1] * .4)) * np.sin(p[:, 1] * .5 + p[:, 0] * .3) > .72 + .012 * p[:, 1])
        stone = lambda p: np.maximum(np.maximum(np.abs(p[..., 0]) - (9.4 - (p[..., 1] - 8) * .07), np.abs(p[..., 2]) - (6.6 - (p[..., 1] - 8) * .05)), np.maximum(p[..., 1] - 45 + np.abs(p[..., 0]) * .55, 7 - p[..., 1])) * .85
        cut = lambda p: np.abs(sign(p[:, 0], p[:, 1] - 28)) < 1
        P.add(carve(stone, box((0, 28, 8), (6.4, 9.6, 2.6), 1.0)), "stone", "stone", -.02, [moss, ("stone", lambda p: np.abs(p[:, 1] - 13 - .4 * p[:, 0]) < .3)], lambda p: .1 * np.sin(p[:, 1] * .5 + p[:, 0] * .3))
        P.add(box((0, 28, 4.6), (6.2, 9.4, 1.0), .2), "void", "niche", .32, (ramp, cut))
        P.add(ring((0, 41.4, 0), 6.8, .9, 1, .8), "gold", "band", .04)
        for k in (-1, 1):
            crystal(P, (k * 11, 5.6, 5), (k * (13.5), 13 + i, 6), 1.9, ramp, f"shard{k}", -.12)
        P.add(gem((0, 51 + i, 0), 3.4, 5.4, 4.6, 5, 20), ramp, "gem", -.2)
        return P, []
    return f


def seg(x, y, a, b, w):
    """Under 1 near a segment."""
    a, b = V(*a), V(*b)
    d = b - a
    t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1]) / (d @ d), 0, 1)
    return np.hypot(x - a[0] - d[0] * t, y - a[1] - d[1] * t) / w


def either(*fs):
    return np.minimum.reduce(fs)


# The signs: a coin, two crossed blades, a cross of life, a magnet.
coin = lambda x, y: either(np.abs(np.hypot(x, y * .8) - 4.4) / .9, seg(x, y, (0, -2.2), (0, 2.2), .9))
blades = lambda x, y: either(seg(x, y, (-4, -6), (4, 6), 1.0), seg(x, y, (4, -6), (-4, 6), 1.0), seg(x, y, (-4.6, -2.4), (-1.6, -5), .8), seg(x, y, (4.6, -2.4), (1.6, -5), .8))
life = lambda x, y: either(seg(x, y, (0, -5), (0, 5), 1.7), seg(x, y, (-3.8, 0), (3.8, 0), 1.7))
pull = lambda x, y: np.where(y < 0, np.abs(np.hypot(x, y) - 3.7) / 1.2, np.where(y < 6.6, np.abs(np.abs(x) - 3.7) / 1.2, 9)) + np.where(np.abs(y - 2.6) < .5, 9, 0)


def totem(anim, i, yaw):
    """A war totem: two carved faces, horns and feathers; its eyes flare when it casts."""
    P = Parts()
    hot = anim == "cast"
    P.add(cylinder((0, 1.6, 0), 7.4, 1.6, .7), "stone", "base", .02)
    P.add(cylinder((0, 13, 0), 5.0, 11, .6, 5.4), "wood", "pole", -.02, ("red", lambda p: (np.abs(p[:, 1] - 4.6) < 1) | (np.abs(p[:, 1] - 23.4) < .9)), grain())
    P.add(cylinder((0, 32, 0), 6.4, 7.6, 1.2, 6.8), "wood", "head", .04, None, grain())
    for y, s in ((13, .8), (32, 1.0)):
        g = f"face{y}"
        for k in (-1, 1):
            P.add(turned(box((k * 2.8 * s, y + 3.8 * s, 5.6 * s + .4), (2.4 * s, .9, 1.4), .4), (k * 2.8 * s, y + 3.8 * s, 6), "z", k * 16), "leather", g, .1)
            P.add(ball((k * 2.7 * s, y + 1.6 * s, 5.5 * s + .3), 1.35 * s), "gleam" if hot else "spirit", g + "eyes", -.1)
        P.add(ellipsoid((0, y - .4 * s, 6.4 * s), (1.5 * s, 2.0 * s, 1.5)), "wood", g, .16)
        P.add(box((0, y - 4 * s, 5.8 * s), (3.6 * s, 1.3 * s, 1.1), .4), "void", g + "mouth")
        for k in (-2, 0, 2):
            P.add(gem((k * s, y - 3.4 * s, 6.9 * s), .8, .7, 1.3, 4), "bone", g + "teeth", .1)
    for k in (-1, 1):
        P.add(capsule((k * 5.6, 35, 0), (k * 11, 38, 0), 1.9, 1.5), "bone", f"horn{k}", .02)
        P.add(capsule((k * 11, 38, 0), (k * 12.4, 45, 0), 1.5, .4), "bone", f"horn{k}", .06)
        P.add(capsule((k * 5.2, 20, 1), (k * 8.6, 13 + i, 2), 1.1, .5), "red", f"feather{k}", .06)
    for k, x in enumerate((-3.4, 0, 3.4)):
        P.add(turned(ellipsoid((x, 44.5, -1), (1.7, 5.8, .8)), (x, 40, -1), "z", -x * 5), ("red", "gold", "red")[k], f"plume{k}", .04)
    if anim in SUNK:  # it comes out of the floor, and goes back into it
        P = posed(P, lambda p, down=V(0, SUNK[anim][i], 0): p + down)
        for q in P:
            q.sdf = above(q.sdf, 0)
    return P, []


SUNK = {"rise": (36, 16, 0), "fall": (8, 24, 40)}


def portal(anim, i, yaw):
    """A tear between realities: a wheel of violet light with a ragged edge; it turns once every four frames."""
    P = Parts()
    turn = i * np.pi / 6
    mid = 36
    a = lambda p: np.arctan2(p[..., 0], p[..., 1] - mid)
    r = lambda p: np.hypot(p[..., 0] / .86, p[..., 1] - mid)
    # Tongues that lean the way it turns.
    edge = lambda p, base, amp, n: (r(p) - base - amp * (((a(p) - turn) * n / (2 * np.pi) + r(p) * .035) % 1) ** 1.8 * (.7 + .3 * np.sin(a(p) * 5 + i))) * .5
    flat = lambda f, z, h: (lambda p: np.maximum(f(p), np.abs(p[..., 2] - z) - h))
    P.add(flat(lambda p: edge(p, 26.5, 8.5, 12), -3, 1.0), "arcane", "fringe", -.34, None, lambda p: -.02 * (r(p) - 27))
    P.add(flat(lambda p: edge(p, 25.0, 4.0, 18), -1, 1.0), "arcane", "rim", -.1)
    arm = lambda p, n, w, k: np.abs((a(p) * n / (2 * np.pi) + np.log(r(p) + 3) * 1.15 * k + turn * n / (2 * np.pi)) % 1 - .5) < w
    P.add(flat(lambda p: (r(p) - 23.5) * .8, 1, 1.0), "violet", "well", -.12,
          [("arcane", lambda p: (r(p) < 5.5)), ("arcane", lambda p: arm(p, 3, .1, 1) & (r(p) > 4)), ("void", lambda p: arm(p + V(0, 0, 0), 3, .24, 1) == False)], lambda p: .5 * (1 - r(p) / 24))
    P.add(ball((0, mid, 2.5), 3.2), "arcane", "heart", .3)
    for k in range(6):  # splinters of the floor, pulled in
        q = k * np.pi / 3 + turn * .5
        P.add(gem((31 * np.sin(q) * .88, mid + 31 * np.cos(q), 3), 1.5 + k % 2 * .7, 2.6, 2.0, 4, 30 * k), "stone", f"rock{k % 3}", .1)
    return P, []


def gate(anim, i, yaw):
    """The boss gate while it is shut: spiked iron bars, their runes alight. Segments join side by side."""
    P = Parts()
    for y in (9, 32):
        P.add(box((0, y, 0), (32.5, 1.9, 1.7), .5), "iron", "rail", .04, ("rust", lambda p: np.sin(p[:, 0] * .7 + p[:, 1]) * np.sin(p[:, 0] * .31) > .6))
    for k in range(4):
        x = -24 + 16 * k
        P.add(capsule((x, 1, 0), (x, 42, 0), 2.0, 1.9), "iron", f"bar{k % 2}", .02, ("rust", lambda p, x=x: np.sin(p[:, 1] * .45 + x) > .82))
        P.add(gem((x, 45, 0), 3.0, 7.5, 3.5, 4), "iron", "spike", .1)
        P.add(ball((x, 32, 1.4), 2.2), "gold", "stud", .02)
        P.add(ball((x, 9, 1.4), 2.2), "gold", "stud", .02)
    for x in range(-32, 33, 16):  # the ones on the edges are shared with the next segment
        P.add(gem((x, 20.5, 0), 3.0, 6.6 + .5 * i, 6.6 + .5 * i, 4), "ember", "rune", -.04 - .08 * i)
        P.add(capsule((x, 10, 0), (x, 31, 0), .7), "gold", "chain", .02)
    return P, []


# What gives light along a cavern's walls; its two frames are two different clusters (VoxelStage.AddCaveGlows).

def embers(anim, i, yaw):
    """Black rocks split by the fire under them."""
    P = Parts()
    hot = ("ember", lambda p: np.abs(np.sin(p[:, 0] * .5 + 1.4 * np.sin(p[:, 1] * .6 + i)) * np.cos(p[:, 1] * .45 + p[:, 2] * .3)) < .2)
    for n, (x, z, r, h) in enumerate([[(-5, 0, 5.4, 6), (5, 2, 4.4, 4), (1, -4, 4.6, 8)], [(4, 0, 5.6, 7), (-5, 3, 4.4, 4), (-3, -4, 4.4, 9)]][i]):
        P.add(rough(ellipsoid((x, h * .5, z), (r, h * .8, r)), .9, 2.4, n + i), "ash", f"rock{n}", .06, hot)
    for x, y, r in [[(1, 9, 2.2), (-5, 7, 1.6), (6, 5, 1.3)], [(-3, 10, 2.2), (4, 8, 1.8), (-7, 5, 1.2)]][i]:
        P.add(gem((x, y + r * 1.6, 1), r, r * 2.6, r * 1.6, 5, 20), "ember", "flame", .06)
    return P, []


def lanterns(anim, i, yaw):
    """Mushrooms that glow like ghost-lights."""
    P = Parts()
    for n, (x, z, h, r) in enumerate([[(-1, -2, 14, 5.4), (-7, 2, 7, 3.6), (6, 3, 9, 4.0)], [(2, -2, 12, 5.0), (8, 2, 6, 3.2), (-6, 1, 15, 4.6)]][i]):
        P.add(capsule((x * .8, 0, z), (x, h, z), 1.5, 1.1), "bone", f"stem{n}", -.04)
        cap = above(ellipsoid((x, h, z), (r, r * .85, r)), h - .6)
        P.add(cap, "leaf", f"cap{n}", .12, [("poison", lambda p, h=h: p[:, 1] < h + .9), ("sand", lambda p: np.sin(p[:, 0] * 1.5 + n) * np.sin(p[:, 1] * 1.6 + p[:, 2] * 1.3) > .72)])
    return P, []


def shards(anim, i, yaw):
    """Crystals that broke through the rock."""
    P = Parts()
    for n, (x, z, r) in enumerate([(-6, 3, 3.6), (1, 4, 4.4), (7, 2, 3.4)]):
        P.add(rough(ellipsoid((x + i, .6, z), (r, r * .7, r)), .6, 2.2, n + i), "stone", f"rubble{n}", .02)
    for n, (x, z, dx, h, r) in enumerate([[(0, -2, 1, 17, 3.2), (-5, 1, -4, 11, 2.6), (5, 2, 5, 9, 2.4), (-1, 5, -1, 6, 1.9)], [(-3, -2, -2, 15, 3.0), (4, -1, 3, 18, 3.0), (7, 3, 4, 8, 2.1), (-6, 4, -4, 7, 2.0)]][i]):
        crystal(P, (x, 0), (x + dx, h), r, "frost", f"shard{n}", -.06, z=z)
    return P, []


def landmark(name, size, depth, f, anims, foot=4, **kw):
    return Asset(name, "sprites/props", size, f, anims=anims, voxels=depth, foot=foot, **kw)


GLOW = [("idle", 2, 2.5)]
ASSETS = [
    landmark("altar", (80, 80), 74, altar, [("idle", 2, 1.6), ("ready", 2, 4.0)], foot=13),
    landmark("shrine_greed", (38, 66), 26, shrine("gleam", coin), GLOW, 5), landmark("shrine_challenge", (38, 66), 26, shrine("ember", blades), GLOW, 5),
    landmark("shrine_charge", (38, 66), 26, shrine("poison", life), GLOW, 5), landmark("shrine_magnet", (38, 66), 26, shrine("frost", pull), GLOW, 5),
    landmark("totem", (32, 58), 20, totem, [("idle", 2, 2.0), ("cast", 1, 4.0, False), ("rise", 3, 18.0, False), ("fall", 3, 14.0, False)], 4),
    Asset("portal", "sprites/props", (72, 78), portal, anims=[("idle", 4, 8.0)], foot=3, pitch=0, outline=False),
    landmark("gate", (64, 60), 10, gate, [("idle", 2, 2.0)], 4, edges=True),
    *(landmark(f"glow_{n}", (32, 30), 18, f, [("idle", 2, 1.0)], 6) for n, f in (("embers", embers), ("lanterns", lanterns), ("shards", shards))),
]
