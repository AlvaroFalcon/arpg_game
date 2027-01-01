#!/usr/bin/env python3
"""Builds the sculpted art into the game (docs/design/art-pipeline.md -> "Sculpted sprites").

  python3 tools/art/sculpt/build.py                 # everything (several minutes)
  python3 tools/art/sculpt/build.py skeleton props  # by sprite, or every sprite of a module of figures/
  python3 tools/art/sculpt/build.py --stale         # only what changed since it was last built
  python3 tools/art/sculpt/build.py --preview DIR   # also an enlarged sheet per module, next to the Arcanist
  python3 tools/art/sculpt/build.py --try DIR NAMES # only the preview, first frame of each view: quick, writes nothing
  python3 tools/art/sculpt/build.py --check         # writes nothing: fails if a sprite is not what its source gave
                                                    # (built.json) or breaks the style contract (scripts/check_all.sh)

Needs numpy and Pillow. Re-import in Godot after a build.
"""
from __future__ import annotations

import argparse
import hashlib
import importlib
import json
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from pathlib import Path

os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")  # one process per core already
import numpy as np  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
sys.path.insert(0, str(HERE))
from asset import Asset  # noqa: E402
from sculpt import COLOURS, render  # noqa: E402
from voxel import glb, voxelize  # noqa: E402

BUILT = HERE / "built.json"  # what each sprite was built from, so --check needs no rendering
SHARED = ("palette.json", "sculpt.py", "voxel.py")
BACKDROP = (58, 56, 66, 255)
TILE = 32


@lru_cache
def catalogue() -> dict[str, tuple[Asset, str]]:
    """Every asset by its path under assets/, with the module that declares it."""
    out = {}
    for path in sorted((HERE / "figures").glob("*.py")):
        if path.stem != "__init__":
            for asset in importlib.import_module(f"figures.{path.stem}").ASSETS:
                assert asset.path not in out, f"{asset.path} is declared twice"
                out[asset.path] = (asset, path.stem)
    return out


def base(asset: Asset) -> Path:
    return REPO / "assets" / asset.path


def model_path(asset: Asset) -> Path:
    return (REPO / "assets" / asset.path.replace("sprites/", "voxels/", 1)).with_suffix(".glb")


def plan(asset: Asset) -> tuple[list[tuple], list[tuple]]:
    """Frames in sheet order as (animation, index, yaw), and (animation, fps, loops, first frame, count)."""
    jobs, anims = [], []
    for suffix, yaw in asset.views:
        for anim, count, fps, *loops in asset.anims:
            anims.append((anim + suffix, fps, loops[0] if loops else True, len(jobs), count))
            jobs += [(anim, i, yaw) for i in range(count)]
    return jobs, anims


def pixels(args) -> np.ndarray:
    path, anim, i, yaw = args
    a = catalogue()[path][0]
    if a.draw:
        return a.draw(anim, i, yaw)
    parts, stamps = a.frame(anim, i, yaw)
    return render(parts, a.size, yaw, stamps, a.foot, a.pitch, zoom=a.zoom, outline=a.outline)


def cells(args):
    path, anim, i, yaw = args
    a = catalogue()[path][0]
    return voxelize(a.frame(anim, i, yaw)[0], (a.size[0], a.size[1], a.voxels), -a.size[1] / 2 if a.lies else 0.0)


def sprite_frames(asset: Asset, anims, count: int) -> str:
    w, h = asset.size
    res = f"res://assets/{asset.path}"
    out = [f'[gd_resource type="SpriteFrames" load_steps={count + 2} format=3]\n',
           f'[ext_resource type="Texture2D" path="{res}.png" id="1_sheet"]\n']
    out += [f'[sub_resource type="AtlasTexture" id="AtlasTexture_f{i}"]\natlas = ExtResource("1_sheet")\n'
            f'region = Rect2({i * w}, 0, {w}, {h})\n' for i in range(count)]
    blocks = []
    for name, fps, loops, first, n in anims:
        frames = ", ".join(f'{{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_f{i}")\n}}' for i in range(first, first + n))
        blocks.append(f'{{\n"frames": [{frames}],\n"loop": {str(loops).lower()},\n"name": &"{name}",\n"speed": {fps}\n}}')
    out.append("[resource]\nanimations = [" + ", ".join(blocks) + "]\n")
    return "\n".join(out)


def scene(asset: Asset) -> str:
    first = asset.anims[0][0]
    if any(a[0] == "move" for a in asset.anims):
        first = "move"
    return (f'[gd_scene load_steps=2 format=3]\n\n[ext_resource type="SpriteFrames" '
            f'path="res://assets/{asset.path}.tres" id="1_frames"]\n\n'
            f'[node name="{asset.name.title().replace("_", "")}" type="AnimatedSprite2D"]\ntexture_filter = 1\n'
            f'sprite_frames = ExtResource("1_frames")\nanimation = &"{first}"\nautoplay = "{first}"\n')


def tileset(asset: Asset) -> str:
    rows = "".join(f"{x}:{y}/0 = 0\n" for y in range(asset.size[1] // TILE) for x in range(asset.size[0] // TILE))
    return (f'[gd_resource type="TileSet" load_steps=3 format=3]\n\n[ext_resource type="Texture2D" path="res://assets/{asset.path}.png" id="1_atlas"]\n\n'
            f'[sub_resource type="TileSetAtlasSource" id="TileSetAtlasSource_1"]\ntexture = ExtResource("1_atlas")\n'
            f'texture_region_size = Vector2i({TILE}, {TILE})\n{rows}\n[resource]\ntile_size = Vector2i({TILE}, {TILE})\n'
            f'sources/0 = SubResource("TileSetAtlasSource_1")\n')


def outputs(asset: Asset) -> list[Path]:
    """The files a build writes for it."""
    b = base(asset)
    files = [b.with_suffix(".png")]
    if asset.tiles:
        files += [b.with_name(f"{asset.name}_tileset.tres"), REPO / f"assets/voxels/tiles/{asset.name}.glb"]
    elif asset.frames:
        files += [b.with_suffix(".tres"), b.with_suffix(".tscn")]
    if asset.voxels:
        files.append(model_path(asset))
    return files


@lru_cache
def _text(path: Path) -> bytes:
    return path.read_bytes().replace(b"\r\n", b"\n")


def source_hash(module: str, picture: Path | None = None) -> str:
    """Of everything that decides an asset's pixels: its module, the kits it imports, the sculptor, the palette and its picture."""
    digest = hashlib.sha256()
    todo, seen = [HERE / "figures" / f"{module}.py"], set()
    while todo:
        path = todo.pop()
        if path in seen:
            continue
        seen.add(path)
        for name in re.findall(r"^(?:from|import) (\w+)", _text(path).decode(), re.M):
            if (HERE / f"{name}.py").exists() and name not in ("asset", "build"):
                todo.append(HERE / f"{name}.py")
    for path in sorted(seen | {HERE / s for s in SHARED}):
        digest.update(_text(path))
    if picture:
        digest.update(picture.read_bytes())
    return digest.hexdigest()[:16]


def output_hash(asset: Asset) -> str:
    digest = hashlib.sha256()
    for path in outputs(asset):
        if path.suffix == ".png":
            digest.update(np.array(Image.open(path).convert("RGBA")).tobytes())
        else:
            digest.update(path.read_bytes() if path.suffix == ".glb" else path.read_bytes().replace(b"\r\n", b"\n"))
    return digest.hexdigest()[:16]


def problems(path: str, built: dict) -> list[str]:
    """What is wrong with an asset's committed files: not what its source gave, or outside the style contract."""
    asset, module = catalogue()[path]
    if path not in built or not all(p.exists() for p in outputs(asset)):
        return ["not built"]
    found = []
    if built[path]["source"] != source_hash(module, asset.source):
        found.append("the source changed after the last build: run tools/art/sculpt/build.py --stale")
    if built[path]["output"] != output_hash(asset):
        found.append("its files were edited by hand: change the source and rebuild (a rebuild would lose the edit)")
    if not asset.voxels and asset.dir.startswith("sprites/") and model_path(asset).exists():
        found.append("it still has a voxel model, which the game would show instead: delete the .glb")
    art = np.array(Image.open(base(asset).with_suffix(".png")).convert("RGBA"))
    w, h = asset.size
    if art.shape[0] != h or art.shape[1] % w:
        return found + [f"the sheet is {art.shape[1]}x{art.shape[0]}, not frames of {w}x{h}"]
    if not set(np.unique(art[..., 3])) <= {0, 255}:
        found.append("half-transparent pixels")
    extra = {tuple(int(v) for v in c) for c in np.unique(art[art[..., 3] > 0][:, :3], axis=0)} - COLOURS
    if extra:
        found.append(f"{len(extra)} colours outside palette.json, e.g. #{'%02x%02x%02x' % sorted(extra)[0]}")
    frames = art.reshape(h, -1, w, 4)[..., 3]
    if not frames.any((0, 2)).all():
        found.append("an empty frame")
    if not asset.edges:
        # The outermost ring may hold outline, never body: a body pixel there means the shape goes on outside.
        rim = [art[0], art[-1] if asset.foot >= 1 else art[0], *(art[:, k::w].reshape(-1, 4) for k in (0, w - 1))]
        from sculpt import OUTLINE
        if any(((r[:, 3] > 0) & (r[:, :3] != OUTLINE).any(1)).any() for r in rim):
            found.append("a frame is cut off at its edge: enlarge its size")
    return found


def preview(module: str, sheets: list[tuple[Asset, list[np.ndarray]]], out: Path, scale: int = 5, width: int = 1500) -> None:
    out.mkdir(parents=True, exist_ok=True)
    hero = Image.open(REPO / "assets/sprites/player/player.png").convert("RGBA").crop((0, 0, 32, 48))
    limit, places = width // scale, []
    x, y, tall = 34, 0, 48
    for asset, frames in sheets:
        w, h = asset.size
        for k, f in enumerate(frames):
            if x + w > limit:
                x, y, tall = 0, y + tall + 8, 0
            places.append((f, x, y, h, asset.name if k == 0 else ""))
            x, tall = x + w + 1, max(tall, h)
        x += 3
    big = Image.new("RGBA", (limit, y + tall + 8), BACKDROP)
    big.alpha_composite(hero, (0, 0))
    for f, px, py, h, _ in places:
        big.alpha_composite(Image.fromarray(f), (px, py))
    big = big.resize((big.width * scale, big.height * scale), 0)
    text = ImageDraw.Draw(big)
    for _, px, py, h, label in places:
        text.text((px * scale + 2, (py + h) * scale + 3), label, fill=(220, 220, 220))
    big.convert("RGB").save(out / f"{module}.png")


def write(asset: Asset, frames, models) -> None:
    b = base(asset)
    b.parent.mkdir(parents=True, exist_ok=True)
    _, anims = plan(asset)
    Image.fromarray(np.concatenate(frames, 1)).save(b.with_suffix(".png"))
    if asset.tiles:
        b.with_name(f"{asset.name}_tileset.tres").write_text(tileset(asset))
        (REPO / f"assets/voxels/tiles/{asset.name}.glb").write_bytes(glb([asset.wall()], ["wall"], by_colour=True, voxel=16 / TILE))
    elif asset.frames:
        b.with_suffix(".tres").write_text(sprite_frames(asset, anims, len(frames)))
        b.with_suffix(".tscn").write_text(scene(asset))
    if asset.voxels:
        model_path(asset).parent.mkdir(parents=True, exist_ok=True)
        model_path(asset).write_bytes(glb(models, [f"f{i}" for i in range(len(models))], centre=asset.lies))


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("names", nargs="*", help="sprites or modules (default: all)")
    ap.add_argument("--check", action="store_true")
    ap.add_argument("--stale", action="store_true")
    ap.add_argument("--preview", type=Path, metavar="DIR")
    ap.add_argument("--try", type=Path, metavar="DIR", dest="trial")
    ap.add_argument("--all-frames", action="store_true", help="with --try: every frame")
    ap.add_argument("--anim", help="with --try: only the first frame of this animation (default: the first one)")
    a = ap.parse_args()
    everything = catalogue()
    paths = [p for p, (asset, module) in everything.items() if not a.names or {asset.name, module, p} & set(a.names)]
    unknown = [n for n in a.names if not any(n in (asset.name, module, p) for p, (asset, module) in everything.items())]
    if unknown:
        ap.error(f"no such sprite or module: {', '.join(unknown)}")
    built = json.loads(BUILT.read_text()) if BUILT.exists() else {}
    if a.stale:
        paths = [p for p in paths if problems(p, built)]
    if not a.check and paths:
        with ProcessPoolExecutor() as pool:
            jobs = {p: [(p, *j) for j in plan(everything[p][0])[0]] for p in paths}
            if a.trial and not a.all_frames:
                jobs = {p: [j for j in js if j[2] == 0 and j[1] == (a.anim or js[0][1])] for p, js in jobs.items()}
            frames = {p: [pool.submit(pixels, j) for j in js] for p, js in jobs.items()}
            models = {p: [pool.submit(cells, j) for j in js] for p, js in jobs.items() if everything[p][0].voxels and not a.trial}
            sheets: dict[str, list] = {}
            for p in paths:
                asset, module = everything[p]
                images = [f.result() for f in frames[p]]
                sheets.setdefault(module, []).append((asset, images))
                if not a.trial:
                    write(asset, images, [m.result() for m in models.get(p, [])])
                    built[p] = {"source": source_hash(module, asset.source), "output": output_hash(asset)}
        for module, sheet in sheets.items():
            if a.trial or a.preview:
                preview(module, sheet, a.trial or a.preview)
        if a.trial:
            return 0
        built = {p: v for p, v in built.items() if p in everything}
        BUILT.write_text(json.dumps(built, indent=2, sort_keys=True) + "\n")
    failed, total = 0, len(paths)
    for p in paths:
        bad = problems(p, built)
        failed += bool(bad)
        if bad:
            print(f"{p}: " + "; ".join(bad))
    gone = sorted(set(built) - set(everything))
    if a.check and gone:
        failed += 1
        print("in built.json but declared nowhere: " + ", ".join(gone))
    if a.check and not a.names:  # the one sheet that is not sculpted
        import arcanist
        total += 1
        if not np.array_equal(arcanist.drawn(), np.array(Image.open(arcanist.OUT).convert("RGBA"))):
            failed += 1
            print("sprites/player/player: not what arcanist.py gives: edit the hair or the arms there (or pictures/arcanist_sheet.png) and rerun it")
        elif cut := arcanist.cut_off(arcanist.drawn()):
            failed += 1
            print(f"sprites/player/player: frames {cut} run into the side of their frame, where the game cuts them in a straight line")
    print(f"{total - min(failed, total)} of {total} sprites ok")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
