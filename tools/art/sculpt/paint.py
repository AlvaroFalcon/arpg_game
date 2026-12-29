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
    "barbarian": (11, "a huge heavy juggernaut warrior man",
        "grim scowl, amber eyes, tanned weathered skin, thick brown beard, long wild brown hair, big grey fur collar, heavy dark iron shoulder plates, a scar across the eyebrow"),
    "paladin": (11, "a noble paladin man",
        "kind confident look, deep blue eyes, golden blond hair, thin gold circlet with a blue gem, polished white and gold plate armour, white cloak, soft holy light"),
    "sage": (11, "an old artificer craftsman",
        "wise warm smile, green eyes, long grey green beard and hair, brass goggles pushed up on the forehead, gold circlet, teal robe with a leather apron, holding a brass staff with a glowing amber orb"),
    "assassin": (11, "a mysterious assassin man",
        "calm dangerous gaze, violet eyes, short white hair under a deep purple hood, purple cloth mask covering nose and mouth, dark purple leather armour, a curved dagger with a green poisoned blade"),
    "arehucaz": (11, "a mysterious hooded shard dealer",
        "face hidden in deep black shadow inside the hood, only two glowing violet eyes, ragged dark grey hooded cloak, purple scarf, holding a small iron lantern with a glowing violet crystal"),
}

# Pictures made from another one, to keep the person: name: (seed, the picture it starts from, what to change).
# Without a picture it starts from its own, painted first with the prompt above.
EDITS = {
    "assassin": (11, None, "Remove the dagger completely, leave plain dark background in its place. Change the white hair to black hair. Keep everything "
                           "else exactly the same: the same face, eyes, hood, mask, armour and pixel art style."),
    "ninja": (11, "rogue", "She is now a veteran forest archer like Robin Hood. Take the hood off and give her a green felt hat with a narrow brim, "
                          "pointed at the front, with a long red feather. Add brown leather shoulder guards and a quiver with white feathered arrows "
                          "behind her shoulder. Keep her the same person: exactly the same face, green eyes, smirk, short messy brown hair, tan "
                          "scarf, green tunic, pose, plain dark background and pixel art style."),
    "player": (11, None, "Change this wizard into a pretty young woman: a feminine face with a soft small chin, thin arched eyebrows, big bright eyes with "
                         "long eyelashes, full pink lips, and long wavy brown hair falling over her shoulders. Keep everything else exactly the same: the "
                         "same large pointed blue wizard hat with gold trim, brown eyes, confident half smile, dark blue coat with gold edges, red scarf, "
                         "pose, plain dark background and pixel art style."),
    "warlock": (11, None, "Remove both horns completely, leaving smooth black violet hair on top of her head. Change her skin to very fair light human skin "
                          "with a faint pink blush and soft warm shadows, on the face, neck and hand. Make her eyes bright red. Keep everything else exactly the same: the same woman, face shape, cold "
                          "smile, long straight black violet hair with bangs, dark purple robe with gold trim, red scarf, hand holding the staff with "
                          "the violet orb, pose, plain dark background and pixel art style."),
}


def paint(sd: Path, seed: int, prompt: str, out: Path, over: Path | None = None) -> None:
    subprocess.run([sd / "sd-cli", "--diffusion-model", sd / "flux-2-klein-4b-Q8_0.gguf", "--llm", sd / "Qwen3-4B-Q8_0.gguf",
                    "--vae", sd / "flux2-vae.safetensors", "--diffusion-fa", "--cfg-scale", "1", "--steps", "4", "--sampling-method", "euler",
                    "-W", "512", "-H", "512", "-s", str(seed), "-p", prompt, "-o", out, *(["-r", over] if over else [])], check=True)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("name", choices=sorted(CAST | EDITS))
    ap.add_argument("--sd", type=Path, required=True, metavar="DIR")
    ap.add_argument("--seed", type=int, nargs="*", help="try these instead of the chosen one")
    ap.add_argument("--to", type=Path, default=Path("."))
    a = ap.parse_args()
    edit_seed, base, change = EDITS.get(a.name, (None, None, None))
    for s in a.seed or [None]:
        out = a.to / f"{a.name}_{s}.png" if a.seed else PICTURES / f"{a.name}.png"
        if base:
            paint(a.sd, s or edit_seed, change, out, PICTURES / f"{base}.png")
        else:
            seed, who, look = CAST[a.name]
            paint(a.sd, s or seed, STYLE.format(who, look), out)
            if change:
                first = out.rename(out.with_name(f"{out.stem}_first.png"))
                paint(a.sd, edit_seed, change, out, first)
                first.unlink()
        print(out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
