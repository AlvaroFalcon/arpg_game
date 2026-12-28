"""The playable classes and ascendancies, on the Arcanist's proportions (his own sheet is drawn by hand)."""
import numpy as np

from asset import FACING, Asset
from kit import body
from sculpt import V, ball, box, capsule, cloth, ellipsoid, gem, ring, slab, turned


def warrior(b):
    b.legs("night", "leather", greave="silver", knee="gold", light=.05)
    b.torso("iron", ("gold", lambda p: np.abs(p[:, 1] - b.y(16.4) + np.abs(p[:, 0]) * .5) < .5), light=.05)
    b.skirt("red", 4.6, trim="gold", split=False, r1=5.0)
    b.belt("leather")
    b.cape("red")
    b.collar("red")
    b.arms("red", "iron", pad="silver", pad_trim="gold")
    b.head()
    b.hair("hair_red", 1.6)
    b.spikes("hair_red", [((-4, 3.4, 1), (-7.4, 5.2, .4), 2.0), ((-2, 4.8, .5), (-4, 8.2, 0), 2.1), ((1.4, 5, .4), (2.6, 8.8, -.6), 2.2), ((4, 3.6, 0), (7.4, 5.8, -.6), 2.0),
                          ((-5, 0, -1), (-7.4, -1.6, -1.4), 1.9), ((5, 0, -1), (7.4, -1.4, -1.6), 1.9), ((0, 3, -4), (0, 5.4, -8), 2.4), ((0, -1, -5), (0, -2.4, -8), 2.2)])
    b.band("red", gem_ramp="silver", tails=True, light=.12)
    b.face("ember", brow="hair_red")
    b.shield(vein=lambda c: ("gold", lambda p: (np.abs(p[:, 0] - c[0]) < .5) | (np.abs(p[:, 1] - c[1]) < .5)), rim="silver", face="iron")
    b.sword()


def barbarian(b):
    b.legs("leather", "fur", trim="hair_brown", light=.08, thick=1.7)
    b.torso("tan", ("night", lambda p: np.abs(p[:, 0] * .75 + p[:, 1] - b.y(15.3)) < .75), chest=5.1, deep=3.0)
    b.skirt("hair_brown", 4.4, r1=5.4, tear=1.3, folds=9, light=-.04)
    b.belt("leather", "bone")
    b.arms("tan", "tan", hand="tan", cuff="leather", thick=1.7, shoulder=5.0)
    for side in (-1, 1):
        for k in range(5):
            a = k * 1.25
            b.add(capsule(b.at(side * 5.0 + np.cos(a) * 1.2, 18.6, np.sin(a) * 1.2), b.at(side * 5.6 + np.cos(a) * 3.0, 16.6 + (k % 2), np.sin(a) * 2.8), 1.7, .5), "sand", f"furs{side}{k % 2}", -.02)
    b.collar("sand", 3.0, 1.2, y=18.3, light=-.02)
    b.head("tan")
    b.hair("hair_brown", 6.5, 1.0, light=-.05)
    b.spikes("hair_brown", [((-4.6, 1, -1), (-7.4, -5, -.5), 2.4), ((4.6, 1, -1), (7.4, -5, -.5), 2.4), ((-3.5, 4, 0), (-6.4, 6.4, -1), 1.9), ((3.5, 4, 0), (6.4, 6.2, -1), 1.9),
                            ((0, 5, 0), (.6, 8, -2), 2.0), ((-2.5, -3, -4.5), (-4, -9, -5), 2.3), ((2.5, -3, -4.5), (4, -9, -5), 2.3), ((0, -4, -5), (0, -10, -5.4), 2.4)])
    b.face("gleam", "tan", "hair_brown")
    # A great axe, in the weapon hand.
    h, d = b.arms_at[-1], b.aim((-.12, .97, .2))
    b.add(capsule(h - d * 5, h + d * 11, .7), "wood", "haft")
    b.add(ball(h - d * 5.2, 1.0), "iron", "haft")
    c, side = h + d * 9, np.cross(d, V(0, 0, 1))
    side = side / (np.linalg.norm(side) + 1e-9)
    for k in (-1, 1):
        b.add(axe_blade(c, d, side * k), "silver", "axe", .04)
    b.add(capsule(c - d * 1.6, c + d * 1.6, 1.15), "gold", "axehead", .02)


def axe_blade(c, up, out, reach=5.0, tall=3.7):
    """Half a double axe: grows from the haft at c towards `out`."""
    flat = np.cross(up, out)

    def f(p):
        q = p - c
        x, y, z = q @ out, q @ up, q @ flat
        edge = 1.1 + (tall - 1.1) * np.clip(x / reach, 0, 1) ** 1.4
        d = np.maximum(np.abs(y) - edge, np.hypot(x, y * .75) - reach)
        return np.maximum(np.maximum(d, -x), np.abs(z) - np.clip(1.0 - x * .13, .4, 1)) * .75
    return f


def paladin(b):
    b.legs("azure", "gold", greave="white", knee="gold", light=.03)
    b.torso("white", ("gold", lambda p: (np.abs(p[:, 0]) < .55) | (np.abs(p[:, 1] - b.y(16.6)) < .5)), light=-.04, chest=4.8)
    b.skirt("azure", 5.0, trim="gold", r1=5.3)
    b.belt("gold", "silver", light=-.02)
    b.cape("azure", 15.6, trim="gold")
    b.collar("white", light=-.02)
    b.arms("azure", "white", pad="white", pad_trim="gold", pad_size=(2.9, 2.2, 2.7))
    b.head()
    b.hair("hair_gold", 1.8, light=-.02)
    b.spikes("hair_gold", [((3.5, 3.4, .6), (6.6, 1.2, 1.0), 2.0), ((-3.6, 3.2, .6), (-6.6, .6, 1.0), 2.0), ((1, 5, 0), (3.4, 6.6, -1.5), 2.2), ((0, -1, -5), (0, -3.6, -6.6), 2.2)])
    b.band("gold", 2.6, "azure", r=5.8)
    b.face("azure", brow="hair_gold")
    b.shield(r=5.2, rim="gold", face="white", boss="gold", vein=lambda c: ("azure", lambda p: ((np.abs(p[:, 0] - c[0]) < .8) | (np.abs(p[:, 1] - c[1] - .6) < .8))))
    b.sword(length=13.5, w=1.45)


def samurai(b):
    b.legs("night", "sand", light=.02)
    b.torso("night", ("red", lambda p: (np.abs(np.abs(p[:, 0]) - (p[:, 1] - b.y(13.5)) * .5) < .5) & (p[:, 2] > 0)), light=.06)
    b.skirt("red", 8.2, r1=5.9, tear=.3, folds=8, light=.03)
    b.belt("gold", None, light=-.05)
    b.arms("night", "night", light=.06, thick=1.7)
    for side in (-1, 1):  # plates of the shoulder guards
        for k in range(3):
            b.add(box(b.at(side * (5.5 + k * .45), 18.3 - k * 1.5, 0), (1.7, .75, 2.3), .5), "red", f"sode{side}{k % 2}", .06 - k * .03)
    b.collar("night", 2.8, 1.1, light=.05)
    b.head()
    b.hair("hair_dark", 1.4, light=.02)
    b.add(ellipsoid(b.H(0, 6.8, -2.2), (2.1, 2.0, 2.1)), "hair_dark", "bun", .04)
    b.add(ring(b.H(0, 5.4, -2.0), 1.7, .7), "red", "tie", .1)
    b.spikes("hair_dark", [((0, 7, -3), (2.2, 8.4, -6), 1.3), ((-4.4, 1, .6), (-6.0, -3.4, 1.2), 1.4), ((4.4, 1, .6), (6.0, -3.4, 1.2), 1.4)])
    b.face("blood", brow="hair_dark")
    b.sword(length=16, w=.95, curve=-1.1, hilt="gold", grip="red", guard=1.2)
    h = b.at(4.2, 11.4, -1)
    b.add(capsule(h + V(-.6, 1.4, 2.2), h + V(2.6, -4.2, -6.5), .85, .6), "blood", "scabbard", -.15)


def ninja(b):  # the Hunter: the Rogue herself (hair, eyes, greens and leather), now an archer of the woods
    b.archer = True
    b.legs("leather", "leather", trim="gold", light=.02)
    b.torso("green", ("leather", lambda p: np.abs(p[:, 0] * .8 - p[:, 1] + b.y(15.0)) < .8), light=.02)
    b.skirt("green", 4.6, r1=5.0, tear=.7, folds=8, trim="leather")
    b.belt("leather", "gold")
    b.quiver()
    b.arms("green", "leather", pad="leather", pad_size=(2.3, 1.6, 2.2), light=.02)
    b.head()
    b.hair("hair_brown", 1.6, .97, light=.1)
    b.spikes("hair_brown", [((-5.0, .6, -1.6), (-5.9, -5.0, -1.2), 1.8), ((5.0, .6, -1.6), (5.9, -5.0, -1.2), 1.8)], light=.08)
    b.face("poison", brow="hair_brown")
    b.collar("sand", 3.0, 1.35, light=-.04)
    # The hat: a brim that ends in a point in front, a crown, and a feather.
    b.add(turned(ellipsoid(b.H(0, 4.7, -.4), (7.0, 1.0, 7.4)), b.H(0, 4.7, 0), "x", 6), "green", "brim", .05)
    b.add(ellipsoid(b.H(0, 5.7, -.9), (5.8, 3.7, 5.9)), "green", "crown", -.03)
    b.add(capsule(b.H(0, 5.8, 3.0), b.H(0, 5.2, 8.4), 1.9, .5), "green", "crown", -.03)
    b.add(ring(b.H(0, 5.7, -.8), 5.8, .55, 1, 1.02), "leather", "hatband", .05)
    b.add(capsule(b.H(5.0, 5.8, .6), b.H(7.2, 11.0, -4.4), 1.15, .5), "red", "feather", .16)
    b.bow()


def rogue(b):
    b.legs("leather", "leather", trim="gold", light=.03)
    b.torso("green", ("gold", lambda p: np.abs(p[:, 0] * .8 - p[:, 1] + b.y(15.0)) < .6), light=.02)
    b.skirt("green", 5.2, r1=5.4, tear=1.1, folds=7, trim="gold", split=True)
    b.belt("leather", "gold")
    b.add(ellipsoid(b.at(3.4, 10.4, 1.8), (1.3, 1.4, 1.2)), "leather", "pouch", .12)
    b.cape("green", 12.5, tear=1.5, light=-.03)
    b.arms("green", "leather", cuff="gold", light=.02)
    b.head()
    b.hair("hair_brown", 0, .93)
    b.hood("green", "gold", point=2.0)
    b.collar("sand", 3.0, 1.35, light=-.04)
    b.face("poison", brow="hair_brown")
    for side in (-1, 1):
        b.sword(side, 9.0, w=1.1, hilt="gold", guard=1.5, d=None if side < 0 else V(.45, .7, .55))


def assassin(b):
    b.legs("night", "leather", trim="violet", light=.02)
    b.torso("violet", ("gold", lambda p: np.abs(p[:, 0] * .8 + p[:, 1] - b.y(15.0)) < .55), light=-.1)
    b.skirt("violet", 6.0, r1=5.4, tear=1.6, folds=6, light=-.12, split=True)
    b.belt("leather", "gold")
    b.cape("night", 14.0, tear=2.0, light=.03, trim="violet")
    b.arms("violet", "night", hand="night", light=-.08)
    b.head()
    b.hair("hair_dark", 0, .93, light=-.02)
    b.hood("violet", None, light=-.16, point=2.4)
    b.add(ellipsoid(b.H(0, -2.8, .7), (4.9, 2.9, 4.7)), "violet", "mask", -.02)
    b.collar("violet", 3.0, 1.35, light=-.1)
    b.face("arcane", brow="hair_dark", masked="violet")
    for side in (-1, 1):
        b.sword(side, 9.5, blade="poison", w=1.0, hilt="gold", guard=1.3, d=None if side < 0 else V(.45, .7, .55), light=-.35)


def ascendant(b):
    b.reach = 3.2
    b.legs("white", "gold")
    b.torso("white", ("azure", lambda p: (np.abs(np.abs(p[:, 0]) - (p[:, 1] - b.y(13)) * .5) < .5) & (p[:, 2] > 0)), light=-.04)
    b.robe("white", "azure", 6.0, light=-.04, vein=("azure", lambda p: (np.abs(p[:, 0]) < .5) & (p[:, 2] > 0)))
    b.belt("azure", "gold", light=.05)
    b.arms("white", "white", cuff="azure", light=-.04, thick=1.7)
    b.collar("azure", 2.8, 1.0, light=.06)
    b.head()
    b.hair("silver", 9.5, 1.02, light=.06)
    b.spikes("silver", [((-4.8, 0, -.4), (-6.4, -9, -.2), 1.9), ((4.8, 0, -.4), (6.4, -9, -.2), 1.9), ((-2.4, -4, -4.6), (-3.4, -13, -4.4), 2.4), ((2.4, -4, -4.6), (3.4, -13, -4.4), 2.4)], light=.05)
    b.add(ring(b.H(0, 9.4, -1), 4.0, .8, 1, .95), "gleam", "halo", -.05)
    b.face("frost", brow="silver")
    top = b.staff(ramp="gold", up=13, thick=.55)
    b.add(gem(top + V(0, 1.6, 0), 1.9, 3.2, 2.4, 6), "frost", "orb", -.2)
    for k in (-1, 1):
        b.add(capsule(top + V(k * .6, -1.4, 0), top + V(k * 2.9, 1.4, 0), .6, .4), "gold", "claw", .06)


def warlock(b):
    b.reach = 3.2
    b.legs("night", "night")
    b.torso("violet", ("arcane", lambda p: (np.abs(p[:, 0]) < .5) & (p[:, 2] > 0)), light=-.1)
    b.robe("violet", "blood", 6.2, tear=1.2, light=-.12)
    b.belt("blood", "arcane")
    b.cape("blood", 15.6, tear=1.6, light=-.04)
    b.arms("violet", "violet", cuff="gold", light=-.1, thick=1.65, pad="night", pad_trim="gold", pad_size=(2.6, 1.7, 2.4))
    b.collar("blood", 3.0, 1.2, light=.02)
    b.head()
    b.hair("hair_dark", 3.0)
    b.spikes("hair_dark", [((-4.6, 0, -.4), (-6.8, -4.2, 0), 1.8), ((4.6, 0, -.4), (6.8, -4.2, 0), 1.8), ((0, 5, 0), (1.6, 7.6, -2), 2)])
    for k in (-1, 1):
        b.add(capsule(b.H(k * 4.0, 4.2, .4), b.H(k * 7.6, 6.0, .8), 1.6, 1.2), "bone", f"horn{k}")
        b.add(capsule(b.H(k * 7.6, 6.0, .8), b.H(k * 8.0, 10.6, 1.6), 1.2, .35), "bone", f"horn{k}", .06)
    b.face("blood", brow="hair_dark")
    top = b.staff(up=13.5)
    b.orb(top + V(0, 2.0, 0), "arcane", 2.0, "gold")


def sage(b):
    b.reach = 3.2
    b.legs("green", "leather")
    b.torso("teal", ("gold", lambda p: (np.abs(np.abs(p[:, 0]) - (p[:, 1] - b.y(13)) * .5) < .5) & (p[:, 2] > 0)), light=.02)
    b.robe("teal", "gold", 6.0, vein=("sand", lambda p: (np.abs(p[:, 0]) < 1.1) & (p[:, 2] > 0)))
    b.belt("gold", "teal", light=-.02)
    b.arms("teal", "teal", cuff="gold", thick=1.75)
    b.collar("gold", 2.7, .9)
    b.head()
    b.hair("teal", 2.6, 1.02, light=.14)
    b.spikes("teal", [((-4.8, 1.4, -.2), (-5.6, -4.2, .8), 1.9), ((4.8, 1.4, -.2), (5.6, -4.2, .8), 1.9), ((0, 5.2, -1), (1.2, 7.4, -3), 1.8)], light=.14)
    b.band("gold", 2.7, "gleam", r=5.95)
    b.face("poison", brow="teal")
    top = b.staff(up=13.5)
    b.orb(top + V(0, 2.0, 0), "gleam", 2.0, "wood")
    h = b.arms_at[1] + V(1.4, .6, 1.8)  # an open book
    for k in (-1, 1):
        b.add(turned(box(h + V(k * 1.7, 0, 0), (1.8, 2.5, .45), .2), h, "y", -k * 24), "leather", "cover", .05)
        b.add(turned(box(h + V(k * 1.6, 0, .55), (1.5, 2.1, .4), .2), h, "y", -k * 24), "white", "pages", 0,
              ("iron", lambda p: (np.abs((p[:, 1] - h[1]) % 1.6 - .8) < .22) & (np.abs(p[:, 0] - h[0]) > .8)))


LOOKS = {f.__name__: f for f in (ascendant, assassin, barbarian, ninja, paladin, rogue, sage, samurai, warlock, warrior)}


def frame(name):
    def f(anim, i, yaw):
        b = body(anim, i, yaw)
        LOOKS[name](b)
        return b.done()
    return f


ANIMS = [("idle", 2, 2.381), ("walk", 4, 8.333), ("attack", 2, 7.143, False)]
ASSETS = [Asset(n, "sprites/player", (48, 48), frame(n), foot=5 if n == "warlock" else 3, anims=ANIMS, views=FACING) for n in LOOKS]  # his robe reaches lower
