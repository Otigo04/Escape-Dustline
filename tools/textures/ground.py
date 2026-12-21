"""Tileable painted ground textures for the raid maps (1024 px, 12 m each).

python tools/textures/ground.py [name ...]  ->  Assets/_Project/Art/Textures/Ground/<name>.png
Painted at double size and scaled down. Everything wraps, so the tiles have no seams.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "Textures", "Ground")
N = 2048
METERS = 12.0
PX = N / METERS


def noise(rng, scale, octaves=3):
    """Smooth wrapping noise 0..1, features about scale meters wide."""
    f = np.fft.fftfreq(N) * N
    r = np.sqrt(f[:, None] ** 2 + f[None, :] ** 2)
    out = np.zeros((N, N))
    for o in range(octaves):
        cut = METERS / scale * 2 ** o
        spec = np.fft.fft2(rng.standard_normal((N, N))) * np.exp(-(r / cut) ** 2)
        layer = np.real(np.fft.ifft2(spec))
        out += layer / layer.std() * 0.5 ** o
    ranks = (out - out.mean()) / out.std()
    return 1 / (1 + np.exp(-1.7 * ranks))


def ramp(t, colors):
    c = np.array(colors, float)
    x = np.clip(t, 0, 1) * (len(c) - 1)
    i = np.minimum(x.astype(int), len(c) - 2)
    f = (x - i)[..., None]
    return c[i] * (1 - f) + c[i + 1] * f


def image(a):
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def wrapped(points):
    """The polygon and its copies over the borders."""
    xs = [p[0] for p in points]
    ys = [p[1] for p in points]
    for dx in (-N, 0, N):
        if max(xs) + dx < 0 or min(xs) + dx > N:
            continue
        for dy in (-N, 0, N):
            if max(ys) + dy < 0 or min(ys) + dy > N:
                continue
            yield [(x + dx, y + dy) for x, y in points]


def poly(d, points, color):
    for p in wrapped(points):
        d.polygon(p, fill=tuple(int(max(0, min(255, c))) for c in color))


def blob(rng, x, y, rx, ry, turn, corners=7, rough=0.18):
    pts = []
    for i in range(corners):
        a = i / corners * math.tau
        r = 1 + rng.uniform(-rough, rough)
        px, py = math.cos(a) * rx * r, math.sin(a) * ry * r
        pts.append((x + px * math.cos(turn) - py * math.sin(turn), y + px * math.sin(turn) + py * math.cos(turn)))
    return pts


def pebble(d, rng, x, y, r, color):
    turn = rng.uniform(0, math.tau)
    shape = blob(rng, 0, 0, r, r * rng.uniform(0.65, 0.95), turn)
    poly(d, [(px + x + r * 0.25, py + y + r * 0.3) for px, py in shape], [c * 0.62 for c in color])
    poly(d, [(px + x, py + y) for px, py in shape], color)
    poly(d, [(px * 0.55 + x - r * 0.18, py * 0.5 + y - r * 0.22) for px, py in shape], [c * 1.13 for c in color])


def crack(d, rng, x, y, turn, length, width, color):
    step = length / 7
    pts = [(x, y)]
    for _ in range(7):
        turn += rng.uniform(-0.65, 0.65)
        pts.append((pts[-1][0] + math.cos(turn) * step, pts[-1][1] + math.sin(turn) * step))
    for i in range(7):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]
        w = width * (1 - i / 9)
        nx, ny = -(by - ay) / step * w, (bx - ax) / step * w
        poly(d, [(ax + nx, ay + ny), (bx + nx, by + ny), (bx - nx, by - ny), (ax - nx, ay - ny)], color)


def grass(seed, tones, dry, flowers):
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 3.2), noise(rng, 0.8)
    base = ramp(big * 0.65 + mid * 0.35, tones)
    img = image(base)
    d = ImageDraw.Draw(img)
    # tufts: a fan of blades, dark at the foot, light tips
    for _ in range(5200):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        thick = mid[int(y) % N, int(x) % N]
        shade = rng.uniform(0.8, 0.94) if rng.random() < 0.5 else rng.uniform(1.05, 1.2)
        if rng.random() < dry:
            here = np.array([158, 148, 86])
            shade = rng.uniform(0.85, 1.05)
        for _ in range(rng.integers(2, 5)):
            a = -math.pi / 2 + rng.uniform(-0.9, 0.9)
            length = PX * rng.uniform(0.07, 0.17) * (0.7 + 0.6 * thick)
            w = PX * rng.uniform(0.012, 0.022)
            bx = x + rng.uniform(-5, 5)
            poly(d, [(bx - w, y), (bx + w, y), (bx + math.cos(a) * length, y + math.sin(a) * length)], here * shade)
    for _ in range(flowers):
        x, y = rng.uniform(0, N, 2)
        color = [(226, 222, 200), (222, 196, 92), (190, 170, 205)][rng.integers(0, 3)]
        for _ in range(rng.integers(2, 6)):
            fx, fy = x + rng.normal(0, 22), y + rng.normal(0, 22)
            poly(d, blob(rng, fx, fy, 5.5, 5.5, 0, 5), color)
    return img


def asphalt(seed):
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 3.5), noise(rng, 0.5, 2)
    base = ramp(big * 0.7 + mid * 0.3, [(66, 67, 74), (76, 77, 84), (88, 88, 93)])
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(15000):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        poly(d, blob(rng, x, y, rng.uniform(2, 4.6), rng.uniform(2, 4), 0, 5), here * (rng.uniform(1.1, 1.32) if rng.random() < 0.55 else rng.uniform(0.74, 0.9)))
    for _ in range(9):
        x, y = rng.uniform(0, N, 2)
        turn = rng.uniform(0, math.tau)
        crack(d, rng, x, y, turn, PX * rng.uniform(0.8, 2.0), 3.6, (48, 48, 54))
        crack(d, rng, x, y, turn + rng.uniform(1.6, 2.6), PX * rng.uniform(0.4, 1.0), 3.0, (50, 50, 56))
    # weeds in a few holes
    for _ in range(26):
        x, y = rng.uniform(0, N, 2)
        pebble(d, rng, x, y, rng.uniform(5, 9), (104, 104, 108))
    return img


def slabs(seed, w, h, shift, tones, joint, moss, corner=5):
    """Stone slabs w x h meters in rows, every second row moved by shift of a slab."""
    rng = np.random.default_rng(seed)
    cols, rows = round(METERS / w), round(METERS / h)
    pw, ph = N / cols, N / rows
    mottled = noise(rng, 0.35, 2)
    img = Image.new("RGB", (N, N), joint)
    d = ImageDraw.Draw(img)
    for r in range(rows):
        for c in range(cols):
            x, y = (c + (shift if r % 2 else 0)) * pw, r * ph
            g = max(3.0, min(pw, ph) * 0.045)
            tone = np.array(tones[rng.integers(0, len(tones))], float) * rng.uniform(0.94, 1.06)
            j = lambda: rng.uniform(-g * 0.35, g * 0.35)
            k = corner
            pts = [(x + g + k + j(), y + g + j()), (x + pw - g - k + j(), y + g + j()), (x + pw - g + j(), y + g + k), (x + pw - g + j(), y + ph - g - k),
                   (x + pw - g - k, y + ph - g + j()), (x + g + k, y + ph - g + j()), (x + g + j(), y + ph - g - k), (x + g + j(), y + g + k)]
            poly(d, [(px + 2, py + 3) for px, py in pts], np.array(joint) * 0.75)
            poly(d, pts, tone * 1.09)
            cx, cy = x + pw / 2, y + ph / 2
            poly(d, [(cx + (px - cx) * 0.95 + 1.5, cy + (py - cy) * 0.94 + 2) for px, py in pts], tone)
            if rng.random() < 0.1:
                crack(d, rng, x + pw * rng.uniform(0.1, 0.4), y + g, rng.uniform(0.7, 1.6), ph * 0.9, 2.4, tone * 0.62)
    a = np.asarray(img, float) * (0.93 + 0.14 * mottled)[..., None]
    img = image(a)
    d = ImageDraw.Draw(img)
    for _ in range(moss):
        r, c = rng.integers(0, rows), rng.integers(0, cols)
        x, y = (c + (shift if r % 2 else 0)) * pw + rng.uniform(0, pw), r * ph
        for _ in range(4):
            poly(d, blob(rng, x + rng.normal(0, 12), y + rng.normal(0, 4), rng.uniform(5, 11), rng.uniform(4, 7), 0, 6), np.array((98, 116, 66)) * rng.uniform(0.85, 1.15))
    return img


def dirt(seed, tones, pebbles, tufts):
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 2.4), noise(rng, 0.45, 3)
    base = ramp(big * 0.55 + mid * 0.45, tones)
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(2600):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        poly(d, blob(rng, x, y, rng.uniform(5, 17), rng.uniform(3, 8), rng.uniform(0, math.pi), 6), here * (rng.uniform(1.04, 1.11) if rng.random() < 0.5 else rng.uniform(0.87, 0.95)))
    for _ in range(pebbles):
        x, y = rng.uniform(0, N, 2)
        pebble(d, rng, x, y, rng.uniform(4, 11), np.array([(150, 140, 124), (128, 118, 104), (168, 152, 126)][rng.integers(0, 3)], float))
    for _ in range(tufts):
        x, y = rng.uniform(0, N, 2)
        for _ in range(4):
            a = -math.pi / 2 + rng.uniform(-0.9, 0.9)
            length = PX * rng.uniform(0.07, 0.15)
            poly(d, [(x - 3, y), (x + 3, y), (x + math.cos(a) * length, y + math.sin(a) * length)], np.array((112, 124, 66)) * rng.uniform(0.85, 1.15))
    return img


def gravel(seed):
    rng = np.random.default_rng(seed)
    img = image(ramp(noise(rng, 1.5), [(98, 90, 80), (112, 104, 93)]))
    d = ImageDraw.Draw(img)
    for _ in range(15000):
        x, y = rng.uniform(0, N, 2)
        pebble(d, rng, x, y, rng.uniform(6, 13), np.array([(140, 132, 120), (122, 114, 104), (158, 148, 132), (116, 112, 108)][rng.integers(0, 4)], float))
    return img


def field(seed):
    """Furrows along z, stubble on the ridges."""
    rng = np.random.default_rng(seed)
    rows = 20
    y, x = np.mgrid[0:N, 0:N]
    wobble = noise(rng, 1.2) * 10
    wave = 0.5 + 0.5 * np.sin((x + wobble) / N * rows * math.tau)
    base = ramp(wave * 0.75 + noise(rng, 0.5) * 0.25, [(104, 80, 50), (134, 106, 66), (160, 134, 82)])
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(9000):
        row = (rng.integers(0, rows) + 0.25) * N / rows + rng.normal(0, 9)
        yy = rng.uniform(0, N)
        a = -math.pi / 2 + rng.uniform(-0.7, 0.7)
        length = PX * rng.uniform(0.08, 0.2)
        color = np.array([(190, 164, 96), (172, 142, 78), (142, 138, 70)][rng.integers(0, 3)]) * rng.uniform(0.9, 1.1)
        poly(d, [(row - 3.2, yy), (row + 3.2, yy), (row + math.cos(a) * length, yy + math.sin(a) * length)], color)
    return img


def water(seed):
    rng = np.random.default_rng(seed)
    a, b = noise(rng, 2.6), noise(rng, 0.9, 2)
    base = ramp(a, [(44, 82, 92), (54, 98, 106), (66, 112, 116)])
    line = np.exp(-((b - 0.5) / 0.022) ** 2) * (a > 0.45)
    return image(base + line[..., None] * np.array((34, 42, 40)))


def macro(seed):
    """Light and dark clouds around middle grey, laid over the others as a detail map (x2) so no tile repeats visibly."""
    rng = np.random.default_rng(seed)
    v = noise(rng, 1.7, 3)
    return image(ramp(v, [(108, 112, 112), (128, 128, 126), (146, 143, 134)]))


TEXTURES = {
    "meadow": lambda: grass(1, [(92, 108, 56), (112, 126, 66), (134, 142, 78)], 0.13, 16),
    "lawn": lambda: grass(2, [(96, 118, 58), (116, 138, 70), (136, 154, 82)], 0.05, 34),
    "asphalt": lambda: asphalt(3),
    "sidewalk": lambda: slabs(4, 1.0, 1.0, 0.0, [(150, 146, 138), (142, 138, 132), (158, 153, 143)], (98, 96, 90), 90),
    "cobbles": lambda: slabs(5, 0.48, 0.3, 0.5, [(152, 143, 128), (138, 130, 118), (164, 152, 134), (130, 126, 120)], (92, 86, 74), 220, 14),
    "dirt": lambda: dirt(6, [(118, 92, 62), (140, 112, 77), (158, 130, 92)], 420, 90),
    "trampled": lambda: dirt(7, [(118, 110, 66), (134, 116, 74), (146, 126, 86)], 160, 900),
    "gravel": lambda: gravel(8),
    "field": lambda: field(9),
    "water": lambda: water(10),
    "macro": lambda: macro(11),
}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:] or TEXTURES:
        TEXTURES[name]().resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))
        print(name)
