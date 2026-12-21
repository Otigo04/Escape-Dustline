"""Die drei Händlerstände: Waffenhändler, Rüstungshändler, Schrotthändler (je 4 x 3 m wie der Händlerstand).
  Waffenhändler   = dunkles Dach mit rotem Streifen, Waffenregale an der Rückwand, Munitionskisten
  Rüstungshändler = blau-weißes Dach, Puppen mit Westen, Schilde an der Wand, Helme auf der Theke
  Schrotthändler  = grünes Dach, Schrotthaufen, Reifen, Waage auf der Theke
Exportiert die FBX nach Art/Models/Hub (mit Interact-Marke wie der Händlerstand) und die Shop-Icons nach Resources/Icons.
In Blender: exec(open(pfad).read()). Baut in einer eigenen Szene, die offene Szene bleibt unberührt.
Vorderseite = Blender +Y (Unity -Z, zur Kamera hin).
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
          os.path.expanduser("~/Documents/GitHub/Escape-Dustline"), os.path.expanduser("~/Desktop/Escape_Dustline")]
_root = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not _root:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")

import sys
sys.path.insert(0, os.path.join(_root, "tools", "blender"))

previous = bpy.context.window.scene
scene = bpy.data.scenes.new("Dealers")
bpy.context.window.scene = scene

# Helfer und den Händlerstand aus make_hub.py laden, ohne dort etwas zu bauen
hub = {"TARGETS": [], "__file__": os.path.join(_root, "tools", "blender", "make_hub.py")}
exec(open(hub["__file__"], encoding="utf-8").read(), hub)
lp, props, P = hub["lp"], hub["props"], hub["P"]
box, cyl, sphere, empty, mat = hub["box"], hub["cyl"], hub["sphere"], hub["empty"], hub["mat"]
awning_roof, planks_wall, sack = hub["awning_roof"], hub["planks_wall"], hub["sack"]
import style
style.ACTIVE = True
props.palette()

ICONS = os.path.join(_root, "Assets", "_Project", "Resources", "Icons")
W, D = 4.0, 3.0
RUST = mat("Mat_Rust", "#9B5A3A")
STEEL = mat("Mat_DealerSteel", "#7C8794")
TIRE = mat("Mat_Tire", "#2B2B30")
ORANGE = mat("Mat_DealerOrange", "#E58A2B")


def frame(name, roof_colors, sign_color, wall=None):
    """Boden, Rückwand, Seitenwände, Pfosten, Dach, Theke und Laternen: das Gerüst aller drei Stände."""
    r = empty(name)
    box("Floor", (W, D, 0.1), (0, 0, 0.05), P['wood_l'], 0.02, 1, parent=r)
    for i in range(6):
        box("Deco_Plank", (W - 0.1, 0.03, 0.012), (0, -D / 2 + 0.25 + i * 0.5, 0.106), P['wood'], 0.004, 1, parent=r)
    planks_wall(r, W - 0.1, -D / 2 + 0.1, 2.4, wall or P['wood'], P['wood_d'])
    for sx in (-1, 1):
        box("Wall_Side", (0.12, 1.3, 1.25), (sx * (W / 2 - 0.08), -0.75, 0.72), P['wood_d'], 0.02, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 2.55), (sx * (W / 2 - 0.1), 0.0, 1.37), P['wood_d'], 0.03, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 3.0), (sx * (W / 2 - 0.1), -D / 2 + 0.2, 1.6), P['wood_d'], 0.03, 1, parent=r)
    awning_roof(r, W, -D / 2 - 0.15, -0.25, 3.0, 2.75, roof_colors)
    # Theke vorn
    box("Prop_Counter", (3.4, 0.8, 1.0), (0, 0.95, 0.6), P['wood'], 0.04, 2, parent=r)
    box("Deco_CounterTop", (3.55, 0.95, 0.08), (0, 0.95, 1.14), P['wood_l'], 0.02, 1, parent=r)
    box("Deco_CounterTrim", (3.5, 0.05, 0.16), (0, 1.38, 0.9), P['wood_d'], 0.02, 1, parent=r)
    for sx in (-1, 1):
        box("Deco_Chain", (0.025, 0.025, 0.35), (sx * 1.1, 0.12, 2.35), P['metal_d'], 0.005, 1, parent=r)
        box("Deco_Lantern", (0.22, 0.22, 0.3), (sx * 1.1, 0.12, 2.1), P['glow'], 0.05, 2, parent=r)
    props.sign("Deco_Sign", r, (0, -D / 2 - 0.05, 3.45), sign_color, 2.4, 0.5)
    return r


def weapon_dealer():
    r = frame("WeaponDealer", [P['metal_d'], P['red']], P['red'])
    # zwei Waffenregale an der Rückwand, dazwischen ein Munitionsbord
    props.rack("Prop_RackA", r, (-1.1, -D / 2 + 0.45, 0.1), 1.5, rot=0, items=('rifle', 'rifle', 'pistol'))
    props.rack("Prop_RackB", r, (1.1, -D / 2 + 0.45, 0.1), 1.5, rot=0, items=('pistol', 'rifle', 'pistol'))
    box("Deco_AmmoShelf", (0.7, 0.3, 0.06), (0, -D / 2 + 0.4, 1.35), P['wood_d'], 0.01, 1, parent=r)
    for i, c in enumerate((P['green'], P['yellow'], P['green'])):
        box("Deco_AmmoBox", (0.18, 0.14, 0.14), (-0.22 + i * 0.22, -D / 2 + 0.4, 1.45), c, 0.02, 1, parent=r)
    # auf der Theke: Pistolen auf einem Tuch, Munitionskisten
    box("Deco_Cloth", (1.3, 0.55, 0.02), (-0.7, 0.95, 1.2), P['canvas_r'], 0.0, 1, parent=r)
    for i in range(3):
        box("Deco_Pistol", (0.3, 0.1, 0.16), (-1.1 + i * 0.4, 0.95, 1.3), P['metal_d'], 0.03, 2, rot=(0, 0, 10 - i * 8), parent=r)
        box("Deco_PistolGrip", (0.09, 0.09, 0.14), (-1.02 + i * 0.4, 0.95, 1.2), P['wood_d'], 0.02, 1, parent=r)
    box("Deco_AmmoCrate", (0.6, 0.38, 0.3), (0.9, 0.95, 1.33), P['green'], 0.03, 2, parent=r)
    box("Deco_AmmoCrate", (0.45, 0.3, 0.24), (1.45, 0.95, 1.3), P['yellow'], 0.03, 2, parent=r)
    box("Deco_PriceTag", (0.8, 0.04, 0.3), (-0.9, 1.4, 0.7), P['white'], 0.01, 1, parent=r)
    # Vorräte seitlich
    props.crate("Prop_Crate", r, (-1.6, -0.4, 0.1), 0.75, 8)
    props.crate("Prop_CrateTop", r, (-1.6, -0.4, 0.85), 0.55, -12)
    props.barrel("Prop_Barrel", r, (1.65, -0.35, 0.1), 0.34, 0.85, P['red'])
    props.sign("Deco_Cross", r, (0, 1.42, 0.55), P['yellow'], 0.5, 0.3)
    return r


def armor_dealer():
    r = frame("ArmorDealer", [P['blue'], P['white']], P['blue'])
    # zwei Puppen mit Westen vor der Rückwand
    for x, c in ((-1.05, P['green']), (-0.3, P['canvas_b'])):
        props.mannequin("Prop_Man", r, (x, -D / 2 + 0.6, 0.1), c)
    # Schilde und Platten an der Wand
    for i, (x, c) in enumerate(((0.55, P['metal']), (1.2, P['silver']), (1.6, P['metal']))):
        box("Deco_Shield", (0.5, 0.08, 0.62), (x, -D / 2 + 0.22, 1.35 + 0.1 * (i % 2)), c, 0.05, 2, parent=r)
        box("Deco_ShieldBoss", (0.16, 0.06, 0.16), (x, -D / 2 + 0.28, 1.35 + 0.1 * (i % 2)), P['gold'], 0.02, 1, parent=r)
    box("Deco_BootShelf", (1.5, 0.3, 0.06), (0.9, -D / 2 + 0.4, 0.75), P['wood_d'], 0.01, 1, parent=r)
    for i in range(3):
        box("Deco_Boot", (0.16, 0.34, 0.2), (0.4 + i * 0.5, -D / 2 + 0.4, 0.88), P['wood'], 0.04, 2, parent=r)
        box("Deco_BootShaft", (0.14, 0.14, 0.26), (0.4 + i * 0.5, -D / 2 + 0.32, 1.02), P['wood'], 0.04, 2, parent=r)
    # auf der Theke: Helme und ein Stapel Platten
    for i, c in enumerate((P['green'], P['yellow'], P['metal'])):
        sphere("Deco_Helmet", 0.2, (-1.15 + i * 0.5, 0.95, 1.3), c, 12, (1, 1, 0.75), parent=r)
        box("Deco_HelmetRim", (0.44, 0.44, 0.04), (-1.15 + i * 0.5, 0.95, 1.2), P['metal_d'], 0.01, 1, parent=r)
    for i in range(3):
        box("Deco_Plate", (0.5, 0.4, 0.07), (1.05, 0.95, 1.22 + i * 0.08), P['silver'] if i % 2 else P['metal'], 0.02, 1, rot=(0, 0, i * 9), parent=r)
    box("Deco_PriceTag", (0.8, 0.04, 0.3), (0.9, 1.4, 0.7), P['white'], 0.01, 1, parent=r)
    props.crate("Prop_Crate", r, (-1.6, -0.45, 0.1), 0.7, 6)
    props.barrel("Prop_Barrel", r, (1.65, -0.35, 0.1), 0.34, 0.85, P['blue'])
    return r


def scrap_dealer():
    r = frame("ScrapDealer", [P['green'], P['canvas_b']], P['yellow'], wall=P['metal_d'])
    # Schrotthaufen hinten links: Platten, Rohre, Teile in Rostfarben
    for i, (x, y, z, sx, sy, sz, rz, c) in enumerate((
            (-1.35, -0.7, 0.2, 0.9, 0.7, 0.3, 8, RUST), (-1.1, -0.75, 0.48, 0.7, 0.55, 0.28, -14, STEEL),
            (-1.5, -0.5, 0.62, 0.5, 0.4, 0.24, 25, P['metal_d']), (-0.8, -0.6, 0.3, 0.45, 0.5, 0.3, -30, P['silver']),
            (-1.25, -0.85, 0.82, 0.4, 0.3, 0.2, 40, RUST))):
        box("Prop_Scrap", (sx, sy, sz), (x, y, z), c, 0.05, 2, rot=(0, 0, rz), parent=r)
    cyl("Deco_Pipe", 0.08, 1.1, (-1.0, -0.3, 0.2), P['metal'], 8, 0.01, 1, rot=(0, 90, 20), parent=r)
    # Reifen und Zahnräder
    cyl("Prop_Tire", 0.45, 0.28, (1.55, -0.75, 0.3), TIRE, 14, 0.06, 2, rot=(0, 90, 0), parent=r)
    cyl("Deco_TireHub", 0.2, 0.3, (1.55, -0.75, 0.3), P['metal'], 10, 0.02, 1, rot=(0, 90, 0), parent=r)
    cyl("Prop_Tire", 0.4, 0.26, (1.5, -0.65, 0.62), TIRE, 14, 0.06, 2, parent=r)
    for x, s in ((0.1, 0.34), (0.75, 0.24)):
        cyl("Deco_Gear", s, 0.08, (x, -D / 2 + 0.25, 1.5 + (0.3 if s < 0.3 else 0)), P['gold'] if s < 0.3 else STEEL, 10, 0.02, 1, rot=(90, 0, 0), parent=r)
    # Waage auf der Theke und Kisten mit Teilen
    box("Deco_ScaleBase", (0.5, 0.3, 0.08), (-0.9, 0.95, 1.22), P['metal_d'], 0.02, 1, parent=r)
    box("Deco_ScalePost", (0.07, 0.07, 0.6), (-0.9, 0.95, 1.55), P['metal'], 0.01, 1, parent=r)
    box("Deco_ScaleBar", (0.9, 0.06, 0.06), (-0.9, 0.95, 1.85), P['metal'], 0.01, 1, parent=r)
    for sx in (-1, 1):
        cyl("Deco_ScalePan", 0.2, 0.04, (-0.9 + sx * 0.4, 0.95, 1.55), P['silver'], 10, 0.01, 1, parent=r)
        box("Deco_ScaleChain", (0.02, 0.02, 0.28), (-0.9 + sx * 0.4, 0.95, 1.7), P['metal_d'], 0.0, 1, parent=r)
    box("Deco_PartsCrate", (0.6, 0.45, 0.28), (0.5, 0.95, 1.32), P['wood'], 0.03, 2, parent=r)
    for i in range(3):
        box("Deco_Part", (0.14, 0.14, 0.12), (0.34 + i * 0.16, 0.95, 1.5), (RUST, STEEL, ORANGE)[i], 0.02, 1, rot=(0, 0, i * 20), parent=r)
    box("Deco_PriceTag", (0.8, 0.04, 0.3), (1.0, 1.4, 0.7), P['yellow'], 0.01, 1, parent=r)
    props.barrel("Prop_Barrel", r, (0.55, -0.9, 0.1), 0.34, 0.85, RUST)
    sack(r, -0.25, -0.95, 0.1, P['canvas'], 12)
    return r


STALLS = (("dealer_weapon", weapon_dealer, "bld_weapon_dealer"), ("dealer_armor", armor_dealer, "bld_armor_dealer"),
          ("dealer_scrap", scrap_dealer, "bld_scrap_dealer"))


def clear():
    for obj in list(scene.collection.all_objects):
        if obj.type != 'CAMERA':
            bpy.data.objects.remove(obj, do_unlink=True)


def viewport_colors():
    # Workbench zeichnet die Viewport-Farbe, die Materialien tragen ihre Farbe im Shader
    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        node = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if node is not None:
            m.diffuse_color = node.inputs["Base Color"].default_value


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
cam_data = bpy.data.cameras.new("DealerCam")
cam_data.type = 'ORTHO'
cam_data.ortho_scale = 6.3
cam = bpy.data.objects.new("DealerCam", cam_data)

for model, build, icon in STALLS:
    clear()
    root = build()
    # Modell wie der Händlerstand: Marke zum Anlaufen vor der Theke
    hub["export"](hub["OUT_HUB"], model, root, (0, 2.2, 0.1))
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
print("dealers done")
