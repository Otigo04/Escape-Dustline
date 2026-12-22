"""Weapon pack 2: twelve ordinary guns (service pistol, burst carbine, shotguns, crossbow ...). Headless:

    blender -b --factory-startup --python tools/blender/make_weapons2.py -- [--only a,b] [--no-export] [--icons] [--sheet dir]

Default: checks every gun (triangles, coplanar faces, floating parts) and exports Art/Models/Items/<id>.fbx.
--icons renders UI/Icons/<id>.png for the guns without a painted icon, --sheet renders contact sheets into dir.
Unity axes (x right, y up, z front), parts from kit2/bev.py, helpers from make_industrial_gear.py. Grip in the origin,
barrel to +z. Rule for clean geometry: a part is either sunk 4 mm into its neighbour or stands 4 mm proud of it.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_industrial_gear as gear  # noqa: E402
import style  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402
from kit2 import contract  # noqa: E402

lp, m, pipe = gear.lp, gear.m, gear.pipe
box, cyl, prism, seg = gear.box, gear.cyl, gear.prism, gear.seg
FWD, SIDE = gear.FWD, gear.SIDE
# the palette is weathered already; vertex jitter would push thin parts through each other
style.ACTIVE = False
style.JITTER = 0

# "steel" in the name: metal for the skins; black, rubber and Glass keep their color; the rest is accent
gear.PAL.update(steel_g="#4A535B", polymer="#363B40", wood="#8A5532", wood_d="#603A22", brass="#A98A45", sand="#9A8A66",
                sand_d="#7A6C4E", shell="#9C3B2E", Glass_lens="#4FA3B5", khaki="#6A6B52")
BUDGET = 2500


# ---------------------------------------------------------------- parts all guns share

def bx(r, name, w, y, z, mat_, bevel=0.006, x=0.0, taper=1.0):
    """Box from its limits: width w around x, y = (low, high), z = (back, front)."""
    return box(name, (w, y[1] - y[0], z[1] - z[0]), (x, (y[0] + y[1]) / 2, (z[0] + z[1]) / 2), m(mat_), r, bevel, taper=taper)


def tube(r, name, rad, y, z, mat_, verts=10, r2=None, x=0.0, bevel=0.0):
    """Round part along the barrel, z = (back, front), r2 = radius at the front."""
    return cyl(name, rad, z[1] - z[0], (x, y, (z[0] + z[1]) / 2), m(mat_), r, verts, r2, bevel, rot=FWD)


def muzzle(r, y, z, rad):
    """Dark bore, 4 mm in front of the barrel."""
    tube(r, "Bore", rad, y, (z - 0.02, z + 0.004), 'black', 8)


def rail(r, y, z, w=0.026, step=0.03, mat_='steel_d'):
    """Picatinny rail on a surface at height y."""
    bx(r, "Rail", w, (y - 0.006, y + 0.008), z, mat_, 0)
    n = int((z[1] - z[0] - 0.012) / step)
    off = (z[1] - z[0] - (n - 1) * step) / 2
    for i in range(n):
        c = z[0] + off + i * step
        bx(r, "Tooth", w + 0.01, (y - 0.002, y + 0.016), (c - 0.008, c + 0.008), mat_, 0)


def slots(r, w, y, z, n, mat_='black', gap=0.45):
    """n dark slots through the body; w = its width, they stand 4 mm proud on both sides."""
    s = (z[1] - z[0]) / n
    for i in range(n):
        a = z[0] + s * i + s * gap / 2
        bx(r, "Slot", w + 0.008, y, (a, a + s * (1 - gap)), mat_, 0)


def pins(r, w, pts, mat_='steel_l', size=0.012):
    """Pins through the receiver, seen on both sides."""
    for y, z in pts:
        cyl("Pin", size / 2, w + 0.009, (0, y, z), m(mat_), r, 6, rot=SIDE)


def grip(r, mat_='polymer', panel='rubber', y=0.055, h=0.17, hw=0.024, z=0.0):
    """Pistol grip with a front swell; the hand closes around the origin."""
    b = y - h
    prism("Grip", [(z + 0.022, y), (z - 0.05, y), (z - 0.058, y - 0.045), (z - 0.088, b), (z - 0.024, b - 0.006), (z - 0.012, y - 0.115),
                   (z + 0.002, y - 0.1), (z + 0.002, y - 0.075), (z + 0.012, y - 0.055)], hw, (0, 0, 0), m(mat_), r, 0.005)
    if panel:
        prism("GripPanel", [(z - 0.008, y - 0.052), (z - 0.048, y - 0.056), (z - 0.071, b + 0.014), (z - 0.034, b + 0.012)], hw + 0.004,
              (0, 0, 0), m(panel), r)


def guard(r, top, z=(0.0, 0.095), low=-0.02, mat_='steel_d'):
    """Trigger guard: front end in the receiver at height top, back end in the grip."""
    pipe("Guard", [(0, top, z[1]), (0, low + 0.015, z[1] - 0.002), (0, low, z[1] - 0.018), (0, low, z[0] + 0.03), (0, low + 0.012, z[0] - 0.022)],
         0.0065, m(mat_), r, 5)
    seg("Trigger", (0, top, z[0] + 0.05), (0, low + 0.016, z[0] + 0.056), 0.01, 0.012, m('black'), r)


def sights(r, y, back, front, mat_='black', h=0.03, w=0.032):
    """Rear sight with a notch and a front post; y = the surface they stand on; on a rail
    y is the top of its teeth and w wider than them."""
    bx(r, "RearBase", w, (y - 0.013 if w > 0.04 else y - 0.005, y + h * 0.45), (back - 0.011, back + 0.011), mat_, 0.002)
    for sx in (-1, 1):
        bx(r, "RearEar", 0.007, (y + h * 0.2, y + h), (back - 0.006, back + 0.006), mat_, 0, x=sx * 0.009)
    bx(r, "FrontBase", max(0.02, w - 0.012) if w < 0.04 else w, (y - 0.013 if w > 0.04 else y - 0.005, y + h * 0.4), (front - 0.012, front + 0.012), mat_, 0.002)
    bx(r, "FrontPost", 0.007, (y + h * 0.1, y + h), (front - 0.005, front + 0.005), mat_, 0)


def port(r, x, y, z, mat_='steel_l'):
    """Ejection port on the right side; x = half the width of the receiver."""
    bx(r, "Port", 0.014, y, z, mat_, 0, x=x - 0.003)


def mag(r, prof, hw, mat_='steel', ribs=0):
    """Magazine from its side view [(z, y) ...]: first two points on top (front, back), last two at the bottom (back, front)."""
    prism("Mag", prof, hw, (0, 0, 0), m(mat_), r, 0.004)


# ---------------------------------------------------------------- pistols

def service_pistol():
    r = lp.empty("service_pistol")
    bx(r, "Slide", 0.06, (0.088, 0.155), (-0.09, 0.24), 'steel_g', 0.011)
    for i in range(5):
        bx(r, "Serration", 0.068, (0.098, 0.142), (-0.079 + i * 0.015, -0.072 + i * 0.015), 'steel_d', 0)
    port(r, 0.03, (0.12, 0.159), (0.045, 0.105))
    tube(r, "Barrel", 0.017, 0.126, (0.2, 0.25), 'steel_l', 10)
    muzzle(r, 0.126, 0.25, 0.011)
    tube(r, "Guide", 0.009, 0.1, (0.2, 0.246), 'steel_d', 6)
    # polymer frame with an accessory rail under the slide
    bx(r, "Frame", 0.052, (0.045, 0.094), (-0.07, 0.226), 'polymer', 0.007)
    for i in range(3):
        bx(r, "RailCut", 0.044, (0.036, 0.05), (0.14 + i * 0.026, 0.153 + i * 0.026), 'polymer', 0)
    prism("Tail", [(-0.06, 0.09), (-0.112, 0.078), (-0.1, 0.06), (-0.05, 0.03)], 0.02, (0, 0, 0), m('polymer'), r, 0.003)
    grip(r, 'polymer', 'rubber', 0.06, 0.18, 0.024)
    prism("Mag", [(-0.012, -0.105), (-0.096, -0.105), (-0.103, -0.141), (-0.014, -0.147)], 0.029, (0, 0, 0), m('steel_d'), r, 0.004)
    guard(r, 0.055, (0.0, 0.11), -0.02, 'polymer')
    pins(r, 0.052, [(0.071, 0.012), (0.072, 0.092)])
    bx(r, "SlideStop", 0.062, (0.072, 0.083), (0.03, 0.062), 'black', 0)
    sights(r, 0.155, -0.07, 0.22, h=0.02)
    return r


def machine_pistol():
    r = lp.empty("machine_pistol")
    bx(r, "Body", 0.066, (0.05, 0.142), (-0.12, 0.18), 'steel_g', 0.009)
    bx(r, "Cover", 0.05, (0.136, 0.16), (-0.108, 0.168), 'steel_d', 0.006)
    bx(r, "Track", 0.016, (0.15, 0.164), (-0.02, 0.1), 'black', 0)
    cyl("Knob", 0.013, 0.036, (0, 0.175, 0.03), m('steel_l'), r, 8, bevel=0.003)
    port(r, 0.033, (0.09, 0.128), (0.0, 0.07))
    tube(r, "Collar", 0.027, 0.1, (0.17, 0.205), 'steel_d', 8)
    tube(r, "Barrel", 0.016, 0.1, (0.19, 0.29), 'steel', 10)
    for z in (0.218, 0.236, 0.254):
        tube(r, "Thread", 0.02, 0.1, (z, z + 0.009), 'steel_d', 10)
    muzzle(r, 0.1, 0.29, 0.01)
    # the long magazine goes through the grip
    grip(r, 'polymer', 'rubber', 0.06, 0.165, 0.026)
    prism("Mag", [(-0.024, -0.06), (-0.069, -0.06), (-0.113, -0.23), (-0.066, -0.24)], 0.017, (0, 0, 0), m('steel'), r, 0.003)
    prism("MagTape", [(-0.036, -0.14), (-0.096, -0.14), (-0.108, -0.185), (-0.046, -0.19)], 0.022, (0, 0, 0), m('red'), r)
    prism("MagFoot", [(-0.056, -0.224), (-0.13, -0.224), (-0.136, -0.245), (-0.056, -0.253)], 0.023, (0, 0, 0), m('steel_d'), r, 0.003)
    guard(r, 0.056, (0.0, 0.1), -0.02)
    # wire stock, pushed in
    pipe("Stock", [(-0.024, 0.115, -0.1), (-0.024, 0.115, -0.2), (-0.024, 0.06, -0.215), (0.024, 0.06, -0.215), (0.024, 0.115, -0.2),
                   (0.024, 0.115, -0.1)], 0.0065, m('steel_d'), r, 5)
    # leather strap for the other hand
    pipe("Strap", [(0, 0.055, 0.16), (0, 0.0, 0.168), (0, -0.045, 0.15), (0, -0.05, 0.125), (0, 0.0, 0.13), (0, 0.055, 0.14)], 0.008, m('leather'), r, 5)
    pins(r, 0.066, [(0.075, -0.09), (0.068, 0.12)])
    sights(r, 0.16, -0.09, 0.15, h=0.022)
    return r


# ---------------------------------------------------------------- submachine guns

def pipe_smg():
    r = lp.empty("pipe_smg")
    tube(r, "Body", 0.031, 0.105, (-0.18, 0.2), 'steel', 10)
    tube(r, "EndCap", 0.036, 0.105, (-0.195, -0.155), 'rust', 10)
    # weld seams
    for z in (-0.06, 0.092):
        tube(r, "Weld", 0.0345, 0.105, (z, z + 0.012), 'rust_l', 10)
    bx(r, "Track", 0.014, (0.122, 0.141), (-0.13, 0.05), 'black', 0, x=0.012)
    seg("Bolt", (0.012, 0.13, -0.02), (0.04, 0.165, -0.02), 0.013, 0.013, m('steel_l'), r)
    tube(r, "Shroud", 0.026, 0.105, (0.18, 0.36), 'rust', 8)
    for i in range(4):
        bx(r, "Hole", 0.06, (0.098, 0.112), (0.222 + i * 0.034, 0.24 + i * 0.034), 'black', 0)
        bx(r, "HoleTop", 0.014, (0.08, 0.135), (0.225 + i * 0.034, 0.237 + i * 0.034), 'black', 0)
    tube(r, "Barrel", 0.015, 0.105, (0.33, 0.435), 'steel_d', 8)
    muzzle(r, 0.105, 0.435, 0.009)
    # the magazine sticks out to the left
    box("Well", (0.05, 0.046, 0.066), (-0.045, 0.105, 0.147), m('steel_d'), r, 0.006)
    box("Mag", (0.17, 0.032, 0.054), (-0.135, 0.105, 0.145), m('steel'), r, 0.005)
    box("MagTape", (0.04, 0.041, 0.063), (-0.15, 0.105, 0.145), m('chalk'), r, 0)
    box("MagEnd", (0.014, 0.04, 0.062), (-0.222, 0.105, 0.145), m('steel_d'), r, 0.003)
    bx(r, "TriggerBox", 0.04, (0.042, 0.09), (-0.09, 0.09), 'steel_d', 0.006)
    grip(r, 'wood', None, 0.055, 0.165, 0.022)
    prism("GripTape", [(0.009, -0.025), (-0.072, -0.025), (-0.084, -0.07), (0.003, -0.07)], 0.027, (0, 0, 0), m('chalk'), r)
    guard(r, 0.05, (0.0, 0.085), -0.018)
    # bent pipe as a stock
    pipe("Stock", [(0, 0.1, -0.17), (0, 0.095, -0.36), (0, -0.03, -0.375), (0, -0.03, -0.35), (0, 0.055, -0.17), (0, 0.06, -0.08)], 0.011, m('steel_d'), r, 6)
    bx(r, "Butt", 0.034, (-0.045, 0.11), (-0.395, -0.37), 'rust', 0.005)
    bx(r, "RearSight", 0.026, (0.13, 0.155), (-0.13 - 0.02, -0.14), 'black', 0)
    bx(r, "FrontSight", 0.008, (0.125, 0.155), (0.335, 0.35), 'black', 0)
    return r


def drumbeat_smg():
    r = lp.empty("drumbeat_smg")
    bx(r, "Receiver", 0.052, (0.055, 0.145), (-0.13, 0.22), 'steel_g', 0.008)
    bx(r, "Top", 0.036, (0.138, 0.157), (-0.115, 0.205), 'steel_d', 0.005)
    bx(r, "Track", 0.012, (0.148, 0.161), (-0.02, 0.12), 'black', 0)
    cyl("Knob", 0.011, 0.03, (0, 0.17, 0.04), m('steel_l'), r, 8, bevel=0.003)
    port(r, 0.026, (0.1, 0.132), (0.09, 0.16))
    # cooling fins, then the compensator
    tube(r, "Barrel", 0.017, 0.115, (0.2, 0.5), 'steel', 10)
    for i in range(8):
        tube(r, "Fin", 0.026, 0.115, (0.232 + i * 0.019, 0.241 + i * 0.019), 'steel_d', 10)
    tube(r, "Compensator", 0.024, 0.115, (0.47, 0.55), 'steel_g', 10)
    for i in range(3):
        bx(r, "Vent", 0.02, (0.12, 0.143), (0.486 + i * 0.019, 0.495 + i * 0.019), 'black', 0)
    muzzle(r, 0.115, 0.55, 0.013)
    # drum, seen round from the side
    cyl("Drum", 0.088, 0.066, (0, -0.012, 0.172), m('steel_d'), r, 14, bevel=0.008, rot=SIDE)
    cyl("DrumFace", 0.066, 0.076, (0, -0.012, 0.172), m('steel_g'), r, 14, rot=SIDE)
    cyl("DrumHub", 0.024, 0.088, (0, -0.012, 0.172), m('brass'), r, 8, rot=SIDE)
    for i in range(5):
        a = math.radians(72 * i + 18)
        cyl("DrumRivet", 0.006, 0.084, (0, -0.012 + math.sin(a) * 0.047, 0.172 + math.cos(a) * 0.047), m('steel_l'), r, 6, rot=SIDE)
    grip(r, 'wood', 'wood_d', 0.065, 0.175, 0.022)
    guard(r, 0.06, (0.0, 0.08), -0.016)
    # wooden fore grip under the barrel
    bx(r, "Fore", 0.034, (0.07, 0.106), (0.21, 0.4), 'steel_g', 0.005)
    prism("ForeGrip", [(0.38, 0.082), (0.3, 0.082), (0.296, 0.02), (0.278, -0.055), (0.326, -0.062), (0.342, -0.02), (0.352, 0.03)], 0.021,
          (0, 0, 0), m('wood'), r, 0.006)
    prism("Stock", [(-0.11, 0.118), (-0.2, 0.108), (-0.4, 0.1), (-0.4, -0.045), (-0.36, -0.045), (-0.21, 0.03), (-0.11, 0.065)], 0.021,
          (0, 0, 0), m('wood'), r, 0.007)
    bx(r, "Butt", 0.05, (-0.052, 0.107), (-0.415, -0.392), 'rubber', 0.005)
    pins(r, 0.052, [(0.075, -0.1), (0.075, 0.015)])
    sights(r, 0.157, -0.095, 0.19, h=0.024)
    return r


# ---------------------------------------------------------------- shotguns and the crossbow

def pump_shotgun():
    r = lp.empty("pump_shotgun")
    bx(r, "Receiver", 0.054, (0.045, 0.148), (-0.1, 0.15), 'steel_g', 0.01)
    port(r, 0.027, (0.095, 0.13), (0.02, 0.105))
    tube(r, "Barrel", 0.0205, 0.125, (0.13, 0.8), 'steel', 10)
    muzzle(r, 0.125, 0.8, 0.014)
    tube(r, "MagTube", 0.0185, 0.078, (0.13, 0.7), 'steel_d', 10)
    tube(r, "TubeCap", 0.024, 0.078, (0.685, 0.722), 'steel_g', 8)
    bx(r, "Clamp", 0.032, (0.066, 0.135), (0.63, 0.655), 'steel_g', 0.004)
    # the pump
    bx(r, "Pump", 0.066, (0.042, 0.112), (0.3, 0.52), 'wood', 0.014)
    for i in range(6):
        bx(r, "Groove", 0.074, (0.055, 0.092), (0.33 + i * 0.029, 0.342 + i * 0.029), 'wood_d', 0)
    prism("Stock", [(-0.08, 0.128), (-0.17, 0.1), (-0.43, 0.112), (-0.43, -0.045), (-0.385, -0.045), (-0.19, 0.022), (-0.08, 0.05)], 0.023,
          (0, 0, 0), m('wood'), r, 0.008)
    bx(r, "Butt", 0.055, (-0.053, 0.12), (-0.446, -0.42), 'rubber', 0.006)
    grip(r, 'wood', 'wood_d', 0.062, 0.165, 0.022)
    guard(r, 0.05, (0.0, 0.1), -0.018)
    # spare shells on the left side
    bx(r, "Saddle", 0.012, (0.064, 0.12), (-0.075, 0.085), 'leather', 0, x=-0.029)
    for i in range(5):
        z = -0.055 + i * 0.03
        cyl("Shell", 0.0105, 0.058, (-0.041, 0.1, z), m('shell'), r, 8)
        cyl("ShellBase", 0.0125, 0.02, (-0.041, 0.069, z), m('brass'), r, 8)
    bx(r, "RearSight", 0.022, (0.142, 0.158), (-0.07, -0.055), 'black', 0)
    bx(r, "FrontSight", 0.01, (0.138, 0.16), (0.76, 0.782), 'brass', 0)
    return r


def breacher():
    r = lp.empty("breacher")
    bx(r, "Upper", 0.074, (0.07, 0.158), (-0.13, 0.44), 'olive', 0.013)
    bx(r, "Lower", 0.058, (0.028, 0.08), (-0.105, 0.22), 'steel_d', 0.008)
    slots(r, 0.074, (0.122, 0.138), (0.2, 0.42), 5)
    port(r, 0.037, (0.1, 0.136), (0.06, 0.15))
    bx(r, "Seam", 0.082, (0.086, 0.095), (-0.104, 0.05), 'steel_d', 0)
    tube(r, "Barrel", 0.025, 0.125, (0.42, 0.66), 'steel', 10)
    tube(r, "Shroud", 0.033, 0.125, (0.6, 0.644), 'steel_d', 10)
    muzzle(r, 0.125, 0.66, 0.017)
    tube(r, "GasTube", 0.017, 0.075, (0.42, 0.6), 'steel_d', 8)
    tube(r, "GasCap", 0.022, 0.075, (0.572, 0.612), 'steel_g', 8)
    # ribbed fore end with a grip
    bx(r, "Fore", 0.082, (0.04, 0.094), (0.255, 0.47), 'polymer', 0.012)
    for i in range(5):
        bx(r, "Rib", 0.09, (0.048, 0.08), (0.278 + i * 0.036, 0.294 + i * 0.036), 'black', 0)
    prism("ForeGrip", [(0.415, 0.052), (0.345, 0.052), (0.35, -0.02), (0.362, -0.085), (0.412, -0.085), (0.408, -0.02)], 0.02,
          (0, 0, 0), m('polymer'), r, 0.007)
    # drum in front of the trigger, seen round from the front
    tube(r, "Drum", 0.092, -0.044, (0.122, 0.226), 'steel_d', 14, bevel=0.01)
    tube(r, "DrumRing", 0.0975, -0.044, (0.162, 0.186), 'steel', 14)
    tube(r, "DrumFace", 0.06, -0.044, (0.112, 0.236), 'steel_g', 12)
    tube(r, "DrumHub", 0.022, -0.044, (0.102, 0.248), 'steel_l', 8)
    bx(r, "DrumNeck", 0.046, (0.0, 0.06), (0.13, 0.212), 'steel_g', 0)
    grip(r, 'polymer', 'rubber', 0.045, 0.165, 0.025)
    guard(r, 0.035, (0.0, 0.088), -0.026)
    # stock
    bx(r, "Tube", 0.038, (0.085, 0.128), (-0.27, -0.11), 'steel_d', 0.008)
    prism("Stock", [(-0.2, 0.148), (-0.4, 0.148), (-0.4, -0.04), (-0.362, -0.04), (-0.31, 0.03), (-0.2, 0.07)], 0.028, (0, 0, 0), m('olive'), r, 0.008)
    bx(r, "StockCut", 0.064, (0.052, 0.094), (-0.368, -0.31), 'black', 0)
    bx(r, "Butt", 0.066, (-0.05, 0.157), (-0.42, -0.39), 'rubber', 0.007)
    rail(r, 0.158, (-0.11, 0.4))
    sights(r, 0.174, -0.073, 0.362, w=0.046)
    pins(r, 0.058, [(0.052, -0.08), (0.052, 0.1)])
    return r


def scrap_crossbow():
    r = lp.empty("scrap_crossbow")
    # wooden body with a steel channel for the bolt
    bx(r, "Body", 0.046, (0.03, 0.09), (-0.13, 0.4), 'wood', 0.009)
    for sx in (-1, 1):
        bx(r, "Barrel", 0.014, (0.08, 0.108), (-0.06, 0.42), 'steel', 0.003, x=sx * 0.0155)
    bx(r, "Lock", 0.056, (0.066, 0.13), (-0.12, -0.035), 'steel_d', 0.008)
    bx(r, "Nut", 0.02, (0.082, 0.135), (-0.045, -0.018), 'steel_l', 0.003)
    # the bow: two car leaf springs, bent back
    bx(r, "Head", 0.075, (0.022, 0.098), (0.33, 0.408), 'steel_d', 0.008)
    pts = [(0.02, 0.385), (0.13, 0.378), (0.24, 0.335), (0.325, 0.26)]
    for sx in (-1, 1):
        for i in range(3):
            (x0, z0), (x1, z1) = pts[i], pts[i + 1]
            h = 0.05 - i * 0.009
            seg("Limb", (sx * x0, 0.062, z0), (sx * (x1 + 0.006), 0.062, z1 - 0.004), 0.017 - i * 0.0015, h, m(('rust', 'rust', 'rust_l')[i]), r)
        seg("Leaf", (sx * 0.03, 0.062, 0.37), (sx * 0.15, 0.062, 0.358), 0.015, 0.034, m('steel'), r)
        box("LimbClamp", (0.022, 0.062, 0.05), (sx * 0.125, 0.062, 0.372), m('steel_d'), r, 0.003)
        box("LimbTip", (0.024, 0.044, 0.03), (sx * 0.326, 0.062, 0.258), m('steel_d'), r, 0.004)
        # the string is drawn: it runs from the tip to the nut, over the channel
        pipe("String", [(sx * 0.326, 0.075, 0.25), (sx * 0.17, 0.098, 0.115), (0, 0.118, -0.03)], 0.0042, m('chalk'), r, 5)
    # bolt
    cyl("Shaft", 0.0075, 0.44, (0, 0.1145, 0.2), m('wood_d'), r, 6, rot=FWD)
    cyl("Point", 0.017, 0.055, (0, 0.1145, 0.44), m('steel_l'), r, 6, 0.0, rot=FWD)
    for a in (-40, 40):
        box("Feather", (0.004, 0.03, 0.055), (math.sin(math.radians(-a)) * 0.014, 0.1145 + 0.0115, 0.025 + a * 0.00005), m('red'), r, 0, rot=(0, 0, a))
    # foot stirrup, held by the head
    pipe("Stirrup", [(-0.028, 0.045, 0.39), (-0.055, 0.03, 0.45), (-0.05, 0.02, 0.51), (0.05, 0.02, 0.51), (0.055, 0.03, 0.45), (0.028, 0.045, 0.39)],
         0.0075, m('steel_d'), r, 5)
    bx(r, "Wrap", 0.056, (0.022, 0.085), (0.13, 0.22), 'leather', 0.003)
    for z in (0.15, 0.185):
        bx(r, "Cord", 0.064, (0.016, 0.074), (z, z + 0.012), 'canvas', 0)
    grip(r, 'wood', 'leather', 0.05, 0.16, 0.021)
    guard(r, 0.036, (0.0, 0.09), -0.026)
    prism("Stock", [(-0.11, 0.084), (-0.2, 0.076), (-0.4, 0.092), (-0.4, -0.045), (-0.36, -0.045), (-0.21, 0.018), (-0.11, 0.036)], 0.019,
          (0, 0, 0), m('wood'), r, 0.007)
    bx(r, "Butt", 0.048, (-0.053, 0.1), (-0.418, -0.39), 'rust', 0.005)
    pins(r, 0.046, [(0.05, 0.28), (0.048, 0.06)])
    return r


# ---------------------------------------------------------------- rifles

def burst_carbine():
    r = lp.empty("burst_carbine")
    bx(r, "Upper", 0.054, (0.088, 0.146), (-0.12, 0.17), 'steel_g', 0.009)
    bx(r, "Lower", 0.046, (0.036, 0.096), (-0.105, 0.15), 'steel_d', 0.007)
    prism("Well", [(0.152, 0.082), (0.056, 0.082), (0.06, 0.004), (0.156, 0.004)], 0.028, (0, 0, 0), m('steel_d'), r, 0.005)
    port(r, 0.027, (0.106, 0.134), (0.04, 0.11))
    bx(r, "Hand", 0.062, (0.078, 0.15), (0.16, 0.48), 'polymer', 0.014)
    slots(r, 0.062, (0.106, 0.122), (0.185, 0.46), 6)
    tube(r, "Barrel", 0.0135, 0.114, (0.46, 0.7), 'steel', 8)
    bx(r, "GasBlock", 0.03, (0.092, 0.143), (0.5, 0.535), 'steel_d', 0.005)
    tube(r, "Brake", 0.021, 0.114, (0.67, 0.75), 'steel_d', 8)
    for z in (0.69, 0.715):
        bx(r, "BrakeCut", 0.05, (0.108, 0.12), (z, z + 0.012), 'black', 0)
    muzzle(r, 0.114, 0.75, 0.011)
    mag(r, [(0.143, 0.02), (0.07, 0.02), (0.082, -0.08), (0.11, -0.16), (0.178, -0.143), (0.154, -0.07)], 0.019)
    for i in range(3):
        y = -0.025 - i * 0.037
        z = 0.11 + (0.0, 0.006, 0.018)[i]
        box("MagRib", (0.046, 0.008, 0.05), (0, y, z), m('steel_d'), r, 0, rot=(6 + 5 * i, 0, 0))
    grip(r, 'polymer', 'rubber', 0.05, 0.165, 0.0265)
    guard(r, 0.045, (0.0, 0.08), -0.022)
    # sliding stock
    tube(r, "Buffer", 0.0175, 0.113, (-0.3, -0.1), 'steel', 8)
    prism("Stock", [(-0.2, 0.142), (-0.39, 0.142), (-0.39, -0.035), (-0.355, -0.035), (-0.275, 0.062), (-0.2, 0.078)], 0.023, (0, 0, 0), m('polymer'), r, 0.006)
    prism("StockCut", [(-0.3, 0.07), (-0.36, 0.07), (-0.36, 0.0)], 0.027, (0, 0, 0), m('black'), r)
    bx(r, "Butt", 0.055, (-0.044, 0.15), (-0.406, -0.382), 'rubber', 0.006)
    rail(r, 0.15, (-0.1, 0.46))
    sights(r, 0.166, -0.067, 0.427, h=0.034, w=0.046)
    # three dots: three rounds per pull
    for i in range(3):
        cyl("Dot", 0.0055, 0.055, (0, 0.066, -0.055 + i * 0.018), m('yellow'), r, 6, rot=SIDE)
    return r


def lever_rifle():
    r = lp.empty("lever_rifle")
    bx(r, "Receiver", 0.052, (0.04, 0.144), (-0.1, 0.14), 'brass', 0.008)
    port(r, 0.026, (0.09, 0.122), (0.01, 0.09), 'steel_l')
    tube(r, "Barrel", 0.0175, 0.125, (0.12, 0.78), 'steel_g', 8)
    muzzle(r, 0.125, 0.78, 0.01)
    tube(r, "MagTube", 0.0135, 0.086, (0.12, 0.72), 'steel_d', 8)
    bx(r, "Fore", 0.044, (0.058, 0.118), (0.13, 0.42), 'wood', 0.012)
    bx(r, "ForeCap", 0.052, (0.052, 0.123), (0.408, 0.432), 'brass', 0.006)
    bx(r, "Band", 0.043, (0.066, 0.149), (0.61, 0.632), 'brass', 0.005)
    # lever: trigger guard and hand loop in one
    pipe("Lever", [(0, 0.045, 0.1), (0, -0.002, 0.092), (0, -0.02, 0.07), (0, -0.02, 0.022), (0, -0.045, 0.004), (0, -0.115, -0.03),
                   (0, -0.132, -0.07), (0, -0.115, -0.125), (0, -0.06, -0.12), (0, 0.0, -0.098), (0, 0.03, -0.085)], 0.0075, m('steel_d'), r, 5)
    seg("Trigger", (0, 0.05, 0.05), (0, -0.004, 0.056), 0.01, 0.012, m('black'), r)
    seg("Hammer", (0, 0.13, -0.085), (0, 0.172, -0.118), 0.014, 0.018, m('steel_d'), r)
    prism("Wrist", [(0.01, 0.052), (-0.093, 0.075), (-0.093, -0.02), (-0.075, -0.075), (-0.028, -0.082), (-0.012, -0.03)], 0.0165, (0, 0, 0), m('wood'), r, 0.007)
    prism("Stock", [(-0.075, 0.122), (-0.18, 0.092), (-0.42, 0.1), (-0.42, -0.055), (-0.38, -0.055), (-0.2, 0.004), (-0.075, 0.046)], 0.021,
          (0, 0, 0), m('wood'), r, 0.008)
    bx(r, "Butt", 0.055, (-0.063, 0.108), (-0.436, -0.41), 'brass', 0.005)
    # leather sleeve with spare rounds
    prism("Sleeve", [(-0.25, 0.1), (-0.37, 0.104), (-0.37, -0.062), (-0.25, -0.022)], 0.026, (0, 0, 0), m('leather'), r, 0.004)
    for i in range(4):
        cyl("Round", 0.0085, 0.05, (0.0309, 0.045, -0.275 - i * 0.024), m('brass'), r, 6)
        cyl("RoundTip", 0.007, 0.022, (0.0309, 0.079, -0.275 - i * 0.024), m('steel_l'), r, 6, 0.003)
    pins(r, 0.052, [(0.065, 0.112), (0.072, -0.06)], 'steel_d')
    bx(r, "RearSight", 0.024, (0.135, 0.158), (0.19, 0.205), 'black', 0)
    bx(r, "FrontSight", 0.008, (0.135, 0.163), (0.745, 0.765), 'black', 0)
    return r


def battle_rifle():
    r = lp.empty("battle_rifle")
    bx(r, "Upper", 0.06, (0.078, 0.152), (-0.13, 0.2), 'sand', 0.01)
    bx(r, "Lower", 0.05, (0.03, 0.086), (-0.115, 0.17), 'steel_d', 0.008)
    port(r, 0.03, (0.102, 0.134), (0.04, 0.125))
    bx(r, "Hand", 0.068, (0.07, 0.158), (0.185, 0.52), 'sand', 0.016)
    slots(r, 0.068, (0.1, 0.128), (0.22, 0.5), 4, gap=0.4)
    tube(r, "Barrel", 0.0155, 0.115, (0.5, 0.79), 'steel_g', 8)
    tube(r, "GasTube", 0.0105, 0.146, (0.5, 0.605), 'steel_d', 8)
    bx(r, "GasBlock", 0.036, (0.09, 0.166), (0.585, 0.622), 'steel_d', 0.006)
    tube(r, "Hider", 0.022, 0.115, (0.74, 0.835), 'steel_d', 8)
    for z in (0.762, 0.786, 0.81):
        bx(r, "HiderCut", 0.052, (0.109, 0.121), (z, z + 0.011), 'black', 0)
    muzzle(r, 0.115, 0.835, 0.012)
    # straight twenty-round box
    prism("Mag", [(0.156, 0.045), (0.066, 0.045), (0.076, -0.135), (0.166, -0.128)], 0.0205, (0, 0, 0), m('steel_g'), r, 0.004)
    for y in (-0.03, -0.065, -0.1):
        box("MagRib", (0.05, 0.009, 0.066), (0, y, 0.114 - y * 0.04), m('steel_d'), r, 0)
    prism("MagFoot", [(0.171, -0.12), (0.07, -0.127), (0.07, -0.147), (0.172, -0.14)], 0.026, (0, 0, 0), m('black'), r)
    grip(r, 'polymer', 'rubber', 0.046, 0.165, 0.029)
    guard(r, 0.036, (0.0, 0.085), -0.024)
    # solid stock with a raised cheek
    prism("Stock", [(-0.12, 0.138), (-0.4, 0.138), (-0.4, -0.045), (-0.355, -0.045), (-0.25, 0.028), (-0.12, 0.05)], 0.025, (0, 0, 0), m('sand'), r, 0.009)
    prism("Cheek", [(-0.19, 0.13), (-0.21, 0.158), (-0.35, 0.158), (-0.365, 0.13)], 0.019, (0, 0, 0), m('polymer'), r, 0.005)
    bx(r, "StockBand", 0.058, (0.032, 0.144), (-0.165, -0.145), 'steel_d', 0)
    bx(r, "Butt", 0.06, (-0.055, 0.148), (-0.42, -0.39), 'rubber', 0.007)
    rail(r, 0.152, (-0.11, 0.17))
    # small red dot sight
    bx(r, "DotBase", 0.044, (0.154, 0.183), (-0.03, 0.055), 'steel_d', 0.004)
    bx(r, "DotHood", 0.05, (0.177, 0.226), (0.0, 0.048), 'steel_d', 0.008)
    bx(r, "DotGlass", 0.036, (0.187, 0.217), (-0.005, 0.053), 'Glass_lens', 0)
    bx(r, "FrontSight", 0.008, (0.16, 0.19), (0.598, 0.61), 'black', 0)
    pins(r, 0.05, [(0.055, -0.09), (0.055, 0.03)])
    return r


def longshot():
    r = lp.empty("longshot")
    bx(r, "Receiver", 0.058, (0.06, 0.144), (-0.17, 0.2), 'khaki', 0.01)
    bx(r, "Lower", 0.048, (0.03, 0.07), (-0.12, 0.19), 'steel_d', 0.007)
    bx(r, "Shroud", 0.066, (0.066, 0.15), (0.185, 0.46), 'khaki', 0.016)
    slots(r, 0.066, (0.104, 0.12), (0.21, 0.44), 5)
    port(r, 0.029, (0.098, 0.13), (0.03, 0.13))
    tube(r, "Barrel", 0.0185, 0.108, (0.44, 0.86), 'steel_g', 10)
    tube(r, "BarrelRoot", 0.025, 0.108, (0.42, 0.52), 'steel_d', 10)
    # muzzle brake with side vents
    bx(r, "Brake", 0.056, (0.083, 0.133), (0.845, 0.955), 'steel_d', 0.01)
    for z in (0.868, 0.905):
        bx(r, "BrakeCut", 0.064, (0.095, 0.121), (z, z + 0.022), 'black', 0)
    muzzle(r, 0.108, 0.955, 0.014)
    bx(r, "Mag", 0.042, (-0.085, 0.05), (0.085, 0.185), 'steel_g', 0.006)
    for z in (0.105, 0.135, 0.165):
        bx(r, "MagRib", 0.05, (-0.07, 0.02), (z - 0.006, z + 0.006), 'steel_d', 0)
    bx(r, "MagFoot", 0.05, (-0.097, -0.077), (0.077, 0.193), 'black', 0.003)
    grip(r, 'polymer', 'rubber', 0.046, 0.165, 0.028)
    guard(r, 0.036, (0.0, 0.08), -0.024)
    # bolt handle
    seg("Bolt", (0.022, 0.115, -0.035), (0.062, 0.088, -0.05), 0.011, 0.011, m('steel_l'), r)
    gear.bev.blob("BoltKnob", (0.014, 0.014, 0.014), (0.066, 0.085, -0.052), [m('steel_l')], r, jit=0.0, subdiv=1)
    # open stock: upper beam, lower beam, butt
    bx(r, "Beam", 0.044, (0.085, 0.134), (-0.391, -0.155), 'khaki', 0.008)
    prism("Strut", [(-0.11, 0.063), (-0.145, 0.063), (-0.391, -0.02), (-0.391, -0.052), (-0.365, -0.052), (-0.11, 0.038)], 0.018, (0, 0, 0), m('khaki'), r, 0.006)
    bx(r, "ButtPlate", 0.05, (-0.06, 0.14), (-0.41, -0.37), 'steel_d', 0.006)
    bx(r, "Butt", 0.058, (-0.068, 0.149), (-0.432, -0.4), 'rubber', 0.007)
    bx(r, "Cheek", 0.036, (0.125, 0.158), (-0.34, -0.21), 'polymer', 0.007)
    # scope
    rail(r, 0.144, (-0.13, 0.18))
    for z in (-0.045, 0.095):
        bx(r, "Mount", 0.03, (0.147, 0.2), (z - 0.014, z + 0.014), 'steel_d', 0.003)
        tube(r, "Ring", 0.033, 0.216, (z - 0.01, z + 0.01), 'steel_d', 10)
    tube(r, "Scope", 0.0265, 0.216, (-0.13, 0.17), 'black', 10)
    tube(r, "Eyepiece", 0.034, 0.216, (-0.175, -0.105), 'black', 10)
    tube(r, "Bell", 0.028, 0.216, (0.14, 0.19), 'black', 10, 0.043)
    tube(r, "BellRim", 0.0435, 0.216, (0.183, 0.235), 'black', 10)
    tube(r, "Lens", 0.034, 0.216, (0.2, 0.24), 'Glass_lens', 10)
    tube(r, "LensBack", 0.025, 0.216, (-0.18, -0.15), 'Glass_lens', 10)
    cyl("Turret", 0.014, 0.05, (0, 0.248, 0.025), m('steel_d'), r, 8)
    cyl("TurretSide", 0.013, 0.045, (0.032, 0.216, 0.025), m('steel_d'), r, 8, rot=SIDE)
    # bipod
    bx(r, "BipodHead", 0.04, (0.04, 0.074), (0.395, 0.44), 'steel_d', 0.005)
    for sx in (-1, 1):
        seg("Leg", (sx * 0.012, 0.055, 0.418), (sx * 0.075, -0.095, 0.45), 0.013, 0.013, m('steel'), r)
        seg("LegFoot", (sx * 0.066, -0.0736, 0.4454), (sx * 0.09, -0.131, 0.4577), 0.021, 0.021, m('rubber'), r)
    pins(r, 0.048, [(0.05, -0.09), (0.05, 0.03)])
    return r


def harvester_lmg():
    r = lp.empty("harvester_lmg")
    bx(r, "Receiver", 0.076, (0.04, 0.138), (-0.14, 0.24), 'steel_g', 0.01)
    bx(r, "TopCover", 0.064, (0.13, 0.172), (-0.07, 0.225), 'steel_d', 0.01)
    bx(r, "Hinge", 0.07, (0.142, 0.158), (0.19, 0.208), 'steel_l', 0)
    port(r, 0.038, (0.07, 0.1), (0.04, 0.12))
    # heat shield over a heavy barrel
    tube(r, "Barrel", 0.0215, 0.1, (0.22, 0.76), 'steel_d', 10)
    bx(r, "Shield", 0.06, (0.096, 0.15), (0.23, 0.55), 'olive', 0.012)
    slots(r, 0.06, (0.117, 0.129), (0.245, 0.54), 6)
    for i in range(6):
        c = 0.27 + i * 0.049
        bx(r, "ShieldVent", 0.026, (0.14, 0.154), (c - 0.012, c + 0.012), 'black', 0)
    tube(r, "Gas", 0.0145, 0.062, (0.22, 0.6), 'steel', 8)
    bx(r, "GasBlock", 0.034, (0.05, 0.128), (0.575, 0.612), 'steel_g', 0.005)
    tube(r, "Flash", 0.023, 0.1, (0.745, 0.83), 'steel_g', 8, 0.031)
    muzzle(r, 0.1, 0.83, 0.018)
    # ammunition box on the left and the belt into the receiver
    bx(r, "AmmoBox", 0.092, (-0.115, 0.03), (0.09, 0.225), 'olive', 0.01, x=-0.045)
    bx(r, "BoxLid", 0.1, (0.016, 0.037), (0.082, 0.233), 'steel_d', 0.004, x=-0.045)
    bx(r, "BoxMark", 0.1, (-0.07, -0.05), (0.105, 0.21), 'yellow', 0, x=-0.045)
    bx(r, "BoxHook", 0.03, (0.02, 0.05), (0.12, 0.2), 'steel_d', 0, x=-0.018)
    seg("Belt", (-0.069, 0.02, 0.15), (-0.041, 0.122, 0.15), 0.012, 0.03, m('steel_d'), r)
    for i in range(4):
        x, y = -0.068 + i * 0.0062, 0.047 + i * 0.023
        cyl("Round", 0.0095, 0.07, (x, y, 0.152), m('brass'), r, 6, rot=FWD)
        cyl("RoundTip", 0.0075, 0.034, (x, y, 0.2), m('steel_l'), r, 6, 0.002, rot=FWD)
    grip(r, 'polymer', 'rubber', 0.055, 0.17, 0.026)
    guard(r, 0.045, (0.0, 0.075), -0.018)
    # carry handle
    pipe("Handle", [(0, 0.14, 0.33), (0.0, 0.215, 0.32), (0.0, 0.215, 0.2), (0.0, 0.165, 0.185)], 0.009, m('steel_d'), r, 5)
    tube(r, "HandleGrip", 0.0155, 0.215, (0.215, 0.305), 'leather', 8)
    # bipod, folded back under the barrel
    bx(r, "BipodHead", 0.05, (0.03, 0.07), (0.535, 0.57), 'steel_d', 0.005)
    for sx in (-1, 1):
        seg("Leg", (sx * 0.02, 0.045, 0.553), (sx * 0.036, 0.022, 0.31), 0.012, 0.014, m('steel'), r)
        seg("LegFoot", (sx * 0.0345, 0.0242, 0.333), (sx * 0.038, 0.0191, 0.278), 0.02, 0.022, m('rubber'), r)
    prism("Stock", [(-0.12, 0.128), (-0.4, 0.128), (-0.4, -0.04), (-0.36, -0.04), (-0.27, 0.03), (-0.12, 0.055)], 0.029, (0, 0, 0), m('polymer'), r, 0.01)
    bx(r, "StockBand", 0.066, (0.032, 0.134), (-0.205, -0.18), 'olive', 0)
    bx(r, "Butt", 0.068, (-0.05, 0.138), (-0.42, -0.39), 'rubber', 0.007)
    bx(r, "RearSight", 0.034, (0.166, 0.192), (-0.045, -0.03), 'black', 0)
    bx(r, "FrontSight", 0.009, (0.12, 0.19), (0.587, 0.6), 'black', 0)
    pins(r, 0.076, [(0.068, -0.1), (0.072, 0.0)])
    return r


GUNS = [service_pistol, machine_pistol, pipe_smg, drumbeat_smg, pump_shotgun, breacher, scrap_crossbow, burst_carbine, lever_rifle,
        battle_rifle, longshot, harvester_lmg]
PAINTED = ("service_pistol", "burst_carbine", "pump_shotgun", "breacher", "scrap_crossbow", "longshot")
# build() and icon() of the gear script treat these as weapons (MuzzlePoint, camera)
gear.WEAPONS.extend(GUNS)


def check(fn):
    """Coplanar faces and floating parts, before the parts are joined."""
    lp.reset()
    root = fn()
    parts = [o for o in root.children_recursive if o.type == 'MESH']
    bad = coplanar(parts)
    loose = floating(parts)
    for b in bad:
        print("   COPLANAR", fn.__name__, *b)
    if loose:
        print("   FLOATING", fn.__name__, loose)
    return len(bad) + len(loose)


def sheet(todo, folder):
    """Every gun from the right, the left, above at an angle (as in the game) and from below, on one row."""
    size = (560, 330)
    views = [Vector((-1, -0.05, 0.12)), Vector((1, -0.05, 0.12)), Vector((-0.75, -0.75, 0.75)), Vector((0.7, 0.45, -0.5))]
    os.makedirs(folder, exist_ok=True)
    for fn in todo:
        lp.reset()
        if isinstance(fn, str):
            root, _ = gear.load_fbx(os.path.join(gear.ITEMS, fn + ".fbx"))
            name = fn
        else:
            root, name = gear.build(fn), fn.__name__
        sc = bpy.context.scene
        sc.render.engine = 'BLENDER_WORKBENCH'
        sc.render.resolution_x, sc.render.resolution_y = size
        sc.render.film_transparent = False
        sc.view_settings.view_transform = 'Standard'
        sc.world = sc.world or bpy.data.worlds.new("W")
        sc.world.color = (0.3, 0.32, 0.35)
        sh = sc.display.shading
        sh.light, sh.color_type, sh.background_type = 'STUDIO', 'MATERIAL', 'WORLD'
        sh.show_cavity, sh.cavity_type = True, 'BOTH'
        sc.display.render_aa = '16'
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ v.co for o in [root] + list(root.children_recursive) if o.type == 'MESH' for v in o.data.vertices]
        for i, d in enumerate(views):
            q = (-d).normalized().to_track_quat('-Z', 'Y').to_matrix()
            loc = [q.transposed() @ p for p in pts]
            lo = [min(p[k] for p in loc) for k in range(3)]
            hi = [max(p[k] for p in loc) for k in range(3)]
            cd = bpy.data.cameras.new("Cam")
            cd.type = 'ORTHO'
            cam = bpy.data.objects.new("Cam", cd)
            sc.collection.objects.link(cam)
            sc.camera = cam
            cam.rotation_euler = q.to_euler()
            cam.location = q @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] + 2))
            cd.ortho_scale = max(hi[0] - lo[0], (hi[1] - lo[1]) * size[0] / size[1]) * 1.08
            sc.render.filepath = os.path.join(folder, f"{name}_{i}.png")
            bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else None
    todo = [g for g in GUNS if only is None or g.__name__ in only]
    if "--icons" in argv:
        for fn in todo:
            if fn.__name__ not in PAINTED:
                gear.icon(fn)
        return
    if "--sheet" in argv:
        old = [i for i in (only or ["rivet_cannon"]) if i not in [g.__name__ for g in GUNS]]
        sheet(todo + old, argv[argv.index("--sheet") + 1])
        return
    bad = 0
    for fn in todo:
        problems = check(fn)
        lp.reset()
        root = gear.build(fn)
        t = contract.tris(root)
        info = contract.measure(root)
        bad += problems + (t > BUDGET)
        print("OK  " if not problems and t <= BUDGET else "BAD ", fn.__name__, "tris", t, "size", info["size"],
              "muzzle", [round(c, 3) for c in next(o for o in root.children if o.name.startswith("MuzzlePoint")).location])
        if "--no-export" not in argv:
            lp.export_fbx(os.path.join(gear.ITEMS, fn.__name__ + ".fbx"), [root])
    print("weapons2 done", len(todo), "guns,", bad, "problems")


if __name__ == "__main__":
    main()
