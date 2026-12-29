#!/usr/bin/env python3
"""Extract the PNG frames of Brand.ico as <size>.png files (stdlib only)."""
import os
import struct
import sys


def read_ico(path):
    with open(path, 'rb') as fh:
        data = fh.read()
    if len(data) < 6:
        raise SystemExit(f'{path}: not an ICO file')
    reserved, kind, count = struct.unpack_from('<HHH', data, 0)
    if reserved != 0 or kind != 1 or count == 0:
        raise SystemExit(f'{path}: unsupported ICO header')
    frames = {}
    for index in range(count):
        entry = 6 + 16 * index
        if entry + 16 > len(data):
            raise SystemExit(f'{path}: truncated ICO directory')
        width, height, _colors, _reserved, _planes, _bpp, size, offset = \
            struct.unpack_from('<BBBBHHII', data, entry)
        width = width or 256
        height = height or 256
        blob = data[offset:offset + size]
        if len(blob) != size or blob[:8] != b'\x89PNG\r\n\x1a\n':
            raise SystemExit(f'{path}: {width}x{height} frame is not a PNG')
        png_w, png_h = struct.unpack_from('>II', blob, 16)
        if png_w != width or png_h != height:
            raise SystemExit(f'{path}: {width}x{height} frame contains {png_w}x{png_h} PNG')
        if width != height:
            raise SystemExit(f'{path}: non-square frame {width}x{height}')
        frames[width] = blob
    return frames


def main():
    if len(sys.argv) != 3:
        raise SystemExit(f'usage: {sys.argv[0]} <Brand.ico> <out-dir>')
    ico, outdir = sys.argv[1], sys.argv[2]
    frames = read_ico(ico)
    os.makedirs(outdir, exist_ok=True)
    for size in sorted(frames):
        with open(os.path.join(outdir, f'{size}.png'), 'wb') as fh:
            fh.write(frames[size])


if __name__ == '__main__':
    main()
