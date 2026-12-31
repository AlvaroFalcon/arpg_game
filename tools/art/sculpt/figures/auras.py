"""What the auras raise around whoever casts them, and what floats over a cursed monster. The pieces stand in the 3D world like
those of impacts.py; the curses' signs are drawn over the head (docs/design/skill-art.md). Each says the same as the skill's icon."""
import numpy as np

from asset import Asset
from sculpt import Stamp, V, above, ball, capsule, cylinder, ellipsoid, melt, rgb, rough, slab, turned
from shapes import Parts, bolt, star

# --- pieces around the caster

# Elemental Ward: a silver shield with a stone of one element. It comes up, spins to face you, and spins away.
SPIN = [(74, .35), (48, .75), (18, 1.06), (0, 1), (-40, 1), (-66, .96), (-82, .9)]  # turned by, raised
STONES = ("ember", "frost", "gleam")


def ward(v):
    def f(anim, i, yaw):
        P = Parts()
        turn, up = SPIN[i]
        c = V(0, 13 * up - 1, 0)
        shape = [(-6.6, 7.2), (0, 9.2), (6.6, 7.2), (6.2, -1.0), (3.6, -6.0), (0, -9.6), (-3.6, -6.0), (-6.2, -1.0)]
        at = lambda k, z: above(turned(slab([(c[0] + x * k, c[1] + y * k) for x, y in shape], z, 1.0, .8), c, "y", turn), 0)  # out of the floor
        P.add(at(1, 0), "silver", "rim", .02)
        P.add(at(.74, .9), "iron", "field", .1)
        P.add(turned(ellipsoid(c + V(0, .4, 2.4), (2.7, 3.7, 1.6)), c, "y", turn), STONES[v], "stone", .06)
        return P, []
    return f


# Bloodthirst: teeth that close around you.
BITE = [(.35, 0), (.85, 4), (1.1, 12), (1.0, 16), (.8, 14), (.5, 10), (.22, 6)]  # how tall, leaning in by


def fang(v):
    def f(anim, i, yaw):
        P = Parts()
        tall, lean = BITE[i]
        h, s = (20, 16)[v] * tall, 1 if v else -1
        knee, tip = V(s * -2.2, h * .5, 0), V(s * (1 + lean * .3), h, 0)
        P.add(above(melt(2.2, capsule((s * .6, -1.5, 0), knee, 4.6, 3.0), capsule(knee, tip, 3.0, .2)), 0), "bone", "fang", .12,
              ("blood", lambda p: (p[:, 1] < h * .3 + 1.2 * np.sin(p[:, 0] * 1.9 + v)) | ((np.abs(p[:, 0] + s * 1.4) < .55) & (p[:, 1] < h * .62))))
        return P, []
    return f


# Vitality: a shoot that opens, sways and folds.
GROW = [.3, .7, 1.0, 1.12, 1.05, 1.05, .8, .5, .22]


def sprout(v):
    def f(anim, i, yaw):
        P = Parts()
        g, s = GROW[i], 1 if v else -1
        sway = (0, 0, 0, 0, .8, -.8, 0, 0, 0)[i]
        top = V(s * 1.6 + sway, 15 * g, 0)
        P.add(melt(.8, capsule((0, -1, 0), (s * -1.4, 7 * g, 0), 1.0, .9), capsule((s * -1.4, 7 * g, 0), top, .9, .6)), "leaf", "stem", .06)
        for k, (y, side, r) in enumerate(((4.5, 1, 4.6), (7.5, -1, 5.2), (11, 1, 4.2), (15, -1, 3.4))):
            a = V(s * -1.0 + (top[0] + s) * y / 22, y * g, 0)
            b = a + V(side * r * 1.35 * g, r * (.75 + .1 * k) * g, 0)
            m = (a + b) / 2
            deg = np.degrees(np.arctan2(b[1] - a[1], b[0] - a[0]))
            P.add(turned(ellipsoid(m, (r * .8 * g + .4, r * .36 * g + .5, 1.2)), m, "z", deg), "slime", f"leaf{k}", .04 + .05 * (k % 2))
        return P, []
    return f


def petal(anim, i, yaw):
    """A leaf that floats up, turning."""
    P = Parts()
    P.add(turned(ellipsoid((0, 0, 0), ((3.0, 2.3, 1.4, 2.3)[i], 1.5, 1.0)), (0, 0, 0), "z", (25, 55, 80, -40)[i]), "slime", "leaf", .16)
    return P, []


def glint(anim, i, yaw):
    """Precision: the flash of something that finds its mark."""
    P = Parts()
    r = (3, 7, 9, 7.5, 5, 2.4)[i]
    P.add(star((0, 0), 4, r, r * .2, 0, 0, 1.4, 1.0), "gleam", "star", (.4, .4, .2, 0, -.2, -.4)[i])
    if 0 < i < 4:
        P.add(star((0, 0), 4, r * .5, r * .2, 45, .4, 1.4, 1.0), "gleam", "star", .1)
    return P, []


def zap(v):
    """Elemental Storm: a small bolt that comes down beside you."""
    paths = (((4, 40), (-3.4, 27), (2.6, 25), (-4, 12), (2, 10.4), (0, 0)), ((-5, 40), (2.4, 30), (-2.8, 28), (4, 14), (-1.6, 12), (0, 0)))[v]

    def f(anim, i, yaw):
        P = Parts()
        cut = (2, 6, 6, 6)[i]
        pts = [(x * (1, 1, -1, 1)[i], y) for x, y in paths[:cut]]
        P.add(bolt(pts, (.8, 1.15, .85, .45)[i]), "gleam", "bolt", (.4, .42, .1, -.2)[i])
        if i in (1, 2):
            for k, s in enumerate((-1, 1)):
                P.add(capsule((s * 1.5, .6, 1), (s * (4 + 2 * i), 2.6 - i * .4, 1), .9, .3), "gleam", "foot", .1)
        return P, []
    return f


def wisp(v):
    """Corruption: what leaves the body it eats, a smoke that curls as it rises."""
    def f(anim, i, yaw):
        P = Parts()
        t, s = i / 5, 1 if v else -1
        for k in range(5):
            u = k / 4
            r = (3.3 - 1.7 * u) * (.7 + .8 * t if t < .4 else 1.15 - 1.0 * (t - .4))
            if r > .55:
                y = 2 + 12 * t + u * (7 + 7 * t)
                P.add(rough(ball((s * 3.0 * np.sin(u * 3.2 + t * 4), y, 0), r), .4, 1.4, k + v), "arcane" if k < 2 else "violet", f"puff{k % 2}", (-.24 if k < 2 else .02) - .1 * t)
        return P, []
    return f


# --- the signs over a cursed monster: they come up, turn, and break when the curse ends

RISE = [.45, .85, 1.1]  # then eight that repeat, then three as it goes
LEAVE = [.8, .5, .25]


def stage(i):
    """How big a sign is at a frame, how far into its loop (0 to 1) and how broken."""
    return (RISE[i], 0, 0) if i < 3 else (1, (i - 3) / 8, 0) if i < 11 else (LEAVE[i - 11], 0, i - 10)


def skull(anim, i, yaw):
    P = Parts()
    k, t, broke = stage(i)
    bob = np.sin(t * 2 * np.pi)
    c = V(0, 9.4 + .5 * bob, 0)
    for n, (x, h) in enumerate(((-4.4, 6), (0, 8.4), (4.4, 6))):  # smoke that rises behind it
        w = np.sin(t * 2 * np.pi + n * 2)
        P.add(capsule(c + V(x * k, 1 * k, -3), c + V((x + w * 1.4) * k, (h + w * .8) * k, -3), 2.5 * k, .5), "arcane", f"smoke{n}", -.18)
    P.add(melt(1.0 * k, ellipsoid(c, (5.2 * k, 4.8 * k, 4.2 * k)), ellipsoid(c + V(0, -4.3 * k, .8), (3.0 * k, 2.4 * k, 3.0 * k))), "bone", "skull", .1)
    stamps = []
    if k >= .8:
        lg = {"#": rgb("130b0d"), "e": rgb("b98cff"), "o": rgb("8450e0")}
        stamps = [Stamp(["##.##", "#e.e#" if t % .5 < .3 else "#o.o#", ".....", "..#..", ".....", ".#.#."], lg, tuple(c + V(0, .6, 0)), -2, -1, {"skull"})]
    return P, stamps


def shards(anim, i, yaw):
    """Three stones of the elements, cracked and pulling apart."""
    P = Parts()
    k, t, broke = stage(i)
    w = np.sin(t * 2 * np.pi)
    apart = (1.0 + .16 * w + .5 * broke)
    for n, (x, y, lean, h, ramp) in enumerate(((-4.6, 8, 24, 7.2, "ember"), (4.6, 8, -24, 7.2, "frost"), (0, 10, 0, 9.0, "gleam"))):
        c = V(x * apart, y + (.7 * w if n == 2 else -.5 * w), 1.5 if n == 2 else 0)
        P.add(turned(slab([(c[0] - 2.8 * k, c[1] + .6), (c[0] - .2, c[1] + h * .95 * k), (c[0] + 2.8 * k, c[1] + .4), (c[0] + .3, c[1] - h * .8 * k)], c[2], 1.6, 1.4), c, "z", lean + 8 * broke * (n - 1)), ramp, f"shard{n}", (-.12, -.1, -.14)[n],
              ("void", lambda p, c=c, y=c[1]: np.abs(p[:, 1] - y - .4 - .55 * (p[:, 0] - c[0])) < .5) if k >= .8 else None)
    return P, []


def glass(anim, i, yaw):
    """An hourglass that turns over, slowly."""
    P = Parts()
    k, t, broke = stage(i)
    c = V(0, 10, 0)
    deg = max(0, t - .5) * 360
    spin = lambda f: turned(f, c, "z", -deg)
    for s in (-1, 1):
        P.add(spin(cylinder(c + V(0, s * 7.2 * k, 0), 5.0 * k, 1.1 * k + .2, .3)), "gleam", f"cap{s}", -.2)
        P.add(spin(melt(.8, ellipsoid(c + V(0, s * 3.6 * k, 0), (3.9 * k, 3.1 * k, 3.4 * k)), ball(c, 1.1 * k))), "arcane", f"bulb{s}", -.14 if s < 0 else .14)
    return P, []


def piece(name, size, f, frames, fps, **kw):
    return Asset(name, "sprites/effects", size, f, anims=[("default", frames, fps)], frames=False, **{"foot": 4, **kw})


ASSETS = (
    [piece(f"ward_{v}", (22, 30), ward(v), 7, 15) for v in range(3)]
    + [piece(f"fang_{v}", (22, 28), fang(v), 7, 15) for v in range(2)]
    + [piece(f"sprout_{v}", (24, 28), sprout(v), 9, 12) for v in range(2)]
    + [piece("petal", (10, 10), petal, 4, 10, foot=5), piece("glint", (20, 20), glint, 6, 15, outline=False, foot=10)]
    + [piece(f"zap_{v}", (20, 48), zap(v), 4, 15, outline=False) for v in range(2)]
    + [piece(f"wisp_{v}", (20, 34), wisp(v), 6, 12, outline=False) for v in range(2)]
    + [piece(f"curse_{name}", (26, 28), f, 14, 10, foot=3) for name, f in (("skull", skull), ("shards", shards), ("glass", glass))]
)
