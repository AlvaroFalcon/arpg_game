"""Sculpts a figure from code and turns it into pixel art (docs/design/art-pipeline.md -> "Sculpted sprites").

A figure is a list of Part: signed distance functions (SDF: a function that says how far a point
is from a surface) with a material, which is a ramp of palette.json, and a group. `render`
ray-marches them with an orthographic camera and reduces the result to game pixels: every pixel
takes the dominant material's tone for its light, groups are separated by a dark inner line, and
the silhouette gets the shared outline. One model unit is one art pixel; x is right, y up, z towards
the camera; feet at y = 0. Only numpy, no randomness: the same source always gives the same pixels.
"""
from __future__ import annotations

import json
from dataclasses import dataclass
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
# Small features that must survive the reduction to pixels, and never get an inner line.
STRONG = {"spirit": 2.2, "ember": 2.2, "void": 2.2}
GLOW = {"spirit", "ember"}


@dataclass
class Part:
    sdf: Sdf
    ramp: str
    group: str
    light: float = 0.0  # brightens (+) or darkens (-) the part
    vein: Optional[tuple[str, Callable[[np.ndarray], np.ndarray]]] = None  # (ramp, mask): cracks, planks, trims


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


def ellipsoid(c, r) -> Sdf:
    c, r = V(*c), V(*r)

    def f(p):
        q = (p - c) / r
        k0, k1 = np.linalg.norm(q, axis=-1), np.linalg.norm(q / r, axis=-1) + 1e-9
        return k0 * (k0 - 1) / k1
    return f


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


def ring(c, radius, r, sy=1.0, sz=1.0) -> Sdf:
    """A lying torus: belts, ribs, bands."""
    c = V(*c)

    def f(p):
        q = (p - c) / V(1, sy, sz)
        return np.hypot(np.hypot(q[..., 0], q[..., 2]) - radius, q[..., 1]) * min(sy, sz, 1) - r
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


def carve(f: Sdf, g: Sdf) -> Sdf:
    return lambda p: np.maximum(f(p), -g(p))


def above(f: Sdf, y: float) -> Sdf:
    return lambda p: np.maximum(f(p), y - p[..., 1])


# ---------------------------------------------------------------- render

def _rot(axis: str, deg: float) -> np.ndarray:
    a = np.radians(deg)
    c, s = np.cos(a), np.sin(a)
    return np.array({"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "y": [[c, 0, s], [0, 1, 0], [-s, 0, c]]}[axis])


def render(parts: list[Part], size: tuple[int, int], yaw: float = 0, stamps: tuple[Stamp, ...] | list[Stamp] = (),
           foot: int = 3, pitch: float = 18, light=(-0.5, 0.75, 0.6), samples: int = 5) -> np.ndarray:
    """RGBA uint8 image of the figure. `yaw`: 0 front, 90 facing right, 180 back. `foot`: empty rows under the feet."""
    w, h = size
    ss = samples
    m = (_rot("x", pitch) @ _rot("y", yaw)).T  # camera -> model
    far = 1.5 * max(w, h)
    xs = (np.arange(w * ss) + .5) / ss - w / 2
    ys = h - foot - (np.arange(h * ss) + .5) / ss
    gx, gy = np.meshgrid(xs, ys)
    n = gx.size
    origin = np.stack([gx.ravel(), gy.ravel(), np.full(n, far)], -1) @ m.T
    ray = V(0, 0, -1) @ m.T

    def scene(p):
        return np.min(np.stack([part.sdf(p) for part in parts]), 0)

    # Sphere tracing: advance each ray by the distance to the nearest surface.
    t, hit, active = np.zeros(n), np.full(n, -1), np.arange(n)
    for _ in range(70):
        dist = np.stack([part.sdf(origin[active] + t[active, None] * ray) for part in parts])
        near = dist.argmin(0)
        d = dist[near, np.arange(len(active))]
        t[active] += d * 0.85
        touch = d < 0.03
        hit[active[touch]] = near[touch]
        active = active[~touch & (t[active] < 2 * far)]
        if not len(active):
            break

    point = origin + t[:, None] * ray
    solid = np.where(hit >= 0)[0]
    p = point[solid]
    normal = np.stack([scene(p + e) - scene(p - e) for e in np.eye(3) * 0.05], -1)
    normal /= np.linalg.norm(normal, axis=1, keepdims=True) + 1e-9
    to_light = m @ (V(*light) / np.linalg.norm(V(*light)))
    occlusion = np.ones(len(solid))
    for step in (1.0, 2.5):
        occlusion -= 0.28 * np.clip(1 - scene(p + normal * step) / step, 0, 1)
    shadow, reach = np.zeros(len(solid), bool), np.full(len(solid), 0.3)
    for _ in range(14):
        d = scene(p + normal * 0.4 + reach[:, None] * to_light)
        shadow |= d < 0.05
        reach += np.maximum(d, 0.25)
    lum = np.zeros(n)
    lum[solid] = np.clip(0.42 + 0.58 * (normal @ to_light), 0, 1) * occlusion * np.where(shadow, 0.68, 1)

    ramp = np.array([part.ramp for part in parts] + [""], object)[hit]
    for i, part in enumerate(parts):
        if part.vein:
            on = np.where(hit == i)[0]
            on = on[part.vein[1](point[on])] if len(on) else on
            ramp[on] = part.vein[0]
            if part.vein[0] in GLOW:
                lum[on] = .18 + .42 * lum[on]

    # Reduce ss x ss samples to one pixel: the dominant (ramp, group) and its mean light.
    groups: dict[str, int] = {}
    for part in parts:
        groups.setdefault(part.group, len(groups))
    bias = np.array([part.light for part in parts] + [0.0])
    gid = np.array([groups[part.group] for part in parts] + [-1])
    hit2, lum2, t2, ramp2 = (a.reshape(h * ss, w * ss) for a in (hit, lum, t, ramp))
    group = np.full((h, w), -1)
    depth, tone, mat = np.zeros((h, w)), np.zeros((h, w), int), np.empty((h, w), object)
    for y in range(h):
        for x in range(w):
            cell = np.s_[y * ss:(y + 1) * ss, x * ss:(x + 1) * ss]
            ids = hit2[cell]
            inside = ids >= 0
            if inside.sum() < ss * ss * 0.45:
                continue
            votes: dict[tuple[str, int], float] = {}
            for i, r in zip(ids[inside], ramp2[cell][inside]):
                votes[(r, gid[i])] = votes.get((r, gid[i]), 0) + STRONG.get(r, 1)
            r, g = max(votes, key=votes.get)
            chosen = inside & (ramp2[cell] == r) & (gid[ids] == g)
            value = lum2[cell][chosen].mean() + bias[ids[chosen]].mean()
            tone[y, x] = int(np.clip(np.floor(value * 5.3 - 0.45), 0, 4))
            mat[y, x], group[y, x], depth[y, x] = r, g, t2[cell][chosen].mean()

    out = np.zeros((h, w, 4), np.uint8)
    opaque = group >= 0
    around = ((0, 1), (1, 0), (0, -1), (-1, 0))
    for y, x in zip(*np.where(opaque)):
        behind = any(0 <= y + a < h and 0 <= x + b < w and opaque[y + a, x + b] and group[y + a, x + b] != group[y, x]
                     and depth[y, x] - depth[y + a, x + b] > 0.9 for a, b in around)
        out[y, x] = (*RAMPS[mat[y, x]][0 if behind and mat[y, x] not in GLOW else tone[y, x]], 255)
    for s in stamps:
        q = V(*s.anchor) @ m
        x0, y0 = int(round(q[0] + w / 2)) + s.dx, int(round(h - foot - q[1])) + s.dy
        allowed = None if s.only is None else {groups[g] for g in s.only if g in groups}
        for j, row in enumerate(s.rows):
            for i, c in enumerate(row):
                y, x = y0 + j, x0 + i
                if c == "." or not (0 <= y < h and 0 <= x < w) or (allowed is not None and group[y, x] not in allowed):
                    continue
                out[y, x] = (*s.legend[c], 255)
                opaque[y, x] = True
    for y, x in zip(*np.where(~opaque)):
        if any(0 <= y + a < h and 0 <= x + b < w and opaque[y + a, x + b] for a, b in around):
            out[y, x] = (*OUTLINE, 255)
    return out
