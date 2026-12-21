"""Baukasten für Valeria Village (Bauerndorf im Tal): Windmühle, Getreidesilo, Wachturm, Brunnen, Heu, Zaun,
Tränke, Heuwagen, Ortsschild. Je Teil eine FBX nach Assets/_Project/Art/Models/Valeria/<Name>.fbx, Namen und Maße wie
in ValeriaKit.cs. In Blender: exec(open(pfad).read()). Hilfsfunktionen und Konventionen aus make_suburbs_kit.py
(Unity-Koordinaten, COL_* = Kollision, Deco_Roof* = Dach, Light = Lichtpunkt, Anim_Rotor = dreht sich in ValeriaLife).
Danach in Unity: asset refresh, Dustline > Build Valeria.
"""
import importlib
import math
import os
import sys

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
_cands = [_here, os.path.join(os.environ.get("DUSTLINE_ROOT") or "", "tools", "blender"),
          os.path.join(os.path.expanduser("~"), "Documents", "GitHub", "Escape-Dustline", "tools", "blender"),
          os.path.expanduser("~/Desktop/Escape_Dustline/tools/blender")]
_dir = next(p for p in _cands if p and os.path.isfile(os.path.join(p, "make_suburbs_kit.py")))
if _dir not in sys.path:
    sys.path.insert(0, _dir)
import make_suburbs_kit as kit
importlib.reload(kit)
from make_suburbs_kit import U, ubox, col, M, lp, fp

OUT = os.path.join(kit.PROJ, "Assets", "_Project", "Art", "Models", "Valeria")
os.makedirs(OUT, exist_ok=True)

WOOD = "#7A5B3E"
WOOD_DARK = "#4A3424"
STONE = "#A39A8A"
HAY = "#C9A85A"

# KIT_EXPORT=False in den Exec-Globals (oder Umgebung DUSTLINE_KIT_EXPORT=0): alles bauen, aber keine FBX schreiben
KIT_EXPORT = bool(globals().get("KIT_EXPORT", os.environ.get("DUSTLINE_KIT_EXPORT", "1") != "0"))


def export(root):
    if not KIT_EXPORT:
        print("export off:", root.name)
        return
    lp.export_fbx(os.path.join(OUT, root.name + ".fbx"), [root])
    print("exported", root.name)


def windmill():
    lp.reset()
    root = lp.empty("Windmill")
    stone = M("mill_stone", "#B5AC9A")
    fp.cyl("Tower", 2.3, 8.0, U(0, 4.0, 0), stone, verts=8, r2=1.6, parent=root)
    fp.cyl("Deco_Roof", 1.9, 2.2, U(0, 9.1, 0), M("mill_cap", "#5A4A3C"), verts=8, r2=0.2, parent=root)
    ubox("Deco_Door", (1.1, 2.0, 0.1), (0, 1.0, 2.15), M("wood_dark", WOOD_DARK), root)
    for y in (3.5, 6.0):
        ubox("Deco_Window", (0.6, 0.8, 0.1), (0, y, 2.0 - (y - 3.5) * 0.12), M("Glass_dark", "#2E3A44"), root)
    hub = lp.empty("Anim_Rotor", U(0, 7.6, 2.4), parent=root)
    fp.cyl("Hub", 0.35, 0.5, (0, 0, 0), M("wood_dark", WOOD_DARK), verts=8, rot=(90, 0, 0), parent=hub)
    sail = M("mill_sail", "#D8CFBC")
    frame = M("wood", WOOD)
    for i in range(4):
        a = math.radians(45 + i * 90)
        dx, dy = math.cos(a), math.sin(a)
        # arm and sail in the rotor's plane (Blender x/z, the rotor turns around Blender -y = Unity +z)
        fp.box("Arm", (0.18, 0.12, 4.6), (-dx * 2.4, 0, dy * 2.4), frame, rot=(0, math.degrees(a) - 90, 0), parent=hub)
        fp.box("Sail", (1.2, 0.05, 3.4), (-dx * 2.9 - dy * 0.7, 0.05, dy * 2.9 - dx * 0.7), sail, rot=(0, math.degrees(a) - 90, 0), parent=hub)
    col("Tower", (4.0, 9.0, 4.0), (0, 4.5, 0), root)
    export(root)


def silo():
    lp.reset()
    root = lp.empty("Silo")
    metal = M("silo_metal", "#9AA0A0")
    fp.cyl("Body", 2.2, 9.0, U(0, 4.5, 0), metal, verts=14, parent=root)
    fp.cyl("Deco_Roof", 2.3, 1.4, U(0, 9.7, 0), M("silo_roof", "#7E8484"), verts=14, r2=0.25, parent=root)
    for y in (2.0, 4.5, 7.0):
        fp.cyl("Deco_Ring", 2.25, 0.12, U(0, y, 0), M("rust", "#7A4A32"), verts=14, parent=root)
    ubox("Ladder", (0.5, 9.0, 0.08), (0, 4.5, 2.25), M("wood_dark", WOOD_DARK), root, bevel=0)
    ubox("Chute", (0.5, 0.5, 2.4), (1.6, 2.6, 1.6), metal, root, rot_y=45)
    col("Body", (4.4, 9.0, 4.4), (0, 4.5, 0), root)
    export(root)


def watchtower():
    lp.reset()
    root = lp.empty("Watchtower")
    wood = M("wood", WOOD)
    for x in (-1.3, 1.3):
        for z in (-1.3, 1.3):
            ubox("Leg", (0.25, 5.0, 0.25), (x, 2.5, z), wood, root)
    ubox("Platform", (3.2, 0.2, 3.2), (0, 5.0, 0), wood, root)
    for s in (-1, 1):
        ubox("Rail", (3.2, 1.0, 0.12), (0, 5.6, s * 1.55), wood, root)
        ubox("Rail", (0.12, 1.0, 3.2), (s * 1.55, 5.6, 0), wood, root)
    ubox("Deco_Roof", (3.6, 0.15, 3.6), (0, 7.4, 0), M("tin", "#6A6A64"), root)
    for x in (-1.5, 1.5):
        for z in (-1.5, 1.5):
            ubox("Deco_RoofPost", (0.12, 1.9, 0.12), (x, 6.4, z), wood, root)
    ubox("Ladder", (0.5, 5.0, 0.08), (0, 2.5, 1.62), M("wood_dark", WOOD_DARK), root, bevel=0)
    lp.empty("Light", U(0, 6.8, 0), parent=root)
    for x in (-1.3, 1.3):
        for z in (-1.3, 1.3):
            col("Leg", (0.35, 5.0, 0.35), (x, 2.5, z), root)
    export(root)


def well():
    lp.reset()
    root = lp.empty("Well")
    fp.cyl("Wall", 1.2, 0.9, U(0, 0.45, 0), M("stone_l", STONE), verts=10, parent=root)
    fp.cyl("Deco_Water", 1.0, 0.05, U(0, 0.7, 0), M("water", "#3F6A74"), verts=10, parent=root)
    wood = M("wood", WOOD)
    for s in (-1, 1):
        ubox("Post", (0.15, 2.0, 0.15), (s * 1.0, 1.4, 0), wood, root)
    ubox("Beam", (2.3, 0.15, 0.15), (0, 2.3, 0), wood, root)
    fp.wedge("Deco_Roof", (1.6, 2.6, 0.7), U(0, 2.4, 0), M("shed_roof", "#55504A"), rot=(0, 0, 90), parent=root)
    fp.cyl("Bucket", 0.18, 0.3, U(0.3, 1.2, 0), M("rust", "#7A4A32"), verts=8, parent=root)
    col("Well", (2.6, 1.0, 2.6), (0, 0.5, 0), root)
    export(root)


def hay_bale():
    lp.reset()
    root = lp.empty("HayBale")
    fp.cyl("Bale", 0.7, 1.2, U(0, 0.7, 0), M("hay", HAY), verts=12, rot=(0, 90, 0), parent=root)
    col("Bale", (1.2, 1.4, 1.4), (0, 0.7, 0), root)
    export(root)


def haystack():
    lp.reset()
    root = lp.empty("Haystack")
    hay = M("hay", HAY)
    for x, y, z in ((-0.65, 0.45, 0), (0.65, 0.45, 0), (0, 1.35, 0)):
        ubox("Bale", (1.2, 0.9, 1.0), (x, y, z), hay, root)
    col("Bales", (2.5, 1.8, 1.0), (0, 0.9, 0), root)
    export(root)


def fence_rural():
    lp.reset()
    root = lp.empty("Fence_Rural")
    wood = M("wood", "#8A6E50")
    for x in (-1.4, 1.4):
        ubox("Post", (0.14, 1.2, 0.14), (x, 0.6, 0), wood, root)
    for y in (0.45, 0.9):
        ubox("Rail", (3.0, 0.1, 0.08), (0, y, 0), wood, root, rot_y=2 if y > 0.5 else -2)
    col("Fence", (3.0, 1.2, 0.2), (0, 0.6, 0), root)
    export(root)


def trough():
    lp.reset()
    root = lp.empty("Trough")
    ubox("Body", (2.0, 0.6, 0.7), (0, 0.3, 0), M("wood_dark", WOOD_DARK), root)
    ubox("Deco_Water", (1.8, 0.05, 0.5), (0, 0.55, 0), M("water", "#3F6A74"), root, bevel=0)
    col("Trough", (2.0, 0.6, 0.7), (0, 0.3, 0), root)
    export(root)


def hay_cart():
    lp.reset()
    root = lp.empty("HayCart")
    wood = M("wood", WOOD)
    ubox("Bed", (1.8, 0.2, 3.2), (0, 0.8, 0), wood, root)
    for s in (-1, 1):
        ubox("Side", (0.1, 0.6, 3.2), (s * 0.85, 1.2, 0), wood, root)
        for z in (-1.0, 1.0):
            fp.cyl("Wheel", 0.55, 0.12, U(s * 1.0, 0.55, z), M("wood_dark", WOOD_DARK), verts=10, rot=(0, 90, 0), parent=root)
    ubox("Shaft", (0.1, 0.1, 1.8), (0, 0.7, 2.4), wood, root)
    ubox("Hay", (1.6, 0.7, 2.6), (0, 1.3, -0.1), M("hay", HAY), root)
    col("Cart", (2.0, 1.6, 3.4), (0, 0.8, 0), root)
    export(root)


def sign_valeria():
    lp.reset()
    root = lp.empty("Sign_Valeria")
    wood = M("wood", WOOD)
    for x in (-0.7, 0.7):
        ubox("Post", (0.12, 2.0, 0.12), (x, 1.0, 0), wood, root)
    ubox("Board", (1.8, 0.6, 0.08), (0, 1.6, 0.05), M("sign_yellow", "#C9A24A"), root)
    ubox("Deco_Letters", (1.4, 0.18, 0.02), (0, 1.6, 0.1), M("wood_dark", WOOD_DARK), root, bevel=0)
    col("Sign", (1.6, 2.0, 0.2), (0, 1.0, 0), root)
    export(root)


def build_all():
    windmill()
    silo()
    watchtower()
    well()
    hay_bale()
    haystack()
    fence_rural()
    trough()
    hay_cart()
    sign_valeria()
    lp.reset()


# kit2: neue Bauten aus tools/blender/kit2/<familie>.py ersetzen gleichnamige Funktionen (ohne Familien: unverändert)
import kit2.overrides  # noqa: E402
importlib.reload(kit2.overrides)
kit2.overrides.apply(globals())
build_all()
