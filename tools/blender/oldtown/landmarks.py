"""Old Tungelheim: the landmarks (package P2, design section 5) and the shared helpers of tunnel.py.

The game camera looks from (-x, -z) and 50 degrees down: fronts and signs are on the -z and -x sides, walls on these sides are low
or belong to Deco_Roof above CUT. Floors are mosaics in one plane at 2 cm, paint lies at least 1 cm above.
A wall is a Wall(r, p0, p1): p0 is its left and p1 its right end for somebody who stands outside. a runs from the middle to the
right (south wall: a = x, west wall: a = -z, east wall: a = z, north wall: a = -x), y is up, o is out of the wall.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

from oldtown.kit import *  # noqa: F401,F403
from oldtown.kit import _owner, _tree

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


def bull(r, at, k=1.0, yaw=0.0, key="bronze_d bronze brass", horn="brass_l", hoof="bronze_d", eye="black", raised=True, sash=None, n=8, ring_=True, name="bull"):
    """The bull of the town, head to +z of the turned group, 1.9 k high at the hump and 3.2 k long. Hooves stand at y = 0."""
    p = bev.grp(name, r, at, rot_y=yaw)
    K = lambda *q: tuple(v * k for v in q)
    sh = key.split()

    def body(secs, keys=key):
        R = [[(math.cos(2 * math.pi * (i + .5) / n) * rx * k, (y + math.sin(2 * math.pi * (i + .5) / n) * ry) * k, z * k) for i in range(n)] for z, y, rx, ry in secs]
        return stack(p, R, keys, (lambda q, i: 1 if q < 0 or q >= len(secs) - 1 else (0 if i in (4, 5, 6, 7) and i in (5, 6) else (2 if i in (1, 2) else 1))) if len(sh) == 3 else None)
    body([(-1.26, 1.2, .16, .2), (-1.12, 1.16, .38, .42), (-.62, 1.1, .42, .44), (0, 1.1, .46, .5), (.48, 1.24, .54, .62), (.86, 1.28, .48, .58), (1.14, 1.2, .32, .42)])
    body([(1.04, 1.22, .28, .36), (1.34, 1.12, .29, .3), (1.6, .95, .2, .22), (1.84, .8, .17, .15)])
    hip = [((e * .3, 1.02, -.86), (e * .33, .62, -.78), (e * .32, .42, -1.02), (e * .32, .08, -.96)) for e in (-1, 1)]
    fore = [((-.32, 1.0, .7), (-.34, .5, .74), (-.33, .08, .7)),
            ((.32, 1.0, .74), (.35, .66, 1.12), (.34, .36, .96)) if raised else ((.32, 1.0, .7), (.34, .5, .74), (.33, .08, .7))]
    for pts in hip:
        ttube(p, [K(*q) for q in pts], [.27 * k, .17 * k, .1 * k, .09 * k], sh[len(sh) // 2], 6)
        c(p, .13 * k, .14 * k, K(pts[-1][0], .07, pts[-1][2]), hoof, 6)
    for i, pts in enumerate(fore):
        ttube(p, [K(*q) for q in pts], [.24 * k, .12 * k, .09 * k], sh[len(sh) // 2], 6)
        x, y, z = pts[-1]
        c(p, .13 * k, .14 * k, K(x, y - .02 if y > .1 else .07, z), hoof, 6)
    for e in (-1, 1):
        ttube(p, [K(e * .18, 1.34, 1.3), K(e * .5, 1.42, 1.34), K(e * .66, 1.62, 1.5), K(e * .6, 1.86, 1.64)], [.11 * k, .1 * k, .065 * k, 0], horn, 6)
        ttube(p, [K(e * .22, 1.2, 1.24), K(e * .46, 1.18, 1.16), K(e * .58, 1.1, 1.14)], [.05 * k, .09 * k, .01 * k], sh[0], 4)
        c(p, .045 * k, .05 * k, K(e * .235, 1.13, 1.47), eye, 6, "x")
    ttube(p, [K(0, 1.34, -1.2), K(0, 1.62, -1.5), K(.14, 1.4, -1.74), K(.24, 1.02, -1.66)], [.07 * k, .05 * k, .04 * k, .03 * k], sh[len(sh) // 2], 5)
    ball(p, K(.25, .94, -1.65), .1 * k, sh[0], 5)
    if ring_:
        hoop(p, .11 * k, .022 * k, K(0, .69, 1.83), horn, 7, 3, "z")
    if sash:
        R = [[(math.cos(2 * math.pi * (i + .5) / n) * rx * k, (y + math.sin(2 * math.pi * (i + .5) / n) * ry) * k, z * k) for i in range(n)]
             for z, y, rx, ry in ((-.28, 1.1, .485, .51), (.12, 1.14, .52, .565))]
        stack(p, R, sash)
    return p


def bullhead(sd, a, y, k, key, o, t=.05):
    """The coat of arms: a bull's head from the front."""
    P = [(0, -1), (.28, -.86), (.36, -.4), (.5, .1), (.78, .2), (1.02, .56), (1.0, 1.0), (.8, .66), (.42, .5), (0, .56)]
    P = P + [(-x, q) for x, q in P[-2:0:-1]]
    P = [(a + x * k, y + q * k) for x, q in P]
    return sd.plate(P, o, o + t, key) if t else sd.poly(P, o, key)      # t = 0: painted


def shield(sd, a, y, k, o=.0, field="red_d", rim="brass", beast="brass_l"):
    P = [(0, -1.25), (.62, -.8), (.95, -.1), (.95, 1.05), (-.95, 1.05), (-.95, -.1), (-.62, -.8)]
    sd.plate([(a + x * k * 1.12, y + q * k * 1.1) for x, q in P], o, o + .07, rim)
    sd.poly([(a + x * k, y + q * k) for x, q in P], o + .085, field)
    bullhead(sd, a, y - .05 * k, k * .66, beast, o + .08, .05)


def ivy(r, top, sd, spots, seed, cut=CUT):
    """Wild vine on a wall, red where the sun gets at it: (a, y, radius)."""
    g = random.Random(seed)
    for i, (a, y, q) in enumerate(spots):
        k = "ivy_d ivy ivy" if g.random() < .5 else ("ivy_d leaf_d leaf" if g.random() < .6 else "ivy_d ivy leaf_d")
        x, y, z = sd.at(a, y, .02)
        o = bev.blob("p", (q, q * 1.05, q * .42) if abs(sd.n.z) > .5 else (q * .42, q * 1.05, q), (x, y, z), ms(k), r if y < cut - q * .4 or top is None else top, seed=seed * 31 + i, subdiv=1, jit=.2)
        _from(o)


def leaves(r, spots, seed, y=.045, keys=("leaf", "leaf_d", "leaf_l"), size=.13):
    """Autumn leaves that lie flat: (x, z, radius, count)."""
    g, F = random.Random(seed), []
    for x, z, R, n in spots:
        for _ in range(n):
            a, q, e, w = g.uniform(0, 6.28), R * math.sqrt(g.random()), g.uniform(0, 6.28), size * g.uniform(.7, 1.2)
            cx, cz = x + math.cos(a) * q, z + math.sin(a) * q
            F.append(([(cx + math.cos(e + t) * w * k, y, cz + math.sin(e + t) * w * k) for t, k in ((0, 1), (1.5, .55), (3.14, .9), (4.7, .55))], g.choice(keys), (0, 1, 0)))
    skin(r, F)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | set(vars(Wall)) | {
    "body", "tone", "<listcomp>", "<genexpr>", "<lambda>"}


def sides(r, hx, hz, at=(0, 0)):
    """The four walls of a block: south, west, north, east."""
    x, z = at
    return [Wall(r, (x - hx, z - hz), (x + hx, z - hz)), Wall(r, (x - hx, z + hz), (x - hx, z - hz)),
            Wall(r, (x + hx, z + hz), (x - hx, z + hz)), Wall(r, (x + hx, z - hz), (x + hx, z + hz))]


def quoins(r, hx, hz, y0, y1, n, key="stone stone_l stone_l", at=(0, 0), t=.09, big=.78, small=.48):
    """Corner stones, long and short in turn."""
    h = (y1 - y0) / n
    for e in (-1, 1):
        for q in (-1, 1):
            for i in range(n):
                w, d = (big, small) if (i + (e == q)) % 2 else (small, big)
                bx(r, (w + t, h - .05, d + t), (at[0] + e * (hx + t - (w + t) / 2), y0 + h * (i + .5), at[1] + q * (hz + t - (d + t) / 2)), key)


# ================================================================ the clock tower

@building("Town_ClockTower", (8, 26, 8), 9000)
def tower(r):
    """The clock still goes, nobody knows who winds it. Its great bell lies next door in the council hall."""
    top, fl, lit, win = group(r, "Deco_Roof"), group(r, "Floor"), group(r, "Light_Face"), group(r, "Light_Window")
    g = random.Random(4)
    # ---- the foot
    O, H0 = 3.5, 5.2
    stack(r, [rct(O, O, 0), rct(O, O, CUT)], "stone")
    stack(top, [rct(O, O, CUT), rct(O, O, H0)], "stone")
    HOLE = (-1.5, 1.5, 0, 3.2)
    flat(fl, [(rect(-1.9, 1.9, -3.94, -3.5), "stone_d")])
    F = sides(r, O, O)
    for i, w in enumerate(F):
        up = w.on(top)
        holes = [HOLE] if i == 0 else []
        for a0, a1 in _gaps(-O - .22, O + .22, [(-1.86, 1.86)] if i == 0 else []):
            if i < 2 or True:
                w.box((a0 + a1) / 2, .3, a1 - a0 - (0 if i % 2 == 0 else .92), .6, .44, "stone_d stone_d stone", bevel=.05)
        w.stones(-O + .8, O - .8, .62, CUT - .02, i + 1, .012, [(-1.9, 1.9, 0, 4)] if i == 0 else [], .5)
        up.stones(-O + .8, O - .8, CUT + .06, 4.75, i + 11, .012, [(-2.0, 2.0, 0, 4.6)] if i == 0 else [(-1.0, 1.0, 1.6, 4.6)], .42)
        if i:
            archwin(up, 0, 2.2, 3.3, 1.1, glow=None, bars=(1, 2))
    quoins(r, O, O, .6, CUT - .02, 2, "stone_d stone stone_l", big=.95, small=.62, t=.1)
    quoins(top, O, O, CUT + .02, 4.86, 7, "stone_d stone stone_l", big=.95, small=.62, t=.1)
    # portal
    f, ft = F[0], F[0].on(top)
    for e in (-1, 1):
        f.box(e * 1.68, CUT / 2, .36, CUT, .44, "stone stone_l stone_l", .1, .04)
        ft.box(e * 1.68, (CUT + 3.3) / 2, .36, 3.3 - CUT - .03, .44, "stone stone_l stone_l", .1, .04)
        ft.box(e * 1.68, 3.36, .5, .2, .56, "brass_l", .1)
    for e in (-1, 1):                                                   # the oak door behind the hour vault, long shut
        for y0, y1, w in ((.03, CUT, f), (CUT + .02, 3.24, ft)):
            w.box(e * .76, (y0 + y1) / 2, 1.44, y1 - y0, .16, "timber", .02)
        for y, w in ((.7, f), (2.5, ft)):
            w.box(e * .76, y, 1.4, .16, .1, "iron", .1)
        ft.quad(e * .76, 1.96, .8, .7, .114, "timber_l")
        f.quad(e * .76, 1.08, .8, .4, .114, "timber_l")
    ft.box(0, 3.58, 4.0, .3, .5, "stone stone_l stone_l", .1, .05)
    ft.plate([(-1.9, 3.72), (1.9, 3.72), (0, 4.62)], .0, .3, "stone_l")
    ft.plate([(-1.35, 3.84), (1.35, 3.84), (0, 4.42)], .28, .33, "red_d")
    bullhead(ft, 0, 4.03, .17, "brass_l", .32)
    for e in (-1, 1):                                                   # lanterns beside the door
        ft.box(e * 2.45, 3.1, .1, .5, .34, "iron", .14)
        ft.box(e * 2.45, 2.76, .26, .44, .26, "iron", .32)
        win_ = Wall(win, (-O, -O), (O, -O))
        win_.box(e * 2.45, 2.76, .3, .3, .3, "glow_amber", .32)
        ft.box(e * 2.45, 3.02, .36, .08, .36, "brass", .32)
    # ---- first cornice
    for y, h, w, k in ((5.12, .22, 7.5, "stone_d stone stone_l"), (5.36, .3, 7.86, "stone stone_l stone_l")):
        b(top, (w, h, w), (0, y, 0), k, .05)
    courses(top, {"n": 3, "f": lambda t, o: rct(3.86 - .92 * t + o, 3.86 - .92 * t + o, 5.48 + .86 * t, 9, 9)}, "tile_d tile tile tile_l", 7, lip=.06)
    # ---- the shaft, mustard plaster between corner stones
    S0, S1, Y0, Y1 = 2.9, 2.9, 5.6, 13.6
    stack(top, [rct(S0, S0, Y0), rct(S1, S1, Y1)], "mustard")
    quoins(top, 2.88, 2.88, 6.1, 13.3, 9, big=.85, small=.5, t=.12)
    Sh = sides(top, 2.9, 2.9)
    for i, w in enumerate(Sh):
        w.box(0, 9.45, 4.2, .2, .2, "stone stone_l stone_l", .02)
        for j, y in enumerate((6.95, 10.4)):
            on_ = (i, j) in ((0, 1), (1, 0), (1, 1), (0, 0), (2, 1))
            archwin(w, 0, y, y + 1.5, 1.15, glow=win if on_ else None, bars=(1, 2), out=.18)
        # weathered plaster: bare stones and washed-out patches
        for q in range(3):
            a, y = g.uniform(-1.7, 1.7), g.uniform(6.4, 12.6)
            if abs(a) < 1.05:
                a = math.copysign(1.35, a)
            n = 7
            w.poly([(a + math.cos(2 * math.pi * k / n) * g.uniform(.24, .42), y + math.sin(2 * math.pi * k / n) * g.uniform(.3, .62)) for k in range(n)], .068, "mustard_d")
    # festival banners left and right of the lower window, on the two sides the town sees
    for w, ks in ((Sh[0], ("red", "red_d")), (Sh[1], ("dove", "dove_d"))):
        for e in (-1, 1):
            a = e * 1.5
            w.bar(a - .44, 12.95, a + .44, 12.95, .08, "brass", .3)
            for q in (-.3, .3):
                w.on(top).box(a + q, 12.95, .06, .06, .36, "brass", .15)
            w.plate([(a - .36, 12.94), (a + .36, 12.94), (a + .36, 9.95), (a, 9.6), (a - .36, 9.95)], .27, .33, ks[0])
            w.quad(a, 12.4, .72, .14, .345, "cream")
            w.quad(a, 10.35, .72, .14, .345, "cream")
            bullhead(w, a, 11.3, .27, "cream", .345, 0)
    # ---- the clock storey steps out on corbels
    for i, w in enumerate(sides(top, 2.86, 2.86)):
        for k in range(6):
            a = -2.0 + k * .8
            w.plate([(a - .14, 13.05), (a + .14, 13.05), (a + .14, 13.7), (a - .14, 13.7)], -.05, .36, "stone_l")
    b(top, (7.0, .4, 7.0), (0, 13.82, 0), "stone_d stone stone_l", .06)
    C0 = 3.3
    stack(top, [rct(C0, C0, 14.0), rct(C0, C0, 19.3)], "cream")
    CY, R = 16.62, 2.28
    for e in (-1, 1):
        for q in (-1, 1):
            b(top, (.82, 5.0, .82), (e * 3.1, 16.55, q * 3.1), "stone stone_l stone_l", .07)
            b(top, (1.0, .26, 1.0), (e * 3.1, 14.2, q * 3.1), "stone_d stone stone_l", .04)
            b(top, (1.0, .26, 1.0), (e * 3.1, 18.82, q * 3.1), "brass brass brass_l", .04)
    dial = sides(top, C0, C0)
    for i, w in enumerate(dial):
        n = 22
        P = lambda rad, k=n, st=math.pi / n: [(math.cos(st + 2 * math.pi * j / k) * rad, CY + math.sin(st + 2 * math.pi * j / k) * rad) for j in range(k)]
        w.quad(0, CY, 5.1, 5.0, .02, "verdigris")
        for e in (-1, 1):                                               # spandrels
            for q in (-1, 1):
                a, y = e * 2.12, CY + q * 2.08
                w.poly([(a + e * .3, y + q * .3), (a + e * .3, y - q * .62), (a - e * .02, y - q * .02), (a - e * .62, y + q * .3)], .034, "brass_l")
        w.band(P(R), P(R + .26), -.02, .2, "brass", True)
        w.band(P(R + .235), P(R + .4), -.02, .12, "stone_l", True)
        w.poly(P(R + .02), .036, "cream_d")
        w.on(lit).poly(P(R - .02), .05, "glow_clock")
        w.disc(0, CY, 1.62, .064, "bronze", n, 1.56, math.pi / n)
        w.disc(0, CY, 2.2, .064, "bronze", n, 2.12, math.pi / n)
        marks = []
        for h in range(12):
            t = 2 * math.pi * h / 12
            u, v = Vector((math.sin(t), math.cos(t))), Vector((math.cos(t), -math.sin(t)))
            for off in ((-.11, 0, .11) if h % 3 == 0 else (0,)):
                hw = .035 if h % 3 == 0 else .055
                q = [u * 1.68 + v * (off - hw), u * 2.06 + v * (off * 1.15 - hw), u * 2.06 + v * (off * 1.15 + hw), u * 1.68 + v * (off + hw)]
                marks.append(([(p.x, CY + p.y) for p in q], "black"))
        for h in range(8):
            t = 2 * math.pi * h / 8
            u, v = Vector((math.sin(t), math.cos(t))), Vector((math.cos(t), -math.sin(t)))
            marks.append(([(p.x, CY + p.y) for p in (u * .3, u * .62 + v * .1, u * .98, u * .62 - v * .1)], "mustard" if h % 2 else "brass"))
        w.many(marks, .077)
        axle(w.plate([(math.cos(q) * .07, CY + math.sin(q) * .07) for q in (0, 1.57, 3.14, 4.71)], .0, .235, "bronze"))
        # the hands: pivot in the middle of the face, both point at twelve
        tag = ("", "_W", "_N", "_E")[i]
        for name, o, outline in (("Anim_HandHour", .125, [(-.09, -.4), (.09, -.4), (.06, .8), (.2, .98), (0, 1.5), (-.2, .98), (-.06, .8)]),
                                 ("Anim_HandMinute", .215, [(-.07, -.62), (.07, -.62), (.05, 1.5), (.12, 1.62), (0, 2.08), (-.12, 1.62), (-.05, 1.5)])):
            p = bev.grp(name + tag, r, w.at(0, CY, o))
            p["pivot"] = True
            h = Wall(p, tuple((w.d * -1).xz), tuple(w.d.xz), (0, 0))
            axle(h.plate(outline, -.02, .02, "black"))
            axle(h.plate([(math.cos(q) * .17, math.sin(q) * .17) for q in [math.pi * 2 * k / 8 for k in range(8)]], -.034 if "Hour" in name else .0, .034 if "Hour" in name else .06, "brass_l"))
    # ---- main cornice, balustrade, finials
    for y, h, w, k in ((19.2, .2, 7.0, "stone_d stone stone_l"), (19.42, .28, 7.7, "stone_d stone_l stone_l"), (19.62, .14, 7.96, "verdigris_d verdigris verdigris")):
        b(top, (w, h, w), (0, y, 0), k, .05)
    for i, w in enumerate(sides(top, 3.45, 3.45)):
        w.box(0, 20.42, 6.5, .14, .24, "stone stone_l stone_l")
        for k in range(6):
            a = -2.5 + k * 1.0
            w.box(a, 20.02, .2, .72, .18, "stone_l")
    for e in (-1, 1):
        for q in (-1, 1):
            b(top, (.62, .96, .62), (e * 3.45, 20.14, q * 3.45), "stone stone_l stone_l", .04)
            rev(top, [(0, .16), (.16, .3), (.42, .32), (.7, .12), (1.06, 0)], (e * 3.45, 20.6, q * 3.45), "brass brass_l", 6, lambda k, i: i % 2)
    b(top, (6.4, .1, 6.4), (0, 19.68, 0), "cobble_d cobble cobble", 0)
    # ---- belfry: the big yoke is empty, only the little hour bell is left
    for e in (-1, 1):
        for q in (-1, 1):
            b(top, (.7, 2.7, .7), (e * 1.85, 20.95, q * 1.85), "stone stone_l stone_l", .06)
    for i, w in enumerate(sides(top, 1.95, 1.95)):
        A = arch(0, 21.2, 21.25, 3.0, 0, 6, .55)
        w.on(top).slab(.34, [([(-1.52, 22.3)] + A[1:-1] + [(1.52, 22.3)], 0, 0, 1)], "cream cream_d")
        w.box(0, 22.36, 4.7, .2, .5, "stone stone_l stone_l", .05)
    bx(top, (3.7, .34, .36), (0, 22.02, 0), "timber")
    for e in (-1, 1):
        s(top, (e * .95, 21.95, 0), (e * .95, 21.2, .02), .12, "iron")
    rope_ = [(-.95, 21.3, 0), (-.95, 20.9, .1), (-.8, 20.5, .16)]
    tube(top, rope_, .05, "cloth_d", 4)
    rev(top, [(0, .5), (.1, .52), (.3, .38), (.62, .3), (.74, .12), (1.1, .08)], (.5, 20.85, 0), "brass_l brass bronze", 9, lambda k, i: i % 3)
    # ---- the green onion
    sq = lambda h, y, k=.0: [(x * (1 - 0) + 0, yy, z) for x, yy, z in _octo(h, y, k)]
    rings = [sq(2.75, 22.42, .1), sq(2.72, 22.58, .1), sq(2.0, 22.92, .25), sq(1.72, 23.25, .4), sq(1.6, 23.6, .5), sq(1.2, 24.0, .58), sq(.62, 24.3, .58), sq(.46, 24.42, .58)]
    stack(top, rings, "verdigris verdigris_d", lambda k, i: 1 if (k + i) % 2 and k > 0 else 0)
    for i in range(8):                                                   # standing seams
        pts = [q[i] for q in rings[1:]]
        for u, v in zip(pts, pts[1:]):
            s(top, u, v, .07, "verdigris_d", .1)
    c(top, .56, .14, (0, 24.45, 0), "brass_l", 8)
    for i in range(6):
        a = math.pi * 2 * i / 6
        bx(top, (.1, .46, .1), (math.cos(a) * .38, 24.72, math.sin(a) * .38), "stone_l")
    c(win, .24, .34, (0, 24.68, 0), "glow_window", 6)
    c(top, .56, .42, (0, 25.13, 0), "verdigris", 8, r2=.1)
    c(top, .035, .8, (0, 25.6, 0), "brass", 5)
    ball(top, (0, 25.42, 0), .11, "brass_l", 6)
    # the bull on the weather vane
    P = [(-.62, .02), (-.5, .02), (-.44, .2), (-.1, .2), (.0, .02), (.12, .02), (.14, .24), (.36, .2), (.5, .28), (.42, .42), (.56, .56), (.34, .5), (.16, .56), (-.5, .48), (-.72, .56), (-.6, .4)]
    v = Wall(top, (-.7, -.7), (.7, .7), (0, 0))
    v.plate([(x * .9, 25.52 + y * .82) for x, y in P], -.03, .03, "brass_l")
    # ivy climbs the shady corner
    ivy(r, top, sides(r, O, O)[1], [(-2.9, .35, .5), (-2.4, .5, .42), (-2.8, 1.05, .46), (-2.2, 1.35, .36), (-2.75, 1.85, .44), (-2.95, 2.5, .4), (-2.4, 2.75, .34), (-2.7, 3.35, .38), (-2.3, 3.8, .28), (-2.85, 4.2, .32)], 5)
    col(r, "Tower", (7.1, 6, 7.1), (0, 3, 0))
    NOTES["Town_ClockTower"] = ("Hands: Anim_HandHour, Anim_HandMinute on the south face, the same with _W, _N, _E on the others. All point at 12 at rotation 0. Clockwise: S -z, W -x, N +z, E +x. "
                                "The foot is solid, its door is painted shut.")


def _octo(h, y, k):
    """Square with cut corners, half size h, k: how much of the side is cut (0.58: regular octagon)."""
    c0 = h * k
    return [(-h + c0, y, -h), (h - c0, y, -h), (h, y, -h + c0), (h, y, h - c0), (h - c0, y, h), (-h + c0, y, h), (-h, y, h - c0), (-h, y, -h + c0)]


# ================================================================ the council hall

def outline(prof, a0, a1):
    """Upper edge of a ruin between a0 and a1. prof: [(a, y)] over the whole wall."""
    def y(a):
        for (p, u), (q, v) in zip(prof, prof[1:]):
            if p <= a <= q:
                return u + (v - u) * (a - p) / max(1e-6, q - p)
        return prof[-1][1] if a > prof[-1][0] else prof[0][1]
    return [(a0, y(a0))] + [p for p in prof if a0 + .02 < p[0] < a1 - .02] + [(a1, y(a1))]


def ruin(sd, t, prof, wins, key, sill=1.5, spring=6.2, w=2.6, n=6):
    """Burnt-out wall with tall round-headed openings at wins, its top broken along prof. Colours: broken edge, outside, inside."""
    A0, A1 = prof[0][0], prof[-1][0]
    P, a = [], A0
    for x in list(wins) + [None]:
        e = A1 if x is None else x - w / 2
        if e > a + .02:
            up = outline(prof, a, e)
            P.append(([(a, 0), (e, 0)] + up[::-1], 0, 1, 2))
        if x is None:
            break
        a = x + w / 2
        P.append(([(x - w / 2, 0), (a, 0), (a, sill), (x - w / 2, sill)], 0, 1, 2))
        head = arch(x, sill, spring, w, 0, n)[1:-1]
        top_ = outline(prof, x - w / 2, a)
        if min(q[1] for q in top_) > spring + w / 2 + .25:
            P.append((head + top_[::-1], 0, 1, 2))
    return sd.slab(t, P, key)


def rubble(r, x, z, R, seed, n=7, keys=("stone", "stone_d", "stone_l", "char"), size=(.25, .6), col_=False):
    g = random.Random(seed)
    for i in range(n):
        a, q, w = g.uniform(0, 6.28), R * math.sqrt(g.random()), g.uniform(*size)
        h = w * g.uniform(.5, .8)
        _from(b(r, (w * g.uniform(1.0, 1.5), h, w), (x + math.cos(a) * q, h * .4, z + math.sin(a) * q), g.choice(keys), .03 if w > .4 else 0,
                rot=(g.uniform(-14, 14), g.uniform(0, 180), g.uniform(-14, 14))))


@building("Town_Hall", (40, 12, 30), 9000)
def hall(r):
    """The council hall burned for two nights. The roof is gone, the portal still stands, and somebody still guards it."""
    fl, win = group(r, "Floor"), group(r, "Light_Window")
    g = random.Random(11)
    X, Z, T = 19.3, 14.3, 1.0
    Xi, Zi = X - T / 2, Z - T / 2                                       # the inner faces
    # ---- the chequered floor
    N, M = 20, 14
    dx, dz = 2 * Xi / N, 2 * Zi / M
    P = []
    for i in range(N):
        for j in range(M):
            x0, z0 = -Xi + i * dx, -Zi + j * dz
            edge = min(i, N - 1 - i, j, M - 1 - j)
            k = "cream_d" if (i + j) % 2 else "dove_d"
            u = g.random()
            if u < (.34 if edge == 0 else .1):
                k = g.choice(("stone_d", "cream")) if k == "cream_d" else g.choice(("char", "cobble_d"))
            P.append((rect(x0, x0 + dx, z0, z0 + dz), k))
    flat(fl, P)
    # the crest of the town in the middle: brass ring, red field, the bull
    cz = 1.0
    circ = lambda R, n=24: [(math.sin(2 * math.pi * k / n) * R, cz + math.cos(2 * math.pi * k / n) * R) for k in range(n)]
    flat(fl, [(circ(4.3), "bronze")], .032)
    flat(fl, [(circ(4.05), "velvet")], .044)
    flat(fl, [([(math.sin(t) * R + q, cz + math.cos(t) * R) for R, q in ((3.9, 0),)] + [(math.sin(t + d) * R, cz + math.cos(t + d) * R) for d, R in ((.1, 3.25), (0, 2.75), (-.1, 3.25))], "brass")
              for t in [2 * math.pi * k / 12 for k in range(12)]], .056)
    flat(fl, [(circ(2.6), "bronze")], .056)
    flat(fl, [(circ(2.4), "red_d")], .068)
    H = [(0, -1), (.28, -.86), (.36, -.4), (.5, .1), (.78, .2), (1.02, .56), (1.0, 1.0), (.8, .66), (.42, .5), (0, .56)]
    H += [(-x, q) for x, q in H[-2:0:-1]]
    flat(fl, [([(x * 1.7, cz + q * 1.7) for x, q in H], "brass_l")], .08)
    # the red runner from the portal, burnt away on its way
    flat(fl, [([(-1.5, -13.7), (1.5, -13.7), (1.5, -5.2), (.9, -4.7), (.4, -5.3), (-.3, -4.5), (-.8, -5.4), (-1.5, -5.0)], "velvet")], .034)
    flat(fl, [([(e * 1.36, -13.7), (e * 1.2, -13.7), (e * 1.2, -5.4), (e * 1.36, -5.3)], "brass") for e in (-1, 1)], .046)
    # soot where the beams burned out
    for x, z, R, sd in ((-14.5, 9.5, 2.2, 1), (15.2, 10.6, 2.4, 2), (13.2, -10.2, 1.7, 3), (-15.6, -8.4, 1.6, 4), (5.6, 11.2, 1.5, 5), (-5.5, -11.4, 1.3, 6)):
        q = random.Random(sd)
        for k, (kk, y) in enumerate((("timber_d", .034), ("char", .046))):
            flat(fl, [([(x + math.cos(2 * math.pi * i / 9) * R * (1 - .36 * k) * q.uniform(.7, 1.1), z + math.sin(2 * math.pi * i / 9) * R * (1 - .36 * k) * q.uniform(.7, 1.1)) for i in range(9)], kk)], y)
    # ---- the two high walls, away from the camera
    KEY = "stone_d salmon cream_d"
    north = Wall(r, (X + T / 2, Z), (-X - T / 2, Z))                    # a = -x
    east = Wall(r, (X, -Z + T / 2), (X, Z - T / 2))                     # a = z
    NW = [-15.6, -10.4, -5.2, 5.2, 10.4, 15.6]
    PN = [(-19.8, 12), (-16.8, 11.8), (-16.1, 10.6), (-13.8, 10.9), (-12.4, 9.8), (-8.4, 10.3), (-7.2, 9.4), (-4.4, 11.0), (-3.2, 11.7), (3.4, 11.7), (4.0, 10.4), (6.6, 9.9),
          (7.4, 8.8), (9.4, 9.1), (11.7, 7.9), (13.0, 8.3), (14.2, 6.0), (15.3, 5.4), (17.0, 5.9), (17.8, 4.4), (19.8, 3.6)]
    ruin(north, T, PN, NW, KEY)
    EW = [-9.6, -4.8, 0, 4.8, 9.6]
    PE = [(-13.8, 3.2), (-12.4, 4.0), (-11.2, 5.2), (-10.2, 4.8), (-8.2, 6.6), (-6.9, 7.8), (-5.2, 7.2), (-3.4, 8.8), (-1.2, 9.5), (1.0, 9.0), (2.4, 10.4), (4.6, 10.0), (6.4, 10.9), (8.8, 10.3), (11.2, 11.4), (13.8, 12)]
    ruin(east, T, PE, EW, KEY)
    inN, inE = Wall(r, (-Xi, Zi), (Xi, Zi)), Wall(r, (Xi, Zi), (Xi, -Zi))      # seen from the hall: a = x, a = -z
    tone = lambda a, p: next((u + (v - u) * (a - q) / (w - q) for (q, u), (w, v) in zip(p, p[1:]) if q <= a <= w), 0)
    for sd, prof, wins, L in ((inN, [(-a, y) for a, y in PN[::-1]], [-a for a in NW[::-1]], Xi), (inE, [(-a, y) for a, y in PE[::-1]], [-a for a in EW[::-1]], Zi)):
        edges = [-L] + [e for w in wins for e in (w - 1.3, w + 1.3)] + [L]
        piers = list(zip(edges[::2], edges[1::2]))
        for a0, a1 in piers:                                            # panelling, half burnt, and the pilasters
            mid, w = (a0 + a1) / 2, a1 - a0
            wide = w > 4
            for q in ((mid - w / 2 + .6, mid + w / 2 - .6) if wide else (mid,)):
                hi = min(min(tone(q + e, prof) for e in (-.4, 0, .4)) - .1, 7.6)
                if abs(q) > L - .7:
                    continue
                sd.box(q, hi / 2, .8, hi, .3, "stone stone_l stone_l", .1, .05)
                sd.box(q, .4, 1.0, .8, .46, "stone_d stone_d stone", .1, .04)
                if hi > 7:
                    sd.box(q, 7.5, 1.06, .4, .5, "stone stone_l brass", .12, .04)
                    sd.box(q, 6.95, .92, .12, .4, "brass", .1)
        # wood panels under and between the windows
        for q in wins:
            k = 3
            for i in range(k):
                if g.random() < .82:
                    a, h = q - .86 + i * .86, g.choice((1.24, 1.24, .9, .62))
                    sd.box(a, .1 + h / 2, .74, h, .1, g.choice(("timber_l", "timber", "timber")), .03)
                    if h > 1:
                        sd.quad(a, .72, .44, .74, .094, "timber_d")
            sd.box(q, 1.5, 3.0, .16, .56, "stone stone_l stone_l", .0)
            top_ = min(tone(q + e, prof) for e in (-1.3, -.6, 0, .6, 1.3))
            full = top_ > 7.75
            if full:
                sd.band(arch(q, 1.58, 6.2, 2.6, 0, 8), arch(q, 1.58, 6.2, 2.6, .26, 8), -.03, .12, "stone_l")
            # what is left of the tracery and the glass
            hh = 6.9 if full else min(tone(q, prof) - .3, 4.4)
            mid = Wall(r, tuple(Vector(sd.at(-1, 0, -.5)).xz), tuple(Vector(sd.at(1, 0, -.5)).xz))
            mid.c = Vector(sd.at(0, 0, -.5))
            if g.random() < .85:
                mid.box(q, (1.5 + hh) / 2, .16, hh - 1.5, .2, "stone_l")
                for y in (3.1, 4.7):
                    if y < hh - .2:
                        mid.box(q, y, 2.7, .12, .16, "stone_l")
                for e in (-1, 1):
                    for y in (1.6, 3.18, 4.78):
                        if y + 1.4 < hh and g.random() < .62:
                            k = g.choice(("glass", "glass_d", "mustard", "velvet", "verdigris"))
                            x0, x1 = q + e * .1, q + e * 1.3
                            shard = [(x0, y), (x1, y), (x1, y + g.uniform(.5, 1.45)), (q + e * .8, y + g.uniform(.3, .9)), (x0, y + g.uniform(.6, 1.45))]
                            mid.plate(shard, -.03, .03, k)
            # soot licks up over the opening
            if full and g.random() < .8:
                yy = 7.62
                h = min(top_ - yy - .15, 1.9)
                if h > .5:
                    sd.poly([(q - 1.05, yy), (q + 1.05, yy), (q + .8, yy + h * .5), (q + .45, yy + h * .45), (q + .15, yy + h), (q - .3, yy + h * .55), (q - .6, yy + h * .8)], .014, "char")
    # bare brick where the plaster fell
    for sd, a, y, w, h in ((inN, 13.0, 9.2, 1.7, 1.5), (inN, -8.0, 7.9, 1.3, .8), (inN, 18.0, 3.0, .7, 1.3), (inE, -7.2, 9.0, 1.4, 1.2), (inE, 2.3, 7.95, 1.3, .9), (inE, 11.9, 2.2, .8, .8)):
        sd.poly([(a - w * .5, y - h * .3), (a - w * .1, y - h * .5), (a + w * .45, y - h * .38), (a + w * .5, y + h * .2), (a + w * .1, y + h * .5), (a - w * .4, y + h * .36)], .014, "tile_d")
        sd.many([(rc(a + (i - 1) * w * .24, y + (j - 1) * h * .22, w * .19, h * .13), "tile") for i in range(3) for j in range(3) if (i + j) % 2 == 0], .026)
    # the crest over the mayor's place
    inN.box(0, 2.5, 4.6, 5.0, .16, "timber timber timber_l", .06, .03)
    inN.many([(rc(a, 1.5, .8, 2.0), "timber_d") for a in (-1.65, 1.65)] + [(rc(a, 3.8, .8, 1.7), "timber_d") for a in (-1.65, 1.65)], .154)
    inN.box(0, 5.12, 5.0, .26, .4, "brass brass brass_l", .1, .03)
    for a in (-2.35, 2.35):
        inN.box(a, 2.5, .24, 5.0, .3, "timber_l", .1)
    shield(inN, 0, 8.4, 1.75, .02)
    for e in (-1, 1):                                                   # crossed festival flags behind it
        inN.bar(e * .9, 6.0, e * 2.7, 10.2, .1, "brass", .05)
        inN.plate([(e * 1.9, 8.3), (e * 2.62, 10.0), (e * 3.05, 9.5), (e * 2.8, 8.7), (e * 2.95, 8.0), (e * 2.4, 7.5)], .03, .07, "red" if e < 0 else "dove")
    # his chair
    inN.box(0, .62, 1.2, .24, .8, "velvet_d velvet_d velvet", .5)
    inN.box(0, .3, 1.3, .5, .84, "timber", .48)
    inN.box(0, 1.6, 1.3, 1.9, .16, "timber_l", .2)
    inN.quad(0, 1.62, .94, 1.4, .294, "velvet")
    inN.plate([(-.65, 2.5), (.65, 2.5), (0, 3.1)], .12, .28, "brass")
    for e in (-1, 1):
        inN.box(e * .58, .95, .16, .14, .8, "timber_l", .5)
        inN.box(e * .58, .8, .12, .3, .12, "timber_l", .8)
    # torn banners
    for sd, a, y, k in ((inN, -13, 6.7, "red"), (inN, 13.0, 6.7, "dove"), (inE, -7.2, 6.7, "red"), (inE, -2.4, 6.7, "mustard")):
        sd.bar(a - .75, y + .06, a + .75, y + .06, .1, "brass", .36)
        for e in (-.55, .55):
            sd.box(a + e, y + .06, .08, .08, .4, "brass", .2)
        sd.plate([(a - .62, y + .05), (a + .62, y + .05), (a + .62, 3.1), (a + .3, 2.4), (a + .12, 3.0), (a - .2, 2.2), (a - .4, 3.2), (a - .62, 2.8)], .32, .37, k)
        bullhead(sd, a, 4.9, .42, "cream", .384, 0)
        sd.many([(rc(a, 6.2, 1.24, .16), "cream")], .384)
    # ---- the low walls towards the camera
    KEY2 = "stone_d salmon cream_d"
    south = Wall(r, (-X - T / 2, -Z), (X + T / 2, -Z))
    west = Wall(r, (-X, Z - T / 2), (-X, -Z + T / 2))                   # a = -z
    for pr in ([(-19.8, 1.7), (-18.6, 1.9), (-17.9, 1.2), (-15.4, .95), (-14.6, 1.35), (-12.4, 1.25), (-11.8, .7), (-9.7, .6), (-9.0, 1.15), (-7.2, 1.3), (-6.0, .95), (-4.7, 1.45), (-4.1, 1.9)],
               [(4.1, 1.8), (5.2, 1.4), (6.4, .9), (8.6, 1.2), (10.1, .75), (12.6, .65), (13.4, 1.2), (15.8, 1.4), (17.3, 1.0), (18.5, 1.6), (19.8, 2.2)]):
        south.slab(T, [([(p[0], 0), (q[0], 0), (q[0], q[1]), (p[0], p[1])], 0, 1, 2) for p, q in zip(pr, pr[1:])], KEY2)
        south.box((pr[0][0] + pr[-1][0]) / 2, .22, pr[-1][0] - pr[0][0] - .2, .44, 1.24, "stone_d stone_d stone", 0, .04)
    pr = [(-13.8, 3.2), (-13.0, 2.7), (-12.2, 1.6), (-9.8, 1.2), (-8.9, 1.5), (-6.4, .8), (-4.2, .6), (-3.4, 1.1), (-.8, 1.3), (.4, .8), (3.2, .7), (4.0, 1.3), (6.7, 1.1), (7.5, .55), (10.2, .7), (11.2, 1.3), (12.6, 1.1), (13.8, 1.7)]
    west.slab(T, [([(p[0], 0), (q[0], 0), (q[0], q[1]), (p[0], p[1])], 0, 1, 2) for p, q in zip(pr, pr[1:])], KEY2)
    west.box(0, .22, 26.3, .44, 1.24, "stone_d stone_d stone", 0, .04)
    for sd, spots in ((south, (-16.4, -11.0, -7.0, 7.4, 12.0, 16.6)), (west, (-10.9, -5.4, .0, 5.4, 10.9))):
        for i, a in enumerate(spots):                                   # what is left of the pilasters, inside and outside
            h = (1.9, 1.3, 2.3, 1.6, 1.1)[i % 5]
            sd.box(a, h / 2, .8, h, 1.32, "stone stone_l stone_l")
    # ---- the portal, 6 m wide
    for e in (-1, 1):
        h = 4.3 if e < 0 else 3.7
        b(r, (1.2, h, 1.4), (e * 3.65, h / 2, -Z), "stone stone_l stone_l", .08)
        b(r, (1.4, .7, 1.5), (e * 3.65, .35, -Z), "stone_d stone_d stone", .05)
        b(r, (1.42, .22, 1.5), (e * 3.65, h - .42, -Z), "brass brass brass_l", .04)
        south.on(r).many([(rc(e * 3.65, 1.0 + i * .62, 1.0, .05), "stone_d") for i in range(1, int(h / .62) - 1)], .715)
        shield(Wall(r, (-20, -Z - .7), (20, -Z - .7)), e * 3.65, 2.35, .4, .0, "red_d" if e < 0 else "dove_d")
        # the first stones of the arch
        A = [(e * 3.05, h), (e * 4.2, h), (e * 3.95, h + .95), (e * 3.4, h + .8), (e * 2.85, h + .55)]
        south.slab(.9, [(A, 0, 1, 1)], "stone_d stone_l")
        # a fire basket on each side
        c(r, .34, .3, (e * 5.35, 1.55, -Z - .05), "iron", 8, r2=.46)
        c(r, .09, 1.3, (e * 5.35, .8, -Z - .05), "iron", 6)
        for k in range(3):
            c(win, .2 - .05 * k, .3, (e * 5.35 + (k - 1) * .1, 1.76 + k * .13, -Z - .05), "glow_amber", 5, r2=.03)
    flat(fl, [(rect(-3.05, 3.05, -14.95, -13.8), "stone_d")])
    # ---- charred roof timbers: stubs on the walls, one trussed beam leans in the corner
    for a in (-12.9, -7.8, 7.8):
        y = 7.95
        inN.box(a, y + .16, .34, .36, 1.7, "char timber_d timber_d", .7)
        s(r, inN.at(a, 6.9 if abs(a) < 0 else 7.72, .4), inN.at(a, y + .1, 1.2), .2, "char")
    for a in (-7.2, -2.4):
        inE.box(a, 8.12, .34, .36, 1.5, "char timber_d timber_d", .6)
    for p0, p1, w in (((18.4, .1, 11.0), (17.2, 7.4, 13.7), .36), ((15.2, .1, 13.1), (18.6, 6.2, 13.6), .32), ((18.45, .1, 6.6), (18.6, 5.4, 9.2), .3), ((-18.4, .1, 13.2), (-14.4, 3.4, 13.7), .3)):
        _from(s(r, p0, p1, w, "char", w * 1.15))
    for x, z, R, sd, n in ((18.3, 12.9, .7, 3, 7), (18.4, -12.6, .7, 4, 6), (-18.4, 12.6, .7, 5, 5), (-18.2, -13.2, .5, 6, 4), (9.0, 13.45, .4, 7, 4), (-9.6, 13.45, .4, 8, 4), (18.45, 1.6, .4, 9, 4), (-18.4, -3.4, .4, 10, 4), (8.8, -13.4, .4, 11, 4), (-9.6, -13.4, .4, 12, 4)):
        rubble(r, x, z, R, sd, n)
    ivy(r, None, Wall(r, (-X - T / 2, Z), (-X - T / 2, -Z)), [(-12.9, .5, .6), (-12.3, 1.1, .5), (-13.2, 1.6, .55), (-13.3, 2.4, .5), (-11.6, .5, .5), (-13.5, 2.9, .36), (7.0, .4, .5), (6.4, .8, .42)], 3)
    ivy(r, None, Wall(r, (-X, -Z - T / 2), (X, -Z - T / 2)), [(-18.9, .5, .6), (-18.3, 1.1, .55), (-17.6, .5, .5), (-19.0, 1.5, .5), (14.6, .5, .55), (15.2, 1.0, .5), (15.9, .45, .45)], 4)
    ivy(r, None, inE, [(-13.0, 9.6, .7), (-12.6, 8.6, .6), (-13.2, 7.7, .6), (-12.9, 6.7, .5), (-12.2, 10.3, .6)], 5)
    leaves(fl, [(-15, -11, 2.4, 16), (16, -9, 2.4, 14), (-16.5, 4, 2, 10), (3, -11, 2, 10), (16, 5, 2, 8)], 5, .092, size=.17)
    # collision: the high walls in full, the low ones just high enough to stop a man
    col(r, "Wall_N", (39.6, 8, T), (0, 4, Z))
    col(r, "Wall_E", (T, 8, 27.6), (X, 4, 0))
    col(r, "Wall_W", (T, 1.4, 27.6), (-X, .7, 0))
    for e in (-1, 1):
        col(r, "Wall_S", (15.7, 1.4, T), (e * 11.95, .7, -Z))
        col(r, "Portal", (1.3, 4, 1.4), (e * 3.65, 2, -Z))
    col(r, "Chair", (4.8, 3, .9), (0, 1.5, 13.4))
    col(r, "Beam", (2.6, 3, 1.3), (17.5, 1.5, 13.1))
    NOTES["Town_Hall"] = ("Floor free inside x +-18, z -13..13 (origin = (0, 59) of the map). Portal of 6 m in the south. COL_Wall_S and COL_Wall_W are 1.4 m high: cover to shoot over. "
                          "Columns (Town_HallColumn) and bell (Town_FallenBell) are separate. Do not mark it as a FadeGroup.")


# ================================================================ a column of the hall

@building("Town_HallColumn", (1.6, 6, 1.6), 2500)
def column(r):
    """State_0 whole, State_1 cracked, State_2 broken off. The base stays."""
    g = random.Random(3)
    b(r, (1.58, .34, 1.58), (0, .17, 0), "stone_d stone_d stone", .05)
    rev(r, [(.3, .74), (.46, .76), (.56, .7), (.62, .62), (.74, .66)], (0, 0, 0), "stone stone_l", 12, lambda k, i: k % 2)
    S = [group(r, f"State_{i}") for i in range(3)]

    def flutes(gr, y0, y1, r0, r1, start, key="stone_d stone_l", jag=0, n=20, caps=True):
        R = []
        for y, R_, jg in ((y0, r0, 0), (y1, r1, jag)):
            q = ring(1, 0, n, start=start)
            R.append([(x * R_ * (1 if i % 2 else .9), y + (g.uniform(-jg, jg) if jg else 0), z * R_ * (1 if i % 2 else .9)) for i, (x, _, z) in enumerate(q)])
        return stack(gr, R, key, lambda k, i: 1 if k < 0 or k > 0 else i % 2)

    def capital(gr, y, turn, tilt=0):
        p = bev.grp("cap", gr, (0, y, 0), rot=(tilt, turn, 0))
        w0 = 1.5 if not turn else 1.36
        rev(p, [(-.06 - turn * .01, .5), (.04, .57 - turn * .006), (.1, .5), (.3, .56), (.5, .7)], (0, 0, 0), "brass stone_l", 12, lambda k, i: 0 if k < 2 else 1)
        b(p, (w0, .24, w0), (0, .6, 0), "stone stone_l stone_l", .05)
        for i in range(8):
            a = 2 * math.pi * (i + turn * .1) / 8
            bx(p, (.2, .3, .1), (math.sin(a) * .6, .28, math.cos(a) * .6), "brass_l", rot=(16, math.degrees(a), 0))
        return p
    flutes(S[0], .7, 5.34, .6, .52, 0)
    capital(S[0], 5.28, 0)
    # cracked: two drums out of line, dark cracks, a bite out of the side
    q = flutes(S[1], .7, 2.3, .59, .565, .06)
    p = bev.grp("up", S[1], (.05, 0, -.04), rot=(1.2, 0, .8))
    flutes(p, 2.33, 5.3, .565, .505, .16)
    rev(p, [(2.2, .5), (2.4, .5)], (0, 0, 0), "char", 10)
    capital(p, 5.235, 3, 0)
    for i, (a, y0) in enumerate(((3.6, 1.0), (4.5, 1.2), (5.5, .9), (3.0, 2.7), (4.2, 2.9), (4.9, 3.6))):
        pts, y = [], y0
        for k in range(4):
            e = a + (k % 2) * g.uniform(.05, .2) - k * .05
            pts.append((math.cos(e) * (.592 - y * .012), y, math.sin(e) * (.592 - y * .012)))
            y += g.uniform(.2, .44)
        for u, v in zip(pts, pts[1:]):
            s(S[1] if y0 < 2 else p, u, v, .06, "char", .035)
    for i in range(7):
        a = 3.2 + i * .42
        w = g.uniform(.14, .26)
        b(S[1], (w * 1.3, w, w), (math.cos(a) * .6, .34 + w * .4, math.sin(a) * .6), g.choice(("stone_l", "stone")), 0, rot=(g.uniform(-20, 20), g.uniform(0, 90), 0))
    # broken: a stump with a sharp edge, one drum rolled against it
    flutes(S[2], .7, 1.45, .578, .572, .13, "stone_d stone_l", .3)
    for i in range(6):
        a, w = i * 1.05 + .3, g.uniform(.2, .34)
        b(S[2], (w * 1.4, w * .8, w), (math.cos(a) * .56, .3 + w * .34, math.sin(a) * .56), g.choice(("stone_l", "stone", "stone_d")), 0, rot=(g.uniform(-25, 25), g.uniform(0, 90), 0))
    for i in range(5):
        a = i * 1.26
        cone(S[2], (math.cos(a) * .3, 1.3, math.sin(a) * .3), .22, g.uniform(.3, .6), "stone_l", 4, (g.uniform(-15, 15), i * 40, 0))
    col(r, "Column", (1.6, 6, 1.6), (0, 3, 0))
    NOTES["Town_HallColumn"] = "Show one of State_0, State_1, State_2 at a time. In State_2 the stump is 1.4 m high: lower COL_Column to that."


# ================================================================ the bell

@building("Town_FallenBell", (3.4, 3, 3.4), 2500)
def bell(r):
    """Four tons of bronze that came through the roof. It stands askew in its own crater and still has its voice."""
    g = random.Random(9)
    p = bev.grp("Anim_Bell", r, (0, 0, 0))
    q = bev.grp("tilt", p, (.05, -.16, 0), rot=(7, 0, -11))
    prof = [(0, 1.42), (.14, 1.46), (.3, 1.36), (.5, 1.2), (.58, 1.22), (.66, 1.14), (1.1, .98), (1.5, .9), (1.58, .93), (1.66, .88), (2.0, .82), (2.2, .68), (2.36, .4)]
    keys = "bronze_d bronze brass brass_l verdigris"

    def tone(k, i):
        if k in (4, 8):
            return 3
        if k in (0, 1):
            return 2 if i % 5 else 4
        run = {2: 5, 3: 7, 8: 6, 9: 10, 13: 8, 14: 5}.get(i, 99)         # green runs down from the crown
        return 4 if k >= run else (1 if i % 6 else 0)
    axle(rev(q, prof, (0, 0, 0), keys, 18, tone))
    # the crown on top, one ear broken off
    axle(rev(q, [(2.3, .3), (2.52, .3), (2.56, .2)], (0, 0, 0), "bronze_d", 8))
    for i in range(5):
        a = 2 * math.pi * i / 6
        axle(tube(q, [(math.cos(a) * .12, 2.5, math.sin(a) * .12), (math.cos(a) * .4, 2.78, math.sin(a) * .4), (math.cos(a) * .52, 2.5, math.sin(a) * .52), (math.cos(a) * .44, 2.24, math.sin(a) * .44)], .07, "bronze", 5))
    axle(c(q, .1, .72, (0, 2.74, 0), "iron", 6))
    # letters and a bull around the waist, a long crack
    for i in range(9):
        a = 2 * math.pi * i / 9 + .2
        w = Wall(q, (math.cos(a + .2) * .99, math.sin(a + .2) * .99), (math.cos(a - .2) * .99, math.sin(a - .2) * .99))
        if i % 3 == 1:
            axle(bullhead(w, 0, 1.3, .22, "brass_l", -.06, .1))
    crack = [(4.05, .06), (4.12, .5), (4.0, .8), (4.16, 1.12), (4.06, 1.44)]
    for (a, y), (e, u) in zip(crack, crack[1:]):
        rd = lambda y_: 1.44 if y_ < .2 else 1.24 - (y_ - .5) * .34
        axle(s(q, (math.cos(a) * rd(y), y, math.sin(a) * rd(y)), (math.cos(e) * rd(u), u, math.sin(e) * rd(u)), .08, "char"))
    # the crater: broken floor tiles pushed up around it, bits of the roof
    for i in range(13):
        a = 2 * math.pi * i / 13 + g.uniform(-.1, .1)
        R, w = 1.38, g.uniform(.4, .58)
        b(r, (w, .1, .5), (math.cos(a) * R, .13, math.sin(a) * R), "cream_d" if i % 2 else "dove_d", 0, rot=(-g.uniform(18, 34), 90 - math.degrees(a), 0))
    rubble(r, 1.2, 1.1, .3, 4, 4, ("stone", "stone_l", "tile"), (.18, .32))
    rubble(r, -1.15, 1.15, .3, 5, 4, ("stone", "tile", "tile_d"), (.18, .32))
    _from(s(r, (1.42, .1, .3), (.95, 1.5, 1.45), .2, "char", .24))
    col(r, "Bell", (2.5, 2.8, 2.5), (0, 1.4, 0))
    col(r, "Bell", (2.5, 2.8, 2.5), (0, 1.4, 0), 45)
    NOTES["Town_FallenBell"] = "Anim_Bell turns around the point where the bell touches the floor: rock it by up to 4 degrees around x and z."


# ================================================================ the town gate

@building("Town_CityGate", (14, 12, 6), 2500)
def gate(r):
    """The old gate in the west. The portcullis got stuck halfway in 1911 and nobody complained."""
    top, win, fl = group(r, "Deco_Roof"), group(r, "Light_Window"), group(r, "Floor")
    g = random.Random(2)
    TX, R = 4.58, 2.15
    flat(fl, [(rect(-2.55 + i * .85, -1.7 + i * .85, -2.88 + j * .96, -1.92 + j * .96), g.choice(("cobble", "cobble_d", "cobble", "cobble_l"))) for i in range(6) for j in range(6)])
    for e in (-1, 1):
        at = (e * TX, 0, 0)
        key = "stone_d stone stone_l salmon"
        rev(r, [(0, R + .2), (.55, R + .12), (.7, R), (7.3, R - .06)], at, key, 12, lambda k, i: 0 if k == 0 else 1)
        rev(r, [(7.0, R - .1), (7.3, R + .2), (7.75, R + .2)], at, "stone_l", 12)
        # single stones that show in the wall
        for i in range(12):
            a0, a1 = 2 * math.pi * i / 12, 2 * math.pi * (i + 1) / 12
            w = Wall(r, (e * TX + math.cos(a1) * R, math.sin(a1) * R), (e * TX + math.cos(a0) * R, math.sin(a0) * R))
            if w.n.z > .5:
                continue
            for q in range(2):
                y = g.uniform(1.0, 6.6)
                w.quad(g.uniform(-.14, .14), y, g.uniform(.5, .72), .34, .022, g.choice(("stone_d", "stone_l", "cobble_l")))
        # a lit window to the south, an arrow slit to the side
        q = Wall(r, (e * TX - .5, -R * .97), (e * TX + .5, -R * .97))
        archwin(q, 0, 4.9, 5.7, .7, glow=win if e < 0 else None, bars=(1, 1), fw=.16, out=.14, n=4)
        c(r, .16, .06, (e * TX, 2.6, -R * .97 - .02), "stone_l", 8, "z")
        # pointed tile roof
        N = 4
        prof = lambda t, o: ring((R + .22) * (1 - t) ** 1.12 + o + .02, 7.72 + 3.72 * t, 12, (e * TX, 0))
        courses(top, {"n": N, "f": prof}, "tile_d tile tile tile_l", 3 + e)
        ball(top, (e * TX, 11.55, 0), .17, "brass_l", 6)
        c(top, .035, .5, (e * TX, 11.75, 0), "brass", 5)
        if e < 0:
            top_w = Wall(top, (e * TX - .5, 0), (e * TX + .5, 0))
            top_w.plate([(0, 11.98), (.62, 11.86), (.45, 11.74), (.62, 11.62), (0, 11.66)], -.02, .02, "red")
        col(r, "Tower", (R * 2, 8, R * 1.6), (e * TX, 4, 0))
        col(r, "Tower", (R * 1.6, 8, R * 2), (e * TX, 4, 0))
    # the arch between the towers, the storey above it in timber
    D = 3.6
    south, north = Wall(r, (-2.9, -D / 2), (2.9, -D / 2)), Wall(r, (2.9, D / 2), (-2.9, D / 2))
    mid = Wall(top, (-3, 0), (3, 0))
    A = arch(0, 0, 2.7, 4.6, 0, 8, .82)
    mid.slab(D, [([(-2.95, 5.4), (-2.95, 2.7)] + A[1:-1] + [(2.95, 2.7), (2.95, 5.4)], 0, 1, 1)], "stone_d stone")
    for sd in (south, north):
        t = sd.on(top)
        t.band(arch(0, 2.72, 2.72, 4.6, .02, 8, .82), arch(0, 2.72, 2.72, 4.6, .42, 8, .82), -.04, .2, "stone_l")
        t.box(0, 5.42, 5.0, .26, .5, "stone stone_l stone_l", .05)
    shield(south.on(top), 0, 5.52 - .1, .62, .16)
    b(top, (5.2, 2.5, 3.3), (0, 6.75, 0), "cream", 0)
    for sd in sides(top, 2.6, 1.65)[:1] + sides(top, 2.6, 1.65)[2:3]:
        for y in (5.68, 7.94):
            sd.box(0, y, 5.0, .2, .16, "timber_d timber timber_l", .02)
        for a in (-1.7, -.64, .64, 1.7):
            sd.box(a, 6.8, .18, 2.3, .13, "timber", .02)
        for e in (-1, 1):
            sd.bar(e * 1.74, 5.75, e * 2.5, 7.9, .15, "timber", .02, .1)
            sd.bar(e * .66, 6.88, e * 1.66, 7.86, .13, "timber", .015, .1)
        archwin(sd, 0, 6.98, 7.3, .84, glow=top, bars=(1, 1), n=4, fw=.1)
    courses(top, {"n": 5, "f": lambda t, o: rct(2.85 - .9 * t + o * .4, 2.05 * (1 - t) + .03 + o, 7.98 + 2.1 * t, 6, 1)}, "tile_d tile tile tile_l", 9)
    b(top, (4.1, .16, .24), (0, 10.12, 0), "tile_d", 0)
    # the portcullis: only its teeth show
    for i in range(5):
        x = -1.7 + i * .85
        h = 4.1 + .35 * (1 - abs(x) / 2.0)
        bx(top, (.13, 1.5, .13), (x, h - .35, .3), "iron")
        cone(top, (x, h - 1.08, .3), .1, -.3, "iron_l", 4)
    bx(top, (4.3, .11, .09), (0, 3.62, .3), "iron")
    # open wings of the gate, a sign, lanterns
    for e in (-1, 1):
        w = Wall(r, (e * 2.45, 1.5), (e * 2.45, -.9)) if e < 0 else Wall(r, (e * 2.45, -.9), (e * 2.45, 1.5))
        for i in range(4):
            w.box(-.9 + i * .6, 1.42, .57, 2.8 - .04 * (i % 2), .14, ("timber", "timber_l")[i % 2], 0)
        for y in (.6, 2.2):
            w.box(0, y, 2.3, .16, .2, "iron", 0)
        s(r, (e * 2.75, 3.5, -1.7), (e * 2.75, 3.5, -2.42), .07, "iron")
        bx(r, (.26, .4, .26), (e * 2.75, 3.2, -2.36), "iron")
        bx(win, (.3, .26, .3), (e * 2.75, 3.2, -2.36), "glow_amber")
        bx(r, (.38, .08, .38), (e * 2.75, 3.43, -2.36), "brass")
        col(r, "Wing", (.5, 3, 3.6), (e * 2.6, 1.5, 0))
    ivy(r, None, Wall(r, (-TX - R * .8, .9), (-TX - R * .8, -1.6)), [(-1.0, .6, .55), (-.4, 1.2, .5), (-.8, 1.9, .5), (.0, 2.5, .42), (-.5, 3.2, .42), (.4, .5, .46)], 8)
    ivy(r, None, Wall(r, (TX - .4, -R * .92), (TX + 1.6, -R * .92)), [(.5, .5, .5), (.0, .9, .44), (.7, 1.5, .4)], 9)
    leaves(fl, [(-1.4, .9, .8, 6), (1.6, -1.2, .8, 6)], 2, .034)
    NOTES["Town_CityGate"] = "Road runs through along z, 4.4 m wide and 4 m high in the clear."


# ================================================================ the fountain

@building("Town_Fountain", (7, 6, 7), 2500)
def fountain(r):
    """The bronze bull of the town. Children rode it, the fair paraded around it, now it is good cover."""
    st = "stone_d stone stone_l"
    n, h0 = 8, math.pi / 8
    k = 1 / math.cos(math.pi / 8)
    for (y0, y1, R) in ((0, .16, 3.44),):
        stack(r, [ring(R * k, y0, n, start=h0), ring(R * k, y1, n, start=h0)], "cobble_d stone_d", lambda q, i: 1 if q > 0 else 0)
    # basin wall with panels
    P = [(.1, 3.0), (.3, 3.06), (.36, 2.92), (.78, 2.9), (.84, 3.08), (1.0, 3.08), (1.0, 2.56), (.2, 2.56)]
    stack(r, [ring(R * k, y, n, start=h0) for y, R in P], st, lambda q, i: 2 if q in (3, 4, 5) else (0 if q == 6 else 1), (False, False))
    for i in range(n):
        a0, a1 = h0 + 2 * math.pi * i / n, h0 + 2 * math.pi * (i + 1) / n
        w = Wall(r, (math.cos(a1) * 2.91 * k, math.sin(a1) * 2.91 * k), (math.cos(a0) * 2.91 * k, math.sin(a0) * 2.91 * k))
        w.quad(0, .57, 1.6, .3, .02, "verdigris" if i % 2 else "dove")
        b(r, (.5, 1.12, .5), (math.cos(a0) * 2.93 * k, .6, math.sin(a0) * 2.93 * k), st, .05, rot_y=-math.degrees(a0))
    # water, two tones, floating leaves
    flat(r, [([(x, z) for x, _, z in ring(2.6 * k, 0, n, start=h0)], "glass")], .7)
    flat(r, [([(math.cos(h0 + (i + d) * math.pi / 4) * R_, math.sin(h0 + (i + d) * math.pi / 4) * R_) for R_, d in ((1.3, 0), (1.95, 0), (1.95, 1), (1.3, 1))], "dove") for i in range(8)], .712)
    leaves(r, [(1.9, .9, .4, 4), (-1.7, 1.2, .5, 5), (-.6, -2.0, .4, 5), (1.2, -1.8, .4, 4)], 3, .728, size=.15)
    # pedestal
    oc = lambda R, y: ring(R * k, y, n, start=h0)
    stack(r, [oc(1.3, .15), oc(1.22, 1.0), oc(1.36, 1.08), oc(1.36, 1.24), oc(1.02, 1.36), oc(.94, 2.9), oc(1.16, 3.02), oc(1.34, 3.3), oc(1.34, 3.5), oc(1.2, 3.54)], st, lambda q, i: 2 if q in (2, 3, 7, 8, 9) else (0 if q in (0, 1) else 1))
    for i in range(4):
        a = i * math.pi / 2 + math.pi / 4 * 0
        d = Vector((math.sin(a), 0, math.cos(a)))
        w = Wall(r, tuple((d * .97 + Vector((-d.z, 0, d.x)) * -.4).xz), tuple((d * .97 + Vector((-d.z, 0, d.x)) * .4).xz))
        if w.n.dot(d) < 0:
            w = Wall(r, (w.p1.x, w.p1.z), (w.p0.x, w.p0.z))
        # brass bull masks spit the water
        bullhead(w, 0, 2.0, .3, "brass_l", -.06, .16)
        tube(r, [w.at(0, 1.78, .02), w.at(0, 1.76, .3)], .07, "bronze", 6)
        tube(r, [w.at(0, 1.74, .28), w.at(0, 1.6, .62), w.at(0, 1.25, .92), w.at(0, .66, 1.12)], .055, "glass", 4)
        flat(r, [([(x + w.at(0, 0, 1.12)[0], z + w.at(0, 0, 1.12)[2]) for x, _, z in ring(.3, 0, 7)], "white")], .724)
    # rock under the hooves and the bull himself, looking at whoever comes up from the tram
    stack(r, [oc(1.24, 3.5), oc(1.2, 3.68)], "bronze_d verdigris_d", lambda q, i: 1 if q == 1 else 0)
    bull(r, (0, 3.66, 0), 1.2, 205, "bronze_d bronze verdigris", "brass_l", "bronze_d", "black", True)
    # his lost festival wreath
    p = bev.grp("wreath", r, (0, .98, -2.86), rot=(62, 0, 0))
    hoop(p, .34, .085, (0, 0, 0), "ivy", 9, 4)
    for i in range(5):
        ball(p, (math.cos(i * 1.26) * .36, .06, math.sin(i * 1.26) * .36), .08, ("red_l", "leaf_l")[i % 2], 4)
    for rot in (0, 45):
        col(r, "Basin", (6.1, 1.0, 2.6), (0, .5, 0), rot)
        col(r, "Basin", (6.1, 1.0, 2.6), (0, .5, 0), rot + 90)
    col(r, "Pedestal", (2.6, 5.5, 2.6), (0, 2.75, 0))


# ================================================================ the hour door

@building("Town_HourDoor", (3, 3.2, .5), 2000, own_check=lift("Anim_Leaf", -.2, -3.0))
def hourdoor(r):
    """A strong room door from the savings bank with the works of a clock behind the dial."""
    st = "stone_d stone stone_l"
    sd = Wall(r, (-1.5, 0), (1.5, 0))
    for e in (-1, 1):
        b(r, (.32, 3.0, .44), (e * 1.34, 1.5, 0), st, .04)
        for i in range(4):
            sd.quad(e * 1.34, .45 + i * .72, .2, .5, .232, "bronze" if i % 2 else "verdigris")
    b(r, (3.0, .34, .44), (0, 3.03, 0), st, .04)
    light = group(r, "Light_Dial")
    # twelve little lamps in the lintel, one for each hour
    for i in range(12):
        a = -1.21 + i * .22
        sd.box(a, 3.03, .13, .13, .06, "brass", .22)
        sd.on(light).box(a, 3.03, .08, .08, .06, "glow_clock", .222 + .016)
    p = bev.grp("Anim_Leaf", r, (0, 0, 0))
    p["pivot"] = True
    w = Wall(p, (-1.13, 0), (1.13, 0))
    cx, cy = 0.0, 1.5
    axle(w.box(cx, 1.43, 2.24, 2.76, .2, "bronze_d bronze bronze", 0, .03))
    for s_ in (-1, 1):
        ww = w if s_ < 0 else Wall(p, (1.13, 0), (-1.13, 0))
        C_ = lambda R, n=16: [(math.cos(2 * math.pi * i / n) * R, cy + math.sin(2 * math.pi * i / n) * R) for i in range(n)]
        for y in (.16, 2.7):
            ww.box(0, y, 2.1, .16, .06, "brass", .11)
        for e in (-1, 1):
            ww.box(e * 1.0, 1.43, .12, 2.38, .06, "brass", .11)
            for y in (.32, 2.54):
                ww.disc(e * .82, y, .08, .118, "brass_l", 6)
        ww.band(C_(.8), C_(.96), .05, .16, "brass_l", True)
        ww.poly(C_(.82), .112, "cream" if s_ < 0 else "verdigris_d")
        if s_ < 0:
            ww.many([([(math.sin(t) * .6 + math.cos(t) * q * .035, cy + math.cos(t) * .6 - math.sin(t) * q * .035) for q in (-1, 1)] +
                      [(math.sin(t) * .76 + math.cos(t) * q * .035, cy + math.cos(t) * .76 - math.sin(t) * q * .035) for q in (1, -1)], "black") for t in [2 * math.pi * i / 12 for i in range(12)]], .124)
            # a cog and the two hands, stopped just before the hour
            cog = [(math.cos(2 * math.pi * i / 24) * (.4 if i % 4 < 2 else .33), cy + math.sin(2 * math.pi * i / 24) * (.4 if i % 4 < 2 else .33)) for i in range(24)]
            ww.plate(cog, .1, .15, "bronze")
            ww.bar(0, cy, -.26, cy + .42, .07, "black", .17, .03)
            ww.bar(0, cy, -.06, cy + .7, .05, "black", .19, .03)
            ww.plate(C_(.1, 8), .1, .23, "brass_l")
        else:
            ww.plate(C_(.2, 8), .1, .18, "brass_l")
        for t in (.5, 2.64, 3.7, 5.7):                                  # bolts of the lock
            ww.bar(math.cos(t) * .94, cy + math.sin(t) * .94, math.cos(t) * 1.06 * (1.0), cy + math.sin(t) * 1.3, .1, "steel", .12, .05)
        c(p, .05, .2, tuple(ww.at(.72, 1.02, .14)), "brass_l", 6)
    col(p, "Leaf", (2.26, 2.8, .24), (0, 1.4, 0))
    for e in (-1, 1):
        col(r, "Frame", (.32, 3.2, .5), (e * 1.34, 1.6, 0))
    NOTES["Town_HourDoor"] = "Dial side -z, opening 2.36 m. Anim_Leaf has its origin at the bottom edge and sinks straight down (2.85 m and it is gone). COL_Leaf sinks with it."


# ================================================================ the festival float

@building("Town_Float", (4, 5, 8), 2500, spins=(("Anim_Wheel_", "x"),))
def float_(r):
    """The papier-mache bull of the last town festival, front -z. His left horn has been mended twice."""
    g = random.Random(5)
    lamp_ = group(r, "Light_Lamps")
    W2, L2 = 1.62, 3.86
    b(r, (3.14, .2, 7.5), (0, .92, 0), "timber_d timber wood", .03)
    # skirt with stripes and a scalloped lower edge
    for w, n in zip(sides(r, W2, L2), (6, 12, 6, 12)):
        step = w.L / n
        P = []
        for i in range(n):
            a = -w.L / 2 + i * step
            P.append(([(a, 1.12), (a + step, 1.12), (a + step, .62), (a + step * .5, .44), (a, .62)], "awning_r" if i % 2 else "awning_w"))
        w.many(P, 0)
        w.box(0, 1.13, w.L + .06, .12, .1, "brass brass brass_l", 0)
    flat(r, planks(-1.57, 1.57, -3.8, 3.8, 4, ("wood", "wood_l", "wood_d"), .63), 1.03)
    for e in (-1, 1):
        for z, q in ((-2.45, "F"), (2.45, "B")):
            p = bev.grp(f"Anim_Wheel_{q}{'L' if e < 0 else 'R'}", r, (e * 1.86, .6, z))
            p["pivot"] = True
            hoop(p, .52, .08, (0, 0, 0), "iron", 10, 4, "x")
            for i in range(3):
                a = math.pi * i / 3
                s(p, (0, math.cos(a) * .5, math.sin(a) * .5), (0, -math.cos(a) * .5, -math.sin(a) * .5), .06 + .02 * i, "red" if i % 2 else "red_l", .036 + .024 * i)
            axle(c(p, .13, .2, (0, 0, 0), "brass_l", 6, "x"))
    for z in (-2.45, 2.45):
        axle(s(r, (-1.8, .6, z), (1.8, .6, z), .1, "iron"))
        bx(r, (.9, .4, .3), (0, .7, z), "timber_d")
    # the hill of paper flowers and the bull on it
    b(r, (1.9, .36, 4.2), (0, 1.2, -.1), "green_d green_d green", .06)
    b(r, (1.6, .2, 3.8), (0, 1.46, -.1), "leaf_d mustard mustard_d", .04)
    for i in range(7):
        a, q = 2 * math.pi * (i + .5) / 7 + g.uniform(-.1, .1), g.uniform(.86, 1.0)
        ball(r, (max(-.96, min(.96, math.cos(a) * 1.4 * q)), 1.4, -.1 + max(-2.05, min(2.05, math.sin(a) * 2.6 * q))), g.uniform(.12, .17), g.choice(("red_l", "leaf_l", "awning_w", "salmon")), 4)
    B = bull(r, (0, 1.53, -.02), 1.62, 180, "red_d red red_l", "cream", "timber_d", "black", False, sash="mustard")
    for e in (-1, 1):                                                   # painted cheeks and white eyes of a fairground beast
        c(B, .12, .05, (e * .38, 1.83, 2.38), "white", 7, "x")
        c(B, .055, .09, (e * .38, 1.83, 2.4), "black", 6, "x")
    # torn paper: the newspaper below shows
    for x, y, z, w, h in ((-.72, 1.98, -.3, .5, .4), (-.66, 1.7, -1.2, .36, .46), (-.84, 2.1, 1.0, .42, .36)):
        o = bx(B, (.06, h, w), (x, y, z), "paper", rot=(g.uniform(-14, 14), 0, 8))
    # posts with bunting and lamps
    PO = [(e * 1.46, z) for z in (-3.6, 3.6) for e in (-1, 1)]
    for x, z in PO:
        c(r, .06, 3.85, (x, 2.92, z), "awning_w", 5)
        ball(r, (x, 4.88, z), .12, "brass_l", 6)
        for i in range(2):
            c(r, .072, .5, (x, 2.2 + i * 1.4, z), "awning_r", 6)
    for (x0, z0), (x1, z1) in ((PO[0], PO[2]), (PO[1], PO[3]), (PO[2], PO[3])):
        n = 6 if x0 == x1 else 4
        pts = sag((x0, 4.7, z0), (x1, 4.7, z1), .5, n)
        for u, v in zip(pts, pts[1:]):
            s(r, u, v, .035, "timber")
        for i in range(n):
            u, v = Vector(pts[i]), Vector(pts[i + 1])
            d = (v - u)
            if i % 2 == 0:
                bx(lamp_, (.13, .17, .13), tuple(v - Vector((0, .1, 0))) if i < n - 1 else tuple((u + v) / 2 - Vector((0, .1, 0))), "glow_amber")
            q = [u + d * .2, u + d * .8, u + d * .5 - Vector((0, .36, 0))]
            nrm = d.cross(Vector((0, 1, 0))).normalized() * .012
            hexbox(r, [tuple(p - nrm) for p in q], [tuple(p + nrm) for p in q], ("awning_r", "mustard", "dove", "sage")[i % 4])
    # the name board at the back, the drawbar in front
    bk = Wall(r, (1.5, 3.62), (-1.5, 3.62))
    bk.box(0, 1.62, 2.9, .82, .1, "red_d", 0)
    bk.box(0, 1.62, 3.06, .96, .06, "brass", .0)
    bk.text("BULL FAIR", 0, 1.38, .19, "brass_l", .064, .22)
    b(r, (.9, .3, .5), (0, 1.16, 2.9), "wood_d wood wood_l", 0)
    s(r, (-.5, .86, -3.7), (0, .62, -3.98), .1, "iron")
    s(r, (.5, .86, -3.7), (0, .62, -3.98), .1, "iron")
    col(r, "Float", (3.5, 1.1, 7.7), (0, .55, 0))
    col(r, "Bull", (1.6, 3.2, 5.0), (0, 2.7, -.2))
    NOTES["Town_Float"] = "Drives towards -z. Wheels Anim_Wheel_FL, FR (at -z), BL, BR turn around x, radius 0.6."


# ================================================================ the theatre

@building("Town_Theatre", (32, 9, 26), 7000)
def theatre(r):
    """The little theatre. The last play was a fairy tale and the forest still stands on the stage."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lit, foot_, win = group(r, "Light_Marquee"), group(r, "Light_Stage"), group(r, "Light_Window")
    g = random.Random(21)
    X, Z, T, H = 15.3, 12.4, .5, 6.0
    XO, ZO = X + T / 2, Z + T / 2
    FOY, PRO, BACK = -9.0, 3.8, 10.2                                    # partitions: foyer, proscenium, backstage
    KEY = "cream_d sage cream"
    tn = (0, 1, 2)
    # ---- floors
    P = [(rect(-15.05 + i * 1.45, -13.6 + i * 1.45, -12.15 + j * 1.62, -10.53 + j * 1.62), "cream_d" if (i + j) % 2 else "velvet_d") for i in range(4) for j in range(15)]
    P += [(q, k) for q, k in planks(FOY - .25, PRO, -12.15, 12.15, 4, ("wood_d", "timber_l", "wood_d"), 2.2)]
    P += planks(PRO, BACK, -12.15, 12.15, 6, ("wood", "wood_l", "wood"), 1.28, "z")
    P += planks(BACK, 15.05, -12.15, 12.15, 8, ("wood_d", "timber_l"), 1.6)
    flat(fl, P)
    flat(fl, [(rect(-16.0, -15.05, -2.3, 2.3), "stone_d"), (rect(-3.0, -.4, 12.15, 12.9), "stone_d"), (rect(5.7, 8.3, -12.9, -12.15), "stone_d")])
    # carpets along the aisles
    flat(fl, [(rect(-15.0, PRO - .5, -1.2, 1.2), "velvet"), (rect(-3.0, -.4, 10.4, 12.15), "velvet")], .032)
    flat(fl, [(rect(-15.0, PRO - .5, e * 1.0 - .06, e * 1.0 + .06), "brass") for e in (-1, 1)], .044)
    # ---- outer walls; the sides towards the camera are cut
    south, west, north, east = sides(r, X, Z)
    DW, DS, DN = (-2.2, 2.2, 0, 3.4), (5.8, 8.2, 0, 2.8), (.5, 2.9, 0, 2.8)                 # north wall: a = -x
    south.solid(top, -XO, XO, H, T, KEY, [DS], CUT, tones=tn)
    west.solid(top, -Z + T / 2, Z - T / 2, H, T, KEY, [DW], CUT, tones=tn)
    north.solid(top, -XO, XO, H, T, KEY, [DN], 4.4, tones=tn)
    east.solid(top, -Z + T / 2, Z - T / 2, H, T, KEY, (), 4.4, tones=tn)
    fs = sides(r, XO, ZO)
    for i, (w, L, door) in enumerate(((fs[0], XO, DS), (fs[1], ZO, DW), (fs[2], XO, DN), (fs[3], ZO, None))):
        t = w.on(top)
        for a0, a1 in _gaps(-L - .05, L + .05, [(door[0] - .3, door[1] + .3)] if door else []):
            w.box((a0 + a1) / 2, .3, a1 - a0 - (0 if i % 2 == 0 else .2), .6, .26, "stone_d stone_d stone", 0)
        t.box(0, H - .16, 2 * L + .1 - (0 if i % 2 == 0 else .3), .34, .36, "stone stone_l stone_l", .02)
        n = 6 if i % 2 == 0 else 5
        for k in range(n + 1):                                          # flat pillars all around
            a = -L + .4 + (2 * L - .8) * k / n
            if door and door[0] - .5 < a < door[1] + .5 or (i == 1 and abs(a) < 6.4 and abs(a) > 3):
                continue
            w.box(a, CUT / 2, .5, CUT, .2, "stone_l", 0)
            t.box(a, (CUT + .03 + H - .3) / 2, .5, H - .33 - CUT, .2, "stone_l", 0)
        if i < 2:
            for k in range(n):                                          # posters under glass
                a = -L + .3 + (2 * L - .6) * (k + .5) / n
                if (door and door[0] - 1.4 < a < door[1] + 1.4) or (i == 1 and abs(a) < 6):
                    continue
                archwin(t, a, 2.4, 3.9, 1.3, glow=top if (i + k) % 3 == 0 else None, bars=(1, 1), n=4, bar="stone_l")
        if door:
            for e in (-1, 1):
                q = door[0] - .13 if e < 0 else door[1] + .13
                w.box(q, CUT / 2, .3, CUT, .74, "timber", -.25)
                t.box(q, (CUT + door[3]) / 2, .3, door[3] - CUT - .02, .74, "timber", -.25)
            t.box((door[0] + door[1]) / 2, door[3] + .12, door[1] - door[0] + .6, .26, .78, "brass brass brass_l", -.25)
    # ---- the facade in the west: canopy with lamps, tall gable with the name
    f = Wall(top, (-XO, ZO), (-XO, -ZO))
    f.slab(.44, [([(-6.2, 5.6), (6.2, 5.6), (6.2, 7.1), (4.6, 7.3), (4.0, 8.0), (2.2, 8.35), (0, 8.95), (-2.2, 8.35), (-4.0, 8.0), (-4.6, 7.3), (-6.2, 7.1)], 1, 0, 0)], "salmon stone_l")
    f.box(0, 6.62, 10.0, 1.24, .16, "velvet_d", .24)
    f.box(0, 6.62, 10.3, 1.5, .1, "brass", .22)
    f.text("THEATRE", 0, 6.2, .58, "brass_l", .334, .24, 1.62)
    f.band([(-6.2, 7.1), (-4.6, 7.3), (-4.0, 8.0), (-2.2, 8.35), (0, 8.95), (2.2, 8.35), (4.0, 8.0), (4.6, 7.3), (6.2, 7.1)][::1],
           [(-6.3, 7.24), (-4.7, 7.46), (-4.05, 8.16), (-2.2, 8.52), (0, 9.0), (2.2, 8.52), (4.05, 8.16), (4.7, 7.46), (6.3, 7.24)], -.3, .3, "stone_l")
    # two masks, one laughs
    for e in (-1, 1):
        n = 9
        f.plate([(e * 1.0 + math.cos(2 * math.pi * k / n + .3) * .46, 7.86 + math.sin(2 * math.pi * k / n + .3) * .5) for k in range(n)], .2, .3, "awning_w" if e < 0 else "brass_l")
        f.many([(rc(e * 1.0 + q * .17, 7.98, .15, .09), "black") for q in (-1, 1)] +
               [([(e * 1.0 - .24, 7.72 + e * .06), (e * 1.0, 7.64 - e * .06), (e * 1.0 + .24, 7.72 + e * .06), (e * 1.0, 7.56 - e * .04)], "black")], .314)
    CW = Wall(top, (-16.0, ZO), (-16.0, -ZO))
    b(top, (.5, .34, 7.0), (-15.72, 3.86, 0), "velvet_d velvet brass", 0)
    for i in range(13):
        bx(lit, (.12, .13, .13), (-15.95, 3.86, -3.24 + i * .54), "glow_amber")
    for e in (-1, 1):                                                   # pillars beside the door, show cases
        fs[1].box(e * 2.72, CUT / 2, .5, CUT, .3, "salmon", 0)
        fs[1].on(top).box(e * 2.72, (CUT + 5.5) / 2, .5, 4.1, .3, "salmon", 0)
        for k, a in enumerate((3.75, 5.0)):
            u = fs[1].on(top)
            u.box(e * a, 2.45, .96, 1.5, .1, "timber", .04)
            u.quad(e * a, 2.45, .8, 1.32, .104, ("paper", "dove", "mustard", "salmon")[k + (2 if e > 0 else 0)])
            u.many([(rc(e * a, 2.0, .56, .1), "velvet"), (rc(e * a, 1.93 + .97, .56, .16), "velvet"), ([(e * a - .24, 2.2), (e * a + .24, 2.2), (e * a, 2.72)], "timber")], .118)
    # ---- the foyer
    wf = Wall(r, (FOY, 12.15), (FOY, -12.15))
    wf.solid(top, -12.15, 12.15, H, .3, KEY.replace("sage", "velvet"), [(-1.8, 1.8, 0, 3.4), (-9.4, -7.0, 0, 3), (7.0, 9.4, 0, 3)], CUT, tones=tn)
    b(r, (1.5, 1.15, 2.6), (-11.3, .575, 5.4), "timber_d timber wood_l", .04)                 # ticket desk
    bx(r, (.1, .7, 1.8), (-11.95, .7, 5.4), "velvet")
    bx(r, (.5, .3, .4), (-11.3, 1.28, 4.8), "brass_l")
    bx(r, (.3, .06, .5), (-11.4, 1.17, 5.9), "paper")
    for i in range(3):
        bx(r, (.06, 1.3, .06), (-13.6, .65, 2.6 + i * 1.6), "brass")
        c(r, .16, .05, (-13.6, .03, 2.6 + i * 1.6), "brass", 6)
        if i:
            for u, v in zip(*(lambda q: (q, q[1:]))(sag((-13.6, 1.18, 1.0 + i * 1.6), (-13.6, 1.18, 2.6 + i * 1.6), .3, 4))):
                s(r, u, v, .08, "velvet")
    for i in range(9):                                                  # cloak room, the coats were never fetched
        bx(r, (.5, 1.24 + .1 * (i % 2), .16), (-11.2 + (i % 2) * .1, 1.0, -9.8 + i * .52), ("dove_d", "leather", "sage_d", "velvet_d", "mustard_d")[i % 5])
    bx(r, (.08, .08, 5.0), (-11.2, 1.62, -7.7), "brass")
    for z in (-10.15, -5.25):
        bx(r, (.1, 1.66, .1), (-11.2, .83, z), "brass")
        bx(r, (.6, .06, .1), (-11.2, .04, z), "brass")
    # ---- five rows, one aisle in the middle, one at each side
    for i in range(5):
        x = -7.1 + i * 1.95
        for e in (-1, 1):
            zc, L = e * 5.6, 7.6
            bx(r, (.5, .3, L), (x, .38, zc), "velvet_d velvet velvet")
            bx(r, (.16, .8, L), (x - .3, .72, zc), "velvet_d velvet_d velvet", rot=(0, 0, 7))
            for k in range(4):
                z = zc - L / 2 + L * k / 3
                bx(r, (.62, .72 if k in (0, 3) else .58, .1), (x - .05, .36 if k in (0, 3) else .33, z), "timber_l" if k in (0, 3) else "timber")
            col(r, "Seats", (.75, 1.05, L), (x - .1, .53, zc))
    # ---- proscenium: columns, golden arch, curtains
    wp = Wall(r, (PRO, 12.15), (PRO, -12.15))
    PA = [(-6.5, 4.1), (-6.2, 4.9), (-5.2, 5.3), (0, 5.5), (5.2, 5.3), (6.2, 4.9), (6.5, 4.1)]
    for e in (-1, 1):
        wp.slab(.5, [([(e * 6.5, 0), (e * 12.15, 0), (e * 12.15, CUT), (e * 6.5, CUT)], 0, 1, 2)], "cream_d velvet cream_d")
        for y0, y1, gr in ((.0, CUT, r), (CUT + .02, 4.1, top)):
            b(gr, (.8, y1 - y0, .62), (PRO - .06, (y0 + y1) / 2, e * 6.7), "brass_l", .05)
        b(r, (1.0, .4, .86), (PRO - .06, .2, e * 6.7), "bronze bronze brass", .04)
        b(top, (.98, .3, .9), (PRO - .06, 4.2, e * 6.7), "brass brass brass_l", .04)
    wp.on(top).slab(.5, [([(-12.15, CUT + .03), (-6.5, CUT + .03)] + PA + [(6.5, CUT + .03), (12.15, CUT + .03), (12.15, 6.0), (-12.15, 6.0)], 0, 1, 2)], "cream_d velvet cream_d")
    wp.on(top).band(PA, [(-6.95, 4.1), (-6.55, 5.15), (-5.35, 5.62), (0, 5.84), (5.35, 5.62), (6.55, 5.15), (6.95, 4.1)], .2, .4, "brass_l")
    shield(wp.on(top), 0, 5.3, .6, .4)
    for e in (-1, 1):
        p = bev.grp("Anim_Curtain_" + ("L" if e > 0 else "R"), r, (PRO + .42, 5.4, e * 6.4))
        p["pivot"] = True
        n = 14
        front = [(-.14 if k % 2 else .1, -e * 6.38 * k / n) for k in range(n + 1)]
        plan_ = front + [(x + .07, z) for x, z in front[::-1]]
        extr(p, plan_, -5.02, .0, "velvet velvet_d", lambda i: i % 2)["held"] = True
        extr(p, [(x - (.02 if q <= n else -.02), z) for q, (x, z) in enumerate(plan_)], -5.32, -5.0, "brass")["held"] = True
    # footlights in shells along the edge of the stage
    flat(fl, [(rect(PRO - .5, PRO + .1, -6.35, 6.35), "timber_d")], .056)
    for i in range(8):
        z = -5.6 + i * 1.6
        rev(r, [(0, .22), (.24, .14)], (PRO - .3, .03, z), "brass", 6)
        bx(foot_, (.1, .14, .2), (PRO - .06, .16, z), "glow_amber")
    # ---- the forest of the fairy tale: painted flats on struts
    for x, z, k, sd in ((8.9, -4.7, 2.9, 1), (9.0, 4.9, 3.1, 2), (7.6, 6.9, 2.3, 3), (8.0, -7.6, 2.2, 4)):
        w = Wall(r, (x, z + 1.2), (x, z - 1.2))
        w.plate([(-.26, 0), (.26, 0), (.16, k * .36), (-.16, k * .36)], -.05, .05, "timber_l")
        for i in range(3):
            y = k * (.26 + .24 * i)
            hw = 1.15 - .3 * i
            w.plate([(-hw, y), (-hw * .5, y - .1), (0, y + .05), (hw * .5, y - .1), (hw, y), (0, y + k * .34)], .02 - .03 * i, .09 - .025 * i, ("green_d", "green", "sage_d")[i])
        s(r, (x + .05, k * .4, z), (x + .7, .02, z), .07, "wood")
    w = Wall(r, (9.4, 2.6), (9.4, -2.6))                                # castle, moon on a pole
    c(r, .05, 3.4, (6.6, 1.7, -9.3), "timber", 6)
    c(r, .34, .06, (6.6, .04, -9.3), "timber", 8)
    mo = Wall(r, (6.6, -8.7), (6.6, -9.9))
    mo.plate([(math.cos(t) * .62, 3.4 + math.sin(t) * .62) for t in [2 * math.pi * k / 12 for k in range(12)]], -.04, .05, "brass_l")
    mo.many([(rc(-.2, 3.5, .1, .14), "black"), (rc(.2, 3.5, .1, .14), "black"), ([(-.24, 3.22), (0, 3.12), (.24, 3.22), (0, 3.02)], "black")], .066)
    # ---- behind the stage: the vault with its opening to the stage, dressing room, props
    VZ = 3.6
    wb = Wall(r, (BACK, 12.15), (BACK, -12.15))
    wb.solid(top, -VZ, VZ, H, .4, "stone_d stone stone_l", [(-1.5, 1.5, 0, 3.2)], CUT, tones=(2, 1, 1))
    for e in (-1, 1):
        q = Wall(r, (BACK + .1, e * VZ), (15.2, e * VZ))
        q.solid(top, -q.L / 2, q.L / 2, H, .4, "stone_d stone stone_l", (), CUT if e < 0 else 4.3, tones=(2, 1, 1))
        for y0, y1, gr in ((0, CUT, r), (CUT + .02, 3.2, top)):
            b(gr, (.6, y1 - y0, .32), (BACK, (y0 + y1) / 2, e * 1.66), "bronze", 0)
        wallcol(r, "x", BACK, min(e * 1.5, e * VZ), max(e * 1.5, e * VZ), 3.2, (), .4, "Vault")
        col(r, "Vault", (4.9, 3.2, .4), (12.6, 1.6, e * VZ))
    b(top, (.6, .4, 3.9), (BACK, 3.4, 0), "bronze bronze brass", 0)
    flat(fl, [(rect(BACK + .2, 15.0, -VZ + .2, VZ - .2), "dove_d")], .032)
    flat(fl, [(rect(BACK + .2 + i * .96, BACK + 1.16 + i * .96, -VZ + .2 + j * .97, -VZ + 1.17 + j * .97), "cream_d") for i in range(5) for j in range(7) if (i + j) % 2], .044)
    #   dressing room in the south east: table, mirror with bulbs, costumes
    b(r, (.7, .1, 2.6), (14.6, .84, -7.6), "wood_d wood wood_l", 0)
    for z in (-8.8, -6.4):
        bx(r, (.6, .8, .1), (14.6, .4, z), "wood_d")
    bx(r, (.1, 1.4, 1.9), (14.95, 1.54, -7.6), "brass")
    Wall(r, (14.9, -6.7), (14.9, -8.5)).quad(0, 1.6, 1.6, .96, .014, "glass")
    for i in range(5):
        for y in (1.06, 2.14):
            bx(foot_, (.08, .1, .1), (14.89, y, -8.4 + i * .4), "glow_amber")
    b(r, (.5, .46, .5), (13.7, .23, -7.5), "velvet_d velvet_d velvet", 0)
    for i in range(6):
        bx(r, (.14, 1.22, .6), (11.2 + i * .32, 1.05, -11.6), ("red", "sage", "mustard", "dove", "velvet", "awning_w")[i])
    bx(r, (2.3, .07, .07), (12.0, 1.66, -11.6), "brass")
    for x in (10.95, 13.05):
        bx(r, (.08, 1.68, .08), (x, .84, -11.6), "brass")
        bx(r, (.1, .06, .7), (x, .04, -11.6), "brass")
    #   props in the north east: trunks, a paper bull head from the fair, a throne
    b(r, (1.5, .8, .9), (13.9, .4, 11.2), "leather leather wood_l", .04)
    b(r, (1.1, .6, .8), (13.8, 1.08, 11.2), "dove_d dove_d dove", .04)
    b(r, (1.0, .7, 1.4), (14.3, .35, 8.6), "timber_d timber wood_l", .04)
    for y in (.3, .6):
        bx(r, (1.54, .06, .94), (13.9, y, 11.2), "brass")
    b(r, (.9, .5, .9), (11.2, .25, 11.2), "bronze bronze velvet", .03)
    b(r, (.96, 1.7, .16), (11.2, .85, 11.62), "bronze bronze brass", .03)
    # loges on the north wall of the auditorium, sconces
    inn = Wall(r, (-XO, Z - T / 2), (XO, Z - T / 2))
    for a in (-6.4, 1.6):
        inn.box(a, 2.62, 2.7, .84, .5, "velvet_d velvet velvet", .22, .03)
        inn.box(a, 3.08, 2.86, .12, .62, "brass brass brass_l", .24)
        inn.box(a, 2.16, 2.86, .12, .62, "brass", .24)
        inn.quad(a, 3.72, 2.5, 1.14, .016, "velvet_d")
        for e in (-1, 1):
            inn.box(a + e * 1.3, 3.72, .22, 1.2, .2, "brass", .06)
    for a in (-7.9 + .0, 3.1):
        inn.box(a, 2.7, .1, .5, .2, "brass", .08)
        inn.on(win).box(a, 3.02, .2, .26, .2, "glow_window", .16)
    # ---- the roof
    courses(top, {"n": 5, "f": lambda t, o: rct(15.3 - 7.2 * t + o, 12.55 - 11.9 * t + o, 5.98 + 2.5 * t, 7, 5)}, "tile_d tile tile tile_l", 5, lip=.07)
    b(top, (16.4, .16, .5), (0, 8.5, 0), "tile_d", 0)
    for x, z in ((-4, -6.0), (4.5, -6.0)):                              # dormers for the fly loft
        b(top, (1.7, 1.2, 1.9), (x, 7.55, z), "cream", 0)
        prismz(top, [(x - 1.1, 8.1), (x + 1.1, 8.1), (x, 8.75)], z - 1.1, z + 1.2, "tile_d")
        archwin(Wall(top, (x - .9, z - .95), (x + .9, z - .95)), 0, 7.15, 7.55, .8, bars=(1, 0), n=4, fw=.12, sill=False)
    ivy(r, top, fs[0], [(-15.0, .5, .55), (-14.4, 1.0, .5), (-14.9, 1.9, .5), (-14.2, 2.5, .44), (-14.9, 3.2, .44), (-14.5, 4.0, .4), (11.2, .4, .5), (11.8, .8, .42)], 6)
    # ---- collision
    wallcol(r, "z", -Z, -XO, XO, 5, [(7.0, 2.4)], T)
    wallcol(r, "z", Z, -XO, XO, 5, [(-1.7, 2.4)], T)
    wallcol(r, "x", -X, -ZO, ZO, 5, [(0, 4.4)], T, "Side")
    wallcol(r, "x", X, -ZO, ZO, 5, (), T, "Side")
    wallcol(r, "x", FOY, -12.15, 12.15, 3.2, [(0, 3.6), (8.2, 2.4), (-8.2, 2.4)], .3, "Foyer")
    for e in (-1, 1):
        col(r, "Proscenium", (.8, 4, 5.8), (PRO, 2, e * 9.3))
    col(r, "Desk", (1.6, 1.15, 2.6), (-11.3, .57, 5.4))
    col(r, "Coats", (.7, 1.7, 5.0), (-11.2, .85, -7.7))
    col(r, "Dressing", (.8, 1.8, 2.7), (14.6, .9, -7.6))
    col(r, "Costumes", (2.3, 1.7, .6), (12.0, .85, -11.6))
    col(r, "Props", (1.6, 1.4, 1.0), (13.9, .7, 11.2))
    point(r, "Point_HourDoor", (BACK, 0, 0))
    point(r, "Point_Loot", (13.0, 0, 0))
    NOTES["Town_Theatre"] = ("Entrance west (4.4 m), side exit north at x -1.7, stage door south at x 7.0. Stage x 3.8..10.2 on floor level. Vault x 10.4..15, z +-3.4 with an opening of 3 x 3.2 m to the stage "
                             "at Point_HourDoor (turn Town_HourDoor by 90 degrees). Anim_Curtain_L (z > 0) and _R hang from their pivots at the upper outer corner: scale y to 0.12 raises, scale z to 0.2 draws them aside.")


# ================================================================ trams

TF = .28           # floor of the tram: a step the player and the navigation mesh climb


def tram(r, wreck):
    top, win, head = group(r, "Deco_Roof" if wreck else "Roof"), group(r, "Light_Window"), group(r, "Light_Head")
    fl = group(r, "Floor")
    g = random.Random(8)
    W2, L0, NX, NZ, C1, H = 1.2, 5.6, .74, 6.72, 1.45, 2.66
    low, belt, up = ("rust", "char", "cream_d") if wreck else ("tram_d", "brass", "tram")
    cw = lambda z: [(-W2, L0), (-W2, -L0), (-NX, -NZ), (NX, -NZ), (W2, -L0), (W2, L0), (NX, NZ), (-NX, NZ)]
    ring_ = cw(0)
    DO = [(-3.4 - .75, -3.4 + .75), (3.4 - .75, 3.4 + .75)]
    k_in = "timber_l" if not wreck else "char"
    for i in range(8):
        p, q = ring_[i], ring_[(i + 1) % 8]
        w = Wall(r, p, q)
        t, h = w.on(r if i in (3, 4, 5) and not wreck else top), w.L / 2
        doors = DO if i == 0 else []
        # window openings
        if i == 0:
            wins = [(-1.9 + j * 1.3 + .1, -.6 + j * 1.3 - .1) for j in range(3)] + [(-5.4, -4.35), (4.35, 5.4)]
        elif i == 4:
            wins = [(-5.4 + j * 1.35 + .1, -4.05 + j * 1.35 - .1) for j in range(8)]
        else:
            wins = [(-h + .14, h - .14)]
        holes = [(a0, a1, 0, 2.45) for a0, a1 in doors] + [(a0, a1, 1.56, 2.36) for a0, a1 in wins]
        ov = .03 if i in (0, 4) else 0
        lo = [([(a0, .16), (a1, .16), (a1, C1), (a0, C1)], 0, 0, 1) for a0, a1 in _gaps(-h - ov, h + ov, doors)]
        w.slab(.1, lo, f"{low} {k_in}")
        hi = [([(p_, u), (q_, u), (q_, v), (p_, v)], 1, 0, 1) for p_, q_, u, v in cells(-h - ov, h + ov, C1 + .03, H, holes)]
        t.slab(.1, hi, f"{up} {k_in}")
        for a0, a1 in _gaps(-h - ov, h + ov, doors):
            w.box((a0 + a1) / 2, C1 - .02, a1 - a0 - .02, .1, .148, belt, .0)
            if not wreck:
                w.quad((a0 + a1) / 2, .62, max(.1, a1 - a0 - .24), .05, .062, "brass")
                w.quad((a0 + a1) / 2, 1.2, max(.1, a1 - a0 - .24), .05, .062, "brass")
            w.box((a0 + a1) / 2, .14, a1 - a0, .16, .12, "iron", -.0)
        for j, (a0, a1) in enumerate(wins):
            mid, ww = (a0 + a1) / 2, a1 - a0
            if not wreck:
                t.box(mid, 1.96, ww + .02, .82, .03, "glass_d", -.01)
                t.many([([(a0 + .1, 1.6), (a0 + .22, 1.6), (a0 + .5, 2.32), (a0 + .38, 2.32)], "glass")], .02) if ww > .6 else None
                w.on(win if i == 4 else top).quad(mid, 1.96, ww - .08, .72, .034, "glow_window") if (i in (0, 4) and j % 3 != 1) else None
                t.box(mid, 2.12, ww, .04, .06, "brass", .01)
            elif g.random() < .6:
                t.plate([(a0 - .02, 1.54), (a0 + ww * .6, 1.54), (a0 + ww * .25, 1.8 + g.uniform(0, .2)), (a0 - .02, 2.2)], -.02, .01, "glass_d")
        for a0, a1 in doors:                                            # folding doors stand open
            t.box((a0 + a1) / 2, 2.5, a1 - a0, .1, .16, belt, 0)
            for e, a in ((1, a0), (-1, a1)):
                w.box(a - e * .0, (C1 + TF) / 2, .05, C1 - TF, .34, low if not wreck else "rust", -.16)
                t.box(a - e * .0, (C1 + 2.43) / 2, .05, 2.4 - C1, .34, up, -.16)
                w.bar(a - e * .09, .7, a - e * .09, 1.36, .04, "brass_l" if not wreck else "iron", .062)
            w.box((a0 + a1) / 2, .22, a1 - a0 + .1, .1, .22, "iron", .0)
    # ---- floor, seats, poles
    flat(fl, [([(-1.14, -L0), (1.14, -L0), (1.14, L0), (-1.14, L0)], "timber_l" if wreck else "wood_d"),
              ([(-1.14, -L0), (-.72, -NZ + .05), (.72, -NZ + .05), (1.14, -L0)], "iron"), ([(-1.14, L0), (-.72, NZ - .05), (.72, NZ - .05), (1.14, L0)], "iron")], TF)
    flat(fl, [(rect(-1.1 + i * .37, -1.02 + i * .37, -L0 + .1, L0 - .1), "timber" if wreck else "wood") for i in range(6)], TF + .012)
    for j in range(8):
        z = -4.55 + j * 1.3
        if wreck and j in (2, 5):
            continue
        rot = g.uniform(-16, 16) if wreck else 0
        p = bev.grp("seat", r, (.68, TF, z), rot_y=rot)
        e = 1 if j < 4 else -1
        ks = ("char", "timber_d") if wreck else ("wood_l", "wood")
        bx(p, (.86, .07, .46), (0, .44, 0), ks[0])
        bx(p, (.86, .56, .07), (0, .72, -e * .24), ks[1], rot=(-e * 8, 0, 0))
        bx(p, (.08, .44, .36), (-.3, .21, 0), "iron")
        if not wreck:
            bx(p, (.9, .05, .09), (0, 1.02, -e * .28), "brass")
    for z in (-3.4 - .85, -3.4 + .85, 3.4 - .85, 3.4 + .85):
        if wreck and z > 3:
            continue
        s(r, (-.62, TF, z), (-.62, C1 if not wreck else 1.1, z), .045, "brass_l")
        if not wreck:
            s(top, (-.62, C1 + .02, z), (-.62, H, z), .045, "brass_l")
    bx(r, (.4, .5, 1.6), (-.92, TF + .22, 0), "char" if wreck else "wood")                    # bench between the doors
    for e in (-1, 1):                                                   # the two driver stands
        bx(r, (.5, .86, .3), (.26, TF + .4, e * 6.42), "iron")
        c(r, .17, .05, (.26, TF + .82, e * 6.36), "brass_l", 8)
        s(r, (.26, TF + .83, e * 6.36), (.42, TF + .96, e * 6.26), .05, "brass")
    # ---- running gear
    for sg in (-1, 1):
        w = Wall(r, (-1.25, 2.1), (-1.25, -2.1)) if sg < 0 else Wall(r, (1.25, -2.1), (1.25, 2.1))
        w.plate([(-1.9, .1), (1.9, .1), (1.7, .52), (-1.7, .52)], -.1, -.0, "iron")
        for a in (-1.15, 1.15):
            c(r, .34, .08, w.at(a, .345, -.02), "steel_d", 10, "x")
            c(r, .12, .12, w.at(a, .345, -.02), "iron_l", 6, "x")
    for e in (-1, 1):
        b(r, (1.7, .2, .2), (0, .36, e * 6.84), "iron", 0)
        bx(r, (.18, .14, .2), (0, .36, e * 6.9), "iron_l")
        nose = Wall(r, (-NX, -NZ), (NX, -NZ)) if e < 0 else Wall(r, (NX, NZ), (-NX, NZ))
        n = 10
        if not (wreck and e < 0):
            nose.band([(math.cos(2 * math.pi * k / n) * .2, .98 + math.sin(2 * math.pi * k / n) * .2) for k in range(n)],
                      [(math.cos(2 * math.pi * k / n) * .27, .98 + math.sin(2 * math.pi * k / n) * .27) for k in range(n)], .03, .18, "brass_l" if not wreck else "iron", True)
            nose.disc(0, .98, .21, .066, "glass_d", n)
            nose.on(head).disc(0, .98, .2, .1, "glow_white", n)
        if not wreck:
            for q in (-1, 1):
                nose.on(head).quad(q * .55, .98, .14, .14, .064, "glow_red")
            nose.on(top).box(0, 2.84, 1.3, .36, .14, "iron", -.06)
            nose.on(top).text("MARKET", 0, 2.75, .125, "brass_l", .026, .24)
    # ---- the roof
    off = lambda i, y, ks=1.0: [(x * (1 - i / W2), y, z * (1 - i / NZ)) for x, z in ring_]
    ks = "timber_d rust rust char" if wreck else "bronze_d cream cream_d cream"
    if wreck:
        cut_ = lambda i, y: [(x, y, max(z, -.4 + (.35 if x > 0 else -.2))) for x, y, z in off(i, y)]
        stack(top, [cut_(-.08, H - .02), cut_(-.1, H + .12), cut_(.16, H + .34), cut_(.5, H + .44)], "char rust cream_d rust", lambda q, i: 0 if q < 1 else (1 + (i + q) % 3))
        for z in (-1.7, -2.9, -4.1, -5.3):                              # bare ribs
            pts = [(-1.17, H - .02, z), (-.8, H + .3, z), (-.1 if z != -2.9 else -.3, H + .4, z)] + ([(.8, H + .3, z), (1.17, H - .02, z)] if z not in (-2.9, -5.3) else [])
            for u, v in zip(pts, pts[1:]):
                s(top, u, v, .07, "char", .06)
        c(top, .05, 2.6, (.2, 3.13, 2.3), "iron", 5, "z")
        bev.blob("p", (.5, .24, .7), (-.5, 3.02, 3.6), ms("ivy_d ivy leaf_d"), top, seed=2, subdiv=1)
        ivy(r, top, Wall(r, (-1.14, 6), (-1.14, -6)), [(-1.4, .5, .4), (-1.0, 1.1, .36), (-1.5, 1.8, .36), (-1.2, 2.4, .36), (5.0, .4, .36), (5.4, .9, .3)], 12)
        leaves(fl, [(-.3, -2.4, .7, 8), (-.2, 3.0, .7, 6), (.1, .2, .6, 5)], 4, TF + .026)
        for i in range(3):
            bx(r, (.5, .05, .34), (-.4 + i * .35, TF + .035, -1.6 - i * .5), ("char", "rust", "cream_d")[i], rot=(4, i * 37, 5))
    else:
        stack(top, [off(-.08, H - .02), off(-.1, H + .1), off(.14, H + .28), off(.42, H + .34)], ks, lambda q, i: 0 if q < 1 else (1 + q % 2))
        b(top, (1.1, .16, 8.4), (0, H + .4, 0), "tram_d", 0)
        b(top, (1.24, .07, 8.6), (0, H + .5, 0), "cream_d cream cream", 0)
        for z in (-1.2, 1.2):                                           # folded bow collector
            bx(top, (.9, .08, .1), (0, H + .56, z), "iron")
        for x in (-.4, .4):
            s(top, (x, H + .58, 1.2), (x * .7, H + .68, -.2), .05, "steel_d")
            s(top, (x * .7, H + .68, -.2), (x, H + .7, -1.6), .05, "steel_d")
        s(top, (-.7, H + .7, -1.6), (.7, H + .7, -1.6), .07, "brass")
        w = Wall(r, (1.25, -L0), (1.25, L0))
        w.text("TUNGELHEIM", 0, .76, .19, "brass_l", .012, .22)
        w = Wall(r, (-1.25, L0), (-1.25, -L0))
        w.text("3", 0, .72, .24, "brass_l", .012, .22)
        leaves(top, [(0, 2.4, .5, 5), (0, -3, .5, 5)], 4, H + .55, size=.1)
    # ---- collision: deck, walls with open doors, benches
    col(r, "Deck", (2.4, TF, 13.4), (0, TF / 2, 0))
    col(r, "Side", (.1, 2.2, 11.6), (1.2, TF + 1.1, 0))
    for e0, e1 in _gaps(-5.8, 5.8, [(-4.15, -2.65), (2.65, 4.15)]):
        col(r, "Side", (.1, 2.2, e1 - e0), (-1.2, TF + 1.1, (e0 + e1) / 2))
    for e in (-1, 1):
        col(r, "End", (2.3, 2.2, .7), (0, TF + 1.1, e * 6.4))
    col(r, "Seats", (.9, .95, 9.9), (.7, TF + .48, 0))


@building("Town_Tram", (2.6, 3.4, 14), 4000)
def tram_good(r):
    """Line 3, always on time. It still smells of floor polish."""
    tram(r, False)
    NOTES["Town_Tram"] = "Same at both ends, runs along z. Front -z. Floor at 0.28 m, the roof and the upper walls towards the camera are Roof, their lit panes Roof_Glow.  Two open doors of 1.5 m in the -x side at z -3.4 and +3.4. Light_Head: white lamps and red tail lights at both ends."


@building("Town_TramWreck", (2.6, 3.4, 14), 4000)
def tram_wreck(r):
    """The one that did not make it back to the depot."""
    tram(r, True)
    NOTES["Town_TramWreck"] = "Same plan as Town_Tram. The south half of the roof is gone."
