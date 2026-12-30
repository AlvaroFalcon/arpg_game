#!/usr/bin/env python3
"""Builds the interface's pixel fonts (assets/fonts/ui) from the free ones in tools/art/fonts.

    python3 tools/art/pixelfont.py

Each font has one size at which every one of its pixels is one pixel of the screen, and that size is what the
interface asks for (docs/design/menus.md -> "Look"):

- InkTitle, InkHead: Grenze Gotisch, a smooth blackletter, redrawn on a grid of 24 and of 18. Asked for at 48 and
  36, their pixels are two of the interface's units, like the brush strokes'.
- InkText10, InkText15: Jersey, already a pixel font, drawn 10 and 15 pixels tall. 18 units is 18 pixels at 720p (the
  first) and 27 at 1080p (the second).
- InkLead15, InkLead20: the next size up, 24 units, the same way.

The Jersey ones get numbers of one width, line heights that are the same for both, and the signs the texts use that the
originals lack. All are under the SIL Open Font License, like their sources. Needs `pip install pillow fonttools`.
"""
import functools
import math
import pathlib
import shutil

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont

HERE = pathlib.Path(__file__).parent
SOURCE, OUT = HERE / "fonts", HERE.parent.parent / "assets" / "fonts" / "ui"
CHARS = [chr(c) for c in range(0x20, 0x7F)] + [chr(c) for c in range(0xA0, 0x100)] + list("–—‘’“”…•−Œœ€")


def boxes(runs):
    """Merges runs of ink (y, from, to) on rows that touch into rectangles."""
    open_, done = {}, []
    for y, x0, x1 in sorted(runs):
        if (x0, x1) in open_ and open_[(x0, x1)][1] == y:
            open_[(x0, x1)][1] = y + 1
        else:
            open_[(x0, x1)] = box = [y, y + 1, x0, x1]
            done.append(box)
    return done


def runs_of(im, threshold, x_of, y_of):
    px = im.load()
    for y in range(im.height):
        x = 0
        while x < im.width:
            start = x
            while x < im.width and px[x, y] > threshold:
                x += 1
            if x > start:
                yield y_of(y), x_of(start), x_of(x)
            x += 1


def draw(pen, rects, cell):
    for y0, y1, x0, x1 in rects:
        pen.moveTo((x0 * cell, y0 * cell))
        for p in ((x0, y1), (x1, y1), (x1, y0)):
            pen.lineTo((p[0] * cell, p[1] * cell))
        pen.closePath()


def from_smooth(source, name, grid, weight, gap=None, threshold=115):
    cell = 100
    font = ImageFont.truetype(str(SOURCE / source), grid)
    font.set_variation_by_axes([weight])
    glyphs, widths, cmap = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (grid * cell // 2, 0)}, {}
    top = bottom = 0
    for ch in CHARS:
        im = Image.new("L", (grid * 4, grid * 4), 0)
        ImageDraw.Draw(im).text((grid, grid * 2), ch, font=font, fill=255, anchor="ls")
        rects = boxes(runs_of(im, threshold, lambda x: x - grid, lambda y: grid * 2 - y - 1))
        ink = (min(b[2] for b in rects), max(b[3] for b in rects)) if rects else (0, 0)
        if gap and rects:  # the same gap after every letter, whatever the source's own spacing
            rects = [[y0, y1, x0 - ink[0], x1 - ink[0]] for y0, y1, x0, x1 in rects]
            advance, left = ink[1] - ink[0] + gap, 0
        else:
            advance, left = max(1, round(font.getlength(ch))), ink[0]
        if ord(ch) < 0x7F and rects:
            top, bottom = max(top, max(b[1] for b in rects)), min(bottom, min(b[0] for b in rects))
        pen = TTGlyphPen(None)
        draw(pen, rects, cell)
        glyph = f"u{ord(ch):04X}"
        glyphs[glyph], widths[glyph], cmap[ord(ch)] = pen.glyph(), (advance * cell, left * cell), glyph
    fb = FontBuilder(grid * cell, isTTF=True)
    fb.setupGlyphOrder(list(glyphs))
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(widths)
    fb.setupHorizontalHeader(ascent=top * cell, descent=bottom * cell)
    fb.setupNameTable({"familyName": name, "styleName": "Regular", "licenseDescription": "SIL Open Font License 1.1",
                       "licenseInfoURL": "https://openfontlicense.org"})
    fb.setupOS2(sTypoAscender=top * cell, sTypoDescender=bottom * cell, usWinAscent=top * cell, usWinDescent=-bottom * cell)
    fb.setupPost()
    fb.save(OUT / f"{name}.ttf")
    print(f"{name}: {top} up, {-bottom} down")


def signs(cap):
    """The signs the original lacks, drawn on a square as tall as its capitals: name -> polygons and strokes."""
    w = max(2, round(cap / 5))
    c, m = cap, cap / 2
    head = c * 0.32
    return {
        "→": [("line", 0, m, c, m, w), ("poly", [(c - head - 1, m - head), (c, m), (c - head - 1, m + head)])],
        "←": [("line", 0, m, c, m, w), ("poly", [(head + 1, m - head), (0, m), (head + 1, m + head)])],
        "↑": [("line", m, 0, m, c, w), ("poly", [(m - head, head + 1), (m, 0), (m + head, head + 1)])],
        "↓": [("line", m, 0, m, c, w), ("poly", [(m - head, c - head - 1), (m, c), (m + head, c - head - 1)])],
        "▶": [("poly", [(c * .15, 0), (c * .75, m), (c * .15, c)])],
        "▼": [("poly", [(0, c * .25), (c, c * .25), (m, c * .8)])],
        "◆": [("poly", [(m, c * .1), (c * .9, m), (m, c * .9), (c * .1, m)])],
        "✓": [("line", c * .08, c * .55, c * .38, c * .85, w), ("line", c * .38, c * .85, c * .95, c * .18, w)],
        "∞": [("ring", c * .02, c * .28, c * .54, c * .78, w), ("ring", c * .5, c * .28, c * 1.02, c * .78, w)],
        "≥": [("line", c * .1, c * .1, c * .8, c * .38, w), ("line", c * .8, c * .38, c * .1, c * .66, w), ("line", c * .1, c * .92, c * .85, c * .92, w)],
        "≤": [("line", c * .8, c * .1, c * .1, c * .38, w), ("line", c * .1, c * .38, c * .8, c * .66, w), ("line", c * .1, c * .92, c * .85, c * .92, w)],
        "≈": [("line", c * .05, c * .38, c * .35, c * .28, w), ("line", c * .35, c * .28, c * .6, c * .42, w), ("line", c * .6, c * .42, c * .9, c * .3, w),
              ("line", c * .05, c * .74, c * .35, c * .64, w), ("line", c * .35, c * .64, c * .6, c * .78, w), ("line", c * .6, c * .78, c * .9, c * .66, w)],
    }


def from_pixels(source, name, size, line):
    """`size`: the size at which one of its pixels is one of the screen's. `line`: pixels above and below the baseline."""
    font = TTFont(SOURCE / source)
    glyf, cmap, hmtx = font["glyf"], font.getBestCmap(), font["hmtx"]
    cell = functools.reduce(math.gcd, {abs(v) for ch in "HEaxiMTL" for p in glyf[cmap[ord(ch)]].coordinates for v in p})
    cap = round(font["OS/2"].sCapHeight / cell)

    # Numbers of one width; the 1 gets a foot, or it would float in its place.
    stem = max(2, round(cap / 5))
    one = TTGlyphPen(None)
    wide = max(hmtx[cmap[ord(d)]][0] for d in "0123456789")
    foot = round(wide / cell) - 1 - (round(wide / cell) - 1 - stem) % 2
    mid = (foot - stem) // 2
    draw(one, [[0, stem, 0, foot], [stem, cap, mid, mid + stem], [cap - 2 * stem + (stem > 3), cap - stem + (stem > 3), max(0, mid - stem), mid]], cell)
    glyf[cmap[ord("1")]] = one.glyph()
    hmtx[cmap[ord("1")]] = (wide, 0)
    for d in "023456789":
        g = cmap[ord(d)]
        spare = (wide - hmtx[g][0]) // cell
        if spare:
            pen = TTGlyphPen(None)
            recording = DecomposingRecordingPen(font.getGlyphSet())
            font.getGlyphSet()[g].draw(recording)
            shift = (spare + 1) // 2 * cell
            recording.replay(TransformPen(pen, (1, 0, 0, 1, shift, 0)))
            left = hmtx[g][1] + shift
            glyf[g] = pen.glyph()
            hmtx[g] = (wide, left)

    order = list(font.getGlyphOrder())
    # The rule between the parts of a text, "─": one thin line that joins the next.
    pen, half = TTGlyphPen(None), size // 2
    draw(pen, [[cap // 2, cap // 2 + 1, 0, half]], cell)
    glyf.glyphs["ink2500"], hmtx.metrics["ink2500"] = pen.glyph(), (half * cell, 0)
    order.append("ink2500")
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap[0x2500] = "ink2500"
    for ch, shapes in signs(cap).items():
        scale = 8
        im = Image.new("L", (cap * scale * 2, cap * scale * 2), 0)
        d = ImageDraw.Draw(im)
        at = lambda x, y: ((x + cap / 2) * scale, (y + cap / 2) * scale)
        for kind, *v in shapes:
            if kind == "line":
                d.line([at(v[0], v[1]), at(v[2], v[3])], fill=255, width=int(v[4] * scale))
            elif kind == "ring":
                d.ellipse([at(v[0], v[1]), at(v[2], v[3])], outline=255, width=int(v[4] * scale * .85))
            else:
                d.polygon([at(*p) for p in v[0]], fill=255)
        im = im.resize((cap * 2, cap * 2), Image.BOX)
        rects = boxes(runs_of(im, 120, lambda x: x, lambda y: cap - (y - cap // 2) - 1))
        left = min(b[2] for b in rects)
        rects = [[y0, y1, x0 - left + 1, x1 - left + 1] for y0, y1, x0, x1 in rects]
        pen, glyph = TTGlyphPen(None), f"ink{ord(ch):04X}"
        draw(pen, rects, cell)
        order.append(glyph)
        glyf.glyphs[glyph] = pen.glyph()
        hmtx.metrics[glyph] = ((max(b[3] for b in rects) + 1) * cell, cell)
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap[ord(ch)] = glyph
    font.setGlyphOrder(order)
    glyf.glyphOrder = order

    font["head"].unitsPerEm = size * cell
    up, down = line
    font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap = up * cell, -down * cell, 0
    os2 = font["OS/2"]
    os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap, os2.usWinAscent, os2.usWinDescent = up * cell, -down * cell, 0, up * cell, down * cell
    for record in font["name"].names:
        if record.nameID in (1, 4, 6, 16):
            record.string = name
    for tag in ("GSUB", "GPOS", "GDEF", "DSIG", "gasp", "fpgm", "prep", "cvt "):
        if tag in font:
            del font[tag]
    font.save(OUT / f"{name}.ttf")
    print(f"{name}: capitals of {cap}, lines of {up + down}, numbers {round(wide / cell)} wide")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    from_smooth("GrenzeGotisch.ttf", "InkTitle", 24, 500)
    from_smooth("GrenzeGotisch.ttf", "InkHead", 18, 600, gap=1)
    from_pixels("Jersey10.ttf", "InkText10", 18, (15, 5))
    from_pixels("Jersey15.ttf", "InkText15", 27, (22, 8))
    from_pixels("Jersey15.ttf", "InkLead15", 24, (21, 7))
    from_pixels("Jersey20.ttf", "InkLead20", 36, (31, 11))
    for licence in SOURCE.glob("*-OFL.txt"):
        shutil.copy(licence, OUT / licence.name)


if __name__ == "__main__":
    main()
