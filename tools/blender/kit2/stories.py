"""kit2 Familie "stories": Teile für die kleinen Geschichten und das Grün (Plan 2026-12-21-dressing-mit-sinn, C1).

Nur neue Props, alle über ADD_TO in suburbs_life.fbx (fn(r) baut in die Wurzel). Namen, Maße (x, z, Höhe) und die Frage
"fest" (COL_*) stehen verbindlich im Plan, Unity trägt sie so in SuburbsKit ein. Das Huhn liegt bei den Tieren in life.py.
Unity-Koordinaten (x rechts, y oben, z vorne), Ursprung = Mitte der Grundfläche am Boden.

Farben: m() aus life.py (gleiche Palette), dazu die eigenen in S. Halme, Blätter, Scheiben und Netzfäden kommen über
Soup in je EIN Mesh, damit Pflanzen wenige Dreiecke und wenige Materialien haben.
"""
import math
import random

import bmesh
from mathutils import Vector

from kit2 import bev
from kit2.bev import mat, box, cyl, prism, blob, patch, seg, grp
from kit2.life import m, col

S = dict(
    moss="#6A7A3C", stone="#9A9688", stone_d="#77736A", stone_l="#B3AE9E", earth="#6B523A", earth_d="#523D2B",
    earth_l="#80654A", grass="#6F8B3A", grass_l="#93A64C", grass_d="#4F6B2C", dry="#B7A35A", reed="#7E8F48",
    reed_d="#5F7238", cattail="#5E3F28", crop="#5F8A3A", crop_l="#86A84A", petal_w="#E4DDC8", petal_y="#E0B83C",
    petal_r="#BE4B44", frame="#B9BBA6", frame_d="#8C917E", pane="#A3C2BE", pane_d="#7FA3A0", pink="#D79A8C",
    wicker="#B08850", wicker_d="#7F5E35", leather="#7A4F30", leather_d="#54351F", net="#D9D6C8",
)


def s(key):
    return mat("st_" + key, S[key])


# ---------------------------------------------------------------- Helfer

class Soup:
    """Viele kleine Formen in einem Mesh, Punkte in Unity-Koordinaten, mi = Materialindex je Form."""

    def __init__(self):
        self.bm = bmesh.new()

    def piece(self, pts, faces, mi=0, ref=None):
        """ref: Punkt innen, die Flächen zeigen davon weg (offene Formen). Ohne ref: geschlossene Form."""
        vs = [self.bm.verts.new(bev.U(*p)) for p in pts]
        fs = [self.bm.faces.new([vs[i] for i in f]) for f in faces]
        for f in fs:
            f.material_index = mi
        if ref is None:
            bmesh.ops.recalc_face_normals(self.bm, faces=fs)
            return
        c = Vector(bev.U(*ref))
        for f in fs:
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - c) < 0:
                f.normal_flip()

    def blade(self, base, tip, w, mi=0, mid=None, yaw=0.0):
        """Halm: dreiseitige Spitze (3 Dreiecke), mit mid geknickt (9 Dreiecke)."""
        def ring(p, r):
            return [(p[0] + math.cos(yaw + a) * r, p[1], p[2] + math.sin(yaw + a) * r) for a in (0.0, 2.094, 4.189)]
        if mid is None:
            ref = tuple(b * 0.7 + t * 0.3 for b, t in zip(base, tip))
            self.piece(ring(base, w) + [tip], [(0, 1, 3), (1, 2, 3), (2, 0, 3)], mi, ref)
            return
        pts = ring(base, w * 0.8) + ring(mid, w) + [tip]
        low = tuple((a + b) / 2 for a, b in zip(base, mid))
        self.piece(pts[:6], [(i, (i + 1) % 3, 3 + (i + 1) % 3, 3 + i) for i in range(3)], mi, low)
        self.piece(pts[3:], [(0, 1, 3), (1, 2, 3), (2, 0, 3)], mi, tuple(a * 0.7 + b * 0.3 for a, b in zip(mid, tip)))

    def leaf(self, base, tip, w, lift, mi=0):
        """Blatt, in der Mitte am breitesten (gestreckter Tetraeder, 4 Dreiecke). lift hebt die Mitte an."""
        dx, dz = tip[0] - base[0], tip[2] - base[2]
        ln = math.hypot(dx, dz) or 1.0
        nx, nz = -dz / ln * w, dx / ln * w
        mx, my, mz = ((a + b) / 2 for a, b in zip(base, tip))
        self.piece([base, tip, (mx + nx, my + lift, mz + nz), (mx - nx, my + lift, mz - nz)],
                   [(0, 1, 2), (0, 1, 3), (0, 2, 3), (1, 2, 3)], mi)

    def strand(self, p0, p1, w, mi=0):
        """Faden oder dünner Stab, dreiseitig ohne Kappen (6 Dreiecke)."""
        a, b = Vector(p0), Vector(p1)
        d = (b - a).normalized()
        u = d.cross(Vector((0, 1, 0)) if abs(d.y) < 0.9 else Vector((1, 0, 0))).normalized()
        v = d.cross(u)
        off = [(u * math.cos(t) + v * math.sin(t)) * w for t in (0.0, 2.094, 4.189)]
        pts = [tuple(a + o) for o in off] + [tuple(b + o) for o in off]
        self.piece(pts, [(i, (i + 1) % 3, 3 + (i + 1) % 3, 3 + i) for i in range(3)], mi, tuple((a + b) / 2))

    def pane(self, quad, uv, t=0.014, mi=0):
        """Scheibe oder Scherbe: Vieleck uv (0..1) in der Fläche quad = (a, b, c, d), Dicke t."""
        a, b, c, d = (Vector(p) for p in quad)
        n = (b - a).cross(d - a).normalized() * (t / 2)
        flat = [a * (1 - x) * (1 - y) + b * x * (1 - y) + c * x * y + d * (1 - x) * y for x, y in uv]
        k = len(flat)
        pts = [tuple(p + n) for p in flat] + [tuple(p - n) for p in flat]
        self.piece(pts, [tuple(range(k)), tuple(range(2 * k - 1, k - 1, -1))]
                   + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], mi)

    def done(self, name, mats, r, center=(0, 0, 0)):
        return bev._obj(name, self.bm, mats, center, (0.0, 0.0, 0.0), r)


FULL = ((0, 0), (1, 0), (1, 1), (0, 1))


def weeds(r, spots, seed=0, h=0.16, n=4, spread=0.05):
    """Ein paar Halme an den angegebenen Stellen (x, z), ein Mesh, 3 Dreiecke je Halm."""
    rng = random.Random(seed)
    sp = Soup()
    for x, z in spots:
        for k in range(n):
            a = 2 * math.pi * k / n + rng.uniform(-0.4, 0.4)
            sp.blade((x + math.cos(a) * 0.015, 0.0, z + math.sin(a) * 0.015),
                     (x + math.cos(a) * spread, h * rng.uniform(0.6, 1.0), z + math.sin(a) * spread), 0.014, k % 2)
    sp.done("Weeds", [s("grass"), s("grass_l")], r)


def mound(name, rx, rz, h, mats, r, seed=0, sides=11, center=(0, 0, 0)):
    """Erdhügel, unten offen: Ringe mit unruhigem Rand."""
    rng = random.Random(seed)
    sp = Soup()
    pts = []
    for k, y in ((1.0, 0.0), (0.82, 0.62), (0.45, 0.95)):
        for i in range(sides):
            a = 2 * math.pi * i / sides
            j = rng.uniform(0.93, 1.0) if k == 1.0 else rng.uniform(0.9, 1.08)
            pts.append((math.cos(a) * rx * k * j, h * y * (rng.uniform(0.85, 1.1) if y else 0), math.sin(a) * rz * k * j))
    pts.append((0, h, 0))
    faces = [(q * sides + i, q * sides + (i + 1) % sides, (q + 1) * sides + (i + 1) % sides, (q + 1) * sides + i)
             for q in (0, 1) for i in range(sides)]
    faces += [(2 * sides + i, 2 * sides + (i + 1) % sides, 3 * sides) for i in range(sides)]
    sp.piece(pts, faces, 0, (0, -h, 0))
    for f in sp.bm.faces:
        f.material_index = min(len(mats) - 1, rng.choice((0, 0, 1, 2)))
    return sp.done(name, mats, r, center)


# ================================================================ Gräber

def Grave_Stone(r):
    """Verwitterter Grabstein auf Sockel: Ecke abgeplatzt, Riss, Moos, Grablicht."""
    box("Plinth", (0.8, 0.15, 0.4), (0, 0.075, 0), s("stone_d"), r, bevel=0.025)
    box("Step", (0.68, 0.07, 0.27), (0, 0.18, -0.02), s("stone"), r, bevel=0.015)
    g = grp("Stone", r, (0, 0.2, -0.03), rot=(-3, 0, 2))
    prism("Slab", [(-0.28, 0), (0.28, 0), (0.3, 0.52), (0.23, 0.67), (0.1, 0.77), (-0.05, 0.79), (-0.14, 0.75),
                   (-0.18, 0.64), (-0.3, 0.55)], 0.075, (0, 0, 0), [s("stone"), s("stone_l")], g, bevel=0.02, rot_y=90,
          tone=lambda f: 1 if f.normal.y > 0.35 else 0)
    ink = s("stone_d")
    box("Deco_Cross", (0.045, 0.24, 0.02), (0.02, 0.55, 0.08), ink, g, bevel=0)
    box("Deco_Cross", (0.16, 0.045, 0.02), (0.02, 0.59, 0.08), ink, g, bevel=0)
    for y, w in ((0.36, 0.36), (0.28, 0.28), (0.2, 0.32)):
        box("Deco_Line", (w, 0.032, 0.02), (0.0, y, 0.08), ink, g, bevel=0)
    box("Deco_Crack", (0.018, 0.22, 0.02), (-0.2, 0.46, 0.08), m("char"), g, bevel=0, rot=(0, 0, -28))
    box("Deco_Crack", (0.016, 0.13, 0.02), (-0.19, 0.31, 0.08), m("char"), g, bevel=0, rot=(0, 0, 24))
    blob("Moss", (0.15, 0.035, 0.095), (0.185, 0.685, 0), s("moss"), g, seed=4, subdiv=2, rot=(0, 0, -38))
    blob("Moss", (0.13, 0.05, 0.05), (0.2, 0.05, 0.075), s("moss"), g, seed=7, subdiv=1)
    blob("Moss", (0.12, 0.02, 0.07), (-0.27, 0.152, 0.1), s("moss"), r, seed=9, subdiv=1)
    cyl("Candle", 0.04, 0.1, (0.3, 0.2, 0.145), m("red"), r, verts=6)
    cyl("Candle_Lid", 0.045, 0.025, (0.3, 0.26, 0.145), m("yel_d"), r, verts=6, r2=0.025)
    weeds(r, ((-0.37, 0.18), (0.36, -0.17), (-0.36, -0.17)), seed=3, h=0.2, spread=0.045)
    col("Grave", (0.8, 1.0, 0.4), (0, 0.5, 0), r)


def Grave_Cross(r):
    """Frisches Grab: Erdhügel, schiefes Holzkreuz mit Strick, Steine am Rand, welker Strauß."""
    mound("Mound", 0.48, 0.97, 0.27, [s("earth"), s("earth_l"), s("earth_d")], r, seed=8, sides=12, center=(0, 0, 0.0))
    g = grp("Cross", r, (0, 0, -0.74), rot=(-3, 5, 3))
    box("Upright", (0.1, 1.1, 0.075), (0, 0.55, 0), [m("wood"), m("woodl")], g, bevel=0.015,
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    box("Bar", (0.64, 0.1, 0.06), (0, 0.8, 0.05), [m("woodm"), m("woodl")], g, bevel=0.015, rot=(0, 0, -4),
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    box("Rope", (0.13, 0.035, 0.15), (0, 0.8, 0.02), m("rope"), g, bevel=0, rot=(0, 0, 42))
    box("Rope", (0.13, 0.035, 0.15), (0, 0.8, 0.02), m("rope"), g, bevel=0, rot=(0, 0, -42))
    tones = [s("stone_d"), s("stone"), s("stone_l")]
    for i, (x, z, k) in enumerate(((-0.42, -0.5, 0.08), (0.43, -0.3, 0.09), (-0.45, 0.12, 0.09), (0.42, 0.35, 0.07),
                                   (-0.33, 0.7, 0.08), (0.12, 0.9, 0.09), (0.36, -0.74, 0.07))):
        blob("Rock", (k, k * 0.75, k), (x, 0.035, z), tones, r, seed=20 + i, subdiv=1, jit=0.2)
    # Strauß liegt auf dem Hügel
    sp = Soup()
    for k in range(5):
        x = -0.1 + k * 0.05
        sp.leaf((0.0, 0.3, -0.12), (x, 0.32, 0.22), 0.022, 0.015, 0)
    for k, (x, z) in enumerate(((-0.12, 0.2), (-0.03, 0.27), (0.06, 0.22), (0.0, 0.16), (0.13, 0.26))):
        fan(sp, (x, 0.33 + (k % 2) * 0.02, z), 0.05, 1 + k % 2)
    sp.done("Bouquet", [s("grass_d"), s("petal_r"), s("petal_w")], r)
    box("Ribbon", (0.07, 0.05, 0.04), (0, 0.315, -0.02), s("petal_w"), r, bevel=0)
    weeds(r, ((-0.4, -0.85), (0.4, 0.75)), seed=5, h=0.16)


def fan(sp, c, rad, mi, sides=5, up=0.02):
    """Blüte: flacher Kegel nach oben (5 Dreiecke)."""
    x, y, z = c
    pts = [(x + math.cos(2 * math.pi * i / sides) * rad, y, z + math.sin(2 * math.pi * i / sides) * rad)
           for i in range(sides)] + [(x, y + up, z)]
    sp.piece(pts, [(i, (i + 1) % sides, sides) for i in range(sides)], mi, (x, y - 0.05, z))


# ================================================================ Picknick, Laden, Flucht

def Picnic_Set(r):
    """Karierte Decke mit Falten, Korb mit offenem Deckel, Thermoskanne, Teller, umgekippter Becher."""
    rng = random.Random(6)
    nx, nz = 9, 7
    sp = Soup()
    top = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            edge = i in (0, nx) or j in (0, nz)
            top.append((-1.08 + 2.16 * i / nx + rng.uniform(-0.02, 0.02), 0.02 if edge else rng.uniform(0.02, 0.045),
                        -0.88 + 1.76 * j / nz + rng.uniform(-0.02, 0.02)))
    w = nx + 1
    for sel in range(3):
        for j in range(nz):
            for i in range(nx):
                if (i % 2) + (j % 2) == sel:
                    q = [top[j * w + i], top[j * w + i + 1], top[(j + 1) * w + i + 1], top[(j + 1) * w + i]]
                    sp.piece(q, [(0, 1, 2, 3)], sel, (0, -5, 0))
    rim = [top[i] for i in range(w)] + [top[j * w + nx] for j in range(1, nz + 1)] \
        + [top[nz * w + i] for i in range(nx - 1, -1, -1)] + [top[j * w] for j in range(nz - 1, 0, -1)]
    k = len(rim)
    sp.piece(rim + [(x, 0.0, z) for x, _, z in rim], [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], 1,
             (0, 0.01, 0))
    sp.done("Blanket", [s("petal_w"), s("pink"), m("redc")], r)
    # Korb
    g = grp("Basket", r, (-0.5, 0.03, -0.32), rot_y=18)
    box("Basket", (0.5, 0.22, 0.34), (0, 0.11, 0), s("wicker"), g, bevel=0.025, taper=1.1)
    box("Basket_Band", (0.535, 0.03, 0.37), (0, 0.09, 0), s("wicker_d"), g, bevel=0)
    box("Basket_Rim", (0.57, 0.035, 0.4), (0, 0.215, 0), s("wicker_d"), g, bevel=0)
    box("Basket_In", (0.49, 0.01, 0.32), (0, 0.236, 0), m("char"), g, bevel=0)
    box("Basket_Lid", (0.27, 0.025, 0.38), (-0.14, 0.248, 0), s("wicker"), g, bevel=0)
    for a, b in (((0, 0.22, -0.19), (0, 0.33, -0.15)), ((0, 0.33, -0.15), (0, 0.37, 0)),
                 ((0, 0.37, 0), (0, 0.33, 0.15)), ((0, 0.33, 0.15), (0, 0.22, 0.19))):
        seg("Basket_Handle", a, b, 0.04, 0.022, s("wicker_d"), g)
    cyl("Bottle", 0.035, 0.2, (0.1, 0.27, -0.06), s("grass_d"), g, verts=5, rot=(0, 0, -24))
    box("Bread", (0.08, 0.07, 0.26), (0.18, 0.26, 0.02), m("woodl"), g, bevel=0.02, rot=(12, 0, 0))
    # Thermoskanne
    cyl("Thermos", 0.062, 0.25, (0.3, 0.155, -0.4), m("teal"), r, verts=8)
    cyl("Thermos_Band", 0.066, 0.03, (0.3, 0.24, -0.4), m("steel"), r, verts=8)
    cyl("Thermos_Cup", 0.056, 0.08, (0.3, 0.32, -0.4), m("beige"), r, verts=8, r2=0.048)
    # Geschirr
    for x, z in ((0.12, 0.3), (0.72, 0.1)):
        cyl("Plate", 0.15, 0.02, (x, 0.05, z), m("teal"), r, verts=7)
    prism("Sandwich", [(-0.07, 0), (0.07, 0), (-0.07, 0.05)], 0.06, (0.12, 0.06, 0.3), m("woodp"), r, rot_y=30)
    blob("Apple", (0.045, 0.042, 0.045), (0.72, 0.095, 0.1), m("redc"), r, seed=2, subdiv=1, jit=0.03)
    cyl("Mug", 0.045, 0.09, (0.5, 0.085, 0.5), m("beige"), r, verts=5, rot=(0, 25, 90))
    patch("Deco_Spill", 0.13, (0.66, 0.035, 0.55), m("woodd"), r, n=6, seed=3, h=0.014)
    box("Cushion", (0.36, 0.1, 0.32), (-0.7, 0.08, 0.45), m("yel_d"), r, bevel=0, rot_y=-22, taper=0.8)


def Shelf_Fallen(r):
    """Umgekipptes Ladenregal: liegt auf dem Rücken, ein Ende auf einem zerdrückten Karton, Ware herausgerutscht."""
    st, sd = m("beige"), m("beige_d")
    g = grp("Shelf", r, (-0.03, 0.15, -0.03), rot=(0, 0, 8))
    box("Back", (2.04, 0.03, 1.08), (0, 0.015, 0), m("grey"), g, bevel=0)
    for x in (-1.03, 1.03):
        box("Side", (0.045, 0.42, 1.12), (x, 0.21, 0), sd, g, bevel=0.012)
    box("Header", (2.02, 0.42, 0.05), (0, 0.21, -0.53), m("redc"), g, bevel=0.012)
    box("Shelf", (2.02, 0.34, 0.03), (0, 0.18, -0.2), st, g, bevel=0)
    box("Shelf", (2.0, 0.34, 0.03), (0.0, 0.18, 0.14), st, g, bevel=0, rot=(9, 2, 0))
    box("Base", (2.02, 0.42, 0.06), (0, 0.21, 0.52), m("grey"), g, bevel=0.012)
    box("Deco_Price", (1.98, 0.02, 0.055), (0, 0.355, -0.2), m("yel"), g, bevel=0)
    box("Deco_Price", (1.96, 0.02, 0.055), (0, 0.35, 0.165), m("yel"), g, bevel=0, rot=(9, 2, 0))
    box("Deco_Rust", (0.3, 0.02, 0.06), (-0.7, 0.424, 0.52), m("rust"), g, bevel=0)
    # Ware, noch im Fach
    goods = ((-0.8, -0.37, 0.2, 0.26, 0.17, "blue"), (-0.52, -0.37, 0.24, 0.2, 0.2, "yel_d"), (0.1, -0.36, 0.2, 0.28, 0.18, "leaf"),
             (0.62, -0.37, 0.3, 0.2, 0.2, "orange"), (-0.75, -0.03, 0.3, 0.16, 0.2, "red"), (-0.1, -0.03, 0.2, 0.24, 0.18, "beige"),
             (0.35, -0.03, 0.22, 0.2, 0.18, "blue"), (-0.4, 0.33, 0.26, 0.2, 0.2, "teal"), (0.7, 0.33, 0.24, 0.26, 0.2, "red"))
    for i, (x, z, w, h, d, c) in enumerate(goods):
        box("Goods", (w, h, d), (x, 0.04 + h / 2, z), m(c), g, bevel=0, rot=(0, (i * 7 % 5 - 2) * 5, (i * 3 % 5 - 2) * 4))
    # Karton unter dem hohen Ende
    box("Carton", (0.5, 0.21, 0.6), (0.66, 0.105, 0.02), m("woodl"), r, bevel=0.015, rot_y=4)
    # herausgefallen, vorne
    box("Spilled", (0.2, 0.13, 0.12), (-0.55, 0.065, 0.575), m("orange"), r, bevel=0.01, rot_y=24)
    box("Spilled", (0.16, 0.09, 0.13), (0.92, 0.045, 0.56), m("yel"), r, bevel=0, rot_y=-18)
    for i, (x, z, ry) in enumerate(((0.1, 0.58, 20), (0.36, 0.56, 75), (1.02, 0.3, 10))):
        cyl("Can", 0.045, 0.12, (x, 0.045, z), m("steel" if i % 2 else "redc"), r, verts=6, rot=(90, ry, 0))
    cyl("Can", 0.045, 0.12, (0.62, 0.06, 0.58), m("leaf"), r, verts=6)
    col("Shelf", (2.2, 0.7, 1.15), (0, 0.35, 0), r)


def _suitcase(g, size, body, dark, seam=True):
    """Koffer liegend, Mitte am Boden der Gruppe: Naht, zwei Gurte, Griff vorne, Ecken."""
    w, h, d = size
    box("Case", size, (0, h / 2, 0), body, g, bevel=0.03)
    if seam:
        box("Deco_Seam", (w + 0.012, 0.025, d + 0.012), (0, h * 0.55, 0), dark, g, bevel=0)
    for x in (-w * 0.28, w * 0.28):
        box("Deco_Belt", (0.05, h + 0.02, d + 0.025), (x, h / 2, 0), dark, g, bevel=0)
    box("Handle", (0.17, 0.035, 0.05), (0, h * 0.62, d / 2 + 0.03), dark, g, bevel=0)


def Luggage_Pile(r):
    """Zurückgelassenes Gepäck: Lederkoffer, darauf ein kleiner, Rollkoffer, Reisetasche, Rucksack, Strohhut."""
    _suitcase(grp("A", r, (-0.35, 0, -0.24), rot_y=5), (0.84, 0.28, 0.58), s("leather"), s("leather_d"))
    _suitcase(grp("B", r, (-0.38, 0.29, -0.25), rot_y=-13), (0.62, 0.2, 0.42), m("teal"), m("woodl"), seam=False)
    # Strohhut obenauf
    cyl("Hat_Brim", 0.17, 0.02, (-0.44, 0.505, -0.24), m("straw_l"), r, verts=9, rot=(0, 0, 3))
    cyl("Hat_Crown", 0.095, 0.1, (-0.44, 0.555, -0.24), m("straw"), r, verts=8, r2=0.075)
    # Rollkoffer, steht
    g = grp("Trolley", r, (0.45, 0, -0.34), rot=(-4, -16, 0))
    box("Trolley", (0.46, 0.6, 0.27), (0, 0.36, 0), m("red"), g, bevel=0.035)
    for x in (-0.13, 0.0, 0.13):
        box("Deco_Rib", (0.04, 0.5, 0.29), (x, 0.36, 0), m("red_d"), g, bevel=0)
    for x in (-0.1, 0.1):
        box("Pull", (0.022, 0.24, 0.022), (x, 0.76, -0.08), m("steel"), g, bevel=0)
    box("Pull_Grip", (0.25, 0.04, 0.045), (0, 0.88, -0.08), m("iron"), g, bevel=0)
    for x in (-0.17, 0.17):
        box("Roll", (0.05, 0.08, 0.22), (x, 0.04, 0.0), m("tire"), g, bevel=0)
    box("Tag", (0.07, 0.11, 0.012), (0.17, 0.52, 0.155), m("paper"), g, bevel=0, rot=(0, 0, 14))
    # Reisetasche, liegt vorne
    g = grp("Duffel", r, (0.38, 0, 0.3), rot_y=8)
    cyl("Duffel", 0.17, 0.74, (0, 0.16, 0), m("olive"), g, verts=8, rot=(0, 0, 90))
    for x in (-0.18, 0.18):
        cyl("Duffel_Strap", 0.18, 0.05, (x, 0.16, 0), m("olive_d"), g, verts=8, rot=(0, 0, 90), caps=False)
    box("Duffel_Zip", (0.6, 0.02, 0.035), (0, 0.322, 0), m("beige"), g, bevel=0)
    seg("Duffel_Grip", (-0.18, 0.32, 0.05), (0, 0.4, 0.07), 0.035, 0.025, m("olive_d"), g)
    seg("Duffel_Grip", (0, 0.4, 0.07), (0.18, 0.32, 0.05), 0.035, 0.025, m("olive_d"), g)
    # Rucksack lehnt am Koffer
    g = grp("Backpack", r, (-0.52, 0.0, 0.27), rot=(-20, -10, 0))
    box("Pack", (0.32, 0.42, 0.18), (0, 0.23, 0), m("blue"), g, bevel=0.035, taper=0.85)
    box("Pack_Pocket", (0.24, 0.18, 0.08), (0, 0.16, 0.12), m("blue_d"), g, bevel=0)
    box("Pack_Lid", (0.3, 0.05, 0.2), (0, 0.43, 0.01), m("blue_d"), g, bevel=0)
    # Kleidung am Boden
    box("Cloth", (0.3, 0.025, 0.22), (-0.13, 0.013, 0.47), m("pink"), r, bevel=0, rot_y=28)
    box("Cloth", (0.2, 0.025, 0.16), (-0.14, 0.036, 0.46), m("beige"), r, bevel=0, rot_y=-12)


# ================================================================ Hof und Feld

def Greenhouse_Broken(r):
    """Kleines Gewächshaus, First entlang z, Tür vorne: Rahmen steht noch, etwa die Hälfte der Scheiben fehlt."""
    hx, hz, wall, top = 1.42, 1.13, 1.32, 2.06
    fr, fd = s("frame"), s("frame_d")
    # gemauerter Sockel, vorne mit Lücke für die Tür
    for x in (-hx, hx):
        box("Base", (0.14, 0.26, 2 * hz + 0.14), (x, 0.13, 0), m("rust_l"), r, bevel=0.015)
    box("Base", (2 * hx, 0.26, 0.14), (0, 0.13, -hz), m("rust_l"), r, bevel=0.015)
    for x in (-0.92, 0.92):
        box("Base", (0.96, 0.26, 0.14), (x, 0.13, hz), m("rust_l"), r, bevel=0.015)
    zs = (-hz, -hz / 3, hz / 3, hz)
    for i, z in enumerate(zs):
        for q in (-1, 1):
            box("Post", (0.07, wall - 0.24, 0.07), (q * hx, 0.24 + (wall - 0.24) / 2, z), fr if i % 3 else fd, r, bevel=0)
            if not (q == 1 and i == 2):
                seg("Rafter", (q * hx, wall, z), (0, top, z), 0.06, 0.06, fr, r)
    # ein Sparren ist gebrochen und hängt nach innen
    seg("Rafter", (hx, wall, zs[2]), (0.75, 1.62, zs[2]), 0.06, 0.06, fr, r)
    seg("Rafter", (0.78, 1.6, zs[2]), (0.62, 1.0, zs[2] - 0.1), 0.055, 0.055, fd, r)
    box("Ridge", (0.09, 0.08, 2 * hz + 0.12), (0, top, 0), fd, r, bevel=0.015)
    for x in (-hx, hx):
        box("Eave", (0.09, 0.07, 2 * hz + 0.1), (x, wall, 0), fd, r, bevel=0.012)
    box("Beam", (2 * hx, 0.06, 0.06), (0, wall, -hz), fr, r, bevel=0)
    for x in (-0.46, 0.46):
        box("Door_Post", (0.07, 1.8, 0.07), (x, 0.9, hz), fr, r, bevel=0)
    box("Door_Head", (0.99, 0.07, 0.07), (0, 1.78, hz), fr, r, bevel=0)
    for x in (-0.94, 0.94):
        box("Beam", (0.92, 0.06, 0.06), (x, wall, hz), fr, r, bevel=0)
    box("Post", (0.06, top - 0.26, 0.06), (0, 0.24 + (top - 0.26) / 2, -hz), fr, r, bevel=0)
    # Scheiben: ganz, gebrochen (Rest in der Ecke) oder weg
    low = ((0, 0), (1, 0), (1, 0.3), (0.55, 0.42), (0, 0.75))
    corner = ((0, 0), (0.7, 0), (0.25, 0.4), (0, 0.9))
    upper = ((0.3, 1), (1, 1), (1, 0.45), (0.75, 0.6))
    sp = Soup()

    def bay(quad, kind, mi):
        for uv in kind:
            sp.pane(quad, uv, 0.016, mi)
    walls = {-1: ((FULL,), (low,), (corner, upper)), 1: ((low,), (), (FULL,))}
    roofs = {-1: ((FULL,), (corner, upper), (FULL,)), 1: ((FULL,), (low,), ())}
    for q in (-1, 1):
        for i in range(3):
            z0, z1 = zs[i] + 0.035, zs[i + 1] - 0.035
            bay(((q * hx, 0.26, z0), (q * hx, 0.26, z1), (q * hx, wall - 0.03, z1), (q * hx, wall - 0.03, z0)),
                walls[q][i], i % 2)
            e, t = (q * (hx - 0.03), wall + 0.035), (q * 0.04, top + 0.0)
            bay(((e[0], e[1], z0), (e[0], e[1], z1), (t[0], t[1], z1), (t[0], t[1], z0)), roofs[q][i], (i + 1) % 2)
    bay(((-hx, 0.26, hz), (-0.5, 0.26, hz), (-0.5, wall - 0.03, hz), (-hx, wall - 0.03, hz)), (FULL,), 0)
    bay(((0.5, 0.26, hz), (hx, 0.26, hz), (hx, wall - 0.03, hz), (0.5, wall - 0.03, hz)), (corner,), 1)
    bay(((-hx, 0.26, -hz), (0, 0.26, -hz), (0, wall, -hz), (-hx, wall, -hz)), (FULL,), 1)
    bay(((0, 0.26, -hz), (hx, 0.26, -hz), (hx, wall, -hz), (0, wall, -hz)), (low,), 0)
    # Scherben am Boden
    for x, z, k in ((1.0, 0.55, 0.16), (1.2, 0.1, 0.12), (0.75, 0.25, 0.13)):
        sp.pane(((x - k, 0.03, z - k), (x + k, 0.03, z - k), (x + k, 0.03, z + k), (x - k, 0.03, z + k)),
                ((0, 0.1), (0.9, 0), (0.5, 1)), 0.012, 1)
    sp.done("Panes", [s("pane"), s("pane_d")], r)
    # Tür hängt schief in einer Angel
    g = grp("Leaf", r, (-0.42, 0.02, hz + 0.02), rot=(0, 14, -3))
    for x in (0.03, 0.77):
        box("Leaf_Stile", (0.06, 1.68, 0.045), (x, 0.86, 0), fd, g, bevel=0)
    for y in (0.05, 0.75, 1.67):
        box("Leaf_Rail", (0.72, 0.07, 0.04), (0.4, y, 0), fd, g, bevel=0)
    box("Leaf_Panel", (0.7, 0.66, 0.02), (0.4, 0.4, 0), fr, g, bevel=0)
    # Beet innen, eine Pflanze wächst durchs Dach
    box("Bed", (0.75, 0.32, 1.9), (0.85, 0.16, -0.05), m("woodm"), r, bevel=0.015)
    box("Bed_Soil", (0.65, 0.02, 1.8), (0.85, 0.325, -0.05), m("soil"), r, bevel=0)
    lf = Soup()
    rng = random.Random(12)
    for x, z, h, n in ((0.85, 0.4, 1.35, 8), (0.8, -0.1, 0.8, 6), (0.95, -0.6, 0.6, 6)):
        for k in range(n):
            a = 2 * math.pi * k / n + rng.uniform(-0.3, 0.3)
            y = 0.35 + h * (0.35 + 0.65 * k / n)
            lf.leaf((x, y - 0.12, z), (x + math.cos(a) * 0.36, y + 0.06, z + math.sin(a) * 0.36), 0.1, 0.07, k % 2)
        lf.blade((x, 0.32, z), (x, 0.35 + h, z), 0.035, 0)
    lf.done("Plants", [s("crop"), s("crop_l")], r)
    weeds(r, ((-1.5, 0.6), (1.5, -0.6), (0.6, 1.2), (-1.0, -1.2)), seed=9, h=0.3, spread=0.06)
    col("Greenhouse", (3.0, 2.1, 2.4), (0, 1.05, 0), r)


def Hunting_Stand(r):
    """Hochsitz: vier schräge Beine mit Kreuzstreben, Bretterkanzel mit Pultdach, Leiter vorne."""
    w, wd, wl = m("woodm"), m("woodd"), m("wood")
    tones = [m("wood"), m("woodm"), m("woodl")]
    fy, zf, zb = 2.3, 0.3, -0.92
    legs = {}
    for x in (-1, 1):
        for key, z0, z1 in (("f", 0.46, zf), ("b", -1.04, zb)):
            a, b = (x * 0.83, 0.0, z0), (x * 0.66, fy, z1)
            legs[(x, key)] = (a, b)
            seg("Leg", a, b, 0.11, 0.11, w, r, bevel=0.015)

    def at(k, t):
        a, b = legs[k]
        return tuple(p + (q - p) * t for p, q in zip(a, b))
    for x in (-1, 1):
        seg("Brace", at((x, "f"), 0.12), at((x, "b"), 0.88), 0.05, 0.08, wd, r)
        seg("Brace", at((x, "b"), 0.12), at((x, "f"), 0.88), 0.05, 0.08, wl, r)
    seg("Brace", at((-1, "b"), 0.12), at((1, "b"), 0.88), 0.05, 0.08, wd, r)
    seg("Brace", at((1, "b"), 0.12), at((-1, "b"), 0.88), 0.05, 0.08, wl, r)
    seg("Brace", at((-1, "f"), 0.5), at((1, "f"), 0.5), 0.05, 0.08, wd, r)
    # Boden
    box("Deck", (1.52, 0.1, 1.42), (0, fy + 0.05, -0.31), wd, r, bevel=0.015)
    # Kanzel: Eckpfosten, Bretter (vorne Lücke für die Leiter)
    for x in (-0.66, 0.66):
        box("Corner", (0.08, 1.68, 0.08), (x, fy + 0.9, zf), w, r, bevel=0)
        box("Corner", (0.08, 1.46, 0.08), (x, fy + 0.8, zb), w, r, bevel=0)
    for i in range(4):
        y = fy + 0.21 + i * 0.215
        box("Plank", (1.42, 0.2, 0.035), (0, y, zb - 0.05), tones[i % 3], r, bevel=0, rot=(0, 0, (i % 3 - 1) * 0.8))
        for x in (-1, 1):
            if x == 1 and i == 2:
                continue                                        # ein Brett fehlt
            box("Plank", (0.035, 0.2, 1.3), (x * 0.715, y, -0.31), tones[(i + x) % 3], r, bevel=0)
        for x in (-0.49, 0.49):
            box("Plank", (0.42, 0.2, 0.035), (x, y, zf + 0.055), tones[(i * 2 + (x > 0)) % 3], r, bevel=0)
    box("Plank_Loose", (0.035, 0.17, 1.0), (0.74, fy + 0.6, -0.5), tones[2], r, bevel=0, rot=(17, 0, 0))
    for x in (-0.75, 0.75):
        box("Sill", (0.1, 0.05, 1.36), (x, fy + 1.0, -0.31), wd, r, bevel=0)
    for x in (-0.49, 0.49):
        box("Sill", (0.44, 0.05, 0.1), (x, fy + 1.0, zf + 0.06), wd, r, bevel=0)
    # Sitzbank innen
    box("Seat", (1.25, 0.05, 0.3), (0, fy + 0.5, -0.72), tones[2], r, bevel=0)
    # Dach: Bretter, vorne höher, Teerpappe und Moos
    g = grp("Roof", r, (0, fy + 1.68, -0.3), rot=(-9, 0, 0))
    for i in range(5):
        box("Roof_Board", (0.345, 0.05, 1.54 - (0.09 if i == 3 else 0)), (-0.7 + i * 0.35, 0.02, 0.0),
            [m("grey"), m("steel_d")][i % 2], g, bevel=0.012)
    for z in (-0.5, 0.5):
        box("Roof_Batten", (1.74, 0.03, 0.07), (0, 0.06, z), wd, g, bevel=0)
    blob("Moss", (0.28, 0.035, 0.2), (-0.45, 0.05, -0.2), s("moss"), g, seed=3, subdiv=2)
    # Leiter
    for x in (-0.25, 0.25):
        seg("Rail", (x, 0.0, 1.05), (x, fy + 0.35, zf + 0.12), 0.07, 0.07, wl, r)
    for i in range(8):
        t = 0.1 + i * 0.115
        yy, zz = (fy + 0.35) * t, 1.05 + (zf + 0.12 - 1.05) * t
        box("Rung", (0.62, 0.05, 0.06), (0, yy, zz + 0.035), tones[2] if i != 4 else wd, r, bevel=0,
            rot=(0, 0, 9 if i == 4 else 0))
    weeds(r, ((-0.8, 0.42), (0.8, -1.0), (0.32, 1.0)), seed=6, h=0.3, spread=0.06)
    col("Stand", (1.7, 4.1, 1.6), (0, 2.05, -0.29), r)
    col("Ladder", (0.65, 1.6, 0.55), (0, 0.8, 0.8), r)


def Goal_Post(r):
    """Fußballtor, offen nach vorne: weiße Rohre mit Rost, links hängt noch ein Rest Netz, platter Ball."""
    hx, zf, zb, top = 2.43, 0.62, -0.64, 2.04
    wh = m("white")
    for x in (-hx, hx):
        cyl("Post", 0.055, top + 0.05, (x, (top + 0.05) / 2, zf), wh, r, verts=8)
        cyl("Deco_Rust", 0.062, 0.24, (x, 0.12, zf), m("rust"), r, verts=8)
        seg("Stay", (x, top, zf), (x, top - 0.05, 0.0), 0.05, 0.05, m("steel"), r)
        seg("Stay", (x, top - 0.05, 0.0), (x, 0.03, zb), 0.05, 0.05, m("steel"), r)
        seg("Foot", (x, 0.03, zf), (x, 0.03, zb), 0.05, 0.05, m("steel_d"), r)
    cyl("Bar", 0.055, 2 * hx, (0, top, zf), wh, r, verts=8, rot=(0, 0, 90))
    cyl("Deco_Rust", 0.062, 0.3, (0.9, top, zf), m("rust_l"), r, verts=8, rot=(0, 0, 90))
    seg("Foot", (-hx, 0.03, zb), (hx, 0.03, zb), 0.05, 0.05, m("steel_d"), r)

    def back(x, t):
        """Punkt auf der Netzfläche: t 0..1 Dach nach hinten, 1..2 Rückseite nach unten."""
        if t <= 1:
            return (x, top - 0.05 * t - 0.07 * math.sin(math.pi * t), zf * (1 - t))
        k = t - 1
        return (x, (top - 0.05) * (1 - k) + 0.03 * k, zb * k - 0.07 * math.sin(math.pi * k))
    sp = Soup()
    ends = (1.95, 1.95, 1.8, 1.9, 1.55, 1.6, 1.3, 0.8, 0.45)     # wie weit der Faden noch reicht (Riss)
    xs = [-hx + 0.27 * i for i in range(len(ends))]
    rows = (0.33, 0.67, 1.0, 1.16, 1.32, 1.48, 1.64, 1.8)
    for x, e in zip(xs, ends):
        ts = [0.0, 0.5, 1.0, 1.5, 2.0]
        for t0, t1 in zip(ts, ts[1:]):
            if t0 < e:
                sp.strand(back(x, t0), back(x, min(t1, e)), 0.014)
    for t in rows:
        reach = [x for x, e in zip(xs, ends) if e >= t]
        if len(reach) > 1:
            mid = reach[len(reach) // 2]
            p, q = back(mid, t), back(reach[-1] + 0.08, t)
            sp.strand(back(reach[0], t), p, 0.014)
            sp.strand(p, (q[0], q[1] - 0.07, q[2]), 0.014)
    # Fetzen rechts an der Latte
    for i, ln in enumerate((0.55, 0.8, 0.5, 0.3)):
        x = hx - 0.1 - i * 0.24
        sp.strand((x, top, zf), (x - 0.03, top - ln, zf - 0.08), 0.014)
    sp.strand((hx - 0.1, top - 0.28, zf - 0.04), (hx - 0.84, top - 0.25, zf - 0.04), 0.014)
    sp.done("Net", [s("net")], r)
    blob("Ball", (0.13, 0.1, 0.13), (0.7, 0.085, -0.2), [m("grey"), m("white"), m("white")], r, seed=4, subdiv=2, jit=0.03)
    patch("Deco_Mud", 0.42, (0.1, 0, 0.2), s("earth"), r, n=8, seed=5, h=0.012)
    weeds(r, ((-2.36, 0.58), (2.36, 0.55), (-1.0, -0.62), (1.5, -0.62)), seed=2, h=0.24, spread=0.06)
    for x in (-hx, hx):
        col("Post", (0.14, 2.1, 0.14), (x, 1.05, zf), r)


def Barrier_Pole(r):
    """Schlagbaum: Drehsäule mit Gegengewicht, rot-weißer Baum mit Knick, Auflagegabel, Halt-Scheibe."""
    red, wh = m("redc"), m("white")
    box("Foot", (0.52, 0.12, 0.48), (-1.7, 0.06, 0), m("conc"), r, bevel=0.025)
    box("Housing", (0.3, 0.78, 0.3), (-1.7, 0.5, 0), m("yel_d"), r, bevel=0.025)
    box("Deco_Panel", (0.2, 0.3, 0.02), (-1.7, 0.55, 0.155), m("steel_d"), r, bevel=0)
    box("Deco_Rust", (0.31, 0.08, 0.31), (-1.7, 0.16, 0), m("rust"), r, bevel=0)
    for z in (-0.1, 0.1):
        box("Cheek", (0.22, 0.28, 0.035), (-1.7, 0.96, z), m("steel_d"), r, bevel=0)
    cyl("Pivot", 0.04, 0.3, (-1.7, 0.99, 0), m("iron"), r, verts=6, rot=(90, 0, 0))
    box("Weight", (0.3, 0.26, 0.24), (-2.13, 0.95, 0), m("iron"), r, bevel=0.025)
    box("Arm", (0.62, 0.09, 0.09), (-1.75, 0.99, 0), m("steel"), r, bevel=0)
    # Baum: Abschnitte wechseln, die letzten zwei hängen nach einem Knick
    x0, step = -1.47, 0.46
    for i in range(6):
        box("Boom", (step, 0.11, 0.11), (x0 + step * (i + 0.5), 0.99, 0), red if i % 2 == 0 else wh, r, bevel=0)
    g = grp("Boom_Bent", r, (x0 + step * 6, 0.99, 0), rot=(0, 3, -5))
    for i in range(2):
        box("Boom", (step, 0.11, 0.11), (step * (i + 0.5) - 0.01, 0, 0), red if i % 2 == 0 else wh, g, bevel=0)
    box("Boom_End", (0.05, 0.13, 0.13), (step * 2, 0, 0), m("iron"), g, bevel=0)
    # Auflage
    box("Rest_Foot", (0.34, 0.1, 0.34), (2.0, 0.05, 0), m("conc"), r, bevel=0.02)
    box("Rest", (0.09, 0.8, 0.09), (2.0, 0.46, 0), m("steel_d"), r, bevel=0)
    for z in (-0.1, 0.1):
        box("Rest_Fork", (0.08, 0.2, 0.03), (2.0, 0.93, z), m("steel_d"), r, bevel=0)
    # Scheibe am Baum
    g = grp("Sign", r, (0.2, 0.83, 0.085), rot=(0, 0, 6))
    cyl("Disc", 0.21, 0.025, (0, 0, 0), wh, g, verts=10, rot=(90, 0, 0))
    cyl("Deco_Disc", 0.175, 0.025, (0, 0, 0.014), red, g, verts=10, rot=(90, 0, 0))
    box("Deco_Bar", (0.25, 0.06, 0.02), (0, 0, 0.035), wh, g, bevel=0)
    # Kette hängt durch
    sp = Soup()
    pts = [(-0.9, 0.94, 0), (-0.5, 0.62, 0.02), (0.0, 0.5, 0.0), (0.6, 0.6, -0.02), (1.2, 0.92, 0)]
    for a, b in zip(pts, pts[1:]):
        sp.strand(a, b, 0.016)
    sp.done("Chain", [m("iron")], r)
    weeds(r, ((-1.4, 0.19), (-1.98, -0.18), (2.2, 0.17)), seed=8, h=0.24, spread=0.05)
    col("Housing", (0.8, 1.1, 0.45), (-1.9, 0.55, 0), r)
    col("Boom", (3.8, 1.05, 0.2), (0.4, 0.525, 0), r)


def Workbench(r):
    """Werkbank: dicke Bohlen, Lochwand mit Werkzeug, Schraubstock, Werkzeugkasten, unten Kiste und Farbeimer."""
    tones = [m("wood"), m("woodl"), m("woodm")]
    for i, z in enumerate((-0.255, 0.0, 0.255)):
        box("Top", (2.0 - (0.05 if i == 1 else 0), 0.075, 0.25), (0, 0.84, z), tones[i], r, bevel=0.012 if i == 2 else 0)
    for x in (-0.86, 0.86):
        for z in (-0.28, 0.28):
            box("Leg", (0.1, 0.8, 0.1), (x, 0.4, z), m("woodd"), r, bevel=0)
    box("Apron", (1.7, 0.11, 0.04), (0, 0.74, 0.31), m("woodd"), r, bevel=0)
    box("Under", (1.74, 0.04, 0.56), (0, 0.2, 0), m("woodm"), r, bevel=0)
    # Lochwand
    box("Board", (1.92, 0.38, 0.04), (0, 1.0, -0.375), m("fgreen"), r, bevel=0)
    z = -0.34
    g = grp("Saw", r, (-0.62, 1.05, z), rot=(0, 0, -6))
    prism("Saw_Blade", [(-0.2, 0.05), (-0.2, -0.05), (0.2, -0.02), (0.2, 0.05)], 0.01, (0, 0, 0), m("steel"), g, rot_y=90)
    box("Saw_Grip", (0.1, 0.13, 0.035), (-0.24, 0, 0), m("redc"), g, bevel=0)
    for i, x in enumerate((-0.2, -0.08, 0.04)):
        box("Driver", (0.02, 0.15, 0.02), (x, 1.0, z), m("steel"), r, bevel=0)
        box("Driver_Grip", (0.045, 0.1, 0.045), (x, 1.11, z), m(("yel", "redc", "blue")[i]), r, bevel=0)
    box("Wrench", (0.045, 0.24, 0.02), (0.24, 1.04, z), m("steel"), r, bevel=0, rot=(0, 0, 12))
    box("Wrench", (0.1, 0.06, 0.025), (0.215, 1.16, z), m("steel"), r, bevel=0, rot=(0, 0, 12))
    box("Deco_Gap", (0.05, 0.26, 0.012), (0.42, 1.04, -0.352), m("olive_l"), r, bevel=0)
    # Schraubstock vorne links
    box("Vise", (0.16, 0.14, 0.16), (-0.7, 0.95, 0.2), m("blue_d"), r, bevel=0)
    box("Vise_Jaw", (0.2, 0.1, 0.05), (-0.7, 1.03, 0.16), m("steel"), r, bevel=0)
    box("Vise_Jaw", (0.2, 0.1, 0.05), (-0.7, 1.03, 0.27), m("steel"), r, bevel=0)
    cyl("Vise_Screw", 0.02, 0.16, (-0.7, 0.95, 0.33), m("steel_d"), r, verts=5, rot=(90, 0, 0))
    # auf der Platte: Kasten, Hammer, Brett mit Spänen
    g = grp("Toolbox", r, (0.62, 0.878, -0.08), rot_y=-12)
    box("Toolbox", (0.42, 0.17, 0.2), (0, 0.085, 0), m("red"), g, bevel=0.015)
    box("Toolbox_Lid", (0.44, 0.04, 0.22), (0, 0.18, 0), m("red_d"), g, bevel=0)
    box("Toolbox_Grip", (0.2, 0.05, 0.03), (0, 0.225, 0), m("iron"), g, bevel=0)
    g = grp("Hammer", r, (0.05, 0.895, 0.16), rot_y=28)
    box("Hammer_Shaft", (0.32, 0.03, 0.035), (0, 0, 0), m("woodp"), g, bevel=0)
    box("Hammer_Head", (0.06, 0.055, 0.15), (0.16, 0.012, 0), m("iron"), g, bevel=0)
    box("Work", (0.55, 0.035, 0.13), (-0.22, 0.895, -0.12), m("woodp"), r, bevel=0, rot_y=-7)
    patch("Deco_Oil", 0.13, (0.42, 0.872, 0.24), m("oil"), r, n=7, seed=3, h=0.01)
    # unten
    box("Crate", (0.5, 0.26, 0.4), (-0.45, 0.35, 0), m("woodl"), r, bevel=0)
    box("Crate_In", (0.42, 0.01, 0.32), (-0.45, 0.482, 0), m("woodd"), r, bevel=0)
    cyl("Bucket", 0.12, 0.24, (0.3, 0.34, 0.04), m("beige"), r, verts=8, r2=0.135)
    cyl("Bucket_In", 0.115, 0.01, (0.3, 0.463, 0.04), m("teal"), r, verts=8)
    col("Workbench", (2.0, 1.2, 0.8), (0, 0.6, 0), r)


def Coop(r):
    """Hühnerstall auf Beinen: Bretterhaus mit Satteldach, Luke mit Leiterbrett vorne, Legekasten rechts."""
    cx, cz = -0.16, -0.16
    tones = [m("redc"), m("red_d")]
    prism("House", [(-0.42, 0.36), (0.42, 0.36), (0.42, 1.0), (0.0, 1.36), (-0.42, 1.0)], 0.58, (cx, 0, cz), tones, r,
          bevel=0.015, tone=lambda f: 1 if abs(f.normal.x) > 0.5 else 0)
    for x in (-0.52, 0.52):
        for z in (-0.36, 0.36):
            box("Leg", (0.09, 0.4, 0.09), (cx + x, 0.2, cz + z), m("woodd"), r, bevel=0)
            box("Trim", (0.07, 0.68, 0.07), (cx + x * 1.1, 0.68, cz + z * 1.14), m("white"), r, bevel=0)
    # Dach
    for q, k in ((1, 0), (-1, 1)):
        g = grp("Roof", r, (cx, 1.43, cz), rot=(q * 40.6, 0, 0))
        for i in range(3):
            box("Roof", (0.47, 0.045, 0.66), (-0.46 + i * 0.46, 0.0, q * 0.32), [m("grey"), m("steel_d")][(i + k) % 2], g,
                bevel=0, rot=(0, 1.5 if i == 2 and k == 0 else 0, 0))
    box("Ridge", (1.42, 0.06, 0.11), (cx, 1.45, cz), m("iron"), r, bevel=0)
    # Front: Luke mit hochgezogenem Schieber, Drahtfenster
    zf = cz + 0.42
    box("Deco_Hatch", (0.3, 0.38, 0.03), (cx - 0.22, 0.58, zf), m("soot"), r, bevel=0)
    box("Slider", (0.34, 0.16, 0.03), (cx - 0.22, 0.86, zf + 0.02), m("woodl"), r, bevel=0)
    for x in (-0.18, 0.18):
        box("Slider_Rail", (0.04, 0.56, 0.045), (cx - 0.22 + x, 0.67, zf + 0.015), m("white"), r, bevel=0)
    box("Deco_Window", (0.36, 0.28, 0.03), (cx + 0.26, 0.72, zf), m("soot"), r, bevel=0)
    sp = Soup()
    for i in range(5):
        x = cx + 0.1 + i * 0.08
        sp.strand((x, 0.58, zf + 0.022), (x, 0.86, zf + 0.022), 0.008)
    for y in (0.65, 0.72, 0.79):
        sp.strand((cx + 0.08, y, zf + 0.022), (cx + 0.44, y, zf + 0.022), 0.008)
    sp.done("Wire", [m("beige")], r)
    box("Sill", (0.42, 0.045, 0.06), (cx + 0.26, 0.56, zf + 0.02), m("white"), r, bevel=0)
    # Leiterbrett
    a, b = (cx - 0.22, 0.39, zf + 0.01), (cx - 0.22, 0.02, 0.68)
    seg("Ramp", a, b, 0.24, 0.035, m("woodd"), r)
    for i in range(4):
        t = 0.2 + i * 0.2
        y, z = a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t
        box("Cleat", (0.24, 0.03, 0.03), (a[0], y + 0.025, z + 0.02), m("woodp"), r, bevel=0, rot=(42, 0, 0))
    # Legekasten
    box("Nest", (0.36, 0.28, 0.6), (0.6, 0.56, cz), m("red_d"), r, bevel=0)
    box("Nest_Lid", (0.46, 0.035, 0.68), (0.63, 0.75, cz), m("grey"), r, bevel=0, rot=(0, 0, -20))
    # Boden: Stroh, Napf mit Futter, Ei
    patch("Deco_Straw", 0.3, (0.3, 0, 0.36), m("straw"), r, n=8, seed=5, h=0.025)
    patch("Deco_Straw", 0.42, (cx, 0, cz), m("straw_d"), r, n=8, seed=8, h=0.02)
    cyl("Bowl", 0.11, 0.07, (0.36, 0.05, 0.4), m("steel"), r, verts=8, r2=0.13)
    cyl("Feed", 0.1, 0.01, (0.36, 0.088, 0.4), m("yel"), r, verts=8)
    blob("Egg", (0.032, 0.042, 0.032), (0.12, 0.05, 0.46), m("white"), r, seed=1, subdiv=1, jit=0.0)
    col("Coop", (1.75, 1.5, 0.95), (0, 0.75, cz), r)


# ================================================================ Grün (keine Kollision, wenige Materialien)

def Reed_Clump(r):
    """Schilf: aufrechte Halme mit Knick, dazwischen Rohrkolben."""
    rng = random.Random(14)
    sp = Soup()
    n = 26
    for i in range(n):
        a = i * 2.39996
        k = math.sqrt((i + 0.5) / n)
        bx, bz = math.cos(a) * 0.36 * k, math.sin(a) * 0.36 * k
        lean = 0.62 if k > 0.75 else 0.5 * k
        h = (1.25 - 0.55 * k * k) * rng.uniform(0.85, 1.0)
        tip = (math.cos(a) * lean, h * (0.86 if k > 0.75 else 1.0), math.sin(a) * lean)
        mid = (bx + (tip[0] - bx) * 0.38, h * 0.68, bz + (tip[2] - bz) * 0.38)
        sp.blade((bx, 0, bz), tip, 0.03, i % 3, mid=mid, yaw=a)
    for i, (x, z, h) in enumerate(((0.02, 0.04, 1.3), (-0.2, 0.1, 1.12), (0.2, -0.08, 1.18), (0.07, -0.26, 1.02),
                                   (-0.1, -0.16, 1.22), (0.18, 0.24, 1.05), (-0.3, -0.12, 0.92))):
        tx, tz = x * 1.45, z * 1.45
        sp.blade((x, 0, z), (tx, h, tz), 0.014, 1)
        cyl("Cattail", 0.036, 0.2, (x + (tx - x) * 0.82, h * 0.82, z + (tz - z) * 0.82), s("cattail"), r, verts=5,
            r2=0.03)
    sp.done("Reeds", [s("reed"), s("reed_d"), s("dry")], r)


def Grass_Tuft(r):
    """Hohes Gras: 20 Halme, außen flach, innen steil."""
    rng = random.Random(3)
    sp = Soup()
    for i in range(20):
        a = i * 2.39996
        if i < 11:
            a = 2 * math.pi * i / 11 + rng.uniform(-0.12, 0.12)
            reach, h, b = rng.uniform(0.31, 0.355), rng.uniform(0.2, 0.31), 0.1
        else:
            reach, h, b = rng.uniform(0.05, 0.19), rng.uniform(0.35, 0.45), 0.05
        sp.blade((math.cos(a) * b, 0, math.sin(a) * b), (math.cos(a) * reach, h, math.sin(a) * reach), 0.034,
                 0 if i % 3 else 1, yaw=a)
    sp.done("Grass", [s("grass"), s("grass_l")], r)


def Flower_Patch(r):
    """Wilde Blumen: niedrige Blätter, neun Blüten in zwei Farben."""
    rng = random.Random(9)
    sp = Soup()
    for i in range(16):
        a = 2 * math.pi * i / 16 + rng.uniform(-0.1, 0.1)
        b, reach = (0.22, rng.uniform(0.45, 0.48)) if i % 2 else (0.06, rng.uniform(0.22, 0.32))
        sp.blade((math.cos(a) * b, 0, math.sin(a) * b), (math.cos(a) * reach, rng.uniform(0.1, 0.2), math.sin(a) * reach),
                 0.045, 0, yaw=a)
    for i in range(9):
        a, k = i * 2.39996, 0.36 * math.sqrt((i + 0.3) / 9)
        x, z, h = math.cos(a) * k, math.sin(a) * k, rng.uniform(0.22, 0.32)
        sp.blade((x * 0.8, 0, z * 0.8), (x, h + 0.01, z), 0.014, 0)
        fan(sp, (x, h, z), 0.072 if i % 3 else 0.06, 1 if i % 3 else 2, up=0.03)
    sp.done("Flowers", [s("grass"), s("petal_w"), s("petal_y")], r)


def Crop_Row(r):
    """Feldreihe: Erdwall mit Rübenpflanzen, eine ist vertrocknet."""
    rng = random.Random(21)
    sp = Soup()
    n = 6
    pts = []
    for i in range(n + 1):
        x = -1.48 + 2.96 * i / n
        e = 0.55 if i in (0, n) else 1.0
        pts += [(x, 0, -0.3 * rng.uniform(0.9, 1.0)), (x, 0.12 * e * rng.uniform(0.8, 1.1), rng.uniform(-0.03, 0.03)),
                (x, 0, 0.3 * rng.uniform(0.9, 1.0))]
    faces = [(3 * i + k, 3 * i + k + 1, 3 * i + k + 4, 3 * i + k + 3) for i in range(n) for k in (0, 1)]
    sp.piece(pts, faces + [(0, 1, 2), (3 * n, 3 * n + 1, 3 * n + 2)], 0, (0, -0.5, 0))
    count = 7
    for p in range(count):
        x = -1.23 + 2.46 * p / (count - 1) + rng.uniform(-0.03, 0.03)
        dead = p == 4
        k = 3 if dead else (5 if p in (1, 3, 5, 6) else 4)
        turn = rng.uniform(0, 6.28)
        for i in range(k):
            a = turn + 2 * math.pi * i / k
            reach = 0.27 * rng.uniform(0.85, 1.0)
            h = 0.2 if dead else rng.uniform(0.38, 0.6)
            sp.leaf((x, 0.08, 0), (x + math.cos(a) * reach, h, math.sin(a) * reach), 0.075, 0.05, 3 if dead else 1 + i % 2)
    sp.done("Crops", [s("earth"), s("crop"), s("crop_l"), s("dry")], r)


PROPS = {f.__name__: f for f in (Grave_Stone, Grave_Cross, Picnic_Set, Shelf_Fallen, Luggage_Pile, Greenhouse_Broken,
                                 Hunting_Stand, Goal_Post, Barrier_Pole, Workbench, Coop, Reed_Clump, Grass_Tuft,
                                 Flower_Patch, Crop_Row)}
ADD_TO = {k: "make_suburbs_life" for k in PROPS}
# Standard 600; die großen Teile 1200; Grün hart begrenzt, weil es in Mengen steht
BUDGET = {"Greenhouse_Broken": 1200, "Hunting_Stand": 1200, "Goal_Post": 1200, "Grass_Tuft": 60, "Flower_Patch": 120,
          "Crop_Row": 150}
