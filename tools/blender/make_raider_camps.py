"""Raider camps and the gear of the raiders' specialists (Raid/Camps, Enemies/Raiders). Headless:

    blender -b --factory-startup --python tools/blender/make_raider_camps.py -- [--only a,b] [--no-export] [--sheet dir] [--camps kits.json dir]

Default: FBX export to Art/Models/Camps. Conventions as in make_industrial_gear.py (accessories: "Attach" = where the bone
sits) and kit2/life.py (pieces: Unity axes, origin = middle of the footprint, COL_* boxes for the builder).
--sheet renders the gear on the character, --camps renders whole camps from the kit data (CampKits, dumped as json).
"""
import json
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, HERE)
import lp  # noqa: E402
import make_industrial_gear as gear  # noqa: E402
from kit2 import contract, life  # noqa: E402
from kit2.bev import U, box, cyl, prism, seg  # noqa: E402
from kit2.life import m, col, glow, side_dark, top_light  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Camps")


def red():
    return life.mat("camp_red", "#B23A2C")


def bone():
    return life.mat("camp_bone", "#D8CDB4")


def yellow():
    return life.mat("camp_yel", "#C99A2E")


# ---------------------------------------------------------------- pieces of a camp

def _skull(parent, at, k):
    """The raiders' sign: a flat skull of a few boxes, front to +z."""
    x, y, z = at
    b, d = bone(), m("soot")
    box("Skull", (0.34 * k, 0.26 * k, 0.03), (x, y, z), b, parent, 0.015)
    box("Jaw", (0.2 * k, 0.12 * k, 0.03), (x, y - 0.18 * k, z), b, parent, 0.008)
    for s in (-1, 1):
        box("Eye", (0.09 * k, 0.09 * k, 0.034), (x + s * 0.08 * k, y - 0.01 * k, z), d, parent, 0, rot=(0, 0, 45))
    box("Teeth", (0.02 * k, 0.09 * k, 0.034), (x, y - 0.19 * k, z), d, parent, 0)


def Camp_Watchpost():
    """Lookout of poles and pallets: platform at 2.3 m, ladder, sandbags, lamp, tarp roof."""
    r = lp.empty("Camp_Watchpost")
    wd, wl = [m("wood"), m("woodd")], [m("woodl"), m("woodm")]
    for x in (-0.85, 0.85):
        for z in (-0.85, 0.85):
            seg("Leg", (x * 1.12, 0, z * 1.12), (x, 2.3, z), 0.14, 0.14, wd[0], r, 0.02)
            seg("Post", (x, 2.3, z), (x, 4.0 if z < 0 else 3.7, z), 0.09, 0.09, wd[1], r)
    for s in (-1, 1):
        seg("Brace", (s * 0.95, 0.35, -0.9), (s * 0.88, 2.1, 0.86), 0.07, 0.05, wd[1], r)
        seg("Brace", (-0.92, 0.4 if s > 0 else 2.0, s * 0.93), (0.92, 2.0 if s > 0 else 0.4, s * 0.93), 0.07, 0.05, wd[1], r)
    for i in range(7):
        box("Plank", (0.27, 0.07, 2.0), (-0.87 + i * 0.29, 2.33, 0), wl[i % 2], r, 0.01, rot_y=(i % 3 - 1) * 0.8)
    for y in (2.62, 2.92):
        box("Rail", (1.95, 0.2, 0.05), (0, y, 0.93), wl[0], r, 0.01, rot=(0, 0, 1.5 if y > 2.8 else -1))
    for s in (-1, 1):
        box("Sheet", (0.04, 0.62, 1.5), (s * 0.94, 2.72, 0.05), m("rust" if s > 0 else "metal"), r, 0)
        for k in range(4):
            box("Rib", (0.06, 0.62, 0.05), (s * 0.95, 2.72, -0.5 + k * 0.36), m("rust_d" if s > 0 else "metal_d"), r, 0)
    _skull(r, (0.0, 2.8, 0.97), 1.15)
    for i in range(4):
        prism("Bag", [(-0.12, 0), (0.12, 0), (0.15, 0.09), (0.1, 0.18), (-0.1, 0.18), (-0.15, 0.09)], 0.2, (-0.62 + i * 0.41, 3.02, 0.86),
              m(("sand", "sand2", "sand3")[i % 3]), r, rot_y=(i % 2) * 6 - 3)
    seg("Roof", (0, 4.05, -1.05), (0, 3.68, 1.12), 2.2, 0.04, m("tarp"), r)
    seg("RoofPatch", (-0.5, 4.05, -0.7), (-0.5, 3.86, 0.4), 0.6, 0.045, m("tarp_l"), r)
    for s in (-1, 1):
        seg("Rail", (s * 0.24, 0, -1.45), (s * 0.24, 2.5, -0.98), 0.06, 0.06, wd[1], r)
    for i in range(7):
        t = (i + 0.7) / 7.6
        box("Rung", (0.5, 0.05, 0.05), (0, 2.5 * t, -1.45 + 0.47 * t), wl[1], r, 0)
    cyl("Lamp", 0.13, 0.2, (0.62, 3.42, 1.0), m("iron"), r, 7, 0.09, rot=(110, 0, 0))
    cyl("Lens", 0.1, 0.03, (0.62, 3.39, 1.11), glow("camp_lamp", "#FFD98A"), r, 7, rot=(110, 0, 0))
    col("Post", (2.1, 3.0, 2.1), (0, 1.5, 0), r)
    return r


def Camp_Spikes():
    """Barricade: a beam with sharpened stakes, wire and a car tire."""
    r = lp.empty("Camp_Spikes")
    wd = [m("wood"), m("woodl")]
    seg("Beam", (-1.15, 0.5, 0), (1.15, 0.54, 0), 0.16, 0.16, m("woodd"), r, 0.02)
    for s in (-1, 1):
        seg("Foot", (s * 0.95, 0, -0.32), (s * 0.9, 0.62, 0.05), 0.1, 0.1, m("woodd"), r)
        seg("Foot", (s * 0.95, 0, 0.32), (s * 0.9, 0.62, -0.05), 0.1, 0.1, m("woodd"), r)
    # crossed: every other one points back
    for i in range(7):
        x, f = -0.96 + i * 0.32, 1 if i % 2 == 0 else -1
        y1 = 0.98 + (i * 37 % 5) * 0.03
        seg("Stake", (x, 0.02, -0.42 * f), (x, y1, 0.36 * f), 0.09, 0.09, wd[0], r)
        cyl("Tip", 0.058, 0.26, (x, y1 + 0.09, 0.43 * f), wd[1], r, 5, 0.0, rot=(39 * f, 0, 0))
    for i in range(5):
        seg("Wire", (-1.0 + i * 0.42, 0.66 + (i % 2) * 0.12, 0.1), (-0.58 + i * 0.42, 0.66 + ((i + 1) % 2) * 0.12, 0.1), 0.014, 0.014, m("steel"), r)
        box("Barb", (0.07, 0.014, 0.014), (-0.8 + i * 0.42, 0.72, 0.1), m("steel"), r, 0, rot=(0, 0, 45))
    gear.ring("Tire", 0.25, 0.085, (0.8, 0.27, 0.5), m("tire"), r, 'z', 9, 5)
    box("Rag", (0.24, 0.3, 0.02), (-0.5, 0.42, 0.13), red(), r, 0, rot=(6, 0, 5))
    col("Spikes", (2.3, 1.0, 0.5), (0, 0.5, 0), r)
    return r


def Camp_Table():
    """The chief's table: a door on trestles, map, lamp, bottle, ammo, a stool."""
    r = lp.empty("Camp_Table")
    for s in (-1, 1):
        seg("Leg", (s * 0.62, 0, -0.28), (s * 0.58, 0.74, 0.12), 0.07, 0.07, m("woodd"), r)
        seg("Leg", (s * 0.62, 0, 0.28), (s * 0.58, 0.74, -0.12), 0.07, 0.07, m("woodd"), r)
    box("Top", (1.7, 0.07, 0.8), (0, 0.78, 0), [m("teal"), m("steel_d")], r, 0.012, tone=side_dark)
    box("Map", (0.78, 0.012, 0.54), (-0.2, 0.822, 0.02), m("paper"), r, 0, rot_y=-7)
    for p, q in (((-0.48, 0.12), (-0.2, -0.08)), ((-0.2, -0.08), (0.06, 0.14))):
        seg("Route", (p[0], 0.832, p[1]), (q[0], 0.832, q[1]), 0.03, 0.008, red(), r)
    box("Knife", (0.03, 0.2, 0.05), (0.06, 0.93, 0.14), m("steel"), r, 0, rot=(8, 0, 6))
    box("Handle", (0.045, 0.1, 0.06), (0.05, 1.06, 0.15), m("bark"), r, 0, rot=(8, 0, 6))
    cyl("LampFoot", 0.09, 0.05, (0.62, 0.84, -0.2), m("iron"), r, 7)
    cyl("LampGlass", 0.07, 0.17, (0.62, 0.95, -0.2), glow("camp_lamp", "#FFD98A"), r, 7, 0.05)
    cyl("LampCap", 0.08, 0.05, (0.62, 1.06, -0.2), m("iron"), r, 7, 0.03)
    box("Ammo", (0.3, 0.17, 0.18), (0.5, 0.905, 0.18), [m("olive"), m("olive_d")], r, 0.01, rot_y=14, tone=side_dark)
    cyl("Bottle", 0.045, 0.2, (-0.7, 0.92, -0.22), m("fgreen"), r, 6)
    cyl("Neck", 0.02, 0.1, (-0.7, 1.06, -0.22), m("fgreen"), r, 6)
    cyl("Stool", 0.2, 0.42, (-0.25, 0.21, 0.72), [m("bark"), m("woodl")], r, 7, bevel=0.015, tone=top_light)
    col("Table", (1.7, 0.9, 0.8), (0, 0.45, 0), r)
    return r


def Camp_Banner():
    """The raiders' flag on a crooked mast."""
    r = lp.empty("Camp_Banner")
    seg("Mast", (0, 0, 0), (0.08, 3.6, 0), 0.1, 0.1, m("woodd"), r, 0.015)
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        cyl("Stone", 0.15, 0.18, (math.cos(a) * 0.2, 0.08, math.sin(a) * 0.2), m("conc_d" if i % 2 else "conc"), r, 5, 0.1, rot=(0, i * 40, 0))
    seg("Yard", (-0.05, 3.32, 0.02), (1.25, 3.28, 0.02), 0.06, 0.06, m("wood"), r)
    prism("Flag", [(-0.012, 0), (0.012, 0), (0.05, -0.75), (0.02, -1.5), (-0.005, -1.5), (0.026, -0.75)], 0.56, (0.62, 3.26, 0.02), red(), r)
    for i in range(4):
        prism("Tatter", [(-0.01, 0), (0.014, 0), (0.0, -0.3 - (i * 13 % 7) * 0.03)], 0.12, (0.2 + i * 0.28, 1.78, 0.03), red(), r)
    _skull(r, (0.62, 2.62, 0.075), 1.5)
    col("Mast", (0.4, 2.0, 0.4), (0, 1.0, 0), r)
    return r


def Camp_Siren():
    """The alarm: two horns on a post, switch box, cable. The game puts a red lamp on top (CampAlarm)."""
    r = lp.empty("Camp_Siren")
    box("Foot", (0.55, 0.1, 0.55), (0, 0.05, 0), m("conc"), r, 0.02)
    seg("Post", (0, 0.05, 0), (0, 2.25, 0), 0.12, 0.12, m("metal"), r, 0.015)
    box("Case", (0.42, 0.52, 0.22), (0, 1.15, 0.14), yellow(), r, 0.02)
    box("Door", (0.32, 0.42, 0.03), (0, 1.15, 0.25), m("steel_d"), r, 0.008)
    box("Handle", (0.05, 0.16, 0.06), (0.1, 1.15, 0.28), red(), r, 0.008)
    gear.pipe("Cable", [(0.0, 1.41, 0.12), (0.12, 1.55, 0.12), (0.08, 1.8, 0.08), (0.0, 2.05, 0.06)], 0.018, m("tire"), r, 5)
    cyl("Motor", 0.17, 0.26, (0, 2.32, 0), m("iron"), r, 9, bevel=0.02)
    for s in (-1, 1):
        cyl("Horn", 0.09, 0.42, (s * 0.3, 2.34, 0), yellow(), r, 9, 0.21, rot=(0, 0, -90 * s))
        cyl("Bell", 0.175, 0.02, (s * 0.505, 2.34, 0), m("soot"), r, 9, rot=(0, 0, 90))
    col("Siren", (0.5, 2.4, 0.5), (0, 1.2, 0), r)
    return r


def Jaw_Trap():
    """Open jaw trap, 0.75 m across."""
    r = lp.empty("Jaw_Trap")
    st, d = m("steel"), m("steel_d")
    cyl("Plate", 0.15, 0.04, (0, 0.05, 0), m("rust"), r, 8, 0.12)
    box("Spring", (0.86, 0.035, 0.08), (0, 0.03, 0), d, r, 0)
    for s in (-1, 1):
        gear.pipe("Jaw", [(math.cos(a) * 0.32, 0.06, s * math.sin(a) * 0.32) for a in (math.pi * k / 7 for k in range(8))], 0.022, d, r, 5)
        for k in range(1, 7):
            a = math.pi * k / 7
            cyl("Tooth", 0.024, 0.13, (math.cos(a) * 0.31, 0.13, s * math.sin(a) * 0.31), st, r, 4, 0.0, rot=(-s * 12, 0, 0))
    for i in range(4):
        gear.ring("Link", 0.035, 0.01, (0.46 + i * 0.055, 0.03, 0.02 * (i % 2)), st, r, 'y' if i % 2 else 'x', 6, 3)
    return r


# ---------------------------------------------------------------- pieces of a fortress (Raid/Forts)

def Fort_Wall():
    """Palisade, 2.4 m wide: sharpened logs, two beams, a patch of sheet metal, props behind. Front (+z) looks outwards."""
    r = lp.empty("Fort_Wall")
    wood = [m("wood"), m("woodd"), m("woodl"), m("bark")]
    for i in range(9):
        x = -1.06 + i * 0.265
        h = 2.05 + (i * 53 % 7) * 0.055
        lean = (i * 31 % 5 - 2) * 0.8
        cyl("Log", 0.135, h, (x, h / 2, 0), wood[(i * 5) % 4], r, 7, rot=(0, i * 23, lean), tone=None)
        cyl("Tip", 0.135, 0.3, (x - math.sin(math.radians(lean)) * h / 2, h + 0.14, 0), m("woodl"), r, 7, 0.0, rot=(0, i * 23, lean))
    for y, a in ((0.62, 0.8), (1.62, -1.2)):
        box("Beam", (2.38, 0.14, 0.09), (0, y, 0.17), m("woodd"), r, 0.015, rot=(0, 0, a))
        box("Beam", (2.38, 0.14, 0.09), (0, y + 0.05, -0.17), m("wood"), r, 0.015, rot=(0, 0, -a))
        for x in (-0.9, 0.0, 0.9):
            cyl("Bolt", 0.035, 0.03, (x, y + x * math.sin(math.radians(a)), 0.225), m("steel"), r, 6, rot=(90, 0, 0))
    box("Sheet", (0.86, 0.98, 0.03), (0.52, 1.12, 0.235), m("rust"), r, 0, rot=(0, 0, -4))
    for k in range(5):
        box("Rib", (0.045, 0.98, 0.03), (0.52 - 0.34 + k * 0.17, 1.12, 0.255), m("rust_d"), r, 0, rot=(0, 0, -4))
    for s in (-1, 1):
        seg("Prop", (s * 0.8, 0.02, -0.26), (s * 0.8, 1.6, -0.14), 0.1, 0.08, m("woodd"), r)
    for i in range(6):
        seg("Wire", (-1.15 + i * 0.4, 2.02 + (i % 2) * 0.13, 0.15), (-0.75 + i * 0.4, 2.02 + ((i + 1) % 2) * 0.13, 0.15), 0.014, 0.014, m("steel"), r)
    col("Wall", (2.4, 2.2, 0.5), (0, 1.1, 0), r)
    return r


def Fort_WallScrap():
    """The same width out of what lay around: car doors, sheets, a road sign, tires at the foot."""
    r = lp.empty("Fort_WallScrap")
    for x in (-1.1, 0.02, 1.1):
        seg("Post", (x, 0, -0.08), (x + 0.03, 2.25, -0.08), 0.14, 0.14, m("woodd"), r, 0.015)
    box("Rail", (2.36, 0.12, 0.08), (0, 1.98, -0.02), m("wood"), r, 0.012, rot=(0, 0, 1))
    box("Rail", (2.36, 0.12, 0.08), (0, 0.5, -0.02), m("wood"), r, 0.012, rot=(0, 0, -1))
    box("SheetA", (1.2, 1.55, 0.035), (-0.56, 1.22, 0.06), [m("metal"), m("metal_d")], r, 0, rot=(0, 0, 2.5), tone=side_dark)
    for k in range(7):
        box("Rib", (0.05, 1.55, 0.03), (-0.56 - 0.5 + k * 0.167, 1.22 + (k - 3) * 0.007, 0.082), m("metal_d"), r, 0, rot=(0, 0, 2.5))
    # a car door
    box("Door", (1.02, 0.72, 0.09), (0.6, 0.98, 0.1), [m("teal"), m("steel_d")], r, 0.03, rot=(0, 0, -5), tone=side_dark)
    for a, b in (((0.12, 1.38), (0.3, 1.85)), ((0.3, 1.85), (0.88, 1.8)), ((0.88, 1.8), (1.08, 1.3))):
        seg("Frame", (a[0], a[1], 0.1), (b[0], b[1], 0.1), 0.06, 0.06, m("teal"), r)
    box("Handle", (0.17, 0.04, 0.04), (0.95, 1.18, 0.16), m("steel"), r, 0, rot=(0, 0, -5))
    box("Scratch", (0.5, 0.05, 0.02), (0.5, 0.86, 0.15), m("rust"), r, 0, rot=(0, 0, 14))
    cyl("Sign", 0.34, 0.03, (-0.72, 1.5, 0.12), red(), r, 8, rot=(90, 22, 0))
    box("SignBar", (0.44, 0.11, 0.02), (-0.72, 1.5, 0.145), bone(), r, 0, rot=(0, 0, -7))
    for i, x in enumerate((-0.92, -0.38, 0.95)):
        gear.ring("Tire", 0.24, 0.085, (x, 0.27, 0.12), m("tire"), r, 'z', 9, 5)
    for i in range(7):
        x = -1.05 + i * 0.35
        cyl("Spike", 0.045, 0.42, (x, 2.28, -0.02), m("rust_d") if i % 2 else m("steel_d"), r, 5, 0.0, rot=(18, 0, (i * 37 % 5 - 2) * 5))
    col("Wall", (2.4, 2.2, 0.5), (0, 1.1, 0), r)
    return r


def Fort_Gate():
    """Two posts and a beam with the skull: the way in stays open, 2.4 m wide. A lantern and red rags."""
    r = lp.empty("Fort_Gate")
    for s in (-1, 1):
        cyl("Post", 0.17, 3.3, (s * 1.4, 1.65, 0), [m("bark"), m("woodl")], r, 8, 0.14, bevel=0.015, tone=top_light)
        for y in (0.7, 2.2):
            cyl("Band", 0.185, 0.09, (s * 1.4, y, 0), m("iron"), r, 8)
        cyl("Tip", 0.14, 0.3, (s * 1.4, 3.45, 0), m("woodl"), r, 8, 0.0)
        seg("Brace", (s * 1.36, 2.35, 0), (s * 0.85, 2.92, 0), 0.09, 0.09, m("woodd"), r)
        box("Rag", (0.2, 0.62, 0.02), (s * 1.4, 1.62, 0.175), red(), r, 0, rot=(3, 0, s * 4))
        for i in range(3):
            seg("Stake", (s * (1.35 - i * 0.02), 0.05 + i * 0.25, 0.05), (s * 1.5, 0.35 + i * 0.3, 0.44), 0.07, 0.07, m("wood"), r)
    seg("Beam", (-1.72, 3.0, 0), (1.72, 2.94, 0), 0.2, 0.2, m("woodd"), r, 0.02)
    box("Board", (1.25, 0.7, 0.06), (0, 2.98, 0.13), [m("rust"), m("rust_d")], r, 0.01, rot=(0, 0, 2), tone=side_dark)
    _skull(r, (0, 3.03, 0.175), 1.35)
    for s in (-1, 1):
        seg("Bone", (s * 0.2, 2.78, 0.17), (s * 0.52, 3.18, 0.17), 0.05, 0.03, bone(), r)
    seg("Hook", (0.98, 2.95, 0.02), (0.98, 2.62, 0.02), 0.02, 0.02, m("iron"), r)
    cyl("LampCap", 0.1, 0.06, (0.98, 2.6, 0.02), m("iron"), r, 7, 0.04)
    cyl("LampGlass", 0.08, 0.2, (0.98, 2.47, 0.02), glow("camp_lamp", "#FFD98A"), r, 7, 0.07)
    for s in (-1, 1):
        col("Post" + ("L" if s < 0 else "R"), (0.4, 3.2, 0.4), (s * 1.4, 1.6, 0), r)
    return r


def Fort_Sign():
    """Keep out: a skull on two boards."""
    r = lp.empty("Fort_Sign")
    seg("Post", (0, 0, 0), (0.05, 1.75, 0), 0.11, 0.11, m("woodd"), r, 0.012)
    box("Board", (0.96, 0.5, 0.05), (0.03, 1.5, 0.07), [m("woodl"), m("woodd")], r, 0.012, rot=(0, 0, -4), tone=side_dark)
    box("Plank", (0.84, 0.17, 0.05), (0.02, 1.09, 0.07), m("wood"), r, 0.01, rot=(0, 0, 5))
    _skull(r, (0.03, 1.56, 0.105), 1.0)
    for s in (-1, 1):
        seg("Cross", (-0.3 * s, 1.02, 0.105), (0.3 * s, 1.17, 0.105), 0.045, 0.02, red(), r)
    for i in range(5):
        a = i * 1.26
        cyl("Stone", 0.12, 0.14, (math.cos(a) * 0.17, 0.06, math.sin(a) * 0.17), m("conc" if i % 2 else "conc_d"), r, 5, 0.08, rot=(0, i * 50, 0))
    col("Post", (0.3, 1.7, 0.3), (0, 0.85, 0), r)
    return r


def Fort_Dummy():
    """Training dummy: a sack on a post with an old helmet, slashed and shot through."""
    r = lp.empty("Fort_Dummy")
    for s in (0, 90):
        box("Foot", (0.9, 0.09, 0.13), (0, 0.05, 0), m("woodd"), r, 0.012, rot_y=s)
    seg("Post", (0, 0.05, 0), (0, 1.7, 0), 0.11, 0.11, m("wood"), r)
    seg("Arms", (-0.56, 1.3, 0), (0.56, 1.34, 0), 0.08, 0.08, m("wood"), r)
    cyl("Sack", 0.2, 0.72, (0, 1.08, 0), [m("sand2"), m("sand")], r, 8, 0.25, bevel=0.05, tone=top_light)
    cyl("Rope", 0.225, 0.05, (0, 0.88, 0), m("rope"), r, 8)
    cyl("Rope", 0.25, 0.05, (0, 1.25, 0), m("rope"), r, 8)
    cyl("Mark", 0.13, 0.02, (0, 1.1, 0.235), bone(), r, 9, rot=(85, 0, 0))
    cyl("Mark", 0.075, 0.025, (0, 1.1, 0.24), red(), r, 9, rot=(85, 0, 0))
    cyl("Head", 0.14, 0.26, (0, 1.62, 0), m("sand"), r, 8, 0.12, bevel=0.03)
    cyl("Helmet", 0.2, 0.17, (0.01, 1.76, 0), m("olive"), r, 8, 0.11, bevel=0.02, rot=(4, 0, -7))
    for s in (-1, 1):
        box("Eye", (0.06, 0.015, 0.02), (s * 0.055, 1.64, 0.135), m("soot"), r, 0, rot=(0, 0, 40))
        box("Eye", (0.06, 0.015, 0.02), (s * 0.055, 1.64, 0.135), m("soot"), r, 0, rot=(0, 0, -40))
    seg("Straw", (-0.6, 1.3, 0), (-0.78, 1.24, 0.05), 0.09, 0.09, yellow(), r)
    seg("Straw", (0.6, 1.34, 0), (0.78, 1.32, -0.04), 0.09, 0.09, yellow(), r)
    col("Dummy", (0.6, 1.7, 0.5), (0, 0.85, 0), r)
    return r


def Fort_Weights():
    """Bench and barbell from axles and car wheels."""
    r = lp.empty("Fort_Weights")
    box("Bench", (0.42, 0.09, 1.25), (0, 0.48, -0.12), [red(), m("bark")], r, 0.025, tone=side_dark)
    for z in (-0.62, 0.36):
        box("Leg", (0.4, 0.44, 0.08), (0, 0.22, z), m("woodd"), r, 0.012)
    for s in (-1, 1):
        seg("Stand", (s * 0.42, 0, 0.42), (s * 0.4, 1.06, 0.36), 0.08, 0.08, m("steel_d"), r)
        gear.ring("Wheel", 0.27, 0.075, (s * 0.8, 1.1, 0.36), m("tire"), r, 'x', 10, 5)
        cyl("Rim", 0.17, 0.08, (s * 0.8, 1.1, 0.36), m("steel"), r, 9, rot=(0, 0, 90))
    cyl("Bar", 0.028, 1.95, (0, 1.1, 0.36), m("steel"), r, 6, rot=(0, 0, 90))
    for i in range(3):
        cyl("Disc", 0.2 - i * 0.03, 0.06, (0.72, 0.03 + i * 0.06, -0.5), m("iron" if i % 2 == 0 else "steel_d"), r, 9)
    col("Bench", (1.3, 1.2, 1.3), (0, 0.6, 0), r)
    return r


def Fort_Bedroll():
    """A place to sleep: mat, blanket thrown back, rolled jacket. Flat, one walks over it."""
    r = lp.empty("Fort_Bedroll")
    box("Mat", (0.86, 0.06, 1.95), (0, 0.05, 0), [m("olive"), m("olive_d")], r, 0.02, tone=side_dark)
    box("Blanket", (0.92, 0.07, 0.62), (0.02, 0.085, -0.62), red(), r, 0.025, rot_y=3)
    box("Fold", (0.9, 0.1, 0.17), (0.02, 0.1, -0.3), m("beige_d"), r, 0.03, rot_y=3)
    cyl("Pillow", 0.1, 0.56, (0, 0.13, 0.82), m("sand3"), r, 7, bevel=0.02, rot=(0, 0, 90))
    cyl("Can", 0.045, 0.12, (0.6, 0.06, 0.6), m("fgreen"), r, 7)
    cyl("Boot", 0.07, 0.24, (-0.6, 0.12, -0.7), m("bark"), r, 6, 0.06)
    box("Toe", (0.13, 0.09, 0.2), (-0.6, 0.045, -0.62), m("bark"), r, 0.02)
    return r


def Fort_Radio():
    """The music: a boombox on an ammo crate, wired to a car battery."""
    r = lp.empty("Fort_Radio")
    box("Crate", (0.86, 0.5, 0.52), (0, 0.25, 0), [m("olive"), m("olive_d")], r, 0.02, tone=side_dark)
    for x in (-0.3, 0.3):
        box("Band", (0.07, 0.52, 0.54), (x, 0.25, 0), m("olive_d"), r, 0.008)
    box("Case", (0.74, 0.36, 0.2), (0, 0.69, 0), [m("iron"), m("soot")], r, 0.025, tone=side_dark)
    for s in (-1, 1):
        cyl("Speaker", 0.125, 0.03, (s * 0.23, 0.67, 0.105), m("steel"), r, 10, rot=(90, 0, 0))
        cyl("Cone", 0.09, 0.035, (s * 0.23, 0.67, 0.11), m("soot"), r, 10, rot=(90, 0, 0))
    box("Deck", (0.17, 0.11, 0.02), (0, 0.63, 0.105), m("steel_d"), r, 0)
    box("Dial", (0.62, 0.045, 0.02), (0, 0.825, 0.1), glow("camp_lamp", "#FFD98A"), r, 0)
    gear.pipe("Grip", [(-0.27, 0.87, 0), (-0.24, 0.98, 0), (0.24, 0.98, 0), (0.27, 0.87, 0)], 0.02, m("steel"), r, 5)
    seg("Antenna", (0.3, 0.87, -0.05), (0.52, 1.42, -0.08), 0.012, 0.012, m("steel"), r)
    box("Battery", (0.28, 0.2, 0.18), (0.66, 0.1, 0.1), [m("soot"), red()], r, 0.012, tone=top_light)
    gear.pipe("Cable", [(0.66, 0.2, 0.1), (0.6, 0.42, 0.12), (0.4, 0.6, 0.08)], 0.014, red(), r, 4)
    for x, z in ((-0.6, 0.18), (-0.66, -0.05)):
        cyl("Bottle", 0.04, 0.2, (x, 0.1, z), m("fgreen"), r, 6)
        cyl("Neck", 0.018, 0.09, (x, 0.24, z), m("fgreen"), r, 5)
    col("Radio", (0.9, 0.9, 0.55), (0, 0.45, 0), r)
    return r


def Fort_Seat():
    """A log to sit on, 0.45 m high. No box: somebody sits on it."""
    r = lp.empty("Fort_Seat")
    cyl("Log", 0.2, 1.0, (0, 0.24, 0), [m("bark"), m("woodl")], r, 8, bevel=0.015, rot=(0, 0, 90), tone=lambda f: 1 if abs(f.normal.y) > 0.9 else 0)
    for s in (-1, 1):
        cyl("End", 0.165, 0.02, (s * 0.505, 0.24, 0), m("woodl"), r, 8, rot=(0, 0, 90))
        box("Wedge", (0.12, 0.12, 0.5), (s * 0.3, 0.05, 0), m("woodd"), r, 0.01)
    box("Cloth", (0.46, 0.03, 0.34), (0.05, 0.445, 0.02), red(), r, 0, rot=(0, 8, 0))
    return r


def Fort_Cards():
    """An upturned crate with a game of cards on it, for two."""
    r = lp.empty("Fort_Cards")
    box("Crate", (0.56, 0.5, 0.56), (0, 0.27, 0), m("woodl"), r, 0.015)
    for y in (0.08, 0.27, 0.46):
        for s in (-1, 1):
            box("SlatX", (0.6, 0.09, 0.03), (0, y, s * 0.285), m("woodd"), r, 0.008)
            box("SlatZ", (0.03, 0.09, 0.6), (s * 0.285, y, 0), m("woodd"), r, 0.008)
    white = life.mat("camp_white", "#DAD6C8")
    for x, z, a in ((-0.1, 0.17, 12), (0.02, 0.19, -6), (0.13, -0.17, 24), (0.0, -0.19, -14)):
        box("Card", (0.09, 0.012, 0.13), (x, 0.527, z), white, r, 0, rot=(0, a, 0))
    box("Deck", (0.09, 0.05, 0.13), (-0.17, 0.545, -0.02), red(), r, 0.005, rot=(0, 20, 0))
    cyl("Mug", 0.045, 0.1, (0.18, 0.57, 0.08), m("olive"), r, 8)
    col("Cards", (0.6, 0.8, 0.6), (0, 0.4, 0), r)
    return r


# ---------------------------------------------------------------- what the specialists carry on the back

def Acc_MedicPack():
    r = lp.empty("Acc_MedicPack")
    box("Bag", (0.46, 0.5, 0.22), (0, 0.3, 0), life.mat("camp_white", "#DAD6C8"), r, 0.03)
    box("Flap", (0.48, 0.16, 0.24), (0, 0.5, 0), m("beige_d"), r, 0.03)
    box("CrossV", (0.1, 0.28, 0.02), (0, 0.27, -0.118), red(), r, 0)
    box("CrossH", (0.28, 0.1, 0.02), (0, 0.27, -0.118), red(), r, 0)
    cyl("Roll", 0.075, 0.44, (0, 0.63, 0), m("sand3"), r, 8, rot=(0, 0, 90))
    for s in (-1, 1):
        box("Pocket", (0.08, 0.24, 0.17), (s * 0.255, 0.2, 0), m("olive"), r, 0.015)
        cyl("Vial", 0.025, 0.12, (s * 0.255, 0.37, 0), red() if s > 0 else m("cyan"), r, 6)
    return r


def Acc_ShellPack():
    r = lp.empty("Acc_ShellPack")
    box("Frame", (0.44, 0.46, 0.08), (0, 0.26, 0.09), m("woodd"), r, 0.015)
    for x in (-0.14, 0.0, 0.14):
        for z in (0.0, -0.13):
            cyl("Shell", 0.062, 0.4, (x, 0.28, z), m("olive_d"), r, 8)
            cyl("Band", 0.066, 0.04, (x, 0.4, z), yellow(), r, 8)
            cyl("Nose", 0.06, 0.12, (x, 0.54, z), red() if (x + z) > -0.05 else m("steel"), r, 8, 0.015)
    box("Belt", (0.46, 0.05, 0.3), (0, 0.18, -0.03), m("bark"), r, 0)
    return r


def Acc_Horn():
    """A big brass horn slung over the back."""
    r = lp.empty("Acc_Horn")
    br, bd = life.mat("camp_brass", "#C79A3E"), life.mat("camp_brass_d", "#8F6B28")
    pts = [(-0.3, 0.05, 0.0), (-0.14, 0.02, -0.02), (0.05, 0.12, -0.03), (0.17, 0.3, -0.03), (0.2, 0.5, -0.03)]
    for i in range(len(pts) - 1):
        gear.pipe("Tube", [pts[i], pts[i + 1]], 0.035 + i * 0.018, br, r, 7)
    cyl("Bell", 0.1, 0.24, (0.21, 0.6, -0.03), br, r, 10, 0.21, rot=(0, 0, -5))
    cyl("Mouth", 0.175, 0.02, (0.22, 0.715, -0.03), bd, r, 10, rot=(0, 0, -5))
    cyl("Piece", 0.05, 0.05, (-0.33, 0.055, 0), bd, r, 7, rot=(0, 0, 80))
    gear.pipe("Strap", [(-0.28, 0.08, 0.05), (-0.05, 0.36, 0.1), (0.18, 0.5, 0.05)], 0.018, m("bark"), r, 4)
    box("Rag", (0.1, 0.26, 0.015), (0.13, 0.12, -0.07), red(), r, 0, rot=(0, 0, 12))
    return r


def Acc_AmmoPack():
    r = lp.empty("Acc_AmmoPack")
    brass = life.mat("camp_brass", "#C79A3E")
    box("Box", (0.54, 0.46, 0.28), (0, 0.28, 0), [m("olive"), m("olive_d")], r, 0.025, tone=side_dark)
    box("Lid", (0.56, 0.07, 0.3), (0, 0.53, 0), m("steel_d"), r, 0.012)
    for x in (-0.17, 0.17):
        box("Clamp", (0.06, 0.14, 0.02), (x, 0.48, -0.15), m("steel"), r, 0)
    box("Stripe", (0.55, 0.05, 0.285), (0, 0.2, 0), yellow(), r, 0)
    pts = [(0.27, 0.44, 0.02), (0.36, 0.34, 0.1), (0.37, 0.16, 0.22), (0.3, 0.05, 0.36)]
    for i in range(len(pts) - 1):
        for k in range(3):
            t = k / 3
            box("Round", (0.05, 0.03, 0.12), [pts[i][j] + (pts[i + 1][j] - pts[i][j]) * t for j in range(3)], brass, r, 0, rot=(0, 20, -50))
    cyl("Spare", 0.03, 0.62, (-0.2, 0.42, -0.17), m("iron"), r, 7, rot=(0, 0, 14))
    return r


def Acc_TrapPack():
    r = lp.empty("Acc_TrapPack")
    box("Board", (0.4, 0.5, 0.05), (0, 0.28, 0.08), m("woodd"), r, 0.012)
    for y, a in ((0.38, 0), (0.17, 30)):
        gear.ring("Jaw", 0.2, 0.024, (0, y, -0.02), m("rust"), r, 'z', 8, 4)
        for i in range(6):
            t = math.radians(i * 60 + a)
            cyl("Tooth", 0.022, 0.1, (math.cos(t) * 0.17, y + math.sin(t) * 0.17, -0.065), m("steel"), r, 4, 0.0, rot=(-90, 0, 0))
    seg("Rope", (-0.2, 0.06, -0.03), (0.2, 0.5, -0.06), 0.03, 0.03, m("rope"), r)
    for i, x in enumerate((-0.14, 0.0, 0.14)):
        seg("Branch", (x, 0.45, 0.06), (x * 1.6, 0.86 + (i % 2) * 0.1, 0.0), 0.03, 0.03, m("bark"), r)
        for k in range(3):
            box("Leaf", (0.17, 0.015, 0.08), (x * (1.2 + k * 0.17), 0.6 + k * 0.11, 0.02 - k * 0.02), m("leaf" if k % 2 else "leafd"), r, 0,
                rot=(25 * k - 20, k * 70 + i * 40, 24 * (1 if i else -1)))
    return r


def Acc_ChiefBanner():
    r = lp.empty("Acc_ChiefBanner")
    box("Holder", (0.2, 0.3, 0.09), (0, 0.18, 0.05), m("bark"), r, 0.012)
    seg("Pole", (0, 0.05, 0), (0, 1.35, -0.08), 0.045, 0.045, m("woodd"), r)
    seg("Yard", (-0.27, 1.3, -0.075), (0.27, 1.3, -0.075), 0.035, 0.035, m("wood"), r)
    box("Flag", (0.46, 0.52, 0.018), (0, 1.02, -0.09), red(), r, 0, rot=(-3, 0, 0))
    for x in (-0.15, 0.0, 0.15):
        box("Tatter", (0.13, 0.12, 0.016), (x, 0.73, -0.075), red(), r, 0, rot=(0, 0, 45))
    _skull(r, (0, 1.06, -0.108), 0.8)
    _skull(r, (0, 1.06, -0.07), 0.8)
    for s in (-1, 1):
        cyl("Spike", 0.03, 0.17, (s * 0.31, 1.36, -0.075), bone(), r, 5, 0.0, rot=(0, 0, -s * 28))
    return r


PACK = (0, 0.5, -0.4)
FORT = [Fort_Wall, Fort_WallScrap, Fort_Gate, Fort_Sign, Fort_Dummy, Fort_Weights, Fort_Bedroll, Fort_Radio, Fort_Seat, Fort_Cards]
PIECES = [Camp_Watchpost, Camp_Spikes, Camp_Table, Camp_Banner, Camp_Siren, Jaw_Trap] + FORT
GEAR = [Acc_MedicPack, Acc_ShellPack, Acc_Horn, Acc_AmmoPack, Acc_TrapPack, Acc_ChiefBanner]


def build(fn):
    root = fn()
    if fn in GEAR or fn is Jaw_Trap:
        gear.join(root)
    if fn in GEAR:
        bpy.context.view_layer.update()
        lp.empty("Attach", U(*[gear.BONES["Chest"][i] - PACK[i] for i in range(3)]), root)
    return root


# ---------------------------------------------------------------- pictures

def sheets(out):
    lp.reset()
    contract.TILE = (520, 420)
    contract.sheet([(fn.__name__, None, gear.holder(fn.__name__, [build(fn)], -25), True) for fn in PIECES], os.path.join(out, "camp-pieces.png"), 3)
    lp.reset()
    pairs = []
    for fn in GEAR:
        a = build(fn)
        a.location = U(*PACK)
        pairs.append((fn.__name__, None, gear.holder(fn.__name__, [gear.character(), a], 150), True))
    contract.sheet(pairs, os.path.join(out, "camp-gear.png"), 3)


def camps(path, out):
    """Whole camps from the kit data: [{"Size": "Small", "Pieces": [{"Model", "At": [x, y, z], "Yaw"}...]}]"""
    lp.reset()
    contract.TILE = (900, 620)
    own = {f.__name__: f for f in PIECES}
    pairs = []
    with open(path, encoding="utf-8") as f:
        kits = json.load(f)
    for kit in kits:
        root = lp.empty("Kit_" + str(kit["Size"]))
        for p in kit["Pieces"]:
            if p["Model"] in own:
                piece = own[p["Model"]]()
            else:
                piece = lp.empty(p["Model"])
                life.PROPS[p["Model"]](piece)
            piece.parent = root
            piece.location = U(*p["At"])
            piece.rotation_euler = (0, 0, -math.radians(p["Yaw"]))
        pairs.append((str(kit["Size"]), None, gear.holder(str(kit["Size"]), [root], 0), True))
    contract.sheet(pairs, os.path.join(out, "camps.png"), 1)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--sheet" in argv:
        return sheets(argv[argv.index("--sheet") + 1])
    if "--camps" in argv:
        i = argv.index("--camps")
        return camps(argv[i + 1], argv[i + 2])
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else None
    os.makedirs(OUT, exist_ok=True)
    for fn in PIECES + GEAR:
        if only and fn.__name__ not in only:
            continue
        lp.reset()
        root = build(fn)
        bpy.context.view_layer.update()
        info, t = contract.measure(root), contract.tris(root)
        print("OK  " if t <= (1200 if fn is Camp_Watchpost else 900 if fn in PIECES else 560) else "OVER", fn.__name__, t, [round(v, 2) for v in info["size"]])
        if "--no-export" not in argv:
            lp.export_fbx(os.path.join(OUT, fn.__name__ + ".fbx"), [root])


if __name__ == "__main__":
    main()
