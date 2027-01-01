#!/usr/bin/env python3
"""Paints the portraits' pictures, the skills' icons and the launcher's cover (pictures/) with a free image model on this machine, no GPU needed.

  python3 tools/art/sculpt/paint.py warlock --sd DIR             # its picture again: same prompt, same seed
  python3 tools/art/sculpt/paint.py warlock --sd DIR --seed 7 8  # other tries, into --to (default: the current folder)
  python3 tools/art/sculpt/paint.py launcher --sd DIR            # the launcher's cover, then launcher.py
  python3 tools/art/sculpt/paint.py icon_meteor --sd DIR         # a skill's icon, 256x256: about 3 minutes
  python3 tools/art/sculpt/paint.py mirror --sd DIR              # the icon, then icon.py

DIR holds stable-diffusion.cpp's `sd-cli` and the model's three files; where they come from, how long it takes and
how a picture becomes a portrait: docs/design/art-pipeline.md -> "Portraits".
"""
from __future__ import annotations

import argparse
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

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

# The skills' icons, all with one style and one seed so that they are a set.
ICON_STYLE = ("Pixel art skill icon for a 16-bit dark fantasy action RPG. One bold subject that fills the whole square, seen from close: {} Dark "
              "smoky background, dark outlines, strong rim light, high contrast, limited palette, crisp large square pixels. No text, no letters, "
              "no border, no frame.")
ICONS = {
    "cleave": "a heavy steel battle axe swinging from right to left, leaving a wide glowing orange crescent slash of light behind its blade.",
    "double_strike": "two slim steel daggers stabbing side by side towards the upper right, each with a sharp white streak of speed behind it.",
    "glacial_hammer": "a massive war hammer with a head of pale blue ice smashing down, sharp ice shards bursting from the blow.",
    "storm_strike": "a steel sword thrusting towards the upper right, wrapped in jagged bright yellow lightning.",
    "sunder": "stone ground split open by a deep zigzag crack glowing orange inside, broken stone slabs thrown up on both sides.",
    "ground_slam": ("a heavy bright steel armoured boot with gold trim stomping down on stone ground that shatters, big stones and golden "
        "dust flying up on both sides."),
    "blades": "four ghostly silver curved blades spinning in a circle, with pale blue motion trails.",
    "throwing_knives": "three short wide steel throwing daggers spread like an open hand fan, points up, red cord on their handles.",
    "fireball": "a blazing round fireball flying to the right, white hot core, long tail of orange flames behind it on the left.",
    "frost_shards": "three long sharp shards of pale blue ice flying towards the upper right in a fan.",
    "spark": "three jagged bright yellow lightning bolts crackling out of an open human hand, small pale blue sparks around.",
    "frost_nova": "a ring of long sharp pale blue ice crystals bursting outwards from a bright white centre, seen from above.",
    "meteor": ("a huge round burning rock crashing down onto cracked dark ground at the lower left, its tail of orange flames stretching up "
        "to the upper right corner."),
    "blink": "the dark silhouette of a cloaked mage dissolving into bright blue light streaks and particles, moving to the right.",
    "douse": ("a big round clay jar tipped over at the upper left, pouring a thick stream of shiny golden brown oil that spreads into a "
        "wide glossy amber puddle at the bottom."),
    "combust": "a violent round explosion of orange fire with a white hot centre, burning pieces flying outwards.",
    "exsanguinate": "a single huge crimson drop of blood bursting apart, bright red splashes flying outwards.",
    "corruption": "a pale skull seen from the front, eaten away by thick dark violet tendrils, purple light in its eye sockets.",
    "curse_elements": ("a big dark crystal cracked into three pieces, one burning with orange fire, one frozen in pale blue ice, one crackling with "
        "yellow lightning."),
    "curse_time": "an old golden hourglass with glowing violet sand, wrapped in heavy iron chains.",
    "immolation": "the black silhouette of a warrior standing with open arms inside tall roaring orange flames.",
    "elemental_storm": "three glowing orbs circling in a swirl, one of orange fire, one of pale blue ice, one of yellow lightning.",
    "elemental_ward": "a round silver shield seen from the front with three big gems set in it, one orange, one pale blue, one yellow.",
    "bloodthirst": "an open monstrous mouth with long white fangs, dripping bright red blood.",
    "precision": "one sharp golden eye wide open, seen from the front, with a thin crosshair in its pupil.",
    "titan": "a giant clenched fist made of grey rock, seen from the front, with cracks glowing gold.",
    "vitality": "a big bright red heart held by green vines with leaves.",
    "totem": "a carved wooden totem pole with a fierce animal face, glowing pale blue eyes and mouth.",
    "passive": "an open old leather book with a glowing golden star rising from its pages.",
    "keystone": "a heavy ornate golden key with a red ruby in its bow, glowing.",
    "support": "a cut green gemstone inside a golden ring setting, bright sparkle on one facet.",
}

# Wide pictures, 960x544: the first line paints it, each of the others changes the picture before it. (seed, prompt)
COVER = [
    (11, "Pixel art key art for a 16-bit dark fantasy action RPG, wide cinematic scene, crisp large square pixels, dark outlines, "
          "limited palette, strong rim light. Three small heroes seen from behind stand on the left before a gigantic round broken "
          "mirror with an ornate golden frame; through the cracked glass a swirling blue and violet world shines, and a horned colossus "
          "of black rock and lava steps out of it. Ruined stone hall, glass shards floating in the air. The lowest quarter of the "
          "picture is plain dark stone floor in shadow. No text, no letters, no frame."),
    (11, "Replace the three people on the left with three fantasy heroes seen from behind, about twice as tall, standing side by side "
          "and looking at the mirror: a woman wizard with a very large pointed blue wizard hat with gold trim, long wavy brown hair and "
          "a long dark blue coat, holding a wooden staff; a broad warrior man with wild spiky orange red hair, a red headband, steel "
          "shoulder armour, a red cape and a sword in his hand; and a slim woman rogue in a green hood and green cape with a dagger. "
          "Blue light from the mirror on the edges of their bodies. The mirror glass is bursting: many more sharp pieces of glass fly "
          "out of it. Keep everything else exactly the same: the golden mirror, the blue and violet world, the black horned colossus "
          "with lava, the dark stone hall and the pixel art style."),
    (11, "Add a third hero on the right side of the mirror, in front of the right wall, seen from behind and as tall as the other two: "
          "a slim young woman rogue with a green hood over her head, a long green cape, brown leather boots and a steel dagger in her "
          "hand, looking at the mirror. Remove the small green creature next to the wizard woman, and remove the wooden stick on her "
          "right side, so that she holds only one staff, in her left hand. Keep everything else exactly the same: the wizard woman with "
          "the blue hat, the warrior with the red cape, the golden mirror, the blue and violet world, the black horned colossus with "
          "lava, the pieces of glass in the air, the dark stone hall and the pixel art style."),
    (11, "The wizard woman in the blue hat holds one tall wooden staff upright in her raised right hand, with a glowing blue crystal on "
          "top of the staff, above her hand. Remove the other staff, the one that leans to the left, and let her left arm hang empty at "
          "her side. Keep everything else exactly the same: the wizard woman, the warrior with the red cape, the rogue with the green "
          "hood, the golden mirror, the blue and violet world, the black horned colossus with lava, the pieces of glass in the air, the "
          "dark stone hall and the pixel art style."),
]
# The same hall with nobody in it: the icon, and what is behind the people of the cover.
MIRROR = [COVER[0], (11, "Remove the three people completely, leaving the dark stone floor and wall in their place. The mirror glass is bursting: many "
          "more sharp pieces of glass fly out of it into the hall. Keep everything else exactly the same: the golden mirror, the blue "
          "and violet world, the black horned colossus with lava, the dark stone hall and the pixel art style.")]
WIDE = {"launcher": COVER, "mirror": MIRROR}
# Last, only the piece of the cover where the Thaumaturge stands, once `mend` has taken her staffs away: left, top, right,
# bottom. A piece this small takes 4 minutes instead of 15.
PIECE = (64, 176, 320, 544)
PIECE_EDIT = (11, "Change the pose of the wizard woman seen from behind: she lowers her raised right arm, and now both of her arms hang down relaxed at "
                  "her sides, with empty hands next to her long blue coat. No raised hand. Keep everything else exactly the same: her blue hat, her "
                  "long brown hair, her blue coat with bright blue light on its right edge, the man with the red cape, the dark stone wall and the "
                  "pixel art style.")


def paint(sd: Path, seed: int, prompt: str, out: Path, over: Path | None = None, size: tuple[int, int] = (512, 512)) -> None:
    subprocess.run([sd / "sd-cli", "--diffusion-model", sd / "flux-2-klein-4b-Q8_0.gguf", "--llm", sd / "Qwen3-4B-Q8_0.gguf",
                    "--vae", sd / "flux2-vae.safetensors", "--diffusion-fa", "--cfg-scale", "1", "--steps", "4", "--sampling-method", "euler",
                    "-W", str(size[0]), "-H", str(size[1]), "-s", str(seed), "-p", prompt, "-o", out, *(["-r", over] if over else [])], check=True)


def mend(art: np.ndarray) -> np.ndarray:
    """Takes the Thaumaturge's two staffs away (the owner's decision), which the model would not do however it was asked. Each
    patch is a shape and where its pixels come from: the same hall with nobody in it, or another place of this picture."""
    hall, before = np.array(Image.open(PICTURES / "mirror.png").convert("RGB"), float), art.copy()
    wall = np.s_[350:420, 240:252]  # bare in both: the empty hall is a little bluer
    hall = np.clip(hall * (art[wall].mean((0, 1)) / hall[wall].mean((0, 1))), 0, 255).astype(np.uint8)

    def patch(source: np.ndarray, dx: int, dy: int, *points: tuple[float, float]) -> None:
        shape = Image.new("1", art.shape[1::-1])
        ImageDraw.Draw(shape).polygon(points, fill=1)
        y, x = np.nonzero(np.asarray(shape))
        art[y, x] = source[y + dy, x + dx]

    # The one in her raised hand, with its crystal and the light around it.
    patch(hall, 0, 0, (186, 70), (300, 70), (300, 190), (278, 230), (240, 262), (221, 262), (221, 240), (205, 215), (186, 190))
    # The rest of it, below her arm.
    patch(hall, 0, 0, (201, 338), (215, 341), (219, 360), (227, 390), (243, 450), (258, 505), (240, 505), (231, 450), (225, 425), (217, 391), (207, 358), (200, 348))
    # The other one: the piece below her hand, and the one that crossed her coat.
    patch(hall, 0, 0, (112, 393), (119, 396), (125, 398), (128, 399), (127, 406), (104, 435), (66, 490), (50, 493), (50, 480), (86, 440), (93, 425))
    patch(before, 20, 40, (146, 339), (154, 341), (139, 376), (132, 375), (135, 367))
    return art


def finish(sd: Path, picture: Path) -> None:
    whole = Image.fromarray(mend(np.array(Image.open(picture).convert("RGB"))))
    before, after = picture.with_name("piece_before.png"), picture.with_name("piece_after.png")
    whole.crop(PIECE).save(before)
    paint(sd, PIECE_EDIT[0], PIECE_EDIT[1], after, before, (PIECE[2] - PIECE[0], PIECE[3] - PIECE[1]))
    whole.paste(Image.open(after).convert("RGB"), PIECE[:2])
    whole.save(picture)
    before.unlink()
    after.unlink()


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("name", choices=[*sorted(CAST | EDITS), *(f"icon_{n}" for n in ICONS), *WIDE])
    ap.add_argument("--sd", type=Path, required=True, metavar="DIR")
    ap.add_argument("--seed", type=int, nargs="*", help="try these instead of the chosen one")
    ap.add_argument("--to", type=Path, default=Path("."))
    a = ap.parse_args()
    icon = ICONS.get(a.name.removeprefix("icon_")) if a.name.startswith("icon_") else None
    edit_seed, base, change = EDITS.get(a.name, (None, None, None))
    for s in a.seed or [None]:
        out = a.to / f"{a.name}_{s}.png" if a.seed else PICTURES / f"{a.name}.png"
        if icon:
            out = out if a.seed else PICTURES / "icons" / f"{a.name.removeprefix('icon_')}.png"
            paint(a.sd, s or 11, ICON_STYLE.format(icon), out, size=(256, 256))
        elif a.name in WIDE:
            before = None
            for i, (seed, prompt) in enumerate(WIDE[a.name]):
                last = i == len(WIDE[a.name]) - 1
                step = out if last else out.with_name(f"{out.stem}_step{i}.png")
                paint(a.sd, s if s and last else seed, prompt, step, before, (960, 544))
                if before:
                    before.unlink()
                before = step
            if a.name == "launcher":
                finish(a.sd, out)
        elif base:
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
