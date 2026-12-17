"""Charakter v4, Teil 1: Skelett (Armature) und weicher Körper aus einem Stück (Skin-Modifier + Subdivision).
Wird von make_character.py geladen. Koordinaten in Metern, Figur blickt nach Blender -Y, links = +X.
"""
import math
import bpy
import bmesh
from mathutils import Vector

# Gelenkpositionen (Weltkoordinaten im Ruhezustand, leichte A-Pose damit die Arme nicht im Rumpf stecken)
J = {
    "pelvis": (0, 0, 0.77), "spine": (0, 0, 0.83), "chest": (0, 0, 0.98), "neck": (0, 0, 1.12),
    "head": (0, 0, 1.185), "head_top": (0, 0, 1.42),
    "arm": (0.274, 0, 1.075), "elbow": (0.296, 0, 0.835), "wrist": (0.314, -0.010, 0.620), "fingers": (0.322, -0.016, 0.520),
    "leg": (0.098, 0, 0.72), "knee": (0.098, 0, 0.40), "ankle": (0.098, 0, 0.11), "ball": (0.098, -0.13, 0.06), "toe": (0.098, -0.22, 0.04),
}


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
        b.head = head
        b.tail = tail
        if par:
            b.parent = eb[par]
        b.use_connect = False
        return b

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


def skin_body(parent_unused=None):
    """Ein zusammenhängender, weicher Körper. Rückgabe: Objekt 'Body' (Modifier angewendet)."""
    V = []   # (name, pos, radius_x, radius_y)

    def v(name, pos, rx, ry=None):
        V.append((name, pos, rx, rx if ry is None else ry))
        return len(V) - 1

    pel = v("pel", (0, 0, 0.80), 0.158, 0.105)
    spn = v("spn", (0, 0, 0.92), 0.160, 0.108)
    cst = v("cst", (0, 0, 1.04), 0.205, 0.122)
    nck = v("nck", (0, 0, 1.13), 0.058, 0.058)
    hdb = v("hdb", (0, 0, 1.19), 0.050, 0.050)
    E = [(pel, spn), (spn, cst), (cst, nck), (nck, hdb)]
    for s, f in (("L", lambda p: p), ("R", mirror)):
        sh = v("sh" + s, f((0.225, 0, 1.065)), 0.080)
        el = v("el" + s, f((0.296, 0, 0.835)), 0.054)
        wr = v("wr" + s, f((0.314, -0.010, 0.625)), 0.046)
        hd = v("hd" + s, f((0.322, -0.016, 0.555)), 0.054, 0.042)
        E += [(cst, sh), (sh, el), (el, wr), (wr, hd)]
        hp = v("hp" + s, f((0.098, 0, 0.735)), 0.092, 0.095)
        kn = v("kn" + s, f((0.098, 0, 0.40)), 0.066, 0.070)
        an = v("an" + s, f((0.098, 0, 0.125)), 0.060, 0.064)
        fo = v("fo" + s, f((0.098, -0.095, 0.070)), 0.062, 0.050)
        to = v("to" + s, f((0.098, -0.180, 0.052)), 0.056, 0.040)
        E += [(pel, hp), (hp, kn), (kn, an), (an, fo), (fo, to)]

    me = bpy.data.meshes.new("Body")
    me.from_pydata([p for (_, p, _, _) in V], E, [])
    obj = bpy.data.objects.new("Body", me)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_add(type='SKIN')
    sv = me.skin_vertices[0].data
    for i, (_, _, rx, ry) in enumerate(V):
        sv[i].radius = (rx, ry)
    sv[pel].use_root = True
    skin_mod = obj.modifiers[-1]
    skin_mod.branch_smoothing = 0.6
    skin_mod.use_smooth_shade = True
    bpy.ops.object.modifier_add(type='SUBSURF')
    sub = obj.modifiers[-1]
    sub.levels = 1
    sub.render_levels = 1
    for m in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def cut_and_color(obj, skin, top, pants, shoes, sole, belt):
    """Schneidet waagerechte Kanten ins Mesh (saubere Farbgrenzen) und verteilt die Materialien:
    Haut an Hals und Händen, Oberteil, Gürtel, Hose, Stiefel, Sohle."""
    for m in (skin, top, pants, shoes, sole, belt):
        obj.data.materials.append(m)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for z in (0.775, 0.815, 1.10, 0.64, 0.15, 0.035):
        geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, z), plane_no=(0, 0, 1))
    for f in bm.faces:
        c = f.calc_center_median()
        ax, z = abs(c.x), c.z
        if z > 1.10 and ax < 0.13:
            k = 0
        elif ax > 0.25 and 0.40 < z < 0.64:
            k = 0
        elif ax < 0.22 and 0.775 < z < 0.815:
            k = 5
        elif z > 0.80 or (ax > 0.2 and z > 0.64):
            k = 1
        elif z < 0.035:
            k = 4
        elif z < 0.15:
            k = 3
        else:
            k = 2
        f.material_index = k
        f.smooth = True
    bm.to_mesh(obj.data)
    bm.free()


def weight_to_bones(body, arm_obj):
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
