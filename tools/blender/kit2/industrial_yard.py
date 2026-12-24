"""kit2 family "industrial_yard": the outdoor props of the Industrial Zone (plan 2026-12-21-industrial-map, 3.2).

Unity coordinates (x right, y up, z front), long side along x, origin = centre of the footprint on the ground.
@prop(size) registers fn(r); finalise() joins the parts to one "Body" (glowing faces: "Glow_Body"), roughens the
vertices a little and fits the result exactly to size, so a prop always matches its collision area.
Vehicles and trains face +x, doors +z. Moving parts sit below an unrotated Anim_* pivot.
"""
import math
import random

import bmesh
import bpy
import lp
from mathutils import Vector

from kit2 import bev
from kit2.bev import grp

U = bev.U
# Design 2.1. Nothing else is used.
C = dict(conc="#4B4C4C", conc_d="#3A3B3D", asph="#333438", ballast="#4A423C", slag="#2C2A2C", earth="#4A3D31",
         brick="#5E3B32", brick_d="#432D2A", corr="#5A6468", rustm="#6E4630", plaster="#77746A", steel="#6B7378",
         steel_d="#3F464B", rust="#8A4B2A", rust_l="#B0673A", yel="#C99A2E", red="#A8362B", blue="#3E5F78",
         white="#C9C5B8", grn="#5C5F3C", grn_l="#6E6845")
GLOW = dict(ember="#FF7A1F", core="#FFD08A", power="#5FE3FF", gas="#A8E04A", lamp="#FFB45C")

PROPS, BUDGET, SIZES = {}, {}, {}


def m(key):
    """Palette material. The weathering of style.py is skipped, the palette is already gloomy."""
    import style
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key in GLOW:
            return lp.mat("Glow_" + key.capitalize(), GLOW[key])
        return lp.mat("Mat_Ind_" + key, C[key])
    finally:
        style.ACTIVE = was


def ms(keys):
    return [m(k) for k in keys.split()]


def tone3(f):
    """dark / mid / light by slope, for materials "dark mid light"."""
    return 0 if f.normal.y < -0.3 else (2 if f.normal.y > 0.6 else 1)


# ---------------------------------------------------------------- parts

def b(r, size, at, key, bevel=0.03, **k):
    keys = key.split()
    if len(keys) == 3 and "tone" not in k:
        k["tone"] = tone3
    if min(size) < .22:
        bevel = 0  # too small to see, saves 32 triangles
    return bev.box("p", size, at, ms(key), r, bevel=bevel, **k)


def bx(r, size, at, key, **k):
    return b(r, size, at, key, 0, **k)


AX = {"y": None, "x": (0, 0, 90), "z": (90, 0, 0)}


def c(r, rad, h, at, key, n=8, axis="y", r2=None, **k):
    return bev.cyl("p", rad, h, at, ms(key), r, verts=n, r2=r2, rot=k.pop("rot", AX[axis]), **k)


def s(r, p0, p1, w, key, h=None):
    return bev.seg("p", p0, p1, w, h or w, m(key), r)


def mesh(r, verts, faces, key, tones=None, at=(0, 0, 0), rot=None):
    bm = bmesh.new()
    vs = [bm.verts.new(U(*v)) for v in verts]
    fs = []
    for i, f in enumerate(faces):
        fc = bm.faces.new([vs[j] for j in f])
        fc.material_index = tones[i] if tones else 0
        fs.append(fc)
    bmesh.ops.recalc_face_normals(bm, faces=fs)
    return bev._obj("p", bm, ms(key), at, bev._rot(rot, 0), r)


def rev(r, prof, at, key, n=12, tone=None, axis="y", closed=False, jag=None, rot=None):
    """Turned body, prof = [(y, radius)]. closed joins the last ring to the first (rings, hollow pots).
    tone(ring, side) -> material index; jag(ring, side) -> extra height."""
    verts, rings, faces, tones = [], [], [], []
    for k, (y, rad) in enumerate(prof):
        if rad < 1e-4:
            rings.append([len(verts)] * n)
            verts.append((0, y, 0))
            continue
        rings.append(list(range(len(verts), len(verts) + n)))
        for i in range(n):
            a = 2 * math.pi * i / n
            verts.append((math.cos(a) * rad, y + (jag(k, i) if jag else 0), math.sin(a) * rad))
    span = len(rings) if closed else len(rings) - 1
    for k in range(span):
        lo, hi = rings[k], rings[(k + 1) % len(rings)]
        for i in range(n):
            j = (i + 1) % n
            f = []
            for v in (lo[i], lo[j], hi[j], hi[i]):
                if v not in f:
                    f.append(v)
            if len(f) > 2:
                faces.append(f)
                tones.append(tone(k, i) if tone else 0)
    if not closed:
        for k, e in ((0, 0), (span, span - 1)):
            if len(set(rings[k])) > 2:
                faces.append(rings[k])
                tones.append(tone(e, 0) if tone else 0)
    return mesh(r, verts, faces, key, tones, at, rot or AX[axis])


def tube(r, pts, rad, key, n=6, loop=False):
    """Pipe along points with mitred corners."""
    P = [Vector(p) for p in pts]
    N = len(P)
    dirs = [(P[(i + 1) % N] - P[i]).normalized() for i in range(N if loop else N - 1)]
    d = dirs[-1] if loop else dirs[0]
    side = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((0, 0, 1))).normalized()
    verts, faces = [], []
    for i, p in enumerate(P):
        nxt = dirs[i] if i < len(dirs) else d
        t = (d + nxt).normalized()           # normal of the mitre plane
        up = side.cross(d)
        for q in range(n):
            w = 2 * math.pi * (q + .5) / n
            o = (side * math.cos(w) + up * math.sin(w)) * rad
            verts.append(p + o - d * (o.dot(t) / max(.35, d.dot(t))))
        side = d.rotation_difference(nxt) @ side
        d = nxt
    for i in range(N if loop else N - 1):
        j = (i + 1) % N
        for q in range(n):
            w = (q + 1) % n
            faces.append([i * n + q, i * n + w, j * n + w, j * n + q])
    if not loop:
        faces += [list(range(n)), list(range((N - 1) * n, N * n))]
    return mesh(r, verts, faces, key)


def hoop(r, R, rad, at, key, n=12, sides=4, axis="y"):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        u, v = math.cos(a) * R, math.sin(a) * R
        o = {"y": (u, 0, v), "z": (u, v, 0), "x": (0, u, v)}[axis]
        pts.append(tuple(at[q] + o[q] for q in range(3)))
    return tube(r, pts, rad, key, sides, loop=True)


def extr(r, poly, y0, y1, key, tone=None):
    """Footprint [(x, z)] extruded upwards."""
    n = len(poly)
    v = [(x, y0, z) for x, z in poly] + [(x, y1, z) for x, z in poly]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return mesh(r, v, f, key, [tone(i) if tone else 0 for i in range(n)] + [0, 0])


def heap(r, R, h, key, seed, n=12, rings=5, at=(0, 0, 0), sx=1.0, sz=1.0, rough=0.16, peak=1.3, glow=0.0):
    """Loose pile. Last material = glowing cracks (share glow of the faces)."""
    g = random.Random(seed)
    count = len(key.split())
    solid = count - 1 if glow else count
    verts, faces, tones = [], [], []
    for k in range(rings):
        t = k / rings
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (k % 2)) / n
            q = R * (1 - t) * (1 + (g.uniform(-rough, rough) if k else g.uniform(-rough / 2, 0)))
            y = 0 if k == 0 else h * (t ** (1 / peak)) * (1 + g.uniform(-rough, rough))
            verts.append((math.cos(a) * q * sx, y, math.sin(a) * q * sz))
    verts.append((g.uniform(-.1, .1) * R, h, g.uniform(-.1, .1) * R))
    top = len(verts) - 1
    for k in range(rings):
        for i in range(n):
            j = (i + 1) % n
            if k == rings - 1:
                tri = [[k * n + i, k * n + j, top]]
            else:
                a, d, e, f = k * n + i, k * n + j, (k + 1) * n + i, (k + 1) * n + j
                tri = [[a, d, e], [d, f, e]] if k % 2 == 0 else [[a, d, f], [a, f, e]]
            for q in tri:
                faces.append(q)
                tones.append(solid if glow and k and g.random() < glow else g.choice(range(solid)))
    faces.append(list(range(n)))
    tones.append(0)
    return mesh(r, verts, faces, key, tones, at)


def lumps(r, spots, keys, seed, size=(0.15, 0.35)):
    """Loose stones or junk: small twisted boxes."""
    g = random.Random(seed)
    for x, y, z in spots:
        w = g.uniform(*size)
        bx(r, (w * g.uniform(.8, 1.5), w * .8, w), (x, y + w * .36, z), g.choice(keys.split()), rot_y=g.uniform(0, 90),
           taper=g.uniform(.6, .9))


def stain(r, x, y, z, rad, key="rust", seed=1):
    """Irregular rust or oil patch on a flat top."""
    return bev.patch("p", rad, (x, y, z), m(key), r, 8, seed, .014)


def cracks(r, o, seed, count, w=.07, low=.25, steps=3):
    """Glowing cracks along the edges of a heap or lump."""
    g = random.Random(seed)
    me, off = o.data, o.location
    top = max(v.co.z for v in me.vertices)
    link = {}
    for e in me.edges:
        a, d = e.vertices
        link.setdefault(a, []).append(d)
        link.setdefault(d, []).append(a)
    ok = [v.index for v in me.vertices if v.co.z > low * top]
    at = lambda i: (-(me.vertices[i].co.x + off.x), me.vertices[i].co.z + off.z, -(me.vertices[i].co.y + off.y))
    used = set()
    for q in range(count):
        i = g.choice(ok)
        for k in range(steps):
            nxt = [j for j in link[i] if j in ok and (min(i, j), max(i, j)) not in used]
            if not nxt:
                break
            j = g.choice(nxt)
            used.add((min(i, j), max(i, j)))
            s(r, at(i), at(j), w * (1 - .25 * k), "core" if q % 4 == 0 and k == 0 else "ember")
            i = j


def ladder(r, x, z, y0, y1, key="steel_d", axis="x", w=0.4, step=0.45):
    ox, oz = (w / 2, 0) if axis == "x" else (0, w / 2)
    for q in (-1, 1):
        s(r, (x + q * ox, y0, z + q * oz), (x + q * ox, y1, z + q * oz), .05, key)
    y = y0 + step * .6
    while y < y1:
        s(r, (x - ox, y, z - oz), (x + ox, y, z + oz), .04, key)
        y += step


def rails(r, pts, y, key="yel", h=1.0, loop=False, mid=True):
    q = list(pts) + ([pts[0]] if loop else [])
    for i, (x, z) in enumerate(pts):
        s(r, (x, y, z), (x, y + h, z), .06, key)
    for a, d in zip(q, q[1:]):
        for t in ((1, .5) if mid else (1,)):
            s(r, (a[0], y + h * t, a[1]), (d[0], y + h * t, d[1]), .05, key)


def wheel(r, x, y, z, rad, w, tire="asph", hub="steel", n=10):
    c(r, rad, w, (x, y, z), tire, n, "z")
    c(r, rad * .5, w + .04, (x, y, z), hub, 6, "z")


def hazard(r, x0, x1, y, z, h, n, d=.03, dark="asph"):
    """Yellow and black band along x."""
    w = (x1 - x0) / n
    for i in range(n):
        bx(r, (w, h, d), (x0 + w * (i + .5), y, z), "yel" if i % 2 == 0 else dark)


# ---------------------------------------------------------------- finish

def _verts(o, root):
    mw = root.matrix_world.inverted() @ o.matrix_world
    return [mw @ v.co for v in o.data.vertices]


def _join(name, pivot, parts, rough, seed):
    """Joins parts below pivot to one triangulated mesh with only the used materials."""
    inv = pivot.matrix_world.inverted()
    g = random.Random(seed)
    bm, mats = bmesh.new(), []
    for o in parts:
        me = o.data.copy()
        me.transform(inv @ o.matrix_world)
        remap = []
        for mt in o.data.materials:
            if mt not in mats:
                mats.append(mt)
            remap.append(mats.index(mt))
        for p in me.polygons:
            p.material_index = remap[min(p.material_index, len(remap) - 1)]
        # the same offset for vertices in the same place keeps the parts closed
        jit, cache = min(rough, .1 * max(1e-4, sorted(o.dimensions)[0])), {}
        for v in me.vertices:
            q = tuple(round(a, 3) for a in v.co)
            if q not in cache:
                cache[q] = Vector([g.uniform(-jit, jit) for _ in range(3)])
            v.co += cache[q]
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    # undersides close to the ground are never seen
    bm.normal_update()
    down = [f for f in bm.faces if f.normal.z < -.99 and all((v.co + pivot.location).z < .3 for v in f.verts)] if rough else []
    if len(down) < len(bm.faces):
        bmesh.ops.delete(bm, geom=down, context='FACES_ONLY')
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    used = sorted({f.material_index for f in bm.faces})
    for f in bm.faces:
        f.material_index = used.index(f.material_index)
        f.smooth = False
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for i in used:
        me.materials.append(mats[i])
    out = bpy.data.objects.new(name, me)
    pivot.users_collection[0].objects.link(out)
    out.parent = pivot
    for o in parts:
        bpy.data.objects.remove(o, do_unlink=True)
    return out


def finalise(r, size, col, rough):
    bpy.context.view_layer.update()
    pivots = [o for o in r.children_recursive if o.type == 'EMPTY' and o.name.startswith("Anim_")]
    bodies = []
    for i, p in enumerate([r] + pivots):
        kids = [o for o in p.children_recursive if o.type == 'MESH' and not o.name.startswith(("COL_", "Deck_"))
                and (p is not r or not any(q in pivots for q in _chain(o)))]
        glow = [o for o in kids if all(mt.name.startswith("Glow_") for mt in o.data.materials)]
        rest = [o for o in kids if o not in glow]
        if rest:
            bodies.append((p, _join("Body" if p is r else p.name.split(".")[0][5:] + "_Mesh", p, rest, rough, i)))
        if glow:
            bodies.append((p, _join("Glow_Body", p, glow, rough, i + 50)))
    bpy.context.view_layer.update()
    pts = [v for _, o in bodies for v in _verts(o, r)]
    lo = [min(v[i] for v in pts) for i in range(3)]
    hi = [max(v[i] for v in pts) for i in range(3)]
    want = (size[0], size[1], size[2])  # Blender axes: x, z(depth), height
    k = [want[i] / (hi[i] - lo[i]) for i in range(3)]
    off = [(hi[0] + lo[0]) / 2, (hi[1] + lo[1]) / 2, lo[2]]
    if any(abs(a - 1) > .05 for a in k):
        print(f"FIT {r.name}: x {k[0]:.3f} z {k[1]:.3f} y {k[2]:.3f}")
    for p, o in bodies:
        q = Vector((0, 0, 0)) if p is r else p.location.copy()
        for v in o.data.vertices:
            w = v.co + q
            new = Vector([(w[i] - off[i]) * k[i] for i in range(3)])
            v.co = new - (Vector([(q[i] - off[i]) * k[i] for i in range(3)]) if p is not r else Vector((0, 0, 0)))
        o.data.update()
    for p in pivots:
        p.location = Vector([(p.location[i] - off[i]) * k[i] for i in range(3)])
    w, d, h = size
    if col == "box":
        bev.box("COL_Body", (w, h, d), (0, h / 2, 0), m("conc"), r, bevel=0)
    elif col == "round":
        c(r, w / 2, h, (0, h / 2, 0), "conc", 16).name = "COL_Body"


def _chain(o):
    while o.parent is not None:
        o = o.parent
        yield o


def prop(w, d, h, budget=500, /, col="box", name=None, rough=.008, **args):
    """Registers fn(r) with footprint w x d and height h. args are passed to fn (variants)."""
    def deco(fn):
        key = name or fn.__name__

        def build(r):
            fn(r, **args)
            finalise(r, (w, d, h), col, rough)
        build.__name__ = key
        PROPS[key], BUDGET[key], SIZES[key] = build, budget, [w, d, h]
        return fn
    return deco


def variants(fn, base, sizes, budget, **k):
    for i, (w, d, h) in enumerate(sizes):
        prop(w, d, h, budget, name=f"{base}_{'ABCDEFGH'[i]}", w=w, d=d, h=h, i=i, **k)(fn)


# ================================================================ containers and trains

def corr_poly(x0, x1, z0, z1, n, front=True, back=True, depth=.07):
    """Footprint of a corrugated box."""
    w = (x1 - x0) / n
    out = []
    for i in range(n):
        x = x0 + i * w
        out += [(x, z1), (x + w * .5, z1), (x + w * .6, z1 - depth), (x + w * .9, z1 - depth)] if front else []
    out += [(x1, z1)] if front else [(x0, z1), (x1, z1)]
    lo = []
    for i in range(n):
        x = x0 + i * w
        lo += [(x, z0), (x + w * .5, z0), (x + w * .6, z0 + depth), (x + w * .9, z0 + depth)] if back else []
    lo += [(x1, z0)] if back else [(x0, z0), (x1, z0)]
    return out + lo[::-1]


def container(r, y, z, key, dark, front, back, ribs, seed, doors=1):
    L, H, D = 12.1, 2.58, 2.46
    g = random.Random(seed)
    extr(r, corr_poly(-L / 2 + .08, L / 2 - .08, z - D / 2 + .04, z + D / 2 - .04, ribs, front, back), y + .12, y + H - .1, key)
    for sz in ((1,) if front else ()) + ((-1,) if back else ()):
        for yy in (y + .08, y + H - .07):
            bx(r, (L, .15, .1), (0, yy, z + sz * (D / 2 - .04)), dark)
    for sx in (-1, 1):
        for sz in (-1, 1):
            bx(r, (.16, H, .16), (sx * (L / 2 - .08), y + H / 2, z + sz * (D / 2 - .08)), dark)
    e = doors * L / 2
    bx(r, (.05, H - .3, .05), (e, y + H / 2, z), "asph")
    for q in (-.75, -.35, .35, .75):
        bx(r, (.06, H - .35, .05), (e, y + H / 2, z + q), "steel")
    # number plate, rust runs
    if front:
        bx(r, (1.5, .5, .03), (-L * .32, y + 1.85, z + D / 2 - .03), "white")
        for _ in range(2):
            h = g.uniform(.5, 1.3)
            bx(r, (g.uniform(.25, .6), h, .03), (g.uniform(-.2, .42) * L, y + H - .15 - h / 2, z + D / 2 - .03), "rust")


@prop(12.2, 2.5, 5.2, 1200, name="Container_Stack_A", deep=False)
@prop(12.2, 5, 5.2, 1200, name="Container_Stack_B", deep=True)
def Container_Stack(r, deep):
    rows = [(1.25, True, False), (-1.25, False, True)] if deep else [(0, True, True)]
    pal = [("blue", "steel_d"), ("rustm", "brick_d"), ("corr", "steel_d"), ("brick", "brick_d")]
    k = 0
    for z, f, bk in rows:
        for lvl in (0, 1):
            key, dark = pal[(k * 3 + (1 if deep else 0)) % 4]
            container(r, lvl * 2.6, z, key, dark, f, bk, 6 if deep else 8, k + 3, 1 if k % 2 == 0 else -1)
            if lvl:
                for i in range(7):  # roof bows and rust
                    bx(r, (.12, .04, 2.2), ((i - 3) * 1.6, 5.18, z), dark)
                stain(r, 2.9 - z * 2, 5.17, z + .3, .7, "rust", k)
                if not deep:
                    stain(r, -3.6 + z, 5.17, z - .4, .45, "rustm" if key != "rustm" else "rust", k + 9)
            k += 1


def rail_chassis(r, L=12, y=.95, key="steel_d", bog=3.9):
    """Frame, two bogies with four wheels each, buffers."""
    bx(r, (L - .9, .22, 1.7), (0, y - .11, 0), key)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b(r, (2.7, .28, .14), (sx * bog, .52, sz * 1.0), "asph", .02)
            for q in (-.85, .85):
                c(r, .43, .13, (sx * bog + q, .43, sz * .78), "rustm", 10, "z")
                bx(r, (.2, .2, .1), (sx * bog + q, .47, sz * 1.1), "steel")
            c(r, .1, .4, (sx * (L / 2 - .24), y - .08, sz * .85), "steel_d", 6, "x")
            c(r, .22, .08, (sx * (L / 2 - .04), y - .08, sz * .85), "steel", 6, "x")
        bx(r, (.1, .35, 2.5), (sx * (L / 2 - .45), y - .1, 0), "rust")
        bx(r, (.45, .12, .14), (sx * (L / 2 - .24), y - .15, 0), "steel")


@prop(12, 3, 3.6, 1800)
def Wagon_Box(r):
    rail_chassis(r)
    L = 11.2
    extr(r, corr_poly(-L / 2, L / 2, -1.4, 1.4, 9), .95, 3.05, "rustm brick_d", lambda i: 0)
    bev.prism("p", [(-1.5, 3.0), (1.5, 3.0), (1.42, 3.16), (.85, 3.46), (0, 3.6), (-.85, 3.46), (-1.42, 3.16)], L / 2 + .1,
              (0, 0, 0), ms("steel_d corr"), r, tone=lambda f: 1 if f.normal.y > .9 else 0)
    for i in range(6):  # roof seams
        x = -4.7 + i * 1.88
        for sg in (-1, 1):
            s(r, (x, 3.63, 0), (x, 3.2, sg * 1.45), .07, "steel_d")
    for sz in (-1, 1):
        bx(r, (6.2, .08, .1), (.8, 2.98, sz * 1.44), "steel")
        bx(r, (1.3, 1.95, .08), (-.55, 1.98, sz * 1.37), "asph")          # half open door
        b(r, (2.3, 1.98, .1), (1.2, 1.98, sz * 1.45), "blue", .02)
        for q in (-.9, 0, .9):
            bx(r, (.1, 1.9, .04), (1.2 + q, 1.98, sz * 1.5), "steel_d")
        s(r, (.2, 1.1, sz * 1.5), (2.2, 2.85, sz * 1.5), .08, "steel_d", .04)
        bx(r, (1.1, .55, .03), (-3.9, 2.2, sz * 1.41), "white")
        bx(r, (.6, 1.1, .03), (4.3, 1.6, sz * 1.41), "rust")
        bx(r, (.9, .06, .3), (-4.6, .55, sz * 1.3), "steel_d")
    ladder(r, -5.66, .8, 1, 3.1, "steel", "z")
    bev.patch("p", .75, (-2.6, 3.47, .7), m("rust"), r, 8, 3, .02).rotation_euler = bev.conv((19, 0, 0))


@prop(12, 3, 2.6, 1800)
def Wagon_Ore(r):
    rail_chassis(r)
    # sloped hopper: box growing upwards, hollow look through the load
    v = []
    for x, y, z in ((4.7, .95, 1.0), (5.6, 1.7, 1.45), (5.6, 2.25, 1.45)):
        v += [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)]
    f = [[0, 1, 2, 3]] + [[k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i] for k in (0, 1) for i in range(4)]
    mesh(r, v, f, "brick_d rustm", [0] * 5 + [1] * 4)
    for sz in (-1, 1):
        b(r, (11.3, .14, .16), (0, 2.27, sz * 1.42), "steel_d", .02)
        for i in range(8):
            x = -4.9 + i * 1.4
            bx(r, (.12, .62, .1), (x, 1.96, sz * 1.47), "steel_d")
            s(r, (x, 1.68, sz * 1.45), (x * .86, .98, sz * 1.02), .1, "steel_d")
        bx(r, (1.4, .4, .03), (-2.8 + .7, 1.98, sz * 1.47), "white")
    for sx in (-1, 1):
        b(r, (.16, .14, 2.8), (sx * 5.6, 2.27, 0), "steel_d", .02)
    for i, x in enumerate((-3.7, 0, 3.7)):
        heap(r, 2.15, .85 - .15 * (i == 1), "rustm brick_d ballast rust", 5 + i, 10, 3, (x, 1.75, 0), 1, .62)
    lumps(r, [(-1.9, 2.15, .4), (1.8, 2.15, -.5), (2.1, 2.1, .6), (-2, 2.1, -.7)], "rust rust_l brick_d", 4, (.25, .45))


@prop(12, 3, 3.4, 1800)
def Wagon_Tank(r):
    rail_chassis(r)
    prof = [(-5.5, .0), (-5.45, .55), (-5.1, .95), (-4.7, 1.06), (-1.7, 1.06), (1.7, 1.06), (4.7, 1.06), (5.1, .95), (5.45, .55), (5.5, 0)]
    rev(r, prof, (0, 2.02, 0), "steel steel_d plaster", 14, lambda k, i: 1 if i in (12, 13, 0) and k not in (0, 8) else (2 if k == 4 else 0), "x")
    for x in (-3.6, -1.7, 1.7, 3.6):
        c(r, 1.1, .09, (x, 2.02, 0), "steel_d", 14, "x")
    for x in (-3.9, 3.9):
        bx(r, (.7, .7, 2.0), (x, 1.2, 0), "steel_d")
    c(r, .42, .3, (0, 3.2, 0), "steel_d", 10)
    c(r, .48, .07, (0, 3.36, 0), "steel", 10)
    for sz in (-1, 1):
        bx(r, (2.6, .06, .42), (0, 2.98, sz * .72), "steel_d")
        rails(r, [(-1.3, sz * 1.0), (0, sz * 1.0), (1.3, sz * 1.0)], 2.75, "yel", .6, mid=False)
        bx(r, (.8, .8, .06), (2.8, 2.05, sz * 1.08), "yel", rot=(0, 0, 45))
        bx(r, (.35, .35, .08), (2.8, 2.05, sz * 1.09), "asph", rot=(0, 0, 45))
        bx(r, (.4, 1.0, .06), (-2.7, 1.75, sz * 1.06), "rust")
        b(r, (9.6, .1, .12), (0, 1.0, sz * 1.42), "rustm", .02)
    ladder(r, .95, 1.27, 1.0, 2.95, "steel")
    ladder(r, -.95, -1.27, 1.0, 2.95, "steel")
    tube(r, [(0, 1.2, 0), (0, .5, 0), (0, .5, 1.1)], .12, "rust")
    c(r, .2, .06, (0, .5, 1.25), "red", 8, "z")


@prop(12, 3, 3.8, 1800, col="box")
def Train_Loco(r):
    rail_chassis(r, key="asph", bog=3.7)
    b(r, (11, .3, 2.8), (0, 1.1, 0), "steel_d", .03)
    b(r, (6.2, 1.5, 1.9), (1.9, 2.0, 0), "steel_d blue corr", .1)        # long hood
    b(r, (1.7, 1.25, 1.9), (-4.4, 1.87, 0), "steel_d blue corr", .1)     # short hood
    b(r, (2.3, 2.3, 2.6), (-2.4, 2.4, 0), "steel_d blue blue", .05)      # cab
    b(r, (2.7, .2, 3.0), (-2.4, 3.6, 0), "steel_d", .05)
    for sz in (-1, 1):
        for q in (-.55, .55):
            bx(r, (.8, .75, .05), (-2.4 + q, 2.95, sz * 1.3), "asph")
        bx(r, (.6, 1.1, .04), (-1.75, 1.85, sz * 1.31), "corr")
        for i in range(5):
            bx(r, (.5, .85, .05), (-.3 + i * .9, 2.1, sz * .96), "steel_d" if i % 2 else "corr")
        bx(r, (6.1, .18, .04), (1.9, 1.42, sz * .965), "yel")
        bx(r, (.7, .5, .04), (4.4, 1.9, sz * .965), "rust")
        rails(r, [(-.9, sz * 1.42), (1, sz * 1.42), (3, sz * 1.42), (5.3, sz * 1.42)], 1.25, "yel", .85, mid=False)
        rails(r, [(-5.3, sz * 1.42), (-3.7, sz * 1.42)], 1.25, "yel", .85, mid=False)
    for x in (-1.24, -3.56):
        for sz in (-1, 1):
            bx(r, (.05, .7, .9), (x, 3.0, sz * .6), "asph")
    for x, sg in ((5.02, 1), (-5.27, -1)):
        for sz in (-1, 1):
            c(r, .16, .08, (x, 2.2, sz * .65), "lamp", 8, "x")
        bx(r, (.05, .35, .9), (x, 1.75, 0), "steel_d")
        for i in range(6):
            bx(r, (.05, .32, .42), (sg * 5.56, 1.05, -1.05 + i * .42), "yel" if i % 2 else "asph")
    for x in (.6, 2.4, 4.0):
        c(r, .42 if x < 4 else .2, .12 if x < 4 else .5, (x, 2.8 if x < 4 else 2.95, 0), "asph", 7)
    tube(r, [(-2.9, 3.75, .8), (-2.2, 3.75, .8)], .09, "yel")
    stain(r, 1.5, 2.75, .5, .35)
    stain(r, 3.3, 2.75, -.45, .28, "rustm", 4)


@prop(12, 3, 3.4, 1800, col=None)
def Train_Wagon_Open(r):
    """Open side +z. Deck at y 1, in the middle a ramp from the ground to the deck. Collision: floor, ramp, walls."""
    rail_chassis(r, y=.9)
    # the ramp cuts the frame in the middle, dark cheeks hide it
    for sx in (-1, 1):
        for i in range(5):
            bx(r, (.84, .1, 2.8), (sx * (2.03 + i * .85), .965, 0), ("earth", "grn_l", "ballast")[(i + (sx > 0)) % 3])
        b(r, (4.3, .28, .1), (sx * 3.75, .85, 1.42), "rust", .02)
        b(r, (.1, .95, 1.95), (sx * 1.6, .5, .5), "steel_d", .02)
        for x in (1.75, 3.7, 5.75):
            b(r, (.12, 1.0 if x < 5 else 2.4, .12), (sx * x, 1.5 if x < 5 else 2.2, 1.4), "steel_d", .02)
        bx(r, (3.95, .3, .06), (sx * 3.75, 1.75, 1.42), "blue")
        b(r, (.12, 2.3, 2.8), (sx * 5.75, 2.15, 0), "blue", .02)
        for z in (-.8, 0, .8):
            bx(r, (.08, 2.2, .12), (sx * 5.84, 2.15, z), "steel_d")
    bx(r, (3.2, .1, .85), (0, .965, -1.0), "earth")
    mesh(r, [(-1.55, 0, 1.48), (1.55, 0, 1.48), (1.55, 1, -.55), (-1.55, 1, -.55), (-1.55, 0, 1.3), (1.55, 0, 1.3), (1.55, .85, -.55), (-1.55, .85, -.55)],
         [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [2, 3, 7, 6], [0, 3, 7, 4], [1, 2, 6, 5]], "steel", at=(0, .02, 0))
    for i in range(6):
        t = (i + .5) / 6
        bx(r, (2.8, .03, .07), (0, t + .035, 1.48 - 2.03 * t), "yel" if i in (0, 5) else "steel_d", rot=(26, 0, 0))
    extr(r, corr_poly(-5.7, 5.7, -1.46, -1.36, 10, False, True), 1, 3.15, "blue")
    bx(r, (11.6, .14, .3), (0, 3.2, -1.33), "steel_d")
    bx(r, (11.6, .06, .9), (0, 3.36, -1.0), "corr")
    for x in (-3.8, 0, 3.8):
        s(r, (x, 2.75, -1.35), (x, 3.32, -.6), .08, "steel_d")
    bx(r, (.9, .9, .03), (-2.6, 2.3, -1.34), "white")
    bx(r, (.7, 1.2, .03), (4.0, 1.7, -1.34), "rust")
    W = [((4.1, .16, 2.7), (3.7, .92, 0), "Deck_L"), ((4.1, .16, 2.7), (-3.7, .92, 0), "Deck_R"), ((3.3, .16, .9), (0, .92, -.98), "Deck_M")]
    for sz_, at, nm in W:
        bev.box(nm, sz_, at, m("earth"), r, bevel=0)
    ramp = mesh(r, [(-1.5, 0, 1.44), (1.5, 0, 1.44), (1.5, 1, -.55), (-1.5, 1, -.55), (-1.5, .3, -.55), (1.5, .3, -.55)],
                [[0, 1, 2, 3], [0, 3, 4], [1, 5, 2], [0, 4, 5, 1], [3, 2, 5, 4]], "steel")
    ramp.name = "Deck_Ramp"
    for nm, sz_, at in (("COL_Back", (12, 2.4, .2), (0, 2.2, -1.4)), ("COL_EndA", (.2, 2.4, 3), (5.85, 2.2, 0)), ("COL_EndB", (.2, 2.4, 3), (-5.85, 2.2, 0)),
                        ("COL_SideA", (4.2, 1, .15), (3.85, 1.5, 1.42)), ("COL_SideB", (4.2, 1, .15), (-3.85, 1.5, 1.42))):
        bev.box(nm, sz_, at, m("conc"), r, bevel=0)


# ================================================================ rail yard and roads

@prop(1.6, 1.6, 7, 700)
def Crane_Leg(r):
    b(r, (1.6, .5, 1.6), (0, .25, 0), "conc_d conc conc", .06)
    for sx in (-1, 1):
        for sz in (-1, 1):
            s(r, (sx * .58, .5, sz * .58), (sx * .42, 6.6, sz * .42), .2, "yel")
            bx(r, (.34, .1, .34), (sx * .58, .55, sz * .58), "steel_d")
    for i in range(4):
        y0, y1 = .8 + i * 1.45, .8 + (i + 1) * 1.45
        a, d = .58 - .025 * y0, .58 - .025 * y1
        q = 1 if i % 2 else -1
        for sg in (-1, 1):
            s(r, (-q * a, y0, sg * a), (q * d, y1, sg * d), .09, "steel_d")
            s(r, (sg * a, y0, q * a), (sg * d, y1, -q * d), .09, "steel_d")
    b(r, (1.5, .4, 1.5), (0, 6.8, 0), "steel_d steel steel", .05)
    for z in (-.79, .79):
        hazard(r, -.75, .75, .3, z, .3, 5)
    ladder(r, 0, .66, .6, 6.5, "steel", step=.55)


@prop(34, 6, 1, 1500)
def Platform(r):
    n = 9
    g = random.Random(3)
    b(r, (33.8, .72, 5.6), (0, .36, 0), "conc_d", .03)
    for i in range(n):
        w = 34 / n
        for j, z in enumerate((-1.25, 1.25)):
            b(r, (w - .05, .22, 2.45), (-17 + w * (i + .5), .875 - g.choice((0, 0, .015)), z), g.choice(("conc", "conc", "plaster", "conc_d")), .03)
        for z in (-2.78, 2.78):
            bx(r, (w - .04, .26, .44), (-17 + w * (i + .5), .87, z), "white" if g.random() < .72 else "conc")
    for i in range(5):
        for z in (-2.83, 2.83):
            bx(r, (.4, .74, .16), (-15.2 + i * 7.6, .37, z), "conc")
    for i in range(7):   # worn yellow line, oil and rust marks
        for z in (-2.25, 2.25):
            bx(r, (g.uniform(2.4, 4.2), .02, .14), (-14.4 + i * 4.8, .99, z), "yel")
    for x, z, k in ((-11, .4, "rust"), (-2, -.9, "asph"), (6.5, .8, "ballast"), (13, -.7, "rust")):
        bev.patch("p", 1.0, (x, .985, z), m(k), r, 8, int(x) + 30, .012)
    for x in (-8, 4, 12):
        bx(r, (1.0, .02, .5), (x, .993, 0), "steel_d")


def crushed(r, at, yaw, key, g, L=4.1, W=1.72, H=1.18, wheels=0):
    """Flattened car for walls and heaps: body, squeezed cabin (dark glass sides), 22 triangles without wheels."""
    v = []
    j = lambda q=.07: g.uniform(-q, q)
    for x, y, z in ((-.5, .08, -.5), (.5, .08, -.5), (.5, .08, .5), (-.5, .08, .5), (-.49, .6, -.48), (.5, .52, -.48), (.5, .52, .48), (-.49, .6, .48)):
        v.append((x * L + j(), y * H + j(.03), z * W + j(.05)))
    q = g.uniform(-.05, .05)
    for x, y, z in ((-.36 + q, .58, -.46), (.24 + q, .58, -.46), (.24 + q, .58, .46), (-.36 + q, .58, .46), (-.27 + q, 1, -.37), (.08 + q, .96, -.37), (.08 + q, .96, .37), (-.27 + q, 1, .37)):
        v.append((x * L + j(), y * H + j(.05), z * W + j(.05)))
    f, t = [], []
    for o in (0, 8):
        for i in range(4):
            f.append([o + i, o + (i + 1) % 4, o + 4 + (i + 1) % 4, o + 4 + i])
            t.append(1 if o else 0)
        f.append([o + 4, o + 5, o + 6, o + 7])
        t.append(0)
    f.append([0, 1, 2, 3])
    t.append(1)
    piv = grp("t", r, at, yaw)
    mesh(piv, v, f, key + " asph", t)
    for i in range(wheels):
        sx, sz = ((1, 1), (-1, 1), (1, -1), (-1, -1))[i]
        c(piv, .3, .16, (sx * L * .31, .3, sz * W * .47), "slag", 6, "z")
    if wheels:
        bx(piv, (.08, .14, W * .8), (L * .5, .35, 0), "steel")
        bx(piv, (.5, .03, .9), (L * .37, .61 * H, .1), "slag" if key in ("rust", "rustm") else "rustm")


CARS = "blue rust rustm corr plaster brick grn_l steel steel_d brick_d".split()


def Car_Wall(r, w, d, h, i):
    g = random.Random(40 + i)
    lay = 3
    H = h / lay
    small = w < 7
    long_n = max(1, round(w / 4.3))
    full = long_n * 2 * lay
    detail = 4 if full <= 12 else (2 if full < 24 else 1)
    last = None
    for k in range(lay):
        cross = k == 1  # middle layer lies across, the wall gets a bond
        if cross and d >= 3.4:
            n = max(2, round(w / 1.95))
            for q in range(n):
                key = g.choice([a for a in CARS if a != last])
                last = key
                crushed(r, (-w / 2 + w / n * (q + .5), k * H, g.uniform(-.06, .06)), 90 if g.random() < .5 else -90, key, g, d * .96, w / n * .95, H * 1.12)
            continue
        for row in (-1, 1):
            n = long_n - (1 if k == 2 and not small and row == -1 else 0)
            for q in range(n):
                key = g.choice([a for a in CARS if a != last])
                last = key
                shift = 0 if n == long_n else g.uniform(-.8, .8)
                crushed(r, (-w / 2 + w / long_n * (q + .5 + (.5 if n < long_n else 0)) + shift * .3, k * H, row * d * .25), g.choice((0, 180)) + (g.uniform(-3, 3) if k == 2 else 0), key, g,
                        w / long_n * .97, d * .49, H * 1.05, detail if (k == 2 or small) else (1 if row == 1 and full < 30 else 0))
    # loose bits: tyres and a bent beam on top
    c(r, .34, .2, (w * .2, h - .52, d * .27), "slag", 8)
    s(r, (-w * .3, h - .3, -d * .3), (-w * .05, h - .12, d * .2), .12, "steel")


variants(Car_Wall, "Car_Wall", [(5.8, 3.5, 3.6), (12, 3.5, 3.6), (14, 4, 3.6), (16, 3, 3.6), (16, 3.5, 3.6), (16, 4, 3.6), (22, 3.5, 3.6)], 1200)


def cab(r, x, w, h, key, d=2.6, y=.75):
    """Truck cab, front +x."""
    z = d / 2
    bev.prism("p", [(-z, 0), (z, 0), (z, h * .5), (z * .93, h), (-z * .93, h), (-z, h * .5)], w / 2, (x, y, 0), ms(key), r, bevel=.06)
    bx(r, (.06, h * .36, d * .8), (x + w / 2, y + h * .7, 0), "asph")
    bx(r, (.05, h * .2, d * .6), (x + w / 2 + .01, y + h * .3, 0), "steel_d")
    for q in (-1, 1):
        bx(r, (w * .5, h * .33, .05), (x + w * .1, y + h * .7, q * z * .97), "asph")
        bx(r, (.08, .18, .32), (x + w / 2 + .02, y + h * .16, q * z * .74), "white")
        b(r, (.12, .4, .2), (x + w * .5, y + h * .75, q * (z + .02)), "steel_d", .02)
    b(r, (.22, .3, d), (x + w / 2, y - .1, 0), "steel_d", .04)


@prop(7, 2.8, 3.2, 1800, name="Truck_Parked_A")
def Truck_Box(r):
    b(r, (6.6, .22, 1.3), (-.1, .72, 0), "asph", .02)
    cab(r, 2.65, 1.5, 1.75, "blue")
    extr(r, corr_poly(-3.45, 1.7, -1.34, 1.34, 8), .85, 3.1, "plaster")
    for sz in (-1, 1):
        b(r, (5.2, .12, .1), (-.87, 3.12, sz * 1.32), "steel_d", .02)
        b(r, (5.2, .14, .1), (-.87, .9, sz * 1.32), "steel_d", .02)
        bx(r, (2.6, .7, .03), (-.9, 2.1, sz * 1.345), "blue")
        bx(r, (.9, .35, .03), (-.9, 2.1, sz * 1.36), "white")
        bx(r, (.6, .8, .03), (-2.8, 1.35, sz * 1.345), "rust")
        for x in (2.5, -2.2):
            wheel(r, x, .46, sz * 1.12, .46, .34)
        b(r, (1.1, .4, .3), (.4, .6, sz * 1.05), "steel_d", .03)
    for z in (-.66, .66):
        b(r, (.06, 2.1, 1.25), (-3.46, 1.98, z), "corr", .02)
        bx(r, (.05, 2.0, .06), (-3.5, 1.98, z * .4), "steel")
    b(r, (5.0, .06, 2.4), (-.87, 3.12, 0), "corr", .02)
    stain(r, -1.6, 3.14, .4, .55)
    stain(r, .6, 3.14, -.6, .4, "steel_d", 6)
    for i in range(4):
        bx(r, (.07, .05, 2.4), (-3.0 + i * 1.3, 3.15, 0), "steel_d")
    b(r, (.3, .3, 1.4), (2.4, 2.65, 0), "steel_d", .03)


@prop(10, 2.8, 3.2, 1800, name="Truck_Parked_B")
def Truck_Tarp(r):
    b(r, (9.4, .24, 1.3), (-.2, .75, 0), "asph", .02)
    cab(r, 4.05, 1.65, 2.1, "brick")
    b(r, (7.7, .2, 2.7), (-1.1, 1.0, 0), "steel_d", .03)
    # tarp over hoops, one bay torn open
    for x0, x1 in ((-4.9, -2.3), (-2.25, .2), (1.5, 2.7)):
        prof = [(-1.33, 1.1), (1.33, 1.1), (1.33, 2.5), (1.05, 3.0), (0, 3.2), (-1.05, 3.0), (-1.33, 2.5)]
        bev.prism("p", prof, (x1 - x0) / 2, ((x0 + x1) / 2, 0, 0), ms("grn grn_l"), r, bevel=.03, tone=lambda f: 1 if f.normal.y > .3 else 0)
    for x in (-3.6, -1.0, .2, .85, 1.5):
        tube(r, [(x, 1.1, -1.35), (x, 2.5, -1.35), (x, 3.02, -1.06), (x, 3.2, 0), (x, 3.02, 1.06), (x, 2.5, 1.35), (x, 1.1, 1.35)], .045, "steel", 4)
    b(r, (.9, .8, .9), (.85, 1.5, .5), "earth", .03)
    b(r, (.8, .6, .8), (.85, 1.4, -.6), "rustm", .03)
    for sz in (-1, 1):
        b(r, (7.7, .4, .07), (-1.1, 1.25, sz * 1.36), "brick", .02)
        for x in (3.9, -2.6, -3.75):
            wheel(r, x, .5, sz * 1.12, .5, .36)
        b(r, (1.4, .45, .3), (1.2, .62, sz * 1.05), "steel", .04)
        bx(r, (.1, .16, .3), (-4.98, .95, sz * 1.0), "red")
    c(r, .1, 1.8, (3.05, 2.2, -1.1), "steel_d", 6)


@prop(4.6, .5, 1.2, 500, col=None)
def Crossing_Barrier(r):
    """Anim_Arm turns around z (0 = closed, about 85 = open)."""
    x = -2.0
    b(r, (.6, .12, .5), (x, .06, 0), "conc", .02)
    b(r, (.4, .95, .36), (x, .58, 0), "steel_d red red", .03)
    b(r, (.46, .08, .42), (x, 1.08, 0), "steel_d", .02)
    c(r, .07, .1, (x, 1.15, 0), "lamp", 8)
    a = grp("Anim_Arm", r, (x, .86, 0))
    c(a, .12, .46, (0, 0, 0), "steel", 8, "z")
    for i in range(8):
        bx(a, (.5, .13 - .006 * i, .07), (.3 + .5 * i, 0, .2), "white" if i % 2 else "red")
    for i in range(4):
        s(a, (1.2 + i * .8, -.05, .2), (1.2 + i * .8, -.5, .2), .035, "steel")
    s(a, (1.2, -.5, .2), (3.6, -.5, .2), .035, "steel")
    bev.box("COL_Post", (.6, 1.2, .5), (-2.0, .6, 0), m("conc"), r, bevel=0)
    bev.box("COL_Arm", (4.2, .7, .12), (2.05, -.15, .2), m("conc"), a, bevel=0)


@prop(.6, .6, 3.6, 500)
def Rail_Signal(r):
    b(r, (.6, .3, .6), (0, .15, 0), "conc", .04)
    c(r, .07, 3.0, (0, 1.7, 0), "steel", 6)
    b(r, (.44, 1.05, .16), (0, 3.02, .1), "asph", .03)
    bx(r, (.52, 1.13, .04), (0, 3.02, .0), "white")
    for y, k in ((3.32, "red"), (3.02, "ember"), (2.72, "grn")):
        c(r, .1, .06, (0, y, .2), k, 8, "z")
        bx(r, (.24, .03, .14), (0, y + .12, .23), "asph")
    for i in range(5):
        bx(r, (.16, .16, .16), (0, .55 + i * .32, 0), "red" if i % 2 == 0 else "white")
    ladder(r, 0, -.2, .3, 2.5, "steel_d", w=.3)
    b(r, (.34, .42, .2), (.0, 1.0, .18), "steel_d", .02)


@prop(2.2, 1.6, 1.1, 500)
def Rail_Wheels(r):
    for z in (-.55, .55):
        for x in (-.55, .56):
            c(r, .54, .14, (x, .55, z), "rust" if x < 0 else "rustm", 12, "z")
            c(r, .2, .24, (x, .55, z), "steel_d", 8, "z")
    for x in (-.55, .56):
        c(r, .1, 1.6, (x, .55, 0), "steel", 8, "z")
    for x in (-1.0, 0.02, 1.02):
        b(r, (.16, .12, 1.5), (x, .06, 0), "earth", .02)


@prop(2.6, 1.6, 1.2, 500)
def Sleeper_Stack(r):
    g = random.Random(6)
    for k in range(4):
        for i in range(5 if k < 3 else 3):
            along = k % 2 == 0
            q = -.62 + i * .31
            key = g.choice(("earth", "ballast", "brick_d", "grn_l"))
            if along:
                bx(r, (2.55, .26, .27), (g.uniform(-.03, .03), .14 + k * .29, q), key)
            else:
                bx(r, (.27, .26, 1.55), (-1.05 + i * (.525 if k < 3 else .8), .14 + k * .29, 0), key)
    bx(r, (2.5, .24, .27), (0, 1.12, .1), "earth", rot_y=9)


@prop(1.2, .4, .03, 200, col=None, rough=0)
def Drain_Grate(r):
    bx(r, (1.12, .015, .32), (0, .008, 0), "asph")
    for z in (-.18, .18):
        bx(r, (1.2, .03, .05), (0, .015, z), "steel_d")
    for x in (-.58, .58):
        bx(r, (.05, .03, .32), (x, .015, 0), "steel_d")
    for i in range(9):
        bx(r, (.045, .026, .32), (-.48 + i * .12, .013, 0), "steel" if i != 6 else "rust")


@prop(10, 2, 6, 1200, col=None)
def Pipe_Bridge_S(r):
    for x in (-4.75, 4.75):
        for z in (-.8, .8):
            b(r, (.5, .3, .4), (x, .15, z), "conc", .03)
            bx(r, (.2, 5.0, .2), (x, 2.7, z), "steel_d")
        s(r, (x, .6, -.8), (x, 2.8, .8), .1, "steel_d")
        s(r, (x, 2.8, .8), (x, 5.0, -.8), .1, "steel_d")
        for z in (-.92, .92):
            hazard(r, x - .1, x + .1, 1.0, z, 1.1, 1)
    for z in (-.8, .8):
        bx(r, (9.7, .16, .14), (0, 5.1, z), "rustm")
        bx(r, (9.7, .1, .1), (0, 5.92, z), "rustm")
        for i in range(7):
            x = -4.7 + i * 1.567
            bx(r, (.08, .8, .08), (x, 5.5, z), "rustm")
            if i < 6:
                s(r, (x, 5.15, z), (x + 1.567, 5.9, z), .07, "rust")
    for i in range(7):
        bx(r, (.1, .1, 1.7), (-4.7 + i * 1.567, 5.13, 0), "steel_d")
    for z, rad, k in ((-.45, .26, "steel"), (.12, .2, "yel"), (.52, .13, "rust")):
        c(r, rad, 10, (0, 5.2 + rad, z), k, 10, "x")
        for x in (-3.2, 0, 3.1):
            c(r, rad + .06, .14, (x + z, 5.2 + rad, z), "steel_d", 10, "x")
    s(r, (1.0, 5.05, .85), (1.0, 5.8, .85), .5, "white", .03)


# ================================================================ power plant, refinery

def insulator(r, x, y, z, h, rad=.2, key="brick_d plaster", n=8, k=4):
    prof = [(0, rad * .6)]
    for i in range(k):
        a = h * i / k
        prof += [(a + h / k * .25, rad), (a + h / k * .55, rad * .55)]
    prof += [(h, rad * .4)]
    return rev(r, prof, (x, y, z), key, n, lambda q, i: 1 if q % 2 == 0 and q else 0)


@prop(4, 4, 3, 1500)
def Transformer(r):
    b(r, (4, .3, 4), (0, .15, 0), "conc_d conc conc", .05)
    b(r, (2.2, 1.45, 1.7), (0, 1.05, 0), "steel_d corr steel", .06)
    b(r, (2.36, .1, 1.86), (0, 1.8, 0), "steel_d", .02)
    for sg in (-1, 1):
        for i in range(7):
            bx(r, (.07, 1.15, .75), (-.95 + i * .315, 1.05, sg * 1.3), "corr" if i % 3 else "rustm")
        for y in (.55, 1.55):
            c(r, .07, 2.1, (0, y, sg * 1.28), "steel_d", 6, "x")
        for sx in (-1, 1):
            b(r, (.4, .3, .3), (sx * 1.75, .45, sg * 1.75), "conc", .03)
            bx(r, (.08, 1.15, .08), (sx * 1.92, .85, sg * 1.92), "yel")
            s(r, (sx * 1.92, 1.35, sg * 1.92), (sx * 1.92, 1.35, sg * .5), .05, "yel")
        s(r, (-1.92, 1.35, sg * 1.92), (1.92, 1.35, sg * 1.92), .05, "yel")
    for i, x in enumerate((-.7, 0, .7)):
        insulator(r, x, 1.84, .35, 1.0, .19)
        c(r, .06, .16, (x, 2.88, .35), "power" if i == 1 else "steel", 6)
    c(r, .3, 1.8, (0, 2.45, -.5), "steel", 10, "x")
    for x in (-.6, .6):
        bx(r, (.1, .45, .3), (x, 2.0, -.5), "steel_d")
        bx(r, (.05, .4, .4), (x * 1.52, 2.45, -.5), "steel_d")
    b(r, (.7, .8, .3), (1.35, .95, .35), "steel_d", .03, rot_y=90)
    bx(r, (.05, .34, .34), (1.52, 1.05, .35), "yel", rot=(45, 0, 0))
    c(r, .05, .06, (1.52, .72, .35), "power", 6, "x")
    bev.patch("p", .8, (-.9, .3, 1.35), m("asph"), r, 8, 3, .012)
    bx(r, (.5, .7, .02), (-.5, .9, .86), "rust")


@prop(12, 6, 6, 1500)
def Column_Block(r):
    b(r, (12, .3, 6), (0, .15, 0), "conc_d conc conc", .06)
    for x in (-5.4, 0, 5.4):
        for z in (-2.5, 2.5):
            bx(r, (.26, 3.7, .26), (x, 2.1, z), "steel_d")
    for z in (-2.5, 2.5):
        bx(r, (11.2, .28, .24), (0, 3.85, z), "steel_d")
        s(r, (-5.4, .4, z), (0, 3.7, z), .12, "rustm")
        s(r, (5.4, .4, z), (0, 3.7, z), .12, "rustm")
    b(r, (11.4, .1, 5.4), (0, 4.02, 0), "steel_d", 0)
    for i in range(8):
        bx(r, (.9, .03, 5.2), (-4.9 + i * 1.4, 4.08, 0), "corr" if i % 2 else "steel")
    rails(r, [(-5.6, 2.6), (-2.8, 2.6), (0, 2.6), (2.8, 2.6), (5.6, 2.6), (5.6, -2.6), (0, -2.6), (-5.6, -2.6)], 4.05, "yel", .9, True, False)
    for x, z, rad, k, top in ((-3.6, -.3, 1.25, "steel plaster steel_d", 5.8), (0, .2, 1.0, "rustm rust steel_d", 5.3), (3.5, -.4, 1.35, "corr steel steel_d", 6.0)):
        prof = [(0, rad), (1.3, rad), (1.55, rad + .07), (1.7, rad), (top - 1.3, rad), (top - .8, rad * .82), (top - .45, rad * .35), (top - .3, rad * .3)]
        rev(r, prof, (x, .3, z), k, 12, lambda q, i: 2 if q in (1, 2) else (1 if q >= 4 or i % 5 == 0 else 0))
    tube(r, [(-3.6, 5.4, -.3), (-3.6, 5.6, .9), (0, 5.6, .9), (0, 5.3, .2)], .16, "rust")
    tube(r, [(3.5, 2.4, 1.0), (3.5, 2.4, 2.1), (1.6, 2.4, 2.1), (1.6, .3, 2.1)], .18, "yel")
    tube(r, [(-3.6, 1.5, .9), (-3.6, 1.5, 2.1), (-1.6, 1.5, 2.1), (-1.6, 3.6, 2.1)], .14, "steel")
    c(r, .5, 2.4, (4.2, 1.0, 1.9), "blue", 10, "x")
    for x in (3.4, 5.0):
        bx(r, (.2, .5, .7), (x, .5, 1.9), "conc")
    hoop(r, .24, .035, (1.6, 1.2, 2.35), "red", 8, 4, "z")
    ladder(r, -5.7, 1.4, .3, 4.9, "yel", "z")


@prop(5, 3.6, 2.4, 1500)
def Heat_Exchanger(r):
    b(r, (5, .22, 3.6), (0, .11, 0), "conc_d conc conc", .05)
    for z, y, k in ((-.85, 1.15, "steel plaster steel_d"), (.9, 1.0, "rustm rust steel_d")):
        rev(r, [(-2.25, 0), (-2.2, .4), (-1.95, .62), (-1.6, .66), (1.6, .66), (1.95, .62), (2.2, .4), (2.25, 0)], (0, y, z), k, 12,
            lambda q, i: 1 if i in (2, 3) else 0, "x")
        for x in (-1.6, 1.6):
            c(r, .8, .12, (x, y, z), "steel_d", 12, "x")
            c(r, .8, .08, (x * .9, y, z), "steel", 12, "x")
        for x in (-.95, .95):
            b(r, (.28, y - .4, 1.0), (x, .2 + (y - .4) / 2, z), "conc", .03)
    tube(r, [(-1.0, 1.7, -.85), (-1.0, 2.22, -.85), (-1.0, 2.22, .9), (-1.0, 1.6, .9)], .17, "yel", 8)
    tube(r, [(1.0, 1.7, -.85), (1.0, 2.2, -.85), (2.3, 2.2, -.85), (2.3, .2, -.85)], .14, "steel", 8)
    tube(r, [(.7, 1.6, .9), (.7, 2.0, .9), (.7, 2.0, 1.65), (.7, .2, 1.65)], .12, "rust", 8)
    hoop(r, .26, .035, (.7, 1.25, 1.77), "red", 8, 4, "z")
    c(r, .11, .1, (-.3, 1.95, -.85), "white", 8, "y")
    bev.patch("p", .55, (-1.6, .22, 1.5), m("asph"), r, 7, 5, .012)


def tank_stairs(r, R, h, n, a0, turn):
    """Stairs winding around a tank wall, inside radius R."""
    pts = []
    for i in range(n):
        t = (i + 1) / n
        a = a0 + turn * t
        ca, sa = math.cos(a), math.sin(a)
        bx(r, (.6, .07, .62), (ca * (R - .33), h * t, sa * (R - .33)), "yel" if i % 4 == 0 else "steel_d", rot_y=-math.degrees(a))
        if i % 4 == 0 or i == n - 1:
            pts.append((ca * (R - .06), h * t, sa * (R - .06)))
            s(r, pts[-1], (pts[-1][0], h * t + .9, pts[-1][2]), .05, "yel")
    tube(r, [(x, y + .9, z) for x, y, z in pts], .04, "yel", 4)
    # a gate at the foot: the way up is shut
    bx(r, (.64, 1.45, .06), (math.cos(a0) * (R - .34), .74, math.sin(a0) * (R - .34)), "yel", rot_y=-math.degrees(a0))


def rust_runs(r, R, y1, n, seed, count):
    """Rust streaks from the rim, flat on the facets of an n-sided wall."""
    g = random.Random(seed)
    for _ in range(count):
        a = 2 * math.pi * (g.randrange(n) + .5) / n
        q = R * math.cos(math.pi / n) + .012
        h, w = g.uniform(.8, 2.6), g.uniform(.2, .7)
        bx(r, (.03, h, w), (math.cos(a) * q, y1 - h / 2, math.sin(a) * q), g.choice(("rust", "rustm")), rot_y=-math.degrees(a))


@prop(12, 12, 7, 1500, col="round")
def Tank_Big(r):
    n = 20
    b_ = 5.4
    rev(r, [(0, 6.0), (.35, 6.0), (.36, b_)], (0, 0, 0), "conc_d conc", n, lambda k, i: 1 if k else 0)
    rev(r, [(.3, b_), (2.2, b_), (2.25, b_ + .06), (2.4, b_ + .06), (2.45, b_), (4.2, b_), (4.25, b_ + .06), (4.4, b_ + .06), (4.45, b_), (5.7, b_),
            (5.75, b_ + .1), (5.95, b_ + .1), (6.0, b_ - .1), (6.5, .9), (6.55, 0)], (0, 0, 0), "steel plaster blue steel_d corr", n,
        lambda k, i: 3 if k in (1, 2, 3, 5, 6, 7, 9, 10, 11) else (2 if k == 4 else ((0 if i in (3, 4, 11) else (4 if i % 6 else 1)) if k >= 12 else (1 if i % 7 == 0 else 0))))
    rust_runs(r, b_, 5.7, n, 3, 8)
    tank_stairs(r, 6.0, 5.9, 20, .3, 1.7)
    ring = [(math.cos(2 * math.pi * i / 10) * 5.25, math.sin(2 * math.pi * i / 10) * 5.25) for i in range(10)]
    rails(r, ring, 6.0, "yel", .75, True, False)
    c(r, .45, .35, (1.6, 6.55, -1), "steel_d", 8)
    c(r, .25, .6, (-1.7, 6.6, 1.2), "rust", 8)
    c(r, .5, .2, (0, 1.2, 5.38), "steel_d", 10, "z")
    tube(r, [(-1.6, .9, 5.1), (-1.6, .9, 5.7), (-1.6, .1, 5.7)], .14, "rust", 5)
    bx(r, (1.5, 1.5, .05), (1.72, 3.3, 5.1), "white", rot=(0, 18, 0))
    bx(r, (.9, .9, .06), (1.73, 3.3, 5.13), "red", rot=(0, 18, 45))


@prop(10, 10, 5.5, 1500, col="round")
def Tank_Mid(r):
    n = 16
    b_ = 4.4
    rev(r, [(0, 5.0), (.3, 5.0), (.31, b_)], (0, 0, 0), "conc_d conc", n, lambda k, i: 1 if k else 0)
    # domed tank with vertical buttress ribs, unlike the banded big one
    rev(r, [(.25, b_), (3.3, b_), (3.35, b_ + .1), (3.55, b_ + .1), (3.6, b_ - .05), (4.4, 3.5), (4.95, 1.9), (5.1, .7), (5.1, 0)], (0, 0, 0), "plaster white steel_d corr rustm", n,
        lambda k, i: 2 if k in (1, 2, 3) else ((4 if k == 4 and i in (2, 9, 10) else (3 if i in (5, 6, 13) else 0)) if k > 3 else (3 if i % 4 == 0 else 0)))
    for i in range(n // 2):
        a = 4 * math.pi * i / n
        q = b_ + .08
        s(r, (math.cos(a) * q, .3, math.sin(a) * q), (math.cos(a) * q, 3.4, math.sin(a) * q), .16, "steel_d")
    rust_runs(r, b_, 3.3, n, 8, 7)
    c(r, .5, .35, (0, 5.2, 0), "steel_d", 8)
    tube(r, [(0, 5.35, 0), (2.4, 5.35, 0), (4.3, 4.3, 0), (4.75, 3.4, 0), (4.75, .3, 0)], .15, "yel", 8)
    ladder(r, -1.4, 4.42, .3, 3.8, "steel")
    ladder(r, 1.6, -4.4, .3, 3.8, "steel")
    rails(r, [(math.cos(q) * 1.6, math.sin(q) * 1.6) for q in (0.5, 1.5, 2.5, 3.5, 4.5, 5.5)], 4.85, "yel", .6, True, False)
    bx(r, (1.7, 1.0, .05), (.86, 2.2, 4.33), "red", rot=(0, 11, 0))
    bx(r, (1.3, .3, .06), (.87, 2.2, 4.36), "white", rot=(0, 11, 0))
    c(r, .42, .24, (-3.05, 1.0, 3.08), "steel_d", 8, rot=(90, -45, 0))


@prop(15, 15, 9, 1500, col="round")
def Cooling_Tower_B(r):
    n = 24
    g = random.Random(4)
    for i in range(n):  # leaning feet
        a, d = 2 * math.pi * i / n, 2 * math.pi * (i + (1 if i % 2 else -1) * .5) / n
        s(r, (math.cos(a) * 7.3, 0, math.sin(a) * 7.3), (math.cos(d) * 7.0, 1.2, math.sin(d) * 7.0), .3, "conc_d")
    rev(r, [(0, 7.5), (.18, 7.5), (.18, 6.9), (0, 6.9)], (0, 0, 0), "conc_d", n, closed=True)
    rows = [(1.15, 7.05), (2.9, 6.35), (4.8, 5.75), (6.6, 5.45), (8.0, 5.45), (8.75, 5.6), (9.0, 5.65), (9.0, 5.25), (8.2, 5.05), (6.4, 5.05), (1.2, 6.6)]
    tones = [[g.choice((0, 0, 0, 1, 2)) for _ in range(n)] for _ in rows]
    rev(r, rows, (0, 0, 0), "conc plaster conc_d slag red white", n,
        lambda k, i: 3 if k in (7, 8, 9, 10) else ((4 if i % 4 < 2 else 5) if k in (4, 5) else (1 if k == 6 else tones[k][i])), closed=True)
    c(r, 5.3, .1, (0, 6.0, 0), "slag", n)
    for i in range(5):  # soot runs
        a = 2 * math.pi * (i * 5 + .5) / n
        s(r, (math.cos(a) * 5.5, 7.9, math.sin(a) * 5.5), (math.cos(a) * 5.75, 4.9, math.sin(a) * 5.75), .5, "conc_d", .06)
    a = 2 * math.pi * 6.5 / n
    ladder(r, 0, 7.05, .2, 2.6, "steel_d")
    b(r, (1.6, 1.9, .5), (2.4, .95, 6.7), "steel_d", .03, rot_y=20)


def Coal_Pile(r, w, d, h, i):
    heap(r, w / 2, h, "slag asph conc_d slag asph", 11 + i, 18, 7, rough=.13, peak=1.25)
    g = random.Random(i)
    q = w / 2
    spots = [(math.cos(a) * q * .88, 0, math.sin(a) * q * .88) for a in [g.uniform(0, 6.28) for _ in range(14)]]
    lumps(r, spots, "asph slag conc_d", i, (.25, .55))
    if i == 0:   # shovel and plank
        s(r, (q * .45, h * .55, q * .35), (q * .62, h * .55 + 1.1, q * .5), .06, "earth")
        bx(r, (.35, .06, .4), (q * .44, h * .54, q * .34), "steel", rot=(30, 40, 0))
        s(r, (-q * .85, .1, q * .3), (-q * .3, h * .6, q * .15), .4, "grn_l", .07)
    else:        # end of a small belt loader stuck in the pile
        s(r, (-q * .92, .6, .2), (-q * .15, h * .92, .1), .9, "rustm", .16)
        s(r, (-q * .9, .72, .2), (-q * .16, h * .92 + .12, .1), .6, "slag", .08)
        for z in (-.35, .75):
            s(r, (-q * .7, 0, z), (-q * .62, 1.3, .2 + (z - .2) * .6), .14, "yel")


variants(Coal_Pile, "Coal_Pile", [(11, 11, 3), (13, 13, 3.4)], 700, col="round")


@prop(7, 7, 9, 1500, col="round")
def Silo(r):
    n = 16
    for i in range(8):
        a = 2 * math.pi * (i + .5) / 8
        q = 3.05
        bx(r, (.34, 3.0, .34), (math.cos(a) * q, 1.5, math.sin(a) * q), "steel_d", rot_y=-math.degrees(a))
        bx(r, (.6, .14, .6), (math.cos(a) * q, .07, math.sin(a) * q), "conc", rot_y=-math.degrees(a))
        if i % 2 == 0:
            d = 2 * math.pi * (i + 1.5) / 8
            s(r, (math.cos(a) * q, .3, math.sin(a) * q), (math.cos(d) * q, 2.8, math.sin(d) * q), .12, "rustm")
    rev(r, [(.6, .5), (.9, .5), (2.5, 3.1), (2.6, 3.4), (2.9, 3.4), (2.95, 3.3), (4.7, 3.3), (4.75, 3.4), (4.9, 3.4), (4.95, 3.3), (6.8, 3.3), (6.85, 3.45), (7.0, 3.45), (7.05, 3.3),
            (8.4, 1.0), (8.4, 0)], (0, 0, 0), "corr steel rustm steel_d rust", n,
        lambda k, i: 2 if k in (0, 1) else (3 if k in (2, 3, 4, 6, 7, 8, 10, 11, 12) else ((1 if i % 2 else 0) if k < 13 else (4 if i % 5 == 0 else 1))))
    c(r, .8, .5, (0, 8.55, 0), "steel_d", 8)
    c(r, .95, .12, (0, 8.94, 0), "yel", 8)
    rust_runs(r, 3.3, 6.8, n, 6, 7)
    for i in range(3):
        a = 2 * math.pi * (3.5 + i) / n
        q = 3.3 * math.cos(math.pi / n) + .03
        bx(r, (.05, .7, 1.25), (math.cos(a) * q, 5.7, math.sin(a) * q), ("white", "blue", "white")[i], rot_y=-math.degrees(a))
    ladder(r, -3.38, 0, .1, 7.6, "yel", "z")
    c(r, .35, .5, (0, .35, 0), "steel_d", 8)
    heap(r, 1.2, .5, "ballast earth ballast", 3, 8, 2)
    hoop(r, 3.46, .04, (0, 7.6, 0), "yel", 16, 4)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(r, (math.cos(a) * 3.4, 6.95, math.sin(a) * 3.4), (math.cos(a) * 3.46, 7.6, math.sin(a) * 3.46), .05, "yel")


@prop(10, 10, 2.6, 900, col="round")
def Slag_Heap(r):
    o = heap(r, 5.0, 2.6, "slag ballast brick_d slag conc_d", 21, 16, 6, rough=.2, peak=1.9)
    cracks(r, o, 4, 9, .11)
    g = random.Random(2)
    for i in range(9):
        a = i * .7 + g.uniform(-.2, .2)
        q = g.uniform(3.3, 4.5)
        w = g.uniform(.5, 1.0)
        b(r, (w * 1.3, w * .8, w), (math.cos(a) * q, w * .35 + (4.9 - q) * .35, math.sin(a) * q), g.choice(("slag", "ballast", "brick_d")), .05, rot_y=g.uniform(0, 90), taper=.7)
    bx(r, (.6, .1, .3), (4.75, .2, .1), "slag")


@prop(3.6, 3.6, 9, 1500, col="round")
def Column(r):
    n = 12
    rev(r, [(0, 1.8), (.35, 1.8), (.35, 1.45)], (0, 0, 0), "conc_d conc", n, lambda k, i: k)
    rev(r, [(.3, 1.35), (1.3, 1.05), (4.8, 1.05), (5.4, .8), (8.1, .8), (8.5, .55), (8.65, .2), (9.0, .2)], (0, 0, 0), "steel plaster rustm steel_d", n,
        lambda k, i: 3 if k == 0 else (2 if k == 2 else (1 if i % 4 == 0 or k > 3 else 0)))
    for y in (2.0, 2.9, 3.8, 6.2, 7.0):
        c(r, 1.12 if y < 5 else .87, .12, (0, y, 0), "steel_d", n)
    for y, q, a0 in ((4.4, 1.72, 0), (7.6, 1.5, 3)):   # ring platforms
        rev(r, [(y, .8), (y, q), (y + .08, q), (y + .08, .8)], (0, 0, 0), "steel_d corr", n, lambda k, i: 1 if k == 2 else 0, closed=True)
        ring = [(math.cos(2 * math.pi * i / 6) * (q - .05), math.sin(2 * math.pi * i / 6) * (q - .05)) for i in range(6)]
        rails(r, ring, y + .05, "yel", .8, True, False)
    ladder(r, 0, 1.3, .4, 5.2, "yel")
    ladder(r, .3, -1.05, 4.6, 8.3, "yel")
    tube(r, [(0, 8.9, 0), (-1.2, 8.9, 0), (-1.35, 8.4, 0), (-1.35, .3, 0)], .13, "rust", 8)
    tube(r, [(.95, 2.4, -.5), (1.45, 2.4, -.7), (1.45, .3, -.7)], .13, "yel", 8)
    hoop(r, .22, .035, (1.45, 1.2, -.52), "red", 8, 4, "z")


@prop(3, 3, 11, 900, col="round")
def Flare_Stack(r):
    rev(r, [(0, 1.5), (.35, 1.4), (.35, .6)], (0, 0, 0), "conc_d conc", 8, lambda k, i: k)
    rev(r, [(.3, .5), (1.4, .24), (9.2, .19), (9.3, .34), (9.9, .4)], (0, 0, 0), "steel steel_d rustm", 8, lambda k, i: 1 if k >= 2 else (2 if i == 3 else 0))
    for i in range(3):
        a = 2 * math.pi * i / 3 + .52
        ca, sa = math.cos(a), math.sin(a)
        s(r, (ca * 1.25, .3, sa * 1.25), (ca * .28, 7.4, sa * .28), .12, "steel_d")
        for y in (2.2, 4.3, 6.2):
            q = 1.25 - .97 * (y - .3) / 7.1
            s(r, (0, y - .4, 0), (ca * q, y, sa * q), .07, "steel_d")
        bx(r, (.4, .3, .4), (ca * 1.25, .4, sa * 1.25), "conc")
    for y, k in ((7.9, "red"), (8.4, "white"), (8.9, "red")):
        c(r, .23, .5, (0, y, 0), k, 8)
    # flame
    rev(r, [(9.85, .2), (10.15, .34), (10.55, .22), (11.0, 0)], (0, 0, 0), "ember", 7)
    rev(r, [(9.8, .3), (9.95, .36), (10.1, .3)], (0, 0, 0), "core", 7)
    rev(r, [(9.88, .1), (10.2, .16), (10.6, 0)], (.26, 0, .1), "ember", 5)
    ladder(r, 0, .42, .4, 7.4, "yel", step=.6, w=.3)
    tube(r, [(-.2, 1.2, 0), (-1.0, 1.2, 0), (-1.0, .3, 0)], .12, "yel")
    c(r, .1, .5, (.42, 9.2, 0), "steel", 6)


# ================================================================ factory, foundry, scrapyard, gate

def Slab_Stack(r, w, d, h, i):
    g = random.Random(12 + i)
    lay = 5
    th = (h - .16) / lay
    for x in (-.36, 0, .36):
        b(r, (.3, .16, d), (x * w, .08, 0), "earth", .02)
    cols = 2
    for q in range(cols):
        cw = w / cols
        for k in range(lay - (0 if q == i % 2 else 1)):
            key = g.choice(("rustm", "rust", "steel_d", "brick_d", "steel"))
            dx, dz = g.uniform(-.1, .1) if k else 0, g.uniform(-.1, .1) if k else 0
            b(r, (cw - .3, th - .035, d - .28), (-w / 2 + cw * (q + .5) + dx, .16 + th * (k + .5), dz), key, .05)
        y = .16 + th * (lay - (0 if q == i % 2 else 1)) - .015
        x = -w / 2 + cw * (q + .5)
        bx(r, (1.1, .02, .12), (x + .1, y, .3), "white", rot_y=25)       # chalk marks
        bx(r, (.7, .02, .12), (x + .4, y, .1), "white", rot_y=-60)
        bev.patch("p", .8, (x - .5, y - .01, -.6), m("brick_d"), r, 8, q + i * 3, .018)
    b(r, (w * .4, th * .8, .5), (w * .24 * (1 if i % 2 == 0 else -1), h - th * 1.55, -d * .18), "rust", .04, rot_y=5)
    s(r, (-w * .3, h - th * .9 - (.0), d * .5 - .2), (-w * .3, .1, d * .5 - .04), .1, "yel", .03)


variants(Slab_Stack, "Slab_Stack_Yard", [(7, 5, 1.4), (8, 4, 1.4)], 1000)


def coil(r, x, y, z, R, w, key, axis="z", n=12, seed=0, bands=True):
    g = random.Random(seed)
    q = w / 2
    rev(r, [(-q, R * .42), (-q + .03, R * .72), (-q, R), (q, R), (q - .03, R * .72), (q, R * .42)], (x, y, z), key + " slag", n,
        lambda k, i: 2 if k == 5 else (1 if (k in (0, 4) or (k == 2 and i % 5 == 0)) else 0), axis, closed=True)
    if bands:
        c(r, R + .012, .08, (x, y, z), "steel_d", n, axis)


@prop(12, 3, 1.6, 1500, name="Coil_Row_Yard_A")
def Coil_Row(r):
    keys = ["steel corr", "rustm rust", "steel steel_d", "corr steel", "rust rustm", "steel corr", "rustm brick_d"]
    for z in (-.95, .95):
        b(r, (12, .14, .3), (0, .07, z), "earth", .02)
    for i in range(7):
        x = -5.2 + i * 1.733
        w = (2.8, 2.4, 2.9, 2.6, 2.3, 2.8, 2.5)[i]
        coil(r, x, .8 if i != 4 else .72, (0, .15, 0, -.1, 0, 0, .1)[i], .8 if i != 4 else .72, w, keys[i], seed=i)
        if i < 6:
            for z in (-.95, .95):
                b(r, (.34, .2, .24), (x + .866, .22, z), "yel" if (i + (z > 0)) % 3 == 0 else "earth", .02, taper=.6)
    bx(r, (.5, .35, .02), (-5.2, .95, 1.43), "white", rot=(0, 0, 12))


@prop(1.6, 1.6, 1.5, 500)
def Coil_Single(r):
    for x in (-.5, .5):
        b(r, (.3, .24, 1.5), (x, .12, 0), "earth", .03)
    coil(r, 0, .78, 0, .72, 1.3, "steel corr", n=16)
    for z in (-.4, .4):
        c(r, .73, .07, (0, .78, z), "rust", 16, "z")
    s(r, (.55, 1.25, .5), (.8, .85, .52), .5, "steel", .03)   # loose end
    bx(r, (1.6, .1, .2), (0, .05, -.6), "earth")


@prop(4, 4, 8, 1500)
def Magnet_Crane(r):
    b(r, (4, .5, 4), (0, .25, 0), "conc_d conc conc", .08)
    for sx in (-1, 1):
        for sz in (-1, 1):
            s(r, (sx * 1.5, .5, sz * 1.5), (sx * .8, 4.2, sz * .8), .24, "yel")
        for i in range(2):
            y0, y1 = .7 + i * 1.75, .7 + (i + 1) * 1.75
            a, d = 1.5 - .19 * (y0 - .5), 1.5 - .19 * (y1 - .5)
            q = 1 if i else -1
            s(r, (-q * a, y0, sx * a), (q * d, y1, sx * d), .11, "steel_d")
            s(r, (sx * a, y0, q * a), (sx * d, y1, -q * d), .11, "steel_d")
    c(r, 1.15, .3, (0, 4.3, 0), "steel_d", 12)
    c(r, .9, .2, (0, 4.5, 0), "steel", 12)
    b(r, (2.9, .3, 2.0), (-.2, 4.72, 0), "steel_d", .04)
    b(r, (1.2, 1.5, .95), (.75, 5.6, .5), "rustm yel yel", .06)           # driver cab
    bx(r, (.05, .8, .75), (1.36, 5.75, .5), "asph")
    bx(r, (.85, .75, .05), (.8, 5.8, .99), "asph")
    b(r, (1.3, 1.25, 1.9), (-1.25, 5.4, 0), "steel_d rustm rust", .06)    # engine and counterweight
    b(r, (.45, 1.0, 2.1), (-1.8, 5.2, 0), "conc_d", .05)
    c(r, .09, .7, (-1.2, 6.3, -.6), "asph", 6)
    for z in (-.75, -.25):                                              # raised jib
        s(r, (.4, 4.9, z), (1.85, 7.9, z), .13, "yel")
        s(r, (-.2, 4.9, z), (1.5, 7.9, z), .1, "yel")
    for i in range(4):
        t = i / 4 + .1
        s(r, (.4 + 1.45 * t, 4.9 + 3 * t, -.75), (-.2 + 1.7 * (t + .12), 4.9 + 3 * (t + .12), -.25), .07, "steel_d")
    c(r, .25, .6, (1.72, 7.75, -.5), "steel_d", 8, "z")
    s(r, (-1.2, 6.0, -.5), (1.6, 7.9, -.5), .05, "asph")
    s(r, (1.9, 7.7, -.5), (1.9, 6.4, -.5), .05, "asph")
    b(r, (.2, .35, .2), (1.88, 6.3, -.5), "red", .03)
    ladder(r, 0, 1.3, .5, 4.3, "steel")
    for z in (-1.99, 1.99):
        hazard(r, -1.9, 1.9, .3, z, .3, 8)


@prop(1.6, 1.6, 3, 500, col=None)
def Magnet_Hook(r):
    """Hangs on the crane rope; Anim_Magnet pivots at the top (y 3)."""
    a = grp("Anim_Magnet", r, (0, 3, 0))
    s(a, (0, 0, 0), (0, -.8, 0), .06, "asph")
    b(a, (.4, .5, .3), (0, -.95, 0), "yel", .04)
    c(a, .17, .36, (0, -.95, 0), "steel_d", 8, "z")
    tube(a, [(0, -1.2, 0), (0, -1.4, 0)], .06, "steel")
    for i in range(3):
        q = 2 * math.pi * i / 3
        s(a, (0, -1.35, 0), (math.cos(q) * .62, -2.38, math.sin(q) * .62), .06, "steel")
        b(a, (.14, .2, .14), (math.cos(q) * .62, -2.4, math.sin(q) * .62), "steel_d", .02)
    rev(a, [(-3.0, .74), (-2.9, .8), (-2.62, .8), (-2.5, .7), (-2.42, .3), (-2.3, .25), (-2.28, 0)], (0, 0, 0), "steel_d rustm red", 16, lambda k, i: 2 if k == 1 and i % 4 < 2 else (1 if k in (2, 3) else 0))
    c(a, .5, .04, (0, -2.985, 0), "steel", 12)
    tube(a, [(.1, -2.3, 0), (.35, -1.9, .1), (.2, -1.3, .1), (.1, -.7, .05), (.03, -.1, 0)], .035, "power", 4)


def Slag_Wall(r, w, d, h, i):
    g = random.Random(7 + i)
    n = max(2, round(w / 1.85))
    cw = w / n
    for k, bh in enumerate((.95, .9, .75)):
        y = sum((.95, .9, .75)[:k])
        cnt = n if k != 1 else n - 1
        for q in range(cnt):
            x = -w / 2 + cw * (q + .5) + (cw / 2 if k == 1 else 0)
            if k == 2 and n > 3 and q % 5 == 3:
                continue  # broken crown
            (b if k == 2 or n < 4 else bx)(r, (cw - .05, bh - .03, d - (.04 if k == 0 else .2)), (x, y + bh / 2, g.uniform(-.03, .03)), g.choice(("slag conc_d ballast", "slag ballast conc_d", "conc_d conc_d conc", "slag slag brick_d")), **({"bevel": .06} if k == 2 or n < 4 else {}))
        if k == 1:
            for sx in (-1, 1):
                bx(r, (cw / 2 - .05, bh - .03, d - .2), (sx * (w / 2 - cw / 4), y + bh / 2, 0), "conc_d")
    for q in range(max(1, n // 4)):
        x = -w / 2 + (q + .5) * w / max(1, n // 4)
        for z in (-1, 1):
            s(r, (x, .05, z * (d / 2 - .06)), (x, h - .3, z * (d / 2 - .14)), .18, "rustm", .1)
    lumps(r, [(g.uniform(-.45, .45) * w, h - .78, 0) for _ in range(2 if n < 4 else 4)], "slag ballast brick_d", i, (.3, .5))


variants(Slag_Wall, "Slag_Wall", [(4, 1, 2.6), (26, 1, 2.6)], 1500)


@prop(3, 3, 2, 900)
def Slag_Pot(r):
    for sg in (-1, 1):
        b(r, (3, .22, .3), (0, .11, sg * 1.0), "steel_d", .03)
        b(r, (.3, 1.2, .5), (sg * 1.35, .75, 0), "rustm", .04)
        s(r, (sg * 1.35, .2, -.95), (sg * 1.35, 1.2, -.1), .16, "rustm")
        s(r, (sg * 1.35, .2, .95), (sg * 1.35, 1.2, .1), .16, "rustm")
        c(r, .17, .4, (sg * 1.3, 1.4, 0), "steel", 8, "x")
    rev(r, [(.3, .5), (.55, .8), (1.3, 1.12), (1.75, 1.25), (1.78, 1.36), (1.98, 1.36), (1.98, 1.16), (1.75, 1.1)], (0, 0, 0), "brick_d rustm rust slag", 14,
        lambda k, i: 2 if k in (3, 4, 5) else (3 if k > 5 else (1 if (i + k) % 4 == 0 else 0)))
    g = random.Random(5)
    n = 9
    v = [(math.cos(6.283 * i / n) * 1.1, 1.78, math.sin(6.283 * i / n) * 1.1) for i in range(n)] + \
        [(math.cos(6.283 * i / n) * .5 * g.uniform(.7, 1.3), 1.88, math.sin(6.283 * i / n) * .5 * g.uniform(.7, 1.3)) for i in range(n)] + [(0, 1.84, 0)]
    f = []
    for i in range(n):
        j = (i + 1) % n
        f += [[i, j, n + j, n + i], [n + i, n + j, 2 * n]]
    cracks(r, mesh(r, v, f, "slag conc_d", [k % 5 == 0 for k in range(2 * n)]), 3, 5, .08, .9)
    hoop(r, 1.1, .05, (0, 1.77, 0), "ember", 14, 3)     # melt line below the crust
    for a in (.6, 2.4, 4.4):  # frozen drips
        bx(r, (.16, .8, .1), (math.cos(a) * 1.3, 1.5, math.sin(a) * 1.3), "slag", rot_y=-math.degrees(a) + 90)


@prop(1.8, 1.8, 1.6, 500)
def Ladle_Small(r):
    for x in (-.55, .55):
        b(r, (.2, .16, 1.5), (x, .08, 0), "earth", .02)
    rev(r, [(.14, .52), (.95, .66), (.97, .75), (1.12, .75), (1.12, .6), (.5, .5), (.5, 0)], (0, 0, 0), "brick_d rustm steel_d slag", 12, lambda k, i: 2 if k in (1, 2, 3) else (3 if k > 3 else (1 if i % 3 == 0 else 0)))
    c(r, .56, .05, (0, .85, 0), "slag", 12)
    tube(r, [(-.82, .7, 0), (-.82, 1.25, 0), (-.45, 1.56, 0), (.45, 1.56, 0), (.82, 1.25, 0), (.82, .7, 0)], .06, "steel")
    for sx in (-1, 1):
        c(r, .13, .26, (sx * .76, .72, 0), "steel", 8, "x")
    b(r, (.3, .18, .34), (0, 1.03, .74), "steel_d", .02, rot=(-20, 0, 0))
    bx(r, (.2, .7, .03), (.2, .55, .62), "rust_l", rot=(-9, 0, 0))
    hoop(r, .24, .03, (.0, .85, -.87), "red", 8, 4, "z")


@prop(2, 1.8, 1.1, 300)
def Slag_Lump(r):
    o = bev.blob("p", (.85, .62, .85), (-.1, .42, -.05), ms("slag ballast conc_d"), r, seed=4, jit=.2, subdiv=2, squash_below=-.38)
    bev.blob("p", (.42, .34, .42), (.6, .24, .5), ms("slag brick_d ballast"), r, seed=8, jit=.2, subdiv=1, squash_below=-.2)
    bev.blob("p", (.3, .24, .32), (-.75, .16, .6), ms("slag slag conc_d"), r, seed=9, jit=.2, subdiv=1, squash_below=-.12)
    cracks(r, o, 5, 3, .05, .3)


@prop(2, 2, 4.5, 1200)
def Monument_Clock(r):
    b(r, (2, .3, 2), (0, .15, 0), "conc_d conc conc", .05)
    b(r, (1.5, .3, 1.5), (0, .45, 0), "conc_d plaster plaster", .05)
    b(r, (.95, 2.4, .95), (0, 1.8, 0), "brick_d brick brick", .05, taper=.82)
    for sx in (-1, 1):
        for sz in (-1, 1):
            s(r, (sx * .47, .6, sz * .47), (sx * .39, 3.0, sz * .39), .13, "steel_d")
    b(r, (1.15, .16, 1.15), (0, 3.05, 0), "steel_d", .03)
    b(r, (1.25, 1.15, 1.25), (0, 3.7, 0), "steel_d", .06)
    for rot, (x, z) in ((AX["z"], (0, 1)), (AX["z"], (0, -1)), (AX["x"], (1, 0)), (AX["x"], (-1, 0))):
        c(r, .5, .05, (x * .64, 3.7, z * .64), "white", 12, rot=rot)
        ux, uz = abs(z), abs(x)
        o = lambda u, v, d=.675: (x * d + ux * u, 3.7 + v, z * d + uz * u)
        s(r, o(0, 0), o(.26, .14), .05, "asph")
        s(r, o(0, 0), o(-.1, .4), .04, "red")
        for q in range(4):
            a = q * math.pi / 2
            s(r, o(math.cos(a) * .4, math.sin(a) * .4), o(math.cos(a) * .47, math.sin(a) * .47), .06, "asph")
    b(r, (1.4, .22, 1.4), (0, 4.38, 0), "steel_d rustm rustm", .04, taper=.55)
    c(r, .36, .1, (0, 1.75, .47), "rust_l", 8, "z")     # gear relief
    for i in range(4):
        bx(r, (.86, .13, .07), (0, 1.75, .475), "rust_l", rot=(0, 0, 45 * i))
    c(r, .16, .14, (0, 1.75, .5), "brick_d", 8, "z")
    bx(r, (.8, .3, .04), (0, .46, .755), "steel")
    c(r, .16, .1, (.55, .64, .55), "red", 6)
    lumps(r, [(-.8, .3, .8), (.8, .3, -.8)], "brick conc", 3, (.12, .2))


@prop(5, 2.4, 2.6, 900)
def Bus_Shelter(r):
    b(r, (5, .14, 2.4), (0, .07, 0), "conc_d conc conc", .03)
    for x in (-2.35, 0, 2.35):
        b(r, (.12, 2.3, .12), (x, 1.25, -.95), "steel_d", .02)
    for x in (-2.35, 2.35):
        b(r, (.12, 2.3, .12), (x, 1.25, .75), "steel_d", .02)
        bx(r, (.05, .75, 1.4), (x, .75, -.1), "blue")
        s(r, (x, 1.75, -.95), (x, 1.75, .75), .07, "steel_d")
    for x in (-1.17, 1.17):
        bx(r, (2.2, .75, .05), (x, .72, -.95), "blue")
        bx(r, (2.2, .07, .07), (x, 1.12, -.95), "steel_d")
    bx(r, (.8, 1.0, .05), (-1.5, 1.7, -.95), "white")
    bx(r, (.6, .45, .06), (-1.5, 1.82, -.94), "red")
    # one corrugated roof sheet has slipped
    b(r, (3.3, .1, 2.3), (-.82, 2.42, 0), "steel_d corr corr", .03, rot=(3, 0, 0))
    b(r, (1.7, .1, 2.25), (1.62, 2.36, .02), "brick_d rustm rust", .03, rot=(4, 0, -7))
    for i in range(6):
        bx(r, (.1, .05, 2.2), (-2.2 + i * .55, 2.5, 0), "steel", rot=(3, 0, 0))
    for z in (-.55, -.3):
        b(r, (3.4, .06, .2), (-.3, .58, z), "earth", .02)
    for x in (-1.6, 1.1):
        bx(r, (.1, .45, .5), (x, .34, -.42), "steel_d")
    c(r, .05, 2.4, (2.42, 1.3, 1.05), "steel", 6)
    c(r, .3, .06, (2.18, 2.3, 1.08), "yel", 10, "z")
    c(r, .18, .08, (2.18, 2.3, 1.08), "asph", 8, "z")
    c(r, .2, .6, (1.75, .44, -.55), "grn", 8, r2=.24)
    lumps(r, [(.6, .14, .5), (1.0, .14, .2), (-1.2, .14, .7)], "white plaster rust", 5, (.1, .18))


def bike(r, x, z, key, yaw=0, y=.14):
    p = grp("t", r, (x, y, z), yaw)
    for q in (-.5, .5):
        hoop(p, .3, .025, (0, .32, q), "asph", 8, 3, "x")
    for a, d in (((0, .32, -.5), (0, .68, -.12)), ((0, .68, -.12), (0, .72, .35)), ((0, .32, .5), (0, .92, .33)), ((0, .3, -.05), (0, .7, .34)), ((0, .3, -.05), (0, .85, -.17))):
        s(p, a, d, .04, key)
    s(p, (-.24, .93, .32), (.24, .93, .32), .035, "steel")
    bx(p, (.12, .05, .24), (0, .87, -.18), "asph")


@prop(7, 2, 2.2, 1200)
def Bike_Shed(r):
    b(r, (7, .14, 2), (0, .07, 0), "conc_d conc conc", .03)
    prof = [(-.95, 1.85), (-.5, 2.1), (.1, 2.17), (.6, 2.05), (.98, 1.8), (.96, 1.74), (.58, 1.97), (.1, 2.09), (-.5, 2.02), (-.93, 1.78)]
    for i, (x, k) in enumerate(((-2.3, "corr"), (0, "steel"), (2.3, "rustm"))):
        bev.prism("p", prof, 1.13, (x, 0, 0), ms(k), r)
        for q in (-.55, .55):
            for (za, ya), (zb, yb) in zip(prof[:4], prof[1:5]):
                s(r, (x + q, ya + .02, za), (x + q, yb + .02, zb), .07, "steel_d")
    for x in (-3.4, -1.15, 1.15, 3.4):
        s(r, (x, .1, -.8), (x, 1.9, -.8), .1, "steel_d")
        s(r, (x, 1.3, -.8), (x, 2.0, .3), .07, "steel_d")
    bx(r, (6.8, .5, .05), (0, .6, -.88), "blue")
    s(r, (-3.2, .25, .25), (3.2, .25, .25), .06, "steel")
    for i in range(8):
        x = -2.9 + i * .83
        tube(r, [(x, .14, .45), (x, .6, .4), (x, .6, .1), (x, .14, .05)], .025, "steel", 3)
    bike(r, -2.3, .1, "red", 4)
    bike(r, .3, .1, "yel", -5)
    p = grp("t", r, (2.35, .2, .35), 40, None)
    hoop(p, .3, .03, (0, .03, 0), "asph", 8, 3)       # lonely wheel
    bx(r, (.8, .4, .03), (2.0, 1.35, -.86), "white")


@prop(4, 2.5, 2.8, 900)
def Weighbridge_Hut(r):
    b(r, (4, .2, 2.5), (0, .1, 0), "conc_d conc conc", .04)
    b(r, (3.3, 2.1, 1.9), (0, 1.25, -.1), "brick_d plaster plaster", .04)
    for x in (-1.64, 1.64):
        for z in (-1.04, .84):
            bx(r, (.16, 2.1, .16), (x, 1.25, z), "steel_d")
    b(r, (3.8, .16, 2.4), (0, 2.38, 0), "steel_d corr corr", .04, rot=(4, 0, 0))
    for i in range(7):
        bx(r, (.06, .05, 2.36), (-1.7 + i * .567, 2.48, 0), "steel_d", rot=(4, 0, 0))
    bx(r, (.5, .04, 2.3), (.85, 2.47, 0), "rustm", rot=(4, 0, 0))
    b(r, (1.9, .8, .1), (-.5, 1.65, .86), "steel_d", .02)
    for x in (-.95, -.05):
        bx(r, (.82, .66, .12), (x, 1.65, .87), "asph")
    b(r, (2.1, .08, .4), (-.5, 1.18, 1.02), "steel", .02)
    bx(r, (.75, 1.7, .08), (1.1, 1.05, .86), "blue")
    bx(r, (.08, .08, .1), (.83, 1.05, .92), "steel")
    bx(r, (.4, .3, .1), (1.1, 1.65, .87), "asph")
    b(r, (1.5, .42, .14), (-.5, 2.7, .75), "asph", .03)    # weight display
    for i in range(3):
        bx(r, (.2, .24, .04), (-.85 + i * .34, 2.7, .84), "lamp")
    c(r, .1, .5, (1.3, 2.6, -.6), "rustm", 6)
    bx(r, (.05, .7, .8), (-1.67, 1.6, -.1), "asph")
    for x, h in ((-.7, .5), (.4, .7), (-1.4, .35)):
        bx(r, (.4, h, .03), (x, .2 + h / 2, .87), "brick")
    hazard(r, -1.9, 1.9, .12, 1.24, .14, 8)
    b(r, (.5, .5, .4), (-1.6, .45, 1.0), "rustm", .03)


# ================================================================ scatter

def barrel(r, x, y, z, key, lid="steel_d", h=.9, rad=.3, rot=None, n=8):
    p = grp("t", r, (x, y, z), 0, rot)
    rev(p, [(0, rad), (h * .32, rad * .97), (h * .35, rad * 1.07), (h * .65, rad * .97), (h * .68, rad * 1.07), (h, rad)], (0, 0, 0), key + " " + lid, n, lambda k, i: 0)
    c(p, rad * .86, .03, (0, h + .005, 0), lid, n)
    return p


@prop(1.6, 1.6, 1.2, 500)
def Barrel_Group(r):
    b(r, (1.55, .06, 1.55), (0, .11, 0), "earth", 0)
    for z in (-.6, .6):
        bx(r, (1.55, .08, .14), (0, .04, z), "ballast")
    barrel(r, -.42, .14, -.4, "blue")
    barrel(r, .35, .14, -.42, "rustm", "rust")
    barrel(r, -.36, .14, .36, "yel", "asph", h=1.02)
    barrel(r, .34, .44, .1, "rust", "steel_d", h=.8, rot=(90, 0, 0), rad=.29)


@prop(2.4, .7, 1.1, 300)
def Barrier_Jersey(r):
    prof = [(-.35, 0), (.35, 0), (.35, .12), (.18, .42), (.11, 1.1), (-.11, 1.1), (-.18, .42), (-.35, .12)]
    bev.prism("p", prof, 1.2, (0, 0, 0), ms("conc plaster"), r, bevel=.03, tone=lambda f: 1 if f.normal.y > .8 else 0)
    for z in (-1, 1):
        for i in range(4):
            bx(r, (.36, .3, .02), (-.85 + i * .57, .8, z * .152), "red" if i % 2 == 0 else "white", rot=(-5.5 * z, 0, 0))
    b(r, (.45, .2, .3), (1.0, 1.0, 0), "conc_d", .05, rot_y=10)
    for x in (-.6, .6):
        hoop(r, .07, .02, (x, 1.06, 0), "rust", 6, 3, "x")


@prop(2.6, 1.6, 1.4, 500)
def Bin_Container(r):
    v = []
    for x, y, z in ((.95, .12, .7), (1.24, .75, .74), (1.24, 1.15, .74), (1.12, 1.15, .62), (.95, .5, .6)):
        v += [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)]
    f = [[0, 1, 2, 3]] + [[k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i] for k in range(4) for i in range(4)] + [[16, 17, 18, 19]]
    mesh(r, v, f, "grn rustm slag", [0] * 9 + [1] * 4 + [2] * 5)
    for z in (-1, 1):
        for x in (-.8, 0, .8):
            bx(r, (.1, .95, .08), (x, .66, z * .74), "steel_d")
        b(r, (2.6, .1, .1), (0, 1.14, z * .75), "steel_d", .02)
        for x in (-.8, .8):
            c(r, .1, .1, (x, .1, z * .55), "asph", 8, "z")
    for x in (-1, 1):
        b(r, (.1, .1, 1.5), (x * 1.22, 1.14, 0), "steel_d", .02)
    heap(r, .85, .5, "rustm steel_d ballast plaster", 6, 8, 2, (0, .8, 0), 1.2, .7)
    s(r, (-.7, .9, .1), (.2, 1.4, -.2), .12, "rust")
    bx(r, (.6, .5, .05), (.6, 1.1, .1), "blue", rot=(50, 20, 0))
    bx(r, (.45, .4, .02), (.4, .8, .755), "rust")


@prop(1.4, 1, 1.8, 500)
def Cage_Trolley(r):
    b(r, (1.36, .1, .96), (0, .25, 0), "steel_d", .02)
    for x in (-.55, .55):
        for z in (-.38, .38):
            c(r, .11, .08, (x, .11, z), "asph", 6, "z")
    for x in (-.66, .66):
        for z in (-.46, .46):
            bx(r, (.05, 1.5, .05), (x, 1.03, z), "steel")
    for y in (.75, 1.25, 1.77):
        for z in ((-.46,) if y < 1.7 else (-.46, .46)):
            s(r, (-.66, y, z), (.66, y, z), .035, "steel")
        for x in (-.66, .66):
            s(r, (x, y, -.46), (x, y, .46), .035, "steel")
    for i in range(2):
        s(r, (-.22 + i * .44, .3, -.46), (-.22 + i * .44, 1.77, -.46), .02, "steel")
    for i in range(3):
        for x in (-.66, .66):
            s(r, (x, .3, -.23 + i * .23), (x, 1.77, -.23 + i * .23), .02, "steel")
    b(r, (.7, .45, .7), (-.24, .53, 0), "earth", .02)
    b(r, (.45, .6, .6), (.38, .6, 0), "blue", .02)
    b(r, (.6, .35, .5), (-.2, .94, .02), "rustm", .02, rot_y=14)
    bx(r, (.4, .3, .02), (0, 1.5, .47), "yel")


@prop(1.6, 1.6, 1.4, 500)
def Car_Cube(r):
    g = random.Random(3)
    b(r, (1.42, 1.22, 1.42), (0, .68, 0), "brick_d rustm rust", .07)
    for k in range(4):     # squeezed sheet layers
        y = .2 + k * .32
        b(r, (1.52 + g.uniform(-.04, .06), .2, 1.52 + g.uniform(-.04, .06)), (g.uniform(-.02, .02), y, 0), ("blue", "rust", "corr", "red")[k], .05, rot_y=g.uniform(-3, 3))
    for i in range(7):
        a = g.uniform(-.55, .55)
        z = g.choice((-1, 1))
        b(r, (g.uniform(.25, .5), g.uniform(.12, .3), .1), (a, g.uniform(.25, 1.2), z * .76), g.choice("steel asph white rust_l steel_d".split()), .02, rot=(0, 0, g.uniform(-30, 30)))
    c(r, .27, .14, (.3, 1.32, .15), "slag", 8, rot=(12, 0, 10))
    b(r, (.7, .1, .4), (-.35, 1.33, -.3), "blue", .02, rot_y=24)
    c(r, .2, .12, (-.76, .75, .2), "steel", 7, "x")


@prop(4.2, 2, 1.4, 900)
def Car_Rust(r):
    bev.prism("p", [(-.86, .28), (.86, .28), (.9, .55), (.84, .84), (-.84, .84), (-.9, .55)], 2.05, (0, 0, 0), ms("brick_d rustm rust"), r, bevel=.05, tone=tone3)
    # cabin with empty windows
    v = [(-1.35, .82, -.78), (.85, .82, -.78), (.85, .82, .78), (-1.35, .82, .78), (-.95, 1.33, -.62), (.2, 1.33, -.62), (.2, 1.33, .62), (-.95, 1.33, .62)]
    mesh(r, v, [[0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "asph")
    b(r, (1.25, .08, 1.32), (-.37, 1.35, 0), "rustm", .02)
    for z in (-1, 1):
        for a, d in (((-1.35, .82, .78), (-.95, 1.33, .63)), ((.85, .82, .78), (.2, 1.33, .63)), ((-.35, .82, .78), (-.35, 1.33, .64))):
            s(r, (a[0], a[1], a[2] * z), (d[0], d[1], d[2] * z), .08, "rust")
        for x in (-1.3, 1.32):
            c(r, .4, .06, (x, .36, z * .89), "slag", 10, "z")
        c(r, .2, .1, (-1.3, .22, z * .92), "steel_d", 8, "z")
        bx(r, (.9, .3, .02), (.1, .58, z * .915), "blue")
    c(r, .31, .22, (1.32, .31, .86), "asph", 10, "z")
    b(r, (.3, .22, .3), (1.32, .11, -.75), "conc", .03)
    b(r, (.3, .2, .3), (-1.3, .1, .75), "conc", .03)
    b(r, (.12, .16, 1.9), (2.03, .42, 0), "steel_d", .03, rot_y=4)
    b(r, (.12, .16, 1.8), (-2.03, .45, 0), "steel_d", .03)
    bx(r, (.95, .03, 1.25), (1.4, .85, 0), "slag")             # open engine bay
    b(r, (.5, .2, .5), (1.4, .92, .1), "steel", .03)
    b(r, (.06, .9, 1.4), (.92, 1.05, 0), "rustm", .02, rot=(0, 0, 28))
    for z in (-.62, .62):
        c(r, .12, .05, (2.07, .66, z), "plaster", 8, "x")
    bx(r, (.6, .02, .5), (-1.6, .855, .3), "rust_l", rot_y=20)


@prop(.8, .8, .6, 300)
def Chair_Tipped(r):
    p = grp("t", r, (0, .3, 0), 0, (0, 48, 90))   # lies on its side
    b(p, (.5, .06, .44), (0, 0, 0), "blue", 0)
    b(p, (.48, .24, .05), (0, .42, -.24), "blue", 0, rot=(-8, 0, 0))
    b(p, (.3, .02, .2), (.05, .035, .02), "rust", 0, rot_y=20)
    for x in (-.21, .21):
        s(p, (x, 0, -.2), (x, .54, -.26), .04, "steel")
        for z in (-.18, .19):
            s(p, (x, 0, z), (x * 1.12, -.42, z * 1.15), .04, "steel")
        s(p, (x * 1.08, -.28, -.2), (x * 1.08, -.28, .2), .03, "steel")
    bev.settle(p)


@prop(2, 2, 1.8, 500, name="Crate_Stack_Yard_A")
def Crate_Stack(r):
    def crate(x, y, z, w, h, d, key, yaw=0):
        p = grp("t", r, (x, y, z), yaw)
        bx(p, (w - .08, h - .06, d - .08), (0, h / 2, 0), key)
        for sx in (-1, 1):
            for sz in (-1, 1):
                bx(p, (.1, h, .1), (sx * (w / 2 - .05), h / 2, sz * (d / 2 - .05)), "ballast")
        for sz in (-1, 1):
            bx(p, (w, .1, .05), (0, h - .05, sz * (d / 2 - .02)), "ballast")
            s(p, (-w / 2 + .1, .08, sz * (d / 2 - .02)), (w / 2 - .1, h - .1, sz * (d / 2 - .02)), .09, "ballast", .04)
    crate(-.48, 0, -.45, 1.0, .9, 1.05, "earth")
    crate(.52, 0, -.42, .92, .9, 1.1, "grn_l")
    crate(-.4, 0, .56, 1.1, .75, .82, "grn")
    crate(-.12, .9, -.42, 1.1, .88, .95, "earth", 7)
    b(r, (.55, .4, .5), (.62, .2, .6), "rustm", .02, rot_y=20)
    bx(r, (.4, .3, .03), (-.4, .4, .985), "white")


@prop(1.4, 1, 1, 500)
def Engine_Block(r):
    for z in (-.38, .38):
        b(r, (1.38, .12, .16), (0, .06, z), "earth", .02)
    b(r, (.95, .45, .5), (0, .36, 0), "steel_d", .04)
    for sg in (-1, 1):
        b(r, (.9, .3, .24), (0, .68, sg * .22), "steel", .03, rot=(sg * 28, 0, 0))
        for i in range(4):
            tube(r, [(-.33 + i * .22, .66, sg * .34), (-.33 + i * .22, .6, sg * .44), (-.33 + i * .22, .42, sg * .44)], .04, "rust", 4)
    c(r, .16, .2, (0, .9, 0), "steel_d", 10)
    b(r, (.4, .08, .22), (0, .82, 0), "red", .02)
    for x, y, q in ((-.55, .4, .2), (-.55, .72, .11)):
        c(r, q, .1, (x, y, 0), "asph", 10, "x")
    c(r, .24, .3, (.6, .4, 0), "corr", 8, "x")
    bx(r, (.5, .02, .3), (.4, .13, .3), "asph")


@prop(2.6, 1.3, 2.2, 1200)
def Forklift(r):
    b(r, (1.35, .6, 1.05), (-.45, .62, 0), "rustm yel yel", .07)
    b(r, (.4, .75, 1.1), (-1.08, .72, 0), "steel_d", .1)           # counterweight
    for x, q in ((.15, .3), (-.8, .24)):
        for z in (-.5, .5):
            wheel(r, x, q, z, q, .24, n=10)
    b(r, (.55, .12, .5), (-.55, .98, 0), "asph", .03)
    b(r, (.12, .5, .48), (-.82, 1.22, 0), "asph", .03, rot=(0, 0, 8))
    s(r, (.05, .9, 0), (-.18, 1.25, 0), .05, "asph")
    hoop(r, .16, .025, (-.2, 1.27, 0), "asph", 8, 3)
    for z in (-.45, .45):
        s(r, (.2, .85, z), (-.1, 2.1, z), .07, "steel_d")
        s(r, (-1.0, 1.05, z), (-.85, 2.1, z), .07, "steel_d")
    for i in range(5):
        bx(r, (.07, .06, 1.0), (-.12 - i * .185, 2.13, 0), "steel_d")
    for z in (-.49, .49):
        bx(r, (.95, .07, .07), (-.48, 2.13, z), "steel_d")
    for z in (-.3, .3):
        b(r, (.12, 2.0, .1), (.5, 1.1, z), "steel_d", .02)
        b(r, (.85, .06, .13), (.9, .16, z * .8), "steel", .02)
        bx(r, (.06, .55, .13), (.6, .42, z * .8), "steel")
    for y in (.4, .68, 2.05):
        bx(r, (.07, .1, .85 if y < 1 else .6), (.56 if y < 1 else .5, y, 0), "steel_d")
    c(r, .04, 1.5, (.5, 1.1, 0), "steel", 6)
    bx(r, (.5, .3, .02), (-.35, .62, .53), "rust")
    c(r, .07, .12, (-.9, 2.18, .3), "ember", 6)


@prop(2, 1.2, 1.8, 500)
def Gas_Bottle_Cage(r):
    b(r, (2, .1, 1.2), (0, .05, 0), "steel_d", .02)
    for i in range(5):
        for z in (-.25, .22):
            if (i, z) in ((3, .22), (1, -.25)):  # two bottles are gone
                continue
            k = ("red", "steel", "blue", "grn", "red")[(i + (z > 0) * 2) % 5]
            rev(r, [(.1, .16), (1.12, .16), (1.3, .07), (1.42, .07)], (-.72 + i * .36, 0, z), k + " white", 6, lambda q, j: 1 if q == 1 else 0)
    for x in (-.96, .96):
        for z in (-.56, .56):
            bx(r, (.06, 1.7, .06), (x, .92, z), "yel")
    for y in (.95, 1.76):
        for z in (-.56, .56):
            s(r, (-.96, y, z), (.96, y, z), .04, "yel")
        for x in (-.96, .96):
            s(r, (x, y, -.56), (x, y, .56), .04, "yel")


@prop(1.8, 1.2, .9, 500)
def Ingot_Stack(r):
    for x in (-.6, .6):
        b(r, (.18, .1, 1.18), (x, .05, 0), "earth", .02)
    keys = ("steel", "corr", "steel_d", "rust", "steel")
    q = 0
    for k in range(4):
        n = 5 - (k == 3) * 2
        for i in range(n):
            key = keys[q % 5]
            q += 1
            if k % 2 == 0:
                b(r, (1.7, .18, .2), (0, .2 + k * .195, -.46 + i * .23), key, 0, taper=.88)
            else:
                b(r, (.3, .18, 1.12), (-.7 + i * (.35 if n == 5 else .5), .2 + k * .195, 0), key, 0, taper=.86)
    bx(r, (1.75, .02, .1), (0, .82, 0), "asph", rot_y=4)
    b(r, (.95, .16, .2), (.2, .83, .12), "rust_l", .02, rot_y=24, taper=.86)


@prop(1.6, 1.2, 1.4, 500)
def Insulator_Stack(r):
    for z in (-.42, .42):
        bx(r, (1.58, .1, .16), (0, .05, z), "earth")
    for x in (-.55, 0, .55):
        bx(r, (.48, .05, 1.15), (x, .125, 0), "ballast")
    for x, z, h, k in ((-.5, -.28, 1.2, "brick_d brick"), (.02, -.28, .95, "steel_d white"), (.5, -.28, 1.2, "brick_d brick"), (-.45, .28, 1.0, "steel_d white")):
        insulator(r, x, .15, z, h, .24, k, 6, 3)
    p = grp("t", r, (.35, .37, -.02), 0, (90, 0, 0))
    insulator(p, 0, 0, 0, .55, .22, "steel_d white", 6, 2)


@prop(1, .6, 2, 400)
def Locker_Pair(r):
    for x in (-.25, .25):
        b(r, (.48, 1.9, .54), (x, .97, -.02), "steel_d corr corr" if x < 0 else "steel_d blue blue", .02)
        bx(r, (.4, .1, .5), (x, .05, -.02), "asph")
    bx(r, (.4, 1.72, .02), (-.25, 1.02, .245), "asph")          # open locker, door swung out
    b(r, (.03, 1.72, .3), (-.485, 1.02, .16), "corr", .01, rot_y=0)
    bx(r, (.4, .03, .02), (-.25, 1.55, .26), "steel")
    b(r, (.3, .5, .03), (-.27, 1.25, .26), "red", .01)            # forgotten jacket
    b(r, (.41, 1.72, .03), (.25, 1.02, .262), "steel_d blue blue", .01)
    for y in (1.6, 1.66, 1.72):
        bx(r, (.24, .025, .02), (.25, y, .285), "asph")
    bx(r, (.04, .16, .04), (.12, 1.05, .285), "steel")
    bx(r, (.2, .35, .02), (.32, .4, .282), "rust")
    b(r, (.4, .1, .35), (.2, 1.96, -.05), "earth", .02, rot_y=8)


@prop(2, 1.6, 1.4, 500)
def Mold_Stack_S(r):
    for z in (-.5, .5):
        b(r, (2, .1, .2), (0, .05, z), "earth", .02)

    def mold(x, y, z, w, d, k, yaw=0):
        p = grp("t", r, (x, y, z), yaw)
        h, t = .4, .12
        for sg in (-1, 1):
            b(p, (w, h, t), (0, h / 2, sg * (d - t) / 2), k, .02)
            b(p, (t, h, d - 2 * t), (sg * (w - t) / 2, h / 2, 0), k, .02)
            bx(p, (.1, .12, .2), (sg * (w / 2 + .02), h * .6, 0), "steel_d")
        bx(p, (w - 2 * t, h * .6, d - 2 * t), (0, h * .3, 0), "slag")
    mold(-.48, .1, 0, .9, 1.5, "rustm")
    mold(.5, .1, 0, .9, 1.5, "brick_d")
    mold(-.42, .5, -.05, .9, 1.4, "rust", 4)
    mold(.42, .5, .1, .85, 1.2, "steel_d", -6)
    mold(-.35, .92, 0, .85, 1.25, "rustm", 9)


@prop(1.4, 1.2, 1.3, 500)
def Pallet_Stack(r):
    g = random.Random(4)
    for k in range(5):
        top = k == 4
        p = grp("t", r, (g.uniform(-.02, .02), k * .255, 0), g.uniform(-3, 3) if not top else 9)
        for z in (-.45, 0, .45):
            bx(p, (1.24, .15, .12), (0, .075, z), "ballast")
        for i in range(5):
            if top and i == 3:
                continue
            bx(p, (.2, .05, 1.05), (-.52 + i * .26, .175, 0), ("earth", "grn_l", "ballast")[k % 3])
    s(r, (.5, .0, .55), (.35, 1.2, .5), .16, "grn_l", .04)


@prop(1.6, 1.2, 1, 500)
def Parts_Bin(r):
    for x in (-.65, .65):
        for z in (-.45, .45):
            b(r, (.14, .14, .14), (x, .07, z), "steel_d", .01)
            bx(r, (.09, .82, .09), (x * 1.16, .56, z * 1.18), "yel")
    b(r, (1.5, .06, 1.1), (0, .17, 0), "steel_d", .01)
    for z in (-.55, .55):
        b(r, (1.45, .55, .05), (0, .5, z), "blue", .01)
    for x in (-.75, .75):
        b(r, (.05, .55, 1.06), (x, .5, 0), "blue", .01)
    heap(r, .68, .5, "steel rustm steel_d", 9, 8, 2, (0, .42, 0), 1, .75)
    for x, z, k in ((-.3, .1, "steel"), (.3, -.15, "rust"), (.15, .25, "steel_d")):
        c(r, .17, .1, (x, .86, z), k, 8, rot=(20 + x * 60, 0, 30))
        c(r, .07, .12, (x, .87, z), "slag", 6, rot=(20 + x * 60, 0, 30))
    bx(r, (.4, .25, .02), (.3, .52, .585), "white")


@prop(2.4, 2.4, 1.6, 500)
def Pipe_Elbow(r):
    R = .5
    y = .72
    pts = [(-1.15, y, .55)] + [(-.35 + math.sin(a) * .95, y, -.4 + math.cos(a) * .95) for a in (0, .4, .8, 1.2, 1.57)] + [(.6, y, -1.15)]
    tube(r, pts, R, "rustm", 10)
    for p, ax in (((-1.12, y, .55), "x"), ((.6, y, -1.12), "z")):
        c(r, R + .14, .1, p, "steel_d", 12, ax)
        c(r, R - .06, .115, p, "slag", 10, ax)
    c(r, .56, .1, (.25, y, .2), "steel", 12, rot=(90, 45, 0))
    b(r, (.3, .3, .9), (-.75, .15, .55), "earth", .03)
    b(r, (.9, .3, .3), (.6, .15, -.75), "earth", .03)
    # stub on top with blind flange
    c(r, .2, .4, (.3, 1.32, .25), "rust", 6)
    c(r, .3, .08, (.3, 1.55, .25), "steel", 6)
    c(r, .15, 1.0, (.85, .16, .8), "steel", 6, rot=(0, 40, 90))
    bx(r, (.35, .25, .3), (1.05, .13, 1.05), "steel_d")


@prop(4, 1.4, 1.6, 500)
def Pipe_Rack_S(r):
    for x in (-1.4, 1.4):
        b(r, (.16, .12, 1.4), (x, .06, 0), "steel_d", .02)
        for z in (-.62, .62):
            bx(r, (.12, 1.5, .12), (x, .8, z), "yel")
        for y in (.55, 1.05):
            bx(r, (.1, .1, 1.3), (x, y, 0), "steel_d")
    keys = "rustm steel rust corr yel".split()
    g = random.Random(5)
    for y, qs in ((.12, (-.42, -.12, .2)), (.6, (-.38, 0, .36)), (1.1, (-.4, -.15, .12, .4))):
        for i, z in enumerate(qs):
            rad = {.12: .14, .6: .18, 1.1: .11}[y]
            L = g.uniform(3.4, 3.95)
            x = g.uniform(-1, 1) * (3.95 - L) / 2
            c(r, rad, L, (x, y + rad, z), g.choice(keys), 6, "x")
            c(r, rad * .7, L + .02, (x, y + rad, z), "slag", 6, "x")


@prop(2, 1.2, .9, 400)
def Planter_Dead(r):
    v = []
    for x, y, z in ((.85, 0, .48), (1.0, .5, .6), (.88, .5, .48), (.86, .4, .46)):
        v += [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)]
    f = [[0, 1, 2, 3]] + [[k * 4 + i, k * 4 + (i + 1) % 4, k * 4 + 4 + (i + 1) % 4, k * 4 + 4 + i] for k in range(3) for i in range(4)] + [[12, 13, 14, 15]]
    mesh(r, v, f, "conc plaster earth", [0] * 5 + [1] * 4 + [2] * 5)
    g = random.Random(8)
    for x in (-.55, -.05, .5):
        for q in range(5):
            a = g.uniform(0, 6.28)
            t = (x + math.cos(a) * .22, g.uniform(.62, .9), math.sin(a) * .25)
            s(r, (x, .4, 0), t, .035, "earth")
            if q < 3:
                bx(r, (.16, .05, .12), (t[0], t[1] - .03, t[2]), g.choice(("grn", "grn_l")), rot=(g.uniform(-40, 40), g.uniform(0, 90), 20))
    s(r, (.3, .42, .2), (.75, .47, -.1), .05, "earth")
    bx(r, (.12, .1, .5), (.7, .5, .3), "conc_d", rot_y=30)
    c(r, .05, .2, (-.75, .49, .3), "grn", 6, rot=(80, 30, 0))
    bx(r, (.7, .25, .02), (-.1, .25, .545), "grn_l", rot=(-14, 0, 0))


@prop(3, 2.6, 1.6, 500)
def Scrap_Heap(r):
    heap(r, 1.35, 1.1, "rustm brick_d steel_d rust", 14, 10, 4, sx=1.08, sz=.94, rough=.2)
    g = random.Random(17)
    for i in range(11):
        a = i * .6
        q = g.uniform(.4, 1.0)
        y = 1.05 * (1 - q / 1.4) + .1
        b(r, (g.uniform(.4, .8), .06, g.uniform(.3, .55)), (math.cos(a) * q, y, math.sin(a) * q), g.choice("blue corr steel rust_l red plaster".split()), .01,
          rot=(g.uniform(-45, 45), g.uniform(0, 180), g.uniform(-35, 35)))
    s(r, (-1.1, .2, .5), (.3, 1.55, -.1), .14, "rust")
    s(r, (1.2, .15, .6), (-.1, 1.25, -.3), .1, "steel", .16)
    tube(r, [(.2, .8, .3), (.6, 1.3, .3), (1.0, 1.1, .1), (1.2, .5, 0)], .06, "yel")
    c(r, .32, .2, (.85, .55, .75), "slag", 9, rot=(40, 20, 0))
    c(r, .16, .22, (.85, .55, .75), "steel", 6, rot=(40, 20, 0))
    c(r, .28, .7, (-.75, .6, -.5), "blue", 8, rot=(60, 30, 0))
    bev.box("p", (.5, .5, .06), (-.6, .8, .65), m("white"), r, bevel=.01, rot=(35, 10, 12))


def tire(r, x, y, z, rot=(0, 0, 0), R=.36, w=.22, count=1, n=7):
    """One tyre, or a stack of count tyres as a single shell."""
    p = grp("t", r, (x, y, z), 0, rot)
    prof = [(-w / 2, R * .6)]
    for k in range(count):
        prof += [(w * (k - .5), R * .86), (w * k, R)]
    top = w * (count - .5)
    prof += [(top, R * .86), (top, R * .6)]
    rev(p, prof, (0, 0, 0), "slag asph", n, lambda k, i: 1 if k == len(prof) - 2 or k == 0 or i % 3 == 0 and k % 2 else 0, closed=True)


@prop(2.2, 2.2, 1.2, 500)
def Tire_Pile(r):
    for x, z, q, a in ((-.65, -.6, 3, 0), (.35, -.62, 5, 20), (-.62, .45, 2, 35)):
        tire(r, x, .12, z, (0, a, 0), .42, .235, q)
    tire(r, .62, .33, .32, (62, 30, 0), .42)
    tire(r, .2, .12, .72, (0, 10, 0), .4)


@prop(1.2, .7, 1.1, 500)
def Tool_Trolley(r):
    for x in (-.45, .45):
        for z in (-.26, .26):
            c(r, .08, .06, (x, .08, z), "asph", 8, "z")
    b(r, (1.05, .7, .62), (-.03, .52, 0), "brick_d red red", .03)
    for i, (y, h) in enumerate(((.3, .2), (.5, .16), (.68, .14), (.82, .1))):
        dz = .1 if i == 2 else 0
        b(r, (.92, h - .02, .05 + dz * 2), (-.03, y, .31 + dz / 2), "red" if i != 2 else "steel_d", .01)
        bx(r, (.5, .03, .03), (-.03, y + .02, .345 + dz), "steel")
    b(r, (1.1, .05, .68), (-.03, .9, 0), "steel_d", .01)
    tube(r, [(.52, .7, -.24), (.6, .95, -.24), (.6, .95, .24), (.52, .7, .24)], .025, "steel", 5)
    s(r, (-.4, .94, .1), (-.05, .95, -.1), .05, "steel")
    c(r, .07, .16, (.25, 1.01, .05), "yel", 7)
    b(r, (.26, .16, .16), (-.25, 1.0, -.15), "blue", .02)
    c(r, .03, .3, (.05, .95, .22), "rust_l", 6, "x")


@prop(2.4, 1.2, 1.6, 500)
def Valve_Station(r):
    b(r, (2.4, .12, 1.2), (0, .06, 0), "conc_d conc conc", .03)
    tube(r, [(-1.05, .1, -.22), (-1.05, .62, -.22), (1.05, .62, -.22), (1.05, .1, -.22)], .15, "steel", 6)
    tube(r, [(-.9, .1, .32), (-.9, .4, .32), (.9, .4, .32), (.9, .1, .32)], .1, "yel", 4)
    for x in (-.5, .5):
        for q in (-.18, .18):
            bx(r, (.07, .42, .42), (x + q, .62, -.22), "steel_d")
        b(r, (.28, .34, .34), (x, .62, -.22), "rustm", .04)
        bx(r, (.07, .6, .07), (x, 1.05, -.22), "steel")
        hoop(r, .3, .04, (x, 1.33, -.22), "red", 8, 4)
        s(r, (x - .28, 1.33, -.22), (x + .28, 1.33, -.22), .04, "red")
        s(r, (x, 1.33, -.5), (x, 1.33, .06), .04, "red")
    bx(r, (.08, 1.1, .08), (0, .65, -.5), "steel_d")
    bx(r, (.6, .42, .08), (0, 1.38, -.5), "steel_d")
    for x in (-.14, .14):
        c(r, .1, .04, (x, 1.4, -.45), "white", 5, "z")
    bx(r, (.06, .06, .04), (0, 1.22, -.45), "gas")
    stain(r, .35, .12, .1, .3)


@prop(1.6, 1.6, 1.2, 500)
def Vent_Cap(r):
    b(r, (1.6, .24, 1.6), (0, .12, 0), "conc_d conc conc", .04)
    rev(r, [(.2, .55), (.62, .55), (.62, 0)], (0, 0, 0), "steel_d slag", 10, lambda k, i: 1 if i % 2 else 0)
    for i in range(5):
        a = 2 * math.pi * i / 5
        bx(r, (.07, .55, .07), (math.cos(a) * .58, .5, math.sin(a) * .58), "steel")
    rev(r, [(.72, .78), (.8, .78), (1.06, .4), (1.14, .16), (1.2, 0)], (0, 0, 0), "corr steel rust", 10, lambda k, i: 2 if i in (2, 3) and k else (1 if k else 0))
    hazard(r, -.75, .75, .14, .8, .12, 6, .02)
    bx(r, (.3, .02, .25), (-.55, .25, .6), "rust")


@prop(2, 1.4, 1.7, 500)
def Washing_Machines(r):
    def wm(x, y, z, yaw, k, rot=None):
        p = grp("t", r, (x, y, z), yaw, rot)
        b(p, (.62, .84, .6), (0, .42, 0), k, 0)
        c(p, .2, .04, (0, .4, .31), "steel", 8, "z")
        c(p, .14, .05, (0, .4, .32), "asph", 8, "z")
        bx(p, (.58, .13, .02), (0, .76, .305), "steel_d")
        c(p, .04, .05, (.2, .76, .32), "red", 6, "z")
        bx(p, (.2, .14, .02), (-.18, .12, .305), "rust")
    wm(-.62, 0, -.3, 4, "white")
    wm(.08, 0, -.32, -3, "plaster")
    wm(-.3, .85, -.3, 10, "plaster")
    wm(.62, .32, .3, -20, "white", (-78, 0, 12))
    b(r, (.5, .06, .45), (.6, .06, -.3), "rustm", .01, rot_y=20)
    tube(r, [(-.1, .3, .0), (-.05, .06, .35), (.2, .04, .5), (.3, .04, .25)], .035, "asph", 4)
    s(r, (.9, .1, -.5), (.95, .9, -.6), .1, "rust")


# ================================================================ decals: flat sheets, y 0 to 0.01

def sheet(r, rings, key, n, seed, at=(0, 0), rx=1.0, rz=1.0, wob=.3, yaw=0.0):
    """Irregular flat stain. rings = [(radius share, material index)] from outside in; the faces share one surface."""
    g = random.Random(seed)
    base = [g.uniform(1 - wob, 1) for _ in range(n)]
    v = []
    for k in range(len(rings) + 1):
        q = 1 if k == 0 else rings[k - 1][0]
        for i in range(n):
            a = 2 * math.pi * i / n
            w = base[i] * (1 if k < 2 else 1 + (g.uniform(-wob, wob) * .5)) * q
            x, z = math.cos(a) * w * rx, math.sin(a) * w * rz
            ca, sa = math.cos(yaw), math.sin(yaw)
            v.append((at[0] + x * ca - z * sa, 0 if k == 0 else .01, at[1] + x * sa + z * ca))
    f, t = [], []
    for k in range(len(rings)):
        for i in range(n):
            j = (i + 1) % n
            f.append([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i])
            t.append(0 if k == 0 else rings[k - 1][1])
    f.append([len(rings) * n + i for i in range(n)])
    t.append(rings[-1][1])
    f.append(list(range(n)))
    t.append(0)
    return mesh(r, v, f, key, t)


def Decal_Oil(r, w, d, h, i):
    k = "asph slag conc_d"
    if i == 0:
        sheet(r, [(.97, 0), (.7, 1), (.22, 2)], k, 14, 1, rx=.9, rz=.75)
        for q, (x, z) in enumerate(((1.05, .5), (-.9, -.75), (.85, -.7))):
            sheet(r, [(.9, 1)], k, 7, q, (x, z), .16, .13)
    elif i == 1:   # long run
        sheet(r, [(.96, 0), (.65, 1)], k, 14, 3, rx=1.5, rz=.45, wob=.4)
        sheet(r, [(.9, 1)], k, 8, 4, (1.75, .3), .2, .14)
    else:          # drops of a leaking engine
        for q, (x, z, a) in enumerate(((-.5, 0, .42), (.25, .25, .3), (.7, -.2, .2), (.05, -.45, .16), (-.2, .55, .13), (1.0, .2, .1))):
            sheet(r, [(.92, 0), (.55, 1)], k, 9, q + 9, (x, z), a, a * .85)


def Decal_Rust(r, w, d, h, i):
    k = "rustm rust brick_d"
    if i == 0:
        sheet(r, [(.96, 0), (.66, 1), (.3, 2)], k, 13, 21, rx=1.0, rz=.7, wob=.4)
    elif i == 1:   # runs under a container edge
        g = random.Random(4)
        for q in range(7):
            L = g.uniform(.4, 1.0)
            sheet(r, [(.9, q % 2), (.5, 1)], k, 8, 30 + q, (-1.3 + q * .43, .5 - L / 2), .18, L / 2)
    else:          # ring of a drum and crumbs
        n = 16
        v = []
        for y, a in ((0, .62), (.01, .6), (.01, .46), (0, .44)):
            v += [(math.cos(6.2832 * p / n) * a - .2, y, math.sin(6.2832 * p / n) * a) for p in range(n)]
        mesh(r, v, [[a * n + p, a * n + (p + 1) % n, (a + 1) * n + (p + 1) % n, (a + 1) * n + p] for a in range(3) for p in range(n)], k, [p % 5 == 0 for a in range(3) for p in range(n)])
        for q, (x, z, a) in enumerate(((.7, .3, .2), (.62, -.32, .13), (.95, .0, .1))):
            sheet(r, [(.9, 1)], k, 7, 44 + q, (x, z), a, a)


def Decal_Puddle(r, w, d, h, i):
    k = "conc_d steel_d corr"   # wet rim, dark water, pale reflection of the sky
    rx, rz, wob = ((1.25, .85, .3), (1.8, .6, .45), (.75, .65, .25))[i]
    sheet(r, [(.95, 0), (.84, 1), (.5, 1), (.3, 2)], k, 16, 50 + i, rx=rx, rz=rz, wob=wob)
    if i != 2:
        sheet(r, [(.9, 0), (.7, 1)], k, 8, 60 + i, (rx * .95, -rz * .75), .3, .2)


def Decal_Tracks(r, w, d, h, i):
    k = "asph conc_d"
    L = (4.0, 4.0, 3.0)[i]
    for sg in (-1, 1):
        n = 12
        v, f, t = [], [], []
        for q in range(n + 1):
            u = q / n
            if i == 0:
                x, z, a = -L / 2 + L * u, sg * .72, 0
            elif i == 1:     # curve
                a = .9 * u
                R = 4.4 + sg * .72
                x, z = math.sin(a) * R, math.cos(a) * R
            else:            # skid marks, fading out
                x, z, a = -L / 2 + L * u, sg * .7 + math.sin(u * 3) * .25, 0
            wd = .13 * (1 if i != 2 else (1.15 - .75 * u))
            nx, nz = math.sin(a), math.cos(a)
            v += [(x + nx * (wd + .02), 0, z + nz * (wd + .02)), (x + nx * wd, .01, z + nz * wd), (x - nx * wd, .01, z - nz * wd), (x - nx * (wd + .02), 0, z - nz * (wd + .02))]
        for q in range(n):
            if i == 0 and q == 7 and sg == 1:
                continue
            for e in range(3):
                f.append([q * 4 + e, q * 4 + e + 1, q * 4 + e + 5, q * 4 + e + 4])
                t.append(1 if q % 2 and i != 2 else 0)
        mesh(r, v, f, k, t)


def Decal_Scale(r, w, d, h, i):
    """Mill scale: dark flakes that burst off hot steel."""
    g = random.Random(70 + i)
    rx, rz, n = ((1.0, .8, 26), (1.7, .5, 30), (.7, .7, 18))[i]
    done = []
    for q in range(n):
        for _ in range(30):  # flakes must not overlap, they lie in one plane
            a, e = g.uniform(0, 6.283), math.sqrt(g.random())
            x, y = math.cos(a) * e * rx, math.sin(a) * e * rz
            if all(math.hypot(x - u, y - v) > .27 for u, v in done):
                break
        else:
            continue
        done.append((x, y))
        z = g.uniform(.06, .17) * (1.3 - .5 * e)
        sheet(r, [(.8, g.choice((0, 0, 1, 2)))], g.choice(("slag steel_d rustm", "steel_d slag rust")), 5, q + i * 40, (math.cos(a) * e * rx, math.sin(a) * e * rz), z, z * .7, .35, g.uniform(0, 3))


for _fn, _sizes in ((Decal_Oil, [(2.2, 1.8), (3.4, .9), (2, 1.2)]), (Decal_Rust, [(2, 1.4), (3, 1), (1.8, 1.2)]), (Decal_Puddle, [(2.8, 1.8), (3.8, 1.3), (1.5, 1.3)]),
                    (Decal_Tracks, [(4, 1.7), (4.2, 3.2), (3, 1.7)]), (Decal_Scale, [(2, 1.6), (3.4, 1.1), (1.4, 1.4)])):
    variants(_fn, _fn.__name__, [(a, d, .01) for a, d in _sizes], 500, col=None, rough=0)
