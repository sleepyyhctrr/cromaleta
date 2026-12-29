#!/usr/bin/env python3
"""Build a macOS .icns from the PNG frames in Brand.ico (stdlib only)."""
import struct
import sys

# ICNS chunks that can carry PNG data (type -> pixel size).
CHUNKS = [
    ('icp4', 16),
    ('icp5', 32),
    ('icp6', 64),
    ('ic07', 128),
    ('ic08', 256),
    ('ic11', 32),
    ('ic12', 64),
    ('ic13', 256),
]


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
        width, _height, _c, _r, _p, _b, size, offset = struct.unpack_from('<BBBBHHII', data, entry)
        width = width or 256
        blob = data[offset:offset + size]
        if len(blob) != size or blob[:8] != b'\x89PNG\r\n\x1a\n':
            raise SystemExit(f'{path}: frame {width} is not a PNG')
        frames[width] = blob
    return frames


def main():
    if len(sys.argv) != 3:
        raise SystemExit(f'usage: {sys.argv[0]} <Brand.ico> <out.icns>')
    ico, output = sys.argv[1], sys.argv[2]
    frames = read_ico(ico)
    chunks = []
    for kind, size in CHUNKS:
        if size not in frames:
            raise SystemExit(f'{ico}: missing {size}x{size} PNG frame for {kind}')
        blob = frames[size]
        chunks.append((kind.encode('ascii'), struct.pack('>4sI', kind.encode('ascii'), len(blob) + 8) + blob))
    toc_body = b''.join(struct.pack('>4sI', kind, len(body) + 8) for kind, body in chunks)
    toc = struct.pack('>4sI', b'TOC ', 8 + len(toc_body)) + toc_body
    payload = toc + b''.join(body for _kind, body in chunks)
    with open(output, 'wb') as fh:
        fh.write(struct.pack('>4sI', b'icns', 8 + len(payload)) + payload)


if __name__ == '__main__':
    main()
