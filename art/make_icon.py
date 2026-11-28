"""Draws Endless/icon.png: an infinity-shaped road on a 32x32 grid, scaled 4x to 128x128 (like the official mod icons).
Run: python make_icon.py <out.png>   (needs Pillow)"""
import math, sys
from PIL import Image

N = 32
OUT = Image.new("RGBA", (N, N), (0, 0, 0, 0))
px = OUT.load()

# Lemniscate of Gerono-ish figure eight, lying down: x = a*sin(t), y = b*sin(t)*cos(t)
def curve(t):
    return 15.5 + 12.5 * math.sin(t), 15.5 + 15.0 * math.sin(t) * math.cos(t)

samples = [curve(2 * math.pi * i / 2000) for i in range(2000)]

def nearest(x, y):
    best, bi = 1e9, 0
    for i, (cx, cy) in enumerate(samples):
        d = (cx - x) ** 2 + (cy - y) ** 2
        if d < best:
            best, bi = d, i
    return math.sqrt(best), bi

ASPHALT = (52, 52, 58, 255)
EDGE = (24, 24, 28, 255)
KERB = (150, 150, 158, 255)
LINE = (240, 196, 64, 255)

for y in range(N):
    for x in range(N):
        d, i = nearest(x + 0.5, y + 0.5)
        if d < 0.55 and (i // 70) % 2 == 0:
            px[x, y] = LINE            # dashed centre line
        elif d < 2.1:
            px[x, y] = ASPHALT
        elif d < 2.9:
            px[x, y] = KERB

# A small red car on the right loop, heading up.
car = [
    "..##..",
    ".####.",
    "#.##.#",
    ".####.",
    ".#..#.",
    ".####.",
    "#.##.#",
    ".####.",
]
RED, DARK, GLASS = (204, 40, 40, 255), (90, 14, 14, 255), (150, 200, 230, 255)
cx, cy = 28, 14
for j, row in enumerate(car):
    for k, ch in enumerate(row):
        X, Y = cx - 3 + k, cy - 4 + j
        if ch == "#":
            px[X, Y] = DARK if k in (0, 5) else RED
        elif j in (2, 6) and ch == ".":
            pass
for X in (cx - 1, cx):
    px[X, cy - 2] = GLASS   # windscreen

OUT.resize((N * 4, N * 4), Image.NEAREST).save(sys.argv[1])
