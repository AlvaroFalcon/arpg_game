"""The floors: 32x32 tiles in a 4x2 sheet (row 0: four floors; row 1: two liquids, the wall, the rune or mosaic).
Every floor of a sheet has the same pixels along its edges, so any of them can lie next to any other."""
import numpy as np

from asset import Asset
from sculpt import OUTLINE, RAMPS

T = 32
Y, X = np.mgrid[:T, :T]


def noise(seed, x=X, y=Y):
    """The same pseudo-random number in 0..1 for a pixel, always."""
    v = np.sin(x * 12.9898 + y * 78.233 + seed * 37.719) * 43758.5453
    return v - np.floor(v)


def inner(margin=4):
    """True away from the tile's edges, where variants may differ."""
    return (np.minimum(X, T - 1 - X) >= margin) & (np.minimum(Y, T - 1 - Y) >= margin)


def paint(ramp, tone):
    return np.array(RAMPS[ramp], np.uint8)[np.clip(tone, 0, 4)]


def lit(stone, joint, base, speck, seed, worn=0):
    """Tones of a paved floor: dark joints, light on the upper left edge of each stone, dark on the lower right."""
    up = np.roll(joint, 1, 0) | np.roll(joint, 1, 1)
    low = np.roll(joint, -1, 0) | np.roll(joint, -1, 1)
    tone = base + np.where(up & ~joint, 1, 0) - np.where(low & ~up & ~joint, 1, 0)
    n = noise(seed)
    tone = tone + np.where((n > 1 - speck) & inner(2), 1, 0) - np.where((n < speck) & inner(2), 1, 0)
    if worn:
        soft = np.sin(X * 2 * np.pi / T * 2 + seed) * np.sin(Y * 2 * np.pi / T + seed * 1.7) + .5 * np.sin((X + 2 * Y) * 2 * np.pi / T + seed)
        tone = tone - np.where((soft > .75) & inner(3) & ~joint, worn, 0)
    return np.where(joint, 0, tone)


def cells(points):
    """Rounded, irregular stones around the points: which stone each pixel belongs to, and how far it is from the joint."""
    p = np.array(points, float)
    d = np.stack([np.hypot((X + .5 - x + T / 2) % T - T / 2, (Y + .5 - y + T / 2) % T - T / 2) for x, y in p])
    order = np.sort(d, 0)
    return d.argmin(0), order[1] - order[0]


def slabs(rows):
    """Squared stones: rows as (height, [x of each joint])."""
    joint, who, top = np.zeros((T, T), bool), np.zeros((T, T), int), 0
    for k, (height, xs) in enumerate(rows):
        band = (Y >= top) & (Y < top + height)
        joint |= band & (Y == top + height - 1)
        who[band] = k * 10
        for x in xs:
            joint |= band & (X == x)
            who[band & (X > x)] += 1
        who[band & (X > max(xs))] = k * 10  # it goes on in the next tile
        top += height
    return who, joint


def crack(seed, x, y, length, turn=.6):
    """A crack walking down from (x, y)."""
    m, a = np.zeros((T, T), bool), noise(seed, 3, 5) * 6.28
    for k in range(length):
        if 3 <= x < T - 3 and 3 <= y < T - 3:
            m[int(y), int(x)] = True
        a += (noise(seed, k, 1) - .5) * 2 * turn
        x, y = x + np.cos(a), y + np.sin(a)
    return m


def over(img, mask, ramp, tone):
    img[mask] = RAMPS[ramp][tone]


# ---------------------------------------------------------------- floors

def ashen(v):
    """Broken slabs of ash rock; here and there the embers still show through."""
    edge = [(0, 4), (0, 18), (13, 0), (25, 0)]
    middle = [[(11, 14), (22, 21), (17, 9)], [(15, 16)], [(10, 11), (21, 14), (13, 23)], [(16, 11), (17, 23)]][v]
    who, gap = cells(edge + middle)
    joint = gap < 1.5
    img = paint("ash", lit(who, joint, 2 - (who >= 4) * (noise(v, who, 7) > .62), .05, 11 + v, 1))
    for k in range([1, 2, 1, 2][v]):
        c = crack(v * 7 + k, 9 + 7 * k, 7 + 5 * k, 12)
        over(img, c, "ash", 0)
        over(img, np.roll(c, (1, 1), (0, 1)) & ~c & ~joint & inner(), "ash", 3)
    if v == 3:
        over(img, crack(21, 9, 7, 5), "ember", 0)  # a coal still alive in the crack
    return img


def crypt(v):
    """Grave slabs, with what is left of their owners."""
    who, joint = slabs([(16, [9, 25]), (16, [1, 17])])
    if v in (1, 3):
        joint |= (Y == 7 + 16 * (v == 3)) & (X > (9 if v == 1 else 1)) & (X < (25 if v == 1 else 17))
    joint |= np.roll(joint, 1, 0) & np.roll(joint, 1, 1) & (noise(v + 3) > .5) & inner(2)  # worn corners
    img = paint("crypt", lit(who, joint, 2 - ((who == 1) & (v == 2)) - ((who == 11) & (v == 0)), .06, 21 + v, 1))
    c = crack(v + 40, 13, 5 + 12 * (v % 2), 10)
    over(img, c, "crypt", 0)
    over(img, np.roll(c, (1, 1), (0, 1)) & ~c & ~joint & inner(), "crypt", 3)
    if v == 2:
        for x0, y0, dx, dy, n in ((12, 6, 1, .35, 8),):  # a bone
            for k in range(n):
                x, y = int(x0 + dx * k), int(round(y0 + dy * k))
                img[y, x], img[y + 1, x] = RAMPS["bone"][3], RAMPS["bone"][1]
                if k in (0, n - 1):
                    img[y - 1, x], img[y + 1, x] = RAMPS["bone"][3], RAMPS["bone"][2]
    return img


def drowned(v):
    """The floor of a drowned temple: smooth slabs, weed in the joints, water left standing."""
    who, joint = slabs([(11, [13, 29]), (11, [5, 21]), (10, [10, 26])])
    img = paint("tide", lit(who, joint, 2 - (noise(v, who, 3) > .7) * (who % 10 > 0), .04, 31 + v, 0))
    near = joint | np.roll(joint, 1, 0) | np.roll(joint, -1, 0) | np.roll(joint, 1, 1)
    weed = near & inner(3) & (np.sin(X * .7 + v * 2) * np.sin(Y * .6 + v) > [.35, .6, .2, .5][v])
    over(img, weed, "drowned", 1)
    over(img, weed & (noise(v + 8) > .55), "drowned", 2)
    if v in (1, 2):
        px, py = (17, 15) if v == 1 else (14, 20)
        r = np.hypot((X - px) / 1.7, Y - py) + .6 * np.sin(np.arctan2(Y - py, X - px) * 3 + v)
        over(img, (r < 5) & inner(3), "tide", 1)
        over(img, (r < 5) & (r > 4) & (Y < py) & inner(3), "tide", 3)
        over(img, (np.abs(Y - py + 1) < 1) & (np.abs(X - px + 2) < 3), "tide", 4)
    return img


def cobble(v):
    """The town's round cobblestones."""
    edge = [(0, 3), (0, 12), (0, 21), (0, 28), (8, 0), (16, 0), (25, 0)]
    middle = [[(8, 8), (16, 9), (24, 8), (7, 16), (15, 17), (23, 16), (9, 24), (17, 25), (25, 24)],
              [(9, 9), (18, 8), (25, 10), (8, 18), (17, 17), (24, 18), (13, 25), (22, 25)],
              [(8, 7), (15, 11), (23, 8), (9, 15), (24, 16), (16, 19), (8, 23), (17, 26), (25, 24)],
              [(10, 8), (19, 9), (26, 9), (8, 17), (16, 16), (24, 18), (10, 25), (18, 24)]][v]
    who, gap = cells(edge + middle)
    joint = gap < 1.7
    dark = noise(v, who * 1.0, 2) > .66
    img = paint("stone", lit(who, joint, 3 - (dark & (who >= 7)), .03, 41 + v))
    warm = (who >= 7) & (noise(v, who * 1.0, 9) > .7) & ~joint
    img[warm] = paint("sand", lit(who, joint, 2, .03, 41 + v))[warm]
    over(img, joint & inner(3) & (noise(v + 60) > .8), "leaf", 1)
    return img


def marble(v=0):
    """Polished slabs, light against dark."""
    img = paint("marble", 3 + 0 * X)
    half = T // 2
    other = ((X // half) + (Y // half)) % 2 == 1
    img[other] = RAMPS["marble"][2]
    for k, (x, y, n) in enumerate(((3, 4, 12), (20, 19, 11), (19, 3, 10), (4, 21, 11))):
        c = crack(k + 3, x, y, n, .5) & ((X // half) == x // half) & ((Y // half) == y // half)
        over(img, c, "marble", 2 if k < 2 else 3)
    over(img, (X % half == 0) | (Y % half == 0), "marble", 4)
    over(img, (X % half == half - 1) | (Y % half == half - 1), "marble", 1)
    return img


def planks(v=0):
    img = paint("wood", 2 + 0 * X)
    for k in range(4):
        band = (Y // 8) == k
        g = np.sin(X * 2 * np.pi / T * 2 + 1.3 * np.sin(X * 2 * np.pi / T + k) + (Y % 8) * 1.7 + k * 2)
        over(img, band & (g > .82), "wood", 1)
        over(img, band & (g < -.9), "wood", 3)
        x = [6, 22, 13, 29][k]
        over(img, band & (Y % 8 == 0), "wood", 3)
        over(img, band & ((X == x) | (Y % 8 == 7)), "wood", 0)
        over(img, band & (Y % 8 == 2) & ((X == x - 2) | (X == (x + 2) % T)), "iron", 3)
        over(img, band & (Y % 8 == 5) & ((X == x - 2) | (X == (x + 2) % T)), "iron", 2)
    return img


def grass(v=0):
    soft = np.sin(X * 2 * np.pi / T * 2 + 1.5 * np.sin(Y * 2 * np.pi / T)) * np.sin(Y * 2 * np.pi / T * 2 + 1.2 * np.sin(X * 2 * np.pi / T + 1))
    img = paint("leaf", 2 + (soft > .55) - 0 * X)
    for k in range(46):  # blades: two or three pixels, lit at the tip
        x, y = int(noise(1, k, 0) * T), int(noise(2, k, 0) * T)
        lean = int(noise(3, k, 0) * 3) - 1
        for j, tone in enumerate((1, 2, 3, 4 if k % 3 == 0 else 3)):
            img[(y - j) % T, (x + (lean if j > 1 else 0)) % T] = RAMPS["leaf"][tone]
    for k, (x, y, ramp) in enumerate(((6, 9, "white"), (24, 6, "gold"), (15, 22, "white"), (27, 25, "gold"))):
        for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
            img[y + dy, x + dx] = RAMPS[ramp][4 if dy < 0 or dx < 0 else 3]
        img[y, x] = RAMPS["gleam"][1]
    return img


def carpet(v=0):
    """A damask that repeats without a seam."""
    u, w = np.abs(X - 15.5), np.abs(Y - 15.5)
    img = paint("red", 2 + ((X + Y) % 2 == 0) * ((X // 2 + Y // 2) % 2 == 0))
    ring = np.abs(u + w - 15) < 1
    over(img, ring, "gold", 2)
    over(img, np.abs(u + w - 12) < .6, "red", 1)
    r, a = np.hypot(u, w), np.arctan2(Y - 15.5, X - 15.5)
    over(img, r < 6 + 2.4 * np.cos(4 * a), "gold", 2)
    over(img, r < 4 + 2.2 * np.cos(4 * a), "gold", 4)
    over(img, r < 2.2, "azure", 2)
    r2, a2 = np.hypot(15.5 - u, 15.5 - w), np.arctan2(15.5 - w, 15.5 - u)
    over(img, r2 < 4.4 + 2 * np.cos(4 * a2), "gold", 1)
    over(img, r2 < 2.4 + 1.4 * np.cos(4 * a2), "gold", 3)
    return img


# ---------------------------------------------------------------- the second row

def liquid(ramp, v):
    f = 2 * np.pi / T
    wave = np.sin(X * f * 2 + 1.6 * np.sin(Y * f + v * 2)) + np.sin(Y * f * 3 + 1.4 * np.sin(X * f * 2 + v)) + .3 * noise(v + 70)
    return paint(ramp, 0 + (wave > -.9) + (wave > .5) + (wave > 1.5))


def bricks(x, y, ramp, moss=None):
    """The wall's courses: (ramp, tone) at a point of its face; big blocks, so its voxel model stays light."""
    course, off = y // 8, 8 * ((y // 8) % 2)
    bx = (x + off) % 16
    if y % 8 == 0 or bx == 15:
        return ramp, 0
    block = noise(course * 3.0, (((x + off) % T) // 16) * 1.0, 4.0)
    tone = 2 + (block > .6)
    return ramp, tone + 1 if y % 8 == 7 or bx == 0 else tone - 1 if y % 8 == 1 or bx == 14 else tone


def wall_face(ramp):
    return np.array([[RAMPS[r][t] for r, t in (bricks(x, T - 1 - y, ramp) for x in range(T))] for y in range(T)], np.uint8)


def wall_model(ramp, tall=44):
    """The block that stands on a wall tile in the 3D view: 32x44x32 voxels."""
    def f():
        out = np.zeros((T, tall, T), np.int32)
        colours = [(*c, 0) for c in RAMPS[ramp]]
        for y in range(tall):
            line = np.array([bricks(x, y, ramp)[1] if y < tall - 4 else (4 if y == tall - 1 else 3 if y > tall - 4 else 0) for x in range(T)]) + 1
            out[:, y, 0] = out[:, y, -1] = line
            out[0, y, :] = out[-1, y, :] = np.roll(line, 8)
        # The top has no border of its own: many blocks side by side are one paved roof.
        off = 8 * ((Y // 16) % 2)
        joint = ((X + off) % 16 == 15) | (Y % 16 == 15)
        lit_edge = ((X + off) % 16 == 0) | (Y % 16 == 0)
        out[:, -1, :] = np.where(joint, 2, 3 + lit_edge - (noise(6) > .97)).T
        inside = np.s_[1:-1, :-1, 1:-1]
        out[inside] = np.where(out[inside] == 0, -1, out[inside])
        return out, np.array(colours, int)
    return f


def rune(img, ramp):
    """A circle of power cut into the floor."""
    img = img.copy()
    x, y = X - 15.5, Y - 15.5
    r, a = np.hypot(x, y), np.arctan2(x, y)
    line = (np.abs(r - 14) < .6) | (np.abs(r - 11) < .5)
    for k in range(3):  # a triangle and its reverse
        for s in (1, -1):
            n = np.radians(120 * k + (60 if s > 0 else 0))
            line |= (np.abs(x * np.sin(n) + y * np.cos(n) - 5.4) < .55) & (r < 11)
    line |= (np.abs((a * 12 / np.pi) % 2 - 1) < .22) & (r > 11) & (r < 14)
    line |= r < 1.6
    over(img, np.roll(line, 1, 0) & ~line, "void", 0)
    over(img, line, ramp, 0)
    over(img, line & ((r < 1.6) | (noise(9) > .72)), ramp, 1)
    return img


def mosaic(img, field, star, rim):
    img = img.copy()
    x, y = X - 15.5, Y - 15.5
    r, a = np.hypot(x, y), np.arctan2(x, y)
    over(img, r < 15.4, "stone", 0)
    over(img, r < 14.6, rim, 2)
    over(img, (r < 14.6) & ((a * 16 / np.pi) % 2 < 1), rim, 3)
    over(img, r < 12, "stone", 0)
    over(img, r < 11.2, field, 2)
    over(img, (r < 11.2) & ((X + Y) % 3 == 0), field, 3)
    for turn, long, thick, tones in ((np.pi / 4, 8.0, 3.4, (1, 2)), (0, 11.0, 3.4, (2, 4))):
        t = (a + turn) % (np.pi / 2) - np.pi / 4
        t = np.where(np.abs(t) > 0, np.pi / 4 - np.abs(t), 0)
        side = ((a + turn) % (np.pi / 2)) < np.pi / 4
        point = r * np.cos(t) / long + r * np.sin(t) / thick < 1
        over(img, point, star, tones[0])
        over(img, point & side, star, tones[1])
    over(img, r < 1.8, "blood", 3)
    return img


def sheet(floors, water, wall, last):
    def draw(anim, i, yaw):
        top = [f() for f in floors]
        rows = np.concatenate([np.concatenate(top, 1), np.concatenate([liquid(water, 0), liquid(water, 1), wall_face(wall), last(top[0])], 1)], 0)
        return np.concatenate([rows, np.full((*rows.shape[:2], 1), 255, np.uint8)], 2)
    return draw


def four(f):
    return [lambda v=v: f(v) for v in range(4)]


def tileset(name, *a):
    return Asset(name, "tiles", (4 * T, 2 * T), draw=sheet(*a), tiles=True, wall=wall_model(a[2]), edges=True)


ASSETS = [
    tileset("ashen_arena", four(ashen), "ember", "ash", lambda f: rune(f, "ember")),
    tileset("bone_crypt", four(crypt), "poison", "crypt", lambda f: rune(f, "spirit")),
    tileset("drowned_mirror", four(drowned), "frost", "tide", lambda f: rune(f, "frost")),
    tileset("town", four(cobble), "azure", "sand", lambda f: mosaic(f, "marble", "gold", "red")),
    tileset("town_floors", [marble, planks, grass, carpet], "azure", "marble", lambda f: mosaic(f, "white", "gold", "azure")),
]
