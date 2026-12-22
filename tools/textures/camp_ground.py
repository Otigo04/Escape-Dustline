"""Paints the ground of the camp plot (32 x 32 m, one picture, no tiling) out of the painted tiles of ground.py.

python tools/textures/camp_ground.py  ->  Assets/_Project/Resources/Textures/BaseGround_Flat.png (2048) and
                                          BaseGround_Grid.png (1024, with the cell lines of the build mode)

Trampled grass, meadow along the edges, bare earth only at the gate and in front of the tent: the grounds of the
quarters (camp_quarters.py) and the paths lie on top and can move, so nothing here belongs to a certain place of them. The tiles are laid out in world
meters like the ground around the plot (Hub_Environment), so grass and road run over the edge without a seam.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import ground

HERE = os.path.dirname(os.path.abspath(__file__))
RESOURCES = os.path.join(HERE, "..", "..", "Assets", "_Project", "Resources", "Textures")
SIZE, METERS = 2048, 32.0
PX = SIZE / METERS
TILE = 12.0

# world x/z of every pixel, row 0 is the far edge (z = 32)
COL, ROW = np.meshgrid(np.arange(SIZE), np.arange(SIZE))
X, Z = (COL + 0.5) / PX, METERS - (ROW + 0.5) / PX


def tile(name):
    n = int(TILE * PX)
    a = np.asarray(Image.open(os.path.join(ground.OUT, name + ".png")).convert("RGB").resize((n, n), Image.LANCZOS), float)
    return a[(n - 1 - (Z * PX).astype(int) % n), (X * PX).astype(int) % n]


def cloud(seed, scale, octaves=3):
    """Noise around 0, about -1..1, features scale meters wide (does not need to wrap here)."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(SIZE) * SIZE
    r = np.hypot(f[:, None], f[None, :])
    out = np.zeros((SIZE, SIZE))
    for o in range(octaves):
        cut = METERS / scale * 2 ** o
        layer = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((SIZE, SIZE))) * np.exp(-(r / cut) ** 2)))
        out += layer / layer.std() * 0.5 ** o
    return np.clip(out / out.std() * 0.5, -1.2, 1.2)


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a * (1 - t[..., None]) + b * t[..., None]


def spot(x, z, rx, rz=None, turn=0.0):
    """1 in the middle of a spot, 0 at its rim, negative outside."""
    rz = rz or rx
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    dx, dz = X - x, Z - z
    return 1 - np.hypot((dx * c - dz * s) / rx, (dx * s + dz * c) / rz)


def line(points, half):
    """Meters inside a strip along the points, negative outside."""
    best = np.full((SIZE, SIZE), 1e9)
    for (ax, az), (bx, bz) in zip(points, points[1:]):
        t = np.clip(((X - ax) * (bx - ax) + (Z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        best = np.minimum(best, np.hypot(X - ax - t * (bx - ax), Z - az - t * (bz - az)))
    return half - best


def px(x, z):
    return x * PX, (METERS - z) * PX


def poly(d, pts, color):
    d.polygon(pts, fill=tuple(int(max(0, min(255, c))) for c in color))


def blades(d, rng, x, z, color, count, length):
    x, y = px(x, z)
    for _ in range(count):
        a = -math.pi / 2 + rng.uniform(-1.0, 1.0)
        n = PX * rng.uniform(0.6, 1.2) * length
        bx = x + rng.uniform(-4, 4)
        poly(d, [(bx - 1.6, y), (bx + 1.6, y), (bx + math.cos(a) * n, y + math.sin(a) * n)], np.array(color) * rng.uniform(0.82, 1.2))


def paint():
    rng = np.random.default_rng(5)
    big, mid, fine = cloud(1, 5.0), cloud(2, 1.4), cloud(3, 0.28, 2)
    ragged = mid * 0.35 + fine * 0.22

    # how far the feet of the camp reach: meters inside the trodden ground
    edge = np.minimum(np.minimum(X, Z), np.minimum(METERS - X, METERS - Z))
    feet = np.minimum(edge - 2.6 + big * 1.7, -0.32 + big * 0.42)
    # meadow keeps its corners and a few islands
    for x, z, r in ((1.5, 1.0, 5.0), (31.5, 0.5, 4.5), (0.5, 31.0, 5.0), (31.5, 31.5, 3.5), (0.6, 8.6, 3.2), (16.5, 0.2, 3.2), (4.0, 18.5, 3.0), (11.0, 19.5, 1.7), (24.0, 12.2, 1.2)):
        feet = np.minimum(feet, -spot(x, z, r) * r * 0.6 + big * 0.5)
    # the way out through the gate, the ground in front of the tent
    road = line([(16, 32.5), (16, 26.5)], 1.9)
    feet = np.maximum(feet, road)
    feet = np.maximum(feet, spot(19, 15.8, 3.6, 1.5) * 1.6)
    feet += ragged

    meadow, trampled, dirt = tile("meadow"), tile("trampled"), tile("dirt")
    out = mix(meadow, trampled * 0.97, step(-0.75, -0.6, feet + fine * 0.15))
    out = mix(out, dirt * np.array((0.87, 0.86, 0.86)), step(0.0, 0.12, feet))

    inner = step(0.2, 0.8, feet)
    # tone of the earth: dry light plates, darker packed ground, wet hollows, all with a cut edge like the painted tiles
    out *= 1 + (0.05 * step(0.12, 0.2, big * 0.6 + mid * 0.5) - 0.07 * step(0.18, 0.26, -big * 0.7 - mid * 0.45))[..., None] * inner[..., None]
    out *= (1 - 0.05 * step(0.45, 0.52, cloud(9, 0.7)) * inner)[..., None]
    # gravel somebody spread at the gate
    out = mix(out, tile("gravel") * np.array((1.0, 0.95, 0.88)), step(0.0, 0.06, spot(16.1, 28.9, 2.0, 2.5) + ragged * 0.55) * 0.7 * (fine > -0.55))
    # contact shade where tent and signpost stand
    shade = np.zeros((SIZE, SIZE))
    shade[(X > 17.0) & (X < 21.0) & (Z > 17.0) & (Z < 21.0)] = 1
    shade = np.asarray(Image.fromarray((shade * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(22)), float) / 255
    out *= (1 - 0.3 * shade)[..., None]

    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)

    def at(x, z):
        return feet[min(SIZE - 1, max(0, int((METERS - z) * PX))), min(SIZE - 1, max(0, int(x * PX)))]

    # grass creeps over the border of the trodden ground, single tufts further in
    for _ in range(26000):
        x, z = rng.uniform(0, METERS, 2)
        f = at(x, z)
        if -0.85 < f < 0.18:
            blades(d, rng, x, z, [(104, 120, 62), (122, 134, 72), (92, 108, 54), (150, 142, 84)][rng.integers(0, 4)], rng.integers(3, 6), 0.15)
        elif f > 0.6 and rng.random() < 0.012:
            for _ in range(rng.integers(2, 6)):
                blades(d, rng, x + rng.normal(0, 0.12), z + rng.normal(0, 0.1), [(112, 122, 66), (146, 136, 80)][rng.integers(0, 2)], 4, 0.14)
    # stones, more of them along the border where they get kicked to
    for _ in range(5200):
        x, z = rng.uniform(0, METERS, 2)
        f = at(x, z)
        if f < -0.2 or rng.random() > (0.55 if f < 0.9 else 0.16):
            continue
        cx, cy = px(x, z)
        r = rng.uniform(2.0, 5.2) * (1.35 if rng.random() < 0.08 else 1)
        color = np.array([(158, 148, 130), (134, 124, 110), (176, 160, 134)][rng.integers(0, 3)], float)
        shape = ground.blob(rng, 0, 0, r, r * rng.uniform(0.65, 0.95), rng.uniform(0, 6))
        poly(d, [(a + cx + r * 0.3, b + cy + r * 0.35) for a, b in shape], (84, 68, 50))
        poly(d, [(a + cx, b + cy) for a, b in shape], color)
        poly(d, [(a * 0.55 + cx - r * 0.18, b * 0.5 + cy - r * 0.22) for a, b in shape], color * 1.12)
    return img


if __name__ == "__main__":
    flat = paint()
    flat.save(os.path.join(RESOURCES, "BaseGround_Flat.png"))
    grid = np.asarray(flat.resize((1024, 1024), Image.LANCZOS), float).copy()
    cell = 32
    lines = np.zeros((1024, 1024), bool)
    for k in range(0, 1024, cell):
        lines[k:k + 1, :] = lines[:, k:k + 1] = True
        lines[k - 1 if k else 0, :] = lines[:, k - 1 if k else 0] = True
    grid[lines] *= 0.72
    Image.fromarray(np.clip(grid, 0, 255).astype(np.uint8)).save(os.path.join(RESOURCES, "BaseGround_Grid.png"))
    print("camp ground painted")
