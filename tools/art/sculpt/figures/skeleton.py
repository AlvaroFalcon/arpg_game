"""Crypt skeleton: a fallen guard in a horned helm, with a torn red cloak, a chipped sword and a round shield."""
import numpy as np

from asset import FACING, Asset
from sculpt import OUTLINE, RAMPS, Part, Stamp, V, above, box, capsule, carve, cloth, disc, ellipsoid, ring

B, S = RAMPS["bone"], RAMPS["spirit"]
LEGEND = {"K": OUTLINE, "a": B[0], "b": B[1], "c": B[2], "d": B[3], "e": B[4], "E": S[0], "F": S[2], "W": S[3]}
FACE = [".cddeeeeeedcb.",
        ".dKKKKdeKKKKc.",
        ".dKEFKddKEFKb.",
        ".dKFWKddKFWKb.",
        ".ccKKcKKcKKcb.",
        ".bcdddKKdddca.",
        "..bddddddddb..",
        "..KdKdKdKcKb..",
        "..KcKdKcKcKa..",
        "...bbccccba..."]
FACE_SIDE = ["cddeeed.",
             "ccdKKKde",
             "bcKKEFKd",
             "bcKKFWKd",
             "bccKKKdK",
             "abcddddK",
             ".abdddd.",
             "..KdKdK.",
             "..KcKdK.",
             "..bbccb."]
RIBS = ["ddcKdKddc",
        "KKKcdcKKK",
        "deddKdddc",
        "KKKcdcKKK",
        ".ddcKcdc.",
        ".KKcdcKK."]


def frame(anim: str, i: int, yaw: int):
    phase = i * np.pi / 2
    walk = anim == "move"
    s = np.sin(phase) if walk else 0.0
    bob = 0.7 * abs(np.cos(phase)) - 0.3 if walk else -0.8 * i  # idle: breathing
    parts: list[Part] = []

    def add(sdf, ramp, group, light=0.0, vein=None):
        parts.append(Part(sdf, ramp, group, light, vein))

    for side, k in ((-1, 1), (1, -1)):
        step = k * s * 3.6
        lift = max(0.0, -k * np.cos(phase)) * 1.7 if walk else 0.0
        hip, knee, ankle = (side * 2.4, 11.5 + bob, 0), (side * 2.9, 6.6 + bob * .5 + lift, step * .55 + .8), (side * 3.0, 2.2 + lift, step)
        leg, boot = f"leg{side}", f"boot{side}"
        add(capsule(hip, knee, 1.2, 1.0), "bone", leg)
        add(ellipsoid(knee, (1.5, 1.4, 1.5)), "bone", leg, .05)
        add(capsule(knee, ankle, 1.0, .95), "bone", leg)
        add(box((side * 3.1, 1.2 + lift, step + .7), (1.75, 1.25, 2.3), 1.0), "leather", boot, .04)
        add(ring((side * 3.05, 3.0 + lift, step), 1.45, .65), "leather", boot, .14)

    add(cloth((0, 13.8 + bob, 0), 5.6, 3.4, 5.4, .55, 1.4, 5, .6, .8), "red", "skirt")
    add(ring((0, 13.7 + bob, 0), 3.5, .95, 1, .8), "leather", "belt")
    add(ellipsoid((0, 13.6 + bob, 3.6), (1.4, 1.4, .8)), "gold", "buckle", .15)

    add(capsule((0, 13 + bob, -.5), (0, 23 + bob, -.5), 1.1), "bone", "chest")
    add(ellipsoid((0, 18.8 + bob, -.3), (3.5, 3.6, 2.2)), "void", "chest")
    for y, r in ((16.4, 3.3), (18.4, 4.1), (20.4, 4.4)):
        add(ring((0, y + bob, .2), r, .65, 1, .78), "bone", "chest", .12)

    # Sword arm (screen left) and shield arm, swinging against the legs.
    el, hand = V(-7.9, 17.6 + bob, -.4 - s * 1.0), V(-9.4, 13.8 + bob, 1.6 - s * 2.0)
    add(capsule((-5.7, 21.6 + bob, 0), el, 1.05, .95), "bone", "sword_arm")
    add(capsule(el, hand, .95, .9), "bone", "sword_arm")
    add(ellipsoid(hand, (1.45, 1.4, 1.4)), "bone", "sword_hand", .08)
    d = V(-.38, .86, .34) / np.linalg.norm(V(-.38, .86, .34))
    across = V(.91, .40, 0)
    add(capsule(hand - d * 2.4, hand + d * 1.4, .7), "leather", "grip")
    add(ellipsoid(hand - d * 2.8, (1, 1, 1)), "gold", "grip")
    add(capsule(hand + d * 1.8 - across * 2.4, hand + d * 1.8 + across * 2.4, .75), "gold", "guard")
    add(capsule(hand + d * 2.4, hand + d * 14.5, 1.5, .6), "rust", "blade", .14)

    el, hand = (7.4, 17.4 + bob, .6 + s * .8), (7.4, 15.2 + bob, 3.4 + s * 1.4)
    add(capsule((5.7, 21.6 + bob, 0), el, 1.05, .95), "bone", "shield_arm")
    add(capsule(el, hand, .95), "bone", "shield_arm")
    c = V(8.4, 15.4 + bob, 4.6 + s * 1.4)
    add(disc(c, 5.2, .7), "iron", "shield", .08)
    add(disc(c + V(0, 0, .25), 4.0, .75), "wood", "shield_wood", 0, ("leather", lambda p, x=c[0]: np.abs((p[:, 0] - x + 1.3) % 2.6 - 1.3) < .3))
    add(ellipsoid(c + V(0, 0, 1), (1.6, 1.6, 1.0)), "gold", "boss", .1)

    for side in (-1, 1):
        add(ellipsoid((side * 5.9, 22.2 + bob, 0), (2.7, 2.1, 2.6)), "iron", f"pauldron{side}", -.02)
        add(ring((side * 5.9, 21.2 + bob, 0), 2.4, .55), "gold", f"pauldron{side}")
    add(ring((0, 23.8 + bob, .2), 3.7, 1.6, 1, .85), "red", "scarf", .1)
    add(cloth((0, 23.8 + bob, -2.0), 14.6, 3.6, 6.4 + .6 * s, .6, 1.7, 5, phase * .5, .55, lambda q: q[..., 2] + .4), "red", "cloak")

    y = 30.8 + bob * 1.15  # centre of the skull
    skull = ellipsoid((0, y + .3, 0), (6.9, 6.2, 6.3))
    add(skull, "bone", "skull", .04)
    add(box((0, y - 5.0, 2.4), (3.8, 1.5, 2.8), 1.0), "bone", "skull")
    helm = above(carve(ellipsoid((0, y + 1.7, -.6), (7.9, 6.9, 7.4)), box((0, y - 4.7, 6), (6.3, 6.1, 7.2), 1.0)), y - 4.2)
    add(helm, "iron", "helm", -.05)
    add(ring((0, y + 2.6, -.5), 7.7, .85, 1, .96), "gold", "band", -.06)
    add(ellipsoid((0, y + 2.7, 7.2), (1.3, 1.4, .8)), "ember", "gem", -.3)
    for side in (-1, 1):
        add(capsule((side * 6.6, y + 4.6, -.5), (side * 9.6, y + 6.6, .2), 1.7, 1.25), "bone", f"horn{side}")
        add(capsule((side * 9.6, y + 6.6, .2), (side * 10.6, y + 10.2, .8), 1.25, .4), "bone", f"horn{side}", .05)

    head = (0, y + 1.4, 0)
    stamps = {0: [Stamp(RIBS, LEGEND, (0, 20.4 + bob, 0), -4, -1, {"chest"}), Stamp(FACE, LEGEND, head, -7, 2, {"skull", "helm", "scarf", "chest"})],
              90: [Stamp(FACE_SIDE, LEGEND, head, 0, 1)]}.get(yaw, [])
    return parts, stamps


ASSETS = [Asset("skeleton", "sprites/enemies", (40, 48), frame, anims=[("idle", 2, 1.6), ("move", 4, 7.0)], views=FACING)]
