"""Builds and exports the Hollow Mine kit, one FBX per model (contract: docs/superpowers/specs/2026-12-25-hollow-mine-design.md, section 3).

    blender -b --factory-startup --python tools/blender/make_mine_kit.py -- [--only A,B] [--no-export] [--sheet <png>] [--picture <png>]

Unity axes as in the quarry kit (x right, y up, z), origin on the ground in the middle, front -z: the camera looks from
(-x, -z). Matt parts are one mesh "Body" with materials Mat_Mine_<colour>, shining ones "Glow_Body" with the materials
crystal, crystal_violet, fungus, lamp, flame, glow_daylight. COL_* boxes are collision only, Anim_* are pivots of moving parts.
"""
import argparse
import math
import os
import random
import sys
import time

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import style  # noqa: E402
style.ACTIVE = True
style.JITTER = 0.0
import lp  # noqa: E402
from kit2 import bev, contract, industrial_yard as _Y  # noqa: E402
from harvest import kit as _h  # noqa: E402
from quarry import kit as _qk, buildings as _qb, rock as _qr, props as _qp  # noqa: E402

_h.PROPS.clear()       # the quarry models registered themselves on import
_h.NOTES.clear()

OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Mine")
TAU = 2 * math.pi

# cold violet rock, warm timber and lamplight, brass that somebody still polishes
C = dict(_h.C, rock="#4A4048", rock_d="#2A242C", rock_l="#6E606A", rock_m="#5A4D57", rock_h="#8C7C82", ground="#6B5A4C", path="#7E6A56", gravel="#8A7763",
         wood="#7A5534", wood_d="#4F3722", wood_l="#A67A4C", wood_m="#8B633E", iron="#5C6066", iron_d="#35383D", iron_l="#878D94", rust="#9C5230", rust_d="#6A3620", rust_l="#C0713F",
         brass="#C99A3B", brass_d="#8A6424", brass_l="#E6C46A", bone="#D9CDB4", bone_d="#A8977A", bone_l="#EFE6D2", water="#0E1A22", water_l="#2C4C5A", ore="#B4632F", ore_l="#E0A03C",
         cr="#2FA79F", cr_d="#176B70", cr_l="#A6FFF4", cv="#7B45B5", cv_d="#4A2A78", cv_l="#DDB8FF", fungus_d="#3E7F56", fungus_l="#D6FFD2", stem="#CBBE9C",
         wax="#E9DDC0", cloth_r="#7C2A2A", cloth_g="#C99A3B", rope="#B89A68", belt="#2B282C", belt_l="#45404A", powder="#A63A2A", powder_d="#6E241C",
         steel="#5C6066", steel_d="#35383D", steel_l="#878D94", black="#17131A", fuse="#EFE6D2", stone="#7A6C74", stone_d="#544850", stone_l="#9C8D92", stone_h="#BDAFAE", loco="#B07A2A",
         loco_d="#7A511C", loco_l="#D7A347", sky="#BFE3EC")
GLOW = dict(crystal="#4FE3D6", crystal_violet="#B46BFF", fungus="#7CF08A", lamp="#FFB45A", flame="#FFBE4A", glow_daylight="#FFE9B8")


def m(key):
    """Material of a colour. The shining ones are called Glow_ until the join has put them into a mesh of their own."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        return lp.mat("Glow_" + key, GLOW[key]) if key in GLOW else lp.mat("Mat_Mine_" + key, C[key])
    finally:
        style.ACTIVE = was


def _named(glow):
    for k in GLOW:
        mt = bpy.data.materials.get(k if glow else "Glow_" + k)
        if mt is not None:
            mt.name = "Glow_" + k if glow else k


_make = bev._obj
SMALL = ("rock", "beam", "bolt", "lantern", "shard", "chips", "plank", "crate", "hull", "candle", "arch", "<listcomp>")     # fault reports name who asked for them


def _traced(*a, **k):
    o = _make(*a, **k)
    f = sys._getframe(1)
    while f is not None and (f.f_globals.get("__name__", "") != __name__ or f.f_code.co_name in SMALL):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _traced
for _mod in (_h, _qk, _qb, _qr, _qp, _Y):
    _mod.m = m
_h.C = _qk.C = C

from quarry.props import (art, bx, b, c, s, mesh, rev, tube, hoop, extr, heap, lumps, prism, prismz, col, group, grp, log, skin, splat, polar, keg, dsc, rc, bar, helmet, flat)  # noqa: E402
_qb.STROKES["X"] = ((0, 0, 1, 1.6), (0, 1.6, 1, 0))
from quarry.rock import crag, limb, held  # noqa: E402,F401

PROPS, NOTES = _h.PROPS, _h.NOTES
prop = _qb.building
_qb.m = _qr.m = _qp.m = m


# ================================================================ helpers

def rock(r, at, size, seed, n=6, key="rock_d rock rock_l rock_m", **k):
    """Broken block; some of the steep faces in a fourth tone, so that no side is one grey plane."""
    o = crag(r, at, size, seed, n, key, **k)
    g = random.Random(seed * 7 + 1)
    for p in o.data.polygons:
        up = p.normal.z
        if up < .5:
            p.material_index = 1 if up > .1 else g.choice((0, 1, 1, 3))
    return o


def beam(r, p0, p1, w, h=None, key="wood wood_l wood_d", ch=.16, up=(0, 1, 0)):
    """Squared timber or girder from p0 to p1 with broken edges: sides, edges and ends, underside."""
    h = h or w
    a, e = Vector(p0), Vector(p1)
    d = (e - a).normalized()
    up = Vector(up) if abs(d.dot(Vector(up))) < .95 else Vector((0, 0, 1))
    x = d.cross(up).normalized()
    y = x.cross(d).normalized()
    q = ch * min(w, h)
    prof = [(-w / 2 + q, -h / 2), (w / 2 - q, -h / 2), (w / 2, -h / 2 + q), (w / 2, h / 2 - q), (w / 2 - q, h / 2), (-w / 2 + q, h / 2), (-w / 2, h / 2 - q), (-w / 2, -h / 2 + q)]
    v = [tuple(p + x * u + y * t) for p in (a, e) for u, t in prof]
    f = [[i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i] for i in range(8)] + [list(range(8)), list(range(8, 16))]
    return mesh(r, v, f, key, [2, 1, 0, 1, 0, 1, 0, 1, 1, 1])


IR = "iron iron_l iron_d"
RU = "rust rust_l rust_d"


def bolt(r, at, axis="z", rad=.05, key="iron_l", t=.05):
    return c(r, rad, t, at, key, 6, axis)


def lantern(r, at, k=1.0, lit=True, n=8, handle=True, to=None):
    """Miner's safety lamp, .5 k high, at = middle of its foot."""
    p = grp("set", r, at)
    rev(p, [(0, .17 * k), (.05 * k, .18 * k), (.08 * k, .13 * k)], (0, 0, 0), "brass brass_l", n, tone=lambda j, i: j)
    c(p, .115 * k, .22 * k, (0, .18 * k, 0), "lamp" if lit else "iron_l", n)
    for i in range(4):
        a = TAU * (i + .5) / 4
        bx(p, (.03 * k, .24 * k, .03 * k), (math.cos(a) * .135 * k, .18 * k, math.sin(a) * .135 * k), "brass_d", rot_y=45)
    rev(p, [(.28 * k, .17 * k), (.31 * k, .17 * k), (.39 * k, .075 * k), (.43 * k, .075 * k)], (0, 0, 0), "brass_d brass_l brass", n, tone=lambda j, i: j)
    if handle:
        tube(p, [(-.06 * k, .41 * k, 0), (-.05 * k, .48 * k, 0), (.05 * k, .48 * k, 0), (.06 * k, .41 * k, 0)], .014 * k, "iron", 4)
    return p


def shard(r, base, tip, rad, seed, violet=False, n=6, flat_=1.0):
    """Crystal: a prism with a cut point. Half of the faces shine, the others keep the shape readable."""
    g = random.Random(seed)
    a, e = Vector(base), Vector(tip)
    d = (e - a).normalized()
    u = d.cross(Vector((0, 0, 1))).normalized()
    w = d.cross(u)
    L = (e - a).length
    neck = a + d * (L - rad * g.uniform(1.5, 2.1))
    top = e
    t0 = g.uniform(0, 1)
    ring = lambda p, q, k=0: [p + (u * math.cos(TAU * (i + t0) / n) + w * math.sin(TAU * (i + t0) / n) * flat_) * q + d * (g.uniform(-.25, .25) * rad if k else 0) for i in range(n)]
    lo, hi = ring(a, rad * .8), ring(neck, rad, 1)
    glow, dark, mid, light = ("crystal_violet", "cv_d", "cv", "cv_l") if violet else ("crystal", "cr_d", "cr", "cr_l")
    on, off = [], []
    for i in range(n):
        j = (i + 1) % n
        mitte = (lo[i] + lo[j]) / 2 - a
        for pts, kind in (([lo[i], lo[j], hi[j], hi[i]], 0), ([hi[i], hi[j], top], 1)):
            k = glow if (i + kind) % 2 == 0 else (light if kind else (mid if i % 4 == 1 else dark))
            (on if k in GLOW else off).append(([tuple(p) for p in pts], k, tuple(mitte + d * (.5 * rad if kind else 0))))
    for part in (on, off):
        if part:
            skin(r, part)


def chips(r, spots, seed, key="rock rock_l rock_m", size=(.1, .22)):
    lumps(r, spots, key, seed, size)


def plank(r, size, at, seed, key=None, **k):
    g = random.Random(seed)
    return bx(r, size, at, key or g.choice(("wood", "wood_m", "wood_d", "wood_l")), **k)


def crate(r, at, size, yaw=0.0, seed=1, tilt=None):
    """Plank box in a frame of battens, every layer 1 cm behind the one before."""
    w, h, d = size
    p = grp("set", r, at, rot_y=yaw, rot=tilt)
    t = min(w, h, d) * .13
    q = .012 if t > .05 else .0098
    deep = 2 * min(.048, t * .7)
    bx(p, (w - deep, h - .035, d - deep), (0, h * .5 - .0175, 0), "wood")
    for x in (-1, 1):
        for z in (-1, 1):
            bx(p, (t, h + .036, t), (x * (w - t) / 2, h / 2 + .018, z * (d - t) / 2), "wood_l")
        for y in (t * .5 + .02, h - t * .5 - .02):
            bx(p, (t, t, d - 2 * t + .03), (x * ((w - t) / 2 - q), y, 0), "wood_m")
    for z in (-1, 1):
        for y in (t * .5 + .02, h - t * .5 - .02):
            bx(p, (w - 2 * t + .03, t, t), (0, y, z * ((d - t) / 2 - q)), "wood_m")
    s(p, (-w / 2 + t, t, -d / 2 + t / 2 + 2 * q), (w / 2 - t, h - t, -d / 2 + t / 2 + 2 * q), t, "wood_l", t * .9)
    s(p, (-w / 2 + t / 2 + 2 * q, t, d / 2 - t), (-w / 2 + t / 2 + 2 * q, h - t, -d / 2 + t), t, "wood_l", t * .9)
    for i in range(4):                                           # lid boards, not two of one length
        g = random.Random(seed * 13 + i)
        bw = (d - .07) / 4
        held(bx(p, (w * g.uniform(.96, 1.03), .026, bw * .86), (0, h + .008 + i % 2 * .004, -d / 2 + .035 + bw * (i + .5)), g.choice(("wood_m", "wood_l", "wood"))))
    return p


def hull(r, pts, key, at=(0, 0, 0), rot=None, tone=None, limit=8):
    bm = bmesh.new()
    for q in pts:
        bm.verts.new(bev.U(*q))
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(limit), verts=bm.verts, edges=bm.edges)
    bm.normal_update()
    return bev._obj("p", bm, _Y.ms(key), at, bev._rot(rot, 0), r, tone=tone or (lambda f: 2 if f.normal.y > .5 else (1 if f.normal.y > -.1 else 0)))


def cart_wheels(r, xs, zs, R=.19):
    for z in zs:
        c(r, .05, xs * 2 + .1, (0, R, z), "iron_d", 6, "x")
        for e in (-1, 1):
            c(r, R, .08, (e * xs, R, z), "iron_d", 10, "x")
            c(r, R * .72, .06, (e * (xs + .035), R, z), "iron_l", 8, "x")
            c(r, .06, .08, (e * (xs + .06), R, z), "rust_l", 6, "x")


def tub(r, y0=.38, y1=1.18, keys="rust rust_l rust_d"):
    """Flared iron tub with ribs, open at the top."""
    lo, hi = [(-.38, -.68), (.38, -.68), (.38, .68), (-.38, .68)], [(-.58, -.86), (.58, -.86), (.58, .86), (-.58, .86)]
    v = [(x, y0, z) for x, z in lo] + [(x, y1, z) for x, z in hi] + [(x * .9, y1, z * .93) for x, z in hi] + [(x * .88, y0 + .08, z * .92) for x, z in lo]
    f = [[k + i, k + (i + 1) % 4, k + 4 + (i + 1) % 4, k + 4 + i] for k in (0, 4, 8) for i in range(4)] + [[0, 1, 2, 3], [12, 13, 14, 15]]
    mesh(r, v, f, keys, [0] * 4 + [1] * 4 + [2] * 6)
    for z in (-.5, 0, .5):
        for e in (-1, 1):
            beam(r, (e * .4, y0 + .02, z), (e * .6, y1 - .02, z), .09, .06, "iron iron_l iron_d", up=(1, 0, 0))
    for e in (-1, 1):
        beam(r, (e * .59, y1, -.92), (e * .59, y1, .92), .1, .09, IR)
        beam(r, (-.56, y1, e * .87), (.56, y1, e * .87), .1, .08, IR)
        s(r, (e * .2, y0 + .1, -.735), (e * .27, y1 - .05, -.885), .07, "iron")
        bolt(r, (e * .625, y1 - .16, 0), "x")


def cart_frame(r):
    cart_wheels(r, .47, (-.5, .5))
    for e in (-1, 1):
        beam(r, (e * .27, .34, -.9), (e * .27, .34, .9), .13, .14, "wood_d wood wood_d")
        for z in (-.5, .5):
            bx(r, (.1, .16, .17), (e * .27, .23, z), "iron")
        beam(r, (-.38, .33, e * .88), (.38, .33, e * .88), .12, .18, IR)
        hoop(r, .06, .02, (0, .33, e * .95), "iron_l", 6, 3, "y")


# ================================================================ timber and light

@prop("Mine_Frame", (6, 3.2, .5), 700)
def frame_(r):
    """Door frame of a tunnel. Only the posts stand in the way."""
    for e in (-1, 1):
        beam(r, (e * 2.72, -.01, 0), (e * 2.5, 2.72, 0), .4, .4)
        rock(r, (e * 2.74, 0, .0), (.5, .2, .48), 11 + e, 5)
        beam(r, (e * 2.6, 1.95, 0), (e * 1.72, 2.76, 0), .2, .2, "wood_m wood_l wood_d")
        bx(r, (.52, .09, .46), (e * 2.52, 2.74, 0), "wood_l", rot=(0, 0, e * 3))
        beam(r, (e * 2.565, 2.2, -.215), (e * 2.48, 3.1, -.215), .16, .04, IR, up=(1, 0, 0))
        for y in (2.36, 2.94):
            bolt(r, (e * (2.62 - y * .037 + .025), y, -.235), "z", .045, t=.04)
        col(r, "Post", (.5, 2.9, .5), (e * 2.62, 1.45, 0))
    beam(r, (-3, 2.94, 0), (3, 2.98, 0), .44, .44)
    for x in (-1.1, .15, 1.2):                                       # boards that hold the roof
        bx(r, (.3, .06, .48), (x, 3.18, 0), "wood_l" if x > 0 else "wood_m", rot_y=x * 4)
    bx(r, (.5, .34, .03), (0, 2.95, -.225), "bone_d", rot=(0, 0, 3))         # number plate of the tunnel
    art(r, (0, 2.95, -.24), (0, 0, -1), [bar(-.12, -.08, -.12, .08, .035), bar(-.05, -.08, -.05, .08, .035), bar(.02, -.08, .02, .08, .035), bar(.09, -.08, .15, .08, .035), bar(.15, -.08, .09, .08, .035)], "rust_d")


@prop("Mine_FrameBroken", (6, 2.4, 1.2), 900, centre=False)
def frame_broken(r):
    """The cap has snapped, one half still hangs on the left post."""
    beam(r, (-2.72, -.01, 0), (-2.55, 2.1, 0), .4, .4)
    beam(r, (-3.0, 2.18, .02), (-.35, .82, -.1), .42, .42)
    for i, (y, z, l) in enumerate(((.12, .1, .5), (-.06, -.1, .7), (.05, 0, .34))):   # splinters
        limb(r, [(-.5, .86 + y, -.1 + z), (-.5 + l, .62 + y * 1.6, -.12 + z)], (.1, 0), "wood_l", 3)
    beam(r, (.45, .16, -.32), (2.6, .5, .18), .4, .4)
    for y, z, l in ((.08, -.1, .5), (-.05, .08, .4)):
        limb(r, [(.6, .2 + y, -.3 + z), (.6 - l, .22 + y * 2, -.38 + z)], (.1, 0), "wood_l", 3)
    beam(r, (2.75, -.01, .05), (2.62, 1.15, .05), .4, .4)
    for x, l in ((-.1, .5), (.08, .32), (.0, .24)):
        limb(r, [(2.63 + x, 1.05, .05 + x), (2.6 + x * 1.3, 1.1 + l, .08 + x)], (.12, 0), "wood_l", 3)
    rock(r, (2.2, 0, -.05), (1.5, .62, 1.1), 21, 6)
    rock(r, (1.35, 0, .28), (.8, .42, .6), 22, 5)
    rock(r, (-1.6, 0, .1), (1.3, .5, .95), 23, 6)
    rock(r, (-.75, 0, -.2), (.62, .34, .6), 24, 5)
    rock(r, (.1, 0, .3), (.7, .4, .55), 25, 5)
    rock(r, (-2.7, 0, 0), (.58, .22, .6), 26, 5)
    chips(r, [(.1, 0, -.4), (.9, 0, -.45), (-1.3, 0, -.48)], 4)
    beam(r, (-2.72, 1.5, -.225), (-2.68, 2.2, -.225), .16, .04, IR, up=(1, 0, 0))
    col(r, "Broken", (6, 1.6, 1), (0, .8, 0))


@prop("Mine_Post", (.5, 3, .5), 300)
def post_(r):
    beam(r, (0, .08, 0), (0, 2.72, 0), .34, .34, up=(0, 0, 1))
    beam(r, (0, 0, 0), (0, .13, 0), .5, .46, "wood_d wood wood_d", up=(0, 0, 1))
    beam(r, (-.25, 2.9, 0), (.25, 2.9, 0), .46, .2, "wood_m wood_l wood_d")
    for e in (-1, 1):
        prism(r, [(-.2, 2.7), (.2, 2.7), (.2, 2.71), (-.2, 2.82)], .07, (e * .1, 0, 0), "wood_l", rot_y=0 if e > 0 else 180)
    for y in (.5, 2.3):
        for e, size, at in ((0, (.37, .08, .37), (0, y, 0)),):
            bx(r, size, at, "iron")
        bolt(r, (0, y, -.195), "z")
        bolt(r, (-.195, y, 0), "x")
    col(r, "Post", (.42, 3, .42), (0, 1.5, 0))


@prop("Mine_LampPost", (.5, 2.4, .72), 420, centre=False)
def lamp_post(r):
    beam(r, (0, 0, .05), (0, 2.4, .05), .2, .2, up=(0, 0, 1))
    rock(r, (0, 0, .05), (.5, .2, .4), 31, 6)
    beam(r, (0, 2.32, .14), (0, 2.32, -.42), .1, .1, "wood_m wood_l wood_d")
    s(r, (0, 1.98, -.02), (0, 2.28, -.22), .06, "wood_d")
    bx(r, (.24, .06, .24), (0, 2.12, .05), "iron")
    hoop(r, .035, .014, (0, 2.255, -.3), "iron_l", 6, 3, "x")
    lantern(r, (0, 1.77, -.3), .98)
    col(r, "Post", (.36, 2.4, .36), (0, 1.2, .05))
    NOTES["Mine_LampPost"] = "light (0, 1.95, -.3); hangs on the -z side"


@prop("Mine_LampWall", (.4, .6, .4), 380, centre=False)
def lamp_wall(r):
    bx(r, (.2, .3, .05), (0, .42, -.025), "iron")
    bolt(r, (.0, .52, -.06), "z", .03)
    bolt(r, (.0, .34, -.06), "z", .03)
    tube(r, [(0, .44, -.03), (0, .57, -.1), (0, .57, -.2), (0, .5, -.22)], .025, "iron_l", 4)
    lantern(r, (0, .02, -.21), 1.03)
    held(r.children[-1])
    NOTES["Mine_LampWall"] = "wall at z 0, hangs to -z, light (0, .2, -.21)"


@prop("Mine_LampFloor", (.4, .5, .4), 340)
def lamp_floor(r):
    lantern(r, (0, 0, 0), 1.02)
    for i in range(3):
        a = TAU * i / 3 + .5
        bx(r, (.07, .03, .06), (math.cos(a) * .17, .015, math.sin(a) * .17), "brass_d", rot_y=-math.degrees(a))
    NOTES["Mine_LampFloor"] = "light (0, .2, 0)"


# ================================================================ rails

def track(r, z0, z1, n, seed):
    g = random.Random(seed)
    step = (z1 - z0) / n
    for i in range(n):
        z = z0 + step * (i + .5)
        L = g.uniform(1.24, 1.4)
        beam(r, (-L / 2, .04, z + g.uniform(-.03, .03)), (L / 2, .04, z + g.uniform(-.03, .03)), .22, .09, g.choice(("wood_d wood wood_d", "wood wood_l wood_d", "wood_d wood_m wood_d")))
        for e in (-1, 1):
            bx(r, (.2, .03, .14), (e * .47, .092, z), "rust")
    for e in (-1, 1):
        prismz(r, [(e * .47 - .06, .085), (e * .47 + .06, .085), (e * .47 + .02, .105), (e * .47 + .045, .125), (e * .47 + .03, .15), (e * .47 - .03, .15), (e * .47 - .045, .125), (e * .47 - .02, .105)],
               z0, z1, "iron iron_l iron_d", tone=lambda i: 1 if i == 4 else (2 if i in (0, 1, 7) else 0))


@prop("Mine_Rail_4", (1.4, .15, 4), 420)
def rail(r):
    track(r, -2, 2, 5, 2)
    g = random.Random(5)
    chips(r, [(g.uniform(-.3, .3), -.03, z + g.uniform(-.1, .1)) for z in (-1.2, -.4, .4, 1.2)] + [(.62, -.03, -1.15), (-.61, -.03, .42)], 6, "gravel path rock_l", (.07, .12))


@prop("Mine_RailEnd", (1.6, 1, 1), 520)
def rail_end(r):
    """Buffer stop, its face to -z."""
    for e in (-1, 1):
        beam(r, (e * .47, 0, -.12), (e * .47, 1.0, -.12), .2, .2, up=(0, 0, 1))
        beam(r, (e * .47, .08, .42), (e * .47, .72, -.06), .17, .17, "wood_m wood_l wood_d")
        c(r, .13, .12, (e * .47, .72, -.42), "iron_l", 8, "z")
        c(r, .07, .16, (e * .47, .72, -.34), "iron_d", 6, "z")
    beam(r, (-.8, .72, -.27), (.8, .72, -.27), .18, .3, "powder rust_l powder_d")
    art(r, (0, .72, -.36), (0, 0, -1), [[(x - .13, -.1), (x + .02, -.1), (x + .13, .1), (x - .02, .1)] for x in (-.2, .1, .4 - .12)], "bone")
    beam(r, (-.72, .06, .4), (.72, .06, .4), .2, .14, "wood_d wood wood_d")
    rock(r, (-.05, 0, .28), (.62, .42, .4), 41, 6)
    rock(r, (.12, 0, .02), (.45, .24, .32), 42, 5)
    for e in (-1, 1):
        prismz(r, [(e * .47 - .05, 0), (e * .47 + .05, 0), (e * .47 + .035, .15), (e * .47 - .035, .15)], -.49, -.2, "iron iron_l", tone=lambda i: 1 if i == 2 else 0)
    col(r, "Stop", (1.6, 1, .8), (0, .5, 0))


@prop("Mine_Cart", (1.3, 1.24, 2), 900)
def cart(r):
    cart_frame(r)
    tub(r)
    chips(r, [(-.12, .44, .2), (.14, .44, -.25), (.05, .44, .45)], 3, "rock_l rock ore")
    col(r, "Cart", (1.3, 1.25, 1.9), (0, .62, 0))
    NOTES["Mine_Cart"] = "runs along z; on Mine_Rail_4 at y +.15"


@prop("Mine_CartOre", (1.3, 1.5, 2), 1100)
def cart_ore(r):
    cart_frame(r)
    tub(r)
    heap(r, .74, .3, "rock rock_l rock_m", 9, 9, 3, (0, 1.02, 0), .7, 1.06)
    for i, (x, z, w) in enumerate(((-.2, -.42, .42), (.22, -.1, .46), (-.2, .24, .44), (.18, .5, .36))):
        rock(r, (x, 1.1, z), (w, w * .72, w), 51 + i, 5)
    for i, (x, y, z) in enumerate(((.12, 1.24, -.5), (-.3, 1.2, -.08), (.03, 1.3, .16), (-.05, 1.22, .62))):
        bx(r, (.17, .15, .16), (x, y, z), ("ore_l", "ore", "ore_l", "ore")[i], rot=(20 * i, 35 * i, 15), taper=.6)
    col(r, "Cart", (1.3, 1.35, 1.9), (0, .67, 0))


@prop("Mine_CartTipped", (2.35, 1.28, 2.0), 1200, centre=False)
def cart_tipped(r):
    """On its side, wheels to +x, the load runs out to -x."""
    p = grp("set", r, (.46, .62, 0), rot=(0, 0, 82))
    q = grp("set", p, (0, -.62, 0))
    cart_frame(q)
    tub(q)
    heap(r, .62, .42, "rock rock_l rock_m", 19, 8, 3, (-.72, 0, -.02), .75, 1.2)
    for i, (x, z, w) in enumerate(((-1.0, -.4, .4), (-1.02, .25, .36), (-.62, -.6, .3), (-.72, .1, .42))):
        rock(r, (x, .0 if i < 3 else .28, z), (w, w * .7, w), 61 + i, 5)
    for x, y, z in ((-.9, .27, -.12), (-.66, .33, -.25), (-1.12, .08, -.08)):
        bx(r, (.16, .14, .15), (x, y, z), "ore_l", rot=(20, 40, 10), taper=.6)
    col(r, "Cart", (1.5, 1.25, 1.9), (.25, .62, 0))
    _qp.recentre(r)


@prop("Mine_Loco", (1.4, 1.9, 3.1), 1500)
def loco(r):
    """Battery engine. It runs on nobody's order; the light is always first."""
    cart_wheels(r, .47, (-.85, .75), .22)
    beam(r, (0, .5, -1.4), (0, .5, 1.4), 1.02, .3, IR, ch=.12)
    for e in (-1, 1):
        beam(r, (-.66, .46, e * 1.43), (.66, .46, e * 1.43), .16, .34, "powder rust_l powder_d")
        for x in (-.4, .4):
            c(r, .1, .07, (x, .46, e * 1.53), "iron_l", 8, "z")
        beam(r, (e * .55, .42, -1.38), (e * .55, .42, 1.38), .1, .14, "iron_d iron iron_d")
    art(r, (0, .46, -1.51), (0, 0, -1), [[(x - .09, -.1), (x + .01, -.1), (x + .09, .1), (x - .01, .1)] for x in (-.18, 0, .18)], "bone", .015)
    b(r, (1.16, .62, 1.62), (0, .93, -.5), "loco_d loco loco_l", bevel=.07)            # battery box
    for z in (-.95, -.5, -.05):
        bx(r, (1.22, .5, .07), (0, .93, z), "loco_d")
        bx(r, (1.0, .05, .3), (0, 1.25, z), "loco_d")
    for x in (-.35, .35):
        c(r, .06, .12, (x, 1.3, -1.12), "brass_l", 6)
    c(r, .25, .2, (0, 1.12, -1.33), "brass", 10, "z")                                 # head lamp
    c(r, .27, .05, (0, 1.12, -1.42), "brass_l", 10, "z")
    c(r, .2, .06, (0, 1.12, -1.435), "lamp", 10, "z")
    bx(r, (.5, .08, .2), (0, .9, -1.34), "iron_d")
    # driver's stand at +z: back plate, low sides, roof on four bars
    beam(r, (-.55, .98, 1.32), (.55, .98, 1.32), .1, .72, "loco loco_l loco_d")
    for e in (-1, 1):
        beam(r, (e * .55, .85, .38), (e * .55, .85, 1.3), .08, .46, "loco loco_l loco_d")
        for z in (.36, 1.3):
            s(r, (e * .55, .7, z), (e * .55, 1.8, z), .07, "iron")
    b(r, (1.36, .1, 1.2), (0, 1.83, .83), "iron_d iron iron_l", bevel=.03)
    for z in (.55, 1.1):
        bx(r, (1.4, .04, .08), (0, 1.88, z), "rust")
    bx(r, (.44, .22, .34), (0, .72, .95), "iron_d")
    bx(r, (.5, .12, .4), (0, .84, .95), "cloth_r")
    bx(r, (.5, .3, .12), (0, 1.02, 1.13), "cloth_r")
    s(r, (.2, .6, .42), (.26, 1.3, .5), .04, "iron_l")
    bolt(r, (.265, 1.32, .5), "y", .06, "powder", .1)
    c(r, .08, .1, (-.42, 1.3, -.78), "brass_l", 8, r2=.04)                          # the bell one hears
    col(r, "Loco", (1.4, 1.35, 3), (0, .67, 0))
    NOTES["Mine_Loco"] = "front -z, head lamp (0, 1.12, -1.45); on the rail at y +.15"


# ================================================================ lift hall

@prop("Mine_Lift", (4, 6, 4), 3500)
def lift_(r):
    """Head frame with the sheave on top, the cage below it (Anim_Cage), its gate pushed open to -z."""
    P = 1.78
    for x in (-1, 1):
        for z in (-1, 1):
            beam(r, (x * P, 0, z * P), (x * 1.5, 5.1, z * 1.5), .3, .3, up=(0, 0, 1))
            b(r, (.44, .18, .44), (x * P, .09, z * P), "stone_d stone stone_l")
            bx(r, (.36, .1, .36), (x * 1.68, 1.8, z * 1.68), "iron")
        q = lambda y: P - .28 * y / 5.1
        for y in (2.0, 3.4, 4.75):                                      # sides: rails and crosses
            beam(r, (x * q(y), y, -q(y)), (x * q(y), y, q(y)), .18, .2, "wood_m wood_l wood_d")
        for y0, y1 in ((.35, 1.9), (2.1, 3.3), (3.5, 4.65)):
            s(r, (x * q(y0), y0, -q(y0)), (x * q(y1), y1, q(y1)), .12, "wood")
            s(r, (x * (q(y0) + .03), y0, q(y0)), (x * (q(y1) + .03), y1, -q(y1)), .1, "wood_d")
    for z in (-1, 1):
        for y in (3.4, 4.75) if z < 0 else (2.0, 3.4, 4.75):
            w = P - .28 * y / 5.1
            beam(r, (-w - .12, y, z * w), (w + .12, y, z * w), .2, .24, "wood_m wood_l wood_d")
    s(r, (-1.75, .4, 1.75), (1.6, 3.3, 1.6), .12, "wood")
    s(r, (1.75, .4, 1.78), (-1.6, 3.3, 1.63), .1, "wood_d")
    for e in (-1, 1):                                                   # knees at the entrance
        beam(r, (e * 1.64, 2.75, -1.62), (e * .95, 3.36, -1.62), .15, .15, "wood_m wood_l wood_d")
    # platform with the sheave
    for i, z in enumerate((-1.36, -.95, 1.02, 1.38)):
        plank(r, (3.5 + (i % 2) * .12, .09, .36), (0, 5.14, z), 70 + i)
    for e in (-1, 1):
        plank(r, (.9, .09, 1.74), (e * 1.2, 5.127, .03), 77 + e)
        beam(r, (e * .32, 5.2, -1.0), (e * .32, 5.2, 1.2), .16, .16, IR)
        s(r, (e * .32, 5.2, -.2), (e * .3, 5.5, .4), .1, "iron")
        s(r, (e * .32, 5.2, 1.0), (e * .3, 5.5, .4), .1, "iron")
        bx(r, (.14, .2, .24), (e * .3, 5.48, .4), "iron_l")
    c(r, .06, .8, (0, 5.48, .4), "iron_l", 6, "x")
    rev(r, [(-.09, .52), (-.04, .44), (.04, .44), (.09, .52)], (0, 5.48, .4), "rust rust_l rust_d", 16, axis="x", tone=lambda j, i: (1, 2, 1)[j] if j < 3 else 0)
    art(r, (-.095, 5.48, .4), (-1, 0, 0), [bar(math.cos(a) * .1, math.sin(a) * .1, math.cos(a) * .42, math.sin(a) * .42, .08) for a in (.3, .3 + TAU / 3, .3 + 2 * TAU / 3)], "iron_d")
    s(r, (0, 2.96, -.03), (0, 5.5, -.03), .07, "rope")
    for x in (-1.45, 1.45):                                              # lamps that call one here
        s(r, (x, 3.3, -1.66), (x, 3.3, -1.98), .05, "iron")
        lantern(r, (x, 2.86, -1.84), .85)
    b(r, (1.5, .42, .08), (0, 3.92, -1.62), "wood_d wood_d wood", bevel=0)
    text_(r, "LIFT", (0, 3.92, -1.66), .17, "bone_l")
    for x in (-.6, .6):
        s(r, (x, 3.5, -1.6), (x, 3.92, -1.6), .06, "iron_d")
    # floor of the shaft
    flat(r, [([(-1.3, -1.25), (1.3, -1.25), (1.3, 1.25), (-1.3, 1.25)], "black")], .012)      # the shaft, seen when the cage is up
    for i, z in enumerate((-1.68, -1.4, 1.42)):
        plank(r, (3.1 - i * .06, .07, .25), (0, .035, z), 80 + i, ("wood_d", "wood", "wood_d")[i])
    for e in (-1, 1):
        plank(r, (.2, .07, 2.5), (e * 1.42, .035, 0), 84, "wood_m")
    # cage
    k = grp("Anim_Cage", r, (0, 0, 0))
    b(k, (2.44, .14, 2.3), (0, .07, 0), "iron_d iron_d iron", bevel=0)
    for x in (-1, 1):
        for z in (-1, 1):
            beam(k, (x * 1.15, .1, z * 1.08), (x * 1.15, 2.42, z * 1.08), .13, .13, IR, up=(0, 0, 1))
        for y in (.62, 1.15):
            s(k, (x * 1.15, y, -1.05), (x * 1.15, y, 1.05), .07, "iron_l")
        for z in (-.55, 0, .55):
            s(k, (x * 1.15, .1, z), (x * 1.15, 2.4, z), .045, "iron")
        # the gate, folded to the sides
        for i in range(4):
            s(k, (x * (1.0 - i * .1), .14, -1.13 - (i % 2) * .05), (x * (1.0 - i * .1), 2.1, -1.13 - (i % 2) * .05), .05, "brass" if i == 3 else "brass_d")
        for y in (.55, 1.25, 1.95):
            s(k, (x * 1.16, y, -1.14), (x * .66, y, -1.14), .05, "brass_d")
    for x in (-.77, -.38, 0, .38, .77):
        s(k, (x, .1, 1.08), (x, 2.4, 1.08), .045, "iron")
    for y in (.62, 1.15):
        s(k, (-1.15, y, 1.08), (1.15, y, 1.08), .07, "iron_l")
    prismz(k, [(-1.26, 2.38), (1.26, 2.38), (1.26, 2.46), (0, 2.68), (-1.26, 2.46)], -1.2, 1.2, "rust rust_l rust_d", tone=lambda i: (2, 0, 1, 0, 0)[i])
    for z in (-.8, 0, .8):
        for e in (-1, 1):
            s(k, (e * 1.27, 2.475, z), (0, 2.7, z), .07, "rust_d")
    for e in (-1, 1):
        s(k, (0, 2.95, -.03), (e * .5, 2.52, -.03), .06, "iron_l")
    c(k, .1, .16, (0, 2.94, -.03), "iron_l", 6)
    c(k, .11, .17, (0, 2.33, 0), "lamp", 8)
    c(k, .16, .05, (0, 2.4, 0), "brass", 8)
    col(r, "Left", (.35, 4, 3.8), (-1.75, 2, 0))
    col(r, "Right", (.35, 4, 3.8), (1.75, 2, 0))
    col(r, "Back", (3.2, 4, .35), (0, 2, 1.75))
    NOTES["Mine_Lift"] = "Anim_Cage (origin: bottom middle of the cage, on the ground) moves along y (2 m until it meets the platform); lamps (+-1.45, 3.05, -1.84) and in the cage (0, 2.4, 0)"


def text_(r, line, at, size, key):
    return _qp.text(r, line, at, (0, 0, -1), size, key)


@prop("Mine_Winch", (3, 2.2, 2.4), 1500)
def winch(r):
    """Hoist: the drum in its trestles, the big gear on the right, the brake on the left."""
    for z in (-.85, .85):
        beam(r, (-1.5, .1, z), (1.5, .1, z), .24, .2, "wood_d wood wood_d")
    for x in (-1.05, .85):
        beam(r, (x, .14, -1.2), (x, .14, 1.2), .22, .2)
        for e in (-1, 1):
            beam(r, (x, .2, e * .9), (x, 1.3, e * .12), .18, .18, "wood_m wood_l wood_d")
        bx(r, (.26, .3, .4), (x, 1.32, 0), "iron")
        bolt(r, (x, 1.5, 0), "y", .08)
    d = grp("Anim_Drum", r, (0, 1.32, 0))
    c(d, .07, 2.62, (.05, 0, 0), "iron_l", 6, "x")
    c(d, .42, 1.5, (-.1, 0, 0), "wood", 12, "x")
    for x in (-.86, .66):
        c(d, .72, .1, (x, 0, 0), "rust", 14, "x")
        c(d, .5, .13, (x, 0, 0), "rust_l", 10, "x")
    for i in range(7):                                                # rope in turns
        hoop(d, .47, .1, (-.68 + i * .18, 0, 0), "rope" if i % 2 else "bone_d", 12, 4, "x")
    c(d, .86, .1, (1.18, 0, 0), "iron", 16, "x")
    c(d, .62, .14, (1.18, 0, 0), "iron_d", 12, "x")
    for i in range(16):
        a = TAU * (i + .5) / 16
        bx(d, (.1, .12, .15), (1.18, math.cos(a) * .86, math.sin(a) * .86), "iron_l", rot=(math.degrees(a), 0, 0))
    beam(r, (1.18, .12, -.95), (1.18, .7, -.95), .3, .3, IR, up=(0, 0, 1))
    c(r, .2, .16, (1.18, .72, -.98), "brass", 9, "x")
    # rope down to the shaft
    s(r, (-.5, 1.72, -.3), (-.5, .12, -1.08), .07, "rope")
    c(r, .12, .1, (-.5, .24, -1.0), "iron_l", 8, "x")
    # brake and lamp hook
    s(r, (-1.36, .2, -.5), (-1.36, 1.7, -.75), .08, "iron")
    bolt(r, (-1.36, 1.72, -.755), "y", .09, "powder", .16)
    bx(r, (.4, .28, .5), (-1.3, .34, -.5), "iron_d")
    b(r, (.9, .5, .5), (-.1, .42, .62), "loco_d loco loco_l", bevel=.05)
    c(r, .16, .5, (.55, .46, .62), "iron_d", 8, "x")
    col(r, "Winch", (3, 2, 2.2), (0, 1, 0))
    NOTES["Mine_Winch"] = "Anim_Drum turns around x at (0, 1.32, 0)"


@prop("Mine_Bell", (.8, 2.2, .8), 520, centre=False)
def bell(r):
    beam(r, (0, 0, .24), (0, 2.2, .24), .2, .2, up=(0, 0, 1))
    b(r, (.78, .16, .5), (0, .08, .14), "stone_d stone stone_l", bevel=0)
    beam(r, (0, 2.06, .34), (0, 2.06, -.4), .13, .14, "wood_m wood_l wood_d")
    s(r, (0, 1.6, .16), (0, 2.02, -.12), .08, "wood_d")
    bx(r, (.24, .07, .24), (0, 1.85, .24), "iron")
    k = grp("Anim_Bell", r, (0, 1.98, -.16))
    c(k, .035, .14, (0, -.05, 0), "iron_l", 6)
    rev(k, [(-.52, .27), (-.48, .28), (-.42, .22), (-.22, .17), (-.13, .1), (-.1, 0)], (0, 0, 0), "brass brass_l brass_d", 10, tone=lambda j, i: (1, 1, 0, 0, 1)[min(j, 4)] if i % 3 else 2)
    c(k, .06, .1, (0, -.55, 0), "iron_d", 6)
    s(k, (0, -.56, 0), (0, -1.05, 0), .035, "rope")
    c(k, .045, .12, (0, -1.08, 0), "cloth_r", 6)
    bx(r, (.26, .32, .04), (0, 1.25, .125), "bone_d")
    art(r, (0, 1.25, .105), (0, 0, -1), [bar(-.07, .09, .07, .09, .03), bar(-.07, .02, .05, .02, .03), bar(-.07, -.05, .07, -.05, .03)], "rust_d")
    col(r, "Post", (.5, 2.2, .5), (0, 1.1, .2))
    NOTES["Mine_Bell"] = "Anim_Bell swings around x or z at (0, 1.98, -.16)"


# ================================================================ crystals, mushrooms, rock

@prop("Mine_CrystalBig", (3, 3.2, 3), 900, centre=False)
def crystal_big(r):
    for i, (x, z, w, h, d) in enumerate(((.1, .25, 2.1, .62, 1.9), (-.85, -.5, 1.1, .42, 1.0), (.85, -.55, 1.05, .36, 1.0), (-.95, .75, .9, .4, .9))):
        rock(r, (x, 0, z), (w, h, d), 101 + i, 6)
    for i, (x, z, tx, ty, tz, q, v) in enumerate(((.1, .25, .22, 3.2, .4, .46, 0), (-.5, .1, -1.0, 2.3, .1, .33, 0), (.62, .15, 1.3, 1.95, .1, .3, 0), (.1, -.35, .1, 1.7, -.85, .28, 1),
                                                    (-.3, .75, -.55, 1.9, 1.3, .26, 1), (.6, .75, 1.1, 1.5, 1.32, .24, 0), (-.8, -.45, -1.3, 1.15, -.9, .22, 0), (.8, -.55, 1.2, 1.0, -1.15, .19, 1), (-.25, -.8, -.4, .9, -1.35, .15, 0))):
        shard(r, (x, .12, z), (tx, ty, tz), q, 110 + i, bool(v))
    col(r, "Crystal", (2.2, 2.4, 2), (0, 1.2, .1))
    NOTES["Mine_CrystalBig"] = "light (0, 1.6, -.2)"


@prop("Mine_CrystalMid", (1.6, 1.6, 1.6), 520, centre=False)
def crystal_mid(r):
    rock(r, (0, 0, .05), (1.25, .36, 1.1), 121, 6)
    rock(r, (-.45, 0, -.45), (.55, .22, .5), 122, 5)
    for i, (x, z, tx, ty, tz, q, v) in enumerate(((.05, .1, .12, 1.6, .2, .25, 0), (-.25, .05, -.62, 1.1, 0, .18, 1), (.32, .0, .72, .95, -.1, .17, 0), (.0, -.28, -.05, .8, -.7, .14, 0), (.15, .45, .3, .85, .75, .13, 1))):
        shard(r, (x, .08, z), (tx, ty, tz), q, 130 + i, bool(v))
    col(r, "Crystal", (1.1, 1.3, 1.1), (0, .65, 0))


@prop("Mine_CrystalSmall", (.7, .6, .62), 260, centre=False)
def crystal_small(r):
    rock(r, (0, 0, 0), (.55, .16, .5), 141, 5)
    for i, (x, z, tx, ty, tz, q, v) in enumerate(((0, .03, .05, .6, .06, .11, 0), (-.1, 0, -.34, .42, -.05, .08, 0), (.12, 0, .36, .36, .0, .075, 1), (.02, -.1, .02, .32, -.36, .07, 0))):
        shard(r, (x, .03, z), (tx, ty, tz), q, 150 + i, bool(v), 5)


@prop("Mine_Mushrooms", (1.2, .6, 1.2), 620, centre=False)
def mushrooms(r):
    splat(r, 0, 0, .5, "ground", .014, 4, 9)
    rock(r, (.28, 0, .3), (.42, .16, .36), 161, 5)
    for i, (x, z, h, q, lx, lz) in enumerate(((-.05, .1, .5, .28, -.04, .0), (-.36, -.1, .34, .2, -.05, -.02), (.3, -.12, .38, .21, .05, -.03), (.02, -.4, .24, .15, 0, -.03), (-.28, .4, .26, .16, -.04, .04), (.44, .26, .22, .12, .02, .02), (-.17, -.36, .13, .08, 0, 0))):
        limb(r, [(x, 0, z), (x + lx, h, z + lz)], (q * .32, q * .22), "stem", 5)
        top = (x + lx, h - q * .12, z + lz)
        n = 8 if q > .19 else 6
        rev(r, [(-q * .05, q * .98), (q * .12, q * .95)], top, "fungus_d", n)
        rev(r, [(q * .1, q * 1.0), (q * .42, q * .72), (q * .62, 0)], top, "fungus", n)
        if q > .19:
            for j in range(3):
                a = TAU * j / 3 + i + 2
                bx(r, (q * .22, q * .08, q * .22), (top[0] + math.cos(a) * q * .56, top[1] + q * .5, top[2] + math.sin(a) * q * .56), "fungus_l",
                   rot=(math.degrees(math.sin(a) * .55), 0, -math.degrees(math.cos(a) * .55)))
    NOTES["Mine_Mushrooms"] = "light (0, .5, 0)"


@prop("Mine_RockBig", (2.6, 1.9, 2.3), 320, centre=False)
def rock_big(r):
    rock(r, (-.15, 0, .15), (2.1, 1.9, 1.75), 171, 6, tilt=.3)
    rock(r, (.75, 0, -.25), (1.05, 1.05, 1.3), 172, 5, tilt=.4)
    rock(r, (-.75, 0, -.65), (.95, .6, .85), 173, 5)
    rock(r, (.3, 0, -.9), (.5, .28, .45), 174, 5)
    col(r, "Rock", (2.3, 1.9, 1.9), (0, .95, 0))


@prop("Mine_RockMid", (1.5, 1.1, 1.35), 220, centre=False)
def rock_mid(r):
    rock(r, (-.08, 0, .1), (1.25, 1.1, 1.05), 181, 6, tilt=.35)
    rock(r, (.45, 0, -.3), (.58, .5, .7), 182, 5)
    rock(r, (-.45, 0, -.45), (.45, .26, .4), 183, 5)
    col(r, "Rock", (1.3, 1.1, 1.15), (0, .55, 0))


@prop("Mine_RockSmall", (.7, .5, .62), 120, centre=False)
def rock_small(r):
    rock(r, (-.03, 0, .04), (.6, .5, .5), 191, 6, tilt=.3)
    rock(r, (.2, 0, -.17), (.28, .2, .26), 192, 5)


@prop("Mine_Stalagmites", (1.65, 2, 1.55), 520, centre=False)
def stalagmites(r):
    for i, (x, z, h, q) in enumerate(((.1, .2, 2.0, .42), (-.5, -.05, 1.25, .3), (.55, -.25, .95, .27), (-.15, -.55, .62, .22), (.5, .6, .72, .22), (-.6, .58, .5, .19))):
        g = random.Random(200 + i)
        n = 7 if i < 3 else 6
        rings = [(0, q), (h * .1, q * .82), (h * .32, q * .58), (h * .4, q * .62), (h * .68, q * .3), (h * .74, q * .33), (h, 0)]
        lean = (g.uniform(-.06, .06), g.uniform(-.06, .06))
        verts, faces, tones = [], [], []
        for k, (y, w) in enumerate(rings[:-1]):
            for j in range(n):
                a = TAU * (j + g.uniform(-.12, .12)) / n
                verts.append((x + lean[0] * y + math.cos(a) * w * g.uniform(.9, 1.08), y, z + lean[1] * y + math.sin(a) * w * g.uniform(.9, 1.08)))
        verts.append((x + lean[0] * h, h, z + lean[1] * h))
        for k in range(5):
            for j in range(n):
                e = (j + 1) % n
                faces.append([k * n + j, k * n + e, (k + 1) * n + e, (k + 1) * n + j])
                tones.append(2 if k in (2, 4) else (g.choice((0, 1, 3)) if k else 1))
        for j in range(n):
            faces.append([5 * n + j, 5 * n + (j + 1) % n, len(verts) - 1])
            tones.append(4 if j % 2 else 2)
        mesh(r, verts, faces, "rock_m rock rock_l rock_d rock_h", tones)
    rock(r, (0, 0, 0), (1.35, .16, 1.25), 209, 7)
    col(r, "Stone", (1.3, 1.5, 1.2), (0, .75, 0))


@prop("Mine_ArenaRock", (4, 3.2, 4), 700, centre=False)
def arena_rock(r):
    """Cover for the whole fight: tall, light on top, split by a seam of copper."""
    k = "stone_d stone stone_h stone_l"
    rock(r, (-.35, 0, .3), (2.7, 3.2, 2.7), 211, 7, k, tilt=.24, top=.72)
    rock(r, (.95, 0, -.15), (1.75, 2.35, 2.3), 212, 6, k, tilt=.35, top=.7)
    rock(r, (-1.05, 0, -.85), (1.5, 1.6, 1.6), 213, 6, k, tilt=.4)
    rock(r, (.35, 0, -1.3), (1.25, .95, 1.1), 214, 5, k, tilt=.4)
    rock(r, (1.15, 0, 1.2), (1.4, 1.35, 1.35), 215, 5, k)
    rock(r, (-1.3, 0, 1.15), (1.2, 1.0, 1.3), 216, 5, k)
    for i, (x, z, w) in enumerate(((1.6, -1.35, .55), (-.45, -1.75, .45), (-1.75, -.1, .5), (1.75, .5, .45))):
        rock(r, (x, 0, z), (w, w * .6, w), 220 + i, 5)
    col(r, "Rock", (3.4, 3.2, 3.4), (0, 1.6, 0))


def tally(cx, cy, w, h, t):
    """Four strokes and one across, as somebody scratches them who counts days or men."""
    return [bar(cx + (i - 1.5) * w / 4, cy - h / 2 + (i % 2) * h * .07, cx + (i - 1.5) * w / 4 + (.012 if i % 2 else -.01), cy + h / 2 - (i % 3) * h * .05, t) for i in range(4)] + \
           [bar(cx - w * .56, cy - h * .3, cx + w * .56, cy + h * .32, t)]


@prop("Mine_EternalStone", (2.6, 2.8, 2.6), 760, centre=False)
def eternal_stone(r):
    """Breaks out of the ground: a grave without a name, but somebody has counted on it."""
    k = "stone_d stone stone_h stone_l"
    # the slab: broad, thick, shoulders cut, one corner gone
    prof = [(-1.02, 0), (1.02, 0), (1.0, 2.0), (.72, 2.52), (.2, 2.8), (-.5, 2.72), (-.94, 2.2)]
    zf, zb = -.62, .72
    n = len(prof)
    q = .12
    v = [(x * (1 - q / 1.1), max(0, y - (q if y > 1 else 0)), zf) for x, y in prof] + [(x, y, zf + q) for x, y in prof] + [(x, y, zb - q) for x, y in prof] + [(x * (1 - q / 1.1), max(0, y - (q if y > 1 else 0)), zb) for x, y in prof]
    f, t = [], []
    for lv in range(3):
        for i in range(n):
            f.append([lv * n + i, lv * n + (i + 1) % n, (lv + 1) * n + (i + 1) % n, (lv + 1) * n + i])
            t.append(2 if lv != 1 else (2 if i in (2, 3, 4) else (3 if i == 5 else 0)))
    f += [list(range(n)), list(range(3 * n, 4 * n))]
    t += [1, 0]
    mesh(r, v, f, k, t)
    # tally marks on the front and on the shoulder that looks at the camera
    marks = [p for a, y in ((-.5, 1.95), (.08, 2.02), (-.52, 1.38), (.1, 1.42), (.62, 1.4)) for p in tally(a, y, .42, .42, .05)]
    marks += [bar(x, .92, x + .01, 1.12, .05) for x in (-.62, -.5, -.38)]
    art(r, (0, 0, zf), (0, 0, -1), marks, "bone_l", .02)
    art(r, (0, 0, zf), (0, 0, -1), [[(.62, 2.3), (.72, 2.26), (.5, 1.9), (.56, 1.72), (.42, 1.86)]], "stone_d", .012)
    side = [p for z, y in ((-.02, 1.5), (-.02, .95)) for p in tally(z, y, .46, .38, .05)]
    side += [bar(z, 1.84, z + .01, 2.04, .05) for z in (-.14, -.02, .1)]                       # 41 in all
    art(r, (-1.0, 0, .05), (-1, -.035, 0), side, "bone_l", .035)
    # the ground it broke through
    for i in range(9):
        a = TAU * (i + .2) / 9
        w = (.75, .6, .85, .62, .8, .58, .82, .66, .7)[i]
        rock(r, (math.cos(a) * .96, 0, math.sin(a) * .96), (w, (.5, .34, .62, .42, .55, .3, .58, .4, .5)[i], w * .9), 231 + i, 5, lean=(math.cos(a) * .1, math.sin(a) * .1))
    col(r, "Stone", (2.2, 2.8, 2.0), (0, 1.4, 0))


@prop("Mine_OrePile", (3, 1.3, 3), 760, centre=False)
def ore_pile(r):
    heap(r, 1.55, 1.08, "rock rock_l rock_m rock_d", 23, 12, 4, (0, 0, .05), 1, 1, .14, 1.15)
    g = random.Random(6)
    for i in range(11):
        a, q = TAU * i / 11 + g.uniform(-.2, .2), g.uniform(.25, 1.18)
        w = g.uniform(.3, .52)
        rock(r, (math.cos(a) * q, max(0, 1.0 * (1 - q / 1.42) - .08), math.sin(a) * q), (w, w * .75, w), 240 + i, 5, "rock_d rock rock_l rock_m" if i % 3 else "rock_d rock_m rock_h rock_l")
    for i in range(9):
        a, q = TAU * i / 9 + .3, g.uniform(.2, .95)
        bx(r, (.2, .18, .19), (math.cos(a) * q, 1.12 * (1 - q / 1.42) + .1, math.sin(a) * q), "ore_l" if i % 2 else "ore", rot=(g.uniform(0, 40), g.uniform(0, 90), 20), taper=.6)
    rock(r, (0, .92, .05), (.6, .38, .55), 239, 5, "rock_d rock_m rock_h rock_l")
    s(r, (.62, .35, -.95), (1.02, 1.12, -.55), .06, "wood_l")                          # somebody meant to come back
    hull(r, [(.45, .1, -1.15), (.62, .06, -1.02), (.55, .42, -1.05), (.72, .4, -.92), (.56, .2, -1.16), (.64, .3, -.94)], "iron_d iron iron_l")
    col(r, "Pile", (2.2, 1.0, 2.2), (0, .5, 0))


# ================================================================ machines

@prop("Mine_StampMill", (5, 3.8, 2.7), 3000, centre=False)
def stamp_mill(r):
    """Five iron stamps, one of them still up. It has crushed nothing for years, and one hears it anyway."""
    for x in (-2.0, .0, 1.62):
        beam(r, (x, 0, .1), (x, 3.55, .1), .3, .34, up=(0, 0, 1))
        beam(r, (x, .12, -.95), (x, .12, 1.12), .36, .24, "wood_d wood wood_d")
        beam(r, (x, .2, 1.05), (x, 2.7, .22), .2, .2, "wood_m wood_l wood_d")
    for y, h in ((3.62, .32), (2.35, .26)):
        beam(r, (-2.25, y, .1 if y > 3 else -.12), (1.85, y + .02, .1 if y > 3 else -.12), .34, h)
    beam(r, (-2.2, 1.45, -.14), (1.8, 1.45, -.14), .22, .2, "wood_m wood_l wood_d")
    for x in (-2.0, 0, 1.62):
        for y in (1.45, 2.35):
            bolt(r, (x, y, -.29 if y > 2 else -.26), "z", .06)
    # mortar box
    b(r, (3.3, .62, .9), (-.19, .42, -.32), "iron_d iron_d iron", bevel=.05)
    beam(r, (-1.9, .74, -.78), (1.5, .74, -.78), .12, .14, RU)
    prism(r, [(-.7, .62), (-1.12, .3), (-1.12, .2), (-.7, .46)], 1.45, (-.19, 0, 0), "wood_m")          # apron for the slurry
    for x in (-1.5, 1.12):
        s(r, (x, 0, -1.1), (x, .26, -1.08), .1, "wood_d")
    xs = [-1.6, -1.1, -.6, .45, .95]
    for i, x in enumerate(xs):
        up = (.0, .28, .05, .42, .12)[i]
        c(r, .065, 2.55, (x, 2.1 + up - .12, -.32), "iron_l", 6)
        c(r, .17, .5, (x, .86 + up, -.32), "iron", 8)
        c(r, .185, .1, (x, .68 + up, -.32), "rust_l", 8)
        c(r, .15, .16, (x, 1.98 + up * .6, -.32), "rust", 8)
    # cam shaft with cams and the bull wheel at +x
    c(r, .1, 4.4, (.15, 1.9, .42), "iron_l", 8, "x")
    for i, x in enumerate(xs):
        a = i * 1.35
        bx(r, (.12, .62, .16), (x + .02, 1.9, .42), "rust_d", rot=(math.degrees(a), 0, 0), taper=.7)
    w = 2.12
    rev(r, [(-.09, 1.18), (.09, 1.18), (.09, .98), (-.09, .98)], (w, 1.9, .42), "wood wood_d wood_l", 18, axis="x", closed=True, tone=lambda j, i: (2, 1, 1, 0 if i % 3 else 1)[j])
    c(r, .22, .3, (w, 1.9, .42), "iron", 8, "x")
    for i in range(6):
        a = TAU * i / 6 + .2
        s(r, (w, 1.9 + math.cos(a) * .15, .42 + math.sin(a) * .15), (w, 1.9 + math.cos(a) * 1.02, .42 + math.sin(a) * 1.02), .1, "wood_m")
    beam(r, (2.38, 0, .42), (2.38, 1.98, .42), .2, .24, up=(0, 0, 1))
    beam(r, (2.38, .1, -.1), (2.38, .1, .95), .2, .18, "wood_d wood wood_d")
    # hopper behind
    for x in (-1.75, .45):
        s(r, (x, .2, 1.0), (x, 2.0, .75), .12, "wood_d")
    prism(r, [(1.1, 2.62), (1.1, 2.42), (.3, 1.32), (.18, 1.42)], 1.3, (-.95 + .3, 0, 0), "wood_d")
    lumps(r, [(-1.2, 1.95, .66), (-.5, 2.0, .7), (.2, 1.94, .66), (-.9, 2.2, .9), (-.2, 2.24, .92)], "rock_l ore rock_m", 8, (.26, .38))
    rock(r, (-2.2, 0, -.75), (.55, .4, .6), 251, 5)
    rock(r, (.3, 0, -.98), (.4, .24, .32), 252, 5)
    NOTES["Mine_StampMill"] = "moved to the middle of its footprint"
    col(r, "Mill", (4.2, 3.2, 1.8), (-.2, 1.6, 0))
    col(r, "Wheel", (.6, 3, 2.2), (2.2, 1.5, .35))
    _qp.recentre(r)


@prop("Mine_Conveyor", (1.2, 1.4, 5), 1200, centre=False)
def conveyor(r):
    """Stands still with its load on it. Rises to +z."""
    Y = lambda z: .66 + (z + 2.5) / 5 * .45
    for e in (-1, 1):
        beam(r, (e * .5, Y(-2.45), -2.45), (e * .5, Y(2.45), 2.45), .1, .22, IR)
        for z in (-1.9, 0, 1.9):
            s(r, (e * .5, Y(z), z), (e * .54, 0, z - .22), .09, "rust")
            s(r, (e * .5, Y(z), z), (e * .54, 0, z + .22), .09, "rust")
            bx(r, (.14, .05, .62), (e * .53, .025, z), "wood_d")
    for z in (-1.9, 0, 1.9):
        for e in (-1, 1):
            s(r, (-.53, .3, z + e * .15), (.53, .3, z + e * .15), .06, "rust_d")
    for z in (-2.32, 2.32):
        c(r, .17, .98, (0, Y(z), z), "iron_d", 10, "x")
        c(r, .1, 1.2, (0, Y(z), z), "iron_l", 8, "x")
    g = random.Random(3)
    zs = [-2.42 + 4.84 * i / 11 for i in range(12)]
    for i in range(11):                                              # the belt, sagging and patched
        z0, z1 = zs[i], zs[i + 1]
        o = skin(r, [([(-.42, Y(z0) + .16, z0), (0, Y(z0) + .12, z0), (0, Y(z1) + .12, z1), (-.42, Y(z1) + .16, z1)], "belt" if i % 2 else "belt_l", (0, 1, 0)),
                     ([(0, Y(z0) + .12, z0), (.42, Y(z0) + .16, z0), (.42, Y(z1) + .16, z1), (0, Y(z1) + .12, z1)], "belt" if i % 2 else "belt_l", (0, 1, 0))])
    s(r, (0, Y(-2.3) - .16, -2.3), (0, Y(2.3) - .16, 2.3), .84, "belt", .03)
    for z in (-1.3, -.55, .75, 1.35):
        c(r, .06, 1.0, (0, Y(z) + .06, z), "iron", 6, "x")
    for i in range(12):
        z, x = -2.0 + i * .34 + g.uniform(-.1, .1), g.uniform(-.2, .2)
        w = g.uniform(.2, .34)
        if i in (4, 8):
            bx(r, (.18, .16, .17), (x, Y(z) + .2, z), "ore_l", rot=(15, 40, 10), taper=.6)
        else:
            rock(r, (x, Y(z) + .1, z), (w, w * .8, w), 261 + i, 4)
    b(r, (.3, .34, .5), (.45, Y(2.1) - .1, 2.05), "loco_d loco loco_l", bevel=0)
    col(r, "Belt", (1.2, 1.3, 4.9), (0, .65, 0))


# ================================================================ bones

def rib(r, x, y, z, reach, seed, sg=-1, w=.13, broken=0.0, key="bone"):
    g = random.Random(seed)
    pts = [(x, y, z), (x + .05, y + .1, z + sg * reach * .42), (x + .12, y - .28 * y, z + sg * reach * .92), (x + .16, y * .34, z + sg * reach * 1.0), (x + .1, 0, z + sg * reach * .74)]
    rads = [w * .8, w, w * .95, w * .8, w * .4]
    if broken:
        pts, rads = pts[:3], [w * .8, w, w * .55]
    return limb(r, pts, rads, "bone_d bone bone_l", 5, tone=lambda k, i: g.choice((0, 1, 1, 2)))


@prop("Mine_Fossil", (9, 3, 3), 3500, centre=False)
def fossil(r):
    """An ancient lizard, half out of the wall: skull at -x, ribs to -z, the tail goes back into the rock at +x."""
    for i, (x, z, w, h, d) in enumerate(((-3.3, 1.0, 2.2, 2.2, 1.0), (-1.7, 1.02, 2.0, 2.9, .96), (0, 1.02, 2.0, 2.55, .96), (1.6, 1.0, 1.9, 3.0, 1.0), (3.3, .85, 2.3, 2.1, 1.3))):
        rock(r, (x, 0, z), (w, h, d), 271 + i, 6)
    for i, (x, z, w, h, d) in enumerate(((3.9, -.1, 1.2, .8, 1.3), (2.6, -.75, .9, .4, .8), (-4.0, .55, 1.0, .9, .9), (.55, -1.2, .55, .28, .5), (-1.2, -1.3, .45, .22, .4))):
        rock(r, (x, 0, z), (w, h, d), 281 + i, 5)
    # spine
    n = 15
    P = []
    for i in range(n):
        t = i / (n - 1)
        P.append((-2.35 + t * 6.0, 1.72 + math.sin(t * 2.6) * .42 - t * t * 1.35, .3 + math.sin(t * 5) * .1 - t * .1))
    for i, p in enumerate(P):
        k = 1.0 - .55 * max(0, i - 7) / 7
        yaw = 8 * math.sin(i)
        b(r, (.3 * k + .04, .32 * k, .34 * k), p, "bone_d bone bone_l", bevel=0, rot_y=yaw)
        if i < 13:
            hull(r, [(p[0] - .1 * k, p[1] + .1, p[2] - .05), (p[0] + .1 * k, p[1] + .1, p[2] - .05), (p[0] - .1 * k, p[1] + .1, p[2] + .05), (p[0] + .1 * k, p[1] + .1, p[2] + .05),
                     (p[0] + .12, p[1] + .52 * k, p[2] - .03), (p[0] + .2, p[1] + .5 * k, p[2] + .03)], "bone_d bone_d bone_l")
    limb(r, [(P[0][0] - .3, P[0][1] - .05, P[0][2])] + P[::2], [.1] + [.11 - .006 * i for i in range(8)], "bone_d", 5)
    for i in range(8):
        reach = 1.35 * math.sin(.75 + i * .24)
        rib(r, P[i + 1][0], P[i + 1][1], P[i + 1][2] - .05, reach + .12, 300 + i, broken=1.0 if i == 4 else 0)
    # the broken one lies below
    limb(r, [(.1, .1, -1.32), (.5, .16, -1.1), (.95, .1, -1.05)], (.06, .11, .09), "bone", 5)
    # tail
    limb(r, [P[-1], (3.95, .72, .05), (4.3, .58, .2)], (.12, .09, .05), "bone_d", 5)
    # fore leg with claws
    limb(r, [(-1.95, 1.5, .1), (-1.85, .9, -.75), (-1.9, .22, -.95)], (.16, .13, .11), "bone bone_l", 5, tone=lambda k, i: i % 2)
    for i in range(4):
        x = -2.2 + i * .19
        limb(r, [(-1.9, .2, -.95), (x, .16, -1.22), (x - .02, .02, -1.46 + abs(i - 1.5) * .05)], (.08, .07, 0), "bone_l" if i % 2 else "bone", 4)
    # skull: brow, snout, open jaw
    q = grp("set", r, (-3.35, 1.28, -.15), rot=(0, -28, 0))
    T = "bone_d bone bone_l"
    hull(q, [(.75, .1, -.42), (.75, .1, .42), (.7, .62, -.3), (.7, .62, .3), (.1, .78, -.4), (.1, .78, .4), (-.15, .08, -.5), (-.15, .08, .5), (-.1, .6, -.46), (-.1, .6, .46)], T)
    hull(q, [(.05, .08, -.4), (.05, .08, .4), (0, .56, -.36), (0, .56, .36), (-1.2, .1, -.2), (-1.2, .1, .2), (-1.12, .36, -.16), (-1.12, .36, .16), (-.6, .46, -.22), (-.6, .46, .22)], T)
    for e in (-1, 1):
        c(q, .17, .1, (.2, .42, e * .43), "black", 8, "z")                             # eyes
        hoop(q, .19, .04, (.2, .42, e * .46), "bone_l", 8, 4, "z")
        c(q, .055, .05, (-1.08, .33, e * .15), "black", 6, "z")
        limb(q, [(.62, .6, e * .25), (1.0, .85, e * .4), (1.3, .86, e * .5)], (.12, .08, 0), "bone_l", 4)   # horns
        for i in range(6):
            x = -.98 + i * .19
            y = .12
            c(q, .055, .2, (x, y - .1, e * (.19 + i * .035)), "bone_l", 4, r2=.0, rot=(180, 0, 0))
        for i in range(5):
            c(q, .05, .17, (-.95 + i * .2, -.36 - .02 * i + .1 + i * .035, e * (.17 + i * .035)), "bone_l", 4, r2=.0)
    hull(q, [(.6, .0, -.36), (.6, .0, .36), (.6, -.24, -.3), (.6, -.24, .3), (-1.1, -.34, -.18), (-1.1, -.34, .18), (-1.05, -.5, -.12), (-1.05, -.5, .12)], T)
    limb(q, [(.55, .2, -.3), (.62, -.1, -.3)], (.1, .1), "bone_d", 5)
    limb(q, [(.55, .2, .3), (.62, -.1, .3)], (.1, .1), "bone_d", 5)
    rock(r, (-3.35, 0, -.2), (1.7, .92, 1.1), 291, 6)                                    # what it rests on
    rock(r, (-4.0, 0, -.75), (.8, .5, .7), 292, 5)
    col(r, "Wall", (9, 3, 1.3), (0, 1.5, .85))
    col(r, "Skull", (2.2, 1.9, 1.3), (-3.3, .95, -.4))
    col(r, "Ribs", (4, 1.8, 1.2), (-.2, .9, -.5))


@prop("Mine_Bones", (1.5, .42, 1.15), 620, centre=False)
def bones(r):
    def femur(a, e, w):
        a, e = Vector(a), Vector(e)
        d = (e - a).normalized()
        o = Vector((-d.z, 0, d.x)) * w * .8
        limb(r, [tuple(a), tuple(a.lerp(e, .5)), tuple(e)], (w, w * .7, w), "bone bone_l", 5, tone=lambda k, i: i % 2)
        for p in (a, e):
            for sg in (-1, 1):
                b(r, (w * 1.9, w * 1.7, w * 1.9), tuple(p + o * sg), "bone_d bone bone_l", bevel=0, rot_y=30)
    femur((-.62, .09, -.3), (.1, .1, -.45), .075)
    femur((-.2, .1, .3), (.6, .16, -.1), .08)
    femur((.42, .1, .42), (.62, .1, -.38), .06)
    for i in range(3):
        limb(r, [(-.7 + i * .2, 0, .02 + i * .05), (-.68 + i * .2, .32 - i * .03, .12), (-.56 + i * .2, .38 - i * .04, .36), (-.44 + i * .2, .2, .52)], (.035, .05, .05, .02), "bone" if i % 2 else "bone_l", 4)
    q = grp("set", r, (.12, .02, .12), rot=(0, 35, 6))                                    # skull of a cart pony
    hull(q, [(.2, .02, -.15), (.2, .02, .15), (.24, .34, -.11), (.24, .34, .11), (-.05, .4, -.12), (-.05, .4, .12), (-.5, .02, -.08), (-.5, .02, .08), (-.48, .16, -.06), (-.48, .16, .06), (.0, .02, -.16), (.0, .02, .16)], "bone_d bone bone_l")
    for e in (-1, 1):
        c(q, .06, .06, (.03, .27, e * .125), "black", 6, "z")
        bx(q, (.1, .04, .02), (-.42, .11, e * .07), "black")
    chips(r, [(-.3, 0, -.05), (.72, 0, .1), (-.55, 0, -.52)], 5, "bone_d bone", (.07, .1))


# ================================================================ chapel

@prop("Mine_Altar", (2.4, 1.2, 1), 620, centre=False)
def altar(r):
    b(r, (2.4, .16, 1.0), (0, .08, 0), "stone_d stone stone_l", bevel=0)
    for e in (-1, 1):
        b(r, (.42, .78, .62), (e * .72, .54, .02), "stone_d stone_d stone", bevel=.05)
    b(r, (1.2, .7, .44), (0, .5, .08), "rock_d rock rock_l", bevel=0)
    b(r, (2.2, .16, .84), (0, .98, .02), "stone_d stone_l stone_h", bevel=.04)
    # cloth over the middle, crossed hammers on it
    bx(r, (.8, .03, .88), (0, 1.07, .02), "cloth_r")
    skin(r, [([(-.4, 1.07, -.425), (.4, 1.07, -.425), (.4, .55, -.43), (0, .38, -.43), (-.4, .55, -.43)], "cloth_r", (0, 0, -1))])
    art(r, (0, .74, -.43), (0, 0, -1), [bar(-.16, -.16, .14, .14, .05), bar(.16, -.16, -.14, .14, .05), bar(.06, .22, .22, .06, .09), bar(-.06, .22, -.22, .06, .09)], "brass_l", .02)
    art(r, (0, 1.09, .02), (0, 1, 0), [bar(-.36, -.38, -.36, .38, .04), bar(.36, -.38, .36, .38, .04)], "brass", .012, up=(0, 0, 1))
    bx(r, (.34, .07, .26), (0, 1.12, -.05), "bone_l", rot_y=8)                              # book of names
    bx(r, (.03, .07, .27), (0, 1.135, -.05), "cloth_r", rot_y=8)
    for x, h in ((-.88, .09), (-.7, .05), (.84, .07)):
        candle(r, (x, 1.05, .1), h, .05)
    lantern(r, (.62, 1.05, -.12), .3, n=6, handle=False)
    col(r, "Altar", (2.3, 1.1, .9), (0, .55, 0))


def candle(r, at, h, q, n=7):
    x, y, z = at
    c(r, q, h, (x, y + h / 2, z), "wax", n)
    rev(r, [(0, .001 + q * .35), (q * .6, q * .55), (q * 2.4, 0)], (x, y + h - .006, z), "flame", 5)


@prop("Mine_Candles", (.75, .42, .72), 440, centre=False)
def candles(r):
    splat(r, 0, 0, .36, "bone_d", .013, 5, 11)
    for i, (x, z, h, q) in enumerate(((0, .08, .28, .06), (-.17, -.03, .19, .055), (.18, -.04, .22, .05), (.03, -.18, .12, .055), (-.2, .2, .1, .05), (.22, .2, .13, .045), (-.12, -.26, .06, .045))):
        rev(r, [(0, q * 1.7), (.03, q)], (x, 0, z), "wax", 7)
        candle(r, (x, 0, z), h, q)
    c(r, .05, .025, (.27, .025, -.2), "brass", 8)                                          # a tag, left for somebody
    NOTES["Mine_Candles"] = "light (0, .45, 0)"


@prop("Mine_Pew", (2.2, .9, .7), 320, centre=False)
def pew(r):
    for e in (-1, 1):
        prism(r, [(-.32, 0), (.32, 0), (.34, .88), (.22, .9), (.12, .5), (-.26, .5), (-.32, .4)], .05, (e * 1.02, 0, 0), "wood_d", bevel=0)
        bx(r, (.14, .06, .16), (e * 1.02, .9, .27), "wood_l")
    for i, z in enumerate((-.2, .0)):
        plank(r, (2.14 - i * .05, .06, .18), (.01 * i, .47, z), 1, ("wood_m", "wood")[i])
    for i, y in enumerate((.62, .8)):
        plank(r, (2.12 + i * .06, .15, .05), (-.01, y, .2 + i * .045), 2, ("wood", "wood_l")[i], rot=(12, 0, 0))
    s(r, (-1, .2, 0), (1, .2, 0), .08, "wood_d")
    bx(r, (.2, .04, .15), (-.5, .52, -.08), "cloth_r", rot_y=20)
    col(r, "Pew", (2.2, .85, .65), (0, .42, 0))


@prop("Mine_Barbara", (1, 2.6, 1), 1100, centre=False)
def barbara(r):
    """Saint Barbara of the miners: her tower in one arm, a lamp in the other hand."""
    b(r, (1.0, .26, 1.0), (0, .13, 0), "stone_d stone stone_l", bevel=.05)
    b(r, (.78, .34, .78), (0, .42, 0), "stone_d stone_d stone", bevel=.04)
    art(r, (0, .43, -.39), (0, 0, -1), [bar(-.13, -.1, .11, .1, .04), bar(.13, -.1, -.11, .1, .04), bar(.05, .15, .17, .05, .07), bar(-.05, .15, -.17, .05, .07)], "brass", .015)
    K = "stone_l stone_h stone"
    rev(r, [(0, .34), (.12, .33), (.62, .23), (.98, .19), (1.2, .23), (1.36, .2), (1.44, .09)], (0, .58, 0), "stone_h stone_l stone", 9, tone=lambda j, i: (0, 0, 0, 1, 0, 0)[min(j, 5)] if i % 3 else 2)
    prism(r, [(-.3, .6), (.3, .6), (.2, 1.94), (-.1, 1.94)], (.3, .2, .6, 1.94), (0, 0, .13), "stone", bevel=0)      # cloak
    rev(r, [(0, .07), (.05, .12), (.18, .14), (.3, .1), (.35, 0)], (0, 1.97, -.1), "stone_h", 8)                   # head
    rev(r, [(.0, .19), (.2, .19), (.34, .12), (.4, 0)], (0, 1.95, .04), "stone_d rock_m", 8, tone=lambda j, i: i % 2)     # veil
    art(r, (0, 2.14, -.232), (0, 0, -1), [bar(-.075, 0, -.025, -.012, .02), bar(.025, -.012, .075, 0, .02), bar(-.03, -.085, .03, -.085, .015)], "rock_d", .014)
    hoop(r, .27, .025, (0, 2.24, .16), "brass_l", 14, 4, "z")                                                       # halo
    for i in range(7):
        a = math.pi * i / 6
        bx(r, (.035, .1, .03), (math.cos(a) * .3, 2.24 + math.sin(a) * .3, .16), "brass", rot=(0, 0, math.degrees(a) - 90))
    s(r, (0, 2.1, .1), (0, 2.5, .16), .05, "brass_d")
    # tower on her left arm, lamp in the right hand
    limb(r, [(.2, 1.8, -.02), (.33, 1.5, -.1), (.22, 1.42, -.3)], (.09, .085, .06), "stone_h stone_l", 6, tone=lambda k, i: i % 2)
    c(r, .1, .42, (.27, 1.62, -.32), "stone_l", 8)
    c(r, .13, .08, (.27, 1.86, -.32), "stone_h", 8)
    c(r, .12, .14, (.27, 1.97, -.32), "cloth_r", 8, r2=.0)
    art(r, (.27, 1.65, -.415), (0, 0, -1), [rc(0, 0, .05, .12)], "black", .012)
    limb(r, [(-.2, 1.8, -.02), (-.34, 1.52, -.08), (-.33, 1.45, -.34)], (.09, .085, .055), "stone_h stone_l", 6, tone=lambda k, i: i % 2)
    lantern(r, (-.33, 1.1, -.36), .74, n=7)
    col(r, "Statue", (.95, 2.4, .95), (0, 1.2, 0))
    NOTES["Mine_Barbara"] = "light (-.33, 1.25, -.36)"


# ================================================================ lamp room

@prop("Mine_TagBoard", (3, 2.2, .3), 900, centre=False)
def tag_board(r):
    """70 hooks, 41 of them empty."""
    for e in (-1, 1):
        beam(r, (e * 1.36, 0, .02), (e * 1.36, 2.1, .02), .17, .17, up=(0, 0, 1))
        beam(r, (e * 1.36, .06, -.13), (e * 1.36, .06, .15), .22, .12, "wood_d wood wood_d")
    for i in range(6):
        plank(r, (2.6, .222, .06), (0, .62 + i * .24, .02), 5 + i, ("wood_d", "wood", "wood_d", "wood_d", "wood", "wood_d")[i])
    beam(r, (-1.5, 2.1, 0), (1.5, 2.1, 0), .3, .16, "wood_m wood_l wood_d")
    beam(r, (-1.44, .46, 0), (1.44, .46, 0), .22, .1, "wood_m wood_l wood_d")
    cells = [(q, i) for q in range(5) for i in range(14)]
    g = random.Random(41)
    there = [k for k in cells if k[0] < 2 and k != (0, 9) and k != (1, 4) and k != (1, 12)][:]
    there += [(2, 0), (2, 1), (2, 5), (3, 2)]
    there = there[:29]
    assert len(cells) - len(there) == 41
    hooks, tags, holes = [], [], []
    for q, i in cells:
        x, y = -1.14 + i * .175, 1.84 - q * .265
        hooks.append(rc(x, y, .035, .07))
        hooks.append(rc(x + .0, y - .045, .07, .025))
        if (q, i) in there:
            tags.append(dsc(x + g.uniform(-.01, .01), y - .115, .066, 6))
            holes.append(rc(x, y - .08, .02, .02))
        else:
            holes.append(dsc(x, y - .115, .05, 5))                       # pale spots where the tags have hung
    art(r, (0, 0, -.01), (0, 0, -1), hooks, "iron_l", .03)
    art(r, (0, 0, -.01), (0, 0, -1), tags, "brass_l", .045)
    art(r, (0, 0, -.01), (0, 0, -1), holes, "black", .014)
    bx(r, (.36, .3, .06), (.95, .75, -.005), "bone_l", rot=(0, 0, -4))                          # his list
    art(r, (.95, .75, -.035), (0, 0, -1), [bar(-.12, .08 - i * .05, .12 - (i % 3) * .04, .08 - i * .05, .015) for i in range(4)], "rust_d")
    col(r, "Board", (3, 2.2, .3), (0, 1.1, 0))


@prop("Mine_LampShelf", (2.4, 2, .6), 1500, centre=False)
def lamp_shelf(r):
    for e in (-1, 1):
        for z in (-.24, .22):
            beam(r, (e * 1.12, 0, z), (e * 1.12, 1.92, z), .11, .11, up=(0, 0, 1))
        s(r, (e * 1.12, .3, -.24), (e * 1.12, 1.4, .22), .06, "wood_d")
    for i, y in enumerate((.22, .82, 1.42)):
        plank(r, (2.36, .06, .27), (0, y, -.145), 3, "wood_m")
        plank(r, (2.32, .06, .25), (.01, y, .135), 4, "wood")
        bx(r, (2.3, .07, .04), (0, y - .03, -.29), "wood_l")
    b(r, (2.4, .08, .6), (0, 1.96, 0), "wood_d wood wood_l", bevel=0)
    for i in range(4):
        plank(r, (.5, .5, .04), (-.8 + i * .53, 1.69, .245), 9 + i)
        plank(r, (.5, .6, .04), (-.79 + i * .53, 1.1, .245), 14 + i)
    lit = {(0, 1), (1, 3), (2, 0), (2, 3)}
    for q, y in enumerate((.25, .85, 1.45)):
        for i in range(5):
            if (q, i) in ((0, 3), (1, 1), (1, 2), (2, 2), (0, 0)):
                continue                                                 # not come back
            x = -.86 + i * .43
            k = .95
            on = (q, i) in lit
            rev(r, [(0, .13), (.05, .13), (.07, .1)], (x, y, -.08), "brass_d", 6)
            c(r, .085, .2, (x, y + .16, -.08), "lamp" if on else "iron", 6)
            rev(r, [(.25, .12), (.28, .12), (.37, .05)], (x, y, -.08), "brass brass_l", 6, tone=lambda j, i: 1 if i % 2 else 0)
    bx(r, (.3, .2, .24), (.42, .35, -.06), "rust", rot_y=12)
    c(r, .1, .24, (-.86, .37, -.05), "powder", 7)
    col(r, "Shelf", (2.4, 2, .6), (0, 1, 0))
    NOTES["Mine_LampShelf"] = "a light at (0, 1.2, -.5) covers the four burning lamps"


@prop("Mine_Bench", (2, .5, .5), 260, centre=False)
def bench(r):
    for i, z in enumerate((-.135, .13)):
        beam(r, (-1.0 + i * .03, .45, z), (.97 + i * .03, .45, z), .23, .08, "wood_m wood_l wood_d" if i else "wood wood_l wood_d")
    for e in (-1, 1):
        for z in (-1, 1):
            beam(r, (e * .74, .43, z * .1), (e * .8, 0, z * .2), .1, .1, "wood_d wood wood_d", up=(0, 0, 1))
        bx(r, (.09, .08, .42), (e * .76, .36, 0), "wood_d")
        bx(r, (.07, .08, .36), (e * .77, .2, 0), "wood_d")
    s(r, (-.77, .2, 0), (.77, .2, 0), .06, "wood_d")
    col(r, "Bench", (2, .5, .5), (0, .25, 0))


@prop("Mine_Locker", (.9, 1.9, .5), 520, centre=False)
def locker(r):
    """Two doors, one does not close any more."""
    bx(r, (.88, 1.62, .04), (0, .93, .2), "iron")
    for x in (-.42, 0, .42):
        bx(r, (.04, 1.62, .42), (x, .93, 0), "iron" if x else "iron_d")
    for y in (.12, 1.4, 1.74):
        bx(r, (.88, .05, .43), (0, y, 0), "iron_d" if y < 1 else "iron")
    b(r, (.92, .06, .48), (0, 1.77, -.01), "iron iron iron_l", bevel=0)
    for x in (-.38, .38):
        for z in (-.16, .16):
            bx(r, (.08, .13, .08), (x, .05, z), "iron_d")
    d = grp("set", r, (-.43, .93, -.22))
    bx(d, (.41, 1.58, .035), (.21, 0, 0), "rust")
    art(d, (.21, 0, -.017), (0, 0, -1), [rc(0, y, .22, .035) for y in (.62, .54, .46)], "black", .012)
    bx(d, (.03, .16, .04), (.36, .02, -.03), "brass")
    d = grp("set", r, (.44, .93, -.22), rot_y=52)
    held(bx(d, (.41, 1.58, .035), (-.21, 0, 0), "rust_l"))
    art(d, (-.21, 0, -.017), (0, 0, -1), [rc(0, y, .22, .035) for y in (.62, .54, .46)], "black", .012)
    bx(r, (.26, .7, .1), (.2, .96, .1), "cloth_r")                                             # his coat is still there
    bx(r, (.3, .1, .14), (.2, 1.3, .08), "cloth_r")
    for x in (.12, .28):
        bx(r, (.11, .12, .24), (x, .2, -.04), "wood_d")
    helmet(r, (-.2, 1.795, 0), "loco", 160, 1.05)
    bx(r, (.24, .1, .3), (.24, 1.84, .02), "wood_m", rot_y=10)
    col(r, "Locker", (.9, 1.8, .5), (0, .9, 0))


# ================================================================ stores

@prop("Mine_PowderKegs", (1.6, 1.1, 1.2), 1100, centre=False)
def powder_kegs(r):
    for x, z, yaw in ((-.46, .24, 10), (.3, .27, 50)):
        keg(r, (x, .08, z), None, yaw, .97, False, 9)
    keg(r, (-.1, .08, -.27), None, 25, .8, True, 8)
    keg(r, (.35, .27, -.27), (90, 62, 0), 0, .62, False, 8, hoops=(.2, .8))
    for i, z in enumerate((-.42, -.02, .4)):
        plank(r, (1.56 - i * .05, .07, .3), (0, .05, z), 21 + i)
    for e in (-1, 1):
        bx(r, (.1, .05, 1.16), (e * .6, .02, 0), "wood_d")
    prism(r, [(.0, .08), (.0, .22), (.16, .08)], .06, (.62, 0, -.35), "wood_l", rot_y=90)
    tube(r, [(-.1, .82, -.27), (-.08, .95, -.3), (.03, .97, -.38), (.1, .87, -.45)], .02, "fuse", 4)
    col(r, "Kegs", (1.5, 1.0, 1.1), (0, .5, 0))


@prop("Mine_Crates", (1.6, 1.4, 1.4), 760, centre=False)
def crates(r):
    crate(r, (-.27, 0, .16), (.95, .82, .95), 6, 1)
    crate(r, (.47, 0, -.1), (.6, .52, .66), -14, 2)
    crate(r, (-.2, .833, .2), (.62, .46, .58), 22, 3)
    s(r, (-.62, .02, -.56), (.1, .05, -.62), .06, "iron_l")                                  # crowbar
    s(r, (.1, .05, -.62), (.16, .12, -.63), .06, "iron_l")
    col(r, "Crates", (1.5, .85, 1.2), (0, .42, .05))
    col(r, "Top", (.65, .5, .6), (-.2, 1.1, .2))


def pick(r, foot, top, yaw=0.0, key="wood_l"):
    """Leaning pick: handle from the ground to its head."""
    s(r, foot, top, .055, key)
    p = grp("set", r, top, rot_y=yaw)
    limb(p, [(-.36, -.15, 0), (-.17, -.03, 0), (0, 0, 0), (.17, -.03, 0), (.36, -.15, 0)], (0, .035, .055, .035, 0), "iron iron_l", 4, tone=lambda k, i: i % 2)


@prop("Mine_Tools", (1.2, 1.2, .57), 640, centre=False)
def tools(r):
    crate(r, (0, 0, .06), (.78, .5, .34), 0, 7)
    pick(r, (-.42, 0, -.18), (-.3, 1.1, .12), 0)
    s(r, (.12, 0, -.2), (.16, 1.12, .14), .05, "wood_m")                                  # shovel, blade up
    hull(r, [(.03, .84, .02), (.29, .84, .04), (.04, 1.1, .1), (.28, 1.1, .12), (.17, 1.2, .16), (.16, .82, .08), (.16, .95, .1)], "iron_d iron iron_l")
    s(r, (.46, 0, -.17), (.42, .92, .12), .055, "wood_l")                                 # sledge
    b(r, (.3, .15, .15), (.42, .93, .12), "iron_d iron iron_l", bevel=0, rot=(12, 0, 0))
    hoop(r, .11, .03, (-.12, .555, .05), "rope", 8, 4)
    chips(r, [(-.12, 0, -.2), (.3, 0, -.2)], 2)
    col(r, "Tools", (1.1, .9, .45), (0, .45, 0))


# ================================================================ water

@prop("Mine_Pipe_4", (.4, .5, 4), 420, centre=False)
def pipe(r):
    c(r, .14, 4.0, (0, .3, 0), "rust", 8, "z")
    for z in (-1.93, -.66, .68, 1.93):
        c(r, .2, .1, (0, .3, z), "rust_l" if abs(z) > 1 else "iron", 8, "z")
    for z in (-1.3, 1.3):
        for e in (-1, 1):
            s(r, (e * .17, 0, z), (e * .08, .22, z), .07, "wood_d")
        bx(r, (.34, .07, .1), (0, .15, z), "wood")
        bx(r, (.31, .06, .08), (0, .44, z), "iron")
    c(r, .1, .1, (0, .46, 0), "powder", 8)
    s(r, (0, .35, 0), (0, .47, 0), .06, "iron_l")
    splat(r, .06, .66, .17, "water_l", .012, 7, 8)
    col(r, "Pipe", (.4, .5, 4), (0, .25, 0))


@prop("Mine_Pump", (1.8, 1.5, 1.4), 1100, centre=False)
def pump(r):
    for z in (-.5, .5):
        beam(r, (-.88, .08, z), (.88, .08, z), .2, .16, "wood_d wood wood_d")
    b(r, (1.5, .12, 1.0), (0, .2, 0), "iron_d iron_d iron", bevel=0)
    c(r, .36, .8, (-.36, .62, 0), "loco", 12, "x")                                         # motor with ribs
    for x in (-.62, -.4, -.18):
        c(r, .4, .07, (x, .62, 0), "loco_d", 12, "x")
    c(r, .2, .08, (-.8, .62, 0), "iron_l", 8, "x")
    bx(r, (.3, .24, .26), (-.4, 1.03, 0), "iron")
    c(r, .1, .3, (.12, .62, 0), "iron_l", 8, "x")
    rev(r, [(-.2, .3), (-.12, .44), (.12, .44), (.2, .3)], (.45, .64, 0), "rust rust_l rust_d", 12, axis="x", tone=lambda j, i: 1 if j == 1 else 0)    # housing
    c(r, .15, .5, (.45, 1.2, .1), "rust", 8)
    c(r, .22, .1, (.45, 1.42, .1), "rust_l", 8)
    c(r, .15, .4, (.72, .62, 0), "rust_d", 8, "x")
    c(r, .22, .1, (.84, .62, 0), "rust_l", 8, "x")
    for i in range(4):
        a = TAU * (i + .5) / 4
        bolt(r, (.45 + math.cos(a) * .15, 1.48, .1 + math.sin(a) * .15), "y", .03)
    c(r, .13, .05, (.45, .95, -.36), "bone_l", 10, "z")                                     # gauge
    s(r, (.45, .85, -.2), (.45, .95, -.34), .05, "brass")
    art(r, (.45, .95, -.385), (0, 0, -1), [bar(0, 0, .07, .05, .025)], "powder", .012)
    hoop(r, .15, .025, (.12, 1.1, -.35), "powder", 8, 4, "z")
    s(r, (.12, 1.1, -.35), (.12, .7, -.05), .05, "brass_d")
    s(r, (-.02, 1.1, -.35), (.26, 1.1, -.35), .03, "powder")
    splat(r, .3, -.52, .17, "water_l", .012, 3, 8)
    col(r, "Pump", (1.8, 1.4, 1.2), (0, .7, 0))


@prop("Mine_Boat", (1.4, .8, 3.2), 900, centre=False)
def boat(r):
    """Flat miner's punt, bow to -z."""
    st = [(-1.58, .16, .3, .62), (-1.1, .4, .06, .5), (-.2, .56, .0, .42), (.8, .54, .0, .42), (1.42, .42, .08, .5)]       # z, half width at the bottom, keel, rim
    v, n = [], len(st)
    for z, w, y0, y1 in st:
        v += [(-w * 1.18 - .02, y1, z), (-w, y0, z), (w, y0, z), (w * 1.18 + .02, y1, z)]
    k = len(v)
    for z, w, y0, y1 in st:
        z2 = z * .95
        v += [(-w * 1.06 + .02, y1, z2), (-w * .92, y0 + .05, z2), (w * .92, y0 + .05, z2), (w * 1.06 - .02, y1, z2)]
    f, t = [], []
    for i in range(n - 1):
        for j in range(3):
            f += [[i * 4 + j, i * 4 + j + 1, i * 4 + j + 5, i * 4 + j + 4], [k + i * 4 + j, k + i * 4 + j + 1, k + i * 4 + j + 5, k + i * 4 + j + 4]]
            t += [0 if i % 2 else 1, 2 if j != 1 else 3]
        for j in (0, 3):
            f.append([i * 4 + j, i * 4 + 4 + j, k + i * 4 + 4 + j, k + i * 4 + j])
            t.append(3)
    for i in (0, n - 1):
        f += [[i * 4 + q for q in range(4)], [k + i * 4 + q for q in range(4)]] + [[i * 4 + 0, i * 4 + 3, k + i * 4 + 3, k + i * 4 + 0]]
        t += [1, 2, 3]
    mesh(r, v, f, "wood_m wood wood_d wood_l", t)
    for e in (-1, 1):
        for i in range(n - 1):
            a, d = st[i], st[i + 1]
            s(r, (e * (a[1] * 1.15), a[3] + .02, a[0]), (e * (d[1] * 1.15), d[3] + .02, d[0]), .09, "wood_l", .07)
    beam(r, (-.24, .65, -1.52), (.24, .65, -1.52), .12, .1, "wood wood_l wood_d")
    for z, w in ((-.75, .56), (.35, .64), (1.1, .56)):
        plank(r, (w * 2, .05, .24), (0, .36, z), 1, "wood_l" if z < 0 else "wood_m")
    for x, z0, yaw in ((-.22, -.85, 1), (.2, -.7, -1)):
        s(r, (x, .44, z0 + 1.9), (x + .05 * yaw, .44, z0 + .3), .05, "wood_l")
        bx(r, (.16, .035, .46), (x + .06 * yaw, .45, z0 + .15), "wood", rot_y=yaw * 2)
    s(r, (0, .7, -1.52), (0, 1.0 - .22, -1.52), .05, "iron")
    hoop(r, .12, .03, (0, .42, 1.12), "rope", 8, 4)
    col(r, "Boat", (1.3, .6, 3), (0, .3, 0))


@prop("Mine_Planks_4", (2, .1, 4), 320, centre=False)
def planks_(r):
    g = random.Random(9)
    for e in (-1, 1):
        bx(r, (.14, .05, 4.0), (e * .68, .025, 0), "wood_d")
    n = 13
    for i in range(n):
        w = 4.0 / n
        L = g.uniform(1.74, 1.98)
        x = g.uniform(-(2.0 - L) / 2, (2.0 - L) / 2)
        z = -2 + w * (i + .5)
        if i == 8:                                                 # one is broken off
            bx(r, (1.1, .045, w * .84), (-.4, .066, z), "wood_d", rot_y=2)
            continue
        bx(r, (L, .045 + (i % 3) * .006, w * g.uniform(.82, .92)), (x, .066 + (i % 3) * .003, z), ("wood", "wood_m", "wood_d", "wood", "wood_l", "wood_m", "wood_d")[i % 7], rot_y=g.uniform(-1.5, 1.5))


# ================================================================ ways out

def arch(r, hw, spring, thick, z0, z1, n, keys, seed, rise=1.0):
    """Ring of wedge stones over an opening 2 hw wide, each one a little different."""
    g = random.Random(seed)
    for i in range(n):
        a0, a1 = math.pi * i / n + .012, math.pi * (i + 1) / n - .012
        q = hw + thick * g.uniform(.9, 1.1)
        pts = [(math.cos(a) * R, spring + math.sin(a) * R * rise) for a, R in ((a0, hw), (a0, q), (a1, q), (a1, hw))]
        prismz(r, pts, z0 - g.uniform(0, .05), z1, g.choice(keys))


@prop("Mine_AditGate", (5, 3.4, 1), 1300, centre=False)
def adit_gate(r):
    """The old way out: timbered mouth in the rock, behind it a cold bright day."""
    for e in (-1, 1):
        rock(r, (e * 2.05, 0, .12), (.92, 2.9, .75), 311 + e, 6)
        rock(r, (e * 2.2, 0, -.22), (.6, 1.2, .54), 315 + e, 5)
        beam(r, (e * 1.5, 0, -.14), (e * 1.34, 2.5, -.14), .34, .34, up=(0, 0, 1))
        beam(r, (e * 1.4, 1.9, -.14), (e * .85, 2.45, -.14), .16, .16, "wood_m wood_l wood_d")
        bx(r, (.38, .1, .38), (e * 1.47, .5, -.14), "iron")
    rock(r, (0, 2.62, .14), (4.1, .78, .7), 319, 7, tilt=.1)
    beam(r, (-1.95, 2.6, -.14), (1.95, 2.64, -.14), .38, .36)
    # daylight: sky, a far hill, the bright path; all of it shines
    zb = .3
    skin(r, [([(-1.6, 1.1, zb), (1.6, 1.1, zb), (1.6, 2.6, zb), (-1.6, 2.6, zb)], "glow_daylight", (0, 0, -1))])
    skin(r, [([(-1.6, .0, zb), (1.6, .0, zb), (1.6, 1.1, zb), (-1.6, 1.1, zb)], "glow_daylight", (0, 0, -1))])
    art(r, (0, 0, zb), (0, 0, -1), [[(-1.6, 1.0), (-1.6, .1), (1.6, .1), (1.6, .8), (.9, 1.15), (.35, .92), (-.4, 1.3), (-1.0, 1.05)]], "bone", .02)
    art(r, (0, 0, zb), (0, 0, -1), [[(-1.6, .55), (-1.6, .02), (1.6, .02), (1.6, .62), (.7, .5), (-.6, .68)]], "ore_l", .035)
    art(r, (0, 0, zb), (0, 0, -1), [[(-.55, .02), (.6, .02), (.2, .52), (.0, .52)]], "bone_l", .05)
    skin(r, [([(-1.3, .013, -.45), (1.3, .013, -.45), (1.42, .013, zb), (-1.42, .013, zb)], "bone", (0, 1, 0))])               # light on the floor
    bx(r, (1.1, .36, .06), (0, 2.63, -.355), "bone_d", rot=(0, 0, -2))
    text_(r, "EXIT", (0, 2.63, -.385), .13, "rust_d")
    chips(r, [(-1.75, 0, -.42), (1.72, 0, -.45), (1.2, 0, -.42)], 3)
    col(r, "Gate", (5, 3.4, .8), (0, 1.7, .1))
    NOTES["Mine_AditGate"] = "light (0, 1.5, -.6), daylight, falls to -z"


@prop("Mine_DrainGate", (3.4, 2.6, 1), 1200, centre=False)
def drain_gate(r):
    """Stone mouth with a grating, two bars bent, the water runs out through it."""
    for e in (-1, 1):
        for i, (y, h) in enumerate(((.0, .36), (.36, .32), (.68, .34))):
            w = (.62, .56, .6)[i]
            b(r, (w, h - .02, .86 - .05 * (i % 2)), (e * (1.04 + w / 2 + (i % 2) * .02), y + h / 2, .05), ("stone_d stone_d stone", "stone_d stone stone_l", "rock_d rock_m stone")[i], bevel=0)
        rock(r, (e * 1.45, 0, -.28), (.48, .3, .42), 321 + e, 5)
    arch(r, 1.04, 1.02, .52, -.38, .48, 9, ("stone", "stone_d", "stone_l", "stone"), 4)
    v = [(x, y, .38) for x, y in [(-1.08, 0), (1.08, 0)] + [(math.cos(math.pi * i / 8) * 1.08, 1.02 + math.sin(math.pi * i / 8) * 1.08) for i in range(9)]]
    skin(r, [(v, "black", (0, 0, -1))])
    for i, x in enumerate((-.78, -.39, 0, .39, .78)):
        top = 1.02 + math.sqrt(1.06 ** 2 - x * x)
        if i in (2, 3):                                             # bent apart: the way out
            o = (-.17, .17)[i - 2]
            tube(r, [(x, .02, -.12), (x + o * .3, .4, -.12), (x + o, .85, -.16), (x + o * .4, 1.4, -.12), (x, top, -.12)], .045, "iron_l", 5)
        else:
            c(r, .045, top, (x, top / 2, -.12), "iron", 6)
    for y, w in ((1.45, .97),):
        beam(r, (-w, y, -.12), (w, y, -.12), .09, .1, RU)
    s(r, (-1.05, .5, -.12), (-.36, .5, -.12), .08, "rust")
    s(r, (.66, .5, -.12), (1.05, .5, -.12), .08, "rust")
    flat(r, [([(-1.02, .36), (1.02, .36), (1.0, -.1), (-1.0, -.1)], "water"), ([(-1.0, -.1), (1.0, -.1), (.8, -.32), (.95, -.5), (-.7, -.5), (-.85, -.3)], "water")], .02)
    flat(r, [([(-.5, .3), (-.36, .3), (-.3, -.3), (-.44, -.36)], "water_l"), ([(.2, .2), (.3, .2), (.42, -.36), (.3, -.42)], "water_l"), ([(-.1, .0), (-.04, .0), (.02, -.44), (-.08, -.44)], "bone_d")], .034)
    col(r, "Gate", (3.4, 2.6, .8), (0, 1.3, .05))


# ================================================================ export, contact sheet

VIEWS = {"game": (315, 50), "front": (0, 24), "side": (290, 28)}


def export(name, r):
    lp.PUFF_PREFIXES = ()
    lp.export_fbx(os.path.join(OUT, name + ".fbx"), [r])


def shoot(jobs, png, tile=(400, 330), cols=6, samples=8):
    import numpy as np
    contract.TILE = tile
    sc = bpy.context.scene
    for o in [q for q in bpy.data.objects if q.name.startswith("Kit2_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    cam, sun, gnd = contract.setup_stage(sc, samples)
    gnd.location.z = -.004
    gnd.data.materials[0] = contract._flat_mat("MineFloor", C["ground"])
    for i, (_, r, _) in enumerate(jobs):
        r.location = (jobs.index(next(j for j in jobs if j[1] is r)) * 300.0, 0, 0)
    pix = []
    for i, (label, r, view) in enumerate(jobs):
        a, e = (math.radians(q) for q in VIEWS[view])
        fwd = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), -math.sin(e)))
        contract.CAM_FWD = fwd
        cam.rotation_euler = fwd.to_track_quat('-Z', 'Y').to_euler()
        side = fwd.cross(Vector((0, 0, 1))).normalized()
        src = (-side * .9 - Vector((fwd.x, fwd.y, 0)).normalized() * .45 + Vector((0, 0, 1.15))).normalized()
        sun.rotation_euler = (-src).to_track_quat('-Z', 'Y').to_euler()
        for o in sc.objects:
            if o.type == 'MESH':
                o.hide_render = True
        show = _h.meshes(r)
        for o in show:
            o.hide_render = False
        gnd.hide_render = False
        contract.frame_camera(cam, show, 1.08)
        path = os.path.join(bpy.app.tempdir, "t.png")
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        pix.append(np.array(img.pixels[:], dtype=np.float32).reshape(tile[1], tile[0], 4))
        bpy.data.images.remove(img)
    rows = (len(pix) + cols - 1) // cols
    cv = np.ones((rows * tile[1], cols * tile[0], 4), dtype=np.float32)
    for i, px in enumerate(pix):
        rr, cc = divmod(i, cols)
        y = (rows - 1 - rr) * tile[1]
        px[:, :2, :3] = .1
        px[:2, :, :3] = .1
        cv[y:y + tile[1], cc * tile[0]:(cc + 1) * tile[0]] = px
    out = bpy.data.images.new("Sheet", cols * tile[0], rows * tile[1], alpha=False)
    out.pixels.foreach_set(cv.ravel())
    out.filepath_raw, out.file_format = png, 'PNG'
    out.save()
    print("sheet", png)


def shine(strength=1.6):
    """The game gives these materials their emission; for the pictures here Blender does."""
    for k, h in GLOW.items():
        mt = bpy.data.materials.get(k)
        if mt is not None:
            q = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
            q.inputs['Emission Color'].default_value = lp.hex_color(h)
            q.inputs['Emission Strength'].default_value = strength


def make(name, checks=True):
    _named(True)
    r, err = _h.build(name, checks)
    _named(False)
    return r, err


def picture(png):
    """The deploy screen: a hall of the mine from above, lit by nothing but its lamps, crystals and the head lamp of the engine."""
    g = random.Random(12)
    kit = {}

    def put(name, x, z, yaw=0.0, y=0.0, k=1.0):
        name = "Mine_" + name
        if name not in kit:
            kit[name] = make(name, False)[0]
            for o in [q for q in kit[name].children_recursive if q.name.startswith("COL_")]:
                bpy.data.objects.remove(o, do_unlink=True)
            kit[name].location = (0, 0, -500)
        top = lp.empty("at", bev.U(x, y, z))
        top.rotation_euler = bev.conv((0, yaw, 0))
        top.scale = (k, k, k)
        for o in kit[name].children_recursive:
            if o.type == 'MESH':
                q = bpy.data.objects.new(o.name, o.data)
                bpy.context.collection.objects.link(q)
                q.parent = top
                q.matrix_local = local(o, kit[name])

    def local(o, root):
        mx = o.matrix_basis.copy()
        while o.parent is not root:
            o = o.parent
            mx = o.matrix_basis @ mx
        return mx

    def light(x, y, z, watt, color, size=.25, shadow=True):
        d = bpy.data.lights.new("L", 'POINT')
        d.energy, d.color, d.shadow_soft_size, d.use_shadow = watt, lp.hex_color(color)[:3], size, shadow
        o = bpy.data.objects.new("L", d)
        o.location = bev.U(x, y, z)
        bpy.context.collection.objects.link(o)

    WARM, TURQ, VIO, GREEN = "#FFA24A", "#35E0D0", "#A65CFF", "#6CF080"
    _named(True)
    r = lp.empty("cave")
    # floor: broken plates in four earthy tones, a brighter way along the rails
    n, st, P = 34, 1.5, {}
    for i in range(n + 1):
        for j in range(n + 1):
            P[i, j] = (-25 + i * st + g.uniform(-.45, .45), g.uniform(-.05, .02), -20 + j * st + g.uniform(-.45, .45))
    faces = []
    for i in range(n):
        for j in range(n):
            a, b_, c_, d = P[i, j], P[i + 1, j], P[i + 1, j + 1], P[i, j + 1]
            for tri in ((a, b_, c_), (a, c_, d)):
                x = sum(p[0] for p in tri) / 3
                faces.append((list(tri), g.choice(("path", "gravel", "path")) if abs(x + 1.2) < 1.9 else g.choice(("ground", "ground", "path")), (0, 1, 0)))
    skin(r, faces)
    for i in range(70):
        rock(r, (g.uniform(-15, 15), -.02, g.uniform(-11, 9)), (g.uniform(.15, .4),) * 3, 900 + i, 5)
    # the rock around the hall: two rows, the rear one goes up into the dark
    for row, (rx, rz, h0, h1, m_) in enumerate(((16.5, 13.0, 3.6, 5.6, 26), (20.5, 16.5, 6.5, 9.5, 24))):
        for i in range(m_):
            a = TAU * i / m_
            x, z = math.cos(a) * rx, math.sin(a) * rz
            if z < -4 or (abs(x + 8.5) < 5.0 and row == 0 and z > 0):
                continue
            w = g.uniform(4.4, 5.8)
            rock(r, (x, -.1, z), (w, g.uniform(h0, h1), w * .9), 700 + row * 50 + i, 6)
    for x, z, w, h in ((-15, -7, 5, 2.6), (15.5, -6.5, 5, 2.4), (-11.5, -11.5, 4, 1.2), (12, -11, 4, 1.1)):
        rock(r, (x, -.1, z), (w, h, w), int(x * 7 + 990), 6)
    _named(False)

    for z in (-18, -14, -10, -6, -2, 2):
        put("Rail_4", -1.2, z)
    put("RailEnd", -1.2, 4.6, 0)
    put("Loco", -1.2, -4.2, 0, .15)
    for i, k in enumerate(("CartOre", "CartOre", "Cart")):
        put(k, -1.2, -1.45 + i * 2.15, 0, .15)
    put("Lift", 4.2, 7.0, 0)
    put("Winch", 8.9, 7.6, 12)
    put("Bell", 1.4, 5.0, 0)
    put("Frame", -8.5, 10.3, 0)
    put("Frame", -8.5, 13.6, 0)
    put("LampWall", -11.2, 10.0, 0, 1.6)
    put("StampMill", -11.6, 5.4, -28)
    put("OrePile", -7.0, 2.6)
    put("Conveyor", -6.2, 6.0, -60)
    put("LampPost", -4.2, 4.0, 20)
    put("LampPost", -4.0, -4.6, 15)
    put("LampPost", 2.2, -7.0, -20)
    put("LampPost", -9.4, -1.6, 20)
    put("CrystalBig", 11.0, 2.6, 10, 0, 1.25)
    put("CrystalBig", 13.6, -1.2, 120, 0, .95)
    put("CrystalMid", 8.6, .6, 60)
    put("CrystalMid", 11.0, -2.2, 200)
    put("CrystalSmall", 8.0, -1.6, 20)
    put("CrystalSmall", 12.6, -4.6, 80)
    put("Stalagmites", 13.6, 5.6)
    put("Stalagmites", 9.6, -5.2, 70, 0, .8)
    put("Mushrooms", 6.0, -7.4, 0, 0, 1.2)
    put("Mushrooms", -13.0, -3.6, 40, 0, 1.3)
    put("Crates", -7.4, -2.6, 25)
    put("PowderKegs", -9.6, .9, 70)
    put("Tools", -5.6, -1.2, 25)
    put("LampFloor", -6.2, -3.8)
    put("LampFloor", 5.2, 1.2)
    put("Bench", 4.6, 2.2, 10)
    put("CartTipped", 3.4, -3.2, 25)
    put("Planks_4", 3.9, 3.0, 0, 0, .9)
    put("RockMid", -13.4, .8)
    put("RockBig", 7.2, 3.6, 40, 0, .7)
    put("Bones", 6.2, -3.4, 30)
    shine(1.0)
    for k, q in (("lamp", 4.0), ("crystal", 1.15), ("crystal_violet", 1.3), ("fungus", .9)):
        mt = bpy.data.materials.get(k)
        next(o for o in mt.node_tree.nodes if o.type == 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value = q
    for x, y, z, w in ((-4.3, 2.0, 3.4, 420), (-4.2, 2.0, -5.2, 360), (2.4, 2.0, -7.6, 300), (-9.6, 2.0, -2.2, 360), (-6.2, .8, -3.9, 60), (5.2, .8, 1.0, 90), (4.2, 3.0, 4.3, 520), (4.2, 1.9, 6.0, 200), (-8.5, 2.2, 12.2, 420),
                       (-1.2, 1.4, -7.2, 260), (8.6, 3.0, 5.2, 160)):
        light(x, y, z, w, WARM)
    for x, y, z, w, c_ in ((10.6, 2.6, .9, 520, TURQ), (13.2, 2.4, -3.2, 330, TURQ), (8.4, 1.6, -.6, 110, TURQ), (12.6, 2.6, 3.4, 200, VIO), (11.0, 1.2, -3.0, 90, VIO), (6.0, 1.3, -7.8, 60, GREEN), (-13, 1.4, -4.0, 70, GREEN)):
        light(x, y, z, w, c_)
    sc = bpy.context.scene
    contract.TILE = (1280, 720)
    cam, sun, gnd = contract.setup_stage(sc, 64)
    bpy.data.objects.remove(gnd, do_unlink=True)
    sun.data.energy, sun.data.color = .22, (.55, .6, 1.0)
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = lp.hex_color("#2A2030"), .55
    cam.data.type, cam.data.angle = 'PERSP', math.radians(44)
    cam.location = bev.U(-6.0, 17.0, -27.5)
    cam.rotation_euler = (Vector(bev.U(.3, .6, 1.9)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.image_settings.color_mode = 'RGB'
    sc.render.filepath = png
    bpy.ops.render.render(write_still=True)
    print("picture", png)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--no-checks", action="store_true")
    ap.add_argument("--sheet", default="", help="png; with more than 12 models it becomes <png>_1, _2 ...")
    ap.add_argument("--views", default="game,front")
    ap.add_argument("--picture", default="", help="renders the picture for the deploy screen instead")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    lp.reset()
    if a.picture:
        picture(a.picture)
        return 0
    os.makedirs(OUT, exist_ok=True)
    names = [n for n in PROPS if not a.only or n in a.only.split(",") or n[5:] in a.only.split(",")]
    bad, jobs = 0, []
    for name in names:
        t = time.time()
        r, err = make(name, not a.no_checks)
        q, p, n = contract.measure(r), PROPS[name], contract.tris(r)
        if n > p["budget"]:
            err.append(f"{n} tris > {p['budget']}")
        for i, ax in enumerate("xyz"):
            if abs(q["size"][i] - p["size"][i]) > max(.12 * p["size"][i], .06):
                err.append(f"{ax} {q['size'][i]} not {p['size'][i]}")
        if p["centre"] and max(map(abs, q["centre"])) > .06 + .03 * max(p["size"]):
            err.append(f"centre {q['centre']}")
        if abs(q["ground"]) > .03:
            err.append(f"ground {q['ground']}")
        bad += bool(err)
        w, h, d = q["size"]
        mats = sorted({mt.name.replace("Mat_Mine_", "") for o in _h.meshes(r) for mt in o.data.materials})
        NOTES.get(name) and print("NOTE", name, NOTES[name])
        print(f"[{'FAIL' if err else 'OK'}] {name} | {w:.2f} x {d:.2f} x {h:.2f} | {n} | centre {q['centre']} | glow {','.join(k for k in mats if k in GLOW) or '-'} | {len(mats)} mats | {time.time() - t:.1f}s")
        for x in err:
            print("     ", x)
        if not a.no_export:
            export(name, r)
        if a.sheet:
            r.name = "shown_" + name
            jobs += [(name, r, v) for v in a.views.split(",")]
        else:
            lp.reset()
    if jobs:
        shine()
        step = 24
        for i in range(0, len(jobs), step):
            shoot(jobs[i:i + step], a.sheet if len(jobs) <= step else a.sheet.replace(".png", f"_{i // step + 1}.png"))
    print(f"MINE {len(names) - bad}/{len(names)} ok")
    return 1 if bad else 0


if __name__ == "__main__":
    code = main()
    sys.stdout.flush()
    if bpy.app.background:
        sys.exit(code)
