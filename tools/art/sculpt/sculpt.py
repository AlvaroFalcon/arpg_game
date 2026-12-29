"""Sculpts the game's art from code and turns it into pixel art (docs/design/art-pipeline.md -> "Sculpted sprites").

A model is a list of Part: signed distance functions (SDF: a function that says how far a point
is from a surface) with a material, which is a ramp of palette.json, and a group. `render`
ray-marches them with an orthographic camera and reduces the result to game pixels: every pixel
takes the dominant material's tone for its light, groups are separated by a dark inner line, and
the silhouette gets the shared outline. One model unit is one art pixel; x is right, y up, z towards
the camera; feet at y = 0. Only numpy, no randomness: the same source always gives the same pixels.
"""
from __future__ import annotations

import json
from dataclasses import dataclass, field
from pathlib import Path
from typing import Callable, Optional

import numpy as np

Sdf = Callable[[np.ndarray], np.ndarray]
_PALETTE = json.loads((Path(__file__).with_name("palette.json")).read_text())


def rgb(h: str) -> tuple[int, int, int]:
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


RAMPS = {name: [rgb(c) for c in ramp] for name, ramp in _PALETTE["ramps"].items()}
OUTLINE = rgb(_PALETTE["outline"])
COLOURS = {OUTLINE, *(c for ramp in RAMPS.values() for c in ramp)}
# Light of their own: small features that must survive the reduction to pixels, and never get an inner line.
GLOW = set(_PALETTE["glow"])
STRONG = {**{r: 2.2 for r in GLOW}, "void": 2.2}


@dataclass
class Part:
    sdf: Sdf
    ramp: str
    group: str
    light: float = 0.0  # brightens (+) or darkens (-) the part
    vein: object = None  # (ramp, mask) or a list of them: cracks, planks, trims
    shade: Optional[Callable[[np.ndarray], np.ndarray]] = None  # extra light per point: fur, grain, leaves
    box: tuple = field(default=None, repr=False)  # bounds, found by bounds()


@dataclass
class Stamp:
    """Pixels drawn by hand over the model (faces, ribs): rows of characters, '.' is transparent."""
    rows: list[str]
    legend: dict[str, tuple[int, int, int]]
    anchor: tuple[float, float, float]  # model point the offset is measured from, so it follows the pose
    dx: int
    dy: int
    only: Optional[set[str]] = None  # draw only over these groups (None: anywhere)


# ---------------------------------------------------------------- shapes

def V(*a) -> np.ndarray:
    return np.array(a, float)


def unit(*a) -> np.ndarray:
    return V(*a) / np.linalg.norm(V(*a))


def ellipsoid(c, r) -> Sdf:
    c, r = V(*c), V(*r)

    def f(p):
        q = (p - c) / r
        k0, k1 = np.linalg.norm(q, axis=-1), np.linalg.norm(q / r, axis=-1) + 1e-9
        return k0 * (k0 - 1) / k1
    return f


def ball(c, r) -> Sdf:
    return ellipsoid(c, (r, r, r))


def capsule(a, b, ra, rb=None) -> Sdf:
    a, b = V(*a), V(*b)
    rb = ra if rb is None else rb
    d = b - a
    length2 = max(d @ d, 1e-9)

    def f(p):
        t = np.clip(((p - a) @ d) / length2, 0, 1)
        return np.linalg.norm(p - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
    return f


def box(c, half, r=0.3) -> Sdf:
    c, half = V(*c), V(*half)

    def f(p):
        q = np.abs(p - c) - half + r
        return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - r
    return f


def cylinder(c, radius, half, r=0.2, top=None, sz=1.0) -> Sdf:
    """Standing on y: barrels, posts, pots. `top`: another radius at the upper end."""
    c = V(*c)
    top = radius if top is None else top

    def f(p):
        q = (p - c) / V(1, 1, sz)
        t = np.clip((q[..., 1] / half + 1) / 2, 0, 1)
        d = np.stack([np.hypot(q[..., 0], q[..., 2]) - (radius + (top - radius) * t), np.abs(q[..., 1]) - half], -1) + r
        return (np.linalg.norm(np.maximum(d, 0), axis=-1) + np.minimum(d.max(-1), 0) - r) * min(sz, 1) * .9
    return f


def ring(c, radius, r, sy=1.0, sz=1.0) -> Sdf:
    """A lying torus: belts, ribs, bands."""
    c = V(*c)

    def f(p):
        q = (p - c) / V(1, sy, sz)
        return np.hypot(np.hypot(q[..., 0], q[..., 2]) - radius, q[..., 1]) * min(sy, sz, 1) - r
    return f


def hoop(c, radius, r, sy=1.0) -> Sdf:
    """A torus facing the camera: rings, frames, shield rims."""
    c = V(*c)

    def f(p):
        q = (p - c) / V(1, sy, 1)
        return np.hypot(np.hypot(q[..., 0], q[..., 1]) - radius, q[..., 2]) * min(sy, 1) - r
    return f


def cloth(c, height, r0, r1, thick=0.6, tear=0.0, folds=7, phase=0.0, sz=1.0, cut=None) -> Sdf:
    """A hollow cone hanging from c: skirts and capes, with a torn hem. `cut(q)` < 0 is kept."""
    c = V(*c)

    def f(p):
        q = (p - c) / V(1, 1, sz)
        a = np.arctan2(q[..., 0], q[..., 2])
        t = np.clip(-q[..., 1] / height, 0, 1)
        radius = r0 + (r1 - r0) * t + tear * 0.35 * t * np.sin(folds * a + phase)
        d = np.abs(np.hypot(q[..., 0], q[..., 2]) - radius) - thick
        hem = -(q[..., 1] + height + tear * (np.sin(folds * a + phase) + 0.6 * np.sin(2.3 * folds * a)))
        d = np.maximum(np.maximum(d, q[..., 1]), hem)
        return (np.maximum(d, cut(q)) if cut else d) * 0.7
    return f


def disc(c, radius, thick, dome=0.03) -> Sdf:
    """A round shield facing the camera."""
    c = V(*c)

    def f(p):
        x, y, z = (p[..., i] - c[i] for i in range(3))
        return np.maximum(np.hypot(x, y) - radius, np.abs(z + (x * x + y * y) * dome) - thick) * 0.8
    return f


def slab(points, z=0.0, half=0.8, bevel=0.0) -> Sdf:
    """A flat shape cut out of a board facing the camera: `points` is its (x, y) polygon.
    `bevel` slopes its edges, so blades, stars and gems catch the light."""
    v = np.array(points, float)
    n = np.roll(v, -1, 0)

    def f(p):
        q = p[..., :2]
        d = np.full(q.shape[:-1], np.inf)
        inside = np.zeros(q.shape[:-1], bool)
        for a, b in zip(v, n):
            e, w = b - a, q - a
            k = w - e * np.clip((w @ e) / max(e @ e, 1e-9), 0, 1)[..., None]
            d = np.minimum(d, (k * k).sum(-1))
            up = (a[1] <= q[..., 1]) != (b[1] <= q[..., 1])
            side = (b[0] - a[0]) * (q[..., 1] - a[1]) / (b[1] - a[1] if b[1] != a[1] else 1e-9) + a[0]
            inside ^= up & (q[..., 0] < side)
        d = np.sqrt(d) * np.where(inside, -1, 1)
        thick = np.abs(p[..., 2] - z) - half
        return np.maximum(d, thick + (np.maximum(d + bevel, 0) if bevel else 0)) * (0.7 if bevel else 1)
    return f


def gem(c, r, up, down=None, sides=6, turn=0.0, sz=1.0) -> Sdf:
    """A cut stone: `sides` flat faces that meet at a point above and one below."""
    c = V(*c)
    down = up if down is None else down
    angles = np.radians(turn) + 2 * np.pi * np.arange(sides) / sides
    faces = [unit(np.sin(a) / r, 1 / h, np.cos(a) / r / sz) for a in angles for h in (up, -down)]
    offsets = [1 / np.linalg.norm(V(np.sin(a) / r, 1 / h, np.cos(a) / r / sz)) for a in angles for h in (up, -down)]

    def f(p):
        q = p - c
        return np.max(np.stack([q @ n - o for n, o in zip(faces, offsets)]), 0)
    return f


def turned(f: Sdf, c, axis: str, deg: float) -> Sdf:
    """`f` rotated around the point c: 'x' tips it forwards, 'y' spins it, 'z' leans it sideways."""
    c, m = V(*c), _rot(axis, deg)
    return lambda p: f((p - c) @ m + c)


def moved(f: Sdf, dx=0.0, dy=0.0, dz=0.0, scale=1.0) -> Sdf:
    d = V(dx, dy, dz)
    return lambda p: f((p - d) / scale) * scale


def union(*fs: Sdf) -> Sdf:
    return lambda p: np.min(np.stack([f(p) for f in fs]), 0)


def melt(k: float, *fs: Sdf) -> Sdf:
    """A union whose seams flow into each other (flesh, slime, rock)."""
    def f(p):
        d = fs[0](p)
        for g in fs[1:]:
            e = g(p)
            h = np.clip(0.5 + 0.5 * (e - d) / k, 0, 1)
            d = e + (d - e) * h - k * h * (1 - h)
        return d
    return f


def carve(f: Sdf, *gs: Sdf) -> Sdf:
    def out(p):
        d = f(p)
        for g in gs:
            d = np.maximum(d, -g(p))
        return d
    return out


def meet(f: Sdf, g: Sdf) -> Sdf:
    return lambda p: np.maximum(f(p), g(p))


def above(f: Sdf, y: float) -> Sdf:
    return lambda p: np.maximum(f(p), y - p[..., 1])


def below(f: Sdf, y: float) -> Sdf:
    return lambda p: np.maximum(f(p), p[..., 1] - y)


def rough(f: Sdf, amount: float, size: float, seed: float = 0.0) -> Sdf:
    """`f` with an uneven surface: rock, bark, fur, foliage."""
    def g(p):
        q = p / size + seed
        n = (np.sin(q[..., 0] + 1.7 * np.sin(q[..., 1] * .9 + seed)) * np.sin(q[..., 1] * 1.1 + 1.3 * np.sin(q[..., 2] * .8))
             * np.sin(q[..., 2] * 1.2 + 1.5 * np.sin(q[..., 0] * .7 + seed)))
        return (f(p) - amount * n) * 0.75
    return g


# ---------------------------------------------------------------- render

def _rot(axis: str, deg: float) -> np.ndarray:
    a = np.radians(deg)
    c, s = np.cos(a), np.sin(a)
    return np.array({"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "y": [[c, 0, s], [0, 1, 0], [-s, 0, c]],
                     "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])


def bounds(parts: list[Part], reach: float) -> None:
    """Finds each part's bounding box on a coarse grid, so far parts are skipped (only speed: it changes no pixel)."""
    step = max(2.0, reach / 24)
    axis = np.arange(-reach, reach + step, step)
    grid = np.stack(np.meshgrid(axis, np.arange(-reach, reach * 1.6 + step, step), axis, indexing="ij"), -1).reshape(-1, 3)
    for part in parts:
        near = grid[part.sdf(grid) < step * 1.6]
        part.box = (near.min(0) - step, near.max(0) + step) if len(near) else (V(9e9, 9e9, 9e9), V(9e9, 9e9, 9e9))


def nearest(parts: list[Part], p: np.ndarray, cap: float) -> tuple[np.ndarray, np.ndarray]:
    """Distance to the model at each point (at most `cap`) and the part that gives it (-1: none within cap)."""
    d, who = np.full(len(p), cap), np.full(len(p), -1)
    for i, part in enumerate(parts):
        lo, hi = part.box
        gap = np.linalg.norm(np.maximum(np.maximum(lo - p, p - hi), 0), axis=-1)
        on = np.where(gap < d)[0]
        if len(on):
            e = part.sdf(p[on])
            closer = e < d[on]
            d[on[closer]], who[on[closer]] = e[closer], i
    return d, who


def _light(parts, point, normal, to_light, lum_floor=0.42):
    occlusion = np.ones(len(point))
    for step in (1.0, 2.5):
        occlusion -= 0.28 * np.clip(1 - nearest(parts, point + normal * step, step)[0] / step, 0, 1)
    shadow, reach = np.zeros(len(point), bool), np.full(len(point), 0.3)
    for _ in range(14):
        open_ = np.where(~shadow)[0]
        d = nearest(parts, point[open_] + normal[open_] * 0.4 + reach[open_, None] * to_light, 6.0)[0]
        shadow[open_] |= d < 0.05
        reach[open_] += np.maximum(d, 0.25)
    return np.clip(lum_floor + (1 - lum_floor) * (normal @ to_light), 0, 1) * occlusion * np.where(shadow, 0.68, 1)


def _normal(parts, p):
    n = np.stack([nearest(parts, p + e, 2.0)[0] - nearest(parts, p - e, 2.0)[0] for e in np.eye(3) * 0.05], -1)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9)


def _materials(parts, who, point, lum):
    """The ramp at each point, with the parts' veins and shades applied (changes `lum` in place)."""
    ramp = np.array([part.ramp for part in parts] + [""], object)[who]
    for i, part in enumerate(parts):
        if part.vein is None and part.shade is None:
            continue
        on = np.where(who == i)[0]
        if not len(on):
            continue
        if part.shade is not None:
            lum[on] += part.shade(point[on])
        for other, mask in ([part.vein] if isinstance(part.vein, tuple) else part.vein or []):
            hit = on[mask(point[on])]
            ramp[hit] = other
            if other in GLOW and part.ramp not in GLOW:
                lum[hit] = .18 + .42 * lum[hit]
    return ramp


def render(parts: list[Part], size: tuple[int, int], yaw: float = 0, stamps: tuple[Stamp, ...] | list[Stamp] = (),
           foot: float = 3, pitch: float = 18, light=(-0.5, 0.75, 0.6), samples: int = 5, zoom: float = 1.0,
           outline: bool = True) -> np.ndarray:
    """RGBA uint8 image of the model. `yaw`: 0 front, 90 facing right, 180 back. `foot`: empty rows under the
    feet (negative: cropped, as in a portrait). `zoom`: art pixels per model unit."""
    w, h = size
    ss = samples
    m = (_rot("x", pitch) @ _rot("y", yaw)).T  # camera -> model
    far = 1.5 * max(w, h) / zoom + max(0, -foot)
    xs = ((np.arange(w * ss) + .5) / ss - w / 2) / zoom
    ys = (h - foot - (np.arange(h * ss) + .5) / ss) / zoom
    gx, gy = np.meshgrid(xs, ys)
    n = gx.size
    origin = np.stack([gx.ravel(), gy.ravel(), np.full(n, far)], -1) @ m.T
    ray = V(0, 0, -1) @ m.T
    bounds(parts, max(w * .75, (h - foot) * .75, foot * 1.1) / zoom)

    # Sphere tracing: advance each ray by the distance to the nearest surface. Block by block, each
    # with only the parts whose box can be seen in it.
    corners = np.array([[[part.box[k & 1][0], part.box[k >> 1 & 1][1], part.box[k >> 2 & 1][2]] for k in range(8)] for part in parts])
    seen = np.clip(corners, -9e8, 9e8) @ m
    lo, hi = seen.min(1), seen.max(1)
    t, hit = np.zeros(n), np.full(n, -1)
    index = np.arange(n).reshape(h * ss, w * ss)
    side = 8 * ss
    for by in range(0, h * ss, side):
        for bx in range(0, w * ss, side):
            x0, x1, y1, y0 = xs[bx], xs[min(bx + side, w * ss) - 1], ys[by], ys[min(by + side, h * ss) - 1]
            some = [i for i in range(len(parts)) if lo[i, 0] <= x1 and hi[i, 0] >= x0 and lo[i, 1] <= y1 and hi[i, 1] >= y0]
            if not some:
                continue
            active = index[by:by + side, bx:bx + side].ravel()
            t[active] = max(0.0, far - max(hi[i, 2] for i in some))
            end = far - min(lo[i, 2] for i in some)
            for _ in range(90):
                q = origin[active] + t[active, None] * ray
                dist = np.stack([parts[i].sdf(q) for i in some])
                near = dist.argmin(0)
                d = dist[near, np.arange(len(active))]
                t[active] += d * 0.85
                touch = d < 0.03
                hit[active[touch]] = np.array(some)[near[touch]]
                active = active[~touch & (t[active] < end)]
                if not len(active):
                    break

    point = origin + t[:, None] * ray
    solid = np.where(hit >= 0)[0]
    p = point[solid]
    lum = np.zeros(n)
    lum[solid] = _light(parts, p, _normal(parts, p), m @ unit(*light))
    ramp = np.empty(n, object)
    ramp[:] = ""
    shaded = lum[solid]
    ramp[solid] = _materials(parts, hit[solid], p, shaded)
    lum[solid] = shaded

    # Reduce ss x ss samples to one pixel: the dominant (ramp, group) and its mean light.
    groups: dict[str, int] = {}
    for part in parts:
        groups.setdefault(part.group, len(groups))
    bias = np.array([part.light for part in parts] + [0.0])
    gid = np.array([groups[part.group] for part in parts] + [-1])
    hit2, lum2, t2, ramp2 = (a.reshape(h * ss, w * ss) for a in (hit, lum, t, ramp))
    group = np.full((h, w), -1)
    depth, tone, mat = np.zeros((h, w)), np.zeros((h, w), int), np.empty((h, w), object)
    covered = (hit2 >= 0).reshape(h, ss, w, ss).sum((1, 3))
    for y, x in zip(*np.where(covered >= ss * ss * 0.45)):
        cell = np.s_[y * ss:(y + 1) * ss, x * ss:(x + 1) * ss]
        ids = hit2[cell]
        inside = ids >= 0
        votes: dict[tuple[str, int], float] = {}
        for i, r in zip(ids[inside], ramp2[cell][inside]):
            votes[(r, gid[i])] = votes.get((r, gid[i]), 0) + STRONG.get(r, 1)
        r, g = max(votes, key=votes.get)
        chosen = inside & (ramp2[cell] == r) & (gid[ids] == g)
        value = lum2[cell][chosen].mean() + bias[ids[chosen]].mean()
        tone[y, x] = int(np.clip(np.floor(value * 5.3 - 0.45), 0, 4))
        mat[y, x], group[y, x], depth[y, x] = r, g, t2[cell][chosen].mean() * zoom

    out = np.zeros((h, w, 4), np.uint8)
    opaque = group >= 0
    around = ((0, 1), (1, 0), (0, -1), (-1, 0))
    for y, x in zip(*np.where(opaque)):
        behind = any(0 <= y + a < h and 0 <= x + b < w and opaque[y + a, x + b] and group[y + a, x + b] != group[y, x]
                     and depth[y, x] - depth[y + a, x + b] > 0.9 for a, b in around)
        out[y, x] = (*RAMPS[mat[y, x]][0 if behind and mat[y, x] not in GLOW else tone[y, x]], 255)
    for s in stamps:
        q = V(*s.anchor) @ m * zoom
        x0, y0 = int(round(q[0] + w / 2)) + s.dx, int(round(h - foot - q[1])) + s.dy
        allowed = None if s.only is None else {groups[g] for g in s.only if g in groups}
        for j, row in enumerate(s.rows):
            for i, c in enumerate(row):
                y, x = y0 + j, x0 + i
                if c == "." or not (0 <= y < h and 0 <= x < w) or (allowed is not None and group[y, x] not in allowed):
                    continue
                out[y, x] = (*s.legend[c], 255)
                opaque[y, x] = True
    if outline:
        for y, x in zip(*np.where(~opaque)):
            if any(0 <= y + a < h and 0 <= x + b < w and opaque[y + a, x + b] for a, b in around):
                out[y, x] = (*OUTLINE, 255)
    return out
