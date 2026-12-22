"""Harvest Fields: everything that grows, plus bales and scarecrows.

The crop clumps are one mesh with one material. Vertex colours: RGB = colour with a gradient (dark foot, bright ears), alpha =
bend weight, 0 at the ground to 1 at the tip. What can be seen from below only (the tent
of straw between the ears, the foot of the stubble) is left out; two thirds of the wheat ears are flat and
need Cull Off, as HarvestCrop.shader has it.
"""
import math
import random

import bpy
import lp
from mathutils import Vector

from harvest.kit import (prop, PROPS, decal, col, point, prism, sheet_poly, m, ms, b, bx, c, s, mesh, rev, tube, hoop, heap, bev,
                         grp, NOTES)


# ================================================================ crop clumps

class Clump:
    def __init__(self):
        self.v, self.f, self.c, self.open = [], [], [], []       # open: faces without a back, they look up

    def add(self, pts, cols, faces):
        k = len(self.v)
        self.v += [tuple(p) for p in pts]
        self.c += cols
        self.f += [tuple(k + i for i in q) for q in faces]

    def spindle(self, base, belly, tip, r, cb, cm, ct, n=3, yaw=0.0):
        """Pointed at both ends: a stem that swells into an ear. 2 n triangles."""
        ring = [(belly[0] + math.cos(yaw + 2 * math.pi * i / n) * r, belly[1], belly[2] + math.sin(yaw + 2 * math.pi * i / n) * r) for i in range(n)]
        self.add([base, *ring, tip], [cb] + [cm] * n + [ct],
                 [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(n + 1, 1 + (i + 1) % n, 1 + i) for i in range(n)])

    def kite(self, base, belly, tip, w, cb, cm, ct, yaw):
        """Flat ear seen from both sides (the crop shader culls nothing), its face leans up into the light. 2 triangles."""
        u = Vector((math.cos(yaw), 0, math.sin(yaw))) * w
        B = Vector(belly)
        self.open += [len(self.f), len(self.f) + 1]
        self.add([base, B + u, tip, B - u], [cb, cm, ct, cm], [(0, 1, 2), (0, 2, 3)])

    def leaf(self, a, mid, tip, w, thick, ca, cm, ct, yaw):
        """Arching leaf: base point, broad middle, tip. Closed, 6 triangles."""
        d = Vector((math.cos(yaw), 0, math.sin(yaw)))
        n = Vector((-d.z, 0, d.x)) * w
        M = Vector(mid)
        self.add([a, M + n, M - n, M - Vector((0, thick, 0)) - d * thick * .3, tip], [ca, cm, cm, cm, ct],
                 [(0, 1, 2), (4, 2, 1), (0, 3, 1), (0, 2, 3), (4, 1, 3), (4, 3, 2)])

    def tussock(self, r, top, rim, dark, light, seed, n=6):
        """Low tent of blades over the whole cell and a bit beyond: between two cells you see straw, never earth. Open below."""
        g = random.Random(seed)
        ring = [(math.cos(2 * math.pi * i / n) * r, rim * (.55 if i % 2 else 1.3), math.sin(2 * math.pi * i / n) * r) for i in range(n)]
        self.open += list(range(len(self.f), len(self.f) + n))
        self.add([*ring, (g.uniform(-.1, .1), top, g.uniform(-.1, .1))], [dark] * n + [light], [(n, i, (i + 1) % n) for i in range(n)])

    def build(self, r, name, height):
        me = bpy.data.meshes.new(name)
        me.from_pydata([bev.U(*p) for p in self.v], [], self.f)
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(me)
        # each piece is closed: let the normals point outwards piece by piece
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.faces.ensure_lookup_table()
        for i in self.open:
            bm.faces[i].normal_update()
            if bm.faces[i].normal.z < 0:
                bm.faces[i].normal_flip()
        bm.to_mesh(me)
        bm.free()
        at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
        for li, loop in enumerate(me.loops):
            h, y = self.c[loop.vertex_index], self.v[loop.vertex_index][1]
            q = lp.hex_color(h)
            at.data[li].color = (q[0], q[1], q[2], max(0.0, min(1.0, y / height)) ** 1.4)
        me.color_attributes.active_color = at
        mt = bpy.data.materials.get("Mat_Harv_crop") or bpy.data.materials.new("Mat_Harv_crop")
        mt.use_nodes = True
        nt = mt.node_tree
        bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        bs.inputs['Roughness'].default_value = .9
        if not bs.inputs['Base Color'].is_linked:
            vc = nt.nodes.new('ShaderNodeVertexColor')
            vc.layer_name = "Col"
            nt.links.new(vc.outputs['Color'], bs.inputs['Base Color'])
        mt.use_backface_culling = True
        me.materials.append(mt)
        o = bpy.data.objects.new("Body", me)
        r.users_collection[0].objects.link(o)
        o.parent = r
        return o


def mix(a, e, t):
    A, E = ([int(q[i:i + 2], 16) for i in (1, 3, 5)] for q in (a, e))
    return "#%02X%02X%02X" % tuple(round(x + (y - x) * t) for x, y in zip(A, E))


def spots(n, seed, jitter=.5):
    """n points spread evenly over the 1 x 1 m cell and over its edges, so cells join without rows."""
    g = random.Random(seed)
    out = []
    while len(out) < n:
        cand = [(g.uniform(-.5, .5), g.uniform(-.5, .5)) for _ in range(40)]

        def far(p):
            return min(((min(abs(p[0] - q[0]), 1 - abs(p[0] - q[0]))) ** 2 + (min(abs(p[1] - q[1]), 1 - abs(p[1] - q[1]))) ** 2
                        for q in out), default=9)
        out.append(max(cand, key=far))
    return out


CROP = ("Repeat in a 1 m grid with random quarter turns or any rotation. One mesh, one material, needs Cull Off (flat ears). "
        "Vertex colour: RGB as sRGB values (0-1, convert to linear in the shader), A = bend weight 0 ground to 1 tip.")


def crop(name, h, tris):
    def deco(fn):
        prop(name, (1.1, h, 1.1), tris)(fn)
        PROPS[name]["raw"] = True
        NOTES[name] = CROP
        return fn
    return deco


@crop("Wheat_Clump", 1.5, 60)
def wheat(r):
    q, g = Clump(), random.Random(11)
    q.tussock(.82, .92, .4, "#6E4A1C", "#A97527", 2)
    for i, (x, z) in enumerate(spots(15, 5)):
        lean = 2.2 + g.uniform(-1.1, 1.1)
        dx, dz = math.cos(lean) * .1, math.sin(lean) * .1
        h = g.uniform(1.2, 1.46) if i else 1.5
        top = ("#F0CB66", "#E3B64B", "#F6DA85", "#D9A83A", "#EDC45A")[i % 5]
        belly, tip = (x + dx * .6, h * .74, z + dz * .6), (x + dx * 1.7, h, z + dz * 1.7)
        if i < 6:
            q.spindle((x, 0, z), belly, tip, g.uniform(.1, .135), "#6E4A1C", mix("#C48F2E", top, .5), top, 3, g.uniform(0, 6))
        else:
            h *= .93
            q.kite((x, 0, z), belly, (x + dx * 2.4, h, z + dz * 2.4), g.uniform(.12, .165), "#6E4A1C", mix("#BC862B", top, .45), top, lean + 1.57 + g.uniform(-.5, .5))
    q.build(r, "Wheat", 1.5)


@crop("Corn_Clump", 2.6, 110)
def corn(r):
    q, g = Clump(), random.Random(3)
    q.tussock(.82, 1.3, .5, "#2E411E", "#4F6B2C", 4)
    for i, (x, z) in enumerate(spots(3, 8)):
        h = (2.6, 2.35, 2.5)[i]
        x, z = x * .8, z * .8
        yaw = g.uniform(0, 6)
        q.spindle((x, 0, z), (x + .02, h * .55, z), (x + .05, h, z + .03), .05, "#3E4A1E", "#6F8A38", "#DDBB62", 3, yaw)
        for k in range(4):
            a = yaw + k * 2.45
            y = h * (.2 + .17 * k)
            L = .56 - .05 * k
            d = (math.cos(a), math.sin(a))
            low, hi = ("#3F5524", "#55722C", "#6E8C38", "#8CA548")[k], ("#6F8C38", "#86A244", "#A3B955", "#C6C566")[k]
            q.leaf((x, y, z), (x + d[0] * L * .55, y + .3, z + d[1] * L * .55), (x + d[0] * L * 1.25, y + .08, z + d[1] * L * 1.25),
                   .135, .06, low, mix(low, hi, .6), hi, a)
        if i == 2:
            continue
        a = yaw + 1.2       # cob
        q.spindle((x + math.cos(a) * .03, h * .42, z + math.sin(a) * .03), (x + math.cos(a) * .12, h * .5, z + math.sin(a) * .12),
                  (x + math.cos(a) * .17, h * .61, z + math.sin(a) * .17), .055, "#7F9A3E", "#E8B93C", "#A8642C", 3, a)
    q.build(r, "Corn", 2.6)


@crop("Sunflower_Clump", 1.8, 90)
def sunflower(r):
    q, g = Clump(), random.Random(6)
    q.tussock(.82, .8, .3, "#33491F", "#5E7A34", 5)
    for i, (x, z) in enumerate(spots(3, 21)):
        h = (1.62, 1.42, 1.52)[i]
        x, z = x * .85, z * .85
        face = i * 2.1 + g.uniform(-.4, .4)         # cells are turned at random, so the heads look up to be seen from every side
        n = Vector((math.cos(face) * .5, .86, math.sin(face) * .5)).normalized()
        u = n.cross(Vector((0, 1, 0))).normalized()
        w = u.cross(n)
        C = Vector((x, h, z)) + n * .05
        R = (.3, .25, .28)[i]
        rim = [C + (u * math.cos(2 * math.pi * k / 6) + w * math.sin(2 * math.pi * k / 6)) * R * (1 if k % 2 else .82) for k in range(6)]
        # flower: gold rim, a dark heart sits on it, green back
        q.add([*rim, C + n * .02, C - n * .09], ["#F2C230", "#E0A020"] * 3 + ["#C98A1C", "#4F6B2C"],
              [(6, k, (k + 1) % 6) for k in range(6)] + [(7, (k + 1) % 6, k) for k in range(6)])
        core = [C + n * .012 + (u * math.cos(math.pi * k / 2) + w * math.sin(math.pi * k / 2)) * R * .55 for k in range(4)]
        q.open += list(range(len(q.f), len(q.f) + 4))
        q.add([*core, C + n * .085], ["#5A3518"] * 4 + ["#2E1A0C"], [(4, k, (k + 1) % 4) for k in range(4)])
        q.spindle((x, 0, z), (x, h * .5, z), tuple(C - n * .06), .035, "#3A4A1E", "#5E7A34", "#6E8C3A", 3, 0)
        a = g.uniform(0, 6)
        q.leaf((x, h * .38, z), (x + math.cos(a) * .22, h * .62, z + math.sin(a) * .22), (x + math.cos(a) * .5, h * .5, z + math.sin(a) * .5),
               .19, .04, "#3E5626", "#5E7A34", "#86A048", a)
    q.build(r, "Sunflower", 1.8)


@crop("Stubble_Clump", .18, 24)
def stubble(r):
    q, g = Clump(), random.Random(9)
    for i, (x, z) in enumerate(spots(8, 13)):
        h = g.uniform(.12, .175) if i else .18
        a, w = g.uniform(0, 6), g.uniform(.05, .075)
        ring = [(x + math.cos(a + 2.094 * k) * w, 0, z + math.sin(a + 2.094 * k) * w) for k in range(3)]
        q.add([*ring, (x + g.uniform(-.05, .05), h, z + g.uniform(-.05, .05))], ["#8A6428"] * 3 + ["#E8C468"], [(0, 1, 3), (1, 2, 3), (2, 0, 3)])
        q.open += list(range(len(q.f) - 3, len(q.f)))
    q.build(r, "Stubble", .18)


# ================================================================ bales

def round_bale(r, at, rot_y=0, sd=0, rad=.8, w=1.4, k="straw straw_d straw_l"):
    g = grp("Bale", r, (at[0], at[1] + rad, at[2]), rot_y)
    n = 14
    rng = random.Random(sd)
    prof = [(-w / 2, rad * .93), (-w / 2 + .07, rad), (w / 2 - .07, rad), (w / 2, rad * .93)]
    tones = [rng.choice((0, 0, 2)) for _ in range(n)]
    rev(g, prof, (0, 0, 0), k, n, lambda q, i: tones[i] if q == 1 else 1, "x")
    for x in (-.4, 0, .4):
        rev(g, [(x * w / 1.4 - .025, rad - .02), (x * w / 1.4 - .025, rad + .012), (x * w / 1.4 + .025, rad + .012), (x * w / 1.4 + .025, rad - .02)], (0, 0, 0), "rust_d", n, None, "x")
    for q in (-1, 1):       # rolled layers on the ends
        for rr, lift, kk in ((.86, .012, "straw"), (.8, .024, "straw_d"), (.56, .036, "straw"), (.5, .048, "straw_d"), (.26, .06, "straw"), (.19, .072, "straw_d")):
            pts = [(q * w / 2, math.cos(2 * math.pi * i / n) * rad * rr, math.sin(2 * math.pi * i / n) * rad * rr) for i in range(n)]
            decal(g, pts, lift, kk, (q, 0, 0))
    return g


@prop("RoundBale", (1.5, 1.6, 1.6), 540)
def bale(r):
    round_bale(r, (0, 0, 0), sd=2)
    heap(r, .5, .12, "straw_l straw straw_d", 3, 8, 2, (.12, 0, .3))
    col(r, "Bale", (1.4, 1.6, 1.5), (0, .8, 0))


@prop("BaleStack", (4, 2.6, 2), 900)
def bale_stack(r):
    g = random.Random(4)

    def cube(x, y, z, a, w=1.3, d=.94):
        o = b(r, (w, .84, d), (x, y, z), "straw straw_d straw_l", bevel=.045, rot_y=a, tone=lambda q: 1 if abs(q.normal.x) > .7 else (2 if q.normal.y > .7 else 0))
        for t in (-.32, .32):
            ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
            bx(r, (.05, .87, d + .03), (x + ca * t * w, y, z - sa * t * w), "rust_d", rot_y=a)
        return o
    for i, x in enumerate((-1.32, 0.02, 1.34)):
        for j, z in enumerate((-.49, .49)):
            cube(x + g.uniform(-.01, .01), .42 + .008 * i + .015 * j, z + g.uniform(-.01, .01), 0 if (i, j) != (2, 1) else 3)
    for x, z in ((-1.25, -.49), (-1.22, .49), (.1, -.5), (.13, .5)):
        cube(x, 1.25 + .003 * x, z, g.uniform(-2.5, 2.5))
    cube(-.7, 2.08, -.03, 84, 1.3, 1.0)
    heap(r, .55, .12, "straw_l straw straw_d", 3, 8, 2, (1.45, 0, .5), 1.0, 1.0)
    col(r, "Lower", (4, .86, 1.95), (0, .43, 0))
    col(r, "Upper", (2.75, .9, 1.95), (-.6, 1.25, 0))
    col(r, "Top", (1.0, .9, 1.3), (-.7, 2.1, 0))


# ================================================================ scarecrows

def ragged(r, y0, y1, w0, w1, d0, d1, key, n, sd, jag=.18, at=(0, 0, 0)):
    """Loose cloth: a tube with a torn hem, open below, with an inner side."""
    g = random.Random(sd)
    v = []
    for y, w, d, hem in ((y1, w1, d1, 0), ((y0 + y1) / 2, (w0 + w1) / 2, (d0 + d1) / 2, 0), (y0, w0, d0, 1)):
        for i in range(n):
            a = 2 * math.pi * i / n
            q = g.uniform(.93, 1.07)
            v.append((at[0] + math.cos(a) * w * q, y + (jag * (1 if i % 2 else -.2) * g.uniform(.5, 1) if hem else 0), at[2] + math.sin(a) * d * q))
    f, tn = [], []
    for k in range(2):
        for i in range(n):
            j = (i + 1) % n
            f.append([k * n + i, k * n + j, k * n + n + j, k * n + n + i])
            tn.append((i + k) % 2)
    f += [list(range(n)), list(range(2 * n, 3 * n))]
    return mesh(r, v, f, key, tn + [0, 1])


def straw_tuft(r, at, d, L, n, sd, key="straw_l straw", w=.022):
    g = random.Random(sd)
    v, f, tn = [], [], []
    at, d = Vector(at), Vector(d).normalized()
    for i in range(n):
        e = (d + Vector((g.uniform(-.5, .5), g.uniform(-.5, .5), g.uniform(-.5, .5)))).normalized() * L * g.uniform(.7, 1.1)
        u = e.cross(Vector((.3, .8, .5))).normalized() * w
        q = e.cross(u).normalized() * w
        k = len(v)
        v += [tuple(at + u), tuple(at - u * .5 + q), tuple(at - u * .5 - q), tuple(at + e)]
        f += [[k, k + 1, k + 3], [k + 1, k + 2, k + 3], [k + 2, k, k + 3]]
        tn += [i % 2] * 3
    return mesh(r, v, f, key, tn)


@prop("Scarecrow_A", (1.6, 2.4, .72), 600)
def scarecrow_a(r):
    """The friendly one: checked shirt, straw hat, a bucket for a hand."""
    bx(r, (.09, 1.9, .09), (0, .95, -.02), "wood")
    s(r, (-.74, 1.52, -.02), (.74, 1.5, -.02), .07, "wood")
    ragged(r, .82, 1.62, .27, .2, .17, .12, "red red_d", 8, 1, .1)
    for q in (-1, 1):
        c(r, .1, .46, (q * .42, 1.5, -.02), "red" if q > 0 else "red_d", 6, "x")
        straw_tuft(r, (q * .64, 1.5, -.02), (q, -.25, 0), .16, 7, 3 + q)
    ragged(r, .35, .9, .2, .22, .13, .15, "blue_d blue", 8, 4, .12)
    bx(r, (.17, .16, .03), (.1, .72, .105), "cream", rot_y=20)
    straw_tuft(r, (0, .4, 0), (0, -1, .1), .2, 7, 8)
    bev.blob("p", (.19, .21, .18), (0, 1.84, .0), ms("cloth_d cloth cloth"), r, seed=4, subdiv=1, jit=.05)
    for q in (-1, 1):
        bx(r, (.05, .05, .03), (q * .07, 1.88, .15), "iron", rot=(0, 0, 45))
    s(r, (-.08, 1.76, .145), (.08, 1.76, .145), .025, "iron")
    straw_tuft(r, (0, 1.67, .06), (0, -.6, .6), .13, 6, 9)
    c(r, .36, .04, (0, 2.0, 0), "straw", 10, rot=(-8, 0, 5))
    c(r, .2, .24, (.0, 2.12, 0), "straw", 8, r2=.13, rot=(-8, 0, 5))
    c(r, .205, .06, (.0, 2.045, 0), "red", 8, rot=(-8, 0, 5))
    straw_tuft(r, (0, 2.2, 0), (.1, 1, 0), .18, 4, 12)
    col(r, "Pole", (.3, 2, .3), (0, 1, 0))


@prop("Scarecrow_B", (1.58, 2.4, .54), 600)
def scarecrow_b(r):
    """Leans, one arm hangs, old coat, cooking pot on the head, a crow on the good arm."""
    g = grp("Lean", r, (0, 0, 0), rot=(0, 0, 5))
    g.scale = (1.07,) * 3
    bx(g, (.09, 2.0, .09), (0, .98, -.02), "wood_d")
    s(g, (0, 1.55, -.02), (.9, 1.62, -.02), .07, "wood_d")
    s(g, (0, 1.55, -.02), (-.42, 1.22, .0), .07, "wood_d")
    ragged(g, .5, 1.66, .3, .19, .2, .12, "green_w grey_d", 9, 6, .2)
    c(g, .1, .58, (.46, 1.59, -.02), "green_w", 6, rot=(0, 0, 95))
    c(g, .1, .4, (-.27, 1.36, -.01), "grey_d", 6, rot=(0, 0, 128))
    straw_tuft(g, (-.42, 1.2, 0), (-.5, -1, 0), .26, 8, 2)
    straw_tuft(g, (.76, 1.6, -.02), (1, 0, .1), .16, 6, 5)
    s(g, (-.2, 1.05, .16), (.22, 1.1, .16), .05, "wood_l")
    bev.blob("p", (.18, .2, .17), (.02, 1.86, .02), ms("cloth_d bone bone"), g, seed=9, subdiv=1, jit=.05)
    for q in (-1, 1):
        bx(g, (.07, .02, .036), (.02 + q * .07, 1.88, .155), "iron", rot=(0, 0, 45))
        bx(g, (.07, .02, .022), (.02 + q * .07, 1.88, .155), "iron", rot=(0, 0, -45))
    for i in range(3):
        bx(g, (.02, .07, .03), (-.03 + i * .05, 1.78, .145), "iron")
    c(g, .22, .24, (.02, 2.07, .0), "steel_d", 9, r2=.2, rot=(-6, 0, 6))
    c(g, .235, .035, (.02, 1.98, .0), "steel", 9, rot=(-6, 0, 6))
    s(g, (.22, 2.09, 0), (.44, 2.13, 0), .05, "iron")
    # crow
    p = grp("Crow", g, (.6, 1.72, -.02), 25)
    bev.blob("p", (.08, .08, .15), (0, .03, 0), ms("iron iron grey_d"), p, seed=2, subdiv=1, jit=.06)
    bev.blob("p", (.055, .055, .06), (0, .1, .1), ms("iron iron grey_d"), p, seed=3, subdiv=1, jit=.04)
    c(p, .02, .08, (0, .1, .165), "yellow", 4, "z", r2=.004)
    bx(p, (.08, .02, .16), (0, .04, -.18), "iron", rot=(-12, 0, 0))
    col(r, "Pole", (.3, 2, .3), (0, 1, 0))


@prop("Scarecrow_C", (1.8, 2.5, .76), 900)
def scarecrow_c(r):
    """The wrong one: too tall, a sack face with a stitched mouth and glowing eyes, long finger bones, a scythe over the shoulder."""
    # crooked pole and crossbar like a gallows
    s(r, (.05, 0, -.02), (-.03, 1.0, -.03), .1, "wood_d")
    s(r, (-.03, .95, -.03), (.02, 2.0, -.02), .09, "wood_d")
    s(r, (-.78, 1.78, -.03), (.74, 1.6, -.03), .075, "wood_d")
    # long torn coat, split, with ribs showing
    ragged(r, .3, 1.74, .33, .17, .22, .11, "iron dark", 11, 3, .34)
    for q in (-1, 1):
        s(r, (q * .1, 1.62, .09), (q * .7, 1.69 - q * .08, .0), .13, "iron")
        ragged(r, 1.22, 1.66 - q * .05, .1, .09, .05, .06, "iron dark", 6, 20 + q, .24, (q * .52, 0, -.02))
        # hands: three long fingers
        hx, hy = q * .76, 1.69 - q * .09
        for k in range(3):
            a = -.35 + .35 * k
            e = (hx + q * (.03 + .05 * k), hy - .2, .04 + a * .1)
            s(r, (hx - q * .06, hy, -.02), e, .024, "bone")
            s(r, e, (e[0] - q * .03, hy - .4 - .03 * k, e[2] + .06), .018, "bone")
    for i in range(3):
        for q in (-1, 1):
            s(r, (0, 1.46 - i * .12, .155 + .012 * i), (q * .13, 1.42 - i * .12, .115 + .02 * i), .026, "bone")
    s(r, (0, 1.55, .13), (0, 1.12, .19), .034, "bone")
    # rope around the neck
    hoop(r, .12, .03, (0, 1.785, .0), "straw", 7, 4)
    s(r, (.08, 1.76, .1), (.13, 1.36, .19), .035, "straw")
    # sack head, tilted, pointed hood tip
    h = grp("Head", r, (0, 1.96, .03), rot=(-5, 0, 14))
    rev(h, [(-.2, .08), (-.13, .16), (.02, .19), (.15, .15), (.27, .06), (.36, 0)], (0, 0, 0), "cloth_d cloth", 8, lambda k, i: (i + k) % 2)
    for q in (-1, 1):
        decal(h, [(q * .04, .03, .17), (q * .13, .075, .165), (q * .125, .0, .165), (q * .06, -.02, .17)], .025, "dark", (q * .15, 0, 1))
        c(h, .02, .03, (q * .088, .022, .17), "amber", 5, "z")
    s(h, (-.11, -.08, .165), (.0, -.1, .185), .022, "dark")
    s(h, (.0, -.1, .185), (.12, -.055, .165), .022, "dark")
    for i in range(5):
        bx(h, (.014, .06, .02), (-.09 + i * .045, -.085 + .006 * i, .182 - .3 * abs(-.09 + i * .045) * .5), "dark")
    # broad ragged hat
    c(h, .4, .035, (0, .13, 0), "straw_d", 9, rot=(4, 0, -4))
    rev(h, [(.13, .19), (.3, .15), (.44, .05), (.5, 0)], (0, 0, 0), "straw_d wood", 8, lambda k, i: (i + k) % 2)
    straw_tuft(h, (.32, .13, .05), (1, -.3, 0), .14, 4, 6, "straw_d straw")
    straw_tuft(h, (-.3, .13, .1), (-1, -.4, .3), .14, 4, 7, "straw_d straw")
    # scythe
    s(r, (.66, .04, .2), (.5, 2.2, .13), .055, "wood_l")
    s(r, (.6, .95, .19), (.44, .98, .25), .04, "wood")
    v = [(.54, 2.17, .16), (.5, 2.28, .16), (.12, 2.47, .18), (-.32, 2.44, .2), (-.7, 2.2, .22), (-.3, 2.33, .2), (.1, 2.35, .18)]
    v2 = [(x, y, z + .022) for x, y, z in v]
    n = len(v)
    f = [list(range(n)), list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)]
    mesh(r, v + v2, f, "steel rust_l", [0, 0] + [0, 0, 0, 0, 1, 1, 1])
    decal(r, [(-.1, 2.36, .215), (-.32, 2.35, .222), (-.52, 2.3, .23), (-.3, 2.4, .222)], .012, "red_d", (0, 0, 1))
    straw_tuft(r, (0, .5, 0), (0, -1, .1), .24, 7, 15, "straw_d wood_l")
    # crossed sticks at the foot, a ring of dead stalks
    s(r, (-.22, .02, .15), (.16, .3, -.12), .04, "wood")
    s(r, (.24, .02, .12), (-.12, .28, -.14), .045, "wood")
    col(r, "Pole", (.35, 2.2, .35), (0, 1.1, 0))
