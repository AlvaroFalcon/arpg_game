#!/usr/bin/env python3
"""Paints the portraits' pictures (pictures/) with a free image model on this machine, no GPU needed.

  python3 tools/art/sculpt/paint.py warlock --sd DIR             # its picture again: same prompt, same seed
  python3 tools/art/sculpt/paint.py warlock --sd DIR --seed 7 8  # other tries, into --to (default: the current folder)

DIR holds stable-diffusion.cpp's `sd-cli` and the model's three files; where they come from, how long it takes and
how a picture becomes a portrait: docs/design/art-pipeline.md -> "Portraits".
"""
from __future__ import annotations

import argparse
import subprocess
import sys
from pathlib import Path

PICTURES = Path(__file__).resolve().parent / "pictures"
STYLE = ("Pixel art bust portrait of {} for a 16-bit fantasy RPG dialogue box. Three-quarter view facing left, {}. Strong light from the "
         "upper left, dark outline, limited palette, crisp large square pixels, plain dark background.")

# name: (seed, who, how they look)
CAST = {
    "player": (11, "a young wizard",
        "confident half smile, sharp brown eyes, messy brown hair under a large pointed blue wizard hat with a wide brim and gold trim, dark blue coat with gold edges, red scarf"),
    "rogue": (11, "a young woman rogue",
        "sly playful smirk, sharp green eyes, short messy brown hair under a green cloth hood, tan scarf, green leather tunic with a brown strap, a dagger hilt over the shoulder"),
    "warrior": (11, "a young warrior man",
        "determined fierce grin, orange eyes, wild spiky orange red hair, red headband with a small steel plate, steel shoulder armour with gold trim, thick red scarf"),
    "warlock": (11, "a dark witch woman",
        "cold knowing smile, crimson eyes, long straight black violet hair with bangs, two large curved bone horns, dark purple robe with a high collar and gold trim, red scarf, holding a staff with a glowing violet orb"),
    "ascendant": (11, "an elementalist sorceress",
        "calm serene look, bright blue eyes, long silver white hair, thin glowing golden halo behind the head, pale grey and blue robe with a blue collar, holding a wooden staff with an ice blue crystal"),
    "samurai": (11, "a samurai man",
        "stern focused stare, dark red eyes, black hair tied in a high topknot with loose strands, a thin scar on the cheek, red lacquered shoulder armour plates with dark cords, dark kimono, a katana hilt at the side"),
    "ninja": (11, "a hunter man, a masked archer",
        "narrow piercing eyes, dark red eyes, spiky black violet hair, red headband with a steel plate, red cloth mask covering nose and mouth, dark grey light armour, bow and arrows on the back"),
    "barbarian": (11, "a huge heavy juggernaut warrior man",
        "grim scowl, amber eyes, tanned weathered skin, thick brown beard, long wild brown hair, big grey fur collar, heavy dark iron shoulder plates, a scar across the eyebrow"),
    "paladin": (11, "a noble paladin man",
        "kind confident look, deep blue eyes, long flowing golden blond hair down to the shoulders, thin gold circlet with a blue gem, polished white and gold plate armour, white cloak"),
    "sage": (11, "an old artificer craftsman",
        "wise warm smile, green eyes, long grey green beard and hair, brass goggles pushed up on the forehead, gold circlet, teal robe with a leather apron, holding a brass staff with a glowing amber orb"),
    "assassin": (11, "a mysterious assassin man",
        "calm dangerous gaze, violet eyes, short white hair under a deep purple hood, purple cloth mask covering nose and mouth, dark purple leather armour, a curved dagger with a green poisoned blade"),
    "arehucaz": (11, "a mysterious hooded shard dealer",
        "face hidden in deep black shadow inside the hood, only two glowing violet eyes, ragged dark grey hooded cloak, purple scarf, holding a small iron lantern with a glowing violet crystal"),
}


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("name", choices=CAST)
    ap.add_argument("--sd", type=Path, required=True, metavar="DIR")
    ap.add_argument("--seed", type=int, nargs="*", help="try these instead of the chosen one")
    ap.add_argument("--to", type=Path, default=Path("."))
    a = ap.parse_args()
    seed, who, look = CAST[a.name]
    for s in a.seed or [seed]:
        out = a.to / f"{a.name}_{s}.png" if a.seed else PICTURES / f"{a.name}.png"
        done = subprocess.run([a.sd / "sd-cli", "--diffusion-model", a.sd / "flux-2-klein-4b-Q8_0.gguf", "--llm", a.sd / "Qwen3-4B-Q8_0.gguf",
                               "--vae", a.sd / "flux2-vae.safetensors", "--diffusion-fa", "--cfg-scale", "1", "--steps", "4", "--sampling-method", "euler",
                               "-W", "512", "-H", "512", "-s", str(s), "-p", STYLE.format(who, look), "-o", out])
        if done.returncode:
            return done.returncode
        print(out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
