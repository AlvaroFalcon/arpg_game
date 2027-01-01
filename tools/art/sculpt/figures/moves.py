"""The pieces of Blink, the Paladin's light and the totem (docs/design/skill-art.md): flashes, motes, a shaft of light, splinters."""
import numpy as np

from asset import Asset
from sculpt import V, ball, box, capsule, ellipsoid, rough, turned
from shapes import Parts, star


def flash(anim, i, yaw):
    """Where somebody comes out of the light: a star that opens across and closes to a point."""
    P = Parts()
    wide, tall = ((4, 6), (11, 13), (15, 9), (12, 5), (7, 3), (3, 2))[i]
    lit = (.4, .4, .25, .05, -.15, -.35)[i]
    for a, b, r in ((V(-wide, 0, 0), V(wide, 0, 0), 1), (V(0, -tall, 0), V(0, tall, 0), 1)):
        w = (1.2, 2.4, 2.0, 1.5, 1.1, .8)[i] * r
        P.add(capsule(a, (0, 0, 0), .25, w), "frost", "star", lit)
        P.add(capsule((0, 0, 0), b, w, .25), "frost", "star", lit)
    if 0 < i < 4:
        P.add(star((0, 0), 4, wide * .5, wide * .14, 45, .4, 1.4, 1.0), "spirit", "star", .1)
    P.add(ball((0, 0, 1.4), (2.0, 3.4, 2.8, 2.0, 1.4, .8)[i]), "spirit", "core", .4)
    return P, []


def mote(anim, i, yaw):
    P = Parts()
    P.add(star((0, 0), 4, (3.2, 2.7, 2.2, 1.6, 1.1)[i], (1.2, 1.1, .9, .8, .7)[i], 45 * (i % 2), 0, 1.2, .8), "spirit", "mote", (.35, .2, .05, -.1, -.25)[i])
    return P, []


def beam(anim, i, yaw):
    """The Paladin's: a shaft of light that comes down on who was hit."""
    P = Parts()
    w, low = ((.7, 22), (2.6, 0), (2.0, 0), (1.2, 0), (.6, 0))[i]
    top = (42, 42, 42, 40, 36)[i]
    P.add(capsule((0, low, 0), (0, top, 0), w, w * .45), "gleam", "beam", (.3, .4, .25, .0, -.2)[i])
    if i in (1, 2):
        for s in (-1, 1):
            P.add(capsule((s * (2.6 + i), 5, 1), (s * (2.8 + i), 17 + 8 * i, 1), .8, .3), "gleam", "side", .15 - .15 * i)
        P.add(ellipsoid((0, 1.4, 1), (9 - 2 * i, 2.2 - .4 * i, 1)), "gleam", "foot", .3 - .15 * i)
    return P, []


def splinter(v):
    """What a totem breaks into: a plank, a plume, a horn, and a chunk of a face with its eye. They turn as they fly."""
    def f(anim, i, yaw):
        P, Q = Parts(), Parts()
        if v == 0:
            Q.add(box((0, 0, 0), (6.2, 1.8, 1.4), .4), "wood", "chip", .1, None, lambda p: .1 * np.sin(p[:, 1] * 3 + p[:, 0] * .5))
        elif v == 1:
            Q.add(ellipsoid((0, 0, 0), (6.4, 1.9, .9)), "red", "chip", .14)
            Q.add(capsule((-7, 0, .6), (4, 0, .6), .5, .3), "gold", "quill", .1)
        elif v == 2:
            Q.add(capsule((-5, -1.6, 0), (1, 1.4, 0), 2.1, 1.6), "bone", "chip", .04)
            Q.add(capsule((1, 1.4, 0), (6, -.8, 0), 1.6, .5), "bone", "chip", .08)
        else:
            Q.add(rough(ellipsoid((0, 0, 0), (4.6, 4.0, 2.4)), .5, .9, 3), "wood", "chip", .04)
            Q.add(ball((.8, .6, 2.2), 1.5), "spirit", "eye", -.1)
        for q in Q:
            P.add(turned(q.sdf, (0, 0, 0), "z", 45 * i + 20 * v), q.ramp, q.group, q.light, None, None if v else q.shade)
        return P, []
    return f


def piece(name, size, f, frames, fps, **kw):
    return Asset(name, "sprites/effects", size, f, anims=[("default", frames, fps)], frames=False, **{"foot": 4, **kw})


ASSETS = [
    piece("flash", (36, 32), flash, 6, 18, foot=16, outline=False), piece("mote", (10, 10), mote, 5, 12, foot=5, outline=False),
    piece("beam", (24, 52), beam, 5, 16, outline=False),
    *(piece(f"splinter_{v}", (18, 18), splinter(v), 4, 14, foot=9) for v in range(4)),
]
