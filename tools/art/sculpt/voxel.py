"""Turns a sculpted model into voxels: a binary glTF the game shows in its 3D view (docs/design/art-pipeline.md
-> "Voxels"). One node per frame, `f0`, `f1`..., feet at the origin, one voxel = 1/16 of a unit, which on
screen is one art pixel. Colours travel per vertex in sRGB (scripts/View3D/VoxelLibrary.cs reads them so);
parts with a light of their own go to a second, unlit material.
"""
from __future__ import annotations

import json
import struct

import numpy as np

from sculpt import GLOW, RAMPS, Part, _materials, _normal, bounds, nearest, unit

VOXEL = 1 / 16
Model = tuple[np.ndarray, np.ndarray]  # colour index per voxel (0: empty) and the colours (r, g, b, glow)


def voxelize(parts: list[Part], size: tuple[int, int, int], low: float = 0.0) -> Model:
    """The model on a grid of size (x, y, z): solid inside, coloured on its skin. `low`: height of the first layer."""
    sx, sy, sz = size
    axes = [np.arange(sx) + .5 - sx / 2, np.arange(sy) + .5 + low, np.arange(sz) + .5 - sz / 2]
    grid = np.stack(np.meshgrid(*axes, indexing="ij"), -1).reshape(-1, 3)
    bounds(parts, max(sx, sy * 1.0, sz) * .75)
    solid = (nearest(parts, grid, 1.0)[0] < 0.2).reshape(size)
    pad = np.pad(solid, 1)
    hidden = np.ones(size, bool)
    for axis in range(3):
        for step in (-1, 1):
            hidden &= np.roll(pad, step, axis)[1:-1, 1:-1, 1:-1]
    skin = np.where((solid & ~hidden).ravel())[0]
    p = grid[skin]
    normal = _normal(parts, p)
    for _ in range(3):  # onto the surface, so each voxel takes the part one sees, not one buried under it
        p = p - normal * nearest(parts, p, 1.0)[0][:, None]
    who = nearest(parts, p, 2.0)[1]
    who = np.where(who < 0, 0, who)
    shade = np.ones(len(p))
    for step in (1.5, 4.0):
        shade -= 0.22 * np.clip(1 - nearest(parts, p + normal * step, step)[0] / step, 0, 1)
    lum = (0.5 + 0.2 * (normal @ unit(-0.4, 0.8, 0.5))) * shade + np.array([q.light for q in parts])[who]
    ramp = _materials(parts, who, p, lum)
    tone = np.clip(np.floor(lum * 5.3 - 0.45), 0, 4).astype(int)
    table: dict[tuple, int] = {}
    cells = np.zeros(size, np.int32).ravel()
    cells[np.where(solid.ravel())[0]] = -1
    for k, (r, t) in enumerate(zip(ramp, tone)):
        cells[skin[k]] = table.setdefault((*RAMPS[r][t], int(r in GLOW)), len(table) + 1)
    return cells.reshape(size), np.array(list(table), int).reshape(-1, 4)


def quads(cells: np.ndarray, floor: bool = False) -> list[tuple]:
    """Exposed faces merged into rectangles of one colour: (axis, side, layer, u0, v0, u1, v1, colour)."""
    out = []
    pad = np.pad(cells, 1)
    for axis in range(3):
        for side in (0, 1):
            if axis == 1 and side == 0 and not floor:
                continue  # nobody sees a prop from below
            behind = np.roll(pad, -1 if side else 1, axis)[1:-1, 1:-1, 1:-1]
            face = np.moveaxis(np.where((cells > 0) & (behind == 0), cells, 0), axis, 0)
            for layer in np.where(face.any((1, 2)))[0]:
                m = face[layer]
                runs: dict[tuple, list] = {}
                for u in range(m.shape[0]):
                    row = m[u]
                    cuts = np.concatenate([[0], np.where(np.diff(row))[0] + 1, [len(row)]])
                    now = {}
                    for a, b in zip(cuts[:-1], cuts[1:]):
                        if row[a]:
                            key = (a, b, row[a])
                            now[key] = runs.pop(key, u)
                    out += [(axis, side, layer, u0, a, u, b, c) for (a, b, c), u0 in runs.items()]
                    runs = now
                out += [(axis, side, layer, u0, a, m.shape[0], b, c) for (a, b, c), u0 in runs.items()]
    return out


def _surface(faces, origin, colours):
    pos, nor, col = [], [], []
    for axis, side, layer, u0, v0, u1, v1, c in faces:
        ua, va = [k for k in range(3) if k != axis]
        ring = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        n = [0, 0, 0]
        n[axis] = 1 if side else -1
        for u, v in ring:
            q = [0, 0, 0]
            q[axis], q[ua], q[va] = layer + side, u, v
            pos.append(q)
            nor.append(n)
            col.append(colours[c - 1][:3])
    return (np.array(pos, np.float32) + np.array(origin, np.float32)) * VOXEL, np.array(nor, np.float32), np.array(col, np.uint8)


def _wind(pos, nor):
    """Indices of each quad, turned so that its front faces along its normal."""
    n = len(pos) // 4
    base = np.arange(n)[:, None] * 4
    a, b, c = pos[0::4], pos[1::4], pos[2::4]
    good = (np.cross(b - a, c - a) * nor[0::4]).sum(1) > 0
    return np.where(good[:, None], base + [0, 1, 2, 0, 2, 3], base + [0, 2, 1, 0, 3, 2]).ravel()


def glb(models: list[Model], names: list[str], centre: bool = False, by_colour: bool = False, voxel: float = 1.0, floor: bool = False) -> bytes:
    """Packs one mesh per model. `centre`: the origin in the middle instead of at the feet (projectiles).
    `by_colour`: one material per colour instead of vertex colours (tileset walls, whose shader reads them)."""
    chunks, views, accessors, materials, index, meshes = [], [], [], [], {}, []
    length = 0

    def view(data: np.ndarray, target: int) -> int:
        nonlocal length
        raw = data.tobytes()
        raw += b"\0" * (-len(raw) % 4)
        views.append({"buffer": 0, "byteOffset": length, "byteLength": len(raw), "target": target})
        chunks.append(raw)
        length += len(raw)
        return len(views) - 1

    def accessor(data, kind, component, normalized=False):
        a = {"bufferView": view(data, 34963 if kind == "SCALAR" else 34962), "componentType": component, "count": len(data), "type": kind}
        if normalized:
            a["normalized"] = True
        if kind == "VEC3" and component == 5126:
            a |= {"min": data.min(0).tolist(), "max": data.max(0).tolist()}
        accessors.append(a)
        return len(accessors) - 1

    def material(key) -> int:
        if key not in index:
            m = {"name": key if isinstance(key, str) else "color_%02x%02x%02x" % key, "pbrMetallicRoughness": {"metallicFactor": 0, "roughnessFactor": 1}}
            if not isinstance(key, str):
                m["pbrMetallicRoughness"]["baseColorFactor"] = [*(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in (v / 255 for v in key)), 1]
            if key == "voxels_glow":
                m["extensions"] = {"KHR_materials_unlit": {}}
            index[key] = len(materials)
            materials.append(m)
        return index[key]

    for (cells, colours), name in zip(models, names):
        sx, sy, sz = cells.shape
        faces = quads(cells, floor or centre)
        groups: dict[object, list] = {}
        for f in faces:
            c = colours[f[7] - 1]
            groups.setdefault(tuple(int(v) for v in c[:3]) if by_colour else "voxels_glow" if c[3] else "voxels", []).append(f)
        primitives = []
        for key, some in sorted(groups.items(), key=lambda g: str(g[0])):
            pos, nor, col = _surface(some, (-sx / 2, -sy / 2 if centre else 0, -sz / 2), colours)
            pos = pos * voxel
            idx = _wind(pos, nor)
            wide = len(pos) > 65535
            attributes = {"POSITION": accessor(pos, "VEC3", 5126), "NORMAL": accessor(nor, "VEC3", 5126)}
            if not by_colour:
                rgba = np.concatenate([col, np.full((len(col), 1), 255, np.uint8)], 1)
                attributes["COLOR_0"] = accessor(rgba, "VEC4", 5121, True)
            primitives.append({"attributes": attributes, "indices": accessor(idx.astype(np.uint32 if wide else np.uint16), "SCALAR", 5125 if wide else 5123),
                               "material": material(key), "mode": 4})
        meshes.append({"name": name, "primitives": primitives})
    doc = {"asset": {"version": "2.0", "generator": "tools/art/sculpt"}, "scene": 0, "scenes": [{"nodes": list(range(len(names)))}],
           "nodes": [{"name": n, "mesh": i} for i, n in enumerate(names)], "meshes": meshes, "materials": materials,
           "buffers": [{"byteLength": length}], "bufferViews": views, "accessors": accessors}
    if any("extensions" in m for m in materials):
        doc["extensionsUsed"] = ["KHR_materials_unlit"]
    text = json.dumps(doc, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    body = b"".join(chunks)
    return (struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(text) + 8 + len(body)) + struct.pack("<II", len(text), 0x4E4F534A) + text
            + struct.pack("<II", len(body), 0x004E4942) + body)
