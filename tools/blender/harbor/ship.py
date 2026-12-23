"""Rust Harbor: the ships. MS Halden in four sections, the floating casino, the boats, the wrecks, the liner, the whale and the lighthouse.

MS Halden lies along x, bow to -x: Ship_Bow, Ship_HoldA, Ship_HoldB, Ship_Stern, each 17 long, in this order from west to east, centres at
z = -25. Hold at 0, deck at 4, bridge at 8. The game camera looks from (-x, -z), 50 degrees down: only faces towards -x, -z and up are ever
seen. So the southern side carries the detail outside, the northern and eastern walls carry it inside, and there are no ceilings.
Children L0, L1, L2, Roof (StoreyBuilding), outer walls Wall_<side>_<storey>, partitions Inner_*, stairs Stair_*.
Boats that move have their bow at +z (Skiff, PilotBoat, NightSub, Trawler, Rowboat, Yacht, Tug), everything that is given by its length in x
has its bow at -x or +x, see the notes in kit_ship.json. Boats: y = 0 is the waterline. Ship_Barge and Ship_GhostLiner: y = 0 is the deck, the water
lies at -1.1 below it.
"""
import math
import random
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

from harvest import kit as _harvest
from harbor.kit import *  # noqa: F401,F403

STROKES.update({  # letters in a 1 x 1.6 field
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, 1.6, .9, .8), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (0, 1.6, .7, 1.6), (.7, 1.6, 1, 1.2), (1, .4, 1, 1.2), (1, .4, .7, 0), (0, 0, .7, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (0, 1.6, .5, .7), (.5, .7, 1, 1.6), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "W": ((0, 0, 0, 1.6), (0, 0, .5, .9), (.5, .9, 1, 0), (1, 0, 1, 1.6)),
    "X": ((0, 0, 1, 1.6), (0, 1.6, 1, 0)),
    "Y": ((0, 1.6, .5, .8), (1, 1.6, .5, .8), (.5, 0, .5, .8)),
    "Z": ((0, 1.6, 1, 1.6), (1, 1.6, 0, 0), (0, 0, 1, 0)),
    "0": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "1": ((.5, 0, .5, 1.6), (.15, 1.25, .5, 1.6)),
    "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "8": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, .8, 1, .8), (0, 0, 1, 0)),
    "!": ((.5, .5, .5, 1.6), (.5, 0, .5, .1)),
    "2": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 0, 0, .8), (0, 0, 1, 0)),
    "3": ((0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (.2, .8, 1, .8), (0, 0, 1, 0)),
    "4": ((0, .7, 0, 1.6), (0, .7, 1, .7), (1, 0, 1, 1.6)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
})


TRACE = '--profile' in sys.argv      # lists what unstick() has to move
RUN, STEPS = 6.4, 16            # a flight of 4 m
DRAFT = {}                      # name -> depth of the hull below y = 0

# Shades nobody can tell apart from 20 m share one material: fewer draw calls.
FOLD = dict(petrol_l="petrol", hazard_d="hazard", steel_l="steel", rust_d="rust", red_d="red", black="iron", rubber="iron", asphalt_d="asphalt", line="white", teal_l="teal", cloth_w="cream")
_material = m


def m(key):
    return _material(FOLD.get(key, key))


Y.m = m         # the part helpers look the palette up here

# Hulls reach below the ground, where the kit cuts off everything. For the ships named in DRAFT nothing is cut.
_cull = _harvest.cull_ground


def _name(r):
    return r.name.split(".")[0].replace("shown_", "")


def _keep_hull(r):
    if _name(r) not in DRAFT:
        _cull(r)


_harvest.cull_ground = _keep_hull


# ---------------------------------------------------------------- helpers (from the wall of Checkpoint Zero)

_HELPERS = {"skin", "_hexas", "box", "many", "poly", "relief", "flat", "building", "run", "solid", "text", "bars", "bl", "seam"}



def _from(o):
    """Fault reports name the line that asked for a part, not the helper."""
    f = sys._getframe(2)
    while f.f_code.co_name in _HELPERS:
        f = f.f_back
    o["line"] = f.f_lineno
    return o


def unstick(r, rounds=8):
    """Faces of two parts in one plane flicker: the face of the smaller part moves 1 cm along its normal."""
    bpy.context.view_layer.update()
    for turn in range(rounds):
        parts = {o.name: o for o in meshes(r)}
        mats = {n: o.data.materials[0].name for n, o in parts.items()}
        found = check_coplanar.coplanar(list(parts.values()), dist=FAR + .0005)
        near = {q[:2] for q in check_coplanar.coplanar(list(parts.values()), dist=NEAR + .0005)}
        hits = [q for q in found if q[:2] in near or mats[q[0]] != mats[q[1]] and q[2] > 4000]
        if not hits:
            return
        moved = {}
        for a, d, _, at in hits:
            if TRACE:
                print('UNSTICK', turn, round(_ / 1e6, 3), mats[a][15:], parts[a]['line'], mats[d][15:], parts[d]['line'], [round(q, 3) for q in (-at[0], at[2], -at[1])])
            o, big = sorted((parts[a], parts[d]), key=lambda p: (p.dimensions.x * p.dimensions.y + p.dimensions.y * p.dimensions.z + p.dimensions.z * p.dimensions.x, p.name))
            mw, at = o.matrix_world, Vector(at)
            n3 = mw.to_3x3()
            bn = [((big.matrix_world.to_3x3() @ f.normal).normalized(), big.matrix_world @ f.center) for f in big.data.polygons]
            for f in o.data.polygons:
                n, p0 = (n3 @ f.normal).normalized(), mw @ f.center
                if abs((at - p0).dot(n)) > .012 or (n.z < -.9 and p0.z < .03):
                    continue
                if any(abs(n.dot(q)) > .999 and abs((p1 - p0).dot(n)) < .012 for q, p1 in bn):
                    for i in f.vertices:
                        moved.setdefault((o.name, i), {})[tuple(round(c_, 2) for c_ in n)] = n
        for (name, i), ns in moved.items():
            o = parts[name]
            o.data.vertices[i].co += o.matrix_world.to_3x3().inverted() @ (sum(ns.values(), Vector()) * .0104)
        for name in {k[0] for k in moved}:
            parts[name].data.update()
        bpy.context.view_layer.update()


def building(name, size, budget, draft=0.0, **k):
    if draft:
        DRAFT[name] = draft

    def deco(fn):
        def run(r, **a):
            fn(r, **a)
            for h in [o for o in r.children_recursive if o.name.startswith("Anim_") and not o.name.startswith("Anim_Door")]:
                for o in h.children_recursive:
                    o["held"] = True            # rests on its pivot
            unstick(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


def skin(r, faces, held=True):
    """One part from single faces [(points, key, direction it looks to)]. Only the visible sides."""
    faces = [(p, FOLD.get(k, k), n) for p, k, n in faces]
    keys = sorted({k for _, k, _ in faces})
    bm = bmesh.new()
    for pts, k, look in faces:
        f = bm.faces.new([bm.verts.new(bev.U(*p)) for p in pts])
        f.normal_update()
        if f.normal.dot(Vector(bev.U(*look))) < 0:
            f.normal_flip()
        f.material_index = keys.index(k)
    o = bev._obj("p", bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), r)
    o["held"] = held
    return _from(o)


def flat(r, polys, y=.02):
    """Mosaic: [([(x, z), ...], key), ...] side by side in one plane, seen from above."""
    return skin(r, [([(x, y, z) for x, z in pts], k, (0, 1, 0)) for pts, k in polys])


def rect(x0, x1, z0, z1):
    return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


def rc(x, y, w, h):
    return rect(x - w / 2, x + w / 2, y - h / 2, y + h / 2)


def bar(x0, y0, x1, y1, w, ext=0.0):
    a, e = Vector((x0, y0)), Vector((x1, y1))
    d = (e - a).normalized()
    q = Vector((-d.y, d.x)) * w / 2
    a, e = a - d * ext, e + d * ext
    return [tuple(a - q), tuple(e - q), tuple(e + q), tuple(a + q)]


def disc(x, y, R, n=12, start=0.0, ry=None):
    return [(x + math.cos(start + 2 * math.pi * i / n) * R, y + math.sin(start + 2 * math.pi * i / n) * (ry or R)) for i in range(n)]


def planks(x0, x1, z0, z1, seed, keys=("wood", "wood_d"), w=.5, along="x"):
    """Floor boards with staggered joints."""
    g, out = random.Random(seed), []
    lo, hi, a0, a1 = (z0, z1, x0, x1) if along == "x" else (x0, x1, z0, z1)
    n = max(1, round((hi - lo) / w))
    w = (hi - lo) / n
    for i in range(n):
        a, j = a0, g.randrange(9)
        while a < a1 - 1e-6:
            e = a + g.uniform(2.2, 4.4)
            e = a1 if e > a1 - 1.2 else e
            j += 1
            q = rect(a, e, lo + i * w, lo + (i + 1) * w)
            out.append((q if along == "x" else [(z, x) for x, z in q], keys[j % len(keys)]))
            a = e
    return out


def paving(x0, x1, z0, z1, seed, keys, w=1.0):
    """Slabs in rows: mostly the first colour, some of the second, a few of the third. Neighbours of one colour are one long slab."""
    g, out = random.Random(seed), []
    nx, nz = max(1, round((x1 - x0) / w)), max(1, round((z1 - z0) / w))
    dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    for j in range(nz):
        i = 0
        while i < nx:
            n = min(g.choice((1, 1, 2, 2, 3)), nx - i)
            k = keys[0 if (q := g.random()) < .58 else 1 if q < .9 else 2]
            out.append((rect(x0 + i * dx, x0 + (i + n) * dx, z0 + j * dz, z0 + (j + 1) * dz), k))
            i += n
    return out


def chequer(x0, x1, z0, z1, keys, w=1.35):
    nx, nz = max(1, round((x1 - x0) / w)), max(1, round((z1 - z0) / w))
    dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    return [(rect(x0 + i * dx, x0 + (i + 1) * dx, z0 + j * dz, z0 + (j + 1) * dz), keys[(i + j) % 2]) for i in range(nx) for j in range(nz)]


class Side:
    """A wall seen from outside: a = along the wall, y = up, o = out of the wall. ax "z": the wall looks to sg * z."""

    def __init__(self, r, ax, sg, d):
        self.r, self.ax, self.sg, self.d = r, ax, sg, d
        self.n = (0, 0, sg) if ax == "z" else (sg, 0, 0)

    def on(self, r):
        return Side(r, self.ax, self.sg, self.d)

    def at(self, a, y, o=0.0):
        w = self.d + self.sg * o
        return (a, y, w) if self.ax == "z" else (w, y, a)

    def box(self, a, y, w, h, d, key, o=0.0, **k):
        """Middle (a, y), middle of its depth o in front of the plane."""
        return _from(b(self.r, (w, h, d) if self.ax == "z" else (d, h, w), self.at(a, y, o), key, k.pop("bevel", 0), **k))

    def many(self, polys, t):
        return _from(skin(self.r, [([self.at(a, y, t) for a, y in pts], k, self.n) for pts, k in polys])) if polys else None

    def relief(self, polys, t, base=0.0):
        """Plates on the wall, [(points, key)]: front and rim."""
        f = []
        for pts, k in polys:
            f += plate(self, pts, k, t, base)
        return _from(skin(self.r, f)) if f else None

    def col(self, r, name, a, y, w, h, d, o):
        return col(r, name, (w, h, d) if self.ax == "z" else (d, h, w), self.at(a, y, o))


def plate(sd, pts, k, t, base=0.0):
    ca, cy = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    f = [([sd.at(a, y, t) for a, y in pts], k, sd.n)]
    for (a0, y0), (a1, y1) in zip(pts, pts[1:] + pts[:1]):
        nx, ny = y1 - y0, a0 - a1
        if nx * ((a0 + a1) / 2 - ca) + ny * ((y0 + y1) / 2 - cy) < 0:
            nx, ny = -nx, -ny
        if (ny < 0 and abs(nx) < 1e-6) or (nx > 0 and abs(ny) < 1e-6):
            continue            # looks down, or away from the camera: the wall is never turned
        look = (nx, ny, 0) if sd.ax == "z" else (0, ny, nx)
        f.append(([sd.at(a0, y0, base), sd.at(a1, y1, base), sd.at(a1, y1, t), sd.at(a0, y0, t)], k, look))
    return f


def _hexas(r, solids, keys):
    """Many closed bodies in one part: [(ring0, ring1, key index, cap index)]."""
    v, f, t = [], [], []
    for r0, r1, k, cap in solids:
        n, i0 = len(r0), len(v)
        v += r0 + r1
        f += [[i0 + i, i0 + (i + 1) % n, i0 + n + (i + 1) % n, i0 + n + i] for i in range(n)] + [list(range(i0, i0 + n)), list(range(i0 + n, i0 + 2 * n))]
        t += [k] * n + [cap, cap]
    return _from(mesh(r, v, f, keys, t))


def _gaps(a0, a1, holes):
    out, a = [], a0
    for h0, h1 in sorted(holes):
        if h0 > a + .02:
            out.append((a, min(h0, a1)))
        a = max(a, h1)
        if a >= a1:
            break
    if a1 > a + .02:
        out.append((a, a1))
    return out


def cells(a0, a1, y0, y1, holes):
    """Splits a wall into upright strips between the holes (a0, a1, y0, y1)."""
    xs = sorted({a0, a1} | {q for h in holes for q in h[:2] if a0 < q < a1})
    return [(p, q, u, v) for p, q in zip(xs, xs[1:]) for u, v in _gaps(y0, y1, [(h[2], h[3]) for h in holes if h[0] < (p + q) / 2 < h[1]])]


def solid(sd, a0, a1, y0, y1, t, key, holes=(), o=0.0):
    """Wall body, its outer face o in front of the plane, t thick."""
    ring = lambda p, q, y: [sd.at(p, y, o - t), sd.at(q, y, o - t), sd.at(q, y, o), sd.at(p, y, o)]
    return _hexas(sd.r, [(ring(p, q, u), ring(p, q, v), 0, len(key.split()) - 1) for p, q, u, v in cells(a0, a1, y0, y1, holes)], key)


def text(r, line, at, n, size, key, w=.2, t=.013, gap=1.42):
    """Line of painted letters, at = middle of the line. size = width of a letter, height 1.6 times that."""
    n = Vector(n).normalized()
    right = Vector((0, 1, 0)).cross(-n).normalized()
    faces, k = [], len(line)
    for i, ch in enumerate(line):
        x = ((i - (k - 1) / 2) * gap - .5) * size
        for j, (x0, y0, x1, y1) in enumerate(STROKES[ch] if ch != " " else ()):
            pts = bar(x + x0 * size, (y0 - .8) * size, x + x1 * size, (y1 - .8) * size, w * size, w * size / 2)
            faces.append(([tuple(Vector(at) + n * (t + .002 * j) + right * a + Vector((0, y, 0))) for a, y in pts], key, tuple(n)))
    return skin(r, faces)


def pane(sd, a, y0, y1, w, trim="teal_d", nx=2, ny=1, lit=False, bars_=False, sill="concrete_l", deep=.24, shade=None):
    """Window in a hole of a wall, seen from the side its Side looks to."""
    x0, x1, f = a - w / 2, a + w / 2, []
    # reveal: the sill, and the side that looks to the camera
    f.append(([sd.at(x0, y0 + .012, 0), sd.at(x1, y0 + .012, 0), sd.at(x1, y0 + .012, -deep), sd.at(x0, y0 + .012, -deep)], sill, (0, 1, 0)))
    f.append(([sd.at(x1 - .012, y0, 0), sd.at(x1 - .012, y1, 0), sd.at(x1 - .012, y1, -deep), sd.at(x1 - .012, y0, -deep)], "concrete_d", (-1, 0, 0) if sd.ax == "z" else (0, 0, -1)))
    f.append((([sd.at(p, q, -deep) for p, q in rect(x0, x1, y0, y1)]), "glow_window" if lit else "glass_d", sd.n))
    if not lit and w > .7:
        h, q = y1 - y0, min(w, y1 - y0) * .3
        f.append(([sd.at(p, v, -deep + .012) for p, v in ((x0 + .12, y0 + .08), (x0 + .12 + q, y0 + .08), (min(x1 - .05, x0 + .3 + h * .7 + q), y1 - .08), (min(x1 - .1, x0 + .3 + h * .7), y1 - .08))], "glass", sd.n))
    for i in range(1, nx):
        f.append(([sd.at(p, q, -deep + .03) for p, q in rc(x0 + w * i / nx, (y0 + y1) / 2, .07, y1 - y0)], trim, sd.n))
    for j in range(1, ny):
        f.append(([sd.at(p, q, -deep + .04) for p, q in rc(a, y0 + (y1 - y0) * j / ny, w, .07)], trim, sd.n))
    skin(sd.r, f)
    sd.relief([(rc(x0 - .07, (y0 + y1) / 2, .14, y1 - y0 + .1), trim), (rc(x1 + .07, (y0 + y1) / 2, .14, y1 - y0 + .1), trim), (rc(a, y1 + .1, w + .28, .14), trim)], .06)
    sd.relief([(rc(a, y0 - .09, w + .34, .14), sill)], .12)
    if bars_:
        for i in range(max(2, round(w / .2)) - 1):
            x = x0 + w * (i + 1) / max(2, round(w / .2))
            s(sd.r, sd.at(x, y0 - .02, -.06), sd.at(x, y1 + .04, -.06), .045, "iron")
    if shade:
        for e in (-1, 1):
            sd.relief([(rc(a + e * (w / 2 + .14 + w * .22), (y0 + y1) / 2, w * .4, y1 - y0 + .12), shade)], .07)
            sd.many([(rc(a + e * (w / 2 + .14 + w * .22), y0 + (y1 - y0) * q, w * .3, .07), "iron") for q in (.2, .5, .8)], .083)


def frame(sd, a, y0, w, h, key="teal_d", t=.08, k=.16, step=True):
    """Steel frame around a door hole."""
    sd.relief([(rc(a + e * (w / 2 + k / 2), y0 + (h + k) / 2, k, h + k), key) for e in (-1, 1)] + [(rc(a, y0 + h + k / 2, w, k), key)], t)


def bars(r, sd, a0, a1, y0, y1, key="steel_d", step=.32, o=0.0, mid=True):
    """Prison bars between two rails."""
    n = max(2, round((a1 - a0) / step))
    for i in range(1, n):
        a = a0 + (a1 - a0) * i / n
        s(r, sd.at(a, y0, o), sd.at(a, y1, o), .05, key)
    for y in (y0 + .1, y1 - .04) + (((y0 + y1) / 2,) if mid else ()):
        sd.on(r).box((a0 + a1) / 2, y, a1 - a0 - .08, .09, .1, key, o)
    for a in (a0 + .06, a1 - .06):
        sd.on(r).box(a, (y0 + y1) / 2 + .04, .1, y1 - y0 + .01, .13, key, o)


def lamp(sd, a, y, key="glow_amber"):
    """Bulkhead lamp in a cage."""
    sd.box(a, y, .34, .24, .1, "iron", .035)["held"] = True
    sd.box(a, y, .22, .15, .1, key, .13)["held"] = True
    sd.box(a, y + .13, .4, .05, .26, "iron", .115)["held"] = True


def around(x0, x1, z0, z1, hole):
    """The rectangle without the hole."""
    if not hole:
        return [(x0, x1, z0, z1)]
    a, e, u, v = hole
    return [q for q in ((x0, x1, z0, u), (x0, a, u, v), (e, x1, u, v), (x0, x1, v, z1)) if q[1] - q[0] > .02 and q[3] - q[2] > .02]


def rim(p, hole, y, key="concrete_d"):
    """Edge of the floor around a stair hole: the faces that look to the camera."""
    a, e, u, v = hole
    skin(p, [([(e, y - .32, u), (e, y - .32, v), (e, y, v), (e, y, u)], key, (-1, 0, 0)), ([(a, y - .32, v), (e, y - .32, v), (e, y, v), (a, y, v)], key, (0, 0, -1))])


def guard(p, cols, pts, y, name="Guard", top="hazard", post="iron"):
    """Steel railing along points (x, z)."""
    for i, (x, z) in enumerate(pts):
        b(p, (.09, 1.02, .09), (x, y + .51, z), post)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        L_ = math.hypot(x1 - x0, z1 - z0)
        s(p, (x0, y + 1.0, z0), (x1, y + 1.0, z1), .08, top)
        for h in (.36, .68):
            s(p, (x0, y + h, z0), (x1, y + h, z1), .05, post)
        n = max(1, round(L_ / 1.6))
        for i in range(1, n):
            q = i / n
            s(p, (x0 + (x1 - x0) * q, y, z0 + (z1 - z0) * q), (x0 + (x1 - x0) * q, y + 1.0, z0 + (z1 - z0) * q), .06, post)
        s(p, (x0, y + .07, z0), (x1, y + .07, z1), .04, post, .14)
        col(cols, name, (abs(x1 - x0) + .1, 1.0, abs(z1 - z0) + .1), ((x0 + x1) / 2, y + .5, (z0 + z1) / 2))


def stair(S_, f, to, x, z, w=2.0, wall=True, tread="steel", side="steel_d", steel=False, run=None):
    """Straight flight of 4 m, 6.4 m long: to "n" climbs to +z, "e" to +x, (x, z) = its south-western corner. Its open side looks to the
    camera. wall: the far side stands against a wall. Returns the hole it needs in the floor above."""
    run_ = run or RUN
    p, cols, y = S_.part(f, f"Stair_{f}"), S_.lv[f], 4.0 * f
    P = (lambda u, v, h: (x + v, y + h, z + u)) if to == "n" else (lambda u, v, h: (x + u, y + h, z + v))
    up, out = ((0, 0, -1), (-1, 0, 0)) if to == "n" else ((-1, 0, 0), (0, 0, -1))
    d, k, F = run_ / STEPS, 4.0 / STEPS, []
    for i in range(STEPS):
        u, h = i * d, i * k
        lo = h + .02 if i == 0 else h
        F.append(([P(u, 0, lo), P(u, w, lo), P(u, w, h + k), P(u, 0, h + k)], side, up))
        F.append(([P(u + .1, 0, h + k), P(u + .1, w, h + k), P(u + d, w, h + k), P(u + d, 0, h + k)], tread, (0, 1, 0)))
        F.append(([P(u, 0, h + k), P(u, w, h + k), P(u + .1, w, h + k), P(u + .1, 0, h + k)], "hazard", (0, 1, 0)))
        F.append(([P(u - .012, 0, h + k - .07), P(u - .012, w, h + k - .07), P(u - .012, w, h + k), P(u - .012, 0, h + k)], "hazard", up))
        if not steel:
            F.append(([P(u, 0, .02), P(u + d, 0, .02), P(u + d, 0, h + k), P(u, 0, h + k)], side, out))
        else:
            F.append(([P(u, 0, max(.02, h - .3)), P(u + d, 0, max(.02, h - .3)), P(u + d, 0, h + k), P(u, 0, h + k)], side, out))
    if steel:                   # dark below the open flight, and two struts
        F.append(([P(1.2, w - .05, .02), P(run_, w - .05, .02), P(run_, w - .05, 3.7), P(1.2, w - .05, .5)], "iron", out))
        for q in (.55, .97):
            s(p, P(run_ * q, .08, 0), P(run_ * q, .08, 4 * q - .25), .12, "iron")
    skin(p, F)
    # the stringer: a coloured band that follows the slope
    n = Vector(out)
    band = [Vector(P(0, 0, .03)), Vector(P(.0, 0, .32)), Vector(P(run_ - .3, 0, 3.96)), Vector(P(run_, 0, 3.96)), Vector(P(run_, 0, 3.66)), Vector(P(.55, 0, .03))]
    skin(p, [([tuple(q + n * .03) for q in band], "teal_d", out), ([tuple(band[1] + n * .03), tuple(band[2] + n * .03), tuple(band[2]), tuple(band[1])], "teal_d", (0, 1, 0))])
    # hand rail, up to the floor above: from there the guard takes over
    for v in (.05,) if wall else (.05, w - .05):
        n_ = 5
        for i in range(n_ + 1):
            u = .06 + (run_ * .73 - .06) * i / n_
            s(p, P(u, v, u / run_ * 4 + .1), P(u, v, u / run_ * 4 + 1.0), .06, "iron")
        for h, q, key in ((1.02, .08, "hazard"), (.58, .05, "iron")):
            s(p, P(.06, v, h), P(run_ * .73, v, run_ * .73 / run_ * 4 + h), q, key)
    # collision: ramp, sides, the closed space below
    ang, L_ = math.atan2(4, run_), math.hypot(4, run_)
    yaw = 0 if to == "n" else 90

    def slope(name, v, width, below, above, u0=0.0, u1=None):
        u1 = run_ if u1 is None else u1
        q = (u0 + u1) / 2
        n_ = Vector((0, math.cos(ang), -math.sin(ang)) if to == "n" else (-math.sin(ang), math.cos(ang), 0))
        mid = Vector(P(q, v, q / run_ * 4)) + n_ * ((above - below) / 2 * math.cos(ang))
        bev.box("COL_" + name, (width, (below + above) * math.cos(ang), (u1 - u0) / math.cos(ang)), tuple(mid), m("concrete"), cols, bevel=0, rot=(-math.degrees(ang), yaw, 0))
    slope("Ramp", w / 2, w, .25, 0)
    slope("Side_Stair", .05, .1, .3, 1.0)
    if not wall:
        slope("Side_Stair", w - .05, .1, .3, 1.0)
    for u0, u1, h in ((2.4, 4.0, 1.2), (4.0, run_, 2.2)):
        size = (w - .02, h, u1 - u0) if to == "n" else (u1 - u0, h, w - .02)
        col(cols, "Stair_Below", size, P((u0 + u1) / 2, w / 2, h / 2))
    return (x, x + w, z, z + run_) if to == "n" else (x, x + run_, z, z + w)


def arc(a, y, R, w, t0, t1, n=8):
    P = [(a + math.cos(t0 + (t1 - t0) * i / n) * R, y + math.sin(t0 + (t1 - t0) * i / n) * R) for i in range(n + 1)]
    Q = [(a + math.cos(t0 + (t1 - t0) * i / n) * (R - w), y + math.sin(t0 + (t1 - t0) * i / n) * (R - w)) for i in range(n + 1)]
    return [[P[i], P[i + 1], Q[i + 1], Q[i]] for i in range(n)]


# ---------------------------------------------------------------- furniture: x, z on the floor y, yaw in degrees, front to -z

def bl(p, size, at, key, **k):
    """Box that stands on something: sinks 2 cm into it."""
    return _from(bx(p, size, at, key, **k))


def put(p, x, y, z, yaw=0.0):
    return grp("g", p, (x, y, z), rot_y=yaw)


def block(cols, name, w, h, d, x, y, z, yaw=0.0):
    return col(cols, name, (w, h, d), (x, y + h / 2, z), rot_y=yaw)


def bunk(p, cols, x, y, z, yaw, low, high, seed=0):
    """Two beds, 1 x 2, the pillows at local +z."""
    g, q = put(p, x, y, z, yaw), random.Random(seed)
    for a in (-.47, .47):
        for e in (-.97, .97):
            bl(g, (.07, 1.86 if e > 0 else 1.62, .07), (a, (1.86 if e > 0 else 1.62) / 2, e), "teal_d")
    for h, key in ((.42, low), (1.32, high)):
        bl(g, (.98, .1, 1.98), (0, h - .08, 0), "wood_d")
        bl(g, (.86, .16, 1.88), (0, h + .04, 0), "cream")
        if key:
            w = q.uniform(1.05, 1.35)
            bl(g, (.92, .14, w), (0, h + .1, -.92 + w / 2), key)
            bl(g, (.93, .15, .16), (0, h + .105, -.92 + w), "white")
        bl(g, (.56, .14, .34), (q.uniform(-.08, .08), h + .17, .7), "white", rot_y=q.uniform(-12, 12))
    block(cols, "Bunk", 1.02, 1.6, 2.02, x, y, z, yaw)


def cot(p, cols, x, y, z, yaw, key, w=.9, seed=0):
    g, q = put(p, x, y, z, yaw), random.Random(seed)
    bl(g, (w, .28, 1.96), (0, .14, 0), "wood")
    bl(g, (w - .08, .16, 1.88), (0, .34, 0), "cream")
    L_ = q.uniform(1.1, 1.4)
    bl(g, (w - .02, .13, L_), (0, .41, -.94 + L_ / 2), key)
    bl(g, (w * .6, .13, .34), (0, .46, .72), "white", rot_y=q.uniform(-10, 10))
    block(cols, "Bed", w, .55, 1.96, x, y, z, yaw)


def table(p, cols, x, y, z, w, d, yaw=0.0, key="wood", h=.76, cloth_=None):
    g = put(p, x, y, z, yaw)
    bl(g, (w, .07, d), (0, h - .035, 0), key)
    for a in (-1, 1):
        for e in (-1, 1):
            bl(g, (.08, h - .05, .08), (a * (w / 2 - .09), (h - .05) / 2, e * (d / 2 - .09)), "wood_d")
    if cloth_:
        bl(g, (w * .8, .22, d + .04), (0, h - .085, 0), cloth_)
    if cols is not None:
        block(cols, "Table", w, h, d, x, y, z, yaw)
    return g


def chair(p, cols, x, y, z, yaw, key="wood", kind=0):
    """Seat that looks to local -z, its back at +z. kind 0 chair, 1 stool, 2 armchair, 3 crate."""
    g = put(p, x, y, z, yaw)
    if kind == 1:
        c(g, .19, .07, (0, .46, 0), key, 8)
        c(g, .13, .44, (0, .22, 0), "iron", 5, r2=.05)
    elif kind == 2:
        bl(g, (.78, .4, .7), (0, .2, 0), key)
        bl(g, (.78, .5, .18), (0, .58, .28), key)
        for a in (-.33, .33):
            bl(g, (.15, .24, .56), (a, .5, -.06), key)
        bl(g, (.46, .1, .46), (0, .43, -.06), "cream")
    elif kind == 3:
        bl(g, (.46, .42, .42), (0, .21, 0), key)
        bl(g, (.48, .07, .44), (0, .3, 0), "wood_d")
    else:
        bl(g, (.44, .06, .42), (0, .45, 0), key)
        bl(g, (.4, .43, .05), (0, .215, .17), "wood_d")
        bl(g, (.4, .43, .05), (0, .215, -.15), "wood_d")
        bl(g, (.44, .46, .05), (0, .7, .19), key, rot=(8, 0, 0))
    if cols is not None:
        w = .78 if kind == 2 else .44
        block(cols, "Seat", w, .5, w, x, y, z, yaw)


def suitcase(p, x, y, z, yaw=0.0, key="leather", w=.62, h=.44, d=.2, flat_=False):
    g = put(p, x, y, z, yaw)
    if flat_:
        w, h, d = w, d, h
    bl(g, (w, h, d), (0, h / 2, 0), key)
    for a in (-.3, .3):
        bl(g, (.05, h - .03, d + .024), (a * w, h / 2 + .027, 0), "leather_d" if key != "leather_d" else "canvas")
    if not flat_:
        bl(g, (.2, .05, .05), (0, h + .012, 0), "iron")


def lantern(p, x, y, z, key="glow_amber", s_=1.0):
    bl(p, (.15 * s_, .05, .15 * s_), (x, y + .02, z), "iron")
    bl(p, (.1 * s_, .18 * s_, .1 * s_), (x, y + .12 * s_, z), key)
    c(p, .1 * s_, .06, (x, y + .21 * s_ + .02, z), "iron", 4, r2=.03)


def bulbs(p, a, e, n, sag=.35, keys=("glow_amber",), wire_="iron"):
    """String of lights from a to e."""
    P = [tuple(Vector(a).lerp(Vector(e), i / n) - Vector((0, sag * 4 * (i / n) * (1 - i / n), 0))) for i in range(n + 1)]
    for i, (u, v) in enumerate(zip(P, P[1:])):
        s(p, u, v, .028 + .012 * (i % 2), wire_)["held"] = True
    for i, (x, y, z) in enumerate(P[1:-1]):
        bx(p, (.1, .13, .1), (x, y - .07, z), keys[i % len(keys)])["held"] = True


def hang(p, a, e, items, seed=0, ax="x"):
    """Washing on a line from a to e, both ends at one height: [(position 0..1, width, height, key)]. The cloth looks to -x or -z."""
    g, n = random.Random(seed), 6
    P = [Vector(a).lerp(Vector(e), i / n) - Vector((0, .16 * 4 * (i / n) * (1 - i / n), 0)) for i in range(n + 1)]
    for u, v in zip(P, P[1:]):
        s(p, tuple(u), tuple(v), .025, "white")["held"] = True
    d = (Vector(e) - Vector(a))
    L_ = d.length
    d.normalize()
    out, F = (0, 0, -1) if ax == "x" else (-1, 0, 0), []
    for t, w, h, key in items:
        t1 = min(.995, t + w / L_)
        y = lambda q: a[1] - .16 * 4 * q * (1 - q)
        A, B = Vector(a).lerp(Vector(e), t), Vector(a).lerp(Vector(e), t1)
        A.y, B.y = y(t), y(t1)
        k = g.uniform(-.06, .06)
        lo = [A - Vector((0, h, 0)) + d * k, (A + B) / 2 - Vector((0, h - .05, 0)) + d * k, B - Vector((0, h * .97, 0)) + d * k]
        o = Vector(out) * g.uniform(.05, .16)
        F.append(([tuple(A), tuple(B), tuple(lo[2] + o), tuple(lo[1] + o * .4), tuple(lo[0] + o)], key, out))
        F.append(([tuple(q - Vector(out) * .015) for q in (A, B, lo[2] + o, lo[1] + o * .4, lo[0] + o)], key, tuple(-q for q in out)))
    skin(p, F)


def rug(p, x0, x1, z0, z1, y, keys):
    a, b_ = keys
    flat(p, [(rect(x0, x1, z0, z1), a)], y + .012)
    flat(p, [(rect(x0 + .14, x1 - .14, z0 + .14, z1 - .14), b_)], y + .024)
    flat(p, [(disc((x0 + x1) / 2, (z0 + z1) / 2, min(x1 - x0, z1 - z0) * .24, 8), a)], y + .036)


def vests(p, zs, x, y=1.75, key="buoy"):
    """Life jackets on pegs, on a wall that looks to -x."""
    sd = Side(p, "x", -1, x)
    a0, a1 = min(zs), max(zs)
    sd.relief([(rc((a0 + a1) / 2, y + .42, a1 - a0 + .7, .12), "wood")], .05)
    for i, z in enumerate(zs):
        if i % 4 == 2:          # one is gone
            sd.box(z, y + .4, .05, .05, .14, "iron", .08)
            continue
        sd.relief([([(z - .24, y - .34), (z + .24, y - .34), (z + .22, y + .34), (z + .08, y + .4), (z, y + .1), (z - .08, y + .4), (z - .22, y + .34)], key)], .13)
        sd.many([(rc(z, y - .06, .46, .07), "white"), (rc(z, y - .22, .47, .07), "white")], .145)


def pots(p, x, y, z, keys=("steel", "red"), r_=.16):
    for i, k in enumerate(keys):
        c(p, r_, .2, (x + i * r_ * 2.4, y + .09, z), k, 8)
        c(p, r_ * 1.06, .03, (x + i * r_ * 2.4, y + .2, z), "iron", 8)


def cowl(p, cols, x, y, z, h=1.7, R=.42, key="white", yaw=180):
    """Ventilator: a pipe with a wide mouth."""
    c(p, R * .72, h, (x, y + h / 2, z), key, 8)
    c(p, R * .95, .1, (x, y + .05, z), "iron", 8)
    a = math.radians(yaw)
    dx, dz = math.sin(a), math.cos(a)
    tube(p, [(x, y + h - .05, z), (x, y + h + .22, z), (x + dx * .3, y + h + .42, z + dz * .3)], R * .8, key, 8)
    n = Vector((dx, .25, dz)).normalized()
    c(p, R * 1.1, .12, (x + dx * .34, y + h + .44, z + dz * .34), "hull", 8, rot=(90, yaw, 0))
    c(p, R * .86, .14, (x + dx * .35, y + h + .44, z + dz * .35), "iron", 8, rot=(90, yaw, 0))
    if cols is not None:
        block(cols, "Cowl", R * 1.7, h, R * 1.7, x, y, z)


def bitts(p, cols, x, y, z, ax="x"):
    bl(p, (.95, .08, .34) if ax == "x" else (.34, .08, .95), (x, y + .03, z), "iron")
    for q in (-.27, .27):
        c(p, .12, .5, (x + q * (ax == "x"), y + .28, z + q * (ax != "x")), "iron", 8)
        c(p, .16, .06, (x + q * (ax == "x"), y + .54, z + q * (ax != "x")), "steel", 8)
    block(cols, "Bitts", *((.95, .55, .34) if ax == "x" else (.34, .55, .95)), x, y, z)


def deckchair(p, cols, x, y, z, yaw, key, key2="white"):
    """Folding chair with striped cloth, its foot at local -z."""
    g = put(p, x, y, z, yaw)
    for a in (-.3, .3):
        s(g, (a, .02, -.55), (a, .92, .5), .05, "wood_l")
        s(g, (a, .02, .42), (a, .5, -.32), .05, "wood")
    bl(g, (.66, .05, .05), (0, .9, .48), "wood_l")
    L_ = [(-.42, .36), (-.12, .22), (.18, .4), (.48, .88)]
    F = []
    for i, k in enumerate((key, key2, key, key2, key)):
        a0, a1 = -.27 + .108 * i, -.27 + .108 * (i + 1)
        for (z0, y0), (z1, y1) in zip(L_, L_[1:]):
            F.append(([(a0, y0, z0), (a1, y0, z0), (a1, y1, z1), (a0, y1, z1)], k, (0, 1, -.3)))
            F.append(([(a0, y0 - .012, z0), (a1, y0 - .012, z0), (a1, y1 - .012, z1), (a0, y1 - .012, z1)], k, (0, -1, .3)))
    skin(g, F)
    block(cols, "Deckchair", .66, .6, 1.1, x, y, z, yaw)


def planter(p, cols, x, y, z, w, d, seed, crop="tomato", key="wood"):
    g = random.Random(seed)
    bl(p, (w, .46, d), (x, y + .22, z), key)
    flat(p, [(rect(x - w / 2 + .07, x + w / 2 - .07, z - d / 2 + .07, z + d / 2 - .07), "soil")], y + .47)
    along = w > d
    n = max(2, round(max(w, d) / .45))
    for i in range(n):
        t = (i + .5) / n - .5
        a, e = (x + t * (w - .2), z + g.uniform(-.08, .08)) if along else (x + g.uniform(-.08, .08), z + t * (d - .2))
        h = g.uniform(.45, .8)
        c(p, .19, h, (a, y + .44 + h / 2, e), ("leaf", "leaf_l")[i % 2], 5, r2=.05, rot=(0, g.uniform(0, 70), 0))
        if crop == "tomato":
            for k in range(2):
                bx(p, (.09, .09, .09), (a - .12 + .1 * k, y + .6 + k * .14, e - .12), "red")["held"] = True
    block(cols, "Planter", w, .8, d, x, y, z)


# ---------------------------------------------------------------- MS Halden

HL, HW, HI = 8.5, 7.0, 6.5      # half length of a section, half width of the hull, half width of the hold
BANDS = ((0.0, .38, "hull_d"), (.38, .52, "white"), (.52, 3.5, "hull"), (3.5, 3.99, "hull_k"))
KEEL = 1.6


class Ship:
    def __init__(self, r, floors=2):
        self.r = r
        self.lv = [pivot(r, "L0"), pivot(r, "L1")] + ([pivot(r, "L2")] if floors > 2 else []) + [pivot(r, "Roof")]
        self.p = {}

    def part(self, f, name):
        if (f, name) not in self.p:
            self.p[f, name] = pivot(self.lv[f], name)
        return self.p[f, name]

    # ---- hull
    def plating(self, sd, a0, a1, holes, seed):
        """Bands of paint, plate joints and rust on the southern side."""
        g = random.Random(seed)
        P = [(rect(p, q, u, v), k) for y0, y1, k in BANDS for p, q, u, v in cells(a0, a1, y0 + (.02 if y0 == 0 else 0), y1, [h for h in holes if h[2] < y1 and h[3] > y0])]
        sd.many(P, .012)
        J = [(rc((p + q) / 2, 2.05, q - p, .045), "hull_d") for p, q in _gaps(a0, a1, [(h[0] - .2, h[1] + .2) for h in holes if h[2] < 2.1 < h[3]])]
        n = round((a1 - a0) / 2.83)
        for i in range(1, n):
            a = a0 + (a1 - a0) * i / n
            if not any(h[0] - .3 < a < h[1] + .3 for h in holes):
                J.append((rc(a, 2.02 + (.76 if i % 2 else -.76), .045, 1.45), "hull_d"))
        sd.many(J, .024)
        S_ = []
        for i in range(round((a1 - a0) / 1.9)):
            a, w, L_ = a0 + .4 + (a1 - a0 - .8) * (i + g.uniform(.1, .9)) / round((a1 - a0) / 1.9), g.uniform(.14, .4), g.uniform(.6, 2.2)
            for h in holes:
                if h[0] - w < a < h[1] + w:
                    L_ = min(L_, 3.45 - h[3])
            if L_ > .3:
                S_.append(([(a - w / 2, 3.5), (a + w / 2, 3.5), (a + w * .25, 3.5 - L_ * .6), (a + w * .1, 3.5 - L_), (a - w * .2, 3.5 - L_ * .75)], "rust" if i % 3 else "hull_d"))
        sd.many(S_, .036)

    def side(self, a0=-HL, a1=HL, door=None, ports=(), lit=(), seed=1, mend_=()):
        """The straight southern side with a cargo door (its middle), 3 m wide."""
        p = self.part(0, "Wall_S_0")
        sd = Side(p, "z", -1, -HW)
        holes = [(door - 1.5, door + 1.5, 0, 2.75)] if door is not None else []
        solid(sd, a0, a1, 0, 3.99, .5, "hull", holes)
        self.plating(sd, a0, a1, holes, seed)
        for u, v in _gaps(a0, a1, [h[:2] for h in holes]):
            sd.col(self.lv[0], "Wall_S", (u + v) / 2, 2, v - u, 4.0, .5, -.25)
        for a, w, h in mend_:
            sd.relief([(rc(a, 1.3 + h / 2, w, h), "rust")], .05)
            sd.many([(rc(a + q * (w / 2 - .09), 1.3 + h / 2, .05, h - .16), "steel_d") for q in (-1, 1)], .062)
        if door is not None:
            frame(sd, door, 0, 3.0, 2.75, "hazard", .07, .18)
            flat(p, [(rect(door - 1.5, door + 1.5, -HW, -HI), "steel_d")], .034)
            for q in (-.9, 0, .9):
                flat(p, [(rect(door + q - .2, door + q + .2, -HW + .1, -HI - .1), "hazard")], .046)
        for i, a in enumerate(ports):
            port(sd, a, 2.75, i in lit)
        self.keel([(a0, -HW), (a1, -HW)], (0, -1))
        self.keel([(a0, HW), (a1, HW)], (0, 1))
        return sd

    def keel(self, line, look):
        """The hull below 0 down to the keel."""
        p = self.part(0, "Hull_0")
        F = []
        for (x0, z0), (x1, z1) in zip(line, line[1:]):
            for y0, y1, k in ((-KEEL, -.62, "hull_d"), (-.62, 0, "algae_d")):
                F.append(([(x0, y0, z0), (x1, y0, z1), (x1, y1, z1), (x0, y1, z0)], k, (look[0], 0, look[1])))
        skin(p, F)

    def north(self, trim, a0=-HL, a1=HL, ports=(), ribs=True):
        """The northern side, seen from inside: dado, frames of the hull."""
        p = self.part(0, "Wall_N_0")
        sd = Side(p, "z", -1, HW - .5)
        solid(sd, a0, a1, 0, 3.99, .5, "hull_k", o=0)["held"] = True
        sd.col(self.lv[0], "Wall_N", (a0 + a1) / 2, 2, a1 - a0, 4.0, .5, -.25)
        self.lining(sd, a0, a1, 0, trim)
        if ribs:
            n = round((a1 - a0) / 2.125)
            for i in range(1, n):
                a = a0 + (a1 - a0) * i / n
                sd.box(a, 2.02, .1, 3.9, .16, "teal_d", .07)["held"] = True
            sd.relief([(rc((a0 + a1) / 2, 3.72, a1 - a0, .2), "teal_d")], .2)
        for a in ports:
            port(sd, a, 2.6, False, "sky")
        return sd

    @staticmethod
    def lining(sd, a0, a1, y, trim, holes=(), h=3.97, k=1.2):
        low, up, line = trim
        P = []
        for a, e, u, v in cells(a0, a1, y + .02, y + h, holes):
            P += [(rect(a, e, u, y + k), low), (rect(a, e, y + k, v), up)] if u < y + k < v else [(rect(a, e, u, v), low if v <= y + k else up)]
        sd.many(P, .012)
        sd.many([(rc((a + e) / 2, y + k, e - a, .09), line) for a, e in _gaps(a0, a1, [q[:2] for q in holes if q[2] < y + k])], .024)

    def bulkhead(self, trim, label, z0=-HI, z1=HI):
        """The wall to the eastern neighbour with a wide watertight door."""
        p = self.part(0, "Inner_E_0")
        sd = Side(p, "x", -1, HL - .4)
        holes = [(-1.0, 1.0, 0, 2.6)]
        solid(sd, z0 + .01, z1 - .01, .03, 3.98, .38, "hull_k", holes, o=-.01)["held"] = True
        for u, v in _gaps(z0, z1, [(-1, 1)]):
            sd.col(self.lv[0], "Wall_Inner_E", (u + v) / 2, 2, v - u, 4.0, .4, -.2)
        self.lining(sd, z0 + .02, z1 - .02, 0, trim, holes)
        frame(sd, 0, 0, 2.0, 2.6, "hazard", .07)
        flat(p, [(rect(HL - .4, HL, -1, 1), "steel_d")], .034)
        text(p, label, sd.at(0, 3.32, .02), sd.n, .26, "teal_d", .24)
        return sd

    # ---- floors
    def floor0(self, polys, strips=None):
        flat(self.part(0, "Floor_0"), polys, .02)
        for x0, x1, h in strips or [(-HL, HL, HW)]:
            col(self.lv[0], "Floor_0", (x1 - x0, .1, 2 * h), ((x0 + x1) / 2, -.03, 0))

    def floor1(self, polys, hole=None, strips=None):
        p = self.part(1, "Floor_1")
        flat(p, polys, 4.02)
        for x0, x1, h in strips or [(-HL, HL, HW)]:
            for a, e, u, v in around(x0, x1, -h, h, hole):
                col(self.lv[1], "Floor_1", (e - a, .3, v - u), ((a + e) / 2, 3.85, (u + v) / 2))
        if hole:
            rim(p, hole, 4.02)

    # ---- bulwark
    def bulwark(self, side, a0=-HL, a1=HL, gaps_=(), seed=1):
        """Plate rail of the deck, 1 m high, gaps 2 m wide for the gangways."""
        sg = -1 if side == "S" else 1
        p = self.part(1, f"Rail_{side}")
        sd = Side(p, "z", sg, sg * HW)
        for a, e in _gaps(a0, a1, [(q - 1.0, q + 1.0) for q in gaps_]):
            solid(sd, a, e, 3.99, 4.96, .16, "hull_w")
            sd.box((a + e) / 2, 5.0, e - a, .1, .3, "wood", -.08)
            sd.col(self.lv[1], "Rail", (a + e) / 2, 4.55, e - a, 1.1, .3, -.12)
            n = max(1, round((e - a) / 1.9))
            for i in range(n):
                x = a + (e - a) * (i + .5) / n
                In = Side(p, "z", -sg, sd.d - sg * .16)
                if sg > 0:
                    skin(p, [([In.at(x - .04, 4.02, .32), In.at(x - .04, 4.02, 0), In.at(x - .04, 4.93, 0)], "hull_k", (-1, 0, 0)), ([In.at(x - .04, 4.02, .32), In.at(x + .04, 4.02, .32), In.at(x + .04, 4.93, 0), In.at(x - .04, 4.93, 0)], "hull_k", (0, .3, -1))])
                else:           # scuppers with rust below them
                    sd.many([(rc(x, 4.16, .5, .13), "iron")], .012)
                    sd.many([([(x - .16, 4.09), (x + .2, 4.09), (x + .06, 4.0), (x - .02, 4.0)], "rust")], .012)
        for q in gaps_:
            for e in (-1.05, 1.05):
                sd.box(q + e, 4.55, .12, 1.18, .34, "hazard", -.08)
            flat(p, [(rect(q - 1, q + 1, *sorted((sg * HW, sg * (HW - .3)))), "hazard")], 4.034)
        return sd


def port(sd, a, y, lit=False, dark="glass_d", R=.3):
    sd.relief([(disc(a, y, R, 10), "brass")], .07)
    sd.many([(disc(a, y, R * .74, 10), "glow_window" if lit else dark)], .082)
    if not lit:
        sd.many([([(a - R * .5, y - R * .1), (a - R * .3, y - R * .4), (a + R * .35, y + R * .4), (a + R * .1, y + R * .55)], "glass")], .094)


def outline_x(line, z):
    """x of the outline [(x, z)] (half ship, from the flat side to the tip) at the distance z from the middle."""
    z = abs(z)
    for (x0, z0), (x1, z1) in zip(line, line[1:]):
        if min(z0, z1) - 1e-6 <= z <= max(z0, z1) + 1e-6 and abs(z0 - z1) > 1e-6:
            return x0 + (x1 - x0) * (z - z0) / (z1 - z0)
    return line[0][0] if z > line[0][1] else line[-1][0]


def boards(line, x1, seed, keys, w=.5, gap=0.0):
    """Planks along x that end at the outline of a bow."""
    g, out = random.Random(seed), []
    zm = max(z for _, z in line) - gap
    n = round(2 * zm / w)
    for i in range(n):
        z0, z1 = -zm + 2 * zm * i / n, -zm + 2 * zm * (i + 1) / n
        a0, a1 = outline_x(line, z0) + gap, outline_x(line, z1) + gap
        x, k = max(a0, a1) + g.uniform(1.6, 3.8), g.randrange(9)
        if x > x1 - 1:
            x = x1
        out.append(([(a0, z0), (x, z0), (x, z1), (a1, z1)], keys[k % len(keys)]))
        while x < x1 - 1e-6:
            e = x + g.uniform(2.2, 4.4)
            e = x1 if e > x1 - 1.2 else e
            k += 1
            out.append((rect(x, e, z0, z1), keys[k % len(keys)]))
            x = e
    return out


DECK = ("deck", "deck", "wood")
BOW4 = [(1.5, 7.0), (-2.0, 6.35), (-5.0, 4.5), (-7.1, 2.1), (-8.1, 0.0)]     # outline of the deck
BOW0 = [(1.5, 7.0), (-1.8, 5.95), (-4.5, 3.8), (-6.2, 1.6), (-6.9, 0.0)]
BOWK = [(1.5, 7.0), (-1.7, 5.6), (-4.2, 3.3), (-5.7, 1.3), (-6.3, 0.0)]
ROOM = [(1.5, 6.5), (-1.95, 5.42), (-4.1, 3.55), (-5.3, 1.6)]


@building("Ship_Bow", (17, 11.2, 14), 9000, draft=KEEL)
def Ship_Bow(r):
    """The last night: people were registered here, and their luggage still waits."""
    S_ = Ship(r)
    trim = ("teal_d", "cream", "hazard")
    sd = S_.side(1.5, HL, 3.5, (6.6,), (0,), 3)
    S_.north(trim, 1.5, HL, ports=(3.6, 7.0))
    # the bow: paint, plates, name
    lerp = lambda i, y: tuple(BOW0[i][q] + (BOW4[i][q] - BOW0[i][q]) * y / 4 for q in (0, 1)) if y >= 0 else tuple(BOW0[i][q] + (BOWK[i][q] - BOW0[i][q]) * -y / KEEL for q in (0, 1))
    for sg, nm in ((-1, "S"), (1, "N")):
        p = S_.part(0, f"Wall_{nm}_0")
        F = []
        for i in range(4):
            look = (-.5, 0, sg)
            for y0, y1, k in BANDS:
                a, e, a1, e1 = lerp(i, y0), lerp(i + 1, y0), lerp(i, y1), lerp(i + 1, y1)
                F.append(([(a[0], y0, sg * a[1]), (e[0], y0, sg * e[1]), (e1[0], y1, sg * e1[1]), (a1[0], y1, sg * a1[1])], k, look))
            a, e = lerp(i, 0), lerp(i + 1, 0)
            for y0, y1, k in ((-KEEL, -.62, "hull_d"), (-.62, 0, "algae_d")):
                a, e, a1, e1 = lerp(i, y0), lerp(i + 1, y0), lerp(i, y1), lerp(i + 1, y1)
                skin(S_.part(0, "Hull_0"), [([(a[0], y0, sg * a[1]), (e[0], y0, sg * e[1]), (e1[0], y1, sg * e1[1]), (a1[0], y1, sg * a1[1])], k, look)])
            if i < 3:           # inside, and the top of the wall
                (x0, z0), (x1, z1) = ROOM[i], ROOM[i + 1]
                if sg > 0:
                    for u, v, k in ((.02, 1.2, trim[0]), (1.2, 1.29, trim[2]), (1.29, 3.97, trim[1])):
                        F.append(([(x0, u, z0), (x1, u, z1), (x1, v, z1), (x0, v, z0)], k, (.4, 0, -1)))
                    s(p, (x1 + .05, .03, z1 - .06), (x1 + .05, 3.9, z1 - .06), .14, "teal_d")["held"] = True
                else:
                    F.append(([(x0, .02, -z0), (x1, .02, -z1), (x1, 3.97, -z1), (x0, 3.97, -z0)], "hull_k", (.4, 0, 1)))
                L_, m0 = math.hypot(x1 - x0, z1 - z0), ((x0 + x1) / 2, (z0 + z1) / 2)
                n_ = Vector((-(z0 - z1), (x0 - x1))) / L_        # out of the hull
                yaw = -math.degrees(math.atan2(sg * (z1 - z0), x1 - x0))
                bev.box("COL_Wall_" + nm, (L_ + .3, 4.0, .5), (m0[0] + n_[0] * .25, 2.0, sg * (m0[1] + n_[1] * .25)), m("concrete"), S_.lv[0], bevel=0, rot_y=yaw)
            top = [lerp(i, 3.99), lerp(i + 1, 3.99)]
            q = [ROOM[min(i, 3)], ROOM[min(i + 1, 3)]]
            F.append(([(top[0][0], 3.985, sg * top[0][1]), (top[1][0], 3.985, sg * top[1][1])] + ([(q[1][0], 3.985, sg * q[1][1])] if q[1] != q[0] else []) + [(q[0][0], 3.985, sg * q[0][1])], "hull_k", (0, 1, 0)))
        skin(p, F)
        if sg < 0:              # name, hawse pipe and anchor, rust
            A, B = Vector((lerp(1, 2.6)[0], 0, -lerp(1, 2.6)[1])), Vector((lerp(2, 2.6)[0], 0, -lerp(2, 2.6)[1]))
            d = (A - B).normalized()
            n = Vector((0, 1, 0)).cross(d)
            n = n if n.z < 0 else -n
            Q = [Vector((lerp(i, y)[0], y, -lerp(i, y)[1])) for i, y in ((1, 2.1), (2, 2.1), (2, 3.3), (1, 3.3))]
            nn = (Q[2] - Q[0]).cross(Q[3] - Q[1]).normalized()
            nn = nn if nn.z < 0 else -nn
            text(p, "HALDEN", tuple(sum(Q, Vector()) / 4 + nn * .09), nn, .4, "white", .26, t=.03)
            h = Vector((lerp(3, 2.5)[0], 2.45, -lerp(3, 2.5)[1])) * .5 + Vector((lerp(2, 2.5)[0], 2.45, -lerp(2, 2.5)[1])) * .5
            u = Vector((-.8, -.25, -.6)).normalized()
            c(p, .34, .2, tuple(h + u * .02), "iron", 8, rot=(90 + 14, math.degrees(math.atan2(u.x, u.z)), 0))
            w = Vector((0, 1, 0)).cross(u).normalized()
            for a, e, t in ((h + u * .22, h + u * .22 - Vector((0, 1.5, 0)), .13), (h + u * .2 - Vector((0, 1.45, 0)) - w * .6, h + u * .24 - Vector((0, 1.45, 0)) + w * .6, .2),
                            (h + u * .2 - Vector((0, 1.45, 0)) - w * .6, h + u * .16 - Vector((0, 1.02, 0)) - w * .72, .15), (h + u * .2 - Vector((0, 1.45, 0)) + w * .6, h + u * .16 - Vector((0, 1.02, 0)) + w * .72, .15)):
                s(p, tuple(a), tuple(e), t, "iron")["held"] = True
    # chain locker: the flat wall in front of the stem
    p = S_.part(0, "Wall_W_0")
    F = [([(-5.3, u, -1.6), (-5.3, u, 1.6), (-5.3, v, 1.6), (-5.3, v, -1.6)], k, (1, 0, 0)) for u, v, k in ((.02, 3.97, "teal_d"),)]
    skin(p, F)
    col(S_.lv[0], "Wall_W", (.5, 4, 3.4), (-5.55, 2, 0))
    S_.bulkhead(trim, "HOLD 1")
    S_.floor0(boards(ROOM + [(-5.3, 0)], HL, 5, ("deck_d", "deck", "wood_d"), .55), [(1.5, HL, HW), (-1.95, 1.5, 6.0), (-4.1, -1.95, 4.7), (-5.5, -4.1, 2.9)])
    q, cols = S_.part(0, "Room_0"), S_.lv[0]
    # the desk where everybody was written down
    bl(q, (3.0, 1.02, .75), (3.6, .52, 4.1), "wood")
    bl(q, (3.16, .08, .92), (3.6, 1.06, 4.1), "wood_l")
    for a in (-1, 0, 1):
        bl(q, (.86, .66, .04), (3.6 + a, .52, 3.72), "teal")
    block(cols, "Desk", 3.1, 1.1, .9, 3.6, 0, 4.1)
    for i, (x, w, k) in enumerate(((2.5, .5, "paper"), (2.62, .5, "white"), (3.9, .62, "leather"))):
        bl(q, (w, .04 if k != "leather" else .1, .36), (x, 1.11 + (.0, .025, .035)[i], 4.05), k, rot_y=8 * i - 6)
    lantern(q, 4.75, 1.1, 4.15, s_=1.3)
    c(q, .09, .2, (3.2, 1.19, 4.2), "teal", 6)
    nw = Side(S_.part(0, "Wall_N_0"), "z", -1, HI)
    nw.relief([(rc(4.5, 2.95, 4.6, .8), "hull")], .22)
    text(nw.r, "BOARDING", nw.at(4.5, 2.95, .22), nw.n, .34, "white", .24)
    c(nw.r, .36, .1, nw.at(7.55, 2.95, .06), "white", 12, "z")["held"] = True
    nw.many([(bar(7.55, 2.95, 7.55, 3.2, .05), "iron"), (bar(7.55, 2.95, 7.72, 2.86, .05), "iron")], .13)
    # the queue: posts and a rope that nobody stands at any more
    P = [(1.5, -3.6), (1.5, -2.2), (1.5, -.8), (1.5, .6)]
    for x, z in P:
        c(q, .17, .06, (x, .075, z), "brass", 8)
        c(q, .035, .92, (x, .49, z), "brass", 6)
        c(q, .06, .08, (x, .96, z), "brass", 6)
    for (x, z), (x1, z1) in zip(P, P[1:]):
        tube(q, [(x, .86, z), (x, .68, (z + z1) / 2), (x1, .86, z1)], .035, "red", 5)["held"] = True
    block(cols, "Rope", .16, .9, 4.3, 1.5, 0, -1.5)
    # luggage up to the ceiling, every piece with a number
    g = random.Random(4)
    ks = ("leather", "canvas_d", "blue", "leather_d", "red", "olive", "teal")
    for j in range(4):
        x = 5.85
        while x < 7.9 - j * .28:
            w = g.uniform(.55, .85)
            suitcase(q, x + w / 2 + j * .1, .01 + j * .445, 5.75 + g.uniform(-.06, .06), g.uniform(-2, 2), g.choice(ks), w - .06, .44, .5 - j * .03)
            skin(q, [([(x + w / 2 + j * .1 + a, .22 + j * .445 + e, 5.4) for a, e in ((-.07, -.05), (.07, -.05), (.07, .06), (-.07, .06))], "paper", (0, 0, -1))])
            x += w
    block(cols, "Luggage", 2.35, 1.8, .75, 6.95, 0, 5.75)
    for i, (x, z, yaw, k) in enumerate(((7.2, -5.9, 12, "leather"), (6.4, -6.0, -8, "blue"), (7.3, -5.3, 80, "canvas_d"))):
        suitcase(q, x, .01, z, yaw, k, .7, .5, .26)
    block(cols, "Luggage", 1.7, .5, 1.1, 6.95, 0, -5.75)
    vests(S_.part(0, "Inner_E_0"), (-5.6, -4.7, -3.8, -2.9), HL - .4)
    # benches along the bow, one passenger still waits, with a ticket
    for sg in (1, -1):
        for i in range(3):
            yaw = sg * 30 if sg > 0 else 150
            g_ = put(q, -1.35, 0, sg * 4.55, 180 + sg * 30 if sg < 0 else 30)
        bl(g_, (2.6, .08, .46), (0, .46, 0), "wood")
        for a in (-1, 1):
            bl(g_, (.08, .44, .4), (a, .22, 0), "iron")
        block(cols, "Bench", 2.6, .5, .46, -1.35, 0, sg * 4.55, 30 if sg > 0 else 150)
    t = put(q, -1.1, .5, 4.4, 30)
    bl(t, (.24, .28, .2), (0, .13, 0), "wood_l")
    bl(t, (.22, .2, .2), (0, .36, 0), "wood_l")
    for a in (-1, 1):
        bl(t, (.08, .08, .05), (a * .1, .48, 0), "wood")
        bl(t, (.09, .09, .22), (a * .08, .05, -.17), "wood")
        bl(t, (.03, .03, .02), (a * .05, .39, -.11), "iron")
    bl(t, (.16, .1, .02), (.02, .2, -.115), "white", rot=(0, 0, 8))
    # chain locker: the anchor chain in a heap, two links go up to the windlass
    for i, (x, z, R, h) in enumerate(((-4.0, -.1, .85, .13), (-4.05, .05, .74, .26), (-3.95, 0, .6, .39), (-4.05, -.05, .46, .52))):
        hoop(q, R, .13, (x, h, z), "iron" if i % 2 else "steel_d", 10, 4)
    for i in range(7):
        s(q, (-4.0 - .07 * (i % 2), .6 + .48 * i, -.05 * (i % 2)), (-4.0, 1.12 + .48 * i, 0), .16 if i % 2 else .1, "iron", .1 if i % 2 else .16)["held"] = True
    block(cols, "Chain", 1.8, .8, 1.8, -4.0, 0, 0)
    bulbs(q, (-4.4, 3.0, 3.1), (1.4, 3.2, 6.3), 6, .25)

    # ---- the deck of the bow
    S_.floor1(boards([(x + .1, z - .1) for x, z in BOW4], HL, 9, DECK, .5), None, [(1.5, HL, HW), (-2.0, 1.5, 6.6), (-5.0, -2.0, 5.3), (-7.1, -5.0, 3.1), (-7.8, -7.1, 1.0)])
    S_.bulwark("S", 1.5, HL)
    S_.bulwark("N", 1.5, HL)
    for sg, nm in ((-1, "S"), (1, "N")):
        p, F = S_.part(1, f"Rail_{nm}"), []
        B5 = [(1.5, 7.0), (-2.05, 6.42), (-5.2, 4.62), (-7.42, 2.2), (-8.5, 0.0)]
        h5 = [4.96, 5.0, 5.12, 5.3, 5.42]
        In = [(1.5, 6.84), (-1.98, 6.26), (-5.05, 4.46), (-7.2, 2.1), (-8.24, 0.0)]
        for i in range(4):
            a, e, a1, e1, q0, q1 = lerp(i, 3.985), lerp(i + 1, 3.985), B5[i], B5[i + 1], In[i], In[i + 1]
            F += [([(a[0], 3.985, sg * a[1]), (e[0], 3.985, sg * e[1]), (e1[0], h5[i + 1], sg * e1[1]), (a1[0], h5[i], sg * a1[1])], "hull_w", (-.5, 0, sg)),
                  ([(q0[0], 4.02, sg * q0[1]), (q1[0], 4.02, sg * q1[1]), (q1[0], h5[i + 1], sg * q1[1]), (q0[0], h5[i], sg * q0[1])], "hull_w", (.5, 0, -sg)),
                  ([(a1[0] - .05, h5[i] + .05, sg * (a1[1] + .02 * (i > 0))), (e1[0] - (.05 if i < 3 else 0), h5[i + 1] + .05, sg * (e1[1] + .02 * (i < 3))), (q1[0] + .08, h5[i + 1] + .05, sg * max(0, q1[1] - .08)), (q0[0] + .08, h5[i] + .05, sg * (q0[1] - .08))], "wood", (0, 1, 0)),
                  ([(a1[0] - .05, h5[i] + .05, sg * (a1[1] + .02 * (i > 0))), (e1[0] - (.05 if i < 3 else 0), h5[i + 1] + .05, sg * (e1[1] + .02 * (i < 3))), (e1[0], h5[i + 1] - .06, sg * e1[1]), (a1[0], h5[i] - .06, sg * a1[1])], "wood_d", (-.5, 0, sg)),
                  ([(q0[0] + .08, h5[i] + .05, sg * (q0[1] - .08)), (q1[0] + .08, h5[i + 1] + .05, sg * max(0, q1[1] - .08)), (q1[0], h5[i + 1] - .06, sg * q1[1]), (q0[0], h5[i] - .06, sg * q0[1])], "wood_d", (.5, 0, -sg))]
            L_ = math.hypot(q1[0] - q0[0], q1[1] - q0[1])
            yaw = -math.degrees(math.atan2(sg * (q1[1] - q0[1]), q1[0] - q0[0]))
            bev.box("COL_Rail", (L_ + .1, 1.2, .3), ((q0[0] + q1[0]) / 2 - .08, 4.6, sg * ((q0[1] + q1[1]) / 2 + .1)), m("concrete"), S_.lv[1], bevel=0, rot_y=yaw)
        skin(p, F)
    q, cols = S_.part(1, "Deck_1"), S_.lv[1]
    # windlass with both chains
    bl(q, (1.1, .22, 3.3), (-1.7, 4.1, 0), "iron")
    c(q, .3, 2.9, (-1.7, 4.68, 0), "steel_d", 10, "z")
    for z in (-1.1, 1.1):
        c(q, .52, .3, (-1.7, 4.68, z), "hull", 10, "z")
        c(q, .36, .42, (-1.7, 4.68, z), "iron", 8, "z")
    for z in (-1.5, 0, 1.5):
        bl(q, (.8, .95, .16), (-1.7, 4.62, z), "teal_d")
    bl(q, (.6, .7, .55), (-1.1, 4.45, .55), "teal")
    block(cols, "Windlass", 1.3, 1.2, 3.4, -1.6, 4, 0)
    for sg in (-1, 1):
        A, E_ = Vector((-2.2, 4.62, sg * 1.1)), Vector((-3.6, 4.06, sg * 2.6))
        for i in range(8):
            s(q, tuple(A.lerp(E_, i / 8)), tuple(A.lerp(E_, (i + 1.2) / 8)), .15 if i % 2 else .08, "iron", .08 if i % 2 else .15)["held"] = True
        c(q, .3, .1, (-3.7, 4.05, sg * 2.7), "iron", 8)
        block(cols, "Chain", .5, .3, 2.0, -2.95, 4, sg * 1.9, 43 * sg)
        bitts(q, cols, 3.4, 4, sg * 5.9)
    # where the harpoon stands
    flat(q, [(disc(-5.5, 0, 1.35, 16), "steel_d")], 4.032)
    flat(q, [(z_, "hazard") for z_ in arc(-5.5, 0, 1.2, .14, 0, 2 * math.pi, 16)], 4.044)
    # foremast with a crow's nest: somebody hung up a lamp for the ship that was to come
    M = (4.6, 0.0)
    c(q, .26, 6.6, (M[0], 7.3, M[1]), "hull_w", 8, r2=.15)
    c(q, .44, .5, (M[0], 4.24, M[1]), "iron", 8, r2=.3)
    rev(q, [(8.55, .2), (8.62, .74), (8.68, .74), (9.4, .8), (9.4, .72), (8.72, .66)], (M[0], 0, M[1]), "hull white", 10, tone=lambda k, i: 1 if k in (3, 4) else 0)
    lantern(q, M[0] - .76, 9.36, M[1], "glow_red", 1.5)
    ladder(q, M[0] - .3, M[1], 4.1, 8.7, "iron", "z", .4, .42)
    bl(q, (.12, .12, 3.2), (M[0], 9.95, 0), "wood")
    c(q, .1, .16, (M[0], 10.62, M[1]), "brass", 6)
    s(q, (M[0], 10.6, 0), (M[0], 11.15, 0), .04, "iron")
    for z in (-1.5, 1.5):
        s(q, (M[0], 9.95, z), (M[0] + 1.8, 5.0, z * 4.5), .035, "iron")["held"] = True
    block(cols, "Mast", .8, 4, .8, M[0], 4, M[1])
    # a bell, crates to sit on, a chess game, a paddling pool as rain barrel
    bl(q, (.1, 1.5, .1), (1.4, 4.75, -.5), "wood")
    bl(q, (.1, 1.5, .1), (1.4, 4.75, .5), "wood")
    bl(q, (.16, .12, 1.3), (1.4, 5.5, 0), "wood_d")
    rev(q, [(5.02, .26), (5.1, .2), (5.32, .15), (5.4, .03)], (1.4, 0, 0), "brass", 8)
    s(q, (1.4, 5.38, 0), (1.4, 5.5, 0), .05, "iron")
    block(cols, "Bell", .3, 1.5, 1.3, 1.4, 4, 0)
    table(q, cols, 6.9, 4, 3.6, .9, .9, 0, "wood_l", .7)
    flat(q, chequer(6.6, 7.2, 3.3, 3.9, ("white", "iron"), .15), 4.712)
    for i, (x, z, k) in enumerate(((6.68, 3.38, "white"), (6.98, 3.52, "white"), (7.12, 3.82, "iron"), (6.82, 3.67, "iron"))):
        c(q, .035, .14 + .05 * (i % 2), (x, 4.77, z), k, 5, r2=.015)
    chair(q, cols, 6.9, 4, 2.65, 180, "teal", 3)
    chair(q, cols, 6.9, 4, 4.6, 0, "red", 3)
    tubs = (6.6, -4.4)
    rev(q, [(4.02, 1.0), (4.4, 1.08), (4.46, 1.0), (4.4, .92), (4.3, .9)], (tubs[0], 0, tubs[1]), "sky pink", 12, tone=lambda k, i: i % 2 if k < 3 else 0)
    flat(q, [(disc(tubs[0], tubs[1], .93, 12), "teal")], 4.33)
    for a, e in ((.2, .3), (-.35, -.1)):
        bl(q, (.2, .12, .13), (tubs[0] + a, 4.37, tubs[1] + e), "banana", rot_y=30 + a * 200)
        bl(q, (.1, .1, .09), (tubs[0] + a - .06, 4.47, tubs[1] + e), "banana")
    block(cols, "Pool", 2.0, .45, 2.0, tubs[0], 4, tubs[1])
    hang(q, (4.6, 6.4, 0.2), (4.6, 6.4, 6.7), [(.1, .8, 1.0, "white"), (.25, .5, .7, "coral"), (.36, 1.3, 1.2, "cloth_b"), (.6, .5, .6, "white"), (.72, .9, 1.0, "banana")], 3, "z")
    bl(q, (.1, 2.6, .1), (4.6, 5.3, 6.75), "wood_d")


def curtain(p, x, z0, z1, y0, y1, key, seed=0):
    """Blanket on a line along z, in folds, seen from -x."""
    n = max(3, round((z1 - z0) / .3))
    F = []
    P = [(x + (.06 if i % 2 else -.06), z0 + (z1 - z0) * i / n) for i in range(n + 1)]
    for (xa, za), (xb, zb) in zip(P, P[1:]):
        F.append(([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], key, (-1, 0, 0)))
        F.append(([(xa + .012, y0, za), (xb + .012, y0, zb), (xb + .012, y1, zb), (xa + .012, y1, za)], key, (1, 0, 0)))
    skin(p, F)
    s(p, (x, y1, z0 - .05), (x, y1, z1 + .05), .05, "iron")["held"] = True


def rounds(sd, spots, t=.02):
    """Children's drawings: [(a, y, kind)] on a wall."""
    sd.relief([([(a - .26, y - .2), (a + .27, y - .17), (a + .25, y + .21), (a - .28, y + .18)], "paper") for a, y, _ in spots], t)
    F = []
    for a, y, k in spots:
        if k == 0:              # a ship
            F += [([(a - .18, y - .02), (a + .18, y - .02), (a + .12, y - .1), (a - .12, y - .1)], "red"), (rc(a, y + .05, .1, .1), "teal")]
        elif k == 1:            # the sun
            F += [(disc(a + .06, y + .05, .08, 7), "banana"), (rc(a, y - .11, .4, .05), "teal")]
        else:                   # a family
            F += [(rc(a + q, y - .02 - d, .05, .2 - 2 * d), kk) for q, d, kk in ((-.13, 0, "blue"), (-.03, 0, "red"), (.07, .03, "green"), (.15, .05, "banana"))]
    sd.many(F, t + .012)


def kingpost(p, x, z, h=9.2, key="hull_w"):
    c(p, .24, h - 4, (x, 4 + (h - 4) / 2, z), key, 8, r2=.17)
    c(p, .42, .4, (x, 4.19, z), "iron", 8, r2=.28)
    c(p, .3, .12, (x, h, z), "iron", 8)


def hatch(p, cols, x0, x1, hz, key="teal", y=4.0):
    """Cargo hatch: coaming, wooden boards, a tarpaulin over a part of it. Top at y + .9."""
    xm, w = (x0 + x1) / 2, x1 - x0
    bl(p, (w, .84, 2 * hz), (xm, y + .42, 0), "hull_k")
    for a in range(round(w / 1.5) + 1):
        bl(p, (.09, .7, .1), (x0 + .1 + (w - .2) * a / round(w / 1.5), y + .38, -hz - .04), "hull")
    bl(p, (w + .24, .1, 2 * hz + .24), (xm, y + .8, 0), "hull")
    n = round(w / .75)
    flat(p, [(rect(x0 + w * i / n, x0 + w * (i + 1) / n, -hz, hz), ("wood", "wood_l", "wood_d")[(i * 7) % 3]) for i in range(n)], y + .9)
    block(cols, "Hatch", w + .2, .9, 2 * hz + .2, xm, y, 0)


@building("Ship_HoldA", (17, 9.4, 14), 9000, draft=KEEL)
def Ship_HoldA(r):
    """Sleeping berths: forty people moved in for one night and stayed."""
    S_ = Ship(r)
    trim = ("teal_d", "cream", "hazard")
    sd = S_.side(ports=(-7.4, -5.4, 7.6), lit=(1,), seed=11, mend_=((-6.4, 1.5, 1.1),))
    text(sd.r, "MS HALDEN", sd.at(2.4, 2.02, .036), sd.n, .7, "white", .27)
    nw = S_.north(trim, ports=(-7.4, 5.3, 7.4))
    S_.bulkhead(trim, "HOLD 2")
    S_.floor0(planks(-HL, HL, -HI, HI, 12, ("deck_d", "deck", "wood_d"), .55))
    hole = stair(S_, 0, "e", -3.0, 4.42)
    q, cols = S_.part(0, "Room_0"), S_.lv[0]
    # berths along the southern side, blankets between them
    cs_ = ("cloth_b", "coral", "banana_d", "teal", "cloth_r", "violet", "olive", "sky_d")
    for i, x in enumerate((-7.4, -5.0, -2.6, -.2, 2.2, 4.6)):
        bunk(q, cols, x, 0, -5.4, 180, cs_[i], cs_[(i * 3 + 1) % 8] if i != 3 else None, i)
        if i < 5:
            curtain(q, x + 1.2, -6.4, -4.7, .35, 2.1, ("canvas", "pink", "cloth_w", "mint", "canvas_d")[i], i)
        suitcase(q, x + (.2 if i % 2 else -.15), .01, -4.12, 10 * (i % 3) - 10, ("leather", "blue", "red", "canvas_d", "olive", "leather_d")[i], .56, .4, .2, i % 2 == 1)
    for z in (-4.62,):
        s(q, (-8.4, 2.12, z), (5.9, 2.12, z), .05, "iron")["held"] = True
    bulbs(q, (-8.4, 2.55, -4.2), (0, 2.6, -4.0), 8, .22, ("glow_amber", "glow_amber", "glow_white"))
    bulbs(q, (0, 2.6, -4.0), (8.0, 2.6, -4.2), 8, .22, ("glow_amber", "glow_amber", "glow_white"))
    c(q, .07, 2.7, (0, 1.35, -4.0), "teal_d", 6)
    # the corner of a family: a big bed, a cradle, a stove, drawings on the wall
    rug(q, 4.6, 7.4, 1.9, 4.1, .02, ("cloth_r", "cream"))
    cot(q, cols, 5.2, 0, 5.4, 0, "cloth_r", 1.3, 2)
    bl(q, (.6, .42, .9), (6.9, .3, 5.7), "wood_l")
    bl(q, (.5, .12, .78), (6.9, .5, 5.7), "white")
    for e in (-.42, .42):
        bl(q, (.76, .12, .06), (6.9, .06, 5.7 + e), "wood_d")
    bl(q, (.66, .34, .06), (6.9, .6, 6.14), "wood_l")
    block(cols, "Cradle", .75, .7, 1.0, 6.9, 0, 5.75)
    rounds(nw, [(4.6, 1.75, 0), (5.35, 1.85, 2), (6.2, 1.72, 1), (6.9, 1.9, 0)], .03)
    pit = (7.55, 2.6)
    c(q, .3, .8, (pit[0], .4, pit[1]), "iron", 8)
    c(q, .34, .06, (pit[0], .8, pit[1]), "steel_d", 8)
    c(q, .08, 3.1, (pit[0] + .1, 2.35, pit[1] + .1), "iron", 6)
    bx(q, (.05, .2, .26), (pit[0] - .29, .42, pit[1]), "glow_amber")
    c(q, .14, .18, (pit[0] - .08, .91, pit[1] - .08), "teal", 7)
    block(cols, "Stove", .65, 1.0, .65, pit[0], 0, pit[1])
    # the club room between the stairs and the aisle: a door on two barrels, cards, tea, six seats, no two alike
    x, z = -.6, 2.35
    for a in (-.65, .65):
        c(q, .27, .7, (x + a, .35, z), "blue", 8)
        c(q, .28, .06, (x + a, .5, z), "white", 8)
    bl(q, (2.1, .07, .84), (x, .72, z), "teal")
    for a in (-.5, .5):
        bl(q, (.8, .02, .5), (x + a, .757, z), "teal_d")
    block(cols, "Table", 2.1, .76, .84, x, 0, z)
    for i, (a, e, yaw) in enumerate(((-.3, .1, 10), (-.1, -.15, 60), (.15, .1, -20), (.6, -.1, 80))):
        bl(q, (.12, .014, .17), (x + a, .775, z + e), "white" if i % 2 else "paper", rot_y=yaw)
    c(q, .1, .16, (x + .8, .83, z + .15), "coral", 7)
    lantern(q, x, .76, z + .2)
    for i, (a, e, yaw, k, kind) in enumerate(((-.7, -.8, 180, "wood_l", 1), (.7, -.8, 180, "red", 3), (-1.5, 0, 90, "olive", 0))):
        chair(q, None, x + a, 0, z + e, yaw, k, kind)
    block(cols, "Seat", 2.0, .5, .42, x, 0, z - .8)
    block(cols, "Seat", .44, .5, .44, x - 1.5, 0, z)
    for i, (x, k) in enumerate(((2.6, "teal"), (3.85, "coral"))):
        cot(q, cols, x, 0, 2.2, 0, k, .86, 20 + i)
    bl(q, (.3, .42, .4), (3.22, .21, 2.9), "box_y")
    block(cols, "Crate", .4, .5, 1.96, 3.22, 0, 2.2)
    lantern(q, 3.22, .41, 2.9)
    # one stroke for every day of waiting
    D = [(bar(-1.75 - .62 * (i // 10) - .1 * (i % 5) if i % 5 < 4 else -1.7 - .62 * (i // 10), 1.62 + .42 * ((i // 5) % 2), -1.75 - .62 * (i // 10) - .1 * (i % 5) if i % 5 < 4 else -2.12 - .62 * (i // 10), 1.92 + .42 * ((i // 5) % 2), .035), "teal_d") for i in range(57)]
    ew = Side(S_.part(0, "Inner_E_0"), "x", -1, HL - .4)
    ew.many(D[::5] + D[1::5] + D[2::5] + D[3::5], .012)
    ew.many(D[4::5], .024)
    vests(S_.part(0, "Inner_E_0"), (3.4, 4.3, 5.2, 6.0), HL - .4)
    # by the stairs: a wash stand and the shelf where everybody kept one thing
    bl(q, (1.7, .08, .42), (-6.9, .5, 6.2), "wood")
    for y in (.95, 1.4, 1.85):
        bl(q, (1.7, .06, .4), (-6.9, y, 6.2), "wood")
    for a in (-.86, .86):
        bl(q, (.07, 2.1, .42), (-6.9 + a, 1.05, 6.2), "wood_d")
    g = random.Random(8)
    for y in (.54, .98, 1.43, 1.88):
        x_ = -7.6
        while x_ < -6.25:
            w = g.uniform(.12, .3)
            h_ = g.uniform(.14, .32)
            bl(q, (w, h_, .22), (x_ + w / 2, y + h_ / 2 - .03, 6.15), g.choice(("red", "teal", "banana", "cream", "violet", "blue", "brass", "coral")))
            x_ += w + g.uniform(.06, .22)
    block(cols, "Shelf", 1.8, 2.1, .5, -6.9, 0, 6.2)
    table(q, cols, -5.35, 0, 6.1, .8, .6, 0, "wood_l", .8)
    rev(q, [(.8, .12), (.93, .26), (.95, .22), (.86, .1)], (-5.35, 0, 6.05), "white", 9)
    nw.relief([(disc(-5.35, 1.75, .3, 10), "brass")], .05)
    nw.many([(disc(-5.35, 1.75, .24, 10), "glass")], .062)
    armz = 2.6
    chair(q, cols, -6.9, 0, armz, 215, "violet", 2)
    c(q, .24, .5, (-6.0, .25, armz + .5), "wood", 8)
    bl(q, (.2, .05, .28), (-6.0, .51, armz + .5), "red", rot_y=20)
    block(cols, "Stool", .5, .5, .5, -6.0, 0, armz + .5)
    rug(q, -7.7, -5.4, 1.5, 2.1, .02, ("teal", "banana_d"))

    # ---- deck
    S_.floor1(planks(-HL, HL, -HW + .1, 4.42, 22, DECK) + planks(-HL, hole[0], 4.42, HW - .1, 23, DECK) + planks(hole[1], HL, 4.42, HW - .1, 24, DECK) + [(rect(hole[0], hole[1], hole[3], HW - .1), "deck")], hole)
    S_.bulwark("S", gaps_=(-4.0,))
    S_.bulwark("N")
    q, cols = S_.part(1, "Deck_1"), S_.lv[1]
    guard(S_.part(1, "Guard_1"), cols, [(-3.06, 4.36), (2.4, 4.36)], 4.0)
    for x_ in (3.55,):
        bl(q, (.1, 2.0, .1), (x_, 5.0, 4.34), "hazard")
        bl(q, (.1, 2.0, .1), (x_, 5.0, 6.62), "hazard")
        bl(q, (.12, .3, 2.5), (x_, 6.0, 5.48), "hazard")
        text(q, "BERTHS", (x_ - .07, 6.0, 5.48), (-1, 0, 0), .17, "iron", .24)
        block(cols, "Post", .12, 2, .12, x_, 4, 4.34)
        block(cols, "Post", .12, 2, .12, x_, 4, 6.62)
    hatch(q, cols, -3.6, 5.2, 2.3)
    # on the hatch: the football field of the children, a table tennis table with one bat
    L_ = [(rc(.8 - 2.2, 0, .08, 3.8), "white"), (rc(.8 + 2.2, 0, .08, 3.8), "white"), (rc(.8, 1.9, 4.48, .08), "white"), (rc(.8, -1.9, 4.48, .08), "white"), (rc(.8, 0, .08, 3.72), "white")]
    flat(q, L_, 4.912)
    flat(q, [(z_, "white") for z_ in arc(.8, 0, .7, .08, .1, 2 * math.pi + .1, 12)], 4.924)
    rev(q, [(4.9, .05), (4.96, .13), (5.06, .16), (5.16, .11), (5.2, .02)], (2.1, 0, -.9), "white iron", 7, tone=lambda k, i: (i + k) % 3 == 0)
    # king posts with the boom laid down over the hatch
    for z in (-1.7, 1.7):
        kingpost(q, -7.3, z)
        block(cols, "Post", .8, 5, .8, -7.3, 4, z)
    bl(q, (.3, .3, 4.2), (-7.3, 8.6, 0), "hull_w")
    s(q, (-7.0, 5.5, 0), (4.3, 6.5, 0), .2, "hazard")["held"] = True
    bl(q, (.5, .7, 3.4), (-7.3, 5.3, 0), "hull_w")
    bl(q, (.16, 1.7, .16), (4.3, 5.7, 0), "iron")
    s(q, (-7.1, 8.6, 0), (4.3, 6.6, 0), .035, "iron")["held"] = True
    hang(q, (-6.9, 7.7, -1.7), (7.9, 7.7, -1.7), [(.04, .7, .9, "cloth_r"), (.12, 1.5, 1.3, "white"), (.25, .5, .6, "banana"), (.31, .6, 1.0, "blue"), (.42, .5, .55, "white"), (.47, .5, .55, "pink"), (.55, 1.7, 1.3, "mint"), (.72, .6, .9, "coral"), (.8, .9, 1.0, "white")], 5)
    bl(q, (.14, 3.8, .14), (7.9, 5.9, -1.7), "wood_d")
    block(cols, "Post", .2, 3.8, .2, 7.9, 4, -1.7)
    # the sun deck
    for i, (x_, yaw, k) in enumerate(((-.9, 176, "red"), (.6, 184, "teal"), (3.4, 172, "banana_d"), (4.8, 186, "blue"))):
        deckchair(q, cols, x_, 4, -5.0 - .15 * (i % 2), yaw, k)
    table(q, cols, 2.0, 4, -5.3, .55, .55, 0, "white", .5)
    c(q, .05, .2, (1.9, 4.59, -5.3), "green", 6)
    c(q, .05, .12, (2.15, 4.55, -5.2), "coral", 6)
    # umbrella
    P_ = (6.75, -4.7)
    c(q, .05, 2.3, (P_[0], 5.15, P_[1]), "white", 6)
    c(q, .34, .1, (P_[0], 4.06, P_[1]), "iron", 8)
    rev(q, [(6.0, 1.3), (6.45, .5), (6.6, .02)], (P_[0], 0, P_[1]), "coral white", 10, tone=lambda k, i: i % 2)
    cot(q, cols, P_[0] + .1, 3.96, P_[1] - .7, 90, "sky", .8, 9)
    block(cols, "Umbrella", .5, 1.0, .5, P_[0], 4, P_[1])
    cowl(q, cols, 7.3, 4, 3.0, 1.5, .42, "hull_w", 215)
    cowl(q, cols, 5.9, 4, 5.9, 1.5, .42, "hull_w", 215)
    bitts(q, cols, -6.6, 4, -6.0)
    planter(q, cols, -6.2, 4, 5.8, 3.0, .9, 3, "tomato")


@building("Ship_HoldB", (17, 12.4, 14), 9000, draft=KEEL)
def Ship_HoldB(r):
    """The big room: a cinema made of a bed sheet, one long table, a kitchen."""
    S_ = Ship(r)
    trim = ("violet_d", "cream", "coral")
    sd = S_.side(door=-4.5, ports=(-7.4, -1.6, .6, 2.8, 5.0, 7.2), lit=(1, 2, 3), seed=17, mend_=((6.1, 1.3, .9),))
    nw = S_.north(trim, ports=(-3.3, 7.6))
    S_.bulkhead(trim, "ENGINE")
    S_.floor0(planks(-HL, HL, -HI, HI, 32, ("deck_d", "deck", "wood_d"), .55))
    q, cols = S_.part(0, "Room_0"), S_.lv[0]
    # cinema: the sheet still glows, the film ran out
    nw.on(q).box(2.6, 3.3, 4.6, .09, .09, "wood_d", .34)["held"] = True
    skin(q, [([(.5, 1.0, 6.1), (4.7, 1.0, 6.1), (4.75, 3.28, 6.12), (.45, 3.28, 6.12)], "white", (0, 0, -1)), ([(.85, 1.25, 6.07), (4.35, 1.25, 6.07), (4.35, 3.05, 6.09), (.85, 3.05, 6.09)], "glow_beam", (0, 0, -1))])
    text(q, "THE END", (2.6, 2.15, 6.05), (0, 0, -1), .3, "iron", .2)
    rows = [(3.9, ((.6, "red", 0), (1.5, "wood", 1), (2.35, "olive", 2), (3.5, "wood_l", 0), (4.4, "blue", 3))), (2.75, ((.7, "teal", 3), (1.7, "coral", 0), (2.6, "wood_l", 0), (3.5, "white", 1), (4.4, "violet", 2)))]
    for z, seats in rows:
        for x, k, kind in seats:
            chair(q, None, x, 0, z, 180, k, kind)
        block(cols, "Seats", 4.6, .55, .7, 2.55, 0, z - .02)
    table(q, cols, 6.4, 0, 1.75, .6, .6, 0, "wood_d", .95)
    bl(q, (.34, .3, .5), (6.4, 1.09, 1.75), "steel_d", rot_y=-42)
    for a, y in ((-.06, 1.42), (.2, 1.42)):
        c(q, .17, .05, (6.4 + a, y, 1.75 + a), "iron", 9, rot=(90, 48, 0))["held"] = True
    c(q, .07, .16, (6.2, 1.12, 1.98), "brass", 7, rot=(90, -42, 0))
    bl(q, (.5, .45, .5), (7.7, .225, 5.9), "banana_d")                        # popcorn
    bl(q, (.4, .1, .4), (7.7, .48, 5.9), "banana")
    block(cols, "Crate", .5, .5, .5, 7.7, 0, 5.9)
    ew = Side(S_.part(0, "Inner_E_0"), "x", -1, HL - .4)
    for z, k, k2 in ((2.5, "violet", "pink"), (3.9, "teal", "banana"), (5.3, "red", "cream")):       # film posters
        ew.relief([(rc(z, 2.2, 1.0, 1.4), k)], .05)
        ew.many([(disc(z, 2.35, .33, 9), k2), (rc(z, 1.68, .8, .16), "white")], .062)
        ew.many([([(z - .2, 2.2), (z + .2, 2.2), (z, 2.62)] if k != "teal" else [(z - .3, 2.26), (z + .3, 2.26), (z + .2, 2.12), (z - .2, 2.12)], k)], .074)
    ew.relief([(rc(-4.2, 2.0, 2.6, 1.3), "wood")], .06)            # who cooks today
    ew.many([(rc(-5.2 + .52 * i, 2.1 - .16 * (i % 2), .36, .46), ("paper", "white", "banana", "paper", "sky")[i]) for i in range(5)], .072)
    # kitchen in the north-west
    k_ = -6.2
    bl(q, (3.6, .88, .72), (k_, .44, 6.05), "teal")
    bl(q, (3.7, .07, .8), (k_, .9, 6.03), "wood_l")
    for i in range(4):
        skin(q, [([(k_ - 1.7 + .88 * i, .12, 5.67), (k_ - .92 + .88 * i, .12, 5.67), (k_ - .92 + .88 * i, .78, 5.67), (k_ - 1.7 + .88 * i, .78, 5.67)], "teal_d", (0, 0, -1))])
    bl(q, (1.0, .06, .6), (k_ - 1.0, .95, 6.03), "iron")
    pots(q, k_ - 1.22, .97, 6.05, ("coral", "steel"), .17)
    bl(q, (.5, .1, .34), (k_ + 1.2, .97, 6.0), "wood")
    bl(q, (.2, .1, .1), (k_ + 1.2, 1.06, 6.0), "salmon")
    c(q, .13, .16, (k_ + .4, 1.0, 6.1), "white", 8)
    nw.relief([(rc(k_, 2.1, 3.2, .07), "wood")], .3)
    for i in range(7):
        c(q, .075, .2, (k_ - 1.4 + .46 * i, 2.22, 6.32), ("red", "banana", "green", "teal", "white", "coral", "violet")[i], 6)
    block(cols, "Kitchen", 3.7, .95, .85, k_, 0, 6.05)
    table(q, cols, k_ + .2, 0, 3.3, 1.7, .8, 0, "wood", .86)
    c(q, .3, .28, (k_ - .1, .98, 3.3), "steel", 9)
    bl(q, (.22, .1, .16), (k_ + .75, .9, 3.2), "wood_l")
    for i in range(3):
        c(q, .05, .07, (k_ + .55 + .1 * i, .88, 3.5), "poppy", 6)
    # the long table, set for everybody
    X = (-1.6, 6.8)
    table(q, None, 2.6, 0, -5.2, X[1] - X[0], 1.0, 0, "wood", .76)
    skin(q, [([(X[0], .775, -5.46), (X[1], .775, -5.46), (X[1], .775, -4.94), (X[0], .775, -4.94)], "cream", (0, 1, 0))])
    block(cols, "Table", X[1] - X[0], .76, 1.0, 2.6, 0, -5.2)
    for sg in (-1, 1):
        bl(q, (7.6, .07, .36), (2.6, .45, -5.2 + sg * .9), "wood_l")
        for a in (-3.2, 0, 3.2):
            bl(q, (.08, .43, .3), (2.6 + a, .215, -5.2 + sg * .9), "wood_d")
        block(cols, "Bench", 7.6, .48, .36, 2.6, 0, -5.2 + sg * .9)
    for i in range(8):
        for sg in (-1, 1):
            x = -1.0 + 1.03 * i
            c(q, .15, .03, (x, .785, -5.2 + sg * .35), "white" if (i + (sg > 0)) % 3 else "sky", 8)
            if (i * 2 + sg) % 5 == 0:
                c(q, .045, .14, (x + .26, .83, -5.2 + sg * .3), "coral", 6)
    for x in (-.4, 2.6, 5.6):
        c(q, .04, .24, (x, .88, -5.2), "white", 6)
        c(q, .03, .08, (x, 1.03, -5.2), "glow_amber", 5, r2=.005)
        c(q, .1, .03, (x, .785, -5.2), "brass", 7)
    c(q, .2, .1, (4.1, .82, -5.2), "wood", 8, r2=.26)
    for a, e in ((-.08, 0), (.08, .05), (0, -.09)):
        bl(q, (.12, .1, .12), (4.1 + a, .9, -5.2 + e), "banana", rot_y=a * 400)
    s(q, (-1.2, 2.6, -6.4), (-1.2, 2.6, -6.3), .06, "iron")["held"] = True
    bulbs(q, (-1.2, 2.6, -6.3), (7.9, 2.6, -6.3), 10, .2, ("glow_pink", "glow_amber", "glow_teal"))
    # what everybody had to bring: a heap of chairs, a crate of records, a gramophone at the door
    table(q, cols, -8.0, 0, -4.0, .7, .7, 0, "wood_d", .7)
    bl(q, (.42, .16, .42), (-8.0, .77, -4.0), "leather")
    c(q, .18, .03, (-8.0, .86, -4.0), "iron", 10)
    rev(q, [(0, .03), (.18, .05), (.34, .12), (.44, .24)], (-7.98, .86, -3.86), "brass", 8, rot=(38, 200, 0))["held"] = True

    # ---- deck
    S_.floor1(planks(-HL, HL, -HW + .1, HW - .1, 42, DECK))
    S_.bulwark("S", gaps_=(6.0,))
    S_.bulwark("N")
    q, cols = S_.part(1, "Deck_1"), S_.lv[1]
    hatch(q, cols, -4.6, 5.0, 2.3)
    # the garden on the hatch: rows of vegetables in fish boxes, a scarecrow with a captain's cap
    for i, x in enumerate((-3.4, -1.9, -.4, 1.1)):
        planter(q, cols, x, 4.9, .1, .9, 3.4, 10 + i, "tomato" if i % 2 else "cabbage", ("wood", "box_b", "wood_l", "box_t")[i])
    q_ = (3.3, 0.0)
    bl(q, (.09, 1.9, .09), (q_[0], 5.85, q_[1]), "wood_d")
    bl(q, (.09, .09, 1.5), (q_[0], 6.35, q_[1]), "wood_d")
    bl(q, (.34, .8, .62), (q_[0], 6.1, q_[1]), "blue_d")
    for e in (-.5, .5):
        bl(q, (.24, .22, .5), (q_[0], 6.35, e), "blue_d")
        for y in (5.95, 6.15):
            bl(q, (.03, .05, .05), (q_[0] - .18, y, e * .3), "brass")
    c(q, .19, .34, (q_[0], 6.75, 0), "canvas", 7)
    c(q, .25, .12, (q_[0], 6.96, 0), "white", 8)
    c(q, .22, .05, (q_[0] - .07, 6.89, 0), "iron", 8)
    block(cols, "Scarecrow", .5, 1.9, 1.5, q_[0], 4.9, 0)
    # mast with lights to the bridge
    M = (-6.9, 0.0)
    c(q, .3, 7.6, (M[0], 7.8, 0), "hull_w", 8, r2=.17)
    c(q, .52, .6, (M[0], 4.28, 0), "iron", 8, r2=.34)
    bl(q, (.14, .14, 4.4), (M[0], 10.4, 0), "hull_w")
    c(q, .09, .2, (M[0], 11.68, 0), "glow_red", 6)
    s(q, (M[0], 11.7, 0), (M[0], 12.4, 0), .04, "iron")
    ladder(q, M[0] - .34, 0, 4.1, 10.2, "iron", "z", .4, .46)
    for z in (-2.1, 2.1):
        s(q, (M[0], 10.4, z), (M[0] + (0 if z < 0 else 0), 5.0, 6.86 * (1 if z > 0 else -1)), .035, "iron")["held"] = True
        bulbs(q, (M[0], 10.35, z), (8.1, 7.3, 6.7 if z > 0 else -6.7), 14, 1.1, ("glow_amber", "glow_pink", "glow_amber", "glow_teal"))
        bl(q, (.12, 3.5, .12), (8.1, 5.7, 6.7 if z > 0 else -6.7), "hull_w")
    block(cols, "Mast", .9, 4, .9, M[0], 4, 0)
    # the lifeboat that never went down: somebody lives in it
    B_ = [(-2.6, 0), (-2.0, .62), (-.8, .95), (.8, .95), (2.0, .62), (2.6, 0)]
    full = B_ + [(x, -z) for x, z in reversed(B_[1:-1])]
    cx, cz = 0.0, 5.25
    F = []
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(full, full[1:] + full[:1])):
        look = ((x0 + x1) / 2, .0, (z0 + z1))
        lo0, lo1 = (cx + x0 * .8, 4.62, cz + z0 * .5), (cx + x1 * .8, 4.62, cz + z1 * .5)
        md0, md1 = (cx + x0 * .97, 5.1, cz + z0 * .93), (cx + x1 * .97, 5.1, cz + z1 * .93)
        hi0, hi1 = (cx + x0, 5.36, cz + z0), (cx + x1, 5.36, cz + z1)
        F += [([lo0, lo1, md1, md0], "white", (look[0], -.3, look[2])), ([md0, md1, hi1, hi0], "buoy", look)]
    F.append(([(cx + x * .8, 4.62, cz + z * .5) for x, z in full], "white", (0, -1, 0)))
    skin(q, F)
    F = []
    n = len(full)
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(full, full[1:] + full[:1])):     # tarpaulin as a tent
        F.append(([(cx + x0 * 1.02, 5.34, cz + z0 * 1.03), (cx + x1 * 1.02, 5.34, cz + z1 * 1.03), (cx + x1 * .72, 5.95, cz), (cx + x0 * .72, 5.95, cz)], "canvas" if i % 2 else "canvas_d", ((x0 + x1) * .1, 1, (z0 + z1))))
    skin(q, F)
    for x in (-1.5, 1.5):
        bl(q, (.3, .64, 1.1), (cx + x, 4.31, cz), "wood_d")
        tube(q, [(cx + x * 1.3, 4.0, 6.5), (cx + x * 1.3, 6.4, 6.5), (cx + x * 1.3, 6.9, 6.1), (cx + x * 1.3, 6.95, 5.3)], .09, "hull_w", 6)
        s(q, (cx + x * 1.3, 6.95, 5.3), (cx + x * 1.3, 5.86, 5.3), .03, "iron")["held"] = True
    skin(q, [([(cx - .5, 5.45, cz - .87), (cx + .35, 5.45, cz - .87), (cx + .2, 5.84, cz - .25), (cx - .35, 5.84, cz - .25)], "glow_window", (0, .5, -1))])
    block(cols, "Lifeboat", 5.2, 1.9, 1.9, cx, 4, cz)
    bl(q, (.5, .3, .3), (-1.0, 4.15, 4.0), "wood")
    # the place of the water cannon stays free
    flat(q, [(disc(1.5, -5.0, 1.3, 16), "steel_d")], 4.032)
    flat(q, [(z_, "hazard") for z_ in arc(1.5, -5.0, 1.15, .14, 0, 2 * math.pi, 16)], 4.044)
    # wash tub, bench, the board with the waiting list
    x = -3.6
    c(q, .55, .55, (x, 4.27, -5.4), "steel", 10, r2=.62)
    c(q, .5, .03, (x, 4.52, -5.4), "ice", 10)
    bl(q, (.4, .7, .05), (x + .1, 4.6, -5.1), "wood_l", rot=(-18, 0, 0))
    block(cols, "Tub", 1.2, .6, 1.2, x, 4, -5.4)
    hang(q, (-7.9, 6.3, -6.3), (-2.2, 6.3, -6.3), [(.05, .8, 1.0, "white"), (.24, .5, .6, "red"), (.36, .9, 1.1, "cloth_b"), (.56, .5, .55, "banana"), (.68, 1.4, 1.1, "white")], 8)
    for e in (-7.9, -2.2):
        bl(q, (.1, 2.45, .1), (e, 5.2, -6.3), "wood_d")
        block(cols, "Post", .14, 2.4, .14, e, 4, -6.3)
    cowl(q, cols, 7.4, 4, 3.9, 1.5, .42, "hull_w", 215)
    cowl(q, cols, 7.4, 4, -2.9, 1.5, .42, "hull_w", 215)
    bitts(q, cols, 5.4, 4, 5.9)
    for z in (4.4,):
        table(q, cols, -6.4, 4, z, 1.2, .8, 0, "wood", .74)
        chair(q, cols, -7.6, 4, z, 90, "teal", 0)
        chair(q, cols, -5.2, 4, z, -90, "red", 0)
        c(q, .2, .1, (-6.4, 4.77, z), "sky", 8)


def letters(p, line, x, z, y, size, key, w=.24):
    """Painted on a deck, read from the south."""
    F, k = [], len(line)
    for i, ch in enumerate(line):
        a = x + ((i - (k - 1) / 2) * 1.42 - .5) * size
        for j, (x0, y0, x1, y1) in enumerate(STROKES[ch] if ch != " " else ()):
            F.append(([(u, y + .002 * j, v) for u, v in bar(a + x0 * size, z + (y0 - .8) * size, a + x1 * size, z + (y1 - .8) * size, w * size, w * size / 2)], key, (0, 1, 0)))
    skin(p, F)


def cabin(p, ax, sg, d, a0, a1, y0, h, holes, t=.3, key="hull_w", band=None, seen=True):
    """Wall of a deckhouse with its outer paint."""
    sd = Side(p, ax, sg, d)
    solid(sd, a0, a1, y0 + .044, y0 + h - .03, t, key, holes)["held"] = True
    if seen and band:
        sd.many([(rect(a, e, u, v), band) for a, e, u, v in cells(a0, a1, y0 + .04, y0 + .55, holes)], .012)
        n = round((a1 - a0) / 2.4)
        J = [(rc(a0 + (a1 - a0) * i / n, y0 + h * .55, .04, h * .82), "concrete_w") for i in range(1, n) if not any(q[0] - .25 < a0 + (a1 - a0) * i / n < q[1] + .25 for q in holes)]
        sd.many(J, .012)
    return sd


def cabin_col(cols, sd, name, y0, h, holes, a0, a1, t=.3):
    for u, v in _gaps(a0, a1, [q[:2] for q in holes if q[2] <= y0 + .01]):
        sd.col(cols, name, (u + v) / 2, y0 + h / 2, v - u, h, t, -t / 2)


@building("Ship_Stern", (17, 16, 14), 9000, draft=KEEL)
def Ship_Stern(r):
    """Engine room, officers' mess, bridge."""
    S_ = Ship(r, 3)
    trim = ("steel_d", "mint", "hazard")
    sd = S_.side(door=.5, ports=(-7.2, -5.0, 6.9), lit=(1,), seed=29, mend_=((-6.2, 1.2, 1.0),))
    text(sd.r, "NO SMOKING", sd.at(5.0, 1.55, .036), sd.n, .3, "white", .25)
    # stern plate: the north-eastern corner of the ship, only its inner side is ever seen
    p = S_.part(0, "Wall_E_0")
    solid(Side(p, "x", 1, HL), -HI + .01, HI - .01, .06, 3.98, .4, "hull")["held"] = True
    In = Side(p, "x", -1, HL - .4)
    S_.lining(In, -HI, HI, 0, trim)
    In.col(S_.lv[0], "Wall_E", 0, 2, 2 * HI, 4, .4, -.2)
    skin(S_.part(0, "Hull_0"), [([(HL, -KEEL, -HW), (HL, -KEEL, HW), (HL, 0, HW), (HL, 0, -HW)], "hull_d", (1, 0, 0))])
    nw = S_.north(trim, ports=(-7.4, 3.6))
    S_.floor0(chequer(-HL, HL, -HI, HI, ("steel_d", "iron"), 1.45))
    hole = stair(S_, 0, "e", -3.9, 4.42, wall=True)
    q, cols = S_.part(0, "Room_0"), S_.lv[0]
    # the engine: eight pots, a chess board on the last one
    b(q, (8.2, .5, 2.9), (2.1, .25, 0), "teal_d", .06)
    b(q, (7.6, 1.2, 1.9), (2.1, 1.05, 0), "teal", .1)
    for i in range(6):
        x = -1.1 + 1.28 * i
        b(q, (.95, .62, 1.3), (x, 1.93, 0), "steel" if i != 3 else "rust", .08)
        c(q, .2, .16, (x, 2.3, 0), "brass", 8)
        for z in (-.75, .75):
            tube(q, [(x, 1.5, z * 1.2), (x, 1.98, z * 1.35), (x, 1.98, z * .8)], .09, "hazard" if z < 0 else "steel_d", 6)
        bl(q, (.5, .5, .06), (x, 1.0, -.96), "teal_d")
        bl(q, (.12, .12, .1), (x + .14, 1.06, -1.0), "brass")
    c(q, .95, .3, (-2.0, 1.1, 0), "hull", 16, "x")
    axle(c(q, .24, 1.2, (-2.1, 1.1, 0), "iron", 8, "x"))
    tube(q, [(-1.1, 2.62, .55), (6.3, 2.62, .55), (6.9, 2.62, 1.2), (6.9, 2.62, 5.4)], .22, "rust", 8)["held"] = True
    for i in range(6):
        bl(q, (.2, .5, .2), (-1.1 + 1.28 * i, 2.4, .5), "rust")
    block(cols, "Engine", 8.6, 2.4, 2.9, 1.9, 0, 0)
    c(q, .5, 1.9, (7.35, .85, 0), "steel_d", 10, "x")
    c(q, .62, .2, (6.75, .85, 0), "hazard", 10, "x")
    block(cols, "Shaft", 1.9, 1.5, 1.2, 7.3, 0, 0)
    for x in (-1.5, 1.0, 3.5, 5.8):         # hazard strip around it
        pass
    flat(q, [(rect(-2.75, 6.3, -1.72, -1.6), "hazard"), (rect(-2.75, 6.3, 1.6, 1.72), "hazard"), (rect(-2.87, -2.75, -1.72, 1.72), "hazard")], .034)
    # casing of the funnel through all storeys, warm: socks dry on it
    b(q, (1.5, 3.9, 1.4), (7.3, 2.03, 5.75), "rust", .05)["held"] = True
    skin(q, [([(6.54, .5, 5.3), (6.54, .5, 6.2), (6.54, 1.4, 6.2), (6.54, 1.4, 5.3)], "iron", (-1, 0, 0)), ([(6.52, .7, 5.5), (6.52, .7, 6.0), (6.52, .95, 6.0), (6.52, .95, 5.5)], "glow_amber", (-1, 0, 0))])
    block(cols, "Casing", 1.6, 4, 1.4, 7.3, 0, 5.75)
    hang(q, (3.2, 2.3, 5.9), (6.5, 2.3, 5.9), [(.1, .16, .35, "red"), (.2, .16, .35, "red"), (.36, .16, .35, "banana"), (.45, .16, .33, "banana"), (.62, .5, .6, "white"), (.84, .16, .34, "teal")], 2)
    bl(q, (.08, 2.32, .08), (3.2, 1.16, 5.9), "iron")
    block(cols, "Post", .12, 2.3, .12, 3.2, 0, 5.9)
    # workbench, tools, the engineer's hammock
    table(q, cols, 6.0, 0, -5.9, 3.0, .8, 0, "wood", .88)
    bl(q, (.34, .22, .22), (5.0, .98, -5.9), "steel_d")
    bl(q, (.1, .12, .4), (5.0, 1.12, -5.9), "steel")
    c(q, .15, .2, (6.4, .97, -5.95), "coral", 7)
    lantern(q, 7.0, .87, -5.95, s_=1.2)
    bl(q, (.5, .1, .1), (5.9, .92, -5.75), "hazard", rot_y=24)
    c(q, .3, .85, (8.0 - .3, .425, -3.9), "red", 9)
    c(q, .31, .08, (7.7, .5, -3.9), "white", 9)
    block(cols, "Barrel", .62, .9, .62, 7.7, 0, -3.9)
    A, E_ = (-8.3, 1.7, -5.6), (-5.4, 1.7, -5.6)
    G = [[(A[0] + (E_[0] - A[0]) * i / 6, 1.7 - 1.0 * math.sin(math.pi * i / 6) + (.16 if j != 1 else 0) * math.sin(math.pi * i / 6), -5.6 + (j - 1) * (.08 + .36 * math.sin(math.pi * i / 6))) for j in range(3)] for i in range(7)]
    cloth(q, G, "canvas coral", lambda i, j: i % 2, .03)["held"] = True
    bl(q, (.09, 2.1, .09), (-5.35, 1.05, -5.6), "iron")
    bl(q, (.09, 2.1, .09), (-8.33, 1.05, -5.6), "iron")
    block(cols, "Hammock", 3.05, 1.0, .85, -6.85, 0, -5.6)
    # switchboard on the northern side, left of the stairs
    b(q, (2.6, 2.0, .5), (-6.7, 1.0, 6.2), "petrol", .04)
    f = Side(q, "z", -1, 5.95)
    f.many([(rc(-6.7, 1.45, 2.4, .8), "petrol_d")], .012)
    f.many([(disc(-7.6 + .45 * i, 1.6, .15, 9), "white") for i in range(5)], .024)
    f.many([(bar(-7.6 + .45 * i, 1.6, -7.6 + .45 * i + .1 * math.cos(i), 1.6 + .1 * math.sin(i * 2), .03), "red") for i in range(5)], .036)
    f.many([(rc(-7.7 + .25 * i, 1.22, .08, .1), ("glow_red", "glow_green", "glow_amber")[i % 3]) for i in range(9)], .024)
    for i in range(3):
        s(q, (-7.4 + .7 * i, .7, 5.94), (-7.4 + .7 * i, .95, 5.8), .06, "hazard")
    block(cols, "Board", 2.6, 2, .5, -6.7, 0, 6.2)

    # ---- L1: deck and officers' mess
    X0, X1, Z0, Z1 = -4.5, HL, -4.2, HW            # the house, outer faces
    S_.floor1(planks(-HL, X0, -HW + .1, HW - .1, 52, DECK) + planks(X0, HL, -HW + .1, Z0, 53, DECK)
              + [z_ for a, e, u, v in around(X0, HL, Z0, HI, hole) for z_ in chequer(a, e, u, v, ("cream", "teal"), 1.1)], hole)
    S_.bulwark("S")
    S_.bulwark("N", -HL, X0)
    sp = S_.part(1, "Rail_S")
    solid(Side(sp, "x", 1, HL), -HW + .2, Z0, 3.99, 4.96, .16, "hull_w")["held"] = True
    bl(sp, (.3, .1, HW + Z0 - .2), (HL - .08, 5.0, (Z0 - HW) / 2 + .05), "wood")["held"] = True
    col(S_.lv[1], "Rail", (.3, 1.1, HW + Z0), (HL - .12, 4.55, (Z0 - HW) / 2))
    H1 = 3.99
    trim1 = ("teal_d", "cream", "coral")
    inside = lambda f: (X0 + .3, X1 - .3, Z0 + .3, Z1 - .5)
    wd = [(-1.0, 1.0, 4, 6.5), (2.7, 4.3, 5.2, 6.5), (-3.3, -2.0, 5.2, 6.5)]            # west: a door and two windows
    p = S_.part(1, "Wall_W_1")
    W = cabin(p, "x", -1, X0, Z0, Z1, 4, H1, wd, band="teal_d")
    frame(W, 0, 4, 2.0, 2.5, "hazard", .07)
    pane(W, 3.5, 5.2, 6.5, 1.6, "teal", 2, 1, True, deep=.16)
    pane(W, -2.65, 5.2, 6.5, 1.3, "teal", 2, 1, deep=.16)
    cabin_col(S_.lv[1], W, "Wall_W", 4, 4, wd, Z0, Z1)
    flat(p, [(rect(X0, X0 + .3, -1, 1), "steel_d")], 4.034)
    c(p, .42, .1, W.at(5.7, 6.0, .06), "buoy", 12, "x")
    c(p, .24, .12, W.at(5.7, 6.0, .06), "hull_w", 10, "x")
    sdw = [(3.6, 5.4, 4, 6.5), (-3.2, -1.9, 5.2, 6.5), (-.6, .7, 5.2, 6.5), (6.4, 7.6, 5.2, 6.5)]
    p = S_.part(1, "Wall_S_1")
    So = cabin(p, "z", -1, Z0, X0 + .1, X1 - .024, 4, H1, sdw, band="teal_d")
    frame(So, 4.5, 4, 1.8, 2.5, "hazard", .07)
    flat(p, [(rect(3.6, 5.4, Z0, Z0 + .3), "steel_d")], 4.034)
    for a, lit in ((-2.55, False), (.05, True), (7.0, False)):
        pane(So, a, 5.2, 6.5, 1.3 if a < 6 else 1.2, "teal", 2, 1, lit, deep=.16)
    cabin_col(S_.lv[1], So, "Wall_S", 4, 4, sdw, X0, X1)
    text(p, "MESS", So.at(2.2, 6.1, .02), So.n, .3, "teal_d", .26)
    p = S_.part(1, "Wall_N_1")
    solid(Side(p, "z", 1, Z1), X0 + .1, X1 - .024, 4.044, 7.96, .5, "hull_w")["held"] = True
    N1 = Side(p, "z", -1, HI)
    S_.lining(N1, X0 + .3, X1 - .3, 4, trim1)
    N1.col(S_.lv[1], "Wall_N", (X0 + X1) / 2, 6, X1 - X0, 4, .5, -.25)
    p = S_.part(1, "Wall_E_1")
    solid(Side(p, "x", 1, X1), Z0 + .1, HI + .1, 4.044, 7.948, .3, "hull_w")["held"] = True
    E1 = Side(p, "x", -1, X1 - .3)
    S_.lining(E1, Z0 + .3, HI, 4, trim1)
    E1.col(S_.lv[1], "Wall_E", (Z0 + HI) / 2, 6, HI - Z0, 4, .3, -.15)
    # partition between the mess and the hall
    p = S_.part(1, "Inner_a_1")
    I = Side(p, "x", -1, 2.75)
    dr = [(-1.0, .8, 4, 6.5)]
    solid(I, Z0 + .28, 4.3, 4.03, 7.2, .2, "hull_w", dr)["held"] = True
    S_.lining(I, Z0 + .3, 4.28, 4, trim1, dr, 3.17)
    frame(I, -.1, 4, 1.8, 2.5, "teal_d", .06, .14)
    for u, v in ((Z0 + .3, -1.0), (.8, 4.3)):
        I.col(S_.lv[1], "Wall_Inner", (u + v) / 2, 5.6, v - u, 3.2, .2, -.1)
    guard(S_.part(1, "Guard_1"), S_.lv[1], [(1.6, 4.36), (-3.95, 4.36), (-3.95, 6.45)], 4.0)
    roofed = stair(S_, 1, "n", 6.0, -1.9, wall=False, run=5.6)   # room to step on it from the mess
    q, cols = S_.part(1, "Room_1"), S_.lv[1]
    # mess: the table is laid for five officers, menu on the wall
    rug(q, -3.4, 1.6, 1.0, 3.4, 4.02, ("cloth_r", "cream"))
    table(q, cols, -.8, 4, 2.2, 3.2, 1.1, 0, "wood", .76)
    skin(q, [([(-2.3, 4.775, 1.75), (.7, 4.775, 1.75), (.7, 4.775, 2.65), (-2.3, 4.775, 2.65)], "white", (0, 1, 0))])
    for i, x in enumerate((-2.0, -.8, .4)):
        c(q, .15, .03, (x, 4.785, 1.95), "sky", 8)
        chair(q, None, x, 4, 1.35, 180, "teal", 0)
    c(q, .22, .14, (-.8, 4.82, 2.35), "steel", 9, r2=.12)
    c(q, .05, .28, (.3, 4.89, 2.4), "green", 6)
    block(cols, "Seat", 2.9, .5, .44, -.8, 4, 1.35)
    I.relief([(rc(2.6, 6.0, 1.9, 1.5), "wood_d")], .05)
    I.many([(rc(2.6, 6.0, 1.74, 1.34), "iron")], .062)
    text(p, "TODAY", I.at(2.6, 6.42, .065), I.n, .14, "white", .2)
    text(p, "FISH", I.at(2.6, 6.02, .065), I.n, .14, "white", .2)
    text(p, "FISH", I.at(2.6, 5.62, .065), I.n, .14, "banana", .2)
    # sideboard with the model of the ship
    b(q, (2.2, .85, .55), (-2.9, 4.425, -3.55), "wood", .03)
    skin(q, [([(-3.7, 5.0, -3.6), (-2.1, 5.0, -3.6), (-2.3, 4.84, -3.6), (-3.5, 4.84, -3.6)], "hull", (0, 0, -1))])
    b(q, (1.5, .16, .22), (-2.9, 4.95, -3.55), "hull", 0)
    b(q, (.4, .22, .18), (-2.5, 5.12, -3.55), "white", 0)
    s(q, (-3.2, 5.0, -3.55), (-3.2, 5.4, -3.55), .03, "wood_l")
    block(cols, "Sideboard", 2.2, .9, .55, -2.9, 4, -3.55)
    chair(q, cols, 1.9, 4, -3.2, 200, "leather", 2)
    # hall: coats on pegs, boots, photos of every trip
    E1.relief([(rc(-2.2, 5.9, 2.2, .1), "wood")], .06)
    for i, (z, k) in enumerate(((-3.0, "banana"), (-2.5, "banana"), (-1.9, "blue_d"))):
        pass
    N1.relief([(rc(3.6 + .75 * i, 6.0 + .12 * (i % 2), .56, .44), "wood_l") for i in range(4)], .05)
    N1.many([(rc(3.6 + .75 * i, 6.0 + .12 * (i % 2), .44, .32), ("sky", "canvas", "sky_d", "canvas")[i]) for i in range(4)], .062)
    N1.many([([(3.45 + .75 * i, 5.96 + .12 * (i % 2)), (3.75 + .75 * i, 5.96 + .12 * (i % 2)), (3.7 + .75 * i, 5.89 + .12 * (i % 2)), (3.5 + .75 * i, 5.89 + .12 * (i % 2))], "hull") for i in range(4)], .074)
    for i, (x, k) in enumerate(((3.2, "hazard"), (3.55, "hazard"), (3.95, "iron"), (4.3, "teal"))):
        bl(q, (.13, .34, .14), (x, 4.17, 6.2), k)
        bl(q, (.13, .12, .28), (x, 4.06, 6.1), k)
    b(q, (1.5, 3.88, 1.4), (7.3, 6.0, 5.75), "rust", .05)["held"] = True
    block(cols, "Casing", 1.6, 4, 1.4, 7.3, 4, 5.75)
    # deck in front of the house: two chairs, a crate as a table, the ship's cat has a basket
    chair(q, cols, -6.9, 4, 4.6, 150, "coral", 2)
    chair(q, cols, -5.6, 4, 5.4, 205, "teal", 2)
    c(q, .45, .18, (-7.3, 4.1, -2.7), "wood_l", 10)
    c(q, .36, .05, (-7.3, 4.19, -2.7), "cloth_r", 10)
    e_ = put(q, -7.3, 4.2, -2.7, 20)
    b(e_, (.42, .18, .24), (0, .08, 0), "coral", 0)
    b(e_, (.17, .16, .16), (-.24, .15, -.04), "coral", 0)
    for z in (-.05, .05):
        c(e_, .035, .08, (-.24, .26, -.04 + z), "coral_d", 4, r2=.0)
    s(e_, (.2, .1, 0), (.3, .06, -.2), .06, "coral_d")
    block(cols, "Basket", .9, .4, .9, -7.3, 4, -2.7)
    bitts(q, cols, 2.0, 4, -6.1)
    bitts(q, cols, -6.8, 4, -6.1)
    cowl(q, cols, -7.4, 4, 2.2, 1.5, .42, "hull_w", 215)

    # ---- L2: the bridge
    lv, y = S_.lv[2], 8.0
    p = S_.part(2, "Floor_2")
    IX0, IX1, IZ0, IZ1 = X0 + .3, X1 - .3, Z0 + .3, Z1 - .5
    flat(p, [z_ for a, e, u, v in around(X0, X1, Z0, Z1, roofed) for z_ in planks(a, e, u, v, 61, ("teal", "teal", "teal_d"), .6)], 8.02)
    for a, e, u, v in around(X0, X1, Z0, Z1, roofed):
        col(lv, "Floor_2", (e - a, .3, v - u), ((a + e) / 2, 7.85, (u + v) / 2))
    rim(p, roofed, 8.02)
    HH = 3.2
    w_ = [(Z0 + .5 + 1.72 * i, Z0 + 2.02 + 1.72 * i, 9.0, 10.5) for i in range(6)]
    p = S_.part(2, "Wall_W_2")
    W = cabin(p, "x", -1, X0, Z0, Z1, y, HH, w_, seen=False)
    for u, v, _, _ in w_:
        pane(W, (u + v) / 2, 9.0, 10.5, v - u, "teal_d", 1, 1, deep=.16, sill="wood")
    W.many([(rect(Z0, Z1, y + .1, y + .7), "teal")], .012)
    cabin_col(lv, W, "Wall_W", y, HH, [], Z0, Z1)
    sdw = [(-3.7, -2.0, 8, 10.4), (-1.2, .5, 9.0, 10.5), (1.0, 2.7, 9.0, 10.5), (3.2, 4.9, 9.0, 10.5), (5.4, 7.1, 9.0, 10.5)]
    p = S_.part(2, "Wall_S_2")
    So = cabin(p, "z", -1, Z0, X0 + .1, X1 - .024, y, HH, sdw, seen=False)
    for u, v, w0, _ in sdw[1:]:
        pane(So, (u + v) / 2, 9.0, 10.5, v - u, "teal_d", 1, 1, u == 3.2, deep=.16, sill="wood")
    So.many([(rect(-2.0, X1, y + .1, y + .7), "teal")], .012)
    text(p, "WAIT", So.at(3.2, y + .4, .014), So.n, .2, "white", .24)
    frame(So, -2.85, y, 1.7, 2.4, "hazard", .07, .14)
    flat(p, [(rect(-3.7, -2.0, Z0, Z0 + .3), "steel_d")], 8.034)
    cabin_col(lv, So, "Wall_S", y, HH, sdw, X0, X1)
    trim2 = ("wood", "cream", "teal")
    p = S_.part(2, "Wall_N_2")
    solid(Side(p, "z", 1, Z1), X0 + .1, X1 - .024, y + .044, y + HH - .03, .5, "hull_w")["held"] = True
    N2 = Side(p, "z", -1, IZ1)
    S_.lining(N2, IX0, IX1, y, trim2, (), HH - .02)
    N2.col(lv, "Wall_N", (X0 + X1) / 2, y + HH / 2, X1 - X0, HH, .5, -.25)
    p = S_.part(2, "Wall_E_2")
    solid(Side(p, "x", 1, X1), Z0 + .1, IZ1 + .1, y + .044, y + HH - .042, .3, "hull_w")["held"] = True
    E2 = Side(p, "x", -1, IX1)
    S_.lining(E2, IZ0, IZ1, y, trim2, (), HH - .02)
    E2.col(lv, "Wall_E", (IZ0 + IZ1) / 2, y + HH / 2, IZ1 - IZ0, HH, .3, -.15)
    guard(S_.part(2, "Guard_2"), lv, [(7.9, -1.96), (5.94, -1.96), (5.94, 2.6)], y)
    # wing over the side
    q = S_.part(2, "Wing_2")
    WX0, WX1, WZ = -4.5, -1.0, -6.9
    b(q, (WX1 - WX0, .2, Z0 - WZ - .012), ((WX0 + WX1) / 2, 7.89, (Z0 + WZ) / 2), "hull_w", 0)["held"] = True
    flat(q, planks(WX0 + .05, WX1 - .05, WZ + .05, Z0, 71, DECK), 8.02)
    col(lv, "Floor_Wing", (WX1 - WX0, .3, Z0 - WZ), ((WX0 + WX1) / 2, 7.85, (Z0 + WZ) / 2))
    guard(q, lv, [(WX0 + .08, Z0 - .05), (WX0 + .08, WZ + .08), (WX1 - .08, WZ + .08), (WX1 - .08, Z0 - .05)], y, "Rail", "wood")
    for x in (WX0 + .2, WX1 - .2):
        s(q, (x, 7.8, WZ + .3), (x, 6.2, Z0 - .02), .14, "hull_w")["held"] = True
    c(q, .05, 1.2, (-1.5, 8.6, -6.4), "iron", 6)
    c(q, .22, .34, (-1.5, 9.25, -6.4), "steel_d", 9, rot=(75, 20, 0))
    c(q, .18, .04, (-1.56, 9.21, -6.58), "glass", 9, rot=(75, 20, 0))["held"] = True
    q, cols = S_.part(2, "Room_2"), lv
    # console below the windows, helm, telegraph, a mug that is still there
    b(q, (.8, .95, 4.9), (IX0 + .42, 8.475, 2.55), "teal_d", .05)
    skin(q, [([(IX0 + .84, 8.98, .2), (IX0 + .84, 8.98, 4.9), (IX0 + .06, 9.04, 4.9), (IX0 + .06, 9.04, .2)], "petrol_l", (0, 1, 0))])
    for i, (z, k) in enumerate(((.6, "glow_green"), (1.6, "glow_scan"), (2.6, "glow_green"), (4.4, "glow_amber"))):
        flat(q, [(disc(IX0 + .45, z, .27 if i == 1 else .18, 10), k)], 9.05)
    for i in range(6):
        bl(q, (.07, .1, .07), (IX0 + .62, 9.03, 3.1 + .16 * i), ("red", "white", "hazard")[i % 3])
    c(q, .07, .16, (IX0 + .3, 9.08, 3.6), "coral", 7)
    block(cols, "Console", .84, 1.05, 4.9, IX0 + .42, y, 2.55)
    hx, hz = -2.55, .9
    b(q, (.34, 1.1, .34), (hx, 8.55, hz), "wood", .04)
    b(q, (.2, .14, .14), (hx + .24, 8.98, hz), "brass", 0)
    hoop(q, .52, .07, (hx + .34, 8.98, hz), "wood", 12, 5, "x")
    for i in range(4):
        t = math.pi * i / 4 + .2
        s(q, (hx + .34, 8.98 - math.cos(t) * .7, hz - math.sin(t) * .7), (hx + .34, 8.98 + math.cos(t) * .7, hz + math.sin(t) * .7), .05, "wood_l")
    c(q, .11, .1, (hx + .34, 8.98, hz), "brass", 8, "x")
    block(cols, "Helm", .8, 1.6, 1.1, hx + .2, y, hz)
    c(q, .11, .95, (-2.6, 8.48, 2.6), "brass", 8)
    c(q, .26, .16, (-2.6, 9.08, 2.6), "brass", 12, "z")
    c(q, .2, .18, (-2.6, 9.08, 2.6), "white", 12, "z")
    s(q, (-2.6, 9.08, 2.49), (-2.4, 9.32, 2.49), .05, "red")
    block(cols, "Telegraph", .5, 1.4, .4, -2.6, y, 2.6)
    # chart table: the course out of the harbour, drawn and never sailed
    table(q, cols, 2.0, y, 5.9, 2.6, 1.0, 0, "wood", .9)
    bl(q, (2.0, .02, .8), (1.9, 8.905, 5.88), "paper")
    flat(q, [(disc(1.3, 6.0, .3, 7), "teal"), (disc(1.75, 5.75, .26, 7), "teal"), ([(2.2, 5.6), (2.85, 5.55), (2.8, 6.1), (2.4, 6.2)], "sand")], 8.93)
    flat(q, [(bar(1.2, 5.7, 1.6, 6.05, .035), "red"), (bar(1.6, 6.05, 2.3, 5.8, .035), "red")], 8.942)
    lantern(q, 3.1, 8.89, 6.05, s_=1.3)
    N2.relief([(rc(2.0, 9.9, 2.2, 1.0), "wood_d")], .05)
    N2.many([(rc(2.0, 9.9, 2.06, .86), "sky")], .062)
    N2.many([([(1.1, 9.55), (2.9, 9.55), (2.9, 9.8), (2.4, 9.95), (2.0, 9.75), (1.5, 10.05), (1.1, 9.9)], "leaf")], .074)
    # radio desk in the south, the headset hangs, the log book is open
    table(q, cols, 3.2, y, -3.45, 2.2, .8, 0, "wood", .8)
    b(q, (.8, .5, .4), (3.7, 9.03, -3.35), "olive", 0)
    b(q, (.6, .36, .4), (2.9, 8.96, -3.35), "steel_d", 0)
    f = Side(q, "x", -1, 2.6)
    for x, k in ((3.5, "glow_amber"), (3.9, "glow_red"), (2.9, "glow_green")):
        bl(q, (.09, .04, .09), (x, 9.29 if x > 3.3 else 9.15, -3.35), k)
    bl(q, (.34, .03, .26), (2.45, 8.81, -3.5), "white", rot_y=12)
    chair(q, cols, 3.1, y, -2.3, 0, "leather", 0)
    s(q, (3.95, 9.25, -3.35), (3.95, 9.8, -3.3), .03, "iron")
    # captain's chair and his mattress behind it
    cot(q, cols, -2.6, y, 5.5, 90, "blue_d", .9, 33)
    bl(q, (.3, .12, .3), (-1.4, 8.06, 4.8), "white", rot_y=15)
    c(q, .1, .05, (-1.4, 8.14, 4.8), "white", 8)
    b(q, (1.5, HH - .1, 1.4), (7.3, 8.02 + HH / 2, 5.75), "rust", .05)["held"] = True
    block(cols, "Casing", 1.6, HH, 1.4, 7.3, y, 5.75)

    # ---- roof
    p, y = S_.lv[3], 8.0 + HH
    solid(Side(p, "z", -1, Z0 - .25), X0 - .25, X1, y + .02, y + .2, Z1 - Z0 + .25, "hull_w")["held"] = True
    flat(p, planks(X0 - .13, X1 - .1, Z0 - .13, Z1 - .1, 81, ("teal", "teal_d", "teal"), 1.4), y + .212)
    sd = Side(p, "z", -1, Z0 - .25)
    sd.many([(rect(X0 - .25, X1, y + .04, y + .18), "hazard")], .012)
    Side(p, "x", -1, X0 - .25).many([(rect(Z0 - .25, Z1, y + .04, y + .18), "hazard")], .012)
    y += .2
    fx, fz = 6.9, 5.0
    c(p, 1.45, .3, (fx, y + .14, fz), "iron", 12)
    rev(p, [(y + .1, 1.25), (y + 1.5, 1.22), (y + 2.6, 1.2), (y + 3.2, 1.2), (y + 4.0, 1.18), (y + 4.05, 1.32), (y + 4.3, 1.32), (y + 4.3, 1.0), (y + 3.4, .95)], (fx, 0, fz), "hull white iron", 14,
        tone=lambda k, i: {0: 0, 1: 0, 2: 1, 3: 0, 4: 2, 5: 2, 6: 2}.get(k, 2))
    for i in (-1, 1):
        s(p, (fx + 1.25 * i * .7, y + .1, fz - 1.25 * .75), (fx + 1.2 * i * .7, y + 3.9, fz - 1.2 * .75), .05, "iron")["held"] = True
    M = (.2, 1.6)
    c(p, .18, 3.0, (M[0], y + 1.5, M[1]), "hull_w", 8, r2=.11)
    bl(p, (.1, .1, 2.4), (M[0], y + 2.3, M[1]), "hull_w")
    bl(p, (.2, .16, 2.0), (M[0], y + 3.08, M[1]), "white", rot_y=35)
    c(p, .24, .3, (M[0] + .05, y + 1.75, M[1] - .1), "white", 9)
    c(p, .08, .16, (M[0], y + 2.42, M[1] - 1.1), "glow_red", 6)
    c(p, .08, .16, (M[0], y + 2.42, M[1] + 1.1), "glow_green", 6)
    F = []
    for i, k in enumerate(("red", "white", "blue", "banana", "white", "red", "teal")):          # signal flags
        a, e = Vector((M[0], y + 2.2, M[1] + 1.1)), Vector((-4.4, y + .5, 6.6))
        v0, v1 = a.lerp(e, .08 + .12 * i), a.lerp(e, .17 + .12 * i)
        F += [([tuple(v0), tuple(v1), tuple(v1 - Vector((0, .42, 0))), tuple(v0 - Vector((0, .42, 0)))], k, (-1, 0, -.4)), ([tuple(q_ - Vector((-.012, 0, -.008))) for q_ in (v0, v1, v1 - Vector((0, .42, 0)), v0 - Vector((0, .42, 0)))], k, (1, 0, .4))]
    skin(p, F)
    s(p, (M[0], y + 2.2, M[1] + 1.1), (-4.4, y + .5, 6.6), .03, "iron")["held"] = True
    s(p, (-4.4, y, 6.6), (-4.4, y + .6, 6.6), .06, "iron")
    letters(p, "STILL HERE", 3.1, -.1, y + .024, .62, "white")
    b(p, (1.6, .5, 1.3), (3.2, y + .24, -2.6), "hull_w", .05)
    b(p, (.9, .4, 1.2), (-2.6, y + .19, 4.6), "wood", .03)
    c(p, .34, .5, (-2.9, y + .24, -1.4), "white", 9, r2=.28)
    c(p, .2, .14, (-2.9, y + .54, -1.4), "brass", 9)
    c(p, .3, .14, (3.0, y + .56, -2.6), "steel_d", 8)


@building("Ship_Gangway", (3, 5.1, 8), 1200)
def Ship_Gangway(r):
    """Climbs to +z. Its landing (z 2.6 to 4, height 4) touches the side of the ship and is open towards it."""
    p, L_, w = pivot(r, "Stair_0"), 6.6, 1.9
    x0 = -.95           # the walkway: x0 to x0 + w
    n = 13
    P = lambda t, x, y=0.0: (x, 4 * t + y, -4 + L_ * t)
    F = []
    for i in range(n):              # boards with a bright batten each
        a, e = i / n, (i + 1) / n
        F.append(([P(a, x0, .03), P(a, x0 + w, .03), P(e, x0 + w, .03), P(e, x0, .03)], ("wood_l", "wood")[i % 2], (0, 1, -.6)))
        F.append(([P(a, x0, .07), P(a, x0 + w, .07), P(a + .022, x0 + w, .07), P(a + .022, x0, .07)], "hazard", (0, 1, -.6)))
        F.append(([P(a, x0, .03), P(a, x0 + w, .03), P(a, x0 + w, .07), P(a, x0, .07)], "hazard", (0, 0, -1)))
    skin(p, F)
    for x in (x0, x0 + w):
        s(p, P(-.01, x, -.06), P(1.01, x, -.06), .1, "steel_d", .26)
    b(p, (w + .1, .16, 1.38), (x0 + w / 2, 3.91, 3.3), "steel_d", 0)
    flat(p, planks(x0, x0 + w, 2.6, 3.98, 4, ("wood_l", "wood"), .4), 4.02)
    flat(p, [(rect(x0 + .06, x0 + w - .06, 3.84, 3.97), "hazard")], 4.034)
    # rails: both sides of the slope, landing open towards +z
    for x in (x0 + .02, x0 + w - .02):
        for i in range(5):
            t = .02 + i * .235
            s(p, P(t, x, 0), P(t, x, 1.0), .07, "steel_d")
        for h, k, q in ((1.0, .09, "hazard"), (.55, .05, "steel_d")):
            s(p, P(.02, x, h), P(.985, x, h), k, q)
    for x in (x0 + .02, x0 + w - .02):
        guard(p, r, [(x, 2.62), (x, 3.92)], 4.0, "Rail_End")
    # carriage: two frames, wheels, a rusty winch, a board
    for z in (.4, 3.4):
        h = min(3.85, 4 * (z + 4) / L_ - .1)
        for x in (-1.38, 1.38):
            s(p, (x, .3, z), (x / 1.38 * (w / 2 - .06), h, z), .13, "teal_d")
            c(p, .26, .14, (x + .02, .27, z), "iron", 10, "x")
            c(p, .11, .18, (x + .02, .27, z), "hazard", 6, "x")
        s(p, (-1.38, .42, z), (1.38, .42, z), .11, "teal_d")
        s(p, (-1.3, .5, z), (x0 + w - .1, h - .2, z), .06, "teal_d")
    for x in (-1.38, 1.38):
        s(p, (x, .42, .4), (x, .42, 3.4), .11, "teal_d")
    b(p, (2.76, .07, .7), (0, .5, 1.9), "steel_d", 0)
    b(p, (.55, .4, .6), (.95, .68, 1.9), "hull", .04)
    c(p, .2, .7, (.95, .95, 1.9), "steel_d", 8, "x")
    sd = Side(p, "x", -1, -1.44)
    sd.relief([([(-.9, .75), (1.3, .75), (1.3, 1.4), (-.9, 1.4)], "white")], .06)
    s(p, (-1.4, .42, 1.1), (-1.4, 1.35, 1.1), .06, "teal_d")
    text(p, "ONE BAG", sd.at(.2, 1.07, .06), sd.n, .19, "hull", .24)
    ang, H_ = math.atan2(4, L_), math.hypot(4, L_)
    up = Vector((0, math.cos(ang), -math.sin(ang)))
    for nm, x, ww, lo, hi in (("Ramp", x0 + w / 2, w, .25, .04), ("Side_Stair", x0, .1, .2, 1.05), ("Side_Stair", x0 + w, .1, .2, 1.05)):
        mid = Vector((x, 2.0, -4 + L_ / 2)) + up * ((hi - lo) / 2)
        bev.box("COL_" + nm, (ww, lo + hi, H_ + .05), tuple(mid), m("concrete"), r, bevel=0, rot=(-math.degrees(ang), 0, 0))
    col(r, "Floor_Landing", (w, .3, 1.4), (x0 + w / 2, 3.85, 3.3))
    col(r, "Frame", (2.9, 3.0, 2.0), (0, 1.5, 3.0))
    col(r, "Frame", (2.9, 2.0, 1.8), (0, 1.0, 1.1))


# ---------------------------------------------------------------- boats

def boat(p, st, keys, inner=None, deck=None, deck_key=("wood", "wood_l"), rail="wood", rw=.12, ax="z", t=.07, transom=None):
    """Hull from stations [(u, [(half width, y), ...])] from stern to bow, profile from the keel to the gunwale, one colour per strip.
    deck: height of the floor inside. ax: the axis u lies on. Returns point(u, w, y)."""
    P = (lambda u, w, y: (w, y, u)) if ax == "z" else (lambda u, w, y: (u, y, w))

    def ring(pts):
        return [v for j, v in enumerate(pts) if v not in pts[:j]]

    def split(u0, u1, a, e, e1, a1, sg, out):
        """A twisted field as two triangles: outside it bulges out, inside it bulges in, so the skins never cross."""
        q = [P(u0, sg * a[0], a[1]), P(u1, sg * e[0], e[1]), P(u1, sg * e1[0], e1[1]), P(u0, sg * a1[0], a1[1])]
        if len(set(q)) < 4:
            q = ring(q)
            return [q] if len(q) == 3 else []
        first = (a[0] + e1[0] > e[0] + a1[0]) == out
        return [[q[0], q[1], q[2]], [q[0], q[2], q[3]]] if first else [[q[0], q[1], q[3]], [q[1], q[2], q[3]]]
    F = []
    for (u0, a), (u1, e) in zip(st, st[1:]):
        for i, k in enumerate(keys):
            for sg in (-1, 1):
                for q in split(u0, u1, a[i], e[i], e[i + 1], a[i + 1], sg, True):
                    F.append((q, k, P((a[i + 1][0] - e[i + 1][0]) / (u1 - u0), sg, -.2)))
    u, a = st[0]
    if a[-1][0] > .02:
        for i, k in enumerate(keys):
            q = ring([P(u, -a[i][0], a[i][1]), P(u, a[i][0], a[i][1]), P(u, a[i + 1][0], a[i + 1][1]), P(u, -a[i + 1][0], a[i + 1][1])])
            F.append((q, transom or k, P(-1, 0, 0)))
    skin(p, F)
    if deck is not None:
        def wd(a):
            for (w0, y0), (w1, y1) in zip(a, a[1:]):
                if y0 <= deck <= y1:
                    return max(0, w0 + (w1 - w0) * (deck - y0) / (y1 - y0) - t)
            return max(0, a[-1][0] - t)
        F, D_ = [], []
        for n, ((u0, a), (u1, e)) in enumerate(zip(st, st[1:])):
            for sg in (-1, 1):
                if a[-1][1] <= deck + .05:
                    continue
                # inside, the same bends as outside
                k0 = max(i for i in range(len(a) - 1) if a[i][1] <= deck and e[i][1] <= deck)
                A = [(wd(a), deck)] + [(max(0, w - t), max(y, deck)) for w, y in a[k0 + 1:]]
                E = [(wd(e), deck)] + [(max(0, w - t), max(y, deck)) for w, y in e[k0 + 1:]]
                for i in range(len(A) - 1):
                    for q in split(u0, u1, A[i], E[i], E[i + 1], A[i + 1], sg, False):
                        F.append((q, inner or keys[-1], P(0, -sg, .2)))
            m_ = 4
            for i in range(m_):
                f0, f1 = -1 + 2 * i / m_, -1 + 2 * (i + 1) / m_
                q = ring([P(u0, f0 * wd(a), deck), P(u0, f1 * wd(a), deck), P(u1, f1 * wd(e), deck), P(u1, f0 * wd(e), deck)])
                if len(q) > 2:
                    D_.append((q, deck_key[(i + n) % 2], (0, 1, 0)))
        a = st[0][1]
        if a[-1][1] > deck + .05 and wd(a) > .02:
            F.append(([P(st[0][0] + t, -wd(a), deck), P(st[0][0] + t, wd(a), deck), P(st[0][0] + t, a[-1][0] - t, a[-1][1]), P(st[0][0] + t, -a[-1][0] + t, a[-1][1])], inner or keys[-1], P(1, 0, 0)))
        if F:
            skin(p, F)
        skin(p, D_)
    if rail:
        right = [P(u, max(0, a[-1][0] - .02), a[-1][1] + .02) for u, a in st]
        left = [P(u, -max(0, a[-1][0] - .02), a[-1][1] + .02) for u, a in st]
        line = ring(left + right[::-1])
        if st[0][1][-1][0] > .02:           # the transom has its own bar
            tube(p, line, rw * .62, rail, 4)
            s(p, tuple(Vector(left[0]) - Vector((0, .014, 0))), tuple(Vector(right[0]) - Vector((0, .014, 0))), rw * .9, rail)
        else:
            tube(p, line, rw * .62, rail, 4, loop=True)
    return P


def tyre(p, x, y, z, ax="x", R=.34, key="iron"):
    """Old tyre as a fender, its axle along ax."""
    hoop(p, R, .1, (x, y, z), key, 9, 4, ax)["held"] = True


def ringbuoy(p, x, y, z, ax="z", R=.3):
    rev(p, [(-.06, R - .09), (.06, R - .09), (.07, R + .06), (-.07, R + .06)], (x, y, z), "buoy white", 12, tone=lambda k, i: 1 if i % 3 == 0 else 0, axis=ax, closed=True)["held"] = True


@building("Ship_Skiff", (2.1, 1.85, 5.0), 2200, draft=.38, centre=False)
def Ship_Skiff(r):
    """The boat one drives. Bow +z, y = 0 is the waterline, floor at .35, the driver at Seat."""
    p = pivot(r, "Hull")
    D = .35
    st = [(-2.1, [(.55, -.38), (.82, 0), (.9, .4), (.95, .8)]), (-.6, [(.55, -.38), (.86, 0), (.96, .42), (1.0, .82)]), (.9, [(.42, -.36), (.72, 0), (.86, .45), (.93, .88)]),
          (1.9, [(.16, -.26), (.36, 0), (.5, .5), (.6, .98)]), (2.5, [(0, -.05), (0, .1), (0, .56), (0, 1.1)])]
    boat(p, st, ("hull_d", "white", "teal"), "cream", D, ("wood_l", "wood"), "wood", .13)
    point(r, "Seat", (0, D, -.45))
    # bench, console with the wheel, a crate for the catch
    b(p, (1.66, .1, .42), (0, D + .36, -1.5), "wood", 0)
    b(p, (1.4, .33, .3), (0, D + .165, -1.5), "teal_d", 0)
    b(p, (.62, .74, .36), (0, D + .36, .78), "teal_d", .04)
    skin(p, [([(-.27, D + .745, .62), (.27, D + .745, .62), (.27, D + .8, .92), (-.27, D + .8, .92)], "petrol_l", (0, 1, -.2))])
    for x, k in ((-.14, "glow_green"), (.14, "glow_amber")):
        c(p, .06, .05, (x, D + .78, .78), k, 7)
    y = D + .74
    skin(p, [([(-.4, y, 1.02), (.4, y, 1.02), (.34, y + .52, 1.16), (-.34, y + .52, 1.16)], "glass", (0, .2, -1)), ([(-.4, y, 1.032), (.4, y, 1.032), (.34, y + .52, 1.172), (-.34, y + .52, 1.172)], "glass", (0, -.2, 1))])
    tube(p, [(-.42, y - .04, 1.03), (-.36, y + .54, 1.17), (.36, y + .54, 1.17), (.42, y - .04, 1.03)], .03, "steel", 5)
    b(p, (.88, .06, .3), (0, y - .02, .98), "wood", 0)
    g = pivot(r, "Anim_Wheel", (0, D + .68, .52))
    hoop(g, .21, .035, (0, 0, 0), "wood", 10, 4, "z")
    for i in range(3):
        t = math.pi * i / 3
        s(g, (-math.cos(t) * .27, -math.sin(t) * .27, 0), (math.cos(t) * .27, math.sin(t) * .27, 0), .035, "wood_l")
    axle(c(g, .05, .22, (0, 0, .05), "brass", 6, "z"))
    # stern: motor on its bracket
    b(p, (.36, .34, .1), (0, .66, -2.12), "wood_d", 0)
    g = pivot(r, "Anim_Motor", (0, .86, -2.24))
    b(g, (.34, .36, .44), (0, .26, -.04), "hull", .06)
    b(g, (.36, .07, .46), (0, .2, -.04), "white", 0)
    b(g, (.14, .94, .2), (0, -.37, -.06), "iron", 0)
    s(g, (0, .16, .1), (.12, .2, .62), .06, "iron")
    c(g, .19, .05, (0, -.86, -.2), "brass", 3, "z")
    b(g, (.1, .16, .3), (0, -.82, -.08), "iron", 0)
    # bow locker, rope, lamp, flag, fenders
    skin(p, [([(-.55, .93, 1.86), (.55, .93, 1.86), (0, 1.05, 2.42)], "wood", (0, 1, 0)), ([(-.55, .93, 1.86), (.55, .93, 1.86), (.4, D, 1.86), (-.4, D, 1.86)], "wood_d", (0, 0, -1))])
    hoop(p, .17, .06, (0, .99, 2.0), "rope", 8, 4)
    s(p, (0, 1.0, 2.3), (0, 1.5, 2.3), .04, "iron")
    c(p, .08, .14, (0, 1.55, 2.3), "glow_amber", 6)
    s(p, (.7, .32, -1.95), (.7, 1.72, -1.95), .035, "iron")
    c(p, .06, .12, (.7, 1.77, -1.95), "glow_white", 6)
    skin(p, [([(.7, 1.68, -1.97), (.7, 1.36, -1.97), (.7, 1.4, -2.42), (.7, 1.66, -2.44)], "hazard", (-1, 0, 0)), ([(.712, 1.68, -1.97), (.712, 1.36, -1.97), (.712, 1.4, -2.42), (.712, 1.66, -2.44)], "hazard", (1, 0, 0))])
    for sg in (-1, 1):
        for z in (-1.2, .3):
            c(p, .09, .34, (sg * .98, .52, z), "white", 6)["held"] = True
    b(p, (.42, .3, .32), (-.55, D + .15, .15), "box_y", 0)
    b(p, (.3, .05, .2), (-.55, D + .3, .15), "fish", 0)
    col(r, "Boat", (1.9, .9, 4.6), (0, .25, 0))


def fish_shape(x, y, L_, H_):
    """Outline of a herring, head to -x."""
    U_ = [(-.5, .0), (-.44, .16), (-.3, .3), (-.08, .4), (.12, .34), (.3, .16), (.36, .1), (.5, .36), (.46, 0.0), (.5, -.34), (.36, -.1), (.28, -.18), (.08, -.34), (-.14, -.4), (-.34, -.28), (-.46, -.12)]
    return [(x + u * L_, y + v * H_) for u, v in U_]


def outline(sd, pts, w, key, t):
    """Neon tube along a closed line on a wall."""
    for i, a in enumerate(pts):
        s(sd.r, sd.at(*a, t), sd.at(*pts[(i + 1) % len(pts)], t), w, key)["held"] = True


@building("Ship_Barge", (26, 9, 12), 9000, draft=KEEL)
def Ship_Barge(r):
    """The Lucky Herring. Deck at 0, boats land in the north at x = 7. Hall x -11 to 4, z -3.9 to 5.4, doors east and south."""
    hull = pivot(r, "Hull")
    for y0, y1, k, o in ((-KEEL, -.75, "hull_d", .15), (-.75, -.2, "hull_k", .05), (-.2, 0.0, "brass", 0)):
        X, Z = 13 - o, 6 - o
        skin(hull, [([(-X, y0, -Z), (X, y0, -Z), (X, y1, -Z), (-X, y1, -Z)], k, (0, 0, -1)), ([(-X, y0, Z), (X, y0, Z), (X, y1, Z), (-X, y1, Z)], k, (0, 0, 1)),
                    ([(-X, y0, -Z), (-X, y0, Z), (-X, y1, Z), (-X, y1, -Z)], k, (-1, 0, 0)), ([(X, y0, -Z), (X, y0, Z), (X, y1, Z), (X, y1, -Z)], k, (1, 0, 0))])
    for x in (-10.5, -6, -1.5, 3, 7.5, 11.5):
        tyre(hull, x, -.55, -5.92, "z", .3)
    for z in (-3, 1.5):
        tyre(hull, -12.92, -.55, z, "x", .3)
    X0, X1, Z0, Z1, HH, T_ = -11.0, 4.0, -3.9, 5.4, 3.5, .3
    fl = pivot(r, "Floor_Deck")
    flat(fl, planks(-13, X0, -6, 6, 3, DECK) + planks(X0, X1, -6, Z0, 4, DECK) + planks(X0, X1, Z1, 6, 5, DECK, .6) + planks(X1, 13, -6, 6, 6, DECK), .02)
    col(r, "Floor", (26, .1, 12), (0, -.03, 0))
    flat(pivot(r, "Floor"), chequer(X0, X1, Z0, Z1, ("pink_d", "violet_d"), 1.55), .02)
    # walls
    door_e, door_s = (-1.1, .9, 0, 2.6), (-3.4, -1.6, 0, 2.6)
    ws = [(-9.9, -8.1, 1.0, 2.5), (-7.2, -5.4, 1.0, 2.5), door_s, (.2, 2.6, 1.0, 2.5)]
    p = pivot(r, "Wall_S")
    So = cabin(p, "z", -1, Z0, X0 + .1, X1 - .024, 0, HH, ws, T_, "red", None, False)
    So.many([(rect(a, e, u, v), "brass") for a, e, u, v in cells(X0 + .1, X1 - .03, 2.86, 3.02, ws)] + [(rect(a, e, u, v), "red_d") for a, e, u, v in cells(X0 + .1, X1 - .03, .06, .8, ws)], .012)
    for a, e, u, v in (ws[0], ws[1], ws[3]):
        pane(So, (a + e) / 2, u, v, e - a, "brass", 2, 1, True, deep=.16, sill="brass")
    frame(So, -2.5, 0, 1.8, 2.6, "brass", .08)
    flat(p, [(rect(-3.4, -1.6, Z0, Z0 + T_), "red")], .034)
    ringbuoy(p, -.65, 1.75, Z0 - .08)
    ww = [(-2.6, -.8, 1.0, 2.5), (2.0, 3.8, 1.6, 2.5)]
    p = pivot(r, "Wall_W")
    W = cabin(p, "x", -1, X0, Z0, Z1, 0, HH, ww, T_, "red", None, False)
    W.many([(rect(Z0, Z1, 2.86, 3.02), "brass"), (rect(Z0, Z1, .06, .8), "red_d")], .012)
    pane(W, -1.7, 1.0, 2.5, 1.8, "brass", 2, 1, True, deep=.16, sill="brass")
    pane(W, 2.9, 1.6, 2.5, 1.8, "brass", 1, 1, False, True, deep=.16, sill="brass")
    trim = ("violet_d", "cloth_r", "brass")
    p = pivot(r, "Wall_N")
    No = Side(p, "z", 1, Z1)
    solid(No, X0 + .1, X1 - .024, .044, HH - .03, T_, "red")["held"] = True
    Ship.lining(Side(p, "z", -1, Z1 - T_), X0 + T_, X1 - T_, 0, trim, (), HH - .04)
    p = pivot(r, "Wall_E")
    Eo = Side(p, "x", 1, X1)
    solid(Eo, Z0 + .1, Z1 - .1, .044, HH - .042, T_, "red", [door_e])["held"] = True
    E_ = Side(p, "x", -1, X1 - T_)
    Ship.lining(E_, Z0 + T_, Z1 - T_, 0, trim, [door_e], HH - .05)
    frame(E_, -.1, 0, 2.0, 2.6, "brass", .06)
    frame(Eo, -.1, 0, 2.0, 2.6, "brass", .06)
    flat(p, [(rect(X1 - T_, X1, -1.1, .9), "red")], .034)
    for sd, nm, a0, a1, hs in ((So, "S", X0, X1, [door_s]), (W, "W", Z0, Z1, []), (No, "N", X0, X1, []), (Eo, "E", Z0, Z1, [door_e])):
        cabin_col(r, sd, "Wall_" + nm, 0, HH, hs, a0, a1, T_)
    # vault in the north-west corner
    p = pivot(r, "Inner_Vault")
    I = Side(p, "z", -1, 1.4)
    solid(I, X0 + .28, -6.4, .06, 2.9, .25, "steel_d", [(-9.4, -7.7, 0, 2.5)])["held"] = True
    I.many([(rc(X0 + .9 + .62 * i, 2.72, .5, .2), "steel") for i in range(6)], .012)
    frame(I, -8.55, 0, 1.7, 2.5, "brass", .09, .16)
    J = Side(p, "x", 1, -6.4)
    solid(J, 1.6, Z1 - T_ + .05, .075, 2.88, .25, "steel_d")["held"] = True
    I.col(r, "Wall_Inner", (X0 + .3 - 9.4) / 2, 1.45, -9.4 - X0 - .3, 2.9, .25, -.12)
    I.col(r, "Wall_Inner", (-7.7 - 6.4) / 2, 1.45, 1.3, 2.9, .25, -.12)
    J.col(r, "Wall_Inner", (1.4 + Z1 - T_) / 2, 1.45, Z1 - T_ - 1.4, 2.9, .25, -.12)
    g = pivot(r, "Inner_VaultDoor")             # the round door stands open against the wall beside it
    c(g, 1.0, .2, (-6.55, 1.2, 1.2), "steel", 14, "z")
    c(g, .8, .26, (-6.55, 1.2, 1.18), "steel_d", 14, "z")
    c(g, .3, .34, (-6.55, 1.2, 1.15), "brass", 10, "z")
    for i in range(3):
        t = math.pi * i / 3
        s(g, (-6.55 - math.cos(t) * .5, 1.2 - math.sin(t) * .5, .99), (-6.55 + math.cos(t) * .5, 1.2 + math.sin(t) * .5, .99), .07, "brass")
    b(g, (1.0, .24, .22), (-6.55, .12, 1.2), "iron", 0)
    block(r, "VaultDoor", 1.9, 2.2, .4, -6.6, 0, 1.15)
    q = pivot(r, "Room")
    b(q, (3.7, 1.9, .5), (-8.65, .95, 4.8), "steel", .02)
    f = Side(q, "z", -1, 4.55)
    f.many([(rc(-10.2 + .52 * i, .38 + .46 * j, .44, .38), "steel_d" if (i * 3 + j) % 5 else "iron") for i in range(7) for j in range(4)], .012)
    f.many([(rc(-10.06 + .52 * i, .38 + .46 * j, .06, .06), "brass") for i in range(7) for j in range(4)], .024)
    block(r, "Lockers", 3.7, 1.9, .55, -8.65, 0, 4.8)
    g_ = random.Random(2)
    for i in range(7):
        skin(q, [([(-8.2 + .24 * i + math.cos(i * 2.1) * u - math.sin(i * 2.1) * v, .034 + .004 * i, 3.5 + .3 * math.sin(i * 5) + math.sin(i * 2.1) * u + math.cos(i * 2.1) * v) for u, v in ((-.15, -.07), (.15, -.07), (.15, .07), (-.15, .07))], "paper" if i % 2 else "green", (0, 1, 0))])
    # stage: red curtain, microphone, piano
    b(q, (5.4, .34, 1.7), (-3.3, .17, 4.2), "wood_d", .03)
    flat(q, planks(-5.95, -.65, 3.4, 5.0, 9, ("wood_l", "wood")), .355)
    for i in range(9):
        c(q, .07, .06, (-5.8 + .625 * i, .2, 3.33), "glow_amber", 6, "z")
    F = []
    for i in range(18):
        x = -5.95 + .3 * i
        z0_, z1_ = 4.98 - .1 * (i % 2), 4.98 - .1 * ((i + 1) % 2)
        F.append(([(x, .36, z0_), (x + .3, .36, z1_), (x + .3, 3.1, z1_), (x, 3.1, z0_)], "poppy" if i % 2 else "poppy_d", (0, 0, -1)))
    skin(q, F)
    b(q, (5.6, .3, .2), (-3.3, 3.12, 4.92), "brass", 0)["held"] = True
    c(q, .16, .06, (-3.3, .38, 3.85), "iron", 8)
    c(q, .025, 1.15, (-3.3, .93, 3.85), "steel", 5)
    c(q, .06, .14, (-3.3, 1.55, 3.85), "iron", 7)
    b(q, (1.3, 1.05, .5), (-1.55, .86, 4.45), "iron", .03)
    b(q, (1.24, .1, .34), (-1.55, .95, 4.1), "iron", 0)
    b(q, (1.1, .05, .16), (-1.55, 1.01, 4.06), "white", 0)
    c(q, .18, .4, (-1.55, .54, 3.68), "red", 8)
    block(r, "Stage", 5.4, .36, 1.7, -3.3, 0, 4.2)
    block(r, "Piano", 1.3, 1.4, .8, -1.55, 0, 4.4)
    # roulette
    R_ = (-1.2, .8)
    c(q, .4, .8, (R_[0], .4, R_[1]), "wood_d", 8)
    c(q, 1.2, .12, (R_[0], .84, R_[1]), "wood", 14)
    rev(q, [(.88, 1.16), (.98, 1.16), (.98, 1.02), (.92, .98), (.93, .6), (.99, .25), (1.02, .04)], (R_[0], 0, R_[1]), "brass red iron green", 20, tone=lambda k, i: 0 if k in (0, 1, 2, 4, 5) else (3 if i == 0 else 1 + i % 2))
    c(q, .06, .24, (R_[0], 1.1, R_[1]), "brass", 6)
    c(q, .05, .06, (R_[0] + .7, .97, R_[1] - .3), "white", 6)
    block(r, "Roulette", 2.2, 1.0, 1.7, R_[0], 0, R_[1])
    block(r, "Roulette", 1.7, 1.0, 2.2, R_[0], 0, R_[1])
    # card table, chips
    K = (1.6, -2.1)
    c(q, .1, .74, (K[0], .37, K[1]), "wood_d", 6)
    c(q, .8, .08, (K[0], .76, K[1]), "wood", 10)
    c(q, .7, .05, (K[0], .795, K[1]), "green", 10)
    for i, (a, e, k, n) in enumerate(((-.3, -.2, "red", 4), (-.12, -.34, "blue", 2), (.34, .1, "banana", 6), (.16, .34, "white", 3))):
        c(q, .06, .03 * n + .03, (K[0] + a, .8 + .015 * n, K[1] + e), k, 7)
    for i, a in enumerate((-.12, .05, .22)):
        bl(q, (.1, .03, .15), (K[0] + a, .822, K[1] - .1), "white", rot_y=12 * i - 10)
    block(r, "Cards", 1.5, .8, 1.5, K[0], 0, K[1])
    # bar
    b(q, (4.2, 1.02, .6), (-8.3, .51, -1.35), "violet", .03)
    b(q, (4.4, .08, .78), (-8.3, 1.05, -1.35), "brass", 0)
    for i in range(5):
        chair(q, None, -10.0 + .85 * i, 0, -.65, 0, "pink", 1)
    for i, k in enumerate(("teal", "coral", "green", "banana", "white")):
        h = .28 if i % 2 else .16
        c(q, .05, h, (-9.9 + .7 * i, 1.07 + h / 2, -1.35 + .1 * (i % 3)), k, 6)
    block(r, "Bar", 4.4, 1.1, 1.3, -8.3, 0, -1.1)
    # slot machines on the eastern wall
    for i, z in enumerate((2.0, 2.95, 3.9)):
        b(q, (.66, 1.7, .76), (3.33, .85, z), ("coral", "teal", "violet")[i], .05)
        f = Side(q, "x", -1, 3.0)
        f.many([(rc(z, 1.2, .56, .36), "white")], .012)
        f.many([(rc(z + (j - 1) * .17, 1.2, .13, .22), ("glow_red", "glow_amber", "glow_teal")[(i + j) % 3]) for j in range(3)], .024)
        f.box(z, .86, .5, .06, .16, "brass", .06)
        s(q, (3.33, 1.0, z - .42), (3.12, 1.35, z - .42), .05, "steel")["held"] = True
        c(q, .06, .08, (3.1, 1.38, z - .42), "red", 6)["held"] = True
    block(r, "Slots", .7, 1.7, 2.8, 3.33, 0, 2.95)
    bulbs(q, (-6.2, 3.1, 1.3), (3.6, 3.1, 1.3), 12, .2, ("glow_amber", "glow_pink", "glow_violet"))
    # deck: rail with a gap at the landing, carpet, tables, palms
    rl = pivot(r, "Rail")
    e = .12
    pts = [(5.6, 6 - e), (-13 + e, 6 - e), (-13 + e, -6 + e), (13 - e, -6 + e), (13 - e, 6 - e), (8.4, 6 - e)]
    for j, ((x0, z0), (x1, z1)) in enumerate(zip(pts, pts[1:])):
        L_ = math.hypot(x1 - x0, z1 - z0)
        n = max(1, round(L_ / 1.9))
        for i in range(0 if j == 0 else 1, n + 1):
            x, z = x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n
            s(rl, (x, 0, z), (x, 1.0, z), .08, "brass")
        s(rl, (x0, 1.0 + .012 * (j % 2), z0), (x1, 1.0 + .012 * (j % 2), z1), .09, "red")
        s(rl, (x0, .5 + .012 * (j % 2), z0), (x1, .5 + .012 * (j % 2), z1), .05, "brass")
        col(r, "Rail", (abs(x1 - x0) + .15, 1.1, abs(z1 - z0) + .15), ((x0 + x1) / 2, .55, (z0 + z1) / 2))
    flat(rl, [(rect(5.7, 8.3, 5.5, 5.98), "hazard"), (rect(4.05, 7.8, -.75, .55), "red"), (rect(6.2, 7.8, .55, 5.5), "red")], .034)
    for x in (5.6, 8.4):
        c(rl, .16, 2.4, (x, 1.2, 5.85), "brass", 8)
        c(rl, .2, .3, (x, 2.5, 5.85), "glow_pink", 8)
    for i, (x, z) in enumerate(((10.4, 3.3), (10.6, -1.0), (7.4, -3.6))):
        c(rl, .06, .72, (x, .36, z), "iron", 6)
        c(rl, .52, .05, (x, .74, z), "white", 10)
        lantern(rl, x, .755, z)
        chair(rl, None, x - .85, 0, z + .1, 90, "pink", 0)
        chair(rl, None, x + .85, 0, z - .1, -90, "teal", 0)
        block(r, "Table", 2.1, .75, .9, x, 0, z)
    for x, z in ((4.6, 1.8), (4.6, -2.2)):
        b(rl, (.7, .6, .7), (x, .3, z), "brass", .04)
        for i in range(5):
            t = 2 * math.pi * i / 5 + x
            skin(rl, [([(x, .6, z), (x + math.cos(t - .3) * .45, 1.25, z + math.sin(t - .3) * .45), (x + math.cos(t) * .55, 1.2, z + math.sin(t) * .55), (x + math.cos(t + .3) * .45, 1.25, z + math.sin(t + .3) * .45)], ("leaf", "leaf_l")[i % 2], (0, 1, 0))])
        block(r, "Planter", .7, 1.1, .7, x, 0, z)
    # roof with the sign
    ro = pivot(r, "Roof")
    b(ro, (X1 - X0 + .7, .22, Z1 - Z0 + .7), ((X0 + X1) / 2, HH + .1, (Z0 + Z1) / 2), "brass", .04)["held"] = True
    flat(ro, planks(X0 - .2, X1 + .2, Z0 - .2, Z1 + .2, 12, ("violet_d", "violet", "violet_d"), 1.2), HH + .222)
    for i in range(16):
        c(ro, .08, .1, (X0 - .2 + (X1 - X0 + .4) * i / 15, HH + .1, Z0 - .4), ("glow_amber", "glow_pink")[i % 2], 6, "z")["held"] = True
    for i in range(10):
        c(ro, .08, .1, (X0 - .4, HH + .1, Z0 - .2 + (Z1 - Z0 + .4) * i / 9), ("glow_amber", "glow_pink")[i % 2], 6, "x")["held"] = True
    y, zz = HH + .2, -.4
    sd = Side(ro, "z", -1, zz)
    fish = fish_shape(-3.5, y + 3.35, 10.6, 4.1)
    F = [([sd.at(a, h) for a, h in fish], "petrol_d", (0, 0, -1)), ([(a, h, zz + .25) for a, h in fish], "petrol_d", (0, 0, 1))]
    for a, e_ in zip(fish, fish[1:] + fish[:1]):        # rim; the outline runs clockwise seen from the south
        F.append(([(a[0], a[1], zz), (e_[0], e_[1], zz), (e_[0], e_[1], zz + .25), (a[0], a[1], zz + .25)], "steel_d", (a[1] - e_[1], e_[0] - a[0], 0)))
    skin(ro, F)
    sd.many([([(-8.1, y + 3.3), (-6.7, y + 4.3), (-4.3, y + 4.85), (-2.2, y + 4.5), (0, y + 3.5), (-2.2, y + 3.35), (-5, y + 3.2)], "teal_d")], .012)
    for x in (-7, -4.6, -2.2, 0):
        s(ro, (x, y, zz + .4), (x, y + 2.6, zz + .2), .12, "steel_d")["held"] = True
        s(ro, (x, y, zz + 1.7), (x, y + 3.0, zz + .22), .09, "steel_d")["held"] = True
    g = pivot(ro, "Light_Herring")
    sg_ = Side(g, "z", -1, zz)
    outline(sg_, fish, .13, "glow_pink", .1)
    for x0, y0, x1, y1 in ((-7.35, 4.35, -6.95, 3.4), (-6.95, 3.4, -7.4, 2.35), (-5.4, 4.0, -4.9, 3.4), (-4.9, 3.4, -5.4, 2.8), (-3.9, 4.1, -3.4, 3.4), (-3.4, 3.4, -3.9, 2.7), (-2.4, 3.9, -1.9, 3.4), (-1.9, 3.4, -2.4, 2.9), (-.95, 3.7, -.6, 3.4), (-.6, 3.4, -.95, 3.05)):
        s(g, sg_.at(x0, y + y0, .1), sg_.at(x1, y + y1, .1), .1, "glow_teal")["held"] = True
    c(g, .26, .1, sg_.at(-7.9, y + 3.65, .1), "glow_amber", 10, "z")["held"] = True
    text(g, "LUCKY HERRING", (-3.5, y + .72, zz - .05), (0, 0, -1), .52, "glow_amber", .2)
    b(ro, (10.2, 1.1, .12), (-3.5, y + .72, zz + .02), "violet_d", 0)["held"] = True


def house(p, x, y, z, w, h, d, key="white", trim="teal", lit=False, roof="hull_w", wy=.58, wh=.42, door=None, n=(2, 2), over=.14):
    """Deckhouse of a boat, windows on all four sides (a boat turns). w along x, d along z. door: side with a door, "N", "E", "S", "W"."""
    b(p, (w, h, d), (x, y + h / 2, z), key, 0)
    for ax, sg, half, wid, name in (("z", 1, d / 2, w, "N"), ("x", 1, w / 2, d, "E"), ("z", -1, d / 2, w, "S"), ("x", -1, w / 2, d, "W")):
        mid = x if ax == "z" else z
        sd = Side(p, ax, sg, (z if ax == "z" else x) + sg * half)
        P = [(rect(mid - wid / 2 + .02, mid + wid / 2 - .02, y + .03, y + h * .16), trim)]
        k = n[0] if ax == "z" else n[1]
        g_ = []
        for i in range(k):
            a = mid + wid * ((i + .5) / k - .5)
            if name == door and i == k - 1:
                P.append((rc(a, y + h * .43, min(.72, wid / k * .8), h * .8), trim))
                g_.append((rc(a, y + h * .64, min(.4, wid / k * .5), h * .28), "glow_window" if lit else "glass_d"))
                continue
            q = wid / k * .74
            P.append((rc(a, y + h * wy, q + .1, h * wh + .1), trim))
            g_.append((rc(a, y + h * wy, q, h * wh), "glow_window" if lit else "glass_d"))
            if not lit:
                e = h * wh / 2
                g_.append(([(a - q * .3, y + h * wy - e * .85), (a - q * .1, y + h * wy - e * .85), (a + q * .28, y + h * wy + e * .85), (a + q * .08, y + h * wy + e * .85)], "glass"))
        sd.many(P, .012)
        sd.many(g_[:], .026) if lit else (sd.many([q for q in g_ if q[1] != "glass"], .026), sd.many([q for q in g_ if q[1] == "glass"], .04))
    b(p, (w + 2 * over, .1, d + 2 * over), (x, y + h + .03, z), roof, 0)


def hull_col(r, L_, w, h, y=0.0, ax="z", name="Hull"):
    """Three boxes for a hull that narrows towards the bow (+)."""
    for u, l, k in ((-L_ * .2, L_ * .6, 1.0), (L_ * .22, L_ * .24, .8), (L_ * .4, L_ * .16, .42)):
        col(r, name, (w * k, h, l) if ax == "z" else (l, h, w * k), (0, y + h / 2, u) if ax == "z" else (u, y + h / 2, 0))


def turn_over(r):
    """Mirrors a finished model in x, moving parts included."""
    M = Matrix.Diagonal((-1, 1, 1, 1))
    for o in r.children_recursive:
        o.matrix_parent_inverse = M @ o.matrix_parent_inverse @ M
        o.matrix_basis = M @ o.matrix_basis @ M
        if o.type == "MESH":
            o.data.transform(M)
            o.data.flip_normals()
    bpy.context.view_layer.update()


@building("Ship_GhostLiner", (60, 18, 14.8), 9000, draft=KEEL, centre=False)
def Ship_GhostLiner(r):
    """White steamer ADIEU, bow +x. y = 0 is the promenade deck before the house (x 9 to 29), its tables are laid. It moors with its northern
    side: Anim_Gangway lies on the quay at x = 17, pivot at the side of the ship; -70 degrees around x folds it up."""
    # everything but the name is written with the bow at -x and turned over at the end
    p = pivot(r, "Hull")
    st = []
    # u, half width at the keel / waterline / deck / top; the well deck in the stern is low
    for u, k, w, d, top in ((-30, 0, 0, 0, 0), (-28, .5, 1.1, 2.0, 0), (-25, 1.9, 3.1, 4.2, 0), (-21.5, 3.6, 5.0, 5.7, 0), (-18.4, 4.7, 5.8, 6.0, 0), (-9, 5.2, 5.95, 6.0, 0)):
        st.append((u, [(k, -KEEL), (w, -1.0), (d, -.22), (d, .0)]))
    boat(p, st, ("hull_d", "hull_k", "brass"), None, .02, ("wood_l", "wood"), None, t=.0, ax="x")
    st = []
    for u, k, w, d, h in ((-9, 5.2, 5.95, 6.0, 3.0), (10, 5.0, 5.9, 6.0, 3.0), (17, 4.6, 5.6, 5.9, 3.0), (23, 3.6, 4.8, 5.4, 3.12), (27.5, 2.2, 3.4, 4.2, 3.3), (30, .9, 1.7, 2.4, 3.5)):
        st.append((u, [(k, -KEEL), (w, -1.0), (w + (d - w) * .25, -.75), (d if u < 17 else w + (d - w) * .85, h - .3), (d, h)]))
    boat(p, st, ("hull_d", "hull_k", "white", "brass"), None, None, rail=None, ax="x")
    e = st[-1][1]
    skin(p, [([(30, a[1], -a[0]), (30, a[1], a[0]), (30, z[1], z[0]), (30, z[1], -z[0])], k, (1, 0, 0)) for a, z, k in zip(e, e[1:], ("hull_d", "hull_k", "white", "brass"))])
    # deck of the after part
    F = []
    for (u0, a), (u1, e) in zip(st[2:], st[3:]):
        q = [(u0, a[-1][1] - .02, -a[-1][0]), (u0, a[-1][1] - .02, a[-1][0]), (u1, e[-1][1] - .02, e[-1][0]), (u1, e[-1][1] - .02, -e[-1][0])]
        F.append(([v for i, v in enumerate(q) if v not in q[:i]], "wood_l", (0, 1, 0)))
    F.append(([(-9, 2.98, -6), (17, 2.98, -5.9), (17, 2.98, 5.9), (-9, 2.98, 6)], "wood_l", (0, 1, 0)))
    skin(p, F)
    # portholes and the promenade windows below the main deck; the warm ones belong to Light_Windows
    lw = pivot(r, "Light_Windows")
    for sg in (-1, 1):
        S1, L1_ = Side(p, "z", sg, sg * 6.0), Side(lw, "z", sg, sg * 6.0)
        for i in range(13):
            a = -8 + 1.45 * i
            if sg > 0 or not -2.8 < a < 6.6:
                S1.many([(disc(a, 1.5, .34, 8), "brass")], .03)
                L1_.many([(disc(a, 1.5, .24, 8), "glow_window")], .046)

    def tier(x0, x1, z, y0, h, n, k):
        b(p, (x1 - x0, h, 2 * z), ((x0 + x1) / 2, y0 + h / 2, 0), "white", 0)
        for sg in (-1, 1):
            S1, L1_ = Side(p, "z", sg, sg * z), Side(lw, "z", sg, sg * z)
            S1.many([(rc((x0 + x1) / 2, y0 + .2, x1 - x0 - .1, .26), "teal_d")], .012)
            for i in range(n):
                a = x0 + (x1 - x0) * (i + .5) / n
                w = (x1 - x0) / n * .66
                S1.many([(rc(a, y0 + h * .56, w + .14, h * .46 + .14), "brass")], .012)
                L1_.many([(rc(a, y0 + h * .56, w, h * .46), "glow_window")], .03)
        for sg, x in ((-1, x0), (1, x1)):
            S1, L1_ = Side(p, "x", sg, x), Side(lw, "x", sg, x)
            S1.many([(rc(0, y0 + .2, 2 * z - .1, .26), "teal_d")], .012)
            for i in range(k):
                a = -z + 2 * z * (i + .5) / k
                S1.many([(rc(a, y0 + h * .56, 1.1, h * .46 + .14), "brass")], .012)
                L1_.many([(rc(a, y0 + h * .56, .96, h * .46), "glow_window")], .03)
        b(p, (x1 - x0 + 1.3, .14, 2 * z + 1.3), ((x0 + x1) / 2, y0 + h + .05, 0), "wood_l", 0)
        b(p, (x1 - x0 + 1.34, .1, 2 * z + 1.34), ((x0 + x1) / 2, y0 + h - .04, 0), "white", 0)
        Z, X0, X1, y = z + .6, x0 - .6, x1 + .6, y0 + h + .1
        P_ = [(X0, -Z), (X1, -Z), (X1, Z), (X0, Z)]
        for (a, e), (a1, e1) in zip(P_, P_[1:] + P_[:1]):
            s(p, (a, y + .8, e), (a1, y + .8, e1), .07, "white")
            m_ = max(2, round(math.hypot(a1 - a, e1 - e) / 2.4))
            for i in range(m_):
                s(p, (a + (a1 - a) * i / m_, y, e + (e1 - e) * i / m_), (a + (a1 - a) * i / m_, y + .8, e + (e1 - e) * i / m_), .06, "white")
    tier(-7.6, 17.0, 4.7, 2.98, 2.5, 13, 5)
    tier(-5.6, 14.5, 3.7, 5.6, 2.3, 10, 4)
    # bridge
    b(p, (4.4, 2.2, 6.0), (11, 9.1, 0), "white", 0)
    for ax, sg, d, m0, w, n in (("z", -1, 3.0, 11, 4.4, 3), ("z", 1, 3.0, 11, 4.4, 3), ("x", 1, 13.2, 0, 6.0, 5), ("x", -1, -8.8, 0, 6.0, 5)):
        L1_ = Side(lw, ax, sg, sg * d if ax == "z" else abs(d))
        for i in range(n):
            L1_.many([(rc(m0 + w * ((i + .5) / n - .5), 9.5, w / n * .8, .9), "glow_window")], .014)
    b(p, (5.0, .16, 6.8), (11, 10.24, 0), "teal_d", 0)
    c(p, .16, 7.6, (11, 14.1, 0), "white", 7, r2=.09)
    b(p, (.12, .12, 3.4), (11, 15.6, 0), "white", 0)
    c(p, .14, .24, (11, 17.88, 0), "glow_white", 6)
    # two funnels, lifeboats
    for x in (-1.6, 4.6):
        rev(p, [(7.9, 1.35), (10.6, 1.25), (12.2, 1.2), (13.5, 1.15), (13.5, .9), (12.8, .85)], (x, 0, 0), "banana iron teal", 12, tone=lambda k, i: (0, 2, 1, 1, 1)[min(k, 4)])
        tube(p, [(x + 1.4, 7.9, .3), (x + 1.35, 12.8, .3), (x + 1.35, 13.4, .3)], .09, "brass", 5)
    for sg in (-1, 1):
        for x in (-3.6, 1.4, 6.6):
            z = sg * 3.75
            rev(p, [(-1.7, .02), (-1.2, .42), (0, .6), (1.2, .42), (1.7, .02)], (x, 8.75, z), "white", 8, axis="x")
            for a in (-1.0, 1.0):
                s(p, (x + a, 7.95, z), (x + a, 9.0, z), .09, "brass")
    # string of lights over the whole ship
    bulbs(p, (11, 17.6, 0), (-28.6, 3.4, 0), 26, 1.6, ("glow_amber", "glow_white"))
    bulbs(p, (11, 17.6, 0), (29.5, 4.3, 0), 12, 1.0, ("glow_amber", "glow_white"))
    c(p, .08, 3.5, (-28.6, 1.72, 0), "white", 6)
    s(p, (29.5, 3.4, 0), (29.5, 4.4, 0), .08, "white")
    # after deck: hatch, windlass, rail
    b(p, (3.0, .5, 3.2), (20.8, 3.25, 0), "teal", .06)
    b(p, (1.0, .7, 1.8), (25.4, 3.5, 0), "iron", .06)
    rl = [(18.3, 3.03, 5.75), (23, 3.12, 5.3), (27.5, 3.3, 4.1), (29.9, 3.49, 2.3)]
    for sg in (-1, 1):
        for (x0, y0, z0), (x1, y1, z1) in zip(rl, rl[1:]):
            s(p, (x0, y0 + .85, sg * z0), (x1, y1 + .85, sg * z1), .07, "white")
            s(p, (x0, y0 - .04, sg * z0), (x0, y0 + .85, sg * z0), .06, "white")
            s(p, ((x0 + x1) / 2, (y0 + y1) / 2 - .04, sg * (z0 + z1) / 2), ((x0 + x1) / 2, (y0 + y1) / 2 + .85, sg * (z0 + z1) / 2), .06, "white")

    s(p, (29.9, 4.34, -2.3), (29.9, 4.34, 2.3), .07, "white")
    s(p, (29.9, 3.45, 0), (29.9, 4.34, 0), .06, "white")

    # ---- promenade deck
    q = pivot(r, "Deck_0")
    for x0, x1, hw in ((-30, -28, 2.0), (-28, -25, 4.2), (-25, -21.5, 5.7), (-21.5, -9, 6.0)):
        col(r, "Floor", (x1 - x0, .1, 2 * hw), ((x0 + x1) / 2, -.03, 0))
    # the front of the house: a double door with light behind it, stairs left and right, a clock
    W = Side(q, "x", -1, -9.0)
    W.many([(rect(-6, 6, .02, 2.98), "white")], .012)
    W.many([(rect(-6, 6, .02, .45), "teal_d"), (rect(-6, 6, 2.62, 2.95), "teal_d")], .024)
    W.relief([(rc(-1.25, 1.3, .22, 2.6), "brass"), (rc(1.25, 1.3, .22, 2.6), "brass"), (rc(0, 2.68, 2.72, .2), "brass")], .12)
    WL = Side(lw, "x", -1, -9.0)
    WL.many([(rc(-.57, 1.25, 1.0, 2.3), "glow_window"), (rc(.57, 1.25, 1.0, 2.3), "glow_window")] + [(rc(a, 1.55, 1.1, 1.2), "glow_window") for a in (-4.6, -2.9, 2.9, 4.6)], .036)
    W.many([(rc(0, 1.25, .1, 2.3), "brass")] + [(rc(a, 1.55, .08, 1.2), "brass") for a in (-4.6, -2.9, 2.9, 4.6)], .05)
    col(r, "Wall_House", (.5, 3, 12), (-8.75, 1.5, 0))
    flat(q, [(rect(-12.4, -9.05, -.9, .9), "red"), (rect(-23.6, -12.4, -.9, .9), "red")], .034)
    # laid tables
    for i, (x, z) in enumerate(((-12.6, -3.7), (-16.4, -3.7), (-20.2, -3.4), (-21.9, 2.9), (-25.4, 0))):
        c(q, .34, .06, (x, .075, z), "brass", 8)
        c(q, .07, .74, (x, .4, z), "brass", 6)
        c(q, .72, .5, (x, .56, z), "white", 10, r2=.66)
        for a in (-1, 1):
            c(q, .16, .03, (x + a * .36, .82, z), "sky", 8)
            c(q, .035, .16, (x + a * .28, .88, z + .26), "glass", 5)
            chair(q, None, x + a * 1.1, 0, z, -90 * a, "brass", 0)
        lantern(q, x, .8, z)
        block(r, "Table", 2.7, .8, 1.3, x, 0, z)
    # the grand piano that plays the waltz
    px, pz = -11.6, 3.3
    pts = [(-.9, -.75), (.75, -.75), (.95, -.3), (.6, .2), (.2, .75), (-.4, .95), (-.9, .7)]
    extr(q, [(px + a, pz + e) for a, e in pts], .62, .95, "iron")
    for a, e in ((-.7, -.55), (.6, -.5), (-.5, .6)):
        c(q, .06, .64, (px + a, .33, pz + e), "brass", 6)
    b(q, (1.4, .06, .24), (px - .05, .72, pz - .84), "white", 0)
    skin(q, [([(px - .9, .97, pz + .7), (px - .9, .97, pz - .5), (px - .75, 1.75, pz - .4), (px - .75, 1.75, pz + .7)], "iron", (-1, 0, 0)), ([(px - .888, .97, pz + .7), (px - .888, .97, pz - .5), (px - .738, 1.75, pz - .4), (px - .738, 1.75, pz + .7)], "leather", (1, .2, 0))])
    c(q, .22, .44, (px, .26, pz - 1.5), "red", 9)
    block(r, "Piano", 2.0, 1.1, 1.9, px, 0, pz)
    # rail, gap at x = -18 on the northern side
    R_ = [(-9, 5.9), (-18.6, 5.9), (-21.5, 5.6), (-25, 4.1), (-28, 1.9), (-29.8, .12)]
    for sg in (-1, 1):
        for (x0, z0), (x1, z1) in zip(R_, R_[1:]):
            L_ = math.hypot(x1 - x0, z1 - z0)
            spans = [(x0, x1)] if not (sg > 0 and x0 == -9) else [(-9, -15.5), (-18.5, -18.6)]
            for a, e in spans:
                f = lambda x, z_: z0 + (z1 - z0) * ((x - x0) / (x1 - x0) if x0 != x1 else 0)
                za, ze = (z0, z1) if x0 == x1 else (f(a, 0), f(e, 0))
                l_ = math.hypot(e - a, ze - za)
                s(q, (a, .98, sg * za), (e, .98, sg * ze), .09, "wood")
                s(q, (a, .5, sg * za), (e, .5, sg * ze), .05, "white")
                n = max(1, round(l_ / 1.5))
                for i in range(n + 1):
                    s(q, (a + (e - a) * i / n, 0, sg * (za + (ze - za) * i / n)), (a + (e - a) * i / n, .98, sg * (za + (ze - za) * i / n)), .07, "white")
                yaw = -math.degrees(math.atan2(sg * (ze - za), e - a))
                bev.box("COL_Rail", (l_ + .1, 1.1, .16), ((a + e) / 2, .55, sg * (za + ze) / 2), m("concrete"), r, bevel=0, rot_y=yaw)
    flat(q, [(rect(-18.3, -15.7, 5.0, 5.92), "hazard")], .034)
    for x in (-18.45, -15.55):
        c(q, .1, 1.5, (x, .75, 5.86), "brass", 6)
        c(q, .15, .22, (x, 1.6, 5.86), "glow_amber", 7)
    g = pivot(r, "Anim_Gangway", (-17, .02, 6.02))
    for i in range(7):
        b(g, (2.5, .07, .38), (0, .035, .19 + .39 * i), ("wood_l", "wood")[i % 2], 0)
        b(g, (2.5, .03, .05), (0, .085, .36 + .39 * i), "hazard", 0)
    for x in (-1.28, 1.28):
        b(g, (.08, .14, 2.72), (x, .06, 1.36), "brass", 0)
        for z in (.12, 1.36, 2.6):
            s(g, (x, .1, z), (x, .95, z), .06, "white")
        s(g, (x, .95, .08), (x, .95, 2.64), .07, "brass")
    ringbuoy(q, -9.12, 1.5, 3.75, "x")
    ringbuoy(q, -9.12, 1.5, -3.75, "x")
    turn_over(r)
    So = Side(p, "z", -1, -6.0)
    text(p, "ADIEU", So.at(-2, 1.9, .03), So.n, .95, "teal_d", .22)


@building("Ship_FireBarge", (14, 3, 6), 2600, draft=.9)
def Ship_FireBarge(r):
    """Barge full of barrels, adrift. y = 0 is the waterline, deck at .7. Barrels Anim_Barrel_0 to 7, pivot at their foot."""
    p = pivot(r, "Hull")
    prof = [(-7, .55), (-6.2, -.35), (-5.2, -.9), (5.2, -.9), (6.2, -.35), (7, .55), (7, .85), (-7, .85)]
    F = []
    for sg in (-1, 1):
        F += [([(x, y, sg * 3) for x, y in prof], "hull_k", (0, 0, sg)), ([(x, y, sg * 2.86) for x, y in ((-6.9, .68), (6.9, .68), (6.9, 1.0), (-6.9, 1.0))], "rust", (0, 0, -sg))]
    for (x0, y0), (x1, y1) in zip(prof[:6], prof[1:7]):
        F.append(([(x0, y0, -3), (x1, y1, -3), (x1, y1, 3), (x0, y0, 3)], "rust", (y1 - y0 if x0 > 0 else -(y0 - y1), -.5, 0)))
    F.append(([(-7, .55, -3), (-7, .85, -3), (-7, .85, 3), (-7, .55, 3)], "hull", (-1, 0, 0)))
    skin(p, F)
    flat(p, planks(-6.95, 6.95, -2.88, 2.88, 3, ("wood_d", "deck_d", "char"), .58), .7)
    for sg in (-1, 1):
        b(p, (14, .24, .16), (0, .92, sg * 2.92), "hull", 0)
        Side(p, "z", sg, sg * 3).many([(rc(0, .32, 11.6, .22), "hazard")] + [(rc(-4.5 + 3 * i, -.1, .06, .8), "rust") for i in range(4)], .012)
        b(p, (.16, .24, 5.7), (sg * 6.92, .93, 0), "hull", 0)
    # scorched planks, tarpaulins, crates in the middle: the freight worth saving
    flat(p, [(disc(x, z, R, 9), "char") for x, z, R in ((-4.4, -.6, 1.3), (4.6, .9, 1.1))], .712)
    for x, z, w, h, d, k, yaw in ((-.75, -.2, 1.3, 1.0, 1.3, "box_t", 6), (.8, .3, 1.2, .8, 1.2, "box_y", -8), (-.6, -.15, 1.0, .7, 1.0, "wood_l", 14)):
        y = .7 if k != "wood_l" else 1.68
        b(p, (w, h, d), (x, y + h / 2, z), k, .03, rot_y=yaw)
        b(p, (w + .05, .1, d + .05), (x, y + h * .5, z), "wood_d", 0, rot_y=yaw)
    text(p, "FRAGILE", (-.72, 1.38, -.93), (0, 0, -1), .11, "white", .24)
    col(r, "Hull", (14, 1.5, 6), (0, -.05, 0))
    col(r, "Freight", (3, 1.6, 1.6), (0, 1.5, 0))
    spots = [(-5.6, -1.7), (-4.2, 1.6), (-3.0, -1.9), (-5.7, .4), (3.0, 1.9), (4.1, -1.7), (5.7, -.5), (5.4, 1.7)]
    for i, (x, z) in enumerate(spots):
        g = pivot(r, f"Anim_Barrel_{i}", (x, .69, z))
        k = ("red", "hull", "hazard", "red", "blue", "red", "hull", "hazard")[i]
        c(g, .33, 1.0, (0, .5, 0), k, 10)
        for y in (.32, .68):
            c(g, .355, .06, (0, y, 0), "iron", 10)
        c(g, .27, .04, (0, 1.01, 0), "iron", 10)
        c(g, .06, .06, (.12, 1.04, .05), "brass", 6)
        col(r, "Barrel", (.62, 1.0, .62), (x, 1.2, z))
    # a rope that burned through, a lamp post, a steering oar
    b(p, (.14, 2.2, .14), (-6.5, 1.8, 2.3), "wood_d", 0)
    s(p, (-6.5, 2.85, 2.3), (-6.0, 2.85, 2.1), .06, "iron")
    lantern(p, -6.0, 2.55, 2.1, "glow_amber", 1.2)
    s(p, (-6.0, 2.86, 2.1), (-6.0, 2.5, 2.1), .03, "iron")
    bitts(p, r, 6.2, .7, -2.2)


@building("Ship_PilotBoat", (3.4, 5.2, 9.0), 2200, draft=.7, centre=False)
def Ship_PilotBoat(r):
    """The pilot, bow +z, y = 0 is the waterline. Stern deck at .5, free for the passengers."""
    p = pivot(r, "Hull")
    st = [(-4.4, [(1.0, -.6), (1.4, 0), (1.5, .55), (1.55, .95)]), (-1, [(1.0, -.7), (1.5, 0), (1.64, .58), (1.68, 1.0)]), (1.8, [(.7, -.66), (1.2, 0), (1.45, .68), (1.55, 1.15)]),
          (3.4, [(.25, -.5), (.6, 0), (.85, .78), (.98, 1.35)]), (4.5, [(0, -.2), (0, 0), (0, .95), (0, 1.55)])]
    boat(p, st, ("hull_d", "buoy", "white"), "white", .5, ("deck", "wood"), "iron", .16)
    house(p, 0, .5, .9, 2.0, 2.1, 2.3, "white", "teal_d", True, "buoy", .66, .36, "S", (2, 2))
    for sg in (-1, 1):
        sd = Side(p, "x", sg, sg * 1.0)
        text(p, "PILOT", sd.at(.9, 1.02, .02), sd.n, .24, "buoy", .26)
    c(p, .07, 1.9, (0, 3.6, .4), "white", 6)
    b(p, (.9, .1, .16), (0, 3.95, .4), "white", 0)
    c(p, .13, .24, (0, 4.6, .4), "glow_white", 7)
    c(p, .1, .16, (0, 4.42, .4), "glow_red", 7)
    s(p, (.6, 2.6, -.1), (.6, 5.15, -.3), .035, "iron")
    c(p, .2, .26, (-.6, 2.86, 1.7), "steel_d", 8, "z")
    c(p, .16, .05, (-.6, 2.86, 1.84), "glow_beam", 8, "z")
    c(p, .04, .2, (-.6, 2.7, 1.7), "iron", 5)
    # bench in the stern, life rings, fenders
    b(p, (2.2, .4, .5), (0, .68, -3.9), "wood", .03)
    ringbuoy(p, .55, 1.35, -.32, "z", .28)
    for sg in (-1, 1):
        for z in (-3.2, -1.2, .8):
            tyre(p, sg * 1.7, .5, z, "x", .28)
    b(p, (.5, .36, .7), (0, 1.25, 2.9), "teal_d", .03)
    b(p, (1.3, .5, 1.6), (0, 1.02, 2.7), "white", .04)
    hull_col(r, 9, 3.3, 1.4, -.4)
    col(r, "House", (2.0, 2.2, 2.3), (0, 1.6, .9))


@building("Ship_NightSub", (3.4, 4.9, 16), 2600, draft=1.245, centre=False)
def Ship_NightSub(r):
    """Small black submarine, bow +z, y = 0 is the waterline when it lies on the surface. Anim_Hatch opens on the deck behind the tower."""
    p = pivot(r, "Hull")
    rings = [(-8.0, .1), (-7.2, .5), (-5.4, 1.1), (-3.0, 1.55), (2.8, 1.6), (5.4, 1.42), (7.0, .95), (7.8, .4), (8.0, .05)]
    F, n = [], 12
    cor = lambda z, R, i: (math.cos(math.pi * (2 * i + 1) / n) * R, .3 + math.sin(math.pi * (2 * i + 1) / n) * R, z)
    for k, ((z0, R0), (z1, R1)) in enumerate(zip(rings, rings[1:])):
        for i in range(n):
            t = math.pi * (2 * i + 2) / n
            F.append(([cor(z0, R0, i), cor(z0, R0, i + 1), cor(z1, R1, i + 1), cor(z1, R1, i)], "hull_d" if math.sin(t) < -.3 else "hull_k" if k != 3 else "iron", (math.cos(t), math.sin(t), (R0 - R1) / (z1 - z0))))
    for z, R, sg in ((-8.0, .1, -1), (8.0, .05, 1)):
        F.append(([cor(z, R, i) for i in range(n)], "iron", (0, 0, sg)))
    skin(p, F)
    # flat deck with boards
    b(p, (1.5, .34, 11.4), (0, 1.78, -.2), "iron", .05)
    flat(p, planks(-.68, .68, -5.8, 5.4, 5, ("deck_d", "wood_d"), .34, "z"), 1.965)
    # tower
    prof = [(-1.5, 1.8), (1.4, 1.8), (1.15, 3.5), (-1.2, 3.5)]
    prism(p, [(z + 1.4, y) for z, y in prof], (.72, .55, 1.8, 3.5), (0, 0, 0), "petrol_d", .08)
    b(p, (1.24, .12, 2.5), (0, 3.52, 1.38), "iron", 0)
    for sg in (-1, 1):
        sd = Side(p, "x", sg, sg * .68)
        text(p, "U 0", sd.at(1.4, 2.6, -.0), (sg, .1, 0), .3, "white", .26, t=.03)
        b(p, (1.2, .1, .8), (sg * .9, 2.9, 1.6), "petrol_d", 0)
        b(p, (1.5, .1, .9), (sg * .9, .3, -6.4), "iron", 0)
    s(p, (0, 3.5, 1.7), (0, 4.75, 1.7), .13, "steel_d")
    b(p, (.18, .18, .36), (0, 4.78, 1.78), "steel_d", 0)
    c(p, .07, .04, (0, 4.78, 1.97), "glow_scan", 6, "z")
    s(p, (.3, 3.5, .7), (.3, 4.4, .6), .05, "iron")
    b(p, (.1, 1.5, 1.0), (0, 1.2, -6.7), "iron", 0)
    c(p, .55, .14, (0, .3, -7.75), "brass", 4, "z")
    # teeth and an eye: somebody had paint left
    for sg in (-1, 1):
        for i in range(5):
            z = 5.0 + .42 * i
            R = 1.42 - (z - 5.4) * .3 if z > 5.4 else 1.45
            t0, t1 = math.radians(4), math.radians(16)
            f = lambda t, zz, RR: (sg * math.cos(t) * (RR + .03), .3 + math.sin(t) * (RR + .03), zz)
            skin(p, [([f(t1, z, R), f(t1, z + .36, R - .1), f(t0, z + .18, R - .04)], "white", (sg, .2, .3))])
        skin(p, [([(sg * (1.09 + .0), 1.08 + .17 * math.sin(a), 6.1 + .2 * math.cos(a)) for a in [math.pi * i / 4 for i in range(8)]], "hazard", (sg, .6, .3))])
    # hatch: a green glow below the open lid
    c(p, .56, .3, (0, 2.05, -2.4), "steel_d", 12)
    c(p, .44, .02, (0, 2.205, -2.4), "glow_green", 12)
    g = pivot(r, "Anim_Hatch", (0, 2.24, -2.92))
    c(g, .54, .1, (0, .02, .52), "hazard", 12)
    c(g, .2, .1, (0, .1, .52), "iron", 8)
    b(g, (.3, .08, .16), (0, 0, 0), "iron", 0)
    lantern(p, 0, 1.95, 5.1, "glow_red", 1.2)
    bitts(p, r, 0, 1.95, -5.2, "z")
    col(r, "Hull", (3.0, 2.6, 11), (0, .6, -.4))
    col(r, "Hull", (1.8, 1.8, 3), (0, .4, 6.4))
    col(r, "Hull", (1.8, 1.4, 2.2), (0, .3, -6.8))
    col(r, "Tower", (1.4, 1.8, 2.9), (0, 2.6, 1.35))


# ---------------------------------------------------------------- boats that lie in the basin and in the lagoon: bow +z, y = 0 the waterline

def trawler(r, keyA, keyB, trim, name, front, lit):
    p = pivot(r, "Hull")
    st = [(-5.9, [(1.3, -.7), (1.8, 0), (2.0, .7), (2.05, 1.2)]), (-2, [(1.5, -.9), (2.1, 0), (2.25, .7), (2.3, 1.25)]), (2, [(1.2, -.9), (1.8, 0), (2.1, .8), (2.2, 1.45)]),
          (4.4, [(.4, -.7), (.9, 0), (1.3, 1.0), (1.5, 1.9)]), (6, [(0, -.3), (0, 0), (0, 1.2), (0, 2.3)])]
    boat(p, st, ("hull_d", keyA, keyB), "hull_w", .55, ("deck_d", "deck"), "wood", .17)
    hz = 1.6 if front else -3.7
    house(p, 0, .55, hz, 2.4, 2.3, 2.5, "white", trim, lit, trim, .66, .34, "S" if front else "N", (2, 2), .2)
    for sg in (-1, 1):          # name on both bows
        a, e = Vector((sg * 2.17, 0, 1.4)), Vector((sg * 1.44, 0, 4.2))
        n = (Vector((0, 1, 0)).cross(e - a)).normalized()
        n = n if n.x * sg > 0 else -n
        nn = (n - Vector((0, .16, 0))).normalized()
        text(p, name, tuple(a.lerp(e, .45) + Vector((0, 1.12, 0)) + n * .02), nn, .24, "white" if keyB != "white" else trim, .25, t=.07)
        for z in (-4.5, -2.2, .4):
            tyre(p, sg * 2.3, .55, z, "x", .3)
    # funnel and mast on the wheelhouse
    y = 2.95
    c(p, .2, .9, (-.7, y + .4, hz - .6), "iron", 8)
    c(p, .21, .2, (-.7, y + .55, hz - .6), "hazard", 8)
    c(p, .08, 2.6, (0, y + 1.2, hz), "wood_l", 6)
    b(p, (1.3, .07, .07), (0, y + 1.9, hz), "wood_l", 0)
    c(p, .09, .16, (0, y + 2.55, hz), "glow_white", 6)
    c(p, .07, .12, (-.6, y + 2.0, hz), "glow_red", 6)
    c(p, .07, .12, (.6, y + 2.0, hz), "glow_green", 6)
    ringbuoy(p, 1.24, 1.0, hz + .7, "x", .24)
    hull_col(r, 12, 4.4, 1.9, -.6)
    col(r, "House", (2.4, 2.4, 2.5), (0, 1.7, hz))
    return p, hz


@building("Ship_Trawler_A", (4.7, 5.6, 12), 2600, draft=.9, centre=False)
def Ship_Trawler_A(r):
    """GRETA: wheelhouse in front, net drum and gallows in the stern."""
    p, hz = trawler(r, "blue", "blue", "red", "GRETA", True, True)
    for sg in (-1, 1):
        s(p, (sg * 1.7, .5, -4.9), (sg * 1.45, 3.7, -5.3), .16, "hazard")
        b(p, (.24, .3, .24), (sg * 1.45, 3.62, -5.3), "iron", 0)
    s(p, (-1.5, 3.66, -5.3), (1.5, 3.66, -5.3), .16, "hazard")
    c(p, .5, 2.4, (0, 1.25, -3.2), "teal", 10, "x")
    for sg in (-1, 1):
        c(p, .72, .1, (sg * 1.22, 1.25, -3.2), "steel_d", 12, "x")
        b(p, (.12, .8, .5), (sg * 1.36, .92, -3.2), "steel_d", 0)
    s(p, (0, 1.7, -3.3), (0, 3.5, -5.2), .05, "rope")
    heap(p, .8, .55, "teal teal_d leaf_d", 4, 9, 3, (0, .54, -4.6), 1.5, .8)
    for i, (x, z) in enumerate(((-1.4, -1.0), (-1.35, -.4), (1.3, -1.2))):
        b(p, (.7, .34, .5), (x, .7, z), ("box_y", "box_b", "box_y")[i], 0)
        b(p, (.58, .06, .38), (x, .88, z), "fish", 0)
    for i in range(4):
        c(p, .14, .16, (1.5 - .1 * (i % 2), .62 + .0, -.4 + .3 * i), ("buoy", "white")[i % 2], 7)


@building("Ship_Trawler_B", (4.7, 5.6, 12), 2600, draft=.9, centre=False)
def Ship_Trawler_B(r):
    """OLGA: wheelhouse in the stern, a boom, a hold full of ice and a cat's basket. She leaks rust."""
    p, hz = trawler(r, "hull", "white", "teal_d", "OLGA", False, False)
    b(p, (2.4, .5, 2.2), (0, .78, -.6), "wood", .04)
    b(p, (2.1, .12, 1.9), (0, 1.02, -.6), "ice", 0)
    g = random.Random(5)
    for i in range(7):
        b(p, (.5, .1, .16), (g.uniform(-.7, .7), 1.1, -.6 + g.uniform(-.7, .7)), ("fish", "fish_d", "salmon")[i % 3], 0, rot_y=g.uniform(0, 180))
    c(p, .13, 3.4, (0, 2.2, 1.6), "wood_l", 7)
    s(p, (0, 1.3, 1.6), (0, 3.2, -1.6), .12, "wood_l")
    s(p, (0, 3.8, 1.6), (0, 3.2, -1.6), .035, "iron")
    s(p, (0, 3.2, -1.6), (0, 1.9, -1.6), .035, "iron")
    b(p, (.12, .22, .12), (0, 1.85, -1.6), "iron", 0)
    s(p, (0, 3.8, 1.6), (0, 2.3, 5.8), .035, "iron")
    b(p, (1.0, .5, .6), (0, .8, 3.0), "teal", .05)
    c(p, .2, 1.2, (0, 1.05, 3.0), "steel_d", 8, "x")
    for sg in (-1, 1):
        sd = Side(p, "x", sg, sg * 2.29)
        for z, h in ((-4.2, .5), (-1.4, .7), (.9, .4)):
            sd.many([([(z - .1, 1.1), (z + .1, 1.1), (z + .04, 1.1 - h), (z - .02, 1.1 - h)], "rust")], .05)


def rowboat(r, key, inner, oars):
    p = pivot(r, "Hull")
    st = [(-1.9, [(.35, -.24), (.55, 0), (.62, .4)]), (-.4, [(.42, -.24), (.72, 0), (.8, .42)]), (1.0, [(.25, -.2), (.5, 0), (.62, .5)]), (1.95, [(0, -.05), (0, .05), (0, .7)])]
    boat(p, st, ("hull_d", key), inner, .02, ("wood", "wood_l"), "wood_d", .09)
    for z in (-1.4, -.2, .8):
        w = 1.12 if z == -1.4 else 1.42 if z < 0 else 1.18
        b(p, (w, .06, .28), (0, .3, z), "wood_l", 0)
    if oars:
        for sg in (-1, 1):
            s(p, (sg * .3, .36, -1.5), (sg * .42, .38, .9), .05, "wood_l")
            b(p, (.16, .04, .5), (sg * .43, .385, 1.0), "white", 0)
    col(r, "Hull", (1.5, .7, 3.4), (0, .15, -.1))
    return p


@building("Ship_Rowboat_A", (1.65, .8, 3.9), 700, draft=.24, centre=False)
def Ship_Rowboat_A(r):
    p = rowboat(r, "teal", "cream", True)
    hoop(p, .18, .06, (0, .1, -.8), "rope", 8, 4)
    c(p, .13, .22, (.3, .12, .3), "steel", 8)


@building("Ship_Rowboat_B", (1.65, 1.15, 3.9), 700, draft=.24, centre=False)
def Ship_Rowboat_B(r):
    """A picnic that was put off: a blanket, a basket, a bottle."""
    p = rowboat(r, "coral", "white", False)
    skin(p, [([(-.55, .34, -.36), (.55, .34, -.36), (.55, .34, -.04), (-.55, .34, -.04)], "red", (0, 1, 0)), ([(-.2, .352, -.36), (.0, .352, -.36), (.0, .352, -.04), (-.2, .352, -.04)], "white", (0, 1, 0))])
    b(p, (.44, .26, .3), (-.05, .14, .32), "wood_l", 0)
    c(p, .05, .26, (.3, .46, -.2), "green", 6)
    s(p, (.0, .3, -1.4), (.12, 1.05, -1.5), .03, "wood")
    rev(p, [(.78, .5), (1.0, .28), (1.1, .02)], (.12, 0, -1.5), "pink white", 8, tone=lambda k, i: i % 2)


@building("Ship_Yacht", (3.6, 11.8, 11), 2400, draft=1.0, centre=False)
def Ship_Yacht(r):
    """MANANA: sails furled for good, somebody planted basil in the cockpit."""
    p = pivot(r, "Hull")
    st = [(-5.3, [(.4, -.3), (.9, .1), (1.2, .7), (1.25, .95)]), (-1.5, [(.6, -1.0), (1.4, 0), (1.68, .72), (1.7, 1.0)]), (2, [(.4, -.9), (1.0, 0), (1.35, .8), (1.42, 1.1)]), (4.2, [(.1, -.4), (.35, 0), (.6, .95), (.68, 1.25)]), (5.5, [(0, .2), (0, .4), (0, 1.05), (0, 1.35)])]
    boat(p, st, ("petrol_d", "white", "teal"), "white", .8, ("wood_l", "wood"), "wood", .1)
    prism(p, [(-1.4, .8), (2.6, .8), (2.1, 1.35), (-1.2, 1.5)], (.95, .75, .8, 1.5), (0, 0, 0), "white", .05)
    for sg in (-1, 1):
        sd = Side(p, "x", sg, sg * .9)
        for z in (-.7, .3, 1.3):
            skin(p, [([(sg * (.945 - .2 * (y - .8) / .7 * 1.0 + .012), y, z + a) for a, y in ((-.3, 1.0), (.3, 1.0), (.3, 1.24), (-.3, 1.24))], "glass_d", (sg, .3, 0))])
    c(p, .1, 10.0, (0, 6.3, 1.0), "white", 8, r2=.06)
    s(p, (0, 2.2, 1.0), (0, 2.3, -4.0), .12, "white")
    tube(p, [(0, 2.42, .8), (0, 2.46, -1.5), (0, 2.42, -3.8)], .19, "canvas", 7)
    for z in (0, -1.2, -2.4, -3.4):
        hoop(p, .2, .03, (0, 2.42, z), "red", 7, 3, "z")["held"] = True
    b(p, (1.6, .06, .06), (0, 7.0, 1.0), "white", 0)
    for e in ((0, 1.35, 5.4), (0, 1.0, -5.25), (1.6, 1.05, .8), (-1.6, 1.05, .8)):
        s(p, (0, 11.1, 1.0), e, .03, "steel_d")["held"] = True
    c(p, .07, .1, (0, 11.34, 1.0), "glow_white", 5)
    s(p, (0, 11.3, 1.0), (0, 11.75, 1.0), .03, "iron")
    s(p, (0, .8, -3.6), (0, 1.5, -3.6), .08, "steel")
    hoop(p, .36, .04, (0, 1.5, -3.56), "steel", 10, 4, "z")
    s(p, (-.36, 1.5, -3.56), (.36, 1.5, -3.56), .04, "steel")
    for x in (-.8, .8):
        b(p, (.4, .3, 1.8), (x, .94, -2.9), "wood", 0)
    c(p, .14, .2, (.8, 1.17, -2.3), "coral", 7)
    c(p, .17, .24, (.8, 1.36, -2.3), "leaf_l", 6, r2=.1)
    b(p, (.6, .1, .5), (-.8, 1.12, -3.0), "banana", 0)
    for sg in (-1, 1):
        s(p, (sg * 1.6, 1.0, -1.5), (sg * 1.6, 1.55, -1.5), .04, "steel")
        s(p, (sg * 1.18, .95, -5.2), (sg * 1.18, 1.55, -5.2), .04, "steel")
        s(p, (sg * 1.35, 1.1, 2), (sg * 1.35, 1.65, 2), .04, "steel")
        s(p, (sg * 1.18, 1.53, -5.2), (sg * 1.6, 1.53, -1.5), .03, "steel")
        s(p, (sg * 1.6, 1.53, -1.5), (sg * 1.35, 1.63, 2), .03, "steel")
        s(p, (sg * 1.35, 1.63, 2), (0, 1.85, 5.35), .03, "steel")
    s(p, (0, 1.3, 5.35), (0, 1.85, 5.35), .04, "steel")
    sd = Side(p, "z", -1, -5.3)
    text(p, "MANANA", (0, .55, -5.33), (0, -.1, -1), .19, "teal_d", .24, t=.02)
    hull_col(r, 11, 3.2, 1.8, -.7)


@building("Ship_Tug", (5.2, 7.4, 11), 3000, draft=1.0, centre=False)
def Ship_Tug(r):
    """BERTA: small, round, stronger than all the others."""
    p = pivot(r, "Hull")
    st = [(-5.0, [(1.2, -.6), (1.7, 0), (1.9, .7), (1.95, 1.2)]), (-3.6, [(1.6, -1.0), (2.2, 0), (2.4, .7), (2.45, 1.2)]), (1.5, [(1.6, -1.0), (2.1, 0), (2.35, .8), (2.45, 1.4)]),
          (4.0, [(.8, -.8), (1.3, 0), (1.7, 1.0), (1.85, 1.8)]), (5.3, [(0, -.5), (0, 0), (0, 1.3), (0, 2.15)])]
    boat(p, st, ("hull_d", "teal_d", "hull_k"), "hull", .6, ("deck_d", "deck"), "hazard", .18)
    house(p, 0, .6, .4, 2.9, 1.9, 4.2, "hull", "hull_w", True, "hull_w", .62, .34, "S", (2, 4), .2)
    house(p, 0, 2.55, 1.4, 2.2, 1.75, 1.8, "white", "teal_d", False, "hull", .6, .44, None, (2, 2), .2)
    rev(p, [(2.55, .62), (4.2, .58), (4.9, .56), (5.3, .55), (5.3, .4), (4.9, .36)], (0, 0, -.7), "hazard teal_d iron", 12, tone=lambda k, i: (0, 1, 2, 2, 2)[min(k, 4)])
    c(p, .07, 2.9, (0, 5.78, 1.4), "white", 6)
    b(p, (1.2, .07, .07), (0, 6.3, 1.4), "white", 0)
    for x, y, k in ((0, 7.25, "glow_white"), (-.55, 6.42, "glow_red"), (.55, 6.42, "glow_green")):
        c(p, .09, .16, (x, y, 1.4), k, 6)
    # tow hook, rope, a beard of tyres and rope at the bow
    b(p, (.9, .7, .7), (0, .92, -2.7), "iron", .05)
    c(p, .2, 1.4, (0, 1.2, -2.7), "steel_d", 8, "x")
    hoop(p, .55, .14, (0, .7, -4.0), "rope", 10, 5)
    hoop(p, .42, .14, (0, .84, -4.0), "rope_d", 10, 5)
    for sg in (-1, 1):
        for z in (-3.4, -2.0, -.6, .8):
            tyre(p, sg * 2.45, .7, z, "x", .36)
        for z, x in ((4.2, 1.62),):
            tyre(p, sg * (x + .02), .95 + .05 * z * .5, z, "x", .36)
        s(p, (sg * .8, 1.3, 4.72), (0, 1.55, 5.42), .4, "rope_d")["held"] = True
        a, e = Vector((sg * 2.4, 0, 1.5)), Vector((sg * 1.78, 0, 4.0))
        n = Vector((0, 1, 0)).cross(e - a).normalized()
        n = n if n.x * sg > 0 else -n
        text(p, "BERTA", tuple(a.lerp(e, .5) + Vector((0, 1.38, 0)) + n * .02), tuple(n - Vector((0, .13, 0))), .22, "white", .25, t=.07)
    ringbuoy(p, -1.56, 1.25, -1.2 - .1, "x", .26)
    hull_col(r, 11, 4.8, 2.0, -.6)
    col(r, "House", (2.9, 3.8, 4.2), (0, 2.5, .4))


# ---------------------------------------------------------------- wrecks: along x, the southern side is cut low so that one looks in

def hulk(p, r, U, W, T, sg, out, inn, gaps=(), Y=(0, 1.3, 2.7, 4.2, 6.0, 8.0, 10.5), t=.18, seed=1, edge="brass", ribs=True, name="Hull"):
    """One side of a hull from columns U: W(u, y) = distance from the middle, T(u) = height of the cut edge. gaps: [(from, to)] left open.
    The southern side (sg -1) shows its outside, the northern one its inside."""
    g, F = random.Random(seed), []
    A = lambda u, y, d=0.0: (u, y, sg * max(.02, W(u, y) - d))
    front = 0.0 if sg < 0 else t
    away = [any(a - .01 <= (u0 + u1) / 2 <= e + .01 for a, e in gaps) for u0, u1 in zip(U, U[1:])]
    for i, (u0, u1) in enumerate(zip(U, U[1:])):
        if away[i]:
            continue
        for j, (y0, y1) in enumerate(zip(Y, Y[1:])):
            t0, t1 = T(u0), T(u1)
            if max(t0, t1) <= y0 + .02:
                break
            k = g.choice(out[min(j, len(out) - 1)] if sg < 0 else inn)
            Q, ring = [(0, y0), (1, y0), (1, y1), (0, y1)], []       # the field below the cut edge: (share of the way u0 to u1, y)
            for (f0, h0), (f1, h1) in zip(Q, Q[1:] + Q[:1]):
                d0, d1 = t0 + (t1 - t0) * f0 - h0, t0 + (t1 - t0) * f1 - h1
                if d0 >= 0:
                    ring.append((f0, h0))
                if d0 * d1 < 0:
                    e = d0 / (d0 - d1)
                    ring.append((f0 + (f1 - f0) * e, h0 + (h1 - h0) * e))
            P = [tuple(Vector(A(u0, h, front)).lerp(Vector(A(u1, h, front)), f)) for f, h in ring]
            for a, e in zip(P[1:], P[2:]):
                if min((Vector(a) - Vector(P[0])).length, (Vector(e) - Vector(a)).length, (Vector(e) - Vector(P[0])).length) > .02:
                    F.append(((P[0], a, e), k, (0, .1, -1)))
        F.append(([A(u0, T(u0)), A(u1, T(u1)), A(u1, T(u1), t), A(u0, T(u0), t)], edge if g.random() < .45 else "rust", (0, 1, 0)))
        for u, d, n in ((u0, -1, i - 1), (u1, 1, i + 1)):
            if not 0 <= n < len(away) or away[n]:
                ys = [y for y in Y if y < T(u) - .05] + [T(u)]
                for a, e in zip(ys, ys[1:]):
                    F.append(([A(u, a), A(u, a, t), A(u, e, t), A(u, e)], edge if a else "rust", (d, 0, 0)))
        # collision
        z0, z1 = W(u0, .8) - t / 2, W(u1, .8) - t / 2
        h = max(1.0, min(4.0, (T(u0) + T(u1)) / 2))
        bev.box("COL_" + name, (math.hypot(u1 - u0, z1 - z0) + .1, h, .4), ((u0 + u1) / 2, h / 2, sg * (z0 + z1) / 2), m("concrete"), r, bevel=0, rot_y=-math.degrees(math.atan2(sg * (z1 - z0), u1 - u0)))
    skin(p, F)
    if ribs and sg > 0:
        for i, u in enumerate(U[1:-1]):
            if away[i] or away[i + 1]:
                continue
            ys = [0] + [y for y in Y[1:] if y < T(u) - .3] + [T(u) + (.5 if i % 3 == 0 else -.1)]
            for a, e in zip(ys, ys[1:]):
                s(p, A(u, a, t + .1), A(u, e, t + .1), .16, "iron")["held"] = True


def jag(pts):
    """Height of a cut edge from support points [(u, y)]."""
    def f(u):
        for (a, y0), (e, y1) in zip(pts, pts[1:]):
            if a - 1e-6 <= u <= e + 1e-6:
                return y0 + (y1 - y0) * (u - a) / (e - a) if e > a else y0
        return pts[0][1] if u < pts[0][0] else pts[-1][1]
    return f


def shelf(p, y, x0, x1, z0, W, walls, keys, seed=1):
    """Remains of a deck on the northern side: boards from z0 to the hull, cabins between partitions at walls. Returns the depth."""
    zb = min(W(x0, y), W(x1, y)) - .34
    b(p, (x1 - x0, .16, zb - z0), ((x0 + x1) / 2, y - .08, (z0 + zb) / 2), "steel_d", 0)
    flat(p, planks(x0, x1, z0, zb, seed, ("deck", "deck_d"), .45), y + .01)
    for i, x in enumerate(walls):
        prof = [(z0 + .5, y + .01), (zb, y + .01), (zb, y + 2.3), (z0 + 1.0, y + 2.3), (z0 + .8, y + 1.2)]
        for d, sg in ((-.05, -1), (.05, 1)):
            skin(p, [([(x + d, h, z) for z, h in prof], keys[i % len(keys)], (sg, 0, 0))])
        rim_ = prof[2:] + prof[:1]
        skin(p, [([(x - .05, a[1], a[0]), (x + .05, a[1], a[0]), (x + .05, e[1], e[0]), (x - .05, e[1], e[0])], "brass", (0, 1, -.6)) for a, e in zip(rim_, rim_[1:])])
    for x in (x0 + .3, (x0 + x1) / 2, x1 - .3):         # brackets
        s(p, (x, y - .16, z0 + .2), (x, y - 1.5, zb), .14, "iron")["held"] = True
    return zb


def heap_(p, x, z, R, h, keys, seed):
    heap(p, R, h, keys, 4, 9, seed, (x, 0, z), 1.3, .9)


def gas(p, x, z):
    """Oxygen and acetylene for the cutters."""
    for d, k in ((-.17, "blue"), (.17, "coral")):
        c(p, .15, 1.25, (x + d, .64, z), k, 8)
        c(p, .07, .16, (x + d, 1.34, z), "brass", 6)
    tube(p, [(x, 1.36, z - .1), (x + .3, .7, z - .5), (x + .8, .06, z - .6), (x + 1.5, .06, z - .4)], .03, "red", 4)["held"] = True


@building("Ship_WreckA", (30, 9, 10), 4200)
def Ship_WreckA(r):
    """Fore part of a reefer, bow +x. One walks in through the cut at -x and leaves between the bow plates (x 5 to 8, both sides).
    Free lane: z -1.6 to 1.6. Three cabins hang open above it."""
    p = pivot(r, "Hull")
    hw = jag([(-15, 4.7), (4, 4.9), (8, 4.2), (11.5, 2.6), (15, .1)])
    W = lambda u, y: hw(u) * (.86 + .14 * min(1, y / 3)) if u < 14 else .1 + .0 * y
    U = [-15, -13, -11, -9, -7, -5, -3, -1, 1, 3, 5, 8, 10, 12, 13.6, 15]
    TS = jag([(-15, .7), (-13, 1.3), (-11, 1.1), (-9, 2.4), (-7, 1.8), (-5, 1.0), (-3, 1.5), (-1, 1.2), (1, 1.9), (3, 1.3), (5, 1.7), (8, 3.6), (10, 5.6), (12, 7.0), (13.6, 8.2), (15, 8.8)])
    TN = jag([(-15, 5.4), (-13, 6.8), (-11, 6.4), (-9, 7.2), (-7, 6.6), (-5, 7.0), (-3, 6.2), (-1, 7.0), (1, 6.4), (3, 5.0), (5, 3.4), (8, 5.0), (10, 6.6), (12, 7.8), (13.6, 8.4), (15, 8.8)])
    hulk(p, r, U, W, TS, -1, (("rust", "hull_d"), ("hull", "rust"), ("hull_k", "petrol_d"), ("hull_k", "petrol_d")), (), [(5, 8)], seed=3)
    hulk(p, r, U, W, TN, 1, (), ("rust", "hull_d", "hull", "rust"), [(5, 8)], seed=4)
    # the forecastle deck, anchor in its pipe
    F = [([(10, 5.5, -W(10, 9)), (10, 5.5, W(10, 9)), (12, 6.9, W(12, 9)), (12, 6.9, -W(12, 9))], "deck_d", (0, 1, 0)), ([(12, 6.9, -W(12, 9)), (12, 6.9, W(12, 9)), (13.6, 8.1, W(13.6, 9)), (13.6, 8.1, -W(13.6, 9))], "deck", (0, 1, 0))]
    skin(p, F)
    n = Vector((.42, .05, -1)).normalized()
    text(p, "SIRENE", (10.1, 3.8, -W(10.1, 4) - .24), tuple(n), .46, "cream", .22, t=.12)
    s(p, (12.7, 5.6, -W(12.7, 5) - .1), (12.6, 3.0, -W(12.6, 3) - .25), .16, "steel")["held"] = True
    for d in (-1, 1):
        s(p, (12.6, 3.0, -W(12.6, 3) - .25), (12.6 + d * .7, 3.6, -W(12.6 + d * .7, 3) - .3), .18, "steel")["held"] = True
    # cabins
    zb = shelf(p, 3.7, -13, 3, 1.9, W, (-13, -8, -3, 3), ("teal", "cream", "coral", "teal"), 5)
    up = pivot(r, "Cabins")
    zc = zb - 1.0
    b(up, (.9, .4, 1.8), (-12.2, 3.92, zc), "wood_d", .03)
    b(up, (.92, .16, 1.3), (-12.2, 4.18, zc - .2), "red", .04)
    b(up, (.5, .14, .3), (-12.2, 4.18, zc + .68), "white", .03)
    b(up, (.7, .75, .6), (-10.6, 4.09, zb - .35), "wood", .03)
    lantern(up, -10.6, 4.47, zb - .35, "glow_amber", 1.2)
    rug(up, -11.4, -9.0, 2.2, 3.2, 3.73, ("violet", "pink"))
    b(up, (1.6, .8, .6), (-6.6, 4.12, zb - .35), "steel", .03)          # galley: stove with a pot, plates
    c(up, .22, .26, (-6.9, 4.65, zb - .35), "red", 9)
    c(up, .2, .1, (-6.2, 4.57, zb - .35), "white", 9)
    c(up, .4, .74, (-4.6, 4.08, 2.9), "wood", 9)
    c(up, .15, .06, (-4.7, 4.48, 2.9), "white", 8)
    b(up, (1.9, .4, .85), (-.6, 3.92, zb - .5), "violet", .04)          # a sofa somebody must have carried up here
    b(up, (1.9, .6, .25), (-.6, 4.3, zb - .15), "violet", .04)
    b(up, (.6, .8, .5), (1.9, 4.11, zb - .4), "wood_d", .03)
    b(up, (.52, .4, .3), (1.9, 4.72, zb - .4), "iron", .03)
    b(up, (.42, .3, .02), (1.9, 4.72, zb - .56), "glow_scan", 0)
    # below: cargo that nobody fetched, a camp fire place, the ladder up
    for x, z, k, h in ((-12.4, 3.0, "box_t", 1.1), (-11.0, 3.2, "box_y", .9), (-3.6, 3.2, "box_r", 1.2), (-2.2, 3.1, "box_b", .9)):
        b(p, (1.2, h, 1.1), (x, h / 2, z), k, .03, rot_y=(x * 37) % 14 - 7)
        b(p, (1.24, .12, 1.14), (x, h * .5, z), "wood_d", 0, rot_y=(x * 37) % 14 - 7)
        block(r, "Crate", 1.2, h, 1.1, x, 0, z)
    b(p, (1.0, .7, .9), (-12.2, 1.46, 3.05), "wood_l", .03, rot_y=18)
    for x in (-7.3, -6.8):
        s(p, (x, 0, 1.75), (x, 4.6, 2.0), .09, "hazard")
    for i in range(10):
        s(p, (-7.3, .35 + .42 * i, 1.77 + .023 * i), (-6.8, .35 + .42 * i, 1.77 + .023 * i), .06, "hazard")
    col(r, "Ladder", (.7, 2, .3), (-7.05, 1, 1.85))
    gas(p, 2.4, 3.1)
    block(r, "Gas", .8, 1.4, .5, 2.4, 0, 3.1)
    heap_(p, 11.3, 0, 1.6, .7, "sand sand_d wetsand", 6)
    heap_(p, -6.0, -3.3, 1.2, .45, "sand sand_d", 7)
    bulbs(p, (-13, 6.1, 1.9), (3, 5.6, 1.9), 9, .5)
    for x, y in ((-13, 6.1), (3, 5.6)):
        s(p, (x, y, 1.88), (x, y - .1, W(x, 6) - .2), .07, "iron")["held"] = True


@building("Ship_WreckB", (26, 9, 10), 4200)
def Ship_WreckB(r):
    """Middle of a coaster: open at both ends, a gap in the southern side (x -2 to 1). Her engine still stands on the northern side."""
    p = pivot(r, "Hull")
    W = lambda u, y: 4.9 * (.84 + .16 * min(1, y / 2.7))
    U = [-13, -11, -9, -7, -5, -2, 1, 3, 5, 7, 9, 11, 13]
    TS = jag([(-13, 1.0), (-11, 2.2), (-9, 1.4), (-7, 1.0), (-5, 1.6), (-2, .9), (1, 1.2), (3, 2.1), (5, 1.5), (7, 1.1), (9, 1.8), (11, 1.2), (13, .6)])
    TN = jag([(-13, 3.8), (-11, 5.8), (-9, 7.8), (-7, 8.6), (-5, 7.6), (-2, 8.2), (1, 6.6), (3, 6.9), (5, 7.4), (7, 6.0), (9, 6.6), (11, 4.6), (13, 3.2)])
    hulk(p, r, U, W, TS, -1, (("teal_d", "rust"), ("teal", "teal_d", "rust"), ("white", "cream")), (), [(-2, 1)], seed=8, edge="hazard")
    hulk(p, r, U, W, TN, 1, (), ("rust", "teal_d", "hull_d", "rust"), seed=9)
    # engine: cylinders, crankshaft, fly wheel
    q = pivot(r, "Engine")
    b(q, (5.4, .9, 1.7), (-5.0, .45, 3.0), "teal_d", .06)
    b(q, (4.6, .9, 1.2), (-5.0, 1.35, 3.05), "teal", .05)
    for i in range(4):
        x = -6.7 + 1.13 * i
        c(q, .42, 1.0, (x, 2.28, 3.05), "steel_d", 9)
        c(q, .48, .14, (x, 2.82, 3.05), "hazard", 9)
        c(q, .1, .3, (x, 3.0, 3.05), "brass", 6)
        s(q, (x, 2.4, 3.4), (x, 3.3, 3.9), .16, "rust")
    s(q, (-7.2, 3.3, 3.9), (-2.7, 3.3, 3.9), .34, "rust")
    c(q, 1.15, .3, (-1.95, 1.2, 3.0), "iron", 14, "x")
    c(q, .4, .5, (-1.95, 1.2, 3.0), "hazard", 8, "x")
    block(r, "Engine", 6.4, 3.0, 1.9, -4.7, 0, 3.0)
    # a deck rest with the wheelhouse chair of the captain, sunshade and cool box
    zb = shelf(p, 3.7, 2.0, 9.6, 2.0, W, (9.5,), ("cream",), 12)
    g = pivot(r, "Terrace")
    chair(g, None, 4.4, 3.7, 3.0, 200, "leather", 2)
    c(g, .06, 2.4, (5.8, 4.9, 3.4), "white", 6)
    rev(g, [(5.6, 1.6), (6.1, .9), (6.3, .02)], (5.8, 0, 3.4), "coral white", 10, tone=lambda k, i: i % 2)
    b(g, (.7, .46, .45), (6.6, 3.92, 3.0), "teal", .03)
    b(g, (.72, .1, .47), (6.6, 4.19, 3.0), "white", 0)
    for i in range(3):
        c(g, .2, .3, (7.7 + .6 * i, 3.87, zb - .4), "coral", 7, r2=.16)
        c(g, .24, .4, (7.7 + .6 * i, 4.2, zb - .4), ("leaf_l", "leaf", "leaf_l")[i], 6, r2=.05)
    # what the cutters left: plates in a stack, bottles, a bucket of bolts, a saw horse
    for i in range(4):
        b(p, (2.2, .1, 1.3), (6.2 + .1 * (i % 2), .05 + .096 * i, 3.1), ("rust", "teal_d", "hull", "rust")[i], 0, rot_y=(-4, 3, -1, 6)[i])
    block(r, "Plates", 2.4, .9, 1.4, 6.2, 0, 3.1)
    gas(p, 3.0, 3.2)
    block(r, "Gas", .8, 1.4, .5, 3.0, 0, 3.2)
    heap_(p, -10.6, 3.4, 1.3, .6, "sand sand_d", 2)
    heap_(p, 10.0, -3.3, 1.2, .4, "sand wetsand", 4)
    c(p, .3, .5, (9.0, .25, 3.3), "blue", 9)
    heap(p, .25, .2, "brass steel_d", 3, 7, 5, (9.0, .5, 3.3), 1, 1)
    block(r, "Bucket", .6, .8, .6, 9.0, 0, 3.3)
    text(p, "CUT HERE", (-9.0, 1.05, -W(0, 1.05) - .06), (0, -.1, -1), .34, "white", .22, t=.05)
    lantern(p, -9.0, 0, 3.0, "glow_amber", 1.4)


@building("Ship_WreckC", (24, 8, 9), 4200)
def Ship_WreckC(r):
    """Stern of a trawler, propeller and rudder at +x. In at -x, out through the holes before the stern (x 5 to 8). The children of the
    beach have hung a swing and their washing in it."""
    p = pivot(r, "Hull")
    hw = jag([(-12, 4.45), (4, 4.5), (8, 3.9), (9.6, 2.7), (10.6, .7)])
    W = lambda u, y: hw(u) * (.84 + .16 * min(1, y / 2.7)) + (.5 * min(1, max(0, y - 2.7) / 2) if u > 9 else 0)
    U = [-12, -10, -8, -6, -4, -2, 0, 2.5, 5, 8, 9.6, 10.6]
    TS = jag([(-12, .8), (-10, 1.6), (-8, 1.1), (-6, 1.9), (-4, 1.2), (-2, 1.0), (0, 1.7), (2.5, 1.2), (5, 1.5), (8, 4.6), (9.6, 5.6), (10.6, 5.8)])
    TN = jag([(-12, 4.4), (-10, 5.8), (-8, 6.4), (-6, 5.9), (-4, 6.8), (-2, 6.2), (0, 6.7), (2.5, 5.6), (5, 3.4), (8, 5.0), (9.6, 5.6), (10.6, 5.8)])
    hulk(p, r, U, W, TS, -1, (("hull_d", "rust"), ("coral", "hull", "rust"), ("blue", "blue_d"), ("blue", "blue_d")), (), [(5, 8)], seed=12, edge="cream")
    hulk(p, r, U, W, TN, 1, (), ("rust", "blue_d", "hull_d"), [(5, 8)], seed=13)
    e = 10.6
    skin(p, [([(e, a, -W(e, a)), (e, a, W(e, a)), (e, h, W(e, h)), (e, h, -W(e, h))], k, (1, 0, 0)) for a, h, k in ((0, 2.7, "hull"), (2.7, 4.2, "blue_d"), (4.2, 5.8, "blue"))])
    skin(p, [([(8, 4.55, -W(8, 6)), (8, 4.55, W(8, 6)), (9.6, 5.5, W(9.6, 6)), (9.6, 5.5, -W(9.6, 6))], "deck", (0, 1, 0)), ([(9.6, 5.5, -W(9.6, 6)), (9.6, 5.5, W(9.6, 6)), (10.6, 5.7, W(10.6, 6)), (10.6, 5.7, -W(10.6, 6))], "deck_d", (0, 1, 0))])
    # the mast with a pirate flag made from a table cloth
    s(p, (8.9, 4.9, 0), (8.9, 7.8, 0), .16, "wood_l")
    skin(p, [([(8.9, 7.6, .0), (8.9, 6.6, .0), (7.4, 6.5, -.25), (7.3, 7.4, -.25)], "iron", (0, .2, -1)), ([(8.35, 7.25, -.12), (8.35, 6.85, -.12), (7.95, 6.8, -.19), (7.95, 7.2, -.19)], "white", (0, .2, -1))])
    # screw and rudder
    s(p, (10.5, 1.5, 0), (11.5, 1.5, 0), .4, "steel_d")
    c(p, .3, .5, (11.35, 1.5, 0), "brass", 8, "x")
    for i in range(4):
        a = math.pi / 2 * i + .5
        f = lambda R, d, x: (x, 1.5 + math.sin(a + d) * R, math.cos(a + d) * R)
        pts = [f(.25, -.3, 11.25), f(.95, -.32, 11.2), f(1.4, 0, 11.32), f(1.0, .38, 11.44), f(.25, .3, 11.45)]
        skin(p, [(pts, "brass", (1, 0, 0)), ([(x - .05, y, z) for x, y, z in pts], "brass", (-1, 0, 0))])
    b(p, (.55, 3.2, .16), (11.72, 1.62, 0), "hull_d", .03)
    s(p, (10.5, 3.1, 0), (11.8, 3.1, 0), .22, "iron")
    col(r, "Screw", (1.6, 3.0, 1.6), (11.2, 1.5, 0))
    # deck rest, lanterns, swing
    zb = shelf(p, 3.5, -9.6, 1.6, 1.9, W, (-9.5, -4), ("coral", "teal"), 6)
    g = pivot(r, "Camp")
    for x in (-8.6, -6.9):
        b(g, (.8, .2, 1.4), (x, 3.62, zb - .75), "blue", .04)
        b(g, (.5, .14, .3), (x, 3.78, zb - .3), "white", .03)
    b(g, (.9, .5, .6), (-2.8, 3.76, zb - .4), "box_y", .03)
    b(g, (.6, .42, .5), (-1.2, 3.72, zb - .4), "box_t", .03)
    lantern(g, -2.8, 4.01, zb - .4, "glow_amber", 1.2)
    hang(g, (-9.5, 5.4, 2.2), (1.4, 5.0, 2.2), ((.1, .7, .9, "red"), (.24, .5, .6, "white"), (.4, .8, .8, "teal"), (.56, .4, .5, "banana"), (.7, .7, .9, "white"), (.86, .5, .7, "coral")), 4)
    for x, y in ((-9.5, 5.4), (1.4, 5.0)):
        s(g, (x, 3.4, 2.2), (x, y + .1, 2.2), .1, "wood")
    s(g, (3.4, 0, 3.2), (3.4, 3.2, 2.4), .16, "wood")
    s(g, (3.4, 3.2, 1.0), (3.4, 3.2, 3.6), .16, "wood")
    tyre(g, 3.4, .8, 1.35, "x", .42)
    s(g, (3.4, 1.25, 1.35), (3.4, 3.15, 1.35), .05, "rope")
    col(r, "Swing", (.6, 1.6, 1.0), (3.4, .8, 2.9))
    # below: a boat upside down, crab pots, sand
    for x, z, k in ((-7.6, 3.1, "box_g"), (-6.4, 3.2, "box_r")):
        b(p, (1.0, .9, .9), (x, .45, z), k, .03, rot_y=6 * x % 11)
        block(r, "Crate", 1.0, .9, .9, x, 0, z)
    c(p, .55, .5, (-2.4, .25, 3.0), "wood_d", 10)
    c(p, .5, .06, (-2.4, .52, 3.0), "wood", 8)
    block(r, "Table", 1.0, .8, 1.0, -2.4, 0, 3.0)
    heap_(p, -10.4, -2.9, 1.1, .45, "sand sand_d", 3)
    heap_(p, 9.2, 0, 1.0, .6, "sand sand_d", 5)


@building("Ship_SubWreck", (26, 6, 6), 4200)
def Ship_SubWreck(r):
    """Stranded submarine, bow +x. Its torpedo room lies open to the sky: in through the tear at x 2 to 4 (southern side) or the hole at the bow
    (northern side, x 8 to 10)."""
    p, n = pivot(r, "Hull"), 14
    CY = 2.1
    R = jag([(-13, .25), (-11.5, 1.1), (-9, 2.1), (-5, 2.75), (2, 2.85), (9, 2.85), (11, 2.3), (12.4, 1.2), (13, .3)])
    cor = lambda x, i, d=0.0: (x, CY + math.sin(2 * math.pi * i / n - math.pi / 2) * (R(x) - d), math.cos(2 * math.pi * i / n - math.pi / 2) * (R(x) - d))
    # i counts from the keel over +z (north) to the top and back over -z
    F = []
    U = [-13, -11.5, -9, -7, -5, -3, -1, 1, 2, 4, 6, 8, 10, 11, 12.4, 13]
    g = random.Random(5)
    for u0, u1 in zip(U, U[1:]):
        for i in range(n):
            t = 2 * math.pi * (i + .5) / n - math.pi / 2
            mid = CY + math.sin(t) * R((u0 + u1) / 2)
            open_ = 2 <= u0 < 11
            if mid < .15 or open_ and math.sin(t) > (.72 if math.cos(t) > 0 else .02):
                continue
            if (u0 == 2 and math.cos(t) < 0) or (u0 == 8 and math.cos(t) > 0 and math.sin(t) < .6):
                continue
            north = math.cos(t) > 0
            if north and open_:
                F.append(([cor(u0, i, .16), cor(u0, i + 1, .16), cor(u1, i + 1, .16), cor(u1, i, .16)], g.choice(("cream", "teal", "cream", "rust")) if math.sin(t) > -.3 else "teal_d", (0, -math.sin(t), -math.cos(t))))
            k = "hull_d" if math.sin(t) < -.35 else g.choice(("hull_k", "hull_k", "iron", "rust"))
            q = [cor(u0, i), cor(u0, i + 1), cor(u1, i + 1), cor(u1, i)]
            q = [(x, max(0, y), z) for x, y, z in q]
            q = [v for j, v in enumerate(q) if v not in q[:j]]
            if len(q) > 2:
                F.append((q, k, ((R(u0) - R(u1)) / (u1 - u0), math.sin(t), math.cos(t))))
    # the walls that close the open room: a bulkhead at x = 2, the tubes at x = 11
    for x, sg, k in ((2.02, 1, "teal_d"), (11, -1, "cream")):
        pts = [cor(x, i, .02) for i in range(n)]
        pts = [(a, max(.0, y), z) for a, y, z in pts]
        pts = [v for j, v in enumerate(pts) if v not in pts[:j]]
        F.append((pts, k, (sg, 0, 0)))
    skin(p, F)
    # torn edges
    for i, k in ((11, "brass"),):
        for u0, u1 in ((4, 6), (6, 8), (8, 10), (10, 11)):
            s(p, cor(u0, i, .05), cor(u1, i, .05), .14, k)["held"] = True
    for u0, u1 in ((2, 4), (4, 6), (6, 8), (8, 10), (10, 11)):
        s(p, cor(u0, 5, .08), cor(u1, 5, .08), .14, "hazard" if u0 == 4 else "brass")["held"] = True
    q = pivot(r, "Room")
    for y, z in ((1.2, -.85), (1.2, .85), (2.4, -.85), (2.4, .85)):
        c(q, .5, .24, (10.9, y, z), "brass", 12, "x")
        c(q, .38, .3, (10.86, y, z), "steel_d", 12, "x")
        b(q, (.1, .1, .62), (10.68, y, z), "hazard", 0)
    flat(q, planks(2.1, 10.7, -1.45, 1.75, 5, ("steel_d", "steel"), .8), .02)
    # a torpedo on its rack, somebody has set the table on it
    for x in (5.0, 6.9):
        b(q, (.18, .5, .9), (x, .25, 1.55), "steel_d", 0)
    c(q, .3, 2.9, (6.0, .78, 1.55), "green", 10, "x")
    rev(q, [(7.45, .3), (7.8, .22), (8.0, .02)], (0, .78, 1.55), "red", 10, axis="x")
    for x in (5.4, 6.1, 6.7):
        c(q, .13, .04, (x, 1.1, 1.55), "white", 8)
    lantern(q, 5.05, 1.06, 1.55, "glow_amber", 1.1)
    block(r, "Torpedo", 3.2, 1.2, .8, 6.3, 0, 1.55)
    b(q, (1.8, .12, .6), (3.4, 1.5, 2.1), "wood_d", 0)
    b(q, (1.7, .14, .55), (3.4, 1.62, 2.1), "blue", .03)
    b(q, (.4, .12, .4), (4.0, 1.74, 2.1), "white", .03)
    for x in (2.6, 4.2):
        s(q, (x, 1.45, 2.0), (x, 0, 2.0), .08, "steel_d")
    block(r, "Bunk", 1.8, 1.7, .7, 3.4, 0, 2.05)
    # tower, periscope, fins, screw, a gull's nest of a flag
    b(p, (3.0, 1.2, 1.5), (-2.4, 5.1, 0), "petrol_d", .12)
    b(p, (2.6, .1, 1.2), (-2.4, 5.72, 0), "iron", 0)
    s(p, (-2.0, 5.6, 0), (-1.7, 5.98, 0), .16, "steel_d")
    text(p, "U 0", (-2.4, 5.33, -.76), (0, 0, -1), .4, "cream", .22)
    b(p, (1.4, .12, 5.8), (-10.6, 2.1, 0), "iron", 0)
    b(p, (1.4, 3.6, .14), (-10.8, 2.4, 0), "iron", 0)
    c(p, .9, .16, (-12.86, 2.1, 0), "brass", 4, "x")
    heap_(p, -8.6, -1.9, 1.15, .8, "sand sand_d wetsand", 3)
    heap_(p, 11.4, -1.3, 1.1, .7, "sand sand_d", 4)
    # collision
    col(r, "Hull", (7.0, 4.6, 5.2), (-1.5, 2.3, 0))
    col(r, "Hull", (5.0, 4.0, 4.2), (-7.4, 2.0, 0))
    col(r, "Hull", (3.0, 3.4, 2.4), (-11.3, 1.7, 0))
    col(r, "Hull", (2.0, 4.0, 3.8), (12.0, 2.0, 0))
    col(r, "Side_S", (7.0, 2.0, .4), (7.5, 1.0, -2.35))
    col(r, "Side_N", (6.0, 4.0, .4), (5.0, 2.0, 2.4))
    col(r, "Side_N", (1.0, 4.0, .4), (10.5, 2.0, 2.4))


# ---------------------------------------------------------------- the hull on the slip

@building("Ship_SlipHull", (39.8, 11, 13.8), 6500)
def Ship_SlipHull(r):
    """Half a ship on the slip, bow +x. Ribs open to the south: one walks through the whole length (z -1.8 to 1.8), under the raised stern
    (x -20 to -12) and out through the unfinished bow. Scaffold with work lamps on the southern side in front of the first plates."""
    p = pivot(r, "Hull")
    hw = jag([(-19.6, 4.9), (-14, 6.4), (-6, 6.7), (6, 6.7), (12, 5.0), (17, 2.7), (19.6, 1.9)])
    PR = ((.40, .1), (.72, 1.5), (.94, 4.2), (1.0, 7.6), (1.0, 10.8))
    def prof(x):
        h = hw(x)
        P = [(max(2.15, f * h), y) for f, y in PR]
        if x < -11.9:           # the stern hangs in the air
            u = (-x - 11.9) / 8
            P = [(max(1.6, .4 * h), 3.0 + .8 * u), (.8 * h, 3.6 + .9 * u), (.95 * h, 5.2 + .5 * u), (h, 7.8), (h, 10.8)]
        return P
    X = [-19.7, -17, -14.5, -12, -9.5, -7, -4.5, -2, .5, 3, 5.5, 8, 10.5, 13, 15.5, 18, 19.7]
    A = lambda x, i, sg, d=0.0: (x, prof(x)[i][1], sg * (prof(x)[i][0] - d))
    for k, x in enumerate(X):
        for sg in (-1, 1):
            top = 4 if sg > 0 or k % 4 == 0 or x < -11 else 3
            for i in range(top):
                a, e = A(x, i, sg, .16), A(x, i + 1, sg, .16)
                s(p, a, e, .24, ("buoy", "coral")[k % 2])["held"] = True
            if x > -12.1:
                q = prof(x)
                col(r, "Rib", (.34, 1.5, q[1][0] - q[0][0] + .5), (x, .75, sg * (q[0][0] + q[1][0]) / 2))
                b(p, (.5, .24, .5), (x, .12, sg * (q[0][0] + .1)), "wood_d", 0)
    # floor frames below the hanging stern, legs, keel blocks beside the lane
    for x in X[:3]:
        a, e = A(x, 0, -1), A(x, 0, 1)
        s(p, a, e, .24, "coral")["held"] = True
        for sg in (-1, 1):
            s(p, (x + .6, 0, sg * 3.3), (x, prof(x)[0][1] + .45, sg * 2.7), .24, "wood")["held"] = True
            b(p, (.8, .2, .8), (x + .6, .1, sg * 3.3), "wood_d", 0)
            col(r, "Leg", (.5, 2.0, .5), (x + .5, 1.0, sg * 3.2))
    # northern skin: primer, bare steel, one plate in the wrong colour, holes that wait
    g, F = random.Random(2), []
    skip = {(6, 2), (7, 2), (10, 3), (11, 1), (12, 3), (13, 2), (13, 3), (14, 2), (14, 3), (15, 1), (15, 2), (15, 3), (4, 3), (0, 3)}
    for k, (x0, x1) in enumerate(zip(X, X[1:])):
        for i in range(4):
            if k == 2 and i < 1 or (k, i) in skip or k == 11 and i == 0:
                continue
            c_ = g.choice(("hull", "hull", "steel", "hull_d", "steel_d")) if (k, i) != (8, 2) else "pink"
            F.append(([A(x0, i, 1, .02), A(x1, i, 1, .02), A(x1, i + 1, 1, .02), A(x0, i + 1, 1, .02)][:3], c_, (0, 0, -1)))
            F.append(([A(x0, i, 1, .02), A(x1, i + 1, 1, .02), A(x0, i + 1, 1, .02)], c_, (0, 0, -1)))
    # southern skin: only the stern and the first plates of the bow
    for k, (x0, x1) in enumerate(zip(X, X[1:])):
        for i in range(4):
            if not (k in (0, 1) and i in (1, 2) or k in (12, 13) and i < 2 or k == 14 and i < 3):
                continue
            c_ = g.choice(("hull", "hull_d", "steel"))
            Q = [A(x0, i, -1, -.0), A(x1, i, -1), A(x1, i + 1, -1), A(x0, i + 1, -1)]
            F += [(Q[:3], c_, (0, 0, -1)), ([Q[0], Q[2], Q[3]], c_, (0, 0, -1))]
    skin(p, F)
    for x0, x1, i, sg in ((-19.7, 19.7, 4, 1), (-19.7, 18, 3, -1), (-19.7, 18, 1, -1)):      # stringers
        xs = [x for x in X if x0 <= x <= x1]
        for a, e in zip(xs, xs[1:]):
            if i == 1 and a >= -12.1:
                continue
            s(p, A(a, i, sg, .1), A(e, i, sg, .1), .2, "hazard" if i == 4 else "coral")["held"] = True
    for x in (-19.7, -14.5, 18):                    # beams across
        s(p, A(x, 4 if x < 0 else 3, -1, .1), A(x, 4 if x < 0 else 3, 1, .1), .26, "hazard")["held"] = True
    for x0, x1 in ((-9.5, 8), (13, 18)):
        i0, i1 = X.index(x0), X.index(x1)
        for a, e in zip(X[i0:i1], X[i0 + 1:i1 + 1]):
            if a == 8 or a == 10.5:
                continue
            z0, z1 = prof(a)[1][0] * .9, prof(e)[1][0] * .9
            bev.box("COL_Side_N", (math.hypot(e - a, z1 - z0), 3.0, .4), ((a + e) / 2, 1.5, (z0 + z1) / 2), m("concrete"), r, bevel=0, rot_y=-math.degrees(math.atan2(z1 - z0, e - a)))
    # screw at the stern
    s(p, (-19.0, 4.7, 0), (-19.75, 4.7, 0), .4, "steel_d")["held"] = True
    s(p, (-17, 4.7, 0), (-19.3, 4.7, 0), .3, "brass")["held"] = True
    s(p, (-17, 3.4, 0), (-17, 4.8, 0), .3, "coral")["held"] = True
    s(p, (-19.4, 3.6, 0), (-19.4, 4.8, 0), .3, "coral")["held"] = True
    # floor of the slip inside: planks, a chalked line, the lofting drawing
    flat(p, planks(-11.5, 19.0, -1.9, 1.9, 7, ("wood_d", "deck_d", "wood"), .63), .02)
    flat(p, [(rect(-11.3, 18.8, -.05, .05), "hazard")], .034)
    # scaffold before the bow plates
    q = pivot(r, "Scaffold")
    for x in (8.2, 10.7, 13.2, 15.7):
        for z in (-6.9, -6.0):
            s(q, (x, 0, z), (x, 3.3, z), .08, "steel")
        s(q, (x, 2.1, -6.9), (x, 2.1, -6.0), .07, "steel")
        s(q, (x, 1.0, -6.9), (x, 1.0, -6.0), .06, "steel")
        col(r, "Scaffold", (.2, 2.2, 1.0), (x, 1.1, -6.45))
    b(q, (7.9, .08, 1.0), (11.95, 2.18, -6.45), "wood_l", 0)
    s(q, (8.2, 3.2, -6.9), (15.7, 3.2, -6.9), .07, "hazard")
    for x0, x1 in ((8.2, 10.7), (13.2, 15.7)):
        s(q, (x0, .1, -6.0), (x1, 2.05, -6.0), .06, "steel")
    b(q, (.7, .4, .4), (9.4, 2.42, -6.4), "red", .03)
    c(q, .16, .3, (10.3, 2.37, -6.3), "coral", 8)
    c(q, .16, .3, (10.75, 2.37, -6.5), "steel", 8)
    b(q, (.5, .34, .24), (14.6, 2.9, -6.3), "hazard", .02)
    s(q, (14.6, 2.2, -6.3), (14.6, 2.8, -6.3), .07, "iron")
    b(q, (.4, .24, .02), (14.6, 2.9, -6.17), "glow_beam", 0)
    # work inside: welder, plates, a workbench with the thermos, a lamp string
    w = pivot(r, "Work")
    b(w, (1.0, .8, .6), (-3.2, .45, 3.0), "hazard", .05)
    c(w, .16, .1, (-3.55, .08, 2.7), "iron", 8, "z")
    tube(w, [(-2.8, .6, 2.7), (-2.2, .08, 2.5), (-1.2, .08, 2.9), (-.8, 1.2, 3.8)], .04, "iron", 4)
    block(r, "Welder", 1.2, 1.0, .8, -3.2, 0, 2.95)
    table(w, r, 4.3, 0, 2.9, 1.7, .8, 0, "wood")
    c(w, .08, .3, (3.8, .92, 2.9), "red", 7)
    b(w, (.5, .05, .4), (4.5, .79, 2.9), "paper", 0)
    b(w, (.3, .12, .16), (4.9, .83, 2.8), "steel_d", 0)
    for i in range(3):
        b(w, (2.0, .08, 1.0), (-7.6, .06 + .1 * i, 3.0), ("hull", "steel", "steel_d")[i], 0, rot_y=(2, -4, 1)[i])
    bulbs(w, (-14.5, 9.9, 2.0), (18, 7.3, 1.0), 14, 1.4, ("glow_amber", "glow_white"))
    # her name, painted before there is a ship to carry it
    n = Vector((.36, -.25, -1)).normalized()
    A0, A1 = Vector(A(13, 1, -1)), Vector(A(15.5, 2, -1))
    text(p, "HOPE", tuple((A0 + A1) / 2 + n * .38), tuple(n), .5, "white", .24, t=.1)


# ---------------------------------------------------------------- the whale

@building("Ship_Whale", (6, 4.85, 16), 2600, centre=False)
def Ship_Whale(r):
    """Humpback, head -z, y = 0 below its belly. Anim_Jaw = the upper head (+x lifts it), Anim_Tail turns around x, Anim_Fin_L (-x) and
    Anim_Fin_R (+x) around z."""
    p, n = pivot(r, "Body"), 14
    def rings(o, R, key, at=(0, 0, 0)):
        """R: [(z, half width, up, down, middle y)], fields counted from the belly."""
        def cor(q, i):
            z, w, u, d, y = q
            t = 2 * math.pi * i / n - math.pi / 2
            return (math.cos(t) * w - at[0], y + math.sin(t) * (u if math.sin(t) > 0 else d) - at[1], z - at[2])
        F = []
        for q0, q1 in zip(R, R[1:]):
            for i in range(n):
                t = 2 * math.pi * (i + .5) / n - math.pi / 2
                F.append(([cor(q0, i), cor(q0, i + 1), cor(q1, i + 1), cor(q1, i)], key(i, math.sin(t), q0[0]), (math.cos(t), math.sin(t), (q0[1] - q1[1]) / (q1[0] - q0[0]))))
        for q, sg in ((R[0], -1), (R[-1], 1)):
            F.append(([cor(q, i) for i in range(n)], "petrol_d", (0, 0, sg)))
        return skin(o, F)
    belly = lambda i, h, z: ("white", "cream")[i % 2] if h < -.35 else "petrol_d" if h > .5 else "petrol"
    dark = lambda i, h, z: "petrol_d" if h > .5 else "petrol"
    rings(p, [(-3.2, 2.05, 1.85, 2.1, 2.2), (-1.4, 2.2, 2.05, 2.2, 2.2), (.6, 2.05, 2.0, 2.0, 2.25), (2.4, 1.55, 1.6, 1.5, 2.35), (4.0, 1.05, 1.15, 1.0, 2.5)], lambda i, h, z: belly(i, h, z) if z < 1 else dark(i, h, z) if h > -.7 else "cream")
    # lower jaw: a grooved boat
    F, J = [], [(-7.7, .3, 1.55), (-7.0, 1.15, .95), (-5.6, 1.7, .4), (-4.3, 1.95, .16), (-3.2, 2.04, .1)]
    m_ = 8
    for (z0, w0, y0), (z1, w1, y1) in zip(J, J[1:]):
        for i in range(m_):
            f = lambda w, y, z, a: (math.cos(a) * w, 2.0 + math.sin(a) * (2.0 - y), z)
            a0, a1 = math.pi + math.pi * i / m_, math.pi + math.pi * (i + 1) / m_
            a = (a0 + a1) / 2
            F.append(([f(w0, y0, z0, a0), f(w0, y0, z0, a1), f(w1, y1, z1, a1), f(w1, y1, z1, a0)], ("white", "cream")[i % 2] if 0 < i < m_ - 1 else "petrol", (math.cos(a), math.sin(a), -.3)))
        F.append(([(-w0, 2.0, z0), (w0, 2.0, z0), (w1, 2.0, z1), (-w1, 2.0, z1)], "pink_d", (0, 1, 0)))
    z0, w0, y0 = J[0]
    F.append(([(math.cos(math.pi + math.pi * i / m_) * w0, 2.0 + math.sin(math.pi + math.pi * i / m_) * (2.0 - y0), z0) for i in range(m_ + 1)], "petrol", (0, 0, -1)))
    skin(p, F)
    # upper head with baleen
    h = pivot(r, "Anim_Jaw", (0, 2.2, -3.3))
    H = [(-7.95, .35, .25), (-7.2, 1.0, .75), (-5.8, 1.5, 1.25), (-4.4, 1.85, 1.65), (-3.24, 2.0, 1.8)]
    F, m_ = [], 7
    y_ = 2.24 - 2.2
    for (z0, w0, u0), (z1, w1, u1) in zip(H, H[1:]):
        for i in range(m_):
            a0, a1 = math.pi * i / m_, math.pi * (i + 1) / m_
            f = lambda w, u, z, a: (math.cos(a) * w, y_ + math.sin(a) * u, z + 3.3)
            a = (a0 + a1) / 2
            F.append(([f(w0, u0, z0, a0), f(w0, u0, z0, a1), f(w1, u1, z1, a1), f(w1, u1, z1, a0)], "petrol_d" if 1 < i < m_ - 2 else "petrol", (math.cos(a), math.sin(a), -.4)))
        F.append(([(-w0, y_, z0 + 3.3), (w0, y_, z0 + 3.3), (w1, y_, z1 + 3.3), (-w1, y_, z1 + 3.3)], "cream", (0, -1, 0)))
    z0, w0, u0 = H[0]
    F.append(([(math.cos(math.pi * i / m_) * w0, y_ + math.sin(math.pi * i / m_) * u0, z0 + 3.3) for i in range(m_ + 1)], "petrol", (0, 0, -1)))
    skin(h, F)
    for sg in (-1, 1):          # knobs, eyes
        for x, y, z in ((.5, .62, -6.9), (.75, 1.0, -5.9), (.4, 1.24, -5.5), (.9, 1.22, -4.7)):
            c(h, .1, .12, (sg * x, y_ + y - .02, z + 3.3), "petrol_l", 6)
        c(p, .2, .16, (sg * 2.0, 2.45, -2.75), "white", 9, "x")
        c(p, .12, .2, (sg * 2.03, 2.45, -2.78), "iron", 8, "x")
        for y, z, R in ((1.35, -5.0, .13), (1.1, -4.4, .1), (1.5, -4.2, .11)):
            c(p, R, .1, (sg * 1.85, y, z), "bone", 6, "x")["held"] = True
    for x in (-.16, .16):
        b(p, (.16, .1, .5), (x, 4.12, -2.5), "iron", .02)
    # hump and a passenger: a starfish
    skin(p, [([(sg * .0, 4.85, 1.7), (sg * .22, 4.05, .6), (sg * .2, 3.85, 2.2)], "petrol_d", (sg, .3, 0)) for sg in (-1, 1)] + [([(0, 4.85, 1.7), (-.2, 3.85, 2.2), (.2, 3.85, 2.2)], "petrol_d", (0, .3, 1)), ([(0, 4.85, 1.7), (-.22, 4.05, .6), (.22, 4.05, .6)], "petrol_d", (0, .6, -1))])
    F = []
    for i in range(5):
        a = 2 * math.pi * i / 5
        F.append(([(-.7 + math.cos(a - .5) * .14, 4.17, -.9 + math.sin(a - .5) * .14), (-.7 + math.cos(a) * .4, 4.1, -.9 + math.sin(a) * .4), (-.7 + math.cos(a + .5) * .14, 4.17, -.9 + math.sin(a + .5) * .14), (-.7, 4.2, -.9)], "coral", (0, 1, 0)))
    skin(p, F)
    # fins: long, white below, knobbly
    for sg, nm in ((-1, "L"), (1, "R")):
        f = pivot(r, "Anim_Fin_" + nm, (sg * 1.75, 1.45, -2.3))
        P_ = [(-.1, .1, -.55), (.55, -.15, -.35), (1.05, -.55, .5), (1.22, -.85, 1.7), (1.0, -.8, 1.75), (.6, -.4, 1.0), (-.1, .0, .5)]
        T_ = [(sg * x, y + .1, z) for x, y, z in P_]
        B_ = [(sg * x, y - .06, z) for x, y, z in P_]
        F = []
        for i, j, k in ((0, 1, 6), (1, 5, 6), (1, 2, 5), (2, 4, 5), (2, 3, 4)):
            F += [([T_[i], T_[j], T_[k]], "petrol", (sg * .5, 1, 0)), ([B_[i], B_[j], B_[k]], "white", (-sg * .5, -1, 0))]
        for i in range(len(P_)):
            j = (i + 1) % len(P_)
            a, e = Vector(T_[i]), Vector(T_[j])
            mid = (a + e) / 2 - Vector((sg * .6, -.3, .4))
            F.append(([T_[i], T_[j], B_[j], B_[i]], "cream", (mid.x, 0, mid.z)))
        skin(f, F)
    # tail
    q = pivot(r, "Anim_Tail", (0, 2.5, 3.9))
    rings(q, [(3.9, .98, 1.06, .92, 2.5), (5.4, .55, .7, .6, 2.6), (6.7, .22, .4, .34, 2.7), (7.1, .16, .2, .2, 2.72)], dark, at=(0, 2.5, 3.9))
    y0 = .22
    for sg in (-1, 1):
        O = [(0, 2.55), (sg * .9, 2.75), (sg * 2.0, 3.35), (sg * 2.75, 4.1), (sg * 1.7, 3.75), (sg * .7, 3.65), (0, 3.35)]
        up = lambda q_: (q_[0], y0 + .12 - abs(q_[0]) * .02, q_[1])
        dn = lambda q_: (q_[0], y0 - .1 + abs(q_[0]) * .02, q_[1])
        F = []
        for i, j, k in ((0, 1, 6), (1, 5, 6), (1, 2, 5), (2, 4, 5), (2, 3, 4)):
            F += [([up(O[i]), up(O[j]), up(O[k])], "petrol_d", (0, 1, 0)), ([dn(O[i]), dn(O[j]), dn(O[k])], "white", (0, -1, 0))]
        for i in range(6):
            a, e = O[i], O[i + 1]
            F.append(([up(a), up(e), dn(e), dn(a)], "petrol", (sg * .1, 0, -1 if i < 3 else 1)))
        skin(q, F)
    col(r, "Body", (4.0, 4.0, 7.2), (0, 2.1, .4))
    col(r, "Head", (3.4, 3.4, 4.6), (0, 2.0, -5.4))


# ---------------------------------------------------------------- the lighthouse

@building("Ship_Lighthouse", (14, 22, 14), 9000)
def Ship_Lighthouse(r):
    """Round tower with twelve sides, door to +x. Stairs along +z: L0 to L1 on the western side, L1 to L2 on the eastern side. L2 is an open
    platform with the lamp in its middle: Anim_Lamp turns around y, in it Light_Lamp. The switch belongs to (0, 8, -3)."""
    lv = [pivot(r, "L0"), pivot(r, "L1"), pivot(r, "L2"), pivot(r, "Roof")]
    N, R, RI = 12, 6.2, 5.8
    side = {0: "E", 1: "E", 11: "E", 2: "N", 3: "N", 4: "N", 5: "W", 6: "W", 7: "W", 8: "S", 9: "S", 10: "S"}
    ap = math.cos(math.radians(15))
    cs = lambda i, q: (math.cos(math.radians(30 * i - 15)) * q, math.sin(math.radians(30 * i - 15)) * q)
    disc_ = lambda q: [cs(i, q) for i in range(N)]
    half, w_in, DW = R * math.sin(math.radians(15)), RI * math.sin(math.radians(15)), 1.8

    def body(p, i, pieces, key):
        A, E_, out = Vector(cs(i, 1)), Vector(cs(i + 1, 1)), []
        for a, e, y0, y1 in pieces:
            q0, q1 = A.lerp(E_, max(a, .0009)), A.lerp(E_, min(e, .9991))
            out.append([[((v * k)[0], y, (v * k)[1]) for v, k in ((q0, RI), (q1, RI), (q1, R), (q0, R))] for y in (y0, y1)] + [0, 0])
        _hexas(p, out, key)["held"] = True

    class Seg:
        """Points on the outer or inner face of a segment: a in metres from its middle."""
        def __init__(self, p, i, inside=False):
            t = math.radians(30 * i)
            self.r, self.n_, self.t = p, Vector((math.cos(t), math.sin(t))), Vector((-math.sin(t), math.cos(t)))
            self.d, self.sg = ((RI if inside else R) * ap, -1 if inside else 1)
            self.n = (self.n_[0] * self.sg, 0, self.n_[1] * self.sg)

        def at(self, a, y, o=0.0):
            q = self.n_ * (self.d + self.sg * o) + self.t * a
            return (q[0], y, q[1])

        def many(self, polys, t):
            if polys:
                skin(self.r, [([self.at(a, y, t) for a, y in pts], k, self.n) for pts, k in polys])

        def plates(self, polys, t):
            F = []
            for pts, k in polys:
                F.append(([self.at(a, y, t) for a, y in pts], k, self.n))
                ca, cy = sum(q[0] for q in pts) / len(pts), sum(q[1] for q in pts) / len(pts)
                for (a0, y0), (a1, y1) in zip(pts, pts[1:] + pts[:1]):
                    na, ny = (a0 + a1) / 2 - ca, (y0 + y1) / 2 - cy
                    if ny < -.01 and abs(na) < .02:
                        continue
                    F.append(([self.at(a0, y0, 0), self.at(a1, y1, 0), self.at(a1, y1, t), self.at(a0, y0, t)], k, (self.t[0] * na, ny, self.t[1] * na)))
            skin(self.r, F)

    base, base1 = pivot(lv[0], "Base"), pivot(lv[1], "Base_1")
    for i in range(N):
        n, seen, door = side[i], side[i] in "SW" or i in (4, 11), i == 0
        q = .5 - DW / 2 / (2 * half)
        parts = [(0, q), (1 - q, 1)] if door else [(0, 1)]
        body(base, i, [ct + (0, .79) for ct in parts], "concrete_d")
        body(base1, i, [(0, 1, 4.0, 4.79)], "red")
        p, p1 = pivot(lv[0], f"Wall_{n}_0_{i}"), pivot(lv[1], f"Wall_{n}_1_{i}")
        body(p, i, [ct + (.81, 3.99) for ct in parts] + ([(q, 1 - q, 2.5, 3.99)] if door else []), "white")
        body(p1, i, [(0, 1, 4.81, 7.7)], "red")
        O, I_, O1, I1 = Seg(p, i), Seg(p, i, True), Seg(p1, i), Seg(p1, i, True)
        g = random.Random(i)
        if seen:
            if not door:
                O.many([([(a - .14, 3.99), (a + .14, 3.99), (a + .05, 3.99 - h), (a - .05, 3.99 - h * .8)], "red") for a, h in ((g.uniform(-1.1, -.3), g.uniform(.3, .9)), (g.uniform(.3, 1.1), g.uniform(.3, .9)))], .012)
                O.many([(rect(a, a + g.uniform(.5, .9), y, y + .32), "concrete_l") for a, y in ((g.uniform(-1.3, -.6), 1.2), (g.uniform(-.2, .5), 2.9))], .012)
            if i in (5, 8, 10):
                O.plates([(rc(0, 2.1, .95, 1.35), "teal_d")], .07)
                O.many([(rc(0, 2.1, .72, 1.12), "glow_window" if i != 5 else "glass_d")], .082)
                O.many([(rc(0, 2.1, .06, 1.12), "teal_d"), (rc(0, 2.2, .72, .06), "teal_d")], .096)
            if i in (6, 7, 9, 11):
                O1.plates([(disc(0, 6.1, .52, 10), "white")], .07)
                O1.many([(disc(0, 6.1, .38, 10), "glow_window" if i == 9 else "glass_d")], .082)
        else:
            I_.many([(rect(e * (w_in + DW / 2) / 2 - (w_in - DW / 2) / 2, e * (w_in + DW / 2) / 2 + (w_in - DW / 2) / 2, y0, y1), k) for e in (-1, 1) for y0, y1, k in ((.82, 1.2, "teal_d"), (1.2, 3.97, "cream"))] if door else [(rect(-w_in, w_in, .82, 1.2), "teal_d"), (rect(-w_in, w_in, 1.2, 3.97), "cream")], .012)
            I1.many([(rect(-w_in, w_in, 4.82, 5.2), "red"), (rect(-w_in, w_in, 5.2, 7.68), "white")], .012)
            if i in (1, 3):
                for S1, y in ((I_, 2.3), (I1, 6.3)):
                    S1.plates([(disc(0, y, .52, 10), "teal_d")], .06)
                    S1.many([(disc(0, y, .38, 10), "sky")], .072)
        if door:
            G = Seg(p, i)
            G.plates([(rc(e * (DW / 2 + .12), 1.3, .24, 2.6), "teal_d") for e in (-1, 1)] + [(rc(0, 2.62, DW + .48, .26), "teal_d")], .1)
            skin(base, [([G.at(-DW / 2, .03, 0), G.at(DW / 2, .03, 0), G.at(DW / 2, .03, -.4), G.at(-DW / 2, .03, -.4)], "steel_d", (0, 1, 0))])
        mid = (R + RI) / 2 * ap
        for f in (0, 1):
            for a, e in [(-half, -DW / 2), (DW / 2, half)] if door and f == 0 else [(-half, half)]:
                v = Seg(p, i).n_ * mid + Seg(p, i).t * ((a + e) / 2)
                bev.box(f"COL_Wall_{n}", (.4, 3.7 if f else 4.0, e - a), (v[0], 4 * f + (1.85 if f else 2.0), v[1]), m("concrete"), lv[f], bevel=0, rot_y=-30 * i)

    def chord(z, q):
        z = max(1e-4 - q * ap, min(q * ap - 1e-4, z))
        poly, xs = disc_(q), []
        for (x0, z0), (x1, z1) in zip(poly, poly[1:] + poly[:1]):
            if min(z0, z1) <= z <= max(z0, z1) and abs(z1 - z0) > 1e-6:
                xs.append(x0 + (x1 - x0) * (z - z0) / (z1 - z0))
        return (min(xs), max(xs)) if xs else (0, 0)

    def floor(f, q, y, keys, hole, m_=16):
        """Rows of boards inside the circle, around the hole, with their collision."""
        h = q * ap
        zs = sorted({round(v, 4) for v in [-h + 2 * h * i / m_ for i in range(m_ + 1)] + [z for _, z in disc_(q)] + ([hole[2], hole[3]] if hole else [])})
        zs = [z for j, z in enumerate(zs) if j == 0 or z - zs[j - 1] > .012]
        P = []
        for j, (u, v) in enumerate(zip(zs, zs[1:])):
            (a0, a1), (e0, e1) = chord(u + 1e-5, q), chord(v - 1e-5, q)
            k = keys[j % len(keys)]
            if hole and u >= hole[2] - .02 and v <= hole[3] + .02:
                P += [([(a0, u), (hole[0], u), (hole[0], v), (e0, v)], k), ([(hole[1], u), (a1, u), (e1, v), (hole[1], v)], k)]
            else:
                P.append(([(a0, u), (a1, u), (e1, v), (e0, v)], k))
        flat(pivot(lv[f], f"Floor_{f}"), P, y + .02)
        ks = [-h, (-h - 4.4) / 2, -4.4, hole[2] if hole else -3.2, -1.6, 0, 1.6, hole[3] if hole else 3.2, 4.4, (h + 4.4) / 2, h]
        for u, v in zip(ks, ks[1:]):
            if v - u > .02:
                w = max(-chord(u, q)[0], -chord(v, q)[0])          # reaches into the wall, never a gap before it
                for a, e in ((-w, hole[0]), (hole[1], w)) if hole and hole[2] - .02 <= u and v <= hole[3] + .02 else ((-w, w),):
                    if e - a > .05:
                        col(lv[f], f"Floor_{f}", (e - a, .3 if f else .1, v - u), ((a + e) / 2, y - (.15 if f else .05) + (0 if f else .02), (u + v) / 2))

    class Host:
        def __init__(self):
            self.lv, self.p = lv, {}
        part = Ship.part
    floor(0, RI, 0, ("concrete_l", "concrete"), None)
    fl = pivot(lv[0], "Rose")          # a compass in the floor
    flat(fl, [(q, "teal_d") for q in arc(0, 0, 1.75, .14, 0, 2 * math.pi, 16)], .034)
    for i in range(8):
        a, L_ = math.pi / 4 * i, 1.5 if i % 2 == 0 else .95
        flat(fl, [([(math.cos(a) * L_, math.sin(a) * L_), (math.cos(a + .5) * .3, math.sin(a + .5) * .3), (0, 0), (math.cos(a - .5) * .3, math.sin(a - .5) * .3)], "red" if i == 2 else "teal_d" if i % 2 == 0 else "brass")], .046 + .012 * (i % 2 == 0))
    h0 = stair(Host(), 0, "n", -4.1, -3.2, w=1.6, wall=True, tread="wood_l", side="teal_d")
    floor(1, RI, 4, ("wood", "wood_d"), h0)
    fl = pivot(lv[1], "Rim_1")
    rim(fl, h0, 4.02)
    guard(pivot(lv[1], "Guard_1"), lv[1], [(-4.05, -3.26), (-2.44, -3.26), (-2.44, 2.5)], 4.0)
    h1 = stair(Host(), 1, "n", 2.5, -2.85, w=1.6, wall=True, tread="wood_l", side="teal_d")
    # platform
    fl = pivot(lv[2], "Rim_2")
    skin(fl, [([(a[0], 7.72, a[1]), (e[0], 7.72, e[1]), (e2[0], 7.99, e2[1]), (a2[0], 7.99, a2[1])], "white", (a[0] + e[0], 0, a[1] + e[1])) for a, e, a2, e2 in zip(disc_(6.3), disc_(6.3)[1:] + disc_(6.3)[:1], disc_(7.15), disc_(7.15)[1:] + disc_(7.15)[:1])])
    floor(2, 7.15, 8, ("deck", "wood"), h1, 20)
    rim(fl, h1, 8.02)
    guard(pivot(lv[2], "Guard_2"), lv[2], [(4.05, -2.91), (2.44, -2.91), (2.44, 2.85)], 8.0)
    guard(pivot(lv[2], "Guard_2b"), lv[2], [(4.16, -2.91), (4.16, 2.85)], 8.0)
    q = pivot(lv[2], "Rail_2")
    P = disc_(6.98)
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(P, P[1:] + P[:1])):
        s(q, (x0, 8.0, z0), (x0, 8.98, z0), .11, "white")
        d = .014 * (i % 2)
        s(q, (x0, 9.0 + d, z0), (x1, 9.0 + d, z1), .1, "red")
        for h in (8.35, 8.68):
            s(q, (x0, h + d, z0), (x1, h + d, z1), .05, "white")
        bev.box("COL_Rail", (math.hypot(x1 - x0, z1 - z0), 1.0, .12), ((x0 + x1) / 2, 8.5, (z0 + z1) / 2), m("concrete"), lv[2], bevel=0, rot_y=-math.degrees(math.atan2(z1 - z0, x1 - x0)))
    # posts of the lantern room, no panes: the storm took them
    q = pivot(lv[2], "Posts")
    for i in range(1, N, 2):
        x, z = cs(i, 5.5)
        s(q, (x, 8.0, z), (x, 13.3, z), .2, "teal_d")
        b(q, (.42, .14, .42), (x, 8.08, z), "iron", 0)
        col(lv[2], "Post", (.3, 2.0, .3), (x, 9.0, z))
    # lamp: stone foot, turning lens
    q = pivot(lv[2], "Lamp_Foot")
    c(q, 1.05, .24, (0, 8.13, 0), "concrete_d", 12)
    c(q, .78, 1.0, (0, 8.74, 0), "teal_d", 12, r2=.68)
    c(q, .95, .12, (0, 9.3, 0), "brass", 12)
    col(lv[2], "Lamp", (1.7, 2.0, 1.7), (0, 9.0, 0))
    b(q, (.5, .7, .3), (0, 8.55, -.92), "red", .03)
    b(q, (.34, .2, .04), (0, 8.7, -1.09), "white", 0)
    s(q, (.0, 8.86, -.98), (.0, 9.22, -1.18), .07, "brass")
    c(q, .08, .1, (0, 9.24, -1.18), "hazard", 7)
    a_ = pivot(lv[2], "Anim_Lamp", (0, 9.38, 0))
    c(a_, .92, .1, (0, .06, 0), "brass", 12)
    c(a_, .92, .1, (0, 2.52, 0), "brass", 12)
    rev(a_, [(2.56, .9), (2.9, .5), (3.05, .04)], (0, 0, 0), "brass", 12)
    for i in range(6):
        x, z = math.cos(math.pi / 3 * i) * .86, math.sin(math.pi / 3 * i) * .86
        s(a_, (x, .1, z), (x, 2.5, z), .08, "brass")
    li = pivot(a_, "Light_Lamp")
    rev(li, [(.14, .3), (.5, .55), (.86, .62), (1.3, .72), (1.74, .62), (2.1, .55), (2.46, .3)], (0, 0, 0), "glow_beam glow_white", 12, tone=lambda k, i: k % 2)
    for sg in (-1, 1):
        c(li, .52, .16, (0, 1.3, sg * .78), "glow_white", 14, "z")
        hoop(a_, .58, .1, (0, 1.3, sg * .84), "brass", 14, 4, "z")
    # roof
    t = pivot(lv[3], "Roof_Dome")
    extr(t, disc_(6.0), 13.3, 13.62, "teal_d")
    rev(t, [(13.62, 5.7), (15.0, 5.1), (16.5, 3.7), (17.5, 2.0), (17.9, .9), (18.3, .8), (18.7, .02)], (0, 0, 0), "red coral white", 12, tone=lambda k, i: 2 if k == 0 else (0, 1)[i % 2] if k < 4 else 2)
    s(t, (0, 18.5, 0), (0, 21.6, 0), .13, "iron")
    c(t, .26, .3, (0, 19.2, 0), "brass", 8)
    for d, x in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        s(t, (0, 19.9, 0), (x * .8, 19.9, d * .8), .06, "iron")
    # the weather vane is a herring
    F_ = [(-1.3, 20.9), (-.9, 21.25), (.1, 21.45), (.9, 21.2), (1.25, 21.55), (1.25, 20.6), (.9, 20.98), (.1, 20.6), (-.9, 20.65)]
    prismz(t, F_, -.05, .05, "brass")
    c(t, .07, .13, (-.85, 21.0, 0), "iron", 6, "z")
    c(t, .1, .24, (0, 21.7, 0), "glow_red", 6)

    # ---- L0: kitchen of the keeper. L1: his study. Nobody has come up for a while.
    k = pivot(lv[0], "Things_0")
    b(k, (1.3, .9, .75), (1.0, .45, 4.75), "iron", .05)                 # stove with pipe
    b(k, (.5, .34, .03), (1.0, .42, 4.36), "glow_amber", 0)
    c(k, .24, .3, (.72, 1.04, 4.75), "red", 9)
    c(k, .12, 2.9, (1.45, 2.35, 4.95), "steel_d", 8)
    block(lv[0], "Stove", 1.3, 1.0, .8, 1.0, 0, 4.75)
    b(k, (1.7, .9, .7), (-.75, .45, 4.8), "teal", .04)
    b(k, (1.76, .08, .76), (-.75, .94, 4.78), "wood_l", 0)
    pots(k, -1.2, .98, 4.8)
    c(k, .16, .1, (-.4, 1.03, 4.7), "white", 9)
    block(lv[0], "Counter", 1.7, 1.0, .75, -.75, 0, 4.78)
    table(k, lv[0], 1.4, 0, -2.7, 1.3, .9, 20, "wood")
    chair(k, lv[0], .5, 0, -2.9, 110, "wood", 0)
    chair(k, lv[0], 2.4, 0, -2.4, -70, "wood", 0)
    c(k, .14, .04, (1.2, .775, -2.65), "white", 8)
    lantern(k, 1.6, .76, -2.8, "glow_amber", 1.1)
    for x, z, y in ((3.7, 2.95, 0), (3.05, 3.65, 0)):
        c(k, .32, .8, (x, .4, z), ("blue", "hull")[x > 3.2], 10)
        c(k, .34, .06, (x, .56, z), "iron", 10)
    block(lv[0], "Barrels", 1.0, .9, 1.1, 3.2, 0, 3.4)
    hoop(k, .34, .1, (-1.0, .08, -4.3), "rope", 10, 4)
    k = pivot(lv[1], "Things_1")
    cot(k, lv[1], 1.0, 4.02, 4.2, 90, "blue", seed=3)
    b(k, (1.5, .1, .8), (-.6, 4.76, -4.4), "wood", 0)                   # desk with the radio
    for x in (-1.25, .05):
        b(k, (.1, .72, .7), (x, 4.37, -4.4), "wood_d", 0)
    b(k, (.7, .42, .34), (-.9, 5.02, -4.45), "teal_d", .03)
    c(k, .1, .04, (-1.0, 5.05, -4.26), "glow_green", 8, "z")
    b(k, (.5, .02, .4), (-.15, 4.82, -4.35), "paper", 0)
    block(lv[1], "Desk", 1.6, 1.0, .9, -.6, 4.0, -4.4)
    chair(k, lv[1], -.6, 4.02, -3.5, 180, "leather", 0)
    rug(k, -1.3, 1.3, -1.0, 1.0, 4.032, ("blue_d", "cream"))
    c(k, .26, .5, (-1.6, 4.27, 4.6), "coral", 8, r2=.2)
    c(k, .42, .7, (-1.6, 4.86, 4.6), "leaf", 7, r2=.1)
    block(lv[1], "Plant", .6, 1.0, .6, -1.6, 4.0, 4.6)


# ---------------------------------------------------------------- notes for the builders (kit_ship.json)

for _n, _t in {
    "Ship_Bow": "MS Halden 1 of 4, bow -x. Centre at world x -37.5, z -25. Circle for the harpoon gun at local (-5.5, 4, 0). Side door to the south at local x 3.5.",
    "Ship_HoldA": "MS Halden 2 of 4, world x -20.5. Stair L0 to L1 along the northern side (local x -3 to 3.4, climbs to +x). Gap in the southern bulwark at local x -4 (world -24.5), 2 m wide, for Ship_Gangway.",
    "Ship_HoldB": "MS Halden 3 of 4, world x -3.5. Gap in the southern bulwark at local x 6 (world 2.5). Side door to the south at local x -4.5. Circle for the water cannon at local (1.5, 4, -5).",
    "Ship_Stern": "MS Halden 4 of 4, world x 13.5. Side door to the south at local x 0.5. Stair L0 to L1 local x -3.9 to 2.5 (to +x, into the deckhouse), L1 to L2 local x 6 to 8, z -2.7 to 3.7 (to +z).",
    "Ship_Gangway": "Climbs to +z, 0 to 4. Its landing ends at local z 4: 4 m south of the side of the ship, yaw 0.",
    "Ship_Barge": "The Lucky Herring. y 0 = deck, water at -1.1. Landing gap of the rail at local (7, 4), strong room in the west.",
    "Ship_Skiff": "Bow +z, y 0 = waterline, floor at 0.35. Seat = place of the driver, Anim_Wheel, Anim_Motor.",
    "Ship_GhostLiner": "Bow +x, y 0 = promenade deck (x 9 to 29), water at -1.1. Anim_Gangway lies towards +z, pivot (17, 0, 6), -70 degrees around x folds it up. Light_Windows.",
    "Ship_FireBarge": "Along x, y 0 = waterline, deck at 0.7. Anim_Barrel_0 to 7, pivot at the foot.",
    "Ship_PilotBoat": "Bow +z, y 0 = waterline, free stern deck at 0.5.",
    "Ship_NightSub": "Bow +z, y 0 = waterline, deck at 1.95. Anim_Hatch behind the tower, hinge at its stern side: negative angles around x open it.",
    "Ship_WreckA": "Bow +x. In at -x, out at x 5 to 8 on both sides, free lane z -1.6 to 1.6. The southern side (-z) is low, one looks in.",
    "Ship_WreckB": "Open at both ends, gap in the southern side at x -2 to 1, free lane z -3 to 1.9.",
    "Ship_WreckC": "Stern +x. In at -x, out at x 5 to 8 on both sides, free lane z -2 to 1.5.",
    "Ship_SubWreck": "Bow +x. Torpedo room x 2 to 11: in at x 2 to 4 from the south, out at x 8 to 10 to the north.",
    "Ship_SlipHull": "Bow +x. Lane through the whole length, z -1.8 to 1.8, under the hanging stern at x -20 to -12.",
    "Ship_Whale": "Head -z, y 0 below the belly. Anim_Jaw = upper head, positive angles around x open the mouth. Anim_Tail around x, Anim_Fin_L and Anim_Fin_R around z.",
    "Ship_Lighthouse": "Door +x. L0 to L1 on the western side, L1 to L2 on the eastern side, both climb to +z. L2 is open, free place for the switch at (0, 8, -3). Anim_Lamp around y, Light_Lamp in it.",
}.items():
    NOTES[_n] = _t
for _n in ("Trawler_A", "Trawler_B", "Rowboat_A", "Rowboat_B", "Yacht", "Tug"):
    NOTES["Ship_" + _n] = "Bow +z, y 0 = waterline."
