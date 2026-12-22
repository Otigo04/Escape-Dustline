"""The Powderman of Kestrel Quarry (Anton Rieker): body, plunger box, ear cups, powder barrel, sticks, keg, horn and his
trophy. Headless:

    blender -b --factory-startup --python tools/blender/powderman/make_powderman.py -- [export] [check] [icon]

Same style, helpers and export as the Poacher (../poacher/make_poacher.py). Unity axes (x right, y up, z front).
Powderman_Body       his own body in the rest pose of Character.fbx, one empty per bone ("Pivot_LegL"), put on by
                     Scripts/Enemies/Quarry/PowdermanOutfit.cs
Acc_PowdermanBox     the plunger box, held by its rod like a mallet: grip in the origin, box along +z, "MuzzlePoint"
Acc_PowdermanMuffs   ear cups, origin = head bone
Acc_PowdermanBarrel  powder barrel, origin = its middle, at BARREL_AT from the chest bone; the fuse goes in at BUNG
Acc_PowdermanStick   three sticks in one hand, origin = their middle, upright
Acc_PowdermanKeg     the keg he rolls, origin = its middle, axis along x
Acc_PowdermanHorn    signal horn: grip in the origin, the bell along +z
powderman_plunger    the trophy, with its icon
"""
import math
import os
import sys

import bpy
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "reaper"))
import make_industrial_gear as gear  # noqa: E402
import make_reaper as rp  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Quarry", "Enemies")
# dark leather and a blue work shirt against the pale stone, red dynamite, yellow ear cups
gear.PAL.update(pm_shirt="#3E5C78", pm_shirt_d="#2C4258", pm_shirt_l="#5B7B97", pm_leather="#6B4128", pm_leather_d="#442818", pm_leather_l="#8E5C3A",
                pm_pants="#3C3A38", pm_pants_d="#2A2827", pm_skin="#D2A07C", pm_skin_d="#AE7C5C", pm_nose="#C98468", pm_white="#EFEBE0", pm_white_d="#C9C4B6",
                pm_red="#B93A2B", pm_red_d="#7F261D", pm_paper="#E2CDA0", pm_yellow="#E8AE2C", pm_yellow_d="#B07F18", pm_dark="#1B1917", pm_iron="#474B50",
                pm_iron_l="#868D93", pm_brass="#C2913F", pm_brass_l="#E5C06C", pm_wood="#93603A", pm_wood_d="#63401F", pm_dust="#CFC6AE", pm_glove="#A67C4C",
                pm_glove_d="#7A5933")
# the middle of the barrel from the chest bone, and where the fuse goes in from the middle: PowdermanOutfit.BarrelAt, BungAt
BARREL_AT, BUNG = (0, 0.07, -0.375), (0, 0.29, 0)


# ---------------------------------------------------------------- the body

def apron(name, rows, parent, a0, a1, n, **k):
    return cloth(name, rows, ("pm_leather", "pm_leather_d"), parent, a0, a1, n, thick=0.020, **k)


def pelvis(r):
    tube("Hips", [(0.66, 0.196, 0.166, 0.010), (0.57, 0.186, 0.160), (0.49, 0.120, 0.100)], "pm_pants", r, 10)
    apron("Apron", [(0.675, 0.226, 0.222, 0.016), (0.600, 0.232, 0.226, 0.010), (0.510, 0.236, 0.222, 0.006)], r, -98, 98, 11, tear=0.006, seed=3)
    belt = ring("Belt", 0.232, 0.024, (0, 0.655, 0.012), m("pm_leather_d"), r, 'y', 14, 4)
    belt.scale = (1, 0.98, 1)
    box("Buckle", (0.086, 0.070, 0.022), (0, 0.655, 0.262), m("pm_brass"), r, 0.007)
    # a coil of wire on one side, tongs and a roll of tape on the other
    for i in range(3):
        ring("Wire", 0.062 - 0.003 * i, 0.011, (-0.266 - 0.009 * (i % 2), 0.575, 0.024 + 0.021 * i), m("pm_yellow" if i != 1 else "pm_yellow_d"), r, 'x', 10, 4)
    seg("WireLoop", (-0.246, 0.660, 0.046), (-0.264, 0.612, 0.046), 0.034, 0.020, m("pm_leather_d"), r)
    for z in (0.052, 0.092):
        seg("Tongs", (0.250, 0.640, 0.072), (0.274, 0.500, z), 0.018, 0.020, m("pm_iron_l"), r, 0.004)
    box("TongsLoop", (0.030, 0.052, 0.074), (0.258, 0.622, 0.072), m("pm_leather_d"), r, 0.006)
    # the watch of the shift, on its chain
    pipe("Chain", [(0.070, 0.650, 0.256), (0.110, 0.604, 0.240), (0.156, 0.640, 0.206)], 0.0055, m("pm_brass_l"), r, 4)


def spine(r):
    # the belly
    tube("Belly", [(0.835, 0.205, 0.168, 0.004), (0.765, 0.226, 0.204, 0.018), (0.695, 0.222, 0.204, 0.018), (0.61, 0.190, 0.168, 0.008)], "pm_shirt", r, 12)
    apron("Front", [(0.850, 0.216, 0.186, 0.012), (0.765, 0.242, 0.222, 0.018), (0.660, 0.230, 0.212, 0.018)], r, -76, 76, 9, seed=4)
    # a patch, and lime on it
    box("Patch", (0.088, 0.072, 0.014), (-0.098, 0.735, 0.2235), m("pm_leather_l"), r, 0.004, rot=(-4, -24, 8))


def stick(parent, at, k=1.0, turn=(0, 0, 0), label=True):
    cyl("Stick", 0.0215 * k, 0.150 * k, at, m("pm_red"), parent, 7, rot=turn)
    if label:
        cyl("Label", 0.0262 * k, 0.040 * k, at, m("pm_paper"), parent, 7, rot=turn)


def chest(r):
    tube("Ribs", [(0.985, 0.120, 0.096), (0.955, 0.236, 0.142), (0.875, 0.252, 0.172, 0.004), (0.775, 0.212, 0.176, 0.010)], "pm_shirt", r, 12)
    apron("Bib", [(0.945, 0.150, 0.166, 0.004), (0.880, 0.206, 0.190, 0.008), (0.800, 0.222, 0.196, 0.014)], r, -44, 44, 6, seed=5)
    cloth("Collar", [(1.034, 0.112, 0.112), (0.998, 0.140, 0.136), (0.966, 0.158, 0.148)], ("pm_shirt_l", "pm_shirt_d"), r, 26, 334, 10, thick=0.020)
    # a red neckerchief, a corner in front
    ring("Kerchief", 0.108, 0.024, (0, 1.012, 0.004), m("pm_red"), r, 'y', 10, 5)
    prism("Corner", [(0.108, 1.022), (0.162, 0.902), (0.148, 0.900), (0.092, 1.006)], 0.050, (0, 0, 0), m("pm_red_d"), r, 0)
    for sx in (-1, 1):
        # straps of the apron and of the barrel, over heavy shoulders
        pipe("Strap", [(sx * 0.128, 0.930, 0.190), (sx * 0.128, 0.994, 0.108), (sx * 0.126, 1.002, -0.020), (sx * 0.120, 0.950, -0.156)], 0.018, m("pm_leather_d"), r, 4)
        box("StrapClasp", (0.044, 0.036, 0.022), (sx * 0.128, 0.930, 0.196), m("pm_brass"), r, 0.004, rot=(-30, 0, 0))
        seg("Shoulder", (sx * 0.170, 0.918, 0), (sx * 0.330, 0.900, 0), 0.130, 0.140, m("pm_shirt"), r, 0.030)
    # the bandolier: from his left shoulder to the right hip, with a stick in every loop
    a, b = (-0.176, 0.930, 0.168), (0.186, 0.752, 0.222)
    n = 5
    mid = lambda t: tuple(a[k] + (b[k] - a[k]) * t + (0, 0, 0.030 * math.sin(math.pi * t))[k] for k in range(3))
    pipe("Bandolier", [(-0.220, 0.950, 0.040), mid(0.0), mid(0.25), mid(0.5), mid(0.75), mid(1.0), (0.226, 0.722, 0.120)], 0.027, m("pm_leather_d"), r, 4)
    for i in range(n):
        x, y, z = mid(0.10 + i * 0.20)
        turn = (-12, 8 - 4 * i, 26)
        stick(r, (x, y + 0.006, z + 0.042), 0.92, turn)
        cyl("Tip", 0.007, 0.040, (x - 0.034, y + 0.080, z + 0.0275), m("pm_paper"), r, 4, rot=turn)
    # the frame that carries the barrel
    for y, w in ((0.795, 0.250), (0.935, 0.250)):
        box("Frame", (w, 0.034, 0.030), (0, y, -0.186), m("pm_wood_d"), r, 0.005)
    for sx in (-1, 1):
        box("Post", (0.032, 0.300, 0.030), (sx * 0.106, 0.850, -0.180), m("pm_wood"), r, 0.005)
    box("Back", (0.170, 0.200, 0.040), (0, 0.865, -0.176), m("pm_leather"), r, 0.010)
    seg("Seat", (0, 0.655, -0.178), (0, 0.641, -0.400), 0.150, 0.026, m("pm_wood_d"), r, 0.005)
    seg("SeatArm", (0, 0.800, -0.176), (0, 0.640, -0.186), 0.110, 0.030, m("pm_wood_d"), r)


def head(r):
    tube("Skull", [(1.262, 0.062, 0.066, -0.008), (1.238, 0.118, 0.126, -0.004), (1.17, 0.146, 0.152), (1.095, 0.146, 0.150, 0.004), (1.03, 0.128, 0.134, 0.010), (0.990, 0.092, 0.098, 0.016)], "pm_skin", r, 12)
    tube("Neck", [(1.03, 0.092, 0.092), (0.950, 0.104, 0.102)], "pm_skin_d", r, 9)
    # what is left of his hair, all white, a wreath from ear to ear
    cloth("Hair", [(1.176, 0.152, 0.158), (1.120, 0.166, 0.172), (1.050, 0.156, 0.162)], ("pm_white", "pm_white_d"), r, 96, 264, 9, tear=0.020, thick=0.026, seed=4)
    for sx in (-1, 1):
        box("Socket", (0.066, 0.036, 0.030), (sx * 0.056, 1.118, 0.139), m("pm_skin_d"), r, 0.010, rot=(0, sx * 18, 0))
        box("Eye", (0.028, 0.024, 0.016), (sx * 0.054, 1.115, 0.152), m("pm_dark"), r, 0.004, rot=(0, sx * 18, 0))
        # bushes of eyebrows, pulled together
        seg("Brow", (sx * 0.014, 1.143, 0.166), (sx * 0.098, 1.166, 0.136), 0.034, 0.036, m("pm_white"), r, 0.010)
        seg("BrowEnd", (sx * 0.090, 1.164, 0.140), (sx * 0.126, 1.144, 0.116), 0.026, 0.026, m("pm_white_d"), r)
        box("Cheek", (0.064, 0.044, 0.040), (sx * 0.084, 1.076, 0.128), m("pm_nose"), r, 0.014, rot=(10, sx * 30, 0))
        # the moustache: as wide as his face, and it goes up at the ends
        seg("Moustache", (sx * 0.002, 1.058, 0.178), (sx * 0.074, 1.034, 0.170), 0.056, 0.050, m("pm_white"), r, 0.014)
        seg("MoustacheMid", (sx * 0.064, 1.036, 0.170), (sx * 0.136, 1.028, 0.134), 0.046, 0.044, m("pm_white"), r, 0.012)
        seg("MoustacheEnd", (sx * 0.130, 1.026, 0.136), (sx * 0.182, 1.062, 0.112), 0.030, 0.030, m("pm_white_d"), r, 0.008)
    bev.blob("Nose", (0.031, 0.030, 0.034), (0, 1.086, 0.176), [m("pm_nose")], r, seed=2, jit=0.06, subdiv=1)
    box("Chin", (0.080, 0.048, 0.050), (0, 0.997, 0.122), m("pm_skin"), r, 0.016)
    box("Lip", (0.052, 0.012, 0.022), (0, 1.028, 0.150), m("pm_red_d"), r, 0.003)


def arm(r, s):
    x = s * 0.314
    tube("Sleeve", [(0.958, 0.050, 0.056), (0.925, 0.094, 0.100), (0.82, 0.088, 0.092), (0.69, 0.070, 0.074)], "pm_shirt", r, 9, x + s * 0.010)


def elbow(r, s):
    x = s * 0.329
    # sleeves rolled up, forearms like legs
    cloth("Rolled", [(0.726, 0.078, 0.082), (0.690, 0.090, 0.094), (0.648, 0.084, 0.088)], ("pm_shirt_l", "pm_shirt_d"), r, n=9, cx=x, thick=0.020, seed=6)
    tube("Forearm", [(0.700, 0.066, 0.070), (0.64, 0.070, 0.072), (0.560, 0.052, 0.054)], "pm_skin", r, 8, x)
    # an old burn, wrapped
    cloth("Glove", [(0.606, 0.062, 0.064), (0.572, 0.070, 0.074), (0.536, 0.060, 0.062)], ("pm_glove", "pm_glove_d"), r, n=9, cx=x, thick=0.018, seed=7)


def hand(r, s):
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.562, 0.006), (x, 0.505, z - 0.012), 0.066, 0.056, m("pm_glove"), r)
    box("Palm", (0.066, 0.100, 0.046), (x, 0.494, z - 0.038), m("pm_glove_d"), r, 0.012)
    for i in range(4):
        cyl("Finger", 0.049 - 0.002 * abs(i - 1), 0.0225, (x, 0.4575 + i * 0.0245, z), m("pm_glove" if i % 2 else "pm_glove_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.034, 0.536, z - 0.03), (x - s * 0.042, 0.522, z + 0.038), 0.025, 0.025, m("pm_glove"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.560, 0.090, 0.100), (0.42, 0.086, 0.092), (0.295, 0.068, 0.072)], "pm_pants", r, 8, x)
    # the apron is slit in the middle: each leg takes its half along
    apron("Half", [(0.548, 0.118, 0.212, 0.006), (0.430, 0.128, 0.186), (0.290, 0.136, 0.176, 0.004)], r, -58, 96, 7, cx=x, tear=0.018, seed=11 + s, flip=s < 0)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.335, 0.070, 0.074), (0.20, 0.068, 0.072), (0.105, 0.080, 0.086)], "pm_pants", r, 8, x)
    cloth("Spat", [(0.196, 0.076, 0.082), (0.150, 0.092, 0.100), (0.098, 0.098, 0.108)], ("pm_leather_l", "pm_leather_d"), r, n=9, cx=x, tear=0.008, thick=0.016, seed=21 + s)
    ring("SpatStrap", 0.0925, 0.009, (x, 0.166, 0.002), m("pm_leather_d"), r, 'y', 9, 4)
    # lime dust up to the knees
    box("KneePatch", (0.074, 0.090, 0.022), (x, 0.284, 0.066), m("pm_dust"), r, 0.008)


def Powderman_Body():
    root = lp.empty("Powderman_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


# ---------------------------------------------------------------- what he carries

def plunger(r, y0=0.0, k=1.0, out=0.0):
    """The box upright on y0; the rod and its T come out of the top. Returns the height of the T."""
    P = lambda x, y, z: (x * k, y0 + y * k, z * k)
    B = lambda *s: tuple(v * k for v in s)
    box("Box", B(0.230, 0.250, 0.180), P(0, 0.135, 0), m("pm_red"), r, 0.010 * k)
    for y in (0.022, 0.248):
        box("Rim", B(0.250, 0.036, 0.200), P(0, y, 0), m("pm_wood_d"), r, 0.006 * k)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Corner", B(0.030, 0.200, 0.030), P(sx * 0.110, 0.135, sz * 0.085), m("pm_brass"), r, 0.004 * k)
        cyl("Terminal", 0.016 * k, 0.040 * k, P(sx * 0.075, 0.282, 0.050), m("pm_brass_l"), r, 6)
    # a white plate with the sign of a blast on both faces
    for sz in (-1, 1):
        box("Plate", B(0.130, 0.110, 0.010), P(0, 0.135, sz * 0.0925), m("pm_white"), r, 0)
        for i in range(4):
            box("Star", B(0.080, 0.020, 0.008), P(0, 0.135, sz * (0.0975 + 0.0025 * i)), m("pm_dark"), r, 0, rot=(0, 0, 45 * i))
    cyl("Socket", 0.032 * k, 0.040 * k, P(0, 0.274, 0), m("pm_iron"), r, 8)
    top = 0.440 + out
    cyl("Rod", 0.0155 * k, (top - 0.270) * k, P(0, (top + 0.270) / 2, 0), m("pm_iron_l"), r, 7)
    cyl("Tee", 0.021 * k, 0.230 * k, P(0, top, 0), m("pm_wood"), r, 7, rot=SIDE)
    for sx in (-1, 1):
        cyl("TeeEnd", 0.026 * k, 0.028 * k, P(sx * 0.108, top, 0), m("pm_brass"), r, 7, rot=SIDE)
    return y0 + top * k


def Acc_PowdermanBox():
    r = lp.empty("Acc_PowdermanBox")
    p = lp.empty("Pad", (0, 0, 0), r)
    plunger(p, 0.0, 1.0, 0.06)
    # the fist is round the rod, right under the T; the box points along +z
    p.rotation_euler = bev.conv((90, 0, 0))
    p.location = U(0, 0, 0)
    bpy.context.view_layer.update()
    # the T is now at z = -/+0.5: moved so that the grip sits 0.07 below it
    zs = [(o.matrix_world @ v.co) for o in p.children for v in o.data.vertices]
    side = 1 if abs(max(-q.y for q in zs)) > abs(min(-q.y for q in zs)) else -1
    if side > 0:
        p.rotation_euler = bev.conv((-90, 0, 0))
    p.location = U(0, 0, 0.430)
    lp.empty("MuzzlePoint", U(0, 0, 0.440), r)
    return r


def Acc_PowdermanMuffs():
    """Ear cups for somebody whose ears are gone since that morning. Loud yellow, scratched, wide."""
    r = lp.empty("Acc_PowdermanMuffs")
    H = 0.995
    for sx in (-1, 1):
        cyl("Cushion", 0.066, 0.030, (sx * 0.160, 1.110 - H, 0.000), m("pm_dark"), r, 10, rot=SIDE)
        cyl("Cup", 0.072, 0.052, (sx * 0.198, 1.110 - H, 0.000), m("pm_yellow"), r, 10, 0.058, bevel=0.008, rot=(0, 0, sx * -90))
        cyl("Cap", 0.034, 0.012, (sx * 0.226, 1.110 - H, 0.000), m("pm_yellow_d"), r, 8, rot=SIDE)
        box("Fork", (0.014, 0.080, 0.026), (sx * 0.205, 1.182 - H, 0), m("pm_iron_l"), r, 0.003, rot=(0, 0, sx * 6))
    pts = []
    for i in range(9):
        a = math.radians(-78 + 156 * i / 8)
        pts.append((0.206 * math.sin(a), 1.172 - H + 0.128 * math.cos(a), -0.004))
    pipe("Band", pts, 0.0165, m("pm_dark"), r, 5)
    return r


def cask(r, R, h, axis, wood, bands):
    """A barrel around the origin; axis 'y' or 'x'."""
    p = lp.empty("Pad", (0, 0, 0), r)
    tube("Staves", [(h / 2, R * 0.80, R * 0.80), (h * 0.27, R * 0.96, R * 0.96), (0, R, R), (-h * 0.27, R * 0.96, R * 0.96), (-h / 2, R * 0.80, R * 0.80)], wood, p, 12)
    for y, k in ((h * 0.41, 0.875), (h * 0.19, 0.985), (-h * 0.19, 0.985), (-h * 0.41, 0.875)):
        cyl("Hoop", R * k + 0.010, 0.030, (0, y, 0), m("pm_iron"), p, 12)
    for sy in (-1, 1):
        cyl("Lid", R * 0.68, 0.012, (0, sy * (h / 2 + 0.002), 0), m("pm_wood_d"), p, 12)
    if bands:
        cyl("Paint", R + 0.0045, h * 0.24, (0, 0, 0), m("pm_red"), p, 12)
    if axis == 'x':
        p.rotation_euler = bev.conv(SIDE)
    return p


def Acc_PowdermanBarrel():
    r = lp.empty("Acc_PowdermanBarrel")
    p = cask(r, 0.172, 0.440, 'y', "pm_wood", True)
    # the sign of a blast on its back: where to shoot
    cyl("Sign", 0.056, 0.012, (0, 0, -0.176), m("pm_white"), p, 10, rot=FWD)
    for i in range(3):
        box("Star", (0.084, 0.020, 0.010), (0, 0, -0.1795 - 0.0025 * i), m("pm_dark"), p, 0, rot=(0, 0, 60 * i + 30))
    cyl("Bung", 0.034, 0.036, (0, 0.236, 0), m("pm_brass"), p, 8)
    pipe("Fuse", [(0, 0.240, 0), (0.012, 0.268, -0.006), (0.0, BUNG[1], 0.0)], 0.010, m("pm_paper"), p, 5)
    return r


def Acc_PowdermanStick():
    r = lp.empty("Acc_PowdermanStick")
    for i in range(3):
        a = math.radians(90 + 120 * i)
        x, z = 0.027 * math.cos(a), 0.027 * math.sin(a)
        cyl("Stick", 0.0245, 0.230, (x, 0.0, z), m("pm_red"), r, 7)
        cyl("End", 0.018, 0.012, (x, 0.118, z), m("pm_paper"), r, 6)
    for y in (-0.062, 0.062):
        cyl("Tie", 0.0545, 0.030, (0, y, 0), m("pm_dark"), r, 9)
    pipe("Fuse", [(0, 0.105, 0.0), (0.006, 0.150, 0.0), (0.034, 0.182, 0.006), (0.044, 0.216, 0.004)], 0.007, m("pm_paper"), r, 4)
    return r


def Acc_PowdermanKeg():
    r = lp.empty("Acc_PowdermanKeg")
    p = cask(r, 0.225, 0.420, 'x', "pm_wood", True)
    for i in range(2):
        a = math.radians(180 * i)
        cyl("Sign", 0.050, 0.012, (0.228 * math.sin(a), 0, 0.228 * math.cos(a)), m("pm_white"), p, 8, rot=FWD)
    pipe("Fuse", [(0.05, 0.200, 0.036), (0.05, 0.246, 0.03), (0.082, 0.266, 0.03)], 0.010, m("pm_paper"), p, 4)
    return r


def Acc_PowdermanHorn():
    r = lp.empty("Acc_PowdermanHorn")
    cyl("Tube", 0.017, 0.190, (0, 0, 0.0), m("pm_brass"), r, 8, 0.024, rot=FWD)
    cyl("Throat", 0.024, 0.120, (0, 0, 0.150), m("pm_brass_l"), r, 10, 0.050, rot=FWD)
    cyl("Bell", 0.050, 0.060, (0, 0, 0.232), m("pm_brass"), r, 10, 0.096, rot=FWD)
    ring("Lip", 0.093, 0.010, (0, 0, 0.262), m("pm_brass_l"), r, 'z', 10, 4)
    cyl("Mouth", 0.026, 0.026, (0, 0, -0.106), m("pm_dark"), r, 8, rot=FWD)
    for z in (-0.056, 0.064):
        cyl("Wrap", 0.0275, 0.026, (0, 0, z), m("pm_red"), r, 8, rot=FWD)
    return r


def powderman_plunger():
    """The trophy: his box, the T pulled up, and a last coil of wire."""
    r = lp.empty("powderman_plunger")
    plunger(r, 0.0, 1.0, 0.09)
    ring("Coil", 0.060, 0.012, (0.135, 0.070, 0.132), m("pm_yellow"), r, 'z', 12, 4)
    ring("Coil2", 0.0585, 0.012, (0.134, 0.070, 0.148), m("pm_yellow_d"), r, 'z', 12, 4)
    pipe("Wire", [(0.075, 0.306, 0.050), (0.116, 0.330, 0.092), (0.176, 0.250, 0.132), (0.190, 0.090, 0.134)], 0.008, m("pm_yellow"), r, 5)
    pipe("Wire2", [(-0.075, 0.306, 0.050), (-0.112, 0.320, 0.086), (-0.150, 0.220, 0.122), (-0.090, 0.012, 0.150), (0.090, 0.012, 0.160)], 0.008, m("pm_dark"), r, 5)
    return r


MODELS = [Powderman_Body, Acc_PowdermanBox, Acc_PowdermanMuffs, Acc_PowdermanBarrel, Acc_PowdermanStick, Acc_PowdermanKeg, Acc_PowdermanHorn, powderman_plunger]
BUDGET = dict(Powderman_Body=7100, Acc_PowdermanBox=900, Acc_PowdermanMuffs=500, Acc_PowdermanBarrel=700, Acc_PowdermanStick=400, Acc_PowdermanKeg=600,
              Acc_PowdermanHorn=500, powderman_plunger=1300)


def build(fn):
    root = fn()
    if fn is Powderman_Body:
        rp.pivots(root)
        return root
    for g in [c for c in root.children if c.name.startswith("Pad")]:
        bpy.context.view_layer.update()
        for o in list(g.children):
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
        bpy.data.objects.remove(g, do_unlink=True)
    gear.join(root)
    if fn is powderman_plunger:
        mesh = next(o for o in root.children if o.type == 'MESH')
        mesh.data.transform(Matrix.Translation((0, 0, -min(v.co.z for v in mesh.data.vertices))))
    return root


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    bad = 0
    if "check" in argv:
        for fn in MODELS:
            lp.reset()
            root = fn()
            bpy.context.view_layer.update()
            parts = [o for o in root.children_recursive if o.type == 'MESH']
            found, loose = coplanar(parts), floating(parts)
            bad += len(found)
            print("COPLANAR", fn.__name__, len(found), found[:12], "FLOATING", loose)
    if "export" in argv:
        os.makedirs(ENEMIES, exist_ok=True)
        for fn in MODELS:
            lp.reset()
            root = build(fn)
            t = contract.tris(root)
            print("OK  " if t <= BUDGET[fn.__name__] else "OVER", fn.__name__, t, "triangles", contract.measure(root)["size"])
            lp.export_fbx(os.path.join(ENEMIES, fn.__name__ + ".fbx"), [root])
    if "icon" in argv:
        # into the folder of all icons: EconomyContent finds it by the id of the item
        gear.build = build
        gear.icon(powderman_plunger)
    print("powderman done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
