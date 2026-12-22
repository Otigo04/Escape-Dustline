"""Paints the ground of the three quarters of the camp, with soft ragged edges, into one transparent atlas.

python tools/textures/camp_quarters.py  ->  Assets/_Project/Resources/Camp/CampQuarters.png (2048)

Sizes, places in the atlas and the dressing pieces (for soot, sawdust, wet earth) are read from
Assets/_Project/Scripts/Hub/CampQuarters.cs; paint again after changing them there. Market: worn cobbles around the
fire. Workyard: old concrete slabs with oil and soot. Departure: gravel with wheel ruts.
"""
import math
import os
import re

import numpy as np
from PIL import Image, ImageDraw

import ground

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.join(HERE, "..", "..", "Assets", "_Project")
OUT = os.path.join(PROJECT, "Resources", "Camp", "CampQuarters.png")
SIZE, PX, TILE = 2048, 56, 12.0
F = r"(-?[\d.]+)f?"


def read():
    """The quarters as the game knows them: key -> ground rect, place in the atlas, pieces."""
    code = open(os.path.join(PROJECT, "Scripts", "Hub", "CampQuarters.cs")).read()
    rects = {m[0]: [float(v) for v in m[1:]] for m in re.findall(r"Rect (\w+) = new Rect\(%s, %s, %s, %s\)" % (F, F, F, F), code)}
    quarters = {}
    for part in code.split("new Quarter\n")[1:]:
        key = re.search(r'Key = "(\w+)"', part)[1]
        rect = rects[re.search(r"Ground = (\w+)", part)[1]]
        left, bottom = map(float, re.search(r"Atlas\(%s, %s," % (F, F), part).groups())
        pieces = [(m[0], float(m[1]), float(m[2])) for m in re.findall(r'P\("(\w+)", %s, %s' % (F, F), part)]
        quarters[key] = dict(rect=rect, at=(int(left), int(bottom)), pieces=pieces)
    return quarters


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Patch:
    def __init__(self, quarter, seed):
        self.x0, self.z0, self.w, self.h = quarter["rect"]
        self.nx, self.nz = int(self.w * PX), int(self.h * PX)
        col, row = np.meshgrid(np.arange(self.nx), np.arange(self.nz))
        self.X, self.Z = self.x0 + (col + 0.5) / PX, self.z0 + self.h - (row + 0.5) / PX
        self.seed, self.pieces = seed, quarter["pieces"]
        self.mid, self.fine = self.cloud(1, 1.5), self.cloud(2, 0.3, 2)
        # the same shape as CampQuarters.GroundDepth
        border, corner = 1.1, 3.2
        qx = np.abs(self.X - self.x0 - self.w / 2) - (self.w / 2 - border - corner)
        qz = np.abs(self.Z - self.z0 - self.h / 2) - (self.h / 2 - border - corner)
        self.depth = corner - np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)) - np.minimum(np.maximum(qx, qz), 0)

    def cloud(self, k, scale, octaves=3):
        rng = np.random.default_rng(self.seed * 17 + k)
        n = 1344
        r = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.fftfreq(n)[None, :]) * n
        out = np.zeros((n, n))
        for o in range(octaves):
            layer = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * np.exp(-(r / (n / PX / scale * 2 ** o)) ** 2)))
            out += layer / layer.std() * 0.5 ** o
        return np.clip(out / out.std() * 0.5, -1.2, 1.2)[:self.nz, :self.nx]

    def tile(self, name):
        n = int(TILE * PX)
        a = np.asarray(Image.open(os.path.join(ground.OUT, name + ".png")).convert("RGB").resize((n, n), Image.LANCZOS), float)
        return a[(n - 1 - ((self.Z + 50) * PX).astype(int) % n), ((self.X + 50) * PX).astype(int) % n]

    def spot(self, x, z, r):
        return 1 - np.hypot(self.X - x, self.Z - z) / r

    def near(self, model):
        return [(x, z) for name, x, z in self.pieces if name == model]

    def mix(self, a, b, t):
        return a * (1 - t[..., None]) + np.asarray(b, float) * t[..., None]

    def darken(self, out, x, z, r, much):
        return out * (1 - much * step(0, 0.6, self.spot(x, z, r) + self.mid * 0.25 + self.fine * 0.15))[..., None]

    def chips(self, out, x, z, r, color, much=0.6):
        return self.mix(out, np.array(color, float) * (1 + self.fine[..., None] * 0.08), step(0, 0.5, self.spot(x, z, r)) * (self.cloud(int(x * 7 + 90), 0.12, 1) > 0.25) * much)


def market(p):
    earth = p.tile("dirt") * np.array((1.0, 0.93, 0.86))
    stones = p.tile("cobbles") * np.array((1.13, 1.0, 0.84))
    # paved around the fire and along the street of stalls, broken up where nobody walks
    fx, fz = p.near("Fire")[0]
    street = 1.9 - np.abs(p.Z - 3.2) + 0.7 * np.sin(p.X * 0.5 + 1) - np.maximum(np.abs(p.X) - 8.5, 0) * 0.5
    paved = np.maximum(4.3 - np.hypot(p.X - fx, p.Z - fz), street) + p.mid * 1.2 + p.fine * 0.5
    out = p.mix(earth * 0.9, earth, step(0.0, 0.1, p.mid))
    out = p.mix(out, out * 0.78, step(-0.22, -0.02, paved))
    out = p.mix(out, stones, step(0.0, 0.07, paved))
    out = p.darken(out, fx, fz, 1.5, 0.5)
    for x, z in p.near("Washtub") + p.near("Laundry"):
        out = p.darken(out, x, z, 1.3, 0.22)
    for x, z in p.near("GoodsTable") + p.near("Sacks"):
        out = p.chips(out, x, z - 0.6, 1.3, (206, 178, 104), 0.5)
    return out


def workyard(p):
    earth = p.tile("dirt") * np.array((0.78, 0.76, 0.76))
    slabs = p.tile("concrete") * np.array((0.96, 0.93, 0.9))
    paved = p.depth - 0.9 + p.mid * 0.8 + p.fine * 0.35
    out = p.mix(earth, earth * 0.8, step(-0.25, -0.02, paved))
    out = p.mix(out, slabs, step(0.0, 0.07, paved))
    for model, r, much in (("Brazier", 1.5, 0.5), ("Engine", 1.2, 0.42), ("Tires", 0.9, 0.25), ("Trough", 1.4, 0.26), ("Pump", 1.2, 0.26)):
        for x, z in p.near(model):
            out = p.darken(out, x, z, r, much)
    for i, (x, z, r) in enumerate(((0.6, 1.8, 0.7), (-1.6, -2.4, 0.9), (0.4, -3.6, 0.6))):  # old oil
        out *= (1 - 0.3 * step(0.0, 0.12, p.spot(x, z, r) + p.mid * 0.35))[..., None]
    for x, z in p.near("SawHorse") + p.near("ChopBlock") + p.near("WoodPile"):
        out = p.chips(out, x, z - 0.2, 1.5, (212, 172, 108), 0.75)
    return out


def departure(p):
    earth = p.tile("trampled") * np.array((0.92, 0.9, 0.78))
    gravel = p.tile("gravel") * np.array((0.98, 1.0, 0.86))
    paved = p.depth - 0.7 + p.mid * 0.9 + p.fine * 0.45
    out = p.mix(earth, earth * 0.82, step(-0.25, -0.02, paved))
    out = p.mix(out, gravel, step(0.0, 0.09, paved))
    # ruts of the carts that leave through the gate
    for side in (-0.55, 0.55):
        way = 2.9 + side + 0.35 * np.sin(p.Z * 0.6)
        out *= (1 - 0.2 * step(0.0, 0.06, 0.15 - np.abs(p.X - way) + p.fine * 0.05) * (p.mid > -0.6))[..., None]
    for x, z in p.near("Target") + p.near("Bale"):
        out = p.chips(out, x, z - 0.4, 1.4, (202, 178, 100), 0.7)
    x, z = p.near("MapTable")[0]
    return p.darken(out, x, z, 1.6, 0.16)


def finish(p, out):
    """Edges, stones and tufts along them. Returns RGBA."""
    edge = p.depth + p.mid * 0.75 + p.fine * 0.35
    out = out * (1 - 0.14 * (1 - step(0.1, 0.7, edge)))[..., None]
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    alpha = Image.fromarray((255 * step(-0.12, 0.2, edge)).astype(np.uint8))
    d, da, rng = ImageDraw.Draw(img), ImageDraw.Draw(alpha), np.random.default_rng(p.seed)
    for _ in range(int(p.w * p.h * 9)):
        cx, cy = rng.uniform(6, p.nx - 6), rng.uniform(6, p.nz - 6)
        e = edge[int(cy), int(cx)]
        if not -0.45 < e < 0.55 or min(cx, cy, p.nx - cx, p.nz - cy) < 14:
            continue
        if rng.random() < 0.45:
            r = rng.uniform(2, 5)
            shape = ground.blob(rng, cx, cy, r, r * 0.8, rng.uniform(0, 6))
            for draw, fill in ((d, tuple(int(v) for v in np.array((168, 156, 136)) * rng.uniform(0.75, 1.1))), (da, 255)):
                draw.polygon(shape, fill=fill)
        else:
            color = tuple(int(v) for v in np.array([(104, 120, 62), (122, 134, 72), (150, 142, 84)][rng.integers(0, 3)]) * rng.uniform(0.85, 1.15))
            for _ in range(4):
                a, n, bx = -math.pi / 2 + rng.uniform(-1, 1), PX * rng.uniform(0.08, 0.18), cx + rng.uniform(-4, 4)
                blade = [(bx - 1.5, cy), (bx + 1.5, cy), (bx + math.cos(a) * n, cy + math.sin(a) * n)]
                d.polygon(blade, fill=color)
                da.polygon(blade, fill=255)
    a = np.asarray(alpha).copy()
    a[:2], a[-2:], a[:, :2], a[:, -2:] = 0, 0, 0, 0
    return np.dstack([np.asarray(img), a])


if __name__ == "__main__":
    atlas = np.zeros((SIZE, SIZE, 4), np.uint8)
    atlas[..., :3] = (140, 118, 92)
    for i, (key, quarter) in enumerate(read().items()):
        patch = Patch(quarter, i + 3)
        picture = finish(patch, {"market": market, "workyard": workyard, "departure": departure}[key](patch))
        left, bottom = quarter["at"]
        atlas[SIZE - bottom - patch.nz:SIZE - bottom, left:left + patch.nx] = picture
    Image.fromarray(atlas).save(OUT)
    print("quarters painted")
