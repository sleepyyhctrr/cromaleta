#!/usr/bin/env python3
"""Build CromaletaIcons.ttf from Microsoft Fluent System Icons.

Downloads are not part of the repository. Pass the paths of the two Fluent
System Icons TTFs and the Studio.App folder as arguments; the script scans the
C#/XAML sources for private-use code points (U+E000..U+F8FF), copies only the
needed glyphs from Fluent, assigns them to the same code points and scales each
one to the bounding box measured on Segoe Fluent Icons 1.56 (metrics only, no
outlines are copied from Segoe).

Example (with the downloaded files in a separate temporary directory):

    python build_icons.py ^
      --regular   C:\\temp\\FluentSystemIcons-Regular.ttf ^
      --filled    C:\\temp\\FluentSystemIcons-Filled.ttf ^
      --app-root  ..\\..\\..\\src\\Studio.App ^
      --output    CromaletaIcons.ttf

Requires: fonttools (tested with 4.69.1).
"""

from __future__ import annotations

import argparse
import math
import pathlib
import re
import sys

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.reverseContourPen import ReverseContourPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

UNITS_PER_EM = 2048
ASCENT = 2048
DESCENT = 0

# code point -> (Fluent glyph name, source font, short note)
# "filled" is used only where the original Segoe glyph is filled
# (EB52 HeartFill and the half-filled core of E793 Light).
ICONS = {
    0xE70D: ("ic_fluent_chevron_down_20_regular", "regular", "ChevronDown"),
    0xE70E: ("ic_fluent_chevron_up_20_regular", "regular", "ChevronUp"),
    0xE70F: ("ic_fluent_edit_20_regular", "regular", "Edit"),
    0xE710: ("ic_fluent_add_20_regular", "regular", "Add"),
    0xE711: ("ic_fluent_dismiss_20_regular", "regular", "Cancel"),
    0xE712: ("ic_fluent_more_horizontal_20_regular", "regular", "More"),
    0xE713: ("ic_fluent_settings_20_regular", "regular", "Settings"),
    0xE718: ("ic_fluent_pin_20_regular", "regular", "Pin"),
    0xE721: ("ic_fluent_search_20_regular", "regular", "Search"),
    0xE72A: ("ic_fluent_arrow_right_20_regular", "regular", "Forward"),
    0xE72C: ("ic_fluent_arrow_clockwise_20_regular", "regular", "Refresh"),
    0xE72E: ("ic_fluent_lock_closed_20_regular", "regular", "Lock"),
    0xE734: ("ic_fluent_star_20_regular", "regular", "FavoriteStar"),
    0xE738: ("ic_fluent_subtract_20_regular", "regular", "Remove"),
    0xE73E: ("ic_fluent_checkmark_20_regular", "regular", "CheckMark"),
    0xE740: ("ic_fluent_arrow_maximize_20_regular", "regular", "FullScreen"),
    0xE74D: ("ic_fluent_delete_20_regular", "regular", "Delete"),
    0xE74E: ("ic_fluent_save_20_regular", "regular", "Save"),
    0xE762: ("ic_fluent_task_list_ltr_20_regular", "regular", "MultiSelect"),
    0xE76B: ("ic_fluent_chevron_left_20_regular", "regular", "ChevronLeft"),
    0xE76C: ("ic_fluent_chevron_right_20_regular", "regular", "ChevronRight"),
    0xE774: ("ic_fluent_globe_20_regular", "regular", "Globe"),
    0xE777: ("ic_fluent_arrow_counterclockwise_20_regular", "regular", "UpdateRestore"),
    0xE77A: ("ic_fluent_pin_off_20_regular", "regular", "Unpin"),
    0xE785: ("ic_fluent_lock_open_20_regular", "regular", "Unlock"),
    0xE790: ("ic_fluent_color_20_regular", "regular", "Color"),
    0xE793: ("ic_fluent_brightness_high_20_filled", "filled", "Light (half-filled core)"),
    0xE7A6: ("ic_fluent_arrow_redo_20_regular", "regular", "Redo"),
    0xE7A7: ("ic_fluent_arrow_undo_20_regular", "regular", "Undo"),
    0xE7B3: ("ic_fluent_eye_20_regular", "regular", "RedEye"),
    0xE7BA: ("ic_fluent_warning_20_regular", "regular", "Warning"),
    0xE7F4: ("ic_fluent_desktop_20_regular", "regular", "TVMonitor"),
    0xE80A: ("ic_fluent_table_20_regular", "regular", "grid, 3x3 like the original"),
    0xE80F: ("ic_fluent_home_20_regular", "regular", "Home"),
    0xE81C: ("ic_fluent_history_20_regular", "regular", "History"),
    0xE890: ("ic_fluent_eye_20_regular", "regular", "View"),
    0xE894: ("ic_fluent_dismiss_20_regular", "regular", "Clear"),
    0xE898: ("ic_fluent_arrow_upload_20_regular", "regular", "Upload"),
    0xE8A7: ("ic_fluent_open_20_regular", "regular", "OpenInNewWindow"),
    0xE8AB: ("ic_fluent_arrow_swap_20_regular", "regular", "Switch"),
    0xE8B5: ("ic_fluent_arrow_import_20_regular", "regular", "Import"),
    0xE8B7: ("ic_fluent_folder_20_regular", "regular", "Folder"),
    0xE8BB: ("custom_bars", "custom", "ChromeClose (own thin X)"),
    0xE8C8: ("ic_fluent_copy_20_regular", "regular", "Copy"),
    0xE8E5: ("ic_fluent_document_arrow_up_20_regular", "regular", "OpenFile"),
    0xE8F1: ("ic_fluent_library_20_regular", "regular", "Library"),
    0xE8F4: ("ic_fluent_folder_add_20_regular", "regular", "NewFolder"),
    0xE8FD: ("ic_fluent_text_bullet_list_ltr_20_regular", "regular", "BulletedList"),
    0xE91B: ("ic_fluent_image_20_regular", "regular", "Photo"),
    0xE921: ("custom_bars", "custom", "ChromeMinimize (own thin line)"),
    0xE922: ("custom_bars", "custom", "ChromeMaximize (own thin square)"),
    0xE923: ("custom_bars", "custom", "ChromeRestore (own thin overlapping squares)"),
    0xE945: ("ic_fluent_flash_20_regular", "regular", "LightningBolt"),
    0xE9E9: ("ic_fluent_options_20_regular", "regular", "Equalizer"),
    0xEA37: ("ic_fluent_list_20_regular", "regular", "List"),
    0xEA80: ("ic_fluent_lightbulb_20_regular", "regular", "Lightbulb"),
    0xEB51: ("ic_fluent_heart_20_regular", "regular", "Heart"),
    0xEB52: ("ic_fluent_heart_20_filled", "filled", "HeartFill"),
    0xEBE8: ("ic_fluent_bug_20_regular", "regular", "Bug"),
}

# Bounding boxes measured on Segoe Fluent Icons 1.56 (unitsPerEm 2048).
# Only measurements are stored; no Segoe outlines are used.
TARGET_BBOX = {
    0xE70D: (256, 576, 1792, 1408),
    0xE70E: (256, 640, 1792, 1472),
    0xE70F: (24, 24, 2041, 2048),
    0xE710: (128, 256, 1792, 1920),
    0xE711: (256, 384, 1664, 1792),
    0xE712: (224, 864, 1824, 1184),
    0xE713: (56, 0, 1992, 2048),
    0xE718: (0, 0, 2014, 2019),
    0xE721: (128, 128, 1920, 1920),
    0xE72A: (0, 128, 2048, 2048),
    0xE72C: (0, 0, 2048, 2048),
    0xE72E: (256, 0, 1792, 2048),
    0xE734: (2, 49, 2046, 1999),
    0xE738: (128, 1024, 1792, 1152),
    0xE73E: (256, 448, 1792, 1536),
    0xE740: (128, 128, 1920, 1920),
    0xE74D: (64, 0, 1984, 2048),
    0xE74E: (128, 128, 1920, 1920),
    0xE762: (0, 128, 2048, 1920),
    0xE76B: (576, 256, 1408, 1792),
    0xE76C: (640, 256, 1472, 1792),
    0xE774: (0, 0, 2048, 2048),
    0xE777: (0, 0, 2048, 2048),
    0xE77A: (0, 0, 2049, 2048),
    0xE785: (256, 0, 1792, 2043),
    0xE790: (0, -7, 2048, 2047),
    0xE793: (0, 0, 2048, 2048),
    0xE7A6: (128, 0, 1792, 2048),
    0xE7A7: (256, 0, 1920, 2048),
    0xE7B3: (30, 384, 2018, 1664),
    0xE7BA: (15, 126, 1905, 2016),
    0xE7F4: (0, 0, 2048, 2048),
    0xE80A: (128, 128, 1920, 1920),
    0xE80F: (128, 128, 1920, 2046),
    0xE81C: (0, 1, 2047, 2048),
    0xE890: (30, 384, 2018, 1664),
    0xE894: (256, 384, 1664, 1792),
    0xE898: (256, 0, 1664, 2048),
    0xE8A7: (128, 128, 1920, 1920),
    0xE8AB: (256, 0, 1792, 2048),
    0xE8B5: (0, 384, 2048, 1792),
    0xE8B7: (0, 128, 2048, 1920),
    0xE8BB: (0, 0, 2048, 2048),
    0xE8C8: (128, 128, 1920, 1920),
    0xE8E5: (0, 0, 1792, 2048),
    0xE8F1: (0, 0, 2048, 2048),
    0xE8F4: (0, 0, 2048, 1920),
    0xE8FD: (0, 448, 2048, 1728),
    0xE91B: (128, 128, 1920, 1920),
    0xE921: (0, 1024, 2048, 1229),
    0xE922: (0, 0, 2048, 2048),
    0xE923: (0, 0, 2048, 2048),
    0xE945: (247, 1, 1768, 2048),
    0xE9E9: (0, 128, 2048, 1920),
    0xEA37: (0, 256, 2048, 1920),
    0xEA80: (256, 0, 1792, 2048),
    0xEB51: (0, 128, 2048, 1920),
    0xEB52: (0, 128, 2048, 1920),
    0xEBE8: (0, 128, 2048, 2048),
}

CS_ESCAPE = re.compile(r"\\u([0-9A-Fa-f]{4})")
XAML_ENTITY = re.compile(r"&#x([0-9A-Fa-f]{4});", re.IGNORECASE)


def scan_private_use(app_root: pathlib.Path) -> dict[int, set[str]]:
    """Collect PUA code points used by C# escapes and XAML entities."""
    found: dict[int, set[str]] = {}
    for path in sorted(app_root.rglob("*.cs")):
        text = path.read_text(encoding="utf-8", errors="replace")
        for match in CS_ESCAPE.finditer(text):
            code = int(match.group(1), 16)
            if 0xE000 <= code <= 0xF8FF:
                found.setdefault(code, set()).add(path.name)
    for path in sorted(app_root.rglob("*.xaml")):
        text = path.read_text(encoding="utf-8", errors="replace")
        for match in XAML_ENTITY.finditer(text):
            code = int(match.group(1), 16)
            if 0xE000 <= code <= 0xF8FF:
                found.setdefault(code, set()).add(path.name)
    return found


def glyph_ink_bbox(font: TTFont, glyph_name: str) -> tuple[float, float, float, float]:
    """Exact outline bounds (curve extrema), not just control points."""
    glyf = font["glyf"]
    pen = BoundsPen(None)
    glyf[glyph_name].draw(pen, glyf)
    if pen.bounds is None:
        raise ValueError(f"glyph {glyph_name!r} has no outline")
    return pen.bounds


# --- Simple geometric drawings for the four window buttons -----------------
# Fluent's regular icons are noticeably thinner than Segoe's window buttons
# (E922/E923/E8BB were 6-30% lighter when fitted to the same box), so these
# four are drawn here with simple lines and rounded corners: 205-unit strokes,
# matching the original weight and box. No Segoe outlines are copied.

KAPPA = 0.5522847498307936


def _arc(pen, cx, cy, radius, a0, a1):
    """Cubic arc from angle a0 to a1 (radians, signed direction)."""
    if abs(a1 - a0) < 1e-9:
        return
    steps = max(1, int(math.ceil(abs(a1 - a0) / (math.pi / 2))))
    da = (a1 - a0) / steps
    for _ in range(steps):
        t0 = a0
        t1 = a0 + da
        k = 4.0 / 3.0 * math.tan(da / 4.0) * radius
        p0 = (cx + radius * math.cos(t0), cy + radius * math.sin(t0))
        p3 = (cx + radius * math.cos(t1), cy + radius * math.sin(t1))
        c1 = (p0[0] - k * math.sin(t0), p0[1] + k * math.cos(t0))
        c2 = (p3[0] + k * math.sin(t1), p3[1] - k * math.cos(t1))
        pen.curveTo(c1, c2, p3)
        a0 = t1


def _rounded_rect(pen, x0, y0, x1, y1, radius):
    """Clockwise rounded rectangle contour (outer material winding)."""
    pen.moveTo((x0, y0 + radius))
    pen.lineTo((x0, y1 - radius))
    _arc(pen, x0 + radius, y1 - radius, radius, math.pi, math.pi / 2)
    pen.lineTo((x1 - radius, y1))
    _arc(pen, x1 - radius, y1 - radius, radius, math.pi / 2, 0.0)
    pen.lineTo((x1, y0 + radius))
    _arc(pen, x1 - radius, y0 + radius, radius, 0.0, -math.pi / 2)
    pen.lineTo((x0 + radius, y0))
    _arc(pen, x0 + radius, y0 + radius, radius, -math.pi / 2, -math.pi)
    pen.closePath()


def _capsule(pen, p0, p1, radius):
    """Clockwise capsule (line with round caps) between p0 and p1."""
    dx = p1[0] - p0[0]
    dy = p1[1] - p0[1]
    ang = math.atan2(dy, dx)
    ux, uy = math.cos(ang), math.sin(ang)
    nx, ny = -uy, ux  # left normal; clockwise boundary travels on the left side
    pen.moveTo((p0[0] + radius * nx, p0[1] + radius * ny))
    pen.lineTo((p1[0] + radius * nx, p1[1] + radius * ny))
    _arc(pen, p1[0], p1[1], radius, ang + math.pi / 2, ang - math.pi / 2)
    pen.lineTo((p0[0] - radius * nx, p0[1] - radius * ny))
    _arc(pen, p0[0], p0[1], radius, ang - math.pi / 2, ang - 3 * math.pi / 2)
    pen.closePath()


def _custom_glyph(code: int):
    tt_pen = TTGlyphPen(None)
    pen = Cu2QuPen(tt_pen, 0.5)
    if code == 0xE921:  # ChromeMinimize: bar 205 units thick, y=1024..1229
        _rounded_rect(pen, 0, 1024, 2048, 1229, 102.5)
    elif code == 0xE922:  # ChromeMaximize: rounded square ring, 205-unit border
        _rounded_rect(pen, 0, 0, 2048, 2048, 302)
        hole = ReverseContourPen(pen)
        _rounded_rect(hole, 205, 205, 1843, 1843, 102)
    elif code == 0xE923:  # ChromeRestore: front square + back rounded bracket
        _rounded_rect(pen, 0, 0, 1638, 1638, 302)
        hole = ReverseContourPen(pen)
        _rounded_rect(hole, 205, 205, 1434, 1434, 102)
        # Back bracket: centre-line radius 512.5 around (1433, 1433), stroke 205,
        # open toward bottom-left with round caps.
        cx = cy = 1433.0
        rc = 512.5
        cap = 102.5
        start_x = 529.5  # 427 + cap
        end_y = 529.5    # 427 + cap
        pen.moveTo((start_x, 2048))
        pen.lineTo((cx, 2048))
        _arc(pen, cx, cy, rc + cap, math.pi / 2, 0.0)
        pen.lineTo((2048, end_y))
        _arc(pen, 2048 - cap, end_y, cap, 0.0, -math.pi)
        pen.lineTo((cx + rc - cap, cy))
        _arc(pen, cx, cy, rc - cap, 0.0, math.pi / 2)
        pen.lineTo((start_x, 1843))
        _arc(pen, start_x, cy, cap, -math.pi / 2, -3 * math.pi / 2)
        pen.closePath()
    elif code == 0xE8BB:  # ChromeClose: two diagonal capsules, 205-unit stroke
        _capsule(pen, (102.5, 102.5), (1945.5, 1945.5), 102.5)
        _capsule(pen, (102.5, 1945.5), (1945.5, 102.5), 102.5)
    else:
        raise KeyError(code)
    return tt_pen.glyph()


def make_glyph(
    font: TTFont,
    glyph_name: str,
    source_bbox: tuple[float, float, float, float],
    target: tuple[int, int, int, int],
):
    """Copy one Fluent glyph and fit its bounds into the measured target box."""
    fx0, fy0, fx1, fy1 = source_bbox
    tx0, ty0, tx1, ty1 = target
    sx = (tx1 - tx0) / (fx1 - fx0)
    sy = (ty1 - ty0) / (fy1 - fy0)
    tx = tx0 - fx0 * sx
    ty = ty0 - fy0 * sy
    glyf = font["glyf"]
    tt_pen = TTGlyphPen(None)
    pen = TransformPen(tt_pen, (sx, 0, 0, sy, tx, ty))
    # Draw raw glyf coordinates: getGlyphSet() offsets glyphs by lsb.
    glyf[glyph_name].draw(pen, glyf)
    return tt_pen.glyph()


def build(args: argparse.Namespace) -> int:
    app_root = pathlib.Path(args.app_root).resolve()
    output = pathlib.Path(args.output).resolve()
    used = scan_private_use(app_root)
    used_codes = set(used)
    mapped_codes = set(ICONS)

    missing = sorted(used_codes - mapped_codes)
    unused = sorted(mapped_codes - used_codes)
    if missing or unused:
        if missing:
            print("ERROR: code points used by the app but not mapped:", ", ".join(f"U+{c:04X}" for c in missing), file=sys.stderr)
        if unused:
            print("ERROR: mapped code points not used by the app:", ", ".join(f"U+{c:04X}" for c in unused), file=sys.stderr)
        return 2
    if set(TARGET_BBOX) != mapped_codes:
        print("ERROR: TARGET_BBOX and ICONS do not list the same code points", file=sys.stderr)
        return 2

    regular = TTFont(args.regular)
    filled = TTFont(args.filled)
    sources = {"regular": regular, "filled": filled}
    available = {key: set(font.getGlyphOrder()) for key, font in sources.items()}

    glyph_order = [".notdef"] + [f"uni{code:04X}" for code in sorted(used_codes)]
    glyphs = {".notdef": TTGlyphPen(None).glyph()}
    cmap: dict[int, str] = {}
    metrics: dict[str, tuple[int, int]] = {".notdef": (UNITS_PER_EM, 0)}

    for code in sorted(used_codes):
        glyph_name, source_key, _note = ICONS[code]
        target = TARGET_BBOX[code]
        out_name = f"uni{code:04X}"
        if source_key == "custom":
            glyph = _custom_glyph(code)
        else:
            if glyph_name not in available[source_key]:
                print(f"ERROR: glyph {glyph_name!r} not found in {source_key} font", file=sys.stderr)
                return 3
            source_box = glyph_ink_bbox(sources[source_key], glyph_name)
            glyph = make_glyph(sources[source_key], glyph_name, source_box, target)
        glyphs[out_name] = glyph
        cmap[code] = out_name
        metrics[out_name] = (UNITS_PER_EM, target[0])

    font_builder = FontBuilder(UNITS_PER_EM, isTTF=True)
    font_builder.setupGlyphOrder(glyph_order)
    font_builder.setupCharacterMap(cmap)
    font_builder.setupGlyf(glyphs)
    font_builder.setupHorizontalMetrics(metrics)
    font_builder.setupHorizontalHeader(ascent=ASCENT, descent=DESCENT, lineGap=0)
    font_builder.setupNameTable(
        {
            "copyright": "Icon outlines derived from Microsoft Fluent System Icons (MIT License).",
            "familyName": "Cromaleta Icons",
            "styleName": "Regular",
            "uniqueFontIdentifier": "Cromaleta Icons 1.0",
            "fullName": "Cromaleta Icons",
            "version": "Version 1.0",
            "psName": "CromaletaIcons-Regular",
            "manufacturer": "Cromaleta",
            "designer": "Microsoft Fluent System Icons; adapted for Cromaleta",
            "description": "Private-use icon font for Cromaleta on Linux and macOS.",
            "licenseDescription": "MIT License (Fluent System Icons); see THIRD_PARTY.md.",
            "vendorURL": "https://github.com/microsoft/fluentui-system-icons",
        }
    )
    # Fixed timestamp (2026-01-01 00:00 UTC, Mac epoch) keeps builds deterministic.
    timestamp = 3850070400
    font_builder.setupHead(
        unitsPerEm=UNITS_PER_EM,
        fontRevision=1.0,
        flags=3,
        created=timestamp,
        modified=timestamp,
        lowestRecPPEM=6,
        fontDirectionHint=2,
    )
    font_builder.setupOS2(
        version=4,
        xAvgCharWidth=UNITS_PER_EM,
        usWeightClass=400,
        usWidthClass=5,
        fsType=0,
        achVendID="CRML",
        fsSelection=64,
        sTypoAscender=ASCENT,
        sTypoDescender=DESCENT,
        sTypoLineGap=0,
        usWinAscent=ASCENT,
        usWinDescent=DESCENT,
        sxHeight=1024,
        sCapHeight=2048,
        ulCodePageRange1=1,
        ulCodePageRange2=0,
        usFirstCharIndex=min(used_codes),
        usLastCharIndex=max(used_codes),
        usDefaultChar=0,
        usBreakChar=32,
        usMaxContext=0,
    )
    font_builder.setupPost(
        keepGlyphNames=False,
        italicAngle=0.0,
        underlinePosition=-75,
        underlineThickness=50,
        isFixedPitch=0,
    )

    output.parent.mkdir(parents=True, exist_ok=True)
    font_builder.save(str(output))

    # Verify the compiled font before reporting success.
    result = TTFont(str(output))
    result_cmap = result.getBestCmap()
    if set(result_cmap) != used_codes:
        print("ERROR: output cmap does not match the used code points", file=sys.stderr)
        return 4
    if result["head"].unitsPerEm != UNITS_PER_EM:
        print("ERROR: unexpected unitsPerEm", file=sys.stderr)
        return 4
    if (result["hhea"].ascent, result["hhea"].descent, result["hhea"].lineGap) != (ASCENT, DESCENT, 0):
        print("ERROR: unexpected hhea metrics", file=sys.stderr)
        return 4
    if result["maxp"].numGlyphs != 1 + len(used_codes):
        print("ERROR: unexpected glyph count", file=sys.stderr)
        return 4
    max_delta = 0.0
    for code in sorted(used_codes):
        name = result_cmap[code]
        if result["hmtx"][name][0] != UNITS_PER_EM:
            print(f"ERROR: advance width of U+{code:04X} is not 1 em", file=sys.stderr)
            return 4
        got = glyph_ink_bbox(result, name)
        target = TARGET_BBOX[code]
        delta = max(abs(a - b) for a, b in zip(got, target))
        max_delta = max(max_delta, delta)
        if delta > 2:
            print(f"ERROR: U+{code:04X} bbox {tuple(round(v, 1) for v in got)} differs from target {target}", file=sys.stderr)
            return 4

    print(f"Built {output}")
    print(f"Code points: {len(used_codes)}; glyphs: {1 + len(used_codes)} (.notdef + {len(used_codes)})")
    print(f"unitsPerEm={result['head'].unitsPerEm}, ascent={result['hhea'].ascent}, descent={result['hhea'].descent}, advance=1em")
    print(f"Max target bbox rounding delta: {max_delta:g} units")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--regular", required=True, help="path to FluentSystemIcons-Regular.ttf")
    parser.add_argument("--filled", required=True, help="path to FluentSystemIcons-Filled.ttf")
    parser.add_argument("--app-root", required=True, help="path to src/Studio.App (scanned for PUA code points)")
    parser.add_argument("--output", required=True, help="path of the CromaletaIcons.ttf to write")
    return build(parser.parse_args())


if __name__ == "__main__":
    raise SystemExit(main())
