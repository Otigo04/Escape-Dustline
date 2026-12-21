"""Kleinkram für Tungelheim Suburbs: Autos und Wracks, Zäune, Hecken, Bäume, Straßenmöbel, Spielplatz, Gartenkram, Tiere.
Je Teil eine FBX nach Assets/_Project/Art/Models/Suburbs/<Name>.fbx, Namen und Maße wie in SuburbsKit.cs.
In Blender: exec(open(pfad).read()). Hilfsfunktionen und Konventionen aus make_suburbs_kit.py (Unity-Koordinaten).
Besondere Namen: COL_* (Kollision), Anim_Cloth* (Wäsche, bewegt sich), Wing_* (Krähenflügel), Light (Lichtpunkt),
Crown* (Baumkronen, der Wald am Rand nimmt sie).
"""
import importlib
import math
import os
import sys

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
_cands = [_here, os.path.join(os.environ.get("DUSTLINE_ROOT") or "", "tools", "blender"),
          os.path.expanduser("~/Desktop/Escape_Dustline/tools/blender")]
_dir = next(p for p in _cands if p and os.path.isfile(os.path.join(p, "make_suburbs_kit.py")))
if _dir not in sys.path:
    sys.path.insert(0, _dir)
import make_suburbs_kit as kit
importlib.reload(kit)
from make_suburbs_kit import U, ubox, col, M, export, lp, fp

# KIT_EXPORT=False in den Exec-Globals (oder Umgebung DUSTLINE_KIT_EXPORT=0): alles bauen, aber keine FBX schreiben
KIT_EXPORT = bool(globals().get("KIT_EXPORT", os.environ.get("DUSTLINE_KIT_EXPORT", "1") != "0"))
if not KIT_EXPORT:
    def export(root):
        print("export off:", root.name)

GLASS = "#2E3A44"


def wheel(root, x, z, r=0.33):
    fp.cyl("Wheel", r, 0.24, U(x, r, z), M("tire", "#2B2D31"), verts=10, rot=(0, 90, 0), parent=root)


def car(name, w, d, h, paint, wreck=False):
    lp.reset()
    root = lp.empty(name)
    body = M(("rust_" if wreck else "paint_") + name, paint)
    base = 0.28 if wreck else 0.38
    ubox("Body", (w, 0.75, d), (0, base + 0.375, 0), body, root, bevel=0.08)
    cabin_h = h - base - 0.75
    cabin_d = d * (0.75 if name.endswith("Van") else 0.52)
    cabin_z = 0.0 if name.endswith("Van") else -d * 0.08
    ubox("Cabin", (w * 0.9, cabin_h, cabin_d), (0, base + 0.75 + cabin_h / 2, cabin_z), body, root, bevel=0.08)
    if not wreck:
        ubox("Deco_Glass", (w * 0.92, cabin_h * 0.6, cabin_d * 0.9), (0, base + 0.75 + cabin_h * 0.5, cabin_z), M("Glass_dark", GLASS), root, bevel=0.02)
        for x in (-w * 0.32, w * 0.32):
            ubox("Deco_Light", (0.3, 0.15, 0.05), (x, base + 0.55, d / 2 + 0.01), M("Glow_head", "#F1E6C4"), root, bevel=0)
            ubox("Deco_Light", (0.3, 0.15, 0.05), (x, base + 0.55, -d / 2 - 0.01), M("Glow_tail", "#C8463C"), root, bevel=0)
        for x in (-w / 2, w / 2):
            for z in (-d * 0.32, d * 0.32):
                wheel(root, x, z)
    else:
        # ausgebrannt: dunkle Fensterlöcher, ein Rad fehlt, Rußflecken
        ubox("Deco_Holes", (w * 0.92, cabin_h * 0.55, cabin_d * 0.92), (0, base + 0.75 + cabin_h * 0.5, cabin_z), M("soot", "#1E1C1B"), root, bevel=0.02)
        for x, z in ((-w / 2, -d * 0.32), (w / 2, d * 0.32), (-w / 2, d * 0.32)):
            wheel(root, x, z, 0.3)
        ubox("Deco_Soot", (w * 0.7, 0.04, d * 0.5), (0, base + 0.76, d * 0.2), M("soot", "#1E1C1B"), root, bevel=0)
    col("Car", (w, h, d), (0, h / 2, 0), root)
    export(root)


def fence_wood():
    lp.reset()
    root = lp.empty("Fence_Wood")
    wood = M("fence_wood", "#9A7650")
    for x in (-0.95, 0.95):
        ubox("Post", (0.12, 1.05, 0.12), (x, 0.52, 0), wood, root)
    for y in (0.35, 0.8):
        ubox("Rail", (2.0, 0.08, 0.05), (0, y, -0.06), wood, root)
    for i in range(7):
        ubox("Picket", (0.12, 0.9, 0.04), (-0.78 + i * 0.26, 0.5, 0.0), wood, root)
    col("Fence", (2.0, 1.0, 0.15), (0, 0.5, 0), root)
    export(root)


def fence_wire():
    lp.reset()
    root = lp.empty("Fence_Wire")
    steel = M("steel", "#8A8F96")
    for x in (-0.97, 0.97):
        fp.cyl("Post", 0.04, 1.25, U(x, 0.62, 0), steel, verts=6, parent=root)
    ubox("Deco_Wire", (1.94, 1.1, 0.02), (0, 0.6, 0), M("wire", "#6E7378"), root, bevel=0)
    ubox("Rail", (2.0, 0.04, 0.04), (0, 1.2, 0), steel, root, bevel=0)
    col("Fence", (2.0, 1.2, 0.1), (0, 0.6, 0), root)
    export(root)


def hedge():
    lp.reset()
    root = lp.empty("Hedge")
    green = M("hedge", "#4C6E34")
    ubox("Hedge", (2.0, 1.15, 0.8), (0, 0.6, 0), green, root, bevel=0.12)
    ubox("Deco_HedgeTop", (1.6, 0.2, 0.6), (0.1, 1.2, 0.05), M("hedge_l", "#5D7F3C"), root, bevel=0.08)
    col("Hedge", (2.0, 1.2, 0.8), (0, 0.6, 0), root)
    export(root)


def tree_leaf():
    lp.reset()
    root = lp.empty("Tree_Leaf")
    fp.cyl("Trunk", 0.2, 2.6, U(0, 1.3, 0), M("bark", "#5E4430"), verts=7, r2=0.14, parent=root)
    crown = M("leaf", "#5A7A34")
    crown_l = M("leaf_l", "#6E8E3C")
    fp.sphere("Crown", 1.6, U(0, 3.6, 0), crown, segs=7, scale=(1.0, 1.0, 0.85), parent=root)
    fp.sphere("Crown", 1.1, U(0.8, 4.4, 0.4), crown_l, segs=6, parent=root)
    fp.sphere("Crown", 1.0, U(-0.7, 4.2, -0.5), crown, segs=6, parent=root)
    col("Trunk", (0.5, 2.6, 0.5), (0, 1.3, 0), root)
    export(root)


def tree_pine():
    lp.reset()
    root = lp.empty("Tree_Pine")
    fp.cyl("Trunk", 0.18, 1.6, U(0, 0.8, 0), M("bark", "#5E4430"), verts=6, parent=root)
    needles = M("pine", "#3E5B3A")
    for i, (r, h, y) in enumerate(((1.3, 2.4, 2.2), (1.0, 2.1, 3.6), (0.65, 1.8, 4.9))):
        fp.cyl("Crown", r, h, U(0, y, 0), needles, verts=7, r2=0.0, parent=root)
    col("Trunk", (0.45, 2.0, 0.45), (0, 1.0, 0), root)
    export(root)


def bush():
    lp.reset()
    root = lp.empty("Bush")
    fp.sphere("Bush", 0.7, U(0, 0.45, 0), M("bush", "#4F7A30"), segs=7, scale=(1, 1, 0.7), parent=root)
    fp.sphere("Bush", 0.45, U(0.4, 0.55, 0.2), M("bush_l", "#6B9038"), segs=6, parent=root)
    export(root)


def lamp():
    lp.reset()
    root = lp.empty("Lamp")
    dark = M("iron", "#3A3A3C")
    fp.cyl("Pole", 0.08, 4.0, U(0, 2.0, 0), dark, verts=8, parent=root)
    ubox("Arm", (0.08, 0.08, 0.9), (0, 3.95, 0.4), dark, root, bevel=0)
    ubox("Deco_LampHead", (0.35, 0.2, 0.5), (0, 3.85, 0.8), dark, root)
    ubox("Deco_LampGlow", (0.28, 0.04, 0.42), (0, 3.74, 0.8), M("Glow_lamp", "#FFE3A6"), root, bevel=0)
    lp.empty("Light", U(0, 3.6, 0.8), parent=root)
    col("Pole", (0.25, 4.0, 0.25), (0, 2.0, 0), root)
    export(root)


def mailbox():
    lp.reset()
    root = lp.empty("Mailbox")
    ubox("Post", (0.1, 1.0, 0.1), (0, 0.5, 0), M("wood", "#8A6440"), root)
    ubox("Box", (0.35, 0.3, 0.45), (0, 1.1, 0), M("mail_yellow", "#D2A93B"), root, bevel=0.04)
    export(root)


def trash_bin():
    lp.reset()
    root = lp.empty("TrashBin")
    fp.cyl("Bin", 0.32, 1.0, U(0, 0.5, 0), M("bin", "#3E5C48"), verts=10, r2=0.28, parent=root)
    fp.cyl("Lid", 0.34, 0.08, U(0, 1.04, 0), M("bin_d", "#2E4636"), verts=10, parent=root)
    col("Bin", (0.65, 1.1, 0.65), (0, 0.55, 0), root)
    export(root)


def bench():
    lp.reset()
    root = lp.empty("Bench")
    wood, iron = M("wood", "#8A6440"), M("iron", "#3A3A3C")
    ubox("Seat", (1.8, 0.07, 0.45), (0, 0.45, 0.05), wood, root)
    ubox("Back", (1.8, 0.4, 0.06), (0, 0.75, -0.2), wood, root)
    for x in (-0.75, 0.75):
        ubox("Leg", (0.07, 0.45, 0.45), (x, 0.22, 0.05), iron, root, bevel=0)
    col("Bench", (1.8, 0.9, 0.6), (0, 0.45, 0), root)
    export(root)


def swing():
    lp.reset()
    root = lp.empty("Swing")
    steel = M("play_red", "#B04A3A")
    for x in (-1.45, 1.45):
        for z in (-0.8, 0.8):
            ubox("Leg", (0.1, 2.5, 0.1), (x, 1.2, z * 0.55), steel, root, rot_y=0)
    ubox("Bar", (3.0, 0.1, 0.1), (0, 2.4, 0), steel, root)
    for x in (-0.7, 0.7):
        for s in (-0.22, 0.22):
            ubox("Chain", (0.02, 1.8, 0.02), (x + s, 1.5, 0), M("steel", "#8A8F96"), root, bevel=0)
        ubox("Seat", (0.5, 0.05, 0.25), (x, 0.6, 0), M("play_blue", "#3F6A93"), root)
    for x in (-1.45, 1.45):
        col("Leg", (0.2, 2.5, 1.0), (x, 1.25, 0), root)
    export(root)


def slide():
    lp.reset()
    root = lp.empty("Slide")
    ubox("Tower", (1.0, 1.6, 1.0), (0, 0.8, -1.2), M("play_blue", "#3F6A93"), root)
    ubox("Ladder", (0.6, 1.6, 0.1), (0, 0.8, -1.75), M("steel", "#8A8F96"), root)
    fp.box("Chute", (0.7, 2.6, 0.08), U(0, 1.0, 0.5), M("play_yellow", "#D9B23A"), bevel=0.02, rot=(-36, 0, 0), parent=root)
    col("Slide", (1.0, 2.0, 3.5), (0, 1.0, 0), root)
    export(root)


def clothesline():
    lp.reset()
    root = lp.empty("Clothesline")
    wood = M("wood", "#8A6440")
    for x in (-1.9, 1.9):
        ubox("Post", (0.08, 1.9, 0.08), (x, 0.95, 0), wood, root)
    ubox("Line", (3.8, 0.02, 0.02), (0, 1.8, 0), M("rope", "#D8D2C0"), root, bevel=0)
    for i, (x, hex_value) in enumerate(((-1.3, "#C9C3B4"), (-0.5, "#7C93A8"), (0.3, "#B0584A"), (1.1, "#D8C774"))):
        ubox(f"Anim_Cloth{i}", (0.6, 0.7, 0.02), (x, 1.43, 0), M(f"cloth{i}", hex_value), root, bevel=0)
    export(root)


def gnome():
    lp.reset()
    root = lp.empty("Gnome")
    fp.cyl("Body", 0.12, 0.25, U(0, 0.13, 0), M("gnome_blue", "#3F6A93"), verts=8, r2=0.09, parent=root)
    fp.sphere("Head", 0.08, U(0, 0.31, 0), M("skin", "#E0B08E"), segs=8, parent=root)
    fp.cyl("Hat", 0.09, 0.2, U(0, 0.46, 0), M("gnome_red", "#B23C32"), verts=8, r2=0.0, parent=root)
    export(root)


def bicycle():
    lp.reset()
    root = lp.empty("Bicycle")
    frame = M("bike", "#5D7F8F")
    for x in (-0.55, 0.55):
        lp.torus("Wheel", 0.32, 0.03, U(x, 0.34, 0), M("tire", "#2B2D31"), rot=(90, 0, 0), major_seg=12, minor_seg=4, parent=root)
    ubox("Frame", (1.0, 0.05, 0.05), (0, 0.6, 0), frame, root, bevel=0)
    fp.box("Frame", (0.05, 0.05, 0.55), U(-0.15, 0.5, 0), frame, bevel=0, rot=(0, 25, 0), parent=root)
    ubox("Saddle", (0.25, 0.06, 0.1), (-0.2, 0.85, 0), M("iron", "#3A3A3C"), root)
    ubox("Handlebar", (0.06, 0.05, 0.5), (0.45, 0.9, 0), M("iron", "#3A3A3C"), root, bevel=0)
    export(root)


def veg_bed():
    lp.reset()
    root = lp.empty("VegBed")
    wood = M("wood", "#8A6440")
    ubox("Frame", (2.0, 0.28, 1.2), (0, 0.14, 0), wood, root)
    ubox("Soil", (1.85, 0.05, 1.05), (0, 0.29, 0), M("soil", "#4A3A2A"), root, bevel=0)
    green = M("plant", "#5E8A36")
    for i in range(6):
        x, z = -0.65 + (i % 3) * 0.65, -0.25 + (i // 3) * 0.5
        fp.sphere("Plant", 0.16, U(x, 0.4, z), green, segs=6, parent=root)
    export(root)


def roadblock():
    lp.reset()
    root = lp.empty("Roadblock")
    concrete = M("concrete", "#9C978C")
    ubox("Base", (3.0, 0.4, 0.8), (0, 0.2, 0), concrete, root)
    ubox("Wall", (3.0, 0.7, 0.35), (0, 0.75, 0), concrete, root)
    for i in range(5):
        ubox("Deco_Stripe", (0.3, 0.5, 0.37), (-1.2 + i * 0.6, 0.8, 0), M("stripe_red", "#B2473C"), root, bevel=0)
    col("Block", (3.0, 1.1, 0.8), (0, 0.55, 0), root)
    export(root)


def fire_barrel():
    lp.reset()
    root = lp.empty("FireBarrel")
    fp.cyl("Barrel", 0.32, 0.9, U(0, 0.45, 0), M("rust", "#7A4A32"), verts=10, parent=root)
    fp.cyl("Deco_Embers", 0.28, 0.05, U(0, 0.88, 0), M("Glow_fire", "#FF8A3A"), verts=10, parent=root)
    lp.empty("Light", U(0, 1.2, 0), parent=root)
    col("Barrel", (0.7, 1.0, 0.7), (0, 0.5, 0), root)
    export(root)


def shed():
    lp.reset()
    root = lp.empty("Shed")
    wood = M("shed_wood", "#7E6448")
    ubox("Walls", (3.0, 2.0, 2.5), (0, 1.0, 0), wood, root)
    ubox("Deco_Door", (0.9, 1.7, 0.05), (0.6, 0.85, 1.26), M("wood_dark", "#4A3424"), root)
    fp.wedge("Deco_Roof", (2.5 + 0.4, 3.0 + 0.4, 0.6), U(0, 2.0, 0), M("shed_roof", "#55504A"), rot=(0, 0, 90), parent=root)
    col("Shed", (3.0, 2.4, 2.5), (0, 1.2, 0), root)
    export(root)


def fountain():
    lp.reset()
    root = lp.empty("Fountain")
    stone = M("stone_l", "#B8B0A0")
    fp.cyl("Basin", 1.5, 0.6, U(0, 0.3, 0), stone, verts=8, parent=root)
    fp.cyl("Deco_Water", 1.35, 0.05, U(0, 0.58, 0), M("water", "#4F7F8C"), verts=8, parent=root)
    fp.cyl("Column", 0.2, 1.2, U(0, 1.1, 0), stone, verts=8, parent=root)
    fp.cyl("Bowl", 0.55, 0.2, U(0, 1.65, 0), stone, verts=8, r2=0.35, parent=root)
    col("Fountain", (3.0, 1.6, 3.0), (0, 0.8, 0), root)
    export(root)


# ----- Tiere (keine Kollision, SuburbsLife bewegt sie) -----

def cat():
    lp.reset()
    root = lp.empty("Cat")
    fur = M("cat_fur", "#6E655A")
    fp.sphere("Body", 0.14, U(0, 0.2, 0), fur, segs=8, scale=(0.9, 2.0, 0.9), parent=root)
    fp.sphere("Head", 0.1, U(0, 0.3, 0.28), fur, segs=8, parent=root)
    for x in (-0.05, 0.05):
        fp.cyl("Ear", 0.035, 0.07, U(x, 0.41, 0.28), fur, verts=4, r2=0.0, parent=root)
    fp.box("Tail", (0.03, 0.3, 0.03), U(0, 0.32, -0.36), fur, bevel=0, rot=(-35, 0, 0), parent=root)
    for x in (-0.07, 0.07):
        for z in (-0.15, 0.15):
            ubox("Leg", (0.04, 0.14, 0.04), (x, 0.07, z), fur, root, bevel=0)
    export(root)


def dog():
    lp.reset()
    root = lp.empty("Dog")
    fur = M("dog_fur", "#8A6A48")
    ubox("Body", (0.32, 0.3, 0.7), (0, 0.5, 0), fur, root, bevel=0.08)
    ubox("Head", (0.24, 0.24, 0.28), (0, 0.72, 0.42), fur, root, bevel=0.06)
    ubox("Snout", (0.14, 0.1, 0.14), (0, 0.66, 0.6), M("dog_d", "#4A3A2A"), root, bevel=0.03)
    for x in (-0.09, 0.09):
        ubox("Ear", (0.06, 0.12, 0.04), (x, 0.86, 0.36), M("dog_d", "#4A3A2A"), root, bevel=0.01)
        for z in (-0.25, 0.25):
            ubox("Leg", (0.07, 0.36, 0.07), (x * 1.3, 0.18, z), fur, root, bevel=0.01)
    fp.box("Tail", (0.04, 0.04, 0.3), U(0, 0.65, -0.45), fur, bevel=0, rot=(40, 0, 0), parent=root)
    export(root)


def crow():
    lp.reset()
    root = lp.empty("Crow")
    black = M("crow", "#1F2024")
    fp.sphere("Body", 0.09, U(0, 0.14, 0), black, segs=8, scale=(0.9, 1.8, 0.9), parent=root)
    fp.sphere("Head", 0.06, U(0, 0.22, 0.14), black, segs=8, parent=root)
    fp.cyl("Beak", 0.02, 0.07, U(0, 0.21, 0.21), M("beak", "#3A3530"), verts=4, r2=0.0, rot=(90, 0, 0), parent=root)
    for s in (-1, 1):
        wing = lp.empty(f"Wing_{'L' if s < 0 else 'R'}", U(s * 0.06, 0.16, 0), parent=root)
        ubox("WingMesh", (0.22, 0.02, 0.16), (s * 0.11, 0, 0), black, wing, bevel=0)
    fp.box("Tail", (0.08, 0.12, 0.02), U(0, 0.13, -0.18), black, bevel=0, parent=root)
    export(root)


def build_all():
    car("Car_Kombi", 1.8, 4.4, 1.5, "#4E6A80")
    car("Car_Small", 1.7, 3.6, 1.5, "#B8A45A")
    car("Car_Van", 2.0, 5.0, 2.2, "#C9C6BE")
    car("Wreck_Kombi", 1.8, 4.4, 1.2, "#7A4A32", wreck=True)
    car("Wreck_Van", 2.0, 5.0, 2.0, "#6A5040", wreck=True)
    fence_wood()
    fence_wire()
    hedge()
    tree_leaf()
    tree_pine()
    bush()
    lamp()
    mailbox()
    trash_bin()
    bench()
    swing()
    slide()
    clothesline()
    gnome()
    bicycle()
    veg_bed()
    roadblock()
    fire_barrel()
    shed()
    fountain()
    cat()
    dog()
    crow()
    lp.reset()


# kit2: neue Bauten aus tools/blender/kit2/<familie>.py ersetzen gleichnamige Funktionen (ohne Familien: unverändert)
import kit2.overrides  # noqa: E402
importlib.reload(kit2.overrides)
kit2.overrides.apply(globals())
build_all()
