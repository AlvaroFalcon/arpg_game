"""Portraits: the bust of each class, from the very model of its sprite seen close, with a finer face."""
import numpy as np

from asset import Asset
from figures.classes import LOOKS
from kit import Body
from sculpt import OUTLINE, RAMPS, Stamp, box, capsule, cylinder, ellipsoid, gem, ring, turned, unit

ZOOM = 2.75

# Half a face, from the temple to the nose; the other half mirrors it.
EYES = ["....BBBBBB...", "...BBBBBBBB..", ".............", "....KKKKKKK..", "..KKKKKKKKKK.", "..KKwiiiiwKK.", "...KwiIIiwK..", "....wIIJIw...", "....wwJJww...", ".....bbbbb..."]
NOSE = [".............", "............c", "...........cb"]
MOUTH = [".............", ".........bmmm", "...........bb"]


class Bust(Body):
    """A Body whose face is drawn at the portrait's size: a longer jaw, eyes with an iris, a mouth."""

    def head(self, skin="skin", r=(5.3, 5.2, 5.1), y=25.6):
        super().head(skin, r, y)
        self.parts[-1].light = .13
        self.add(ellipsoid(self.H(0, -3.0, .9), (4.0, 3.9, 4.1)), skin, "head", .13)

    def aim(self, rest=None):
        return unit(-.5, .82, -.3)  # weapons lean outwards, clear of the face

    def face(self, iris, skin="skin", brow="hair_dark", mouth=True, masked=None, dy=-1):
        s, e = RAMPS[skin], RAMPS[iris]
        lg = {"K": OUTLINE, "B": RAMPS[brow][1], "b": s[1], "c": s[2], "d": s[3], "e": s[4], "i": e[0], "I": e[1], "J": e[2], "w": RAMPS["white"][3], "W": RAMPS["white"][4], "m": s[0]}
        half = EYES + ([] if masked else NOSE + (MOUTH if mouth else []))
        rows = [list(r + r[::-1]) for r in half]
        for left in (5, 17):  # one glint per eye, on the side of the light
            rows[6][left], rows[5][left] = "W", "W"
        self.stamps.append(Stamp(["".join(r) for r in rows], lg, tuple(self.H(0, 0)), -13, -4, {"head"}))


def arcanist(b):
    """The Arcanist, after his hand-drawn sheet: the big hat, brown hair, a blue coat edged in gold."""
    b.torso("navy", ("gold", lambda p: (np.abs(np.abs(p[:, 0]) - 1.5) < .3) & (p[:, 2] > 0)), light=.03)
    b.belt("gold")
    b.arms("navy", "navy", cuff="gold", pad="navy", pad_trim="gold", pad_size=(2.7, 1.8, 2.5), light=.04)
    b.collar("red", 2.8, 1.35)
    b.add(ellipsoid(b.at(0, 17.2, 3.4), (1.0, 1.2, .8)), "gold", "clasp", .05)
    for k in (-1, 1):
        b.add(turned(box(b.at(k * 2.6, 17.8, 2.4), (1.5, 1.5, .5), .4), b.at(k * 2.6, 17.8, 2.4), "z", k * 35), "navy", f"lapel{k}", .16, ("gold", lambda p, y=b.y(16.7): p[:, 1] + np.abs(p[:, 0]) * .2 < y + .6))
    b.head()
    b.hair("hair_brown", 1.4, 1.02, light=-.08)
    b.spikes("hair_brown", [((-5, 0, 1), (-6.4, -4.4, 2), 1.7), ((5, 0, 1), (6.4, -4.4, 2), 1.7), ((-5.4, 1, -1), (-7.4, -2.6, 0), 1.6), ((5.4, 1, -1), (7.4, -2.6, 0), 1.6),
                            ((-1.6, 3.4, 4.6), (-.4, -.6, 5.8), 1.2), ((1.4, 3.4, 4.6), (2.2, .4, 5.6), 1.1)], light=-.05)
    brim = lambda p: np.maximum(np.hypot(p[..., 0], p[..., 2] * 1.05) - 11.6, np.abs(p[..., 1] - b.hy - 3.6 + .012 * p[..., 0] ** 2 - .004 * p[..., 2] ** 2) - .42) * .8
    b.add(brim, "navy", "brim", .04, ("gold", lambda p: np.hypot(p[:, 0], p[:, 2] * 1.05) > 11.0))
    b.add(cylinder(b.H(0, 6.4, -.4), 6.2, 3.0, .6, top=5.0), "navy", "hat", .06, None, lambda p: .07 * np.sin(p[:, 0] * 1.1 + p[:, 1]))
    b.add(capsule(b.H(0, 9, -.4), b.H(1.4, 15, -1), 4.8, 2.4), "navy", "hat", .06, None, lambda p: .07 * np.sin(p[:, 0] * 1.1 + p[:, 1] * 1.3))
    b.add(ring(b.H(0, 4.8, -.4), 6.0, .9), "leather", "band", .06, ("gold", lambda p, y=b.hy + 4.8: np.abs(np.abs(p[:, 1] - y) - .7) < .22))
    b.add(gem(b.H(0, 5.0, 5.8), 1.7, 2.0, None, 4), "gold", "buckle", .04)
    b.add(gem(b.H(0, 5.0, 6.8), 1.0, 1.2, None, 4), "blood", "gem", .2)
    b.face("hair_brown", brow="hair_brown")


def bust(look):
    def f(anim, i, yaw):
        b = Bust("still")
        look(b)
        return b.done()
    return f


ASSETS = [Asset(n, "portraits", (64, 64), bust(f), foot=-14 * ZOOM, zoom=ZOOM, pitch=9, frames=False, edges=True) for n, f in {**LOOKS, "player": arcanist}.items()]
