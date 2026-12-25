"""The Lineman of the west dish: small, quick, climbing harness, welding mask, the cable drum on his back. How to start it:
common.py. Unity axes (x right, y up, z front).
Lineman_Body     his own body in the rest pose of Character.fbx, one empty per bone, put on by LinemanOutfit.cs; the slit of
                 the mask glows and is made there (SLIT = LinemanOutfit.SlitAt)
Acc_LinemanGun   the line gun, long, both hands: grip in the origin, barrel along +z, "MuzzlePoint"
lineman_spurs    the trophy: his climbing spurs, with its icon
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common  # noqa: E402
from common import HAND_R, gear  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402

gear.PAL.update(li_suit="#D8692C", li_suit_d="#A2481C", li_suit_l="#EE8A45", li_band="#F1D768", li_strap="#2A2B30", li_strap_l="#44474F", li_steel="#8E979F", li_steel_l="#BCC5CB",
                li_iron="#3A3F46", li_iron_d="#22252A", li_glove="#E3B93A", li_glove_d="#B28A22", li_boot="#3A2C24", li_boot_l="#5B4535", li_hood="#5C4636", li_hood_d="#3D2E24",
                li_wood="#9A6E42", li_wood_d="#6E4B2B", li_copper="#C8713A", li_copper_d="#8E4A24", li_slit="#7FE8FF", li_white="#E9E4D6", li_white_d="#C3BCA9", li_red="#B93A2E")
SLIT = (0, 0.128, 0.196)


def band(r, y, rx, rz, h=0.036, cx=0.0, n=12, dz=0.0):
    """A light strip sewn round the suit."""
    return cloth("Band", [(y + h / 2, rx, rz, dz), (y - h / 2, rx, rz, dz)], ("li_band", "li_band"), r, n=n, cx=cx, thick=0.012)


def ringlet(r, at, k=1.0, axis='z'):
    ring("Ring", 0.026 * k, 0.007 * k, at, m("li_steel_l"), r, axis, 8, 4)


def pelvis(r):
    tube("Hips", [(0.665, 0.176, 0.140, 0.004), (0.590, 0.190, 0.150), (0.490, 0.150, 0.118)], "li_suit_d", r, 12)
    # the broad belt of the harness, with everything that hangs from it
    cloth("Belt", [(0.705, 0.194, 0.158, 0.006), (0.630, 0.202, 0.164, 0.004)], ("li_strap", "li_strap"), r, n=14, thick=0.022)
    box("Buckle", (0.080, 0.060, 0.024), (0, 0.668, 0.182), m("li_steel"), r, 0.008)
    box("BuckleIn", (0.040, 0.028, 0.026), (0, 0.668, 0.187), m("li_iron_d"), r, 0.004)
    for sx in (-1, 1):
        ringlet(r, (sx * 0.206, 0.655, 0.050), 1.3, 'x')
        # straps down round the thigh
        seg("LegStrap", (sx * 0.120, 0.640, 0.160), (sx * 0.200, 0.520, 0.090), 0.034, 0.014, m("li_strap"), r, 0.003)
        seg("LegStrap", (sx * 0.120, 0.640, -0.150), (sx * 0.200, 0.520, -0.080), 0.034, 0.014, m("li_strap"), r, 0.003)
    # pouch right, pliers and a coil of thin line left
    box("Pouch", (0.060, 0.120, 0.110), (0.236, 0.575, -0.030), m("li_hood"), r, 0.012, rot=(0, 0, 6))
    box("Flap", (0.068, 0.046, 0.118), (0.238, 0.626, -0.030), m("li_hood_d"), r, 0.008, rot=(0, 0, 6))
    for a, key in ((-9, "li_red"), (9, "li_red")):
        seg("Pliers", (-0.232, 0.500, 0.020 + a * 0.0024), (-0.224, 0.600, 0.020 - a * 0.0005), 0.018, 0.016, m(key), r, 0.003)
    seg("PliersHead", (-0.224, 0.596, 0.020), (-0.222, 0.652, 0.020), 0.022, 0.028, m("li_steel"), r, 0.003)
    for i, k in enumerate((0.070, 0.060)):
        ring("Coil", k, 0.012, (-0.228 - i * 0.004, 0.560, -0.085), m("li_copper" if i else "li_copper_d"), r, 'x', 10, 4)


def spine(r):
    tube("Waist", [(0.860, 0.176, 0.132, 0.004), (0.770, 0.166, 0.126, 0.004), (0.680, 0.172, 0.134, 0.004)], "li_suit", r, 12)


def chest(r):
    tube("Ribs", [(1.030, 0.090, 0.086), (0.992, 0.186, 0.126), (0.930, 0.216, 0.146, 0.004), (0.840, 0.196, 0.142, 0.006), (0.775, 0.180, 0.134, 0.004)], "li_suit", r, 14)
    band(r, 0.838, 0.201, 0.147, 0.040, n=14, dz=0.006)
    tube("Collar", [(1.062, 0.108, 0.108), (1.012, 0.126, 0.118)], "li_suit_l", r, 10)
    # harness: two straps over the shoulders, one across, a ring in the middle
    for sx in (-1, 1):
        run = [(sx * 0.118, 1.010, 0.080), (sx * 0.104, 0.965, 0.148), (sx * 0.052, 0.900, 0.166), (sx * 0.050, 0.800, 0.158), (sx * 0.072, 0.715, 0.160)]
        for a, b in zip(run, run[1:]):
            seg("Strap", a, b, 0.040, 0.016, m("li_strap"), r, 0.003)
        back = [(sx * 0.118, 1.014, 0.060), (sx * 0.110, 0.985, -0.110), (sx * 0.070, 0.880, -0.150), (sx * 0.080, 0.735, -0.136)]
        for a, b in zip(back, back[1:]):
            seg("StrapBack", a, b, 0.040, 0.016, m("li_strap"), r, 0.003)
        box("Slide", (0.052, 0.030, 0.024), (sx * 0.051, 0.852, 0.166), m("li_steel"), r, 0.004)
    seg("ChestStrap", (-0.060, 0.905, 0.172), (0.060, 0.905, 0.172), 0.030, 0.014, m("li_strap_l"), r, 0.003)
    ringlet(r, (0, 0.905, 0.190), 1.35)
    # the drum lies across his back: wooden cheeks, copper cable, a frame and a crank
    dy, dz = 0.900, -0.330
    for sx in (-1, 1):
        cyl("Cheek", 0.196, 0.030, (sx * 0.150, dy, dz), m("li_wood"), r, 16, rot=SIDE)
        cyl("CheekIn", 0.120, 0.012, (sx * 0.169, dy, dz), m("li_wood_d"), r, 12, rot=SIDE)
        cyl("Hub", 0.040, 0.030, (sx * 0.186, dy, dz), m("li_steel"), r, 8, rot=SIDE)
        seg("Frame", (sx * 0.212, dy, dz), (sx * 0.150, 0.975, -0.105), 0.026, 0.026, m("li_iron"), r, 0.004)
        seg("Frame", (sx * 0.212, dy, dz), (sx * 0.150, 0.790, -0.105), 0.022, 0.022, m("li_iron"), r, 0.004)
    cyl("Wound", 0.150, 0.262, (0, dy, dz), m("li_copper_d"), r, 14, rot=SIDE)
    for i in range(5):
        ring("Turn", 0.153, 0.018, (-0.104 + i * 0.052, dy, dz), m("li_copper" if i % 2 else "li_copper_d"), r, 'x', 14, 4)
    seg("Crank", (0.218, dy, dz), (0.218, dy - 0.090, dz - 0.050), 0.018, 0.020, m("li_steel"), r)
    cyl("CrankGrip", 0.016, 0.070, (0.256, dy - 0.090, dz - 0.050), m("li_red"), r, 7, rot=SIDE)
    # the end of the cable runs over his right shoulder to the gun
    pipe("Lead", [(0.080, 1.040, -0.270), (0.130, 1.085, -0.150), (0.168, 1.050, -0.010), (0.176, 0.960, 0.110)], 0.013, m("li_copper"), r, 5)


def head(r):
    tube("Neck", [(1.070, 0.070, 0.074), (0.990, 0.084, 0.084)], "li_hood_d", r, 9)
    # leather hood over the whole head, a cape on the neck
    tube("Hood", [(1.302, 0.030, 0.032, -0.012), (1.278, 0.096, 0.104, -0.010), (1.214, 0.138, 0.148, -0.006), (1.120, 0.140, 0.146, -0.004), (1.036, 0.112, 0.116)], "li_hood", r, 14)
    cloth("NeckCape", [(1.080, 0.146, 0.150, -0.006), (1.020, 0.162, 0.158, -0.010), (0.985, 0.172, 0.164, -0.012)], ("li_hood", "li_hood_d"), r, 70, 290, 12, tear=0.012, thick=0.014, seed=3)
    cyl("HoodSeam", 0.012, 0.300, (0, 1.186, -0.006), m("li_hood_d"), r, 5, rot=FWD)
    # the mask: a bent plate that ends in a chin, one slit for both eyes
    prism("Mask", [(0.086, 1.010), (0.150, 1.004), (0.178, 1.060), (0.184, 1.186), (0.158, 1.262), (0.086, 1.270)], 0.122, (0, 0, 0), m("li_steel"), r, 0.018)
    prism("Chin", [(0.144, 0.992), (0.172, 0.990), (0.200, 1.052), (0.186, 1.064), (0.150, 1.050)], 0.070, (0, 0, 0), m("li_iron"), r, 0.008)
    box("Frame", (0.206, 0.086, 0.020), (0, 0.995 + SLIT[1], 0.186), m("li_iron_d"), r, 0.008)
    box("Slit", (0.156, 0.038, 0.014), (0, 0.995 + SLIT[1], 0.195), m("li_slit"), r, 0)
    for sx in (-1, 1):
        cyl("Hinge", 0.036, 0.030, (sx * 0.140, 1.170, 0.050), m("li_iron"), r, 9, rot=SIDE)
        cyl("HingeNut", 0.018, 0.024, (sx * 0.160, 1.170, 0.050), m("li_steel_l"), r, 6, rot=SIDE)
        for i in range(3):
            box("Vent", (0.040, 0.009, 0.012), (sx * 0.056, 1.030 + i * 0.022, 0.184), m("li_iron_d"), r, 0)
        cyl("Rivet", 0.010, 0.012, (sx * 0.092, 1.236, 0.170), m("li_steel_l"), r, 6, rot=FWD)
    # the red bolt he painted on it, over the left eye
    for a, b in (((-0.074, 1.262), (-0.096, 1.218)), ((-0.096, 1.218), (-0.066, 1.214)), ((-0.066, 1.214), (-0.088, 1.176))):
        seg("Bolt", (a[0], a[1], 0.178), (b[0], b[1], 0.190), 0.016, 0.010, m("li_red"), r)
    # a white insulator as a horn on each side: he hears with them
    for sx in (-1, 1):
        for i, k in enumerate((0.030, 0.038, 0.030)):
            cyl("Ear", k, 0.018, (sx * (0.150 + i * 0.022), 1.232 + i * 0.022, -0.030), m("li_white" if i % 2 == 0 else "li_white_d"), r, 9, rot=(0, 0, -45 * sx))


def arm(r, s):
    x = s * 0.300
    tube("Sleeve", [(1.000, 0.052, 0.058), (0.966, 0.084, 0.090), (0.860, 0.078, 0.084), (0.690, 0.062, 0.066)], "li_suit", r, 10, x)
    band(r, 0.850, 0.083, 0.089, 0.038, x, 10)
    box("Pad", (0.030, 0.086, 0.110), (x + s * 0.080, 0.950, 0), m("li_strap_l"), r, 0.012, rot=(0, 0, s * 14))


def elbow(r, s):
    x = s * 0.326
    tube("Forearm", [(0.716, 0.062, 0.066), (0.650, 0.064, 0.068), (0.590, 0.054, 0.056)], "li_suit_d", r, 9, x)
    # long rubber gauntlets
    cloth("Gauntlet", [(0.662, 0.082, 0.086), (0.640, 0.084, 0.088), (0.545, 0.060, 0.062)], ("li_glove", "li_glove_d"), r, n=10, cx=x, thick=0.014)
    ring("Cuff", 0.085, 0.011, (x, 0.657, 0), m("li_glove_d"), r, 'y', 10, 4)


def hand(r, s):
    x, z = s * 0.338, 0.036
    seg("Wrist", (s * 0.334, 0.562, 0.006), (x, 0.508, z - 0.012), 0.070, 0.060, m("li_glove"), r)
    box("Palm", (0.072, 0.100, 0.048), (x, 0.493, z - 0.036), m("li_glove"), r, 0.012)
    for i in range(4):
        cyl("Finger", 0.050 - 0.002 * abs(i - 1), 0.0235, (x, 0.4565 + i * 0.0250, z), m("li_glove" if i % 2 else "li_glove_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.032, 0.538, z - 0.03), (x - s * 0.042, 0.522, z + 0.038), 0.027, 0.027, m("li_glove_d"), r)


def leg(r, s):
    x = s * 0.115
    tube("Thigh", [(0.575, 0.084, 0.092), (0.460, 0.086, 0.092), (0.300, 0.066, 0.072)], "li_suit", r, 10, x)
    cloth("ThighStrap", [(0.500, 0.094, 0.100), (0.464, 0.094, 0.100)], ("li_strap", "li_strap"), r, n=10, cx=x, thick=0.014)
    ringlet(r, (x + s * 0.108, 0.482, 0), 1.0, 'x')


def knee(r, s):
    x = s * 0.118
    tube("Shin", [(0.330, 0.068, 0.074), (0.220, 0.068, 0.074), (0.100, 0.064, 0.070)], "li_suit_d", r, 9, x)
    box("KneePad", (0.090, 0.096, 0.036), (x, 0.316, 0.072), m("li_strap_l"), r, 0.014)
    band(r, 0.246, 0.074, 0.080, 0.030, x, 10)
    cloth("Shaft", [(0.205, 0.080, 0.086), (0.080, 0.076, 0.086)], ("li_boot", "li_boot"), r, n=10, cx=x, thick=0.016)
    # the climbing iron: a bar down the inside of the leg, two straps, a hooked spike
    seg("Iron", (x - s * 0.090, 0.330, 0), (x - s * 0.088, 0.060, 0), 0.012, 0.032, m("li_steel"), r, 0.003)
    for y, k in ((0.292, 0.090), (0.152, 0.096)):
        ring("IronStrap", k, 0.009, (x, y, 0), m("li_strap"), r, 'y', 10, 4)
    seg("Spike", (x - s * 0.088, 0.074, 0), (x - s * 0.110, 0.018, 0.012), 0.018, 0.024, m("li_steel_l"), r, 0.003)


def foot(r, s):
    x = s * 0.122
    prism("Sole", [(-0.100, 0.002), (0.104, 0.002), (0.104, 0.030), (-0.100, 0.034)], 0.066, (x, 0, 0), m("li_iron_d"), r, 0.006)
    prism("Boot", [(-0.094, 0.026), (0.104, 0.023), (0.102, 0.084), (0.046, 0.122), (-0.074, 0.122), (-0.090, 0.086)], (0.062, 0.050, 0.026, 0.122), (x, 0, 0), m("li_boot"), r, 0.012)


def toe(r, s):
    x = s * 0.124
    prism("ToeSole", [(0.090, 0.003), (0.186, 0.008), (0.194, 0.022), (0.190, 0.034), (0.090, 0.031)], 0.062, (x, 0, 0), m("li_iron_d"), r, 0.006)
    prism("ToeCap", [(0.088, 0.027), (0.186, 0.028), (0.176, 0.058), (0.136, 0.078), (0.088, 0.084)], (0.060, 0.042, 0.026, 0.084), (x, 0, 0), m("li_boot_l"), r, 0.010)


def Lineman_Body():
    return common.assemble("Lineman_Body", dict(Pelvis=pelvis, Spine=spine, Chest=chest, Head=head), dict(Arm=arm, Elbow=elbow, Hand=hand, Leg=leg, Knee=knee, Foot=foot, Toe=toe))


def insulator(r, at, k, n=3, axis=FWD):
    for i in range(n):
        cyl("Bell", (0.040 if i % 2 == 0 else 0.030) * k, 0.022 * k, (at[0], at[1], at[2] + i * 0.021 * k), m("li_white" if i % 2 == 0 else "li_white_d"), r, 9, rot=axis)


def Acc_LinemanGun():
    """Longer than he is tall: a hot stick for live wires that throws the current itself. Held like a rifle."""
    r = lp.empty("Acc_LinemanGun")
    prism("Stock", [(-0.330, -0.090), (-0.340, 0.036), (-0.180, 0.044), (0.060, 0.052), (0.060, -0.004), (-0.110, -0.030)], 0.024, (0, 0, 0), m("li_wood"), r, 0.006)
    prism("Pad", [(-0.356, -0.098), (-0.366, 0.044), (-0.336, 0.044), (-0.326, -0.098)], 0.030, (0, 0, 0), m("li_iron_d"), r, 0.004)
    box("Case", (0.078, 0.092, 0.250), (0, 0.052, 0.130), m("li_iron"), r, 0.010)
    box("Plate", (0.088, 0.050, 0.120), (0, 0.056, 0.130), m("li_suit"), r, 0.006)
    box("Gauge", (0.050, 0.040, 0.060), (0, 0.112, 0.090), m("li_steel"), r, 0.006)
    box("GaugeGlass", (0.038, 0.024, 0.010), (0, 0.117, 0.057), m("li_slit"), r, 0)
    # the coil that charges it, in a cage
    for i in range(6):
        ring("Wind", 0.040, 0.010, (0, 0.054, 0.285 + i * 0.026), m("li_copper" if i % 2 else "li_copper_d"), r, 'z', 9, 4)
    for sx in (-1, 1):
        seg("Cage", (sx * 0.052, 0.054, 0.250), (sx * 0.052, 0.054, 0.450), 0.012, 0.016, m("li_steel"), r)
    cyl("Rod", 0.020, 0.640, (0, 0.054, 0.700), m("li_suit_l"), r, 8, 0.017, rot=FWD)
    cyl("Joint", 0.030, 0.036, (0, 0.054, 0.448), m("li_steel"), r, 9, rot=FWD)
    for z in (0.540, 0.600):
        cyl("Mark", 0.0245, 0.022, (0, 0.054, z), m("li_iron_d"), r, 8, rot=FWD)
    insulator(r, (0, 0.054, 0.860), 1.05, 4)
    # two claws that hold the bolt
    cyl("Tip", 0.022, 0.050, (0, 0.054, 0.980), m("li_steel_l"), r, 8, rot=FWD)
    for sy in (-1, 1):
        pipe("Claw", [(0, 0.054 + sy * 0.014, 0.990), (0, 0.054 + sy * 0.054, 1.030), (0, 0.054 + sy * 0.046, 1.090), (0, 0.054 + sy * 0.016, 1.116)], 0.010, m("li_copper"), r, 5)
    cyl("Spark", 0.014, 0.044, (0, 0.054, 1.020), m("li_slit"), r, 6, rot=FWD)
    pipe("Guard", [(0, 0.000, 0.060), (0, -0.050, 0.046), (0, -0.054, -0.006), (0, -0.022, -0.030)], 0.007, m("li_iron"), r, 4)
    pipe("Lead", [(0.034, 0.020, 0.040), (0.070, -0.050, -0.040), (0.066, -0.110, -0.180), (0.028, -0.066, -0.300)], 0.011, m("li_copper"), r, 5)
    lp.empty("MuzzlePoint", U(0, 0.054, 1.120), r)
    return r


def lineman_spurs():
    """The trophy: his two climbing irons, buckled together, an insulator between them."""
    r = lp.empty("lineman_spurs")
    for s, lean in ((-1, 9), (1, -9)):
        x = s * 0.105
        t = math.tan(math.radians(lean))
        seg("Iron", (x, 0.060, 0), (x + t * 0.36, 0.420, 0), 0.022, 0.046, m("li_steel" if s < 0 else "li_steel_l"), r, 0.004)
        seg("Stirrup", (x, 0.068, 0), (x + s * 0.110, 0.050, 0), 0.026, 0.050, m("li_steel"), r, 0.004)
        seg("Spike", (x, 0.074, 0), (x - s * 0.056, 0.000, 0.012), 0.030, 0.034, m("li_iron"), r, 0.004)
        for y in (0.170, 0.360):
            ring("Strap", 0.066, 0.013, (x + s * 0.070 + t * (y - 0.06), y, 0), m("li_hood" if y < 0.3 else "li_strap"), r, 'y', 11, 4)
            box("Buckle", (0.036, 0.034, 0.018), (x + s * 0.070 + t * (y - 0.06), y, 0.074), m("li_band"), r, 0.004)
    for i in range(4):
        cyl("Bell", 0.056 if i % 2 == 0 else 0.042, 0.034, (0, 0.180 + i * 0.033, 0), m("li_white" if i % 2 == 0 else "li_white_d"), r, 11)
    cyl("Pin", 0.014, 0.300, (0, 0.220, 0), m("li_iron"), r, 6)
    pipe("Wire", [(-0.110, 0.300, 0.030), (-0.040, 0.325, 0.060), (0.040, 0.310, 0.060), (0.110, 0.300, 0.030)], 0.011, m("li_copper"), r, 5)
    return r


if __name__ == "__main__":
    common.main("lineman", Lineman_Body, [(Acc_LinemanGun, HAND_R)], [], lineman_spurs, dict(Lineman_Body=8500, Acc_LinemanGun=1700, lineman_spurs=1200),
                hide=("Cheek", "Hub", "Frame", "Wound", "Turn", "Crank", "Lead"), bright=dict(li_iron_d="#30343B"))
