"""Industrial Zone gear (plan 2026-12-21-industrial-map, 3.3): weapons, trophies, throwables, enemy accessories,
spotter drone, small turret, tesla coil. Headless:

    blender -b --factory-startup --python tools/blender/make_industrial_gear.py -- [--only a,b] [--no-export] [--icons] [--sheet]

Default (no --icons/--sheet): FBX export plus docs/devlog/industrial/gear.json (triangles, size, attach offsets).
Unity axes everywhere (x right, y up, z front), parts come from kit2/bev.py. Weapons: grip in the origin, barrel to +z,
empty "MuzzlePoint" at the tip like make_items.py. Accessories: origin = centre of the footprint, empty "Attach" = where
the bone sits (put "Attach" on the bone and the part fits). Hand parts (megaphone, saw) are built like weapons.
"""
import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, HERE)
import lp  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from kit2.bev import U, box, cyl, prism, seg, grp  # noqa: E402
import style  # noqa: E402

# the kit switches weathering and vertex jitter on; the palette of design 2.1 is final and items stay crisp
style.ACTIVE = False

ITEMS = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Items")
ENEMIES = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Industrial", "Enemies")
ICONS = os.path.join(ROOT, "Assets", "_Project", "UI", "Icons")
DOCS = os.path.join(ROOT, "docs", "devlog", "industrial")

# design 2.1, plus leather, rubber and bottle glass
PAL = dict(steel="#6B7378", steel_d="#3F464B", steel_l="#8D969B", rust="#8A4B2A", rust_l="#B0673A", yellow="#C99A2E",
           red="#A8362B", blue="#3E5F78", chalk="#C9C5B8", black="#232528", rubber="#2E3033", leather="#5A3D2B",
           canvas="#77746A", olive="#5C5F3C", glass="#6B4A1E", cloth="#B7AC94")
GLOW = dict(ember="#FF7A1F", core="#FFD08A", volt="#5FE3FF", gas="#A8E04A", alarm="#FF3B2A")


def m(key):
    if key in PAL:
        return lp.mat("Mat_Ind_" + key, PAL[key])
    mt = lp.mat("Glow_" + key.capitalize(), GLOW[key], 0.4)
    bsdf = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Emission Color'].default_value = lp.hex_color(GLOW[key])
    bsdf.inputs['Emission Strength'].default_value = 1.0
    return mt


# ---------------------------------------------------------------- extra shapes

FWD = (90, 0, 0)    # cylinder axis to +z
SIDE = (0, 0, 90)   # cylinder axis along x


def pipe(name, pts, r, mat_, parent, sides=5, closed=False):
    """Round bar through the points (hoses, handles, rings)."""
    ps = [Vector(U(*p)) for p in pts]
    n = len(ps)
    bm = bmesh.new()
    rings, up = [], None
    for i, p in enumerate(ps):
        if closed:
            t = ps[(i + 1) % n] - ps[i - 1]
        else:
            t = ps[min(i + 1, n - 1)] - ps[max(i - 1, 0)]
        t.normalize()
        if up is None:
            up = t.orthogonal().normalized()
        up = (up - t * up.dot(t)).normalized()
        w = t.cross(up)
        rings.append([bm.verts.new(p + (up * math.cos(a) + w * math.sin(a)) * r)
                      for a in (2 * math.pi * k / sides for k in range(sides))])
    for i in range(n if closed else n - 1):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(sides):
            j = (k + 1) % sides
            bm.faces.new([a[k], a[j], b[j], b[k]])
    if not closed:
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, mat_, (0, 0, 0), (0, 0, 0), parent)


def ring(name, major, minor, center, mat_, parent, axis='y', segs=10, sides=4):
    cx, cy, cz = center
    pts = []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        c, s = math.cos(a) * major, math.sin(a) * major
        pts.append({'y': (cx + c, cy, cz + s), 'z': (cx + c, cy + s, cz), 'x': (cx, cy + c, cz + s)}[axis])
    return pipe(name, pts, minor, mat_, parent, sides, True)


def shell(name, rows, mat_, parent, n=10, a0=-180, a1=180, thick=0.0, cap=False, tone=None):
    """Curved skin from rows (y, rx, rz, dz); angle 0 = front (+z). Full turn = closed dome, else a bent plate."""
    full = a1 - a0 >= 360
    bm = bmesh.new()
    rs = []
    for y, rx, rz, dz in rows:
        rs.append([bm.verts.new(U(math.sin(a) * rx, y, math.cos(a) * rz + dz))
                   for a in (math.radians(a0 + (a1 - a0) * i / n) for i in range(n if full else n + 1))])
    for k in range(len(rs) - 1):
        for i in range(n):
            j = (i + 1) % n if full else i + 1
            bm.faces.new([rs[k][i], rs[k][j], rs[k + 1][j], rs[k + 1][i]])
    if cap:
        bm.faces.new(rs[-1])
        if full:
            bm.faces.new(rs[0])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if not full:
        # the normals of an open plate have to look outwards
        f = max(bm.faces, key=lambda q: -q.calc_center_median().y)
        if f.normal.y > 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        if thick:
            # inner skin and rim by hand: solidify pulls the open corners into spikes
            inner = [[bm.verts.new(U(math.sin(a) * (rx - thick), y, math.cos(a) * (rz - thick) + dz))
                      for a in (math.radians(a0 + (a1 - a0) * i / n) for i in range(n + 1))] for y, rx, rz, dz in rows]
            for k in range(len(rs) - 1):
                for i in range(n):
                    bm.faces.new([inner[k][i], inner[k][i + 1], inner[k + 1][i + 1], inner[k + 1][i]])
            edge = lambda q: q[0] + [w[-1] for w in q[1:-1]] + q[-1][::-1] + [w[0] for w in q[-2:0:-1]]
            a, b = edge(rs), edge(inner)
            for i in range(len(a)):
                j = (i + 1) % len(a)
                bm.faces.new([a[i], a[j], b[j], b[i]])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, mat_, (0, 0, 0), (0, 0, 0), parent, tone)


def bolts(r, pts, mat_, size=0.018, axis='z'):
    d = {'z': (size, size, 0.014), 'y': (size, 0.014, size), 'x': (0.014, size, size)}[axis]
    for p in pts:
        box("Bolt", d, p, mat_, r, 0)


def grip(r, z=-0.03, y=-0.03, mat_=None, h=0.16):
    box("Grip", (0.055, h, 0.075), (0, y, z), mat_ or m('rubber'), r, 0.012, rot=(16, 0, 0))


def guard(r, z=0.05, y=0.02):
    pipe("Guard", [(0, y + 0.03, z + 0.05), (0, y - 0.03, z + 0.045), (0, y - 0.035, z - 0.03)], 0.008, m('steel_d'), r, 4)
    box("Trigger", (0.012, 0.045, 0.014), (0, y + 0.005, z), m('black'), r, 0, rot=(-15, 0, 0))


def hazard(r, w, h, center, n=4, axis='z'):
    """Black slanted bars on a yellow strip."""
    x, y, z = center
    box("Strip", (w, h, 0.012), center, m('yellow'), r, 0)
    s = w / n
    for i in range(n):
        cx = x - w / 2 + s * (i + 0.5)
        k = 0.22 * s
        prism("Bar", [(-0.009, -h / 2), (0.009, -h / 2), (0.009, h / 2), (-0.009, h / 2)], k, (cx, y, z), m('black'), r)


# ---------------------------------------------------------------- weapons

def nail_gun():
    r = lp.empty("nail_gun")
    y, d, s = m('yellow'), m('black'), m('steel')
    box("Body", (0.1, 0.125, 0.23), (0, 0.115, 0.03), y, r, 0.022)
    box("Cheek", (0.112, 0.05, 0.13), (0, 0.12, 0.03), m('steel_d'), r, 0.01)
    cyl("Motor", 0.062, 0.09, (0, 0.115, -0.115), d, r, 10, 0.05, 0.012, rot=(-90, 0, 0))
    for i in range(3):
        box("Vent", (0.05, 0.01, 0.014), (0, 0.18, -0.02 + i * 0.035), d, r, 0)
    box("Nose", (0.07, 0.11, 0.09), (0, 0.1, 0.18), m('steel_d'), r, 0.012, taper=0.8)
    cyl("Barrel", 0.024, 0.14, (0, 0.1, 0.285), m('steel_l'), r, 8, rot=FWD)
    cyl("Tip", 0.034, 0.035, (0, 0.1, 0.35), d, r, 8, 0.027, 0.0, rot=FWD)
    seg("Mag", (0, 0.05, 0.19), (0, -0.15, 0.115), 0.045, 0.07, m('steel_d'), r, 0.008)
    for i in range(5):
        t = 0.16 + i * 0.16
        box("Nail", (0.052, 0.009, 0.045), (0, 0.05 - 0.2 * t, 0.19 - 0.075 * t), m('steel_l'), r, 0, rot=(-20, 0, 0))
    grip(r, -0.02, -0.02)
    box("Battery", (0.095, 0.06, 0.16), (0, -0.13, 0.0), d, r, 0.014)
    box("BatteryBand", (0.101, 0.022, 0.13), (0, -0.115, 0.0), y, r, 0.004)
    box("Led", (0.03, 0.012, 0.008), (0, -0.13, -0.08), m('alarm'), r, 0)
    guard(r, 0.045, 0.03)
    return r


def dust_torch():
    r = lp.empty("dust_torch")
    tank, brass, d = m('canvas'), m('rust_l'), m('steel_d')
    # the bottle is the stock
    cyl("Tank", 0.078, 0.25, (0, 0.075, -0.2), tank, r, 12, bevel=0.022, rot=FWD)
    for z in (-0.12, -0.28):
        cyl("Band", 0.082, 0.022, (0, 0.075, z), d, r, 12, rot=FWD)
    cyl("TankFoot", 0.06, 0.03, (0, 0.075, -0.33), m('red'), r, 10, rot=FWD)
    cyl("Valve", 0.034, 0.07, (0, 0.085, -0.05), brass, r, 8, 0.026, rot=FWD)
    cyl("Knob", 0.036, 0.02, (0, 0.15, -0.045), m('yellow'), r, 6)
    cyl("KnobPin", 0.01, 0.05, (0, 0.125, -0.045), d, r, 5)
    box("Block", (0.07, 0.075, 0.13), (0, 0.085, 0.04), d, r, 0.012)
    cyl("BarrelTube", 0.022, 0.3, (0, 0.09, 0.24), m('steel'), r, 8, rot=FWD)
    cyl("Sleeve", 0.036, 0.13, (0, 0.09, 0.2), m('leather'), r, 8, bevel=0.006, rot=FWD)
    cyl("Nozzle", 0.03, 0.12, (0, 0.09, 0.42), brass, r, 10, 0.056, rot=FWD)
    cyl("NozzleRim", 0.06, 0.022, (0, 0.09, 0.485), m('rust'), r, 10, rot=FWD)
    cyl("Heat", 0.046, 0.012, (0, 0.09, 0.494), m('ember'), r, 10, rot=FWD)
    cyl("Pilot", 0.02, 0.07, (0, 0.165, 0.5), m('volt'), r, 6, 0.0, rot=FWD)
    pipe("PilotPipe", [(0, 0.12, 0.1), (0, 0.165, 0.16), (0, 0.165, 0.47)], 0.009, d, r, 4)
    pipe("Hose", [(-0.03, 0.07, -0.06), (-0.075, 0.01, 0.0), (-0.07, 0.0, 0.09), (-0.02, 0.06, 0.14)], 0.013, m('black'), r, 5)
    cyl("Gauge", 0.036, 0.022, (0.045, 0.145, 0.05), d, r, 10, rot=(-55, 0, 0))
    cyl("GaugeFace", 0.028, 0.026, (0.045, 0.147, 0.049), m('chalk'), r, 10, rot=(-55, 0, 0))
    grip(r, -0.005, -0.02, m('leather'))
    guard(r, 0.06, 0.025)
    return r


def rivet_cannon():
    r = lp.empty("rivet_cannon")
    st, d, ru = m('steel'), m('steel_d'), m('rust')
    box("Body", (0.13, 0.16, 0.3), (0, 0.1, 0.02), d, r, 0.022)
    box("Plate", (0.142, 0.1, 0.17), (0, 0.11, 0.0), ru, r, 0.012)
    bolts(r, [(sx * 0.074, y, z) for sx in (-1, 1) for y in (0.075, 0.145) for z in (-0.065, 0.065)], m('steel_l'), 0.02, 'x')
    cyl("Drum", 0.1, 0.13, (0, 0.085, 0.235), st, r, 8, bevel=0.014, rot=FWD)
    for i in range(8):
        a = math.radians(45 * i + 22.5)
        cyl("Hot", 0.017, 0.012, (math.cos(a) * 0.069, 0.085 + math.sin(a) * 0.069, 0.305), m('ember'), r, 6, rot=FWD)
    cyl("Barrel", 0.05, 0.34, (0, 0.1, 0.46), d, r, 8, bevel=0.0, rot=FWD)
    for z in (0.36, 0.45):
        cyl("Ring", 0.06, 0.028, (0, 0.1, z), ru, r, 8, rot=FWD)
    cyl("Muzzle", 0.058, 0.09, (0, 0.1, 0.62), st, r, 8, 0.075, 0.0, rot=FWD)
    cyl("MuzzleRim", 0.079, 0.03, (0, 0.1, 0.672), m('yellow'), r, 8, rot=FWD)
    cyl("Bore", 0.04, 0.012, (0, 0.1, 0.684), m('black'), r, 8, rot=FWD)
    for sx in (-1, 1):
        cyl("Piston", 0.02, 0.3, (sx * 0.062, 0.19, 0.17), m('steel_l'), r, 6, rot=FWD)
        cyl("PistonCap", 0.028, 0.09, (sx * 0.062, 0.19, 0.07), m('red'), r, 6, rot=FWD)
    pipe("Handle", [(0, 0.17, 0.33), (0, 0.27, 0.3), (0, 0.27, 0.12), (0, 0.17, 0.09)], 0.016, m('leather'), r, 5)
    box("Stock", (0.07, 0.1, 0.17), (0, 0.075, -0.2), m('leather'), r, 0.016)
    box("Butt", (0.08, 0.16, 0.04), (0, 0.06, -0.3), m('rubber'), r, 0.012)
    grip(r, -0.03, -0.04)
    guard(r, 0.05, 0.0)
    return r


def storm_coil():
    r = lp.empty("storm_coil")
    d, bl, cu, v = m('steel_d'), m('blue'), m('rust_l'), m('volt')
    box("Body", (0.11, 0.13, 0.26), (0, 0.095, 0.0), bl, r, 0.02)
    box("Spine", (0.05, 0.03, 0.3), (0, 0.17, 0.02), d, r, 0.008)
    cyl("Rotor", 0.075, 0.07, (0, 0.1, -0.15), cu, r, 10, bevel=0.012, rot=FWD)
    cyl("RotorGlow", 0.05, 0.08, (0, 0.1, -0.155), v, r, 8, rot=FWD)
    cyl("BarrelCore", 0.03, 0.36, (0, 0.1, 0.3), v, r, 8, rot=FWD)
    for i in range(6):
        cyl("Winding", 0.066 - i * 0.003, 0.026, (0, 0.1, 0.165 + i * 0.045), cu if i % 2 == 0 else d, r, 10, rot=FWD)
    cyl("Collar", 0.06, 0.04, (0, 0.1, 0.45), d, r, 8, rot=FWD)
    for i in range(3):
        a = math.radians(90 + 120 * i)
        x, y = math.cos(a), math.sin(a)
        seg("Prong", (x * 0.045, 0.1 + y * 0.045, 0.45), (x * 0.085, 0.1 + y * 0.085, 0.55), 0.022, 0.022, m('steel'), r)
        seg("ProngTip", (x * 0.085, 0.1 + y * 0.085, 0.545), (x * 0.05, 0.1 + y * 0.05, 0.64), 0.018, 0.018, m('chalk'), r)
    bev.blob("Orb", (0.036, 0.036, 0.036), (0, 0.1, 0.57), [v], r, jit=0.0, subdiv=1)
    for i in range(3):
        cyl("Insulator", 0.036 - i * 0.004, 0.018, (0, 0.2 + i * 0.024, -0.04), m('chalk'), r, 8)
    pipe("Cable", [(0, 0.255, -0.04), (0.05, 0.25, 0.02), (0.08, 0.18, 0.09), (0.055, 0.12, 0.15)], 0.011, m('black'), r, 5)
    box("Window", (0.116, 0.04, 0.1), (0, 0.1, 0.03), v, r, 0)
    box("Stock", (0.05, 0.05, 0.16), (0, 0.06, -0.23), d, r, 0.01)
    box("Butt", (0.065, 0.15, 0.035), (0, 0.05, -0.31), m('rubber'), r, 0.012)
    grip(r, -0.03, -0.03)
    guard(r, 0.05, 0.0)
    return r


def scrap_launcher():
    r = lp.empty("scrap_launcher")
    ru, d, st = m('rust'), m('steel_d'), m('steel')
    cyl("Barrel", 0.095, 0.5, (0, 0.13, 0.27), ru, r, 10, rot=FWD)
    cyl("Mouth", 0.098, 0.12, (0, 0.13, 0.56), d, r, 10, 0.13, rot=FWD)
    cyl("Bore", 0.112, 0.012, (0, 0.13, 0.62), m('black'), r, 10, rot=FWD)
    for i in range(5):
        a = math.radians(90 + 72 * i)
        box("Tooth", (0.045, 0.03, 0.05), (math.cos(a) * 0.122, 0.13 + math.sin(a) * 0.122, 0.62), st, r, 0, rot=(0, 0, math.degrees(a) - 90))
    for z in (0.18, 0.42):
        cyl("Hoop", 0.105, 0.03, (0, 0.13, z), st, r, 10, rot=FWD)
    box("Patch", (0.02, 0.09, 0.13), (0.093, 0.14, 0.3), m('blue'), r, 0.004, rot=(0, 0, 4))
    box("PatchL", (0.02, 0.1, 0.12), (-0.093, 0.14, 0.31), m('yellow'), r, 0.004, rot=(0, 0, -5))
    box("Breech", (0.17, 0.19, 0.2), (0, 0.11, -0.03), d, r, 0.024)
    # hopper with scrap
    prism("Hopper", [(-0.09, 0), (0.09, 0), (0.12, 0.1), (-0.12, 0.1)], (0.06, 0.1, 0, 0.1), (0, 0.2, 0.02), m('rust_l'), r)
    for i, (x, z, t, c) in enumerate([(-0.04, -0.03, 20, 'steel'), (0.045, 0.02, -30, 'red'), (-0.01, 0.075, 50, 'steel_l')]):
        box("Scrap", (0.085, 0.05, 0.07), (x, 0.31, z), m(c), r, 0, rot=(t, t * 1.5, 25 - i * 30))
    for sx in (-1, 1):
        cyl("Ram", 0.022, 0.24, (sx * 0.07, 0.035, 0.18), m('steel_l'), r, 6, rot=FWD)
    pipe("Exhaust", [(0.09, 0.1, -0.1), (0.125, 0.13, -0.14), (0.125, 0.24, -0.16)], 0.02, st, r, 6)
    cyl("Shoulder", 0.075, 0.17, (0, 0.1, -0.2), m('leather'), r, 8, 0.06, rot=(-90, 0, 0))
    cyl("Pad", 0.075, 0.035, (0, 0.1, -0.295), m('rubber'), r, 8, rot=FWD)
    grip(r, -0.02, -0.05)
    guard(r, 0.05, -0.01)
    return r


# ---------------------------------------------------------------- trophies, gear, throwables

def _mask(r, y0, k, lens='ember'):
    """Welding mask, y0 = lower edge, k = scale. Head radius it closes around: 0.235 * k."""
    d = m('steel_d')
    rows = [(y0, 0.13, 0.17, 0.05), (y0 + 0.09, 0.2, 0.225, 0.035), (y0 + 0.2, 0.235, 0.245, 0.02),
            (y0 + 0.33, 0.235, 0.24, 0.02), (y0 + 0.39, 0.215, 0.215, 0.02)]
    rows = [(y0 + (y - y0) * k, rx * k, rz * k, dz * k) for y, rx, rz, dz in rows]
    shell("Shell", rows, d, r, 7, -92, 92, 0.018 * k)
    Y = lambda t: y0 + t * k
    box("Frame", (0.27 * k, 0.12 * k, 0.05 * k), (0, Y(0.255), 0.262 * k), m('rust'), r, 0)
    box("Lens", (0.21 * k, 0.066 * k, 0.052 * k), (0, Y(0.255), 0.27 * k), m(lens), r, 0)
    box("Brow", (0.29 * k, 0.022 * k, 0.07 * k), (0, Y(0.325), 0.26 * k), m('steel'), r, 0, rot=(12, 0, 0))
    for i in range(2):
        box("Slot", (0.1 * k, 0.012 * k, 0.03 * k), (0, Y(0.06 + 0.034 * i), (0.228 + 0.014 * i) * k), m('black'), r, 0, rot=(-22, 0, 0))
    for sx in (-1, 1):
        cyl("Hinge", 0.038 * k, 0.03 * k, (sx * 0.238 * k, Y(0.26), 0.02 * k), m('yellow'), r, 8, rot=SIDE)


def welding_mask():
    r = lp.empty("welding_mask")
    _mask(r, 0.0, 0.8)
    shell("Strap", [(0.19, 0.192, 0.18, 0.01), (0.225, 0.192, 0.18, 0.01)], m('leather'), r, 6, 90, 270, 0.012)
    return r


def dynamo_core():
    r = lp.empty("dynamo_core")
    d, cu, v = m('steel_d'), m('rust_l'), m('volt')
    for y, k in ((0.03, 1.0), (0.31, 1.0)):
        cyl("Plate", 0.15, 0.05, (0, y, 0), d, r, 10, bevel=0.014)
        cyl("PlateRing", 0.105, 0.064, (0, y, 0), m('yellow'), r, 10)
    cyl("Core", 0.075, 0.24, (0, 0.17, 0), v, r, 10)
    for i in range(4):
        cyl("Coil", 0.098, 0.026, (0, 0.092 + i * 0.052, 0), cu, r, 10)
    for i in range(3):
        a = math.radians(30 + 120 * i)
        cyl("Post", 0.016, 0.26, (math.cos(a) * 0.122, 0.17, math.sin(a) * 0.122), m('steel_l'), r, 6)
    cyl("Shaft", 0.03, 0.09, (0, 0.375, 0), m('steel_l'), r, 8)
    ring("Eye", 0.032, 0.01, (0, 0.44, 0), m('steel'), r, 'z', 8, 4)
    pipe("Cable", [(0.05, 0.34, 0.03), (0.17, 0.33, 0.07), (0.185, 0.2, 0.08), (0.15, 0.07, 0.06), (0.21, 0.015, 0.1)], 0.012, m('black'), r, 5)
    return r


def compactor_plate():
    r = lp.empty("compactor_plate")
    ru, d, y = m('rust'), m('steel_d'), m('yellow')
    # a crushed car door panel bolted on a press jaw
    shell("Plate", [(0.02, 0.25, 0.165, -0.055), (0.12, 0.26, 0.17, -0.05), (0.36, 0.28, 0.19, -0.06), (0.45, 0.27, 0.185, -0.06)],
          m('blue'), r, 6, -80, 80, 0.028)
    box("JawTop", (0.44, 0.07, 0.07), (0, 0.4, 0.1), d, r, 0.014)
    box("JawBottom", (0.36, 0.07, 0.07), (0, 0.08, 0.1), d, r, 0.014)
    for i in range(4):
        prism("Tooth", [(-0.03, 0), (0.03, 0), (0.03, 0.05)], 0.028, (-0.12 + i * 0.08, 0.115, 0.115), m('steel_l'), r)
        prism("ToothTop", [(-0.03, 0), (0.03, -0.05), (0.03, 0)], 0.028, (-0.12 + i * 0.08, 0.365, 0.115), m('steel_l'), r)
    hazard(r, 0.36, 0.05, (0, 0.4, 0.14), 5)
    cyl("Hub", 0.066, 0.06, (0, 0.24, 0.135), ru, r, 8, bevel=0.01, rot=FWD)
    cyl("Piston", 0.036, 0.09, (0, 0.24, 0.17), m('steel_l'), r, 8, rot=FWD)
    for sx in (-1, 1):
        box("Weld", (0.05, 0.25, 0.03), (sx * 0.185, 0.24, 0.055), ru, r, 0.006, rot=(0, sx * 45, 0))
    bolts(r, [(sx * 0.14, 0.08, 0.14) for sx in (-1, 1)], y, 0.03)
    return r


def fire_bottle():
    r = lp.empty("fire_bottle")
    g = m('glass')
    shell("Bottle", [(0.0, 0.056, 0.056, 0), (0.012, 0.066, 0.066, 0), (0.14, 0.066, 0.066, 0), (0.175, 0.05, 0.05, 0),
                     (0.2, 0.026, 0.026, 0), (0.25, 0.024, 0.024, 0)], g, r, 10, cap=True)
    cyl("Fuel", 0.068, 0.05, (0, 0.035, 0), m('rust_l'), r, 10)
    cyl("Label", 0.0685, 0.052, (0, 0.092, 0), m('chalk'), r, 10)
    box("Mark", (0.03, 0.03, 0.01), (0, 0.092, 0.064), m('red'), r, 0, rot=(0, 0, 45))
    box("MarkL", (0.01, 0.03, 0.03), (0.0655, 0.092, 0), m('red'), r, 0, rot=(45, 0, 0))
    cyl("Lip", 0.032, 0.018, (0, 0.243, 0), g, r, 8)
    box("Rag", (0.034, 0.06, 0.034), (0, 0.27, 0), m('cloth'), r, 0.006, rot=(0, 20, 8))
    seg("RagTail", (0.02, 0.262, 0.01), (0.062, 0.19, 0.03), 0.034, 0.012, m('cloth'), r)
    shell("Flame", [(0.28, 0.018, 0.018, 0), (0.315, 0.042, 0.038, 0.004), (0.35, 0.03, 0.028, -0.004), (0.41, 0.003, 0.003, 0.012)],
          m('ember'), r, 7, cap=True)
    shell("FlameCore", [(0.285, 0.022, 0.022, 0.018), (0.315, 0.026, 0.026, 0.024), (0.355, 0.002, 0.002, 0.02)], m('core'), r, 6, cap=True)
    shell("FlameCoreL", [(0.285, 0.02, 0.02, 0), (0.315, 0.024, 0.024, 0), (0.355, 0.002, 0.002, 0)], m('core'), r, 6, cap=True).location.x = -0.022
    return r


def shock_grenade():
    r = lp.empty("shock_grenade")
    d, bl, v = m('steel_d'), m('blue'), m('volt')
    cyl("Foot", 0.066, 0.032, (0, 0.016, 0), d, r, 10, bevel=0.008)
    cyl("Body", 0.056, 0.17, (0, 0.105, 0), bl, r, 10)
    for y in (0.065, 0.105, 0.145):
        cyl("Charge", 0.061, 0.016, (0, y, 0), v, r, 10)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        box("Rib", (0.016, 0.16, 0.016), (math.cos(a) * 0.06, 0.105, math.sin(a) * 0.06), m('steel_l'), r, 0, rot=(0, 45, 0))
    cyl("Head", 0.066, 0.03, (0, 0.195, 0), d, r, 10, bevel=0.008)
    for i in range(3):
        a = math.radians(90 + 120 * i)
        box("Electrode", (0.014, 0.05, 0.014), (math.cos(a) * 0.045, 0.23, math.sin(a) * 0.045), m('rust_l'), r, 0)
    cyl("Neck", 0.026, 0.05, (0, 0.23, 0), m('chalk'), r, 8, 0.02)
    cyl("Cap", 0.026, 0.02, (0, 0.262, 0), m('steel'), r, 8)
    box("LeverTop", (0.085, 0.014, 0.026), (-0.035, 0.274, 0), m('yellow'), r, 0)
    seg("Lever", (-0.075, 0.274, 0), (-0.092, 0.12, 0), 0.026, 0.012, m('yellow'), r)
    ring("Ring", 0.027, 0.006, (0.05, 0.262, 0), m('steel_l'), r, 'z', 10, 4)
    return r


# ---------------------------------------------------------------- enemy accessories

def Acc_WeldMask():
    r = lp.empty("Acc_WeldMask")
    _mask(r, 0.0, 1.0)
    shell("Strap", [(0.24, 0.235, 0.235, 0.0), (0.285, 0.235, 0.235, 0.0)], m('leather'), r, 5, 90, 270, 0.014)
    return r


def _hat(r, key, dark):
    c = m(key)
    shell("Dome", [(0.02, 0.255, 0.265, 0), (0.12, 0.25, 0.26, 0), (0.21, 0.19, 0.2, 0), (0.255, 0.09, 0.1, 0)], c, r, 12, cap=True)
    shell("Brim", [(0.0, 0.285, 0.3, 0.015), (0.03, 0.27, 0.28, 0.005)], c, r, 12, cap=True)
    prism("Peak", [(0.2, 0.0), (0.37, -0.0), (0.36, 0.022), (0.2, 0.05)], (0.17, 0.13, 0, 0.05), (0, 0, 0), c, r)
    prism("Ridge", [(-0.25, 0.1), (-0.17, 0.235), (0, 0.29), (0.17, 0.235), (0.255, 0.1), (0.2, 0.1), (-0.2, 0.1)], 0.028, (0, 0, 0), m(dark), r)


def Acc_YellowHelmet():
    r = lp.empty("Acc_YellowHelmet")
    _hat(r, 'yellow', 'rust')
    box("LampBox", (0.1, 0.075, 0.05), (0, 0.12, 0.27), m('black'), r, 0.01)
    cyl("Lamp", 0.028, 0.02, (0, 0.12, 0.298), m('core'), r, 8, rot=FWD)
    for sx in (-1, 1):
        cyl("Muff", 0.062, 0.05, (sx * 0.265, -0.015, 0.0), m('steel_d'), r, 8, 0.05, rot=(0, 0, -90 * sx))
    return r


def Acc_WhiteHelmet():
    r = lp.empty("Acc_WhiteHelmet")
    _hat(r, 'chalk', 'red')
    shell("Band", [(0.045, 0.264, 0.274, 0), (0.09, 0.261, 0.271, 0)], m('red'), r, 12)
    box("Badge", (0.09, 0.075, 0.02), (0, 0.115, 0.268), m('yellow'), r, 0.008, rot=(-6, 0, 0))
    return r


def Acc_InsulatorHelm():
    r = lp.empty("Acc_InsulatorHelm")
    shell("Dome", [(0.0, 0.262, 0.27, 0), (0.12, 0.255, 0.262, 0), (0.2, 0.18, 0.19, 0)], m('blue'), r, 10, cap=True)
    shell("Rim", [(-0.005, 0.28, 0.288, 0), (0.035, 0.272, 0.28, 0)], m('steel_d'), r, 10)
    for i, k in enumerate((0.12, 0.1, 0.08)):
        cyl("Disc", k, 0.026, (0, 0.215 + i * 0.045, 0), m('chalk'), r, 8, k * 0.75)
        cyl("DiscNeck", 0.045, 0.024, (0, 0.238 + i * 0.045, 0), m('rust_l'), r, 5)
    cyl("Spark", 0.036, 0.05, (0, 0.355, 0), m('volt'), r, 6, 0.02)
    shell("Visor", [(0.045, 0.27, 0.278, 0), (0.1, 0.264, 0.272, 0)], m('volt'), r, 4, -48, 48, 0.012)
    for sx in (-1, 1):
        cyl("Coil", 0.05, 0.05, (sx * 0.27, 0.06, 0), m('rust_l'), r, 6, rot=SIDE)
    return r


def _harness(r, w=0.36, h=0.5, z=0.12):
    """Straps on the side of the body (+z), back plate behind them."""
    box("BackPlate", (w, h, 0.03), (0, 0.06 + h / 2, z), m('steel_d'), r, 0)
    for sx in (-1, 1):
        box("Strap", (0.05, h * 0.75, 0.014), (sx * w * 0.36, 0.1 + h * 0.4, z + 0.022), m('leather'), r, 0)


def _bottle(r, x, rad, h, key, band, z=-0.02):
    cyl("Bottle", rad, h - rad * 0.6, (x, (h - rad * 0.6) / 2, z), m(key), r, 9)
    cyl("Neck", rad, rad * 0.6, (x, h - rad * 0.3, z), m(key), r, 9, rad * 0.4)
    cyl("Band", rad * 1.05, 0.04, (x, h * 0.6, z), m(band), r, 9)


def Acc_GasTank():
    r = lp.empty("Acc_GasTank")
    _harness(r)
    _bottle(r, -0.11, 0.125, 0.6, 'red', 'steel_d')
    _bottle(r, 0.145, 0.095, 0.52, 'rust_l', 'steel_d')
    for x, y in ((-0.11, 0.625), (0.145, 0.545)):
        cyl("Valve", 0.03, 0.06, (x, y, -0.02), m('steel_l'), r, 6)
    cyl("Wheel", 0.05, 0.018, (-0.11, 0.67, -0.02), m('yellow'), r, 5)
    box("Warn", (0.1, 0.1, 0.012), (-0.11, 0.33, -0.143), m('yellow'), r, 0, rot=(0, 0, 45))
    pipe("Hose", [(-0.09, 0.62, -0.03), (0.0, 0.69, -0.03), (0.09, 0.66, -0.03), (0.14, 0.56, -0.02)], 0.016, m('black'), r, 4)
    cyl("Pilot", 0.02, 0.05, (0.145, 0.6, -0.02), m('volt'), r, 6, 0.0)
    return r


def Acc_CoilPack():
    r = lp.empty("Acc_CoilPack")
    _harness(r)
    box("Base", (0.44, 0.13, 0.22), (0, 0.075, -0.02), m('blue'), r, 0)
    box("Meter", (0.12, 0.05, 0.02), (0, 0.08, -0.135), m('volt'), r, 0)
    for sx in (-1, 1):
        x = sx * 0.135
        cyl("Core", 0.06, 0.4, (x, 0.33, -0.03), m('steel_d'), r, 6)
        for i in range(3):
            cyl("Winding", 0.095, 0.065, (x, 0.2 + i * 0.115, -0.03), m('rust_l'), r, 7)
        cyl("Cap", 0.1, 0.035, (x, 0.53, -0.03), m('chalk'), r, 7, 0.07)
        cyl("Glow", 0.055, 0.1, (x, 0.62, -0.03), m("volt"), r, 6, 0.03)
    seg("Bridge", (-0.135, 0.36, -0.13), (0.135, 0.42, -0.13), 0.02, 0.02, m('volt'), r)
    return r


def Acc_SlagPot():
    r = lp.empty("Acc_SlagPot")
    _harness(r)
    shell("Pot", [(0.05, 0.12, 0.09, -0.03), (0.13, 0.2, 0.125, -0.03), (0.42, 0.235, 0.14, -0.03)], m('steel_d'), r, 10, cap=True)
    shell("Rim", [(0.4, 0.245, 0.148, -0.03), (0.455, 0.25, 0.15, -0.03)], m('rust'), r, 10)
    shell("Slag", [(0.43, 0.24, 0.142, -0.03), (0.475, 0.17, 0.1, -0.03)], m('ember'), r, 10, cap=True)
    shell("SlagCore", [(0.474, 0.11, 0.065, -0.035), (0.488, 0.07, 0.04, -0.035)], m('core'), r, 8, cap=True)
    for x, h in ((-0.09, 0.2), (0.05, 0.12), (0.13, 0.17)):
        z = -0.03 - 0.137 * math.sqrt(max(0, 1 - (x / 0.24) ** 2))
        box("Drip", (0.036, h, 0.025), (x, 0.46 - h / 2, z - 0.006), m('ember'), r, 0)
    for sx in (-1, 1):
        box("Post", (0.035, 0.66, 0.04), (sx * 0.2, 0.36, 0.09), m('rust'), r, 0)
    pipe("Bail", [(-0.2, 0.67, 0.09), (0.2, 0.67, 0.09)], 0.022, m('rust'), r, 5)
    box("Foot", (0.3, 0.06, 0.2), (0, 0.03, -0.02), m('rust'), r, 0.01)
    return r


def Acc_ToolPack():
    r = lp.empty("Acc_ToolPack")
    _harness(r, h=0.5)
    box("Box", (0.42, 0.36, 0.2), (0, 0.21, -0.02), m('olive'), r, 0.025)
    box("Lid", (0.44, 0.07, 0.22), (0, 0.41, -0.02), m('canvas'), r, 0.018)
    box("Pocket", (0.2, 0.17, 0.05), (-0.09, 0.15, -0.13), m('canvas'), r, 0)
    hazard(r, 0.4, 0.04, (0, 0.31, -0.123), 4)
    box("Radio", (0.12, 0.13, 0.05), (0.125, 0.16, -0.125), m('steel_d'), r, 0)
    box("RadioLed", (0.07, 0.03, 0.01), (0.125, 0.19, -0.153), m('alarm'), r, 0)
    cyl("Antenna", 0.01, 0.3, (0.17, 0.55, 0.03), m('steel_l'), r, 5)
    cyl("AntennaTip", 0.022, 0.03, (0.17, 0.69, 0.03), m('alarm'), r, 6)
    # folded turret legs and a wrench
    cyl("Leg", 0.026, 0.5, (0, 0.475, -0.03), m('steel'), r, 6, rot=SIDE)
    cyl("LegB", 0.026, 0.46, (0, 0.475, 0.04), m('steel_d'), r, 6, rot=SIDE)
    seg("Wrench", (-0.15, 0.3, -0.06), (-0.17, 0.6, -0.06), 0.03, 0.03, m('steel_l'), r)
    box("WrenchHead", (0.08, 0.06, 0.03), (-0.17, 0.61, -0.06), m('steel_l'), r, 0, rot=(0, 0, 25))
    return r


def Acc_GreenTanks():
    r = lp.empty("Acc_GreenTanks")
    _harness(r)
    for sx in (-1, 1):
        x = sx * 0.125
        cyl("Tank", 0.11, 0.42, (x, 0.27, -0.03), m('olive'), r, 8)
        cyl("Window", 0.1135, 0.15, (x, 0.29, -0.03), m('gas'), r, 8)
        cyl("Foot", 0.095, 0.06, (x, 0.03, -0.03), m('steel_d'), r, 6)
        cyl("Top", 0.095, 0.07, (x, 0.51, -0.03), m('steel_d'), r, 8, 0.045)
        cyl("Valve", 0.034, 0.06, (x, 0.57, -0.03), m('yellow'), r, 5)
        box("Cage", (0.02, 0.17, 0.012), (x, 0.29, -0.147), m('steel_d'), r, 0)
    pipe("Hose", [(-0.125, 0.6, -0.03), (-0.08, 0.68, -0.02), (0.08, 0.68, -0.02), (0.125, 0.6, -0.03)], 0.02, m('black'), r, 4)
    cyl("Filter", 0.045, 0.07, (0, 0.68, -0.05), m('steel_l'), r, 6, rot=FWD)
    return r


def Acc_SteelDoor():
    r = lp.empty("Acc_SteelDoor")
    d, st, ru = m('steel_d'), m('steel'), m('rust')
    box("Slab", (0.86, 1.36, 0.05), (0, 0.7, 0.0), st, r, 0)
    for sx in (-1, 1):
        box("Side", (0.07, 1.4, 0.075), (sx * 0.415, 0.7, 0.003), d, r, 0.012)
    for y in (0.035, 0.5, 1.365):
        box("Rail", (0.78, 0.07, 0.07), (0, y, 0.005), d, r, 0)
    box("SlitFrame", (0.42, 0.15, 0.07), (0, 1.13, 0.005), ru, r, 0)
    box("Slit", (0.32, 0.055, 0.078), (0, 1.13, 0.005), m('black'), r, 0)
    box("Patch", (0.3, 0.3, 0.02), (0.17, 0.76, 0.034), ru, r, 0, rot=(0, 0, 9))
    hazard(r, 0.7, 0.11, (0, 0.27, 0.031), 4)
    bolts(r, [(sx * 0.415, y, 0.045) for sx in (-1, 1) for y in (0.15, 1.25)], m('steel_l'), 0.036)
    box("Scratch", (0.2, 0.014, 0.01), (-0.18, 0.86, 0.027), m('steel_l'), r, 0, rot=(0, 0, 33))
    pipe("Handle", [(0, 0.45, -0.02), (0, 0.46, -0.055), (0, 0.7, -0.055), (0, 0.71, -0.02)], 0.016, m('leather'), r, 4)
    return r


def Acc_CarDoor():
    r = lp.empty("Acc_CarDoor")
    c, d, ru = m('blue'), m('steel_d'), m('rust')
    # lower half: bulged panel; upper half: window frame with bars
    prism("Panel", [(-0.05, 0.02), (0.045, 0.02), (0.08, 0.2), (0.085, 0.62), (0.05, 0.84), (-0.05, 0.84)], 0.63, (0, 0, 0), c, r, 0.014)
    box("Sill", (1.3, 0.1, 0.13), (0, 0.13, 0.03), ru, r, 0)
    box("Trim", (1.22, 0.04, 0.03), (0, 0.6, 0.09), m('steel_l'), r, 0)
    seg("PostF", (-0.6, 0.82, 0), (-0.36, 1.46, 0), 0.08, 0.08, c, r)
    seg("PostB", (0.6, 0.82, 0), (0.56, 1.46, 0), 0.08, 0.08, c, r)
    seg("Roof", (-0.4, 1.46, 0), (0.6, 1.46, 0), 0.08, 0.08, c, r)
    box("Mesh", (0.98, 0.6, 0.02), (0.05, 1.12, -0.02), m('black'), r, 0)
    for i in range(3):
        seg("Bar", (-0.28 + i * 0.3, 0.84, 0.03), (-0.22 + i * 0.3, 1.44, 0.03), 0.035, 0.03, m('steel'), r)
    box("Plate", (0.52, 0.34, 0.025), (0.24, 0.38, 0.095), ru, r, 0, rot=(0, 0, -7))
    bolts(r, [(0.24 + a, 0.38 + b, 0.112) for a, b in ((-0.22, -0.1), (0.22, -0.15), (-0.19, 0.15), (0.24, 0.1))], m('steel_l'), 0.036)
    box("DoorHandle", (0.16, 0.045, 0.04), (0.4, 0.69, 0.09), m('steel_l'), r, 0)
    cyl("Mirror", 0.03, 0.09, (-0.5, 0.86, 0.06), d, r, 6)
    hazard(r, 0.42, 0.1, (-0.34, 0.36, 0.09), 4)
    pipe("Handle", [(0, 0.55, -0.04), (0, 0.56, -0.09), (0, 0.8, -0.09), (0, 0.81, -0.04)], 0.018, m('leather'), r, 4)
    return r


def Acc_TirePlates():
    r = lp.empty("Acc_TirePlates")
    ru = m('rust')
    for sx in (-1, 1):
        x = sx * 0.35
        cyl("Tyre", 0.2, 0.15, (x, 0.2, 0), m('rubber'), r, 10, bevel=0.03, rot=SIDE)
        cyl("Rim", 0.115, 0.02, (sx * 0.43, 0.2, 0), m('steel'), r, 8, rot=SIDE)
        cyl("Hub", 0.045, 0.04, (sx * 0.43, 0.2, 0), ru, r, 6, rot=SIDE)
    for sz in (-1, 1):
        box("Plate", (0.5, 0.2, 0.035), (0, 0.11, sz * 0.285), ru if sz > 0 else m('steel_d'), r, 0)
    bolts(r, [(sx * 0.2, 0.11, 0.305) for sx in (-1, 1)], m('steel_l'), 0.036)
    hazard(r, 0.3, 0.06, (0, 0.11, 0.3), 3)
    return r


def Acc_RivetShoulders():
    r = lp.empty("Acc_RivetShoulders")
    for sx in (-1, 1):
        g = grp("Pad", r, (sx * 0.33, 0, 0), rot=(0, 0, -14 * sx))
        shell("Pauldron", [(0.04, 0.135, 0.2, 0), (0.18, 0.13, 0.19, 0), (0.29, 0.085, 0.12, 0), (0.32, 0.03, 0.04, 0)], m('steel_d'), g, 10, cap=True)
        shell("Edge", [(0.03, 0.145, 0.21, 0), (0.075, 0.143, 0.208, 0)], m('rust'), g, 10)
        for a in (-60, 0, 60):
            t = math.radians(a)
            box("Rivet", (0.04, 0.04, 0.04), (sx * math.cos(t) * 0.125, 0.15, math.sin(t) * 0.185), m('rust_l'), g, 0, rot_y=a)
        cyl("Spike", 0.034, 0.1, (0, 0.35, 0), m('steel_l'), g, 5, 0.006)
    for sz in (-1, 1):
        box("Strap", (0.46, 0.07, 0.025), (0, 0.12, sz * 0.285), m('leather'), r, 0)
    box("Buckle", (0.09, 0.09, 0.03), (0, 0.12, 0.293), m('yellow'), r, 0)
    return r


def Acc_Megaphone():
    r = lp.empty("Acc_Megaphone")
    c = m('chalk')
    cyl("Horn", 0.04, 0.22, (0, 0.11, 0.13), c, r, 10, 0.098, rot=FWD)
    cyl("Rim", 0.1, 0.022, (0, 0.11, 0.245), m('red'), r, 10, rot=FWD)
    cyl("Inside", 0.082, 0.012, (0, 0.11, 0.254), m('black'), r, 10, rot=FWD)
    cyl("Body", 0.05, 0.11, (0, 0.11, -0.03), m('red'), r, 8, bevel=0.008, rot=FWD)
    cyl("Mouth", 0.03, 0.05, (0, 0.11, -0.105), m('black'), r, 8, 0.044, rot=(-90, 0, 0))
    box("Grip", (0.042, 0.14, 0.055), (0, -0.02, 0), m('rubber'), r, 0.01, rot=(10, 0, 0))
    cyl("Knob", 0.018, 0.02, (0, 0.165, -0.03), m('yellow'), r, 6)
    return r


def Acc_SawBlade():
    r = lp.empty("Acc_SawBlade")
    o = m('rust_l')
    # circular blade with teeth on a motor handle
    bm = bmesh.new()
    n, vs = 10, ([], [])
    for i in range(n):
        for rad, da in ((0.2, 0.0), (0.165, 0.55)):
            a = 2 * math.pi * (i + da) / n
            for k, x in enumerate((-0.009, 0.009)):
                vs[k].append(bm.verts.new(U(x, math.cos(a) * rad, math.sin(a) * rad)))
    bm.faces.new(vs[0])
    bm.faces.new(list(reversed(vs[1])))
    for i in range(2 * n):
        j = (i + 1) % (2 * n)
        bm.faces.new([vs[0][i], vs[0][j], vs[1][j], vs[1][i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bev._obj("Blade", bm, m('steel_l'), (0, 0.1, 0.36), (0, 0, 0), r)
    cyl("Hot", 0.13, 0.024, (0, 0.1, 0.36), m('ember'), r, 12, rot=SIDE)
    cyl("Disc", 0.1, 0.03, (0, 0.1, 0.36), m('steel_d'), r, 10, rot=SIDE)
    cyl("Hub", 0.04, 0.07, (0, 0.1, 0.36), m('yellow'), r, 6, rot=SIDE)
    pipe("HoodBar", [(0, 0.2, 0.12), (0, 0.29, 0.2), (0, 0.33, 0.32), (0, 0.315, 0.42)], 0.02, o, r, 5)
    for sx in (-1, 1):
        seg("Arm", (sx * 0.032, 0.08, 0.06), (sx * 0.032, 0.1, 0.36), 0.012, 0.05, m('steel'), r)
    box("Motor", (0.078, 0.13, 0.17), (0, 0.09, 0.04), o, r, 0.018)
    box("MotorCap", (0.07, 0.09, 0.04), (0, 0.09, -0.06), m('black'), r, 0)
    box("Grip", (0.045, 0.13, 0.06), (0, -0.03, -0.01), m('rubber'), r, 0.01, rot=(12, 0, 0))
    return r


def Acc_SledgeHammer():
    """The Foreman's hammer, held in the left hand (BossAnimator): grip in the origin, shaft along +z."""
    r = lp.empty("Acc_SledgeHammer")
    pipe("Shaft", [(0, 0, -0.17), (0, 0, 0.68)], 0.028, m('leather'), r, 6)
    cyl("Pommel", 0.04, 0.05, (0, 0, -0.18), m('steel_d'), r, 6, rot=FWD)
    for z in (-0.06, 0.0, 0.06):
        cyl("Wrap", 0.036, 0.035, (0, 0, z), m('rubber'), r, 6, rot=FWD)
    cyl("Collar", 0.05, 0.07, (0, 0, 0.56), m('steel_d'), r, 6, rot=FWD)
    box("Head", (0.19, 0.34, 0.19), (0, 0, 0.68), m('steel_d'), r, 0.02)
    for sy in (-1, 1):
        box("Face", (0.225, 0.06, 0.225), (0, sy * 0.185, 0.68), m('steel_l'), r, 0.02)
        box("Band", (0.205, 0.035, 0.205), (0, sy * 0.10, 0.68), m('yellow'), r, 0)
    box("Glow", (0.10, 0.09, 0.205), (0, 0, 0.68), m('ember'), r, 0)
    return r


# ---------------------------------------------------------------- own models

def Drone_Spotter():
    r = lp.empty("Drone_Spotter")
    d, st, y = m('steel_d'), m('steel'), m('yellow')
    box("Hull", (0.32, 0.15, 0.4), (0, 0.27, 0), d, r, 0.03, taper=0.8)
    box("Top", (0.2, 0.06, 0.26), (0, 0.365, -0.02), y, r, 0, taper=0.8)
    cyl("EyeRing", 0.075, 0.06, (0, 0.25, 0.2), st, r, 8, rot=FWD)
    cyl("Eye", 0.054, 0.07, (0, 0.25, 0.205), m('alarm'), r, 8, rot=FWD)
    cyl("Barrel", 0.018, 0.2, (0, 0.13, 0.17), m('steel_l'), r, 6, rot=FWD)
    box("GunBox", (0.09, 0.09, 0.14), (0, 0.14, 0.03), m('black'), r, 0)
    for i, (sx, sz) in enumerate(((-1, 1), (1, 1), (1, -1), (-1, -1))):
        seg("Arm", (sx * 0.12, 0.3, sz * 0.13), (sx * 0.33, 0.37, sz * 0.33), 0.045, 0.035, st, r)
        cyl("RotorMotor", 0.036, 0.09, (sx * 0.33, 0.385, sz * 0.33), m('black'), r, 6)
        ring("Guard", 0.155, 0.013, (sx * 0.33, 0.4, sz * 0.33), y if sz > 0 else m('rust'), r, 'y', 9, 3)
        a = grp(f"Anim_Rotor_{i}", r, (sx * 0.33, 0.445, sz * 0.33))
        for rot in (20, 110):
            box("Blade", (0.27, 0.008, 0.03), (0, 0, 0), m('black'), a, 0, rot=(0, rot, 0))
        cyl("Cap", 0.02, 0.03, (0, 0.0, 0), m('steel_l'), a, 5)
    for sx in (-1, 1):
        pipe("Skid", [(sx * 0.12, 0.2, -0.1), (sx * 0.2, 0.012, -0.16), (sx * 0.2, 0.012, 0.16), (sx * 0.12, 0.2, 0.1)], 0.012, st, r, 3)
    cyl("Antenna", 0.007, 0.13, (0.08, 0.435, -0.12), m('steel_l'), r, 4)
    lp.empty("Light", U(0, 0.25, 0.25), r)
    return r


def Turret_Small():
    r = lp.empty("Turret_Small")
    d, st, y = m('steel_d'), m('steel'), m('yellow')
    for a in (45, 135, 225, 315):
        t = math.radians(a)
        x, z = math.sin(t), math.cos(t)
        seg("Leg", (x * 0.06, 0.5, z * 0.06), (x * 0.48, 0.04, z * 0.48), 0.05, 0.05, st, r, 0.008)
        box("Foot", (0.11, 0.04, 0.11), (x * 0.48, 0.02, z * 0.48), m('rubber'), r, 0)
    cyl("Post", 0.06, 0.34, (0, 0.46, 0), d, r, 8)
    cyl("Swivel", 0.12, 0.05, (0, 0.63, 0), y, r, 10)
    h = grp("Anim_Head", r, (0, 0.66, 0))
    box("Head", (0.24, 0.2, 0.3), (0, 0.12, -0.03), m('olive'), h, 0.022)
    prism("Shield", [(0.13, -0.02), (0.17, -0.02), (0.13, 0.3), (0.09, 0.3)], 0.22, (0, 0, 0), m('rust'), h, 0.008)
    for sx in (-1, 1):
        cyl("Barrel", 0.024, 0.3, (sx * 0.055, 0.12, 0.27), m('black'), h, 8, rot=FWD)
        cyl("Brake", 0.034, 0.05, (sx * 0.055, 0.12, 0.41), st, h, 8, rot=FWD)
    box("Ammo", (0.12, 0.16, 0.18), (0.18, 0.09, -0.04), d, h, 0.012)
    box("AmmoBand", (0.124, 0.03, 0.184), (0.18, 0.11, -0.04), y, h, 0)
    box("Sensor", (0.07, 0.05, 0.05), (0, 0.26, 0.05), m('black'), h, 0)
    box("Eye", (0.045, 0.025, 0.052), (0, 0.26, 0.053), m('alarm'), h, 0)
    cyl("Antenna", 0.009, 0.2, (-0.09, 0.32, -0.12), m('steel_l'), h, 4)
    cyl("AntennaTip", 0.018, 0.025, (-0.09, 0.425, -0.12), m('alarm'), h, 6)
    lp.empty("MuzzlePoint", U(0, 0.12, 0.45), h)
    return r


def Tesla_Coil():
    r = lp.empty("Tesla_Coil")
    d, cu, v = m('steel_d'), m('rust_l'), m('volt')
    box("Base", (0.46, 0.09, 0.46), (0, 0.065, 0), d, r, 0.02)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Foot", (0.1, 0.05, 0.1), (sx * 0.2, 0.025, sz * 0.2), m('rubber'), r, 0)
    box("Case", (0.32, 0.14, 0.32), (0, 0.17, 0), m('blue'), r, 0.02, taper=0.85)
    box("Meter", (0.12, 0.05, 0.02), (0, 0.17, 0.155), v, r, 0, rot=(-10, 0, 0))
    cyl("Column", 0.07, 0.6, (0, 0.52, 0), v, r, 8)
    for i in range(6):
        cyl("Winding", 0.105 - i * 0.005, 0.045, (0, 0.29 + i * 0.085, 0), cu, r, 10)
    for i in range(2):
        cyl("Insulator", 0.12 - i * 0.02, 0.035, (0, 0.8 + i * 0.045, 0), m('chalk'), r, 10, 0.08 - i * 0.02)
    h = grp("Anim_Head", r, (0, 1.0, 0))
    ring("Torus", 0.17, 0.05, (0, 0, 0), m('steel'), h, 'y', 12, 6)
    cyl("Hub", 0.13, 0.03, (0, 0, 0), d, h, 8)
    for a in (45, 165, 285):
        t = math.radians(a)
        seg("Spike", (math.sin(t) * 0.17, 0.03, math.cos(t) * 0.17), (math.sin(t) * 0.2, 0.12, math.cos(t) * 0.2), 0.016, 0.016, cu, h)
    bev.blob("Orb", (0.085, 0.085, 0.085), (0, 0.115, 0), [v], h, jit=0.0, subdiv=1)
    return r


# ---------------------------------------------------------------- lists

WEAPONS = [nail_gun, dust_torch, rivet_cannon, storm_coil, scrap_launcher]
OTHER = [welding_mask, dynamo_core, compactor_plate, fire_bottle, shock_grenade]
# bones of Character.fbx in Unity axes, model origin on the character in the bind pose, target size (x, height, z)
BONES = dict(Head=(0, 0.993, 0), Chest=(0, 0.798, 0), HandL=(-0.359, 0.535, 0.023), HandR=(0.34, 0.49, 0.04))
ACC = {
    Acc_WeldMask: ("Head", (0, 0.9, 0), None), Acc_InsulatorHelm: ("Head", (0, 1.17, 0), None),
    Acc_WhiteHelmet: ("Head", (0, 1.18, 0), None), Acc_YellowHelmet: ("Head", (0, 1.18, 0), None),
    Acc_GasTank: ("Chest", (0, 0.5, -0.4), (0.5, 0.7, 0.3)), Acc_CoilPack: ("Chest", (0, 0.5, -0.4), (0.5, 0.7, 0.3)),
    Acc_SlagPot: ("Chest", (0, 0.5, -0.4), (0.5, 0.7, 0.3)), Acc_ToolPack: ("Chest", (0, 0.5, -0.4), (0.5, 0.7, 0.3)),
    Acc_GreenTanks: ("Chest", (0, 0.5, -0.4), (0.5, 0.7, 0.3)),
    Acc_SteelDoor: ("HandL", (-0.36, 0.04, 0.2), (0.9, 1.4, 0.12)), Acc_CarDoor: ("HandL", (-0.36, 0.04, 0.24), (1.3, 1.5, 0.2)),
    Acc_TirePlates: ("Chest", (0, 0.75, 0), (0.9, 0.4, 0.62)), Acc_RivetShoulders: ("Chest", (0, 0.77, 0), (0.95, 0.4, 0.62)),
    Acc_Megaphone: ("HandR", (0.34, 0.49, 0.04), (0.2, 0.3, 0.4)), Acc_SawBlade: ("HandR", (0.34, 0.49, 0.04), (0.08, 0.5, 0.7)),
    Acc_SledgeHammer: ("HandL", (-0.34, 0.49, 0.04), None),
}
MODELS = {Drone_Spotter: (1.0, 0.5, 1.0), Turret_Small: (0.8, 1.1, 0.8), Tesla_Coil: (0.5, 1.2, 0.5)}
IN_HAND = (Acc_Megaphone, Acc_SawBlade, Acc_SledgeHammer)
# painted icons that exist already and stay
KEEP_ICONS = ("nail_gun", "dust_torch")


def fit(root, size, centre):
    """Small stretch to the exact size of the plan (the parts are built within a few percent of it)."""
    k = [1.0, 1.0, 1.0]
    b = contract.measure(root)
    lo_y = b["ground"]
    have = (b["size"][0], b["size"][1] - lo_y, b["size"][2])
    if size:
        k = [size[i] / have[i] for i in range(3)]
        if max(abs(q - 1) for q in k) > 0.12:
            print("STRETCH", root.name, [round(q, 2) for q in k])
    cx, cz = b["centre"] if centre else (0.0, 0.0)
    y0 = lo_y if centre else 0.0
    # Unity x = -Blender x, z = -Blender y
    for o in root.children:
        o.location = Vector((k[0] * (o.location.x + cx), k[2] * (o.location.y + cz), k[1] * (o.location.z - y0)))
        if o.type == 'MESH':
            o.data.transform(_scale3(k))
        else:
            for c in o.children:
                c.location = Vector((k[0] * c.location.x, k[2] * c.location.y, k[1] * c.location.z))
                if c.type == 'MESH':
                    c.data.transform(_scale3(k))


def _scale3(k):
    from mathutils import Matrix
    return Matrix.Diagonal((k[0], k[2], k[1], 1.0))


def join(parent):
    """All meshes directly under parent become one mesh "Mesh" (few renderers in the game)."""
    ms = [o for o in parent.children if o.type == 'MESH']
    if not ms:
        return
    bpy.ops.object.select_all(action='DESELECT')
    for o in ms:
        o.select_set(True)
    bpy.context.view_layer.objects.active = ms[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    # origin to the parent's origin
    from mathutils import Matrix
    o.data.transform(Matrix.Translation(o.location))
    o.location = (0, 0, 0)
    o.name = o.data.name = "Mesh"


def build(fn):
    root = fn()
    for g in [c for c in root.children if c.type == 'EMPTY' and c.name.startswith("Pad")]:
        # plain groups are only a building help
        bpy.context.view_layer.update()
        for o in list(g.children):
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
        bpy.data.objects.remove(g, do_unlink=True)
    barrel = next((o for o in root.children if o.name.startswith("Barrel")), None)
    bz = barrel.location.z if barrel else 0.1
    join(root)
    for g in [c for c in root.children if c.type == 'EMPTY' and c.children]:
        join(g)
    bpy.context.view_layer.update()
    if fn in ACC:
        bone, place, size = ACC[fn]
        fit(root, size, fn not in IN_HAND)
        if fn not in IN_HAND:
            lp.empty("Attach", U(*[BONES[bone][i] - place[i] for i in range(3)]), root)
    elif fn in MODELS:
        fit(root, MODELS[fn], True)
    elif fn in OTHER:
        fit(root, None, True)
    if fn in WEAPONS or fn is Drone_Spotter:
        bpy.context.view_layer.update()
        mb = next(o for o in root.children if o.type == 'MESH')
        front = min(v.co.y for v in mb.data.vertices if abs(v.co.x) < 0.03)
        lp.empty("MuzzlePoint", (0, front - 0.01, bz), root)
    return root


# ---------------------------------------------------------------- icons

def icon(fn, size=512, view=None):
    """Rendered icon in the look of the painted set: fills the frame, bright facets, dark outline.
    view: where the camera stands (Blender axes), None = the usual place."""
    import numpy as np
    lp.reset()
    root = build(fn)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    sh = sc.display.shading
    sh.light, sh.color_type = 'STUDIO', 'MATERIAL'
    sh.show_specular_highlight = False
    sh.show_shadows = False
    sh.show_cavity = True
    sh.cavity_type = 'BOTH'
    sh.cavity_ridge_factor, sh.cavity_valley_factor = 1.6, 1.4
    sh.curvature_ridge_factor, sh.curvature_valley_factor = 1.4, 1.0
    sc.display.render_aa = '16'
    cd = bpy.data.cameras.new("IconCam")
    cd.type = 'ORTHO'
    cam = bpy.data.objects.new("IconCam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    gun = fn in WEAPONS
    # guns: side view, barrel up right. The rest: front, a little from the side and above
    d = Vector((-1.0, -0.4, 0.42)) if gun else Vector((-0.42, -1.0, 0.45))
    if view is not None:
        d = Vector(view)
    q = (-d).normalized().to_track_quat('-Z', 'Y').to_matrix()
    if gun:
        from mathutils import Matrix
        q = q @ Matrix.Rotation(math.radians(-32), 3, 'Z')
    bpy.context.view_layer.update()
    pts = [q.transposed() @ (o.matrix_world @ v.co) for o in root.children_recursive if o.type == 'MESH' for v in o.data.vertices]
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    cam.rotation_euler = q.to_euler()
    cam.location = q @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] + 2))
    cd.ortho_scale = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.09
    path = os.path.join(ICONS, fn.__name__ + ".png")
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
    a = px[..., 3]
    rgb = np.where(a[..., None] > 0, px[..., :3], 0)
    # brighter and richer, as in the painted set
    grey = rgb.mean(axis=2, keepdims=True)
    rgb = np.clip((grey + (rgb - grey) * 1.2) * 1.3 + 0.02, 0, 1)
    # outline: the grown alpha
    big = a.copy()
    for _ in range(5):
        p = np.pad(big, 1)
        big = np.max([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]], axis=0)
        # corners at every second step keep the edge round
        if _ % 2:
            big = np.max([big, p[:-2, :-2], p[2:, 2:], p[:-2, 2:], p[2:, :-2]], axis=0)
    line = np.array([0.075, 0.08, 0.095], dtype=np.float32)
    out = np.empty_like(px)
    out[..., :3] = rgb * a[..., None] + line * (1 - a[..., None])
    out[..., 3] = np.maximum(a, big)
    img.pixels.foreach_set(out.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    print("icon", fn.__name__)


# ---------------------------------------------------------------- contact sheets

def load_fbx(path):
    pre = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in pre]
    return next(o for o in new if o.parent is None), new


def character():
    root, objs = load_fbx(os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Character.fbx"))
    hide = ("Extra_", "Hair_", "Hat_", "Backpack_")
    dead = [o for o in objs if o.type == 'MESH' and o.parent and o.parent.name.startswith(hide)]
    for o in dead:
        bpy.data.objects.remove(o, do_unlink=True)
    return root


def holder(name, parts, turn=0):
    """Outer empty for contract.sheet (it turns the roots to the camera); turn = extra turn of the content."""
    out = lp.empty(name)
    inner = lp.empty(name + "_in", (0, 0, 0), out, (0, 0, turn))
    for p in parts:
        p.parent = inner
    return out


def sheets():
    os.makedirs(DOCS, exist_ok=True)
    lp.reset()
    contract.TILE = (600, 338)
    pairs = []
    for fn in WEAPONS:
        ref, _ = load_fbx(os.path.join(ITEMS, "rail_gun.fbx"))
        pairs.append((fn.__name__ + " (left: rail_gun)", holder("ref", [ref], 100), holder(fn.__name__, [build(fn)], 100), True))
    for fn in OTHER:
        ref, _ = load_fbx(os.path.join(ITEMS, "frag_grenade.fbx" if fn in (fire_bottle, shock_grenade) else "work_helmet.fbx"))
        pairs.append((fn.__name__, holder("ref", [ref], 20), holder(fn.__name__, [build(fn)], 20), True))
    contract.sheet(pairs, os.path.join(DOCS, "gear-items.png"), 3)

    # the ground of the stage carries ten tiles, so two sheets
    todo = list(ACC) + list(MODELS)
    for no, part in enumerate((todo[:9], todo[9:]), 1):
        lp.reset()
        pairs = []
        for fn in part:
            a, objs, turn = build(fn), [], -20
            if fn in ACC:
                bone, place, _ = ACC[fn]
                a.location = U(*place)
                turn = 150 if bone == "Chest" and place[2] < 0 else -10
                objs = [character()]
            pairs.append((fn.__name__, None, holder(fn.__name__, objs + [a], turn), True))
        contract.sheet(pairs, os.path.join(DOCS, f"gear-enemies-{no}.png"), 3)


# ---------------------------------------------------------------- main

def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else None
    every = WEAPONS + OTHER + list(ACC) + list(MODELS)
    todo = [f for f in every if only is None or f.__name__ in only]
    if "--icons" in argv:
        for fn in todo:
            if fn in WEAPONS + OTHER and fn.__name__ not in KEEP_ICONS:
                icon(fn)
        return
    if "--sheet" in argv:
        sheets()
        return
    os.makedirs(ENEMIES, exist_ok=True)
    os.makedirs(DOCS, exist_ok=True)
    report, bad = {}, 0
    for fn in todo:
        lp.reset()
        root = build(fn)
        info = contract.measure(root)
        budget = 900 if fn in WEAPONS else 700 if fn in MODELS or fn in OTHER else 350
        t = contract.tris(root)
        lo = info["ground"]
        e = dict(tris=t, budget=budget, size=[info["size"][0], round(info["size"][1] - lo, 3), info["size"][2]])
        if fn in ACC:
            bone, place, _ = ACC[fn]
            e.update(bone=bone, offset_from_bone=[round(place[i] - BONES[bone][i], 3) for i in range(3)])
        report[fn.__name__] = e
        bad += t > budget
        print(("OK  " if t <= budget else "OVER"), fn.__name__, e)
        if "--no-export" not in argv:
            lp.export_fbx(os.path.join(ITEMS if fn in WEAPONS + OTHER else ENEMIES, fn.__name__ + ".fbx"), [root])
    if only is None and "--no-export" not in argv:
        with open(os.path.join(DOCS, "gear.json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump(report, f, indent=1)
    print("gear done", len(report), "models,", bad, "over budget")


if __name__ == "__main__":
    main()
