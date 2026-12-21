"""Lager-Modelle: eigenes Zelt und Wegweiser zum Raid, dazu die Shop-Icons für Händlerstand und Schneiderzelt.
Ausführen in Blender: exec(open(pfad).read()). Baut in einer eigenen Szene, die offene Szene bleibt unberührt.
Vorderseite = Blender +Y (Unity -Z, zur Kamera hin).
"""
import os
import bpy
from mathutils import Vector

# Superseded by tools/blender/camp (run.py, environment.py): this script would overwrite the new models and icons.
if not os.environ.get("DUSTLINE_OLD_CAMP"):
    raise RuntimeError("The camp models are built by tools/blender/camp now. Set DUSTLINE_OLD_CAMP=1 to build the old ones anyway.")

_here = os.path.dirname(globals().get("__file__") or "")
_cands = [os.path.join(_here, "..", ".."), os.environ.get("DUSTLINE_ROOT"),
          os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
_root = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not _root:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")

previous = bpy.context.window.scene
scene = bpy.data.scenes.new("CampModels")
bpy.context.window.scene = scene

# Helfer und die Stände aus make_hub.py laden, ohne dort etwas zu bauen
hub = {"TARGETS": [], "__file__": os.path.join(_root, "tools", "blender", "make_hub.py")}
exec(open(hub["__file__"], encoding="utf-8").read(), hub)
lp, props, P = hub["lp"], hub["props"], hub["P"]
box, cyl, wedge, empty = hub["box"], hub["cyl"], hub["wedge"], hub["empty"]
import style
style.ACTIVE = True
props.palette()

ICONS = os.path.join(_root, "Assets", "_Project", "Resources", "Icons")


def home_tent():
    r = empty("HomeTent")
    box("Floor", (3.8, 3.6, 0.08), (0, -0.1, 0.04), P['canvas_b'], 0.02, 1, parent=r)
    wedge("Prop_Canvas", (3.0, 2.7, 2.1), (0, -0.45, 0.08), P['canvas'], 0.03, parent=r)
    # offener Eingang vorn: dunkle Öffnung und zwei zurückgeschlagene Klappen
    wedge("Deco_Inside", (1.5, 0.06, 1.5), (0, 0.93, 0.08), P['wood_d'], 0.0, parent=r)
    for sx in (-1, 1):
        box("Deco_Flap", (0.16, 0.08, 1.45), (sx * 0.72, 0.97, 0.72), P['canvas_r'], 0.02, 1, rot=(0, -sx * 27, 0), parent=r)
        cyl("Prop_Peg", 0.04, 0.3, (sx * 1.75, 1.0, 0.15), P['wood_d'], 6, 0, 1, parent=r)
        box("Deco_Rope", (0.02, 0.02, 1.15), (sx * 1.45, 0.98, 0.55), P['canvas_b'], 0.0, 1, rot=(0, -sx * 36, 0), parent=r)
    box("Deco_Ridge", (0.1, 2.9, 0.1), (0, -0.45, 2.18), P['wood_d'], 0.02, 1, parent=r)
    cyl("Prop_FlagPole", 0.035, 0.7, (0, 0.95, 2.45), P['wood_d'], 6, 0, 1, parent=r)
    box("Deco_Flag", (0.55, 0.03, 0.32), (0.3, 0.95, 2.62), P['red'], 0.01, 1, parent=r)
    cyl("Deco_Bedroll", 0.18, 0.9, (-1.35, 1.35, 0.27), P['green'], 10, 0.02, 1, rot=(0, 90, 0), parent=r)
    props.crate("Prop_Crate", r, (1.55, 1.25, 0.08), 0.55, 12)
    box("Deco_Lantern", (0.2, 0.2, 0.28), (1.55, 1.25, 0.79), P['glow'], 0.05, 2, parent=r)
    return r


def signpost():
    r = empty("Signpost")
    for sx in (-1, 1):
        box("Prop_Post", (0.14, 0.14, 2.3), (sx * 0.75, 0, 1.15), P['wood_d'], 0.03, 1, parent=r)
    box("Prop_Board", (1.9, 0.1, 0.55), (0, 0.02, 1.75), P['wood'], 0.03, 1, parent=r)
    # Pfeil nach draußen (Richtung -Y, also weg vom Lager) und Warnfarbe
    wedge("Deco_Arrow", (0.55, 0.04, 0.4), (0, 0.09, 1.55), P['yellow'], 0.0, parent=r)
    box("Deco_Stripe", (1.9, 0.11, 0.1), (0, 0.02, 2.08), P['red'], 0.02, 1, parent=r)
    box("Deco_Lantern", (0.22, 0.22, 0.3), (0.75, 0, 2.45), P['glow'], 0.05, 2, parent=r)
    for x, y, s in ((-1.0, 0.2, 0.22), (1.05, -0.1, 0.16), (-0.55, -0.2, 0.13)):
        box("Deco_Stone", (s * 1.3, s, s * 0.7), (x, y, s * 0.3), P['concrete'], 0.04, 1, parent=r)
    return r


def clear():
    for obj in list(scene.collection.all_objects):
        if obj.type != 'CAMERA':
            bpy.data.objects.remove(obj, do_unlink=True)


for name, build, interact in (("home_tent", home_tent, (0, 1.9, 0.1)), ("signpost", signpost, (0, 0.9, 0.05))):
    clear()
    hub["export"](hub["OUT_HUB"], name, build(), interact)

# ---------------- Icons ----------------
scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.resolution_x = 512
scene.render.resolution_y = 512
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_object_outline = False
scene.display.shading.show_specular_highlight = False
scene.view_settings.view_transform = 'Standard'
scene.view_settings.exposure = 0.8
cam_data = bpy.data.cameras.new("CampCam")
cam_data.type = 'ORTHO'
cam_data.ortho_scale = 6.3
cam = bpy.data.objects.new("CampCam", cam_data)


def viewport_colors():
    # Workbench zeichnet die Viewport-Farbe, die Materialien tragen ihre Farbe im Shader
    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        node = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if node is not None:
            m.diffuse_color = node.inputs["Base Color"].default_value


for icon, build in (("bld_trader_post", hub["hub_stall"]), ("bld_tailor_tent", hub["hub_tailor"])):
    clear()
    root = build()
    style.finish([root])
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    target = Vector((0, 0, 1.6))
    cam.location = target + Vector((0.75, 1.0, 0.75)).normalized() * 14
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    viewport_colors()
    scene.render.filepath = os.path.join(ICONS, icon + ".png")
    bpy.ops.render.render(write_still=True)

clear()
bpy.context.window.scene = previous
bpy.data.scenes.remove(scene)
print("camp done")
