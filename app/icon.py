import math
import struct
import zlib
from pathlib import Path


def inside_polygon(x, y, vertices):
    inside = False
    for (ax, ay), (bx, by) in zip(vertices, vertices[1:] + vertices[:1]):
        if (ay > y) != (by > y) and x < ax + (bx - ax) * (y - ay) / (by - ay):
            inside = not inside
    return inside


def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))


def render(size):
    green = (189, 249, 129)
    ink = (13, 18, 25)
    lightning = [(23, 7), (12, 23), (20, 23), (18, 35), (31, 17), (23, 17)]
    rows = bytearray()
    for row in range(size):
        rows.append(0)
        for col in range(size):
            mask = []
            for sub_y in (0.2, 0.5, 0.8):
                for sub_x in (0.2, 0.5, 0.8):
                    x = (col + sub_x) * 42 / size
                    y = (row + sub_y) * 42 / size
                    dx = x - min(max(x, 10), 32)
                    dy = y - min(max(y, 10), 32)
                    if math.hypot(dx, dy) < 9:
                        mask.append(ink if inside_polygon(x, y, lightning) else green)
            if mask:
                rgb = [round(sum(color[c] for color in mask) / len(mask)) for c in range(3)]
                rows.extend(rgb + [round(len(mask) * 255 / 9)])
            else:
                rows.extend((0, 0, 0, 0))
    header = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b"")


sizes = (16, 32, 48, 64, 128, 256)
images = [render(size) for size in sizes]
index = bytearray(struct.pack("<HHH", 0, 1, len(sizes)))
offset = 6 + 16 * len(sizes)
for size, image in zip(sizes, images):
    index.extend(struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(image), offset))
    offset += len(image)
Path(__file__).with_name("RejoinFPS.ico").write_bytes(index + b"".join(images))
