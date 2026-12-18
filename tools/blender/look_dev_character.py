"""Charakter-Prototyp im neuen Stil (klobig, grob facettiert, große Ausrüstung). Statisch, ohne Rig.

Nutzung in Blender, nach look_dev.py: exec(open(pfad).read()). Baut `Hero` und `Raider` in die Szene.
Figur blickt nach Blender -Y (= Unity +Z), Höhe ca. 1,45 m, Ursprung Mitte der Füße.

Stilregeln
- Wenige, große Facetten (6 bis 8 Seiten pro Rundung), flach schattiert.
- Großer Kopf mit Helm oder Kapuze, breiter Torso, kurze, dicke Gliedmaßen, überdimensionierter Rucksack.
- Farbe kommt über Materialnamen (Mat_Skin, Mat_Top, Mat_Pants, Mat_Gear, Mat_Pack, Mat_Helmet), wie bisher für die Färbung in Unity.
"""
import sys, os, math, random, importlib
import bpy
import bmesh
from mathutils import Vector

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp
importlib.reload(lp)


def _mat(prefix, name, hex_value, rough=0.85, metal=0.0):
    return lp.mat(f"{prefix}{name}", hex_value, rough, metal)


def part(name, bm, material, loc, parent, rot=(0, 0, 0), jitter=0.0, seed=0):
    if jitter:
        r = random.Random(seed)
        for v in bm.verts:
            v.co += Vector((r.uniform(-jitter, jitter), r.uniform(-jitter, jitter), r.uniform(-jitter, jitter)))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(material)
    for p in me.polygons:
        p.use_smooth = False
    ob.location = loc
    ob.rotation_euler = rot
    ob.parent = parent
    return ob


def prism(sides, r_bottom, r_top, h, scale=(1, 1), shift_top=(0, 0)):
    """Kegelstumpf mit Fuß bei z=0. scale streckt X/Y (ovaler Querschnitt)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=sides, radius1=r_bottom, radius2=r_top, depth=h)
    for v in bm.verts:
        v.co.z += h / 2
        t = v.co.z / h
        v.co.x = v.co.x * scale[0] + shift_top[0] * t
        v.co.y = v.co.y * scale[1] + shift_top[1] * t
    return bm


def block(w, d, h, taper=1.0, bevel=0.0):
    """Quader, Fuß bei z=0, oben mit Faktor taper verjüngt."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        t = 1.0 if v.co.z > 0 else 0.0
        k = 1.0 + (taper - 1.0) * t
        v.co = Vector((v.co.x * w * k, v.co.y * d * k, (v.co.z + 0.5) * h))
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES')
    return bm


def blob(radius, scale=(1, 1, 1), subdiv=1, seed=0, rough=0.06):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    r = random.Random(seed)
    for v in bm.verts:
        j = 1.0 + r.uniform(-rough, rough)
        v.co = Vector((v.co.x * scale[0] * j, v.co.y * scale[1] * j, v.co.z * scale[2] * j))
    return bm


PALETTES = {
    "hero": dict(skin="#D9A67E", top="#7A6A4B", pants="#505A43", gear="#8B8F62", pack="#A8905E", helmet="#5B6B4E",
                 boots="#3A322B", visor="#7FC3D6", roll="#566548"),
    "raider": dict(skin="#C9976F", top="#B5642E", pants="#4A3F36", gear="#6A4A2E", pack="#7A5836", helmet="#8E4A24",
                   boots="#2E2A28", visor="#E8A23A", roll="#5C4632"),
}


def build_character(name, pal, loc=(0, 0, 0), rot_z=0.0, seed=1, hood=False):
    p = PALETTES[pal]
    pre = f"{name}_"
    m_skin = _mat(pre, "Mat_Skin", p["skin"])
    m_top = _mat(pre, "Mat_Top", p["top"])
    m_pants = _mat(pre, "Mat_Pants", p["pants"])
    m_gear = _mat(pre, "Mat_Gear", p["gear"])
    m_pack = _mat(pre, "Mat_Pack", p["pack"])
    m_helm = _mat(pre, "Mat_Helmet", p["helmet"])
    m_boot = _mat(pre, "Mat_Boots", p["boots"])
    m_visor = _mat(pre, "Mat_Visor", p["visor"], 0.25, 0.1)
    m_roll = _mat(pre, "Mat_Roll", p["roll"])
    m_dark = _mat(pre, "Mat_Dark", "#2B2C2E", 0.7, 0.3)

    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = loc
    root.rotation_euler = (0, 0, rot_z)

    # Beine und Stiefel (Füße leicht nach außen)
    for sx, tag in ((-1, "L"), (1, "R")):
        part(f"Boot{tag}", prism(7, 0.115, 0.10, 0.20, (1.0, 1.35)), m_boot, (sx * 0.125, -0.03, 0), root, jitter=0.006, seed=seed + sx)
        part(f"Leg{tag}", prism(7, 0.115, 0.125, 0.30, (1.0, 1.0)), m_pants, (sx * 0.125, 0.0, 0.18), root, jitter=0.006, seed=seed + 2 + sx)
    # Becken und Gürtel
    part("Hips", prism(8, 0.255, 0.26, 0.17, (1.0, 0.72)), m_pants, (0, 0, 0.44), root, jitter=0.008, seed=seed + 3)
    part("Belt", prism(8, 0.272, 0.272, 0.06, (1.0, 0.76)), m_dark, (0, 0, 0.55), root, jitter=0.004, seed=seed + 4)
    # Torso (breiter oben) und Plattenträger
    part("Torso", prism(8, 0.255, 0.31, 0.40, (1.0, 0.72)), m_top, (0, 0, 0.58), root, jitter=0.01, seed=seed + 5)
    part("Vest", prism(8, 0.272, 0.32, 0.30, (1.0, 0.82)), m_gear, (0, -0.012, 0.64), root, jitter=0.008, seed=seed + 6)
    for i, sx in enumerate((-0.11, 0.0, 0.11)):
        part(f"Pouch{i}", block(0.085, 0.07, 0.10, 0.92, 0.008), m_dark, (sx, -0.235, 0.66), root, jitter=0.004, seed=seed + 7 + i)
    # Schultern und Arme (Arme leicht angewinkelt nach vorn)
    for sx, tag in ((-1, "L"), (1, "R")):
        part(f"Shoulder{tag}", blob(0.115, (1.05, 1.0, 0.9), 1, seed + 20 + sx), m_gear, (sx * 0.33, 0, 0.93), root)
        part(f"Arm{tag}", prism(7, 0.092, 0.082, 0.33, (1, 1)), m_top, (sx * 0.355, -0.02, 0.62), root,
             rot=(math.radians(-14), 0, math.radians(sx * -6)), jitter=0.005, seed=seed + 22 + sx)
        part(f"Hand{tag}", blob(0.075, (1, 1.05, 0.95), 1, seed + 24 + sx, 0.05), m_skin, (sx * 0.355, -0.115, 0.585), root)
    # Hals und Kopf
    part("Neck", prism(7, 0.085, 0.09, 0.06, (1, 1)), m_skin, (0, 0, 0.93), root)
    part("Head", blob(0.215, (1.0, 0.96, 1.0), 1, seed + 30, 0.04), m_skin, (0, -0.005, 1.14), root)
    # Gesicht: Augen als dunkle Splitter, bei Helm hinter dem Visier
    if hood:
        part("Hood", blob(0.255, (1.0, 1.05, 1.0), 1, seed + 31, 0.05), m_helm, (0, 0.02, 1.17), root)
        part("HoodPeak", block(0.30, 0.18, 0.10, 0.7), m_helm, (0, -0.18, 1.16), root, rot=(math.radians(18), 0, 0))
        part("Mask", block(0.26, 0.07, 0.11, 0.95, 0.01), m_dark, (0, -0.215, 1.07), root, jitter=0.004, seed=seed + 32)
        for sx in (-1, 1):
            part(f"Eye{sx}", block(0.06, 0.03, 0.04), m_visor, (sx * 0.075, -0.235, 1.155), root)
    else:
        helm = blob(0.255, (1.0, 1.05, 0.95), 1, seed + 31, 0.05)
        bmesh.ops.delete(helm, geom=[v for v in helm.verts if v.co.z < -0.02], context='VERTS')
        part("Helmet", helm, m_helm, (0, 0.012, 1.21), root)
        part("Brim", prism(8, 0.27, 0.26, 0.035, (1.0, 1.08)), m_helm, (0, 0.0, 1.185), root, jitter=0.005, seed=seed + 33)
        part("Visor", block(0.30, 0.09, 0.075, 0.95, 0.01), m_visor, (0, -0.205, 1.12), root, jitter=0.003, seed=seed + 34)
        part("VisorFrame", block(0.33, 0.07, 0.03, 1.0), m_dark, (0, -0.19, 1.19), root)
    # Rucksack mit Schlafrolle, groß wie in der Referenz
    part("Pack", block(0.46, 0.26, 0.50, 0.9, 0.035), m_pack, (0, 0.235, 0.56), root, jitter=0.006, seed=seed + 40)
    part("PackFlap", block(0.40, 0.08, 0.20, 0.95, 0.02), m_pack, (0, 0.335, 0.88), root, jitter=0.004, seed=seed + 41)
    part("PackPocket", block(0.30, 0.09, 0.22, 0.95, 0.02), m_gear, (0, 0.375, 0.58), root, jitter=0.004, seed=seed + 42)
    roll = prism(8, 0.095, 0.095, 0.56, (1, 1))
    part("BedRoll", roll, m_roll, (0, 0.30, 1.0), root, rot=(0, math.radians(90), 0), jitter=0.004, seed=seed + 43)
    for sx in (-1, 1):
        part(f"Strap{sx}", block(0.05, 0.30, 0.04), m_dark, (sx * 0.17, 0.10, 0.92), root)
    # Waffe: kompaktes Gewehr, quer vor dem Körper
    gun = bpy.data.objects.new("Rifle", None)
    bpy.context.collection.objects.link(gun)
    gun.parent = root
    gun.location = (0.12, -0.20, 0.64)
    gun.rotation_euler = (0, 0, math.radians(-6))
    part("RifleBody", block(0.07, 0.46, 0.09, 0.9, 0.006), m_dark, (0, -0.10, 0.0), gun)
    part("RifleBarrel", prism(6, 0.020, 0.020, 0.30, (1, 1)), m_dark, (0, -0.58, 0.04), gun, rot=(math.radians(-90), 0, 0))
    part("RifleStock", block(0.06, 0.20, 0.11, 0.85), m_boot, (0, 0.20, -0.01), gun)
    part("RifleMag", block(0.05, 0.07, 0.15, 0.9), m_dark, (0, -0.07, -0.13), gun)
    return root


def build_demo():
    for n in ("Hero", "Raider"):
        o = bpy.data.objects.get(n)
        if o:
            for c in list(o.children_recursive):
                bpy.data.objects.remove(c, do_unlink=True)
            bpy.data.objects.remove(o, do_unlink=True)
    build_character("Hero", "hero", (0.4, -0.5, 0.0), math.radians(-35), 1, hood=False)
    build_character("Raider", "raider", (4.2, 1.8, 0.0), math.radians(150), 11, hood=True)


if __name__ == "__main__":
    build_demo()
    print("characters ok")
