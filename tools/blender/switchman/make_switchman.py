"""The Switchman of Tungelheim Depot (Konrad Ahlers): body, peaked cap, switch lever, signal lantern and his trophy. Headless:

    blender -b --factory-startup --python tools/blender/switchman/make_switchman.py -- [export] [check] [icon]

Same style, helpers and export as the Reaper (../reaper/make_reaper.py). Unity axes (x right, y up, z front).
Switchman_Body    his own thin body in the rest pose of Character.fbx, one empty per bone ("Pivot_LegL"), put on by
                  Scripts/Enemies/Depot/SwitchmanOutfit.cs
Acc_SwitchmanCap  origin = centre of the footprint, "Attach" = head bone
Acc_SwitchLever   grip in the origin, bar along +z, the toe that bites into the ground to +y, like a weapon
Acc_SignalLantern grip (the bail) in the origin, hangs down along -y, lens to +z. "Mesh" is the metal, "glow_red" and
                  "glow_green" are the glass: only one of them is shown (none: the lamp is out). "Light" = the flame
signal_lantern    the trophy, with its icon
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "reaper"))
import make_industrial_gear as gear  # noqa: E402
import make_reaper as rp  # noqa: E402  (cloth, tube, strip, pivots, the heads of the bones)
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import HEADS, cloth, tube  # noqa: E402
from kit2 import contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Depot", "Enemies")
# the colours of the map (design, section 1); the wool is a little lighter than the bottle green, the camera looks down on it
gear.PAL.update(sw_coat="#1F4A3D", sw_coat_d="#143029", sw_coat_l="#2C6452", sw_wine="#6B2230", sw_wine_d="#451520", sw_brass="#B98A3C",
                sw_brass_l="#D9AE5C", sw_cream="#D8CBAA", sw_cream_d="#A99B79", sw_soot="#2A2B2E", sw_iron="#4A5054", sw_iron_l="#7C858A",
                sw_red="#B23A2C", sw_skin="#BFA48C", sw_skin_d="#927A68", sw_grey="#A7A49B", sw_grey_d="#7B7871", sw_dark="#121314", sw_wood="#5E4230")
GLASS = dict(glow_red="#FF3B2E", glow_green="#3BE08A")


def glass(key):
    mt = lp.mat(key, GLASS[key], 0.35)
    bsdf = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Emission Color'].default_value = lp.hex_color(GLASS[key])
    bsdf.inputs['Emission Strength'].default_value = 1.0
    return mt


# ---------------------------------------------------------------- the body

COAT = ("sw_coat", "sw_wine_d")


def pelvis(r):
    tube("Hips", [(0.625, 0.098, 0.080), (0.56, 0.112, 0.092), (0.49, 0.092, 0.075)], "sw_soot", r)
    # the skirt of the coat, open in front
    cloth("Skirt", [(0.655, 0.134, 0.116), (0.60, 0.160, 0.142), (0.520, 0.216, 0.188)], COAT, r, 14, 346, 14, tear=0.0, thick=0.014)
    ring("Belt", 0.143, 0.017, (0, 0.638, 0), m("sw_wood"), r, 'y', 12, 4).scale = (1, 0.88, 1)
    box("Buckle", (0.056, 0.050, 0.018), (0, 0.638, 0.134), m("sw_brass"), r, 0.006)
    # the hook for the spare lantern (SwitchmanOutfit.Belt, SPARE in render_boss_anim.py)
    pipe("Hook", [(-0.095, 0.632, -0.100), (-0.120, 0.640, -0.170), (-0.150, 0.672, -0.232), (-0.150, 0.700, -0.226)], 0.009, m("sw_iron"), r, 4)
    # the pocket watch on its chain
    pipe("Chain", [(0.040, 0.640, 0.130), (0.072, 0.592, 0.143), (0.108, 0.612, 0.116)], 0.0055, m("sw_brass_l"), r, 4)
    cyl("Watch", 0.027, 0.014, (0.074, 0.570, 0.146), m("sw_brass"), r, 8, rot=(76, 24, 0))
    cyl("WatchFace", 0.019, 0.018, (0.074, 0.570, 0.1465), m("sw_cream"), r, 8, rot=(76, 24, 0))


def spine(r):
    tube("Waist", [(0.80, 0.146, 0.112), (0.70, 0.116, 0.096), (0.60, 0.124, 0.102)], "sw_coat", r, 10)
    # double breasted: two rows of brass, a wine red edge
    prism("Edge", [(0.088, 0.652), (0.110, 0.652), (0.123, 0.794), (0.101, 0.794)], 0.009, (-0.006, 0, 0), m("sw_wine"), r)
    for sx in (-1, 1):
        for i, y in enumerate((0.680, 0.732, 0.784)):
            cyl("Button", 0.0135, 0.014, (sx * (0.042 + 0.004 * i), y, 0.089 + i * 0.006), m("sw_brass_l"), r, 6, rot=(86, sx * 18, 0))


def chest(r):
    tube("Ribs", [(0.965, 0.110, 0.082), (0.935, 0.205, 0.114), (0.86, 0.208, 0.128), (0.775, 0.154, 0.116)], "sw_coat", r, 10)
    # a short cape over the shoulders, bound in wine red, and the high collar
    cloth("Cape", [(0.988, 0.118, 0.110), (0.950, 0.216, 0.158), (0.858, 0.250, 0.176)], ("sw_coat_l", "sw_wine_d"), r, 16, 344, 14, thick=0.014)
    cloth("CapeHem", [(0.876, 0.256, 0.183), (0.846, 0.266, 0.190)], ("sw_wine", "sw_wine_d"), r, 17, 343, 14, thick=0.022)
    cloth("Collar", [(1.052, 0.142, 0.138), (1.000, 0.124, 0.120), (0.955, 0.116, 0.112)], ("sw_coat_d", "sw_wine"), r, 40, 320, 10, thick=0.016)
    for sx in (-1, 1):
        prism("Lapel", [(0.0, 0.0), (0.016, 0.0), (0.016, 0.125), (0.0, 0.125)], (0.010, 0.036, 0.0, 0.125), (sx * 0.060, 0.812, 0.122), m("sw_wine"), r, rot=(-2, 0, sx * -9))
        # shoulder boards on the slope of the cape
        box("Board", (0.100, 0.018, 0.074), (sx * 0.176, 0.960, 0.0), m("sw_wine"), r, 0.005, rot=(0, 0, sx * -22))
        box("BoardEnd", (0.024, 0.026, 0.086), (sx * 0.222, 0.943, 0.0), m("sw_brass"), r, 0.005, rot=(0, 0, sx * -22))
        cyl("BoardStar", 0.015, 0.030, (sx * 0.172, 0.964, 0.0), m("sw_brass_l"), r, 5, rot=(0, 0, sx * -22))
        # out from under the cape to the joint, so that no gap shows when he raises the arm
        seg("Shoulder", (sx * 0.165, 0.905, 0), (sx * 0.335, 0.893, 0), 0.090, 0.096, m("sw_coat"), r)
        cyl("Clasp", 0.017, 0.014, (sx * 0.052, 0.944, 0.152), m("sw_brass_l"), r, 8, rot=(76, sx * 16, 0))
    pipe("ClaspChain", [(-0.050, 0.940, 0.156), (0.0, 0.918, 0.170), (0.050, 0.940, 0.156)], 0.0055, m("sw_brass_l"), r, 4)


def head(r):
    # long and gaunt: hollow cheeks, a big grey moustache, everything above the brow is cap
    tube("Skull", [(1.225, 0.118, 0.126), (1.16, 0.134, 0.142), (1.09, 0.122, 0.134, 0.004), (1.035, 0.092, 0.106, 0.012), (0.995, 0.060, 0.070, 0.022)], "sw_skin", r, 10)
    tube("Neck", [(1.02, 0.056, 0.058), (0.945, 0.060, 0.062)], "sw_skin_d", r, 8)
    for sx in (-1, 1):
        box("Socket", (0.066, 0.052, 0.034), (sx * 0.053, 1.108, 0.124), m("sw_dark"), r, 0.010, rot=(0, sx * 18, 0))
        box("Brow", (0.074, 0.022, 0.034), (sx * 0.055, 1.146, 0.136), m("sw_grey_d"), r, 0.005, rot=(0, sx * 18, sx * 12))
        box("Cheek", (0.040, 0.030, 0.034), (sx * 0.072, 1.066, 0.110), m("sw_skin"), r, 0.010, rot=(20, sx * 26, sx * 14))
        box("Ear", (0.018, 0.058, 0.036), (sx * 0.134, 1.105, 0.008), m("sw_skin_d"), r, 0.006, rot=(0, sx * -12, 0))
        # the wings of the moustache and the whiskers
        seg("Moustache", (sx * 0.006, 1.052, 0.146), (sx * 0.088, 1.020, 0.118), 0.034, 0.032, m("sw_grey"), r)
        seg("Tip", (sx * 0.080, 1.022, 0.121), (sx * 0.116, 1.044, 0.094), 0.017, 0.017, m("sw_grey"), r)
        box("Whisker", (0.022, 0.096, 0.058), (sx * 0.119, 1.090, 0.040), m("sw_grey_d"), r, 0.006, rot=(8, sx * 10, sx * 9))
    seg("Nose", (0, 1.120, 0.136), (0, 1.066, 0.176), 0.026, 0.026, m("sw_skin_d"), r)
    cloth("Hair", [(1.215, 0.137, 0.144), (1.12, 0.142, 0.150), (1.045, 0.122, 0.128)], ("sw_grey", "sw_grey_d"), r, 104, 256, 7, tear=0.016, thick=0.018, seed=4)
    # the scarf somebody knitted for him
    cloth("Scarf", [(1.040, 0.096, 0.100), (0.990, 0.110, 0.114), (0.948, 0.098, 0.100)], ("sw_cream", "sw_cream_d"), r, n=9, thick=0.02)


def arm(r, s):
    x = s * 0.31
    tube("Sleeve", [(0.945, 0.040, 0.046), (0.915, 0.066, 0.070), (0.80, 0.056, 0.060), (0.685, 0.047, 0.052)], "sw_coat", r, 8, x + s * 0.004)


def elbow(r, s):
    x = s * 0.329
    tube("Forearm", [(0.715, 0.044, 0.048), (0.64, 0.046, 0.050), (0.570, 0.040, 0.044)], "sw_coat", r, 7, x)
    tube("Cuff", [(0.622, 0.057, 0.061), (0.555, 0.062, 0.066)], "sw_wine", r, 8, x)
    ring("Braid", 0.062, 0.0065, (x, 0.606, 0), m("sw_brass_l"), r, 'y', 9, 4)


def hand(r, s):
    # cream gloves: the grip (HandHold) is a little in front of and below the wrist, the tool runs along y
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.558, 0.006), (x, 0.505, z - 0.012), 0.050, 0.042, m("sw_cream"), r)
    box("Palm", (0.050, 0.088, 0.036), (x, 0.494, z - 0.036), m("sw_cream"), r, 0.010)
    for i in range(4):
        cyl("Finger", 0.042 - 0.002 * abs(i - 1), 0.018, (x, 0.4615 + i * 0.0215, z), m("sw_cream" if i % 2 else "sw_cream_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.030, 0.532, z - 0.03), (x - s * 0.036, 0.520, z + 0.034), 0.019, 0.019, m("sw_cream"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.545, 0.056, 0.058), (0.40, 0.052, 0.054), (0.295, 0.044, 0.046)], "sw_soot", r, 7, x)
    # half of the long coat goes with each leg, slit in front and at the back
    cloth("Tail", [(0.565, 0.090, 0.124), (0.43, 0.122, 0.154), (0.275, 0.138, 0.174)], COAT, r, 26, 206, 8, cx=x, thick=0.014, flip=s < 0)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.325, 0.046, 0.048), (0.20, 0.042, 0.046), (0.10, 0.048, 0.052)], "sw_soot", r, 7, x)
    cloth("Hem", [(0.345, 0.112, 0.144), (0.21, 0.136, 0.168), (0.095, 0.150, 0.184)], COAT, r, 50, 200, 9, cx=x, tear=0.014, thick=0.014, seed=41 + s, flip=s < 0)
    cloth("Bind", [(0.140, 0.1475, 0.1805), (0.112, 0.1525, 0.1865)], ("sw_wine", "sw_wine_d"), r, 51, 199, 9, cx=x, thick=0.022, flip=s < 0)


def Switchman_Body():
    root = lp.empty("Switchman_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


# ---------------------------------------------------------------- cap, lever, lantern

def Acc_SwitchmanCap():
    """Built around the head in the rest pose. The crown leans back, so the front with the badge looks up to the camera;
    the peak is short, or it would hide his eyes."""
    r = lp.empty("Acc_SwitchmanCap")
    tilt = lambda y, z: y + 0.20 * z if y < 1.25 else y + 0.42 * z
    parts = [
        gear.shell("Band", [(1.178, 0.150, 0.158, 0), (1.244, 0.156, 0.164, 0)], m("sw_wine"), r, 12, cap=True),
        gear.shell("Crown", [(1.240, 0.158, 0.166, 0), (1.290, 0.186, 0.194, 0.0), (1.306, 0.186, 0.194, 0.0), (1.316, 0.166, 0.174, 0.0), (1.311, 0.100, 0.105, 0.0)],
                   m("sw_coat"), r, 12, cap=True),
        ring("Piping", 0.190, 0.0085, (0, 1.298, 0.0), m("sw_brass"), r, 'y', 12, 4),
        ring("Cord", 0.159, 0.0085, (0, 1.189, 0), m("sw_brass_l"), r, 'y', 10, 4),
        cyl("Knob", 0.021, 0.026, (0, 1.322, 0.0), m("sw_brass_l"), r, 6),
        # four braids cross the top: seen from above he wears a wheel
        cyl("Top", 0.092, 0.014, (0, 1.313, 0.0), m("sw_wine"), r, 12),
    ] + [seg("Braid", (0.020 * x, 1.3195, 0.020 * z), (0.160 * x, 1.3195, 0.166 * z), 0.013, 0.013, m("sw_brass"), r)
         for x, z in ((0, 1), (0, -1), (1, 0), (-1, 0), (0.71, 0.71), (0.71, -0.71), (-0.71, 0.71), (-0.71, -0.71))]
    parts[2].scale = (1, 1.045, 1)
    parts[3].scale = (1, 1.05, 1)
    for o in parts:
        o.data.transform(o.matrix_basis)
        o.matrix_basis = Matrix()
        for v in o.data.vertices:
            v.co.z = tilt(v.co.z, -v.co.y)
    prism("Peak", [(0.112, 0.004), (0.112, 0.022), (0.236, 0.002), (0.242, -0.012)], (0.128, 0.128, 0, 1), (0, 1.196, 0), m("sw_dark"), r, 0.004)
    prism("PeakEdge", [(0.228, -0.013), (0.228, 0.012), (0.250, 0.004), (0.250, -0.016)], 0.104, (0, 1.196, 0), m("sw_brass"), r)
    # winged wheel
    cyl("Badge", 0.040, 0.020, (0, 1.312, 0.180), m("sw_brass_l"), r, 8, rot=(66, 0, 0))
    cyl("Hub", 0.016, 0.028, (0, 1.312, 0.181), m("sw_wine"), r, 6, rot=(66, 0, 0))
    for sx in (-1, 1):
        for i in range(2):
            seg("Wing", (sx * 0.030, 1.306 + 0.014 * i, 0.182), (sx * (0.094 - 0.020 * i), 1.318 + 0.022 * i, 0.166), 0.013, 0.013, m("sw_brass_l"), r)
    return r


def Acc_SwitchLever():
    """The throw lever of a switch stand, torn off its post: a flat bar, the latch at the grip, and the counterweight,
    half red and half cream, that used to pull the blades over."""
    r = lp.empty("Acc_SwitchLever")
    iron, dark = m("sw_iron"), m("steel_d")
    rp.strip("Bar", [((z, -w), (z, w)) for z, w in ((-0.46, 0.017), (-0.10, 0.019), (0.30, 0.024), (0.62, 0.030), (0.90, 0.034))], 0.013, "sw_iron", r)
    cyl("Knob", 0.034, 0.052, (0, 0, -0.475), m("sw_brass"), r, 8, bevel=0.008, rot=FWD)
    for z in (-0.045, 0.0, 0.045, -0.29, -0.335):
        cyl("Wrap", 0.0265, 0.040, (0, 0, z), m("sw_wood"), r, 7, rot=FWD)
    # the latch: hand lever, rod, spring
    pipe("Latch", [(0, 0.030, 0.105), (0, 0.062, 0.060), (0, 0.066, -0.060)], 0.0085, m("sw_brass"), r, 4)
    pipe("Rod", [(0, 0.034, 0.100), (0, 0.041, 0.30), (0, 0.043, 0.52)], 0.006, m("sw_iron_l"), r, 4)
    for z in (0.24, 0.50):
        box("Guide", (0.042, 0.074, 0.026), (0, 0.017, z), m("sw_brass"), r, 0.005)
    # the weight, lens-shaped and a little off the bar like the real ones
    for key, a in (("sw_red", 0), ("sw_cream", 180)):
        pts = [(0.735 + 0.142 * math.cos(math.radians(t)), 0.026 + 0.142 * math.sin(math.radians(t))) for t in range(a, a + 181, 30)]
        prism("Weight", pts, 0.052, (0, 0.001 if a == 0 else -0.001, 0), m(key), r, 0.012)
    cyl("Rim", 0.052, 0.128, (0, 0.026, 0.735), dark, r, 8, bevel=0.008, rot=SIDE)
    cyl("Bolt", 0.024, 0.146, (0, 0.026, 0.735), m("sw_brass_l"), r, 6, rot=SIDE)
    # the toe that lifts the blades, bitten sharp
    prism("Toe", [(0.872, -0.037), (0.892, 0.0385), (0.958, 0.050), (1.030, -0.012), (0.940, -0.040)], 0.022, (0, 0, 0), m("sw_iron_l"), r, 0.004)
    box("Collar", (0.050, 0.094, 0.036), (0, 0.004, 0.878), dark, r, 0.006)
    lp.empty("MuzzlePoint", U(0, 0.02, 0.95), r)
    return r


def _lantern(r, k=1.0):
    """Hangs from the origin. Returns the two panes of glass (they are not joined with the metal)."""
    s = lambda *p: tuple(q * k for q in p)
    brass, light, dark = m("sw_brass"), m("sw_brass_l"), m("sw_soot")
    cyl("Handle", 0.013 * k, 0.090 * k, (0, 0, 0), m("sw_wood"), r, 7, rot=SIDE)
    for sx in (-1, 1):
        pipe("Bail", [s(sx * 0.040, 0, 0), s(sx * 0.066, -0.020, 0), s(sx * 0.080, -0.090, 0), s(sx * 0.074, -0.142, 0)], 0.0062 * k, light, r, 4)
    # chimney
    cyl("Vent", 0.027 * k, 0.040 * k, s(0, -0.084, 0), dark, r, 8)
    cyl("Lid", 0.046 * k, 0.018 * k, s(0, -0.062, 0), brass, r, 8, 0.020 * k)
    cyl("Roof", 0.074 * k, 0.048 * k, s(0, -0.124, 0), brass, r, 8, 0.028 * k)
    cyl("RoofRim", 0.086 * k, 0.018 * k, s(0, -0.149, 0), light, r, 8)
    # base with the tank
    cyl("Base", 0.086 * k, 0.018 * k, s(0, -0.300, 0), light, r, 8)
    cyl("Tank", 0.072 * k, 0.050 * k, s(0, -0.330, 0), brass, r, 8, bevel=0.010 * k)
    cyl("Foot", 0.082 * k, 0.014 * k, s(0, -0.360, 0), dark, r, 8)
    cyl("Wick", 0.020 * k, 0.104 * k, s(0, -0.2465, 0), m("sw_dark"), r, 6)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        x, z = 0.082 * math.sin(a), 0.082 * math.cos(a)
        seg("Post", s(x, -0.156, z), s(x, -0.296, z), 0.009 * k, 0.009 * k, dark, r)
    # the hood round the lens, open at the front
    for sx in (-1, 1):
        seg("Hood", s(sx * 0.053, -0.182, 0.096), s(sx * 0.053, -0.268, 0.096), 0.012 * k, 0.040 * k, brass, r)
    seg("HoodTop", s(-0.062, -0.176, 0.098), s(0.062, -0.176, 0.098), 0.012 * k, 0.046 * k, brass, r)
    panes = []
    for key in GLASS:
        g = lp.empty("Pane_" + key, (0, 0, 0), r)
        cyl("Glass", 0.076 * k, 0.142 * k, s(0, -0.2235, 0), glass(key), g, 10)
        cyl("Lens", 0.046 * k, 0.044 * k, s(0, -0.225, 0.078), glass(key), g, 8, 0.030 * k, rot=FWD)
        panes.append(g)
    lp.empty("Light", U(*s(0, -0.225, 0.02)), r)
    return panes


def Acc_SignalLantern():
    r = lp.empty("Acc_SignalLantern")
    _lantern(r, 1.12)
    return r


def signal_lantern():
    """The trophy: lies in the grid upright, lit red."""
    r = lp.empty("signal_lantern")
    panes = _lantern(r, 1.0)
    for o in list(panes[1].children):
        bpy.data.objects.remove(o, do_unlink=True)
    return r


def split_glass(root):
    """Metal to one mesh "Mesh", every pane to one mesh with the name of its glow, straight under the root."""
    bpy.context.view_layer.update()
    for g in [c for c in root.children if c.name.startswith("Pane_")]:
        key = g.name[5:].split(".")[0]
        if g.children:
            gear.join(g)
            pane = g.children[0]
            pane.parent = None
            pane.name = pane.data.name = key
            split_glass.panes.append(pane)
        bpy.data.objects.remove(g, do_unlink=True)
    gear.join(root)
    for pane in split_glass.panes:
        pane.parent = root
    split_glass.panes = []


split_glass.panes = []

MODELS = [Switchman_Body, Acc_SwitchmanCap, Acc_SwitchLever, Acc_SignalLantern, signal_lantern]
BUDGET = dict(Switchman_Body=4200, Acc_SwitchmanCap=700, Acc_SwitchLever=900, Acc_SignalLantern=900, signal_lantern=900)


def build(fn):
    root = fn()
    if fn is Switchman_Body:
        rp.pivots(root)
        return root
    if fn in (Acc_SignalLantern, signal_lantern):
        split_glass(root)
    else:
        gear.join(root)
    metal = next(o for o in root.children if o.type == 'MESH' and o.name.startswith("Mesh"))
    low = min(v.co.z for v in metal.data.vertices)
    if fn is Acc_SwitchmanCap:
        metal.data.transform(Matrix.Translation((0, 0, -low)))
        lp.empty("Attach", U(0, HEADS["Head"][1] - low, 0), root)
    if fn is signal_lantern:
        for o in root.children:
            if o.type == 'MESH':
                o.data.transform(Matrix.Translation((0, 0, -low)))
            else:
                o.location.z -= low
    return root


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    bad = 0
    if "check" in argv:
        for fn in MODELS:
            lp.reset()
            root = fn()
            # the two panes are never seen together
            parts = [o for o in root.children_recursive if o.type == 'MESH' and not (o.parent and o.parent.name.startswith("Pane_glow_green"))]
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
        gear.build = build
        gear.ICONS = ENEMIES
        gear.icon(signal_lantern)
    print("switchman done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
