"""The mouse pointers (GameCursor.cs). Their hotspots are pixels of these canvases: keep both in step."""
import numpy as np

from asset import Asset
from sculpt import V, ball, box, capsule, ellipsoid, gem, slab, turned, union
from shapes import Parts, blade, hilt


def arrow(ramp, gem_ramp, light):
    """Bone with a red stone; red over what can be pressed, like the interface's own strokes."""
    def f(anim, i, yaw):
        P = Parts()
        # The canvas is 26x36 with (0, 0) in its middle: the tip is its top left corner.
        P.add(slab([(-11.6, 16.4), (-11.6, -8.6), (-6.0, -3.6), (-2.2, -13.6), (2.6, -11.8), (-1.2, -2.0), (7.4, -1.4)], 0, 1.4, 1.6), ramp, "arrow", light)
        P.add(gem((-7.4, 3.6, 2), 2.0, 2.6, None, 4), gem_ramp, "gem", .02)
        return P, []
    return f


def attack(anim, i, yaw):
    P = Parts()
    d, _ = blade(P, (5.4, -5.4), (-14.8, 14.8), 2.0, light=.12)
    hilt(P, (5.8, -5.8), d, 4.4, 7.0, pommel=1.7)
    return P, []


def grab(anim, i, yaw):
    """An open gauntlet."""
    P = Parts()
    P.add(ellipsoid((.6, -3.4, 0), (7.0, 6.4, 3.4)), "leather", "palm", .12)
    for k, (x, top, lean) in enumerate(((-4.6, 8.4, -.8), (-.8, 11.8, -.2), (3.0, 10.4, .4), (6.4, 6.4, 1.2))):
        P.add(capsule((x, -1, .4), (x + lean, top, .4), 1.95, 1.6), "leather", f"finger{k}", .16)
        P.add(box((x + lean * .4, 3.0 if k < 3 else 1.4, 1.8), (1.5, 1.3, .9), .4), "silver", f"finger{k}", .04)
    P.add(capsule((-5, -4.6, .8), (-10.6, 2.2, .8), 2.3, 1.7), "leather", "thumb", .18)
    P.add(box((1, -11.4, 0), (6.4, 2.4, 3.8), .8), "silver", "cuff", .04, ("blood", lambda p: np.abs(p[:, 1] + 9.8) < .6))
    P.add(gem((.8, -3.8, 3.4), 2.0, 2.4, None, 4), "blood", "gem", .2)
    return P, []


ASSETS = [
    Asset("cursor_arrow", "ui/cursors", (26, 36), arrow("bone", "blood", .20), foot=18, pitch=0, frames=False),
    Asset("cursor_hover", "ui/cursors", (26, 36), arrow("blood", "bone", .02), foot=18, pitch=0, frames=False),
    Asset("cursor_attack", "ui/cursors", (32, 32), attack, foot=16, pitch=0, frames=False),
    Asset("cursor_grab", "ui/cursors", (32, 32), grab, foot=15, pitch=0, frames=False),
]
