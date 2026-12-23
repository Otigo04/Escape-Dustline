"""The Dschungelmungel, the boss of Rust Harbor, Captain Peanut, Old Gertrude, and everything that grows in his grove. Headless:

    blender -b --factory-startup --python tools/blender/dschungelmungel/make_dschungelmungel.py -- [export] [check] [icon] [sheet] [only=A,B] [out=folder]

Same style, helpers and export as Paulingo (../paulingo/make_paulingo.py). Unity axes (x right, y up, z front). Models with one
empty per bone ("Pivot_LegL") are put on by Scripts/Enemies/Harbor/MungelOutfit.cs:
Mungel_Body           striped shirt, apron, torn trousers, rope belt with cleaver and coconuts, moss on the shoulders, bare feet
Mungel_Head           a kind, tired cook with what is left of his hat, and the mane of palm leaves. Always there, the mask is over it
Mungel_Mask, Mungel_MaskCracked   the carved mongoose; from the third phase on split, with green light behind it
Mungel_Buds           first phase: closed buds on his back. Mungel_Vines: second phase, vines round arms and legs, fists of root, open flowers
Mungel_Bloom          third phase: the whole back in flower, and glowing
What he throws has its origin in the middle: Acc_MungelCoconut (also in his hand), Acc_MungelNutGold, Acc_MungelMango; Acc_MungelPeel lies.
What grows stands with its origin on the ground, front +z:
Captain_Peanut        origin between his feet; Anim_WingL/R
Gertrude              Anim_Top (upper jaw, turns round x), Anim_LegL/R (what looks out of her when she has him)
Liana_Post, Mungel_Bush ("Anim_Eyes"), Giant_Vine (12 m, he sits in the leaves at SEAT), Vine_Bulb, Mungel_Root, Grove_BlossomA/B
Trophy_MungelMask     the trophy, with its icon (mungel_mask.png)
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
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "paulingo"))
import make_paulingo as pl  # noqa: E402
from make_paulingo import FWD, SIDE, U, bent, bev, box, cloth, contract, coplanar, cyl, floating, folds, gear, limbs, lp, m, pipe, prism, ring, rp, seg, sides, tube  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Harbor", "Enemies")
# the wet greens, the banana and the hull of the harbor kit (tools/blender/harbor/kit.py), so he belongs to his jungle
gear.PAL.update(mu_skin="#CF9670", mu_skin_d="#A9714F", mu_skin_l="#E2B08B", mu_shirt="#E7DEC8", mu_shirt_d="#B9AF98", mu_stripe="#2F5D7E", mu_stripe_d="#234660",
                mu_pants="#33506B", mu_pants_d="#243A50", mu_pants_l="#4C6D8B", mu_apron="#EFE9DA", mu_apron_d="#BDB39C", mu_stain="#A8633C", mu_rope="#C2A06A", mu_rope_d="#8E7145",
                mu_moss="#6C8B3A", mu_moss_d="#46602A", mu_moss_l="#93B44C", mu_leaf="#4C8C3C", mu_leaf_d="#2C5E2E", mu_leaf_l="#8CBF4A", mu_palm="#7DA33F", mu_palm_d="#4E7431", mu_palm_l="#B5C95A",
                mu_vine="#4F6B2C", mu_vine_d="#36491F", mu_vine_l="#7C9A3E", mu_root="#6E5334", mu_root_d="#4A3622", mu_root_l="#94744B", mu_pink="#E0559A", mu_pink_l="#F6A3C8", mu_pink_d="#A5316C",
                mu_red="#E5463C", mu_red_d="#A92C28", mu_yellow="#F2C53A", mu_yellow_d="#BC8D22", mu_orange="#EE8636", mu_orange_l="#F9B464", mu_violet="#8A5BB8", mu_violet_d="#5B3A85",
                mu_nut="#6A452B", mu_nut_d="#4B2F1D", mu_nut_l="#8F6540", mu_wood="#B07A46", mu_wood_d="#7C5230", mu_wood_l="#D09C62", mu_bone="#EADFC4", mu_steel="#A9B2B6", mu_steel_d="#69747A",
                mu_white="#F4EFE2", mu_eye="#1B1714", mu_hair="#8A8378", mu_tongue="#C93E63", mu_mouth="#7A1E45", mu_mouth_l="#B63A6B", mu_blue="#2F74B8", mu_blue_l="#5FA6DC", mu_navy="#26323F",
                mu_gold="#F3C33B", mu_gold_l="#FBE27F")
gear.GLOW.update(jungle="#8CFF5A", jungle_l="#DCFF9C", eye="#FFD21F", petal="#FF6FB8", sap="#FFB62E")
SEAT = 7.4                                  # where he sits in the vine


# ---------------------------------------------------------------- shapes

def leaf(parent, a, b, w, key, up=(0, 1, 0), sag=0.12, n=4, fold=0.22, rib=None, blunt=0.35):
    """A blade from a to b with a fold in the middle, thin but closed (it is seen from both sides). sag: how far the middle rises
    over the straight line, in shares of the length."""
    a, b, up = Vector(a), Vector(b), Vector(up)
    way = b - a
    length = way.length
    d = way.normalized()
    side = d.cross(up)
    side = side.normalized() if side.length > 1e-3 else d.orthogonal().normalized()
    top = side.cross(d).normalized()
    bm = bmesh.new()
    rings = []
    for i in range(n):
        t = i / n
        c = a + way * t + top * (sag * length * 4 * t * (1 - t))
        k = w * (math.sin(math.pi * min(1.0, t ** 0.75 * 0.98 + 0.06)) * (1 - blunt * 0.2) + 0.10)
        rings.append([bm.verts.new(U(*(c + side * k * 0.5 + top * (fold * k)))), bm.verts.new(U(*(c + top * (0.02 * w)))), bm.verts.new(U(*(c - side * k * 0.5 + top * (fold * k)))), bm.verts.new(U(*(c - top * (0.07 * w))))])
    tip = bm.verts.new(U(*b))
    for i in range(n - 1):
        for k in range(4):
            f = bm.faces.new([rings[i][k], rings[i][(k + 1) % 4], rings[i + 1][(k + 1) % 4], rings[i + 1][k]])
            f.material_index = 0 if k in (0, 3) else 1
    for k in range(4):
        f = bm.faces.new([rings[-1][k], rings[-1][(k + 1) % 4], tip])
        f.material_index = 0 if k in (0, 3) else 1
    bm.faces.new(rings[0])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj("Leaf", bm, [m(key), m(rib or key)], (0, 0, 0), (0, 0, 0), parent)


def basis(normal):
    n = Vector(normal).normalized()
    u = n.orthogonal().normalized()
    return n, u, n.cross(u)


def flower(parent, at, normal, r, keys, core="mu_yellow", petals=6, open_=0.55, n=3, turn=0.0, core_r=0.24, wide=0.62):
    """Petals round a heart. open_: 0 closed bud, 1 flat."""
    p = Vector(at)
    nn, u, v = basis(normal)
    for i in range(petals):
        a = 2 * math.pi * i / petals + turn
        out = u * math.cos(a) + v * math.sin(a)
        way = (out * math.sin(open_ * math.pi / 2) + nn * math.cos(open_ * math.pi / 2)).normalized()
        leaf(parent, p + out * r * 0.10, p + way * r, r * wide, keys[i % len(keys)], up=nn + (u * -math.sin(a) + v * math.cos(a)) * 0.22, sag=0.14, n=n, fold=0.16)
    bev.blob("Heart", (core_r * r,) * 3, tuple(p + nn * (0.16 * r)), [m(core)], parent, seed=3, jit=0.06, subdiv=1)


def bud(parent, at, normal, r, key, sepal="mu_leaf_d"):
    p = Vector(at)
    nn, u, v = basis(normal)
    o = bev.blob("Bud", (r * 0.62, r, r * 0.62), (0, 0, 0), [m(key)], parent, seed=int(r * 1000), jit=0.05, subdiv=1)
    q = Vector((0, 0, 1)).rotation_difference(Vector(U(*nn)))
    o.data.transform(q.to_matrix().to_4x4())
    o.location = U(*(p + nn * r * 0.7))
    for i in range(3):
        a = 2.1 * i + 0.4
        out = u * math.cos(a) + v * math.sin(a)
        leaf(parent, p - nn * r * 0.1 + out * r * 0.3, p + nn * r * 1.1 + out * r * 0.62, r * 0.75, sepal, up=out, sag=0.18, n=2)


def fern(parent, at, normal, r, seed=0, n=5, keys=("mu_leaf", "mu_leaf_l", "mu_leaf_d"), lift=0.75, w=0.26):
    rnd = random.Random(seed)
    p = Vector(at)
    nn, u, v = basis(normal)
    for i in range(n):
        a = 2 * math.pi * (i + rnd.uniform(-0.25, 0.25)) / n
        out = u * math.cos(a) + v * math.sin(a)
        k = r * rnd.uniform(0.75, 1.1)
        leaf(parent, p, p + out * k + nn * k * lift * rnd.uniform(0.4, 0.9), k * w, keys[i % len(keys)], up=nn, sag=0.20, n=3)


def moss(parent, at, radii, seed, jit=0.12, subdiv=2, keys=("mu_moss_d", "mu_moss", "mu_moss_l")):
    return bev.blob("Moss", radii, at, [m(k) for k in keys], parent, seed=seed, jit=jit, subdiv=subdiv)


def coil(parent, cx, y0, y1, r0, r1, turns, thick, key, seed=0, cz=0.0, steps=9, start=0.0):
    """A vine round something upright, thinner at its end."""
    pts, radii = [], []
    count = max(6, int(turns * steps))
    for i in range(count + 1):
        t = i / count
        a = start + 2 * math.pi * turns * t
        r = r0 + (r1 - r0) * t
        pts.append((cx + r * math.sin(a), y0 + (y1 - y0) * t, cz + r * math.cos(a)))
        radii.append(thick * (1 - 0.55 * t))
    return bent("Vine", pts, radii, [key], parent, 5)


def spike(parent, a, b, r, key):
    rp.straw(parent, [(a, b)], r, key)


# rp.straw paints every third stalk in the straw of the Reaper: here they are all alike
gear.PAL["straw_d"] = gear.PAL["mu_bone"]


# ---------------------------------------------------------------- the body

SHIRT = ("mu_shirt", "mu_stripe")


def striped(name, rows, parent, n=16, cx=0.0, keys=SHIRT):
    """Bands of a sailor's shirt: one closed body, the rows change color."""
    bm = bmesh.new()
    rs = []
    for row in rows:
        y, rx, rz = row[:3]
        dz = row[3] if len(row) > 3 else 0.0
        rs.append([bm.verts.new(U(cx + math.sin(a) * rx, y, math.cos(a) * rz + dz)) for a in (2 * math.pi * i / n for i in range(n))])
    for j in range(len(rows) - 1):
        for i in range(n):
            bm.faces.new([rs[j][i], rs[j][(i + 1) % n], rs[j + 1][(i + 1) % n], rs[j + 1][i]]).material_index = j % len(keys)
    bm.faces.new(rs[0])
    bm.faces.new(rs[-1])
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), parent)


PANTS = ("mu_pants_d", "mu_pants", "mu_pants_l")


def pelvis(r):
    folds("Hips", [(0.672, 0.226, 0.190), (0.600, 0.232, 0.196), (0.490, 0.170, 0.140)], PANTS, r, 14, deep=0.008, seed=2)
    # the belt: three turns of a ship's rope, the end hangs down
    for i, y in enumerate((0.640, 0.668, 0.612)):
        o = ring("Rope", 0.244 - 0.004 * i, 0.0175, (0, y, 0), m("mu_rope" if i != 1 else "mu_rope_d"), r, 'y', 16, 5)
        o.scale = (1, 0.86, 1)
    box("Knot", (0.075, 0.075, 0.050), (0.060, 0.640, 0.214), m("mu_rope"), r, 0.018, rot=(0, 16, 20))
    pipe("RopeEnd", [(0.070, 0.620, 0.224), (0.092, 0.560, 0.232), (0.080, 0.500, 0.222)], 0.015, m("mu_rope"), r, 5)
    bev.blob("Tassel", (0.026, 0.036, 0.026), (0.078, 0.478, 0.220), [m("mu_rope_d")], r, seed=2, jit=0.1, subdiv=1)
    # an apron that has seen everything
    cloth("Apron", [(0.632, 0.250, 0.226), (0.540, 0.262, 0.236), (0.430, 0.262, 0.238), (0.345, 0.252, 0.232)], ("mu_apron", "mu_apron_d"), r, -44, 30, 7, tear=0.040, thick=0.014, seed=5)
    for i, (a, y, k) in enumerate(((-26, 0.520, 0.030), (-10, 0.455, 0.022), (8, 0.540, 0.018))):
        q = math.radians(a)
        o = bev.blob("Stain", (k, k * 0.8, 0.008), (0.262 * math.sin(q), y, 0.240 * math.cos(q)), [m("mu_stain")], r, seed=i, jit=0.2, subdiv=1)
        o.rotation_euler = bev.conv((0, a, 0))
    # the cleaver at his right, two coconuts in a net at his left, one behind
    prism("Blade", [(-0.052, 0.330), (0.058, 0.330), (0.058, 0.500), (-0.040, 0.500)], 0.0085, (0.268, 0, 0.030), m("mu_steel"), r, 0.003, rot=(0, 0, -7))
    prism("Edge", [(0.050, 0.328), (0.070, 0.328), (0.070, 0.502), (0.050, 0.502)], 0.0040, (0.268, 0, 0.030), m("mu_white"), r, 0.001, rot=(0, 0, -7))
    cyl("Handle", 0.017, 0.130, (0.258, 0.575, 0.010), m("mu_wood_d"), r, 7, rot=(0, 0, -7))
    ring("Loop", 0.034, 0.009, (0.258, 0.585, 0.010), m("mu_rope_d"), r, 'y', 8, 4)
    for x, y, z, k in ((-0.266, 0.500, 0.050, 0.074), (-0.232, 0.470, -0.112, 0.068), (0.128, 0.500, -0.212, 0.070)):
        nut(r, (x, y, z), k, sub=1)
        pipe("Net", [(x * 0.9, 0.640, z * 0.9), (x * 0.97, y + k * 0.9, z * 0.97), (x + k * 0.72 * (1 if x > 0 else -1), y, z), (x, y - k * 1.04, z)], 0.007, m("mu_rope"), r, 4)


def spine(r):
    # a belly that remembers better menus
    striped("Shirt", [(0.838, 0.232, 0.184, 0.010), (0.805, 0.246, 0.206, 0.018), (0.772, 0.254, 0.222, 0.024), (0.738, 0.254, 0.226, 0.026), (0.704, 0.246, 0.216, 0.022), (0.670, 0.228, 0.194, 0.010), (0.640, 0.200, 0.166, 0.0)], r)


def chest(r):
    striped("Shirt", [(1.004, 0.150, 0.120, -0.010), (0.976, 0.262, 0.166, -0.006), (0.944, 0.296, 0.196, 0.000), (0.910, 0.304, 0.212, 0.004), (0.876, 0.294, 0.214, 0.008), (0.842, 0.268, 0.206, 0.010), (0.806, 0.240, 0.188, 0.010)], r)
    # torn open at the neck: skin, and the scarf of a sailor
    prism("Neckline", [(0.128, 0.990), (0.176, 0.945), (0.214, 0.880), (0.180, 0.872), (0.110, 0.940)], (0.020, 0.088, 0.872, 0.990), (0, 0, 0), m("mu_skin"), r, 0.010)
    cloth("Scarf", [(1.026, 0.150, 0.138, 0.0), (0.985, 0.190, 0.170, 0.004), (0.958, 0.200, 0.186, 0.006)], ("mu_red", "mu_red_d"), r, n=13, tear=0.010, thick=0.018, seed=4)
    box("ScarfKnot", (0.056, 0.050, 0.042), (0.020, 0.944, 0.206), m("mu_red"), r, 0.014, rot=(0, 0, 12))
    leaf(r, (0.012, 0.940, 0.214), (-0.050, 0.838, 0.246), 0.070, "mu_red_d", up=(0, 0, 1), sag=0.04, n=3)
    leaf(r, (0.028, 0.940, 0.214), (0.084, 0.850, 0.242), 0.064, "mu_red", up=(0, 0, 1), sag=0.04, n=3)
    # what grew on him while he was busy watering: a hump of moss over back and shoulders
    moss(r, (0.0, 0.952, -0.150), (0.300, 0.120, 0.150), 11)
    moss(r, (-0.215, 1.005, -0.045), (0.150, 0.072, 0.130), 12)
    moss(r, (0.215, 1.005, -0.045), (0.150, 0.072, 0.130), 13)
    moss(r, (0.060, 0.830, -0.180), (0.190, 0.120, 0.090), 14, subdiv=1)
    fern(r, (-0.250, 1.050, -0.060), (-0.6, 1, -0.2), 0.250, 1, 6)
    fern(r, (0.250, 1.050, -0.060), (0.6, 1, -0.2), 0.250, 2, 6)
    fern(r, (0.110, 0.960, -0.275), (0.3, 0.5, -1), 0.260, 3, 6)
    fern(r, (-0.150, 0.900, -0.260), (-0.4, 0.2, -1), 0.230, 4, 5)
    # two small mushrooms who moved in
    for x, y, z, k in ((0.265, 1.062, 0.045, 1.0), (0.215, 1.066, 0.075, 0.7)):
        cyl("Stalk", 0.012 * k, 0.050 * k, (x, y + 0.014 * k, z), m("mu_bone"), r, 6)
        tube("Cap", [(y + 0.070 * k, 0.008 * k, 0.008 * k, z), (y + 0.056 * k, 0.030 * k, 0.030 * k, z), (y + 0.034 * k, 0.036 * k, 0.036 * k, z)], "mu_orange", r, 7, x)


def arm(r, s):
    x = s * 0.312
    bev.blob("Shoulder", (0.128, 0.112, 0.124), (x + s * 0.006, 0.914, 0), [m("mu_skin_d"), m("mu_skin"), m("mu_skin_l")], r, seed=6 + s, jit=0.03, subdiv=2)
    # what is left of the sleeve
    striped("Sleeve", [(0.990, 0.090, 0.090), (0.960, 0.130, 0.130), (0.928, 0.142, 0.140), (0.896, 0.144, 0.142), (0.866, 0.138, 0.136)], r, 11, x + s * 0.004)
    tube("Upper", [(0.900, 0.112, 0.114), (0.820, 0.114, 0.116, 0.004), (0.750, 0.098, 0.102, 0.004), (0.688, 0.080, 0.084)], "mu_skin", r, 11, x + s * 0.006)
    if s > 0:
        # an anchor, from when he was twenty
        at = x + s * 0.1155
        box("TattooA", (0.010, 0.070, 0.012), (at, 0.806, 0.018), m("mu_stripe"), r, 0.002)
        box("TattooB", (0.0130, 0.012, 0.044), (at, 0.828, 0.018), m("mu_stripe"), r, 0.002)
        box("TattooC", (0.0155, 0.012, 0.060), (at, 0.772, 0.018), m("mu_stripe"), r, 0.002)


def elbow(r, s):
    x = s * 0.329
    tube("Forearm", [(0.734, 0.078, 0.082), (0.690, 0.098, 0.102), (0.630, 0.100, 0.104), (0.565, 0.074, 0.078), (0.540, 0.066, 0.070)], "mu_skin", r, 11, x)
    # a band of bast, wound three times
    for i, y in enumerate((0.596, 0.574, 0.552)):
        ring("Band", 0.088 - 0.006 * i, 0.0125, (x, y, 0), m("mu_rope" if i % 2 else "mu_rope_d"), r, 'y', 10, 4)


def hand(r, s, k=1.42):
    x, z = s * 0.340, 0.030
    box("Palm", (0.066 * k, 0.100, 0.060 * k), (x, 0.492, z - 0.026), m("mu_skin_d"), r, 0.020)
    for i in range(4):
        seg("Finger", (x + s * 0.034 * k, 0.452 + i * 0.027, z - 0.024), (x + s * 0.004 * k, 0.450 + i * 0.027, z + 0.034 * k), 0.0275, 0.036 * k, m("mu_skin" if i % 2 else "mu_skin_l"), r, 0.008)
    seg("Thumb", (x - s * 0.034 * k, 0.540, z - 0.020), (x - s * 0.030 * k, 0.520, z + 0.040 * k), 0.034, 0.036, m("mu_skin_l"), r, 0.010)


def leg(r, s):
    x = s * 0.125
    folds("Thigh", [(0.565, 0.112, 0.118), (0.490, 0.126, 0.132), (0.400, 0.116, 0.122), (0.290, 0.096, 0.100)], PANTS, r, 12, x, 0.009, 31 + s)
    box("Patch", (0.080, 0.086, 0.030), (x + s * 0.026, 0.430, 0.112), m("mu_stain"), r, 0.010, rot=(-4, s * 12, s * 6))


def knee(r, s):
    x = s * 0.125
    # torn off below the knee, at another height on every leg
    low = 0.205 if s > 0 else 0.170
    cloth("Leg", [(0.345, 0.098, 0.102), (0.280, 0.104, 0.108), (low, 0.108, 0.112)], ("mu_pants", "mu_pants_d"), r, n=12, cx=x, tear=0.040, thick=0.014, seed=9 + s)
    tube("Shin", [(0.330, 0.080, 0.084), (0.250, 0.082, 0.090, -0.006), (0.160, 0.064, 0.070, -0.004), (0.085, 0.054, 0.060)], "mu_skin", r, 10, x)


def foot(r, s):
    x = s * 0.128
    prism("Foot", [(-0.090, 0.004), (0.104, 0.004), (0.104, 0.050), (0.050, 0.088), (0.010, 0.120), (-0.060, 0.116), (-0.096, 0.060)], (0.062, 0.048, 0.004, 0.120), (x, 0, 0), m("mu_skin"), r, 0.016)
    prism("Sole", [(-0.096, 0.001), (0.106, 0.001), (0.104, 0.020), (-0.098, 0.024)], 0.0650, (x, 0, 0), m("mu_skin_d"), r, 0.006)
    ring("Anklet", 0.064, 0.0105, (x, 0.112, -0.012), m("mu_rope"), r, 'y', 9, 4)


def toe(r, s):
    x = s * 0.130
    for i, (dx, k, far) in enumerate(((-0.044, 1.35, 0.182), (-0.012, 1.0, 0.180), (0.014, 0.95, 0.172), (0.038, 0.9, 0.162), (0.060, 0.8, 0.148))):
        seg("Toe", (x + s * dx * 0.95, 0.026, 0.088), (x + s * dx * 1.08, 0.022 * k, far), 0.026 * k, 0.034 * k, m("mu_skin" if i % 2 else "mu_skin_l"), r, 0.009)


def Mungel_Body():
    return limbs(lp.empty("Mungel_Body"), [("Pelvis", pelvis), ("Spine", spine), ("Chest", chest)] + sides(("Arm", arm), ("Elbow", elbow), ("Hand", hand), ("Leg", leg), ("Knee", knee), ("Foot", foot), ("Toe", toe)))


# ---------------------------------------------------------------- the head

SKULL = [(1.290, 0.050, 0.054, -0.010), (1.262, 0.108, 0.116, -0.008), (1.215, 0.142, 0.150, -0.004), (1.160, 0.152, 0.160, 0.000), (1.090, 0.150, 0.158, 0.006), (1.035, 0.134, 0.144, 0.012), (0.990, 0.098, 0.104, 0.014)]


def Mungel_Head():
    root = lp.empty("Mungel_Head")
    r = lp.empty("Pivot_Head", (0, 0, 0), root)
    tube("Skull", SKULL, "mu_skin", r, 16)
    tube("Neck", [(1.030, 0.112, 0.112, 0), (0.930, 0.140, 0.124, 0)], "mu_skin_d", r, 11)
    # a tired face that has cooked for thirty people every day
    for sx in (-1, 1):
        box("White", (0.036, 0.020, 0.020), (sx * 0.056, 1.142, 0.1475), m("mu_white"), r, 0.005, rot=(0, sx * 18, 0))
        box("Eye", (0.018, 0.0155, 0.024), (sx * 0.055, 1.1405, 0.1530), m("mu_eye"), r, 0.004, rot=(0, sx * 18, 0))
        box("Lid", (0.044, 0.012, 0.026), (sx * 0.056, 1.1555, 0.1475), m("mu_skin_d"), r, 0.004, rot=(0, sx * 18, sx * -10))
        seg("Brow", (sx * 0.024, 1.186, 0.156), (sx * 0.092, 1.170, 0.130), 0.020, 0.018, m("mu_hair"), r, 0.005)
        box("Bag", (0.040, 0.012, 0.014), (sx * 0.056, 1.121, 0.1500), m("mu_skin_d"), r, 0.004, rot=(0, sx * 18, 0))
        bev.blob("Cheek", (0.034, 0.028, 0.018), (sx * 0.080, 1.092, 0.1360), [m("mu_skin_l")], r, seed=2, jit=0.04, subdiv=1)
        box("Ear", (0.024, 0.062, 0.042), (sx * 0.154, 1.125, 0.000), m("mu_skin_d"), r, 0.010, rot=(0, sx * -14, 0))
        # half of a walrus
        leaf(r, (sx * 0.006, 1.080, 0.176), (sx * 0.094, 1.040, 0.140), 0.044, "mu_hair", up=(0, 0.4, 1), sag=0.10, n=3)
    bev.blob("Nose", (0.026, 0.028, 0.026), (0, 1.108, 0.172), [m("mu_skin_l")], r, seed=1, jit=0.05, subdiv=1)
    seg("Smile", (-0.026, 1.036, 0.158), (0.026, 1.036, 0.158), 0.010, 0.012, m("mu_skin_d"), r)
    cloth("Stubble", [(1.056, 0.146, 0.154, 0.010), (1.018, 0.126, 0.138, 0.014), (0.984, 0.094, 0.104, 0.016)], ("mu_hair", "mu_hair"), r, 40, 320, 11, thick=0.012)
    cloth("HairBack", [(1.236, 0.140, 0.146, -0.004), (1.140, 0.160, 0.168, -0.004), (1.040, 0.146, 0.150, -0.002)], ("mu_hair", "mu_hair"), r, 70, 290, 11, tear=0.014, thick=0.020, seed=3)
    # the hat of a ship's cook, crushed, with a leaf that grew through it
    tube("HatBand", [(1.318, 0.120, 0.126, -0.012), (1.256, 0.140, 0.148, -0.008)], "mu_apron", r, 14)
    bev.blob("HatTop", (0.150, 0.070, 0.146), (0.020, 1.350, -0.022), [m("mu_apron_d"), m("mu_apron"), m("mu_white")], r, seed=8, jit=0.13, subdiv=2)
    # the mane: two rows of palm leaves, the outer one long
    rnd = random.Random(5)
    for row, (count, long, tilt, y0, back) in enumerate(((13, 0.250, 0.50, 1.180, -0.030), (15, 0.340, 0.05, 1.120, -0.075))):
        for i in range(count):
            a = math.radians(-128 + 256 * i / (count - 1))
            out = Vector((math.sin(a), math.cos(a) * 0.95, 0))
            k = long * rnd.uniform(0.85, 1.12) * (0.82 if math.cos(a) < -0.2 else 1.0)
            start = Vector((0, y0, back)) + Vector((out.x * 0.142, out.y * 0.120, 0))
            end = start + out * k + Vector((0, 0, tilt * 0.30 - 0.10 - 0.10 * row))
            leaf(r, start, end, 0.085 + 0.018 * row, ("mu_palm", "mu_palm_l", "mu_palm_d")[(i * 2 + row) % 3], up=(0, 0, 1), sag=0.16, n=4)
    fern(r, (0, 1.170, -0.150), (0, 0.3, -1), 0.300, 7, 8, ("mu_palm_d", "mu_palm", "mu_leaf_d"), lift=0.45, w=0.30)
    return root


def mask(r, cracked=False):
    """A mongoose carved out of a banana crate: a flat brow, a long snout, small round ears, eyes that shine."""
    def half(sx, p, dark):
        # sx: the side of the face, p: where it hangs
        tone = dict(w="mu_wood_d", l="mu_wood", d="mu_nut") if dark else dict(w="mu_wood", l="mu_wood_l", d="mu_wood_d")
        prism("Brow", [(0.150, 1.150), (0.196, 1.150), (0.186, 1.262), (0.128, 1.286)], 0.0520, (sx * 0.026, 0, 0), m(tone["w"]), p, 0.012, rot=(0, sx * 11, 0))
        prism("CheekM", [(0.140, 1.040), (0.196, 1.046), (0.200, 1.160), (0.138, 1.164)], 0.0480, (sx * 0.026, 0, 0), m(tone["w"]), p, 0.012, rot=(0, sx * 16, 0))
        # rays of white paint, a stripe over the eye
        for i, (y0, y1) in enumerate(((1.234, 1.268), (1.206, 1.226))):
            seg("Paint", (sx * 0.026, y0, 0.2060 - 0.004 * i), (sx * 0.104, y1, 0.1800 - 0.004 * i), 0.0125, 0.014, m("mu_white" if i == 0 else "mu_red"), p)
        for i in range(3):
            seg("Whisker", (sx * 0.066, 1.086 - 0.022 * i, 0.216), (sx * 0.150, 1.096 - 0.034 * i, 0.176), 0.0085, 0.0085, m("mu_white"), p)
        o = bev.blob("Socket", (0.041, 0.034, 0.018), (sx * 0.060, 1.168, 0.2020), [m("mu_nut_d")], p, seed=1, jit=0.02, subdiv=1)
        o.rotation_euler = bev.conv((0, sx * 14, 0))
        glow = "jungle" if cracked else "eye"
        o = bev.blob("GlowEye", (0.029, 0.0215, 0.016), (sx * 0.0605, 1.167, 0.2150), [m(glow)], p, seed=2, jit=0.02, subdiv=1)
        o.rotation_euler = bev.conv((0, sx * 14, sx * 12))
        box("Slit", (0.0075, 0.034, 0.012), (sx * 0.0585, 1.167, 0.2295), m("mu_eye"), p, 0.002)
        # ear, with a dark inside
        cyl("EarM", 0.050, 0.030, (sx * 0.112, 1.288, 0.150), m(tone["w"]), p, 10, bevel=0.008, rot=FWD)
        cyl("EarIn", 0.029, 0.014, (sx * 0.112, 1.288, 0.1700), m(tone["d"]), p, 9, rot=FWD)
        for i in range(2):
            spike(p, (sx * (0.022 + 0.022 * i), 1.046, 0.280 - 0.022 * i), (sx * (0.022 + 0.022 * i), 1.004, 0.284 - 0.022 * i), 0.0095, "mu_bone")
        return tone

    if not cracked:
        for sx in (-1, 1):
            half(sx, r, False)
        prism("Ridge", [(0.176, 1.130), (0.212, 1.150), (0.206, 1.240), (0.156, 1.296)], 0.0165, (0, 0, 0), m("mu_wood_l"), r, 0.007)
        prism("Snout", [(0.170, 1.042), (0.292, 1.048), (0.306, 1.090), (0.284, 1.118), (0.196, 1.150)], (0.056, 0.036, 1.042, 1.150), (0, 0, 0), m("mu_wood_l"), r, 0.014)
        prism("Jaw", [(0.150, 0.998), (0.246, 1.006), (0.262, 1.034), (0.158, 1.036)], 0.040, (0, 0, 0), m("mu_wood"), r, 0.010)
        bev.blob("NoseM", (0.028, 0.022, 0.022), (0, 1.104, 0.302), [m("mu_eye")], r, seed=4, jit=0.05, subdiv=1)
        return
    # split from the brow to the snout: the halves stand apart, green light comes out between them
    a = lp.empty("PadA", U(-0.013, 0.006, 0.004), r, (0, 0, 3))
    b = lp.empty("PadB", U(0.016, -0.012, 0.0), r, (0, 0, -5))
    half(-1, a, False)
    half(1, b, False)
    prism("SnoutA", [(0.170, 1.042), (0.292, 1.048), (0.306, 1.090), (0.284, 1.118), (0.196, 1.150)], (0.0275, 0.0180, 1.042, 1.150), (-0.029, 0, 0), m("mu_wood_l"), a, 0.009)
    prism("SnoutB", [(0.170, 1.042), (0.270, 1.048), (0.282, 1.090), (0.262, 1.118), (0.196, 1.150)], (0.0275, 0.0180, 1.042, 1.150), (0.029, 0, 0), m("mu_wood"), b, 0.009)
    prism("JawM", [(0.150, 0.998), (0.246, 1.006), (0.262, 1.034), (0.158, 1.036)], 0.038, (0, 0, 0), m("mu_wood"), r, 0.010)
    pts = [(0.004, 1.292, 0.160), (-0.014, 1.250, 0.190), (0.012, 1.212, 0.205), (-0.008, 1.170, 0.208), (0.006, 1.120, 0.235), (0.000, 1.070, 0.262)]
    for p, q in zip(pts, pts[1:]):
        seg("Light", p, q, 0.020, 0.030, m("jungle_l"), r)
    for i, (p, q) in enumerate((((-0.014, 1.250, 0.204), (-0.070, 1.274, 0.192)), ((0.012, 1.212, 0.216), (0.062, 1.226, 0.206)), ((0.044, 1.120, 0.224), (0.104, 1.100, 0.206)))):
        seg("Crack", p, q, 0.0090, 0.016, m("jungle"), r)
    # a shoot came through
    leaf(r, (0.010, 1.286, 0.168), (0.070, 1.392, 0.226), 0.060, "mu_leaf_l", up=(0, 0, 1), n=3)
    leaf(r, (0.004, 1.288, 0.168), (-0.056, 1.372, 0.214), 0.050, "mu_leaf", up=(0, 0, 1), n=3)


def Mungel_Mask():
    root = lp.empty("Mungel_Mask")
    mask(lp.empty("Pivot_Head", (0, 0, 0), root))
    return root


def Mungel_MaskCracked():
    root = lp.empty("Mungel_MaskCracked")
    mask(lp.empty("Pivot_Head", (0, 0, 0), root), True)
    return root


# ---------------------------------------------------------------- the phases

BACK = [((0.000, 1.040, -0.260), (0, 0.6, -1), 0.120), ((-0.190, 1.045, -0.170), (-0.5, 0.8, -0.7), 0.100), ((0.190, 1.050, -0.160), (0.5, 0.8, -0.7), 0.100), ((-0.110, 0.905, -0.290), (-0.3, 0, -1), 0.090),
        ((0.150, 0.880, -0.280), (0.4, 0, -1), 0.090), ((0.300, 1.060, 0.000), (0.8, 1, 0.2), 0.080), ((-0.300, 1.060, 0.000), (-0.8, 1, 0.2), 0.080)]


def Mungel_Buds():
    root = lp.empty("Mungel_Buds")
    r = lp.empty("Pivot_Chest", (0, 0, 0), root)
    for i, (at, n, k) in enumerate(BACK):
        bud(r, at, n, k * 0.66, ("mu_pink", "mu_orange", "mu_violet")[i % 3])
    return root


def Mungel_Vines():
    """The jungle has got hold of him: vines round arms, legs and belly, thorns, and fists that are knots of root."""
    root = lp.empty("Mungel_Vines")
    r = lp.empty("Pivot_Chest", (0, 0, 0), root)
    for i, (at, n, k) in enumerate(BACK):
        flower(r, at, n, k * 1.62, [("mu_pink", "mu_pink_l"), ("mu_orange", "mu_orange_l"), ("mu_violet", "mu_pink")][i % 3], petals=6, open_=0.62, n=3, turn=i)
    pipe("Across", [(-0.250, 1.030, 0.080), (-0.130, 0.960, 0.206), (0.040, 0.880, 0.236), (0.190, 0.825, 0.200), (0.262, 0.800, 0.080)], 0.021, m("mu_vine"), r, 6)
    for a, b in (((-0.130, 0.960, 0.216), (-0.200, 0.900, 0.262)), ((0.050, 0.876, 0.246), (0.110, 0.944, 0.290)), ((0.190, 0.825, 0.210), (0.250, 0.760, 0.250))):
        leaf(r, a, b, 0.060, "mu_leaf_l", up=(0, 0, 1), n=3)
    r = lp.empty("Pivot_Spine", (0, 0, 0), root)
    pipe("Round", [(0.262, 0.790, 0.070), (0.190, 0.745, 0.204), (0.010, 0.705, 0.264), (-0.180, 0.690, 0.204), (-0.262, 0.700, 0.040)], 0.019, m("mu_vine_l"), r, 6)
    leaf(r, (0.010, 0.708, 0.274), (-0.050, 0.770, 0.312), 0.055, "mu_leaf", up=(0, 0, 1), n=3)
    for side, s in (("L", -1), ("R", 1)):
        x = s * 0.318
        r = lp.empty("Pivot_Arm" + side, (0, 0, 0), root)
        coil(r, x, 0.700, 0.900, 0.104, 0.140, 1.5 * s, 0.024, "mu_vine", start=0.6)
        for i, (y, a) in enumerate(((0.750, 40), (0.810, 200), (0.862, 95))):
            q = math.radians(a * s)
            leaf(r, (x + 0.120 * math.sin(q), y, 0.120 * math.cos(q)), (x + 0.215 * math.sin(q), y + 0.050, 0.215 * math.cos(q)), 0.058, "mu_leaf_l" if i % 2 else "mu_leaf", n=3)
        x = s * 0.329
        r = lp.empty("Pivot_Elbow" + side, (0, 0, 0), root)
        coil(r, x, 0.725, 0.560, 0.098, 0.100, 1.8 * s, 0.026, "mu_vine_l", start=2.0)
        coil(r, x, 0.700, 0.548, 0.100, 0.094, -1.2 * s, 0.018, "mu_root", start=0.4)
        for i in range(5):
            q = math.radians(72 * i)
            y = 0.590 + 0.024 * (i * 2 % 5)
            spike(r, (x + 0.096 * math.sin(q), y, 0.098 * math.cos(q)), (x + 0.160 * math.sin(q), y + 0.028, 0.162 * math.cos(q)), 0.013, "mu_bone")
        # the fist
        x = s * 0.342
        r = lp.empty("Pivot_Hand" + side, (0, 0, 0), root)
        bev.blob("Knot", (0.118, 0.106, 0.118), (x, 0.482, 0.024), [m("mu_root_d"), m("mu_root"), m("mu_root_l")], r, seed=20 + s, jit=0.16, subdiv=2)
        for i in range(4):
            q = 1.57 * i + 0.5
            pipe("Strand", [(x + 0.090 * math.cos(q), 0.560, 0.024 + 0.090 * math.sin(q)), (x + 0.126 * math.cos(q + 0.5), 0.490, 0.024 + 0.126 * math.sin(q + 0.5)), (x + 0.070 * math.cos(q + 1.1), 0.386, 0.024 + 0.070 * math.sin(q + 1.1))], 0.020, m("mu_root_l" if i % 2 else "mu_root"), r, 5)
        spike(r, (x, 0.420, 0.100), (x + s * 0.010, 0.372, 0.168), 0.018, "mu_bone")
        spike(r, (x + s * 0.080, 0.470, 0.070), (x + s * 0.156, 0.452, 0.110), 0.017, "mu_bone")
        x = s * 0.125
        r = lp.empty("Pivot_Leg" + side, (0, 0, 0), root)
        coil(r, x, 0.310, 0.500, 0.108, 0.136, 1.3 * s, 0.021, "mu_vine", start=1.0)
        r = lp.empty("Pivot_Knee" + side, (0, 0, 0), root)
        coil(r, x, 0.090, 0.300, 0.070, 0.112, 1.8 * s, 0.022, "mu_vine_l", start=3.0)
        leaf(r, (x + s * 0.080, 0.180, 0.030), (x + s * 0.180, 0.236, 0.060), 0.056, "mu_leaf", n=3)
    return root


def Mungel_Bloom():
    """Everything open at once: a fan of glowing flowers on his back, light in every vine."""
    root = lp.empty("Mungel_Bloom")
    r = lp.empty("Pivot_Chest", (0, 0, 0), root)
    # one that is as big as he is wide
    flower(r, (0, 1.020, -0.330), (0, 0.55, -1), 0.400, ("petal", "mu_pink_l"), "jungle_l", petals=8, open_=0.72, n=4, core_r=0.20, wide=0.55)
    for i, (x, y, z, k) in enumerate(((-0.330, 1.130, -0.170, 0.210), (0.330, 1.130, -0.170, 0.210), (-0.260, 0.830, -0.300, 0.190), (0.270, 0.820, -0.300, 0.190), (0.0, 0.760, -0.330, 0.180))):
        flower(r, (x, y, z), (x * 1.6, (y - 0.93) * 2.0, -0.8), k, (("mu_orange_l", "mu_yellow"), ("mu_violet", "petal"))[i % 2], "jungle_l", petals=6, open_=0.66, n=3, turn=i * 0.4)
    # leaves like wings
    for sx in (-1, 1):
        for i, (dx, dy, dz, w) in enumerate(((0.44, 0.50, -0.34, 0.180), (0.56, 0.26, -0.40, 0.180), (0.52, 0.00, -0.42, 0.160))):
            leaf(r, (sx * 0.150, 1.010 - 0.050 * i, -0.250), (sx * (0.150 + dx), 1.010 + dy, -0.250 + dz * 0.5), w, "mu_leaf_l" if i % 2 else "mu_leaf", up=(0, 0.3, -1), sag=0.16, n=5, rib="mu_leaf_d")
    for i in range(7):
        x = -0.210 + 0.070 * i
        spike(r, (x, 1.060, -0.070), (x * 1.25, 1.150 + 0.030 * (i % 2), -0.080), 0.010, "jungle")
    for side, s in (("L", -1), ("R", 1)):
        r = lp.empty("Pivot_Arm" + side, (0, 0, 0), root)
        x = s * 0.318
        for i in range(5):
            q = 1.3 * i
            y = 0.725 + 0.034 * i
            bev.blob("Spore", (0.022, 0.022, 0.022), (x + (0.128 + 0.004 * i) * math.sin(q), y, (0.128 + 0.004 * i) * math.cos(q)), [m("jungle")], r, seed=i, jit=0.05, subdiv=1)
        r = lp.empty("Pivot_Hand" + side, (0, 0, 0), root)
        x = s * 0.342
        for i in range(6):
            q = 1.05 * i
            seg("Ember", (x + 0.108 * math.sin(q), 0.455, 0.024 + 0.108 * math.cos(q)), (x + 0.114 * math.sin(q + 0.35), 0.520, 0.024 + 0.114 * math.cos(q + 0.35)), 0.016, 0.024, m("jungle" if i % 2 else "jungle_l"), r)
        r = lp.empty("Pivot_Knee" + side, (0, 0, 0), root)
        x = s * 0.125
        for i in range(4):
            q = 1.57 * i + 0.4
            bev.blob("Spore", (0.018, 0.018, 0.018), (x + 0.102 * math.sin(q), 0.130 + 0.040 * i, 0.104 * math.cos(q)), [m("jungle")], r, seed=i, jit=0.05, subdiv=1)
    return root


# ---------------------------------------------------------------- what he throws

def nut(parent, at, k, keys=("mu_nut_d", "mu_nut", "mu_nut_l"), sub=2):
    x, y, z = at
    bev.blob("Nut", (k * 0.94, k, k * 0.94), at, [m(q) for q in keys], parent, seed=3, jit=0.05, subdiv=sub)
    for i in range(3):
        a = 2.09 * i
        bev.blob("Eyelet", (k * 0.13, k * 0.10, k * 0.13), (x + 0.36 * k * math.sin(a), y + 0.90 * k, z + 0.36 * k * math.cos(a)), [m("mu_eye")], parent, seed=i, jit=0.0, subdiv=1)


def Acc_MungelCoconut():
    r = lp.empty("Acc_MungelCoconut")
    nut(r, (0, 0, 0.055), 0.115)
    # a green fuse of leaves: whatever is in there, it is not milk any more
    for i in range(3):
        a = 2.1 * i + 0.4
        leaf(r, (0, 0.105, 0.055), (0.090 * math.sin(a), 0.190, 0.055 + 0.090 * math.cos(a)), 0.046, "mu_leaf_l" if i else "mu_leaf", n=3)
    ring("Glow", 0.112, 0.011, (0, -0.004, 0.055), m("sap"), r, 'y', 12, 4)
    lp.empty("MuzzlePoint", U(0, 0, 0.17), r)
    return r


def Acc_MungelNutGold():
    r = lp.empty("Acc_MungelNutGold")
    nut(r, (0, 0, 0.055), 0.128, ("mu_yellow_d", "mu_gold", "mu_gold_l"))
    for i in range(3):
        a = 2.1 * i + 0.4
        leaf(r, (0, 0.116, 0.055), (0.100 * math.sin(a), 0.206, 0.055 + 0.100 * math.cos(a)), 0.050, "mu_leaf_l", n=3)
    ring("Glow", 0.126, 0.012, (0, -0.004, 0.055), m("core"), r, 'y', 12, 4)
    return r


def Acc_MungelMango():
    r = lp.empty("Acc_MungelMango")
    bev.blob("Mango", (0.150, 0.190, 0.130), (0, 0.190, 0), [m("mu_orange"), m("mu_orange_l"), m("mu_yellow")], r, seed=6, jit=0.05, subdiv=2)
    seg("Stem", (0, 0.365, 0), (0.014, 0.415, 0), 0.024, 0.024, m("mu_root"), r)
    leaf(r, (0.010, 0.400, 0), (0.160, 0.450, 0.040), 0.080, "mu_leaf_l", n=3)
    leaf(r, (0.010, 0.400, 0), (-0.110, 0.470, -0.050), 0.070, "mu_leaf", n=3)
    return r


def Acc_MungelPeel():
    """Lies on its belly like a star, everybody knows what happens now."""
    r = lp.empty("Acc_MungelPeel")
    for i in range(4):
        a = math.radians(90 * i + 20 + (8 if i % 2 else 0))
        out = Vector((math.sin(a), 0, math.cos(a)))
        o = leaf(r, out * 0.020 + Vector((0, 0.130, 0)), out * 0.430 + Vector((0, 0.026, 0)), 0.170, "mu_yellow", sag=0.05, n=4, fold=-0.10, rib="mu_gold_l")
        o.name = "Peel"
        spike(r, tuple(out * 0.395 + Vector((0, 0.045, 0))), tuple(out * 0.470 + Vector((0, 0.022, 0))), 0.016, "mu_nut")
    cyl("Top", 0.034, 0.110, (0, 0.165, 0), m("mu_yellow_d"), r, 6, 0.020)
    cyl("TopEnd", 0.024, 0.030, (0, 0.228, 0), m("mu_nut"), r, 6)
    return r


# ---------------------------------------------------------------- Captain Peanut

def Captain_Peanut():
    """The loudest member of the crew. A little cap, because he insists on it. As tall as a forearm of the boss."""
    r = lp.empty("Captain_Peanut")
    bev.blob("Belly", (0.105, 0.165, 0.100), (0, 0.230, 0.004), [m("mu_red_d"), m("mu_red"), m("mu_red")], r, seed=2, jit=0.03, subdiv=2)
    bev.blob("Head", (0.092, 0.092, 0.096), (0, 0.420, 0.024), [m("mu_red"), m("mu_red"), m("mu_red")], r, seed=4, jit=0.03, subdiv=2)
    for sx in (-1, 1):
        o = bev.blob("Cheek", (0.022, 0.046, 0.042), (sx * 0.078, 0.418, 0.050), [m("mu_white")], r, seed=1, jit=0.02, subdiv=1)
        bev.blob("Eye", (0.012, 0.018, 0.018), (sx * 0.097, 0.430, 0.056), [m("mu_eye")], r, seed=1, jit=0.0, subdiv=1)
        for i in range(2):
            seg("Claw", (sx * 0.045 + 0.014 * (i * 2 - 1), 0.012, -0.010), (sx * 0.045 + 0.018 * (i * 2 - 1), 0.010, 0.060), 0.016, 0.018, m("mu_steel_d"), r, 0.004)
        cyl("Shank", 0.014, 0.080, (sx * 0.045, 0.050, 0.004), m("mu_steel_d"), r, 6)
    prism("Beak", [(0.096, 0.470), (0.158, 0.452), (0.182, 0.404), (0.172, 0.366), (0.140, 0.404), (0.096, 0.410)], (0.036, 0.020, 0.366, 0.470), (0, 0, 0), m("mu_bone"), r, 0.010)
    prism("BeakLow", [(0.090, 0.404), (0.136, 0.398), (0.128, 0.372), (0.094, 0.376)], 0.022, (0, 0, 0), m("mu_eye"), r, 0.005)
    # the tail: three colors, as long as himself
    for i, (x, k, key) in enumerate(((0, 0.420, "mu_red"), (-0.034, 0.350, "mu_blue"), (0.034, 0.350, "mu_blue"), (-0.056, 0.270, "mu_yellow"), (0.056, 0.270, "mu_yellow"))):
        leaf(r, (x * 0.6, 0.150, -0.070), (x * 1.5, 0.150 - k * 0.62, -0.070 - k * 0.80), 0.056, key, up=(0, 1, -0.4), sag=0.03, n=3, blunt=0.0)
    # the cap
    cyl("CapBand", 0.076, 0.030, (0, 0.502, 0.014), m("mu_navy"), r, 12, rot=(-8, 0, 0))
    cyl("CapTop", 0.096, 0.030, (0, 0.528, 0.008), m("mu_white"), r, 12, bevel=0.008, rot=(-8, 0, 0))
    prism("CapPeak", [(0.076, 0.488), (0.140, 0.476), (0.140, 0.486), (0.076, 0.502)], 0.056, (0, 0, 0), m("mu_eye"), r, 0.004)
    bev.blob("CapBadge", (0.013, 0.013, 0.010), (0, 0.508, 0.093), [m("mu_gold")], r, seed=1, jit=0.0, subdiv=1)
    for side, s in (("L", -1), ("R", 1)):
        w = lp.empty("Anim_Wing" + side, U(s * 0.092, 0.310, 0.004), r)
        # folded down along the body, the script lifts them
        leaf(w, (0, 0.030, 0.034), (s * 0.018, -0.200, -0.110), 0.130, "mu_red_d", up=(s, 0, 0), sag=0.10, n=3)
        leaf(w, (s * 0.012, -0.020, 0.012), (s * 0.030, -0.250, -0.150), 0.110, "mu_yellow", up=(s, 0, 0), sag=0.08, n=3)
        leaf(w, (s * 0.022, -0.070, -0.010), (s * 0.040, -0.310, -0.190), 0.096, "mu_blue", up=(s, 0, 0), sag=0.06, n=3)
    return r


# ---------------------------------------------------------------- Old Gertrude

HINGE = (0, 2.050, -0.620)


def Gertrude():
    """Three and a half metres of appetite. She was a pot plant in the galley once, he talks to her."""
    r = lp.empty("Gertrude")
    rnd = random.Random(4)
    # the pot is still there, burst
    cloth("Pot", [(0.520, 0.700, 0.700), (0.440, 0.720, 0.720), (0.0, 0.560, 0.560)], ("mu_stain", "mu_nut_d"), r, 30, 325, 14, thick=0.060)
    for a, tilt in ((-38, 18), (2, -22)):
        q = math.radians(a)
        box("Shard", (0.340, 0.060, 0.260), (0.950 * math.sin(q), 0.036, 0.950 * math.cos(q)), m("mu_stain"), r, 0.010, rot=(0, tilt, 0))
    bev.blob("Soil", (0.640, 0.300, 0.640), (0, 0.300, 0), [m("mu_root_d")], r, seed=1, jit=0.08, subdiv=2)
    for i in range(7):
        a = 2 * math.pi * i / 7 + 0.2
        c, s = math.sin(a), math.cos(a)
        k = rnd.uniform(1.15, 1.55)
        bent("Root", [(0.300 * c, 0.460, 0.300 * s), (0.640 * c, 0.560, 0.640 * s), (0.900 * c, 0.260, 0.900 * s), (k * c, 0.030, k * s)], [0.110, 0.095, 0.075, 0.020], ["mu_vine_d", "mu_vine"], r, 6)
    # the neck bends back and comes forward again
    bent("Stem", [(0, 0.360, 0.040), (0.060, 0.800, -0.180), (0.020, 1.250, -0.420), (-0.030, 1.620, -0.460), (0, 1.900, -0.260)], [0.300, 0.250, 0.215, 0.220, 0.270], ["mu_vine", "mu_vine_l"], r, 9)
    for i, (y, z) in enumerate(((0.700, -0.130), (1.000, -0.300), (1.350, -0.440))):
        for sx in (-1, 1):
            spike(r, (sx * 0.210, y, z), (sx * 0.360, y + 0.070, z + 0.020), 0.036, "mu_bone")
    # arms of leaf: she gesticulates
    for sx in (-1, 1):
        bent("ArmStalk", [(sx * 0.140, 1.050, -0.320), (sx * 0.560, 1.340, -0.180), (sx * 0.900, 1.260, 0.080)], [0.075, 0.060, 0.045], ["mu_vine"], r, 6)
        for i, (dx, dy, dz, w) in enumerate(((0.560, 0.200, 0.300, 0.360), (0.360, -0.140, 0.560, 0.330), (0.560, -0.180, -0.060, 0.300))):
            leaf(r, (sx * 0.880, 1.260, 0.070), (sx * (0.880 + dx), 1.260 + dy, 0.070 + dz), w, ("mu_leaf", "mu_leaf_l", "mu_leaf_d")[i], n=5, rib="mu_leaf_d")
    for i in range(9):
        a = 2 * math.pi * i / 9
        leaf(r, (0.460 * math.sin(a), 0.500, 0.460 * math.cos(a)), (1.250 * math.sin(a), 0.620 + 0.200 * (i % 2), 1.250 * math.cos(a)), 0.380, ("mu_leaf_d", "mu_leaf", "mu_leaf_l")[i % 3], sag=0.30, n=5)
    # the lower jaw: a bowl with a tongue
    cy, cz = 2.050, 0.180
    cloth("JawLow", [(cy, 0.900, 0.860, cz), (cy - 0.170, 0.880, 0.840, cz), (cy - 0.400, 0.640, 0.620, cz - 0.020), (cy - 0.560, 0.240, 0.240, cz - 0.060)], ("mu_leaf_l", "mu_mouth_l"), r, n=18, thick=0.080)
    bev.blob("Bottom", (0.300, 0.110, 0.300), (0, cy - 0.500, cz - 0.060), [m("mu_leaf"), m("mu_leaf"), m("mu_mouth")], r, seed=2, jit=0.04, subdiv=2)
    bent("Tongue", [(0, cy - 0.340, cz - 0.300), (0.030, cy - 0.200, cz + 0.200), (0.060, cy - 0.020, cz + 0.760), (0.100, cy - 0.220, cz + 1.080)], [0.180, 0.230, 0.200, 0.070], ["mu_tongue"], r, 9, 0.38)
    lips(r, cy + 0.010, cz)
    teeth(r, cy + 0.020, cz, 1)
    for i in range(9):
        a = math.radians(-150 + 37 * i)
        o = bev.blob("Dot", (0.100, 0.070, 0.050), (0.800 * math.sin(a), cy - 0.265 - 0.050 * (i % 2), cz + 0.770 * math.cos(a)), [m("mu_pink")], r, seed=i, jit=0.05, subdiv=1)
        o.rotation_euler = bev.conv((38, math.degrees(a), 0))
    # the upper jaw, round the hinge
    t = lp.empty("Anim_Top", U(*HINGE), r)
    hy, hz = HINGE[1], HINGE[2]
    dome = lp.empty("PadTop", U(0, -hy, -hz), t)
    y0 = cy + 0.060
    cloth("JawTop", [(y0 + 0.700, 0.200, 0.200, cz - 0.080), (y0 + 0.560, 0.560, 0.540, cz - 0.050), (y0 + 0.300, 0.840, 0.800, cz - 0.010), (y0, 0.920, 0.880, cz)], ("mu_leaf", "mu_mouth_l"), dome, n=18, thick=0.080)
    bev.blob("Crown", (0.260, 0.090, 0.260), (0, y0 + 0.690, cz - 0.080), [m("mu_mouth"), m("mu_leaf"), m("mu_leaf_l")], dome, seed=3, jit=0.04, subdiv=2)
    lips(dome, y0 + 0.022, cz, 0.026)
    teeth(dome, y0 - 0.020, cz, -1)
    for i in range(12):
        a = math.radians(30 * i + 12)
        high = 0.470 if i % 2 else 0.240
        k = 0.690 if i % 2 else 0.885
        o = bev.blob("Dot", (0.115, 0.085, 0.045), (k * math.sin(a), y0 + high, cz - 0.030 + k * 0.955 * math.cos(a)), [m("mu_pink" if i % 3 else "mu_yellow")], dome, seed=i, jit=0.05, subdiv=1)
        o.rotation_euler = bev.conv((-46 if i % 2 else -22, math.degrees(a), 0))
    # a flower behind the ear: she is a lady
    flower(dome, (0.420, y0 + 0.640, cz + 0.060), (0.6, 1, 0.3), 0.420, ("mu_pink", "mu_pink_l"), petals=7, open_=0.70, n=4)
    for i in range(3):
        leaf(dome, (-0.080 + 0.080 * i, y0 + 0.720, cz - 0.120), (-0.300 + 0.300 * i, y0 + 1.180, cz - 0.340), 0.200, "mu_leaf_l" if i % 2 else "mu_leaf", up=(0, 0, 1), n=4)
    # his legs, when she has him
    for side, s in (("L", -1), ("R", 1)):
        g = lp.empty("Anim_Leg" + side, U(s * 0.240, cy + 0.080, cz + 0.420), r)
        k = 1.76
        tube_z(g, "LegCloth", [(-0.300, 0.115 * k), (0.060, 0.110 * k), (0.330, 0.092 * k)], "mu_pants")
        tube_z(g, "LegSkin", [(0.300, 0.080 * k), (0.560, 0.066 * k), (0.700, 0.054 * k)], "mu_skin")
        box("LegFoot", (0.120 * k, 0.240 * k, 0.080 * k), (0, 0.100, 0.760), m("mu_skin"), g, 0.030)
        for i in range(4):
            box("LegToe", (0.030 * k, 0.050 * k, 0.046 * k), ((i - 1.5) * 0.031 * k, 0.330, 0.745), m("mu_skin_l"), g, 0.014)
    return r


def tube_z(parent, name, rows, key, n=10):
    """A closed body along z from (z, radius)."""
    bent(name, [(0, 0, z) for z, _ in rows], [q for _, q in rows], [key], parent, n)


def lips(parent, y, cz, fat=0.0):
    o = ring("Lip", 0.905 + fat, 0.075, (0, y, cz), m("mu_red"), parent, 'y', 20, 6)
    o.data.transform(Matrix.Translation(-Vector(U(0, y, cz))))
    o.location = U(0, y, cz)
    o.scale = (1, 0.955, 1)


def teeth(parent, y, cz, way):
    for i in range(13):
        a = math.radians(-102 + 17 * i + (8.5 if way < 0 else 0))
        k = 0.17 + 0.07 * (i % 2)
        spike(parent, (0.870 * math.sin(a), y, cz + 0.830 * math.cos(a)), (0.850 * math.sin(a), y + way * k * 1.5, cz + 0.812 * math.cos(a)), 0.060, "mu_bone")


# ---------------------------------------------------------------- what grows

def Liana_Post():
    """A crooked giant whose arm reaches over the edge of the grove (+z), full of lianas."""
    r = lp.empty("Liana_Post")
    rnd = random.Random(3)
    trunk = [(0, -0.05, 0), (-0.160, 1.400, -0.120), (0.080, 3.000, -0.200), (0.020, 4.600, 0.100), (-0.060, 6.000, 0.700), (0.020, 6.900, 1.700), (0.050, 7.200, 2.900)]
    bent("Trunk", trunk, [0.480, 0.340, 0.300, 0.280, 0.240, 0.190, 0.090], ["mu_root", "mu_root_d", "mu_root_l"], r, 9)
    for i in range(5):
        a = 2 * math.pi * i / 5 + 0.3
        bent("Foot", [(0.250 * math.sin(a), 0.850, 0.250 * math.cos(a)), (0.560 * math.sin(a), 0.330, 0.560 * math.cos(a)), (1.050 * math.sin(a), 0.010, 1.050 * math.cos(a))], [0.150, 0.130, 0.030], ["mu_root", "mu_root_d"], r, 6)
    coil(r, 0, 0.300, 3.600, 0.440, 0.330, 2.2, 0.060, "mu_vine", cz=-0.080)
    for i, p in enumerate(((0.0, 6.300, 0.700), (0.0, 7.050, 1.900), (0.050, 7.200, 2.900), (-0.040, 5.300, 0.300))):
        for k in range(7 if i < 3 else 4):
            a = 2 * math.pi * k / (7 if i < 3 else 4) + i
            far = rnd.uniform(1.10, 1.70)
            leaf(r, p, (p[0] + far * math.sin(a), p[1] + rnd.uniform(-0.250, 0.500), p[2] + far * math.cos(a)), 0.480, ("mu_leaf", "mu_leaf_l", "mu_leaf_d")[(i + k) % 3], sag=0.24, n=4, rib="mu_leaf_d")
    # the lianas; the middle one is the one he takes
    for i, (x, y, z, low) in enumerate(((0.040, 7.050, 2.500, 2.300), (-0.420, 6.850, 1.700, 3.300), (0.380, 6.900, 2.050, 2.900), (0.100, 6.700, 1.300, 3.900))):
        sway = 0.120 * (1 if i % 2 else -1)
        bent("Liana", [(x * 0.3, y, z), (x, y - 0.900, z + 0.050), (x + sway, (y + low) / 2, z + 0.120), (x, low, z + 0.050)], [0.045, 0.050, 0.045, 0.030], ["mu_vine_l" if i == 0 else "mu_vine"], r, 5)
        for k in range(4):
            q = y - 1.0 - k * (y - low - 1.2) / 3.6
            leaf(r, (x + sway * 0.5, q, z + 0.080), (x + (0.240 if k % 2 else -0.240), q - 0.140, z + 0.160), 0.110, "mu_leaf_l", n=2)
    flower(r, (0.300, 2.300, 0.080), (1, 0.4, 0.5), 0.360, ("mu_orange", "mu_orange_l"), petals=6, open_=0.7)
    flower(r, (-0.330, 3.500, 0.050), (-1, 0.3, 0.6), 0.300, ("mu_pink", "mu_pink_l"), petals=6, open_=0.7)
    return r


def Mungel_Bush():
    """High enough for a cook. The eyes are a piece of their own."""
    r = lp.empty("Mungel_Bush")
    for i, (x, y, z, k) in enumerate(((0, 0.620, 0, 0.800), (-0.560, 0.420, 0.120, 0.520), (0.580, 0.440, 0.040, 0.540), (0.060, 0.400, -0.520, 0.540), (0.040, 1.120, -0.060, 0.560))):
        bev.blob("Leaves", (k, k * 0.86, k), (x, y, z), [m("mu_leaf_d"), m("mu_leaf_d"), m("mu_leaf")], r, seed=30 + i, jit=0.16, subdiv=2)
    rnd = random.Random(9)
    for i in range(26):
        a, up = rnd.uniform(0, 6.283), rnd.uniform(0.15, 1.05)
        d = Vector((math.sin(a) * math.cos(up), math.sin(up) * 0.95, math.cos(a) * math.cos(up)))
        # nothing in front of the eyes
        if d.z > 0.62 and 0.15 < d.y < 0.95:
            continue
        p = Vector((0, 0.560, 0)) + Vector((d.x * 0.800, d.y * 0.950, d.z * 0.720))
        leaf(r, p, p + d * 0.560 + Vector((0, 0.040, 0)), 0.290, ("mu_leaf", "mu_leaf_l", "mu_palm")[i % 3], sag=0.16, n=3)
    for x, y, z, n in ((-0.720, 0.880, 0.320, (-0.6, 0.8, 0.6)), (0.640, 1.040, 0.180, (0.6, 0.9, 0.5)), (0.200, 0.300, 0.840, (0.2, 0.4, 1))):
        flower(r, (x, y, z), n, 0.230, ("mu_pink", "mu_pink_l"), petals=5, open_=0.7)
    bev.blob("Dark", (0.420, 0.240, 0.200), (0, 1.000, 0.560), [m("mu_eye")], r, seed=5, jit=0.10, subdiv=2)
    e = lp.empty("Anim_Eyes", U(0, 1.010, 0.760), r)
    for sx in (-1, 1):
        o = bev.blob("GlowE", (0.112, 0.082, 0.050), (sx * 0.165, 0, 0.004), [m("eye")], e, seed=3, jit=0.0, subdiv=2)
        o.rotation_euler = bev.conv((0, sx * 10, sx * 14))
        box("SlitE", (0.026, 0.130, 0.030), (sx * 0.160, 0, 0.048), m("mu_eye"), e, 0.008)
    return r


def Giant_Vine():
    """Three trunks round each other, twelve metres up. He sits where the big leaves open (SEAT)."""
    r = lp.empty("Giant_Vine")
    for k in range(3):
        pts, radii = [], []
        for i in range(15):
            t = i / 14
            y = SEAT * t
            a = 2.094 * k + 5.2 * t
            q = 0.660 - 0.320 * t + 0.060 * math.sin(9 * t)
            pts.append((q * math.sin(a), y - 0.150, q * math.cos(a)))
            radii.append(0.430 - 0.190 * t)
        bent("Trunk", pts, radii, [("mu_vine", "mu_vine_l"), ("mu_vine_d", "mu_vine"), ("mu_vine_l", "mu_vine")][k], r, 8)
    for i in range(18):
        t = 0.08 + 0.84 * i / 18
        a = 2.4 * i
        q = 1.020 - 0.420 * t
        y = SEAT * t
        spike(r, (q * 0.8 * math.sin(a), y, q * 0.8 * math.cos(a)), (q * 1.45 * math.sin(a), y + 0.260, q * 1.45 * math.cos(a)), 0.085, "mu_bone")
    for i in range(12):
        t = 0.12 + 0.76 * i / 12
        a = 1.7 * i + 0.8
        y = SEAT * t
        far = 1.900 - 0.600 * t
        leaf(r, (0.500 * math.sin(a), y, 0.500 * math.cos(a)), (far * math.sin(a), y + 0.300, far * math.cos(a)), 0.700, ("mu_leaf", "mu_leaf_l", "mu_leaf_d")[i % 3], sag=0.22, n=5, rib="mu_leaf_d")
    # the seat: a flower bigger than a boat
    for i in range(9):
        a = 2 * math.pi * i / 9
        leaf(r, (0.300 * math.sin(a), SEAT - 0.260, 0.300 * math.cos(a)), (2.250 * math.sin(a), SEAT + 0.420, 2.250 * math.cos(a)), 1.050, ("mu_pink", "mu_pink_l", "mu_pink_d")[i % 3], sag=-0.10, n=5)
    tube("Seat", [(SEAT, 0.760, 0.760), (SEAT - 0.220, 0.880, 0.880), (SEAT - 0.560, 0.420, 0.420)], "mu_yellow", r, 14)
    # the tip curls over him like a crook
    tip = [(-0.500, SEAT - 0.500, -0.700), (-0.700, 8.600, -1.250), (-0.500, 10.200, -1.350), (-0.100, 11.500, -0.850), (0.250, 11.850, 0.000), (0.450, 11.400, 0.700), (0.350, 10.750, 0.850), (0.150, 10.800, 0.450)]
    bent("Tip", tip, [0.300, 0.260, 0.230, 0.200, 0.170, 0.130, 0.090, 0.040], ["mu_vine", "mu_vine_l"], r, 8)
    for i, p in enumerate(tip[1:5]):
        for sx in (-1, 1):
            leaf(r, p, (p[0] + sx * 1.300, p[1] + 0.350, p[2] - 0.200), 0.560, ("mu_leaf_l", "mu_leaf")[(i + (sx > 0)) % 2], sag=0.20, n=4, rib="mu_leaf_d")
    flower(r, (0.250, 11.980, 0.000), (0.1, 1, 0.1), 0.700, ("petal", "mu_pink_l"), "jungle_l", petals=8, open_=0.7, n=4)
    return r


def Vine_Bulb():
    """Hangs on the foot of the vine and pumps. A piece of its own, it bursts."""
    r = lp.empty("Vine_Bulb")
    tube("Sap", [(1.120, 0.060, 0.060), (1.020, 0.250, 0.250), (0.800, 0.430, 0.430), (0.520, 0.480, 0.480), (0.280, 0.360, 0.360)], "sap", r, 14)
    for i in range(6):
        a = 2 * math.pi * i / 6
        leaf(r, (0.200 * math.sin(a), 0.120, 0.200 * math.cos(a)), (0.500 * math.sin(a), 0.980, 0.500 * math.cos(a)), 0.340, "mu_leaf" if i % 2 else "mu_leaf_d", up=(math.sin(a), 0, math.cos(a)), sag=0.20, n=4)
        spike(r, (0.300 * math.sin(a + 0.5), 0.200, 0.300 * math.cos(a + 0.5)), (0.760 * math.sin(a + 0.5), 0.080, 0.760 * math.cos(a + 0.5)), 0.060, "mu_vine_l")
    for i in range(3):
        a = 2.094 * i + 0.5
        pipe("Vein", [(0.090 * math.sin(a), 1.100, 0.090 * math.cos(a)), (0.400 * math.sin(a + 0.2), 0.870, 0.400 * math.cos(a + 0.2)), (0.492 * math.sin(a), 0.560, 0.492 * math.cos(a)), (0.400 * math.sin(a + 0.1), 0.300, 0.400 * math.cos(a + 0.1))], 0.026, m("mu_red"), r, 5)
    tube("Foot", [(0.300, 0.300, 0.300), (0.0, 0.440, 0.440)], "mu_vine_d", r, 12)
    return r


def Mungel_Root():
    """One piece of the hedge: 1.3 m along x, not even waist high. It comes up out of the ground."""
    r = lp.empty("Mungel_Root")
    for i, (x0, x1, y, z0, z1, k) in enumerate(((-0.620, 0.280, 0.640, -0.180, 0.160, 0.110), (-0.280, 0.640, 0.700, 0.180, -0.140, 0.100), (-0.420, 0.420, 0.420, 0.060, 0.260, 0.085))):
        xm, zm = (x0 + x1) / 2, (z0 + z1) / 2
        bent("Root", [(x0, -0.100, z0), (x0 * 0.72 + xm * 0.28, y * 0.74, z0 * 0.8), (xm, y, zm), (x1 * 0.72 + xm * 0.28, y * 0.70, z1 * 0.8), (x1, -0.100, z1)], [k, k * 0.95, k * 0.80, k * 0.9, k], ["mu_root", "mu_root_l", "mu_root_d"], r, 6)
    for i, (x, y, z, dx, dz) in enumerate(((-0.330, 0.520, -0.120, -0.100, -0.160), (-0.050, 0.690, -0.020, 0.040, -0.100), (0.230, 0.690, 0.030, 0.090, 0.140), (0.470, 0.430, -0.110, 0.140, -0.120), (-0.150, 0.440, 0.180, -0.060, 0.170))):
        spike(r, (x, y, z), (x + dx, y + 0.200, z + dz), 0.038, "mu_bone")
    for i, (x, y, z, sx) in enumerate(((-0.420, 0.420, -0.060, -1), (0.120, 0.720, 0.000, 1), (0.400, 0.480, 0.100, 1), (-0.120, 0.600, 0.080, -1))):
        leaf(r, (x, y, z), (x + 0.140 * sx, y + 0.160, z + (0.200 if i % 2 else -0.200)), 0.130, "mu_leaf_l" if i % 2 else "mu_leaf", n=3)
    flower(r, (0.060, 0.700, 0.060), (0.2, 1, 0.5), 0.190, ("mu_violet", "mu_pink_l"), petals=5, open_=0.7, n=2)
    for x in (-0.600, 0.100, 0.600):
        bev.blob("Clod", (0.150, 0.080, 0.140), (x, 0.030, 0.060 if x > 0 else -0.100), [m("mu_root_d")], r, seed=int(x * 10) + 9, jit=0.2, subdiv=1)
    return r


def blossom(name, keys, core):
    r = lp.empty(name)
    bent("Stem", [(0, -0.050, 0), (0.060, 0.260, -0.040), (0, 0.520, 0.020)], [0.070, 0.055, 0.060], ["mu_vine_l"], r, 6)
    for i in range(5):
        a = 2 * math.pi * i / 5 + 0.3
        leaf(r, (0.040 * math.sin(a), 0.100, 0.040 * math.cos(a)), (0.720 * math.sin(a), 0.140, 0.720 * math.cos(a)), 0.280, "mu_leaf" if i % 2 else "mu_leaf_l", sag=0.24, n=4)
    flower(r, (0, 0.500, 0.020), (0, 1, 0.12), 0.780, keys, core, petals=8, open_=0.74, n=4, wide=0.54)
    flower(r, (0, 0.560, 0.020), (0, 1, 0.12), 0.440, keys[::-1], core, petals=6, open_=0.42, n=3, turn=0.4)
    for i in range(5):
        a = 2 * math.pi * i / 5
        seg("Thread", (0.040 * math.sin(a), 0.620, 0.040 * math.cos(a)), (0.120 * math.sin(a), 0.880, 0.120 * math.cos(a)), 0.016, 0.016, m("mu_bone"), r)
        bev.blob("Dust", (0.032, 0.032, 0.032), (0.120 * math.sin(a), 0.890, 0.120 * math.cos(a)), [m("sap")], r, seed=i, jit=0.0, subdiv=1)
    return r


def Grove_BlossomA():
    return blossom("Grove_BlossomA", ("petal", "mu_pink_l"), "jungle_l")


def Grove_BlossomB():
    return blossom("Grove_BlossomB", ("mu_orange", "mu_yellow"), "sap")


def mungel_mask():
    """The mask on a slice of trunk, a leaf still in its crack."""
    r = lp.empty("mungel_mask")
    cyl("Stand", 0.150, 0.050, (0, 0.025, 0), m("mu_nut"), r, 13, bevel=0.008)
    cyl("Rings", 0.128, 0.012, (0, 0.050, 0), m("mu_wood_l"), r, 13)
    cyl("Stake", 0.016, 0.123, (0, 0.1075, -0.010), m("mu_nut_d"), r, 7)
    p = lp.empty("Pad", U(0, 0.130 - 0.990, -0.170), r)
    mask(p)
    for i, (dx, dy) in enumerate(((-0.150, 0.110), (-0.070, 0.165), (0.0, 0.180), (0.070, 0.165), (0.150, 0.110))):
        leaf(p, (dx * 0.4, 1.240, 0.140), (dx * 1.5, 1.290 + dy, 0.100), 0.076, ("mu_palm", "mu_palm_l", "mu_palm_d")[i % 3], up=(0, 0, 1), sag=0.10, n=3)
    return r


DRESSED = [Mungel_Body, Mungel_Head, Mungel_Mask, Mungel_MaskCracked, Mungel_Buds, Mungel_Vines, Mungel_Bloom]
GROWS = [Captain_Peanut, Gertrude, Liana_Post, Mungel_Bush, Giant_Vine, Vine_Bulb, Mungel_Root, Grove_BlossomA, Grove_BlossomB]
MODELS = DRESSED + [Acc_MungelCoconut, Acc_MungelNutGold, Acc_MungelMango, Acc_MungelPeel] + GROWS + [mungel_mask]
FILES = dict(mungel_mask="Trophy_MungelMask")
BUDGET = dict(Mungel_Body=8500, Mungel_Head=2600, Mungel_Mask=1900, Mungel_MaskCracked=2100, Mungel_Buds=900, Mungel_Vines=5000, Mungel_Bloom=2600, Acc_MungelCoconut=600, Acc_MungelNutGold=600, Acc_MungelMango=300, Acc_MungelPeel=260,
              Captain_Peanut=2000, Gertrude=5600, Liana_Post=2600, Mungel_Bush=3000, Giant_Vine=4000, Vine_Bulb=1000, Mungel_Root=700, Grove_BlossomA=1100, Grove_BlossomB=1100, mungel_mask=2200)


def flatten(root):
    """Plain groups ("Pad...") are only a help while building."""
    bpy.context.view_layer.update()
    for g in [o for o in root.children_recursive if o.type == 'EMPTY' and o.name.startswith("Pad")]:
        for o in list(g.children):
            mw = o.matrix_world.copy()
            o.parent = g.parent
            o.matrix_parent_inverse = Matrix()
            o.matrix_world = mw
        bpy.context.view_layer.update()
        bpy.data.objects.remove(g, do_unlink=True)
    bpy.context.view_layer.update()


def build(fn):
    root = fn()
    flatten(root)
    if fn in DRESSED:
        rp.pivots(root)
        return root
    gear.join(root)
    for g in [c for c in root.children if c.type == 'EMPTY' and c.children]:
        gear.join(g)
    return root


# ---------------------------------------------------------------- to look at

def sheet(folder):
    os.makedirs(folder, exist_ok=True)
    lp.reset()
    x = 0.0
    for turn, look in ((-25, 1), (90, 1), (180, 1), (-25, 2), (180, 2), (-25, 3), (180, 3), (-25, 4)):
        g = lp.empty("At", (x, 0, 0), None, (0, 0, turn))
        things = [Mungel_Body(), Mungel_Head()]
        if look < 4:
            things.append(Mungel_MaskCracked() if look == 3 else Mungel_Mask())
        things.append(Mungel_Buds() if look == 1 else Mungel_Vines())
        if look == 3:
            things.append(Mungel_Bloom())
        if look < 4:
            bird = Captain_Peanut()
            bird.location, bird.scale = U(-0.270, 1.050, 0.0), (0.72, 0.72, 0.72)
            things.append(bird)
        for t in things:
            t.parent = g
        x += 1.5
    sc, cam = pl.stage()
    pl.shoot(sc, cam, os.path.join(folder, "mungel_model_1.jpg"), 1.5 * 1.5, 0.80, 6.2, 1600, 520)
    pl.shoot(sc, cam, os.path.join(folder, "mungel_model_2.jpg"), 1.5 * 5.5, 0.80, 6.2, 1600, 520)

    lp.reset()
    for fn, x, y, turn, k in ((Acc_MungelCoconut, 0, 0.4, 0, 2.2), (Acc_MungelNutGold, 0.8, 0.4, 0, 2.2), (Acc_MungelMango, 1.6, 0.2, 0, 1.6), (Acc_MungelPeel, 2.6, 0, 0, 1.6), (Captain_Peanut, 3.7, 0, -30, 2), (Captain_Peanut, 4.7, 0, 130, 2),
                              (mungel_mask, 5.9, 0, -20, 2), (Mungel_Root, 7.4, 0, -20, 1.2), (Vine_Bulb, 9.0, 0, 0, 1.0), (Grove_BlossomA, 10.6, 0, 0, 1.0), (Grove_BlossomB, 12.2, 0, 0, 1.0)):
        t = fn()
        t.location, t.scale, t.rotation_euler = (x, 0, y), (k, k, k), (0, 0, math.radians(turn))
    sc, cam = pl.stage()
    pl.shoot(sc, cam, os.path.join(folder, "mungel_things.jpg"), 6.1, 0.6, 14.6, 1700, 320, 28)

    lp.reset()
    for fn, x, y, turn in ((Gertrude, 0, 0, -25), (Gertrude, 4.4, 0, -60), (Mungel_Bush, 8.0, 0, -20), (Liana_Post, 12.0, 0, -40), (Giant_Vine, 18.0, 0, -20)):
        t = fn()
        t.location, t.rotation_euler = (x, 0, y), (0, 0, math.radians(turn))
        for o in t.children_recursive:
            if o.name.startswith("Anim_Top"):
                o.rotation_euler = bev.conv((-34 if x > 2 else -6, 0, 0))
            if o.name.startswith("Anim_Leg") and x < 2:
                for c in o.children:
                    c.hide_render = True
    sc, cam = pl.stage()
    pl.shoot(sc, cam, os.path.join(folder, "mungel_grove.jpg"), 9.4, 4.6, 24.0, 1700, 960, 20)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    only = next((a[5:].split(",") for a in argv if a.startswith("only=")), None)
    out = next((a[4:] for a in argv if a.startswith("out=")), os.path.join(gear.ROOT, "docs", "devlog", "harbor"))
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
            print("COPLANAR", fn.__name__, len(found), str(found[:12])[:900], "FLOATING", str(loose)[:300])
    if "export" in argv:
        os.makedirs(ENEMIES, exist_ok=True)
        for fn in chosen:
            lp.reset()
            root = build(fn)
            t = contract.tris(root)
            print("OK  " if t <= BUDGET[fn.__name__] else "OVER", fn.__name__, t, "triangles", contract.measure(root)["size"])
            lp.export_fbx(os.path.join(ENEMIES, FILES.get(fn.__name__, fn.__name__) + ".fbx"), [root])
    if "icon" in argv:
        gear.build = build
        gear.icon(mungel_mask)
    if "sheet" in argv:
        # a relative folder is one of the project: Blender would take it from the root of the drive
        sheet(os.path.join(gear.ROOT, out))
    print("dschungelmungel done,", bad, "coplanar pairs")


if __name__ == "__main__":
    main()
