"""Skill icons, cut from painted pictures (pictures/icons, how they are made: docs/design/art-pipeline.md -> "Skill icons");
currencies and the town map's marks, 32x32, seen from the front."""
from pathlib import Path

import numpy as np
from PIL import Image

from asset import Asset
from sculpt import ball, box, capsule, cylinder, disc, ellipsoid, gem, hoop, melt, render, ring, rough, slab, turned, union
from shapes import Parts, blade, bolt, crystal, hilt, star
N = 32
ICON = 48


GREENS = {"support", "vitality"}  # these may use every green
LIGHT = {"exsanguinate": .8, "vitality": .8}  # the model's pure red is nearer to a pink of the palette than to its red


def painted(picture):
    from launcher import BARRED, cut

    def d(anim, i, yaw):
        art = np.asarray(Image.open(picture).convert("RGB")) * LIGHT.get(picture.stem, 1.0)
        return np.array(cut(art.astype(np.uint8), ICON, ICON, set() if picture.stem in GREENS else BARRED).convert("RGBA"))
    return d


def loose(f, pitch=0, zoom=1.0):
    def g(anim, i, yaw):
        P = Parts()
        f(P)
        return P, []
    return g


# ---------------------------------------------------------------- currencies

def orb(ramp, vein=None, light=0.0, shade=None):
    def f(P):
        P.add(ball((0, 0, 0), 12.0), ramp, "orb", light, vein, shade)
        P.add(ellipsoid((-4.6, 5.6, 9.2), (2.4, 1.6, 1)), "white", "glint", .2)
    return f


def ash_orb(P):
    P.add(rough(ball((0, 0, 0), 11.8), .8, 2.2), "stone", "orb", .06, ("ember", lambda p: np.abs(np.sin(p[:, 0] * .45 + 1.4 * np.sin(p[:, 1] * .5 + 1)) ) < .08))


def ascendant_orb(P):
    orb("white", ("gold", lambda p: (np.abs(p[:, 0]) < 1.5) | (np.abs(p[:, 1]) < 1.5)), .02)(P)
    P.add(gem((0, 0, 11), 3.4, 3.8, None, 4), "gleam", "gem", 0)


def crown_orb(P):
    P.add(ball((0, -2.6, 0), 9.8), "blood", "orb", .06)
    P.add(ring((0, 2.4, 0), 9.4, 1.5), "gold", "band", .04)
    for x, h in ((-8.4, 6.4), (-4.4, 8.6), (0, 10.6), (4.4, 8.6), (8.4, 6.4)):
        P.add(slab([(x - 2.2, 2.4), (x + 2.2, 2.4), (x * 1.08, 3 + h)], 5 - abs(x) * .4, 1, .7), "gold", f"point{int(x) % 2}", .06)
        P.add(ball((x * 1.08, 3.4 + h, 5 - abs(x) * .4), 1.1), "gleam", "pearls", .1)
    P.add(gem((0, 2.4, 10.4), 2.0, 2.4, None, 4), "frost", "gem", -.06)


def tuning_orb(P):
    P.add(hoop((0, 0, 0), 11.6, 1.5), "gold", "ring", .04)
    P.add(turned(ring((0, 0, 0), 9.4, 1.2), (0, 0, 0), "z", 28), "gold", "ring2", .1)
    P.add(turned(ring((0, 0, 0), 9.4, 1.2, 1, .9), (0, 0, 0), "z", -58), "silver", "ring3", .06)
    P.add(ball((0, 0, 0), 4.8), "gleam", "core", .1)


def dust(ramp, light, spark=None):
    def f(P):
        P.add(rough(lambda p: np.maximum((np.hypot(p[..., 0], p[..., 2]) - (12.6 - (p[..., 1] + 12) * .92)) * .7, -12 - p[..., 1]), .8, 1.5), ramp, "pile", light, spark, lambda p: .1 * np.sin(p[:, 0] * 2.1) * np.sin(p[:, 1] * 2.3))
        for k, (x, y, r) in enumerate(((-7.6, 6.4, 1.4), (6.6, 8.6, 1.6), (0, 11.4, 1.2), (10.6, 2.4, 1.1))):
            P.add(star((x, y), 4, r * 2.1, r * .7, 0), ramp if not spark else spark[0], f"mote{k}", light + .22)
    return f


def shard(ramp, mark, light=-.12):
    def f(P):
        crystal(P, (0, -13.4), (0, 13.4), 6.0, ramp, "shard", light, 6, 0)
        crystal(P, (-5.6, -11.4), (-9.4, 1.6), 2.6, ramp, "chip", light - .06)
        crystal(P, (5.8, -11.4), (9.2, -1.6), 2.4, ramp, "chip2", light - .06)
        P.add(mark, "gold", "mark", .16)
    return f


def coin(P, c, r, group, turn=0.0, light=.04):
    x, y, z = c
    P.add(turned(disc(c, r, 1.3, .0), c, "y", turn), "gold", group, light)
    P.add(turned(hoop((x, y, z + 1.0), r - .8, .75), c, "y", turn), "gold", group, light + .1)
    P.add(turned(star((x, y), 5, r * .52, r * .24, 0, z + 1.4, .7, .5), c, "y", turn), "gleam", group, .0)


def gold(P):
    for k in range(3):  # a stack behind, coins leaning on it
        P.add(cylinder((6.2, -11.4 + k * 3.6, -4), 7.2, 1.7, .5), "gold", f"stack{k % 2}", -.04, ("leather", lambda p: np.abs(np.sin(np.arctan2(p[:, 0] - 6.2, p[:, 2] + 4) * 12)) < .25))
    coin(P, (4.6, 5.4, -1), 7.0, "back", -24, .0)
    coin(P, (-5.6, -5.4, 3), 7.8, "front", 14, .06)


def artificer_seal(P):
    P.add(rough(disc((0, 1.6, 0), 11, 2.2), 1.2, 2.4), "blood", "wax", .1)
    P.add(slab([(-6, -6), (-1, -7), (-3.4, -14), (-6, -11.4), (-9.4, -13)], -2, 1, .5), "red", "ribbon1", .08)
    P.add(slab([(6, -6), (1, -7), (3.4, -14), (6, -11.4), (9.4, -13)], -2, 1, .5), "red", "ribbon2", .08)
    P.add(hoop((0, 1.6, 2), 7.6, .9), "blood", "rim", .26)
    P.add(union(turned(box((0, 1.6, 2.4), (1.2, 5.4, 1), .3), (0, 1.6, 0), "z", 45), turned(box((3.4, 5.0, 2.4), (3.4, 1.9, 1.3), .4), (3.4, 5, 0), "z", -45)), "gold", "hammer", .1)


CURRENCY = {
    "artificer_seal": artificer_seal, "ascendant_orb": ascendant_orb, "ash_orb": ash_orb, "crown_orb": crown_orb, "gold": gold, "tuning_orb": tuning_orb,
    "sundering_orb": orb("blood", ("void", lambda p: np.abs(p[:, 0] + 2.6 * np.sin(p[:, 1] * .7) - 1) < .8), .08),
    "tempest_orb": orb("violet", ("gleam", lambda p: np.abs(p[:, 0] + 3.0 * (np.abs((p[:, 1] * .22) % 2 - 1) - .5) * 2) < 1.0), .1, lambda p: .1 * np.sin(p[:, 0] * .8 + 2 * np.sin(p[:, 1] * .4))),
    "grey_dust": dust("silver", 0), "azure_dust": dust("azure", .08), "gilded_dust": dust("gold", .06),
    "prismatic_dust": dust("violet", .12, ("spirit", lambda p: np.sin(p[:, 0] * 1.7 + 2 * np.sin(p[:, 1] * .9)) * np.sin(p[:, 1] * 1.5 + 1.7 * np.sin(p[:, 0] * .6)) > .45)),
    "flux_shard": shard("frost", bolt([(1.6, 6), (-1.8, 1), (1.6, .4), (-1.4, -5)], 1.0, 6)),
    "graft_shard": shard("poison", union(box((0, 1, 6), (.9, 5.4, 1), .3), box((0, 2.6, 6), (3.4, .9, 1), .3)), -.24),
    "kindling_shard": shard("ember", star((0, 1), 4, 4.6, 1.4, 0, 6), -.02),
}


# ---------------------------------------------------------------- the town map

def prop(module, name, zoom, dy, pitch=14, only=None):
    """A mark made from a prop's own model, seen from afar."""
    def d(anim, i, yaw):
        import importlib
        parts = getattr(importlib.import_module(f"figures.{module}"), name)("idle", 0, 0)[0]
        if only:
            parts = [p for p in parts if only(p.group)]
        return render(parts, (N, N), 0, (), dy, pitch, zoom=zoom)
    return d


def altar(P):
    P.add(box((0, -11.6, 0), (11, 2, 6), .6), "stone", "foot", .08)
    P.add(box((0, -6, 0), (7, 4, 4.4), .6), "stone", "body", -.02, ("arcane", lambda p: (np.abs(np.hypot(p[:, 0], p[:, 1] + 6) - 2.2) < .5) & (p[:, 2] > 3)))
    P.add(box((0, -1.2, 0), (10.4, 1.7, 6), .5), "stone", "slab", .16)
    P.add(gem((0, 7.4, 0), 4.4, 6.0, None, 6), "arcane", "soul", -.18)


def shard_mark(P):
    crystal(P, (0, -14), (0, 14), 6.4, "arcane", "shard", -.16, 6, 0)


def anvil(P):
    P.add(union(box((0, -9.6, 0), (7, 2.2, 5), .6), box((0, -4, 0), (3.8, 4.4, 3.4), .6), box((1.6, 3, 0), (8.6, 3.4, 5), .6), capsule((-6, 4, 0), (-13, 5, 0), 2.6, .7)), "iron", "anvil", .1)
    P.add(box((2, 7.2, 1), (6.4, .9, 1.4), .3), "ember", "blade", .2)
    P.add(turned(capsule((6, 9, 3), (12.6, 13, 3), 1.0), (6, 9, 3), "z", 0), "wood", "haft", .1)
    P.add(turned(box((4.6, 9.8, 3), (2.4, 3.6, 2.2), .5), (4.6, 9.8, 3), "z", 32), "silver", "hammer", .04)


def sack(P):
    P.add(rough(melt(3, ellipsoid((0, -5, 0), (11.4, 8.6, 9)), ellipsoid((0, 2, 0), (6.6, 6, 6))), .5, 3), "sand", "sack", -.04)
    P.add(cylinder((0, 10, 0), 3.0, 2.6, .5, top=6), "sand", "neck", .04)
    P.add(ring((0, 7.2, 0), 3.4, 1.0), "leather", "tie", .14)
    P.add(disc((0, -4.6, 8.8), 4.4, 1), "gold", "coin", .08)
    P.add(star((0, -4.6), 4, 2.8, 1, 0, 10), "gleam", "mark", .1)


def swords(P):
    """Escaldón trains skills: two crossed practice swords over a round shield."""
    P.add(disc((0, 0, -3), 10.4, 1.4), "teal", "shield", .1)
    P.add(hoop((0, 0, -2.4), 10.4, 1.2), "gold", "rim", -.04)
    for k, s in enumerate((-1, 1)):
        d, _ = blade(P, (-s * 5.4, -6.2), (s * 11.4, 11.8), 1.7, group=f"blade{k}", z=k * 1.8)
        hilt(P, (-s * 5.6, -6.4), d, 3.6, 4.6, z=k * 1.8)


def portal(P):
    P.add(hoop((0, 0, 0), 11.6, 2.3), "arcane", "rim", -.14)
    P.add(disc((0, 0, -1), 10.6, 1), "violet", "well", .0, ("arcane", lambda p: np.abs((np.hypot(p[:, 0], p[:, 1]) - 1.55 * np.arctan2(p[:, 0], p[:, 1])) % 4.87 - 2.4) < .7))
    P.add(ball((0, 0, 0), 2.4), "arcane", "core", .3)


ASSETS = (
    [Asset(f"icon_{p.stem}", "sprites/icons", (ICON, ICON), draw=painted(p), edges=True, frames=False, source=p)
     for p in sorted((Path(__file__).resolve().parents[1] / "pictures/icons").glob("*.png"))]
    + [Asset(n, "sprites/currency", (N, N), loose(f), foot=N / 2, pitch=8, frames=False) for n, f in CURRENCY.items()]
    + [Asset(n, "sprites/currency/ground", (20, 20), loose(f), foot=10, pitch=8, zoom=.6, frames=False) for n, f in CURRENCY.items()]
    + [Asset(f"map_{n}", "ui/mapicons", (N, N), loose(f), foot=N / 2, pitch=10, frames=False) for n, f in
       {"altar": altar, "arehucaz": shard_mark, "forge": anvil, "merchant": sack, "portal": portal, "escaldon": swords}.items()]
    + [Asset(f"map_{n}", "ui/mapicons", (N, N), draw=d, frames=False) for n, d in
       {"decorator": prop("props", "potted_plant", .82, 2), "mirror": prop("props", "mirror", .31, 2, 0), "stash": prop("props", "stash_chest", .62, 4)}.items()]
)
