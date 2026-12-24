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


def planks(seed):
    """Worn floor boards along x, 20 cm wide."""
    rng = np.random.default_rng(seed)
    rows = 60
    h = N / rows
    img = Image.new("RGB", (N, N), (58, 44, 32))
    d = ImageDraw.Draw(img)
    for r in range(rows):
        x = rng.uniform(0, N)
        end = x + N
        while x < end - 40:
            w = min(end - x, rng.uniform(1.6, 3.4) * PX)
            if end - x - w < 0.8 * PX:
                w = end - x
            tone = np.array([(134, 104, 72), (122, 94, 66), (146, 116, 82), (116, 92, 70)][rng.integers(0, 4)], float) * rng.uniform(0.94, 1.05)
            y = r * h
            poly(d, [(x + 2, y + 2), (x + w - 2, y + 2), (x + w - 2, y + h - 2), (x + 2, y + h - 2)], tone)
            poly(d, [(x + 2, y + 2), (x + w - 2, y + 2), (x + w - 2, y + 5), (x + 2, y + 5)], tone * 1.1)
            for _ in range(int(w / 60)):
                gx, gy, length = x + rng.uniform(4, max(5, w - 90)), y + rng.uniform(7, h - 6), rng.uniform(40, 170)
                length = min(length, x + w - gx - 4)
                if length > 10:
                    poly(d, [(gx, gy), (gx + length * 0.5, gy - 1.6), (gx + length, gy), (gx + length * 0.5, gy + 1.6)], tone * rng.uniform(0.76, 0.88))
            for nx in (x + 9, x + w - 9):
                for ny in (y + h * 0.28, y + h * 0.72):
                    poly(d, blob(rng, nx, ny, 2.4, 2.4, 0, 5), (62, 54, 48))
            x += w
    worn = noise(rng, 1.6)
    return image(np.asarray(img, float) * (0.88 + 0.22 * worn)[..., None])


def tiles(seed):
    """Dirty kitchen tiles, 40 cm, two tones."""
    rng = np.random.default_rng(seed)
    n = 30
    w = N / n
    img = Image.new("RGB", (N, N), (92, 90, 86))
    d = ImageDraw.Draw(img)
    for r in range(n):
        for c in range(n):
            tone = np.array((168, 164, 152) if (r + c) % 2 else (122, 134, 134), float) * rng.uniform(0.95, 1.04)
            x, y = c * w, r * w
            if rng.random() < 0.015:
                tone = np.array((104, 100, 94), float)
            poly(d, [(x + 3, y + 3), (x + w - 3, y + 3), (x + w - 3, y + w - 3), (x + 3, y + w - 3)], tone)
            poly(d, [(x + 3, y + 3), (x + w - 3, y + 3), (x + w - 8, y + 8), (x + 8, y + 8)], tone * 1.06)
            if rng.random() < 0.06:
                crack(d, rng, x + 6, y + rng.uniform(6, w - 6), rng.uniform(-0.5, 0.5), w * 0.8, 2.0, tone * 0.6)
    dirt_ = noise(rng, 0.9)
    return image(np.asarray(img, float) * (0.84 + 0.24 * dirt_)[..., None] * np.array((1.0, 0.985, 0.95)))


def concrete(seed):
    """Workshop floor: poured fields, stains, hairline cracks."""
    rng = np.random.default_rng(seed)
    base = ramp(noise(rng, 2.2) * 0.6 + noise(rng, 0.4) * 0.4, [(104, 104, 104), (118, 117, 114), (130, 128, 123)])
    stain = np.clip((noise(rng, 1.1, 2) - 0.78) * 3.2, 0, 1)
    img = image(base * (1 - 0.3 * stain)[..., None])
    d = ImageDraw.Draw(img)
    for i in range(4):
        a = i * N / 4
        for k in (0, 1):
            pts = [(a - 3, 0), (a + 3, 0), (a + 3, N - 1), (a - 3, N - 1)]
            poly(d, [(y, x) for x, y in pts] if k else pts, (84, 83, 82))
    for _ in range(5000):
        x, y = rng.uniform(0, N, 2)
        poly(d, blob(rng, x, y, rng.uniform(1.6, 3.4), rng.uniform(1.6, 3), 0, 5), base[int(y) % N, int(x) % N] * (rng.uniform(1.06, 1.16) if rng.random() < 0.5 else rng.uniform(0.82, 0.92)))
    for _ in range(12):
        x, y = rng.uniform(0, N, 2)
        crack(d, rng, x, y, rng.uniform(0, math.tau), PX * rng.uniform(0.6, 1.8), 2.6, (78, 77, 77))
    return img


def water(seed):
    rng = np.random.default_rng(seed)
    a, b = noise(rng, 2.6), noise(rng, 0.9, 2)
    base = ramp(a, [(44, 82, 92), (54, 98, 106), (66, 112, 116)])
    line = np.exp(-((b - 0.5) / 0.022) ** 2) * (a > 0.45)
    return image(base + line[..., None] * np.array((34, 42, 40)))


def root(d, rng, x, y, turn, length, width, color):
    """A root half in the ground: it winds, gets thinner, branches off and has a light upper edge."""
    steps = max(4, int(length / 34))
    pts = [(x, y)]
    for i in range(steps):
        turn += rng.uniform(-0.38, 0.38)
        pts.append((pts[-1][0] + math.cos(turn) * length / steps, pts[-1][1] + math.sin(turn) * length / steps))
        if 1 < i < steps - 2 and rng.random() < 0.3 and width > 5:
            root(d, rng, *pts[-1], turn + rng.choice((-1, 1)) * rng.uniform(0.5, 1.0), length * 0.42, width * 0.55, color)
    for shift, tone, wide in ((4, 0.58, 1.15), (0, 1.0, 1.0), (-0.3, 1.24, 0.36)):
        for i in range(steps):
            (ax, ay), (bx, by) = pts[i], pts[i + 1]
            wa, wb = width * wide * (1 - i / steps * 0.8), width * wide * (1 - (i + 1) / steps * 0.8)
            k = max(1e-3, math.hypot(bx - ax, by - ay))
            nx, ny = -(by - ay) / k, (bx - ax) / k
            o = shift if shift > 0 else shift * width
            poly(d, [(ax + nx * wa, ay + ny * wa + o), (bx + nx * wb, by + ny * wb + o), (bx - nx * wb, by - ny * wb + o), (ax - nx * wa, ay - ny * wa + o)], np.array(color) * tone)


def leaf_litter(d, rng, count, tones, near=None):
    for _ in range(count):
        x, y = rng.uniform(0, N, 2)
        if near is not None and near[int(y) % N, int(x) % N] < rng.uniform(0.2, 0.8):
            continue
        tone = np.array(tones[rng.integers(0, len(tones))], float) * rng.uniform(0.86, 1.14)
        a, r = rng.uniform(0, math.tau), rng.uniform(6, 12)
        tip = (math.cos(a) * r, math.sin(a) * r)
        side = (-math.sin(a) * r * 0.45, math.cos(a) * r * 0.45)
        poly(d, [(x - tip[0] + 2, y - tip[1] + 3), (x + side[0] + 2, y + side[1] + 3), (x + tip[0] + 2, y + tip[1] + 3), (x - side[0] + 2, y - side[1] + 3)], tone * 0.5)
        poly(d, [(x - tip[0], y - tip[1]), (x + side[0], y + side[1]), (x + tip[0], y + tip[1]), (x - side[0], y - side[1])], tone)
        poly(d, [(x - tip[0], y - tip[1]), (x + side[0], y + side[1]), (x + tip[0], y + tip[1])], tone * 1.12)


def forest_floor(seed):
    """Under the trees: needles and old leaves on dark earth, moss, twigs and roots."""
    rng = np.random.default_rng(seed)
    big, mid, moss = noise(rng, 2.6), noise(rng, 0.55, 3), noise(rng, 1.5, 3)
    base = ramp(big * 0.5 + mid * 0.5, [(66, 54, 36), (84, 68, 44), (102, 83, 53)])
    green = np.clip((moss - 0.62) * 4.5, 0, 1)[..., None]
    base = base * (1 - green) + ramp(mid, [(62, 74, 34), (80, 94, 42), (100, 112, 52)]) * green
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(26):
        x, y = rng.uniform(0, N, 2)
        root(d, rng, x, y, rng.uniform(0, math.tau), PX * rng.uniform(1.2, 3.0), rng.uniform(6, 13), (92, 72, 52))
    for _ in range(14000):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        a, r = rng.uniform(0, math.tau), rng.uniform(8, 17)
        w = 1.5
        poly(d, [(x - math.sin(a) * w, y + math.cos(a) * w), (x + math.cos(a) * r, y + math.sin(a) * r), (x + math.sin(a) * w, y - math.cos(a) * w)], here * (rng.uniform(1.16, 1.42) if rng.random() < 0.55 else rng.uniform(0.6, 0.8)))
    leaf_litter(d, rng, 3000, [(136, 92, 48), (118, 74, 40), (150, 116, 60), (98, 72, 46)], 1 - moss)
    for _ in range(150):
        x, y = rng.uniform(0, N, 2)
        crack(d, rng, x, y, rng.uniform(0, math.tau), PX * rng.uniform(0.2, 0.55), 3.4, (58, 44, 32))
    for _ in range(80):
        x, y = rng.uniform(0, N, 2)
        pebble(d, rng, x, y, rng.uniform(5, 11), np.array((122, 116, 104), float))
    return img


def undergrowth(seed):
    """Between meadow and wood: long dark grass, the first leaves, bare spots."""
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 2.2), noise(rng, 0.6)
    base = ramp(big * 0.6 + mid * 0.4, [(72, 82, 42), (88, 101, 50), (107, 118, 60)])
    bare = np.clip((noise(rng, 0.9, 3) - 0.7) * 4, 0, 1)[..., None]
    base = base * (1 - bare) + ramp(mid, [(84, 68, 44), (104, 85, 56)]) * bare
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(6200):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        shade = rng.uniform(0.72, 0.9) if rng.random() < 0.5 else rng.uniform(1.08, 1.28)
        for _ in range(rng.integers(3, 6)):
            a = -math.pi / 2 + rng.uniform(-1.1, 1.1)
            length, w = PX * rng.uniform(0.1, 0.24), PX * rng.uniform(0.012, 0.022)
            bx = x + rng.uniform(-6, 6)
            poly(d, [(bx - w, y), (bx + w, y), (bx + math.cos(a) * length, y + math.sin(a) * length)], here * shade)
    leaf_litter(d, rng, 1500, [(136, 100, 52), (120, 80, 44), (152, 126, 66)])
    return img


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
    "planks": lambda: planks(12),
    "tiles": lambda: tiles(13),
    "concrete": lambda: concrete(14),
    "forest_floor": lambda: forest_floor(15),
    "undergrowth": lambda: undergrowth(16),
    "macro": lambda: macro(11),
}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:] or TEXTURES:
        TEXTURES[name]().resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))
        print(name)
