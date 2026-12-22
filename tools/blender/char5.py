"""Charakter v5: klobige Proportionen, grob facettierte starre Teile an einem Skelett, mit den Clips aus char_anim.py.

In Blender: exec(open(pfad).read()). Optional vorher EXPORT_FBX = True setzen, dann wird Character.fbx (v5, ersetzt v4) nach
Assets/_Project/Art/Models geschrieben (danach in Unity: Dustline > Build Character Clips).
Knochen heißen wie in v4 (Pelvis, Spine, Chest, Neck, Head, ArmL/R, ElbowL/R, HandL/R, LegL/R, KneeL/R, FootL/R, ToeL/R),
damit Clips und Unity-Code weiter passen. Beine sind auf 75 % gekürzt (char_anim.configure(0.75)).
Figur blickt nach Blender -Y (= Unity +Z), Höhe ca. 1,30 m ohne Helm, Ursprung Mitte der Füße.
Ausrüstung (Gear_*) kommt aus char_gear.py.
Materialnamen: Mat_Skin, Mat_Top, Mat_Pants, Mat_Hair, Mat_Acc1 werden in Unity gefärbt; Mat_Gear, Mat_Pack, Mat_Helmet,
Mat_Boots, Mat_Visor, Mat_Roll, Mat_Dark sind feste Ausrüstungsfarben.
"""
import sys, os, math, random, importlib
import bpy
import bmesh
from mathutils import Vector, Matrix

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp, char_anim, char_gear
importlib.reload(lp)
importlib.reload(char_anim)
importlib.reload(char_gear)

LEG_SCALE = 0.75
try:
    EXPORT_FBX
except NameError:
    EXPORT_FBX = "export" in sys.argv     # blender -b --factory-startup --python tools/blender/char5.py -- export

# Gelenkpositionen im Ruhezustand (Meter, Weltkoordinaten). Beinlängen: Oberschenkel 0,24 und Unterschenkel 0,2175 = 0,75 * v4.
J = {
    "pelvis": (0, 0, 0.59), "spine": (0, 0, 0.65), "chest": (0, 0, 0.80), "neck": (0, 0, 0.94),
    "head": (0, 0, 0.995), "head_top": (0, 0, 1.23),
    "arm": (0.31, 0, 0.90), "elbow": (0.325, 0, 0.70), "wrist": (0.335, -0.010, 0.53), "fingers": (0.340, -0.020, 0.44),
    "leg": (0.12, 0, 0.54), "knee": (0.12, 0, 0.30), "ankle": (0.12, 0, 0.0825), "ball": (0.12, -0.10, 0.045), "toe": (0.12, -0.17, 0.03),
}

PAL = dict(skin="#D9A67E", top="#7A6A4B", pants="#505A43", gear="#8B8F62", pack="#A8905E", helmet="#5B6B4E",
           boots="#3A322B", visor="#7FC3D6", roll="#566548", hair="#5A3E28", acc1="#3F6FB5", dark="#2B2C2E")


def mirror(p):
    return (-p[0], p[1], p[2])


def build_armature(parent):
    data = bpy.data.armatures.new("Armature")
    obj = bpy.data.objects.new("Armature", data)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = data.edit_bones

    def bone(name, head, tail, par=None):
        b = eb.new(name)
        b.head, b.tail = head, tail
        if par:
            b.parent = eb[par]
        b.use_connect = False

    bone("Pelvis", J["pelvis"], J["spine"])
    bone("Spine", J["spine"], J["chest"], "Pelvis")
    bone("Chest", J["chest"], J["neck"], "Spine")
    bone("Neck", J["neck"], J["head"], "Chest")
    bone("Head", J["head"], J["head_top"], "Neck")
    for side, f in (("L", lambda p: p), ("R", mirror)):
        bone("Arm" + side, f(J["arm"]), f(J["elbow"]), "Chest")
        bone("Elbow" + side, f(J["elbow"]), f(J["wrist"]), "Arm" + side)
        bone("Hand" + side, f(J["wrist"]), f(J["fingers"]), "Elbow" + side)
        bone("Leg" + side, f(J["leg"]), f(J["knee"]), "Pelvis")
        bone("Knee" + side, f(J["knee"]), f(J["ankle"]), "Leg" + side)
        bone("Foot" + side, f(J["ankle"]), f(J["ball"]), "Knee" + side)
        bone("Toe" + side, f(J["ball"]), f(J["toe"]), "Foot" + side)
    bpy.ops.object.mode_set(mode='OBJECT')
    return obj


# ---------------- Geometrie-Helfer ----------------
def prism(sides, r_bottom, r_top, h, scale=(1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=sides, radius1=r_bottom, radius2=r_top, depth=h)
    for v in bm.verts:
        v.co.z += h / 2
        v.co.x *= scale[0]
        v.co.y *= scale[1]
    return bm


def block(w, d, h, taper=1.0, bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        k = 1.0 + (taper - 1.0) * (1.0 if v.co.z > 0 else 0.0)
        v.co = Vector((v.co.x * w * k, v.co.y * d * k, (v.co.z + 0.5) * h))
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES')
    return bm


def blob(radius, scale=(1, 1, 1), seed=0, rough=0.05, cut_below=None, subdiv=1):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    r = random.Random(seed)
    for v in bm.verts:
        j = 1.0 + r.uniform(-rough, rough)
        v.co = Vector((v.co.x * scale[0] * j, v.co.y * scale[1] * j, v.co.z * scale[2] * j))
    if cut_below is not None:
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < cut_below], context='VERTS')
    return bm


def obj_from(name, bm, material, loc, rot=(0, 0, 0), jitter=0.0, seed=0):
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
    return ob


def build():
    # alte Fassung entfernen
    for o in list(bpy.data.objects):
        if o.name.split(".")[0] in ("Character", "Armature") or o.parent is not None and o.name.startswith(("Hips", "Belt")):
            pass
    for o in list(bpy.data.objects):
        if o.type in ('MESH', 'ARMATURE', 'EMPTY') and (o.get("char5") or o.name == "Character"):
            bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.armatures):
        if a.users == 0:
            bpy.data.armatures.remove(a)
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)

    m = {k: lp.mat("Mat_" + n, PAL[k], r, me) for k, n, r, me in (
        ("skin", "Skin", 0.85, 0), ("top", "Top", 0.9, 0), ("pants", "Pants", 0.9, 0), ("gear", "Gear", 0.85, 0),
        ("pack", "Pack", 0.9, 0), ("helmet", "Helmet", 0.8, 0), ("boots", "Boots", 0.9, 0), ("visor", "Visor", 0.25, 0.1),
        ("roll", "Roll", 0.9, 0), ("dark", "Dark", 0.7, 0.3), ("hair", "Hair", 0.9, 0), ("acc1", "Acc1", 0.8, 0))}

    root = bpy.data.objects.new("Character", None)
    bpy.context.collection.objects.link(root)
    root["char5"] = True
    arm = build_armature(root)
    arm["char5"] = True
    created = []

    def attach(obj, bone):
        world = obj.matrix_basis.copy()
        obj.parent = arm
        obj.parent_type = 'BONE'
        obj.parent_bone = bone
        b = arm.data.bones[bone]
        obj.matrix_parent_inverse = (arm.matrix_world @ b.matrix_local @ Matrix.Translation((0, b.length, 0))).inverted()
        obj.matrix_basis = world
        obj["char5"] = True
        created.append(obj)
        return obj

    def add(bone, name, bm, material, loc, rot=(0, 0, 0), jitter=0.0, seed=0):
        return attach(obj_from(name, bm, material, loc, rot, jitter, seed), bone)

    def collector(name, bone, loc):
        e = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(e)
        e.location = loc
        bpy.context.view_layer.update()
        return attach(e, bone)

    def under(obj, p):
        obj.parent = p
        obj.matrix_parent_inverse = p.matrix_world.inverted()
        obj["char5"] = True
        created.append(obj)

    def child(parent, name, bm, material, loc, rot=(0, 0, 0), jitter=0.0, seed=0):
        o = obj_from(name, bm, material, loc, rot, jitter, seed)
        under(o, parent)
        return o

    # ---- Beine und Stiefel ----
    for sx, t in ((-1, "R"), (1, "L")):
        x = sx * J["leg"][0]
        add("Leg" + t, f"Thigh{t}", prism(7, 0.108, 0.125, 0.27), m["pants"], (x, 0, 0.285), jitter=0.005, seed=3 + sx)
        add("Knee" + t, f"Shin{t}", prism(7, 0.092, 0.104, 0.26), m["pants"], (x, 0, 0.095), jitter=0.005, seed=5 + sx)
        add("Knee" + t, f"Kneepad{t}", block(0.13, 0.05, 0.10, 0.95, 0.008), m["dark"], (x, -0.095, 0.25), jitter=0.003, seed=7 + sx)
        add("Foot" + t, f"Boot{t}", prism(7, 0.100, 0.092, 0.17, (1.0, 1.35)), m["boots"], (x, -0.035, 0.0), jitter=0.005, seed=9 + sx)
        add("Toe" + t, f"Toecap{t}", block(0.15, 0.09, 0.075, 0.9, 0.008), m["boots"], (x, -0.135, 0.0), jitter=0.003, seed=11 + sx)
    # ---- Becken und Rumpf ----
    add("Pelvis", "Hips", prism(8, 0.265, 0.27, 0.16, (1.0, 0.74)), m["pants"], (0, 0, 0.47), jitter=0.007, seed=13)
    add("Pelvis", "Belt", prism(8, 0.285, 0.285, 0.055, (1.0, 0.78)), m["dark"], (0, 0, 0.60), jitter=0.004, seed=14)
    add("Spine", "TorsoLow", prism(8, 0.262, 0.285, 0.22, (1.0, 0.74)), m["top"], (0, 0, 0.60), jitter=0.007, seed=15)
    add("Chest", "TorsoUp", prism(8, 0.300, 0.325, 0.22, (1.0, 0.78)), m["top"], (0, 0, 0.76), jitter=0.007, seed=16)
    add("Neck", "NeckMesh", prism(7, 0.088, 0.092, 0.085), m["skin"], (0, 0, 0.90))
    # ---- Kopf (nackt; Haare, Hüte, Brillen kommen als wählbare Teile) ----
    HC = (0, -0.005, 1.10)
    add("Head", "HeadMesh", blob(0.215, (1.0, 0.96, 1.0), 30, 0.03, subdiv=2), m["skin"], HC)
    for sx in (-1, 1):
        add("Head", f"Eye{sx}", block(0.04, 0.02, 0.05), m["dark"], (sx * 0.07, -0.205, 1.09))

    mx = {n: lp.mat("Mat_" + n, h, r, me) for n, h, r, me in (
        ("Rig", "#3F442F", 0.9, 0), ("LeatherDark", "#3E2C1F", 0.9, 0), ("Scarf", "#B5413A", 0.9, 0), ("Tape", "#E8C547", 0.8, 0),
        ("Wood", "#7A5230", 0.9, 0), ("Glass", "#9FD4E8", 0.2, 0), ("Leather", "#5E4632", 0.9, 0))}

    def cap(radius, scale, seed, cut, face=True, subdiv=2):
        """Schale über dem Kopf (relativ zur Kopfmitte). face=True lässt das Gesicht frei."""
        bm = blob(radius, scale, seed, 0.03, cut_below=cut, subdiv=subdiv)
        if face:
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y < -0.10 and v.co.z < 0.085], context='VERTS')
        return bm

    def pivot(name, bone, loc):
        return collector(name, bone, loc)

    P = lambda dx=0, dy=0, dz=0: (HC[0] + dx, HC[1] + dy, HC[2] + dz)

    # Haare (Material Mat_Hair)
    h = pivot("Hair_Short", "Head", HC)
    child(h, "HairShortCap", cap(0.232, (1.0, 1.02, 1.0), 50, -0.03), m["hair"], P(0, 0.012, 0.012))
    h = pivot("Hair_Buzz", "Head", HC)
    child(h, "HairBuzzCap", cap(0.222, (1.0, 1.0, 1.0), 51, -0.02), m["hair"], P(0, 0.008, 0.006))
    h = pivot("Hair_Long", "Head", HC)
    child(h, "HairLongCap", cap(0.232, (1.0, 1.04, 1.0), 52, -0.03), m["hair"], P(0, 0.014, 0.012))
    child(h, "HairLongBack", block(0.36, 0.10, 0.36, 0.78, 0.01), m["hair"], P(0, 0.17, -0.20), jitter=0.004, seed=53)
    h = pivot("Hair_Mohawk", "Head", HC)
    child(h, "HairMohawkBase", cap(0.219, (1.0, 1.0, 1.0), 54, 0.0, subdiv=1), m["hair"], P(0, 0.006, 0.004))
    for i in range(5):
        y = -0.09 + i * 0.065
        child(h, f"Mohawk{i}", block(0.06, 0.07, 0.16 - 0.015 * abs(i - 2), 0.45), m["hair"], P(0, y, 0.19 - 0.012 * abs(i - 2)), jitter=0.004, seed=55 + i)
    h = pivot("Hair_Bun", "Head", HC)
    child(h, "HairBunCap", cap(0.230, (1.0, 1.03, 1.0), 60, -0.03), m["hair"], P(0, 0.012, 0.010))
    child(h, "HairBunKnot", blob(0.095, (1, 1, 0.95), 61, 0.05), m["hair"], P(0, 0.15, 0.20))

    # Hüte (Mat_Acc1 wird mit der Hutfarbe gefärbt)
    h = pivot("Hat_Cap", "Head", HC)
    child(h, "CapCrown", cap(0.240, (1.0, 1.03, 0.92), 70, -0.01, face=False), m["acc1"], P(0, 0.012, 0.07))
    child(h, "CapBrim", block(0.27, 0.17, 0.03, 0.95, 0.008), m["acc1"], P(0, -0.20, 0.075), rot=(math.radians(-8), 0, 0))
    h = pivot("Hat_Beanie", "Head", HC)
    child(h, "BeanieCrown", cap(0.242, (1.0, 1.02, 1.08), 71, -0.045, face=False), m["acc1"], P(0, 0.012, 0.06))
    child(h, "BeanieBand", prism(8, 0.236, 0.236, 0.07, (1.0, 1.02)), m["gear"], P(0, 0.012, 0.045), jitter=0.004, seed=72)
    child(h, "BeaniePom", blob(0.055, (1, 1, 1), 73, 0.08, subdiv=1), m["gear"], P(0, 0.012, 0.30))
    h = pivot("Hat_Cowboy", "Head", HC)
    child(h, "CowboyBrim", prism(10, 0.40, 0.38, 0.03, (1.0, 0.92)), m["acc1"], P(0, 0.0, 0.085), jitter=0.006, seed=74)
    child(h, "CowboyCrown", prism(8, 0.245, 0.200, 0.17, (1.0, 1.04)), m["acc1"], P(0, 0.012, 0.10), jitter=0.005, seed=75)
    child(h, "CowboyBand", prism(8, 0.248, 0.248, 0.04, (1.0, 1.04)), m["dark"], P(0, 0.012, 0.105))
    h = pivot("Hat_Goggles", "Head", HC)
    child(h, "GoggleStrap", prism(10, 0.228, 0.228, 0.05, (1.0, 1.0)), m["dark"], P(0, 0.006, 0.095), jitter=0.004, seed=76)
    for sx in (-1, 1):
        child(h, f"GoggleRing{sx}", prism(8, 0.085, 0.085, 0.05), m["acc1"], P(sx * 0.095, -0.165, 0.105), rot=(math.radians(90), 0, 0))
        child(h, f"GoggleLens{sx}", prism(8, 0.068, 0.068, 0.055), m["visor"], P(sx * 0.095, -0.168, 0.105), rot=(math.radians(90), 0, 0))
    h = pivot("Hat_Helmet", "Head", HC)
    child(h, "HelmCrown", blob(0.255, (1.0, 1.05, 0.95), 31, 0.03, cut_below=-0.02, subdiv=2), m["acc1"], P(0, 0.012, 0.09))
    child(h, "HelmBrim", prism(8, 0.27, 0.26, 0.035, (1.0, 1.08)), m["acc1"], P(0, 0.0, 0.065), jitter=0.005, seed=33)
    child(h, "HelmVisor", block(0.30, 0.09, 0.075, 0.95, 0.01), m["visor"], P(0, -0.20, 0.0), jitter=0.003, seed=34)
    child(h, "HelmVisorFrame", block(0.33, 0.07, 0.03, 1.0), m["dark"], P(0, -0.185, 0.07))

    # ---- Rucksäcke (Mat_Acc1 wird mit der Rucksackfarbe gefärbt) ----
    PIV = (0, 0.15, 0.86)
    b = pivot("Backpack_Small", "Chest", PIV)
    child(b, "SmallBody", block(0.34, 0.20, 0.30, 0.92, 0.03), m["acc1"], (0, 0.20, 0.64), jitter=0.005, seed=80)
    child(b, "SmallPocket", block(0.22, 0.07, 0.14, 0.95, 0.015), m["gear"], (0, 0.31, 0.68), jitter=0.003, seed=81)
    for sx in (-1, 1):
        child(b, f"SmallStrap{sx}", block(0.05, 0.22, 0.04), m["dark"], (sx * 0.14, 0.09, 0.90))
    b = pivot("Backpack_Big", "Chest", PIV)
    child(b, "BigBody", block(0.50, 0.28, 0.58, 0.92, 0.04), m["acc1"], (0, 0.24, 0.50), jitter=0.006, seed=82)
    child(b, "BigFlap", block(0.45, 0.09, 0.22, 0.95, 0.02), m["acc1"], (0, 0.36, 0.88), jitter=0.004, seed=83)
    for sx in (-1, 1):
        child(b, f"BigPocket{sx}", block(0.12, 0.14, 0.26, 0.9, 0.015), m["gear"], (sx * 0.30, 0.26, 0.56), jitter=0.003, seed=84 + sx)
        child(b, f"BigStrap{sx}", block(0.05, 0.30, 0.04), m["dark"], (sx * 0.17, 0.10, 0.92))
    child(b, "BigFront", block(0.30, 0.09, 0.26, 0.95, 0.015), m["gear"], (0, 0.39, 0.58), jitter=0.004, seed=86)
    b = pivot("Backpack_Scout", "Chest", PIV)
    child(b, "PackBody", block(0.46, 0.26, 0.50, 0.9, 0.035), m["acc1"], (0, 0.235, 0.54), jitter=0.006, seed=40)
    child(b, "PackFlap", block(0.40, 0.08, 0.20, 0.95, 0.02), m["acc1"], (0, 0.335, 0.86), jitter=0.004, seed=41)
    child(b, "PackPocket", block(0.30, 0.09, 0.22, 0.95, 0.02), m["gear"], (0, 0.375, 0.58), jitter=0.004, seed=42)
    child(b, "BedRoll", prism(8, 0.095, 0.095, 0.56), m["roll"], (-0.28, 0.30, 0.98), rot=(0, math.radians(90), 0), jitter=0.004, seed=43)
    for sx in (-1, 1):
        child(b, f"Strap{sx}", block(0.05, 0.30, 0.04), m["dark"], (sx * 0.17, 0.10, 0.90))

    # Umhängetasche: klein und schräg auf dem Rücken, ein breiter Gurt über die linke Schulter
    b = pivot("Backpack_Sling", "Chest", PIV)
    child(b, "SlingBody", block(0.32, 0.15, 0.22, 0.90, 0.03), m["acc1"], (0.02, 0.195, 0.68), rot=(0, math.radians(-24), 0), jitter=0.004, seed=150)
    child(b, "SlingFlap", block(0.27, 0.05, 0.12, 0.95, 0.014), m["gear"], (0.0, 0.275, 0.76), rot=(0, math.radians(-24), 0), jitter=0.003, seed=151)
    child(b, "SlingStrap", block(0.06, 0.26, 0.035), m["dark"], (0.15, 0.08, 0.93))
    child(b, "SlingBelt", block(0.055, 0.03, 0.22), m["dark"], (0.075, 0.196, 0.78), rot=(0, math.radians(24), 0))
    # Lastgestell: Rohrrahmen, der über den Kopf ragt, Sack, Kiste und Schlafrolle darauf
    b = pivot("Backpack_Mule", "Chest", PIV)
    child(b, "MuleBody", block(0.52, 0.26, 0.46, 0.94, 0.035), m["acc1"], (0, 0.275, 0.42), jitter=0.006, seed=152)
    child(b, "MuleFlap", block(0.46, 0.08, 0.16, 0.95, 0.018), m["gear"], (0, 0.400, 0.70), jitter=0.004, seed=153)
    child(b, "MuleCrate", block(0.44, 0.24, 0.20, 0.98, 0.014), m["pack"], (0, 0.275, 0.92), jitter=0.004, seed=154)
    child(b, "MuleBand", block(0.06, 0.262, 0.216, 0.98, 0.004), m["dark"], (0.10, 0.275, 0.918))
    child(b, "MuleRoll", prism(8, 0.085, 0.085, 0.60), m["roll"], (-0.30, 0.290, 1.205), rot=(0, math.radians(90), 0), jitter=0.004, seed=155)
    for sx in (-1, 1):
        child(b, f"MuleRail{sx}", prism(6, 0.022, 0.022, 0.86), m["dark"], (sx * 0.285, 0.150, 0.38))
        child(b, f"MuleShelf{sx}", block(0.03, 0.27, 0.03), m["dark"], (sx * 0.285, 0.280, 0.375))
        child(b, f"MuleStrap{sx}", block(0.05, 0.24, 0.04), m["dark"], (sx * 0.17, 0.07, 0.92))
    child(b, "MuleBar", block(0.56, 0.034, 0.034), m["dark"], (0, 0.150, 1.130))

    # ---- Ausrüstung des Spielers (Helme, Westen, Stiefel), siehe char_gear.py ----
    char_gear.build(m, lp, arm, attach, prism, block, blob, HC)

    # ---- Extras für NPCs und Gegner ----
    # Vest and apron lie close to the torso and stay dark. A light panel standing off the chest (the khaki bib and the beige
    # sheet they used to be) reads as a piece of cardboard from the game camera.
    def torso_band(z0, z1, gap):
        """Ring around the torso (TorsoLow and TorsoUp), gap in front of its widest part."""
        r = lambda z: max(0.262 + 0.023 * (z - 0.60) / 0.22 if z <= 0.82 else 0.0, 0.300 + 0.025 * (z - 0.76) / 0.22 if z >= 0.70 else 0.0)
        return prism(8, r(z0) + gap, r(z1) + gap, z1 - z0, (1.0, 0.78))

    def shoulder_straps(e, name, x, width, z, material, seed):
        """Two straps from a band at height z up the chest, over the shoulders and down the back."""
        rise = 0.985 - z
        for sx in (-1, 1):
            for y, side in ((-1, "Front"), (1, "Back")):
                child(e, f"{name}{side}{sx}", block(width, 0.026, rise), material, (sx * x, y * 0.226, z), rot=(math.radians(-y * 4.5), 0, 0), jitter=0.002, seed=seed + sx)
            child(e, f"{name}Top{sx}", block(width, 0.485, 0.022), material, (sx * x, 0, 0.972), jitter=0.002, seed=seed + 3 + sx)

    # chest rig of the raiders: band with three magazine pouches, webbing over the shoulders
    e = pivot("Extra_Vest", "Chest", (0, 0, 0.86))
    child(e, "VestBody", torso_band(0.715, 0.865, 0.016), mx["Rig"], (0, 0, 0.715), jitter=0.003, seed=17)
    shoulder_straps(e, "VestStrap", 0.098, 0.062, 0.84, mx["Rig"], 120)
    for i, sx in enumerate((-0.105, 0.0, 0.105)):
        child(e, f"Pouch{i}", block(0.088, 0.052, 0.115, 0.92, 0.008), m["dark"], (sx, -0.250, 0.722), jitter=0.002, seed=18 + i)
    # the name is from when it was an apron (HubLayout and the enemy prefabs ask for it): a leather tool harness
    e = pivot("Extra_Apron", "Chest", (0, 0, 0.86))
    child(e, "HarnessBand", torso_band(0.665, 0.745, 0.020), mx["Leather"], (0, 0, 0.665), jitter=0.002, seed=90)
    shoulder_straps(e, "HarnessStrap", 0.100, 0.050, 0.73, mx["Leather"], 130)
    child(e, "HarnessBuckle", block(0.070, 0.022, 0.056, 1.0, 0.006), m["dark"], (0, -0.232, 0.677))
    for sx in (-1, 1):
        child(e, f"HarnessPouch{sx}", block(0.105, 0.056, 0.115, 1.0, 0.010), mx["LeatherDark"], (sx * 0.125, -0.236, 0.640), rot=(0, 0, math.radians(sx * 14)), jitter=0.002, seed=96 + sx)
        child(e, f"HarnessFlap{sx}", block(0.112, 0.064, 0.034, 1.0, 0.006), mx["Leather"], (sx * 0.125, -0.236, 0.730), rot=(0, 0, math.radians(sx * 14)))
    e = pivot("Extra_Beard", "Head", HC)
    child(e, "BeardMesh", blob(0.155, (1.0, 0.85, 1.0), 91, 0.06, subdiv=1), m["hair"], P(0, -0.125, -0.115))
    e = pivot("Extra_Scarf", "Neck", (0, 0, 0.93))
    child(e, "ScarfRing", prism(8, 0.125, 0.125, 0.075, (1.0, 1.0)), mx["Scarf"], (0, 0, 0.88), jitter=0.004, seed=92)
    child(e, "ScarfTail", block(0.07, 0.04, 0.22, 0.8), mx["Scarf"], (0.08, -0.15, 0.70), rot=(math.radians(6), 0, math.radians(4)))
    e = pivot("Extra_Glasses", "Head", HC)
    for sx in (-1, 1):
        child(e, f"GlassRing{sx}", prism(8, 0.058, 0.058, 0.02), m["dark"], P(sx * 0.075, -0.205, 0.0), rot=(math.radians(90), 0, 0))
        child(e, f"GlassLens{sx}", prism(8, 0.046, 0.046, 0.022), mx["Glass"], P(sx * 0.075, -0.207, 0.0), rot=(math.radians(90), 0, 0))
    child(e, "GlassBridge", block(0.05, 0.02, 0.015), m["dark"], P(0, -0.205, 0.0))
    e = pivot("Extra_Tape", "Chest", (0, 0, 0.86))
    child(e, "TapeBand", prism(8, 0.33, 0.33, 0.045, (1.0, 0.90)), mx["Tape"], (0, 0, 0.90), rot=(math.radians(8), math.radians(-14), 0), jitter=0.003, seed=93)
    e = pivot("Extra_Cane", "HandR", (-0.338, -0.02, 0.485))
    child(e, "CaneShaft", prism(6, 0.022, 0.022, 0.66), mx["Wood"], (-0.338, -0.025, 0.0))
    child(e, "CaneHandle", block(0.024, 0.10, 0.024), mx["Wood"], (-0.338, -0.065, 0.66))
    e = pivot("Extra_Hood", "Head", HC)
    child(e, "HoodShell", blob(0.262, (1.0, 1.05, 1.0), 31, 0.03, subdiv=2), mx["Leather"], P(0, 0.02, 0.05))
    child(e, "HoodPeak", block(0.30, 0.18, 0.10, 0.7), mx["Leather"], P(0, -0.18, 0.04), rot=(math.radians(18), 0, 0))
    child(e, "HoodMask", block(0.26, 0.07, 0.11, 0.95, 0.01), m["dark"], P(0, -0.215, -0.055), jitter=0.004, seed=94)
    for sx in (-1, 1):
        child(e, f"HoodGlow{sx}", block(0.06, 0.03, 0.04), m["visor"], P(sx * 0.075, -0.235, 0.03))

    # ---- Arme ----
    for sx, t in ((-1, "R"), (1, "L")):
        add("Arm" + t, f"Shoulder{t}", blob(0.12, (1.05, 1.0, 0.9), 20 + sx, 0.05), m["gear"], (sx * 0.335, 0, 0.935))
        add("Arm" + t, f"UpperArm{t}", prism(7, 0.092, 0.080, 0.25), m["top"], (sx * 0.316, 0, 0.69), jitter=0.004, seed=22 + sx)
        add("Elbow" + t, f"Forearm{t}", prism(7, 0.080, 0.074, 0.21), m["top"], (sx * 0.330, -0.004, 0.52), jitter=0.004, seed=24 + sx)
        add("Hand" + t, f"HandMesh{t}", blob(0.078, (1, 1.05, 0.95), 26 + sx, 0.05), m["skin"], (sx * 0.338, -0.02, 0.485))
    # Haltepunkt für Waffen (Griff in der rechten Hand)
    hold = bpy.data.objects.new("HandHold", None)
    bpy.context.collection.objects.link(hold)
    hold.location = (-0.338, -0.04, 0.495)
    bpy.context.view_layer.update()
    attach(hold, "HandR")
    # Tipp: HandR = Blender -X-Seite (rechte Hand der Figur), siehe mirror()

    # Teile unter die Figur hängen
    for o in created:
        pass
    char_anim.configure(LEG_SCALE, head_scale=1.0)
    bpy.context.scene.render.fps = char_anim.FPS
    bpy.context.scene.render.fps_base = 1.0
    rig = char_anim.Rig(arm)
    char_anim.build_all(rig)
    return root, arm


root, arm = build()
print("char5 ok:", len(bpy.data.objects), "objects,", len(bpy.data.actions), "actions")

if EXPORT_FBX:
    out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models")
    os.makedirs(out, exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(False)
    sel = [root] + [o for o in bpy.data.objects if o.get("char5")]
    for o in sel:
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    arm.data.pose_position = 'POSE'
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, "Character.fbx"), use_selection=True,
        object_types={'MESH', 'EMPTY', 'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        axis_forward='-Z', axis_up='Y', add_leaf_bones=False, mesh_smooth_type='FACE', path_mode='STRIP',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_use_all_bones=True,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
    print("exported Character.fbx")
