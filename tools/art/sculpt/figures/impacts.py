"""What a skill throws up around it: ice, broken floor, fire, oil, blood, dust and the meteor's rock. Loose pieces, one row of frames
each; scripts/View3D/FxPieces.cs stands them in the 3D world and says which frame goes when (docs/design/skill-art.md)."""
import numpy as np

from asset import Asset
from sculpt import V, ball, box, capsule, ellipsoid, melt, ring, rough, turned
from shapes import Parts, crystal, flame

# --- ice: it shoots up, holds, cracks and falls to pieces

# height, how many chips fly and how far, per frame
ICE = [(.35, 0, 0), (.8, 0, 0), (1.12, 0, 0), (1.0, 0, 0), (1.0, 0, 0), (.62, 5, 3.2), (.3, 6, 6.4), (0, 6, 9.0)]
# main crystal's lean, then the small ones: foot, tip, width
SPIKES = [(1.5, [(-4.2, (-8.4, 10), 2.3), (4.0, (6.8, 13.5), 2.5)]), (-3.0, [(3.8, (8.6, 9), 2.3), (-3.4, (-6.6, 15), 2.4)]), (3.4, [(-4.6, (-6.4, 13), 2.4), (4.8, (9.6, 8), 2.0)])]


def ice(v):
    def f(anim, i, yaw):
        P = Parts()
        tall, chips, far = ICE[i]
        lean, sides = SPIKES[v]
        broken = i >= 5
        if tall:
            crystal(P, (0, -1), (lean * tall, 23 * tall), 3.9, group="main", light=.04 if i in (2, 4) else -.12, turn=20 + v * 25)
            for k, (x, tip, r) in enumerate(sides):
                if not broken or k == 0:
                    crystal(P, (x, -1), (x + (tip[0] - x) * tall, tip[1] * tall), r, group=f"side{k}", light=-.2, z=1.5 - k * 3, turn=k * 33)
        for k in range(chips):
            a = k * 2.4 + v
            x, y = far * np.sin(a) * 1.05, 5 + 4.5 * np.cos(a * 1.7) + (6 - (i - 5) * 5) * (1 + .4 * np.sin(k * 3.1)) * .6
            P.add(turned(box((x, max(y, .4), 0), (1.5 - .25 * (i - 5), 1.1 - .2 * (i - 5), 1), .2), (x, y, 0), "z", 40 * k + 55 * i), "frost", f"chip{k}", .02)
        return P, []
    return f


# --- the floor: a slab that tips up and settles, and stones that fly

SLAB = [(12, -2.2), (34, .4), (46, 1.6), (42, .8), (30, -1.6), (16, -3.4)]  # turned by, height


def broken(v):
    def f(anim, i, yaw):
        P = Parts()
        turn, y = SLAB[i]
        s = -1 if v == 1 else 1
        w = (8.4, 7.4, 6.2)[v]
        P.add(turned(rough(box((0, y + 3, 0), (w, 2.5, 5.2), .5), .9, 3.4, v * 2.0), (0, y + 1, 0), "z", s * turn), "stone", "slab", .02,
              ("ash", lambda p: np.abs(np.sin(p[:, 0] * .55 + v) * 4 - p[:, 2] + 1) < .55))
        P.add(rough(ellipsoid((-s * 6.4, y * .4 + 1, 2.4), (3.0, 2.6, 2.6)), .7, 2.2, v), "stone", "bit", -.1)
        if v != 1:
            P.add(rough(ellipsoid((s * 7.6, y * .3 + .4, 1.0), (2.2, 2.0, 2.0)), .6, 2.0, v + 3), "stone", "bit2", -.16)
        return P, []
    return f


def stone(v):
    def f(anim, i, yaw):
        P = Parts()
        P.add(turned(rough(box((0, 0, 0), ((3.2, 2.2, 2.4), (2.2, 1.9, 2.0))[v], .7), .7, 2.0, v * 3.0), (0, 0, 0), "z", i * 45 + v * 20), "stone", "stone", .06)
        return P, []
    return f


# --- dust: it rolls up, opens and thins out

def dust(v):
    def f(anim, i, yaw):
        P = Parts()
        t = i / 5
        for k, (x, y, r) in enumerate(((0, 0, 4.6), (-5.4, -.6, 3.6), (5.2, -.4, 3.9), (-2.4, 3.4, 3.4), (3.2, 3.8, 3.0))):
            s = -1 if v else 1
            size = r * (.55 + 1.1 * t if t < .45 else 1.05 - 1.15 * (t - .45))
            if size > .7:
                P.add(rough(ball((s * x * (.6 + .75 * t), 4 + y + 5.5 * t + np.sin(k * 2 + v) * 2 * t, k % 2), size), .5, 1.5, k), "sand", f"puff{k % 3}", .05 - .16 * t)
        return P, []
    return f


# --- fire

BURN = [.42, .8, 1.0, 1.05, 1.0, .95, .7, .36]


def fire(v):
    def f(anim, i, yaw):
        P = Parts()
        flame(P, (0, 1), BURN[i] * (1.12 if v else .95), phase=i * np.pi / 2 + v * 2, lean=(-.12 if v else .1) * np.sin(i * 1.6), hot=-.12)
        return P, []
    return f


# how big, how far out its lobes are, how hot (0: only smoke) and how much of each lobe is left
BLAST = [(11, .2, 1.0, 1), (20, .55, .9, 1), (26, .75, .75, 1), (29, .9, .55, 1), (31, 1.0, .32, .9), (32, 1.08, .12, .74), (33, 1.16, 0, .54), (34, 1.24, 0, .34)]


def blast(anim, i, yaw, scale=1.0, lobes=24, thrown=11):
    """A burst of fire that turns into smoke from the outside in."""
    P = Parts()
    size, out, hot, left = BLAST[i]
    size *= scale
    c = V(0, (25 + i) * scale, 0)

    def glow(p):
        d = p - c
        a = np.arctan2(d[:, 1], d[:, 0])
        far = np.hypot(d[:, 0], d[:, 1]) / size
        return .34 * hot - .62 * far ** 1.4 + .16 * np.sin(a * 7 + i) * np.sin(p[:, 0] * .5 + p[:, 1] * .4 + i)

    for k in range(lobes):
        a, ring_ = k * 2.39996 + .4, np.sqrt((k + .5) / lobes)
        far = size * ring_ * .8 * out
        r = size * (.36 - .12 * ring_ + .05 * np.sin(k * 5.1)) * left * (1 if ring_ > .45 or hot > .3 else .55)
        at = c + V(np.cos(a) * far, np.sin(a) * far * .88, 7 * (1 - ring_) + 2 * np.sin(k * 3.7))
        lobe = rough(ball(at, r), r * .16, max(1.6, r * .42), k)
        # The outside cools first, and not all of it at once.
        if hot > .5 * ring_ + .28 * ((k * 5) % 7) / 6:
            P.add(lobe, "ember", f"lobe{k % 5}", .16, None, glow)
        elif r > .8:
            P.add(lobe, "ash", f"smoke{k % 5}", .02 + .1 * hot, ("ember", lambda p, n=k: np.sin(p[:, 0] * .9 + n) * np.sin(p[:, 1] * .8 + n) > 1.05 - hot * 1.6))
    if i <= 4:
        for k in range(thrown):  # thrown out: long at first, then loose embers
            a = k * 2 * np.pi / thrown + .3
            far = size * (1.02 + .1 * ((k * 4) % 5) / 4)
            d = V(np.cos(a), np.sin(a) * .9, 0)
            P.add(capsule(c + d * far * (.6 if i < 3 else .97) + V(0, 0, -3), c + d * far * (1.12 if i < 3 else 1.0) + V(0, 0, -3), (2.4, 2.8, 2.2, 1.2, .9)[i], .4), "ember", "sparks", .12)
    return P, []


def pop(anim, i, yaw):
    """The same burst for one body: a small one is drawn small, never a big one shrunk."""
    return blast(anim, i, yaw, .6, 15, 8)


def spark(anim, i, yaw):
    """An ember that flies and cools."""
    P = Parts()
    P.add(ball((0, 0, 0), (1.7, 1.6, 1.5, 1.3, 1.0)[i]), "ember", "spark", (.42, .28, .1, -.1, -.3)[i])
    return P, []


# --- liquids: a crown that jumps, opens and falls, and loose drops

LIQUIDS = {"oil": ("gleam", -.55), "blood": ("blood", -.08)}  # ramp, light
CROWN = [(5, 6, 1), (9, 15, 1), (13, 20, .95), (16.5, 18, .8), (19.5, 11, .62), (22, 4, .45)]  # how wide, how tall, how thick


def crown(ramp, light, v):
    def f(anim, i, yaw):
        P = Parts()
        wide, tall, thick = CROWN[i]
        jets = []
        for k in range(9):
            a = k * 2 * np.pi / 9 + .35 + v * .4
            d, up = V(np.cos(a), 0, np.sin(a)), .45 + .55 * np.sin(k * 2.3 + v * 2) ** 2
            # each jet bends outwards as it rises
            foot, knee = d * wide * .72 + V(0, 1.4, 0), d * wide * .92 + V(0, tall * up * .55, 0)
            tip = d * (wide + tall * .3) + V(0, tall * up, 0)
            jets += [capsule(foot, knee, 3.1 * thick, 2.0 * thick), capsule(knee, tip, 2.0 * thick, .9 * thick)]
            if i > 0 and k % 2 == v:
                far = 1.6 + 1.5 * i
                P.add(ball(tip + d * far * .5 + V(0, far * (1.0 - .27 * i), 0), 1.8 - .16 * i), ramp, f"drop{k % 3}", light + .1)
        P.add(melt(2.6, ring((0, 1.4, 0), wide * .74, 2.4 * thick), *jets), ramp, "crown", light)
        return P, []
    return f


def bead(ramp, light, v):
    def f(anim, i, yaw):
        P = Parts()
        r = (1.9, 2.5)[v]
        P.add(ellipsoid((0, 0, 0), (r * (.8, 1, 1.15, 1)[i], r * (1.35, 1, .85, 1)[i], r)), ramp, "drop", light + .1)
        return P, []
    return f


def meteor(anim, i, yaw):
    """A burning rock on its way down to the left, its fire streaming behind it."""
    P = Parts()
    c, ph = V(-9, 14, 0), i * np.pi / 2
    back = V(.5, .866, 0)
    side = V(.866, -.5, 0)
    P.add(rough(ball(c, 10.4), 1.5, 4.2, 1), "ash", "rock", .1,
          ("ember", lambda p: np.abs(np.sin(p[:, 0] * .42 + 1.3 * np.sin(p[:, 1] * .35)) * 3 + p[:, 2] * .22 - 1.6 + .3 * np.sin(ph)) < .5))
    P.add(melt(3, ball(c + V(0, 0, -4), 11.6), ball(c + back * 5 + V(0, 0, -4), 10.4)), "ember", "halo", .0, None, lambda p: .1 - .02 * np.hypot(p[:, 0] - c[0], p[:, 1] - c[1]))
    for k, (off, ln, r) in enumerate(((0, 50, 8.4), (6.4, 36, 5.2), (-6.4, 38, 5.2), (3.4, 45, 5.0), (-3.4, 43, 5.4), (9.4, 24, 3.0), (-9.4, 25, 3.0))):
        w = np.sin(ph + k * 2.1)
        a, b = c + side * off + V(0, 0, -5 + k % 3), c + back * (ln + w * 5) + side * (off * .75 + w * 2.4) + V(0, 0, -5 + k % 3)
        P.add(capsule(a, b, r, .4), "ember", f"tail{k % 3}", .0, None, lambda p: .3 - .0125 * np.hypot(p[:, 0] - c[0], p[:, 1] - c[1]))
    return P, []


def piece(name, size, f, frames, fps, **kw):
    return Asset(name, "sprites/effects", size, f, anims=[("default", frames, fps)], frames=False, **{"foot": 4, **kw})


ASSETS = (
    [piece(f"ice_{v}", (28, 40), ice(v), 8, 15, foot=7) for v in range(3)]
    + [piece(f"slab_{v}", (34, 28), broken(v), 6, 15, foot=7) for v in range(3)]
    + [piece(f"stone_{v}", (12, 12), stone(v), 4, 15, foot=6) for v in range(2)]
    + [piece(f"dust_{v}", (28, 24), dust(v), 6, 12, outline=False) for v in range(2)]
    + [piece(f"fire_{v}", (20, 26), fire(v), 8, 12) for v in range(2)]
    + [piece(f"{name}_{v}", (68, 44), crown(*look, v), 6, 15, foot=13) for name, look in LIQUIDS.items() for v in range(2)]
    + [piece(f"{name}_drop_{v}", (10, 10), bead(*look, v), 4, 15, foot=5) for name, look in LIQUIDS.items() for v in range(2)]
    + [piece("pop", (52, 46), pop, 8, 15, outline=False), piece("spark", (6, 6), spark, 5, 12, outline=False, foot=3)]
    + [piece("blast", (80, 72), blast, 8, 15, outline=False, foot=6), piece("meteor", (64, 84), meteor, 4, 12)]
)
