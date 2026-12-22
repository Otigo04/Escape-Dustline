"""Weltkarte von Haldenmark: rendert das Diorama für die Raid-Auswahl (Scripts/UI/Hub/Windows/RaidWindow.cs).

    DUSTLINE_ROOT=<projekt> blender -b --factory-startup -P tools/blender/make_world_map.py -- [--samples 96] [--half] [--out x.png]

Schreibt das rohe Bild (Standard: <temp>/world_map_raw.png) und daneben world_map_pins.json: für jeden Ort die Stelle im Bild
(u von links, v von oben, 0..1). Danach macht tools/textures/world_map_finish.py daraus Resources/UI/world_map.png.
Die Pins stehen als Pin (u, v) in Scripts/Raid/RaidMaps.cs; beim Verschieben eines
Orts in SITES beide Zahlen aus der json übernehmen.

Orte und Straßen sind in Bildpunkten der Oberfläche angegeben (1521 x 856, Ursprung oben links), nicht in Metern: so sieht
man sofort, ob Schilder Platz haben. G() rechnet auf den Boden um. Häuser, Bäume, Züge usw. sind die FBX des Spiels.
Norden (Blender +Y) ist oben, die Kamera schaut schräg von Süden.
"""
import json
import math
import os
import random
import sys
import tempfile

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.environ.get("DUSTLINE_ROOT") or os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp  # noqa: E402

ARGV = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def opt(name, default):
    return ARGV[ARGV.index(name) + 1] if name in ARGV else default


OUT = opt("--out", os.path.join(tempfile.gettempdir(), "world_map_raw.png"))
SAMPLES = int(opt("--samples", "96"))
RNG = random.Random(7)

UI_W, UI_H = 1521.0, 856.0
WORLD_W = 262.0                      # Meter über die Bildbreite
PITCH = math.radians(52)             # Neigung der Kamera über dem Horizont
UPM = WORLD_W / UI_W

SITES = {
    "camp": (128, 770), "valeria": (138, 580), "suburbs": (388, 632), "fields": (376, 806),
    "industrial": (618, 782), "depot": (628, 598), "quarry": (872, 776), "harbor": (872, 582),
    "oldtown": (632, 412), "forest": (388, 440), "mine": (142, 392), "checkpoint": (318, 236), "signal": (800, 246),
}


def G(px, py):
    """Bildpunkt der Oberfläche -> Bodenpunkt (x, y) in Metern."""
    return Vector(((px - UI_W / 2) * UPM, (UI_H / 2 - py) * UPM / math.sin(PITCH)))


C = {k: G(*v) for k, v in SITES.items()}

RIVER = [G(*p) for p in [(1010, -80), (985, 60), (1010, 170), (965, 290), (985, 400), (945, 500), (975, 590), (1010, 680), (1075, 760), (1090, 900), (1100, 980)]]
RIVER_W = 7.5
# der Grenzstreifen, nach dem das Spiel heißt
DUST = [G(*p) for p in [(262, 960), (258, 800), (268, 690), (246, 560), (262, 450), (272, 340), (318, 236), (372, 130), (400, 20), (420, -90)]]
DUST_W = 7.0
ROADS = [
    (2.3, "asph", [(-60, 640), (60, 640), (138, 622), (250, 668), (388, 672), (510, 650), (610, 652), (750, 650), (872, 632)]),
    (2.0, "asph", [(388, 672), (440, 735), (520, 800), (618, 828), (720, 830), (790, 818)]),
    (2.0, "asph", [(610, 652), (560, 560), (556, 480), (632, 456), (740, 450), (800, 520), (830, 610), (872, 632)]),
    (1.5, "dirt", [(128, 806), (190, 740), (180, 660), (138, 622)]),
    (1.5, "dirt", [(440, 735), (410, 780), (376, 842), (300, 860), (180, 830), (128, 806)]),
    (1.5, "dirt", [(388, 672), (320, 560), (330, 490), (388, 478), (480, 490), (556, 480)]),
    (1.4, "dirt", [(138, 622), (60, 540), (70, 450), (142, 428), (230, 440), (330, 490)]),
    (1.6, "asph", [(142, 428), (190, 330), (250, 280), (318, 268), (420, 270), (520, 330), (556, 400), (556, 480)]),
    (1.4, "dirt", [(520, 330), (610, 300), (690, 318), (742, 296), (770, 262)]),
]
RAIL = [(912, 520), (905, 600), (868, 662), (780, 686), (700, 668), (628, 622), (520, 600), (470, 560), (470, 510), (505, 380), (560, 300), (600, 180), (590, 40), (600, -60)]


# ---------------------------------------------------------------- Farben und Flächen
MATS = {}
PAL = dict(
    brick="#8A4F3B", brick_d="#6B3D2F", conc="#9C978C", conc_d="#7A766D", steel="#7D8790", steel_d="#565D66", rust="#9A5732",
    rust_d="#6E3F29", roof="#5C666E", roof_l="#76828A", glass="#F2C873", glass_d="#3A4650", wood="#6E4B2F", wood_d="#4A3424",
    white="#D9D2C0", red="#B2483A", yellow="#D69B38", asph="#5D5C5B", dirt="#A9845A", line="#D8CFB4", rail="#4B4744", sleeper="#5F4936",
    ballast="#8A8073", wheat="#D3AE5A", wheat_d="#B98F43", soil="#7F6143", green="#7E8B49", water="#3F7380", water_l="#6E9EA2",
    foam="#A9C4BE", canvas="#A89568", smoke="#E4DACA", smoke_d="#A9A29A", snow="#E9E2D2", snowfall="#E6EAEC", blue="#4C7391", coal="#3F3C3A", dust="#DCC594",
    crack="#B0935F", stone="#8E8371", plaster="#CDB88F", tile="#8A4B38", black="#2E2C2C", glow="#FFB45A",
)


def mat(name):
    if name not in MATS:
        m = lp.mat("WM_" + name, PAL[name], 0.9)
        if name in ("glass", "glow"):
            n = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            n.inputs["Emission Color"].default_value = lp.hex_color(PAL[name])
            n.inputs["Emission Strength"].default_value = 0.7 if name == "glass" else 3.0
        if name == "water":
            n = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            n.inputs["Roughness"].default_value = 0.25
        MATS[name] = m
    return MATS[name]


class Part:
    """Sammelt einfache Körper in einem Mesh. Lokale Koordinaten, place() setzt es auf den Boden."""

    def __init__(self):
        self.v, self.f, self.m, self.names = [], [], [], []

    def add(self, verts, faces, color):
        if color not in self.names:
            self.names.append(color)
        k, base = self.names.index(color), len(self.v)
        self.v += [tuple(p) for p in verts]
        self.f += [[base + i for i in f] for f in faces]
        self.m += [k] * len(faces)

    def box(self, c, s, color, rz=0.0, taper=1.0):
        """c = Mitte der Grundfläche."""
        r = Matrix.Rotation(math.radians(rz), 3, "Z")
        pts = []
        for z, t in ((0, 1.0), (s[2], taper)):
            for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                pts.append(Vector(c) + r @ Vector((sx * s[0] / 2 * t, sy * s[1] / 2 * t, z)))
        self.add(pts, [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], color)

    def cyl(self, c, r, h, color, r2=None, n=10):
        r2 = r if r2 is None else r2
        a = [2 * math.pi * i / n for i in range(n)]
        pts = [(c[0] + math.cos(t) * r, c[1] + math.sin(t) * r, c[2]) for t in a]
        pts += [(c[0] + math.cos(t) * r2, c[1] + math.sin(t) * r2, c[2] + h) for t in a]
        faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n, 2 * n))]
        self.add(pts, faces, color)

    def beam(self, p, q, w, color):
        p, q = Vector(p), Vector(q)
        d = (q - p).normalized()
        side = d.cross(Vector((0, 0, 1)))
        side = side.normalized() if side.length > 0.01 else Vector((1, 0, 0))
        up = side.cross(d).normalized()
        o = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        pts = [e + side * a * w / 2 + up * b * w / 2 for e in (p, q) for a, b in o]
        self.add(pts, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], color)

    def prism(self, c, s, color, rz=0.0, ridge=0.0):
        """Dach: First entlang x, ridge verschiebt ihn in y (Sheddach)."""
        r = Matrix.Rotation(math.radians(rz), 3, "Z")
        x, y, h = s[0] / 2, s[1] / 2, s[2]
        pts = [Vector(c) + r @ Vector(p) for p in [(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0), (-x, ridge * y, h), (x, ridge * y, h)]]
        self.add(pts, [(0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4)], color)

    def place(self, xy, rot=0.0, scale=1.0, z=None, name="part"):
        me = bpy.data.meshes.new(name)
        me.from_pydata(self.v, [], self.f)
        for n in self.names:
            me.materials.append(mat(n))
        me.polygons.foreach_set("material_index", self.m)
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(o)
        o.location = (xy[0], xy[1], ground(xy) if z is None else z)
        o.rotation_euler = (0, 0, math.radians(rot))
        o.scale = (scale,) * 3
        return o


# ---------------------------------------------------------------- Modelle des Spiels
_lib = {}


def model(key):
    """FBX einmal laden und zu einem Mesh verschmelzen."""
    if key in _lib:
        return _lib[key]
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(PROJ, "Assets/_Project/Art/Models", key + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    bm, slots = bmesh.new(), []
    for o in new:
        if o.type != "MESH" or o.name.startswith("COL_"):  # Kollisionskörper
            continue
        me = o.data.copy()
        me.transform(o.matrix_world)
        remap = []
        for s in o.data.materials:
            if s not in slots:
                slots.append(s)
            remap.append(slots.index(s))
        for p in me.polygons:
            p.material_index = remap[p.material_index] if remap else 0
        bm.from_mesh(me)
    out = bpy.data.meshes.new(key)
    bm.to_mesh(out)
    bm.free()
    for s in slots:
        out.materials.append(s)
        # die Industriefarben sind für graues Licht gemischt, in der Sonne der Karte wären sie fast schwarz
        if s is not None and s.name.startswith("Mat_Ind") and not s.get("lit"):
            for n in s.node_tree.nodes:
                if n.type == "BSDF_PRINCIPLED":
                    c = n.inputs["Base Color"].default_value
                    n.inputs["Base Color"].default_value = [min(0.8, v * 2.3 + 0.012) for v in c[:3]] + [1]
            s["lit"] = True
    for p in out.polygons:
        p.use_smooth = False
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    _lib[key] = out
    return out


def put(key, xy, rot=0.0, scale=1.0, dz=0.0):
    o = bpy.data.objects.new(key, model(key))
    bpy.context.collection.objects.link(o)
    o.location = (xy[0], xy[1], ground(xy) + dz)
    o.rotation_euler = (0, 0, math.radians(rot))
    o.scale = (scale,) * 3
    return o


# ---------------------------------------------------------------- Gelände
def smooth(points, step=1.0):
    """Catmull-Rom durch die Punkte, gleichmäßig abgetastet."""
    pts = [Vector(p) for p in points]
    pts = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    out = []
    for i in range(1, len(pts) - 2):
        a, b, c, d = pts[i - 1:i + 3]
        n = max(2, int((c - b).length / step))
        for k in range(n):
            t = k / n
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(pts[-2])
    return out


class Line:
    """Schneller Abstand zu einer Linie über ein Raster."""

    def __init__(self, pts, reach):
        self.reach, self.cells = reach, {}
        for p in pts:
            cx, cy = int(p.x // reach), int(p.y // reach)
            for i in (-1, 0, 1):
                for j in (-1, 0, 1):
                    self.cells.setdefault((cx + i, cy + j), []).append(p)

    def dist(self, x, y):
        best = self.reach
        for p in self.cells.get((int(x // self.reach), int(y // self.reach)), ()):
            best = min(best, math.hypot(p.x - x, p.y - y))
        return best


river_pts = smooth(RIVER)
dust_pts = smooth(DUST)
road_pts = [(w, kind, smooth([G(*p) for p in pts])) for w, kind, pts in ROADS]
rail_pts = smooth([G(*p) for p in RAIL])
river_l, dust_l = Line(river_pts, 26), Line(dust_pts, 16)
road_l = Line([p for _, _, pts in road_pts for p in pts] + rail_pts, 9)

FLAT = {"camp": 15, "valeria": 18, "suburbs": 20, "fields": 19, "industrial": 21, "depot": 19, "quarry": 6, "harbor": 13, "oldtown": 21,
        "forest": 8, "mine": 11, "checkpoint": 14, "signal": 3}
PIT = C["quarry"] + Vector((1.5, -0.5))
MINE_HILL = C["mine"] + Vector((-3, 17))
PEAK = C["signal"] + Vector((0, 0.5))
# Blackpine liegt auf einer kalten Hochfläche unter dem Gebirge: dort bleibt der Schnee
RISE, RISE_H = C["forest"] + Vector((0, 4)), 12.0


def rise(x, y):
    """1 mitten auf der Hochfläche, 0 am Fuß."""
    d = math.hypot((x - RISE.x) * 0.92, (y - RISE.y) * 1.05) * (1 + 0.12 * noise.noise(Vector((x / 8, y / 8, 12.0))))
    return (1 - step(13, 26, d)) * step(1.5, 7, road_l.dist(x, y)) * step(8, 15, dust_l.dist(x, y))


def step(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def fbm(x, y, s, seed=0.0):
    return noise.fractal(Vector((x / s + seed, y / s - seed, seed)), 1.0, 2.0, 4)


def height(x, y):
    p = Vector((x, y))
    calm = 1.0
    for k, r in FLAT.items():
        d = math.hypot(x - C[k].x, (y - C[k].y))
        calm = min(calm, step(r * 0.75, r * 1.5, d))
    calm *= 0.12 + 0.88 * step(2.5, 9, road_l.dist(x, y))
    calm *= 0.25 + 0.75 * step(4, 15, dust_l.dist(x, y))
    z = max(0.0, fbm(x, y, 34) * 5.0 + 1.6) * calm
    # Gebirge am oberen Rand
    top = G(0, 215).y
    m = step(top, top + 62, y + fbm(x, y, 40, 3.0) * 12) * step(4, 24, dust_l.dist(x, y) + 2) * step(6, 25, river_l.dist(x, y)) * (0.1 + 0.9 * step(2.5, 9, road_l.dist(x, y)))
    z += m * (13 + 17 * abs(noise.noise(Vector((x / 21, y / 21, 5.0)))) + 5 * fbm(x, y, 12, 9.0))
    # Berg der Funkstation, oben abgeflacht
    d = math.hypot(x - PEAK.x, (y - PEAK.y) * 1.1) * (1 + 0.16 * noise.noise(Vector((x / 7, y / 7, 1.0))))
    z = max(z, 17.0 * (1 - step(4.5, 25, d)))
    z = max(z, RISE_H * rise(x, y) * (0.94 + 0.12 * noise.noise(Vector((x / 6, y / 6, 13.0)))))
    # Hügel mit dem Stollen
    d = math.hypot(x - MINE_HILL.x, (y - MINE_HILL.y) * 1.3) * (1 + 0.18 * noise.noise(Vector((x / 8, y / 8, 2.0))))
    z = max(z, 15.0 * (1 - step(3, 19, d)))
    # Tagebau: Stufen nach unten, mit einem Wall drumherum
    d = math.hypot((x - PIT.x) * 0.84, (y - PIT.y) * 1.12) * (1 + 0.1 * noise.noise(Vector((x / 9, y / 9, 3.0))))
    if d < 13:
        z = -2.4 * min(4, int((13 - d) / 2.3) + 1)
    elif d < 17:
        z += 1.3 * (1 - abs(d - 15) / 2)
    # Flussbett
    d = river_l.dist(x, y)
    z = z * step(RIVER_W * 0.6, RIVER_W * 2.2, d) - 3.4 * (1 - step(RIVER_W * 0.62, RIVER_W * 1.05, d))
    return z


TERRAIN = {}


def ground(xy, default=0.0):
    hit = TERRAIN["bvh"].ray_cast(Vector((xy[0], xy[1], 200)), Vector((0, 0, -1)))
    return hit[0].z if hit[0] is not None else default


def build_terrain():
    cell = 1.75
    x0, x1 = -WORLD_W / 2 - 14, WORLD_W / 2 + 14
    y0, y1 = G(0, UI_H).y - 22, G(0, 0).y + 40
    nx, ny = int((x1 - x0) / cell), int((y1 - y0) / cell)
    verts, faces = [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x = x0 + i * cell + (0.5 * cell if j % 2 else 0) + RNG.uniform(-0.3, 0.3) * cell
            y = y0 + j * cell + RNG.uniform(-0.3, 0.3) * cell
            verts.append((x, y, height(x, y)))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            b, c, d = a + 1, a + nx + 1, a + nx + 2
            faces += [(a, b, d), (a, d, c)] if j % 2 else [(a, b, c), (b, d, c)]
    me = bpy.data.meshes.new("terrain")
    me.from_pydata(verts, [], faces)
    TERRAIN["bvh"] = BVHTree.FromPolygons([Vector(v) for v in verts], faces)

    tones = dict(sand="#BB9C6A", sand2="#B49563", sand3="#C1A370", grass="#8F9053", grass2="#83884C", grass3="#979556", rock="#96836A", rock2="#7F6F5B",
                 rock3="#A8957A", high="#C9BBA0", bank="#CDB485", dust="#E0CB9E", dust2="#D5BD8B", pit="#B79A72", pit2="#9F835F", soot="#8B7B66", soot2="#7C6E5C",
                 pave="#A09480", pave2="#948975", snow="#E4E6E6", snow2="#D3DADF", frost="#B9B7A6")
    order = list(tones)
    for k in order:
        me.materials.append(lp.mat("WM_t_" + k, tones[k], 0.95))
    idx = {k: i for i, k in enumerate(order)}
    for p in me.polygons:
        c, n = p.center, p.normal
        r = RNG.random()
        g = fbm(c.x, c.y, 30, 11.0) + RNG.uniform(-0.10, 0.10)
        if g > 0.12:
            k = "grass2" if g > 0.38 else ("grass" if r < 0.7 else "grass3")
        else:
            k = "sand" if r < 0.55 else ("sand2" if r < 0.8 or g < -0.3 else "sand3")
        dw = dust_l.dist(c.x, c.y)
        if dw < DUST_W * (1 + 0.35 * noise.noise(Vector((c.x / 6, c.y / 6, 8)))):
            k = "dust" if r < 0.7 else "dust2"
        elif dw < DUST_W * 1.7 and r < 0.6:
            k = "sand3"
        di = (Vector((c.x, c.y)) - C["industrial"]).length
        if di < 20 + 4 * noise.noise(Vector((c.x / 5, c.y / 5, 4))):
            k = "soot" if r < 0.6 else "soot2"
        for s, rad in (("oldtown", 21), ("depot", 15), ("harbor", 12)):
            if (Vector((c.x, c.y)) - C[s]).length < rad + 3 * noise.noise(Vector((c.x / 5, c.y / 5, 6))):
                k = "pave" if r < 0.6 else "pave2"
        if n.z < 0.80:
            k = "rock" if r < 0.45 else ("rock2" if r < 0.75 else "rock3")
        if c.z > 19 and n.z > 0.62:
            k = "high" if r < 0.7 else "rock3"
        up = rise(c.x, c.y)
        if up > 0.45 and n.z > 0.62:
            k = "snow" if r < 0.7 else "snow2"
        elif up > 0.12 and r < 0.6:
            k = "frost"
        dr = river_l.dist(c.x, c.y)
        if dr < RIVER_W * 1.35 and n.z > 0.7:
            k = "bank"
        dq = math.hypot((c.x - PIT.x) * 0.84, (c.y - PIT.y) * 1.12)
        if dq < 16:
            k = "pit" if n.z > 0.85 else "pit2"
        p.material_index = idx[k]
    o = bpy.data.objects.new("terrain", me)
    bpy.context.collection.objects.link(o)


def ribbon(pts, width, color, lift=0.16, dashes=None, off=0.0):
    """Band auf dem Gelände. dashes = (an, aus) in Metern für Striche."""
    part_v, part_f = [], []
    t = 0.0
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        seg = (b - a).length
        t += seg
        if seg < 1e-4 or (dashes and t % sum(dashes) > dashes[0]):
            continue
        quad = []
        for q, prev, nxt in ((a, pts[max(0, i - 1)], b), (b, a, pts[min(len(pts) - 1, i + 2)])):
            d = (nxt - prev).normalized()
            side = Vector((-d.y, d.x))
            m = q + side * off
            z = max(ground(m + side * k * width / 2) for k in (-1, -0.5, 0, 0.5, 1)) + lift
            quad += [(m - side * width / 2).to_3d() + Vector((0, 0, z)), (m + side * width / 2).to_3d() + Vector((0, 0, z))]
        n = len(part_v)
        part_v += quad
        part_f.append((n, n + 1, n + 3, n + 2))
    me = bpy.data.meshes.new("ribbon")
    me.from_pydata(part_v, [], part_f)
    me.materials.append(mat(color))
    o = bpy.data.objects.new("ribbon", me)
    bpy.context.collection.objects.link(o)


def build_lines():
    for w, kind, pts in road_pts:
        if kind == "asph":
            ribbon(pts, w + 1.0, "crack", 0.10)
            ribbon(pts, w, "asph", 0.2)
            ribbon(pts, 0.22, "line", 0.27, (2, 2))
        else:
            ribbon(pts, w, "dirt", 0.14)
            ribbon(pts, 0.25, "soil", 0.2, None, w * 0.24)
            ribbon(pts, 0.25, "soil", 0.2, None, -w * 0.24)
    ribbon(rail_pts, 2.4, "ballast", 0.16)
    ribbon(rail_pts, 1.7, "sleeper", 0.24, (1, 1))
    ribbon(rail_pts, 0.2, "rail", 0.36, None, 0.45)
    ribbon(rail_pts, 0.2, "rail", 0.36, None, -0.45)
    # Risse im Grenzstreifen
    for _ in range(46):
        p = RNG.choice(dust_pts) + Vector((RNG.uniform(-5, 5), RNG.uniform(-2, 2)))
        a, line = RNG.uniform(0, 6.3), [p]
        for _ in range(RNG.randint(3, 6)):
            a += RNG.uniform(-0.9, 0.9)
            line.append(line[-1] + Vector((math.cos(a), math.sin(a))) * RNG.uniform(0.8, 1.6))
        ribbon(line, 0.24, "crack", 0.1)
    # Wasser
    ribbon(river_pts, RIVER_W * 2.4, "water", 0)
    w = bpy.context.collection.objects[-1]
    for v in w.data.vertices:
        v.co.z = -1.5
    for off in (-3.2, -0.5, 2.6):
        ribbon(river_pts, 0.3, "water_l", 0, (RNG.randint(3, 6), RNG.randint(5, 9)), off)
        o = bpy.context.collection.objects[-1]
        for v in o.data.vertices:
            v.co.z = -1.44


# ---------------------------------------------------------------- Bauteile
def hall(xy, rot, w, d, h, wall="brick", roof="saw", glow=True):
    p = Part()
    p.box((0, 0, -0.5), (w + 0.5, d + 0.5, 0.9), "conc_d")
    p.box((0, 0, 0), (w, d, h), wall)
    p.box((0, 0, h), (w + 0.4, d + 0.4, 0.35), "conc_d")
    n = max(2, int(w / 2.0))
    rows = max(1, int(h / 2.6))
    for s in (-1, 1):
        for i in range(n):
            for r in range(rows):
                col = "glass" if glow and RNG.random() < 0.35 else "glass_d"
                p.box((-w / 2 + (i + 0.5) * w / n, s * d / 2, 0.9 + r * 2.4), (w / n * 0.6, 0.16, 1.3), col)
        m = max(2, int(d / 2.0))
        for i in range(m):
            for r in range(rows):
                col = "glass" if glow and RNG.random() < 0.35 else "glass_d"
                p.box((s * w / 2, -d / 2 + (i + 0.5) * d / m, 0.9 + r * 2.4), (0.16, d / m * 0.6, 1.3), col)
    if roof == "saw":
        k = max(2, int(d / 2.8))
        for i in range(k):
            y = -d / 2 + (i + 0.5) * d / k
            p.prism((0, y, h + 0.3), (w - 0.4, d / k, 2.0), "roof" if i % 2 else "roof_l", 0, -0.75)
        for _ in range(3):
            i = RNG.randrange(k)
            p.box((RNG.uniform(-w / 3, w / 3), -d / 2 + (i + 0.75) * d / k, h + 1.0), (1.3, 0.8, 0.2), "rust")
    elif roof == "gable":
        p.prism((0, 0, h + 0.3), (w + 0.5, d + 0.7, d * 0.28), "rust" if RNG.random() < 0.5 else "roof")
    else:
        p.box((0, 0, h + 0.35), (w - 0.6, d - 0.6, 0.1), "roof")
        for _ in range(3):
            p.box((RNG.uniform(-w / 3, w / 3), RNG.uniform(-d / 3, d / 3), h + 0.4), (1.1, 1.1, 0.8), "steel")
    p.place(xy, rot, name="hall")


def chimney(xy, h=15.0, r=1.0, smoke=True, stripes=True):
    p = Part()
    p.box((0, 0, 0), (r * 3, r * 3, 1.2), "brick_d")
    p.cyl((0, 0, 1.0), r * 1.15, h, "brick", r * 0.72, 10)
    p.cyl((0, 0, h * 0.9), r * 0.92, 0.5, "conc_d", r * 0.92)
    if stripes:
        p.cyl((0, 0, h * 0.72), r * 0.93, h * 0.09, "white", r * 0.9)
        p.cyl((0, 0, h * 0.99), r * 0.8, 0.5, "white", r * 0.8)
    p.place(xy, name="chimney")
    if smoke:
        puffs(Vector((xy[0], xy[1], ground(xy) + h + 1.4)), r)


def puffs(at, r):
    me = bpy.data.meshes.get("puff")
    if me is None:
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
        me = bpy.data.meshes.new("puff")
        bm.to_mesh(me)
        bm.free()
        m = mat("smoke")
        n = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        n.inputs["Alpha"].default_value = 0.8
        me.materials.append(m)
    s = r * 0.75
    p = Vector(at)
    for _ in range(9):
        o = bpy.data.objects.new("puff", me)
        bpy.context.collection.objects.link(o)
        o.location = p
        o.scale = (s, s * 0.9, s * 0.8)
        o.rotation_euler = [RNG.uniform(0, 3) for _ in range(3)]
        o.visible_shadow = False
        p = p + Vector((s * 0.95, s * 0.15 + RNG.uniform(-0.3, 0.3), s * 0.62))
        s *= 1.15


def crane(xy, rot, h=9.0, color="yellow"):
    """Portalkran am Kai."""
    p = Part()
    for sx in (-2.2, 2.2):
        for sy in (-1.6, 1.6):
            p.beam((sx, sy, 0), (sx * 0.8, sy * 0.8, h), 0.42, color)
        p.beam((sx * 0.9, -1.4, h * 0.5), (sx * 0.9, 1.4, h * 0.5), 0.3, color)
    p.box((0, 0, h), (4.4, 3.2, 0.5), color)
    p.box((-0.8, 0, h + 0.5), (2.2, 2.0, 1.6), "white")
    p.beam((-5, 0, h + 1.2), (9.5, 0, h + 3.4), 0.6, color)
    p.beam((0, 0, h + 0.6), (0, 0, h + 5.0), 0.45, color)
    p.beam((0, 0, h + 5.0), (9.0, 0, h + 3.4), 0.16, "black")
    p.beam((0, 0, h + 5.0), (-4.8, 0, h + 1.3), 0.16, "black")
    p.box((-4.6, 0, h - 0.1), (1.4, 1.6, 1.4), "conc_d")
    p.beam((8.2, 0, h + 3.2), (8.2, 0, h - 3.2), 0.12, "black")
    p.box((8.2, 0, h - 4.2), (2.4, 1.1, 1.0), "red")
    p.place(xy, rot, name="crane")


def barge(xy, rot, load="coal"):
    p = Part()
    p.box((0, 0, 0), (13, 3.6, 1.3), "rust_d")
    p.box((0, 0, 1.3), (12.4, 3.0, 0.12), "black")
    p.box((7.0, 0, 0.1), (2.2, 2.6, 1.2), "rust_d", 0, 0.7)
    p.box((-4.9, 0, 1.3), (2.2, 2.4, 2.0), "white")
    p.box((-4.9, 0, 3.3), (2.6, 2.8, 0.25), "red")
    p.box((-3.78, 0, 2.2), (0.1, 1.8, 0.7), "glass")
    for i in range(3):
        if load == "coal":
            p.cyl((-1.8 + i * 3.0, 0, 1.35), 1.45, 1.2, "coal", 0.3, 7)
        else:
            p.box((-1.6 + i * 2.6, 0, 1.4), (2.4, 2.3, 1.7 if i != 1 else 3.2), ("blue", "rust", "yellow")[i])
    p.place(xy, rot, z=-1.55, name="barge")


def snowed(key):
    """Das Modell noch einmal, mit Schnee auf allem, was nach oben schaut."""
    name = key + " (snow)"
    if name not in _lib:
        me = model(key).copy()
        me.materials.append(mat("snowfall"))
        for p in me.polygons:
            if p.normal.z > 0.3 and noise.noise(p.center * 1.7) > -0.22:
                p.material_index = len(me.materials) - 1
        _lib[name] = me
    return name


def trees(kind, spots, lo=0.8, hi=1.35, snow=False):
    for xy in spots:
        if snow and rise(xy[0], xy[1]) > 0.3:
            put(snowed("Suburbs/Tree_Pine"), xy, RNG.uniform(0, 360), RNG.uniform(lo, hi), -0.1)
            continue
        put("Suburbs/Tree_Pine" if kind == "pine" else "Suburbs/Tree_Leaf", xy, RNG.uniform(0, 360), RNG.uniform(lo, hi), -0.1)


# ---------------------------------------------------------------- Orte
def at(site, dx, dy):
    return C[site] + Vector((dx, dy))


def build_camp():
    s = "camp"
    put("Hub/raid_gate", at(s, 8.5, -1), 60, 0.95)
    for dx, dy, r in [(-6, 4, 30), (-1.5, 6.5, -10), (4, 5.2, -40)]:
        put("Hub/home_tent", at(s, dx, dy), r, 1.5)
    put("Hub/stall", at(s, -7, -2), 60, 1.25)
    put("Hub/stall", at(s, -1.5, -4.6), 15, 1.25)
    put("Buildings/Storage", at(s, 4.6, -4.2), -30, 0.8)
    put("Deco/campfire", at(s, 0, 1), 0, 2.0)
    for i in range(26):
        a = math.radians(i * 360 / 26)
        if i in (0, 24, 25):
            continue
        put("Deco/fence", at(s, math.cos(a) * 11.5, math.sin(a) * 9.8), math.degrees(math.atan2(math.cos(a) * 9.8, -math.sin(a) * 11.5)) + 90, 1.5)
    p = Part()
    p.cyl((0, 0, 0), 0.16, 8.5, "wood_d", 0.1, 6)
    p.add([(0, 0, 8.3), (3.8, 0.4, 8.0), (3.4, 0.2, 7.2), (3.8, 0.4, 6.2), (0, 0, 6.4)], [(0, 1, 2, 3, 4)], "yellow")
    p.place(at(s, 1.8, 2.5), name="flag")


def build_valeria():
    s = "valeria"
    put("Suburbs/Church", at(s, 1, 3.5), 40, 1.1)
    for k, dx, dy, r in [("Suburbs/House_Farmhouse_0", -14, 1, 60), ("Suburbs/House_Farmhouse_3", -7.0, -7.0, 15), ("Suburbs/House_Single_2", 11, -6, -40),
                         ("Suburbs/House_Shop_1", 2.5, -9.0, -8), ("Suburbs/Barn", 15.5, 3, 55), ("Suburbs/House_Single_1", -9, 12.5, 35)]:
        put(k, at(s, dx, dy), r, 0.76)
    put("Valeria/Windmill", at(s, 11.5, 12.5), 25, 1.15)
    put("Valeria/Silo", at(s, 18.5, 7.0), 0, 0.85)
    for dx, dy in [(-15, -4), (17, -3), (15.5, -5.2)]:
        put("Valeria/Haystack", at(s, dx, dy), RNG.uniform(0, 180), 1.2)
    field(at(s, -18, 13), 25, 11, 8, "wheat")


def field(xy, rot, w, d, kind):
    p = Part()
    p.box((0, 0, -1.2), (w, d, 1.45), {"wheat": "wheat_d", "soil": "soil", "green": "soil"}[kind])
    n = int(d / 0.9)
    for i in range(n):
        y = -d / 2 + (i + 0.5) * d / n
        if kind == "wheat":
            p.box((0, y, 0.2), (w - 0.5, 0.62, 0.75 + 0.15 * (i % 2)), "wheat")
        elif kind == "soil":
            p.box((0, y, 0.2), (w - 0.5, 0.4, 0.22), "dirt")
        else:
            p.box((0, y, 0.2), (w - 0.5, 0.48, 0.5), "green")
    p.place(xy, rot, name="field")


def build_suburbs():
    s = "suburbs"
    rot = 24
    r = Matrix.Rotation(math.radians(rot), 2)
    kinds = ["Suburbs/House_Single_%d", "Suburbs/House_Double_%d", "Suburbs/House_Bungalow_%d", "Suburbs/House_SingleUpper_%d", "Suburbs/House_BungalowGarage_%d"]
    for row, y in enumerate((9.6, -0.4)):
        for i, x in enumerate((-16, -3.5, 9)):
            o = r @ Vector((x + row * 2, y))
            put(kinds[(row * 3 + i) % 5] % ((row + i) % 4), at(s, o.x, o.y), rot + (0 if row else 180), 0.74)
            for k in range(2):
                q = r @ Vector((x + row * 2 + 5.8, y + 3 * k - 1.5))
                put("Suburbs/Bush", at(s, q.x, q.y), RNG.uniform(0, 360), 1.3)
    a, b = r @ Vector((-22, 4.6)), r @ Vector((16, 4.6))
    ribbon(smooth([C[s] + a, C[s] + b]), 2.0, "asph", 0.2)
    put("Suburbs/WaterTower", at(s, 17.5, -1), 10, 0.95)
    put("Suburbs/School", at(s, 13, 17), 24, 0.75)
    for dx, dy in [(-13, -8), (0, -3.4), (5, 6)]:
        put("Suburbs/Car_Kombi", at(s, dx, dy), RNG.uniform(0, 360), 1.0)


def build_fields():
    s = "fields"
    for dx, dy, w, d, r, k in [(-10.5, 5.5, 14, 10, 14, "wheat"), (5.5, 9.0, 14, 9, 14, "green"), (-8.5, -7, 13, 9, 14, "soil"), (17.5, 1, 9, 13, 14, "wheat"),
                               (-24, -1, 9, 12, 14, "green")]:
        field(at(s, dx, dy), r, w, d, k)
    put("Suburbs/Barn", at(s, 4.5, -0.5), 30, 0.85)
    put("Valeria/Silo", at(s, -1.2, 1.2), 0, 0.95)
    put("Valeria/Silo", at(s, -4.4, 0.0), 0, 0.8)
    for _ in range(7):
        put("Valeria/HayBale", at(s, RNG.uniform(-14, -3), RNG.uniform(-10, -4)), RNG.uniform(0, 180), 1.2)
    # Mähdrescher
    p = Part()
    p.box((0, 0, 0.7), (4.2, 2.2, 1.7), "red")
    p.box((1.3, 0, 2.4), (1.4, 1.7, 1.2), "glass_d")
    p.box((1.3, 0, 3.6), (1.7, 2.0, 0.2), "red")
    p.box((3.4, 0, 0.3), (1.0, 5.0, 0.8), "yellow")
    for x, q in ((1.2, 1.2), (-1.4, 1.1)):
        for sy in (-1, 1):
            p.box((x, sy * 1.2, 0), (1.3, 0.4, 1.3), "black")
    p.place(at(s, -13, 7), 14, 1.05, name="harvester")


def build_industrial():
    s = "industrial"
    hall(at(s, -9, 9), 32, 17, 11, 5.6, "brick", "saw")
    hall(at(s, 10.5, 6.5), 32, 13, 9, 7.6, "conc", "flat")
    hall(at(s, -11, -6.5), 32, 12, 8, 4.2, "brick", "gable")
    chimney(at(s, -1.2, 14.5), 17, 1.15)
    chimney(at(s, 2.8, 17), 15, 1.05)
    chimney(at(s, 19.0, 12.5), 12, 0.95, True, False)
    put("Industrial/Props/Cooling_Tower_B", at(s, 21.0, 4.0), 0, 0.72)
    put("Industrial/Props/Blast_Furnace", at(s, 1.2, -3.0), 30, 1.05)
    for dx, dy, k in [(9.0, -5.5, 0.6), (16.0, -5.0, 0.6), (11.5, -10.4, 0.5)]:
        put("Industrial/Props/Tank_Big", at(s, dx, dy), 0, k)
    put("Industrial/Props/Slag_Heap", at(s, -20.5, 2.5), 0, 0.8)
    put("Industrial/Props/Flare_Stack", at(s, 19.0, -9.5), 0, 0.95)
    p = Part()
    p.beam((0, 0, 4.2), (13, 0, 4.2), 0.5, "rust")
    p.beam((0, 0.8, 4.2), (13, 0.8, 4.2), 0.35, "steel")
    for i in range(4):
        p.beam((i * 4.2, 0.4, 0), (i * 4.2, 0.4, 4.2), 0.3, "steel_d")
    p.place(at(s, -3, 3.2), -18, name="pipes")


def on_rail(near, key, back=0.0, off=0.0):
    """Wagen auf das Gleis setzen, back Meter weiter."""
    i = min(range(len(rail_pts)), key=lambda k: (rail_pts[k] - near).length)
    j = max(1, min(len(rail_pts) - 2, i + int(back)))
    d = rail_pts[j + 1] - rail_pts[j - 1]
    side = Vector((-d.y, d.x)).normalized()
    put(key, rail_pts[j] + side * off, math.degrees(math.atan2(d.y, d.x)), 0.82, 0.32)


def build_depot():
    s = "depot"
    p0 = at(s, 0, -4)
    for k, back in [("Industrial/Props/Train_Loco", -17), ("Industrial/Props/Wagon_Box", -6), ("Industrial/Props/Wagon_Ore", 5), ("Industrial/Props/Wagon_Tank", 16)]:
        on_rail(p0, k, back)
    # zwei Abstellgleise neben der Strecke
    i = min(range(len(rail_pts)), key=lambda k: (rail_pts[k] - p0).length)
    core = rail_pts[max(0, i - 20):i + 17]
    for off in (4.4, 8.6):
        side = []
        for k, q in enumerate(core):
            d = (core[min(k + 1, len(core) - 1)] - core[max(k - 1, 0)]).normalized()
            side.append(q + Vector((-d.y, d.x)) * -off)
        ribbon(side, 2.3, "ballast", 0.16)
        ribbon(side, 1.6, "sleeper", 0.24, (1, 1))
        ribbon(side, 0.2, "rail", 0.36, None, 0.45)
        ribbon(side, 0.2, "rail", 0.36, None, -0.45)
        for k, key in ((8, "Industrial/Props/Wagon_Ore"), (24, "Industrial/Props/Wagon_Box")):
            if off < 5 or k == 24:
                d = side[k + 1] - side[k - 1]
                put(key, side[k], math.degrees(math.atan2(d.y, d.x)), 0.82, 0.32)
    hall(at(s, 11.5, 11.0), -14, 15, 8, 5.0, "brick", "gable")
    for dx, dy, r, k in [(-7, 11.5, 62, "A"), (-11, 9.5, 62, "B"), (-15, 7.0, 62, "A")]:
        put("Industrial/Props/Container_Stack_" + k, at(s, dx, dy), r, 0.75)
    put("Industrial/Props/Magnet_Crane", at(s, 1.0, 9.5), 30, 1.05)


def build_quarry():
    # Bagger, Förderband und Laster im Tagebau
    p = Part()
    p.box((0, 0, 0), (3.4, 2.6, 0.9), "black")
    p.box((-0.3, 0, 0.9), (2.8, 2.4, 1.6), "yellow")
    p.box((0.9, 0.6, 2.5), (1.0, 1.1, 1.0), "glass_d")
    p.beam((1.0, -0.3, 2.2), (4.2, -0.3, 5.2), 0.5, "yellow")
    p.beam((4.2, -0.3, 5.2), (6.2, -0.3, 1.8), 0.4, "yellow")
    p.box((6.2, -0.3, 0.7), (1.4, 1.4, 1.1), "steel_d")
    p.place(PIT + Vector((-2.5, -1)), 35, 1.1, name="digger")
    for dx, dy, r in [(5, -2, 120), (-7.5, 5.5, 40)]:
        put("Industrial/Props/Truck_Parked_A", PIT + Vector((dx, dy)), r, 0.75)
    p = Part()
    p.beam((0, 0, -6), (11, 0, 6.0), 0.9, "steel_d")
    p.beam((0, 0, -5.5), (11, 0, 6.5), 0.6, "coal")
    for t in (0.35, 0.65, 0.95):
        p.beam((11 * t, 0, -9), (11 * t, 0, -6 + 12 * t), 0.35, "rust")
    p.place(PIT + Vector((4, 4.5)), 40, z=0, name="belt")
    p = Part()
    p.cyl((0, 0, 0), 4.6, 4.8, "conc", 0.4, 9)
    p.cyl((6.6, 1.5, 0), 3.4, 3.4, "stone", 0.3, 8)
    p.place(PIT + Vector((14.5, 11.5)), name="heaps")
    hall(PIT + Vector((-11.5, 15.5)), 15, 7, 4.5, 3.4, "conc", "gable")


def build_harbor():
    s = "harbor"
    # Kai am Westufer, der Fluss liegt rechts davon
    p = Part()
    p.box((0, 0, -3.2), (5.5, 34, 3.7), "conc")
    p.box((2.6, 0, 0.5), (0.5, 34, 0.25), "yellow")
    for i in range(8):
        p.box((2.9, -15 + i * 4.3, -2.6), (0.4, 0.9, 2.6), "black")
    p.place(at(s, 10.8, 1.5), -8, z=0, name="quay")
    crane(at(s, 9.8, 7.5), -4, 8.0, "yellow")
    crane(at(s, 11.5, -5.5), -10, 7.2, "red")
    barge(at(s, 18.8, 10.0), 84, "box")
    barge(at(s, 20.6, -7.0), 74, "coal")
    for dx, dy, r, k in [(4.5, 10.5, 80, "B"), (-0.5, 11.5, 80, "A"), (3.8, -8.8, 80, "A"), (0.2, -9.5, 80, "B")]:
        put("Industrial/Props/Container_Stack_" + k, at(s, dx, dy), r, 0.72)
    hall(at(s, -8, 6.0), 12, 12, 8, 4.6, "brick", "gable")
    hall(at(s, -6, -4.2), 12, 9, 6, 3.6, "conc", "saw")


def build_oldtown():
    s = "oldtown"
    kinds = ["Suburbs/House_Townhouse_%d", "Suburbs/House_Terrace_%d", "Suburbs/House_Shop_%d", "Suburbs/House_DoubleUpper_%d"]
    spots = [(-20, 8, 18, 1), (-10, 12.5, 18, 0), (0.5, 15.5, 10, 2), (11, 14.5, -8, 0), (20, 10.5, -20, 1), (-18.5, -3.0, 18, 0), (-9.5, -6.5, 5, 2), (15.5, -5.5, -12, 1),
             (23, 0.5, 70, 0), (4.6, -8.5, 0, 0), (-25, 1.0, 80, 0)]
    for i, (dx, dy, r, k) in enumerate(spots):
        put(kinds[k] % (i % 4), at(s, dx, dy), r, 0.95)
    # Rathaus mit Uhrturm
    p = Part()
    p.box((0, 0, 0), (12, 7, 6.2), "plaster")
    p.box((0, 0, 6.2), (12.6, 7.6, 0.4), "stone")
    p.prism((0, 0, 6.6), (12.4, 7.4, 3.2), "tile")
    for sx in range(5):
        for z in (1.0, 3.8):
            for sy in (-1, 1):
                p.box((-4.8 + sx * 2.4, sy * 3.5, z), (1.0, 0.2, 1.5), "glass" if RNG.random() < 0.4 else "glass_d")
    p.box((0, -2.6, 0), (3.8, 3.8, 14), "plaster")
    p.box((0, -2.6, 10.2), (4.2, 4.2, 0.4), "stone")
    p.box((0, -2.6, 14), (4.4, 4.4, 0.4), "stone")
    p.cyl((0, -2.6, 14.4), 2.9, 5.0, "roof", 0.05, 4)
    p.box((0, -4.55, 11.0), (2.4, 0.15, 2.4), "white")
    p.box((0, -4.65, 12.1), (0.2, 0.1, 1.1), "black")
    p.box((0.35, -4.65, 12.1), (0.8, 0.1, 0.2), "black")
    p.place(at(s, 2.0, 3.4), 14, 1.2, name="townhall")
    # ausgebrannter Wohnblock
    p = Part()
    p.box((0, 0, 0), (8.5, 6, 13), "conc")
    p.box((-2.0, 0, 13), (4.5, 6, 2.6), "conc")
    p.box((2.8, 1.0, 13), (1.6, 3.5, 1.2), "conc_d")
    for z in range(5):
        for x in range(4):
            for sy in (-1, 1):
                p.box((-3.1 + x * 2.05, sy * 3.0, 1.0 + z * 2.6), (1.2, 0.2, 1.4), "glass" if RNG.random() < 0.15 else "black")
        for y in (-1.6, 1.4):
            for sx in (-1, 1):
                p.box((sx * 4.25, y, 1.0 + z * 2.6), (0.2, 1.2, 1.4), "black")
    p.place(at(s, -17.5, 17), 16, 0.95, name="block")
    put("Industrial/Props/Monument_Clock", at(s, -1, -2.8), 0, 1.0)


def build_forest():
    s = "forest"
    clear = at(s, 0, -3)
    spots = []
    while len(spots) < 210:
        a, d = RNG.uniform(0, 6.283), math.sqrt(RNG.random())
        q = at(s, math.cos(a) * d * 27, math.sin(a) * d * 16 + 1.5)
        if (q - clear).length > 7.2 and road_l.dist(q.x, q.y) > 2.2 and dust_l.dist(q.x, q.y) > 8 and all((q - o).length > 1.25 for o in spots):
            spots.append(q)
    trees("pine", spots, 1.05, 1.75, snow=True)
    put("Valeria/Watchtower", at(s, 5.0, -0.5), 30, 0.95)
    # Jagdhütte
    p = Part()
    p.box((0, 0, 0), (6, 4.6, 2.8), "wood")
    p.prism((0, 0, 2.7), (7.2, 6.2, 2.6), "white")
    p.box((1.6, 0.8, 3.6), (0.9, 0.9, 2.4), "stone")
    p.box((-0.5, -2.35, 0), (1.1, 0.15, 2.0), "wood_d")
    p.box((1.6, -2.35, 1.0), (1.1, 0.15, 1.0), "glass")
    p.place(at(s, -3.0, -3.2), 28, 1.05, name="lodge")
    put("Deco/campfire", at(s, 1.2, -6.0), 0, 1.6)


def build_mine():
    s = "mine"
    # Förderturm
    p = Part()
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.beam((sx * 2.6, sy * 2.6, 0), (sx * 0.9, sy * 0.9, 12), 0.45, "rust")
    for z in (3, 6, 9):
        k = 2.6 - 1.7 * z / 12
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            p.beam((a[0] * k, a[1] * k, z), (b[0] * k, b[1] * k, z), 0.28, "rust_d")
            k2 = 2.6 - 1.7 * (z - 3) / 12
            p.beam((a[0] * k2, a[1] * k2, z - 3), (b[0] * k, b[1] * k, z), 0.2, "rust_d")
    p.box((0, 0, 12), (3.2, 2.6, 0.5), "steel_d")
    for sy in (-0.7, 0.7):
        n = 12
        ring = [(math.cos(2 * math.pi * i / n) * 1.7, math.sin(2 * math.pi * i / n) * 1.7) for i in range(n)]
        for i in range(n):
            a, b = ring[i], ring[(i + 1) % n]
            p.beam((a[0], sy, 14 + a[1]), (b[0], sy, 14 + b[1]), 0.28, "black")
            if i % 3 == 0:
                p.beam((0, sy, 14), (a[0], sy, 14 + a[1]), 0.14, "black")
    p.beam((1.2, 0, 13.2), (9.5, 0, 1.0), 0.4, "rust")
    p.place(at(s, 5.5, 2.0), -28, 1.05, name="headframe")
    hall(at(s, 13.0, -3.0), -28, 7.5, 5.5, 4.4, "brick", "gable")
    # Stollenmund im Hang
    p = Part()
    p.box((0, 0, -0.6), (6.4, 3.0, 5.4), "stone")
    p.box((0, -1.35, 0), (3.6, 0.6, 3.6), "black")
    for x in (-2.1, 2.1):
        p.box((x, -1.7, 0), (0.6, 0.6, 3.9), "wood_d")
    p.box((0, -1.7, 3.7), (5.4, 0.7, 0.6), "wood_d")
    p.box((0, -1.75, 1.8), (0.5, 0.2, 0.5), "glow")
    p.place(at(s, -5.0, 5.2), 6, 1.1, name="adit")
    line = smooth([at(s, -5.0, 3.5), at(s, -5.2, -1.0), at(s, -1.0, -5.0), at(s, 7.0, -5.5)])
    ribbon(line, 1.3, "sleeper", 0.22, (1, 1))
    ribbon(line, 0.16, "rail", 0.32, None, 0.36)
    ribbon(line, 0.16, "rail", 0.32, None, -0.36)
    for k in (6, 9, 12):
        p = Part()
        p.box((0, 0, 0.5), (1.8, 1.2, 1.0), "steel_d", 0, 1.15)
        p.box((0, 0, 1.45), (1.6, 1.1, 0.4), "coal")
        d = line[k + 1] - line[k]
        p.place(line[k], math.degrees(math.atan2(d.y, d.x)), name="cart")
    p = Part()
    p.cyl((0, 0, 0), 4.2, 3.8, "coal", 0.4, 8)
    p.cyl((-5.5, 1.0, 0), 3.0, 2.6, "coal", 0.3, 7)
    p.place(at(s, -11.5, -3.0), name="spoil")


def build_checkpoint():
    s = "checkpoint"
    # Mauer quer über den Grenzstreifen, die Straße geht durch das Tor
    p = Part()
    for i in range(-8, 9):
        if i == 0:
            continue
        p.box((i * 3.0, 0, -0.8), (2.9, 0.9, 5.0 if i % 2 else 4.8), "conc")
        p.box((i * 3.0, 0, 4.1), (2.9, 1.1, 0.3), "conc_d")
        if i % 3 == 0:
            p.box((i * 3.0, -0.5, 1.6), (1.4, 0.1, 1.0), "rust")
    for x in (-2.3, 2.3):
        p.box((x, 0, -0.5), (1.6, 2.4, 7.2), "conc_d")
        p.box((x, -1.25, 5.0), (0.8, 0.1, 0.8), "glow")
    p.box((0, 0, 5.6), (6.2, 2.6, 1.4), "conc_d")
    p.box((0, -1.35, 5.85), (4.2, 0.1, 0.9), "yellow")
    for i in range(6):
        p.box((-1.35 + i * 0.55, -1.6, 1.1), (0.5, 0.2, 0.25), "red" if i % 2 else "white")
    p.place(at(s, 0, 1.5), -9, name="wall")
    for dx, dy, r in [(-15.5, -1.8, 20), (14.5, -4.8, -20)]:
        put("Valeria/Watchtower", at(s, dx, dy), r, 1.0)
    hall(at(s, -8.5, -6.5), -9, 8, 4.6, 3.4, "conc", "flat")
    hall(at(s, 8.0, -8.8), -9, 6, 4.4, 3.2, "conc", "flat")
    for dx, dy in [(-2.6, -6.0), (2.2, -8.0), (-1.8, -10.5)]:
        put("Suburbs/Roadblock", at(s, dx, dy), -9 + RNG.uniform(-10, 10), 1.3)
    put("Suburbs/Wreck_Van", at(s, 3.2, -4.6), 30, 1.0)


def build_signal():
    s = "signal"
    p = Part()
    h = 21
    for i in range(6):
        z0, z1 = i * h / 6, (i + 1) * h / 6
        k0, k1 = 1.7 * (1 - z0 / h) + 0.25, 1.7 * (1 - z1 / h) + 0.25
        col = "red" if i % 2 == 0 else "white"
        cs = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        for a, b in zip(cs, cs[1:] + cs[:1]):
            p.beam((a[0] * k0, a[1] * k0, z0), (a[0] * k1, a[1] * k1, z1), 0.34, col)
            p.beam((a[0] * k0, a[1] * k0, z0), (b[0] * k1, b[1] * k1, z1), 0.2, col)
            p.beam((a[0] * k1, a[1] * k1, z1), (b[0] * k1, b[1] * k1, z1), 0.2, col)
    p.beam((0, 0, h), (0, 0, h + 4), 0.2, "white")
    p.box((0, 0, h + 3.8), (0.7, 0.7, 0.7), "glow")
    for a in (20, 140, 260):
        t = math.radians(a)
        p.beam((0, 0, h * 0.7), (math.cos(t) * 6, math.sin(t) * 6, -1), 0.07, "black")
    p.place(at(s, 0, 1.5), 20, 0.95, name="mast")
    hall(at(s, 3.6, -1.2), 20, 5.0, 3.6, 2.8, "conc", "flat")
    for dx, dy, r in [(-3.8, -1.0, 200), (-1.4, -3.2, 235)]:
        p = Part()
        p.cyl((0, 0, 0), 0.35, 1.8, "steel_d", 0.25, 6)
        n, ring = 12, []
        for i in range(n):
            t = 2 * math.pi * i / n
            ring.append(Vector((0.9 + 0.5, math.cos(t) * 1.6, 2.4 + math.sin(t) * 1.6)))
        p.add([Vector((0.5, 0, 2.2))] + ring, [(0, i + 1, (i + 1) % n + 1) for i in range(n)], "white")
        p.beam((0.5, 0, 2.2), (2.0, 0, 2.5), 0.14, "black")
        p.place(at(s, dx, dy), r, 1.1, name="dish")


def scatter():
    """Wald und Büsche in der Landschaft, dichter wo es grün ist."""
    x1, y0, y1 = WORLD_W / 2 + 8, G(0, UI_H).y - 14, G(0, 0).y + 26
    pines, leafs = [], []
    for _ in range(9000):
        x, y = RNG.uniform(-x1, x1), RNG.uniform(y0, y1)
        if any((Vector((x, y)) - C[k]).length < r * (1.12 if k not in ("signal", "forest") else 1.0) + 3 for k, r in FLAT.items()):
            continue
        if road_l.dist(x, y) < 3.2 or dust_l.dist(x, y) < 9.5 or river_l.dist(x, y) < RIVER_W * 1.5 or math.hypot(x - PIT.x, y - PIT.y) < 24:
            continue
        g = fbm(x, y, 30, 11.0)
        z = ground((x, y))
        if RNG.random() > step(-0.05, 0.5, g) * 0.75 + 0.03 or z > 17:
            continue
        (pines if z > 4 or noise.noise(Vector((x / 24, y / 24, 7))) > 0.05 else leafs).append((x, y))
    trees("pine", pines, 0.8, 1.5)
    trees("leaf", leafs, 0.75, 1.25)
    for _ in range(260):
        x, y = RNG.uniform(-x1, x1), RNG.uniform(y0, y1)
        if road_l.dist(x, y) > 2.4 and river_l.dist(x, y) > RIVER_W * 1.2 and all((Vector((x, y)) - c).length > 13 for c in C.values()):
            put("Suburbs/Bush", (x, y), RNG.uniform(0, 360), RNG.uniform(0.9, 1.7))
    # einzelne Höfe und Felder zwischen den Orten
    for px, py, r, k in [(505, 715, 20, "wheat"), (735, 745, 30, "soil"), (235, 520, -20, "green"), (745, 372, 12, "wheat"), (505, 232, 15, "soil"), (40, 700, 10, "wheat"), (1180, 420, 10, "wheat"),
                         (1240, 640, -15, "green"), (1160, 250, 20, "soil")]:
        field(G(px, py), r, 11, 8, k)
    put("Suburbs/House_Farmhouse_2", G(1205, 520), 30, 0.95)
    put("Valeria/Windmill", G(1290, 330), 20, 1.1)


def setup():
    sc = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = WORLD_W
    cam.data.clip_end = 2000
    cam.location = (0, -400 * math.cos(PITCH), 400 * math.sin(PITCH))
    cam.rotation_euler = (math.pi / 2 - PITCH, 0, 0)
    sc.camera = cam
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sc.collection.objects.link(sun)
    sun.data.energy = 3.6
    sun.data.color = lp.hex_color("#FFE0B0")[:3]
    sun.data.angle = math.radians(3.5)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-58))
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = lp.hex_color("#A9B7CF")
    bg.inputs[1].default_value = 0.62
    sc.world = w
    r = sc.render
    r.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = SAMPLES
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 4
    r.resolution_x, r.resolution_y = 2048, 1152
    r.resolution_percentage = 50 if "--half" in ARGV else 100
    sc.view_settings.view_transform = "Standard"
    r.image_settings.file_format = "PNG"
    r.filepath = OUT
    return cam


def main():
    lp.reset()
    build_terrain()
    build_lines()
    for fn in (build_camp, build_valeria, build_suburbs, build_fields, build_industrial, build_depot, build_quarry, build_harbor, build_oldtown,
               build_forest, build_mine, build_checkpoint, build_signal, scatter):
        fn()
    cam = setup()
    bpy.context.view_layer.update()
    pins = {}
    for k, c in C.items():
        # der Ort selbst, etwas über dem Boden
        p = world_to_camera_view(bpy.context.scene, cam, Vector((c.x, c.y, ground(c) + 3.0)))
        pins[k] = [round(p.x, 4), round(1 - p.y, 4)]
    with open(os.path.join(os.path.dirname(OUT), "world_map_pins.json"), "w") as f:
        json.dump(pins, f, indent=1)
    print("PINS", pins)
    bpy.ops.render.render(write_still=True)


main()
