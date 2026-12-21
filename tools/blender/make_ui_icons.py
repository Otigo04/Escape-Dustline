"""Rendert UI-Icons (Münze, Kristall, Hammer, Zahnrad, Geschenk, Person, Kiste, Flagge) und Deko-Icons.
In Blender: exec(open(pfad).read()). Ergebnis: Assets/_Project/Resources/Icons/ui_<name>.png bzw. deco_<id>.png
"""
import sys, os, math
import bpy
from mathutils import Vector
# Projektordner: aus __file__, sonst DUSTLINE_ROOT, sonst ~/Documents/GitHub/Escape-Dustline
_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))

_ICON_ONLY = globals().get("ICON_ONLY")
# make_icons.py liefert Renderfunktionen und MAKERS für Items; wir laden nur dessen Helfer
_src = open(os.path.join(PROJ, "tools", "blender", "make_icons.py"), encoding="utf-8").read()
_src = _src.split("for _id in (ICON_TARGETS")[0]
ICON_TARGETS = ["__none__"]
exec(_src)
ICON_DIR = os.path.join(PROJ, "Assets", "_Project", "Resources", "Icons")
os.makedirs(ICON_DIR, exist_ok=True)

_hub_src = open(os.path.join(PROJ, "tools", "blender", "make_hub.py"), encoding="utf-8").read()
TARGETS = []
exec(_hub_src)

from lp import box, cyl, sphere, wedge, empty, mat
P = props.P


def ui_coin():
    r = empty("Coin")
    cyl("Coin", 0.5, 0.12, (0, 0, 0.06), P['gold'], 24, 0.02, 2, parent=r)
    cyl("Coin_Inner", 0.36, 0.05, (0, 0, 0.14), P['yellow'], 24, 0.01, 1, parent=r)
    box("Coin_Mark", (0.1, 0.34, 0.04), (0, 0, 0.18), P['gold'], 0.01, 1, parent=r)
    r.rotation_euler = (math.radians(75), 0, math.radians(-25))


def ui_crystal():
    c = mat("Mat_CrystalUI", "#5BC8F5", 0.2)
    c2 = mat("Mat_CrystalUIDark", "#3E90C9", 0.2)
    r = empty("Crystal")
    for i in range(6):
        a = math.radians(i * 60)
        box("Crystal_Side", (0.2, 0.34, 0.5), (math.cos(a) * 0.16, math.sin(a) * 0.16, 0.45), c2 if i % 2 else c, 0.03, 1, rot=(0, 0, math.degrees(a)), parent=r)
    sphere("Crystal_Top", 0.3, (0, 0, 0.7), c, 6, (1, 1, 1.6), parent=r)
    sphere("Crystal_Bottom", 0.3, (0, 0, 0.2), c2, 6, (1, 1, 1.2), parent=r)


def ui_hammer():
    r = empty("Hammer")
    box("Handle", (0.14, 0.14, 1.0), (0, 0, 0.5), P['wood'], 0.03, 2, parent=r)
    box("Head", (0.7, 0.28, 0.28), (0, 0, 1.05), P['metal'], 0.04, 2, parent=r)
    box("Head_Dark", (0.2, 0.3, 0.3), (-0.3, 0, 1.05), P['metal_d'], 0.03, 2, parent=r)
    r.rotation_euler = (0, math.radians(35), 0)


def ui_gear():
    r = empty("Gear")
    cyl("Body", 0.4, 0.2, (0, 0, 0.1), P['metal'], 20, 0.03, 2, parent=r)
    cyl("Hub", 0.14, 0.24, (0, 0, 0.12), P['metal_d'], 14, 0.02, 1, parent=r)
    for i in range(8):
        a = i * 45
        box("Tooth", (0.2, 0.17, 0.2), (math.cos(math.radians(a)) * 0.46, math.sin(math.radians(a)) * 0.46, 0.1), P['metal'], 0.02, 1, rot=(0, 0, a), parent=r)
    r.rotation_euler = (math.radians(60), 0, 0)


def ui_gift():
    r = empty("Gift")
    box("Box", (0.8, 0.8, 0.6), (0, 0, 0.3), P['red'], 0.04, 2, parent=r)
    box("Lid", (0.88, 0.88, 0.16), (0, 0, 0.68), P['red'], 0.04, 2, parent=r)
    box("RibbonA", (0.14, 0.9, 0.78), (0, 0, 0.4), P['yellow'], 0.02, 1, parent=r)
    box("RibbonB", (0.9, 0.14, 0.78), (0, 0, 0.4), P['yellow'], 0.02, 1, parent=r)
    box("Bow", (0.3, 0.14, 0.2), (0, 0, 0.86), P['yellow'], 0.03, 2, rot=(0, 25, 0), parent=r)
    box("Bow2", (0.3, 0.14, 0.2), (0, 0, 0.86), P['yellow'], 0.03, 2, rot=(0, -25, 0), parent=r)


def ui_person():
    skin = mat("Mat_SkinUI", "#E3B08C")
    r = empty("Person")
    sphere("Head", 0.34, (0, 0, 1.0), skin, 14, parent=r)
    box("Hair", (0.64, 0.64, 0.24), (0, 0, 1.22), P['wood_d'], 0.06, 2, parent=r)
    box("Body", (0.7, 0.4, 0.7), (0, 0, 0.35), P['blue'], 0.07, 2, parent=r)


def ui_crate():
    r = empty("Crate")
    props.crate("Crate", r, (0, 0, 0), 1.0)
    box("Band", (1.02, 0.12, 1.02), (0, 0, 0.5), P['metal_d'], 0.02, 1, parent=r)


def ui_flag():
    r = empty("Flag")
    cyl("Pole", 0.05, 1.5, (0, 0, 0.75), P['metal_d'], 10, 0.01, 1, parent=r)
    box("Cloth", (0.8, 0.06, 0.55), (0.4, 0, 1.2), P['red'], 0.02, 1, parent=r)
    box("Mark", (0.28, 0.08, 0.28), (0.4, 0, 1.2), P['white'], 0.02, 1, parent=r)


UI_MAKERS = {"ui_coin": ui_coin, "ui_crystal": ui_crystal, "ui_hammer": ui_hammer, "ui_gear": ui_gear, "ui_gift": ui_gift,
             "ui_person": ui_person, "ui_crate": ui_crate, "ui_flag": ui_flag}
# The icons of the decorations (deco_*) come from tools/blender/camp/run.py --icons.


def render_named(name, builder):
    lp.reset()
    props.palette()
    builder()
    bpy.context.view_layer.update()
    objs = list(bpy.data.objects)
    lo, hi = bbox(objs)
    center = (lo + hi) / 2
    size = (hi - lo).length
    cam_data = bpy.data.cameras.new("IconCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = size * 1.12
    cam = bpy.data.objects.new("IconCam", cam_data)
    bpy.context.collection.objects.link(cam)
    direction = Vector((-1.0, -0.45, 0.55)).normalized()
    cam.location = center + direction * 5
    look = (center - cam.location).normalized()
    cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    sc = setup_render()
    sc.camera = cam
    sc.render.filepath = os.path.join(ICON_DIR, name + ".png")
    bpy.ops.render.render(write_still=True)


for _name, _fn in UI_MAKERS.items():
    if _ICON_ONLY and _name not in _ICON_ONLY:
        continue
    render_named(_name, _fn)
print("ui icons done")
