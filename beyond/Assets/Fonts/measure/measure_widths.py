"""Writes widths.json: the advance widths of the Windows 11 interface font, in 1/2048 em. Run on Windows.
Widths are measurements, not outlines. They make every label end at the same pixel on every system."""
import json
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

selawik = TTFont((Path(__file__).parent.parent / "Selawik-Regular.ttf")).getBestCmap()
result = {}
for style, weight in {"Regular": 400, "SemiBold": 600, "Bold": 700}.items():
    font = TTFont("C:/Windows/Fonts/SegUIVar.ttf")
    for tag in ("GPOS", "GSUB", "GDEF", "MATH", "JSTF"):
        if tag in font:
            del font[tag]
    font = instancer.instantiateVariableFont(font, {"wght": weight, "opsz": 10.5})
    cmap, scale = font.getBestCmap(), 2048 / font["head"].unitsPerEm
    result[style] = {str(c): round(font["hmtx"][cmap[c]][0] * scale) for c in sorted(selawik) if c in cmap}
(Path(__file__).parent.parent / "widths.json").write_text(json.dumps(result, separators=(",", ":")) + "\n", encoding="ascii")
