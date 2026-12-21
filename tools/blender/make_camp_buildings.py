"""Lager, Waffenschmiede und Rüstungsschmiede: klein (4 x 4 m), offen und jede mit eigener Silhouette.
  Lager           = Stapel, Kisten und Fässer unter einer schrägen grünen Plane
  Waffenschmiede  = hoher runder Ziegelschornstein mit glühendem Maul und Amboss
  Rüstungsschmiede = blauer Wellblechbogen mit Schild obendrauf
Exportiert die FBX nach Art/Models/Buildings und die Shop-Icons nach Resources/Icons.
In Blender: exec(open(pfad).read()). Baut in einer eigenen Szene, die offene Szene bleibt unberührt.
Offene Seite = Blender +X/+Y (dort steht die Unity-Kamera).
"""
import math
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
scene = bpy.data.scenes.new("CampBuildings")
bpy.context.window.scene = scene

# Helfer aus make_hub.py laden, ohne dort etwas zu bauen
hub = {"TARGETS": [], "__file__": os.path.join(_root, "tools", "blender", "make_hub.py")}
exec(open(hub["__file__"], encoding="utf-8").read(), hub)
lp, props, P = hub["lp"], hub["props"], hub["P"]
box, cyl, empty = hub["box"], hub["cyl"], hub["empty"]
import style
style.ACTIVE = True
props.palette()

OUT = os.path.join(_root, "Assets", "_Project", "Art", "Models", "Buildings")
ICONS = os.path.join(_root, "Assets", "_Project", "Resources", "Icons")
GLOW = lp.mat("Mat_Glow", "#FFB347", 0.4)
STEEL_BLUE = lp.mat("Mat_ArchBlue", "#3D6FA8", 0.5, 0.3)
TARP = lp.mat("Mat_Tarp", "#5E8F4E", 0.9)
BRICK_RED = lp.mat("Mat_Chimney", "#A8533C", 0.9)


def storage():
    r = empty("Storage")
    box("Floor", (3.9, 3.9, 0.08), (0, 0, 0.04), P['wood_d'], 0.02, 1, parent=r)
    # zwei hohe Pfosten hinten, zwei niedrige in der Mitte: schräge Plane nur über der hinteren Hälfte
    for x in (-1.75, 1.75):
        box("Prop_Post", (0.13, 0.13, 2.5), (x, -1.75, 1.25), P['wood_d'], 0.02, 1, parent=r)
        box("Prop_Post", (0.13, 0.13, 1.7), (x, 0.0, 0.85), P['wood_d'], 0.02, 1, parent=r)
    box("Deco_Roof", (3.95, 2.25, 0.09), (0, -0.88, 2.13), TARP, 0.02, 1, rot=(-24.5, 0, 0), parent=r)
    for x in (-1.3, 0.0, 1.3):
        box("Deco_Roof_Stripe", (0.3, 2.28, 0.03), (x, -0.88, 2.19), P['yellow'], 0.005, 1, rot=(-24.5, 0, 0), parent=r)
    # Kistenturm hinten links, Regal hinten rechts
    props.crate("Prop_CrateA", r, (-1.15, -1.15, 0.08), 0.85, 4)
    props.crate("Prop_CrateB", r, (-1.15, -1.15, 0.93), 0.62, -14)
    props.crate("Prop_CrateC", r, (-0.3, -1.25, 0.08), 0.68, -6)
    props.pallet_stack("Prop_Pallets", r, (0.95, -1.1, 0.08), 2, 0)
    # vorn: Fässer und eine große Truhe mit Goldband
    props.barrel("Prop_BarrelA", r, (-1.45, 0.75, 0.08), 0.33, 0.85, P['green'])
    props.barrel("Prop_BarrelB", r, (-1.5, 1.45, 0.08), 0.3, 0.7, P['yellow'])
    box("Prop_Chest", (1.15, 0.7, 0.55), (0.95, 0.55, 0.36), P['wood'], 0.05, 2, parent=r)
    box("Deco_ChestLid", (1.19, 0.74, 0.22), (0.95, 0.55, 0.72), P['wood_l'], 0.09, 3, parent=r)
    for x in (0.55, 1.35):
        box("Deco_ChestBand", (0.11, 0.76, 0.8), (x, 0.55, 0.47), P['gold'], 0.02, 1, parent=r)
    empty("Interact", (0.3, 1.3, 0.08), r)
    return r


def weapon_forge():
    r = empty("WeaponForge")
    cyl("Floor_Stones", 1.95, 0.1, (0, 0, 0.05), P['concrete'], 10, 0.02, 1, parent=r)
    # runder Schornstein hinten: nach oben verjüngt, mit Ringen und glühendem Maul
    cyl("Prop_Kiln", 0.95, 1.5, (-0.75, -0.75, 0.85), BRICK_RED, 12, 0.05, 2, parent=r, r2=0.78)
    cyl("Deco_RingLow", 0.99, 0.14, (-0.75, -0.75, 0.35), P['metal_d'], 12, 0.02, 1, parent=r)
    cyl("Deco_RingTop", 0.82, 0.14, (-0.75, -0.75, 1.62), P['metal_d'], 12, 0.02, 1, parent=r)
    cyl("Prop_Stack", 0.48, 2.0, (-0.75, -0.75, 2.6), BRICK_RED, 10, 0.03, 1, parent=r, r2=0.36)
    cyl("Deco_StackCap", 0.5, 0.2, (-0.75, -0.75, 3.68), P['metal_d'], 10, 0.02, 1, parent=r)
    cyl("Deco_Ember", 0.3, 0.08, (-0.75, -0.75, 3.8), GLOW, 10, 0.0, 1, parent=r)
    box("Deco_Mouth", (0.72, 0.2, 0.55), (-0.2, -0.2, 0.62), P['black'], 0.1, 3, rot=(0, 0, -45), parent=r)
    box("Deco_Fire", (0.54, 0.22, 0.36), (-0.17, -0.17, 0.55), GLOW, 0.1, 3, rot=(0, 0, -45), parent=r)
    # Amboss, Wasserfass, Waffenständer
    props.anvil("Prop_Anvil", r, (0.65, 0.55, 0.1), rot=25)
    props.barrel("Prop_Water", r, (1.3, -0.65, 0.1), 0.32, 0.7, P['blue'])
    box("Deco_Water", (0.4, 0.4, 0.04), (1.3, -0.65, 0.79), P['glass'], 0.18, 3, parent=r)
    props.rack("Prop_Rack", r, (-1.55, 0.85, 0.1), 1.3, rot=-90, items=('rifle', 'pistol'))
    box("Prop_Coal", (0.6, 0.5, 0.28), (0.55, -1.35, 0.24), P['black'], 0.14, 2, parent=r)
    empty("Interact", (0.5, 1.45, 0.1), r)
    return r


def armor_forge():
    r = empty("ArmorForge")
    box("Floor", (3.9, 3.9, 0.08), (0, 0, 0.04), P['metal_d'], 0.02, 1, parent=r)
    # Wellblechbogen: Segmente im Halbkreis, die Röhre läuft von hinten nach vorn (Y)
    radius, segments = 1.7, 11
    for i in range(segments):
        a = math.pi * (i + 0.5) / segments
        x, z = -math.cos(a) * radius, math.sin(a) * radius + 0.12
        length = math.pi * radius / segments + 0.04
        tilt = math.degrees(a) - 90
        box("Wall_Arch" if i in (0, 1, segments - 2, segments - 1) else "Deco_Roof_Arch",
            (length, 2.3, 0.1), (x, -0.7, z), STEEL_BLUE, 0.015, 1, rot=(0, tilt, 0), parent=r)
        box("Deco_Roof_Rib", (length, 0.14, 0.16), (x, 0.45, z), P['yellow'], 0.01, 1, rot=(0, tilt, 0), parent=r)
    # Rückwand
    box("Wall_Back", (2.7, 0.14, 1.35), (0, -1.82, 0.72), P['metal_d'], 0.03, 1, parent=r)
    # Schild-Wappen oben am Eingang
    box("Deco_Roof_Plate", (0.95, 0.12, 0.7), (0, 0.55, 2.05), P['metal'], 0.06, 2, parent=r)
    box("Deco_Roof_Cross", (0.2, 0.06, 0.48), (0, 0.63, 2.05), P['gold'], 0.02, 1, parent=r)
    box("Deco_Roof_Cross", (0.56, 0.06, 0.18), (0, 0.63, 2.12), P['gold'], 0.02, 1, parent=r)
    # Puppe mit Weste, Werkbank, Plattenstapel
    props.mannequin("Prop_Man", r, (-0.85, -0.75, 0.08), P['green'])
    props.table("Prop_Bench", r, (0.55, -0.9, 0.08), (1.3, 0.7), 0.8, P['wood_l'], rot=0)
    for i in range(3):
        box("Deco_Plate", (0.42, 0.34, 0.07), (0.55, -0.9, 0.95 + i * 0.08), P['silver'] if i % 2 else P['metal'],
            0.02, 1, rot=(0, 0, i * 9), parent=r)
    props.barrel("Prop_Barrel", r, (1.45, 1.3, 0.08), 0.3, 0.75, P['blue'])
    props.crate("Prop_Crate", r, (-1.45, 1.35, 0.08), 0.55, 10)
    empty("Interact", (0.3, 1.2, 0.08), r)
    return r


def render_icon(root, name):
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
    cam_data.ortho_scale = (hi - lo).length * 0.95
    cam = bpy.data.objects.new("IconCam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = center + Vector((0.75, 1.0, 0.8)).normalized() * 14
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
    scene.render.filepath = os.path.join(ICONS, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.cameras.remove(cam_data)


for make, model, icon in ((storage, "Storage", "bld_storage"), (weapon_forge, "WeaponForge", "bld_weapon_forge"),
                          (armor_forge, "ArmorForge", "bld_armor_forge")):
    root = make()
    lp.export_fbx(os.path.join(OUT, model + ".fbx"), [root])
    render_icon(root, icon)
    for o in list(lp.descendants(root)) + [root]:
        bpy.data.objects.remove(o, do_unlink=True)

bpy.context.window.scene = previous
bpy.data.scenes.remove(scene)
print("camp buildings done")
