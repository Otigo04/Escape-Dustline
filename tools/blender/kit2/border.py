"""kit2 Familie Kartenrand: was hinter der spielbaren Fläche wächst und steht (MapBorder, MapBorderBuilder).

Waldrand in Schichten: Unterholz, junge Bäume, hohe Bäume in mehreren Arten, dazu Felsen, Totholz, Wurzeln, Zäune,
Trockenmauern und Straßensperren. Kein Teil hat einen Collider, dahin kommt niemand. Die Farben sind Rollen (Bo_leaf,
Bo_leaf_l, ...): der Builder färbt sie je Karte um (Herbst, Schnee, Dschungel), deshalb sind helle Oberseiten immer _l.

Bauen: /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/make_border_kit.py
"""
import math
import random

import bmesh
import lp
from mathutils import Vector

from kit2 import bev
from kit2.bev import box, cyl, loft, seg, blob
from kit2.plants import foliage, mesh

P = dict(
    # Eiche/Buche, Hasel, Birke: drei Laubgrüns, je sehr dunkel, dunkel, mittel, hell
    leaf_dd="#24331F", leaf_d="#344A2B", leaf="#4A6637", leaf_l="#678147",
    under_dd="#28361F", under_d="#3F532F", under="#56703D", under_l="#768B4D",
    birch_dd="#354429", birch_d="#4C6033", birch="#687D42", birch_l="#8A9A54",
    pine_dd="#1C2B22", pine_d="#273D2E", pine="#36533B", pine_l="#4C6D49",
    grass_d="#5A6B30", grass="#7B8A3E", grass_l="#A3A655", bloom="#DDD6BE", berry="#9C3F35",
    bark="#5B4635", bark_d="#3C2D22", bark_l="#7B6350", white="#CFC8B8", white_d="#8F897C", white_k="#3B3732",
    rust="#8A5636", cut="#B9925F", moss="#5E6E38", moss_l="#7C8C48",
    rock_d="#5B5850", rock="#7A766B", rock_l="#9B968A", earth_d="#3E3125", earth="#574534",
    wood="#7B6A55", wood_d="#51443A", wood_l="#9A8870",
    conc="#99958A", conc_d="#737068", conc_l="#B3AEA2", red="#A8412F", sign="#D8D0BC", steel="#6B6E6C", steel_d="#494B4B",
    palm_dd="#1F4A2C", palm_d="#2E6A38", palm="#438A42", palm_l="#6FAE50", trunk="#8A7355", trunk_d="#62503A",
    box_a="#7E4632", box_a_d="#5A3226", box_a_l="#9A5F45", box_b="#3F5F6B", box_b_d="#2C444E", box_b_l="#5C7E88", box_c="#8A7A3E", box_c_d="#64582E", box_c_l="#A6965A",
)


def m(key):
    return bev.mat("Bo_" + key, P[key])


def tones(kind):
    """[dunkel, mittel, hell, sehr dunkel]"""
    return [m(kind + "_d"), m(kind), m(kind + "_l"), m(kind + "_dd")]


def clump(r, kind, at, radii, seed, sub=2, jag=0.1, spikes=0.2, flat=None):
    foliage("Crown", [(at, radii)], tones(kind), r, seed=seed, subdiv=sub, jag=jag, spikes=spikes, squash=flat, light_up=0.42)


def trunk(r, rings, mats, sides=6, seed=1, moss=False):
    rng = random.Random(seed)

    def tone(f):
        if moss and f.normal.x < -0.3 and f.center.y < 1.4:
            return 2
        return 1 if rng.random() < 0.32 else 0
    return loft("Trunk", rings, (0, 0, 0), mats, r, sides=sides, tone=tone)


def roots(r, ln, w=0.15, n=4, seed=0, key="bark_d"):
    rng = random.Random(seed)
    off = rng.uniform(0, 6.28)
    for i in range(n):
        a = off + 6.283 * i / n + rng.uniform(-0.3, 0.3)
        k = ln * rng.uniform(0.75, 1.15)
        seg("Root", (0.1 * math.cos(a), 0.22, 0.1 * math.sin(a)), (k * math.cos(a), -0.02, k * math.sin(a)), w, w * 0.8, m(key), r)


# ---------------------------------------------------------------- hohe Bäume

def Border_Oak(r):
    trunk(r, [(-0.3, 0.42, 0, 0), (0.4, 0.29, 0.02, 0), (1.7, 0.24, 0.1, -0.05), (3.0, 0.2, -0.05, 0.05), (4.6, 0.1, 0, 0.1)],
          [m("bark"), m("bark_d"), m("moss")], moss=True)
    roots(r, 0.75, 0.2, 4, 3)
    for p0, p1, w in (((0.05, 2.3, 0), (1.35, 3.6, -0.4), 0.17), ((0, 2.6, 0), (-1.25, 3.8, 0.55), 0.15), ((0, 2.9, 0), (0.2, 4.0, 1.3), 0.13)):
        seg("Branch", p0, p1, w, w, m("bark"), r)
    clump(r, "leaf", (0, 5.35, 0), (1.75, 1.35, 1.7), 11, sub=2)
    clump(r, "leaf", (1.45, 4.35, -0.55), (1.15, 0.9, 1.1), 12)
    clump(r, "leaf", (-1.4, 4.5, 0.6), (1.2, 0.95, 1.1), 13)
    clump(r, "leaf", (0.35, 4.3, 1.45), (1.1, 0.85, 1.0), 14)
    clump(r, "leaf", (-0.35, 4.75, -1.35), (1.1, 0.95, 0.95), 15)


def Border_Beech(r):
    trunk(r, [(-0.3, 0.34, 0, 0), (0.4, 0.22, 0, 0), (2.4, 0.18, -0.06, 0.05), (5.0, 0.13, 0.05, 0), (6.6, 0.07, 0, 0)],
          [m("bark_l"), m("bark"), m("moss")], moss=True, seed=4)
    roots(r, 0.6, 0.16, 4, 5, "bark")
    for p0, p1, w in (((0, 3.0, 0), (0.95, 4.2, 0.35), 0.11), ((0, 3.4, 0), (-0.9, 4.6, -0.3), 0.1)):
        seg("Branch", p0, p1, w, w, m("bark"), r)
    clump(r, "leaf", (0, 7.4, 0), (1.15, 1.5, 1.1), 21)
    clump(r, "leaf", (0.65, 5.9, 0.35), (1.25, 1.25, 1.15), 22)
    clump(r, "leaf", (-0.7, 5.6, -0.35), (1.2, 1.3, 1.2), 23)
    clump(r, "leaf", (0.1, 4.6, 0.55), (1.0, 0.85, 0.95), 24)


def Border_Birch(r):
    rng = random.Random(8)
    wh = [m("white"), m("white_d"), m("white_k")]
    for k, (dx, dz, h) in enumerate(((0.0, 0.0, 6.0), (0.28, 0.2, 4.4))):
        lean = 0.35 if k else -0.15
        loft("Trunk", [(-0.3, 0.16 - 0.03 * k, dx, dz), (0.5, 0.12 - 0.02 * k, dx, dz), (h * 0.5, 0.09, dx + lean * 0.4, dz + lean * 0.5),
                       (h, 0.035, dx + lean * 1.6, dz + lean)], (0, 0, 0), wh, r, sides=5,
             tone=lambda f: 2 if f.center.y < 0.3 else (1 if rng.random() < 0.3 else 0))
        for i in range(3):
            y = 0.9 + i * 0.75
            box("Mark", (0.15, 0.07, 0.24), (dx + lean * 0.13 * y / 2 - 0.0, y, dz + lean * 0.12 * y / 2), m("white_k"), r, bevel=0, rot_y=rng.uniform(0, 180))
    for at, rad, s in (((-0.25, 5.9, -0.1), (0.7, 1.1, 0.7), 31), ((0.45, 4.9, 0.3), (0.85, 0.85, 0.75), 32), ((-0.55, 4.3, -0.35), (0.75, 0.75, 0.7), 33),
                       ((0.75, 3.8, 0.55), (0.65, 0.65, 0.6), 34)):
        clump(r, "birch", at, rad, s, spikes=0.3)


def tier(name, y, rad, h, n, parent, seed, droop):
    """Eine Stufe hängender Zweige (wie plants._pine_tier, mit Randfarben Bo_pine)."""
    rng = random.Random(seed)
    off = rng.uniform(0, 6.28)
    vs = [(0.0, y + h, 0.0)]
    for i in range(n):
        a = off + 6.283 * i / n
        rr = rad * 0.5 * rng.uniform(0.9, 1.1)
        vs.append((math.cos(a) * rr, y + h * 0.48 + rng.uniform(-0.05, 0.05), math.sin(a) * rr))
    for i in range(n):
        a = off + 6.283 * i / n
        rr = rad * rng.uniform(0.84, 1.14)
        vs.append((math.cos(a) * rr, y - droop * rng.uniform(0.7, 1.3), math.sin(a) * rr))
        a2 = a + math.pi / n
        vs.append((math.cos(a2) * rad * 0.66, y + 0.06, math.sin(a2) * rad * 0.66))
    vs.append((0.0, y + h * 0.18, 0.0))
    ub, fs = len(vs) - 1, []
    for i in range(n):
        j = (i + 1) % n
        mi, mj, ti, ni, tj = 1 + i, 1 + j, 1 + n + 2 * i, 2 + n + 2 * i, 1 + n + 2 * j
        fs += [(0, mi, mj), (mi, ti, ni), (mi, ni, mj), (mj, ni, tj), (ub, ni, ti), (ub, tj, ni)]
    trng = random.Random(seed + 3)

    def tone(i, nn, c):
        k = i % 6
        if k > 3:
            return 3
        return 0 if k == 2 else 2 if k == 1 or trng.random() < 0.35 else 1
    return mesh(name, vs, fs, tones("pine"), parent, tone)


def spruce(r, steps, n, seed, bare):
    top = steps[-1][0] + steps[-1][2]
    w = 0.026 * top + 0.03
    trunk(r, [(-0.3, w * 1.7, 0, 0), (0.3, w, 0, 0), (top * 0.9, 0.03, 0, 0)], [m("bark"), m("bark_d")], sides=5, seed=seed)
    if bare > 0.8:
        roots(r, 0.5, 0.13, 3, seed)
        for i in range(2):
            a = seed + i * 2.2
            seg("Branch", (0, bare * (0.6 + 0.25 * i), 0), (0.6 * math.cos(a), bare * (0.6 + 0.25 * i) + 0.08, 0.6 * math.sin(a)), 0.05, 0.05, m("bark_d"), r)
    for i, (y, rad, h) in enumerate(steps):
        tier("Crown", y, rad, h, n - (i > 2), r, seed * 7 + i * 13, 0.3 * rad)


def Border_Spruce_A(r):
    spruce(r, ((1.5, 1.75, 1.7), (2.7, 1.5, 1.7), (3.9, 1.22, 1.65), (5.05, 0.92, 1.6), (6.15, 0.6, 1.95)), 9, 3, 1.4)


def Border_Spruce_B(r):
    spruce(r, ((2.3, 1.25, 1.5), (3.35, 1.15, 1.5), (4.4, 0.98, 1.45), (5.4, 0.74, 1.4), (6.4, 0.46, 1.6)), 8, 5, 2.2)


def Border_Scots(r):
    trunk(r, [(-0.3, 0.3, 0, 0), (0.4, 0.2, 0, 0), (3.0, 0.17, 0.12, 0.05), (5.4, 0.12, -0.05, 0.12), (7.0, 0.06, 0.1, 0)],
          [m("rust"), m("bark")], seed=6)
    roots(r, 0.55, 0.15, 3, 6)
    for p0, p1, w in (((0.05, 4.4, 0), (1.15, 5.3, 0.3), 0.1), ((0, 4.9, 0.1), (-1.05, 5.9, -0.3), 0.09), ((0, 3.2, 0), (0.6, 3.5, -0.4), 0.06)):
        seg("Branch", p0, p1, w, w, m("rust"), r)
    for at, rad, s in (((0.1, 7.1, 0.05), (1.2, 0.75, 1.15), 41), ((1.15, 5.75, 0.35), (0.95, 0.55, 0.85), 42), ((-1.05, 6.3, -0.35), (0.95, 0.6, 0.9), 43), ((0.1, 6.0, -0.95), (0.75, 0.5, 0.7), 44)):
        clump(r, "pine", at, rad, s, flat=at[1] - rad[1] * 0.35, spikes=0.28)


def Border_Snag(r):
    trunk(r, [(-0.3, 0.3, 0, 0), (0.4, 0.2, 0, 0), (2.2, 0.15, 0.12, 0), (3.9, 0.1, 0.05, 0.1), (4.7, 0.02, 0.2, 0.1)], [m("wood"), m("wood_d"), m("moss")], moss=True, seed=9)
    roots(r, 0.6, 0.15, 4, 9, "wood_d")
    for p0, p1, w in (((0.1, 1.9, 0), (1.0, 2.7, 0.3), 0.09), ((0.08, 2.6, 0), (-0.8, 3.5, -0.3), 0.08), ((0.05, 3.2, 0.05), (0.45, 4.1, -0.5), 0.06), ((1.0, 2.7, 0.3), (1.15, 3.2, 0.1), 0.05)):
        seg("Branch", p0, p1, w, w, m("wood_d"), r)


# ---------------------------------------------------------------- junge Bäume

def Border_Young_Leaf(r):
    trunk(r, [(-0.2, 0.09, 0, 0), (1.2, 0.06, 0.06, 0), (2.4, 0.03, 0, 0.05)], [m("bark"), m("bark_d")], sides=5)
    seg("Branch", (0.05, 1.1, 0), (0.45, 1.6, 0.15), 0.045, 0.045, m("bark_d"), r)
    clump(r, "birch", (0, 2.65, 0), (0.62, 0.8, 0.6), 51, spikes=0.3)
    clump(r, "leaf", (0.38, 1.85, 0.15), (0.5, 0.48, 0.48), 52, spikes=0.3)
    clump(r, "leaf", (-0.35, 1.95, -0.15), (0.46, 0.5, 0.45), 53, spikes=0.3)


def Border_Young_Spruce(r):
    spruce(r, ((0.4, 0.85, 0.95), (1.05, 0.66, 0.9), (1.7, 0.42, 0.95)), 7, 4, 0.2)


def Border_Sapling(r):
    rng = random.Random(6)
    for i in range(4):
        a = 1.4 * i + rng.uniform(-0.3, 0.3)
        x, z = 0.22 * math.cos(a), 0.22 * math.sin(a)
        h = rng.uniform(1.1, 1.75)
        tip = (x * 2.4, h, z * 2.4)
        seg("Stem", (x, -0.1, z), tip, 0.035, 0.035, m("bark"), r)
        clump(r, "birch" if i % 2 else "under", (tip[0], h, tip[2]), (0.3, 0.36, 0.3), 60 + i, sub=1, spikes=0.4)
        clump(r, "under", (x * 1.6, h * 0.62, z * 1.6), (0.24, 0.24, 0.24), 70 + i, sub=1, spikes=0.4)


# ---------------------------------------------------------------- Unterholz

def Border_Hazel(r):
    rng = random.Random(14)
    for i in range(6):
        a = 6.283 * i / 6 + rng.uniform(-0.2, 0.2)
        seg("Stem", (0.1 * math.cos(a), -0.1, 0.1 * math.sin(a)), (0.6 * math.cos(a), 1.0, 0.55 * math.sin(a)), 0.05, 0.05, m("bark_l" if i % 2 else "bark"), r)
    clump(r, "under", (0.05, 1.45, 0), (0.72, 0.6, 0.66), 81, spikes=0.3)
    clump(r, "under", (0.68, 1.05, 0.2), (0.5, 0.48, 0.48), 82, spikes=0.32)
    clump(r, "under", (-0.62, 1.12, 0.22), (0.52, 0.5, 0.48), 83, spikes=0.32)
    clump(r, "under", (-0.1, 0.92, -0.55), (0.55, 0.45, 0.42), 84, spikes=0.32)
    clump(r, "under", (0.2, 0.7, 0.55), (0.45, 0.42, 0.4), 85, spikes=0.32)


def Border_Thorn(r):
    clump(r, "leaf", (0, 0.72, 0), (0.66, 0.62, 0.6), 91, spikes=0.24)
    clump(r, "leaf", (0.5, 0.45, 0.12), (0.45, 0.45, 0.45), 92, spikes=0.24)
    clump(r, "leaf", (-0.46, 0.42, -0.1), (0.45, 0.42, 0.45), 93, spikes=0.24)
    rng = random.Random(3)
    for i in range(7):
        a, y = rng.uniform(0, 6.28), rng.uniform(0.5, 1.05)
        k = 0.62 if y < 0.85 else 0.48
        box("Berry", (0.08, 0.08, 0.08), (math.cos(a) * k, y, math.sin(a) * k * 0.95), m("berry"), r, bevel=0, rot_y=rng.uniform(0, 90))


def leafy_arch(r, a, ln, h, w, mats, seed, steps=4, base=(0, 0, 0)):
    """Ein gebogener Wedel aus zwei Blattreihen, am Boden angewachsen."""
    rng = random.Random(seed)
    ca, sa = math.cos(a), math.sin(a)
    mid = []
    for i in range(steps + 1):
        t = i / steps
        mid.append((base[0] + ca * ln * t, base[1] + h * math.sin(t * 2.2) / math.sin(1.57) * (1 - 0.25 * t), base[2] + sa * ln * t))
    vs, fs = [], []
    for i, p in enumerate(mid):
        k = w * math.sin(math.pi * min(1, 0.18 + 0.82 * i / steps)) * rng.uniform(0.9, 1.1)
        vs += [p, (p[0] - sa * k, p[1] - 0.35 * k, p[2] + ca * k), (p[0] + sa * k, p[1] - 0.35 * k, p[2] - ca * k)]
    for i in range(steps):
        q, n = 3 * i, 3 * i + 3
        fs += [(q, n, n + 1, q + 1), (q, q + 2, n + 2, n)]
    fs += [tuple(reversed(f)) for f in fs]
    nf = len(fs) // 2
    mesh("Leaf", vs, fs[:nf], mats, r, lambda i, n, c: (i // 2) % 2 + (i % 2), recalc=False)


def Border_Fern(r):
    g = [m("under_d"), m("under"), m("under_l")]
    rng = random.Random(2)
    for i in range(8):
        leafy_arch(r, 6.283 * i / 8 + rng.uniform(-0.2, 0.2), rng.uniform(0.6, 0.85), rng.uniform(0.4, 0.62), 0.15, g, i)


def Border_Bramble(r):
    clump(r, "under", (0.05, 0.3, 0), (0.75, 0.42, 0.55), 101, spikes=0.34)
    clump(r, "leaf", (-0.55, 0.22, 0.12), (0.5, 0.34, 0.42), 102, spikes=0.34)
    clump(r, "under", (0.62, 0.2, -0.1), (0.45, 0.3, 0.42), 103, spikes=0.34)
    g = [m("leaf_d"), m("under"), m("under_l")]
    for i, a in enumerate((0.3, 1.9, 3.4, 5.1)):
        leafy_arch(r, a, 1.05, 0.72, 0.09, g, 20 + i, steps=3)


def Border_Grass(r):
    rng = random.Random(5)
    vs, fs = [], []
    for i in range(15):
        a, d = rng.uniform(0, 6.28), rng.uniform(0, 0.3)
        x, z, h, b = d * math.cos(a), d * math.sin(a), rng.uniform(0.45, 0.85), rng.uniform(0, 3.14)
        w, lean = 0.055, rng.uniform(0.1, 0.32)
        k = len(vs)
        vs += [(x - w * math.cos(b), -0.03, z - w * math.sin(b)), (x + w * math.cos(b), -0.03, z + w * math.sin(b)), (x + lean * math.cos(a), h, z + lean * math.sin(a)), (x - w * math.sin(b), -0.03, z + w * math.cos(b))]
        fs += [(k, k + 1, k + 2), (k + 1, k + 3, k + 2), (k + 3, k, k + 2)]
    mesh("Blades", vs, fs, [m("grass_d"), m("grass"), m("grass_l")], r, lambda i, n, c: (i // 3) % 3)


def Border_Flowers(r):
    rng = random.Random(7)
    Border_Grass(r)
    for i in range(5):
        a, d, h = 1.26 * i, rng.uniform(0.1, 0.38), rng.uniform(0.7, 1.05)
        x, z = d * math.cos(a), d * math.sin(a)
        seg("Stem", (x, 0, z), (x * 1.25, h, z * 1.25), 0.02, 0.02, m("grass_d"), r)
        mesh("Bloom", [(x * 1.25, h + 0.05, z * 1.25)] + [(x * 1.25 + 0.13 * math.cos(b * 1.257), h, z * 1.25 + 0.13 * math.sin(b * 1.257)) for b in range(5)],
             [(0, 1 + (b + 1) % 5, 1 + b) for b in range(5)], [m("bloom")], r, lambda i, n, c: 0, recalc=False)


def Border_Reed(r):
    rng = random.Random(15)
    vs, fs = [], []
    for i in range(14):
        x, z, h, b = rng.uniform(-0.5, 0.5), rng.uniform(-0.22, 0.22), rng.uniform(0.8, 1.45), rng.uniform(0, 3.14)
        k, w, a = len(vs), 0.05, rng.uniform(0, 6.28)
        vs += [(x - w * math.cos(b), -0.1, z - w * math.sin(b)), (x + w * math.cos(b), -0.1, z + w * math.sin(b)), (x + 0.16 * math.cos(a), h, z + 0.16 * math.sin(a)), (x - w * math.sin(b), -0.1, z + w * math.cos(b))]
        fs += [(k, k + 1, k + 2), (k + 1, k + 3, k + 2), (k + 3, k, k + 2)]
        if i % 3 == 0:
            cyl("Head", 0.045, 0.24, (x + 0.14 * math.cos(a), h * 0.94, z + 0.14 * math.sin(a)), m("rust"), r, verts=5)
    mesh("Blades", vs, fs, [m("grass_d"), m("grass"), m("grass_l")], r, lambda i, n, c: (i // 3) % 3)


# ---------------------------------------------------------------- Fels, Totholz, Wurzeln

def rock(r, at, radii, seed, moss=True, rot=None, sub=2):
    """Ein Fels aus wenigen großen, abgeschlagenen Flächen: Ikosphäre, an zufälligen Ebenen flach geschnitten."""
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    cuts = []
    for i in range(9):
        a, y = rng.uniform(0, 6.28), rng.uniform(-0.25, 0.95)
        k = math.sqrt(max(0, 1 - y * y))
        cuts.append((Vector((math.cos(a) * k, math.sin(a) * k, y)), rng.uniform(0.62, 0.85)))
    for v in bm.verts:
        for n, d in cuts:
            over = v.co.dot(n) - d
            if over > 0:
                v.co -= n * over
        v.co += Vector((rng.uniform(-.03, .03), rng.uniform(-.03, .03), rng.uniform(-.03, .03)))
        v.co.x *= radii[0]
        v.co.y *= radii[2]
        v.co.z *= radii[1]
    trng = random.Random(seed + 9)

    def tone(f):
        ny = f.normal.y + trng.uniform(-0.1, 0.1)
        if moss and ny > 0.72 and trng.random() < 0.6:
            return 3
        return 0 if ny < 0.05 else 2 if ny > 0.5 else 1
    return bev._obj("Rock", bm, [m("rock_d"), m("rock"), m("rock_l"), m("moss")], at, bev._rot(rot, 0.0), r, tone)


def Border_Rock_A(r):
    rock(r, (0, 0.32, 0), (0.95, 0.72, 0.72), 5)
    rock(r, (0.85, 0.12, 0.25), (0.42, 0.34, 0.38), 6, moss=False, sub=1)
    rock(r, (-0.75, 0.08, 0.4), (0.3, 0.24, 0.28), 7, moss=False, sub=1)


def Border_Rock_B(r):
    rock(r, (0, 0.2, 0), (1.2, 0.46, 0.8), 15, rot=(0, 0, 7))
    rock(r, (-0.4, 0.5, -0.12), (0.7, 0.36, 0.55), 16, rot=(0, 25, -5))


def Border_Outcrop(r):
    """Geschichteter Fels, der aus dem Hang bricht: versetzte Platten mit Moos und Farn in den Fugen."""
    for at, size, yaw, tilt in (((0, 0.35, 0), (2.9, 0.95, 1.5), 3, 4), ((0.25, 1.05, 0.25), (2.4, 0.7, 1.25), -6, 5), ((-0.35, 1.62, 0.42), (1.7, 0.6, 1.0), 9, 3), ((0.95, 0.4, -0.45), (1.0, 1.0, 0.7), 28, -6)):
        rng = random.Random(int(at[1] * 100))
        box("Slab", size, at, [m("rock_d"), m("rock"), m("rock_l"), m("moss")], r, bevel=0.14, rot=(0, yaw, tilt), taper=0.86,
            tone=lambda f, g=rng: (3 if g.random() < 0.3 else 2) if f.normal.y > 0.6 else 0 if f.normal.y < -0.1 or f.center.y < -0.2 and g.random() < 0.5 else 1)
    clump(r, "under", (-1.2, 0.95, -0.3), (0.35, 0.26, 0.3), 121, sub=1, spikes=0.4)
    clump(r, "under", (0.9, 1.45, -0.1), (0.4, 0.24, 0.3), 122, sub=1, spikes=0.4)
    rock(r, (-1.45, 0.1, -0.55), (0.42, 0.34, 0.36), 123, sub=1)
    rock(r, (1.55, 0.08, 0.1), (0.36, 0.3, 0.34), 124, sub=1)


def Border_Log(r):
    cyl("Trunk", 0.3, 3.0, (0, 0.26, 0), [m("bark"), m("bark_d"), m("moss"), m("cut")], r, verts=7, r2=0.22, bevel=0.03, rot=(0, 0, -88),
        tone=lambda f: 3 if abs(f.normal.y) < 0.2 and f.index > 90 else 2 if f.normal.x > 0.6 or f.index % 4 == 0 else 1 if f.index % 3 == 0 else 0)
    seg("Branch", (0.5, 0.4, 0), (0.95, 0.95, 0.45), 0.1, 0.1, m("bark"), r)
    seg("Branch", (-0.5, 0.4, 0), (-0.8, 0.8, -0.4), 0.08, 0.08, m("bark_d"), r)
    clump(r, "under", (-0.9, 0.1, 0.42), (0.38, 0.28, 0.3), 131, sub=1, spikes=0.45)
    clump(r, "under", (1.05, 0.08, -0.38), (0.36, 0.24, 0.3), 132, sub=1, spikes=0.45)
    for x, z in ((-0.2, 0.28), (0.05, 0.31), (-0.08, 0.3)):
        cyl("Fungus", 0.1, 0.04, (x, 0.3 + x * 0.5, z), m("white"), r, verts=5)


def Border_Stump(r):
    trunk(r, [(-0.2, 0.46, 0, 0), (0.15, 0.32, 0, 0), (0.52, 0.27, 0.02, 0)], [m("bark"), m("bark_d"), m("moss")], sides=8, moss=True, seed=2)
    cyl("Cut", 0.25, 0.05, (0.02, 0.53, 0), m("cut"), r, verts=8)
    roots(r, 0.75, 0.17, 5, 2)


def Border_Roots(r):
    """Wurzeln, die über eine Böschung hängen (Hang steigt nach +z), mit Erde dazwischen."""
    rng = random.Random(33)
    for i in range(7):
        x = -1.1 + i * 0.37 + rng.uniform(-0.1, 0.1)
        p = [(x * 0.85 + rng.uniform(-0.2, 0.2), 1.2, 0.75), (x * 0.9, 0.85 + rng.uniform(-0.1, 0.1), 0.12), (x + rng.uniform(-0.1, 0.1), 0.35, -0.2), (x * 1.2 + rng.uniform(-0.2, 0.2), -0.12, -0.5)]
        w = rng.uniform(0.09, 0.16)
        for a, b in zip(p, p[1:]):
            seg("Root", a, b, w, w, m("bark" if i % 2 else "bark_d"), r)
            w *= 0.8
    rock(r, (0.85, 0.05, -0.25), (0.34, 0.28, 0.28), 34, sub=1)


# ---------------------------------------------------------------- Zäune, Mauern, Sperren

def Border_Fence(r):
    """Weidezaun, 2.5 m, Pfosten links; der nächste schließt an."""
    rng = random.Random(4)
    w = [m("wood"), m("wood_d"), m("wood_l")]
    tw = lambda f: 2 if f.normal.y > 0.5 else 1 if f.normal.y < -0.3 else 0
    for x, h in ((-1.25, 1.12), (0.0, 1.05)):
        box("Post", (0.13, h + 0.3, 0.13), (x, h * 0.5 - 0.15, 0), w, r, bevel=0.025, rot=(rng.uniform(-3, 3), rng.uniform(-10, 10), rng.uniform(-3, 3)), tone=tw)
    for y, tilt in ((0.42, 1.0), (0.86, -1.4)):
        box("Rail", (2.62, 0.13, 0.05), (0, y, -0.09), w, r, bevel=0.015, rot=(0, 0, tilt), tone=tw)
    clump(r, "under", (-1.05, 0.05, 0.05), (0.28, 0.26, 0.22), 141, sub=1, spikes=0.5)


def Border_Fence_Broken(r):
    w = [m("wood"), m("wood_d"), m("wood_l")]
    tw = lambda f: 2 if f.normal.y > 0.5 else 1 if f.normal.y < -0.3 else 0
    box("Post", (0.13, 1.35, 0.13), (-1.25, 0.4, 0), w, r, bevel=0.025, rot=(4, 0, -6), tone=tw)
    box("Post", (0.13, 1.2, 0.13), (0.1, 0.35, 0), w, r, bevel=0.025, rot=(-5, 8, 5), tone=tw)
    box("Rail", (2.62, 0.13, 0.05), (0, 0.45, -0.09), w, r, bevel=0.015, rot=(0, 0, 2), tone=tw)
    box("Rail", (1.9, 0.13, 0.05), (-0.35, 0.72, -0.1), w, r, bevel=0.015, rot=(0, 0, -17), tone=tw)
    clump(r, "leaf", (0.75, 0.42, 0.12), (0.55, 0.48, 0.38), 142, spikes=0.3)
    clump(r, "under", (-0.6, 0.12, 0.1), (0.4, 0.3, 0.3), 143, sub=1, spikes=0.4)


def Border_Gate(r):
    """Altes Feldgatter, 3.2 m, mit Kette und Schild: zu."""
    w = [m("wood"), m("wood_d"), m("wood_l")]
    tw = lambda f: 2 if f.normal.y > 0.5 else 1 if f.normal.y < -0.3 else 0
    for x in (-1.6, 1.6):
        box("Post", (0.2, 1.65, 0.2), (x, 0.55, 0), w, r, bevel=0.035, tone=tw)
    for y in (0.3, 0.58, 0.86, 1.12):
        box("Rail", (3.0, 0.11, 0.05), (0, y, 0), w, r, bevel=0.012, tone=tw)
    for x in (-1.4, 0, 1.4):
        box("Bar", (0.1, 0.95, 0.05), (x, 0.7, -0.05), w, r, bevel=0.012, tone=tw)
    seg("Brace", (-1.4, 0.3, -0.05), (0, 1.12, -0.05), 0.09, 0.05, m("wood_d"), r)
    seg("Brace", (1.4, 0.3, -0.05), (0, 1.12, -0.05), 0.09, 0.05, m("wood_d"), r)
    box("Sign", (0.62, 0.4, 0.04), (0.55, 0.78, -0.12), m("sign"), r, bevel=0.01, rot=(0, 0, 4))
    box("SignMark", (0.44, 0.09, 0.02), (0.55, 0.78, -0.145), m("red"), r, bevel=0, rot=(0, 0, 4))
    seg("Chain", (1.25, 0.75, -0.08), (1.62, 0.66, -0.12), 0.05, 0.05, m("steel_d"), r)


def Border_Wall(r):
    """Trockenmauer, 2.5 m, unregelmäßige Lagen, oben Decksteine, eine Lücke mit Bewuchs."""
    rng = random.Random(17)
    k = [m("rock_d"), m("rock"), m("rock_l"), m("moss")]
    for row, (y, h, d) in enumerate(((0.12, 0.34, 0.56), (0.42, 0.28, 0.5), (0.69, 0.26, 0.44))):
        x = -1.28 + (row % 2) * -0.0
        while x < 1.22:
            w = min(rng.uniform(0.34, 0.68), 1.28 - x)
            shade = rng.random()
            box("Stone", (w - 0.03, h - 0.02, d * rng.uniform(0.92, 1.06)), (x + w / 2, y, rng.uniform(-0.03, 0.03)), k, r, bevel=0.045, rot_y=rng.uniform(-3, 3),
                tone=lambda f, s=shade: 0 if f.normal.y < -0.3 or s < 0.25 and f.normal.y < 0.5 else 2 if f.normal.y > 0.6 or s > 0.8 else 1)
            x += w
    x = -1.28
    while x < 1.2:
        w = min(rng.uniform(0.3, 0.55), 1.28 - x)
        box("Cap", (w - 0.02, rng.uniform(0.16, 0.24), 0.5), (x + w / 2, 0.88, 0), k, r, bevel=0.05, rot=(rng.uniform(-4, 4), rng.uniform(-6, 6), rng.uniform(-5, 5)),
            tone=lambda f, s=rng.random(): (3 if s < 0.4 else 2) if f.normal.y > 0.5 else 1)
        x += w
    clump(r, "under", (0.7, 0.05, -0.34), (0.34, 0.26, 0.2), 171, sub=1, spikes=0.5)


def Border_Block(r):
    """Betonblock der Straßensperre, 2 m, angeschlagen, mit verblasstem rotweißem Band."""
    c = [m("conc_d"), m("conc"), m("conc_l")]
    bev.prism("Body", [(-0.32, 0.0), (0.32, 0.0), (0.3, 0.16), (0.14, 0.42), (0.11, 0.86), (-0.11, 0.86), (-0.14, 0.42), (-0.3, 0.16)], 0.98, (0, 0, 0), c, r, bevel=0.03,
              tone=lambda f: 2 if f.normal.y > 0.6 else 0 if f.center.y < 0.14 or f.normal.y < -0.2 else 1)
    for i in range(4):
        for s in (-1, 1):
            box("Stripe", (0.26, 0.16, 0.012), (-0.72 + i * 0.48, 0.66, s * 0.135), m("red" if i % 2 == 0 else "sign"), r, bevel=0, rot=(s * 4, 0, 0))


def Border_Barrier(r):
    """Sperrbock mit zwei rotweißen Brettern und einer Tafel."""
    for x in (-1.0, 1.0):
        for z in (-0.3, 0.3):
            seg("Leg", (x, 1.05, 0), (x, 0, z), 0.07, 0.07, m("wood_d"), r)
    for y in (0.55, 0.92):
        for i in range(6):
            box("Board", (0.4, 0.2, 0.05), (-1.0 + i * 0.4, y, -0.09 if y < 0.8 else -0.04), m("red" if i % 2 else "sign"), r, bevel=0)
    box("Sign", (0.85, 0.5, 0.05), (0, 1.32, 0), m("sign"), r, bevel=0.012, rot=(0, 0, -3))
    box("SignMark", (0.62, 0.1, 0.02), (0, 1.38, -0.035), m("red"), r, bevel=0, rot=(0, 0, -3))
    box("SignMark", (0.45, 0.07, 0.02), (0, 1.22, -0.035), m("wood_d"), r, bevel=0, rot=(0, 0, -3))


def Border_Tree_Down(r):
    """Quer über die Straße gestürzte Fichte, 6 m, Wurzelteller links."""
    cyl("Trunk", 0.3, 5.6, (0, 0.42, 0), [m("bark"), m("bark_d"), m("moss")], r, verts=7, r2=0.12, bevel=0, rot=(0, 0, -88), tone=lambda f: 2 if f.normal.x > 0.75 else 1 if f.index % 3 == 0 else 0)
    foliage("Earth", [((-2.95, 0.5, 0), (0.32, 0.8, 0.85))], [m("earth_d"), m("earth"), m("earth"), m("earth_d")], r, seed=151, subdiv=2, floor=-0.05, spikes=0.3)
    for i in range(6):
        a = 1.05 * i + 0.3
        seg("Root", (-2.9, 0.55 + 0.4 * math.sin(a), 0.4 * math.cos(a)), (-3.2, 0.55 + 0.95 * math.sin(a), 0.98 * math.cos(a)), 0.1, 0.1, m("bark_d"), r)
    for i, (x, rad, h) in enumerate(((0.3, 1.0, 1.2), (1.2, 0.8, 1.15), (2.0, 0.58, 1.1), (2.7, 0.36, 1.0))):
        g = bev.grp("Fan", r, (x, 0.45, 0), rot=(0, 0, -88))
        tier("Crown", 0, rad, h, 7, g, 160 + i * 9, 0.3 * rad)
    seg("Branch", (-1.2, 0.5, 0), (-0.9, 1.15, -0.45), 0.09, 0.09, m("bark_d"), r)
    seg("Branch", (-0.5, 0.5, 0), (-0.2, 0.95, 0.5), 0.08, 0.08, m("bark_d"), r)


# ---------------------------------------------------------------- Tropen (Rust Harbor)

def frond(r, at, a, ln, rise, drop, w, seed):
    """Ein Palmwedel: gefaltetes Blatt mit eingeschnittenem Rand, steigt an und hängt über."""
    rng = random.Random(seed)
    ca, sa, vs, n = math.cos(a), math.sin(a), [], 6
    for i in range(n + 1):
        t = i / n
        c = (at[0] + ca * ln * t, at[1] + rise * math.sin(t * 2.1) - drop * t * t, at[2] + sa * ln * t)
        k = w * math.sin(math.pi * min(0.98, 0.12 + 0.86 * t)) * (0.62 if i % 2 else 1.1) * rng.uniform(0.9, 1.1)
        vs += [c, (c[0] - sa * k, c[1] - 0.4 * k, c[2] + ca * k), (c[0] + sa * k, c[1] - 0.4 * k, c[2] - ca * k)]
    fs = []
    for i in range(n):
        q, m2 = 3 * i, 3 * i + 3
        fs += [(q, m2, m2 + 1, q + 1), (q, q + 2, m2 + 2, m2)]
    mesh("Leaf", vs, fs, tones("palm"), r, lambda i, nn, c: (2 if i % 2 else 1) if (i // 2) % 3 else 0, recalc=False)


def Border_Palm(r):
    rng = random.Random(3)
    trunk(r, [(-0.3, 0.3, 0, 0), (0.4, 0.2, 0.02, 0), (2.0, 0.16, 0.22, 0.05), (4.0, 0.14, 0.6, 0.15), (5.8, 0.12, 1.15, 0.3)], [m("trunk"), m("trunk_d")], seed=2)
    for i in range(10):
        a = 6.283 * i / 10 + rng.uniform(-0.2, 0.2)
        frond(r, (1.15, 5.8, 0.3), a, rng.uniform(2.1, 2.7), rng.uniform(0.6, 1.2), rng.uniform(1.3, 2.3), 0.42, i)
    for i in range(3):
        rock(r, (1.15 + 0.2 * math.cos(i * 2.1), 5.55, 0.3 + 0.2 * math.sin(i * 2.1)), (0.14, 0.16, 0.14), i, moss=False, sub=1)


def Border_Jungle(r):
    trunk(r, [(-0.3, 0.7, 0, 0), (0.5, 0.36, 0, 0), (2.4, 0.26, 0.1, 0), (5.0, 0.2, -0.1, 0.1)], [m("trunk"), m("trunk_d"), m("moss")], sides=7, moss=True, seed=7)
    roots(r, 1.2, 0.26, 5, 12, "trunk_d")
    for p0, p1 in (((0, 3.4, 0), (1.7, 5.0, 0.5)), ((0, 3.8, 0), (-1.6, 5.2, -0.5)), ((0, 4.0, 0), (0.2, 5.4, -1.5))):
        seg("Branch", p0, p1, 0.17, 0.17, m("trunk_d"), r)
    for at, rad, k in (((0, 6.5, 0), (2.0, 0.95, 1.9), 201), ((1.9, 5.4, 0.6), (1.4, 0.75, 1.3), 202), ((-1.8, 5.6, -0.5), (1.4, 0.75, 1.35), 203), ((0.2, 5.7, -1.7), (1.3, 0.65, 1.2), 204)):
        clump(r, "palm", at, rad, k, spikes=0.34, flat=at[1] - rad[1] * 0.3)
    for x, z, y in ((1.2, 0.3, 4.7), (-1.1, -0.2, 4.9), (0.4, -1.0, 5.0)):
        seg("Liana", (x, y, z), (x * 1.05, 1.6, z * 1.1), 0.045, 0.045, m("palm_d"), r)


def Border_BigLeaf(r):
    rng = random.Random(31)
    for i in range(9):
        a = 6.283 * i / 9 + rng.uniform(-0.25, 0.25)
        k = i % 3
        leafy_arch(r, a, (0.95, 1.25, 0.7)[k], (1.55, 1.0, 1.95)[k], (0.3, 0.34, 0.26)[k], [m("palm_d"), m("palm"), m("palm_l")], 40 + i, steps=4)


# ---------------------------------------------------------------- Werksgelände und Hafen

def container(r, at, yaw, key, seed):
    rng = random.Random(seed)
    g = bev.grp("Box", r, at, rot_y=yaw)
    c = [m(key + "_d"), m(key), m(key + "_l"), m("rust")]
    box("Body", (6.0, 2.42, 2.34), (0, 1.29, 0), c, g, bevel=0.02, tone=lambda f: 2 if f.normal.y > 0.6 else 1)
    for z in (-1.17, 1.17):
        for i in range(15):
            box("Rib", (0.17, 2.16, 0.06), (-2.72 + i * 0.388, 1.29, z), c, g, bevel=0, tone=lambda f, s=rng.random(): 3 if s < 0.12 else 0 if abs(f.normal.x) > 0.5 else 1)
        for y in (0.12, 2.48):
            box("Beam", (6.06, 0.14, 0.1), (0, y, z), c, g, bevel=0, tone=lambda f: 0)
    for x in (-3.0, 3.0):
        for z in (-1.15, 1.15):
            box("Post", (0.14, 2.56, 0.14), (x, 1.3, z), c, g, bevel=0, tone=lambda f: 0)
    for z in (-0.55, 0.55):
        box("Door", (0.05, 2.2, 1.0), (3.02, 1.3, z), c, g, bevel=0, tone=lambda f: 1)
        for y in (0.7, 1.9):
            box("Bar", (0.05, 0.06, 0.9), (3.06, y, z), m("steel"), g, bevel=0)
    for i in range(3):
        box("Rust", (rng.uniform(0.4, 0.9), 0.012, rng.uniform(0.3, 0.7)), (rng.uniform(-2.4, 2.4), 2.505, rng.uniform(-0.7, 0.7)), m("rust"), g, bevel=0, rot_y=rng.uniform(0, 90))


def Border_Container_A(r):
    container(r, (0, 0, 0), 0, "box_a", 1)


def Border_Container_B(r):
    container(r, (0, 0, 0), 0, "box_b", 2)


def Border_Container_C(r):
    container(r, (0, 0, 0), 0, "box_c", 3)


def Border_Container_Stack(r):
    container(r, (0, 0, 0), 0, "box_b", 4)
    container(r, (0.25, 2.56, 0.05), 3, "box_a", 5)


def Border_Pallets(r):
    rng = random.Random(12)
    w = [m("wood_d"), m("wood"), m("wood_l")]
    for px, pz, n in ((-0.75, 0, 5), (0.7, 0.15, 3)):
        for i in range(n):
            g = bev.grp("Pallet", r, (px + rng.uniform(-0.05, 0.05), i * 0.17, pz + rng.uniform(-0.05, 0.05)), rot_y=rng.uniform(-7, 7))
            box("Deck", (1.2, 0.045, 1.0), (0, 0.13, 0), w, g, bevel=0, tone=lambda f, s=rng.random(): 2 if f.normal.y > 0.5 and s > 0.4 else 1)
            for z in (-0.42, 0, 0.42):
                box("Foot", (1.2, 0.1, 0.1), (0, 0.055, z), m("wood_d"), g, bevel=0)
    box("Tarp", (1.0, 0.5, 0.8), (0.7, 0.78, 0.15), [m("box_b_d"), m("box_b"), m("box_b_l")], r, bevel=0.12, rot_y=8, tone=lambda f: 2 if f.normal.y > 0.6 else 1)


def Border_Scrap(r):
    rng = random.Random(41)
    foliage("Heap", [((0, 0.0, 0), (1.3, 0.42, 1.0)), ((0.7, 0.0, 0.3), (0.8, 0.3, 0.6))], [m("steel_d"), m("rust"), m("box_a"), m("steel_d")], r, seed=42, subdiv=2, floor=0.0, ground_cut=True, spikes=0.3, jag=0.14)
    for i in range(9):
        a, d = rng.uniform(0, 6.28), rng.uniform(0.2, 1.0)
        box("Plate", (rng.uniform(0.4, 0.9), 0.04, rng.uniform(0.3, 0.6)), (d * math.cos(a), 0.5 - 0.25 * d + 0.06, d * math.sin(a) * 0.8), m(("box_a", "box_b", "steel", "rust", "box_c")[i % 5]), r, bevel=0,
            rot=(rng.uniform(-28, 28), rng.uniform(0, 180), rng.uniform(-22, 22)))
    for p0, p1 in (((-0.6, 0.3, 0.2), (-1.3, 1.15, 0.4)), ((0.3, 0.5, -0.2), (0.7, 1.3, -0.5))):
        seg("Beam", p0, p1, 0.12, 0.12, m("rust"), r)


def Border_Pipes(r):
    rng = random.Random(51)
    for y, n in ((0.3, 4), (0.82, 3), (1.34, 2)):
        for i in range(n):
            cyl("Pipe", 0.29, 4.2, (rng.uniform(-0.12, 0.12), y, (i - (n - 1) / 2) * 0.62), [m("steel_d"), m("steel"), m("rust")], r, verts=8, rot=(0, 0, 90), tone=lambda f, s=rng.random(): 0 if abs(f.normal.x) > 0.8 else 2 if s < 0.3 else 1)
    for x in (-1.3, 1.3):
        box("Sleeper", (0.16, 0.08, 2.9), (x, 0.02, 0), m("wood_d"), r, bevel=0)


PROPS = [Border_Oak, Border_Beech, Border_Birch, Border_Spruce_A, Border_Spruce_B, Border_Scots, Border_Snag, Border_Young_Leaf, Border_Young_Spruce, Border_Sapling,
         Border_Hazel, Border_Thorn, Border_Fern, Border_Bramble, Border_Grass, Border_Flowers, Border_Reed, Border_Rock_A, Border_Rock_B, Border_Outcrop, Border_Log, Border_Stump,
         Border_Roots, Border_Fence, Border_Fence_Broken, Border_Gate, Border_Wall, Border_Block, Border_Barrier, Border_Tree_Down,
         Border_Palm, Border_Jungle, Border_BigLeaf, Border_Container_A, Border_Container_B, Border_Container_C, Border_Container_Stack, Border_Pallets, Border_Scrap, Border_Pipes]
