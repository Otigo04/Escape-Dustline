"""Paulingo, the boss of Checkpoint Zero, his crew (the Matchsticks), and everything they bring. Headless:

    blender -b --factory-startup --python tools/blender/paulingo/make_paulingo.py -- [export] [check] [icon] [sheet] [only=A,B]

Same style, helpers and export as the Bullnuss (../bullnuss/make_bullnuss.py). Unity axes (x right, y up, z front).
Models with one empty per bone ("Pivot_LegL") are put on by Scripts/Enemies/Checkpoint/PaulingoOutfit.cs:
Paulingo_Body         hoodie, gloves, belt with bottles, sneakers. No head: that is the mask or the face
Paulingo_Mask         knitted balaclava with two slits
Paulingo_Face         what is under it, for the end
Paulingo_HoodUp/Down  first phase, and afterwards
Paulingo_Burnt        third phase: charred sleeves with embers in the cracks, glowing eyes
Matchstick_Body       one of the crew: thin, black, a big red bobble on the mask, the whole head included
The rest has its origin where it is held or where it stands:
Acc_PaulingoBottle    a bottle with a burning rag, palm in the origin
Acc_PaulingoSack      loot sack on the back, origin = chest bone. Acc_PaulingoSackHeld: in the hand, for the swing
Acc_PaulingoCanister, Acc_PaulingoShotgun ("MuzzlePoint"), Acc_PaulingoCrate, Acc_PaulingoSmoke
Hydrant, Hydrant_Cap  stands on the plaza, the cap flies off
GetawayCar            his ride, front +z, wheels as "Wheel_FL"... with their own origins
Trophy_PaulingoMask   the trophy, with its icon (paulingo_mask.png)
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

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Checkpoint", "Enemies")
# many blacks, none of them black: hoodie, knit, trousers and leather each have their own, with a warm edge where the fire
# would catch it. The only colors are the rags, and the soles of his shoes
gear.PAL.update(pl_hood="#2C2D34", pl_hood_d="#1B1C21", pl_hood_l="#41434D", pl_edge="#6A5148", pl_knit="#1E1F24", pl_knit_d="#131417", pl_knit_l="#33353D",
                pl_pants="#25272F", pl_pants_d="#191A20", pl_pants_l="#3A3D48", pl_glove="#2B2422", pl_glove_l="#4A3D38", pl_belt="#4A372B", pl_belt_d="#2C201A",
                pl_metal="#8B8F94", pl_metal_d="#54585D", pl_shoe="#202126", pl_shoe_l="#3C3E46", pl_sole="#D8D2C2", pl_sole_d="#A39C8B", pl_lace="#B9B3A4",
                pl_glass="#3F6B4A", pl_glass_d="#2C4D36", pl_brown="#7A4A22", pl_cloth="#CDBE9E", pl_skin="#D3A07C", pl_skin_d="#B07F5E", pl_skin_l="#E3B795", pl_hair="#4A3527",
                pl_white="#EFEAE0", pl_eye="#15151A", pl_sack="#4B443A", pl_sack_d="#332E27", pl_sack_l="#665D4F", pl_note="#7E9A72", pl_note_l="#A9BF98", pl_coin="#E0B04A",
                pl_char="#17120F", pl_char_l="#3A2A22", pl_can="#A8392B", pl_can_d="#7A271E", pl_wood="#8A6543", pl_wood_d="#5F4430", pl_red="#C24434", pl_red_d="#8F2E24",
                pl_hyd="#C8402F", pl_hyd_d="#8E2A20", pl_hyd_l="#E2694F", pl_car="#1D1F25", pl_car_l="#363A44", pl_car_d="#101115", pl_window="#4A5C6C", pl_chrome="#A7ACB2",
                pl_tire="#202022", pl_lamp="#F3DDA0", pl_tail="#B02A22", pl_sock="#8C8F96")
rp.HEADS.update(FootL=(-0.12, 0.083, 0.0), FootR=(0.12, 0.083, 0.0), ToeL=(-0.12, 0.045, 0.10), ToeR=(0.12, 0.045, 0.10))
H = 0.995


def bent(name, pts, radii, keys, parent, sides=8, flat=1.0):
    """A body along a curve with its own radius at every point, the color of each section from keys. flat: depth to width."""
    ps = [Vector(p) for p in pts]
    bm = bmesh.new()
    rings, side = [], None
    for i, p in enumerate(ps):
        d = (ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]).normalized()
        side = d.orthogonal().normalized() if side is None else (side - d * side.dot(d)).normalized()
        up = d.cross(side)
        rings.append([bm.verts.new(U(*(p + side * math.cos(a) * radii[i] + up * math.sin(a) * radii[i] * flat))) for a in (2 * math.pi * k / sides for k in range(sides))])
    for i in range(len(ps) - 1):
        for k in range(sides):
            bm.faces.new([rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]]).material_index = i % len(keys)
    bm.faces.new(rings[0])
    bm.faces.new(rings[-1])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), parent)


def folds(name, rows, keys, parent, n=16, cx=0.0, deep=0.012, seed=1, a0=0.0, twist=0.35):
    """Loose cloth: a closed body (rows as in tube) whose columns go in and out, the inner ones darker, the outer ones
    lighter. keys = (dark, middle, light)."""
    rnd = random.Random(seed)
    amp = [rnd.uniform(0.55, 1.0) * (1 if i % 2 else -1) for i in range(n)]
    tone = [1 if rnd.random() < 0.6 else (2 if i % 4 == 1 else 0) for i in range(n)]
    bm = bmesh.new()
    rs = []
    for j, row in enumerate(rows):
        y, rx, rz = row[:3]
        dz = row[3] if len(row) > 3 else 0.0
        k = 0.35 if j in (0, len(rows) - 1) else 1.0
        rs.append([bm.verts.new(U(cx + math.sin(a) * (rx + amp[i] * deep * k), y + (0 if j in (0, len(rows) - 1) else rnd.uniform(-0.006, 0.006)), math.cos(a) * (rz + amp[i] * deep * k) + dz))
                   for i in range(n) for a in [math.radians(a0 + 360 * (i + twist * j * 0.5) / n)]])
    for j in range(len(rows) - 1):
        for i in range(n):
            f = bm.faces.new([rs[j][i], rs[j][(i + 1) % n], rs[j + 1][(i + 1) % n], rs[j + 1][i]])
            # the light runs down a fold, it does not jump from square to square
            f.material_index = tone[i]
    bm.faces.new(rs[0])
    bm.faces.new(rs[-1])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), parent)


HOOD = ("pl_hood_d", "pl_hood", "pl_hood_l")
PANTS = ("pl_pants_d", "pl_pants", "pl_pants_l")
KNIT = ("pl_knit_d", "pl_knit", "pl_knit_l")


def flame(parent, at, size, core=True):
    x, y, z = at
    s = size
    gear.shell("Flame", [(y, 0.30 * s, 0.30 * s, z), (y + 0.42 * s, 0.52 * s, 0.48 * s, z), (y + 0.95 * s, 0.34 * s, 0.32 * s, z - 0.06 * s), (y + 1.75 * s, 0.03 * s, 0.03 * s, z + 0.12 * s)], m("ember"), parent, 7, cap=True).location = U(x, 0, 0)
    if core:
        gear.shell("FlameCore", [(y + 0.05 * s, 0.24 * s, 0.24 * s, z + 0.30 * s), (y + 0.40 * s, 0.30 * s, 0.26 * s, z + 0.34 * s), (y + 0.95 * s, 0.03 * s, 0.03 * s, z + 0.30 * s)], m("core"), parent, 6, cap=True).location = U(x, 0, 0)


def bottle(parent, at=(0, 0, 0), k=1.0, key="pl_glass", lit=False, n=9, rag=True):
    """Stands with its bottom at at."""
    x, y, z = at
    g = gear.shell("Glass", [(y, 0.050 * k, 0.050 * k, z), (y + 0.012 * k, 0.058 * k, 0.058 * k, z), (y + 0.130 * k, 0.058 * k, 0.058 * k, z), (y + 0.170 * k, 0.040 * k, 0.040 * k, z), (y + 0.195 * k, 0.021 * k, 0.021 * k, z), (y + 0.240 * k, 0.020 * k, 0.020 * k, z)], m(key), parent, n, cap=True)
    g.location = U(x, 0, 0)
    cyl("Label", 0.0645 * k, 0.050 * k, (x, y + 0.080 * k, z), m("pl_cloth"), parent, n)
    cyl("Lip", 0.027 * k, 0.018 * k, (x, y + 0.236 * k, z), m("pl_glass_d"), parent, 7)
    if rag:
        box("Rag", (0.030 * k, 0.050 * k, 0.030 * k), (x, y + 0.258 * k, z), m("pl_cloth"), parent, 0.004, rot=(0, 20, 9))
        seg("RagTail", (x + 0.012 * k, y + 0.262 * k, z + 0.008 * k), (x + 0.056 * k, y + 0.190 * k, z + 0.026 * k), 0.028 * k, 0.010 * k, m("pl_cloth"), parent)
    if lit:
        flame(parent, (x, y + 0.272 * k, z), 0.082 * k)


# ---------------------------------------------------------------- the body

def pelvis(r):
    folds("Hips", [(0.655, 0.158, 0.128), (0.590, 0.172, 0.142), (0.490, 0.118, 0.100)], PANTS, r, 14, deep=0.007, seed=2)
    # the hem of the hoodie, ribbed
    cloth("Hem", [(0.668, 0.190, 0.160), (0.628, 0.196, 0.166), (0.592, 0.184, 0.154)], ("pl_hood_d", "pl_hood_d"), r, n=16, thick=0.020)
    for i in range(16):
        a = math.radians(360 * (i + 0.5) / 16)
        if abs(math.cos(a)) > 0.97 and math.cos(a) > 0:
            continue
        box("Rib", (0.014, 0.058, 0.010), (0.193 * math.sin(a), 0.630, 0.163 * math.cos(a)), m("pl_hood"), r, 0.003, rot=(0, math.degrees(a), 0))
    # the belt sits askew, heavy with bottles that clink
    b = ring("Belt", 0.200, 0.017, (0, 0.588, 0), m("pl_belt"), r, 'y', 16, 4)
    b.scale = (1, 0.86, 1)
    box("Buckle", (0.060, 0.050, 0.020), (0.012, 0.588, 0.180), m("pl_metal"), r, 0.005)
    box("BuckleHole", (0.034, 0.026, 0.012), (0.012, 0.588, 0.188), m("pl_belt_d"), r, 0.002)
    for i, (deg, key) in enumerate(((58, "pl_glass"), (94, "pl_brown"), (128, "pl_glass"), (-62, "pl_brown"), (-98, "pl_glass"))):
        a = math.radians(deg)
        x, z = 0.232 * math.sin(a), 0.205 * math.cos(a)
        bottle(r, (x, 0.462 - 0.008 * (i % 2), z), 0.62, key, n=8)
        ring("Loop", 0.0405, 0.008, (x, 0.545, z), m("pl_belt_d"), r, 'y', 8, 4)
        seg("Strap", (x * 0.90, 0.590, z * 0.90), (x * 0.97, 0.545, z * 0.97), 0.026, 0.012, m("pl_belt"), r)


def spine(r):
    folds("Waist", [(0.835, 0.196, 0.142, 0.004), (0.770, 0.204, 0.158, 0.008), (0.705, 0.206, 0.166, 0.010), (0.640, 0.186, 0.152, 0.006)], HOOD, r, 18, deep=0.010, seed=6)
    # the pouch of the hoodie, a roll of notes looks out of it
    prism("Pouch", [(0.150, 0.655), (0.196, 0.665), (0.186, 0.765), (0.140, 0.775)], (0.118, 0.082, 0.655, 0.775), (0, 0, 0), m("pl_hood"), r, 0.008)
    for sx in (-1, 1):
        seg("PouchEdge", (sx * 0.114, 0.672, 0.184), (sx * 0.080, 0.768, 0.172), 0.012, 0.014, m("pl_hood_l"), r)
    box("Notes", (0.050, 0.044, 0.018), (0.056, 0.784, 0.164), m("pl_note"), r, 0.003, rot=(-8, 0, -14))
    box("NotesBand", (0.054, 0.012, 0.0245), (0.057, 0.786, 0.164), m("pl_white"), r, 0, rot=(-8, 0, -14))


def chest(r):
    tube("Core", [(1.000, 0.110, 0.088, -0.006), (0.965, 0.214, 0.128, -0.004), (0.890, 0.246, 0.160, 0.002), (0.800, 0.206, 0.150, 0.004)], "pl_hood", r, 12)
    folds("Hoodie", [(0.955, 0.222, 0.138, -0.002), (0.900, 0.250, 0.170, 0.003), (0.842, 0.236, 0.172, 0.005), (0.790, 0.204, 0.152, 0.005)], HOOD, r, 18, deep=0.009, seed=4)
    for sx in (-1, 1):
        seg("Yoke", (sx * 0.070, 0.990, -0.012), (sx * 0.300, 0.930, -0.006), 0.112, 0.074, m("pl_hood"), r, 0.022)
        # a warm edge on the shoulders: the fire is never far
        seg("Edge", (sx * 0.110, 1.0165, 0.012), (sx * 0.250, 0.982, 0.012), 0.012, 0.012, m("pl_edge"), r)
        pipe("Cord", [(sx * 0.052, 0.978, 0.120), (sx * 0.060, 0.930, 0.152), (sx * 0.056, 0.868, 0.170), (sx * 0.062, 0.818, 0.163)], 0.0065, m("pl_lace"), r, 4)
        cyl("CordEnd", 0.0095, 0.026, (sx * 0.062, 0.808, 0.163), m("pl_metal"), r, 6)
    # the zip, half open; the strap of the sack across the chest
    for i in range(7):
        box("Zip", (0.014, 0.010, 0.012), (0, 0.808 + i * 0.022, 0.1805 - 0.0010 * (i - 3) ** 2), m("pl_metal" if i % 2 else "pl_metal_d"), r, 0)
    box("Seam", (0.030, 0.168, 0.018), (0, 0.872, 0.174), m("pl_hood_d"), r, 0.004, rot=(-3, 0, 0))


def arm(r, s):
    x = s * 0.31
    # a round shoulder: it stays shut however high the arm goes
    bev.blob("Shoulder", (0.094, 0.086, 0.094), (x - s * 0.006, 0.900, 0), [m("pl_hood_d"), m("pl_hood"), m("pl_hood")], r, seed=6 + s, jit=0.03, subdiv=2)
    folds("Upper", [(0.956, 0.050, 0.056), (0.915, 0.080, 0.088), (0.840, 0.075, 0.082), (0.765, 0.069, 0.075), (0.690, 0.058, 0.062)], HOOD, r, 11, x + s * 0.002, 0.007, 11 + s)
    for i, y in enumerate((0.800, 0.745)):
        o = ring("Fold", 0.071 - 0.005 * i, 0.010, (x + s * 0.002, y, 0), m("pl_hood_l" if i == 0 else "pl_hood"), r, 'y', 9, 4)
        o.rotation_euler = bev.conv((8, 0, s * (14 - 8 * i)))
        o.location = U(x + s * 0.002, y, 0)
        o.data.transform(Matrix.Translation(-Vector(U(x + s * 0.002, y, 0))))


def elbow(r, s):
    x = s * 0.329
    folds("Sleeve", [(0.728, 0.057, 0.061), (0.670, 0.069, 0.073), (0.615, 0.068, 0.072), (0.572, 0.060, 0.064)], HOOD, r, 11, x, 0.007, 21 + s)
    cloth("Cuff", [(0.586, 0.062, 0.066), (0.545, 0.054, 0.057)], ("pl_hood_d", "pl_hood_d"), r, n=11, cx=x, thick=0.014)
    o = ring("CuffEdge", 0.0680, 0.0100, (x, 0.585, 0), m("pl_edge"), r, 'y', 11, 4)
    o.name = "CuffEdge"


def hand(r, s, k=1.0):
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.560, 0.006), (x, 0.505, z - 0.012), 0.068 * k, 0.058 * k, m("pl_glove"), r, 0.010)
    box("Palm", (0.066 * k, 0.098, 0.046 * k), (x, 0.494, z - 0.038), m("pl_glove"), r, 0.012)
    box("Knuckles", (0.0155, 0.083, 0.040), (x + s * 0.0375 * k, 0.492, z - 0.016), m("pl_glove_l"), r, 0.004)
    for i in range(4):
        cyl("Finger", (0.047 - 0.002 * abs(i - 1)) * k, 0.0205, (x, 0.4580 + i * 0.0235, z), m("pl_glove" if i % 2 else "pl_glove_l"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.032, 0.534, z - 0.03), (x - s * 0.040, 0.521, z + 0.036), 0.025, 0.025, m("pl_glove_l"), r, 0.006)


def leg(r, s):
    x = s * 0.12
    folds("Thigh", [(0.560, 0.088, 0.096), (0.480, 0.098, 0.104), (0.390, 0.092, 0.096), (0.290, 0.076, 0.080)], PANTS, r, 12, x, 0.008, 31 + s)
    # cargo pocket
    box("Pocket", (0.030, 0.096, 0.092), (x + s * 0.090, 0.420, 0.004), m("pl_pants"), r, 0.010, rot=(0, 0, s * -4))
    box("Flap", (0.024, 0.030, 0.100), (x + s * 0.103, 0.462, 0.004), m("pl_pants_l"), r, 0.006, rot=(0, 0, s * -4))


def knee(r, s):
    x = s * 0.12
    folds("Shin", [(0.332, 0.078, 0.082), (0.270, 0.084, 0.088), (0.200, 0.076, 0.080), (0.148, 0.066, 0.070)], PANTS, r, 11, x, 0.008, 41 + s)
    box("Patch", (0.092, 0.082, 0.028), (x, 0.312, 0.076), m("pl_pants_l"), r, 0.010, rot=(-4, 0, s * 3))
    cloth("Turnup", [(0.170, 0.074, 0.078), (0.132, 0.071, 0.075)], ("pl_pants_d", "pl_pants_d"), r, n=11, cx=x, thick=0.014)
    tube("Sock", [(0.140, 0.052, 0.056), (0.090, 0.050, 0.054)], "pl_sock", r, 9, x)


def foot(r, s):
    # basketball boots: a fat pale sole, a high collar, a tongue
    x = s * 0.125
    prism("Sole", [(-0.100, 0.002), (0.112, 0.002), (0.112, 0.036), (0.020, 0.040), (-0.106, 0.046)], 0.068, (x, 0, 0), m("pl_sole"), r, 0.010)
    prism("Upper", [(-0.092, 0.034), (0.108, 0.030), (0.106, 0.090), (0.046, 0.132), (0.032, 0.166), (-0.066, 0.176), (-0.088, 0.110)], (0.060, 0.046, 0.030, 0.176), (x, 0, 0), m("pl_shoe"), r, 0.012)
    prism("Heel", [(-0.108, 0.040), (-0.070, 0.040), (-0.078, 0.120), (-0.102, 0.116)], 0.040, (x, 0, 0), m("pl_shoe_l"), r, 0.006)
    prism("Tongue", [(0.030, 0.120), (0.062, 0.112), (0.050, 0.200), (0.028, 0.198)], 0.030, (x, 0, 0), m("pl_shoe_l"), r, 0.006)
    for i in range(3):
        box("Lace", (0.078 - 0.010 * i, 0.010, 0.018), (x, 0.108 + i * 0.022, 0.085 - i * 0.017), m("pl_lace"), r, 0, rot=(-32, 0, 9 if i % 2 else -9))
    for sx in (-1, 1):
        prism("Stripe", [(-0.050, 0.060), (-0.026, 0.060), (0.036, 0.112), (0.014, 0.116)], 0.0075, (x + sx * 0.0555, 0, 0), m("pl_edge"), r, 0, rot=(0, 0, sx * 9))


def toe(r, s):
    x = s * 0.128
    prism("ToeSole", [(0.092, 0.003), (0.186, 0.010), (0.200, 0.026), (0.196, 0.042), (0.092, 0.037)], (0.062, 0.060, 0.0, 0.05), (x, 0, 0), m("pl_sole"), r, 0.008)
    prism("ToeCap", [(0.090, 0.032), (0.188, 0.034), (0.180, 0.060), (0.146, 0.078), (0.090, 0.086)], (0.058, 0.040, 0.030, 0.086), (x, 0, 0), m("pl_shoe_l"), r, 0.010)


def limbs(root, chosen):
    for bone, fn in chosen:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


def sides(*pairs):
    return [(b + side, lambda r, f=f, s=s: f(r, s)) for side, s in (("L", -1), ("R", 1)) for b, f in pairs]


def Paulingo_Body():
    return limbs(lp.empty("Paulingo_Body"), [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest)] + sides(("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee), ("Foot", foot), ("Toe", toe)))


# ---------------------------------------------------------------- heads

SKULL = [(1.292, 0.030, 0.034, -0.014), (1.278, 0.076, 0.084, -0.012), (1.246, 0.114, 0.122, -0.008), (1.210, 0.135, 0.143, -0.005), (1.170, 0.145, 0.153, -0.002), (1.095, 0.149, 0.157, 0.004), (1.030, 0.138, 0.142, 0.010), (0.985, 0.106, 0.108, 0.010)]


def knitted(r, grow=0.0, keys=KNIT, n=20):
    """The mask: rings of knitting, one a little outside the next."""
    rows = [(y, rx + grow, rz + grow, dz) for y, rx, rz, dz in SKULL]
    tube("Wool", rows, keys[1], r, n)
    for i, y in enumerate((1.250, 1.216, 1.182, 1.074, 1.044, 1.014)):
        k = next(j for j in range(len(SKULL) - 1) if SKULL[j + 1][0] <= y)
        a, b = SKULL[k], SKULL[k + 1]
        t = (a[0] - y) / (a[0] - b[0])
        rx, rz, dz = (a[q] + (b[q] - a[q]) * t for q in (1, 2, 3))
        o = ring("Row", rx + grow - 0.001, 0.0065, (0, y, dz), m(keys[2] if i % 2 else keys[0]), r, 'y', n, 4)
        o.scale = (1, (rz + grow) / (rx + grow), 1)
        o.location = U(0, y, dz)
        o.data.transform(Matrix.Translation(-Vector(U(0, y, dz))))
    tube("Neck", [(1.010, 0.112 + grow, 0.110 + grow, 0.004), (0.960, 0.104 + grow, 0.100 + grow, 0.0), (0.925, 0.128, 0.116, 0.0)], keys[0], r, 12)


def slits(r, glow=False, grow=0.0):
    # two sewn holes, a nose under the wool, a mouth that is only a seam
    for sx in (-1, 1):
        turn = sx * 20
        box("Hole", (0.086, 0.046, 0.030), (sx * 0.060, 1.128, 0.146 + grow), m("pl_edge"), r, 0.014, rot=(0, turn, sx * 8))
        box("Skin", (0.068, 0.030, 0.035), (sx * 0.0610, 1.127, 0.1525 + grow), m("pl_skin"), r, 0.008, rot=(0, turn, sx * 8))
        if glow:
            box("EyeGlow", (0.056, 0.022, 0.028), (sx * 0.061, 1.125, 0.156 + grow), m("ember"), r, 0.005, rot=(0, turn, sx * 8))
            box("EyeCore", (0.022, 0.014, 0.028), (sx * 0.056, 1.125, 0.160 + grow), m("core"), r, 0.003, rot=(0, turn, sx * 8))
        else:
            box("White", (0.042, 0.018, 0.032), (sx * 0.0612, 1.124, 0.1585 + grow), m("pl_white"), r, 0.003, rot=(0, turn, sx * 8))
            box("Eye", (0.016, 0.023, 0.040), (sx * 0.0565, 1.1235, 0.1620 + grow), m("pl_eye"), r, 0.002, rot=(0, turn, 0))
        # a mean brow
        seg("Brow", (sx * 0.018, 1.146, 0.170 + grow), (sx * 0.098, 1.166, 0.138 + grow), 0.022, 0.020, m("pl_knit_l"), r, 0.006)


def Paulingo_Mask():
    root = lp.empty("Paulingo_Mask")
    r = lp.empty("Pivot_Head", (0, 0, 0), root)
    knitted(r)
    slits(r)
    box("Nose", (0.040, 0.056, 0.036), (0, 1.092, 0.160), m("pl_knit"), r, 0.014, rot=(-12, 0, 0))
    pipe("Mouth", [(-0.044, 1.040, 0.147), (-0.016, 1.034, 0.160), (0.020, 1.038, 0.160), (0.048, 1.048, 0.145)], 0.006, m("pl_edge"), r, 4)
    # a seam over the crown
    pipe("Seam", [(0, 1.150, 0.158), (0, 1.215, 0.137), (0, 1.262, 0.094), (0, 1.294, 0.010), (0, 1.268, -0.104), (0, 1.150, -0.158)], 0.007, m("pl_knit_l"), r, 4)
    return root


def Paulingo_Face():
    """Nobody special. That is the joke, and it is not funny."""
    root = lp.empty("Paulingo_Face")
    r = lp.empty("Pivot_Head", (0, 0, 0), root)
    tube("Skull", [(y, rx - 0.006, rz - 0.006, dz) for y, rx, rz, dz in SKULL[2:]], "pl_skin", r, 14)
    tube("Neck", [(1.03, 0.092, 0.090, 0), (0.930, 0.106, 0.100, 0)], "pl_skin_d", r, 10)
    # flat from the wool, sticking out at the back
    cloth("Hair", [(1.280, 0.040, 0.044, -0.014), (1.252, 0.120, 0.128, -0.010), (1.190, 0.154, 0.162, -0.008), (1.120, 0.158, 0.166, -0.004)], ("pl_hair", "pl_hair"), r, 62, 298, 13, tear=0.018, thick=0.030, seed=3)
    tube("Top", [(1.284, 0.042, 0.046, -0.014), (1.262, 0.112, 0.120, -0.008), (1.222, 0.140, 0.148, -0.006)], "pl_hair", r, 12)
    for i in range(4):
        seg("Strand", (-0.060 + 0.038 * i, 1.232, 0.120), (-0.074 + 0.042 * i, 1.186 + 0.008 * (i % 2), 0.158), 0.030, 0.014, m("pl_hair"), r, 0.004)
    for sx in (-1, 1):
        box("White", (0.036, 0.022, 0.020), (sx * 0.054, 1.120, 0.143), m("pl_white"), r, 0.005, rot=(0, sx * 18, 0))
        box("Eye", (0.017, 0.016, 0.032), (sx * 0.0535, 1.1175, 0.1530), m("pl_eye"), r, 0.003, rot=(0, sx * 18, 0))
        seg("Brow", (sx * 0.026, 1.158, 0.152), (sx * 0.086, 1.146, 0.132), 0.014, 0.014, m("pl_hair"), r, 0.004)
        box("Bag", (0.036, 0.010, 0.014), (sx * 0.054, 1.100, 0.1455), m("pl_skin_d"), r, 0.003, rot=(0, sx * 18, 0))
        box("Ear", (0.022, 0.054, 0.036), (sx * 0.147, 1.105, 0.000), m("pl_skin_d"), r, 0.008, rot=(0, sx * -14, 0))
        box("Cheek", (0.046, 0.032, 0.024), (sx * 0.074, 1.074, 0.1325), m("pl_skin_l"), r, 0.010, rot=(8, sx * 26, 0))
    box("Nose", (0.034, 0.050, 0.036), (0, 1.092, 0.158), m("pl_skin_l"), r, 0.010, rot=(-12, 0, 0))
    seg("Smile", (-0.030, 1.044, 0.153), (0.036, 1.052, 0.151), 0.010, 0.010, m("pl_skin_d"), r)
    return root


def Paulingo_HoodUp():
    root = lp.empty("Paulingo_HoodUp")
    r = lp.empty("Pivot_Head", (0, 0, 0), root)
    n = 14
    cloth("Hood", [(1.296, 0.102, 0.112, -0.022), (1.250, 0.164, 0.170, -0.014), (1.170, 0.190, 0.196, -0.004), (1.085, 0.192, 0.196, 0.000), (1.020, 0.166, 0.168, 0.000), (0.970, 0.142, 0.138, -0.004)], ("pl_hood", "pl_hood_d"), r, 46, 314, n, thick=0.022)
    tube("Top", [(1.334, 0.030, 0.052, -0.040), (1.318, 0.082, 0.100, -0.024), (1.270, 0.148, 0.160, -0.012), (1.232, 0.172, 0.180, -0.008)], "pl_hood", r, 14)
    # the peak hangs over his brow, its edge catches the light
    cloth("Peak", [(1.276, 0.146, 0.176, 0.004), (1.226, 0.172, 0.206, 0.006), (1.196, 0.178, 0.206, 0.010)], ("pl_hood", "pl_hood_d"), r, -62, 62, 9, thick=0.024)
    pipe("Edge", [(-0.128, 0.992, 0.094), (-0.140, 1.080, 0.146), (-0.150, 1.170, 0.130), (-0.106, 1.200, 0.186), (0, 1.196, 0.222), (0.106, 1.200, 0.186), (0.150, 1.170, 0.130), (0.140, 1.080, 0.146), (0.128, 0.992, 0.094)], 0.0125, m("pl_edge"), r, 5)
    # folds in the back
    for i, (y, k) in enumerate(((1.200, 0.194), (1.110, 0.197), (1.040, 0.182))):
        pipe("Fold", [(k * math.sin(math.radians(a)), y - 0.020 * math.cos(math.radians((a - 180) * 2.2)), k * 1.02 * math.cos(math.radians(a))) for a in range(100 + 8 * i, 261 - 8 * i, 20)], 0.011, m("pl_hood_l" if i != 1 else "pl_hood_d"), r, 4)
    prism("Tip", [(-0.150, 1.300), (-0.236, 1.262), (-0.246, 1.232), (-0.160, 1.226)], (0.050, 0.022, 1.226, 1.300), (0, 0, 0), m("pl_hood"), r, 0.012)
    return root


def Paulingo_HoodDown():
    """Lies in his neck like a sleeping cat."""
    root = lp.empty("Paulingo_HoodDown")
    r = lp.empty("Pivot_Chest", (0, 0, 0), root)
    bent("Roll", [(-0.120, 0.972, 0.110), (-0.176, 1.000, 0.030), (-0.164, 1.024, -0.080), (-0.080, 1.030, -0.166), (0, 1.030, -0.190), (0.080, 1.030, -0.166), (0.164, 1.024, -0.080), (0.176, 1.000, 0.030), (0.120, 0.972, 0.110)],
         [0.024, 0.040, 0.050, 0.056, 0.060, 0.056, 0.050, 0.040, 0.024], ["pl_hood", "pl_hood_l", "pl_hood", "pl_hood_l", "pl_hood_l", "pl_hood", "pl_hood_l", "pl_hood"], r, 7, 0.8)
    prism("Bag", [(-0.150, 1.036), (-0.236, 1.010), (-0.262, 0.930), (-0.226, 0.850), (-0.166, 0.862)], (0.082, 0.140, 0.850, 1.036), (0, 0, 0), m("pl_hood"), r, 0.022)
    prism("BagFold", [(-0.246, 0.986), (-0.266, 0.976), (-0.272, 0.920), (-0.252, 0.914)], (0.074, 0.112, 0.914, 0.986), (0, 0, 0), m("pl_hood_d"), r, 0.006)
    pipe("Edge", [(-0.112, 0.990, 0.118), (-0.160, 1.036, 0.026), (-0.148, 1.066, -0.076), (-0.072, 1.080, -0.146), (0, 1.084, -0.166), (0.072, 1.080, -0.146), (0.148, 1.066, -0.076), (0.160, 1.036, 0.026), (0.112, 0.990, 0.118)], 0.0095, m("pl_edge"), r, 4)
    return root


def Paulingo_Burnt():
    root = lp.empty("Paulingo_Burnt")
    r = lp.empty("Pivot_Head", (0, 0, 0), root)
    for sx in (-1, 1):
        box("EyeGlow", (0.064, 0.027, 0.018), (sx * 0.0635, 1.1265, 0.1715), m("ember"), r, 0.005, rot=(0, sx * 20, sx * 8))
        box("EyeCore", (0.026, 0.016, 0.016), (sx * 0.0590, 1.1260, 0.1790), m("core"), r, 0.003, rot=(0, sx * 20, sx * 8))
    # a hole burnt into the wool
    for i, (x, y, z) in enumerate(((0.096, 1.206, 0.100), (-0.118, 1.070, 0.100), (0.074, 1.030, 0.124))):
        bev.blob("Hole", (0.017, 0.013, 0.012), (x, y, z), [m("ember")], r, seed=i, jit=0.2, subdiv=1)
    for side, s in (("L", -1), ("R", 1)):
        x = s * 0.329
        r = lp.empty("Pivot_Elbow" + side, (0, 0, 0), root)
        cloth("Char", [(0.722, 0.070, 0.074), (0.670, 0.083, 0.087), (0.612, 0.081, 0.085), (0.562, 0.072, 0.076)], ("pl_char", "pl_char"), r, n=11, cx=x, tear=0.022, thick=0.014, seed=5 + s)
        for i in range(7):
            a = math.radians(360 * i / 7 + 20 * s)
            y = 0.590 + 0.018 * (i * 3 % 7)
            k = 0.0795
            seg("Crack", (x + k * math.sin(a), y, (k + 0.004) * math.cos(a)), (x + k * math.sin(a + 0.30), y + 0.026, (k + 0.004) * math.cos(a + 0.30)), 0.009, 0.010, m("ember" if i % 3 else "core"), r)
            seg("Crack", (x + k * math.sin(a + 0.30), y + 0.024, (k + 0.004) * math.cos(a + 0.30)), (x + k * math.sin(a + 0.12), y + 0.048, (k + 0.004) * math.cos(a + 0.12)), 0.007, 0.010, m("ember"), r)
        r = lp.empty("Pivot_Arm" + side, (0, 0, 0), root)
        x = s * 0.318
        for i in range(5):
            a = math.radians(360 * i / 5 + 40)
            seg("Crack", (x + 0.073 * math.sin(a), 0.715, 0.079 * math.cos(a)), (x + 0.076 * math.sin(a + 0.3), 0.766 + 0.020 * (i % 2), 0.082 * math.cos(a + 0.3)), 0.008, 0.011, m("ember"), r)
        cloth("CharArm", [(0.760, 0.079, 0.085), (0.695, 0.070, 0.075)], ("pl_char", "pl_char"), r, n=10, cx=x - s * 0.006, thick=0.016, seed=8)
    return root


# ---------------------------------------------------------------- what he carries

def Acc_PaulingoBottle():
    r = lp.empty("Acc_PaulingoBottle")
    bottle(r, (0, -0.085, 0), 1.05, lit=True)
    # where the flame is
    lp.empty("MuzzlePoint", U(0, 0.20, 0), r)
    return r


def loot(r, at, k, open_=True):
    """A sack so full that it does not close: notes, a candlestick, a gold bar."""
    x, y, z = at
    P = lambda a, b, c: (x + a * k, y + b * k, z + c * k)
    bev.blob("Sack", (0.205 * k, 0.235 * k, 0.160 * k), P(0, 0, 0), [m("pl_sack_d"), m("pl_sack"), m("pl_sack_l")], r, seed=7, jit=0.10, subdiv=2)
    bev.blob("Bulge", (0.120 * k, 0.110 * k, 0.100 * k), P(0.110, -0.090, -0.060), [m("pl_sack_d"), m("pl_sack"), m("pl_sack_l")], r, seed=3, jit=0.12, subdiv=1)
    tube("Throat", [(P(0, 0.292, 0)[1], 0.098 * k, 0.088 * k, z), (P(0, 0.250, 0)[1], 0.060 * k, 0.056 * k, z), (P(0, 0.180, 0)[1], 0.118 * k, 0.100 * k, z)], "pl_sack", r, 10, x)
    ring("Rope", 0.066 * k, 0.012 * k, P(0, 0.246, 0), m("pl_cloth"), r, 'y', 10, 4)
    if open_:
        for i, (dx, dz, turn, key) in enumerate(((-0.040, 0.030, 20, "pl_note"), (0.030, 0.040, -16, "pl_note_l"), (0.010, -0.040, 6, "pl_note"), (0.056, -0.010, -34, "pl_note_l"))):
            box("Note", (0.066 * k, 0.090 * k, 0.010 * k), P(dx, 0.310 + 0.008 * i, dz), m(key), r, 0.001, rot=(8 - 5 * i, turn, turn))
        box("Gold", (0.050 * k, 0.090 * k, 0.034 * k), P(-0.010, 0.316, 0.004), m("pl_coin"), r, 0.005, rot=(0, 30, 14), taper=0.8)
    # patches, and what everybody has to know
    cyl("Coin", 0.066 * k, 0.012 * k, P(0, 0.010, 0.154), m("pl_cloth"), r, 12, rot=FWD)
    box("SignA", (0.012 * k, 0.082 * k, 0.010 * k), P(0, 0.010, 0.1625), m("pl_sack_d"), r, 0)
    for i, (dy, dx) in enumerate(((0.028, 0.006), (0.008, 0), (-0.012, -0.006))):
        box("SignS", (0.044 * k, 0.011 * k, 0.0160 * k), P(dx, dy, 0.1640), m("pl_sack_d"), r, 0)


def Acc_PaulingoSack():
    """From the chest bone, on the back over the left shoulder; the rope goes over the shoulder to the front."""
    r = lp.empty("Acc_PaulingoSack")
    loot(r, (-0.050, 0.020, -0.290), 1.0)
    pipe("Strap", [(-0.040, 0.250, -0.262), (-0.130, 0.226, -0.130), (-0.168, 0.206, 0.000), (-0.130, 0.130, 0.140), (-0.040, 0.030, 0.196), (0.090, -0.090, 0.196), (0.196, -0.140, 0.110), (0.216, -0.140, -0.060), (0.120, -0.110, -0.190)], 0.015, m("pl_belt"), r, 5)
    return r


def Acc_PaulingoSackHeld():
    """In the fist by its throat, hanging down along +z like a gun (the hand of the game holds everything that way)."""
    r = lp.empty("Acc_PaulingoSackHeld")
    p = lp.empty("Pad", (0, 0, 0), r)
    loot(p, (0, -0.300, 0), 1.12, False)
    p.rotation_euler = bev.conv((-90, 0, 0))
    lp.empty("MuzzlePoint", U(0, 0, 0.55), r)
    return r


def Acc_PaulingoCanister():
    r = lp.empty("Acc_PaulingoCanister")
    prism("Can", [(-0.120, -0.330), (0.120, -0.330), (0.120, -0.110), (0.070, -0.060), (-0.120, -0.060)], 0.062, (0, 0, 0), m("pl_can"), r, 0.016)
    for sx in (-1, 1):
        for a in (-1, 1):
            seg("Cross", (sx * (0.0620 + 0.0025 * (a > 0)), -0.300, a * 0.090), (sx * (0.0620 + 0.0025 * (a > 0)), -0.110, a * -0.080), 0.016, 0.012, m("pl_can_d"), r)
    for sx in (-0.030, 0.0, 0.030):
        pipe("Handle", [(sx, -0.066, -0.080), (sx, -0.014, -0.064), (sx, -0.014, 0.040), (sx, -0.066, 0.054)], 0.010, m("pl_can_d"), r, 5)
    seg("Spout", (0, -0.095, 0.100), (0, -0.020, 0.176), 0.036, 0.036, m("pl_metal_d"), r, 0.008)
    cyl("Mouth", 0.024, 0.026, (0, -0.014, 0.182), m("pl_metal"), r, 7, rot=(45, 0, 0))
    lp.empty("MuzzlePoint", U(0, -0.01, 0.20), r)
    return r


def Acc_PaulingoShotgun():
    r = lp.empty("Acc_PaulingoShotgun")
    # the grip in the origin, two short barrels, tape
    prism("Grip", [(-0.075, -0.095), (-0.030, -0.105), (0.030, 0.012), (-0.020, 0.030)], 0.019, (0, 0, 0), m("pl_wood"), r, 0.007)
    box("Body", (0.056, 0.066, 0.135), (0, 0.035, 0.050), m("pl_metal_d"), r, 0.010)
    for sx in (-1, 1):
        cyl("Barrel", 0.0215, 0.250, (sx * 0.0215, 0.048, 0.225), m("pl_metal"), r, 9, rot=FWD)
        cyl("Hole", 0.0145, 0.012, (sx * 0.0215, 0.048, 0.3465), m("pl_eye"), r, 8, rot=FWD)
        seg("Hammer", (sx * 0.018, 0.068, -0.006), (sx * 0.018, 0.098, -0.030), 0.012, 0.014, m("pl_metal"), r)
    prism("Fore", [(0.110, 0.000), (0.235, 0.012), (0.235, 0.040), (0.110, 0.040)], 0.032, (0, 0, 0), m("pl_wood_d"), r, 0.008)
    for z in (0.140, 0.200):
        box("Tape", (0.080, 0.064, 0.026), (0, 0.036, z), m("pl_cloth"), r, 0.008)
    ring("Guard", 0.026, 0.005, (0, -0.010, 0.036), m("pl_metal_d"), r, 'x', 8, 4)
    lp.empty("MuzzlePoint", U(0, 0.048, 0.36), r)
    return r


def Acc_PaulingoCrate():
    """Twelve bottles, all lit. Origin between the two hands that lift it, under the middle of the crate."""
    r = lp.empty("Acc_PaulingoCrate")
    box("Floor", (0.500, 0.024, 0.380), (0, 0.012, 0), m("pl_wood_d"), r, 0.004)
    for y in (0.060, 0.135):
        for sz in (-1, 1):
            box("Slat", (0.528, 0.056, 0.022), (0, y, sz * 0.186), m("pl_wood"), r, 0.005)
        for sx in (-1, 1):
            box("SlatSide", (0.022, 0.049, 0.364), (sx * 0.248, y, 0), m("pl_wood"), r, 0.005)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Post", (0.034, 0.170, 0.034), (sx * 0.228, 0.095, sz * 0.164), m("pl_wood_d"), r, 0.004)
    for i in range(4):
        for j in range(3):
            x, z = (i - 1.5) * 0.112, (j - 1) * 0.104
            bottle(r, (x, 0.022, z), 0.78, "pl_glass" if (i + j) % 2 else "pl_brown", n=6, rag=False)
            box("Rag", (0.026, 0.044, 0.026), (x, 0.224, z), m("pl_cloth"), r, 0, rot=(0, 20, 9))
            flame(r, (x, 0.236, z), 0.070, core=(i + j) % 2 == 0)
    return r


def Acc_PaulingoSmoke():
    r = lp.empty("Acc_PaulingoSmoke")
    cyl("Can", 0.044, 0.130, (0, 0, 0), m("pl_metal_d"), r, 9, bevel=0.008)
    cyl("Band", 0.0465, 0.030, (0, 0.010, 0), m("pl_white"), r, 9)
    cyl("Top", 0.022, 0.026, (0, 0.074, 0), m("pl_metal"), r, 7)
    seg("Lever", (0.018, 0.084, 0), (0.054, 0.010, 0), 0.016, 0.008, m("pl_metal"), r)
    return r


# ---------------------------------------------------------------- the crew

def Matchstick_Body():
    """Thin as his name, everything too big for him, and the head of a match: a red bobble on a black mask."""
    root = lp.empty("Matchstick_Body")

    def hips(r):
        folds("Hips", [(0.655, 0.128, 0.104), (0.585, 0.138, 0.112), (0.490, 0.106, 0.090)], PANTS, r, 11, deep=0.006, seed=2)
        ring("Rope", 0.142, 0.012, (0, 0.640, 0), m("pl_cloth"), r, 'y', 12, 4).scale = (1, 0.82, 1)
        bottle(r, (0.166, 0.505, 0.020), 0.58, "pl_brown", n=7)
        seg("Strap", (0.138, 0.640, 0.018), (0.158, 0.592, 0.020), 0.024, 0.014, m("pl_belt"), r)

    def belly(r):
        folds("Waist", [(0.830, 0.140, 0.108), (0.740, 0.148, 0.118, 0.004), (0.625, 0.150, 0.120, 0.004)], HOOD, r, 12, deep=0.009, seed=5)

    def ribs(r):
        folds("Pullover", [(0.980, 0.100, 0.082), (0.945, 0.180, 0.112), (0.880, 0.186, 0.130), (0.790, 0.150, 0.118)], HOOD, r, 13, deep=0.008, seed=9)
        # a bandolier of bottles, the smallest of them
        for sx, y0, y1 in ((-1, 0.975, 0.800),):
            pipe("Bandolier", [(-0.130, 0.975, 0.040), (-0.090, 0.930, 0.140), (0.020, 0.870, 0.158), (0.120, 0.812, 0.128), (0.170, 0.790, 0.020)], 0.014, m("pl_belt"), r, 4)
        for i, (x, y, z) in enumerate(((-0.076, 0.895, 0.150), (-0.004, 0.858, 0.168), (0.068, 0.822, 0.160))):
            cyl("Match", 0.017, 0.074, (x, y, z), m("pl_cloth"), r, 6, rot=(0, 0, 8))
            bev.blob("MatchHead", (0.021, 0.024, 0.021), (x - 0.006, y + 0.043, z), [m("pl_red")], r, seed=i, jit=0.05, subdiv=1)

    def upper(r, s):
        x = s * 0.31
        folds("Upper", [(0.955, 0.038, 0.042), (0.910, 0.064, 0.068), (0.800, 0.054, 0.058), (0.690, 0.048, 0.052)], HOOD, r, 9, x - s * 0.006, 0.007, 3 + s)
        # the arms of the figure sit wide: the shoulder reaches over to them
        bev.blob("Round", (0.066, 0.064, 0.066), (x, 0.900, 0), [m("pl_hood")], r, seed=6 + s, jit=0.03, subdiv=1)
        seg("Shoulder", (s * 0.120, 0.930, 0), (x, 0.914, 0), 0.090, 0.084, m("pl_hood"), r, 0.020)

    def lower(r, s):
        x = s * 0.329
        # sleeves far too long
        folds("Sleeve", [(0.720, 0.048, 0.052), (0.640, 0.062, 0.066), (0.560, 0.074, 0.078), (0.525, 0.068, 0.072)], HOOD, r, 9, x, 0.008, 13 + s)

    def thigh(r, s):
        folds("Thigh", [(0.555, 0.066, 0.072), (0.430, 0.062, 0.068), (0.290, 0.050, 0.054)], PANTS, r, 9, s * 0.12, 0.006, 23 + s)

    def shin(r, s):
        x = s * 0.12
        folds("Shin", [(0.325, 0.052, 0.056), (0.230, 0.056, 0.060), (0.165, 0.050, 0.054)], PANTS, r, 9, x, 0.006, 33 + s)
        for i in range(3):
            ring("Sock", 0.046, 0.010, (x, 0.150 - i * 0.020, 0), m("pl_white" if i % 2 else "pl_red_d"), r, 'y', 9, 4)
        tube("SockLeg", [(0.170, 0.043, 0.046), (0.085, 0.042, 0.046)], "pl_sock", r, 8, x)

    def skull(r):
        # a head for somebody bigger, so the camera sees who it is
        knitted(r, 0.016)
        slits(r, grow=0.016)
        box("Nose", (0.036, 0.040, 0.030), (0, 1.094, 0.176), m("pl_knit"), r, 0.012)
        for i, (a, b) in enumerate((((-0.036, 1.046, 0.166), (0.036, 1.046, 0.166)), ((-0.030, 1.034, 0.164), (-0.018, 1.058, 0.168)), ((-0.002, 1.032, 0.167), (0.008, 1.058, 0.170)), ((0.024, 1.034, 0.164), (0.034, 1.056, 0.166)))):
            seg("Stitch", a, b, 0.008, 0.008, m("pl_cloth"), r)
        cyl("Stalk", 0.030, 0.046, (0, 1.288, -0.012), m("pl_knit_l"), r, 7)
        bev.blob("Bobble", (0.088, 0.096, 0.088), (0, 1.366, -0.014), [m("pl_red_d"), m("pl_red"), m("pl_red")], r, seed=4, jit=0.10, subdiv=2)
        cloth("Collar", [(1.000, 0.112, 0.110), (0.950, 0.138, 0.122)], ("pl_hood_l", "pl_hood_d"), r, n=11, thick=0.018)

    return limbs(root, [("Pelvis", hips), ("Spine", belly), ("Chest", ribs), ("Head", skull)] +
                 sides(("Arm", upper), ("Elbow", lower), ("Hand", lambda r, s: hand(r, s, 0.86)), ("Leg", thigh), ("Knee", shin), ("Foot", foot), ("Toe", toe)))


# ---------------------------------------------------------------- the plaza

def Hydrant():
    """As tall as his hip, so that it can be seen and hit from anywhere on the plaza. The mouth looks to +z."""
    r = lp.empty("Hydrant")
    cyl("Foot", 0.300, 0.060, (0, 0.030, 0), m("pl_hyd_d"), r, 12, 0.270, bevel=0.010)
    for i in range(6):
        a = math.radians(60 * i + 15)
        cyl("Bolt", 0.026, 0.034, (0.235 * math.sin(a), 0.070, 0.235 * math.cos(a)), m("pl_metal"), r, 6)
    tube("Barrel", [(0.860, 0.176, 0.176), (0.780, 0.190, 0.190), (0.300, 0.178, 0.178), (0.110, 0.200, 0.200), (0.050, 0.215, 0.215)], "pl_hyd", r, 12)
    for y, k in ((0.800, 0.190), (0.330, 0.190), (0.120, 0.209)):
        ring("Band", k, 0.018, (0, y, 0), m("pl_hyd_l"), r, 'y', 12, 5)
    tube("Dome", [(1.090, 0.030, 0.030), (1.060, 0.105, 0.105), (0.980, 0.172, 0.172), (0.850, 0.188, 0.188)], "pl_hyd", r, 12)
    ring("DomeEdge", 0.196, 0.020, (0, 0.892, 0), m("pl_white"), r, 'y', 12, 5)
    cyl("Nut", 0.042, 0.080, (0, 1.110, 0), m("pl_metal"), r, 5)
    for sx in (-1, 1):
        cyl("Arm", 0.082, 0.110, (sx * 0.215, 0.620, 0), m("pl_hyd_d"), r, 9, rot=SIDE)
        cyl("ArmCap", 0.098, 0.050, (sx * 0.280, 0.620, 0), m("pl_white"), r, 8, bevel=0.008, rot=SIDE)
        cyl("ArmNut", 0.034, 0.040, (sx * 0.318, 0.620, 0), m("pl_metal"), r, 5, rot=SIDE)
    cyl("Mouth", 0.110, 0.130, (0, 0.600, 0.225), m("pl_hyd_d"), r, 10, rot=FWD)
    cyl("MouthRim", 0.122, 0.026, (0, 0.600, 0.282), m("pl_metal"), r, 10, rot=FWD)
    cyl("Dark", 0.092, 0.012, (0, 0.600, 0.2945), m("pl_eye"), r, 10, rot=FWD)
    # what it is for: a white drop on it
    bev.blob("Drop", (0.050, 0.058, 0.018), (0, 0.440, 0.180), [m("pl_white")], r, seed=1, jit=0.0, subdiv=1)
    return r


def Hydrant_Cap():
    """Sits on the mouth, origin = where it sits. It flies off."""
    r = lp.empty("Hydrant_Cap")
    cyl("Cap", 0.126, 0.060, (0, 0, 0.030), m("pl_white"), r, 10, bevel=0.010, rot=FWD)
    cyl("CapNut", 0.042, 0.050, (0, 0, 0.080), m("pl_metal"), r, 5, rot=FWD)
    return r


CAR = 2.10          # half its length


def wheel(r):
    cyl("Tire", 0.340, 0.240, (0, 0, 0), m("pl_tire"), r, 14, bevel=0.030, rot=SIDE)
    for sx in (-1, 1):
        cyl("Rim", 0.205, 0.022, (sx * 0.116, 0, 0), m("pl_metal_d"), r, 10, rot=SIDE)
        for i in range(5):
            a = math.radians(72 * i)
            seg("Spoke", (sx * 0.133, 0.044 * math.cos(a), 0.044 * math.sin(a)), (sx * 0.133, 0.185 * math.cos(a), 0.185 * math.sin(a)), 0.018, 0.044 + 0.0045 * i, m("pl_chrome"), r)
        cyl("Hub", 0.050, 0.070, (sx * 0.138, 0, 0), m("pl_chrome"), r, 7, rot=SIDE)


def GetawayCar():
    """A long low coupe from better days, painted black with a brush, a sack on the roof and soot on everything."""
    r = lp.empty("GetawayCar")
    b = lp.empty("Body", (0, 0, 0), r)
    side = [(-2.06, 0.46), (-2.02, 0.30), (-1.78, 0.26), (-1.74, 0.42), (-1.60, 0.62), (-1.24, 0.70), (-0.92, 0.60), (-0.80, 0.42), (-0.76, 0.26), (0.72, 0.26), (0.76, 0.42), (0.90, 0.60), (1.24, 0.70), (1.58, 0.62), (1.70, 0.42), (1.74, 0.26),
            (2.02, 0.30), (2.10, 0.44), (2.06, 0.66), (1.90, 0.76), (0.62, 0.90), (-0.86, 0.96), (-1.96, 0.92), (-2.10, 0.80)]
    prism("Hull", side, (0.86, 0.80, 0.26, 0.96), (0, 0, 0), m("pl_car"), b, 0.045)
    box("Under", (1.30, 0.30, 3.90), (0, 0.42, 0), m("pl_car_d"), b, 0.02)
    # the cabin far back, a flat windscreen, a tail that falls away
    prism("Cabin", [(0.56, 0.86), (0.02, 1.27), (-0.82, 1.30), (-1.62, 0.92)], (0.76, 0.56, 0.86, 1.30), (0, 0, 0), m("pl_car"), b, 0.040)
    prism("Screen", [(0.470, 0.915), (0.028, 1.250), (0.060, 1.266), (0.515, 0.925)], (0.690, 0.530, 0.900, 1.262), (0, 0, 0), m("pl_window"), b, 0.004)
    prism("Rear", [(-0.840, 1.280), (-1.455, 0.985), (-1.485, 1.012), (-0.865, 1.306)], (0.610, 0.500, 0.980, 1.308), (0, 0, 0), m("pl_window"), b, 0.004)
    for sx in (-1, 1):
        # side windows lean with the cabin
        prism("Window", [(0.300, -0.130), (0.010, 0.110), (-0.380, 0.135), (-0.380, -0.125)], 0.012, (sx * 0.664, 1.080, 0), m("pl_window"), b, 0.004, rot=(0, 0, sx * 24.5))
        # arches over the wheels
        for z in (1.24, -1.26):
            pipe("Arch", [(sx * 0.844, 0.300, z - 0.455), (sx * 0.852, 0.560, z - 0.360), (sx * 0.854, 0.715, z - 0.130), (sx * 0.854, 0.715, z + 0.130), (sx * 0.852, 0.560, z + 0.360), (sx * 0.844, 0.300, z + 0.455)], 0.038, m("pl_car_l"), b, 5)
        seg("Sill", (sx * 0.860, 0.300, -0.760), (sx * 0.860, 0.300, 0.720), 0.070, 0.080, m("pl_car_l"), b, 0.014)
        seg("Line", (sx * 0.822, 0.740, -1.900), (sx * 0.825, 0.700, 1.900), 0.024, 0.030, m("pl_edge"), b)
        box("Handle", (0.030, 0.026, 0.130), (sx * 0.816, 0.815, -0.300), m("pl_chrome"), b, 0.006)
        cyl("Lamp", 0.100, 0.060, (sx * 0.600, 0.620, 2.075), m("pl_chrome"), b, 10, rot=FWD)
        cyl("Light", 0.078, 0.024, (sx * 0.600, 0.620, 2.110), m("core"), b, 10, rot=FWD)
        box("Tail", (0.300, 0.080, 0.040), (sx * 0.560, 0.780, -2.090), m("alarm"), b, 0.008)
        cyl("Exhaust", 0.060, 0.240, (sx * 0.520, 0.300, -2.080), m("pl_chrome"), b, 8, rot=FWD)
        cyl("ExhaustFire", 0.046, 0.020, (sx * 0.520, 0.300, -2.202), m("ember"), b, 8, rot=FWD)
        seg("Mirror", (sx * 0.760, 0.900, 0.440), (sx * 0.900, 0.950, 0.400), 0.040, 0.090, m("pl_car_l"), b, 0.010)
    # a ram out of a barrier: that is how he got through the first time
    box("Grille", (0.820, 0.150, 0.040), (0, 0.600, 2.080), m("pl_car_d"), b, 0.008)
    for i in range(5):
        box("Bar", (0.026, 0.162, 0.030), (-0.320 + 0.160 * i, 0.600, 2.098), m("pl_chrome"), b, 0.004)
    seg("Ram", (-0.800, 0.420, 2.170), (0.800, 0.420, 2.170), 0.130, 0.110, m("pl_white"), b, 0.014)
    for i in range(4):
        prism("RamStripe", [(-0.062, -0.0585), (0.062, -0.0585), (0.062, 0.0585), (-0.062, 0.0585)], 0.085, (-0.590 + 0.394 * i, 0.420, 2.170), m("pl_tail"), b, 0.002)
    for sx in (-1, 1):
        seg("RamArm", (sx * 0.480, 0.400, 1.900), (sx * 0.480, 0.420, 2.130), 0.080, 0.080, m("pl_metal_d"), b, 0.008)
    box("Bumper", (1.560, 0.110, 0.090), (0, 0.440, -2.090), m("pl_chrome"), b, 0.020)
    box("Plate", (0.360, 0.100, 0.020), (0, 0.600, -2.084), m("pl_white"), b, 0.004)
    # the engine breathes fire through the bonnet
    prism("Scoop", [(1.420, 0.800), (0.900, 0.840), (0.900, 0.985), (1.330, 0.930)], 0.200, (0, 0, 0), m("pl_car_l"), b, 0.018)
    box("ScoopFire", (0.300, 0.052, 0.030), (0, 0.884, 1.366), m("ember"), b, 0.004, rot=(-24, 0, 0))
    # part of the luggage
    bev.blob("RoofSack", (0.300, 0.190, 0.340), (0.080, 1.440, -0.420), [m("pl_sack_d"), m("pl_sack"), m("pl_sack_l")], b, seed=5, jit=0.10, subdiv=2)
    for z in (-0.600, -0.250):
        pipe("RoofRope", [(-0.560, 1.275, z), (-0.180, 1.485, z), (0.080, 1.608, z), (0.340, 1.500, z), (0.565, 1.265, z)], 0.016, m("pl_cloth"), b, 4)
    for name, x, z in (("Wheel_FL", -0.76, 1.24), ("Wheel_FR", 0.76, 1.24), ("Wheel_RL", -0.76, -1.26), ("Wheel_RR", 0.76, -1.26)):
        wheel(lp.empty(name, U(x, 0.340, z), r))
    return r


# ---------------------------------------------------------------- the trophy

def paulingo_mask():
    """The empty mask on a bottle, as he would have hung it up himself."""
    r = lp.empty("paulingo_mask")
    cyl("Stand", 0.150, 0.034, (0, 0.017, 0), m("pl_wood_d"), r, 12, bevel=0.006)
    bottle(r, (0, 0.030, -0.010), 0.86, n=9, rag=False)
    p = lp.empty("Pad", U(0, 0.190 - 0.925, 0), r)
    # the wool sags without a head in it
    knitted(p)
    for sx in (-1, 1):
        box("Hole", (0.092, 0.052, 0.030), (sx * 0.060, 1.126, 0.146), m("pl_edge"), p, 0.014, rot=(0, sx * 20, sx * 8))
        box("Dark", (0.070, 0.032, 0.035), (sx * 0.0615, 1.125, 0.1545), m("pl_eye"), p, 0.008, rot=(0, sx * 20, sx * 8))
    pipe("Mouth", [(-0.044, 1.040, 0.147), (-0.016, 1.034, 0.160), (0.020, 1.038, 0.160), (0.048, 1.048, 0.145)], 0.006, m("pl_edge"), p, 4)
    for i, (x, y, z) in enumerate(((0.104, 1.200, 0.098), (-0.126, 1.066, 0.092))):
        bev.blob("Burn", (0.024, 0.020, 0.018), (x, y, z), [m("ember")], p, seed=i, jit=0.2, subdiv=1)
    return r


DRESSED = [Paulingo_Body, Paulingo_Mask, Paulingo_Face, Paulingo_HoodUp, Paulingo_HoodDown, Paulingo_Burnt, Matchstick_Body]
MODELS = DRESSED + [Acc_PaulingoBottle, Acc_PaulingoSack, Acc_PaulingoSackHeld, Acc_PaulingoCanister, Acc_PaulingoShotgun, Acc_PaulingoCrate, Acc_PaulingoSmoke, Hydrant, Hydrant_Cap, GetawayCar, paulingo_mask]
# Mac and Windows take paulingo_mask.fbx and Paulingo_Mask.fbx for the same file
FILES = dict(paulingo_mask="Trophy_PaulingoMask")
BUDGET = dict(Paulingo_Body=7400, Paulingo_Mask=2000, Paulingo_Face=1300, Paulingo_HoodUp=1000, Paulingo_HoodDown=500, Paulingo_Burnt=1300, Matchstick_Body=6200, Acc_PaulingoBottle=420, Acc_PaulingoSack=1000,
              Acc_PaulingoSackHeld=900, Acc_PaulingoCanister=600, Acc_PaulingoShotgun=700, Acc_PaulingoCrate=3400, Acc_PaulingoSmoke=260, Hydrant=1700, Hydrant_Cap=200, GetawayCar=5200, paulingo_mask=2100)


def build(fn):
    root = fn()
    if fn in DRESSED:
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
    for g in [c for c in root.children if c.type == 'EMPTY' and c.children]:
        gear.join(g)
    return root


def stage():
    bpy.ops.mesh.primitive_plane_add(size=80)
    # the plaza is bright
    bpy.context.active_object.data.materials.append(lp.mat("Mat_Stage", "#C9BFAA", 1.0))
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
    sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'JPEG'
    sc.render.image_settings.quality = 88
    return sc, cam


def shoot(sc, cam, path, x, z, span, w, h, tilt=16):
    p = math.radians(tilt)
    d = Vector((0, -math.cos(p), math.sin(p)))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', span
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam.location = Vector((x, 0, z)) + d * 30
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def sheet(folder):
    """Three phases and the crew in the rest pose, then the things: only to look at."""
    os.makedirs(folder, exist_ok=True)
    lp.reset()
    chest = Vector((0, 0.8, 0))
    x = 0.0
    looks = [(-25, "1"), (90, "1"), (180, "1"), (-25, "2"), (180, "2"), (-25, "3"), (25, "face"), (-25, "crew"), (120, "crew")]
    for turn, look in looks:
        g = lp.empty("At", (x, 0, 0), None, (0, 0, turn))
        if look == "crew":
            things = [Matchstick_Body()]
            g.scale = (0.72, 0.72, 0.72)
        else:
            things = [Paulingo_Body(), Paulingo_Face() if look == "face" else Paulingo_Mask(), Paulingo_HoodUp() if look == "1" else Paulingo_HoodDown()]
            if look in "12":
                things.append(Acc_PaulingoSack())
                things[-1].location = U(*chest)
            if look == "3":
                things.append(Paulingo_Burnt())
        for t in things:
            t.parent = g
        x += 1.08
    sc, cam = stage()
    shoot(sc, cam, os.path.join(folder, "paulingo_model_1.jpg"), 1.08 * 1.95, 0.72, 5.5, 1600, 560)
    shoot(sc, cam, os.path.join(folder, "paulingo_model_2.jpg"), 1.08 * 6.0, 0.72, 5.5, 1600, 560)

    lp.reset()
    for fn, x, y, turn, k in ((Acc_PaulingoBottle, 0, 0.35, 0, 1.6), (Acc_PaulingoSackHeld, 0.85, 1.0, -90, 1), (Acc_PaulingoCanister, 1.6, 0.6, -60, 1.3), (Acc_PaulingoShotgun, 2.3, 0.6, -70, 1.6), (Acc_PaulingoCrate, 3.15, 0.1, -25, 1.3),
                              (Acc_PaulingoSmoke, 3.9, 0.3, 0, 1.6), (Hydrant, 4.6, 0, -25, 1), (paulingo_mask, 5.4, 0, -20, 1.5), (GetawayCar, 8.2, 0, -50, 1), (GetawayCar, 12.4, 0, 130, 1)):
        t = fn()
        t.location, t.scale = (x, 0, y), (k, k, k)
        t.rotation_euler = (0, 0, math.radians(turn))
    cap = Hydrant_Cap()
    cap.location = (4.42, -0.42, 0.60)
    cap.rotation_euler = (0, 0, math.radians(-25))
    sc, cam = stage()
    shoot(sc, cam, os.path.join(folder, "paulingo_things_1.jpg"), 2.7, 0.55, 6.4, 1600, 420, 24)
    shoot(sc, cam, os.path.join(folder, "paulingo_things_2.jpg"), 10.3, 0.55, 8.8, 1600, 560, 30)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    only = next((a[5:].split(",") for a in argv if a.startswith("only=")), None)
    out = next((a[4:] for a in argv if a.startswith("out=")), os.path.join(gear.ROOT, "docs", "devlog", "checkpoint"))
    chosen = [f for f in MODELS if not only or f.__name__ in only]
    bad = 0
    if "check" in argv:
        for fn in chosen:
            lp.reset()
            root = fn()
            bpy.context.view_layer.update()
            parts = [o for o in root.children_recursive if o.type == 'MESH']
            found, loose = coplanar(parts), floating(parts)
            bad += len(found)
            print("COPLANAR", fn.__name__, len(found), found[:60], "FLOATING", loose)
    if "export" in argv:
        os.makedirs(ENEMIES, exist_ok=True)
        for fn in chosen:
            lp.reset()
            root = build(fn)
            t = contract.tris(root)
            print("OK  " if t <= BUDGET[fn.__name__] else "OVER", fn.__name__, t, "triangles", contract.measure(root)["size"])
            lp.export_fbx(os.path.join(ENEMIES, FILES.get(fn.__name__, fn.__name__) + ".fbx"), [root])
    if "icon" in argv:
        # into the folder of all icons: EconomyContent finds it by the id of the item
        gear.build = build
        gear.icon(paulingo_mask)
    if "sheet" in argv:
        sheet(out)
    print("paulingo done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
