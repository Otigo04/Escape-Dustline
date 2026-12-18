"""Charakter v4: ein weicher, gerigter Low-Poly-Körper (Skin-Modifier + 1x Subdivision) mit Skelett und Animations-Clips.

Ausführen in Blender: exec(open(pfad).read()).
Struktur: Character > Armature (Knochen Pelvis, Spine, Chest, Neck, Head, ArmL/R, ElbowL/R, HandL/R, LegL/R, KneeL/R, FootL/R, ToeL/R)
          > Body (gerigtes Mesh) und Teile, die per Knochen-Elternschaft hängen (Kopf, Haare, Hüte, Rucksäcke, Extras).
Figur blickt nach Blender -Y (= Unity +Z). Höhe ohne Hut ca. 1,46 m, Unity skaliert mit 1,1.
Materialnamen steuern in Unity die Färbung: Mat_Skin, Mat_Top, Mat_Pants, Mat_Hair, Mat_Acc1 werden eingefärbt.
Teile mit Namen Hair_*, Hat_*, Backpack_*, Extra_* werden per Code ein- und ausgeblendet.
Animationen (Actions): Idle_/Walk_/Run_ je U (ohne Waffe), A (Waffe getragen), Aim (zielend), dazu Roll und Death (siehe char_anim.py).
"""
import sys, os, importlib, math
import bpy
import bmesh
from mathutils import Vector, Matrix

# Projektordner: aus __file__, sonst DUSTLINE_ROOT, sonst ~/Documents/GitHub/Escape-Dustline
_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp, char_body, char_anim
importlib.reload(lp)
importlib.reload(char_body)
importlib.reload(char_anim)
from lp import mat, empty, ellip, slab, torus

lp.reset()
for a in list(bpy.data.armatures):
    bpy.data.armatures.remove(a)
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)

skin = mat("Mat_Skin", "#E8B48F")
eye = mat("Mat_Eye", "#1B1B22")
top = mat("Mat_Top", "#8C9199")
pants = mat("Mat_Pants", "#4B5563")
shoes = mat("Mat_Shoes", "#2E2A28")
sole = mat("Mat_Sole", "#6B6056")
belt = mat("Mat_Belt", "#4A3628")
hair = mat("Mat_Hair", "#6A4A30")
acc1 = mat("Mat_Acc1", "#3F6FB5")
acc2 = mat("Mat_Acc2", "#2F3138")
glass = mat("Mat_Glass", "#9FD4E8", rough=0.2)
gold = mat("Mat_Buckle", "#D4A936", 0.4, 0.6)
apron_m = mat("Mat_Apron", "#C9B58E")
vest_m = mat("Mat_Vest", "#5E6B4A")
tape_m = mat("Mat_Tape", "#E8C547")
wood_m = mat("Mat_Wood", "#7A5230")
scarf_m = mat("Mat_Scarf", "#B5413A")

root = empty("Character")
arm = char_body.build_armature(root)

# ---------------- Körper ----------------
body = char_body.skin_body()
char_body.cut_and_color(body, skin, top, pants, shoes, sole, belt)
char_body.weight_to_bones(body, arm)
body.parent = arm


def attach(obj, bone):
    """Hängt ein Objekt (Position in Weltkoordinaten) an einen Knochen."""
    world = obj.matrix_basis.copy()
    obj.parent = arm
    obj.parent_type = 'BONE'
    obj.parent_bone = bone
    b = arm.data.bones[bone]
    obj.matrix_parent_inverse = (arm.matrix_world @ b.matrix_local @ Matrix.Translation((0, b.length, 0))).inverted()
    obj.matrix_basis = world
    return obj


def part(name, bone, loc=(0, 0, 0)):
    """Sammler, der an einem Knochen hängt; die Teile darunter hängen normal daran.
    loc ist sein Drehpunkt (für das Nachschwingen von Haaren, Hüten und Rucksäcken in Unity)."""
    o = attach(empty(name, loc), bone)
    bpy.context.view_layer.update()
    return o


def under(obj, p):
    obj.parent = p
    obj.matrix_parent_inverse = p.matrix_world.inverted()
    return obj


# ---------------- Kopf ----------------
HC = (0.0, 0.004, 1.312)            # Mittelpunkt des Kopfes
HR = (0.128, 0.138, 0.150)          # Radien


def at(dx=0.0, dy=0.0, dz=0.0):
    return (HC[0] + dx, HC[1] + dy, HC[2] + dz)


attach(ellip("HeadMesh", HR, HC, skin, segs=20, rings=12), "Head")
for sx in (1, -1):
    attach(ellip("Ear", (0.018, 0.026, 0.036), at(0.126 * sx, 0.006, -0.004), skin, segs=10, rings=6), "Head")
    attach(ellip("Eye", (0.020, 0.012, 0.030), at(0.054 * sx, -0.128, 0.004), eye, segs=12, rings=8), "Head")
attach(ellip("Nose", (0.016, 0.018, 0.018), at(0, -0.139, -0.020), skin, segs=10, rings=6), "Head")


def cap(name, scale, material, hairline, thick, parent, radii=HR, center=HC):
    """Schale über dem Kopf. hairline(x, y) = Höhe (relativ zur Kopfmitte), unter der die Schale endet."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=22, v_segments=14, radius=1.0)
    for v in bm.verts:
        v.co.x *= radii[0] * scale
        v.co.y *= radii[1] * scale
        v.co.z *= radii[2] * scale
        line = hairline(v.co.x, v.co.y)
        if v.co.z < line:
            v.co.z = line
            v.co.x *= 0.93
            v.co.y *= 0.93
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.location = center
    me.materials.append(material)
    bpy.context.view_layer.objects.active = o
    mod = o.modifiers.new("Solid", 'SOLIDIFY')
    mod.thickness = thick
    mod.offset = -1
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons:
        p.use_smooth = True
    return under(o, parent)


def line_short(x, y):
    # Stirn vorn hoch, an den Seiten tiefer, im Nacken am tiefsten
    if y < -0.03:
        return 0.062
    if abs(x) > 0.075:
        return -0.012
    return -0.062


def line_buzz(x, y):
    return 0.045 if y < -0.03 else (0.0 if abs(x) > 0.075 else -0.04)


h = part("Hair_Short", "Head", HC)
cap("Cap", 1.07, hair, line_short, 0.014, h)
h = part("Hair_Buzz", "Head", HC)
cap("Cap", 1.03, hair, line_buzz, 0.006, h)
h = part("Hair_Long", "Head", HC)
cap("Cap", 1.08, hair, line_short, 0.014, h)
under(ellip("Back", (0.142, 0.066, 0.190), at(0, 0.098, -0.130), hair, segs=16, rings=10), h)
for sx in (1, -1):
    under(ellip("Lock", (0.030, 0.052, 0.120), at(0.126 * sx, 0.030, -0.080), hair, segs=12, rings=8), h)
h = part("Hair_Mohawk", "Head", HC)
under(ellip("Crest", (0.036, 0.150, 0.235), at(0, 0.004, 0.0), hair, segs=14, rings=10, cut=lambda x, y, z: z < 0.0), h)
h = part("Hair_Bun", "Head", HC)
cap("Cap", 1.07, hair, line_short, 0.014, h)
under(ellip("Bun", (0.062, 0.062, 0.062), at(0, 0.080, 0.152), hair, segs=14, rings=8), h)

# ---------------- Hüte ----------------
h = part("Hat_Cap", "Head", HC)
cap("Dome", 1.10, acc1, lambda x, y: 0.050 if y < 0 else -0.030, 0.014, h)
under(slab("Visor", (0.190, 0.120, 0.014), at(0, -0.168, 0.052), acc1, rot=(-9, 0, 0), taper=0.82, bevel=0.005), h)
under(ellip("Button", (0.016, 0.016, 0.012), at(0, 0, 0.158), acc2, segs=8, rings=5), h)

h = part("Hat_Beanie", "Head", HC)
cap("Dome", 1.12, acc1, lambda x, y: 0.030 if y < 0 else -0.045, 0.020, h)
under(torus("Fold", 0.138, 0.028, at(0, 0.004, 0.038), acc2, scale=(1.0, 1.05, 1.0), major_seg=22, minor_seg=8), h)
under(ellip("Pom", (0.042, 0.042, 0.042), at(0, 0, 0.180), acc2, segs=12, rings=8), h)

h = part("Hat_Cowboy", "Head", HC)
under(ellip("Brim", (0.265, 0.280, 0.020), at(0, 0, 0.100), acc1, segs=24, rings=6), h)
under(ellip("Crown", (0.118, 0.128, 0.108), at(0, 0, 0.150), acc1, segs=18, rings=10), h)
under(torus("Band", 0.122, 0.012, at(0, 0, 0.118), acc2, scale=(1.0, 1.06, 1.0), major_seg=20, minor_seg=6), h)

h = part("Hat_Goggles", "Head", HC)
under(torus("Strap", 0.140, 0.014, at(0, 0.004, 0.066), acc2, scale=(1.0, 1.05, 1.0), major_seg=22, minor_seg=6), h)
for sx in (1, -1):
    under(ellip("Rim", (0.046, 0.026, 0.046), at(0.058 * sx, -0.130, 0.080), acc1, segs=14, rings=8), h)
    under(ellip("Lens", (0.034, 0.016, 0.034), at(0.058 * sx, -0.150, 0.080), glass, segs=12, rings=8), h)

h = part("Hat_Helmet", "Head", HC)
cap("Dome", 1.14, acc1, lambda x, y: 0.020 if y < 0 else -0.060, 0.020, h)
under(torus("Rim", 0.146, 0.015, at(0, 0.004, 0.026), acc2, scale=(1.0, 1.05, 1.0), major_seg=22, minor_seg=6), h)
under(ellip("Ridge", (0.026, 0.150, 0.030), at(0, 0.000, 0.160), acc2, segs=12, rings=6), h)
under(ellip("Lamp", (0.030, 0.022, 0.030), at(0, -0.160, 0.094), acc2, segs=10, rings=6), h)

# ---------------- Rucksäcke (hinten = Blender +Y) ----------------
b = part("Backpack_Small", "Chest", (0, 0.15, 1.0))
under(slab("Bag", (0.240, 0.110, 0.250), (0, 0.150, 1.020), acc1, taper=0.93, bevel=0.030), b)
under(slab("Flap", (0.250, 0.120, 0.070), (0, 0.152, 1.130), acc2, bevel=0.022), b)
under(slab("Pocket", (0.150, 0.040, 0.100), (0, 0.222, 0.990), acc2, bevel=0.018), b)

b = part("Backpack_Big", "Chest", (0, 0.15, 1.0))
under(slab("Bag", (0.310, 0.160, 0.400), (0, 0.172, 1.000), acc1, taper=0.94, bevel=0.036), b)
under(slab("Lid", (0.320, 0.168, 0.075), (0, 0.174, 1.220), acc2, bevel=0.026), b)
for sx in (1, -1):
    under(slab("Pocket", (0.100, 0.050, 0.160), (0.090 * sx, 0.260, 0.940), acc2, bevel=0.020), b)

b = part("Backpack_Scout", "Chest", (0, 0.15, 1.0))
under(slab("Bag", (0.270, 0.130, 0.330), (0, 0.160, 1.010), acc1, taper=0.93, bevel=0.032), b)
under(slab("Flap", (0.280, 0.140, 0.090), (0, 0.164, 1.150), acc2, bevel=0.024), b)
under(ellip("Bedroll", (0.150, 0.055, 0.055), (0, 0.170, 0.860), acc2, segs=14, rings=8), b)

# ---------------- Extras für NPCs ----------------
e = part("Extra_Beard", "Head", HC)
under(ellip("Beard", (HR[0] * 1.05, HR[1] * 1.04, HR[2] * 1.03), (HC[0], HC[1] - 0.004, HC[2] - 0.006), hair, segs=20, rings=12,
            cut=lambda x, y, z: z > -0.030 or y > 0.030, thick=0.016), e)
under(ellip("Mustache", (0.050, 0.020, 0.016), at(0, -0.138, -0.052), hair, segs=12, rings=6), e)

e = part("Extra_Apron", "Chest", (0, 0, 1.0))
under(slab("Apron", (0.270, 0.022, 0.300), (0, -0.118, 0.880), apron_m, bevel=0.008), e)
under(slab("Bib", (0.150, 0.022, 0.100), (0, -0.114, 1.060), apron_m, taper=0.8, bevel=0.008), e)
under(torus("NeckStrap", 0.080, 0.008, (0, 0.002, 1.115), apron_m, major_seg=14, minor_seg=5), e)

e = part("Extra_Vest", "Chest", (0, 0, 1.0))
under(slab("Vest", (0.345, 0.230, 0.255), (0, 0, 1.015), vest_m, taper=0.95, bevel=0.050), e)
for sx in (1, -1):
    under(slab("Plate", (0.080, 0.020, 0.095), (0.085 * sx, -0.124, 1.040), acc2, bevel=0.010), e)
under(slab("Badge", (0.032, 0.014, 0.032), (-0.095, -0.130, 1.100), gold, bevel=0.006), e)

e = part("Extra_Scarf", "Neck", (0, 0, 1.12))
under(torus("Scarf", 0.088, 0.032, (0, 0.002, 1.122), scarf_m, scale=(1.0, 0.9, 1.0), major_seg=18, minor_seg=8), e)
under(slab("Tail", (0.060, 0.022, 0.170), (0.060, -0.098, 1.045), scarf_m, taper=0.8, bevel=0.008), e)

e = part("Extra_Glasses", "Head", HC)
for sx in (1, -1):
    under(torus("Rim", 0.030, 0.0055, at(0.054 * sx, -0.136, 0.004), acc2, rot=(90, 0, 0), major_seg=14, minor_seg=5), e)
    under(slab("Arm", (0.008, 0.120, 0.008), at(0.118 * sx, -0.066, 0.008), acc2), e)
under(slab("Bridge", (0.030, 0.008, 0.008), at(0, -0.142, 0.014), acc2), e)

e = part("Extra_Tape", "Chest", (0, 0, 1.0))
under(torus("Tape", 0.118, 0.014, (0, 0.002, 1.040), tape_m, scale=(1.0, 0.85, 1.0), major_seg=18, minor_seg=6, rot=(0, 35, 0)), e)

hx = char_body.mirror(char_body.J["wrist"])[0]          # x der rechten Hand
e = part("Extra_Cane", "HandR", (hx, -0.012, 0.58))
under(slab("Cane", (0.024, 0.024, 0.66), (hx, -0.016, 0.33), wood_m, bevel=0.006), e)
under(slab("Handle", (0.024, 0.100, 0.024), (hx, -0.050, 0.672), wood_m, bevel=0.006), e)

# Haltepunkt für Waffen (Griff in der rechten Hand)
attach(empty("HandHold", (hx, -0.014, 0.585)), "HandR")

# ---------------- Animationen ----------------
bpy.context.scene.render.fps = char_anim.FPS
bpy.context.scene.render.fps_base = 1.0
rig = char_anim.Rig(arm)
char_anim.build_all(rig)

# ---------------- Export ----------------
out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models")
os.makedirs(out, exist_ok=True)
for o in bpy.data.objects:
    o.select_set(False)
for o in [root] + lp.descendants(root):
    o.select_set(True)
bpy.context.view_layer.objects.active = root
arm.data.pose_position = 'POSE'
bpy.ops.export_scene.fbx(
    filepath=os.path.join(out, "Character.fbx"),
    use_selection=True,
    object_types={'MESH', 'EMPTY', 'ARMATURE'},
    apply_scale_options='FBX_SCALE_ALL',
    bake_space_transform=False,
    axis_forward='-Z', axis_up='Y',
    add_leaf_bones=False,
    mesh_smooth_type='FACE',
    path_mode='STRIP',
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_bones=True,
    bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0,
)
print("ok", len(bpy.data.objects), "objects,", len(bpy.data.actions), "actions")
