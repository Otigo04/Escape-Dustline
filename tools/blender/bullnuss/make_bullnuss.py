"""The Bullnuss of Old Tungelheim (Bruno Nussbaum): body, bull helmet, the two iron walnut shells, the nut on its chain,
a splinter of a shell, a stone of the clock tower and his trophy. Headless:

    blender -b --factory-startup --python tools/blender/bullnuss/make_bullnuss.py -- [export] [check] [icon] [sheet]

Same style, helpers and export as the Powderman (../powderman/make_powderman.py). Unity axes (x right, y up, z front).
Bullnuss_Body         his own body in the rest pose of Character.fbx, one empty per bone ("Pivot_LegL"), put on by
                      Scripts/Enemies/OldTown/BullnussOutfit.cs
Acc_BullnussHelmet    bronze bull helmet with a broken horn, origin = head bone; there is a face under it
Acc_BullnussShellR/L  half of a walnut shell of iron. As it lies in the file it is one half of the door he closes in front of
                      him: seam at x = 0, long axis upright, origin = middle of the closed nut (SHELL_SHUT), arch to the front
Acc_BullnussNut       the nut: grip in the origin, two links, then the nut along +z, "MuzzlePoint". Its middle is NUT_AT from
                      the grip, the ring NUT_EYE from the middle (BullnussNut.cs)
Acc_BullnussSplinter  a piece of a shell, point along +z
Acc_BullnussStone     a piece of the tower, origin = its middle
bullnuss_helmet       the trophy, with its icon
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
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "reaper"))
import make_industrial_gear as gear  # noqa: E402
import make_reaper as rp  # noqa: E402
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import cloth, tube  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "OldTown", "Enemies")
# bronze and faded red against the soot of the hall, blue iron, and the one clean thing on him: the sash of the festival
gear.PAL.update(bn_vest="#A8483C", bn_vest_d="#7A302A", bn_vest_l="#C46A58", bn_cream="#E6D7B4", bn_skin="#C48D68", bn_skin_d="#A06D4E", bn_skin_l="#D6A581",
                bn_nose="#BE7458", bn_hair="#2B221E", bn_hair_l="#473931", bn_bronze="#A9753A", bn_bronze_d="#72491F", bn_bronze_l="#D3A257", bn_patina="#5F8A78",
                bn_horn="#E2D3AF", bn_horn_d="#A8926A", bn_horn_t="#5A4A36", bn_iron="#4A4F57", bn_iron_d="#30343A", bn_iron_l="#7B848E", bn_rust="#8A5136", bn_nut="#4E4B4A", bn_nut_d="#383636", bn_nut_l="#666260",
                bn_leather="#5A3825", bn_leather_d="#3B2418", bn_brass="#C9973F", bn_brass_l="#ECC66C", bn_tights="#3B2E38", bn_tights_d="#292027",
                bn_gold="#DFA93B", bn_gold_d="#AF7C24", bn_teal="#2E6E74", bn_teal_d="#1F4D52", bn_dark="#171412", bn_tape="#CFC4AA",
                bn_stone="#B9A78A", bn_stone_d="#8F7F68", bn_stone_l="#D8C9AC")
NUT_AT, NUT_EYE = 0.58, 0.43
SHELL_SHUT = (0.006, 0.66, 0.20)


# ---------------------------------------------------------------- walnut and horn

def walnut(name, radii, parent, center=(0, 0, 0), a0=0.0, a1=360.0, nu=18, nv=9, thick=0.0, deep=0.055, seed=1, end=1.0, mats=("bn_nut_d", "bn_nut", "bn_nut_l")):
    """The skin of a walnut: long axis y, furrows that wander from pole to pole. radii = (x, y, z), angle 0 = front (+z),
    90 = +x (whole: a1 - a0 = 360). thick > 0: a shell with an inside. end: how far down the poles go (1 = to a point)."""
    rnd = random.Random(seed)
    full = a1 - a0 >= 360
    cols = nu if full else nu + 1
    wander = [rnd.uniform(0, 6.28) for _ in range(3)]
    bump = [[rnd.uniform(0.55, 1.0) for _ in range(nv + 1)] for _ in range(cols)]
    bm = bmesh.new()

    def grid(inset):
        out = []
        for j in range(nv + 1):
            v = math.pi * (0.5 - j / nv) * end
            y, r = math.sin(v), math.cos(v)
            line = []
            for i in range(cols):
                edge = not full and i in (0, cols - 1)
                sway = 0.0 if edge else 0.36 * (a1 - a0) / nu * math.sin(j * 1.35 + wander[0] + 0.9 * math.sin(i + wander[1]))
                a = math.radians(a0 + (a1 - a0) * i / nu + sway)
                d = 0.0 if inset or edge else deep * (-1.3 if (i + j // 3) % 3 == 0 else 1.0) * bump[i][j] * min(1.0, r * 1.6)
                k = 1.0 + d
                line.append(bm.verts.new(U(math.sin(a) * r * k * (radii[0] - inset), y * (radii[1] - inset) * (1 + 0.4 * d), math.cos(a) * r * k * (radii[2] - inset))))
            out.append(line)
        return out

    outer = grid(0.0)
    layers = [(outer, 0)]
    if thick:
        inner = grid(thick)
        layers.append((inner, 3))
    for g, slot in layers:
        for j in range(nv):
            for i in range(nu):
                n = (i + 1) % cols
                vs = [g[j][i], g[j][n], g[j + 1][n], g[j + 1][i]]
                f = bm.faces.new(vs)
                # the furrows are dark, the backs of the folds bright where the light comes from
                top = (i + j // 3) % 3 == 1
                f.material_index = slot if slot else (0 if not top and rnd.random() < 0.8 else 2 if top and rnd.random() < 0.4 else 1)
    if thick:
        for line in (0, nv):
            for i in range(nu):
                bm.faces.new([outer[line][i], outer[line][i + 1], inner[line][i + 1], inner[line][i]])
        for i in (0, nu):
            for j in range(nv):
                bm.faces.new([outer[j][i], outer[j + 1][i], inner[j + 1][i], inner[j][i]])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0008)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in mats] + ([m("bn_dark")] if thick else []), center, (0, 0, 0), parent)


def horn(name, pts, radii, keys, parent, sides=7, jag=0.0, seed=1):
    """A tapering horn through pts; keys: one color per section. jag: the end is broken off."""
    rnd = random.Random(seed)
    ps = [Vector(p) for p in pts]
    bm = bmesh.new()
    rings, side = [], None
    for i, p in enumerate(ps):
        d = (ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]).normalized()
        side = d.orthogonal().normalized() if side is None else (side - d * side.dot(d)).normalized()
        up = d.cross(side)
        last = i == len(ps) - 1
        rings.append([bm.verts.new(U(*(p + (side * math.cos(a) + up * math.sin(a)) * radii[i] + (d * rnd.uniform(-jag, jag) if last else Vector()))))
                      for a in (2 * math.pi * k / sides for k in range(sides))])
    for i in range(len(ps) - 1):
        for k in range(sides):
            f = bm.faces.new([rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]])
            f.material_index = i
    end = bm.verts.new(U(*(ps[-1] - (ps[-1] - ps[-2]).normalized() * jag * 0.8)))
    for k in range(sides):
        bm.faces.new([rings[-1][k], rings[-1][(k + 1) % sides], end]).material_index = len(ps) - 2
    bm.faces.new(rings[0])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), parent)


def link(parent, z, along, flat, R=0.036, r=0.0125, key="bn_iron_l"):
    """One link of the anchor chain, long along z; flat: it lies in x-z, otherwise in y-z."""
    half = along / 2
    pts = []
    for a in (90, 45, 0, -45, -90, -135, 180, 135):
        x, y = R * math.cos(math.radians(a)), math.sin(math.radians(a))
        q = z + (half - R) * (1 if y > 0.01 else -1 if y < -0.01 else 0) + R * y
        pts.append((x, 0, q) if flat else (0, x, q))
    return pipe("Link", pts, r, m(key), parent, 4, closed=True)


# ---------------------------------------------------------------- the body

def pelvis(r):
    tube("Hips", [(0.66, 0.204, 0.158, 0.004), (0.57, 0.192, 0.158), (0.49, 0.126, 0.104)], "bn_tights", r, 10)
    # the belt of the champion of the fair
    cloth("Belt", [(0.700, 0.222, 0.190, 0.010), (0.655, 0.232, 0.200, 0.010), (0.612, 0.226, 0.194, 0.010)], ("bn_leather", "bn_leather_d"), r, n=14, thick=0.026)
    for y in (0.698, 0.614):
        o = ring("BeltEdge", 0.226, 0.0075, (0, y, 0.010), m("bn_brass"), r, 'y', 14, 4)
        o.scale = (1, 0.87, 1)
    cyl("Plate", 0.080, 0.026, (0, 0.652, 0.214), m("bn_brass"), r, 10, bevel=0.005, rot=FWD)
    cyl("PlateFace", 0.060, 0.012, (0, 0.652, 0.230), m("bn_bronze_d"), r, 10, rot=FWD)
    # a nut on it
    bev.blob("PlateNut", (0.033, 0.040, 0.018), (0, 0.652, 0.236), [m("bn_brass_l")], r, seed=5, jit=0.08, subdiv=1)
    for sx in (-1, 1):
        box("SidePlate", (0.066, 0.064, 0.022), (sx * 0.160, 0.655, 0.158), m("bn_brass"), r, 0.006, rot=(0, sx * 44, 0))
        box("SideGem", (0.030, 0.030, 0.012), (sx * 0.168, 0.655, 0.1665), m("bn_teal"), r, 0.003, rot=(0, sx * 44, 0))
    # the ring of keys: he still has them all
    ring("KeyRing", 0.040, 0.006, (-0.231, 0.590, 0.050), m("bn_iron_l"), r, 'x', 10, 4)
    for i, (dz, ln) in enumerate(((-0.026, 0.080), (0.000, 0.098), (0.026, 0.072))):
        box("Key", (0.008, ln, 0.016), (-0.231 - 0.008 * (i % 2), 0.562 - ln / 2, 0.050 + dz), m("bn_brass_l" if i != 1 else "bn_iron_l"), r, 0.002, rot=(dz * 500, 0, 0))
        box("KeyBit", (0.0145, 0.018, 0.034), (-0.231 - 0.008 * (i % 2), 0.565 - ln, 0.056 + dz * 1.4), m("bn_brass_l" if i != 1 else "bn_iron_l"), r, 0.002)
    # tails of the sash at the right hip
    for i, (x, turn, ln) in enumerate(((0.196, 10, 0.180), (0.232, 22, 0.140))):
        box("Tail", (0.056, ln, 0.012), (x + 0.006, 0.630 - ln / 2, 0.126 - 0.046 * i), m("bn_gold" if i == 0 else "bn_teal"), r, 0.002, rot=(-6, 48 + 14 * i, turn * 0.5))


def spine(r):
    tube("Waist", [(0.835, 0.214, 0.160, 0.000), (0.765, 0.216, 0.170, 0.006), (0.690, 0.206, 0.164, 0.008), (0.61, 0.184, 0.150, 0.004)], "bn_vest", r, 12)
    # darker sides, as the tailor of the fair made them
    for sx in (-1, 1):
        cloth("Side", [(0.830, 0.222, 0.168, 0.000), (0.765, 0.224, 0.178, 0.006), (0.690, 0.216, 0.174, 0.008)], ("bn_vest_d", "bn_vest_d"), r, 62, 118, 4, thick=0.016, flip=sx < 0)
    # sewn up many times
    for y, x in ((0.780, -0.086), (0.752, -0.080), (0.724, -0.086)):
        box("Stitch", (0.044, 0.008, 0.016), (x, y, 0.1610), m("bn_cream"), r, 0, rot=(0, -26, 16))


def chest(r):
    # a barrel: wide shoulders, and the back of somebody who lifts wagons
    tube("Ribs", [(1.000, 0.130, 0.100, -0.008), (0.966, 0.246, 0.146, -0.006), (0.890, 0.276, 0.186, 0.002), (0.800, 0.232, 0.176, 0.004)], "bn_skin", r, 12)
    for sx in (-1, 1):
        seg("Trapezius", (sx * 0.060, 1.022, -0.030), (sx * 0.240, 0.958, -0.022), 0.100, 0.120, m("bn_skin"), r, 0.030)
        seg("Shoulder", (sx * 0.180, 0.918, 0), (sx * 0.338, 0.902, 0), 0.150, 0.160, m("bn_skin"), r, 0.040)
        box("Pec", (0.176, 0.118, 0.052), (sx * 0.094, 0.905, 0.158), m("bn_vest"), r, 0.026, rot=(-8, sx * 15, sx * -5))
    # the vest: a deep neck, narrow straps, cream piping
    cloth("Vest", [(0.904, 0.286, 0.202, 0.002), (0.850, 0.272, 0.202, 0.003), (0.790, 0.238, 0.186, 0.004)], ("bn_vest", "bn_vest_d"), r, n=16, thick=0.018)
    for sx in (-1, 1):
        pipe("Strap", [(sx * 0.118, 0.900, 0.196), (sx * 0.138, 0.960, 0.156), (sx * 0.146, 1.022, 0.030), (sx * 0.142, 1.006, -0.084), (sx * 0.112, 0.900, -0.192)], 0.030, m("bn_vest"), r, 4)
        pipe("Piping", [(sx * 0.088, 0.904, 0.212), (sx * 0.110, 0.962, 0.186), (sx * 0.116, 1.036, 0.048)], 0.0085, m("bn_cream"), r, 4)
    pipe("PipingFront", [(-0.088, 0.904, 0.212), (-0.044, 0.880, 0.222), (0.044, 0.880, 0.222), (0.088, 0.904, 0.212)], 0.0085, m("bn_cream"), r, 4)
    # a bull's head, washed out, on the back
    box("BackBull", (0.090, 0.082, 0.012), (0, 0.852, -0.199), m("bn_cream"), r, 0.004, rot=(4, 0, 0), taper=0.7)
    for sx in (-1, 1):
        seg("BackHorn", (sx * 0.044, 0.880, -0.2015), (sx * 0.104, 0.906, -0.196), 0.022, 0.012, m("bn_cream"), r)
    # the sash of the festival from his left shoulder to the right hip, all the way round; stripes gold, teal, gold
    for key, d, k in (("bn_gold", 0.0, 0.030), ("bn_teal", 0.034, 0.013), ("bn_gold_d", -0.034, 0.010)):
        q, o = d * 0.75, 0.010 if d > 0 else 0.019 if d < 0 else 0.0
        pipe("Sash", [(-0.214 + q, 1.004 + q * 0.5, -0.010), (-0.170 + q, 0.962 + q, 0.150 + o), (-0.080 + q, 0.890 + q, 0.218 + o), (0.040 + q, 0.812 + q, 0.216 + o), (0.150 + q, 0.752 + q, 0.176 + o), (0.226 + q * 0.4 + o, 0.726 + q, 0.070)], k, m(key), r, 4)
        pipe("SashBack", [(-0.214 + q, 1.004 + q * 0.5, -0.012), (-0.150 + q, 0.950 + q, -0.160 - o), (0.000 + q, 0.840 + q, -0.208 - o), (0.150 + q, 0.752 + q, -0.150 - o), (0.228 + q * 0.4 + o, 0.726 + q, 0.040)], k, m(key), r, 4)
    # rosette of the first prize
    at = (-0.150, 0.952, 0.196)
    for i in range(8):
        a = math.radians(45 * i)
        box("Petal", (0.032, 0.032, 0.016), (at[0] + 0.036 * math.cos(a), at[1] + 0.036 * math.sin(a), at[2] - 0.008 * (i % 2)), m("bn_cream" if i % 2 else "bn_teal"), r, 0.004, rot=(-22 + 3 * (i % 3), -20 + 2 * (i % 5), 45 * i))
    cyl("Prize", 0.027, 0.026, (at[0] - 0.004, at[1] + 0.002, at[2] + 0.013), m("bn_gold"), r, 8, rot=(74, -24, 0))
    for sx, ln in ((-1, 0.074), (1, 0.060)):
        box("Ribbon", (0.020, ln, 0.008), (at[0] + sx * 0.015, at[1] - 0.034 - ln / 2, at[2] + 0.010), m("bn_teal"), r, 0, rot=(-14, -16, sx * 10))
    # what the shells hang on
    for sx in (-1, 1):
        box("Pad", (0.130, 0.030, 0.150), (sx * 0.262, 0.996, -0.010), m("bn_leather"), r, 0.010, rot=(0, 0, sx * -16))
        cyl("Hook", 0.020, 0.040, (sx * 0.262, 1.018, -0.010), m("bn_brass"), r, 7, rot=(0, 0, sx * -16))


def head(r):
    tube("Skull", [(1.262, 0.060, 0.064, -0.010), (1.238, 0.112, 0.120, -0.006), (1.17, 0.138, 0.146, -0.002), (1.095, 0.140, 0.146, 0.004), (1.03, 0.136, 0.138, 0.010), (0.990, 0.104, 0.108, 0.014)], "bn_skin", r, 12)
    tube("Neck", [(1.05, 0.118, 0.112, -0.006), (0.950, 0.142, 0.128, -0.008)], "bn_skin_d", r, 10)
    # stubble as dark as tar, a broken nose, small tired eyes, and the moustache of a strong man
    cloth("Stubble", [(1.082, 0.147, 0.153, 0.004), (1.030, 0.143, 0.148, 0.010), (0.984, 0.110, 0.118, 0.016)], ("bn_hair_l", "bn_hair_l"), r, -100, 100, 9, thick=0.020)
    cloth("Hair", [(1.180, 0.142, 0.150, -0.002), (1.110, 0.150, 0.158, 0.002), (1.050, 0.142, 0.148, 0.004)], ("bn_hair", "bn_hair"), r, 100, 260, 9, tear=0.008, thick=0.020, seed=4)
    box("Chin", (0.106, 0.056, 0.056), (0, 0.996, 0.128), m("bn_hair_l"), r, 0.018)
    for sx in (-1, 1):
        box("Socket", (0.064, 0.032, 0.028), (sx * 0.055, 1.122, 0.133), m("bn_skin_d"), r, 0.010, rot=(0, sx * 18, 0))
        box("Eye", (0.026, 0.018, 0.016), (sx * 0.054, 1.118, 0.146), m("bn_dark"), r, 0.003, rot=(0, sx * 18, 0))
        seg("Brow", (sx * 0.016, 1.142, 0.156), (sx * 0.096, 1.156, 0.126), 0.024, 0.030, m("bn_hair"), r, 0.007)
        box("Cheek", (0.060, 0.044, 0.036), (sx * 0.082, 1.082, 0.126), m("bn_skin_l"), r, 0.014, rot=(10, sx * 30, 0))
        seg("Moustache", (sx * 0.002, 1.058, 0.168), (sx * 0.070, 1.036, 0.162), 0.044, 0.040, m("bn_hair"), r, 0.012)
        seg("MoustacheEnd", (sx * 0.062, 1.036, 0.163), (sx * 0.118, 1.066, 0.138), 0.024, 0.026, m("bn_hair"), r, 0.007)
        box("Ear", (0.024, 0.056, 0.036), (sx * 0.146, 1.108, 0.000), m("bn_skin_d"), r, 0.008, rot=(0, sx * -14, 0))
    box("Nose", (0.044, 0.056, 0.044), (0.004, 1.092, 0.162), m("bn_nose"), r, 0.012, rot=(-10, 0, 9))
    box("Plaster", (0.062, 0.018, 0.016), (0.004, 1.106, 0.178), m("bn_tape"), r, 0.002, rot=(-10, 0, 12))
    box("Lip", (0.050, 0.012, 0.018), (0, 1.024, 0.160), m("bn_nose"), r, 0.003)


def arm(r, s):
    x = s * 0.318
    tube("Upper", [(0.965, 0.058, 0.064), (0.925, 0.106, 0.112), (0.840, 0.108, 0.112), (0.760, 0.088, 0.092), (0.690, 0.070, 0.074)], "bn_skin", r, 10, x + s * 0.010)
    # the biceps, and the old anchor nobody asks about
    bev.blob("Biceps", (0.070, 0.082, 0.056), (x + s * 0.004, 0.836, 0.066), [m("bn_skin")], r, seed=3, jit=0.03, subdiv=2)
    if s < 0:
        box("Tattoo", (0.010, 0.056, 0.012), (x - 0.112, 0.850, 0.010), m("bn_teal_d"), r, 0)
        box("TattooArm", (0.010, 0.012, 0.050), (x - 0.1135, 0.838, 0.010), m("bn_teal_d"), r, 0)
    else:
        cloth("Tape", [(0.792, 0.100, 0.104), (0.748, 0.094, 0.098)], ("bn_tape", "bn_tape"), r, n=9, cx=x + 0.010, thick=0.014)


def elbow(r, s):
    x = s * 0.329
    tube("Forearm", [(0.725, 0.070, 0.074), (0.665, 0.088, 0.092), (0.600, 0.074, 0.078), (0.535, 0.054, 0.056)], "bn_skin", r, 9, x)
    cloth("Bracer", [(0.662, 0.098, 0.102), (0.610, 0.088, 0.092), (0.548, 0.070, 0.073)], ("bn_leather", "bn_leather_d"), r, n=10, cx=x, thick=0.018)
    for y, k in ((0.654, 0.0995), (0.560, 0.0755)):
        ring("BracerEdge", k, 0.007, (x, y, 0), m("bn_brass"), r, 'y', 10, 4)
    for i in range(5):
        a = math.radians(-70 + 35 * i) if s > 0 else math.radians(180 + 70 - 35 * i)
        cyl("Stud", 0.013, 0.020, (x + 0.0915 * math.cos(a), 0.608, 0.0945 * math.sin(a)), m("bn_brass_l"), r, 5, 0.005, rot=(90, 0, 0) if abs(math.sin(a)) > 0.9 else (0, 0, -90 if math.cos(a) > 0 else 90))


def hand(r, s):
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.562, 0.006), (x, 0.505, z - 0.012), 0.074, 0.062, m("bn_tape"), r)
    box("Palm", (0.074, 0.104, 0.050), (x, 0.494, z - 0.038), m("bn_tape"), r, 0.012)
    for i in range(4):
        cyl("Finger", 0.051 - 0.002 * abs(i - 1), 0.0225, (x, 0.4570 + i * 0.0250, z), m("bn_skin" if i % 2 else "bn_skin_d"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.034, 0.536, z - 0.03), (x - s * 0.042, 0.522, z + 0.038), 0.028, 0.028, m("bn_skin"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.560, 0.098, 0.106), (0.44, 0.100, 0.106), (0.295, 0.072, 0.076)], "bn_tights", r, 9, x)
    cloth("Stripe", [(0.545, 0.104, 0.111), (0.440, 0.107, 0.113), (0.310, 0.081, 0.085)], ("bn_gold_d", "bn_tights_d"), r, 74, 106, 2, cx=x, thick=0.014, flip=s < 0)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.335, 0.072, 0.076), (0.235, 0.078, 0.086, -0.006), (0.105, 0.070, 0.074)], "bn_tights", r, 9, x)
    # laced up to the knee, like in the ring
    cloth("Boot", [(0.250, 0.088, 0.095, -0.004), (0.170, 0.088, 0.094), (0.098, 0.092, 0.102)], ("bn_vest_d", "bn_dark"), r, n=10, cx=x, thick=0.016)
    ring("BootEdge", 0.0895, 0.009, (x, 0.248, -0.004), m("bn_cream"), r, 'y', 10, 4)
    for i in range(3):
        box("Lace", (0.052, 0.009, 0.010), (x, 0.128 + i * 0.036, 0.0985 - 0.0025 * i), m("bn_cream"), r, 0, rot=(0, 0, 12 if i % 2 else -12))
    box("KneePad", (0.118, 0.106, 0.044), (x, 0.312, 0.066), m("bn_leather"), r, 0.018)
    cyl("KneeBoss", 0.026, 0.016, (x, 0.312, 0.092), m("bn_brass"), r, 8, rot=FWD)


def Bullnuss_Body():
    root = lp.empty("Bullnuss_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


# ---------------------------------------------------------------- the helmet

def bull(r, H):
    """The bull of the town, cast in bronze. H: height of the head bone."""
    Y = lambda y: y - H
    cloth("Dome", [(Y(1.318), 0.040, 0.044, -0.012), (Y(1.296), 0.108, 0.116, -0.010), (Y(1.236), 0.162, 0.172, -0.004), (Y(1.150), 0.178, 0.188, 0.000)], ("bn_bronze", "bn_bronze_d"), r, n=12, thick=0.018)
    cyl("Crown", 0.044, 0.018, (0, Y(1.318), -0.012), m("bn_bronze"), r, 8)
    # the neck: down behind the ears, open in front
    cloth("Nape", [(Y(1.156), 0.176, 0.186, 0.000), (Y(1.085), 0.184, 0.196, -0.004), (Y(1.026), 0.200, 0.216, -0.014)], ("bn_bronze", "bn_bronze_d"), r, 66, 294, 10, thick=0.018)
    for sx in (-1, 1):
        # cheeks, eyebrows like a bull before it runs, dark slits
        prism("Cheek", [(0.030, Y(1.170)), (0.158, Y(1.160)), (0.176, Y(1.060)), (0.120, Y(1.020)), (0.070, Y(1.070))], 0.012, (sx * 0.158, 0, 0), m("bn_bronze_d"), r, 0.004, rot=(0, sx * -10, 0))
        seg("Brow", (sx * 0.022, Y(1.182), 0.212), (sx * 0.142, Y(1.222), 0.136), 0.040, 0.050, m("bn_bronze_l"), r, 0.010)
        box("Slit", (0.074, 0.026, 0.024), (sx * 0.084, Y(1.158), 0.162), m("bn_dark"), r, 0, rot=(0, sx * 32, sx * 8))
        # ears
        prism("Ear", [(0, 0), (0.044, 0.030), (0.110, 0.018), (0.052, -0.026)], 0.010, (0, 0, 0), m("bn_bronze_d"), r, 0.003).matrix_basis = (
            Matrix.Translation(U(sx * 0.176, Y(1.196), -0.030)) @ Matrix.Rotation(math.radians(90 if sx > 0 else -90), 4, 'Z') @ Matrix.Rotation(math.radians(14), 4, 'X'))
        cyl("Boss", 0.060, 0.044, (sx * 0.168, Y(1.246), 0.006), m("bn_brass"), r, 9, 0.050, rot=(0, 0, sx * -78))
    # the snout over his nose
    prism("Snout", [(0.120, Y(1.232)), (0.212, Y(1.196)), (0.292, Y(1.128)), (0.300, Y(1.084)), (0.262, Y(1.066)), (0.176, Y(1.104)), (0.130, Y(1.150))], 0.058, (0, 0, 0), m("bn_bronze"), r, 0.014)
    prism("Bridge", [(0.110, Y(1.262)), (0.214, Y(1.206)), (0.290, Y(1.142)), (0.276, Y(1.124)), (0.200, Y(1.180)), (0.110, Y(1.240))], 0.020, (0, 0, 0), m("bn_bronze_l"), r, 0.005)
    for sx in (-1, 1):
        cyl("Nostril", 0.017, 0.020, (sx * 0.032, Y(1.104), 0.296), m("bn_dark"), r, 7, rot=(82, sx * 16, 0))
    ring("NoseRing", 0.036, 0.0075, (0, Y(1.056), 0.290), m("bn_brass_l"), r, 'z', 10, 4)
    # crest with rivets, and green where the rain sat for years
    pts = [(0, Y(1.254), 0.140), (0, Y(1.312), 0.074), (0, Y(1.334), -0.012), (0, Y(1.300), -0.104), (0, Y(1.226), -0.170), (0, Y(1.120), -0.194)]
    pipe("Crest", pts, 0.017, m("bn_bronze_l"), r, 4)
    for a in (60, 95, 130, 180, 230, 265, 300):
        q = math.radians(a)
        cyl("Rivet", 0.0115, 0.014, (0.187 * math.sin(q), Y(1.150), 0.197 * math.cos(q)), m("bn_brass_l"), r, 5, rot=(90, a, 0))
    ring_ = cloth("Rim", [(Y(1.166), 0.184, 0.194, 0.000), (Y(1.134), 0.187, 0.197, 0.000)], ("bn_patina", "bn_bronze_d"), r, 40, 320, 11, thick=0.012)
    ring_.name = "Rim"
    # his left horn stands, the right one is somewhere in the hall
    horn("HornL", [(-0.170, Y(1.248), 0.006), (-0.250, Y(1.262), 0.008), (-0.326, Y(1.300), 0.030), (-0.372, Y(1.372), 0.064), (-0.374, Y(1.452), 0.100), (-0.340, Y(1.520), 0.130)],
         [0.049, 0.046, 0.040, 0.031, 0.020, 0.003], ["bn_horn_d", "bn_horn", "bn_horn", "bn_horn_d", "bn_horn_t"], r)
    horn("HornR", [(0.170, Y(1.248), 0.006), (0.230, Y(1.258), 0.008), (0.276, Y(1.280), 0.018)], [0.049, 0.046, 0.041], ["bn_horn_d", "bn_horn"], r, jag=0.024, seed=5)
    for x in (-0.206, 0.206):
        cyl("HornBand", 0.0515, 0.018, (x, Y(1.254), 0.007), m("bn_brass"), r, 8, rot=(0, 0, 82 if x < 0 else -82))


def Acc_BullnussHelmet():
    r = lp.empty("Acc_BullnussHelmet")
    bull(r, 0.995)
    return r


# ---------------------------------------------------------------- iron

def shell_half(r, s, seed):
    R = (0.420, 0.500, 0.360)
    o = walnut("Shell", R, r, a0=4, a1=102, nu=12, nv=9, thick=0.030, deep=0.060, seed=seed, end=0.93)
    # the seam: a heavy lip where the halves meet, with bolts
    pts = [(0.017, 0.93 * R[1] * math.sin(v), 0.004 + (R[2] + 0.004) * math.cos(v)) for v in (math.radians(a) for a in range(-80, 81, 20))]
    pipe("Lip", pts, 0.022, m("bn_iron_l"), r, 4)
    for i in range(1, len(pts) - 1):
        x, y, z = pts[i]
        n = Vector((0, y / R[1] ** 2, z / R[2] ** 2)).normalized()
        cyl("Bolt", 0.013, 0.020, (0.0195, y + n.y * 0.018, z + n.z * 0.018), m("bn_rust" if i % 3 == 0 else "bn_brass"), r, 6, rot=(math.degrees(math.atan2(n.z, n.y)), 0, 0))
    if s < 0:
        # mirrored by hand: a negative scale would turn the faces inside out in the game
        for q in list(r.children):
            bpy.context.view_layer.update()
            q.data.transform(q.matrix_basis)
            q.matrix_basis = Matrix()
            q.data.transform(Matrix.Diagonal((-1, 1, 1, 1)))
            q.data.flip_normals()
    return r


def Acc_BullnussShellR():
    return shell_half(lp.empty("Acc_BullnussShellR"), 1, 3)


def Acc_BullnussShellL():
    return shell_half(lp.empty("Acc_BullnussShellL"), -1, 8)


def Acc_BullnussNut():
    r = lp.empty("Acc_BullnussNut")
    o = walnut("Nut", (0.268, 0.360, 0.280), r, nu=24, nv=10, deep=0.060, seed=6)
    o.rotation_euler = bev.conv((90, 0, 0))
    o.location = U(0, 0, NUT_AT)
    # the seam all the way round, bolted
    pts = [((0.282) * math.cos(a), 0, NUT_AT + 0.372 * math.sin(a)) for a in (math.radians(20 * i) for i in range(18))]
    pipe("Seam", pts, 0.026, m("bn_iron_l"), r, 4, closed=True)
    for i in range(18):
        if i in (4, 5, 13, 14):
            continue
        a = math.radians(20 * i)
        for sy in (-1, 1):
            cyl("Bolt", 0.014, 0.014, (pts[i][0], sy * 0.0215, pts[i][2]), m("bn_rust" if i % 5 == 0 else "bn_brass"), r, 6)
    cyl("Cap", 0.070, 0.050, (0, 0, NUT_AT - 0.372), m("bn_iron"), r, 8, 0.050, rot=FWD)
    ring("Eye", 0.044, 0.015, (0, 0, NUT_AT - NUT_EYE), m("bn_iron_l"), r, 'x', 10, 5)
    cyl("Tip", 0.050, 0.060, (0, 0, NUT_AT + 0.392), m("bn_iron"), r, 7, 0.012, rot=FWD)
    link(r, 0.086, 0.130, True)
    link(r, 0.006, 0.130, False)
    lp.empty("MuzzlePoint", U(0, 0, NUT_AT + 0.42), r)
    return r


def Acc_BullnussSplinter():
    r = lp.empty("Acc_BullnussSplinter")
    prism("Shard", [(-0.110, 0.000), (-0.060, 0.030), (0.040, 0.034), (0.150, -0.006), (0.030, 0.006), (-0.050, 0.004)], 0.040, (0, 0, 0), m("bn_iron"), r, 0.004)
    prism("Fold", [(-0.090, 0.020), (-0.050, 0.046), (0.030, 0.048), (0.090, 0.018), (0.020, 0.024)], 0.014, (0.012, 0, 0), m("bn_iron_l"), r, 0.002)
    return r


def Acc_BullnussStone():
    r = lp.empty("Acc_BullnussStone")
    bev.blob("Block", (0.30, 0.24, 0.26), (0, 0, 0), [m("bn_stone_d"), m("bn_stone"), m("bn_stone_l")], r, seed=9, jit=0.16, subdiv=2)
    # a piece of the cornice is still on it
    box("Cornice", (0.46, 0.070, 0.150), (0.02, 0.170, 0.100), m("bn_stone_l"), r, 0.012, rot=(8, 12, 5))
    box("Moulding", (0.42, 0.050, 0.090), (0.02, 0.120, 0.150), m("bn_stone"), r, 0.008, rot=(8, 12, 5))
    return r


def bullnuss_helmet():
    """The trophy: the helmet on a piece of the door he held."""
    r = lp.empty("bullnuss_helmet")
    box("Plank", (0.340, 0.040, 0.120), (0, 0.020, -0.062), m("bn_leather"), r, 0.006)
    box("Plank2", (0.360, 0.036, 0.118), (0.008, 0.018, 0.062), m("bn_leather_d"), r, 0.006)
    for x in (-0.120, 0.124):
        box("Band", (0.036, 0.012, 0.260), (x, 0.044, 0), m("bn_iron"), r, 0.003)
    p = lp.empty("Pad", U(0, 0.038, 0), r)
    bull(p, 1.020)
    return r


MODELS = [Bullnuss_Body, Acc_BullnussHelmet, Acc_BullnussShellL, Acc_BullnussShellR, Acc_BullnussNut, Acc_BullnussSplinter, Acc_BullnussStone, bullnuss_helmet]
BUDGET = dict(Bullnuss_Body=7600, Acc_BullnussHelmet=1500, Acc_BullnussShellL=760, Acc_BullnussShellR=760, Acc_BullnussNut=1500, Acc_BullnussSplinter=120,
              Acc_BullnussStone=500, bullnuss_helmet=1700)


def build(fn):
    root = fn()
    if fn is Bullnuss_Body:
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
    if fn is bullnuss_helmet:
        mesh = next(o for o in root.children if o.type == 'MESH')
        mesh.data.transform(Matrix.Translation((0, 0, -min(v.co.z for v in mesh.data.vertices))))
    return root


def sheet(path):
    """The man in his rest pose from all sides, his things beside him: only to look at."""
    lp.reset()
    H = rp.HEADS["Head"]
    x = 0.0
    for turn, hat, show in ((-25, 1, 0), (0, 1, 0), (90, 1, 0), (180, 1, 0), (-15, 0, 0), (-25, 0, "shut"), (70, 0, "nut"), (-30, 0, "hat"), (25, 0, "trophy"), (30, 0, "small")):
        g = lp.empty("At", (x, 0, 0), None, (0, 0, turn))
        if not show:
            things = [Bullnuss_Body()]
            if hat:
                things.append(Acc_BullnussHelmet())
                things[1].location = U(*H)
        elif show == "shut":
            things = [Acc_BullnussShellL(), Acc_BullnussShellR()]
            things[0].location, things[1].location = U(-SHELL_SHUT[0], 0.5, 0), U(SHELL_SHUT[0], 0.5, 0)
        elif show == "nut":
            things = [Acc_BullnussNut()]
            things[0].location = U(0, 0.3, -0.5)
        elif show == "hat":
            things = [Acc_BullnussHelmet()]
            things[0].location = U(0, 0.05, 0)
        elif show == "trophy":
            things = [bullnuss_helmet()]
        else:
            things = [Acc_BullnussStone(), Acc_BullnussSplinter()]
            things[0].location, things[1].location = U(0, 0.25, 0), U(0, 0.62, 0)
        for t in things:
            t.parent = g
        x += 1.12
    bpy.ops.mesh.primitive_plane_add(size=60)
    bpy.context.active_object.data.materials.append(lp.mat("Mat_Stage", "#8A7A62", 1.0))
    sc = bpy.context.scene
    w = bpy.data.worlds.new("World")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = (0.52, 0.60, 0.72, 1), 0.6
    sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.angle = 3.4, 0.02
    sun.rotation_euler = (math.radians(42), math.radians(-24), math.radians(20))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    for o in (sun, cam):
        sc.collection.objects.link(o)
    p = math.radians(16)
    d = Vector((0, -math.cos(p), math.sin(p)))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', 5.7
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1500, 500
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for i in range(2):
        cam.location = Vector((2.24 + 5.6 * i, 0, 0.74)) + d * 30
        sc.render.filepath = path.replace(".png", f"_{i + 1}.png")
        bpy.ops.render.render(write_still=True)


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
        gear.icon(bullnuss_helmet)
    if "sheet" in argv:
        sheet(os.path.join(gear.ROOT, "docs", "devlog", "oldtown", "bullnuss_model.png"))
    print("bullnuss done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
