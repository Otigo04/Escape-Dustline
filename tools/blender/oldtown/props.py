"""Old Tungelheim: everything that stands in the streets and on the roofs, and the small helpers rooms.py shares.

Seen from (-x, -z) and 50 degrees above, so signs, wares and faces look to -z or -x. Leaves and paint lie 3 cm above the
ground, the paving may be 2 cm thick. Lamps the game switches are meshes of their own (Light_*).
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

from oldtown.kit import *  # noqa: F401,F403
from harvest.kit import _owner  # noqa: F401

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


def splat(r, x, z, rad, key, y, seed, n=8, sx=1.0):
    g = random.Random(seed)
    return flat(r, [([(x + math.cos(2 * math.pi * i / n) * rad * sx * g.uniform(.82, 1.06), z + math.sin(2 * math.pi * i / n) * rad * g.uniform(.82, 1.06)) for i in range(n)], key)], y)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | {
    "b", "bx", "c", "mesh", "rev", "tube", "hoop", "<listcomp>", "<lambda>", "many", "box", "poly", "quad", "bar", "disc", "text"}


def recentre(r):
    """Origin in the middle of the footprint, collision included."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    cx, cy = ((min(p[i] for p in pts) + max(p[i] for p in pts)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= cx
        o.location.y -= cy


def model(name, size, budget, middle=True, **k):
    def deco(fn):
        def run(r):
            fn(r)
            unstick(r)
            if middle:
                recentre(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


# ---------------------------------------------------------------- small things, front to -z

def put(r, x, z, yaw=0.0, y=0.0, rot=None):
    """A place to build on. yaw 90: its front looks to -x."""
    return bev.grp("set", r, (x, y, z), rot_y=yaw, rot=rot)


def boxes(r, items, key):
    """Many plain boxes as one part: [(w, h, d, x, y, z, colour index)], y = foot."""
    if not items:
        return None
    S_ = []
    for w, h, d, x, y, z, k in items:
        ring = lambda q: [(x - w / 2, q, z - d / 2), (x + w / 2, q, z - d / 2), (x + w / 2, q, z + d / 2), (x - w / 2, q, z + d / 2)]
        S_.append((ring(y), ring(y + h), k, k))
    return _from(_hexas(r, S_, key))


def leaves(r, seed, n, X, Z, y=.03, x=0.0, z=0.0, hole=0.0, keys=("leaf", "leaf_l", "leaf_d")):
    """Fallen leaves on the ground, inside an oval of X x Z."""
    g, P = random.Random(seed), []
    for i in range(n):
        a, q = g.uniform(0, 6.28), math.sqrt(g.uniform(hole, 1))
        px, pz, k, w = x + math.cos(a) * q * X, z + math.sin(a) * q * Z, g.uniform(.06, .12), g.uniform(0, 6.28)
        pts = [(px + math.cos(w + t) * k * f, pz + math.sin(w + t) * k * f) for t, f in ((0, 1.1), (1.3, .62), (3.14, .8), (4.9, .62))]
        P.append((pts, g.choice(keys)))
    return flat(r, P, y)


def bottle(r, at, key="green", h=.3, n=6, rad=.045, label=None):
    rev(r, [(0, rad), (h * .55, rad), (h * .72, rad * .4), (h, rad * .4)], at, key, n)
    if label:
        rev(r, [(h * .15, rad * 1.12), (h * .42, rad * 1.12)], at, label, n)


def mug(r, at, key="white", rad=.045, h=.09):
    c(r, rad, h, (at[0], at[1] + h / 2, at[2]), key, 7)
    bx(r, (.05, .05, .014), (at[0] + rad + .012, at[1] + h * .55, at[2]), key)


def plate(r, at, key="white", rad=.12):
    rev(r, [(0, rad * .6), (.022, rad), (.012, rad * .6)], at, key, 9)


def pot(r, at, rad, h, key="tile tile_l", n=8):
    """Flower pot with a rim, earth inside."""
    x, y, z = at
    rev(r, [(0, rad * .68), (h * .78, rad * .92), (h * .78, rad), (h, rad)], at, key, n, tone=lambda k, i: 1 if k > 1 else 0)
    c(r, rad * .86, .02, (x, y + h + .004, z), "soil", n)


def tuft(r, at, n, rad, h, key, seed, w=.035, lean=24):
    """Blades or stalks that grow out of one spot."""
    g = random.Random(seed)
    for i in range(n):
        a = 2 * math.pi * (i + g.uniform(-.3, .3)) / n
        cone(r, (at[0] + math.cos(a) * rad, at[1], at[2] + math.sin(a) * rad), w, h * g.uniform(.75, 1.1), key.split()[i % len(key.split())], 3,
             rot=(math.sin(a) * lean, 0, -math.cos(a) * lean))


def shrub(r, at, radii, key, seed, sub=1, jit=.16):
    return bev.blob("p", radii, at, ms(key), r, seed=seed, subdiv=sub, jit=jit)


def blooms(r, spots, rad, keys, seed=1):
    """Flower heads: flat little drums."""
    g = random.Random(seed)
    for x, y, z in spots:
        rev(r, [(-rad * 1.3, rad * .2), (rad * .15, rad), (rad * .5, 0)], (x, y, z), g.choice(keys.split()), 5)


def crate(r, x, z, w, h, d, yaw=0.0, y=0.0, key="wood wood_d wood_l", lid=True, bands=2):
    """Slatted wooden box: dark core, boards in front."""
    p = put(r, x, z, yaw, y)
    k = key.split()
    bx(p, (w - .05, h - .02, d - .05), (0, h / 2 - .005, 0), k[1])
    B = []
    for i in range(bands):
        hh = (h - .03 * (bands + 1)) / bands
        q = .03 + i * (hh + .03)
        B += [(w, hh, .035, 0, q, e * (d / 2 - .018), (i + (e > 0)) % 2) for e in (-1, 1)] + [(.035, hh, d - .08, e * (w / 2 - .018), q, 0, (i + 1) % 2) for e in (-1, 1)]
    boxes(p, B, k[0] + " " + k[2])
    boxes(p, [(.07, h, .07, e * (w / 2 - .02), 0, q * (d / 2 - .02), 0) for e in (-1, 1) for q in (-1, 1)], k[1])
    if lid:
        n = max(2, round(w / .24))
        boxes(p, [(w / n - .02, .035, d + .02, -w / 2 + w * (i + .5) / n, h, 0, i % 2) for i in range(n)], k[0] + " " + k[2])
    return p


def chair(r, x, z, yaw, key="wood_l", leg="wood_d", y=0.0, rot=None, seat=None, h=.92):
    """Chair for somebody who looks to -z."""
    p = bev.grp("set", r, (x, y, z), rot=rot, rot_y=yaw)
    b(p, (.44, .05, .42), (0, .45, 0), seat or key)
    boxes(p, [(.045, .44, .045, e * .18, 0, -.17, 0) for e in (-1, 1)] + [(.045, h, .045, e * .19, 0, .19, 0) for e in (-1, 1)] + [(.36, .03, .03, 0, .2, -.17, 0)], leg)
    boxes(p, [(.36, .1, .03, 0, h - .13, .19, 0), (.36, .07, .03, 0, h - .32, .19, 0)], key)
    return p


def stool(r, x, z, h=.48, R=.18, key="wood_l", leg="wood_d", y=0.0):
    p = put(r, x, z, 0, y)
    c(p, R, .05, (0, h - .025, 0), key, 9)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        s(p, (math.cos(a) * R * .55, h - .04, math.sin(a) * R * .55), (math.cos(a) * R * .95, 0, math.sin(a) * R * .95), .045, leg)
    return p


def valance(r, x0, x1, y, z, n, drop, keys, ax="z", sg=-1):
    """Scalloped edge of a canopy, one tongue per stripe, seen from both sides."""
    k, P = keys.split(), []
    for i in range(n):
        a, e = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        w = e - a
        pts = [(a, y), (e, y), (e, y - drop * .62), (e - w * .27, y - drop), (a + w * .27, y - drop), (a, y - drop * .62)]
        for q in (-1, 1):
            f = [(u, v, z + q * .008) for u, v in pts] if ax == "z" else [(z + q * .008, v, u) for u, v in pts]
            P.append((f, k[i % 2], (0, 0, q) if ax == "z" else (q, 0, 0)))
    return skin(r, P)


def canopy(r, prof, x0, x1, n, keys, t=.04):
    """Striped cloth along x over a side profile [(y, z)]."""
    X = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    return _from(cloth(r, [[(x, y, z) for y, z in prof] for x in X], keys, lambda i, j: i % 2, t))


def pigeon(r, at, yaw=0.0, key="dove dove_d cream", peck=0):
    p = bev.grp("set", r, at, rot=(peck, 0, 0) if peck and not yaw else None, rot_y=yaw)
    rev(p, [(-.13, .02), (-.05, .075), (.06, .07), (.12, .025)], (0, .1, .0), key, 6, tone=lambda k, i: 1 if k == 0 else 0, rot=(-68, 0, 0))
    ball(p, (0, .2, -.1), .042, "verdigris_d", 5)
    cone(p, (0, .195, -.13), .014, .05, "brass", 3, rot=(-95, 0, 0))
    bx(p, (.07, .015, .13), (0, .075, .15), "dove_d", rot=(8, 0, 0))
    boxes(p, [(.012, .06, .012, e * .025, 0, 0, 0) for e in (-1, 1)], "red_l")


def sack(r, x, z, k=1.0, seed=1, key="cloth cloth_d", y=0.0, yaw=0.0):
    p = put(r, x, z, yaw, y)
    rev(p, [(0, .2 * k), (.12 * k, .25 * k), (.42 * k, .22 * k), (.52 * k, .09 * k), (.62 * k, .13 * k)], (0, 0, 0), key, 7, tone=lambda i, j: 1 if i == 3 or (j + seed) % 4 == 0 else 0)
    return p


def bike(r, x, z, yaw, key, basket=False, rot=None):
    """Bicycle along z, front wheel to -z."""
    p = bev.grp("set", r, (x, 0, z), rot=rot, rot_y=yaw)
    for q in (-.52, .52):
        hoop(p, .32, .022, (0, .34, q), "black", 11, 3, "x")
        for i in range(3):
            a = math.pi * i / 3 + .3
            s(p, (0, .34 + math.cos(a) * .31, q + math.sin(a) * .31), (0, .34 - math.cos(a) * .31, q - math.sin(a) * .31), .012, "steel")
        c(p, .035, .08, (0, .34, q), "steel_d", 5, "x")
    fr = ((0, .34, .52), (0, .36, .08), (0, .82, .2), (0, .78, -.34), (0, .34, -.52))
    for i, j in ((0, 1), (0, 2), (1, 2), (1, 3), (2, 3), (3, 4)):
        s(p, fr[i], fr[j], .035, key)
    s(p, fr[3], (0, 1.0, -.29), .035, "steel")
    tube(p, [(-.27, .98, -.12), (-.2, 1.0, -.28), (.2, 1.0, -.28), (.27, .98, -.12)], .018, "steel_d", 4)
    s(p, fr[2], (0, .92, .23), .03, "steel")
    b(p, (.15, .06, .27), (0, .94, .24), "leather")
    c(p, .09, .02, (.03, .36, .08), "steel_d", 7, "x")
    bx(p, (.26, .025, .08), (0, .3, .02), "black")
    if basket:
        rev(p, [(.8, .1), (.98, .15), (.96, .13), (.84, .09)], (0, 0, -.5), "wood_l wood_d", 7, tone=lambda k, i: i % 2)
        s(p, (0, .86, -.4), (0, .86, -.3), .03, "steel_d")
    else:
        bx(p, (.1, .025, .34), (0, .73, .52), "steel_d")
        for e in (-1, 1):
            s(p, (e * .035, .72, .6), (e * .035, .36, .53), .02, "steel_d")
    return p


BULL = [[(-.42, .02), (-.5, .22), (-.36, .46), (-.14, .54), (.1, .4), (.38, .36), (.46, .24), (.42, .02), (.46, -.18), (.4, -.42), (.3, -.42), (.33, -.2), (.22, -.02), (-.08, -.04),
         (-.14, -.22), (-.12, -.42), (-.22, -.42), (-.27, -.2), (-.3, -.02)],
        [(-.42, .3), (-.62, .28), (-.8, -.04), (-.78, -.16), (-.66, -.17), (-.42, .04)], [(-.62, .3), (-.46, .32), (-.38, .5), (-.44, .68), (-.58, .78), (-.52, .58), (-.54, .46)], [(-.7, .12), (-.62, .3), (-.8, .32), (-.9, .42), (-.92, .62), (-1.04, .44), (-1.0, .24), (-.86, .14)],
        bar(.42, .33, .6, .5, .035), bar(.6, .5, .66, .34, .05)]


def bull(k, x=0.0, y=0.0):
    """The bull of the town arms, looking left."""
    return [[(x + u * k, y + v * k) for u, v in p] for p in BULL]


# ================================================================ the street

@model("Town_Track_8", (8, .06, 3.1), 1200, middle=False)
def track(r):
    """Two grooved rails in setts, runs along x and repeats every 8 m."""
    g = random.Random(4)
    Z = 1.42
    b(r, (8, .04, 2 * Z - .1), (0, 0, 0), "cobble_d")
    P, G = [], .022
    rows = [(-1.42, -1.12), (-1.12, -.82), (-.62, -.31), (-.31, 0), (0, .31), (.31, .62), (.82, 1.12), (1.12, 1.42)]
    for j, (z0, z1) in enumerate(rows):
        n = 16
        off = .5 if j % 2 else 0
        seam = g.choice(("cobble", "cobble_l"))
        for i in range(-1 if off else 0, n):
            x0, x1 = -4 + 8 * (i + off) / n, -4 + 8 * (i + off + 1) / n
            k = seam if x0 < -4 or x1 > 4 else g.choice(("cobble", "cobble", "cobble_l", "cobble_d", "stone_d"))
            if k == "cobble_d" and g.random() < .5:
                k = "cobble"
            a0, a1 = (x0 + G if x0 > -4.001 else -4), (x1 - G if x1 < 4.001 else 4)
            q0, q1 = z0 + G, z1 - G
            if j == 0:
                q0 -= .12 if i % 2 else 0
            if j == len(rows) - 1:
                q1 += .12 if i % 2 else 0
            P.append((rect(a0, a1, q0, q1), k))
    flat(r, P, .034)
    # rails: head, groove, guard; no ends, the next piece goes on
    for e in (-1, 1):
        z = e * .72
        flat(r, [(rect(-4, 4, z - .085, z - .02), "steel"), (rect(-4, 4, z - .02, z + .025), "black"), (rect(-4, 4, z + .025, z + .085), "steel_d")], .055)
        skin(r, [([(-4, .055, z + q), (4, .055, z + q), (4, .0, z + q), (-4, .0, z + q)], "steel_d", (0, 0, q)) for q in (-.085, .085)])
    for x in (-2.6, 1.4):                      # tie bars that show where setts are missing
        flat(r, [(rect(x - .05, x + .05, -.6, .6), "rust")], .044)
    leaves(r, 6, 26, 3.5, 1.25, .066)
    NOTES["Town_Track_8"] = "Along x, joins itself every 8 m. Rails at z -0.72 and +0.72, no collision. Setts at 0.034 m, rails at 0.055 m."


@model("Town_Lantern", (1.13, 4.35, .93), 900)
def lantern(r):
    """Cast iron, one lamp, one basket of geraniums somebody still waters."""
    lamp = group(r, "Light_Lamp")
    for y, R, h, k in ((.09, .33, .18, "iron"), (.27, .25, .2, "iron_l"), (.62, .19, .5, "iron")):
        c(r, R, h, (0, y, 0), k, 8)
    rev(r, [(.84, .17), (.95, .22), (1.02, .11), (1.1, .085), (2.3, .07), (3.05, .055)], (0, 0, 0), "iron iron_l", 8, tone=lambda k, i: 1 if k == 1 or (k > 2 and i % 2) else 0)
    for y in (1.75, 2.62):
        rev(r, [(y - .06, .06), (y, .105), (y + .06, .06)], (0, 0, 0), "brass", 8)
    s(r, (-.34, 2.78, 0), (.34, 2.78, 0), .045, "iron")                          # rest for the ladder
    for e in (-1, 1):
        ball(r, (e * .36, 2.78, 0), .05, "brass", 6)
    # lantern
    c(r, .17, .07, (0, 3.08, 0), "iron", 8)
    rev(lamp, [(3.13, .12), (3.62, .2)], (0, 0, 0), "glow_window", 6)
    for i in range(6):
        a = 2 * math.pi * i / 6
        s(r, polar(.13, a, 3.1), polar(.215, a, 3.66), .032, "iron")
    rev(r, [(3.62, .215), (3.68, .27), (3.86, .15), (3.93, .16), (4.1, .05)], (0, 0, 0), "verdigris_d verdigris", 6, tone=lambda k, i: 1 if k in (1, 3) else 0)
    rev(r, [(4.08, .03), (4.16, .06), (4.22, .02), (4.35, 0)], (0, 0, 0), "brass", 6)
    # basket on a scroll
    tube(r, [(0, 2.3, 0), (-.2, 2.46, -.1), (-.44, 2.42, -.2), (-.46, 2.3, -.21)], .022, "iron_l", 4)
    rev(r, [(1.86, .06), (2.0, .19), (2.1, .2)], (-.46, 0, -.21), "wood_d", 7)
    for e in (0, 2.1, 4.2):
        s(r, (-.46 + math.cos(e) * .19, 2.08, -.21 + math.sin(e) * .19), (-.46, 2.32, -.21), .012, "iron")
    shrub(r, (-.46, 2.11, -.21), (.24, .13, .24), "ivy_d ivy ivy", 3)
    blooms(r, [(-.6, 2.23, -.3), (-.42, 2.24, -.33), (-.39, 2.22, -.17), (-.56, 2.25, -.1), (-.65, 2.13, -.18), (-.46, 2.12, -.45)], .062, "red_l salmon", 5)
    # enamel plate with the number
    b(r, (.2, .14, .02), (0, 1.42, -.095), "blue_d", bevel=0)
    text(r, "17", (0, 1.42, -.105), (0, 0, -1), .045, "white", .24, .012)
    leaves(r, 3, 9, .42, .36)
    col(r, "Post", (.45, 4, .45), (0, 2, 0))
    NOTES["Town_Lantern"] = "Light_Lamp is the glass at y 3.4."


@model("Town_Awning", (4.6, 3.35, 2.75), 1200)
def awning(r):
    """Market awning on the wall behind it (+z). Soft enough to land on."""
    p = pivot(r, "Anim_Cloth", (0, 0, 0))
    W = 2.12
    prof = [(3.2, 1.2), (3.0, .5), (2.78, -.2), (2.52, -.95), (2.42, -1.2)]
    canopy(p, prof, -W, W, 12, "awning_r awning_w", .05)
    valance(p, -W, W, 2.41, -1.215, 12, .26, "awning_r awning_w")
    # patches: others have jumped before you
    skin(p, [([(-.62, 2.99 + .05 * (.2) + .03, .52), (-.12, 3.03, .52), (-.1, 2.86, .02), (-.6, 2.86, .02)], "dove", (0, 1, -.3))])
    b(r, (4.5, .2, .2), (0, 3.2, 1.27), "timber_d timber timber_l", bevel=0)
    s(r, (-W, 2.38, -1.17), (W, 2.38, -1.17), .06, "iron")
    for e in (-1, 1):
        X = e * (W - .06)
        s(r, (X, 3.12, 1.2), (X, 2.36, -1.17), .05, "iron")
        s(r, (X, 1.75, 1.3), (X, 2.6, -.4), .05, "iron")
        s(r, (X, 0, 1.3), (X, 3.15, 1.3), .09, "timber")
        c(r, .045, 2.36, (X, 1.2, -1.17), "iron_l", 7)
        crate(r, X, -1.1, .42, .36, .42, key="timber timber_d timber_l", lid=False)
        c(r, .14, .04, (X, .37, -1.17), "soil", 6)
        shrub(r, (X, .48, -1.1), (.2, .16, .2), "ivy_d ivy ivy", 4 + e)
        blooms(r, [(X - .1, .58, -1.17), (X + .08, .59, -1.04), (X + .1, .53, -1.2), (X - .11, .54, -1.02)], .06, "leaf_l salmon", 3)
        col(r, "Pole", (.4, 2.4, .4), (X, 1.2, -1.1))
    # string of bulbs that nobody lights
    pts = sag((-W + .06, 2.3, -1.17), (W - .06, 2.3, -1.17), .16, 7)
    rope(r, pts, .02, "black")
    for q in pts[1:-1]:
        ball(r, (q[0], q[1] - .04, q[2]), .045, "brass_l", 5)
    NOTES["Town_Awning"] = "Wall side +z (back at z 1.37), falls to -z. Anim_Cloth at the origin is the whole cloth: squash it along y for the bounce. Top of the cloth in the middle 2.85 m. Only the two poles are solid."


def _fruit(r, x, z, w, d, y, keys, seed, R=.075, tilt=0.0, nx=3, nz=2):
    g = random.Random(seed)
    for i in range(nx):
        for j in range(nz):
            q = (j + .5) / nz - .5
            rev(r, [(-R * .5, R * .7), (R * .35, R), (R, 0)], (x + w * ((i + .5) / nx - .5) + g.uniform(-.01, .01), y + q * d * tilt + g.uniform(0, .02), z + q * d), g.choice(keys.split()), 5)


def _stallframe(r, W, D, H0, H1, key="timber"):
    """Four posts and the rails the cloth lies on."""
    for e in (-1, 1):
        for z, h in ((-D, H0), (D, H1)):
            s(r, (e * W, 0, z), (e * W, h, z), .08, key)
    for z, h in ((-D, H0), (D, H1)):
        s(r, (-W, h - .04, z), (W, h - .04, z), .06, key)


@model("Town_Stall_A", (3.1, 2.7, 2.3), 1200)
def stall_a(r):
    """Fruit and vegetables: the autumn that nobody came to buy."""
    _stallframe(r, 1.45, .85, 2.16, 2.16)
    s(r, (-1.45, 2.64, 0), (1.45, 2.64, 0), .06, "timber")
    for e in (-1, 1):
        s(r, (e * 1.45, 2.14, -.85), (e * 1.45, 2.66, 0), .05, "timber")
        s(r, (e * 1.45, 2.14, .85), (e * 1.45, 2.66, 0), .05, "timber")
    canopy(r, [(2.18, -.95), (2.68, 0), (2.1, 1.1)], -1.55, 1.55, 9, "green awning_w")
    valance(r, -1.55, 1.55, 2.17, -.96, 9, .2, "green awning_w")
    b(r, (2.8, .06, .8), (0, .82, -.52), "wood_d wood wood_l", bevel=0)
    b(r, (2.7, .8, .5), (0, .41, -.5), "timber_d", bevel=0)
    skin(r, [([(-1.35 + i * .45, .06, -.762), (-.93 + i * .45, .06, -.762), (-.93 + i * .45, .76, -.762), (-1.35 + i * .45, .76, -.762)], ("wood", "wood_l", "wood")[i % 3], (0, 0, -1)) for i in range(6)])
    for i, (k, n) in enumerate((("red_l red", 1), ("leaf leaf_l", 2), ("ivy grass", 4))):
        p = bev.grp("set", r, (-.93 + i * .93, .98, -.66), rot=(-20, 0, 0))
        bx(p, (.8, .1, .68), (0, 0, 0), "wood_d")
        boxes(p, [(.84, .17, .035, 0, -.04, e * .34, 0) for e in (-1, 1)] + [(.035, .17, .66, e * .41, -.04, 0, 0) for e in (-1, 1)], "wood_l")
        _fruit(p, 0, 0, .74, .6, .08, k, n, .115)
    # pumpkins in front, scale, price board
    for x, z, R in ((-1.12, -1.08, .22), (-.68, -1.02, .16)):
        rev(r, [(0, R * .5), (R * .4, R), (R * .95, R * .92), (R * 1.25, R * .3)], (x, 0, z), "leaf leaf_d", 9, tone=lambda k, i: i % 2)
        s(r, (x, R * 1.2, z), (x + .03, R * 1.55, z), .035, "ivy_d")
    sack(r, 1.0, .55, 1.0, 2)
    b(r, (.5, .36, .03), (.75, .3, -.775), "timber_d")
    text(r, "APPLES", (.75, .32, -.79), (0, 0, -1), .05, "cream", .24, .014)
    s(r, (.35, 2.64, 0), (.35, 1.9, 0), .014, "steel")
    rev(r, [(0, .03), (.05, .13), (.04, .02)], (.35, 1.88, 0), "brass", 7)
    leaves(r, 8, 14, 1.3, 1.0)
    col(r, "Counter", (2.9, 1.1, .85), (0, .55, -.52))
    for e in (-1, 1):
        col(r, "Post", (.12, 2.1, .12), (e * 1.45, 1.05, .85))
    NOTES["Town_Stall_A"] = "Counter to -z, the trader stands at z +0.5."


@model("Town_Stall_B", (3.1, 2.6, 2.1), 1200)
def stall_b(r):
    """Flea market: a gramophone, books, a bird cage and somebody's portrait."""
    _stallframe(r, 1.45, .9, 2.1, 2.52)
    for e in (-1, 1):
        s(r, (e * 1.45, 2.07, -.9), (e * 1.45, 2.49, .9), .05, "timber")
    canopy(r, [(2.06, -1.06), (2.24, -.35), (2.4, .35), (2.57, 1.02)], -1.55, 1.55, 9, "dove awning_w")
    valance(r, -1.55, 1.55, 2.05, -1.07, 9, .2, "dove awning_w")
    b(r, (2.85, .07, 1.0), (0, .8, -.2), "wood_d wood wood_l", bevel=0)
    for e in (-1, 1):
        for q in (-.6, .2):
            s(r, (e * 1.25, 0, q), (e * 1.25, .78, q), .07, "wood_d")
    # red cloth over the front of the table
    skin(r, [([(-1.0, .85, -.75), (.5, .85, -.75), (.5, .85, .15), (-1.0, .85, .15)], "velvet", (0, 1, 0)),
             ([(-1.0, .85, -.75), (-.25, .85, -.75), (-.25, .34, -.75), (-.62, .46, -.75), (-1.0, .36, -.75)], "velvet", (0, 0, -1)),
             ([(-.25, .85, -.75), (.5, .85, -.75), (.5, .4, -.75), (.12, .48, -.75), (-.25, .34, -.75)], "velvet_d", (0, 0, -1))])
    # gramophone
    b(r, (.36, .17, .36), (-.72, .93, -.25), "timber_d timber timber_l", bevel=0)
    c(r, .15, .025, (-.72, 1.03, -.25), "black", 10)
    h = bev.grp("set", r, (-.7, 1.0, -.14), rot=(-58, 28, 0))
    rev(h, [(0, .02), (.22, .05), (.38, .13), (.46, .25), (.42, .16), (.24, .03)], (0, 0, 0), "brass brass_l", 9, tone=lambda k, i: i % 2)
    # books in a row and one open, bird cage, candlestick, clock
    g = random.Random(5)
    x, B = -.2, []
    while x < .42:
        w = g.uniform(.05, .08)
        B.append((w - .006, g.uniform(.22, .3), .2, x + w / 2, .85, -.1, g.randrange(4)))
        x += w
    boxes(r, B, "red green blue_d mustard_d")
    b(r, (.3, .03, .22), (.12, .87, -.5), "paper", rot_y=14)
    rev(r, [(0, .17), (.05, .17), (.05, .15)], (.78, .84, -.2), "brass", 8)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(r, (.78 + math.cos(a) * .15, .88, -.2 + math.sin(a) * .15), (.78 + math.cos(a) * .15, 1.16, -.2 + math.sin(a) * .15), .012, "brass")
    rev(r, [(1.16, .16), (1.28, .1), (1.33, 0)], (.78, 0, -.2), "brass_l brass", 8, tone=lambda k, i: i % 2)
    for i, (q, z) in enumerate(((1.12, -.42), (1.24, -.2))):
        rev(r, [(0, .06), (.03, .02), (.2 + .06 * i, .018), (.23 + .06 * i, .045), (.26 + .06 * i, .02), (.36 + .06 * i, .02)], (q, .84, z), "brass", 6)
    # portrait that leans on the table, chest, chair
    p = bev.grp("set", r, (.98, .36, -.86), rot=(-12, 0, 0))
    b(p, (.6, .72, .05), (0, 0, 0), "brass", bevel=0)
    art(p, (0, 0, -.025), (0, 0, -1), [rc(0, 0, .46, .58)], "sage_d", .012)
    art(p, (0, 0, -.025), (0, 0, -1), [dsc(0, .07, .1, 9, 1.2), [(-.18, -.28), (.18, -.28), (.12, -.08), (-.12, -.08)], bar(-.11, .19, .11, .19, .07)], "cream blue_d black", .022, tones=[0, 1, 2])
    crate(r, -1.0, .55, .7, .42, .45, 6, key="timber timber_d timber_l")
    chair(r, .7, .75, 170, "wood_l")
    leaves(r, 9, 12, 1.4, .95)
    col(r, "Table", (2.9, 1.1, 1.1), (0, .55, -.2))
    for e in (-1, 1):
        col(r, "Post", (.12, 2.4, .12), (e * 1.45, 1.2, .9))


@model("Town_Stall_C", (2.8, 3.15, 2.75), 1200)
def stall_c(r):
    """Roasted nuts from the festival. The nutcracker on the counter has opinions."""
    n, R = 12, 1.42
    q = lambda k, y, off=0: [polar(k, 2 * math.pi * (i + .5) / n, y) for i in range(n)]
    P = []
    for i in range(n):
        j, k = (i + 1) % n, ("awning_r", "awning_w")[i % 2]
        for lo, hi in ((q(R, 2.1), q(R * .5, 2.6)), (q(R * .5, 2.6), q(.05, 3.0))):
            f = [lo[i], lo[j], hi[j], hi[i]]
            mid = sum((Vector(v) for v in f), Vector()) / 4
            P.append((f, k, (mid.x, .8, mid.z)))
        a, e = Vector(q(R, 2.1)[i]), Vector(q(R, 2.1)[j])
        f = [tuple(a), tuple(e), tuple(e - Vector((0, .15, 0))), tuple((a + e) / 2 - Vector((0, .25, 0))), tuple(a - Vector((0, .15, 0)))]
        P += [(f, k, (a.x + e.x, 0, a.z + e.z)), (f, k, (-a.x - e.x, 0, -a.z - e.z))]
        P.append(([q(R, 2.09)[i], q(R, 2.09)[j], (0, 2.7, 0)], "awning_w", (0, -1, 0)))
    skin(r, P)
    c(r, .05, 3.05, (0, 1.5, .0), "timber", 7)
    ball(r, (0, 3.05, 0), .1, "brass", 7)
    # round counter, open at the back
    N = 9
    A = [math.radians(-90 + (i - N / 2) * 27) for i in range(N + 1)]
    F = []
    for i in range(N):
        a, e = A[i], A[i + 1]
        o = lambda k, t, y: polar(k, t, y)
        cc = (math.cos((a + e) / 2), 0, math.sin((a + e) / 2))
        F += [([o(1.06, a, 0), o(1.06, e, 0), o(1.06, e, .86), o(1.06, a, .86)], ("mustard", "red")[i % 2], cc),
              ([o(.95, a, 0), o(.95, e, 0), o(.95, e, .86), o(.95, a, .86)], "timber_d", (-cc[0], 0, -cc[2])),
              ([o(.78, a, .93), o(.78, e, .93), o(1.16, e, .93), o(1.16, a, .93)], "wood_l", (0, 1, 0)),
              ([o(1.16, a, .85), o(1.16, e, .85), o(1.16, e, .93), o(1.16, a, .93)], "wood", cc),
              ([o(.78, a, .85), o(.78, e, .85), o(1.16, e, .85), o(1.16, a, .85)], "wood_d", (0, -1, 0)),
              ([o(.78, a, .85), o(.78, e, .85), o(.78, e, .93), o(.78, a, .93)], "wood", (-cc[0], 0, -cc[2]))]
    skin(r, F, held=False)
    # copper pan with nuts, paper cones, nutcracker
    rev(r, [(0, .2), (.1, .3), (.13, .3), (.05, .1)], (-.55, .92, -.78), "bronze brass", 10, tone=lambda k, i: 1 if k == 1 else 0)
    _fruit(r, -.55, -.78, .3, .26, 1.0, "bronze leaf_d wood", 3, .06, nx=3, nz=2)
    for i, x in enumerate((.32, .5, .68)):
        rev(r, [(0, .015), (.2, .07), (.17, .02)], (x, .93, -.86 + i * .1), "paper cream", 6, tone=lambda k, j: j % 2)
    p = put(r, 0, -.93, 0, .92)
    bx(p, (.2, .05, .16), (0, .025, 0), "timber")
    boxes(p, [(.07, .16, .08, e * .045, .05, 0, 0) for e in (-1, 1)], "white")
    b(p, (.19, .19, .12), (0, .3, 0), "red", bevel=0)
    b(p, (.15, .15, .13), (0, .47, 0), "cream", bevel=0)
    bx(p, (.12, .045, .02), (0, .42, -.07), "white")
    c(p, .09, .13, (0, .6, 0), "black", 8)
    boxes(p, [(.06, .17, .06, e * .118, .21, 0, 0) for e in (-1, 1)], "red_d")
    art(p, (0, .49, -.065), (0, 0, -1), [dsc(-.035, .01, .015, 5), dsc(.035, .01, .015, 5), rc(0, -.035, .11, .02)], "black", .011)
    # sign around the front
    b(r, (.95, .3, .04), (0, .5, -1.09), "timber_d", bevel=0)
    text(r, "NUTS", (0, .5, -1.11), (0, 0, -1), .11, "brass_l", .24, .013)
    sack(r, .62, .5, .95, 5)
    sack(r, .25, .74, .8, 6)
    g = random.Random(3)
    for i in range(6):                         # walnuts that rolled away
        ball(r, (-1.2 + g.uniform(-.2, .3), .04, -.6 + g.uniform(-.6, .5)), .045, "bronze", 5)
    leaves(r, 5, 10, 1.3, 1.3)
    col(r, "Counter", (2.0, 1.1, 1.2), (0, .55, -.45))
    NOTES["Town_Stall_C"] = "Round tent, counter to -z, open at +z."


@model("Town_CafeSet", (3, 2.45, 3), 1200)
def cafe(r):
    """One coffee drunk, one not."""
    c(r, .3, .05, (0, .025, 0), "iron", 10)
    c(r, .045, .72, (0, .38, 0), "iron_l", 7)
    c(r, .47, .045, (0, .75, 0), "cream cream_d", 12, tone=lambda f: 0 if f.normal.y > .5 else 1)
    hoop(r, .475, .018, (0, .75, 0), "brass", 12, 3)

    def bistro(x, z, yaw, rot=None, y=0.0, k="green"):
        p = bev.grp("set", r, (x, y, z), rot=rot, rot_y=yaw)
        c(p, .21, .04, (0, .45, 0), "wood_l", 9)
        for e in (-1, 1):
            s(p, (e * .13, .44, -.12), (e * .19, 0, -.2), .03, k)
            tube(p, [(e * .2, 0, .22), (e * .17, .45, .16), (e * .17, .84, .22), (0, .93, .24)], .017, k, 4)
        s(p, (-.17, .68, .2), (.17, .68, .2), .06, "wood_l", .03)
        return p
    bistro(-.86, -.1, -96)
    bistro(.35, .86, 160)
    bistro(.75, -.75, 0, rot=(88, 40, 0), y=.21)                 # fallen
    # parasol in the middle of the table
    X, Z = .75, .75
    b(r, (.5, .12, .5), (X, .06, Z), "stone_d stone stone_l", bevel=0)
    c(r, .03, 2.4, (X, 1.2, Z), "wood", 6)
    n, R = 10, 1.12
    P = []
    a = [2 * math.pi * i / n + .3 for i in range(n)]
    for i in range(n):
        j, k = (i + 1) % n, ("awning_r", "awning_w")[i % 2]
        mid = polar(1, (a[i] + a[i] + 2 * math.pi / n) / 2)
        P += [([polar(R, a[i], 2.0), polar(R, a[j], 2.0), polar(R * .5, a[j], 2.26), polar(R * .5, a[i], 2.26)], k, (mid[0] * .3, 1, mid[2] * .3)),
              ([polar(R * .5, a[i], 2.26), polar(R * .5, a[j], 2.26), (0, 2.38, 0)], k, (mid[0] * .3, 1, mid[2] * .3)),
              ([polar(R, a[i], 1.99), polar(R, a[j], 1.99), (0, 2.34, 0)], "cream_d", (0, -1, 0))]
        for q in (1, -1):
            P.append(([polar(R, a[i], 2.0), polar(R, a[j], 2.0), polar(R, a[j], 1.87), polar(R, a[i], 1.87)], k, (mid[0] * q, 0, mid[2] * q)))
    skin(r, [([(x + X, y, z + Z) for x, y, z in f], k, w) for f, k, w in P])
    ball(r, (X, 2.42, Z), .045, "brass", 6)
    for x, z in ((-.28, -.1), (.2, .24)):
        plate(r, (x, .772, z), "white", .09)
        mug(r, (x, .785, z), "white")
    b(r, (.3, .02, .2), (.12, .783, -.24), "paper", rot_y=20)
    art(r, (.12, .793, -.24), (0, 1, 0), [bar(-.1, .05, .1, .05, .02), bar(-.1, 0, .1, 0, .012), bar(-.1, -.04, .06, -.04, .012)], "black", .012, (.3, 0, 1))
    leaves(r, 7, 16, 1.2, 1.2, .03, hole=.1)
    col(r, "Table", (1.0, .8, 1.0), (0, .4, 0))


@model("Town_PosterColumn", (1.75, 3.9, 1.75), 1200)
def poster_column(r):
    """The festival, the opera, and a notice that came too late."""
    n, R = 10, .68
    c(r, .84, .16, (0, .08, 0), "stone_d", n)
    rev(r, [(.16, .77), (.42, .74), (.5, R)], (0, 0, 0), "green_d green", n, tone=lambda k, i: 1 if k == 1 else 0)
    c(r, R, 2.3, (0, 1.6, 0), "cream_d", n)
    rev(r, [(2.72, R), (2.78, .78), (2.9, .82), (2.96, .86), (3.02, .86), (3.12, .7), (3.36, .5), (3.52, .18), (3.6, .12)], (0, 0, 0), "green_d green verdigris verdigris_d", n,
        tone=lambda k, i: (0, 1, 0, 1, 2 + i % 2, 2 + i % 2, 2 + (i + 1) % 2, 3)[min(k, 7)])
    rev(r, [(3.58, .06), (3.68, .11), (3.76, .04), (3.9, 0)], (0, 0, 0), "brass", 7)
    ap = R * math.cos(math.pi / n)
    w = 2 * R * math.sin(math.pi / n) - .03
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        p = bev.grp("set", r, polar(ap, a), rot_y=math.degrees(-a) - 90)
        N = (0, 0, -1)
        side = ((math.degrees(a) + 135) % 360 + 180) % 360 - 180                # 0: straight to the camera
        j = i % 5
        if j == 0 or abs(side) < 10:                                            # the strong man
            art(p, (0, 1.95, 0), N, [rc(0, 0, w, 1.16)], "mustard")
            art(p, (0, 2.02, 0), N, bull(.23, .02), "red_d", .024)
            text(p, "BULL", (0, 2.4, 0), N, .058, "red_d", .26, .024)
            text(p, "NUSS", (0, 1.6, 0), N, .058, "red_d", .26, .024)
            art(p, (0, .97, 0), N, [rc(0, 0, w, .62)], "paper")
            art(p, (0, .97, 0), N, [bar(-.13, .2 - k * .09, (.13, .1, .13, .04, .12)[k], .2 - k * .09, .03) for k in range(5)], "black", .022)
        elif j in (1, 3):                                                       # opera
            art(p, (0, 1.75, 0), N, [[(-w / 2, -.7), (w / 2, -.6), (w / 2, .7), (-w / 2, .7)]], "velvet")
            art(p, (0, 1.82, 0), N, [dsc(0, 0, .13, 10), [(-.13, -.32), (.13, -.32), (.03, -.1), (-.03, -.1)]], "cream", .024)
            text(p, "OPERA", (0, 2.3, 0), N, .045, "brass_l", .24, .024)
            art(p, (.0, 1.3, 0), N, [bar(-.12, 0, .12, 0, .04), bar(-.08, -.09, .08, -.09, .03)], "brass_l", .024)
        elif j == 2:                                                            # the notice
            art(p, (0, 1.95, 0), N, [rc(0, 0, w, 1.0)], "white")
            art(p, (0, 2.32, 0), N, [rc(0, 0, w, .22)], "red")
            text(p, "LEAVE", (0, 2.32, 0), N, .045, "white", .24, .024)
            art(p, (0, 1.95, 0), N, [bar(-.13, .16 - k * .1, (.13, .13, .08, .13, .02)[k], .16 - k * .1, .03) for k in range(5)], "black", .022)
            art(p, (0, 1.0, 0), N, [[(-w / 2, -.4), (w / 2, -.4), (w / 2, .22), (.02, .33), (-w / 2, .26)]], "dove")
            art(p, (0, .94, 0), N, [star(0, 0, .12)], "cream", .024)
        else:                                                                   # torn
            art(p, (0, 1.6, 0), N, [[(-w / 2, -.9), (.05, -.95), (w / 2, -.5), (w / 2, .85), (-w / 2, .85)]], "sage")
            art(p, (0, 2.0, 0), N, [heart(0, 0, .12)], "red_l", .024)
            text(p, "DANCE", (0, 2.3, 0), N, .045, "timber_d", .24, .024)
    leaves(r, 4, 14, .85, .85, hole=.8)
    col(r, "Column", (1.4, 3.2, 1.4), (0, 1.6, 0))


@model("Town_Bench", (1.89, .95, .9), 800)
def bench(r):
    """Umbrella, hat, a bag of bread for the pigeons."""
    for e in (-1, 1):
        x = e * .78
        tube(r, [(x, 0, -.3), (x, .4, -.27), (x, .42, .16), (x, .02, .32)], .032, "iron", 4)
        tube(r, [(x, .4, .12), (x, .92, .3)], .03, "iron", 4)
        tube(r, [(x, .4, -.24), (x, .64, -.26), (x, .66, .12), (x, .64, .18)], .024, "iron_l", 4)
    for i in range(4):
        b(r, (1.85, .045, .1), (0, .46, -.24 + i * .125), ("wood", "wood_l", "wood", "wood_d")[i], bevel=0)
    for i in range(3):
        b(r, (1.85, .1, .035), (0, .6 + i * .14, .175 + i * .052), ("wood_l", "wood", "wood_l")[i], bevel=0, rot=(20, 0, 0))
    rev(r, [(0, .17), (.02, .17), (.025, .1), (.12, .09), (.15, .05)], (.55, .483, -.06), "timber velvet", 9, tone=lambda k, i: 1 if k == 2 else 0)
    rev(r, [(0, .015), (.1, .02), (.6, .05), (.64, .02)], (-.95, .06, -.34), "blue_d blue", 6, tone=lambda k, i: i % 2, rot=(12, 0, -14))
    tube(r, [(-.815, .6, -.23), (-.77, .77, -.2), (-.71, .8, -.19), (-.68, .74, -.19)], .016, "wood_l", 4)
    rev(r, [(0, .07), (.17, .08), (.15, .05)], (-.32, .48, -.08), "paper", 6)
    _fruit(r, -.05, -.38, .3, .14, .03, "brass_l cream", 4, .025, nx=3, nz=1)
    pigeon(r, (.28, .02, -.42), 60)
    leaves(r, 12, 12, .85, .42)
    col(r, "Bench", (1.8, .9, .6), (0, .45, .02))


@model("Town_Planter", (1.35, 1.6, 1.35), 800)
def planter(r):
    """Stone tub with a clipped box tree and asters around it."""
    b(r, (1.2, .12, 1.2), (0, .06, 0), "stone_d stone stone_l", bevel=0)
    b(r, (1.04, .46, 1.04), (0, .34, 0), "stone_d stone stone_l", bevel=.05)
    b(r, (1.2, .13, 1.2), (0, .6, 0), "stone_d stone_l stone_l", bevel=.03)
    b(r, (.98, .03, .98), (0, .672, 0), "soil", bevel=0)
    for n, at in (((0, 0, -1), (0, .34, -.52)), ((-1, 0, 0), (-.52, .34, 0))):   # town arms
        art(r, at, n, [rc(0, 0, .8, .32)], "stone_d")
        art(r, at, n, bull(.2, .03, -.01), "stone_l", .024)
    c(r, .04, .4, (0, .8, 0), "timber", 6)
    bev.blob("p", (.4, .4, .4), (0, 1.2, 0), ms("ivy_d ivy grass"), r, seed=4, jit=.06)
    g = random.Random(2)
    pts = []
    for i in range(11):
        a = 2 * math.pi * i / 11
        pts.append((math.cos(a) * g.uniform(.34, .42), .79 + g.uniform(-.03, .05), math.sin(a) * g.uniform(.34, .42)))
        cone(r, (pts[-1][0], .67, pts[-1][2]), .1, .16, "ivy_d", 4)
    blooms(r, pts, .075, "salmon velvet leaf_l salmon", 3)
    leaves(r, 2, 10, .66, .66, hole=.75)
    col(r, "Tub", (1.2, 1.0, 1.2), (0, .5, 0))


@model("Town_Linden", (5.3, 6.6, 5.2), 900)
def linden(r):
    """Half of its leaves already lie on the pavement."""
    cr = group(r, "Crown")
    bev.loft("p", [(0, .34, 0, 0), (.35, .23, .02, 0), (1.5, .19, .06, .03), (2.6, .17, .02, .05), (3.6, .12, -.05, 0)], (0, 0, 0), m("timber"), r, 7)
    for i, (p, w) in enumerate((((1.25, 3.7, .3), .1), ((-1.2, 3.6, -.45), .11), ((.1, 3.9, 1.2), .09), ((.1, 3.6, -1.25), .09))):
        s(r, (.03, 2.1 + .14 * i, .04), p, w, "timber")
    for i, (x, y, z, R, h) in enumerate(((0, 4.5, .1, 1.55, 1.35), (1.35, 4.0, .35, 1.15, .95), (-1.4, 3.95, -.4, 1.2, .95), (.1, 4.0, 1.4, 1.1, .9), (.15, 3.85, -1.45, 1.1, .9), (-.2, 5.6, -.1, 1.05, .92))):
        bev.blob("p", (R, h, R), (x, y, z), ms(("leaf_d leaf leaf_l", "leaf_d mustard_d mustard", "leaf_d leaf leaf_l")[i % 3]), cr, seed=20 + i, jit=.2)
    # iron grate around the foot
    flat(r, [([polar(.62, a, 0)[::2] for a in [2 * math.pi * k / 10 for k in range(10)]], "soil")], .03)
    hoop(r, .66, .035, (0, .03, 0), "iron", 10, 4)
    for i in range(10):
        a = 2 * math.pi * (i + .5) / 10
        flat(r, [([(math.cos(a + e) * k, math.sin(a + e) * k) for k, e in ((.35, -.05), (.64, -.03), (.64, .03), (.35, .05))], "iron_l")], .042)
    leaves(r, 11, 60, 2.2, 2.2, .054, hole=.1)
    col(r, "Trunk", (.55, 2.6, .55), (0, 1.3, 0))
    NOTES["Town_Linden"] = "Crown is a mesh of its own (fades), from 2.9 m up; the trunk is solid."


@model("Town_Dovecote", (1.76, 3.05, 1.71), 1200)
def dovecote(r):
    """Eight front doors, all of them open."""
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (e * .62, 0, q * .5), (e * .52, 1.05, q * .4), .1, "timber")
        s(r, (e * .6, .15, -.47), (e * .54, .92, .42), .05, "timber_l")
    b(r, (1.4, .1, 1.12), (0, 1.07, 0), "timber_d timber timber_l", bevel=0)
    b(r, (1.2, 1.05, .92), (0, 1.62, 0), "sage_d sage sage", bevel=0)
    boxes(r, [(.08, 1.05, .08, e * .6, 1.1, q * .46, 0) for e in (-1, 1) for q in (-1, 1)] + [(1.24, .06, .05, 0, 1.6, -.47, 0), (.05, .06, .96, -.61, 1.6, 0, 0)], "cream")
    H = []
    for y in (1.36, 1.88):
        art(r, (0, y, -.46), (0, 0, -1), [dsc(x, 0, .1, 8, 1.1) for x in (-.36, 0, .36)], "black", .013)
        bx(r, (1.16, .035, .16), (0, y - .15, -.53), "timber_l")
        art(r, (-.6, y, 0), (-1, 0, 0), [dsc(x, 0, .1, 8, 1.1) for x in (-.2, .2)], "black", .013)
        bx(r, (.16, .035, .8), (-.67, y - .15, 0), "timber_l")
    # tiled roof
    prism(r, [(-.66, 2.08), (.66, 2.08), (0, 2.66)], .6, (0, 0, 0), "timber")
    g = random.Random(6)
    for q in (-1, 1):
        L = math.hypot(.8, .7)
        for j in range(3):
            P = []
            for i in range(5):
                x0, x1 = -.84 + 1.68 * i / 5, -.84 + 1.68 * (i + 1) / 5
                t0, t1 = j / 3, (j + 1) / 3 + .03
                f = lambda t, up: (2.02 + t * .7 + up, q * (.82 - t * .8))
                (y0, z0), (y1, z1) = f(t0, .09), f(t1, .045)
                k = g.choice(("tile", "tile_l", "tile", "tile_d"))
                P.append(([(x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1)], k, (0, 1, q)))
                P.append(([(x0, y0, z0), (x1, y0, z0), (x1, y0 - .06, z0), (x0, y0 - .06, z0)], "tile_d", (0, 0, q)))
            skin(r, P)
        skin(r, [([(-.84, 2.05, q * .82), (.84, 2.05, q * .82), (.84, 2.72, .0), (-.84, 2.72, .0)], "timber_d", (0, -1, q * .3))])
    for e in (-1, 1):
        skin(r, [([(e * .84, 2.05, -.82), (e * .84, 2.12, -.82), (e * .84, 2.79, 0), (e * .84, 2.12, .82), (e * .84, 2.05, .82), (e * .84, 2.7, 0)], "timber_l", (e, 0, 0))])
    s(r, (-.88, 2.78, 0), (.88, 2.78, 0), .1, "tile_d")
    pigeon(r, (-.4, 2.81, 0), 100)
    pigeon(r, (.1, 2.81, 0), -70, "cream cream_d white")
    pigeon(r, (-.36, 1.26, -.62), 10)
    pigeon(r, (.45, .02, -.68), -40, "dove_d dove cream")
    rev(r, [(0, .13), (.05, .17), (.03, .1)], (-.05, 0, -.72), "tile brass_l", 8, tone=lambda k, i: 1 if k == 1 else 0)
    b(r, (.42, .15, .03), (0, 1.13, -.57), "cream", bevel=0)
    text(r, "ROSA", (0, 1.13, -.585), (0, 0, -1), .055, "red_d", .22, .012)
    col(r, "Loft", (1.5, 2.6, 1.2), (0, 1.3, 0))
    NOTES["Town_Dovecote"] = "Front -z and -x."


@model("Town_Laundry_4", (4.42, 2.2, 1.08), 1200)
def laundry(r):
    """A family of three, and a wrestler."""
    for e in (-1, 1):
        x = e * 2.0
        b(r, (.42, .14, .42), (x, .07, 0), "stone_d stone stone_l", bevel=0)
        s(r, (x, 0, 0), (x, 2.2, 0), .09, "timber")
        s(r, (x, 2.05, -.5), (x, 2.05, .5), .07, "timber")
        s(r, (x, 1.72, 0), (x, 2.03, .34), .045, "timber_l")
        s(r, (x, 1.72, 0), (x, 2.03, -.34), .045, "timber_l")
        col(r, "Post", (.42, 2, .42), (x, 1, 0))
    line = {}
    for z, d in ((-.44, .1), (0, .13), (.44, .1)):
        pts = sag((-2.0, 2.06, z), (2.0, 2.06, z), d, 8)
        rope(r, pts, .018, "cream")
        line[z] = lambda x, d=d: 2.06 - 4 * d * ((x + 2) / 4) * (1 - (x + 2) / 4)

    def hang(z, x, poly, key, wave=.05, t=.012):
        """Flat garment, points (dx, dy) from the line."""
        P = [(x + u, line[z](x) - .0 + v, z + wave * math.sin((x + u) * 5 + v * 3) * min(1, -v * 1.6 + .02)) for u, v in poly]
        mid = tuple(sum(p[i] for p in P) / len(P) for i in range(3))
        F = []
        for i in range(len(P)):
            q = [mid, P[i], P[(i + 1) % len(P)]]
            n = (Vector(q[1]) - Vector(q[0])).cross(Vector(q[2]) - Vector(q[0]))
            if n.length < 1e-6:
                continue
            for sg in (-1, 1):
                F.append(([(a, y, w + sg * t / 2) for a, y, w in q], key if isinstance(key, str) else key[0], (0, 0, sg)))
        return skin(r, F)
    sheet = lambda w, h: [(-w / 2, .02), (0, 0), (w / 2, .02), (w / 2, -h * .5), (w / 2 - .02, -h), (0, -h - .03), (-w / 2 + .02, -h), (-w / 2, -h * .5)]
    shirt = [(-.24, 0), (-.1, .01), (0, -.05), (.1, .01), (.24, 0), (.42, -.3), (.31, -.37), (.23, -.24), (.22, -.7), (-.22, -.7), (-.23, -.24), (-.31, -.37), (-.42, -.3)]
    pants = [(-.18, 0), (.18, 0), (.22, -.82), (.05, -.82), (0, -.28), (-.05, -.82), (-.22, -.82)]
    small = [(u * .55, v * .55) for u, v in shirt]
    sock = [(-.05, 0), (.05, 0), (.05, -.2), (.13, -.25), (.12, -.31), (-.04, -.3)]
    # camera side: small and low things first, so the big sheets show behind them
    hang(-.44, -1.5, small, "salmon")
    hang(-.44, -.95, small, "mustard")
    for i, x in enumerate((-.52, -.34, -.12, .06, .24)):
        hang(-.44, x, sock, ("red", "red", "blue", "blue", "sage")[i], .02)
    hang(-.44, 1.1, [(-.4, 0), (-.24, .01), (-.2, -.3), (0, -.36), (.2, -.3), (.24, .01), (.4, 0), (.44, -.9), (.16, -1.1), (.1, -.82), (-.1, -.82), (-.16, -1.1), (-.44, -.9)], "red")      # his singlet
    art(r, (1.1, line[-.44](1.1) - .57, -.47), (0, 0, -1), bull(.3), "brass_l", .03)
    hang(0, -1.05, sheet(1.3, 1.25), "white")
    hang(0, .25, shirt, "dove")
    hang(0, 1.0, pants, "blue_d")
    hang(.44, -1.2, sheet(1.1, .9), "cream")
    hang(.44, .15, sheet(1.3, 1.45), "awning_w")
    hang(.44, 1.35, shirt, "white")
    # pegs
    boxes(r, [(.03, .09, .04, x, line[z](x) - .06, z, 0) for z, xs in ((-.44, (-1.6, -1.4, -1.05, -.85, .8, 1.4)), (0, (-1.6, -.5, .1, .4)), (.44, (-.4, .7, 1.2, 1.5))) for x in xs], "wood_l")
    # basket
    rev(r, [(0, .22), (.26, .3), (.24, .26), (.14, .22)], (-.35, 0, -.28), "wood_l wood", 9, tone=lambda k, i: i % 2)
    shrub(r, (-.35, .2, -.28), (.22, .11, .2), "cream_d cream white", 5)
    NOTES["Town_Laundry_4"] = "Along x. Only the two posts are solid."


@model("Town_RoofGarden", (4.03, 1.91, 2.93), 1200)
def roof_garden(r):
    """Tomatoes, pumpkins, two sunflowers and the chair to watch them from."""
    def bed(x, z, w, d, h=.42):
        b(r, (w, h, d), (x, h / 2, z), "wood_d", bevel=0)
        boxes(r, [(w + .06, h * .44, .04, x, .02 + j * h * .5, z + e * (d / 2 + .02), j) for j in (0, 1) for e in (-1,)] + [(.04, h * .44, d, x + e * (w / 2 + .02), .02 + j * h * .5, z, 1 - j) for j in (0, 1) for e in (-1,)], "wood wood_l")
        b(r, (w - .06, .03, d - .06), (x, h + .01, z), "soil", bevel=0)
    bed(-.6, 1.05, 2.8, .8)
    bed(1.55, .6, .8, 1.7)
    for i in range(4):                                                             # tomatoes on canes
        x = -1.7 + i * .52
        s(r, (x, .4, 1.1), (x, 1.62, 1.1), .025, "wood_l")
        shrub(r, (x, .92, 1.08), (.2, .4, .2), "ivy_d ivy grass", 30 + i)
        blooms(r, [(x - .09, .8, .95), (x + .07, 1.0, .95)], .06, "red_l red leaf", i)
    s(r, (-1.75, 1.45, 1.1), (-.08, 1.45, 1.1), .025, "wood_l")
    for x, h in ((.28, 1.72), (.62, 1.5)):                                       # sunflowers look at the visitor
        s(r, (x, .4, 1.1), (x, h + .02, 1.0), .035, "ivy")
        p = bev.grp("set", r, (x, h, 1.0), rot=(-65, -20, 0))
        rev(p, [(0, .05), (.03, .2), (.05, .09), (.07, .08), (.08, 0)], (0, 0, 0), "brass_l timber_d", 8, tone=lambda k, i: 1 if k > 1 else 0)
        shrub(r, (x + .08, h * .66, 1.05), (.14, .03, .08), "ivy ivy ivy", 3)
    for i in range(5):                                                             # cabbages
        rev(r, [(0, .09), (.08, .17), (.2, 0)], (1.55 + (-.17 if i % 2 else .17), .42, -.05 + i * .3), "green sage grass", 6, tone=lambda k, j: (j + k) % 3)
    for x, z, R in ((.75, .1, .2), (.42, .28, .14)):
        rev(r, [(0, R * .5), (R * .4, R), (R * .95, R * .92), (R * 1.25, R * .3)], (x, 0, z), "leaf leaf_d", 7, tone=lambda k, i: i % 2)
    # watering can
    rev(r, [(0, .13), (.24, .12), (.2, .09)], (-.1, 0, .22), "verdigris", 6)
    s(r, (-.2, .1, .22), (-.46, .3, .22), .035, "verdigris_d")
    tube(r, [(.01, .08, .22), (.14, .2, .22), (.06, .33, .22), (-.05, .24, .22)], .015, "verdigris_d", 4)
    # deck chair
    p = put(r, -1.2, -.72, 24)
    for e in (-1, 1):
        s(p, (e * .32, .03, -.62), (e * .32, .98, .5), .05, "wood_l")
        s(p, (e * .27, .03, .5), (e * .27, .58, -.45), .05, "wood")
    for y, z, w in ((.98, .5, .7), (.57, -.44, .62), (.05, .48, .62)):
        s(p, (-w / 2, y, z), (w / 2, y, z), .045, "wood_l")
    cloth(p, [[(x, y, z) for y, z in ((.98, .5), (.55, .18), (.36, -.12), (.58, -.44))] for x in (-.26, -.09, .09, .26)], "awning_r awning_w", lambda i, j: i % 2, .03)
    stool(r, -.42, -.85, .37, .2)
    mug(r, (-.48, .375, -.88), "blue")
    b(r, (.17, .03, .12), (-.35, .39, -.8), "red", rot_y=30)
    pot(r, (.35, 0, -.85), .17, .26)
    tuft(r, (.35, .26, -.85), 5, .06, .34, "ivy grass", 3)
    leaves(r, 3, 9, 1.6, .9, .034, z=-.4)
    col(r, "Bed", (2.9, .8, .9), (-.6, .4, 1.05))
    col(r, "Bed", (.9, .6, 1.8), (1.55, .3, .6))
    NOTES["Town_RoofGarden"] = "Tall beds at +z and +x, open to -x and -z."


@model("Town_ZipPost", (1.54, 2.96, 2.07), 900)
def zip_post(r):
    """The fire brigade built it, the children rode it."""
    for e in (-1, 1):
        s(r, (e * .62, 0, -.3), (e * .12, 2.75, 0), .13, "timber")
        s(r, (e * .5, 0, 1.0), (e * .07, 2.6, .06), .1, "timber_l")
        b(r, (.3, .1, .34), (e * .62, .05, -.3), "iron", bevel=0)
        b(r, (.26, .1, .3), (e * .5, .05, 1.0), "iron", bevel=0)
    s(r, (-.47, .82, -.2), (.47, .82, -.2), .08, "timber_l")
    s(r, (-.3, 1.75, -.1), (.3, 1.75, -.1), .08, "timber_l")
    b(r, (.42, .2, .26), (0, 2.72, 0), "iron", bevel=0)
    hoop(r, .2, .045, (0, 2.45, -.12), "brass", 12, 4, "x")
    c(r, .172, .04, (0, 2.45, -.12), "red", 12, "x")
    axle(c(r, .04, .34, (0, 2.45, -.12), "steel", 6, "x"))
    for e in (-1, 1):
        s(r, (e * .12, 2.68, -.03), (e * .12, 2.4, -.13), .05, "steel_d")
    # anchor rope to the back, turns of rope, handle that waits
    tube(r, [(0, 2.66, -.1), (0, 2.5, .2), (0, .12, 1.12)], .018, "steel_l", 4)
    b(r, (.34, .16, .3), (0, .08, 1.12), "stone_d stone stone_l", bevel=0)
    tube(r, [(0, 2.65, -.1), (0, 2.64, -.62)], .018, "steel_l", 4)
    s(r, (0, 2.68, -.5), (0, 2.2, -.5), .03, "steel")
    c(r, .05, .06, (0, 2.62, -.5), "steel_d", 7, "x")
    s(r, (-.24, 2.2, -.5), (.24, 2.2, -.5), .045, "steel_d")
    for e in (-1, 1):
        c(r, .035, .13, (e * .19, 2.2, -.5), "red", 6, "x")
    # sign, step, pennant
    b(r, (.86, .34, .05), (0, 1.28, -.225), "red", bevel=0)
    text(r, "HOLD ON", (0, 1.28, -.25), (0, 0, -1), .066, "white", .24, .013)
    s(r, (.3, 1.0, .5), (.3, 2.96, .5), .035, "wood_l")
    s(r, (.24, 1.2, .56), (.3, 1.2, .46), .05, "iron")
    skin(r, [([(.3, 2.93, .5 + 0), (.3, 2.55, .5), (.72, 2.68, .44)], "red_l", (0, 0, q)) for q in (-1, 1)])
    b(r, (1.0, .05, .36), (0, .025, -.62), "wood_d wood wood_l", bevel=0)
    art(r, (0, .05, -.62), (0, 1, 0), [[(-.12, -.1), (.12, -.1), (0, .1)]], "white", .012, (0, 0, -1))
    point(r, "Point_Cable", (0, 2.65, -.12))
    col(r, "Frame", (1.3, 2.6, .5), (0, 1.3, -.1))
    NOTES["Town_ZipPost"] = "The ride goes to -z. Point_Cable (0, 2.65, -0.12): the cable starts there."


@model("Town_JumpMark", (2.1, .07, 1.5), 500, middle=False)
def jump_mark(r):
    """Run up to here, then trust your legs. Jump direction -z, the edge at z -0.75."""
    W, D = 1.05, .75
    g = random.Random(3)
    boxes(r, [(2.1 / 5 - .012, .034, 1.5 - g.uniform(0, .05), -W + 2.1 * (i + .5) / 5, 0, .0, (0, 1, 0, 2, 1)[i]) for i in range(5)], "wood_d timber_l wood")
    # painted edge: red and white, slanted
    P, n = [], 7
    for i in range(n):
        x0, x1 = -W + .02 + (2 * W - .12) * i / n, -W + .02 + (2 * W - .12) * (i + 1) / n
        P.append(([(x0, -D + .05), (x1, -D + .05), (x1 + .08, -D + .3), (x0 + .08, -D + .3)], "red_l" if i % 2 == 0 else "white"))
    flat(r, P, .048)
    # footprints of a run, the last one pushes off
    def shoe(x, z, sg, k, key="white"):
        sole = [(-.055, -.02), (-.06, -.13), (-.03, -.2), (.03, -.2), (.062, -.12), (.05, -.02)]
        heel = [(-.045, .03), (.045, .03), (.045, .1), (0, .125), (-.045, .1)]
        flat(r, [([(x + u * sg * k, z + v * k) for u, v in q], key) for q in (sole, heel)], .048)
    shoe(-.17, .55, 1, 1.0)
    shoe(.13, .2, -1, 1.05)
    shoe(-.15, -.17, 1, 1.25)
    for e in (-1, 1):                                                            # chevrons
        for i in range(2):
            z = .4 - i * .3
            flat(r, [([(e * .55, z - .2), (e * .8, z), (e * .8, z + .12), (e * .55, z - .08)], "mustard"), ([(e * .55, z - .2), (e * .3, z), (e * .3, z + .12), (e * .55, z - .08)], "mustard")], .048)
    c(r, .03, .02, (-.95, .042, .66), "steel", 6)
    c(r, .03, .02, (.95, .042, .66), "steel", 6)
    NOTES["Town_JumpMark"] = "Jump direction -z, edge at z -0.75. Flat (0.05 m), no collision."


@model("Town_Barricade", (4.7, 1.85, 1.61), 1200)
def barricade(r):
    """Everything the ground floor had, piled up in one night."""
    # wardrobe on its side
    p = bev.grp("set", r, (-1.15, .47, .1), rot_y=-4)
    b(p, (1.75, .88, .56), (0, 0, 0), "timber_d timber timber_l", bevel=.03)
    for e in (-1, 1):
        art(p, (e * .43, 0, -.28), (0, 0, -1), [rc(0, 0, .76, .68)], "wood", .014)
        art(p, (e * .43, 0, -.28), (0, 0, -1), [rc(0, 0, .56, .48)], "timber_l", .026)
        c(p, .03, .05, (e * .06, 0, -.3), "brass", 6, "z")
    # table on its edge, mattress behind it
    p = bev.grp("set", r, (.72, .62, -.12), rot=(-8, 5, 0))
    b(p, (1.7, 1.15, .07), (0, 0, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.03, 1.13, .02, -.55 + i * .55, -.565, -.04, 0) for i in range(3)], "wood_d")
    for e in (-1, 1):
        for q in (-1, 1):
            s(p, (e * .72, q * .44, .02), (e * .72, q * .44, .66), .08, "wood_d")
    p = bev.grp("set", r, (.55, .85, .42), rot=(14, -6, 5))
    b(p, (1.5, 1.6, .22), (0, 0, 0), "cloth_d cloth cloth", bevel=.05)
    art(p, (0, 0, -.11), (0, 0, -1), [rc(-.6 + i * .3, 0, .09, 1.45) for i in range(5)], "dove", .013)
    # chairs, a drawer, sandbags, wheel
    chair(r, -1.35, .15, 25, "wood_l", y=.89)
    chair(r, -.45, .3, 0, "red", "timber_d", y=1.24, rot=(168, 30, 8))
    b(r, (.6, .2, .4), (-.62, 1.0, -.02), "wood_d wood wood_l", bevel=0, rot=(0, 12, 6))
    for i, (x, y, z, w) in enumerate(((1.72, .12, -.35, 8), (1.75, .12, .3, -5), (1.7, .33, -.05, 95), (-2.0, .12, -.42, 60), (1.25, .12, -.62, 10))):
        b(r, (.58, .24, .34), (x, y, z), "cloth_d cloth cloth", bevel=.06, rot_y=w + 80 if i < 2 else w)
    bk = bike(r, 1.62, .1, 6, "blue", rot=(0, 78, 20))
    # a warning in white paint and the festival banner
    text(r, "NO WAY", (.55, .9, -.215), (0, -.14, -1), .13, "white", .2, .02)
    pts = sag((-1.9, 1.02, -.42), (1.5, 1.2, -.4), .2, 9)
    rope(r, pts, .02, "cream")
    skin(r, [([(q[0] - .13, q[1], q[2]), (q[0] + .13, q[1], q[2]), (q[0], q[1] - .26, q[2] - .03)], ("red_l", "mustard", "dove")[i % 3], (0, 0, w)) for i, q in enumerate(pts[1:-1]) for w in (-1, 1)])
    s(r, (-1.9, .0, -.42), (-1.9, 1.06, -.42), .05, "wood")
    s(r, (1.5, .0, -.4), (1.5, 1.24, -.4), .05, "wood")
    leaves(r, 14, 10, 1.9, .7, z=-.2)
    col(r, "Pile", (4.2, 1.5, 1.1), (0, .75, .05))
    NOTES["Town_Barricade"] = "Along x, solid over its whole length (4.2 m)."


@model("Town_CrateStack", (2.03, 1.63, 1.54), 1200)
def crate_stack(r):
    """Delivery for the festival, never signed for."""
    crate(r, -.42, .2, .92, .72, .82, 4, bands=3)
    crate(r, .55, .3, .78, .56, .7, -10, key="timber_l timber wood")
    crate(r, -.3, .22, .72, .5, .62, -9, .757, key="wood_l wood_d wood")
    p = crate(r, .52, -.48, .62, .34, .46, 14, lid=False)
    _fruit(p, 0, 0, .5, .36, .32, "bronze wood", 4, .075, nx=3, nz=2)
    art(put(r, -.42, .2, 4), (0, .37, -.41), (0, 0, -1), bull(.36, .03), "red_d", .024)
    # barrel and tarpaulin
    rev(r, [(0, .2), (.18, .26), (.5, .26), (.68, .2)], (-.62, 0, -.52), "wood wood_l", 9, tone=lambda k, i: i % 2)
    for y in (.14, .54):
        rev(r, [(y - .03, .262), (y + .03, .262)], (-.62, 0, -.52), "iron", 9)
    c(r, .17, .02, (-.62, .685, -.52), "wood_d", 9)
    p = put(r, .55, .3, -10, .6)
    skin(p, [([(-.42, .012, -.38), (.42, .012, -.38), (.42, .012, .38), (-.42, .012, .38)], "sage", (0, 1, 0)),
             ([(-.42, .012, -.38), (.0, .012, -.38), (-.05, -.24, -.4), (-.43, -.32, -.42)], "sage", (0, 0, -1)), ([(0, .012, -.38), (.42, .012, -.38), (.43, -.18, -.42), (-.05, -.24, -.4)], "sage_d", (0, 0, -1)),
             ([(-.42, .012, -.38), (-.42, .012, .38), (-.44, -.2, .38), (-.43, -.32, -.42)], "sage_d", (-1, 0, 0))])
    bottle(r, (-.45, 1.29, .1), "green", .34)
    bottle(r, (-.24, 1.29, .18), "brass", .3)
    leaves(r, 6, 10, .95, .75, hole=.6)
    col(r, "Stack", (1.0, 1.3, .9), (-.42, .65, .2), 4)
    col(r, "Stack", (.85, .7, 1.4), (.55, .35, -.05), -8)
    col(r, "Barrel", (.5, .7, .5), (-.62, .35, -.52))


@model("Town_Kiosk", (3.0, 3.7, 2.7), 1200)
def kiosk(r):
    """Newspapers, tobacco, tram tickets. Closed since page one."""
    F = foot(1.12, .95, .38)
    extr(r, foot(1.2, 1.03, .4), 0, .14, "stone_d")
    extr(r, F, .14, 1.0, "green_d")
    extr(r, foot(1.1, .93, .37), 1.0, 2.2, "black")
    extr(r, foot(1.18, 1.01, .4), 2.18, 2.42, "green_d")
    P = foot(1.12, .95, .38)
    # posts at the corners, panels
    for x, z in P:
        s(r, (x, .14, z), (x, 2.2, z), .08, "green")
    sf, sl = Side(r, "z", -1, -.95), Side(r, "x", -1, -1.12)
    for sd, w, n in ((sf, 1.42, 3), (sl, 1.08, 2)):
        for i in range(n):
            sd.quad(-w / 2 + w * (i + .5) / n, .57, w / n - .08, .66, .014, "green")
    # hatch with counter, window with papers
    sf.box(0, 1.03, 1.6, .06, .42, "wood_l", .12)
    sf.quad(0, 1.62, 1.3, 1.0, .012, "timber_d")
    B = []
    for i in range(5):
        k = ("red", "mustard", "blue", "cream", "salmon")[i]
        B.append((rc(-.5 + i * .25, 1.88, .2, .28), k))
        B.append((rc(-.5 + i * .25, 1.42, .2, .28), ("paper", "dove", "paper", "leaf", "sage")[i]))
    sf.many(B, .024)
    sl.quad(0, 1.62, .96, 1.0, .012, "glass_d")
    sl.many([([(-.42, 1.15), (-.2, 1.15), (.2, 2.1), (-.02, 2.1)], "glass")], .024)
    sl.quad(.2, 1.4, .36, .46, .03, "paper")
    sl.text("SOLD", .2, 1.42, .055, "red_d", .042)
    sl.text("OUT", .2, 1.26, .055, "red_d", .042)
    # striped blind over the hatch
    canopy(r, [(2.22, -.98), (2.02, -1.42)], -.8, .8, 8, "awning_r awning_w", .03)
    valance(r, -.8, .8, 2.02, -1.425, 8, .14, "awning_r awning_w")
    # sign
    b(r, (1.3, .34, .06), (0, 2.8, -1.16), "cream", bevel=0)
    text(r, "NEWS", (0, 2.8, -1.19), (0, 0, -1), .13, "green_d", .24, .013)
    for e in (-1, 1):
        s(r, (e * .5, 2.4, -1.12), (e * .5, 2.8, -1.12), .05, "iron")
    # roof with a swing in it, ball on top
    rings = [(foot(1.42, 1.24, .46), 2.42), (foot(1.4, 1.22, .45), 2.5), (foot(.86, .74, .28), 2.82), (foot(.4, .34, .13), 3.24), (foot(.16, .14, .05), 3.42)]
    v = [(x, y, z) for f, y in rings for x, z in f]
    fc, t = [], []
    for k in range(4):
        for i in range(8):
            j = (i + 1) % 8
            fc.append([k * 8 + i, k * 8 + j, (k + 1) * 8 + j, (k + 1) * 8 + i])
            t.append(2 if k == 0 else (i + k) % 2)
    mesh(r, v, fc + [list(range(8)), list(range(32, 40))], "verdigris verdigris_d green_d", t + [2, 0])
    rev(r, [(3.4, .07), (3.5, .13), (3.58, .05), (3.7, 0)], (0, 0, 0), "brass", 7)
    # bundle of papers on the ground, money dish, bell
    for i in range(3):
        b(r, (.4, .11, .3), (-.86, .055 + i * .11, -1.26), ("paper", "cream_d", "paper")[i], rot_y=8 - i * 9)
    s(r, (-.86, .335, -1.41), (-.86, .335, -1.11), .02, "red")
    rev(r, [(0, .05), (.025, .09), (.012, .03)], (.42, 1.06, -1.12), "brass", 7)
    mug(r, (-.45, 1.06, -1.1), "dove")
    # postcards on a stand at the side
    s(r, (-1.36, 0, .1), (-1.36, 1.5, .1), .04, "iron")
    c(r, .2, .04, (-1.36, .02, .1), "iron", 8)
    boxes(r, [(.05, .2, .36, -1.36, .75 + i * .25, .1, i % 3) for i in range(3)], "salmon dove mustard")
    leaves(r, 9, 8, 1.35, 1.25, hole=.85)
    col(r, "Kiosk", (2.3, 3, 1.95), (0, 1.5, 0))
    NOTES["Town_Kiosk"] = "Hatch to -z."


@model("Town_Bollard", (.42, 1.02, .42), 260)
def bollard(r):
    """Iron, with a ring and a worn brass knob."""
    c(r, .2, .1, (0, .05, 0), "stone_d", 8)
    rev(r, [(.1, .16), (.2, .13), (.62, .1), (.66, .13), (.74, .13), (.78, .09), (.84, .1)], (0, 0, 0), "iron iron_l", 8, tone=lambda k, i: 1 if k in (3, 5) else 0)
    rev(r, [(.83, .09), (.92, .125), (.99, .07), (1.02, 0)], (0, 0, 0), "brass brass_l", 8, tone=lambda k, i: 1 if k > 0 else 0)
    rev(r, [(.4, .124), (.52, .118)], (0, 0, 0), "white", 8)
    hoop(r, .075, .014, (0, .62, -.13), "steel", 8, 3, "z")
    col(r, "Bollard", (.35, 1, .35), (0, .5, 0))


@model("Town_BikeRack", (2.35, 1.03, 1.8), 1200)
def bike_rack(r):
    """Two came to work by bicycle and left by truck."""
    for z in (-.62, -.38):
        s(r, (-1.1, .06, z), (1.1, .06, z), .06, "iron")
    for i in range(5):
        x = -.92 + i * .46
        for e in (-1, 1):
            tube(r, [(x + e * .06, .06, -.62), (x + e * .06, .52, -.56), (x + e * .06, .52, -.44), (x + e * .06, .06, -.38)], .016, "steel", 3)
    bike(r, -.92, .1, 0, "red", True, rot=(0, 0, 3))
    bike(r, .46, .1, 0, "verdigris", rot=(0, 0, -4))
    # a lost wheel still locked on
    hoop(r, .32, .022, (.92, .34, -.5), "black", 11, 3, "x")
    for i in range(3):
        a = math.pi * i / 3
        s(r, (.92, .34 + math.cos(a) * .31, -.5 + math.sin(a) * .31), (.92, .34 - math.cos(a) * .31, -.5 - math.sin(a) * .31), .012, "steel")
    hoop(r, .09, .014, (.95, .34, -.27), "brass", 7, 3)
    leaves(r, 15, 12, 1.1, .9)
    col(r, "Rack", (2.3, .8, 1.7), (0, .4, 0))


@model("Town_SmugglerCamp", (4.5, 1.27, 3.4), 1200)
def smuggler_camp(r):
    """Tea, cards and cases: the last honest business in town."""
    lamp = group(r, "Light_Lamp")
    crate(r, -1.75, 1.4, 1.0, .7, .8, 5)
    crate(r, -1.65, 1.42, .75, .5, .6, -8, .737, key="wood_l wood_d wood")
    crate(r, -.62, 1.5, .85, .55, .65, -4, key="timber_l timber wood")
    # camp bed under the wall
    p = put(r, 1.35, 1.35, 0)
    b(p, (1.95, .1, .72), (0, .4, 0), "sage_d sage sage", bevel=0)
    for e in (-1, 1):
        for q in (-1, 1):
            s(p, (e * .85, 0, q * .3), (e * .7, .38, -q * .3), .045, "timber_l")
    b(p, (.42, .13, .55), (.72, .5, 0), "cream_d cream cream", bevel=0)
    b(p, (1.1, .07, .78), (-.36, .475, 0), "tram_d", bevel=0, rot_y=2)
    # table of a cable drum: cards, lamp, bottle
    c(r, .5, .06, (.0, .62, -.3), "wood", 11)
    c(r, .22, .6, (.0, .3, -.3), "wood_d", 8)
    c(r, .5, .06, (.0, .03, -.3), "wood_d", 11)
    art(r, (-.1, .65, -.42), (0, 1, 0), [rc(x, y, .07, .1) for x, y in ((-.2, 0), (-.1, .05), (0, .02), (.13, -.08))], "white", .012, (0, 0, 1))
    rev(r, [(0, .08), (.05, .08), (.06, .04)], (.2, .65, -.12), "iron", 7)
    rev(lamp, [(.05, .05), (.12, .065), (.2, .045)], (.2, .65, -.12), "glow_amber", 7)
    rev(r, [(.19, .06), (.24, .06), (.28, .02)], (.2, .65, -.12), "iron", 7)
    bottle(r, (-.25, .65, -.05), "green", .32)
    stool(r, -.85, -.4, .42)
    stool(r, .85, -.55, .44)
    # stove with a kettle
    rev(r, [(0, .2), (.08, .24), (.42, .24), (.48, .2)], (-1.6, 0, -1.1), "iron iron_l", 8, tone=lambda k, i: i % 2)
    art(r, (-1.6, .25, -1.1 - .24 * math.cos(math.pi / 8)), (0, 0, -1), [rc(0, 0, .12, .1)], "leaf", .02)
    rev(r, [(0, .13), (.12, .12), (.17, .05), (.2, .02)], (-1.6, .48, -1.1), "steel", 7)
    s(r, (-1.71, .55, -1.1), (-1.83, .64, -1.1), .03, "steel_d")
    # goods: suitcase, paintings, brass things
    b(r, (.75, .5, .22), (1.55, .26, -.8), "leather", bevel=.03, rot=(-6, 18, 0))
    p = bev.grp("set", r, (1.05, .36, .72), rot=(-14, -8, 0))
    b(p, (.85, .66, .05), (0, 0, 0), "brass", bevel=0)
    art(p, (0, 0, -.025), (0, 0, -1), [rc(0, 0, .7, .5)], "dove", .012)
    art(p, (0, 0, -.025), (0, 0, -1), [[(-.35, -.25), (.35, -.25), (.35, -.08), (.05, .02), (-.35, -.12)], [(-.05, -.02), (.05, -.02), (.05, .15), (0, .22), (-.05, .15)], dsc(.2, .13, .045, 7)], "sage_d tile cream", .022, tones=[0, 1, 2])
    flat(r, [(rect(-1.05, 1.2, -1.25, .55), "velvet")], .032)
    flat(r, [(rect(-.92, 1.07, -1.12, .42), "mustard_d")], .042)
    flat(r, [(rect(-.8, .95, -1.0, .3), "velvet_d")], .052)
    b(r, (.62, .42, .03), (1.75, .22, -1.3), "timber_d", rot=(-10, 24, 0))
    col(r, "Crates", (2.1, 1.1, .9), (-1.2, .55, 1.45))
    col(r, "Bed", (2.0, .6, .8), (1.35, .3, 1.35))
    col(r, "Table", (.95, .65, .95), (0, .33, -.3))
    col(r, "Stove", (.5, .6, .5), (-1.6, .3, -1.1))
    NOTES["Town_SmugglerCamp"] = "Tall crates at +z, open to -x and -z. Light_Lamp stands on the table."


@model("Town_ManHole", (1.1, .05, 1.1), 260)
def man_hole(r):
    """Town waterworks, with the bull on it."""
    n = 14
    ring = lambda q, off=0: [(math.cos(2 * math.pi * i / n) * q, math.sin(2 * math.pi * i / n) * q) for i in range(n)]
    A, B_ = ring(.55), ring(.43)
    c(r, .5, .03, (0, 0, 0), "cobble_d", n)
    flat(r, [([A[i], A[(i + 1) % n], B_[(i + 1) % n], B_[i]], ("cobble", "cobble_l")[i % 2]) for i in range(n)], .034)
    flat(r, [(ring(.41), "iron")], .036)
    P = []
    for i in range(12):
        a = 2 * math.pi * i / 12
        P.append(([(math.cos(a + e) * q, math.sin(a + e) * q) for q, e in ((.3, -.1), (.38, -.1), (.38, .1), (.3, .1))], "iron_l"))
    flat(r, P, .046)
    art(r, (0, .036, 0), (0, 1, 0), bull(.36, .02), "steel", .012, (.35, 0, 1))
    NOTES["Town_ManHole"] = "Flat, no collision."
