"""Portraits: a painted picture of each character (pictures/, how they are made: docs/design/art-pipeline.md ->
"Portraits") cut into the game's pixels, with only the ramps its sprite wears."""
from pathlib import Path

from asset import Asset
from picture import pixels

PICTURES = Path(__file__).resolve().parents[1] / "pictures"
SIZE = 128

# name: its ramps besides the face's
CAST = {
    "player": ("navy", "azure", "gold", "blood", "red", "hair_brown", "pale"),
    "rogue": ("green", "leaf", "poison", "hair_brown", "leather", "fur", "gold", "silver"),
    "warrior": ("ember", "blood", "silver", "iron", "gold"),
    "warlock": ("hair_dark", "violet", "arcane", "gold", "blood", "wood", "pale", "ruby"),
    "ascendant": ("silver", "azure", "frost", "gleam", "gold", "wood", "navy", "bone"),
    "samurai": ("hair_dark", "blood", "red", "night", "gold", "silver"),
    "ninja": ("green", "leaf", "poison", "hair_brown", "leather", "gold", "blood", "red", "silver"),
    "barbarian": ("tan", "hair_brown", "stone", "ash", "leather", "gleam"),
    "paladin": ("hair_gold", "gold", "gleam", "silver", "azure", "navy", "hair_brown"),
    "sage": ("teal", "drowned", "gold", "gleam", "leather"),
    "assassin": ("violet", "hair_dark", "silver", "leather", "arcane"),
    "arehucaz": ("crypt", "violet", "arcane", "iron", "wood"),
}


# name: what picture.pixels is told besides
TUNED = {
    "ninja": dict(holes=((92, 63),), only={"poison": (38, 40, 66, 54), "white": (38, 40, 128, 90), "silver": (38, 48, 128, 128), "blood": (78, 0, 124, 34),
                                           "red": (78, 0, 124, 34), "flesh": (30, 20, 80, 76), "dusk": (30, 20, 80, 78)}),
    "sage": dict(glow=.008, only={"gleam": (0, 0, 74, 128), "white": (43, 14, 74, 50)}, face=((36, 28, 77, 84), ("flesh", "white", "teal", "drowned"))),
    "assassin": dict(only={"arcane": (50, 34, 62, 42), "silver": (24, 76, 128, 128)}, light=1.08),
    "arehucaz": dict(only={"arcane": (10, 38, 64, 108), "iron": (8, 66, 36, 128), "wood": (8, 66, 40, 128)}, light=1.12),
    "warrior": dict(only={"ember": (18, 0, 104, 72), "gold": (0, 76, 128, 128)}, face=((37, 57, 82, 86), ("flesh", "white", "blood", "ember"))),
    "paladin": dict(glow=.012, only={"hair_gold": (30, 0, 104, 72)}, face=((40, 36, 74, 76), ("flesh", "dusk", "white", "azure", "hair_brown"))),
    "player": dict(only={"white": (36, 50, 70, 64), "red": (42, 82, 76, 128), "blood": (42, 82, 76, 128), "pale": (44, 72, 62, 82),
                         "flesh": (40, 40, 88, 94), "dusk": (40, 40, 75, 94)}, face=((40, 46, 72, 90), ("flesh", "dusk", "white", "hair_brown", "pale")), light=1.07),
    "rogue": dict(only={"poison": (38, 40, 66, 54), "white": (38, 40, 66, 54), "silver": (38, 100, 56, 128), "flesh": (30, 20, 80, 76), "dusk": (30, 20, 80, 78)}),
    "barbarian": dict(only={"gleam": (30, 38, 60, 52), "white": (30, 38, 60, 52)}, light=1.06, sky=.5),
    "warlock": dict(only={"arcane": (0, 40, 34, 78), "gold": (30, 70, 128, 128), "wood": (0, 60, 34, 128), "white": (0, 40, 34, 60), "ruby": (45, 43, 67, 48),
                          "blood": (24, 72, 100, 128), "pale": (0, 38, 90, 128), "flesh": (0, 0, 1, 1), "dusk": (0, 0, 1, 1)},
                    face=((45, 38, 72, 74), ("pale", "ruby", "blood", "violet")), light=1.12),
    "ascendant": dict(holes=((68, 12), (46, 22), (92, 30), (98, 44)), reach=.1, lit=("gold", "gleam"), only={"gold": (36, 0, 106, 58), "gleam": (36, 0, 106, 58)},
                      face=((44, 30, 70, 72), ("flesh", "azure", "silver"))),
}


def portrait(name, ramps):
    picture = PICTURES / f"{name}.png"
    return Asset(name, "portraits", (SIZE, SIZE), draw=lambda anim, i, yaw: pixels(picture, SIZE, ["flesh", "dusk", "white", *ramps], **TUNED.get(name, {})),
                 frames=False, edges=True, source=picture)


ASSETS = [portrait(name, ramps) for name, ramps in CAST.items()]
