"""Pieces shared by the small art (icons, items, projectiles, cursors): blades, hilts, bolts, flames, drops,
stars, seen from the front around the middle of their canvas."""
from __future__ import annotations

import numpy as np

from sculpt import Part, V, ball, box, capsule, ellipsoid, gem, hoop, melt, ring, slab, turned, union


class Parts(list):
    def add(self, sdf, ramp, group, light=0.0, vein=None, shade=None):
        self.append(Part(sdf, ramp, group, light, vein, shade))


def posed(P, back):
    """The model moved as a whole: `back` takes a point of the space it is moved to back to where it was built."""
    out = Parts()
    for q in P:
        veins = [q.vein] if isinstance(q.vein, tuple) else q.vein or []
        out.add(lambda p, f=q.sdf: f(back(p)), q.ramp, q.group, q.light, [(r, lambda p, m=m: m(back(p))) for r, m in veins] or None,
                q.shade and (lambda p, f=q.shade: f(back(p))))
    return out


def _dir(a, b):
    d = V(b[0] - a[0], b[1] - a[1])
    length = np.linalg.norm(d)
    d = d / length
    return d, V(-d[1], d[0]), length


def blade(P, a, b, w=1.7, ramp="silver", group="blade", light=.08, point=2.6, z=0.0, vein=None, w2=None, half=.9):
    """A double-edged blade from a to b (x, y), with its fuller; `w2`: half width near the point."""
    d, n, length = _dir(a, b)
    a, b = V(*a), V(*b)
    w2 = w if w2 is None else w2
    s = b - d * min(length * .6, w2 * point)
    P.add(slab([a - n * w, s - n * w2, b, s + n * w2, a + n * w], z, half, min(w, w2) * .5), ramp, group, light, vein,
          lambda p: .2 * np.sign((p[:, :2] - a) @ n + .15) * (np.abs((p[:, :2] - a) @ n) > .35))
    return d, n


def hilt(P, a, d, guard=3.6, grip=4.6, ramp="gold", wrap="leather", pommel=1.3, thick=.95, z=0.0):
    """Guard at a, then grip and pommel away from the blade (which points along d)."""
    a, d, n = V(*a), V(*d), V(-d[1], d[0])
    at = lambda q: (q[0], q[1], z)
    P.add(capsule(at(a - d * .4), at(a - d * grip), thick), wrap, "grip", .04, ("leather" if wrap != "leather" else "wood", lambda p: np.abs(((p[:, :2] - a) @ d) % 1.7 - .85) < .3))
    P.add(capsule(at(a - n * guard), at(a + n * guard), thick * 1.1, thick * 1.1), ramp, "guard", .04)
    if pommel:
        P.add(ball(at(a - d * (grip + pommel * .5)), pommel), ramp, "pommel", .06)


def bolt(points, w=1.6, z=0.0, half=1.0):
    """A lightning bolt along the points, thinner at its ends."""
    fs = []
    for k, (a, b) in enumerate(zip(points[:-1], points[1:])):
        last = k == len(points) - 2
        fs.append(capsule((*a, z), (*b, z), w * (.55 if k == 0 else 1), w * (.25 if last else 1)))
    return union(*fs)


def flame(P, c, size=1.0, group="flame", ramp="ember", phase=0.0, lean=0.0, hot=.0):
    """A fire standing on c: tongues of different heights, hotter inside."""
    c = V(*c, 0)
    for k, (x, h, r) in enumerate(((0, 11, 3.4), (-3.4, 7, 2.6), (3.2, 8, 2.6), (-1.6, 9, 2.4))):
        w = np.sin(phase + k * 1.9)
        a, b = c + V(x, 0, k * .3) * size, c + V(x * .5 + w * 1.4 + lean * h, h, 0) * size
        P.add(capsule(a, b, r * size, .3 * size), ramp, group, hot, None,
              lambda p: .42 - .055 * np.hypot((p[:, 0] - c[0]) * 1.5, p[:, 1] - c[1]) / size)


def drop(c, r, tall=2.0, lean=0.0):
    """A drop hanging from its point."""
    x, y = c
    return melt(r * .5, ball((x, y, 0), r), capsule((x, y, 0), (x + lean, y + r * tall, 0), r * .75, .25))


def star(c, n, r, inner, turn=0.0, z=0.0, half=1.2, bevel=.9):
    a = np.radians(turn) + np.pi * np.arange(2 * n) / n
    return slab([(c[0] + (r if k % 2 == 0 else inner) * np.sin(t), c[1] + (r if k % 2 == 0 else inner) * np.cos(t)) for k, t in enumerate(a)], z, half, bevel)


def crystal(P, a, b, r=2.2, ramp="frost", group="crystal", light=-.12, sides=5, turn=20, z=0.0):
    """A pointed crystal growing from a to b."""
    d, _, length = _dir(a, b)
    base = V(a[0], a[1], z)
    lean = -np.degrees(np.arctan2(d[0], d[1]))
    P.add(turned(gem(base + V(0, length * .55, 0), r, length * .45, length * .6, sides, turn), base, "z", lean), ramp, group, light)
