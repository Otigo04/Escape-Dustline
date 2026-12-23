"""Old Tungelheim: the houses to walk into, their shop fronts, the bridges between the roofs and the small parts on walls and roofs.

The game camera looks from (-x, -z), 50 degrees down: only faces towards -x, -z and up are ever seen. So the southern and the western
walls carry the detail outside, the northern and the eastern ones inside, and there are no ceilings.
A house: L0, L1 and Roof (StoreyBuilding), the outer walls of a storey below it in Wall_<side>_<storey>. Its walls are closed bodies of one
colour, because the game cuts them to a plinth and closes the cut per material.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

from oldtown.kit import *  # noqa: F401,F403

STROKES.update({  # letters in a 1 x 1.6 field
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, 1.6, .9, .8), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (0, 1.6, .7, 1.6), (.7, 1.6, 1, 1.2), (1, .4, 1, 1.2), (1, .4, .7, 0), (0, 0, .7, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (0, 1.6, .5, .7), (.5, .7, 1, 1.6), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "W": ((0, 0, 0, 1.6), (0, 0, .5, .9), (.5, .9, 1, 0), (1, 0, 1, 1.6)),
    "Y": ((0, 1.6, .5, .8), (1, 1.6, .5, .8), (.5, 0, .5, .8)),
})


# Shades nobody can tell apart from 20 m share one material: fewer sub-meshes per model.
FOLD = dict(timber_d="timber", ivy_d="ivy", leaf_d="leaf", leaf_l="tile_l", bleach="stone", verdigris_d="verdigris", cobble_d="stone_d")
_material = m


def m(key):
    return _material(FOLD.get(key, key))


Y.m = m         # the part helpers look the palette up here


# ---------------------------------------------------------------- helpers (from the quarry kit)

_HELPERS = {"skin", "_hexas", "box", "many", "poly", "quad", "relief", "beams", "flat", "building", "run", "solid", "art", "text", "disc"}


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
    for _ in range(rounds):
        parts = {o.name: o for o in meshes(r)}
        mats = {n: o.data.materials[0].name for n, o in parts.items()}
        found = check_coplanar.coplanar(list(parts.values()), dist=FAR + .0005)
        near = {q[:2] for q in check_coplanar.coplanar(list(parts.values()), dist=NEAR + .0005)}
        hits = [q for q in found if q[:2] in near or mats[q[0]] != mats[q[1]] and q[2] > 4000]
        if not hits:
            return
        moved = {}
        for a, d, _, at in hits:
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
            unstick(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


def skin(r, faces, held=True):
    """One part from single faces [(points, key, direction it looks to)]. Only the visible sides."""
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


BOARDS = ("wood", "wood_l", "wood_d")


def planks(x0, x1, z0, z1, seed, keys=("wood", "wood_d", "wood", "wood_l"), w=.5, along="x"):
    """Floor boards with staggered joints."""
    g, out = random.Random(seed), []
    lo, hi, a0, a1 = (z0, z1, x0, x1) if along == "x" else (x0, x1, z0, z1)
    n = max(1, round((hi - lo) / w))
    w = (hi - lo) / n
    for i in range(n):
        a, k0 = a0, None
        while a < a1 - 1e-6:
            e = a + g.uniform(2.4, 4.6)
            e = a1 if e > a1 - 1.2 else e
            row = keys if keys != BOARDS else (("wood", "wood_d"), ("wood_l", "wood"))[i % 2]
            k0 = k = g.choice([q for q in row if q != k0] or row)
            q = rect(a, e, lo + i * w, lo + (i + 1) * w)
            out.append((q if along == "x" else [(z, x) for x, z in q], k))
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
            k = keys[0 if (q := g.random()) < .58 else 1 if q < .93 else 2]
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
        return _from(skin(self.r, [([self.at(a, y, t) for a, y in pts], k, self.n) for pts, k in polys]))

    def relief(self, polys, t, base=0.0):
        """Plates on the wall, [(points, key)]: front and rim."""
        f = []
        for pts, k in polys:
            f += plate(self, pts, k, t, base)
        return _from(skin(self.r, f))

    def col(self, r, name, a, y, w, h, d, o):
        return col(r, name, (w, h, d) if self.ax == "z" else (d, h, w), self.at(a, y, o))


FIXED = False          # True while a house is built: houses are never turned


def plate(sd, pts, k, t, base=0.0):
    ca, cy = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    f = [([sd.at(a, y, t) for a, y in pts], k, sd.n)]
    for (a0, y0), (a1, y1) in zip(pts, pts[1:] + pts[:1]):
        nx, ny = y1 - y0, a0 - a1
        if nx * ((a0 + a1) / 2 - ca) + ny * ((y0 + y1) / 2 - cy) < 0:
            nx, ny = -nx, -ny
        if (ny < 0 and abs(nx) < 1e-6) or (FIXED and nx > 0 and abs(ny) < 1e-6 and sd.sg < 0):
            continue            # looks down, or away from the camera on a model that is never turned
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
            out.append((a, h0))
        a = max(a, h1)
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


def disc(x, y, R, n=12, start=0.0):
    return [(x + math.cos(start + 2 * math.pi * i / n) * R, y + math.sin(start + 2 * math.pi * i / n) * R) for i in range(n)]


def leaves(sd, spots, keys, seed, size=.2, t=(.05, .2)):
    """Foliage on a wall: tilted four-cornered leaves, each with two halves."""
    g, f = random.Random(seed), []
    for a, y in spots:
        k, q, o, w = g.choice(keys), g.uniform(.7, 1.3) * size, g.uniform(*t), g.uniform(-.9, .9)
        d, e = (math.sin(w) * q, -math.cos(w) * q), (math.cos(w) * q * .62, math.sin(w) * q * .62)
        top, tip = (a - d[0] * .7, y - d[1] * .7, o), (a + d[0], y + d[1], o + q * .35)
        for sg in (-1, 1):
            f.append(([sd.at(*top), sd.at(a + sg * e[0], y + sg * e[1], o - .04), sd.at(*tip)], k, sd.n))
    return skin(sd.r, f)


# ---------------------------------------------------------------- windows and doors

def window(sd, a, y0, y1, w, trim="white", shut=None, lit=False, light=None, inside=False, box=None, nx=2, ny=2, arch=False):
    """Window in a hole of a 0.3 m wall. inside: the side towards the room is the one that is seen. light: pivot for the switched light."""
    f, h = [], y1 - y0
    R0, R1 = [(a - w / 2 - .1, y0 - .1), (a + w / 2 + .1, y0 - .1), (a + w / 2 + .1, y1 + .1), (a - w / 2 - .1, y1 + .1)], \
        [(a - w / 2 + .05, y0 + .05), (a + w / 2 - .05, y0 + .05), (a + w / 2 - .05, y1 - .05), (a - w / 2 + .05, y1 - .05)]
    back = tuple(-q for q in sd.n)
    faces = [(.045, -.12, sd.n)] if not inside else [(.03, -.12, sd.n), (-.345, -.18, back)]
    for o, p, look in faces:
        for i in range(4):
            j = (i + 1) % 4
            f.append(([sd.at(*R0[i], o), sd.at(*R0[j], o), sd.at(*R1[j], o), sd.at(*R1[i], o)], trim, look))
            mid = ((R1[i][0] + R1[j][0]) / 2 - a, (R1[i][1] + R1[j][1]) / 2 - (y0 + y1) / 2)
            inw = (-mid[0], -mid[1], 0) if sd.ax == "z" else (0, -mid[1], -mid[0])
            if (o > 0) != inside:
                f.append(([sd.at(*R1[i], o), sd.at(*R1[j], o), sd.at(*R1[j], p), sd.at(*R1[i], p)], trim if trim != "white" else "stone_l", inw))
                f.append(([sd.at(*R0[i], o), sd.at(*R0[j], o), sd.at(*R0[j], o - .05 if o > 0 else o + .05), sd.at(*R0[i], o - .05 if o > 0 else o + .05)], trim, tuple(-q for q in inw)))
    skin(sd.r, f)
    glass = []
    for o, look, on in ((-.12, sd.n, True), (-.18, back, inside)):
        if on:
            glass.append(([sd.at(*p, o) for p in R1], "glow_window" if lit else "glass_d", look))
    skin(sd.r, glass)
    o, look = (-.2, back) if inside else (-.09, sd.n)
    f = []
    if not lit and not inside:      # a slanting shine on the pane
        q = min(w, h) * .3
        f.append(([sd.at(x, y, -.108) for x, y in ((a - w / 2 + .1, y0 + .1), (a - w / 2 + .1 + q * .8, y0 + .1), (a + q * 1.0, y1 - .1), (a + q * .2, y1 - .1))], "glass", sd.n))
    for i in range(1, nx):
        x = a - w / 2 + w * i / nx
        f.append(([sd.at(x + e * .03, y, o) for e, y in ((-1, y0), (1, y0), (1, y1), (-1, y1))], trim, look))
    for j in range(1, ny):
        y = y0 + h * (j / ny if ny != 2 else .64)
        f.append(([sd.at(x, y + e * .03, o - .004) for x, e in ((a - w / 2, -1), (a + w / 2, -1), (a + w / 2, 1), (a - w / 2, 1))], trim, look))
    if f:
        skin(sd.r, f)
    if inside:
        return
    sd.box(a, y0 - .11, w + .34, .09, .2, "stone_l", .08)
    sd.relief([(rc(a, y1 + .19, w + .3, .13), "stone_l")], .1)
    if light is not None and not lit:
        sd.on(light).many([(R1, "glow_window")], -.099)
    if shut:
        P, S_ = [], []
        for e in (-1, 1):
            c0 = a + e * (w / 2 + .12 + w * .15)
            P.append((rc(c0, (y0 + y1) / 2, w * .3, h + .1), shut))
            S_ += [(rc(c0, y0 + h * k, w * .21, h * .16), shut + "_d") for k in (.18, .5, .82)]
        sd.relief(P, .06)
        sd.many(S_, .072)
    if box:
        flowerbox(sd, a, y0 - .1, w + .2, box, int(a * 7 + y0 * 3))


def flowerbox(sd, a, y, w, key, seed):
    """Wooden box below a window with geraniums."""
    g = random.Random(seed)
    sd.box(a, y - .14, w, .24, .24, "wood_d", .22)
    n = max(3, round(w / .3))
    for i in range(n):
        x = a - w / 2 + w * (i + .5) / n
        bev.blob("p", (.15, .15, .14), sd.at(x, y + .04, .22), ms("ivy_d ivy " + (key if i % 2 else "ivy")), sd.r, seed=seed + i, subdiv=1)
    leaves(sd, [(a + g.uniform(-.5, .5) * w, y - g.uniform(.05, .3)) for _ in range(n)], ["ivy", key, "leaf_l"], seed, .13, (.36, .4))


def blind(sd, a, y0, y1, w, shut, trim="stone_l"):
    """A window whose shutters are closed, no hole in the wall."""
    h, y = y1 - y0, (y0 + y1) / 2
    sd.relief([(rc(a, y1 + .1, w + .3, .13), trim), (rc(a, y0 - .1, w + .34, .1), trim)], .09)
    sd.relief([(rc(a + e * w / 4, y, w / 2 - .03, h), shut) for e in (-1, 1)], .05)
    sd.many([(rc(a + e * w / 4, y0 + h * k, w * .34, h * .2), shut + "_d") for e in (-1, 1) for k in (.18, .5, .82)], .062)


def doorway(sd, a, h, w, key="stone_l", leaf="green", hinge=-1, front=True):
    """Stone frame around an opening, the leaf stands open flat against the wall inside."""
    if front:
        sd.relief([(rc(a + e * (w / 2 + .12), h / 2 + .06, .24, h + .1), key) for e in (-1, 1)], .1)
        sd.relief([([(a - w / 2 - .34, h), (a + w / 2 + .34, h), (a + w / 2 + .26, h + .3), (a - w / 2 - .26, h + .3)], key)], .14)
        sd.relief([([(a - .14, h - .05), (a + .14, h - .05), (a + .2, h + .4), (a - .2, h + .4)], "stone_d")], .19)
        sd.box(a, .05, w + .5, .1, .5, "stone", .23)
    else:
        sd.relief([(rc(a + e * (w / 2 + .1), h / 2, .2, h), key) for e in (-1, 1)] + [(rc(a, h + .1, w + .4, .2), key)], .06)
        back = Side(sd.r, sd.ax, -sd.sg, sd.d - sd.sg * .3)
        back.relief([(rc(a + e * (w / 2 + .08), h / 2, .16, h), "timber") for e in (-1, 1)] + [(rc(a, h + .08, w + .32, .16), "timber")], .06)
    c0 = a + hinge * (w / 2 + .2 + w / 2)
    sd.box(c0, h / 2 + .02, w - .06, h - .1, .07, leaf, -.42)
    back = Side(sd.r, sd.ax, -sd.sg, sd.d - sd.sg * .455)
    back.relief([(rc(c0, h * k, w * .7, h * q), leaf + "_d") for k, q in ((.26, .32), (.7, .4))], .02)
    sd.box(c0 + hinge * (w / 2 - .14), h * .47, .06, .2, .16, "brass", -.42)
    if not front:
        sd.box(a + hinge * (w / 2 + .02), h * .3, .05, .16, .2, "iron", -.36)
        sd.box(a + hinge * (w / 2 + .02), h * .75, .05, .16, .2, "iron", -.36)


# ---------------------------------------------------------------- stairs

STAIR = (3.4, 5.2)             # the hole: width along x, length along z
RUN, STEPS = 3.6, 10


def cheek(r, name, x, z0, y0, z1, y1, below, above, w=.08):
    """Collision along a slope: from below under it to above over it."""
    ang, L = math.atan2(y1 - y0, z1 - z0), math.hypot(z1 - z0, y1 - y0)
    if z1 < z0:
        ang = math.atan2(y0 - y1, z0 - z1)
    h = (below + above) * math.cos(ang)
    q = (above - below) / 2
    return bev.box("COL_" + name, (w, h, L), (x, (y0 + y1) / 2 + q, (z0 + z1) / 2), m("conc"), r, bevel=0, rot=(-math.degrees(ang), 0, 0))


def stair(p, cols, x, y, z, base=True, east=False, rail_w=True, wood=("wood", "wood_l"), side="timber_l"):
    """Two flights of 2 m around a landing: up in the western lane to the north, back south in the eastern one. (x, y, z): middle of the
    hole on the lower floor. base: closed down to the floor. east: its eastern side is seen."""
    HX, HZ, zl = STAIR[0] / 2, STAIR[1] / 2, STAIR[1] / 2 - (STAIR[1] - RUN)
    d, k = RUN / STEPS, 2.0 / STEPS
    f = []
    for lane in (0, 1):
        x0, x1 = (x - HX + .04, x - .04) if lane == 0 else (x + .04, x + HX - .04)
        for i in range(STEPS):
            t = y + 2 * lane + k * (i + .5)
            if lane == 0:
                z0, z1 = z - HZ + d * i, z - HZ + d * (i + 1)
                f.append(([(x0, t - k, z0), (x1, t - k, z0), (x1, t, z0), (x0, t, z0)] if i else [(x0, y, z0), (x1, y, z0), (x1, t, z0), (x0, t, z0)], side, (0, 0, -1)))
            else:
                z0, z1 = z + zl - d * i, z + zl - d * (i + 1)
                f.append(([(x0, t - k, z0), (x1, t - k, z0), (x1, t, z0), (x0, t, z0)], side, (0, 0, 1)))
            f.append(([(x0, t, z0), (x1, t, z0), (x1, t, z1), (x0, t, z1)], wood[i % 2], (0, 1, 0)))
    z0 = z + zl
    f.append(([(x - HX + .04, y + 1.9, z0), (x - .04, y + 1.9, z0), (x - .04, y + 2, z0), (x - HX + .04, y + 2, z0)], side, (0, 0, -1)))
    for i in range(3):
        a, e = z0 + (HZ - zl) * i / 3, z0 + (HZ - zl) * (i + 1) / 3
        f.append(([(x - HX, y + 2, a), (x + HX, y + 2, a), (x + HX, y + 2, e), (x - HX, y + 2, e)], ("wood", "wood_d", "wood_l")[i], (0, 1, 0)))
    skin(p, f)
    lo = lambda q: 0 if base else q - .34
    A = [(z - HZ, y + lo(0) if base else y), (z - HZ, y + .14), (z + zl, y + 2.1), (z + HZ, y + 2.1), (z + HZ, y + lo(2)), (z + zl, y + lo(2))] + ([] if base else [(z - HZ + .7, y)])
    B = [(z - HZ, y + lo(4)), (z - HZ, y + 4.1 if base else y + 4.0), (z + zl, y + 2.1), (z + HZ, y + 2.1), (z + HZ, y + lo(2)), (z + zl, y + lo(2))]
    if rail_w:
        prism(p, A, .025, (x - HX + .025, 0, 0), side)
    prism(p, B, .04, (x, 0, 0), side)
    if east:
        prism(p, B, .025, (x + HX - .025, 0, 0), side)
    if base:        # cupboard below the upper flight
        b(p, (HX - .14, 3.86, .06), (x + HX / 2 - .03, y + 1.93, z - HZ + .05), side)
        S_ = Side(p, "z", -1, z - HZ + .02)
        S_.relief([(rc(x + HX / 2, y + 1.05, 1.0, 1.9), "timber"), (rc(x + HX / 2, y + 2.95, 1.3, 1.2), "wood_d")], .03)
        b(p, (.08, .08, .08), (x + HX / 2 + .36, y + 1.0, z - HZ - .03), "brass")
    else:
        b(p, (HX - .06, .3, .06), (x + HX / 2, y + 3.8, z - HZ + .05), side)
        flat(p, [(rect(x + .04, x + HX - .04, z - HZ + .02, z - HZ + .1), "wood_d")], y + 3.99)
    # hand rails: post, slanting rail, pickets
    def flight(xr, zs, ys, ze, ye, n):
        s(p, (xr, ys + .92, zs), (xr, ye + .92, ze), .08, "timber", .1)
        for i in range(n):
            q = (i + .5) / n
            s(p, (xr, ys + (ye - ys) * q, zs + (ze - zs) * q), (xr, ys + (ye - ys) * q + .9, zs + (ze - zs) * q), .045, "timber_l")
        for zz, yy in ((zs, ys), (ze, ye)):
            b(p, (.12, 1.12, .12), (xr, yy + .56, zz), "timber")
    if rail_w:
        flight(x - HX + .02, z - HZ + .08, y, z + zl, y + 2, 7)
        s(p, (x - HX + .02, y + 2.92, z + zl), (x - HX + .02, y + 2.92, z + HZ), .08, "timber", .1)
        for q in (.35, .7):
            s(p, (x - HX + .02, y + 2, z + zl + (HZ - zl) * q), (x - HX + .02, y + 2.9, z + zl + (HZ - zl) * q), .045, "timber_l")
    flight(x, z + zl, y + 2, z - HZ + .08, y + 4, 7)
    if east and base:
        flight(x + HX - .02, z + zl, y + 2, z - HZ + .08, y + 4, 7)
    # collision: two ramps, landing, closed space below, rails
    ang = math.atan2(2, RUN)
    L = math.hypot(2, RUN)
    for lane, sg in ((0, 1), (1, -1)):
        mid = Vector((x + (-1 if lane == 0 else 1) * HX / 2, y + 1 + 2 * lane, z + (zl - HZ) / 2)) - Vector((0, math.cos(ang), -sg * math.sin(ang))) * .1
        bev.box("COL_Ramp_" + "AB"[lane], (HX, .2, L), tuple(mid), m("conc"), cols, bevel=0, rot=(-sg * math.degrees(ang), 0, 0))
    col(cols, "Deck_Landing", (2 * HX, .2, HZ - zl), (x, y + 1.9, z + (HZ + zl) / 2))
    if base:
        col(cols, "Stair_Below", (HX - .04, 1.7, 2 * HZ), (x + HX / 2 + .02, y + .85, z))
        col(cols, "Stair_Front", (HX - .04, 3.5, .1), (x + HX / 2 + .02, y + 1.75, z - HZ + .06))
    cheek(cols, "Side_Mid", x, z + zl - .15, y + 2.08, z - HZ, y + 4, .3, 1.0)
    col(cols, "Side_Mid", (.08, 2.2, RUN), (x, y + 1.1, z + (zl - HZ) / 2))
    if rail_w:
        cheek(cols, "Side_W", x - HX + .02, z - HZ, y, z + zl, y + 2, .5, 1.0)
        col(cols, "Side_W", (.08, 1.2, HZ - zl), (x - HX + .02, y + 2.4, z + (HZ + zl) / 2))
    if east and base:
        cheek(cols, "Side_E", x + HX - .02, z + zl, y + 2, z - HZ, y + 4, 1.9, 1.0)
        col(cols, "Side_E", (.08, 1.2, HZ - zl), (x + HX - .02, y + 2.4, z + (HZ + zl) / 2))


def guard(p, a, e, y):
    """Balustrade between two points (x, z) on a floor."""
    A, E = Vector((a[0], y, a[1])), Vector((e[0], y, e[1]))
    L = (E - A).length
    up = Vector((0, 1, 0))
    s(p, A + up * .94, E + up * .94, .08, "timber", .1)
    s(p, A + up * .14, E + up * .14, .06, "timber_l")
    n = max(2, round(L / .56))
    for i in range(1, n):
        q = A.lerp(E, i / n)
        s(p, q + up * .12, q + up * .92, .045, "timber_l")
    for q in (A, E):
        b(p, (.12, 1.08, .12), tuple(q + up * .54), "timber")


# ---------------------------------------------------------------- the houses

T = .3                          # outer walls
TOP = 7.98                      # upper edge of the tiled skirt
OUT, DROP = .42, .78            # how far it reaches out and down
D = 14.0
GAP = 1.3                       # half width of a rail piece at the middle of a side

# plaster: the one colour M1 may swap. rails: side -> pieces that can be left out {name: (from, to)} along the side, from its middle
TYPES = {
    "A": dict(W=14, plaster="mustard", upper="cream", base="stone_d", shut="green", trim="white", timber=True, stair="NE", pave=("salmon_d", "rust", "salmon"),
              rail="iron", floor=("cream_d", "salmon_d"), paper=("sage", "timber_l"), flower="red_l", part=1.2, flat=0.9, lit=(1, 6, 9)),
    "B": dict(W=14, plaster="dove", upper=None, base="stone_d", shut=None, trim="white", timber=False, stair="NE", pave=("cobble_l", "stone_d", "cobble"),
              rail="stone", floor=("stone_l", "steel_d"), paper=("mustard_d", "timber"), flower="cream", part=1.2, flat=-1.3, lit=(0, 5, 8)),
    "C": dict(W=14, plaster="salmon", upper=None, base="tile_d", shut="dove", trim="cream", timber=False, stair="NE", pave=("wood", "wood_l", "wood", "bleach"),
              rail="wood", floor=("stone_d", "stone"), paper=("dove", "timber_l"), flower="leaf_l", part=-.6, flat=0.9, lit=(2, 4, 10)),
    "D": dict(W=12, plaster="sage", upper=None, base="stone_d", shut="red", trim="cream", timber=True, stair="NW", pave=("stone", "cream_d", "salmon_d"),
              rail="iron", floor=("cream", "tile_d"), paper=("cream_d", "timber"), flower="red_l", part=1.2, flat=1.2, lit=(1, 4, 7),
              rails=dict(E={"Rail_E_S": (-5.1, -1.9), "Rail_E_N": (.9, 3.1)})),
    "E": dict(W=12, plaster="cream", upper=None, base="tile_d", shut="blue", trim="white", timber=False, stair="NE", pave=("stone_d", "cobble_l", "salmon_d"),
              rail="stone", floor=("wood", "wood_d"), paper=("salmon_d", "timber_l"), flower="salmon", part=1.2, flat=-1.2, lit=(0, 3, 9),
              rails=dict(W={"Rail_W_S": (-4.1, -1.9), "Rail_W": (-GAP, GAP), "Rail_W_N": (3.0, 5.5)})),
}


def shape(kind):
    """Hole of the stair (x0, x1, z0, z1) and the rail pieces of every side."""
    q = TYPES[kind]
    hw = q["W"] / 2 - T
    x0 = hw - STAIR[0] if q["stair"] == "NE" else -hw
    rails_ = {n: {"Rail_" + n: (-GAP, GAP)} for n in "NESW"}
    rails_.update(q.get("rails", {}))
    return (x0, x0 + STAIR[0], D / 2 - T - STAIR[1], D / 2 - T), rails_


def sides(p, W):
    return {"N": Side(p, "z", 1, D / 2), "E": Side(p, "x", 1, W / 2), "S": Side(p, "z", -1, -D / 2), "W": Side(p, "x", -1, -W / 2)}


def bays(kind):
    """Windows (middle, y0, y1, width) of every wall, per storey."""
    q = TYPES[kind]
    w, ne = q["W"], q["stair"] == "NE"
    k = 2.6 if w == 14 else 2.35
    out = {("S", 0): [(-3.6, .95, 2.6, 1.8), (3.6, .95, 2.6, 1.8)], ("S", 1): [(k * i, 5.0, 6.65, 1.1) for i in (-2, -1, 1, 2)] + [(0, 4.14, 6.65, 1.2)],
           ("W", 0): [(-4.4, .95, 2.6, 1.2), (-1.2, .95, 2.6, 1.2)] + ([(4.2, .95, 2.6, 1.2)] if ne else []),
           ("W", 1): [(-4.6, 5.0, 6.65, 1.1), (-1.7, 5.0, 6.65, 1.1)] + ([(4.2, 5.0, 6.65, 1.1)] if ne else []),
           ("N", 0): [(-4.2 if ne else 3.7, .95, 2.6, 1.4)], ("N", 1): [(-4.6, 5.0, 6.65, 1.1), (-1.0, 5.0, 6.65, 1.1)] if ne else [(.4, 5.0, 6.65, 1.1), (3.6, 5.0, 6.65, 1.1)],
           ("E", 0): [(-4.2, .95, 2.6, 1.4)] + ([] if ne else [(4.0, .95, 2.6, 1.2)]),
           ("E", 1): [(-4.6, 5.0, 6.65, 1.1), (-1.6, 5.0, 6.65, 1.1)] + ([] if ne else [(4.0, 5.0, 6.65, 1.1)])}
    if kind == "B":
        out["W", 1] = [(1.0, 5.0, 6.65, 1.1), (4.6, 5.0, 6.65, 1.1)]     # the bay takes the rest
    return out


def skirt(p, sd, L, seed, rich, faded):
    """Steep band of red tiles below the terrace, mitred at the corners."""
    g, n, f = random.Random(seed), 3, []
    look = tuple(a + (.55 if i == 1 else 0) for i, a in enumerate(sd.n))
    down = tuple(a - (2 if i == 1 else 0) for i, a in enumerate(sd.n))
    for j in range(n):
        o0, o1, y0, y1 = OUT * j / n, OUT * (j + 1) / n, TOP - DROP * j / n, TOP - DROP * (j + 1) / n
        a, cut, k0 = 0.0, [0.0], None
        while rich and a < 1:
            a += g.uniform(.03, .09)
            cut.append(a if a < .97 else 1.0)
            a = 1 if a >= .97 else a
        cut = cut if rich else [0.0, 1.0]
        for a, e in zip(cut, cut[1:]):
            k0 = k = g.choice([q for q in ("tile", "tile", "tile_d", "tile_l", faded) if q != k0]) if rich else "tile"
            A = lambda t, o: (2 * t - 1) * (L + o)
            f.append(([sd.at(A(a, o0), y0, o0), sd.at(A(e, o0), y0, o0), sd.at(A(e, o1), y1, o1 + .035), sd.at(A(a, o1), y1, o1 + .035)], k, look))
        f.append(([sd.at(-L - o1, y1, o1 + .035), sd.at(L + o1, y1, o1 + .035), sd.at(L + o1, y1 - .04, o1), sd.at(-L - o1, y1 - .04, o1)], "tile_d", down))
    y1 = TOP - DROP - .03
    f.append(([sd.at(-L - OUT, y1, OUT), sd.at(L + OUT, y1, OUT), sd.at(L, y1, 0), sd.at(-L, y1, 0)], "timber_d", (0, -1, 0)))
    skin(p, f)
    if rich:
        sd.on(p).box(0, TOP - DROP - .06, 2 * L + 2 * OUT + .16, .1, .12, "verdigris", OUT + .06)


def panel(p, sd, a0, a1, style, y=8.0):
    """Railing between two piers."""
    sd, o, w = sd.on(p), -.125, a1 - a0
    c0 = (a0 + a1) / 2
    if style == "iron":
        for q, h in ((.86, .07), (.1, .05)):
            sd.box(c0, y + q, w, h, .06, "iron", o)
        n = round(w / .34)
        for i in range(1, n):
            a = a0 + w * i / n
            s(p, sd.at(a, y + .1, o), sd.at(a, y + .86, o), .032, "iron")
        for i in range(max(1, round(w / 1.3))):
            k = max(1, round(w / 1.3))
            hoop(p, .16, .02, sd.at(a0 + w * round(n * (i + .5) / k) / n, y + .5, o), "brass", 6, 3, sd.ax)
    elif style == "stone":
        sd.box(c0, y + .82, w, .13, .26, "stone_l", o)
        sd.box(c0, y + .06, w, .12, .24, "stone", o)
        n = round(w / .42)
        for i in range(n):
            rev(p, [(.1, .07), (.3, .12), (.78, .06)], sd.at(a0 + w * (i + .5) / n, y, o), "stone_l", 4)
    else:
        for q in (.8, .25):
            sd.box(c0, y + q, w, .09, .06, "timber_l", o - .05)
        n = round(w / .3)
        for i in range(n):
            sd.box(a0 + w * (i + .5) / n, y + .46, w / n * .66, .84 - .08 * (i % 2), .04, ("wood_l", "wood", "bleach")[i % 3], o - .01)


def parapet(p, sd, a0, a1, key, pieces, style, W):
    """Wall around the terrace with the pieces that can be left out."""
    here = sd.on(p)
    holes = [(q[0] - .3, q[1] + .3) for q in pieces.values()]
    body = _gaps(a0, a1, holes)
    for a, e in body:
        solid(here, a, e, 8.0, 8.72, .22, key, o=-.015)
        here.box((a + e) / 2, 8.77, e - a + .04, .1, .34, "stone_l", -.125)
        if e - a > 1.2:
            here.many([(rc((a + e) / 2, 8.36, e - a - .5, .4), key + "_d")], .0)
    done = set()
    for name, (a, e) in pieces.items():
        for q in (a - .15, e + .15):
            if any(abs(q - w) < .32 for w in done):
                continue
            done.add(q)
            here.box(q, 8.46, .3, .92, .3, key, -.125)
            here.box(q, 8.96, .4, .1, .4, "stone_l", -.125)
        g = pivot(p, name)
        panel(g, sd, a, e, style)
        sd.col(p, name, (a + e) / 2, 8.45, e - a, .9, .22, -.125)
    for a, e in _gaps(a0, a1, list(pieces.values())):
        sd.col(p, "Parapet", (a + e) / 2, 8.45, e - a, .9, .25, -.125)


def quoins(sd, L, y0, y1, key, seed, both_=True):
    P, h = [], (y1 - y0) / round((y1 - y0) / .42)
    for e in (-1, 1):
        for i in range(round((y1 - y0) / h)):
            w = .62 if i % 2 else .4
            P.append((rc(e * (L - w / 2), y0 + h * (i + .5), w, h - .05), key))
    sd.relief(P, .045)


def frames(sd, L, wins, y0, y1, seed):
    """Half timbering of an upper storey: sills, posts at the windows, braces in the empty fields."""
    P = [(rc(0, y0 + .12, 2 * L, .24), "timber"), (rc(0, y1 - .1, 2 * L, .2), "timber")]
    posts = {-L + .11, L - .11}
    for a, u, v, w in wins:
        posts |= {a - w / 2 - .2, a + w / 2 + .2}
    posts = sorted(posts)
    P += [(rc(a, (y0 + y1) / 2, .17, y1 - y0 - .4), "timber") for a in posts]
    for a, e in zip(posts, posts[1:]):
        c0, w = (a + e) / 2, e - a - .17
        hit = [q for q in wins if abs(q[0] - c0) < .1]
        if hit:
            if hit[0][1] - y0 > .6:
                continue            # the flower box hangs there
        elif w > .5:
            ym = y0 + .24 + (y1 - y0 - .44) * .42
            P.append((rc(c0, ym, w, .15), "timber"))
            sg = 1 if c0 > 0 else -1
            P.append((bar(c0 - sg * w / 2, y0 + .28, c0 + sg * w / 2, ym - .1, .13), "timber"))
            P.append((bar(c0 + sg * w / 2, ym + .1, c0 - sg * w / 2, y1 - .24, .13), "timber"))
    sd.relief(P, .05)


def spots(sd, seed, L, y0, y1, n, key, avoid=()):
    """Places where the plaster has come off and the bricks show."""
    g, B = random.Random(seed), []
    for _ in range(40):
        a, y = g.uniform(-L + 1.1, L - 1.1), g.uniform(y0 + .4, y1 - .5)
        if n <= 0 or any(abs(a - q[0]) < 1.0 + q[3] / 2 and q[1] - .8 < y < q[2] + .8 for q in avoid):
            continue
        n -= 1
        for j, (lo, hi) in enumerate(((0, 2), (-1, 2), (-1, 1), (0, 1))[g.randrange(2):]):
            for i in range(lo, hi):
                B.append((rc(a + .36 * i + .18 * (j % 2), y + .17 * j, .33, .14), g.choice(("salmon_d", "tile", "tile_d") if key != "tile" else ("tile_d", "cream_d"))))
    if B:
        sd.many(B, .012)


def inner(lv, name, ax, d, a0, a1, y, doors, paper, trim):
    """Wall between rooms. It is a part of its own, so the camera can fade it."""
    p = pivot(lv, name)
    sd = Side(p, ax, -1, d - .08)       # its plane: the side the camera sees
    y0 = y + .01
    holes = [(q - .75, q + .75, y0, y + 2.45) for q in doors]
    solid(sd, a0, a1, y0, y + 3.6, .16, paper)
    if holes:
        bpy.data.objects.remove(p.children[-1], do_unlink=True)
        solid(sd, a0, a1, y0, y + 3.6, .16, paper, holes)
    low = _gaps(a0, a1, [(h[0] - .1, h[1] + .1) for h in holes])
    sd.relief([(rc((a + e) / 2, y + .5, e - a, .98), trim) for a, e in low], .025)
    sd.relief([(rc((a + e) / 2, y + 1.03, e - a, .08), "wood_l") for a, e in low], .045)
    sd.box((a0 + a1) / 2, y + 3.63, a1 - a0, .06, .2, "timber", -.08)
    for q in doors:
        for e in (-1, 1):
            sd.box(q + e * .8, y + 1.24, .12, 2.46, .26, "timber", -.08)
        sd.box(q, y + 2.5, 1.86, .14, .28, "timber", -.08)
    for a, e in _gaps(a0, a1, [h[:2] for h in holes]):
        sd.col(lv, "Wall_Inner", (a + e) / 2, y + 1.8, e - a, 3.6, .16, -.08)


def house(r, kind):
    global FIXED
    FIXED = True
    try:
        _house(r, kind)
    finally:
        FIXED = False


def _house(r, kind):
    q = TYPES[kind]
    W, key = q["W"], q["plaster"]
    (hx0, hx1, hz0, hz1), pieces = shape(kind)
    hw, hd, ne = W / 2 - T, D / 2 - T, q["stair"] == "NE"
    lv = [pivot(r, "L0"), pivot(r, "L1"), pivot(r, "Roof")]
    wins, count = bays(kind), 0
    for f in (0, 1):
        y0, y1 = 4.0 * f, 4.0 if f == 0 else 7.72
        for n, sd0 in sides(None, W).items():
            p = pivot(lv[f], f"Wall_{n}_{f}")
            sd, seen = sd0.on(p), n in "SW"
            L = W / 2 if n in "NS" else hd + .02
            face = L if n in "NS" else D / 2 - .012
            body = q["upper"] if f and q["upper"] else key
            holes = [(a - w / 2, a + w / 2, u, v) for a, u, v, w in wins[n, f]]
            door = 1.9 if n == "S" else 1.6
            if f == 0 and n in "NS":
                holes.append((-door / 2, door / 2, 0, 2.65))
            solid(sd, -L, L, y0, y1, T, body, holes, 0 if n in "NS" else -.0105)
            # collision, full height, the doors stay free
            for a, e in _gaps(-L, L, [(-door / 2, door / 2)] if f == 0 and n in "NS" else []):
                sd.col(lv[f], f"Wall_{n}", (a + e) / 2, y0 + 2, e - a, 4.0, T, -T / 2)
            light = pivot(p, f"Light_Window_{n}{f}") if seen else None
            for a, u, v, w in wins[n, f]:
                count += 1 if seen else 0
                tall = v - u > 2
                window(sd, a, u, v, w, q["trim"], None if (f and q["timber"]) or tall else q["shut"], lit=seen and count in q["lit"], light=light, inside=not seen,
                       box=q["flower"] if seen and f and not tall and (count + ord(kind)) % 2 else None, ny=3 if tall else 2, nx=3 if w > 1.5 else 2)
                if tall:            # a low grille in front of the tall window
                    for h in (4.24, 4.98):
                        sd.box(a, h, w + .3, .05, .05, "iron", .14)
                    for i in range(8):
                        x = a - w / 2 - .1 + (w + .2) * i / 7
                        s(p, sd.at(x, 4.22, .14), sd.at(x, 5.0, .14), .03, "iron")
                    for e in (-1, 1):
                        sd.box(a + e * (w / 2 + .12), 4.6, .05, .82, .2, "iron", .07)
            if f == 0 and n in "NS":
                doorway(sd, 0, 2.65, door, leaf=q["shut"] or "blue", hinge=-1 if n == "S" or ne else 1, front=n == "S")
            if not seen:
                # rooms: panelling and paper
                paper, trim = q["paper"]
                In = Side(p, sd.ax, -sd.sg, sd.d - sd.sg * T)
                C_ = cells(-hw if n == "N" else -hd, hw if n == "N" else hd, y0 + .02, y0 + 3.66, [(a - .02, e + .02, u, v) for a, e, u, v in holes])
                P = []
                for a, e, u, v in C_:
                    if u < y0 + .5 and v > y0 + 1.0 or u < y0 + .5 < v:
                        k = min(v, y0 + .9)
                        P += [(rect(a, e, u, k), trim)] + ([(rect(a, e, k, v), paper)] if v > k else [])
                    else:
                        P.append((rect(a, e, u, v), paper))
                In.many(P, .014)
                In.relief([(rc((a + e) / 2, y0 + .93, e - a, .07), "wood_l") for a, e in _gaps(-hw if n == "N" else -hd, hw if n == "N" else hd, [h[:2] for h in holes if h[2] < y0 + .5])], .04)
                sd.relief([(rc(0, y1 - .14, 2 * face, .2), "stone_l")], .06) if f == 0 else None
                continue
            # the outside that is seen
            lo = _gaps(-face, face, [(-door / 2 - .24, door / 2 + .24)] if n == "S" and f == 0 else [])
            if f == 0:
                sd.relief([(rc((a + e) / 2, .3, e - a, .6), q["base"]) for a, e in lo], .07)
                sd.relief([(rc(0, 3.86, 2 * face + .12, .22 if n == "S" else .195), "timber" if q["timber"] else "stone_l")], .1)
                if q["base"] == "tile_d":       # brick courses
                    g = random.Random(ord(kind) + ord(n))
                    B = []
                    for a, e in lo:
                        for j in range(2):
                            x = a + .05 + .3 * j
                            while x < e - .5:
                                if g.random() < .6:
                                    B.append((rc(x + .22, .17 + .26 * j, .42, .2), g.choice(("tile", "rust"))))
                                x += .5
                    sd.many(B, .082)
                quoins(sd, face, .64, 3.7, "stone_l" if not q["timber"] else "stone", 1)
                if q["timber"]:             # beam ends below the overhanging storey
                    for i in range(9):
                        a = -face + .7 + (2 * face - 1.4) * i / 8
                        sd.box(a, 3.64, .16, .2, .16, "timber_d", .06)
                if n == "W" and not ne:
                    blind(sd, 3.9, .95, 2.6, 1.2, q["shut"])
                spots(sd, 11 + ord(kind) + ord(n), face, .7, 3.6, 3, "salmon_d" if key != "salmon" else "tile", wins[n, f] + [(0, 0, 3.2, 3.0)] * (n == "S") + ([(3.9, .95, 2.6, 1.6)] if not ne else []))
            else:
                if q["timber"]:
                    blinds = [(3.9, 5.0, 6.65, 1.1)] if n == "W" and not ne else []
                    frames(sd, face, wins[n, f] + blinds, 4.0, 7.12, 3)
                    for a, u, v, w in blinds:
                        blind(sd, a, u, v, w, q["shut"], "timber")
                elif kind == "E":
                    for a in ((-5.72, -3.52, -1.18, 1.18, 3.52, 5.72) if n == "S" else (-6.7, -3.15, .3, 1.8, 6.7)):     # flat pillars with capitals
                        sd.relief([(rc(a, 5.5, .3, 2.96), "cream_d")], .06)
                        sd.relief([(rc(a, 7.02, .44, .16), "stone_l"), (rc(a, 4.1, .42, .18), "stone_l")], .1)
                else:
                    quoins(sd, face, 4.0, 7.1, "stone_l", 2)
                if kind in "BC":                    # small blocks below the eaves
                    n_ = round(2 * face / .7)
                    sd.relief([(rc(-face + 2 * face * (i + .5) / n_, 7.04, .2, .16), "stone_l") for i in range(n_)], .14)
                    if kind == "B" and n == "W":
                        erker(sd, -3.6, q)
                spots(sd, 23 + ord(kind) + ord(n), face, 4.4, 7.0, 2, "salmon_d" if key != "salmon" else "tile", wins[n, f] + [(-3.6, 4, 7, 3.4)] * (kind == "B")) if not q["timber"] and kind != "E" else None
        # floors and the hole in the upper one
        fl = pivot(lv[f], f"Floor_{f}")
        if f == 0:
            pz = q["part"]
            flat(fl, chequer(-hw, hw, -hd, pz, q["floor"]) + planks(-hw, hw, pz, hd, 5, BOARDS, .6), .02)
            for e in (-1, 1):
                k = 1.9 if e < 0 else 1.6
                flat(fl, [(rect(-k / 2, k / 2, e * hd if e > 0 else -D / 2, D / 2 if e > 0 else -hd), "stone_d")], .02)
            col(lv[0], "Floor_0", (W, .1, D), (0, -.03, 0))
        else:
            keys = BOARDS
            flat(fl, planks(-hw, hw, -hd, hz0, 6, keys, .56) + planks(-hw if ne else hx1, hx0 if ne else hw, hz0, hz1, 7, keys, .56), 4.02)
            rim = hx0 if ne else hx1
            skin(fl, [([(rim, 3.7, hz0), (rim, 4.02, hz0), (rim, 4.02, hz1), (rim, 3.7, hz1)], "timber_l", (1 if ne else -1, 0, 0)),
                      ([(hx0, 3.7, hz0), (hx1, 3.7, hz0), (hx1, 4.02, hz0), (hx0, 4.02, hz0)], "timber_l", (0, 0, 1))])
            slab(lv[1], "Floor_1", W, (hx0, hx1, hz0, hz1), 4.0)
    # stairs and rooms
    cx, cz = (hx0 + hx1) / 2, (hz0 + hz1) / 2
    stair(pivot(lv[0], "Stair"), lv[0], cx, 0.0, cz, True, not ne, ne)
    x = hx0 - .07 if ne else hx1 + .07
    guard(pivot(lv[1], "Guard"), (x, hz0 + .06), (x, hz1 - .16), 4.0)
    col(lv[1], "Guard", (.1, 1.0, hz1 - hz0), (x, 4.5, cz))
    guard(pivot(lv[1], "Guard_Stair"), (hx0 + .08, hz0 - .07), (cx - .1, hz0 - .07), 4.0)
    col(lv[1], "Guard_Stair", (cx - hx0, 1.0, .1), ((cx + hx0) / 2, 4.5, hz0 - .07))
    paper, trim = q["paper"]
    if kind == "C":
        inner(lv[0], "Inner_0a", "z", q["part"], -hw, 1.7, .0, [-3.4], paper, trim)
    else:
        inner(lv[0], "Inner_0a", "z", q["part"], -hw if ne else hx1 + .06, hx0 - .06 if ne else hw, .0, [-2.6 if ne else 2.4], paper, trim)
    a, e = (-hw, hx0 - .14) if ne else (hx1 + .14, hw)
    inner(lv[1], "Inner_1a", "z", 1.2, a, e, 4.0, [e - 1.4] if ne else [a + 1.4], paper, trim)
    inner(lv[1], "Inner_1b", "x", q["flat"], -hd, 1.1, 4.0, [-1.0], paper, trim)
    roof(lv[2], kind, (hx0, hx1, hz0, hz1), pieces)
    NOTES["Town_House_" + kind] = (f"stair hole x {hx0:.2f}..{hx1:.2f} z {hz0:.2f}..{hz1:.2f}: Town_RoofStair stands at ({cx:.2f}, 4, {cz:.2f}), then Hatch, Guard_Stair and their COL_ go. "
                                   f"Plaster to swap: Mat_OldTown_{key}, _{key}_d. Pieces: " + ", ".join(f"{k} {v[0]:.1f}..{v[1]:.1f}" for d_ in pieces.values() for k, v in d_.items()) + (", Rail_SE: the corner x > 4.3, z < -5.4" if kind == "D" else ""))


def slab(p, name, W, hole, y):
    """Collision of a floor with the hole of the stair."""
    x0, x1, z0, z1 = hole
    for a, e, u, v in ((-W / 2, x0, z0, z1), (x1, W / 2, z0, z1), (-W / 2, W / 2, -D / 2, z0), (-W / 2, W / 2, z1, D / 2)):
        if e - a > .01 and v - u > .01:
            col(p, name, (e - a, .3, v - u), ((a + e) / 2, y - .15, (u + v) / 2))


def erker(sd, a, q):
    """Bay window on corbels with a small tiled roof."""
    w, o, k = 2.7, .62, q["trim"]
    solid(sd, a - w / 2, a + w / 2, 4.45, 4.95, o, q["plaster"], o=o)
    solid(sd, a - w / 2, a + w / 2, 6.65, 6.92, o, q["plaster"], o=o)
    solid(sd, a - w / 2, a + w / 2, 4.9, 6.7, o - .1, "glass_d", o=o - .1)
    for i in range(4):
        sd.box(a - w / 2 + .07 + (w - .14) * i / 3, 5.8, .14, 1.74, .14, k, o - .06)
    sd.box(a, 6.2, w - .1, .07, .1, k, o - .05)
    sd.box(a, 4.95, w + .14, .1, .14, "stone_l", o - .02)
    sd.on(sd.r).many([(rc(a, 5.55, .66, 1.1), "glow_window")], o - .082)
    for e in (-1, 1):
        sd.box(a + e * (w / 2 - .3), 4.25, .22, .4, .4, "stone_l", .2)
        sd.many([(rc(a + e * .86, 4.7, .5, .26), q["plaster"] + "_d")], o + .012)
    g, f = random.Random(4), []
    hi, lo = 7.12, 6.9
    for i in range(6):
        p, e = i / 6, (i + 1) / 6
        A = lambda t, x: a + (2 * t - 1) * x
        look = tuple(c_ + (1 if j == 1 else 0) for j, c_ in enumerate(sd.n))
        f.append(([sd.at(A(p, w / 2 - .2), hi, .0), sd.at(A(e, w / 2 - .2), hi, .0), sd.at(A(e, w / 2 + .14), lo, o + .14), sd.at(A(p, w / 2 + .14), lo, o + .14)], g.choice(("tile", "tile_l", "salmon_d")), look))
    for e in (-1, 1):
        f.append(([sd.at(a + e * (w / 2 - .2), hi, 0), sd.at(a + e * (w / 2 + .14), lo, 0), sd.at(a + e * (w / 2 + .14), lo, o + .14)], "tile_d", (0, 1, e) if sd.ax == "x" else (e, 1, 0)))
    skin(sd.r, f)


def roof(p, kind, hole, pieces):
    q = TYPES[kind]
    W, key = q["W"], q["plaster"]
    x0, x1, z0, z1 = hole
    S_ = sides(p, W)
    for n, sd in S_.items():
        skirt(p, sd, W / 2 if n in "NS" else D / 2, 31 + ord(n), n in "SW", "rust" if kind == "C" else "salmon_d")
        a0, a1 = (-W / 2, W / 2) if n in "NS" else (-D / 2 + .25, D / 2 - .25)
        if kind == "D":         # its south-eastern corner is a piece of its own
            a0, a1 = -5.4 if n == "E" else a0, 4.0 if n == "S" else a1
        parapet(p, sd, a0, a1, key, pieces[n], q["rail"], W)
    if kind == "D":             # the cable to the tram street leaves across this corner
        S_["S"].on(p).box(4.15, 8.46, .3, .92, .3, key, -.125)
        S_["S"].on(p).box(4.15, 8.96, .4, .1, .4, "stone_l", -.125)
        g = pivot(p, "Rail_SE")
        panel(g, S_["S"], 4.3, 5.76, q["rail"])
        panel(g, S_["E"], -6.76, -5.4, q["rail"])
        b(g, (.16, 1.0, .16), (5.875, 8.5, -6.875), "iron")
        c(g, .1, .12, (5.875, 9.04, -6.875), "brass", 6, r2=.03)
        S_["S"].col(p, "Rail_SE", 5.15, 8.45, 1.7, .9, .22, -.125)
        S_["E"].col(p, "Rail_SE", -6.2, 8.45, 1.6, .9, .22, -.125)
    # paving with a border, around the hole
    b0, bw, bd = "stone_d" if q["pave"][0] in ("salmon_d", "wood", "stone") else "cobble", W / 2 - .75, D / 2 - .75
    P = [(rect(-W / 2, W / 2, -D / 2, -bd), b0), (rect(-W / 2, -bw, -bd, D / 2 if q["stair"] == "NE" else z0), b0), (rect(bw, W / 2, -bd, z0 if q["stair"] == "NE" else D / 2), b0)]
    lay = (lambda a, e, u, v, s_: planks(a, e, u, v, s_, q["pave"], .55, "z")) if q["rail"] == "wood" else (lambda a, e, u, v, s_: paving(a, e, u, v, s_, q["pave"], 1.05))
    P += lay(-bw, bw, -bd, z0, 8)
    if q["stair"] == "NE":
        P += lay(-bw, x0, z0, bd, 9) + [(rect(-bw, x0, bd, D / 2), b0), (rect(x0, W / 2, z1, D / 2), b0), (rect(x1, W / 2, z0, z1), b0)]
    else:
        P += lay(x1, bw, z0, bd, 9) + [(rect(x1, bw, bd, D / 2), b0), (rect(-W / 2, x1, z1, D / 2), b0), (rect(-W / 2, x0, z0, z1), b0)]
    flat(p, P, 8.0)
    if q["rail"] != "wood":             # joints between the slabs
        J, nx, nz = [], round(2 * bw / 1.05), round((z0 + bd) / 1.05)
        J += [rc(-bw + 2 * bw * i / nx, (z0 - bd) / 2, .035, z0 + bd) for i in range(1, nx)] + [rc(0, -bd + (z0 + bd) * j / nz, 2 * bw, .035) for j in range(1, nz + 1)]
        u0, u1 = (-bw, x0) if q["stair"] == "NE" else (x1, bw)
        nx, nz = round((u1 - u0) / 1.05), round((bd - z0) / 1.05)
        J += [rc(u0 + (u1 - u0) * i / nx, (z0 + bd) / 2, .035, bd - z0) for i in range(1, nx)] + [rc((u0 + u1) / 2, z0 + (bd - z0) * j / nz, u1 - u0, .035) for j in range(1, nz)]
        flat(p, [(k, "tile_d" if q["pave"][0] == "salmon_d" else "stone_d" if kind == "D" else "cobble") for k in J], 8.0095)
    skin(p, [([(x0, 7.7, z0), (x1, 7.7, z0), (x1, 8, z0), (x0, 8, z0)], "stone_d", (0, 0, 1)), ([(x0, 7.7, z0), (x0, 7.7, z1), (x0, 8, z1), (x0, 8, z0)], "stone_d", (1, 0, 0)),
             ([(x1, 7.7, z0), (x1, 7.7, z1), (x1, 8, z1), (x1, 8, z0)], "stone_d", (-1, 0, 0)), ([(x0, 7.7, z1), (x1, 7.7, z1), (x1, 8, z1), (x0, 8, z1)], "stone_d", (0, 0, -1))])
    slab(p, "Floor_Roof", W, hole, 8.0)
    # moss and damp in the corners
    g = random.Random(ord(kind))
    M = []
    for x, z, R in ((-W / 2 + 1.1, -D / 2 + 1.0, .7), (W / 2 - 1.2, -D / 2 + 1.3, .55), (-W / 2 + 1.0, -3.6, .45)):
        M.append(([(x + math.cos(i * math.pi / 4) * R * g.uniform(.6, 1.1), z + math.sin(i * math.pi / 4) * R * g.uniform(.6, 1.1)) for i in range(8)], "ivy"))
    flat(p, M, 8.02)
    # the lid over the stair hole, goes when Town_RoofStair stands there
    h = pivot(p, "Hatch")
    flat(h, [(rect(x0, x1, z0, z0 + .22), "timber"), (rect(x0, x1, z1 - .22, z1), "timber"), (rect(x0, x0 + .22, z0 + .22, z1 - .22), "timber"), (rect(x1 - .22, x1, z0 + .22, z1 - .22), "timber")]
         + planks(x0 + .22, x1 - .22, z0 + .22, z1 - .22, 12, ("wood", "wood_l", "wood_d"), .42, "z"), 8.0)
    cx = (x0 + x1) / 2
    flat(h, [(rect(x0 + .1, x1 - .1, z - .06, z + .06), "iron") for z in (z0 + 1.1, z1 - 1.1)], 8.012)
    hoop(h, .13, .018, (cx, 8.004, z0 + .7), "brass", 8, 3)
    col(p, "Deck_Hatch", (x1 - x0, .3, z1 - z0), (cx, 7.85, (z0 + z1) / 2))


for _k, _w in (("A", 14.0), ("B", 14.0), ("C", 14.0), ("D", 12.0), ("E", 12.0)):
    building("Town_House_" + _k, (_w + 1.1, 9.0, 15.1), 6500, kind=_k)(house)


@building("Town_RoofStair", (3.8, 6.57, 5.67), 1100)
def Town_RoofStair(r):
    """Origin on the floor of L1, middle of the stair hole."""
    HX, HZ = STAIR[0] / 2, STAIR[1] / 2
    lv, top = pivot(r, "L1"), pivot(r, "Roof")
    stair(lv, lv, 0, 0.0, 0, False, True, True)
    # the hut: high in the south where people come out, low in the north
    key, zs, zn, ys, yn = "stone_l", -HZ + .02, HZ + .02, 6.4, 4.75
    line = lambda z: ys + (yn - ys) * (z - zs) / (zn - zs)
    for e in (-1, 1):
        x = e * (HX - .01)
        prism(top, [(zs, 4.0), (zs, line(zs)), (zn, line(zn)), (zn, 4.0)], .05, (x, 0, 0), "cream")
        col(top, "Hut_Side", (.1, 1.6, 2 * HZ), (x, 4.8, 0))
    S_ = Side(top, "z", -1, zs)
    solid(S_, -HX + .04, 0, 4.0, ys - .05, .1, "cream")
    solid(S_, 0, HX - .04, 6.2, ys - .05, .1, "cream")
    S_.relief([(rc(x, 5.12, .14, 2.24), "timber") for x in (-HX + .1, .02, HX - .1)] + [(rc(0, 6.24, 2 * HX, .16), "timber"), (rc(-HX / 2, 4.95, HX - .2, .1), "timber")], .05)
    S_.relief([(rc(-HX / 2, 5.55, .8, .8), "white")], .06)
    S_.many([(rc(-HX / 2, 5.55, .62, .62), "glow_window")], .072)
    S_.many([(rc(-HX / 2, 5.55, .05, .62), "white"), (rc(-HX / 2, 5.56, .62, .05), "white")], .084)
    col(top, "Hut_Front", (HX, 2.3, .1), (-HX / 2, 5.15, zs + .05))
    N_ = Side(top, "z", 1, zn)
    solid(N_, -HX, HX, 4.0, yn, .1, "cream")
    col(top, "Hut_Back", (2 * HX, 1.0, .1), (0, 4.5, zn - .05))
    W_ = Side(top, "x", -1, -HX - .04)
    W_.relief([(bar(zs + .1, 4.1, .4, line(.4) - .1, .13), "timber"), (rc(.4, (4 + line(.4)) / 2, .13, line(.4) - 4.05), "timber"), (rc(0, 4.08, 2 * HZ - .1, .14), "timber")], .04)
    # tiles
    g, f, n = random.Random(3), [], 5
    X = HX + .14
    for j in range(n):
        z0, z1 = zn + .12 - (2 * HZ + .34) * j / n, zn + .12 - (2 * HZ + .34) * (j + 1) / n
        for i in range(6):
            a, e = -X + 2 * X * i / 6, -X + 2 * X * (i + 1) / 6
            f.append(([(a, line(z0) + .1, z0), (e, line(z0) + .1, z0), (e, line(z1) + .04, z1), (a, line(z1) + .04, z1)], g.choice(("tile", "tile", "tile_l", "tile_d", "salmon_d")), (0, 1, 0)))
        f.append(([(-X, line(z0) + .1, z0), (X, line(z0) + .1, z0), (X, line(z0) + .02, z0), (-X, line(z0) + .02, z0)], "tile_d", (0, 0, 1)))
    skin(top, f)
    zs2 = zn + .12 - (2 * HZ + .34)
    for e in (-1, 1):
        s(top, (e * X, line(zn + .12) + .04, zn + .12), (e * X, line(zs2) + .02, zs2), .1, "timber", .16)
    b(top, (2 * X + .1, .16, .1), (0, line(zs2) + .0, zs2), "timber")
    c(top, .13, .26, (HX - .2, 6.02, zs - .2), "glow_amber", 6)
    s(top, (HX - .2, 6.1, zs - .2), (HX - .2, 6.3, zs), .05, "iron")
    NOTES["Town_RoofStair"] = "origin on the floor of L1 (y = 4) in the middle of the stair hole; its children L1 and Roof belong below those of the house"


# ---------------------------------------------------------------- shop fronts: back at z = +0.4 against the southern wall, 0.8 deep

def dark(key):
    return key + "_d" if key + "_d" in C else "timber"


FW = 5.85                       # half width: fits the houses of 12 and of 14 m


def bay(sd, r, a0, a1, key, back="timber_d", posts=2, goods=None, riser=.72, panes="glass", head=2.62):
    """Shop window: panelled riser, open display with posts, 0.45 deep."""
    c0, w = (a0 + a1) / 2, a1 - a0
    sd.relief([(rc(c0, riser / 2, w, riser), key)], .45)
    n = posts + 1
    sd.relief([(rc(a0 + w * (i + .5) / n, riser * .52, w / n - .22, riser * .56), dark(key)) for i in range(n)], .475, .44)
    sd.box(c0, riser + .03, w + .08, .08, .14, "stone_l", .44)
    sd.many([(rect(a0, a1, riser, head), back)], .2)
    skin(sd.r, [([sd.at(a, y, o) for y, o in ((riser, 0), (riser, .45), (head, .45), (head, 0))], key, (-1 if a == a0 else 1, 0, 0)) for a in (a0, a1)])
    for i in range(n + 1):
        sd.box(a0 + .07 + (w - .14) * i / n, (riser + head) / 2, .13, head - riser, .12, key, .4)
    sd.box(c0, head - .32, w - .1, .06, .07, key, .4)
    if panes:
        P = []
        for i in range(n):
            x, q = a0 + w * i / n + .2, min(.5, w / n * .3)
            P.append(([(x, riser + .15), (x + q * .5, riser + .15), (x + q * 1.7, head - .4), (x + q * 1.0, head - .4)], panes))
        sd.many(P, .385)
    if goods:
        goods(sd, a0 + .16, a1 - .16, riser + .07)
    sd.col(r, "Front", c0, 1.35, w, 2.7, .45, .225)


def fascia(sd, word, key, ink, size=.3, y=3.08, h=.62, trim=None):
    """Board with the name over the whole width."""
    sd.box(0, y, 2 * FW, h, .16, key, .3)
    sd.box(0, y + h / 2 + .03, 2 * FW + .14, .09, .28, trim or "stone_l", .265)
    sd.box(0, y - h / 2 - .02, 2 * FW + .06, .06, .22, trim or "stone_l", .3)
    if word:
        text(sd.r, word, sd.at(0, y, .38), sd.n, size, ink, .27)
    for e in (-1, 1):
        sd.box(e * (FW - .12), 2.68, .2, .26, .3, trim or key, .24)


def awning(sd, a0, a1, keys, y=2.74, drop=.42, n=None, o0=.36):
    """Striped cloth with a scalloped edge."""
    n, f = n or round((a1 - a0) / .42), []
    look = (0, 1, sd.sg)
    for i in range(n):
        p, e, k = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n, keys[i % 2]
        f.append(([sd.at(p, y, o0), sd.at(e, y, o0), sd.at(e, y - drop, .78), sd.at(p, y - drop, .78)], k, look))
        f.append(([sd.at(p, y - drop, .78), sd.at(e, y - drop, .78), sd.at(e, y - drop - .13, .79), sd.at((p + e) / 2, y - drop - .2, .79), sd.at(p, y - drop - .13, .79)], k, sd.n))
    f.append(([sd.at(a0, y - .02, o0), sd.at(a1, y - .02, o0), sd.at(a1, y - drop - .02, .78), sd.at(a0, y - drop - .02, .78)], keys[0], (0, -1, 0)))
    skin(sd.r, f)
    for a in (a0, a1):
        s(sd.r, sd.at(a, y - .0, o0 - .1), sd.at(a, y - drop + .0, .78), .04, "iron")


def hanger(sd, a, y, board="timber", key=None):
    """Bracket with a board that hangs across the street, seen from the west."""
    s(sd.r, sd.at(a, y, .1), sd.at(a, y, .78), .05, "iron")
    s(sd.r, sd.at(a, y - .3, .36), sd.at(a, y, .6), .04, "iron")
    sd.box(a, y - .36, .06, .6, .36, board, .58)
    return Side(sd.r, "x", -1, sd.at(a, 0, 0)[0] - .03), sd.at(a, 0, .58)[2], y - .36


def lamp(sd, a, y, o=.44):
    """Lantern on an arm, o: the face it is fixed to."""
    sd.box(a, y + .24, .08, .06, .26, "iron", o + .12)["held"] = True
    c(sd.r, .08, .24, sd.at(a, y, o + .2), "glow_amber", 6, r2=.11)["held"] = True
    c(sd.r, .13, .1, sd.at(a, y + .16, o + .2), "iron", 6, r2=.04)["held"] = True


def front(name, budget=1500):
    return building("Town_Front_" + name, (2 * FW + .14, 3.5, .8), budget)


def shop(r):
    return Side(r, "z", -1, .4)


@front("Bakery")
def Town_Front_Bakery(r):
    sd, g = shop(r), random.Random(2)

    def bread(sd, a0, a1, y):
        for row, (o, up) in enumerate(((.33, 0), (.26, .62))):
            if row:
                sd.box((a0 + a1) / 2, y + .55, a1 - a0, .05, .12, "wood_l", .27)
            n = round((a1 - a0) / .42)
            for i in range(n):
                a, k = a0 + (a1 - a0) * (i + .5) / n, g.random()
                rad = (.17, .11, .08) if k < .5 else (.1, .13, .07) if k < .8 else (.13, .08, .07)
                bev.blob("p", rad, sd.at(a, y + up + rad[1] * .8 + (.03 if row else 0), o), ms(("leaf_d leaf leaf_l", "wood_d wood wood_l", "wood leaf_l cream")[i % 3]), sd.r, seed=i + 9 * row, subdiv=1, jit=.06)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "salmon", "glow_window", 2, bread, panes=None)
        awning(sd, a0, a1, ("awning_r", "awning_w"))
    fascia(sd, "BAKERY", "timber", "brass_l", .34)
    b_, z, y = hanger(sd, -1.5, 2.72 + .6, "cream")
    b_.many([(disc(z, y + .02, .15, 8), "leaf"), ], .012)
    b_.many([(disc(z + e * .06, y + .04, .045, 5), "cream") for e in (-1, 1)], .024)


@front("Clock")
def Town_Front_Clock(r):
    sd = shop(r)

    def clocks(sd, a0, a1, y):
        for i in range(6):
            a, h, R = a0 + (a1 - a0) * (i + .5) / 6, y + (1.05, .7, 1.2)[i % 3], (.2, .27, .17)[i % 3]
            sd.relief([(disc(a, h, R, 9), ("brass", "timber_l", "verdigris")[i % 3])], .27, .19)
            sd.many([(disc(a, h, R * .78, 9), "cream")], .285)
            sd.many([(bar(a, h, a + R * .5 * math.cos(i), h + R * .5 * math.sin(i), .03), "black"), (bar(a, h, a - R * .2, h + R * .6, .025), "black")], .297)
        for i in range(3):
            a = a0 + (a1 - a0) * (i + .5) / 3
            sd.box(a, y + .19, .24, .36, .14, "wood", .3)
            sd.many([(disc(a, y + .24, .085, 8), "glow_clock")], .385)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "green", "timber_d", 2, clocks)
    fascia(sd, None, "green_d", "brass_l", trim="brass")
    for x, w_ in ((-3.6, "CLOCKS"), (3.6, "REPAIRS")):
        text(r, w_, sd.at(x, 3.08, .38), sd.n, .3, "brass_l", .27)
    # the great clock over the door
    sd.relief([(disc(0, 3.0, .5, 14), "brass")], .52, .3)
    sd.many([(disc(0, 3.0, .41, 14), "glow_clock")], .535)
    sd.many([(bar(math.cos(i * math.pi / 6) * .32, 3 + math.sin(i * math.pi / 6) * .32, math.cos(i * math.pi / 6) * .38, 3 + math.sin(i * math.pi / 6) * .38, .04), "black") for i in range(12)], .55)
    sd.many([(bar(0, 3, .16, 3.14, .055), "black"), (bar(0, 3, -.02, 3.31, .04), "black")], .565)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        awning(sd, a0, a1, ("green", "awning_w"), drop=.36)
    lamp(sd, -1.4, 2.0)


@front("Dolls")
def Town_Front_Dolls(r):
    sd = shop(r)

    def dolls(sd, a0, a1, y):
        for i in range(4):
            a, k, up = a0 + (a1 - a0) * (i + .5) / 4, ("red_l", "dove", "mustard", "sage", "velvet")[i], .28 if i % 2 else 0
            if up:
                sd.box(a, y + .14, .34, .28, .16, "wood_l", .31)
            rev(sd.r, [(0, .17), (.4, .06)], sd.at(a, y + up, .32), k, 6)
            rev(sd.r, [(.38, .06), (.5, .115), (.64, .05)], sd.at(a, y + up, .32), "cream", 5)
            rev(sd.r, [(.52, .13), (.67, .04)], sd.at(a, y + up, .305), ("timber", "leaf", "leaf_l")[i % 3], 5)
            for e in (-1, 1):
                sd.on(sd.r).box(a + e * .12, y + up + .25, .06, .2, .06, "cream", .34)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "velvet", "cream_d", 2, dolls, panes=None)
        # curtains drawn aside
        w = (a1 - a0) / 3
        sd.many([([(a0 + w * i + e0, 2.6), (a0 + w * i + e0 + sg * .42, 2.6), (a0 + w * i + e0 + sg * .1, 1.5), (a0 + w * i + e0, 1.2)], "salmon") for i in range(3) for e0, sg in ((.13, 1), (w - .13, -1))], .36)
        awning(sd, a0, a1, ("salmon", "cream"), drop=.38)
    fascia(sd, "DOLL DOCTOR", "velvet_d", "cream", .3, trim="cream_d")
    b_, z, y = hanger(sd, -1.5, 3.3, "white")
    b_.many([(rc(z, y, .24, .08), "red"), (rc(z, y + .08, .08, .08), "red"), (rc(z, y - .08, .08, .08), "red")], .012)


@front("Pub")
def Town_Front_Pub(r):
    sd = shop(r)
    for a0, a1 in ((-4.95, -1.32), (1.32, 4.95)):
        bay(sd, r, a0, a1, "timber_l", "glow_window", 2, None, riser=.9, panes=None, head=2.76)
        n = 9            # leaded panes
        sd.many([(bar(a0 + (a1 - a0) * i / n, .95, a0 + (a1 - a0) * (i + 1) / n, 2.3, .035), "timber_d") for i in range(n)], .222)
        sd.many([(bar(a0 + (a1 - a0) * i / n, 2.3, a0 + (a1 - a0) * (i + 1) / n, .95, .035), "timber_d") for i in range(n)], .234)
        g = random.Random(6)
        for i in range(6):
            a = a0 + .35 + (a1 - a0 - .7) * i / 5
            c(r, .06, .24, sd.at(a, 1.09, .32), ("ivy", "leaf", "cream", "green")[i % 4], 5)
            c(r, .025, .14, sd.at(a, 1.27, .32), ("ivy", "leaf", "cream", "green")[i % 4], 4)
        s_ = 1 if a0 > 0 else -1
        for q, (a, y, o) in enumerate(((s_ * 5.42, 0, .42), (s_ * 5.42, .8, .42))):       # barrels at the corner
            if q and s_ > 0:
                continue
            rev(r, [(0, .27), (.4, .34), (.8, .27)], sd.at(a, y, o), "wood wood_l", 9)
            for h in (.14, .62):
                rev(r, [(h, .312), (h + .08, .33 if h < .4 else .305)], sd.at(a, y, o), "iron", 9)
        sd.col(r, "Barrel", s_ * 5.42, .7 if s_ < 0 else .4, .64, 1.4 if s_ < 0 else .8, .64, .4)
    fascia(sd, "TAVERN", "timber_d", "brass_l", .36, trim="timber")
    for e in (-1, 1):
        lamp(sd, e * 1.4, 1.9)
    # the ox on his board
    b_, z, y = hanger(sd, -1.75, 3.34, "red_d")
    b_.many([([(z - .1, y + .06), (z + .1, y + .06), (z + .06, y - .16), (z - .06, y - .16)], "brass")], .012)
    b_.many([([(z + e * .09, y + .05), (z + e * .16, y + .1), (z + e * .15, y + .2), (z + e * .08, y + .1)], "cream") for e in (-1, 1)], .024)


@front("Print")
def Town_Front_Print(r):
    sd, g = shop(r), random.Random(5)

    def sheets(sd, a0, a1, y):
        s(sd.r, sd.at(a0, y + 1.5, .3), sd.at(a1, y + 1.5, .3), .025, "iron")
        n = round((a1 - a0) / .55)
        P, L = [], []
        for i in range(n):
            a, w, h = a0 + (a1 - a0) * (i + .5) / n, g.uniform(.34, .42), g.uniform(.5, .62)
            P.append((rc(a, y + 1.5 - h / 2, w, h), "paper" if i % 3 else "red_l"))
            L += [(rc(a, y + 1.4, w * .7, .08), "black")] + [(rc(a, y + 1.4 - .12 * j, w * .7, .03), "cobble_d") for j in range(1, 4)]
        sd.many(P, .31)
        sd.many(L, .325)
        for i in range(4):
            a = a0 + (a1 - a0) * (i + .5) / 4
            sd.box(a, y + .1 + .05 * (i % 2), .42, .2 + .1 * (i % 2), .16, ("paper", "cream_d")[i % 2], .31, rot_y=g.uniform(-6, 6))
            sd.box(a, y + .1, .06, .24 + .14 * (i % 2), .18, "red", .31)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "blue", "dove_d", 2, sheets, panes=None)
        awning(sd, a0, a1, ("blue", "awning_w"), drop=.36)
    fascia(sd, "PRINTER", "blue_d", "paper", .34)
    b_, z, y = hanger(sd, -1.5, 3.3, "paper")
    b_.many([(bar(z - .1, y - .18, z - .1, y + .18, .06), "black"), (bar(z - .1, y + .16, z + .1, y + .16, .06), "black"), (bar(z + .1, y + .16, z + .1, y, .06), "black"), (bar(z - .1, y, z + .1, y, .06), "black")], .012)


@front("Pharmacy")
def Town_Front_Pharmacy(r):
    sd = shop(r)

    def bottles(sd, a0, a1, y):
        keys = ("verdigris", "leaf", "blue", "red_l", "ceramic", "brass", "ivy")
        for row in (0, 1):
            up = .62 * row
            if row:
                sd.box((a0 + a1) / 2, y + .56, a1 - a0, .05, .14, "white", .27)
            n = 6
            for i in range(n):
                a, h, k = a0 + (a1 - a0) * (i + .5) / n, (.3, .22, .36)[(i + row) % 3], keys[(i * 3 + row) % 7]
                rev(sd.r, [(0, .1), (h * .62, .1), (h * .78, .04), (h, .04)], sd.at(a, y + up + (.03 if row else 0), .3 if row == 0 else .27), k, 5)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "sage", "cream", 2, bottles, panes=None)
        awning(sd, a0, a1, ("awning_w", "sage"), drop=.36)
    fascia(sd, "PHARMACY", "white", "green_d", .34, trim="sage_d")
    for a in (-4.6, 4.6):
        sd.relief([([(a - .07, 2.86), (a + .07, 2.86), (a + .07, 3.01), (a + .22, 3.01), (a + .22, 3.15), (a + .07, 3.15), (a + .07, 3.3), (a - .07, 3.3), (a - .07, 3.15), (a - .22, 3.15), (a - .22, 3.01), (a - .07, 3.01)], "verdigris")], .42, .37)
    b_, z, y = hanger(sd, -1.5, 3.3, "white")
    b_.many([(rc(z, y, .26, .09), "green"), (rc(z, y + .09, .09, .09), "green"), (rc(z, y - .09, .09, .09), "green")], .012)


@front("Flowers", 1700)
def Town_Front_Flowers(r):
    sd, g = shop(r), random.Random(8)

    def pots(sd, a0, a1, y):
        for i in range(6):
            a = a0 + (a1 - a0) * (i + .5) / 6
            c(sd.r, .08, .2, sd.at(a, y + .1, .31), "tile_l", 6, r2=.11)
            bev.blob("p", (.17, .2, .1), sd.at(a, y + .36 + .08 * (i % 2), .3), ms("ivy_d ivy " + ("red_l", "leaf_l", "cream", "salmon")[i % 4]), sd.r, seed=i, subdiv=1)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        bay(sd, r, a0, a1, "sage_d", "ivy_d", 2, pots, panes=None)
        awning(sd, a0, a1, ("green", "awning_w"), drop=.36)
        for i in range(5):              # buckets on the pavement
            a = a0 + .5 + (a1 - a0 - 1.0) * i / 4
            c(r, .1, .28, sd.at(a, .14, .63), ("steel", "tile_l", "steel")[i % 3], 7, r2=.13)
            bev.blob("p", (.2, .2, .15), sd.at(a, .42, .63), ms("ivy_d ivy " + ("mustard", "red_l", "white", "leaf", "salmon")[(i + (a0 > 0)) % 5]), r, seed=20 + i, subdiv=1)
            k = ("leaf_l", "red", "cream", "leaf", "salmon")[(i + (a0 > 0)) % 5]
            leaves(sd, [(a + g.uniform(-.17, .17), .5 + g.uniform(-.1, .12)) for _ in range(7)], [k], i, .08, (.76, .78))
    fascia(sd, "FLOWERS", "cream", "green_d", .34, trim="sage")
    ends = [(e * g.uniform(4.6, 5.8), g.uniform(2.75, 3.45)) for e in (-1, 1) for _ in range(26)]
    leaves(sd, ends, ["ivy", "ivy_d", "leaf", "ivy"], 4, .17, (.4, .46))


@front("Plain_A")
def Town_Front_Plain_A(r):
    """Where people live: a tiled porch over the door, long flower beds below the windows."""
    sd, g = shop(r), random.Random(9)
    f = []
    for i in range(6):
        p, e = i / 6, (i + 1) / 6
        A = lambda t, w: (2 * t - 1) * w
        for j in range(2):
            y0, y1, o0, o1 = 3.5 - .28 * j, 3.22 - .28 * j, .06 + .36 * j, .42 + .36 * j
            f.append(([sd.at(A(p, 1.75), y0, o0), sd.at(A(e, 1.75), y0, o0), sd.at(A(e, 1.75), y1 + .03, o1), sd.at(A(p, 1.75), y1 + .03, o1)], g.choice(("tile", "tile_l", "tile_d", "salmon_d")), (0, 1, -1)))
    for j in range(2):
        f.append(([sd.at(x, y, .42 + .36 * j) for x, y in ((-1.75, 3.25 - .28 * j), (1.75, 3.25 - .28 * j), (1.75, 3.21 - .28 * j), (-1.75, 3.21 - .28 * j))], "tile_d", sd.n))
    f.append(([sd.at(-1.75, 3.46, .06), sd.at(1.75, 3.46, .06), sd.at(1.75, 2.93, .76), sd.at(-1.75, 2.93, .76)], "timber", (0, -1, 0)))
    skin(r, f)
    for e in (-1, 1):
        s(r, sd.at(e * 1.6, 3.4, .06), sd.at(e * 1.6, 2.92, .7), .12, "timber")
        s(r, sd.at(e * 1.6, 2.2, .06), sd.at(e * 1.6, 2.95, .62), .1, "timber")
        sd.box(e * 1.6, 2.75, .12, 1.3, .1, "timber", .1)
        a0, a1 = sorted((e * 1.7, e * (FW + .07)))
        c0, w = (a0 + a1) / 2, a1 - a0
        sd.box(c0, .2, w, .4, .5, "stone", .3)
        sd.box(c0, .43, w - .02, .08, .58, "stone_l", .3)
        sd.box(c0, .47, w - .2, .06, .38, "soil", .3)
        for i in range(11):
            a = a0 + .3 + (w - .6) * i / 10
            bev.blob("p", (.24, g.uniform(.16, .27), .2), sd.at(a, .6, .3 + g.uniform(-.05, .05)), ms("ivy_d ivy " + ("ivy", "leaf", "grass")[i % 3]), r, seed=i + 40, subdiv=1)
        leaves(sd, [(g.uniform(a0 + .2, a1 - .2), g.uniform(.55, .85)) for _ in range(26)], ["red_l", "leaf_l", "cream", "salmon"], 5 + e, .1, (.42, .54))
        leaves(sd, [(g.uniform(a0 + .2, a1 - .2), g.uniform(.2, .42)) for _ in range(12)], ["ivy", "leaf"], 7 + e, .16, (.62, .66))
        sd.col(r, "Bed", c0, .25, w, .5, .58, .3)
    lamp(sd, 1.36, 1.8, .0)
    sd.box(-1.42, 1.35, .3, .4, .14, "red", .1)["held"] = True             # letter box
    sd.many([(rc(-1.42, 1.44, .2, .04), "black")], .182)
    sd.relief([(rc(-1.42, 1.95, .3, .22), "blue_d")], .06)
    sd.many([(bar(-1.5, 1.88, -1.5, 2.02, .03), "white"), (bar(-1.42, 1.88, -1.34, 2.02, .03), "white"), (bar(-1.42, 1.88, -1.34, 1.88, .03), "white")], .072)


@front("Plain_B")
def Town_Front_Plain_B(r):
    """A shop that closed long ago: shutters down, posters, a sign with letters missing."""
    sd, g = shop(r), random.Random(12)
    for a0, a1 in ((-FW, -1.32), (1.32, FW)):
        c0, w = (a0 + a1) / 2, a1 - a0
        sd.relief([(rc(c0, .2, w, .4), "stone_d")], .4)
        f, up = [], .4
        n = 11
        for i in range(n):
            y0, y1 = up + (2.7 - up) * i / n, up + (2.7 - up) * (i + 1) / n
            f.append(([sd.at(a0 + .1, y0, .3), sd.at(a1 - .1, y0, .3), sd.at(a1 - .1, y1 - .03, .335), sd.at(a0 + .1, y1 - .03, .335)], "steel", sd.n))
            f.append(([sd.at(a0 + .1, y1 - .03, .335), sd.at(a1 - .1, y1 - .03, .335), sd.at(a1 - .1, y1, .3), sd.at(a0 + .1, y1, .3)], "steel_d", (0, 1, 0)))
        skin(r, f)
        for a in (a0 + .11, a1 - .11):
            sd.box(a, 1.38, .22, 2.76, .42, "timber_l", .21)
        P = [(c0 - .9, 1.55, .6, .84, "paper"), (c0 - .15, 1.45, .55, .75, "mustard"), (c0 + .85, 1.6, .66, .9, "red_l")]
        for i, (a, y, u, v, k) in enumerate(P):
            t = g.uniform(-.05, .05)
            q = [(a + x * math.cos(t) - z * math.sin(t), y + x * math.sin(t) + z * math.cos(t)) for x, z in ((-u / 2, -v / 2), (u / 2, -v / 2 + (.14 if i == 0 else 0)), (u / 2, v / 2), (-u / 2, v / 2))]
            sd.many([(q, k)], .35)
            sd.many([(rc(a, y + v * .3, u * .7, .1), "black"), (disc(a, y - .05, u * .25, 6, .3), "velvet" if k != "red_l" else "cream"), (rc(a, y - v * .36, u * .6, .04), "black")], .362)
        sd.col(r, "Front", c0, 1.35, w, 2.7, .42, .21)
    fascia(sd, None, "dove_d", "cream_d", trim="timber_l")
    text(r, "GR CER ", sd.at(.2, 3.08, .38), sd.n, .34, "cream_d", .2)
    # the bare frame of the awning, a rag still on it
    for a in (1.5, 3.55, 5.6):
        s(r, sd.at(a, 2.72, .3), sd.at(a, 2.4, .77), .04, "iron")
    s(r, sd.at(1.5, 2.4, .77), sd.at(5.6, 2.4, .77), .05, "iron")
    skin(r, [([sd.at(1.5, 2.735, .32), sd.at(2.9, 2.735, .32), sd.at(2.4, 2.43, .76), sd.at(1.5, 2.43, .76)], "sage", (0, 1, -1)), ([sd.at(1.5, 2.43, .785), sd.at(2.3, 2.43, .785), sd.at(2.0, 2.05, .79), sd.at(1.7, 2.2, .79)], "sage_d", sd.n)])
    sd.box(-4.9, .25, .6, .5, .34, "wood_l", .6)
    sd.box(-4.9, .27, .62, .09, .36, "wood_d", .6)


# ---------------------------------------------------------------- small parts

@building("Town_Balcony", (2.6, 1.46, 1.16), 600)
def Town_Balcony(r):
    """Back at z = +0.5. The floor is 0.42 above the origin."""
    sd = Side(r, "z", -1, .5)
    sd.box(0, .36, 2.6, .12, 1.0, "stone_l", .5)
    for e in (-1, 1):
        prismx = [(.5, .3), (-.3, .3), (-.3, .2), (.2, .0), (.5, .0)]
        prism(r, prismx, .11, (e * .95, 0, 0), "stone")
    P = [sd.at(-1.22, 0, .02), sd.at(-1.22, 0, .92), sd.at(1.22, 0, .92), sd.at(1.22, 0, .02)]
    for p, e in zip(P, P[1:]):
        for y, w in ((1.36, .07), (.52, .045)):
            s(r, (p[0], y, p[2]), (e[0], y, e[2]), w, "iron")
        L = (Vector(e) - Vector(p)).length
        n = round(L / .2)
        for i in range(0, n):
            q = Vector(p).lerp(Vector(e), i / n)
            s(r, (q.x, .42 if i == 0 else .52, q.z), (q.x, 1.36, q.z), .05 if i == 0 else .028, "iron")
    g = random.Random(3)
    sd.box(0, 1.17, 1.9, .2, .2, "wood_d", 1.0)
    for i in range(6):
        bev.blob("p", (.17, .15, .11), sd.at(-.8 + .32 * i, 1.31, .99), ms("ivy_d ivy " + ("red_l", "salmon")[i % 2]), r, seed=i, subdiv=1, jit=.08)
    leaves(sd, [(g.uniform(-.9, .9), g.uniform(1.0, 1.25)) for _ in range(12)], ["ivy", "red_l", "leaf_l"], 3, .12, (1.09, 1.11))


def creeper(r, w, h, seed, keys, runs, n):
    """Vine on a wall behind it (z = +0.15): stems and leaves in the shape of a fan."""
    sd, g, P = Side(r, "z", -1, .15), random.Random(seed), []
    for a0, a1, top in runs:
        pts, k = [], 5
        for i in range(k + 1):
            t = i / k
            pts.append((a0 + (a1 - a0) * t ** 1.4 + (g.uniform(-.1, .1) if 0 < i < k else 0), top * t))
        for p, e in zip(pts, pts[1:]):
            s(r, sd.at(p[0], p[1], .03), sd.at(e[0], e[1], .03), .055, "timber_l")
        for i in range(round(n * top / h / len(runs))):
            t = min(1, g.random() ** .8)
            j = min(k - 1, int(t * k))
            q = t * k - j
            x, y = pts[j][0] + (pts[j + 1][0] - pts[j][0]) * q, pts[j][1] + (pts[j + 1][1] - pts[j][1]) * q
            sp = .18 + .42 * t
            P.append((max(-w / 2 + .15, min(w / 2 - .15, x + g.gauss(0, sp))), max(.18, min(h - .18, y + g.gauss(0, .22)))))
    P.sort(key=lambda q: q[1])
    leaves(sd, P, keys, seed, .23, (.05, .2))


@building("Town_Ivy_A", (2.8, 3.7, .3), 600, centre=False)
def Town_Ivy_A(r):
    creeper(r, 2.8, 3.7, 4, ["ivy", "ivy_d", "ivy", "leaf", "leaf_l"], ((-.1, -1.0, 3.2), (0, .1, 3.6), (.1, 1.0, 2.7)), 270)


@building("Town_Ivy_B", (4.4, 3.0, .3), 600, centre=False)
def Town_Ivy_B(r):
    creeper(r, 4.4, 3.0, 11, ["leaf", "leaf_d", "red", "tile_l", "leaf_l"], ((-.6, -1.9, 2.7), (-.4, -.5, 2.9), (.2, .9, 2.4), (.4, 1.9, 1.8)), 245)


def bricks(sd, L, y0, y1, seed, share=.4):
    g, P = random.Random(seed), []
    n = round((y1 - y0) / .16)
    for j in range(n):
        a = -L + (.17 if j % 2 else 0)
        while a < L - .1:
            e = min(a + .32, L)
            if g.random() < share and e - a > .12:
                P.append((rect(a + .02, e - .02, y0 + .16 * j + .015, y0 + .16 * (j + 1) - .015), g.choice(("tile", "tile_l", "tile_d"))))
            a += .34
    sd.relief(P, .015)


@building("Town_Chimney_A", (1.24, 2.3, .94), 600)
def Town_Chimney_A(r):
    b(r, (1.0, 1.6, .7), (0, .8, 0), "salmon_d")
    b(r, (1.14, .16, .84), (0, .08, 0), "stone_d")
    bricks(Side(r, "z", -1, -.35), .5, .2, 1.5, 1)
    bricks(Side(r, "x", -1, -.5), .35, .2, 1.5, 2)
    b(r, (1.12, .1, .82), (0, 1.58, 0), "tile_d")
    b(r, (1.24, .12, .94), (0, 1.69, 0), "stone_l")
    for x, h in ((-.27, .5), (.27, .4)):
        rev(r, [(0, .17), (h - .1, .13), (h - .1, .17), (h, .17), (h, .11), (.1, .1)], (x, 1.74, 0), "tile_l tile_d char", 8, lambda k, i: 2 if k > 3 else 1 if k == 2 else 0)
    col(r, "Chimney", (1.1, 1.7, .8), (0, .85, 0))


@building("Town_Chimney_B", (.9, 1.95, .9), 600)
def Town_Chimney_B(r):
    b(r, (.9, .5, .9), (0, .25, 0), "cream")
    b(r, (.94, .08, .94), (0, .53, 0), "stone_l")
    c(r, .2, 1.0, (0, 1.05, 0), "verdigris", 8)
    for y in (.72, 1.3):
        c(r, .225, .07, (0, y, 0), "verdigris_d", 8)
    for i in range(3):
        a = 2 * math.pi * i / 3
        s(r, (math.cos(a) * .17, 1.5, math.sin(a) * .17), (math.cos(a) * .17, 1.76, math.sin(a) * .17), .035, "iron")
    c(r, .34, .2, (0, 1.82, 0), "verdigris verdigris_d", 8, r2=.03)
    rev(r, [(-.05, .0), (0, .05), (.05, 0)], (0, 1.92, 0), "brass", 5)
    bricks(Side(r, "z", -1, -.45), .42, .06, .4, 5, .8)
    col(r, "Chimney", (.9, 1.6, .9), (0, .8, 0))


def tiles(r, sd, a0, a1, y0, o0, y1, o1, seed, rows=4, n=6, lift=.035, taper_=(0, 0)):
    """Slope of tiles from (y0, o0) at the ridge down to (y1, o1), rows overlap."""
    g, f = random.Random(seed), []
    for j in range(rows):
        t0, t1 = j / rows, (j + 1) / rows
        p0, p1 = (y0 + (y1 - y0) * t0, o0 + (o1 - o0) * t0), (y0 + (y1 - y0) * t1, o0 + (o1 - o0) * t1)
        A = lambda q, t: (a0 + taper_[0] * (1 - t)) + ((a1 - taper_[1] * (1 - t)) - (a0 + taper_[0] * (1 - t))) * q
        i, k0 = 0, None
        while i < n:
            q = min(n - i, g.choice((1, 1, 2)))
            k0 = k = g.choice([x for x in ("tile", "tile", "tile_d", "tile_l", "salmon_d") if x != k0])
            f.append(([sd.at(A(i / n, t0), p0[0], p0[1]), sd.at(A((i + q) / n, t0), p0[0], p0[1]), sd.at(A((i + q) / n, t1), p1[0] + lift, p1[1]), sd.at(A(i / n, t1), p1[0] + lift, p1[1])], k,
                      tuple(c_ + (1 if h == 1 else 0) for h, c_ in enumerate(sd.n))))
            i += q
        f.append(([sd.at(A(0, t1), p1[0] + lift, p1[1]), sd.at(A(1, t1), p1[0] + lift, p1[1]), sd.at(A(1, t1), p1[0] - .02, p1[1]), sd.at(A(0, t1), p1[0] - .02, p1[1])], "tile_d", sd.n))
    return skin(r, f)


def mock(sd, a, y0, y1, w, trim="white", shut=None, lit=False, box=None):
    """Window that is only drawn on a wall."""
    h, y = y1 - y0, (y0 + y1) / 2
    sd.relief([(rc(a, y, w + .2, h + .2), trim)], .05)
    sd.many([(rc(a, y, w, h), "glow_window" if lit else "glass_d")], .062)
    f = [(rc(a, y, .05, h), trim), (rc(a, y0 + h * .64, w, .05), trim)]
    sd.many(f, .085)
    if not lit:
        q = w * .3
        sd.many([([(a - w / 2 + .05, y0 + .05), (a - w / 2 + .05 + q * .7, y0 + .05), (a - .06, y0 + h * .6), (a - .06 - q * .6, y0 + h * .6)], "glass")], .073)
    sd.box(a, y0 - .12, w + .3, .08, .16, "stone_l", .07)
    if shut:
        sd.relief([(rc(a + e * (w / 2 + .1 + w * .16), y, w * .3, h + .1), shut) for e in (-1, 1)], .06)
        sd.many([(rc(a + e * (w / 2 + .1 + w * .16), y0 + h * k, w * .2, h * .28), shut + "_d") for e in (-1, 1) for k in (.25, .72)], .072)
    if box:
        flowerbox(sd, a, y0 - .08, w + .1, box, int(a * 9 + y0))


@building("Town_Dormer", (2.3, 2.1, 1.8), 600)
def Town_Dormer(r):
    """Little gable with a window to the south, it stands on a flat roof or in a slope."""
    prismz(r, [(-.9, 0), (.9, 0), (.9, 1.15), (0, 1.9), (-.9, 1.15)], -.72, .84, "cream")
    sd = Side(r, "z", -1, -.72)
    mock(sd, 0, .35, 1.2, .8, "white", "green")
    sd.relief([(bar(-1.0, 1.08, 0, 1.92, .14), "timber"), (bar(1.0, 1.08, 0, 1.92, .14), "timber"), (rc(0, .07, 1.8, .14), "timber"), (rc(0, 1.55, .12, .5), "timber")], .06)
    for sg in (-1, 1):
        E = Side(r, "x", sg, 0)
        tiles(r, E, -.9, .9, 2.06, 0, 1.06, 1.13, 5 + sg, 4, 4)
    E = Side(r, "x", -1, -.9)
    E.relief([(rc(-.62, .55, .14, 1.0), "timber"), (rc(.72, .55, .14, 1.0), "timber"), (rc(.05, .1, 1.5, .14), "timber")], .04)
    b(r, (.16, .1, 1.8), (0, 2.07, 0), "tile_d")
    col(r, "Dormer", (1.8, 1.6, 1.56), (0, .8, .06))


# ---------------------------------------------------------------- bridges: along z, the roofs begin at |z| = gap / 2

def bridge(r, gap, seed, truss):
    """The walk lies 4 cm over the roofs and rests on them for 1.2 m at each end; what is lower stays between the tiled skirts."""
    Y, half, G = truss, gap / 2 + 1.2, gap / 2          # Y: height of the roofs over the origin
    g, f = random.Random(seed), []
    n, z = round(2 * half / .36), -half
    d = 2 * half / n
    for i in range(n):
        k, e0, e1 = ("wood", "wood_l", "wood_d", "wood", "bleach")[g.randrange(5)], 1.2 - g.uniform(0, .06), 1.2 - g.uniform(0, .06)
        z0, z1 = -half + d * i, -half + d * (i + 1) - .025
        T_, B_ = [(-e0, Y + .04, z0), (e1, Y + .04, z0), (e1, Y + .04, z1), (-e0, Y + .04, z1)], [(-e0, Y + .003, z0), (e1, Y + .003, z0), (e1, Y + .003, z1), (-e0, Y + .003, z1)]
        f += [(T_, k, (0, 1, 0)), ([B_[0], B_[1], T_[1], T_[0]], k, (0, 0, -1)), ([B_[0], B_[3], T_[3], T_[0]], k, (-1, 0, 0))]
    skin(r, f)
    skin(r, [([(-1.1, Y + .001, -half + .05), (1.1, Y + .001, -half + .05), (1.1, Y + .001, half - .05), (-1.1, Y + .001, half - .05)], "timber_d", (0, 1, 0))])
    L = G - .14
    for x in (-.95, .95):
        b(r, (.2, .2, 2 * L), (x, Y - .11, 0), "timber")
    # rails with posts, between the parapets
    zs = [-G - .12 + (2 * G + .24) * i / round(gap / 2) for i in range(round(gap / 2) + 1)]
    for x in (-1.13, 1.13):
        for i, z in enumerate(zs):
            b(r, (.12, 1.1, .12), (x, Y + .56, z), "timber")
            b(r, (.17, .06, .17), (x, Y + 1.13, z), "timber_l")
        s(r, (x, Y + .98, zs[0]), (x, Y + .98, zs[-1]), .08, "wood_l", .11)
        s(r, (x, Y + .22, zs[0]), (x, Y + .22, zs[-1]), .06, "timber_l", .08)
        for p, e in zip(zs, zs[1:]):
            s(r, (x, Y + .25, p + .05), (x, Y + .95, e - .05), .055, "timber_l")
            s(r, (x + .012, Y + .95, p + .05), (x + .012, Y + .25, e - .05), .055, "timber_l")
        col(r, "Side", (.12, 1.2, 2 * G + .3), (x, Y + .6, 0))
    col(r, "Deck_Bridge", (2.4, .24, 2 * half), (0, Y - .08, 0))
    point(r, "Seat", (0, Y, 0))
    return Y, G


def lanterns(r, x, y, zs, drop=.22):
    """A string of small lamps along a rail."""
    for p, e in zip(zs, zs[1:]):
        mid = (x, y - drop, (p + e) / 2)
        tube(r, [(x, y, p), mid, (x, y, e)], .014, "iron", 3)
        c(r, .06, .13, (x, y - drop - .06, (p + e) / 2), "glow_amber", 5, r2=.035)


@building("Town_Bridge_4", (2.44, 1.72, 6.4), 1500)
def Town_Bridge_4(r):
    Y, G = bridge(r, 4.0, 3, .56)
    for x in (-.95, .95):       # a flat arch below, clear of the gutters
        P = [(-1.38, .24), (-.75, .1), (0, .06), (.75, .1), (1.38, .24)]
        for (z0, y0), (z1, y1) in zip(P, P[1:]):
            s(r, (x, y0, z0), (x, y1, z1), .12, "iron")
        for z, y in P:
            s(r, (x, y - .05, z), (x, Y - .15, z), .08, "iron")
    b(r, (1.8, .08, .08), (0, .06, 0), "iron")
    lanterns(r, -1.212, Y + .94, [-2.1, 0, 2.1])


@building("Town_Bridge_10", (2.44, 2.16, 12.4), 1800)
def Town_Bridge_10(r):
    Y, G = bridge(r, 10.0, 7, 1.0)
    for x in (-.95, .95):       # hanging truss
        P = [(-4.35, .72), (-3.0, .32), (-1.5, .1), (0, .06), (1.5, .1), (3.0, .32), (4.35, .72)]
        for (z0, y0), (z1, y1) in zip(P, P[1:]):
            s(r, (x, y0, z0), (x, y1, z1), .12, "iron")
        for z, y in P:
            s(r, (x, y - .05, z), (x, Y - .15, z), .09, "iron")
        for z0, z1 in ((-3, -1.5), (-1.5, 0), (0, 1.5), (1.5, 3)):
            a, e = (z0, z1) if z0 < 0 else (z1, z0)
            s(r, (x, dict(P)[a], a), (x, Y - .18, e), .06, "iron")
    for z in (-3.0, 0, 3.0):
        b(r, (1.8, .08, .08), (0, {0: .06}.get(z, .32), z), "iron")
    lanterns(r, -1.212, Y + .94, [-5.1, -3.07, -1.02, 1.02, 3.07, 5.1])


@building("Town_Plank_4", (2.4, 1.05, 6.4), 600)
def Town_Plank_4(r):
    """Boards and an old door thrown across an alley. The origin lies on the roofs."""
    g = random.Random(4)
    for x, w, z, L, k, yaw in ((-1.0, .38, .05, 6.1, "wood", .5), (-.6, .38, -.1, 6.2, "wood_l", -.4), (-.13, .4, .0, 6.4, "bleach", .3), (.32, .42, .12, 6.1, "wood", -.3), (.94, .5, -.05, 6.3, "wood_d", .0)):
        bx(r, (w, .07, L), (x, .04, z), k, rot_y=yaw)
    p = bev.grp("door", r, (.3, .0, .3), rot_y=4)
    bx(p, (.92, .06, 2.1), (0, .1, 0), "green")
    flat(p, [(rc(0, .5, .62, .7), "green_d"), (rc(0, -.45, .62, .8), "green_d")], .143)
    b(p, (.1, .06, .14), (.34, .15, .06), "brass")
    for z in (-2.3, -.75, 1.75, 2.45):
        bx(r, (2.36, .05, .16), (0, .095, z), "timber_l")
    # a rope to hold on to
    for z in (-2.3, 2.45):
        b(r, (.09, 1.0, .09), (-1.13, .52, z), "timber")
        s(r, (-1.13, .5, z), (-.75, .1, z), .06, "timber")
    pts = [(-1.13, .95 - .24 * 4 * t * (1 - t), -2.3 + 4.75 * t) for t in (0, .2, .4, .6, .8, 1)]
    for a, e in zip(pts, pts[1:]):
        s(r, a, e, .04, "straw_l")
    col(r, "Deck_Plank", (2.4, .2, 6.4), (0, .0, 0))
    col(r, "Side", (.1, 1.0, 4.9), (-1.13, .5, .07))


# ---------------------------------------------------------------- rows of houses for the edge of the map

def terrace(r, x0, x1, eave, ridge, key, kind, seed, shut, base="stone_d"):
    """Narrow town house that is only a front: wall at z = -1.1, the roof falls towards the street."""
    g, w, cx = random.Random(seed), x1 - x0, (x0 + x1) / 2
    zf = -1.1
    sd = Side(r, "z", -1, zf)
    b(r, (w - .02, eave, 2.5), (cx, eave / 2, .15), key)
    sd.relief([(rc(cx, .35, w - .02, .7), base)], .08)
    sd.relief([(rc(cx, 3.5, w - .02, .2), "stone_l")], .1)
    sd.relief([(rc(x, y, .44 if i % 2 else .3, .38), "stone_l") for x in (x0 + .2, x1 - .2) for i, y in enumerate([.95 + .43 * j for j in range(6)])], .045)
    n = 2 if w < 5.4 else 3
    xs = [cx + (i - (n - 1) / 2) * (w - .5) / n for i in range(n)]
    door = g.randrange(n)
    for i, x in enumerate(xs):
        if i == door:
            sd.relief([([(x - .68, 0), (x + .68, 0), (x + .68, 2.55), (x, 2.95), (x - .68, 2.55)], "stone_l")], .1)
            sd.relief([([(x - .5, 0), (x + .5, 0), (x + .5, 2.42), (x, 2.7), (x - .5, 2.42)], shut)], .125, .09)
            sd.many([(rc(x - .22, 1.0, .32, 1.1), shut + "_d"), (rc(x + .22, 1.0, .32, 1.1), shut + "_d"), (rc(x, 2.1, .7, .4), "glow_window")], .137)
            sd.box(x, .07, 1.5, .14, .4, "stone", .2)
        else:
            mock(sd, x, 1.05, 2.6, 1.0, "white", shut if n == 2 else None, g.random() < .4)
        mock(sd, x, 4.2, 5.75, .95, "white", None if kind == "timber" else shut if n == 2 else None, g.random() < .35, ("red_l", "leaf_l")[seed % 2] if (i + seed) % 2 else None)
    if kind == "timber":
        P = [(rc(cx, 3.72, w - .02, .2), "timber"), (rc(cx, eave - .12, w - .02, .2), "timber")]
        for x in [x0 + .12, x1 - .12] + [q + e * .72 for q in xs for e in (-1, 1)]:
            P.append((rc(x, (3.8 + eave) / 2, .15, eave - 3.9), "timber"))
        for e in (-1, 1):
            x = xs[0] - .72 if e < 0 else xs[-1] + .72
            P.append((bar(x0 + .15 if e < 0 else x1 - .15, 3.85, x, 5.6, .13), "timber"))
        sd.relief(P, .055)
    if kind == "gable":             # stepped gable towards the street
        steps, h = 5, ridge - eave
        b(r, (w - .02, .1, 2.4), (cx, eave + .04, .1), "stone_d")
        for i in range(steps):
            ww, y0 = w - .3 - (w - 1.2) * i / (steps - 1), eave + h * i / steps
            b(r, (ww, h / steps, .4), (cx, y0 + h / steps / 2, zf + .2), key)
            b(r, (ww + .1, .09, .52), (cx, y0 + h / steps - .02, zf + .2), "stone_l")
        mock(sd, cx, eave + .55, eave + 1.75, .8, "white", shut)
        sd.relief([(disc(cx, ridge - .75, .3, 8), "stone_l")], .06)
        sd.many([(disc(cx, ridge - .75, .2, 8), "glass_d")], .075)
        for sg in (-1, 1):
            E = Side(r, "x", sg, cx)
            tiles(r, E, zf + .38, 1.45, ridge - .3, 0, eave + .12, w / 2 - .06, seed + sg, 5, 3)
    else:
        prism(r, [(zf + .02, eave - .01), (1.38, eave - .01), (1.38, eave + .2), (.6, ridge - .12)], w / 2 - .03, (cx, 0, 0), key)
        tiles(r, sd, x0 + .02, x1 - .02, ridge, zf - .6, eave - .12, .38, seed, 7, 9)
        B = Side(r, "z", 1, .6)
        tiles(r, B, x0 + .02, x1 - .02, ridge, 0, eave + .1, .88, seed + 1, 3, 3)
        b(r, (w, .14, .22), (cx, ridge + .02, .6), "tile_d")
        sd.box(cx, eave - .15, w - .04, .1, .12, "verdigris", .42)
        # dormer
        yb = eave + (ridge - eave) * .28
        zb = zf - .3 + (.6 - zf + .38) * .28
        o = bev.grp("dormer", r, (cx + (.8 if seed % 2 else -.8), yb, zb + .5))
        prismz(o, [(-.6, -.5), (.6, -.5), (.6, .85), (0, 1.35), (-.6, .85)], -.55, 1.1, key)
        Q = Side(o, "z", -1, -.55)
        Q.relief([(rc(0, .3, .74, .9), "white")], .04)
        Q.many([(rc(0, .3, .56, .72), "glow_window" if seed % 3 == 0 else "glass_d")], .052)
        Q.many([(rc(0, .3, .05, .72), "white")], .064)
        for sg in (-1, 1):
            tiles(o, Side(o, "x", sg, 0), -.68, 1.0, 1.46, 0, .76, .76, seed + 5 + sg, 2, 2)
    x = x0 + .7 if seed % 2 == 0 else x1 - .7
    top = ridge - .1 if kind != "gable" else eave + 1.9
    b(r, (.6, 1.6, .5), (x, top - .5, .85), "salmon_d")
    b(r, (.72, .1, .62), (x, top + .31, .85), "stone_l")
    s(r, (x1 - .05, .2, zf - .17), (x1 - .05, eave - .15, zf - .17), .09, "verdigris")["held"] = True


@building("Town_FacadeRow_A", (16, 11, 3), 2600)
def Town_FacadeRow_A(r):
    terrace(r, -8.0, -2.85, 7.0, 10.6, "sage", "timber", 2, "red")
    terrace(r, -2.85, 2.7, 7.6, 10.95, "mustard", "gable", 5, "green", "tile_d")
    terrace(r, 2.7, 8.0, 6.8, 10.2, "dove", "plain", 3, "cream")
    col(r, "Row", (16, 8, 2.6), (0, 4, .1))


@building("Town_FacadeRow_B", (16, 11, 3), 2600)
def Town_FacadeRow_B(r):
    terrace(r, -8.0, -2.5, 7.4, 10.95, "salmon", "gable", 4, "dove", "stone_d")
    terrace(r, -2.5, 2.65, 6.7, 10.2, "cream", "plain", 7, "blue", "tile_d")
    terrace(r, 2.65, 8.0, 7.1, 10.7, "mustard", "timber", 6, "green")
    col(r, "Row", (16, 8, 2.6), (0, 4, .1))
