"""The Announcer of the studio: slim, wine-red double-breasted suit, bow tie, silver hair, a smile that never moves and
headphones with a red lamp on each ear. How to start it: common.py. Unity axes (x right, y up, z front).
Announcer_Body       his own body in the rest pose of Character.fbx, one empty per bone, put on by AnnouncerOutfit.cs; the lamps
                     of the headphones glow and are made there (LAMP = AnnouncerOutfit.LampAt)
Acc_AnnouncerStand   the microphone stand, swung like a lever: grip in the origin, microphone along +z, "MuzzlePoint"
Acc_AnnouncerPapers  the news of tonight, in his left hand: grip in the origin, upright
announcer_microphone the trophy, with its icon
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common  # noqa: E402
from common import HAND_L, HAND_R, gear  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402

gear.PAL.update(an_suit="#7A2436", an_suit_d="#551725", an_suit_l="#9A3548", an_shirt="#F2EDE0", an_shirt_d="#CFC8B6", an_black="#1F2024", an_black_l="#3A3C43", an_gold="#D9AE55", an_gold_d="#A27A2E",
                an_skin="#E6C3A6", an_skin_d="#C99E80", an_hair="#D5D8DC", an_hair_d="#A9AEB5", an_red="#D8352B", an_red_d="#97231C", an_steel="#9FA7AF", an_steel_l="#D2D8DD", an_teeth="#FBF8EE",
                an_paper="#EFE8D6", an_paper_d="#CFC5AC", an_ink="#4A4640", an_shoe="#17181B", an_grey="#5C636B")
LAMP = (0.196, 0.115, 0.004)


def pelvis(r):
    tube("Hips", [(0.674, 0.152, 0.122, 0.004), (0.590, 0.158, 0.126), (0.490, 0.130, 0.104)], "an_black", r, 12)
    # the tails of the jacket
    cloth("Jacket", [(0.722, 0.166, 0.138, 0.004), (0.600, 0.186, 0.156), (0.520, 0.196, 0.168)], ("an_suit", "an_suit_d"), r, 14, 346, 14, thick=0.014)
    for sx in (-1, 1):
        box("Pocket", (0.076, 0.022, 0.014), (sx * 0.128, 0.612, 0.128), m("an_suit_l"), r, 0.004, rot=(0, sx * 42, 0))


def spine(r):
    tube("Waist", [(0.862, 0.158, 0.120, 0.004), (0.770, 0.148, 0.116, 0.004), (0.680, 0.160, 0.130, 0.004)], "an_suit", r, 12)
    for sx in (-1, 1):
        for y in (0.752, 0.822):
            cyl("Button", 0.012, 0.014, (sx * 0.044, y, 0.120), m("an_gold"), r, 7, rot=FWD)


def chest(r):
    tube("Ribs", [(1.030, 0.086, 0.082), (0.996, 0.186, 0.118), (0.930, 0.206, 0.136, 0.004), (0.850, 0.180, 0.128, 0.006), (0.785, 0.160, 0.118, 0.004)], "an_suit", r, 14)
    # shirt front, lapels, bow tie
    prism("Shirt", [(0.100, 1.030), (0.112, 0.996), (0.150, 0.930), (0.146, 0.860), (0.090, 0.860)], (0.012, 0.066, 0.860, 1.030), (0, 0, 0), m("an_shirt"), r, 0.004)
    for sx in (-1, 1):
        seg("Lapel", (sx * 0.084, 1.012, 0.100), (sx * 0.074, 0.936, 0.143), 0.060, 0.018, m("an_suit_l"), r, 0.004)
        seg("Lapel", (sx * 0.074, 0.946, 0.143), (sx * 0.014, 0.846, 0.139), 0.050, 0.018, m("an_suit_l"), r, 0.004)
        prism("Bow", [(0.118, 1.006), (0.142, 1.004), (0.142, 1.046), (0.118, 1.044)], 0.026, (sx * 0.036, 0, 0), m("an_black"), r, 0.006)
        prism("Shoulder", [(-0.076, 0.984), (0.076, 0.984), (0.062, 1.024), (-0.062, 1.024)], 0.052, (sx * 0.176, 0, 0), m("an_suit_l"), r, 0.010)
    cyl("Knot", 0.015, 0.030, (0, 1.025, 0.136), m("an_black_l"), r, 7, rot=FWD)
    # handkerchief and a red carnation
    prism("Cloth", [(0.128, 0.912), (0.140, 0.910), (0.136, 0.950), (0.126, 0.944)], 0.026, (0.122, 0, 0), m("an_shirt"), r, 0.002)
    for i in range(5):
        a = math.radians(72 * i)
        cyl("Petal", 0.013, 0.016, (-0.104 + math.sin(a) * 0.014, 0.944 + math.cos(a) * 0.014, 0.146 + 0.0006 * i), m("an_red" if i % 2 else "an_red_d"), r, 6, rot=FWD)
    # transmitter box on his back, an aerial over the shoulder
    box("Pack", (0.190, 0.220, 0.080), (0, 0.880, -0.166), m("an_black_l"), r, 0.012)
    box("PackFace", (0.150, 0.080, 0.012), (0, 0.930, -0.208), m("an_grey"), r, 0.004)
    for i in range(3):
        cyl("Dial", 0.018, 0.018, (-0.048 + 0.048 * i, 0.932, -0.216), m("an_gold" if i != 1 else "an_red"), r, 8, rot=FWD)
        box("Vent", (0.130, 0.009, 0.010), (0, 0.852 - 0.022 * i, -0.208), m("an_black"), r, 0)
    cyl("AerialFoot", 0.014, 0.040, (0.076, 1.000, -0.166), m("an_steel"), r, 7)
    seg("Aerial", (0.076, 1.010, -0.166), (0.120, 1.420, -0.210), 0.008, 0.008, m("an_steel_l"), r)
    cyl("AerialTip", 0.013, 0.024, (0.120, 1.424, -0.210), m("an_red"), r, 6)
    pipe("Cable", [(-0.070, 0.980, -0.190), (-0.140, 1.050, -0.150), (-0.168, 1.080, -0.050)], 0.009, m("an_black"), r, 5)


def head(r):
    tube("Neck", [(1.070, 0.058, 0.062), (0.990, 0.066, 0.070)], "an_skin_d", r, 9)
    cloth("Collar", [(1.058, 0.080, 0.084), (1.016, 0.088, 0.094)], ("an_shirt", "an_shirt_d"), r, 14, 346, 10, thick=0.010)
    tube("Face", [(1.268, 0.070, 0.082), (1.214, 0.108, 0.120), (1.130, 0.112, 0.126, 0.002), (1.064, 0.084, 0.104, 0.012), (1.030, 0.044, 0.058, 0.032)], "an_skin", r, 12)
    # silver hair, combed back in one wave
    tube("Hair", [(1.316, 0.040, 0.060, -0.006), (1.296, 0.098, 0.116, -0.008), (1.232, 0.122, 0.128, -0.014), (1.180, 0.120, 0.110, -0.032), (1.090, 0.092, 0.070, -0.064)], "an_hair", r, 12)
    prism("Wave", [(0.060, 1.262), (0.128, 1.236), (0.146, 1.268), (0.120, 1.318), (0.040, 1.330)], 0.088, (0.010, 0, 0), m("an_hair"), r, 0.018)
    seg("Part", (-0.070, 1.262, 0.118), (-0.082, 1.312, 0.010), 0.014, 0.014, m("an_hair_d"), r)
    for sx in (-1, 1):
        # narrow eyes, high brows
        box("Eye", (0.040, 0.020, 0.012), (sx * 0.046, 1.158, 0.121), m("an_teeth"), r, 0.004, rot=(0, sx * 14, 0))
        box("Pupil", (0.013, 0.020, 0.012), (sx * 0.044, 1.158, 0.124), m("an_black"), r, 0, rot=(0, sx * 14, 0))
        seg("Brow", (sx * 0.022, 1.186, 0.124), (sx * 0.076, 1.198, 0.104), 0.010, 0.014, m("an_hair_d"), r)
        seg("Cheek", (sx * 0.062, 1.116, 0.110), (sx * 0.078, 1.090, 0.092), 0.022, 0.020, m("an_skin_d"), r, 0.004)
        # headphones
        cyl("Cushion", 0.058, 0.034, (sx * 0.130, 1.112, 0.004), m("an_black"), r, 12, rot=SIDE)
        cyl("Cup", 0.054, 0.034, (sx * 0.162, 1.112, 0.004), m("an_red"), r, 12, 0.044, rot=(0, 0, -90 * sx))
        cyl("CupRing", 0.036, 0.014, (sx * 0.182, 1.112, 0.004), m("an_gold"), r, 10, rot=SIDE)
        cyl("Lamp", 0.022, 0.012, (sx * 0.190, 0.995 + LAMP[1], LAMP[2]), m("an_red_d"), r, 8, rot=SIDE)
        seg("Yoke", (sx * 0.150, 1.150, 0.004), (sx * 0.140, 1.240, 0.0), 0.026, 0.012, m("an_steel"), r, 0.003)
    band = [(math.sin(math.radians(a)) * 0.146, 1.232 + math.cos(math.radians(a)) * 0.112, 0.0) for a in range(-90, 91, 30)]
    for p, q in zip(band, band[1:]):
        seg("Band", p, q, 0.034, 0.020, m("an_black_l"), r, 0.004)
    # nose, thin moustache, the smile
    seg("Nose", (0, 1.150, 0.122), (0, 1.108, 0.152), 0.024, 0.026, m("an_skin_d"), r, 0.005)
    box("Mouth", (0.076, 0.026, 0.014), (0, 1.066, 0.116), m("an_black"), r, 0.004)
    box("Teeth", (0.066, 0.016, 0.014), (0, 1.067, 0.119), m("an_teeth"), r, 0.002)
    for sx in (-1, 1):
        seg("Corner", (sx * 0.034, 1.066, 0.117), (sx * 0.052, 1.082, 0.108), 0.012, 0.012, m("an_black"), r)
        seg("Moustache", (sx * 0.003, 1.093, 0.128), (sx * 0.040, 1.087, 0.118), 0.008, 0.010, m("an_hair_d"), r)
    # the little microphone of the headset
    pipe("Boom", [(-0.160, 1.080, 0.020), (-0.150, 1.040, 0.090), (-0.082, 1.032, 0.140)], 0.006, m("an_steel"), r, 5)
    cyl("Foam", 0.016, 0.032, (-0.070, 1.034, 0.144), m("an_black"), r, 8, rot=(0, 60, 90))


def arm(r, s):
    x = s * 0.300
    tube("Sleeve", [(1.000, 0.048, 0.054), (0.966, 0.074, 0.080), (0.860, 0.066, 0.072), (0.690, 0.054, 0.058)], "an_suit", r, 10, x)


def elbow(r, s):
    x = s * 0.326
    tube("Forearm", [(0.716, 0.054, 0.058), (0.650, 0.055, 0.059), (0.592, 0.050, 0.054)], "an_suit", r, 9, x)
    tube("Cuff", [(0.596, 0.043, 0.046), (0.560, 0.044, 0.047)], "an_shirt", r, 9, x)
    cyl("Link", 0.009, 0.014, (x + s * 0.046, 0.574, 0), m("an_gold"), r, 6, rot=SIDE)
    ring("Stripe", 0.056, 0.006, (x, 0.622, 0), m("an_gold_d"), r, 'y', 9, 4)


def hand(r, s):
    x, z = s * 0.338, 0.036
    seg("Wrist", (s * 0.334, 0.566, 0.006), (x, 0.508, z - 0.012), 0.060, 0.050, m("an_shirt_d"), r)
    box("Palm", (0.064, 0.096, 0.044), (x, 0.493, z - 0.034), m("an_shirt"), r, 0.010)
    for i in range(4):
        cyl("Finger", 0.045 - 0.002 * abs(i - 1), 0.0235, (x, 0.4565 + i * 0.0250, z), m("an_shirt" if i % 2 else "an_shirt_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.030, 0.536, z - 0.03), (x - s * 0.038, 0.522, z + 0.036), 0.023, 0.023, m("an_shirt_d"), r)


def leg(r, s):
    x = s * 0.115
    tube("Thigh", [(0.575, 0.072, 0.080), (0.460, 0.072, 0.078), (0.300, 0.056, 0.062)], "an_black", r, 10, x)
    seg("Braid", (x + s * 0.074, 0.560, 0), (x + s * 0.058, 0.305, 0), 0.008, 0.024, m("an_suit"), r)


def knee(r, s):
    x = s * 0.118
    tube("Shin", [(0.330, 0.056, 0.062), (0.220, 0.054, 0.060), (0.096, 0.060, 0.070)], "an_black", r, 9, x)
    seg("Braid", (x + s * 0.057, 0.325, 0), (x + s * 0.060, 0.100, 0), 0.008, 0.024, m("an_suit"), r)
    # white spats
    tube("Spat", [(0.122, 0.050, 0.060), (0.072, 0.058, 0.076, 0.004)], "an_shirt", r, 9, x)


def foot(r, s):
    x = s * 0.122
    prism("Sole", [(-0.090, 0.002), (0.104, 0.002), (0.104, 0.022), (-0.090, 0.028)], 0.052, (x, 0, 0), m("an_suit_d"), r, 0.005)
    prism("Shoe", [(-0.086, 0.020), (0.104, 0.017), (0.102, 0.062), (0.046, 0.094), (-0.066, 0.094), (-0.084, 0.070)], (0.050, 0.042, 0.022, 0.094), (x, 0, 0), m("an_shoe"), r, 0.010)


def toe(r, s):
    x = s * 0.124
    prism("ToeSole", [(0.090, 0.003), (0.196, 0.006), (0.206, 0.016), (0.200, 0.026), (0.090, 0.023)], 0.048, (x, 0, 0), m("an_suit_d"), r, 0.005)
    prism("ToeCap", [(0.088, 0.019), (0.198, 0.020), (0.186, 0.044), (0.140, 0.058), (0.088, 0.062)], (0.046, 0.030, 0.019, 0.062), (x, 0, 0), m("an_shoe"), r, 0.009)


def Announcer_Body():
    return common.assemble("Announcer_Body", dict(Pelvis=pelvis, Spine=spine, Chest=chest, Head=head), dict(Arm=arm, Elbow=elbow, Hand=hand, Leg=leg, Knee=knee, Foot=foot, Toe=toe))


def microphone(r, at, k, upright):
    """An old broadcast microphone, long and rounded, ribs across the front. Built upright; upright=False: laid along +z."""
    g = lp.empty("Mic", (0, 0, 0), r)
    rows = [(0.150, 0.026, 0.022), (0.134, 0.056, 0.044), (0.080, 0.070, 0.054), (-0.020, 0.070, 0.054), (-0.080, 0.056, 0.044), (-0.096, 0.030, 0.026)]
    tube("Shell", [(y * k, a * k, b * k) for y, a, b in rows], "an_steel", g, 12)
    for i, y in enumerate((-0.044, -0.008, 0.028, 0.064, 0.100)):
        w = 0.0745 if i < 4 else 0.069
        cloth("Rib", [((y + 0.009) * k, w * k, (w - 0.015) * k), ((y - 0.009) * k, w * k, (w - 0.015) * k)], ("an_steel_l", "an_steel"), g, n=12, thick=0.008 * k)
    for sz in (-1, 1):
        box("Spine", (0.020 * k, 0.190 * k, 0.012 * k), (0, 0.024 * k, sz * 0.060 * k), m("an_steel_l"), g, 0.003 * k)
        box("Badge", (0.070 * k, 0.026 * k, 0.012 * k), (0, 0.046 * k, sz * 0.066 * k), m("an_red"), g, 0.004 * k)
    if not upright:
        g.rotation_euler.x = math.radians(90)
    g.location = U(*at)
    return g


def Acc_AnnouncerStand():
    r = lp.empty("Acc_AnnouncerStand")
    cyl("Pole", 0.014, 1.100, (0, 0, 0.190), m("an_steel"), r, 8, rot=FWD)
    cyl("Sleeve", 0.021, 0.420, (0, 0, -0.060), m("an_black_l"), r, 8, rot=FWD)
    cyl("Clutch", 0.030, 0.050, (0, 0, 0.170), m("an_gold"), r, 8, rot=FWD)
    seg("Wing", (0, 0.020, 0.170), (0, 0.060, 0.170), 0.012, 0.026, m("an_gold_d"), r, 0.003)
    # the round foot, cast iron: this is the end that hurts
    cyl("Foot", 0.128, 0.026, (0, 0, -0.392), m("an_black"), r, 14, 0.110, rot=FWD)
    ring("FootRim", 0.124, 0.011, (0, 0, -0.400), m("an_gold_d"), r, 'z', 14, 4)
    cyl("FootHub", 0.040, 0.050, (0, 0, -0.360), m("an_black_l"), r, 9, 0.024, rot=FWD)
    # fork and microphone
    cyl("Joint", 0.026, 0.044, (0, 0, 0.750), m("an_gold"), r, 8, rot=FWD)
    for sx in (-1, 1):
        pipe("Fork", [(0, 0, 0.768), (sx * 0.074, 0, 0.792), (sx * 0.090, 0, 0.850), (sx * 0.084, 0, 0.900)], 0.009, m("an_steel_l"), r, 5)
    microphone(r, (0, 0, 0.900), 1.12, False)
    pipe("Cable", [(0, -0.020, 0.760), (0.034, -0.050, 0.560), (-0.026, -0.030, 0.380), (0.030, -0.034, 0.240), (0.016, -0.026, 0.120)], 0.008, m("an_red_d"), r, 5)
    lp.empty("MuzzlePoint", U(0, 0, 1.080), r)
    return r


def Acc_AnnouncerPapers():
    r = lp.empty("Acc_AnnouncerPapers")
    box("Board", (0.210, 0.290, 0.012), (0, 0.070, 0.026), m("an_suit_d"), r, 0.004, rot=(-16, 0, 0))
    for i in range(3):
        box("Sheet", (0.186, 0.256, 0.004), (0.004 * i, 0.066 - 0.004 * i, 0.012 - 0.006 * i), m("an_paper" if i % 2 == 0 else "an_paper_d"), r, 0, rot=(-16, 0, 3 * (i - 1)))
    for i in range(5):
        box("Line", (0.130 - 0.024 * (i % 2), 0.009, 0.003), (-0.012 * (i % 2), 0.130 - 0.034 * i, -0.0268 + 0.00975 * i), m("an_ink"), r, 0, rot=(-16, 0, 3))
    box("Clip", (0.074, 0.030, 0.026), (0, 0.206, -0.012), m("an_gold"), r, 0.005, rot=(-16, 0, 0))
    return r


def announcer_microphone():
    """The trophy: his microphone on a little stand, the badge still red."""
    r = lp.empty("announcer_microphone")
    cyl("Foot", 0.120, 0.034, (0, 0.017, 0), m("an_black"), r, 14, 0.100)
    ring("Rim", 0.116, 0.010, (0, 0.012, 0), m("an_gold"), r, 'y', 14, 4)
    cyl("Post", 0.016, 0.130, (0, 0.095, 0), m("an_steel"), r, 8)
    cyl("Joint", 0.028, 0.032, (0, 0.160, 0), m("an_gold"), r, 8)
    for sx in (-1, 1):
        pipe("Fork", [(0, 0.168, 0), (sx * 0.104, 0.190, 0), (sx * 0.124, 0.250, 0), (sx * 0.116, 0.320, 0)], 0.011, m("an_steel_l"), r, 5)
    microphone(r, (0, 0.310, 0), 1.55, True)
    pipe("Cable", [(0, 0.080, -0.020), (0.060, 0.020, -0.120), (0.150, 0.010, -0.090), (0.190, 0.010, 0.010)], 0.009, m("an_red_d"), r, 5)
    return r


if __name__ == "__main__":
    common.main("announcer", Announcer_Body, [(Acc_AnnouncerStand, HAND_R), (Acc_AnnouncerPapers, HAND_L)], [], announcer_microphone,
                dict(Announcer_Body=8500, Acc_AnnouncerStand=1900, Acc_AnnouncerPapers=500, announcer_microphone=1700), hide=("Pack", "Dial", "Vent", "Aerial"), face_y=1.13)
