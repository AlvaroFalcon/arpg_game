#!/usr/bin/env python3
"""The icon of the game and of the launcher: the broken Mirror (docs/design/distribution.md -> "Icon").

  python3 tools/art/sculpt/icon.py          # writes assets/ui/icon.{png,ico} and tools/launcher/Assets/icon.ico
  python3 tools/art/sculpt/icon.py --to DIR # somewhere else, with sheet.png: every size, enlarged and as it is

From 128 down to 48 pixels it is the painted picture (`paint.py mirror`) cut straight to each size, never a shrunk copy of the big
one. Below that the Colossus is a smudge, so 32, 24 and 16 are drawn here: the same mirror with only his head.
"""
from __future__ import annotations

import argparse
import io
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from launcher import cut  # noqa: E402
from sculpt import OUTLINE, RAMPS  # noqa: E402

ROOT = HERE.parents[2]
PICTURE = HERE / "pictures" / "mirror.png"
CX, CY, R = 558, 235, 236  # the mirror in the picture, frame included
PAINTED, DRAWN = (128, 64, 48), (32, 24, 16)


def painted(n: int) -> Image.Image:
    art = np.asarray(Image.open(PICTURE).convert("RGB"))
    whole = np.zeros((2 * R, 2 * R, 3), np.uint8)  # its top is one pixel out of the picture
    part = art[max(0, CY - R):CY + R, CX - R:CX + R]
    whole[max(0, R - CY):][:len(part)] = part
    y, x = np.mgrid[:n, :n]
    inside = np.hypot(x + .5 - n / 2, y + .5 - n / 2) <= n * .4925
    return Image.fromarray(np.dstack([np.asarray(cut(whole, n, n)), np.where(inside, 255, 0).astype(np.uint8)]))


def drawn(n: int) -> Image.Image:
    c, k, wide = n / 2, n / 32, max(2, round(n * .1))
    y, x = np.mgrid[:n, :n]
    dx, dy = x + .5 - c, y + .5 - c
    d = np.hypot(dx, dy)
    disc, glass = d <= c - .2, d <= c - wide - .6
    out = np.zeros((n, n, 3), np.uint8)
    # The glass: a swirl that is brightest behind the head.
    turn = np.sin(np.arctan2(dy, dx) * 2 + d / n * 14)
    for where, ramp, tone in ((True, "frost", 1), (turn > .3, "arcane", 1), (turn < -.5, "frost", 2), ((d < n * .2) & (turn < .3), "spirit", 3)):
        out[np.broadcast_to(where, d.shape)] = RAMPS[ramp][tone]
    im = Image.fromarray(out)
    pen = ImageDraw.Draw(im)
    at = lambda *pts: [(px * k, py * k) for px, py in pts]
    if n >= 24:
        for a, b in (((16, 13), (9, 3)), ((16, 13), (24, 4)), ((9, 19), (1, 15)), ((24, 18), (31, 15))):
            pen.line(at(a, b), fill=OUTLINE)
    pen.polygon(at((4, 32), (7, 25), (11.5, 22.5), (11.5, 15.5), (14, 13), (18, 13), (20.5, 15.5), (20.5, 22.5), (25, 25), (28, 32)), fill=RAMPS["night"][0])
    for m in (-1, 1):
        s = lambda *pts: at(*[(16 + m * px, py) for px, py in pts])
        pen.polygon(s((3, 15.5), (7, 14), (7.8, 6), (11, 11.5), (10, 17), (4.5, 19.5)), fill=RAMPS["ember"][0])
        pen.polygon(s((4, 16), (7.6, 14.8), (8.2, 8), (9.8, 11.5), (9, 16), (4.5, 18)), fill=RAMPS["ember"][1])
        eye = max(1, round(1.7 * k))
        ex, ey = int(c + (1.4 * k if m > 0 else -1.4 * k - eye)), round(20 * k)
        pen.rectangle([ex, ey, ex + eye - 1, ey + eye - 1], fill=RAMPS["gleam"][2])
    out = np.array(im)
    # The frame goes over everything, lit from the upper left.
    out[disc & ~glass] = OUTLINE
    ring = disc & (d > c - wide)
    out[ring] = RAMPS["gold"][2]
    out[ring & (dx + dy > c * .5)] = RAMPS["gold"][1]
    out[ring & (dx + dy < -c * .75)] = RAMPS["gold"][3]
    return Image.fromarray(np.dstack([out, np.where(disc, 255, 0).astype(np.uint8)]))


def ico(images: list[Image.Image]) -> bytes:
    """A Windows icon: plain bitmaps, which every program reads, and PNG for the one of 256."""
    head, body = struct.pack("<3H", 0, 1, len(images)), b""
    for im in images:
        n = im.width
        if n >= 256:
            buffer = io.BytesIO()
            im.save(buffer, "PNG", optimize=True)
            data = buffer.getvalue()
        else:
            a = np.asarray(im.convert("RGBA"))[::-1]
            bits = np.packbits(a[..., 3] == 0, axis=1)
            mask = np.zeros((n, (n + 31) // 32 * 4), np.uint8)
            mask[:, :bits.shape[1]] = bits
            data = struct.pack("<3I2H6I", 40, n, n * 2, 1, 32, 0, 0, 0, 0, 0, 0) + a[..., [2, 1, 0, 3]].tobytes() + mask.tobytes()
        head += struct.pack("<4B2H2I", n % 256, n % 256, 0, 0, 1, 32, len(data), 6 + 16 * len(images) + len(body))
        body += data
    return head + body


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--to", type=Path)
    to = ap.parse_args().to
    images = [painted(n) for n in PAINTED] + [drawn(n) for n in DRAWN]
    # The one of 256 is the one of 128 at twice its size: its own cut has details nobody sees, and as a PNG would not fit in
    # the place that Godot's program has for it (scripts/set_exe_icon.py).
    images.insert(0, images[0].resize((256, 256), Image.NEAREST))
    data = ico(images)
    for path in [to / "icon.ico"] if to else [ROOT / "assets/ui/icon.ico", ROOT / "tools/launcher/Assets/icon.ico"]:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    images[0].save((to or ROOT / "assets/ui") / "icon.png", optimize=True)
    if to:
        sheet, x = Image.new("RGB", (1700, 330), (40, 43, 50)), 10
        for im in images:
            big = im.resize((im.width * max(1, 224 // im.width),) * 2, 0)
            sheet.paste(big, (x, 10), big)
            sheet.paste(im, (x, 300 - im.height // 2), im) if im.width <= 48 else None
            x += big.width + 12
        sheet.save(to / "sheet.png")


if __name__ == "__main__":
    main()
