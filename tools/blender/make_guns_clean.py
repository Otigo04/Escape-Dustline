"""The 13 older guns, rebuilt clean (22.12.): crisp parts without the vertex jitter that dented them, shapes after the
painted icons. Replaces the gun builders in make_items.py and make_weapons.py. Headless:

    blender -b --factory-startup --python tools/blender/make_guns_clean.py -- [--only a,b] [--no-export] [--icons] [--sheet DIR]

Parts, axes, export and icon look come from make_industrial_gear.py: grip in the origin, barrel to +z, "MuzzlePoint" at
the tip. Every run reports faces of different parts that lie in nearly the same plane (they would flicker); it must be 0.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_industrial_gear as g  # noqa: E402
from make_industrial_gear import FWD, SIDE, m, pipe, ring, bolts, lp, bev  # noqa: E402
from kit2.bev import box, cyl, prism, seg  # noqa: E402

g.GLOW.update(cyan="#3FE8FF", green="#7BFF5A", violet="#9D7BFF", pink="#FF4FC3")
EXTRA = {
    "wood": ("Mat_Wood", "#9A6238"), "wood_d": ("Mat_WoodDark", "#6B4227"), "navy": ("Mat_SciNavy", "#3A4564"),
    "white": ("Mat_SciWhite", "#C9CFD8"), "orange": ("Mat_Orange", "#CF7A2B"), "gold": ("Mat_Gold", "#D9A63A"),
    "glass": ("Mat_Glass", "#8FD0E8"), "silver": ("Mat_Silver", "#B4BDC8"), "olive": ("Mat_Olive", "#66703F"),
}


def c(key):
    return lp.mat(*EXTRA[key]) if key in EXTRA else m(key)


def grip(r, mat_, y=-0.035, z=-0.03, h=0.15, w=0.05, d=0.07, tilt=16):
    box("Grip", (w, h, d), (0, y, z), mat_, r, 0.012, rot=(tilt, 0, 0))


def guard(r, z0, z1, y=0.035, depth=0.055, mat_=None):
    """Trigger guard from the grip side (z0) to the front (z1), open in the middle, with the trigger inside."""
    pipe("Guard", [(0, y, z1), (0, y - depth, z1 - 0.008), (0, y - depth, z0 + 0.012), (0, y - depth * 0.45, z0)], 0.0065, mat_ or c('steel_d'), r, 4)
    box("Trigger", (0.011, 0.042, 0.012), (0, y - 0.022, z0 + (z1 - z0) * 0.42), c('black'), r, 0, rot=(-14, 0, 0))


def barrel(r, y, z0, z1, rad, mat_, n=8, name="Barrel"):
    cyl(name, rad, z1 - z0, (0, y, (z0 + z1) / 2), mat_, r, n, rot=FWD)


def bore(r, y, z, rad, x=0.0):
    """Dark mouth of the barrel, a little proud of the tip."""
    cyl("Bore", rad, 0.012, (x, y, z), c('black'), r, 8, rot=FWD)


def scope(r, y, z, length=0.2, rad=0.026, base=0.1):
    cyl("Scope", rad, length, (0, y, z), c('black'), r, 10, rot=FWD)
    cyl("ScopeFront", rad + 0.011, 0.055, (0, y, z + length / 2), c('black'), r, 10, rot=FWD)
    cyl("ScopeBack", rad + 0.007, 0.04, (0, y, z - length / 2), c('black'), r, 10, rot=FWD)
    cyl("Lens", rad + 0.003, 0.014, (0, y, z + length / 2 + 0.027), c('glass'), r, 10, rot=FWD)
    cyl("Turret", 0.014, 0.03, (0, y + rad + 0.008, z), c('steel'), r, 6)
    for dz in (-0.055, 0.055):
        box("Mount", (0.022, y - base, 0.024), (0, (y + base) / 2 - 0.006, z + dz), c('steel_d'), r, 0)


# ---------------------------------------------------------------- pistols

def scrap_pistol():
    """Rusty pipe on a revolver frame, cloth round the grip, like the painted icon."""
    r = lp.empty("scrap_pistol")
    st, d, ru = c('steel'), c('steel_d'), c('rust_l')
    barrel(r, 0.095, 0.05, 0.31, 0.03, ru, 8)
    for z in (0.12, 0.285):
        cyl("Band", 0.037, 0.028, (0, 0.095, z), d, r, 8, rot=FWD)
    bore(r, 0.095, 0.309, 0.02)
    cyl("Rod", 0.012, 0.16, (0, 0.047, 0.15), st, r, 6, rot=FWD)
    cyl("RodTip", 0.018, 0.022, (0, 0.047, 0.235), d, r, 6, rot=FWD)
    box("Frame", (0.05, 0.1, 0.13), (0, 0.082, 0.005), d, r, 0.012)
    cyl("Drum", 0.043, 0.07, (0, 0.085, 0.01), st, r, 8, bevel=0.006, rot=FWD)
    bolts(r, [(sx * 0.026, y, z) for sx in (-1, 1) for y, z in ((0.12, -0.045), (0.045, -0.045))], ru, 0.014, 'x')
    box("Hammer", (0.016, 0.045, 0.02), (0, 0.142, -0.05), st, r, 0, rot=(-28, 0, 0))
    box("Sight", (0.01, 0.024, 0.02), (0, 0.14, 0.285), d, r, 0)
    grip(r, c('wood'), h=0.16)
    box("Wrap", (0.06, 0.07, 0.08), (0, -0.035, -0.03), c('canvas'), r, 0.01, rot=(16, 0, 0))
    guard(r, -0.005, 0.075, 0.04, 0.05)
    return r


def dust_revolver():
    r = lp.empty("dust_revolver")
    st, d, l = c('steel'), c('steel_d'), c('steel_l')
    barrel(r, 0.11, 0.05, 0.36, 0.022, st, 8)
    box("Rib", (0.016, 0.022, 0.27), (0, 0.133, 0.21), d, r, 0)
    cyl("Rod", 0.011, 0.15, (0, 0.069, 0.15), l, r, 6, rot=FWD)
    box("Lug", (0.015, 0.034, 0.1), (0, 0.084, 0.105), d, r, 0)
    cyl("MuzzleRing", 0.028, 0.022, (0, 0.11, 0.343), d, r, 8, rot=FWD)
    bore(r, 0.11, 0.362, 0.014)
    box("FrameBack", (0.046, 0.115, 0.05), (0, 0.082, -0.045), st, r, 0.01)
    box("FrameLow", (0.036, 0.034, 0.13), (0, 0.034, 0.02), st, r, 0.006)
    box("FrameTop", (0.03, 0.018, 0.13), (0, 0.137, 0.0), st, r, 0)
    cyl("Drum", 0.046, 0.072, (0, 0.087, 0.018), l, r, 10, bevel=0.007, rot=FWD)
    for i in range(6):
        a = math.radians(60 * i + 30)
        cyl("Flute", 0.009, 0.045, (math.cos(a) * 0.043, 0.087 + math.sin(a) * 0.043, 0.036), d, r, 5, rot=FWD)
    cyl("Pin", 0.012, 0.008, (0.026, 0.055, -0.045), c('gold'), r, 6, rot=SIDE)
    cyl("PinL", 0.012, 0.008, (-0.026, 0.055, -0.045), c('gold'), r, 6, rot=SIDE)
    box("Hammer", (0.015, 0.045, 0.018), (0, 0.145, -0.068), d, r, 0, rot=(-35, 0, 0))
    box("Sight", (0.009, 0.022, 0.028), (0, 0.15, 0.325), d, r, 0)
    prism("Grip", [(0.0, 0.04), (-0.066, 0.052), (-0.092, -0.06), (-0.1, -0.115), (-0.035, -0.125), (-0.022, -0.05)], 0.0275, (0, 0, 0), c('wood'), r, 0.008)
    guard(r, 0.0, 0.082, 0.025, 0.05, st)
    return r


def hand_cannon():
    r = lp.empty("hand_cannon")
    s, d, k = c('silver'), c('steel_d'), c('black')
    box("Slide", (0.066, 0.078, 0.33), (0, 0.105, 0.09), s, r, 0.012)
    box("SlideCut", (0.074, 0.04, 0.09), (0, 0.108, 0.105), d, r, 0)
    for i in range(4):
        box("Grooves", (0.072, 0.05, 0.007), (0, 0.105, -0.055 + i * 0.016), d, r, 0)
    box("Barrel", (0.046, 0.05, 0.09), (0, 0.11, 0.285), d, r, 0.008)
    for i in range(3):
        box("Port", (0.03, 0.014, 0.012), (0, 0.135, 0.268 + i * 0.022), k, r, 0)
    bore(r, 0.11, 0.329, 0.016)
    box("Frame", (0.054, 0.042, 0.27), (0, 0.054, 0.07), d, r, 0.008)
    box("Rail", (0.034, 0.016, 0.1), (0, 0.03, 0.15), k, r, 0)
    grip(r, k, -0.035, -0.035, 0.165, 0.056, 0.078, 14)
    box("Inlay", (0.064, 0.075, 0.04), (0, -0.03, -0.034), c('gold'), r, 0.006, rot=(14, 0, 0))
    box("Magazine", (0.05, 0.02, 0.07), (0, -0.122, -0.06), d, r, 0, rot=(14, 0, 0))
    box("SightF", (0.01, 0.018, 0.02), (0, 0.149, 0.23), k, r, 0)
    box("SightB", (0.032, 0.02, 0.016), (0, 0.15, -0.055), k, r, 0)
    guard(r, 0.0, 0.085, 0.036, 0.055)
    return r


def arc_pistol():
    r = lp.empty("arc_pistol")
    w, n, v = c('white'), c('navy'), m('cyan')
    box("Body", (0.07, 0.09, 0.19), (0, 0.09, 0.02), w, r, 0.02)
    box("Back", (0.056, 0.07, 0.04), (0, 0.09, -0.088), n, r, 0.01)
    box("Core", (0.078, 0.028, 0.1), (0, 0.095, 0.025), v, r, 0)
    barrel(r, 0.095, 0.1, 0.27, 0.02, n, 8)
    for i in range(3):
        ring("Coil", 0.034, 0.008, (0, 0.095, 0.145 + i * 0.042), v, r, 'z', 10, 4)
    cyl("Muzzle", 0.024, 0.03, (0, 0.095, 0.275), w, r, 8, 0.03, rot=FWD)
    cyl("Bore", 0.021, 0.012, (0, 0.095, 0.288), v, r, 8, rot=FWD)
    box("Fin", (0.018, 0.034, 0.15), (0, 0.145, 0.01), n, r, 0.005)
    box("Belly", (0.045, 0.03, 0.11), (0, 0.038, 0.06), n, r, 0.006)
    grip(r, n, h=0.15)
    box("GripLight", (0.058, 0.05, 0.016), (0, -0.03, -0.03), v, r, 0, rot=(16, 0, 0))
    guard(r, 0.0, 0.085, 0.03, 0.055, n)
    return r


# ---------------------------------------------------------------- long guns

def sawed_off():
    r = lp.empty("sawed_off")
    d, st, w = c('steel_d'), c('steel'), c('wood')
    for sx in (-1, 1):
        cyl("Barrel", 0.026, 0.32, (sx * 0.026, 0.105, 0.22), d, r, 8, rot=FWD)
        cyl("Rim", 0.031, 0.022, (sx * 0.0265, 0.105, 0.364 + sx * 0.002), st, r, 8, rot=FWD)
        bore(r, 0.105, 0.384, 0.019, sx * 0.026)
        box("Hammer", (0.012, 0.036, 0.016), (sx * 0.022, 0.148, -0.055), d, r, 0, rot=(-30, 0, 0))
    box("Rib", (0.012, 0.014, 0.28), (0, 0.129, 0.21), st, r, 0)
    box("Receiver", (0.088, 0.09, 0.135), (0, 0.088, 0.0), st, r, 0.014)
    box("Side", (0.096, 0.045, 0.075), (0, 0.09, 0.0), c('rust_l'), r, 0)
    prism("Fore", [(0.08, 0.042), (0.25, 0.052), (0.25, 0.084), (0.08, 0.09)], 0.036, (0, 0, 0), w, r, 0.008)
    box("Tape", (0.115, 0.076, 0.034), (0, 0.105, 0.3), c('orange'), r, 0.006)
    prism("Grip", [(0.01, 0.055), (-0.06, 0.1), (-0.125, 0.045), (-0.155, -0.055), (-0.095, -0.08), (-0.055, -0.01)], 0.026, (0, 0, 0), w, r, 0.01)
    guard(r, -0.02, 0.055, 0.046, 0.05)
    return r


def rattler_smg():
    r = lp.empty("rattler_smg")
    d, st, k = c('steel_d'), c('steel'), c('black')
    box("Body", (0.058, 0.08, 0.32), (0, 0.095, 0.05), d, r, 0.014)
    cyl("Tube", 0.026, 0.4, (0, 0.142, 0.08), st, r, 8, rot=FWD)
    box("Fore", (0.066, 0.066, 0.15), (0, 0.098, 0.27), k, r, 0.014)
    for i in range(4):
        box("Slot", (0.074, 0.026, 0.012), (0, 0.1, 0.225 + i * 0.03), c('orange'), r, 0)
    barrel(r, 0.105, 0.33, 0.44, 0.015, st)
    cyl("Muzzle", 0.022, 0.05, (0, 0.105, 0.44), k, r, 8, rot=FWD)
    bore(r, 0.105, 0.462, 0.012)
    cyl("Handle", 0.009, 0.07, (-0.035, 0.142, 0.24), k, r, 6, rot=SIDE)
    prism("Mag", [(0.06, 0.07), (0.12, 0.07), (0.135, -0.03), (0.165, -0.125), (0.108, -0.142), (0.077, -0.04)], 0.018, (0, 0, 0), st, r, 0.005)
    box("MagWell", (0.05, 0.062, 0.085), (0, 0.051, 0.09), d, r, 0.008)
    grip(r, k, h=0.14, d=0.062)
    guard(r, 0.0, 0.05, 0.055, 0.055)
    for sx in (-1, 1):
        seg("StockBar", (sx * 0.02, 0.105, -0.1), (sx * 0.02, 0.095, -0.25), 0.012, 0.02, st, r)
    box("Butt", (0.056, 0.13, 0.026), (0, 0.07, -0.255), k, r, 0.008)
    ring("SightRing", 0.018, 0.0045, (0, 0.185, 0.33), k, r, 'z', 8, 4)
    box("SightPost", (0.014, 0.05, 0.016), (0, 0.15, 0.33), k, r, 0)
    box("SightBack", (0.03, 0.028, 0.03), (0, 0.176, -0.06), k, r, 0)
    return r


def _bolt_stock(r, mat_, hw=0.026):
    """Classic rifle stock in one piece: butt, wrist with the grip, long fore end."""
    prism("Stock", [(0.42, 0.055), (0.42, 0.088), (-0.04, 0.09), (-0.1, 0.075), (-0.34, 0.085), (-0.345, -0.04),
                    (-0.17, 0.0), (-0.09, -0.02), (-0.05, -0.028), (-0.02, 0.018), (0.06, 0.038)], hw, (0, 0, 0), mat_, r, 0.009)


def hunting_rifle():
    r = lp.empty("hunting_rifle")
    d, st = c('steel_d'), c('steel')
    _bolt_stock(r, c('wood'))
    box("Butt", (0.06, 0.135, 0.024), (0, 0.022, -0.35), c('rubber'), r, 0.008)
    box("Cap", (0.058, 0.043, 0.03), (0, 0.071, 0.418), c('wood_d'), r, 0.006)
    cyl("Receiver", 0.024, 0.22, (0, 0.105, 0.03), d, r, 8, rot=FWD)
    barrel(r, 0.105, 0.13, 0.76, 0.0135, st)
    cyl("Muzzle", 0.019, 0.03, (0, 0.105, 0.75), d, r, 8, rot=FWD)
    bore(r, 0.105, 0.764, 0.009)
    box("SightF", (0.008, 0.028, 0.02), (0, 0.128, 0.72), d, r, 0)
    seg("Bolt", (0.015, 0.105, -0.045), (0.062, 0.085, -0.055), 0.011, 0.011, st, r)
    bev.blob("BoltKnob", (0.014, 0.014, 0.014), (0.067, 0.083, -0.056), [d], r, jit=0.0, subdiv=1)
    scope(r, 0.17, 0.03, 0.2, 0.021, 0.12)
    guard(r, -0.02, 0.06, 0.03, 0.045)
    cyl("Sling", 0.009, 0.03, (0, 0.05, 0.36), d, r, 6)
    return r


def dustline_ar():
    r = lp.empty("dustline_ar")
    d, k, o, st = c('steel_d'), c('black'), c('orange'), c('steel')
    box("Upper", (0.056, 0.056, 0.27), (0, 0.112, 0.03), d, r, 0.01)
    prism("Lower", [(-0.1, 0.095), (0.15, 0.095), (0.15, 0.05), (0.075, 0.03), (-0.08, 0.045)], 0.024, (0, 0, 0), st, r, 0.006)
    box("Flash", (0.064, 0.012, 0.15), (0, 0.092, 0.03), o, r, 0)
    box("Rail", (0.026, 0.02, 0.5), (0, 0.146, 0.14), k, r, 0)
    for i in range(9):
        box("Tooth", (0.034, 0.012, 0.014), (0, 0.156, -0.07 + i * 0.052), k, r, 0)
    box("Hand", (0.064, 0.07, 0.24), (0, 0.108, 0.285), d, r, 0.014)
    for z in (0.215, 0.285, 0.355):
        box("Slot", (0.072, 0.024, 0.042), (0, 0.112, z), o, r, 0)
    barrel(r, 0.108, 0.39, 0.56, 0.0145, st)
    cyl("Muzzle", 0.023, 0.065, (0, 0.108, 0.555), k, r, 8, rot=FWD)
    bore(r, 0.108, 0.587, 0.013)
    prism("Mag", [(0.055, 0.06), (0.13, 0.06), (0.145, -0.04), (0.172, -0.125), (0.1, -0.145), (0.072, -0.05)], 0.019, (0, 0, 0), d, r, 0.006)
    prism("MagFoot", [(0.176, -0.11), (0.181, -0.133), (0.094, -0.157), (0.089, -0.134)], 0.025, (0, 0, 0), o, r)
    grip(r, k, h=0.14, d=0.06)
    guard(r, 0.0, 0.055, 0.045, 0.05)
    cyl("Buffer", 0.019, 0.16, (0, 0.11, -0.17), st, r, 8, rot=FWD)
    prism("Stock", [(-0.17, 0.138), (-0.32, 0.14), (-0.32, -0.005), (-0.285, -0.005), (-0.2, 0.065), (-0.17, 0.075)], 0.025, (0, 0, 0), d, r, 0.008)
    box("Butt", (0.058, 0.16, 0.022), (0, 0.066, -0.325), o, r, 0.006)
    box("SightF", (0.012, 0.045, 0.018), (0, 0.178, 0.36), k, r, 0)
    box("SightB", (0.03, 0.04, 0.02), (0, 0.176, -0.075), k, r, 0)
    seg("Foregrip", (0, 0.085, 0.31), (0, -0.0, 0.285), 0.032, 0.036, k, r, 0.008)
    return r


def ridge_dmr():
    r = lp.empty("ridge_dmr")
    o, d, k, st = c('olive'), c('steel_d'), c('black'), c('steel')
    box("Body", (0.056, 0.075, 0.33), (0, 0.095, 0.05), o, r, 0.013)
    box("Top", (0.03, 0.022, 0.34), (0, 0.137, 0.06), d, r, 0)
    box("Hand", (0.05, 0.056, 0.26), (0, 0.095, 0.33), d, r, 0.012)
    for i in range(4):
        box("Slot", (0.058, 0.02, 0.034), (0, 0.098, 0.245 + i * 0.055), k, r, 0)
    barrel(r, 0.1, 0.44, 0.76, 0.0135, st)
    cyl("Brake", 0.022, 0.07, (0, 0.1, 0.765), d, r, 8, rot=FWD)
    for z in (0.75, 0.775):
        cyl("BrakeRing", 0.027, 0.01, (0, 0.1, z), k, r, 8, rot=FWD)
    bore(r, 0.1, 0.8, 0.012)
    prism("Mag", [(0.07, 0.065), (0.15, 0.065), (0.158, -0.07), (0.078, -0.08)], 0.018, (0, 0, 0), d, r, 0.006)
    grip(r, k, h=0.14, d=0.062)
    guard(r, 0.0, 0.068, 0.06, 0.055)
    prism("Stock", [(-0.09, 0.128), (-0.33, 0.125), (-0.33, -0.015), (-0.285, -0.015), (-0.2, 0.05), (-0.09, 0.066)], 0.024, (0, 0, 0), o, r, 0.01)
    box("Cheek", (0.04, 0.026, 0.13), (0, 0.136, -0.22), k, r, 0.006)
    box("Butt", (0.056, 0.15, 0.024), (0, 0.055, -0.337), k, r, 0.008)
    scope(r, 0.198, 0.05, 0.22, 0.024, 0.145)
    for sx in (-1, 1):
        seg("Bipod", (sx * 0.018, 0.07, 0.4), (sx * 0.026, 0.045, 0.24), 0.01, 0.012, st, r)
    return r


def grinder_lmg():
    r = lp.empty("grinder_lmg")
    d, k, st, red = c('steel_d'), c('black'), c('steel'), c('red')
    box("Body", (0.092, 0.115, 0.35), (0, 0.09, 0.04), d, r, 0.018)
    box("Cover", (0.07, 0.026, 0.2), (0, 0.155, 0.02), st, r, 0.006)
    cyl("Jacket", 0.042, 0.28, (0, 0.1, 0.345), st, r, 10, rot=FWD)
    for i in range(4):
        cyl("Ring", 0.049, 0.018, (0, 0.1, 0.25 + i * 0.066), k, r, 10, rot=FWD)
    barrel(r, 0.1, 0.48, 0.61, 0.018, c('steel_l'))
    cyl("Muzzle", 0.024, 0.05, (0, 0.1, 0.61), k, r, 8, 0.032, rot=FWD)
    bore(r, 0.1, 0.633, 0.02)
    cyl("Drum", 0.1, 0.1, (0, -0.02, 0.125), red, r, 12, bevel=0.012, rot=SIDE)
    cyl("DrumRim", 0.072, 0.114, (0, -0.02, 0.125), d, r, 12, rot=SIDE)
    cyl("Hub", 0.03, 0.13, (0, -0.02, 0.125), c('gold'), r, 6, rot=SIDE)
    grip(r, c('rubber'), z=-0.045, h=0.14)
    guard(r, -0.025, 0.03, 0.04, 0.05)
    box("StockNeck", (0.05, 0.06, 0.08), (0, 0.085, -0.16), d, r, 0.008)
    prism("Stock", [(-0.17, 0.125), (-0.34, 0.13), (-0.34, -0.01), (-0.17, 0.045)], 0.034, (0, 0, 0), k, r, 0.012)
    pipe("Handle", [(0, 0.16, 0.19), (0, 0.235, 0.17), (0, 0.235, 0.04), (0, 0.16, 0.02)], 0.012, k, r, 5)
    for sx in (-1, 1):
        seg("Bipod", (sx * 0.03, 0.065, 0.45), (sx * 0.04, 0.045, 0.24), 0.012, 0.014, st, r)
    return r


# ---------------------------------------------------------------- energy

def tesla_scatter():
    r = lp.empty("tesla_scatter")
    d, n, v, w = c('steel_d'), c('navy'), m('violet'), c('white')
    box("Body", (0.115, 0.115, 0.27), (0, 0.09, 0.03), d, r, 0.022)
    box("Side", (0.123, 0.05, 0.14), (0, 0.095, 0.03), n, r, 0)
    box("SideLight", (0.131, 0.014, 0.09), (0, 0.095, 0.03), v, r, 0)
    for sx in (-1, 1):
        cyl("Barrel", 0.024, 0.27, (sx * 0.045, 0.095, 0.285), n, r, 8, rot=FWD)
        for i in range(3):
            ring("Coil", 0.034, 0.0075, (sx * 0.045, 0.095, 0.225 + i * 0.062), v, r, 'z', 10, 4)
        bev.blob("Tip", (0.03, 0.03, 0.03), (sx * 0.045, 0.095, 0.435), [v], r, jit=0.0, subdiv=1)
    box("Bridge", (0.13, 0.03, 0.03), (0, 0.095, 0.195), d, r, 0.005)
    cyl("Cell", 0.045, 0.13, (0, 0.18, 0.02), v, r, 10, rot=FWD)
    for z in (-0.045, 0.085):
        cyl("CellCap", 0.052, 0.024, (0, 0.18, z), w, r, 10, rot=FWD)
    box("CellBed", (0.06, 0.03, 0.1), (0, 0.146, 0.02), d, r, 0)
    grip(r, c('rubber'), z=-0.045, h=0.145)
    guard(r, -0.022, 0.05, 0.04, 0.05)
    prism("Stock", [(-0.09, 0.13), (-0.25, 0.125), (-0.25, 0.0), (-0.21, 0.0), (-0.15, 0.055), (-0.09, 0.065)], 0.03, (0, 0, 0), w, r, 0.01)
    box("Butt", (0.07, 0.14, 0.024), (0, 0.062, -0.257), c('rubber'), r, 0.008)
    return r


def plasma_rifle():
    r = lp.empty("plasma_rifle")
    n, w, v = c('navy'), c('white'), m('green')
    box("Body", (0.088, 0.105, 0.34), (0, 0.085, 0.05), n, r, 0.022)
    box("Shell", (0.1, 0.05, 0.24), (0, 0.135, 0.04), w, r, 0.016)
    box("ShellLight", (0.108, 0.012, 0.15), (0, 0.135, 0.05), v, r, 0)
    cyl("Barrel", 0.02, 0.26, (0, 0.09, 0.33), v, r, 8, rot=FWD)
    for sx in (-1, 1):
        box("Prong", (0.018, 0.05, 0.3), (sx * 0.042, 0.09, 0.345), w, r, 0.006)
    for z in (0.27, 0.36, 0.45):
        box("Clamp", (0.112, 0.022, 0.024), (0, 0.09, z), n, r, 0)
    cyl("Tank", 0.052, 0.15, (0, 0.0, 0.13), v, r, 10, rot=FWD)
    for z in (0.055, 0.205):
        cyl("TankCap", 0.059, 0.026, (0, 0.0, z), n, r, 10, rot=FWD)
    grip(r, c('rubber'), z=-0.045, h=0.14)
    guard(r, -0.022, 0.035, 0.038, 0.05)
    prism("Stock", [(-0.11, 0.128), (-0.31, 0.125), (-0.31, -0.005), (-0.265, -0.005), (-0.19, 0.045), (-0.11, 0.05)], 0.03, (0, 0, 0), n, r, 0.012)
    box("Butt", (0.07, 0.145, 0.024), (0, 0.06, -0.317), w, r, 0.008)
    return r


def rail_gun():
    r = lp.empty("rail_gun")
    n, w, v, d = c('navy'), c('white'), m('pink'), c('steel_d')
    box("Body", (0.092, 0.125, 0.33), (0, 0.09, 0.03), w, r, 0.022)
    box("Coil", (0.102, 0.05, 0.13), (0, 0.095, 0.04), v, r, 0)
    for y in (0.052, 0.138):
        box("Rail", (0.042, 0.03, 0.62), (0, y, 0.47), n, r, 0.006)
    box("Barrel", (0.018, 0.026, 0.6), (0, 0.095, 0.46), v, r, 0)
    for i in range(4):
        z = 0.27 + i * 0.145
        box("Clamp", (0.07, 0.135, 0.034), (0, 0.095, z), d, r, 0.008)
    grip(r, n, z=-0.045, h=0.145)
    guard(r, -0.022, 0.05, 0.035, 0.05)
    prism("Stock", [(-0.12, 0.135), (-0.35, 0.128), (-0.35, -0.01), (-0.3, -0.01), (-0.2, 0.045), (-0.12, 0.05)], 0.03, (0, 0, 0), n, r, 0.012)
    box("Butt", (0.07, 0.15, 0.024), (0, 0.058, -0.357), c('rubber'), r, 0.008)
    scope(r, 0.205, 0.04, 0.2, 0.024, 0.145)
    return r


GUNS = [scrap_pistol, dust_revolver, hand_cannon, arc_pistol, sawed_off, rattler_smg, hunting_rifle, dustline_ar,
        ridge_dmr, grinder_lmg, tesla_scatter, plasma_rifle, rail_gun]
# painted icons, they stay
PAINTED = ("scrap_pistol", "dust_revolver", "rattler_smg", "hunting_rifle", "dustline_ar")


# ---------------------------------------------------------------- check

def flicker(root, gap=0.0015):
    """Pairs of faces of different parts that look the same way, lie closer than gap and overlap: they would flicker."""
    bpy.context.view_layer.update()
    faces = []
    for o in root.children_recursive:
        if o.type != 'MESH':
            continue
        mw, rot = o.matrix_world, o.matrix_world.to_3x3()
        for p in o.data.polygons:
            if p.area > 2e-5:
                faces.append((o.name, (rot @ p.normal).normalized(), mw @ p.center, [mw @ o.data.vertices[i].co for i in p.vertices]))

    def inside(q, poly, n):
        return all((poly[(i + 1) % len(poly)] - a).cross(q - a).dot(n) > 1e-6 for i, a in enumerate(poly))

    found = set()
    for i, (na, a_n, a_c, a_v) in enumerate(faces):
        for nb, b_n, b_c, b_v in faces[i + 1:]:
            if na == nb or a_n.dot(b_n) < 0.999 or abs((b_c - a_c).dot(a_n)) > gap:
                continue
            pts = [a_c, b_c] + [a_c.lerp(v, 0.9) for v in a_v] + [b_c.lerp(v, 0.9) for v in b_v]
            if any(inside(q, a_v, a_n) and inside(q, b_v, b_n) for q in pts):
                found.add((na.split('.')[0], nb.split('.')[0]))
    return sorted(found)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else None
    guns = [f for f in GUNS if only is None or f.__name__ in only]
    g.WEAPONS.extend(GUNS)
    bad = 0
    for fn in guns:
        lp.reset()
        root = fn()
        pairs = flicker(root)
        bad += len(pairs)
        tris = sum(len(p.vertices) - 2 for o in root.children_recursive if o.type == 'MESH' for p in o.data.polygons)
        print("GUN", fn.__name__, "triangles", tris, "flicker", pairs)
        if "--no-export" not in argv:
            lp.reset()
            root = g.build(fn)
            lp.export_fbx(os.path.join(g.ITEMS, fn.__name__ + ".fbx"), [root])
        if "--icons" in argv and fn.__name__ not in PAINTED:
            g.icon(fn)
        if "--sheet" in argv:
            old, g.ICONS = g.ICONS, argv[argv.index("--sheet") + 1]
            g.icon(fn, 640)
            g.ICONS = old
    print("FLICKER TOTAL", bad)


if __name__ == "__main__":
    main()
