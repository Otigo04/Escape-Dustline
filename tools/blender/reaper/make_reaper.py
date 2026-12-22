"""The Reaper of Harvest Fields: body, straw hat, scythe, sickle and his trophy. Headless:

    blender -b --factory-startup --python tools/blender/reaper/make_reaper.py -- [export] [check] [icon] [sheet=file.png]

Same style, helpers and export as the Industrial gear (make_industrial_gear.py). Unity axes (x right, y up, z front).
Reaper_Body    his own thin body instead of the ordinary one, in the rest pose of Character.fbx: one empty per bone
               ("Pivot_LegL" at the head of LegL) with one mesh under it; Scripts/Enemies/Harvest/ReaperOutfit.cs puts them on
Acc_ReaperHat  origin = centre of the footprint, "Attach" = head bone
Acc_ReaperScythe, Acc_ReaperSickle   grip in the origin, tool along +z, blade to +y, like a weapon
reaper_sickle  the trophy (Items), with its icon
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import make_industrial_gear as gear  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Harvest", "Enemies")
gear.PAL.update(coat="#3B342C", coat_d="#231F1B", coat_l="#51473A", rag="#5E5140", burlap="#A08659", burlap_d="#735D3D",
                rope="#C2A56C", straw="#C4993F", straw_d="#8E6A2C", bone="#CDBF9C", wood="#6A4C31", paint="#9A3B2E", void="#0C0B0B")

# heads of the bones of Character.fbx in Unity axes; its left side is -x
HEADS = dict(Pelvis=(0, 0.59, 0), Spine=(0, 0.65, 0), Chest=(0, 0.8, 0), Head=(0, 0.995, 0),
             ArmL=(-0.31, 0.9, 0), ElbowL=(-0.325, 0.7, 0), HandL=(-0.335, 0.53, 0.01), LegL=(-0.12, 0.54, 0), KneeL=(-0.12, 0.3, 0))
HEADS.update({k[:-1] + "R": (-v[0], v[1], v[2]) for k, v in list(HEADS.items()) if k.endswith("L")})


def cloth(name, rows, mats, parent, a0=0.0, a1=360.0, n=12, cx=0.0, tear=0.0, thick=0.012, seed=1, flip=False):
    """Cloth around a vertical axis at cx with thickness and a torn hem. rows (top to bottom): (y, rx, rz[, dz]); angle 0 =
    front, 90 = +x (flip: -x). mats: (outside, inside). tear: how far the points of the hem hang down."""
    rnd = random.Random(seed)
    full = a1 - a0 >= 360
    cols = n if full else n + 1
    drop = [(tear * (0.55 + 0.45 * rnd.random()) if i % 2 else -tear * 0.5 * rnd.random()) for i in range(cols)]
    bm = bmesh.new()

    def grid(inset):
        out = []
        for k, row in enumerate(rows):
            y, rx, rz = row[:3]
            dz = row[3] if len(row) > 3 else 0.0
            line = []
            for i in range(cols):
                a = math.radians(a0 + (a1 - a0) * i / n)
                x = math.sin(a) * (rx - inset) * (-1 if flip else 1)
                line.append(bm.verts.new(U(cx + x, y - (drop[i] if k == len(rows) - 1 else 0.0), math.cos(a) * (rz - inset) + dz)))
            out.append(line)
        return out

    outer, inner = grid(0.0), grid(thick)
    span = range(n)
    for k in range(len(rows) - 1):
        for i in span:
            j = (i + 1) % cols
            bm.faces.new([outer[k][i], outer[k][j], outer[k + 1][j], outer[k + 1][i]])
            bm.faces.new([inner[k][i], inner[k + 1][i], inner[k + 1][j], inner[k][j]]).material_index = 1
    for i in span:
        j = (i + 1) % cols
        for k in (0, -1):
            bm.faces.new([outer[k][i], outer[k][j], inner[k][j], inner[k][i]])
    if not full:
        for k in range(len(rows) - 1):
            for i in (0, -1):
                bm.faces.new([outer[k][i], outer[k + 1][i], inner[k + 1][i], inner[k][i]])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in mats], (0, 0, 0), (0, 0, 0), parent)


def tube(name, rows, key, parent, n=8, cx=0.0):
    """Closed body from rows (y, rx, rz[, dz]), top to bottom."""
    o = gear.shell(name, [(r[0], r[1], r[2], r[3] if len(r) > 3 else 0.0) for r in reversed(rows)], m(key), parent, n, cap=True)
    o.location = U(cx, 0, 0)
    return o


def straw(parent, pts, r=0.008, key="straw"):
    """Stalks: (from, to) each, a thin three-sided spike."""
    for i, (a, b) in enumerate(pts):
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        u = d.orthogonal().normalized() * r
        w = d.cross(u)
        bm = bmesh.new()
        base = [bm.verts.new(U(*(a + u * math.cos(t) + w * math.sin(t)))) for t in (0.3, 2.4, 4.5)]
        tip = bm.verts.new(U(*b))
        for k in range(3):
            bm.faces.new([base[k], base[(k + 1) % 3], tip])
        bm.faces.new(base)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bev._obj("Straw", bm, m(key if i % 3 else "straw_d"), (0, 0, 0), (0, 0, 0), parent)


# ---------------------------------------------------------------- the body

def pelvis(r):
    tube("Hips", [(0.625, 0.100, 0.080), (0.56, 0.115, 0.092), (0.49, 0.095, 0.075)], "coat_d", r)
    cloth("Yoke", [(0.645, 0.150, 0.128), (0.59, 0.176, 0.158), (0.525, 0.226, 0.196)], ("coat", "coat_d"), r, 22, 338, 14, tear=0.018, seed=3)
    ring("Rope", 0.160, 0.014, (0, 0.618, 0), m("rope"), r, 'y', 12, 4).scale = (1, 0.9, 1)
    cyl("Knot", 0.026, 0.036, (0.04, 0.612, 0.155), m("rope"), r, 6, rot=FWD)
    for x, k in ((0.03, -0.5), (0.055, 0.5)):
        seg("RopeEnd", (x, 0.605, 0.158), (x + 0.012 * k, 0.515, 0.172), 0.014, 0.014, m("rope"), r)


def spine(r):
    tube("Waist", [(0.80, 0.142, 0.112), (0.70, 0.118, 0.098), (0.60, 0.128, 0.104)], "coat", r, 10)
    for i, y in enumerate((0.665, 0.715, 0.765)):
        cyl("Button", 0.012, 0.012, (0.028, y, 0.103 + i * 0.005), m("bone"), r, 6, rot=FWD)
    box("Patch", (0.07, 0.06, 0.012), (-0.062, 0.70, 0.088), m("rag"), r, 0, rot=(4, -30, 8))


def chest(r):
    tube("Ribs", [(0.965, 0.120, 0.085), (0.935, 0.215, 0.118), (0.86, 0.212, 0.132), (0.775, 0.150, 0.118)], "coat", r, 10)
    cloth("Collar", [(1.0, 0.185, 0.168), (0.945, 0.196, 0.160), (0.89, 0.236, 0.158)], ("coat_l", "coat_d"), r, 34, 326, 12, tear=0.03, seed=9)
    for sx in (-1, 1):
        prism("Lapel", [(0.0, 0.0), (0.016, 0.0), (0.016, 0.13), (0.0, 0.13)], (0.012, 0.042, 0.0, 0.13), (sx * 0.068, 0.80, 0.122), m("coat_l"), r, rot=(2, 0, sx * -8))
    straw(r, [((0.16 * math.sin(a), 0.945, 0.14 * math.cos(a)), (0.235 * math.sin(a + 0.1), 0.985 + 0.02 * (i % 2), 0.215 * math.cos(a + 0.1)))
              for i, a in enumerate((-0.45, -0.1, 0.32, 2.5, 3.0, 3.6))])


def head(r):
    # nothing but dark under the hood
    tube("Void", [(1.235, 0.09, 0.09), (1.18, 0.145, 0.140), (1.07, 0.150, 0.146), (0.99, 0.095, 0.09)], "void", r, 10)
    hood = ("burlap", "burlap_d")
    cloth("Neck", [(1.005, 0.108, 0.104), (0.965, 0.098, 0.094), (0.915, 0.150, 0.136)], hood, r, n=10, tear=0.022, seed=5)
    ring("NeckRope", 0.107, 0.012, (0, 0.968, 0), m("rope"), r, 'y', 10, 4)
    cloth("Hood", [(1.205, 0.183, 0.192), (1.11, 0.190, 0.198), (1.03, 0.160, 0.162), (0.985, 0.116, 0.112)], hood, r, 44, 316, 11, thick=0.02)
    tube("Cap", [(1.338, 0.035, 0.05, -0.06), (1.30, 0.105, 0.120, -0.022), (1.245, 0.163, 0.176, -0.004), (1.190, 0.188, 0.200, 0.002)], "burlap", r, 11)
    # the edge of the opening, sewn
    for sx in (-1, 1):
        pipe("Hem", [(sx * 0.129, 1.195, 0.141), (sx * 0.134, 1.11, 0.146), (sx * 0.113, 1.03, 0.121), (sx * 0.083, 0.99, 0.085)], 0.013, m("burlap_d"), r, 4)
    for i in range(3):
        box("Stitch", (0.012, 0.034, 0.014), (-0.03 + i * 0.03, 1.222, 0.186), m("coat_d"), r, 0, rot=(-18, 0, 12 * (i - 1)))


def arm(r, s):
    x = s * 0.31
    cloth("Mantle", [(0.985, 0.022, 0.022), (0.962, 0.082, 0.086), (0.895, 0.112, 0.118), (0.825, 0.122, 0.128)], ("coat_l", "coat_d"), r, n=10, cx=x, tear=0.04, seed=12 + s)
    tube("Sleeve", [(0.93, 0.055, 0.058), (0.80, 0.056, 0.060), (0.685, 0.048, 0.052)], "coat", r, 7, x + s * 0.006)


def elbow(r, s):
    x = s * 0.329
    tube("Bones", [(0.705, 0.030, 0.030), (0.515, 0.026, 0.026)], "bone", r, 6, x)
    cloth("Cuff", [(0.725, 0.050, 0.054), (0.655, 0.060, 0.064), (0.585, 0.086, 0.090)], ("coat", "coat_d"), r, n=9, cx=x, tear=0.03, seed=21 + s)
    straw(r, [((x + 0.045 * math.sin(a), 0.605, 0.045 * math.cos(a)), (x + 0.082 * math.sin(a), 0.525 - 0.012 * (i % 2), 0.082 * math.cos(a)))
              for i, a in enumerate((0.4, 1.5, 2.7, 3.9, 5.2))], 0.007)


def hand(r, s):
    # the grip (HandHold) is a little in front of and below the wrist, the tool runs along y
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.545, 0.008), (x, 0.505, z - 0.012), 0.042, 0.034, m("bone"), r)
    box("Palm", (0.046, 0.086, 0.034), (x, 0.494, z - 0.036), m("bone"), r, 0.008)
    for i in range(4):
        cyl("Finger", 0.040 - 0.002 * abs(i - 1), 0.017, (x, 0.4615 + i * 0.0215, z), m("bone"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.030, 0.532, z - 0.03), (x - s * 0.036, 0.520, z + 0.034), 0.017, 0.017, m("bone"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.545, 0.052, 0.054), (0.40, 0.050, 0.052), (0.295, 0.040, 0.042)], "rag", r, 7, x)
    # each half of the coat goes with its leg, slit at the back
    cloth("Tail", [(0.565, 0.092, 0.126), (0.43, 0.126, 0.156), (0.275, 0.140, 0.172)], ("coat", "coat_d"), r, 38, 214, 8, cx=x, tear=0.02, seed=31 + s, flip=s < 0)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.325, 0.042, 0.044), (0.20, 0.036, 0.038), (0.10, 0.044, 0.046)], "bone", r, 7, x)
    for i, y in enumerate((0.265, 0.215)):
        cyl("Wrap", 0.049 - 0.002 * i, 0.03, (x, y, 0), m("rag"), r, 7, rot=(8 - 14 * i, 0, 6))
    cloth("Rags", [(0.345, 0.108, 0.138), (0.21, 0.134, 0.164), (0.085, 0.146, 0.176)], ("coat", "coat_d"), r, 62, 206, 9, cx=x, tear=0.05, seed=41 + s, flip=s < 0)


def Reaper_Body():
    root = lp.empty("Reaper_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


def pivots(root):
    """Joins every bone's parts and moves its empty to the head of the bone."""
    for g in list(root.children):
        gear.join(g)
        at = Vector(U(*HEADS[g.name[6:]]))
        g.children[0].data.transform(Matrix.Translation(-at))
        g.location = at


# ---------------------------------------------------------------- hat, scythe, sickle

def Acc_ReaperHat():
    """Built around the head in the rest pose, the front of the brim is torn out: the camera looks down on him and has to
    see the eyes."""
    r = lp.empty("Acc_ReaperHat")
    rnd = random.Random(4)
    n = 20
    bm = bmesh.new()
    rows = []
    for k in range(3):
        top, low = [], []
        for i in range(n):
            a = 2 * math.pi * i / n
            deg = min(math.degrees(a), 360 - math.degrees(a))
            far = 0.222 if deg < 30 else 0.285 if deg < 50 else 0.350 - 0.012 * math.cos(2 * a) + rnd.uniform(-0.018, 0.018)
            if i == 13:
                far = 0.272
            q = [0.168, 0.5 * (0.168 + far), far][k]
            y = 1.224 + [0.0, 0.010, -0.040 * (far / 0.35) ** 2][k] + (0.010 * math.sin(3 * a) if k == 2 else 0) + 0.10 * q * math.cos(a)
            top.append(bm.verts.new(U(math.sin(a) * q, y + 0.009, math.cos(a) * q * 1.03)))
            low.append(bm.verts.new(U(math.sin(a) * q, y - 0.009, math.cos(a) * q * 1.03)))
        rows.append((top, low))
    for k in range(2):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([rows[k][0][i], rows[k][0][j], rows[k + 1][0][j], rows[k + 1][0][i]]).material_index = (i % 2 if k else 0)
            bm.faces.new([rows[k][1][i], rows[k + 1][1][i], rows[k + 1][1][j], rows[k][1][j]]).material_index = 1
    for t, l in (rows[0], rows[2]):
        for i in range(n):
            bm.faces.new([t[i], t[(i + 1) % n], l[(i + 1) % n], l[i]]).material_index = 1
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bev._obj("Brim", bm, [m("straw"), m("straw_d")], (0, 0, 0), (0, 0, 0), r)
    tilt = lambda y, z: y + 0.10 * z
    cone = gear.shell("Crown", [(1.222, 0.205, 0.212, 0), (1.31, 0.172, 0.180, -0.006), (1.40, 0.122, 0.126, -0.026), (1.475, 0.062, 0.064, -0.066), (1.515, 0.02, 0.022, -0.106)],
                      m("straw"), r, 10, cap=True)
    for v in cone.data.vertices:
        v.co.z = tilt(v.co.z, -v.co.y)
    band = cloth("Band", [(1.292, 0.187, 0.195, -0.003), (1.252, 0.202, 0.209, -0.001)], ("paint", "paint"), r, n=10, thick=0.022)
    for v in band.data.vertices:
        v.co.z = tilt(v.co.z, -v.co.y)
    cloth_patch = box("Patch", (0.085, 0.07, 0.014), (-0.105, 1.365, 0.088), m("burlap_d"), r, 0, rot=(-30, -48, 10))
    cloth_patch.name = "Patch"
    # stalks that came loose
    pts = []
    for i, a in enumerate((1.25, 1.9, 2.5, 3.3, 3.9, 4.5, 5.1)):
        s, c = math.sin(a), math.cos(a)
        pts.append(((s * 0.29, 1.214 + 0.029 * c, c * 0.30), (s * (0.395 + 0.02 * (i % 2)), 1.172 + 0.039 * c - 0.014 * (i % 3), c * 0.405)))
    straw(r, pts, 0.009)
    return r


def strip(name, pairs, hw, key, parent):
    """Flat bar through the pairs ((z, y), (z, y)) of its two edges, one closed body."""
    bm = bmesh.new()
    rows = [[bm.verts.new(U(x, y, z)) for (z, y), x in ((a, hw), (b, hw), (b, -hw), (a, -hw))] for a, b in pairs]
    for p, q in zip(rows, rows[1:]):
        for k in range(4):
            j = (k + 1) % 4
            bm.faces.new([p[k], p[j], q[j], q[k]])
    bm.faces.new(rows[0])
    bm.faces.new(rows[-1])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, m(key), (0, 0, 0), (0, 0, 0), parent)


def _blade(r, length, back, arc, thick, z0, teeth, key):
    """The bar of a scythe from cutter bar pieces along +y, bowed towards -z (the user); teeth on the inner side."""
    n = teeth
    at = lambda t: (z0 - arc * t * t, length * t)
    width = lambda t: back * (1 - 0.45 * t)
    strip("Bar", [((z - width(t) / 2, y), (z + width(t) / 2, y)) for t in (i / n for i in range(n + 1)) for z, y in (at(t),)], thick / 2, key, r)
    for i in range(n):
        (za, ya), (zb, yb) = at(i / n), at((i + 1) / n)
        w0, w1 = width(i / n), width((i + 1) / n)
        # knife section: a triangle that sticks out
        zm, ym, w = (za + zb) / 2, (ya + yb) / 2, (w0 + w1) / 4
        prism("Tooth", [(za - w * 0.55, ya + 0.004), (zb - w * 0.55, yb - 0.004), (zm - w - back * 0.95 * (1 - 0.3 * i / n), ym + 0.012)], thick * 0.24, (0, 0, 0),
              m("steel_l"), r)
    (z, y), w = at(1.0), back * 0.55
    prism("Point", [(z - w * 0.45, y - 0.012), (z + w * 0.45, y - 0.012), (z - w * 0.9 - arc * 0.32, y + back * 1.9)], thick * 0.36, (0, 0, 0), m("steel_l"), r)
    return at


def Acc_ReaperScythe():
    r = lp.empty("Acc_ReaperScythe")
    pipe("Shaft", [(0, 0, -0.50), (0, 0, -0.18), (0, 0, 0.18), (0, 0.006, 0.52), (0, 0, 0.79)], 0.019, m("wood"), r, 6)
    cyl("Butt", 0.026, 0.05, (0, 0, -0.50), m("steel_d"), r, 6, 0.018, rot=FWD)
    for z in (0.0, 0.045, -0.30, -0.345):
        cyl("Wrap", 0.0245, 0.035, (0, 0, z), m("rag"), r, 6, rot=FWD)
    at = _blade(r, 0.62, 0.062, 0.20, 0.030, 0.76, 8, "paint")
    # the holder, bolted on, and a guard finger of the combine
    box("Holder", (0.052, 0.10, 0.12), (0, -0.005, 0.745), m("steel_d"), r, 0.010)
    seg("Brace", (0, 0.0, 0.60), (0, 0.20, 0.72), 0.018, 0.022, m("steel_d"), r)
    cyl("Clamp", 0.031, 0.045, (0, 0.0, 0.60), m("rust"), r, 6, rot=FWD)
    for y in (-0.03, 0.022):
        cyl("Bolt", 0.012, 0.066, (0, y, 0.765), m("steel_l"), r, 6, rot=SIDE)
    for i in (2, 5):
        z, y = at((i + 0.5) / 8)
        cyl("Rivet", 0.010, 0.040, (0, y, z + 0.004), m("steel_d"), r, 5, rot=SIDE)
    # a strip of sackcloth that flutters no more
    prism("Rag", [(0.52, -0.012), (0.56, -0.012), (0.565, -0.17), (0.545, -0.145), (0.525, -0.19)], 0.006, (0, 0, 0), m("burlap"), r)
    cyl("RagTie", 0.0265, 0.03, (0, 0.003, 0.54), m("burlap_d"), r, 6, rot=FWD)
    lp.empty("MuzzlePoint", U(0, 0.42, 0.62), r)
    return r


def _sickle(r, k=1.0, fancy=False):
    pipe("Handle", [(0, 0, -0.085 * k), (0, 0, 0.055 * k)], 0.017 * k, m("wood"), r, 6)
    cyl("Pommel", 0.022 * k, 0.024 * k, (0, 0, -0.084 * k), m("steel_d"), r, 6, rot=FWD)
    cyl("Collar", 0.0215 * k, 0.026 * k, (0, 0, 0.052 * k), m("rust"), r, 6, rot=FWD)
    # crescent: from the handle out and round
    c, rad = (0.150 * k, 0.095 * k), 0.118 * k
    n = 9
    pts = []
    for i in range(n + 1):
        a = math.radians(228 - 236 * i / n)
        w = (0.020 + 0.034 * math.sin(math.pi * min(1.0, (i + 0.6) / n)) ** 0.8 * (1 - 0.35 * i / n)) * k * (0.12 if i == n else 1.0)
        o = (c[0] + rad * math.cos(a), c[1] + rad * math.sin(a))
        q = (c[0] + (rad - w) * math.cos(a), c[1] + (rad - w) * math.sin(a))
        e, f = [(c[0] + (rad - w * u) * math.cos(a), c[1] + (rad - w * u) * math.sin(a)) for u in (0.45, 0.30)]
        pts.append((o, e, f, q))
    strip("Blade", [(p[0], p[1]) for p in pts], 0.0075 * k, "steel_d", r)
    strip("Edge", [(p[2], p[3]) for p in pts[1:-1]], 0.0035 * k, "steel_l", r)
    if fancy:
        for z in (-0.045, -0.02, 0.005):
            cyl("Wrap", 0.0205 * k, 0.018 * k, (0, 0, z * k), m("paint"), r, 6, rot=FWD)
        # a twist of sackcloth and one last ear of wheat
        prism("Rag", [(-0.075 * k, -0.012 * k), (-0.052 * k, -0.012 * k), (-0.050 * k, -0.105 * k), (-0.063 * k, -0.088 * k), (-0.080 * k, -0.115 * k)], 0.004 * k, (0, 0, 0), m("burlap"), r)
        stem = [(0.017 * k, -0.02 * k, -0.03 * k), (0.026 * k, 0.05 * k, 0.03 * k), (0.030 * k, 0.12 * k, 0.075 * k), (0.030 * k, 0.21 * k, 0.126 * k)]
        pipe("Stem", stem, 0.0035 * k, m("straw_d"), r, 4)
        for i in range(5):
            y, z = (0.110 + 0.021 * i) * k, (0.069 + 0.0118 * i) * k
            for s in (-1, 1):
                box("Grain", (0.012 * k, 0.026 * k, 0.012 * k), ((0.030 + 0.007 * s) * k, y + 0.007 * s * k, z), m("straw"), r, 0, rot=(29 + 6 * s + 4 * i, 11 * s, -26 * s - 3 * i))
        box("GrainTip", (0.012 * k, 0.030 * k, 0.012 * k), (0.030 * k, 0.212 * k, 0.127 * k), m("straw"), r, 0, rot=(30, 45, 0))


def Acc_ReaperSickle():
    r = lp.empty("Acc_ReaperSickle")
    _sickle(r)
    return r


def reaper_sickle():
    r = lp.empty("reaper_sickle")
    p = lp.empty("Pad", (0, 0, 0), r, (0, 0, 0))
    _sickle(p, 1.5, True)
    p.rotation_euler = bev.conv((-52, 74, 0))
    return r


MODELS = [Reaper_Body, Acc_ReaperHat, Acc_ReaperScythe, Acc_ReaperSickle, reaper_sickle]
BUDGET = dict(Reaper_Body=3200, Acc_ReaperHat=500, Acc_ReaperScythe=700, Acc_ReaperSickle=350, reaper_sickle=700)
HAT_AT = (0, 1.15, 0)
GEAR_BUILD = gear.build


def build(fn):
    if fn is reaper_sickle:
        gear.OTHER.append(fn)
        return GEAR_BUILD(fn)
    root = fn()
    if fn is Reaper_Body:
        pivots(root)
        return root
    gear.join(root)
    if fn is Acc_ReaperHat:
        mesh = next(o for o in root.children if o.type == 'MESH')
        low = min(v.co.z for v in mesh.data.vertices)
        mesh.data.transform(Matrix.Translation((0, 0, -low)))
        lp.empty("Attach", U(0, HEADS["Head"][1] - low, 0), root)
    return root


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    bad = 0
    if "check" in argv:
        for fn in MODELS:
            lp.reset()
            root = fn()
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
            lp.export_fbx(os.path.join(gear.ITEMS if fn is reaper_sickle else ENEMIES, fn.__name__ + ".fbx"), [root])
    if "icon" in argv:
        gear.build = build
        gear.icon(reaper_sickle)
    print("reaper done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
