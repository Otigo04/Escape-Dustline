"""Checkpoint Zero: the wall in seven sections, its ends, gate, guns and lights, and The Eye.

A section stands in world direction: x = thickness (14), z = length, origin in the middle of its Area (CheckpointPlan). The game camera
looks from (-x, -z), 50 degrees down: only faces towards -x, -z and up are ever seen. So the west face carries the detail outside, the
eastern and northern walls carry it inside, and there are no ceilings.
Children: L0, L1, Roof (StoreyBuilding). Outer walls Wall_<side>_<storey>, partitions Inner_*, stairs Stair_*. The southern end wall of a
section is an Inner_S_<storey> as well: it stands between two rooms, and its southern face belongs to the look of the neighbour.
Everything below Roof is called Roof_*, everything below L1 ends in _1.
"""
import math
import random
import sys

import bpy
import bmesh
from mathutils import Vector

from checkpoint.kit import *  # noqa: F401,F403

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
    "2": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 0, 0, .8), (0, 0, 1, 0)),
    "3": ((0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (.2, .8, 1, .8), (0, 0, 1, 0)),
    "4": ((0, .7, 0, 1.6), (0, .7, 1, .7), (1, 0, 1, 1.6)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
})

TRACE = '--profile' in sys.argv      # lists what unstick() has to move
T, HX, IN = .5, 7.0, 6.5        # outer wall, half thickness of the building, half width of its rooms
RUN, STEPS = 6.4, 16            # a flight of 4 m
END = .4                        # thickness of the wall between two sections

# Shades nobody can tell apart from 20 m share one material: fewer draw calls.
FOLD = dict(petrol_l="petrol", hazard_d="hazard", steel_l="steel", rust_d="rust", mint_d="petrol", red_d="red", wood_l="wood", black="iron", rubber="iron", asphalt_d="asphalt", line="white")
_material = m


def m(key):
    return _material(FOLD.get(key, key))


Y.m = m         # the part helpers look the palette up here


# ---------------------------------------------------------------- helpers (from the houses of Old Tungelheim)

_HELPERS = {"skin", "_hexas", "box", "many", "poly", "relief", "flat", "building", "run", "solid", "text", "bars"}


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


def building(name, size, budget, **k):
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


# ---------------------------------------------------------------- concrete, paint, paper

def facade(sd, a0, a1, y0, y1, seed, holes=(), joint=4.0, runs=6, row=.5):
    """Board marks, joints, tie holes and weather streaks on pale concrete. holes: kept free, (a0, a1, y0, y1)."""
    g, B, J = random.Random(seed), [], []
    n = max(1, round((y1 - y0) / row))
    h = (y1 - y0) / n
    for j in range(n):
        u, v = y0 + j * h, y0 + (j + 1) * h
        for p, q in _gaps(a0, a1, [(q[0] - .1, q[1] + .1) for q in holes if q[2] < v and q[3] > u]):
            a = p
            while a < q - .3:
                e = min(q, a + g.uniform(1.2, 3.6))
                k = g.random()
                if k < .46:
                    B.append((rect(a, e, u, v), "concrete_l" if k < .24 else "concrete_w"))
                a = e
    sd.many(B, .012)
    ym = (y0 + y1) / 2
    for p, q in _gaps(a0, a1, [(q[0] - .1, q[1] + .1) for q in holes if q[2] < ym + .1 and q[3] > ym - .1]):
        J.append((rc((p + q) / 2, ym, q - p, .05), "concrete_d"))
    k = max(1, round((a1 - a0) / joint))
    for i in range(1, k):
        a = a0 + (a1 - a0) * i / k
        for p, q in _gaps(y0, y1, [(q[2] - .05, q[3] + .05) for q in holes if q[0] - .1 < a < q[1] + .1]):
            J.append((rc(a, (p + q) / 2, .05, q - p), "concrete_d"))
    sd.many(J, .024)
    H = []
    for i in range(k):
        for e in (.25, .75):
            a = a0 + (a1 - a0) * (i + e) / k
            for y in (y0 + (y1 - y0) * .25, y0 + (y1 - y0) * .75):
                if not any(q[0] - .2 < a < q[1] + .2 and q[2] - .2 < y < q[3] + .2 for q in holes):
                    H.append((rc(a, y, .11, .11), "concrete_d"))
    sd.many(H, .024)
    S_ = []
    for i in range(runs):
        a, w, L_ = a0 + (a1 - a0) * (i + g.uniform(.2, .8)) / runs, g.uniform(.2, .6), g.uniform(.9, 2.6)
        for q in holes:
            if q[0] - w < a < q[1] + w and q[2] < y1:
                L_ = min(L_, y1 - q[3] - .15)
        if L_ > .4:
            S_.append(([(a - w / 2, y1), (a + w / 2, y1), (a + w * .3, y1 - L_ * .6), (a + w * .12, y1 - L_), (a - w * .2, y1 - L_ * .8)], "concrete_d" if i % 3 else "rust"))
    sd.many(S_, .036)


def mend(sd, a, y, w, h, seed):
    """A patched place: fresher concrete with a trowelled edge."""
    g = random.Random(seed)
    P = [(a + math.cos(t) * w / 2 * g.uniform(.85, 1.1), y + math.sin(t) * h / 2 * g.uniform(.85, 1.1)) for t in [math.pi * i / 4 + .3 for i in range(8)]]
    sd.relief([(P, "concrete_l")], .055)
    sd.many([(bar(a - w * .3, y - h * .1, a + w * .25, y + h * .2, .05), "concrete_w"), (bar(a - w * .2, y - h * .28, a + w * .3, y - h * .02, .05), "concrete_w")], .068)


def spall(sd, a, y, w, h, seed):
    """Broken concrete, the reinforcement shows."""
    g = random.Random(seed)
    P = [(a + math.cos(t) * w / 2 * g.uniform(.75, 1.1), y + math.sin(t) * h / 2 * g.uniform(.75, 1.1)) for t in [math.pi * i / 4 for i in range(8)]]
    sd.many([(P, "concrete_d")], .048)
    sd.many([(rc(a + w * q, y, .05, h * .66), "rust") for q in (-.2, .05, .27)] + [(rc(a, y + h * .1, w * .6, .05), "rust")], .06)


def poster(sd, a, y, kind, tilt=.04, s_=1.0):
    """Old posters: the eye, the hand, the queue, one that is half torn off."""
    w, h = .95 * s_, 1.3 * s_
    q = lambda u, v: (a + u * w + v * tilt, y + v * h - u * tilt)
    if kind == 3:
        sd.relief([([q(-.5, -.5), q(.1, -.5), q(.3, -.1), q(.5, .1), q(.5, .5), q(-.5, .5)], "paper")], .056)
        sd.many([([q(-.5, .3), q(.5, .3), q(.5, .5), q(-.5, .5)], "red")], .068)
        return
    sd.relief([([q(-.5, -.5), q(.5, -.5), q(.5, .5), q(-.5, .5)], ("paper", "petrol", "red")[kind])], .056)
    F = []
    if kind == 0:
        F = [([q(-.4, .08), q(0, .3), q(.4, .08), q(0, -.14)], "petrol"), ([q(-.5, -.5), q(.5, -.5), q(.5, -.28), q(-.5, -.28)], "red")]
        sd.many([(disc(*q(0, .08), .13 * s_, 8), "white")], .08)
        sd.many([(disc(*q(0, .08), .06 * s_, 6), "iron")], .092)
    elif kind == 1:
        F = [([q(-.2, -.3), q(.2, -.3), q(.22, .05), q(-.22, .05)], "paper")] + [([q(-.22 + .115 * i, .06), q(-.13 + .115 * i, .06), q(-.13 + .115 * i, .34 - .05 * abs(i - 1.5)), q(-.22 + .115 * i, .34 - .05 * abs(i - 1.5))], "paper") for i in range(4)]
    else:
        F = [([q(-.4 + .2 * i, -.38), q(-.26 + .2 * i, -.38), q(-.26 + .2 * i, .06 + .03 * (i % 2)), q(-.4 + .2 * i, .06 + .03 * (i % 2))], "white") for i in range(4)] + [([q(-.4, .22), q(.4, .22), q(.4, .36), q(-.4, .36)], "hazard")]
    sd.many(F, .068)


def hazard(sd, a0, a1, y, h, t=.05, step=.5, base=0.0):
    """Board with black and yellow stripes, y = its middle."""
    sd.relief([(rc((a0 + a1) / 2, y, a1 - a0, h), "hazard")], t, base)
    n = max(1, round((a1 - a0 - h * .8) / step))
    w = (a1 - a0) / (n + .4)
    k = min(h * .8, w * .5)
    sd.many([([(a0 + w * (i + .2), y - h / 2), (a0 + w * (i + .7), y - h / 2), (min(a1, a0 + w * (i + .7) + k), y + h / 2), (a0 + w * (i + .2) + k, y + h / 2)], "iron") for i in range(n)], t + .012)


def pane(sd, a, y0, y1, w, trim="petrol", nx=2, ny=1, lit=False, bars_=False, sill="concrete_l", deep=.24, shade=None):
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
            sd.many([(rc(a + e * (w / 2 + .14 + w * .22), y0 + (y1 - y0) * q, w * .3, .07), "petrol_d") for q in (.2, .5, .8)], .083)


def frame(sd, a, y0, w, h, key="petrol", t=.08, k=.16, step=True):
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


# ---------------------------------------------------------------- a section

class Sec:
    def __init__(self, r, L, trim=("petrol", "cream", "hazard")):
        self.r, self.H, self.trim = r, L / 2, trim
        self.lv = [pivot(r, "L0"), pivot(r, "L1"), pivot(r, "Roof")]
        self.p = {}

    def part(self, f, name, *a, **k):
        if (f, name) not in self.p:
            self.p[f, name] = pivot(self.lv[f], name, *a, **k)
        return self.p[f, name]

    def wall(self, side, f, holes=(), key="concrete", t=T, a=None, top=3.99, o=0.0):
        """Outer wall of a storey: body and collision. A hole that starts at the floor of L0 is a door. Returns its outer and its inner side."""
        p, y = self.part(f, f"Wall_{side}_{f}"), 4.0 * f
        ax, sg = ("z", 1 if side == "N" else -1) if side in "NS" else ("x", 1 if side == "E" else -1)
        a0, a1 = a or ((-IN, IN) if side in "NS" else (-self.H, self.H))
        sd = Side(p, ax, sg, sg * (self.H if side in "NS" else HX))
        if side in "NS" and a is None:          # reaches 10 cm into the long walls, a hair behind their ends
            solid(sd, a0 - .1, a1 + .1, y + .044, y + top - .012, t - .012, key, holes, o - .012)
        else:
            solid(sd, a0, a1, y, y + top, t, key, holes, o)
        for u, v in _gaps(a0, a1, [h[:2] for h in holes if h[2] <= y + .01]):
            sd.col(self.lv[f], "Wall_" + side, (u + v) / 2, y + 2, v - u, 4.0, t, o - t / 2)
        return sd, Side(p, ax, -sg, sd.d - sg * t)

    def end(self, f, trim, door=(-1.0, 1.0), key="concrete_l", label=None):
        """The wall to the southern neighbour, seen from there."""
        p, y = self.part(f, f"Inner_S_{f}"), 4.0 * f
        sd = Side(p, "z", -1, -self.H)
        holes = [(door[0], door[1], y, y + 2.6)] if door else []
        solid(sd, -IN + .01, IN - .01, y, y + 3.99, END - .02, key, holes, o=-.02)
        for u, v in _gaps(-IN, IN, [h[:2] for h in holes]):
            sd.col(self.lv[f], "Wall_Inner_S", (u + v) / 2, y + 2, v - u, 4.0, END, -END / 2)
        self.lining(sd, -IN, IN, y, holes, trim)
        if door:
            a, w = (door[0] + door[1]) / 2, door[1] - door[0]
            frame(sd, a, y, w, 2.6, "hazard", .07)
            flat(p, [(rect(a - w / 2, a + w / 2, -self.H, -self.H + END), "steel_d")], y + .034)
            if label:
                text(p, label, sd.at(a, y + 3.2, .02), sd.n, .26, "petrol", .24)
        return sd

    @staticmethod
    def lining(sd, a0, a1, y, holes, trim):
        """Painted dado with a stripe above it on the inner side of a wall."""
        low, up, line = trim
        P = []
        for a, e, u, v in cells(a0, a1, y + .02, y + 3.97, holes):
            k = y + 1.25
            if u < k < v:
                P += [(rect(a, e, u, k), low), (rect(a, e, k, v), up)]
            else:
                P.append((rect(a, e, u, v), low if v <= k else up))
        sd.many(P, .012)
        sd.many([(rc((a + e) / 2, y + 1.25, e - a, .1), line) for a, e in _gaps(a0, a1, [h[:2] for h in holes if h[2] < y + 1.3])], .024)

    def inner(self, f, name, ax, d, a0, a1, doors=(), trim=None, w=2.0, h=3.4, windows=()):
        """Partition, 0.2 thick, seen from its -x or -z side."""
        p, y = self.part(f, f"Inner_{name}_{f}"), 4.0 * f
        sd = Side(p, ax, -1, d - .1)
        holes = [(q - w / 2, q + w / 2, y, y + 2.55) for q in doors]
        glass = [(q - v / 2, q + v / 2, y + 1.3, y + 2.5) for q, v in windows]
        solid(sd, a0 - .05, a1 + .05, y + .032, y + h, .2, "concrete", holes + glass)["held"] = True
        low, up, line = trim or self.trim
        P = []
        for a, e, u, v in cells(a0, a1, y + .044, y + h - .02, holes + glass):
            k = y + 1.25
            P += [(rect(a, e, u, k), low), (rect(a, e, k, v), up)] if u < k < v else [(rect(a, e, u, v), low if v < k + .1 else up)]
        sd.many(P, .012)
        sd.many([(rc((a + e) / 2, y + 1.25, e - a, .08), line) for a, e in _gaps(a0, a1, [q[:2] for q in holes + glass])], .024)
        for q in doors:
            frame(sd, q, y, w, 2.55, "petrol_d", .06, .14)
        for q, v in windows:
            skin(p, [([sd.at(i, j, -.1) for i, j in rect(q - v / 2, q + v / 2, y + 1.3, y + 2.5)], "glass", sd.n)])
            frame(sd, q, y + 1.3, v, 1.2, "petrol_d", .05, .1)
            sd.box(q, y + 1.26, v + .2, .08, .3, "petrol_d", -.1)
        for a, e in _gaps(a0, a1, [q[:2] for q in holes]):
            sd.col(self.lv[f], "Wall_Inner", (a + e) / 2, y + h / 2, e - a, h, .2, -.1)
        return sd

    def grid(self, f, name, ax, d, a0, a1, doors=(), w=1.9, h=2.7, leaf=None):
        """Partition of bars. leaf: number of the first sliding door, Anim_Door_<n>, it stands open (slid by w along the wall)."""
        p, y = self.part(f, f"Inner_{name}_{f}"), 4.0 * f
        sd = Side(p, ax, -1, d)
        for a, e in _gaps(a0, a1, [(q - w / 2, q + w / 2) for q in doors]):
            bars(p, sd, a, e, y, y + h)
            sd.col(self.lv[f], "Wall_Bars", (a + e) / 2, y + h / 2, e - a, h, .12, 0)
        for i, q in enumerate(doors):
            sd.box(q, y + h - .02, w + .1, .12, .15, "hazard", 0)
            if leaf is not None:
                g = pivot(p, f"Anim_Door_{leaf + i:02d}", sd.at(q - w - .02, y, .12))
                g = pivot(g, "Inner_Leaf")          # its mesh is called Inner..., so it is cut together with the bars
                L_ = Side(g, ax, -1, 0)
                bars(g, L_, -w / 2 + .06, w / 2 - .06, .06, h - .12, "petrol", .3)
                L_.box(w / 2 - .25, 1.15, .3, .36, .1, "hazard", .07)
        return sd

    def floor(self, f, polys, hole=None):
        """Floor of a storey and its collision, hole = (x0, x1, z0, z1) of the stair below."""
        y, H = 4.0 * f, self.H
        p = self.part(f, f"Floor_{f}")
        flat(p, polys, y + .02)
        if f == 0:
            return col(self.lv[0], "Floor_0", (2 * HX, .1, 2 * H), (0, -.03, 0))
        slab(self.lv[f], f"Floor_{f}", H, hole, y)
        if hole:
            rim(p, hole, y + .02)

    def deck(self, seed, keys=("concrete", "concrete_l", "concrete_w"), hole=None, w=2.0, z0=None, z1=None, clear=(), cracks=True):
        """The wall walk at 8.0."""
        H, p, g = self.H, self.lv[2], random.Random(seed)
        z0, z1 = -H if z0 is None else z0, H if z1 is None else z1
        for i, (a, e, u, v) in enumerate(around(-IN, IN, z0, z1, hole)):
            flat(p, paving(a, e, u, v, seed + i, keys, w), 8.0)
        D_, a = [], -H          # the patrol line runs through all sections
        while a < H - .1:
            D_.append((rect(-2.05, -1.9, a + .25, a + 1.75), "hazard"))
            a += 2
        flat(p, D_, 8.012)
        # joints, tar on the old cracks, drains along the western side
        z, x_ = -H + 4, IN if not hole else hole[0] - .1
        while z < H - 1:
            for a, e in ((-IN, -2.15), (-1.8, x_)):
                flat(p, [(rect(a, e, z - .03, z + .03), "concrete_d")], 8.012)
            if any(abs(z - 1.9 - q) < 1.8 for q in clear):
                z += 4
                continue
            flat(p, [(rect(-6.3, -5.7, z - 2.2, z - 1.6), "iron")], 8.012)
            flat(p, [(rect(-6.24 + .15 * i, -6.17 + .15 * i, z - 2.14, z - 1.66), "steel") for i in range(4)], 8.024)
            z += 4
        for i in range(round(H / 5) if cracks else 0):
            x, z = g.uniform(-1.4, 2.6), -H + 1.5 + (2 * H - 5) * (i + g.random()) / round(H / 5)
            T_ = []
            for _ in range(4):
                nx, nz = x + g.uniform(-.8, .8), z + g.uniform(.4, .9)
                T_.append((bar(x, z, nx, nz, .1, .02), "asphalt"))
                x, z = nx, nz
            for k, q in enumerate(T_):
                flat(p, [q], 8.024 + .002 * (k % 2))
        slab(p, "Floor_Roof", H, hole, 8.0)
        if hole:
            rim(p, hole, 8.0, "hazard")

    def parapet(self, side, a0, a1, merlons=(), bays=(), h=.62, key="concrete", cope="concrete_l", tall=1.0, lip="petrol", o=0.0):
        """Breastwork with merlons [(a, w)], bays [(a, w)]: low steel lip where a gun or a cable needs room. Collision 1 m high all along."""
        p = self.lv[2]
        ax, sg = ("z", 1 if side == "N" else -1) if side in "NS" else ("x", 1 if side == "E" else -1)
        sd = Side(p, ax, sg, sg * (self.H if side in "NS" else HX))
        gaps_ = [(q - v / 2, q + v / 2) for q, v in bays]
        for a, e in _gaps(a0, a1, gaps_):
            if ax == "z":
                solid(sd, a - .1, e + .1, 8.012, 7.988 + h, T - .012, key, o=o - .012)
            else:
                solid(sd, a, e, 8.0, 8.0 + h, T, key, o=o)
            sd.box((a + e) / 2, 8.0 + h + .03, e - a, .11, T + .12, cope, o - T / 2)
        for a, e in gaps_:
            sd.box((a + e) / 2, 8.14, e - a, .28, .14, lip, -.09)
            flat(p, [(rect(*sorted((sd.at(0, 0, 0)[0], sd.at(0, 0, T)[0] - 2 * sg * T)), a, e) if ax == "x" else rect(a, e, *sorted((sg * self.H, sg * (self.H - T)))), "steel_d")], 8.0)
            for q in (a + .06, e - .06):
                sd.box(q, 8.0 + h / 2 + .1, .1, h + .3, T + .16, lip, o - T / 2)
        for a, w in merlons:
            sd.box(a, 8.0 + (h + .05 + tall) / 2 + .02, w, tall - h - .02, T + .02, key, o - T / 2, bevel=.05)
            sd.box(a, 8.0 + tall + .05, w + .12, .1, T + .16, cope, o - T / 2, bevel=.03)
        sd.col(p, "Parapet", (a0 + a1) / 2, 8.5, a1 - a0, 1.0, T, -T / 2)
        return sd

    def cornice(self, sd, a0, a1, key="petrol", y=7.78, h=.34, t=.16):
        """Steel band below the wall walk: runs through the whole wall."""
        sd.relief([(rc((a0 + a1) / 2, y, a1 - a0, h), key)], t)
        n = round((a1 - a0) / 2)
        sd.many([(rc(a0 + (a1 - a0) * (i + .5) / n, y, .1, .1), "steel") for i in range(n)], t + .012)


def around(x0, x1, z0, z1, hole):
    """The rectangle without the hole."""
    if not hole:
        return [(x0, x1, z0, z1)]
    a, e, u, v = hole
    return [q for q in ((x0, x1, z0, u), (x0, a, u, v), (e, x1, u, v), (x0, x1, v, z1)) if q[1] - q[0] > .02 and q[3] - q[2] > .02]


def slab(p, name, H, hole, y):
    for a, e, u, v in around(-HX, HX, -H, H, hole):
        col(p, name, (e - a, .3, v - u), ((a + e) / 2, y - .15, (u + v) / 2))


def rim(p, hole, y, key="concrete_d"):
    """Edge of the floor around a stair hole: the faces that look to the camera."""
    a, e, u, v = hole
    skin(p, [([(e, y - .32, u), (e, y - .32, v), (e, y, v), (e, y, u)], key, (-1, 0, 0)), ([(a, y - .32, v), (e, y - .32, v), (e, y, v), (a, y, v)], key, (0, 0, -1))])


def guard(p, cols, pts, y, name="Guard", top="hazard", post="petrol_d"):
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


def stair(S_, f, to, x, z, w=2.0, wall=True, tread="concrete_l", side="concrete", steel=False):
    """Straight flight of 4 m, 6.4 m long: to "n" climbs to +z, "e" to +x, (x, z) = its south-western corner. Its open side looks to the
    camera. wall: the far side stands against a wall. Returns the hole it needs in the floor above."""
    p, cols, y = S_.part(f, f"Stair_{f}"), S_.lv[f], 4.0 * f
    P = (lambda u, v, h: (x + v, y + h, z + u)) if to == "n" else (lambda u, v, h: (x + u, y + h, z + v))
    up, out = ((0, 0, -1), (-1, 0, 0)) if to == "n" else ((-1, 0, 0), (0, 0, -1))
    d, k, F = RUN / STEPS, 4.0 / STEPS, []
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
        F.append(([P(1.2, w - .05, .02), P(RUN, w - .05, .02), P(RUN, w - .05, 3.7), P(1.2, w - .05, .5)], "petrol_d", out))
        for q in (.55, .97):
            s(p, P(RUN * q, .08, 0), P(RUN * q, .08, 4 * q - .25), .12, "iron")
    skin(p, F)
    # the stringer: a coloured band that follows the slope
    n = Vector(out)
    band = [Vector(P(0, 0, .03)), Vector(P(.0, 0, .32)), Vector(P(RUN - .3, 0, 3.96)), Vector(P(RUN, 0, 3.96)), Vector(P(RUN, 0, 3.66)), Vector(P(.55, 0, .03))]
    skin(p, [([tuple(q + n * .03) for q in band], "petrol", out), ([tuple(band[1] + n * .03), tuple(band[2] + n * .03), tuple(band[2]), tuple(band[1])], "petrol", (0, 1, 0))])
    # hand rail, up to the floor above: from there the guard takes over
    for v in (.05,) if wall else (.05, w - .05):
        n_ = 5
        for i in range(n_ + 1):
            u = .06 + (RUN * .73 - .06) * i / n_
            s(p, P(u, v, u / RUN * 4 + .1), P(u, v, u / RUN * 4 + 1.0), .06, "petrol_d")
        for h, q, key in ((1.02, .08, "hazard"), (.58, .05, "petrol_d")):
            s(p, P(.06, v, h), P(RUN * .73, v, RUN * .73 / RUN * 4 + h), q, key)
    # collision: ramp, sides, the closed space below
    ang, L_ = math.atan2(4, RUN), math.hypot(4, RUN)
    yaw = 0 if to == "n" else 90

    def slope(name, v, width, below, above, u0=0.0, u1=RUN):
        q = (u0 + u1) / 2
        n_ = Vector((0, math.cos(ang), -math.sin(ang)) if to == "n" else (-math.sin(ang), math.cos(ang), 0))
        mid = Vector(P(q, v, q / RUN * 4)) + n_ * ((above - below) / 2 * math.cos(ang))
        bev.box("COL_" + name, (width, (below + above) * math.cos(ang), (u1 - u0) / math.cos(ang)), tuple(mid), m("concrete"), cols, bevel=0, rot=(-math.degrees(ang), yaw, 0))
    slope("Ramp", w / 2, w, .25, 0)
    slope("Side_Stair", .05, .1, .3, 1.0)
    if not wall:
        slope("Side_Stair", w - .05, .1, .3, 1.0)
    for u0, u1, h in ((2.4, 4.0, 1.2), (4.0, RUN, 2.2)):
        size = (w - .02, h, u1 - u0) if to == "n" else (u1 - u0, h, w - .02)
        col(cols, "Stair_Below", size, P((u0 + u1) / 2, w / 2, h / 2))
    return (x, x + w, z, z + RUN) if to == "n" else (x, x + RUN, z, z + w)


def batter(sd, a0, a1, gaps_=(), h=1.0, o=.26, key="concrete_d"):
    """Sloping foot of the wall."""
    for a, e in _gaps(a0, a1, gaps_):
        look = tuple(q + (.3 if i == 1 else 0) for i, q in enumerate(sd.n))
        F = [([sd.at(a, 0, o), sd.at(e, 0, o), sd.at(e, h * .8, .1), sd.at(a, h * .8, .1)], key, look), ([sd.at(a, h * .8, .1), sd.at(e, h * .8, .1), sd.at(e, h, 0), sd.at(a, h, 0)], "concrete_l", look),
             ([sd.at(a, 0, 0), sd.at(a, 0, o), sd.at(a, h * .8, .1), sd.at(a, h, 0)], key, (0, 0, -1) if sd.ax == "x" else (-1, 0, 0))]
        skin(sd.r, F)


def moss(p, spots, y=8.038, key="grass_d", seed=1):
    g = random.Random(seed)
    flat(p, [([(x + math.cos(i * math.pi / 4) * R * g.uniform(.55, 1.1), z + math.sin(i * math.pi / 4) * R * g.uniform(.55, 1.1)) for i in range(8)], key) for x, z, R in spots], y)


def wire(p, x, z0, z1, y, R=.32, key="steel", step=.34):
    """Coil of barbed wire along z."""
    n = round((z1 - z0) / step)
    v = [(x + math.cos(i * 2.37) * R, y + R + math.sin(i * 2.37) * R, z0 + (z1 - z0) * i / n) for i in range(n + 1)]
    for a, e in zip(v, v[1:]):
        s(p, a, e, .035, key)["held"] = True


def sandbags(p, x, z, n, rows, along="z", seed=1):
    g = random.Random(seed)
    for j in range(rows):
        for i in range(n - j % 2):
            u = (i - (n - 1 - j % 2) / 2) * .62
            at = (x + g.uniform(-.03, .03), 8.13 + j * .23, z + u) if along == "z" else (x + u, 8.13 + j * .23, z + g.uniform(-.03, .03))
            b(p, (.42, .25, .6) if along == "z" else (.6, .25, .42), at, "canvas" if (i + j) % 3 else "canvas_d", .06, rot_y=g.uniform(-4, 4))["held"] = True


def merl(a0, a1, n, w):
    return [(a0 + (a1 - a0) * (i + .5) / n, w) for i in range(n)]


# ---------------------------------------------------------------- barracks: laundry, stove pipes, shutters

@building("Wall_Barracks", (14.5, 10.6, 24), 9000)
def Wall_Barracks(r):
    S_ = Sec(r, 24, ("mint", "cream", "coral"))
    H = S_.H
    # west: two rows of windows, the upper ones with shutters
    low = [(z, 1.9, 2.9, 1.1) for z in (-9.6, -5.4, 5.0, 9.4)]
    high = [(z, 5.1, 6.6, 1.15) for z in (-10, -6.6, -3.2, .2, 6.2, 9.6)]
    for f, wins in ((0, low), (1, high)):
        holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in wins]
        sd, _ = S_.wall("W", f, holes)
        for i, (a, u, v, w) in enumerate(wins):
            pane(sd, a, u, v, w, "white" if f else "petrol", 2, 2 if f else 1, lit=(f, i) in ((1, 1), (1, 4), (0, 2)), bars_=not f, shade="petrol" if f else None)
        facade(sd, -H, H, 4.0 * f + (1.0 if not f else .1), 4.0 * f + (3.9 if not f else 3.6), 11 + f, [(q[0] - .6 * f, q[1] + .6 * f, q[2] - .2, q[3] + .2) for q in holes] + ([(-4.4, 4.3, .9, 3.1)] if not f else []), runs=7)
        if f == 0:
            batter(sd, -H, H)
            text(sd.r, "NO WAITING", sd.at(0, 2.1, .036), sd.n, .52, "petrol", .3)
            sd.many([(rc(0, 1.4, 8.0, .1), "petrol"), (rc(0, 2.8, 8.0, .1), "petrol")], .044)
            poster(sd, 7.2, 2.15, 2, .05)
            poster(sd, -7.5, 2.1, 0, -.04)
            spall(sd, 11.2, 1.6, 1.0, .9, 4)
        else:
            S_.cornice(sd, -H, H)
            sd.relief([(rc(0, 4.12, 2 * H, .2), "concrete_l")], .1)
            mend(sd, 3.2, 5.6, 1.5, 1.3, 3)
            for z in (-1.5, 7.9):       # stove pipes of the kitchen and the dormitory
                tube(sd.r, [sd.at(z, 4.6, -.1), sd.at(z, 4.6, .2), sd.at(z, 7.95, .2)], .11, "steel_d", 6)
    for z in (-1.5, 7.9):
        c(S_.lv[2], .11, 2.0, (-HX - .2, 8.96, z), "steel_d", 6)
        c(S_.lv[2], .22, .16, (-HX - .1, 10.0, z), "rust", 6, r2=.05)
    # east: seen from inside
    wins = [[(-10.2, 1.5, 2.6, 1.2), (9.2, 1.7, 2.6, 1.0), (6.0, 1.7, 2.6, 1.0)], [(-9.8, 5.3, 6.6, 1.2), (5.2, 5.3, 6.6, 1.2), (9.4, 5.3, 6.6, 1.2)]]
    for f in (0, 1):
        holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in wins[f]]
        _, In = S_.wall("E", f, holes)
        S_.lining(In, -H + T, H - T, 4.0 * f, holes, S_.trim if f == 0 else ("cloth_b", "cream", "white"))
        for a, u, v, w in wins[f]:
            pane(In, a, u, v, w, "white", 2, 1)
        S_.wall("S", f)
        door = [(-1, 1, 0, 2.6)] if f == 0 else [(-3.6, -2.2, 5.2, 6.6), (2.2, 3.6, 5.2, 6.6)]
        _, In = S_.wall("N", f, door)
        S_.lining(In, -IN, IN, 4.0 * f, door, S_.trim if f == 0 else ("cloth_b", "cream", "white"))
        if f == 0:
            frame(In, 0, 0, 2.0, 2.6, "hazard", .07)
            flat(In.r, [(rect(-1, 1, H - T, H), "steel_d")], .034)
            lamp(In, 0, 3.1)
        else:
            for a in (-2.9, 2.9):
                pane(In, a, 5.2, 6.6, 1.4, "white", 2, 2)
                In.relief([(bar(a - .8, 5.3, a + .8, 6.3, .2), "wood"), (bar(a - .8, 6.4, a + .8, 5.6, .2), "wood_d")], .1)     # boarded up since the truck
    # L0: mess and kitchen in the north, wash room behind it, stair hall in the south
    S_.floor(0, chequer(-IN, 2.1, 1.1, H, ("cream", "coral"), 1.1) + paving(2.1, IN, 1.1, H, 3, ("mint", "white", "mint"), 1.0) + paving(-IN, IN, -H, 1.1, 5, ("concrete", "concrete_w", "concrete_l"), 1.5))
    S_.inner(0, "a", "z", 1.1, -IN, IN, [-1.6], windows=[(-4.6, 1.8)])
    sd = S_.inner(0, "b", "x", 2.2, 1.2, H - T, [3.2], ("white", "mint", "petrol"))
    text(sd.r, "WASH", sd.at(7.0, 2.2, .02), sd.n, .3, "petrol", .24)
    hole = stair(S_, 0, "e", -1.5, -9.0, wall=False)
    # tiles and pipes in the wash room
    In = Side(S_.part(0, "Wall_E_0"), "x", -1, IN)
    for y, k in ((3.3, "rust"), (3.05, "steel")):
        tube(In.r, [In.at(1.5, y, .12), In.at(11.3, y, .12)], .06, k, 5)["held"] = True
    In.relief([(rc(7.6, 1.75, 1.4, .7), "steel_d")], .05)
    In.many([(rc(7.6, 1.75, 1.24, .54), "sky")], .062)
    # L1: dormitory in the north, lockers and the stair to the wall walk in the south
    S_.floor(1, planks(-IN, IN, 2.5, H, 6, w=.6) + [q for a, e, u, v in around(-IN, IN, -H, 2.5, hole) for q in planks(a, e, u, v, 7, w=.6)], hole)
    guard(S_.part(1, "Guard_1"), S_.lv[1], [(4.9, -9.05), (-1.55, -9.05), (-1.55, -6.95), (4.4, -6.95)], 4.0)
    S_.inner(1, "a", "z", 2.6, -IN, IN, [-1.2], ("cloth_b", "cream", "white"), windows=[(3.4, 1.8)])
    roofed = stair(S_, 1, "n", 4.4, -5.5)
    # the wall walk: duck boards, sandbags, laundry
    S_.deck(21, hole=roofed, z0=-H + T, clear=(-2,))
    p = S_.lv[2]
    guard(S_.part(2, "Roof_Guard"), p, [(6.4, -5.55), (4.35, -5.55), (4.35, .9)], 8.0)
    flat(p, [(rect(1.2, 3.4, -11.6 + .5 * i, -11.2 + .5 * i), "wood" if i % 3 else "wood_d") for i in range(46)], 8.05)
    S_.parapet("W", -H, H, merl(-H, H, 8, 1.5))
    S_.parapet("E", -H, H, merl(-H, H, 8, 1.5))
    sd = S_.parapet("S", -HX + T, HX - T, h=1.0)
    hazard(Side(p, "z", 1, -H + T), -5.5, 5.5, 8.55, .5)
    sandbags(p, -6.05, -2.0, 5, 4)
    sandbags(p, -5.4, -3.65, 2, 3, "x", 3)
    col(p, "Sandbags", (.5, .9, 3.1), (-6.05, 8.45, -2.0))
    q = S_.part(2, "Roof_Laundry")
    for z in (3.2, 10.6):
        b(q, (.12, 2.3, .12), (5.4, 9.15, z), "wood_d")
        b(q, (1.3, .1, .1), (5.4, 10.2, z), "wood_d")
    for x, k in ((4.85, 0), (5.95, 1)):
        s(q, (x, 10.22, 3.2), (x, 10.1, 6.9), .03, "white")
        s(q, (x, 10.1, 6.9), (x, 10.22, 10.6), .03, "white")
        for i, (z, w, h, key) in enumerate(((4.1, .8, 1.0, "cloth_w"), (5.2, .7, .8, "olive"), (6.3, .9, 1.25, "cloth_b"), (7.6, 1.1, 1.3, "cloth_w"), (8.8, .6, .7, "red"), (9.7, .6, .95, "olive"))):
            z += .25 * k
            sd = Side(q, "x", -1, x)
            top = 10.11
            sd.many([([(z - w / 2, top), (z + w / 2, top), (z + w / 2 - .05, top - h), (z, top - h + .08), (z - w / 2 + .04, top - h - .04)], key)], .02)
            sd.many([([(z - w / 2, top - h * .8), (z + w / 2, top - h * .8), (z + w / 2, top - h * .7), (z - w / 2, top - h * .7)], "white" if key != "cloth_w" else "cloth_b")], .032) if i % 2 == 0 else None
    moss(p, [(-5.6, 10.6, .7), (-5.8, -10.6, .6), (.4, 6.6, .4)])


# ---------------------------------------------------------------- breach: a truck went through

def jag(prof, hx, r, x, key="concrete"):
    return prism(r, prof, hx, (x, 0, 0), key)


@building("Wall_Breach", (14, 9.05, 12), 9000)
def Wall_Breach(r):
    lv = [pivot(r, "L0"), pivot(r, "L1"), pivot(r, "Roof")]
    g = random.Random(8)
    # what is left of the outer walls
    left = {0: ([(-6, 0), (-3.7, 0), (-3.95, .9), (-4.5, 1.5), (-4.1, 2.5), (-4.9, 3.1), (-4.6, 3.98), (-6, 3.98)], [(6, 0), (3.75, 0), (3.9, 1.3), (4.7, 1.9), (4.35, 2.8), (5.0, 3.98), (6, 3.98)]),
            1: ([(-6, 4), (-4.6, 4), (-5.1, 4.8), (-4.4, 5.7), (-4.9, 6.6), (-3.9, 7.3), (-3.6, 7.98), (-6, 7.98)], [(6, 4), (5.0, 4), (4.6, 5.0), (5.2, 5.9), (4.3, 6.7), (4.0, 7.98), (6, 7.98)])}
    for f, (a, e) in left.items():
        for side, sg in (("W", -1), ("E", 1)):
            p = pivot(lv[f], f"Wall_{side}_{f}")
            for prof in (a, e):
                jag(prof if sg < 0 else [(z * 1.0, y) for z, y in prof], T / 2 - .004, p, sg * (HX - T / 2))
            if sg > 0:
                continue
            sd = Side(p, "x", -1, -HX + .004)
            for q0, q1, sd_ in ((-6, -5.2, 7), (5.2, 6, 8)):
                facade(sd, q0, q1, 4 * f + (.9 if not f else .1), 4 * f + (3.0 if not f else 3.6), sd_ + f, joint=9, runs=1)
            if f == 0:
                batter(sd, -6, -4.05)
                batter(sd, 4.05, 6)
                hazard(sd, -5.95, -4.7, 1.75, .3)
            else:
                for u0, u1 in ((-6, -3.75), (4.1, 6)):
                    sd.relief([(rc((u0 + u1) / 2, 7.78, u1 - u0, .34), "petrol")], .16)
                for u0, u1 in ((-6, -4.75), (5.05, 6)):
                    sd.relief([(rc((u0 + u1) / 2, 4.12, u1 - u0, .2), "concrete_l")], .1)
    # rusty bars that reach out of the broken edges
    for f, y, z0, dz in [(0, 1.0, -3.95, 1), (0, 2.4, -4.15, 1), (0, 1.5, 4.1, -1), (0, 2.7, 4.4, -1), (1, 5.6, -4.45, 1), (1, 7.2, -4.0, 1), (1, 5.1, 4.65, -1), (1, 6.8, 4.35, -1)]:
        for x in (-6.85, -6.65, 6.75):
            q, h = g.uniform(.5, 1.0), g.uniform(-.5, .35)
            a, k = (x, y, z0 - dz * .2), (x + g.uniform(-.1, .1), y + h * .3, z0 + dz * q * .6)
            s(lv[f], a, k, .05, "rust")["held"] = True
            s(lv[f], k, (k[0] + g.uniform(-.2, .2), k[1] + h, k[2] + dz * q * .4), .04, "rust")["held"] = True
    # floors: torn stubs of the upper storey, tyre tracks and dust below
    p = pivot(lv[0], "Floor_0")
    flat(p, [(rect(-HX, HX, -3.5, 3.5), "mud"), (rect(-HX, HX, -6, -3.5), "concrete_w"), (rect(-HX, HX, 3.5, 6), "concrete_w")], .02)
    flat(p, [([(-7, z), (-4, z + .15), (0, z - .1), (4, z + .2), (7, z), (7, z + .5), (4, z + .65), (0, z + .4), (-4, z + .6), (-7, z + .5)], "soil") for z in (-1.6, 1.0)], .032)
    flat(p, [([(x + math.cos(i * 1.05) * R * g.uniform(.7, 1.1), z + math.sin(i * 1.05) * R * g.uniform(.7, 1.1)) for i in range(6)], k) for x, z, R, k in
             ((-5.2, 2.6, .7, "concrete"), (-2.2, -2.7, .6, "concrete_l"), (2.4, 2.5, .5, "concrete"), (5.3, -2.5, .8, "concrete_l"), (3.0, -.3, .35, "concrete"), (-3.2, .2, .3, "concrete_l"))], .044)
    col(lv[0], "Floor_0", (14, .1, 12), (0, -.03, 0))
    for sg, seed in ((-1, 3), (1, 9)):
        p = pivot(lv[1], "Floor_1_" + ("S" if sg < 0 else "N"))
        edge, xs = [], [-6.5, -5.2, -4.1, -2.6, -1.2, .4, 1.9, 3.1, 4.7, 5.6, 6.5]
        for i, x in enumerate(xs):
            edge.append((x, sg * (4.4 + (.75 if i % 2 else 0) + random.Random(seed + i).uniform(-.25, .25))))
        extr(p, [(-6.5, sg * 6)] + edge + [(6.5, sg * 6)], 3.72, 4.0, "concrete")
        for x, z in edge[1:-1:2]:
            s(p, (x, 3.85, z + sg * .1), (x + .1, 3.75, z - sg * .7), .05, "rust")
            s(p, (x + .1, 3.75, z - sg * .7), (x + .2, 3.25, z - sg * .95), .05, "rust")
    # rubble at both sides; the doors of the neighbours at x = 0 stay free
    p = pivot(lv[0], "Rubble")
    for sg in (-1, 1):
        for x0, x1, h, sd_ in ((-6.4, -1.7, 1.5, 2), (1.7, 6.4, 1.8, 5)):
            heap(p, 1.0, h, "concrete_d concrete concrete_w", sd_ + sg, 9, 3, (((x0 + x1) / 2), 0, sg * 4.95), 2.2, 1.0, .22, 1.1)
            for i in range(6):          # slabs and blocks on it
                x, z = g.uniform(x0 + .5, x1 - .5), sg * g.uniform(4.0, 5.5)
                w = g.uniform(.45, 1.1)
                b(p, (w, .28, w * g.uniform(.6, 1)), (x, g.uniform(.15, h * .75), z), g.choice(("concrete", "concrete_l", "concrete_w")), 0, rot=(g.uniform(-35, 35), g.uniform(0, 90), g.uniform(-25, 25)))["held"] = True
            for i in range(3):
                x, z = g.uniform(x0 + .5, x1 - .5), sg * g.uniform(4.2, 5.2)
                s(p, (x, .4, z), (x + g.uniform(-.5, .5), h + g.uniform(.1, .7), z - sg * g.uniform(0, .5)), .05, "rust")["held"] = True
            col(lv[0], "Rubble", (5.2, 2.0, 2.2), (math.copysign(4.35, x0 + x1), 1.0, sg * 4.9))
    for x, z in ((-3.4, 3.6), (4.3, -3.55), (-5.0, -3.6)):      # a barrier that did not hold
        b(p, (.9, .5, .3), (x, .25, z), "white", 0, rot_y=20 * z)
        b(p, (.3, .52, .32), (x, .262, z), "red", 0, rot_y=20 * z)
    # inside of the neighbour's rooms: paint and tiles are still on the torn wall (the plane of the armoury is at z = +6)
    # the wall walk: two broken decks and a steel footbridge between them
    p = lv[2]
    for sg, xs in ((-1, [-7, -5.8, -4.6, -3.4, -2.45]), (1, [-7, -5.6, -4.4, -3.3, -2.45])):
        L_ = [(x, sg * (3.75 + (.8 if i % 2 else 0) + .25 * (i % 3))) for i, x in enumerate(xs)]
        R_ = [(-x, z + sg * .2) for x, z in reversed(L_)]
        extr(p, [(-7, sg * 6)] + L_ + [(-2.45, sg * 3.2), (2.45, sg * 3.2)] + R_ + [(7, sg * 6)], 7.66, 8.0, "concrete")
        col(p, "Floor_Roof", (14, .3, 1.6), (0, 7.85, sg * 5.2))
        col(p, "Floor_Roof", (4.9, .3, 1.3), (0, 7.85, sg * 3.8))
        for x, z in L_[1::2] + R_[1::2]:
            for q in (-.25, .2):
                s(p, (x + q, 7.85, z + sg * .1), (x + q, 7.8, z - sg * .8), .05, "rust")
                s(p, (x + q, 7.8, z - sg * .8), (x + q * 1.4, 7.35, z - sg * 1.1), .05, "rust")
        flat(p, [(rect(-2.05, -1.9, sg * 5.6 - .5, sg * 5.6 + .4), "hazard"), (rect(-2.2, 2.2, sg * 3.95 - .14, sg * 3.95 + .14), "hazard")], 8.012)
        # breastwork that still stands
        for side in (-1, 1):
            z0, z1 = sorted((sg * 6, sg * 4.75))
            sd = Side(p, "x", side, side * HX)
            solid(sd, z0, z1, 8.0, 8.62, T, "concrete")
            sd.box((z0 + z1) / 2, 8.66, z1 - z0, .09, T + .12, "concrete_l", -T / 2)
            sd.box(sg * 5.45, 8.86, .8, .38, T + .02, "concrete", -T / 2, bevel=.05)
            b(p, (.42, .3, .5), (side * 6.6, 8.13, sg * 4.35), "concrete_w", 0, rot=(12, 30, 20))
            col(p, "Parapet", (T, 1.0, 1.3), (side * (HX - T / 2), 8.5, sg * 5.4))
            guard(pivot(p, f"Roof_Guard_{'S' if sg < 0 else 'N'}{'W' if side < 0 else 'E'}"), p, [(side * 6.5, sg * 4.75), (side * 2.3, sg * 4.75), (side * 2.3, sg * 3.3)], 8.0, top="red")
    q = pivot(p, "Roof_Bridge")
    flat(q, [(rect(-2.2, 2.2, -3.2 + .8 * i, -2.4 + .8 * i), "steel" if i % 2 else "steel_d") for i in range(8)], 8.0)
    flat(q, [(rect(-2.05, -1.9, -2.6 + 2 * i, -1.2 + 2 * i), "hazard") for i in range(3)], 8.012)
    for x in (-2.3, 2.3):
        b(q, (.2, .5, 7.6), (x, 7.76, 0), "petrol", 0)
        for z in (-3.6, 3.6):
            b(q, (.5, .12, .6), (x, 8.06, z), "iron", 0)
        for z in (-3.0, -1.0, 1.0, 3.0):
            s(q, (x, 8.0, z), (x, 9.0, z), .08, "petrol_d")
        for h, w in ((9.0, .09), (8.5, .05)):
            s(q, (x, h, -3.3), (x, h, 3.3), w, "hazard" if w > .06 else "petrol_d")
        for z in (-2.0, 2.0):
            s(q, (x, 8.0, z - 1), (x, 9.0, z + 1), .05, "petrol_d")
        col(p, "Guard", (.12, 1.0, 6.6), (x, 8.5, 0))
    hazard(Side(q, "x", -1, -2.4), -3.2, 3.2, 7.76, .4, .02)
    col(p, "Floor_Bridge", (4.6, .3, 6.5), (0, 7.85, 0))


# ---------------------------------------------------------------- armoury: buttresses, slits, plates, the service passage

@building("Wall_Armoury", (14.6, 10.0, 32), 9000)
def Wall_Armoury(r):
    S_ = Sec(r, 32, ("olive", "concrete_l", "hazard"))
    H = S_.H
    door = (-1.2, 1.2, 0, 2.7)
    sd, _ = S_.wall("W", 0, [door])
    facade(sd, -H, H, .95, 3.9, 31, [(-2.2, 4.9, 0, 3.7)], runs=9)
    posts = [-14.6, -10.6, -6.4, 6.4, 10.6, 14.6]
    batter(sd, -H, H, [(-1.9, 1.9)] + [(z - .6, z + .6) for z in posts])
    # the armoured door of the service passage stands open on its rail
    hazard(sd, -1.6, 1.6, 3.0, .5, .16)
    sd.relief([(rc(e * 1.42, 1.38, .44, 2.75), "petrol") for e in (-1, 1)], .16)
    sd.box(1.5, 3.34, 6.9, .12, .44, "iron", .2)
    sd.box(3.25, 1.68, 2.7, 3.1, .12, "petrol", .34, bevel=.04)
    sd.relief([(rc(3.25, y, 2.4, .16), "petrol_d") for y in (.6, 1.6, 2.6)], .44, .38)
    text(sd.r, "2", sd.at(3.25, 1.7, .445), sd.n, .7, "white", .26)
    lamp(sd, 0, 3.62, "glow_amber")
    flat(sd.r, [(rect(-HX, -IN, -1.2, 1.2), "steel_d")], .03)
    text(sd.r, "SERVICE", sd.at(-4.1, 2.5, .036), sd.n, .36, "petrol", .3)
    for z, k in ((8.5, 1), (-8.5, 3)):
        poster(sd, z, 2.1, k, .05)
    slits = [(z, 5.4, 6.0, 2.0) for z in (-12.6, -8.5, -3.6, 0, 3.6, 8.5, 12.6)]
    holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in slits]
    up, _ = S_.wall("W", 1, holes)
    facade(up, -H, H, 4.1, 7.6, 32, [(q[0] - .1, q[1] + .1, q[2] - .3, q[3] + .7) for q in holes], runs=9)
    S_.cornice(up, -H, H)
    for a, u, v, w in slits:
        pane(up, a, u, v, w, "iron", 3, 1, deep=.34)
        up.relief([(rc(a, v + .36, 2.3, .4), "petrol")], .14)
    for z in posts:             # buttresses, leaning on the wall over both storeys
        for s_, y0, y1, o0, o1 in ((sd, 0, 3.98, .34, .24), (up, 4.0, 7.55, .24, .14)):
            F, w = [], .42
            F.append(([s_.at(z - w, y0, o0), s_.at(z + w, y0, o0), s_.at(z + w, y1, o1), s_.at(z - w, y1, o1)], "concrete_l", tuple(q + (.1 if i == 1 else 0) for i, q in enumerate(s_.n))))
            F.append(([s_.at(z - w, y0, 0), s_.at(z - w, y0, o0), s_.at(z - w, y1, o1), s_.at(z - w, y1, 0)], "concrete", (0, 0, -1)))
            F.append(([s_.at(z - w, y1, 0), s_.at(z + w, y1, 0), s_.at(z + w, y1, o1), s_.at(z - w, y1, o1)], "concrete_l", (0, 1, 0)))
            skin(s_.r, F)
    for s_, z, y in ((sd, 12.6, 2.2),):       # riveted plate over an old hole
        s_.relief([(rc(z, y, 1.9, 1.3), "steel")], .07)
        s_.many([(rc(z + a * .82, y + e * .52, .1, .1), "iron") for a in (-1, 0, 1) for e in (-1, 1)], .082)
    # south: the broken edge at the breach, seen from the west
    for f in (0, 1):
        holes = [(-1, 1, 0, 2.6)] if f == 0 else []
        p = S_.part(f, f"Wall_S_{f}")
        o_, _ = S_.wall("S", f, holes)
        facade(o_, -IN, IN, 4.0 * f + .1, 4.0 * f + 3.6, 51 + f, holes, runs=5)
        if f == 0:
            frame(o_, 0, 0, 2.0, 2.6, "hazard", .07)
            flat(p, [(rect(-1, 1, -H, -H + T), "steel_d")], .034)
            text(p, "KEEP OUT", o_.at(-3.9, 2.0, .036), o_.n, .36, "red", .3)
        else:           # the paint and tiles of the room that is gone, and its picture
            o_.many([([(-6.4, 4.2), (-1.6, 4.2), (-1.9, 5.1), (-1.3, 5.9), (-2.2, 6.8), (-3.0, 7.4), (-6.4, 7.4)], "mint"), ([(.6, 4.2), (6.4, 4.2), (6.4, 6.5), (5.2, 6.9), (3.8, 6.4), (2.2, 6.9), (1.2, 5.8)], "coral")], .048)
            o_.many([(rc(-6.0 + .55 * i, 4.5 + .55 * j, .48, .48), "white") for i in range(7) for j in range(3) if (i * 7 + j * 5) % 6], .062)
            o_.relief([(rc(3.6, 5.7, 1.1, .8), "wood_d")], .1)
            o_.many([(rc(3.6, 5.7, .9, .6), "sky"), ], .112)
            o_.many([([(3.16, 5.41), (4.04, 5.41), (4.04, 5.6), (3.7, 5.8), (3.4, 5.58), (3.16, 5.66)], "green")], .124)
            o_.box(-3.4, 5.2, .8, .34, .5, "white", .25)            # the basin still hangs there
            tube(p, [o_.at(-3.4, 5.1, .3), o_.at(-3.4, 4.7, .3), o_.at(-3.4, 4.6, .02)], .04, "steel", 5)
    # east
    dE = (-1.2, 1.2, 0, 2.7)
    _, In = S_.wall("E", 0, [dE])
    S_.lining(In, -H + T, H, 0, [dE], S_.trim)
    frame(In, 0, 0, 2.4, 2.7, "hazard", .08)
    In.box(-2.75, 1.42, 2.6, 2.75, .14, "petrol", .16)
    In.relief([(rc(-2.75, y, 2.3, .16), "petrol_d") for y in (.5, 1.5, 2.4)], .26, .22)
    flat(In.r, [(rect(IN, HX, -1.2, 1.2), "steel_d")], .03)
    wE = [(z, 5.4, 6.0, 1.8) for z in (-13.5, 5.2, 9.0, 12.8)]
    holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in wE]
    _, In1 = S_.wall("E", 1, holes)
    S_.lining(In1, -H + T, H, 4.0, holes, S_.trim)
    for a, u, v, w in wE:
        pane(In1, a, u, v, w, "iron", 3, 1)
    # L0: the passage, a stair hall and one cage in the south, two cages in the north
    S_.floor(0, paving(-IN, IN, -1.6, 1.6, 7, ("concrete_w", "concrete", "concrete_w"), 1.6) + paving(-IN, IN, -H + T, -1.6, 8, ("concrete", "concrete_l", "concrete_w"), 1.6) + paving(-IN, IN, 1.6, H, 9, ("concrete", "concrete_l", "concrete_w"), 1.6)
             + [(rect(-IN, IN, -H, -H + T), "concrete_d")])
    flat(S_.part(0, "Floor_0"), [(rect(-6.4 + 1.3 * i, -5.6 + 1.3 * i, z - .07, z + .07), "hazard") for i in range(10) for z in (-1.25, 1.25)], .032)
    S_.inner(0, "a", "z", -1.7, -IN, IN, [0], windows=[(-4, 1.8)])
    S_.inner(0, "b", "z", 1.7, -IN, IN, [0], windows=[(-4, 1.8), (4, 1.8)])
    S_.grid(0, "Cage_a", "x", -1.7, -H + T, -1.85, [-6.0], leaf=1)
    S_.grid(0, "Cage_b", "x", -1.7, 1.85, H, [9.5], leaf=2)
    S_.grid(0, "Cage_c", "x", 1.7, 1.85, H, [6.5], leaf=3)
    hole = stair(S_, 0, "n", 4.4, -13.5, tread="concrete_l", side="concrete_w")
    # L1: workshop and store, the flight goes on along the same wall
    S_.floor(1, [q for a, e, u, v in around(-IN, IN, -H + T, 3.0, hole) for q in paving(a, e, u, v, 12, ("concrete_w", "concrete", "olive"), 1.6)] + planks(-IN, IN, 3.0, H, 13, w=.7, keys=("wood_d", "wood")), hole)
    guard(S_.part(1, "Guard_1"), S_.lv[1], [(6.4, -13.55), (4.35, -13.55), (4.35, -7.1)], 4.0)
    S_.inner(1, "a", "z", 3.0, -IN, IN, [0], windows=[(-4, 1.8), (4, 1.8)])
    S_.grid(1, "Cage_d", "x", -1.9, -11.0, 2.88, [-4.0], leaf=4)
    S_.grid(1, "Cage_e", "z", -11.0, -IN, -1.9, h=2.7)
    roofed = stair(S_, 1, "n", 4.4, -5.7, tread="concrete_l", side="concrete_w")
    # the wall walk
    p = S_.lv[2]
    S_.deck(41, ("concrete", "concrete_w", "steel"), roofed, clear=(8,))
    guard(S_.part(2, "Roof_Guard"), p, [(6.4, -5.75), (4.35, -5.75), (4.35, .7)], 8.0)
    S_.parapet("W", -H, H, [(z, 2.2) for z in (-14.6, -10.6, -6.4, -2.1, 2.1, 5.4, 10.6, 14.6)], [(8.0, 2.4)], h=.7, tall=1.15)
    S_.parapet("E", -H, H, [(z, 2.2) for z in (-14.6, -11.0, -4.4, 0, 4.4, 8.6, 12.8)], [(-8.0, 2.4)], h=.7, tall=1.15)
    for x, z in ((-6, 8), (6, -8)):         # marks below the automatic guns
        flat(p, [(rect(x - 1.1, x + 1.1, z - 1.1, z + 1.1) if x > 0 else rect(x - .45, x + 1.1, z - 1.1, z + 1.1), "hazard")] if x < 0 else [(rect(x - 1.1, x + .45, z - 1.1, z + 1.1), "hazard")], 8.026)
        flat(p, [(rect(x - .3, x + .95, z - .95, z + .95), "steel_d")] if x < 0 else [(rect(x - .95, x + .3, z - .95, z + .95), "steel_d")], 8.038)
    q = S_.part(2, "Roof_Vents")
    for i, z in enumerate((5.6, 8.6, 11.6)):
        c(q, .5, 1.0, (5.4, 8.5, z), "steel", 10)
        c(q, .8, .3, (5.4, 9.15, z), "petrol", 10, r2=.62)
        c(q, .62, .3, (5.4, 9.42, z), "petrol", 10, r2=.12)
        col(p, "Vent", (1.1, 1.4, 1.1), (5.4, 8.7, z))
    # the hoist for ammunition over the west side
    q = S_.part(2, "Roof_Hoist")
    b(q, (.7, .14, .7), (-5.4, 8.08, -12.6), "iron")
    s(q, (-5.4, 8.1, -12.6), (-5.4, 9.9, -12.6), .18, "hazard")
    s(q, (-5.0, 9.85, -12.6), (-7.2, 9.85, -12.6), .16, "hazard")
    s(q, (-5.4, 9.0, -12.6), (-6.4, 9.8, -12.6), .09, "hazard")
    s(q, (-7.12, 9.8, -12.6), (-7.12, 8.9, -12.6), .035, "iron")
    b(q, (.12, .26, .2), (-7.12, 8.8, -12.6), "iron")
    c(q, .2, .4, (-5.15, 9.1, -12.6), "steel_d", 8, "z")
    col(p, "Hoist", (.6, 1.9, .6), (-5.4, 8.95, -12.6))
    moss(p, [(-5.7, 2.6, .6), (5.8, 14.6, .7), (.6, -11.6, .5)])


# ---------------------------------------------------------------- gatehouse: the showpiece

GATE_X = -6.4                   # axis of the gate leaf, 0.6 thick, in its slot behind the front


def ring(p, x, y, z, ry, rz, w, d, key, side, n=24):
    """Upright elliptic ring that looks to -x: front, outer and inner rim."""
    F = []
    P = lambda i, q, o: (x + o, y + math.sin(2 * math.pi * i / n) * (ry - q), z + math.cos(2 * math.pi * i / n) * (rz - q))
    for i in range(n):
        j, a = i + 1, 2 * math.pi * (i + .5) / n
        up = (0, math.sin(a), math.cos(a))
        F.append(([P(i, 0, 0), P(j, 0, 0), P(j, w, 0), P(i, w, 0)], key if i % 7 != 3 else "rust", (-1, 0, 0)))
        F.append(([P(i, 0, 0), P(j, 0, 0), P(j, 0, d), P(i, 0, d)], side, up))
        F.append(([P(i, w, 0), P(j, w, 0), P(j, w, d), P(i, w, d)], side, tuple(-q for q in up)))
    skin(p, F)


@building("Wall_Gatehouse", (14.7, 14.05, 24), 9000)
def Wall_Gatehouse(r):
    S_ = Sec(r, 24, ("petrol", "cream", "hazard"))
    H, G = S_.H, 5.25
    S_.end(0, ("olive", "concrete_l", "hazard"), label="GATE")
    S_.end(1, ("olive", "concrete_l", "hazard"), label="VISA")
    # west, ground floor: piers, jambs in front of the slot, lintel
    p = S_.part(0, "Wall_W_0")
    sd = Side(p, "x", -1, -HX)
    small = [(z - .5, z + .5, 1.7, 2.7) for z in (-9.9, 9.9)]
    for a, e in ((-H, -G), (G, H)):
        solid(sd, a, e, 0, 3.99, T, "concrete", [q for q in small if a < q[0] < e])
        sd.col(S_.lv[0], "Wall_W", math.copysign((H + 5) / 2, a + e), 2, H - 5, 4.0, T, -T / 2)
        facade(sd, a, e, .95, 3.9, 61 + int(e), [q for q in small if a < q[0] < e] + [(-7.6, -5.0, 0, 4), (5.0, 7.6, 0, 4)], runs=3)
    solid(sd, -G + .01, G - .01, 3.735, 3.99, .26, "concrete_l")
    for e in (-1, 1):
        solid(sd, *sorted((e * 5.0, e * (G + .1))), 0, 3.72, .248, "concrete_l", o=-.012)
        pane(sd, e * 9.9, 1.7, 2.7, 1.0, "petrol", 2, 1, lit=e > 0, bars_=True)
    batter(sd, -H, -7.45)
    batter(sd, 7.45, H)
    b(p, (.1, .27, 2 * G), (GATE_X + .39, 3.855, 0), "concrete_d")
    hazard(sd, -4.9, 4.9, 3.86, .24, .05, .6)
    poster(sd, -11.2, 2.2, 0, .05, .85)
    poster(sd, 8.4, 2.2, 1, -.05)
    poster(sd, 11.3, 2.1, 3, .04, .85)
    poster(sd, -8.4, 2.2, 2, -.04)
    # west, upper floor: the sign, and a window band over it
    p1 = S_.part(1, "Wall_W_1")
    up = Side(p1, "x", -1, -HX)
    band = [(z - .75, z + .75, 6.3, 7.3) for z in (-4, -2, 0, 2, 4)]
    flank = [(z - .6, z + .6, 5.2, 6.6) for z in (-10.6, -8.6, 8.6, 10.6)]
    solid(up, -5.55, 5.55, 4.0, 7.978, .248, "concrete", band, o=-.012)
    for a, e in ((-H, -5.45), (5.45, H)):
        solid(up, a, e, 4.0, 7.99, T, "concrete", [q for q in flank if a < q[0] < e])
    solid(up, -5.35, 5.35, 4.03, 7.6, .1, "concrete_d", o=-.94)["held"] = True          # back of the slot
    for a, e, t in ((-H, -5.45, T), (-5.45, 5.45, 1.04), (5.45, H, T)):
        up.col(S_.lv[1], "Wall_W", (a + e) / 2, 6, e - a, 4.0, t, -t / 2)
    for i, (a, e, u, v) in enumerate(band):
        pane(up, (a + e) / 2, u, v, e - a, "white", 2, 1, lit=i in (1, 3), deep=.2)
    for i, (a, e, u, v) in enumerate(flank):
        pane(up, (a + e) / 2, u, v, e - a, "white", 2, 2, lit=i == 2)
    facade(up, -H, H, 4.1, 7.6, 63, [(-7.6, 7.6, 4, 8)] + [(q[0] - .1, q[1] + .1, q[2] - .2, q[3] + .2) for q in flank], runs=9)
    S_.cornice(up, -H, H)
    up.relief([(rc(0, 5.2, 10.7, 1.36), "petrol")], .12)
    up.relief([(rc(0, 5.92, 10.9, .1), "hazard"), (rc(0, 4.48, 10.9, .1), "hazard")], .18)
    text(p1, "CHECKPOINT ZERO", up.at(0, 5.2, .125), up.n, .46, "white", .3)
    for i in range(12):
        up.box(-5.1 + 10.2 * i / 11, 5.92, .14, .14, .1, "glow_amber", .22)["held"] = True
    # two pylons with lamps carry the gate
    top = S_.lv[2]
    for e in (-1, 1):
        z = e * 6.45
        sd.box(z, 1.99, 2.0, 3.98, .3, "concrete_l", .14)
        up.box(z, 5.97, 1.8, 3.92, .3, "concrete_l", .14)
        hazard(sd, z - 1.02, z + 1.02, 1.0, 1.1, .305, .52)
        sd.relief([(rc(z, .2, 2.1, .4), "concrete_d")], .33)
        up.relief([(rc(z, 6.0, .16, 3.0), "petrol"), (rc(z - .4, 6.0, .16, 3.0), "petrol"), (rc(z + .4, 6.0, .16, 3.0), "petrol")], .34, .28)
        lamp(Side(p, "x", -1, -HX - .29), z, 2.6)
        b(top, (.82, 1.5, 1.8), (-6.86, 8.75, z), "concrete_l", .05)
        b(top, (.98, .16, 1.98), (-6.86, 9.55, z), "petrol", 0)
        c(top, .2, .24, (-6.86, 9.72, z), "iron", 8)
        bev.blob("p", (.42, .42, .42), (-6.86, 10.14, z), [m("glow_white")], top, seed=1, jit=0, subdiv=2)["held"] = True
        col(top, "Pylon", (.9, 1.6, 1.8), (-6.85, 8.8, z))
    # east
    wins = [(z - .55, z + .55, 1.5, 2.6) for z in (-8.6, 8.8)]
    gate = (-4.97, 4.97, 0, 3.72)
    _, In = S_.wall("E", 0, [gate] + wins)
    for a, e in ((-H + END, -5.4), (5.4, H)):
        S_.lining(In, a, e, 0, [q for q in wins if a < q[0] < e], S_.trim)
    for a, e, u, v in wins:
        pane(In, (a + e) / 2, u, v, e - a, "white", 2, 1)
    hazard(In, -4.9, 4.9, 3.86, .24, .05, .6)
    wins = [(z - .8, z + .8, 5.2, 6.7) for z in (-9, -3, 0, 3, 9)]
    _, In1 = S_.wall("E", 1, wins)
    S_.lining(In1, -H + END, H, 4.0, wins, ("petrol", "cream", "hazard"))
    for a, e, u, v in wins:
        pane(In1, (a + e) / 2, u, v, e - a, "white", 2, 2)
    # the passage and its two walls, each with a door at x = 0
    for name, d, trim in (("Gate_S", -5.4, ("petrol", "cream", "hazard")), ("Gate_N", 5.0, ("concrete_d", "concrete_l", "hazard"))):
        q = S_.part(0, f"Inner_{name}_0")
        w = Side(q, "z", -1, d)
        door = [(-1, 1, 0, 2.6)]
        x0 = GATE_X + .36 if d > 0 else -IN + .55
        solid(w, x0, IN - .01, .005, 3.99, .4, "concrete", door)
        S_.lining(w, x0, IN, 0, door, trim)
        frame(w, 0, 0, 2.0, 2.6, "petrol_d", .07)
        for a, e in ((x0, -1), (1, IN)):
            w.col(S_.lv[0], "Wall_Inner", (a + e) / 2, 2, e - a, 4.0, .4, -.2)
        if d > 0:               # what the driver reads while he waits
            text(q, "ENGINE OFF", w.at(-3.75, 2.15, .02), w.n, .27, "red", .26)
            text(q, "PAPERS", w.at(3.75, 2.15, .02), w.n, .36, "petrol", .26)
            for x in (-2.0, 2.0, 5.6):
                lamp(w, x, 3.1)
            for x in (-5.2, 5.0):
                w.relief([(rc(x, .4, .5, .8), "hazard")], .1)
                w.many([(rc(x, .4, .5, .2), "iron")], .112)
        else:
            lamp(w, 0, 3.1)
    for e in (-1, 1):           # jambs that close the slot at both sides of the passage
        b(p, (.7, 3.98, .15), (GATE_X, 1.97, e * 5.3), "steel_d")
    road = [(rect(-HX, HX, a, e), "asphalt") for a, e in ((-5, -.3), (.3, 5))] + [(rect(-HX, HX, -.3, .3), "concrete_w")]
    S_.floor(0, road + chequer(-IN, IN, -H, -5.0, ("cream", "petrol"), 1.1) + chequer(-IN, IN, 5.0, H, ("concrete_l", "petrol"), 1.1))
    fl = S_.part(0, "Floor_0")
    flat(fl, [(rect(-6.0 + 2.6 * i, -4.6 + 2.6 * i, z - .07, z + .07), "white") for i in range(5) for z in (-2.5, 2.5)] + [(rect(GATE_X - .3, GATE_X + .3, -5, 5), "hazard")]
         + [(bar(x, z - .5, x + .55, z, .16), "white") for x in (1.2, 2.2) for z in (-2.9, 2.1)] + [(bar(x, z + .5, x + .55, z, .16), "white") for x in (1.2, 2.2) for z in (-2.9, 2.1)], .032)
    flat(fl, [(rect(GATE_X - .22, GATE_X + .22, -5 + i * .8, -4.6 + i * .8), "iron") for i in range(13)] + [(disc(3.6, 3.2, .7, 9), "iron"), (disc(-3.4, -3.6, .5, 8), "iron")], .044)
    flat(fl, [(rect(-HX, HX, z - .09, z + .09), "steel_d") for z in (-.12, .12)], .032)
    # L1: the visa office over the gate, a waiting room and a file room
    S_.floor(1, [(q, k) for q, k in planks(-IN + .54, IN, -5.5, 5.5, 4, ("wood", "wood_d"), .55)] + chequer(-IN, IN, -H, -5.5, ("cream", "petrol"), 1.1) + planks(-IN, IN, 5.5, H, 5, ("wood_d", "wood"), .6))
    fl = S_.part(1, "Floor_1")
    flat(fl, [(rect(-1.0, 1.0, -5.4, -2.5), "red"), (rect(-1.0, 1.0, 2.5, 5.4), "red"), (rect(-3.4, 3.4, -2.5, 2.5), "red")], 4.032)
    flat(fl, [(rect(-3.15, 3.15, e * 2.25 - .06, e * 2.25 + .06), "hazard") for e in (-1, 1)] + [(rect(e * 3.15 - .06, e * 3.15 + .06, -2.15, 2.15), "hazard") for e in (-1, 1)], 4.044)
    w = S_.inner(1, "a", "z", -5.5, -IN, IN, [0], ("petrol", "cream", "hazard"), windows=[(-3.8, 1.8)])
    text(w.r, "WAIT HERE", w.at(3.9, 6.25, .02), w.n, .28, "petrol", .26)
    w = S_.inner(1, "b", "z", 5.5, -IN + .54, IN, [0], ("petrol", "cream", "hazard"))
    text(w.r, "EXIT VISA", w.at(-3.7, 6.3, .02), w.n, .36, "red", .26)
    w.relief([(rc(2.7, 6.2, .9, 1.2), "wood_d"), (rc(4.2, 6.2, .9, 1.2), "wood_d")], .06)
    w.many([(rc(2.7, 6.2, .7, 1.0), "petrol"), (rc(4.2, 6.2, .7, 1.0), "cream")], .072)
    w.many([(disc(2.7, 6.3, .2, 8), "cream"), (rc(2.7, 5.9, .44, .3), "olive"), (rc(4.2, 6.4, .5, .08), "iron"), (rc(4.2, 6.2, .5, .08), "iron"), (rc(4.2, 6.0, .3, .08), "red")], .084)
    # the wall walk with the big tin zero
    S_.deck(71, ("concrete", "concrete_l", "concrete_w"), clear=(-4, 0, 4))
    flat(top, [(rect(GATE_X - .1, GATE_X + .46, -5.3, 5.3), "steel_d")], 8.026)
    S_.parapet("W", -5.4, 5.4, [(z, 1.3) for z in (-1.7, .6, 2.6, 4.6)], [(-4, 2.4)])
    S_.parapet("W", -H, -7.4, [(-11, 1.3), (-8.9, 1.3)])
    S_.parapet("W", 7.4, H, [(8.9, 1.3), (11, 1.3)])
    S_.parapet("E", -H, H, merl(-H, 2.4, 6, 1.3) + [(6.4, 1.3), (8.6, 1.3), (10.9, 1.3)], [(4, 2.4)])
    for x, z in ((-5.2, -4), (5.2, 4)):     # turning circles below the heavy guns
        flat(top, [(disc(x, z, 1.25, 14), "hazard")], 8.026)
        flat(top, [(disc(x, z, 1.1, 14), "steel_d")], 8.038)
    q = pivot(top, "Roof_Tower")
    x0, x1, zz = 3.2, 6.35, 2.1
    q.location = bev.U(0, 0, -1.3)
    b(q, (x1 - x0, 1.2, 2 * zz), ((x0 + x1) / 2, 8.6, 0), "concrete_l", .06)
    b(q, (x1 - x0 - .3, 1.3, 2 * zz - .3), ((x0 + x1) / 2, 9.8, 0), "glass_d", 0)
    W_, Z_ = Side(q, "x", -1, x0 + .15), Side(q, "z", -1, -zz + .15)
    W_.many([(rc(-.95, 9.8, .8, 1.0), "glow_window"), (rc(.95, 9.8, .8, 1.0), "glow_window")], .012)
    for a in (-1.85, -.5, .5, 1.85):
        W_.box(a, 9.8, .14, 1.3, .14, "petrol", .03)
    for a in (x0 + .25, 4.65, x1 - .25):
        Z_.box(a, 9.8, .14, 1.3, .14, "petrol", .03)
    b(q, (x1 - x0 + .5, .24, 2 * zz + .5), ((x0 + x1) / 2, 10.55, 0), "petrol", .05)
    b(q, (x1 - x0 + .1, .1, 2 * zz + .1), ((x0 + x1) / 2, 10.70, 0), "concrete_d", 0)
    hazard(Side(q, "x", -1, x0), -2.0, 2.0, 8.35, .36, .03)
    tube(q, [(5.8, 10.7, 1.5), (5.8, 12.6, 1.5)], .04, "iron", 5)
    c(q, .1, .16, (5.8, 12.68, 1.5), "glow_red", 6)
    col(top, "Tower", (x1 - x0, 2.7, 2 * zz), ((x0 + x1) / 2, 9.35, -1.3))
    for z in (-1.4, 1.2):           # what holds the zero from behind
        s(q, (1.75, 12.3, 1.3 + z * .8), (4.4, 10.75, z), .11, "iron")
    q = pivot(top, "Roof_Zero", (1.15, 11.2, 0), (0, -32, 0))       # turned to the road and to whoever looks down on it
    ring(q, 0, 0, 0, 2.85, 2.2, .78, .55, "hazard", "petrol_d")
    ring(q, -.03, 0, 0, 2.72, 2.07, .09, .02, "white", "white")
    ring(q, -.03, 0, 0, 2.17, 1.52, .09, .02, "white", "white")
    for i in range(18):
        a = 2 * math.pi * (i + .5) / 18
        b(q, (.12, .17, .17), (-.05, math.sin(a) * 2.45, math.cos(a) * 1.8), "glow_amber", 0)["held"] = True
    b(q, (.8, .5, 1.3), (.25, -2.94, 0), "iron", 0)
    for e in (-1, 1):
        s(q, (.3, -3.1, e * 1.3), (.3, -2.2, e * 1.05), .14, "iron")
    col(top, "Zero", (1.3, 1.2, 2.0), (1.35, 8.6, 0))
    for z, k in ((-9.4, "petrol"), (9.4, "petrol")):        # tired flags
        q = pivot(top, "Roof_Flag_" + ("S" if z < 0 else "N"))
        s(q, (6.1, 8.0, z), (6.1, 12.6, z), .09, "white")
        c(q, .1, .14, (6.1, 12.66, z), "hazard", 6)
        f = Side(q, "z", -1, z - .05)
        f.many([([(6.05, 12.5), (5.3, 12.2), (4.75, 12.3), (4.6, 11.6), (4.9, 11.2), (5.5, 11.35), (6.05, 11.25)], k)], 0)
        f.many([(disc(5.45, 11.8, .3, 10, ry=.38), "white")], .012)
        f.many([(disc(5.45, 11.8, .16, 10, ry=.23), k)], .024)
        col(top, "Pole", (.2, 1.5, .2), (6.1, 8.75, z))
    moss(top, [(-5.6, 9.8, .6), (.8, -10.8, .5)])
    NOTES["Wall_Gatehouse"] = "gate leaf: axis at x = -6.4 (world -29.4), slot x -6.7..-6.1, z -5.25..5.25, up to y = 7.4 behind the front. Wall_Gate goes here turned by yaw 90."


# ---------------------------------------------------------------- scanner: petrol cladding, belt mouth, chillers

def trefoil(sd, a, y, R, t):
    sd.relief([(disc(a, y, R, 14), "hazard")], t + .05, t)
    for i in range(3):
        q = math.pi / 2 + i * 2 * math.pi / 3 + math.pi / 3
        P = [(a + math.cos(q + d) * R * k, y + math.sin(q + d) * R * k) for k, d in ((.24, -.5), (.86, -.5), (.92, 0), (.86, .5), (.24, .5))]
        sd.many([(P, "iron")], t + .063)
    sd.many([(disc(a, y, R * .16, 8), "iron")], t + .063)


@building("Wall_Scanner", (14.6, 11.2, 24), 9000)
def Wall_Scanner(r):
    S_ = Sec(r, 24, ("sky", "white", "petrol"))
    H, mouth = S_.H, (-1.6, 1.6, 0, 2.75)
    S_.end(0, ("petrol", "cream", "hazard"), label="SCAN")
    S_.end(1, ("petrol", "cream", "hazard"), label="SCAN")
    for f in (0, 1):
        holes = [mouth, (-10.9, -7.0, 1.9, 2.6), (7.0, 10.9, 1.9, 2.6)] if f == 0 else [(-11.0, -6.6, 5.3, 6.6), (6.6, 11.0, 5.3, 6.6)]
        sd, _ = S_.wall("W", f, holes)
        y = 4.0 * f
        facade(sd, -H, H, y + (.95 if not f else .1), y + (3.9 if not f else 3.6), 81 + f, holes + [(-5.3, 5.3, y, y + 4)], runs=8)
        for a, e, u, v in holes[1 - f:]:
            pane(sd, (a + e) / 2, u, v, e - a, "petrol", 4, 1, lit=f == 1 and a > 0)
        # ribbed steel around the machine
        P = [(rect(a, e, u, v), "petrol") for a, e, u, v in cells(-5.2, 5.2, y + .02, y + (3.97 if not f else 3.96), [mouth])]
        sd.relief(P, .14)
        R_ = []
        for i in range(21):
            z = -5.0 + i * .5
            for u, v in _gaps(y + .1, y + (3.0 if not f else 3.55), [(0, 3.2)] if abs(z) < 2.1 and not f else []):
                R_.append((rc(z, (u + v) / 2, .14, v - u), "petrol_d" if i % 5 else "steel"))
        sd.relief(R_, .22, .13)
        if f == 0:
            batter(sd, -H, -5.3)
            batter(sd, 5.3, H)
            sd.relief([(rc(e * 1.85, 1.5, .5, 3.0), "hazard") for e in (-1, 1)], .26)
            sd.many([([(e * 1.85 - .25, y_), (e * 1.85 + .25, y_ + .3), (e * 1.85 + .25, y_ + .6), (e * 1.85 - .25, y_ + .3)], "iron") for e in (-1, 1) for y_ in (.2, .9, 1.6, 2.3)], .272)
            sd.relief([(rc(0, 3.4, 4.6, 1.0), "white")], .27)
            text(sd.r, "SMILE", sd.at(0, 3.4, .28), sd.n, .42, "petrol", .3)
            g = pivot(sd.r, "Light_Scan_W")
            Side(g, "x", -1, -HX).many([(rc(0, 2.82, 3.2, .1), "glow_scan")], .285)
            for i in range(10):         # rubber strips in the mouth
                sd.box(-1.44 + .32 * i, 2.42 + .04 * (i % 3), .27, .7, .03, "iron" if i % 2 else "steel_d", -.12)["held"] = True
            skin(sd.r, [([sd.at(1.6, 0, 0), sd.at(1.6, 2.75, 0), sd.at(1.6, 2.75, -T), sd.at(1.6, 0, -T)], "steel_d", (0, 0, -1))])
        else:
            S_.cornice(sd, -H, H, t=.26)
            sd.relief([(rc(0, 4.12, 2 * H, .2), "concrete_l")], .27)
            trefoil(sd, 0, 5.85, 1.15, .24)
            for z in (-3.6, 3.6):
                sd.relief([(rc(z, 5.7, 1.5, 1.7), "steel_d")], .3)
                sd.relief([(rc(z, 5.05 + .3 * i, 1.3, .14), "steel") for i in range(5)], .36, .3)
    # east
    _, In = S_.wall("E", 0, [mouth])
    S_.lining(In, -H + END, H, 0, [mouth], S_.trim)
    skin(In.r, [([(IN, 0, 1.6), (IN, 2.75, 1.6), (HX, 2.75, 1.6), (HX, 0, 1.6)], "steel_d", (0, 0, -1))])
    for i in range(10):
        In.box(-1.44 + .32 * i, 2.42 + .04 * (i % 3), .27, .7, .03, "iron" if i % 2 else "steel_d", -.3)["held"] = True
    holes = [(-10.8, -8.8, 5.3, 6.6), (8.6, 10.6, 5.3, 6.6)]
    _, In1 = S_.wall("E", 1, holes)
    S_.lining(In1, -H + END, H, 4.0, holes, S_.trim)
    for a, e, u, v in holes:
        pane(In1, (a + e) / 2, u, v, e - a, "petrol", 2, 1)
    # the screens of the control room
    L1_ = pivot(In1.r, "Light_Scan_E")
    g = random.Random(4)
    In1.relief([(rc(.8, 5.9, 7.4, 2.7), "petrol_d")], .1)
    lit, off = [], []
    for i in range(5):
        for j in range(2):
            z, y = -2.0 + 1.4 * i, 5.3 + 1.25 * j
            In1.relief([(rc(z, y, 1.26, 1.1), "steel_d")], .2, .1)
            (off if (i, j) in ((1, 1), (4, 0)) else lit).append((z, y))
    In1.many([(rc(z, y, 1.06, .9), "glass_d") for z, y in lit + off], .212)
    Li = Side(L1_, "x", -1, IN)
    Li.many([(rc(z, y, 1.0, .84), "glow_scan") for z, y in lit], .224)
    D_ = []                     # what the machine sees: cases, a bear, a man of bones
    for n, (z, y) in enumerate(lit):
        if n % 4 == 0:
            D_ += [(rc(z, y - .08, .7, .44), "petrol_d"), (rc(z, y + .2, .24, .09), "petrol_d")]
        elif n % 4 == 1:
            D_ += [(disc(z, y + .24, .11, 7), "petrol_d"), (rc(z, y - .08, .05, .5), "petrol_d")] + [(rc(z, y - .14 + .11 * q, .36 - .05 * q, .045), "petrol_d") for q in range(3)]
        elif n % 4 == 2:
            D_ += [(disc(z, y - .12, .22, 8), "petrol_d"), (disc(z, y + .18, .14, 8), "petrol_d"), (disc(z - .13, y + .31, .06, 5), "petrol_d"), (disc(z + .13, y + .31, .06, 5), "petrol_d")]
        else:
            D_ += [(rc(z - .2, y, .2, .6), "petrol_d"), (bar(z, y - .2, z + .35, y + .25, .1), "petrol_d")]
    In1.many(D_, .236)
    # L0: the tunnel with the belt at z = 0, a crossing at x = 0
    zt = 1.7
    for name, d in (("Tunnel_S", -zt - .25), ("Tunnel_N", zt)):
        q = S_.part(0, f"Inner_{name}_0")
        w = Side(q, "z", -1, d)
        door = [(-1.2, 1.2, 0, 2.75)]
        eyes = [(-5.4, -2.4, 1.2, 2.2), (2.4, 5.4, 1.2, 2.2)]
        solid(w, -IN, IN, .005, 3.3, .25, "steel", door + eyes)
        P = [(rect(a, e, u, v), "white" if d < 0 else "petrol") for a, e, u, v in cells(-IN, IN, .03, 3.28, door + eyes)]
        w.many(P, .012)
        w.many([(rc(a, .9, 4.9, .12), "petrol" if d < 0 else "hazard") for a in (-3.95, 3.95)], .024)
        for a, e, u, v in eyes:
            skin(q, [([w.at(i, j, -.12) for i, j in rect(a, e, u, v)], "glass", w.n)])
            frame(w, (a + e) / 2, u, e - a, v - u, "petrol_d", .05, .1)
        frame(w, 0, 0, 2.4, 2.75, "hazard", .07)
        for a, e in ((-IN, -1.2), (1.2, IN)):
            w.col(S_.lv[0], "Wall_Inner", (a + e) / 2, 1.65, e - a, 3.3, .25, -.125)
        # ramps up to the belt
        z0, z1 = (d - 1.3, d + .4) if d < 0 else (d + .25 + 1.3, d - .15)
        fl = S_.part(0, "Floor_0")
        skin(fl, [([(-1.15, .025, z0), (1.15, .025, z0), (1.15, .35, z1), (-1.15, .35, z1)], "steel_d", (0, 1, 0)), ([(-1.15, .025, z0), (-1.15, .35, z1), (-1.15, .02, z1)], "hazard", (-1, 0, 0))]
             + [([(x - .1, .037, z0), (x + .1, .037, z0), (x + .1, .362, z1), (x - .1, .362, z1)], "hazard", (0, 1, 0)) for x in (-1.0, 1.0)])
        ang = math.atan2(.33, abs(z1 - z0))
        bev.box("COL_Ramp_Belt", (2.3, .1, math.hypot(.33, z1 - z0)), (0, .13, (z0 + z1) / 2), m("concrete"), S_.lv[0], bevel=0, rot=(-math.degrees(ang) * (1 if d < 0 else -1), 0, 0))
    q, g = S_.part(0, "Scanner"), S_.part(0, "Light_Scan")
    for x in (-4.6, -1.8, 1.8, 4.6):        # the arches of the machine
        for e in (-1, 1):
            b(q, (.5, 2.95, .15), (x, 1.475, e * 1.61), "steel", 0)
        b(q, (.56, .32, 3.38), (x, 3.02, 0), "petrol", 0)
        L_ = Side(g, "x", -1, x - .25)
        L_.many([(rc(e * 1.61, 1.5, .07, 2.6), "glow_scan") for e in (-1, 1)], .012)
        Side(g, "x", -1, x - .28).many([(rc(0, 2.98, 3.0, .1), "glow_scan")], .012)
        skin(g, [([(x - .1, .5, 1.535 - .012), (x + .1, .5, 1.523), (x + .1, 2.8, 1.523), (x - .1, 2.8, 1.523)], "glow_scan", (0, 0, -1))])
    S_.floor(0, chequer(-IN, IN, -H, -zt, ("white", "sky"), 1.2) + [(rect(-HX, HX, -zt, zt), "asphalt")] + chequer(-IN, IN, zt, H, ("white", "sky"), 1.2))
    S_.floor(1, paving(-IN, IN, -H, -4.6, 15, ("sky", "white", "sky"), 1.2) + paving(-IN, IN, -4.6, 6.0, 16, ("petrol", "petrol_d", "petrol"), 1.2) + paving(-IN, IN, 6.0, H, 17, ("concrete_w", "concrete", "concrete_l"), 1.4))
    S_.inner(1, "a", "z", -4.6, -IN, IN, [0], windows=[(-4.0, 2.4), (4.0, 2.4)])
    w = S_.inner(1, "b", "z", 6.0, -IN, IN, [0])
    text(w.r, "NOTHING TO", w.at(-3.8, 6.55, .02), w.n, .27, "petrol", .26)
    text(w.r, "HIDE", w.at(-3.8, 5.85, .02), w.n, .27, "red", .26)
    # the wall walk: guns, lamps, three chillers and two stacks
    p = S_.lv[2]
    S_.deck(91, ("concrete_w", "concrete", "steel"), clear=(-4,))
    S_.parapet("W", -H, H, [(z, .9) for z in (-11.2, -8.8, -7.0, -1.8, 0, 1.8, 4, 6.2, 8.4, 10.6)], [(-4, 2.4)], cope="petrol")
    S_.parapet("E", -H, H, [(z, .9) for z in (-11, -8.6, -6.2, -3.8, -1.4, 1, 3.4, 8.6, 11)], [(6, 2.4)], cope="petrol")
    for x, z in ((-6, -4), (6, 6)):
        k0, k1 = (x - .45, x + 1.1) if x < 0 else (x - 1.1, x + .45)
        flat(p, [(rect(k0, k1, z - 1.1, z + 1.1), "hazard")], 8.026)
        flat(p, [(rect(k0 + .15, k1 - .15, z - .95, z + .95), "steel_d")], 8.038)
    for x in (-4, 4):
        flat(p, [(disc(x, -10, 1.0, 12), "hazard")], 8.026)
        flat(p, [(disc(x, -10, .86, 12), "steel_d")], 8.038)
    q = S_.part(2, "Roof_Chillers")
    for i, z in enumerate((-6.9, -3.7, -.5)):
        b(q, (1.9, 1.3, 2.5), (5.3, 8.8, z), "steel", .06)
        W_ = Side(q, "x", -1, 4.35)
        W_.relief([(rc(z, 8.45 + .22 * j, 2.1, .1), "petrol_d") for j in range(4)], .03)
        c(q, .82, .22, (5.3, 9.54, z), "petrol", 12)
        flat(q, [(disc(5.3, z, .66, 12), "iron")], 9.664)
        flat(q, [(bar(5.3, z, 5.3 + math.cos(a) * .6, z + math.sin(a) * .6, .2), "steel") for a in [i + 2 * math.pi * k / 4 for k in range(4)]], 9.676)
        for e in (-1, 1):
            b(q, (1.7, .16, .16), (5.3, 8.08, z + e * .95), "iron", 0)
        col(p, "Chiller", (1.9, 1.6, 2.5), (5.3, 8.8, z))
    for z in (1.9, 2.9):
        c(q, .3, 2.6 if z < 2 else 3.0, (5.7, 9.3 if z < 2 else 9.5, z), "white", 8)
        c(q, .32, .3, (5.7, 10.0, z), "red", 8)
        c(q, .32, .3, (5.7, 9.2, z), "red", 8)
        c(q, .42, .14, (5.7, 10.66 if z < 2 else 11.06, z), "iron", 8, r2=.32)
        col(p, "Stack", (.7, 2.0, .7), (5.7, 9.0, z))
    tube(q, [(5.7, 8.3, 2.0), (4.9, 8.3, 2.0), (4.9, 8.3, .6)], .1, "rust", 6)
    moss(p, [(-5.7, 9.4, .6), (.8, 10.8, .5), (.6, -.6, .4)])


# ---------------------------------------------------------------- cells: small windows, bars, razor wire, the cage on the roof

@building("Wall_Cells", (14.6, 10.8, 24), 9000)
def Wall_Cells(r):
    S_ = Sec(r, 24, ("mint_d", "concrete_l", "white"))
    H, door = S_.H, (-1.2, 1.2, 0, 2.7)
    S_.end(0, ("sky", "white", "petrol"), label="CELLS")
    S_.end(1, ("concrete_w", "concrete_l", "petrol"), label="CELLS")
    cols_ = (-10.4, -7.7, -5.0, -2.5, 2.5, 5.0, 7.7, 10.4)
    for f in (0, 1):
        y = 4.0 * f
        wins = [(z, y + 2.1, y + 2.8, .7) for z in cols_]
        holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in wins]
        sd, _ = S_.wall("W", f, holes + ([door] if f == 0 else []), key="concrete_w")
        facade(sd, -H, H, y + (.95 if not f else .1), y + (3.9 if not f else 3.6), 101 + f, [(q[0] - .1, q[1] + .1, q[2] - .15, q[3] + .15) for q in holes] + ([(-1.8, 4.2, 0, 3.6)] if not f else [(-4.1, 4.1, 4.1, 5.5)]), joint=2.6, runs=10)
        for i, (a, u, v, w) in enumerate(wins):
            pane(sd, a, u, v, w, "concrete_d", 1, 1, lit=(f, i) == (1, 6), bars_=True, deep=.32)
        if f == 0:
            batter(sd, -H, H, [(-1.7, 1.7)])
            frame(sd, 0, 0, 2.4, 2.7, "petrol", .16, .34)
            sd.relief([(rc(0, 3.3, 3.4, .16), "iron")], .5)
            lamp(Side(sd.r, "x", -1, -HX - .15), 0, 2.9, "glow_red")
            g = pivot(sd.r, "Gate_W")       # the barred leaf leans open against the wall
            bars(g, sd, 1.75, 4.05, .1, 2.6, "petrol", .3, .2)
            flat(sd.r, [(rect(-HX, -IN, -1.2, 1.2), "steel_d")], .03)
            for z in (-9.0, -8.2, 6.4):     # somebody counted the days
                sd.many([(rc(z + .13 * i, 1.6, .05, .5), "iron") for i in range(4)] + [(bar(z - .12, 1.42, z + .5, 1.78, .05), "iron")], .05)
        else:
            S_.cornice(sd, -H, H)
            sd.relief([(rc(0, 4.12, 2 * H, .2), "concrete_l")], .1)
            text(sd.r, "SILENCE", sd.at(0, 4.95, .036), sd.n, .5, "petrol", .28)
    dE = (-1.2, 1.2, 0, 2.7)
    small = [(z - .35, z + .35, 2.1, 2.8) for z in (-9.3, -5.2)]
    _, In = S_.wall("E", 0, [dE] + small)
    S_.lining(In, -H + END, H, 0, [dE] + small, S_.trim)
    frame(In, 0, 0, 2.4, 2.7, "hazard", .08)
    g = pivot(In.r, "Gate_E")
    bars(g, In, -4.1, -1.85, .1, 2.6, "petrol", .3, .2)
    for o in g.children:
        o["held"] = True
    flat(In.r, [(rect(IN, HX, -1.2, 1.2), "steel_d")], .03)
    high = [(z - .35, z + .35, 6.1, 6.8) for z in (-1.4, 1.0, 11.0)]
    _, In1 = S_.wall("E", 1, high)
    S_.lining(In1, -H + END, H, 4.0, high, S_.trim)
    for sd_, hs in ((In, small), (In1, high)):
        for a, e, u, v in hs:
            pane(sd_, (a + e) / 2, u, v, e - a, "concrete_d", 1, 1, bars_=True, deep=.32)
    # L0: the passage through the wall, four cells in the south, two in the north, the stair in the north-east
    S_.floor(0, paving(-IN, IN, -1.5, 1.5, 21, ("concrete_w", "concrete", "concrete_w"), 1.5) + paving(-IN, IN, -H, -1.5, 22, ("mint", "concrete_l", "mint"), 1.3) + paving(-IN, IN, 1.5, H, 23, ("mint", "concrete_l", "mint"), 1.3))
    flat(S_.part(0, "Floor_0"), [(rect(-6.4 + 1.3 * i, -5.6 + 1.3 * i, z - .07, z + .07), "hazard") for i in range(10) for z in (-1.35, 1.35)], .032)
    hw = 1.5
    zc = [(-H + END, -6.7), (-6.5, -hw)]
    n = 1
    for side, x in (("a", -1.5), ("b", 1.5)):
        S_.grid(0, "Bars_" + side, "x", x, -H + END, -hw, [-7.75, -2.6], leaf=n)
        n += 2
    S_.grid(0, "Bars_c", "x", -1.5, hw, H, [6.4, 11.0], leaf=n)
    for nm, x0, x1 in (("d", -IN, -hw), ("e", hw, IN)):
        S_.grid(0, "Bars_" + nm, "z", -hw, x0 + (.12 if x0 > 0 else 0), x1 - (.12 if x1 < 0 else 0))
    S_.grid(0, "Bars_f", "z", hw, -IN, -hw - .12)
    dado = ("mint_d", "concrete_l", "white")
    S_.inner(0, "g", "z", -6.6, -IN, -hw - .08, trim=dado, h=2.9)
    S_.inner(0, "h", "z", -6.6, hw + .08, IN, trim=dado, h=2.9)
    S_.inner(0, "i", "z", 6.9, -IN, -hw - .08, trim=dado, h=2.9)
    hole = stair(S_, 0, "n", 4.4, 3.2, tread="steel", side="steel_d", steel=True)
    # L1: four cells in the west, the guards' side with both stairs in the east
    S_.floor(1, [q for a, e, u, v in around(-IN, IN, -H, H, hole) for q in paving(a, e, u, v, 25, ("concrete", "concrete_w", "mint"), 1.4)], hole)
    guard(S_.part(1, "Guard_1"), S_.lv[1], [(6.4, 3.15), (4.35, 3.15), (4.35, 9.6)], 4.0)
    S_.grid(1, "Bars_a", "x", -1.9, -H + END, H, [-6.9, -1.0, 5.0, 11.0], leaf=7)
    for i, z in enumerate((-6.1, -.0, 6.05)):
        S_.inner(1, "cdef"[i], "z", z, -IN, -1.98, trim=("concrete_w", "concrete_l", "petrol"), h=2.9)
    roofed = stair(S_, 1, "n", 4.4, -9.5, tread="steel", side="steel_d", steel=True)
    # the wall walk below the ribs of the exercise cage
    p = S_.lv[2]
    S_.deck(111, ("concrete_w", "concrete", "concrete_d"), roofed, cracks=False)
    guard(S_.part(2, "Roof_Guard"), p, [(6.4, -9.55), (4.35, -9.55), (4.35, -3.1)], 8.0)
    S_.parapet("W", -H, H, h=.9, key="concrete_w")
    S_.parapet("E", -H, H, h=.9, key="concrete_w")
    q = S_.part(2, "Roof_Wire")
    for x in (-6.75, 6.75):
        wire(q, x, -H + .1, H - .1, 8.98, .3, "steel", .38 if x < 0 else .85)
        for i in range(7):
            s(q, (x, 8.9, -10.8 + 3.6 * i), (x + math.copysign(.18, x), 9.75, -10.8 + 3.6 * i), .06, "iron")
    q = S_.part(2, "Roof_Cage")
    cx, rx, ry, N_ = -1.0, 4.5, 2.75, 7
    A = [(cx - math.cos(math.pi * i / N_) * rx, 8.0 + math.sin(math.pi * i / N_) ** .7 * ry) for i in range(N_ + 1)]
    for i in range(6):
        z = -10.5 + 4.2 * i
        for (x0, y0), (x1, y1) in zip(A, A[1:]):
            s(q, (x0, y0, z), (x1, y1, z), .1, "petrol")
        for x in (A[0][0], A[-1][0]):
            b(q, (.4, .1, .4), (x, 8.05, z), "iron", 0)
            col(p, "Cage", (.2, 1.5, .2), (x, 8.75, z))
    for x, y in A[1:-1]:
        s(q, (x, y, -10.5), (x, y, 10.5), .055, "petrol_d")
    flat(p, [(rect(x - .06, x + .06, -8, 8), "white") for x in (-4.2, 2.6)] + [(rect(-4.14, 2.54, z - .06, z + .06), "white") for z in (-7.94, 0, 7.94)], 8.024)      # they played football here
    flat(p, [([(-.8 + math.cos(a) * q_, math.sin(a) * q_) for a, q_ in ((t, 1.2), (t + .52, 1.2), (t + .52, 1.08), (t, 1.08))], "white") for t in [i * math.pi / 6 for i in range(12)]], 8.036)
    moss(p, [(-5.8, 5.2, .6), (5.6, 8.4, .7), (-5.7, -9.0, .5)])


# ---------------------------------------------------------------- signals: portholes, cables, the mast

def arc(a, y, R, w, t0, t1, n=8):
    P = [(a + math.cos(t0 + (t1 - t0) * i / n) * R, y + math.sin(t0 + (t1 - t0) * i / n) * R) for i in range(n + 1)]
    Q = [(a + math.cos(t0 + (t1 - t0) * i / n) * (R - w), y + math.sin(t0 + (t1 - t0) * i / n) * (R - w)) for i in range(n + 1)]
    return [[P[i], P[i + 1], Q[i + 1], Q[i]] for i in range(n)]


def dish(p, at, R, yaw, key="white"):
    """Radio dish that looks south-west and up."""
    g = pivot(p, "Dish", at, (-40, yaw, 0))
    k_ = rev(g, [(.32, R * .98), (.12, R * .66), (0, R * .2), (-.08, R * .2), (.03, R * .7), (.26, R)], (0, 0, 0), key, 14, closed=True, rot=(90, 0, 0))
    k_["held"] = True
    for a in range(3):
        t = a * 2.094 + .5
        s(g, (math.cos(t) * R * .9, math.sin(t) * R * .9, .3), (0, 0, R * .85), .05, "iron")["held"] = True
    b(g, (.2, .2, .24), (0, 0, R * .85), "red", 0)["held"] = True
    return g


@building("Wall_Signals", (14.5, 15.0, 20), 9000)
def Wall_Signals(r):
    S_ = Sec(r, 20, ("petrol", "cream", "coral"))
    H = S_.H
    S_.end(0, ("mint_d", "concrete_l", "white"), label="SIGNALS")
    S_.end(1, ("mint_d", "concrete_l", "white"), label="SIGNALS")
    for f in (0, 1):
        y = 4.0 * f
        sd, _ = S_.wall("W", f)
        ports = [(z, 5.9) for z in (-8.2, -5.6, -3.0, -.4)] if f else [(-8.2, 2.1), (-5.6, 2.1)]
        keep = [(z - .8, z + .8, v - .8, v + .8) for z, v in ports] + ([(2.0, 9.4, 4.2, 7.6)] if f else [(-4.8, .6, 1.4, 2.8)])
        facade(sd, -H, H, y + (.95 if not f else .1), y + (3.9 if not f else 3.6), 121 + f, keep, joint=5, runs=7)
        for i, (z, v) in enumerate(ports):
            sd.relief([(disc(z, v, .72, 12), "petrol")], .1)
            sd.many([(disc(z, v, .54, 12), "glow_window" if (i + f) % 3 == 0 else "glass_d")], .112)
            sd.many([([(z - .3, v - .36), (z - .12, v - .48), (z + .3, v + .36), (z + .12, v + .44)], "glass")], .124) if (i + f) % 3 else None
            sd.many([(rc(z + math.cos(q * math.pi / 3) * .63, v + math.sin(q * math.pi / 3) * .63, .08, .08), "steel") for q in range(6)], .112)
        if f == 0:
            batter(sd, -H, H)
            text(sd.r, "WE LISTEN", sd.at(-2.15, 2.1, .036), sd.n, .42, "petrol", .3)
            poster(sd, 8.6, 2.1, 1, .04)
            poster(sd, 7.2, 2.05, 3, -.05)
            lamp(sd, 5.6, 2.6)
        else:
            S_.cornice(sd, -H, H)
            sd.relief([(rc(0, 4.12, 2 * H, .2), "concrete_l")], .1)
            for i, k in enumerate(("coral", "petrol", "hazard", "petrol")):     # painted radio waves
                sd.many([(q, k) for q in arc(5.7, 4.5, 2.95 - .6 * i, .3, .08, math.pi - .08)], .05)
            sd.relief([(disc(5.7, 4.72, .28, 10), "white")], .1)
        # conduits climb the wall to the mast
        for i, k in enumerate(("steel", "rust", "steel_d")):
            z = .75 + .3 * i
            tube(sd.r, [sd.at(z, 0 if not f else 4.0, .2), sd.at(z, 3.98 if not f else 7.99, .2)], .09, k, 6)
        sd.box(1.05, y + (3.3 if not f else 1.0), 1.0, .14, .3, "iron", .135)
    p = S_.lv[2]
    for i, k in enumerate(("steel", "rust", "steel_d")):
        z = .75 + .3 * i
        tube(p, [(-HX - .2, 8.0, z), (-HX - .2, 8.95 + .1 * i, z), (-6.2, 8.95 + .1 * i, z), (-6.2, 8.07, z), (3.4, 8.07, z + 2.4)], .07, k, 5)
    # east and north
    holes = [(z - .5, z + .5, 5.4, 6.4) for z in (-7.5, 7.2)]
    _, In = S_.wall("E", 0)
    _, In1 = S_.wall("E", 1, holes)
    S_.lining(In, -H + END, H - T, 0, [], S_.trim)
    S_.lining(In1, -H + END, H - T, 4.0, holes, ("petrol", "mint", "white"))
    for a, e, u, v in holes:
        pane(In1, (a + e) / 2, u, v, e - a, "white", 1, 1)
    for f, i_ in ((0, In), (1, In1)):       # cable trays
        for j, y in enumerate((3.35, 2.95)):
            i_.box(0, 4 * f + y, 19.2, .07, .34, "steel_d", .17)
            for q, k in enumerate((("coral", "hazard", "petrol"), ("white", "mint", "rust"))[j]):
                s(i_.r, i_.at(-9.5, 4 * f + y + .065, .08 + .1 * q), i_.at(9.4, 4 * f + y + .065, .08 + .1 * q), .08, k)
        _, N_ = S_.wall("N", f)
        S_.lining(N_, -IN, IN, 4.0 * f, [], S_.trim if not f else ("petrol", "mint", "white"))
        # a map of the line with little lamps
        if f:
            N_.relief([(rc(-1.6, 6.1, 5.4, 2.0), "petrol_d")], .08)
            N_.many([(rc(-1.6 + d, 6.1, .06, 1.7), "sky") for d in (-1.8, -.9, 0, .9, 1.8)] + [(bar(-4.0, 5.6, -1.4, 6.5, .1), "white"), (bar(-1.4, 6.5, .9, 5.9, .1), "white")], .092)
            N_.many([(rc(x, y, .16, .16), k) for x, y, k in ((-3.9, 5.63, "glow_green"), (-2.6, 6.08, "glow_red"), (-1.4, 6.5, "glow_red"), (-.2, 6.19, "glow_amber"), (.85, 5.92, "glow_red"))], .106)
        else:
            N_.relief([(rc(x, 1.75, 1.5, 2.6), "steel") for x in (-4.6, -2.9, -1.2)], .12)
            N_.many([(rc(x - .5 + .33 * i, .9 + .42 * j, .22, .18), ("coral", "hazard", "petrol_d", "white")[(i * 3 + j * 2) % 4]) for x in (-4.6, -2.9, -1.2) for i in range(4) for j in range(5)], .132)
            text(N_.r, "HELLO", N_.at(3.6, 2.2, .02), N_.n, .42, "red", .26)
    S_.floor(0, paving(-IN, IN, -H, H, 31, ("concrete_w", "concrete", "concrete_l"), 1.4))
    flat(S_.part(0, "Floor_0"), [(rect(3.9, 4.0, -9.4, 9.4), "hazard"), (rect(5.0, 5.9, -9.4, 9.4), "steel_d")], .032)
    S_.floor(1, planks(-IN, IN, -H, 2.4, 33, ("wood", "wood_d"), .6) + chequer(-IN, IN, 2.4, H, ("mint", "petrol"), 1.2))
    S_.inner(0, "a", "z", 1.6, -IN, 2.6, [-1.2], S_.trim, windows=[(-4.6, 2.0)])
    S_.inner(1, "a", "z", 2.4, -IN, IN, [2.2], ("petrol", "mint", "white"), windows=[(-3.0, 3.0)])
    # the wall walk ends here: mast, dishes, and the bay where the escape rope starts
    S_.deck(131, ("concrete", "concrete_w", "concrete_l"), z1=H - T)
    S_.parapet("W", -H, H, [(z, 1.6) for z in (-8.8, -5.4, -2.0, 3.4, 6.4, 9.0)], (), h=.78)
    S_.parapet("E", -H, H, [(z, 1.6) for z in (-9.0, -3.4, 0, 3.4, 6.8)], [(-6, 2.6)], h=.78)
    S_.parapet("N", -HX + T, HX - T, h=1.0)
    N_ = Side(p, "z", -1, H - T)
    hazard(N_, -5.5, 5.5, 8.52, .5)
    flat(p, [(rect(4.0, 6.5, -7.3, -4.7), "hazard")], 8.026)
    flat(p, [(rect(4.15, 6.5, -7.15, -4.85), "wood_d")], 8.038)
    q = S_.part(2, "Roof_Mast")
    x, z, y1 = 4.6, 4.6, 14.4
    hw = lambda y: .85 - .65 * (y - 8.2) / (y1 - 8.2)
    b(q, (2.3, .24, 2.3), (x, 8.12, z), "concrete_d", .04)
    lev = [8.2, 9.6, 10.9, 12.1, 13.2, y1]
    for i, (u, v) in enumerate(zip(lev, lev[1:])):
        k = "red" if i % 2 == 0 else "white"
        for ex, ez in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            s(q, (x + ex * hw(u), u, z + ez * hw(u)), (x + ex * hw(v), v, z + ez * hw(v)), .11, k)
        for (ax, az), (bx_, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            s(q, (x + ax * hw(u), u, z + az * hw(u)), (x + bx_ * hw(v), v, z + bz * hw(v)), .055, k)
            s(q, (x + ax * hw(v), v, z + az * hw(v)), (x + bx_ * hw(v), v, z + bz * hw(v)), .055, k)
    c(q, .05, .5, (x, y1 + .2, z), "iron", 5)["held"] = True
    c(q, .13, .22, (x, y1 + .5, z), "glow_red", 6)["held"] = True
    for y, e in ((12.1, 1), (10.9, -1)):        # drums on the mast
        c(q, .46, .34, (x - hw(y) - .22, y, z + .1 * e), "white", 12, "x")
        Side(q, "x", -1, x - hw(y) - .39).many([(disc(z + .1 * e, y, .3, 10), "petrol")], .012)
    for px, pz in ((-6.2, 9.4), (-6.2, 2.4), (6.3, -2.2)):
        s(q, (x, 13.2, z), (px, 8.75, pz), .035, "iron")
    col(p, "Mast", (2.1, 2.4, 2.1), (x, 9.2, z))
    q = S_.part(2, "Roof_Dishes")
    for xx, zz, R, yaw in ((5.2, -.2, 1.15, 215), (3.0, 8.0, .8, 240)):
        b(q, (.9, .16, .9), (xx, 8.08, zz), "iron", 0)
        c(q, .14, 1.3, (xx, 8.75, zz), "petrol", 8)
        dish(q, (xx - .12, 9.62 if R > 1 else 9.45, zz - .1), R, yaw)
        col(p, "Dish", (.9, 1.8, .9), (xx, 8.9, zz))
    moss(p, [(-5.6, -8.6, .6), (-5.7, 7.6, .7), (.6, 8.8, .5)])


# ---------------------------------------------------------------- the ends of the wall, its eastern foot, the gate

@building("Wall_End", (14.6, 9.6, 16), 3000)
def Wall_End(r):
    """Runs on behind the edge of the map, closed."""
    H = 8.0
    b(r, (13.98, 8.0, 16), (0, 4.0, 0), "concrete", 0)
    sd = Side(r, "x", -1, -6.99)
    facade(sd, -H, H, .95, 7.6, 141, runs=9)
    batter(sd, -H, H)
    sd.relief([(rc(0, 7.78, 16, .34), "petrol")], .16)
    sd.many([(q, "petrol") for q in arc(0, 4.4, 2.4, .7, 0, 2 * math.pi, 16)], .05)      # a faded zero
    mend(sd, 1.9, 5.2, 1.9, 1.5, 6)
    spall(sd, -5.6, 2.4, 1.4, 1.1, 8)
    flat(r, paving(-6.5, 6.5, -H, H, 5, ("concrete", "concrete_w", "concrete_l"), 2.0), 8.012)
    for sg in (-1, 1):
        s_ = Side(r, "x", sg, sg * 6.99)
        solid(s_, -H, H, 8.0, 8.62, T, "concrete")
        s_.box(0, 8.66, 16, .09, T + .12, "concrete_l", -T / 2)
        for z in (-6.4, -3.2, 0, 3.2, 6.4):
            s_.box(z, 8.88, 1.5, .4, T + .02, "concrete", -T / 2, bevel=.05)
    wire(r, -6.74, -7.9, 7.9, 9.02, .26)
    moss(r, [(-5.0, 5.0, 1.0), (-3.5, -4.2, 1.3), (1.5, 1.5, 1.6), (4.4, -5.4, 1.1), (3.6, 6.0, .9)], 8.024)
    moss(r, [(-3.2, -4.0, .7), (1.8, 1.2, .8)], 8.036, "grass_l", 4)
    for x, z in ((1.5, 1.6), (-3.4, -4.1)):         # a young birch, it has time
        s(r, (x, 8.0, z), (x + .1, 9.0, z), .07, "white")
        bev.blob("p", (.42, .5, .42), (x + .1, 9.1, z), ms("grass_d grass grass_l"), r, seed=3, subdiv=1)
    col(r, "Wall", (14, 9.0, 16), (0, 4.5, 0))


@building("Wall_Apron_8", (6.0, 1.6, 8.0), 1500)
def Wall_Apron_8(r):
    g = random.Random(2)
    for x, off in ((-2.3, 0), (1.9, 1)):            # dragon's teeth
        for i in range(4 - off):
            z = -3.0 + 2.0 * i + off
            h = g.uniform(1.0, 1.2)
            b(r, (1.15, .2, 1.15), (x, .1, z), "concrete_d", 0)
            b(r, (1.0, h, 1.0), (x, .19 + h / 2, z), "concrete_l" if i % 2 else "concrete", .04, taper=.42)
    for z in (-3.6, -1.2, 1.2, 3.6):                # posts with leaning arms
        s(r, (-.2, 0, z), (-.2, 1.3, z), .1, "iron")
        s(r, (-.2, 1.25, z), (.2, 1.58, z), .07, "iron")
    for x, y in ((-.2, .4), (-.2, .8), (-.2, 1.2), (.18, 1.55)):
        s(r, (x, y, -4.0), (x, y, 4.0), .03, "steel")["held"] = True
    wire(r, .45, -4.0, 4.0, .02, .38)
    wire(r, -.95, -4.0, 4.0, .02, .3, "rust")
    b(r, (.05, .5, .62), (-.24, .95, 2.35), "hazard", 0)
    Side(r, "x", -1, -.265).many([([(2.12, .78), (2.58, .78), (2.35, 1.12)], "iron")], .012)
    flat(r, [([(x + math.cos(i * 1.05) * R * g.uniform(.7, 1.1), z + math.sin(i * 1.05) * R * g.uniform(.7, 1.1)) for i in range(6)], k) for x, z, R, k in
             ((-2.35, -3.3, .5, "soil"), (2.35, 2.9, .6, "soil"), (.6, 2.6, .7, "soil"), (2.4, -2.8, .55, "mud"), (-1.0, .4, .7, "mud"))], .02)
    for x, z in ((-2.75, -2.0), (2.7, .1), (-1.4, 3.6), (1.0, -3.5), (2.6, 3.7)):       # grass between them
        for i in range(5):
            a = g.uniform(0, 6.28)
            skin(r, [([(x - .07, 0, z), (x + .07, 0, z), (x + math.cos(a) * .22, g.uniform(.3, .55), z + math.sin(a) * .2)], ("grass", "grass_l", "grass_d")[i % 3], (-.7, 0, -.7))])
    bev.blob("p", (.09, .07, .09), (2.72, .5, .02), [m("poppy")], r, seed=1, subdiv=1)["held"] = True
    flat(r, [(rect(2.93, 3.0, -.5, .5), "soil"), (rect(-3.0, -2.93, -.5, .5), "soil")], .02)
    col(r, "Block", (5.6, 1.6, 8.0), (0, .8, 0))


@building("Wall_Gate", (10.4, 3.7, .6), 1500)
def Wall_Gate(r):
    """Front -z. The pivot sits at the upper edge (y = 3.7): slide it up, or scale it in y like a shutter."""
    g = pivot(r, "Anim_Gate", (0, 3.7, 0))
    o = pivot(g, "Leaf", (0, -3.7, 0))
    o["pivot"] = None
    del o["pivot"]
    b(o, (10.4, 3.46, .3), (0, 1.97, .05), "petrol", 0)
    sd = Side(o, "z", -1, -.1)
    for x in (-5.1, -3.5, -1.75, 1.75, 3.5, 5.1):
        sd.box(x, 1.97, .24, 3.44, .16, "steel", .06)
    sd.box(0, 3.58, 10.4, .24, .2, "steel", .1)
    sd.box(0, 2.0, 10.36, .18, .12, "steel_d", .04)
    hazard(sd, -5.2, 5.2, .55, .6, .16, .7)
    sd.relief([(disc(0, 2.1, 1.32, 20), "hazard")], .16)                   # the zero again
    sd.many([(disc(0, 2.1, 1.12, 20), "petrol_d")], .172)
    sd.many([(q, "white") for q in arc(0, 2.1, .92, .3, 0, 2 * math.pi, 18)], .184)
    for x in (-4.3, -2.6, 2.6, 4.3):
        sd.many([(rc(x + e * .55, y, .1, .1), "steel_l") for e in (-1, 1) for y in (1.1, 1.65, 2.35, 3.2)], .012)
        sd.many([([(x - .2, 3.4), (x + .25, 3.4), (x + .1, 2.5), (x - .05, 2.2)], "rust")], .024)
    for i in range(26):                     # teeth
        x = -5.0 + .4 * i
        b(o, (.2, .25, .3), (x, .125, .05), "iron", 0, taper=1.0)
    back = Side(o, "z", 1, .2)
    for x in (-3.5, 0, 3.5):
        back.box(x, 1.97, .3, 3.4, .1, "steel_d", .05)
    col(g, "Gate", (10.4, 3.7, .5), (0, -1.85, 0))


# ---------------------------------------------------------------- lights and guns: they point to +z at yaw 0

@building("Wall_Searchlight", (1.6, 2.4, 1.6), 900)
def Wall_Searchlight(r):
    b(r, (1.6, .16, 1.6), (0, .08, 0), "iron", 0)
    c(r, .5, .3, (0, .3, 0), "hazard", 12)
    c(r, .2, .6, (0, .7, 0), "steel_d", 8)
    for a in range(4):
        t = math.pi / 4 + a * math.pi / 2
        s(r, (math.cos(t) * .78, .16, math.sin(t) * .78), (math.cos(t) * .16, .95, math.sin(t) * .16), .08, "petrol")
        c(r, .08, .06, (math.cos(t) * .78, .19, math.sin(t) * .78), "steel", 6)
    col(r, "Base", (1.3, 1.9, 1.3), (0, .95, 0))
    h = pivot(r, "Anim_Head", (0, 1.9, 0))
    c(h, .3, .12, (0, -.92, 0), "steel", 10)
    for e in (-1, 1):
        s(h, (0, -.86, 0), (e * .62, -.62, 0), .12, "petrol")
        b(h, (.1, .84, .2), (e * .64, -.24, 0), "petrol", 0)
        c(h, .1, .16, (e * .64, 0, 0), "hazard", 8, "x")
    rev(h, [(-.52, .0), (-.52, .2), (-.36, .42), (.3, .5), (.42, .5), (.42, .42), (.3, .42)], (0, 0, 0), "steel", 14, rot=(90, 0, 0))
    hoop(h, .485, .05, (0, 0, .42), "hazard", 14, 4, "z")
    for i in (-1, 0, 1):
        b(h, (.5, .06, .1), (0, .43, i * .2 - .1), "steel_d", 0)
    for x in (-.22, 0, .22):
        s(h, (x, -.4, .46), (x, .4, .46), .035, "iron")
    g = pivot(h, "Light_Lamp", (0, 0, .36))
    c(g, .43, .04, (0, 0, 0), "glow_beam", 14, "z")


def shield(p, x0, x1, y0, y1, z, key="petrol"):
    """Armour plate that looks to +z and leans back at its sides."""
    v = [(x0, y0, z - .16), (x0 * .55, y0, z), (x1 * .55, y0, z), (x1, y0, z - .16), (x1, y1 - .12, z - .16), (x1 * .55, y1, z), (x0 * .55, y1, z), (x0, y1 - .12, z - .16)]
    w = [(x, y, q - .06) for x, y, q in v]
    f = [[0, 1, 6, 7], [1, 2, 5, 6], [2, 3, 4, 5]]
    F = f + [[i + 8 for i in reversed(q)] for q in f] + [[i, (i + 1) % 8, (i + 1) % 8 + 8, i + 8] for i in range(8)]
    return mesh(p, v + w, F, key)


@building("Wall_Turret", (1.6, 1.6, 2.4), 1100, centre=False)
def Wall_Turret(r):
    """Wakes up in an alarm. No seat, one red eye."""
    c(r, .8, .14, (0, .07, 0), "iron", 12)
    c(r, .6, .3, (0, .28, 0), "hazard", 12, r2=.46)
    c(r, .3, .4, (0, .58, 0), "steel_d", 10)
    col(r, "Base", (1.3, 1.5, 1.3), (0, .75, 0))
    y = pivot(r, "Anim_Yaw", (0, .78, 0))
    c(y, .46, .12, (0, .03, 0), "steel", 12)
    for e in (-1, 1):
        prism(y, [(-.42, .08), (.32, .08), (.22, .62), (-.2, .62)], .07, (e * .46, 0, 0), "petrol")
        b(y, (.26, .42, .62), (e * .67, .3, -.12), "olive", 0)
        b(y, (.27, .08, .5), (e * .67, .54, -.12), "hazard", 0)
    p = pivot(y, "Anim_Pitch", (0, .42, 0))
    b(p, (.66, .42, 1.0), (0, .06, -.1), "petrol", .05, taper=.8)
    b(p, (.4, .1, .5), (0, .32, -.2), "steel_d", 0)
    for e in (-1, 1):
        c(p, .075, 1.2, (e * .17, .04, .84), "iron", 8, "z")
        c(p, .105, .22, (e * .17, .04, 1.36), "steel_d", 8, "z")
        c(p, .11, .4, (e * .17, .04, .58), "steel", 8, "z")
    b(p, (.3, .2, .14), (0, .3, .32), "iron", 0)
    g = pivot(p, "Light_Eye", (0, .3, .39))
    c(g, .07, .05, (0, 0, 0), "glow_red", 8, "z")
    b(p, (.4, .3, .32), (0, .04, -.72), "iron", 0)
    point(p, "Muzzle", (0, .04, 1.5))


@building("Wall_Gun", (1.6, 1.6, 2.4), 1300, centre=False)
def Wall_Gun(r):
    """The heavy gun to sit behind: two barrels, a shield, a tractor seat."""
    for a in range(3):
        t = math.pi / 2 + a * 2 * math.pi / 3
        s(r, (0, .3, 0), (math.cos(t) * .76, .06, math.sin(t) * .76), .14, "iron")
        c(r, .15, .08, (math.cos(t) * .72, .04, math.sin(t) * .72), "steel", 8)
    c(r, .16, .5, (0, .45, 0), "steel_d", 10)
    col(r, "Base", (1.0, 1.0, 1.0), (0, .5, 0))
    y = pivot(r, "Anim_Yaw", (0, .72, 0))
    c(y, .3, .12, (0, 0, 0), "hazard", 12)
    for e in (-1, 1):
        b(y, (.1, .5, .3), (e * .3, .27, 0), "petrol", 0)
    s(y, (0, -.02, -.1), (0, -.22, -.78), .1, "petrol")             # the seat
    b(y, (.46, .08, .38), (0, -.18, -.8), "leather", .03)
    b(y, (.42, .3, .07), (0, .04, -1.0), "leather", 0)
    p = pivot(y, "Anim_Pitch", (0, .42, 0))
    b(p, (.46, .26, .9), (0, 0, -.05), "steel_d", .03)
    for e in (-1, 1):
        c(p, .07, 1.1, (e * .13, .02, .82), "iron", 8, "z")
        c(p, .11, .5, (e * .13, .02, .6), "steel", 8, "z")
        c(p, .1, .16, (e * .13, .02, 1.3), "iron", 8, "z", )
        s(p, (e * .18, .02, -.48), (e * .3, .06, -.72), .05, "iron")
        b(p, (.06, .2, .07), (e * .3, .06, -.74), "wood", 0)
        shield(p, -.78 if e < 0 else .22, -.22 if e < 0 else .78, -.3, .42, .3, "petrol")
    b(p, (.5, .12, .07), (0, -.24, .27), "petrol", 0)
    b(p, (.5, .1, .07), (0, .22, .27), "petrol", 0)
    b(p, (.34, .3, .5), (.42, -.06, -.02), "olive", 0)              # ammunition box and its belt
    b(p, (.36, .07, .4), (.42, .1, -.02), "hazard", 0)
    for i in range(3):
        b(p, (.05, .05, .2), (.23, .13 - .05 * i, -.02 + .02 * i), "brass", 0)
    hoop(p, .1, .015, (0, .38, .28), "iron", 8, 3, "z")
    s(p, (0, .26, .28), (0, .48, .28), .025, "iron")
    point(p, "Muzzle", (0, .02, 1.42))
    point(y, "Seat", (0, 0, -.8))


# ---------------------------------------------------------------- The Eye

@building("Eye_Tower", (16, 16, 16), 9000)
def Eye_Tower(r):
    """Round tower with twelve sides. Segments: normal at 0 (east), 30, ... degrees. Below 0.8 m the wall stands in a part of its own
    (Base), the segments above it are cut away towards the camera."""
    lv = [pivot(r, "L0"), pivot(r, "L1"), pivot(r, "Roof")]
    N, R = 12, 7.86
    side = {0: "E", 1: "E", 11: "E", 2: "N", 3: "N", 4: "N", 5: "W", 6: "W", 7: "W", 8: "S", 9: "S", 10: "S"}
    cs = lambda i, q: (math.cos(math.radians(30 * i - 15)) * q, math.sin(math.radians(30 * i - 15)) * q)      # corner between i - 1 and i
    doors = {6: 2.0, 9: 2.0}
    RI = R - .45
    ap = math.cos(math.radians(15))

    def body(p, i, pieces, key):
        """Closed bodies of a segment in one part: [(from, to, y0, y1)], from and to along it, 0..1."""
        A, E_, out = Vector(cs(i, 1)), Vector(cs(i + 1, 1)), []
        for a, e, y0, y1 in pieces:
            q0, q1 = A.lerp(E_, max(a, .0009)), A.lerp(E_, min(e, .9991))
            out.append([[((v * k)[0], y, (v * k)[1]) for v, k in ((q0, RI), (q1, RI), (q1, R), (q0, R))] for y in (y0, y1)] + [0, 0])
        o = _hexas(p, out, key)
        o["held"] = True
        return o

    class Seg:
        """Points on the outer (o) or inner face of a segment: a in metres from its middle."""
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

    half = R * math.sin(math.radians(15))
    w_in = RI * math.sin(math.radians(15))
    base = pivot(lv[0], "Base")
    base1 = pivot(lv[1], "Base_1")
    for i in range(N):
        n, seen = side[i], side[i] in "SW" or i == 4 or i == 11
        q = .5 - doors.get(i, 0) / 2 / (2 * half)
        parts = [(0, q), (1 - q, 1)] if i in doors else [(0, 1)]
        body(base, i, [ct + (0, .79) for ct in parts], "petrol")            # plinth
        body(base1, i, [(0, 1, 4.0, 4.79)], "white")
        p = pivot(lv[0], f"Wall_{n}_0_{i}")
        body(p, i, [ct + (.81, 3.99) for ct in parts] + ([(q, 1 - q, 2.65, 3.99)] if i in doors else []), "white")
        # upper storey: posts and lintels around big panes
        p1 = pivot(lv[1], f"Wall_{n}_1_{i}")
        body(p1, i, [(0, .09, 4.81, 7.99), (.91, 1, 4.81, 7.99), (.09, .91, 6.9, 7.99)], "white")
        O, I_ = Seg(p, i), Seg(p, i, True)
        O1, I1 = Seg(p1, i), Seg(p1, i, True)
        if seen:
            O.many([(rc(0, 3.0, 2 * half, .5), "petrol")] if i not in doors else [(rc(e * (half + 1.25) / 2, 3.0, half - 1.25, .5), "petrol") for e in (-1, 1)], .012)
            O1.many([(rc(0, 7.45, 2 * half, .34), "petrol")], .012)
            g = random.Random(i)
            O.many([(rect(a, a + g.uniform(.6, 1.2), y, y + .4), k) for a, y, k in ((-1.8, 1.3, "concrete_l"), (.6, 2.0, "concrete_l"), (-.2, .9, "concrete_l"))] if i not in doors else [], .012)
            O.many([([(a - .16, 2.72), (a + .16, 2.72), (a + .06, 2.72 - h), (a - .06, 2.72 - h * .8)], "concrete_d") for a, h in ((g.uniform(-1.6, -.5), g.uniform(.5, 1.4)), (g.uniform(.5, 1.6), g.uniform(.5, 1.4)))] if i not in doors else [], .024)
            if i in (7, 8, 10, 5):          # small round windows on the ground floor
                O.plates([(disc(0, 1.95, .5, 10), "petrol")], .07)
                O.many([(disc(0, 1.95, .36, 10), "glow_window" if i == 8 else "glass_d")], .082)
        else:
            I_.many([(rect(-w_in, w_in, .82, 1.25), "petrol"), (rect(-w_in, w_in, 1.25, 3.97), "cream")], .012)
            I_.many([(rc(0, 1.25, 2 * w_in, .09), "hazard")], .024)
            if i in (0, 3):
                I_.plates([(disc(0, 2.3, .55, 10), "white")], .06)
                I_.many([(disc(0, 2.3, .4, 10), "glass_d")], .072)
            I1.many([(rc(0, 7.4, 2 * w_in, .9), "cream")], .012)
        # the panes
        G = O1 if seen else I1
        ww, dd = half * .82, .2
        lit = i in (7, 9)
        G.many([(rect(-ww, ww, 4.8, 6.9), "glow_window" if lit else "glass_d")], -dd)
        if not lit:
            G.many([([(-1.2, 4.9), (-.7, 4.9), (.3, 6.8), (-.2, 6.8)], "glass"), ([(-.5, 4.9), (-.35, 4.9), (.65, 6.8), (.5, 6.8)], "glass")], -dd + .012)
        G.many([(rc(0, 5.85, .09, 2.1), "petrol"), (rc(0, 6.3, 2 * ww, .08), "petrol")], -dd + .03)
        if i in doors:
            F = O
            F.plates([(rc(e * 1.12, 1.4, .24, 2.75), "hazard") for e in (-1, 1)] + [(rc(0, 2.78, 2.5, .26), "hazard")], .1)
            F.plates([(rc(0, 3.42, 2.9, .5), "petrol")], .14)
            text(p, "THE EYE", F.at(0, 3.42, .14), F.n, .24, "white", .28)
            skin(base, [([F.at(-1, .03, .0), F.at(1, .03, .0), F.at(1, .03, -.45), F.at(-1, .03, -.45)], "steel_d", (0, 1, 0))])
        # collision
        yaw = -30 * i
        L_ = 2 * half
        mid = (R + RI) / 2 * ap
        for f in (0, 1):
            segs = [(-half, -1.0), (1.0, half)] if i in doors and f == 0 else [(-half, half)]
            for a, e in segs:
                v = Seg(p, i).n_ * mid + Seg(p, i).t * ((a + e) / 2)
                bev.box(f"COL_Wall_{n}", (.45, 4.0, e - a), (v[0], 4 * f + 2.0, v[1]), m("concrete"), lv[f], bevel=0, rot_y=yaw)
    # floors: a compass below, a target above
    fl = pivot(lv[0], "Floor_0")

    def wheel_(rings, y, hole=None):
        """Rings of 24 fields between two radii; fields in the stair hole are cut out by the caller."""
        P = []
        for (r0, r1), keys in rings:
            for i in range(N):
                a, e = cs(i, 1), cs(i + 1, 1)
                k = keys[i % len(keys)]
                P.append(([(a[0] * r0, a[1] * r0), (e[0] * r0, e[1] * r0), (e[0] * r1, e[1] * r1), (a[0] * r1, a[1] * r1)] if r0 else [(0, 0), (e[0] * r1, e[1] * r1), (a[0] * r1, a[1] * r1)], k))
        return P
    flat(fl, wheel_([((0, 1.4), ("petrol",)), ((1.4, 4.4), ("concrete_l", "concrete")), ((4.4, 5.0), ("petrol",)), ((5.0, RI), ("concrete", "concrete_w"))], .02), .02)
    col(lv[0], "Floor_0", (15, .1, 11), (0, -.03, 0))
    col(lv[0], "Floor_0", (11, .1, 15), (0, -.0301, 0))

    class Host:                 # what stair() needs of a section
        def __init__(self):
            self.lv, self.p = lv, {}
        part = Sec.part
    hole = stair(Host(), 0, "n", 3.4, -3.6, wall=False, tread="concrete_l", side="white")
    # upper floor: rows of boards inside the circle, around the hole
    fl = pivot(lv[1], "Floor_1")
    poly = [cs(i, RI) for i in range(N)]

    def chord(z):
        xs = []
        for (x0, z0), (x1, z1) in zip(poly, poly[1:] + poly[:1]):
            if min(z0, z1) <= z <= max(z0, z1) and abs(z1 - z0) > 1e-6:
                xs.append(x0 + (x1 - x0) * (z - z0) / (z1 - z0))
        return (min(xs), max(xs)) if xs else (0, 0)
    zs = sorted({round(q, 4) for q in [-RI * ap + 2 * RI * ap * i / 18 for i in range(19)] + [z for _, z in poly] + [hole[2], hole[3]]})
    P = []
    for j, (u, v) in enumerate(zip(zs, zs[1:])):
        if v - u < .01:
            continue
        (a0, a1), (e0, e1) = chord(u + 1e-5), chord(v - 1e-5)
        k = ("petrol", "petrol_d")[j % 2]
        if u >= hole[2] - .01 and v <= hole[3] + .01:
            P += [([(a0, u), (hole[0], u), (hole[0], v), (e0, v)], k), ([(hole[1], u), (a1, u), (e1, v), (hole[1], v)], k)]
        else:
            P.append(([(a0, u), (a1, u), (e1, v), (e0, v)], k))
    flat(fl, P, 4.02)
    flat(fl, [(q, "hazard") for q in arc(0, 0, 2.6, .12, 0, 2 * math.pi, 20)] + [(q, "white") for q in arc(0, 0, 1.9, .5, 0, 2 * math.pi, 16)], 4.032)
    rim(fl, hole, 4.02)
    guard(pivot(lv[1], "Guard_1"), lv[1], [(5.45, -3.65), (3.35, -3.65), (3.35, 2.8)], 4.0)
    guard(pivot(lv[1], "Guard_1b"), lv[1], [(5.45, -3.5), (5.45, 2.8)], 4.0)
    x0, x1, z0, z1 = hole
    # collision of the round floor: three boxes per side of the hole
    for (a, e, u, v) in ((-7.3, x0, -1.9, 1.9), (-6.3, x0, 1.9, z1), (-6.3, x0, -3.6, -1.9), (-6.3, 6.3, -3.9, z0), (-6.3, 6.3, z1, 3.9), (-5.2, 5.2, 3.9, 5.4), (-5.2, 5.2, -5.4, -3.9), (-3.6, 3.6, 5.4, 6.6), (-3.6, 3.6, -6.6, -5.4),
                        (-1.9, 1.9, 6.6, 7.3), (-1.9, 1.9, -7.3, -6.6), (x1, 6.3, z0, z1), (6.3, 7.3, -1.9, 1.9)):
        if e - a > .02 and v - u > .02:
            col(lv[1], "Floor_1", (e - a, .3, v - u), ((a + e) / 2, 3.85, (u + v) / 2))
    # the deck with the lamps, and the eye itself above it
    top = lv[2]
    disc_ = lambda q: [(q * math.cos(math.radians(30 * i - 15)), q * math.sin(math.radians(30 * i - 15))) for i in range(N)]
    extr(top, disc_(8.2), 7.7, 7.96, "petrol")
    flat(top, wheel_([((0, 2.4), ("steel_d",)), ((2.4, 5.6), ("concrete", "concrete_w")), ((5.6, 7.9), ("concrete_l", "concrete"))], 8.0), 8.0)
    flat(top, [(q, "hazard") for q in arc(0, 0, 2.4, .16, 0, 2 * math.pi, 18)], 8.012)
    col(top, "Floor_Roof", (15, .3, 11), (0, 7.85, 0))
    col(top, "Floor_Roof", (11, .3, 15), (0, 7.8499, 0))
    q = pivot(top, "Roof_Rail")
    P = disc_(7.75)
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(P, P[1:] + P[:1])):
        s(q, (x0, 8.0, z0), (x0, 8.98, z0), .12, "petrol_d")
        s(q, (x0, 9.0 + .014 * (i % 2), z0), (x1, 9.0 + .014 * (i % 2), z1), .1, "hazard")
        for h in (8.35 + .014 * (i % 2), 8.68 + .014 * (i % 2)):
            s(q, (x0, h, z0), (x1, h, z1), .05, "petrol_d")
        t = math.degrees(math.atan2(z1 - z0, x1 - x0))
        bev.box("COL_Rail", (math.hypot(x1 - x0, z1 - z0), 1.0, .12), ((x0 + x1) / 2, 8.5, (z0 + z1) / 2), m("concrete"), top, bevel=0, rot_y=-t)
    q = pivot(top, "Roof_Eye")
    for i in range(6):
        t = math.radians(60 * i + 15)
        s(q, (math.cos(t) * 4.3, 8.0, math.sin(t) * 4.3), (math.cos(t) * 4.7, 11.7, math.sin(t) * 4.7), .2, "white")
        b(q, (.44, .14, .44), (math.cos(t) * 4.3, 8.07, math.sin(t) * 4.3), "iron", 0)
        col(top, "Post", (.3, 2.0, .3), (math.cos(t) * 4.35, 9.0, math.sin(t) * 4.35))
    # white, iris, pupil: it always looks at whoever comes
    rev(q, [(11.45, 0.0), (11.45, 5.0), (11.62, 5.75), (11.86, 5.78), (12.36, 4.9), (12.76, 3.5), (12.93, 2.9), (13.2, 1.6), (13.42, 1.1), (13.52, 0.0)], (0, 0, 0),
        "petrol_d hazard white sky_d iron", 20, tone=lambda k, i: (0, 0, 1, 2, 2, 0, 3, 4, 4)[min(k, 8)])
    # fibres of the iris and a glint
    for i in range(20):
        t = 2 * math.pi * (i + .5) / 20
        d = lambda q_, w, y: (math.cos(t + w) * q_, y, math.sin(t + w) * q_)
        skin(q, [([d(2.8, -.05, 12.985), d(2.8, .05, 12.985), d(1.75, .0, 13.21)], ("petrol_l", "mint")[i % 2], (0, 1, 0))])
    skin(q, [([(-.95, 13.475, -.5), (-.5, 13.52, -.95), (-.15, 13.545, -.5), (-.5, 13.535, -.15)], "white", (0, 1, 0))])
    for i in range(7):          # small red veins, it has not slept for years
        t = 2 * math.pi * i / 7 + .4
        P_ = [(4.8, 0), (4.35, .05), (3.95, -.02)]
        y_ = lambda q_: 12.36 + (4.9 - q_) / 1.4 * .4 + .015
        for (r0, w0), (r1, w1) in zip(P_, P_[1:]):
            skin(q, [([(math.cos(t + w0 - .012) * r0, y_(r0), math.sin(t + w0 - .012) * r0), (math.cos(t + w0 + .012) * r0, y_(r0), math.sin(t + w0 + .012) * r0),
                       (math.cos(t + w1 + .008) * r1, y_(r1), math.sin(t + w1 + .008) * r1), (math.cos(t + w1 - .008) * r1, y_(r1), math.sin(t + w1 - .008) * r1)], "red", (0, 1, 0))])
    q = pivot(top, "Roof_Mast")
    s(q, (0, 13.4, 0), (0, 15.8, 0), .1, "iron")
    for y, w in ((14.6, .9), (15.1, .6)):
        s(q, (-w, y, 0), (w, y, 0), .05, "iron")
    c(q, .13, .22, (0, 15.9, 0), "glow_red", 6)
