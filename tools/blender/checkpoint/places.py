"""Checkpoint Zero: the places (package P2, design section 5): border station in the west, village in the east, river between them.

The game camera looks from (-x, -z) and 50 degrees down. A building that can be entered: its walls on -z and -x are low in Body, what
is above the cut is Wall_S and Wall_W, inner walls are Inner_*, the roof is Roof. Wall_S, Wall_W and Roof go while the player is inside.
Floors are mosaics in one plane at 2 cm, paint lies at least 1 cm above.
A wall is a Wall(r, p0, p1): p0 is its left and p1 its right end for somebody who stands outside. a runs from the middle to the
right (south wall: a = x, west wall: a = -z, east wall: a = z, north wall: a = -x), y is up, o is out of the wall.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

from checkpoint.kit import *  # noqa: F401,F403
from checkpoint.kit import _owner, _tree
from home import Home

CUT = 1.1          # metres: height of the camera side walls while the roof is hidden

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
    "X": ((0, 0, 1, 1.6), (0, 1.6, 1, 0)),
})


def s(r, p0, p1, w, key, h=None):
    """Bar between two points. Only thin ones go without end caps."""
    return bev.seg("p", p0, p1, w, h or w, m(key), r) if w >= .06 else Y.s(r, p0, p1, w, key, h)


def rc(x, y, w, h):
    """Rectangle around its middle, for art()."""
    return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]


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


def cells(a0, a1, y0, y1, holes, cut=None):
    """Splits a wall into upright strips between the holes (a0, a1, y0, y1): [(a0, a1, y0, y1)]."""
    xs = sorted({a0, a1} | {q for h in holes for q in h[:2] if a0 < q < a1})
    out = []
    for p, q in zip(xs, xs[1:]):
        for u, v in _gaps(y0, y1, [(h[2], h[3]) for h in holes if h[0] < (p + q) / 2 < h[1]]):
            out += [(p, q, u, min(v, cut)), (p, q, max(u, cut) + .034, v)] if cut and u < cut < v else [(p, q, u, v)]
    return out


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


def sag(p0, p1, drop, n):
    a, e = Vector(p0), Vector(p1)
    return [tuple(a.lerp(e, i / n) - Vector((0, drop * 4 * (i / n) * (1 - i / n), 0))) for i in range(n + 1)]


def swing(prefix, axis, a0, a1, steps=9, first=0):
    """Check: the arm moves from a0 to a1 degrees without cutting through anything that stands still."""
    def check(r):
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 0, 1)), "z": Vector((0, 1, 0))}[axis]
        return moved(r, prefix, [Matrix.Rotation(math.radians((-1 if axis == "y" else 1) * (a0 + (a1 - a0) * i / (steps - 1))), 4, ax) for i in range(first, steps)])
    return check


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


def wallcol(r, ax, d, a0, a1, H, doors=(), t=.5, name="Wall"):
    for e0, e1 in _gaps(a0, a1, [(a - w / 2, a + w / 2) for a, w in doors]):
        L, c0 = e1 - e0, (e0 + e1) / 2
        col(r, name, (L, H, t) if ax == "z" else (t, H, L), (c0, H / 2, d) if ax == "z" else (d, H / 2, c0))


def cone(r, at, rad, h, key, n=4, rot=None):
    """Spike with its foot at at."""
    v = [polar(rad, 2 * math.pi * (i + .5) / n) for i in range(n)] + [(0, h, 0)]
    return mesh(r, v, [[i, (i + 1) % n, n] for i in range(n)] + [list(range(n))], key, None, at, rot)


def lift(prefix, y0, y1, steps=7):
    """Check: the part moves along y from y0 to y1."""
    return lambda r: moved(r, prefix, [Matrix.Translation((0, 0, y0 + (y1 - y0) * i / (steps - 1))) for i in range(steps)])


def hexbox(r, lo, hi, key):
    """Closed body between two rings; three keys: underside, sides, top."""
    n, k = len(lo), len(key.split())
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return _from(mesh(r, list(lo) + list(hi), f, key, [min(1, k - 1)] * n + [0, k - 1]))


class Wall:
    """See the top of the file. Every wall, also a slanted one of a tram nose."""

    def __init__(self, r, p0, p1, mid=None):
        self.r, self.p0, self.p1 = r, Vector((p0[0], 0, p0[1])), Vector((p1[0], 0, p1[1]))
        self.L = (self.p1 - self.p0).length
        self.d = (self.p1 - self.p0) / self.L
        self.n = Vector((self.d.z, 0, -self.d.x))
        self.c = (self.p0 + self.p1) / 2 if mid is None else Vector((mid[0], 0, mid[1]))
        self.yaw = math.degrees(math.atan2(-self.d.z, self.d.x))

    def on(self, r):
        w = Wall(r, (self.p0.x, self.p0.z), (self.p1.x, self.p1.z))
        w.c = self.c
        return w

    def at(self, a, y, o=0.0):
        return tuple(self.c + self.d * a + self.n * o + Vector((0, y, 0)))

    def box(self, a, y, w, h, d, key, o=0.0, bevel=0, **k):
        return _from(b(self.r, (w, h, d), self.at(a, y, o), key, bevel, rot_y=self.yaw, **k))

    def many(self, polys, t):
        return _from(skin(self.r, [([self.at(a, y, t) for a, y in pts], k, tuple(self.n)) for pts, k in polys]))

    def poly(self, pts, t, key):
        return self.many([(pts, key)], t)

    def quad(self, a, y, w, h, t, key):
        return self.poly(rc(a, y, w, h), t, key)

    def bar(self, a0, y0, a1, y1, w, key, o=.05, h=None):
        return _from(s(self.r, self.at(a0, y0, o), self.at(a1, y1, o), w, key, h))

    def disc(self, a, y, rad, t, key, n=12, rad0=0.0, start=0.0):
        pt = lambda q, i: (a + math.cos(start + 2 * math.pi * i / n) * q, y + math.sin(start + 2 * math.pi * i / n) * q)
        if rad0 <= 0:
            return self.poly([pt(rad, i) for i in range(n)], t, key)
        return self.many([([pt(rad0, i), pt(rad, i), pt(rad, i + 1), pt(rad0, i + 1)], key) for i in range(n)], t)

    def plate(self, pts, o0, o1, key):
        """Flat shape [(a, y)] with a thickness from o0 to o1."""
        return hexbox(self.r, [self.at(a, y, o0) for a, y in pts], [self.at(a, y, o1) for a, y in pts], key)

    def band(self, inner, outer, o0, o1, key, closed=False):
        """Moulding between two outlines: front, both flanks, the ends. Around windows, arches and dials."""
        n, V, F = len(inner), [], []
        for line, o in ((inner, o0), (inner, o1), (outer, o1), (outer, o0)):
            V += [self.at(a, y, o) for a, y in line]
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            F += [[k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i] for k in range(3)]
        if not closed:
            F += [[0, n, 2 * n, 3 * n], [n - 1, 2 * n - 1, 3 * n - 1, 4 * n - 1]]
        o = mesh(self.r, V, F, key)
        bm = bmesh.new()                # an open strip: recalc can not know what is outside, the front does
        bm.from_mesh(o.data)
        nb = Vector(bev.U(*self.n))
        fr = [f for f in bm.faces if abs(f.normal.dot(nb)) > .9]
        if fr and fr[0].normal.dot(nb) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        bm.to_mesh(o.data)
        bm.free()
        return _from(o)

    def text(self, word, a, y, size, key, t=.05, w=.24, gap=1.5):
        """Painted word, middle of its foot at (a, y), readable from outside."""
        for i, ch in enumerate(word):
            for j, (x0, y0, x1, y1) in enumerate(STROKES.get(ch, ())):
                p, q = (Vector((a + ((i - (len(word) - 1) / 2) * gap + x - .5) * size, y + v * size)) for x, v in ((x0, y0), (x1, y1)))
                e = (q - p).normalized() * w * size / 2
                f = Vector((-e.y, e.x))
                self.poly([tuple(v) for v in (p - e + f, q + e + f, q + e - f, p - e - f)], t + .011 * j, key)

    def slab(self, t, shapes, key):
        """Shapes [(points, side, outer, inner)] cut out of the wall, t thick around its plane; the numbers pick from key."""
        V, F, T = [], [], []
        for pts, ks, ko, ki in shapes:
            n, i0 = len(pts), len(V)
            V += [self.at(a, y, t / 2) for a, y in pts] + [self.at(a, y, -t / 2) for a, y in pts]
            F += [[i0 + i, i0 + (i + 1) % n, i0 + n + (i + 1) % n, i0 + n + i] for i in range(n)] + [list(range(i0, i0 + n)), list(range(i0 + n, i0 + 2 * n))]
            T += [ks] * n + [ko, ki]
        return _from(mesh(self.r, V, F, key, T))

    def solid(self, top, a0, a1, H, t, key, holes=(), cut=None, y0=0.0, tones=(0, 0, 0)):
        """Wall with square holes (a0, a1, y0, y1), the part above cut belongs to top."""
        lo, hi = [], []
        for p, q, u, v in cells(a0, a1, y0, H, holes, cut):
            (hi if cut and u >= cut - 1e-6 else lo).append(([(p, u), (q, u), (q, v), (p, v)],) + tuple(tones))
        if lo:
            self.slab(t, lo, key)
        if hi:
            self.on(top).slab(t, hi, key)

    def stones(self, a0, a1, y0, y1, seed, o, holes=(), share=.34, keys=("stone_d", "stone_l", "stone"), row=.44, w=.95):
        """Single sawn blocks that show on a wall: running bond, only some of them painted."""
        g, out = random.Random(seed), []
        n = max(1, round((y1 - y0) / row))
        row = (y1 - y0) / n
        for j in range(n):
            a = a0 - (w / 2 if j % 2 else 0)
            while a < a1:
                p, q, u, v = max(a, a0) + .03, min(a + w, a1) - .03, y0 + j * row + .025, y0 + (j + 1) * row - .025
                a += w
                if g.random() > share or q - p < .2 or any(p < h[1] + .1 and q > h[0] - .1 and u < h[3] + .1 and v > h[2] - .1 for h in holes):
                    continue
                out.append(([(p, u), (q, u), (q, v), (p, v)], g.choice(keys)))
        if out:
            self.many(out, o)


def arch(a, y0, ys, w, e=0.0, n=6, rise=1.0):
    """Outline of a round-headed opening from the left foot over the top to the right foot; e: that much bigger."""
    R = w / 2 + e
    return [(a - R, y0)] + [(a - math.cos(math.pi * i / n) * R, ys + math.sin(math.pi * i / n) * (w / 2 * rise + e)) for i in range(n + 1)] + [(a + R, y0)]


def archwin(sd, a, y0, ys, w, pane="glass_d", trim="stone_l", fw=.2, out=.12, n=6, bars=(1, 2), sill=True, glow=None, bar="timber", lit="glow_window"):
    """Round-headed window on a wall. glow: the group its light belongs to, a dark pane stays behind it."""
    sd.poly(arch(a, y0, ys, w, 0, n), .02, pane)
    if glow is not None:
        sd.on(glow).poly(arch(a, y0 + .04, ys, w, -.05, n), .034, lit)
    sd.band(arch(a, y0, ys, w, 0, n), arch(a, y0, ys, w, fw, n), -.03, out, trim)
    nx, ny = bars
    for i in range(1, nx + 1):
        x = a - w / 2 + w * i / (nx + 1)
        sd.box(x, (y0 + ys + w * .36) / 2, .07, ys - y0 + w * .36, .06, bar, .05)
    for j in range(1, ny + 1):
        sd.box(a, y0 + (ys - y0) * j / ny, w - .02, .07, .05, bar, .048)
    if sill:
        sd.box(a, y0 - .09, w + fw * 2 + .2, .18, .34, trim, .1)


def stack(r, rings, key, tone=None, caps=(True, True)):
    """Skin over rings [[(x, y, z)]] of the same count. tone(gap, side) -> colour."""
    n, V, F, T = len(rings[0]), [p for q in rings for p in q], [], []
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            F.append([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i])
            T.append(tone(k, i) if tone else 0)
    for e, on_ in zip((0, len(rings) - 1), caps):
        if on_:
            F.append(list(range(e * n, e * n + n)))
            T.append(tone(-1 if e == 0 else e, 0) if tone else 0)
    return _from(mesh(r, V, F, key, T))


def ring(R, y, n=8, at=(0, 0), start=0.0):
    return [(at[0] + math.cos(start + 2 * math.pi * i / n) * R, y, at[1] + math.sin(start + 2 * math.pi * i / n) * R) for i in range(n)]


def rct(hx, hz, y, nx=1, nz=1, at=(0, 0)):
    """Rectangle as a ring, its sides in nx and nz pieces."""
    P = [(-hx + 2 * hx * i / nx, -hz) for i in range(nx)] + [(hx, -hz + 2 * hz * i / nz) for i in range(nz)]
    P += [(-x, -z) for x, z in P]
    return [(at[0] + x, y, at[1] + z) for x, z in P]


def courses(r, rings, key, seed, dark=0, lip=.05):
    """Roof in courses: rings(t, out) -> ring at the height t (0..1), pushed out by out. Every tile field gets its own colour of key,
    the first one is the shadow under the edges."""
    g, k = random.Random(seed), len(key.split())
    out, N = [], rings["n"]
    for j in range(N):
        out += [rings["f"](j / N, lip), rings["f"]((j + 1) / N, 0.0)]

    def tone(q, i):
        if q < 0 or q % 2:
            return dark
        return k - 1 if g.random() < .13 else g.randrange(1, max(2, k - 1))
    return _from(stack(r, out, key, tone))


def ttube(r, pts, rads, key, n=6, cap=True):
    """Bent and tapered: legs, horns, tails."""
    P, R = [Vector(p) for p in pts], []
    side = None
    for i, p in enumerate(P):
        d = ((P[i + 1] - p) if i + 1 < len(P) else Vector()).normalized() + ((p - P[i - 1]) if i else Vector()).normalized()
        d.normalize()
        u = Vector((1, 0, 0)) if side is None and abs(d.x) < .8 else (Vector((0, 0, 1)) if side is None else side)
        u = (u - d * u.dot(d)).normalized()
        side, w = u, d.cross(u)
        R.append([tuple(p + (u * math.cos(2 * math.pi * k / n) + w * math.sin(2 * math.pi * k / n)) * max(rads[i], .004)) for k in range(n)])
    return stack(r, R, key)


def shell(r, grid, thick, key, tone, holes=()):
    """Closed curved plate: grid[i][j] = point of its upper side, thick(i, j) downwards. tone(part, i, j), part "top", "low" or "rim"."""
    ni, nj = len(grid), len(grid[0])
    V = [tuple(p) for q in grid for p in q] + [(p[0], p[1] - thick(i, j), p[2]) for i, q in enumerate(grid) for j, p in enumerate(q)]
    up, lo = (lambda i, j: i * nj + j), (lambda i, j: ni * nj + i * nj + j)
    F, T, E = [], [], {}
    for i in range(ni - 1):
        for j in range(nj - 1):
            if (i, j) in holes:
                continue
            q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            F += [[up(*p) for p in q], [lo(*p) for p in q[::-1]]]
            T += [tone("top", i, j), tone("low", i, j)]
            for a, d in zip(q, q[1:] + q[:1]):
                E.setdefault(frozenset((a, d)), []).append((a, d, i, j))
    for e in E.values():
        if len(e) == 1:
            a, d, i, j = e[0]
            F.append([up(*d), up(*a), lo(*a), lo(*d)])
            T.append(tone("rim", i, j))
    used = sorted({i for f in F for i in f})
    ix = {k: n for n, k in enumerate(used)}
    return _from(mesh(r, [V[i] for i in used], [[ix[i] for i in f] for f in F], key, T))


def slope(r, a, b_, c_, d, rows, cols, keys, seed, lip=.06, edge=None, light=.12):
    """Roof side in courses: a, b_ = eaves left and right, c_, d = ridge right and left. keys: the usual colours, the last one is rare."""
    g = random.Random(seed)
    A, B, C_, D = map(Vector, (a, b_, c_, d))
    n = (B - A).cross(D - A).normalized()
    n = -n if n.y < 0 else n
    P = lambda u, t, o: tuple((A.lerp(B, u)).lerp(D.lerp(C_, u), t) + n * o)
    down = tuple((A - D).normalized())
    F = []
    for k in range(rows):
        t0, t1 = k / rows, (k + 1) / rows
        F.append(([P(0, t0, 0), P(1, t0, 0), P(1, t0, lip), P(0, t0, lip)], edge or keys[0], down))
        s0 = 0 if k % 2 or cols < 3 else .5 / cols
        cuts = [0] + [s0 + i / cols for i in range(cols + 1) if .01 < s0 + i / cols < .99] + [1]
        for u, v in zip(cuts, cuts[1:]):
            key = keys[-1] if g.random() < light else g.choice(keys[:-1])
            F.append(([P(u, t0, lip), P(v, t0, lip), P(v, t1, 0), P(u, t1, 0)], key, tuple(n)))
    return _from(skin(r, F))


def letters(w, word, a, y, size, key, o0=0.0, o1=.12, sw=.24, gap=1.45, gone=()):
    """Standing letters with a thickness; readable from outside of w. gone: places of letters that have fallen off."""
    for i, ch in enumerate(word):
        for j, (x0, y0, x1, y1) in enumerate(STROKES.get(ch, ()) if i not in gone else ()):
            p, q = (Vector((a + ((i - (len(word) - 1) / 2) * gap + x - .5) * size, y + v * size)) for x, v in ((x0, y0), (x1, y1)))
            e = (q - p).normalized() * sw * size / 2
            f = Vector((-e.y, e.x))
            w.plate([tuple(v) for v in (p - e + f, q + e + f, q + e - f, p - e - f)], o0 - .012 * j, o1 + .012 * j, key)


def ground_text(r, word, x, z, size, key, y=.034, up=(1, 0), w=.2, gap=1.45):
    """Painted on the ground, up = direction (x, z) of the letters' heads."""
    u = Vector(up).normalized()
    rt = Vector((u.y, -u.x))
    for i, ch in enumerate(word):
        for j, (x0, y0, x1, y1) in enumerate(STROKES.get(ch, ())):
            p, q = (Vector((x, z)) + rt * (((i - (len(word) - 1) / 2) * gap + a - .5) * size) + u * ((v - .8) * size) for a, v in ((x0, y0), (x1, y1)))
            e = (q - p).normalized() * w * size / 2
            f = Vector((-e.y, e.x))
            flat(r, [([tuple(v) for v in (p - e + f, q + e + f, q + e - f, p - e - f)], key)], y + .011 * j)


def glaze(w, a, y0, y1, wd, trim="white", pane="glass", nx=1, ny=0, fw=.12, d=.3, o=0.0, pt=.05, sill=True):
    """Window in a hole of a wall (middle a, y0..y1, width wd): a pane that shows from both sides, frame and bars."""
    h, y = y1 - y0, (y0 + y1) / 2
    w.box(a, y, wd - .02, h - .02, pt, pane, o)
    for e in (-1, 1):
        w.box(a + e * (wd / 2 - fw / 2 + .02), y, fw, h + .04, d, trim, o)
    w.box(a, y1 - fw / 2 + .02, wd - fw, fw, d - .03, trim, o)
    w.box(a, y0 + fw / 2 - .02, wd + (.24 if sill else -fw), fw, d + (.16 if sill else -.03), trim, o + (.05 if sill else 0))
    for i in range(1, nx + 1):
        w.box(a - wd / 2 + wd * i / (nx + 1), y, .07, h - fw, .13, trim, o)
    for j in range(1, ny + 1):
        w.box(a, y0 + h * j / (ny + 1), wd - fw, .07, .11, trim, o)


def doorway(lo, hi, a, w, h, key, d=.5, post=.2, cut=CUT, o=0.0, head=.22):
    """Frame of an open doorway, split at the cut (cut None: all in lo)."""
    for e in (-1, 1):
        x = a + e * (w / 2 + post / 2 - .04)
        for y0, y1, q in ((0, min(cut - .025 if cut else h, h), lo), (cut + .06 if cut else h, h, hi)):
            if y1 > y0:
                q.box(x, (y0 + y1) / 2, post, y1 - y0, d, key, o)
    (hi if cut else lo).box(a, h + head / 2 - .04, w + 2 * post - .02, head, d + .04, key, o)


def flowers(r, pts, seed, y=0.0, keys=("poppy", "blossom", "hazard", "white"), size=.11, leaf_="grass_d grass grass_l"):
    """Tufts with blossoms: [(x, z, radius)] at height y."""
    g = random.Random(seed)
    for i, (x, z, q) in enumerate(pts):
        _from(bev.blob("p", (q, q * .75, q), (x, y + q * .3, z), ms(leaf_), r, seed=seed * 17 + i, subdiv=1, jit=.18))
        t0 = g.uniform(0, 6.28)
        for k in range(3):
            t = t0 + k * 2.1
            _from(bev.box("p", (size, size * .8, size), (x + math.cos(t) * q * .55, y + q * g.uniform(.74, .88), z + math.sin(t) * q * .55), m(g.choice(keys)), r, bevel=0, rot_y=g.uniform(0, 90)))


def flowerbox(w, a, y, L, seed, o=.24, key="white"):
    """Box of flowers under a window."""
    g = random.Random(seed)
    w.box(a, y, L, .22, .26, key, o)
    n = max(3, round(L / .44))
    for i in range(n):
        q = a - L / 2 + L * (i + .5) / n
        w.box(q, y + .17, L / n * .92, g.uniform(.16, .26), .26, g.choice(("grass", "grass_d", "grass_l")), o)
        w.box(q + g.uniform(-.05, .05), y + .32, .16, .14, .16, g.choice(("poppy", "blossom", "hazard", "white", "blossom_d")), o + g.uniform(-.05, .06))


def tiles(x0, x1, z0, z1, nx, nz, pick):
    """Floor tiles: pick(i, j) -> colour."""
    dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    return [(rect(x0 + i * dx, x0 + (i + 1) * dx, z0 + j * dz, z0 + (j + 1) * dz), pick(i, j)) for i in range(nx) for j in range(nz)]


def blot(x, z, R, seed, n=8, sq=.8):
    g = random.Random(seed)
    return [(x + math.cos(2 * math.pi * i / n) * R * g.uniform(.65, 1.1), z + math.sin(2 * math.pi * i / n) * R * sq * g.uniform(.65, 1.1)) for i in range(n)]


def rubble(r, x, z, R, seed, n=7, keys=("concrete", "concrete_d"), size=(.25, .6)):
    g = random.Random(seed)
    for i in range(n):
        a, q, w = g.uniform(0, 6.28), R * math.sqrt(g.random()), g.uniform(*size)
        h = w * g.uniform(.5, .8)
        _from(b(r, (w * g.uniform(1.0, 1.5), h, w), (x + math.cos(a) * q, h * .4, z + math.sin(a) * q), g.choice(keys), 0, rot=(g.uniform(-14, 14), g.uniform(0, 180), g.uniform(-14, 14))))


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | set(vars(Wall)) | {
    "body", "tone", "<listcomp>", "<genexpr>", "<lambda>"}


def sides(r, hx, hz, at=(0, 0)):
    """The four walls of a block: south, west, north, east."""
    x, z = at
    return [Wall(r, (x - hx, z - hz), (x + hx, z - hz)), Wall(r, (x - hx, z + hz), (x - hx, z - hz)),
            Wall(r, (x + hx, z + hz), (x - hx, z + hz)), Wall(r, (x + hx, z - hz), (x + hx, z + hz))]


# ================================================================ the luggage belt

BT = .35           # upper side of the belt


def belt_side(r, z, x0, x1, sg, rail=True, top=.42):
    """Skirt of the belt along x; the rail is on the far side only, so everybody can step on from the south."""
    w = Wall(r, (x0, z), (x1, z)) if sg < 0 else Wall(r, (x1, z), (x0, z))
    L = x1 - x0
    w.box(0, top / 2, L, top, .16, "steel_d steel steel_l")
    w.quad(0, top - .16, L, .12, .094, "petrol")
    w.quad(0, .07, L, .1, .094, "steel_d")
    n = round(L / 2)
    for i in range(n):
        a = -L / 2 + L * (i + .5) / n
        w.quad(a - .9 if L > 3.5 else a, top - .16, .05, .2, .106, "steel_l")
        if rail:
            w.box(a, .64, .09, .5, .09, "steel_d")
    if rail:
        w.box(0, .86, L, .08, .12, "hazard_d hazard hazard")


def slats(p, x0, x1, hz, y=BT):
    """Rubber slats, period 1 m: a light one around every whole metre, so the pattern is the same after a turn by 180 degrees."""
    cuts = [x0] + [k / 4 for k in range(math.ceil(x0 * 4), math.floor(x1 * 4) + 1) if k % 2 and x0 < k / 4 < x1] + [x1]
    skin(p, [([(a, y, -hz), (d, y, -hz), (d, y, hz), (a, y, hz)], "iron" if abs((a + d) / 2 - round((a + d) / 2)) < .25 else "rubber", (0, 1, 0)) for a, d in zip(cuts, cuts[1:])])
    skin(p, [([(x + u, y + .012, e * hz * .8 + v) for u, v in ((-.05, -.12), (.05, -.12), (.05, .12), (-.05, .12))], "hazard", (0, 1, 0))
             for x in range(math.ceil(x0 + .1), math.floor(x1 - .1) + 1) for e in (-1, 1)])


def cover(r, pts):
    """Steel plate over a joint, one walks across it and the belt slides below."""
    extr(r, pts, BT + .012, BT + .04, "steel_d")
    skin(r, [([(x, BT + .041, z) for x, z in pts], "steel", (0, 1, 0))])


@building("Place_Belt_4", (5, .9, 3), 700, centre=False)
def belt4(r):
    """Straight piece of 4 m along x. The slats reach a metre further back, so nothing opens while they slide."""
    belt_side(r, -1.4, -2, 2, -1, False)
    belt_side(r, 1.4, -2, 2, 1)
    p = pivot(r, "Anim_Belt")
    slats(p, -3, 2, 1.33)
    col(r, "Belt", (4, BT, 3), (0, BT / 2, 0))
    col(r, "Rail", (4, .9, .16), (0, .45, 1.42))
    NOTES["Place_Belt_4"] = ("Raster 4 m along x, frame x -2..2, top at 0.35. Anim_Belt: slide its local x from 0 to 1.0 m, then back to 0 (period 1 m). At rest the slats cover x -3..2, so they always fill the frame; the metre beyond "
                             "lies under the cover plate of a curve or exactly in the same pattern on the next straight piece or end piece.")


@building("Place_Belt_4_Flat", (5, BT + .012, 3), 700, centre=False)
def belt4flat(r):
    """Place_Belt_4 for a crossing: no rail, and the frame ends 12 mm below the slats, so nothing stands above the belt."""
    belt_side(r, -1.4, -2, 2, -1, False, BT - .012)
    belt_side(r, 1.4, -2, 2, 1, False, BT - .012)
    p = pivot(r, "Anim_Belt")
    slats(p, -3, 2, 1.33)
    col(r, "Belt", (4, BT, 3), (0, BT / 2, 0))
    NOTES["Place_Belt_4_Flat"] = ("Takes the place of one Place_Belt_4 where people walk across: same grid, same Anim_Belt (local x 0 to 1.0 m, then back to 0), no rail and no COL_Rail. "
                                  "Frame at 0.338, belt at 0.35: nothing to stumble over on top, but it is still a step of 0.35 m from the floor.")


@building("Place_BeltCurve", (4, .9, 3), 1500)
def beltcurve(r):
    """One metre straight, then a corner of 3 x 3 m that opens to -z. Two of them, the second turned by 180 degrees, shift the belt by 3 m."""
    cx, cz = -1.0, -1.5                                                 # inner corner, the pivot of the turning slats
    belt_side(r, 1.4, -2, -.96, 1)
    belt_side(r, -1.4, -2, -1.0, -1, False)
    q = pivot(r, "Anim_BeltTurn", (cx, 0, cz))
    n, R0, R1, st = 6, .17, 2.83, math.pi / 16
    P = lambda R, a, y=BT - .006: (math.sin(a) * R, y, math.cos(a) * R)
    F = []
    for i in range(n):
        a, e = st * i, st * (i + 1)
        F.append(([P(R0, a), P(R1, a), P(R1, e), P(R0, e)], "iron" if i % 2 == 0 else "rubber", (0, 1, 0)))
        if i % 2 == 0:
            for R in (.5, 2.5):
                t = (a + e) / 2
                w = .05 / R
                F.append(([P(R - .1, t - w, BT + .006), P(R + .12, t - w, BT + .006), P(R + .12, t + w, BT + .006), P(R - .1, t + w, BT + .006)], "hazard", (0, 1, 0)))
    skin(q, F)
    # cover plates over both joints: the slats turn below them and never show an end
    at = lambda R, a: (cx + math.sin(a) * R, cz + math.cos(a) * R)
    cover(r, [(-2, -1.33), (cx, -1.33), at(.17, 2 * st), at(2.83, 2 * st), at(2.83, st), at(2.83, 0), (-2, 1.33)])
    cover(r, [at(.17, 6 * st), at(.17, 8 * st), at(2.83, 8 * st), at(2.83, 7 * st), at(2.83, 6 * st)])
    for a in (2 * st + .02, 6 * st - .02):
        u, v = Vector(at(.3, a)), Vector(at(2.75, a))
        d = (v - u).normalized() * .05
        side = Vector((d.y, -d.x)) * (-1 if a < math.pi / 4 else 1)
        skin(r, [([(x, BT + .053, z) for x, z in (tuple(u), tuple(v), tuple(v - side * 1.8), tuple(u - side * 1.8))], "hazard", (0, 1, 0))])
    # the outer skirt in the round, the rail on top of it, and the plate in the corner behind
    K = 7
    arc = lambda R, y: [(cx + math.sin(math.pi / 2 * i / K) * R, y, cz + math.cos(math.pi / 2 * i / K) * R) for i in range(K + 1)]
    for R0_, R1_, y0, y1, k in ((2.82, 2.985, 0, .42, "steel"), (2.9, 2.998, .2, .32, "petrol"), (2.84, 2.96, .82, .9, "hazard")):
        V = arc(R0_, y0) + arc(R1_, y0) + arc(R1_, y1) + arc(R0_, y1)
        m_ = K + 1
        G = [[j * m_ + i, j * m_ + i + 1, ((j + 1) % 4) * m_ + i + 1, ((j + 1) % 4) * m_ + i] for i in range(K) for j in range(4)] + [[0, m_, 2 * m_, 3 * m_], [K, m_ + K, 2 * m_ + K, 3 * m_ + K]]
        o = mesh(r, V, G, k)
        o["held"] = True
    for i in (1, 3, 5):
        x, _, z = arc(2.9, 0)[i]
        bx(r, (.09, .5, .09), (x, .64, z), "steel_d")
    c(r, .2, .46, (cx + .02, .23, cz + .17), "steel_d steel_l", 8, tone=lambda f: 1 if f.normal.y > .5 else 0)
    col(r, "Belt", (4, BT, 3), (0, BT / 2, 0))
    NOTES["Place_BeltCurve"] = ("Enters at -x (z 0), a metre straight, then a corner with its centre at x 0.5 that opens to -z. The same piece turned by 180 degrees enters from +z at x -0.5 and leaves to +x. "
                                "Anim_BeltTurn: local rotation y from 0 to +22.5 degrees and back to 0 (period 22.5; runs from the straight end to the opening), for the second, turned piece from +22.5 down to 0. Keep it within 0..22.5: "
                                "cover plates hide both ends of that range. No Anim_Belt here, the straight metre is a cover plate. Two pieces shift the belt by 3 m in z: first at (x, z), second at (x + 1, z - 3) turned.")


@building("Place_BeltEnd", (4, .9, 3), 1100)
def beltend(r):
    """Where the belt comes out of the ground: a ramp plate, a drum, and the switch box. Turn it by 180 degrees for the other end."""
    belt_side(r, -1.4, -1.0, 2, -1, False)
    belt_side(r, 1.4, -1.0, 2, 1)
    p = pivot(r, "Anim_Belt")
    slats(p, -.98, 2, 1.33)
    cover(r, [(-1.0, -1.33), (.02, -1.33), (.02, 1.33), (-1.0, 1.33)])
    skin(r, [([(x, BT + .053, z) for x, z in rect(-.12, -.02, -1.3, 1.3)], "hazard", (0, 1, 0))])
    for i in range(3):                                                  # low steps with yellow edges, easy to walk up
        b(r, (.35, .1 + .09 * i, 2.94 - .03 * i), (-1.82 + .33 * i, .05 + .045 * i, 0), "steel_d steel steel_l", 0)
        bx(r, (.07, .03, 2.9), (-1.94 + .33 * i, .1 + .09 * i, 0), "hazard")
    axle(c(r, .13, 2.7, (-1.0, .24, 0), "steel_l", 8, "z"))
    b(r, (.4, .74, .36), (-1.3, .37, 1.3), "petrol_d petrol petrol_l", 0)
    bx(r, (.05, .16, .16), (-1.51, .6, 1.32), "hazard")
    rev(r, [(0, .06), (.05, .05)], (-1.53, .6, 1.32), "red", 6, axis="x")
    b(r, (.1, .16, .1), (-1.3, .76, 1.32), "iron", 0)
    lit = group(r, "Light_Belt")
    b(lit, (.15, .12, .15), (-1.3, .84, 1.32), "glow_amber", 0)
    col(r, "Step", (.5, .12, 3), (-1.75, .06, 0))
    col(r, "Step", (.5, .24, 3), (-1.25, .12, 0))
    col(r, "Belt", (3, BT, 3), (.5, BT / 2, 0))
    col(r, "Rail", (3, .9, .16), (.5, .45, 1.42))
    NOTES["Place_BeltEnd"] = "Beginning of the belt: steps at -x, belt towards +x. A cover plate over x -1..0 hides the slide. Anim_Belt: local x from 0 to 1.0 m; turned by 180 degrees (the other end) from 1.0 down to 0, so that it runs with the others."


# ================================================================ the canopy

@building("Place_Canopy", (30, 7, 26), 5000)
def canopy(r):
    """1961: the most modern border in the world. One white wing over four lanes, twelve slim legs. The wing still flies, the rest waits."""
    top, fl, lr, lg = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Red"), group(r, "Light_Green")
    sm = group(r, "Roof_Sign")
    g = random.Random(61)
    NX, NZ = 14, 10

    def lift_(x, v):
        u = (x + 15) / 30
        return (4.62 + (1.05 * ((.6 - u) / .6) ** 2 if u < .6 else .82 * ((u - .6) / .4) ** 2)) + .28 * v * v

    def pt(i, j):
        v = -1 + 2 * j / NZ
        x0, x1 = -15 + 2.6 * v * v, 12.9 + 2.1 * v * v
        x = x0 + (x1 - x0) * i / NX
        return (x, lift_(x, v), v * 13)
    grid = [[pt(i, j) for j in range(NZ + 1)] for i in range(NX + 1)]
    thick = lambda i, j: .16 + .3 * math.sin(math.pi * i / NX) ** .7 * math.sin(math.pi * j / NZ) ** .5
    holes = {(9, 7), (9, 8), (10, 7)}
    shade = {}

    def tone(part, i, j):
        if part == "low":
            return 4
        if part == "rim":
            return 2
        if i == 0:
            return 2
        if i == 1:
            return 3
        return shade.setdefault((i // 2, j), g.choice((0, 0, 0, 1, 1, 5)))
    shell(top, grid, thick, "white cream petrol coral mint concrete_l", tone, holes)
    # standing seams, and the bare ribs where the storm took three panels
    up = lambda i, j, o=.03: (grid[i][j][0], grid[i][j][1] + o, grid[i][j][2])
    for j in range(1, NZ):
        for i in range(2, NX, 3):
            e = min(i + 3, NX)
            if any((k, q) in holes for k in range(i, e) for q in (j - 1, j)):
                continue
            s(top, up(i, j), up(e, j), .09, "cream_w", .1)
    for (i, j), (k, q) in (((9, 8), (11, 8)), ((10, 7), (10, 9)), ((9, 7), (11, 7)), ((9, 7), (9, 9)), ((11, 7), (11, 8))):
        s(top, up(i, j, -.12), up(k, q, -.12), .12, "rust")
    # a row of glass eyes
    for x, v, R in ((-6.2, 0, 1.0), (-1.6, .0, .8), (2.6, 0, .6), (-4.4, .52, .6), (-4.4, -.52, .6), (.4, -.56, .5)):
        y = lift_(x, v)
        rev(top, [(-.12, R + .16), (.12, R + .14), (.13, R), (.3, R * .7), (.38, 0)], (x, y, v * 13), "petrol steel_l glass glass_d", 10, lambda k, i: 0 if k < 1 else (1 if k == 1 else 2 + (i % 3 == 0)))
    for x, z, R, sd, k in ((5.2, -6, 1.1, 1, "concrete_w"), (-8.5, 7.4, .8, 2, "concrete_w"), (7.6, 2.2, .9, 3, "grass_d"), (3.4, 9.6, .7, 4, "concrete_w")):
        q = blot(x, z, R, sd)
        o = skin(top, [([(a, lift_(a, e / 13) + .05, e) for a, e in q], k, (0, 1, 0))])
    # the name on the leading edge, one letter lies on the wing
    w = Wall(sm, (-12.9, 9.0), (-12.9, -9.0))
    letters(w, "CHECKPOINT ZERO", 0, 5.46, .84, "white", -.07, .07, .24, 1.4, gone=(6,))
    for i in range(8):
        a = -8.0 + i * 16.0 / 7
        s(sm, w.at(a, 5.05, -.1), w.at(a, 5.7, -.1), .07, "steel_d")
    w.box(0, 5.6, 17.0, .07, .08, "steel_d", -.09)
    y0 = lift_(-10.2, 0) + .06
    for q in (rect(-11.4, -10.1, .5, .7), rect(-11.4, -11.2, .7, 1.4), rect(-11.4, -10.1, 1.4, 1.6), rect(-10.3, -10.1, .7, 1.4)):
        hexbox(sm, [(x, y0 - .1, z) for x, z in q], [(x, y0 + .1, z) for x, z in q], "white")
    # light strips below
    for z in (-7.4, -2.2, 2.2, 7.4):
        for x in (-8.2, -2.2, 4.0):
            y = lift_(x + 1, z / 13) - .56
            bx(top, (2.4, .6, .3), (x + 1, y + .25, z), "steel_l")
            bx(top, (2.2, .1, .2), (x + 1, y - .07, z), "glow_white")
    # ---- twelve legs: pairs of raked fins on the islands, single ones outside
    def leg(x0, z0, x1, z1, v):
        y1 = lift_(x1, z1 / 13) - .3
        R = lambda x, z, y, a, d: [(x - a, y, z - d), (x + a, y, z - d), (x + a, y, z + d), (x - a, y, z + d)]
        t = lambda y: (x0 + (x1 - x0) * y / y1, z0 + (z1 - z0) * y / y1)
        stack(r, [R(*t(.1), .1, .17, .24), R(*t(1.15), 1.15, .175, .22)], "hazard")
        stack(r, [R(*t(1.13), 1.13, .2, .25), R(*t(1.4), 1.4, .2, .25)], "iron")
        stack(r, [R(*t(1.36), 1.36, .17, .2), R(*t(y1), y1, .3, .16)], "mint mint_d", lambda k, i: i % 2)
    for e in (-1, 1):
        for x in (-7.6, 5.6):
            for q in (-1, 1):
                leg(x + q * .3, e * 4.8, x + q * 1.5, e * 4.8, 0)
            bx(r, (1.5, .3, .8), (x, .28, e * 4.8), "concrete_d")
        for x in (-7.6, 5.6):
            leg(x, e * 11.2, x - .5, e * 11.0, 0)
            bx(r, (.8, .24, .9), (x, .12, e * 11.2), "concrete_d")
            col(r, "Leg", (.8, 3, .8), (x, 1.5, e * 11.2))
        # the island: kerb with yellow noses
        P = [(-13.2, e * 4.8), (-12.4, e * 4.8 - .7), (11.6, e * 4.8 - .7), (12.4, e * 4.8), (11.6, e * 4.8 + .7), (-12.4, e * 4.8 + .7)]
        extr(r, P, 0, .14, "concrete_l")
        flat(r, tiles(-11.2, 10.4, e * 4.8 - .5, e * 4.8 + .5, 12, 1, lambda i, j: "concrete_d" if i % 2 else "concrete"), .152)
        for x, d in ((-12.9, 1), (12.1, -1)):
            for i in range(3):
                x_ = x + d * (.42 + i * .5)
                flat(r, [(rect(x_ - .13, x_ + .13, e * 4.8 - .62, e * 4.8 + .62), "hazard")], .152)
        for x in (-13.0, 12.2):                                         # crash posts at the noses
            c(r, .13, .95, (x + (.55 if x < 0 else -.55), .5, e * 4.8), "hazard hazard", 7)
            c(r, .15, .16, (x + (.55 if x < 0 else -.55), .72, e * 4.8), "iron", 7)
        col(r, "Island", (24.6, .14, 1.4), (-.4, .07, e * 4.8))
        for x in (-7.6, 5.6):
            col(r, "Leg", (1.6, 3, .8), (x, 1.5, e * 4.8))
    # signals: one mast on the nose of each island serves the lanes left and right of it
    for e in (-1, 1):
        z = e * 4.8
        bx(r, (.12, 3.5, .12), (-10.9, 1.85, z), "steel_d")
        bx(r, (.1, .1, 3.0), (-10.9, 3.4, z), "steel_d")
        for q in (-1, 1):
            b(r, (.26, .5, .92), (-10.9, 3.4, z + q * 1.3), "iron", 0)
            sd = Wall(r, (-11.03, z + q * 1.3 + .5), (-11.03, z + q * 1.3 - .5))
            sd.box(0, 3.66, 1.0, .06, .3, "petrol", .02)
            # red cross left, green arrow right
            k = sd.on(lr)
            for d in (-1, 1):
                k.poly([(-.22 + d * -.15 - .035 * d, 3.27), (-.22 + d * -.15 + .04 * d, 3.27), (-.22 + d * .15 + .035 * d, 3.55), (-.22 + d * .15 - .04 * d, 3.55)][::d], .02 + .01 * d, "glow_red")
            sd.on(lg).poly([(.22, 3.24), (.38, 3.42), (.27, 3.42), (.27, 3.57), (.17, 3.57), (.17, 3.42), (.06, 3.42)], .02, "glow_green")
    # ---- the slab: concrete fields, lanes, numbers, oil and weeds
    g2 = random.Random(5)
    zs = [-13, -9.8, -5.5, -4.1, 0, 4.1, 5.5, 9.8, 13]
    P = []
    for a, d in zip(zs, zs[1:]):
        if abs(a) in (4.1, 5.5) and abs(d) in (4.1, 5.5) and a * d > 0:
            P.append((rect(-15, 15, a, d), "concrete_d"))
            continue
        walk_ = max(abs(a), abs(d)) > 12
        P += tiles(-15, 15, a, d, 12 if walk_ else 6, 1, (lambda i, j: g2.choice(("concrete", "concrete_l", "concrete"))) if walk_ else (lambda i, j: g2.choice(("asphalt_l", "asphalt", "asphalt_l", "concrete_d"))))
    flat(fl, P)
    M = []
    for z in (-9.6, 9.6):
        M.append((rect(-15, 15, z - .07, z + .07), "line"))
    for i in range(10):
        M.append((rect(-14.6 + 3 * i, -13.0 + 3 * i, -.08, .08), "line"))
    for z in (-7.65, -2.05, 2.05, 7.65):
        M.append((rect(-4.2, -3.8, z - 1.75, z + 1.75), "line"))
        M += [([(8.0, z - .1), (9.4, z - .1), (9.4, z - .42), (10.4, z), (9.4, z + .42), (9.4, z + .1), (8.0, z + .1)], "line")]
    for z, k in ((-11.4, 0), (11.4, 1)):                                # painted queue footprints: wait here
        M += [(rect(-2.2 + i * 2.6, -1.2 + i * 2.6, z - .5, z + .5), "hazard") for i in range(3)]
    flat(fl, M, .034)
    for z, ch in ((7.65, "1"), (2.05, "2"), (-2.05, "3"), (-7.65, "4")):
        ground_text(fl, ch, -9.4, z, 1.0, "hazard", .034, w=.24)
    flat(fl, [(blot(x, z, R, i), "asphalt_d") for i, (x, z, R) in enumerate(((-1.4, 2.2, .7), (1.8, -7.5, .9), (6.4, 7.4, .6), (-12.6, -2.0, .5), (4.7, -2.2, .5)))], .047)
    for i, (x, z) in enumerate(((-14.3, 9.75), (3.0, 9.85), (9.9, -9.9), (-3.6, -12.7), (13.6, 5.7), (-6.0, 12.6), (12.9, -4.0))):
        for k in range(3):
            cone(r, (x + g.uniform(-.2, .2), .02, z + g.uniform(-.15, .15)), .07, g.uniform(.2, .42), g.choice(("grass", "grass_l", "grass_d")), 3, rot=(g.uniform(-18, 18), 0, g.uniform(-18, 18)))
    # two of the three lost panels lie where they fell
    for x, z, ry, k in ((8.6, 11.9, 24, "cream"), (10.3, 12.1, -38, "white")):
        b(r, (1.9, .08, 1.1), (x, .13, z), "mint_d " + k + " " + k, 0, rot=(4, ry, 3))
    NOTES["Place_Canopy"] = ("Lanes along x: z -9.6..-5.5, -4.1..0, 0..4.1, 5.5..9.6; between the islands 8.2 m are free (the tank passes there), 4.1 m at least above. Islands at z +-4.8 (booths of P4 fit between the legs, x -5..3). "
                             "Light_Red and Light_Green: crosses and arrows over the four lanes. Roof, Roof_Sign and Roof_Glow go together.")


# ================================================================ the customs hall

VR = 2.05          # rise of the five vaults


@building("Place_CustomsHall", (40, 8, 30), 9000)
def hall(r):
    """Five white vaults, a terrazzo floor and a mosaic of storks that cross the river without papers. The counters are open, nobody calls a number."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(39)
    X, Z, T, H = 19.55, 14.3, .4, 5.5
    XO, ZO, Xi, Zi = X + T / 2, Z + T / 2, X - T / 2, Z - T / 2
    BAY = [-16, -8, 0, 8, 16]
    # ---- terrazzo: brass lines, a star at the entrance, petrol paths to the counters
    def pick(i, j):
        if i in (0, 19) or j in (0, 13):
            return "petrol_l" if (i + j) % 2 else "petrol"
        return g.choice(("cream", "cream", "concrete_l", "cream", "canvas"))
    flat(fl, tiles(-Xi, Xi, -Zi, Zi, 20, 14, pick) + [(rect(-18.6, -13.4, -14.9, -Zi), "concrete_d"), (rect(-20, -Xi, -.6, 3.0), "concrete_d")])
    star_, cx, cz = [], -14.6, -7.6
    circ = lambda R, n=20: [(cx + math.sin(2 * math.pi * k / n) * R, cz + math.cos(2 * math.pi * k / n) * R) for k in range(n)]
    flat(fl, [(circ(2.9), "brass")], .034)
    flat(fl, [(circ(2.75), "petrol")], .046)
    for k in range(8):
        t, R = math.pi * k / 4, 2.6 if k % 2 == 0 else 1.7
        u, v = Vector((math.sin(t), math.cos(t))), Vector((math.cos(t), -math.sin(t)))
        c0 = Vector((cx, cz))
        au, av = .7 * math.cos(math.pi / 8), .7 * math.sin(math.pi / 8)      # half way to the next point: they meet there, none lies on another
        star_ += [([tuple(c0), tuple(c0 + u * au + v * av), tuple(c0 + u * R)], "white"), ([tuple(c0), tuple(c0 + u * R), tuple(c0 + u * au - v * av)], "mint")]
    flat(fl, star_, .058)
    flat(fl, [(rect(-11.6, 15.2, -5.05, -4.95), "brass"), (rect(-11.6, 15.2, -3.05, -2.95), "hazard")] +
         [(rect(x - .06, x + .06, -14.0, 14.0), "brass") for x in (-12.0,)] + [(rect(-19, -12.2, .7, 1.7), "petrol_l")], .034)
    # worn trail of a hundred thousand shoes
    flat(fl, [(blot(-15.6, -11.8, 1.1, 1), "canvas"), (blot(-9.4, -4.0, 1.0, 2), "canvas_d"), (blot(3.0, -3.9, .8, 3), "canvas_d"), (blot(10.2, -7.2, .9, 4), "canvas")], .034 + .011)
    # ---- outer walls: low towards the camera, glass between piers
    south, west, north, east = sides(r, X, Z)
    KEY = "concrete_l cream white"
    tn = (0, 1, 2)
    DS, DW = (-18.2, -13.8, 0, 3.2), (-2.4, 0.0, 0, 2.8)                 # west: a = -z, so z 0..2.4
    SW = [(x - 3.1, x + 3.1, 1.3, 4.5) for x in BAY[1:]]
    WW = [(a - 2.2, a + 2.2, 1.3, 4.5) for a in (-10.8, -5.6, 4.0, 10.0)]
    NW = [(-x - 2.6, -x + 2.6, 2.9, 4.7) for x in (0, 8, 16)]
    EB = (-13.7, -10.3, 0, 2.5)                                         # the opening of the belt, east: a = z
    EW = [(a - 2.2, a + 2.2, 2.6, 4.7) for a in (-6.4, .4, 9.8)]
    south.solid(ws, -XO, XO, H, T, KEY, [DS] + SW, CUT, tones=tn)
    west.solid(ww, -Z + T / 2, Z - T / 2, H, T, KEY, [DW] + WW, CUT, tones=tn)
    north.solid(None, -XO, XO, H, T, KEY, NW, tones=tn)
    east.solid(None, -Z + T / 2, Z - T / 2, H, T, KEY, [EB] + EW, tones=tn)
    for w, holes, nx in ((south.on(ws), SW, 3), (west.on(ww), WW, 2), (north, NW, 3), (east, EW, 2)):
        for h in holes:
            a = (h[0] + h[1]) / 2
            glaze(w, a, h[2], h[3], h[1] - h[0], "petrol", g.choice(("glass", "glass", "sky")), nx, 1 if w.r in (ws, ww) else 0, d=.5, sill=w.r in (ws, ww))
    # plinth and piers outside, coloured panels below the windows
    fs = sides(r, XO, ZO)
    for i, (w, up, L, door) in enumerate(((fs[0], ws, XO, DS), (fs[1], ww, ZO, DW))):
        for a0, a1 in _gaps(-L, L, [(door[0] - .2, door[1] + .2)]):
            w.box((a0 + a1) / 2, .2, a1 - a0 - .02, .37, .16, "concrete_d concrete_d concrete", .04)
        for h in (SW if i == 0 else WW):
            w.quad((h[0] + h[1]) / 2, .76, h[1] - h[0] - .1, .56, .016, "mint" if (h[0] // 4) % 2 else "petrol_l")
        for a in ([-19.7, -12, -4, 4, 12, 19.7] if i == 0 else [-14.2, -8.2, -3.05, 1.1, 7, 13.0]):
            w.box(a, CUT / 2 - .015, .5, CUT - .03, .3, "white", .1)
            w.on(up).box(a, (CUT + H) / 2 + .02, .5, H - CUT - .08, .3, "white", .1)
    doorway(south, south.on(ws), -16, 4.4, 3.2, "petrol", .7)
    doorway(west, west.on(ww), -1.2, 2.4, 2.8, "petrol", .7)
    for e in (-1, 1):                                                   # glass leaves that stand open
        q = Wall(r, (-16 + e * 2.15, -14.5), (-16 + e * 2.15 + e * .3, -14.98))
        q.box(0, CUT / 2 + .03, .55, CUT - .06, .07, "petrol_l")
    b(ws, (6.0, .2, .5), (-16, 3.72, -14.74), "petrol_d petrol coral", 0)
    # enamel signs
    sg_ = fs[0].on(ws)
    sg_.box(-.6, 4.8, 13.6, 1.3, .6, "petrol_d white white", .32)
    sg_.many([(rc(-.6, 4.24, 13.5, .1), "coral"), (rc(-.6, 5.37, 13.5, .1), "coral")], .634)
    sg_.text("CUSTOMS HALL", -.6, 4.36, .56, "petrol_d", .634, .3, 1.62)
    sg_.poly([(5.2, 4.17), (6.18, 4.17), (6.18, 4.75), (5.9, 4.5), (5.6, 4.55)], .67, "rust")
    # ---- the mosaic: river, sun and storks, across the whole north wall of the waiting area
    inN = Wall(r, (-Xi, Zi), (Xi, Zi))
    MX0, MX1 = -19.0, -6.6
    inN.quad((MX0 + MX1) / 2, 2.95, MX1 - MX0 + .3, 4.3, .014, "brass")
    F, nx, ny = [], 31, 10
    dx, dy = (MX1 - MX0) / nx, 4.0 / ny
    for i in range(nx):
        for j in range(ny):
            a, y = MX0 + (i + .5) * dx, .95 + (j + .5) * dy
            sun = math.hypot(a + 9.6, (y - 3.1)) < 1.15
            hill = y < 1.75 + .5 * math.sin(a * .8 + 1)
            riv = y < 1.35 + .2 * math.sin(a * 1.7)
            k = g.choice(("sky_d", "petrol_l")) if riv else (g.choice(("grass", "grass_l", "mint_d")) if hill else (g.choice(("coral", "hazard")) if sun else g.choice(("mint", "sky", "mint", "white"))))
            if g.random() > .035:
                F.append((rc(a, y, dx, dy), k))
    inN.many(F, .027)
    for a, y, k in ((-17.2, 3.4, .95), (-14.8, 4.15, .8), (-13.0, 3.2, 1.0), (-7.7, 4.3, .6)):
        inN.many([([(a - k, y + .3 * k), (a - .1 * k, y + .02), (a + .1 * k, y + .16 * k), (a - .5 * k, y + .75 * k)], "white"),
                  ([(a - .15 * k, y + .1 * k), (a + .3 * k, y - .5 * k), (a + .35 * k, y + .1 * k)], "black")], .041)
        inN.many([([(a - .3 * k, y - .06 * k), (a + .35 * k, y - .02 * k), (a + .95 * k, y + .2 * k), (a + .3 * k, y + .2 * k)], "white"),
                  ([(a + .95 * k, y + .15 * k), (a + 1.35 * k, y + .2 * k), (a + .95 * k, y + .24 * k)], "coral")], .053)
    # signs on the far walls: green for nothing, red for something
    inE = Wall(r, (Xi, Zi), (Xi, -Zi))                                  # a = -z
    b(r, (.5, .3, 4.4), (19.3, 2.68, -12), "hazard_d hazard hazard", 0)
    inE.box(12, 3.34, 3.4, .8, .14, "petrol", .04)
    inE.text("SCANNER", 12, 3.12, .28, "white", .125, .26, 1.55)
    for i in range(9):                                                  # rubber strips
        bx(r, (.05, 1.15 + .07 * (i % 3), .3), (19.55, 1.95 - .035 * (i % 3), -13.45 + i * .3625), "rubber" if i % 2 else "iron")
    # ---- five counters
    for i in range(5):
        x, z = -4.0 + i * 4.5, -1.6
        b(r, (2.7, 1.05, .9), (x, .53, z), "wood_d wood wood_l", 0)
        w = Wall(r, (x - 1.35, z - .45), (x + 1.35, z - .45))
        w.quad(0, .56, 2.5, .8, .012, "petrol" if i % 2 else "coral_d")
        w.many([(rc(-1.0 + k * .4, .56, .05, .8), "brass") for k in range(6)], .024)
        b(r, (2.86, .08, 1.06), (x, 1.09, z), "cream", 0)
        bx(r, (2.6, .74, .05), (x, 1.62, z - .2), "glass")                 # the pane with its little hatch
        for e in (-1, 1):
            bx(r, (.08, .98, .1), (x + e * 1.32, 1.6, z - .2), "brass")
        bx(r, (2.72, .08, .1), (x, 2.05, z - .2), "brass")
        bx(r, (.7, .42, .36), (x, 2.27, z - .2), "iron")
        ld = Wall(group(r, "Light_Counter") if i == 0 else LAST[0], (x - .3, z - .38), (x + .3, z - .38))
        LAST[0] = ld.r
        ld.box(0, 2.3, .5, .2, .05, "glow_amber" if i != 2 else "glow_red", .02)
        bx(r, (.3, .1, .2), (x - .8, 1.18, z + .15), "red_d")
        bx(r, (.34, .06, .44), (x + .5, 1.16, z + .2), "paper", rot_y=12)
        c(r, .05, .5, (x + .1, .27, z + .95), "steel_d", 6)
        c(r, .22, .1, (x + .1, .56, z + .95), "leather", 8)
        c(r, .24, .05, (x + .1, .04, z + .95), "steel_d", 8)
        col(r, "Counter", (2.86, 2.1, 1.06), (x, 1.05, z))
    # ---- the rooms at the back: visa office in the middle, one more to its east
    IH = 2.9
    IK = "wood_d wood_l wood_l"

    def inner(name, p0, p1, doors, glass_=True):
        q = group(r, name)
        w = Wall(q, p0, p1)
        hs = [(a - dw / 2, a + dw / 2, 0, 2.3) for a, dw in doors]
        w.solid(None, -w.L / 2, w.L / 2, IH, .2, "wood_d wood wood", hs)
        for u, v in _gaps(-w.L / 2 + .1, w.L / 2 - .1, [(h[0] - .16, h[1] + .16) for h in hs]):
            n = max(1, round((v - u) / 1.5))
            for k in range(n):
                a, wd = u + (v - u) * (k + .5) / n, (v - u) / n - .16
                w.box(a, 1.95, wd, 1.3, .26, "petrol_l" if k % 3 == 2 and glass_ else "glass")
                w.box(a, .62, wd, .9, .25, "wood_l")
        w.box(0, IH + .04, w.L, .12, .28, "brass")
        for a, dw in doors:
            doorway(w, w, a, dw, 2.3, "petrol", .32, .16, None)
        return w
    s1 = inner("Inner_S", (-6, 4.6), (Xi, 4.6), [(-6.675, 2.2), (6.6, 2.4)])
    inner("Inner_W", (-6, Zi), (-6, 4.7), [(-2.4, 2.0)])
    inner("Inner_M", (6.4, Zi), (6.4, 4.7), [(-2.4, 2.0)])
    s1.box(-6.675, 2.68, 1.9, .42, .1, "hazard", .2)
    s1.text("VISA", -6.675, 2.54, .2, "petrol_d", .262, .28, 1.6)
    flat(fl, [(rect(-3.4, 3.4, 6.4, 11.6), "red_d")], .034)
    flat(fl, [(rect(-3.1, 3.1, 6.7, 11.3), "poppy_d")], .046)
    # the emblem over the visa desk
    inN.disc(0, 2.0, .62, .03, "brass", 14)
    inN.disc(0, 2.0, .52, .042, "petrol", 14)
    inN.disc(0, 2.0, .36, .054, "white", 12, .2)
    # ---- waiting area under the mosaic: shell seats, a few things were left behind
    for j, z in enumerate((6.2, 8.9, 11.6)):
        x0, n = -17.2, 8
        bx(r, (n * .95, .08, .1), (x0 + n * .475, .36, z), "steel_d")
        for e in (.4, n * .95 - .4):
            bx(r, (.08, .36, .1), (x0 + e, .18, z), "steel_d")
            bx(r, (.1, .06, .6), (x0 + e, .05, z), "steel_d")
        for i in range(n):
            if (i, j) == (5, 1):
                continue
            k = ("coral", "petrol_l", "hazard")[j]
            x = x0 + .475 + i * .95
            bx(r, (.78, .09, .56), (x, .44, z), k)
            bx(r, (.78, .5, .08), (x, .68, z + .24), k, rot=(-12, 0, 0))
        col(r, "Seats", (n * .95, .9, .75), (x0 + n * .475, .45, z + .05))
    b(r, (.62, .42, .24), (-9.0, .24, 9.0), "leather", 0)
    bx(r, (.2, .06, .06), (-9.0, .47, 9.0), "brass")
    c(r, .2, .04, (-15.4, .5, 6.2), "olive_d", 9)
    c(r, .12, .14, (-15.4, .57, 6.2), "olive_d", 8)
    rev(r, [(0, .12), (.26, .16), (.3, .1)], (-17.75, .02, 13.2), "petrol_l", 8)
    for i, (dx_, h) in enumerate(((0, 1.5), (.12, 1.15), (-.14, 1.0))):    # the rubber plant is the only one that did well here
        s(r, (-17.75, .3, 13.2), (-17.75 + dx_ * 3, h, 13.2 - dx_), .05, "bark")
        _from(bev.blob("p", (.4, .3, .36), (-17.75 + dx_ * 3, h + .1, 13.2 - dx_), ms("grass_d mint_d grass"), r, seed=i, subdiv=1))
    # ---- inspection tables along the belt
    for x in (0.5, 6.5, 12.5):
        b(r, (3.4, .08, 1.0), (x, .86, -8.3), "steel steel steel_l", 0)
        for e in (-1, 1):
            bx(r, (.1, .84, .86), (x + e * 1.5, .42, -8.3), "steel_d")
        bx(r, (3.0, .06, .8), (x, .3, -8.3), "steel_d")
        col(r, "Table", (3.4, .9, 1.0), (x, .45, -8.3))
    b(r, (.9, .2, .6), (0.1, 1.0, -8.3), "leather", 0)                       # opened, folded, never closed
    bx(r, (.9, .6, .1), (0.1, 1.28, -8.0), "leather_d", rot=(-14, 0, 0))
    bx(r, (.76, .06, .46), (0.1, 1.1, -8.3), "cloth_w")
    bx(r, (.3, .05, .36), (-.06, 1.15, -8.3), "cloth_r")
    b(r, (.5, .34, .4), (7.1, 1.07, -8.3), "tent_g", 0)
    b(r, (.34, .3, .3), (12.0, 1.05, -8.3), "cloth_b", 0)
    c(r, .16, .3, (13.2, 1.05, -8.4), "brass", 8)
    # ---- the vaults
    n = 8
    prof = lambda i, dr=0.0: (-(4.0 + dr) * math.cos(math.pi * i / n), H + .22 + (VR + dr) * math.sin(math.pi * i / n) ** .85)
    for q, x in enumerate(BAY):
        zs = (-14.95, -14.3, -4.8, 4.8, 14.3, 14.95)
        G = [[(x + prof(i)[0], prof(i)[1], z) for z in zs] for i in range(n + 1)]
        memo = {}

        def tone(part, i, j):
            if part == "rim" or j in (0, 4):
                return 2
            return memo.setdefault((part, i, j), g.choice((0, 0, 0, 1, 3)) if part == "top" else 1)
        shell(top, G, lambda i, j: .2 if 0 < i < n else .04, "white cream coral concrete_l", tone)
        for j in (-7.6, -.0, 7.6):                                       # skylights along the crest
            y = prof(4)[1]
            b(top, (1.5, .2, 3.6), (x, y - .02, j), "petrol", 0)
            b(top, (1.26, .08, 3.36), (x, y + .1, j), "glass_d sky glass", 0, tone=lambda f: 2 if (q + int(j)) % 2 else 1)
        # half moon windows in both ends
        for z, sg in ((-14.3, -1), (14.3, 1)):
            w = Wall(top, (x - 4, z), (x + 4, z)) if sg < 0 else Wall(top, (x + 4, z), (x - 4, z))
            w.plate([(prof(i)[0], prof(i)[1] - .08) for i in range(n + 1)] + [(4.0, H - .12), (-4.0, H - .12)], -.08, .08, "white" if sg > 0 else "cream")
            if sg < 0:
                P = [(prof(i)[0] * .8, H + .3 + (prof(i)[1] - H - .22) * .74) for i in range(n + 1)]
                w.poly(P, .1, "glass_d")
                for i in range(1, n):
                    if i % 2 == 0 or i in (3, 5):
                        w.bar(0, H + .32, P[i][0] * .98, P[i][1] - .02, .08, "petrol", .12)
                w.bar(-3.2, H + .32, 3.2, H + .32, .1, "petrol", .13)
    for x in (-20 + .12, -12, -4, 4, 12, 20 - .12):                      # gutters
        bx(top, (.3 if abs(x) < 19 else .22, .34, 29.6), (x, H + .14, 0), "petrol_d")
        bx(top, (.18, .2, .3), (x, H + .07, -14.7), "rust")
    for x, z, R, i in ((-14.2, 9.4, .9, 1), (-6.2, -10.8, .7, 2), (9.9, 2.8, 1.0, 3), (17.6, -10.2, .8, 4), (1.8, 11.6, .7, 5)):
        loc = min(BAY, key=lambda v: abs(v - x))
        hy = lambda a: H + .22 + VR * max(0, 1 - ((a - loc) / 4) ** 2) ** .425 + .06
        skin(top, [([(a, hy(a), e) for a, e in blot(x, z, R, i)], g.choice(("concrete_w", "grass_d")), (0, 1, 0))])
    # ---- collision
    wallcol(r, "z", -Z, -XO, XO, 5, [(-16, 4.4)], T)
    wallcol(r, "z", Z, -XO, XO, 5, (), T)
    wallcol(r, "x", -X, -ZO, ZO, 5, [(1.2, 2.4)], T, "Side")
    wallcol(r, "x", X, -ZO, ZO, 5, [(-12, 3.4)], T, "Side")
    mid = (-6 + Xi) / 2
    wallcol(r, "z", 4.6, -6, Xi, 2.9, [(mid - 6.675, 2.2), (mid + 6.6, 2.4)], .24, "Inner")
    for x in (-6, 6.4):
        zc = (Zi + 4.7) / 2
        wallcol(r, "x", x, 4.7, Zi, 2.9, [(zc + 2.4, 2.0)], .24, "Inner")
    point(r, "Point_VisaDesk", (0, 0, 9))
    point(r, "Point_BeltOut", (20, 0, -12))
    NOTES["Place_CustomsHall"] = ("Entrances: south x -16 (4.4 m), west z 1.2 (2.4 m). Belt opening in the east wall at z -12 (3.4 m wide, 2.5 high): the belt runs along x at z -12, from x -8 on. Visa office x -6..6.4, z 4.7..14.1 (doors: south x 0, west and east at z 11.8), "
                                  "back room x 6.4..19.3 (doors: south x 13.3, west z 11.8).")


LAST = [None]


# ================================================================ Zero Bridge

@building("Place_Bridge", (24, 10, 16), 7000)
def bridge(r):
    """One steel arch on the north side, a white line across the middle, and the two little huts of the guards who played chess on it."""
    fl, ar = group(r, "Floor"), group(r, "Arch")
    lw, le = group(r, "Light_West"), group(r, "Light_East")
    g = random.Random(58)
    # ---- the deck: setts in the west, fresh paving in the east, steel joints, tram-flat
    P = []
    for i in range(20):
        x0 = -12 + i * 1.2
        if abs(x0 + .6) < .61:
            continue
        west_ = x0 < 0
        zs = [-7, -5.2, -3.4, -1.7, 0, 1.7, 3.4, 5.2, 7]
        for j, (a, d) in enumerate(zip(zs, zs[1:])):
            if j in (0, 7):
                k = g.choice(("wood", "wood_l", "wood_d")) if west_ else g.choice(("wood_l", "wood_l", "wood"))
                P += [(rect(x0, x0 + .6, a, d), k), (rect(x0 + .6, x0 + 1.2, a, d), g.choice(("wood", "wood_d")) if west_ else "wood_l")]
            else:
                o = .0 if j % 2 else .0
                P.append((rect(x0, x0 + 1.2, a, d), g.choice(("concrete_d", "asphalt_l", "concrete_w", "concrete_d")) if west_ else g.choice(("cream", "concrete_l", "cream", "blossom_l"))))
    P += [(rect(-1.2, -.3, -7, 7), "concrete_w"), (rect(.3, 1.2, -7, 7), "concrete_l"), (rect(-.3, .3, -7, 7), "white")]
    flat(fl, P)
    flat(fl, [(rect(x - .07, x + .07, -6.95, 6.95), "steel") for x in (-11.8, -6, 6, 11.8)] + [(rect(-11.7, -.6, e * 5.2 - .05, e * 5.2 + .05), "hazard") for e in (-1, 1)] +
         [(rect(.6, 11.7, e * 5.2 - .05, e * 5.2 + .05), "coral") for e in (-1, 1)], .034)
    for i, (x, z) in enumerate(((-9.6, -2.6), (-4.0, 1.6), (-7.4, 3.0))):
        flat(fl, [(blot(x, z, .55, i + 3), "asphalt")], .034)
    ground_text(fl, "HALDENMARK", -2.0, -.8, .52, "white", .034, (1, 0), .2, 1.5)
    ground_text(fl, "WELCOME", 2.2, -.8, .52, "coral", .034, (1, 0), .2, 1.5)
    # ---- south side low and open: kerb, balusters, a flat rail
    for e in (-1, 1):
        z = e * 7.22
        for x0, x1, k in ((-12, -.02, "petrol_d petrol petrol_l"), (.02, 12, "mint_d mint white")):
            b(r, (x1 - x0, .34, .4), ((x0 + x1) / 2, .17, z), k, 0)
            b(r, (x1 - x0, .09, .2), ((x0 + x1) / 2, .98, z), k, 0)
            bx(r, (x1 - x0, .05, .06), ((x0 + x1) / 2, .6, z), k.split()[0])
        for i in range(25):
            x = -11.85 + i * .9875
            big = i % 6 == 0
            bx(r, (.2 if big else .06, .72 if big else .64, .22 if big else .06), (x, .66, z), ("petrol" if x < 0 else "mint") if big else ("petrol_d" if x < 0 else "mint_d"))
        col(r, "Rail", (24, 1.1, .4), (0, .55, z))
    for x in (-8, 0, 8):                                                # heads of the piers
        P = [(x - .9, -7.4), (x + .9, -7.4), (x + .5, -7.95), (x - .5, -7.95)]
        extr(r, P, 0, .22, "concrete" if x else "white")
    # ---- the arch: two chords, posts and diagonals between them, hangers down to the kerb
    Z0, N = 7.62, 14
    lo = [(-11.7 + 23.4 * i / N, .3 + 8.2 * (1 - (2 * i / N - 1) ** 2)) for i in range(N + 1)]
    hi = [(x * 1.0, y + .75 + .55 * (1 - (2 * i / N - 1) ** 2)) for i, (x, y) in enumerate(lo)]
    k_ = lambda i: "petrol" if i < N // 2 else "mint"
    for i in range(N):
        for line, w, h in ((lo, .5, .3), (hi, .62, .34)):
            s(ar, (*line[i], Z0), (*line[i + 1], Z0), w - .014 * (i % 2), ("petrol_d petrol petrol_l" if i < N // 2 else "mint_d mint white").split()[1], h - .014 * (i % 2))
        a, d = (lo[i], hi[i + 1]) if i < N // 2 else (hi[i], lo[i + 1])
        s(ar, (*a, Z0), (*d, Z0), .16, "petrol_l" if i < N // 2 else "white", .2)
    for i in range(N + 1):
        s(ar, (lo[i][0], lo[i][1] - .1, Z0), (hi[i][0], hi[i][1] + .1, Z0), .26, k_(i) + "_d", .3)
        bx(ar, (.36, .1, .7), (hi[i][0], hi[i][1] + .2, Z0), k_(i) + "_d")
        if 0 < i < N:
            s(ar, (lo[i][0], .3, 7.4), (lo[i][0], lo[i][1], Z0 - .02), .08, "steel_l", .08)
            bx(ar, (.24, .3, .24), (lo[i][0], .5, 7.42), k_(i) + "_d")
    for e in (-1, 1):                                                   # abutments
        b(ar, (1.5, 1.2, .9), (e * 11.2, .6, 7.5), ("concrete_d concrete concrete_l", "concrete_l white white")[e > 0], .06)
        b(ar, (1.1, .5, .8), (e * 11.2, 1.4, 7.5), ("petrol_d petrol petrol_l", "mint_d mint white")[e > 0], 0)
    # the shield in the crown: a big enamel zero
    w = Wall(ar, (-1.5, Z0 - .3), (1.5, Z0 - .3))
    w.plate([(math.cos(t) * 1.0, 8.75 + math.sin(t) * 1.15) for t in [2 * math.pi * i / 14 for i in range(14)]], -.05, .14, "white")
    El = lambda a, b_: [(math.cos(2 * math.pi * i / 14) * a, 8.75 + math.sin(2 * math.pi * i / 14) * b_) for i in range(14)]
    w.band(El(.42, .56), El(.74, .9), .12, .2, "coral", True)
    # rust and somebody's ribbon knots on the hangers
    for i, k in ((3, "poppy"), (4, "hazard"), (6, "blossom"), (9, "coral"), (11, "sky"), (12, "white")):
        x, y = lo[i][0], 1.35 + (i % 3) * .2
        bx(ar, (.2, .16, .2), (x, y, 7.44), k)
        s(ar, (x, y, 7.4), (x + .28, y - .4, 7.28), .09, k)
        s(ar, (x, y, 7.4), (x + .06, y - .5, 7.24), .09, k)
    # ---- the two huts, a west one and an east one
    for e in (-1, 1):
        x, z = e * 2.5, 5.75
        q = bev.grp("hut", r, (x, 0, z))
        W1, D1 = 1.7, 1.7
        kk = ("petrol_d", "petrol", "hazard") if e < 0 else ("mint", "white", "coral")
        b(q, (W1 + .16, .16, D1 + .16), (0, .08, 0), "concrete_d" if e < 0 else "concrete_l", 0)
        b(q, (W1, .95, D1), (0, .6, 0), kk[1], 0)
        for a in (-1, 1):
            for d in (-1, 1):
                bx(q, (.14, 1.25, .14), (a * (W1 / 2 - .07), 1.66, d * (D1 / 2 - .07)), kk[0])
        bx(q, (W1 - .16, 1.2, D1 - .16), (0, 1.62, 0), "glass_d" if e < 0 else "glass")
        for i, sd in enumerate(sides(q, W1 / 2, D1 / 2)[:2]):
            for t in range(4):                                         # stripes of the state, flowers on the other side
                if e < 0:
                    sd.poly([(-.8 + t * .4, .22), (-.6 + t * .4, .22), (-.4 + t * .4, .98), (-.6 + t * .4, .98)], .014, "hazard")
            sd.box(0, 1.07, 1.8, .1, .16, kk[2], .04)
            if e > 0:
                flowerbox(sd, 0, .98, 1.4, 7 + i, .18)
        if e < 0:
            b(q, (2.1, .16, 2.1), (0, 2.34, 0), "petrol_d petrol hazard", 0)
            b(q, (1.6, .14, 1.6), (0, 2.48, 0), "petrol_d petrol petrol_l", 0)
        else:
            stack(q, [rct(1.16, 1.16, 2.24), rct(1.1, 1.1, 2.4), rct(.1, .1, 3.0)], "coral coral_d", lambda k, i: 1 if k < 1 else i % 2)
            ball(q, (0, 3.05, 0), .12, "brass", 6)
        b(lw if e < 0 else le, (.3, .16, .3), (x, 2.16, z - .92), "glow_amber" if e < 0 else "glow_white", 0)
        col(r, "Hut", (1.9, 2.4, 1.9), (x, 1.2, z))
    # ---- the chess table stands across the line, the game is not over
    b(r, (.9, .07, .7), (0, .74, 5.7), "wood_d wood wood_l", 0)
    bx(r, (.1, .7, .1), (0, .36, 5.7), "wood_d")
    bx(r, (.6, .06, .5), (0, .05, 5.7), "wood_d")
    flat(r, [(rect(-.28 + i * .14, -.14 + i * .14, 5.42 + j * .14, 5.56 + j * .14), "white" if (i + j) % 2 else "black") for i in range(4) for j in range(4)], .79)
    for i, (a, d, k) in enumerate(((-.2, 5.5, "white"), (-.06, 5.64, "white"), (.08, 5.78, "iron"), (.22, 5.6, "iron"), (-.36, 5.9, "iron"))):
        c(r, .035, .14, (a, .84, d), k, 5, r2=.015)
    for e in (-1, 1):
        bx(r, (.42, .07, .42), (e * .86, .45, 5.7), "petrol_l" if e < 0 else "coral")
        bx(r, (.07, .5, .42), (e * 1.06, .72, 5.7), "petrol_l" if e < 0 else "coral")
        for d in (-.17, .17):
            for a in (-.17, .17):
                bx(r, (.05, .44, .05), (e * .86 + a, .22, 5.7 + d), "wood_d")
    col(r, "Table", (2.2, .8, .7), (0, .4, 5.7))
    # ---- lamps and flags at the four corners
    for x, k in ((-10.2, "petrol_d"), (-5.4, "petrol_d"), (5.4, "mint_d"), (10.2, "mint_d")):
        s(r, (x, .3, -7.22), (x, 2.5, -7.22), .1, k)
        b(r, (.3, .08, .3), (x, 2.8, -7.22), k, 0)
        b(lw if x < 0 else le, (.22, .3, .22), (x, 2.62, -7.22), "glow_white", 0)
    for e, ks in ((-1, ("petrol", "hazard")), (1, ("blossom", "white"))):
        x = e * 9.6
        s(r, (x, .02, 6.6), (x, 5.6, 6.6), .1, "steel_l")
        ball(r, (x, 5.65, 6.6), .12, "brass", 6)
        wv = lambda i, y: (x + .06 + i * .55, y - .12 * math.sin(i * 1.3), 6.6 + .16 * math.sin(i * 1.9))
        ys = (3.95, 4.45, 4.95, 5.45)
        V = [wv(i, y) for i in range(5) for y in ys]
        V += [(p[0], p[1], p[2] + .03) for p in V]
        F, T = [], []
        for i in range(4):
            for t in range(3):
                q = [i * 4 + t, i * 4 + 4 + t, i * 4 + 5 + t, i * 4 + 1 + t]
                F += [q, [v + 20 for v in q[::-1]]]
                T += [t % 2] * 2
            F += [[i * 4 + t, i * 4 + 20 + t, i * 4 + 24 + t, i * 4 + 4 + t] for t in (0, 3)]
            T += [0, 0]
        for i in (0, 16):
            F += [[i + t, i + t + 1, i + t + 21, i + t + 20] for t in range(3)]
            T += [0, 1, 0]
        mesh(r, V, F, " ".join(ks), T)["held"] = True
    NOTES["Place_Bridge"] = ("Flat at 0.02 over the whole 24 x 14 m; free road z -7..4.7. The huts and the chess table stand at z 4.8..6.7, x -3.5..3.5. White line at x 0 (world 58), 0.6 m wide. "
                             "Arch (child of its own, z 7.6) may fade; the south side is no higher than 1.05 m, its four lamps are thin.")


# ================================================================ the welcome village

def octo(hx, hz, k, y, n=3):
    """Long octagon as a ring that starts at the south side; k = cut corner, n = pieces per side."""
    P = [(-hx + k, -hz), (hx - k, -hz), (hx, -hz + k), (hx, hz - k), (hx - k, hz), (-hx + k, hz), (-hx, hz - k), (-hx, -hz + k)]
    return [(a[0] + (d[0] - a[0]) * i / n, y, a[1] + (d[1] - a[1]) * i / n) for a, d in zip(P, P[1:] + P[:1]) for i in range(n)]


@building("Place_Cafe", (14, 8, 12), 5000)
def cafe(r):
    """A tent of copper and candy stripes over glass. The cup on the roof has steamed every day, for nobody."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(92)
    HX, HZ, K, H0, T = 6.3, 5.3, 2.4, 3.46, .3
    cut0 = 1.0
    # ---- floor: round tables' worth of checks, clipped to the octagon
    P = []
    n = 13
    for i in range(n):
        for j in range(11):
            x0, z0 = -6.5 + i, -5.5 + j
            q = rect(x0, x0 + 1, z0, z0 + 1)
            if all(abs(x) / 1 + abs(z) <= HX + HZ - K + .75 for x, z in q):
                P.append((q, "mint" if (i + j) % 2 else "white"))
    flat(fl, P, .034)
    flat(fl, [([(x, z) for x, _, z in octo(HX + .15, HZ + .15, K, 0, 1)], "cream")])
    flat(fl, [(rect(-1.7, 1.7, -5.98, -5.46), "cream"), (rect(6.46, 6.98, -1.4, 1.4), "cream")])
    # ---- eight walls: white timber, glass from the sill to the beam
    C8 = [(p[0], p[2]) for p in octo(HX, HZ, K, 0, 1)]
    names = ["S", "SE", "E", "NE", "N", "NW", "W", "SW"]
    up_ = {"S": ws, "SE": ws, "SW": ww, "W": ww, "NW": ww}
    tk = dict(S=[(0, 2.4)], E=[(0, 2.2)])
    for i, nm in enumerate(names):
        w = Wall(r, C8[i], C8[(i + 1) % 8])
        H, cut = H0 + .012 * (i % 2), cut0 + .012 * (i % 2)               # tops of neighbours never in one plane
        up = up_.get(nm)
        doors = tk.get(nm, [])
        L = w.L / 2
        spans = _gaps(-L, L, [(a - dw / 2 - .1, a + dw / 2 + .1) for a, dw in doors])
        wins = []
        for a0, a1 in spans:
            wins.append((a0 + .16, a1 - .16, 1.15, 2.9))
        w.solid(up, -L - .06, L + .06, H, T, "cream white white", [(a - dw / 2, a + dw / 2, 0, 2.5) for a, dw in doors] + wins, cut if up else None, tones=(0, 1, 2))
        for h in wins:
            glaze(w.on(up) if up else w, (h[0] + h[1]) / 2, h[2], h[3], h[1] - h[0], "white", "sky" if i % 2 else "glass", max(1, round((h[1] - h[0]) / .8) - 1), 0, .1, .36, sill=False)
            for q in range(max(2, round((h[1] - h[0]) / .7))):          # beaded panels under the glass
                m_ = max(2, round((h[1] - h[0]) / .7))
                w.quad(h[0] + (h[1] - h[0]) * (q + .5) / m_, .55, (h[1] - h[0]) / m_ - .12, .56, T / 2 + .014, "mint")
        for a, dw in doors:
            doorway(w, w.on(up) if up else w, a, dw, 2.5, "mint_d", .5, .18, cut if up else None)
        x, z = C8[i]
        for y0, y1, q in ((0, cut - .03, r), (cut + .06, H - .02, up)) if up else ((0, H - .02, r),):
            c(q, .2, y1 - y0, (x, (y0 + y1) / 2, z), "white", 8)
        w.box(0, .09, 2 * L + .1, .18, .44, "concrete_l") if not doors else [w.box((a0 + a1) / 2, .09, a1 - a0 - .1, .18, .44, "concrete_l") for a0, a1 in spans]
        t = tuple(w.at(0, 0))
        for a0, a1 in _gaps(-L, L, [(a - dw / 2, a + dw / 2) for a, dw in doors]):
            p = w.at((a0 + a1) / 2, 1.6)
            col(r, "Wall", (a1 - a0, 3.2, T), p, rot_y=w.yaw)
        if nm in ("S", "W"):
            for a0, a1 in spans:
                flowerbox(w, (a0 + a1) / 2, .72, a1 - a0 - .5, i * 5 + round(a0), .275, "mint_d")
    # ---- the striped tent
    ns = 4
    R = lambda hx, hz, k, y: octo(hx, hz, k, y, ns)
    rings = [R(6.98, 5.98, 2.68, 3.22), R(6.98, 5.98, 2.68, 3.34), R(5.3, 4.35, 2.05, 3.86), R(3.5, 2.75, 1.35, 4.62), R(1.75, 1.4, .74, 5.5)]
    tent = stack(top, rings, "white coral coral_d cream", lambda k, i: 3 if k < 0 or k > 3 else (0 if i % 2 else 1), (False, True))
    tent["held"] = True                                                 # it rests on the beam, a hand above the glass
    a_, F = R(6.985, 5.985, 2.68, 0), []                                # scallops
    for i in range(len(a_)):
        p, q = Vector(a_[i]), Vector(a_[(i + 1) % len(a_)])
        mid, out = (p + q) / 2, Vector((q.z - p.z, 0, p.x - q.x))
        y = Vector((0, 1, 0))
        F.append(([tuple(p + y * 3.3), tuple(q + y * 3.3), tuple(q + y * 3.04), tuple(mid + y * 2.84), tuple(p + y * 3.04)], "coral" if i % 2 == 0 else "white", tuple(out)))
    skin(top, F)
    # lantern with coloured panes, and the cup
    stack(top, [R(1.5, 1.2, .64, 5.44), R(1.5, 1.2, .64, 6.0)], "glass sky blossom", lambda k, i: i % 3)
    stack(top, [R(1.95, 1.6, .8, 5.98), R(1.95, 1.6, .8, 6.12), R(1.2, .95, .5, 6.4)], "coral coral_d", lambda k, i: 0)
    rev(top, [(0, .5), (.1, 1.1), (.18, 1.24), (.2, .6)], (0, 6.38, 0), "white cream blossom", 14, lambda k, i: 2 if k == 1 else 0)
    rev(top, [(.1, .5), (.35, .84), (1.15, 1.0), (1.2, .94), (1.02, .9), (1.02, 0)], (0, 6.4, 0), "white mint leather", 14, lambda k, i: 2 if k >= 4 else (1 if k == 1 and i % 2 else 0))
    tube(top, [(-.9, 7.4, -.3), (-1.4, 7.42, -.46), (-1.5, 7.1, -.5), (-1.3, 6.86, -.43), (-.8, 6.84, -.26)], .09, "white", 6)
    s(top, (.3, 7.4, .3), (.95, 7.95, .8), .09, "steel_l", .14)
    # name over the door
    w = Wall(ws, C8[0], C8[1])
    w.box(0, 2.98, 3.2, .7, .16, "mint_d petrol petrol", .86)
    for e in (-1, 1):
        w.box(e * 1.3, 2.98, .1, .1, .8, "brass", .45)
    w.text("CAFE", 0, 2.7, .36, "white", .955, .28, 1.65)
    # ---- inside: bench under the far windows, menu board, lamps gone with the roof
    for i in (3, 4, 5):
        w = Wall(r, C8[i], C8[(i + 1) % 8])
        if i == 4:
            w.box(0, .3, 6.0, .4, .5, "wood_d wood wood_l", -.46)
            w.box(0, .52, 6.0, .1, .54, "blossom_d blossom blossom_l", -.46)
            for a in (-2.2, -.4, 1.7):
                w.box(a, .72, .44, .36, .16, ("coral", "hazard", "mint")[int(a + 2.2) % 3], -.34, rot=None)
        if i == 3:
            w.box(0, 1.72, 1.7, 1.3, .1, "wood_d", -.2)
            v = Wall(r, tuple(Vector(w.at(1, 0, -.25)).xz), tuple(Vector(w.at(-1, 0, -.25)).xz))
            v.quad(0, 1.72, 1.52, 1.12, .012, "char")
            v.text("TODAY", 0, 1.98, .15, "white", .024, .2, 1.5)
            v.many([(rc(-.2, 1.72 - .16 * q, .8 - .1 * (q % 2), .05), "canvas") for q in range(3)] + [(rc(.52, 1.72 - .16 * q, .14, .05), "hazard") for q in range(3)], .024)
    col(r, "Bench", (6, .6, .6), (0, .3, 4.84))
    NOTES["Place_Cafe"] = "Entrances: south x 0 (2.4 m), east z 0 (2.2 m). Free floor about 11.5 x 9 m (corners cut by 2.4 m), only a bench along the north wall. Room_CafeCounter fits at (-2.5, 1.5)."


@building("Place_DutyFree", (14, 8, 12), 5000)
def dutyfree(r):
    """The shop with the round corner. Everything is wrapped, the ribbon is dusted daily, and the bottle on the roof can be seen from the wall."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(70)
    X, Z, H, T, Rc = 6.35, 5.35, 3.6, .3, 3.0

    def plan(e, n=5):
        """Footprint pushed out by e: a rectangle whose south west corner is a quarter circle."""
        q = Rc + e
        cx, cz = -X + Rc, -Z + Rc
        A = [(cx - math.sin(math.pi / 2 * (1 - i / n)) * q, cz - math.cos(math.pi / 2 * (1 - i / n)) * q) for i in range(n + 1)]
        return A + [(X + e, -Z - e), (X + e, Z + e), (-X - e, Z + e)]
    # floor: broad diagonal bands of blossom and cream, clipped by the walls
    P = []
    for i in range(12):
        for j in range(10):
            q = rect(-6 + i, -5 + i * 0 - 6 + 6 + i - i, 0, 0)
            x0, z0 = -6 + i, -5 + j
            q = rect(x0, x0 + 1, z0, z0 + 1)
            if all(not (x < -X + Rc and z < -Z + Rc and math.hypot(x + X - Rc, z + Z - Rc) > Rc - .1) for x, z in q):
                P.append((q, ("blossom_l", "white", "blossom")[(i + j) % 3] if (i + j) % 6 != 5 else "coral"))
    flat(fl, P, .034)
    flat(fl, [(plan(.12), "cream"), (rect(.9, 3.7, -6.0, -5.47), "cream"), (rect(6.47, 6.98, .8, 3.2), "cream")])
    pl = plan(0)
    N = len(pl)
    for i in range(N):
        p, q = pl[i], pl[(i + 1) % N]
        w = Wall(r, p, q)
        L, cut = w.L / 2, 1.0 + .012 * (i % 3)
        kind = "arc" if i < 5 else ("S" if i == 5 else ("E" if i == 6 else ("N" if i == 7 else "W")))
        up = ww if kind == "W" or i < 2 else (ws if kind in ("arc", "S") else None)
        doors = []
        if kind == "S":
            m0 = (p[0] + q[0]) / 2
            doors = [(2.3 - m0, 2.4)]
        if kind == "E":
            doors = [(2.0, 2.0)]
        spans = _gaps(-L, L, [(a - dw / 2 - .1, a + dw / 2 + .1) for a, dw in doors])
        if kind == "arc":
            wins = [(-L + .07, L - .07, 1.17, 3.0)]
        elif kind == "S":
            wins = [(a0 + .25, a1 - .2, 1.17, 3.0) for a0, a1 in spans if a1 - a0 > 1.4]
        elif kind == "W":
            wins = [(-L + .5 + k * 2.5, -L + 2.3 + k * 2.5, 1.7, 3.0) for k in range(3) if -L + 2.3 + k * 2.5 < L]
        elif kind == "N":
            wins = [(-4.6, -2.2, 1.9, 3.0), (-1.2, 1.2, 1.9, 3.0), (2.2, 4.6, 1.9, 3.0)]
        else:
            wins = [(-4.2, -.6, 1.9, 3.0)]
        w.solid(up, -L - (.03 if kind == "arc" else .1), L + (.03 if kind == "arc" else .1), H + .012 * (i % 3) - .012, T, "cream blossom cream", [(a - dw / 2, a + dw / 2, 0, 2.6) for a, dw in doors] + wins, cut if up else None, tones=(0, 1, 2))
        for h in wins:
            glaze(w.on(up) if up else w, (h[0] + h[1]) / 2, h[2], h[3], h[1] - h[0], "white", "glass" if (i + int(h[0] * 2)) % 2 else "sky", 0 if kind == "arc" else 1, 0, .1, .4, sill=False)
        for a, dw in doors:
            doorway(w, w.on(up) if up else w, a, dw, 2.6, "coral", .5, .2, cut if up else None)
        for a0, a1 in _gaps(-L, L, [(a - dw / 2 - .18, a + dw / 2 + .18) for a, dw in doors]):
            w.box((a0 + a1) / 2, .14, a1 - a0 + (.02 if kind == "arc" else 0), .28 - .012 * (i % 3), .44, "coral_d")
        for a0, a1 in _gaps(-L, L, [(a - dw / 2, a + dw / 2) for a, dw in doors]):
            col(r, "Wall", (a1 - a0, 3.4, T), w.at((a0 + a1) / 2, 1.7), rot_y=w.yaw)
        if kind in ("S", "W", "arc"):                                     # three thin lines around the corner
            for y in (.5, .64, .78):
                for a0, a1 in spans:
                    w.quad((a0 + a1) / 2, y, a1 - a0 - (.14 if doors else .07), .06, T / 2 + .014, "coral")
    # goods in the windows: wrapped boxes, bottles, a bear with a passport
    for i, (x, z, k) in enumerate(((-3.7, -3.55, "mint"), (-4.55, -2.75, "sky"), (-2.4, -4.55, "hazard"), (-.9, -4.75, "blossom_d"), (-5.35, -1.2, "coral"))):
        b(r, (.62, .5, .62), (x, .27, z), "white", 0, rot_y=i * 23)
        h = .4 + .1 * (i % 3)
        b(r, (.46, h, .46), (x, .52 + h / 2, z), k, 0, rot_y=i * 31 + 10)
        bx(r, (.1, h + .03, .49), (x, .53 + h / 2, z), "white", rot_y=i * 31 + 10)
    # ---- roof: two slabs with round corners, terrace of gravel, skylight
    e_ = plan(.62)
    extr(top, [(x, z) for x, z in plan(.5)], H - .02, H + .2, "coral")
    extr(top, e_, H + .18, H + .78, "white")
    extr(top, plan(.3), H + .7, H + .95, "blossom")
    skin(top, [([(x, H + .965, z) for x, z in plan(.05)], "cream", (0, 1, 0))])
    skin(top, [([(x, H + .977, z) for x, z in rect(-6 + i, -5 + i, -5 + j, -4 + j)], ("blossom_l", "white")[(i + j) % 2], (0, 1, 0)) for i in range(12) for j in range(10) if (i > 2 or j > 2) and (i + j) % 3 == 0])
    for k_, (x0, x1, z0, z1) in enumerate(((-6.0, 1.0, 4.55, 5.15), (5.55, 6.15, .8, 5.15), (2.0, 5.2, 4.55, 5.15))):   # a hedge around the terrace
        b(top, (x1 - x0, .3, z1 - z0), ((x0 + x1) / 2, H + 1.08, (z0 + z1) / 2), "white", 0)
        n_ = round(max(x1 - x0, z1 - z0) / .8)
        for q in range(n_):
            t_ = (q + .5) / n_
            along = x1 - x0 > 1
            bx(top, ((x1 - x0) / n_ if along else .5, .4 + .1 * (q % 2), .5 if along else (z1 - z0) / n_), (x0 + (x1 - x0) * t_ if along else (x0 + x1) / 2, H + 1.36, (z0 + z1) / 2 if along else z0 + (z1 - z0) * t_), ("grass", "grass_d", "grass_l")[(q + k_) % 3])
    for i in range(3):
        b(top, (1.5, .3, 1.5), (3.6 - i * 2.4, H + 1.08, 2.6), "white", 0)
        b(top, (1.24, .2, 1.24), (3.6 - i * 2.4, H + 1.2, 2.6), "sky" if i % 2 else "glass", 0, taper=.7)
    b(top, (1.3, .7, 1.0), (5.0, H + 1.28, -.6), "steel steel_l white", 0)
    for i in range(3):
        bx(top, (1.32, .05, 1.02), (5.0, H + 1.1 + i * .17, -.6), "steel")
    f = Wall(top, (-X + Rc, -Z - .62), (X + .62, -Z - .62))
    letters(f, "DUTY FREE", 0, H + .92, .78, "coral", -.62, -.4, .3, 1.5)
    f.many([(rc(0, H + .48, 2 * f.L / 2, .1), "coral")], .014)
    # the bottle: glass, neck, stopper, and a ribbon
    Y0 = H + .96
    bz = Wall(top, (-4.2, .6), (-1.8, -1.0))
    bz.box(0, Y0 + .14, 2.2, .3, 1.3, "blossom_d coral coral")
    bz.plate([(-.95, Y0 + .26), (.95, Y0 + .26), (1.08, Y0 + .5), (1.08, Y0 + 1.75), (.7, Y0 + 2.12), (-.7, Y0 + 2.12), (-1.08, Y0 + 1.75), (-1.08, Y0 + .5)], -.42, .42, "blossom")
    bz.plate([(-.72, Y0 + .5), (.72, Y0 + .5), (.84, Y0 + .66), (.84, Y0 + 1.4), (-.84, Y0 + 1.4), (-.84, Y0 + .66)], .3, .46, "blossom_l")
    bz.box(0, Y0 + 2.28, .5, .4, .42, "brass brass hazard")
    bz.plate([(-.4, Y0 + 2.44), (.4, Y0 + 2.44), (.55, Y0 + 2.8), (.25, Y0 + 3.16), (-.25, Y0 + 3.16), (-.55, Y0 + 2.8)], -.24, .24, "sky")
    bz.text("ZERO", 0, Y0 + .74, .27, "coral_d", .475, .26, 1.5)
    for q in (-1, 1):
        bz.plate([(0, Y0 + 2.2), (q * .62, Y0 + 2.42), (q * .56, Y0 + 2.04)][::q], .2, .3, "white")
    # light ring under the canopy
    pr = plan(.46)
    for i in range(6):
        p, q = pr[i], pr[i + 1]
        s(top, (p[0], H - .04, p[1]), (q[0], H - .04, q[1]), .12, "glow_white", .1)
    NOTES["Place_DutyFree"] = "Entrances: south x 2.3 (2.4 m), east z 2 (2.0 m). Free floor x -5.8..6.1, z -4.0..5.1; the round south west corner (radius 3) holds five display boxes. Room_DutyFreeShelves fits at (-2, 2)."


def sash(w, a, y0, y1, wd, trim="white", pane="glass", nx=1, o=0.0, fw=.1):
    """Window on a wall that has no hole: pane, frame, bars, sill."""
    w.quad(a, (y0 + y1) / 2, wd, y1 - y0, o + .014, pane)
    out = lambda e: [(a - wd / 2 - e, y0 - e), (a + wd / 2 + e, y0 - e), (a + wd / 2 + e, y1 + e), (a - wd / 2 - e, y1 + e)]
    w.band(out(0), out(fw), o - .02, o + .09, trim, True)
    for i in range(1, nx + 1):
        w.box(a - wd / 2 + wd * i / (nx + 1), (y0 + y1) / 2, .06, y1 - y0, .06, trim, o + .03)


@building("Place_GuestHouse", (14, 8, 12), 6000)
def guesthouse(r):
    """A meadow grows on the roof. Forty-one beds were made up every morning, and the feather beds hang over the balcony to air."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(41)
    X, Z, H, T = 6.05, 4.75, 3.2, .34
    ZN, RY = 5.6, 7.35                                                  # ridge along z
    cut = 1.0
    flat(fl, planks(-X, X, -Z, Z, 3, ("wood_l", "wood", "wood_l", "canvas"), .8) + [(rect(-3.4, -.6, -5.6, -Z), "concrete_l"), (rect(X, 6.75, 1.1, 3.3), "concrete_l")])
    flat(fl, [(rect(-3.1, -.3, -3.6, -1.2), "sky")], .034)
    flat(fl, [(rect(-2.95, -.45, -3.45, -1.35), "white")], .046)
    flat(fl, [(rect(-2.8, -.6, -3.3, -1.5), "sky")], .058)
    flat(fl, tiles(-5.88, -3.68, -4.58, -.48, 4, 8, lambda i, j: "mint" if (i + j) % 2 else "white"), .034)
    # ---- white plaster below
    south, west, north, east = sides(r, X, Z)
    DS, DE = (-3.0, -1.0, 0, 2.4), (1.2, 3.2, 0, 2.3)
    SW, WW = [(-5.4, -3.9, 1.2, 2.4), (.6, 2.4, 1.2, 2.4), (3.5, 5.3, 1.2, 2.4)], [(-3.6, -1.8, 1.2, 2.4), (-.4, 1.4, 1.2, 2.4), (2.4, 3.8, 1.2, 2.4)]
    NW, EW = [(-4.6, -2.8, 1.2, 2.4), (-.9, .9, 1.2, 2.4), (2.8, 4.6, 1.2, 2.4)], [(-3.8, -2.2, 1.2, 2.4), (-1.2, .3, 1.2, 2.4)]
    XO, ZO = X + T / 2, Z + T / 2
    tn, KEY = (0, 1, 2), "cream white white"
    south.solid(ws, -XO, XO, H, T, KEY, [DS] + SW, cut, tones=tn)
    west.solid(ww, -Z + T / 2, Z - T / 2, H, T, KEY, WW, cut, tones=tn)
    north.solid(None, -XO, XO, H, T, KEY, NW, tones=tn)
    east.solid(None, -Z + T / 2, Z - T / 2, H, T, KEY, [DE] + EW, tones=tn)
    fs = sides(r, XO, ZO)
    for w, f, up, wins in ((south, fs[0], ws, SW), (west, fs[1], ww, WW), (north, fs[2], None, NW), (east, fs[3], None, EW)):
        for k, h in enumerate(wins):
            a, wd = (h[0] + h[1]) / 2, h[1] - h[0]
            q = w.on(up) if up else w
            glaze(q, a, h[2], h[3], wd, "wood_l", "glass" if k % 2 else "sky", 1, 0, .1, .42, sill=False)
            if up:
                u = f.on(up)
                for e in (-1, 1):                                       # shutters with a heart
                    x = a + e * (wd / 2 + .3)
                    u.box(x, 1.8, .46, 1.24, .08, "sky", .03)
                    u.poly([(x, 1.68), (x + .11, 1.84), (x + .07, 1.94), (x, 1.88), (x - .07, 1.94), (x - .11, 1.84)], .084, "white")
                flowerbox(f, a, .82, wd + .1, 11 * k + round(wd * 7), .12, "wood")
    for w, f, L, d in ((south, fs[0], XO, DS), (west, fs[1], ZO, None), (north, fs[2], XO, None), (east, fs[3], ZO, DE)):
        for a0, a1 in _gaps(-L, L, [(d[0] - .2, d[1] + .2)] if d else []):
            f.box((a0 + a1) / 2, .2, a1 - a0 + (.1 if abs(f.n.z) > .5 else -.14), .4, .14, "concrete_l", .02)
            n = max(2, round((a1 - a0) / 1.1))
            f.many([(rc(a0 + (a1 - a0) * (i + .5) / n, .12 + .16 * (i % 2), (a1 - a0) / n * .7, .14), "concrete" if i % 3 else "concrete_d") for i in range(n)], .104)
    doorway(south, south.on(ws), -2, 2.0, 2.4, "wood_d", .56, .2, cut)
    doorway(east, east, 2.2, 2.0, 2.3, "wood_d", .56, .2, None)
    # ---- timber gable in the south with the balcony, plain one in the north
    slope_ = lambda x: H + .1 + (RY - .3 - H - .1) * (1 - abs(x) / 6.9)
    for f, t_ in ((fs[0].on(ws), 1), (fs[2].on(top), 0)):
        P = []
        n = 17
        for i in range(n):
            x0, x1 = -XO - .1 + 2 * (XO + .1) * i / n, -XO - .1 + 2 * (XO + .1) * (i + 1) / n
            pts = [(x0, H - .15), (x1, H - .15), (x1, slope_(x1))] + ([(0, slope_(0))] if x0 < 0 < x1 else []) + [(x0, slope_(x0))]
            P.append((pts, 0, i % 2, i % 2))
        f.slab(.3, P, "wood wood_l")
    f = fs[0].on(ws)
    f.box(-1.9, 4.42, .96, 1.9, .1, "sky", .16)                              # balcony door and windows
    sash(f, -1.9, 4.0, 5.2, .6, "white", "glass", 0, .22)
    for a in (.4, 2.2):
        sash(f, a, 4.0, 5.0, 1.0, "white", "sky", 1, .15)
    b(ws, (9.6, .16, 1.0), (0, 3.44, -ZO - .5), "wood_d wood wood_l", 0)
    for x in (-4.6, -1.5, 1.5, 4.6):
        s(ws, (x, 2.7, -ZO), (x, 3.38, -ZO - .86), .14, "wood_d")
    q = Wall(ws, (-4.8, -ZO - .95), (4.8, -ZO - .95))
    q.box(0, 4.36, 9.7, .1, .16, "wood_d wood wood_l")
    q.box(0, 3.62, 9.6, .08, .08, "wood")
    for i in range(18):
        a = -4.7 + i * 9.4 / 17
        q.plate([(a - .13, 3.54), (a + .13, 3.54), (a + .07, 3.82), (a + .15, 4.05), (a + .1, 4.34), (a - .1, 4.34), (a - .15, 4.05), (a - .07, 3.82)], -.03, .03, "wood_l" if i % 2 else "canvas")
    for e in (-1, 1):
        b(ws, (.08, .1, 1.0), (e * 4.76, 4.36, -ZO - .48), "wood", 0)
    for a, k in ((-3.6, "white"), (-1.9, "blossom"), (.2, "white"), (1.8, "sky"), (3.6, "hazard")):      # feather beds in the sun
        stack(ws, [[(a + e * hw, y, -ZO - .95 + zz) for e, zz in ((-1, -.17), (1, -.17), (1, .17), (-1, .17))] for y, hw in ((3.72, .6), (3.9, .7), (4.35, .68), (4.52, .6))],
              k + " " + ("blossom_l" if k == "white" else "white"), lambda i, j: 1 if i == 1 and j == 0 else 0)
    f.box(3.95, 5.1, .1, .1, .1, "iron", .2)
    # sign on chains next to the door
    f.box(.0, 2.86, 3.1, .5, .12, "wood_d wood_d wood", .3)
    f.text("GUESTS", 0, 2.68, .22, "white", .375, .26, 1.6)
    for e in (-1, 1):
        f.box(e * 1.3, 2.86, .1, .3, .36, "wood_d", .14)
    # ---- the meadow roof
    G = ("grass", "grass_l", "grass", "grass_d")
    eave, ey = 6.98, H + .1
    for e in (-1, 1):
        A, B_ = ((-eave, ey, 5.95), (-eave, ey, -5.95)) if e < 0 else ((eave, ey, -5.95), (eave, ey, 5.95))
        D, C_ = (0, RY, A[2]), (0, RY, B_[2])
        slope(top, A, B_, C_, D, 7, 9, G, 5 + e, .1, "grass_d", .2)
        n = Vector((e * (RY - ey), eave, 0)).normalized()
        for zz in (-5.95, 5.95):                                         # barge boards with carved ends
            s(top, (e * (eave + .02), ey - .06, zz), (0, RY - .02, zz), .14, "white", .42)
            b(top, (.3, .5, .16), (e * (eave - .1), ey - .1, zz), "wood_d", 0)
        s(top, (e * (eave + .0), ey - .02, -5.9), (e * (eave + .0), ey - .02, 5.9), .2, "wood", .2)
        at = lambda u, z: tuple(Vector((e * eave * (1 - u), ey + (RY - ey) * u, z)) + n * .05)
        for i in range(13 if e < 0 else 6):
            u, z = g.uniform(.08, .9), g.uniform(-5.4, 5.4)
            p = at(u, z)
            k = g.choice(("poppy", "white", "hazard", "blossom", "white"))
            for q in range(3):
                a_, d_ = g.uniform(-.3, .3), g.uniform(-.3, .3)
                bx(top, (.15, .17, .15), (p[0] + a_, p[1] + .08 - e * a_ * (RY - ey) / eave, p[2] + d_), k, rot_y=g.uniform(0, 90))
        for i in range(6):
            p = at(g.uniform(.1, .85), g.uniform(-5.3, 5.3))
            cone(top, (p[0], p[1] - .05, p[2]), .13, g.uniform(.3, .5), g.choice(("grass_l", "grass_d")), 3, rot=(g.uniform(-15, 15), g.uniform(0, 90), g.uniform(-15, 15)))
    tube(top, [(0, RY + .02, -5.98), (0, RY + .02, 5.98)], .16, "wood_d", 6)
    b(top, (.9, 1.6, .9), (2.2, 6.7, 2.9), "concrete_l white white", 0)
    b(top, (1.1, .14, 1.1), (2.2, 7.5, 2.9), "wood_d", 0)
    for e in (-1, 1):
        s(top, (2.2 + e * .3, 7.5, 2.9), (2.2, 7.96, 2.9), .1, "wood_d", .5)
    # ---- five rooms: lounge and bathroom in front, the family room behind them, two bedrooms in the east
    h = Home(globals(), r, "cream white cream", "wood")
    zi, xi = Z - T / 2, X - T / 2
    h.wall("x", 1.3, -zi, zi, [(-1.45, 1.6)])
    k = h.wall("z", -.4, -xi, 1.22, [(.32, 1.55)])
    h.wall("z", .3, 1.38, xi, [(2.85, 1.6)])
    h.wall("x", -3.6, -zi, -.48, [(-1.7, 1.5)])
    k.box(.55, 1.75, 1.5, 1.0, .1, "wood_d", h.T / 2 + .01)               # key board, every key is there
    k.many([(rc(-.03 + (i % 6) * .23, 2.01 - .3 * (i // 6), .05, .16), "brass") for i in range(18)], h.T / 2 + .076)
    h.desk(-1.75, -1.12, 0, 1.1, .6, "wood_l", "wood")
    h.tub(-4.95, -4.15, 180)
    h.toilet(-5.5, -2.6, 270)
    h.basin(-5.6, -1.6, 270)
    h.wardrobe(-5.6, -.82, 270, .6, "wood_l", "white", 1.7)
    h.wardrobe(5.55, 3.9, 90, 1.1, "wood_l", "white")
    wallcol(r, "z", -Z, -XO, XO, 3.2, [(-2, 2.0)], T)
    wallcol(r, "z", Z, -XO, XO, 3.2, (), T)
    wallcol(r, "x", -X, -ZO, ZO, 3.2, (), T, "Side")
    wallcol(r, "x", X, -ZO, ZO, 3.2, [(2.2, 2.0)], T, "Side")
    NOTES["Place_GuestHouse"] = ("Entrances: south x -2 (2.0 m), east z 2.2 (2.0 m). Rooms: lounge x -3.5..1.2, z -4.6..-0.5; bathroom x -5.9..-3.7 beside it; family room x -5.9..1.2, z -0.3..4.6 "
                                 "(Room_GuestBeds stands there); bedrooms x 1.4..5.9, z -4.6..0.2 and 0.4..4.6. The other beds are placed by CheckpointRooms. The balcony is not walkable.")


@building("Place_Chapel", (10, 13, 14), 5000)
def chapel(r):
    """White and small, with a sky-blue spire. Its bell was rung for the first guest only, so it was never rung."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Window")
    g = random.Random(12)
    X, Z0, Z1, H, T, cut = 4.2, -4.4, 6.55, 3.7, .36, 1.0
    XO, RY = X + T / 2, 7.6
    zc, LZ = (Z0 + Z1) / 2, Z1 - Z0
    # floor: pale stone, a blue runner with a white edge
    P = tiles(-X, X, Z0, Z1, 7, 9, lambda i, j: g.choice(("white", "cream", "concrete_l", "white"))) + [(rect(-1.5, 1.5, -6.9, Z0), "concrete_l"), (rect(-5.0, -X, 2.1, 4.1), "concrete_l")]
    flat(fl, P)
    flat(fl, [(rect(-.8, .8, -6.6, 4.0), "sky")], .034)
    flat(fl, [(rect(e * .62 - .05, e * .62 + .05, -6.6, 4.0), "white") for e in (-1, 1)] + [([(-.3, 3.0), (0, 2.5), (.3, 3.0), (0, 3.5)], "hazard")], .046)
    # ---- the nave; a on the side walls is measured from the middle of the nave
    south, north = Wall(r, (-XO, Z0), (XO, Z0)), Wall(r, (XO, Z1), (-XO, Z1))
    west, east = Wall(r, (-X, Z1 - T / 2), (-X, Z0 + T / 2)), Wall(r, (X, Z0 + T / 2), (X, Z1 - T / 2))
    tn, KEY = (0, 1, 2), "cream white white"
    dw = zc - 3.1                                                        # west door at z 3.1
    south.solid(ws, -XO, XO, H, T, KEY, [(-1.1, 1.1, 0, 2.6)], cut, tones=tn)
    west.solid(ww, -west.L / 2, west.L / 2, H, T, KEY, [(dw - .95, dw + .95, 0, 2.4)], cut, tones=tn)
    north.solid(None, -XO, XO, H, T, KEY, (), tones=tn)
    east.solid(None, -east.L / 2, east.L / 2, H, T, KEY, (), tones=tn)
    doorway(west, west.on(ww), dw, 1.9, 2.4, "sky_d", .56, .2, cut)
    GL = ("sky", "coral", "hazard", "mint", "blossom", "poppy")
    fw, fe, ie = Wall(ww, (-XO, Z1), (-XO, Z0)), Wall(r, (XO, Z0), (XO, Z1)), Wall(r, (X - T / 2, Z1), (X - T / 2, Z0))

    def coloured(w, a, y0, ys, wd, k0, t=.014, trim="cream"):
        """Lancet window from coloured fields."""
        n = 4
        for j in range(n):
            u, v = y0 + (ys - y0) * j / n, y0 + (ys - y0) * (j + 1) / n
            w.many([(rc(a + e * wd / 4, (u + v) / 2, wd / 2, v - u), GL[(j * 2 + (e > 0) + k0) % 6]) for e in (-1, 1)], t)
        w.poly([(a - wd / 2, ys), (a + wd / 2, ys), (a, ys + wd * .8)], t, GL[(k0 + 3) % 6])
        ot = lambda e: [(a - wd / 2 - e, y0 - e), (a - wd / 2 - e, ys + e * .3), (a, ys + wd * .8 + e * 1.4), (a + wd / 2 + e, ys + e * .3), (a + wd / 2 + e, y0 - e)]
        w.band(ot(0), ot(.12), t - .04, t + .09, trim, True)
        w.box(a, (y0 + ys) / 2 + .1, .05, ys - y0 + .2, .06, "iron", t + .01)
    for k, z in enumerate((-2.6, -.2, 5.05)):
        coloured(fw, zc - z, 1.35, 2.5, .8, k)
    for k, z in enumerate((-2.8, -.4, 2.0, 4.4)):
        coloured(ie, zc - z, 1.35, 2.5, .8, k + 1)
        coloured(fe, z - zc, 1.35, 2.5, .8, k + 1)
    # buttresses and plinth
    for w, up, a_ in ((Wall(r, (-XO, Z1), (-XO, Z0)), ww, [zc - z for z in (-4.1, -1.4, 1.4, 5.8)]), (fe, None, [z - zc for z in (-4.1, -1.6, .8, 3.2, 5.8)])):
        for a in a_:
            w.box(a, cut / 2 - .015, .4, cut - .03, .5, "white", .2)
            q = w.on(up) if up else w
            y0 = cut + .06 if up else cut - .1
            q.plate([(a - .2, y0), (a + .2, y0), (a + .2, 2.7), (a - .2, 2.7)], -.05, .34, "white")
            q.plate([(a - .24, 2.66), (a + .24, 2.66), (a + .24, 2.8), (a - .24, 2.8)], -.05, .4, "sky")
        for a0, a1 in _gaps(-w.L / 2, w.L / 2, [(dw - 1.15, dw + 1.15)] if up else []):
            w.box((a0 + a1) / 2, .18, a1 - a0, .36, .13, "concrete_l", .055)
    for e in (-1, 1):
        coloured(Wall(ws, (-XO, Z0 - T / 2), (XO, Z0 - T / 2)), e * 3.05, 1.35, 2.6, .8, 3 + e)
    # rose over the altar
    inN = Wall(r, (-X, Z1 - T / 2), (X, Z1 - T / 2))
    for q in range(12):
        t0, t1 = 2 * math.pi * q / 12, 2 * math.pi * (q + 1) / 12
        c0 = (0, 2.75)
        inN.many([([c0, (math.cos(t0) * .4, 2.75 + math.sin(t0) * .4), (math.cos(t1) * .4, 2.75 + math.sin(t1) * .4)], GL[(q + 2) % 6]),
                  ([(math.cos(t0) * .4, 2.75 + math.sin(t0) * .4), (math.cos(t0) * .78, 2.75 + math.sin(t0) * .78), (math.cos(t1) * .78, 2.75 + math.sin(t1) * .78), (math.cos(t1) * .4, 2.75 + math.sin(t1) * .4)], GL[q % 6])], .014)
    C1 = lambda R, n=12: [(math.cos(2 * math.pi * i / n) * R, 2.75 + math.sin(2 * math.pi * i / n) * R) for i in range(n)]
    inN.band(C1(.78), C1(.92), -.03, .1, "cream", True)
    # altar, two candles, pews with a folded blanket each
    b(r, (2.2, .9, .8), (0, .47, 5.05), "cream white white", .03)
    bx(r, (.8, .7, .86), (0, .6, 5.05), "sky")
    bx(r, (.8, .04, .88), (0, .95, 5.05), "sky")
    for e in (-1, 1):
        c(r, .07, .4, (e * .8, 1.1, 5.05), "white", 6)
        c(lit, .035, .12, (e * .8, 1.35, 5.05), "glow_amber", 5, r2=.0)
    c(r, .13, .22, (0, 1.06, 5.05), "sky_d", 7)
    for i in range(5):
        t = 2 * math.pi * i / 5
        bx(r, (.13, .13, .13), (math.cos(t) * .12, 1.2 + .04 * (i % 2), 5.05 + math.sin(t) * .12), ("poppy", "white", "blossom", "hazard", "blossom")[i], rot_y=i * 30)
    col(r, "Altar", (2.2, 1, .8), (0, .5, 5.05))
    for j, z in enumerate((-3.0, -1.5, 0.0)):
        for e in (-1, 1):
            x = e * 2.45
            bx(r, (2.4, .08, .42), (x, .44, z), "wood_l")
            bx(r, (2.4, .44, .07), (x, .72, z - .22), "wood", rot=(-8, 0, 0))
            for q in (-1, 1):
                bx(r, (.08, .86, .5), (x + q * 1.2, .43, z - .04), "wood_d")
            b(r, (.5, .12, .34), (x + (.5 if j % 2 else -.4) * e, .53, z), ("blossom", "sky", "mint", "hazard", "coral", "white")[j * 2 + (e > 0)], 0)
            col(r, "Pew", (2.5, .9, .5), (x, .45, z))
    # ---- the roof of the nave
    S_ = ("sky", "sky_d", "sky", "sky", "mint")
    ey = H + .02
    ZS, ZN = Z0 - .25, Z1 + .4
    for e in (-1, 1):
        A, B_ = ((-4.95, ey, ZN), (-4.95, ey, ZS)) if e < 0 else ((4.95, ey, ZS), (4.95, ey, ZN))
        slope(top, A, B_, (0, RY, B_[2]), (0, RY, A[2]), 9, 10, S_, 9 + e, .06, "sky_d", .1)
        for zz in (ZS, ZN):
            s(top, (e * 4.97, ey - .04, zz), (0, RY, zz), .12, "white", .32)
        s(top, (e * 4.9, ey - .03, ZS), (e * 4.9, ey - .03, ZN), .16, "white", .2)
    s(top, (0, RY + .04, ZS), (0, RY + .04, ZN), .2, "white", .16)
    for w, q in ((Wall(ws, (-XO, Z0), (XO, Z0)), ws), (Wall(top, (XO, Z1), (-XO, Z1)), top)):
        w.slab(T, [([(-XO, H - .1), (XO, H - .1), (XO, H + .34), (0, RY - .14), (-XO, H + .34)], 0, 0, 0)], "white")
    # ---- the tower stands in front of the nave, one walks in below it
    TX, TZ0, TZ1 = 1.75, -6.75, Z0 - T / 2 + .06
    tz = (TZ0 + TZ1) / 2
    for y0, y1, q in ((0, cut, r), (cut + .07, 3.4, top)):
        for e in (-1, 1):
            b(q, (.5, y1 - y0 - (.08 if q is r else 0), TZ1 - TZ0), (e * (TX - .25), (y0 + y1) / 2, tz), "white", 0)
    b(top, (3.5, 5.6, 2.2), (0, 6.1, tz), "white", 0)
    f, fww = Wall(top, (-TX, TZ0), (TX, TZ0)), Wall(top, (-TX, TZ1), (-TX, TZ0))
    f.band([(-1.25, 0 + cut + .06), (-1.25, 2.5), (0, 3.3), (1.25, 2.5), (1.25, cut + .06)], [(-1.55, cut + .06), (-1.55, 2.64), (0, 3.68), (1.55, 2.64), (1.55, cut + .06)], -.2, .14, "sky")
    f.slab(.4, [([(-1.25, 3.42), (-1.25, 2.5), (0, 3.3), (1.25, 2.5), (1.25, 3.42)], 0, 0, 0)], "white")
    coloured(f, 0, 4.3, 5.3, .7, 2)
    coloured(fww, 0, 4.3, 5.3, .6, 4)
    for y, k in ((6.35, "sky"), (8.75, "sky")):
        b(top, (3.74, .16, 2.44), (0, y, tz), k, 0)
    for w, hw in ((f, 1.0), (fww, .62)):                                 # sound openings, the bell behind them
        w.poly([(-hw * .7, 6.75), (hw * .7, 6.75), (hw * .7, 7.8), (0, 8.35), (-hw * .7, 7.8)], .014, "blue_d")
        ot = lambda e: [(-hw * .7 - e, 6.75 - e), (-hw * .7 - e, 7.8 + .4 * e), (0, 8.35 + e * 1.3), (hw * .7 + e, 7.8 + .4 * e), (hw * .7 + e, 6.75 - e)]
        w.band(ot(0), ot(.12), -.03, .1, "cream", True)
        w.plate([(-.3, 6.98), (.3, 6.98), (.2, 7.2), (.16, 7.56), (-.16, 7.56), (-.2, 7.2)], .02, .08, "brass")
    # spire of blue shingles
    R4 = lambda hx, hz, y: rct(hx, hz, y, 3, 2, (0, tz))
    rr = [R4(2.05, 1.4, 8.8), R4(2.05, 1.4, 8.9)]
    for i in range(5):
        t0, t1 = i / 5, (i + 1) / 5
        W = lambda t: (1.95 * (1 - t) ** 1.25 + .05, 1.32 * (1 - t) ** 1.25 + .05, 8.94 + 3.3 * t)
        a, d_ = W(t0), W(t1)
        rr += [R4(a[0], a[1], a[2]), R4(d_[0] + .05, d_[1] + .05, d_[2])]
    stack(top, rr, "sky sky_d white mint", lambda k, i: 2 if k < 1 else (1 if k % 2 == 1 else g.choice((0, 0, 1, 0, 3))))
    ball(top, (0, 12.28, tz), .16, "brass", 6)
    bx(top, (.07, .7, .07), (0, 12.64, tz), "brass")
    bx(top, (.42, .07, .07), (0, 12.72, tz), "brass")
    flowers(r, [(-2.3, -5.1, .34), (-3.0, -5.0, .28), (2.4, -5.1, .36), (3.2, -5.0, .3), (-4.75, .0, .3), (-4.75, 5.3, .28)], 6)
    # ---- collision
    wallcol(r, "z", Z0, -XO, XO, 3.4, [(0, 2.2)], T)
    wallcol(r, "z", Z1, -XO, XO, 3.4, (), T)
    wallcol(r, "x", -X, Z0, Z1, 3.4, [(3.1, 1.9)], T, "Side")
    wallcol(r, "x", X, Z0, Z1, 3.4, (), T, "Side")
    for e in (-1, 1):
        col(r, "Tower", (.5, 3.4, TZ1 - TZ0), (e * (TX - .25), 1.7, tz))
    NOTES["Place_Chapel"] = "Entrances: south through the tower x 0 (2.2 m), west z 3.1 (1.9 m). Three rows of pews at z -3..0, free floor z .6..4.5 over the full width of 8 m, aisle 2.4 m."


@building("Place_BorderHouse", (12, 7, 10), 5000)
def borderhouse(r):
    """The way out. A lane under a wide mint roof, a barrier, a guest book, and a counter where somebody would have said: come in."""
    top, fl, lg, lr = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Green"), group(r, "Light_Red")
    g = random.Random(22)
    # lane z -3.9..0.3 along x, the house stands on its north side
    P = [(rect(-6 + i, -5 + i, -4.1 + j * 1.1, -3.0 + j * 1.1), g.choice(("cream", "concrete_l", "white", "cream"))) for i in range(12) for j in range(4)]
    P += [(rect(-6, 6, -4.9, -4.1), "concrete_l"), (rect(-6, 6, .3, .9), "concrete_l"), (rect(-6, -3.6, .9, 4.3), "concrete_l"), (rect(4.8, 6, .9, 4.3), "concrete_l"), (rect(-6, 6, 4.3, 4.7), "concrete_l")]
    P += planks(-3.6, 1.55, .9, 4.3, 6, ("wood_l", "canvas", "wood_l", "wood"), .57) + planks(1.55, 4.8, .9, 4.3, 7, ("wood", "wood_l"), .57)
    flat(fl, P)
    flat(fl, [(rect(.9, 1.2, -4.0, .2), "white")] + [([(-4.6 + k * 1.3, -2.6), (-3.9 + k * 1.3, -1.9), (-4.6 + k * 1.3, -1.2), (-4.9 + k * 1.3, -1.2), (-4.2 + k * 1.3, -1.9), (-4.9 + k * 1.3, -2.6)], "coral") for k in range(3)], .034)
    ground_text(fl, "BYE", 3.6, -1.9, .7, "coral", .034, (1, 0), .22, 1.5)
    # ---- the house, butter yellow with white corners: the officer's room with the counter, and where he slept
    ws, ww = group(r, "Wall_S"), group(r, "Wall_W")
    hx, z0, z1, H, T, cut = 4.2, .9, 4.3, 3.0, .2, 1.0
    xc, zc = .6, (z0 + z1) / 2
    M, F = sides(r, hx - T / 2, (z1 - z0) / 2 - T / 2, (xc, zc)), sides(r, hx, (z1 - z0) / 2, (xc, zc))
    DX = -3.1                                                                # the door, a on the south wall
    wins = ([(-.95, 1.95, 1.28, 2.28), (2.8, 3.7, 1.25, 2.3)], [(-1.2, -.3, 1.25, 2.3), (.3, 1.2, 1.25, 2.3)], [], [])
    for i, w in enumerate(M):
        L = hx if i in (0, 2) else (z1 - z0) / 2 - T
        w.solid((ws, ww, None, None)[i], -L, L, H, T, "hazard_d cream cream", ([(DX - .8, DX + .8, 0, 2.25)] if i == 0 else []) + wins[i], cut if i < 2 else None, tones=(0, 1, 2))
    for i, w in enumerate(F):
        up = w.on((ws, ww)[i]) if i < 2 else w
        L = w.L / 2
        gaps = [(DX - 1.0, DX + 1.0)] if i == 0 else []
        for a0, a1 in _gaps(-L - .05, L + .05, gaps):
            w.box((a0 + a1) / 2, .2, a1 - a0, .4, .14, "concrete_l", .02)
        for e in (-1, 1):
            if (i, e) != (0, -1):                                            # there the door frame stands
                for y0, y1, q in ((.02, cut - .04, w), (cut + .06, H - .04, up)):
                    q.box(e * (L - .12), (y0 + y1) / 2, .3, y1 - y0, .1, "white", .03)
        up.box(0, H - .12, w.L - .3, .2, .1, "white", .03)
        k = round(w.L / .5)
        at = [-L + .3 + (w.L - .6) * (j + .5) / k for j in range(k)]
        free = lambda a: not any(g0 - .12 < a < g1 + .12 for g0, g1 in gaps + [(p[0], p[1]) for p in wins[i]])
        if i > 1:                                                            # the far walls are not cut
            w.many([(rc(a, 1.65, .05, 2.4), "straw") for a in at], .012)
            continue
        w.many([(rc(a, .7, .05, .5), "straw") for a in at if not gaps or not gaps[0][0] < a < gaps[0][1]], .012)
        if any(free(a) for a in at):
            up.many([(rc(a, 1.95, .05, 1.7), "straw") for a in at if free(a)], .012)
    doorway(M[0], M[0].on(ws), DX, 1.6, 2.25, "mint_d", .4, .16, cut)
    f, fu = F[0], F[0].on(ws)
    fu.box(.5, 2.36, 3.1, .12, .3, "white", .06)                             # the counter window, open
    f.box(.5, 1.12, 3.2, .12, .6, "wood_l", .24)
    for e in (-1, 1):
        fu.box(.5 + e * 1.0, 1.78, .86, 1.0, .05, "glass" if e < 0 else "sky", -.08)
    f.box(1.05, 1.22, .5, .1, .36, "red", .32)                               # guest book, and a bell
    f.box(1.05, 1.28, .46, .06, .32, "paper", .32)
    rev(r, [(0, .11), (.05, .1), (.12, .02)], f.at(-.2, 1.17, .34), "brass", 7)
    glaze(fu, 3.25, 1.25, 2.3, .9, "white", "sky", 1, 0, .1, .1, sill=False)
    flowerbox(f, 3.25, .8, 1.0, 3, .16, "mint_d")
    for k_, a in enumerate((-.75, .75)):
        glaze(F[1].on(ww), a, 1.25, 2.3, .9, "white", "glass", 1, 0, .1, .1, sill=False)
        flowerbox(F[1], a, .8, 1.1, 5 + k_, .16, "mint_d")
    wallcol(r, "z", z0 + T / 2, xc - hx, xc + hx, H, [(xc + DX, 1.6)], T)
    wallcol(r, "z", z1 - T / 2, xc - hx, xc + hx, H, (), T)
    for x in (xc - hx + T / 2, xc + hx - T / 2):
        wallcol(r, "x", x, z0 + T, z1 - T, H, (), T, "Side")
    h = Home(globals(), r, "cream white cream", "mint_d", 2.5, .14)
    h.wall("x", 1.55, z0 + T, z1 - T, [(3.3, 1.45)])
    h.desk(.55, 1.45, 180, 1.8, .66, "wood_l", "wood")
    h.wardrobe(-.6, 3.82, 0, 1.5, "mint_d", "mint", 1.8)                         # the stamps of eleven weeks
    h.bed(4.1, 2.12, 180, "coral", "wood_l")
    h.basin(4.35, 3.75, 90)
    # ---- posts and the big roof, light and flat like a hat
    for x in (-5.2, -1.7, 1.8, 5.3):
        b(r, (.5, .5, .5), (x, .25, -4.45), "concrete_l white white", 0)
        b(r, (.2, 3.0, .2), (x, 1.9, -4.45), "white", 0)
        for e in (-1, 1):
            s(r, (x, 2.75, -4.45), (x + e * .62, 3.32, -4.45), .12, "mint_d")
        col(r, "Post", (.5, 3, .5), (x, 1.5, -4.45))
    for z in (-4.45,):
        b(top, (11.4, .24, .26), (0, 3.36, z), "white", 0)
    for x in (-5.2, 5.3):
        b(top, (.2, .22, 5.3), (x, 3.36, -1.8), "white", 0)
    ey, ry = 3.34, 5.55
    A, B_, C_, D = (-6, ey, -5), (6, ey, -5), (6, ey, 5), (-6, ey, 5)
    R0, R1 = (-1.9, ry, 0), (1.9, ry, 0)
    M = ("mint", "mint_d", "mint", "mint", "white")
    b(top, (11.9, .1, 9.9), (0, ey - .02, 0), "white", 0)
    slope(top, A, B_, R1, R0, 6, 8, M, 1, .07, "mint_d", .08)
    slope(top, C_, D, R0, R1, 6, 8, M, 2, .07, "mint_d", .08)
    slope(top, D, A, R0, R0, 6, 6, M, 3, .07, "mint_d", .08)
    slope(top, B_, C_, R1, R1, 6, 6, M, 4, .07, "mint_d", .08)
    for p, q in ((A, R0), (D, R0), (B_, R1), (C_, R1), (R0, R1)):
        s(top, (p[0], p[1] + .06, p[2]), (q[0], q[1] + .06, q[2]), .18, "white", .14)
    for p, q in ((A, B_), (B_, C_), (C_, D), (D, A)):
        s(top, p, q, .16, "coral", .26)
    # a little lantern tower with a dove that points east
    b(top, (1.0, .7, 1.0), (0, 5.75, 0), "white", 0)
    for w in sides(top, .5, .5):
        w.quad(0, 5.84, .6, .36, .014, "hazard")
    stack(top, [rct(.72, .72, 6.06), rct(.72, .72, 6.14), rct(.05, .05, 6.6)], "coral coral_d", lambda k, i: i % 2)
    s(top, (0, 6.5, 0), (0, 6.86, 0), .06, "brass")
    v = Wall(top, (-.5, 0), (.5, 0))
    v.plate([(-.5, 6.72), (-.1, 6.66), (.3, 6.72), (.55, 6.86), (.3, 6.88), (.05, 6.84), (-.15, 7.0), (-.3, 6.84)], -.03, .03, "white")
    # name on the eaves
    e_ = Wall(top, (-6, -5.06), (6, -5.06))
    e_.box(0, 3.5, 5.6, .66, .22, "petrol petrol petrol_l", .05)
    e_.text("SAFE TRAVELS", 0, 3.31, .24, "white", .175, .26, 1.6)
    # ---- barrier: pivot on the house side, the arm lies across the lane
    b(r, (.5, 1.0, .5), (2.4, .5, .5), "coral_d coral coral", 0)
    b(r, (.56, .1, .56), (2.4, 1.02, .5), "white", 0)
    p = pivot(r, "Anim_Arm", (2.4, .92, .1))
    axle(b(p, (.18, .34, .5), (0, 0, 0), "white", 0))
    axle(b(p, (.1, .16, 4.1), (0, 0, -2.2), "white", 0))
    for i in range(4):
        axle(b(p, (.13, .19, .5), (0, 0, -.7 - 1.02 * i), "coral", 0))
    axle(b(p, (.14, .3, .4), (0, -.06, .35), "iron", 0))
    # traffic light beside the lane, seen from the west
    s(r, (1.5, .02, -4.35), (1.5, 2.6, -4.35), .12, "white")
    b(r, (.34, .96, .4), (1.5, 2.42, -4.35), "petrol_d petrol petrol", 0)
    lw = Wall(r, (1.33, -4.15), (1.33, -4.55))
    for y, q, k in ((2.66, lr, "glow_red"), (2.2, lg, "glow_green")):
        lw.on(q).plate([(math.cos(math.pi * i / 4) * .15, y + math.sin(math.pi * i / 4) * .15) for i in range(8)], .0, .05, k)
        lw.box(0, y + .2, .4, .05, .16, "petrol_d", .07)
    for z in (-4.35,):                                                   # a second pair on the post of the barrier for the camera
        b(lg, (.34, .2, .12), (2.58, 1.17, .5), "glow_green", 0)
        b(lr, (.34, .2, .12), (2.22, 1.17, .5), "glow_red", 0)
    # bench with a forgotten umbrella, tubs with flowers
    b(r, (1.9, .1, .5), (-4.9, .5, 2.4), "wood wood_l wood_l", 0, rot_y=90)
    b(r, (1.9, .44, .08), (-4.67, .74, 2.4), "wood_l", 0, rot_y=90)
    for z in (1.6, 3.2):
        bx(r, (.5, .5, .1), (-4.85, .25, z), "white")
    s(r, (-5.0, .56, 2.0), (-5.1, .62, 2.9), .09, "coral")
    for x, z in ((-5.5, .75), (5.5, .9)):
        rev(r, [(0, .26), (.42, .36), (.44, .28)], (x, .02, z), "coral_d coral", 8, lambda k, i: i % 2)
    flowers(r, [(-5.5, .75, .36), (5.5, .9, .36)], 8, .4)
    col(r, "Bench", (.6, .9, 1.9), (-4.8, .45, 2.4))
    point(r, "Point_Exit", (4.8, 0, -1.9))
    NOTES["Place_BorderHouse"] = ("Gate lane along x at z -4..0.2 (4.2 m wide), open at both ends (-x: from the village, +x: out). House: door south x -2.5 (1.6 m), office x -3.4..1.5, bedroom x 1.6..4.6, z 1.1..4.1, door between them z 3.3. Anim_Arm at (2.4, .92, .1): local x rotation +80 degrees (the end at -z "
                                  "goes up) opens it. Light_Green and Light_Red switch.")


# ================================================================ the yard of confiscated things

@building("Place_ImpoundShed", (12, 5, 9), 2500)
def impoundshed(r):
    """All fireworks of ten New Years, taken away at the border and kept in a tin hut under the sign that forbids smoking."""
    fl, s0, s1 = group(r, "Floor"), group(r, "State_0"), group(r, "State_1")
    g = random.Random(31)
    X, R, HY = 5.6, 4.15, 4.35
    flat(fl, tiles(-6, 6, -4.5, 4.5, 6, 4, lambda i, j: g.choice(("concrete", "concrete_d", "concrete_w"))))
    n = 9
    arc = lambda i, dr=0.0: (-math.cos(math.pi * i / n) * (R + dr), .3 + math.sin(math.pi * i / n) * (HY - .3 + dr))
    # ---- whole: corrugated half barrel, two end walls
    for e in (-1, 1):
        b(r, (11.4, .34, .5), (0, .17, e * 4.15), "concrete_d concrete concrete_l", 0)
    NX = 8
    G = [[(-X - .15 + (2 * X + .3) * i / NX, arc(j)[1], arc(j)[0]) for j in range(n + 1)] for i in range(NX + 1)]
    pal = {}
    shell(s0, G, lambda i, j: .12 if 0 < j < n else .01, "steel steel_l rust petrol_l rust_d", lambda p, i, j: 4 if p != "top" else pal.setdefault((i, j), 2 if g.random() < .16 else (i % 2)))
    for i in range(0, NX + 1, 2):
        x = G[i][0][0]
        for j in range(n):
            a, d = arc(j, .04), arc(j + 1, .04)
            s(s0, (x, a[1], a[0]), (x, d[1], d[0]), .14, "steel_d", .1)
    # painted rocket and stars on the side the camera sees
    on = lambda x, j, o=.05: (x, arc(j, o)[1], arc(j, o)[0])
    skin(s0, [([on(-1.6, 1.4), on(1.0, 1.4), on(1.0, 2.1), on(-1.6, 2.1)], "red", (0, 1, -1)), ([on(1.0, 1.2), on(2.1, 1.75), on(1.0, 2.3)], "hazard", (0, 1, -1)),
              ([on(-1.6, 1.4), on(-2.3, 1.05), on(-1.3, 1.4)], "hazard", (0, 1, -1)), ([on(-1.6, 2.1), on(-2.3, 2.45), on(-1.3, 2.1)], "hazard", (0, 1, -1))])
    skin(s0, [([on(x, j - .2, .075), on(x + .16, j, .075), on(x, j + .2, .075), on(x - .16, j, .075)], k, (0, 1, -1)) for x, j, k in ((3.2, 1.3, "white"), (3.9, 2.0, "hazard"), (3.0, 2.4, "coral"), (-3.4, 1.5, "white"), (-3.9, 2.3, "coral"), (4.5, 1.2, "coral"), (-4.6, 1.8, "hazard"))])
    for e in (-1, 1):                                                    # end walls: the west one has the doors
        w = Wall(s0, (-X, R), (-X, -R)) if e < 0 else Wall(s0, (X, -R), (X, R))
        w.slab(.16, [([(-a, y) for a, y in [arc(j, -.03) for j in range(n + 1)]] + [(-R + .03, .02), (R - .03, .02)], 0, 0, 0)], "petrol")
        w.many([(rc(-3.4 + i * .85, 1.2, .07, 2.2), "petrol_d") for i in range(9) if abs(-3.4 + i * .85) > 1.6 or e > 0], .094)
        if e < 0:
            for q in (-1, 1):
                w.box(q * .74, 1.3, 1.44, 2.5, .12, "wood_d wood wood", .1)
                w.bar(q * .1, .3, q * 1.36, 2.3, .14, "wood_d", .19, .06)
                w.box(q * .74, 2.35, 1.4, .14, .08, "iron", .17)
            w.box(0, 1.3, .7, .12, .1, "iron", .2)
            w.box(0, 1.12, .26, .3, .12, "brass", .22)
            w.box(0, 3.1, 2.9, .74, .1, "hazard", .13)
            w.text("NO FIRE", 0, 2.86, .29, "black", .19, .26, 1.5)
            w.disc(-2.2, 1.7, .4, .11, "white", 10)
            w.disc(-2.2, 1.7, .4, .122, "red", 10, .3)
            w.poly([(-2.46, 1.5), (-2.4, 1.44), (-1.94, 1.9), (-2.0, 1.96)], .134, "red")
    c(s0, .2, .7, (3.2, 4.5, 0), "steel_d", 7)
    c(s0, .3, .12, (3.2, 4.85, 0), "rust", 7)
    # rockets that did not fit in, bundled beside the door
    for i in range(6):
        x, z = -5.85 + .12 * (i % 2), 2.35 + .22 * i
        s(s0, (x, .02, z), (x + .14, 1.2, z), .06, "wood_l")
        c(s0, .09, .5, (x + .1, 1.0, z), ("red", "sky", "hazard", "coral", "mint", "white")[i], 6)
        c(s0, .1, .2, (x + .1, 1.33, z), "hazard" if i % 2 else "red", 6, r2=.0)
    # ---- blown up: torn ribs like a flower, scorched floor, coloured soot
    for x, k in ((-5.5, 4), (-2.8, 3), (.1, 2), (2.98, 3), (5.42, 5)):
        for e in (-1, 1):
            pts = [arc(j) for j in range(k + 1)]
            out = 1 + .18 * (k < 5)
            for j, (a, d) in enumerate(zip(pts, pts[1:])):
                s(s1, (x, a[1], e * -a[0] * (1 + .05 * j * out)), (x, d[1], e * -d[0] * (1 + .05 * (j + 1) * out)), .13 + .016 * (j % 2), "rust_d")
    for x0, x1, e, k, kk in ((-5.6, -3.4, -1, 2, "steel"), (-3.0, -.4, 1, 3, "steel_d"), (.4, 2.6, -1, 1, "rust"), (3.2, 5.6, 1, 3, "steel"), (3.3, 5.5, -1, 2, "rust")):
        for j in range(k):
            a, d = arc(j, .09), arc(j + 1, .09)
            qa, qd = 1 + .06 * j, 1 + .06 * (j + 1)
            t = .0 if j < k - 1 else .5
            P = [(x0, a[1], e * -a[0] * qa), (x1, a[1], e * -a[0] * qa), (x1 - t, d[1], e * -d[0] * qd), (x0 + t * 1.4, d[1] - t * .3, e * -d[0] * qd)]
            hexbox(s1, P, [(x, y + .05, z + e * .05) for x, y, z in P], kk)
    for i, (R_, k, y) in enumerate(((3.6, "char", .034), (2.3, "black", .046))):
        flat(s1, [(blot(.3, 0, R_, i + 5, 12, .85), k)], y)
    for i in range(15):
        t, q = g.uniform(0, 6.28), g.uniform(1.6, 4.0)
        flat(s1, [(blot(.3 + math.cos(t) * q * 1.3, math.sin(t) * q * .95, g.uniform(.16, .4), i, 6), g.choice(("coral", "sky", "hazard", "blossom_d", "mint", "poppy")))], .058 + .011 * (i % 3))
    rubble(s1, 1.5, .4, 3.0, 3, 7, ("wood_d", "char", "leather", "rust_d"), (.25, .55))
    for x, z, ry, k in ((-2.4, 1.6, 30, "red"), (3.1, -1.8, -20, "sky"), (-3.8, -2.2, 70, "hazard")):       # split crates with tubes
        b(s1, (1.0, .5, .7), (x, .25, z), "wood_d wood char", 0, rot_y=ry)
        for i in range(3):
            c(s1, .1, .7, (x - .25 + i * .25, .6, z), k if i % 2 else "white", 6, rot=(g.uniform(-30, 30), 0, g.uniform(-30, 30)))
    for y0 in (0,):
        w = Wall(s1, (X, -R), (X, R))
        w.slab(.16, [([(-3.9, .02), (3.9, .02), (3.6, 1.7), (2.6, 1.2), (1.8, 2.2), (.6, 1.4), (-.6, 1.9), (-1.7, .9), (-2.6, 1.5), (-3.6, 1.2)], 1, 0, 0)], "petrol_d char")
    col(r, "Shed_0", (11.4, 4, 8.6), (0, 2, 0))
    for e in (-1, 1):
        col(r, "Shed_1", (11.4, 1.6, .5), (0, .8, e * 4.15))
    col(r, "Shed_1", (.4, 1.6, 7.8), (X, .8, 0))
    NOTES["Place_ImpoundShed"] = ("State_0: the closed tin hut (doors west, not walkable), collision COL_Shed_0. State_1: blown open, one walks in from the west, collision COL_Shed_1. "
                                  "Switch the COL_ boxes together with the states. Free floor in State_1 between the debris, middle (0.3, 0).")


# ================================================================ the plaza and its stage

def sector(R0, R1, a0, a1, k=1):
    """Ring segment as a polygon, k chords."""
    A = [a0 + (a1 - a0) * i / k for i in range(k + 1)]
    P = [(math.sin(a) * R1, math.cos(a) * R1) for a in A]
    return P + ([(math.sin(a) * R0, math.cos(a) * R0) for a in A[::-1]] if R0 > .01 else [(0, 0)])


@building("Place_Plaza", (44, .05, 44), 2500)
def plaza(r):
    """A rosette of petals for the first dance. Completely flat. Dark slate, so fire and warnings stand out on it."""
    fl = group(r, "Floor")
    g = random.Random(48)
    P, N = [], 48
    T = 2 * math.pi / N
    for q, (R0, R1, ks, off) in enumerate(((21.0, 22.0, ("steel", "steel_l"), 0), (19.6, 21.0, ("blossom_d", "steel", "blossom_d", "petrol_l"), 0), (16.6, 19.6, ("roof", "petrol", "roof", "petrol_l"), 0),
                                           (13.4, 16.6, ("petrol", "roof", "roof", "petrol_l"), 0), (12.6, 13.4, ("mint", "mint_d"), 0))):
        P += [(sector(R0, R1, i * T, (i + 1) * T), ks[(i + q) % len(ks)] if q in (0, 1, 4) else g.choice(ks)) for i in range(N)]
    M, TM = 24, 2 * math.pi / 24
    for R0, R1, ks in ((9.6, 12.6, ("roof", "petrol", "roof")), (6.4, 9.6, ("petrol", "roof_d", "roof")), (3.0, 6.4, ("roof", "petrol"))):
        P += [(sector(R0, R1, i * TM, (i + 1) * TM, 2), g.choice(ks)) for i in range(M)]
    P.append(([(math.sin(i * T) * 3.0, math.cos(i * T) * 3.0) for i in range(N)], "petrol_d"))
    flat(fl, P)
    # twelve big petals and twelve small ones between them, a zero in the heart
    F = []
    for i in range(12):
        for R0, R1, w, k, a in ((3.6, 12.2, 1.15, ("sky", "sky_d"), i * math.pi / 6), (13.7, 19.2, .8, ("mint_d", "petrol_l"), (i + .5) * math.pi / 6)):
            u, v = Vector((math.sin(a), math.cos(a))), Vector((math.cos(a), -math.sin(a)))
            m_ = R0 + (R1 - R0) * .62
            e_ = R0 + (R1 - R0) * .9
            F += [([tuple(u * R0), tuple(u * m_ + v * w), tuple(u * e_ + v * w * .55), tuple(u * R1)], k[0]), ([tuple(u * R0), tuple(u * R1), tuple(u * e_ - v * w * .55), tuple(u * m_ - v * w)], k[1])]
    flat(fl, F, .032)
    circ = lambda R, n=24, sq=1.0: [(math.sin(2 * math.pi * i / n) * R * sq, math.cos(2 * math.pi * i / n) * R) for i in range(n)]
    ringp = lambda a, d, sq: [([circ(a, 20, sq)[i], circ(d, 20, sq)[i], circ(d, 20, sq)[(i + 1) % 20], circ(a, 20, sq)[(i + 1) % 20]], "white") for i in range(20)]
    flat(fl, ringp(1.35, 2.15, .72) + [(sector(2.72, 2.88, i * TM, (i + 1) * TM), "hazard") for i in range(M)], .032)
    # brass studs, petals that the wind brought
    flat(fl, [([(math.sin(a) * 15 + x, math.cos(a) * 15 + z) for x, z in ((0, .16), (.16, 0), (0, -.16), (-.16, 0))], "brass") for a in [i * math.pi / 6 for i in range(12)]], .032)
    S = []
    for i in range(110):
        a, R = g.uniform(0, 6.28), 21.6 * g.random() ** .45
        x, z, t, w = math.sin(a) * R, math.cos(a) * R, g.uniform(0, 6.28), g.uniform(.09, .17)
        S.append(([(x + math.cos(t) * w, z + math.sin(t) * w), (x + math.cos(t + 1.6) * w * .6, z + math.sin(t + 1.6) * w * .6), (x - math.cos(t) * w, z - math.sin(t) * w), (x + math.cos(t - 1.6) * w * .6, z + math.sin(t - 1.6) * w * .6)],
                  g.choice(("blossom_l", "blossom_d", "blossom"))))
    flat(fl, S, .046)
    NOTES["Place_Plaza"] = "Radius 22, all paving at 0.02, inlays 0.032, petals 0.046: no edge anywhere, no collision."


@building("Place_Bandstand", (10, 6, 8), 2500)
def bandstand(r):
    """A shell for a brass band. The banner has been ironed again."""
    g = random.Random(10)
    H = .5
    P = [(-4.9, .2), (-4.5, -1.9), (-3.0, -3.1), (3.0, -3.1), (4.5, -1.9), (4.9, .2), (4.5, 2.6), (3.0, 3.95), (-3.0, 3.95), (-4.5, 2.6)]
    extr(r, [(x * .985, z * .985) for x, z in P], 0, H - .06, "blossom_l white", lambda i: i % 2)
    extr(r, P, H - .1, H, "coral")
    out = lambda x: next(((za + (zb - za) * (x - xa) / (xb - xa)) for (xa, za), (xb, zb) in zip(P, P[1:]) if xa <= x <= xb and xb > xa), 0)
    n = 18
    B = []
    for i in range(n):
        x0, x1 = -4.7 + 9.4 * i / n, -4.7 + 9.4 * (i + 1) / n
        f = lambda x: max(-2.98, -1.85 - (4.5 - abs(x)) * .8 if abs(x) < 4.5 else .1 - (4.8 - abs(x)) * 5)
        B.append(([(x0, f(x0)), (x1, f(x1)), (x1, 2.2), (x0, 2.2)], ("wood_l", "wood", "wood_l", "canvas")[g.randrange(4)]))
    flat(r, B, H + .014)
    # steps over the whole middle
    for i in range(2):
        b(r, (3.4 - .05 * i, H * (i + 1) / 3, .42), (0, H * (i + 1) / 6, -3.7 + .4 * i), "concrete_l white white", 0)
        col(r, "Step", (3.4, H * (i + 1) / 3, .4), (0, H * (i + 1) / 6, -3.7 + .4 * i))
    # ---- the shell: petals that open to the front
    K, L = 8, 4
    cz = 1.2
    R = lambda i, j: (math.cos(math.pi * i / K) * -(4.45 - .0 * j) * math.cos(j / L * 1.12), H + .02 + math.sin(math.pi * i / K) ** .9 * 4.7 * (1 - .1 * j / L) * (math.cos(j / L * 1.12) * .72 + .28), cz - 1.9 + math.sin(j / L * 1.3) * 4.35)
    Gd = [[R(i, j) for j in range(L + 1)] for i in range(K + 1)]
    shell(r, Gd, lambda i, j: .1 if 0 < i < K else .02, "coral white blossom_l blossom", lambda p, i, j: (3 if i % 2 else 2) if p == "low" else (1 if p == "rim" or i % 2 else 0))
    for i in range(K):                                                   # scalloped front edge
        a, d = Vector(Gd[i][0]), Vector(Gd[i + 1][0])
        s(r, tuple(a), tuple(d), .22, "white", .26)
    ball(r, (0, 5.42, cz - 1.9), .3, "brass", 8)
    ball(r, (0, 5.8, cz - 1.9), .16, "brass", 6)
    # closing wall behind the petals, a painted sun
    w = Wall(r, (-2.2, 3.2), (2.2, 3.2))
    w.plate([(-2.1, H), (2.1, H), (1.9, 1.9), (1.1, 2.7), (-1.1, 2.7), (-1.9, 1.9)], -.08, .08, "sky")
    w.many([([(math.cos(math.pi * i / 7) * R_, H + .06 + math.sin(math.pi * i / 7) * R_) for R_, i in ((.8, i), (1.7, i), (1.7, i + 1), (.8, i + 1))], "hazard" if i % 2 else "white") for i in range(7)], .094)
    w.poly([(math.cos(math.pi * i / 7) * .8, H + .06 + math.sin(math.pi * i / 7) * .8) for i in range(8)], .094, "coral")
    # the banner between two poles
    for e in (-1, 1):
        s(r, (e * 4.6, .02, -2.5), (e * 4.6, 4.7, -2.5), .13, "white")
        ball(r, (e * 4.6, 4.76, -2.5), .14, "brass", 6)
    f = Wall(r, (-4.6, -2.5), (4.6, -2.5))
    f.plate([(-4.58, 4.55), (-2.2, 4.4), (0, 4.34), (2.2, 4.4), (4.58, 4.55), (4.58, 3.7), (2.2, 3.52), (0, 3.45), (-2.2, 3.52), (-4.58, 3.7)], -.03, .03, "white")
    f.text("WELCOME", 0, 3.6, .42, "coral", .044, .28, 1.75)
    for e in (-1, 1):
        f.poly([(e * 3.7 + math.cos(2 * math.pi * i / 10) * (.26 if i % 2 else .12), 4.05 + math.sin(2 * math.pi * i / 10) * (.26 if i % 2 else .12)) for i in range(10)], .044, "blossom_d")
    # music stands with sheets, bunting along the edge
    for x, z in ((-1.7, -.6), (0, -.2), (1.7, -.6)):
        s(r, (x, H, z), (x, 1.45, z), .06, "iron")
        bx(r, (.5, .05, .5), (x, H + .03, z), "iron")
        bx(r, (.62, .42, .05), (x, 1.6, z), "iron", rot=(-22, 0, 0))
        bx(r, (.48, .32, .03), (x, 1.62, z + .035), "paper", rot=(-22, 0, 0))
    fr = Wall(r, (-3.0, -3.1), (3.0, -3.1))
    for e in (-1, 1):
        fr.many([([(e * 2.4 + k * .3 - .13, .4), (e * 2.4 + k * .3 + .13, .4), (e * 2.4 + k * .3, .1)], ("hazard", "sky", "poppy")[k + 1]) for k in (-1, 0, 1)], .02)
    col(r, "Stage", (9.4, H, 6.0), (0, H / 2, .2))
    col(r, "Back", (6.4, 3, .5), (0, 2, 3.1))
    for e in (-1, 1):
        col(r, "Side", (.5, 2.6, 3.4), (e * 4.3, 1.8, 1.0))
    NOTES["Place_Bandstand"] = "Front -z, steps in the middle. Stage floor at 0.5. The shell is open towards -z: turn the front towards the plaza (from the south east or south of it, the shell hides what is north)."


# ================================================================ by the river

def pile(r, x, z, h, rad=.13, top="white"):
    c(r, rad, h, (x, h / 2, z), "wood_d", 7)
    c(r, rad + .03, .12, (x, h - .02, z), top, 7)


def coil(r, x, y, z, R=.24, key="canvas"):
    for i in range(2):
        hoop(r, R - .02 * i, .05, (x, y + .05 + .06 * i, z), key, 9, 4)


@building("Place_Pier", (8, 1.4, 3), 1500)
def pier(r):
    """Somebody fished here with the line in the other country."""
    g = random.Random(8)
    for i in range(20):
        x = -3.8 + i * .4
        y = .1 + .012 * (i % 2)
        w = 2.5 if i < 13 else 2.96
        b(r, (.37, .1, w + g.uniform(-.06, .0)), (x, y, 0), ("wood", "wood_l", "wood_d", "canvas_d")[g.randrange(4)], 0)
    for z in (-1.0, 1.0):
        bx(r, (7.8, .06, .2), (0, .035, z), "wood_d")
    for x, z in ((-2.6, -1.35), (-2.6, 1.35), (.6, -1.35), (.6, 1.35)):
        pile(r, x, z, 1.0)
    for z in (-1.36, 1.36):
        pile(r, 3.75, z, 1.38, .13, "hazard")
    for z in (1.35,):
        for x0, x1 in ((-2.6, .6), (.6, 3.75)):
            P = sag((x0, .86, z), (x1, .86, z), .16, 4)
            tube(r, P, .035, "canvas", 4)
    # stool, bucket with two fish, rod on a fork, a thermos
    c(r, .24, .07, (2.6, .52, -.2), "coral", 8)
    for i in range(3):
        a = i * 2.1
        s(r, (2.6 + math.cos(a) * .22, .14, -.2 + math.sin(a) * .22), (2.6 + math.cos(a) * .08, .5, -.2 + math.sin(a) * .08), .05, "wood_d")
    rev(r, [(0, .15), (.32, .2), (.33, .17), (.2, .16), (.2, 0)], (2.0, .14, .4), "petrol_l steel_l sky", 8, lambda k, i: 2 if k > 2 else (1 if k == 1 else 0))
    for e in (-1, 1):
        prism(r, [(-.12, 0), (0, .06), (.14, 0), (.2, .07), (.2, -.07), (.14, 0), (0, -.06)][:3] + [(.0, -.06)], .02, (2.0 + e * .05, .42, .4 + e * .03), "steel_l", rot=(70 * e, 20, 0))
    s(r, (3.3, .14, -.6), (3.3, .74, -.6), .05, "wood_d")
    s(r, (2.75, .2, -.52), (3.98, 1.36, -.7), .05, "wood_l")
    c(r, .07, .3, (2.3, .3, -.75), "mint_d", 7)
    c(r, .05, .08, (2.3, .48, -.75), "white", 7)
    coil(r, -1.4, .11, .8)
    col(r, "Deck", (7.9, .15, 2.7), (0, .075, 0))
    for x, z in ((-2.6, -1.35), (-2.6, 1.35), (.6, -1.35), (.6, 1.35), (3.75, -1.36), (3.75, 1.36)):
        col(r, "Pile", (.3, 1.2, .3), (x, .6, z))
    NOTES["Place_Pier"] = "Runs along x, land end at -x, deck at 0.15."


@building("Place_Raft", (3, 1.6, 3.4), 1300)
def raft(r):
    """Four barrels, a door and nine planks. It has carried everything except people with papers."""
    g = random.Random(14)
    for i in range(9):
        z = -1.42 + i * .355
        b(r, (2.94 - .1 * (i % 3), .1, .33), (0, .13 + .012 * (i % 2), z), ("wood", "wood_l", "wood_d", "canvas_d")[g.randrange(4)], 0)
    b(r, (1.0, .04, 2.0), (-.55, .2, -.3), "mint_d mint mint", 0, rot_y=4)        # somebody's front door
    for z in (-.82, .1):
        bx(r, (.7, .03, .66), (-.55 + z * .07, .225, z - .02), "mint_d", rot_y=4)
    c(r, .05, .08, (-.18, .25, -.4), "brass", 6)
    for x in (-1.1, 1.1):
        for z in (-1.02, 1.02):
            c(r, .17, 1.0, (x, .1, z), "petrol" if x * z > 0 else "coral_d", 8, "z")
    for x in (-1.1, 1.1):                                               # cross beams with rope lashings
        b(r, (.16, .1, 3.36), (x, .23, 0), "wood_d", 0)
        for z in (-1.3, .0, 1.3):
            bx(r, (.22, .13, .12), (x, .235, z), "canvas")
    # frame at the north side with the two rollers the rope runs through (rope at y 1.1, z 1.55)
    for x in (-1.1, 1.1):
        b(r, (.13, 1.2, .13), (x, .78, 1.55), "wood_d wood wood_l", 0)
        s(r, (x, .24, .85), (x, .95, 1.5), .08, "wood_d")
    b(r, (2.5, .1, .15), (0, 1.42, 1.55), "wood_d wood wood_l", 0)
    for x in (-.86, .86):
        p = pivot(r, "Anim_Roller_" + ("W" if x < 0 else "E"), (x, 1.0, 1.4))
        rev(p, [(-.06, .13), (-.03, .07), (.03, .07), (.06, .13)], (0, 0, 0), "hazard steel_d hazard", 9, lambda k, i: 1 if k == 1 else 0, axis="z")
        axle(c(r, .03, .3, (x, 1.0, 1.46), "iron", 5, "z"))
        axle(bx(r, (.1, .5, .05), (x, 1.2, 1.56), "steel_d"))
    s(r, (1.1, 1.3, 1.55), (1.1, 1.56, 1.55), .05, "wood_d")
    c(r, .06, .05, (1.1, 1.57, 1.55), "brass", 6)
    coil(r, .8, .2, -1.05)
    b(r, (.5, .34, .4), (.55, .36, .9), "leather", 0, rot_y=14)
    col(r, "Deck", (3, .2, 3.3), (0, .1, 0))
    col(r, "Frame", (2.4, 1.5, .2), (0, .75, 1.55))
    NOTES["Place_Raft"] = "Deck at 0.2. Crosses along x. The rope runs along x through the rollers at y 1.09, z 1.4 (Place_RaftRope in the same z, 58, matches it). Anim_Roller_W/E turn around z."


@building("Place_RaftRope", (24, 1.45, .74), 500)
def raftrope(r):
    """The rope across the river for the raft: put it at x 58 and the z of the raft."""
    Z = 1.4 - 1.4
    for e in (-1, 1):
        x = e * 11.6
        c(r, .17, 1.45, (x, .72, Z), "wood_d wood_l", 8, tone=lambda f: 1 if f.normal.y > .5 else 0)
        c(r, .2, .12, (x, 1.09, Z), "steel", 8)
        s(r, (x + e * .3, .05, Z), (x, 1.0, Z), .11, "wood_d")
        b(r, (.62, .1, .74), (x, .05, Z), "concrete", 0)
        for q in range(2):
            c(r, .21, .06, (x, .5 + q * .12, Z), "hazard", 8)
        col(r, "Post", (.5, 1.4, .5), (x, .7, Z))
    P = [(-11.5, 1.09, Z)] + [(-11.5 + 23 * i / 6, 1.09 - .06 * math.sin(math.pi * i / 6), Z) for i in range(1, 6)] + [(11.5, 1.09, Z)]
    tube(r, P, .035, "canvas", 4)
    for i, k in enumerate(("poppy", "white", "hazard")):
        x = -6.2 + i * 6.2
        skin(r, [([(x - .16, 1.06, Z + .01 * d), (x + .16, 1.06, Z + .01 * d), (x, .74, Z + .01 * d)], k, (0, 0, d)) for d in (-1, 1)])
    NOTES["Place_RaftRope"] = "Extra model. Origin = the rope itself: z of the raft + 1.4. Posts at x +-11.6 (world 46.4 and 69.6)."


@building("Place_BoatHouse", (7, 5, 6), 2500)
def boathouse(r):
    """The ferryman's hut, painted the colour of the water on a good day. Closed, with a note: back at once."""
    top = group(r, "Roof")
    hx, hz, H = 2.9, 2.2, 2.5
    zc = .5
    b(r, (6.9, .16, 5.9), (0, .08, 0), "wood_d wood wood", 0)
    flat(r, [(rect(-3.42 + i * .57, -2.88 + i * .57, -2.92, 2.92), ("wood_l", "wood", "canvas_d")[(i * 7) % 3]) for i in range(12)], .174)
    b(r, (2 * hx, H, 2 * hz), (0, .1 + H / 2, zc), "sky_d sky sky", 0)
    F = sides(r, hx, hz, (0, zc))
    for i, w in enumerate(F):
        k = round(w.L / .42)
        w.many([(rc(-w.L / 2 + w.L * (j + .5) / k, 1.35, .05, 2.3), "sky_d") for j in range(k)], .012)
        for e in (-1, 1):
            w.box(e * (w.L / 2 - .06), .1 + H / 2, .18, H, .1, "white", .03)
    f, wl = F[0], F[1]
    for e in (-1, 1):                                                   # double doors with a cross, wide enough for a boat
        f.box(-.9 + e * .68, 1.2, 1.32, 2.06, .1, "white", .04)
        f.quad(-.9 + e * .68, 1.2, 1.1, 1.84, .104, "mint")
        f.bar(-.9 + e * .16, .32, -.9 + e * 1.2, 2.08, .12, "white", .12, .05)
    f.box(-.9, 1.2, .34, .3, .03, "paper", .12)
    sash(f, 1.75, 1.15, 2.05, 1.0, "white", "glass")
    flowerbox(f, 1.75, .9, 1.2, 2, .16, "white")
    sash(wl, 0, 1.15, 2.05, 1.3, "white", "glass")
    flowerbox(wl, 0, .9, 1.5, 6, .16, "white")
    wl.disc(-1.45, 1.6, .34, .05, "white", 12, .18)                          # life belt
    wl.many([([(-1.45 + math.cos(a + d) * R_, 1.6 + math.sin(a + d) * R_) for R_, d in ((.18, -.3), (.345, -.3), (.345, .3), (.18, .3))], "coral") for a in (0, 1.57, 3.14, 4.71)], .064)
    # boat oars and a hanging lamp
    for i in range(2):
        s(r, (2.5 + i * .2, .17, -1.86 - .1 * i), (2.62 + i * .2, 2.3, -1.78), .06, "wood_l")
        bx(r, (.2, .6, .05), (2.62 + i * .2, 2.4, -1.78 - .02 * i), "coral")
    # roof: ridge along x, white shingles with a blue edge, a weather fish
    ey, ry = 2.55, 4.3
    for sg in (-1, 1):
        A, B_ = ((-3.45, ey, zc - 2.85), (3.45, ey, zc - 2.85)) if sg < 0 else ((3.45, ey, zc + 2.45), (-3.45, ey, zc + 2.45))
        slope(top, A, B_, (B_[0], ry, zc - .2), (A[0], ry, zc - .2), 6, 8, ("white", "cream", "white", "concrete_l"), 4 + sg, .06, "concrete_w", .12)
        for x in (-3.45, 3.45):
            s(top, (x, A[1] - .02, A[2]), (x, ry, zc - .2), .12, "petrol_l", .26)
        s(top, (-3.4, ey - .02, A[2]), (3.4, ey - .02, A[2]), .12, "petrol_l", .18)
    s(top, (-3.5, ry + .03, zc - .2), (3.5, ry + .03, zc - .2), .18, "petrol_l", .16)
    for w in (F[1].on(top), F[3].on(top)):
        q = 1 if w.n.x < 0 else -1
        w.plate([(-hz - .1, H + .0), (hz + .1, H + .0), (.2 * q, ry - .1)], -.1, .02, "sky")
        w.disc(.2 * q, 3.3, .26, .04, "white", 10)
        w.disc(.2 * q, 3.3, .18, .052, "blue_d", 10)
    s(top, (2.6, ry, zc - .2), (2.6, 4.86, zc - .2), .05, "iron")
    v = Wall(top, (2.1, zc - .2), (3.1, zc - .2))
    v.plate([(-.36, 4.78), (0, 4.66), (.24, 4.76), (.42, 4.66), (.42, 5.0), (.24, 4.88), (0, 4.98), (-.36, 4.84)], -.025, .025, "coral")
    col(r, "Deck", (6.9, .17, 5.9), (0, .085, 0))
    col(r, "House", (2 * hx, 3, 2 * hz), (0, 1.5, zc))
    NOTES["Place_BoatHouse"] = "Closed hut on a deck of planks (0.17 high), porch 1.2 m deep in the south."


@building("Place_RiverBoat", (3, 2.75, 8), 2500)
def riverboat(r):
    """The last ferry. Lampions, a striped sun roof, and room for one more. Bow at +z, water line at 0."""
    lit = group(r, "Light_Lampions")
    top = group(r, "Roof")
    # hull as rings from the stern to the bow, open on top
    S = [(-3.9, 1.05, .78), (-3.0, 1.32, .72), (-1.0, 1.42, .68), (1.0, 1.38, .72), (2.4, 1.05, .84), (3.4, .52, .98), (3.95, .06, 1.12)]
    V, F, T = [], [], []
    for z, w, h in S:
        V += [(-w * .74, -.1, z), (-w * .92, h * .55, z), (-w, h, z), (-w + .14 * min(1, w), h, z), (-w * .7, .3, z), (w * .7, .3, z), (w - .14 * min(1, w), h, z), (w, h, z), (w * .92, h * .55, z), (w * .74, -.1, z)]
    n = 10
    tn = [0, 1, 2, 3, 4, 3, 2, 1, 0]
    for k in range(len(S) - 1):
        for i in range(n - 1):
            F.append([k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i])
            T.append(tn[i])
    F += [list(range(n)), list(range((len(S) - 1) * n, len(S) * n))]
    T += [1, 1]
    F.append([k * n for k in range(len(S))] + [k * n + 9 for k in range(len(S) - 1, -1, -1)])      # closed bottom, below the water
    T.append(0)
    mesh(r, V, F, "petrol white coral wood_l wood", T)
    # stem post, benches, engine box, wheel
    s(r, (0, .0, 3.86), (0, 1.3, 3.97), .12, "wood_d", .16)
    for z in (-1.9, -.5, .9):
        b(r, (2.3, .08, .46), (0, .62, z), "wood_d wood_l wood_l", 0)
        for e in (-1, 1):
            bx(r, (.08, .34, .36), (e * .7, .44, z), "wood_d")
            b(r, (.6, .1, .42), (e * .55, .7, z), "coral" if (z > 0) == (e > 0) else "mint", 0)
    b(r, (.9, .56, .8), (0, .56, -3.1), "petrol_d petrol white", 0)
    s(r, (0, .8, -2.75), (0, 1.25, -2.62), .07, "steel_d")
    hoop(r, .24, .035, (0, 1.28, -2.58), "wood_l", 9, 4, "z")
    for q in range(3):
        a = q * math.pi / 3
        s(r, (math.cos(a) * .24, 1.28 + math.sin(a) * .24, -2.58), (-math.cos(a) * .24, 1.28 - math.sin(a) * .24, -2.58), .04, "wood_l")
    # sun roof on four posts, striped
    for x in (-1.12, 1.12):
        for z in (-2.2, 1.4):
            s(r, (x, .3, z), (x, 2.42, z), .07, "white")
    K = 8
    G = [[(x, y, -2.7 + 4.6 * j / K) for j in range(K + 1)] for x, y in ((-1.45, 2.34), (-.75, 2.62), (0, 2.72), (.75, 2.62), (1.45, 2.34))]
    shell(top, G, lambda i, j: .05, "coral white", lambda p, i, j: j % 2)
    for e in (-1, 1):
        skin(top, [([(e * 1.452, 2.33, -2.7 + 4.6 * j / K), (e * 1.452, 2.33, -2.7 + 4.6 * (j + 1) / K), (e * 1.452, 2.12, -2.7 + 4.6 * (j + .5) / K)], "white" if j % 2 else "coral", (e, 0, 0)) for j in range(K)])
        for i, z in enumerate((-1.6, -.4, .8)):
            c(lit, .1, .2, (e * 1.12, 2.16, z), ("glow_amber", "glow_window", "glow_white")[i], 6)
            axle(bx(top, (.03, .3, .03), (e * 1.12, 2.35, z), "iron"))
    # fenders, name, flag at the stern
    for z in (-2.2, -.2, 1.6):
        for e in (-1, 1):
            c(r, .1, .4, (e * 1.43, .36, z), "rubber", 6)
            s(r, (e * 1.4, .5, z), (e * 1.34, .74, z), .03, "canvas")
    s(r, (0, .74, -3.82), (0, 1.9, -3.95), .06, "wood_d")
    skin(r, [([(0 + d * .012, 1.86, -3.93), (d * .012, 1.4, -3.88), (.42 + d * .012, 1.36, -3.6), (.42 + d * .012, 1.8, -3.66)], "blossom", (d, 0, -d)) for d in (-1, 1)])
    coil(r, 0, .3, 2.2, .26)
    b(r, (.5, .36, .34), (-.4, .47, 1.75), "leather", 0, rot_y=20)
    col(r, "Hull", (2.7, .8, 7.4), (0, .4, 0))
    NOTES["Place_RiverBoat"] = "Bow +z, everything below the water line (y 0) is cut off. Lies along the bank: x 52 for the exit at (47.5, 72)."


# ================================================================ in the strip

@building("Place_Kennels", (14, 3, 7), 2500)
def kennels(r):
    """Five dogs lived here. The doors stand open, and one bowl is still filled."""
    fl = group(r, "Floor")
    g = random.Random(5)
    flat(fl, tiles(-7, 7, -3.5, 3.5, 7, 3, lambda i, j: g.choice(("concrete", "concrete_d", "concrete_w", "concrete"))))
    flat(fl, [(blot(-4.6, -2.3, .8, 1), "soil"), (blot(1.2, -2.6, 1.0, 2), "grass_d"), (blot(5.8, -.6, .7, 3), "soil"), (blot(4.0, 2.0, .5, 4), "straw"), (blot(-1.4, 1.9, .6, 5), "straw")], .034)
    # back building: five boxes in a row with a lean-to roof
    for i in range(6):
        x = -6.6 + i * 2.64
        b(r, (.16, 1.7, 2.0), (x, .85, 2.3), "concrete_d concrete concrete_l", 0)
        P = [(1.3, 1.68), (3.3, 1.68), (3.3, 2.1)]
        prism(r, P, .068, (x, 0, 0), "concrete")
    b(r, (13.6, 2.1, .16), (0, 1.05, 3.3), "concrete_d concrete concrete_l", 0)
    for i in range(5):
        x = -5.28 + i * 2.64
        w = Wall(r, (x - 1.24, 1.42), (x + 1.24, 1.42))
        w.slab(.12, [([(-1.24, .02), (-.42, .02), (-.42, .9), (0, 1.12), (.42, .9), (.42, .02), (1.24, .02), (1.24, 1.66), (-1.24, 1.66)], 0, 0, 0)], ("petrol_l", "mint_d", "petrol_l", "olive", "petrol_l")[i])
        w.box(.0, 1.38, .8, .24, .06, "white", .08)
        w.text(("OTTO", "BELLA", "HUGO", "WANDA", "KARL")[i], 0, 1.3, .1, "black", .124, .26, 1.45)
        if i != 3:
            flat(r, [(blot(x + .2, 2.4, .7, i + 9), "straw")], .05)
        # corrugated roof, one sheet has slipped
        q = bev.grp("sheet", r, (x, 1.905 if i == 3 else 1.93, 2.24), rot=(-11.5, 6 if i == 3 else 0, 0))
        for k in range(4):
            bx(q, (.69, .06 + .03 * (k % 2), 2.6 - .03 * (k % 2)), (-.99 + k * .66, .015 * (k % 2), -.3 if i == 3 else 0), ("steel", "steel_l", "rust", "steel")[(k + i) % 4])
    # runs of wire mesh in front, their doors stand open
    zf = -1.9
    post = lambda x, z, h=1.9: bx(r, (.09, h, .09), (x, h / 2, z), "steel_d")

    def wire(p, q, h=1.8):
        a, e = Vector((p[0], 0, p[1])), Vector((q[0], 0, q[1]))
        L = (e - a).length
        for y in (.12, h):
            s(r, tuple(a + Vector((0, y, 0))), tuple(e + Vector((0, y, 0))), .05, "steel_d")
        m_ = max(2, round(L / .6))
        for k in range(m_):
            u, v = a.lerp(e, k / m_), a.lerp(e, (k + 1) / m_)
            for q_, (y0, y1) in enumerate(((.12, h), (h, .12))):
                o = Vector((-(e - a).z, 0, (e - a).x)) / L * (.022 * q_ - .011 + .006 * (k % 2))
                s(r, (u.x + o.x, y0, u.z + o.z), (v.x + o.x, y1, v.z + o.z), .025 - .003 * (k % 2), "steel_l")
    for i in range(6):
        x = -6.6 + i * 2.64
        post(x, zf)
        if i not in (2,):
            wire((x, 1.3), (x, zf))
    for i in range(5):
        x0 = -6.6 + i * 2.64
        post(x0 + 1.5, zf)
        if i != 4:
            wire((x0 + 1.5, zf), (x0 + 2.64, zf))
        a = (70, 100, 84, 118, 64)[i]
        t = math.radians(a)
        wire((x0 + .06, zf), (x0 + .06 + math.cos(t) * 1.36, zf - math.sin(t) * 1.36), 1.7)
    s(r, (6.75, .02, 2.9), (6.75, 2.9, 2.9), .1, "steel_d")                 # lamp over the yard
    b(r, (.5, .1, .4), (6.6, 2.94, 2.75), "petrol_d petrol petrol", 0)
    b(group(r, "Light_Lamp"), (.3, .08, .26), (6.56, 2.86, 2.75), "glow_white", 0)
    # bowls, the one in front has a name; a ball, a chewed boot, a lead on the hook
    rev(r, [(0, .3), (.2, .24), (.21, .18), (.1, .16), (.1, 0)], (-4.3, .03, -2.85), "coral white sky", 10, lambda k, i: 2 if k > 2 else (1 if k == 1 else 0))
    Wall(r, (-4.6, -3.13), (-4.0, -3.13)).box(0, .13, .44, .15, .05, "white", 0)
    Wall(r, (-4.6, -3.155), (-4.0, -3.155)).text("OTTO", 0, .08, .068, "black", .014, .28, 1.45)
    for i, (x, z) in enumerate(((-1.6, .2), (1.2, .6), (3.6, .1), (6.0, .4))):
        rev(r, [(0, .22), (.12, .17), (.13, .12), (.05, .1), (.05, 0)], (x, .03, z), ("steel", "petrol_l", "steel", "olive")[i], 7)
    ball(r, (.4, .16, -2.6), .14, "poppy", 6)
    b(r, (.14, .12, .36), (2.9, .09, -2.7), "leather", 0, rot_y=30)
    b(r, (.14, .26, .14), (2.82, .2, -2.84), "leather", 0, rot_y=30)
    for x, z, q in ((-6.7, -3.2, .26), (6.5, -3.0, .34), (6.6, 1.0, .22), (-2.9, -3.2, .2)):
        flowers(r, [(x, z, q)], int(x * 3 + 40), 0, ("poppy", "poppy", "white"))
    wallcol(r, "z", 3.3, -6.7, 6.7, 2.0, (), .2, "Back")
    for i in range(6):
        x = -6.6 + i * 2.64
        col(r, "Side", (.16, 1.8, 2.0), (x, .9, 2.3))
        if i != 2:
            col(r, "Wire", (.1, 1.8, 3.2), (x, .9, -.3))
    for i in range(5):
        x = -5.28 + i * 2.64
        for e in (-1, 1):
            col(r, "Front", (.82, 1.7, .14), (x + e * .83, .85, 1.42))
        if i != 4:
            col(r, "Wire", (1.14, 1.8, .1), (x + .75, .9, zf))
    NOTES["Place_Kennels"] = "Five runs, each open at the front (1.5 m), run 2 and 3 joined. The boxes behind are for loot, not for walking (door 0.84 m)."


@building("Place_CableMast", (2, 6, 2), 1200, spins=(("Anim_Wheel", "z"),))
def cablemast(r):
    """Three pit props, a bicycle wheel and a mountain rescue cable: built in one night, works in one direction."""
    for i in range(3):
        a = 2 * math.pi * i / 3 - math.pi / 6
        p0, p1 = (math.cos(a) * .84, .02, math.sin(a) * .84), (math.cos(a) * .1, 5.0, math.sin(a) * .1)
        log(r, p0, p1, .11, "wood wood_l", 7, .08)
        b(r, (.3, .12, .3), (p0[0], .06, p0[2]), "steel_d", 0, rot_y=-math.degrees(a))
    pt = lambda i, y: tuple(Vector((math.cos(2 * math.pi * i / 3 - math.pi / 6), 0, math.sin(2 * math.pi * i / 3 - math.pi / 6))) * (.84 - .74 * y / 5.0) + Vector((0, y, 0)))
    for y in (1.5, 3.2):
        for i in range(3):
            s(r, pt(i, y), pt(i + 1, y + (.5 if y < 2 else 0)), .1, "wood_d", .14)
    for y in (4.7, 4.86):
        c(r, .24, .09, (0, y, 0), "canvas", 8)
    b(r, (.46, .14, .7), (0, 5.06, 0), "steel_d steel steel_l", 0)
    for e in (-1, 1):
        b(r, (.24, .76, .06), (0, 5.44, e * .22), "steel_d", 0)
    p = pivot(r, "Anim_Wheel", (0, 5.62, 0))
    hoop(p, .27, .035, (0, 0, 0), "hazard", 12, 4, "z")
    for q in range(3):
        a = q * math.pi / 3
        s(p, (math.cos(a) * .25, math.sin(a) * .25, 0), (-math.cos(a) * .25, -math.sin(a) * .25, 0), .03, "steel_l")
    axle(c(r, .045, .56, (0, 5.62, 0), "iron", 6, "z"))
    # hand grip that waits on its hook, a ribbon, a storm lamp
    s(r, (-.7, 2.3, -.6), (-.7, 2.3, -.1), .06, "wood_l")
    s(r, (-.7, 2.3, -.35), (-.4, 2.66, -.22), .04, "canvas")
    s(r, (.12, 5.1, -.34), (.14, 4.3, -.46), .1, "poppy", .03)
    lit = group(r, "Light_Lamp")
    s(r, (0, 4.72, -.1), (0, 4.72, -.62), .05, "iron")
    c(r, .1, .06, (0, 4.67, -.6), "iron", 6)
    c(lit, .075, .2, (0, 4.56, -.6), "glow_amber", 6)
    c(r, .1, .05, (0, 4.45, -.6), "iron", 6)
    for e in (-1, 1):
        s(r, (e * .085, 4.45, -.6), (e * .085, 4.67, -.6), .025, "iron")
    bd = Wall(r, (-.6, -.42), (.6, -.42))
    bd.box(0, 1.7, 1.2, .56, .08, "white", 0)
    bd.text("OVER", 0, 1.54, .19, "coral", .054, .28, 1.45)
    coil(r, .1, .02, .1, .26)
    b(r, (1.96, .05, 1.96), (0, .025, 0), "wood_d wood wood", 0)
    point(r, "Point_Cable", (0, 5.88, 0))
    col(r, "Mast", (1.2, 5, 1.2), (0, 2.5, .1))
    NOTES["Place_CableMast"] = "The cable leaves from Point_Cable (0, 5.88, 0) along x; the wheel turns around z. Stands in the arrival spot as well: put the player 1.5 m beside it."
