"""Kestrel Quarry: the buildings, the ropeway and the shared helpers of package P2 (props.py takes them from here).

The game camera looks from (-x, -z) and 50 degrees down, so gates, signs and porches are on the -z and -x sides. A house that can
be entered is a cutaway: on these two sides the wall above CUT belongs to Deco_Roof, the collision keeps the full height.
Floors are mosaics in one plane at 2 cm, paint and stains lie at least 1 cm above. Chalk dust lies on every top.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

from quarry.kit import *  # noqa: F401,F403
from quarry.kit import _owner, _tree

CUT = 1.4          # metres: height of the camera side walls while the roof is hidden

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
    "Z": ((0, 1.6, 1, 1.6), (0, 0, 1, 1.6), (0, 0, 1, 0)),
    "J": ((1, 0, 1, 1.6), (0, 0, 1, 0), (0, 0, 0, .5)),
    "0": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "1": ((.5, 0, .5, 1.6), (.2, 1.25, .5, 1.6)),
    "2": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 0, 0, .8), (0, 0, 1, 0)),
    "3": ((0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (.2, .8, 1, .8), (0, 0, 1, 0)),
    "4": ((0, .6, 0, 1.6), (0, .6, 1, .6), (.75, 0, .75, 1.2)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
    ".": ((.4, 0, .6, 0),),
    "!": ((.5, .5, .5, 1.6), (.5, 0, .5, .12)),
})


def s(r, p0, p1, w, key, h=None):
    """Bar between two points. Only thin ones go without end caps."""
    return bev.seg("p", p0, p1, w, h or w, m(key), r) if w >= .06 else Y.s(r, p0, p1, w, key, h)


def rc(x, y, w, h):
    """Rectangle around its middle, for art()."""
    return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]


# ---------------------------------------------------------------- helpers that proved themselves in Blackpine

def unstick(r, rounds=8):
    """Parts that rest on or in each other share planes, and such faces flicker. The face of the smaller part moves 1 cm along
    its normal: a cup sinks into the table, a frame stands proud of its wall."""
    bpy.context.view_layer.update()
    for _ in range(rounds):
        parts = {o.name: o for o in meshes(r)}
        mats = {n: o.data.materials[0].name for n, o in parts.items()}
        near = {q[:2] for q in check_coplanar.coplanar(list(parts.values()), dist=NEAR + .0005)}
        hits = [q for q in check_coplanar.coplanar(list(parts.values()), dist=FAR + .0005)
                if q[:2] in near or mats[q[0]] != mats[q[1]] and q[2] > 4000]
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
        def run(r):
            fn(r)
            unstick(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


def _from(o):
    """Fault reports name the line that asked for a part, not the helper."""
    f = sys._getframe(2)
    while f.f_code.co_name in _HELPERS:
        f = f.f_back
    o["line"] = f.f_lineno
    return o


def flat(r, polys, y=.02):
    """Mosaic: [([(x, z), ...], key), ...] side by side in one plane, seen from above. One part."""
    return skin(r, [([(x, y, z) for x, z in pts], k, (0, 1, 0)) for pts, k in polys])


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


def rect(x0, x1, z0, z1):
    return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


def planks(x0, x1, z0, z1, seed, keys=("wood", "wood_d", "wood", "wood_l"), w=.5, along="x", hole=None):
    """Floor boards with staggered joints. hole: rectangle left out (x0, x1, z0, z1), its borders on board joints."""
    g, out = random.Random(seed), []
    lo, hi, a0, a1 = (z0, z1, x0, x1) if along == "x" else (x0, x1, z0, z1)
    n = max(1, round((hi - lo) / w))
    w = (hi - lo) / n
    for i in range(n):
        a, k0 = a0, None
        while a < a1 - 1e-6:
            e = a + g.uniform(1.6, 3.4)
            e = a1 if e > a1 - .9 else e
            k = g.choice([q for q in keys if q != k0] or keys)
            k0 = k
            q = rect(a, e, lo + i * w, lo + (i + 1) * w)
            out.append((q if along == "x" else [(z, x) for x, z in q], k))
            a = e
    return out


class Side:
    """A wall seen from outside: a = along the wall, y = up, o = out of the wall. ax "z": the wall looks to sg * z."""

    def __init__(self, r, ax, sg, d):
        self.r, self.ax, self.sg, self.d = r, ax, sg, d        # d: signed place of the plane on its axis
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

    def poly(self, pts, t, key):
        return self.many([(pts, key)], t)

    def quad(self, a, y, w, h, t, key):
        return self.poly([(a - w / 2, y - h / 2), (a + w / 2, y - h / 2), (a + w / 2, y + h / 2), (a - w / 2, y + h / 2)], t, key)

    def bar(self, a0, y0, a1, y1, w, key, o=.05, h=None):
        return _from(s(self.r, self.at(a0, y0, o), self.at(a1, y1, o), w, key, h))

    def disc(self, a, y, rad, t, key, n=12, rad0=0.0, start=0.0):
        pt = lambda q, i: (a + math.cos(start + 2 * math.pi * i / n) * q, y + math.sin(start + 2 * math.pi * i / n) * q)
        if rad0 <= 0:
            return self.poly([pt(rad, i) for i in range(n)], t, key)
        return self.many([([pt(rad0, i), pt(rad, i), pt(rad, i + 1), pt(rad0, i + 1)], key) for i in range(n)], t)

    def text(self, word, a, y, size, key, t=.05, w=.24, gap=1.5):
        """Painted word, middle of its foot at (a, y), readable from outside."""
        flip = -self.sg if self.ax == "z" else self.sg         # to the right for the reader
        for i, ch in enumerate(word):
            for j, (x0, y0, x1, y1) in enumerate(STROKES.get(ch, ())):
                p, q = (Vector((a + flip * ((i - (len(word) - 1) / 2) * gap + x - .5) * size, y + v * size)) for x, v in ((x0, y0), (x1, y1)))
                e = (q - p).normalized() * w * size / 2
                f = Vector((-e.y, e.x))
                self.poly([tuple(v) for v in (p - e + f, q + e + f, q + e - f, p - e - f)], t + .011 * j, key)


def _hexas(r, solids, keys, held=False):
    """Many closed bodies in one part: [(ring0, ring1, key index, cap index)], rings of points of the same count."""
    if not solids:
        return None
    v, f, t = [], [], []
    for r0, r1, k, cap in solids:
        n, i0 = len(r0), len(v)
        v += r0 + r1
        f += [[i0 + i, i0 + (i + 1) % n, i0 + n + (i + 1) % n, i0 + n + i] for i in range(n)] + [list(range(i0, i0 + n)), list(range(i0 + n, i0 + 2 * n))]
        t += [k] * n + [cap, cap]
    o = mesh(r, v, f, keys, t)
    o["held"] = held
    return _from(o)


def _gaps(a0, a1, holes):
    """The stretches of a0..a1 outside the holes."""
    out, a = [], a0
    for h0, h1 in sorted(holes):
        if h0 > a + .02:
            out.append((a, h0))
        a = max(a, h1)
    if a1 > a + .02:
        out.append((a, a1))
    return out


def boards(r, top, ax, d, a0, a1, H, seed, keys, holes=(), cut=None, w=.5, t=.16, low=0.0):
    """Wall of upright boards."""
    g, lo, hi = random.Random(seed), [], []
    n = max(1, round((a1 - a0) / w))
    w = (a1 - a0) / n
    at = (lambda a, o, h: (a, h, d + o)) if ax == "z" else (lambda a, o, h: (d + o, h, a))
    count, k0 = len(keys.split()), 0
    for i in range(n):
        p0, p1 = a0 + i * w, a0 + (i + 1) * w
        k = g.choice([q for q in range(count) if q != k0] or [0])
        k0, th = k, t * (.5 if i % 2 else .62)
        for y0, y1 in _gaps(low, H, [(h[2], h[3]) for h in holes if h[0] < (p0 + p1) / 2 < h[1]] + ([(cut, cut)] if cut else [])):
            for q0, q1, out in ((y0, min(y1, cut or 99), lo), (max(y0, (cut or 99) + .034), y1, hi)):
                if q1 > q0 + .02:
                    ring = lambda y: [at(p0, -th, y), at(p1, -th, y), at(p1, th, y), at(p0, th, y)]
                    out.append((ring(q0), ring(q1), k, k))
    _hexas(r, lo, keys)
    _hexas(top, hi, keys)


def wallcol(r, ax, d, a0, a1, H, doors=(), t=.5, name="Wall"):
    for e0, e1 in _gaps(a0, a1, [(a - w / 2, a + w / 2) for a, w in doors]):
        L, c0 = e1 - e0, (e0 + e1) / 2
        col(r, name, (L, H, t) if ax == "z" else (t, H, L), (c0, H / 2, d) if ax == "z" else (d, H / 2, c0))


def doorframe(sd, a, w, h, key="wood_d", depth=.66, post=.24):
    for e in (-1, 1):
        sd.box(a + e * (w / 2 + post / 2 - .03), h / 2, post, h, depth, key)
    sd.box(a, h + .1, w + post * 2 + .3, .26, depth + .06, key)


def leaf(r, hinge, w, h, yaw, key="wood_d", trim="iron", wind=False):
    """Door leaf from its hinge along +x of the turned group."""
    p = bev.grp("leaf", r, hinge, rot_y=yaw)
    bx(p, (w, h - .06, .1), (w / 2, h / 2, 0), key)
    for y in (.45, h - .5):
        bx(p, (w - .16, .12, .16), (w / 2, y, 0), trim)
    if wind:
        bx(p, (w * .56, h * .3, .13), (w / 2, h * .54, 0), "glow_amber")
    bx(p, (.07, .22, .26), (w - .16, h * .46, 0), "gold")
    return p


def gable(top, sd, hw, y0, y1, seed, keys=("wood", "wood_d", "wood_l"), n=8, a=0.0, o=.0, step=None):
    """Triangle of upright boards between the wall and the roof, outer side."""
    g, P, k0 = random.Random(seed), [], None
    line = lambda x: y0 + (y1 - y0) * (1 - abs(x) / hw)
    for i in range(n):
        x0, x1 = -hw + 2 * hw * i / n, -hw + 2 * hw * (i + 1) / n
        k = g.choice([q for q in keys if q != k0])
        k0 = k
        pts = [(a + x0, y0), (a + x1, y0)] + ([(a + x1, line(x1))] if line(x1) > y0 + .01 else []) + ([(a + x0, line(x0))] if line(x0) > y0 + .01 else [])
        P.append((pts, k))
    return _from(sd.on(top).many(P, o))


def frame(n, up=(0, 1, 0)):
    """Normal, right and up as somebody sees them who stands in front of a face (Unity is left-handed)."""
    n = Vector(n).normalized()
    right = Vector(up).cross(-n).normalized()
    return n, right, (-n).cross(right).normalized()


def art(r, at, n, polys, key, t=.013, up=(0, 1, 0), tones=None):
    """Flat painted shapes [(right, up), ...] on a face with the normal n, t in front of it. One part, many polygons."""
    n, R, W = frame(n, up)
    o0 = Vector(at) + n * t
    bm = bmesh.new()
    for i, p in enumerate(polys):
        area = sum(p[k - 1][0] * p[k][1] - p[k][0] * p[k - 1][1] for k in range(len(p)))
        q = p if area > 0 else p[::-1]
        f = bm.faces.new([bm.verts.new(bev.U(*(o0 + R * x + W * y))) for x, y in q])
        f.material_index = tones[i] if tones else 0
    bm.normal_update()
    o = bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)
    o["decal"] = True
    return o


def dsc(x, y, R, n=10, sq=1.0):
    return [(x + math.sin(2 * math.pi * i / n) * R, y + math.cos(2 * math.pi * i / n) * R * sq) for i in range(n)]


def bar(x0, y0, x1, y1, w, ext=0.0):
    a, e = Vector((x0, y0)), Vector((x1, y1))
    d = (e - a).normalized()
    q = Vector((-d.y, d.x)) * w / 2
    a, e = a - d * ext, e + d * ext
    return [tuple(a - q), tuple(e - q), tuple(e + q), tuple(a + q)]


def star(x, y, R, k=.42, n=5):
    return [(x + math.sin(math.pi * i / n) * (R if i % 2 == 0 else R * k), y + math.cos(math.pi * i / n) * (R if i % 2 == 0 else R * k)) for i in range(2 * n)]


def heart(x, y, R):
    return [(x, y - R), (x + .85 * R, y - .1 * R), (x + .9 * R, y + .45 * R), (x + .5 * R, y + .8 * R), (x, y + .42 * R),
            (x - .5 * R, y + .8 * R), (x - .9 * R, y + .45 * R), (x - .85 * R, y - .1 * R)]


def text(r, line, at, n, size, key, w=.2, t=.013, gap=1.42, up=(0, 1, 0)):
    """Line of painted letters, at = middle of the line. size = width of a letter, height 1.6 times that."""
    polys, k = [], len(line)
    for i, ch in enumerate(line):
        if ch == " ":
            continue
        x = ((i - (k - 1) / 2) * gap - .5) * size
        for x0, y0, x1, y1 in STROKES[ch]:
            polys.append(bar(x + x0 * size, (y0 - .8) * size, x + x1 * size, (y1 - .8) * size, w * size, w * size / 2))
    return art(r, at, n, polys, key, t, up)


def foot(w, l, ch):
    """Rectangle with cut corners, half sizes."""
    return [(-w + ch, -l), (w - ch, -l), (w, -l + ch), (w, l - ch), (w - ch, l), (-w + ch, l), (-w, l - ch), (-w, -l + ch)]


def taper(r, p0, y0, p1, y1, key, tone=None):
    """Body between two footprints with the same number of corners."""
    n = len(p0)
    v = [(x, y0, z) for x, z in p0] + [(x, y1, z) for x, z in p1]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return mesh(r, v, f, key, [tone(i) if tone else 0 for i in range(n)] + [0, len(key.split()) - 1])


def polar(R, a, y=0.0):
    return (math.cos(a) * R, y, math.sin(a) * R)


def log(r, p0, p1, rad, key="wood_d wood_l", n=8, r1=None):
    """Round timber between two points, the cut ends in the second colour."""
    a, e = Vector(p0), Vector(p1)
    d = (e - a).normalized()
    u = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((0, 0, 1))).normalized()
    w = d.cross(u)
    r1 = rad if r1 is None else r1
    v = []
    for p, R in ((a, rad), (e, r1)):
        for i in range(n):
            q = 2 * math.pi * (i + .5) / n
            v.append(tuple(p + (u * math.cos(q) + w * math.sin(q)) * R))
    k = len(key.split()) - 1
    return mesh(r, v, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))], key, [0] * n + [k, k])


def ball(r, at, rad, key, n=6, tone=None):
    return rev(r, [(-rad, 0), (-rad * .45, rad * .88), (rad * .45, rad * .88), (rad, 0)], at, key, n, tone)


def cone(r, at, rad, h, key, n=4, rot=None):
    """Spike with its foot at at."""
    v = [polar(rad, 2 * math.pi * (i + .5) / n) for i in range(n)] + [(0, h, 0)]
    return mesh(r, v, [[i, (i + 1) % n, n] for i in range(n)] + [list(range(n))], key, None, at, rot)


def sag(p0, p1, drop, n):
    a, e = Vector(p0), Vector(p1)
    return [tuple(a.lerp(e, i / n) - Vector((0, drop * 4 * (i / n) * (1 - i / n), 0))) for i in range(n + 1)]


def rope(r, pts, w, key):
    return tube(r, pts, w * .707, key, 4 if w > .03 else 3)


def swing(prefix, axis, a0, a1, steps=9, first=0):
    """Check: the arm moves from a0 to a1 degrees without cutting through anything that stands still."""
    def check(r):
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 0, 1)), "z": Vector((0, 1, 0))}[axis]
        return moved(r, prefix, [Matrix.Rotation(math.radians((-1 if axis == "y" else 1) * (a0 + (a1 - a0) * i / (steps - 1))), 4, ax) for i in range(first, steps)])
    return check


def lift(prefix, y0, y1, steps=7):
    """Check: the part moves along y from y0 to y1."""
    return lambda r: moved(r, prefix, [Matrix.Translation((0, 0, y0 + (y1 - y0) * i / (steps - 1))) for i in range(steps)])


def moved(r, prefix, moves):
    bpy.context.view_layer.update()
    ps = [o for o in r.children_recursive if o.type == 'EMPTY' and o.name.startswith(prefix)]
    still = [(o, _tree(o)) for o in meshes(r) if _owner(o, r) not in ps and not o.get("axle")]
    out = set() if ps else {prefix + " missing"}
    for p in ps:
        loc = p.matrix_world.translation
        for o in meshes(r):
            if _owner(o, r) is not p or o.get("axle"):
                continue
            for q in moves:
                t = _tree(o, Matrix.Translation(loc) @ q @ Matrix.Translation(-loc) @ o.matrix_world)
                out |= {f"{p.name} line {o['line']} x line {k['line']}" for k, tk in still if t.overlap(tk)}
    return sorted(out)[:8]


def both(*checks):
    return lambda r: [q for k in checks for q in k(r)]


# ---------------------------------------------------------------- helpers of the quarry

def window(sd, a, y0, y1, w, trim="white", depth=.34, nx=2, ny=2, pane="glass", shut=None, sill=True):
    """Frame, pane and glazing bars, seen from both sides. sd: plane through the middle of the wall."""
    h, y = y1 - y0, (y0 + y1) / 2
    for e in (-1, 1):
        sd.box(a + e * (w / 2 - .02), y, .12, h + .12, depth, trim)
        sd.box(a, y + e * (h / 2 - .01), w + .18, .12, depth + .04, trim)
    sd.box(a, y, w - .1, h - .1, depth - .07, pane)
    # a slanting shine on the pane
    q = min(w, h) * .3
    sd.many([([(a - w / 2 + .12, y0 + .1), (a - w / 2 + .1 + q * .8, y0 + .1), (a + q * .9, y1 - .1), (a + q * .1, y1 - .1)], "water_l")], depth / 2 - .023) if pane == "glass" else None
    for i in range(1, nx):
        sd.box(a - w / 2 + w * i / nx, y, .06, h - .1, depth - .02, trim)
    for j in range(1, ny):
        sd.box(a, y0 + h * j / ny, w - .1, .06, depth - .004, trim)
    if sill:
        sd.box(a, y0 - .06, w + .3, .1, .2, "stone_l", depth / 2 + .06)
    if shut:
        for e in (-1, 1):
            c0 = a + e * (w / 2 + .08 + w * .14)
            sd.box(c0, y, w * .28, h + .06, .09, shut, depth / 2 - .03)
            sd.many([(rc(c0, y + k * h * .24, w * .2, h * .06), shut + "_d") for k in (-1, 0, 1)], depth / 2 + .032)


def cells(a0, a1, y0, y1, holes, cut=None):
    """Splits a wall into upright strips between the holes (a0, a1, y0, y1): [(a0, a1, y0, y1)]."""
    xs = sorted({a0, a1} | {q for h in holes for q in h[:2] if a0 < q < a1})
    out = []
    for p, q in zip(xs, xs[1:]):
        for u, v in _gaps(y0, y1, [(h[2], h[3]) for h in holes if h[0] < (p + q) / 2 < h[1]]):
            out += [(p, q, u, min(v, cut)), (p, q, max(u, cut) + .034, v)] if cut and u < cut < v else [(p, q, u, v)]
    return out


def solid(r, top, ax, d, a0, a1, H, t, key, holes=(), cut=None, y0=0.0):
    """Wall of one colour with holes, the part above cut belongs to top."""
    at = (lambda a, o, h: (a, h, d + o)) if ax == "z" else (lambda a, o, h: (d + o, h, a))
    lo, hi = [], []
    for p, q, u, v in cells(a0, a1, y0, H, holes, cut):
        ring = lambda y: [at(p, -t / 2, y), at(q, -t / 2, y), at(q, t / 2, y), at(p, t / 2, y)]
        (hi if cut and u >= cut - 1e-6 else lo).append((ring(u), ring(v), 0, len(key.split()) - 1))
    for g, S_ in ((r, lo), (top, hi)):
        if S_:
            _hexas(g, S_, key)


def ashlar(sd, top, a0, a1, y0, y1, seed, o, holes=(), cut=None, share=.34, keys=("stone_d", "stone_l", "rock_l", "rock"), row=.44, w=.95):
    """Single sawn blocks that show on a wall: running bond, only some of them painted."""
    g, lo, hi = random.Random(seed), [], []
    n = max(1, round((y1 - y0) / row))
    row = (y1 - y0) / n
    for j in range(n):
        a = a0 - (w / 2 if j % 2 else 0)
        while a < a1:
            p, q, u, v = max(a, a0) + .03, min(a + w, a1) - .03, y0 + j * row + .025, y0 + (j + 1) * row - .025
            a += w
            if g.random() > share or q - p < .2 or any(p < h[1] + .1 and q > h[0] - .1 and u < h[3] + .1 and v > h[2] - .1 for h in holes):
                continue
            if cut and u < cut < v:
                continue
            (hi if cut and u >= cut else lo).append(([(p, u), (q, u), (q, v), (p, v)], g.choice(keys)))
    if lo:
        sd.many(lo, o)
    if hi:
        sd.on(top).many(hi, o)


def slabs(x0, x1, z0, z1, nx, nz, seed, keys=("concrete", "concrete", "concrete_d")):
    g = random.Random(seed)
    dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    return [(rect(x0 + i * dx, x0 + (i + 1) * dx, z0 + j * dz, z0 + (j + 1) * dz), g.choice(keys)) for i in range(nx) for j in range(nz)]


def post(r, top, x, z, w, H, key, cut=CUT, y0=0.0):
    """Corner post; with a cut its upper part fades with the roof."""
    if cut:
        bx(r, (w, cut - y0, w), (x, (cut + y0) / 2, z), key)
        bx(top, (w, H - cut - .03, w), (x, (cut + .03 + H) / 2, z), key)
    else:
        bx(r, (w, H - y0, w), (x, (H + y0) / 2, z), key)


def sheetroof(top, ax, hl, RZ, E, RY, seed, at=(0, 0), n=10, rows=2, th=.12, keys="steel_l steel rust", mix=(0, 0, 0, 1, 1, 2), trim="steel_d", ridge=None, dust=5,
              mono=False, dkey="concrete", under="steel_d"):
    """Roof of single sheets, each a little out of line. Ridge along ax, half length hl, half span RZ (mono: the ridge is at +RZ),
    eaves at E, ridge at RY (undersides). dust: patches of chalk."""
    g = random.Random(seed)
    F = (lambda u, y, v: (at[0] + u, y, at[1] + v)) if ax == "x" else (lambda u, y, v: (at[0] + v, y, at[1] + u))
    sides = (-1,) if mono else (-1, 1)
    run = RZ * 2 if mono else RZ
    L = math.hypot(run, RY - E)
    up = Vector((-(RY - E), run)) / L                                            # out of the slope for q = -1, (v, y)
    base = lambda t: Vector((-RZ + run * t, E + (RY - E) * t))
    S_ = []
    for q in sides:
        fl = -q
        last = None
        for i in range(n):
            u0, u1 = -hl + 2 * hl * i / n, -hl + 2 * hl * (i + 1) / n
            for j in range(rows):
                k = g.choice([w for w in mix if w != last] or mix)
                last = k
                lift_ = .015 * (rows - 1 - j) + (.02 if i % 2 else 0)
                p0, p1 = base(j / rows - (.012 if j else 0)), base((j + 1) / rows)
                h0, h1 = th + .03 + lift_ * .4 + .025, th + lift_ * .4
                pts = [p0, p0 + up * h0, p1 + up * h1, p1]
                ring = lambda u: [F(u, p.y, p.x * fl) for p in pts]
                S_.append((ring(u0), ring(u1), k, k))
    _hexas(top, S_, keys)
    top_ = th + .075
    P = []
    for _ in range(dust):
        q = g.choice(sides)
        t, u, w, h = g.uniform(.1, .8), g.uniform(-hl * .85, hl * .85), g.uniform(.2, .45) * min(hl, 3.0), g.uniform(.06, .13) * run
        pts = []
        for k in range(7):
            a = 2 * math.pi * k / 7
            e = g.uniform(.65, 1.1)
            p = base(min(.94, max(.03, t + math.sin(a) * h * e / L))) + up * (top_ + .008)
            pts.append(F(max(-hl + .05, min(hl - .05, u + math.cos(a) * w * e)), p.y, p.x * -q))
        P.append((pts, dkey, (0, 1, 0)))
    if P:
        skin(top, P)
    # ridge cap, rakes and eaves
    if not mono:
        e = base(1)
        prof = [(-.3, RY - .3 * (RY - E) / run + th * .9), (0, RY + th + .13), (.3, RY - .3 * (RY - E) / run + th * .9), (0, RY + th * .2)]
        v = [F(u, y, q) for u in (-hl - .03, hl + .03) for q, y in prof]
        _from(mesh(top, v, [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)] + [[0, 1, 2, 3], [4, 5, 6, 7]], ridge or trim))
    for q in sides:
        for e in (-1, 1):
            p0, p1 = base(-.015) + up * .02, base(1) + up * .02
            _from(s(top, F(e * (hl + .035 + (.02 if q > 0 else 0)), p0.y, p0.x * -q), F(e * (hl + .035 + (.02 if q > 0 else 0)), p1.y, p1.x * -q), .1, trim, .26))
        p0 = base(0)
        _from(s(top, F(-hl - .06, p0.y + .0, (p0.x - .05) * -q), F(hl + .06, p0.y + .0, (p0.x - .05) * -q), .11, trim, .14))


def tileroof(top, ax, hl, RZ, E, RY, seed, at=(0, 0), rows=7, keys="rust red_d rust_l rust_d"):
    """Courses of clay tiles, single ones burnt darker or replaced."""
    g = random.Random(seed)
    sheetroof(top, ax, hl, RZ, E, RY, seed, at, 1, rows, .1, "rust red_d", (0,), "wood_d", ridge="rust_d", dust=0)
    F = (lambda u, y, v: (at[0] + u, y, at[1] + v)) if ax == "x" else (lambda u, y, v: (at[0] + v, y, at[1] + u))
    L = math.hypot(RZ, RY - E)
    up = Vector((-(RY - E), RZ)) / L
    base = lambda t: Vector((-RZ + RZ * t, E + (RY - E) * t))
    P, n = [], round(hl * 2 / .62)
    for q in (-1, 1):
        for j in range(rows):
            off = .5 * (j % 2)
            for i in range(n):
                if g.random() < .3:
                    u0, u1 = -hl + 2 * hl * (i + off) / n + .02, min(hl, -hl + 2 * hl * (i + off + 1) / n) - .02
                    l_ = .006 * (rows - 1 - j)
                    p0, p1 = base((j + .03) / rows) + up * (.155 + l_ + .014), base((j + .93) / rows) + up * (.1 + l_ + .018)
                    P.append(([F(u0, p0.y, -p0.x * q), F(u1, p0.y, -p0.x * q), F(u1, p1.y, -p1.x * q), F(u0, p1.y, -p1.x * q)], g.choice(keys.split()[1:]), (0, 1, 0)))
    skin(top, P)


def hazstripes(sd, a, y0, y1, w, t, dark="black", step=.42):
    """Slanted dark stripes on an upright post."""
    P, y = [], y0 + .1
    while y + step * .9 < y1:
        P.append(([(a - w / 2, y), (a + w / 2, y + w * .7), (a + w / 2, min(y1, y + w * .7 + step * .48)), (a - w / 2, y + step * .48)], dark))
        y += step
    if P:
        sd.many(P, t)


def hazline(r, x0, x1, z0, z1, y, step=.5, w=.16):
    """Warning frame painted on the floor."""
    P = []
    for a0, a1, q, along in ((x0, x1, z0, 1), (x0, x1, z1, 1), (z0 + w, z1 - w, x0, 0), (z0 + w, z1 - w, x1, 0)):
        n = max(2, round((a1 - a0) / step))
        for i in range(n):
            e0, e1 = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
            inn = w if q in (z0, x0) else -w
            lo, hi = min(q, q + inn), max(q, q + inn)
            P.append((rect(e0, e1, lo, hi) if along else rect(lo, hi, e0, e1), "yellow" if i % 2 else "black"))
    return flat(r, P, y)


def splat(r, x, z, rad, key, y, seed, n=8, sx=1.0):
    g = random.Random(seed)
    return flat(r, [([(x + math.cos(2 * math.pi * i / n) * rad * sx * g.uniform(.82, 1.06), z + math.sin(2 * math.pi * i / n) * rad * g.uniform(.82, 1.06)) for i in range(n)], key)], y)


def tyre(r, at, R, w, axis="z", n=14, hub=None, rot=None, key="tire rubber", lugs=True):
    """Big dumper tyre with a real hole, axis = its axle."""
    p = bev.grp("set", r, at, rot=rot or {"y": (0, 0, 0), "x": (0, 0, 90), "z": (90, 0, 0)}[axis])
    prof = [(-w / 2, R * .56), (-w / 2, R * .9), (-w * .3, R), (w * .3, R), (w / 2, R * .9), (w / 2, R * .56)]
    _from(rev(p, prof, (0, 0, 0), key, n, tone=(lambda k, i: (1 if (i % 2 and k in (1, 2, 3)) else 0)) if lugs else None, closed=True))
    if hub:
        _from(c(p, R * .57, w * .55, (0, 0, 0), hub, n))
        _from(c(p, R * .2, w * .72, (0, 0, 0), "steel_d", 8))
    return p


def drum(r, x, z, key="blue", y=0.0, h=.92, R=.31, lid=True, rot=None, n=8):
    p = bev.grp("set", r, (x, y, z), rot=rot)
    rev(p, [(0, R * .97), (h * .47, R * .97), (h * .5, R * 1.06), (h * .53, R * .97), (h, R)], (0, 0, 0), key, n)
    if lid:
        c(p, R * .84, .03, (0, h + .005, 0), "stone_l", n)
        c(p, .05, .05, (R * .5, h + .03, 0), "iron", 6)
    return p


def tabletop(r, x, z, w, d, h=.78, yaw=0.0, key="wood", leg="wood_d", solid_=True, t=.08):
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    b(p, (w, t, d), (0, h - t / 2, 0), key, bevel=0)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(p, (.1, h - t, .1), (e * (w / 2 - .12), (h - t) / 2, q * (d / 2 - .1)), leg)
    if solid_:
        col(r, "Table", (w, h, d), (x, h / 2, z), yaw)
    return p


def chair(r, x, z, yaw, key="wood_l", leg="wood_d", rot=None):
    """Its back is at -z."""
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw, rot=rot)
    bx(p, (.44, .06, .44), (0, .45, 0), key)
    for e in (-1, 1):
        bx(p, (.05, .43, .34), (e * .17, .215, 0), leg)
        bx(p, (.05, .56, .05), (e * .17, .73, -.19), leg)
    bx(p, (.44, .22, .05), (0, .9, -.19), key)
    return p


def rack(r, x, z, w, yaw, seed, h=1.9, rows=3, d=.45, fill="parts", key="steel_d", board="steel"):
    """Shelf, open to the +z side of the turned group."""
    g, p = random.Random(seed), bev.grp("set", r, (x, 0, z), rot_y=yaw)
    for e in (-1, 1):
        bx(p, (.06, h, d), (e * (w / 2 - .03), h / 2, 0), key)
    bx(p, (w - .08, h - .1, .04), (0, h / 2, -d / 2 + .03), key)
    for j in range(rows + 1):
        y = .14 + (h - .2) * j / rows
        bx(p, (w - .1, .05, d - .03), (0, y, .01), board)
        if j == rows:
            break
        a = -w / 2 + .2
        while a < w / 2 - .22:
            if fill == "books":
                q, t = g.uniform(.24, .36), g.uniform(.1, .2)
                bx(p, (t, q, .24), (a, y + .02 + q / 2, .02), g.choice(("red_d", "blue_d", "pine", "leather", "yellow_d", "cream_d")))
                a += t + g.choice((.02, .02, .3))
            else:
                q = g.uniform(.16, .32)
                k = g.choice(("canvas", "red", "blue", "cream_d", "yellow", "steel_l", "rust"))
                if g.random() < .4:
                    c(p, .11, q, (a, y + .025 + q / 2, .03), k, 7)
                else:
                    bx(p, (.28, q, .26), (a, y + .025 + q / 2, .03), k, rot_y=g.uniform(-10, 10))
                a += g.uniform(.34, .5)
    col(r, "Shelf", (w, h, d + .04), (x, h / 2, z), yaw)
    return p


def helmet(r, at, key="yellow", yaw=0.0, k=1.0, rot=None):
    """Hard hat, its peak at +z."""
    p = bev.grp("set", r, at, rot_y=yaw, rot=rot)
    rev(p, [(0, .185 * k), (.02 * k, .185 * k), (.03 * k, .152 * k), (.1 * k, .135 * k), (.155 * k, .07 * k), (.165 * k, 0)], (0, 0, 0), key, 9)
    bx(p, (.2 * k, .022 * k, .1 * k), (0, .014 * k, .2 * k), key)
    bx(p, (.045 * k, .035 * k, .24 * k), (0, .16 * k, 0), key)
    return p


def mug(r, at, key="white"):
    c(r, .05, .11, (at[0], at[1] + .055, at[2]), key, 7)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | {
    "box", "many", "poly", "quad", "bar", "disc", "text", "at", "on", "<listcomp>", "<lambda>"}


# ================================================================ the workshop of the haul trucks

@building("Quarry_Garage", (20, 8, 12), 6000)
def garage(r):
    """Two bays, one trade: whatever comes off a truck here weighs more than the man who takes it off."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    X, ZF, ZB, H, G = 9.4, -5.2, 5.4, 5.8, 5.0
    BAY = (-4.7, 4.7)
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    flat(fl, slabs(-X, X, ZF - .15, ZB, 10, 6, 3))
    # paint and dirt on the floor
    for x in BAY:
        flat(fl, [(rect(x + e * 2.35 - .07, x + e * 2.35 + .07, ZF, 3.4), "yellow") for e in (-1, 1)], .032)
    for x, z, q, sd in ((-1.2, -1.8, .8, 1), (4.2, -2.6, 1.0, 2), (7.9, 1.4, .6, 3), (-8.0, -3.0, .5, 4)):
        splat(fl, x, z, q, "concrete_d" if sd == 2 else "steel_d", .044, sd)
    for x in BAY:                                               # chalk that came in on the tyres
        flat(fl, [([(x + e * 1.45 - .4, ZF - .1), (x + e * 1.45 + .4, ZF - .1), (x + e * 1.45 + .3, -2.4 + e * .4), (x + e * 1.45 - .28, -2.9)], "rock_l") for e in (-1, 1)], .055)
    # walls: concrete foot, faded blue sheets
    DZ, DW = 1.9, 1.8
    gates = [(x - 2.5, x + 2.5) for x in BAY]
    KEYS = "blue blue_d blue"
    for sd, d, a0, a1, holes, cut in ((f, ZF, -X, X, gates, 1), (bk, ZB, -X, X, [], 0), (lf, -X, ZF + .14, ZB - .14, [(DZ - DW / 2, DZ + DW / 2)], 1), (rt, X, ZF + .14, ZB - .14, [], 0)):
        for i, (e0, e1) in enumerate(_gaps(a0, a1, holes)):
            sd.box((e0 + e1) / 2, .42, e1 - e0, .84, .4, "concrete_d concrete stone_l")
            boards(r, top, sd.ax, d, e0, e1, H, int(e0 * 10) + 77, KEYS, cut=CUT if cut else None, w=1.05, t=.2, low=.8)
    for x0, x1 in gates:
        boards(top, top, "z", ZF, x0, x1, H, 5 + int(x0), KEYS, w=1.0, t=.2, low=G)
    boards(top, top, "x", -X, DZ - DW / 2, DZ + DW / 2, H, 8, KEYS, w=.9, t=.2, low=2.5)
    wallcol(r, "z", ZF, -X - .2, X + .2, H, [(x, 5.0) for x in BAY], .4)
    wallcol(r, "z", ZB, -X - .2, X + .2, H, (), .4)
    wallcol(r, "x", -X, ZF, ZB, H, [(DZ, DW)], .4, "Side")
    wallcol(r, "x", X, ZF, ZB, H, (), .4, "Side")
    for x, z, cut in ((-X, ZF, 1), (X, ZF, 1), (-X, ZB, 1), (X, ZB, 0)):
        post(r, top, x, z, .46, H, "steel_d", CUT if cut else None)
    # gate frames in signal yellow
    fo, ft = Side(r, "z", -1, ZF - .3), Side(top, "z", -1, ZF - .3)
    for i, x in enumerate(BAY):
        for e in (-1, 1):
            a = x + e * 2.66
            f.box(a, CUT / 2, .36, CUT, .6, "yellow")
            f.on(top).box(a, (CUT + .03 + G + .3) / 2, .36, G + .3 - CUT - .03, .6, "yellow")
            hazstripes(fo, a, .02, CUT, .35, .012)
            hazstripes(ft, a, CUT + .02, G + .1, .35, .012)
        f.on(top).box(x, G + .15, 5.0, .32, .62, "yellow_d yellow yellow_l")
        f.on(top).box(x, G - .22, 4.95, .46, .5, "steel_d steel steel_l", o=-.36)       # the rolled shutter
        f.on(top).box(x, G - .62, 4.9, .5, .08, "steel_l", o=-.2)
        f.on(top).box(x, G - .9, 4.94, .1, .14, "red", o=-.2)
        # number plates over the gates
        f.on(top).box(x, 6.55, 1.5, 1.5, .1, "white", o=.6)
        text(top, "12"[i], (x, 6.55, ZF - .65), (0, 0, -1), .6, "black", .26)
        f.on(top).box(x, 6.55, 1.7, 1.7, .08, "yellow", o=.57)
        for e in (-1, 1):
            s(top, (x + e * .6, 5.6, ZF - .5), (x + e * .6, 7.2, ZF - .5), .1, "steel_d")
            s(top, (x + e * .6, 7.1, ZF - .5), (x + e * .6, 6.2, ZF + .5), .07, "steel_d")
    # the side door slides on a rail
    doorframe(lf, DZ, DW, 2.4, "yellow", .5, .16)
    lf.box(DZ - 1.85, 1.2, 1.7, 2.3, .09, "yellow_d", .28)
    lf.many([([(DZ - 2.6, .2), (DZ - 2.4, .2), (DZ - 1.1, 2.2), (DZ - 1.3, 2.2)], "yellow_l"), (rc(DZ - 1.15, 1.15, .07, .3), "black")], .34)
    lf.box(DZ - .95, 2.44, 3.8, .09, .12, "steel_d", .29)
    # windows: a strip of light high in the back wall
    for x in (-6.8, -2.4, 2.4, 6.8):
        window(bk, x, 3.7, 4.8, 3.0, "white", .34, 3, 1, sill=False)
    for z in (-2.4, 2.4):
        window(rt, z, 3.7, 4.8, 2.6, "white", .34, 2, 1, sill=False)
    window(lf.on(top), -2.6, 2.3, 3.6, 2.4, "white", .34, 3, 2)
    # ================ roof
    RZ, E, RY = 5.72, H - .12, 7.3
    sheetroof(top, "x", 9.88, RZ, E, RY, 21, (0, .1), 10, 2, .12, "steel_l steel rust rust_d", (0, 0, 0, 0, 1, 1, 1, 2, 3), "steel_d", dust=9)
    for sd in (lf, rt):
        gable(top, sd, 5.35, H - .08, RY - .05, 9, ("blue", "blue_d", "blue"), 8, .1, .0)
    slope = (RY - E) / RZ
    for x in (-6.4, 6.4):                                                         # skylights
        z = -2.9
        b(top, (2.2, .14, 1.7), (x, E + slope * (RZ + z - .1) + .24, z), "white", bevel=0, rot=(-math.degrees(math.atan(slope)), 0, 0))
        b(top, (1.94, .1, 1.44), (x, E + slope * (RZ + z - .1) + .29, z), "glass", bevel=0, rot=(-math.degrees(math.atan(slope)), 0, 0))
    b(top, (5.0, .5, 1.1), (0, RY + .24, .1), "blue_d blue steel_l", bevel=0)         # ridge vent
    b(top, (5.3, .1, 1.7), (0, RY + .53, .1), "steel_d steel steel_l", bevel=0)
    for x in (-1.6, 0, 1.6):
        bx(top, (1.1, .24, .04), (x, RY + .33, -.47), "black")
    c(top, .2, 1.5, (-8.3, 6.9, 2.6), "rust", 8)
    c(top, .3, .1, (-8.3, 7.68, 2.6), "rust_d", 8)
    # board between the gates: the falcon of the company
    b(top, (3.1, 1.0, .16), (0, 4.0, ZF - .18), "stone_l", bevel=0)
    text(top, "KESTREL", (0, 4.12, ZF - .26), (0, 0, -1), .25, "red_d", .22)
    art(top, (0, 3.66, ZF - .26), (0, 0, -1), [rc(0, 0, 2.5, .07)], "red_d")
    # tyres that wait outside
    for i, (x, R) in enumerate(((-1.25, .52), (-.15, .52), (.95, .46))):
        tyre(r, (x, R * .985, ZF - .48), R, .3, "z", 9, rot=(78, 0, 0), lugs=False)
    col(r, "Tyres", (3.4, 1.0, .5), (-.15, .5, ZF - .45))
    # ================ overhead crane: a wheel hangs in bay 2
    for x in (-X + .42, 0, X - .42):
        for z in (ZF + .45, ZB - .42):
            bx(r, (.26, 4.72, .26), (x, 2.36, z), "steel_d")
            bx(r, (.5, .1, .5), (x, .06, z), "steel")
    for z in (ZF + .45, ZB - .42):
        col(r, "Post", (.35, 4, .35), (0, 2, z))
    for z in (ZF + .45, ZB - .42):
        bx(r, (2 * X - .5, .26, .3), (0, 4.83, z), "steel")
    CX, CZ = 5.0, .9
    for e in (-1, 1):
        bx(r, (.22, .42, ZB - ZF - .8), (CX + e * .45, 5.14, .11), "yellow")
        bx(r, (1.5, .24, .34), (CX, 5.05, (ZF + .45) if e < 0 else ZB - .42), "yellow_d")
    b(r, (1.3, .34, .9), (CX, 5.48, CZ), "red_d red red_l", bevel=0)
    for e in (-1, 1):
        s(r, (CX, 5.36, CZ + e * .12), (CX, 3.55, CZ + e * .12), .045, "black")
    b(r, (.34, .4, .4), (CX, 3.4, CZ), "yellow_d yellow yellow_l", bevel=0)
    tyre(r, (CX, 1.5, CZ), 1.32, .85, "x", 14, "yellow")
    for e in (-1, 1):
        s(r, (CX, 3.3, CZ), (CX + e * .5, 2.78, CZ), .06, "red_d")
        s(r, (CX + e * .5, 2.8, CZ), (CX + e * .47, 1.2, CZ), .06, "red_d", .16)
    for z in (-.5, .5):
        bx(r, (1.2, .2, .26), (CX, .1, CZ + z), "wood_d wood wood_l")
    col(r, "Wheel", (1.1, 2.9, 2.6), (CX, 1.45, CZ))
    # ================ the pit in bay 1 under its grating
    px, w = -4.7, .72
    flat(fl, [(rect(px - w, px + w, -2.9, 2.5), "black"), (rect(px - w, px + w, 2.5, 2.8), "steel_d")], .034)
    hazline(fl, px - w - .2, px + w + .2, -3.1, 3.0, .046, .5)
    for i in range(18):
        z = -2.85 + i * .335
        bx(fl, (w * 2 + .1, .045, .05), (px, .05, z), "steel")
    for e in (-1, 0, 1):
        bx(fl, (.05, .045, 5.95), (px + e * .69, .062, -.02), "steel_l")
    # ================ along the back wall
    zb = ZB - .2
    p = tabletop(r, -5.2, zb - .5, 4.6, .8, .92, 0, "wood_d wood wood_l", "steel_d")
    bx(p, (4.42, .06, .6), (0, .3, 0), "wood_d")
    b(p, (.32, .24, .3), (-1.8, 1.04, -.2), "blue", bevel=0)                             # vice
    bx(p, (.1, .12, .5), (-1.8, 1.16, -.24), "steel_l")
    b(p, (.5, .3, .3), (-.8, 1.07, .1), "red_d red red_l", bevel=0)
    bx(p, (.3, .05, .05), (-.8, 1.235, .1), "iron")
    c(p, .16, .1, (.2, .97, -.1), "steel_l", 8)
    for i in range(3):
        bx(p, (.3, .22, .36), (-1.2 + i * .9, .44, 0), ("yellow", "rust", "steel")[i])
    mug(p, (1.0, .92, -.2), "white")
    b(p, (.46, .28, .18), (1.75, 1.06, .16), "leather", bevel=0)                         # radio
    art(p, (1.75, 1.06, .07), (0, 0, -1), [dsc(-.1, 0, .08, 7), rc(.12, .05, .14, .06)], "cream")
    s(p, (1.95, 1.2, .16), (2.1, 1.55, .16), .02, "steel_l")
    bw = Side(r, "z", -1, zb + .08)
    bw.box(-5.2, 2.1, 4.4, 1.3, .06, "wood_l", .04)
    T, sh = [], "steel_d"
    for i in range(7):                                                              # the painted outline of a tool that is gone stays empty
        a = -7.0 + i * .6
        L = .5 + .13 * (i % 3)
        k = "black" if i == 4 else sh
        T += [(rc(a, 2.35 - L / 2, .08, L), k), (dsc(a, 2.4, .13, 6), k) if i % 2 else (rc(a, 2.42, .3, .14), k)]
    bw.many(T, .085)
    # the board nobody looks at any more
    bw.box(0, 2.35, 2.5, 1.5, .06, "white", .04)
    text(r, "DAYS SAFE", (0, 2.8, zb), (0, 0, -1), .17, "black", .24)
    text(r, "0", (0, 2.2, zb), (0, 0, -1), .4, "red", .28)
    # lockers, one of them still has a name
    for i, k in enumerate(("steel", "steel", "yellow_d", "steel", "steel")):
        a = 5.3 + i * .62
        b(r, (.58, 1.9, .5), (a, .98, zb - .28), k, bevel=0)
        art(r, (a, 1.0, zb - .53), (0, 0, -1), [rc(0, .55 + .1 * j, .3, .04) for j in range(3)] + [rc(.18, -.05, .05, .2)], "black")
    art(r, (5.3 + 1.24, 1.32, zb - .53), (0, 0, -1), [rc(0, 0, .3, .11)], "white")
    helmet(r, (6.54, 1.93, zb - .3), "white", 160)
    col(r, "Lockers", (3.2, 1.9, .55), (6.54, .95, zb - .28))
    rack(r, 2.9, zb - .3, 2.2, 180, 6, 2.1, 3, .5)
    # ================ right wall: oil, spare tyres
    for i, (z, k) in enumerate(((3.6, "red"), (2.85, "blue"), (3.2, "blue"))):
        drum(r, X - .6 - (.6 if i == 2 else 0), z, k)
    col(r, "Drums", (1.35, 1, 1.4), (X - .85, .5, 3.2))
    for i in range(3):
        tyre(r, (X - .95, .27 + i * .47, -3.4 + (.08 if i == 1 else 0)), .78, .48, "y", 10)
    col(r, "TyreStack", (1.6, 1.5, 1.6), (X - .95, .75, -3.4))
    b(r, (.8, .8, 1.5), (X - .75, .62, -.6), "yellow_d yellow yellow_l", bevel=.06)      # compressor
    c(r, .3, 1.5, (X - .75, 1.2, -.6), "red", 8, "z")
    for z in (-1.1, -.1):
        c(r, .22, .9, (X - .75, .22, z), "tire", 8, "x")
    tube(r, [(X - 1.15, .6, -.2), (X - 1.6, .06, .1), (X - 2.0, .06, .9), (X - 1.5, .06, 1.5)], .04, "red_d", 4)
    col(r, "Compressor", (1.0, 1.5, 1.7), (X - .75, .75, -.6))
    # ================ left wall: the best seat of the quarry, made from a truck
    b(r, (.95, .52, 1.9), (-X + .85, .26, -2.4), "leather_d leather leather", bevel=0)
    b(r, (.3, .75, 1.9), (-X + .42, .74, -2.4), "leather_d leather leather", bevel=0)
    for z in (-3.4, -1.4):
        b(r, (.9, .3, .22), (-X + .85, .62, z), "leather_d", bevel=0)
    b(r, (.6, .45, .6), (-X + 2.0, .225, -2.4), "wood_d wood wood_l", bevel=0)
    mug(r, (-X + 1.9, .45, -2.5), "red")
    mug(r, (-X + 2.12, .45, -2.25), "white")
    col(r, "Sofa", (1.1, 1, 2.2), (-X + .8, .5, -2.4))
    # an engine on its stand between the bays
    p = bev.grp("set", r, (-.9, 0, 1.2), rot_y=12)
    for e in (-1, 1):
        s(p, (-.55, .05, e * .4), (.55, .05, e * .4), .1, "red")
        s(p, (e * .4, .05, e * .4), (e * .2, .6, 0), .09, "red")
    b(p, (1.15, .6, .55), (0, .85, 0), "steel_d steel steel_l", bevel=.05)
    for e in (-1, 1):
        b(p, (1.0, .24, .26), (0, 1.2, e * .24), "yellow", bevel=0, rot=(e * 28, 0, 0))
    c(p, .3, .14, (-.63, .85, 0), "black", 10, "x")
    c(p, .12, .3, (.1, 1.4, 0), "steel_d", 7)
    col(r, "Engine", (1.3, 1.5, 1.0), (-.9, .75, 1.2), 12)
    NOTES["Quarry_Garage"] = "Gates to -z at x -4.7 and 4.7, 5 m clear, 4 m high. Side door to -x at z 1.9, 1.8 m clear. The pit is covered by a grating and walkable."


# ================================================================ the canteen

def flag_poly(x, y, k):
    """The kestrel as a sign: spread wings, seen from below."""
    P = [(0, .52), (.1, .4), (.13, .22), (.42, .34), (.86, .2), (1.15, -.12), (.74, -.02), (.4, .0), (.16, -.08), (.1, -.34), (.2, -.72), (0, -.64)]
    return [(x + a * k, y + q * k) for a, q in P] + [(x - a * k, y + q * k) for a, q in P[1:-1][::-1]]


def mug_poly(x, y, k):
    return [rc(x, y, .62 * k, .8 * k), [(x + .31 * k, y + .26 * k), (x + .62 * k, y + .2 * k), (x + .62 * k, y - .2 * k), (x + .31 * k, y - .26 * k), (x + .31 * k, y - .12 * k), (x + .48 * k, y - .08 * k),
            (x + .48 * k, y + .08 * k), (x + .31 * k, y + .12 * k)]]


def longtable(r, x, z, L, seed, full=True):
    """Table along z with two benches, plates and mugs on it."""
    g = random.Random(seed)
    b(r, (.82, .08, L), (x, .74, z), "wood_d wood wood_l", bevel=0)
    for q in (-1, 1):
        bx(r, (.66, .7, .1), (x, .35, z + q * (L / 2 - .4)), "wood_d")
    for e in (-1, 1):
        b(r, (.32, .07, L), (x + e * .72, .45, z), "wood_d wood wood_l", bevel=0)
        for q in (-1, 1):
            bx(r, (.26, .42, .09), (x + e * .72, .21, z + q * (L / 2 - .4)), "wood_d")
    n = int(L / .7)
    for i in range(n):
        for e in (-1, 1):
            if g.random() < (.62 if full else .2):
                zz = z - L / 2 + .35 + i * (L - .7) / max(1, n - 1)
                c(r, .13, .02, (x + e * .24, .788, zz), "white", 8)
                if g.random() < .6:
                    c(r, .08, .02, (x + e * .24, .802, zz), g.choice(("rust_l", "grass", "vein")), 6)
                if g.random() < .7:
                    mug(r, (x + e * .12, .78, zz + .22), g.choice(("white", "red", "blue")))
    col(r, "Table", (1.75, .8, L), (x, .4, z))


@building("Quarry_Canteen", (14, 5, 9), 6000)
def canteen(r):
    """Warm food at noon, soup on every day of the week. One hook in the row of helmets stays free."""
    top, fl, wh = group(r, "Deco_Roof"), group(r, "Floor"), group(r, "Light_Whistle")
    X, ZF, ZB, H = 6.35, -2.45, 4.0, 2.95
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    # floor: boards for the guests, tiles for the kitchen
    flat(fl, planks(-X, .8, ZF, ZB, 4, ("wood", "wood_l", "wood", "wood_d"), .55) + planks(.8, X, ZF, 1.6, 7, ("wood", "wood_l", "wood", "wood_d"), .58) +
         [(rect(.8 + i * .694, .8 + (i + 1) * .694, 1.6 + j * .6, 1.6 + (j + 1) * .6), "cream" if (i + j) % 2 else "red_d") for i in range(8) for j in range(4)])
    DX, DW, SZ, SW = .9, 2.2, -.9, 1.8
    wf = [(-4.85, 1.45, 1.0, 2.2), (-2.4, 1.45, 1.0, 2.2), (4.2, 2.2, 1.0, 2.2)]
    wl = [(-.6, 1.6, 1.0, 2.2), (2.4, 1.6, 1.0, 2.2)]
    wb = [(-4.7, 1.6, 1.3, 2.3), (4.9, 1.6, 1.4, 2.3)]
    hole = lambda W: [(a - w / 2, a + w / 2, y0, y1) for a, w, y0, y1 in W]
    ST = "stone stone_d stone"
    for sd, ax, d, a0, a1, W, D, cut, sd_ in ((f, "z", ZF, -X, X, wf, (DX, DW, 2.35), CUT, 1), (bk, "z", ZB, -X, X, wb, None, None, 2), (lf, "x", -X, ZF + .24, ZB - .24, wl, None, CUT, 3), (rt, "x", X, ZF + .24, ZB - .24, [], (SZ, SW, 2.3), None, 4)):
        hs = hole(W) + ([(D[0] - D[1] / 2, D[0] + D[1] / 2, -1, D[2])] if D else [])
        solid(r, top, ax, d, a0, a1, H, .36, "stone", hs, cut)
        ashlar(sd, top, a0 + .2, a1 - .2, .34, H, sd_, .2, hs, cut, .5 if sd_ in (1, 3) else .3)
        for e0, e1 in _gaps(a0, a1, [(h[0], h[1]) for h in hs if h[2] < 0]):
            sd.box((e0 + e1) / 2, .15, e1 - e0 - .05, .3, .46, "stone_d stone_d stone_l")
        for a, w, y0, y1 in W:
            window(sd, a, y0, y1, w, "white", .46, 3 if w > 2 else 2, 1, shut="pine" if cut else None)
        wallcol(r, ax, d, a0 - (.18 if ax == "z" else 0), a1 + (.18 if ax == "z" else 0), H, [D[:2]] if D else (), .4, "Wall" if ax == "z" else "Side")
        # the wall seen from the room is limewashed
    Side(r, "z", -1, ZB - .18).many([(q, "cream_d") for q in [rect(-X + .2, X - .2, 1.0, 1.08)]], .012)
    for x, z, cut in ((-X, ZF, 1), (X, ZF, 1), (-X, ZB, 1), (X, ZB, 0)):
        post(r, top, x, z, .5, H, "stone_d", CUT if cut else None)
    doorframe(f, DX, DW, 2.3, "wood_d", .56, .18)
    doorframe(rt, SZ, SW, 2.25, "wood_d", .56, .18)
    leaf(r, (DX - DW / 2, 0, ZF - .22), 1.06, 2.2, 172, "pine", "iron", False)
    leaf(r, (DX + DW / 2, 0, ZF - .22), 1.06, 2.2, 8, "pine", "iron", False)
    # ================ roof of clay tiles
    RZ, E, RY, RC = 3.72, 2.88, 4.46, .77
    tileroof(top, "x", 6.86, RZ, E, RY, 12, (0, RC))
    for sd in (lf, rt):
        gable(top, sd, 3.25, H - .08, RY - .05, 9, ("wood", "wood_d", "wood"), 8, RC, .1)
    b(top, (.8, 1.7, .8), (3.8, 4.1, 2.6), "stone_d stone stone_l", bevel=0)
    b(top, (1.0, .14, 1.0), (3.8, 4.88, 2.6), "stone_d stone_d stone_l", bevel=0)
    bx(top, (.5, .1, .5), (3.8, 4.95, 2.6), "black")
    # the sign on the roof
    b(top, (5.6, .95, .12), (.9, 4.02, -2.62), "pine", bevel=0)
    b(top, (5.8, .1, .2), (.9, 4.52, -2.62), "wood_d wood wood_l", bevel=0)
    b(top, (5.8, .1, .2), (.9, 3.5, -2.62), "wood_d wood wood_l", bevel=0)
    text(top, "CANTEEN", (1.35, 4.02, -2.68), (0, 0, -1), .4, "cream", .24)
    art(top, (-1.35, 4.02, -2.68), (0, 0, -1), mug_poly(0, 0, .72), "cream")
    for x in (-1.6, .9, 3.4):
        s(top, (x, 3.1, -2.5), (x, 4.4, -2.5), .1, "wood_d")
        s(top, (x, 4.3, -2.5), (x, 3.75, -1.3), .08, "wood_d")
    # awning in the colours of a fairground
    A0, A1, n = -3.0, 4.8, 10
    P = lambda i, v: (A0 + (A1 - A0) * i / n, 2.74 - .42 * v - .1 * math.sin(v * math.pi), -2.72 - 1.66 * v)
    top_cl = cloth(top, [[P(i, j / 2) for j in range(3)] for i in range(n + 1)], "red cream", lambda i, j: i % 2, .04)
    for i in range(n):
        a, e = P(i, 1), P(i + 1, 1)
        sheet_poly(top, [(a[0], a[1], a[2] - .005), (e[0], a[1], a[2] - .005), (e[0], a[1] - .2, a[2] - .005), ((a[0] + e[0]) / 2, a[1] - .3, a[2] - .005), (a[0], a[1] - .2, a[2] - .005)],
                   .03, "cream" if i % 2 else "red", (0, 0, -1), True)
    for x in (A0 + .1, A1 - .1):
        c(r, .07, 2.3, (x, 1.15, -4.3), "wood_d", 7)
        s(top, (x, 2.24, -4.3), (x, 2.7, -2.6), .07, "wood_d")
        c(r, .2, .12, (x, .06, -4.3), "stone_d", 8)
        col(r, "Post", (.2, 2.3, .2), (x, 1.15, -4.3))
    s(top, (A0, 2.24, -4.3), (A1, 2.24, -4.3), .09, "wood_d")
    # menu of the week on a chalk board outside
    p = bev.grp("set", r, (3.1, 0, -3.5), rot_y=14)
    for q in (-1, 1):
        b(p, (.8, 1.2, .05), (0, .6, q * .2), "wood_d", bevel=0, rot=(q * -14, 0, 0))
    a_ = math.radians(14)
    n_ = (0, math.sin(a_), -math.cos(a_))
    art(p, (0, .63, -.2), n_, [rc(0, 0, .66, .98)], "black", .04)
    for i, w in enumerate(("SOUP", "SOUP", "SOUP")):
        text(p, w, tuple(Vector((0, .63, -.2)) + Vector((0, math.cos(a_), math.sin(a_))) * (.28 - i * .28)), n_, .1, "chalk", .22, .055)
    col(r, "Board", (.8, 1.2, .5), (3.1, .6, -3.5), 14)
    # flowers in ammunition boxes under the windows
    for x in (-4.85, -2.4):
        b(r, (1.5, .22, .26), (x, .82, ZF - .38), "wood_d", bevel=0)
        g = random.Random(int(x * 10))
        for i in range(6):
            q = x - .6 + i * .24
            ball(r, (q, 1.0 + g.uniform(-.03, .05), ZF - .38), .13, "grass_d", 5)
            ball(r, (q + .04, 1.12, ZF - .42), .06, g.choice(("red_l", "yellow", "white")), 5)
    # ================ the whistle of the shift, on its own pipe at the corner
    wx, wz = -6.72, -3.1
    c(r, .09, 4.0, (wx, 2.0, wz), "rust", 8)
    c(r, .22, .14, (wx, .07, wz), "steel_d", 8)
    c(r, .16, .1, (wx, 1.3, wz), "steel_d", 8)
    c(r, .19, .16, (wx, 4.06, wz), "yellow_d", 9)
    rev(r, [(4.12, .13), (4.26, .13), (4.27, .05), (4.36, .05), (4.37, .17), (4.75, .17), (4.86, .05), (4.95, .04)], (wx, 0, wz), "yellow", 9)
    s(r, (wx + .1, 4.2, wz), (wx + .5, 4.3, wz), .05, "steel_d")
    s(r, (wx + .48, 4.3, wz), (wx + .42, 2.2, wz + .1), .025, "red")
    c(r, .05, .14, (wx + .42, 2.15, wz + .1), "red", 6)
    bx(r, (.1, .1, .8), (wx, 2.7, wz + .4), "steel_d")
    c(r, .16, .12, (wx, 3.55, wz - .13), "steel_d", 8, "z")
    rev(wh, [(-.02, .13), (.1, .12), (.18, .05)], (wx, 3.55, wz - .18), "glow_amber", 8, rot=(-90, 0, 0))
    col(r, "Whistle", (.35, 4, .35), (wx, 2, wz))
    # ================ the room
    longtable(r, -4.55, .75, 3.1, 1)
    longtable(r, -1.65, .75, 3.1, 8)
    zb = ZB - .18
    # helmets of the shift: seven names, six helmets
    b(r, (3.6, .16, .08), (-1.6, 1.85, zb - .02), "wood_d", bevel=0)
    for i in range(7):
        x = -3.13 + i * .51
        s(r, (x, 1.86, zb - .04), (x, 1.88, zb - .24), .04, "iron")
        art(r, (x, 1.62, zb), (0, 0, -1), [rc(0, 0, .3, .1)], "white")
        if i != 4:
            helmet(r, (x, 1.8, zb - .22), ("yellow", "yellow", "white", "yellow", "", "red", "yellow")[i], 180, 1.15, (-32, 180, 0))
    art(r, (-3.13 + 4 * .51, 1.62, zb), (0, 0, -1), [[(-.17, -.05), (-.12, -.05), (-.02, .05), (-.07, .05)]], "black", .03)
    # counter, kitchen behind it
    b(r, (4.3, .92, .6), (3.55, .46, 1.62), "pine", bevel=0)
    b(r, (4.5, .09, .8), (3.55, .96, 1.6), "wood_d wood wood_l", bevel=0)
    art(r, (3.55, .48, 1.32), (0, 0, -1), [rc(-1.6 + i * .8, 0, .62, .6) for i in range(5)], "pine_d")
    col(r, "Counter", (4.5, 1.0, .8), (3.55, .5, 1.6))
    c(r, .13, .12, (1.7, 1.055, 1.65), "white", 8)
    for i in range(3):
        mug(r, (2.15 + i * .16, 1.0, 1.5 + .1 * (i % 2)), "white")
    b(r, (.55, .34, .4), (4.9, 1.17, 1.62), "steel_d steel steel_l", bevel=0)             # the till
    b(r, (.42, .16, .06), (4.9, 1.4, 1.5), "black", bevel=0, rot=(-20, 0, 0))
    c(r, .24, .3, (3.2, 1.15, 1.6), "steel_d steel steel_l", 10, tone=tone3)                # soup, what else
    c(r, .2, .02, (3.2, 1.31, 1.6), "rust_l", 10)
    s(r, (3.2, 1.28, 1.6), (3.45, 1.62, 1.68), .035, "steel_l")
    b(r, (1.3, .9, .7), (3.8, .45, zb - .37), "steel_d steel steel_l", bevel=0)              # stove
    art(r, (3.8, .42, zb - .72), (0, 0, -1), [rc(0, 0, .8, .45)], "black")
    for e, k in ((-.33, "red"), (.33, "steel_d")):
        c(r, .22, .24, (3.8 + e, 1.02, zb - .36), k, 9)
    b(r, (1.3, .4, .7), (3.8, 2.0, zb - .37), "steel_d steel steel_l", bevel=0, taper=.6)
    bx(r, (.4, .7, .34), (3.8, 2.5, zb - .3), "steel")
    b(r, (.8, 1.75, .7), (5.75, .875, zb - .4), "white", bevel=.04)                       # fridge
    art(r, (5.75, .9, zb - .75), (0, 0, -1), [rc(0, .28, .72, .03), rc(-.28, 0, .05, .35), rc(-.28, .5, .05, .25)], "steel_d")
    b(r, (1.5, .9, .6), (2.35, .45, zb - .32), "wood_d wood stone_l", bevel=0)
    for i, k in enumerate(("red", "vein", "grass_d", "red")):
        ball(r, (1.95 + i * .2, .98, zb - .3 + .08 * (i % 2)), .1, k, 6)
    col(r, "Kitchen", (4.6, 1.2, .72), (3.88, .6, zb - .37))
    b(r, (1.7, .9, .05), (2.2, 2.1, zb - .02), "wood_d", bevel=0)
    art(r, (2.2, 2.1, zb - .05), (0, 0, -1), [rc(0, 0, 1.56, .76)], "black")
    text(r, "SOUP", (2.2, 2.27, zb - .05), (0, 0, -1), .16, "chalk", .2, .026)
    text(r, "0.40", (2.2, 1.95, zb - .05), (0, 0, -1), .1, "yellow", .24, .026)
    # corner by the side door: a round table for the foreman's cards, a crate of bottles
    c(r, .52, .07, (4.6, .74, -1.1), "wood_l", 10)
    c(r, .07, .7, (4.6, .36, -1.1), "wood_d", 6)
    c(r, .3, .05, (4.6, .035, -1.1), "wood_d", 8)
    for i in range(5):
        a = i * 1.3
        art(r, (4.6 + math.cos(a) * .28, .775, -1.1 + math.sin(a) * .26), (0, 1, 0), [bar(-.06, -.03, .06, .03, .1)], "white" if i % 2 else "red_l", .012 + .003 * i, up=(0, 0, 1))
    chair(r, 3.8, -1.2, 90, "red_l", "red_d")
    chair(r, 4.55, -.25, 185, "red_l", "red_d")
    col(r, "Cards", (1.3, .8, 1.1), (4.4, .4, -.95))
    for i, x in enumerate((-5.72, -5.76)):
        b(r, (.5, .32, .7), (x, .16 + i * .315, 3.3), "yellow_d" if i else "red_d", bevel=0)
    for i in range(6):
        c(r, .05, .16, (-5.88 + .25 * (i % 2), .69, 3.1 + .2 * (i // 2)), "pine", 5)
    col(r, "Crates", (.6, .8, .8), (-5.85, .4, 3.3))
    NOTES["Quarry_Canteen"] = "Double door to -z at x 0.9, 2.2 m clear; side door to +x at z -0.9, 1.8 m clear. Light_Whistle and the whistle stand outside at (-6.72, 4.3, -3.1)."


# ================================================================ the weigh house

@building("Quarry_WeighHouse", (6, 4, 5), 3800)
def weigh_house(r):
    """Nothing leaves the quarry without a number."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    X, ZF, ZB, H = 2.6, -1.75, 2.1, 2.7
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    flat(fl, planks(-X, X, ZF, ZB, 9, ("wood", "wood_l", "wood_d"), .5) + planks(-X, X, -2.42, ZF, 2, ("wood_l", "wood"), .34))
    DX, DW = 1.35, 1.65
    KEYS = "cream cream_d cream"
    wf, wl, wb = [(-1.15, 1.9, 1.0, 2.1)], [(.2, 2.4, 1.0, 2.1)], [(1.2, 1.2, 1.2, 2.1)]
    hole = lambda W: [(a - w / 2, a + w / 2, y0, y1) for a, w, y0, y1 in W]
    for sd, ax, d, a0, a1, W, D, cut in ((f, "z", ZF, -X, X, wf, (DX, DW, 2.25), CUT), (bk, "z", ZB, -X, X, wb, None, None), (lf, "x", -X, ZF + .12, ZB - .12, wl, None, CUT), (rt, "x", X, ZF + .12, ZB - .12, [], None, None)):
        hs = hole(W) + ([(D[0] - D[1] / 2, D[0] + D[1] / 2, -1, D[2])] if D else [])
        boards(r, top, ax, d, a0, a1, H, int(d * 9), KEYS, [(h[0] - .04, h[1] + .04, h[2], h[3]) for h in hs], cut, .43, .18, .3)
        for e0, e1 in _gaps(a0, a1, [(h[0], h[1]) for h in hs if h[2] < 0]):
            sd.box((e0 + e1) / 2, .17, e1 - e0 + .02, .34, .34, "stone_d stone_d stone_l")
        for a, w, y0, y1 in W:
            window(sd, a, y0, y1, w, "blue", .36, 3 if w > 1.5 else 2, 1)
        wallcol(r, ax, d, a0 - (.1 if ax == "z" else 0), a1 + (.1 if ax == "z" else 0), H, [D[:2]] if D else (), .3, "Wall" if ax == "z" else "Side")
    for x, z, cut in ((-X, ZF, 1), (X, ZF, 1), (-X, ZB, 1), (X, ZB, 0)):
        post(r, top, x, z, .3, H, "blue", CUT if cut else None)
    doorframe(f, DX, DW, 2.2, "blue", .36, .14)
    leaf(r, (DX + DW / 2 + .02, 0, ZF + .22), 1.5, 2.1, -88, "blue_d", "iron", False)
    # the hatch where the drivers hand in their papers
    f.box(-1.15, .93, 2.2, .08, .42, "wood_l", .3)
    for e in (-1, 1):
        f.bar(-1.15 + e * .85, .55, -1.15 + e * .85, .92, .07, "wood_d", .28)
    b(r, (.34, .04, .24), (-1.5, .985, ZF - .34), "white", bevel=0, rot_y=12)
    # roof: one slope, falls to the front
    sheetroof(top, "x", 2.86, 2.36, 2.72, 3.2, 4, (0, 0), 6, 2, .1, "steel_l steel rust", (0, 0, 1, 1, 2), "blue_d", mono=True, dust=3)
    for sd, e in ((lf, -1), (rt, 1)):
        sd.on(top).poly([(ZF, H - .06), (ZB, H - .06), (ZB, 3.14), (ZF, 2.8)], .06, "cream_d")
    bk.on(top).box(0, 2.93, 2 * X, .5, .16, "cream_d")
    # the big dial, legible from the lorry
    for e in (-1, 1):
        s(top, (-1.1 + e * .4, 2.85, -2.2), (-1.1 + e * .4, 3.5, -2.2), .09, "steel_d")
        s(top, (-1.1 + e * .4, 3.4, -2.2), (-1.1 + e * .4, 2.95, -1.5), .07, "steel_d")
    c(top, .56, .2, (-1.1, 3.44, -2.32), "blue_d", 14, "z")
    art(top, (-1.1, 3.44, -2.42), (0, 0, -1), [dsc(0, 0, .48, 14)], "white")
    art(top, (-1.1, 3.44, -2.42), (0, 0, -1), [bar(math.sin(a) * .34, math.cos(a) * .34, math.sin(a) * .44, math.cos(a) * .44, .045) for a in [math.radians(-135 + 30 * i) for i in range(10)]], "black", .026)
    art(top, (-1.1, 3.44, -2.42), (0, 0, -1), [bar(-.07, -.07, .28, .26, .055), dsc(0, 0, .08, 8)], "red", .04)
    # board WEIGH over the door
    b(top, (2.3, .62, .1), (1.3, 3.36, -2.24), "stone_l", bevel=0)
    text(top, "WEIGH", (1.3, 3.36, -2.29), (0, 0, -1), .25, "blue_d", .24)
    for e in (-1, 1):
        s(top, (1.3 + e * .8, 2.8, -2.16), (1.3 + e * .8, 3.6, -2.16), .07, "steel_d")
    c(top, .07, .9, (2.2, 3.5, 1.2), "steel_d", 6)
    c(top, .14, .07, (2.2, 3.965, 1.2), "steel", 6)
    # ================ inside: beam scale, ledgers, a cold coffee
    b(r, (.7, .8, 2.2), (-X + .5, .4, .2), "wood_d wood wood_l", bevel=0)
    col(r, "Desk", (.75, .9, 2.2), (-X + .5, .45, .2))
    b(r, (.4, .05, .55), (-X + .5, .815, .1), "white", bevel=0, rot_y=8)
    b(r, (.4, .1, .3), (-X + .45, .84, .85), "red_d", bevel=0, rot_y=-14)
    b(r, (.36, .08, .28), (-X + .47, .925, .84), "blue_d", bevel=0, rot_y=10)
    mug(r, (-X + .62, .8, -.45), "white")
    chair(r, -.95, .15, 95, "red_l", "red_d")
    b(r, (.5, 1.25, .5), (-.6, .62, ZB - .4), "blue_d blue blue", bevel=0)                  # the scale itself
    c(r, .42, .16, (-.6, 1.55, ZB - .4), "yellow_d", 12, "z")
    art(r, (-.6, 1.55, ZB - .48), (0, 0, -1), [dsc(0, 0, .35, 12)], "white")
    art(r, (-.6, 1.55, ZB - .48), (0, 0, -1), [bar(0, 0, -.2, .2, .04)], "red", .026)
    col(r, "Scale", (.6, 1.9, .6), (-.6, .95, ZB - .4))
    rack(r, X - .36, .9, 1.7, -90, 5, 1.9, 3, .4, "books", "wood_d", "wood")
    b(r, (.5, .62, .5), (.42, .31, ZB - .4), "steel_d", bevel=.03)                       # safe
    c(r, .1, .06, (.42, .36, ZB - .67), "yellow", 8, "z")
    col(r, "Safe", (.55, .7, .6), (.42, .35, ZB - .4))
    helmet(r, (.42, .61, ZB - .4), "white", 40)
    art(r, (.35, 1.75, ZB - .1), (0, 0, -1), [rc(0, 0, .5, .66)], "white", .03)
    art(r, (.35, 1.75, ZB - .1), (0, 0, -1), [rc(0, .18, .42, .24)], "water", .043)
    art(r, (.35, 1.75, ZB - .1), (0, 0, -1), [rc(-.15 + .1 * i, -.04 - .1 * j, .06, .05) for i in range(4) for j in range(3)], "steel_d", .043)
    NOTES["Quarry_WeighHouse"] = "Door to -z at x 1.35, 1.65 m clear. The hatch and the dial look to -z, the long window to -x: the scale belongs in front or on the left."


# ================================================================ the powder magazine

def benches(r, X, Z0, Z1, layers, seed, keys="stone stone_d rock stone_l"):
    """Quarried hill: layers of rock, each an irregular slab set back from the one below. layers: [(y0, y1, share, inset at the front)]."""
    g = random.Random(seed)
    for y0, y1, q, zf in layers:
        lo, hi, n = [], [], 13
        for i in range(n + 1):
            a = math.pi * i / n
            k = g.uniform(.9, 1.0)
            cx, sz = math.cos(a), math.sin(a)
            x = X * q * math.copysign(abs(cx) ** .55, cx) * (k if 0 < i < n else 1)
            z = Z0 + zf + (Z1 - Z0 - zf) * (.4 + .6 * q) * abs(sz) ** .5 * (k if 0 < i < n else 1)
            lo.append((x, z))
            t_ = g.uniform(.9, .97)
            hi.append((x * t_, Z0 + zf + (z - Z0 - zf) * t_))
        m0 = len(lo)
        v = [(x, y0, z) for x, z in lo] + [(x * .995, y0 + (y1 - y0) * .8, z) for x, z in lo] + [(x, y1 + g.uniform(-.1, 0), z) for x, z in hi]
        f, t = [], []
        for ring in (0, 1):
            for i in range(m0):
                j = (i + 1) % m0
                f.append([ring * m0 + i, ring * m0 + j, (ring + 1) * m0 + j, (ring + 1) * m0 + i])
                t.append(3 if ring else g.choice((0, 0, 1, 2)))
        f.append(list(range(2 * m0, 3 * m0)))
        t.append(0)
        _from(mesh(r, v, f, keys, t))


def flame(x, y, k):
    return [[(x, y - .5 * k), (x + .3 * k, y - .38 * k), (x + .38 * k, y - .08 * k), (x + .26 * k, y + .16 * k), (x + .16 * k, y + .02 * k), (x + .1 * k, y + .36 * k), (x - .06 * k, y + .62 * k),
             (x - .1 * k, y + .24 * k), (x - .26 * k, y + .08 * k), (x - .36 * k, y - .16 * k), (x - .26 * k, y - .4 * k)]]


def warnsign(r, at, n, k, pic="flame"):
    """Explosives: a diamond in powder red."""
    art(r, at, n, [[(0, -.72 * k), (.72 * k, 0), (0, .72 * k), (-.72 * k, 0)]], "white")
    art(r, at, n, [[(0, -.62 * k), (.62 * k, 0), (0, .62 * k), (-.62 * k, 0)]], "powder", .026)
    art(r, at, n, flame(0, 0, .62 * k), "black", .039)


@building("Quarry_Magazine", (14, 6, 8), 3600)
def magazine(r):
    """Forty tons of powder behind three meters of rock. The door is always shut, the lamp is always on."""
    lamp = group(r, "Light_Warn")
    ZF = -2.55
    benches(r, 6.98, ZF + .25, 4.6, [(-.05, 1.9, 1.0, .0), (1.8, 3.5, .84, .03), (3.4, 4.75, .66, .06), (4.65, 6.0, .44, .7)], 8)
    g = random.Random(6)
    for x, y, z, q in ((-6.0, 1.85, .6, .5), (-5.0, 3.45, 1.0, .42), (4.05, 4.62, .5, .5), (5.9, 1.85, 1.6, .55), (-3.4, 4.7, 1.8, .45)):
        b(r, (q * 1.7, q, q * 1.3), (x, y + q * .4, z), "stone_d stone stone_l", bevel=q * .22, rot_y=g.uniform(0, 90), taper=.8)
    # front of cast concrete, stepped like a gable
    prof = [(-6.4, 0), (-6.4, 2.2), (-5.1, 2.2), (-5.1, 3.6), (-3.6, 3.6), (-3.6, 5.0), (3.6, 5.0), (3.6, 3.6), (5.1, 3.6), (5.1, 2.2), (6.4, 2.2), (6.4, 0)]
    prismz(r, prof, ZF, ZF + .9, "concrete concrete_d", None)
    for x0, x1, y in ((-6.5, -5.0, 2.2), (-5.2, -3.5, 3.6), (-3.7, 3.7, 5.0), (3.5, 5.2, 3.6), (5.0, 6.5, 2.2)):
        b(r, (x1 - x0, .2, 1.12), ((x0 + x1) / 2, y + .06, ZF + .43), "concrete_d concrete stone_l", bevel=0)
    f = Side(r, "z", -1, ZF)
    for x in (-5.75, 5.75):                                                      # wing walls hold the slope
        prism(r, [(ZF + .3, 0), (-3.95, 0), (-3.95, 1.0), (ZF + .3, 2.1)], .28, (x, 0, 0), "concrete_d concrete stone_l")
    # shuttering lines and damp
    f.many([(rc(x, 1.75 if abs(x) > 4 else 2.5, .05, 3.3 if abs(x) < 5 else 2.0), "concrete_d") for x in (-4.3, 4.3)] + [(rc(e * 4.35, 1.2, 1.4, .05), "concrete_d") for e in (-1, 1)], .012)
    for x, y, w, h in ((-3.2, 4.85, .5, 1.3), (3.1, 4.85, .7, .9), (4.7, 3.45, .4, 1.1)):
        streak(r, (x, y, ZF), w, h, "run", "z", -1, .02)
    # the gate: frame, two leaves of riveted steel, wheel and bars
    GW, GH = 4.0, 3.5
    for e in (-1, 1):
        f.box(e * (GW / 2 + .22), GH / 2, .46, GH, .5, "steel_d", .1)
        fo = Side(r, "z", -1, ZF - .35)
        hazstripes(fo, e * (GW / 2 + .22), 0, GH, .45, .012, "yellow", .5)
    f.box(0, GH + .22, GW + .9, .46, .56, "steel_d steel_d stone_l", .1)
    for e in (-1, 1):
        f.box(e * GW / 4, GH / 2, GW / 2 - .04, GH, .2, "powder", .08)
        for y in (.35, 1.75, 3.15):
            f.box(e * GW / 4, y, GW / 2 - .16, .22, .12, "powder_d", .2)
        for a in (.2, GW / 2 - .2):
            f.box(e * a, GH / 2, .18, GH - .1, .1, "powder_d", .18)
        for y in (.35, 1.75, 3.15):                                              # rivets
            f.many([(dsc(e * (.42 + .4 * i), y, .045, 6), "rust_l") for i in range(4)], .272)
        for y in (.9, 2.7):
            f.box(e * (GW / 2 - .02), y, .2, .4, .3, "steel", .2)
    warnsign(r, (-1.0, 2.45, ZF - .18), (0, 0, -1), .62)
    warnsign(r, (1.0, 2.45, ZF - .18), (0, 0, -1), .62)
    hoop(r, .3, .035, (.0, 1.75, ZF - .42), "yellow", 10, 4, "z")
    for i in range(3):
        a = math.pi * i / 3
        s(r, (-math.cos(a) * .3, 1.75 - math.sin(a) * .3, ZF - .42), (math.cos(a) * .3, 1.75 + math.sin(a) * .3, ZF - .42), .045, "yellow_d")
    c(r, .08, .3, (0, 1.75, ZF - .3), "steel", 6, "z")
    b(r, (2.6, .16, .16), (0, 1.12, ZF - .3), "steel_d steel steel_l", bevel=0)             # bar with the padlock
    b(r, (.26, .28, .14), (0, .98, ZF - .4), "yellow", bevel=0)
    # lettering and lamp
    text(r, "MAGAZINE", (0, 4.42, ZF), (0, 0, -1), .36, "black", .24)
    b(r, (.8, .34, .6), (0, 5.27, ZF + .32), "steel_d", bevel=0)
    rev(lamp, [(5.42, .3), (5.76, .28), (5.93, .15)], (0, 0, ZF + .3), "glow_red", 9)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        s(r, (math.cos(a) * .27, 5.4, ZF + .3 + math.sin(a) * .27), (math.cos(a) * .3, 5.9, ZF + .3 + math.sin(a) * .3), .035, "steel_d")
    # rules on the left, the board of the powderman on the right
    b(r, (1.5, 1.1, .08), (-4.2, 1.75, ZF - .05), "white", bevel=0)
    text(r, "NO FIRE", (-4.2, 1.98, ZF - .09), (0, 0, -1), .115, "red_d", .24)
    text(r, "NO PHONE", (-4.2, 1.7, ZF - .09), (0, 0, -1), .1, "black", .24)
    text(r, "NO HURRY", (-4.2, 1.45, ZF - .09), (0, 0, -1), .1, "black", .24)
    b(r, (1.3, .8, .08), (4.25, 1.75, ZF - .05), "pine_d", bevel=0)
    text(r, "HORN", (4.25, 1.95, ZF - .09), (0, 0, -1), .1, "chalk", .22)
    text(r, "COUNT", (4.25, 1.73, ZF - .09), (0, 0, -1), .1, "chalk", .22)
    text(r, "FIRE", (4.25, 1.51, ZF - .09), (0, 0, -1), .1, "yellow_l", .22)
    # sand buckets on hooks
    for i in range(3):
        x = 3.85 + i * .4
        c(r, .1, .24, (x, 1.0, ZF - .15), "powder", 7, r2=.14)
        c(r, .12, .02, (x, 1.115, ZF - .15), "stone_l", 7)
    bx(r, (1.3, .1, .14), (4.25, 1.14, ZF - .03), "wood_d")
    # sandbags at the wings
    g = random.Random(3)
    for e in (-1, 1):
        for j in range(3):
            for i in range(3 - j):
                b(r, (.74, .26, .42), (e * (3.0 + i * .7 + j * .35), .13 + j * .24, ZF - .62 + g.uniform(-.04, .04)), "canvas_d canvas stone", bevel=.07, rot_y=g.uniform(-7, 7))
        col(r, "Sandbags", (2.1, .75, .5), (e * 3.7, .37, ZF - .62))
    # air shafts and the lightning rod in the hill
    for x, z, h in ((-3.8, .5, 5.45), (3.7, .9, 5.4)):
        c(r, .24, 1.6, (x, h - .7, z), "steel", 8)
        c(r, .4, .22, (x, h + .1, z), "rust", 8, r2=.12)
    c(r, .05, 1.0, (2.0, 5.5, 2.0), "steel_d", 5)
    for x, y, z, q in ((-5.2, 3.6, .2, .45), (-1.9, 5.95, -.1, .4), (5.2, 3.6, .7, .5), (6.2, 2.0, .3, .4)):
        bev.blob("p", (q, q * .7, q), (x, y, z), [m("grass_d"), m("pine"), m("grass")], r, seed=int(x * 7), subdiv=1)
    col(r, "Front", (12.8, 4.5, 1.2), (0, 2.25, ZF + .45))
    col(r, "Hill", (12.6, 5, 5.6), (0, 2.5, 1.0))
    for e in (-1, 1):
        col(r, "Wing", (.6, 2, 1.6), (e * 5.75, 1, -3.2))
    NOTES["Quarry_Magazine"] = "Solid, not to be entered. The gate looks to -z, 4 m wide. Light_Warn over the gate at (0, 5.6, -2.25). Its back and sides are rock facets, it may be pushed into the wall."


# ================================================================ the hut that starts the crusher

@building("Quarry_ControlHut", (4, 4, 4), 1500)
def control_hut(r):
    """One lever, one lamp and the best view of the jaws."""
    lamp = group(r, "Light_Warn")
    X0, X1, Z0, Z1 = -1.25, 1.75, -.95, 1.75
    cx, cz = (X0 + X1) / 2, (Z0 + Z1) / 2
    b(r, (3.9, .24, 3.94), (0, .12, 0), "concrete_d concrete concrete", bevel=0)
    b(r, (X1 - X0, .95, Z1 - Z0), (cx, .7, cz), "yellow_d yellow yellow_l", bevel=0)
    b(r, (X1 - X0 - .2, 1.5, Z1 - Z0 - .2), (cx, 1.85, cz), "glass_d glass glass", bevel=0)
    for x in (X0, X1):
        for z in (Z0, Z1):
            b(r, (.2, 3.0, .2), (x, 1.7, z), "yellow_d", bevel=0)
    for z in (Z0, Z1):
        bx(r, (X1 - X0 + .1, .14, .16), (cx, 1.2, z), "yellow_d")
        bx(r, (X1 - X0 + .1, .3, .18), (cx, 2.7, z), "yellow")
        for x in (cx - .5, cx + .5):
            bx(r, (.08, 1.4, .1), (x, 1.95, z - .02 * (1 if z > 0 else -1)), "yellow_d")
    for x in (X0, X1):
        bx(r, (.16, .14, Z1 - Z0 - .1), (x, 1.2, cz), "yellow_d")
        bx(r, (.18, .3, Z1 - Z0 - .1), (x, 2.7, cz), "yellow")
        bx(r, (.1, 1.4, .08), (x + (.02 if x < 0 else -.02), 1.95, cz + .1), "yellow_d")
    f, l_ = Side(r, "z", -1, Z0), Side(r, "x", -1, X0)
    # the crushed-stone chevrons and the sign
    f.many([([(X0 + .15 + i * .42, .28), (X0 + .36 + i * .42, .28), (X0 + .7 + i * .42, 1.08), (X0 + .49 + i * .42, 1.08)], "black") for i in range(6)], .012)
    for sd, a in ((f, cx), (l_, cz)):                                             # shine on the panes
        sd.many([([(a - .3, 1.35), (a - .1, 1.35), (a + .4, 2.5), (a + .2, 2.5)], "water_l")], -.085)
    b(r, (3.6, .16, 3.4), (cx, 2.95, cz - .1), "steel_d steel steel_l", bevel=0)
    b(r, (3.3, .1, 3.1), (cx, 3.07, cz - .1), "steel_d steel concrete", bevel=0)
    b(r, (2.4, .56, .1), (cx, 3.38, Z0 - .12), "white", bevel=0)
    text(r, "CRUSHER", (cx, 3.38, Z0 - .17), (0, 0, -1), .19, "red_d", .24)
    for e in (-1, 1):
        s(r, (cx + e * .8, 3.0, Z0 - .04), (cx + e * .8, 3.62, Z0 - .04), .07, "steel_d")
    b(r, (.5, .12, .5), (1.2, 3.16, 1.0), "steel_d", bevel=0)
    rev(lamp, [(3.2, .2), (3.46, .19), (3.6, .1)], (1.2, 0, 1.0), "glow_amber", 9)
    c(r, .03, .9, (1.55, 3.52, .5), "steel_d", 5)
    # door on the back, a fan that never worked on the side
    b(r, (.5, .5, .3), (X1 + .1, 1.0, .2), "steel_l", bevel=0)
    art(r, (X1 + .35, 1.0, .2), (1, 0, 0), [dsc(0, 0, .19, 8)], "black")
    # lever on its stand, at the corner the camera sees
    lx, lz = -1.45, -1.5
    b(r, (.6, .8, .5), (lx, .62, lz), "steel_d steel steel_l", bevel=.04)
    b(r, (.66, .06, .56), (lx, 1.04, lz), "yellow_d yellow yellow_l", bevel=0)
    bx(r, (.14, .02, .4), (lx, 1.08, lz), "black")
    art(r, (lx, .66, lz - .25), (0, 0, -1), [rc(0, .12, .4, .07), rc(0, -.02, .4, .05), rc(0, -.12, .28, .05)], "white")
    p = pivot(r, "Anim_Lever", (lx, 1.02, lz))
    axle(s(p, (0, 0, 0), (0, .68, .26), .07, "steel_l"))
    axle(ball(p, (0, .72, .275), .12, "red", 8))
    tube(r, [(lx + .25, .5, lz + .1), (lx + .55, .3, lz + .2), (lx + .9, .3, lz + .45), (lx + .95, .5, Z0 + .1)], .035, "black", 4)
    # stool and thermos of the operator
    c(r, .2, .06, (.7, .72, -1.5), "red", 9)
    c(r, .04, .5, (.7, .46, -1.5), "steel_d", 5)
    c(r, .17, .04, (.7, .25, -1.5), "steel_d", 8)
    c(r, .07, .26, (.62, .88, -1.48), "pine", 7)
    c(r, .075, .06, (.62, 1.03, -1.48), "steel_l", 7)
    col(r, "Hut", (X1 - X0 + .2, 3, Z1 - Z0 + .2), (cx, 1.5, cz))
    col(r, "Lever", (.66, 1.1, .56), (lx, .55, lz))
    NOTES["Quarry_ControlHut"] = "Solid. The lever Anim_Lever stands at (-1.45, 1.02, -1.5) and turns around x: 0 = off, about -45 degrees = pulled to the front. Light_Warn on the roof."


# ================================================================ site trailers

def wagon_wheel(r, x, z, R=.36):
    c(r, R, .2, (x, R, z), "tire", 10, "z")
    c(r, R * .55, .24, (x, R, z), "yellow", 7, "z")


@building("Quarry_SiteTrailer_A", (6, 3, 2.6), 1700)
def trailer_a(r):
    """The old wooden wagon with the round roof. Somebody waters the geraniums."""
    X0, X1, Z0, Z1, Y0, H = -2.7, 2.3, -.78, 1.02, .62, 2.35
    cx, cz = (X0 + X1) / 2, (Z0 + Z1) / 2
    boards(r, r, "z", Z0 + .08, X0, X1, H, 3, "blue blue_d blue", [(.75, 1.65, Y0, H)], None, .4, .14, Y0)
    b(r, (X1 - X0 - .1, H - Y0, Z1 - Z0 - .22), (cx, (H + Y0) / 2, cz + .06), "blue_d blue blue", bevel=0)
    for x in (X0, X1):
        for z in (Z0, Z1):
            bx(r, (.14, H - Y0 + .04, .14), (x, (H + Y0) / 2, z), "white")
    lf, f = Side(r, "x", -1, X0 + .05), Side(r, "z", -1, Z0 + .02)
    lf.many([(rect(Z0 + .1 + i * .45, Z0 + .1 + i * .45 + .04, Y0 + .1, H), "blue_d") for i in range(1, 4)], .012)
    b(r, (X1 - X0 + .1, .16, Z1 - Z0 - .1), (cx, Y0 - .06, cz), "steel_d", bevel=0)
    # barrel roof
    n, prof = 7, []
    for i in range(n + 1):
        a = math.pi * (.14 + .72 * i / n)
        prof.append((cz - math.cos(a) * 1.3, H - .52 + math.sin(a) * 1.06 + .02))
    ins = [(z * .97 + cz * .03, y - .1) for z, y in prof]
    v = [(x, y, z) for x in (X0 - .22, X1 + .22) for z, y in prof + ins[::-1]]
    M = len(prof) * 2
    _from(mesh(r, v, [[i, (i + 1) % M, M + (i + 1) % M, M + i] for i in range(M)] + [[i, i + 1, M - 2 - i, M - 1 - i] for i in range(n)] + [[M + i, M + i + 1, 2 * M - 2 - i, 2 * M - 1 - i] for i in range(n)],
               "steel steel_l rust steel_d", [(0, 1, 0, 1, 2, 1, 0)[i] if i < n else 3 for i in range(M)] + [3] * (2 * n)))
    for x in (X0 + .02, X1 - .02):                                               # the round ends
        art(r, (x + (.035 if x > 0 else -.035), 0, 0), (1 if x > 0 else -1, 0, 0), [[((z if x < 0 else z) * (-1 if x < 0 else 1), y) for z, y in [(Z0, H - .05)] + ins + [(Z1, H - .05)]]], "white", .02)
    # windows, door, steps
    window(f, -1.35, 1.25, 2.05, 1.1, "white", .22, 2, 1, shut="red")
    b(r, (1.2, .2, .22), (-1.35, 1.02, Z0 - .16), "wood_d", bevel=0)
    for i in range(5):
        ball(r, (-1.8 + i * .22, 1.17, Z0 - .16), .12, "grass_d", 5)
        ball(r, (-1.76 + i * .22, 1.28, Z0 - .18), .07, "red_l", 5)
    window(lf, cz, 1.3, 2.0, .9, "white", .2, 2, 1, sill=False)
    f.box(1.2, (Y0 + H) / 2 - .02, .86, H - Y0 - .06, .12, "white", -.01)
    f.box(1.2, (Y0 + H) / 2 - .02, .72, H - Y0 - .2, .12, "red", .02)
    f.many([(rc(1.2, 1.85, .4, .4), "glass"), (rc(1.45, 1.4, .06, .16), "yellow")], .092)
    for i in range(3):
        b(r, (.86, .07, .28), (1.2, .5 - i * .17, Z0 - .02 - i * .2), "wood_d wood wood_l", bevel=0)
    for e in (-1, 1):
        s(r, (1.2 + e * .38, .55, Z0 + .06), (1.2 + e * .38, .02, Z0 - .56), .06, "steel_d", .1)
    # running gear, drawbar on a brick
    for x in (-1.75, 1.75):
        for z in (Z0 + .22, Z1 - .2):
            wagon_wheel(r, x, z)
        bx(r, (.1, .1, 1.6), (x, .37, cz), "steel_d")
        bx(r, (.3, .3, 1.2), (x, .5, cz), "steel_d")
    for e in (-1, 1):
        s(r, (X1, .52, cz + e * .5), (2.86, .36, cz), .09, "yellow")
    hoop(r, .09, .03, (2.88, .36, cz), "steel_d", 8, 4)
    b(r, (.24, .32, .24), (2.74, .16, cz), "stone_d stone stone_l", bevel=0)
    c(r, .08, .7, (-1.7, 2.62, .62), "steel_d", 7)
    c(r, .15, .07, (-1.7, 2.965, .62), "rust", 7)
    col(r, "Wagon", (X1 - X0 + .2, 2.8, Z1 - Z0 + .1), (cx, 1.4, cz))
    col(r, "Steps", (.9, .6, .5), (1.2, .3, Z0 - .25))
    NOTES["Quarry_SiteTrailer_A"] = "Solid. Door and flower window look to -z, drawbar to +x."


@building("Quarry_SiteTrailer_B", (6, 3, 2.6), 1700)
def trailer_b(r):
    """Site office in a steel box: plans, permits, and a fan heater nobody needs here."""
    X, Z0, Z1, Y0, H = 2.85, -.62, 1.18, .26, 2.6
    cz = (Z0 + Z1) / 2
    b(r, (2 * X - .1, H - Y0 - .1, Z1 - Z0 - .1), (0, (H + Y0) / 2, cz), "cream_d cream cream", bevel=0)
    for x in (-X, X):
        for z in (Z0, Z1):
            bx(r, (.18, H - Y0, .18), (x, (H + Y0) / 2, z), "steel_d")
    for y in (Y0 + .08, H - .06):
        for z in (Z0, Z1):
            bx(r, (2 * X, .18, .16), (0, y, z), "yellow")
        for x in (-X, X):
            bx(r, (.16, .18, Z1 - Z0), (x, y, cz), "yellow")
    f, lf = Side(r, "z", -1, Z0 + .05), Side(r, "x", -1, -X + .05)
    f.many([(rect(-X + .16 + i * .32, -X + .22 + i * .32, Y0 + .16, H - .14), "cream_d") for i in range(1, 17)], .012)
    lf.many([(rect(Z0 + .1 + i * .32, Z0 + .16 + i * .32, Y0 + .16, H - .14), "cream_d") for i in range(1, 6)], .012)
    b(r, (2 * X + .2, .1, Z1 - Z0 + .24), (0, H + .06, cz), "steel_d steel concrete", bevel=0)
    for x in (-2.3, 0, 2.3):
        for z in (Z0 + .2, Z1 - .2):
            b(r, (.4, .28, .3), (x, .13, z), "wood_d wood wood_l", bevel=0)
    window(f, -1.5, 1.15, 2.05, 1.5, "white", .24, 3, 1)
    window(f, 2.1, 1.3, 2.05, .8, "white", .24, 2, 1)
    window(lf, .15, 1.2, 2.0, 1.0, "white", .24, 2, 1)
    f.box(.55, 1.32, 1.0, 2.1, .14, "white", 0)
    f.box(.55, 1.3, .84, 1.98, .14, "pine", .03)
    f.many([(rc(.55, 1.8, .5, .5), "glass"), (rc(.24, 1.2, .06, .16), "yellow")], .115)
    # stairs of grating
    for i in range(2):
        b(r, (1.1, .06, .3), (.55, .26 - i * .12 + .02, Z0 - .16 - i * .28), "steel", bevel=0)
    for e in (-1, 1):
        bx(r, (.05, .26, .56), (.55 + e * .53, .13, Z0 - .3), "steel_d")
    # air conditioner, dish, plans on the roof
    b(r, (1.0, .32, .8), (-1.6, H + .25, .3), "steel_d steel_l white", bevel=0)
    art(r, (-1.6, H + .41, .3), (0, 1, 0), [dsc(0, 0, .28, 10)], "black", up=(0, 0, 1))
    art(r, (-1.6, H + .41, .3), (0, 1, 0), [rc(0, 0, .5, .05), rc(0, 0, .05, .5)], "steel_l", .026, up=(0, 0, 1))
    c(r, .03, .3, (1.7, H + .2, .5), "steel_d", 5)
    # notice board with the plan of the day
    f.box(-2.55, 1.6, .5, .7, .06, "wood_d", .03)
    f.many([(rc(-2.62, 1.72, .22, .28), "white"), (rc(-2.44, 1.5, .18, .22), "yellow_l"), (rc(-2.66, 1.42, .14, .16), "water_l")], .072)
    # plastic chair and a cable drum as a desk
    c(r, .3, .06, (2.2, .5, Z0 - .37), "wood_l", 10)
    c(r, .16, .42, (2.2, .26, Z0 - .37), "wood_d", 8)
    c(r, .3, .06, (2.2, .04, Z0 - .37), "wood_l", 10)
    mug(r, (2.1, .53, Z0 - .45), "red")
    b(r, (.34, .03, .24), (2.27, .545, Z0 - .3), "white", bevel=0, rot_y=20)
    col(r, "Office", (2 * X + .2, 2.7, Z1 - Z0 + .2), (0, 1.35, cz))
    col(r, "Drum", (.7, .55, .7), (2.2, .27, Z0 - .37))
    NOTES["Quarry_SiteTrailer_B"] = "Solid. Door and windows look to -z."


# ================================================================ the ropeway

ROPE = 2.25        # metres from the floor of the bucket (its origin) up to the rope
LANE = 1.7         # the ropes run at x -LANE and +LANE along z


def bullwheel(r, at, key="yellow", hub="red"):
    p = pivot(r, "Anim_Wheel", at)
    R = LANE - .04
    rev(p, [(-.1, R - .16), (-.1, R + .03), (-.03, R - .04), (.03, R - .04), (.1, R + .03), (.1, R - .16)], (0, 0, 0), key + " " + key + "_d", 18, tone=lambda k, i: 1 if k in (1, 2, 3) else 0, closed=True)
    for i in range(6):
        a = math.pi * i / 3
        s(p, (math.cos(a) * .2, 0, math.sin(a) * .2), (math.cos(a) * (R - .1), 0, math.sin(a) * (R - .1)), .15, key + ("_l" if i % 2 else ""), .12)
    axle(c(p, .3, .32, (0, 0, 0), hub, 8))
    return p


def ropes(r, z0, z1, wheel_z):
    """Both strands and the half circle around the wheel is hidden in its groove."""
    for x in (-LANE, LANE):
        o = axle(s(r, (x, ROPE, z0), (x, ROPE, z1), .075, "black"))
        o["held"] = True


@building("Quarry_CableTop", (9, 9, 8), 3400, spins=(("Anim_Wheel", "y"),))
def cable_top(r):
    """Head of the ropeway: a roof on four legs, the big wheel, and the falcon that gave the company its name."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    X, ZF, ZB, H = 3.7, -3.3, 3.35, 5.6
    flat(fl, slabs(-4.2, 4.2, -3.85, 3.85, 7, 6, 11))
    hazline(fl, -LANE - 1.3, -LANE + 1.3, -3.8, .3, .034, .52, .14)
    art(fl, (-LANE, .034, -1.75), (0, 1, 0), [[(-.5, .2), (0, -.45), (.5, .2), (.5, .55), (0, -.1), (-.5, .55)]], "yellow", .0, up=(0, 0, 1))
    splat(fl, -2.4, 1.6, .7, "steel_d", .034, 3)
    # legs on their feet, girders, struts above head height
    for x in (-X, X):
        for z in (ZF, ZB):
            b(r, (.8, .36, .8), (x, .18, z), "concrete_d concrete stone_l", bevel=0)
            bx(r, (.34, 2.5, .34), (x, 1.5, z), "rust")
            bx(top, (.34, H - 2.75, .34), (x, (H + 2.75) / 2, z), "rust")
            bx(r, (.4, .12, .4), (x, 2.7, z), "rust_d")
            col(r, "Leg", (.7, 3, .7), (x, 1.5, z))
        for e in (-1, 1):
            s(top, (x + .02 * e, 3.0, e * 3.2), (x + .02 * e, H - .2, -e * 3.2), .14, "rust_d")
        bx(top, (.3, .36, ZB - ZF + .9), (x, H + .1, (ZF + ZB) / 2), "rust")
    for z in (ZF, 0.0, ZB):
        bx(top, (2 * X + .9, .34, .28), (0, H + .12, z), "rust_l" if z == ZF else "rust")
    for e in (-1, 1):
        s(top, (e * X, 4.0, ZF), (e * 2.2, H, ZF), .16, "rust_d")
    # roof, ridge along z: the gable with the sign looks to the camera
    RZ, E, RY = 4.2, H + .22, 7.55
    sheetroof(top, "z", 3.85, RZ, E, RY, 31, (0, .0), 7, 2, .11, "steel_l steel rust", (0, 0, 0, 1, 1, 2), "rust_d", dust=5)
    g_ = Side(top, "z", -1, -3.74)
    g_.poly([(-3.75, E + .02), (3.75, E + .02), (0, RY)], .02, "blue_d")
    Side(top, "z", 1, ZB + .1).poly([(-3.75, E + .02), (3.75, E + .02), (0, RY)], .02, "blue_d")
    art(top, (0, 6.6, -3.76), (0, 0, -1), [flag_poly(0, 0, 1.15)], "vein", .02)
    b(top, (5.0, .72, .12), (0, 5.36, -3.7), "white", bevel=0)
    for x in (-1.8, 1.8):
        bx(top, (.12, .5, .5), (x, 5.62, -3.5), "rust_d")
    text(top, "KESTREL LINE", (0, 5.36, -3.76), (0, 0, -1), .27, "red_d", .23)
    # lantern on the ridge with the weather falcon
    b(top, (1.5, .5, 1.7), (0, RY + .24, .3), "rust_d rust rust", bevel=0)
    b(top, (1.8, .12, 2.0), (0, RY + .54, .3), "steel_d steel steel_l", bevel=0, taper=.86)
    c(top, .04, .8, (0, 8.5, .3), "steel_d", 5)
    P = [(x, y) for x, y in flag_poly(0, 0, .42)]
    v = [(x, 8.72 + y, .3 + e * .025) for e in (-1, 1) for x, y in P]
    n = len(P)
    _from(mesh(top, v, [list(range(n)), list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], "vein"))
    # the wheel on its drive
    WZ = 1.35
    bullwheel(r, (0, ROPE, WZ))
    ropes(r, -3.98, WZ, WZ)
    axle(c(r, .16, ROPE - .1, (0, (ROPE - .1) / 2, WZ), "steel_d", 8))
    axle(b(r, (1.3, .95, 1.1), (0, .5, WZ), "pine_d pine pine", bevel=.06))
    axle(c(r, .42, .5, (0, 1.15, WZ), "pine_d", 10, r2=.24))
    axle(c(r, .36, 1.1, (-1.15, .62, WZ), "yellow", 10, "x"))
    axle(b(r, (.9, .3, .7), (-1.2, .15, WZ), "steel_d", bevel=0))
    for i in range(3):
        axle(c(r, .39, .06, (-.85 - i * .28, .62, WZ), "yellow_d", 10, "x"))
    col(r, "Drive", (2.4, 1.3, 1.2), (-.55, .65, WZ))
    # back wall against the wind, desk, bench with somebody's lunch
    boards(r, r, "z", ZB - .02, -X + .2, X - .2, 2.5, 6, "rust rust_d rust", w=.72, t=.12, low=.08)
    col(r, "Back", (2 * X, 2.6, .3), (0, 1.3, ZB))
    b(r, (.95, .95, .55), (-2.7, .49, 2.75), "blue_d blue blue", bevel=0)
    b(r, (1.05, .08, .7), (-2.7, 1.0, 2.7), "steel_d", bevel=0, rot=(-12, 0, 0))
    for i, k in enumerate(("glow_red", "glow_green", "glow_amber")):
        c(r, .055, .06, (-2.95 + i * .2, 1.05, 2.66), k, 6)
    s(r, (-2.36, 1.0, 2.6), (-2.3, 1.42, 2.44), .05, "steel_l")
    ball(r, (-2.3, 1.44, 2.43), .08, "red", 6)
    col(r, "Desk", (1.05, 1.1, .7), (-2.7, .55, 2.72))
    b(r, (1.7, .08, .42), (2.3, .48, 2.95), "wood_d wood wood_l", bevel=0)
    for e in (-1, 1):
        bx(r, (.08, .44, .36), (2.3 + e * .7, .22, 2.95), "steel_d")
    b(r, (.34, .2, .2), (2.0, .62, 2.95), "red", bevel=0)
    c(r, .06, .24, (2.4, .64, 2.95), "pine", 7)
    helmet(r, (2.85, .52, 2.92), "yellow", 150)
    col(r, "Bench", (1.7, .6, .45), (2.3, .3, 2.95))
    # bell on the front leg
    c(r, .15, .22, (X - .02, 2.1, ZF - .3), "vein", 8, r2=.07)
    s(r, (X, 2.24, ZF), (X, 2.24, ZF - .36), .06, "steel_d")
    # ore that fell beside the bucket
    lumps(r, [(3.6, .02, -1.2), (3.3, .02, -.6), (3.75, .02, -.3), (.1, .02, -2.9), (-.3, .02, -3.3)], "stone_d stone vein", 6, (.18, .34))
    NOTES["Quarry_CableTop"] = (f"The ropes leave to -z at x -{LANE} and +{LANE}, {ROPE} m above the floor. Buckets start at x -{LANE}, z -1.7 (marked berth), open side +x. "
                                "Anim_Wheel turns around y. Deco_Roof: roof and upper frame.")


@building("Quarry_CableMast", (4.1, 10, 1.9), 900)
def cable_mast(r):
    """Lattice mast. The arms are wide enough for a bucket to pass between rope and mast."""
    Y = 9.5
    b(r, (1.9, .5, 1.9), (0, .25, 0), "concrete_d concrete stone_l", bevel=.08)
    at = lambda e, q, y: (e * (.72 - .44 * y / Y), y, q * (.72 - .44 * y / Y))
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, at(e, q, .4), at(e, q, Y + .1), .14, "rust")
    lv = [.5, 2.5, 4.3, 5.9, 7.3, 8.5, Y]
    for i, (y0, y1) in enumerate(zip(lv, lv[1:])):
        for e in (-1, 1):
            a, d = (1, -1) if i % 2 else (-1, 1)
            s(r, at(e, a, y0), at(e, d, y1), .07, "rust_d")
            s(r, at(a, e, y0), at(d, e, y1), .07, "rust_d")
        if i:
            for e in (-1, 1):
                s(r, at(e, -1, y0), at(e, 1, y0), .06, "rust_l")
                s(r, at(-1, e, y0), at(1, e, y0), .06, "rust_l")
    b(r, (3.96, .26, .36), (0, Y, 0), "yellow_d yellow yellow_l", bevel=0)
    for e in (-1, 1):
        s(r, (e * .32, Y - 1.1, 0), (e * 1.5, Y - .1, 0), .1, "yellow_d")
        x = e * LANE
        b(r, (.16, .1, 1.5), (x, Y + .15, 0), "steel_d", bevel=0)                          # saddle with four rollers
        for z in (-.55, -.18, .18, .55):
            c(r, .13, .12, (x, Y + .27, z), "steel_l", 8, "x")
        s(r, (e * 1.92, Y, 0), (e * 1.92, Y + .42, 0), .07, "red")
        bx(r, (.2, .06, .5), (e * 1.93, Y + .42, 0), "red")
    b(r, (.7, .1, .7), (0, Y + .17, 0), "yellow_d", bevel=0)
    c(r, .05, .3, (0, Y + .34, 0), "red", 6)
    bx(r, (1.3, .08, .08), (0, 2.6, -.63), "rust_l")
    b(r, (.62, .62, .06), (0, 2.6, -.68), "white", bevel=0)
    text(r, "3", (0, 2.6, -.71), (0, 0, -1), .24, "black", .26)
    col(r, "Mast", (1.7, 4, 1.7), (0, 2, 0))
    NOTES["Quarry_CableMast"] = f"4.1 m wide instead of 2: the ropes lie at x -{LANE} and +{LANE}, height 9.9, and run along z. Foot 1.9 x 1.9."


@building("Quarry_CableEnd", (5, 6, 5), 1900, spins=(("Anim_Wheel", "y"),))
def cable_end(r):
    """Foot of the ropeway: the return wheel on a sledge, pulled tight by a block of the quarry's own stone."""
    Y = 5.75
    WZ = .75
    b(r, (3.0, .3, 2.6), (0, .15, -1.18), "concrete_d concrete stone_l", bevel=.05)
    for e in (-1, 1):
        for z0, z1 in ((-2.4, -1.87), (-1.15, -1.63)):
            s(r, (e * 1.05, .2, z0), (e * .72, Y, z1), .2, "rust")
        for y in (1.3, 4.4):
            k = y / Y
            s(r, (e * (1.05 - .33 * k), y, -2.4 + .53 * k), (e * (1.05 - .33 * k), y, -1.15 - .48 * k), .11, "rust_d")
    b(r, (1.9, .26, .62), (0, Y, -1.75), "yellow_d yellow yellow_l", bevel=0)
    c(r, .3, .16, (0, Y - .1, -1.42), "steel_l", 10, "x")
    # counterweight: a sawn block in a cage, chained
    b(r, (1.15, 1.25, .8), (0, 3.05, -1.77), "stone_d stone stone_l", bevel=.05)
    for e in (-1, 1):
        bx(r, (.1, 1.4, .9), (e * .4, 3.05, -1.77), "steel_d")
        s(r, (e * .4, 3.7, -1.77), (0, 4.2, -1.77), .06, "steel_d")
    s(r, (0, 4.15, -1.77), (0, Y - .05, -1.77), .06, "black")
    text(r, "3T", (0, 3.05, -2.17), (0, 0, -1), .24, "red_d", .24)
    # sledge and wheel
    for e in (-1, 1):
        bx(r, (.16, .16, 3.1), (e * .5, 1.02, .6), "steel_d")
        for z in (-.5, 1.9):
            bx(r, (.16, .95, .16), (e * .5, .5, z), "steel_d")
    axle(b(r, (1.3, .3, 1.0), (0, 1.25, WZ), "red_d red red_l", bevel=0))
    axle(c(r, .16, 1.0, (0, 1.7, WZ), "steel_d", 8))
    s(r, (0, 1.28, WZ - .4), (0, 1.28, -1.1), .06, "black")
    c(r, .2, .14, (0, 1.42, -1.1), "steel_l", 9, "x")
    bx(r, (1.7, .12, .12), (0, 1.42, -1.1), "rust_d")
    s(r, (0, 1.42, -1.27), (0, Y - .1, -1.17), .05, "black")
    b(r, (1.3, .1, .3), (0, .05, 1.9), "concrete", bevel=0)
    bullwheel(r, (0, ROPE, WZ))
    ropes(r, WZ, 2.48, WZ)
    # lamp post with the word everybody wants to read here
    b(r, (1.7, .56, .1), (0, 5.05, -2.2), "white", bevel=0)
    text(r, "GET OFF", (0, 5.05, -2.25), (0, 0, -1), .15, "red_d", .24)
    for e in (-1, 1):
        bx(r, (.08, .08, .4), (e * .6, 5.05, -2.0), "steel_d")
    lumps(r, [(-1.9, 0, 1.4), (-2.2, 0, .8), (1.9, 0, -1.6), (2.2, 0, -1.1), (-1.7, 0, -1.9), (2.25, 0, 2.2), (-2.25, 0, 2.2), (-2.2, 0, -2.2)], "stone_d stone vein stone_l", 3, (.22, .5))
    col(r, "Tower", (2.6, 5, 1.7), (0, 2.5, -1.7))
    col(r, "Sledge", (1.3, 1.6, 2.6), (0, .8, .7))
    NOTES["Quarry_CableEnd"] = f"The ropes arrive from +z at x -{LANE} and +{LANE}, {ROPE} m high. With CableTop unrotated and this unrotated the lanes match. Anim_Wheel turns around y."


@building("Quarry_OreBucket", (2.2, 2.6, 2.2), 700)
def ore_bucket(r):
    """One ton of stone, or one player with bad ideas."""
    W, h = 1.0, .95
    b(r, (1.98, .1, 1.98), (0, .05, 0), "rust_d rust_d steel", bevel=0)
    # three walls that lean out a little, thick enough to be seen from above
    wall = [((-W, -W), (-W, W), "x"), ((-W, -W), (W, -W), "z"), ((-W, W), (W, W), "z")]
    prism(r, [(-1.0, .08), (1.0, .08), (1.0, h), (-1.0, h)], .05, (-W + .0, 0, 0), "yellow_d yellow yellow_l")
    for e in (-1, 1):
        prismz(r, [(-W + .04, .08), (W - .04, .08), (W - .04, .62), (.55, h), (-W + .04, h)], e * (W - .05) - .05, e * (W - .05) + .05, "yellow yellow_d")
        for x in (-.55, .5):
            bx(r, (.1, h - .22 if x < 0 else .6, .07), (x, .5 if x < 0 else .4, e * (W + .02)), "yellow_d")
        s(r, (-W, h, e * (W - .05)), (.58, h, e * (W - .05)), .1, "rust")
        s(r, (.55, h, e * (W - .05)), (W, .6, e * (W - .05)), .1, "rust")
    s(r, (-W, h, -W), (-W, h, W), .13, "rust")
    b(r, (.16, .06, 1.7), (W, .1, 0), "steel_l", bevel=0)
    for z in (-.55, .55):
        bx(r, (.07, h - .2, .1), (-W - .06, .5, z), "yellow_d")
    text(r, "7", (-W - .05, .52, 0), (-1, 0, 0), .32, "black", .26)
    # hanger: two arms, yoke, carriage with two wheels above the rope
    for e in (-1, 1):
        s(r, (0, .3, e * (W + .04)), (0, 1.55, e * (W + .04)), .1, "steel_d")
        s(r, (0, 1.52, e * (W + .04)), (0, 2.0, e * .42), .1, "steel_d")
        c(r, .11, .14, (0, .72, e * (W + .02)), "steel_l", 8, "z")
    bx(r, (.16, .14, 1.0), (0, 2.02, 0), "steel_d")
    for e in (-1, 1):
        bx(r, (.05, .5, .86), (e * .11, 2.28, 0), "red")
        c(r, .15, .2, (0, 2.45, e * .28), "steel_l", 9, "x")
    # what the last load left behind
    lumps(r, [(-.7, .1, -.7), (-.75, .1, -.35), (-.45, .1, -.75), (-.72, .1, .72)], "stone_d stone vein stone_l", 5, (.16, .3))
    col(r, "Wall", (.14, 1.0, 2.1), (-W, .5, 0))
    for e in (-1, 1):
        col(r, "Wall", (2.0, 1.0, .14), (0, .5, e * W))
    NOTES["Quarry_OreBucket"] = f"Rope along local z, {ROPE} m above the origin, between the red plates. Open to +x. Inside 1.85 x 1.8 m, headroom 1.95 m under the yoke."


# ================================================================ the screening tower

@building("Quarry_ScreenTower", (6, 11, 6), 3000)
def screen_tower(r):
    """Shakes the mountain into three sizes: big, middle, dust."""
    L = 2.1
    for x in (-L, L):
        for z in (-L, L):
            bx(r, (.7, .3, .7), (x, .15, z), "concrete")
            bx(r, (.28, 9.7, .28), (x, 5.0, z), "steel_d")
    lv = [2.7, 5.2, 7.7, 9.7]
    for y in lv:
        for e in (-1, 1):
            bx(r, (2 * L, .24, .2), (0, y, e * L), "yellow")
            bx(r, (.2, .24, 2 * L), (e * L, y, 0), "yellow")
    for i, (y0, y1) in enumerate(zip(lv, lv[1:])):
        for e in (-1, 1):
            d = 1 if (i % 2) else -1
            s(r, (e * L, y0 + .1, -d * L), (e * L, y1 - .1, d * L), .1, "steel")
            s(r, (-d * L, y0 + .1, L), (d * L, y1 - .1, L), .1, "steel") if e > 0 else None
    # three screen boxes, tilted against each other
    for i, (y, tilt, k) in enumerate(((8.35, 14, "red"), (5.95, -14, "yellow"), (3.6, 14, "red"))):
        p = bev.grp("set", r, (0, y, 0), rot=(0, 0, tilt))
        for e in (-1, 1):
            b(p, (3.7, .8, .14), (0, 0, e * 1.62), k + "_d " + k + " " + k + "_l", bevel=0)
            for x in (-1.65, 1.65):
                h_ = math.sin(math.radians(tilt)) * x
                s(r, (x, y + h_, e * 1.6), (x * 1.1, y + h_ + .05, e * 2.1), .1, "steel_d")
                s(r, (x * 1.1, y + h_ + .05, e * 2.1), (x * 1.24, y + h_ + .05, e * 2.1), .16, "steel_d", .4)
            for x in (-1.3, 0, 1.3):
                bx(p, (.14, .7, .1), (x, 0, e * 1.72), k + "_d")
        bx(p, (3.6, .1, 3.2), (0, -.2, 0), "stone_d")
        for j in range(9):
            bx(p, (.07, .07, 3.2), (-1.6 + j * .4, -.1, 0), "steel_l" if j % 2 else "steel_d")
        bx(p, (.14, .7, 3.2), ((-1.8) if tilt < 0 else 1.8, .0, 0), k)
        lumps(p, [(-1.0 + .5 * j, -.16, (-.9, .6, -.2, 1.0, -.6)[j]) for j in range(5)], ("stone_d stone", "stone stone_l", "stone_l stone")[i], i + 3, ((.4, .55), (.25, .36), (.16, .24))[i])
    # feed hopper on top with its deck and rails
    c(r, .75, 1.2, (.6, 9.95, 0), "rust_d", 4, r2=1.5, rot=(0, 45, 0))
    for x in (-.2, 1.4):
        bx(r, (.16, .2, 2 * L), (x, 9.7, 0), "yellow_d")
    hop = bev.grp("set", r, (.6, 10.55, 0))
    for e in (-1, 1):
        bx(hop, (2.3, .3, .12), (0, .05, e * 1.12), "yellow")
        bx(hop, (.12, .3, 2.2), (e * 1.12, .05, 0), "yellow")
    heap(r, 1.0, .42, "stone_d stone stone_l", 4, 8, 2, (.6, 10.52, 0))
    bx(r, (1.6, .08, 2 * L + 1.5), (-1.75, 9.86, 0), "steel")
    rails(r, [(-2.5, 2.8), (-2.5, 0), (-2.5, -2.8), (-1.0, -2.8)], 9.88, "yellow_l", 1.0)
    ladder(r, -2.42, -1.2, .1, 9.9, "yellow_l", "z", .5, .5)
    # chutes to three heaps
    for (p0, p1, k) in (((-1.9, 2.9, 0.9), (-2.45, 1.35, 1.2), "red"), ((.5, 2.6, -1.6), (.5, 1.3, -2.45), "yellow"), ((1.9, 2.9, 0), (2.5, 1.2, 0), "red")):
        s(r, p0, p1, .8, k, .34)
        s(r, p0, (p0[0] * .7, p0[1] + 1.0, p0[2] * .7), .6, "steel_d", .4)
    heap(r, .95, 1.15, "stone_d stone stone_l", 5, 9, 3, (-1.95, 0, 1.4))
    heap(r, 1.0, 1.1, "stone stone_l rock_l", 6, 9, 3, (.5, 0, -1.95))
    heap(r, .95, 1.0, "stone_l chalk rock_l", 7, 9, 3, (1.95, 0, .2))
    lumps(r, [(-2.6, 0, .4), (-1.1, 0, 2.3), (-2.7, 0, 2.5), (-1.6, 0, .3)], "stone_d stone", 8, (.3, .5))
    # drive with its belt guard
    b(r, (.9, .6, .7), (2.35, 5.65, -1.2), "blue_d blue blue", bevel=0)
    c(r, .5, .16, (2.62, 5.7, -.5), "yellow_d", 10, "x")
    b(r, (1.9, 1.0, .1), (0, 7.35, -L - .12), "white", bevel=0)
    text(r, "1 2 3", (0, 7.35, -L - .17), (0, 0, -1), .3, "black", .24)
    col(r, "Tower", (4.6, 10, 4.6), (0, 5, 0))
    col(r, "Heap", (1.7, 1, 1.7), (-2.0, .5, 1.4))
    col(r, "Heap", (1.8, 1, .9), (.5, .5, -2.5))
    NOTES["Quarry_ScreenTower"] = "Solid. Ladder and deck on -x."
