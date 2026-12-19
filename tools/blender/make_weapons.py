"""Neue Waffen (auch Sci-Fi) und Energiezellen: Modelle nach Art/Models/Items, Icons nach UI/Icons.
In Blender: exec(open(pfad).read()). Baut in einer eigenen Szene, die offene Szene bleibt unberührt.
Waffen: Griff im Ursprung, Lauf nach -Y, oben = +Z (wie make_items.py).
"""
import os
import bpy
from mathutils import Vector

_here = os.path.dirname(globals().get("__file__") or "")
_cands = [os.path.join(_here, "..", ".."), os.environ.get("DUSTLINE_ROOT"),
          os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
_root = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not _root:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")

previous = bpy.context.window.scene
scene = bpy.data.scenes.new("WeaponModels")
bpy.context.window.scene = scene

# Helfer aus make_items.py laden, ohne dort etwas zu bauen
ns = {"TARGETS": [], "__file__": os.path.join(_root, "tools", "blender", "make_items.py")}
exec(open(ns["__file__"], encoding="utf-8").read(), ns)
lp, props, P = ns["lp"], ns["props"], ns["P"]
box, cyl, empty, mat, guard = ns["box"], ns["cyl"], ns["empty"], ns["mat"], ns["guard"]
torus, add_muzzle_point = ns["torus"], ns["add_muzzle_point"]
props.palette()

CYAN = mat("Mat_Glow_Cyan", "#3FE8FF", 0.3)
GREEN = mat("Mat_Glow_Green", "#7BFF5A", 0.3)
VIOLET = mat("Mat_Glow_Violet", "#9D7BFF", 0.3)
PINK = mat("Mat_Glow_Pink", "#FF4FC3", 0.3)
WHITE = mat("Mat_SciWhite", "#DCE3EC", 0.4)
NAVY = mat("Mat_SciNavy", "#2C3550", 0.5)


def sawed_off():
    r = empty("sawed_off")
    for sx in (-1, 1):
        cyl("Barrel", 0.028, 0.3, (sx * 0.03, -0.22, 0.09), P['metal_d'], 10, 0.004, 1, rot=(90, 0, 0), parent=r)
    box("Receiver", (0.11, 0.14, 0.09), (0, -0.02, 0.08), P['metal'], 0.015, 2, parent=r)
    box("Fore", (0.09, 0.14, 0.05), (0, -0.19, 0.045), P['wood'], 0.015, 2, parent=r)
    box("Grip", (0.055, 0.09, 0.17), (0, 0.07, -0.005), P['wood_d'], 0.018, 2, rot=(-38, 0, 0), parent=r)
    box("Band", (0.12, 0.025, 0.07), (0, -0.3, 0.09), P['orange'], 0.006, 1, parent=r)
    guard(r, -0.03, 0.02)
    return r


def hand_cannon():
    r = empty("hand_cannon")
    box("Slide", (0.085, 0.3, 0.1), (0, -0.12, 0.09), P['silver'], 0.014, 2, parent=r)
    box("Barrel", (0.06, 0.12, 0.07), (0, -0.33, 0.095), P['metal_d'], 0.01, 1, parent=r)
    for i in range(3):
        box("Vent", (0.064, 0.018, 0.02), (0, -0.3 - i * 0.032, 0.128), P['black'], 0.002, 1, parent=r)
    box("Frame", (0.07, 0.2, 0.05), (0, -0.08, 0.025), P['metal_d'], 0.01, 1, parent=r)
    box("Grip", (0.065, 0.085, 0.17), (0, 0.035, -0.035), P['black'], 0.016, 2, rot=(-14, 0, 0), parent=r)
    box("Inlay", (0.07, 0.04, 0.08), (0, 0.04, -0.035), P['gold'], 0.008, 1, rot=(-14, 0, 0), parent=r)
    box("Sight", (0.02, 0.03, 0.025), (0, 0.0, 0.152), P['black'], 0.003, 1, parent=r)
    guard(r, -0.06, 0.0)
    return r


def ridge_dmr():
    r = empty("ridge_dmr")
    olive = mat("Mat_Olive", "#5B6B3A")
    box("Body", (0.06, 0.4, 0.09), (0, -0.08, 0.085), olive, 0.012, 2, parent=r)
    box("Hand", (0.055, 0.3, 0.06), (0, -0.42, 0.08), P['metal_d'], 0.01, 1, parent=r)
    box("Barrel", (0.024, 0.3, 0.024), (0, -0.72, 0.085), P['metal'], 0.005, 1, parent=r)
    box("Mag", (0.05, 0.09, 0.16), (0, -0.12, -0.04), P['metal_d'], 0.01, 1, rot=(10, 0, 0), parent=r)
    box("Grip", (0.05, 0.07, 0.14), (0, 0.03, -0.02), P['rubber'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.055, 0.2, 0.06), (0, 0.22, 0.085), olive, 0.012, 2, parent=r)
    box("Butt", (0.055, 0.05, 0.14), (0, 0.33, 0.06), P['black'], 0.01, 1, parent=r)
    cyl("Scope", 0.034, 0.24, (0, -0.08, 0.175), P['black'], 12, 0.006, 1, rot=(90, 0, 0), parent=r)
    cyl("Lens", 0.04, 0.03, (0, -0.21, 0.175), P['glass'], 12, 0.002, 1, rot=(90, 0, 0), parent=r)
    box("Mount", (0.02, 0.12, 0.04), (0, -0.08, 0.14), P['metal_d'], 0.004, 1, parent=r)
    guard(r, -0.02, 0.02)
    return r


def grinder_lmg():
    r = empty("grinder_lmg")
    box("Body", (0.11, 0.42, 0.13), (0, -0.08, 0.085), P['metal_d'], 0.018, 2, parent=r)
    cyl("Jacket", 0.05, 0.3, (0, -0.44, 0.095), P['metal'], 12, 0.006, 1, rot=(90, 0, 0), parent=r)
    for i in range(4):
        cyl("Ring", 0.056, 0.02, (0, -0.33 - i * 0.07, 0.095), P['black'], 12, 0.003, 1, rot=(90, 0, 0), parent=r)
    box("Barrel", (0.035, 0.14, 0.035), (0, -0.65, 0.095), P['silver'], 0.006, 1, parent=r)
    cyl("Drum", 0.11, 0.12, (0, -0.13, -0.05), P['red'], 14, 0.012, 2, rot=(0, 90, 0), parent=r)
    cyl("Hub", 0.04, 0.13, (0, -0.13, -0.05), P['gold'], 10, 0.004, 1, rot=(0, 90, 0), parent=r)
    box("Grip", (0.055, 0.075, 0.14), (0, 0.06, -0.02), P['rubber'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.08, 0.2, 0.11), (0, 0.22, 0.07), P['black'], 0.016, 2, parent=r)
    box("Handle", (0.03, 0.2, 0.03), (0, -0.12, 0.2), P['metal'], 0.006, 1, parent=r)
    for sy in (-0.04, -0.2):
        box("Post", (0.025, 0.03, 0.06), (0, sy, 0.165), P['metal'], 0.004, 1, parent=r)
    guard(r, 0.0, 0.02)
    return r


def arc_pistol():
    r = empty("arc_pistol")
    box("Body", (0.075, 0.22, 0.095), (0, -0.07, 0.085), WHITE, 0.024, 3, parent=r)
    box("Barrel", (0.035, 0.14, 0.035), (0, -0.24, 0.09), NAVY, 0.008, 1, parent=r)
    for i in range(3):
        torus("Coil", 0.035, 0.009, (0, -0.2 - i * 0.045, 0.09), CYAN, r, rot=(90, 0, 0), segs=14, minor_segs=6)
    box("Core", (0.08, 0.1, 0.035), (0, -0.07, 0.09), CYAN, 0.008, 1, parent=r)
    box("Grip", (0.05, 0.075, 0.15), (0, 0.025, -0.01), NAVY, 0.016, 2, rot=(-18, 0, 0), parent=r)
    box("Fin", (0.015, 0.14, 0.035), (0, -0.04, 0.15), NAVY, 0.006, 1, parent=r)
    guard(r, -0.05, 0.02)
    return r


def plasma_rifle():
    r = empty("plasma_rifle")
    box("Body", (0.1, 0.4, 0.13), (0, -0.1, 0.085), NAVY, 0.03, 3, parent=r)
    box("Shell", (0.11, 0.24, 0.06), (0, -0.08, 0.14), WHITE, 0.022, 3, parent=r)
    cyl("Tank", 0.07, 0.16, (0, -0.1, -0.02), GREEN, 14, 0.02, 2, rot=(90, 0, 0), parent=r)
    for sx in (-1, 1):
        box("Prong", (0.022, 0.28, 0.04), (sx * 0.045, -0.43, 0.09), WHITE, 0.008, 1, parent=r)
    box("Barrel", (0.045, 0.22, 0.045), (0, -0.4, 0.09), GREEN, 0.014, 2, parent=r)
    box("Grip", (0.05, 0.075, 0.14), (0, 0.04, -0.02), P['rubber'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.07, 0.22, 0.1), (0, 0.2, 0.07), NAVY, 0.026, 3, parent=r)
    guard(r, -0.01, 0.02)
    return r


def tesla_scatter():
    r = empty("tesla_scatter")
    box("Body", (0.12, 0.3, 0.12), (0, -0.05, 0.085), P['metal_d'], 0.025, 3, parent=r)
    for sx in (-1, 1):
        cyl("Barrel", 0.03, 0.26, (sx * 0.05, -0.32, 0.09), NAVY, 10, 0.005, 1, rot=(90, 0, 0), parent=r)
        for i in range(3):
            torus("Coil", 0.034, 0.008, (sx * 0.05, -0.27 - i * 0.065, 0.09), VIOLET, r, rot=(90, 0, 0), segs=12, minor_segs=6)
        ns["sphere"]("Tip", 0.022, (sx * 0.05, -0.46, 0.09), VIOLET, 10, parent=r)
    cyl("Cell", 0.055, 0.14, (0, -0.02, 0.18), VIOLET, 12, 0.012, 2, rot=(90, 0, 0), parent=r)
    box("Grip", (0.055, 0.075, 0.15), (0, 0.06, -0.015), P['rubber'], 0.012, 2, rot=(-18, 0, 0), parent=r)
    box("Stock", (0.07, 0.14, 0.08), (0, 0.17, 0.08), WHITE, 0.02, 2, parent=r)
    guard(r, 0.0, 0.02)
    return r


def rail_gun():
    r = empty("rail_gun")
    box("Body", (0.11, 0.36, 0.14), (0, -0.04, 0.085), WHITE, 0.025, 3, parent=r)
    for z in (0.045, 0.135):
        box("Rail", (0.05, 0.62, 0.03), (0, -0.52, z), NAVY, 0.007, 1, parent=r)
    box("Barrel", (0.02, 0.6, 0.025), (0, -0.52, 0.09), PINK, 0.004, 1, parent=r)
    for i in range(4):
        box("Clamp", (0.085, 0.04, 0.14), (0, -0.3 - i * 0.14, 0.09), P['metal'], 0.008, 1, parent=r)
    box("Coil", (0.12, 0.12, 0.06), (0, -0.06, 0.09), PINK, 0.012, 2, parent=r)
    box("Grip", (0.055, 0.075, 0.15), (0, 0.05, -0.025), NAVY, 0.014, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.07, 0.24, 0.1), (0, 0.24, 0.065), NAVY, 0.022, 3, parent=r)
    cyl("Scope", 0.032, 0.2, (0, -0.06, 0.2), P['black'], 12, 0.006, 1, rot=(90, 0, 0), parent=r)
    box("Mount", (0.02, 0.09, 0.05), (0, -0.06, 0.17), NAVY, 0.004, 1, parent=r)
    guard(r, -0.01, 0.01)
    return r


def energy_cell():
    r = empty("energy_cell")
    for i, x in enumerate((-0.07, 0.0, 0.07)):
        cyl("Cell", 0.03, 0.16, (x, 0.0, 0.08), CYAN, 12, 0.006, 1, parent=r)
        for z in (0.012, 0.165):
            cyl("Cap", 0.034, 0.026, (x, 0.0, z), NAVY, 12, 0.004, 1, parent=r)
    box("Band", (0.215, 0.07, 0.035), (0, 0, 0.075), P['yellow'], 0.006, 1, parent=r)
    return r


GUNS = (sawed_off, hand_cannon, ridge_dmr, grinder_lmg, arc_pistol, plasma_rifle, tesla_scatter, rail_gun)
MODELS = os.path.join(_root, "Assets", "_Project", "Art", "Models", "Items")
ICONS = os.path.join(_root, "Assets", "_Project", "UI", "Icons")


def render_icon(root, item_id):
    bpy.context.view_layer.update()
    pts = []
    for o in lp.descendants(root):
        if o.type == 'MESH':
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (lo + hi) / 2
    cam_data = bpy.data.cameras.new("IconCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = (hi - lo).length * 1.12
    cam = bpy.data.objects.new("IconCam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = center + Vector((-1.0, -0.45, 0.55)).normalized() * 5
    cam.rotation_euler = (center - cam.location).normalized().to_track_quat('-Z', 'Y').to_euler()
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    shading = scene.display.shading
    shading.light = 'STUDIO'
    shading.color_type = 'MATERIAL'
    shading.show_object_outline = False
    shading.show_specular_highlight = False
    scene.display.render_aa = '8'
    scene.camera = cam
    scene.render.filepath = os.path.join(ICONS, item_id + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.cameras.remove(cam_data)


built = []
for make in GUNS + (energy_cell,):
    root = make()
    item_id = make.__name__
    if make is not energy_cell:
        add_muzzle_point(root)
    lp.export_fbx(os.path.join(MODELS, item_id + ".fbx"), [root])
    render_icon(root, item_id)
    for o in list(lp.descendants(root)) + [root]:
        bpy.data.objects.remove(o, do_unlink=True)
    built.append(item_id)

bpy.context.window.scene = previous
bpy.data.scenes.remove(scene)
print("weapons done", built)
