"""Checkpoint Zero, package P3: the queue people lived in for weeks, the tent town beside it and the yard of confiscated things.

Unity axes, front to -z. The camera stands at (-x, -z), 50 degrees up; cars that wait for the gate (front to +x in the world)
show it their -x side and their tail, so the life hangs there and on the roof. Every car has exactly one paint material
Mat_Checkpoint_car_*, nothing else on it uses one: the game may recolour it. The body of a car stands on the origin, open doors and
awnings reach over, so these models are not centred (the size below is the size of everything).
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

import check_coplanar
from checkpoint.kit import *  # noqa: F401,F403
from harvest.kit import FAR, NEAR, meshes  # noqa: F401

SIZE = {
    "Car_Hatch_A": (2.591, 1.995, 4.199),
    "Car_Hatch_B": (3.065, 1.955, 4.134),
    "Car_Estate_A": (2.568, 2.86, 5.28),
    "Car_Estate_B": (2.69, 2.048, 5.079),
    "Car_Pickup_A": (2.17, 3.075, 5.493),
    "Car_Pickup_B": (2.773, 3.251, 5.275),
    "Car_Oldtimer_A": (1.89, 2.106, 4.436),
    "Car_Oldtimer_B": (1.93, 2.045, 5.272),
    "Car_Van_A": (2.51, 2.76, 5.043),
    "Car_Van_B": (2.529, 3.856, 5.213),
    "Car_Micro_A": (1.936, 1.95, 4.749),
    "Car_Micro_B": (2.354, 3.085, 4.449),
    "Car_Taxi_A": (3.01, 1.88, 5.014),
    "Car_Taxi_B": (2.51, 1.77, 5.014),
    "Car_Police_A": (2.578, 2.28, 4.475),
    "Car_Police_B": (2.455, 3.518, 4.455),
    "Car_Flat": (3.13, 0.58, 5.286),
    "Car_Camper": (4.205, 3.553, 6.223),
    "Car_BakeryTruck": (3.044, 3.627, 5.444),
    "Car_Truck": (3.8, 3.017, 8.01),
    "Car_SchoolBus": (3.83, 3.13, 9.94),
    "Car_RamTruck": (4.273, 3.078, 9.049),
    "Tank_Border": (3.612, 3.242, 7.576),
    "Tank_Wreck": (4.993, 3.611, 7.318),
    "Balloon_Patchwork": (9.007, 13.56, 9.013),
    "Camp_Tent_A": (4.357, 2.27, 4.406),
    "Camp_Tent_B": (4.812, 3.196, 4.825),
    "Camp_Tent_C": (4.268, 3.639, 4.239),
    "Camp_Tent_D": (4.09, 3.191, 3.527),
    "Camp_Kitchen": (5.336, 2.68, 3.505),
    "Camp_Barber": (3.047, 2.452, 2.536),
    "Camp_TicketBooth": (3.047, 3.55, 3.134),
    "Camp_Goal": (6.592, 2.073, 2.84),
    "Camp_Washing": (5.34, 2.35, 3.047),
    "Camp_Library": (2.607, 2.08, 2.423),
    "Camp_FireBarrel": (3.217, 1.37, 3.135),
    "Imp_Carousel": (7.9, 5.44, 7.9),
    "Imp_PianoStack": (4.204, 2.68, 3.102),
    "Imp_Sailboat": (5.6, 6.4, 2.492),
    "Imp_Screen": (7.4, 5.26, 6.748),
    "Imp_Bear": (1.898, 2.892, 1.526),
    "Imp_BikeHeap": (4.61, 1.862, 3.389),
    "Imp_Statue": (1.946, 3.684, 1.721),
    "Imp_Instruments": (3.467, 1.95, 2.429),
    "Imp_GardenGnomes": (3.734, 1.163, 1.737),
    "Imp_ToyPile": (3.41, 1.467, 2.602),
}


# ================================================================ helpers (the first block is the one of oldtown/props.py)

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
    "X": ((0, 0, 1, 1.6), (0, 1.6, 1, 0)),
    "Q": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (.6, .5, 1.1, -.2)),
    "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "8": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (0, .8, 1, .8)),
    "9": ((0, .8, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (0, .8, 1, .8)),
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


def recentre(r):
    """Origin in the middle of the footprint, collision included."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    cx, cy = ((min(p[i] for p in pts) + max(p[i] for p in pts)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= cx
        o.location.y -= cy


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


def bottle(r, at, key="green", h=.3, n=6, rad=.045, label=None):
    rev(r, [(0, rad), (h * .55, rad), (h * .72, rad * .4), (h, rad * .4)], at, key, n)
    if label:
        rev(r, [(h * .15, rad * 1.12), (h * .42, rad * 1.12)], at, label, n)


def mug(r, at, key="white", rad=.045, h=.09):
    c(r, rad, h, (at[0], at[1] + h / 2, at[2]), key, 7)
    bx(r, (.05, .05, .014), (at[0] + rad + .012, at[1] + h * .55, at[2]), key)


def plate(r, at, key="white", rad=.12):
    rev(r, [(0, rad * .6), (.022, rad), (.012, rad * .6)], at, key, 9)


def pot(r, at, rad, h, key="coral_d coral", n=8):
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
    o = bev.blob("p", radii, at, ms(key), r, seed=seed, subdiv=sub, jit=jit)
    o["held"] = True
    return o


def blooms(r, spots, rad, keys, seed=1, n=5):
    """Flower heads: little pointed cups in one part."""
    g, F = random.Random(seed), []
    for x, y, z in spots:
        k, w = g.choice(keys.split()), g.uniform(0, 6)
        P = [(x + math.cos(w + 2 * math.pi * i / n) * rad, y, z + math.sin(w + 2 * math.pi * i / n) * rad) for i in range(n)]
        F += [([(x, y + rad * .55, z), P[i], P[(i + 1) % n]], k, (0, 1, 0)) for i in range(n)]
    return skin(r, F)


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


def sack(r, x, z, k=1.0, seed=1, key="cloth cloth_d", y=0.0, yaw=0.0):
    p = put(r, x, z, yaw, y)
    rev(p, [(0, .2 * k), (.12 * k, .25 * k), (.42 * k, .22 * k), (.52 * k, .09 * k), (.62 * k, .13 * k)], (0, 0, 0), key, 7, tone=lambda i, j: 1 if i == 3 or (j + seed) % 4 == 0 else 0)
    return p

def model(name, budget, middle=False, **k):
    def deco(fn):
        def run(r):
            fn(r)
            unstick(r)
            if middle:
                recentre(r)
        prop(name, SIZE.get(name, (1, 1, 1)), budget, centre=middle, **k)(run)
        return fn
    return deco


def quads(r, items, held=True):
    """Free faces [(points, key)], both sides visible: cloth, paper, leaves."""
    F = []
    for pts, k in items:
        n = (Vector(pts[1]) - Vector(pts[0])).cross(Vector(pts[-1]) - Vector(pts[0])).normalized()
        for q in (-1, 1):
            F.append(([tuple(Vector(p) + n * q * .005) for p in pts], k, tuple(n * q)))
    return _from(skin(r, F, held))


def hull(r, top, W, key, zs=(), R=.42, ay=.33, ch=.05, under="black", n=5, x=0.0):
    """Car body: side outline from the front sill over the bonnet to the rear sill [(z, y)], real wheel arches cut out at zs."""
    P, F, y0 = list(top), [0] * (len(top) - 1), top[0][1]
    for z in sorted(zs, reverse=True):
        t0 = math.asin(max(-1, min(1, (y0 - ay) / R)))
        for i in range(n + 1):
            t = t0 + (math.pi - 2 * t0) * i / n
            P.append((z + math.cos(t) * R, ay + math.sin(t) * R))
            F.append(1)
    F.append(1)
    k = len(P)
    sg = 1 if sum(P[i][0] * P[(i + 1) % k][1] - P[(i + 1) % k][0] * P[i][1] for i in range(k)) > 0 else -1
    Q = []
    for i in range(k):
        a, p, e = Vector(P[i - 1]), Vector(P[i]), Vector(P[(i + 1) % k])
        d1, d2 = (p - a).normalized(), (e - p).normalized()
        n1, n2 = Vector((-d1.y, d1.x)) * sg, Vector((-d2.y, d2.x)) * sg
        Q.append(p + (n1 + n2) * (ch / max(.45, 1 + n1.dot(n2))))
    v = []
    for q in (-1, 1):
        v += [(x + q * (W - ch), y, z) for z, y in P] + [(x + q * W, y, z) for z, y in Q]
    f, t = [], []
    for o in (0, 2 * k):
        f += [[o + i, o + (i + 1) % k, o + k + (i + 1) % k, o + k + i] for i in range(k)] + [[o + k + i for i in range(k)]]
        t += [0] * (k + 1)
    f += [[i, (i + 1) % k, 2 * k + (i + 1) % k, 2 * k + i] for i in range(k)]
    t += F
    return _from(mesh(r, v, f, key + " " + under, t))


def wheel(r, q, x, z, R=.33, w=.22, hub="steel", n=9, y=None, tire="rubber"):
    """Tyre with a dished hub, q: the side it looks to. The inner side is open, nobody sees it."""
    y = R if y is None else y
    v, f, t = [], [], []
    for X, rad in ((x - q * w / 2, R), (x + q * (w / 2 - .02), R), (x + q * w / 2, R * .6)):
        v += [(X, y + math.cos(2 * math.pi * i / n) * rad, z + math.sin(2 * math.pi * i / n) * rad) for i in range(n)]
    v.append((x + q * (w / 2 - .05), y, z))
    for k in range(2):
        f += [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for i in range(n)]
        t += [0] * n
    f += [[2 * n + i, 2 * n + (i + 1) % n, 3 * n] for i in range(n)]
    t += [1] * n
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*p)) for p in v]
    for g, k in zip(f, t):
        bm.faces.new([vs[i] for i in (g if q < 0 else g[::-1])]).material_index = k
    bm.normal_update()
    o = bev._obj("p", bm, ms(tire + " " + hub), (0, 0, 0), (0, 0, 0), r)
    return _from(o)


def wheels(r, W, zs, R=.33, hub="steel", w=.22, skip=()):
    for i, z in enumerate(zs):
        for q in (-1, 1):
            if (q, i) not in skip:
                wheel(r, q, q * (W - w / 2 + .015), z, R, w, hub)
        bx(r, (2 * W - .02, .07, .07), (0, R, z), "black")
    bx(r, (.2, .16, abs(zs[1] - zs[0]) + .1), (0, R, (zs[0] + zs[1]) / 2), "black")


class Cab:
    """Glass house: dark glass, painted pillars and roof. u runs from the front to the rear, t from the belt to the roof."""

    def __init__(self, r, zf0, zr0, zf1, zr1, y0, y1, w0, w1, paint, mid=(), pw=.075, lid=.07, glass="glass_d", over=.03, roof=True, front=True):
        self.r, self.f0, self.r0, self.f1, self.r1, self.y0, self.y1, self.w0, self.w1 = r, zf0, zr0, zf1, zr1, y0, y1, w0, w1
        v = [(q * w, y, z) for w, y, zz in ((w0, y0 - .03, (zf0, zr0)), (w1, y1, (zf1, zr1))) for z in zz for q in (-1, 1)]
        mesh(r, v, [[0, 1, 3, 2], [4, 5, 7, 6], [0, 1, 5, 4], [2, 3, 7, 6], [0, 2, 6, 4], [1, 3, 7, 5]], glass)
        for q in (-1, 1):
            for z0, z1, w in [(zf0, zf1, pw), (zr0, zr1, pw * 1.5)] + [(zf0 + (zr0 - zf0) * u, zf1 + (zr1 - zf1) * u, pw) for u in mid]:
                bev.seg("p", (q * (w0 - .008), y0 - .02, z0), (q * (w1 - .008), y1 + .02, z1), .05, w, m(paint), r) if abs(z0 - z1) > .1 else \
                    bev.seg("p", (q * (w0 - .008), y0 - .02, z0), (q * (w1 - .008), y1 + .02, z1), w, .05, m(paint), r)
        self.top = y1 + lid
        if roof:
            zc, l = (zf1 + zr1) / 2, (zr1 - zf1) / 2
            ring = lambda e, y: [(x, z + zc) for x, z in foot(w1 + e, l + e, .1)]
            taper(r, ring(over, 0), y1 - .02, ring(-.045, 0), y1 + lid, paint)

    def pt(self, q, u, t, lift=0.0):
        w, h = self.w0 + (self.w1 - self.w0) * t, self.y1 - self.y0
        z0, z1 = self.f0 + (self.r0 - self.f0) * u, self.f1 + (self.r1 - self.f1) * u
        n = Vector((q * h, self.w0 - self.w1, 0)).normalized()
        return tuple(Vector((q * w, self.y0 + h * t, z0 + (z1 - z0) * t)) + n * lift)

    def end(self, e, x, t, lift=0.0):
        """Windscreen e = -1, rear window e = 1. x -1..1."""
        w, h = self.w0 + (self.w1 - self.w0) * t, self.y1 - self.y0
        z0, z1 = (self.f0, self.f1) if e < 0 else (self.r0, self.r1)
        n = Vector((0, abs(z0 - z1), e * h)).normalized()
        return tuple(Vector((x * w, self.y0 + h * t, z0 + (z1 - z0) * t)) + n * lift)

    def side(self, q, polys, lift=.014):
        n = (q * (self.y1 - self.y0), self.w0 - self.w1, 0)
        return _from(skin(self.r, [([self.pt(q, u, t, lift) for u, t in p], k, n) for p, k in polys]))

    def face(self, e, polys, lift=.014):
        z0, z1 = (self.f0, self.f1) if e < 0 else (self.r0, self.r1)
        n = (0, abs(z0 - z1), e * (self.y1 - self.y0))
        return _from(skin(self.r, [([self.end(e, x, t, lift) for x, t in p], k, n) for p, k in polys]))

    def shine(self, e=-1, xs=(-.35, .1), key="glass"):
        self.face(e, [([(x, .1), (x + .16, .1), (x + .34, .88), (x + .18, .88)], key) for x in xs])

    def curtain(self, q, u0, u1, keys, n=5, t0=.12, t1=.93, lift=.014, wave=.05):
        """Folds of cloth behind a side window."""
        K, P = keys.split(), []
        for i in range(n):
            a, e = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n
            P.append(([(a, t0 + (wave if i % 2 else 0)), (e, t0 + (0 if i % 2 else wave)), (e, t1), (a, t1)], K[i % len(K)]))
        return self.side(q, P, lift)


def seams(r, W, zs, y0, y1, grip=None, key="black", trim=None, zt=(0, 0), sides=(-1, 1)):
    """Door joints, handles and a strip along the side."""
    for q in sides:
        S_ = Side(r, "x", q, q * W)
        P = [([(z - .012, y0), (z + .012, y0), (z + .012, y1), (z - .012, y1)], key) for z in zs]
        if P:
            S_.many(P, .012)
        if grip:
            S_.many([(rect(z - .07, z + .07, y1 - .1, y1 - .06), "steel_l") for z in grip], .026)
        if trim:
            S_.box((zt[0] + zt[1]) / 2, trim[1], zt[1] - zt[0], .055, .03, trim[0], .004)


def bumper(r, W, y, z, key="iron", h=.14, d=.13, plate="cream"):
    e = 1 if z > 0 else -1
    bx(r, (2 * W + .04, h, d), (0, y, z), key)
    if plate:
        art(r, (0, y, z + e * d / 2), (0, 0, e), [rc(0, 0, .42, .1)], plate, .012)


def lamps(r, W, y, z, w=.24, h=.13, key="cream", round_=False):
    e = 1 if z > 0 else -1
    for q in (-1, 1):
        if round_:
            c(r, w / 2, .07, (q * W, y, z), key, 8, "z")
        else:
            bx(r, (w, h, .06), (q * W, y, z), key)


def mirrors(r, W, y, z, key="iron", sides=(-1, 1)):
    for q in sides:
        bx(r, (.3, .09, .06), (q * (W - .01), y, z), key)


def bonnet(r, w, z0, y0, z1, y1, key="black"):
    """Joints of the bonnet from (z0, y0) at the nose to (z1, y1) at the windscreen."""
    n = Vector((0, z1 - z0, -(y1 - y0))).normalized()
    p = lambda x, z: (x, y0 + (y1 - y0) * (z - z0) / (z1 - z0) + .012, z)
    F = [([p(q * w, z0), p(q * (w - .022), z0), p(q * (w - .06), z1), p(q * (w - .04), z1)], key, tuple(n)) for q in (-1, 1)]
    F.append(([p(-w, z0), p(w, z0), p(w, z0 + .022), p(-w, z0 + .022)], key, tuple(n)))
    skin(r, F)


def door(r, q, W, z0, L, y0, y1, paint, ang=62, yt=None, inside="leather_d", seat="cloth_b", hole=True):
    """Open door: dark way in with a seat, the door swung to the front. q: side. yt: top of the window frame."""
    if hole:
        S_ = Side(r, "x", q, q * W)
        S_.many([([(z0 + .03, y0), (z0 + L - .02, y0), (z0 + L - .02, y1), (z0 + .03, y1)], "black")], .014)
        if seat:
            S_.many([([(z0 + .2, y0 + .06), (z0 + L - .1, y0 + .06), (z0 + L - .1, y1 - .02), (z0 + L - .3, y1 - .02), (z0 + L - .36, y0 + .28), (z0 + .2, y0 + .24)], seat)], .028)
    g = bev.grp("set", r, (q * (W - .02), 0, z0 + .02), rot_y=q * ang)
    b(g, (.07, y1 - y0, L - .04), (0, (y0 + y1) / 2, L / 2), paint, .02)
    Side(g, "x", -q, -q * .035).many([([(.08, y0 + .08), (L - .12, y0 + .08), (L - .12, y1 - .1), (.08, y1 - .06)], inside)], .012)
    if yt:
        s(g, (0, y1 - .02, .06), (0, yt, L * .42), .045, paint)
        s(g, (0, yt, L * .4), (0, yt, L - .08), .045, paint)
        s(g, (0, yt + .02, L - .08), (0, y1 - .02, L - .06), .045, paint)
        quads(g, [([(0, y1, .1), (0, yt, L * .42), (0, yt, L - .08), (0, y1, L - .06)], "glass_d")])
    return g


def case(r, w, h, d, at, key="leather", yaw=0.0, strap="canvas", grip=True, rot=None):
    """Suitcase, at = middle of its foot."""
    p = bev.grp("set", r, at, rot=rot, rot_y=yaw)
    b(p, (w, h, d), (0, h / 2, 0), key, .03 if w > .75 else 0)
    boxes(p, [(.05, h + .02, d + .02, e * w * .28, -.004, 0, 0) for e in (-1, 1)], strap)
    if grip:
        bx(p, (.2, .04, .05), (0, h * .55, -d / 2 - .02), "black")
    return p


def roll(r, p0, p1, rad, key, tie="leather_d", n=8):
    """Rolled mattress or carpet, a spiral on its ends."""
    a, e = Vector(p0), Vector(p1)
    log(r, p0, p1, rad, key, n)
    d = (e - a).normalized()
    for at, v in ((a, -d), (e, d)):
        art(r, tuple(at), tuple(v), [dsc(0, 0, rad * .62, 6)], key.split()[0], .012)
        art(r, tuple(at), tuple(v), [dsc(0, 0, rad * .3, 5)], key.split()[-1], .024)
    for t in (.22, .78):
        log(r, tuple(a.lerp(e, t) - d * .025), tuple(a.lerp(e, t) + d * .025), rad + .014, tie, n)


SHIRT = [(-.07, 0), (.07, 0), (.17, -.02), (.34, -.2), (.25, -.29), (.17, -.22), (.17, -.58), (-.17, -.58), (-.17, -.22), (-.25, -.29), (-.34, -.2), (-.17, -.02)]
PANTS = [(-.15, 0), (.15, 0), (.2, -.78), (.05, -.78), (0, -.26), (-.05, -.78), (-.2, -.78)]
SOCK = [(-.05, 0), (.05, 0), (.05, -.17), (.15, -.23), (.14, -.3), (-.05, -.3)]
DRESS = [(-.1, 0), (.1, 0), (.11, -.24), (.29, -.76), (-.29, -.76), (-.11, -.24)]
TOWEL = [(-.2, 0), (.2, 0), (.2, -.6), (-.2, -.56)]
SHEET = [(-.55, 0), (.55, 0), (.53, -.95), (.2, -.88), (-.15, -.97), (-.54, -.9)]


def hang(r, at, along, shape, key, k=1.0, lean=0.0):
    """A piece of washing. at = its middle on the line."""
    d = Vector((along[0], 0, along[2])).normalized()
    o = Vector((d.z, 0, -d.x)) * lean
    quads(r, [([tuple(Vector(at) + d * u * k + Vector((0, v * k, 0)) - o * v) for u, v in shape], key)])


def washing(r, p0, p1, items, drop=.12, w=.016):
    """Line with washing, items = [(t, shape, key, scale)]."""
    rope(r, sag(p0, p1, drop, 4), w, "canvas")
    d = Vector(p1) - Vector(p0)
    for i, (t, shape, key, k) in enumerate(items):
        P = sag(p0, p1, drop, 4)
        j = min(3, int(t * 4))
        at = Vector(P[j]).lerp(Vector(P[j + 1]), t * 4 - j)
        hang(r, at, d, shape, key, k, (.1, -.06, .04)[i % 3])


def bear_toy(r, at, yaw=0.0, k=1.0, key="wood_l", nose="black"):
    p = bev.grp("set", r, at, rot_y=yaw)
    rev(p, [(0, .06 * k), (.07 * k, .11 * k), (.2 * k, .08 * k)], (0, 0, 0), key, 6)
    ball(p, (0, .27 * k, 0), .085 * k, key, 5)
    for q in (-1, 1):
        ball(p, (q * .065 * k, .34 * k, .01), .034 * k, key, 3)
        s(p, (q * .06 * k, .04 * k, -.02), (q * .1 * k, .03 * k, -.17 * k), .06 * k, key)
        s(p, (q * .07 * k, .17 * k, 0), (q * .15 * k, .08 * k, -.06 * k), .045 * k, key)
    bx(p, (.05 * k, .04 * k, .05 * k), (0, .25 * k, -.09 * k), nose)
    return p


def flowerpot(r, at, k=1.0, key="coral_d coral", bloom="poppy", seed=1, n=5):
    pot(r, at, .1 * k, .16 * k, key, 6)
    g, x, y, z = random.Random(seed), *at
    P = []
    for i in range(n):
        a = 2 * math.pi * i / n + g.uniform(-.3, .3)
        R, h = .13 * k * g.uniform(.6, 1), .3 * k * g.uniform(.8, 1.2)
        P.append((x + math.cos(a) * R, y + h, z + math.sin(a) * R))
        quads(r, [([(x, y + .14 * k, z), (x + math.cos(a + .5) * R * .9, y + h * .7, z + math.sin(a + .5) * R * .9), P[-1], (x + math.cos(a - .5) * R * .9, y + h * .7, z + math.sin(a - .5) * R * .9)], ("grass_d", "grass")[i % 2])])
    blooms(r, P, .055 * k, bloom, seed)


def parasol(r, at, R, h, keys, n=8, tip=.32, lean=None, foot_=True, drop=0.12):
    """Sunshade with a hanging rim."""
    p = bev.grp("set", r, at, rot=lean)
    c(p, .025, h + tip, (0, (h + tip) / 2, 0), "wood_l", 5)
    rim = [polar(R, 2 * math.pi * i / n, h) for i in range(n)]
    K = keys.split()
    F = []
    for i in range(n):
        a, e = rim[i], rim[(i + 1) % n]
        F += [([(0, h + tip, 0), a, e], K[i % len(K)], (0, 1, 0)), ([(0, h + tip - .03, 0), a, e], K[i % len(K)], (0, -1, 0)),
              ([a, e, (e[0], h - drop, e[2]), (a[0], h - drop, a[2])], K[(i + 1) % len(K)], (a[0] + e[0], 0, a[2] + e[2]))]
    skin(p, F)
    ball(p, (0, h + tip, 0), .04, "wood", 5)
    if foot_:
        c(p, .2, .08, (0, .04, 0), "concrete_d", 8)
    return p


def lantern(r, at, k=1.0, key="iron", glow="glow_amber"):
    x, y, z = at
    c(r, .07 * k, .03 * k, (x, y + .015 * k, z), key, 6)
    c(r, .045 * k, .13 * k, (x, y + .095 * k, z), glow, 6)
    c(r, .075 * k, .05 * k, (x, y + .18 * k, z), key, 6, r2=.02 * k)


def boot(r, at, yaw, key="leather_d", k=1.0, rot=None):
    p = bev.grp("set", r, at, rot=rot, rot_y=yaw)
    prism(p, [(.08 * k, 0), (.08 * k, .3 * k), (-.05 * k, .3 * k), (-.06 * k, .13 * k), (-.2 * k, .08 * k), (-.21 * k, 0)], .05 * k, (0, 0, 0), key)
    return p


def tag(r, at, n, key="paper", size=.14, up=(0, 1, 0), line="hazard_d"):
    """Label of the customs people: card with a line on it."""
    w = size
    art(r, at, n, [[(-w * .5, -w), (w * .5, -w), (w * .5, w * .7), (w * .25, w), (-w * .25, w), (-w * .5, w * .7)]], key, .014, up)
    art(r, at, n, [rc(0, .1 * w, w * .7, w * .14), rc(0, -.3 * w, w * .7, w * .14)], "ink" if "ink" in C else "black", .026, up)


def loft(r, rings, key, n=6, tone=None, cap=True):
    """Body along a path: rings = [((x, y, z), half width, half height)], cross sections stand across the path."""
    P = [Vector(p) for p, _, _ in rings]
    v, f, t = [], [], []
    K = len(P)
    for i, (p, rx, ry) in enumerate(rings):
        d = (P[min(i + 1, K - 1)] - P[max(i - 1, 0)]).normalized()
        u = Vector((1, 0, 0)) if abs(d.x) < .8 else Vector((0, 0, 1))
        u = (u - d * u.dot(d)).normalized()
        w = d.cross(u)
        for j in range(n):
            a = 2 * math.pi * (j + .5) / n
            v.append(tuple(P[i] + u * math.cos(a) * rx + w * math.sin(a) * ry))
    for i in range(K - 1):
        for j in range(n):
            f.append([i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j])
            t.append(tone(i, j) if tone else 0)
    if cap:
        f += [list(range(n)), list(range((K - 1) * n, K * n))]
        t += [0, 0]
    return _from(mesh(r, v, f, key, t))


def cartwheel(r, at, R, key="wood_d", rim="iron", n=10, spokes=4, w=.06):
    """Spoked wheel, axle along x."""
    hoop(r, R - .02, w / 2, at, rim, n, 3, "x")
    for i in range(spokes):
        a = math.pi * (i + .3) / spokes
        d = Vector((0, math.cos(a), math.sin(a))) * (R - .03)
        s(r, tuple(Vector(at) + d), tuple(Vector(at) - d), .035, key)
    bx(r, (w * 2, .1, .1), at, key)


def velo(r, at, yaw, key, rot=None, k=1.0, n=9, basket=False):
    """Bicycle, front wheel to -z. at = middle on the ground."""
    p = bev.grp("set", r, at, rot=rot, rot_y=yaw)
    p.scale = (k, k, k)
    for q in (-.5, .5):
        hoop(p, .31, .022, (0, .33, q), "black", n, 3, "x")
        s(p, (0, .63, q), (0, .03, q), .012, "steel_l")
        s(p, (0, .33, q - .3), (0, .33, q + .3), .012, "steel_l")
    fr = ((0, .33, .5), (0, .33, .06), (0, .8, .2), (0, .76, -.34), (0, .33, -.5))
    for n_, (i, j) in enumerate(((0, 1), (0, 2), (1, 2), (1, 3), (2, 3), (3, 4))):
        s(p, fr[i], fr[j], (.028, .04, .052, .04, .028, .052)[n_], key)
    s(p, fr[3], (0, .99, -.29), .02, "steel")
    s(p, (-.26, .98, -.29), (.26, .98, -.29), .036, "steel_d")
    s(p, fr[2], (0, .9, .22), .03, "steel")
    bx(p, (.13, .06, .25), (0, .92, .23), "leather")
    if basket:
        rev(p, [(.76, .1), (.95, .15), (.93, .12), (.8, .08)], (0, 0, -.5), "wood_l wood", 6, tone=lambda k_, i: i % 2)
    return p


def curve_strip(r, pts, w, key, axis="x", x0=0.0, t=.01):
    """Ribbon of paper or cloth along points [(a, y)], wide along the other axis."""
    F = []
    for (a, y), (e, v) in zip(pts, pts[1:]):
        F.append(([(a, y, x0 - w / 2), (e, v, x0 - w / 2), (e, v, x0 + w / 2), (a, y, x0 + w / 2)] if axis == "x" else
                  [(x0 - w / 2, y, a), (x0 - w / 2, v, e), (x0 + w / 2, v, e), (x0 + w / 2, y, a)], key))
    return quads(r, F)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | {
    "b", "bx", "c", "mesh", "rev", "tube", "hoop", "<listcomp>", "<lambda>", "many", "box", "poly", "quad", "disc", "text", "side", "face", "curtain", "shine", "__init__"}


# ================================================================ the queue: eight cars, two lives each

def hatch(r, paint):
    """Small angular family car."""
    W, zs = .8, (-1.32, 1.22)
    hull(r, [(-1.94, .3), (-1.98, .48), (-1.95, .74), (-1.05, .9), (1.72, .95), (1.93, .88), (1.95, .5), (1.9, .3)], W, paint, zs, .4, .31)
    wheels(r, W, zs, .31, "steel_l", .2)
    cab = Cab(r, -1.12, 1.76, -.5, 1.3, .91, 1.42, .745, .6, paint, mid=(.42,), pw=.08)
    cab.shine()
    bonnet(r, .66, -1.86, .756, -1.12, .886)
    bumper(r, W, .43, -2.0, "iron", .16)
    bumper(r, W, .43, 1.98, "iron", .16)
    bx(r, (1.14, .15, .05), (0, .65, -1.965), "black")
    lamps(r, .6, .65, -1.985, .26, .15)
    lamps(r, .66, .72, 1.955, .16, .22, "red")
    seams(r, W, (-.78, .4), .36, .9, (.22,), trim=("iron", .56), zt=(-.84, .78))
    mirrors(r, W, .97, -.8)
    s(r, (.5, 1.48, -.3), (.62, 1.95, .1), .014, "steel_l")
    return cab, W


@model("Car_Hatch_A", 1500)
def hatch_a(r):
    """A kitchen under the open tailgate, the striped mattress is on the roof by day."""
    cab, W = hatch(r, "car_r")
    cab.curtain(-1, .06, .4, "cloth_w hazard", 5)
    cab.curtain(-1, .47, .9, "cloth_w hazard", 5)
    cab.curtain(1, .5, .9, "cloth_w hazard", 4)
    # tailgate up, held by a broom stick
    g = grp("set", r, (0, 1.45, 1.32), rot=(-14, 0, 0))
    b(g, (1.2, .05, .82), (0, 0, .41), "car_r", 0)
    bx(g, (.94, .02, .52), (0, -.034, .4), "glass_d")
    s(r, (.5, .94, 1.72), (.5, 1.62, 2.05), .035, "wood_l")
    cab.face(1, [([(-.86, .03), (.86, .03), (.84, .97), (-.84, .97)], "black")], .02)
    bx(r, (1.3, .04, .42), (0, .985, 1.84), "wood_l")
    b(r, (.34, .1, .22), (-.32, 1.04, 1.86), "petrol")
    rev(r, [(0, .1), (.13, .11), (.17, .05), (.19, .02)], (-.32, 1.09, 1.86), "red steel_l", 7, lambda k, i: 1 if k > 1 else 0)
    s(r, (-.42, 1.17, 1.9), (-.52, 1.26, 1.94), .03, "red")
    mug(r, (.06, .995, 1.9))
    c(r, .07, .14, (.24, 1.06, 1.88), "hazard", 6)
    for q, k in ((-1, "cloth_r"), (1, "cloth_b")):
        hang(r, (q * .32, 1.55, 2.02), (1, 0, 0), TOWEL, k, .62)
    # roof: mattress folded once, tied down
    for y, l, z in ((1.6, 1.42, .38), (1.79, 1.3, .44)):
        b(r, (1.08, .17, l), (0, y, z), "cloth_w", .05)
    boxes(r, [(.09, .395, 1.33, x, 1.512, .41, 0) for x in (-.4, -.13, .13, .4)], "tent_b")
    for z in (.05, .78):
        rope(r, [(-.64, 1.44, z), (-.57, 1.9, z), (.57, 1.9, z), (.64, 1.44, z)], .025, "hazard")
    b(r, (.42, .13, .3), (.12, 1.93, .5), "cloth_r", .04, rot_y=12)
    # shoes in front of the door, a mat
    quads(r, [([(-1.32, .02, .02), (-.9, .02, .0), (-.88, .02, .62), (-1.3, .02, .64)], "tent_g")])
    for z in (.16, .34):
        boot(r, (-1.06, .02, z), 88, "leather", .75)
    door(r, -1, W, -.78, 1.16, .36, .9, "car_r", 48, 1.36, "leather_d", "cloth_r")
    col(r, "Car", (1.7, 1.9, 4.0), (0, .95, 0))


@model("Car_Hatch_B", 1500)
def hatch_b(r):
    """Awning of a bed sheet on two broomsticks, herbs on the bonnet, yesterday's paper in the windows."""
    cab, W = hatch(r, "car_t")
    P = [([(.06, .08), (.42, .1), (.42, .92), (.06, .94)], "paper"), ([(.47, .06), (.93, .1), (.93, .94), (.47, .92)], "paper")]
    for q in (-1, 1):
        cab.side(q, P)
        cab.side(q, [([(u, t), (u + .3, t), (u + .3, t + .07), (u, t + .07)], "steel") for u in (.1, .54) for t in (.3, .45, .6)] + [([(.54, .7), (.84, .7), (.84, .84), (.54, .84)], "iron")], .028)
    # awning over the camera side
    X = [-.52, -.98, -1.44, -1.88]
    Y = [1.53, 1.6, 1.52, 1.5]
    Z = [-.72 + 1.96 * i / 6 for i in range(7)]
    cloth(r, [[(x, y - (.05 if i in (1, 2, 4, 5) and j == 2 else 0), z) for j, (x, y) in enumerate(zip(X, Y))] for i, z in enumerate(Z)], "cloth_w tent_b", lambda i, j: i % 2, .02)
    for z in (Z[0] + .05, Z[-1] - .05):
        s(r, (-1.86, 0, z), (-1.85, 1.6, z), .04, "wood_l")
        rope(r, [(-1.85, 1.56, z), (-2.12, .01, z + (.2 if z > 0 else -.2))], .015, "canvas")
    # a car seat below it and an upturned crate with the radio
    b(r, (.5, .16, .5), (-1.38, .2, .75), "cloth_r", .04)
    b(r, (.5, .5, .13), (-1.38, .48, 1.0), "cloth_r", .04, rot=(10, 0, 0))
    boxes(r, [(.5, .13, .06, -1.38, 0, z, 0) for z in (.58, .92)], "iron")
    crate(r, -1.35, .1, .42, .36, .36, 10)
    b(r, (.3, .18, .12), (-1.35, .48, .1), "petrol", .02, rot_y=80)
    s(r, (-1.35, .55, .16), (-1.3, .86, .24), .012, "steel_l")
    # herbs and a cactus on the bonnet, a kite on the roof
    for x, z, k, sd, bl in ((-.48, -1.45, 1.0, 1, "poppy hazard"), (-.12, -1.62, .9, 2, "white"), (.24, -1.42, 1.1, 3, "blossom")):
        flowerpot(r, (x, .82, z), k, ("coral_d coral", "petrol petrol_l", "steel_d steel")[sd - 1], bl, sd, 4)
    case(r, .8, .2, .5, (.2, 1.49, -.05), "leather", 6)
    case(r, .6, .16, .42, (.22, 1.69, -.03), "petrol_d", -8, "hazard_d")
    b(r, (.9, .13, .52), (.1, 1.55, .86), "tent_g", .04, rot_y=-4)
    col(r, "Car", (1.7, 1.5, 4.0), (0, .75, 0))
    col(r, "Seat", (.6, .8, .7), (-1.38, .4, .85))


def estate(r, paint):
    """Long boxy estate with a rail along the roof."""
    W, zs = .85, (-1.52, 1.42)
    hull(r, [(-2.3, .32), (-2.35, .5), (-2.32, .84), (-1.02, .94), (2.2, .97), (2.32, .9), (2.34, .5), (2.28, .32)], W, paint, zs, .41, .33)
    wheels(r, W, zs, .33, "steel", .22)
    cab = Cab(r, -1.05, 2.24, -.42, 1.96, .94, 1.46, .79, .66, paint, mid=(.29, .6), pw=.08)
    cab.shine()
    bonnet(r, .72, -2.24, .848, -1.1, .934)
    bumper(r, W, .45, -2.38, "steel_d", .15, .15)
    bumper(r, W, .45, 2.37, "steel_d", .15, .15)
    bx(r, (.86, .24, .06), (0, .7, -2.335), "black")
    boxes(r, [(.86, .025, .03, 0, .62 + i * .07, -2.37, 0) for i in range(3)], "steel_l")
    lamps(r, .63, .71, -2.35, .3, .2)
    lamps(r, .74, .76, 2.34, .14, .34, "red")
    seams(r, W, (-.82, .1, .98), .38, .93, (-.08, .8), trim=("steel_l", .6), zt=(-1.05, .96))
    mirrors(r, W, 1.0, -.76)
    for q in (-1, 1):
        s(r, (q * .56, 1.6, -.25), (q * .56, 1.6, 1.85), .045, "steel_l")
        boxes(r, [(.05, .09, .06, q * .56, 1.505, z, 0) for z in (-.22, .8, 1.8)], "steel_d")
    return cab, W


@model("Car_Estate_A", 1500)
def estate_a(r):
    """Half a dining room upside down on the roof, a bicycle on the tail, a child's drawing in the rear window."""
    cab, W = estate(r, "car_b")
    b(r, (1.36, .06, .98), (0, 1.66, .55), "wood", 0)
    bx(r, (1.16, .1, .8), (0, 1.73, .55), "wood_d")
    for x in (-.55, .55):
        for z in (.17, .93):
            bev.box("p", (.075, .62, .075), (x, 2.05, z), m("wood"), r, bevel=0, taper=.7)
    roll(r, (-.35, 1.86, .1), (-.35, 1.86, 1.35), .12, "cloth_r hazard", "leather_d", 6)
    bx(r, (.62, .3, .5), (.18, 1.92, .55), "canvas", rot_y=8)
    chair(r, .12, .6, 24, "wood_l", "wood", 2.06, rot=None, h=.8)
    rope(r, [(-.72, 1.6, .55), (-.4, 1.99, .5), (.2, 2.1, .3), (.72, 1.6, .55)], .025, "hazard")
    cab.curtain(-1, .33, .56, "tent_g grass_l", 4)
    cab.curtain(-1, .64, .92, "tent_g grass_l", 4)
    cab.curtain(1, .33, .92, "tent_g grass_l", 6)
    cab.face(1, [([(-.5, .15), (.42, .15), (.42, .9), (-.5, .9)], "paper")])
    cab.face(1, [([(-.42, .2), (.34, .2), (.34, .34), (-.42, .34)], "grass"), ([(-.25, .34), (.05, .34), (.05, .58), (-.1, .74), (-.25, .58)], "red"), ([(.16, .62), (.28, .62), (.28, .8), (.16, .8)], "hazard")], .028)
    velo(r, (0, .5, 2.6), 90, "tent_o", None, .82)
    for x in (-.3, .3):
        s(r, (x * 1.367, .6, 2.3), (x * 1.367, .775, 2.64), .06, "steel_d")
    door(r, -1, W, .1, .88, .38, .93, "car_b", 58, 1.4, "leather_d", "tent_g")
    bear_toy(r, (-.78, .62, .5), 90, 1.0, "wood_l")
    col(r, "Car", (1.8, 1.5, 4.75), (0, .75, 0))
    col(r, "Load", (1.4, .9, 1.4), (0, 2.0, .55))


@model("Car_Estate_B", 1500)
def estate_b(r):
    """A red canoe for a river nobody may cross. The dog waits too, only his basket is here just now."""
    cab, W = estate(r, "car_g")
    # canoe, keel up
    R = [(-2.35, .02, .05), (-1.95, .17, .2), (-1.1, .36, .31), (0, .44, .34), (1.1, .37, .31), (1.95, .18, .2), (2.35, .02, .05)]
    v, f, t, k = [], [], [], 5
    for z, w, h in R:
        up = .13 * (abs(z) / 2.35) ** 3
        v += [(math.cos(math.pi * j / (k - 1)) * w, 1.66 - up + math.sin(math.pi * j / (k - 1)) * h, z + .25) for j in range(k)]
    for i in range(len(R) - 1):
        for j in range(k - 1):
            f.append([i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j])
            t.append(1 if j in (0, k - 2) and False else 0)
    boat = mesh(r, v, f, "tent_r")
    boat["held"] = True
    for q in (-1, 1):
        rope(r, [(q * (w + .01), 1.665 - .13 * (abs(z) / 2.35) ** 3, z + .25) for z, w, h in R], .05, "wood_l")
    rope(r, [(0, 1.665 - .13 * (abs(z) / 2.35) ** 3 + h, z + .25) for z, w, h in R], .04, "cream")
    for z in (-.1, 1.2):
        bx(r, (1.36, .05, .06), (0, 1.645, z), "steel_d")
        rope(r, [(-.6, 1.62, z), (-.44, 1.88, z), (0, 2.03, z), (.44, 1.88, z), (.6, 1.62, z)], .035, "tent_b")
    for q in (-1, 1):
        s(r, (q * .54, 1.66, -.35), (q * .54, 1.66, 1.3), .035, "wood_l")
        bx(r, (.14, .03, .42), (q * .54, 1.67, -.5), "hazard")
    # blanket hung out of the window, blinds
    cab.side(1, [([(u, t_), (u + .26, t_), (u + .26, t_ + .1), (u, t_ + .1)], "cream") for u in (.33, .64) for t_ in (.1, .28, .46, .64, .82)])
    cab.side(-1, [([(.64, t_), (.92, t_), (.92, t_ + .1), (.64, t_ + .1)], "cream") for t_ in (.1, .28, .46, .64, .82)])
    P = []
    for i in range(5):
        for j in range(3):
            z = .06 + i * .17
            zz = lambda a: a
            P.append(([(-.875 - .012 * (i % 2), .98 - j * .17, z), (-.875 - .012 * (1 - i % 2), .98 - j * .17, z + .17), (-.89 - .012 * (1 - i % 2), .81 - j * .17, z + .17), (-.89 - .012 * (i % 2), .81 - j * .17, z)],
                      ("cloth_r", "cream", "petrol")[(i + j) % 3]))
    quads(r, P)
    # basket, bowl with bone, tyre as a seat
    rev(r, [(0, .34), (.2, .38), (.18, .32), (.07, .3)], (-1.32, 0, 1.5), "wood_l wood canvas", 8, lambda k_, i: 2 if k_ > 2 else i % 2)
    b(r, (.4, .07, .3), (-1.32, .1, 1.5), "cloth_b", .02)
    rev(r, [(0, .12), (.08, .15), (.07, .11), (.03, .09)], (-1.18, 0, .88), "red", 8)
    s(r, (-1.24, .07, .88), (-1.12, .08, .9), .04, "cream")
    rope(r, [(-.86, .62, 1.0), (-1.05, .03, 1.1), (-1.3, .14, 1.35)], .02, "red")
    # washing up dries on the bonnet
    quads(r, [([(-.5 + .14 * i, .905, -1.9 + .14 * j), (-.36 + .14 * i, .905, -1.9 + .14 * j), (-.36 + .14 * i, .915, -1.76 + .14 * j), (-.5 + .14 * i, .915, -1.76 + .14 * j)], ("cloth_w", "cloth_b")[(i + j) % 2]) for i in range(4) for j in range(3)])
    for x, z, k in ((-.4, -1.78, "white"), (-.16, -1.6, "coral")):
        rev(r, [(0, .11), (.05, .1), (.09, .05)], (x, .915, z), k, 8)
    col(r, "Car", (1.8, 1.9, 4.75), (0, .95, 0))


def pickup(r, paint):
    W, zs = .92, (-1.6, 1.42)
    hull(r, [(-2.36, .42), (-2.42, .56), (-2.38, .96), (-1.2, 1.04), (2.3, 1.02), (2.36, .5), (2.3, .42)], W, paint, zs, .48, .4)
    wheels(r, W, zs, .4, "cream", .26)
    cab = Cab(r, -1.22, .22, -.78, .08, 1.04, 1.66, .85, .72, paint, pw=.09)
    cab.shine()
    bonnet(r, .72, -2.3, .967, -1.3, 1.034)
    for q in (-1, 1):
        b(r, (.09, .3, 2.04), (q * (W - .05), 1.14, 1.33), paint, .02)
    b(r, (1.76, .3, .08), (0, 1.14, .34), paint, 0)
    bumper(r, W, .55, -2.48, "steel_l", .18, .14)
    bumper(r, W, .5, 2.42, "steel_l", .14, .14)
    bx(r, (1.0, .3, .06), (0, .8, -2.4), "black")
    boxes(r, [(.05, .3, .04, -.4 + i * .2, .65, -2.43, 0) for i in range(5)], "steel_l")
    lamps(r, .7, .8, -2.42, .24, .24, round_=True)
    lamps(r, .8, .84, 2.33, .13, .26, "red")
    seams(r, W, (-1.08, .1), .48, 1.03, (-.1,), trim=None)
    mirrors(r, W, 1.16, -1.0, "steel_l")
    for q in (-1, 1):
        bx(r, (.16, .05, 1.0), (q * (W + .03), .44, -.42), "iron")
    return cab, W


@model("Car_Pickup_A", 1500)
def pickup_a(r):
    """Somebody built a house on it: boards, a window with flowers, a stove pipe, a letter box."""
    cab, W = pickup(r, "car_t")
    w, z0, z1 = .9, .45, 2.3
    b(r, (2 * w, 1.0, z1 - z0), (0, 1.75, (z0 + z1) / 2), "wood_d", 0)
    P = []
    for q in (-1, 1):
        n = 6
        for i in range(n):
            a, e = z0 + (z1 - z0) * i / n + .012, z0 + (z1 - z0) * (i + 1) / n - .012
            P.append((.03, 1.0, e - a, q * (w + .014), 1.25, (a + e) / 2, (0, 1, 2, 1, 0, 1)[i]))
    boxes(r, P, "wood_l wood tent_g")
    boxes(r, [(2 * w / 6 - .024, 1.0, .03, -w + 2 * w * (i + .5) / 6, 1.25, z1 + .014, (1, 0, 1, 2, 0, 1)[i]) for i in range(6)], "wood_l wood wood_d")
    # roof of road signs and tar paper
    for q in (-1, 1):
        ang = q * 24
        b(r, (1.16, .05, 2.1), (q * .5, 2.42, 1.38), "roof" if q > 0 else "coral_d", 0, rot=(0, 0, -ang))
    prismz(r, [(-.9, 2.24), (.9, 2.24), (0, 2.64)], z0 + .02, z1 - .02, "wood_d")
    prismz(r, [(-.86, 2.27), (.86, 2.27), (0, 2.65)], z1 - .03, z1 + .03, "wood_l")
    c(r, .07, .7, (.5, 2.68, .8), "iron", 7)
    c(r, .12, .05, (.5, 3.05, .8), "iron", 7, r2=.03)
    S_ = Side(r, "x", -1, -w - .03)
    S_.box(1.38, 1.78, .62, .5, .05, "cream", .01)
    S_.many([(rect(1.1, 1.36, 1.56, 2.0), "glow_window"), (rect(1.4, 1.66, 1.56, 2.0), "glow_window")], .05)
    b(r, (.16, .14, .74), (-w - .13, 1.46, 1.38), "coral", 0)
    for i in range(4):
        z = 1.12 + i * .175
        blooms(r, [(-w - .14, 1.62 + .04 * (i % 2), z)], .07, ("poppy", "hazard", "poppy", "white")[i])
        shrub(r, (-w - .12, 1.55, z), (.08, .07, .09), "grass_d grass grass_l", i, 0)
    # door at the back, a step, letter box
    bx(r, (.6, .84, .05), (-.3, 1.7, z1 + .04), "petrol")
    ball(r, (-.08, 1.68, z1 + .09), .035, "brass", 5)
    text(r, "7", (-.3, 1.92, z1 + .065), (0, 0, 1), .1, "cream")
    crate(r, -.3, 2.72, .62, .34, .36, 0)
    bx(r, (.05, 1.2, .05), (.55, .6, 2.52), "wood")
    b(r, (.26, .2, .3), (.55, 1.28, 2.52), "red", 0)
    lantern(r, (-.72, 1.98, z1 + .1))
    bx(r, (.05, .04, .16), (-.72, 1.97, z1 + .06), "iron")
    col(r, "Car", (1.95, 1.3, 4.8), (0, .65, 0))
    col(r, "Hut", (1.95, 1.7, 2.0), (0, 1.9, 1.38))


@model("Car_Pickup_B", 1500)
def pickup_b(r):
    """The good sofa under a parasol, and tomatoes in the bath tub. The best seat in the queue."""
    cab, W = pickup(r, "car_g")
    # sofa, looks to the camera side
    p = put(r, .3, 1.12, 90, 1.03)
    b(p, (1.5, .3, .7), (0, .2, .0), "cloth_r", .05)
    b(p, (1.5, .62, .2), (0, .5, .34), "cloth_r", .06, rot=(8, 0, 0))
    for q in (-1, 1):
        b(p, (.2, .5, .74), (q * .76, .27, .0), "tent_r", .05)
        b(p, (.62, .12, .56), (q * .33, .39, -.05), "coral", .04)
    b(p, (.34, .3, .12), (-.42, .6, .16), "hazard", .04, rot=(14, 0, 12))
    parasol(r, (.72, 1.02, .62), 1.12, 1.9, "hazard cream", 8, .3, (-3, 0, 4), foot_=False)
    # tub with tomatoes at the tail is too long for the bed: it hangs over on two boards
    rev(r, [(0, .24), (.12, .34), (.4, .4), (.42, .44), (.38, .36)], (.42, 1.1, 2.28), "white cream soil", 9, lambda k, i: 2 if k > 3 else (1 if k == 2 else 0))
    for x in (.2, .64):
        bx(r, (.12, .07, 1.1), (x, 1.07, 2.1), "wood_l")
    for i, (x, z) in enumerate(((.28, 2.2), (.5, 2.44), (.56, 2.14))):
        s(r, (x, 1.4, z), (x, 2.05, z), .02, "wood_l")
        shrub(r, (x, 1.76, z), (.17, .22, .17), "grass_d grass grass_l", i + 3, 1, .25)
        blooms(r, [(x - .15, 1.7, z), (x - .06, 1.86, z + .14), (x + .04, 1.62, z - .15)], .045, "poppy")
    # small table with chess, cups, guitar against the cab
    c(r, .03, .4, (-.5, 1.22, 1.25), "wood", 5)
    c(r, .25, .04, (-.5, 1.43, 1.25), "wood_l", 9)
    mug(r, (-.56, 1.45, 1.16), "petrol_l")
    mug(r, (-.44, 1.45, 1.36), "coral")
    g = grp("set", r, (-.55, 1.01, .52), rot=(-16, 0, 0))
    prismz(g, [(-.17, .02), (.17, .02), (.2, .16), (.12, .3), (.15, .42), (0, .5), (-.15, .42), (-.12, .3), (-.2, .16)], -.05, .05, "wood_l")
    s(g, (0, .45, -.06), (0, 1.0, -.06), .05, "wood_d")
    art(g, (0, .24, -.05), (0, 0, -1), [dsc(0, 0, .06, 7)], "black", .012)
    for q in (-1, 1):
        cab.curtain(q, .1, .9, "tent_o cream", 6)
    b(r, (1.0, .1, .7), (0, 1.77, -.34), "tent_b", .03, rot_y=5)
    boot(r, (-.4, .99, -1.86), 20, "leather_d", .9)
    boot(r, (-.24, .99, -1.84), 8, "leather_d", .9)
    col(r, "Car", (1.95, 1.7, 4.8), (0, .85, 0))
    col(r, "Sofa", (1.2, .7, 1.8), (.35, 1.7, 1.15))


def oldtimer(r, paint):
    """Carriage of the thirties: free wings, running boards, an upright grille."""
    ring = lambda w, y0, y1, z: ([(-w, y0, z), (-w, y1 - .16, z), (-w * .62, y1, z), (w * .62, y1, z), (w, y1 - .16, z), (w, y0, z)])
    v, k = [], 6
    R = [ring(.3, .42, 1.06, -1.86), ring(.4, .4, 1.12, -1.2), ring(.55, .4, 1.16, -.62)]
    for q in R:
        v += q
    f = [[i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j] for i in range(2) for j in range(k)] + [list(range(k)), list(range(2 * k, 3 * k))]
    mesh(r, v, f, paint)
    hull(r, [(-.66, .4), (-.66, 1.12), (-.6, 1.18), (1.34, 1.18), (1.62, 1.04), (1.72, .7), (1.62, .4)], .66, paint, ch=.07)
    cab = Cab(r, -.6, 1.42, -.44, 1.2, 1.17, 1.68, .625, .57, paint, mid=(.46,), pw=.09, lid=.1, over=.05)
    cab.shine(xs=(-.4, .15))
    top = [(-2.08, .42), (-1.98, .76), (-1.68, .89), (-1.34, .84), (-.78, .4), (.72, .4), (1.18, .84), (1.5, .89), (1.82, .76), (2.02, .44)]
    low = [(1.96, .43), (1.76, .72), (1.48, .83), (1.22, .77), (.75, .34), (-.8, .34), (-1.37, .78), (-1.66, .83), (-1.92, .72), (-2.02, .41)]
    for q in (-1, 1):
        prism(r, top + low, .185, (q * .76, 0, 0), "black")
        for z in (-1.58, 1.38):
            wheel(r, q, q * .78, z, .37, .16, "cream", 8)
            bx(r, (.1, .08, .08), (q * .82, .37, z), "brass", rot=(45, 0, 0))
        c(r, .13, .16, (q * .5, .98, -1.8), "brass", 6, "z", r2=.09)
        art(r, (q * .5, .98, -1.88), (0, 0, -1), [dsc(0, 0, .1, 8)], "cream", .012)
        s(r, (q * .3, .84, -1.78), (q * .5, .9, -1.78), .04, "brass")
        bx(r, (.09, .09, .08), (q * .78, .8, 1.8), "red")
        seams(r, .66, (-.42, .42, 1.2), .48, 1.15, (.3, 1.06), sides=(q,))
        quads(r, [([(q * (.425 + .0037 * k), .62, -1.12 + k * .02), (q * (.425 + .0037 * k), .84, -1.12 + k * .02), (q * (.433 + .0037 * k), .84, -1.08 + k * .02), (q * (.433 + .0037 * k), .62, -1.08 + k * .02)], "black") for k in (0, 6, 12)])
    for z in (-1.58, 1.38):
        c(r, .04, 1.5, (0, .37, z), "black", 4, "x")
    b(r, (.5, .72, .09), (0, .78, -1.9), "brass", 0)
    bx(r, (.4, .58, .04), (0, .77, -1.94), "black")
    art(r, (0, .77, -1.96), (0, 0, -1), [rc(-.15 + i * .1, 0, .03, .56) for i in range(4)], "brass", .013)
    ball(r, (0, 1.19, -1.9), .06, "brass", 5)
    for z in (-2.17, 2.12):
        s(r, (-.86, .5, z), (.86, .5, z), .08, "steel_l")
    for x in (-.5, .5):
        bx(r, (.06, .08, 4.3), (x, .5, -.02), "iron")
    art(r, (0, .62, -2.205), (0, 0, -1), [rc(0, 0, .4, .1)], "cream", .012)
    s(r, (0, .5, -2.18), (0, .68, -2.18), .06, "iron")
    return cab


@model("Car_Oldtimer_A", 1500)
def oldtimer_a(r):
    """Grandfather's clock travels in a blanket on the roof, face to the sky. It is always ten past ten."""
    cab = oldtimer(r, "car_k")
    # clock on its back
    g = grp("set", r, (.12, 1.8, .4), rot_y=6)
    bx(g, (.44, .24, 1.7), (0, .12, 0), "wood")
    b(g, (.58, .28, .52), (0, .14, -.86), "wood_d", .02)
    bx(g, (.54, .28, .28), (0, .14, .82), "wood_d")
    art(g, (0, .28, -.86), (0, 1, 0), [dsc(0, 0, .22, 12)], "cream", .013, up=(0, 0, -1))
    art(g, (0, .28, -.86), (0, 1, 0), [bar(0, 0, -.1, .1, .025), bar(0, 0, .12, .1, .02)], "black", .026, up=(0, 0, -1))
    art(g, (0, .24, .12), (0, 1, 0), [rc(0, 0, .26, .9)], "glass_d", .013, up=(0, 0, -1))
    art(g, (0, .24, .12), (0, 1, 0), [bar(0, .4, .03, -.1, .02), dsc(.03, -.16, .08, 8)], "brass", .026, up=(0, 0, -1))
    F = []
    for i in range(4):
        z = .28 + i * .13
        F.append(([(-.24, .262, z), (.24, .262, z), (.24, .262, z + .13), (-.24, .262, z + .13)], ("cloth_r", "cream")[i % 2]))
        for q in (-1, 1):
            F.append(([(q * .24, .262, z), (q * .24, .262, z + .13), (q * .36, .0, z + .13), (q * .36, .0, z)], ("cloth_r", "cream")[i % 2]))
    quads(g, F)
    for z in (-.4, .7):
        rope(r, [(-.66, 1.74, z + .4), (-.14, 2.04, z + .42), (.36, 2.04, z + .38), (.66, 1.74, z + .4)], .025, "canvas")
    # trunk on a rack behind, hat boxes
    bx(r, (1.0, .05, .5), (0, .72, 1.94), "iron")
    case(r, .92, .5, .42, (0, .745, 1.95), "leather", 180, "leather_d")
    c(r, .2, .24, (-.18, 1.365, 1.93), "blossom", 9)
    c(r, .212, .06, (-.18, 1.47, 1.93), "cream", 9)
    c(r, .16, .2, (.24, 1.345, 1.96), "petrol", 9)
    # spare wheel in the wing, lace in the windows
    for q in (-1, 1):
        if q < 0:
            wheel(r, q, q * .7, -.98, .32, .14, "cream", 9, .84)
        cab.curtain(q, .1, .42, "cream white", 4, .5)
        cab.curtain(q, .54, .88, "cream white", 4, .5)
    # step with a tea service
    for x, z, k in ((-.82, .1, "white"),):
        mug(r, (x, .4, z), k)
    rev(r, [(0, .07), (.08, .1), (.14, .05), (.17, .02)], (-.82, .4, .36), "white petrol_l", 6, lambda k, i: 1 if k == 1 else 0)
    s(r, (-.82, .49, .3), (-.82, .55, .2), .025, "white")
    col(r, "Car", (1.9, 1.85, 4.3), (0, .92, 0))


@model("Car_Oldtimer_B", 1500)
def oldtimer_b(r):
    """The wedding had to happen somewhere. Garlands, tins on strings, and the gramophone still on the bonnet."""
    cab = oldtimer(r, "car_w")
    # garlands of flowers from the grille to the roof and round the rim of it
    def garland(pts, seed, n, line=True):
        if line:
            rope(r, pts, .03, "grass")
        g = random.Random(seed)
        q = [Vector(p) for p in pts]
        P = []
        for i in range(n):
            t = (i + .5) / n * (len(q) - 1)
            j = min(len(q) - 2, int(t))
            p = q[j].lerp(q[j + 1], t - j)
            P.append((p.x, p.y + .03, p.z))
        blooms(r, P, .068, "blossom blossom_d white poppy", seed, 4)
    for q in (-1, 1):
        garland([(q * .06, 1.22, -1.86), (q * .28, 1.18, -1.3), (q * .5, 1.24, -.62), (q * .56, 1.76, -.44)], 3 + q, 6)
        garland(sag((q * .64, 1.74, -.4), (q * .64, 1.74, .42), .14, 2) + sag((q * .64, 1.74, .42), (q * .64, 1.74, 1.24), .14, 2)[1:], 8 + q, 6, q < 0)
    # board at the tail
    b(r, (1.16, .46, .04), (0, 1.36, 1.68), "cream", 0, rot=(-10, 0, 0))
    bx(r, (.9, .05, .3), (0, 1.13, 1.58), "wood")
    n = Vector((0, .18, 1)).normalized()
    text(r, "JUST", (0, 1.47, 1.7), tuple(n), .11, "red", t=.03)
    text(r, "MARRIED", (0, 1.24, 1.74), tuple(n), .1, "red", t=.03)
    # tins on strings
    for i, (x, z) in enumerate(((-.45, 2.75), (-.02, 2.95), (.4, 2.72))):
        rope(r, [(x * .7, .5, 2.13), (x, .02, 2.42), (x, .05, z - .06)], .014, "canvas")
        c(r, .055, .15, (x, .056, z), ("steel_l", "red", "hazard", "petrol_l")[i], 5, rot=(90, 30 * i, 0))
    # gramophone
    bx(r, (.36, .2, .36), (0, 1.22, -1.1), "wood")
    c(r, .15, .025, (0, 1.332, -1.1), "black", 9)
    tube(r, [(0, 1.3, -.95), (0, 1.52, -.93), (-.04, 1.62, -1.02)], .022, "brass", 5)
    g = grp("set", r, (-.04, 1.6, -1.0), rot=(-50, 28, 0))
    rev(g, [(0, .025), (.2, .07), (.34, .22), (.32, .19), (.2, .02)], (0, 0, 0), "brass hazard", 7, lambda k, i: i % 2)
    # veil over the roof, top hat, cake on the running board
    b(r, (.5, .03, .5), (-.1, 1.8, .2), "black", 0)
    rev(r, [(0, .156), (.05, .156), (.05, .14), (.24, .16)], (-.1, 1.805, .2), "black red", 7, lambda k, i: 1 if k == 0 else 0)
    P = []
    for i in range(4):
        x0, x1 = -.5 + i * .25, -.25 + i * .25
        P += [([(x0, 1.795, .72), (x1, 1.795, .72), (x1 * 1.05, 1.8, 1.3), (x0 * 1.05, 1.8, 1.3)], ("white", "blossom_l")[i % 2]),
              ([(x0 * 1.05, 1.8, 1.3), (x1 * 1.05, 1.8, 1.3), (x1 * 1.2, 1.28 + .08 * (i % 2), 1.62), (x0 * 1.2, 1.28 + .08 * ((i + 1) % 2), 1.62)], ("white", "blossom_l")[i % 2])]
    quads(r, P)
    rev(r, [(0, .185), (.03, .185), (.03, .17), (.13, .17), (.13, .115), (.25, .115), (.25, .065), (.35, .065)], (-.8, .4, .1), "white blossom", 6, lambda k, i: (1, 1, 0, 1, 0, 1, 0)[k])
    bx(r, (.05, .06, .05), (-.8, .77, .1), "red")
    col(r, "Car", (1.9, 1.85, 4.3), (0, .92, 0))


def van(r, paint):
    """High delivery van."""
    W, zs = .95, (-1.55, 1.4)
    hull(r, [(-2.3, .34), (-2.36, .52), (-2.3, .98), (-1.86, 1.14), (-1.24, 2.02), (-1.0, 2.14), (2.26, 2.2), (2.36, 2.06), (2.36, .34)], W, paint, zs, .43, .34, ch=.07)
    wheels(r, W, zs, .34, "steel", .23)
    n = Vector((0, .62, -.88)).normalized()
    at = (0, 1.58, -1.55)
    art(r, at, tuple(n), [[(-.78, -.44), (.78, -.44), (.74, .45), (-.74, .45)]], "glass_d", .013)
    art(r, at, tuple(n), [[(-.5, -.36), (-.32, -.36), (-.02, .38), (-.2, .38)], [(.02, -.36), (.1, -.36), (.4, .38), (.32, .38)]], "glass", .026)
    for q in (-1, 1):
        S_ = Side(r, "x", q, q * W)
        S_.many([([(-1.6, 1.22), (-.62, 1.22), (-.62, 1.86), (-1.24, 1.86)], "glass_d")], .013)
        S_.many([([(-1.3, 1.26), (-1.16, 1.26), (-.94, 1.82), (-1.08, 1.82)], "glass")], .026)
        bx(r, (.2, .26, .08), (q * (W + .06), 1.36, -1.5), "iron")
    seams(r, W, (-.52,), .42, 1.9, (-.7,), trim=("iron", .72), zt=(-1.0, .9))
    bumper(r, W, .46, -2.42, "iron", .2, .16)
    bumper(r, W, .44, 2.42, "iron", .14, .14)
    bx(r, (1.0, .2, .05), (0, .78, -2.35), "black")
    lamps(r, .72, .79, -2.36, .3, .2)
    lamps(r, .86, 1.0, 2.36, .12, .36, "red")
    return W


@model("Car_Van_A", 1500)
def van_a(r):
    """The big family: two bunks behind the sliding door, a rope of lamps, everybody's shoes."""
    W = van(r, "car_b")
    S_ = Side(r, "x", -1, -W)
    z0, z1 = -.42, 1.02
    S_.many([(rect(z0, z1, .46, 1.88), "black")], .014)
    S_.many([(rect(z0 + .04, z1 - .04, 1.24, 1.32), "wood_l"), (rect(z0 + .04, z1 - .04, .52, .62), "wood_l"),
             (rect(z0 + .06, z1 - .34, .62, .8), "tent_b"), (rect(z0 + .06, z1 - .4, 1.32, 1.5), "cloth_r"), ([(z1 - .32, .62), (z1 - .06, .62), (z1 - .08, .84), (z1 - .3, .84)], "cream"),
             ([(z1 - .38, 1.32), (z1 - .06, 1.32), (z1 - .08, 1.54), (z1 - .34, 1.54)], "cream")], .028)
    # a leg and a blanket hang out
    quads(r, [([(-W - .03, 1.42, z0 + .1 + .16 * i), (-W - .03, 1.42, z0 + .26 + .16 * i), (-W - .1 - .02 * (i % 2), .98 + .05 * (i % 2), z0 + .27 + .16 * i), (-W - .1 - .02 * ((i + 1) % 2), .98 + .05 * ((i + 1) % 2), z0 + .11 + .16 * i)], ("cloth_r", "hazard")[i % 2]) for i in range(4)])
    # the door slid back
    b(r, (.07, 1.5, 1.4), (-W - .07, 1.18, 1.76), "car_b", .02)
    Side(r, "x", -1, -W - .105).many([(rect(1.2, 2.3, 1.24, 1.76), "glass_d")], .012)
    s(r, (-W - .02, 1.96, -.45), (-W - .02, 1.96, 2.2), .05, "iron")
    # lamps along the rail
    for i in range(6):
        ball(r, (-W - .08, 1.84 - .05 * (i % 2), -.4 + i * .28), .04, "glow_window", 4)["held"] = True
    rope(r, [(-W - .06, 1.89, -.5), (-W - .08, 1.86, .2), (-W - .06, 1.9, 1.08)], .016, "black")
    # step, shoes in a row by size
    b(r, (.34, .18, .9), (-W - .28, .09, .3), "wood", 0)
    for i in range(5):
        k = 1 - .13 * i
        boot(r, (-W - .28, .18, -.04 + i * .17), 90, ("leather_d", "leather", "petrol", "red", "hazard")[i], .8 * k)
    # roof: rack with everything
    for q in (-1, 1):
        s(r, (q * .74, 2.3, -.8), (q * .74, 2.3, 2.1), .045, "steel_d")
    boxes(r, [(1.5, .04, .05, 0, 2.26, z, 0) for z in (-.7, .3, 1.2, 2.0)] + [(.05, .16, .05, q * .74, 2.14, z, 0) for q in (-1, 1) for z in (-.7, .6, 2.0)], "steel_d")
    case(r, .8, .24, .5, (-.26, 2.28, -.42), "leather", 4)
    case(r, .62, .22, .44, (-.2, 2.52, -.4), "petrol", -10, "hazard_d")
    b(r, (.6, .4, .8), (.34, 2.48, .5), "wood_l", 0, rot_y=3)
    b(r, (.62, .1, .82), (.34, 2.71, .5), "tent_o", .03, rot_y=3)
    roll(r, (-.45, 2.44, .1), (-.45, 2.44, 1.5), .16, "tent_g cream")
    c(r, .3, .12, (.3, 2.34, 1.5), "steel_l", 9)
    c(r, .24, .3, (.3, 2.5, 1.5), "steel", 9)
    bx(r, (.06, .26, .32), (-.36, 2.29, 1.8), "red")
    for q in (-1, 1):
        s(r, (.5 + q * .16, .5, 2.48), (.5 + q * .16, 2.32, 2.44), .04, "steel_l")
    boxes(r, [(.32, .03, .03, .5, .75 + i * .34, 2.465, 0) for i in range(5)], "steel_l")
    col(r, "Car", (2.0, 2.3, 4.8), (0, 1.15, 0))


@model("Car_Van_B", 1500)
def van_b(r):
    """Sun deck on the roof, and the whole side painted by the children of lane two."""
    W = van(r, "car_w")
    # mural on the camera side, lies under the trim strip's height
    S_ = Side(r, "x", -1, -W)
    S_.many([(rect(-.4, 2.2, .82, 1.0), "grass"), ([(1.3, 1.0), (1.72, 1.0), (1.72, 1.3), (1.51, 1.52), (1.3, 1.3)], "coral"), (dsc(-.02, 1.72, .16, 9), "hazard"),
             ([(.5, 1.0), (.58, 1.0), (.58, 1.3), (.5, 1.3)], "wood"), (dsc(.54, 1.45, .2, 8), "grass_d"), (heart(2.02, 1.78, .13), "poppy")], .014)
    S_.many([([(1.45, 1.0), (1.56, 1.0), (1.56, 1.2), (1.45, 1.2)], "petrol")] + [(bar(-.02 + math.cos(a) * .2, 1.72 + math.sin(a) * .2, -.02 + math.cos(a) * .3, 1.72 + math.sin(a) * .3, .03), "hazard") for a in [math.pi * i / 4 for i in range(8)]]
            + [(bar(.88 + .14 * i, 1.0, .88 + .14 * i, 1.2, .03), ("poppy", "petrol", "hazard")[i]) for i in range(3)] + [(dsc(.88 + .14 * i, 1.3, .055, 7), ("poppy", "petrol", "hazard")[i]) for i in range(3)], .028)
    S_.many([(bar(.8, 1.13, 1.24, 1.13, .02), "black"), (bar(.9, 1.72, 1.1, 1.8, .03), "sky_d"), (bar(1.1, 1.8, 1.3, 1.7, .03), "sky_d")], .042)
    # planks, rail of broomsticks, deck chair, shade
    z0, z1 = -.92, 2.2
    boxes(r, [(1.86, .05, (z1 - z0) / 8 - .02, 0, 2.24, z0 + (z1 - z0) * (i + .5) / 8, i % 3 % 2) for i in range(8)], "wood_l wood")
    P = [(-.88, z0 + .05), (-.88, .6), (-.88, z1 - .05), (.88, z1 - .05), (.88, .6), (.88, z0 + .05)]
    boxes(r, [(.05, .5, .05, x, 2.28, z, 0) for x, z in P], "wood_d")
    for (x0, a), (x1, e) in zip(P, P[1:]):
        s(r, (x0, 2.76, a), (x1, 2.76, e), .045, "wood_l")
    F, Z = [], [(-.62, 2.95), (-.32, 2.5), (.02, 2.42), (.42, 2.5), (.72, 2.62)]
    for i, ((a, y), (e, v)) in enumerate(zip(Z, Z[1:])):
        for j in range(4):
            x = -.42 + j * .15
            F.append(([(x, y, a), (x + .15, y, a), (x + .15, v, e), (x, v, e)], ("tent_r", "cream")[j % 2]))
    quads(r, F)
    for x in (-.45, .21):
        s(r, (x, 2.95, -.64), (x, 2.29, .42), .04, "wood")
        s(r, (x, 2.62, .74), (x, 2.29, -.4), .04, "wood")
    parasol(r, (.45, 2.29, .1), 1.05, 1.25, "tent_b cream", 8, .28, (0, 0, 4))
    # sun shower: black barrel with a rose; pots
    c(r, .26, .6, (.4, 2.62, 1.7), "black", 9, "x")
    boxes(r, [(.08, .1, .5, x, 2.285, 1.7, 0) for x in (.2, .6)], "wood_d")
    tube(r, [(.12, 2.6, 1.72), (-.1, 2.62, 1.9), (-.1, 2.7, 2.5), (-.1, 2.44, 2.62)], .022, "steel", 4)
    c(r, .09, .05, (-.1, 2.46, 2.62), "steel_l", 7, r2=.04)
    flowerpot(r, (-.62, 2.29, 1.3), 1.2, "petrol petrol_l", "hazard white", 4)
    flowerpot(r, (-.6, 2.29, 1.75), 1.0, "coral_d coral", "poppy", 6, 4)
    for q in (-1, 1):
        s(r, (-.55 + q * .16, .5, 2.49), (-.55 + q * .16, 2.85, 2.41), .04, "wood_l")
    boxes(r, [(.32, .03, .03, -.55, .75 + i * .36, 2.45, 0) for i in range(6)], "wood_l")
    col(r, "Car", (2.0, 2.3, 4.8), (0, 1.15, 0))


def micro(r, paint, z=-1.2, shut=True):
    """Bubble car, two metres, the door is its face. z = its middle."""
    g = put(r, 0, z)
    a = [(-1.0, .3), (-1.12, .52), (-1.1, .8), (-.96, 1.14), (-.7, 1.36), (-.3, 1.46), (.2, 1.42), (.62, 1.22), (.95, .88), (1.06, .58), (1.0, .3)]
    hull(g, a, .66, paint, (-.62, .62), .33, .25, ch=.13, n=5)
    bx(g, (.3, .16, 1.4), (0, .28, 0), "black")
    for z in (-.62, .62):
        bx(g, (1.24, .06, .06), (0, .25, z), "black")
    for q in (-1, 1):
        wheel(g, q, q * .56, -.62, .25, .17, "cream", 9)
        wheel(g, q, q * .56, .62, .25, .17, "cream", 9)
        S_ = Side(g, "x", q, q * .66)
        S_.many([([(-.8, .86), (-.02, .86), (-.02, 1.26), (-.32, 1.29), (-.62, 1.2)], "glass_d"), ([(.05, .86), (.68, .86), (.5, 1.12), (.2, 1.25), (.05, 1.26)], "glass_d")], .013)
        S_.many([([(-.58, .9), (-.46, .9), (-.3, 1.24), (-.42, 1.2)], "glass")], .026)
        S_.box(0, .62, 1.3, .045, .03, "steel_l", .005)
        c(g, .11, .2, (q * .58, .74, -.98), paint, 7, "z", r2=.07)
        art(g, (q * .58, .74, -1.08), (0, 0, -1), [dsc(0, 0, .09, 8)], "cream", .012)
        bx(g, (.1, .1, .06), (q * .45, .62, 1.03), "red")
    if shut:
        art(g, (0, .97, -1.03), (0, .34, -.92), [[(-.5, -.12), (.5, -.12), (.46, .16), (-.46, .16)]], "glass_d", .02)
        art(g, (0, 1.25, -.83), (0, .72, -.7), [[(-.46, -.14), (.46, -.14), (.42, .14), (-.42, .14)]], "glass_d", .02)
    s(g, (-.55, .42, -1.08), (.55, .42, -1.08), .08, "steel_l")
    s(g, (-.5, .4, 1.04), (.5, .4, 1.04), .07, "steel_l")
    return g


@model("Car_Micro_A", 1500)
def micro_a(r):
    """Bubble car with a home-made teardrop on the hook, big enough for one and a half people."""
    micro(r, "car_r", -1.22)
    s(r, (0, .38, -.2), (0, .38, .5), .07, "iron")
    # teardrop
    top = [(.42, .34), (.34, .62), (.46, 1.06), (.82, 1.38), (1.28, 1.42), (1.78, 1.2), (2.2, .82), (2.4, .46), (2.36, .34)]
    hull(r, top, .68, "mint", (1.32,), .34, .28, ch=.05, n=5)
    S_ = Side(r, "x", -1, -.68)
    S_.many([([(.42, .36), (.96, .36), (.96, .66), (.4, .66)], "cream"), ([(1.68, .36), (2.3, .36), (2.3, .5), (2.24, .62), (1.68, .62)], "cream")], .013)
    for q in (-1, 1):
        wheel(r, q, q * .6, 1.32, .28, .18, "cream", 9)
        S2 = Side(r, "x", q, q * .68)
        S2.many([([(.72, .7), (1.2, .7), (1.2, 1.22), (.9, 1.24), (.72, 1.08)], "wood_l")], .026)
        S2.disc(.98, .98, .15, .04, "brass", 10)
        S2.disc(.98, .98, .115, .054, "glow_window", 10)
    F = []
    P = [(z, y + .012) for z, y in top[2:8]]
    for i, ((a, y), (e, v)) in enumerate(zip(P, P[1:])):
        F.append(([(-.3, y, a), (.3, y, a), (.3, v, e), (-.3, v, e)], "cream", (0, 1, .2)))
    skin(r, F)
    n = Vector((0, .42, .38)).normalized()
    art(r, (0, 1.01, 1.99), tuple(n), [rc(0, 0, .8, .32)], "wood_l", .03)
    art(r, (0, 1.01, 1.99), tuple(n), [rc(0, 0, .7, .22)], "cloth_r cream", .043)
    art(r, (0, 1.01, 1.99), tuple(n), [rc(-.23 + .23 * i, 0, .1, .22) for i in range(3)], "cream", .056)
    for q in (-1, 1):
        bx(r, (.12, .1, .05), (q * .52, .52, 2.37), "red")
    c(r, .06, .3, (.42, 1.45, 1.1), "steel_l", 6)
    c(r, .1, .04, (.42, 1.62, 1.1), "steel_l", 6, r2=.03)
    # a line from car to trailer, skis for a winter that has passed, an umbrella
    s(r, (-.1, 1.36, .82), (-.1, 1.95, .82), .03, "wood_l")
    s(r, (-.1, 1.42, -1.3), (-.1, 1.95, -1.3), .03, "wood_l")
    washing(r, (-.1, 1.93, -1.3), (-.1, 1.93, .82), [(.13, SOCK, "red", .9), (.24, SOCK, "red", .9), (.42, SHIRT, "cloth_w", .75), (.62, PANTS, "cloth_b", .62), (.8, SOCK, "hazard", .9), (.9, SOCK, "hazard", .9)], .08)
    case(r, .62, .2, .44, (.12, 1.44, -1.32), "leather", 8)
    case(r, .46, .16, .36, (.14, 1.64, -1.3), "cloth_r", -6, "cream")
    # folding stool with a teapot in front of the door
    stool(r, -1.05, 1.0, .36, .15, "tent_o", "wood")
    rev(r, [(0, .07), (.07, .09), (.13, .04), (.16, .015)], (-1.05, .36, 1.0), "petrol", 7)
    col(r, "Car", (1.4, 1.5, 2.3), (0, .75, -1.22))
    col(r, "Trailer", (1.4, 1.45, 2.1), (0, .72, 1.38))


@model("Car_Micro_B", 1500)
def micro_b(r):
    """The smallest car with the highest load. Its face is open, that is the breakfast table."""
    g = micro(r, "car_y", -.62, shut=False)
    # dark way in and the door as a table
    art(g, (0, .86, -1.115), (0, .1, -1), [[(-.5, -.42), (.5, -.42), (.5, .1), (-.5, .1)]], "black", .02)
    art(g, (0, 1.12, -.965), (0, .4, -.9), [[(-.5, -.14), (.5, -.14), (.46, .16), (-.46, .16)]], "black", .02)
    art(g, (0, .72, -1.115), (0, .1, -1), [[(-.4, -.2), (.4, -.2), (.4, .08), (-.4, .08)]], "cloth_r", .034)
    d = grp("set", r, (-.55, 0, -1.72), rot_y=-20)
    prism(d, [(0, .4), (-.07, .52), (-.05, .84), (.1, 1.16), (.16, 1.12), (.02, .82), (.0, .52), (.06, .4)], .52, (-.6, 0, 0), "car_y")
    art(d, (-.6, 1.0, .08), (0, -.4, 1), [[(-.4, -.12), (.4, -.12), (.38, .14), (-.38, .14)]], "glass_d", .014)
    bx(d, (.3, .06, .1), (-.02, .62, -.02), "iron")
    b(d, (.9, .04, .36), (-.6, .74, .2), "wood_l", 0)
    mug(d, (-.8, .76, .2), "white")
    flat(d, [(dsc(-.5, .22, .1, 8), "white")], .774)
    bx(d, (.12, .05, .08), (-.5, .79, .22), "straw")
    # tower on the roof
    bx(r, (1.1, .05, .06), (0, 1.47, -1.1), "steel_d")
    bx(r, (1.1, .05, .06), (0, 1.47, -.45), "steel_d")
    bx(r, (.5, .2, .4), (0, 1.42, -.78), "wood_d")
    b(r, (1.14, .07, 1.0), (0, 1.52, -.76), "wood_d", 0)
    case(r, .98, .3, .66, (0, 1.555, -.78), "leather", 3)
    case(r, .74, .24, .56, (.04, 1.855, -.76), "petrol", -5, "hazard_d")
    bx(r, (.8, .26, .54), (-.03, 2.225, -.78), "cloth_r", rot_y=8)
    case(r, .6, .2, .44, (.06, 2.355, -.74), "tent_g", -9, "cream")
    # bird cage and stool on top
    rev(r, [(0, .19), (.04, .19), (.3, .18), (.44, .08), (.48, 0)], (.02, 2.555, -.74), "brass glass_d", 7, lambda k, i: 1 if k in (1, 2) else 0)
    boxes(r, [(.018, .3, .018, .02 + math.cos(math.pi * i / 4) * .185, 2.58, -.74 + math.sin(math.pi * i / 4) * .185, 0) for i in range(4)], "brass")
    ball(r, (-.17, 2.72, -.82), .05, "hazard", 4)
    bx(r, (.03, .07, .03), (.02, 3.05, -.74), "brass")
    for q in (-1, 1):
        rope(r, [(q * .56, 1.5, -1.1), (q * .53, 1.88, -.98), (q * .45, 2.4, -.92), (0, 2.57, -.9)], .022, "hazard")
        rope(r, [(q * .56, 1.5, -.42), (q * .5, 2.1, -.56), (0, 2.57, -.58)], .022, "hazard")
    s(r, (-.52, 1.42, -.42), (-.42, 2.5, -.4), .05, "black")
    # wooden handcart behind
    s(r, (0, .42, .4), (0, .5, 1.05), .06, "wood_d")
    b(r, (.96, .06, 1.3), (0, .5, 1.62), "wood", 0)
    for q in (-1, 1):
        boxes(r, [(.04, .1, 1.3, q * .47, .55 + i * .14, 1.62, i) for i in range(2)] + [(.06, .36, .06, q * .45, .5, z, 0) for z in (1.02, 2.2)], "wood_l tent_b")
        cartwheel(r, (q * .58, .38, 1.66), .38, "wood_l", "iron", 9, 4)
    boxes(r, [(.94, .1, .04, 0, .55 + i * .14, z, i) for i in range(2) for z in (.99, 2.25)], "wood_l tent_b")
    c(r, .17, .42, (-.18, .74, 1.34), "petrol", 7)
    bx(r, (.36, .3, .4), (.22, .68, 1.6), "canvas_d")
    for i, (x, y, z) in enumerate(((-.2, .62, 1.9), (.02, .62, 2.05), (.22, .62, 1.98))):
        ball(r, (x, y, z), .11, ("coral", "hazard", "poppy")[i % 3], 5)
    col(r, "Car", (1.4, 2.4, 2.3), (0, 1.2, -.62))
    col(r, "Cart", (1.3, .9, 1.4), (0, .45, 1.62))


def taxi(r, paint, lift=0.0):
    """Round-shouldered saloon with fins of chrome and the checker band."""
    W, zs = .87, (-1.48, 1.42)
    hull(r, [(-2.22, .32), (-2.36, .46), (-2.34, .7), (-2.18, .84), (-1.05, .93), (1.4, .95), (2.2, .9), (2.4, .76), (2.38, .46), (2.26, .32)], W, paint, zs, .41, .33, ch=.08)
    cab = Cab(r, -1.05, 1.52, -.42, .92, .94, 1.45, .77, .62, paint, mid=(.46,), pw=.09, lid=.08)
    cab.shine()
    bonnet(r, .68, -2.1, .846, -1.15, .922)
    for q in (-1, 1):
        S_ = Side(r, "x", q, q * W)
        for j in range(2):
            S_.many([(rect(-1.0 + .1 * (2 * i + j), -.9 + .1 * (2 * i + j), .68 + .07 * j, .75 + .07 * j), "black") for i in range(10)], .013)
        c(r, .125, .05, (q * .66, .66, -2.32), "steel_l", 8, "z")
        art(r, (q * .66, .66, -2.345), (0, 0, -1), [dsc(0, 0, .1, 8)], "cream", .012)
        c(r, .08, .06, (q * .7, .68, 2.38), "red", 8, "z")
    seams(r, W, (-.84, .16, 1.0), .38, .92, (-.02, .82))
    bumper(r, W, .46, -2.42, "steel_l", .13)
    bumper(r, W, .46, 2.44, "steel_l", .13)
    bx(r, (.84, .15, .05), (0, .66, -2.34), "steel_d")
    boxes(r, [(.84, .02, .03, 0, .61 + .05 * i, -2.37, 0) for i in range(3)], "steel_l")
    mirrors(r, W, 1.0, -.78, "steel_l")
    # sign
    b(r, (.86, .24, .2), (0, 1.65, .02), "cream", .02)
    for e in (-1, 1):
        text(r, "TAXI", (0, 1.65, .02 + e * .1), (0, 0, e), .105, "black")
    return cab, W


@model("Car_Taxi_A", 1500)
def taxi_a(r):
    """The meter has been running for eleven weeks: the receipt comes out of the window and down the road. Two feet in socks, asleep."""
    cab, W = taxi(r, "car_y")
    wheels(r, W, (-1.48, 1.42), .33, "steel_l", .22)
    # receipt
    curve_strip(r, [(-.7, 1.2), (-.86, 1.24), (-.97, 1.1), (-1.0, .7), (-1.03, .3), (-1.12, .06), (-1.4, .02), (-1.62, .1), (-1.8, .03), (-2.0, .02)], .2, "paper", "x", -.3)
    quads(r, [([(-1.9 + .1 * math.sin(i), .02 + .015 * (i % 2), -.42 + .34 * i), (-1.68 + .1 * math.sin(i), .02 + .015 * (i % 2), -.42 + .34 * i), (-1.68 + .1 * math.sin(i + 1), .02 + .015 * ((i + 1) % 2), -.08 + .34 * i), (-1.9 + .1 * math.sin(i + 1), .02 + .015 * ((i + 1) % 2), -.08 + .34 * i)], "paper") for i in range(5)])
    skin(r, [([(-1.86 + .1 * math.sin(i + .3), .046, -.3 + .34 * i), (-1.74 + .1 * math.sin(i + .3), .046, -.3 + .34 * i), (-1.74 + .1 * math.sin(i + .3), .046, -.24 + .34 * i), (-1.86 + .1 * math.sin(i + .3), .046, -.24 + .34 * i)], "steel", (0, 1, 0)) for i in range(5)])
    # feet out of the rear window
    for z, k in ((.5, "cloth_r"), (.68, "cloth_r")):
        s(r, (-.62, 1.12, z), (-.98, 1.14, z + .02), .1, "petrol")
        s(r, (-.94, 1.14, z + .02), (-1.12, 1.14, z + .03), .09, k)
        b(r, (.09, .22, .09), (-1.12, 1.2, z + .03), k, 0)
    bx(r, (.012, .05, .04), (-1.17, 1.3, .53), "blossom")
    # sun shade, blanket and chess on the bonnet
    cab.face(-1, [([(-.84 + .28 * i, .08), (-.56 + .28 * i, .08), (-.56 + .28 * i, .9), (-.84 + .28 * i, .9)], ("steel_l", "hazard")[i % 2]) for i in range(6)], .04)
    g = grp("set", r, (-.1, .91, -1.62), rot=(-4, 12, 0))
    b(g, (.56, .08, .56), (0, .005, 0), "wood_d", 0)
    skin(g, [([(-.24 + .12 * i, .06, -.24 + .12 * j), (-.12 + .12 * i, .06, -.24 + .12 * j), (-.12 + .12 * i, .06, -.12 + .12 * j), (-.24 + .12 * i, .06, -.12 + .12 * j)], ("cream", "wood")[(i + j) % 2], (0, 1, 0)) for i in range(4) for j in range(4)])
    for i, (x, z) in enumerate(((-.18, .18), (-.06, .06), (.06, .18), (.18, -.06), (-.18, -.18), (.06, -.18))):
        c(g, .032, .13, (x, .115, z), "white" if i < 3 else "black", 5, r2=.012)
    # hats of the passengers and a basket on the roof
    b(r, (.7, .2, .5), (.02, 1.63, .52), "wood_l", .03, rot_y=-8)
    b(r, (.72, .06, .52), (.02, 1.74, .52), "cloth_b", .02, rot_y=-8)
    c(r, .2, .02, (-.12, 1.78, .5), "straw", 9)
    c(r, .11, .1, (-.12, 1.83, .5), "straw", 8, r2=.09)
    col(r, "Car", (1.85, 1.5, 4.8), (0, .75, 0))


@model("Car_Taxi_B", 1500)
def taxi_b(r):
    """Sold its wheels for soup, stands on bricks. Its engine too: roses grow there now. A bead curtain for a door."""
    cab, W = taxi(r, "car_y")
    for q in (-1, 1):
        for z in (-1.48, 1.42):
            c(r, .13, .1, (q * .7, .33, z), "rust", 8, "x")

            boxes(r, [(.26, .1, .42, q * .62, .12 * i, z - .42 * (1 if z < 0 else -1), i % 2) for i in range(3 if q < 0 else 2)], "coral_d coral")
        cab.curtain(q, .54, .94, "poppy_d blossom_d", 5)
    for z in (-1.48, 1.42):
        bx(r, (1.4, .08, .08), (0, .33, z), "black")
    bx(r, (.2, .16, 3.0), (0, .33, -.03), "black")
    # bonnet up, a bed of roses
    skin(r, [([(-.68, .98, -2.0), (.68, .98, -2.0), (.68, 1.0, -1.15), (-.68, 1.0, -1.15)], "soil", (0, 1, 0))])
    boxes(r, [(1.44, .12, .05, 0, .87, -2.03, 0), (1.44, .12, .05, 0, .9, -1.12, 0), (.05, .12, .9, -.7, .885, -1.57, 0), (.05, .12, .9, .7, .885, -1.57, 0)], "wood_l")
    g = random.Random(4)
    P = []
    for i in (0, 1, 2, 3, 5, 6, 7):
        x, z = -.52 + (i % 3) * .5 + g.uniform(-.1, .1), -1.84 + (i // 3) * .27 + g.uniform(-.06, .06)
        h = g.uniform(.18, .34)
        shrub(r, (x, 1.02 + h * .4, z), (.17, h * .62, .15), "grass_d grass grass_l", i, 0, .2)
        P += [(x + g.uniform(-.1, .1), 1.03 + h, z + g.uniform(-.1, .1)) for _ in range(2)]
    blooms(r, P, .06, "poppy blossom white", 5)
    h = grp("set", r, (0, .98, -1.08), rot=(-62, 0, 0))
    b(h, (1.5, .05, 1.0), (0, 0, -.5), "car_y", .02)
    s(r, (.62, .98, -1.9), (.62, 1.72, -1.5), .025, "steel")
    # bead curtain in the front door hole, a mat, a sign
    S_ = Side(r, "x", -1, -W)
    S_.many([(rect(-.8, .12, .38, .92), "black")], .026)
    s(r, (-.64, 1.43, -.4), (-.64, 1.43, .1), .06, "wood")
    for i in range(6):
        z = -.72 + i * .15
        y = 1.42 if z > -.4 else .96
        x = -.9
        s(r, (x + .06, min(y, 1.42), z), (x - .02, .46 + .05 * (i % 2), z), .035, ("red", "hazard", "petrol_l")[i % 3])
    b(r, (.5, .03, .8), (-1.25, .015, -.34), "tent_g", 0)
    b(r, (.06, .3, .62), (-.9, .66, 1.5), "cream", 0)
    text(r, "NO FARE", (-.93, .66, 1.5), (-1, 0, 0), .058, "red", t=.013)
    # a tyre swing is all that is left, cushion on the boot, pigeon-grey blanket on the roof
    F = []
    for i in range(6):
        for j in range(3):
            z, x = -.18 + .36 + j * .24, -.72 + i * .24
            e = lambda q: (q, 1.545 if abs(q) < .6 else 1.3, 0)
            a, d = e(x), e(x + .24)
            F.append(([(a[0], a[1], z), (d[0], d[1], z), (d[0], d[1], z + .24), (a[0], a[1], z + .24)], ("tent_b", "cream", "coral")[(i + j) % 3]))
    quads(r, F)
    b(r, (1.0, .14, .5), (0, 1.0, 1.9), "cloth_r", .05)
    b(r, (.34, .1, .3), (-.25, 1.1, 1.92), "hazard", .04, rot_y=20)
    col(r, "Car", (1.85, 1.6, 4.8), (0, .8, 0))


def police(r, paint):
    """Square cross-country car of the border police."""
    W, zs = .86, (-1.28, 1.14)
    hull(r, [(-1.98, .48), (-2.02, .62), (-2.0, 1.08), (-1.0, 1.14), (1.98, 1.14), (2.02, .6), (1.96, .48)], W, paint, zs, .47, .4, ch=.04)
    cab = Cab(r, -.98, 1.98, -.84, 1.94, 1.13, 1.82, .82, .77, paint, mid=(.3, .62), pw=.09, lid=.08, over=.04)
    cab.shine(xs=(-.7, .3))
    bonnet(r, .66, -1.92, 1.085, -1.06, 1.137)
    bx(r, (.05, .62, .05), (0, 1.47, -.94), paint)
    for q in (-1, 1):
        for z in zs:
            prism(r, [(z - .62, .56), (z - .5, .94), (z + .5, .94), (z + .62, .56), (z + .54, .56), (z + .42, .88), (z - .42, .88), (z - .54, .56)], .06, (q * (W + .03), 0, 0), "black")
        S_ = Side(r, "x", q, q * W)
        S_.many([(rect(-.72, .58, .74, .94), "blue"), (rect(1.7, 1.95, .74, .94), "blue"), (rect(-1.98, -1.84, .74, .94), "blue")], .013)
        S_.text("POLICE", -.07, .765, .1, "white", .026, .2, 1.45)
        c(r, .12, .06, (q * .62, .86, -2.02), "cream", 7, "z")
        bx(r, (.12, .2, .05), (q * .76, .82, 2.02), "red")
        s(r, (q * .84, 1.12, -.98), (q * 1.0, 1.24, -1.0), .03, "iron")
        bx(r, (.05, .26, .18), (q * 1.02, 1.32, -1.0), "iron")
    seams(r, W, (-.82, .12, .92), .52, 1.12, (-.04, .76))
    bx(r, (1.86, .18, .2), (0, .56, -2.08), "iron")
    bx(r, (.72, .3, .05), (0, .84, -2.0), "black")
    boxes(r, [(.05, .42, .05, x, .62, -2.16, 0) for x in (-.4, .4)] + [(.9, .05, .05, 0, 1.02, -2.16, 0)], "iron")
    bx(r, (1.7, .14, .1), (0, .56, 2.06), "iron")
    c(r, .36, .24, (.3, 1.14, 2.11), "rubber", 9, "z")
    c(r, .2, .06, (.3, 1.14, 2.24), "white", 9, "z")
    return cab, W


@model("Car_Police_A", 1500)
def police_a(r):
    """Still on duty, more or less: washing on the bull bar, boots on the bonnet, a kettle on the engine."""
    cab, W = police(r, "car_w")
    wheels(r, W, (-1.28, 1.14), .4, "steel_d", .24)
    bx(r, (1.3, .06, .22), (0, 1.94, -.3), "iron")
    for q, k in ((-1, "blue"), (1, "red")):
        b(r, (.46, .16, .2), (q * .36, 2.04, -.3), k, .02)
    c(r, .06, .2, (0, 2.05, -.36), "steel_l", 7, "z", r2=.13)
    # fishing rods, a net and a cool box on the roof
    for x, dz in ((.5, 0), (.62, .1)):
        s(r, (x, 1.95, 1.9), (x - .06, 2.15, -1.7 + dz), .022, "wood_l")
    bx(r, (.62, .32, .42), (-.3, 2.06, .5), "petrol_l")
    bx(r, (.64, .08, .44), (-.3, 2.24, .5), "white")
    hoop(r, .24, .015, (.3, 2.0, 1.2), "steel", 9, 3)
    skin(r, [([(.3 + math.cos(math.pi * i / 4) * .23, 1.985, 1.2 + math.sin(math.pi * i / 4) * .23) for i in range(8)], "canvas", (0, 1, 0))])
    s(r, (.3, 2.0, 1.42), (.24, 1.96, 1.88), .025, "wood")
    # boots, thermos, checkers on the bonnet
    boot(r, (-.42, 1.1, -1.44), -8, "black", 1.05)
    boot(r, (-.22, 1.1, -1.42), 6, "black", 1.05)
    c(r, .06, .24, (.26, 1.23, -1.4), "red", 7)
    c(r, .045, .06, (.26, 1.37, -1.4), "steel_l", 7)
    mug(r, (.44, 1.11, -1.5), "white")
    hang(r, (-.18, 1.0, -2.2), (1, 0, 0), SOCK, "olive", 1.0)
    hang(r, (.12, 1.0, -2.2), (1, 0, 0), SOCK, "olive", 1.0)
    # driver's jacket on a hanger, peaked cap on the mirror, rear door open with paper heaps
    p = put(r, -.93, .3, 90, 1.66)
    quads(p, [([(u * 1.15, v * 1.15, 0) for u, v in SHIRT], "blue")])
    bx(p, (.05, .05, .04), (0, .02, 0), "steel")
    boxes(p, [(.03, .03, .012, .03, -.2 - .13 * i, -.012, 0) for i in range(3)], "brass")
    c(r, .13, .05, (-1.02, 1.48, -1.0), "blue", 8)
    c(r, .15, .06, (-1.02, 1.53, -1.0), "blue_d", 8)
    door(r, -1, W, .92, .8, .52, 1.12, "car_w", 60, 1.76, "iron", None)
    boxes(r, [(.3, .1, .26, -.72 + .02 * (i % 2), .54 + .1 * i, 1.35, i % 2) for i in range(5)], "paper cream")
    col(r, "Car", (1.9, 1.95, 4.2), (0, .97, 0))


@model("Car_Police_B", 1500)
def police_b(r):
    """Nobody has given an order for a long time. An armchair on the roof, a garden in the lamp bar, grass in the wheels."""
    cab, W = police(r, "car_w")
    wheels(r, W, (-1.28, 1.14), .4, "rust", .24)
    # lamp bar as a flower box
    b(r, (1.34, .16, .24), (0, 1.97, -.52), "blue", 0)
    skin(r, [([(-.62, 2.062, -.62), (.62, 2.062, -.62), (.62, 2.062, -.42), (-.62, 2.062, -.42)], "soil", (0, 1, 0))])
    for i in range(5):
        x = -.5 + i * .25
        shrub(r, (x, 2.12, -.52), (.13, .11, .11), "grass_d grass grass_l", i, 0, .2)
        blooms(r, [(x - .04, 2.25 + .05 * (i % 2), -.56), (x + .06, 2.2, -.46)], .055, "hazard white coral", i)
    # armchair, looks to the camera
    p = put(r, .08, .62, 42, 1.9)
    bx(p, (.86, .3, .78), (0, .17, 0), "leather")
    b(p, (.86, .74, .22), (0, .52, .36), "leather", .07, rot=(9, 0, 0))
    for q in (-1, 1):
        b(p, (.2, .3, .76), (q * .4, .44, -.02), "leather_d", 0)
    bx(p, (.5, .1, .5), (0, .36, -.08), "cloth_r")
    b(p, (.17, .07, .1), (.4, .63, -.18), "black", 0)
    parasol(r, (.6, 1.9, 1.35), .85, 1.35, "olive canvas", 6, .24, (0, 0, 7), foot_=False)
    boxes(r, [(1.3, .05, .1, 0, 1.885, z, 0) for z in (.2, 1.05)], "wood")
    # rust, a missing headlamp, weeds, a bird in the spare wheel
    for q, z, w, h in ((-1, .3, .4, .2), (-1, -1.75, .2, .3), (1, 1.4, .3, .26)):
        streak(r, (q * W, 1.12, z), w, h, "rust", "x", q, .04)
    g = random.Random(7)
    for i in range(7):
        q = -1 if i % 3 else 1
        z = g.choice((-1.28, 1.14, 0)) + g.uniform(-.5, .5)
        tuft(r, (q * (W + g.uniform(.02, .2)), 0, z), 3, .05, g.uniform(.24, .5), "grass grass_l grass_d", i, .03, 18)
    for q in (-1, 1):
        cab.side(q, [([(.68, .1), (.92, .1), (.92, .9), (.68, .9)], "canvas")])
    rev(r, [(0, .17), (.09, .2), (.08, .15), (.03, .12)], (-.45, 1.08, -1.5), "straw canvas_d", 6, lambda k, i: i % 2)
    for x, z in ((-.46, -1.5),):
        ball(r, (x, 1.15, z), .045, "sky", 4)
    s(r, (.35, 1.8, 1.8), (.35, 2.95, 1.95), .025, "steel_d")
    quads(r, [([(.35, 2.9, 1.94), (.35, 2.6, 1.91), (.6, 2.68, 1.98), (.86, 2.6, 1.94), (.86, 2.9, 1.97), (.6, 2.96, 2.0)], "cloth_w")])
    col(r, "Car", (1.9, 1.95, 4.2), (0, .97, 0))


# ================================================================ the big ones of the queue

@model("Car_Flat", 1200)
def flat_car(r):
    """What the tank leaves: a car as high as a table, the tracks printed across its back."""
    g = random.Random(3)
    top = [(-2.2, .12), (-2.3, .2), (-2.22, .36), (-1.3, .43), (-.85, .33), (-.3, .52), (.35, .4), (.8, .47), (1.5, .36), (2.1, .42), (2.25, .22), (2.15, .1)]
    o = hull(r, top, .98, "car_b", ch=.1)
    for v in o.data.vertices:
        if v.co.z > .15:
            v.co.x *= 1 + .07 * math.sin(v.co.y * 5)
            v.co.z += .035 * math.sin(v.co.y * 7 + v.co.x * 3)
    # roof pressed into the body, broken windows round it
    p = bev.grp("set", r, (.03, .47, .25), rot=(2, 7, 1.5))
    b(p, (1.28, .09, 1.5), (0, 0, 0), "car_b", .03)
    for q in (-1, 1):
        s(p, (q * .66, -.01, -.7), (q * .86, -.06, -1.05), .07, "car_b")
        s(p, (q * .66, -.01, .72), (q * .8, -.06, 1.12), .08, "car_b")
        s(p, (0, -.0, q * .72), (0, -.05, q * 1.1), .03, "car_b")
    # windscreen and rear window squeezed out in front of it and behind it
    for z0, z1, y0, y1 in ((-1.12, -.56, .435, .5), (1.06, 1.48, .5, .43)):
        skin(r, [([(-.68, y0 + .02, z0), (.7, y0 + .03, z0 - .06), (.62, y1 + .02, z1), (-.6, y1 + .02, z1 + .05)], "glass_d", (0, 1, 0))])
        skin(r, [([(x, max(y0, y1) + .035, z0 + d), (x + .03, max(y0, y1) + .035, z0 + d), (x + .2, max(y0, y1) + .045, z1 - d), (x + .16, max(y0, y1) + .045, z1 - d)], "glass", (0, 1, 0)) for x, d in ((-.4, .05), (.05, .12), (.3, .06), (-.1, .16))])
    # track prints: two bands of bars, a little askew, the paint scraped off below them
    tr = bev.grp("set", r, (0, 0, 0), rot_y=5)
    H = lambda z: .5 + (.05 if -.6 < z < 1.0 else 0) - (.09 if z < -1.15 or z > 1.35 else 0)
    for x in (-.46, .56):
        flat_ = [(([(x - .3 + .03 * math.sin(i * 3), z), (x + .3, z + .02), (x + .27 + .04 * math.sin(i * 2), z + .17), (x - .28, z + .15)]), "steel") for i, z in enumerate([-1.86 + .28 * k for k in range(14)]) if i % 4 == 1]
        for pts, k in flat_:
            zc = pts[0][1]
            skin(tr, [([(a, H(zc) + .012, z) for a, z in pts], k, (0, 1, 0))])
        boxes(tr, [(.52, .035, .07, x, H(-1.95 + i * .28) - .005, -1.95 + i * .28, 0) for i in range(15) if i not in (4, 11)], "rubber")
    # wheels squeezed out flat
    for x, z, a in ((-1.14, -1.42, 8), (1.13, -1.3, -12), (-1.16, 1.36, -6), (1.12, 1.44, 10)):
        w = put(r, x, z, a)
        c(w, .34, .13, (0, .066, 0), "rubber", 10)
        art(w, (0, .131, 0), (0, 1, 0), [dsc(0, 0, .19, 8)], "steel_l", .012, up=(0, 0, 1))
    # bumpers, a lamp on its wire, glass, a hub cap that rolled away
    b(r, (1.9, .1, .12), (.1, .07, -2.42), "steel_l", 0, rot_y=7)
    b(r, (1.7, .1, .12), (-.12, .06, 2.4), "steel_l", 0, rot_y=-9)
    c(r, .1, .07, (-.62, .13, -2.52), "cream", 8, rot=(70, 20, 0))
    bx(r, (.22, .1, .06), (.6, .27, -2.27), "cream")
    P = []
    for i in range(26):
        a, q = g.uniform(0, 6.28), g.uniform(.8, 1.25)
        x, z, k = math.cos(a) * 1.25 * q, math.sin(a) * 2.3 * q, g.uniform(.04, .09)
        P.append(([(x + math.cos(a * 7 + t) * k, z + math.sin(a * 7 + t) * k) for t in (0, 1.9, 4.1)], g.choice(("glass", "glass", "white"))))
    flat(r, P, .03)
    c(r, .16, .05, (-1.5, .025, .2), "steel_l", 9, r2=.1)
    # a suitcase popped open, still full
    q_ = put(r, -1.36, .72, 24)
    bx(q_, (.5, .06, .36), (0, .03, 0), "leather")
    bx(q_, (.44, .06, .3), (0, .07, 0), "cloth_r")
    b(q_, (.5, .05, .36), (0, .2, .23), "leather_d", 0, rot=(-70, 0, 0))
    hang(r, (-1.0, .56, .1), (0, 0, 1), TOWEL, "cloth_w", .7, .3)
    col(r, "Car", (2.0, .5, 4.6), (0, .25, 0))


@model("Car_Camper", 2500)
def camper(r):
    """Six metres of holiday that never began. The awning is up, the flowers are watered, the dish listens to the other side."""
    W, zs = 1.08, (-1.95, 1.75)
    hull(r, [(-2.9, .36), (-2.98, .54), (-2.92, 1.0), (-2.36, 1.16), (-1.95, 1.78), (-2.62, 1.96), (-2.76, 2.2), (-2.62, 2.66), (-2.3, 2.8), (2.78, 2.8), (2.95, 2.62), (2.95, .38)],
         W, "car_w", zs, .44, .36, ch=.07)
    for y in (.95, 2.6):
        bx(r, (.42, .05, .16), (.62, y, 3.0), "steel_l")
    wheels(r, W, zs, .36, "steel_l", .24)
    n = Vector((0, .41, -.62)).normalized()
    art(r, (0, 1.47, -2.155), tuple(n), [[(-.9, -.33), (.9, -.33), (.88, .33), (-.88, .33)]], "glass_d", .013)
    art(r, (0, 1.47, -2.155), tuple(n), [[(-.6, -.27), (-.4, -.27), (-.1, .27), (-.3, .27)], [(.0, -.27), (.08, -.27), (.38, .27), (.3, .27)]], "glass", .026)
    art(r, (0, 2.42, -2.69), (0, .29, -.96), [rc(0, 0, 1.3, .3)], "glass_d", .02)
    art(r, (0, 2.42, -2.69), (0, .29, -.96), [rc(-.45, 0, .28, .3), rc(.45, 0, .28, .3)], "cloth_r", .034)
    bumper(r, W, .5, -3.02, "iron", .2, .16)
    bumper(r, W, .48, 3.0, "iron", .16, .14)
    bx(r, (1.0, .2, .06), (0, .8, -2.95), "black")
    lamps(r, .78, .82, -2.96, .26, .2)
    lamps(r, .9, .95, 2.95, .14, .34, "red")
    for q in (-1, 1):
        S_ = Side(r, "x", q, q * W)
        S_.many([(rect(-2.36, 2.88, 1.02, 1.12), "tent_o"), (rect(-2.3, 2.88, .9, .97), "coral_d"), ([(-2.72, 2.18), (-2.0, 2.18), (-2.0, 2.28), (-2.74, 2.28)], "tent_o")], .013)
        S_.many([([(-2.24, 1.2), (-1.5, 1.2), (-1.5, 1.68), (-1.9, 1.68)], "glass_d")], .013)
        bx(r, (.2, .28, .08), (q * (W + .07), 1.42, -2.1), "iron")
        # big window with a frame and curtains
        a0, a1 = (.95, 2.3) if q < 0 else (-.9, 1.6)
        S_.box((a0 + a1) / 2, 1.78, a1 - a0 + .12, .74, .05, "steel_l", .0)
        S_.many([(rect(a0, a1, 1.46, 2.1), "glow_window")], .038)
        S_.many([([(a0, 1.46), (a0 + .16, 1.46), (a0 + .32, 2.1), (a0, 2.1)], "cloth_r"), ([(a1 - .16, 1.46), (a1, 1.46), (a1, 2.1), (a1 - .32, 2.1)], "cloth_r"), (rect(a0 + .33, a1 - .33, 1.94, 2.1), "cloth_r")], .052)
    # window box with flowers
    b(r, (.18, .16, 1.4), (-W - .1, 1.32, 1.62), "wood", 0)
    for i in range(5):
        shrub(r, (-W - .1, 1.44, 1.06 + i * .28), (.11, .12, .15), "grass_d grass grass_l", i, 0, .2)
    blooms(r, [(-W - .14 + .06 * (i % 2), 1.57 + .04 * (i % 3), .98 + i * .145) for i in range(9)], .06, "poppy white blossom", 2)
    # door, open: dark way in, lit step, the leaf folded back
    S_ = Side(r, "x", -1, -W)
    S_.many([(rect(-.62, .12, .5, 2.16), "black")], .026)
    S_.many([(rect(-.56, .06, 1.3, 2.1), "glow_window"), (rect(-.5, .0, .56, 1.0), "wood_d")], .04)
    for i in range(6):          # strings of beads
        s(r, (-W - .05, 2.12, -.52 + i * .11), (-W - .05, 1.24 + .06 * (i % 2), -.52 + i * .11), .025, ("tent_b", "hazard", "poppy")[i % 3])
    g = grp("set", r, (-W, 0, -.64), rot_y=196)
    b(g, (.05, 1.66, .72), (0, 1.34, .37), "car_w", 0)
    bx(g, (.02, .5, .44), (.034, 1.76, .38), "glass_d")
    b(r, (.42, .22, .7), (-W - .26, .11, -.25), "steel_d", 0)
    bx(r, (.36, .03, .62), (-W - .26, .235, -.25), "tent_g")
    # awning
    X = [-W - .02, -1.62, -2.12, -2.62]
    Z = [-.75 + 3.4 * i / 8 for i in range(9)]
    cloth(r, [[(x, 2.42 - .13 * j - (.05 if i % 2 and 0 < j < 3 else 0), z) for j, x in enumerate(X)] for i, z in enumerate(Z)], "tent_o cream", lambda i, j: i % 2, .02)
    valance(r, Z[0], Z[-1], 2.03, -2.62, 8, .2, "tent_o cream", "x")
    for z in (Z[0] + .06, Z[-1] - .06):
        s(r, (-2.58, 0, z), (-2.58, 2.05, z), .045, "steel_l")
        rope(r, [(-2.58, 2.0, z), (-2.95, .01, z + (.35 if z > 0 else -.35))], .015, "canvas")
    # under it: carpet, a table with checkered cloth, two chairs
    flat(r, [(rect(-2.4, -1.34, .55, 2.5), "cloth_b"), ], .02)
    flat(r, [(rect(-2.3, -1.44, .65, .75), "cream"), (rect(-2.3, -1.44, 2.3, 2.4), "cream"), (rect(-2.3, -2.2, .75, 2.3), "cream"), (rect(-1.54, -1.44, .75, 2.3), "cream")], .034)
    c(r, .04, .7, (-1.85, .37, 1.5), "steel", 6)
    c(r, .4, .04, (-1.85, .73, 1.5), "cloth_r", 10)
    rev(r, [(.6, .42), (.755, .41)], (-1.85, 0, 1.5), "cloth_r cream", 10, lambda k, i: i % 2)
    rev(r, [(0, .08), (.1, .1), (.17, .04)], (-1.8, .755, 1.56), "petrol", 7)
    mug(r, (-1.98, .755, 1.42))
    mug(r, (-1.72, .755, 1.36), "coral")
    chair(r, -1.88, .92, 185, "tent_b", "steel", seat="tent_b")
    chair(r, -1.86, 2.1, -4, "tent_b", "steel", seat="tent_b")
    # roof: dish, hatch, rubber boat, box
    b(r, (.6, .1, .6), (.3, 2.84, -.9), "steel_l", .02)
    g = grp("set", r, (-.5, 2.8, -1.7), rot=(0, 50, 0))
    c(g, .04, .52, (0, .2, 0), "steel_d", 5)
    rev(g, [(0, 0), (.05, .24), (.12, .36), (.09, .24)], (0, .4, 0), "white steel_l", 9, lambda k, i: 1 if k == 2 else 0, rot=(-52, 0, 0))
    s(g, (0, .4, 0), (0, .66, -.34), .03, "steel_d")
    P = [(math.cos(t) * .42 * (1 if abs(math.sin(t)) < .8 else .75), 0, math.sin(t) * .95) for t in [2 * math.pi * (i + .5) / 9 for i in range(9)]]
    q_ = grp("set", r, (-.25, 2.93, 1.25), rot_y=9)
    tube(q_, P, .15, "tent_o", 5, loop=True)
    skin(q_, [([(x * .95, -.05, z * .95) for x, _, z in P], "petrol", (0, 1, 0))])
    s(q_, (-.42, .13, -.2), (.5, .15, .4), .035, "wood_l")
    bx(q_, (.16, .05, .3), (.56, .18, .44), "wood", rot_y=60)
    c(r, .1, .3, (.75, 2.9, 1.9), "steel_l", 7)
    c(r, .16, .06, (.75, 3.06, 1.9), "steel_l", 7, r2=.05)
    for q in (-1, 1):
        s(r, (.62 + q * .17, .6, 3.06), (.62 + q * .17, 2.95, 3.0), .04, "steel_l")
    boxes(r, [(.34, .03, .03, .62, .85 + i * .34, 3.03, 0) for i in range(6)], "steel_l")
    S2 = Side(r, "z", 1, 2.95)
    S2.box(-.3, 1.75, 1.06, .72, .05, "steel_l", .0)
    S2.many([(rect(-.77, .17, 1.45, 2.05), "glass_d")], .038)
    S2.many([([(-.77, 1.45), (-.62, 1.45), (-.5, 2.05), (-.77, 2.05)], "cloth_r"), ([(.02, 1.45), (.17, 1.45), (.17, 2.05), (-.1, 2.05)], "cloth_r")], .052)
    # clothes line to the awning pole, gas bottle
    c(r, .16, .46, (-W - .22, .23, 2.72), "red", 8)
    c(r, .06, .1, (-W - .22, .5, 2.72), "steel_d", 6)
    washing(r, (-2.58, 1.9, -.69), (-2.2, 1.55, -2.4), [(.2, SHIRT, "tent_b", .8), (.48, DRESS, "coral", .85), (.75, SHIRT, "cream", .6)], .06)
    s(r, (-2.2, 0, -2.4), (-2.2, 1.6, -2.4), .05, "wood_l")
    col(r, "Body", (2.2, 2.8, 6.0), (0, 1.4, 0))
    col(r, "Table", (.85, .8, 1.7), (-1.85, .4, 1.5))


@model("Car_BakeryTruck", 2500)
def bakery(r):
    """Baked for the whole queue. A pretzel as big as a wheel turns the camp's noses, two loaves are left."""
    W, zs = 1.02, (-1.75, 1.6)
    hull(r, [(-2.5, .32), (-2.6, .5), (-2.56, .98), (-2.24, 1.2), (-2.06, 1.9), (-1.78, 2.2), (2.42, 2.3), (2.6, 2.12), (2.62, .32)], W, "car_b", zs, .43, .35, ch=.08)
    wheels(r, W, zs, .35, "cream", .22)
    n = Vector((0, .18, -.7)).normalized()
    art(r, (0, 1.56, -2.15), tuple(n), [rc(-.42, 0, .76, .54), rc(.42, 0, .76, .54)], "glass_d", .013)
    art(r, (0, 1.56, -2.15), tuple(n), [[(-.62, -.22), (-.46, -.22), (-.26, .22), (-.42, .22)], [(.26, -.22), (.42, -.22), (.62, .22), (.46, .22)]], "glass", .026)
    # snout: ribs, round lamps, a moustache of a bumper
    boxes(r, [(1.0, .045, .05, 0, .56 + i * .085, -2.6 + .008 * i, 0) for i in range(5)], "steel_l")
    for q in (-1, 1):
        c(r, .15, .12, (q * .74, .86, -2.56), "steel_l", 9, "z")
        art(r, (q * .74, .86, -2.62), (0, 0, -1), [dsc(0, 0, .12, 9)], "cream", .012)
        bx(r, (.2, .24, .08), (q * (W + .07), 1.5, -1.98), "iron")
        S_ = Side(r, "x", q, q * W)
        S_.many([([(-1.92, 1.3), (-1.2, 1.3), (-1.2, 1.88), (-1.78, 1.88)], "glass_d"), (rect(-1.09, -1.07, .42, 1.98), "black")], .013)
        boxes(r, [(.04, .035, 1.9, q * (W + .005), .5 + i * .11, -.02, 0) for i in range(3)], "cream")
    bumper(r, W, .42, -2.63, "steel_l", .13)
    bumper(r, W, .42, 2.66, "steel_l", .13)
    lamps(r, .86, .8, 2.62, .13, .3, "red")
    # the shop: a real recess with shelves of bread
    S_ = Side(r, "x", -1, -W)
    z0, z1 = -.92, 1.3
    S_.many([(rect(z0, z1, 1.0, 2.0), "wood_d")], .013)
    S_.many([(rect(z0 + .06, z1 - .06, 1.44, 1.5), "wood_l"), (rect(z0 + .06, z1 - .06, 1.92, 1.97), "glow_window")], .026)
    g = random.Random(2)
    P = []
    for i in range(8):
        a = z0 + .2 + i * .26
        P.append(([(a - .1, 1.5), (a + .1, 1.5), (a + .1, 1.6), (a + .05, 1.68), (a - .05, 1.68), (a - .1, 1.6)], ("straw", "wood_l", "hazard_d")[i % 3]))
    for i in range(10):
        a = z0 + .16 + i * .21
        P.append(([(a - .05, 1.06), (a + .03, 1.06), (a + .07, 1.4), (a + .0, 1.42)], ("hazard_d", "straw")[i % 2]))
    S_.many(P, .04)
    b(r, (.44, .06, z1 - z0 + .16), (-W - .2, .99, (z0 + z1) / 2), "wood_l", 0)
    for z in (z0 + .1, z1 - .1):
        s(r, (-W - .36, .97, z), (-W - .02, .66, z), .05, "wood")
    # counter: basket of baguettes, two loaves on a board, scales, till
    rev(r, [(0, .15), (.2, .2), (.18, .16), (.1, .14)], (-W - .22, 1.02, -.62), "wood_l wood", 8, lambda k, i: i % 2)
    for i in range(4):
        a = i * 1.5
        s(r, (-W - .22 + math.cos(a) * .06, 1.1, -.62 + math.sin(a) * .06), (-W - .22 + math.cos(a) * .16, 1.62, -.62 + math.sin(a) * .16), .075, "hazard_d")
    for z in (0, .32):
        loft(r, [((-W - .22, 1.06, z - .15), .05, .03), ((-W - .22, 1.08, z - .08), .1, .085), ((-W - .22, 1.08, z + .08), .1, .085), ((-W - .22, 1.06, z + .15), .05, .03)], "hazard_d straw", 6, lambda i, j: 1 if i == 1 and j in (0, 3) else 0)
    b(r, (.26, .1, .3), (-W - .22, 1.07, .92), "red", 0)
    c(r, .12, .03, (-W - .22, 1.13, .92), "steel_l", 9)
    # striped awning
    X = [(-W - .02, 2.18), (-W - .42, 2.1), (-W - .82, 1.94)]
    Z = [z0 - .16 + (z1 - z0 + .32) * i / 8 for i in range(9)]
    cloth(r, [[(x, y - (.03 if i % 2 and j == 1 else 0), z) for j, (x, y) in enumerate(X)] for i, z in enumerate(Z)], "poppy_d cream", lambda i, j: i % 2, .02)
    valance(r, Z[0], Z[-1], 1.945, -W - .82, 8, .17, "poppy_d cream", "x")
    for z in (Z[0] + .04, Z[-1] - .04):
        s(r, (-W - .8, 1.93, z), (-W - .02, 1.62, z), .03, "iron")
    # board on the roof and the pretzel
    b(r, (.09, .5, 2.2), (-.62, 2.52, .2), "cream", 0)
    boxes(r, [(.1, .05, 2.3, -.62, y, .2, 0) for y in (2.26, 2.75)], "wood_d")
    text(r, "BREAD", (-.665, 2.53, .2), (-1, 0, 0), .24, "poppy_d", .24, .014)
    h_ = [(-.28, .1), (-.1, .4), (.07, .6), (.3, .88), (.56, .98), (.8, .84), (.84, .5), (.64, .16), (.32, -.03)]
    pts = [(x, y, -.09 if i < 3 else 0) for i, (x, y) in enumerate(h_)] + [(0, -.08, 0)] + [(-x, y, .09 if i > 5 else 0) for i, (x, y) in enumerate(h_[::-1])]
    p = put(r, .15, 1.45, 84, 2.52)
    tube(p, pts, .115, "hazard_d", 6)
    for x, y in ((-.8, .62), (.8, .66), (-.42, .95), (.6, .97), (-.5, .06), (.45, .04), (0, -.08), (.18, .74)):
        bx(p, (.06, .06, .06), (x, y, -.12), "white", rot=(20, 30, 40))
    b(r, (.5, .3, 1.2), (.15, 2.33, 1.45), "wood", 0)
    # doors in the tail with a painted loaf
    S2 = Side(r, "z", 1, 2.62)
    S2.many([(rect(-.012, .012, .5, 2.05), "black"), (rect(-.78, -.12, 1.4, 1.92), "glass_d"), (rect(.12, .78, 1.4, 1.92), "glass_d"), (rect(-.9, .9, .62, .68), "cream"),
             ([(-.62, .84), (.62, .84), (.7, 1.0), (.56, 1.2), (.2, 1.28), (-.2, 1.28), (-.56, 1.2), (-.7, 1.0)], "straw")], .013)
    S2.many([(bar(-.36 + .3 * i, .96, -.22 + .3 * i, 1.18, .06), "hazard_d") for i in range(3)] + [(rect(-.7, -.5, 1.4, 1.92), "cloth_r"), (rect(.5, .7, 1.4, 1.92), "cloth_r")], .026)
    # chimney of the oven, sacks of flour, a ladder of trays
    c(r, .11, .8, (.55, 2.6, -.5), "steel", 8)
    c(r, .18, .07, (.55, 3.03, -.5), "steel_d", 8, r2=.05)
    sack(r, -W - .34, 1.86, 1.05, 1, "cream canvas")
    sack(r, -W - .62, 2.22, .95, 2, "cream canvas")
    b(r, (.5, .3, .32), (-W - .36, .74, 1.88), "cream", .06, rot_y=14)
    q_ = put(r, -W - .55, -1.35, 78)
    for e in (-1, 1):
        boxes(q_, [(.04, .85, .04, e * .24, 0, z, 0) for z in (-.2, .2)], "steel_l")
    boxes(q_, [(.5, .03, .44, 0, .15 + .24 * i, 0, 0) for i in range(3)], "steel")
    for i, x in ((2, -.12), (2, .1), (1, 0)):
        ball(q_, (x, .22 + .24 * i, -.02), .08, "hazard_d", 6)
    # chalk board with a crossed-out price
    b(r, (.05, .72, .5), (-W - .7, .4, .95), "wood_d", 0, rot=(0, 0, -14))
    n = Vector((-math.cos(math.radians(14)), math.sin(math.radians(14)), 0))
    at = (-W - .7 - .025, .4, .95)
    art(r, at, tuple(n), [rc(0, 0, .4, .6)], "black", .014)
    text(r, "2", (at[0], .52, .95), tuple(n), .12, "white", t=.028)
    art(r, at, tuple(n), [bar(-.13, .02, .13, .24, .03), bar(-.12, -.12, .12, -.12, .03), bar(-.12, -.2, .06, -.2, .03)], "hazard", .042)
    col(r, "Body", (2.1, 2.3, 5.3), (0, 1.15, 0))
    col(r, "Counter", (.5, 1.05, 2.4), (-W - .2, .52, .19))
    col(r, "Sacks", (.7, .9, .9), (-W - .42, .45, 2.02))


def lorry_wheels(r, zs, R, x, hub, twin=()):
    for z in zs:
        for q in (-1, 1):
            wheel(r, q, q * x, z, R, .5 if z in twin else .3, hub, 10)
        bx(r, (2 * x + (.4 if z in twin else .2), .12, .12), (0, R, z), "iron")
        bx(r, (.3, .8, .2), (0, R + .34, z), "iron")


@model("Car_Truck", 2500)
def truck(r):
    """Tarpaulin lorry of a removal firm. The side is rolled up: in it stands, complete, the living room it was meant to move."""
    W = 1.18
    # cab over the engine
    hull(r, [(-3.86, .62), (-3.94, .8), (-3.92, 1.5), (-3.72, 2.42), (-3.5, 2.56), (-2.5, 2.6), (-2.38, 2.45), (-2.36, .62)], W, "car_r", (-3.12,), .6, .5, ch=.07)
    art(r, (0, 1.96, -3.82), (0, .21, -.98), [rc(0, 0, 2.1, .74)], "glass_d", .013)
    art(r, (0, 1.96, -3.82), (0, .21, -.98), [[(-.8, -.3), (-.56, -.3), (-.2, .3), (-.44, .3)], [(.1, -.3), (.2, -.3), (.56, .3), (.46, .3)]], "glass", .026)
    s(r, (0, 1.58, -3.91), (0, 2.34, -3.745), .06, "car_r")
    boxes(r, [(1.3, .06, .05, 0, .92 + i * .12, -3.94, 0) for i in range(4)], "steel_l")
    bx(r, (2.4, .26, .2), (0, .66, -3.96), "cream")
    lamps(r, .92, .96, -3.95, .3, .22, "cream")
    for q in (-1, 1):
        S_ = Side(r, "x", q, q * W)
        S_.many([([(-3.6, 1.62), (-2.62, 1.62), (-2.62, 2.3), (-3.48, 2.3)], "glass_d"), (rect(-2.52, -2.49, .72, 2.45), "black"), (rect(-3.7, -2.5, 1.4, 1.5), "cream")], .013)
        s(r, (q * (W - .1), 2.3, -3.62), (q * (W + .22), 2.2, -3.8), .06, "iron")
        bx(r, (.06, .42, .22), (q * (W + .22), 2.02, -3.8), "iron")
        bx(r, (.7, .3, .8), (q * .78, .72, -1.7), "steel")
    # frame, wheels, platform
    for q in (-1, 1):
        bx(r, (.14, .2, 6.4), (q * .4, .84, .75), "iron")
    lorry_wheels(r, (-3.12, 1.75, 2.85), .5, 1.02, "cream", (1.75, 2.85))
    b(r, (2.42, .14, 6.0), (0, 1.03, .85), "wood_d", 0)
    boxes(r, [(2.4, .03, .56, 0, 1.1, -1.85 + .6 * i, i % 2) for i in range(10)], "wood wood_l")
    z0, z1, y0, y1 = -2.12, 3.82, 1.1, 2.72
    # headboard, far board, hoops
    b(r, (2.4, 1.2, .06), (0, 1.7, z0 + .02), "wood", 0)
    b(r, (.06, .5, 5.9), (1.18, 1.36, .85), "wood", 0)
    hoops = [z0 + .05, -.15, 1.85, z1 - .05]
    prof = [(1.2, y0), (1.2, 2.45), (.95, 2.86), (0, 3.0), (-.95, 2.86), (-1.2, 2.45)]
    for z in hoops:
        tube(r, [(x * .985, y - .015, z) for x, y in prof] + [(-1.18, y0, z)], .035, "steel", 4)
    Z = [z0 + (z1 - z0) * i / 9 for i in range(10)]
    cloth(r, [[(x, y - (.05 if i % 3 and 1 < j < 5 else 0), z) for j, (x, y) in enumerate(prof)] for i, z in enumerate(Z)], "tent_g grass_d", lambda i, j: 1 if (i, j) in ((2, 2), (6, 3)) else 0, .025)
    roll(r, (-1.24, 2.42, z0 + .02), (-1.24, 2.42, z1 - .02), .1, "tent_g", "leather_d", 6)
    quads(r, [([(-1.18, 2.42, z1 - .3), (-1.18, 2.42, z1), (-1.2, 1.12, z1 - .02), (-1.2, 1.15, z1 - .22)], "tent_g"), ([(-1.18, 2.42, z0), (-1.18, 2.42, z0 + .26), (-1.2, 1.15, z0 + .2), (-1.2, 1.12, z0)], "tent_g")])
    # patches sewn on
    art(r, (0, 3.0, 2.6), (.05, 1, 0), [rc(.5, 0, .5, .5)], "tent_o", .03, up=(0, 0, 1))
    # the living room
    flat(r, [(rect(-1.05, .55, -.75, 2.4), "cloth_r")], 1.145)
    flat(r, [(rect(-.95, .45, -.65, -.55), "hazard"), (rect(-.95, .45, 2.2, 2.3), "hazard"), (dsc(-.25, .82, .34, 8), "hazard")], 1.158)
    p = put(r, .55, .35, 78, 1.13)
    b(p, (.86, .28, .7), (0, .2, 0), "petrol", .05)
    b(p, (.86, .7, .2), (0, .5, .32), "petrol", .06, rot=(8, 0, 0))
    for q in (-1, 1):
        bx(p, (.18, .3, .7), (q * .42, .42, 0), "petrol_d")
    b(p, (.36, .3, .1), (.05, .56, .1), "hazard", 0, rot=(14, 0, 10))
    # floor lamp, book case, wall clock, table with radio
    c(r, .16, .03, (.75, 1.145, 1.08), "brass", 8)
    c(r, .02, 1.3, (.75, 1.78, 1.08), "brass", 5)
    c(r, .24, .24, (.75, 2.46, 1.08), "glow_window", 8, r2=.13)
    b(r, (.34, 1.2, 1.1), (.95, 1.74, 1.95), "wood_d", 0)
    boxes(r, [(.02, .3, 1.0, .775, 1.2 + .38 * i, 1.95, 0) for i in range(3)], "black")
    g = random.Random(6)
    boxes(r, [(.05, g.uniform(.19, .28), .07, .755, 1.2 + .38 * j, 1.56 + i * .15, g.randrange(4)) for j in range(3) for i in range(6) if g.random() < .8], "poppy_d petrol_l hazard cream")
    b(r, (.5, .05, .8), (-.3, 1.56, .75), "wood_l", 0)
    boxes(r, [(.05, .42, .05, -.3 + e * .2, 1.13, .75 + q * .34, 0) for e in (-1, 1) for q in (-1, 1)], "wood")
    b(r, (.16, .22, .36), (-.28, 1.69, .9), "wood", .02, rot_y=8)
    mug(r, (-.4, 1.585, .5), "white")
    # bed in the front, boxes and a rubber plant behind, a cat's cushion at the edge
    b(r, (1.5, .3, .84), (.25, 1.28, -1.6), "wood", 0)
    b(r, (1.44, .16, .78), (.25, 1.48, -1.6), "cloth_w", .04)
    b(r, (.9, .06, .82), (.48, 1.57, -1.6), "cloth_b", 0)
    case(r, .7, .44, .5, (.5, 1.13, 3.2), "leather", 80)
    crate(r, -.3, 3.3, .56, .44, .5, 8, 1.13)
    pot(r, (-.82, 1.13, 2.78), .17, .26, "coral_d coral", 7)
    s(r, (-.82, 1.36, 2.78), (-.84, 2.0, 2.76), .04, "wood_d")
    for i in range(6):
        a, y = i * 2.4, 1.6 + i * .1
        x, z = -.83, 2.77
        quads(r, [([(x, y, z), (x + math.cos(a + .4) * .16, y + .12, z + math.sin(a + .4) * .16), (x + math.cos(a) * .36, y + .06, z + math.sin(a) * .36), (x + math.cos(a - .4) * .16, y + .1, z + math.sin(a - .4) * .16)], "grass_d" if i % 2 else "green")])
    # stairs of crates for the visitors, a mat, a bell
    crate(r, -1.62, .8, .6, .62, .7, 0)
    b(r, (.44, .32, .6), (-2.12, .16, .84), "wood", 0, rot_y=6)
    # tail: lamps, number, washing line on the back
    lamps(r, 1.0, .92, 3.86, .2, .16, "red")
    b(r, (2.3, .1, .1), (0, .78, 3.8), "iron", 0)
    bx(r, (.05, .3, .1), (.8, .92, 3.76), "iron")
    bx(r, (.05, .3, .1), (-.8, .92, 3.76), "iron")
    washing(r, (-1.18, 2.3, 3.8), (1.18, 2.3, 3.8), [(.2, PANTS, "cloth_b", .85), (.42, SHIRT, "cloth_w", .9), (.62, SHIRT, "coral", .7), (.82, TOWEL, "hazard", .8)], .1)
    col(r, "Cab", (2.4, 2.6, 1.6), (0, 1.3, -3.14))
    col(r, "Bed", (2.42, 3.0, 6.0), (0, 1.5, .85))
    col(r, "Step", (1.0, .65, .8), (-1.8, .32, .82))


@model("Car_SchoolBus", 2500, middle=False)
def school_bus(r):
    """Lane three, bus of the primary school. Sunk to its belly in the mud: they sold the springs and stayed for the lessons.
    Walkable: door towards -x at the front, emergency door in the tail."""
    X, Z0, Z1, S_ = 1.5, -3.3, 4.7, 1.0
    fl = group(r, "Floor")
    b(fl, (2 * X - .1, .08, Z1 - Z0 - .06), (0, -.02, (Z0 + Z1) / 2), "wood", 0)
    flat(fl, [(rect(-.98, .98, -2.6, 4.3), "petrol")], .031)
    flat(fl, [(rect(-.86, .86, -2.5 + 1.7 * i, -2.5 + 1.7 * i + .09), "petrol_l") for i in range(5)], .044)
    # walls below the windows. Door hole z -3.0..-1.7 on the camera side, tail door x -.6...6
    def wall(q, a, e, y1=S_):
        b(r, (.1, y1, e - a), (q * (X - .05), y1 / 2, (a + e) / 2), "car_y", 0)
    wall(1, Z0, Z1)
    wall(-1, -1.7, Z1)
    wall(-1, Z0, -3.07)
    for q in (-1, 1):
        b(r, (X - .62, S_, .1), (q * (X + .58) / 2, S_ / 2, Z1 - .02), "car_y", 0)
        # black lines, wheel arches with the wheels up to the axle in the ground
        a = -1.7 if q < 0 else Z0
        for y in (.36, .84):
            bx(r, (.03, .06, Z1 - a - .04), (q * (X + .005), y, (a + Z1) / 2), "black")
        for z, xx in ((-4.35, 1.2), (2.9, X)):
            P = [(z + math.cos(math.pi * i / 6) * .62, .06 + math.sin(math.pi * i / 6) * .62) for i in range(7)] + [(z + math.cos(math.pi * i / 6) * .52, .06 + math.sin(math.pi * i / 6) * .52) for i in range(6, -1, -1)]
            prism(r, P, .05, (q * (xx + .03), 0, 0), "black")
            wheel(r, q, q * (xx - .06), z, .5, .2, "steel", 11, .05)
            Side(r, "x", q, q * xx).poly([(z + math.cos(math.pi * i / 6) * .53, .06 + math.sin(math.pi * i / 6) * .53) for i in range(7)], .012, "black")
    # window posts, sill
    for q in (-1, 1):
        zs = [-1.7, -.42, .86, 2.14, 3.42, Z1 - .05] if q < 0 else [Z0 + .05, -2.0, -.72, .56, 1.84, 3.12, Z1 - .05]
        boxes(r, [(.08, 1.12, .1, q * (X - .05), S_, z, 0) for z in zs], "car_y")
        bx(r, (.16, .05, Z1 - zs[0]), (q * (X - .05), S_ + .02, (zs[0] + Z1) / 2), "cream")
        bx(r, (.1, 1.12, .08), (q * .62, S_ + .56, Z1 - .02), "car_y")
    bx(r, (.13, 2.1, .12), (-X + .05, 1.05, -3.02), "car_y")
    # front bulkhead with the windscreen and the bonnet
    b(r, (2 * X - .1, 1.12, .1), (0, .56, Z0), "car_y", 0)
    mesh(r, [(-1.3, 1.1, Z0 - .02), (1.3, 1.1, Z0 - .02), (1.3, 2.06, Z0 + .0), (-1.3, 2.06, Z0 + .0), (-1.3, 1.1, Z0 + .03), (1.3, 1.1, Z0 + .03), (1.3, 2.06, Z0 + .05), (-1.3, 2.06, Z0 + .05)],
         [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [2, 3, 7, 6], [0, 3, 7, 4], [1, 2, 6, 5]], "glass_d")
    boxes(r, [(.12, 1.06, .12, x, 1.06, Z0, 0) for x in (-1.36, 0, 1.36)], "car_y")
    hull(r, [(-5.0, .02), (-5.06, .3), (-5.0, .78), (-4.8, .92), (-3.32, 1.1), (-3.3, .02)], 1.16, "car_y", ch=.1)
    bx(r, (1.3, .5, .06), (0, .5, -5.05), "black")
    boxes(r, [(1.3, .03, .04, 0, .3 + .1 * i, -5.09, 0) for i in range(5)], "steel_l")
    b(r, (2.5, .18, .16), (0, .14, -5.1), "black", 0)
    lamps(r, .86, .56, -5.07, .3, .22, "cream")
    # flowers and a mitten box on the bonnet, a snowman's hat nobody took home
    b(r, (.9, .16, .3), (-.3, 1.04, -4.2), "wood", 0, rot=(-7, 0, 0))
    for i in range(3):
        shrub(r, (-.6 + .3 * i, 1.17, -4.2), (.16, .14, .13), "grass_d grass grass_l", i, 0, .2)
    blooms(r, [(-.66 + .16 * i, 1.31 + .04 * (i % 2), -4.2 + .06 * (i % 3 - 1)) for i in range(5)], .06, "hazard poppy white", 3)
    # door folded back, step board
    b(r, (.05, 2.0, .62), (-X - .3, 1.02, -3.06), "car_y", 0, rot_y=90)
    bx(r, (.46, .7, .02), (-X - .3, 1.46, -3.095), "glass_d")
    flat(r, [(rect(-X - .75, -X + .02, -2.86, -1.84), "tent_g")], .024)
    # ---- the class room: board on the far wall, desks in two rows, teacher's table, book case
    b(r, (.06, .95, 2.5), (X - .15, 1.52, .3), "wood", 0)
    art(r, (X - .18, 1.52, .3), (-1, 0, 0), [rc(0, 0, 2.34, .8)], "petrol_d", .012)
    text(r, "123", (X - .18, 1.64, .85), (-1, 0, 0), .15, "white", .16, .026)
    art(r, (X - .18, 1.52, .3), (-1, 0, 0), [dsc(.75, .12, .13, 8), bar(.75, -.02, .75, -.26, .03), bar(.6, -.1, .9, -.1, .03), bar(-.35, -.24, .3, -.24, .02), star(.2, .14, .12), heart(-.55, -.1, .1)], "white hazard", .026, tones=[1, 0, 0, 0, 1, 0])
    for i, z in enumerate((-.75, .35, 1.45, 2.55)):
        p = put(r, -1.02, z, -90)
        b(p, (.8, .05, .5), (0, .66, -.02), ("wood_l", "coral", "tent_b", "wood_l")[i], 0)
        boxes(p, [(.05, .64, .05, e * .34, 0, q * .18, 0) for e in (-1, 1) for q in (-1, 1)], "steel_d")
        flat(p, [(rc(-.16, -.02, .2, .26), "white")], .7)
        if i % 2:
            bx(p, (.14, .06, .2), (.2, .71, 0), "poppy")
        else:
            ball(p, (.22, .73, .02), .05, "poppy", 5)
    teach = put(r, .85, -2.55, 0)
    b(teach, (1.0, .72, .5), (0, .36, 0), "wood", 0)
    bx(teach, (1.08, .05, .58), (0, .74, 0), "wood_l")
    c(teach, .08, .03, (-.3, .78, .02), "brass", 7)
    s(teach, (-.3, .78, .02), (-.3, .9, .02), .03, "brass")
    ball(teach, (-.3, 1.02, .02), .14, "tent_b", 7)
    boxes(teach, [(.26, .05, .2, .22, .765 + .05 * i, .0, i) for i in range(3)], "poppy_d hazard petrol_l")
    b(r, (.3, .9, 1.3), (X - .26, .45, 3.3), "wood_d", 0)
    g = random.Random(4)
    boxes(r, [(.05, g.uniform(.2, .28), .07, X - .42, .1 + .4 * j, 2.75 + i * .1, g.randrange(4)) for j in range(2) for i in range(11)], "poppy_d tent_b hazard cream")
    bear_toy(r, (X - .28, .9, 3.0), 90, 1.0, "wood_l")
    for i, z in enumerate((-1.9, -1.2)):        # children's drawings between the posts
        art(r, (X - .1, .56, z), (-1, 0, 0), [rc(0, 0, .42, .5)], "paper", .014)
        art(r, (X - .1, .56, z), (-1, 0, 0), [dsc(-.02, .08, .1, 7), bar(-.15, -.16, .15, -.16, .05)], ("poppy hazard", "hazard grass")[i], .028, tones=[0, 1])
    # ---- roof
    top = group(r, "Roof")
    prof = [(X + .02, 2.08), (X, 2.36), (X - .34, 2.62), (-X + .34, 2.62), (-X, 2.36), (-X - .02, 2.08), (-X + .06, 2.08), (-X + .1, 2.32), (-X + .36, 2.54), (X - .36, 2.54), (X - .1, 2.32), (X - .06, 2.08)]
    o = prismz(top, prof, Z0 - .12, Z1 + .06, "car_y")
    for z, e in ((Z0 - .09, -1), (Z1 + .03, 1)):
        prismz(top, [(X - .02, 2.07), (X - .02, 2.36), (X - .35, 2.6), (-X + .35, 2.6), (-X + .02, 2.36), (-X + .02, 2.07)], z - .02, z + .02, "car_y")
    boxes(top, [(2 * X - .72, .03, .06, 0, 2.618, z, 0) for z in (-1.9, -.5, .9, 2.3, 3.7)], "black")
    b(top, (2.0, .36, .1), (0, 2.42, Z0 - .13), "black", 0)
    text(top, "SCHOOL", (0, 2.42, Z0 - .18), (0, 0, -1), .17, "hazard", .2, .013)
    # painted board and paper lanterns, deck with a globe of the sun
    b(top, (.06, .44, 2.7), (-X - .03, 2.44, .6), "cream", 0)
    text(top, "SCHOOL", (-X - .06, 2.44, .6), (-1, 0, 0), .2, "petrol", .22, .014)
    art(top, (-X - .06, 2.44, .6), (-1, 0, 0), [star(-1.16, 0, .13), star(1.16, 0, .13)], "poppy", .014)
    for q in (-1, 1):
        c(top, .13, .12, (q * .95, 2.67, Z0 + .25), "red", 7, r2=.09)
    p = put(top, .35, 2.2, 14, 2.62)
    b(p, (.95, .24, .7), (0, .12, 0), "leather", .03)
    case(p, .7, .2, .5, (.05, .24, 0), "petrol", 12, "hazard_d")
    case(top, .9, .26, .6, (-.45, 2.625, 3.1), "tent_g", -12, "cream")
    ball(top, (.5, 2.76, 3.35), .17, "poppy", 7)
    # bell on a gallows
    boxes(top, [(.05, .5, .05, x, 2.6, -.4, 0) for x in (-.25, .25)] + [(.6, .05, .06, 0, 3.08, -.4, 0)], "wood_d")
    rev(top, [(2.78, .13), (2.84, .1), (2.98, .075), (3.04, .03)], (0, 0, -.4), "brass", 7)
    s(top, (0, 3.0, -.4), (0, 3.1, -.4), .03, "iron")
    # collision: walls, bonnet, furniture against the walls
    col(r, "Wall_E", (.14, 2.4, 8.0), (X - .05, 1.2, .7))
    col(r, "Wall_W", (.14, 2.4, 6.4), (-X + .05, 1.2, 1.5))
    col(r, "Wall_N1", (.9, 2.4, .14), (1.05, 1.2, Z1 - .02))
    col(r, "Wall_N2", (.9, 2.4, .14), (-1.05, 1.2, Z1 - .02))
    col(r, "Wall_S", (3.0, 2.4, .14), (0, 1.2, Z0))
    col(r, "Bonnet", (2.4, 1.1, 1.8), (0, .55, -4.2))
    col(r, "Door", (.7, 2.0, .1), (-X - .3, 1.0, -3.06))
    col(r, "Desks", (.56, .7, 4.2), (-1.04, .35, .9))
    col(r, "Teacher", (1.1, .8, .6), (.85, .4, -2.55))
    col(r, "Books", (.34, .95, 1.3), (X - .26, .47, 3.3))
    NOTES["Car_SchoolBus"] = "Walkable inside: aisle 1.4 m, door hole -x at z -3.0..-1.7, tail door +z x -.6...6. Roof hides with the player inside."


@model("Car_RamTruck", 2500)
def ram_truck(r):
    """Dumper with a plough of garage doors and girders. It got through the wall and no further; the engine is in its lap."""
    g = random.Random(8)
    body = bev.grp("set", r, (0, .06, 0), rot=(-2.5, 0, 1.6))
    W = 1.16
    hull(body, [(-3.0, .7), (-3.12, .95), (-2.95, 1.42), (-2.3, 1.62), (-1.75, 2.34), (-1.5, 2.5), (-.62, 2.6), (-.5, 2.42), (-.46, .7)], W, "car_g", (-2.2,), .62, .5, ch=.07)
    n = Vector((0, .55, -.72)).normalized()
    at = (0, 1.98, -2.025)
    art(body, at, tuple(n), [rc(0, 0, 2.0, .7)], "glass_d", .013)
    art(body, at, tuple(n), [bar(.3, .05, .3 + math.cos(a) * d, .05 + math.sin(a) * d, .022) for a, d in ((.3, .5), (1.6, .28), (2.5, .5), (3.7, .45), (4.9, .36), (5.7, .5))], "white", .026)
    for q in (-1, 1):
        S_ = Side(body, "x", q, q * W)
        S_.many([([(-1.98, 1.66), (-.84, 1.66), (-.84, 2.32), (-1.5, 2.32)], "glass_d")], .013)
    door(body, -1, W, -1.86, 1.12, .82, 1.64, "car_g", 64, 2.28, "leather_d", "leather")
    # bonnet sprung, steam pipe, grille gone
    h = bev.grp("set", body, (0, 1.64, -2.3), rot=(34, 0, -4))
    b(h, (1.8, .05, .85), (0, .0, -.42), "car_g", 0)
    b(body, (1.3, .34, .6), (0, 1.56, -2.62), "iron", .04)
    for i in range(4):
        c(body, .07, .12, (-.42 + i * .28, 1.76, -2.62), "rust", 6)
    lamps(body, .9, 1.12, -3.08, .24, .24, round_=True)
    # plough
    for q in (-1, 1):
        P = [(0, .12, -4.35), (q * 1.62, .12, -3.35), (q * 1.62, 1.35, -3.2), (0, 1.62, -4.1)]
        v = P + [(x, y, z + .1) for x, y, z in P]
        mesh(body, v, [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], ("steel" if q > 0 else "petrol_l"))
        for t in (.22, .5, .78):       # ribs of the garage door
            a, e = Vector(P[0]).lerp(Vector(P[3]), t), Vector(P[1]).lerp(Vector(P[2]), t)
            s(body, tuple(a + Vector((0, 0, -.03))), tuple(e + Vector((0, 0, -.03))), .07, "steel_d" if q > 0 else "petrol")
        s(body, (q * .9, .8, -3.72), (q * .75, .85, -2.7), .16, "rust")
        s(body, (q * 1.3, 1.1, -3.4), (q * .95, 1.3, -2.7), .1, "rust_d")
    s(body, (0, .1, -4.4), (0, 1.72, -4.12), .16, "hazard")
    for i in range(5):
        a = Vector((-1.62, 1.38, -3.28)).lerp(Vector((0, 1.66, -4.14)), i / 5 + .1)
        cone(body, (a.x, a.y - .04, a.z + .05), .07, .34, "steel_d", 4, rot=(-24, 0, 14))
        cone(body, (-a.x, a.y - .04, a.z + .05), .07, .34, "steel_d", 4, rot=(-24, 0, -14))
    # frame, wheels
    for q in (-1, 1):
        bx(body, (.16, .4, 5.6), (q * .42, .9, .9), "iron")
    for z in (-2.2, 1.7, 2.8):
        for q in (-1, 1):
            if (q, z) != (1, -2.2):
                wheel(r, q, q * 1.0, z, .52, .5 if z > 0 else .32, "hazard_d", 10)
        bx(r, (2.4 if z > 0 else 2.2, .14, .14), (0, .55, z), "iron")
        bx(r, (.3, .8, .2), (0, .89, z), "iron")
    # the lost wheel lies beside it
    w = bev.grp("set", r, (1.55, .2, -1.35), rot=(0, 0, 82))
    wheel(w, 1, 0, 0, .52, .32, "hazard_d", 10, 0)
    # dump body with what they brought along to stop bullets
    z0, z1 = -.32, 3.62
    b(body, (2.5, .14, z1 - z0), (0, 1.12, (z0 + z1) / 2), "rust_d", 0)
    for q in (-1, 1):
        b(body, (.1, .84, z1 - z0), (q * 1.2, 1.55, (z0 + z1) / 2), "car_g", 0)
        boxes(body, [(.08, .84, .12, q * 1.27, 1.13, z0 + .3 + i * 1.12, 0) for i in range(4)], "iron")
        bx(body, (.18, .08, z1 - z0 + .06), (q * 1.2, 1.99, (z0 + z1) / 2), "iron")
    b(body, (2.5, 1.5, .1), (0, 1.86, z0), "iron", 0)
    b(body, (2.4, .8, .1), (0, 1.24, z1 + .3), "car_g", 0, rot=(-52, 0, 0))
    heap(body, 1.0, .75, "concrete_d concrete soil", 4, 9, 3, (0, 1.17, 2.3), 1.08, 1.2, .2)
    for i, (x, z, a) in enumerate(((-.75, .15, 5), (-.05, .1, -4), (.68, .16, 8), (-.4, .62, 0), (.36, .6, 6))):
        b(body, (.74, .24, .46), (x, 1.3 + (.23 if i > 2 else 0), z if i < 3 else z - .3), "canvas" if i % 2 else "canvas_d", .06, rot_y=a)
    p = bev.grp("set", body, (-.1, 1.96, 2.15), rot=(-8, 14, 6))
    b(p, (1.7, .2, 1.05), (0, 0, 0), "cloth_w", .05)
    boxes(p, [(.14, .226, 1.0, -.68 + .34 * i, -.113, 0, 0) for i in range(5)], "tent_b")
    # wall on its back: slabs with bent iron
    for x, y, z, sx, sz, rot in ((-.35, 1.74, -2.9, 1.0, .7, (12, 25, 8)), (.6, 2.68, -1.1, .9, .75, (4, -20, -6)), (-1.0, .16, -3.75 - .6, .7, .5, (4, 40, 5)), (1.35, .2, -4.35, .8, .6, (-6, 10, 8))):
        p = bev.grp("set", r, (x, y, z), rot=rot)
        b(p, (sx, .26, sz), (0, 0, 0), "concrete", 0, taper=.9)
        for e in (-.2, .15):
            tube(p, [(sx * .4, .02, e), (sx * .62, .05, e), (sx * .78, .2 + e, e + .05)], .02, "rust", 3)
    lumps(r, [(g.uniform(-1.7, 1.7), 0, g.uniform(-4.7, -3.6)) for _ in range(9)] + [(-1.5, 0, -2.6), (1.5, 0, -2.9), (-1.6, 0, .4), (1.55, 0, .9)], "concrete concrete_l concrete_d", 5, (.14, .3))
    boxes(body, [(.05, .5, .05, x, 2.55, -1.0, 0) for x in (-.9,)], "iron")
    quads(body, [([(-.9, 3.05, -1.0), (-.9, 2.72, -1.0), (-.6, 2.76, -.95), (-.3, 2.7, -1.02), (-.3, 3.0, -1.02), (-.6, 3.08, -.95)], "cloth_w")])
    col(r, "Truck", (2.6, 2.4, 6.9), (0, 1.2, .25))
    col(r, "Plough", (3.2, 1.5, 1.3), (0, .75, -3.7))


# ================================================================ tanks

def tracks(r, key="iron", pad="black", hub="olive", skip=()):
    """Both tracks: belt with road wheels and pads where one sees them."""
    top = [(-2.62, .56), (-2.72, .78), (-2.6, 1.02), (-2.3, 1.12), (2.25, 1.12), (2.62, .98), (2.74, .72), (2.6, .46), (2.0, .0), (-1.95, .0)]
    for q in (-1, 1):
        if q in skip:
            continue
        x = q * 1.38
        prism(r, top, .27, (x, 0, 0), key)
        for i in range(6):
            z = -1.72 + i * .69
            c(r, .335, .1, (x + q * .27, .37, z), hub, 9, "x")
            c(r, .13, .06, (x + q * .32, .37, z), "steel_d", 6, "x")
        for z, y, R in ((-2.32, .8, .25), (2.32, .76, .27)):
            c(r, R, .1, (x + q * .28, y, z), hub, 8, "x")
        # pads
        P = [Vector((0, y, z)) for z, y in top + top[:1]]
        for a, e in zip(P[:-2], P[1:-1]):
            d = e - a
            if d.length > 3:        # under the wings, nobody sees them
                continue
            n = Vector((0, -d.z, d.y)).normalized()
            if n.y * ((a.y + e.y) / 2 - .55) + n.z * (a.z + e.z) < 0:
                n = -n
            k = max(1, round(d.length / .34))
            for i in range(k):
                p = a + d * ((i + .5) / k)
                bx(r, (.6, .05, .2), (x, p.y + n.y * .012, p.z + n.z * .012), pad, rot=(-math.degrees(math.atan2(d.y, d.z)), 0, 0))


def tank_hull(r, k, dark, rail=True):
    prism(r, [(-2.95, .82), (-2.5, 1.36), (-1.6, 1.52), (2.7, 1.52), (2.92, 1.3), (2.75, .5), (-2.5, .42)], 1.12, (0, 0, 0), k, .03)
    for q in (-1, 1):       # wings over the tracks
        prism(r, [(-2.86, 1.1), (-2.5, 1.36), (2.86, 1.36), (2.95, 1.12), (2.9, 1.1), (2.78, 1.28), (-2.46, 1.28), (-2.8, 1.06)], .34, (q * 1.42, 0, 0), k)
    art(r, (.42, 1.12, -2.73), (0, .45, -.54), [rc(0, 0, .5, .14)], "black", .02)


@model("Tank_Border", 3000, spins=(("Anim_Turret", "y"),))
def tank(r):
    """It has waited in the queue like everybody else. The children of lane one have drawn on its skirts, somebody put a flower in the gun."""
    k = "olive"
    tracks(r)
    tank_hull(r, k, "olive_d")
    # skirts, chalk drawings on them
    for q in (-1, 1):
        for i in range(4):
            b(r, (.05, .56, 1.12), (q * 1.765, 1.05 - .015 * (i % 2), -1.74 + i * 1.16), k if i % 2 else "olive_d", 0)
        S_ = Side(r, "x", q, q * 1.79)
        S_.many([(dsc(-1.9, 1.08, .11, 8), "hazard")] + [(bar(-1.9 + math.cos(a) * .14, 1.08 + math.sin(a) * .14, -1.9 + math.cos(a) * .21, 1.08 + math.sin(a) * .21, .025), "hazard") for a in [math.pi * i / 4 for i in range(8)]]
                + [(heart(1.7, 1.05, .14), "coral")] + [(bar(*a, .028), "white") for a in ((-.85, .86, -.85, 1.1), (-.85, 1.1, -.62, 1.24), (-.62, 1.24, -.39, 1.1), (-.39, 1.1, -.39, .86), (-.85, .86, -.39, .86))]
                + [(bar(*a, .025), "white") for a in ((.42, .84, .42, 1.06), (.42, .98, .3, 1.04), (.42, .98, .54, 1.04), (.42, .86, .33, .76), (.42, .86, .51, .76))] + [(dsc(.42, 1.14, .065, 7), "white")], .016)
    # front: lamps, tow cable, spare links, the number they drew
    for q in (-1, 1):
        c(r, .13, .12, (q * .86, 1.42, -2.46), "olive_d", 8, "z")
        art(r, (q * .86, 1.42, -2.52), (0, 0, -1), [dsc(0, 0, .1, 8)], "cream", .012)
        c(r, .09, .1, (q * .7, .86, -2.92), "iron", 6, "x")
        bx(r, (.12, .1, .06), (q * 1.42, 1.14, 2.94), "red")
    boxes(r, [(.24, .1, .2, -.5 + .27 * i, 1.45, -1.98, 0) for i in range(3)], "iron")
    b(r, (.44, .56, .03), (.4, .98, -2.9), "paper", 0, rot=(-40, 0, 4))
    n = Vector((0, .64, -.77)).normalized()
    text(r, "0", (.4, .99, -2.925), tuple(n), .17, "poppy_d", .24, .02)
    # engine deck: grilles, exhausts, a rolled carpet and a flower box
    b(r, (1.5, .08, 1.0), (0, 1.55, 2.08), "olive_d", 0)
    boxes(r, [(.6, .03, .06, q * .37, 1.585, 1.68 + i * .13, 0) for q in (-1, 1) for i in range(7)], "black")
    for q in (-1, 1):
        c(r, .13, .7, (q * .86, 1.4, 2.98), "rust", 8, "x")
        s(r, (q * .86, 1.42, 2.7), (q * .86, 1.4, 3.0), .1, "iron")
        # boxes on the wings: tools, bread bin, a watering can
        b(r, (.48, .24, 1.1), (q * 1.4, 1.47, 1.5), k, 0)
        bx(r, (.5, .03, .06), (q * 1.4, 1.6, 1.2), "olive_d")
        bx(r, (.5, .03, .06), (q * 1.4, 1.6, 1.8), "olive_d")
    s(r, (1.4, 1.38, -1.8), (1.4, 1.38, -.5), .06, "wood_l")
    prism(r, [(-.2, 0), (.16, 0), (.2, .1), (0, .14), (-.24, .1)], .14, (1.4, 1.37, -1.95), "steel_d")
    rope(r, sag((-.74, 1.34, -2.58), (.74, 1.34, -2.58), -.05, 4), .06, "steel")
    b(r, (.3, .2, .86), (-1.42, 1.45, -2.0), "wood_l", 0)
    for i in range(3):
        shrub(r, (-1.42, 1.58, -2.28 + .28 * i), (.14, .12, .15), "grass_d grass grass_l", i, 0, .2)
    blooms(r, [(-1.48 + .1 * (i % 2), 1.72 + .03 * (i % 3), -2.38 + .12 * i) for i in range(6)], .06, "poppy hazard white", 3)
    # ---- turret
    t = pivot(r, "Anim_Turret", (0, 1.52, -.15))
    ring = lambda w, a, e, ch: [(-w + ch, a), (w - ch, a), (w, a + ch * 1.5), (w, e - ch), (w - ch, e), (-w + ch, e), (-w, e - ch), (-w, a + ch * 1.5)]
    c(t, .98, .12, (0, .085, 0), "olive_d", 12)["held"] = True
    taper(t, ring(1.2, -1.2, 1.35, .42), .09, ring(.92, -.84, 1.24, .3), .86, k)
    b(t, (.72, .46, .5), (0, .46, -1.16), "olive_d", .06)
    tube_ = [(0, .47, -1.3), (0, .49, -3.82)]
    c(t, .15, .9, (0, .475, -1.75), "olive_d", 9, "z")
    c(t, .105, 2.5, (0, .48, -2.55), k, 9, "z")
    c(t, .155, .42, (0, .48, -2.75), "olive_d", 9, "z")
    c(t, .16, .34, (0, .48, -3.86), "olive_d", 9, "z")
    art(t, (0, .48, -4.03), (0, 0, -1), [dsc(0, 0, .1, 8)], "black", .012)
    # the flower in the gun
    tube(t, [(.02, .47, -3.95), (.03, .52, -4.12), (.05, .66, -4.2)], .014, "grass_d", 3)
    blooms(t, [(.05, .66, -4.2)], .12, "poppy", 1, 6)
    ball(t, (.05, .7, -4.2), .035, "black", 4)
    # washing on the gun
    for z, shape, key, q in ((-1.75, SOCK, "coral", 1), (-2.02, SOCK, "coral", 1), (-3.2, TOWEL, "tent_b", .8), (-3.52, SHIRT, "cloth_w", .75)):
        hang(t, (-.115, .5, z), (0, 0, 1), shape, key, q, .04)
    # cupola with the hatch, second hatch closed, sight, machine gun, aerial
    c(t, .4, .16, (.4, .92, .32), "olive_d", 10)
    art(t, (.4, 1.0, .32), (0, 1, 0), [dsc(0, 0, .3, 10)], "black", .013, up=(0, 0, 1))
    boxes(t, [(.1, .08, .06, .4 + math.cos(a) * .37, .97, .32 + math.sin(a) * .37, 0) for a in (0, 1.2, 2.4, 3.9, 5.1)], "glass_d")
    h = pivot(t, "Anim_Hatch", (.4, 1.03, .68))
    c(h, .34, .06, (0, .02, -.36), k, 10)
    c(h, .06, .06, (0, .07, -.56), "steel_d", 6)
    bx(h, (.3, .06, .07), (0, .01, -.02), "steel_d")
    c(t, .27, .07, (-.42, .88, .3), "olive_d", 9)
    bx(t, (.2, .06, .05), (-.42, .93, .3), "steel_d")
    b(t, (.26, .2, .24), (-.45, .93, -.4), "olive_d", 0)
    art(t, (-.45, .93, -.52), (0, 0, -1), [rc(0, 0, .18, .12)], "glass", .012)
    s(t, (.75, .86, -.1), (.75, 1.06, -.1), .06, "iron")
    s(t, (.75, 1.08, .3), (.75, 1.08, -.72), .07, "iron")
    s(t, (.75, 1.09, -.7), (.75, 1.09, -1.0), .035, "iron")
    s(t, (-.8, .8, 1.05), (-.82, 1.72, 1.2), .022, "iron")
    quads(t, [([(-.82, 1.7, 1.2), (-.82, 1.46, 1.17), (-.82, 1.5, 1.38), (-.82, 1.62, 1.42)], "hazard")])
    # basket at the back: bed rolls, a kettle, a football in its net
    for y in (.22, .56):
        tube(t, [(-1.0, y, 1.16), (-1.0, y, 1.72), (1.0, y, 1.72), (1.0, y, 1.16)], .025, "iron", 4)
    boxes(t, [(.07, .36, .07, x, .21, 1.72, 0) for x in (-1.0, -.35, .35, 1.0)] + [(2.0, .03, .5, 0, .2, 1.46, 0)], "iron")
    roll(t, (-.92, .4, 1.5), (.1, .4, 1.5), .19, "cloth_b cream", "leather_d", 8)
    roll(t, (-.8, .68, 1.42), (-.0, .68, 1.42), .13, "tent_o cream", "leather_d", 7)
    ball(t, (.34, .4, 1.48), .17, "white", 7)
    b(t, (.34, .34, .36), (.74, .4, 1.46), "canvas_d", .05)
    # star of the border troops, worn
    for q in (-1, 1):
        art(t, (q * 1.06, .47, .25), (.77, .28, 0) if q > 0 else (-.77, .28, 0), [star(0, 0, .22)], "cream", .02)
    col(r, "Hull", (3.5, 1.6, 5.9), (0, .8, 0))
    col(r, "Turret", (2.3, 1.1, 2.9), (0, 2.05, .1))
    NOTES["Tank_Border"] = "Drives to -z. Anim_Turret turns around y, Anim_Hatch is its child with the hinge behind the lid: turn it around local x by -110 (Unity) to open. The gun reaches to z -4.3."


@model("Tank_Wreck", 3000)
def tank_wreck(r):
    """Burnt out long ago, one track off. Now it is the best address in the poppies: titmice live in the gun."""
    g = random.Random(12)
    h = bev.grp("set", r, (0, -.14, 0), rot=(2.5, 0, 3))
    tracks(h, "rust_d", "iron", "rust", skip=(-1,))
    tank_hull(h, "rust", "rust_d")
    # bare side: wheels, two are missing; the track lies unrolled in the grass
    for i in (0, 1, 3, 5):
        c(h, .36, .3, (-1.3, .37, -1.72 + i * .69), "rust_d", 9, "x")
        c(h, .13, .4, (-1.32, .37, -1.72 + i * .69), "iron", 6, "x")
    for i in (2, 4):
        c(h, .08, .8, (-.95, .47, -1.72 + i * .69), "iron", 6, "x")
    for z in (-2.32, 2.32):
        c(h, .26, .3, (-1.3, .78, z), "rust_d", 8, "x")
    for i in range(13):
        a = .1 * math.sin(i * .5) - .02 * i
        bx(r, (.6, .07, .24), (-2.0 - .2 * math.sin(i * .28), .045 + .02 * (i % 2), -2.9 + i * .33), "rust_d" if i % 3 else "iron", rot_y=math.degrees(a) * 1.6)
    for q in (1,):
        for i in (0, 1, 3):
            b(h, (.05, .5, 1.1), (q * 1.735, 1.02, -1.74 + i * 1.16), ("rust", "rust_d", "olive_d", "rust")[i], 0, rot=(0, 0, 3 * i))
    # deck: burnt-out engine bay with a birch in it
    b(h, (1.6, .06, 1.1), (0, 1.52, 2.05), "black", 0)
    boxes(h, [(1.7, .1, .1, 0, 1.5, z, 0) for z in (1.48, 2.62)] + [(.1, .1, 1.2, x, 1.5, 2.05, 0) for x in (-.82, .82)], "rust_d")
    b(h, (.8, .06, .9), (1.25, 1.62, 2.0), "rust", 0, rot=(0, 8, -28))
    log(r, (-.2, 1.4, 1.95), (-.32, 3.3, 2.1), .07, "white bark", 6, .035)
    boxes(r, [(.1, .04, .1, -.21 - .03 * i, 1.75 + .42 * i, 1.97 + .02 * i, 0) for i in range(4)], "black")
    s(r, (-.27, 2.5, 2.03), (.14, 2.95, 1.9), .04, "white")
    s(r, (-.29, 2.75, 2.06), (-.72, 3.1, 2.2), .035, "white")
    for i, (x, y, z, k) in enumerate(((-.34, 3.3, 2.1, .5), (.2, 2.96, 1.88, .38), (-.76, 3.08, 2.22, .36), (-.1, 2.72, 2.36, .3))):
        shrub(r, (x, y, z), (k, k * .72, k), "grass_d grass grass_l", i + 2, 1, .2)
    # turret, thrown off its ring and slid back over the side
    c(h, .98, .1, (0, 1.53, -.15), "black", 12)
    t = bev.grp("set", r, (.3, 1.5, -.1), rot=(-4, -28, 7))
    ring = lambda w, a, e, ch: [(-w + ch, a), (w - ch, a), (w, a + ch * 1.5), (w, e - ch), (w - ch, e), (-w + ch, e), (-w, e - ch), (-w, a + ch * 1.5)]
    taper(t, ring(1.2, -1.2, 1.35, .42), .0, ring(.92, -.84, 1.24, .3), .78, "rust")
    b(t, (.72, .46, .5), (0, .38, -1.16), "rust_d", .06)
    c(t, .15, .9, (0, .4, -1.75), "rust_d", 9, "z")
    c(t, .11, 2.4, (0, .4, -2.6), "rust", 9, "z")
    c(t, .155, .42, (0, .4, -2.75), "rust_d", 9, "z")
    rev(t, [(0, .16), (.3, .17), (.3, .12), (.1, .11)], (0, .4, -3.98), "rust_d black", 9, lambda k, i: 1 if k > 1 else 0, "z")
    c(t, .4, .14, (.4, .82, .32), "rust_d", 10)
    art(t, (.4, .89, .32), (0, 1, 0), [dsc(0, 0, .3, 10)], "black", .013, up=(0, 0, 1))
    b(t, (.62, .05, .62), (.4, 1.14, .82), "rust", .04, rot=(-68, 0, 0))
    art(t, (-1.06, .4, .3), (-.78, .28, 0), [star(0, 0, .24)], "cream_d" if "cream_d" in C else "cream", .02)
    art(t, (-.4, .78, .3), (0, 1, 0), [[(-.3, -.4), (.1, -.5), (.4, -.1), (.2, .4), (-.2, .3)]], "rust_l" if "rust_l" in C else "rust_d", .014, up=(0, 0, 1))
    # nest in the muzzle, one bird at home, one on the barrel, one on the lid
    for i in range(7):
        a = i * .9
        s(t, (math.cos(a) * .12, .36 + math.sin(a) * .1, -3.95), (math.cos(a + 1) * .2, .38 + math.sin(a + 1) * .17, -4.16), .025, "straw" if i % 2 else "wood_d")

    def bird(p, at, yaw, k=1.0):
        q = bev.grp("set", p, at, rot_y=yaw)
        rev(q, [(-.13 * k, .015), (-.04 * k, .07 * k), (.06 * k, .065 * k), (.11 * k, .02)], (0, .09 * k, 0), "sky hazard", 6, lambda i, j: 1 if j in (3, 4, 5) else 0, rot=(-72, 0, 0))
        ball(q, (0, .17 * k, -.09 * k), .055 * k, "sky_d", 5)
        cone(q, (0, .165 * k, -.13 * k), .016 * k, .05 * k, "black", 3, rot=(-95, 0, 0))
        prism(q, [(.08 * k, .05 * k), (.26 * k, .0), (.25 * k, .03 * k), (.08 * k, .1 * k)], .025 * k, (0, 0, 0), "sky_d")
        for e in (-1, 1):
            s(q, (e * .02, .05 * k, 0), (e * .02, -.01, 0), .012, "black")
        return q
    bird(t, (0, .36, -4.05), 0, 1.2)
    bird(t, (.0, .505, -3.2), 60, 1.3)
    bird(t, (-.5, .77, -.3), 110, 1.3)
    # moss, ivy, poppies all round and on the wings
    for x, y, z, sx, sz, sd in ((-1.42, 1.3, 1.1, .3, .8, 1), (1.42, 1.32, -1.0, .3, .6, 2), (.5, 1.42, -2.2, .4, .22, 3), (-.5, 2.33, .8, .5, .4, 4), (-1.4, 1.26, -1.5, .28, .4, 5)):
        shrub(r, (x, y, z), (sx, .12, sz), "grass_d grass grass_l", sd, 1, .22)
    P = []
    for i in range(16):         # ivy down the camera side
        a = g.uniform(0, 1)
        z, y = .5 + 1.6 * a + g.uniform(-.15, .15), 1.28 - g.uniform(0, .85)
        k = g.uniform(.09, .15)
        P.append(([(-1.8 - g.uniform(0, .05), y + k, z), (-1.84, y, z + k * .9), (-1.86, y - k, z), (-1.84, y, z - k * .9)], g.choice(("green", "grass_d", "grass"))))
    quads(r, P)
    for i in range(26):
        a = 2 * math.pi * i / 26 + g.uniform(-.1, .1)
        x, z = math.cos(a) * g.uniform(1.85, 2.3), math.sin(a) * g.uniform(3.0, 3.35)
        tuft(r, (x, 0, z), 4, .08, g.uniform(.35, .8), "grass grass_l grass_d", i, .045, 16)
    S_ = []
    for i in range(30):
        a = 2 * math.pi * i / 30 + g.uniform(-.1, .1)
        x, z, y = math.cos(a) * g.uniform(1.8, 2.4), math.sin(a) * g.uniform(2.95, 3.4), g.uniform(.45, .85)
        s(r, (x, 0, z), (x + .03, y, z), .02, "grass_d")
        S_.append((x + .03, y, z))
    S_ += [(-1.5, 1.44, .9), (-1.3, 1.46, 1.4), (1.45, 1.47, -1.2), (.45, 1.56, -2.2), (-.4, 2.47, .9), (-.7, 2.46, .6), (-1.4, 1.42, -1.6)]
    blooms(r, S_, .11, "poppy poppy poppy_d", 4, 6)
    col(r, "Hull", (3.4, 1.55, 5.8), (0, .77, 0))
    col(r, "Turret", (2.6, 1.0, 2.8), (.3, 1.95, .1), -28)


# ================================================================ balloon

@model("Balloon_Patchwork", 2500)
def balloon(r):
    """Bed sheets, rain coats, a flag, a wedding dress: sewn by the whole camp, one patch from every tent."""
    g = random.Random(21)
    N = 20
    prof = [(4.05, .82), (4.75, 1.3), (5.6, 2.1), (6.5, 2.98), (7.4, 3.72), (8.3, 4.22), (9.2, 4.42), (10.1, 4.32), (11.0, 3.88), (11.85, 3.12), (12.55, 2.15), (13.1, 1.05), (13.3, 0)]
    K = len(prof) - 1

    def at(i, j, lift=0.0):
        """Point on the envelope, i in gores (whole numbers are seams), j in rows."""
        j = max(0.0, min(K, j))
        j0 = min(K - 1, int(j))
        t = j - j0
        y = prof[j0][0] + (prof[j0 + 1][0] - prof[j0][0]) * t
        R = prof[j0][1] + (prof[j0 + 1][1] - prof[j0][1]) * t
        a = 2 * math.pi * i / N
        puff = 1 + .022 * (1 - abs(2 * (i % 1.0) - 1)) * min(1, R / 2)
        d = Vector((prof[j0 + 1][0] - prof[j0][0], -(prof[j0 + 1][1] - prof[j0][1])))
        d.normalize()
        return (math.cos(a) * (R * puff + d.x * lift), y + d.y * lift, math.sin(a) * (R * puff + d.x * lift))
    # sheets: every one covers a few cells; its kind says how the cells are coloured
    kinds = [("coral",), ("cream", "tent_b"), ("hazard",), ("cloth_w",), ("petrol_l",), ("cream", "poppy"), ("mint",), ("blossom",), ("tent_o",), ("sky", "white"), ("tent_g", "cream"), ("cloth_r",),
             ("white", "blossom_d"), ("sky_d",), ("straw",), ("poppy",)]
    cell, sheet = {}, []
    for j in range(1, K - 2):
        for i in range(N):
            if (i, j) in cell:
                continue
            w, h = g.choice((1, 2, 2, 3)), g.choice((1, 1, 2, 2))
            near = {cell.get(((i - 1) % N, j)), cell.get((i, j - 1)), cell.get(((i + 1) % N, j - 1)), cell.get(((i + w) % N, j))}
            kind = g.choice([q for q in range(len(kinds)) if q not in {sheet[n][0] for n in near if n is not None} and q not in [e[0] for e in sheet[-4:]]])
            sheet.append((kind, g.choice(("v", "h", "c"))))
            for u in range(w):
                for v in range(h):
                    q = ((i + u) % N, j + v)
                    if j + v >= K - 2 or q in cell:
                        break
                    cell[q] = len(sheet) - 1

    def colour(i, j):
        if j == 0:
            return ("tent_o", "cream")[i % 2]
        if j >= K - 2:          # quilted sun on the crown
            return ("hazard", "coral")[i % 2] if j == K - 2 else ("cream", "hazard")[i % 2]
        kind, way = sheet[cell[i, j]]
        q = kinds[kind]
        return q[{"v": i, "h": j, "c": i + j}[way] % len(q)]
    F = []
    out = lambda i, j: tuple(Vector(at(i + .5, j + .5)) - Vector((0, 8.9, 0)))
    for i in range(N):
        for j in range(K):
            k, d = colour(i, j), out(i, j)
            if j == K - 1:
                F += [([at(i, j), at(i + .5, j), at(i, K)], k, (0, 1, 0)), ([at(i + .5, j), at(i + 1, j), at(i, K)], k, (0, 1, 0))]
            else:
                F += [([at(i, j), at(i + .5, j), at(i + .5, j + 1), at(i, j + 1)], k, d), ([at(i + .5, j), at(i + 1, j), at(i + 1, j + 1), at(i + .5, j + 1)], k, d)]
    skin(r, F)
    # dark inside of the mouth
    skin(r, [([at(i, 0, -.03), at(i + 1, 0, -.03), at(i + 1, 1, -.05), at(i, 1, -.05)], "coral_d", tuple(-Vector((at(i + .5, 0)[0], .3, at(i + .5, 0)[2])))) for i in range(N)])
    # big stitches where two sheets meet
    P = []
    for i in range(N):
        for j in range(1, K - 2):
            a = cell[i, j]
            if cell[(i - 1) % N, j] != a:
                for t in (.5,):
                    d = out(i, j)
                    P.append(([at(i - .09, j + t - .02, .035), at(i - .09, j + t + .035, .035), at(i + .09, j + t + .035, .035), at(i + .09, j + t - .02, .035)], "white" if colour(i, j) not in ("cream", "white", "cloth_w") else "petrol_d", d))
            if j > 1 and (i + j) % 2 and cell[i, j - 1] != a:
                d = out(i, j)
                P.append(([at(i + .47, j - .08, .05), at(i + .53, j - .08, .05), at(i + .53, j + .08, .05), at(i + .47, j + .08, .05)], "white" if colour(i, j) not in ("cream", "white", "cloth_w") else "petrol_d", d))
    skin(r, P)

    # whole pieces of clothing sewn on: drawn in (gores, rows) round a middle
    def sewn(i, j, shape, key, k, lift=.09, turn=0.0):
        y, R = at(i, j)[1], math.hypot(at(i, j)[0], at(i, j)[2])
        F_ = []
        for part, kk in zip(shape, key.split()):
            pts = []
            for u, v in part:
                u, v = u * math.cos(turn) - v * math.sin(turn), u * math.sin(turn) + v * math.cos(turn)
                q = at(i - u * k / (2 * math.pi * R / N), j + v * k / .93, lift)
                pts.append(q)
            m_ = sum((Vector(p) for p in pts), Vector()) / len(pts)
            m2 = tuple(m_ + (m_ - Vector((0, 8.9, 0))).normalized() * .05)
            for a, e in zip(pts, pts[1:] + pts[:1]):
                F_.append(([a, e, m2], kk, tuple(m_ - Vector((0, 8.9, 0)))))
            lift += .035
        skin(r, F_)
    coat = [[(-.3, .0), (-.34, -1.0), (.34, -1.0), (.3, 0), (.2, .16), (-.2, .16)], [(-.28, .1), (-.72, -.5), (-.55, -.64), (-.26, -.3)], [(.28, .1), (.72, -.5), (.55, -.64), (.26, -.3)], [(-.2, .1), (-.22, .4), (0, .56), (.22, .4), (.2, .1)],
            [(-.02, .1), (-.02, -1.0), (.03, -1.0), (.03, .1)]] + [dsc(.12, -.12 - .26 * n, .05, 5) for n in range(3)]
    # gores: 0 = +x, 5 = +z, 10 = -x, 15 = -z. The camera sees 10..15
    sewn(12.6, 8.0, coat, "hazard hazard hazard hazard_d hazard_d black black black", 1.25, turn=.12)
    sewn(9.4, 8.2, [[(x * 3.2, y * 3.2 + 1.1) for x, y in DRESS]], "white", .75, turn=-.15)
    sewn(15.4, 8.4, [heart(0, 0, .7)], "poppy", 1.0)
    sewn(17.6, 7.6, [[(x * 2.6, y * 2.6 + .8) for x, y in SHIRT]], "petrol", .85, turn=.2)
    sewn(6.8, 6.2, coat[:5], "poppy poppy poppy poppy_d poppy_d", 1.2, turn=-.1)
    sewn(10.9, 5.4, [[(x * 3, y * 3 + .7) for x, y in PANTS]], "tent_b", .7, turn=.1)
    sewn(14.2, 5.6, [star(0, 0, .62, .5)], "hazard", 1.0)
    sewn(2.5, 6.5, [star(0, 0, .8, .5)], "white", 1.0)
    # bunting round the waist: triangles hanging from a line
    n = 40
    P = []
    for i in range(n):
        a, e = N * i / n, N * (i + 1) / n
        p, q = Vector(at(a, 3.15, .08)), Vector(at(e, 3.15, .08))
        sg_ = .16 * math.sin(math.pi * ((i % 4) / 4)), .16 * math.sin(math.pi * ((i % 4 + 1) / 4))
        p.y -= sg_[0]
        q.y -= sg_[1]
        P.append(([tuple(p), tuple(q), tuple((p + q) / 2 - Vector((0, .42, 0)) + Vector((p.x + q.x, 0, p.z + q.z)).normalized() * .03)], ("poppy", "cream", "tent_b", "hazard", "tent_g")[i % 5]))
    quads(r, P)
    # crown: a cushion with a ribbon
    rev(r, [(13.25, .34), (13.38, .4), (13.5, .2), (13.56, 0)], (0, 0, 0), "poppy hazard", 8, lambda k, i: i % 2)
    # ---- basket, hangs from the mouth ring
    B = pivot(r, "Anim_Basket", (0, 3.95, 0))
    o = lambda y: y - 3.95
    ringq = lambda w, ch: [(-w + ch, -w), (w - ch, -w), (w, -w + ch), (w, w - ch), (w - ch, w), (-w + ch, w), (-w, w - ch), (-w, -w + ch)]
    v, f, t = [], [], []
    lv = [(.06, .7), (.3, .8), (.55, .83), (.8, .85), (1.02, .88), (1.02, .8), (.2, .72)]
    for y, w in lv:
        v += [(x, o(y), z) for x, z in ringq(w, .22)]
    for k in range(len(lv) - 1):
        for i in range(8):
            f.append([8 * k + i, 8 * k + (i + 1) % 8, 8 * k + 8 + (i + 1) % 8, 8 * k + 8 + i])
            t.append(2 if k >= 4 else (k + i) % 2)
    f += [list(range(8)), list(range(48, 56))]
    t += [2, 2]
    mesh(B, v, f, "wood_l wood wood_d", t)["held"] = True
    tube(B, [(x, o(1.05), z) for x, z in ringq(.86, .22)], .06, "leather", 5, loop=True)
    bx(B, (1.3, .1, 1.3), (0, o(.05), 0), "wood_d")
    # frame, burner of three camping stoves, flame
    for x in (-.74, .74):
        for z in (-.74, .74):
            s(B, (x, o(.95), z), (x * .62, o(2.3), z * .62), .045, "wood_l")
            s(B, (x * .62, o(2.28), z * .62), (x * .8, o(4.08), z * .8), .02, "canvas")
    tube(B, [(x * .46, o(2.3), z * .46) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))], .04, "steel_d", 4, loop=True)
    bx(B, (.94, .05, .1), (0, o(2.3), 0), "steel_d")
    rev(B, [(o(2.18), .16), (o(2.34), .2), (o(2.5), .12)], (0, 0, 0), "tent_b steel_l", 8, lambda k, i: k)
    rev(B, [(o(2.5), .1), (o(2.74), .2), (o(3.05), .13), (o(3.45), 0)], (0, 0, 0), "glow_amber", 6)
    rev(B, [(o(2.5), .06), (o(2.68), .1), (o(2.95), 0)], (.0, 0, -.16), "glow_white", 5)
    # who comes along: bear, suitcase, telescope; ballast bags outside, a lantern, an anchor made of a rake
    bear_toy(B, (.42, o(.86), -.52), 15, 1.5, "wood_l")
    case(B, .5, .62, .3, (-.36, o(.3), .42), "leather", 0)
    for i, (x, z) in enumerate(((-.92, -.35), (-.92, .3), (-.35, -.92), (.35, -.92), (.92, 0))):
        rev(B, [(o(.42), .1), (o(.5), .16), (o(.78), .13), (o(.9), .04), (o(.96), .06)], (x * 1.08, 0, z * 1.08), ("canvas canvas_d", "tent_o canvas_d", "cloth_b canvas_d")[i % 3], 5, lambda k, j: 1 if k > 2 else 0)
        s(B, (x * 1.06, o(.92), z * 1.06), (x * .94, o(1.06), z * .94), .03, "canvas")
    for x, z in ((-.9, -.9), (.62, -.98)):
        s(B, (x * .85, o(1.06), z * .85), (x, o(.92), z), .025, "iron")
        lantern(B, (x, o(.72), z), 1.0)
    col(r, "Basket", (1.8, 1.1, 1.8), (0, .55, 0))
    NOTES["Balloon_Patchwork"] = "Anim_Basket: pivot at the mouth of the envelope (y 3.95), so the basket can swing below it. Basket floor at y 0.1, landing at y 0."


# ================================================================ the tent town

def net(r, corners, nu, nv, w, key):
    """Net between four corners (a, b, c, d): thin crossed threads, seen from both sides."""
    a, e, f, d = (Vector(p) for p in corners)
    P = []
    pt = lambda u, v: a.lerp(e, u).lerp(d.lerp(f, u), v)
    for i in range(nu + 1):
        u, k = i / nu, w / 2 / (e - a).length
        P.append(([tuple(pt(u - k, 0)), tuple(pt(u + k, 0)), tuple(pt(u + k, 1)), tuple(pt(u - k, 1))], key))
    for i in range(nv + 1):
        v, k = i / nv, w / 2 / (d - a).length
        P.append(([tuple(pt(0, v - k)), tuple(pt(1, v - k)), tuple(pt(1, v + k)), tuple(pt(0, v + k))], key))
    return quads(r, P)


def panel(r, x, z, yaw, w, h, key, kind="door", y=0.0, lean=0.0):
    """A door or a window from some house, front to -z."""
    p = bev.grp("set", r, (x, y, z), rot=(lean, yaw, 0))
    b(p, (w, h, .06), (0, h / 2, 0), key, 0)
    if kind == "door":
        art(p, (0, h / 2, -.03), (0, 0, -1), [rc(q * w * .22, h * e, w * .3, h * .32) for q in (-1, 1) for e in (-.22, .2)], key + "_d" if key + "_d" in C else "wood_d", .013)
        ball(p, (w * .38, h * .47, -.06), .035, "brass", 4)
    else:
        art(p, (0, h / 2, -.03), (0, 0, -1), [rc(q * w * .22, h * e, w * .36, h * .4) for q in (-1, 1) for e in (-.23, .23)], kind, .013)
    return p


@model("Camp_Tent_A", 1500, middle=True)
def tent_a(r):
    """Ridge tent, mended so often that the patches have patches. The way in is tied back, a light burns."""
    X, Z, H = 1.45, 1.8, 2.05
    n = 6
    zs = [-Z + 2 * Z * i / n for i in range(n + 1)]
    line = [(-X - .12, .02), (-.78, 1.02), (0, H), (.78, 1.02), (X + .12, .02)]
    grid = [[(x * (1 - .04 * (i % 2)), y - (.1 * math.sin(math.pi * i / n) if y > .5 else 0), z) for x, y in line] for i, z in enumerate(zs)]
    tone = {(1, 1): 1, (3, 2): 2, (4, 0): 3, (2, 3): 1, (0, 0): 2, (5, 1): 1, (4, 3): 3}
    cloth(r, grid, "tent_o cloth_w tent_b cloth_r", lambda i, j: tone.get((i, j), 0), .025)
    for (x, y, z), nrm, k in (((-.42, 1.5, .5), (-.8, .6, 0), "hazard"), ((-.95, .8, -.7), (-.83, .55, 0), "coral")):
        art(r, (x, y, z), nrm, [rc(0, 0, .42, .36)], k, .09)
        art(r, (x, y, z), nrm, [rc(-.21 + .14 * i, .15 * e, .02, .07) for i in range(4) for e in (-1, 1)], "black", .103)
    # back wall, front flaps, dark inside with bed and lantern
    skin(r, [([(-X, .02, Z - .06), (X, .02, Z - .06), (0, H - .04, Z - .06)], "coral_d", (0, 0, 1)), ([(-X, .02, Z - .08), (X, .02, Z - .08), (0, H - .04, Z - .08)], "black", (0, 0, -1))])
    quads(r, [([(-X - .05, .03, -Z), (-.72, .03, -Z - .12), (-.62, 1.0, -Z - .02), (-.05, H - .06, -Z)], "coral"), ([(X + .05, .03, -Z), (.95, .03, -Z - .3), (.86, .9, -Z - .1), (.05, H - .06, -Z)], "coral"),
              ([(-.78, 1.0, -Z - .03), (-.62, 1.0, -Z - .06), (-.6, .9, -Z - .06), (-.78, .9, -Z - .03)], "hazard")])
    for z in (-Z - .02, Z):
        s(r, (0, 0, z), (0, H + .22, z), .06, "wood")
    s(r, (0, H - .03, -Z - .1), (0, H - .03, Z + .1), .05, "wood")
    b(r, (.86, .16, 2.3), (.5, .1, .35), "tent_g", .05)
    b(r, (.8, .1, .5), (.5, .23, 1.1), "cloth_w", 0)
    flat(r, [(rect(-1.1, .06, -1.6, 1.6), "cloth_b")], .024)
    lantern(r, (-.1, .03, -1.2), 1.5)
    # guys with rags, pegs, shoes, a bucket under the leak, socks on the ridge
    for q in (-1, 1):
        for z in (-Z, 0, Z):
            rope(r, [(q * .8, 1.0, z), (q * 2.1, .02, z * 1.12)], .018, "canvas")
            s(r, (q * 2.1, 0, z * 1.12), (q * 2.16, .16, z * 1.12), .04, "wood_l")
    for z, k in ((-1.45, "cloth_r"), (.2, "hazard")):
        quads(r, [([(-1.4, .56, z * 1.05), (-1.5, .5, z * 1.05), (-1.48, .3, z * 1.05 + .06), (-1.38, .34, z * 1.05)], k)])
    boot(r, (-.62, 0, -2.12), 12, "leather", .9)
    boot(r, (-.42, 0, -2.16), -6, "leather", .9)
    rev(r, [(0, .13), (.26, .17), (.25, .14), (.08, .12)], (1.05, 0, -2.2), "steel petrol_l", 8, lambda k, i: 1 if k > 1 else 0)
    col(r, "Tent", (2.7, 1.9, 3.6), (0, .95, 0))


@model("Camp_Tent_B", 1500, middle=True)
def tent_b(r):
    """Seven lost umbrellas, sewn into a roof. Below it a door lies on crates: that is the table."""
    def brolly(x, z, h, R, keys, lean=(0, 0, 0)):
        p = bev.grp("set", r, (x, h, z), rot=lean)
        K, n, F = keys.split(), 8, []
        rim = [polar(R, 2 * math.pi * (i + .5) / n, 0) for i in range(n)]
        mid = [polar(R * .55, 2 * math.pi * (i + .5) / n, .24 * R) for i in range(n)]
        for i in range(n):
            j, k = (i + 1) % n, K[i % len(K)]
            for e in (0, -.03):
                up = (0, 1 if e == 0 else -1, 0)
                F += [([(0, .36 * R + e, 0), (mid[i][0], mid[i][1] + e, mid[i][2]), (mid[j][0], mid[j][1] + e, mid[j][2])], k, up),
                      ([(mid[i][0], mid[i][1] + e, mid[i][2]), (rim[i][0], e, rim[i][2]), (rim[j][0], e, rim[j][2]), (mid[j][0], mid[j][1] + e, mid[j][2])], k, up)]
        skin(p, F)
        s(p, (0, .3 * R, 0), (0, .36 * R + .16, 0), .03, "wood_d")
        return p
    brolly(0, 0, 2.55, 1.35, "poppy cream")
    looks = ("petrol", "hazard", "black", "tent_g cream", "blossom", "tent_b")
    for i in range(6):
        a = 2 * math.pi * i / 6 + .26
        x, _, z = polar(1.55, a)
        brolly(x, z, 2.02, 1.02, looks[i], (-math.sin(a) * -16, 0, -math.cos(a) * 16))
    s(r, (0, 0, 0), (0, 3.0, 0), .08, "wood")
    for i in range(6):
        a = 2 * math.pi * i / 6 + .26
        x, _, z = polar(1.72, a)
        s(r, (x, 0, z), (x * .92, 2.25, z * .92), .055, "wood_l")
        s(r, (0, 2.5, 0), (x * .92, 2.2, z * .92), .04, "wood_l")
    # curtains on the far sides
    def drape(a0, a1, keys, R=1.86, n=6):
        K, F = keys.split(), []
        for i in range(n):
            u, v = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
            q0, q1 = R + (.07 if i % 2 else 0), R + (0 if i % 2 else .07)
            F.append(([polar(q0, u, .04), polar(q1, v, .04), polar(R * .95, v, 2.12), polar(R * .95, u, 2.12)], K[i % len(K)]))
        quads(r, F)
    drape(-.55, .5, "cloth_b tent_b")
    drape(.62, 1.75, "cloth_r coral")
    # carpets, the door on crates, cushions, tea
    flat(r, [(rect(-1.35, 1.1, -1.05, 1.15), "cloth_r")], .02)
    flat(r, [(rect(-1.2, .95, -.9, -.8), "hazard"), (rect(-1.2, .95, .9, 1.0), "hazard"), (dsc(-.1, .05, .5, 8), "petrol")], .034)
    for q in (-1, 1):
        crate(r, -.55 + .1 * q, -.05 + q * .62, .4, .34, .36, 8 * q, .02, lid=False)
    p = bev.grp("set", r, (-.55, .4, -.05), rot_y=4)
    b(p, (.8, .06, 1.9), (0, 0, 0), "mint", 0)
    skin(p, [([(x - .24 * .5, .042, z - .3), (x + .24 * .5, .042, z - .3), (x + .24 * .5, .042, z + .3), (x - .24 * .5, .042, z + .3)], "mint_d", (0, 1, 0)) for x in (-.18, .18) for z in (-.45, .45)])
    ball(p, (.3, .06, .02), .045, "brass", 5)
    rev(p, [(.0, .1), (.11, .13), (.19, .05), (.22, .02)], (0, .02, -.1), "petrol", 7)
    for x, z, k in ((-.22, -.55, "white"), (.2, .4, "coral"), (-.2, .3, "white")):
        mug(p, (x, .035, z), k)
    for x, z, a, k in ((-1.35, -.45, 10, "tent_o"), (-1.3, .5, -14, "tent_g"), (.3, -.5, 24, "hazard"), (.32, .45, -8, "tent_b")):
        b(r, (.46, .14, .46), (x, .1, z), k, .05, rot_y=a)
    # lanterns under the ribs, a wind chime of keys, wet shoes
    lantern(r, (-1.0, 1.72, -1.05), 1.2)
    rope(r, [(-1.0, 1.9, -1.05), (-1.02, 2.2, -1.07)], .016, "black")
    for i in range(4):
        s(r, (-1.65 + .06 * i, 2.045, .01 + .022 * i), (-1.65 + .06 * i, 1.7 - .05 * (i % 2), .01 + .022 * i), .02, "brass")
    s(r, (-1.68, 2.03, 0), (-1.4, 2.06, .1), .03, "wood")
    for z in (-.12, .1):
        boot(r, (-2.02, 0, z), 96, "hazard", .8)
    col(r, "Table", (.8, .5, 1.9), (-.55, .25, -.05))
    col(r, "Back", (.2, 2.0, 2.2), (1.8, 1.0, 0))
    col(r, "Side", (1.6, 2.0, .2), (.45, 1.0, 1.8))


@model("Camp_Tent_C", 1500, middle=True)
def tent_c(r):
    """Round tent of living room carpets. Eleven flats gave one each, the pattern does not repeat."""
    N, g = 11, random.Random(7)
    R = [(0, 1.9), (1.25, 1.78), (1.62, 1.74), (2.55, .95), (3.05, .34)]
    A = lambda i: 2 * math.pi * i / N - math.pi * .75 - math.pi / N     # the way in looks to the camera
    looks = [("black",) * 2, ("cloth_r", "hazard"), ("petrol", "cream"), ("tent_g", "coral"), ("poppy_d", "cream"), ("cloth_b", "hazard"), ("wood", "cream"), ("tent_o", "petrol_d"), ("blossom_d", "white"), ("petrol_l", "poppy_d"), ("mint_d", "cream")]
    F, D = [], []
    for i in range(N):
        a, e, m_ = A(i), A(i + 1), (A(i) + A(i + 1)) / 2
        out = polar(1, m_, .3)
        for k in range(4):
            (y0, r0), (y1, r1) = R[k], R[k + 1]
            if i == 0 and k == 0:
                F.append(([polar(r0 * .96, a, y0), polar(r0 * .96, e, y0), polar(r1 * .96, e, y1), polar(r1 * .96, a, y1)], "black", out))
                continue
            key = looks[i][0] if k < 2 else ("canvas" if i % 2 else "canvas_d") if k == 2 else "canvas"
            if i == 0:
                key = "canvas"
            F.append(([polar(r0, a, y0), polar(r0, e, y0), polar(r1, e, y1), polar(r1, a, y1)], key, out))
        if i:       # border, middle field and fringe of every carpet
            c0 = Vector(polar(1.84 * math.cos(math.pi / N), m_, 0))
            u, n = Vector((-math.sin(m_), 0, math.cos(m_))), Vector(polar(1, m_, 0))
            q = lambda x, y, t: tuple(c0 + u * x + Vector((0, y, 0)) - n * .088 * (y / 1.25) + n * (.045 + t))
            sq = lambda w, y0, y1, t: [q(-w, y0, t), q(w, y0, t), q(w, y1, t), q(-w, y1, t)]
            k1, k2 = looks[i][1], looks[i][0]
            D += [(sq(.4, .22, 1.42, 0), k1, tuple(n)), (sq(.33, .3, 1.34, .012), k2, tuple(n))]
            if i % 3 == 0:
                D += [([q(0, .45, .024), q(.24, .82, .024), q(0, 1.2, .024), q(-.24, .82, .024)], k1, tuple(n)), ([q(0, .62, .036), q(.12, .82, .036), q(0, 1.02, .036), q(-.12, .82, .036)], k2, tuple(n))]
            elif i % 3 == 1:
                D += [(sq(.25, .42 + .3 * j, .54 + .3 * j, .024), k1, tuple(n)) for j in range(3)]
            else:
                D += [([q(x + math.cos(2 * math.pi * j / 6) * .11, y + math.sin(2 * math.pi * j / 6) * .11, .024) for j in range(6)], k1, tuple(n)) for x, y in ((-.14, .52), (.14, .8), (-.14, 1.1))]
    skin(r, F)
    skin(r, D)
    quads(r, [([(-.02, 3.0, 0), (.02, 3.0, 0), (0, 3.02, .02)], "black")])
    for i in range(5):
        a = 2 * math.pi * i / 5 + .3
        s(r, polar(.62, a, 2.7), polar(.28, a + 2.6, 3.62), .055, "wood_l")
    # ropes round the belly, carpet door rolled to the side, mat, lit lantern on a stick
    for y, q in ((1.28, 1.86), (.28, 1.94)):
        tube(r, [polar(q, A(i), y) for i in range(1, N + 1)], .022, "canvas", 3)
    m_ = (A(0) + A(1)) / 2
    d = put(r, 0, 0, 45)
    roll(d, (.62, .12, -1.86), (.62, 1.35, -1.8), .13, "cloth_r hazard", "leather_d", 7)
    flat(d, [(rect(-.45, .45, -2.75, -1.9), "tent_g"), ], .02)
    flat(d, [(rect(-.38, .38, -2.68, -2.6), "cream"), (rect(-.38, .38, -2.05, -1.97), "cream")], .032)
    art(d, (0, .62, -1.755), (0, .06, -1), [rc(0, -.3, .5, .3)], "glow_window", .016)
    s(d, (-.72, 0, -2.2), (-.72, 1.5, -2.2), .05, "wood_l")
    s(d, (-.72, 1.46, -2.2), (-.72, 1.46, -2.5), .035, "wood_l")
    lantern(d, (-.72, 1.18, -2.46), 1.4)
    rope(d, [(-.72, 1.44, -2.46), (-.72, 1.42, -2.46)], .02, "black")
    rope(d, [(-.72, 1.36, -2.46), (-.72, 1.46, -2.46)], .016, "black")
    for x, k in ((.55, "petrol"), (.75, "petrol")):
        boot(d, (x, 0, -2.3), 5, k, .95)
    col(r, "Tent", (3.0, 2.2, 3.0), (0, 1.1, 0))
    col(r, "Tent2", (3.0, 2.2, 3.0), (0, 1.1, 0), 45)


@model("Camp_Tent_D", 1500, middle=True)
def tent_d(r):
    """House of doors: every family brought the one to its flat along. The key still fits, there is a garden on the roof."""
    W, D, H = 1.6, 1.25, 2.05
    b(r, (2 * W, .1, 2 * D), (0, .05, 0), "wood_d", 0)
    doors_ = ("poppy_d", "mint", "wood", "petrol")
    # camera sides: -z with the open door, -x with windows
    panel(r, -1.2, -D, 0, .76, H, "petrol", y=.1)
    panel(r, .42, -D, 0, .76, H, "mint", y=.1)
    panel(r, 1.2, -D, 0, .76, H, "cream", "glow_window", y=.1)
    art(r, (-.4, 1.1, -D + .02), (0, 0, -1), [rc(0, 0, .8, 1.95)], "black", .012)
    p = panel(r, -.04, -D - .4, 96, .76, H, "poppy", y=.05)
    ball(p, (.29, .96, .06), .035, "brass", 4)
    panel(r, -W, -.82, 90, .8, H, "wood_l", y=.1)
    panel(r, -W, 0, 90, .8, H * .52, "coral", y=.1)
    panel(r, -W, 0, 90, .8, H * .46, "white", "glass_d", y=.1 + H * .52)
    panel(r, -W, .82, 90, .8, H, "hazard", y=.1)
    panel(r, W, 0, -90, 2.4, H, "wood", y=.1)
    panel(r, 0, D, 180, 3.1, H, "tent_g", y=.1)
    for x in (-W, W):
        for z in (-D, D):
            bx(r, (.12, H + .14, .12), (x, H / 2 + .07, z), "wood_d")
    # roof: corrugated sheet falling to the camera, turf and tomatoes on it
    q = bev.grp("set", r, (0, 2.28, 0), rot=(-7, 0, 0))
    b(q, (3.6, .07, 3.0), (0, 0, 0), "steel", 0)
    boxes(q, [(.06, .03, 3.02, -1.7 + .34 * i, .03, 0, 0) for i in range(11)], "steel_l")
    b(q, (1.9, .16, 1.9), (-.55, .1, .2), "wood", 0)
    skin(q, [([(-1.42, .19, -.67), (.32, .19, -.67), (.32, .19, 1.07), (-1.42, .19, 1.07)], "soil", (0, 1, 0))])
    g = random.Random(3)
    for i in range(3):
        for j in range(3):
            shrub(q, (-1.12 + .56 * i, .3, -.4 + .56 * j), (.2, .17, .17), "grass_d grass grass_l", i * 3 + j, 0, .2)
    blooms(q, [(-1.12 + .56 * (i % 3) + g.uniform(-.14, .14), .47, -.4 + .56 * (i // 3 % 3) + g.uniform(-.14, .14)) for i in range(15)], .055, "poppy poppy hazard", 2, 4)
    c(q, .09, .8, (1.1, .4, .6), "iron", 7)
    c(q, .16, .06, (1.1, .81, .6), "iron", 7, r2=.04)
    for x in (.8, 1.5):
        c(q, .24, .14, (x, .1, -.8), "rubber", 9)
    # bell wires with five names, letter slots, step, geraniums, washing-up bowl
    b(r, (.16, .42, .04), (.0, 1.35, -D - .02), "brass", 0)
    art(r, (.0, 1.35, -D - .04), (0, 0, -1), [rc(-.02, .14 - .07 * i, .08, .035) for i in range(5)], "white", .012)
    b(r, (.9, .09, .4), (-.45, .045, -D - .26), "concrete", 0)
    flowerpot(r, (-1.0, 0, -D - .3), 1.2, "coral_d coral", "poppy", 2)
    flowerpot(r, (-1.35, 0, -D - .25), .95, "petrol petrol_l", "hazard white", 5)
    lantern(r, (.95, 1.96, -D - .12), 1.2)
    bx(r, (.05, .05, .2), (.95, 2.19, -D - .08), "iron")
    chair(r, -2.05, .55, 82, "tent_o", "wood_d")
    mug(r, (-2.0, .462, .55))
    col(r, "House", (3.4, 2.3, 2.6), (0, 1.15, 0))


@model("Camp_Kitchen", 1500, middle=True)
def kitchen(r):
    """One kettle for everybody. The front door of number nine is the counter, the bath tub is the sink."""
    # canopy of table cloths over the back half, falls to the back
    zs = [(-.25, 2.55), (.6, 2.62), (1.75, 2.15)]
    X = [-2.6 + 5.2 * i / 6 for i in range(7)]
    cloth(r, [[(x, y - (.09 if i % 2 else 0) - (.05 if j == 1 else 0), z) for j, (z, y) in enumerate(zs)] for i, x in enumerate(X)], "cloth_w tent_b hazard coral", lambda i, j: (i * 2 + j) % 4, .02)
    for x in (-2.55, 0, 2.55):
        s(r, (x, 0, -.22), (x, 2.68, -.25), .07, "wood")
        s(r, (x, 0, 1.72), (x, 2.2, 1.72), .07, "wood")
    s(r, (-2.6, 2.5, -.25), (2.6, 2.5, -.25), .05, "wood_l")
    # pans and ladles on the bar
    for i, x in enumerate((-2.1, -1.7, -1.35, .5, .9, 1.35)):
        s(r, (x, 2.5, -.25), (x, 2.2, -.25), .02, "steel_l")
        if i % 2:
            bx(r, (.09, .1, .05), (x, 2.16, -.25), "steel_l")
        else:
            c(r, .15, .05, (x, 2.08, -.25), ("coral", "steel_d", "petrol")[i // 2], 8, "z")
    # hearth of paving stones, the kettle, soup, steam pipe
    g = random.Random(5)
    for i in range(9):
        a = 2 * math.pi * i / 9
        bx(r, (.36, .3, .28), polar(.62, a, .15), ("concrete", "concrete_d", "concrete_l")[i % 3], rot_y=90 - math.degrees(a))
    for o in list(r.children)[-9:]:
        o.location.x -= -1.35
        o.location.y -= -.55
    rev(r, [(.02, .42), (.24, .3), (.44, .05)], (-1.35, 0, -.55), "glow_amber", 6)
    rev(r, [(.32, .3), (.46, .55), (.95, .66), (1.0, .7), (1.0, .62), (.88, .6)], (-1.35, 0, -.55), "iron tent_o", 10, lambda k, i: 1 if k == 5 else 0)
    flat(r, [(dsc(-1.35, -.55, .59, 10), "tent_o")], .93)
    flat(r, [(dsc(-1.35 + x, -.55 + z, .08, 6), k) for x, z, k in ((-.3, .1, "grass"), (.1, -.25, "poppy"), (.2, .22, "hazard"), (-.1, .32, "grass"), (-.15, -.1, "poppy"))], .945)
    s(r, (-1.2, .9, -.5), (-.72, 1.65, -.28), .05, "wood_l")
    # counter: a door on two trestles
    p = put(r, .85, -.75, 0)
    b(p, (2.1, .06, .8), (0, .86, 0), "petrol", 0)
    skin(p, [([(x - .34, .902, z - .13), (x + .34, .902, z - .13), (x + .34, .902, z + .13), (x - .34, .902, z + .13)], "petrol_d", (0, 1, 0)) for x in (-.48, .48) for z in (-.19, .19)])
    for x in (-.8, .8):
        for q in (-1, 1):
            s(p, (x, .84, 0), (x, 0, q * .32), .06, "wood_l")
    rev(p, [(0, .02), (.03, .16), (.24, .16), (.24, .02)], (-.78, .88, .1), "white tent_b", 8, lambda k, i: 1 if k == 1 and i % 2 else 0)
    for i in range(3):
        rev(p, [(0, .07), (.07, .13), (.05, .09)], (-.35 + .3 * i, .885, -.22), "white", 7)
        art(p, (-.35 + .3 * i, .965, -.22), (0, 1, 0), [dsc(0, 0, .1, 7)], "tent_o", .005, up=(0, 0, 1))
    b(p, (.5, .04, .3), (.55, .92, .15), "wood_l", 0)
    for i in range(3):
        ball(p, (.4 + .15 * i, .99, .15), .06, ("poppy", "hazard", "grass")[i], 5)
    # bath tub as the sink, plates in it
    t_ = put(r, 1.55, .85, 0)
    P = foot(.85, .42, .2)
    taper(t_, [(x * .82, z * .74) for x, z in P], .18, P, .66, "white")
    taper(t_, [(x * 1.05, z * 1.08) for x, z in P], .64, [(x * 1.05, z * 1.08) for x, z in P], .7, "white")
    flat(t_, [([(x * .9, z * .86) for x, z in P], "petrol_l")], .712)
    for x, a in ((-.4, 20), (-.2, 30), (.35, -25)):
        c(t_, .15, .03, (x, .78, .02), "cream", 8, rot=(a, 0, 70))
    for x in (-.55, .55):
        bx(t_, (.1, .2, .4), (x, .1, 0), "brass")
    # vegetables, menu board, stools of beer crates
    crate(r, -2.35, .75, .62, .4, .46, 5, lid=False)
    for i in range(4):
        ball(r, (-2.5 + .1 * i, .43 + .03 * (i % 2), .66 + .16 * (i % 2)), .1, ("grass", "poppy", "tent_o", "grass_l")[i], 5)
    b(r, (.05, .84, .62), (-2.62, .46, -.95), "wood_d", 0, rot=(0, 0, -12))
    n = (-math.cos(math.radians(12)), math.sin(math.radians(12)), 0)
    art(r, (-2.645, .465, -.95), n, [rc(0, 0, .52, .72)], "black", .014)
    text(r, "SOUP", (-2.645, .62, -.95), n, .085, "white", t=.028)
    art(r, (-2.645, .465, -.95), n, [bar(-.16, -.1, .16, -.1, .03), bar(-.16, -.2, .08, -.2, .03)], "hazard", .028)
    for x in (.35, 1.3):
        b(r, (.42, .36, .32), (x, .18, -1.55), "coral" if x < 1 else "hazard", 0, rot_y=12)
    col(r, "Kettle", (1.5, 1.05, 1.5), (-1.35, .52, -.55))
    col(r, "Counter", (2.1, .95, .8), (.85, .47, -.75))
    col(r, "Tub", (1.8, .75, .9), (1.55, .37, .85))


@model("Camp_Barber", 1500, middle=True)
def barber(r):
    """A car seat on a tyre, the wardrobe mirror of a grand hotel. Everybody wants to look like his passport photo."""
    flat(r, [(rect(-1.5, 1.4, -1.0, 1.0), "canvas_d")], .02)
    F = [(rect(-1.4 + .4 * i, -1.0 + .4 * i, -.9 + .4 * j, -.5 + .4 * j), ("cream", "petrol")[(i + j) % 2]) for i in range(7) for j in range(4)]
    flat(r, F, .034)
    # mirror, leaning wardrobe door with a gold frame
    m_ = bev.grp("set", r, (.95, 0, .15), rot=(0, -90, 0))
    m_.rotation_euler = bev.conv((-6, 90, 0))
    b(m_, (1.1, 2.2, .08), (0, 1.14, 0), "wood_d", .02)
    art(m_, (0, 1.14, -.04), (0, 0, -1), [rc(0, 0, .94, 2.02)], "brass", .013)
    art(m_, (0, 1.14, -.04), (0, 0, -1), [rc(0, 0, .8, 1.88)], "glass", .026)
    art(m_, (0, 1.14, -.04), (0, 0, -1), [[(-.36, -.5), (-.2, -.5), (.3, .4), (.14, .4)], [(-.05, -.7), (.02, -.7), (.36, -.1), (.36, .02)]], "white", .039)
    art(m_, (.24, 1.75, -.04), (0, 0, -1), [rc(0, 0, .16, .2), rc(-.02, -.26, .16, .2)], "paper", .052)
    prismz(m_, [(-.4, 2.22), (.4, 2.22), (.26, 2.36), (0, 2.46), (-.26, 2.36)], -.04, .04, "brass")
    # chair looks to the mirror
    c(r, .36, .2, (-.15, .12, 0), "rubber", 10)
    c(r, .1, .36, (-.15, .3, 0), "steel_d", 7)
    p = put(r, -.15, 0, -90, .42)
    b(p, (.56, .16, .56), (0, .08, 0), "leather", .05)
    b(p, (.56, .7, .14), (0, .46, .3), "leather", .05, rot=(12, 0, 0))
    b(p, (.3, .18, .1), (0, .88, .4), "leather_d", .03, rot=(12, 0, 0))
    for q in (-1, 1):
        s(p, (q * .3, .08, -.2), (q * .3, .34, -.2), .06, "steel_l")
        s(p, (q * .32, .34, -.24), (q * .32, .34, .26), .07, "leather_d")
    s(p, (-.2, .04, -.25), (-.2, -.26, -.52), .035, "steel_l")
    s(p, (.2, .04, -.25), (.2, -.26, -.52), .035, "steel_l")
    s(p, (-.24, -.26, -.54), (.24, -.26, -.54), .07, "wood")
    quads(p, [([(-.26 + .13 * i, .86, .33), (-.13 + .13 * i, .86, .33), (-.13 + .13 * i, .3, .2), (-.26 + .13 * i, .3, .2)], ("cloth_w", "tent_b")[i % 2]) for i in range(4)])
    # pole: stripes winding up
    c(r, .16, .3, (-1.3, .15, -1.1), "concrete_d", 8)
    rev(r, [(.3, .11), (.6, .11), (.9, .11), (1.2, .11), (1.5, .11), (1.8, .11)], (-1.3, 0, -1.1), "poppy white petrol_l", 9, lambda k, i: (i + k) % 3 if k < 5 else 1)
    c(r, .15, .08, (-1.3, 1.82, -1.1), "brass", 9)
    ball(r, (-1.3, 1.97, -1.1), .13, "glow_window", 7)
    # trolley of a pram: bowl, brushes, scissors, bottles
    t_ = put(r, .35, .95, 20)
    b(t_, (.62, .3, .4), (0, .56, 0), "blossom_d", .04)
    bx(t_, (.56, .03, .36), (0, .72, 0), "steel_l")
    for x in (-.22, .22):
        s(t_, (x, .42, 0), (-x, .1, 0), .035, "steel")
        for q in (-1, 1):
            wheel(t_, q, x, .14 * q, .12, .04, "cream", 8)
    s(t_, (-.22, .12, 0), (.22, .12, 0), .03, "steel")
    rev(t_, [(0, .06), (.08, .1), (.06, .07)], (-.16, .735, .02), "white", 7)
    for x, k in ((.04, "tent_b"), (.13, "hazard"), (.22, "poppy")):
        bottle(t_, (x, .73, .06), k, .2, 5, .035)
    art(t_, (.12, .735, -.1), (0, 1, 0), [bar(-.09, -.03, .1, .05, .02), bar(-.09, .05, .1, -.03, .02)], "black", .012, up=(0, 0, 1))
    # hair of three weeks, a broom, the price list
    g = random.Random(9)
    P = []
    for i in range(16):
        x, z, a, k = -.2 + g.uniform(-.75, .6), g.uniform(-.75, .7), g.uniform(0, 6), g.uniform(.07, .13)
        P.append(([(x + math.cos(a + q) * k * f, z + math.sin(a + q) * k * f) for q, f in ((0, 1.4), (1.4, .5), (3.1, 1.2), (4.6, .4))], g.choice(("leather_d", "hazard_d", "black", "coral_d"))))
    flat(r, P, .048)
    s(r, (1.05, .1, -.75), (1.2, 1.5, -.55), .035, "wood_l")
    b(r, (.34, .14, .08), (1.04, .09, -.76), "straw", 0, rot_y=20)
    b(r, (.05, .66, .5), (-1.55, .38, .7), "wood_d", 0, rot=(0, 0, -12))
    n = (-math.cos(math.radians(12)), math.sin(math.radians(12)), 0)
    art(r, (-1.575, .385, .7), n, [rc(0, 0, .42, .56)], "black", .014)
    text(r, "HAIR", (-1.575, .5, .7), n, .066, "white", t=.028)
    art(r, (-1.575, .385, .7), n, [bar(-.14, -.06, .14, -.06, .025), bar(-.14, -.15, .06, -.15, .025)], "hazard", .028)
    col(r, "Chair", (.8, 1.1, .8), (-.1, .55, 0))
    col(r, "Mirror", (.3, 2.3, 1.2), (.98, 1.15, .15))


@model("Camp_TicketBooth", 1500, middle=True)
def booth(r):
    """The number machine. It has printed tickets for months, the board has never changed."""
    W, D = 1.0, .9
    b(r, (2.3, .14, 2.1), (0, .07, 0), "concrete_d", 0)
    b(r, (2 * W, .98, 2 * D), (0, .62, 0), "petrol", .03)
    boxes(r, [(2 * W + .03, .07, 2 * D + .03, 0, .3, 0, 0), (2 * W + .03, .07, 2 * D + .03, 0, .46, 0, 0)], "hazard")
    b(r, (2 * W - .1, 1.02, 2 * D - .1), (0, 1.6, 0), "glass_d", 0)
    boxes(r, [(.12, 1.06, .12, x, 1.08, z, 0) for x in (-W + .06, W - .06) for z in (-D + .06, D - .06)] + [(.08, 1.06, .1, .25, 1.08, -D + .05, 0)], "petrol")
    # shutter down in the window, paper on it, counter with bell
    S_ = Side(r, "z", -1, -D + .05)
    S_.many([(rect(-.86, .2, 1.36, 2.1), "steel_l")] + [], .013)
    S_.many([(rect(-.86, .2, 1.42 + .1 * i, 1.445 + .1 * i), "steel") for i in range(7)], .026)
    art(r, (-.35, 1.78, -D + .05), (0, 0, -1), [[(-.2, -.14), (.2, -.16), (.21, .13), (-.19, .15)]], "paper", .04)
    text(r, "PAUSE", (-.345, 1.78, -D + .05), (0, 0, -1), .044, "poppy_d", t=.052)
    S2 = Side(r, "x", -1, -W + .05)
    S2.many([([(-.5, 1.2), (-.3, 1.2), (.1, 2.05), (-.1, 2.05)], "glass")], .013)
    b(r, (1.9, .07, .4), (0, 1.13, -D - .12), "wood_l", 0)
    rev(r, [(0, .08), (.05, .07), (.075, .02)], (-.75, 1.165, -D - .14), "brass", 8)
    # roof, board with the glowing nought
    b(r, (2.5, .12, 2.3), (0, 2.17, 0), "petrol_d", 0)
    boxes(r, [(2.52, .05, 2.32, 0, 2.215, 0, 0)], "hazard")
    for x in (-.9, .9):
        s(r, (x, 2.2, .25), (x, 2.5, .2), .08, "iron")
        s(r, (x, 2.2, .75), (x, 2.95, .3), .05, "iron")
    b(r, (2.5, 1.12, .2), (0, 2.94, .2), "iron", .03)
    b(r, (2.6, .06, .24), (0, 3.52, .2), "iron", 0)
    text(r, "NOW SERVING", (0, 3.28, .1), (0, 0, -1), .15, "glow_amber", .26, .016)
    text(r, "0", (0, 2.76, .1), (0, 0, -1), .34, "glow_amber", .3, .03)
    art(r, (0, 2.76, .1), (0, 0, -1), [rc(0, 0, .7, .74)], "black", .013)
    S3 = Side(r, "x", -1, -1.25)
    S3.many([(rect(.12, .28, 2.5, 3.4), "hazard")], .013)
    # ticket machine: the paper does not stop
    p = put(r, .58, -1.22, 0)
    c(p, .05, .95, (0, .5, 0), "steel", 6)
    c(p, .2, .06, (0, .03, 0), "iron", 8)
    b(p, (.34, .42, .26), (0, 1.16, 0), "poppy", .03)
    art(p, (0, 1.2, -.13), (0, 0, -1), [rc(0, 0, .2, .03)], "black", .013)
    g = random.Random(4)
    pts = [(-.13, 1.2), (-.24, 1.14), (-.26, .7), (-.28, .2), (-.36, .04), (-.6, .03), (-.5, .14), (-.34, .12), (-.44, .24), (-.62, .16), (-.75, .03)]
    curve_strip(p, pts, .15, "paper", "z", 0)
    heap(r, .5, .3, "paper white cream", 3, 8, 2, (-.62, 0, -1.42), 1.1, .7, .3)
    P = []
    for i in range(22):
        a, q, w = g.uniform(0, 6.28), g.uniform(.4, 1.25), g.uniform(0, 3.1)
        x, z = -.5 + math.cos(a) * q * 1.05, -1.5 + math.sin(a) * q * .42
        u, v = math.cos(w), math.sin(w)
        P.append(([(x + u * e * .09 - v * f * .05, z + v * e * .09 + u * f * .05) for e, f in ((-1, -1), (1, -1), (1, 1), (-1, 1))], ("paper", "white", "blossom")[i % 3]))
    flat(r, P, .03)
    # megaphone, clock without hands
    c(r, .06, .56, (-1.02, 2.45, -.75), "steel_d", 5)
    rev(r, [(0, .06), (.3, .2), (.28, .15), (.1, .04)], (-1.02, 2.76, -.72), "steel_l iron", 8, lambda k, i: 1 if k > 1 else 0, rot=(-90, 0, 0))
    col(r, "Booth", (2.2, 2.3, 2.0), (0, 1.15, 0))
    col(r, "Machine", (.4, 1.4, .4), (.58, .7, -1.22))


@model("Camp_Goal", 1500, middle=True)
def goal(r):
    """Lane two against lane three. Nobody can remember the score, so it is nil nil."""
    W, H, D = 2.3, 2.0, 1.3
    for q in (-1, 1):
        log(r, (q * W, 0, 0), (q * W, H + .05, 0), .075, "white", 7)
        boxes(r, [(.17, .16, .17, q * W, .3 + .55 * i, 0, 0) for i in range(3)], "poppy")
        s(r, (q * W, H - .02, .8), (q * W, .02, D), .05, "steel")
        rope(r, [(q * W, H, 0), (q * (W + .1), .03, D + .15)], .02, "canvas")
        P, B = [], .8
        top = lambda z: H if z <= B else H * (D - z) / (D - B)
        for i in range(1, 7):
            z = D * i / 7
            P.append(([(q * W, .02, z), (q * W, .02, z + .02), (q * W, top(z) - .02, z + .02), (q * W, top(z) - .02, z)], "white"))
        for i in range(1, 7):
            y = H * i / 7
            e = D - (D - B) * y / H
            P.append(([(q * W, y, 0), (q * W, y + .02, 0), (q * W, y + .02, e), (q * W, y, e)], "white"))
        quads(r, P)
        s(r, (q * W, H, 0), (q * W, H - .02, B), .05, "steel")
    log(r, (-W - .08, H, 0), (W + .08, H, 0), .075, "white", 7)
    s(r, (-W, .04, D), (W, .04, D), .05, "steel")
    net(r, [(-W, H, .02), (W, H, .02), (W, H - .02, .8), (-W, H - .02, .8)], 16, 4, .025, "white")
    net(r, [(-W, H - .02, .8), (W, H - .02, .8), (W, .05, D), (-W, .05, D)], 16, 7, .025, "white")
    # the hole a hard shot tore, mended with a scarf
    n = Vector((0, D, H)).normalized()
    quads(r, [([(.7 + .16 * i, 2.03, .3 + .05 * (i % 2)), (.86 + .16 * i, 2.03, .3 + .05 * ((i + 1) % 2)), (.86 + .16 * i, 2.03, .52), (.7 + .16 * i, 2.03, .52)], ("tent_b", "cream")[i % 2]) for i in range(5)])
    # ball, ball marks, jackets, water, the board
    bev.blob("p", (.2, .2, .2), (-.6, .2, -.7), ms("black white white"), r, seed=1, subdiv=1, jit=0)
    ball_ = list(r.children)[-1]
    for i, p in enumerate(ball_.data.polygons):
        p.material_index = 0 if i % 7 == 0 else 1
    flat(r, [(rect(-W - .3, W + .3, -.09, -.02), "white"), (rect(-W - .3, -W - .22, -1.3, -.09), "white"), (rect(W + .22, W + .3, -1.3, -.09), "white"), (rect(-W - .3, W + .3, -1.38, -1.3), "white")], .022)
    splat(r, .1, -.55, .7, "mud", .012, 4, 9, 1.8)
    b(r, (.5, .1, .4), (-2.75, .05, -.5), "tent_g", .04, rot_y=25)
    b(r, (.4, .1, .34), (-2.72, .14, -.46), "cloth_r", .04, rot_y=-15)
    crate(r, 2.8, -.45, .4, .32, .5, 0, lid=False)
    for i in range(3):
        bottle(r, (2.72 + .12 * (i % 2), .2, -.58 + .13 * i), ("tent_b", "petrol_l")[i % 2], .32, 6, .05)
    p = put(r, -2.9, .75, 28)
    for q in (-1, 1):
        s(p, (q * .55, 0, 0), (q * .55, 1.75, .02), .06, "wood")
    b(p, (1.4, .8, .06), (0, 1.32, 0), "petrol_d", 0)
    boxes(p, [(1.48, .06, .1, 0, y, 0, 0) for y in (.89, 1.7)], "wood_l")
    text(p, "0", (-.4, 1.32, -.03), (0, 0, -1), .26, "white", .2)
    text(p, "0", (.4, 1.32, -.03), (0, 0, -1), .26, "white", .2)
    art(p, (0, 1.32, -.03), (0, 0, -1), [rc(0, .1, .07, .07), rc(0, -.1, .07, .07)], "hazard", .013)
    hang(p, (.5, 1.74, -.075), (1, 0, 0), TOWEL, "hazard", .8)
    col(r, "Post_W", (.2, 2.0, .2), (-W, 1.0, 0))
    col(r, "Post_E", (.2, 2.0, .2), (W, 1.0, 0))
    col(r, "Net", (4.6, 1.0, .5), (0, .5, 1.1))
    col(r, "Board", (1.3, 1.7, .2), (-2.9, .85, .75), 28)


@model("Camp_Washing", 1500, middle=True)
def washday(r):
    """Three poles, two lines, the whole alphabet of a family. The big sheet carries a message for the balloon: HERE."""
    P = [(-2.3, 1.25), (.1, .4), (2.4, -.85)]
    for x, z in P:
        s(r, (x, 0, z), (x, 2.35, z), .09, "wood")
        s(r, (x - .32, 2.2, z), (x + .32, 2.2, z), .06, "wood_l")
        c(r, .2, .12, (x, .06, z), "concrete_d", 7)
    a, m_, e = ((x, 2.22, z) for x, z in P)
    washing(r, a, m_, [(.14, SOCK, "poppy", 1.1), (.2, SOCK, "poppy", 1.1), (.34, SHIRT, "tent_b", 1.2), (.55, PANTS, "cloth_b", 1.15), (.72, SHIRT, "hazard", .75), (.86, DRESS, "coral", 1.1)], .16, .02)
    a2, m2 = (a[0] - .3, a[1], a[2] - .05), (m_[0] - .28, m_[1], m_[2] - .3)
    # sheet with letters over the second line
    d = (Vector(e) - Vector(m_)).normalized()
    o = Vector(m_) + d * .35 - Vector((0, .1, 0))
    F = []
    n = 8
    up = Vector((0, 1, 0))
    nrm = Vector((d.z, 0, -d.x))
    if nrm.z > 0:
        nrm = -nrm
    for i in range(n):
        q = lambda k, y: tuple(o + d * (1.7 * k / n) - up * y + nrm * (.05 * math.sin(k * 1.6) * y))
        F.append(([q(i, 0), q(i + 1, 0), q(i + 1, 1.25), q(i, 1.25)], "cloth_w"))
    quads(r, F)
    rope(r, sag(m_, e, .06, 4), .02, "canvas")
    text(r, "HERE", tuple(o + d * .85 - up * .6), tuple(nrm), .22, "poppy_d", .2, .09)
    hang(r, tuple(Vector(m_).lerp(Vector(e), .92) - up * .03), tuple(d), SOCK, "tent_g", 1.2)
    # second line lower, small things
    washing(r, (-2.6, 2.17, 1.25), (-.2, 2.17, .4), [(.3, TOWEL, "cream", .9), (.62, TOWEL, "tent_o", .9), (.8, SOCK, "tent_g", 1.0)], .2, .016)
    # tub with a board, basket, puddle, pegs, soap; a cat has made the clean sheets its bed
    rev(r, [(0, .42), (.36, .5), (.36, .45), (.26, .43)], (-.95, 0, -.75), "steel_l steel petrol_l", 10, lambda k, i: 2 if k > 2 else i % 2)
    flat(r, [(dsc(-1.0, -.74, .13, 7), "white"), (dsc(-.8, -.6, .1, 6), "white"), (dsc(-.85, -.92, .12, 7), "white")], .285)
    p = bev.grp("set", r, (-.62, .12, -.78), rot=(0, -90, 0))
    p.rotation_euler = bev.conv((-24, 90, 0))
    b(p, (.42, .8, .05), (0, .4, 0), "wood_l", 0)
    boxes(p, [(.32, .03, .03, 0, .2 + .08 * i, -.035, 0) for i in range(6)], "steel_l")
    splat(r, -1.0, -.9, .85, "petrol_d", .012, 3, 9, 1.3)
    rev(r, [(0, .3), (.3, .38), (.29, .33), (.2, .32)], (.75, 0, -.55), "wood_l wood cloth_w", 9, lambda k, i: 2 if k > 2 else (i + k) % 2)
    b(r, (.42, .12, .36), (.75, .26, -.55), "cloth_w", .05, rot_y=20)
    rev(r, [(-.2, .03), (-.12, .11), (.06, .11), (.16, .05)], (.75, .38, -.55), "tent_o", 6, None, "x")
    ball(r, (.58, .43, -.6), .075, "tent_o", 5)
    for q in (-1, 1):
        cone(r, (.57, .48, -.6 + q * .04), .03, .07, "coral_d", 3)
    rope(r, [(.9, .38, -.52), (.98, .36, -.68), (.82, .36, -.78)], .045, "coral_d")
    for x, z in P:
        col(r, "Pole", (.3, 2.3, .3), (x, 1.15, z))
    col(r, "Tub", (1.0, .5, 1.0), (-.95, .25, -.75))
    NOTES["Camp_Washing"] = "Only poles and tub block, one walks through under the washing."


@model("Camp_Library", 1500, middle=True)
def library(r):
    """A refrigerator full of novels: dry, mice cannot get in, and the light goes on when you open it."""
    g = random.Random(11)
    flat(r, [(rect(-1.5, .9, -1.1, .5), "cloth_b")], .02)
    flat(r, [(rect(-1.4, .8, -1.0, -.92), "cream"), (rect(-1.4, .8, .32, .4), "cream"), (dsc(-.3, -.3, .3, 6), "hazard")], .032)
    # fridge, open to the camera
    p = put(r, .55, .85, 0)
    k = "mint"
    boxes(p, [(.06, 1.95, .7, q * .45, .08, 0, 0) for q in (-1, 1)] + [(.96, .08, .7, 0, .05, 0, 0), (.96, .1, .7, 0, 1.98, 0, 0), (.9, 1.9, .06, 0, .1, .32, 0)], k)
    skin(p, [([(-.42, .13, .28), (.42, .13, .28), (.42, 1.98, .28), (-.42, 1.98, .28)], "white", (0, 0, -1))])
    boxes(p, [(.84, .03, .56, 0, .55 + .46 * i, 0, 0) for i in range(3)], "steel_l")
    bx(p, (.3, .05, .2), (0, 1.95, -.1), "glow_window")
    B = []
    for j in range(4):
        x = -.4
        while x < .33:
            w = g.uniform(.05, .1)
            B.append((w - .008, g.uniform(.26, .38), .3, x + w / 2, (.13, .58, 1.04, 1.5)[j], -.06, g.randrange(5)))
            x += w
            if g.random() < .12:
                x += .12
    boxes(p, B[:30], "poppy_d petrol_l hazard cream tent_g")
    d = bev.grp("set", p, (-.47, 0, -.36), rot_y=-118)
    b(d, (.92, 1.86, .09), (.46, 1.08, 0), k, .03)
    boxes(d, [(.8, .05, .16, .46, .5 + .5 * i, .1, 0) for i in range(3)], "white")
    boxes(d, [(.07, .22, .12, .2 + .09 * i, .55 + .5 * j, .11, (i + j) % 4) for j in range(3) for i in range(4)], "coral petrol cream hazard")
    bx(d, (.05, .4, .05), (.86, 1.1, -.07), "steel_l")
    # chest of drawers as a shelf, stacked upwards
    q = put(r, -.75, .95, 6)
    b(q, (1.1, 1.0, .5), (0, .5, 0), "wood", 0)
    for i in range(3):
        o = (.16, .04, .28)[i]
        b(q, (.98, .27, .3), (0, .19 + .31 * i, -.12 - o), "wood_l", 0)
        boxes(q, [(.09, .22, .24, -.38 + .11 * j, .2 + .31 * i, -.12 - o, (i + j * 2) % 4) for j in range(8) if (i, j) not in ((0, 5), (1, 2), (2, 6))], "poppy_d tent_b cream hazard")
        bx(q, (.16, .03, .03), (0, .2 + .31 * i, -.28 - o), "brass")
    for i, (w, k2) in enumerate(((.42, "petrol"), (.38, "coral_d"), (.4, "hazard"), (.31, "cream"), (.37, "tent_g"))):
        bx(q, (w, .085, .28 - .014 * i), (-.25, 1.035 + .07 * i, 0), k2, rot_y=g.uniform(-16, 16))
    c(q, .1, .03, (.3, 1.015, 0), "brass", 7)
    s(q, (.3, 1.0, 0), (.3, 1.32, 0), .03, "brass")
    c(q, .19, .2, (.3, 1.4, 0), "glow_window", 8, r2=.1)
    # sign, armchair, umbrella over it, an open book on the arm
    b(q, (1.3, .34, .05), (0, 1.86, .2), "cream", 0)
    for x in (-.55, .55):
        s(q, (x, 1.0, .22), (x, 1.75, .22), .05, "wood_d")
    text(q, "BOOKS", (0, 1.86, .175), (0, 0, -1), .14, "petrol", .22)
    a = put(r, -.55, -.35, 150)
    b(a, (.8, .3, .72), (0, .2, 0), "tent_g", .05)
    b(a, (.8, .72, .2), (0, .56, .34), "tent_g", .06, rot=(10, 0, 0))
    for e in (-1, 1):
        b(a, (.18, .28, .7), (e * .4, .44, 0), "grass_d", .04)
    b(a, (.5, .1, .5), (0, .39, -.06), "hazard", 0)
    quads(a, [([(-.4, .62, -.2), (-.27, .59, -.2), (-.27, .59, -.02), (-.4, .62, -.02)], "white"), ([(-.4, .62, -.2), (-.53, .59, -.2), (-.53, .59, -.02), (-.4, .62, -.02)], "white")])
    for i in range(5):
        bx(r, (.3, .07, .22), (-1.4, .06 + .07 * i, -.5), ("coral", "petrol", "cream", "poppy_d", "tent_b")[i], rot_y=g.uniform(-20, 20))
    mug(r, (-1.4, .375, -.5))
    stool(r, .6, -.55, .4, .18, "tent_o", "wood")
    b(r, (.24, .05, .18), (.6, .43, -.55), "poppy", 0, rot_y=25)
    col(r, "Fridge", (1.0, 2.0, .8), (.55, 1.0, .85))
    col(r, "Chest", (1.2, 1.1, .8), (-.75, .55, .85))
    col(r, "Chair", (.9, .9, .9), (-.55, .45, -.35), 150)


@model("Camp_FireBarrel", 1200, middle=True)
def fire_barrel(r):
    """Where the queue talks at night. Seats: a tyre, a suitcase, a case of lemonade, the back seat of somebody's car."""
    rev(r, [(0, .3), (.28, .3), (.3, .325), (.32, .3), (.58, .3), (.6, .325), (.62, .3), (.88, .3), (.9, .33), (.9, .28), (.7, .26)], (0, 0, 0), "rust rust_d black", 10, lambda k, i: 2 if k > 8 else (1 if (i + k) % 5 == 0 or k in (1, 4) else 0))
    ap = .3 * math.cos(math.pi / 10)
    for i in range(10):
        a = 2 * math.pi * (i + .5) / 10
        for y in (.14, .46):
            if (i + (y > .3)) % 2:
                art(r, (math.cos(a) * ap, y, math.sin(a) * ap), (math.cos(a), 0, math.sin(a)), [[(0, -.07), (.05, 0), (0, .07), (-.05, 0)]], "glow_amber", .013)
    flat(r, [(dsc(0, 0, .27, 9), "glow_red")], .74)
    for x, z, h, R in ((0, .02, .62, .16), (.12, -.08, .42, .1), (-.11, -.05, .48, .1), (-.02, .13, .36, .09)):
        rev(r, [(0, R * .7), (h * .3, R), (h, 0)], (x, .75, z), "glow_amber", 5)
    rev(r, [(0, .06), (.12, .08), (.34, 0)], (.02, .76, -.13), "glow_white", 5)
    for a, h in ((.4, .3), (2.2, .24), (4.2, .34)):
        s(r, polar(.05, a, .72), polar(.32, a, .95 + h), .07, "wood_d")
    # sausages on sticks
    for a in (2.9, 5.4):
        s(r, polar(1.15, a, .01), polar(.12, a, 1.16), .024, "wood_l")
        log(r, polar(.2, a, 1.07), polar(.08, a, 1.2), .035, "coral_d", 5)
    # seats
    for y in (.1, .3):
        c(r, .4 if y < .2 else .38, .21, (1.15, y, .35), "rubber", 10)
    b(r, (.62, .08, .62), (1.15, .42, .35), "cloth_r", .04, rot_y=20)
    case(r, .72, .42, .36, (-.25, 0, -1.2), "leather", 6, "leather_d")
    crate(r, -1.12, .7, .5, .42, .4, 32, 0, "hazard hazard_d hazard", lid=False)
    for i in range(3):
        bottle(r, (-1.24 + .13 * i, .26, .74 - .07 * i), "green", .3, 5, .045)
    p = put(r, .15, 1.3, 0)
    b(p, (1.4, .22, .5), (0, .13, -.02), "petrol", .05)
    b(p, (1.4, .5, .14), (0, .42, .28), "petrol", .05, rot=(12, 0, 0))
    boxes(p, [(.03, .02, .44, x, .238, -.03, 0) for x in (-.24, .24)], "petrol_d")
    b(p, (.6, .05, .56), (.36, .27, .02), "tent_o", 0, rot_y=6)
    g_ = grp("set", r, (-1.32, .0, -.35), rot=(-18, 60, 0))
    prismz(g_, [(-.17, .02), (.17, .02), (.2, .16), (.12, .3), (.15, .42), (0, .5), (-.15, .42), (-.12, .3), (-.2, .16)], -.05, .05, "wood_l")
    s(g_, (0, .45, -.06), (0, 1.0, -.06), .05, "wood_d")
    art(g_, (0, .24, -.05), (0, 0, -1), [dsc(0, 0, .06, 7)], "black", .012)
    s(g_, (0, .5, -.03), (0, .0, .32), .03, "wood_d")
    mug(r, (-.3, .425, -1.2), "coral")
    # ash and split wood
    splat(r, 0, 0, .62, "asphalt_d", .012, 5, 10)
    for i in range(4):
        log(r, (.75 + .13 * (i % 2), .07 + .12 * (i // 2), -.95), (1.05 + .13 * (i % 2), .07 + .12 * (i // 2), -.6), .07, "wood_d wood_l", 5)
    col(r, "Barrel", (.66, 1.0, .66), (0, .5, 0))
    col(r, "Tyres", (.8, .45, .8), (1.15, .22, .35))
    col(r, "Seat", (1.4, .6, .6), (.15, .3, 1.35))
    col(r, "Case", (.75, .45, .4), (-.25, .22, -1.2))


# ================================================================ the yard of confiscated things

def horse(r, at, yaw, coat, mane, deco, pose=0, pole=True, k=1.0):
    """Carved carousel horse, nose to -z: a real horse, collected and in mid leap. at = middle of the belly."""
    g = bev.grp("set", r, at, rot_y=yaw)
    g.scale = (k, k, k)
    loft(g, [((0, .02, .62), .11, .12), ((0, .05, .46), .2, .23), ((0, -.02, .1), .19, .21), ((0, .0, -.28), .21, .25), ((0, .1, -.52), .12, .17)], coat, 6)
    dip = (.0, .1, -.06)[pose % 3]
    neck = [((0, .06, -.36), .15, .2), ((0, .36 - dip * .3, -.6), .1, .15), ((0, .64 - dip, -.74), .075, .11), ((0, .7 - dip, -.86), .085, .1), ((0, .5 - dip, -1.08), .055, .065)]
    loft(g, neck, coat, 5)
    for q in (-1, 1):
        cone(g, (q * .05, .74 - dip, -.76), .035, .14, coat, 3, rot=(-10, 0, -q * 8))
    # mane, tail
    prism(g, [(-.3, .24), (-.42, .5 - dip * .3), (-.62, .74 - dip), (-.8, .84 - dip), (-.7, .62 - dip), (-.52, .34), (-.36, .14)], .035, (0, 0, 0), mane)
    loft(g, [((0, .1, .6), .05, .05), ((0, .1, .82), .08, .07), ((0, -.24, .98), .09, .07), ((0, -.5, .9), .02, .02)], mane, 4)
    # legs: gathered in front, thrown back behind
    fr = (((-.14, -.4), (-.3, -.66), (-.62, -.5)), ((-.12, -.5), (-.42, -.6), (-.7, -.86)), ((-.16, -.36), (-.44, -.4), (-.6, -.62)))[pose % 3]
    fl = (((-.14, -.44), (-.24, -.72), (-.54, -.82)), ((-.14, -.36), (-.34, -.68), (-.66, -.6)), ((-.12, -.46), (-.3, -.74), (-.58, -.88)))[pose % 3]
    bk = (((-.1, .5), (-.4, .62), (-.74, .9)), ((-.1, .5), (-.44, .5), (-.72, .78)), ((-.1, .52), (-.36, .72), (-.62, 1.02)))[pose % 3]
    for q, P in ((-1, fr), (1, fl), (-1, bk), (1, [(y - .03, z - .12) for y, z in bk])):
        (y0, z0), (y1, z1), (y2, z2) = P
        x = q * .12
        loft(g, [((x * .8, y0 + .05, z0), .08, .1), ((x, y1, z1), .045, .05), ((x, y2 - .01, z2), .036, .04)], coat, 4)
        bx(g, (.08, .12, .1), (x, y2 + .01, z2), "brass")
    # saddle cloth, saddle, straps, rosette
    F = []
    for q in (-1, 1):
        F += [([(0, .235, -.18), (0, .235, .3), (q * .16, .16, .3), (q * .17, .16, -.18)], deco, (q * .5, 1, 0)), ([(q * .17, .165, -.18), (q * .16, .165, .3), (q * .235, -.08, .26), (q * .24, -.08, -.14)], deco, (q, .3, 0)),
              ([(q * .24, -.06, -.14), (q * .235, -.06, .26), (q * .232, -.12, .26), (q * .236, -.12, -.14)], "brass", (q, .1, 0))]
    skin(g, F)
    prism(g, [(-.14, .2), (-.16, .34), (-.06, .27), (.14, .27), (.26, .38), (.24, .2)], .11, (0, 0, 0), "leather")
    skin(g, [([(q * .1, .72 - dip, -.82), (q * .1, .6 - dip, -.98), (q * .1, .57 - dip, -.95), (q * .1, .7 - dip, -.78)], deco, (q, 0, 0)) for q in (-1, 1)] + [([(q * .098, .72 - dip, -.86), (q * .098, .695 - dip, -.83), (q * .098, .67 - dip, -.86), (q * .098, .695 - dip, -.89)], "black", (q, 0, 0)) for q in (-1, 1)])
    return g


@model("Imp_Carousel", 3500, middle=True, spins=(("Anim_Ring", "y"),))
def carousel(r):
    """Taken off a travelling family in one piece. The canvas is gone but for a few fields, the horses still run."""
    N = 16
    A = lambda i: 2 * math.pi * i / N
    rev(r, [(0, 3.95), (.14, 3.95), (.14, 2.4)], (0, 0, 0), "petrol_d", N)
    for i in range(N):
        a, q = A(i + .5), 3.95 * math.cos(math.pi / N)
        if i % 2:
            art(r, (math.cos(a) * q, .07, math.sin(a) * q), (math.cos(a), 0, math.sin(a)), [rc(0, 0, 1.0, .06)], "brass", .013)
    ring = pivot(r, "Anim_Ring")
    deck = rev(ring, [(.17, 3.72), (.34, 3.8), (.38, 3.72), (.38, .5)], (0, 0, 0), "poppy_d brass cream wood_l", N, lambda k, i: (0, 1, 2 + i % 2)[k])
    deck["held"] = True
    # middle: eight mirrors, painted panels, the organ's pipes
    c(ring, .95, .34, (0, .52, 0), "poppy_d", 8)
    c(ring, .78, 2.9, (0, 2.1, 0), "cream", 8)
    ap = .78 * math.cos(math.pi / 8)
    for i in range(8):
        a = 2 * math.pi * (i + .5) / 8
        d = (math.cos(a), 0, math.sin(a))
        at = (d[0] * ap, 2.0, d[2] * ap)
        arch = lambda w, y0, y1: [(-w, y0), (w, y0), (w, y1), (w * .6, y1 + .14), (0, y1 + .2), (-w * .6, y1 + .14), (-w, y1)]
        art(ring, at, d, [arch(.24, -1.05, .85)], "brass", .013)
        art(ring, at, d, [arch(.19, -.99, .81)], ("glass", "petrol")[i % 2], .026)
        if i % 2:
            art(ring, at, d, [star(0, .55, .14), dsc(0, .1, .1, 7), bar(0, 0, 0, -.7, .03), bar(0, -.3, .12, -.18, .03), bar(0, -.45, -.12, -.33, .03)], "hazard blossom grass_l", .039, tones=[0, 1, 2, 2, 2])
        else:
            art(ring, at, d, [[(-.14, -.7), (-.02, -.7), (.15, .1), (.15, .4)], [(-.15, -.1), (-.15, .15), (.0, .7), (.06, .55)]], "white", .039)
    rev(ring, [(3.36, .8), (3.62, 1.12), (3.8, 1.2), (3.86, .5)], (0, 0, 0), "brass coral", 8, lambda k, i: 0 if k != 1 else 1)
    # frame of the roof: ribs, rim with bulbs, only five fields of canvas left
    R0, y0, y1 = 3.7, 3.72, 4.72
    rim = [polar(R0, A(i), y0) for i in range(N)]
    tube(ring, rim, .06, "brass", 4, loop=True)
    for i in range(0, N, 2):
        s(ring, polar(R0, A(i), y0), polar(.3, A(i), y1), .07, "wood_l")
    left = (1, 2, 3, 6, 7, 12)
    F = []
    for i in left:
        k = ("poppy", "cream")[i % 2]
        for e, up in ((.05, 1), (.02, -1)):
            F.append(([polar(R0, A(i), y0 + e), polar(R0, A(i + 1), y0 + e), polar(1.9, A(i + 1), y0 + e + .5), polar(1.9, A(i), y0 + e + .5)], k, (0, up, 0)))
            F.append(([polar(1.9, A(i), y0 + e + .5), polar(1.9, A(i + 1), y0 + e + .5), polar(.3, A(i + 1), y1 + e), polar(.3, A(i), y1 + e)], k, (0, up, 0)))
    skin(ring, F)
    quads(ring, [([polar(2.6, A(4) + .02, 4.02), polar(3.5, A(4) + .02, 3.78), polar(3.3, A(4) + .2, 3.3), polar(2.7, A(4) + .12, 3.5)], "cream"), ([polar(2.4, A(13) + .01, 4.1), polar(3.6, A(13) + .01, 3.76), polar(3.55, A(13) + .1, 3.2)], "poppy")])
    # painted shields round the rim, every second one, with a bulb between
    for i in range(N):
        a, q = A(i + .5), 3.76 * math.cos(math.pi / N)
        u, d = Vector((-math.sin(a), 0, math.cos(a))), Vector((math.cos(a), 0, math.sin(a)))
        c0 = d * q + Vector((0, 3.62, 0))
        pts = [(-.56, .2), (.56, .2), (.56, -.02), (.3, -.2), (0, -.28), (-.3, -.2), (-.56, -.02)]
        if i in (5, 9):         # fallen off
            continue
        quads(ring, [([tuple(c0 + u * x + Vector((0, y, 0))) for x, y in pts], ("petrol", "poppy_d")[i % 2])])
        art(ring, tuple(c0), tuple(d), [dsc(0, 0, .13, 7) if i % 2 else star(0, .0, .17)], "hazard", .02)
    for i in range(N):
        bx(ring, (.09, .13, .09), polar(3.76, A(i), 3.62), "glow_amber" if i not in (3, 10) else "iron", rot_y=45 - math.degrees(A(i)))
    ball(ring, (0, 4.84, 0), .2, "brass", 8)
    s(ring, (0, 4.95, 0), (0, 5.4, 0), .04, "brass")
    quads(ring, [([(0, 5.4, 0), (0, 5.12, 0), (.32, 5.2, .06), (.6, 5.13, 0), (.6, 5.34, 0), (.32, 5.44, .06)], "poppy")])
    # six horses, a swan boat, and a pole without its horse
    coats = (("white", "hazard", "poppy"), ("wood_d", "black", "tent_b"), ("cream", "wood", "petrol"), None, ("black", "steel_l", "coral"), ("tent_o", "cream", "petrol_d"), "swan", ("steel_l", "white", "poppy_d"))
    for i, e in enumerate(coats):
        a = 2 * math.pi * i / 8 + .2
        R = 2.85 if i % 2 == 0 else 2.6
        x, _, z = polar(R, a)
        if e == "swan":
            p = put(ring, x, z, -math.degrees(a), .38)
            for q in (-1, 1):
                prism(p, [(-.7, .05), (-.8, .4), (-.62, .5), (-.3, .34), (.3, .4), (.66, .78), (.8, .5), (.6, .05)], .05, (q * .42, 0, 0), "white")
            bx(p, (.8, .1, 1.2), (0, .1, 0), "poppy_d")
            b(p, (.78, .1, .4), (0, .36, .3), "poppy", 0)
            b(p, (.78, .5, .08), (0, .6, .54), "poppy", 0)
            loft(p, [((0, .1, -.62), .2, .2), ((0, .55, -.9), .11, .1), ((0, .95, -.8), .08, .08), ((0, 1.2, -.92), .09, .09), ((0, 1.14, -1.08), .05, .05)], "white", 5)
            cone(p, (0, 1.14, -1.08), .05, .18, "tent_o", 4, rot=(-100, 0, 0))
            continue
        c(ring, .035, 3.36, (x, 2.05, z), "brass", 5)
        s(ring, (x, 3.68, z), polar(1.0, a, 3.68), .06, "wood_l")
        if e is None:
            c(ring, .1, .06, (x, .4, z), "brass", 7)
            tag(ring, (x, 1.35, z - .036), (-.6, 0, -.8), size=.3)
            continue
        horse(ring, (x, 1.36 + (.0, .22, -.08)[i % 3], z), -math.degrees(a), *e, pose=i)
    col(r, "Column", (1.7, 3.6, 1.7), (0, 1.8, 0))
    for y in (0, 45, 90, 135):
        col(r, "Edge", (7.4, .38, 3.1), (0, .19, 0), y)
    NOTES["Imp_Carousel"] = "Anim_Ring turns around y (platform, horses, column, roof). The horses run clockwise seen from above: turn it by +y in Unity."


def piano(p, wood, dark, keys=True):
    """Upright piano, player to -z. Foot at the origin of p."""
    b(p, (1.5, 1.2, .42), (0, .6, .16), wood, .03)
    bx(p, (1.58, .06, .5), (0, 1.21, .15), dark)
    bx(p, (1.5, .1, .34), (0, .66, -.18), dark)
    art(p, (0, .93, -.05), (0, 0, -1), [rc(-.38, 0, .6, .3), rc(.38, 0, .6, .3)], dark, .013)
    for q in (-1, 1):
        s(p, (q * .68, .62, -.3), (q * .68, .04, -.3), .08, dark)
        bx(p, (.12, .06, .5), (q * .68, .03, -.12), dark)
        bx(p, (.05, .09, .1), (q * .6, 1.0, -.08), "brass")
    if keys:
        art(p, (0, .71, -.22), (0, 1, 0), [rc(0, 0, 1.24, .2)], "white", .012, up=(0, 0, 1))
        art(p, (0, .71, -.22), (0, 1, 0), [rc(-.57 + .088 * i, .035, .04, .12) for i in range(14) if i % 7 not in (2, 6)], "black", .024, up=(0, 0, 1))
    boxes(p, [(.04, .03, .1, x, .06, -.08, 0) for x in (-.07, .07)], "brass")


@model("Imp_PianoStack", 1500, middle=True)
def pianos(r):
    """Eleven pianos were taken off people at this border. Four of them are here, one keeps playing when it rains."""
    piano(put(r, -.95, .5, 4), "wood", "wood_d")
    piano(put(r, .85, .62, -6), "black", "iron")
    p = bev.grp("set", r, (-.05, 1.24, .6), rot=(0, 9, 0))
    piano(p, "cream", "canvas_d")
    # third: tipped on its back on the top? no: a stool, scores and a metronome
    rev(p, [(1.24, .1), (1.44, .03)], (.42, 0, .1), "wood_d", 4)
    boxes(p, [(.3, .04, .22, -.4, 1.24 + .04 * i, .1, i % 2) for i in range(3)], "paper cloth_w")
    # grand piano on its flank, the lid as a sail
    g = bev.grp("set", r, (.55, .0, -1.2), rot=(0, -12, 0))
    P = [(-1.0, .1), (.95, .1), (1.02, .5), (.95, .85), (.6, 1.0), (.3, 1.2), (.05, 1.5), (-.4, 1.62), (-.85, 1.5), (-1.0, 1.2)]
    prismz(g, P, -.16, .2, "poppy_d")
    skin(g, [([(x * .92, .12 + (y - .1) * .92, -.175) for x, y in P], "brass", (0, 0, -1))])
    skin(g, [([(-.8 + .11 * i, .42, -.19), (-.785 + .11 * i, .42, -.19), (-.785 + .085 * i, 1.32 - .05 * i - (.2 if i > 9 else 0), -.19), (-.8 + .085 * i, 1.32 - .05 * i - (.2 if i > 9 else 0), -.19)], "black", (0, 0, -1)) for i in range(13)])
    bx(g, (1.8, .14, .1), (-.02, .3, -.16), "wood_d")
    q_ = bev.grp("set", g, (-1.0, .1, .2), rot=(0, 14, 0))
    for x, y in ((.7, .45), (-.55, .5), (-.4, 1.35)):
        log(g, (x, y, .18), (x, y, .62), .05, "poppy_d", 6, .035)
    b(g, (2.2, .12, .5), (0, .05, .05), "wood", 0)
    # lid leaning beside it
    l_ = bev.grp("set", r, (-1.35, .02, -.62), rot=(16, 24, 0))
    prismz(l_, [(x * .95, y - .1) for x, y in P], 0, .05, "poppy")
    # stool, tag, ropes, a bird sitting on middle C
    s(r, (-1.72, .02, -.95), (-1.72, .45, -.95), .06, "iron")
    c(r, .2, .08, (-1.72, .48, -.95), "poppy_d", 9)
    for z in (.3, .95):
        rope(r, [(-1.72, .02, z), (-1.7, 1.26, z), (-.84, 2.5, z + .02), (.72, 2.5, z - .1), (1.62, 1.26, z), (1.64, .02, z)], .035, "hazard")
    tag(p, (-.5, .55, -.06), (0, 0, -1), size=.2)
    tag(g, (.55, .62, -.18), (0, 0, -1), size=.2)
    F = []
    gg = random.Random(2)
    for i in range(9):
        x, z, w = gg.uniform(-1.6, 1.9), gg.uniform(-1.95, -1.55), gg.uniform(0, 3)
        F.append(([(x + math.cos(w + t) * .17, z + math.sin(w + t) * .17) for t in (.6, 2.5, 3.74, 5.68)], ("paper", "cloth_w")[i % 2]))
    flat(r, F, .02)
    col(r, "Stack", (3.6, 1.3, .8), (-.05, .65, .65))
    col(r, "Top", (1.6, 1.3, .7), (-.05, 1.9, .65))
    col(r, "Grand", (2.2, 1.6, .7), (.55, .8, -1.15), -12)


@model("Imp_Sailboat", 1500, middle=True)
def sailboat(r):
    """The Zero Line's most honest smuggler: a boat with nothing in it but sandwiches. On its cradle, sail half up, a gull as captain."""
    L = [(-2.75, .05, 1.65, 1.35), (-2.0, .5, 1.52, .78), (-1.0, .86, 1.42, .52), (.2, .98, 1.38, .46), (1.4, .9, 1.38, .52), (2.3, .7, 1.42, .74)]
    # hull: sheer line, waterline and keel per frame; long axis x, bow to -x
    v, f, t, k = [], [], [], 7
    for x, w, ys, yk in L:
        h = ys - yk
        v += [(x, ys, -w), (x, ys - h * .3, -w * .98), (x, yk + h * .22, -w * .62), (x, yk, 0), (x, yk + h * .22, w * .62), (x, ys - h * .3, w * .98), (x, ys, w)]
    for i in range(len(L) - 1):
        for j in range(k - 1):
            f.append([i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j])
            t.append((0, 1, 2, 2, 1, 0)[j])
    f.append([(len(L) - 1) * k + j for j in range(k)])
    t.append(1)
    # deck with a well
    for i in range(len(L) - 1):
        f.append([i * k, (i + 1) * k, (i + 1) * k + 6, i * k + 6])
        t.append(3)
    mesh(r, v, f, "petrol white poppy_d wood_l", t)
    for q in (-1, 1):
        rope(r, [(x, ys + .03, q * w) for x, w, ys, _ in L], .07, "wood")
        S_ = [(x, ys - (ys - yk) * .3, q * (w * .98 + .012)) for x, w, ys, yk in L]
    # cabin, cockpit, tiller
    P = [(-1.15, -.34), (.35, -.55), (.35, .55), (-1.15, .34)]
    taper(r, P, 1.36, [(x * .95, z * .86) for x, z in P], 1.86, "white")
    taper(r, [(x * 1.03, z * .96) for x, z in P], 1.84, [(x * .98, z * .84) for x, z in P], 1.92, "wood")
    for q in (-1, 1):
        for x in (-.72, -.18):
            n = Vector((0, .12, q)).normalized()
            art(r, (x, 1.62, q * (.395 + .075 * (x + .72) / .54 + .02)), tuple(n), [dsc(0, 0, .11, 8)], "brass", .03)
            art(r, (x, 1.62, q * (.395 + .075 * (x + .72) / .54 + .02)), tuple(n), [dsc(0, 0, .075, 8)], "glass_d", .043)
    flat(r, [(rect(.5, 1.95, -.5, .5), "wood_d")], 1.44)
    for q in (-1, 1):
        b(r, (1.5, .16, .16), (1.22, 1.48, q * .56), "wood", 0)
    s(r, (2.2, 1.36, 0), (1.45, 1.72, .12), .05, "wood")
    prism(r, [(-.03, 1.5), (.03, 1.5), (.03, .6), (-.03, .6)], .16, (2.42, 0, 0), "wood")
    # keel fin, cradle
    prismz(r, [(-.7, .58), (1.0, .58), (.75, .18), (-.25, .18)], -.05, .05, "poppy_d")
    for x in (-1.25, 1.35):
        b(r, (.2, .16, 2.3), (x, .08, 0), "wood_d", 0)
        for q in (-1, 1):
            s(r, (x, .1, q * 1.02), (x, 1.05, q * .78), .13, "wood")
            s(r, (x, .12, q * .35), (x, .85, q * .74), .08, "wood_d")
            bx(r, (.26, .22, .12), (x, 1.05, q * .8), "canvas")
    for q in (-1, 1):
        b(r, (2.9, .14, .16), (.05, .2, q * .5), "wood_d", 0)
    # mast, boom, sails: the main half hoisted, patched, with a big nought crossed out
    c(r, .055, 5.0, (-.75, 3.9, 0), "wood_l", 7, r2=.035)
    s(r, (-.75, 2.3, 0), (2.0, 2.22, .1), .08, "wood_l")
    main = [[(-.68, 2.38, .0), (.6, 2.36, .16), (1.95, 2.32, .1)], [(-.68, 3.4, .0), (.35, 3.36, .26), (1.35, 3.3, .14)], [(-.68, 4.4, 0), (-.05, 4.36, .2), (.55, 4.28, .1)], [(-.68, 5.5, 0), (-.6, 5.5, .02), (-.52, 5.48, 0)]]
    F = []
    for i in range(3):
        for j in range(2):
            F.append(([main[i][j], main[i][j + 1], main[i + 1][j + 1], main[i + 1][j]], ("cloth_w", "poppy", "cloth_w")[i]))
    quads(r, F)
    quads(r, [([(-2.6, 1.72, 0), (-.95, 1.95, .1), (-.86, 2.9, .22)], "tent_o"), ([(-2.6, 1.72, 0), (-.86, 2.9, .22), (-.76, 5.3, 0)], "tent_o")])
    for p in ((2.25, 1.45, 0), (-2.7, 1.66, 0), (-.7, 1.42, -.88), (-.7, 1.42, .88)):
        s(r, p, (-.75, 6.3, 0), .018, "steel_d")
    quads(r, [([(-.75, 6.38, 0), (-.75, 6.12, 0), (-.15, 6.25, .05)], "hazard")])
    # bow name, fenders, life ring, tag, ladder, gull
    n = Vector((0, .05, -1)).normalized()
    hoop(r, .2, .055, (1.62, 1.62, -.86), "white", 8, 4, "z")
    for x in (-.2, .75):
        rev(r, [(0, .03), (.06, .08), (.26, .08), (.32, .03)], (x, .98, -1.06), "tent_o", 6)
        rope(r, [(x, 1.28, -1.06), (x, 1.44, -.95)], .02, "canvas")
    rope(r, [(-2.7, 1.62, -.03), (-2.95, 1.2, -.1), (-2.9, .9, -.1)], .02, "canvas")
    tag(r, (-2.9, .75, -.1), (-.7, .1, -.7), size=.26)
    quads(r, [([(-3.0, .58, -.02), (-2.8, .58, -.2), (-2.8, .95, -.2), (-3.0, .95, -.02)], "paper")])
    for q in (-1, 1):
        s(r, (.55 + q * .17, .0, -1.32), (.55 + q * .17, 1.5, -.97), .045, "wood_l")
    for i in range(4):
        y = .28 + .33 * i
        s(r, (.38, y, -1.32 + .35 * y / 1.5), (.72, y, -1.32 + .35 * y / 1.5), .04, "wood_l")
    g = put(r, -.6, 0, 70, 1.92)
    rev(g, [(-.17, .02), (-.05, .09), (.08, .08), (.16, .02)], (0, .15, 0), "white steel_l", 6, lambda k, i: 1 if i in (1, 2) else 0, rot=(-76, 0, 0))
    ball(g, (0, .29, -.1), .06, "white", 5)
    cone(g, (0, .285, -.15), .02, .08, "hazard", 3, rot=(-95, 0, 0))
    boxes(g, [(.014, .1, .014, e * .03, -.02, 0, 0) for e in (-1, 1)], "tent_o")
    col(r, "Hull", (5.0, 1.9, 1.9), (-.1, .95, 0))


@model("Imp_Screen", 1500, middle=True)
def screen(r):
    """The screen of the Lichtspiele and what was left of row one to three. The programme has said the same thing for years."""
    W, y0, y1, z0 = 3.4, 1.1, 4.7, 1.9
    b(r, (2 * W, y1 - y0, .1), (0, (y0 + y1) / 2, z0), "white", 0)
    boxes(r, [(2 * W + .4, .22, .2, 0, y, z0, 0) for y in (y0 - .16, y1 - .04)] + [(.22, y1 - y0 + .2, .2, q * (W + .08), y0 - .1, z0, 0) for q in (-1, 1)], "iron")
    text(r, "INTERMISSION", (0, 3.1, z0 - .05), (0, 0, -1), .34, "petrol_d", .18, .014)
    art(r, (0, 3.1, z0 - .05), (0, 0, -1), [bar(-2.4, .62, 2.4, .62, .05), bar(-2.4, -.62, 2.4, -.62, .05), star(0, -.98, .18), star(-.5, -.98, .11), star(.5, -.98, .11), star(0, .98, .18)], "poppy", .014)
    # a tear mended with tape
    art(r, (2.6, 1.8, z0 - .05), (0, 0, -1), [[(-.3, -.6), (-.05, -.1), (.1, .5), (.02, -.1), (-.16, -.6)]], "black", .014)
    art(r, (2.6, 1.8, z0 - .05), (0, 0, -1), [bar(-.32, -.3, .2, -.4, .1), bar(-.16, .1, .3, .02, .1)], "canvas", .027)
    # curtains tied to the sides
    for q in (-1, 1):
        F = []
        n = 6
        for i in range(n):
            a, e = i / n, (i + 1) / n
            X = lambda u, y: q * (W + .16 - u * (1.05 if y > 3 else .32 if y > 2 else .55))
            Z = lambda i_: z0 - .14 - (.1 if i_ % 2 else 0)
            for ya, yb in ((4.62, 2.5), (2.5, .5)):
                F.append(([(X(a, ya), ya, Z(i)), (X(e, ya), ya, Z(i + 1)), (X(e, yb), yb, Z(i + 1)), (X(a, yb), yb, Z(i))], ("poppy_d", "poppy")[i % 2]))
        quads(r, F)
        b(r, (.44, .1, .2), (q * (W + .02), 2.5, z0 - .2), "brass", 0)
        s(r, (q * (W - .3), .0, z0 + .06), (q * (W - .3), 4.7, z0 + .06), .14, "steel_d")
        s(r, (q * (W - .3), 3.4, z0 + .06), (q * (W - .3), 0, z0 + 1.3), .09, "steel_d")
        bx(r, (.3, .1, 1.5), (q * (W - .3), .05, z0 + .62), "wood_d")
    prismz(r, [(-W - .3, y1 + .06), (W + .3, y1 + .06), (W * .5, y1 + .24), (.6, y1 + .3), (0, y1 + .56), (-.6, y1 + .3), (-W * .5, y1 + .24)], z0 - .06, z0 + .06, "brass")
    # rows of folding seats, look to the screen; a few stand open, one is missing, popcorn
    g = random.Random(3)
    down = {(0, 1), (0, 4), (1, 2), (1, 3), (2, 5)}
    for j, z in enumerate((.1, -1.05, -2.2)):
        for i in range(7):
            x = -2.55 + .85 * i + (.2 if j == 1 else 0)
            if (j, i) in ((1, 5), (2, 0)):
                continue
            p = put(r, x, z, 180)
            B = [(.66, .62, .1, 0, .5, .2, 0), ((.6, .1, .5, 0, .42, -.1, 1) if (j, i) in down else (.6, .48, .1, 0, .46, .06, 1)), (.07, .66, .42, -.38, 0, .06, 2)]
            boxes(p, B, "poppy_d poppy wood_d")
            if (j, i) in ((0, 6), (1, 4), (2, 6), (1, 6)):
                boxes(p, [(.07, .66, .42, .38, 0, .06, 0)], "wood_d")
        b(r, (6.3, .05, .5), (.1, .025, z), "wood", 0)
    p = put(r, -1.7, .32, 0, .52)
    rev(p, [(0, .08), (.2, .12)], (0, 0, 0), "white poppy", 8, lambda k, i: i % 2)
    for x, z in ((0, 0), (.05, .06), (-.05, .04)):
        ball(p, (x, .21, z), .055, "cream", 4)
    flat(r, [(dsc(-1.9 + g.uniform(-.5, .5), -.45 + g.uniform(-.2, .2), .04, 5), "cream") for _ in range(9)], .02)
    # projector on a table, reels
    q_ = put(r, 1.85, -3.05, 180)
    for x in (-.25, .25):
        s(q_, (x, 0, -.2), (-x, .8, .2), .05, "wood_l")
        s(q_, (x, 0, .2), (-x, .8, -.2), .05, "wood_l")
    b(q_, (.7, .05, .6), (0, .82, 0), "wood_l", 0)
    b(q_, (.3, .36, .44), (0, 1.02, .02), "petrol", .03)
    c(q_, .08, .2, (0, 1.06, -.28), "steel_l", 7, "z")
    for z, y in ((-.2, 1.42), (.24, 1.36)):
        c(q_, .2, .05, (0, y, z), "steel_l", 9, "x")
        c(q_, .13, .07, (0, y, z), "black", 7, "x")
    s(q_, (0, 1.2, 0), (0, 1.42, -.2), .05, "petrol_d")
    s(q_, (0, 1.2, 0), (0, 1.36, .24), .05, "petrol_d")
    col(r, "Screen", (7.2, 4.8, .4), (0, 2.4, z0))
    for z in (.1, -1.05, -2.2):
        col(r, "Row", (6.2, 1.1, .6), (0, .55, z))
    col(r, "Projector", (.8, 1.2, .7), (1.85, .6, -3.05))


@model("Imp_Bear", 1500, middle=True)
def bear(r):
    """Stuffed, stood in the hall of a hotel for ninety years and greeted everybody. Reason of confiscation, says the tag on its paw: no passport."""
    key, dark = "wood_d", "leather_d"
    b(r, (1.5, .2, 1.3), (0, .1, 0), "wood", .03)
    boxes(r, [(1.54, .04, 1.34, 0, .16, 0, 0)], "brass")
    art(r, (0, .09, -.65), (0, 0, -1), [rc(0, 0, .5, .09)], "brass", .012)
    # legs, body, arms, head as lofts with many facets
    for q in (-1, 1):
        loft(r, [((q * .3, .2, .02), .2, .27), ((q * .31, .5, .05), .2, .24), ((q * .28, .95, .1), .28, .33), ((q * .2, 1.25, .1), .24, .3)], key, 7)
        loft(r, [((q * .3, .24, .12), .19, .06), ((q * .32, .27, -.2), .2, .09), ((q * .33, .24, -.42), .15, .06)], dark, 6)
        for i in range(3):
            cone(r, (q * .33 - .1 + .1 * i, .25, -.4), .035, .17, "cream", 3, rot=(-105, 0, 0))
    loft(r, [((0, .95, .1), .4, .36), ((0, 1.3, .06), .52, .44), ((0, 1.7, .06), .5, .4), ((0, 2.05, .1), .42, .33), ((0, 2.3, .06), .27, .25)], key, 9)
    loft(r, [((0, 1.12, -.2), .22, .12), ((0, 1.4, -.27), .3, .15), ((0, 1.72, -.24), .26, .14), ((0, 1.95, -.17), .14, .08)], "wood", 7)
    loft(r, [((0, 2.24, .1), .22, .2), ((0, 2.45, .04), .29, .27), ((0, 2.62, .0), .27, .24), ((0, 2.76, .0), .14, .13)], key, 8)
    loft(r, [((0, 2.45, -.16), .16, .14), ((0, 2.42, -.36), .115, .09), ((0, 2.41, -.46), .08, .06)], "wood", 6)
    bx(r, (.12, .08, .06), (0, 2.47, -.47), "black")
    bx(r, (.15, .05, .14), (0, 2.31, -.33), "poppy_d")
    for q in (-1, 1):
        c(r, .1, .07, (q * .23, 2.73, .04), key, 7, rot=(90, 0, q * 18))
        c(r, .06, .09, (q * .23, 2.73, .03), "wood", 6, rot=(90, 0, q * 18))
        ball(r, (q * .1, 2.55, -.225), .035, "black", 4)
    # one paw greets, the other is stretched out with the tag
    loft(r, [((-.42, 2.02, .06), .17, .19), ((-.72, 1.98, -.05), .15, .16), ((-.92, 2.22, -.2), .14, .14), ((-.96, 2.48, -.28), .15, .12), ((-.96, 2.6, -.3), .08, .07)], key, 7)
    loft(r, [((.42, 1.98, .06), .17, .19), ((.66, 1.72, -.08), .15, .16), ((.64, 1.5, -.42), .13, .13), ((.6, 1.48, -.66), .14, .1), ((.58, 1.47, -.76), .08, .05)], key, 7)
    for i in range(4):
        cone(r, (-1.05 + .05 * i, 2.52, -.33), .022, .13, "cream", 3, rot=(-16, 0, 0))
        cone(r, (.5 + .06 * i, 1.46, -.74), .022, .12, "cream", 3, rot=(-105, 0, 0))
    rope(r, [(.6, 1.5, -.6), (.5, 1.38, -.62), (.6, 1.3, -.64)], .016, "poppy")
    p = bev.grp("set", r, (.58, 1.32, -.66), rot=(0, 24, 8))
    quads(p, [([(-.15, 0, 0), (.15, 0, 0), (.15, -.4, 0), (-.15, -.4, 0)], "paper"), ([(-.15, 0, 0), (-.06, .08, 0), (.06, .08, 0), (.15, 0, 0)], "hazard")])
    art(p, (0, -.2, -.005), (0, 0, -1), [rc(0, .08, .2, .03), rc(-.03, 0, .14, .03), rc(0, -.12, .16, .08)], "poppy_d", .013)
    # doorman's cap, bow tie, umbrella from the hotel's stand in the crook of the arm
    c(r, .27, .1, (0, 2.8, .0), "petrol", 9, rot=(6, 0, 5), r2=.31)
    c(r, .27, .05, (0, 2.74, -.0), "brass", 9, rot=(6, 0, 5))
    prism(r, [(-.42, 2.74), (-.24, 2.78), (-.24, 2.74)], .17, (0, 0, 0), "black")
    for q in (-1, 1):
        prismz(r, [(0, 2.18), (q * .2, 2.27), (q * .2, 2.07)], -.27, -.2, "poppy")
    # seams where the straw comes out
    for x, y, z in ((-.5, 1.36, -.06), (.34, 1.02, -.22)):
        tuft(r, (x * .9, y, z + .05), 4, .02, .2, "straw hazard", 3, .025, 50)
    col(r, "Bear", (1.5, 2.9, 1.3), (0, 1.45, 0))


@model("Imp_BikeHeap", 1500, middle=True)
def bikes(r):
    """A hundred bicycles, counted twice. A child's one with streamers is on the very top."""
    g = random.Random(15)

    def bk(at, rot, key, k=1.0, extra=None):
        p = bev.grp("set", r, at, rot=rot)
        p.scale = (k, k, k)
        F = []
        n = 7
        for z in (-.52, .52):
            for i in range(n):
                a, e = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
                q = lambda t, R: (0, .33 + math.cos(t) * R, z + math.sin(t) * R)
                F.append(([q(a, .33), q(e, .33), q(e, .27), q(a, .27)], "black"))
        quads(p, F, True)
        fr = ((0, .33, .52), (0, .33, .08), (0, .82, .2), (0, .8, -.36), (0, .33, -.52))
        for i, j in ((0, 2), (1, 2), (1, 3), (2, 3), (3, 4)):
            s(p, fr[i], fr[j], .045, key)["held"] = True
        s(p, (-.26, .98, -.3), (.26, .98, -.3), .035, "steel_l")["held"] = True
        s(p, (0, .8, -.36), (0, .98, -.3), .035, "steel_l")["held"] = True
        bx(p, (.13, .06, .26), (0, .9, .23), "leather")["held"] = True
        if extra:
            extra(p)
    # the first eighty lie under a tarpaulin, the rest was thrown on top
    heap(r, 1.15, .74, "tent_g tent_g grass_d", 6, 8, 3, (0, 0, .05), 1.2, .85, .2)
    rope(r, [(-1.4, .02, .1), (-.75, .6, .1), (.3, .8, .08), (1.4, .02, .05)], .03, "hazard")
    keys = ("poppy", "petrol_l", "hazard", "mint", "tent_b", "coral", "steel_l", "cloth_r", "tent_g", "white")
    spots = [((-1.15, .1, -.5), (0, 62, 56)), ((-.2, .12, -.95), (0, 95, 50)), ((.9, .12, -.75), (0, 118, 50)), ((1.35, .1, .2), (0, 190, 48)), ((-.55, .12, 1.0), (0, 282, 52)),
             ((-.75, .72, -.3), (12, 40, 58)), ((.75, .74, -.25), (-10, 130, 55)), ((.1, .78, .75), (0, 262, 60))]
    for i, (at, rot) in enumerate(spots):
        bk(at, rot, keys[i])

    def stream(p):
        quads(p, [([(q * .26, .98, -.3), (q * .3, .98, -.3), (q * (.4 + .05 * i), .7 - .04 * i, -.2 + .1 * i), (q * (.36 + .05 * i), .7 - .04 * i, -.2 + .1 * i)], ("poppy", "hazard", "tent_b")[i]) for q in (-1, 1) for i in range(3)])
        rev(p, [(.68, .1), (.88, .15), (.86, .12), (.72, .08)], (0, 0, -.52), "white blossom", 6, lambda k, i: i % 2)["held"] = True
    bk((.0, 1.08, .1), (-14, 70, 14), "blossom_d", .8, stream)
    # single wheels, a bell, a trailer number on a board
    for x, z, y, rot in ((-1.25, -1.6, .33, (12, 60, 0)), (2.0, -.9, .33, (-12, 130, 0)), (.95, 1.3, .3, (14, 20, 24))):
        p = bev.grp("set", r, (x, y, z), rot=rot)
        hoop(p, .31, .03, (0, 0, 0), "black", 8, 3, "x")
        for a in (0, 1.57):
            s(p, (0, math.cos(a) * .3, math.sin(a) * .3), (0, -math.cos(a) * .3, -math.sin(a) * .3), .014, "steel_l")
    p = put(r, -2.0, -1.35, 40)
    s(p, (0, 0, 0), (0, 1.0, 0), .06, "wood")
    b(p, (.7, .42, .05), (0, 1.0, -.03), "cream", 0)
    text(p, "100", (0, 1.0, -.055), (0, 0, -1), .16, "poppy_d", .22)
    col(r, "Heap", (3.6, 1.2, 2.5), (0, .6, 0))


@model("Imp_Statue", 1500, middle=True)
def statue(r):
    """Marble Freedom from some town square, impounded on a pallet: one wing travels separately. A sparrow and a road cone keep her company."""
    b(r, (1.9, .06, 1.7), (0, .17, 0), "wood_l", 0)
    boxes(r, [(1.86, .1, .16, 0, 0, z, 0) for z in (-.7, 0, .7)] + [(.2, .05, 1.7, x, .1, 0, 0) for x in (-.8, 0, .8)], "wood")
    b(r, (1.2, .5, 1.1), (0, .45, 0), "concrete_l", .05)
    b(r, (.98, .14, .9), (0, .77, 0), "white", .02)
    art(r, (0, .46, -.55), (0, 0, -1), [rc(0, 0, .8, .24)], "concrete", .013)
    text(r, "FREE", (0, .46, -.55), (0, 0, -1), .1, "concrete_d", t=.026)
    # robe with folds: a turned body whose corners go in and out
    m0 = "white"
    N = 14
    prof = [(.82, .44, .4), (1.1, .38, .34), (1.6, .3, .26), (2.0, .27, .2), (2.2, .22, .17), (2.5, .3, .2), (2.72, .3, .18), (2.86, .12, .11)]
    v, f = [], []
    for k, (y, w, d) in enumerate(prof):
        fold = (.12, .13, .1, .05, .03, .02, 0, 0)[k]
        for i in range(N):
            a = 2 * math.pi * i / N
            e = 1 + (fold if i % 2 else -fold)
            v.append((math.cos(a) * w * e + (.05 * math.sin(k * .8)), y, math.sin(a) * d * e - (.12 if k == 0 and math.sin(a) < 0 else 0)))
    K = len(prof)
    f = [[k * N + i, k * N + (i + 1) % N, (k + 1) * N + (i + 1) % N, (k + 1) * N + i] for k in range(K - 1) for i in range(N)] + [list(range(N)), list(range((K - 1) * N, K * N))]
    mesh(r, v, f, m0)
    # belt, shawl over the shoulder, head with a crown of rays
    rev(r, [(0, .25), (.07, .26)], (.03, 2.1, 0), "brass", 8)
    quads(r, [([(.3, 2.74, -.06), (.12, 2.78, -.2), (-.3, 2.2, -.3), (-.36, 2.1, -.14)], "concrete_l"), ([(-.3, 2.2, -.3), (-.36, 2.1, -.14), (-.52, 1.5, -.3), (-.36, 1.42, -.42)], "concrete_l")])
    loft(r, [((-.0, 2.82, .0), .085, .085), ((.0, 2.98, -.02), .1, .11), ((.0, 3.1, -.02), .145, .165), ((0, 3.26, .0), .13, .155), ((0, 3.36, .02), .05, .07)], m0, 8)
    ball(r, (0, 3.16, .15), .11, "concrete_l", 6)
    prism(r, [(-.2, 3.1), (-.15, 3.17), (-.15, 3.08)], .02, (0, 0, 0), m0)
    for i in range(7):
        a = math.pi * (i + .0) / 6
        cone(r, (math.cos(a) * .11, 3.24 + math.sin(a) * .08, .0), .035, .24, "brass", 4, rot=(0, 0, math.degrees(a) - 90))
    # arms: one lifts a dove, the other rests on the tablet with the nought
    loft(r, [((-.28, 2.64, 0), .1, .1), ((-.52, 2.86, -.12), .075, .075), ((-.56, 3.2, -.22), .06, .06), ((-.56, 3.38, -.25), .055, .035)], m0, 6)
    loft(r, [((.28, 2.64, 0), .1, .1), ((.44, 2.3, -.06), .075, .075), ((.38, 2.02, -.26), .06, .06)], m0, 6)
    b(r, (.44, .6, .1), (.3, 1.78, -.36), "concrete_l", .02, rot=(-8, 0, 6))
    p = put(r, -.56, -.27, 30, 3.4)
    rev(p, [(-.12, .02), (-.03, .07), (.07, .065), (.13, .02)], (0, .06, 0), "white", 6, rot=(-80, 0, 0))
    ball(p, (0, .12, -.12), .045, "white", 5)
    for q in (-1, 1):
        quads(p, [([(q * .04, .1, -.04), (q * .3, .28, .02), (q * .26, .14, .12), (q * .05, .08, .1)], "white")])
    # the wing that is still on, the other leans on the plinth in ropes
    def wing(p, q):
        F = [[(0, .3), (.3, .62), (.62, .7), (.6, .5), (.12, .0)], [(.1, .02), (.6, .5), (.74, .34), (.18, -.24)], [(.16, -.22), (.74, .34), (.72, .04), (.18, -.5)], [(.16, -.48), (.7, .04), (.6, -.3), (.12, -.76)]]
        for i, pts in enumerate(F):
            pr = [(q * x * 1.35, y * 1.35) for x, y in pts]
            prismz(p, pr, -.03 + .02 * i, .03 + .02 * i, ("white", "concrete_l")[i % 2])
    wing(bev.grp("set", r, (.0, 2.45, .16), rot=(0, 10, 0)), 1)
    p = bev.grp("set", r, (-.62, 1.2, .62), rot=(6, 90, 0))
    p.location = bev.U(-.66, 1.22, -.52)
    wing(p, -1)
    # ropes, tag, cone, blanket corner guards
    for y, w, d in ((1.3, .42, .38), (1.9, .33, .29)):
        tube(r, [(math.cos(2 * math.pi * i / 8) * w + .03, y + .02 * (i % 2), math.sin(2 * math.pi * i / 8) * d) for i in range(8)], .02, "hazard", 3, loop=True)
    for q in (-1, 1):
        rope(r, [(q * .4, 1.3, -.05), (q * .92, .2, -.55)], .025, "hazard")
        rope(r, [(q * .4, 1.3, .05), (q * .92, .2, .55)], .025, "hazard")
    p = bev.grp("set", r, (.12, 1.28, -.42), rot=(0, 10, 0))
    quads(p, [([(-.13, 0, 0), (.13, 0, 0), (.13, -.34, -.03), (-.13, -.34, -.03)], "paper")])
    art(p, (0, -.17, -.02), (0, .09, -1), [rc(0, .06, .18, .03), rc(0, -.03, .18, .03)], "poppy_d", .016)
    rev(r, [(.2, .23), (.23, .23), (.23, .15), (.7, .04)], (.68, 0, -.62), "tent_o white", 8, lambda k, i: 0)
    c(r, .118, .1, (.68, .42, -.62), "white", 8, r2=.098)
    col(r, "Statue", (1.7, 3.4, 1.6), (0, 1.7, 0))


@model("Imp_Instruments", 1500, middle=True)
def instruments(r):
    """A whole orchestra without its players. The conductor's desk stands in front, the baton lies ready."""
    # harp
    h = bev.grp("set", r, (-1.15, 0, .75), rot=(0, 28, 0))
    b(h, (.7, .12, .4), (0, .06, 0), "brass", 0)
    tube(h, [(.3, .1, 0), (.34, 1.7, 0), (.3, 1.86, 0), (.12, 1.8, 0), (-.06, 1.5, 0), (-.28, 1.44, 0), (-.42, 1.56, 0)], .05, "brass", 5)
    loft(h, [((.24, .14, 0), .12, .1), ((-.1, .8, 0), .1, .08), ((-.42, 1.54, 0), .06, .05)], "hazard_d", 5)
    quads(h, [([(.25 - .085 * i, .2 + .165 * i, 0), (.262 - .085 * i, .2 + .165 * i, 0), (.272 - .085 * i, 1.8 - (.05 * i if i < 3 else .08 * i - .02), 0), (.26 - .085 * i, 1.8 - (.05 * i if i < 3 else .08 * i - .02), 0)], "cream") for i in range(7)])
    # double bass, leaning on the big drum
    d = put(r, .55, .78, 14)
    log(d, (0, .62, -.26), (0, .62, .26), .6, "poppy cream", 14)
    for z in (-.25, .25):
        log(d, (0, .62, z - .035), (0, .62, z + .035), .635, "wood_l cream", 14)
    art(d, (0, .62, -.285), (0, 0, -1), [star(0, 0, .3)], "petrol", .02)
    for q in (-1, 1):
        s(d, (q * .4, .0, .0), (q * .3, .2, 0), .09, "wood_d")
    bs = bev.grp("set", r, (-.3, .0, .14), rot=(-15, 12, 0))
    P = [(0, .06), (.3, .1), (.38, .3), (.33, .52), (.22, .66), (.27, .84), (.24, 1.0), (.08, 1.12)]
    prismz(bs, P + [(-x, y) for x, y in P[:0:-1]], -.1, .1, "tent_o")
    art(bs, (0, .6, -.1), (0, 0, -1), [bar(q * .15, -.1, q * .12, .08, .025) for q in (-1, 1)] + [rc(0, -.16, .2, .05)], "black", .013)
    s(bs, (0, .3, -.115), (0, 1.8, -.06), .06, "black")
    prismz(bs, [(-.05, 1.7), (.05, 1.7), (.07, 1.95), (0, 2.03), (-.07, 1.95)], -.12, -.04, "wood_d")
    # tuba, sits bell up on a chair
    chair(r, 1.45, -.05, 24, "wood_l", "wood_d", seat="poppy_d")
    t = bev.grp("set", r, (1.45, .44, -.02), rot=(-8, 24, 0))
    tube(t, [(-.12, .1, 0), (.12, .06, 0), (.24, .2, 0), (.22, .5, 0), (.08, .6, 0), (-.16, .5, 0), (-.18, .3, 0), (0, .24, 0)], .055, "brass", 5)
    rev(t, [(.1, .05), (.6, .08), (.86, .17), (1.0, .32), (.98, .26), (.8, .1)], (-.2, 0, .04), "brass hazard", 10, lambda k, i: 1 if k == 3 else 0)
    boxes(t, [(.05, .22, .05, -.04 + .08 * i, .2, -.05, 0) for i in range(3)], "steel_l")
    # accordion, drum, trumpet, violin in its open case
    a = put(r, -1.35, -.62, 24)
    for i in range(6):
        b(a, (.055, .44 - .05 * (i % 2), .26 - .03 * (i % 2)), (-.14 + .055 * i, .23, 0), "black" if i % 2 else "poppy", 0, rot=(0, 0, 4 - 2 * i))
    for q in (-1, 1):
        b(a, (.14, .48, .28), (q * .25, .25, 0), "petrol", 0, rot=(0, 0, -q * 6))
    art(a, (.32, .25, 0), (1, 0, 0), [rc(0, 0, .2, .4)], "white", .016)
    art(a, (-.32, .26, 0), (-1, 0, 0), [rc(0, .13 - .09 * i, .2, .05) for i in range(4)], "white", .016)
    p = put(r, .25, -.85, -12)
    b(p, (.92, .1, .34), (0, .05, 0), "black", 0)
    flat(p, [(rc(0, 0, .84, .27), "poppy_d")], .112)
    b(p, (.92, .34, .06), (0, .26, .2), "black", 0, rot=(14, 0, 0))
    V = [(-.3, 0), (-.28, .09), (-.16, .1), (-.09, .055), (.02, .08), (.06, .0), (.02, -.08), (-.09, -.055), (-.16, -.1), (-.28, -.09)]
    extr(p, V, .1, .17, "tent_o")
    s(p, (-.12, .18, 0), (.36, .19, 0), .035, "black")
    s(p, (-.34, .14, .1), (.36, .14, .11), .016, "wood_l")
    c(r, .24, .22, (.98, .11, -.7), "tent_b", 10)
    for y in (.02, .2):
        c(r, .255, .035, (.98, y, -.7), "steel_l", 10)
    flat(r, [(dsc(.98, -.7, .22, 10), "white")], .232)
    s(r, (.8, .25, -.76), (1.12, .285, -.6), .022, "wood_l")
    s(r, (.86, .245, -.56), (1.1, .247, -.82), .022, "wood_l")
    # music stand with a score
    n_ = put(r, -.5, -1.0, 0)
    s(n_, (0, .04, 0), (0, .95, 0), .03, "steel_d")
    for a_ in (0, 2.1, 4.2):
        s(n_, (0, .14, 0), (math.cos(a_) * .24, .01, math.sin(a_) * .24), .03, "steel_d")
    q_ = bev.grp("set", n_, (0, .98, 0), rot=(35, 0, 0))
    b(q_, (.5, .34, .03), (0, .1, 0), "iron", 0)
    art(q_, (0, .1, -.015), (0, 0, -1), [rc(-.11, 0, .2, .28), rc(.11, 0, .2, .28)], "white", .013)
    art(q_, (0, .1, -.015), (0, 0, -1), [rc(q * .11, .08 - .07 * i, .16, .012) for q in (-1, 1) for i in range(3)], "black", .026)
    tag(d, (.2, 1.0, -.285), (0, 0, -1), size=.13, line="poppy_d")
    col(r, "Drum", (2.4, 1.2, .9), (-.1, .6, .7))
    col(r, "Tuba", (.7, 1.3, .7), (1.45, .65, 0))
    col(r, "Small", (2.6, .45, .5), (-.1, .22, -.75))


@model("Imp_GardenGnomes", 1500, middle=True)
def gnomes(r):
    """Somebody on night duty has made them queue. The first one stands at a white line and holds his papers ready."""
    g = random.Random(8)
    hats = ("poppy", "petrol_l", "poppy", "hazard", "tent_g", "poppy", "coral", "tent_b", "poppy")
    flat(r, [(rect(-1.85, -1.77, -.62, .62), "white")], .02)

    def gnome(x, z, yaw, k, hat, coat):
        p = put(r, x, z, yaw)
        rev(p, [(0, .13 * k), (.1 * k, .15 * k), (.32 * k, .1 * k)], (0, .04 * k, 0), coat, 6)
        bx(p, (.24 * k, .07 * k, .2 * k), (0, .035 * k, -.05 * k), "leather_d")
        ball(p, (0, .4 * k, 0), .09 * k, "blossom_l", 5)
        mesh(p, [(-.09 * k, .42 * k, -.06 * k), (.09 * k, .42 * k, -.06 * k), (0, .2 * k, -.16 * k), (0, .4 * k, .02 * k)], [[0, 1, 2], [0, 2, 3], [1, 2, 3], [0, 1, 3]], "white")
        cone(p, (0, .44 * k, .01), .115 * k, .34 * k, hat, 6, rot=(g.uniform(2, 14), 0, g.uniform(-8, 8)))
        return p
    x = -1.55
    for i, h in enumerate(hats):
        k = g.uniform(.95, 1.3)
        p = gnome(x, .05 * math.sin(i * 2.2), 90 + g.uniform(-14, 14), k, h, ("petrol", "wood", "tent_o", "tent_b", "cloth_r", "petrol", "grass_d", "poppy_d", "wood_d")[i])
        if i == 0:
            bx(p, (.02, .16, .12), (-.02, .34, -.2), "paper")
        if i in (1, 5):
            case(p, .2, .14, .1, (.2, 0, 0), "leather", 80, grip=False)
        if i == 3:
            s(p, (.17, 0, -.05), (.17, .62, -.05), .025, "wood_l")
            bx(p, (.1, .12, .03), (.17, .64, -.05), "steel")
        if i == 6:
            lantern(p, (.17, .0, -.06), 1.0)
        x += .4 * k * .92
    # one has sat down on a mushroom, one lies on his back and looks at the clouds
    c(r, .06, .2, (.35, .1, -.55), "cream", 6)
    rev(r, [(0, .2), (.05, .2), (.14, .1), (.16, 0)], (.35, .19, -.55), "poppy", 8)
    p = gnome(.35, -.55, 30, 1.0, "poppy", "tent_g")
    p.location.z += .33
    q = bev.grp("set", r, (-.7, .13, -.62), rot=(-90, 60, 0))
    rev(q, [(0, .13), (.1, .15), (.32, .1)], (0, 0, 0), "coral", 6)
    ball(q, (0, .36, 0), .09, "blossom_l", 5)
    cone(q, (0, .4, .0), .115, .34, "tent_b", 6, rot=(-8, 0, 0))
    # tiny barrier, flamingo who jumps the queue, watering can
    for z in (-.55,):
        b(r, (.12, .5, .12), (-1.95, .25, z), "white", 0)
        b(r, (.16, .06, .16), (-1.95, .52, z), "poppy", 0)
    for i in range(6):
        bx(r, (.05, .06, .19), (-1.95, .42, -.42 + .19 * i), ("poppy", "white")[i % 2])
    b(r, (.08, .42, .08), (-1.95, .21, .62), "white", 0)
    loft(r, [((1.6, .62, .74), .03, .03), ((1.6, .66, .6), .12, .12), ((1.6, .68, .42), .11, .11), ((1.6, .8, .3), .05, .05), ((1.6, 1.0, .33), .035, .035), ((1.6, 1.12, .24), .045, .045), ((1.6, 1.06, .14), .02, .02)], "blossom_d", 6)
    cone(r, (1.6, 1.07, .16), .025, .1, "black", 3, rot=(-130, 0, 0))
    for q_ in (-.03, .04):
        s(r, (1.6 + q_, 0, .55), (1.6 + q_, .6, .55), .022, "coral")
    rev(r, [(0, .13), (.2, .12), (.22, .1)], (1.3, 0, -.55), "tent_g", 8)
    tube(r, [(1.2, .06, -.55), (.98, .22, -.55), (.92, .3, -.55)], .025, "tent_g", 4)
    tube(r, [(1.4, .06, -.55), (1.52, .16, -.55), (1.38, .24, -.55)], .018, "tent_g", 4)
    for x_, z_, k in ((-.1, .5, .3), (.8, .52, .22), (-1.2, .48, .24)):
        tuft(r, (x_, 0, z_), 4, .05, k, "grass grass_l", 3, .03, 18)
    col(r, "Queue", (3.7, .8, .8), (0, .4, 0))


@model("Imp_ToyPile", 1500, middle=True)
def toys(r):
    """Under twelve you were allowed one thing. This is the rest."""
    g = random.Random(5)
    heap(r, 1.15, .55, "cloth_r tent_b hazard cream tent_g", 9, 10, 3, (.1, 0, .25), 1.2, .8, .14)
    # rocking horse
    h = bev.grp("set", r, (-.95, .42, -.62), rot=(0, 58, 0))
    horse(h, (0, .28, 0), 0, "white", "hazard", "poppy", 1, k=.62)
    for q in (-1, 1):
        tube(h, [(q * .14, -.12, -.72), (q * .15, -.3, -.4), (q * .15, -.38, 0), (q * .15, -.32, .42), (q * .14, -.14, .74)], .03, "tent_b", 4)
    for z in (-.38, .4):
        s(h, (-.15, -.31, z), (.15, -.31, z), .05, "tent_b")
        s(h, (-.07, -.3, z), (-.07, .0, z * 1.15), .035, "wood_l")
        s(h, (.07, -.3, z), (.07, .0, z * 1.15), .035, "wood_l")
    # big bear on top with a scarf
    bear_toy(r, (.2, .46, .3), 38, 2.3, "wood_l")
    c(r, .2, .08, (.2, .94, .3), "poppy", 8)
    quads(r, [([(.02, .94, .2), (.12, .94, .1), (.05, .62, .02), (-.05, .62, .1)], "poppy")])
    # doll's house with an open front
    p = put(r, 1.2, .55, 28)
    b(p, (.8, .72, .5), (0, .36, 0), "blossom", 0)
    prismz(p, [(-.48, .7), (.48, .7), (0, 1.1)], -.28, .28, "petrol")
    art(p, (0, .36, -.25), (0, 0, -1), [rc(-.19, .15, .3, .26), rc(.19, .15, .3, .26), rc(-.19, -.17, .3, .3), rc(.19, -.17, .3, .3)], "cream hazard mint sky", .013, tones=[0, 1, 2, 3])
    art(p, (0, .36, -.25), (0, 0, -1), [rc(-.22, .07, .16, .07), rc(.2, .08, .05, .12), rc(.24, -.24, .14, .08), rc(-.2, -.24, .05, .14)], "poppy_d wood", .026, tones=[0, 1, 0, 1])
    # ball, blocks with letters, robot, train, kite, spinning top, drum
    b_ = rev(r, [(-.26, 0), (-.2, .16), (0, .26), (.2, .16), (.26, 0)], (.35, .26, -.85), "poppy white tent_b white", 8, lambda k, i: i % 4, rot=(24, 0, 18))
    for x, y, z, a, ch, k in ((-.12, .0, -1.0, 14, "A", "hazard"), (-.38, .0, -1.08, -12, "B", "tent_b"), (-.24, .24, -1.03, 6, "C", "coral")):
        p = put(r, x, z, a, y)
        b(p, (.24, .24, .24), (0, .12, 0), k, 0)
        text(p, ch, (0, .12, -.12), (0, 0, -1), .09, "white", .24)
        art(p, (-.12, .12, 0), (-1, 0, 0), [star(0, 0, .08)], "white", .013)
    p = put(r, 1.05, -.6, 24)
    b(p, (.3, .32, .2), (0, .36, 0), "steel_l", 0)
    b(p, (.24, .22, .18), (0, .62, 0), "petrol_l", 0)
    boxes(p, [(.1, .22, .14, q * .09, 0, 0, 0) for q in (-1, 1)] + [(.08, .28, .08, q * .2, .22, 0, 0) for q in (-1, 1)], "petrol_l")
    art(p, (0, .66, -.09), (0, 0, -1), [dsc(-.055, 0, .032, 6), dsc(.055, 0, .032, 6)], "glow_amber", .013)
    art(p, (0, .38, -.1), (0, 0, -1), [dsc(-.07, .05, .03, 6), dsc(.0, .05, .03, 6), rc(0, -.06, .2, .05)], "poppy hazard", .013, tones=[0, 1, 0])
    s(p, (0, .72, 0), (0, .88, 0), .02, "poppy")
    # train round the front
    for i, (x, z, a, k) in enumerate(((-.95, -1.32, 82, "tent_g"), (-.6, -1.38, 92, "poppy"), (-.24, -1.36, 97, "hazard"))):
        p = put(r, x, z, a)
        bx(p, (.17, .05, .28), (0, .075, 0), "black")
        for e in (-1, 1):
            for q in (-.08, .08):
                bx(p, (.03, .08, .08), (e * .085, .045, q), "steel_l", rot=(45, 0, 0))
        if i == 0:
            c(p, .065, .18, (0, .16, -.05), k, 7, "z")
            bx(p, (.15, .2, .1), (0, .19, .09), k)
            c(p, .025, .1, (0, .25, -.1), "black", 5)
        else:
            bx(p, (.15, .1, .25), (0, .14, 0), k)
    # kite and a tag tied to the lot
    k_ = bev.grp("set", r, (-.55, 1.0, .75), rot=(-28, 24, 18))
    skin(k_, [([(0, .55, 0), (.34, .12, .0), (0, .12, -.03)], "poppy", (0, 0, -1)), ([(0, .55, 0), (-.34, .12, .0), (0, .12, -.03)], "hazard", (0, 0, -1)), ([(0, -.5, 0), (.34, .12, .0), (0, .12, -.03)], "hazard", (0, 0, -1)), ([(0, -.5, 0), (-.34, .12, .0), (0, .12, -.03)], "poppy", (0, 0, -1)),
             ([(0, .55, .01), (.34, .12, .01), (0, -.5, .01), (-.34, .12, .01)], "coral_d", (0, 0, 1))])
    s(k_, (0, .5, .02), (0, -.75, .02), .025, "wood_l")
    quads(k_, [([(0, -.5 - .16 * i, .02), (.1, -.44 - .16 * i, .02), (.1, -.56 - .16 * i, .02)], ("tent_b", "poppy")[i % 2]) for i in range(2)] + [([(0, -.5 - .16 * i, .02), (-.1, -.44 - .16 * i, .02), (-.1, -.56 - .16 * i, .02)], ("tent_b", "poppy")[i % 2]) for i in range(2)])
    rev(r, [(0, .01), (.1, .15), (.16, .13), (.2, .03), (.28, .02)], (.75, 0, -1.05), "coral petrol", 7, lambda k, i: k % 2, rot=(0, 0, 16))
    quads(r, [([(.62, .72, -.02), (.9, .76, .06), (.96, .5, -.1), (.68, .46, -.18)], "paper")])
    col(r, "Pile", (2.4, .9, 1.6), (.1, .45, .2))
    col(r, "Horse", (1.1, .9, .9), (-.95, .45, -.62))
