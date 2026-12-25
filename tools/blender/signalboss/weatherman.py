"""The Weatherman of the weather garden: big, yellow raincoat, sou'wester, white beard, the folded balloon on his back.
How to start it: common.py. Unity axes (x right, y up, z front).
Weatherman_Body      his own body in the rest pose of Character.fbx, one empty per bone, put on by WeathermanOutfit.cs; his
                     round glasses glow and are made there (EYE = WeathermanOutfit.EyeAt)
Acc_WeathermanHorn   the wind horn in his right hand: grip in the origin, mouth along +z, "MuzzlePoint"
Acc_WeathermanUmbrella, Acc_WeathermanRibs   the umbrella in his left hand, whole and broken: grip in the origin, open along +z
Acc_WeathermanBalloon   the blown balloon: the ropes begin in the origin, it stands above
weatherman_barometer    the trophy, with its icon
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common  # noqa: E402
from common import HAND_L, HAND_R, gear  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402

gear.PAL.update(we_coat="#D9AE2E", we_coat_d="#A67F1C", we_coat_l="#EBCB5A", we_in="#6B5A2A", we_knit="#2F4858", we_knit_d="#22343F", we_pants="#3A4650", we_pants_d="#2A333B",
                we_boot="#2C3E3A", we_boot_l="#47625A", we_sole="#1D2422", we_skin="#D9A17C", we_skin_d="#B97F5D", we_beard="#ECE8DC", we_beard_d="#C9C3B3", we_brass="#B98A3A", we_brass_l="#DDB565",
                we_iron="#454B52", we_iron_l="#7C858C", we_wood="#6E4A2C", we_wood_d="#4B311D", we_cloth="#2C7480", we_cloth_d="#1E5058", we_white="#E8E2D0", we_white_d="#BDB6A2",
                we_red="#C24A38", we_red_d="#8E3226", we_glass="#FFDC7A", we_dark="#23262A", we_rope="#A58A5C")
EYE = (0.05, 0.118, 0.158)


def dial(r, at, k=1.0, needle=-35):
    """A barometer, face to the front."""
    x, y, z = at
    cyl("Case", 0.060 * k, 0.030 * k, (x, y, z), m("we_brass"), r, 14, rot=FWD)
    cyl("Face", 0.048 * k, 0.026 * k, (x, y, z + 0.006 * k), m("we_white"), r, 14, rot=FWD)
    ring("Rim", 0.056 * k, 0.008 * k, (x, y, z + 0.016 * k), m("we_brass_l"), r, 'z', 14, 4)
    a = math.radians(needle)
    seg("Needle", (x, y, z + 0.022 * k), (x + math.sin(a) * 0.038 * k, y + math.cos(a) * 0.038 * k, z + 0.022 * k), 0.007 * k, 0.005 * k, m("we_red"), r)
    cyl("Pin", 0.008 * k, 0.012 * k, (x, y, z + 0.022 * k), m("we_dark"), r, 6, rot=FWD)
    for i in range(5):
        b = math.radians(-100 + i * 50)
        seg("Mark", (x + math.sin(b) * 0.036 * k, y + math.cos(b) * 0.036 * k, z + 0.0185 * k), (x + math.sin(b) * 0.046 * k, y + math.cos(b) * 0.046 * k, z + 0.0185 * k), 0.005 * k, 0.004 * k, m("we_dark"), r)


def pelvis(r):
    tube("Hips", [(0.674, 0.196, 0.166, 0.006), (0.590, 0.200, 0.166), (0.480, 0.158, 0.126)], "we_pants_d", r, 12)
    # the skirt of the coat, open in front
    cloth("Skirt", [(0.720, 0.218, 0.190, 0.006), (0.600, 0.244, 0.212), (0.440, 0.272, 0.236)], ("we_coat", "we_in"), r, 16, 344, 16, tear=0.012, thick=0.016, seed=5)
    cloth("Hem", [(0.462, 0.280, 0.244), (0.436, 0.284, 0.248)], ("we_coat_d", "we_coat_d"), r, 16, 344, 16, thick=0.010)
    cloth("Belt", [(0.712, 0.228, 0.200, 0.006), (0.668, 0.234, 0.204, 0.004)], ("we_wood_d", "we_wood_d"), r, n=16, thick=0.020)
    box("Buckle", (0.070, 0.058, 0.022), (0, 0.690, 0.222), m("we_brass"), r, 0.008)
    for sx in (-1, 1):
        box("Pocket", (0.100, 0.090, 0.022), (sx * 0.150, 0.590, 0.170), m("we_coat_d"), r, 0.008, rot=(0, sx * 38, 0))
        box("PocketFlap", (0.108, 0.032, 0.030), (sx * 0.150, 0.634, 0.166), m("we_coat_l"), r, 0.006, rot=(0, sx * 38, 0))
    # rolled charts at the belt behind
    for i, key in enumerate(("we_white", "we_white_d", "we_white")):
        cyl("Chart", 0.024, 0.250, (-0.225 - 0.020 * (i % 2), 0.620 + 0.014 * i, -0.080 - 0.046 * i), m(key), r, 8, rot=(18, 0, 8))


def spine(r):
    tube("Waist", [(0.870, 0.206, 0.170, 0.008), (0.770, 0.208, 0.178, 0.012), (0.680, 0.204, 0.176, 0.008)], "we_coat", r, 14)
    for y in (0.745, 0.830):
        cyl("Button", 0.014, 0.014, (0, y, 0.192), m("we_brass"), r, 7, rot=FWD)


def chest(r):
    tube("Ribs", [(1.040, 0.096, 0.092), (1.004, 0.206, 0.144), (0.930, 0.242, 0.174, 0.006), (0.840, 0.226, 0.176, 0.010), (0.780, 0.212, 0.172, 0.012)], "we_coat", r, 14)
    seg("Placket", (0, 0.985, 0.158), (0, 0.782, 0.188), 0.052, 0.014, m("we_coat_l"), r, 0.004)
    # the cape of the raincoat over the shoulders, and the thick collar of the pullover
    cloth("Cape", [(1.046, 0.130, 0.124), (1.008, 0.236, 0.180), (0.925, 0.272, 0.206, 0.002)], ("we_coat_l", "we_in"), r, 14, 346, 16, tear=0.010, thick=0.014, seed=2)
    tube("Collar", [(1.074, 0.112, 0.112), (1.050, 0.128, 0.128), (1.020, 0.118, 0.118)], "we_knit", r, 11)
    dial(r, (0.088, 0.880, 0.204), 0.92)
    seg("Chain", (0.070, 0.930, 0.204), (0.020, 0.985, 0.176), 0.010, 0.008, m("we_brass_l"), r)
    # the folded balloon on his back: a striped roll on a frame, a gas bottle on each side
    y, z = 0.900, -0.330
    for i in range(7):
        cyl("Roll", 0.122 - 0.005 * abs(i - 3), 0.062, (-0.183 + i * 0.061, y + 0.050, z), m("we_red" if i % 2 == 0 else "we_white"), r, 12, rot=SIDE)
    for sx in (-1, 1):
        ring("Tie", 0.126, 0.011, (sx * 0.093, y + 0.050, z), m("we_wood_d"), r, 'x', 12, 4)
        seg("Frame", (sx * 0.120, 1.020, -0.210), (sx * 0.120, 0.720, -0.210), 0.030, 0.030, m("we_wood"), r, 0.004)
        cyl("Bottle", 0.052, 0.210, (sx * 0.076, 0.745, -0.290), m("we_iron"), r, 10)
        cyl("BottleTop", 0.052, 0.034, (sx * 0.076, 0.627, -0.290), m("we_iron_l"), r, 10, 0.030, rot=(180, 0, 0))
        ring("BottleBand", 0.054, 0.008, (sx * 0.076, 0.760, -0.290), m("we_brass"), r, 'y', 10, 4)
    for hy in (0.990, 0.700):
        box("Slat", (0.300, 0.034, 0.022), (0, hy, -0.216), m("we_wood"), r, 0.004)
    pipe("Hose", [(0.076, 0.640, -0.340), (0.150, 0.640, -0.400), (0.200, 0.760, -0.420), (0.170, 0.900, -0.420)], 0.012, m("we_dark"), r, 5)


def head(r):
    tube("Neck", [(1.080, 0.078, 0.082), (0.990, 0.090, 0.092)], "we_skin_d", r, 9)
    tube("Skull", [(1.262, 0.082, 0.088), (1.210, 0.124, 0.130), (1.120, 0.128, 0.136), (1.040, 0.104, 0.112, 0.006), (1.008, 0.060, 0.070, 0.010)], "we_skin", r, 12)
    # beard and moustache of a skipper
    cloth("Beard", [(1.098, 0.134, 0.142), (1.030, 0.128, 0.146, 0.010), (0.950, 0.082, 0.112, 0.034), (0.905, 0.030, 0.052, 0.068)], ("we_beard", "we_beard_d"), r, -88, 88, 10, tear=0.022, thick=0.026, seed=4)
    prism("BeardFill", [(0.080, 1.070), (0.146, 1.060), (0.150, 0.985), (0.110, 0.930), (0.070, 0.990)], 0.070, (0, 0, 0), m("we_beard"), r, 0.014)
    for sx in (-1, 1):
        seg("Moustache", (sx * 0.008, 1.082, 0.150), (sx * 0.078, 1.054, 0.126), 0.034, 0.030, m("we_beard"), r, 0.008)
        seg("Brow", (sx * 0.022, 1.152, 0.144), (sx * 0.086, 1.146, 0.124), 0.020, 0.022, m("we_beard_d"), r, 0.004)
        cyl("Ear", 0.028, 0.024, (sx * 0.134, 1.105, 0.0), m("we_skin_d"), r, 8, rot=SIDE)
        # round glasses: the glass glows in the game
        ring("Glasses", 0.031, 0.007, (sx * EYE[0], 0.995 + EYE[1], EYE[2] - 0.004), m("we_brass"), r, 'z', 10, 4)
        cyl("Glass", 0.026, 0.012, (sx * EYE[0], 0.995 + EYE[1], EYE[2] - 0.006), m("we_glass"), r, 10, rot=FWD)
        seg("Temple", (sx * 0.080, 1.114, 0.150), (sx * 0.134, 1.120, 0.030), 0.008, 0.010, m("we_brass"), r)
    seg("Nose", (0, 1.112, 0.132), (0, 1.086, 0.176), 0.034, 0.034, m("we_skin_d"), r, 0.008)
    # pipe
    pipe("Pipe", [(0.034, 1.058, 0.150), (0.052, 1.040, 0.198), (0.058, 1.044, 0.222)], 0.008, m("we_wood_d"), r, 5)
    cyl("Bowl", 0.018, 0.044, (0.060, 1.058, 0.234), m("we_wood"), r, 8, 0.022)
    # the sou'wester: long at the back, turned up in front, a little weather vane on top
    tube("Crown", [(1.326, 0.030, 0.034, -0.010), (1.300, 0.096, 0.102, -0.008), (1.238, 0.138, 0.144, -0.004), (1.176, 0.146, 0.152, -0.002)], "we_coat", r, 12)
    cloth("BrimBack", [(1.196, 0.146, 0.150, -0.002), (1.150, 0.212, 0.222, -0.006), (1.096, 0.250, 0.272, -0.016)], ("we_coat_l", "we_in"), r, 78, 282, 12, thick=0.014)
    cloth("BrimFront", [(1.236, 0.196, 0.196, 0.006), (1.208, 0.170, 0.176, 0.002), (1.184, 0.144, 0.150)], ("we_coat_l", "we_coat_d"), r, -80, 80, 10, thick=0.014)
    ring("Band", 0.147, 0.009, (0, 1.206, -0.003), m("we_coat_d"), r, 'y', 14, 4)
    cyl("Mast", 0.007, 0.120, (0, 1.375, -0.010), m("we_iron"), r, 6)
    seg("Arrow", (0, 1.410, -0.090), (0, 1.410, 0.070), 0.010, 0.012, m("we_brass"), r)
    prism("Tip", [(0.060, 1.384), (0.112, 1.410), (0.060, 1.436)], 0.005, (0, 0, 0), m("we_red"), r, 0)
    prism("Tail", [(-0.130, 1.384), (-0.078, 1.392), (-0.078, 1.428), (-0.130, 1.440)], 0.005, (0, 0, 0), m("we_brass_l"), r, 0)


def arm(r, s):
    x = s * 0.300
    tube("Sleeve", [(1.004, 0.062, 0.068), (0.966, 0.098, 0.104), (0.860, 0.092, 0.098), (0.690, 0.078, 0.082)], "we_coat", r, 10, x)


def elbow(r, s):
    x = s * 0.326
    tube("Forearm", [(0.722, 0.078, 0.082), (0.650, 0.082, 0.086), (0.588, 0.074, 0.078)], "we_coat", r, 10, x)
    cloth("CuffFold", [(0.634, 0.094, 0.098), (0.580, 0.098, 0.102)], ("we_coat_l", "we_in"), r, n=10, cx=x, thick=0.014)
    tube("Knit", [(0.592, 0.060, 0.062), (0.552, 0.052, 0.054)], "we_knit", r, 8, x)


def hand(r, s):
    x, z = s * 0.338, 0.036
    seg("Wrist", (s * 0.334, 0.562, 0.006), (x, 0.508, z - 0.012), 0.072, 0.062, m("we_skin"), r)
    box("Palm", (0.076, 0.100, 0.050), (x, 0.493, z - 0.037), m("we_skin"), r, 0.012)
    for i in range(4):
        cyl("Finger", 0.052 - 0.002 * abs(i - 1), 0.0235, (x, 0.4565 + i * 0.0250, z), m("we_skin" if i % 2 else "we_skin_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.034, 0.538, z - 0.03), (x - s * 0.044, 0.522, z + 0.038), 0.028, 0.028, m("we_skin_d"), r)


def leg(r, s):
    tube("Thigh", [(0.575, 0.092, 0.100), (0.460, 0.092, 0.098), (0.300, 0.074, 0.080)], "we_pants", r, 10, s * 0.115)


def knee(r, s):
    x = s * 0.118
    tube("Shin", [(0.330, 0.074, 0.080), (0.220, 0.076, 0.082), (0.110, 0.070, 0.076)], "we_pants_d", r, 9, x)
    # high rubber boots
    cloth("Shaft", [(0.268, 0.096, 0.102), (0.200, 0.092, 0.098), (0.080, 0.084, 0.094)], ("we_boot", "we_boot"), r, n=10, cx=x, thick=0.018)
    cloth("ShaftRim", [(0.284, 0.102, 0.108), (0.252, 0.102, 0.108)], ("we_boot_l", "we_boot_l"), r, n=10, cx=x, thick=0.014)


def foot(r, s):
    x = s * 0.122
    prism("Sole", [(-0.104, 0.002), (0.104, 0.002), (0.104, 0.030), (-0.104, 0.034)], 0.070, (x, 0, 0), m("we_sole"), r, 0.006)
    prism("Boot", [(-0.098, 0.026), (0.104, 0.023), (0.102, 0.086), (0.046, 0.124), (-0.078, 0.124), (-0.094, 0.086)], (0.066, 0.054, 0.030, 0.124), (x, 0, 0), m("we_boot"), r, 0.012)


def toe(r, s):
    x = s * 0.124
    prism("ToeSole", [(0.090, 0.003), (0.192, 0.008), (0.200, 0.022), (0.196, 0.034), (0.090, 0.031)], 0.066, (x, 0, 0), m("we_sole"), r, 0.006)
    prism("ToeCap", [(0.088, 0.027), (0.192, 0.028), (0.182, 0.062), (0.140, 0.084), (0.088, 0.088)], (0.064, 0.046, 0.030, 0.088), (x, 0, 0), m("we_boot_l"), r, 0.010)


def Weatherman_Body():
    return common.assemble("Weatherman_Body", dict(Pelvis=pelvis, Spine=spine, Chest=chest, Head=head), dict(Arm=arm, Elbow=elbow, Hand=hand, Leg=leg, Knee=knee, Foot=foot, Toe=toe))


def Acc_WeathermanHorn():
    """A brass funnel with a fan behind it: it blows what he foretells."""
    r = lp.empty("Acc_WeathermanHorn")
    box("Grip", (0.042, 0.110, 0.052), (0, -0.020, 0), m("we_wood"), r, 0.008, rot=(12, 0, 0))
    cyl("Drum", 0.088, 0.170, (0, 0.092, 0.020), m("we_iron"), r, 12, rot=FWD)
    for z in (-0.052, 0.092):
        ring("DrumBand", 0.088, 0.012, (0, 0.092, z), m("we_brass"), r, 'z', 12, 4)
    for a in range(0, 180, 45):
        box("Blade", (0.150, 0.022, 0.010), (0, 0.092, -0.0715 - a * 0.00004), m("we_iron_l"), r, 0, rot=(0, 0, a))
    cyl("Nut", 0.020, 0.030, (0, 0.092, -0.084), m("we_brass_l"), r, 6, rot=FWD)
    cyl("Throat", 0.066, 0.190, (0, 0.092, 0.195), m("we_brass"), r, 12, 0.046, rot=FWD)
    cyl("Bell", 0.046, 0.190, (0, 0.092, 0.380), m("we_brass_l"), r, 12, 0.110, rot=FWD)
    cyl("Mouth", 0.110, 0.060, (0, 0.092, 0.500), m("we_brass"), r, 12, 0.160, rot=FWD)
    ring("Lip", 0.158, 0.012, (0, 0.092, 0.528), m("we_brass_l"), r, 'z', 14, 4)
    cyl("Dark", 0.135, 0.008, (0, 0.092, 0.5285), m("we_dark"), r, 14, rot=FWD)
    pipe("Carry", [(0, 0.176, -0.030), (0, 0.226, -0.010), (0, 0.226, 0.070), (0, 0.172, 0.086)], 0.012, m("we_wood_d"), r, 5)
    seg("Crank", (0.086, 0.092, 0.010), (0.130, 0.092, 0.010), 0.016, 0.016, m("we_iron_l"), r)
    seg("CrankArm", (0.128, 0.092, 0.010), (0.128, 0.030, 0.040), 0.012, 0.018, m("we_iron_l"), r)
    # three little cups turn above it
    cyl("Spindle", 0.008, 0.110, (0, 0.200, 0.130), m("we_iron_l"), r, 6)
    for a in (0, 120, 240):
        x, z = math.sin(math.radians(a)) * 0.066, math.cos(math.radians(a)) * 0.066
        seg("CupArm", (0, 0.250, 0.130), (x, 0.250, 0.130 + z), 0.006, 0.006, m("we_iron_l"), r)
        cyl("Cup", 0.012, 0.030, (x, 0.250, 0.130 + z), m("we_red"), r, 7, 0.026, rot=(90, a + 90, 0))
    lp.empty("MuzzlePoint", U(0, 0.092, 0.540), r)
    return r


# the canopy, tip to rim: how far in front of the hand, how wide
DOME = [(0.440, 0.016), (0.412, 0.200), (0.340, 0.390), (0.230, 0.540)]


def stick(r):
    pipe("Crook", [(0, 0, -0.060), (0, -0.010, -0.120), (0, -0.056, -0.142), (0, -0.092, -0.112)], 0.018, m("we_wood"), r, 6)
    cyl("Handle", 0.020, 0.140, (0, 0, 0), m("we_wood"), r, 8, rot=FWD)
    cyl("Shaft", 0.011, 0.420, (0, 0, 0.260), m("we_iron_l"), r, 7, rot=FWD)
    cyl("Point", 0.018, 0.090, (0, 0, 0.500), m("we_brass"), r, 7, 0.004, rot=FWD)


def ribs(r, key, inset=0.016, skip=()):
    for i in range(8):
        if i in skip:
            continue
        a = math.radians(i * 45)
        run = [(math.sin(a) * w, math.cos(a) * w, z - inset) for z, w in DOME]
        for p, q in zip(run, run[1:]):
            seg("Rib", p, q, 0.012, 0.010, m(key), r)
        seg("Stretcher", (0, 0, 0.200), run[2], 0.008, 0.008, m(key), r)


def panels(r, which, cut=0):
    """Eight panels along the axis of the hand: built upright, then laid forward."""
    for i in which:
        rows = [(z, w, w) for z, w in DOME[cut:]]
        o = cloth("Panel", rows, ("we_cloth" if i % 2 else "we_white", "we_cloth_d" if i % 2 else "we_white_d"), r, i * 45, i * 45 + 45, 2, thick=0.012)
        o.rotation_euler.x = math.radians(90)


def Acc_WeathermanUmbrella():
    r = lp.empty("Acc_WeathermanUmbrella")
    stick(r)
    ribs(r, "we_iron")
    panels(r, range(8))
    return r


def Acc_WeathermanRibs():
    """What the lightning leaves: bare ribs, two burnt panels."""
    r = lp.empty("Acc_WeathermanRibs")
    stick(r)
    ribs(r, "we_dark", 0.016, (2, 5))
    panels(r, (0, 6))
    seg("Bent", (0.190, 0, 0.390), (0.300, -0.120, 0.420), 0.012, 0.010, m("we_dark"), r)
    seg("Bent", (-0.130, -0.130, 0.396), (-0.120, -0.300, 0.440), 0.012, 0.010, m("we_dark"), r)
    return r


def Acc_WeathermanBalloon():
    r = lp.empty("Acc_WeathermanBalloon")
    rows = [(1.780, 0.040), (1.740, 0.260), (1.580, 0.500), (1.340, 0.600), (1.080, 0.520), (0.840, 0.300), (0.700, 0.130)]
    for i in range(8):
        cloth("Gore", [(y, w, w) for y, w in rows], ("we_red" if i % 2 else "we_white", "we_red_d"), r, i * 45, i * 45 + 45, 2, thick=0.010)
    ring("Neck", 0.128, 0.018, (0, 0.700, 0), m("we_wood"), r, 'y', 12, 4)
    for i in range(4):
        a = math.radians(45 + i * 90)
        x, z = math.sin(a), math.cos(a)
        seg("Rope", (x * 0.030, 0, z * 0.030), (x * 0.128, 0.700, z * 0.128), 0.012, 0.012, m("we_rope"), r)
    # the net over it
    ring("Net", 0.606, 0.010, (0, 1.340, 0), m("we_rope"), r, 'y', 16, 4)
    ring("Net", 0.530, 0.010, (0, 1.080, 0), m("we_rope"), r, 'y', 16, 4)
    return r


def weatherman_barometer():
    """The trophy: his barometer on a board, the glass cracked, the needle on storm."""
    r = lp.empty("weatherman_barometer")
    prism("Board", [(-0.030, 0.006), (0.012, 0.006), (0.012, 0.430), (-0.030, 0.430)], 0.120, (0, 0, 0), m("we_wood"), r, 0.014)
    box("Foot", (0.300, 0.036, 0.130), (0, 0.018, 0), m("we_wood_d"), r, 0.010)
    dial(r, (0, 0.270, 0.036), 1.75, -112)
    box("Tube", (0.044, 0.110, 0.014), (0, 0.108, 0.016), m("we_brass"), r, 0.005)
    cyl("Quicksilver", 0.009, 0.084, (0, 0.108, 0.028), m("we_red"), r, 6)
    ring("Loop", 0.028, 0.008, (0, 0.452, -0.009), m("we_brass_l"), r, 'z', 10, 4)
    seg("Crack", (0.010, 0.300, 0.080), (0.058, 0.330, 0.080), 0.005, 0.003, m("we_dark"), r)
    seg("Crack", (0.030, 0.312, 0.0805), (0.044, 0.276, 0.0805), 0.004, 0.003, m("we_dark"), r)
    return r


if __name__ == "__main__":
    common.main("weatherman", Weatherman_Body, [(Acc_WeathermanHorn, HAND_R), (Acc_WeathermanUmbrella, HAND_L)], [Acc_WeathermanRibs, Acc_WeathermanBalloon], weatherman_barometer,
                dict(Weatherman_Body=8500, Acc_WeathermanHorn=1700, Acc_WeathermanUmbrella=1600, Acc_WeathermanRibs=1300, Acc_WeathermanBalloon=1900, weatherman_barometer=1300),
                hide=("Roll", "Tie", "Frame", "Bottle", "Slat", "Hose"), face_y=1.13, face_span=1.12)
