"""Cromaleta Sans = Selawik fitted to the Windows 11 interface: line height, widths and visible weight.

Usage: python build_text.py <folder with Selawik-*.ttf and widths.json> <output folder> [dark units] [light units]

Skia blends light text on a dark surface heavier than Windows does, and dark text lighter. Two grades undo that:
"Cromaleta Sans" for light themes and "Cromaleta Sans Dark" for dark ones. A grade moves the edge of each stroke by a
few units and never changes a width. The SIL OFL requires another name for a modified font.
"""
import json
import math
import sys
from pathlib import Path
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

STYLES = {"Regular": "Regular", "SemiBold": "Semibold", "Bold": "Bold"}


def grade(contour, amount):
    """Moves every point outwards along its bisector. TrueType contours keep the ink on their right side."""
    points, count, moved = contour, len(contour), []
    for i, (x, y) in enumerate(points):
        def unit(step):
            for k in range(1, count):
                nx, ny = points[(i + step * k) % count]
                length = math.hypot(nx - x, ny - y)
                if length > 0:
                    return (nx - x) / length, (ny - y) / length
            return 0.0, 0.0
        bx, by = unit(-1)
        ax, ay = unit(1)
        inx, iny = -bx, -by
        n1, n2 = (-iny, inx), (-ay, ax)
        sx, sy = n1[0] + n2[0], n1[1] + n2[1]
        scale = 1 + n1[0] * n2[0] + n1[1] * n2[1]
        # A very sharp corner would shoot away. Keep it near the stroke.
        factor = amount / max(scale, 0.5)
        moved.append((round(x + sx * factor), round(y + sy * factor)))
    return moved


def build(source, target, style, label, family, amount, widths):
    font = TTFont(source / f"Selawik-{style}.ttf")
    glyphs, metrics = font["glyf"], font["hmtx"]
    names = {glyph: widths.get(str(code)) for code, glyph in font.getBestCmap().items()}
    flat = {}
    for name in font.getGlyphOrder():
        recorder, pen = DecomposingRecordingPen(font.getGlyphSet()), TTGlyphPen(None)
        font.getGlyphSet()[name].draw(recorder)
        recorder.replay(pen)
        flat[name] = pen.glyph()
    for name, glyph in flat.items():
        advance = metrics[name][0]
        wanted = names.get(name) or advance
        if glyph.numberOfContours > 0:
            coordinates, start = list(glyph.coordinates), 0
            for end in glyph.endPtsOfContours:
                coordinates[start:end + 1] = grade(coordinates[start:end + 1], amount)
                start = end + 1
            shift = round((wanted - advance) / 2)
            for i, (x, y) in enumerate(coordinates):
                glyph.coordinates[i] = (x + shift, y)
        glyphs[name] = glyph
        glyph.recalcBounds(glyphs)
        metrics[name] = (wanted, getattr(glyph, "xMin", 0) or 0)
    # The hints describe the old outlines.
    for tag in ("fpgm", "prep", "cvt ", "hdmx", "VDMX", "LTSH", "gasp", "DSIG", "kern"):
        if tag in font:
            del font[tag]
    font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap = 2210, -514, 0
    os2 = font["OS/2"]
    os2.usWinAscent, os2.usWinDescent = 2210, 514
    os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap = 2210, -514, 0
    for record in list(font["name"].names):
        if record.nameID in (16, 17):
            font["name"].names.remove(record)
        elif record.nameID == 1:
            record.string = family
        elif record.nameID == 2:
            record.string = label
        elif record.nameID == 6:
            record.string = f"{family.replace(' ', '')}-{style}"
        elif record.nameID not in (0, 13, 14) and "Selawik" in record.toUnicode():
            record.string = record.toUnicode().replace("Selawik", family)
    font.save(target / f"{family.replace(' ', '')}-{style}.ttf")


if __name__ == "__main__":
    source, target = Path(sys.argv[1]), Path(sys.argv[2])
    dark, light = (float(sys.argv[3]), float(sys.argv[4])) if len(sys.argv) > 4 else (-19, 3)
    table = json.loads((source / "widths.json").read_text())
    for style, label in STYLES.items():
        build(source, target, style, label, "Cromaleta Sans", light, table[style])
        build(source, target, style, label, "Cromaleta Sans Dark", dark, table[style])
