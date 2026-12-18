"""Look-Dev-Diorama für den neuen Dustline-Stil (Referenz: Top-Down-Extraction-Shooter mit grobem Low-Poly).

Ausführen in Blender: exec(open(pfad).read()). Baut Boden mit Erdweg, Grasbüschel, Nadelbäume, Felsen, Container, Sandsäcke,
Licht und Kamera. Zeigt nur den Stil, exportiert nichts.

Stilregeln (aus der Referenz abgeleitet)
- Grobe Facetten, flach schattiert, keine Texturen. Variation nur über mehrere ähnliche Materialien und Vertex-Versatz.
- Gedämpfte, warme Erdpalette: Gras olivgrün, Erde lehmbraun, Stein warmgrau. Schatten leicht blaugrün, Licht warm.
- Bäume als gestapelte, grob ausgefranste Kegel. Gras als Büschel aus wenigen schmalen Spitzen.
- Alles in Metern, Z oben.
"""
import sys, os, math, random, importlib
import bpy
import bmesh
from mathutils import Vector, noise

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp
importlib.reload(lp)
from lp import mat

rng = random.Random(7)

# ---------------- Palette ----------------
P = {
    "grass_a": "#6C8C3A", "grass_b": "#58742F", "grass_c": "#7C9E46",
    "dirt_a": "#9C7550", "dirt_b": "#876444",
    "tuft_a": "#98BC4C", "tuft_b": "#789C3C",
    "pine_dark": "#40693A", "pine_mid": "#58853F", "pine_light": "#7FA84B",
    "bark": "#5A3F2B",
    "rock": "#7C7B74", "rock_dark": "#5F5E5A",
    "container": "#8F8B80", "container_dark": "#6E6A61",
    "sand": "#B89462", "sand_dark": "#9B7A4C",
    "wood": "#8A5E3B",
}


def clean():
    lp.reset()
    for w in list(bpy.data.worlds):
        pass


def mesh_object(name, bm, material, loc=(0, 0, 0), rot=(0, 0, 0), flat=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = rot
    if material is not None:
        if isinstance(material, (list, tuple)):
            for m in material:
                me.materials.append(m)
        else:
            me.materials.append(material)
    if flat:
        for p in me.polygons:
            p.use_smooth = False
    return ob


# ---------------- Boden mit Erdweg ----------------
PATH = [(-9, -16), (-5, -8), (1, -2), (4.5, 4), (6, 10), (9, 17)]


def dist_to_path(x, y):
    best = 1e9
    for (ax, ay), (bx, by) in zip(PATH, PATH[1:]):
        abx, aby = bx - ax, by - ay
        t = max(0.0, min(1.0, ((x - ax) * abx + (y - ay) * aby) / (abx * abx + aby * aby)))
        px, py = ax + abx * t, ay + aby * t
        best = min(best, math.hypot(x - px, y - py))
    return best


def make_ground(half=22.0, seg=56, amp=1.0, patches=((-7.0, 6.5, 2.3),), flat_rect=None):
    """amp skaliert die Geländehöhe (für das Spiel flach halten), patches = Erdflecken (x, y, Radius)."""
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=seg, y_segments=seg, size=1.0)
    xs = [v.co.x for v in bm.verts]
    scale = half / max(abs(min(xs)), abs(max(xs)))
    step = 2 * half / seg
    for v in bm.verts:
        v.co.x *= scale
        v.co.y *= scale
        # Versatz, damit die Facetten unregelmäßig werden (Rand bleibt gerade)
        if abs(v.co.x) < half - 0.01 and abs(v.co.y) < half - 0.01:
            v.co.x += rng.uniform(-0.32, 0.32) * step
            v.co.y += rng.uniform(-0.32, 0.32) * step
        h = noise.noise(Vector((v.co.x * 0.09, v.co.y * 0.09, 3.0))) * 0.85
        h += noise.noise(Vector((v.co.x * 0.31, v.co.y * 0.31, 9.0))) * 0.16
        h *= amp
        d = dist_to_path(v.co.x, v.co.y)
        h -= max(0.0, 1.0 - d / 2.4) * 0.10 * amp  # Weg liegt leicht tiefer
        if flat_rect:
            # flat_rect = (x0, x1, y0, y1, margin): innen leicht unter 0, außen weich ins Gelände übergehend
            x0, x1, y0, y1, mg = flat_rect
            dd = math.hypot(max(x0 - v.co.x, 0.0, v.co.x - x1), max(y0 - v.co.y, 0.0, v.co.y - y1))
            t = max(0.0, min(1.0, dd / mg))
            h = h * t + (-0.06) * (1.0 - t)
        v.co.z = h
    # Quads in Dreiecke teilen: grobe, kristalline Facetten
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='LONG_EDGE', ngon_method='BEAUTY')
    mats = [mat("Mat_Grass_A", P["grass_a"], 0.95), mat("Mat_Grass_B", P["grass_b"], 0.95),
            mat("Mat_Grass_C", P["grass_c"], 0.95), mat("Mat_Dirt_A", P["dirt_a"], 0.98),
            mat("Mat_Dirt_B", P["dirt_b"], 0.98)]
    for f in bm.faces:
        c = f.calc_center_median()
        d = dist_to_path(c.x, c.y)
        wob = noise.noise(Vector((c.x * 0.45, c.y * 0.45, 1.3))) * 0.9
        wobble = noise.noise(Vector((c.x * 0.6, c.y * 0.6, 5.0))) * 0.8
        in_patch = any(math.hypot(c.x - px, c.y - py) + wobble < pr for px, py, pr in patches)
        if d < 1.55 + wob or in_patch:
            f.material_index = 3 + (1 if noise.noise(Vector((c.x * 0.8, c.y * 0.8, 2.0))) > 0.05 else 0)
        else:
            n = noise.noise(Vector((c.x * 0.22, c.y * 0.22, 7.0)))
            f.material_index = 0 if n < -0.12 else (1 if n < 0.22 else 2)
    ob = mesh_object("Ground", bm, mats)
    return ob


# ---------------- Gras ----------------
def tuft_mesh(name, height, blades, material):
    bm = bmesh.new()
    for i in range(blades):
        a = rng.uniform(0, math.tau)
        r = rng.uniform(0.02, 0.10)
        lean = rng.uniform(0.10, 0.28)
        w = rng.uniform(0.035, 0.06)
        hh = height * rng.uniform(0.7, 1.15)
        bx, by = math.cos(a) * r, math.sin(a) * r
        tip = Vector((bx + math.cos(a) * lean * hh, by + math.sin(a) * lean * hh, hh))
        tx, ty = -math.sin(a) * w, math.cos(a) * w
        v0 = bm.verts.new((bx - tx, by - ty, 0))
        v1 = bm.verts.new((bx + tx, by + ty, 0))
        v2 = bm.verts.new(tip)
        bm.faces.new((v0, v1, v2))
        # Rückseite mit eigenen Vertices (bmesh erlaubt keine zweite Fläche über denselben Punkten)
        b0 = bm.verts.new(v0.co)
        b1 = bm.verts.new(v1.co)
        b2 = bm.verts.new(v2.co)
        bm.faces.new((b1, b0, b2))
    return mesh_object(name, bm, material)


def scatter_tufts(count, area=19.0, height_scale=1.0, min_path=1.9, exclude=None, center=(0.0, 0.0)):
    m_a = mat("Mat_Tuft_A", P["tuft_a"], 0.9)
    m_b = mat("Mat_Tuft_B", P["tuft_b"], 0.9)
    protos = [tuft_mesh("Tuft_A", 0.62, 7, m_a), tuft_mesh("Tuft_B", 0.46, 6, m_b), tuft_mesh("Tuft_C", 0.78, 8, m_a)]
    coll = bpy.data.collections.new("Grass")
    bpy.context.scene.collection.children.link(coll)
    for p in protos:
        bpy.context.collection.objects.unlink(p)
        coll.objects.link(p)
        p.hide_render = True
        p.hide_viewport = True
    ground = bpy.data.objects["Ground"]
    placed = 0
    tries = 0
    while placed < count and tries < count * 6:
        tries += 1
        x, y = center[0] + rng.uniform(-area, area), center[1] + rng.uniform(-area, area)
        if dist_to_path(x, y) < min_path:
            continue
        if exclude and exclude[0] <= x <= exclude[1] and exclude[2] <= y <= exclude[3]:
            continue
        # dichtere Gruppen statt gleichmäßiger Verteilung
        if noise.noise(Vector((x * 0.28, y * 0.28, 11.0))) < -0.25:
            continue
        ok, loc, nrm, idx = ground.ray_cast(Vector((x, y, 6)), Vector((0, 0, -1)))
        if not ok:
            continue
        # keine Büschel auf Erdflächen
        if ground.data.polygons[idx].material_index >= 3:
            continue
        src = rng.choice(protos)
        o = src.copy()
        o.hide_render = False
        o.hide_viewport = False
        o.location = loc
        o.rotation_euler = (0, 0, rng.uniform(0, math.tau))
        s = rng.uniform(0.8, 1.45)
        o.scale = (s, s, s * rng.uniform(0.9, 1.3) * height_scale)
        coll.objects.link(o)
        placed += 1
    return placed


# ---------------- Bäume ----------------
def pine(name, x, y, height=5.0, ground_z=0.0, seed=0):
    r = random.Random(seed)
    bm = bmesh.new()
    tiers = 4
    base_r = height * 0.37
    for t in range(tiers):
        k = t / (tiers - 1)
        rad = base_r * (1.0 - 0.62 * k) * r.uniform(0.92, 1.08)
        h = height * (0.30 - 0.06 * k)
        z0 = height * (0.20 + 0.19 * t)
        segs = 8
        ring = []
        for i in range(segs):
            a = math.tau * i / segs + r.uniform(-0.12, 0.12) + t * 0.4
            rr = rad * (1.0 if i % 2 == 0 else r.uniform(0.62, 0.82))  # ausgefranster Rand
            ring.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, z0 + r.uniform(-0.12, 0.05) * h)))
        tip = bm.verts.new((r.uniform(-0.05, 0.05), r.uniform(-0.05, 0.05), z0 + h))
        under = bm.verts.new((0, 0, z0 + h * 0.08))
        for i in range(segs):
            a, b = ring[i], ring[(i + 1) % segs]
            bm.faces.new((a, b, tip))
            bm.faces.new((b, a, under))
    mats = [mat("Mat_Pine_Dark", P["pine_dark"], 0.9), mat("Mat_Pine_Mid", P["pine_mid"], 0.9),
            mat("Mat_Pine_Light", P["pine_light"], 0.9)]
    for f in bm.faces:
        c = f.calc_center_median()
        k = c.z / height
        f.material_index = 2 if f.normal.z > 0.30 else (1 if f.normal.z > -0.15 else 0)
    crown = mesh_object(name + "_Crown", bm, mats, (x, y, ground_z))
    bm2 = bmesh.new()
    bmesh.ops.create_cone(bm2, cap_ends=True, cap_tris=True, segments=6, radius1=height * 0.045,
                          radius2=height * 0.03, depth=height * 0.28)
    bmesh.ops.translate(bm2, verts=bm2.verts[:], vec=(0, 0, height * 0.14 - 0.1))
    trunk = mesh_object(name + "_Trunk", bm2, mat("Mat_Bark", P["bark"], 0.95), (0, 0, 0))
    trunk.parent = crown  # Position relativ zur Krone, kein Parent-Inverse nötig
    return crown


# ---------------- Felsen ----------------
def rock(name, x, y, size=0.5, ground_z=0.0, seed=0):
    r = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=size)
    sx, sy, sz = r.uniform(0.9, 1.5), r.uniform(0.8, 1.2), r.uniform(0.5, 0.85)
    for v in bm.verts:
        j = r.uniform(0.78, 1.18)
        v.co = Vector((v.co.x * sx * j, v.co.y * sy * j, v.co.z * sz * j))
        v.co.z = max(v.co.z, -size * 0.25)
    m = mat("Mat_Rock", P["rock"], 0.95) if seed % 2 == 0 else mat("Mat_Rock_Dark", P["rock_dark"], 0.95)
    ob = mesh_object(name, bm, m, (x, y, ground_z + size * 0.2), (0, 0, r.uniform(0, math.tau)))
    return ob


# ---------------- Container ----------------
def container(name, x, y, rot_z, ground_z=0.0):
    body_m = mat("Mat_Container", P["container"], 0.8, 0.2)
    dark_m = mat("Mat_Container_Dark", P["container_dark"], 0.85, 0.2)
    w, l, h = 2.4, 6.0, 2.5
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = (x, y, ground_z)
    root.rotation_euler = (0, 0, rot_z)
    parts = []

    def box(nm, size, loc, material):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        o = mesh_object(nm, bm, material, loc)
        o.parent = root
        parts.append(o)
        return o

    box("Body", (w, l, h), (0, 0, h / 2 + 0.1), body_m)
    # Rippen auf Dach und Seiten
    n = 13
    for i in range(n):
        yy = -l / 2 + 0.25 + i * (l - 0.5) / (n - 1)
        box(f"RoofRib{i}", (w * 0.86, 0.14, 0.09), (0, yy, h + 0.14), dark_m)
        box(f"SideRibL{i}", (0.07, 0.14, h * 0.78), (-w / 2 - 0.02, yy, h / 2 + 0.1), dark_m)
        box(f"SideRibR{i}", (0.07, 0.14, h * 0.78), (w / 2 + 0.02, yy, h / 2 + 0.1), dark_m)
    # Rahmen
    for sx in (-1, 1):
        box(f"Beam{sx}", (0.12, l + 0.06, 0.14), (sx * w / 2, 0, 0.17), dark_m)
        box(f"TopBeam{sx}", (0.12, l + 0.06, 0.14), (sx * w / 2, 0, h + 0.1), dark_m)
    box("Skid", (w * 0.9, l * 0.96, 0.12), (0, 0, 0.06), dark_m)
    return root, parts


# ---------------- Sandsäcke ----------------
def sandbag_stack(name, x, y, rot_z, ground_z=0.0, rows=3, per_row=2):
    m1 = mat("Mat_Sand", P["sand"], 0.95)
    m2 = mat("Mat_Sand_Dark", P["sand_dark"], 0.95)
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = (x, y, ground_z)
    root.rotation_euler = (0, 0, rot_z)
    for rrow in range(rows):
        for i in range(per_row):
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            L, Wd, H = 0.95, 0.5, 0.34
            for v in bm.verts:
                sx = 1 if v.co.x > 0 else -1
                sy = 1 if v.co.y > 0 else -1
                sz = 1 if v.co.z > 0 else -1
                # Wulstige Säcke: Mitte dicker, Enden eingezogen
                v.co = Vector((sx * L / 2 * 0.86, sy * Wd / 2 * 0.86, sz * H / 2 * 0.9))
            bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
            for v in bm.verts:
                t = abs(v.co.x) / (L / 2)
                v.co.y *= 1.0 - 0.16 * t * t
                v.co.z *= 1.0 - 0.28 * t * t
                v.co += Vector((rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), rng.uniform(-0.015, 0.015)))
            o = mesh_object(f"{name}_Bag{rrow}{i}", bm, m1 if (rrow + i) % 2 == 0 else m2,
                            (rng.uniform(-0.04, 0.04) + (i - (per_row - 1) / 2) * 0.62 * 1.05 + (0.25 if rrow % 2 else 0),
                             rng.uniform(-0.03, 0.03), 0.17 + rrow * 0.31),
                            (0, 0, rng.uniform(-0.12, 0.12)))
            o.parent = root
    return root


# ---------------- Planken ----------------
def plank(name, x, y, rot_z, ground_z=0.0, l=1.6):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * l, v.co.y * 0.26, v.co.z * 0.05))
    return mesh_object(name, bm, mat("Mat_Wood", P["wood"], 0.9), (x, y, ground_z + 0.05), (0, rng.uniform(-0.06, 0.06), rot_z))


# ---------------- Licht und Kamera ----------------
def setup_light_camera(target=(0, 0, 0)):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        pass
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    try:
        sc.view_settings.view_transform = 'AgX'
        sc.view_settings.look = 'AgX - Medium High Contrast'
    except TypeError:
        pass
    # Welt: kühles, dunkles Umgebungslicht -> blaugrüne Schatten
    w = sc.world or bpy.data.worlds.new("World")
    sc.world = w
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs['Color'].default_value = (0.20, 0.32, 0.36, 1)
    bg.inputs['Strength'].default_value = 0.55
    for o in [o for o in bpy.data.objects if o.type in ('LIGHT', 'CAMERA')]:
        bpy.data.objects.remove(o, do_unlink=True)
    sun = bpy.data.lights.new("Sun", 'SUN')
    sun.energy = 4.2
    sun.color = (1.0, 0.82, 0.58)
    sun.angle = math.radians(6)
    so = bpy.data.objects.new("Sun", sun)
    bpy.context.collection.objects.link(so)
    so.rotation_euler = (math.radians(52), math.radians(8), math.radians(128))
    cam = bpy.data.cameras.new("Cam")
    cam.lens = 50
    co = bpy.data.objects.new("Cam", cam)
    bpy.context.collection.objects.link(co)
    tgt = Vector(target)
    pitch, yaw, dist = math.radians(58), math.radians(35), 27.0
    co.location = tgt + Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch))) * dist
    d = (tgt - co.location).normalized()
    co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.camera = co
    return so, co


def build():
    clean()
    make_ground()
    n = scatter_tufts(2600)
    pine("Pine1", -13.5, 12.0, 6.4, 0.55, 1)
    pine("Pine2", -10.5, 15.5, 5.2, 0.4, 2)
    pine("Pine3", 12.5, 6.0, 6.0, 0.2, 3)
    pine("Pine4", 15.5, 11.0, 5.6, 0.1, 4)
    pine("Pine5", 14.5, -3.5, 5.0, 0.0, 5)
    pine("Pine6", -15.5, -4.0, 5.8, 0.3, 6)
    for i, (x, y, s) in enumerate([(-6.0, 3.0, 0.5), (4.0, -6.5, 0.32), (7.5, 1.5, 0.4), (-2.0, 9.0, 0.3), (10.0, -9.0, 0.6),
                                   (-9.0, -8.0, 0.45), (1.0, 12.0, 0.28), (-4.5, -3.0, 0.22)]):
        rock(f"Rock{i}", x, y, s, 0.0, i)
    container("Container1", 0.2, -3.0, math.radians(-32), 0.0)
    container("Container2", -11.5, 5.5, math.radians(80), 0.1)
    sandbag_stack("Sandbags1", 8.8, 3.6, math.radians(78), 0.0, 3, 2)
    sandbag_stack("Sandbags2", -3.5, 11.0, math.radians(20), 0.0, 2, 2)
    plank("Plank1", 3.2, -6.4, math.radians(-30))
    plank("Plank2", 2.4, -7.1, math.radians(-12), 0.0, 1.3)
    setup_light_camera((1.0, 0.0, 0.0))
    return n


if __name__ == "__main__":
    print("tufts", build())
