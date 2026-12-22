"""The Poacher of Blackpine Forest (Elias Kray): body, fur hat, long rifle, lamp, bear trap and his trophy. Headless:

    blender -b --factory-startup --python tools/blender/poacher/make_poacher.py -- [export] [check] [icon]

Same style, helpers and export as the Reaper (../reaper/make_reaper.py). Unity axes (x right, y up, z front).
Poacher_Body      his own body in the rest pose of Character.fbx with the pack and the antlers, one empty per bone
                  ("Pivot_LegL"), put on by Scripts/Enemies/Forest/PoacherOutfit.cs. The snowshoes hang on the toes.
Acc_PoacherHat    origin = centre of the footprint, "Attach" = head bone
Acc_PoacherRifle  grip in the origin, barrel along +z, like a weapon, "MuzzlePoint" at the tip
Acc_PoacherLamp   hook in the origin, hangs down along -y. "Mesh" is the metal, "glow_lamp" the glass, "Light" the flame
Acc_PoacherTrap   the ring of its chain in the origin, a folded bear trap hangs down along -y
poacher_whistle   the trophy, with its icon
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
import make_reaper as rp  # noqa: E402  (cloth, tube, pivots, the heads of the bones)
from make_industrial_gear import FWD, SIDE, U, box, cyl, lp, m, pipe, prism, ring, seg  # noqa: E402
from make_reaper import HEADS, cloth, tube  # noqa: E402
from kit2 import bev, contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Forest", "Enemies")
# dark warm furs against the snow, the green of his old uniform under them, one red scarf
gear.PAL.update(po_fur="#5E4736", po_fur_d="#38291F", po_fur_l="#80644A", po_wolf="#8B8278", po_wolf_d="#5C554E", po_wolf_l="#B9B0A2", po_cream="#D6CBB4",
                po_green="#3F5A48", po_green_d="#293C31", po_red="#A5382F", po_red_d="#6E2420", po_skin="#C39A7E", po_skin_d="#98755E", po_beard="#C9C5BC",
                po_beard_d="#98948C", po_dark="#15130F", po_bone="#D8D0BA", po_bone_d="#A2977C", po_leather="#6E4630", po_leather_d="#442B1E", po_iron="#3F4448",
                po_iron_l="#7B8388", po_brass="#C2913F", po_brass_l="#E3BD6C", po_wood="#7A4F31", po_wood_d="#4F3320", po_snow="#E3EBF0", po_canvas="#7F7859")
GLOW = "#FFB65A"
FUR = ("po_fur", "po_fur_d")
HEADS.update(ToeL=(-0.12, 0.045, 0.1), ToeR=(0.12, 0.045, 0.1))


def glass():
    mt = lp.mat("glow_lamp", GLOW, 0.35)
    bsdf = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Emission Color'].default_value = lp.hex_color(GLOW)
    bsdf.inputs['Emission Strength'].default_value = 1.0
    return mt


def horn(name, pts, r0, r1, key, parent, sides=5):
    """A bar through the points that gets thinner from r0 to r1: antlers."""
    ps = [Vector(U(*p)) for p in pts]
    n, bm, rings, up = len(ps), bmesh.new(), [], None
    for i, p in enumerate(ps):
        t = (ps[min(i + 1, n - 1)] - ps[max(i - 1, 0)]).normalized()
        up = t.orthogonal().normalized() if up is None else (up - t * up.dot(t)).normalized()
        w, r = t.cross(up), r0 + (r1 - r0) * i / (n - 1)
        rings.append([bm.verts.new(p + (up * math.cos(a) + w * math.sin(a)) * r) for a in (2 * math.pi * k / sides for k in range(sides))])
    for a, b in zip(rings, rings[1:]):
        for k in range(sides):
            j = (k + 1) % sides
            bm.faces.new([a[k], a[j], b[j], b[k]])
    bm.faces.new(rings[0])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, m(key), (0, 0, 0), (0, 0, 0), parent)


def tufts(parent, y, rx, rz, n, key, a0=0.0, a1=360.0, out=0.05, down=0.05, r=0.022, cx=0.0, dz=0.0, seed=3):
    """Single locks of fur that stand off a tier: flat three-sided spikes around an axis."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    for i in range(n):
        a = math.radians(a0 + (a1 - a0) * (i + 0.5 * rnd.random()) / n)
        d, side = Vector((math.sin(a), 0, math.cos(a))), Vector((math.cos(a), 0, -math.sin(a)))
        c = Vector((cx + math.sin(a) * rx, y + rnd.uniform(-0.012, 0.012), math.cos(a) * rz + dz))
        tip = c + d * out * rnd.uniform(0.7, 1.2) - Vector((0, down * rnd.uniform(0.7, 1.3), 0))
        vs = [bm.verts.new(U(*(c + side * r * k - d * 0.012 + Vector((0, h, 0))))) for k, h in ((-1, 0), (1, 0), (0, 0.022))]
        t = bm.verts.new(U(*tip))
        for k in range(3):
            bm.faces.new([vs[k], vs[(k + 1) % 3], t])
        bm.faces.new(vs)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj("Tufts", bm, m(key), (0, 0, 0), (0, 0, 0), parent)


# ---------------------------------------------------------------- the body

def pelvis(r):
    tube("Hips", [(0.625, 0.108, 0.088), (0.56, 0.122, 0.100), (0.49, 0.098, 0.080)], "po_leather_d", r)
    cloth("Skirt", [(0.668, 0.168, 0.146), (0.60, 0.204, 0.178), (0.515, 0.246, 0.214)], FUR, r, 20, 340, 14, tear=0.036, thick=0.018, seed=3)
    cloth("Under", [(0.560, 0.196, 0.168), (0.470, 0.236, 0.204)], ("po_fur_d", "po_fur_d"), r, 26, 334, 13, tear=0.034, thick=0.016, seed=8)
    belt = ring("Belt", 0.174, 0.021, (0, 0.655, 0), m("po_leather"), r, 'y', 12, 4)
    belt.scale = (1, 0.87, 1)
    box("Buckle", (0.070, 0.058, 0.020), (0, 0.655, 0.163), m("po_brass"), r, 0.006)
    # cartridges, a knife
    for i in range(4):
        cyl("Shell", 0.011, 0.056, (0.066 + i * 0.026, 0.660, (0.155, 0.143, 0.129, 0.107)[i]), m("po_brass_l"), r, 5)
    seg("Sheath", (-0.150, 0.640, 0.100), (-0.186, 0.500, 0.122), 0.036, 0.022, m("po_leather"), r, 0.006)
    seg("Knife", (-0.146, 0.655, 0.099), (-0.128, 0.725, 0.088), 0.026, 0.022, m("po_bone"), r, 0.005)


def spine(r):
    # the uniform of a forest ranger, still buttoned
    tube("Waist", [(0.80, 0.160, 0.124), (0.70, 0.142, 0.114), (0.60, 0.146, 0.118)], "po_green", r, 10)
    for i, y in enumerate((0.700, 0.752, 0.800)):
        cyl("Button", 0.0125, 0.014, (0.0, y, 0.118 + i * 0.004), m("po_brass_l"), r, 6, rot=(88, 0, 0))
    cloth("CoatSide", [(0.810, 0.196, 0.160), (0.725, 0.180, 0.152), (0.640, 0.186, 0.158)], FUR, r, 38, 322, 12, thick=0.018, tear=0.02, seed=5)


def chest(r):
    tube("Ribs", [(0.965, 0.120, 0.090), (0.935, 0.220, 0.122), (0.86, 0.222, 0.136), (0.775, 0.166, 0.126)], "po_green", r, 10)
    # three tiers of fur over the shoulders, each a little lighter: the camera looks down on them
    cloth("Mantle3", [(0.900, 0.250, 0.176), (0.835, 0.284, 0.210), (0.765, 0.292, 0.222)], ("po_fur_d", "po_fur_d"), r, 24, 336, 15, tear=0.050, thick=0.018, seed=11)
    cloth("Mantle2", [(0.965, 0.190, 0.158), (0.915, 0.272, 0.206), (0.850, 0.306, 0.232)], FUR, r, 22, 338, 15, tear=0.046, thick=0.018, seed=12)
    cloth("Mantle1", [(1.020, 0.140, 0.136), (0.985, 0.196, 0.176), (0.932, 0.262, 0.214)], ("po_wolf", "po_wolf_d"), r, 20, 340, 14, tear=0.044, thick=0.022, seed=14)
    tufts(r, 0.972, 0.205, 0.180, 11, "po_wolf_l", 32, 328, 0.050, 0.050, 0.026, seed=4)
    # a little snow has stayed on him
    for sx in (-1, 1):
        seg("Shoulder", (sx * 0.165, 0.900, 0), (sx * 0.335, 0.890, 0), 0.100, 0.104, m("po_fur_d"), r)
        bev.blob("Snow", (0.040, 0.010, 0.052), (sx * 0.206, 0.966, -0.050), [m("po_snow")], r, seed=5 + sx, jit=0.10, subdiv=1, rot=(0, 0, sx * -36))
    # the strap of the pack, the ranger's star, the whistle on its cord
    for sx in (-1, 1):
        pipe("Strap", [(sx * 0.100, 1.010, 0.110), (sx * 0.128, 0.930, 0.186), (sx * 0.130, 0.810, 0.170)], 0.013, m("po_leather"), r, 4)
    cyl("Star", 0.034, 0.012, (-0.062, 0.872, 0.142), m("po_brass_l"), r, 5, rot=(84, -12, 0))
    pipe("Cord", [(-0.052, 0.965, 0.128), (0.010, 0.872, 0.158), (0.030, 0.836, 0.156)], 0.0055, m("po_leather_d"), r, 4)
    cyl("Whistle", 0.021, 0.026, (0.032, 0.816, 0.158), m("po_brass_l"), r, 7, rot=SIDE)
    box("Mouth", (0.018, 0.016, 0.042), (0.032, 0.826, 0.186), m("po_brass_l"), r, 0.003)
    pack(r)


def pack(r):
    """A wooden pack frame with everything he found and nobody asked for, and the antlers of the last stag he tracked."""
    for y in (0.715, 0.975):
        box("Pad", (0.200, 0.070, 0.170), (0, y, -0.180), m("po_leather_d"), r, 0.010)
    for sx in (-1, 1):
        seg("Frame", (sx * 0.135, 0.640, -0.236), (sx * 0.110, 1.150, -0.262), 0.026, 0.026, m("po_wood"), r, 0.004)
    for y, w in ((0.66, 0.31), (1.11, 0.27)):
        seg("Rung", (-w / 2, y, -0.238 - 0.05 * (y - 0.64)), (w / 2, y, -0.238 - 0.05 * (y - 0.64)), 0.022, 0.022, m("po_wood_d"), r)
    box("Sack", (0.250, 0.300, 0.150), (0, 0.835, -0.316), m("po_canvas"), r, 0.030, taper=0.90)
    box("Flap", (0.262, 0.070, 0.170), (0, 0.982, -0.314), m("po_leather"), r, 0.022)
    for sx in (-1, 1):
        box("Band", (0.022, 0.196, 0.018), (sx * 0.066, 0.890, -0.396), m("po_leather_d"), r, 0.003, rot=(4, 0, 0))
        box("Clasp", (0.030, 0.026, 0.020), (sx * 0.066, 0.850, -0.402), m("po_brass"), r, 0.003)
    # a rolled blanket, rolled up for whoever he finds
    cyl("Roll", 0.062, 0.360, (0, 1.066, -0.322), m("po_red"), r, 8, rot=SIDE)
    for x in (-0.110, 0.0, 0.110):
        cyl("RollStripe", 0.0645, 0.026, (x, 1.066, -0.322), m("po_cream"), r, 8, rot=SIDE)
    bev.blob("PackSnow", (0.105, 0.018, 0.046), (0.02, 1.128, -0.322), [m("po_snow")], r, seed=9, jit=0.10, subdiv=1)
    # a red mitten and three name tags on a string
    pipe("Line", [(0.128, 0.985, -0.372), (0.156, 0.900, -0.392), (0.150, 0.880, -0.392)], 0.005, m("po_cream"), r, 4)
    box("Mitten", (0.022, 0.074, 0.050), (0.153, 0.846, -0.390), m("po_red"), r, 0.010, rot=(6, 14, 0))
    box("Thumb", (0.018, 0.034, 0.020), (0.153, 0.852, -0.358), m("po_red"), r, 0.005, rot=(-32, 14, 0))
    for i in range(3):
        box("Tag", (0.034, 0.024, 0.008), (-0.046 + i * 0.044, 0.744 - 0.012 * (i % 2), -0.3905), m("po_iron_l"), r, 0, rot=(0, 0, 14 * (i - 1)))
    # the antlers: wide enough to stand out on both sides of the hat, also from above
    seg("Stem", (0, 1.095, -0.262), (0, 1.160, -0.268), 0.040, 0.030, m("po_wood_d"), r)
    box("Skull", (0.120, 0.050, 0.060), (0, 1.166, -0.268), m("po_bone_d"), r, 0.014)
    for sx in (-1, 1):
        beam = [(0.040, 1.170, -0.268), (0.150, 1.262, -0.322), (0.292, 1.372, -0.330), (0.392, 1.500, -0.262), (0.408, 1.632, -0.158)]
        p = lambda q: (sx * q[0], q[1], q[2])
        horn("Beam", [p(q) for q in beam], 0.030, 0.011, "po_bone", r, 6)
        for a, b, c in (((0.128, 1.244, -0.312), (0.158, 1.330, -0.222), (0.160, 1.420, -0.176)), ((0.280, 1.362, -0.330), (0.268, 1.470, -0.368), (0.236, 1.572, -0.360)),
                        ((0.330, 1.420, -0.306), (0.424, 1.440, -0.330), (0.512, 1.500, -0.318)), ((0.388, 1.494, -0.266), (0.470, 1.560, -0.236), (0.524, 1.640, -0.180))):
            horn("Tine", [p(a), p(b), p(c)], 0.019, 0.006, "po_bone", r, 5)
    # the hook for the lamp (PoacherOutfit.Hook, LAMP in render_boss_anim.py)
    pipe("Hook", [(-0.105, 1.110, -0.262), (-0.190, 1.124, -0.268), (-0.236, 1.106, -0.268), (-0.236, 1.086, -0.268)], 0.010, m("po_iron"), r, 4)


def head(r):
    tube("Skull", [(1.225, 0.122, 0.130), (1.16, 0.140, 0.146), (1.09, 0.132, 0.140, 0.004), (1.035, 0.108, 0.116, 0.010), (0.995, 0.072, 0.080, 0.018)], "po_skin", r, 10)
    tube("Neck", [(1.02, 0.064, 0.066), (0.945, 0.070, 0.072)], "po_skin_d", r, 8)
    for sx in (-1, 1):
        box("Socket", (0.066, 0.044, 0.034), (sx * 0.053, 1.108, 0.128), m("po_dark"), r, 0.010, rot=(0, sx * 18, 0))
        # the outer ends hang: tired, not angry
        box("Brow", (0.082, 0.026, 0.038), (sx * 0.058, 1.147, 0.138), m("po_beard_d"), r, 0.006, rot=(0, sx * 18, sx * -15))
        box("Bag", (0.052, 0.014, 0.024), (sx * 0.055, 1.078, 0.138), m("po_skin_d"), r, 0.004, rot=(0, sx * 18, sx * -8))
        box("Cheek", (0.050, 0.032, 0.036), (sx * 0.078, 1.060, 0.116), m("po_skin"), r, 0.010, rot=(16, sx * 28, 0))
        seg("Moustache", (sx * 0.004, 1.050, 0.160), (sx * 0.084, 1.004, 0.130), 0.036, 0.036, m("po_beard"), r)
    seg("Nose", (0, 1.120, 0.142), (0, 1.066, 0.186), 0.034, 0.032, m("po_skin_d"), r)
    # a big grey beard with ice in it
    cloth("Beard", [(1.096, 0.142, 0.146), (1.020, 0.134, 0.158, 0.010), (0.945, 0.104, 0.136, 0.034), (0.880, 0.054, 0.084, 0.080)], ("po_beard", "po_beard_d"), r, -84, 84, 9, tear=0.036, thick=0.024, seed=6)
    cloth("BeardIn", [(1.040, 0.112, 0.124, 0.010), (0.950, 0.086, 0.110, 0.030), (0.895, 0.052, 0.070, 0.066)], ("po_beard_d", "po_beard_d"), r, -76, 76, 7, tear=0.02, thick=0.02, seed=7)
    for x, y, h in ((-0.040, 0.878, 0.050), (0.022, 0.862, 0.060), (0.056, 0.886, 0.040)):
        cyl("Ice", 0.001, h, (x, y - h / 2 + 0.01, 0.150 - abs(x) * 0.3), m("po_snow"), r, 4, 0.010)
    cloth("Hair", [(1.190, 0.144, 0.150), (1.09, 0.150, 0.156), (0.995, 0.140, 0.146)], ("po_beard_d", "po_beard_d"), r, 88, 272, 9, tear=0.03, thick=0.02, seed=4)
    # the red scarf: somebody's, from the first winter
    cloth("Scarf", [(1.050, 0.150, 0.158), (1.010, 0.184, 0.190), (0.962, 0.176, 0.182)], ("po_red", "po_red_d"), r, 34, 326, 11, thick=0.030)
    seg("ScarfFront", (-0.112, 1.010, 0.150), (0.112, 0.990, 0.150), 0.052, 0.040, m("po_red"), r, 0.010)
    # its end hangs down over the furs, with a fringe
    seg("ScarfEnd", (0.112, 1.000, 0.166), (0.150, 0.800, 0.246), 0.072, 0.020, m("po_red"), r, 0.004)
    seg("ScarfBand", (0.1455, 0.824, 0.2375), (0.1485, 0.808, 0.2435), 0.082, 0.032, m("po_cream"), r)
    for i in range(3):
        seg("Fringe", (0.130 + i * 0.018, 0.806, 0.243), (0.132 + i * 0.019, 0.764, 0.256), 0.012, 0.012, m("po_red_d"), r)


def arm(r, s):
    x = s * 0.31
    tube("Sleeve", [(0.945, 0.042, 0.048), (0.915, 0.076, 0.080), (0.80, 0.066, 0.070), (0.685, 0.056, 0.060)], "po_fur", r, 8, x + s * 0.004)
    cloth("Pelt", [(0.976, 0.030, 0.034), (0.948, 0.084, 0.094), (0.890, 0.108, 0.118)], ("po_wolf", "po_wolf_d"), r, n=9, cx=x + s * 0.004, tear=0.050, thick=0.016, seed=12 + s)
    cloth("Pelt2", [(0.930, 0.070, 0.078), (0.870, 0.098, 0.108), (0.792, 0.116, 0.126)], ("po_fur_l", "po_fur_d"), r, n=9, cx=x + s * 0.004, tear=0.058, thick=0.016, seed=17 + s)


def elbow(r, s):
    x = s * 0.329
    tube("Forearm", [(0.715, 0.054, 0.058), (0.64, 0.056, 0.060), (0.570, 0.048, 0.052)], "po_fur", r, 7, x)
    cloth("Cuff", [(0.640, 0.062, 0.066), (0.600, 0.080, 0.084), (0.548, 0.078, 0.082)], ("po_wolf", "po_wolf_d"), r, n=9, cx=x, tear=0.024, thick=0.016, seed=21 + s)
    ring("Tie", 0.066, 0.008, (x, 0.660, 0), m("po_leather"), r, 'y', 8, 4)


def hand(r, s):
    # mitts with open fingers: the grip (HandHold) is a little in front of and below the wrist, the tool runs along y
    x, z = s * 0.338, 0.04
    seg("Wrist", (s * 0.335, 0.558, 0.006), (x, 0.505, z - 0.012), 0.054, 0.046, m("po_leather"), r)
    box("Palm", (0.054, 0.090, 0.040), (x, 0.494, z - 0.036), m("po_leather"), r, 0.010)
    for i in range(4):
        cyl("Finger", 0.043 - 0.002 * abs(i - 1), 0.019, (x, 0.4615 + i * 0.0215, z), m("po_leather" if i % 2 else "po_skin"), r, 7, rot_y=11 * i)
    seg("Thumb", (x - s * 0.030, 0.532, z - 0.03), (x - s * 0.036, 0.520, z + 0.034), 0.020, 0.020, m("po_leather"), r)


def leg(r, s):
    x = s * 0.12
    tube("Thigh", [(0.545, 0.064, 0.066), (0.40, 0.060, 0.062), (0.295, 0.050, 0.052)], "po_green_d", r, 7, x)
    # half of the long coat goes with each leg
    cloth("Tail", [(0.565, 0.104, 0.138), (0.43, 0.134, 0.168), (0.300, 0.146, 0.184)], FUR, r, 30, 204, 8, cx=x, tear=0.040, thick=0.018, seed=31 + s, flip=s < 0)


def knee(r, s):
    x = s * 0.12
    tube("Shin", [(0.325, 0.056, 0.058), (0.20, 0.052, 0.056), (0.10, 0.058, 0.062)], "po_green_d", r, 7, x)
    # gaiters of fur, laced
    cloth("Gaiter", [(0.262, 0.066, 0.070), (0.215, 0.082, 0.088), (0.110, 0.088, 0.096)], ("po_wolf", "po_wolf_d"), r, n=9, cx=x, tear=0.020, thick=0.014, seed=51 + s)
    for i, y in enumerate((0.200, 0.158)):
        ring("Lace", 0.088 + 0.003 * i, 0.007, (x, y, 0.002), m("po_leather_d"), r, 'y', 9, 4)
    cloth("Hem", [(0.350, 0.122, 0.156), (0.245, 0.144, 0.180), (0.165, 0.150, 0.188)], ("po_fur_d", "po_fur_d"), r, 56, 196, 8, cx=x, tear=0.044, thick=0.016, seed=41 + s, flip=s < 0)


def toe(r, s):
    """The snowshoe: tied to the toes, so its tail drags while the heel lifts. Not longer than the step."""
    x, y = s * 0.12, 0.012
    half = [(0.030, -0.250), (0.060, -0.140), (0.098, 0.010), (0.104, 0.130), (0.082, 0.236), (0.036, 0.292)]
    rim = half + [(-a, b) for a, b in reversed(half)]
    pipe("Rim", [(x + a, y + (0.022 if b > 0.2 else 0.0) + max(0, b - 0.25) * 0.4, b) for a, b in rim], 0.0145, m("po_wood"), r, 5, True)
    bm = bmesh.new()
    lay = lambda h: [bm.verts.new(U(x + a * 0.96, h + (0.018 if b > 0.2 else 0.0), b * 0.985)) for a, b in rim]
    top, low = lay(y + 0.001), lay(y - 0.006)
    n = len(rim)
    for i in range(n // 2 - 1):
        for q in (top, low):
            bm.faces.new([q[i], q[i + 1], q[n - 2 - i], q[n - 1 - i]])
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([top[i], top[j], low[j], low[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bev._obj("Web", bm, m("po_cream"), (0, 0, 0), (0, 0, 0), r)
    for b, a in ((-0.140, 0.058), (0.236, 0.080)):
        seg("Bar", (x - a, y + 0.009 + (0.018 if b > 0.2 else 0), b), (x + a, y + 0.009 + (0.018 if b > 0.2 else 0), b), 0.018, 0.026, m("po_wood_d"), r)
    for sx in (-1, 1):
        seg("Net", (x + sx * 0.030, y + 0.0065, -0.225), (x + sx * 0.074, y + 0.0065, -0.030), 0.010, 0.018, m("po_leather"), r)
    seg("Tail", (x, y + 0.001, -0.232), (x, y + 0.001, -0.330), 0.024, 0.023, m("po_wood"), r)
    # the binding over the boot
    pipe("Bind", [(x - 0.086, 0.020, 0.090), (x - 0.074, 0.096, 0.094), (x, 0.124, 0.096), (x + 0.074, 0.096, 0.094), (x + 0.086, 0.020, 0.090)], 0.012, m("po_leather"), r, 4)


def Poacher_Body():
    root = lp.empty("Poacher_Body")
    parts = [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest), ("Head", head)]
    for side, s in (("L", -1), ("R", 1)):
        parts += [(b + side, lambda r, f=f, s=s: f(r, s)) for b, f in (("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee), ("Toe", toe))]
    for bone, fn in parts:
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    return root


# ---------------------------------------------------------------- hat, rifle, lamp, trap

def Acc_PoacherHat():
    """A fur hat with the flaps down, built around the head in the rest pose. The front is turned up and short, so the camera
    sees his eyes."""
    r = lp.empty("Acc_PoacherHat")
    fur, dark = ("po_wolf", "po_wolf_d"), m("po_fur_d")
    tube("Crown", [(1.352, 0.060, 0.066, -0.016), (1.336, 0.122, 0.130, -0.012), (1.270, 0.166, 0.174, -0.006), (1.190, 0.160, 0.168, 0.0)], "po_fur", r, 11)
    cloth("Band", [(1.262, 0.176, 0.184), (1.222, 0.198, 0.206), (1.166, 0.186, 0.194)], fur, r, 40, 320, 13, tear=0.020, thick=0.022, seed=2)
    cloth("Front", [(1.296, 0.186, 0.204, 0.006), (1.240, 0.192, 0.206, 0.002), (1.182, 0.172, 0.178, 0.0)], ("po_wolf_l", "po_wolf"), r, -46, 46, 6, tear=0.004, thick=0.024, seed=3)
    tufts(r, 1.232, 0.186, 0.192, 12, "po_wolf_l", 52, 308, 0.040, 0.046, 0.026, seed=8)
    for sx in (-1, 1):
        # the ear flaps swing out a little
        cloth("Flap", [(1.196, 0.158, 0.120), (1.100, 0.180, 0.112), (1.010, 0.182, 0.090)], fur, r, 58, 122, 4, tear=0.024, thick=0.026, seed=5 + sx, flip=sx < 0)
        pipe("Tie", [(sx * 0.176, 1.020, 0.030), (sx * 0.184, 0.960, 0.050), (sx * 0.172, 0.905, 0.066)], 0.007, m("po_leather"), r, 4)
    cyl("Badge", 0.030, 0.016, (0, 1.246, 0.212), m("po_brass_l"), r, 6, rot=(78, 0, 0))
    cyl("Leaf", 0.014, 0.024, (0, 1.246, 0.213), m("po_green"), r, 5, rot=(78, 0, 0))
    bev.blob("Snow", (0.112, 0.018, 0.112), (-0.012, 1.352, -0.030), [m("po_snow")], r, seed=4, jit=0.08, subdiv=1)
    return r


def Acc_PoacherRifle():
    """As long as he is wide: an old bolt rifle, mended with leather, a red thread at the muzzle."""
    r = lp.empty("Acc_PoacherRifle")
    wood, dark, iron, light = m("po_wood"), m("po_wood_d"), m("po_iron"), m("po_iron_l")
    prism("Stock", [(-0.330, -0.100), (-0.345, 0.030), (-0.200, 0.040), (-0.060, 0.052), (0.040, 0.050), (0.040, -0.006), (-0.040, -0.018), (-0.120, -0.040)], 0.024, (0, 0, 0), wood, r, 0.006)
    prism("Butt", [(-0.358, -0.107), (-0.372, 0.036), (-0.340, 0.036), (-0.326, -0.107)], 0.028, (0, 0, 0), m("po_brass"), r, 0.004)
    prism("Fore", [(0.035, -0.004), (0.035, 0.052), (0.560, 0.056), (0.590, 0.040), (0.545, 0.012)], 0.022, (0, 0, 0), wood, r, 0.006)
    for z in (0.260, 0.520):
        box("Ring", (0.054, 0.068, 0.026), (0, 0.039, z), m("po_brass"), r, 0.005)
    cyl("Barrel", 0.0165, 0.640, (0, 0.062, 0.760), iron, r, 7, 0.0135, rot=FWD)
    cyl("Muzzle", 0.024, 0.052, (0, 0.062, 1.072), light, r, 7, rot=FWD)
    box("Sight", (0.010, 0.034, 0.026), (0, 0.092, 1.030), iron, r)
    box("Breech", (0.046, 0.050, 0.190), (0, 0.066, 0.030), light, r, 0.008)
    seg("Bolt", (0.020, 0.070, -0.030), (0.072, 0.040, -0.044), 0.013, 0.013, light, r)
    cyl("BoltKnob", 0.017, 0.026, (0.078, 0.036, -0.046), iron, r, 6, rot=SIDE)
    # an old brass scope
    cyl("Scope", 0.021, 0.260, (0, 0.126, 0.050), m("po_brass"), r, 8, rot=FWD)
    for z, k in ((-0.086, 0.028), (0.184, 0.031)):
        cyl("ScopeEnd", k, 0.040, (0, 0.126, z), iron, r, 8, rot=FWD)
    for z in (-0.020, 0.110):
        box("Mount", (0.018, 0.040, 0.022), (0, 0.098, z), iron, r)
    pipe("Guard", [(0, 0.000, 0.050), (0, -0.052, 0.040), (0, -0.056, -0.010), (0, -0.024, -0.034)], 0.007, iron, r, 4)
    for i in range(4):
        cyl("Wrap", 0.036, 0.024, (0, 0.028, 0.330 + i * 0.030), m("po_leather" if i % 2 else "po_leather_d"), r, 6, rot=(90, 0, 14 * i))
    pipe("Sling", [(0, -0.070, -0.250), (0.006, -0.120, -0.120), (0.008, -0.122, 0.180), (0, 0.012, 0.500)], 0.010, m("po_leather"), r, 4)
    # a strip of the same red as the scarf
    ring("Knot", 0.024, 0.009, (0, 0.062, 0.985), m("po_red"), r, 'z', 7, 4)
    for x, y, z in ((0.030, -0.050, 0.955), (-0.012, -0.074, 0.975)):
        seg("Ribbon", (0, 0.045, 0.984), (x, y, z), 0.026, 0.006, m("po_red"), r)
    lp.empty("MuzzlePoint", U(0, 0.062, 1.105), r)
    return r


def Acc_PoacherLamp():
    r = lp.empty("Acc_PoacherLamp")
    iron, brass = m("po_iron"), m("po_brass")
    ring("Bail", 0.030, 0.006, (0, -0.026, 0), iron, r, 'z', 7, 4)
    cyl("Cap", 0.058, 0.040, (0, -0.072, 0), brass, r, 6, 0.018)
    cyl("Rim", 0.064, 0.014, (0, -0.096, 0), iron, r, 6)
    cyl("Base", 0.064, 0.030, (0, -0.214, 0), brass, r, 6)
    for i in range(3):
        a = math.radians(30 + 120 * i)
        seg("Post", (0.056 * math.sin(a), -0.100, 0.056 * math.cos(a)), (0.056 * math.sin(a), -0.204, 0.056 * math.cos(a)), 0.009, 0.009, iron, r)
    g = lp.empty("Pane_lamp", (0, 0, 0), r)
    cyl("Glass", 0.048, 0.104, (0, -0.151, 0), glass(), g, 6)
    lp.empty("Light", U(0, -0.150, 0), r)
    return r


def _jaw(r, s, k, open_, y, teeth=5):
    """One half of the trap, its hinge along x at y."""
    pts = []
    for i in range(7):
        a = math.pi * i / 6
        out = math.sin(a) * 0.150 * k
        pts.append((math.cos(a) * 0.150 * k, y + out * math.sin(open_), s * out * math.cos(open_)))
    pipe("Jaw", pts, 0.0105 * k, m("po_iron_l"), r, 4)
    for i in range(teeth):
        a = math.pi * (i + 1) / (teeth + 1)
        out = math.sin(a) * 0.150 * k
        c = (math.cos(a) * 0.150 * k, y + out * math.sin(open_), s * out * math.cos(open_))
        tip = (c[0] * 0.92, c[1] + 0.040 * k * math.cos(open_), c[2] - s * 0.040 * k * math.sin(open_))
        if s < 0:
            c, tip = (c[0] + 0.007 * k, *c[1:]), (tip[0] + 0.007 * k, *tip[1:])
        seg("Tooth", c, tip, 0.012 * k, 0.012 * k, m("po_iron"), r)


def Acc_PoacherTrap():
    r = lp.empty("Acc_PoacherTrap")
    ring("Ring", 0.024, 0.006, (0, -0.016, 0), m("po_iron_l"), r, 'z', 6, 4)
    for i in range(4):
        box("Link", (0.020 if i % 2 else 0.008, 0.036, 0.008 if i % 2 else 0.020), (0, -0.052 - 0.028 * i, 0), m("po_iron"), r)
    p = lp.empty("Pad", (0, 0, 0), r)
    # closed, the teeth in each other
    _jaw(p, 1, 0.92, math.radians(76), 0.0)
    _jaw(p, -1, 0.92, math.radians(76), 0.0)
    seg("Spring", (-0.190, 0.0, 0), (0.190, 0.0, 0), 0.036, 0.018, m("po_iron"), p)
    cyl("Plate", 0.034, 0.012, (0, 0.012, 0), m("po_red"), p, 6)
    p.rotation_euler = bev.conv((180, 0, 0))
    p.location = U(0, -0.150, 0)
    return r


def poacher_whistle():
    """The trophy: his brass whistle on its cord, with the tag of the first one he found."""
    r = lp.empty("poacher_whistle")
    brass, light, dark = m("po_brass"), m("po_brass_l"), m("po_dark")
    cyl("Drum", 0.090, 0.088, (0, 0.092, 0), brass, r, 12, bevel=0.012, rot=SIDE)
    for sx in (-1, 1):
        cyl("Side", 0.074, 0.012, (sx * 0.0455, 0.092, 0), light, r, 12, rot=SIDE)
        cyl("Mark", 0.026, 0.010, (sx * 0.0535, 0.092, 0), m("po_red"), r, 5, rot=SIDE)
    prism("Mouthpiece", [(0.020, 0.126), (0.020, 0.182), (0.222, 0.176), (0.222, 0.136)], 0.036, (0, 0, 0), brass, r, 0.008)
    box("Lip", (0.092, 0.052, 0.022), (0, 0.156, 0.214), light, r, 0.006)
    box("Slot", (0.058, 0.018, 0.034), (0, 0.1755, 0.052), dark, r)
    ring("Eye", 0.026, 0.008, (0, 0.110, -0.106), light, r, 'x', 8, 4)
    # the cord lies round it
    pipe("Cord", [(0, 0.092, -0.124), (0.060, 0.030, -0.170), (0.150, 0.012, -0.110), (0.176, 0.012, 0.030), (0.110, 0.012, 0.150), (-0.040, 0.012, 0.176), (-0.158, 0.012, 0.100), (-0.176, 0.014, 0.056)], 0.0105, m("po_leather"), r, 5)
    box("Tag", (0.086, 0.012, 0.056), (-0.170, 0.014, 0.036), m("po_iron_l"), r, 0.003, rot=(0, 24, 0))
    cyl("TagHole", 0.009, 0.016, (-0.158, 0.0145, 0.062), dark, r, 5)
    return r


def split_glass(root):
    """The metal becomes one mesh "Mesh", the glass one mesh "glow_lamp", both straight under the root."""
    bpy.context.view_layer.update()
    g = next(c for c in root.children if c.name.startswith("Pane_"))
    gear.join(g)
    pane = g.children[0]
    pane.parent = None
    pane.name = pane.data.name = "glow_lamp"
    bpy.data.objects.remove(g, do_unlink=True)
    gear.join(root)
    pane.parent = root


MODELS = [Poacher_Body, Acc_PoacherHat, Acc_PoacherRifle, Acc_PoacherLamp, Acc_PoacherTrap, poacher_whistle]
BUDGET = dict(Poacher_Body=7100, Acc_PoacherHat=800, Acc_PoacherRifle=1000, Acc_PoacherLamp=350, Acc_PoacherTrap=700, poacher_whistle=800)


def build(fn):
    root = fn()
    if fn is Poacher_Body:
        rp.pivots(root)
        return root
    for g in [c for c in root.children if c.name.startswith("Pad")]:
        bpy.context.view_layer.update()
        for o in list(g.children):
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
        bpy.data.objects.remove(g, do_unlink=True)
    if fn is Acc_PoacherLamp:
        split_glass(root)
        return root
    gear.join(root)
    mesh = next(o for o in root.children if o.type == 'MESH')
    low = min(v.co.z for v in mesh.data.vertices)
    if fn is Acc_PoacherHat:
        mesh.data.transform(Matrix.Translation((0, 0, -low)))
        lp.empty("Attach", U(0, HEADS["Head"][1] - low, 0), root)
    if fn is poacher_whistle:
        mesh.data.transform(Matrix.Translation((0, 0, -low)))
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
            lp.export_fbx(os.path.join(ENEMIES, fn.__name__ + ".fbx"), [root])
    if "icon" in argv:
        # into the folder of all icons: EconomyContent finds it by the id of the item
        gear.build = build
        gear.icon(poacher_whistle)
    print("poacher done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
