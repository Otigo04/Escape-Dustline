"""Icons of the second wave of goods and gear (tools/economy/data3.js). Headless, look and renderer from make_industrial_gear.py:

    blender -b --factory-startup --python tools/blender/make_goods2.py -- [--only a,b] [--out folder] [--worn sheet.png]

Goods are small models in Unity axes (x right, y up, z front), used for the picture only: on the ground they borrow the
model of a similar item (gen-cs.js). Gear is not modelled here: the icon shows the very part the character wears
(Character.fbx, char_gear.py) in the color of the item, by the rule of GearLooks.Tint. --worn renders the character
wearing every piece. Output: Assets/_Project/UI/Icons/<id>.png, 512, transparent.
"""
import json
import math
import os
import subprocess
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lp  # noqa: E402
import make_industrial_gear as gear  # noqa: E402
from make_industrial_gear import FWD, SIDE, bolts, pipe, ring, shell  # noqa: E402
from kit2.bev import blob, box, cyl, prism  # noqa: E402

gear.PAL.update(
    gold="#D9A53A", gold_l="#F0C65E", gold_d="#A87824", silver="#B9C0C4", silver_d="#858E94", brass="#B98A3C", wood="#7A4E2E", wood_d="#54351F",
    white="#DAD6C8", paper="#D3C39B", ruby="#C22A3E", ruby_l="#E2566A", crystal="#A9DCE6", crystal_d="#6FB0C2", crystal_l="#D8F3F6", teal="#3E7F7B",
    pink="#C98A93", amber="#D9822B", screen="#86A868", snow="#EEF1EF", pine="#3F6B45", marble="#CFCBC0", marble_d="#A7A296", skin="#C99A76",
    ribbon="#3F5E8C", green="#5E7F4A", orange="#D9722E")
m = gear.m


def root(name):
    return lp.empty(name)


# ---------------------------------------------------------------- barter goods

def dead_flashlight():
    r = root("dead_flashlight")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 0, 40))
    cyl("Body", 0.05, 0.3, (0, 0.1, 0), m('steel_d'), t, 10, rot=FWD)
    cyl("Head", 0.055, 0.1, (0, 0.1, 0.2), m('yellow'), t, 10, r2=0.09, rot=FWD)
    cyl("Rim", 0.096, 0.03, (0, 0.1, 0.262), m('steel'), t, 10, rot=FWD)
    cyl("Glass", 0.078, 0.012, (0, 0.1, 0.28), m('white'), t, 10, rot=FWD)
    for z in (-0.12, 0.13):
        cyl("Band", 0.056, 0.03, (0, 0.1, z), m('yellow'), t, 10, rot=FWD)
    box("Switch", (0.03, 0.02, 0.06), (0, 0.155, 0.04), m('red'), t, 0.004)
    # the crack in the glass
    for a, x, y in ((30, -0.02, 0.12), (-40, 0.018, 0.1), (75, 0.0, 0.07)):
        box("Crack", (0.07, 0.008, 0.006), (x, y, 0.288), m('black'), t, 0, rot=(0, 0, a))
    return r


def padlock():
    r = root("padlock")
    box("Body", (0.3, 0.24, 0.1), (0, 0.12, 0), m('brass'), r, 0.024)
    box("Band", (0.306, 0.05, 0.106), (0, 0.2, 0), m('gold_d'), r, 0.01)
    pts = [(-0.095, 0.2, 0), (-0.095, 0.33, 0)] + [(0.095 * math.cos(math.radians(a)), 0.34 + 0.095 * math.sin(math.radians(a)), 0) for a in (150, 120, 90, 60, 30)] + [(0.095, 0.33, 0), (0.095, 0.2, 0)]
    pipe("Shackle", pts, 0.026, m('silver'), r, 8)
    cyl("Plate", 0.05, 0.02, (0, 0.105, 0.052), m('steel_d'), r, 10, rot=FWD)
    cyl("Hole", 0.018, 0.02, (0, 0.115, 0.058), m('black'), r, 8, rot=FWD)
    box("Slot", (0.014, 0.05, 0.02), (0, 0.092, 0.0575), m('black'), r, 0)
    return r


def paint_can():
    r = root("paint_can")
    cyl("Can", 0.15, 0.28, (0, 0.14, 0), m('silver'), r, 14)
    cyl("Label", 0.154, 0.16, (0, 0.13, 0), m('white'), r, 14)
    cyl("Stripe", 0.157, 0.05, (0, 0.13, 0), m('red'), r, 14)
    cyl("Rim", 0.158, 0.025, (0, 0.285, 0), m('silver_d'), r, 14)
    cyl("Paint", 0.135, 0.012, (0, 0.296, 0), m('red'), r, 14)
    for x, h, z in ((-0.05, 0.14, 0.149), (0.0, 0.2, 0.156), (0.055, 0.1, 0.147)):
        box("Drip", (0.034, h, 0.022), (x, 0.295 - h / 2, z), m('red'), r, 0.008)
    pipe("Handle", [(0.16 * math.cos(math.radians(a)), 0.25 + 0.2 * math.sin(math.radians(a)), -0.02) for a in range(0, 181, 20)], 0.008, m('steel_d'), r, 5)
    return r


def rope_coil():
    r = root("rope_coil")
    for i in range(5):
        ring("Turn", 0.17 + 0.012 * (i % 2), 0.034, (0.006 * (i % 3), 0.035 + 0.055 * i, 0.004 * i), m('paper') if i % 2 else m('cloth'), r, 'y', 16, 7)
    for a in (35, 215):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        box("Tie", (0.1, 0.32, 0.05), (c * 0.175, 0.15, s * 0.175), m('red'), r, 0.012, rot_y=-a)
    pipe("End", [(0.17, 0.26, 0.05), (0.24, 0.22, 0.14), (0.24, 0.1, 0.2), (0.2, 0.03, 0.26)], 0.03, m('paper'), r, 7)
    return r


def hammer():
    r = root("hammer")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -38, 0))
    cyl("Shaft", 0.024, 0.34, (0, 0.27, 0), m('wood'), t, 8)
    cyl("Grip", 0.034, 0.2, (0, 0.1, 0), m('red'), t, 8, bevel=0.008)
    box("Head", (0.12, 0.07, 0.07), (0, 0.46, 0), m('steel_l'), t, 0.012)
    cyl("Neck", 0.028, 0.07, (0.085, 0.46, 0), m('steel'), t, 8, rot=SIDE)
    cyl("Face", 0.044, 0.045, (0.135, 0.46, 0), m('steel_l'), t, 8, rot=SIDE)
    for z in (-0.022, 0.022):
        pipe("Claw", [(-0.05, 0.465, z * 0.7), (-0.12, 0.455, z), (-0.17, 0.42, z * 1.3), (-0.2, 0.37, z * 1.5)], 0.017, m('steel'), t, 5)
    return r


def video_tape():
    r = root("video_tape")
    t = lp.empty("Pad", (0, 0, 0), r, (-14, 0, 0))
    box("Case", (0.42, 0.24, 0.06), (0, 0.14, 0), m('black'), t, 0.012)
    box("Label", (0.38, 0.06, 0.066), (0, 0.226, 0), m('white'), t, 0.004)
    for i, w in enumerate((0.14, 0.1)):
        box("Line", (w, 0.009, 0.0705), (-0.09 + 0.17 * i, 0.226, 0), m('red'), t, 0)
    box("Window", (0.3, 0.105, 0.064), (0, 0.13, 0), m('steel_d'), t, 0.004)
    for x in (-0.085, 0.085):
        cyl("Reel", 0.045, 0.068, (x, 0.13, 0), m('wood'), t, 12, rot=FWD)
        cyl("Hub", 0.024, 0.074, (x, 0.13, 0), m('white'), t, 6, rot=FWD)
    return r


def alarm_clock():
    r = root("alarm_clock")
    cyl("Body", 0.17, 0.11, (0, 0.24, 0), m('teal'), r, 16, bevel=0.014, rot=FWD)
    cyl("Rim", 0.178, 0.03, (0, 0.24, 0.05), m('silver'), r, 16, rot=FWD)
    cyl("Face", 0.148, 0.02, (0, 0.24, 0.06), m('white'), r, 16, rot=FWD)
    box("Hour", (0.018, 0.075, 0.008), (0, 0.205, 0.075), m('black'), r, 0)
    box("Minute", (0.014, 0.11, 0.008), (0, 0.29, 0.0755), m('black'), r, 0)
    for a in range(0, 360, 90):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        box("Tick", (0.016, 0.016, 0.008), (c * 0.125, 0.24 + s * 0.125, 0.0725), m('red'), r, 0)
    for k in (-1, 1):
        blob("Bell", (0.072, 0.06, 0.072), (k * 0.1, 0.43, 0), [m('brass'), m('gold'), m('gold_l')], r, 3, 0.0, 2, rot=(0, 0, -k * 24))
        cyl("Leg", 0.016, 0.09, (k * 0.1, 0.05, 0.02), m('silver_d'), r, 6, rot=(0, 0, k * 26))
    cyl("Clapper", 0.013, 0.08, (0, 0.43, 0), m('silver_d'), r, 6)
    box("Hit", (0.04, 0.034, 0.034), (0, 0.475, 0), m('silver'), r, 0.006)
    return r


def pill_bottle():
    r = root("pill_bottle")
    cyl("Bottle", 0.11, 0.24, (0, 0.12, 0), m('amber'), r, 14, bevel=0.012)
    cyl("Label", 0.1135, 0.13, (0, 0.115, 0), m('white'), r, 14)
    box("Cross", (0.07, 0.022, 0.012), (0, 0.12, 0.112), m('red'), r, 0)
    box("Cross", (0.022, 0.07, 0.0135), (0, 0.12, 0.112), m('red'), r, 0)
    cyl("Cap", 0.12, 0.075, (0, 0.275, 0), m('snow'), r, 14, bevel=0.01)
    for a in range(0, 360, 30):
        box("Rib", (0.014, 0.055, 0.014), (0.119 * math.sin(math.radians(a)), 0.272, 0.119 * math.cos(math.radians(a))), m('white'), r, 0, rot_y=a)
    for x, z, a, c in ((0.17, 0.1, 20, 'red'), (-0.16, 0.13, -50, 'ribbon'), (0.06, 0.2, 80, 'snow')):
        cyl("Pill", 0.026, 0.075, (x, 0.026, z), m(c), r, 8, bevel=0.008, rot=(90, a, 0))
    return r


def thermos():
    r = root("thermos")
    cyl("Body", 0.1, 0.36, (0, 0.2, 0), m('green'), r, 12, bevel=0.01)
    for y in (0.03, 0.37):
        cyl("Band", 0.106, 0.035, (0, y, 0), m('silver'), r, 12)
    cyl("Neck", 0.082, 0.05, (0, 0.41, 0), m('silver_d'), r, 12)
    cyl("Cup", 0.094, 0.11, (0, 0.48, 0), m('silver'), r, 12, r2=0.078, bevel=0.01)
    pipe("Handle", [(0.095, 0.32, 0), (0.17, 0.31, 0), (0.18, 0.2, 0), (0.17, 0.11, 0), (0.095, 0.1, 0)], 0.017, m('black'), r, 6)
    box("Dent", (0.05, 0.08, 0.012), (-0.035, 0.24, 0.098), m('pine'), r, 0.004, rot=(0, -18, 12))
    return r


def engine_piston():
    r = root("engine_piston")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 20, 0))
    cyl("Crown", 0.14, 0.2, (0, 0.42, 0), m('steel_l'), t, 14, bevel=0.01)
    for y in (0.48, 0.45, 0.42):
        cyl("Groove", 0.143, 0.011, (0, y, 0), m('black'), t, 14)
    cyl("Pin", 0.036, 0.292, (0, 0.375, 0), m('steel_d'), t, 10, rot=FWD)
    prism("Rod", [(-0.035, 0.1), (0.035, 0.1), (0.028, 0.34), (-0.028, 0.34)], 0.04, (0, 0, 0), m('steel'), t, 0.008)
    ring("Big end", 0.075, 0.032, (0, 0.06, 0), m('steel'), t, 'z', 12, 6)
    for x in (-0.1, 0.1):
        cyl("Bolt", 0.018, 0.09, (x, 0.06, 0), m('rust_l'), t, 6)
    return r


def walkie_talkie():
    r = root("walkie_talkie")
    box("Body", (0.18, 0.36, 0.09), (0, 0.18, 0), m('olive'), r, 0.02)
    box("Front", (0.15, 0.13, 0.1), (0, 0.105, 0), m('black'), r, 0.008)
    for i in range(4):
        box("Slot", (0.11, 0.01, 0.106), (0, 0.065 + 0.027 * i, 0), m('steel'), r, 0)
    box("Screen", (0.12, 0.055, 0.098), (0, 0.255, 0), m('screen'), r, 0.004)
    cyl("Antenna", 0.018, 0.24, (-0.06, 0.47, 0), m('black'), r, 8, r2=0.012)
    cyl("Knob", 0.026, 0.04, (0.035, 0.38, 0), m('steel_d'), r, 8)
    cyl("Knob", 0.018, 0.034, (0.075, 0.375, 0), m('red'), r, 8)
    box("Talk", (0.02, 0.09, 0.05), (0.094, 0.24, 0), m('orange'), r, 0.006)
    return r


def stethoscope():
    r = root("stethoscope")
    loop = [(-0.13, 0.52, 0), (-0.145, 0.42, 0), (-0.1, 0.33, 0), (0.0, 0.27, 0.01), (0.1, 0.33, 0), (0.145, 0.42, 0), (0.13, 0.52, 0)]
    pipe("Yoke", loop, 0.015, m('silver'), r, 6)
    for k in (-1, 1):
        pipe("Ear", [(k * 0.13, 0.51, 0), (k * 0.09, 0.57, 0)], 0.013, m('silver'), r, 6)
        blob("Tip", (0.026, 0.026, 0.026), (k * 0.08, 0.585, 0), m('black'), r, 1, 0.0, 1)
    pipe("Hose", [(0, 0.28, 0.01), (0.0, 0.2, 0.02), (-0.07, 0.12, 0.03), (-0.17, 0.12, 0.03), (-0.2, 0.05, 0.03), (-0.12, 0.0, 0.03), (0.0, 0.01, 0.03), (0.08, 0.06, 0.03)], 0.02, m('ruby'), r, 7)
    cyl("Bell", 0.078, 0.036, (0.13, 0.085, 0.04), m('silver'), r, 14, bevel=0.008, rot=FWD)
    cyl("Skin", 0.06, 0.012, (0.13, 0.085, 0.062), m('white'), r, 14, rot=FWD)
    return r


def map_case():
    r = root("map_case")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 30, 0))
    cyl("Tube", 0.08, 0.36, (0, 0.24, 0), m('leather'), t, 12)
    cyl("Low cap", 0.09, 0.07, (0, 0.05, 0), m('wood_d'), t, 12, bevel=0.01)
    cyl("Roll", 0.062, 0.12, (0, 0.47, 0), m('paper'), t, 12)
    cyl("Roll", 0.04, 0.03, (0.006, 0.53, 0), m('white'), t, 10)
    cyl("Rim", 0.088, 0.035, (0, 0.415, 0), m('wood_d'), t, 12)
    for y in (0.14, 0.34):
        cyl("Belt", 0.0835, 0.03, (0, y, 0), m('brass'), t, 12)
    pipe("Strap", [(0.07, 0.4, 0), (0.17, 0.36, 0.02), (0.2, 0.24, 0.03), (0.17, 0.1, 0.02), (0.08, 0.06, 0)], 0.014, m('wood_d'), t, 5)
    box("Stamp", (0.05, 0.07, 0.01), (0, 0.24, 0.08), m('red'), t, 0.002)
    return r


def geiger_counter():
    r = root("geiger_counter")
    box("Box", (0.3, 0.17, 0.2), (0, 0.105, 0), m('yellow'), r, 0.02)
    box("Base", (0.31, 0.035, 0.21), (0, 0.02, 0), m('black'), r, 0.006)
    box("Dial", (0.14, 0.09, 0.014), (-0.05, 0.125, 0.1), m('white'), r, 0.004)
    box("Needle", (0.01, 0.07, 0.008), (-0.035, 0.122, 0.11), m('red'), r, 0, rot=(0, 0, -28))
    for i, c in enumerate(('green', 'yellow', 'red')):
        box("Zone", (0.036, 0.014, 0.007), (-0.09 + 0.04 * i, 0.156, 0.1085), m(c), r, 0)
    cyl("Knob", 0.026, 0.03, (0.085, 0.13, 0.11), m('black'), r, 8, rot=FWD)
    cyl("Lamp", 0.014, 0.02, (0.085, 0.075, 0.105), m('red'), r, 8, rot=FWD)
    pipe("Handle", [(-0.1, 0.18, 0), (-0.1, 0.27, 0), (0.1, 0.27, 0), (0.1, 0.18, 0)], 0.015, m('steel_d'), r, 6)
    cyl("Probe", 0.032, 0.24, (0.235, 0.17, 0.03), m('silver'), r, 10, bevel=0.006, rot=(0, 0, 14))
    cyl("Probe grip", 0.036, 0.08, (0.215, 0.25, 0.03), m('black'), r, 10, rot=(0, 0, 14))
    pipe("Cable", [(0.205, 0.29, 0.03), (0.18, 0.35, 0.02), (0.13, 0.33, 0.0), (0.12, 0.2, -0.02)], 0.01, m('black'), r, 5)
    return r


def microscope():
    r = root("microscope")
    box("Foot", (0.24, 0.045, 0.3), (0, 0.022, 0), m('steel_d'), r, 0.012)
    prism("Arm", [(-0.13, 0.04), (-0.05, 0.04), (-0.07, 0.2), (-0.06, 0.34), (0.0, 0.42), (-0.05, 0.46), (-0.14, 0.38), (-0.16, 0.2)], 0.035, (0, 0, 0), m('white'), r, 0.01)
    box("Stage", (0.2, 0.024, 0.18), (0, 0.17, 0.04), m('black'), r, 0.004)
    box("Slide", (0.12, 0.008, 0.04), (0, 0.187, 0.05), m('crystal'), r, 0)
    cyl("Lamp", 0.036, 0.06, (0, 0.075, 0.05), m('silver'), r, 10)
    cyl("Tube", 0.042, 0.22, (0, 0.38, 0.035), m('white'), r, 10, rot=(-16, 0, 0))
    cyl("Eye", 0.034, 0.09, (0, 0.53, -0.008), m('black'), r, 10, rot=(-16, 0, 0))
    cyl("Turret", 0.05, 0.03, (0, 0.272, 0.066), m('silver_d'), r, 10, rot=(-16, 0, 0))
    cyl("Lens", 0.022, 0.06, (0, 0.235, 0.076), m('brass'), r, 8, rot=(-16, 0, 0))
    for x in (-0.055, 0.055):
        cyl("Focus", 0.042, 0.035, (x, 0.29, -0.1), m('steel_d'), r, 10, rot=SIDE)
    return r


def pocket_generator():
    r = root("pocket_generator")
    box("Tank", (0.36, 0.1, 0.24), (0, 0.32, 0), m('red'), r, 0.024)
    cyl("Cap", 0.036, 0.03, (0.09, 0.382, 0), m('black'), r, 8)
    box("Motor", (0.2, 0.2, 0.2), (-0.075, 0.16, 0), m('steel'), r, 0.012)
    for i in range(4):
        box("Fin", (0.205, 0.014, 0.225), (-0.075, 0.095 + 0.042 * i, 0), m('steel_d'), r, 0)
    cyl("Coil", 0.085, 0.13, (0.09, 0.16, 0), m('steel_d'), r, 12, rot=SIDE)
    box("Panel", (0.12, 0.13, 0.03), (0.1, 0.16, 0.1), m('black'), r, 0.006)
    for x in (0.075, 0.125):
        cyl("Socket", 0.02, 0.012, (x, 0.18, 0.118), m('white'), r, 8, rot=FWD)
    box("Switch", (0.03, 0.02, 0.014), (0.1, 0.12, 0.117), m('orange'), r, 0)
    for z in (-0.14, 0.14):
        pipe("Frame", [(-0.21, 0.02, z), (-0.21, 0.42, z), (0.21, 0.42, z), (0.21, 0.02, z)], 0.017, m('yellow'), r, 6, True)
    for x in (-0.21, 0.21):
        for y in (0.02, 0.42):
            cyl("Bar", 0.015, 0.28, (x, y, 0), m('yellow'), r, 6, rot=FWD)
    return r


def satellite_receiver():
    r = root("satellite_receiver")
    box("Box", (0.3, 0.13, 0.22), (0, 0.075, 0), m('steel_d'), r, 0.014)
    box("Screen", (0.12, 0.06, 0.012), (-0.06, 0.08, 0.11), m('volt'), r, 0.002)
    for i, c in enumerate(('red', 'yellow', 'green')):
        cyl("Light", 0.011, 0.012, (0.04 + 0.035 * i, 0.1, 0.112), m(c), r, 6, rot=FWD)
    box("Keys", (0.09, 0.026, 0.012), (0.075, 0.055, 0.11), m('white'), r, 0.002)
    cyl("Mast", 0.02, 0.16, (0, 0.2, -0.02), m('silver_d'), r, 8)
    d = lp.empty("Pad", gear.U(0, 0.38, 0.0), r, (0, 0, 0))
    for i, (rad_, z, h) in enumerate(((0.07, -0.05, 0.03), (0.14, -0.028, 0.03), (0.2, 0.004, 0.03))):
        cyl("Dish", rad_, h, (0, 0, z), m(('silver_d', 'silver', 'white')[i]), d, 14, r2=rad_ + 0.03, rot=(62, 0, 0))
    cyl("Horn", 0.01, 0.2, (0, 0.05, 0.09), m('steel_d'), d, 6, rot=(62, 0, 0))
    cyl("Feed", 0.026, 0.04, (0, 0.1, 0.18), m('orange'), d, 8, rot=(62, 0, 0))
    return r


# ---------------------------------------------------------------- valuables

def _die(r, size, at, turn, key):
    d = lp.empty("Pad", gear.U(*at), r, (0, 0, turn))
    h = size / 2
    box("Die", (size, size, size), (0, 0, 0), m(key), d, size * 0.12)
    s, dot = size * 0.26, lambda x, y, z, rot: cyl("Dot", size * 0.085, 0.01, (x, y, z), m('white'), d, 8, rot=rot)
    for x, y in ((-s, -s), (s, s), (-s, s), (s, -s), (0, 0)):
        dot(x, y, h, FWD)
    for x, z in ((-s, -s), (s, s)):
        dot(x, h, z, None)
    for y, z in ((-s, -s), (s, s), (-s, s), (s, -s)):
        dot(-h, y, z, SIDE)
        dot(h, y, z, SIDE)


def lucky_dice():
    r = root("lucky_dice")
    _die(r, 0.22, (-0.1, 0.11, 0.0), 18, 'ruby')
    _die(r, 0.22, (0.14, 0.11, 0.09), -28, 'ruby')
    _die(r, 0.2, (0.02, 0.32, 0.03), 40, 'gold')
    return r


def snow_globe():
    r = root("snow_globe")
    cyl("Foot", 0.17, 0.07, (0, 0.035, 0), m('wood_d'), r, 12, r2=0.15, bevel=0.01)
    cyl("Band", 0.145, 0.03, (0, 0.085, 0), m('gold'), r, 12)
    blob("Glass", (0.175, 0.175, 0.175), (0, 0.24, 0), [m('crystal_d'), m('crystal'), m('crystal_l')], r, 2, 0.0, 2)
    # painted on the front of the glass: hill, tree, house and flakes
    blob("Hill", (0.13, 0.05, 0.06), (0, 0.155, 0.115), m('snow'), r, 5, 0.05, 1)
    for i in range(3):
        cyl("Tree", 0.052 - 0.012 * i, 0.06, (-0.05, 0.215 + 0.038 * i, 0.155), m('pine'), r, 6, r2=0.008)
    box("House", (0.07, 0.06, 0.05), (0.052, 0.21, 0.15), m('red'), r, 0.002)
    prism("Roof", [(-0.04, 0.0), (0.04, 0.0), (0.0, 0.04)], 0.045, (0.052, 0.24, 0.15), m('snow'), r)
    for x, y, z in ((-0.02, 0.34, 0.145), (0.07, 0.32, 0.14), (-0.1, 0.3, 0.13), (0.02, 0.28, 0.172)):
        blob("Flake", (0.012, 0.012, 0.012), (x, y, z), m('snow'), r, 1, 0.0, 1)
    return r


def bowling_trophy():
    r = root("bowling_trophy")
    box("Base", (0.26, 0.09, 0.2), (0, 0.045, 0), m('wood_d'), r, 0.012)
    box("Plate", (0.15, 0.04, 0.012), (0, 0.048, 0.1), m('gold_l'), r, 0.002)
    box("Step", (0.19, 0.05, 0.15), (0, 0.115, 0), m('wood'), r, 0.01)
    rows = [(0.14, 0.04), (0.19, 0.062), (0.27, 0.078), (0.35, 0.066), (0.42, 0.036), (0.47, 0.036), (0.52, 0.046), (0.56, 0.038), (0.585, 0.014)]
    shell("Pin", [(y, q, q, 0.0) for y, q in rows], m('gold'), r, 12, cap=True)
    for y in (0.432, 0.458):
        cyl("Stripe", 0.0385, 0.012, (0, y, 0), m('red'), r, 12)
    blob("Ball", (0.075, 0.075, 0.075), (0.075, 0.205, 0.075), [m('gold_d'), m('gold'), m('gold_l')], r, 1, 0.0, 2)
    return r


def perfume_bottle():
    r = root("perfume_bottle")
    box("Bottle", (0.24, 0.22, 0.12), (0, 0.11, 0), m('pink'), r, 0.03)
    box("Label", (0.12, 0.09, 0.01), (0, 0.11, 0.062), m('gold_l'), r, 0.002)
    box("Mark", (0.05, 0.05, 0.008), (0, 0.11, 0.068), m('ruby'), r, 0, rot=(0, 0, 45))
    cyl("Collar", 0.045, 0.04, (0, 0.24, 0), m('gold'), r, 10)
    cyl("Head", 0.034, 0.05, (0, 0.285, 0), m('gold_l'), r, 10)
    pipe("Hose", [(0.03, 0.29, 0), (0.11, 0.31, 0.01), (0.17, 0.27, 0.02), (0.2, 0.22, 0.03)], 0.012, m('gold_d'), r, 6)
    blob("Pump", (0.06, 0.05, 0.05), (0.215, 0.175, 0.035), [m('ruby'), m('ruby'), m('ruby_l')], r, 4, 0.0, 2)
    cyl("Nozzle", 0.012, 0.04, (-0.045, 0.29, 0), m('gold_d'), r, 6, rot=SIDE)
    return r


def gold_tooth():
    r = root("gold_tooth")
    g = [m('gold_d'), m('gold'), m('gold_l')]
    prism("Crown", [(-0.1, 0.24), (0.1, 0.24), (0.125, 0.36), (0.1, 0.43), (0.045, 0.41), (0.0, 0.385), (-0.045, 0.41), (-0.1, 0.43), (-0.125, 0.36)], 0.105, (0, 0, 0), g[1], r, 0.03, rot_y=90)
    for k in (-1, 1):
        cyl("Root", 0.028, 0.24, (k * 0.068, 0.13, 0), g[1], r, 8, r2=0.062, rot=(0, 0, -k * 7))
    box("Shine", (0.022, 0.09, 0.01), (-0.065, 0.33, 0.106), m('snow'), r, 0.004, rot=(0, 0, 12))
    return r


def brass_compass():
    r = root("brass_compass")
    t = lp.empty("Pad", (0, 0, 0), r, (-38, 0, 0))
    cyl("Case", 0.18, 0.06, (0, 0.2, 0), m('brass'), t, 16, bevel=0.012, rot=FWD)
    cyl("Rim", 0.172, 0.02, (0, 0.2, 0.034), m('gold_l'), t, 16, rot=FWD)
    cyl("Face", 0.142, 0.01, (0, 0.2, 0.042), m('white'), t, 16, rot=FWD)
    for a in range(0, 360, 45):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        box("Tick", (0.012, 0.03 if a % 90 == 0 else 0.016, 0.006), (c * 0.115, 0.2 + s * 0.115, 0.048), m('black'), t, 0, rot=(0, 0, a - 90))
    n = lp.empty("Pad", gear.U(0, 0.2, 0.054), t, (0, -32, 0))
    prism("North", [(-0.004, 0.0), (0.004, 0.0), (0.004, 0.1), (-0.004, 0.1)], (0.026, 0.001, 0.0, 0.1), (0, 0, 0), m('red'), n)
    prism("South", [(-0.004, -0.1), (0.004, -0.1), (0.004, 0.0), (-0.004, 0.0)], (0.001, 0.026, -0.1, 0.0), (0, 0, 0), m('steel_d'), n)
    cyl("Pivot", 0.014, 0.012, (0, 0, 0.004), m('gold'), n, 8, rot=FWD)
    cyl("Crown", 0.024, 0.05, (0, 0.4, 0), m('gold_d'), t, 8)
    ring("Loop", 0.04, 0.012, (0, 0.46, 0), m('gold'), t, 'z', 10, 6)
    return r


def silver_coins():
    r = root("silver_coins")
    for i in range(7):
        cyl("Coin", 0.1, 0.028, (0.006 * ((i * 5) % 3 - 1), 0.015 + 0.031 * i, 0.005 * (i % 2)), m('silver') if i % 2 else m('silver_d'), r, 14, bevel=0.004)
    cyl("Wrap", 0.108, 0.075, (0, 0.085, 0), m('paper'), r, 14)
    cyl("Stripe", 0.1105, 0.02, (0, 0.085, 0), m('ribbon'), r, 14)
    for x, z, y, rot in ((0.19, 0.07, 0.1, (74, 24, 0)), (-0.16, 0.14, 0.016, (4, 0, 5))):
        cyl("Loose", 0.1, 0.026, (x, y, z), m('silver'), r, 14, bevel=0.004, rot=rot)
        cyl("Face", 0.076, 0.03, (x, y, z), m('snow'), r, 14, rot=rot)
        cyl("Head", 0.04, 0.036, (x, y, z), m('silver_d'), r, 6, rot=rot)
    return r


def vintage_camera():
    r = root("vintage_camera")
    box("Body", (0.38, 0.2, 0.12), (0, 0.13, 0), m('leather'), r, 0.02)
    box("Top", (0.38, 0.06, 0.12), (0, 0.255, 0), m('silver'), r, 0.012)
    box("Bottom", (0.384, 0.025, 0.124), (0, 0.03, 0), m('silver_d'), r, 0.004)
    prism("Finder", [(-0.05, 0.0), (0.06, 0.0), (0.045, 0.06), (-0.05, 0.06)], 0.055, (0, 0.28, 0), m('silver'), r, 0.008)
    box("Glass", (0.07, 0.034, 0.01), (0, 0.312, 0.056), m('crystal_d'), r, 0)
    cyl("Mount", 0.095, 0.03, (0, 0.14, 0.07), m('silver'), r, 14, rot=FWD)
    cyl("Barrel", 0.08, 0.08, (0, 0.14, 0.115), m('black'), r, 14, rot=FWD)
    cyl("Ring", 0.086, 0.02, (0, 0.14, 0.145), m('silver_d'), r, 14, rot=FWD)
    cyl("Lens", 0.058, 0.012, (0, 0.14, 0.158), m('crystal_d'), r, 14, rot=FWD)
    box("Glint", (0.012, 0.045, 0.006), (-0.022, 0.158, 0.166), m('snow'), r, 0, rot=(0, 0, -40))
    cyl("Shutter", 0.022, 0.025, (-0.13, 0.295, 0), m('red'), r, 8)
    cyl("Dial", 0.036, 0.03, (0.13, 0.297, 0), m('steel_d'), r, 10)
    cyl("Flash", 0.02, 0.012, (0.14, 0.2, 0.064), m('white'), r, 8, rot=FWD)
    return r


def war_medal():
    r = root("war_medal")
    for i, c in enumerate(('ribbon', 'white', 'red', 'white', 'ribbon')):
        w = (0.05, 0.02, 0.05, 0.02, 0.05)[i]
        x = (-0.07, -0.035, 0.0, 0.035, 0.07)[i]
        box("Ribbon", (w, 0.22, 0.02), (x, 0.44, 0), m(c), r, 0)
    box("Bar", (0.21, 0.035, 0.034), (0, 0.55, 0), m('gold'), r, 0.006)
    box("Clasp", (0.21, 0.025, 0.03), (0, 0.335, 0), m('gold_d'), r, 0.006)
    ring("Loop", 0.026, 0.009, (0, 0.305, 0), m('gold_l'), r, 'z', 8, 5)
    for i in range(5):
        a = math.radians(90 + 72 * i)
        s = lp.empty("Pad", gear.U(math.cos(a) * 0.06, 0.15 + math.sin(a) * 0.06, 0), r, (0, -(72 * i), 0))
        prism("Ray", [(-0.02, 0.0), (0.02, 0.0), (0.006, 0.1), (-0.006, 0.1)], (0.058, 0.004, 0.0, 0.1), (0, -0.0, 0), m('gold'), s)
    ring("Wreath", 0.098, 0.016, (0, 0.15, 0), m('green'), r, 'z', 16, 5)
    cyl("Disc", 0.066, 0.05, (0, 0.15, 0), m('gold_l'), r, 12, bevel=0.006, rot=FWD)
    cyl("Stone", 0.036, 0.062, (0, 0.15, 0), m('ruby'), r, 8, bevel=0.006, rot=FWD)
    return r


def music_box():
    r = root("music_box")
    box("Box", (0.34, 0.14, 0.24), (0, 0.08, 0), m('wood'), r, 0.014)
    box("Trim", (0.35, 0.02, 0.25), (0, 0.02, 0), m('gold_d'), r, 0.004)
    box("Inlay", (0.12, 0.05, 0.01), (0, 0.085, 0.12), m('gold'), r, 0.002)
    box("Felt", (0.3, 0.012, 0.2), (0, 0.15, 0), m('ruby'), r, 0)
    box("Lid", (0.34, 0.24, 0.026), (0, 0.262, -0.142), m('wood'), r, 0.01, rot=(-14, 0, 0))
    box("Mirror", (0.27, 0.17, 0.012), (0, 0.262, -0.122), m('crystal'), r, 0.002, rot=(-14, 0, 0))
    cyl("Stand", 0.045, 0.02, (0, 0.165, 0.02), m('gold_l'), r, 10)
    cyl("Skirt", 0.062, 0.035, (0, 0.24, 0.02), m('pink'), r, 10, r2=0.02)
    cyl("Leg", 0.008, 0.06, (0, 0.2, 0.02), m('skin'), r, 5)
    cyl("Body", 0.016, 0.06, (0, 0.28, 0.02), m('pink'), r, 6)
    blob("Head", (0.021, 0.023, 0.021), (0, 0.33, 0.02), m('skin'), r, 1, 0.0, 1)
    pipe("Arms", [(-0.035, 0.36, 0.02), (-0.02, 0.3, 0.02), (0.02, 0.3, 0.02), (0.05, 0.34, 0.03)], 0.006, m('skin'), r, 5)
    pipe("Crank", [(0.17, 0.09, 0.02), (0.215, 0.09, 0.02), (0.215, 0.15, 0.02)], 0.01, m('gold_d'), r, 6)
    blob("Knob", (0.02, 0.02, 0.02), (0.215, 0.165, 0.02), m('gold_l'), r, 1, 0.0, 1)
    return r


def golden_duck():
    r = root("golden_duck")
    g = [m('gold_d'), m('gold'), m('gold_l')]
    t = lp.empty("Pad", (0, 0, 0), r, (0, 0, 40))
    blob("Body", (0.15, 0.115, 0.2), (0, 0.13, 0), g, t, 2, 0.0, 2, squash_below=-0.09)
    prism("Tail", [(-0.24, 0.24), (-0.13, 0.15), (-0.1, 0.21)], 0.05, (0, 0, 0), g[1], t, 0.01)
    blob("Head", (0.1, 0.1, 0.1), (0, 0.31, 0.11), g, t, 3, 0.0, 2)
    for k in (-1, 1):
        blob("Wing", (0.035, 0.07, 0.115), (k * 0.142, 0.15, -0.02), g, t, 4, 0.0, 1)
        blob("Eye", (0.016, 0.02, 0.016), (k * 0.052, 0.335, 0.192), m('black'), t, 1, 0.0, 1)
    box("Beak", (0.085, 0.028, 0.08), (0, 0.292, 0.225), m('orange'), t, 0.01)
    return r


def ruby_brooch():
    r = root("ruby_brooch")
    for i in range(10):
        a = 2 * math.pi * i / 10
        blob("Petal", (0.045, 0.045, 0.02), (math.cos(a) * 0.17, 0.2 + math.sin(a) * 0.17, 0), [m('gold_d'), m('gold'), m('gold_l')], r, i, 0.0, 1)
        blob("Bead", (0.02, 0.02, 0.016), (math.cos(a) * 0.17, 0.2 + math.sin(a) * 0.17, 0.02), m('snow'), r, i, 0.0, 1)
    cyl("Plate", 0.15, 0.03, (0, 0.2, 0.0), m('gold_d'), r, 14, rot=FWD)
    ring("Setting", 0.112, 0.016, (0, 0.2, 0.026), m('gold_l'), r, 'z', 14, 6)
    cyl("Ruby", 0.104, 0.05, (0, 0.2, 0.036), m('ruby'), r, 8, r2=0.062, rot=FWD)
    cyl("Table", 0.058, 0.01, (0, 0.2, 0.063), m('ruby_l'), r, 8, rot=FWD)
    box("Glint", (0.012, 0.04, 0.005), (-0.024, 0.215, 0.07), m('snow'), r, 0, rot=(0, 0, -35))
    return r


def marble_bust():
    r = root("marble_bust")
    b = [m('marble_d'), m('marble'), m('snow')]
    cyl("Foot", 0.11, 0.05, (0, 0.025, 0), b[0], r, 10, bevel=0.008)
    cyl("Neck", 0.06, 0.06, (0, 0.075, 0), b[1], r, 10)
    prism("Chest", [(-0.07, 0.1), (0.07, 0.1), (0.1, 0.19), (0.055, 0.26), (-0.06, 0.26), (-0.09, 0.19)], (0.1, 0.165, 0.1, 0.22), (0, 0, 0), b[1], r, 0.016)
    cyl("Throat", 0.056, 0.1, (0, 0.285, -0.005), b[1], r, 10)
    blob("Head", (0.086, 0.115, 0.098), (0, 0.41, 0.01), b[1], r, 3, 0.02, 2)
    blob("Hair", (0.096, 0.075, 0.1), (0, 0.475, -0.022), b[0], r, 8, 0.1, 2)
    prism("Nose", [(0.0, 0.0), (0.035, 0.0), (0.0, 0.055)], (0.018, 0.008, 0.0, 0.055), (0, 0.39, 0.098), b[1], r)
    for k in (-1, 1):
        box("Brow", (0.05, 0.012, 0.02), (k * 0.038, 0.44, 0.098), b[0], r, 0.002, rot=(0, 0, k * 14))
        box("Eye", (0.026, 0.014, 0.012), (k * 0.036, 0.421, 0.099), m('steel'), r, 0)
        blob("Ear", (0.014, 0.028, 0.02), (k * 0.09, 0.405, 0), b[0], r, 1, 0.0, 1)
    box("Mouth", (0.05, 0.01, 0.012), (0, 0.35, 0.09), m('steel'), r, 0)
    pipe("Scarf", [(-0.13, 0.22, 0.06), (0.0, 0.17, 0.115), (0.12, 0.23, 0.07)], 0.018, b[0], r, 6)
    return r


def crystal_skull():
    r = root("crystal_skull")
    c = [m('crystal_d'), m('crystal'), m('crystal_l')]
    blob("Skull", (0.165, 0.16, 0.18), (0, 0.33, -0.01), c, r, 6, 0.03, 2)
    prism("Face", [(-0.05, 0.13), (0.1, 0.13), (0.15, 0.2), (0.155, 0.3), (-0.05, 0.3)], (0.075, 0.12, 0.13, 0.28), (0, 0, 0), c[1], r, 0.016)
    for k in (-1, 1):
        cyl("Eye", 0.05, 0.05, (k * 0.062, 0.3, 0.15), m('ribbon'), r, 8, rot=(90, k * 12, 0))
        cyl("Glow", 0.018, 0.058, (k * 0.062, 0.3, 0.15), m('volt'), r, 6, rot=(90, k * 12, 0))
        blob("Cheek", (0.035, 0.025, 0.04), (k * 0.105, 0.235, 0.11), c[2], r, 2, 0.0, 1)
    prism("Nose", [(-0.01, 0.0), (0.01, 0.0), (0.01, 0.045), (-0.01, 0.045)], (0.022, 0.003, 0.0, 0.045), (0, 0.215, 0.155), m('ribbon'), r)
    for i in range(5):
        box("Tooth", (0.021, 0.036, 0.03), (-0.052 + 0.026 * i, 0.158, 0.122), m('snow'), r, 0.003)
    prism("Jaw", [(-0.03, 0.07), (0.08, 0.07), (0.125, 0.1), (0.12, 0.135), (-0.03, 0.135)], (0.05, 0.075, 0.07, 0.135), (0, 0, 0), c[0], r, 0.01)
    return r


# ---------------------------------------------------------------- quest items of Harvest Fields

def q_harvest_log():
    r = root("q_harvest_log")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 18, 0))
    box("Back", (0.36, 0.022, 0.48), (0, 0.011, 0), m('wood_d'), t, 0.006)
    box("Pages", (0.335, 0.06, 0.45), (0.006, 0.052, 0), m('paper'), t, 0.004)
    box("Cover", (0.36, 0.022, 0.48), (0, 0.093, 0), m('wood'), t, 0.006)
    box("Spine", (0.03, 0.112, 0.484), (-0.178, 0.052, 0), m('wood_d'), t, 0.01)
    box("Strap", (0.374, 0.12, 0.04), (0.003, 0.052, -0.1), m('wood_d'), t, 0.006)
    box("Buckle", (0.06, 0.014, 0.06), (0.05, 0.118, -0.1), m('brass'), t, 0.004)
    cyl("Stain", 0.06, 0.004, (0.08, 0.106, 0.15), m('wood_d'), t, 10)
    # an ear of wheat on the cover
    pipe("Stalk", [(-0.1, 0.115, -0.05), (-0.03, 0.118, 0.06), (0.0, 0.12, 0.3)], 0.007, m('gold_d'), t)
    for i in range(6):
        for s in (-1, 1):
            blob("Grain", (0.017, 0.017, 0.033), (s * 0.02 + 0.0, 0.124, 0.17 + i * 0.034), m('gold' if i % 2 else 'gold_l'), t, 1)
    return r


def q_whetstone():
    r = root("q_whetstone")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 35, 0))
    # worn hollow: thick ends, thin middle
    for i, h in enumerate((0.1, 0.082, 0.062, 0.05, 0.062, 0.082, 0.1)):
        box("Stone%d" % i, (0.15, h, 0.0702), (0, h / 2 + 0.02, -0.21 + i * 0.07), m('silver_d' if i % 2 else 'silver'), t, 0)
    box("Sleeve", (0.19, 0.15, 0.2), (0, 0.075, -0.2), m('wood'), t, 0.012)
    box("Hem", (0.198, 0.158, 0.03), (0, 0.077, -0.105), m('wood_d'), t, 0.006)
    for x in (-0.06, 0.0, 0.06):
        box("Stitch", (0.03, 0.006, 0.008), (x, 0.152, -0.16), m('paper'), t, 0)
    return r


def q_combine_box():
    r = root("q_combine_box")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -20, 0))
    box("Body", (0.56, 0.24, 0.34), (0, 0.12, 0), m('teal'), t, 0.014)
    box("Panel", (0.48, 0.012, 0.26), (0, 0.245, 0), m('steel_d'), t, 0.004)
    for x, k in ((-0.16, 'red'), (-0.06, 'amber'), (0.04, 'green')):
        cyl("Button", 0.032, 0.03, (x, 0.265, 0.05), m(k), t, 10)
    cyl("Dial", 0.055, 0.03, (0.16, 0.265, 0.03), m('white'), t, 12)
    box("Needle", (0.008, 0.006, 0.05), (0.16, 0.284, 0.045), m('red'), t, 0)
    cyl("LeverFoot", 0.03, 0.03, (-0.06, 0.26, -0.07), m('steel'), t, 8)
    cyl("Lever", 0.01, 0.12, (-0.06, 0.32, -0.07), m('steel'), t, 6)
    blob("Knob", (0.028, 0.028, 0.028), (-0.06, 0.39, -0.07), m('red'), t, 1)
    for x, z in ((-0.281, 0.09), (-0.281, -0.08)):
        box("Rust", (0.006, 0.07, 0.09), (x, 0.05, z), m('wood'), t, 0)
    box("RustFront", (0.14, 0.05, 0.006), (0.17, 0.05, 0.171), m('wood'), t, 0)
    pipe("CableRed", [(0.28, 0.15, 0.06), (0.36, 0.14, 0.08), (0.4, 0.04, 0.14), (0.34, 0.016, 0.26)], 0.013, m('red'), t)
    pipe("CableBlack", [(0.28, 0.12, -0.04), (0.37, 0.1, -0.05), (0.43, 0.016, 0.02), (0.44, 0.016, 0.18)], 0.013, m('black'), t)
    return r


# ---------------------------------------------------------------- quest items of Tungelheim Depot

def q_signal_log():
    r = root("q_signal_log")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -18, 180))
    box("Back", (0.36, 0.022, 0.48), (0, 0.011, 0), m('pine'), t, 0.006)
    box("Pages", (0.335, 0.06, 0.45), (0.006, 0.052, 0), m('paper'), t, 0.004)
    box("Cover", (0.36, 0.022, 0.48), (0, 0.093, 0), m('pine'), t, 0.006)
    box("Spine", (0.03, 0.112, 0.484), (-0.178, 0.052, 0), m('black'), t, 0.01)
    for x in (0.152, -0.135):
        for z in (0.212, -0.212):
            box("Corner", (0.062, 0.03, 0.062), (x, 0.094, z), m('brass'), t, 0.004)
    box("Label", (0.2, 0.006, 0.13), (0.01, 0.107, 0.09), m('white'), t, 0.003)
    for i, w in enumerate((0.15, 0.11, 0.13)):
        box("Line", (w, 0.004, 0.012), (0.01 - (0.15 - w) / 2, 0.112, 0.125 - i * 0.034), m('steel_d'), t, 0)
    # the red pencil he crossed the trains out with
    cyl("Wood", 0.017, 0.26, (0.01, 0.122, -0.1), m('red'), t, 6, rot=SIDE)
    pipe("Tip", [(0.14, 0.122, -0.1), (0.172, 0.122, -0.1)], 0.011, m('paper'), t, 6)
    cyl("End", 0.0175, 0.03, (-0.125, 0.122, -0.1), m('gold'), t, 6, rot=SIDE)
    return r


def q_passenger_list():
    r = root("q_passenger_list")
    t = lp.empty("Pad", (0, 0, 0), r, (0, 0, 166))
    box("Board", (0.4, 0.024, 0.54), (0, 0.012, 0), m('wood'), t, 0.01)
    box("Under", (0.35, 0.008, 0.46), (0.008, 0.029, -0.02), m('paper'), t, 0, rot=(0, 3, 0))
    box("Sheet", (0.35, 0.008, 0.46), (0, 0.037, -0.02), m('white'), t, 0)
    box("Head", (0.3, 0.004, 0.036), (0, 0.043, 0.155), m('ruby'), t, 0)
    for i in range(7):
        z = 0.1 - i * 0.048
        box("Name", (0.13 + 0.03 * (i * 5 % 3), 0.004, 0.013), (-0.07, 0.043, z), m('steel_d'), t, 0)
        box("Tick", (0.022, 0.004, 0.022), (0.13, 0.043, z), m('ruby' if i == 4 else 'green'), t, 0)
    box("Clip", (0.16, 0.034, 0.06), (0, 0.05, 0.235), m('brass'), t, 0.008)
    box("ClipTop", (0.08, 0.03, 0.04), (0, 0.062, 0.268), m('gold_d'), t, 0.006)
    box("Card", (0.2, 0.01, 0.1), (0.1, 0.052, -0.24), m('gold_l'), t, 0.003)
    box("Band", (0.03, 0.004, 0.1), (0.04, 0.059, -0.24), m('red'), t, 0)
    cyl("Hole", 0.014, 0.004, (0.155, 0.059, -0.228), m('black'), t, 8)
    return r


def q_arrived_flap():
    r = root("q_arrived_flap")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -12, 0))
    # it stands, so the word can be read
    box("Frame", (0.66, 0.3, 0.03), (0, 0.15, 0), m('brass'), t, 0.01)
    for y in (0.216, 0.084):
        box("Half", (0.62, 0.126, 0.02), (0, y, 0.021), m('black'), t, 0.006)
    for x in (-0.335, 0.335):
        cyl("Pin", 0.024, 0.05, (x, 0.15, 0.02), m('steel'), t, 8, rot=SIDE)
    # ARRIVED in strokes on a grid of 3 x 5, so the picture needs no font
    rows = {"A": ("010", "101", "111", "101", "101"), "R": ("110", "101", "110", "101", "101"), "I": ("111", "010", "010", "010", "111"),
            "V": ("101", "101", "101", "101", "010"), "E": ("111", "100", "110", "100", "111"), "D": ("110", "101", "101", "101", "110")}
    for n, letter in enumerate("ARRIVED"):
        for j, line in enumerate(rows[letter]):
            for i, on in enumerate(line):
                if on == "1":
                    box("Dot", (0.0235, 0.0365, 0.006), ((3 - n) * 0.084 + (1 - i) * 0.0232, 0.15 + (2 - j) * 0.036, 0.034), m('white'), t, 0)
    box("Split", (0.62, 0.007, 0.004), (0, 0.15, 0.038), m('black'), t, 0)
    return r


# ---------------------------------------------------------------- Blackpine Forest

def q_search_book():
    r = root("q_search_book")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -18, 180))
    box("Back", (0.38, 0.022, 0.5), (0, 0.011, 0), m('pine'), t, 0.006)
    box("Pages", (0.355, 0.1, 0.47), (0.006, 0.072, 0), m('paper'), t, 0.004)
    box("Cover", (0.38, 0.022, 0.5), (0, 0.133, 0), m('pine'), t, 0.006)
    box("Spine", (0.03, 0.15, 0.504), (-0.188, 0.072, 0), m('wood_d'), t, 0.01)
    # a pine pressed into the cover
    for i, w in enumerate((0.19, 0.15, 0.105, 0.055)):
        box("Bough", (w, 0.006, 0.04), (0.01, 0.146, -0.05 + i * 0.062), m('paper'), t, 0)
        box("Twig", (w * 0.6, 0.006, 0.024), (0.01, 0.146, -0.018 + i * 0.062), m('paper'), t, 0)
    box("Trunk", (0.026, 0.006, 0.07), (0.01, 0.146, -0.1), m('paper'), t, 0)
    pipe("String", [(-0.17, 0.15, 0.2), (0.05, 0.16, 0.235), (0.15, 0.165, 0.2), (0.15, 0.165, 0.11)], 0.008, m('gold_d'), t)
    cyl("Pencil", 0.018, 0.24, (0.15, 0.162, -0.02), m('amber'), t, 6, rot=FWD)
    cyl("Tip", 0.019, 0.03, (0.15, 0.162, 0.1), m('ruby'), t, 6, rot=FWD)
    return r


def q_pilot_log():
    r = root("q_pilot_log")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -18, 180))
    box("Back", (0.34, 0.02, 0.5), (0, 0.01, 0), m('ruby'), t, 0.006)
    box("Pages", (0.318, 0.04, 0.47), (0.006, 0.038, 0), m('white'), t, 0.004)
    box("Cover", (0.34, 0.02, 0.5), (0, 0.066, 0), m('ruby'), t, 0.006)
    box("Spine", (0.028, 0.08, 0.504), (-0.168, 0.038, 0), m('red'), t, 0.008)
    # wings on the cover
    cyl("Badge", 0.034, 0.012, (0, 0.08, 0.1), m('gold_l'), t, 10)
    for s in (-1, 1):
        for i, w in enumerate((0.1, 0.078, 0.05)):
            box("Feather", (w, 0.008, 0.02), (s * (0.036 + w / 2), 0.08, 0.118 - i * 0.023), m('white'), t, 0)
    # one corner in a lump of ice
    blob("Ice", (0.12, 0.07, 0.11), (0.14, 0.055, -0.2), m('crystal'), t, 1)
    blob("Ice2", (0.07, 0.05, 0.06), (0.03, 0.05, -0.235), m('crystal_l'), t, 1)
    blob("Ice3", (0.05, 0.045, 0.06), (0.17, 0.06, -0.09), m('crystal_l'), t, 1)
    return r


def q_gondola_ticket():
    r = root("q_gondola_ticket")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -12, 0))
    box("Card", (0.68, 0.36, 0.014), (0, 0.18, 0), m('paper'), t, 0.008)
    box("Field", (0.62, 0.3, 0.006), (0, 0.18, 0.009), m('white'), t, 0)
    # the viewer's left is +x
    box("Cable", (0.29, 0.012, 0.006), (0.15, 0.292, 0.014), m('steel_d'), t, 0, rot=(0, 0, 0))
    box("Hanger", (0.012, 0.05, 0.006), (0.15, 0.265, 0.014), m('steel_d'), t, 0)
    box("Cabin", (0.2, 0.15, 0.012), (0.15, 0.165, 0.016), m('ribbon'), t, 0.004)
    for x in (0.2, 0.15, 0.1):
        box("Pane", (0.038, 0.06, 0.006), (x, 0.185, 0.025), m('crystal_l'), t, 0)
    rows = {"6": ("111", "100", "111", "101", "111"), "4": ("101", "101", "111", "001", "001")}
    for n, c in enumerate("64"):
        for j, line in enumerate(rows[c]):
            for i, on in enumerate(line):
                if on == "1":
                    box("Dot", (0.031, 0.034, 0.006), (-0.075 - n * 0.115 - i * 0.03, 0.265 - j * 0.033, 0.014), m('ruby'), t, 0)
    ring("Punch", 0.028, 0.006, (-0.27, 0.075, 0.014), m('steel_d'), t, axis="z")
    for x, y, k in ((0.32, 0.03, 0.05), (0.26, 0.012, 0.035), (-0.32, 0.34, 0.045), (-0.3, 0.012, 0.03)):
        blob("Frost", (k, k * 0.6, 0.02), (x, y, 0.006), m('crystal_l'), t, 1)
    return r


def q_letter():
    r = root("q_letter")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -14, -8))
    box("Paper", (0.6, 0.4, 0.03), (0, 0.2, 0), m('paper'), t, 0.008)
    # the flap: two seams that meet under the seal
    for s in (-1, 1):
        box("Seam", (0.35, 0.012, 0.008), (s * 0.147, 0.29, 0.018), m('gold_d'), t, 0, rot=(0, 0, s * 32))
    cyl("Seal", 0.052, 0.024, (0, 0.2, 0.024), m('ruby'), t, 10, rot=FWD)
    cyl("Horn", 0.026, 0.012, (0, 0.2, 0.04), m('ruby_l'), t, 8, rot=FWD)
    box("Stamp", (0.09, 0.1, 0.008), (-0.225, 0.32, 0.018), m('ribbon'), t, 0)
    box("Picture", (0.06, 0.07, 0.006), (-0.225, 0.32, 0.024), m('crystal_l'), t, 0)
    # years in a bag: a string round it
    box("String", (0.014, 0.404, 0.038), (0.19, 0.2, 0), m('wood'), t, 0)
    return r


# ---------------------------------------------------------------- Kestrel Quarry

def q_blast_log():
    r = root("q_blast_log")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -18, 180))
    box("Back", (0.36, 0.022, 0.48), (0, 0.011, 0), m('black'), t, 0.006)
    box("Pages", (0.335, 0.07, 0.45), (0.006, 0.057, 0), m('paper'), t, 0.004)
    box("Cover", (0.36, 0.022, 0.48), (0, 0.103, 0), m('orange'), t, 0.006)
    box("Spine", (0.03, 0.122, 0.484), (-0.178, 0.057, 0), m('black'), t, 0.01)
    # a charge going off, stamped on the cover: rays round a disc
    for i in range(8):
        a = math.radians(i * 45)
        box("Ray", (0.022, 0.006, 0.07), (0.01 + 0.085 * math.sin(a), 0.116, 0.07 + 0.085 * math.cos(a)), m('white'), t, 0, rot=(0, i * 45, 0))
    cyl("Disc", 0.036, 0.008, (0.01, 0.117, 0.07), m('white'), t, 10)
    # the stick of chalk he ticks the holes off with, and lime dust
    cyl("Chalk", 0.02, 0.2, (0.01, 0.132, -0.13), m('white'), t, 8, rot=SIDE)
    for x, z, w in ((0.12, -0.19, 0.09), (-0.1, -0.2, 0.06), (0.13, 0.2, 0.05)):
        box("Dust", (w, 0.003, w * 0.6), (x, 0.1155, z), m('marble'), t, 0, rot=(0, 20, 0))
    return r


def q_falcon_sketch():
    r = root("q_falcon_sketch")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -12, 0))
    # it stands, so the drawing can be seen
    box("Menu", (0.66, 0.58, 0.012), (0, 0.29, 0), m('paper'), t, 0.006)
    box("Fold", (0.66, 0.006, 0.004), (0, 0.2, 0.008), m('gold_d'), t, 0)
    # the falcon in pencil: head, body, tail, two wings of feathers
    blob("Head", (0.03, 0.032, 0.008), (0, 0.45, 0.01), m('steel_d'), t, 1)
    box("Beak", (0.03, 0.014, 0.008), (0.034, 0.444, 0.012), m('black'), t, 0, rot=(0, 0, -25))
    blob("Body", (0.044, 0.1, 0.008), (0, 0.34, 0.009), m('steel_d'), t, 1)
    for x in (-0.02, 0, 0.02):
        box("Tail", (0.014, 0.1, 0.006), (x, 0.215, 0.012), m('steel_d'), t, 0, rot=(0, 0, x * 500))
    for s in (-1, 1):
        # the arm of the wing, and the feathers that hang from it
        box("Arm", (0.2, 0.036, 0.008), (s * 0.115, 0.425, 0.013), m('black'), t, 0.004, rot=(0, 0, s * 20))
        for i, length in enumerate((0.1, 0.125, 0.145, 0.155, 0.15)):
            x, turn = 0.05 + i * 0.037, 4 + i * 8
            a = math.radians(turn)
            box("Feather", (0.034, length, 0.006), (s * (x + math.sin(a) * length / 2), 0.4 + x * 0.36 - math.cos(a) * length / 2, 0.01 + i * 0.0006),
                m('black' if i % 2 else 'steel_d'), t, 0, rot=(0, 0, s * turn))
    # one line of handwriting, and the ring of a coffee cup
    for x, w in ((0.13, 0.07), (0.045, 0.06), (-0.05, 0.09)):
        box("Word", (w, 0.012, 0.004), (x, 0.09, 0.008), m('steel_d'), t, 0)
    ring("Cup", 0.05, 0.005, (-0.15, 0.13, 0.007), m('wood'), t, axis="z")
    return r


def q_evac_order():
    r = root("q_evac_order")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -14, 6))
    box("Paper", (0.62, 0.4, 0.028), (0, 0.2, 0), m('white'), t, 0.008)
    # the red bar of an urgent letter, the address, the seal nobody broke
    box("Bar", (0.622, 0.06, 0.032), (0, 0.345, 0), m('red'), t, 0)
    for y, w in ((0.25, 0.26), (0.21, 0.2), (0.17, 0.23)):
        box("Address", (w, 0.014, 0.006), (0.27 - w / 2, y, 0.016), m('steel_d'), t, 0)
    cyl("Seal", 0.058, 0.026, (-0.17, 0.16, 0.024), m('ruby'), t, 10, rot=FWD)
    cyl("Stamp", 0.03, 0.012, (-0.17, 0.16, 0.042), m('ruby_l'), t, 8, rot=FWD)
    return r


# ---------------------------------------------------------------- Old Tungelheim

def q_clock_roll():
    r = root("q_clock_roll")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -20, 180))
    # a paper strip, half unrolled: forty small ticks and six thick ones
    box("Strip", (0.62, 0.01, 0.24), (-0.04, 0.012, 0), m('paper'), t, 0)
    box("Edge", (0.62, 0.004, 0.012), (-0.04, 0.0185, 0.1), m('gold_d'), t, 0)
    box("Edge2", (0.62, 0.004, 0.012), (-0.04, 0.0185, -0.1), m('gold_d'), t, 0)
    for i in range(11):
        box("Tick", (0.009, 0.004, 0.05), (-0.325 + i * 0.026, 0.019, 0.035), m('steel_d'), t, 0, rot=(0, (i * 7) % 9 - 4, 0))
    for i in range(6):
        box("Turn", (0.022, 0.005, 0.12), (-0.01 + i * 0.037, 0.019, 0), m('ruby'), t, 0, rot=(0, (i * 5) % 7 - 3, 0))
    cyl("Roll", 0.095, 0.24, (0.28, 0.1, 0), m('paper'), t, 14, rot=FWD)
    cyl("Core", 0.05, 0.262, (0.28, 0.1, 0), m('wood'), t, 10, rot=FWD)
    cyl("Pin", 0.02, 0.3, (0.28, 0.1, 0), m('brass'), t, 8, rot=FWD)
    # the key it was all about
    cyl("Shaft", 0.013, 0.2, (-0.14, 0.03, -0.19), m('brass'), t, 8, rot=SIDE)
    ring("Bow", 0.045, 0.013, (-0.28, 0.03, -0.19), m('brass'), t, axis="y")
    box("Bit", (0.03, 0.014, 0.05), (-0.055, 0.03, -0.212), m('gold_d'), t, 0)
    return r


def q_door_page():
    r = root("q_door_page")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -12, 0))
    # it stands, so the big clumsy writing can be seen
    box("Page", (0.46, 0.6, 0.012), (0, 0.3, 0), m('white'), t, 0.006)
    for i in range(8):
        box("Rule", (0.42, 0.005, 0.004), (0, 0.47 - i * 0.056, 0.007), m('crystal_d'), t, 0)
    box("Margin", (0.006, 0.58, 0.004), (0.15, 0.3, 0.008), m('red'), t, 0)
    for i, (w, ok) in enumerate(((0.2, 1), (0.14, 1), (0.23, 0), (0.17, 1), (0.21, 1), (0.12, 0), (0.18, 1))):
        y = 0.448 - i * 0.056
        box("Name", (w, 0.022, 0.006), (0.13 - w / 2, y, 0.01), m('ribbon' if ok else 'ruby'), t, 0.003, rot=(0, 0, (i * 3) % 5 - 2))
        box("Tick", (0.026, 0.026, 0.006), (0.188, y, 0.01), m('green' if ok else 'ruby'), t, 0, rot=(0, 0, 45))
    # torn off its nail
    cyl("Hole", 0.017, 0.006, (0, 0.555, 0.008), m('black'), t, 8, rot=FWD)
    box("Tear", (0.012, 0.045, 0.006), (0.004, 0.585, 0.008), m('black'), t, 0)
    # flour
    for x, y, k in ((-0.15, 0.12, 0.05), (-0.09, 0.07, 0.03), (0.12, 0.05, 0.035)):
        blob("Flour", (k, k * 0.8, 0.008), (x, y, 0.01), m('snow'), t, 1)
    return r


def q_mayor_chain():
    r = root("q_mayor_chain")
    t = lp.empty("Pad", (0, 0, 0), r, (0, -10, 0))
    # links in a wide loop, heavy plates between them
    n = 15
    for i in range(n):
        a = math.radians(-90 + 18 + (360 - 36) * i / (n - 1))
        x, y = 0.25 * math.cos(a), 0.42 + 0.24 * math.sin(a)
        if i % 2:
            box("Plate", (0.075, 0.055, 0.022), (x, y, 0), m('gold' if i != 5 else 'silver_d'), t, 0.008, rot=(0, 0, math.degrees(a) + 90))
            cyl("Stone", 0.014, 0.012, (x, y, 0.015), m('ruby'), t, 8, rot=FWD)
        else:
            ring("Link", 0.028, 0.009, (x, y, 0), m('gold_l'), t, axis="z")
    # the medallion with the bull of the town
    cyl("Medal", 0.13, 0.03, (0, 0.13, 0.01), m('gold'), t, 16, rot=FWD)
    ring("Rim", 0.125, 0.012, (0, 0.13, 0.026), m('gold_l'), t, axis="z")
    blob("Head", (0.042, 0.056, 0.02), (0, 0.115, 0.03), m('ruby'), t, 1)
    box("Brow", (0.1, 0.026, 0.02), (0, 0.15, 0.033), m('ruby'), t, 0.005)
    for s in (-1, 1):
        pipe("Horn", [(s * 0.045, 0.155, 0.034), (s * 0.082, 0.165, 0.034), (s * 0.09, 0.2, 0.034)], 0.011, m('white'), t, 6)
    # where the plating is gone
    box("Worn", (0.05, 0.02, 0.006), (-0.07, 0.06, 0.027), m('silver_d'), t, 0, rot=(0, 0, 40))
    return r


GOODS = [q_clock_roll, q_door_page, q_mayor_chain, q_letter, q_blast_log, q_falcon_sketch, q_evac_order, q_search_book, q_pilot_log, q_gondola_ticket, q_signal_log, q_passenger_list, q_arrived_flap, q_harvest_log, q_whetstone, q_combine_box, dead_flashlight, padlock, paint_can, rope_coil, hammer, video_tape, alarm_clock, pill_bottle, thermos, engine_piston, walkie_talkie,
         stethoscope, map_case, geiger_counter, microscope, pocket_generator, satellite_receiver,
         lucky_dice, snow_globe, bowling_trophy, perfume_bottle, gold_tooth, brass_compass, silver_coins, vintage_camera, war_medal, music_box,
         golden_duck, ruby_brooch, marble_bust, crystal_skull]


# ---------------------------------------------------------------- gear: the parts of the character

MAIN = ("Main", "Leather", "Navy", "Olive", "Steel", "Teal")   # GearLooks.MainColors
DARK = 0.68                                                      # GearLooks.DarkFactor


def wear_data():
    """E.wear of data3.js: id -> look and color."""
    js = 'global.ECON=require("./data.js");require("./data2.js");console.log(JSON.stringify(ECON.wear))'
    return json.loads(subprocess.run(["node", "-e", js], cwd=os.path.join(HERE, "..", "economy"), capture_output=True, text=True, check=True).stdout)


def shade(hex_value, k):
    return "#" + "".join("%02X" % round(int(hex_value[i:i + 2], 16) * k) for i in (1, 3, 5))


def belongs(name, look):
    return name == look or name.startswith(look + "__") or name.startswith(look + ".")


def paint(objs, color):
    """GearLooks.Tint, and Mat_Acc1 for backpacks. The importer's colors go to the workbench color as well."""
    for o in objs:
        for slot in o.material_slots:
            old = slot.material
            name = old.name.split(".")[0]
            tone = name[len("Mat_Gear"):] if name.startswith("Mat_Gear") else ""
            dark = tone.endswith("Dark")
            if (tone[:-4] if dark else tone) in MAIN:
                rgba = lp.hex_color(shade(color, DARK if dark else 1.0))
            elif name == "Mat_Acc1":
                rgba = lp.hex_color(color)
            else:
                rgba = tuple(next(n for n in old.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value)
            new = bpy.data.materials.new(name + "_" + color)
            new.diffuse_color = rgba
            slot.material = new


def worn_parts(look, only=True):
    """The character model in its rest pose, reduced to the look (or: dressed in it)."""
    _, objs = gear.load_fbx(os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Character.fbx"))
    for a in [o for o in objs if o.type == 'ARMATURE']:
        a.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    def under(o):
        while o is not None:
            if belongs(o.name, look):
                return True
            o = o.parent
        return False
    return [o for o in objs if o.type == 'MESH' and under(o)], objs


def gear_model(item, wear):
    def fn():
        r = lp.empty(item)
        parts, objs = worn_parts(wear["look"])
        if not parts:
            raise RuntimeError(f"{item}: no part {wear['look']}")
        paint(parts, wear["color"])
        for o in parts:
            mw = o.matrix_world.copy()
            o.parent = r
            o.matrix_world = mw
            if wear["slot"] == "Backpack":
                o.matrix_world = Matrix.Rotation(math.pi, 4, 'Z') @ mw   # seen from behind
        for o in objs:
            if o not in parts:
                bpy.data.objects.remove(o, do_unlink=True)
        return r
    fn.__name__ = item
    return fn


def worn_sheet(path, wear):
    """All looks on the figure, from the front and from the game camera's height."""
    lp.reset()
    x = 0
    hide = ("Extra_", "Hair_", "Hat_", "Backpack_", "Gear_")
    for item, w in wear.items():
        for back in (0, 1):
            parts, objs = worn_parts(w["look"])
            names = {o.name for o in parts}
            paint(parts, w["color"])
            holder = lp.empty(item)
            for o in list(objs):
                if o.type != 'MESH':
                    continue
                top, p = False, o
                while p is not None:
                    top |= p.name.startswith(hide)
                    p = p.parent
                covered = w["slot"] == "Feet" and o.name.startswith(("Boot", "Toecap")) or w["slot"] == "Body" and o.name.startswith("Shoulder")
                if o.name not in names and (top or covered):
                    bpy.data.objects.remove(o, do_unlink=True)
                    continue
                if o.name not in names:
                    paint([o], "#8A7F6A")
                mw = o.matrix_world.copy()
                o.parent = holder
                o.matrix_world = mw
            holder.rotation_euler = (0, 0, math.radians(-25 + 180 * back))
            holder.location = ((x % 7) * 1.9 + back * 0.9, 0, -(x // 7) * 1.75)
            for o in objs:
                try:
                    if o.type in ('EMPTY', 'ARMATURE'):
                        bpy.data.objects.remove(o, do_unlink=True)
                except ReferenceError:
                    pass
        x += 1
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light, sc.display.shading.color_type = 'STUDIO', 'MATERIAL'
    sc.display.shading.show_cavity = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1800, 760
    cd = bpy.data.cameras.new("Cam")
    cd.type, cd.ortho_scale = 'ORTHO', 13.6
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    d = Vector((0, -1, 0.35)).normalized()
    cam.location = Vector((6.2, 0, -1.1)) + d * 30
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arg = lambda k: argv[argv.index(k) + 1] if k in argv else None
    only = arg("--only").split(",") if arg("--only") else None
    if arg("--out"):
        gear.ICONS = os.path.abspath(arg("--out"))
    wear = wear_data()
    if arg("--worn"):
        worn_sheet(os.path.abspath(arg("--worn")), wear)
        return
    for fn in GOODS + [gear_model(i, w) for i, w in wear.items()]:
        if only is None or fn.__name__ in only:
            gear.icon(fn)


if __name__ == "__main__":
    main()
