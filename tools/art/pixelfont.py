#!/usr/bin/env python3
"""Turns a smooth font into a pixel one: each letter is drawn on a grid of the given size and every cell
that is mostly ink becomes a square. Used at twice the grid size, its pixels are the interface's.

    python3 tools/art/pixelfont.py SOURCE.ttf OUT.ttf --grid 24 --weight 500 --name "Pixel Gotisch 24"

The source's licence must allow derived fonts (the SIL Open Font License does, under the same licence and
without its reserved names). Needs `pip install pillow fonttools`.
"""
import argparse

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from PIL import Image, ImageDraw, ImageFont

CELL = 100
CHARS = [chr(c) for c in range(0x20, 0x7F)] + [chr(c) for c in range(0xA0, 0x100)] + list("–—‘’“”…•−Œœ€")


def cells(font, ch, grid, threshold):
    """The rows of ink of a letter as (y, from, to), with y counted up from the baseline."""
    im = Image.new("L", (grid * 4, grid * 4), 0)
    ImageDraw.Draw(im).text((grid, grid * 2), ch, font=font, fill=255, anchor="ls")
    px = im.load()
    for y in range(im.height):
        x = 0
        while x < im.width:
            start = x
            while x < im.width and px[x, y] > threshold:
                x += 1
            if x > start:
                yield grid * 2 - y - 1, start - grid, x - grid
            x += 1


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("source")
    a.add_argument("out")
    a.add_argument("--grid", type=int, required=True)
    a.add_argument("--weight", type=int)
    a.add_argument("--threshold", type=int, default=115)
    a.add_argument("--gap", type=int, help="cells between letters, always the same; without it, the source's own spacing")
    a.add_argument("--name", required=True)
    o = a.parse_args()
    font = ImageFont.truetype(o.source, o.grid)
    if o.weight:
        font.set_variation_by_axes([o.weight])

    glyphs, widths, cmap = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (o.grid * CELL // 2, 0)}, {}
    top = bottom = 0
    for ch in CHARS:
        pen, name, left = TTGlyphPen(None), f"u{ord(ch):04X}", None
        # Equal runs on rows that touch become one rectangle.
        open_, done = {}, []
        for y, x0, x1 in sorted(cells(font, ch, o.grid, o.threshold)):
            if (x0, x1) in open_ and open_[(x0, x1)][1] == y:
                open_[(x0, x1)][1] = y + 1
            else:
                open_[(x0, x1)] = box = [y, y + 1, x0, x1]
                done.append(box)
        ink = (min(b[2] for b in done), max(b[3] for b in done)) if done else (0, 0)
        shift = ink[0] if o.gap and done else 0
        for y0, y1, x0, x1 in done:
            x0, x1 = x0 - shift, x1 - shift
            pen.moveTo((x0 * CELL, y0 * CELL))
            for p in ((x0, y1), (x1, y1), (x1, y0)):
                pen.lineTo((p[0] * CELL, p[1] * CELL))
            pen.closePath()
            left = x0 if left is None else min(left, x0)
            if ord(ch) < 0x7F:
                top, bottom = max(top, y1), min(bottom, y0)
        glyphs[name] = pen.glyph()
        advance = ink[1] - ink[0] + o.gap if o.gap and done else max(1, round(font.getlength(ch)))
        widths[name] = (advance * CELL, (left or 0) * CELL)
        cmap[ord(ch)] = name

    fb = FontBuilder(o.grid * CELL, isTTF=True)
    fb.setupGlyphOrder(list(glyphs))
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(widths)
    fb.setupHorizontalHeader(ascent=top * CELL, descent=bottom * CELL)
    fb.setupNameTable({"familyName": o.name, "styleName": "Regular",
                       "licenseDescription": "SIL Open Font License 1.1", "licenseInfoURL": "https://openfontlicense.org"})
    fb.setupOS2(sTypoAscender=top * CELL, sTypoDescender=bottom * CELL, usWinAscent=top * CELL, usWinDescent=-bottom * CELL)
    fb.setupPost()
    fb.save(o.out)
    print(f"{o.out}: {len(CHARS)} letters on a grid of {o.grid}, {top} up and {-bottom} down")


if __name__ == "__main__":
    main()
