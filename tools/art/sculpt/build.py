#!/usr/bin/env python3
"""Builds the sculpted sprites into the game (docs/design/art-pipeline.md -> "Sculpted sprites").

  python3 tools/art/sculpt/build.py                 # every figure
  python3 tools/art/sculpt/build.py skeleton        # one
  python3 tools/art/sculpt/build.py --preview DIR   # also a 6x sheet next to the Arcanist, and a GIF
  python3 tools/art/sculpt/build.py --check         # writes nothing: fails if a sprite is not what its source gave
                                                    # (built.json) or breaks the style contract (scripts/check_all.sh)

Needs numpy and Pillow. Re-import in Godot after a build.
"""
from __future__ import annotations

import argparse
import hashlib
import importlib
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
sys.path.insert(0, str(HERE))
from sculpt import COLOURS, render  # noqa: E402

VIEWS = (("", 0), ("_side", 90), ("_up", 180))
BUILT = HERE / "built.json"  # what each sprite was built from, so --check needs no rendering
BACKDROP = (58, 56, 66, 255)


def figures() -> list[str]:
    return sorted(p.stem for p in (HERE / "figures").glob("*.py") if p.stem != "__init__")


def load(name: str):
    return importlib.import_module(f"figures.{name}")


def job(args) -> np.ndarray:
    name, anim, i, yaw = args
    fig = load(name)
    parts, stamps = fig.frame(anim, i, yaw)
    return render(parts, fig.SIZE, yaw, stamps, fig.FOOT)


def plan(name: str) -> tuple[list[tuple], list[tuple[str, float, int, int]]]:
    """Render jobs in sheet order, and (animation, fps, first frame, count)."""
    jobs, anims = [], []
    for suffix, yaw in VIEWS:
        for anim, count, fps in load(name).ANIMATIONS:
            anims.append((anim + suffix, fps, len(jobs), count))
            jobs += [(name, anim, i, yaw) for i in range(count)]
    return jobs, anims


def sprite_frames(fig, anims, count: int) -> str:
    w, h = fig.SIZE
    res = f"res://assets/sprites/{fig.DIR}/{fig.NAME}"
    out = [f'[gd_resource type="SpriteFrames" load_steps={count + 2} format=3]\n',
           f'[ext_resource type="Texture2D" path="{res}.png" id="1_sheet"]\n']
    out += [f'[sub_resource type="AtlasTexture" id="AtlasTexture_f{i}"]\natlas = ExtResource("1_sheet")\n'
            f'region = Rect2({i * w}, 0, {w}, {h})\n' for i in range(count)]
    blocks = []
    for name, fps, first, n in anims:
        cells = ", ".join(f'{{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_f{i}")\n}}' for i in range(first, first + n))
        blocks.append(f'{{\n"frames": [{cells}],\n"loop": true,\n"name": &"{name}",\n"speed": {fps}\n}}')
    out.append("[resource]\nanimations = [" + ", ".join(blocks) + "]\n")
    return "\n".join(out)


def scene(fig) -> str:
    return (f'[gd_scene load_steps=2 format=3]\n\n[ext_resource type="SpriteFrames" '
            f'path="res://assets/sprites/{fig.DIR}/{fig.NAME}.tres" id="1_frames"]\n\n'
            f'[node name="{fig.NAME.title().replace("_", "")}" type="AnimatedSprite2D"]\ntexture_filter = 1\n'
            f'sprite_frames = ExtResource("1_frames")\nanimation = &"move"\nautoplay = "move"\n')


def source_hash(name: str) -> str:
    """Of everything that decides a figure's pixels: its module, the sculptor, this builder and the palette."""
    digest = hashlib.sha256()
    for path in (HERE / "palette.json", HERE / "sculpt.py", HERE / "build.py", HERE / "figures" / f"{name}.py"):
        digest.update(path.read_bytes().replace(b"\r\n", b"\n"))
    return digest.hexdigest()[:16]


def output_hash(fig) -> str:
    base = REPO / "assets/sprites" / fig.DIR / fig.NAME
    digest = hashlib.sha256(np.array(Image.open(base.with_suffix(".png")).convert("RGBA")).tobytes())
    for suffix in (".tres", ".tscn"):
        digest.update(base.with_suffix(suffix).read_bytes().replace(b"\r\n", b"\n"))
    return digest.hexdigest()[:16]


def problems(name: str, built: dict) -> list[str]:
    """What is wrong with a figure's committed files: not what its source gave, or outside the style contract."""
    fig = load(name)
    base = REPO / "assets/sprites" / fig.DIR / fig.NAME
    if name not in built or not all(base.with_suffix(s).exists() for s in (".png", ".tres", ".tscn")):
        return ["not built"]
    found = []
    if built[name]["source"] != source_hash(name):
        found.append("the source changed after the last build: run tools/art/sculpt/build.py")
    if built[name]["output"] != output_hash(fig):
        found.append("the sprite was edited by hand: change its source and rebuild (a rebuild would lose the edit)")
    if (REPO / "assets/voxels" / fig.DIR / f"{fig.NAME}.glb").exists():
        found.append("it still has a voxel model, which the game would show instead: delete the .glb")
    art = np.array(Image.open(base.with_suffix(".png")).convert("RGBA"))
    w, h = fig.SIZE
    if art.shape[0] != h or art.shape[1] % w:
        return found + [f"the sheet is {art.shape[1]}x{art.shape[0]}, not frames of {w}x{h}"]
    if not set(np.unique(art[..., 3])) <= {0, 255}:
        found.append("half-transparent pixels")
    extra = {tuple(int(v) for v in c) for c in np.unique(art[art[..., 3] > 0][:, :3], axis=0)} - COLOURS
    if extra:
        found.append(f"{len(extra)} colours outside palette.json, e.g. #{'%02x%02x%02x' % sorted(extra)[0]}")
    edges = art.reshape(h, -1, w, 4)[..., 3]
    if edges[:, :, 0].any() or edges[:, :, -1].any() or edges[0].any():
        found.append("a frame touches its left, right or top edge (cut off): enlarge SIZE")
    return found


def preview(fig, frames, anims, out: Path) -> None:
    out.mkdir(parents=True, exist_ok=True)
    w, h = fig.SIZE
    hero = Image.open(REPO / "assets/sprites/player/player.png").convert("RGBA")
    rows = len(VIEWS)
    per = len(frames) // rows
    big = Image.new("RGBA", (per * (w + 2) + 36, rows * (max(h, 48) + 2)), BACKDROP)
    for i, f in enumerate(frames):
        big.alpha_composite(Image.fromarray(f), ((i % per) * (w + 2), (i // per) * (max(h, 48) + 2) + max(h, 48) - h))
    for r in range(rows):
        big.alpha_composite(hero.crop((r * 256, 0, r * 256 + 32, 48)), (per * (w + 2) + 2, r * (max(h, 48) + 2) + max(h, 48) - 48))
    big.resize((big.width * 6, big.height * 6), 0).convert("RGB").save(out / f"{fig.NAME}_sheet.png")
    moving = [a for a in anims if a[3] > 1]
    ticks = []
    for t in range(max(a[3] for a in moving) if moving else 0):
        im = Image.new("RGBA", (len(moving) * (w + 2), h), BACKDROP)
        for k, (_, _, first, n) in enumerate(moving):
            im.alpha_composite(Image.fromarray(frames[first + t % n]), (k * (w + 2), 0))
        ticks.append(im.resize((im.width * 5, im.height * 5), 0).convert("RGB"))
    if ticks:
        ticks[0].save(out / f"{fig.NAME}.gif", save_all=True, append_images=ticks[1:], duration=round(1000 / moving[0][1]), loop=0)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("names", nargs="*", help="figures to build (default: all)")
    ap.add_argument("--check", action="store_true")
    ap.add_argument("--preview", type=Path, metavar="DIR")
    a = ap.parse_args()
    unknown = set(a.names) - set(figures())
    if unknown:
        ap.error(f"no such figure: {', '.join(sorted(unknown))} (there are: {', '.join(figures())})")
    built = json.loads(BUILT.read_text()) if BUILT.exists() else {}
    names = a.names or figures()
    if not a.check:
        with ProcessPoolExecutor() as pool:
            for name in names:
                fig = load(name)
                jobs, anims = plan(name)
                frames = list(pool.map(job, jobs))
                base = REPO / "assets/sprites" / fig.DIR / fig.NAME
                Image.fromarray(np.concatenate(frames, 1)).save(base.with_suffix(".png"))
                base.with_suffix(".tres").write_text(sprite_frames(fig, anims, len(jobs)))
                base.with_suffix(".tscn").write_text(scene(fig))
                built[name] = {"source": source_hash(name), "output": output_hash(fig)}
                if a.preview:
                    preview(fig, frames, anims, a.preview)
        BUILT.write_text(json.dumps(built, indent=2, sort_keys=True) + "\n")
    failed = False
    for name in names:
        bad = problems(name, built)
        failed |= bool(bad)
        print(f"{name}: " + ("; ".join(bad) if bad else "ok"))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
