"""The Lampman of Hollow Mine (Osric Hale): body, machine gun, the great lamp, a stone of Eternal Death and his trophy.
Headless:

    blender -b --factory-startup --python tools/blender/lampman/make_lampman.py -- [export] [check] [icon] [face] [look=folder]

Same style, helpers and export as the Powderman (../powderman/make_powderman.py). Unity axes (x right, y up, z front).
Lampman_Body       his own body in the rest pose of Character.fbx, one empty per bone ("Pivot_LegL"), boots included, put on
                   by Scripts/Enemies/Mine/LampmanOutfit.cs. The eyes glow and are made there.
Acc_LampmanGun     the machine gun: grip in the origin, barrel along +z, "MuzzlePoint"
Acc_LampmanLamp    riveted iron box over the left fist: grip in the origin, the glass at LENS looks along +z
Acc_LampmanStone   stands in for Mine_EternalStone.fbx of the kit: 2.6 x 2.6 x 2.8 m, origin on the ground
lampman_lantern    the trophy, with its icon
face: Resources/Icons/boss_lampman.png; look: pictures to judge him by, posed, from the front and from the camera of the game
"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "reaper"))
import make_industrial_gear as gear  # noqa: E402
import make_reaper as rp  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

MODELS_DIR = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models")
ENEMIES = os.path.join(MODELS_DIR, "Mine", "Enemies")
gear.PAL.update(la_robe="#7E2020", la_robe_d="#4A1214", la_robe_l="#9A2E28", la_hem="#DB6B2A", la_hem_d="#A84A1C", la_cape="#54392A", la_cape_d="#2B1C15",
                la_cape_l="#6E4C36", la_leather="#4A2F20", la_leather_d="#2E1C13", la_brass="#C99A3B", la_brass_l="#EBC268", la_iron="#24262A", la_iron_l="#454A50",
                la_steel="#868D93", la_skin="#D8B48A", la_skin_d="#B28C66", la_mask="#4B4340", la_mask_d="#2A2524", la_tooth="#EFE3C4", la_void="#0D0A0B",
                la_boot="#33251D", la_boot_l="#54402F", la_wrap="#A89474", la_wrap_d="#7C6A52", la_glass="#FFB45A", la_rock="#5A4F58", la_rock_d="#3A323B", la_rock_l="#7A6D77")
rp.HEADS.update(FootL=(-0.12, 0.083, 0.0), FootR=(0.12, 0.083, 0.0), ToeL=(-0.12, 0.045, 0.10), ToeR=(0.12, 0.045, 0.10))
# the glass from the grip (LampmanOutfit.LensAt), the eyes from the head bone (LampmanOutfit.EyeAt)
LENS, EYE = (0, 0, 0.215), (0.050, 0.128, 0.158)


def robe(name, rows, parent, a0=0, a1=360, n=16, key=("la_robe", "la_robe_d"), **k):
    return cloth(name, rows, key, parent, a0, a1, n, thick=0.020, **k)


def tag(parent, at, k=1.0, turn=0, key="la_brass"):
    """A mine tag: a round of brass with a hole, on a short link."""
    x, y, z = at
    cyl("Tag", 0.026 * k, 0.010, (x, y - 0.034 * k, z), m(key), parent, 8, rot=(90, turn, 0))
    seg("Link", (x, y, z), (x, y - 0.012 * k, z), 0.008, 0.013, m("la_steel"), parent)


# ---------------------------------------------------------------- the body

def pelvis(r):
    tube("Hips", [(0.66, 0.240, 0.215, 0.012), (0.56, 0.230, 0.205), (0.47, 0.150, 0.130)], "la_robe_d", r, 12)
    # the robe goes out like a bell, with a broad burnt hem
    robe("Skirt", [(0.665, 0.306, 0.300, 0.028), (0.560, 0.328, 0.324, 0.022), (0.440, 0.344, 0.336, 0.016), (0.335, 0.352, 0.342, 0.012)], r, n=18, tear=0.006, seed=2)
    robe("Hem", [(0.372, 0.362, 0.354, 0.012), (0.318, 0.370, 0.360, 0.012), (0.262, 0.374, 0.362, 0.012)], r, n=18, tear=0.030, seed=5, key=("la_hem", "la_hem_d"))
    # the two broad belts, a little askew, full of studs
    for y, rx, rz, tilt, s in ((0.690, 0.342, 0.342, 3, 0.022), (0.605, 0.344, 0.342, -5, 0.019)):
        b = cloth("Belt", [(y + 0.036, rx - 0.006, rz - 0.006, 0.020), (y - 0.036, rx + 0.002, rz + 0.002, 0.020)], ("la_leather", "la_leather_d"), r, 0, 360, 18, thick=0.026)
        t = math.tan(math.radians(tilt))
        for v in b.data.vertices:
            v.co.z += t * v.co.x
        for a in range(-150, 181, 30):
            q = math.radians(a)
            x = math.sin(q) * (rx + 0.004)
            cyl("Stud", s, 0.020, (x, y - t * x, math.cos(q) * (rz + 0.004) + 0.020), m("la_brass_l" if a % 60 else "la_steel"), r, 7, s * 0.6, rot=(90, a, 0))
    # tags of those he found: they hang in a bow under the lower belt
    for i in range(9):
        a = math.radians(-64 + 16 * i)
        tag(r, (math.sin(a) * 0.336, 0.560 - 0.030 * math.sin(math.pi * i / 8) + 0.02 * math.sin(a), math.cos(a) * 0.332 + 0.022), 1.15, -64 + 16 * i, "la_brass_l" if i % 3 else "la_brass")
    # a dead lamp at his right hip and the ledger at the left one
    x = 0.366
    cyl("LampFoot", 0.046, 0.030, (x, 0.470, 0.06), m("la_brass"), r, 8)
    cyl("LampGlass", 0.036, 0.078, (x, 0.520, 0.06), m("la_void"), r, 8)
    cyl("LampHead", 0.046, 0.034, (x, 0.572, 0.06), m("la_brass"), r, 8, 0.026)
    box("Ledger", (0.050, 0.130, 0.110), (-0.372, 0.520, 0.05), m("la_leather"), r, 0.008, rot=(0, 0, -6))
    box("Pages", (0.034, 0.114, 0.112), (-0.372, 0.520, 0.056), m("la_tooth"), r, 0, rot=(0, 0, -6))


def spine(r):
    # the belly
    tube("Belly", [(0.86, 0.250, 0.205, 0.006), (0.78, 0.312, 0.290, 0.034), (0.70, 0.322, 0.312, 0.040), (0.62, 0.280, 0.260, 0.020)], "la_robe", r, 14)


def chest(r):
    tube("Ribs", [(1.005, 0.130, 0.112), (0.965, 0.262, 0.172), (0.880, 0.284, 0.218, 0.006), (0.780, 0.268, 0.236, 0.016)], "la_robe", r, 14)
    # the edge of the robe runs across him from the left shoulder to the right hip
    band = [(-0.175, 0.985, 0.120), (-0.120, 0.930, 0.222), (-0.010, 0.850, 0.262), (0.110, 0.780, 0.292), (0.180, 0.735, 0.300)]
    for i in range(len(band) - 1):
        seg("Edge", band[i], band[i + 1], 0.020, 0.074, m("la_hem" if i % 2 else "la_hem"), r, 0.004)
    # the strap the other way round, with a buckle as big as a hand
    strap = [(0.190, 0.985, 0.110), (0.135, 0.925, 0.232), (0.020, 0.840, 0.288), (-0.100, 0.768, 0.322), (-0.190, 0.720, 0.304)]
    for i in range(len(strap) - 1):
        seg("Strap", strap[i], strap[i + 1], 0.024, 0.062, m("la_leather"), r, 0.005)
    q = (0.020, 0.840, 0.306)
    ring("Buckle", 0.050, 0.011, q, m("la_brass_l"), r, 'z', 4, 4)
    box("Pin", (0.012, 0.092, 0.012), (q[0], q[1], q[2] + 0.010), m("la_steel"), r, 0, rot=(0, 0, 52))
    # the cape over both shoulders, open in front
    cloth("Cape", [(1.030, 0.165, 0.160, -0.004), (0.995, 0.340, 0.230, -0.012), (0.940, 0.470, 0.290, -0.020), (0.830, 0.492, 0.320, -0.030), (0.690, 0.480, 0.335, -0.040)],
          ("la_cape", "la_cape_d"), r, 48, 312, 18, tear=0.050, thick=0.022, seed=7)
    cloth("CapeEdge", [(1.044, 0.182, 0.176, -0.004), (1.012, 0.350, 0.246, -0.010), (0.966, 0.440, 0.284, -0.014)], ("la_cape_l", "la_cape_d"), r, 30, 330, 16, tear=0.020, thick=0.020, seed=9)
    # the big tag that holds it: number one
    cyl("Clasp", 0.058, 0.024, (0, 0.944, 0.216), m("la_brass"), r, 12, rot=(74, 0, 0))
    cyl("ClaspIn", 0.041, 0.036, (0, 0.945, 0.219), m("la_brass_l"), r, 12, rot=(74, 0, 0))
    box("One", (0.012, 0.050, 0.014), (0, 0.950, 0.237), m("la_leather_d"), r, 0, rot=(-16, 0, 0))
    for sx in (-1, 1):
        seg("ClaspArm", (sx * 0.046, 0.950, 0.208), (sx * 0.170, 1.000, 0.120), 0.022, 0.036, m("la_leather_d"), r, 0.004)
    # the tag board on his back: the hooks of the forty-one, a lamp to each side
    box("Board", (0.380, 0.300, 0.030), (0, 0.900, -0.360), m("la_cape_l"), r, 0.008, rot=(-6, 0, 0))
    for y in (0.755, 1.045):
        box("Rail", (0.420, 0.034, 0.044), (0, y, -0.360 + (0.900 - y) * 0.105), m("la_leather_d"), r, 0.006, rot=(-6, 0, 0))
    rnd = random.Random(3)
    for row in range(3):
        for i in range(6):
            x, y = -0.150 + i * 0.060, 1.015 - row * 0.084
            z = -0.382 + (0.900 - y) * 0.105
            cyl("Hook", 0.006, 0.022, (x, y, z), m("la_steel"), r, 4, rot=FWD)
            if rnd.random() < 0.55:
                cyl("BoardTag", 0.021, 0.008, (x, y - 0.026, z - 0.008), m("la_brass_l" if rnd.random() < 0.5 else "la_brass"), r, 7, rot=FWD)
    for sx in (-1, 1):
        seg("Bracket", (sx * 0.200, 1.045, -0.372), (sx * 0.272, 1.075, -0.372), 0.018, 0.018, m("la_iron_l"), r)
        cyl("BackLampHead", 0.040, 0.030, (sx * 0.272, 1.044, -0.372), m("la_brass"), r, 8, 0.024)
        cyl("BackLampGlass", 0.031, 0.074, (sx * 0.272, 0.998, -0.372), m("la_glass" if sx < 0 else "la_void"), r, 8)
        cyl("BackLampFoot", 0.040, 0.026, (sx * 0.272, 0.955, -0.372), m("la_brass"), r, 8)
        seg("BoardStrap", (sx * 0.120, 1.030, -0.330), (sx * 0.120, 1.040, -0.120), 0.040, 0.016, m("la_leather_d"), r)


def head(r):
    tube("Neck", [(1.05, 0.110, 0.110), (0.950, 0.125, 0.120)], "la_void", r, 10)
    # a black hollow; the mask hangs in it
    tube("Hollow", [(1.285, 0.090, 0.090, -0.010), (1.225, 0.142, 0.140, -0.004), (1.120, 0.158, 0.150), (1.010, 0.140, 0.138)], "la_void", r, 12)
    # the hood: high, pulled forward over the brow, falls onto the shoulders
    hood = [(1.392, 0.020, 0.020, -0.075), (1.345, 0.085, 0.090, -0.050), (1.275, 0.150, 0.158, -0.014), (1.180, 0.190, 0.196, 0.000), (1.080, 0.200, 0.200, 0.000), (1.000, 0.232, 0.205, -0.010)]
    tube("HoodTop", [(1.400, 0.022, 0.022, -0.080), (1.350, 0.092, 0.110, -0.040), (1.296, 0.142, 0.158, -0.012), (1.250, 0.140, 0.140, -0.010)], "la_cape", r, 14)
    cloth("Hood", hood, ("la_cape", "la_cape_d"), r, 44, 316, 14, tear=0.010, thick=0.026, seed=4)
    # its brim: an arch over the eyes, down both sides
    arch = [(-0.158, 1.010, 0.140), (-0.176, 1.110, 0.166), (-0.150, 1.215, 0.186), (-0.082, 1.292, 0.186), (0, 1.322, 0.180), (0.082, 1.292, 0.186), (0.150, 1.215, 0.186), (0.176, 1.110, 0.166), (0.158, 1.010, 0.140)]
    pipe("Brim", arch, 0.032, m("la_cape_l"), r, 5)
    pipe("BrimBack", [(x * 0.92, y + 0.016, z - 0.062) for x, y, z in arch], 0.044, m("la_cape"), r, 5)
    # the mask: beaten iron, a brow, two round sockets with brass rims, a grin from ear to ear
    prism("Mask", [(0.070, 0.990), (0.140, 0.985), (0.166, 1.040), (0.166, 1.150), (0.140, 1.225), (0.070, 1.235)], 0.118, (0, 0, 0), m("la_mask"), r, 0.022)
    prism("Ridge", [(0.150, 1.080), (0.190, 1.078), (0.176, 1.200), (0.150, 1.205)], 0.016, (0, 0, 0), m("la_mask_d"), r, 0.004)
    for sx in (-1, 1):
        seg("Brow", (sx * 0.012, 1.150, 0.176), (sx * 0.112, 1.184, 0.150), 0.030, 0.030, m("la_mask_d"), r, 0.006)
        ring("Socket", 0.034, 0.009, (sx * EYE[0], 0.995 + EYE[1], 0.166), m("la_brass"), r, 'z', 10, 4)
        cyl("Eye", 0.028, 0.012, (sx * EYE[0], 0.995 + EYE[1], 0.164), m("la_glass"), r, 10, rot=FWD)
        for y in (1.020, 1.200):
            cyl("Rivet", 0.010, 0.012, (sx * 0.098, y, 0.146 if y > 1.1 else 0.152), m("la_steel"), r, 6, rot=FWD)
    prism("Mouth", [(0.140, 1.006), (0.176, 1.004), (0.178, 1.077), (0.140, 1.079)], 0.098, (0, 0, 0), m("la_void"), r, 0.004)
    # bared teeth, two rows, none like the next
    for row, (y, h) in enumerate(((1.056, 0.030), (1.027, 0.026))):
        for i in range(7):
            x = -0.078 + 0.026 * i
            up = 0.014 * (x / 0.078) ** 2
            box("Tooth", (0.0215, h - 0.004 * ((i + row) % 2), 0.020), (x, y + up, 0.183 - 0.22 * x * x), m("la_tooth"), r, 0.004)
    # a miner's candle on the hood: long gone out
    cyl("Candle", 0.018, 0.060, (0.050, 1.385, 0.080), m("la_tooth"), r, 7, 0.015)
    seg("CandleClip", (0.050, 1.335, 0.105), (0.050, 1.318, 0.170), 0.036, 0.014, m("la_brass"), r)


def arm(r, s):
    x = s * 0.318
    tube("Upper", [(0.985, 0.060, 0.070), (0.945, 0.112, 0.120), (0.82, 0.104, 0.110), (0.68, 0.082, 0.088)], "la_skin", r, 10, x + s * 0.012)
    tube("Shoulder", [(1.012, 0.070, 0.080), (0.962, 0.130, 0.136), (0.880, 0.134, 0.140), (0.820, 0.130, 0.136)], "la_robe", r, 10, x + s * 0.012)
    cloth("Sleeve", [(0.850, 0.136, 0.144), (0.812, 0.138, 0.146), (0.785, 0.138, 0.146)], ("la_hem", "la_hem_d"), r, n=10, cx=x + s * 0.012, tear=0.014, thick=0.020, seed=3)


def elbow(r, s):
    x = s * 0.332
    tube("Forearm", [(0.720, 0.078, 0.084), (0.650, 0.088, 0.092), (0.550, 0.064, 0.066)], "la_skin", r, 9, x)
    # strips of cloth round it, and a leather cuff with studs
    for i, (y, k) in enumerate(((0.672, 0.094), (0.642, 0.0945))):
        cloth("Wrap", [(y + 0.017, k, k + 0.004), (y - 0.017, k - 0.002, k + 0.002)], ("la_wrap" if i else "la_wrap_d", "la_wrap_d"), r, n=9, cx=x, thick=0.018, seed=6 + i)
    cloth("Cuff", [(0.618, 0.092, 0.096), (0.540, 0.080, 0.084)], ("la_leather", "la_leather_d"), r, n=9, cx=x, thick=0.018)
    for a in range(0, 360, 60):
        q = math.radians(a)
        cyl("CuffStud", 0.013, 0.014, (x + math.sin(q) * 0.087, 0.578, math.cos(q) * 0.091), m("la_brass"), r, 6, rot=(90, a, 0))


def hand(r, s):
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.562, 0.006), (x, 0.505, z - 0.012), 0.080, 0.068, m("la_skin"), r)
    box("Palm", (0.082, 0.108, 0.054), (x, 0.493, z - 0.040), m("la_skin_d"), r, 0.014)
    for i in range(4):
        cyl("Finger", 0.056 - 0.002 * abs(i - 1), 0.0245, (x, 0.4545 + i * 0.0262, z), m("la_skin" if i % 2 else "la_skin_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.036, 0.540, z - 0.03), (x - s * 0.046, 0.524, z + 0.042), 0.030, 0.030, m("la_skin"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.560, 0.110, 0.120), (0.42, 0.102, 0.108), (0.290, 0.084, 0.090)], "la_boot_l", r, 9, x)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.335, 0.086, 0.092), (0.21, 0.080, 0.086), (0.105, 0.082, 0.088)], "la_boot_l", r, 9, x)
    for i, y in enumerate((0.262, 0.226)):
        cloth("LegWrap", [(y + 0.020, 0.096, 0.102), (y - 0.020, 0.094, 0.100)], ("la_wrap_d" if i else "la_wrap", "la_wrap_d"), r, n=9, cx=x, thick=0.014)
    cloth("Shaft", [(0.200, 0.094, 0.100), (0.150, 0.096, 0.104), (0.078, 0.090, 0.100)], ("la_boot", "la_boot"), r, n=10, cx=x, thick=0.018)
    ring("BootStrap", 0.100, 0.010, (x, 0.160, 0.002), m("la_leather_d"), r, 'y', 10, 4)
    box("BootBuckle", (0.034, 0.032, 0.014), (x, 0.160, 0.110), m("la_brass"), r, 0.004)


def foot(r, s):
    x = s * 0.125
    prism("Sole", [(-0.112, 0.002), (0.112, 0.002), (0.112, 0.036), (-0.112, 0.040)], 0.080, (x, 0, 0), m("la_iron"), r, 0.008)
    prism("Boot", [(-0.104, 0.034), (0.110, 0.030), (0.108, 0.098), (0.050, 0.140), (-0.080, 0.140), (-0.100, 0.100)], (0.074, 0.060, 0.030, 0.140), (x, 0, 0), m("la_boot"), r, 0.014)


def toe(r, s):
    x = s * 0.128
    prism("ToeSole", [(0.092, 0.003), (0.206, 0.008), (0.216, 0.026), (0.210, 0.040), (0.092, 0.037)], 0.076, (x, 0, 0), m("la_iron"), r, 0.008)
    prism("ToeCap", [(0.090, 0.032), (0.206, 0.034), (0.196, 0.068), (0.150, 0.092), (0.090, 0.098)], (0.072, 0.050, 0.030, 0.098), (x, 0, 0), m("la_iron_l"), r, 0.012)


def Lampman_Body():
    root = lp.empty("Lampman_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee), ("Foot", foot), ("Toe", toe))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


# ---------------------------------------------------------------- what he carries

def Acc_LampmanGun():
    """Built out of mine iron: a pump tube round the barrel, a drum, a pick handle for a stock."""
    r = lp.empty("Acc_LampmanGun")
    box("Grip", (0.040, 0.100, 0.050), (0, -0.018, 0), m("la_leather"), r, 0.008, rot=(12, 0, 0))
    box("Body", (0.084, 0.094, 0.300), (0, 0.070, 0.070), m("la_iron_l"), r, 0.010)
    box("Cover", (0.070, 0.030, 0.220), (0, 0.128, 0.060), m("la_iron"), r, 0.008)
    seg("Stock", (0, 0.068, -0.070), (0, 0.036, -0.260), 0.046, 0.060, m("la_cape_l"), r, 0.008)
    box("Butt", (0.056, 0.116, 0.034), (0, 0.030, -0.272), m("la_iron"), r, 0.008)
    cyl("Jacket", 0.043, 0.290, (0, 0.074, 0.362), m("la_iron"), r, 10, rot=FWD)
    for z in (0.250, 0.330, 0.410, 0.490):
        cyl("JacketRing", 0.050, 0.020, (0, 0.074, z), m("la_brass"), r, 10, rot=FWD)
    cyl("Barrel", 0.022, 0.150, (0, 0.074, 0.560), m("la_iron_l"), r, 8, rot=FWD)
    cyl("Mouth", 0.022, 0.050, (0, 0.074, 0.640), m("la_iron"), r, 8, 0.038, rot=FWD)
    cyl("Drum", 0.088, 0.074, (0, -0.012, 0.150), m("la_iron"), r, 12, rot=SIDE)
    cyl("DrumFace", 0.060, 0.090, (0, -0.012, 0.150), m("la_brass"), r, 12, rot=SIDE)
    cyl("DrumNut", 0.022, 0.102, (0, -0.012, 0.150), m("la_iron_l"), r, 6, rot=SIDE)
    pipe("Handle", [(0, 0.138, 0.150), (0, 0.196, 0.160), (0, 0.196, 0.250), (0, 0.116, 0.266)], 0.014, m("la_leather_d"), r, 5)
    for sx in (-1, 1):
        seg("Bipod", (sx * 0.020, 0.036, 0.470), (sx * 0.046, 0.012, 0.300), 0.014, 0.014, m("la_steel"), r)
    # a tag for every hundred rounds
    tag(r, (0.045, 0.040, 0.020), 0.9, 90, "la_brass_l")
    lp.empty("MuzzlePoint", U(0, 0.074, 0.675), r)
    return r


def Acc_LampmanLamp():
    """The great lamp: an iron box over the whole fist, plates and rivets, a round glass in front, a chimney on top."""
    r = lp.empty("Acc_LampmanLamp")
    box("Case", (0.250, 0.270, 0.300), (0, 0.010, 0.020), m("la_iron"), r, 0.018)
    for z in (-0.120, 0.160):
        box("Band", (0.272, 0.292, 0.040), (0, 0.010, z), m("la_iron_l"), r, 0.008)
        for sx in (-1, 1):
            for y in (-0.095, -0.025, 0.045, 0.115):
                cyl("Rivet", 0.015, 0.014, (sx * 0.139, y, z), m("la_steel"), r, 6, 0.010, rot=(0, 0, -90 * sx))
        for x in (-0.095, -0.032, 0.032, 0.095):
            cyl("RivetTop", 0.015, 0.014, (x, 0.161, z), m("la_steel"), r, 6, 0.010)
    # a door on the outer side
    box("Door", (0.016, 0.180, 0.150), (-0.127, 0.010, 0.020), m("la_iron_l"), r, 0.006)
    box("Latch", (0.022, 0.030, 0.050), (-0.138, 0.010, 0.070), m("la_brass"), r, 0.004)
    # the glass with its brass throat; a cross of iron over it
    cyl("Throat", 0.106, 0.050, (0, 0.010, 0.188), m("la_brass"), r, 14, 0.116, rot=FWD)
    cyl("Glass", 0.092, 0.020, (0, 0.010, 0.208), m("la_glass"), r, 14, rot=FWD)
    ring("Rim", 0.106, 0.013, (0, 0.010, 0.214), m("la_brass_l"), r, 'z', 14, 5)
    for a in (45, -45):
        box("Bar", (0.014, 0.206, 0.012), (0, 0.010, 0.229 + a * 0.00004), m("la_iron"), r, 0, rot=(0, 0, a))
    cyl("Chimney", 0.052, 0.060, (0, 0.170, 0.020), m("la_iron_l"), r, 9, 0.040)
    cyl("Cap", 0.066, 0.024, (0, 0.206, 0.020), m("la_brass"), r, 9, 0.030)
    # the back is open for the arm: a leather collar round the wrist
    ring("Collar", 0.082, 0.020, (0, 0.060, -0.140), m("la_leather"), r, 'z', 10, 5)
    for i in range(3):
        tag(r, (0.131, -0.118, -0.060 + 0.055 * i), 0.9, 90, "la_brass_l" if i % 2 else "la_brass")
    return r


def Acc_LampmanStone():
    r = lp.empty("Acc_LampmanStone")
    mats = [m("la_rock_d"), m("la_rock"), m("la_rock_l")]
    bev.blob("Slab", (1.16, 1.62, 0.92), (0, 1.22, 0), mats, r, seed=11, jit=0.10, subdiv=2, squash_below=-1.2)
    bev.blob("Left", (0.62, 0.80, 0.60), (-0.62, 0.46, 0.34), mats, r, seed=5, jit=0.14, subdiv=1)
    bev.blob("Right", (0.54, 0.62, 0.66), (0.70, 0.38, -0.30), mats, r, seed=8, jit=0.14, subdiv=1)
    bev.blob("Base", (1.22, 0.66, 1.10), (0, 0.24, 0), mats, r, seed=21, jit=0.10, subdiv=1, squash_below=-0.24)
    # strokes in fives, as he counts
    for g in range(3):
        for i in range(4):
            box("Stroke", (0.045, 0.300, 0.10), (-0.42 + g * 0.42 + i * 0.075, 1.66 - 0.10 * (g % 2), 0.78), m("la_tooth"), r, 0, rot=(-12, 0, 3 * (i - 1)))
        box("Cross", (0.36, 0.040, 0.10), (-0.31 + g * 0.42, 1.66 - 0.10 * (g % 2), 0.795), m("la_tooth"), r, 0, rot=(-12, 0, 24))
    return r


def lampman_lantern():
    """The trophy: his own lamp from before, small, with the tag number one."""
    r = lp.empty("lampman_lantern")
    cyl("Foot", 0.115, 0.050, (0, 0.025, 0), m("la_brass"), r, 12, 0.100)
    cyl("Tank", 0.092, 0.080, (0, 0.082, 0), m("la_iron_l"), r, 12)
    cyl("RingLow", 0.100, 0.022, (0, 0.130, 0), m("la_brass_l"), r, 12)
    cyl("Glass", 0.070, 0.166, (0, 0.215, 0), m("la_glass"), r, 12)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        cyl("Bar", 0.009, 0.160, (0.088 * math.cos(a), 0.215, 0.088 * math.sin(a)), m("la_brass"), r, 5)
    cyl("RingTop", 0.100, 0.022, (0, 0.300, 0), m("la_brass_l"), r, 12)
    cyl("Hood", 0.092, 0.080, (0, 0.342, 0), m("la_iron_l"), r, 12, 0.044)
    cyl("Cap", 0.050, 0.024, (0, 0.388, 0), m("la_brass"), r, 10)
    pipe("Bail", [(-0.082, 0.330, 0), (-0.100, 0.430, 0), (-0.050, 0.500, 0), (0.050, 0.500, 0), (0.100, 0.430, 0), (0.082, 0.330, 0)], 0.010, m("la_steel"), r, 5)
    cyl("Tag", 0.050, 0.012, (0.062, 0.110, 0.112), m("la_brass_l"), r, 10, rot=(80, 20, 0))
    box("One", (0.010, 0.050, 0.010), (0.064, 0.111, 0.121), m("la_leather_d"), r, 0, rot=(-10, 20, 0))
    return r


MODELS = [Lampman_Body, Acc_LampmanGun, Acc_LampmanLamp, Acc_LampmanStone, lampman_lantern]
BUDGET = dict(Lampman_Body=9500, Acc_LampmanGun=1500, Acc_LampmanLamp=1800, Acc_LampmanStone=1000, lampman_lantern=1000)


def build(fn):
    root = fn()
    if fn is Lampman_Body:
        rp.pivots(root)
        return root
    gear.join(root)
    return root


def picture(path, size, eye, at, span, clear=False):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.film_transparent = clear
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
    sc.view_settings.view_transform = 'Standard'
    sh = sc.display.shading
    sh.light, sh.color_type = 'STUDIO', 'MATERIAL'
    sh.show_specular_highlight, sh.show_shadows = False, False
    sh.show_cavity, sh.cavity_type = True, 'BOTH'
    sh.cavity_ridge_factor, sh.cavity_valley_factor = 1.4, 1.4
    if clear:
        sh.show_object_outline = True
        sh.object_outline_color = (0.03, 0.02, 0.02)
    sc.display.render_aa = '16'
    cam = bpy.data.objects.get("Look")
    if cam is None:
        cam = bpy.data.objects.new("Look", bpy.data.cameras.new("Look"))
        cam.data.type = 'ORTHO'
        sc.collection.objects.link(cam)
    sc.camera = cam
    at = Vector(U(*at))
    d = Vector(U(*eye)).normalized()
    cam.location = at + d * 12
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = span
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def outline(path, width=6):
    """The thick dark line round the heads of the bosses."""
    import numpy as np
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:]).reshape(h, w, 4)
    grown = px[..., 3].copy()
    for dy in range(-width, width + 1):
        for dx in range(-width, width + 1):
            if dx * dx + dy * dy <= width * width:
                grown = np.maximum(grown, np.roll(px[..., 3], (dy, dx), (0, 1)))
    a = px[..., 3:4]
    px[..., :3] = px[..., :3] * a + np.array((0.10, 0.07, 0.07)) * (1 - a)
    px[..., 3] = grown
    img.pixels = px.ravel().tolist()
    img.filepath_raw, img.file_format = path, 'PNG'
    img.save()


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    opts = dict(a.split("=", 1) for a in argv if "=" in a)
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
    if "look" in opts:
        lp.reset()
        Lampman_Body()
        for fn, at in ((Acc_LampmanGun, (0.338, 0.480, 0.012)), (Acc_LampmanLamp, (-0.338, 0.480, 0.012))):
            fn().location = U(*at)
        picture(os.path.join(opts["look"], "front.png"), (800, 900), (0.35, 0.18, 1), (0, 0.70, 0), 1.75)
        picture(os.path.join(opts["look"], "back.png"), (800, 900), (-0.7, 0.45, -1), (0, 0.70, 0), 1.75)
        lp.reset()
        for fn, at in ((Acc_LampmanStone, (0, 0, 0)), (lampman_lantern, (1.9, 0.3, 0)), (Acc_LampmanGun, (1.9, 1.3, 0)), (Acc_LampmanLamp, (1.9, 2.0, 0))):
            fn().location = U(*at)
        picture(os.path.join(opts["look"], "things.png"), (900, 800), (-0.7, 0.4, 1), (0.8, 1.2, 0), 4.2)
    if "face" in argv:
        lp.reset()
        # the workbench knows no glow
        gear.PAL.update(la_glass="#FFE27A", la_mask="#6A605C", la_robe="#A52B2B", la_cape="#6E4B37", la_cape_l="#8A6147")
        Lampman_Body()
        for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.parent and o.parent.name.startswith(("Pivot_Pelvis", "Pivot_Elbow", "Pivot_Hand", "Pivot_Leg", "Pivot_Knee", "Pivot_Foot", "Pivot_Toe", "Pivot_Spine", "Pivot_Arm"))]:
            bpy.data.objects.remove(o)
        for o in [o for o in bpy.data.objects if o.name.startswith(("Board", "Rail", "Hook", "BackLamp", "Bracket")) or o.name.split(".")[0] == "Cape"]:
            bpy.data.objects.remove(o)
        # a bigger head, as on a portrait
        top = next(o for o in bpy.data.objects if o.name == "Pivot_Head")
        top.scale, top.location = (1.4, 1.4, 1.4), U(0, -0.42, 0)
        path = os.path.join(gear.ROOT, "Assets", "_Project", "Resources", "Icons", "boss_lampman.png")
        picture(path, (512, 512), (0.16, 0.06, 1), (0, 1.110, 0), 0.98, True)
        outline(path)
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
        gear.icon(lampman_lantern)
    print("lampman done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
