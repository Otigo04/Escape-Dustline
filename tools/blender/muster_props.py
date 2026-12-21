"""Musterstücke für das neue Prop-Kit (Spec 2026-12-21-lebendige-maps-design.md, Teil A).

Baut 6 Props im neuen Stil (Bevel an, 15-40 Teile, 2-3 Töne je Materialgruppe, Gebrauchsspuren) und stellt jeweils das
alte Prop daneben. Rendert aus Spielkamera-Sicht (Neigung 50°, Yaw 45°) nach docs/devlog/props-muster/<name>.png und
eine Übersicht all_samples.png. Kein FBX-Export, keine Änderung an bestehenden Skripten.

In Blender: exec(open(pfad).read()). Arbeitet in einer eigenen Szene "Muster_Props" (die offene Szene bleibt unberührt).
MUSTER_RENDER=False in den Exec-Globals baut nur, ohne zu rendern.

Koordinaten: Blender (Z oben), vorne = -Y (= Unity +z), Ursprung = Mitte der Grundfläche am Boden.
Farben laufen über make_suburbs_kit.M (gleiche Palette, style.ACTIVE verwittert sie wie im Kit).
"""
import importlib
import math
import os
import random
import sys
import types

import bmesh
import bpy
from mathutils import Matrix, Vector

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
_cands = [os.path.join(_here, "..", ".."), os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
TOOLS = os.path.join(PROJ, "tools", "blender")
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)
import style
style.ACTIVE = True
import make_suburbs_kit as kit
importlib.reload(kit)
lp = kit.lp
OUT_DIR = os.path.join(PROJ, "docs", "devlog", "props-muster")
SCENE_NAME = "Muster_Props"
DO_RENDER = bool(globals().get("MUSTER_RENDER", True))


def M(key, hex_value):
    return kit.M("mu_" + key, hex_value)


# ---------------------------------------------------------------- Farben (Palette-Familie des Kits)
P = dict(
    paint="#4E6A80", paint_d="#3B5163", paint_f="#7890A0",
    rust="#7A4A32", rust_d="#5A3424", glass="#1E262D", glass_l="#5C7480", tire="#2B2D31", rim="#A9ACA8",
    iron="#3A3A3C", steel="#8A8F96", steel_d="#5A6068", head="#F1E6C4", tail="#C8463C", plate="#D8D2C0",
    canvas="#6B6A4A", canvas_d="#55543A",
    plaster="#C9B48F", plaster2="#BFA27A", plaster_d="#A88F69", brick="#8A4F3B", brick_d="#683A2D",
    stone="#77706A", stone_d="#5E5852", stone_l="#8E877E", frame="#E6DED0", accent="#5F7A5A", accent_d="#4A6046",
    roof="#8A4B38", roof_d="#6E3A2C", roof_l="#9C5A43", concrete="#9C978C",
    wood="#8A6440", wood_d="#4A3424", wood_m="#6E5038", wood_l="#A98458",
    leaf_d="#344F24", leaf="#4F7A30", leaf_l="#7A9E40", moss="#5D6B35", bark="#5E4430", bark_d="#463222",
    fence_w="#DCD2BA", fence_g="#BBA98A",
    hay="#C9A85A", hay_d="#A88A45", hay_l="#D8BE74", wrap="#B7B9A2", wrap_d="#8F927C", twine="#A9602F",
    metal="#7D7B76", metal_d="#504D49", soil="#4A3A2A", flower="#C8463C",
)


def m(key):
    return M(key, P[key])


# ---------------------------------------------------------------- Bauteile mit Bevel (1 Segment, flach)
COLL = None
PARTS = []          # Teile des gerade gebauten Props (für die Zählung)


def _bevel(bm, width, angle=30):
    if width <= 0:
        return
    edges = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > math.radians(angle)]
    if edges:
        bmesh.ops.bevel(bm, geom=edges, offset=width, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)


def _obj(name, bm, mats, loc, rot, parent, tone=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    COLL.objects.link(o)
    o.location = loc
    o.rotation_euler = tuple(math.radians(a) for a in rot)
    if parent is not None:
        o.parent = parent
    mats = mats if isinstance(mats, (list, tuple)) else [mats]
    for mt in mats:
        me.materials.append(mt)
    for p in me.polygons:
        p.use_smooth = False
        if tone is not None and len(mats) > 1:
            p.material_index = max(0, min(len(mats) - 1, tone(p)))
    PARTS.append(o)
    return o


def box(name, size, loc, mat, bevel=0.02, rot=(0, 0, 0), parent=None, taper=1.0, tone=None):
    """Quader (Blender-Größe x, y, z), Mitte bei loc. taper < 1 verjüngt die Oberseite."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
        if v.co.z > 0 and taper != 1.0:
            v.co.x *= taper
            v.co.y *= taper
    _bevel(bm, min(bevel, 0.4 * min(size)))
    return _obj(name, bm, mat, loc, rot, parent, tone)


def cyl(name, r, h, loc, mat, verts=8, r2=None, bevel=0.0, rot=(0, 0, 0), parent=None, caps=True, tone=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=verts, radius1=r,
                          radius2=r if r2 is None else max(r2, 0.0), depth=h)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    _bevel(bm, min(bevel, 0.3 * r), angle=50)
    return _obj(name, bm, mat, loc, rot, parent, tone)


def prism(name, prof, hw, loc, mat, bevel=0.0, rot=(0, 0, 0), parent=None, tone=None):
    """Profil (y, z) entlang X extrudiert. hw: halbe Breite, Zahl oder (hw_unten, hw_oben, z_unten, z_oben)."""
    def half(z):
        if not isinstance(hw, tuple):
            return hw
        a, b, z0, z1 = hw
        t = 0.0 if z1 == z0 else max(0.0, min(1.0, (z - z0) / (z1 - z0)))
        return a + (b - a) * t
    bm = bmesh.new()
    left = [bm.verts.new((-half(z), y, z)) for y, z in prof]
    right = [bm.verts.new((half(z), y, z)) for y, z in prof]
    bm.faces.new(right)
    bm.faces.new(list(reversed(left)))
    n = len(prof)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([left[i], left[j], right[j], right[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    _bevel(bm, bevel)
    return _obj(name, bm, mat, loc, rot, parent, tone)


def blob(name, radii, loc, mats, seed=0, jit=0.14, subdiv=2, parent=None, rot=(0, 0, 0), squash_below=None):
    """Kantiger Klumpen (Ikosphäre mit Versatz). mats = [dunkel, mittel, hell]: Töne nach Flächenneigung."""
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    for v in bm.verts:
        k = 1.0 + rng.uniform(-jit, jit)
        v.co.x *= radii[0] * k
        v.co.y *= radii[1] * k
        v.co.z *= radii[2] * k
        if squash_below is not None and v.co.z < squash_below:
            v.co.z = squash_below + (v.co.z - squash_below) * 0.35
    trng = random.Random(seed + 99)

    def tone(p):
        nz = p.normal.z + trng.uniform(-0.12, 0.12)
        return 0 if nz < -0.1 else (2 if nz > 0.55 else 1)
    return _obj(name, bm, mats, loc, rot, parent, tone)


def patch(name, r, loc, mat, n=7, seed=0, h=0.03, parent=None):
    """Flacher, unregelmäßiger Fladen am Boden (loses Heu, Laub, Erde)."""
    rng = random.Random(seed)
    bm = bmesh.new()
    vs = [bm.verts.new((math.cos(2 * math.pi * i / n) * r * rng.uniform(0.6, 1.15),
                        math.sin(2 * math.pi * i / n) * r * rng.uniform(0.6, 1.15), 0.0)) for i in range(n)]
    f = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    for v in [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]:
        v.co.z = h
        v.co.x *= 0.9
        v.co.y *= 0.9
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat, loc, (0, 0, 0), parent)


def loft(name, rings, loc, mat, sides=6, parent=None, tone=None):
    """Stamm: rings = [(z, r, dx, dy), ...]."""
    bm = bmesh.new()
    rs = []
    for z, r, dx, dy in rings:
        rs.append([bm.verts.new((dx + math.cos(2 * math.pi * i / sides) * r, dy + math.sin(2 * math.pi * i / sides) * r, z))
                   for i in range(sides)])
    for k in range(len(rs) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new([rs[k][i], rs[k][j], rs[k + 1][j], rs[k + 1][i]])
    bm.faces.new(rs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat, loc, (0, 0, 0), parent, tone)


def seg(name, p0, p1, w, h, mat, parent=None, bevel=0.0):
    """Quader von p0 nach p1 (Blender-Punkte), Querschnitt w x h."""
    a, b = Vector(p0), Vector(p1)
    d = b - a
    o = box(name, (w, d.length, h), (a + b) / 2, mat, bevel=bevel, parent=parent)
    o.rotation_euler = d.to_track_quat('Y', 'Z').to_euler()
    return o


def root(name):
    o = bpy.data.objects.new(name, None)
    COLL.objects.link(o)
    o.empty_display_size = 0.3
    return o


def finish(r, name=None):
    """Fügt alle Mesh-Kinder zu einem Mesh zusammen. Gibt (Objekt, Anzahl Teile) zurück."""
    kids = [c for c in r.children_recursive if c.type == 'MESH']
    n = len(kids)
    if not kids:
        return None, 0
    with bpy.context.temp_override(active_object=kids[0], object=kids[0], selected_objects=kids,
                                   selected_editable_objects=kids):
        bpy.ops.object.join()
    o = kids[0]
    o.name = name or (r.name + "_Mesh")
    o.data.name = o.name
    return o, n


# ================================================================ 1) Auto (Kombi)

def build_car():
    PARTS.clear()
    r = root("New_Car_Kombi")
    paint, paint_d, paint_f = m("paint"), m("paint_d"), m("paint_f")
    rust, rust_d, glass = m("rust"), m("rust_d"), m("glass")
    # Unterbau: Haube schräg, Heck senkrecht; Rost-/Schwellerton unten per Fläche
    prof = [(-2.22, 0.36), (2.2, 0.36), (2.22, 0.95), (2.12, 1.02), (-0.95, 1.02), (-2.08, 0.88), (-2.26, 0.66)]
    prism("Body", prof, (0.9, 0.86, 0.36, 1.02), (0, 0, 0), [paint, paint_d], bevel=0.035, parent=r,
          tone=lambda p: 1 if p.normal.z < -0.5 else 0)
    # Glasaufbau: Seiten, Front- und Heckscheibe Glas, Dach Lack
    gh = [(-0.95, 1.0), (-0.22, 1.5), (1.92, 1.52), (2.12, 1.0)]
    prism("Greenhouse", gh, (0.84, 0.69, 1.0, 1.52), (0, 0, 0), [glass, paint], bevel=0.03, parent=r,
          tone=lambda p: 1 if p.normal.z > 0.93 else 0)
    # Säulen B und C, Dachkante
    for s in (-1, 1):
        for y in (0.55, 1.45):
            box("Pillar", (0.04, 0.12, 0.5), (s * 0.79, y, 1.26), paint, bevel=0, rot=(0, s * 16, 0), parent=r)
    # verblichenes Dach und Rost auf Haube
    for x0 in (-0.35, 0.15):
        seg("Glare", (x0, -0.86, 1.07), (x0 + 0.18, -0.36, 1.42), 0.1, 0.01, m("glass_l"), parent=r)
    box("Roof_Faded", (1.0, 1.3, 0.02), (0.15, 1.05, 1.525), paint_f, bevel=0, parent=r)
    box("Rust_Hood", (0.55, 0.42, 0.02), (0.3, -1.6, 0.96), rust, bevel=0, rot=(-6.5, 0, 8), parent=r)
    box("Rust_Hood2", (0.22, 0.18, 0.02), (0.05, -1.9, 0.935), rust_d, bevel=0, rot=(-6.5, 0, -12), parent=r)
    # Kotflügel (Radläufe) breiter als der Körper
    for y in (-1.35, 1.4):
        prism("Fender", [(y - 0.55, 0.36), (y + 0.55, 0.36), (y + 0.4, 0.8), (y - 0.4, 0.8)], 0.94, (0, 0, 0),
              paint_d, bevel=0.03, parent=r)
    # Rost an der Schwelle und hinten am Kotflügel, Delle in der Tür
    for s in (-1, 1):
        box("Rocker_Rust", (0.03, 1.3, 0.12), (s * 0.905, 0.05, 0.44), rust_d, bevel=0, parent=r)
        box("Door_Seam", (0.02, 0.03, 0.55), (s * 0.9, -0.35, 0.72), m("iron"), bevel=0, parent=r)
        box("Handle", (0.03, 0.14, 0.04), (s * 0.91, -0.15, 0.9), m("steel"), bevel=0, parent=r)
        box("Mirror", (0.16, 0.08, 0.12), (s * 0.97, -0.86, 1.08), paint_d, bevel=0.015, parent=r)
        box("Mirror_Arm", (0.12, 0.04, 0.04), (s * 0.88, -0.86, 1.04), m("iron"), bevel=0, parent=r)
    box("Rust_Quarter", (0.03, 0.45, 0.22), (0.905, 1.95, 0.62), rust, bevel=0, parent=r)
    box("Dent", (0.03, 0.5, 0.25), (-0.9, 0.4, 0.68), paint_f, bevel=0, parent=r)
    # Räder: Reifen + Felge
    for s in (-1, 1):
        for y in (-1.35, 1.4):
            cyl("Tire", 0.37, 0.24, (s * 0.84, y, 0.37), m("tire"), verts=10, rot=(0, 90, 0), parent=r)
            cyl("Rim", 0.2, 0.04, (s * 0.965, y, 0.37), m("rim"), verts=8, rot=(0, 90, 0), parent=r)
    # Stoßstangen, Grill, Lichter, Kennzeichen
    for y in (-2.3, 2.27):
        box("Bumper", (1.86, 0.16, 0.2), (0, y, 0.48), m("iron"), bevel=0.03, parent=r)
    box("Grille", (1.0, 0.04, 0.16), (0, -2.24, 0.72), m("iron"), bevel=0, parent=r)
    for s in (-1, 1):
        box("Headlight", (0.3, 0.05, 0.13), (s * 0.66, -2.235, 0.74), m("head"), bevel=0, parent=r)
        box("Taillight", (0.16, 0.05, 0.28), (s * 0.74, 2.235, 0.8), m("tail"), bevel=0, parent=r)
    box("Plate", (0.42, 0.03, 0.11), (0, -2.39, 0.5), m("plate"), bevel=0, parent=r)
    # Dachträger mit Gepäck
    rack = m("iron")
    for s in (-1, 1):
        box("Rack_Rail", (0.05, 2.0, 0.05), (s * 0.6, 0.85, 1.6), rack, bevel=0, parent=r)
    for y in (0.05, 0.85, 1.65):
        box("Rack_Bar", (1.3, 0.05, 0.04), (0, y, 1.62), rack, bevel=0, parent=r)
    box("Luggage", (0.75, 0.85, 0.3), (0.12, 0.65, 1.79), m("canvas"), bevel=0.05, rot=(0, 0, 7), parent=r)
    box("Strap", (0.82, 0.06, 0.32), (0.12, 0.65, 1.79), m("canvas_d"), bevel=0, rot=(0, 0, 7), parent=r)
    box("Jerrycan", (0.18, 0.4, 0.32), (-0.42, 1.6, 1.8), m("accent_d"), bevel=0.02, parent=r)
    return r


# ================================================================ 2) Haus mit Fassaden-Obergeschoss

def window(parent, side, along, z, w, h, W, D, shutters=None, sill=True, open_shutter=False):
    """Fenster außen auf der Wand: Rahmen, Scheibe, Sims, Läden. side: front (-Y), back, left (-X), right."""
    frame, pane, stone = m("frame"), m("glass"), m("concrete")
    if side in ("front", "back"):
        s = -1 if side == "front" else 1
        y = s * (D / 2 + 0.03)
        box("Win_Frame", (w + 0.16, 0.06, h + 0.16), (along, y, z), frame, bevel=0, parent=parent)
        box("Win_Pane", (w, 0.08, h), (along, y + s * 0.005, z), pane, bevel=0, parent=parent)
        box("Win_Cross", (0.05, 0.1, h), (along, y + s * 0.01, z), frame, bevel=0, parent=parent)
        if sill:
            box("Win_Sill", (w + 0.3, 0.2, 0.07), (along, y + s * 0.08, z - h / 2 - 0.1), stone, bevel=0.015, parent=parent)
        if shutters:
            for k in (-1, 1):
                if open_shutter and k > 0:
                    box("Shutter", (0.05, w * 0.5, h + 0.05), (along + w * 0.55 + 0.1, y + s * w * 0.3, z - 0.05),
                        shutters, bevel=0, rot=(0, 0, -s * 30), parent=parent)
                else:
                    box("Shutter", (w * 0.5, 0.06, h + 0.08), (along + k * (w * 0.75 + 0.1), y, z), shutters, bevel=0, parent=parent)
    else:
        s = -1 if side == "left" else 1
        x = s * (W / 2 + 0.03)
        box("Win_Frame", (0.06, w + 0.16, h + 0.16), (x, along, z), frame, bevel=0, parent=parent)
        box("Win_Pane", (0.08, w, h), (x + s * 0.005, along, z), pane, bevel=0, parent=parent)
        box("Win_Cross", (0.1, 0.05, h), (x + s * 0.01, along, z), frame, bevel=0, parent=parent)
        if sill:
            box("Win_Sill", (0.2, w + 0.3, 0.07), (x + s * 0.08, along, z - h / 2 - 0.1), stone, bevel=0.015, parent=parent)
        if shutters:
            for k in (-1, 1):
                box("Shutter", (0.06, w * 0.5, h + 0.08), (x, along + k * (w * 0.75 + 0.1), z), shutters, bevel=0, parent=parent)


def build_house():
    W, D, H, H2 = 9.0, 8.0, 3.0, 2.5
    ground = root("New_House_Ground")
    upper = root("New_House_Upper")
    PARTS.clear()
    plaster, plaster2 = m("plaster"), m("plaster2")
    sh = m("accent")
    # ---- Erdgeschoss (begehbar, 3 m)
    box("Plinth", (W + 0.12, D + 0.12, 0.5), (0, 0, 0.25), [m("stone"), m("stone_d")], bevel=0.03, parent=ground,
        tone=lambda p: 1 if p.normal.z < 0.5 and abs(p.normal.x) > 0.5 else 0)
    box("Walls", (W, D, H), (0, 0, H / 2), plaster, bevel=0.03, parent=ground)
    # Putzschäden mit Ziegel, Feuchtefleck am Sockel, Moos
    box("Peel_Brick", (0.9, 0.04, 0.5), (-3.4, -D / 2 - 0.005, 2.35), m("brick"), bevel=0, rot=(0, 8, 0), parent=ground)
    box("Peel_Brick", (0.04, 0.7, 0.45), (-W / 2 - 0.005, 1.8, 0.95), m("brick_d"), bevel=0, rot=(-6, 0, 0), parent=ground)
    box("Damp", (2.4, 0.03, 0.35), (2.6, -D / 2 - 0.004, 0.62), m("plaster_d"), bevel=0, parent=ground)
    box("Damp", (0.03, 3.0, 0.3), (-W / 2 - 0.004, -1.0, 0.6), m("plaster_d"), bevel=0, parent=ground)
    box("Moss", (1.4, 0.08, 0.12), (-2.8, -D / 2 - 0.05, 0.05), m("moss"), bevel=0, parent=ground)
    # Fenster EG
    for x in (-2.7, 2.7):
        window(ground, "front", x, 1.6, 1.1, 1.2, W, D, sh, open_shutter=(x > 0))
    window(ground, "left", -1.0, 1.6, 1.1, 1.2, W, D, sh)
    window(ground, "right", 0.0, 1.6, 1.1, 1.2, W, D, sh)
    window(ground, "back", 0.0, 1.6, 1.1, 1.2, W, D)
    # Tür, Stufen, Vordach mit Konsolen, Lampe, Hausnummer
    box("Door_Frame", (1.3, 0.08, 2.4), (0, -D / 2 - 0.03, 1.2), m("wood_d"), bevel=0, parent=ground)
    box("Door", (1.0, 0.1, 2.2), (0, -D / 2 - 0.04, 1.1), m("accent_d"), bevel=0.01, parent=ground)
    box("Door_Panel", (0.7, 0.12, 0.7), (0, -D / 2 - 0.045, 1.55), sh, bevel=0, parent=ground)
    box("Door_Panel", (0.7, 0.12, 0.6), (0, -D / 2 - 0.045, 0.65), sh, bevel=0, parent=ground)
    box("Step", (1.8, 0.7, 0.18), (0, -D / 2 - 0.35, 0.09), m("concrete"), bevel=0.02, parent=ground)
    box("Step", (1.4, 0.4, 0.16), (0, -D / 2 - 0.2, 0.26), m("stone_l"), bevel=0.02, parent=ground)
    prism("Canopy", [(-D / 2, 2.62), (-D / 2 - 1.0, 2.5), (-D / 2 - 1.0, 2.56), (-D / 2, 2.78)], 1.0, (0, 0, 0),
          m("roof_d"), bevel=0.015, parent=ground)
    for s in (-1, 1):
        prism("Bracket", [(-D / 2, 2.1), (-D / 2, 2.55), (-D / 2 - 0.7, 2.5)], 0.04, (s * 0.85, 0, 0), m("wood_d"), parent=ground)
    box("Lamp", (0.16, 0.12, 0.22), (0.95, -D / 2 - 0.08, 2.0), m("iron"), bevel=0.01, parent=ground)
    box("HouseNo", (0.22, 0.03, 0.16), (-0.95, -D / 2 - 0.02, 1.9), m("frame"), bevel=0, parent=ground)
    # Fallrohr unten
    box("Downpipe", (0.09, 0.09, H), (-W / 2 - 0.06, -D / 2 - 0.08, H / 2), m("steel_d"), bevel=0, parent=ground)
    box("Downpipe_Foot", (0.1, 0.3, 0.08), (-W / 2 - 0.06, -D / 2 - 0.2, 0.05), m("steel_d"), bevel=0, parent=ground)
    n_ground = len(PARTS)

    # ---- Obergeschoss (nur Fassade) + Dach: blendet der Cutaway aus
    z0 = H
    box("Cornice", (W + 0.22, D + 0.22, 0.2), (0, 0, z0 + 0.08), m("frame"), bevel=0.02, parent=upper)
    box("Upper_Walls", (W, D, H2), (0, 0, z0 + H2 / 2 + 0.1), plaster2, bevel=0.03, parent=upper)
    zt = z0 + H2 + 0.1
    box("Eaves_Band", (W + 0.12, D + 0.12, 0.14), (0, 0, zt - 0.05), m("plaster_d"), bevel=0.01, parent=upper)
    box("Peel", (0.7, 0.04, 0.45), (3.3, -D / 2 - 0.005, zt - 0.7), m("brick"), bevel=0, rot=(0, -10, 0), parent=upper)
    wz = z0 + 1.35
    for x in (-2.7, 2.7):
        window(upper, "front", x, wz, 1.0, 1.1, W, D, sh)
    window(upper, "left", -1.0, wz, 1.0, 1.1, W, D, sh)
    window(upper, "right", 0.0, wz, 1.0, 1.1, W, D)
    window(upper, "back", -1.5, wz, 1.0, 1.1, W, D)
    # Balkon mit Balkontür in der Mitte
    box("BalconyDoor", (0.9, 0.08, 1.9), (0, -D / 2 - 0.03, z0 + 1.15), m("glass"), bevel=0, parent=upper)
    box("BalconyDoor_Frame", (1.1, 0.06, 2.05), (0, -D / 2 - 0.02, z0 + 1.18), m("frame"), bevel=0, parent=upper)
    box("Balcony_Slab", (2.4, 1.0, 0.14), (0, -D / 2 - 0.5, z0 + 0.15), m("concrete"), bevel=0.02, parent=upper)
    for i in range(6):
        x = -1.1 + i * 0.44
        box("Rail_Post", (0.04, 0.04, 0.85), (x, -D / 2 - 0.95, z0 + 0.65), m("iron"), bevel=0, parent=upper)
    box("Rail_Top", (2.4, 0.07, 0.05), (0, -D / 2 - 0.95, z0 + 1.08), m("iron"), bevel=0, parent=upper)
    for s in (-1, 1):
        box("Rail_Side", (0.05, 0.95, 0.05), (s * 1.18, -D / 2 - 0.5, z0 + 1.08), m("iron"), bevel=0, parent=upper)
    cyl("Pot", 0.17, 0.25, (0.8, -D / 2 - 0.5, z0 + 0.35), m("brick"), verts=7, r2=0.13, parent=upper)
    blob("Plant", (0.25, 0.25, 0.22), (0.8, -D / 2 - 0.5, z0 + 0.6), [m("leaf_d"), m("leaf"), m("leaf_l")], seed=3, subdiv=1, parent=upper)
    # Dach: Satteldach als zwei Platten mit Ziegelreihen, Giebelwände, Ortgang, First, Rinne
    rh = 2.4
    slope = math.atan2(rh, D / 2)
    sl_len = math.hypot(D / 2, rh) + 0.55
    gable_prof = [(-D / 2, zt), (D / 2, zt), (0, zt + rh)]
    prism("Gable", gable_prof, W / 2, (0, 0, 0), plaster2, parent=upper)
    for s in (-1, 1):
        cy = s * (D / 4 + 0.22 * math.cos(slope))
        cz = zt + rh / 2 - 0.22 * math.sin(slope) + 0.08
        box("Roof", (W + 0.8, sl_len, 0.14), (0, cy, cz), [m("roof"), m("roof_d")], bevel=0.02,
            rot=(-math.degrees(s * slope), 0, 0), parent=upper, tone=lambda p: 1 if p.normal.z < 0.3 else 0)
        # Ziegelreihen (dunkler Absatz)
        for k in range(4):
            t = -sl_len / 2 + 0.6 + k * (sl_len - 1.0) / 3.5
            py = cy + s * t * math.cos(slope)
            pz = cz - t * math.sin(slope) + 0.08
            box("Tile_Row", (W + 0.78, 0.1, 0.05), (0, py, pz), m("roof_d") if k % 2 else m("roof_l"), bevel=0,
                rot=(-math.degrees(s * slope), 0, 0), parent=upper)
        # Rinne an der Traufe
        ey = s * (D / 2 + 0.52)
        box("Gutter", (W + 0.8, 0.14, 0.12), (0, ey, zt - 0.28), m("steel_d"), bevel=0, parent=upper)
    for s in (-1, 1):
        for t in (-1, 1):
            a = Vector((s * (W / 2 + 0.42), t * (D / 2 + 0.55), zt - 0.2))
            b = Vector((s * (W / 2 + 0.42), 0, zt + rh + 0.12))
            seg("Barge", a, b, 0.08, 0.22, m("wood_d"), parent=upper)
    box("Ridge", (W + 0.85, 0.22, 0.22), (0, 0, zt + rh + 0.12), m("roof_d"), bevel=0.02, rot=(45, 0, 0), parent=upper)
    # Moos und fehlende Ziegel
    box("Roof_Moss", (1.6, 1.1, 0.03), (2.6, -2.9, zt + 0.95), m("moss"), bevel=0, rot=(math.degrees(slope), 0, 10), parent=upper)
    box("Roof_Hole", (0.7, 0.5, 0.03), (-1.6, -1.6, zt + 1.62), m("iron"), bevel=0, rot=(math.degrees(slope), 0, -5), parent=upper)
    # Gaube auf der Vorderseite
    gx, gy = -2.4, -2.1
    gz = zt + rh * (1 - abs(gy) / (D / 2))
    box("Dormer", (1.5, 1.6, 1.2), (gx, gy, gz + 0.2), plaster2, bevel=0.02, parent=upper)
    # Gaubendach: First quer zum Hauptfirst (Prisma um 90° gedreht)
    prism("Dormer_Roof", [(-0.98, 0), (0.98, 0), (0, 0.62)], 0.98, (gx, gy - 0.05, gz + 0.78), [m("roof"), m("roof_d")],
          bevel=0.02, rot=(0, 0, 90), parent=upper, tone=lambda p: 1 if abs(p.normal.y) > 0.9 else 0)
    box("Dormer_Win", (0.7, 0.06, 0.6), (gx, gy - 0.82, gz + 0.25), m("glass"), bevel=0, parent=upper)
    box("Dormer_Frame", (0.86, 0.05, 0.76), (gx, gy - 0.81, gz + 0.25), m("frame"), bevel=0, parent=upper)
    # Schornstein mit Kappe und Antenne
    cx, cy = 2.4, 1.4
    cz0 = zt + rh * (1 - cy / (D / 2)) - 0.3
    box("Chimney", (0.7, 0.7, 1.9), (cx, cy, cz0 + 0.95), [m("brick"), m("brick_d")], bevel=0.02, parent=upper,
        tone=lambda p: 1 if p.normal.x < -0.5 or p.normal.y > 0.5 else 0)
    box("Chimney_Cap", (0.86, 0.86, 0.12), (cx, cy, cz0 + 1.95), m("concrete"), bevel=0.02, parent=upper)
    box("Chimney_Soot", (0.4, 0.4, 0.04), (cx, cy, cz0 + 2.02), m("iron"), bevel=0, parent=upper)
    box("Antenna", (0.04, 0.04, 1.2), (cx + 0.3, cy + 0.3, cz0 + 2.5), m("steel"), bevel=0, parent=upper)
    for k, wdt in enumerate((0.9, 0.6)):
        box("Antenna_Bar", (wdt, 0.03, 0.03), (cx + 0.3, cy + 0.3, cz0 + 2.75 + k * 0.3), m("steel"), bevel=0, rot=(0, 0, 25), parent=upper)
    box("Downpipe_Up", (0.09, 0.09, H2 + 0.5), (-W / 2 - 0.06, -D / 2 - 0.08, z0 + (H2 + 0.3) / 2), m("steel_d"), bevel=0, parent=upper)
    n_upper = len(PARTS) - n_ground
    return ground, upper, n_ground, n_upper


# ================================================================ 3) Busch und Laubbaum

def build_bush():
    PARTS.clear()
    r = root("New_Bush")
    g = [m("leaf_d"), m("leaf"), m("leaf_l")]
    for i, (rad, pos) in enumerate((((0.62, 0.58, 0.45), (0.0, 0.0, 0.42)), ((0.5, 0.46, 0.4), (0.58, 0.18, 0.34)),
                                    ((0.5, 0.52, 0.42), (-0.55, 0.22, 0.33)), ((0.44, 0.42, 0.36), (0.3, -0.42, 0.3)),
                                    ((0.46, 0.44, 0.38), (-0.3, -0.38, 0.32)), ((0.4, 0.38, 0.34), (0.05, 0.12, 0.8)))):
        blob("Clump", rad, pos, g, seed=11 + i * 7, jit=0.2, squash_below=-0.45, parent=r)
    br = m("bark_d")
    for a, ln in ((30, 0.45), (150, 0.4), (260, 0.35)):
        t = math.radians(a)
        seg("Twig", (0.3 * math.cos(t), 0.3 * math.sin(t), 0.3), ((0.3 + ln) * math.cos(t), (0.3 + ln) * math.sin(t), 0.62),
            0.035, 0.035, br, parent=r)
    blob("Flowers", (0.12, 0.12, 0.06), (0.6, -0.2, 0.68), [m("flower"), m("flower"), m("plate")], seed=4, subdiv=1, parent=r)
    blob("Flowers", (0.1, 0.1, 0.05), (-0.5, -0.1, 0.7), [m("flower"), m("flower"), m("plate")], seed=5, subdiv=1, parent=r)
    return r


def build_tree():
    PARTS.clear()
    r = root("New_Tree_Leaf")
    bark = [m("bark"), m("bark_d"), m("moss")]
    rng = random.Random(7)
    loft("Trunk", [(0.0, 0.32, 0, 0), (0.3, 0.22, 0.02, 0), (1.5, 0.18, 0.1, 0.05), (2.9, 0.14, -0.05, 0.1)], (0, 0, 0),
         bark, sides=6, parent=r, tone=lambda p: 2 if (p.normal.x < -0.5 and p.center.z < 1.3) else (1 if rng.random() < 0.3 else 0))
    for a in (20, 140, 250):
        t = math.radians(a)
        seg("Root", (0.12 * math.cos(t), 0.12 * math.sin(t), 0.2), (0.45 * math.cos(t), 0.45 * math.sin(t), 0.03),
            0.17, 0.12, m("bark_d"), parent=r)
    # Ast-Ansätze (einer abgebrochen, unter der Krone)
    for p0, p1, w in (((0.08, 0.03, 1.9), (0.7, 0.2, 2.6), 0.1), ((-0.02, 0.06, 2.1), (-0.6, -0.35, 2.8), 0.09),
                      ((0.0, 0.1, 2.4), (0.1, 0.7, 3.0), 0.08), ((0.1, -0.02, 1.2), (0.42, -0.3, 1.42), 0.08)):
        seg("Branch", p0, p1, w, w, m("bark"), parent=r)
    g = [m("leaf_d"), m("leaf"), m("leaf_l")]
    for i, (rad, pos) in enumerate((((1.4, 1.3, 1.0), (0.0, 0.05, 3.75)), ((0.95, 0.9, 0.8), (0.95, 0.35, 3.35)),
                                    ((0.95, 1.0, 0.78), (-0.9, -0.35, 3.45)), ((0.85, 0.8, 0.7), (0.15, 0.95, 3.25)),
                                    ((0.8, 0.85, 0.7), (-0.2, 0.25, 4.45)))):
        blob("Crown", rad, pos, g, seed=31 + i * 5, jit=0.22, squash_below=-0.5, parent=r)
    return r


# ================================================================ 4) Schuppen

def build_shed():
    PARTS.clear()
    r = root("New_Shed")
    W, D, HF, HB = 2.6, 2.0, 2.2, 1.8
    wood, wood_m, wood_l, wood_d = m("wood"), m("wood_m"), m("wood_l"), m("wood_d")
    prism("Walls", [(-D / 2, 0), (D / 2, 0), (D / 2, HB), (-D / 2, HF)], W / 2, (0, 0, 0), wood_d, bevel=0.02, parent=r)
    # Bretter vorne links der Tür (drei Töne)
    tones = [wood, wood_m, wood_l, wood_m, wood]
    for i in range(5):
        x = -W / 2 + 0.13 + i * 0.26
        hgt = HF - 0.05 - (0.12 if i == 3 else 0)
        box("Plank", (0.24, 0.04, hgt), (x, -D / 2 - 0.02, hgt / 2), tones[i], bevel=0, parent=r)
    # Stülpschalung an den Seiten
    for s in (-1, 1):
        for k in range(5):
            z = 0.2 + k * 0.33
            box("Clap", (0.04, D + 0.02, 0.3), (s * (W / 2 + 0.02), 0, z), tones[(k + (s > 0)) % 5], bevel=0,
                rot=(0, s * 8, 0), parent=r)
    for x in (-W / 2, W / 2):
        for y in (-D / 2, D / 2):
            box("Corner", (0.1, 0.1, HF if y < 0 else HB), (x, y, (HF if y < 0 else HB) / 2), wood_d, bevel=0, parent=r)
    # Tür mit Z-Strebe, Bändern, Riegel
    dx = 0.62
    box("Door", (0.86, 0.05, 1.9), (dx, -D / 2 - 0.035, 0.97), wood_l, bevel=0, parent=r)
    for z in (0.35, 1.6):
        box("Door_Ledge", (0.8, 0.04, 0.12), (dx, -D / 2 - 0.07, z), wood_m, bevel=0, parent=r)
    seg("Door_Brace", (dx - 0.32, -D / 2 - 0.07, 0.42), (dx + 0.32, -D / 2 - 0.07, 1.53), 0.1, 0.035, wood_m, parent=r)
    for z in (0.35, 1.6):
        box("Hinge", (0.4, 0.03, 0.06), (dx + 0.25, -D / 2 - 0.095, z), m("iron"), bevel=0, parent=r)
    box("Latch", (0.05, 0.05, 0.16), (dx - 0.33, -D / 2 - 0.1, 1.0), m("rust"), bevel=0, parent=r)
    # kleines Fenster
    box("Win_Frame", (0.04, 0.6, 0.5), (-W / 2 - 0.06, -0.3, 1.45), wood_l, bevel=0, parent=r)
    box("Win_Pane", (0.05, 0.48, 0.38), (-W / 2 - 0.07, -0.3, 1.45), m("glass"), bevel=0, parent=r)
    # Wellblechdach, Pultdach nach hinten
    slope = math.degrees(math.atan2(HF - HB, D))
    rl = D + 0.5
    zc = (HF + HB) / 2 + 0.06
    box("Roof", (W + 0.4, rl, 0.04), (0, 0, zc), m("metal"), bevel=0, rot=(-slope, 0, 0), parent=r)
    for i in range(7):
        x = -W / 2 - 0.1 + i * 0.47
        box("Corrugation", (0.07, rl, 0.04), (x, 0, zc + 0.035), m("metal_d") if i % 2 else m("steel"), bevel=0,
            rot=(-slope, 0, 0), parent=r)
    box("Roof_Rust", (0.9, 0.8, 0.02), (0.5, 0.4, zc - 0.05 + 0.07), m("rust"), bevel=0, rot=(-slope, 0, 6), parent=r)
    box("Roof_Rust", (0.5, 0.6, 0.02), (-0.8, -0.6, zc + 0.1), m("rust_d"), bevel=0, rot=(-slope, 0, -8), parent=r)
    # Schaufel an der Seitenwand
    seg("Shovel_Handle", (-W / 2 - 0.1, 0.45, 0.35), (-W / 2 - 0.1, 0.65, 1.5), 0.04, 0.04, m("wood_l"), parent=r)
    box("Shovel_Grip", (0.04, 0.18, 0.04), (-W / 2 - 0.1, 0.66, 1.53), m("wood_d"), bevel=0, rot=(-10, 0, 0), parent=r)
    box("Shovel_Blade", (0.03, 0.25, 0.32), (-W / 2 - 0.1, 0.42, 0.2), m("steel"), bevel=0, rot=(-10, 0, 0), parent=r)
    return r


# ================================================================ 5) Gartenzaun mit Tor

def picket(name, x, y, z, h, mat, parent, rot=(0, 0, 0), broken=False):
    w = 0.1
    prof = [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)] if broken else \
        [(-w / 2, 0), (w / 2, 0), (w / 2, h - 0.1), (0, h), (-w / 2, h - 0.1)]
    o = prism(name, prof, 0.012, (x, y, z), mat, parent=parent)
    o.rotation_euler = (math.radians(rot[0]), math.radians(rot[1]), math.radians(rot[2] + 90))
    return o


def build_fence():
    PARTS.clear()
    r = root("New_Fence_Gate")
    white, grey, bare, dark = m("fence_w"), m("fence_g"), m("wood"), m("wood_d")
    posts = (-2.9, -0.9, 0.25, 2.25)
    for i, x in enumerate(posts):
        tilt = -15 if i == 3 else 0
        box("Post", (0.12, 0.12, 1.15), (x - (0.09 if i == 3 else 0), 0, 0.575), dark, bevel=0, rot=(tilt, 0, 0), parent=r)
        cyl("Post_Cap", 0.11, 0.1, (x - (0.09 if i == 3 else 0), 0.09 if i == 3 else 0, 1.2), grey, verts=4, r2=0.0,
            rot=(tilt, 0, 45), parent=r)
    # Feld A (gerade)
    pt = [white, grey, white, bare, white, grey, white]
    for z in (0.3, 0.8):
        box("Rail", (2.0, 0.04, 0.08), (-1.9, 0.03, z), dark, bevel=0, parent=r)
    for i in range(7):
        x = -2.72 + i * 0.27
        picket("Slat", x, -0.02, 0.08, 0.62 if i == 4 else 0.95, pt[i], r, broken=(i == 4))
    # Tor, halb offen (Scharnier am Pfosten bei -0.9)
    gate = root("Gate")
    gate.parent = r
    gate.location = (-0.84, 0.0, 0.0)
    gate.rotation_euler = (0, 0, math.radians(-28))
    for z in (0.3, 0.82):
        box("Gate_Rail", (1.02, 0.04, 0.08), (0.55, 0.03, z), grey, bevel=0, parent=gate)
    seg("Gate_Brace", (0.1, 0.06, 0.32), (1.0, 0.06, 0.8), 0.06, 0.035, grey, parent=gate)
    for i in range(4):
        picket("Gate_Slat", 0.17 + i * 0.25, -0.02, 0.1, 0.9, white if i % 2 == 0 else grey, gate)
    for z in (0.3, 0.82):
        box("Hinge", (0.18, 0.02, 0.05), (0.08, -0.045, z), m("iron"), bevel=0, parent=gate)
    box("Latch", (0.12, 0.03, 0.04), (1.02, -0.045, 0.62), m("rust"), bevel=0, parent=gate)
    # Feld B, schief (kippt nach hinten)
    lean = root("Lean")
    lean.parent = r
    lean.location = (1.25, 0.0, 0.0)
    lean.rotation_euler = (math.radians(-15), 0, math.radians(3))
    box("Rail", (2.0, 0.04, 0.08), (0, 0.03, 0.3), dark, bevel=0, parent=lean)
    box("Rail", (2.0, 0.04, 0.08), (0, 0.03, 0.8), dark, bevel=0, rot=(0, -4, 0), parent=lean)
    for i in range(7):
        if i == 2:
            continue                        # fehlende Latte
        x = -0.81 + i * 0.27
        picket("Slat", x, -0.02, 0.08, 0.95, [grey, white, bare, white, grey, white, bare][i], lean,
               rot=(0, 14 if i == 5 else 0, 0))
    # Moos und Grasbüschel am Fuß
    for x in (-2.9, 2.16):
        box("Moss", (0.16, 0.16, 0.12), (x, 0, 0.06), m("moss"), bevel=0, parent=r)
    gr = random.Random(5)
    for x, y in ((-1.5, -0.12), (0.95, -0.15), (1.9, -0.1), (-2.6, 0.15)):
        for k in range(4):
            a = gr.uniform(0, 360)
            cyl("Grass", 0.045, 0.4, (x + gr.uniform(-0.1, 0.1), y + gr.uniform(-0.08, 0.08), 0.17),
                m("leaf_l") if k % 2 else m("leaf"), verts=3, r2=0.0, rot=(gr.uniform(-25, 25), gr.uniform(-25, 25), a), parent=r)
    return r


# ================================================================ 6) Heuballen-Gruppe

def build_hay():
    PARTS.clear()
    r = root("New_Hay_Group")
    hay, hay_d, hay_l = m("hay"), m("hay_d"), m("hay_l")
    stripes = lambda p: 1 if abs(p.normal.x) > 0.9 else (2 if (p.index % 3 == 0) else 0)
    # Rundballen 1: mit Netzbändern, liegt
    cyl("RoundBale", 0.62, 1.15, (-0.85, 0.3, 0.62), [hay, hay_d, hay_l], verts=10, bevel=0.06, rot=(0, 90, 0), parent=r, tone=stripes)
    for dx in (-0.3, 0.3):
        cyl("Net", 0.635, 0.06, (-0.85 + dx, 0.3, 0.62), m("twine"), verts=10, caps=False, rot=(0, 90, 0), parent=r)
    cyl("Swirl", 0.32, 0.04, (-0.85 - 0.58, 0.3, 0.62), hay_d, verts=8, rot=(0, 90, 0), parent=r)
    # Rundballen 2: Silofolie, steht, ein Riss zeigt Heu
    cyl("WrapBale", 0.6, 1.1, (0.55, 1.1, 0.55), [m("wrap"), m("wrap_d"), m("wrap")], verts=10, bevel=0.06, parent=r,
        tone=lambda p: 1 if p.normal.y > 0.5 else (2 if p.normal.z > 0.9 else 0))
    box("Wrap_Tear", (0.45, 0.06, 0.5), (0.38, 0.53, 0.55), hay_l, bevel=0, rot=(0, 0, 18), parent=r)
    box("Wrap_Flap", (0.35, 0.03, 0.4), (0.12, 0.42, 0.22), m("wrap_d"), bevel=0, rot=(75, 0, 30), parent=r)
    cyl("Wrap_Top", 0.38, 0.03, (0.55, 1.1, 1.11), m("wrap_d"), verts=8, parent=r)
    # Rechteckballen: zwei unten nebeneinander, einer quer oben
    bales = (((0.55, -0.72, 0.21), 3, hay), ((0.6, -0.24, 0.21), -4, hay_d), ((0.62, -0.48, 0.62), 86, hay_l))
    for (x, y, z), rz, mt in bales:
        b = root("Bale_Pivot")
        b.parent = r
        b.location = (x, y, z)
        b.rotation_euler = (0, 0, math.radians(rz))
        box("SquareBale", (0.95, 0.46, 0.42), (0, 0, 0), [mt, hay_d], bevel=0.035, parent=b,
            tone=lambda p: 1 if abs(p.normal.x) > 0.9 else 0)
        for dx in (-0.24, 0.24):
            box("Twine", (0.03, 0.48, 0.44), (dx, 0, 0), m("twine"), bevel=0, parent=b)
    # loses Heu am Boden (flache Fladen)
    for i, (x, y, rad) in enumerate(((-0.15, -0.6, 0.55), (-1.4, -0.5, 0.4), (1.45, 0.15, 0.45))):
        patch("LooseHay", rad, (x, y, 0.0), hay_d, seed=70 + i, parent=r)
    # Heugabel steckt im Rundballen
    seg("Fork_Handle", (-0.75, 0.2, 1.12), (-1.05, -0.65, 2.15), 0.05, 0.05, m("wood_l"), parent=r)
    box("Fork_Head", (0.32, 0.06, 0.06), (-0.74, 0.22, 1.16), m("iron"), bevel=0, rot=(0, 0, -18), parent=r)
    return r


# ================================================================ alte Props (bestehende Builder, ohne reset/export)

def _lp_proxy():
    p = types.SimpleNamespace(**{k: getattr(lp, k) for k in dir(lp) if not k.startswith("__")})
    p.reset = lambda: None
    return p


def _load_builder(fname):
    """Führt ein altes Builder-Skript ohne den build_all()-Aufruf aus und gibt den Namensraum zurück."""
    path = os.path.join(TOOLS, fname)
    src = open(path).read()
    lines = src.rstrip().split("\n")
    if lines[-1].strip() == "build_all()":
        lines = lines[:-1]
    ns = {"__file__": path, "__name__": "muster_old_" + fname[:-3]}
    exec(compile("\n".join(lines), path, "exec"), ns)
    return ns


def build_old():
    """Baut die alten Props mit den Originalfunktionen. lp.reset() (löscht alle Objekte!) und FBX-Export werden abgeschaltet."""
    proxy = _lp_proxy()
    ns_props = _load_builder("make_suburbs_props.py")
    ns_val = _load_builder("make_valeria_kit.py")
    kmod = sys.modules["make_suburbs_kit"]
    for ns in (ns_props, ns_val):
        ns["lp"] = proxy
        ns["export"] = lambda root: None
    kmod.lp = proxy
    kmod.export = lambda root: None
    out = {}
    try:

        def grab(key, fn, *a):
            pre = set(bpy.data.objects)
            fn(*a)
            new = [o for o in bpy.data.objects if o not in pre and o.parent is None]
            out[key] = new
        grab("car", ns_props["car"], "Car_Kombi", 1.8, 4.4, 1.5, "#4E6A80")
        grab("house", kmod.house, "Single", 0)
        grab("bush", ns_props["bush"])
        grab("tree", ns_props["tree_leaf"])
        grab("shed", ns_props["shed"])
        grab("fence", ns_props["fence_wood"])
        grab("hay_bale", ns_val["hay_bale"])
        grab("haystack", ns_val["haystack"])
    finally:
        kmod.lp = lp
    # COL_-Quader (Kollision) wären im Render sichtbar
    for objs in out.values():
        for rt in objs:
            for c in list(rt.children_recursive):
                if c.name.startswith("COL_"):
                    bpy.data.objects.remove(c, do_unlink=True)
    for objs in out.values():
        for rt in objs:
            style.finish([rt])   # gleicher Look wie im Export (flach, Versatz)
    return out


# ================================================================ Szene, Licht, Kamera, Render

CAM_FWD = Vector((-math.sin(math.radians(45)) * math.cos(math.radians(50)),
                  -math.cos(math.radians(45)) * math.cos(math.radians(50)),
                  -math.sin(math.radians(50)))).normalized()
SCREEN_RIGHT = Vector((-1, 1, 0)).normalized()


def use_scene():
    global COLL
    sc = bpy.data.scenes.get(SCENE_NAME) or bpy.data.scenes.new(SCENE_NAME)
    win = bpy.context.window or bpy.context.window_manager.windows[0]
    win.scene = sc
    for o in list(sc.collection.all_objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for item in list(block):
            if item.users == 0:
                block.remove(item)
    COLL = sc.collection
    return sc


def _flat_mat(name, hex_value, rough=0.9):
    mt = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mt.use_nodes = True
    bsdf = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = lp.hex_color(hex_value)
    bsdf.inputs['Roughness'].default_value = rough
    return mt


def setup_stage(sc):
    try:
        sc.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.render.film_transparent = False
    try:
        sc.view_settings.view_transform = 'Standard'
        sc.view_settings.look = 'None'
    except TypeError:
        pass
    ee = sc.eevee
    for attr, val in (("taa_render_samples", 64), ("use_gtao", True), ("gtao_distance", 1.5), ("use_shadows", True),
                      ("shadow_ray_count", 2), ("shadow_step_count", 8)):
        if hasattr(ee, attr):
            try:
                setattr(ee, attr, val)
            except Exception:
                pass
    # Welt: kühles, leicht türkises Umgebungslicht für die Schatten
    w = bpy.data.worlds.get("Muster_World") or bpy.data.worlds.new("Muster_World")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (0.34, 0.41, 0.42, 1.0)
    bg.inputs[1].default_value = 0.7
    sc.world = w
    # Sonne: warm, weicher Schatten, von oben links (Bildschirm)
    ld = bpy.data.lights.new("Muster_Sun", 'SUN')
    ld.energy = 4.2
    ld.color = (1.0, 0.86, 0.68)
    ld.angle = math.radians(7)
    sun = bpy.data.objects.new("Muster_Sun", ld)
    COLL.objects.link(sun)
    src = (-SCREEN_RIGHT * 0.9 + Vector((-CAM_FWD.x, -CAM_FWD.y, 0)).normalized() * -0.35 + Vector((0, 0, 1.25))).normalized()
    sun.rotation_euler = (-src).to_track_quat('-Z', 'Y').to_euler()
    # Boden: neutrale Erde
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=2000)
    me = bpy.data.meshes.new("Muster_Ground")
    bm.to_mesh(me)
    bm.free()
    gnd = bpy.data.objects.new("Muster_Ground", me)
    me.materials.append(_flat_mat("Muster_Dirt", "#8C7A5E"))
    COLL.objects.link(gnd)
    cd = bpy.data.cameras.new("Muster_Cam")
    cd.type = 'ORTHO'
    cd.clip_start, cd.clip_end = 0.1, 500
    cam = bpy.data.objects.new("Muster_Cam", cd)
    COLL.objects.link(cam)
    cam.rotation_euler = CAM_FWD.to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    return cam, sun, gnd


def label(text, loc, size):
    cu = bpy.data.curves.new("Lbl_" + text, 'FONT')
    cu.body = text
    cu.size = size
    cu.align_x = 'CENTER'
    cu.extrude = 0.01
    o = bpy.data.objects.new("Lbl_" + text, cu)
    COLL.objects.link(o)
    o.location = loc
    o.rotation_euler = (0, 0, math.atan2(SCREEN_RIGHT.y, SCREEN_RIGHT.x))
    cu.materials.append(_flat_mat("Muster_Label", "#3A2E22"))
    return o


def mesh_objs(roots):
    out = []
    for rt in roots:
        for o in [rt] + list(rt.children_recursive):
            if o.type in ('MESH', 'FONT') and o not in out:
                out.append(o)
    return out


def tris(roots):
    dg = bpy.context.evaluated_depsgraph_get()
    n = 0
    for o in mesh_objs(roots):
        if o.type != 'MESH':
            continue
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        n += len(me.loop_triangles)
        ev.to_mesh_clear()
    return n


def frame_camera(cam, roots, pad=1.12):
    bpy.context.view_layer.update()
    rot = cam.rotation_euler.to_matrix()
    rx, uy, fz = rot @ Vector((1, 0, 0)), rot @ Vector((0, 1, 0)), CAM_FWD
    xs, ys, zs = [], [], []
    for o in mesh_objs(roots):
        mw = o.matrix_world
        pts = [mw @ Vector(c) for c in o.bound_box]
        for p in pts:
            xs.append(p.dot(rx))
            ys.append(p.dot(uy))
            zs.append(p.dot(fz))
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    w, h = max(xs) - min(xs), max(ys) - min(ys)
    cam.data.ortho_scale = max(w, h * 16 / 9) * pad
    cam.location = rx * cx + uy * cy + fz * (min(zs) - 60)


def render(sc, cam, show, path, keep=()):
    for o in list(COLL.all_objects):
        if o.type in ('MESH', 'FONT', 'EMPTY'):
            o.hide_render = True
    vis = set(mesh_objs(show)) | set(keep)
    for rt in show:
        for o in [rt] + list(rt.children_recursive):
            o.hide_render = False
    for o in vis:
        o.hide_render = False
    frame_camera(cam, show)
    sc.render.filepath = path
    with bpy.context.temp_override(scene=sc):
        bpy.ops.render.render(write_still=True)
    print("rendered", path)


def run():
    os.makedirs(OUT_DIR, exist_ok=True)
    sc = use_scene()
    if bpy.data.scenes.get("TestSwitch"):
        bpy.data.scenes.remove(bpy.data.scenes["TestSwitch"])
    cam, sun, gnd = setup_stage(sc)

    report = {}
    new = {}
    r = build_car(); n = len(PARTS); o, _ = finish(r); new["car"] = ([r], n)
    g, u, ng, nu = build_house(); finish(g, "New_House_GroundFloor"); finish(u, "New_House_UpperFacadeRoof")
    new["house"] = ([g, u], ng + nu)
    report["house_split"] = (ng, nu)
    r = build_bush(); n = len(PARTS); finish(r); new["bush"] = ([r], n)
    r = build_tree(); n = len(PARTS); finish(r); new["tree"] = ([r], n)
    r = build_shed(); n = len(PARTS); finish(r); new["shed"] = ([r], n)
    r = build_fence(); n = len(PARTS); finish(r); new["fence"] = ([r], n)
    r = build_hay(); n = len(PARTS); finish(r); new["hay"] = ([r], n)

    try:
        old = build_old()
    except Exception as e:  # alte Builder sind optional
        print("alte Props übersprungen:", e)
        old = {}

    # Paare aufstellen: alt links, neu rechts (aus Kamerasicht); Front zur Kamera (180° gedreht)
    R = SCREEN_RIGHT
    pairs = [
        ("car", ["car"], ["car"], 2.4, 1.6),
        ("house", ["house"], ["house"], 7.6, 3.0),
        ("bush_tree", ["bush", "tree"], ["bush", "tree"], 3.6, 1.0),
        ("shed", ["shed"], ["shed"], 2.6, 1.2),
        ("fence", ["fence"], ["fence"], 3.4, 1.0),
        ("hay", ["hay_bale", "haystack"], ["hay"], 2.8, 1.0),
    ]
    for i, (name, old_keys, new_keys, d, lbl) in enumerate(pairs):
        site = Vector((i * 80.0, 0, 0))
        groups = []
        for side, keys, src in ((-1, old_keys, old), (1, new_keys, None)):
            roots_side = []
            for k_i, k in enumerate(keys):
                rts = old.get(k, []) if src is not None else new[k][0]
                off = (k_i - (len(keys) - 1) / 2) * (2.6 if name == "bush_tree" else 2.2)
                for rt in rts:
                    rt.location = site + R * (side * d + off)
                    rt.rotation_euler = (0, 0, math.radians(180))
                roots_side.extend(rts)
            if roots_side:
                txt = label("alt" if side < 0 else "neu", site + R * side * d + Vector((CAM_FWD.x, CAM_FWD.y, 0)).normalized() * -(d + 1.0) + Vector((0, 0, 0.01)), lbl * 0.55)
                groups.append(roots_side + [txt])
        show = [o for grp in groups for o in grp]
        report[name] = dict(new_tris=sum(tris(new[k][0]) for k in new_keys), new_parts=sum(new[k][1] for k in new_keys),
                            old_tris=sum(tris(old.get(k, [])) for k in old_keys),
                            per_new={k: tris(new[k][0]) for k in new_keys})
        if DO_RENDER:
            render(sc, cam, show, os.path.join(OUT_DIR, name + ".png"), keep=(gnd, sun))
    # Übersicht: alle neuen Props nebeneinander
    site = Vector((0, 120.0, 0))
    F = Vector((CAM_FWD.x, CAM_FWD.y, 0)).normalized()
    rows = ((7.0, [("house", 6.0), ("shed", 2.0), ("tree", 2.0)]),
            (-3.5, [("car", 2.6), ("fence", 3.0), ("hay", 1.8), ("bush", 1.0)]))
    allroots = []
    for depth, row in rows:
        total = sum(2 * h for _, h in row) + 1.0 * (len(row) - 1)
        pos = -total / 2
        for k, half in row:
            pos += half
            for rt in new[k][0]:
                rt.location = site + R * pos + F * depth
                rt.rotation_euler = (0, 0, math.radians(180))
                allroots.append(rt)
            pos += half + 1.0
    if DO_RENDER:
        render(sc, cam, allroots, os.path.join(OUT_DIR, "all_samples.png"), keep=(gnd, sun))
    for k, v in report.items():
        print(k, v)
    return report


REPORT = run()
