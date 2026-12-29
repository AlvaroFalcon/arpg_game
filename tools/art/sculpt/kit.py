"""Bodies, clothes, hair and weapons for the humanoid figures, in the Arcanist's proportions (his 32x48 sheet:
chin 19 above the feet, belt 11, shoulders 18, a head as wide as the body). A figure is composed by calling
these in its own module; everything follows the pose."""
from __future__ import annotations

import numpy as np

from sculpt import (OUTLINE, RAMPS, Part, Stamp, V, above, ball, below, box, capsule, carve, cloth, cylinder, disc,
                    ellipsoid, gem, meet, melt, ring, slab, turned, union, unit)


class Body:
    """One frame of a humanoid. `anim`: idle, walk/move, attack (0 wind-up, 1 strike), hurt."""

    def __init__(self, anim: str = "idle", i: int = 0, tall: float = 1.0, stride: float = 3.0):
        self.parts: list[Part] = []
        self.stamps: list[Stamp] = []
        self.anim, self.i, self.t = anim, i, tall
        walk = anim in ("walk", "move")
        self.phase = i * np.pi / 2
        self.s = np.sin(self.phase) if walk else 0.0  # swing of the legs, -1..1
        self.walk, self.stride = walk, stride
        self.b = 0.7 * abs(np.cos(self.phase)) - 0.3 if walk else -0.7 * i if anim == "idle" else [0.4, -0.9][i % 2] if anim == "attack" else 0.0
        self.lean = {"attack": [-0.8, 1.8][i % 2]}.get(anim, 0.0)  # the upper body leans forwards (z)
        self.arms_at: dict[int, np.ndarray] = {}

    def add(self, sdf, ramp, group, light=0.0, vein=None, shade=None):
        self.parts.append(Part(sdf, ramp, group, light, vein, shade))

    def y(self, y: float) -> float:
        """A height of the upper body, with its breathing."""
        return y * self.t + self.b

    def z(self, y: float, z: float = 0.0) -> float:
        return z + self.lean * max(0.0, y - 9) / 12

    def at(self, x, y, z=0.0) -> np.ndarray:
        return V(x, self.y(y), self.z(y, z))

    # ------------------------------------------------------------ legs

    def legs(self, ramp="leather", boot="leather", trim=None, wide=2.1, thick=1.55, greave=None, knee=None, boot_top=3.6, light=0.0):
        for side, k in ((-1, 1), (1, -1)):
            step = k * self.s * self.stride
            lift = max(0.0, -k * np.cos(self.phase)) * 1.5 if self.walk else 0.0
            if self.anim == "attack":
                step = -side * [-1.0, 2.2][self.i % 2]
            t = self.t
            hip, kn, an = (side * wide * .85, 9.6 * t + self.b, 0), (side * wide, 5.4 * t + self.b * .4 + lift, step * .55 + .7), (side * wide * 1.03, 2.0 + lift, step)
            leg, shoe = f"leg{side}", f"boot{side}"
            self.add(capsule(hip, kn, thick * 1.05, thick * .95), ramp, leg, light)
            self.add(capsule(kn, an, thick * .95, thick * .85), greave or ramp, leg, light)
            if knee:
                self.add(ellipsoid((kn[0], kn[1], kn[2] + .8), (1.5, 1.4, 1.1)), knee, shoe, .02)
            self.add(capsule((side * wide * 1.04, 1.25 + lift, step - .5), (side * wide * 1.1, 1.05 + lift, step + 1.9), 1.5, 1.3), boot, shoe, .02)
            self.add(capsule((side * wide * 1.03, 1.4 + lift, step), (side * wide * 1.02, boot_top + lift, step * .9 + .15), 1.55, 1.7), boot, shoe, .02)
            if trim:
                self.add(ring((side * wide * 1.02, boot_top + .5 + lift, step * .9 + .15), 1.5, .5), trim, shoe, .06)

    # ------------------------------------------------------------ torso

    def torso(self, ramp, vein=None, light=0.0, wide=3.9, deep=2.7, chest=4.6):
        self.add(capsule(self.at(0, 11.5), self.at(0, 13.5), wide * .82, wide * .9), ramp, "chest", light, vein)
        self.add(ellipsoid(self.at(0, 15.6), (chest, 3.9 * self.t, deep)), ramp, "chest", light, vein)

    def belt(self, ramp="leather", buckle="gold", y=11.0, r=3.5, light=.02):
        self.add(ring(self.at(0, y), r, .85, 1, .82), ramp, "belt", light)
        if buckle:
            self.add(ellipsoid(self.at(0, y, r * .82 + .6), (1.2, 1.1, .7)), buckle, "buckle", .1)

    def skirt(self, ramp, length=4.8, r0=3.5, r1=5.2, trim=None, tear=.5, folds=6, y=11.2, sz=.82, light=0.0, split=False, group="skirt"):
        vein = None
        hem = self.y(y) - length + 1.1 + tear * .4
        if trim:
            vein = (trim, lambda p: (p[:, 1] < hem) | (split and (np.abs(np.abs(p[:, 0]) - .9 - (self.y(y) - p[:, 1]) * .28) < .45) & (p[:, 2] > 0)))
        cut = (lambda q: .5 - (np.abs(q[..., 0]) + np.minimum(0, q[..., 1]) * .22) - np.where(q[..., 2] > 0, 0, 9)) if split else None
        self.add(cloth(self.at(0, y), length, r0, r1 + .3 * abs(self.s), .6, tear, folds, .3 + self.phase * .3, sz, cut), ramp, group, light, vein)

    def robe(self, ramp, trim=None, r1=6.0, tear=.35, light=0.0, vein=None, length=10.6):
        """To the feet; the walk shows in its swing."""
        hem = self.y(11.6) - length + 1.2
        veins = [] if vein is None else vein if isinstance(vein, list) else [vein]
        if trim:
            veins = veins + [(trim, lambda p: p[:, 1] < hem)]
        sway = self.s * .9
        body = cloth((0, self.y(11.6), 0), length, 3.3, r1, .7, tear, 6, self.phase * .5, .85)
        self.add(lambda p: body(p - np.stack([np.zeros(len(p)), np.zeros(len(p)), sway * np.clip((8 - p[..., 1]) / 8, 0, 1)], -1)) * .95, ramp, "skirt", light, veins)
        self.add(cylinder((0, self.y(6.3), 0), 3.6, 4.2, .4, sz=.8), "void", "skirt")

    def cape(self, ramp, length=15.0, r1=6.2, y=18.6, trim=None, tear=.8, light=.02, folds=4, sz=.62):
        hem = self.y(y) - length + 1.5
        self.add(cloth(self.at(0, y, -1.5), length, 3.3, r1 + .5 * self.s, .6, tear, folds, self.phase * .5, sz, lambda q: q[..., 2] + .5), ramp, "cape", light,
                 (trim, lambda p: p[:, 1] < hem) if trim else None)

    def collar(self, ramp, r=2.9, thick=1.25, y=18.9, light=.05, group="collar"):
        self.add(ring(self.at(0, y, .1), r, thick, 1, .9), ramp, group, light)

    # ------------------------------------------------------------ arms

    def hand(self, side: int, rest=None) -> np.ndarray:
        """Where a hand is in this pose; the weapon hand is side -1 (the character's right)."""
        if self.archer:
            ahead = 3.6 if self.yaw == 90 else 0  # from the side, clear of the body
            if self.anim == "attack":  # aims with the bow arm out, then lets go
                return self.at(*[[V(-3.6, 17.2, 1.0), V(6.2, 15.8, 6.2 + ahead)], [V(-6.4, 17.0, -2.6), V(6.2, 15.8, 6.6 + ahead)]][self.i % 2][0 if side < 0 else 1])
            if side > 0:
                return self.at(7.0, 11.8, 4.2 + ahead) + V(0, .25 * abs(self.s), self.s * .8)
        if self.anim == "attack":
            p = [[V(-6.6, 21.5, -1.5), V(4.6, 14.5, 3.4)], [V(-3.4, 14.0, 6.6), V(5.8, 12.5, -.8)]][self.i % 2][0 if side < 0 else 1]
            return self.at(*p)
        r = V(5.9, 11.6, 1.3) if rest is None else V(*rest)
        return self.at(side * r[0], r[1], r[2] + (self.reach if side < 0 else 0)) + V(0, .25 * abs(self.s), -side * -self.s * 1.9)

    def arms(self, upper, lower=None, hand="skin", cuff=None, pad=None, pad_trim=None, pad_size=(2.5, 1.9, 2.4), thick=1.45, rest=None, light=0.0, shoulder=4.7):
        for side in (-1, 1):
            sh, ha = self.at(side * shoulder, 17.4), self.hand(side, rest)
            mid = (sh + ha) / 2
            el = mid + V(side * .9, -.5, -.9)
            g = f"arm{side}"
            self.add(capsule(sh, el, thick, thick * .95), upper, g, light)
            self.add(capsule(el, ha + (el - ha) * .18, thick * .95, thick * .9), lower or upper, g, light)
            if cuff:
                self.add(capsule(ha + (el - ha) * .32, ha + (el - ha) * .2, thick * 1.08), cuff, g, .06)
            self.add(ball(ha, 1.3), hand, f"hand{side}", .02)
            if pad:
                self.add(ellipsoid(self.at(side * (shoulder + .5), 18.2), pad_size), pad, f"pad{side}", -.02)
                if pad_trim:
                    self.add(ring(self.at(side * (shoulder + .5), 17.4), pad_size[0] * .9, .5), pad_trim, f"pad{side}", .02)
            self.arms_at[side] = ha

    # ------------------------------------------------------------ head

    def head(self, skin="skin", r=(5.3, 5.2, 5.1), y=24.6):
        self.hy = self.y(y) + self.b * .15
        self.hz = self.z(y)
        self.add(ellipsoid((0, self.hy, self.hz), r), skin, "head", .02)
        return self.hy

    def H(self, x, y, z=0.0) -> np.ndarray:
        """A point measured from the middle of the head."""
        return V(x, self.hy + y, self.hz + z)

    def hair(self, ramp, back=2.2, volume=1.0, brow=.9, light=0.0, locks=True):
        """The mass of the hair, open over the face; `back`: how far it falls behind."""
        shell = ellipsoid(self.H(0, 1.3, -.8), (6.3 * volume, 5.7 * volume, 5.9 * volume))
        self.add(carve(shell, box(self.H(0, -4.6 + brow, 6.2), (4.6, 4.6, 6.0), 1.2), box(self.H(0, -3.9 + brow, 6.4), (9, 5.2, 6.4), 1.2)), ramp, "hair", light)
        if back:
            self.add(capsule(self.H(0, -.5, -3.6), self.H(0, -1.5 - back, -3.8), 3.6, 2.6), ramp, "hair", light)
        if locks:
            for i, (x, dx, ln) in enumerate(((-3.7, -.7, 3.4), (-1.6, -.6, 2.5), (.6, -.2, 2.2), (2.5, .4, 2.8), (4.2, .5, 3.6))):
                self.add(capsule(self.H(x, 3.8, 3.9 - abs(x) * .25), self.H(x + dx, 3.8 - ln, 5.3 - abs(x) * .4), 1.35, .4), ramp, f"lock{i % 2}", light + .03)

    def spikes(self, ramp, points, light=0.0):
        for i, (a, b, ra) in enumerate(points):
            self.add(capsule(self.H(*a), self.H(*b), ra, .3), ramp, f"spike{i % 3}", light)

    def hood(self, ramp, trim=None, light=0.0, point=1.0):
        """Up over the head, open in front."""
        y = self.hy
        hole, r = V(0, y - .4, self.hz + 6.6), V(8.5, 5.4, 6.4)
        shell = carve(ellipsoid(self.H(0, .7, -.7), (6.6, 6.5, 6.4)), ellipsoid(hole, r))
        rim = lambda p: np.abs(np.linalg.norm((p - hole) / r, axis=1) - 1.1) < .12
        self.add(shell, ramp, "hood", light, (trim, rim) if trim else None)
        if point:
            self.add(capsule(self.H(0, 3.4, -2.8), self.H(0, 3.2 + point * .3, -6.4 - point), 3.4, .8), ramp, "hood", light)

    def band(self, ramp, y=2.3, gem_ramp=None, tails=False, light=.05, r=5.75):
        self.add(ring(self.H(0, y, -.6), r, .75, 1, .97), ramp, "band", light)
        if gem_ramp:
            self.add(ellipsoid(self.H(0, y, 5.2), (1.4, 1.0, .8)), gem_ramp, "gem", .08)
        if tails:
            for k, (dx, dy) in enumerate(((3.2, -2.4), (1.4, -4.4))):
                self.add(capsule(self.H(1, y, -5.8), self.H(1 + dx + self.s, y + dy, -8.6), .9, .45), ramp, f"tail{k}", light)

    def face(self, iris, skin="skin", brow="hair_dark", mouth=True, masked=None, dy=-1):
        """Eyes, cheeks and mouth by hand; `masked`: a ramp that covers from the nose down."""
        s, m = RAMPS[skin], RAMPS[masked] if masked else None
        e = RAMPS[iris]
        lg = {"K": OUTLINE, "B": RAMPS[brow][1], "b": s[1], "c": s[2], "d": s[3], "e": s[4], "i": e[1], "1": m and m[1], "2": m and m[2], "3": m and m[3]}
        # As sober as the Arcanist's: two dark strokes that end in the colour of the iris.
        front = [".dddeeddd.", "dbKdeedKbd", "ddKeeeeKdd", "ddieeeeidd", "ccdeeeedcc", ".cdddcddc.", "...bccb..."]
        side = ["dddee.", "eeeKd.", "eeeKe.", "eedied", "cdeeee", "cdddc.", ".bccb."]
        if not mouth:
            front[5], side[5] = ".cddddddc.", "cddddd"
        if masked:
            front[4:] = ["2333333332", ".22333322.", "..112211.."]
            side[4:] = ["233333", "223332", ".1122."]
        self.stamps.append(Stamp(front, lg, tuple(self.H(0, 0)), -5, dy, {"head", "mask"}) if self.yaw == 0 else Stamp(side, lg, tuple(self.H(0, 0)), 0, dy if masked else dy + 1, {"head", "mask"}))
        if self.yaw not in (0, 90):
            self.stamps.pop()

    yaw = 0
    archer = False  # a bow in the off hand, held away from the body
    reach = 0.0  # how far in front the weapon hand rests (staves, so they do not cover the face from the side)

    # ------------------------------------------------------------ gear

    def aim(self, rest=(-.32, .88, .34)) -> np.ndarray:
        """Where the weapon points."""
        if self.anim == "attack":
            return [unit(-.35, .75, -.55), unit(.42, -.12, .9)][self.i % 2]
        return unit(*rest)

    def sword(self, side=-1, length=12.5, blade="silver", hilt="gold", grip="leather", w=1.25, d=None, curve=0.0, guard=2.3, light=.16, group=""):
        h = self.arms_at[side]
        d = self.aim() if d is None else unit(*d)
        across = unit(*np.cross(d, V(0, .2, 1))) if abs(d[2]) < .95 else V(1, 0, 0)
        g = f"{group}{side}"
        self.add(capsule(h - d * 1.9, h + d * 1.0, .62), grip, "grip" + g)
        if hilt:
            self.add(ball(h - d * 2.3, .85), hilt, "grip" + g)
            self.add(capsule(h + d * 1.5 - across * guard, h + d * 1.5 + across * guard, .65), hilt, "guard" + g, .04)
        if curve:
            mid = h + d * length * .55 - across * curve
            self.add(union(capsule(h + d * 1.8, mid, w * .85, w * .8), capsule(mid, h + d * length, w * .8, .35)), blade, "blade" + g, light)
        else:
            self.add(capsule(h + d * 1.9, h + d * length, w, .4), blade, "blade" + g, light)

    def bow(self, ramp="wood", length=16.0, grip="leather", string="white"):
        """A long bow in the off hand (set `archer` first)."""
        h = self.arms_at[1]
        up, out = unit(.1, 1, .12), unit(.62, 0, .78) if self.yaw != 90 else V(0, 0, 1)
        tips = [h + up * k * length / 2 - out * 1.8 for k in (-1, 1)]
        for k, tip in zip((-1, 1), tips):
            mid = h + up * k * length * .28 + out * 1.0
            self.add(union(capsule(h + out * .6, mid, .8, .75), capsule(mid, tip, .75, .5)), ramp, "bow", .1)
        self.add(capsule(h - up * 1.4 + out * .6, h + up * 1.4 + out * .6, 1.0), grip, "bowgrip")
        nock = self.arms_at[-1] if self.anim == "attack" and self.i % 2 == 0 else (tips[0] + tips[1]) / 2
        for tip in tips:
            self.add(capsule(tip, nock, .32), string, "string", -.1)
        if self.anim == "attack" and self.i % 2 == 0:
            self.add(capsule(nock, h + out * 3.5, .4), string, "shot", .1)

    def quiver(self, ramp="leather", rim="gold", feathers="white"):
        """On the back, over the weapon hand's shoulder."""
        low, top = self.at(2.6, 11.5, -4.0), self.at(-3.6, 20.0, -4.6)
        self.add(capsule(low, top, 1.7, 1.9), ramp, "quiver")
        self.add(ball(top, 1.95), rim, "quiver", .02)
        d = unit(*(top - low))
        for k, (x, z) in enumerate(((-1.0, .3), (.5, -.7), (.6, .9))):
            at = top + V(x, 0, z) + d * 1.5
            self.add(capsule(at, at + d * (3.0 + k * .5), .8, .55), feathers, f"arrow{k}", .02)

    def staff(self, side=-1, ramp="wood", up=15.0, down=9.0, d=None, thick=.62) -> np.ndarray:
        h = self.arms_at[side]
        d = (unit(-.1, 1, .06) if self.anim != "attack" else [unit(-.25, 1, -.3), unit(.12, .75, .65)][self.i % 2]) if d is None else unit(*d)
        down = min(down, (h[1] - .6) / max(d[1], .2))
        self.add(capsule(h - d * down, h + d * up, thick, thick * 1.1), ramp, "staff")
        return h + d * up

    def orb(self, at, ramp, r=1.9, claw=None):
        self.add(ball(at, r), ramp, "orb", -.05)
        if claw:
            self.add(ring(at - V(0, r * .8, 0), r * .75, .5), claw, "claw", .05)
            for k in (-1, 1):
                self.add(capsule(at + V(k * r * .8, -r * .8, 0), at + V(k * r * 1.25, r * .45, 0), .55, .35), claw, "claw", .05)

    def shield(self, side=1, r=4.6, rim="silver", face="wood", boss="gold", vein=None):
        h = self.arms_at[side]
        c = h + (V(side * 1.0, .8, 1.8) if self.anim != "attack" else V(side * 1.0, 0, 1.5))
        self.add(disc(c, r, .65), rim, "shield", .04)
        self.add(disc(c + V(0, 0, .25), r - 1.1, .7), face, "shield_face", .02, vein(c) if vein else None)
        if boss:
            self.add(ellipsoid(c + V(0, 0, 1), (1.3, 1.3, .9)), boss, "boss", .08)

    def done(self):
        return self.parts, self.stamps


def body(anim, i, yaw, **kw) -> Body:
    b = Body(anim, i, **kw)
    b.yaw = yaw
    return b
